#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""wf_runtime_diff.py - wf-runtime-trace/1 动态运行数据对拍器（状态 + watch 时序 + 领域状态）。

用法：
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py summarize <run_dir|runtime_trace.jsonl> [--json out.json]
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py compare <oracle_run_dir> <replica_run_dir> \
      --out diff.md --json diff.json [--spec tolerances.json] [--fail-on-diff] [--ignore-domain-state]
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py state <run_dir|domain_state_x.jsonl> [--out state.md] [--json state.json] [--domain account]
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py selftest

领域状态（domain_state_*.jsonl / wf-domain-state/1 及探针实际变体）：
  * 按域（文件名后缀）对齐；域内按具名检查点 name 对齐；重名 → unresolved；缺检查点 → missing_replica/missing_oracle。
  * 负载叶子：整数/布尔/字符串/枚举严格；浮点 |o-r| <= abs + rel*max(|o|,|r|)（默认 abs=1e-3, rel=1e-6；spec.state_tolerances/state_overrides）。
  * null / unavailable / 负载内 _error(或 error) / 探针 error 行 / 坏行 / 未知 schema → unresolved；绝不当 equal。
  * 只有一端有 domain_state → 域级 + 各具名检查点记 missing_<缺端>（如 replica-only L2 → missing_oracle），verdict 不可能 EQUAL；
    --ignore-domain-state 才显式排除（报告仍列证据）。`state` 子命令只出单侧证据报告（verdict=SINGLE_SIDED_EVIDENCE，非 PASS）。
  * 无 domain_state_*.jsonl 的 run 与旧行为完全一致。

口径：
  * 状态：按 snapshot marker name 对齐，节点按 key，递归字段逐项判定。
    精确：文本/布尔/字体样式/字体与材质名(仅归一化 " (Instance)" 后缀)/sprite/texture/alignment...
    数值：rect/字号 ±0.05px；alpha ±0.002；颜色 ±1/255；材质其它 float ±1/255；其它 float ±0.001。
    `path`/`kind`/`extra` 是端特异元数据，默认 ignored（计入 counts.ignored）。
    oracle 有 replica 缺 -> missing_replica (DIFF)；replica 多出 -> missing_oracle (DIFF_NODE_EXTRA)。
    unresolved / trace error / truncated / 值写成 unavailable -> unresolved（未决，不当通过）。
  * 时序：sample 按 (group, target, prop) 聚合，用游戏时钟 app_time_s 相对 marker；墙钟 t_ms 只列观测。
    比较 min/max/first/last、10/50/90% 变化跨越时刻、分段线性曲线残差。通用数值属性；不把所有属性硬套 OutQuad。
  * compare 默认生成报告即退出 0（即使有 DIFF）；--fail-on-diff 时非 EQUAL 退出 1；数据/参数错误退出 2。
  * 旧 wf_shell_diff.py / wf-shell-trace/1 完全不受影响。
