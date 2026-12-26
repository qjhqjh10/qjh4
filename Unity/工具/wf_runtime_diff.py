#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""wf_runtime_diff.py - wf-runtime-trace/1 动态运行数据对拍器（状态 + watch 时序）。

用法：
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py summarize <run_dir|runtime_trace.jsonl> [--json out.json]
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py compare <oracle_run_dir> <replica_run_dir> \
      --out diff.md --json diff.json [--spec tolerances.json] [--fail-on-diff]
  python -I -X utf8 D:/4/Unity/工具/wf_runtime_diff.py selftest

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
import copy
import datetime as _dt
import fnmatch
import hashlib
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
        for n in nodes.values():
            n["_wf_rich"] = True
            n["_wf_screen_h"] = screen_h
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
    flat_o = flatten_node({k: v for k, v in node_o.items() if k != "key"})
    flat_r = flatten_node({k: v for k, v in node_r.items() if k != "key"})
    paths = list(dict.fromkeys(list(flat_o.keys()) + list(flat_r.keys())))
    entries = []
    for path in paths:
        full = "%s.%s" % (key, path)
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


def compare_runs(oracle_arg, replica_arg, spec=None):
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
    entries = state["entries"] + watch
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
                 "allow_material_alias": spec["allow_material_alias"], "raw": spec.get("raw")},
        "snapshots": state["snapshots"], "nodes": state["nodes"],
        "watch": {"oracle_groups": watch_o["groups"], "replica_groups": watch_r["groups"],
                  "oracle_group_done": watch_o["group_done"], "replica_group_done": watch_r["group_done"]},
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

    print("wf_runtime_diff selftest: ALL PASS")
    return 0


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
            res = compare_runs(args.oracle, args.replica, spec)
            md = render_markdown(res)
            write_text(args.out, md)
            write_json(args.json, res)
            c = res["counts"]
            print("[wf_runtime_diff] verdict=%s equal=%d diff=%d missing_oracle=%d missing_replica=%d unresolved=%d ignored=%d" % (
                res["verdict"], c["equal"], c["diff"], c["missing_oracle"], c["missing_replica"], c["unresolved"], c["ignored"]))
            print("  md=%s js=%s" % (os.path.abspath(args.out), os.path.abspath(args.json)))
            if args.fail_on_diff and res["verdict"] != "EQUAL":
                return 1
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