"""
from __future__ import annotations

import argparse
import bisect
import contextlib
import copy
import datetime as _dt
import fnmatch
import hashlib
import io
import json
import math
import os
import re
import sys
import tempfile

TRACE_SCHEMA = "wf-runtime-trace/1"
DIFF_SCHEMA = "wf-runtime-diff/1"
VERDICTS = ("equal", "diff", "missing_oracle", "missing_replica", "unresolved", "ignored")
MISSING_LIKE = ("missing_oracle", "missing_replica")

# 阈值依据设计方案 §3.3 / §七；不随运行临场放宽（用 --spec 明确配置并留档）。
DEFAULT_TOLERANCES = {
    "rect": 0.05,             # rect / textBounds / margin / preferred / anchoredPosition / sizeDelta 等 px
    "font_size": 0.05,        # fontSize / text.min / text.max px
    "alpha": 0.002,           # alpha / alpha 通道
    "color": 1.0 / 255.0,     # 颜色 RGB
    "material": 1.0 / 255.0,  # 材质非颜色 float
    "float": 0.001,           # 其它未知数值
}
DEFAULT_TIMING = {"crossing_ms": 16.7}
DEFAULT_IGNORE = ["path", "kind", "extra"]
# ---- 领域状态（wf-domain-state/1 及探测源码实际在写的两种变体）-------------------------------
DOMAIN_STATE_PREFIX = "domain_state_"
DOMAIN_STATE_SUFFIX = ".jsonl"
# account/collection/social = wf-domain-state/1；shop = wf-domain-state-shop/1；mainmenu = wf-runtime-domain-state/1
DOMAIN_STATE_SCHEMAS = ("wf-domain-state/1", "wf-domain-state-shop/1", "wf-runtime-domain-state/1")
DEFAULT_STATE_TOLERANCES = {"abs": 1e-3, "rel": 1e-6}      # 浮点：|o-r| <= abs + rel*max(|o|,|r|)；整数/布尔/字符串严格
STATE_REPORT_SCHEMA = "wf-runtime-domain-state-report/1"
STATE_REPORT_VERDICT = "SINGLE_SIDED_EVIDENCE"
# 顶层负载（collection / shop 无 state/data 包裹，直接平铺在行里）要剥掉的元数据键/探针簿记键。
# 时钟/帧号/seq/哈希/心跳/变更节名等是观测元数据，不属领域状态；`probe` 在 collection 里是探针内部计数对象。
STATE_ROW_META_KEYS = frozenset([
    "schema", "kind", "domain", "side", "probe", "probe_version", "probeVersion", "seq", "state_seq",
    "name", "reason", "why", "marker", "ctl_seq", "scenario", "t_ms", "app_time_s", "frame", "utc", "utc_ms",
    "scaled_dt_ms", "unscaled_dt_ms", "time_scale", "heartbeat", "changed", "changed_sections", "state_hash",
    "errors", "error_count", "error", "unity", "platform", "is_editor", "interval_ms", "started_t_ms",
    "started_app_time_s", "unavailable", "state", "data", "checkpoint", "checkpoint_name",
])
SAMPLE_META = {
    "kind", "group", "group_name", "watch", "watch_group", "marker_run", "marker", "target", "key",
    "target_key", "name", "frame", "t_ms", "app_time_s", "scaled_dt_ms", "unscaled_dt_ms", "time_scale",
    "seq", "props", "prop", "property", "value", "active", "uts_ms", "utc_ms",
}
EPS = 1e-12
INSTANCE_RE = re.compile(r"\s*\(Instance\)\s*$", re.I)
GEOM_TOKENS = (
    "rect", "textbounds", "preferred", "margin", "anchoredposition", "sizedelta", "anchormin", "anchormax",
    "pivot", "worldrect", "screenrect", "worldcorners", "localposition", "worldposition", "offsetmin", "offsetmax",
)


class DiffError(ValueError):
    pass


# ------------------------------------------------------------------ 基础 I/O
def utc_now():
    return _dt.datetime.now(_dt.timezone.utc).isoformat(timespec="milliseconds").replace("+00:00", "Z")


def md5_file(path):
    h = hashlib.md5()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def write_json(path, obj):
    parent = os.path.dirname(os.path.abspath(path))
    if parent:
        os.makedirs(parent, exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(obj, f, ensure_ascii=False, indent=2, allow_nan=False)
        f.write("\n")


def write_text(path, text):
    parent = os.path.dirname(os.path.abspath(path))
    if parent:
        os.makedirs(parent, exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def is_num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


def resolve_trace_path(arg):
    p = os.path.abspath(arg)
    if os.path.isdir(p):
        t = os.path.join(p, "runtime_trace.jsonl")
        if not os.path.isfile(t):
            raise DiffError("目录里没有 runtime_trace.jsonl: %s" % p)
        return p, t
    if os.path.isfile(p):
        return os.path.dirname(p), p
    raise DiffError("找不到 trace/run 目录: %s" % arg)


def load_trace(arg):
    run_dir, trace_path = resolve_trace_path(arg)
    rows = []
    with open(trace_path, "r", encoding="utf-8") as f:
        for i, line in enumerate(f, 1):
            s = line.strip()
            if not s:
                continue
            try:
                rec = json.loads(s)
            except Exception as e:
                raise DiffError("trace JSONL 解析失败 %s:%d: %s" % (trace_path, i, e))
            if not isinstance(rec, dict):
                raise DiffError("trace JSONL 非对象行 %s:%d" % (trace_path, i))
            rows.append(rec)
    meta = next((r for r in rows if r.get("kind") == "meta"), None)
    if meta is None:
        raise DiffError("trace 缺 meta 行: %s" % trace_path)
    schema = meta.get("schema")
    if schema != TRACE_SCHEMA:
        raise DiffError("不支持的 schema %r（期望 %s）: %s" % (schema, TRACE_SCHEMA, trace_path))
    return {"arg": arg, "run_dir": run_dir, "trace_path": trace_path, "trace_md5": md5_file(trace_path),
            "rows": rows, "meta": meta, "side": meta.get("side")}


def _meta_scenario(meta):
    v = meta.get("scenario")
    if isinstance(v, dict):
        v = v.get("id")
    if v is None:
        v = meta.get("scenario_id")
    return v


def _meta_domain(meta):
    v = meta.get("domain")
    if isinstance(meta.get("scenario"), dict) and v is None:
        v = meta["scenario"].get("domain")
    return v


def _meta_version(meta):
    v = meta.get("scenario_version")
    if v is None:
        v = meta.get("version")
    if isinstance(meta.get("scenario"), dict) and v is None:
        v = meta["scenario"].get("version")
    return v


def _load_run_meta(run_dir):
    p = os.path.join(run_dir, "run_meta.json")
    if not os.path.isfile(p):
        return None
    try:
        with open(p, "r", encoding="utf-8") as f:
            return json.load(f)
    except Exception:
        return {"_unreadable": p}


# ------------------------------------------------------------------ 快照读取
def resolve_snapshot_path(run_dir, file_ref):
    if not isinstance(file_ref, str) or not file_ref.strip():
        return None
    p = file_ref.replace("\\", "/")
    cands = []
    if os.path.isabs(p):
        cands.append(p)
    else:
        cands.append(os.path.join(run_dir, p))
        cands.append(os.path.join(run_dir, "snapshots", os.path.basename(p)))
    for c in cands:
        if os.path.isfile(c):
            return os.path.abspath(c)
    return None


def load_snapshot_file(path, ref_name=None, ref_key=None):
    """容忍：单节点对象 / {nodes:[...]} / {nodes:{key:node}} / 顶层 list。返回 (nodes_ordered_dict, top_unresolved, error)。"""
    try:
        with open(path, "r", encoding="utf-8") as f:
            top = json.load(f)
    except Exception as e:
        return {}, [], "snapshot 文件读取/解析失败 %s: %s" % (path, e)
    top_unresolved = []
    if isinstance(top, list):
        raw_nodes = top
    elif isinstance(top, dict) and "nodes" in top:
        raw_nodes = top["nodes"]
        u = top.get("unresolved")
        if isinstance(u, list):
            top_unresolved.extend(u)
        elif u:
            top_unresolved.append(u)
    else:
        raw_nodes = [top]
    if isinstance(raw_nodes, dict):
        items = []
        for k, n in raw_nodes.items():
            if isinstance(n, dict):
                n = dict(n)
                n.setdefault("key", k)
                items.append(n)
            else:
                items.append({"key": k, "value": n})
    elif isinstance(raw_nodes, list):
        items = raw_nodes
    else:
        return {}, top_unresolved, "snapshot.nodes 既不是数组也不是对象: %s" % path
    nodes = {}
    for i, n in enumerate(items):
        if not isinstance(n, dict):
            items_key = "node[%d]" % i
            n = {"key": items_key, "unresolved": "snapshot 节点不是对象", "raw": n}
        else:
            n = copy.deepcopy(n)
        key = n.get("key")
        if key in (None, ""):
            if len(items) == 1:
                key = ref_key or ref_name or os.path.splitext(os.path.basename(path))[0]
            else:
                key = n.get("path") or n.get("name") or "node[%d]" % i
        key = str(key)
        n["key"] = key
        base = key
        dup = 1
        while key in nodes:
            dup += 1
            key = "%s#dup%d" % (base, dup)
        if key != base:
            n["key"] = key
        nodes[key] = n
    # 真实探针（两端）快照带 schema/kind=snapshot；给节点贴只读上下文，供 raw-rich 适配器归一。
    rich = isinstance(top, dict) and (top.get("schema") == TRACE_SCHEMA or top.get("kind") == "snapshot")
    if rich:
        screen_h = None
        if isinstance(top.get("screen"), dict) and is_num(top["screen"].get("height")):
            screen_h = float(top["screen"]["height"])
        elif is_num(top.get("screenHeight")):
            screen_h = float(top["screenHeight"])
        screen_w = None
        if isinstance(top.get("screen"), dict) and is_num(top["screen"].get("width")):
            screen_w = float(top["screen"]["width"])
        for n in nodes.values():
            n["_wf_rich"] = True
            n["_wf_screen_h"] = screen_h
            n["_wf_screen_w"] = screen_w
    return nodes, top_unresolved, None


def collect_state(run):
    refs = [r for r in run["rows"] if r.get("kind") == "snapshot_ref"]
    occ = {}
    snaps = []
    for idx, ref in enumerate(refs):
        base = str(ref.get("name") or ref.get("marker") or ref.get("target") or ("snapshot#%d" % (idx + 1)))
        occ[base] = occ.get(base, 0) + 1
        sid = base if occ[base] == 1 else "%s#%d" % (base, occ[base])
        file_ref = ref.get("file")
        path = resolve_snapshot_path(run["run_dir"], file_ref)
        rec = {"id": sid, "name": base, "ref": ref, "file": file_ref, "path": path,
               "nodes": {}, "unresolved": [], "error": None, "truncated": bool(ref.get("truncated"))}
        if not file_ref:
            rec["error"] = "snapshot_ref 缺 file 字段"
        elif path is None:
            rec["error"] = "snapshot 文件不存在: %s" % file_ref
        else:
            nodes, unresolved, err = load_snapshot_file(path, base, ref.get("key"))
            rec.update({"nodes": nodes, "unresolved": unresolved, "error": err})
        snaps.append(rec)
    return {"snapshots": snaps, "by_id": {s["id"]: s for s in snaps},
            "trace_errors": [r for r in run["rows"] if r.get("kind") == "error"]}


# ------------------------------------------------------------------ 规格（容差/忽略/别名）
def _merge_numeric(dst, src, where):
    if not isinstance(src, dict):
        raise DiffError("%s 必须是对象" % where)
    for k, v in src.items():
        if not is_num(v) or v < 0 or not math.isfinite(float(v)):
            raise DiffError("%s.%s 必须是非负有限数值，实为 %r" % (where, k, v))
        dst[str(k)] = float(v)


def _parse_aliases(raw):
    out = []

    def add(path, o, r):
        out.append({"path": str(path), "oracle": str(o), "replica": str(r)})

    if not raw:
        return out
    if isinstance(raw, dict):
        for path, val in raw.items():
            if isinstance(val, dict) and "oracle" in val and "replica" in val:
                add(path, val["oracle"], val["replica"])
            elif isinstance(val, dict):
                for o, rs in val.items():
                    if isinstance(rs, list) and rs and not isinstance(rs[0], (list, dict)):
                        for r in rs:
                            add(path, o, r)
                    else:
                        add(path, o, rs)
            elif isinstance(val, list) and val:
                if len(val) == 2 and not isinstance(val[0], (list, dict)):
                    add(path, val[0], val[1])
                else:
                    for pair in val:
                        if isinstance(pair, dict) and "oracle" in pair and "replica" in pair:
                            add(path, pair["oracle"], pair["replica"])
                        elif isinstance(pair, (list, tuple)) and len(pair) == 2:
                            add(path, pair[0], pair[1])
                        else:
                            raise DiffError("allow_material_alias.%s 的列表项须为 [oracle,replica]" % path)
            else:
                raise DiffError("allow_material_alias.%s 格式不支持" % path)
    elif isinstance(raw, list):
        for i, item in enumerate(raw):
            if isinstance(item, dict) and "oracle" in item and "replica" in item:
                add(item.get("path", "*"), item["oracle"], item["replica"])
            elif isinstance(item, (list, tuple)) and len(item) == 3:
                add(item[0], item[1], item[2])
            else:
                raise DiffError("allow_material_alias[%d] 须为 {path,oracle,replica} 或 [path,oracle,replica]" % i)
    else:
        raise DiffError("allow_material_alias 须为对象或数组")
    return out


def load_spec(raw=None, raw_path=None):
    spec = {"tolerances": copy.deepcopy(DEFAULT_TOLERANCES), "timing": copy.deepcopy(DEFAULT_TIMING),
            "ignore": list(DEFAULT_IGNORE), "overrides": [], "allow_material_alias": [],
            "state_tolerances": copy.deepcopy(DEFAULT_STATE_TOLERANCES), "state_ignore": [], "state_overrides": [],
            "allow_cjk_font_fallback": False,
            "raw": raw, "path": raw_path, "sha256": (sha256_file(raw_path) if raw_path else None)}
    if raw is None:
        return spec
    if not isinstance(raw, dict):
        raise DiffError("spec JSON 顶层必须是对象")
    if "tolerances" in raw:
        _merge_numeric(spec["tolerances"], raw["tolerances"], "spec.tolerances")
    # 允许顶层直接写已知类别（方便小 spec）
    for k in list(DEFAULT_TOLERANCES):
        if k in raw:
            v = raw[k]
            if not is_num(v) or v < 0:
                raise DiffError("spec.%s 必须是非负数值" % k)
            spec["tolerances"][k] = float(v)
    t = raw.get("timing")
    if t is not None:
        _merge_numeric(spec["timing"], t, "spec.timing")
        if "tolerance_ms" in spec["timing"]:
            spec["timing"]["crossing_ms"] = spec["timing"]["tolerance_ms"]
    if "timing_ms" in raw:
        spec["timing"]["crossing_ms"] = float(raw["timing_ms"])
    if "ignore" in raw:
        if not isinstance(raw["ignore"], list) or not all(isinstance(x, str) for x in raw["ignore"]):
            raise DiffError("spec.ignore 必须是字符串列表")
        spec["ignore"] = list(dict.fromkeys(DEFAULT_IGNORE + raw["ignore"]))
    ov = raw.get("overrides", raw.get("tolerance_overrides", []))
    if isinstance(ov, dict):
        ov = [{"path": k, "tol": v} for k, v in ov.items()]
    if not isinstance(ov, list):
        raise DiffError("spec.overrides 必须是数组或 {path:tol} 对象")
    for i, rule in enumerate(ov):
        if not isinstance(rule, dict) or not isinstance(rule.get("path"), str):
            raise DiffError("spec.overrides[%d] 缺 path" % i)
        val = rule.get("tol", rule.get("abs", rule.get("value", rule.get("tolerance"))))
        if not is_num(val) or val < 0:
            raise DiffError("spec.overrides[%d] tol 必须是非负数值" % i)
        spec["overrides"].append({"path": rule["path"], "tol": float(val)})
    spec["allow_material_alias"] = _parse_aliases(raw.get("allow_material_alias"))
    # ---- 领域状态：state_tolerances{abs,rel} / state_ignore / state_overrides（只影响 domain_state 叶子）----
    st = raw.get("state_tolerances")
    if st is not None:
        if not isinstance(st, dict):
            raise DiffError("spec.state_tolerances 必须是对象 {abs,rel}")
        for k, v in st.items():
            if k not in ("abs", "rel"):
                raise DiffError("spec.state_tolerances 只支持 abs/rel，未知键 %r" % (k,))
            if not is_num(v) or not math.isfinite(float(v)) or float(v) < 0:
                raise DiffError("spec.state_tolerances.%s 必须是非负有限数值，实为 %r" % (k, v))
            spec["state_tolerances"][k] = float(v)
    if "state_ignore" in raw:
        if not isinstance(raw["state_ignore"], list) or not all(isinstance(x, str) and x for x in raw["state_ignore"]):
            raise DiffError("spec.state_ignore 必须是非空字符串列表")
        spec["state_ignore"] = list(dict.fromkeys(raw["state_ignore"]))
    sov = raw.get("state_overrides", [])
    if isinstance(sov, dict):
        sov = [{"path": k, "tol": v} for k, v in sov.items()]
    if not isinstance(sov, list):
        raise DiffError("spec.state_overrides 必须是数组或 {path:tol} 对象")
    for i, rule in enumerate(sov):
        if not isinstance(rule, dict) or not isinstance(rule.get("path"), str) or not rule["path"]:
            raise DiffError("spec.state_overrides[%d] 缺 path" % i)
        norm = {"path": rule["path"], "abs": None, "rel": None}
        val = rule.get("abs", rule.get("tol", rule.get("tolerance")))
        if val is not None:
            if not is_num(val) or not math.isfinite(float(val)) or float(val) < 0:
                raise DiffError("spec.state_overrides[%d].abs/tol 必须是非负有限数值" % i)
            norm["abs"] = float(val)
        if rule.get("rel") is not None:
            rv = rule["rel"]
            if not is_num(rv) or not math.isfinite(float(rv)) or float(rv) < 0:
                raise DiffError("spec.state_overrides[%d].rel 必须是非负有限数值" % i)
            norm["rel"] = float(rv)
        if norm["abs"] is None and norm["rel"] is None:
            raise DiffError("spec.state_overrides[%d] 需要 abs/tol 或 rel" % i)
        spec["state_overrides"].append(norm)
    # ---- 会话469：CJK 回退字体近似（NotoSerifCJK vs 原版 Pragati+回退）按设计方案 §七 必须「显式声明近似允许」 ----
    acf = raw.get("allow_cjk_font_fallback", False)
    if not isinstance(acf, bool):
        raise DiffError("spec.allow_cjk_font_fallback 必须是布尔值")
    spec["allow_cjk_font_fallback"] = acf
    return spec


def load_spec_file(path):
    try:
        with open(path, "r", encoding="utf-8") as f:
            raw = json.load(f)
    except Exception as e:
        raise DiffError("读取 spec 失败 %s: %s" % (path, e))
    return load_spec(raw, os.path.abspath(path))


def path_matches(pattern, rel, full):
    pat = str(pattern)
    for c in (rel, full):
        if fnmatch.fnmatchcase(c, pat):
            return True
        if not any(ch in pat for ch in "*?[]"):
            if c == pat or c.startswith(pat + ".") or c.startswith(pat + "["):
                return True
    return False


def is_ignored(rel, full, spec):
    return any(path_matches(p, rel, full) for p in spec["ignore"])


def override_tolerance(rel, full, spec):
    for rule in spec["overrides"]:
        if path_matches(rule["path"], rel, full):
            return rule["tol"]
    return None


def numeric_category(rel, full, spec):
    """返回 (类别, 容差)；整数计数/渲染顺序类别 exact tol=0。"""
    tol = spec["tolerances"]
    ov = override_tolerance(rel, full, spec)
    low = rel.lower()
    last = low.rsplit(".", 1)[-1]
    base = last.split("[", 1)[0]
    if base in ("charcount", "renderqueue", "renderorder", "rendersortorder", "sortingorder", "layers", "layer"):
        return ("exact_int", 0.0)
    if low.startswith("watch."):
        low_nw = low[len("watch."):]
    else:
        low_nw = low
    # alpha 字段
    if "alpha" in low_nw:
        cat = "alpha"
    elif low_nw.startswith("mat.") or ".mat." in ("." + low_nw):
        if base.endswith("color") or base.endswith("colour") or base in ("tint",):
            cat = "alpha" if (last.endswith("[3]") or low_nw.endswith("[3]")) else "color"
        elif (last.endswith("[3]") or low_nw.endswith("[3]")) and ("color" in low_nw or "tint" in low_nw):
            cat = "alpha"
        elif "tint" in low_nw or "color" in low_nw:
            cat = "alpha" if (base.endswith("[3]") or low_nw.endswith("[3]")) else "color"
        else:
            cat = "material"
    elif "tint" in low_nw or ("color" in base and not base.startswith("colorcount")):
        # tint[3]/color[3]/_FaceColor[3] 等 alpha 通道；其它颜色分量
        if base.endswith("[3]") or low_nw.endswith("[3]"):
            cat = "alpha"
        else:
            cat = "color"
    elif any(tok in low_nw for tok in GEOM_TOKENS):
        cat = "rect"
    elif "fontsize" in low_nw or re.search(r"(^|\.)text\.(min|max)($|\[)", low_nw):
        cat = "font_size"
    elif "ppumultiplier" in low_nw:
        cat = "float"
    else:
        cat = "float"
    return (cat, float(ov) if ov is not None else float(tol.get(cat, tol["float"])))


def normalize_matname(s):
    prev = None
    while prev != s:
        prev = s
        s = INSTANCE_RE.sub("", s)
    return s


def is_material_string_path(rel):
    low = rel.lower()
    return ("material" in low) or low.startswith("mat.name") or low.startswith("font.mat")


def alias_allowed(rel, full, o, r, spec):
    for a in spec["allow_material_alias"]:
        if path_matches(a["path"], rel, full) and o == a["oracle"] and r == a["replica"]:
            return True
    return False


# ------------------------------------------------------------------ raw-rich 探针适配（真实 ShellRuntime*Probe → 公共语义字段）
# 设计稿 §3.3 的统一节点形态（text/font/mat/image 嵌套）由合成/规范化探针直接产出，走原样比较。
# 但当前两端的 ShellRuntime*Probe 实际输出的是各自更丰富的原始观测：
#   oracle：扁平节点（activeSelf/rect/text/plain/fontInfo/mat/image/rawImage/visible_raw…）
#   replica：节点 + components[]（Label/ImageQuad/TMP_Text/Image/…），rect 在 screenRect、字体在组件内
# 直接按叶子对比会把「端实现差异的原始字段名」误报成成百上千条缺失。这里只做只读投影到一套公共字段：
#   visible_raw{activeSelf,activeInHierarchy,graphicEnabled,cgAlphaSelf,effectiveAlpha,renderQueue,rect[top-left px]}
#    text{raw,plain,fontStyle,fontSize,min,max,alignment,margin,color}
#    font{asset,sharedMaterial,runtimeMaterial,material,shader} + mat{_FaceColor,_OutlineWidth,…}
#    image{tint,texture,material,shader[,sprite,type,ppuMultiplier,preserveAspect]}
#    selection{interactable[,blocksRaycasts]}
# 原始 extra/components/color32/层号/实例 id 等不入公共判据，避免把 IL2CPP→C# 的实现细节当 UI 差异。
# replica screenRect 是 Unity 底左原点；oracle rect 是顶左原点 → 投影时按该端 Screen.height 翻 y。
TMP_MAT_KEYS = ("_FaceColor", "_OutlineColor", "_UnderlayColor", "_GlowColor", "_OutlineWidth",
                "_FaceDilate", "_GradientScale", "_ScaleRatioA", "_ScaleRatioB", "_ScaleRatioC", "_OutlineSoftness")


def is_raw_rich_node(node):
    if not isinstance(node, dict):
        return False
    if node.get("_wf_rich") is True:
        return True
    # 也支持调用方直接传入未落盘的探针节点（单测/嵌入）
    if isinstance(node.get("components"), list) and isinstance(node.get("visible_raw"), dict) and "activeSelf" in node:
        return True
    if isinstance(node.get("visible_raw"), dict) and "activeSelf" in node and "textKind" in node:
        return True
    if isinstance(node.get("visible_raw"), dict) and "activeSelf" in node and isinstance(node.get("rect_raw"), list):
        return True
    return False


def _num_list(v, n):
    return isinstance(v, (list, tuple)) and len(v) >= n and all(is_num(x) and math.isfinite(float(x)) for x in v[:n])


def _is_compat_probe_node(node):
    """新版 oracle（2026-12-26 23:02 后源码）与 replica 都输出同构 components[] + visible_raw(effectiveAlpha)。"""
    if not isinstance(node, dict):
        return False
    comps = node.get("components")
    v = node.get("visible_raw")
    # 空 components[]（纯 Transform/GameObject 节点）也算 compat：新 oracle 同样输出 screenRect + effectiveAlpha 键
    return (isinstance(comps, list) and isinstance(v, dict)
            and ("effectiveAlpha" in v or "cgAlphaChain" in v) and "screenRect" in node)


def _rep_components(node):
    c = node.get("components") if isinstance(node, dict) else None
    if isinstance(c, list):
        return [x for x in c if isinstance(x, dict) and isinstance(x.get("type"), str)]
    return []


def _rep_comp(node, typ):
    for c in _rep_components(node):
        if c.get("type") == typ:
            return c
    return None


def _rep_text_comp(node):
    if not isinstance(node, dict):
        return None
    k = node.get("kind")
    if k == "Label":
        c = _rep_comp(node, "Label")
        if c is not None:
            return c
    if k == "TMP":
        c = _rep_comp(node, "TMP_Text")
        if c is not None:
            return c
    c = _rep_comp(node, "Label")
    if c is not None:
        return c
    for c in _rep_components(node):
        if c.get("type") in ("Label", "TMP_Text"):
            return c
    # 新版 oracle / replica 的旧式 UGUI Text 走 Graphic 组件（含 text/plain/fontStyle 等字段）
    for c in _rep_components(node):
        if c.get("type") == "Graphic" and isinstance(c.get("text"), str) and isinstance(c.get("plain"), str):
            return c
    return None


def _rep_image_comp(node):
    """返回 (组件类型, 组件字典)；按节点 kind 优先，其次 scan components。"""
    if not isinstance(node, dict):
        return None, None
    k = node.get("kind")
    order = []
    if k in ("Image", "ImageQuad", "RawImage", "Graphic"):
        order.append(k)
    for t in ("Image", "ImageQuad", "RawImage", "Graphic"):
        if t not in order:
            order.append(t)
    for t in order:
        c = _rep_comp(node, t)
        if c is not None:
            return t, c
    return None, None


def _canon_visible_raw(node, side):
    v = node.get("visible_raw") if isinstance(node.get("visible_raw"), dict) else {}
    out = {}
    for k in ("activeSelf", "activeInHierarchy", "graphicEnabled", "cgAlphaSelf"):
        if k in v:
            out[k] = v[k]
    if side == "oracle":
        rq = v.get("renderQueue")
        if rq is None:
            rq = node.get("renderQueue")
        if rq is not None:
            out["renderQueue"] = rq
        cp = v.get("cgAlphaProduct")
        ca = v.get("colorAlpha")
        eff = None
        if is_num(cp) and is_num(ca):
            eff = float(cp) * float(ca)
        elif node.get("canvasGroup") is not None and is_num(cp):
            eff = float(cp)
        if eff is not None and math.isfinite(eff):
            out["effectiveAlpha"] = eff
        rect = v.get("rect")
        if _num_list(rect, 4):
            out["rect"] = [float(x) for x in rect[:4]]
    else:
        rq = v.get("renderQueue")
        if rq is not None:
            out["renderQueue"] = rq
        if is_num(v.get("effectiveAlpha")) and math.isfinite(float(v["effectiveAlpha"])):
            out["effectiveAlpha"] = float(v["effectiveAlpha"])
        sr = node.get("screenRect")
        sh = node.get("_wf_screen_h")
        if _num_list(sr, 4) and is_num(sh):
            x, y, w, h = [float(z) for z in sr[:4]]
            # Unity 屏幕像素原点左下、y 向上；oracle rect 原点左上 → 用该截图/窗口的实际 Screen.height 翻 y
            out["rect"] = [x, float(sh) - (y + h), w, h]
    return out


def _canon_text_raw(node, side):
    if side == "oracle":
        is_text = node.get("textKind") in ("TMP", "LegacyText") or "plain" in node or "plainText" in node
        if not is_text:
            return None
        out = {}
        if isinstance(node.get("text"), str):
            out["raw"] = node["text"]
        plain = node.get("plain", node.get("plainText"))
        if isinstance(plain, str):
            out["plain"] = plain
        if isinstance(node.get("fontStyle"), str):
            out["fontStyle"] = node["fontStyle"]
        for dst, src in (("fontSize", "fontSize"), ("min", "fontSizeMin"), ("max", "fontSizeMax")):
            if is_num(node.get(src)):
                out[dst] = float(node[src])
        if isinstance(node.get("alignment"), str):
            out["alignment"] = node["alignment"]
        mg = node.get("margin")
        if _num_list(mg, 4):
            out["margin"] = [float(x) for x in mg[:4]]
        col = node.get("textColor")
        if not _num_list(col, 4):
            col = node.get("color")
        if _num_list(col, 4):
            out["color"] = [float(x) for x in col[:4]]
        return out or None
    comp = _rep_text_comp(node)
    if comp is None or comp.get("type") not in ("Label", "TMP_Text", "Graphic"):
        return None
    out = {}
    if isinstance(comp.get("text"), str):
        out["raw"] = comp["text"]
    if isinstance(comp.get("plain"), str):
        out["plain"] = comp["plain"]
    if isinstance(comp.get("fontStyle"), str):
        out["fontStyle"] = comp["fontStyle"]
    for dst in ("fontSize", "fontSizeMin", "fontSizeMax"):
        if is_num(comp.get(dst)):
            out[{"fontSizeMin": "min", "fontSizeMax": "max"}.get(dst, dst)] = float(comp[dst])
    if isinstance(comp.get("fontSize"), int) and comp.get("type") == "Graphic":
        out["fontSize"] = float(comp["fontSize"])
    al = comp.get("alignmentName") if comp.get("type") == "Label" else comp.get("alignment")
    if not isinstance(al, str):
        al = comp.get("alignment") if isinstance(comp.get("alignment"), str) else comp.get("alignmentName")
    if isinstance(al, str):
        out["alignment"] = al
    mg = comp.get("marginRaw") if comp.get("type") == "Label" else comp.get("margin")
    if not _num_list(mg, 4):
        mg = comp.get("marginPx") if comp.get("type") == "Label" else None
    if _num_list(mg, 4):
        out["margin"] = [float(x) for x in mg[:4]]
    if _num_list(comp.get("color"), 4):
        out["color"] = [float(x) for x in comp["color"][:4]]
    return out or None


def _canon_font_mat_raw(node, side):
    out = {}
    if side == "oracle":
        fi = node.get("fontInfo")
        if isinstance(fi, dict):
            f = {}
            for k in ("asset", "sharedMaterial", "runtimeMaterial", "shader"):
                if fi.get(k) is not None:
                    f[k] = fi[k]
            if isinstance(node.get("material"), str) and node.get("material"):
                f["material"] = node["material"]          # oracle: TMP 有效材质（含实例优先）
            if f:
                out["font"] = f
        m = node.get("mat")
        if isinstance(m, dict):
            mm = {k: m[k] for k in TMP_MAT_KEYS if k in m and m[k] is not None}
            if mm:
                out["mat"] = mm
        return out
    comp = _rep_text_comp(node)
    if comp is None or comp.get("type") not in ("Label", "TMP_Text"):
        return out
    font = comp.get("font")
    if isinstance(font, dict):
        f = {k: font[k] for k in ("asset", "sharedMaterial", "runtimeMaterial", "shader", "material") if font.get(k) is not None}
        if f:
            out["font"] = f
    m = comp.get("mat")
    if isinstance(m, dict):
        mm = {k: m[k] for k in TMP_MAT_KEYS if k in m and m[k] is not None}
        if mm:
            out["mat"] = mm
    return out


def _mat_name(comp_mat):
    if isinstance(comp_mat, dict):
        n = comp_mat.get("name")
        sh = comp_mat.get("shader")
        return n, sh
    return None, None


def _canon_image_raw(node, side, peer_node=None):
    if side == "oracle":
        im = node.get("image")
        if isinstance(im, dict):
            # 对端是自绘 ImageQuad（无 uGUI Image 的 sprite/type/ppu/preserveAspect 语义）→ 只比渲染参数字段
            pkind, _pc = _rep_image_comp(peer_node) if isinstance(peer_node, dict) else (None, None)
            limited = pkind in ("ImageQuad", "Graphic")
            keys = ("texture", "tint", "material", "shader") if limited else (
                "sprite", "texture", "tint", "material", "shader", "type", "ppuMultiplier", "preserveAspect")
            out = {k: im[k] for k in keys if k in im and im[k] is not None}
            return out or None
        ri = node.get("rawImage")
        if isinstance(ri, dict):
            out = {}
            if ri.get("texture") is not None:
                out["texture"] = ri["texture"]
            if ri.get("color") is not None:
                out["tint"] = ri["color"]
            if ri.get("material") is not None:
                out["material"] = ri["material"]
            if ri.get("shader") is not None:
                out["shader"] = ri["shader"]
            return out or None
        return None
    typ, comp = _rep_image_comp(node)
    if comp is None:
        return None
    out = {}
    if typ == "Image":
        mname, msh = _mat_name(comp.get("material"))
        pairs = (("sprite", comp.get("sprite")), ("texture", comp.get("spriteTexture")), ("tint", comp.get("color")),
                 ("material", mname), ("shader", msh), ("type", comp.get("imageType")),
                 ("ppuMultiplier", comp.get("pixelsPerUnitMultiplier")), ("preserveAspect", comp.get("preserveAspect")))
        for k, v in pairs:
            if v is not None:
                out[k] = v
        return out or None
    if typ == "ImageQuad":
        mname, msh = _mat_name(comp.get("material"))
        pairs = (("texture", comp.get("texture")), ("tint", comp.get("tint")), ("material", mname), ("shader", msh))
        for k, v in pairs:
            if v is not None:
                out[k] = v
        return out or None
    if typ in ("RawImage", "Graphic"):
        mname, msh = _mat_name(comp.get("material"))
        pairs = (("texture", comp.get("texture")), ("tint", comp.get("color")), ("material", mname), ("shader", msh))
        for k, v in pairs:
            if v is not None:
                out[k] = v
        return out or None
    return None


def _canon_selection_raw(node, side):
    out = {}
    if side == "oracle":
        if isinstance(node.get("interactable"), bool):
            out["interactable"] = node["interactable"]
        if isinstance(node.get("blocksRaycasts"), bool):
            out["blocksRaycasts"] = node["blocksRaycasts"]
        return out or None
    sel = _rep_comp(node, "Selectable")
    cg = _rep_comp(node, "CanvasGroup")
    if sel is not None and isinstance(sel.get("interactable"), bool):
        out["interactable"] = sel["interactable"]
    elif cg is not None and isinstance(cg.get("interactable"), bool):
        out["interactable"] = cg["interactable"]
    if cg is not None and isinstance(cg.get("blocksRaycasts"), bool):
        out["blocksRaycasts"] = cg["blocksRaycasts"]
    return out or None


def canonicalize_node(node, side, peer_node=None):
    """把真实探针 raw-rich 节点投影为公共语义字段；已是 §3.3 规范形态的合成/规范化节点原样返回。

    当前 oracle 探针（更新后）也输出 components[] 与 replica 同构，此时两端走同一投影路径；
    仅旧版 oracle 扁平节点（无 dict components）走 oracle 专用分支。replica peer 始终是 components 形态。
    """
    if not is_raw_rich_node(node):
        return node
    compat = _is_compat_probe_node(node)
    cside = "replica" if compat else side          # compat oracle 与 replica 共用 components/visible_raw 口径
    raw_view = node
    if compat and side == "oracle" and not isinstance(raw_view.get("kind"), str):
        raw_view = dict(raw_view, kind="")
    out = {"key": node.get("key")}
    vis = _canon_visible_raw(raw_view, cside)
    if vis:
        out["visible_raw"] = vis
    txt = _canon_text_raw(raw_view, cside)
    if txt is not None:
        out["text"] = txt
    out.update(_canon_font_mat_raw(raw_view, cside))
    img = _canon_image_raw(raw_view, cside, peer_node if side == "oracle" else None)
    if img and side == "oracle" and compat and isinstance(peer_node, dict):
        # 新版 oracle 的 UGUI Image 组件字段齐全；若 replica 对端用自绘 ImageQuad/Graphic，则只比公共渲染参数
        ptyp, _pc = _rep_image_comp(peer_node)
        if ptyp in ("ImageQuad", "Graphic"):
            img = {k: img[k] for k in ("texture", "tint", "material", "shader") if k in img}
    if img:
        out["image"] = img
    sel = _canon_selection_raw(raw_view, cside)
    if sel:
        out["selection"] = sel
    return out


# ------------------------------------------------------------------ 会话469：真双端 raw-rich 节点的「纯表示差异」归一化
# 背景：s448 真双端 General（oracle=原版 uGUI/IL2CPP，replica=D4 自绘 Label/ImageQuad）equal93/diff36，逐条取证：
#   ① 纯表示差异（可归一为 equal）：replica 自绘布局世界单位 vs 屏幕像素；UGUI Image.sprite/spriteTexture
#      与自绘 ImageQuad.texture 的源贴图身份；UGUI 默认 UI 材质 vs 自绘默认 Sprites/Default；已知字体图集
#      派生材质参数（仅显式 allow_cjk_font_fallback 时）。
#   ② 测量对象不同（不得算 equal，记 unresolved）：renderQueue 跨栈绝对档；oracle TMP 布局框 vs replica Label
#      字形外框估算；oracle uGUI fontSize(设计px) vs replica Label 内部 TMP fontSize 单位。
#   只作用于 raw-rich 真实探针形态；合成 canonical 节点不受影响。equalize 规则在 JSON entry.normalization 留溯源。
LAYOUT_WORLD_DESIGN_HEIGHT = 10.0      # LayoutSpace.cs：可见高度恒 10 世界单位（正交相机 orthoSize=5）
CJK_FONT_APPROX_PAIR = ("Pragati-Regular SDF", "NotoSerifCJK-Regular SDF")
KNOWN_FONT_ATLAS_PARAMS = {
    "Pragati-Regular SDF": {"_GradientScale": 21.0, "_ScaleRatioA": 0.95238096, "_ScaleRatioB": 0.89285713, "_ScaleRatioC": 0.89285713,
                            "_sharedMaterial": "Pragati-Regular Atlas Material"},
    "NotoSerifCJK-Regular SDF": {"_GradientScale": 6.0, "_ScaleRatioA": 0.8333333, "_ScaleRatioB": 1.0, "_ScaleRatioC": 0.6770833,
                                 "_sharedMaterial": "NotoSerifCJK-Regular SDF Material"},
}
ATLAS_DERIVED_MAT_KEYS = ("_GradientScale", "_ScaleRatioA", "_ScaleRatioB", "_ScaleRatioC")
TMP_STYLE_MAT_KEYS = ("_FaceColor", "_OutlineColor", "_UnderlayColor", "_OutlineWidth", "_FaceDilate", "_OutlineSoftness")


def _wf_add_note(node, path, rule, action, basis, raw_oracle=None, raw_replica=None, normalized=None, message=None):
    if not isinstance(node, dict):
        return
    node.setdefault("_wf_norm", {})[path] = {"rule": rule, "action": action, "basis": basis, "raw_oracle": raw_oracle,
                                             "raw_replica": raw_replica, "normalized": normalized, "message": message}


def _wf_raw_comp(raw, typ):
    if isinstance(raw, dict) and isinstance(raw.get("components"), list):
        for c in raw["components"]:
            if isinstance(c, dict) and c.get("type") == typ:
                return c
    return None


def _wf_replica_layout_screen_rect(raw_r):
    """识别 replica 自绘布局节点：screenRect 仍是 LayoutSpace 世界单位（未投影成像素）。

    s448 General d3.window.area：replica rawWorld.center=[0.04416656,-0.03874993]、size=[10.62,7.025666]、lossyScale=[1,1,1]，
    screenRect=[-5.265833,-3.551583,10.62,7.025666] == rawWorld 左下角+尺寸。LayoutSpace.cs：世界原点=屏幕中心、可见高恒 10
    世界单位 ⇒ px/单位=screen_h/10=90。投影后 [326.075,137.3325,955.8,632.31] 与 oracle 实测 [326.077,137.329,955.795,632.313] 在 0.05px 内。
    Label/ImageQuad 的 screenRect 已是投影像素（不与 rawWorld 世界数值重合）不命中；世界坐标真偏了投影后照常报 diff。
    """
    if not isinstance(raw_r, dict) or raw_r.get("screenRectEstimated") is not False:
        return None
    sr, rw = raw_r.get("screenRect"), raw_r.get("rawWorld")
    if not _num_list(sr, 4) or not isinstance(rw, dict):
        return None
    cen, size, ls = rw.get("center"), rw.get("size"), rw.get("lossyScale")
    if not _num_list(cen, 2) or not _num_list(size, 2) or not _num_list(ls, 3):
        return None
    if size[0] <= 0 or size[1] <= 0 or any(abs(float(v) - 1.0) > 1e-3 for v in ls[:3]):
        return None

    def near(a, b, scale):
        return abs(float(a) - float(b)) <= 1e-3 * max(1.0, abs(float(scale)))

    if not (near(sr[0], cen[0] - size[0] / 2.0, size[0]) and near(sr[1], cen[1] - size[1] / 2.0, size[1])
            and near(sr[2], size[0], size[0]) and near(sr[3], size[1], size[1])):
        return None
    return [float(v) for v in sr[:4]]


def _wf_vec_close(a, b, tol_rgb, tol_a=None):
    if not (_num_list(a, 4) and _num_list(b, 4)):
        return False
    tol_a = tol_rgb if tol_a is None else tol_a
    for i in range(4):
        if abs(float(a[i]) - float(b[i])) > (tol_a if i == 3 else tol_rgb) + 1e-12:
            return False
    return True


def apply_representation_normalizations(can_o, can_r, raw_o, raw_r, spec):
    """对一对 raw-rich 节点做跨端表示归一化（只改 canonical 副本并留 _wf_norm；不改 raw 输入）。"""
    if not (isinstance(raw_o, dict) and isinstance(raw_r, dict) and is_raw_rich_node(raw_o) and is_raw_rich_node(raw_r)):
        return can_o, can_r
    can_o, can_r = copy.deepcopy(can_o), copy.deepcopy(can_r)
    tol_m = float(spec["tolerances"].get("material", 1.0 / 255.0))
    tol_c = float(spec["tolerances"].get("color", 1.0 / 255.0))
    tol_a = float(spec["tolerances"].get("alpha", 0.002))
    # ---------- R1 replica 自绘布局世界单位 → 屏幕像素 ----------
    local = _wf_replica_layout_screen_rect(raw_r)
    sh, sw = raw_r.get("_wf_screen_h"), raw_r.get("_wf_screen_w")
    ro_v = can_o.get("visible_raw") if isinstance(can_o.get("visible_raw"), dict) else {}
    rr_v = can_r.get("visible_raw") if isinstance(can_r.get("visible_raw"), dict) else {}
    if local is not None and is_num(sh) and is_num(sw) and float(sh) > 0 and _num_list(ro_v.get("rect"), 4) and _num_list(rr_v.get("rect"), 4):
        H, W = float(sh), float(sw)
        k = H / LAYOUT_WORLD_DESIGN_HEIGHT
        old = list(rr_v["rect"])
        x, y, w, h = local
        x_bl, y_bl = W / 2.0 + x * k, H / 2.0 + y * k
        new = [x_bl, H - (y_bl + h * k), w * k, h * k]
        rr_v["rect"] = new
        basis = "LayoutSpace.cs：正交相机 orthoSize=DesignHeight/2=5 ⇒ 可见高恒 10 世界单位；px/单位=screen_h/10=%g；屏幕中心=世界原点" % k
        for i in range(4):
            _wf_add_note(can_r, "visible_raw.rect[%d]" % i, "replica_layout_world_units_to_screen_px", "equalize", basis,
                         raw_oracle=ro_v["rect"][i], raw_replica=old[i], normalized=new[i])
    # ---------- R2 UGUI Image.sprite 身份 ↔ ImageQuad.texture（oracle spriteTexture 是打包图集名） ----------
    o_img, r_quad = _wf_raw_comp(raw_o, "Image"), _wf_raw_comp(raw_r, "ImageQuad")
    img_o = can_o.get("image") if isinstance(can_o.get("image"), dict) else None
    img_r = can_r.get("image") if isinstance(can_r.get("image"), dict) else None
    if o_img is not None and r_quad is not None and img_o is not None and img_r is not None:
        osprite, otex, rtex = o_img.get("sprite"), o_img.get("spriteTexture"), r_quad.get("texture")
        if (isinstance(osprite, str) and isinstance(otex, str) and osprite and otex and osprite != otex
                and isinstance(rtex, str) and rtex == osprite and img_o.get("texture") == otex):
            img_o["texture"] = osprite
            _wf_add_note(can_o, "image.texture", "ugui_sprite_identity_vs_imagequad_texture", "equalize",
                         "oracle UGUI Image：sprite=%r（源贴图身份）/ spriteTexture=%r（打包图集名）；replica ImageQuad 直接以源贴图名 %r 绘制 ⇒ 同一贴图，比源贴图身份" % (osprite, otex, rtex),
                         raw_oracle=otex, raw_replica=rtex, normalized=osprite)
    # ---------- R3 UGUI 默认 UI 材质/着色器 ↔ 自绘 ImageQuad 默认 Sprites/Default（贴图身份与 tint 已一致才生效） ----------
    if o_img is not None and r_quad is not None and img_o is not None and img_r is not None:
        om, rm = o_img.get("material"), r_quad.get("material")
        if isinstance(om, dict) and isinstance(rm, dict):
            on, osh, rn, rsh = om.get("name"), om.get("shader"), rm.get("name"), rm.get("shader")
            same_tex = img_o.get("texture") is not None and img_o.get("texture") == img_r.get("texture")
            if (on == "Default UI Material" and osh == "UI/Default" and rn == "Sprites/Default" and rsh == "Sprites/Default"
                    and same_tex and _wf_vec_close(img_o.get("tint"), img_r.get("tint"), tol_c, tol_a)):
                for fld, ov, rv in (("material", on, rn), ("shader", osh, rsh)):
                    if img_o.get(fld) == ov and img_r.get(fld) == rv:
                        img_r[fld] = ov
                        _wf_add_note(can_r, "image." + fld, "ugui_default_ui_material_vs_imagequad_sprites_default", "equalize",
                                     "oracle UGUI Image 用内置 Default UI Material/UI/Default；replica 自绘 ImageQuad 用内置 Sprites/Default 网格着色器；贴图身份与 tint 已一致 ⇒ 同一白模精灵绘制的渲染栈默认件，只接受这一对精确默认名",
                                     raw_oracle=ov, raw_replica=rv, normalized=ov)
    # ---------- R4 renderQueue：跨渲染栈绝对队列不可比（不判 equal，记 unresolved） ----------
    def _raw_rq(raw):
        v = raw.get("visible_raw")
        return v.get("renderQueue") if isinstance(v, dict) else None
    rq_o, rq_r = _raw_rq(raw_o), _raw_rq(raw_r)
    if is_num(rq_o) and is_num(rq_r) and float(rq_o) != float(rq_r) and "renderQueue" in ro_v and "renderQueue" in rr_v:
        _wf_add_note(can_o, "visible_raw.renderQueue", "cross_stack_render_queue_not_comparable", "not_comparable",
                     "oracle uGUI 画布内各 Graphic 同用内置队列(3000)，先后由 hierarchy 决定；replica 自绘无层级排序，用绝对档（SettingsWindow.cs QShade 3130…QBadge 3136）。跨栈绝对数值不可直接比 ⇒ 未决（非 equal、非真实 UI 差异）；相对层级需同栈断言/截图",
                     raw_oracle=rq_o, raw_replica=rq_r,
                     message="renderQueue oracle=%s(replica=%s)：跨渲染栈绝对队列不可比（不等、不忽略）" % (rq_o, rq_r))
    # ---------- R5 replica Label 的 screenRect 是实测字形外框估算，oracle 是 RectTransform 布局框 ----------
    r_label = _wf_raw_comp(raw_r, "Label")
    if r_label is not None and isinstance(can_o.get("text"), dict) and isinstance(can_r.get("text"), dict):
        rw = raw_r.get("rawWorld")
        est = raw_r.get("screenRectEstimated") is True or (isinstance(rw, dict) and "Label._tmpW" in str(rw.get("source", "")))
        if est and _num_list(ro_v.get("rect"), 4) and _num_list(rr_v.get("rect"), 4):
            orect, rrect = ro_v["rect"], rr_v["rect"]
            for i in range(4):
                _wf_add_note(can_o, "visible_raw.rect[%d]" % i, "replica_label_glyph_bounds_vs_ugui_layout_rect", "not_comparable",
                             "oracle rect=TMP 所在 RectTransform 布局框(会被拉伸/对齐撑满容器)；replica screenRectEstimated=true，为 Label._tmpW/_tmpH 实测字形外框估算。测量对象不同（oracle w=%.3f vs replica w=%.3f），不可判 equal；位置/字宽真实缺陷应由渲染像素或 replica 自测断言把关" % (float(orect[2]), float(rrect[2])),
                             raw_oracle=orect[i], raw_replica=rrect[i],
                             message="Label rect[%d] oracle=%.4f(布局框) vs replica=%.4f(字形外框估算)：测量对象不同不可比" % (i, float(orect[i]), float(rrect[i])))
    # ---------- R6 replica Label 内部 TMP 字号单位 vs oracle uGUI 画布设计 px ----------
    if r_label is not None and is_num(r_label.get("fontSize")) and is_num(r_label.get("fontPxNow")):
        to, tr = can_o.get("text"), can_r.get("text")
        if isinstance(to, dict) and isinstance(tr, dict):
            for fld in ("fontSize", "min", "max"):
                if is_num(to.get(fld)) and is_num(tr.get(fld)):
                    _wf_add_note(can_o, "text." + fld, "replica_label_tmp_units_vs_ugui_design_px", "not_comparable",
                                 "oracle 报 uGUI TMP m_fontSize/Min/Max（画布设计 px，如 55/4/55）；replica 报自绘 Label 内部 TMP fontSize（Label.cs FontSizeToPxNow=fontSize×EmPerFontSize×PxPerWorld，raw fontPxNow=%s）；内部值→设计 px 还需窗口缩放（快照未暴露），不能通用硬编码倍率 ⇒ 未决（非 equal、不冒充真实字号差异）" % _vfmt(r_label.get("fontPxNow")),
                                 raw_oracle=to.get(fld), raw_replica=tr.get(fld),
                                 message="Label text.%s oracle=%s(设计px) vs replica=%s(内部TMP单位, fontPxNow=%s)：量纲不可通用换算，不可比" % (fld, _vfmt(to.get(fld)), _vfmt(tr.get(fld)), _vfmt(r_label.get("fontPxNow"))))
    # ---------- R7 显式允许的 CJK 回退字体近似：NotoSerifCJK ≡ Pragati+回退（仅 spec.allow_cjk_font_fallback=true） ----------
    if spec.get("allow_cjk_font_fallback") is True and r_label is not None and isinstance(can_o.get("font"), dict) and isinstance(can_r.get("font"), dict):
        fo, fr = can_o["font"], can_r["font"]
        if r_label.get("actualFace") == "Cjk" and fo.get("asset") == CJK_FONT_APPROX_PAIR[0] and fr.get("asset") == CJK_FONT_APPROX_PAIR[1]:
            basis_font = "spec.allow_cjk_font_fallback=true：oracle Pragati-Regular SDF 遇汉字走工程 CJK 回退；replica 自绘 Label.ActualFace=Cjk 直接用 NotoSerifCJK-Regular SDF（设计 §七：CJK 回退 Noto 属已知近似，须显式声明才允许）"
            fr["asset"] = fo["asset"]
            _wf_add_note(can_r, "font.asset", "cjk_font_fallback_alias", "equalize", basis_font, raw_oracle=fo["asset"], raw_replica=CJK_FONT_APPROX_PAIR[1], normalized=fo["asset"])
            for fld in ("sharedMaterial", "material"):
                ov, rv = fo.get(fld), fr.get(fld)
                if isinstance(ov, str) and isinstance(rv, str) and ov == KNOWN_FONT_ATLAS_PARAMS["Pragati-Regular SDF"]["_sharedMaterial"] and normalize_matname(rv) == KNOWN_FONT_ATLAS_PARAMS["NotoSerifCJK-Regular SDF"]["_sharedMaterial"]:
                    fr[fld] = ov
                    _wf_add_note(can_r, "font." + fld, "cjk_font_fallback_material_alias", "equalize", basis_font + "；材质名随字体图集：Pragati-Regular Atlas Material ↔ NotoSerifCJK-Regular SDF Material（仅这两个内置字体图集默认材质）", raw_oracle=ov, raw_replica=rv, normalized=ov)
            if fo.get("shader") == "TextMeshPro/Distance Field" and fr.get("shader") == "TextMeshPro/Mobile/Distance Field":
                fr["shader"] = fo["shader"]
                _wf_add_note(can_r, "font.shader", "cjk_font_fallback_tmp_mobile_shader_variant", "equalize", basis_font + "；replica 自绘 Label 用 TMP Mobile/Distance Field 变体、oracle UGUI 用 Distance Field，同族距离场着色器 ⇒ 随字体别名一并归一", raw_oracle=fo["shader"], raw_replica="TextMeshPro/Mobile/Distance Field", normalized=fo["shader"])
            mo, mr = can_o.get("mat"), can_r.get("mat")
            if isinstance(mo, dict) and isinstance(mr, dict):
                style_ok = True
                for k in TMP_STYLE_MAT_KEYS:
                    a, b = mo.get(k), mr.get(k)
                    if a is None or b is None:
                        continue
                    if isinstance(a, list) and isinstance(b, list):
                        if not _wf_vec_close(a, b, tol_c, tol_a):
                            style_ok = False
                    elif is_num(a) and is_num(b):
                        if abs(float(a) - float(b)) > tol_m + 1e-12:
                            style_ok = False
                    elif a != b:
                        style_ok = False
                known_o, known_r = KNOWN_FONT_ATLAS_PARAMS["Pragati-Regular SDF"], KNOWN_FONT_ATLAS_PARAMS["NotoSerifCJK-Regular SDF"]
                if style_ok:
                    for k in ATLAS_DERIVED_MAT_KEYS:
                        a, b = mo.get(k), mr.get(k)
                        if not (is_num(a) and is_num(b)) or abs(float(a) - float(b)) <= tol_m:
                            continue
                        if abs(float(a) - known_o[k]) <= max(tol_m, 1e-4) and abs(float(b) - known_r[k]) <= max(tol_m, 1e-4):
                            mr[k] = a
                            _wf_add_note(can_r, "mat." + k, "cjk_font_fallback_atlas_derived_material", "equalize", basis_font + "；_GradientScale/_ScaleRatio* 是 TMP 字体图集的 SDF 梯度/尺度比（Pragati 21/.9524/.8929/.8929 vs Noto 6/.8333/1/.6771，s448 两端实读），非设计着色；仅当着色参数 _FaceColor/_OutlineColor/_UnderlayColor/_OutlineWidth/_FaceDilate/_OutlineSoftness 全一致且两端值均等于内置图集真值时才随字体别名归一", raw_oracle=a, raw_replica=b, normalized=a)
    return can_o, can_r


# ------------------------------------------------------------------ 字段比较
def flatten_node(obj, prefix="", out=None):
    if out is None:
        out = {}
    if isinstance(obj, dict):
        if not obj:
            out[prefix] = {}
        else:
            for k, v in obj.items():
                p = ("%s.%s" % (prefix, k)) if prefix else str(k)
                flatten_node(v, p, out)
    elif isinstance(obj, (list, tuple)):
        if not obj:
            out[prefix] = []
        else:
            for i, v in enumerate(obj):
                flatten_node(v, "%s[%d]" % (prefix, i), out)
    else:
        out[prefix] = obj
    return out


def _unavailable_value(v):
    if isinstance(v, str):
        low = v.strip().lower()
        if low in ("unavailable", "unavailable_modded", "unresolved", "not_available", "n/a"):
            return True
        if low.startswith("unavailable:") or low.startswith("unavailable_"):
            return True
    return False


def _field_entry(snap, key, path, o, r, diff, tol, rule, verdict, opresent=True, rpresent=True, cat=None):
    return {"kind": "field", "snapshot": snap, "key": key, "path": path, "oracle": o, "replica": r,
            "oracle_present": opresent, "replica_present": rpresent, "diff": diff, "tolerance": tol,
            "tolerance_category": cat, "rule": rule, "verdict": verdict}


def compare_node_fields(snap_id, key, node_o, node_r, spec):
    norm_o = node_o.get("_wf_norm") if isinstance(node_o.get("_wf_norm"), dict) else {}
    norm_r = node_r.get("_wf_norm") if isinstance(node_r.get("_wf_norm"), dict) else {}
    flat_o = flatten_node({k: v for k, v in node_o.items() if k not in ("key", "_wf_norm")})
    flat_r = flatten_node({k: v for k, v in node_r.items() if k not in ("key", "_wf_norm")})
    paths = list(dict.fromkeys(list(flat_o.keys()) + list(flat_r.keys())))
    entries = []
    for path in paths:
        full = "%s.%s" % (key, path)
        note = norm_o.get(path) or norm_r.get(path)
        if note is not None and note.get("action") == "not_comparable":
            ent = _field_entry(snap_id, key, path, flat_o.get(path), flat_r.get(path), None, None, note["rule"], "unresolved",
                               path in flat_o, path in flat_r)
            ent["message"] = note.get("message") or note.get("basis")
            ent["normalization"] = {"rule": note["rule"], "action": "not_comparable", "basis": note.get("basis"),
                                    "raw_oracle": note.get("raw_oracle"), "raw_replica": note.get("raw_replica")}
            entries.append(ent)
            continue
        if is_ignored(path, full, spec):
            entries.append(_field_entry(snap_id, key, path, flat_o.get(path), flat_r.get(path), None, None,
                                        "ignored_metadata", "ignored", path in flat_o, path in flat_r))
            continue
        in_o, in_r = path in flat_o, path in flat_r
        if not in_r:
            entries.append(_field_entry(snap_id, key, path, flat_o[path], None, None, None, "missing_field",
                                        "missing_replica", True, False))
            continue
        if not in_o:
            entries.append(_field_entry(snap_id, key, path, None, flat_r[path], None, None, "extra_field",
                                        "missing_oracle", False, True))
            continue
        o, r = flat_o[path], flat_r[path]
        if _unavailable_value(o) or _unavailable_value(r):
            entries.append(_field_entry(snap_id, key, path, o, r, None, None, "unavailable_value",
                                        "unresolved", True, True))
            continue
        if isinstance(o, bool) or isinstance(r, bool):
            eq = isinstance(o, bool) and isinstance(r, bool) and o == r
            entries.append(_field_entry(snap_id, key, path, o, r, None, 0.0, "exact_bool",
                                        "equal" if eq else "diff", True, True, "exact"))
            continue
        if is_num(o) and is_num(r):
            cat, tol = numeric_category(path, full, spec)
            delta = float(o) - float(r)
            ok = abs(delta) <= tol + 1e-12
            entries.append(_field_entry(snap_id, key, path, o, r, delta, tol,
                                        "numeric:" + cat, "equal" if ok else "diff", True, True, cat))
            continue
        if isinstance(o, str) and isinstance(r, str):
            oo, rr = o, r
            rule = "exact_string"
            if is_material_string_path(path):
                oo, rr = normalize_matname(o), normalize_matname(r)
                rule = "material_name_instance_normalized"
            if oo == rr:
                entries.append(_field_entry(snap_id, key, path, o, r, None, 0.0, rule, "equal", True, True, "exact"))
            elif alias_allowed(path, full, o, r, spec) or alias_allowed(path, full, oo, rr, spec):
                entries.append(_field_entry(snap_id, key, path, o, r, None, 0.0, "allow_material_alias",
                                            "equal", True, True, "alias"))
            else:
                entries.append(_field_entry(snap_id, key, path, o, r, None, 0.0, "exact_string",
                                            "diff", True, True, "exact"))
            continue
        # None / 空容器 / 类型不一致：严格相等
        same_type = type(o) is type(r)
        eq = same_type and o == r
        entries.append(_field_entry(snap_id, key, path, o, r, None, 0.0, "exact_value",
                                    "equal" if eq else "diff", True, True, "exact"))
    # 归一化溯源：命中 equalize 规则的条目带 rule/raw_oracle/raw_replica/basis；只有真 equal 才换 rule 名
    for ent in entries:
        note = norm_o.get(ent.get("path")) or norm_r.get(ent.get("path"))
        if note is not None and note.get("action") == "equalize":
            ent["normalization"] = {"rule": note["rule"], "action": "equalize", "basis": note.get("basis"),
                                    "raw_oracle": note.get("raw_oracle"), "raw_replica": note.get("raw_replica")}
            if ent.get("verdict") == "equal":
                ent["rule"] = note["rule"]
    return entries


def derive_visible_est(node):
    vr = node.get("visible_raw") if isinstance(node, dict) else None
    if not isinstance(vr, dict):
        return None
    aih, ge, ea, rect = vr.get("activeInHierarchy"), vr.get("graphicEnabled"), vr.get("effectiveAlpha"), vr.get("rect")
    if not isinstance(aih, bool) or not isinstance(ge, bool) or not is_num(ea):
        return None
    if not isinstance(rect, (list, tuple)) or len(rect) < 4 or not all(is_num(x) for x in rect[:4]):
        return None
    area = float(rect[2]) * float(rect[3])
    return bool(aih and ge and float(ea) > 0.004 and area > 0.0)


def node_unresolved_reason(node):
    if not isinstance(node, dict):
        return "节点不是对象"
    u = node.get("unresolved")
    if u not in (None, False, "", [], {}):
        return str(u) if not isinstance(u, dict) else json.dumps(u, ensure_ascii=False)
    if node.get("error") not in (None, False, "", [], {}):
        return str(node.get("error"))
    st = node.get("status")
    if isinstance(st, str) and st.lower() in ("unresolved", "unavailable", "error"):
        return "status=" + st
    if node.get("available") is False:
        return "available=false"
    k = node.get("kind")
    if isinstance(k, str) and k.lower() in ("unresolved", "unavailable", "error"):
        return "kind=" + k
    return None


def _public_node(n):
    """去掉附在 raw-rich 节点上的内部上下文（_wf_*），避免写进报告。"""
    if not isinstance(n, dict):
        return n
    return {k: v for k, v in n.items() if not str(k).startswith("_wf_")}


def _meta_entry(kind, verdict, **kw):
    d = {"kind": kind, "snapshot": kw.pop("snapshot", None), "key": kw.pop("key", None), "path": kw.pop("path", None),
         "oracle": None, "replica": None, "diff": None, "tolerance": None, "rule": kw.pop("rule", kind),
         "verdict": verdict}
    d.update(kw)
    return d


def compare_state(state_o, state_r, spec):
    entries = []
    nodes_summary = []
    snaps_summary = []
    all_ids = list(state_o["by_id"].keys()) + [k for k in state_r["by_id"] if k not in state_o["by_id"]]
    for sid in all_ids:
        so, sr = state_o["by_id"].get(sid), state_r["by_id"].get(sid)
        # 文件级错误/截断/顶层 unresolved 计入未决
        for side, s in (("oracle", so), ("replica", sr)):
            if s is None:
                continue
            if s.get("error"):
                entries.append(_meta_entry("snapshot_error", "unresolved", snapshot=sid, rule="snapshot_load_error",
                                           side=side, message=s["error"]))
            if s.get("truncated"):
                entries.append(_meta_entry("snapshot_truncated", "unresolved", snapshot=sid,
                                           rule="snapshot_truncated", side=side, message="snapshot_ref.truncated=true"))
            for u in s.get("unresolved") or []:
                entries.append(_meta_entry("snapshot_unresolved", "unresolved", snapshot=sid,
                                           rule="snapshot_top_unresolved", side=side, message=u))
        if so is None or sr is None:
            present = so or sr
            missing_side = "replica" if so is not None else "oracle"
            verdict = "missing_replica" if so is not None else "missing_oracle"
            snaps_summary.append({"snapshot": sid, "status": "MISSING_" + missing_side.upper()})
            if present.get("error"):
                continue       # 已记 unresolved；缺失侧不再把坏文件当节点缺失
            if not present["nodes"]:
                entries.append(_meta_entry("snapshot", verdict, snapshot=sid, rule="missing_snapshot_" + missing_side,
                                           **({"oracle_present": True, "replica_present": False} if so is not None else
                                              {"oracle_present": False, "replica_present": True})))
            for key, n in present["nodes"].items():
                reason = node_unresolved_reason(n)
                if reason:
                    entries.append(_meta_entry("node", "unresolved", snapshot=sid, key=key,
                                               rule="node_unresolved_in_present_side", side="oracle" if so is not None else "replica",
                                               message=reason))
                else:
                    ent = _meta_entry("node", verdict, snapshot=sid, key=key,
                                      path="$node", rule="missing_node_" + missing_side,
                                      **({"oracle": _public_node(n), "replica": None, "oracle_present": True, "replica_present": False}
                                         if so is not None else
                                         {"oracle": None, "replica": _public_node(n), "oracle_present": False, "replica_present": True}))
                    entries.append(ent)
            continue
        if so.get("error") or sr.get("error"):
            # 任一侧文件不可读：不能把另一侧的有效节点误报成「缺失节点」；已记 unresolved
            snaps_summary.append({"snapshot": sid, "status": "UNRESOLVED_LOAD_ERROR"})
            continue
        keys = list(so["nodes"].keys()) + [k for k in sr["nodes"] if k not in so["nodes"]]
        snap_status = {"equal": 0, "bad": 0, "unresolved": 0}
        for key in keys:
            no, nr = so["nodes"].get(key), sr["nodes"].get(key)
            ne = []
            if no is not None and nr is not None:
                ro, rr = node_unresolved_reason(no), node_unresolved_reason(nr)
                if ro or rr:
                    ne.append(_meta_entry("node", "unresolved", snapshot=sid, key=key, path="$node",
                                          rule="unresolved_node", oracle=_public_node(no) if ro else None, replica=_public_node(nr) if rr else None,
                                          oracle_present=True, replica_present=True,
                                          oracle_reason=ro, replica_reason=rr))
                else:
                    can_o = canonicalize_node(no, "oracle", peer_node=nr)
                    can_r = canonicalize_node(nr, "replica", peer_node=no)
                    can_o, can_r = apply_representation_normalizations(can_o, can_r, no, nr, spec)
                    ne.extend(compare_node_fields(sid, key, can_o, can_r, spec))
            elif no is not None:
                r = node_unresolved_reason(no)
                if r:
                    ne.append(_meta_entry("node", "unresolved", snapshot=sid, key=key, path="$node",
                                          rule="oracle_unresolved_node", side="oracle", message=r))
                else:
                    ne.append(_meta_entry("node", "missing_replica", snapshot=sid, key=key, path="$node",
                                          rule="missing_node_replica", oracle=_public_node(no), replica=None,
                                          oracle_present=True, replica_present=False))
            else:
                r = node_unresolved_reason(nr)
                if r:
                    ne.append(_meta_entry("node", "unresolved", snapshot=sid, key=key, path="$node",
                                          rule="replica_unresolved_node", side="replica", message=r))
                else:
                    ne.append(_meta_entry("node", "missing_oracle", snapshot=sid, key=key, path="$node",
                                          rule="DIFF_NODE_EXTRA", oracle=None, replica=_public_node(nr),
                                          oracle_present=False, replica_present=True))
            entries.extend(ne)
            fc = {v: 0 for v in VERDICTS}
            for e in ne:
                fc[e["verdict"]] = fc.get(e["verdict"], 0) + 1
            if fc["diff"] or fc["missing_replica"] or fc["missing_oracle"]:
                nv = "DIFF"
                snap_status["bad"] += 1
            elif fc["unresolved"]:
                nv = "UNRESOLVED"
                snap_status["unresolved"] += 1
            else:
                nv = "EQUAL"
                snap_status["equal"] += 1
            can_o = canonicalize_node(no, "oracle", peer_node=nr) if no is not None else None
            can_r = canonicalize_node(nr, "replica", peer_node=no) if nr is not None else None
            nodes_summary.append({"snapshot": sid, "key": key, "verdict": nv, "field_counts": fc,
                                  "oracle_visible_est": derive_visible_est(can_o) if can_o is not None else None,
                                  "replica_visible_est": derive_visible_est(can_r) if can_r is not None else None,
                                  "oracle_present": no is not None, "replica_present": nr is not None,
                                  "adapter": ("raw-rich" if (no is not None and is_raw_rich_node(no)) or (nr is not None and is_raw_rich_node(nr)) else "canonical")})
        snaps_summary.append({"snapshot": sid, "status": "OK", "nodes": len(keys), **snap_status})
    # trace error 行：每一条都计入未决（不吞）
    for side, st in (("oracle", state_o), ("replica", state_r)):
        for i, err in enumerate(st["trace_errors"]):
            entries.append(_meta_entry("trace_error", "unresolved", rule="trace_error_row", side=side,
                                       index=i, code=err.get("code"), target=err.get("target"),
                                       message=err.get("msg", err.get("message")), raw=err))
    return {"entries": entries, "nodes": nodes_summary, "snapshots": snaps_summary}


# ------------------------------------------------------------------ 领域状态 wf-domain-state/1（分域只读探针 → 通用消费）
# 证据来源：<run>/domain_state_<通道>.jsonl（通道 = 文件名后缀，如 account/collection/social/shop/mainmenu）。
# 各探针源码（2026-12-26 · Unity/MyGame/Assets/CardPresentation/Core/RuntimeProbes/）实际形态：
#   account    schema wf-domain-state/1         kind meta/state/error/ack；state 行 name=<检查点>, state{...}, unavailable{路径:原因}
#   collection schema wf-domain-state/1         kind meta/state/deck_event/log/ack/error；state 行 reason=startup|periodic|transition,
#                                               name=旁路控制给的检查点名（空=自动采样）；负载平铺在行顶层（windows/collection/.../storage；probe 为探针簿记）
#   social     schema wf-domain-state/1         kind meta/marker/state/ack/error；state 行 reason=boot|periodic|marker:<n>|snapshot:<n>|
#                                               watch_begin:<n>|watch_end[:<n>]|request:<n>, data{...}, errors[]（可选）
#   shop       schema wf-domain-state-shop/1    kind state/error；state 行 why=boot|periodic|marker|snapshot|stop|quit, marker=<n>, ctl_seq,
#                                               errors[]/error_count + wallet/shop_pages/... 平铺；无 meta 行、无 domain 字段 → 通道取自文件名
#   mainmenu   schema wf-runtime-domain-state/1 kind meta/state/error；state 行无 name（seq/hb 流）；state 实采为对象（源码路径也可能输出 JSON 字符串 → 两种都接受，对象直接用、字符串解析后比较）
# 对齐：同一通道内按【检查点名】对齐；检查点名优先取显式 name，其次 social 的 reason 前缀、shop 的 why∈{marker,snapshot}+marker。
#       无名行（boot/periodic/transition/心跳/帧流）= 背景流采样，只计数不配对；双端只有无名行 → UNRESOLVED（绝不 EQUAL）。
#       重名 → UNRESOLVED(STATE_DUPLICATE_NAME)，不按位置猜配；缺检查点 → missing_replica/missing_oracle。
# 单侧：只有一个端有该通道 → 域级 + 每个具名检查点都记 missing_<缺端>（missing_oracle=只有 replica，replica-only L2 证据），
#       verdict 按既有优先级（missing → DIFF），绝不为 EQUAL；--ignore-domain-state 才显式排除（报告仍列出）。
def domain_state_channel_from_path(path):
    base = os.path.basename(str(path))
    if base.startswith(DOMAIN_STATE_PREFIX) and base.endswith(DOMAIN_STATE_SUFFIX):
        ch = base[len(DOMAIN_STATE_PREFIX):-len(DOMAIN_STATE_SUFFIX)]
        if ch:
            return ch
    return None


def discover_domain_state_files(run_dir):
    out = []
    if not run_dir or not os.path.isdir(run_dir):
        return out
    for fn in sorted(os.listdir(run_dir)):
        ch = domain_state_channel_from_path(fn)
        if ch and os.path.isfile(os.path.join(run_dir, fn)):
            out.append((ch, os.path.join(run_dir, fn)))
    return out


def _json_safe_value(v):
    if isinstance(v, float) and not math.isfinite(v):
        return str(v)
    return v


def _json_type_name(v):
    if v is None:
        return "null"
    if isinstance(v, bool):
        return "bool"
    if isinstance(v, int):
        return "int"
    if isinstance(v, float):
        return "float"
    if isinstance(v, str):
        return "string"
    if isinstance(v, dict):
        return "object"
    if isinstance(v, (list, tuple)):
        return "array"
    return type(v).__name__


def _maybe_state_object(v):
    if isinstance(v, dict):
        return v
    if isinstance(v, str):
        s = v.strip()
        if s.startswith("{") and s.endswith("}"):
            try:
                p = json.loads(s)
            except Exception:
                return None
            if isinstance(p, dict):
                return p
    return None


def derive_state_checkpoint_name(row):
    """返回 (检查点名 or None, 来源)。显式 name 优先；其次 social reason 前缀 / shop marker；否则无名流。"""
    v = row.get("name")
    if isinstance(v, str) and v.strip():
        return v.strip(), "name"
    for key in ("checkpoint", "checkpoint_name"):
        v = row.get(key)
        if isinstance(v, str) and v.strip():
            return v.strip(), key
    r = row.get("reason")
    if isinstance(r, str):
        rs = r.strip()
        for pre in ("request:", "marker:", "snapshot:", "watch_begin:", "watch_end:"):
            if rs.startswith(pre):
                rest = rs[len(pre):].strip()
                if rest:
                    return rest, "reason:" + pre[:-1]
                break
    why = row.get("why")
    mk = row.get("marker")
    if isinstance(why, str) and why.strip().lower() in ("marker", "snapshot") and isinstance(mk, str) and mk.strip():
        return mk.strip(), "why:" + why.strip().lower() + "+marker"
    return None, "unnamed"


def extract_state_payload(row):
    """返回 (payload dict, unavailable{路径:原因}, row_errors[{section,type,msg}], payload_source)。"""
    avail = {}
    raw_avail = row.get("unavailable")
    if isinstance(raw_avail, dict):
        for k, v in raw_avail.items():
            avail[str(k)] = "" if v is None else (v if isinstance(v, str) else json.dumps(v, ensure_ascii=False))
    elif isinstance(raw_avail, list):
        for x in raw_avail:
            if x not in (None, ""):
                avail[str(x)] = ""
    row_errors = []
    ev = row.get("errors")
    if isinstance(ev, list):
        for e in ev:
            if isinstance(e, dict):
                row_errors.append({"section": e.get("section"), "type": e.get("type") or e.get("error_type"),
                                   "msg": e.get("msg") if e.get("msg") is not None else e.get("message")})
            elif e not in (None, ""):
                row_errors.append({"section": None, "type": None, "msg": str(e)})
    elif isinstance(ev, dict) and ev:
        row_errors.append({"section": None, "type": None, "msg": json.dumps(ev, ensure_ascii=False)[:300]})
    elif isinstance(ev, str) and ev.strip():
        row_errors.append({"section": None, "type": None, "msg": ev[:300]})
    if not row_errors and is_num(row.get("error_count")) and row.get("error_count") > 0:
        row_errors.append({"section": None, "type": None, "msg": "error_count=%s" % row.get("error_count")})
    if "state" in row:
        p = _maybe_state_object(row.get("state"))
        if p is None:
            raise ValueError("\"state\" 既不是对象也不是可解析的 JSON 对象字符串")
        return p, avail, row_errors, "state"
    if "data" in row:
        if not isinstance(row.get("data"), dict):
            raise ValueError("\"data\" 不是对象")
        return row["data"], avail, row_errors, "data"
    p = {k: v for k, v in row.items() if k not in STATE_ROW_META_KEYS}
    return p, avail, row_errors, "toplevel"


def flatten_state_payload(obj, prefix="", out=None):
    """递归展开负载叶子：a.b[0]。顶层空对象不算叶子；嵌套空对象/空数组保留为叶子（{} vs [] 可判）。"""
    if out is None:
        out = {}
    if isinstance(obj, dict):
        if not obj:
            if prefix:
                out[prefix] = {}
            return out
        for k, v in obj.items():
            p = ("%s.%s" % (prefix, k)) if prefix else str(k)
            flatten_state_payload(v, p, out)
    elif isinstance(obj, (list, tuple)):
        if not obj:
            if prefix:
                out[prefix] = []
            return out
        for i, v in enumerate(obj):
            flatten_state_payload(v, "%s[%d]" % (prefix, i), out)
    else:
        out[prefix] = obj
    return out


def collect_state_error_prefixes(obj, prefix="", out=None):
    """负载里 {_error: ...} / {error: ...} 的分区采集失败标记 → 该路径子树记 unresolved，不当数值差异。"""
    if out is None:
        out = {}
    if isinstance(obj, dict):
        for k, v in obj.items():
            p = ("%s.%s" % (prefix, k)) if prefix else str(k)
            if k in ("_error", "error") and v not in (None, "", False, 0, [], {}):
                out[p] = v if isinstance(v, str) else json.dumps(_json_safe_value(v), ensure_ascii=False)
            collect_state_error_prefixes(v, p, out)
    elif isinstance(obj, (list, tuple)):
        for i, v in enumerate(obj):
            collect_state_error_prefixes(v, "%s[%d]" % (prefix, i), out)
    return out


def _covered_by_state_prefix(path, prefixes):
    for p in prefixes:
        if p and (path == p or path.startswith(p + ".") or path.startswith(p + "[")):
            return True
    return False


def state_tolerance_for(path, spec):
    base = spec.get("state_tolerances") or DEFAULT_STATE_TOLERANCES
    abs_tol, rel_tol = float(base["abs"]), float(base["rel"])
    for rule in spec.get("state_overrides") or []:
        if path_matches(rule["path"], path, path):
            if rule.get("abs") is not None:
                abs_tol = float(rule["abs"])
            if rule.get("rel") is not None:
                rel_tol = float(rule["rel"])
            break
    return abs_tol, rel_tol


def normalize_state_row(row, line_no, channel, source_file=None):
    payload, unavailable, row_errors, src = extract_state_payload(row)
    name, name_source = derive_state_checkpoint_name(row)
    flat = flatten_state_payload(payload)
    return {"line": line_no, "source_file": source_file, "seq": row.get("seq"), "name": name, "named": bool(name),
            "name_source": name_source, "reason": row.get("reason", row.get("why")), "domain_declared": row.get("domain"),
            "schema": row.get("schema"), "app_time_s": row.get("app_time_s"), "t_ms": row.get("t_ms"),
            "frame": row.get("frame"), "utc_ms": row.get("utc_ms"), "utc": row.get("utc"),
            "payload": payload, "payload_source": src, "top_keys": sorted(str(k) for k in payload.keys()),
            "leaf_count": len(flat), "unavailable": unavailable, "row_errors": row_errors}


def load_domain_state_file(path, channel):
    res = {"channel": channel, "file": os.path.basename(path), "path": os.path.abspath(path), "md5": md5_file(path),
           "rows_total": 0, "declared_domains": [], "schemas": [], "sides": [], "probes": [],
           "counts": {"meta": 0, "state": 0, "error": 0, "ack": 0, "other": {}},
           "metas": [], "states": [], "errors": [], "acks": [], "parse_errors": [], "schema_errors": []}

    def uniq(key, val):
        # 只收标量元数据并统一成 str：真实 collection state 行顶层 `probe` 是簿记对象（会覆盖同名 ProbeName 串），
        # 不能当探针名塞进 probes[]（否则下游 join 崩）。对象/数组一律不进这些元数据列表。
        if val is None:
            return
        if not isinstance(val, str):
            if isinstance(val, (int, float, bool)):
                val = str(val)
            else:
                return
        val = val.strip()
        if val and val not in res[key]:
            res[key].append(val)

    with open(path, "r", encoding="utf-8-sig", errors="replace") as f:
        for ln, raw in enumerate(f, 1):
            s = raw.strip()
            if not s:
                continue
            res["rows_total"] += 1
            try:
                row = json.loads(s)
            except Exception as e:
                res["parse_errors"].append({"line": ln, "error": "JSON 解析失败: %s" % e, "raw": s[:200]})
                continue
            if not isinstance(row, dict):
                res["parse_errors"].append({"line": ln, "error": "行不是 JSON 对象", "raw": s[:200]})
                continue
            schema = row.get("schema")
            if schema is not None and schema not in DOMAIN_STATE_SCHEMAS:
                res["schema_errors"].append({"line": ln, "schema": schema, "kind": row.get("kind")})
                continue
            if schema is not None:
                uniq("schemas", schema)
            uniq("declared_domains", row.get("domain"))
            uniq("sides", row.get("side"))
            uniq("probes", row.get("probe"))
            kind = row.get("kind")
            if kind == "meta":
                res["counts"]["meta"] += 1
                res["metas"].append({"line": ln, "source_file": res["file"], "row": row})
            elif kind == "state":
                try:
                    st = normalize_state_row(row, ln, channel, res["file"])
                except ValueError as e:
                    res["parse_errors"].append({"line": ln, "error": "state 行负载不可解析: %s" % e, "raw": s[:200]})
                    continue
                res["counts"]["state"] += 1
                res["states"].append(st)
            elif kind == "error":
                res["counts"]["error"] += 1
                res["errors"].append({"line": ln, "source_file": res["file"], "seq": row.get("seq"),
                                      "code": row.get("code") or row.get("type"), "where": row.get("where"),
                                      "section": row.get("section"), "error_type": row.get("error_type"),
                                      "msg": row.get("msg") if row.get("msg") is not None else row.get("message"),
                                      "raw": row})
            elif kind == "ack":
                res["counts"]["ack"] += 1
                res["acks"].append({"line": ln, "source_file": res["file"], "seq": row.get("seq"), "cmd": row.get("cmd"),
                                    "ok": row.get("ok"), "name": row.get("name")})
            else:
                k = str(kind) if kind not in (None, "") else "<missing>"
                res["counts"]["other"][k] = res["counts"]["other"].get(k, 0) + 1
    return res


def _merge_domain_state_files(channel, files):
    m = {"channel": channel, "files": [], "file_md5": {}, "rows_total": 0, "declared_domains": [], "schemas": [],
         "sides": [], "probes": [], "counts": {"meta": 0, "state": 0, "error": 0, "ack": 0, "other": {}},
         "metas": [], "states": [], "errors": [], "acks": [], "parse_errors": [], "schema_errors": []}
    for f in files:
        m["files"].append(f["file"])
        m["file_md5"][f["file"]] = f["md5"]
        m["rows_total"] += f["rows_total"]
        for key in ("declared_domains", "schemas", "sides", "probes"):
            for v in f[key]:
                if v not in m[key]:
                    m[key].append(v)
        for k in ("meta", "state", "error", "ack"):
            m["counts"][k] += f["counts"][k]
        for k, v in f["counts"]["other"].items():
            m["counts"]["other"][k] = m["counts"]["other"].get(k, 0) + v
        for k in ("metas", "states", "errors", "acks", "parse_errors", "schema_errors"):
            m[k].extend(f[k])
    return m


def collect_domain_state_dir(run_dir):
    """发现并读取 <run_dir>/domain_state_*.jsonl；返回 {run_dir, present, channels:{通道:合并结果}}。"""
    out = {"run_dir": os.path.abspath(run_dir) if run_dir else None, "present": False, "channels": {}}
    if not run_dir or not os.path.isdir(run_dir):
        return out
    try:
        found = discover_domain_state_files(run_dir)
    except OSError:
        found = []
    for ch, path in found:
        try:
            rec = load_domain_state_file(path, ch)
        except OSError as e:
            rec = {"channel": ch, "file": os.path.basename(path), "path": os.path.abspath(path), "md5": None,
                   "rows_total": 0, "declared_domains": [], "schemas": [], "sides": [], "probes": [],
                   "counts": {"meta": 0, "state": 0, "error": 0, "ack": 0, "other": {}}, "metas": [], "states": [],
                   "errors": [], "acks": [], "schema_errors": [],
                   "parse_errors": [{"line": 0, "error": "读取失败: %s" % e, "raw": None}]}
        out["channels"].setdefault(ch, []).append(rec)
    out["channels"] = {ch: _merge_domain_state_files(ch, files) for ch, files in out["channels"].items()}
    out["present"] = bool(out["channels"])
    return out


def _state_row_summary(st):
    return {"name": st["name"], "named": st["named"], "name_source": st["name_source"], "seq": st["seq"],
            "reason": st["reason"], "payload_source": st["payload_source"], "app_time_s": st["app_time_s"],
            "t_ms": st["t_ms"], "frame": st["frame"], "top_level_keys": st["top_keys"], "leaf_count": st["leaf_count"],
            "unavailable": sorted(st["unavailable"].keys()),
            "section_errors": len(st["row_errors"])}


def summarize_domain_channel(ch, merged, unnamed_sample=20):
    top = {}
    for st in merged["states"]:
        for k in st["top_keys"]:
            info = top.setdefault(k, {"count": 0, "types": []})
            info["count"] += 1
            t = _json_type_name(st["payload"].get(k))
            if t not in info["types"]:
                info["types"].append(t)
    named = [st for st in merged["states"] if st["named"]]
    unnamed = [st for st in merged["states"] if not st["named"]]
    return {"domain": ch, "files": list(merged["files"]), "file_md5": dict(merged["file_md5"]),
            "rows_total": merged["rows_total"], "declared_domains": list(merged["declared_domains"]),
            "schemas": list(merged["schemas"]), "sides": list(merged["sides"]), "probes": list(merged["probes"]),
            "counts": {"meta": merged["counts"]["meta"], "state": merged["counts"]["state"],
                       "error": merged["counts"]["error"], "ack": merged["counts"]["ack"],
                       "other_total": sum(merged["counts"]["other"].values()), "other": dict(merged["counts"]["other"])},
            "state_rows": len(merged["states"]), "named_checkpoint_rows": len(named),
            "unnamed_state_rows": len(unnamed),
            "checkpoints": [_state_row_summary(st) for st in named],
            "unnamed_states_sample": [_state_row_summary(st) for st in unnamed[:unnamed_sample]],
            "top_level_keys": top, "errors": list(merged["errors"]), "acks": list(merged["acks"]),
            "parse_errors": list(merged["parse_errors"]), "schema_errors": list(merged["schema_errors"])}


def summarize_domain_states(run_dir):
    ds = collect_domain_state_dir(run_dir)
    return {"present": ds["present"], "run_dir": ds["run_dir"],
            "domains": {ch: summarize_domain_channel(ch, merged) for ch, merged in ds["channels"].items()}}


def _state_entry(kind, verdict, domain, checkpoint=None, path=None, rule=None, **kw):
    d = {"kind": kind, "domain": domain, "checkpoint": checkpoint, "path": path, "oracle": None, "replica": None,
         "diff": None, "tolerance": None, "tolerance_category": None, "rule": rule or kind, "verdict": verdict}
    d.update(kw)
    return d


def _state_field(domain, checkpoint, path, o, r, opresent, rpresent, diff, tol, cat, rule, verdict, extra=None):
    d = {"kind": "state_field", "domain": domain, "checkpoint": checkpoint, "path": path, "oracle": o, "replica": r,
         "oracle_present": opresent, "replica_present": rpresent, "diff": diff, "tolerance": tol,
         "tolerance_category": cat, "rule": rule, "verdict": verdict}
    if extra:
        d.update(extra)
    return d


def compare_domain_payload(domain, checkpoint, payload_o, payload_r, unavailable_o, unavailable_r, spec):
    """比较一个检查点的负载（纯函数）：递归叶子；返回统一条目列表。"""
    entries = []
    flat_o = flatten_state_payload(payload_o if isinstance(payload_o, dict) else {})
    flat_r = flatten_state_payload(payload_r if isinstance(payload_r, dict) else {})
    err_o = collect_state_error_prefixes(payload_o if isinstance(payload_o, dict) else {})
    err_r = collect_state_error_prefixes(payload_r if isinstance(payload_r, dict) else {})
    un_o = unavailable_o if isinstance(unavailable_o, dict) else {}
    un_r = unavailable_r if isinstance(unavailable_r, dict) else {}
    for side, un in (("oracle", un_o), ("replica", un_r)):
        for key in sorted(un):
            entries.append(_state_entry(
                "state_unavailable", "unresolved", domain, checkpoint, path=key, rule="STATE_UNAVAILABLE", side=side,
                oracle=(un_o.get(key) if side == "oracle" else None), replica=(un_r.get(key) if side == "replica" else None),
                message="探针声明 unavailable[%s] %s：%s" % (side, key, un.get(key) or "(无原因)")))
    for pkey in sorted(set(err_o) | set(err_r)):
        entries.append(_state_entry(
            "state_section_error", "unresolved", domain, checkpoint, path=pkey, rule="STATE_SECTION_ERROR",
            oracle=err_o.get(pkey), replica=err_r.get(pkey),
            message="负载内分区采集错误：oracle=%s replica=%s" % (err_o.get(pkey), err_r.get(pkey))))
    un_prefixes = list(un_o.keys()) + list(un_r.keys())
    err_prefixes = list(err_o.keys()) + list(err_r.keys())
    ignore_pats = spec.get("state_ignore") or []
    paths = list(dict.fromkeys(list(flat_o.keys()) + list(flat_r.keys())))
    for path in paths:
        if _covered_by_state_prefix(path, err_prefixes):
            continue
        in_o, in_r = path in flat_o, path in flat_r
        if any(path_matches(pat, path, path) for pat in ignore_pats):
            entries.append(_state_field(domain, checkpoint, path, flat_o.get(path), flat_r.get(path), in_o, in_r,
                                        None, None, "ignored", "state_ignored", "ignored"))
            continue
        if _covered_by_state_prefix(path, un_prefixes):
            continue
        if not in_r:
            entries.append(_state_field(domain, checkpoint, path, _json_safe_value(flat_o[path]), None, True, False,
                                        None, None, None, "STATE_FIELD_MISSING_REPLICA", "missing_replica"))
            continue
        if not in_o:
            entries.append(_state_field(domain, checkpoint, path, None, _json_safe_value(flat_r[path]), False, True,
                                        None, None, None, "STATE_FIELD_MISSING_ORACLE", "missing_oracle"))
            continue
        o, r = flat_o[path], flat_r[path]
        if o is None or r is None:
            entries.append(_state_field(domain, checkpoint, path, o, r, True, True, None, None, None, "STATE_NULL_VALUE",
                                        "unresolved", {"message": "null 不可比（oracle=%s replica=%s）" % (_vfmt(o), _vfmt(r))}))
            continue
        if isinstance(o, bool) or isinstance(r, bool):
            if isinstance(o, bool) and isinstance(r, bool):
                entries.append(_state_field(domain, checkpoint, path, o, r, True, True, None, 0.0, "exact", "STATE_BOOL_EXACT",
                                            "equal" if o == r else "diff"))
            else:
                entries.append(_state_field(domain, checkpoint, path, _json_safe_value(o), _json_safe_value(r), True, True,
                                            None, None, "exact", "STATE_TYPE_MISMATCH", "diff"))
            continue
        if is_num(o) and is_num(r):
            fo, fr = float(o), float(r)
            if not (math.isfinite(fo) and math.isfinite(fr)):
                entries.append(_state_field(domain, checkpoint, path, _json_safe_value(o), _json_safe_value(r), True, True,
                                            None, None, None, "STATE_NONFINITE", "unresolved",
                                            {"message": "非有限浮点(NaN/Inf)不可比，判未决"}))
                continue
            if isinstance(o, int) and isinstance(r, int):
                entries.append(_state_field(domain, checkpoint, path, o, r, True, True, o - r, 0.0, "exact", "STATE_INT_EXACT",
                                            "equal" if o == r else "diff", {"rel_tolerance": 0.0, "effective_tolerance": 0.0}))
                continue
            abs_tol, rel_tol = state_tolerance_for(path, spec)
            limit = abs_tol + rel_tol * max(abs(fo), abs(fr))
            delta = fo - fr
            ok = abs(delta) <= limit + 1e-15
            entries.append(_state_field(domain, checkpoint, path, _json_safe_value(o), _json_safe_value(r), True, True,
                                        delta, abs_tol, "state_numeric", "STATE_NUMERIC_TOL", "equal" if ok else "diff",
                                        {"rel_tolerance": rel_tol, "effective_tolerance": limit}))
            continue
        if isinstance(o, str) and isinstance(r, str):
            entries.append(_state_field(domain, checkpoint, path, o, r, True, True, None, 0.0, "exact", "STATE_STRING_EXACT",
                                        "equal" if o == r else "diff"))
            continue
        same = type(o) is type(r) and o == r
        entries.append(_state_field(domain, checkpoint, path, _json_safe_value(o), _json_safe_value(r), True, True, None, 0.0,
                                    "exact", "STATE_VALUE_EXACT" if same else "STATE_TYPE_MISMATCH", "equal" if same else "diff"))
    return entries


def _fmt_row_error(e):
    parts = []
    if e.get("section"):
        parts.append(str(e["section"]))
    if e.get("type"):
        parts.append(str(e["type"]))
    s = ": ".join(parts)
    msg = e.get("msg")
    if msg not in (None, ""):
        s = (s + " → " if s else "") + str(msg)
    return s or "section error"


def compare_domain_checkpoint(domain, ro, rr, spec):
    entries = []
    for side, r in (("oracle", ro), ("replica", rr)):
        for e in r["row_errors"]:
            entries.append(_state_entry("state_section_error", "unresolved", domain, r["name"], path=e.get("section"),
                                        rule="STATE_SECTION_ERRORS", side=side, message="state 行自报分区采集错误[%s]：%s" % (side, _fmt_row_error(e))))
    entries.extend(compare_domain_payload(domain, ro["name"], ro["payload"], rr["payload"], ro["unavailable"], rr["unavailable"], spec))
    if not entries:
        entries.append(_state_entry("state_checkpoint", "unresolved", domain, ro["name"], rule="STATE_EMPTY_PAYLOAD",
                                    message="双方 state 负载均为空对象，且无 unavailable/错误标记：无叶子可比，判未决"))
    return entries


def compare_domain_states(ds_o, ds_r, spec, expected_sides=("oracle", "replica")):
    """比较两端领域状态。返回 {schema, included_in_verdict, present, status, single_sided, domains, entries}。"""
    entries = []
    domains = {}
    single = []
    chans = list(ds_o["channels"].keys()) + [c for c in ds_r["channels"] if c not in ds_o["channels"]]
    for ch in chans:
        so, sr = ds_o["channels"].get(ch), ds_r["channels"].get(ch)
        dom = {"domain": ch, "status": None, "oracle": summarize_domain_channel(ch, so) if so else None,
               "replica": summarize_domain_channel(ch, sr) if sr else None,
               "checkpoints": [], "duplicates": [], "missing": [], "single_sided": None,
               "unnamed": {"oracle": 0, "replica": 0}}
        domains[ch] = dom
        # ---- 行级问题：解析错/未知 schema/error 行/ack.ok=false/meta.side 与端不符 → 一律 unresolved
        for side_name, side in (("oracle", so), ("replica", sr)):
            if side is None:
                continue
            for pe in side["parse_errors"]:
                entries.append(_state_entry("state_parse_error", "unresolved", ch, rule="STATE_PARSE_ERROR", side=side_name,
                                            source_file=pe.get("source_file"), raw_line=pe.get("line"),
                                            message="%s 行 %s: %s" % (side["files"][0] if side["files"] else ch, pe.get("line"), pe.get("error")),
                                            raw=pe.get("raw")))
            for se in side["schema_errors"]:
                entries.append(_state_entry("state_schema_error", "unresolved", ch, rule="STATE_SCHEMA_UNSUPPORTED", side=side_name,
                                            raw_line=se.get("line"), message="未知领域状态 schema %r（支持 %s）" % (se.get("schema"), "/".join(DOMAIN_STATE_SCHEMAS))))
            for er in side["errors"]:
                entries.append(_state_entry("state_error", "unresolved", ch, rule="STATE_ERROR_ROW", side=side_name,
                                            seq=er.get("seq"), code=er.get("code"), where=er.get("where"), section=er.get("section"),
                                            message="探针 error 行[%s] code=%s where=%s：%s" % (side_name, er.get("code"), er.get("where") or er.get("section") or "-", er.get("msg")), raw=er.get("raw")))
            for a in side["acks"]:
                if a.get("ok") is False:
                    entries.append(_state_entry("state_ack", "unresolved", ch, rule="STATE_ACK_NOT_OK", side=side_name,
                                                seq=a.get("seq"), message="探针 ack ok=false cmd=%s seq=%s" % (a.get("cmd"), a.get("seq"))))
            expected = expected_sides[0] if side_name == "oracle" else expected_sides[1]
            for m in side["metas"]:
                ms = m["row"].get("side")
                if isinstance(ms, str) and ms and ms != expected:
                    entries.append(_state_entry("state_meta", "unresolved", ch, rule="STATE_META_SIDE_MISMATCH", side=side_name,
                                                message="%s 端 run 的 domain_state meta.side=%r 与期望 %r 不符" % (side_name, ms, expected)))
        named_o, named_r = [], []
        order_o, order_r = [], []
        for side, named, order in ((so, named_o, order_o), (sr, named_r, order_r)):
            if side is None:
                continue
            for st in side["states"]:
                if st["named"]:
                    named.append(st)
                    if st["name"] not in order:
                        order.append(st["name"])
        dom["unnamed"] = {"oracle": sum(1 for s in (so["states"] if so else []) if not s["named"]),
                          "replica": sum(1 for s in (sr["states"] if sr else []) if not s["named"])}
        # ---- 单侧证据
        if so is None or sr is None:
            present_side = "replica" if so is None else "oracle"
            missing = "missing_oracle" if present_side == "replica" else "missing_replica"
            label = "replica-only L2" if present_side == "replica" else "oracle-only"
            rule = "STATE_SINGLE_SIDED_REPLICA_ONLY" if present_side == "replica" else "STATE_SINGLE_SIDED_ORACLE_ONLY"
            present = sr if present_side == "replica" else so
            named_names = [s["name"] for s in (named_r if present_side == "replica" else named_o)]
            dom["status"] = "SINGLE_SIDED_" + ("REPLICA_ONLY" if present_side == "replica" else "ORACLE_ONLY")
            dom["single_sided"] = {"present_side": present_side, "missing_verdict": missing, "label": label,
                                   "named_checkpoints": named_names, "state_rows": len(present["states"]),
                                   "unnamed_state_rows": dom["unnamed"][present_side]}
            single.append({"domain": ch, "present_side": present_side, "missing_verdict": missing, "label": label,
                           "named_checkpoints": named_names, "state_rows": len(present["states"]),
                           "unnamed_state_rows": dom["unnamed"][present_side]})
            entries.append(_state_entry("state_domain", missing, ch, rule=rule, side=present_side,
                                        **{"oracle_present": so is not None, "replica_present": sr is not None},
                                        message=("单侧证据（%s） / %s：只有 %s 端有 domain_state_%s.jsonl（%d 个 state 行，其中 %d 个具名检查点、%d 个未命名流式行）；"
                                                 "无对端证据，不可判 EQUAL" % (label, missing, present_side, ch, len(present["states"]), len(named_names), dom["unnamed"][present_side]))))
            for nm in named_names:
                rows = [s for s in (named_r if present_side == "replica" else named_o) if s["name"] == nm]
                entries.append(_state_entry("state_checkpoint", missing, ch, nm, rule=rule + "_CHECKPOINT", side=present_side,
                                            **{"oracle_present": so is not None, "replica_present": sr is not None},
                                            oracle_seq=(rows[0]["seq"] if present_side == "oracle" else None),
                                            replica_seq=(rows[0]["seq"] if present_side == "replica" else None),
                                            message="单侧证据（%s） / %s：检查点 %s 只有 %s 端（seq=%s）" % (label, missing, nm, present_side, rows[0]["seq"])))
                dom["missing"].append({"name": nm, "verdict": missing, "side": present_side, "seq": rows[0]["seq"]})
                dom["checkpoints"].append({"name": nm, "status": missing.upper(),
                                           "oracle_seq": rows[0]["seq"] if present_side == "oracle" else None,
                                           "replica_seq": rows[0]["seq"] if present_side == "replica" else None,
                                           "counts": None})
            continue
        # ---- 双端都有该通道
        if not named_o and not named_r:
            if not so["states"] and not sr["states"]:
                dom["status"] = "UNRESOLVED_NO_STATE_ROWS"
                entries.append(_state_entry("state_domain", "unresolved", ch, rule="STATE_NO_STATE_ROWS", snapshot=None,
                                            message="双端均有 domain_state_%s.jsonl 但没有任何 state 行（仅 meta/ack/error 等），无可对拍检查点" % ch))
            else:
                dom["status"] = "UNRESOLVED_NO_NAMED_CHECKPOINTS"
                entries.append(_state_entry("state_domain", "unresolved", ch, rule="STATE_NO_NAMED_CHECKPOINTS",
                                            message="双端只有未命名流式 state 行（oracle=%d, replica=%d），无法按 name 对齐；需探针/runner 发具名检查点后才可对拍" % (
                                                dom["unnamed"]["oracle"], dom["unnamed"]["replica"])))
            continue
        dom["status"] = "COMPARED"
        names = order_o + [n for n in order_r if n not in order_o]
        for nm in names:
            lo = [s for s in named_o if s["name"] == nm]
            lr = [s for s in named_r if s["name"] == nm]
            if len(lo) > 1 or len(lr) > 1:
                dom["duplicates"].append({"name": nm, "oracle_count": len(lo), "replica_count": len(lr)})
                dom["checkpoints"].append({"name": nm, "status": "DUPLICATE_UNRESOLVED", "oracle_count": len(lo),
                                           "replica_count": len(lr), "counts": None})
                entries.append(_state_entry("state_checkpoint", "unresolved", ch, nm, rule="STATE_DUPLICATE_NAME",
                                            oracle_count=len(lo), replica_count=len(lr),
                                            message="检查点重名：oracle=%d 条、replica=%d 条；无法唯一对齐，不按出现次序猜配" % (len(lo), len(lr))))
                continue
            if not lr:
                dom["missing"].append({"name": nm, "verdict": "missing_replica", "side": "oracle", "seq": lo[0]["seq"]})
                dom["checkpoints"].append({"name": nm, "status": "MISSING_REPLICA", "oracle_seq": lo[0]["seq"],
                                           "replica_seq": None, "counts": None})
                entries.append(_state_entry("state_checkpoint", "missing_replica", ch, nm, rule="STATE_CHECKPOINT_MISSING_REPLICA",
                                            side="oracle", oracle_seq=lo[0]["seq"], **{"oracle_present": True, "replica_present": False},
                                            message="oracle 有检查点 name=%s（seq=%s），replica 缺" % (nm, lo[0]["seq"])))
                continue
            if not lo:
                dom["missing"].append({"name": nm, "verdict": "missing_oracle", "side": "replica", "seq": lr[0]["seq"]})
                dom["checkpoints"].append({"name": nm, "status": "MISSING_ORACLE", "oracle_seq": None,
                                           "replica_seq": lr[0]["seq"], "counts": None})
                entries.append(_state_entry("state_checkpoint", "missing_oracle", ch, nm, rule="STATE_CHECKPOINT_MISSING_ORACLE",
                                            side="replica", replica_seq=lr[0]["seq"], **{"oracle_present": False, "replica_present": True},
                                            message="replica 有检查点 name=%s（seq=%s），oracle 缺" % (nm, lr[0]["seq"])))
                continue
            ro, rr = lo[0], lr[0]
            ck = compare_domain_checkpoint(ch, ro, rr, spec)
            entries.extend(ck)
            fc = _counts(ck)
            if fc["diff"] or fc["missing_replica"] or fc["missing_oracle"]:
                st = "DIFF"
            elif fc["unresolved"]:
                st = "UNRESOLVED"
            else:
                st = "EQUAL"
            dom["checkpoints"].append({"name": nm, "status": st, "oracle_seq": ro["seq"], "replica_seq": rr["seq"],
                                       "oracle_app_time_s": ro["app_time_s"], "replica_app_time_s": rr["app_time_s"],
                                       "oracle_reason": ro["reason"], "replica_reason": rr["reason"],
                                       "oracle_top_keys": ro["top_keys"], "replica_top_keys": rr["top_keys"], "counts": fc})
    if not chans:
        status = "absent"
    elif single and len(single) == len(domains):
        status = "single_sided"
    elif single:
        status = "partial_single_sided"
    else:
        status = "compared"
    return {"schema": "wf-runtime-domain-state-compare/1", "included_in_verdict": True, "present": bool(chans),
            "status": status, "single_sided": single, "domains": domains, "entries": entries}


# ------------------------------------------------------------------ watch 时序
def flatten_numeric(prefix, val, out):
    if isinstance(val, bool) or val is None:
        return
    if is_num(val):
        if math.isfinite(float(val)):
            out[prefix] = float(val)
        return
    if isinstance(val, dict):
        for k, v in val.items():
            p = ("%s.%s" % (prefix, k)) if prefix else str(k)
            flatten_numeric(p, v, out)
    elif isinstance(val, (list, tuple)):
        for i, v in enumerate(val):
            flatten_numeric("%s[%d]" % (prefix, i), v, out)


def sample_props(rec):
    out = {}
    if isinstance(rec.get("props"), dict):
        flatten_numeric("", rec["props"], out)
        return out
    prop = rec.get("prop", rec.get("property"))
    if isinstance(prop, str) and is_num(rec.get("value")):
        flatten_numeric(prop, rec.get("value"), out)
        return out
    for k, v in rec.items():
        if k in SAMPLE_META:
            continue
        flatten_numeric(k, v, out)
    return out


def collect_watch(run):
    rows = run["rows"]
    markers = [r for r in rows if r.get("kind") == "marker"]
    series = {}
    for r in rows:
        if r.get("kind") != "sample":
            continue
        group = r.get("group")
        if group in (None, ""):
            group = r.get("group_name") or r.get("watch") or r.get("watch_group") or r.get("marker_run") or r.get("marker") or "default"
        target = r.get("target")
        if target in (None, ""):
            target = r.get("key") or r.get("target_key") or r.get("name") or "?"
        app = float(r["app_time_s"]) if is_num(r.get("app_time_s")) else None
        wall = float(r["t_ms"]) if is_num(r.get("t_ms")) else None
        for prop, val in sample_props(r).items():
            k = (str(group), str(target), prop)
            series.setdefault(k, []).append({"app": app, "wall": wall, "value": val, "frame": r.get("frame")})
    groups = {}
    for (g, t, p), arr in series.items():
        groups.setdefault(g, set()).add((t, p))
    return {"series": series, "markers": markers, "groups": {g: len(v) for g, v in groups.items()},
            "group_done": [r for r in rows if r.get("kind") == "group_done"]}


def marker_ref_for(markers, group):
    """该 group 的游戏时钟基准：优先同名 marker；兼容 watch_begin:<group>/watch:<group>；否则 None。"""
    cands = [m for m in markers if m.get("name") == group and is_num(m.get("app_time_s"))]
    if not cands:
        for alt in ("watch_begin:" + group, "watch:" + group):
            cands = [m for m in markers if m.get("name") == alt and is_num(m.get("app_time_s"))]
            if cands:
                break
    return float(cands[-1]["app_time_s"]) if cands else None


def series_stats(samples, ref_app, value_tol):
    vals = [s["value"] for s in samples]
    arr_app = [s for s in samples if s["app"] is not None]
    arr_app.sort(key=lambda s: s["app"])
    first, last = samples[0]["value"], samples[-1]["value"]
    mn, mx = min(vals), max(vals)
    out = {"n": len(vals), "min": mn, "max": mx, "first": first, "last": last, "range": mx - mn}
    wall = [s["wall"] for s in samples if s["wall"] is not None]
    out["wall_observation_only"] = {"first_ms": wall[0], "last_ms": wall[-1],
                                    "span_ms": (wall[-1] - wall[0]) if wall else None, "n": len(wall)}
    ref = ref_app if ref_app is not None else (arr_app[0]["app"] if arr_app else None)
    out["marker_app_time_s"] = ref
    out["app_first_s"] = arr_app[0]["app"] if arr_app else None
    out["app_last_s"] = arr_app[-1]["app"] if arr_app else None
    crossings = {}
    delta = last - first
    if ref is not None and arr_app and abs(delta) > max(value_tol, EPS):
        rising = delta > 0
        for frac in (0.1, 0.5, 0.9):
            thr = first + frac * delta
            found = None
            for s in arr_app:
                ok = (s["value"] >= thr - 1e-12) if rising else (s["value"] <= thr + 1e-12)
                if ok:
                    found = (s["app"] - ref) * 1000.0
                    break
            crossings["%g%%" % (frac * 100)] = found
    else:
        crossings = {"10%": None, "50%": None, "90%": None}
    out["crossing_ms_rel_marker"] = crossings
    # 末次变化（距终值超过容差的最后采样）；作为收尾参考
    settle = None
    if ref is not None and arr_app and abs(delta) > max(value_tol, EPS):
        for i in range(len(arr_app) - 1, -1, -1):
            if abs(arr_app[i]["value"] - last) > max(value_tol, EPS) * 0.1 + 1e-12:
                if i + 1 < len(arr_app):
                    settle = (arr_app[i + 1]["app"] - ref) * 1000.0
                break
    out["settle_ms_rel_marker"] = settle
    return out


def _interp(xs, ys, x):
    if x <= xs[0]:
        return ys[0]
    if x >= xs[-1]:
        return ys[-1]
    i = bisect.bisect_left(xs, x)
    if i < len(xs) and xs[i] == x:
        return ys[i]
    if i <= 0:
        return ys[0]
    if i >= len(xs):
        return ys[-1]
    x0, x1 = xs[i - 1], xs[i]
    if x1 == x0:
        return ys[i]
    f = (x - x0) / (x1 - x0)
    return ys[i - 1] + f * (ys[i] - ys[i - 1])


def curve_residual(samples_o, samples_r, ref_o, ref_r):
    """同一相对游戏时钟上的分段线性残差；墙钟不参与。"""
    ao = [s for s in samples_o if s["app"] is not None]
    ar = [s for s in samples_r if s["app"] is not None]
    if not ao or not ar or ref_o is None or ref_r is None:
        return {"available": False, "max_abs_diff": None, "reason": "no app_time_s/marker ref"}
    # 同刻重复值取最后一条
    def dedup(arr, ref):
        d = {}
        for s in arr:
            d[round((s["app"] - ref) * 1000.0, 6)] = s["value"]
        xs = sorted(d)
        return xs, [d[x] for x in xs]
    xo, yo = dedup(ao, ref_o)
    xr, yr = dedup(ar, ref_r)
    lo, hi = max(xo[0], xr[0]), min(xo[-1], xr[-1])
    if hi < lo - 1e-9:
        return {"available": False, "max_abs_diff": None, "reason": "no overlapping relative-time domain"}
    pts = sorted(set([x for x in xo if lo - 1e-9 <= x <= hi + 1e-9] + [x for x in xr if lo - 1e-9 <= x <= hi + 1e-9] + [lo, hi]))
    md = 0.0
    worst_x = None
    for x in pts:
        d = abs(_interp(xo, yo, x) - _interp(xr, yr, x))
        if d > md:
            md, worst_x = d, x
    return {"available": True, "max_abs_diff": md, "at_rel_ms": worst_x, "overlap_rel_ms": [lo, hi],
            "oracle_points": len(xo), "replica_points": len(xr)}


def watch_value_tolerance(prop, spec):
    cat, tol = numeric_category("watch." + prop, "watch." + prop, spec)
    return cat, tol


def compare_watch(watch_o, watch_r, spec):
    entries = []
    keys = list(watch_o["series"].keys()) + [k for k in watch_r["series"] if k not in watch_o["series"]]
    # 保持 oracle 顺序；新 key 按排序稳定
    seen = set()
    ordered = []
    for k in keys:
        if k not in seen:
            seen.add(k)
            ordered.append(k)
    cross_tol = float(spec["timing"].get("crossing_ms", DEFAULT_TIMING["crossing_ms"]))
    for (group, target, prop) in ordered:
        k = (group, target, prop)
        so, sr = watch_o["series"].get(k), watch_r["series"].get(k)
        base = {"kind": "watch_series", "group": group, "key": target, "prop": prop, "path": prop}
        if so is None or sr is None:
            side_missing = "replica" if so is not None else "oracle"
            present = so if so is not None else sr
            ref = marker_ref_for(watch_o["markers"] if so is not None else watch_r["markers"], group)
            cat, vtol = watch_value_tolerance(prop, spec)
            st = series_stats(sorted(present, key=lambda s: (s["app"] if s["app"] is not None else float("inf"))), ref, vtol)
            verdict = "missing_replica" if so is not None else "missing_oracle"
            e = dict(base, verdict=verdict, rule="missing_watch_" + side_missing, tolerance=vtol, tolerance_category=cat,
                     timing_tolerance_ms=cross_tol, max_diff=None, max_timing_diff_ms=None,
                     oracle=st if so is not None else None, replica=st if sr is not None else None,
                     oracle_present=so is not None, replica_present=sr is not None)
            entries.append(e)
            continue
        # 时序按 app 排；无 app 时保持文件序仅统计数值
        ao = sorted(so, key=lambda s: (s["app"] if s["app"] is not None else float("inf")))
        ar = sorted(sr, key=lambda s: (s["app"] if s["app"] is not None else float("inf")))
        cat, vtol = watch_value_tolerance(prop, spec)
        ref_o = marker_ref_for(watch_o["markers"], group)
        ref_r = marker_ref_for(watch_r["markers"], group)
        st_o = series_stats(ao, ref_o, vtol)
        st_r = series_stats(ar, ref_r, vtol)
        stat_diff = max(abs(st_o[z] - st_r[z]) for z in ("min", "max", "first", "last"))
        timing_diffs = {}
        for frac in ("10%", "50%", "90%"):
            a, b = st_o["crossing_ms_rel_marker"].get(frac), st_r["crossing_ms_rel_marker"].get(frac)
            timing_diffs[frac] = (a - b) if (a is not None and b is not None) else None
        avail_td = [abs(v) for v in timing_diffs.values() if v is not None]
        max_timing = max(avail_td) if avail_td else None
        resid = curve_residual(ao, ar, ref_o, ref_r)
        curve_diff = resid["max_abs_diff"] if resid["available"] else None
        app_available = bool(ao and ar and all(s["app"] is not None for s in ao) and all(s["app"] is not None for s in ar))
        value_bad = (stat_diff > vtol + 1e-12) or (curve_diff is not None and curve_diff > vtol + 1e-12)
        timing_bad = bool(max_timing is not None and max_timing > cross_tol + 1e-9)
        unverified = []
        if not app_available:
            unverified.append("app_time_s_missing_or_incomplete")
        elif (ref_o is None) != (ref_r is None):
            unverified.append("marker_ref_present_on_one_side_only")
        elif ref_o is None and ref_r is None:
            resid.setdefault("notes", []).append("marker_ref_missing_both_sides_used_first_sample_fallback")
        if not resid["available"] and app_available:
            unverified.append("curve_overlap_unavailable:" + resid.get("reason", ""))
        # 范围显著变化却只有一侧有跨越时刻 → 时序形态不同
        crossing_shape_bad = False
        if abs(st_o["last"] - st_o["first"]) > vtol and abs(st_r["last"] - st_r["first"]) > vtol:
            for frac in ("10%", "50%", "90%"):
                a, b = st_o["crossing_ms_rel_marker"].get(frac), st_r["crossing_ms_rel_marker"].get(frac)
                if (a is None) != (b is None):
                    crossing_shape_bad = True
        if value_bad or timing_bad or crossing_shape_bad:
            verdict, rule = "diff", ("value_threshold" if value_bad else ("timing_threshold" if timing_bad else "crossing_shape"))
        elif unverified:
            # 值统计一致，但时序证据不足（无 app_time_s/无 marker 基准）→ 未决，不冒充通过
            verdict, rule = "unresolved", "timing_unverified:" + ",".join(unverified)
        else:
            verdict, rule = "equal", "value+game_clock_timing"
        max_value_diff = max(stat_diff, curve_diff if curve_diff is not None else 0.0)
        e = dict(base, verdict=verdict, rule=rule, tolerance=vtol, tolerance_category=cat,
                 timing_tolerance_ms=cross_tol, max_diff=max_value_diff, max_timing_diff_ms=max_timing,
                 timing_diffs_ms=timing_diffs, curve_residual=resid, unverified=unverified,
                 oracle=st_o, replica=st_r, oracle_present=True, replica_present=True,
                 wall_observation_only={"oracle": st_o["wall_observation_only"], "replica": st_r["wall_observation_only"],
                                        "note": "墙钟仅观测，不参与判定"})
        entries.append(e)
    return entries


# ------------------------------------------------------------------ compare 入口
def _counts(entries):
    c = {v: 0 for v in VERDICTS}
    for e in entries:
        v = e.get("verdict")
        if v in c:
            c[v] += 1
    return c


def compare_runs(oracle_arg, replica_arg, spec=None, include_domain_state=True):
    run_o = load_trace(oracle_arg)
    run_r = load_trace(replica_arg)
    if run_o["side"] != "oracle":
        raise DiffError("第一个输入必须是 oracle run（trace.meta.side=%r）: %s" % (run_o["side"], oracle_arg))
    if run_r["side"] != "replica":
        raise DiffError("第二个输入必须是 replica run（trace.meta.side=%r）: %s" % (run_r["side"], replica_arg))
    mo, mr = run_o["meta"], run_r["meta"]
    so, sr = _meta_scenario(mo), _meta_scenario(mr)
    if not so or not sr:
        raise DiffError("trace.meta 缺 scenario：oracle=%r replica=%r" % (so, sr))
    if str(so) != str(sr):
        raise DiffError("场景不一致：oracle=%r replica=%r" % (so, sr))
    vo, vr = _meta_version(mo), _meta_version(mr)
    if vo is not None and vr is not None and str(vo) != str(vr):
        raise DiffError("场景版本不一致：oracle=%r replica=%r" % (vo, vr))
    do, dr = _meta_domain(mo), _meta_domain(mr)
    if do is not None and dr is not None and str(do) != str(dr):
        raise DiffError("场景 domain 不一致：oracle=%r replica=%r" % (do, dr))
    # run_meta（如果存在）只做交叉校验，不替代 trace.meta
    for run, side in ((run_o, "oracle"), (run_r, "replica")):
        rm = _load_run_meta(run["run_dir"])
        if rm is not None and rm.get("side") not in (None, side):
            raise DiffError("run_meta.side=%r 与期望 %s 不一致: %s" % (rm.get("side"), side, run["run_dir"]))
        run["run_meta"] = rm
    spec = spec or load_spec()
    state_o, state_r = collect_state(run_o), collect_state(run_r)
    watch_o, watch_r = collect_watch(run_o), collect_watch(run_r)
    state = compare_state(state_o, state_r, spec)
    watch = compare_watch(watch_o, watch_r, spec)
    # 领域状态：<run>/domain_state_*.jsonl（探针只读输出）；默认严格纳入 counts/verdict，--ignore-domain-state 才显式排除。
    ds_o = collect_domain_state_dir(run_o["run_dir"])
    ds_r = collect_domain_state_dir(run_r["run_dir"])
    domain_state = compare_domain_states(ds_o, ds_r, spec)
    domain_state["included_in_verdict"] = bool(include_domain_state)
    domain_state["oracle_files"] = sorted(os.path.basename(p) for _, p in discover_domain_state_files(run_o["run_dir"]))
    domain_state["replica_files"] = sorted(os.path.basename(p) for _, p in discover_domain_state_files(run_r["run_dir"]))
    ds_entries = domain_state["entries"] if include_domain_state else []
    entries = state["entries"] + watch + ds_entries
    counts = _counts(entries)
    if not entries:
        entries.append(_meta_entry("evidence", "unresolved", rule="no_comparable_data",
                                   message="no snapshot_ref fields and no numeric watch samples found"))
        counts = _counts(entries)
    if counts["diff"] or counts["missing_oracle"] or counts["missing_replica"]:
        verdict = "DIFF"
    elif counts["unresolved"]:
        verdict = "UNRESOLVED"
    else:
        verdict = "EQUAL"
    result = {
        "schema": DIFF_SCHEMA, "generated_utc": utc_now(), "verdict": verdict, "counts": counts,
        "oracle": {"run_dir": run_o["run_dir"], "trace": run_o["trace_path"], "trace_md5": run_o["trace_md5"],
                   "meta": mo, "run_meta": run_o.get("run_meta")},
        "replica": {"run_dir": run_r["run_dir"], "trace": run_r["trace_path"], "trace_md5": run_r["trace_md5"],
                    "meta": mr, "run_meta": run_r.get("run_meta")},
        "spec": {"path": spec.get("path"), "sha256": spec.get("sha256"), "tolerances": spec["tolerances"],
                 "timing": spec["timing"], "ignore": spec["ignore"], "overrides": spec["overrides"],
                 "allow_material_alias": spec["allow_material_alias"],
                 "state_tolerances": spec.get("state_tolerances", dict(DEFAULT_STATE_TOLERANCES)),
                 "state_ignore": spec.get("state_ignore", []), "state_overrides": spec.get("state_overrides", []),
                 "raw": spec.get("raw")},
        "snapshots": state["snapshots"], "nodes": state["nodes"],
        "watch": {"oracle_groups": watch_o["groups"], "replica_groups": watch_r["groups"],
                  "oracle_group_done": watch_o["group_done"], "replica_group_done": watch_r["group_done"]},
        "domain_state": domain_state,
        "state_entries": state["entries"], "watch_entries": watch, "entries": entries,
    }
    return result


# ------------------------------------------------------------------ Markdown
def _vfmt(v, limit=180):
    if v is None:
        return "null"
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, int):
        return str(v)
    if isinstance(v, float):
        if not math.isfinite(v):
            return str(v)
        if v == 0:
            return "0"
        return ("%.7g" % v)
    if isinstance(v, str):
        s = v
    else:
        s = json.dumps(v, ensure_ascii=False, separators=(",", ":"))
    if s == "":
        return '""'
    s = s.replace("\\", "\\\\").replace("\r", "\\r").replace("\n", "\\n").replace("|", "\\|")
    if len(s) > limit:
        s = s[:limit - 1] + "…"
    return s


def _code(v):
    return "`%s`" % _vfmt(v, 160).replace("`", "'")


def _range_str(st):
    if not st:
        return "—"
    return "[%s, %s]  %s→%s" % (_vfmt(st["min"], 60), _vfmt(st["max"], 60), _vfmt(st["first"], 60), _vfmt(st["last"], 60))


def _cross_str(st):
    if not st:
        return "—"
    c = st.get("crossing_ms_rel_marker", {})
    return " / ".join("%s=%s" % (k, ("%.2f" % c[k]) if c.get(k) is not None else "—") for k in ("10%", "50%", "90%"))


def render_markdown(result):
    L = []
    add = L.append
    add("# 运行时动态对拍报告 · %s" % result.get("verdict"))
    add("")
    add("- 生成：%s" % result["generated_utc"])
    add("- 判定：**%s**（diff+missing=%d，unresolved=%d，equal=%d，ignored=%d）" % (
        result["verdict"], result["counts"]["diff"] + result["counts"]["missing_oracle"] + result["counts"]["missing_replica"],
        result["counts"]["unresolved"], result["counts"]["equal"], result["counts"]["ignored"]))
    add("- 工具：wf_runtime_diff.py · schema %s；输入为新采/指定的 run 目录，本报告不修改原始 trace。" % result["schema"])
    add("")
    add("## 输入")
    add("")
    add("| 端 | run 目录 | trace md5 | side | scenario | version | domain |")
    add("| --- | --- | --- | --- | --- | --- | --- |")
    for label in ("oracle", "replica"):
        r = result[label]
        m = r["meta"]
        add("| %s | %s | `%s` | %s | %s | %s | %s |" % (_vfmt(label), _vfmt(r["run_dir"]), r["trace_md5"],
            _vfmt(m.get("side")), _vfmt(_meta_scenario(m)), _vfmt(_meta_version(m)), _vfmt(_meta_domain(m))))
    add("")
    add("## 判定计数")
    add("")
    add("| 类别 | 条数 | 含义 |")
    add("| --- | ---: | --- |")
    meanings = {"equal": "一致", "diff": "共有字段/序列超差", "missing_oracle": "replica 多出（原版缺失/额外节点）",
                "missing_replica": "oracle 有、replica 缺", "unresolved": "未决/不可采/读取错误", "ignored": "端特异元数据，显式忽略"}
    for k in VERDICTS:
        add("| %s | %d | %s |" % (k, result["counts"][k], meanings[k]))
    add("")
    add("## 状态快照")
    add("")
    st = result.get("state_entries") or []
    if not st:
        add("无状态对拍条目。")
        add("")
    else:
        snaps = []
        for e in st:
            s = e.get("snapshot") or "(trace)"
            if s not in snaps:
                snaps.append(s)
        for s in snaps:
            rows = [e for e in st if (e.get("snapshot") or "(trace)") == s]
            shown = [e for e in rows if e.get("verdict") != "ignored"]
            add("### `%s`" % str(s).replace("`", "'"))
            add("")
            if not shown:
                add("（该分组仅有 ignored 元数据条目）")
                add("")
                continue
            add("| 节点 | 字段 | oracle | replica | 差(o-r) | 容差 | 判定 | 规则 |")
            add("| --- | --- | --- | --- | --- | --- | --- | --- |")
            for e in shown:
                is_field = e.get("kind") == "field"
                if is_field:
                    ov = _vfmt(e.get("oracle")) if e.get("oracle_present", True) else "（缺）"
                    rv = _vfmt(e.get("replica")) if e.get("replica_present", True) else "（缺）"
                else:
                    ov = "有" if e.get("oracle_present") else ("（有）" if e.get("oracle") is not None else "")
                    rv = "有" if e.get("replica_present") else ("（有）" if e.get("replica") is not None else "")
                    if e.get("message") not in (None, ""):
                        ov = (ov + " " if ov else "") + _vfmt(e["message"], 120)
                dv = "—"
                if is_num(e.get("diff")):
                    dv = "%+.7g" % e["diff"]
                tol = "—" if e.get("tolerance") is None else _vfmt(e.get("tolerance"))
                add("| %s | %s | %s | %s | %s | %s | **%s** | %s |" % (
                    _code(e.get("key") or e.get("side") or ""), _code(e.get("path") or e.get("kind") or ""),
                    ov, rv, dv, tol, e["verdict"], _vfmt(e.get("rule", ""), 80)))
            add("")
    # ---- 领域状态（domain_state_*.jsonl；按域/检查点/叶子）----
    add("## 领域状态")
    add("")
    dsv = result.get("domain_state") or {}
    dsdoms = dsv.get("domains") or {}
    if not dsdoms:
        add("无 `domain_state_*.jsonl` 领域状态证据（本项不参与判定）。")
        add("")
    else:
        if dsv.get("included_in_verdict") is False:
            add("> ⚠️ 本次以 `--ignore-domain-state` **显式排除**：以下领域状态只列证据，不计入 counts / verdict。")
            add("")
        for ss in dsv.get("single_sided") or []:
            add("- ⚠️ **单侧证据（%s） / %s**：域 `%s` 只有 %s 端有 domain_state（%d 个 state 行，其中 %d 个具名检查点）；不得判 EQUAL，verdict 由 missing_%s 驱动。" % (
                ss["label"], ss["missing_verdict"], ss["domain"], ss["present_side"], ss["state_rows"], len(ss["named_checkpoints"]),
                "oracle" if ss["present_side"] == "replica" else "replica"))
        if dsv.get("single_sided"):
            add("")
        add("口径：按域（文件 `domain_state_<域>.jsonl`）对齐；检查点以**具名 `name`** 对齐（social 取 `reason:request|marker|snapshot|watch_begin|watch_end:<名>`，shop 取 `why=marker|snapshot`+`marker`，mainmenu 无具名行）。"
            "未命名的周期/心跳/transition 行只是背景流采样：计入摘要、不配对；双端都只有无名行 → UNRESOLVED。重名 → UNRESOLVED（不按位置猜配）。")
        add("负载叶子递归比较：整数严格、布尔/字符串/枚举严格、浮点 `|o-r| ≤ abs + rel×max(|o|,|r|)`（默认 abs=1e-3、rel=1e-6，`spec.state_tolerances/state_overrides` 可调）；"
            "`null`、`unavailable`、负载内 `_error/error`、探针 `error` 行、坏行/未知 schema 一律 unresolved；缺检查点/缺字段 → missing_replica/missing_oracle。")
        add("")
        for ch, dom in dsdoms.items():
            add("### 域 `%s` — %s" % (ch, dom.get("status")))
            add("")
            add("| 端 | domain_state 文件 | meta | state（具名/无名） | error | ack | 其他 | 声明 domain / schema / probe |")
            add("| --- | --- | ---: | --- | ---: | ---: | --- | --- |")
            for side in ("oracle", "replica"):
                b = dom.get(side)
                if b is None:
                    add("| %s | （无 domain_state_%s.jsonl） | — | — | — | — | — | — |" % (side, ch))
                    continue
                c = b["counts"]
                add("| %s | %s | %d | %d（%d/%d） | %d | %d | %d%s | %s / %s / %s |" % (
                    side, _vfmt(", ".join(b["files"])), c["meta"], c["state"], b["named_checkpoint_rows"], b["unnamed_state_rows"],
                    c["error"], c["ack"], c["other_total"],
                    (" " + _vfmt(c["other"])) if c["other"] else "",
                    _vfmt(",".join(b["declared_domains"]) or "—"), _vfmt(",".join(b["schemas"]) or "—"), _vfmt(",".join(b["probes"]) or "—")))
            add("")
            ssd = dom.get("single_sided")
            if ssd:
                add("**单侧证据（%s） / %s**：只有 %s 端有该域数据 → 无对端可比，不可判 EQUAL。具名检查点：%s。" % (
                    ssd["label"], ssd["missing_verdict"], ssd["present_side"],
                    ", ".join("`%s`" % x for x in ssd["named_checkpoints"]) or "（无）"))
                add("")
            tops = {"oracle": (dom.get("oracle") or {}).get("top_level_keys") or {}, "replica": (dom.get("replica") or {}).get("top_level_keys") or {}}
            if tops["oracle"] or tops["replica"]:
                allk = list(tops["oracle"].keys()) + [k for k in tops["replica"] if k not in tops["oracle"]]
                add("顶层键概况（各端出现于 state 行的次数）：")
                add("")
                add("| 顶层键 | oracle 次数/类型 | replica 次数/类型 |")
                add("| --- | --- | --- |")
                for k in allk:
                    co = tops["oracle"].get(k)
                    cr = tops["replica"].get(k)
                    add("| %s | %s | %s |" % (_code(k), ("%d / %s" % (co["count"], ",".join(co["types"]))) if co else "（无）",
                                            ("%d / %s" % (cr["count"], ",".join(cr["types"]))) if cr else "（无）"))
                add("")
            cps = dom.get("checkpoints") or []
            if cps:
                add("| 检查点 | oracle seq @app_time_s | replica seq @app_time_s | equal | diff | missing_oracle | missing_replica | unresolved | ignored | 判定 |")
                add("| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |")
                for cp in cps:
                    fc = cp.get("counts") or {}

                    def _seqcell(side):
                        if side == "oracle":
                            if cp.get("oracle_seq") is None:
                                return "（缺）" if cp.get("status") not in ("DUPLICATE_UNRESOLVED",) else "—"
                            return "seq=%s @%s" % (cp.get("oracle_seq"), _vfmt(cp.get("oracle_app_time_s")))
                        if cp.get("replica_seq") is None:
                            return "（缺）" if cp.get("status") not in ("DUPLICATE_UNRESOLVED",) else "—"
                        return "seq=%s @%s" % (cp.get("replica_seq"), _vfmt(cp.get("replica_app_time_s")))

                    add("| %s | %s | %s | %s | %s | %s | %s | %s | %s | **%s** |" % (
                        _code(cp["name"]), _seqcell("oracle"), _seqcell("replica"),
                        fc.get("equal", "—"), fc.get("diff", "—"), fc.get("missing_oracle", "—"), fc.get("missing_replica", "—"),
                        fc.get("unresolved", "—"), fc.get("ignored", "—"), cp["status"]))
                add("")
            if dom.get("duplicates"):
                add("重名检查点（单列，不猜配）：" + "；".join("`%s` oracle=%d replica=%d" % (d["name"], d["oracle_count"], d["replica_count"]) for d in dom["duplicates"]))
                add("")
            if dom.get("missing"):
                add("缺项检查点：" + "；".join("`%s` → %s（%s 有 seq=%s）" % (m["name"], m["verdict"], m["side"], m.get("seq")) for m in dom["missing"]))
                add("")
            if not ssd:
                add("未命名流式 state 行（不配对）：oracle=%d，replica=%d。" % (dom["unnamed"]["oracle"], dom["unnamed"]["replica"]))
                add("")
            rows = [e for e in (dsv.get("entries") or []) if e.get("domain") == ch]
            field_rows = [e for e in rows if e.get("kind") == "state_field"]
            shown = [e for e in field_rows if e.get("verdict") != "ignored"]
            if shown:
                add("| 检查点 | 字段 | oracle | replica | 差(o-r) | 容差(abs) | 判定 | 规则 |")
                add("| --- | --- | --- | --- | --- | --- | --- | --- |")
                for e in shown:
                    ov = _vfmt(e.get("oracle")) if e.get("oracle_present", True) else "（缺）"
                    rv = _vfmt(e.get("replica")) if e.get("replica_present", True) else "（缺）"
                    dv = ("%+.7g" % e["diff"]) if is_num(e.get("diff")) else "—"
                    if e.get("rule") == "STATE_NUMERIC_TOL":
                        tol = "%s + rel %s" % (_vfmt(e.get("tolerance")), _vfmt(e.get("rel_tolerance")))
                    else:
                        tol = "—" if e.get("tolerance") is None else _vfmt(e.get("tolerance"))
                    add("| %s | %s | %s | %s | %s | %s | **%s** | %s |" % (
                        _code(e.get("checkpoint") or ""), _code(e.get("path") or ""), ov, rv, dv, tol, e["verdict"], _vfmt(e.get("rule", ""), 80)))
                add("")
            n_ign = len(field_rows) - len(shown)
            if n_ign:
                add("（另有 %d 条 state_ignore 显式忽略的叶子，见 JSON `domain_state.entries`。）" % n_ign)
                add("")
            nonfield = [e for e in rows if e.get("kind") != "state_field"]
            if nonfield:
                add("域级/非叶子条目 %d 条：%s" % (len(nonfield), "；".join("%s:%s(%s)" % (e.get("kind"), e.get("verdict"), e.get("rule")) for e in nonfield[:12])))
                add("")
    add("## watch 时序（游戏时钟 app_time_s）")
    add("")
    wt = result.get("watch_entries") or []
    if not wt:
        add("无 watch 数值序列。")
        add("")
    else:
        add("相对时刻基准：同名 marker 的 app_time_s；若无同名 marker 则基准回退到该序列首个带 app_time_s 的 sample 并标未决。墙钟 t_ms 只在 JSON `wall_observation_only` 列出，不参与判定。")
        add("")
        add("| 组 | 目标 | 属性 | oracle [min,max] first→last | replica [min,max] first→last | 数值最大差 | 最大时序差 ms | 跨越 10/50/90% ms (o / r) | 容差 | 判定 |")
        add("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |")
        for e in wt:
            md = "—" if e.get("max_diff") is None else "%.7g" % e["max_diff"]
            mt = "—" if e.get("max_timing_diff_ms") is None else "%.3f" % e["max_timing_diff_ms"]
            tol = "%s val±%s time±%sms" % (e.get("tolerance_category", ""), _vfmt(e.get("tolerance")), _vfmt(e.get("timing_tolerance_ms")))
            add("| %s | %s | %s | %s | %s | %s | %s | %s / %s | %s | **%s** |" % (
                _code(e.get("group", "")), _code(e.get("key", "")), _code(e.get("prop", "")),
                _range_str(e.get("oracle")), _range_str(e.get("replica")), md, mt,
                _cross_str(e.get("oracle")), _cross_str(e.get("replica")), tol, e["verdict"]))
        add("")
        bad = [e for e in wt if e["verdict"] != "equal"]
        if bad:
            add("### 时序非一致明细")
            add("")
            for e in bad:
                cr = e.get("curve_residual") or {}
                add("- `%s / %s / %s` → **%s**（规则 %s；曲线最大残差 %s @ rel_ms=%s；未决项 %s）" % (
                    e.get("group"), e.get("key"), e.get("prop"), e["verdict"], e.get("rule"),
                    _vfmt(cr.get("max_abs_diff")), _vfmt(cr.get("at_rel_ms")), _vfmt(e.get("unverified") or [])))
            add("")
    un = [e for e in result.get("entries", []) if e.get("verdict") == "unresolved"]
    add("## 未决 / 错误")
    add("")
    if not un:
        add("无。")
    else:
        add("| 类别 | 端/位置 | 目标/字段 | 说明 |")
        add("| --- | --- | --- | --- |")
        for e in un:
            loc = e.get("side") or ""
            if e.get("snapshot"):
                loc = (loc + " " if loc else "") + str(e["snapshot"]) + ("/" + str(e.get("key")) if e.get("key") else "")
            if e.get("kind") == "watch_series":
                loc = str(e.get("group")) + "/" + str(e.get("key"))
            if e.get("domain"):
                loc = (loc + " " if loc else "") + str(e["domain"]) + ("/" + str(e.get("checkpoint")) if e.get("checkpoint") else "")
            target = e.get("target") or e.get("path") or e.get("prop") or e.get("code") or ""
            msg = e.get("message")
            if msg is None and e.get("code") is not None:
                msg = "code=%s msg=%s" % (e.get("code"), e.get("raw", {}).get("msg", ""))
            if msg is None:
                msg = e.get("rule")
            add("| %s | %s | %s | %s |" % (_vfmt(e.get("kind")), _vfmt(loc), _code(target), _vfmt(msg, 220)))
    add("")
    add("## 阈值（本次生效）")
    add("")
    add("| 项 | 值 |")
    add("| --- | --- |")
    for k, v in result["spec"]["tolerances"].items():
        add("| tolerances.%s | %s |" % (k, _vfmt(v)))
    for k, v in result["spec"]["timing"].items():
        add("| timing.%s | %s |" % (k, _vfmt(v)))
    add("| ignore | %s |" % _vfmt(result["spec"]["ignore"]))
    add("| overrides | %s |" % _vfmt(result["spec"]["overrides"]))
    add("| allow_material_alias | %s |" % _vfmt(result["spec"]["allow_material_alias"]))
    for k, v in (result["spec"].get("state_tolerances") or {}).items():
        add("| state_tolerances.%s | %s |" % (k, _vfmt(v)))
    add("| state_ignore | %s |" % _vfmt(result["spec"].get("state_ignore") or []))
    add("| state_overrides | %s |" % _vfmt(result["spec"].get("state_overrides") or []))
    if result["spec"].get("path"):
        add("| spec 文件 | %s (sha256 `%s`) |" % (_vfmt(result["spec"]["path"]), result["spec"].get("sha256")))
    add("")
    add("注：`derived.visible_est` 仅由 visible_raw 推导（activeInHierarchy ∧ graphicEnabled ∧ effectiveAlpha>0.004 ∧ rectArea>0），不是肉眼可见性证明；裁剪/遮挡/抗锯齿以截图对拍与人工观感为准。")
    add("")
    return "\n".join(L)


# ------------------------------------------------------------------ summarize
def summarize_run(arg):
    run = load_trace(arg)
    rows = run["rows"]
    kinds = {}
    for r in rows:
        k = str(r.get("kind"))
        kinds[k] = kinds.get(k, 0) + 1
    markers = [{"name": r.get("name"), "app_time_s": r.get("app_time_s"), "t_ms": r.get("t_ms"),
                "frame": r.get("frame"), "seq": r.get("seq")} for r in rows if r.get("kind") == "marker"]
    refs = []
    for r in rows:
        if r.get("kind") == "snapshot_ref":
            refs.append({"name": r.get("name"), "file": r.get("file"), "node_count": r.get("node_count"),
                         "truncated": r.get("truncated")})
    errors = [r for r in rows if r.get("kind") == "error"]
    watch = collect_watch(run)
    groups = {}
    for (g, t, p), arr in watch["series"].items():
        gd = groups.setdefault(g, {"samples": 0, "targets": {}, "props": set(), "app_min": None, "app_max": None})
        gd["samples"] += len(arr)
        gd["targets"].setdefault(t, set()).add(p)
        gd["props"].add(p)
        apps = [s["app"] for s in arr if s["app"] is not None]
        if apps:
            gd["app_min"] = min(apps) if gd["app_min"] is None else min(gd["app_min"], min(apps))
            gd["app_max"] = max(apps) if gd["app_max"] is None else max(gd["app_max"], max(apps))
    gjson = {}
    for g, v in groups.items():
        gjson[g] = {"samples": v["samples"], "targets": {t: sorted(ps) for t, ps in v["targets"].items()},
                    "props": sorted(v["props"]), "app_time_s": [v["app_min"], v["app_max"]]}
    state = collect_state(run)
    snaps = [{"name": s["name"], "file": s["file"], "resolved_file": s["path"], "nodes": len(s["nodes"]),
              "error": s["error"], "truncated": s["truncated"], "unresolved_top": len(s["unresolved"])}
             for s in state["snapshots"]]
    out = {"schema": "wf-runtime-summary/1", "generated_utc": utc_now(), "trace": run["trace_path"],
           "trace_md5": run["trace_md5"], "run_dir": run["run_dir"], "meta": run["meta"], "counts_by_kind": kinds,
           "markers": markers, "snapshots": snaps, "watch_groups": gjson,
           "group_done": [{"group": r.get("group"), "frames": r.get("frames"), "targets": r.get("targets"), "t_ms": r.get("t_ms")}
                          for r in watch["group_done"]],
           "events": [{"target": r.get("target"), "prop": r.get("prop"), "from": r.get("from"), "to": r.get("to"),
                       "app_time_s": r.get("app_time_s"), "t_ms": r.get("t_ms"), "frame": r.get("frame")}
                      for r in rows if r.get("kind") == "event"][:500],
           "errors": errors, "trace_error_rows": len(errors),
           "unresolved_snapshot_nodes": sum(1 for s in state["snapshots"] for n in s["nodes"].values() if node_unresolved_reason(n)),
           "unresolved_snapshot_top": sum(len(s["unresolved"]) for s in state["snapshots"])}
    out["events_total"] = kinds.get("event", 0)
    out["domain_state"] = summarize_domain_states(run["run_dir"])
    return out


def format_summary(s):
    L = []
    m = s["meta"]
    L.append("trace: %s" % s["trace"])
    L.append("  md5=%s side=%s scenario=%s version=%s domain=%s" % (
        s["trace_md5"], m.get("side"), _meta_scenario(m), _meta_version(m), _meta_domain(m)))
    L.append("  kinds: " + ", ".join("%s=%d" % (k, v) for k, v in sorted(s["counts_by_kind"].items())))
    L.append("  markers(%d): %s" % (len(s["markers"]), ", ".join(str(x["name"]) for x in s["markers"]) or "—"))
    L.append("  snapshots(%d):" % len(s["snapshots"]))
    for x in s["snapshots"]:
        L.append("    - %s file=%s nodes=%d%s%s" % (
            x["name"], x["file"], x["nodes"], " TRUNCATED" if x["truncated"] else "",
            (" ERROR=" + str(x["error"])) if x["error"] else ""))
    L.append("  watch groups(%d):" % len(s["watch_groups"]))
    for g, v in s["watch_groups"].items():
        L.append("    - %s samples=%d targets=%d props=%s app_time_s=%s" % (
            g, v["samples"], len(v["targets"]), ",".join(v["props"])[:120], v["app_time_s"]))
    L.append("  events=%d trace_errors=%d unresolved_snapshot_nodes=%d unresolved_snapshot_top=%d" % (
        s["events_total"], s["trace_error_rows"], s["unresolved_snapshot_nodes"], s["unresolved_snapshot_top"]))
    ds = s.get("domain_state") or {}
    doms = ds.get("domains") or {}
    L.append("  domain_state domains(%d):%s" % (len(doms), "" if doms else " —（无 domain_state_*.jsonl）"))
    for ch, d in doms.items():
        c = d["counts"]
        L.append("    - [%s] files=%s schema=%s probe=%s declared=%s" % (
            ch, ",".join(d["files"]), ",".join(d["schemas"]) or "—", ",".join(d["probes"]) or "—", ",".join(d["declared_domains"]) or "—"))
        L.append("      counts: meta=%d state=%d(named=%d unnamed=%d) error=%d ack=%d other=%d%s%s" % (
            c["meta"], c["state"], d["named_checkpoint_rows"], d["unnamed_state_rows"], c["error"], c["ack"], c["other_total"],
            (" " + ",".join("%s=%d" % kv for kv in sorted(c["other"].items()))) if c["other"] else "",
            (" parse_errors=%d" % len(d["parse_errors"])) if d["parse_errors"] else "") + ((" schema_errors=%d" % len(d["schema_errors"])) if d["schema_errors"] else ""))
        tk = d.get("top_level_keys") or {}
        if tk:
            L.append("      top_level_keys: " + ", ".join("%s×%d(%s)" % (k, v["count"], "/".join(v["types"])) for k, v in tk.items()))
        if d["checkpoints"]:
            L.append("      checkpoints(%d):" % len(d["checkpoints"]))
            for cp in d["checkpoints"]:
                L.append("        - name=%s seq=%s reason=%s app_time_s=%s leaves=%d keys=[%s]%s%s" % (
                    cp["name"], cp["seq"], cp["reason"], cp["app_time_s"], cp["leaf_count"], ",".join(cp["top_level_keys"]),
                    (" unavailable=[%s]" % ",".join(cp["unavailable"])) if cp["unavailable"] else "",
                    (" section_errors=%d" % cp["section_errors"]) if cp["section_errors"] else ""))
        if d["unnamed_state_rows"]:
            L.append("      unnamed_state_rows=%d (sample seq/reason: %s)" % (
                d["unnamed_state_rows"], ", ".join("%s/%s" % (x["seq"], x["reason"]) for x in d["unnamed_states_sample"][:6])))
        if d["errors"]:
            L.append("      errors(%d): %s" % (len(d["errors"]), "; ".join("seq=%s code=%s %s" % (e.get("seq"), e.get("code"), (e.get("msg") or "")[:80]) for e in d["errors"][:6])))
        if d["parse_errors"]:
            L.append("      parse_errors: %s" % "; ".join("line %s: %s" % (e.get("line"), e.get("error")) for e in d["parse_errors"][:6]))
    return "\n".join(L)


# ------------------------------------------------------------------ selftest
def _selftest_make_snapshot():
    return {
        "nodes": [
            {
                "key": "d4.battlelog.result",
                "path": "Canvas/Profile/BattleLog/Row/Result",
                "kind": "TMP",
                "visible_raw": {"activeSelf": True, "activeInHierarchy": True, "graphicEnabled": True,
                                "cgAlphaSelf": 1.0, "effectiveAlpha": 1.0, "rect": [212.5, 388.0, 184.25, 62.5],
                                "renderQueue": 3000},
                "text": {"raw": "<u>失败</u>", "plain": "失败", "charCount": 2, "fontStyle": "Underline|Normal",
                         "fontSize": 65.35, "min": 40.0, "max": 75.0, "alignment": "Left|Middle",
                         "margin": [0.0, 0.0, 8.0, 0.0], "textBounds": [216.0, 392.0, 176.0, 52.0],
                         "preferred": [180.0, 54.0]},
                "font": {"asset": "Asar-Regular SDF", "sharedMaterial": "Asar-Regular Red",
                         "runtimeMaterial": "Asar-Regular Red", "shader": "TextMeshPro/Distance Field"},
                "mat": {"_FaceColor": [2.996, 0.063, 0.0, 1.0], "_OutlineColor": [0.0, 0.0, 0.0, 1.0],
                        "_OutlineWidth": 0.12, "_FaceDilate": 0.18, "_GradientScale": 6.0,
                        "_ScaleRatioA": 0.8333, "_ScaleRatioB": 0.6208, "_ScaleRatioC": 0.6208,
                        "_UnderlayColor": [0.0, 0.0, 0.0, 0.5], "_GlowColor": [1.0, 0.2, 0.2, 0.0]},
                "image": {"sprite": "result_fail", "texture": "battlelog_atlas", "tint": [1.0, 1.0, 1.0, 1.0],
                          "material": "UI/Default", "shader": "UI/Default", "type": "Simple",
                          "ppuMultiplier": 0.92, "preserveAspect": False},
                "extra": {"rawProbeNote": "oracle-only"},
            },
            {
                "key": "d3.graphics.quality.arrow",
                "path": "Settings/Graphics/Quality/Arrow",
                "kind": "Image",
                "visible_raw": {"activeSelf": True, "activeInHierarchy": True, "graphicEnabled": True,
                                "cgAlphaSelf": 1.0, "effectiveAlpha": 1.0, "rect": [1420.0, 305.0, 32.0, 32.0],
                                "renderQueue": 3000},
                "image": {"sprite": "arrow_down", "texture": "settings_atlas", "tint": [0.8, 0.8, 0.8, 1.0],
                          "material": "UI/Default", "shader": "UI/Default", "type": "Simple",
                          "ppuMultiplier": 1.0, "preserveAspect": True},
                "extra": {"rawProbeNote": "oracle-only"},
            },
        ]
    }


def _selftest_write_run(root, side, mutate=None):
    """合成一份 wf-runtime-trace/1 run；mutate(mode, data) 改 replica 数据。"""
    d = os.path.join(root, side)
    os.makedirs(os.path.join(d, "snapshots"), exist_ok=True)
    snap = _selftest_make_snapshot()
    if side == "replica":
        # 端特异：path/kind/extra 不同、材质实例后缀、字体 runtimeMaterial 实例后缀 -> 仍应一致
        snap["nodes"][0]["path"] = "Shell/BattleLogRowResult/Label"
        snap["nodes"][0]["kind"] = "Label"
        snap["nodes"][0]["extra"] = {"rawProbeNote": "replica-only", "mapped": "Label"}
        snap["nodes"][0]["font"]["runtimeMaterial"] = "Asar-Regular Red (Instance)"
        snap["nodes"][0]["image"]["material"] = "UI/Default (Instance)"
        snap["nodes"][1]["path"] = "Shell/SettingsQualityArrow/ImageQuad"
        snap["nodes"][1]["kind"] = "ImageQuad"
        snap["nodes"][1]["extra"] = {"rawProbeNote": "replica-only"}
        snap["nodes"][1]["image"]["material"] = "UI/Default (Instance)"
    if mutate:
        mutate("snapshot", snap)
        if mutate("drop_snapshot_ref", None) is True:
            pass
    meta = {"kind": "meta", "schema": TRACE_SCHEMA, "side": side, "domain": "selftest", "scenario": "selftest.dummy",
            "scenario_version": 1, "probe_version": "selftest", "formed_by": "synthetic"}
    rows = [meta,
            {"kind": "marker", "name": "snap_open", "t_ms": 1000.0, "app_time_s": 1.0, "frame": 60, "seq": 1},
            {"kind": "marker", "name": "hover_anim", "t_ms": 2000.0, "app_time_s": 2.0, "frame": 120, "seq": 2},
            {"kind": "snapshot_ref", "name": "snap_open", "file": "snapshots/snap_open.json",
             "node_count": len(snap["nodes"]), "truncated": False}]
    # 0.95s OutQuad 0→1（延迟 0.05s，时长 0.70s，尾段保持），采样 60fps；两端墙钟刻意差 333ms（hitch）不参与判定
    wall_bias = 333.0 if side == "replica" else 0.0
    i = 0
    app = 1.95
    frames = []
    while app <= 2.96 + 1e-9:
        u = min(1.0, max(0.0, (app - 2.05) / 0.70))
        p = 1.0 - (1.0 - u) ** 2
        alpha = p
        rect_y = 200.0 * (1.0 - p)
        rec = {"kind": "sample", "group": "hover_anim", "marker_run": "hover_anim", "target": "d1.mode.card",
               "frame": (200 + i) if side == "oracle" else (900 + i), "t_ms": app * 1000.0 + wall_bias,
               "app_time_s": round(app, 9), "scaled_dt_ms": 16.6667, "unscaled_dt_ms": 16.6667, "time_scale": 1.0,
               "props": {"alpha": round(alpha, 8), "rect[1]": round(rect_y, 8), "scale": round(0.9 + 0.1 * p, 8)}}
        if side == "replica" and mutate and mutate("timing_peek", None):
            rec["app_time_s"] = round(app + 0.040, 9)       # 相对 marker 整体晚 40ms：时序必须红
        frames.append(rec)
        i += 1
        app += 1.0 / 60.0
    rows.extend(frames)
    rows.append({"kind": "group_done", "group": "hover_anim", "frames": len(frames), "targets": ["d1.mode.card"],
                 "t_ms": frames[-1]["t_ms"], "app_time_s": frames[-1]["app_time_s"]})
    if side == "replica" and mutate and mutate("extra_trace_row", None):
        rows.append({"kind": "error", "code": "unsupported", "target": "d4.unknown", "msg": "synthetic unresolved"})
    if side == "replica" and mutate and mutate("drop_snapshot_ref", None) is True:
        rows = [r for r in rows if r.get("kind") != "snapshot_ref"]
    with open(os.path.join(d, "runtime_trace.jsonl"), "w", encoding="utf-8", newline="\n") as f:
        for r in rows:
            f.write(json.dumps(r, ensure_ascii=False, separators=(",", ":")) + "\n")
    with open(os.path.join(d, "snapshots", "snap_open.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(snap, f, ensure_ascii=False, indent=1)
    return d


def _selftest_mut(kind):
    flags = {"timing": False, "error": False, "drop": False}

    def mutate(mode, data):
        if mode == "timing_peek":
            return flags["timing"]
        if mode == "extra_trace_row":
            return flags["error"]
        if mode == "drop_snapshot_ref":
            return flags["drop"]
        if mode != "snapshot":
            return None
        nodes = {n["key"]: n for n in data["nodes"]}
        a = nodes.get("d4.battlelog.result")
        if kind == "tint" and a:
            a["image"]["tint"][1] += 0.03
        elif kind == "outline" and a:
            a["mat"]["_OutlineWidth"] += 0.08
        elif kind == "rect" and a:
            a["visible_raw"]["rect"][0] += 0.2
        elif kind == "text" and a:
            a["text"]["plain"] = "败"
            a["text"]["charCount"] = 1
        elif kind == "material" and a:
            a["image"]["material"] = "Some/Other Material"
        elif kind == "alias_material" and a:
            a["image"]["material"] = "Known/Equivalent Material"
        elif kind == "within" and a:
            a["image"]["tint"][0] += 0.001          # < 1/255 ≈ .003922
            a["mat"]["_OutlineWidth"] += 0.0005     # < 1/255
            a["visible_raw"]["rect"][0] += 0.01     # < .05
            a["text"]["fontSize"] += 0.01           # < .05
            a["visible_raw"]["cgAlphaSelf"] = 0.999  # Δ.001 < .002
            a["mat"]["_FaceColor"][3] = 0.999       # alpha 通道 Δ.001
        elif kind == "missing_node":
            data["nodes"] = [n for n in data["nodes"] if n["key"] != "d3.graphics.quality.arrow"]
        elif kind == "extra_node":
            data["nodes"].append({"key": "d3.extra.replica_only", "kind": "Image",
                                  "visible_raw": {"activeSelf": True, "activeInHierarchy": True, "graphicEnabled": True,
                                                  "effectiveAlpha": 1.0, "rect": [0, 0, 1, 1], "renderQueue": 3000}})
        elif kind == "timing":
            flags["timing"] = True
        elif kind == "trace_error":
            flags["error"] = True
        elif kind == "missing_snapshot":
            flags["drop"] = True
        return None

    return mutate


def _raw_probe_fixture_nodes():
    """与当前 ShellRuntimeOracleProbe / ShellRuntimeProbe 实际字段同形的 raw-rich 合成节点（非实采）。"""
    m = {"_FaceColor": [2.996, 0.063, 0.0, 1.0], "_OutlineColor": [0.0, 0.0, 0.0, 1.0],
         "_GlowColor": [1.0, 0.2, 0.2, 0.0], "_OutlineWidth": 0.12, "_FaceDilate": 0.18,
         "_GradientScale": 6.0, "_ScaleRatioA": 0.8333, "_ScaleRatioB": 0.6208, "_ScaleRatioC": 0.6208,
         "_OutlineSoftness": 0.0}
    o = {"key": "d4.battlelog.result", "target": "d4.battlelog.result", "path": "Oracle/BattleLog/Row/Result",
         "name": "Result", "kind": "TMP", "activeSelf": True, "activeInHierarchy": True, "layer": 5,
         "textKind": "TMP", "text": "<u>失败</u>", "plain": "失败", "plainText": "失败",
         "font": "Asar-Regular SDF", "fontAsset": "Asar-Regular SDF", "sharedMaterial": "Asar-Regular Red",
         "fontMaterial": None, "material": "Asar-Regular Red", "shader": "TextMeshPro/Distance Field",
         "renderQueue": 3000,
         "fontInfo": {"asset": "Asar-Regular SDF", "sharedMaterial": "Asar-Regular Red",
                      "runtimeMaterial": None, "shader": "TextMeshPro/Distance Field"},
         "fontSize": 65.35, "fontSizeMin": 40.0, "fontSizeMax": 75.0, "fontStyle": "Underline",
         "alignment": "Left", "margin": [0.0, 0.0, 8.0, 0.0], "textColor": [1.0, 1.0, 1.0, 1.0],
         "mat": copy.deepcopy(m), "characterCount": 2,
         "visible_raw": {"activeSelf": True, "activeInHierarchy": True, "graphicEnabled": True,
                         "cgAlphaSelf": None, "cgAlphaProduct": 1.0, "colorAlpha": 1.0,
                         "rect": [212.5, 388.0, 184.25, 62.5], "renderQueue": 3000}}
    r_mat = dict(name="Asar-Regular Red (Instance)", baseName="Asar-Regular Red", shader="TextMeshPro/Distance Field",
                 renderQueue=3000, instance=True, _FaceColor2=[1.0, 1.0, 1.0, 1.0], mainTexture="atlas")
    r_mat.update(copy.deepcopy(m))
    label = {"type": "Label", "role": "direct", "class": "Label", "enabled": True,
             "text": "<u>失败</u>", "plain": "失败", "backend": "TMP", "isUgui": False,
             "fontStyle": "Underline", "fontSize": 65.35, "fontSizeMin": 40.0, "fontSizeMax": 75.0,
             "fontPx": 43.566, "alignment": 10, "alignmentName": "Left",
             "marginRaw": [0.0, 0.0, 8.0, 0.0], "marginPx": [0.0, 0.0, 6.664, 0.0],
             "color": [1.0, 1.0, 1.0, 1.0], "characterCount": 2, "renderQueue": 3000,
             "font": {"asset": "Asar-Regular SDF", "sharedMaterial": "Asar-Regular Red",
                      "runtimeMaterial": None, "shader": "TextMeshPro/Distance Field",
                      "material": "Asar-Regular Red (Instance)"},
             "mat": r_mat}
    r = {"key": "d4.battlelog.result", "path": "Shell/BattleLogRowResult/Label", "name": "Label", "kind": "Label",
         "activeSelf": True, "activeInHierarchy": True, "layer": 5, "components": [label],
         "visible_raw": {"activeSelf": True, "activeInHierarchy": True, "graphicEnabled": True,
                         "rendererEnabled": True, "cgAlphaSelf": None, "cgAlphaChain": 1.0,
                         "anyCanvasGroup": False, "visualAlpha": 1.0, "effectiveAlpha": 1.0,
                         "renderQueue": 3000, "absoluteDepth": 12},
         "screenRect": [212.5, 449.5, 184.25, 62.5], "screenRectYOrigin": "bottom-left"}
    o2 = {"key": "d3.graphics.quality.arrow", "kind": "Image", "activeSelf": True, "activeInHierarchy": True,
          "layer": 5, "renderQueue": 3001, "sprite": "arrow_down", "texture": "settings_atlas",
          "image": {"sprite": "arrow_down", "texture": "settings_atlas", "tint": [0.8, 0.8, 0.8, 0.8],
                    "material": "UI/Default", "shader": "UI/Default", "type": "Simple",
                    "ppuMultiplier": 1.0, "preserveAspect": True},
          "visible_raw": {"activeSelf": True, "activeInHierarchy": True, "graphicEnabled": True,
                          "cgAlphaSelf": None, "cgAlphaProduct": 1.0, "colorAlpha": 0.8,
                          "rect": [1420.0, 305.0, 32.0, 32.0], "renderQueue": 3001}}
    quad = {"type": "ImageQuad", "role": "direct", "class": "ImageQuad", "enabled": True,
            "texture": "settings_atlas", "textureClass": "Texture2D", "tint": [0.8, 0.8, 0.8, 0.8],
            "renderQueue": 3001, "grey": 0.0,
            "material": {"name": "UI/Default (Instance)", "baseName": "UI/Default", "shader": "UI/Default",
                         "renderQueue": 3001, "instance": True, "_Color": [1.0, 1.0, 1.0, 1.0]},
            "renderer": {"enabled": True, "sortingOrder": 0}}
    r2 = {"key": "d3.graphics.quality.arrow", "path": "Shell/SettingsQualityArrow/ImageQuad", "kind": "ImageQuad",
          "activeSelf": True, "activeInHierarchy": True, "layer": 5, "components": [quad],
          "visible_raw": {"activeSelf": True, "activeInHierarchy": True, "graphicEnabled": True,
                          "rendererEnabled": True, "cgAlphaSelf": None, "cgAlphaChain": 1.0,
                          "anyCanvasGroup": False, "visualAlpha": 0.8, "effectiveAlpha": 0.8,
                          "renderQueue": 3001, "absoluteDepth": 3},
          "screenRect": [1420.0, 563.0, 32.0, 32.0], "screenRectYOrigin": "bottom-left"}
    return o, r, o2, r2


# ---- 领域状态合成夹具（按 2026-12-26 各探针源码字段同形手写；非实采）----
def _ds_clean_payload():
    return {
        "audio": {"music": 0.8, "soundFx": 0.6, "voiceOver": 0.7, "mixerLoaded": True,
                  "mixerParams": {"VolumeMusic": -2.5, "VolumeFX": -4.25, "VolumeVoices": -3.0, "VolumeJingles": 0.0},
                  "gameStaticData": {"musicVolumeMirror": 0.8, "soundFxVolumeMirror": 0.6, "voiceOversVolumeMirror": 0.7},
                  "prefsRaw": {"MusicVolume": 0.8}},
        "general": {"DisableBots": 0, "DisableNotifications": 0, "TouchInput": 0, "SmallScreenUI": 0, "AutoZoom": 0,
                    "SuperSampling": 0, "CardsTextInHand": 1,
                    "gameStaticData": {"touchInputMirror": False, "useCombatAutoZoomMirror": True,
                                       "cardsTextInHandFormatMirror": "ShowInHand", "smallScreenUIEnabled": False,
                                       "autoZoomEnabled": True}},
        "graphics": {"graphicsQuality": "High", "graphicsQualityInt": 3, "vsync": True, "fpsLimitIndex": 1,
                     "useSuperSampling": False, "hiFps": False, "qualitySettingsLevel": 3, "vSyncCount": 1,
                     "targetFrameRate": 60, "screenWidth": 1600, "screenHeight": 900, "fullScreen": False,
                     "fullScreenMode": "Windowed", "superSamplingAllowedByQuality": False,
                     "superSamplingRequestedByPref": False, "superSamplingTargetRenderScale": 1.0,
                     "superSamplingDirtyPendingApply": False},
        "locale": {"current": "English", "currentRaw": 0, "effective": "English", "systemLanguage": "English"},
        "account": {"stateLoaded": True, "registered": True, "email": "warden@example.invalid", "playerId": "OFFLINE0001"},
        "profile": {"saveStateLoaded": True, "cosmeticsLoaded": True, "nameOverride": "Warden", "avatarIndex": 2,
                    "avatarId": "AV_02", "avatarName": "Ultramarines", "titleIndex": 1, "titleId": "T_01", "titleName": "Hero"},
        "system": {"appVersion": "1.35.0", "unityVersion": "6000.2.6f2", "platform": "WindowsPlayer", "isEditor": False,
                   "isMobilePlatform": False, "timeScale": 1.0, "targetFrameRateMirror": 60},
    }


def _ds_account_rows(side, states, with_meta=True, with_acks=True, error_rows=None):
    rows = []
    if with_meta:
        rows.append({"schema": "wf-domain-state/1", "kind": "meta", "domain": "account", "side": side,
                     "probe": "AccountSettingsStateProbe/1", "probeVersion": 1, "scenario": "selftest.dummy",
                     "utc": "2026-12-26T00:00:00.0000000Z", "app_time_s": 3.0, "frame": 180,
                     "trigger": "append JSON lines to account_control.jsonl", "schemaNote": "synthetic fixture"})
    for st in states:
        seq = st["seq"]
        rows.append({"schema": "wf-domain-state/1", "kind": "state", "domain": "account", "side": side,
                     "probe": "AccountSettingsStateProbe/1", "seq": seq, "name": st["name"], "scenario": "selftest.dummy",
                     "t_ms": round(9000.0 + seq * 1000.0, 3), "app_time_s": st.get("app_time_s", 10.0 + seq),
                     "frame": 540 + seq * 60, "scaled_dt_ms": "16.666664", "unscaled_dt_ms": "16.666664", "time_scale": 1.0,
                     "utc_ms": 1790000000000 + seq, "utc": "2026-12-26T00:00:00.0000000Z",
                     "state": copy.deepcopy(st["payload"]), "unavailable": copy.deepcopy(st.get("unavailable") or {})})
    if with_acks:
        for st in states:
            seq = st["seq"]
            rows.append({"schema": "wf-domain-state/1", "kind": "ack", "domain": "account", "cmd": "state", "seq": seq,
                         "ok": True, "name": st["name"], "t_ms": round(9000.0 + seq * 1000.0 + 5.0, 3),
                         "app_time_s": st.get("app_time_s", 10.0 + seq), "frame": 540 + seq * 60,
                         "utc_ms": 1790000000005 + seq})
    if error_rows:
        rows.extend(error_rows)
    return rows


def _ds_write_jsonl(path, rows):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        for r in rows:
            f.write(json.dumps(r, ensure_ascii=False, separators=(",", ":")) + "\n")


def _ds_base_states():
    p_open = _ds_clean_payload()
    p_after = _ds_clean_payload()
    p_after["audio"]["music"] = 0.35
    p_after["audio"]["prefsRaw"]["MusicVolume"] = 0.35
    p_after["graphics"]["vsync"] = False
    p_after["locale"]["current"] = "Chinese (Simplified)"
    p_after["locale"]["currentRaw"] = 12
    p_after["profile"]["nameOverride"] = "Warden-2"
    return [{"name": "settings_open", "seq": 1, "payload": p_open, "app_time_s": 11.5},
            {"name": "after_toggle", "seq": 2, "payload": p_after, "app_time_s": 13.25}]


def _ds_real_shape_rows(side):
    """真实产物裁剪夹具（来源：会话447 主对话只读自证 run `_tmp_view/s447_probe/selfproof1_ro/domain_state_account.jsonl` 与
    `domain_state_collection.jsonl`，2026-12-26；不是实采进仓库的大文件）。

    - account：meta/state/ack 三行按真实落盘逐字段同值（仅 side 允许 oracle/replica 切换，用于合成自对比）。
      真实值特征：audio/general 多个字段是 JSON int（1/0），general.SmallScreenUI/AutoZoom/SuperSampling/CardsTextInHand 为 null
      且不在 unavailable；unavailable 只有 profile.nameOverride；profile.nameOverride=null；ack ok=true。
    - collection：meta/log/state 各 1 行。**state 行顶层 `probe` 是对象**（探针簿记，覆盖了同名 ProbeName 串）——这就是真实 run 上
      `state` 子命令 `TypeError: sequence item 1: expected str instance, dict found` 的触发形态；语义大数组已裁小，保留真实顶层键与类型
      （collection/card_detail/deck_editor 为 null、windows={"available":false}、其余为对象）。
    """
    probe_obj = {"state_interval_ms": 500, "state_count": 1, "last_notice_polled": None, "last_notice_observed": None,
                 "last_notice_observed_ms": None, "last_deck_log": None, "last_deck_log_ms": None,
                 "last_deck_notice_from_log": None, "logs_hooked": True}
    acct_meta = {"schema": "wf-domain-state/1", "kind": "meta", "domain": "account", "side": side, "probe": "AccountSettingsStateProbe/1",
                 "probeVersion": 1, "scenario": "selfproof.ro", "utc": "2026-12-26T15:37:23.0190260Z", "app_time_s": 0, "frame": 0,
                 "trigger": "append JSON lines to account_control.jsonl: {\"seq\":N,\"cmd\":\"state\",\"name\":\"<checkpoint>\"} | ping | stop",
                 "schemaNote": "wf-domain-state/1 独立文件；不是 wf-runtime-trace/1 snapshot"}
    acct_state = {"schema": "wf-domain-state/1", "kind": "state", "domain": "account", "side": side, "probe": "AccountSettingsStateProbe/1",
                  "seq": 1, "name": "selfproof_mainmenu_state", "scenario": "selfproof.ro", "t_ms": 29016.72554016, "app_time_s": 20.94498444,
                  "frame": 3554, "scaled_dt_ms": "5.884701", "unscaled_dt_ms": "5.884701", "time_scale": 1, "utc_ms": 1798299465637,
                  "utc": "2026-12-26T15:37:45.6376805Z",
                  "state": {
                      "audio": {"music": 1, "soundFx": 1, "voiceOver": 1, "mixerLoaded": True,
                                "mixerParams": {"VolumeMusic": -13.97940063, "VolumeFX": 0, "VolumeVoices": 0, "VolumeJingles": 0},
                                "gameStaticData": {"musicVolumeMirror": 1, "soundFxVolumeMirror": 1, "voiceOversVolumeMirror": 1},
                                "prefsRaw": {"MusicVolume": 1}},
                      "general": {"DisableBots": 0, "DisableNotifications": 0, "TouchInput": 0, "SmallScreenUI": None, "AutoZoom": None,
                                  "SuperSampling": None, "CardsTextInHand": None,
                                  "gameStaticData": {"touchInputMirror": False, "useCombatAutoZoomMirror": False, "cardsTextInHandFormatMirror": "Default",
                                                     "smallScreenUIEnabled": False, "autoZoomEnabled": False}},
                      "graphics": {"graphicsQuality": "Ultra", "graphicsQualityInt": 4, "vsync": True, "fpsLimitIndex": 2, "useSuperSampling": False,
                                   "hiFps": True, "qualitySettingsLevel": 0, "vSyncCount": 1, "targetFrameRate": -1, "screenWidth": 1600,
                                   "screenHeight": 900, "fullScreen": False, "fullScreenMode": "Windowed", "superSamplingAllowedByQuality": True,
                                   "superSamplingRequestedByPref": False, "superSamplingTargetRenderScale": 1, "superSamplingDirtyPendingApply": False},
                      "locale": {"current": "Chinese", "currentRaw": 110, "effective": "Chinese", "systemLanguage": "ChineseSimplified"},
                      "account": {"stateLoaded": False, "registered": False, "email": "", "playerId": ""},
                      "profile": {"saveStateLoaded": True, "cosmeticsLoaded": True, "nameOverride": None, "avatarIndex": 0,
                                  "avatarId": "bc95b722eeb0a4ad3b69858f5295237e", "avatarName": "侵略者士官", "titleIndex": 0,
                                  "titleId": "ab395cbf3d80e6048bd75d3bc06dfe97", "titleName": "重型支援"},
                      "system": {"appVersion": "0.15.5PREPROD-0", "unityVersion": "6000.3.23f1", "platform": "WindowsPlayer", "isEditor": False,
                                 "isMobilePlatform": False, "timeScale": 1, "targetFrameRateMirror": -1}},
                  "unavailable": {"profile.nameOverride": "ProfileData._nameOverride is null (product getter falls back to default name; raw override not stored yet)"}}
    acct_ack = {"schema": "wf-domain-state/1", "kind": "ack", "domain": "account", "cmd": "state", "seq": 1, "ok": True,
                "name": "selfproof_mainmenu_state", "t_ms": 29017.22335815, "app_time_s": 20.94498444, "frame": 3554, "utc_ms": 1798299465637}
    coll_meta = {"schema": "wf-domain-state/1", "kind": "meta", "side": side, "probe": "CollectionDeckPersistenceStateProbe/1", "probeVersion": 1,
                 "domain": "collection_deck_reward", "scenario": "selfproof.ro", "utc": "2026-12-26T15:37:23.0000000Z", "utc_ms": 1798299443000,
                 "t_ms": 7370.0, "app_time_s": 0, "frame": 0, "unity": "6000.3.23f1", "platform": "WindowsPlayer", "state_interval_ms": 500, "logs_listened": True}
    coll_log = {"schema": "wf-domain-state/1", "kind": "log", "domain": "collection_deck_reward", "probe": "CollectionDeckPersistenceStateProbe/1",
                "seq": 4, "msg": "[Deck] cropped real-shape log row"}
    coll_state = {"schema": "wf-domain-state/1", "kind": "state", "domain": "collection_deck_reward", "probe": copy.deepcopy(probe_obj),
                  "seq": 5, "state_seq": 1, "reason": "startup", "name": "", "scenario": "selfproof.ro", "t_ms": 7370.875359, "app_time_s": 0,
                  "frame": 1, "utc_ms": 1798299443991, "scaled_dt_ms": 19.999992, "unscaled_dt_ms": 7197.873047, "time_scale": 1,
                  "windows": {"available": False}, "collection": None, "card_detail": None, "deck_editor": None,
                  "card_progress": {"origin": "replica_adaptation_of_server_inventory", "persist_on": True, "loaded": False, "owned": {"count": 0}, "levels": {}, "level_count": 0},
                  "wallet": {"origin": "self_designed_local_ledger", "persistence": "SaveCenter key _ours_Wallet (起始 2000)", "ledger_loaded": False, "ledger_entries": {}, "topbar": {"available": False}},
                  "daily": {"origin": "self_designed_local_data", "persistence": "partial_local_store_plus_memory", "daily_tasks": [], "login": {"available": False}},
                  "forge": {"origin": "self_designed_memory_only", "persist_supported": False, "selected": "Goff", "level": 3, "points": 400},
                  "campaign": {"origin": "original_ultramarines_table_progress_adapted", "selected": "Ultramarines", "is_official_original_table": True, "node_count": 47},
                  "storage": {"save_center_store_on": True, "save_center_root": "C:\\warpforgesave\\WarpforgeSave", "save_center_last_write_ok": True, "save_center_last_write_error": None, "wallet_key_exists": False}}
    return [acct_meta, acct_state, acct_ack], [coll_meta, coll_log, coll_state]


def selftest():
    tol = 1.0 / 255.0
    with tempfile.TemporaryDirectory(prefix="wf_runtime_diff_selftest_") as td:
        base_o = _selftest_write_run(os.path.join(td, "base"), "oracle")
        base_r = _selftest_write_run(os.path.join(td, "base"), "replica")
        res = compare_runs(base_o, base_r, load_spec())
        assert res["verdict"] == "EQUAL", (res["verdict"], res["counts"], [e for e in res["entries"] if e["verdict"] not in ("equal", "ignored")][:5])
        assert res["counts"]["diff"] == 0 and res["counts"]["missing_oracle"] == 0 and res["counts"]["missing_replica"] == 0
        assert res["counts"]["unresolved"] == 0 and res["counts"]["equal"] > 0 and res["counts"]["ignored"] > 0
        md = render_markdown(res)
        assert "运行时动态对拍报告 · EQUAL" in md and "watch 时序" in md and "未决 / 错误" in md
        print("selftest[identical] PASS: equal=%d diff=0 missing=0 unresolved=0 ignored=%d；材质 (Instance)/端特异 path,kind,extra 已正确归一/忽略" % (
            res["counts"]["equal"], res["counts"]["ignored"]))

        # 墙钟差 333ms 不误判；时序数据同 app 曲线且 OutQuad 应一致
        we = res["watch_entries"]
        assert len(we) == 3 and all(e["verdict"] == "equal" for e in we), [(e["prop"], e["verdict"], e.get("max_timing_diff_ms")) for e in we]
        wo = next(e for e in we if e["prop"] == "alpha")
        assert wo["oracle"]["wall_observation_only"]["first_ms"] != wo["replica"]["wall_observation_only"]["first_ms"]
        print("selftest[watch-identical] PASS: alpha/rect[1]/scale 3 条对齐；墙钟相差 333ms 只记观测不判设计参数")

        d = _selftest_write_run(os.path.join(td, "within"), "replica", _selftest_mut("within"))
        rw = compare_runs(base_o, d, load_spec())
        assert rw["verdict"] == "EQUAL" and rw["counts"]["diff"] == 0, [(e["path"], e.get("diff"), e.get("tolerance")) for e in rw["state_entries"] if e["verdict"] == "diff"]
        changed = [e for e in rw["state_entries"] if e["kind"] == "field" and e.get("diff") not in (None, 0, 0.0)]
        assert changed, "within 变异应产生非零但容差内 diff"
        print("selftest[tolerance] PASS: tint/.001、outlineWidth/.0005、rect/.01px、fontSize/.01px、alpha/.001 均在容差内 -> equal=%d diff=0" % rw["counts"]["equal"])

        checks = [("tint", "image.tint[1]", "diff"), ("outline", "mat._OutlineWidth", "diff"),
                  ("rect", "visible_raw.rect[0]", "diff"), ("text", "text.plain", "diff"),
                  ("material", "image.material", "diff")]
        for kind, path, want in checks:
            dd = _selftest_write_run(os.path.join(td, "mut_" + kind), "replica", _selftest_mut(kind))
            rr = compare_runs(base_o, dd, load_spec())
            hits = [e for e in rr["state_entries"] if e["kind"] == "field" and e["path"] == path]
            assert rr["verdict"] == "DIFF" and rr["counts"]["diff"] >= 1, (kind, rr["verdict"], rr["counts"])
            assert hits and hits[0]["verdict"] == want, (kind, hits and hits[0]["verdict"])
            print("selftest[mut-%s] PASS: %s -> %s (diff=%s tol=%s) counts.diff=%d verdict=%s" % (
                kind, path, hits[0]["verdict"], _vfmt(hits[0].get("diff")), _vfmt(hits[0].get("tolerance")), rr["counts"]["diff"], rr["verdict"]))

        dd = _selftest_write_run(os.path.join(td, "mut_missing_node"), "replica", _selftest_mut("missing_node"))
        rr = compare_runs(base_o, dd, load_spec())
        assert rr["verdict"] == "DIFF" and rr["counts"]["missing_replica"] == 1, rr["counts"]
        assert any(e["kind"] == "node" and e["key"] == "d3.graphics.quality.arrow" and e["verdict"] == "missing_replica" for e in rr["entries"])
        print("selftest[mut-missing_node] PASS: replica 少 d3.graphics.quality.arrow -> missing_replica=1 verdict=DIFF")

        dd = _selftest_write_run(os.path.join(td, "mut_extra_node"), "replica", _selftest_mut("extra_node"))
        rr = compare_runs(base_o, dd, load_spec())
        assert rr["verdict"] == "DIFF" and rr["counts"]["missing_oracle"] == 1, rr["counts"]
        assert any(e["kind"] == "node" and e["key"] == "d3.extra.replica_only" and e["verdict"] == "missing_oracle" and e["rule"] == "DIFF_NODE_EXTRA" for e in rr["entries"])
        print("selftest[mut-extra_node] PASS: replica 多 d3.extra.replica_only -> missing_oracle=1 (DIFF_NODE_EXTRA) verdict=DIFF")

        dd = _selftest_write_run(os.path.join(td, "mut_timing"), "replica", _selftest_mut("timing"))
        rr = compare_runs(base_o, dd, load_spec())
        bad_t = [e for e in rr["watch_entries"] if e["verdict"] == "diff"]
        assert rr["verdict"] == "DIFF" and len(bad_t) >= 2, [(e["prop"], e["verdict"], e.get("max_timing_diff_ms"), e.get("unverified")) for e in rr["watch_entries"]]
        assert any((e.get("max_timing_diff_ms") or 0) > 16.7 for e in bad_t), [(e["prop"], e.get("max_timing_diff_ms"), e.get("curve_residual")) for e in bad_t]
        print("selftest[mut-watch_timing] PASS: replica 序列相对 marker 晚 40ms -> %s diff（最大时序差 %.3fms > 16.7ms）counts.diff=%d verdict=%s" % (
            ",".join(e["prop"] for e in bad_t), max(e["max_timing_diff_ms"] or 0 for e in bad_t), rr["counts"]["diff"], rr["verdict"]))

        # allow_material_alias 显式开启才通过；默认必须红
        dd = _selftest_write_run(os.path.join(td, "mut_alias"), "replica", _selftest_mut("alias_material"))
        r_no = compare_runs(base_o, dd, load_spec())
        sp = load_spec({"allow_material_alias": {"image.material": [["UI/Default", "Known/Equivalent Material"]]}})
        r_yes = compare_runs(base_o, dd, sp)
        assert r_no["verdict"] == "DIFF" and r_yes["verdict"] == "EQUAL", (r_no["verdict"], r_yes["verdict"], r_yes["counts"])
        print("selftest[material-alias] PASS: 已知近似默认判 DIFF；spec.allow_material_alias 显式声明后才 equal")

        dd = _selftest_write_run(os.path.join(td, "mut_trace_error"), "replica", _selftest_mut("trace_error"))
        rr = compare_runs(base_o, dd, load_spec())
        assert rr["verdict"] == "UNRESOLVED" and rr["counts"]["unresolved"] == 1 and rr["counts"]["diff"] == 0, rr["counts"]
        assert any(e["kind"] == "trace_error" and e["verdict"] == "unresolved" for e in rr["entries"])
        print("selftest[trace-error] PASS: replica trace 多一条 error -> unresolved=1, verdict=UNRESOLVED（不冒充通过）")

        dd = _selftest_write_run(os.path.join(td, "mut_missing_snapshot"), "replica", _selftest_mut("missing_snapshot"))
        rr = compare_runs(base_o, dd, load_spec())
        assert rr["verdict"] == "DIFF" and rr["counts"]["missing_replica"] == 2, rr["counts"]
        print("selftest[missing-snapshot] PASS: replica 整份 snapshot_ref 缺失 -> 2 节点 missing_replica=2 verdict=DIFF")

        # 阈值覆盖 + 显式忽略路径（验证 spec 可覆盖任意前缀）
        sp2 = load_spec({"tolerances": {"color": 0.05}, "overrides": [{"path": "mat._OutlineWidth", "tol": 0.1}],
                         "ignore": ["image.tint"]})
        dd = _selftest_write_run(os.path.join(td, "within_ov"), "replica", _selftest_mut("within"))
        ro = compare_runs(base_o, dd, sp2)
        assert ro["verdict"] == "EQUAL", ro["counts"]
        e_tint_ign = [e for e in ro["state_entries"] if e["path"] == "image.tint[0]"]
        assert e_tint_ign and e_tint_ign[0]["verdict"] == "ignored"
        print("selftest[spec-overrides] PASS: tolerances.color=0.05 / overrides mat._OutlineWidth=0.1 / ignore image.tint 生效")

        # ---- raw-rich 适配：当前真实 ShellRuntime*Probe 节点形态（合成同形夹具，不声称实采）----
        ro, rr_, ro2, rr2 = _raw_probe_fixture_nodes()
        rawsnap_o = os.path.join(td, "raw_oracle.json")
        rawsnap_r = os.path.join(td, "raw_replica.json")
        with open(rawsnap_o, "w", encoding="utf-8") as f:
            json.dump({"schema": TRACE_SCHEMA, "kind": "snapshot", "screen": {"width": 1600, "height": 900, "y_origin": "bottom-left"},
                       "nodes": [ro, ro2], "unresolved": [], "errors": []}, f)
        with open(rawsnap_r, "w", encoding="utf-8") as f:
            json.dump({"schema": TRACE_SCHEMA, "kind": "snapshot", "side": "replica",
                       "screen": {"width": 1600, "height": 900, "y_origin": "bottom-left"},
                       "nodes": [rr_, rr2], "unresolved": [], "errors": []}, f)
        no_doc, _, err_o = load_snapshot_file(rawsnap_o, "raw")
        nr_doc, _, err_r = load_snapshot_file(rawsnap_r, "raw")
        assert not err_o and not err_r and no_doc["d4.battlelog.result"].get("_wf_rich") and nr_doc["d4.battlelog.result"].get("_wf_rich")
        co = canonicalize_node(no_doc["d4.battlelog.result"], "oracle", nr_doc["d4.battlelog.result"])
        cr = canonicalize_node(nr_doc["d4.battlelog.result"], "replica", no_doc["d4.battlelog.result"])
        ce = compare_node_fields("raw", "d4.battlelog.result", co, cr, load_spec())
        cc = _counts(ce)
        assert cc["diff"] == 0 and cc["missing_oracle"] == 0 and cc["missing_replica"] == 0 and cc["unresolved"] == 0 and cc["equal"] >= 40, (cc, [e for e in ce if e["verdict"] != "equal"])
        # 验证关键映射：oracle 底左 screenRect 翻 y 后与 oracle top-left rect 相等；mat/tint alpha 通道用 ±0.002
        assert co["visible_raw"]["rect"] == [212.5, 388.0, 184.25, 62.5] and cr["visible_raw"]["rect"] == co["visible_raw"]["rect"], (co["visible_raw"], cr["visible_raw"])
        e_tol = {e["path"]: e["tolerance"] for e in ce if e["kind"] == "field"}
        assert e_tol["mat._FaceColor[3]"] == 0.002 and e_tol["mat._FaceColor[0]"] == 1.0 / 255.0 and e_tol["text.fontSize"] == 0.05
        assert "mat._FaceColor2[0]" not in e_tol and "characterCount" not in " ".join(e_tol), "端特异原始字段不应进入公共叶子"
        co2 = canonicalize_node(no_doc["d3.graphics.quality.arrow"], "oracle", nr_doc["d3.graphics.quality.arrow"])
        cr2 = canonicalize_node(nr_doc["d3.graphics.quality.arrow"], "replica", no_doc["d3.graphics.quality.arrow"])
        ce2 = compare_node_fields("raw", "d3.graphics.quality.arrow", co2, cr2, load_spec())
        cc2 = _counts(ce2)
        assert cc2["diff"] == 0 and cc2["missing_oracle"] == 0 and cc2["missing_replica"] == 0 and cc2["equal"] >= 15, (cc2, ce2)
        assert set(co2["image"].keys()) == {"texture", "tint", "material", "shader"} == set(cr2["image"].keys())
        rr_bad = copy.deepcopy(nr_doc["d4.battlelog.result"])
        rr_bad["components"][0]["mat"]["_OutlineWidth"] += 0.08
        rr_bad["components"][0]["text"] = "败"
        rr_bad["screenRect"][0] += 0.2
        cb = compare_node_fields("raw", "d4.battlelog.result", co, canonicalize_node(rr_bad, "replica", ro), load_spec())
        bad_paths = {e["path"] for e in cb if e["verdict"] == "diff"}
        assert {"mat._OutlineWidth", "text.raw", "visible_raw.rect[0]"} <= bad_paths, bad_paths
        print("selftest[raw-rich-adapter] PASS: 真实探针同形 TMP/Label 节点 equal=%d diff=0；Image/ImageQuad 节点 equal=%d diff=0；screenRect 底左→顶左翻 y、实例材质名归一、_FaceColor2 等端特异原始字段不入判据；改 outlineWidth/text/rect 均检出" % (cc["equal"], cc2["equal"]))

        # ---- 新版 oracle（2026-12-26 更新后）输出与 replica 同构的 components[] + visible_raw(effectiveAlpha)；两端走同一投影 ----
        oc = copy.deepcopy(nr_doc["d4.battlelog.result"])
        oc["kind"] = "TMP"
        oc["path"] = "Oracle/Profile/BattleLog/Result"
        tc = oc["components"][0]
        tc["type"] = "TMP_Text"
        tc["class"] = "TextMeshProUGUI"
        tc.pop("marginRaw", None)
        tc["margin"] = [0.0, 0.0, 8.0, 0.0]
        tc.pop("alignmentName", None)
        tc["alignment"] = "Left"
        tc["font"]["material"] = "Asar-Regular Red"
        tc["mat"].pop("_FaceColor2", None)
        co_new = canonicalize_node(oc, "oracle", nr_doc["d4.battlelog.result"])
        cr_new = canonicalize_node(nr_doc["d4.battlelog.result"], "replica", oc)
        cnew = _counts(compare_node_fields("raw", "d4.battlelog.result", co_new, cr_new, load_spec()))
        assert cnew["diff"] == 0 and cnew["missing_oracle"] == 0 and cnew["missing_replica"] == 0 and cnew["unresolved"] == 0 and cnew["equal"] >= 40, (cnew, compare_node_fields("raw", "d4.battlelog.result", co_new, cr_new, load_spec()))
        comp_img = copy.deepcopy(rr2)
        comp_img["_wf_screen_h"] = 900.0
        comp_img["kind"] = "Image"
        comp_img["path"] = "Oracle/Settings/Graphics/Quality/Arrow"
        comp_img["components"] = [{"type": "Image", "role": "direct", "class": "Image", "enabled": True,
                                   "color": [0.8, 0.8, 0.8, 0.8], "sprite": "arrow_down", "spriteTexture": "settings_atlas",
                                   "imageType": "Simple", "fillMethod": "Horizontal", "fillOrigin": 0, "fillAmount": 1.0,
                                   "fillClockwise": True, "preserveAspect": True, "pixelsPerUnitMultiplier": 1.0,
                                   "material": {"name": "UI/Default", "baseName": "UI/Default", "shader": "UI/Default",
                                                "renderQueue": 3001, "instance": False, "_Color": [1.0, 1.0, 1.0, 1.0]}}]
        co_i = canonicalize_node(comp_img, "oracle", nr_doc["d3.graphics.quality.arrow"])
        cr_i = canonicalize_node(nr_doc["d3.graphics.quality.arrow"], "replica", comp_img)
        cinew = _counts(compare_node_fields("raw", "d3.graphics.quality.arrow", co_i, cr_i, load_spec()))
        assert cinew["diff"] == 0 and cinew["missing_oracle"] == 0 and cinew["missing_replica"] == 0 and cinew["equal"] == 17, (cinew, co_i, cr_i)
        assert set(co_i["image"]) == {"texture", "tint", "material", "shader"}
        print("selftest[compat-oracle-adapter] PASS: 新版 oracle components 同构 TMP_Text 夹具 equal=%d diff=0；UGUI Image vs replica ImageQuad 取公共字段 equal=%d diff=0" % (cnew["equal"], cinew["equal"]))

        # ---- 会话469：raw-rich 真双端表示归一化（正例=同形真值归一后 equal；负例=真差异/未知值不被吞） ----
        def _norm_eval(co, cr, ro, rr, sp=None):
            ro = dict(ro, _wf_rich=True); rr = dict(rr, _wf_rich=True)
            a, b = apply_representation_normalizations(co, cr, ro, rr, sp or load_spec())
            es = compare_node_fields("norm", co.get("key", "t"), a, b, sp or load_spec())
            return {e["path"]: e for e in es}

        # R1 面积 rect：replica LayoutSpace 世界单位 → px（90 px/单位 @1600x900）→ equal；世界坐标偏 1 单位 → 仍 diff
        ar_o = {"key": "area", "visible_raw": {"rect": [326.07703, 137.32884, 955.79504, 632.3129]}}
        ar_cr = {"key": "area", "visible_raw": {"rect": [-5.265833, 896.525917, 10.62, 7.025666]}}
        ar_raw = {"screenRectEstimated": False, "screenRect": [-5.265833, -3.551583, 10.62, 7.025666],
                  "rawWorld": {"center": [0.04416656, -0.03874993, 0], "size": [10.62, 7.025666], "lossyScale": [1, 1, 1]},
                  "_wf_screen_h": 900.0, "_wf_screen_w": 1600.0}
        e1 = _norm_eval(ar_o, ar_cr, {"visible_raw": {"renderQueue": None}}, ar_raw)
        assert all(e1["visible_raw.rect[%d]" % i]["verdict"] == "equal" and e1["visible_raw.rect[%d]" % i]["rule"] == "replica_layout_world_units_to_screen_px" for i in range(4)), e1
        assert abs(e1["visible_raw.rect[0]"]["diff"]) < 0.05 and e1["visible_raw.rect[0]"]["normalization"]["raw_replica"] == -5.265833
        ar_raw_bad = copy.deepcopy(ar_raw)
        ar_raw_bad["screenRect"][0] += 1.0
        ar_raw_bad["rawWorld"]["center"][0] += 1.0
        e1b = _norm_eval(ar_o, ar_cr, {"visible_raw": {"renderQueue": None}}, ar_raw_bad)
        assert e1b["visible_raw.rect[0]"]["verdict"] == "diff" and abs(e1b["visible_raw.rect[0]"]["diff"]) > 89, e1b["visible_raw.rect[0]"]
        print("selftest[norm-layout-units] PASS: replica 自绘布局世界单位 ×(screen_h/10=90 px) → 4 条 rect equal（规则留溯源）；replica 世界坐标真偏 1 单位 → +90px diff 仍报警")

        # R2/R3 贴图身份 + 默认材质：atlas/spriteTexture vs ImageQuad.texture、Default UI Material/UI/Default vs Sprites/Default；R4 renderQueue 不可比
        im_co = {"key": "close", "visible_raw": {"renderQueue": 3000},
                 "image": {"texture": "sactx-0-4096x2048-BC7-0_GeneralUI Atlas-7a9721b1", "tint": [1.0, 1.0, 1.0, 1.0], "material": "Default UI Material", "shader": "UI/Default"}}
        im_cr = {"key": "close", "visible_raw": {"renderQueue": 3133},
                 "image": {"texture": "UI_Button_Round_background", "tint": [1, 1, 1, 1], "material": "Sprites/Default", "shader": "Sprites/Default"}}
        im_ro = {"visible_raw": {"renderQueue": 3000}, "components": [{"type": "Image", "sprite": "UI_Button_Round_background", "spriteTexture": "sactx-0-4096x2048-BC7-0_GeneralUI Atlas-7a9721b1", "material": {"name": "Default UI Material", "shader": "UI/Default"}}]}
        im_rr = {"visible_raw": {"renderQueue": 3133}, "components": [{"type": "ImageQuad", "texture": "UI_Button_Round_background", "material": {"name": "Sprites/Default", "shader": "Sprites/Default"}}]}
        e2 = _norm_eval(im_co, im_cr, im_ro, im_rr)
        assert e2["image.texture"]["verdict"] == "equal" and e2["image.texture"]["rule"] == "ugui_sprite_identity_vs_imagequad_texture" and e2["image.texture"]["normalization"]["raw_replica"] == "UI_Button_Round_background"
        assert e2["image.material"]["verdict"] == "equal" and e2["image.material"]["rule"] == "ugui_default_ui_material_vs_imagequad_sprites_default" and e2["image.material"]["normalization"]["raw_replica"] == "Sprites/Default"
        assert e2["image.shader"]["verdict"] == "equal" and e2["image.shader"]["normalization"]["raw_replica"] == "Sprites/Default"
        assert e2["visible_raw.renderQueue"]["verdict"] == "unresolved" and e2["visible_raw.renderQueue"]["rule"] == "cross_stack_render_queue_not_comparable"
        im_rr_bad = copy.deepcopy(im_rr); im_rr_bad["components"][0]["texture"] = "UI_Button_WRONG"; im_cr_bad = copy.deepcopy(im_cr); im_cr_bad["image"]["texture"] = "UI_Button_WRONG"
        e2b = _norm_eval(im_co, im_cr_bad, im_ro, im_rr_bad)
        assert e2b["image.texture"]["verdict"] == "diff" and e2b["image.material"]["verdict"] == "diff", (e2b["image.texture"]["verdict"], e2b["image.material"]["verdict"])
        im_rr_bad2 = copy.deepcopy(im_rr); im_rr_bad2["components"][0]["material"] = {"name": "Sprites/Additive", "shader": "Sprites/Additive"}; im_cr_bad2 = copy.deepcopy(im_cr); im_cr_bad2["image"]["material"] = "Sprites/Additive"; im_cr_bad2["image"]["shader"] = "Sprites/Additive"
        e2c = _norm_eval(im_co, im_cr_bad2, im_ro, im_rr_bad2)
        assert e2c["image.texture"]["verdict"] == "equal" and e2c["image.material"]["verdict"] == "diff" and e2c["image.shader"]["verdict"] == "diff", (e2c["image.texture"]["verdict"], e2c["image.material"]["verdict"], e2c["image.shader"]["verdict"])
        print("selftest[norm-sprite-material] PASS: atlas/spriteTexture↔ImageQuad.texture、Default UI Material/UI/Default↔Sprites/Default 仅默认对 equal；renderQueue 跨栈 unresolved（不冒充 equal）；错贴图/非默认材质仍 diff")

        # R5/R6/R7 Label：字形外框估算/内部字号单位 → unresolved；CJK 回退字体仅显式 spec 允许才归一，着色/未知图集值不吞
        base_m_o = {"_FaceColor": [1.0, 1.0, 1.0, 1.0], "_OutlineColor": [0.0, 0.0, 0.0, 1.0], "_UnderlayColor": [0.0, 0.0, 0.0, 0.5], "_OutlineWidth": 0.0, "_FaceDilate": 0.0, "_OutlineSoftness": 0.0, "_GradientScale": 21.0, "_ScaleRatioA": 0.95238096, "_ScaleRatioB": 0.89285713, "_ScaleRatioC": 0.89285713, "_GlowColor": [0.0, 1.0, 0.0, 0.5]}
        base_m_r = {"_FaceColor": [1, 1, 1, 1], "_OutlineColor": [0, 0, 0, 1], "_UnderlayColor": [0, 0, 0, 0.5], "_OutlineWidth": 0, "_FaceDilate": 0, "_OutlineSoftness": 0, "_GradientScale": 6.0, "_ScaleRatioA": 0.8333333, "_ScaleRatioB": 1.0, "_ScaleRatioC": 0.6770833}
        def _txt_pair(mr_override=None, ro_mat=None):
            mo = copy.deepcopy(base_m_o); mr = copy.deepcopy(base_m_r)
            if ro_mat: mo.update(ro_mat)
            if mr_override: mr.update(mr_override)
            co = {"key": "title", "visible_raw": {"renderQueue": 3000, "rect": [527.3883, 186.93066, 706.694, 52.49994]},
                  "text": {"raw": "通用", "plain": "通用", "fontStyle": "Normal", "fontSize": 53.85, "min": 4.0, "max": 55.0, "alignment": "CaplineLeft", "margin": [0, 0, 0, 0.31549266], "color": [1.0, 1.0, 1.0, 1.0]},
                  "font": {"asset": "Pragati-Regular SDF", "sharedMaterial": "Pragati-Regular Atlas Material", "shader": "TextMeshPro/Distance Field", "material": "Pragati-Regular Atlas Material"}, "mat": mo}
            cr = {"key": "title", "visible_raw": {"renderQueue": 3134, "rect": [527.3901, 186.99058, 72.89996, 52.37872]},
                  "text": {"raw": "通用", "plain": "通用", "fontStyle": "Normal", "fontSize": 4.5, "min": 0.3333333, "max": 4.583333, "alignment": "Center", "margin": [0, 0, 0, 0], "color": [1, 1, 1, 1]},
                  "font": {"asset": "NotoSerifCJK-Regular SDF", "sharedMaterial": "NotoSerifCJK-Regular SDF Material (Instance) (Instance)", "shader": "TextMeshPro/Mobile/Distance Field", "material": "NotoSerifCJK-Regular SDF Material (Instance) (Instance)"}, "mat": mr}
            ro = {"visible_raw": {"renderQueue": 3000}}
            rr = {"visible_raw": {"renderQueue": 3134}, "screenRectEstimated": True, "rawWorld": {"source": "Label._tmpW/_tmpH (private raw)"},
                  "components": [{"type": "Label", "actualFace": "Cjk", "fontSize": 4.5, "fontPxNow": 48.6}]}
            return co, cr, ro, rr
        co, cr, ro, rr = _txt_pair()
        e3 = _norm_eval(co, cr, ro, rr, load_spec())
        for i in range(4):
            assert e3["visible_raw.rect[%d]" % i]["verdict"] == "unresolved" and e3["visible_raw.rect[%d]" % i]["rule"] == "replica_label_glyph_bounds_vs_ugui_layout_rect"
        for f in ("fontSize", "min", "max"):
            assert e3["text." + f]["verdict"] == "unresolved" and e3["text." + f]["rule"] == "replica_label_tmp_units_vs_ugui_design_px"
        assert e3["visible_raw.renderQueue"]["verdict"] == "unresolved"
        assert e3["font.asset"]["verdict"] == "diff" and e3["mat._GradientScale"]["verdict"] == "diff" and e3["text.margin[3]"]["verdict"] == "diff" and e3["text.alignment"]["verdict"] == "diff", "默认 spec 不静默允许 CJK 回退近似"
        sp_cjk = load_spec({"allow_cjk_font_fallback": True})
        co, cr, ro, rr = _txt_pair()
        e4 = _norm_eval(co, cr, ro, rr, sp_cjk)
        for f, rule in (("font.asset", "cjk_font_fallback_alias"), ("font.sharedMaterial", "cjk_font_fallback_material_alias"), ("font.material", "cjk_font_fallback_material_alias"), ("font.shader", "cjk_font_fallback_tmp_mobile_shader_variant"), ("mat._GradientScale", "cjk_font_fallback_atlas_derived_material"), ("mat._ScaleRatioA", "cjk_font_fallback_atlas_derived_material"), ("mat._ScaleRatioB", "cjk_font_fallback_atlas_derived_material"), ("mat._ScaleRatioC", "cjk_font_fallback_atlas_derived_material")):
            assert e4[f]["verdict"] == "equal" and e4[f]["rule"] == rule and e4[f]["normalization"]["rule"] == rule, (f, e4[f]["verdict"], e4[f].get("rule"))
        assert e4["text.margin[3]"]["verdict"] == "diff" and e4["text.alignment"]["verdict"] == "diff" and e4["text.raw"]["verdict"] == "equal", "字体别名不吞对齐/边距真实差异"
        co, cr, ro, rr = _txt_pair(mr_override={"_OutlineWidth": 0.2})
        e4b = _norm_eval(co, cr, ro, rr, sp_cjk)
        assert e4b["mat._GradientScale"]["verdict"] == "diff" and e4b["mat._OutlineWidth"]["verdict"] == "diff", "着色参数不一致时不得归一图集派生材质"
        co, cr, ro, rr = _txt_pair(mr_override={"_GradientScale": 9.0})
        e4c = _norm_eval(co, cr, ro, rr, sp_cjk)
        assert e4c["mat._GradientScale"]["verdict"] == "diff", "非内置 Noto 图集真值的 _GradientScale 不得被别名吞掉"
        print("selftest[norm-label-font] PASS: Label 字形外框 rect / 内部 TMP 字号 → unresolved（不冒充 equal）；CJK 回退字体默认 diff，仅 spec.allow_cjk_font_fallback=true 时 8 条字体/图集派生材质归一 equal；对齐/边距/未知图集值/改着色仍 diff")

        # summarize 机器/人类摘要字段
        s = summarize_run(base_o)
        assert s["trace_error_rows"] == 0 and len(s["snapshots"]) == 1 and s["snapshots"][0]["nodes"] == 2
        assert s["watch_groups"]["hover_anim"]["samples"] > 50
        assert set(s["watch_groups"]["hover_anim"]["targets"].keys()) == {"d1.mode.card"}
        assert set(s["watch_groups"]["hover_anim"]["props"]) == {"alpha", "rect[1]", "scale"}
        assert len(s["markers"]) == 2 and s["counts_by_kind"]["sample"] > 50
        txt = format_summary(s)
        assert "watch groups(1)" in txt and "hover_anim" in txt
        print("selftest[summarize] PASS: kinds/markers=%d/snapshots=1 nodes=2/watch_groups=1 props=3/errors=0" % len(s["markers"]))

        # CLI 入口 smoke（同进程）：写 md/json 文件并读回
        out_md = os.path.join(td, "out", "diff.md")
        out_js = os.path.join(td, "out", "diff.json")
        rc = main(["compare", base_o, base_r, "--out", out_md, "--json", out_js, "--fail-on-diff"])
        assert rc == 0 and os.path.isfile(out_md) and os.path.isfile(out_js)
        with open(out_js, "r", encoding="utf-8") as f:
            j = json.load(f)
        assert j["schema"] == DIFF_SCHEMA and j["verdict"] == "EQUAL" and j["counts"]["diff"] == 0
        print("selftest[cli] PASS: compare --out diff.md --json diff.json --fail-on-diff rc=0 (EQUAL)")

        # ================= 领域状态 domain_state_*.jsonl（合成夹具，按各探针源码字段同形；非实采） =================
        assert res["domain_state"]["present"] is False and res["domain_state"]["status"] == "absent", res["domain_state"]
        assert res["domain_state"]["included_in_verdict"] is True and res["verdict"] == "EQUAL"
        assert "## 领域状态" in md and "无 `domain_state_*.jsonl` 领域状态证据" in md, "无领域状态文件时旧结果不变，MD 仅注明无证据"

        def ds_pair(tag, orows, rrows, channel="account"):
            d = os.path.join(td, "ds_" + tag)
            o = _selftest_write_run(os.path.join(d, "run"), "oracle")
            r = _selftest_write_run(os.path.join(d, "run"), "replica")
            if orows is not None:
                _ds_write_jsonl(os.path.join(o, "domain_state_%s.jsonl" % channel), orows)
            if rrows is not None:
                _ds_write_jsonl(os.path.join(r, "domain_state_%s.jsonl" % channel), rrows)
            return o, r

        def ds_entries(rr):
            return [e for e in rr["entries"] if isinstance(e.get("kind"), str) and e["kind"].startswith("state_")]

        st_base = _ds_base_states()
        rows_o = _ds_account_rows("oracle", st_base)
        rows_r = _ds_account_rows("replica", st_base)

        # 1) 完全相同 → EQUAL
        o1, r1 = ds_pair("identical", rows_o, rows_r)
        rd1 = compare_runs(o1, r1, load_spec())
        assert rd1["verdict"] == "EQUAL" and rd1["counts"]["diff"] == 0 and rd1["counts"]["unresolved"] == 0, rd1["counts"]
        ds1 = rd1["domain_state"]
        assert ds1["present"] and ds1["status"] == "compared" and ds1["included_in_verdict"] is True
        dom1 = ds1["domains"]["account"]
        assert [c["name"] for c in dom1["checkpoints"]] == ["settings_open", "after_toggle"], dom1["checkpoints"]
        assert all(c["status"] == "EQUAL" and c["counts"]["diff"] == 0 and c["counts"]["equal"] > 50 for c in dom1["checkpoints"]), dom1["checkpoints"]
        assert dom1["oracle"]["counts"]["meta"] == 1 and dom1["oracle"]["counts"]["state"] == 2 and dom1["oracle"]["counts"]["error"] == 0 and dom1["oracle"]["counts"]["ack"] == 2
        assert dom1["oracle"]["probes"] == ["AccountSettingsStateProbe/1"] and dom1["oracle"]["declared_domains"] == ["account"]
        assert dom1["oracle"]["checkpoints"][0]["seq"] == 1 and dom1["oracle"]["checkpoints"][1]["seq"] == 2
        assert "audio" in dom1["oracle"]["top_level_keys"] and "system" in dom1["oracle"]["top_level_keys"]
        de1 = ds_entries(rd1)
        dc1 = _counts(de1)
        assert dc1["equal"] > 100 and dc1["diff"] == 0 and dc1["unresolved"] == 0 and dc1["ignored"] == 0, dc1
        md1 = render_markdown(rd1)
        assert "## 领域状态" in md1 and "域 `account` — COMPARED" in md1 and "after_toggle" in md1 and "顶层键概况" in md1
        write_json(os.path.join(td, "ds_identical.json"), rd1)      # allow_nan=False：确认可序列化
        s1 = summarize_run(r1)
        assert s1["domain_state"]["present"] and s1["domain_state"]["domains"]["account"]["counts"]["state"] == 2
        fs1 = format_summary(s1)
        assert "domain_state domains(1)" in fs1 and "name=settings_open seq=1" in fs1 and "name=after_toggle seq=2" in fs1, fs1
        print("selftest[domain-identical] PASS: 双端 account 2 个具名检查点 %d 叶子 equal、diff=0；meta=1/state=2/error=0/ack=2；verdict=EQUAL；MD「领域状态」+ summarize 域摘要齐" % dc1["equal"])

        # 2) 数值容差内 → EQUAL（含 rel 项纯函数检查）
        st_w = copy.deepcopy(st_base)
        st_w[0]["payload"]["audio"]["music"] = 0.8008                         # Δ0.0008 ≤ 0.001 + 1e-6×0.8008
        st_w[0]["payload"]["audio"]["mixerParams"]["VolumeMusic"] = -2.4992   # Δ0.0008
        st_w[0]["payload"]["audio"]["gameStaticData"]["musicVolumeMirror"] = 0.8005
        o2, r2 = ds_pair("within", rows_o, _ds_account_rows("replica", st_w))
        rd2 = compare_runs(o2, r2, load_spec())
        assert rd2["verdict"] == "EQUAL" and rd2["counts"]["diff"] == 0, rd2["counts"]
        h2 = [e for e in rd2["entries"] if e.get("kind") == "state_field" and e.get("checkpoint") == "settings_open" and e.get("path") == "audio.music"]
        assert h2 and h2[0]["verdict"] == "equal" and h2[0]["rule"] == "STATE_NUMERIC_TOL" and abs(abs(h2[0]["diff"]) - 0.0008) < 1e-9
        assert h2[0]["tolerance"] == 0.001 and h2[0]["rel_tolerance"] == 1e-6 and h2[0]["diff"] != 0
        pe_rel_ok = compare_domain_payload("account", "x", {"big": 5000000.0}, {"big": 5000001.0}, {}, {}, load_spec())
        pe_rel_bad = compare_domain_payload("account", "x", {"big": 5000000.0}, {"big": 5000006.0}, {}, {}, load_spec())
        assert pe_rel_ok[0]["verdict"] == "equal" and pe_rel_ok[0]["rule"] == "STATE_NUMERIC_TOL" and pe_rel_bad[0]["verdict"] == "diff"
        print("selftest[domain-tolerance] PASS: audio.music Δ0.0008 / VolumeMusic Δ0.0008 / mirror Δ0.0005 均在 abs=1e-3+rel=1e-6 内 → equal（diff 非零但容差内）；rel 项 5e6±1 equal、±6 diff；verdict=EQUAL")

        # 2b) 非有限浮点 NaN/Inf → unresolved（绝不算 equal/diff）；类型不一致（bool↔int、int↔str）→ diff
        pe_nan = compare_domain_payload("account", "x", {"v": float("nan")}, {"v": 1.0}, {}, {}, load_spec())
        pe_inf = compare_domain_payload("account", "x", {"v": float("inf")}, {"v": float("inf")}, {}, {}, load_spec())
        assert pe_nan[0]["verdict"] == "unresolved" and pe_nan[0]["rule"] == "STATE_NONFINITE" and pe_nan[0]["oracle"] == "nan", pe_nan
        assert pe_inf[0]["verdict"] == "unresolved" and pe_inf[0]["rule"] == "STATE_NONFINITE" and pe_inf[0]["oracle"] == "inf" and pe_inf[0]["replica"] == "inf", pe_inf
        json.dumps({"nan": pe_nan, "inf": pe_inf}, allow_nan=False)
        pe_bt = compare_domain_payload("account", "x", {"v": True}, {"v": 1}, {}, {}, load_spec())
        pe_is = compare_domain_payload("account", "x", {"v": 1}, {"v": "1"}, {}, {}, load_spec())
        pe_if = compare_domain_payload("account", "x", {"v": 1}, {"v": 1.0}, {}, {}, load_spec())
        assert pe_bt[0]["verdict"] == "diff" and pe_bt[0]["rule"] == "STATE_TYPE_MISMATCH"
        assert pe_is[0]["verdict"] == "diff" and pe_is[0]["rule"] == "STATE_TYPE_MISMATCH"
        assert pe_if[0]["verdict"] == "equal" and pe_if[0]["rule"] == "STATE_NUMERIC_TOL", "int↔float 按数值容差（JSON 写出 1 与 1.0 同值）"
        print("selftest[domain-nonfinite-types] PASS: NaN/Inf → unresolved(STATE_NONFINITE，值转字符串仍可 JSON 落盘)；bool↔int、int↔str → diff(STATE_TYPE_MISMATCH)；int↔float 同值走 STATE_NUMERIC_TOL equal")

        # 3) 超差 → DIFF；并验 spec.state_tolerances / state_overrides / state_ignore
        st_b = copy.deepcopy(st_base)
        st_b[0]["payload"]["audio"]["music"] = 0.81                           # Δ0.01
        st_b[1]["payload"]["audio"]["mixerParams"]["VolumeFX"] = -4.75        # Δ0.5
        o3, r3 = ds_pair("beyond", rows_o, _ds_account_rows("replica", st_b))
        rd3 = compare_runs(o3, r3, load_spec())
        assert rd3["verdict"] == "DIFF" and rd3["counts"]["diff"] == 2 and rd3["counts"]["unresolved"] == 0, rd3["counts"]
        h3 = [e for e in rd3["entries"] if e.get("kind") == "state_field" and e.get("verdict") == "diff"]
        assert {e["path"] for e in h3} == {"audio.music", "audio.mixerParams.VolumeFX"} and all(e["rule"] == "STATE_NUMERIC_TOL" for e in h3), h3
        assert any(e["checkpoint"] == "after_toggle" and e["path"] == "audio.mixerParams.VolumeFX" for e in h3)
        assert compare_runs(o3, r3, load_spec({"state_tolerances": {"abs": 0.6}}))["verdict"] == "EQUAL"
        assert compare_runs(o3, r3, load_spec({"state_tolerances": {"abs": 0.02}}))["verdict"] == "DIFF"      # 只放宽到 0.02：VolumeFX Δ0.5 仍超差
        rd3_ov = compare_runs(o3, r3, load_spec({"state_overrides": [{"path": "audio.music", "abs": 0.02}, {"path": "audio.mixerParams.VolumeFX", "tol": 1.0}]}))
        assert rd3_ov["verdict"] == "EQUAL" and [e["tolerance"] for e in rd3_ov["entries"] if e.get("rule") == "STATE_NUMERIC_TOL" and e.get("path") == "audio.music"][0] == 0.02
        rd3_ig = compare_runs(o3, r3, load_spec({"state_ignore": ["audio.music", "audio.mixerParams.VolumeFX"]}))
        assert rd3_ig["verdict"] == "EQUAL" and rd3_ig["counts"]["ignored"] >= 2, rd3_ig["counts"]
        assert {e["path"] for e in rd3_ig["entries"] if e.get("verdict") == "ignored" and e.get("domain") == "account"} == {"audio.music", "audio.mixerParams.VolumeFX"}
        print("selftest[domain-numeric-over] PASS: audio.music Δ0.01 / VolumeFX Δ0.5 超差 → diff=2 verdict=DIFF；spec.state_tolerances.abs=0.6 或 state_overrides(audio.music .02 / VolumeFX 1.0) 或 state_ignore 显式放宽/忽略后才 EQUAL（abs=0.02 仍 DIFF）")

        # 4) 字符串 / 布尔 / 整数严格
        for tag, mut, path, want_rule in [
            ("string", lambda p: p["locale"].__setitem__("current", "French"), "locale.current", "STATE_STRING_EXACT"),
            ("bool", lambda p: p["graphics"].__setitem__("vsync", False), "graphics.vsync", "STATE_BOOL_EXACT"),
            ("int", lambda p: p["general"].__setitem__("DisableBots", 7), "general.DisableBots", "STATE_INT_EXACT"),
        ]:
            st_m = copy.deepcopy(st_base)
            mut(st_m[0]["payload"])
            om, rm = ds_pair("mut_" + tag, rows_o, _ds_account_rows("replica", st_m))
            res_m = compare_runs(om, rm, load_spec())
            hm = [e for e in res_m["entries"] if e.get("kind") == "state_field" and e.get("checkpoint") == "settings_open" and e.get("path") == path]
            assert res_m["verdict"] == "DIFF" and res_m["counts"]["diff"] == 1 and hm and hm[0]["verdict"] == "diff" and hm[0]["rule"] == want_rule, (tag, res_m["counts"], hm)
            print("selftest[domain-mut-%s] PASS: settings_open.%s → diff（规则 %s；diff=%s）verdict=DIFF counts.diff=1" % (tag, path, want_rule, _vfmt(hm[0].get("diff"))))

        # 5) null / unavailable：即使两端一模一样也不得算 equal → UNRESOLVED
        st_u = copy.deepcopy(st_base)
        for st in st_u:
            pf = st["payload"]["profile"]
            pf["saveStateLoaded"] = False
            pf["cosmeticsLoaded"] = False
            pf["avatarIndex"] = -1
            pf["titleIndex"] = -1
            for k in ("nameOverride", "avatarId", "avatarName", "titleId", "titleName"):
                pf[k] = None
            st["unavailable"] = {"profile.identity": "ProfileData._saveTried=false: state not yet loaded by product; probe did not trigger lazy EnsureSave()",
                                 "profile.nameOverride": "ProfileData._nameOverride is null",
                                 "profile.avatar": "avatars not loaded or avatarIndex out of range",
                                 "profile.title": "titles not loaded or titleIndex out of range"}
            st["payload"]["audio"]["prefsRaw"]["MusicVolume"] = None         # 未写过的 pref：null 且不在 unavailable
        o5, r5 = ds_pair("null_unavailable", _ds_account_rows("oracle", st_u), _ds_account_rows("replica", st_u))
        rd5 = compare_runs(o5, r5, load_spec())
        assert rd5["verdict"] == "UNRESOLVED" and rd5["counts"]["diff"] == 0 and rd5["counts"]["missing_replica"] == 0 and rd5["counts"]["missing_oracle"] == 0, rd5["counts"]
        un5 = [e for e in rd5["entries"] if e.get("kind") == "state_unavailable" and e.get("verdict") == "unresolved"]
        nul5 = [e for e in rd5["entries"] if e.get("kind") == "state_field" and e.get("rule") == "STATE_NULL_VALUE" and e.get("verdict") == "unresolved"]
        nul_paths = sorted({e["path"] for e in nul5})
        # 精确同路径的 unavailable 键（profile.nameOverride）已覆盖对应 null 叶子；unavailable 里的「组名」profile.avatar/profile.title
        # 不是 avatarId 等兄弟字段的路径前缀 → 这些 null 叶子另行按 STATE_NULL_VALUE 计未决（宁可多列，绝不漏成 equal）。
        expected_null_paths = sorted(["audio.prefsRaw.MusicVolume", "profile.avatarId", "profile.avatarName", "profile.titleId", "profile.titleName"])
        assert len(un5) == 16 and len(nul5) == 10 and rd5["counts"]["unresolved"] == 26 and rd5["counts"]["equal"] > 0, (len(un5), len(nul5), rd5["counts"])
        assert set(nul_paths) == set(expected_null_paths), nul_paths
        assert any(e["side"] == "oracle" and e["path"] == "profile.identity" for e in un5) and any(e["side"] == "replica" and e["path"] == "profile.avatar" for e in un5)
        assert all(e["checkpoint"] in ("settings_open", "after_toggle") for e in nul5)
        assert not any(e.get("kind") == "state_field" and e.get("path") == "profile.nameOverride" for e in rd5["entries"]), "unavailable 精确覆盖的叶子不再重复计为 equal/diff/STATE_NULL_VALUE"
        assert not any(e.get("verdict") in ("diff", "missing_oracle", "missing_replica") for e in rd5["entries"] if str(e.get("domain", "")) == "account")
        md5u = render_markdown(rd5)
        assert "state_unavailable" in md5u and "profile.identity" in md5u and "STATE_NULL_VALUE" in md5u
        print("selftest[domain-null-unavailable] PASS: 两端相同的 unavailable(4 键×2 检查点×2 端=16) + null 叶子(5 路径×2 检查点=10：未写过的 prefsRaw.MusicVolume + 组名 unavailable 未按前缀覆盖的 4 个 null 兄弟) → unresolved=26 diff=0 仍 verdict=UNRESOLVED（绝不算 EQUAL）")

        # 6) 探针 error 行 → unresolved（diff=0 也不放行）
        er_rows = [{"schema": "wf-domain-state/1", "kind": "error", "domain": "account", "code": "exception", "msg": "synthetic boom",
                    "t_ms": 9500.0, "utc_ms": 1790000000500}]
        o6, r6 = ds_pair("error_row", rows_o, _ds_account_rows("replica", st_base, error_rows=er_rows))
        rd6 = compare_runs(o6, r6, load_spec())
        assert rd6["verdict"] == "UNRESOLVED" and rd6["counts"]["unresolved"] == 1 and rd6["counts"]["diff"] == 0, rd6["counts"]
        h6 = [e for e in rd6["entries"] if e.get("kind") == "state_error"]
        assert len(h6) == 1 and h6[0]["verdict"] == "unresolved" and h6[0]["rule"] == "STATE_ERROR_ROW" and h6[0]["side"] == "replica" and h6[0]["code"] == "exception", h6
        md6 = render_markdown(rd6)
        assert "state_error" in md6 and "synthetic boom" in md6
        print("selftest[domain-error-row] PASS: replica 多一条 kind=error(code=exception) → unresolved=1 rule=STATE_ERROR_ROW；diff=0 仍 verdict=UNRESOLVED")

        # 6b) 负载内分区采集失败 {_error:...} → unresolved（不因该错误串不同而误判 diff）
        st_se = copy.deepcopy(st_base)
        st_se[0]["payload"]["audio"]["mixerParams"]["_error"] = "synthetic partial read failure"
        o6b, r6b = ds_pair("section_error", rows_o, _ds_account_rows("replica", st_se))
        rd6b = compare_runs(o6b, r6b, load_spec())
        assert rd6b["verdict"] == "UNRESOLVED" and rd6b["counts"]["diff"] == 0 and rd6b["counts"]["missing_oracle"] == 0 and rd6b["counts"]["missing_replica"] == 0, rd6b["counts"]
        h6b = [e for e in rd6b["entries"] if e.get("kind") == "state_section_error"]
        assert len(h6b) == 1 and h6b[0]["rule"] == "STATE_SECTION_ERROR" and h6b[0]["path"] == "audio.mixerParams._error" and h6b[0]["verdict"] == "unresolved", h6b
        assert not any(e.get("kind") == "state_field" and str(e.get("path", "")).startswith("audio.mixerParams.") and e.get("verdict") != "equal" for e in rd6b["entries"] if e.get("path") != "audio.mixerParams._error")
        print("selftest[domain-section-error] PASS: replica 负载 audio.mixerParams._error → 该子树 unresolved(rule=STATE_SECTION_ERROR)，同节其余叶子仍 equal；verdict=UNRESOLVED")

        # 7) 检查点缺项 / 多出 → missing_replica / missing_oracle
        st_extra = copy.deepcopy(st_base)
        st_extra.append({"name": "replica_only_ck", "seq": 3, "payload": _ds_clean_payload(), "app_time_s": 15.0})
        o7, r7 = ds_pair("ckpt_missing", rows_o, _ds_account_rows("replica", [st_extra[0], st_extra[2]]))
        rd7 = compare_runs(o7, r7, load_spec())
        assert rd7["verdict"] == "DIFF" and rd7["counts"]["missing_replica"] == 1 and rd7["counts"]["missing_oracle"] == 1 and rd7["counts"]["diff"] == 0, rd7["counts"]
        hm7 = {e["checkpoint"]: e for e in rd7["entries"] if e.get("kind") == "state_checkpoint" and e["verdict"] in ("missing_replica", "missing_oracle")}
        assert hm7["after_toggle"]["verdict"] == "missing_replica" and hm7["after_toggle"]["rule"] == "STATE_CHECKPOINT_MISSING_REPLICA"
        assert hm7["replica_only_ck"]["verdict"] == "missing_oracle" and hm7["replica_only_ck"]["rule"] == "STATE_CHECKPOINT_MISSING_ORACLE"
        dom7 = rd7["domain_state"]["domains"]["account"]
        assert {m["name"]: m["verdict"] for m in dom7["missing"]} == {"after_toggle": "missing_replica", "replica_only_ck": "missing_oracle"}
        assert {c["name"]: c["status"] for c in dom7["checkpoints"]} == {"settings_open": "EQUAL", "after_toggle": "MISSING_REPLICA", "replica_only_ck": "MISSING_ORACLE"}, dom7["checkpoints"]
        md7 = render_markdown(rd7)
        assert "缺项检查点" in md7 and "重名检查点" not in md7 and "after_toggle` → missing_replica" in md7
        print("selftest[domain-checkpoint-missing] PASS: replica 缺 after_toggle → missing_replica=1；多 replica_only_ck → missing_oracle=1；verdict=DIFF")

        # 8) 重名检查点 → UNRESOLVED（不按位置猜配）
        st_dup = copy.deepcopy(st_base)
        dup_ck = copy.deepcopy(st_base[0])
        dup_ck["seq"] = 3
        dup_ck["name"] = "settings_open"
        dup_ck["payload"]["audio"]["music"] = 0.1
        st_dup.append(dup_ck)
        o8, r8 = ds_pair("ckpt_dup", rows_o, _ds_account_rows("replica", st_dup))
        rd8 = compare_runs(o8, r8, load_spec())
        assert rd8["verdict"] == "UNRESOLVED" and rd8["counts"]["unresolved"] == 1 and rd8["counts"]["diff"] == 0, rd8["counts"]
        dom8 = rd8["domain_state"]["domains"]["account"]
        assert dom8["duplicates"] == [{"name": "settings_open", "oracle_count": 1, "replica_count": 2}], dom8["duplicates"]
        h8 = [e for e in rd8["entries"] if e.get("kind") == "state_checkpoint" and e.get("rule") == "STATE_DUPLICATE_NAME"]
        assert len(h8) == 1 and h8[0]["verdict"] == "unresolved" and h8[0]["oracle_count"] == 1 and h8[0]["replica_count"] == 2, h8
        assert "重名检查点" in render_markdown(rd8) and "DUPLICATE_UNRESOLVED" in render_markdown(rd8)
        print("selftest[domain-duplicate-name] PASS: replica settings_open 出现 2 次 → 重名单列 unresolved=1(rule=STATE_DUPLICATE_NAME)，verdict=UNRESOLVED")

        # 9) 单侧证据（replica-only L2）→ 不得 EQUAL；--fail-on-diff 自洽；显式 --ignore-domain-state 才排除
        o9, r9 = ds_pair("replica_only", None, rows_r)
        rd9 = compare_runs(o9, r9, load_spec())
        assert rd9["verdict"] != "EQUAL" and rd9["verdict"] == "DIFF", rd9["verdict"]
        assert rd9["counts"]["missing_oracle"] == 3 and rd9["counts"]["missing_replica"] == 0 and rd9["counts"]["diff"] == 0 and rd9["counts"]["unresolved"] == 0, rd9["counts"]
        ds9 = rd9["domain_state"]
        assert ds9["status"] == "single_sided" and len(ds9["single_sided"]) == 1 and ds9["included_in_verdict"] is True
        ss9 = ds9["single_sided"][0]
        assert ss9["present_side"] == "replica" and ss9["label"] == "replica-only L2" and ss9["missing_verdict"] == "missing_oracle" and ss9["named_checkpoints"] == ["settings_open", "after_toggle"], ss9
        dom9 = ds9["domains"]["account"]
        assert dom9["oracle"] is None and dom9["replica"]["counts"]["state"] == 2 and dom9["status"] == "SINGLE_SIDED_REPLICA_ONLY"
        assert [c["status"] for c in dom9["checkpoints"]] == ["MISSING_ORACLE", "MISSING_ORACLE"]
        md9 = render_markdown(rd9)
        assert "单侧证据（replica-only L2） / missing_oracle" in md9 and "（无 domain_state_account.jsonl）" in md9 and "不得判 EQUAL" in md9
        out9_md = os.path.join(td, "out_ro", "diff.md")
        out9_js = os.path.join(td, "out_ro", "diff.json")
        with contextlib.redirect_stdout(io.StringIO()) as cap9:
            rc9 = main(["compare", o9, r9, "--out", out9_md, "--json", out9_js, "--fail-on-diff"])
        assert rc9 == 1 and "单侧证据（replica-only L2） / missing_oracle" in cap9.getvalue(), (rc9, cap9.getvalue())
        with open(out9_js, "r", encoding="utf-8") as f:
            j9 = json.load(f)
        assert j9["verdict"] == "DIFF" and j9["counts"]["missing_oracle"] == 3 and j9["domain_state"]["single_sided"][0]["label"] == "replica-only L2"
        with contextlib.redirect_stdout(io.StringIO()):
            assert main(["compare", o9, r9, "--out", out9_md, "--json", out9_js]) == 0
        out9_md2 = os.path.join(td, "out_ro", "ignored.md")
        out9_js2 = os.path.join(td, "out_ro", "ignored.json")
        with contextlib.redirect_stdout(io.StringIO()) as cap9b:
            rc9b = main(["compare", o9, r9, "--out", out9_md2, "--json", out9_js2, "--fail-on-diff", "--ignore-domain-state"])
        assert rc9b == 0, (rc9b, cap9b.getvalue())
        with open(out9_js2, "r", encoding="utf-8") as f:
            j9b = json.load(f)
        assert j9b["verdict"] == "EQUAL" and j9b["domain_state"]["included_in_verdict"] is False and j9b["domain_state"]["present"] is True and j9b["counts"]["missing_oracle"] == 0
        with open(out9_md2, "r", encoding="utf-8") as f:
            assert "显式排除" in f.read()
        print("selftest[domain-single-sided-replica] PASS: 仅 replica 有 account domain_state → 域级+2 检查点 missing_oracle=3 verdict=DIFF(≠EQUAL) --fail-on-diff rc=1；不带 --fail-on-diff rc=0(仍 DIFF)；显式 --ignore-domain-state 才 EQUAL rc=0 且报告标注排除")

        o9c, r9c = ds_pair("oracle_only", rows_o, None)
        rd9c = compare_runs(o9c, r9c, load_spec())
        assert rd9c["verdict"] == "DIFF" and rd9c["counts"]["missing_replica"] == 3 and rd9c["counts"]["missing_oracle"] == 0, rd9c["counts"]
        ss9c = rd9c["domain_state"]["single_sided"][0]
        assert ss9c["present_side"] == "oracle" and ss9c["label"] == "oracle-only" and ss9c["missing_verdict"] == "missing_replica"
        assert "单侧证据（oracle-only） / missing_replica" in render_markdown(rd9c)
        print("selftest[domain-single-sided-oracle] PASS: 仅 oracle 有 domain_state → missing_replica=3 verdict=DIFF；MD 标「单侧证据（oracle-only） / missing_replica」")

        # 9b) summarize 每域计数 + 单侧 `state` 子命令（replica-only L2 证据报告；固定 verdict=SINGLE_SIDED_EVIDENCE，不是 PASS）
        st_md = os.path.join(td, "out_state", "state_account.md")
        st_js = os.path.join(td, "out_state", "state_account.json")
        with contextlib.redirect_stdout(io.StringIO()) as cap_st:
            rc_st = main(["state", r9, "--out", st_md, "--json", st_js, "--domain", "account"])
        assert rc_st == 0 and os.path.isfile(st_md) and os.path.isfile(st_js), rc_st
        with open(st_js, "r", encoding="utf-8") as f:
            jst = json.load(f)
        assert jst["schema"] == STATE_REPORT_SCHEMA and jst["verdict"] == "SINGLE_SIDED_EVIDENCE" and jst["side"] == "replica" and jst["evidence_label"] == "replica-only L2", jst.get("verdict")
        assert list(jst["domains"].keys()) == ["account"] and jst["domains"]["account"]["counts"] == {"meta": 1, "state": 2, "error": 0, "ack": 2, "other_total": 0, "other": {}}
        assert [c["name"] for c in jst["domains"]["account"]["checkpoints"]] == ["settings_open", "after_toggle"]
        with open(st_md, "r", encoding="utf-8") as f:
            md_st = f.read()
        assert "SINGLE_SIDED_EVIDENCE" in md_st and "replica-only L2" in md_st and "域 `account`" in md_st and "settings_open" in md_st and "after_toggle" in md_st and "EQUAL" not in md_st.split("口径")[0]
        with contextlib.redirect_stdout(io.StringIO()):
            assert main(["state", os.path.join(r9, "domain_state_account.jsonl")]) == 0
        with contextlib.redirect_stdout(io.StringIO()), contextlib.redirect_stderr(io.StringIO()):
            assert main(["state", base_r]) == 2                    # 没有 domain_state_*.jsonl → 输入错误 2
            assert main(["state", r9, "--domain", "shop"]) == 2    # 指定域无证据 → 2
        print("selftest[domain-state-cli] PASS: state <replica_run> --domain account → verdict=SINGLE_SIDED_EVIDENCE（replica-only L2，非 PASS）；meta=1/state=2/error=0/ack=2；checkpoints=[settings_open, after_toggle]；无证据/无该域 rc=2")

        # 10) 其它探针真实变体：social(data+reason) / shop(schema-shop+why/marker+toplevel) / collection(name+toplevel) / mainmenu(state字符串、无名流)
        social_rows = [
            {"schema": "wf-domain-state/1", "kind": "meta", "domain": "social", "side": "SIDE", "probe": "SocialRuntimeStateProbe/1",
             "probe_version": 1, "interval_ms": 1000, "unity": "6000.2.6f2", "platform": "WindowsPlayer", "is_editor": False,
             "control_file": "control.jsonl", "request_file": "state_request.txt", "output_file": "domain_state_social.jsonl",
             "utc": "2026-12-26T00:00:00Z", "utc_ms": 1790000000000, "started_t_ms": 3000.0, "started_app_time_s": 3.0, "frame": 180},
            {"kind": "marker", "schema": "wf-domain-state/1", "domain": "social", "probe": "SocialRuntimeStateProbe/1", "seq": 1,
             "name": "social_open", "t_ms": 9100.0, "app_time_s": 11.5, "frame": 600, "utc_ms": 1790000000100},
            {"kind": "state", "schema": "wf-domain-state/1", "domain": "social", "side": "SIDE", "probe": "SocialRuntimeStateProbe/1",
             "seq": 2, "reason": "request:social_open", "t_ms": 9101.0, "app_time_s": 11.5001, "frame": 601, "utc_ms": 1790000000101,
             "state_hash": "0f1e2d3c4b5a6978", "changed_sections": ["friends", "blocked"],
             "data": {"storage": {"loaded": True, "version": 3}, "friends": {"count": 2, "rows": [{"name": "A", "online": True}, {"name": "B", "online": False}]},
                      "blocked": {"ids": []}, "challenge": {"open": False}}, "errors": []},
            {"kind": "ack", "schema": "wf-domain-state/1", "domain": "social", "probe": "SocialRuntimeStateProbe/1", "cmd": "ping", "seq": 3,
             "t_ms": 9200.0, "frame": 650, "utc_ms": 1790000000200},
        ]
        so_rows = [dict(r, side="oracle") if r.get("side") == "SIDE" else copy.deepcopy(r) for r in social_rows]
        sr_rows = [dict(r, side="replica") if r.get("side") == "SIDE" else copy.deepcopy(r) for r in social_rows]
        sr_rows[2].update({"t_ms": 9307.5, "app_time_s": 11.61, "frame": 700, "utc_ms": 1790000000999, "state_hash": "ffffffffffffffff", "changed_sections": ["friends"]})
        o10, r10 = ds_pair("variant_social", so_rows, sr_rows, channel="social")
        rd10 = compare_runs(o10, r10, load_spec())
        assert rd10["verdict"] == "EQUAL", (rd10["verdict"], [e for e in rd10["entries"] if e["verdict"] not in ("equal", "ignored")][:5])
        dom10 = rd10["domain_state"]["domains"]["social"]
        assert [c["name"] for c in dom10["checkpoints"]] == ["social_open"] and dom10["checkpoints"][0]["status"] == "EQUAL"
        assert dom10["oracle"]["counts"] == {"meta": 1, "state": 1, "error": 0, "ack": 1, "other_total": 1, "other": {"marker": 1}}, dom10["oracle"]["counts"]
        assert dom10["oracle"]["checkpoints"][0]["name_source"] == "reason:request" and dom10["oracle"]["checkpoints"][0]["payload_source"] == "data"
        assert sorted(dom10["oracle"]["top_level_keys"].keys()) == ["blocked", "challenge", "friends", "storage"]
        assert not any(e.get("path") in ("t_ms", "reason", "state_hash", "changed_sections", "errors") for e in ds_entries(rd10))
        print("selftest[domain-variant-social] PASS: reason=request:social_open → name=social_open；负载取 data；时间/state_hash/changed_sections 不入判据；marker 行计入 other=1；verdict=EQUAL")

        def shop_state(why, marker, ctl, seq, t_ms, errors=None):
            row = {"schema": "wf-domain-state-shop/1", "kind": "state", "seq": seq, "why": why, "marker": marker, "ctl_seq": ctl,
                   "t_ms": t_ms, "app_time_s": t_ms / 1000.0, "frame": int(t_ms / 16.7), "utc": "2026-12-26T00:00:00Z",
                   "utc_ms": 1790000000000 + seq, "probe": "ShopEconomyStateProbe/1", "unity": "6000.2.6f2", "is_editor": False,
                   "interval_ms": 1000.0, "error_count": len(errors or []), "errors": errors or [],
                   "wallet": {"gold": 2000, "crystals": 9999, "source": "memory+disk"},
                   "shop_pages": {"current_tab": "packs", "mounted": True, "offers": [{"id": "PK01", "price": 150, "owned": 1}]},
                   "ledger": {"purchases": 2, "last": {"sku": "PK01", "ok": True}}, "inventory": {"packs": {"PK01": 1}}, "ui_shop": {"open": True}}
            return row
        shop_o = [shop_state("periodic", None, -1, 4, 8900.0), shop_state("marker", "shop_packs", 2, 5, 9100.0)]
        shop_r = [shop_state("periodic", None, -1, 7, 8800.0), shop_state("marker", "shop_packs", 2, 8, 9333.0)]
        o10s, r10s = ds_pair("variant_shop", shop_o, shop_r, channel="shop")
        rd10s = compare_runs(o10s, r10s, load_spec())
        assert rd10s["verdict"] == "EQUAL", (rd10s["verdict"], [e for e in rd10s["entries"] if e["verdict"] not in ("equal", "ignored")][:5])
        dom10s = rd10s["domain_state"]["domains"]["shop"]
        assert [c["name"] for c in dom10s["checkpoints"]] == ["shop_packs"] and dom10s["checkpoints"][0]["status"] == "EQUAL"
        assert dom10s["oracle"]["checkpoints"][0]["name_source"] == "why:marker+marker" and dom10s["oracle"]["checkpoints"][0]["payload_source"] == "toplevel"
        assert dom10s["oracle"]["unnamed_state_rows"] == 1 and dom10s["oracle"]["counts"] == {"meta": 0, "state": 2, "error": 0, "ack": 0, "other_total": 0, "other": {}}
        assert sorted(dom10s["oracle"]["top_level_keys"].keys()) == ["inventory", "ledger", "shop_pages", "ui_shop", "wallet"], dom10s["oracle"]["top_level_keys"]
        shop_r_err = copy.deepcopy(shop_r)
        shop_r_err[1]["errors"] = [{"section": "ledger", "type": "NullReferenceException", "msg": "synthetic ledger read failed"}]
        shop_r_err[1]["error_count"] = 1
        o10e, r10e = ds_pair("variant_shop_err", shop_o, shop_r_err, channel="shop")
        rd10e = compare_runs(o10e, r10e, load_spec())
        h10e = [e for e in rd10e["entries"] if e.get("kind") == "state_section_error" and e.get("rule") == "STATE_SECTION_ERRORS"]
        assert rd10e["verdict"] == "UNRESOLVED" and rd10e["counts"]["diff"] == 0 and len(h10e) == 1 and h10e[0]["side"] == "replica" and "ledger" in h10e[0]["message"], (rd10e["counts"], h10e)
        print("selftest[domain-variant-shop] PASS: wf-domain-state-shop/1 无 meta/domain → 通道取自文件名；why=marker+marker=shop_packs 为具名检查点、periodic 无名只计数；toplevel 负载剥 probe/时钟/errors；errors[] 非空 → STATE_SECTION_ERRORS unresolved")

        def coll_meta(side):
            return {"schema": "wf-domain-state/1", "kind": "meta", "side": side, "probe": "CollectionDeckPersistenceStateProbe/1", "probeVersion": 1,
                    "domain": "collection_deck_reward", "scenario": "selftest.dummy", "utc": "2026-12-26T00:00:00Z", "utc_ms": 1790000000000,
                    "t_ms": 3000.0, "app_time_s": 3.0, "frame": 180, "unity": "6000.2.6f2", "platform": "WindowsPlayer", "state_interval_ms": 500.0,
                    "logs_listened": True, "output": {"state_file": "domain_state_collection.jsonl", "control_file": "collection_control.jsonl"},
                    "control": "append {\"seq\":N,\"cmd\":\"state|ping|stop\",\"name\":\"checkpoint\"} to collection_control.jsonl", "notes": "synthetic"}

        def coll_state(seq, state_seq, reason, name, t_ms, deck_name="Aggro"):
            return {"schema": "wf-domain-state/1", "kind": "state", "domain": "collection_deck_reward", "probe": "CollectionDeckPersistenceStateProbe/1",
                    "seq": seq, "state_seq": state_seq, "reason": reason, "name": name, "scenario": "selftest.dummy", "t_ms": t_ms,
                    "app_time_s": t_ms / 1000.0, "frame": int(t_ms / 16.7), "utc_ms": 1790000000000 + seq, "scaled_dt_ms": 16.666664,
                    "unscaled_dt_ms": 16.666664, "time_scale": 1.0, "windows": {"open": ["DeckEditorWindow"], "current": "DeckEditorWindow"},
                    "collection": {"tab": "decks", "cells": 12}, "card_detail": {"open": False, "card": {"id": "UM01"}},
                    "deck_editor": {"attached": True, "dirty": True, "deck_name": deck_name, "cards": [{"id": "UM01", "count": 2}, {"id": "UM02", "count": 2}], "count": 4},
                    "card_progress": {"owned": 100, "levels": {"UM01": 2}}, "wallet": {"gold": 2000, "crystals": 9999}, "daily": {"day": 1},
                    "forge": {"points": 0}, "campaign": {"um_nodes": 3}, "storage": {"decks_file": "WarpforgeDecks.json", "digest": "abc123"},
                    "probe": {"state_interval_ms": 500.0, "state_count": state_seq, "logs_hooked": True}}

        def coll_rows(side, t_shift):
            return [coll_meta(side), coll_state(1, 1, "periodic", "", 9000.0 + t_shift), coll_state(2, 2, "transition", "deck_editor_open", 9150.0 + t_shift),
                    {"schema": "wf-domain-state/1", "kind": "ack", "domain": "collection_deck_reward", "probe": "CollectionDeckPersistenceStateProbe/1", "seq": 3, "cmd": "ping", "ok": True, "t_ms": 9200.0},
                    {"schema": "wf-domain-state/1", "kind": "deck_event", "type": "dirty_changed", "domain": "collection_deck_reward", "probe": "CollectionDeckPersistenceStateProbe/1", "seq": 4, "t_ms": 9210.0, "from": False, "to": True}]

        o10c, r10c = ds_pair("variant_collection", coll_rows("oracle", 0.0), coll_rows("replica", 137.0), channel="collection")
        rd10c = compare_runs(o10c, r10c, load_spec())
        assert rd10c["verdict"] == "EQUAL", (rd10c["verdict"], [e for e in rd10c["entries"] if e["verdict"] not in ("equal", "ignored")][:5])
        dom10c = rd10c["domain_state"]["domains"]["collection"]
        assert [c["name"] for c in dom10c["checkpoints"]] == ["deck_editor_open"] and dom10c["checkpoints"][0]["status"] == "EQUAL"
        assert dom10c["oracle"]["checkpoints"][0]["name_source"] == "name" and dom10c["oracle"]["checkpoints"][0]["payload_source"] == "toplevel"
        assert dom10c["oracle"]["counts"] == {"meta": 1, "state": 2, "error": 0, "ack": 1, "other_total": 1, "other": {"deck_event": 1}}, dom10c["oracle"]["counts"]
        assert dom10c["oracle"]["unnamed_state_rows"] == 1 and dom10c["oracle"]["declared_domains"] == ["collection_deck_reward"]
        assert sorted(dom10c["oracle"]["top_level_keys"].keys()) == ["campaign", "card_detail", "card_progress", "collection", "daily", "deck_editor", "forge", "storage", "wallet", "windows"], sorted(dom10c["oracle"]["top_level_keys"].keys())
        assert not any(str(e.get("path", "")).startswith("probe") for e in ds_entries(rd10c))
        # 回归：collection state 行顶层 probe 是簿记对象（不是字符串）→ probes[] 只能留 meta/log 的 ProbeName 串；所有下游 join 不得崩
        assert dom10c["oracle"]["probes"] == ["CollectionDeckPersistenceStateProbe/1"] and dom10c["replica"]["probes"] == ["CollectionDeckPersistenceStateProbe/1"], (dom10c["oracle"]["probes"], dom10c["replica"]["probes"])
        assert all(isinstance(x, str) for x in dom10c["oracle"]["probes"])
        fs10c = format_summary(summarize_run(r10c))
        assert "probe=CollectionDeckPersistenceStateProbe/1" in fs10c and "[collection]" in fs10c, fs10c
        rep10c = build_state_report(r10c, domains=["collection"])
        md_rep10c = render_state_report(rep10c)
        assert "CollectionDeckPersistenceStateProbe/1" in md_rep10c and rep10c["domains"]["collection"]["probes"] == ["CollectionDeckPersistenceStateProbe/1"] and "SINGLE_SIDED_EVIDENCE" in md_rep10c
        print("selftest[domain-variant-collection] PASS: domain=collection_deck_reward 但通道按文件名=collection；name=deck_editor_open 具名、periodic 无名不配对；toplevel 负载剥 probe 簿记与时钟（→10 个语义节）；probes[] 只剩 ProbeName 串（dict 簿记不入）且 summarize/state 报告渲染不崩；verdict=EQUAL")

        mm_meta = lambda side: {"kind": "meta", "schema": "wf-runtime-domain-state/1", "domain": "mainmenu", "side": side, "probe": "MainMenuRuntimeStateProbe/1", "probeVersion": "1",
                                "unity": "6000.2.6f2", "platform": "WindowsPlayer", "isEditor": "false", "screenWidth": 1600, "screenHeight": 900, "scenario": "selftest.dummy",
                                "sections": ["mainMenu", "windows", "nav", "topBar", "modeCards", "badges", "messageToast", "toastNotifications", "eventBadges", "inbox"]}
        mm_payload = {"mainMenu": {"open": True, "windowCount": 1}, "windows": [{"name": "MainMenu", "state": "Open"}], "nav": {"selected": "home", "hover": ""}, "topBar": {"gold": "2,000"}, "modeCards": {"count": 5}}
        mm_payload_str = json.dumps(mm_payload, ensure_ascii=False, separators=(",", ":"))

        def mm_state(side, seq, t_ms, payload_str, changed):
            return {"kind": "state", "schema": "wf-runtime-domain-state/1", "side": side, "seq": seq, "t_ms": t_ms, "utc_ms": 1790000000000 + seq,
                    "app_time_s": t_ms / 1000.0, "frame": int(t_ms / 16.7), "scaled_dt_ms": 16.666664, "unscaled_dt_ms": 16.666664, "time_scale": 1.0,
                    "heartbeat": False, "changed": changed, "state": payload_str}

        o10m, r10m = ds_pair("variant_mainmenu", [mm_meta("oracle"), mm_state("oracle", 3, 9100.0, mm_payload_str, ["mainMenu", "nav"])],
                             [mm_meta("replica"), mm_state("replica", 7, 9333.0, mm_payload_str, ["mainMenu"])], channel="mainmenu")
        rd10m = compare_runs(o10m, r10m, load_spec())
        assert rd10m["verdict"] == "UNRESOLVED" and rd10m["counts"]["diff"] == 0 and rd10m["counts"]["unresolved"] == 1, rd10m["counts"]
        h10m = [e for e in rd10m["entries"] if e.get("kind") == "state_domain"]
        assert len(h10m) == 1 and h10m[0]["rule"] == "STATE_NO_NAMED_CHECKPOINTS" and h10m[0]["verdict"] == "unresolved", h10m
        dom10m = rd10m["domain_state"]["domains"]["mainmenu"]
        assert dom10m["status"] == "UNRESOLVED_NO_NAMED_CHECKPOINTS" and dom10m["oracle"]["unnamed_state_rows"] == 1 and dom10m["oracle"]["checkpoints"] == []
        assert dom10m["oracle"]["checkpoints"] == [] and dom10m["oracle"]["probes"] == ["MainMenuRuntimeStateProbe/1"] and dom10m["oracle"]["declared_domains"] == ["mainmenu"]
        assert sorted(dom10m["oracle"]["top_level_keys"].keys()) == ["mainMenu", "modeCards", "nav", "topBar", "windows"]
        md10m = render_markdown(rd10m)
        assert "UNRESOLVED_NO_NAMED_CHECKPOINTS" in md10m and "未命名流式 state 行" in md10m
        mm_norm = normalize_state_row(mm_state("oracle", 3, 9100.0, mm_payload_str, ["mainMenu"]), 2, "mainmenu")
        assert mm_norm["payload"]["nav"]["selected"] == "home" and mm_norm["payload_source"] == "state" and mm_norm["named"] is False
        mm_bad = normalize_state_row(mm_state("replica", 7, 9333.0, mm_payload_str.replace('"home"', '"shop"'), ["nav"]), 2, "mainmenu")
        mm_diff = compare_domain_payload("mainmenu", "(unnamed)", mm_norm["payload"], mm_bad["payload"], {}, {}, load_spec())
        assert [e["path"] for e in mm_diff if e["verdict"] == "diff"] == ["nav.selected"], mm_diff
        print("selftest[domain-variant-mainmenu] PASS: wf-runtime-domain-state/1 的 state 是 JSON 字符串（真实落盘也见过对象形态，两种都接受）→解析出 5 个顶层键；无具名行 → STATE_NO_NAMED_CHECKPOINTS unresolved（不因两端都不具名而 EQUAL）；纯函数载荷对比可检出 nav.selected diff")

        # 其它变体也走一遍 summarize 文本 + state 单侧报告渲染（防同类 join/类型崩溃）
        for rr_v, ch_v in ((r10s, "shop"), (r10, "social"), (r10m, "mainmenu")):
            fs_v = format_summary(summarize_run(rr_v))
            rep_v = build_state_report(rr_v, domains=[ch_v])
            md_v = render_state_report(rep_v)
            assert "SINGLE_SIDED_EVIDENCE" in md_v and ch_v in rep_v["domains"] and ("[%s]" % ch_v) in fs_v
            json.dumps(rep_v, ensure_ascii=False, allow_nan=False)

        # ================= 真实产物裁剪回归：selfproof1_ro 的 account（真实 7 section/unavailable/ack）+ collection（真实 probe 对象触发原崩溃） =================
        acc_o, coll_o = _ds_real_shape_rows("oracle")
        acc_r, coll_r = _ds_real_shape_rows("replica")
        d_real = os.path.join(td, "ds_real_shape")
        oo = _selftest_write_run(os.path.join(d_real, "run"), "oracle")
        rr = _selftest_write_run(os.path.join(d_real, "run"), "replica")
        _ds_write_jsonl(os.path.join(oo, "domain_state_account.jsonl"), acc_o)
        _ds_write_jsonl(os.path.join(oo, "domain_state_collection.jsonl"), coll_o)
        _ds_write_jsonl(os.path.join(rr, "domain_state_account.jsonl"), acc_r)
        _ds_write_jsonl(os.path.join(rr, "domain_state_collection.jsonl"), coll_r)

        rep_real = build_state_report(rr)
        assert rep_real["side"] == "replica" and rep_real["evidence_label"] == "replica-only L2" and rep_real["verdict"] == STATE_REPORT_VERDICT
        assert sorted(rep_real["domains"].keys()) == ["account", "collection"], sorted(rep_real["domains"].keys())
        ra = rep_real["domains"]["account"]
        assert ra["counts"] == {"meta": 1, "state": 1, "error": 0, "ack": 1, "other_total": 0, "other": {}}, ra["counts"]
        assert ra["probes"] == ["AccountSettingsStateProbe/1"] and ra["declared_domains"] == ["account"] and ra["schemas"] == ["wf-domain-state/1"]
        assert len(ra["checkpoints"]) == 1 and ra["unnamed_state_rows"] == 0
        cpa = ra["checkpoints"][0]
        assert cpa["name"] == "selfproof_mainmenu_state" and cpa["seq"] == 1 and cpa["name_source"] == "name" and cpa["leaf_count"] == 65, cpa
        assert cpa["top_level_keys"] == ["account", "audio", "general", "graphics", "locale", "profile", "system"], cpa["top_level_keys"]
        assert cpa["unavailable"] == ["profile.nameOverride"] and cpa["section_errors"] == 0
        assert ra["top_level_keys"]["audio"] == {"count": 1, "types": ["object"]} and len(ra["top_level_keys"]) == 7
        assert ra["acks"] == [{"line": 3, "source_file": "domain_state_account.jsonl", "seq": 1, "cmd": "state", "ok": True, "name": "selfproof_mainmenu_state"}], ra["acks"]
        rc_ = rep_real["domains"]["collection"]
        assert rc_["counts"] == {"meta": 1, "state": 1, "error": 0, "ack": 0, "other_total": 1, "other": {"log": 1}}, rc_["counts"]
        assert rc_["probes"] == ["CollectionDeckPersistenceStateProbe/1"] and all(isinstance(x, str) for x in rc_["probes"]), rc_["probes"]
        assert rc_["checkpoints"] == [] and rc_["unnamed_state_rows"] == 1 and rc_["unnamed_states_sample"][0]["reason"] == "startup"
        assert rc_["unnamed_states_sample"][0]["payload_source"] == "toplevel"
        assert sorted(rc_["top_level_keys"].keys()) == ["campaign", "card_detail", "card_progress", "collection", "daily", "deck_editor", "forge", "storage", "wallet", "windows"], sorted(rc_["top_level_keys"].keys())
        assert rc_["top_level_keys"]["collection"] == {"count": 1, "types": ["null"]} and rc_["top_level_keys"]["card_detail"] == {"count": 1, "types": ["null"]}
        assert rc_["top_level_keys"]["deck_editor"] == {"count": 1, "types": ["null"]} and rc_["top_level_keys"]["windows"] == {"count": 1, "types": ["object"]}
        md_real = render_state_report(rep_real)
        assert "SINGLE_SIDED_EVIDENCE" in md_real and "AccountSettingsStateProbe/1" in md_real and "CollectionDeckPersistenceStateProbe/1" in md_real
        assert "selfproof_mainmenu_state" in md_real and "profile.nameOverride" in md_real and "域 `collection`" in md_real
        write_json(os.path.join(td, "real_shape_state.json"), rep_real)
        out_rmd = os.path.join(td, "real_shape_out", "state.md")
        out_rjs = os.path.join(td, "real_shape_out", "state.json")
        with contextlib.redirect_stdout(io.StringIO()) as cap_r:
            rc_real_cli = main(["state", rr, "--out", out_rmd, "--json", out_rjs])
        assert rc_real_cli == 0 and os.path.isfile(out_rmd) and os.path.isfile(out_rjs) and "SINGLE_SIDED_EVIDENCE" in cap_r.getvalue()
        with open(out_rjs, "r", encoding="utf-8") as f:
            jr_cli = json.load(f)
        assert jr_cli["domains"]["account"]["checkpoints"][0]["leaf_count"] == 65 and jr_cli["domains"]["collection"]["probes"] == ["CollectionDeckPersistenceStateProbe/1"]

        s_real = summarize_run(rr)
        assert s_real["domain_state"]["present"] and sorted(s_real["domain_state"]["domains"].keys()) == ["account", "collection"]
        fs_real = format_summary(s_real)
        assert "[account]" in fs_real and "[collection]" in fs_real and "probe=AccountSettingsStateProbe/1" in fs_real and "probe=CollectionDeckPersistenceStateProbe/1" in fs_real
        assert "name=selfproof_mainmenu_state seq=1" in fs_real and "counts: meta=1 state=1(named=1 unnamed=0) error=0 ack=1 other=0" in fs_real
        assert "counts: meta=1 state=1(named=0 unnamed=1) error=0 ack=0 other=1 log=1" in fs_real, fs_real

        rreal = compare_runs(oo, rr, load_spec())
        assert rreal["verdict"] == "UNRESOLVED" and rreal["counts"] == {"equal": 149, "diff": 0, "missing_oracle": 0, "missing_replica": 0, "unresolved": 7, "ignored": 7}, (rreal["verdict"], rreal["counts"])
        domr_a = rreal["domain_state"]["domains"]["account"]
        assert domr_a["status"] == "COMPARED" and domr_a["oracle"]["probes"] == ["AccountSettingsStateProbe/1"]
        assert domr_a["checkpoints"][0]["status"] == "UNRESOLVED" and domr_a["checkpoints"][0]["counts"] == {"equal": 60, "diff": 0, "missing_oracle": 0, "missing_replica": 0, "unresolved": 6, "ignored": 0}, domr_a["checkpoints"]
        domr_c = rreal["domain_state"]["domains"]["collection"]
        assert domr_c["status"] == "UNRESOLVED_NO_NAMED_CHECKPOINTS" and domr_c["oracle"]["probes"] == ["CollectionDeckPersistenceStateProbe/1"] and domr_c["oracle"]["counts"]["other"] == {"log": 1}
        un_r = [e for e in rreal["entries"] if e.get("domain") == "account" and e["verdict"] == "unresolved"]
        assert sorted((e["kind"], e["rule"], e.get("path")) for e in un_r) == sorted([
            ("state_unavailable", "STATE_UNAVAILABLE", "profile.nameOverride"), ("state_unavailable", "STATE_UNAVAILABLE", "profile.nameOverride"),
            ("state_field", "STATE_NULL_VALUE", "general.SmallScreenUI"), ("state_field", "STATE_NULL_VALUE", "general.AutoZoom"),
            ("state_field", "STATE_NULL_VALUE", "general.SuperSampling"), ("state_field", "STATE_NULL_VALUE", "general.CardsTextInHand")]), un_r
        assert not any(e.get("path") == "profile.nameOverride" for e in rreal["entries"] if e.get("kind") == "state_field"), "真实 unavailable 精确覆盖的 null 叶不再计 STATE_NULL_VALUE"
        md_rr = render_markdown(rreal)
        assert "域 `account` — COMPARED" in md_rr and "域 `collection` — UNRESOLVED_NO_NAMED_CHECKPOINTS" in md_rr and "STATE_NULL_VALUE" in md_rr and "STATE_NO_NAMED_CHECKPOINTS" in md_rr
        write_json(os.path.join(td, "real_shape_diff.json"), rreal)
        print("selftest[domain-real-shape-selfproof1] PASS: 真实裁剪夹具（account 真 7 section/65 叶/unavailable=profile.nameOverride×1/ack ok=true；collection state 顶层 probe 为对象）→ state 报告 rc=0 不崩（meta1/state1/ack1；collection probes 仅剩 ProbeName 串、10 顶层键含 3 null）；summarize 文本不崩；自对比 equal=149 diff=0 unresolved=7（account 60 equal + 6 unresolved：unavailable 2 端 + 4 个真实 null 叶；collection 无名行→STATE_NO_NAMED_CHECKPOINTS 1）ignored=7 verdict=UNRESOLVED")

    print("wf_runtime_diff selftest: ALL PASS")
    return 0


# ------------------------------------------------------------------ 单侧领域状态报告（L2 证据用；不做跨端对比）
def load_domain_state_evidence(arg, domains=None):
    """读单个 run 目录的 domain_state_*.jsonl，或直接给一个 domain_state_*.jsonl 文件。"""
    p = os.path.abspath(arg)
    if os.path.isfile(p):
        ch = domain_state_channel_from_path(p)
        if not ch:
            raise DiffError("不是 domain_state_*.jsonl 文件: %s" % p)
        ds = {"run_dir": os.path.dirname(p), "present": True, "channels": {}}
        try:
            ds["channels"][ch] = _merge_domain_state_files(ch, [load_domain_state_file(p, ch)])
        except OSError as e:
            raise DiffError("读取失败 %s: %s" % (p, e))
    elif os.path.isdir(p):
        ds = collect_domain_state_dir(p)
        if not ds["present"]:
            raise DiffError("目录里没有 domain_state_*.jsonl: %s" % p)
    else:
        raise DiffError("找不到 run 目录/领域状态文件: %s" % arg)
    if domains:
        want = []
        for d in domains:
            k = str(d).strip().lower()
            k = {"collection_deck_reward": "collection", "main_menu": "mainmenu"}.get(k, k)
            if k not in want:
                want.append(k)
        missing = [k for k in want if k not in ds["channels"]]
        if missing:
            raise DiffError("指定域 %s 没有证据（现有通道：%s）: %s" % (missing, sorted(ds["channels"].keys()), p))
        ds = {"run_dir": ds["run_dir"], "present": True, "channels": {k: ds["channels"][k] for k in want}}
    return ds


def build_state_report(arg, domains=None, expected_side=None):
    """单侧领域状态报告（JSON 友好）。verdict 固定 SINGLE_SIDED_EVIDENCE：只陈述本端探针落盘，不是 EQUAL/PASS。"""
    ds = load_domain_state_evidence(arg, domains)
    side = expected_side
    rm = _load_run_meta(ds["run_dir"])
    if isinstance(rm, dict) and rm.get("side") in ("oracle", "replica"):
        side = rm["side"]
    if side is None:
        # 回退：同目录 runtime_trace.jsonl 的 meta.side（单侧报告也常对着已有 run 目录出）
        tp = os.path.join(ds["run_dir"], "runtime_trace.jsonl")
        if os.path.isfile(tp):
            try:
                with open(tp, "r", encoding="utf-8", errors="replace") as f:
                    for _ in range(50):
                        ln = f.readline()
                        if not ln:
                            break
                        try:
                            rr = json.loads(ln)
                        except Exception:
                            continue
                        if isinstance(rr, dict) and rr.get("kind") == "meta" and rr.get("side") in ("oracle", "replica"):
                            side = rr["side"]
                            break
            except OSError:
                pass
    if side is None:
        seen = []
        for merged in ds["channels"].values():
            for s in merged["sides"]:
                if s not in seen:
                    seen.append(s)
        if len(seen) == 1:
            side = seen[0]
    if side == "replica":
        evidence = "replica-only L2（复刻 Player 运行期单侧证据）"
    elif side == "oracle":
        evidence = "oracle-only（原版运行时观察；非双端对拍）"
    else:
        evidence = "single-sided（端别未知）"
    doms = {ch: summarize_domain_channel(ch, merged, unnamed_sample=100000) for ch, merged in ds["channels"].items()}
    return {"schema": STATE_REPORT_SCHEMA, "generated_utc": utc_now(), "tool": "wf_runtime_diff.py state",
            "run_dir": ds["run_dir"], "side": side, "evidence": evidence, "evidence_label": ("replica-only L2" if side == "replica" else ("oracle-only" if side == "oracle" else "single-sided")),
            "verdict": STATE_REPORT_VERDICT,
            "note": "单侧领域状态证据报告：只列本端探针实际落盘的 state/meta/error/ack；不做跨端比较，不是 EQUAL/PASS 结论。双端对齐请用 compare。",
            "domains": doms}


def render_state_report(rep):
    L = []
    add = L.append
    add("# 领域状态单侧报告 · %s（%s）" % (rep["verdict"], rep["evidence_label"]))
    add("")
    add("- 生成：%s · 工具：%s · schema %s" % (rep["generated_utc"], rep["tool"], rep["schema"]))
    add("- run 目录：`%s` · 端：**%s** · 证据级别：**%s**" % (rep["run_dir"], rep.get("side"), rep["evidence"]))
    add("- 口径：%s" % rep["note"])
    add("")
    add("## 域概况")
    add("")
    add("| 域 | 文件 (md5) | 声明 domain | schema | probe | meta | state（具名/无名） | error | ack | 其他 | 解析错 |")
    add("| --- | --- | --- | --- | --- | ---: | --- | ---: | ---: | --- | ---: |")
    for ch, d in rep["domains"].items():
        c = d["counts"]
        files = ", ".join("%s (`%s`)" % (fn, (d["file_md5"].get(fn) or "")[:12]) for fn in d["files"])
        add("| %s | %s | %s | %s | %s | %d | %d（%d/%d） | %d | %d | %d%s | %d |" % (
            _code(ch), files, _vfmt(",".join(d["declared_domains"]) or "—"), _vfmt(",".join(d["schemas"]) or "—"),
            _vfmt(",".join(d["probes"]) or "—"), c["meta"], c["state"], d["named_checkpoint_rows"], d["unnamed_state_rows"],
            c["error"], c["ack"], c["other_total"], (" " + _vfmt(c["other"])) if c["other"] else "", len(d["parse_errors"])))
    add("")
    for ch, d in rep["domains"].items():
        add("## 域 `%s`" % ch)
        add("")
        tk = d.get("top_level_keys") or {}
        if tk:
            add("### 顶层键概况（state 负载）")
            add("")
            add("| 顶层键 | 出现次数 | 类型 |")
            add("| --- | ---: | --- |")
            for k, v in tk.items():
                add("| %s | %d | %s |" % (_code(k), v["count"], ",".join(v["types"])))
            add("")
        add("### 具名检查点（name / seq）")
        add("")
        if not d["checkpoints"]:
            add("无具名检查点（该探针只写了未命名流式行，或尚未触发 state）。")
            add("")
        else:
            add("| 检查点 name | seq | 来源 | reason | app_time_s | 顶层键 | 叶子数 | unavailable | 分区错误 |")
            add("| --- | ---: | --- | --- | ---: | --- | ---: | --- | ---: |")
            for cp in d["checkpoints"]:
                add("| %s | %s | %s | %s | %s | %s | %d | %s | %d |" % (
                    _code(cp["name"]), _vfmt(cp["seq"]), _vfmt(cp["name_source"]), _vfmt(cp["reason"]), _vfmt(cp["app_time_s"]),
                    _vfmt(", ".join(cp["top_level_keys"]), 240), cp["leaf_count"], _vfmt(", ".join(cp["unavailable"]) or "—", 200), cp["section_errors"]))
            add("")
        if d["unnamed_state_rows"]:
            add("### 未命名流式 state 行（共 %d 条；不参与 name 对齐%s）" % (d["unnamed_state_rows"], "，下表全列" if len(d["unnamed_states_sample"]) == d["unnamed_state_rows"] else "，下表列前 %d 条" % len(d["unnamed_states_sample"])))
            add("")
            add("| seq | reason | app_time_s | 变化/顶层键 | 叶子数 |")
            add("| ---: | --- | ---: | --- | ---: |")
            for cp in d["unnamed_states_sample"]:
                add("| %s | %s | %s | %s | %d |" % (_vfmt(cp["seq"]), _vfmt(cp["reason"]), _vfmt(cp["app_time_s"]), _vfmt(", ".join(cp["top_level_keys"]), 240), cp["leaf_count"]))
            add("")
        if d["errors"]:
            add("### 探针 error 行（%d 条 → 对拍时 unresolved）" % len(d["errors"]))
            add("")
            for e in d["errors"]:
                add("- line %s seq=%s code=%s where=%s section=%s：%s" % (e.get("line"), e.get("seq"), _vfmt(e.get("code")), _vfmt(e.get("where")), _vfmt(e.get("section")), _vfmt(e.get("msg"), 300)))
            add("")
        if d["acks"]:
            add("### ack 行（%d 条）" % len(d["acks"]))
            add("")
            add("| seq | cmd | ok | name |")
            add("| ---: | --- | --- | --- |")
            for a in d["acks"]:
                add("| %s | %s | %s | %s |" % (_vfmt(a.get("seq")), _vfmt(a.get("cmd")), _vfmt(a.get("ok")), _vfmt(a.get("name"))))
            add("")
        if d["parse_errors"] or d["schema_errors"]:
            add("### 解析/schema 问题（对拍时 unresolved）")
            add("")
            for pe in d["parse_errors"]:
                add("- line %s：%s %s" % (pe.get("line"), _vfmt(pe.get("error")), _vfmt(pe.get("raw"), 160)))
            for se in d["schema_errors"]:
                add("- line %s：未知 schema %s (kind=%s)" % (se.get("line"), _vfmt(se.get("schema")), _vfmt(se.get("kind"))))
            add("")
        un = [(cp["name"], u) for cp in d["checkpoints"] for u in cp["unavailable"]]
        if un:
            add("### 探针声明 unavailable 的字段（对拍时 unresolved）")
            add("")
            for nm, u in un:
                add("- `%s` · `%s`" % (nm, u))
            add("")
    return "\n".join(L) + "\n"


# ------------------------------------------------------------------ CLI
def build_arg_parser():
    ap = argparse.ArgumentParser(description="wf-runtime-trace/1 状态与 watch 时序对拍（diff JSON + Markdown）；selftest 纯 Python")
    sub = ap.add_subparsers(dest="cmd", required=True)
    ps = sub.add_parser("summarize", help="摘要一份 run/trace")
    ps.add_argument("trace", help="run 目录或 runtime_trace.jsonl")
    ps.add_argument("--json", metavar="OUT", help="同时把机器摘要写到 OUT")
    ps.add_argument("--md", metavar="OUT", help="可选：把人类摘要另存 OUT")
    pc = sub.add_parser("compare", help="oracle run vs replica run")
    pc.add_argument("oracle", help="oracle run 目录（含 runtime_trace.jsonl）")
    pc.add_argument("replica", help="replica run 目录（含 runtime_trace.jsonl）")
    pc.add_argument("--out", required=True, metavar="diff.md", help="Markdown 报告输出路径")
    pc.add_argument("--json", required=True, metavar="diff.json", help="机器可读对拍结果输出路径")
    pc.add_argument("--spec", default=None, help="容差/忽略/别名 JSON（可选）")
    pc.add_argument("--fail-on-diff", action="store_true", help="verdict 非 EQUAL 时退出 1（默认生成报告即 0）")
    pc.add_argument("--ignore-domain-state", action="store_true",
                    help="显式把 domain_state_*.jsonl 排除出 counts/verdict（报告仍列证据）；默认严格纳入，单侧证据不得 EQUAL")
    pst = sub.add_parser("state", help="单侧领域状态摘要/报告（domain_state_*.jsonl；不做跨端对比，固定 verdict=SINGLE_SIDED_EVIDENCE）")
    pst.add_argument("run", help="run 目录（含 domain_state_*.jsonl）或单个 domain_state_*.jsonl 文件")
    pst.add_argument("--out", metavar="state.md", help="Markdown 单侧报告输出路径")
    pst.add_argument("--json", metavar="state.json", help="JSON 单侧报告输出路径")
    pst.add_argument("--domain", action="append", default=None, help="只看某域（可重复），如 account / collection / social / shop / mainmenu")
    pst.add_argument("--side", choices=("replica", "oracle"), default=None, help="覆盖端别标注（默认取 run_meta.json 或探针 meta.side）")
    sub.add_parser("selftest", help="纯 Python 合成自测（不跑游戏）")
    return ap


def main(argv=None):
    ap = build_arg_parser()
    args = ap.parse_args(argv)
    try:
        if args.cmd == "selftest":
            return selftest()
        if args.cmd == "summarize":
            s = summarize_run(args.trace)
            txt = format_summary(s)
            if args.json:
                write_json(args.json, s)
            if args.md:
                write_text(args.md, txt + "\n")
            print(txt)
            return 0
        if args.cmd == "compare":
            spec = load_spec_file(args.spec) if args.spec else load_spec()
            res = compare_runs(args.oracle, args.replica, spec, include_domain_state=not getattr(args, "ignore_domain_state", False))
            md = render_markdown(res)
            write_text(args.out, md)
            write_json(args.json, res)
            c = res["counts"]
            print("[wf_runtime_diff] verdict=%s equal=%d diff=%d missing_oracle=%d missing_replica=%d unresolved=%d ignored=%d" % (
                res["verdict"], c["equal"], c["diff"], c["missing_oracle"], c["missing_replica"], c["unresolved"], c["ignored"]))
            ds = res.get("domain_state") or {}
            if ds.get("present"):
                for ss in ds.get("single_sided") or []:
                    print("  [domain_state] 单侧证据（%s） / %s：域 %s 只有 %s 端有 evidence" % (
                        ss["label"], ss["missing_verdict"], ss["domain"], ss["present_side"]))
                print("  [domain_state] status=%s included_in_verdict=%s domains=%s" % (
                    ds.get("status"), ds.get("included_in_verdict"), ",".join(sorted(ds.get("domains", {}).keys()))))
            print("  md=%s js=%s" % (os.path.abspath(args.out), os.path.abspath(args.json)))
            if args.fail_on_diff and res["verdict"] != "EQUAL":
                return 1
            return 0
        if args.cmd == "state":
            rep = build_state_report(args.run, domains=args.domain, expected_side=args.side)
            md = render_state_report(rep)
            if args.out:
                write_text(args.out, md)
            if args.json:
                write_json(args.json, rep)
            sys.stdout.write(md)
            if args.out or args.json:
                print("  md=%s js=%s" % (os.path.abspath(args.out) if args.out else "-", os.path.abspath(args.json) if args.json else "-"))
            return 0
        return 2
    except DiffError as e:
        print("[wf_runtime_diff] 输入/规格错误: %s" % e, file=sys.stderr)
        return 2
    except AssertionError:
        raise
    except Exception as e:
        print("[wf_runtime_diff] 失败: %s: %s" % (type(e).__name__, e), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
