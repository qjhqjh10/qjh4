#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""check_l2_fullok.py — atom_l2_batch / Player L2 结果严格核验器（会话517 · V-VERIFY · M5-05）。

背景：atomkit.atom_l2_batch 的 `verdict=PASS` 只判「rc、RESULT 行是否出现、manifest 的 expect_result/expect_counters」，
      不读 prepOk/afterPlayOk/expiryOk/fullOk，也不看 NOT_HIT。s516 首轮 18 景 verdict 全 PASS，其中 4 景 fullOk=False。
      本工具只读 summary.json（与可选 manifest / 日志原件），按「新口径」重新判定，绝不调用也不相信 `verdict`。

严格口径（新 L2 协议，`wf-l2-fullok/1`）：
    某景 PASS ⇔ rc==0 且未超时无错误
              且 RESULT 行出现且 result 可解析
              且 prepOk is True 且 afterPlayOk is True 且 expiryOk is True 且 fullOk is True（原生布尔，不接受 "True CAST" 之类脏串）
              且 fullOk == (prepOk && afterPlayOk && expiryOk)
              且 NOT_HIT 计数字段存在且为 0（notHit=0 / notHitKeys=[] / NOT_HIT=0）
              且 summary.json 的 result 字段类型/值与 RESULT 原文一致（防止下游读 summary 被脏串骗）
    整批 PASS ⇔ 每景 PASS 且 ran==planned（planned=manifest 数据行数；ran=真正启动并拿到 rc/超时的景数）且景名集合与 manifest 一致
    rc 异常、缺字段、只出现 RESULT、超时、解析缺陷 —— 一律不叫 PASS。

RESULT 行（新夹具必须输出，全部在 `_RESULT ` 之后、`countersBefore` 之前）：
    prepOk=True|False  afterPlayOk=True|False  expiryOk=True|False  notHit=0  fullOk=True|False
    · 布尔只写 Python 风格 True/False；最后一个布尔字段必须是 fullOk，后面不要跟裸词（s516 GOF53/SOR61 写成了 `fullOk=True CAST …`，
      atom_l2_batch 的 kv 解析把它读成字符串 'True CAST'）。
    · 没有到期分支的非限时卡：expiryOk 仍必须显式输出（无到期/缺席项失败时为 True，并在 limitation 写明「无到期分支」）；
      不吃「不适用」假值、不冒充已验到期。

用法：
    python -I -X utf8 tools/check_l2_fullok.py --summary <summary.json> [--summary <summary2.json> ...] [--json]
    python -I -X utf8 tools/check_l2_fullok.py --summary a/summary.json --summary b/summary.json --merge --verify-logs --json
    --manifest PATH   覆盖（默认取 summary.meta.manifest；文件不存在时 planned 回退为场景数并标注 planned_source=scenarios）
    --merge           多个 summary 时按「后出现的覆盖先出现的同 fixture」给出最终逐景覆盖表（仅报告；退出码仍要求每批全 PASS）
    --verify-logs     校 log_md5/log_bytes 并核对日志里的 `<prefix>_RESULT ` 原文与 summary.result_raw 逐字一致（只读）
    --json            输出机器可读 JSON（stdout 只有 JSON）
    --no-color        纯文本（默认即无 ANSI 颜色）
退出码：0 = 所有批都整批 PASS；1 = 至少一项不满足；2 = 用法/IO/解析致命错误。
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import sys
from datetime import datetime, timezone

SCHEMA = "wf-l2-fullok/1"
REQUIRED_BOOLS = ("prepOk", "afterPlayOk", "expiryOk", "fullOk")
BOOL_PATTERN = {
    name: re.compile(r"(?:^|[\s;])" + re.escape(name) + r"=(True|False)(?=[\s;]|$)")
    for name in REQUIRED_BOOLS
}
ANY_TOKEN_PATTERN = {
    name: re.compile(r"(?:^|[\s;])" + re.escape(name) + r"=([^\s;]+)")
    for name in REQUIRED_BOOLS
}
FALSE_CHECK_RE = re.compile(r"(?:^|[\s;])([A-Za-z_][A-Za-z0-9_]*Ok)=False(?=[\s;]|$)")
TRUE_CHECK_RE = re.compile(r"(?:^|[\s;])([A-Za-z_][A-Za-z0-9_]*)=True(?=[\s;]|$)")


class FatalError(Exception):
    pass


def _utc_now() -> str:
    return datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def _load_json(path: str) -> dict:
    try:
        with open(path, "r", encoding="utf-8") as f:
            return json.load(f)
    except OSError as e:
        raise FatalError("读不到 summary：%s（%s）" % (path, e))
    except ValueError as e:
        raise FatalError("summary 不是合法 JSON：%s（%s）" % (path, e))


def _read_manifest_names(path: str):
    """读 atom_l2_batch manifest TSV（首行表头含 name）。返回 (names, error)。"""
    try:
        with open(path, "r", encoding="utf-8-sig", newline="") as f:
            lines = f.read().splitlines()
    except OSError as e:
        return None, "读不到 manifest：%s（%s）" % (path, e)
    rows = [ln for ln in lines if ln.strip() and not ln.lstrip().startswith("#")]
    if not rows:
        return None, "manifest 为空：%s" % path
    header = rows[0].split("\t")
    header = [h.strip() for h in header]
    if "name" not in header:
        return None, "manifest 表头没有 name 列：%s" % path
    ni = header.index("name")
    names = []
    for ln in rows[1:]:
        cells = ln.split("\t")
        if ni >= len(cells):
            return None, "manifest 行列数不足：%r" % ln[:80]
        nm = cells[ni].strip()
        if nm:
            names.append(nm)
    return names, None


def parse_raw_bools(raw: str) -> dict:
    """从 RESULT 原文严格解析 4 个布尔。返回 {name: {'state': 'ok'|'missing'|'bad', 'value': bool|None, 'token': str|None}}。"""
    out = {}
    for name in REQUIRED_BOOLS:
        m = BOOL_PATTERN[name].search(raw or "")
        if m:
            out[name] = {"state": "ok", "value": m.group(1) == "True", "token": m.group(1)}
            continue
        any_tok = ANY_TOKEN_PATTERN[name].search(raw or "")
        if any_tok:
            out[name] = {"state": "bad", "value": None, "token": any_tok.group(1)}
        else:
            out[name] = {"state": "missing", "value": None, "token": None}
    return out


def parse_not_hit(raw: str, result: dict, scenario: dict) -> dict:
    """NOT_HIT 口径：new 协议要求机器可读的 notHit=0（或 notHitKeys=[] / NOT_HIT[]）。
    返回 {'state': 'zero'|'nonzero'|'missing'|'bad', 'raw': str, 'value': ...}。"""
    raw = raw or ""
    # 1) 原文形态：notHit=0 / notHit=1 / notHitKeys=[] / notHitKeys=[a,b] / NOT_HIT=0 / NOT_HIT[a=1] / NOT_HIT[]
    m = re.search(r"(?:^|[\s;])(notHit|not_hit|NOT_HIT|notHitCount)=(True|False|[^\s;\]]+)", raw)
    if m:
        key, tok = m.group(1), m.group(2)
        if tok in ("True", "False"):
            return {"state": "bad", "raw": m.group(0).strip(), "value": tok}
        if re.fullmatch(r"-?\d+", tok):
            v = int(tok)
            return {"state": "zero" if v == 0 else "nonzero", "raw": m.group(0).strip(), "value": v, "key": key}
        return {"state": "bad", "raw": m.group(0).strip(), "value": tok}
    m = re.search(r"(?:^|[\s;])(notHitKeys|NOT_HIT|not_hit)\[([^\]]*)\]", raw)
    if m:
        inner = m.group(2).strip()
        if inner == "":
            return {"state": "zero", "raw": m.group(0).strip(), "value": []}
        # 允许显式空列表写法 notHitKeys=[]（上面 key= 分支会捕获为 token []）
        return {"state": "nonzero", "raw": m.group(0).strip(), "value": [x for x in re.split(r"[,;\s]+", inner) if x]}
    m = re.search(r"(?:^|[\s;])(notHitKeys|NOT_HIT|not_hit)=\[([^\]]*)\]", raw)
    if m:
        inner = m.group(2).strip()
        items = [x for x in re.split(r"[,;\s]+", inner) if x]
        return {"state": "zero" if not items else "nonzero", "raw": m.group(0).strip(), "value": items}
    # 2) summary 解析面兜底（原文没写时才看；新协议仍要求原文有，故记为 summary_only）
    for src_name, src in (("result", result if isinstance(result, dict) else {}), ("scenario", scenario if isinstance(scenario, dict) else {})):
        for key in ("notHit", "not_hit", "NOT_HIT", "notHitCount", "notHitKeys", "not_hit_keys"):
            if key in src and src[key] is not None:
                v = src[key]
                if isinstance(v, bool):
                    return {"state": "bad", "raw": "%s.%s=%r" % (src_name, key, v), "value": v}
                if isinstance(v, (int, float)):
                    return {"state": "summary_only_zero" if int(v) == 0 else "nonzero", "raw": "%s.%s=%r" % (src_name, key, v), "value": v}
                if isinstance(v, (list, dict)):
                    return {"state": "summary_only_zero" if len(v) == 0 else "nonzero", "raw": "%s.%s=%r" % (src_name, key, v), "value": v}
                if isinstance(v, str):
                    t = v.strip()
                    if t in ("", "[]", "0"):
                        return {"state": "summary_only_zero", "raw": "%s.%s=%r" % (src_name, key, v), "value": v}
                    if re.fullmatch(r"-?\d+", t):
                        return {"state": "summary_only_zero" if int(t) == 0 else "nonzero", "raw": "%s.%s=%r" % (src_name, key, v), "value": v}
                    return {"state": "nonzero", "raw": "%s.%s=%r" % (src_name, key, v), "value": v}
    return {"state": "missing", "raw": "", "value": None}


def evaluate_scenario(s: dict) -> dict:
    """对单个场景记录做严格判定。永不读 verdict 作为通过依据。"""
    name = s.get("name") or s.get("prefix") or "?"
    reasons = []
    notes = []

    mode = s.get("mode")
    rc = s.get("rc")
    timed_out = bool(s.get("timed_out"))
    err = s.get("error")
    if timed_out:
        reasons.append("TIMEOUT")
    if mode != "run":
        reasons.append("MODE_NOT_RUN(%s)" % mode)
    if not (isinstance(rc, int) and not isinstance(rc, bool)):
        reasons.append("RC_NOT_INT(%r)" % (rc,))
    elif rc != 0:
        reasons.append("RC_NONZERO(%d)" % rc)
    if err:
        reasons.append("ERROR(%s)" % str(err)[:80])

    raw = s.get("result_raw")
    parsed = s.get("result") if isinstance(s.get("result"), dict) else None
    status = s.get("status")
    if not s.get("result_seen"):
        reasons.append("NO_RESULT_SEEN")
    if status != "RESULT":
        reasons.append("STATUS_NOT_RESULT(%s)" % status)
    if not raw and parsed is None:
        reasons.append("NO_RESULT_PAYLOAD")
    if raw is None and parsed is not None:
        notes.append("result_raw absent; evaluated from parsed result dict only")
        raw_eval = ""
    else:
        raw_eval = raw if isinstance(raw, str) else ""

    raw_bools = parse_raw_bools(raw_eval) if raw_eval else None
    values = {}
    if raw_bools is not None:
        for nm in REQUIRED_BOOLS:
            ent = raw_bools[nm]
            if ent["state"] == "ok":
                values[nm] = ent["value"]
            elif ent["state"] == "missing":
                reasons.append("MISSING:%s" % nm)
            else:
                reasons.append("BAD_BOOL_TOKEN:%s=%s" % (nm, ent["token"]))
        # summary.json 解析面类型/值交叉核对（防 'True CAST' 这类脏串流入下游）
        for nm in REQUIRED_BOOLS:
            if parsed is None:
                continue
            if nm not in parsed:
                reasons.append("SUMMARY_PARSED_MISSING:%s" % nm)
                continue
            pv = parsed.get(nm)
            rv = raw_bools[nm]["value"] if raw_bools[nm]["state"] == "ok" else None
            if not isinstance(pv, bool):
                reasons.append("SUMMARY_PARSED_TYPE_DEFECT:%s=%r" % (nm, pv))
            elif raw_bools[nm]["state"] == "ok" and pv != rv:
                reasons.append("SUMMARY_PARSED_VALUE_MISMATCH:%s parsed=%r raw=%r" % (nm, pv, rv))
    else:
        # 没有原文：只信 parsed 的原生布尔
        if parsed is None:
            reasons.append("NO_RESULT_PAYLOAD")
        else:
            for nm in REQUIRED_BOOLS:
                if nm not in parsed:
                    reasons.append("MISSING:%s" % nm)
                elif not isinstance(parsed.get(nm), bool):
                    reasons.append("BAD_TYPE:%s=%r" % (nm, parsed.get(nm)))
                else:
                    values[nm] = parsed.get(nm)

    # 四个门控布尔必须都为 True（False 本身即红因；不能只靠自洽式）
    for nm in REQUIRED_BOOLS:
        if values.get(nm) is False:
            reasons.append("%s_FALSE" % nm)

    # 逻辑自洽
    if all(k in values for k in ("prepOk", "afterPlayOk", "expiryOk", "fullOk")):
        conj = values["prepOk"] and values["afterPlayOk"] and values["expiryOk"]
        if values["fullOk"] != conj:
            reasons.append("INCONSISTENT_FULLOK(fullOk=%s but prepOk&&afterPlayOk&&expiryOk=%s)" % (values["fullOk"], conj))

    nh = parse_not_hit(raw_eval, parsed or {}, s)
    if nh["state"] == "missing":
        reasons.append("MISSING:notHit")
    elif nh["state"] == "summary_only_zero":
        reasons.append("NOTHIT_SUMMARY_ONLY(原文无 notHit=0)")
    elif nh["state"] in ("nonzero", "bad"):
        reasons.append("NOT_HIT_NONZERO(%s)" % nh["raw"] or nh["state"])

    # 诊断：原文或 parsed 里值为 False 的期望项（只作红时定位）
    false_checks = []
    if raw_eval:
        false_checks = sorted(set(FALSE_CHECK_RE.findall(raw_eval)) - set(REQUIRED_BOOLS))
    elif isinstance(parsed, dict):
        false_checks = sorted(k for k, v in parsed.items() if k.endswith("Ok") and k not in REQUIRED_BOOLS and v is False)

    summary_verdict = s.get("verdict")
    strict_pass = len(reasons) == 0
    raw_fullok = None
    if raw_bools is not None and raw_bools["fullOk"]["state"] == "ok":
        raw_fullok = raw_bools["fullOk"]["value"]
    elif isinstance(parsed, dict) and "fullOk" in parsed:
        raw_fullok = parsed.get("fullOk") if isinstance(parsed.get("fullOk"), bool) else "BAD_TYPE:%r" % (parsed.get("fullOk"),)

    return {
        "name": name,
        "fixture": s.get("fixture"),
        "rc": rc,
        "timed_out": timed_out,
        "error": err,
        "mode": mode,
        "result_seen": bool(s.get("result_seen")),
        "status": status,
        "elapsed_s": s.get("elapsed_s"),
        "summary_verdict": summary_verdict,
        "summary_parsed": {k: parsed.get(k, "<absent>") if parsed is not None else "<no-result-dict>" for k in REQUIRED_BOOLS},
        "raw_bools": raw_bools,
        "values": values,
        "raw_fullOk": raw_fullok,
        "not_hit": nh,
        "false_checks": false_checks,
        "reasons": reasons,
        "strict_verdict": "PASS" if strict_pass else "FAIL",
        "verdict_masked": (summary_verdict == "PASS" and not strict_pass),
        "notes": notes,
    }


def verify_log(s: dict, row: dict) -> dict:
    """可选：校 log 原件 md5/size 与 RESULT 原文。只读。"""
    out = {"checked": False, "md5_ok": None, "size_ok": None, "result_line_ok": None, "problems": []}
    path = s.get("log")
    if not path or not os.path.isfile(path):
        out["problems"].append("log missing: %s" % path)
        return out
    out["checked"] = True
    h = hashlib.md5()
    size = 0
    try:
        with open(path, "rb") as f:
            head = b""
            prefix = (s.get("prefix") or s.get("fixture") or "").encode("utf-8")
            needle = prefix + b"_RESULT "
            tail = b""
            found = None
            while True:
                chunk = f.read(1 << 20)
                if not chunk:
                    break
                size += len(chunk)
                h.update(chunk)
                buf = tail + chunk
                if needle and needle in buf.replace(b"\r\n", b"\n"):
                    # 找到后读完整行（可能跨块）：把 buf 中从 needle 起到下一个换行
                    idx = buf.replace(b"\r\n", b"\n").find(needle)
                    norm = buf.replace(b"\r\n", b"\n")
                    rest = norm[idx:]
                    nl = rest.find(b"\n")
                    while nl < 0:
                        more = f.read(1 << 20)
                        if not more:
                            break
                        size += len(more)
                        h.update(more)
                        norm = (norm + more).replace(b"\r\n", b"\n")
                        rest = norm[idx:]
                        nl = rest.find(b"\n")
                    line = rest if nl < 0 else rest[:nl]
                    found = line.decode("utf-8", "replace")
                    # 继续读完以算 md5/size
                    tail = b""
                    continue
                tail = buf[-max(len(needle) + 4, 16):]
    except OSError as e:
        out["problems"].append("log read error: %s" % e)
        return out
    out["md5"] = h.hexdigest()
    out["bytes"] = size
    out["md5_ok"] = (out["md5"] == s.get("log_md5"))
    out["size_ok"] = (size == s.get("log_bytes"))
    if not out["md5_ok"]:
        out["problems"].append("log md5 %s != summary.log_md5 %s" % (out["md5"], s.get("log_md5")))
    if not out["size_ok"]:
        out["problems"].append("log size %d != summary.log_bytes %s" % (size, s.get("log_bytes")))
    raw = s.get("result_raw")
    if found is None:
        out["result_line_ok"] = False
        out["problems"].append("RESULT line not found in log")
    else:
        out["result_line_found"] = True
        ok = isinstance(raw, str) and found.strip() == raw.strip()
        out["result_line_ok"] = ok
        if not ok:
            # 日志里可能带额外前后缀：至少核对同一行含 prefix_RESULT
            out["problems"].append("log RESULT line != summary.result_raw (log len=%d raw len=%s)" % (len(found), len(raw) if isinstance(raw, str) else None))
    return out


def evaluate_batch(summary_path: str, manifest_override: str = None, do_verify_logs: bool = False) -> dict:
    d = _load_json(summary_path)
    if not isinstance(d, dict) or "scenarios" not in d or not isinstance(d.get("scenarios"), list):
        raise FatalError("summary 缺 scenarios 列表：%s" % summary_path)
    meta = d.get("meta") or {}
    scen = d["scenarios"]
    manifest_used = manifest_override or meta.get("manifest")
    planned_names = None
    manifest_note = None
    if manifest_used and os.path.isfile(manifest_used):
        planned_names, merr = _read_manifest_names(manifest_used)
        if planned_names is None:
            raise FatalError(merr)
        planned_source = "manifest"
    else:
        manifest_note = "manifest 不存在（%s）；planned 回退为 summary 场景数" % manifest_used
        planned_source = "scenarios_fallback"

    rows = [evaluate_scenario(s) for s in scen]
    if planned_names is not None:
        planned = len(planned_names)
    else:
        planned = len(scen)
    ran = sum(1 for s in scen if s.get("mode") == "run" and (isinstance(s.get("rc"), int) or s.get("timed_out")))
    names = [r["name"] for r in rows]
    batch_reasons = []
    dup = sorted({n for n in names if names.count(n) > 1})
    if dup:
        batch_reasons.append("DUPLICATE_SCENARIO_NAMES(%s)" % ",".join(dup))
    if ran != planned:
        batch_reasons.append("RAN_NE_PLANNED(ran=%d planned=%d)" % (ran, planned))
    if len(scen) != planned:
        batch_reasons.append("SCENARIO_RECORDS_NE_PLANNED(records=%d planned=%d)" % (len(scen), planned))
    if planned_names is not None:
        miss = [n for n in planned_names if n not in names]
        extra = [n for n in names if n not in planned_names]
        if miss:
            batch_reasons.append("PLANNED_NOT_RUN(%s)" % ",".join(miss))
        if extra:
            batch_reasons.append("UNPLANNED_SCENARIOS(%s)" % ",".join(extra))

    if do_verify_logs:
        for s, r in zip(scen, rows):
            vl = verify_log(s, r)
            r["log_verification"] = vl
            if vl["checked"] and vl["problems"]:
                r["reasons"].extend("LOG:" + p for p in vl["problems"])
                r["strict_verdict"] = "FAIL"
                r["verdict_masked"] = (r["summary_verdict"] == "PASS")

    n_pass = sum(1 for r in rows if r["strict_verdict"] == "PASS")
    n_fail = len(rows) - n_pass
    overall = "PASS" if (not batch_reasons and n_fail == 0 and len(rows) > 0) else "FAIL"
    return {
        "summary": os.path.abspath(summary_path),
        "schema": SCHEMA,
        "evaluated_at_utc": _utc_now(),
        "meta": {
            "tool": meta.get("tool"), "version": meta.get("version"), "mode": meta.get("mode"),
            "generated_at": meta.get("generated_at"), "manifest": manifest_used, "manifest_source": planned_source,
            "manifest_note": manifest_note, "root": meta.get("root"),
            "player_exe_md5": (meta.get("player_info") or {}).get("md5"),
            "dll_md5": ((meta.get("player_info") or {}).get("dll") or {}).get("md5"),
            "dll_bytes": ((meta.get("player_info") or {}).get("dll") or {}).get("bytes"),
            "batch_elapsed_s": meta.get("batch_elapsed_s"),
        },
        "planned": planned, "ran": ran,
        "counts": {"total": len(rows), "strict_pass": n_pass, "strict_fail": n_fail,
                   "summary_verdict_pass": sum(1 for r in rows if r["summary_verdict"] == "PASS"),
                   "verdict_masked": sum(1 for r in rows if r["verdict_masked"]),
                   "raw_fullok_true": sum(1 for r in rows if r["raw_fullOk"] is True),
                   "raw_fullok_false": sum(1 for r in rows if r["raw_fullOk"] is False),
                   "rc_nonzero_or_missing": sum(1 for r in rows if not (isinstance(r["rc"], int) and r["rc"] == 0))},
        "batch_reasons": batch_reasons,
        "overall": overall,
        "scenarios": rows,
    }


def merge_batches(batches: list) -> dict:
    """按 fixture 名去重：后出现的批覆盖先出现的同 fixture（只作最终覆盖视图）。"""
    latest = {}
    order = []
    for bi, b in enumerate(batches):
        for r in b["scenarios"]:
            key = r["fixture"] or r["name"]
            if key not in latest:
                order.append(key)
            latest[key] = {"fixture": key, "name": r["name"], "batch_index": bi, "batch_summary": b["summary"],
                           "dll_md5": b["meta"]["dll_md5"], "strict_verdict": r["strict_verdict"],
                           "raw_fullOk": r["raw_fullOk"], "reasons": r["reasons"], "rc": r["rc"]}
    rows = [latest[k] for k in sorted(order)]
    raw_ok = sorted(r["fixture"] for r in rows if r["raw_fullOk"] is True)
    strict_ok = sorted(r["fixture"] for r in rows if r["strict_verdict"] == "PASS")
    distinct_dlls = sorted({r["dll_md5"] for r in rows if r["dll_md5"]})
    return {
        "fixtures_distinct": len(rows),
        "strict_pass": len(strict_ok), "strict_pass_fixtures": strict_ok,
        "raw_fullok_true": len(raw_ok), "raw_fullok_true_fixtures": raw_ok,
        "raw_fullok_not_true": sorted(r["fixture"] for r in rows if r["raw_fullOk"] is not True),
        "dll_md5_distinct_in_final_view": distinct_dlls,
        "rows": rows,
    }


def reason_histogram(batches: list) -> dict:
    hist = {}
    for b in batches:
        for r in b["scenarios"]:
            for rs in r["reasons"]:
                key = rs.split("(")[0].split(":")[0]
                hist[key] = hist.get(key, 0) + 1
    return dict(sorted(hist.items()))


def print_human(batches: list, merged: dict = None, show_merge: bool = False):
    for b in batches:
        m = b["meta"]
        print("=" * 132)
        print("L2 FULLOK STRICT AUDIT · %s" % b["summary"])
        print("  tool=%s v%s mode=%s generated_at=%s batch_elapsed=%ss" % (m["tool"], m["version"], m["mode"], m["generated_at"], m["batch_elapsed_s"]))
        print("  manifest=%s [%s]" % (m["manifest"], m["manifest_source"]))
        print("  dll_md5=%s (%s B) · planned=%d ran=%d records=%d" % (m["dll_md5"], m["dll_bytes"], b["planned"], b["ran"], len(b["scenarios"])))
        if m.get("manifest_note"):
            print("  NOTE: " + m["manifest_note"])
        print("-" * 132)
        hdr = "%-30s %4s %-5s %-6s %-6s %-11s %-8s %-9s %-7s %-11s %s" % (
            "fixture", "rc", "prep", "after", "expiry", "NOT_HIT", "fullOk", "raw_fullOk", "verdict", "STRICT", "reasons / False-valued *Ok diagnostics")
        print(hdr)
        for r in b["scenarios"]:
            v = r["values"]
            def f(nm):
                return "True" if v.get(nm) is True else ("False" if v.get(nm) is False else "-")
            nh = r["not_hit"]
            nhtxt = {"zero": "0", "summary_only_zero": "0(sum)", "nonzero": "NONZERO", "bad": "BAD"}.get(nh["state"], "-")
            rawtxt = r["raw_fullOk"]
            if isinstance(rawtxt, bool):
                rawtxt = "True" if rawtxt else "False"
            elif rawtxt is None:
                rawtxt = "-"
            reasons = "; ".join(r["reasons"])
            if r["false_checks"]:
                reasons += " | FalseOk=" + ",".join(r["false_checks"])
            print("%-30s %4s %-5s %-6s %-6s %-11s %-8s %-9s %-7s %-11s %s" % (
                r["name"][-30:], str(r["rc"]), f("prepOk"), f("afterPlayOk"), f("expiryOk"), nhtxt,
                ("True" if v.get("fullOk") is True else ("False" if v.get("fullOk") is False else "-")),
                rawtxt, str(r["summary_verdict"]), r["strict_verdict"], reasons[:150]))
        print("-" * 132)
        c = b["counts"]
        print("  BATCH COUNTS: total=%d strict_PASS=%d strict_FAIL=%d | tool verdict PASS=%d (masked non-PASS=%d) | raw fullOk=True %d, False %d | rc nonzero/missing=%d" % (
            c["total"], c["strict_pass"], c["strict_fail"], c["summary_verdict_pass"], c["verdict_masked"], c["raw_fullok_true"], c["raw_fullok_false"], c["rc_nonzero_or_missing"]))
        if b["batch_reasons"]:
            print("  BATCH REASONS: " + "; ".join(b["batch_reasons"]))
        print("  BATCH STRICT VERDICT: %s" % b["overall"])
    print("=" * 132)
    hist = reason_histogram(batches)
    print("REASON HISTOGRAM (all batches): " + ", ".join("%s=%d" % kv for kv in hist.items()))
    if show_merge and merged is not None:
        print("-" * 132)
        print("MERGED COVERAGE (latest batch per fixture; informational): distinct_fixtures=%d strict_PASS=%d raw_fullOk=True=%d dll_md5_in_final_view=%s" % (
            merged["fixtures_distinct"], merged["strict_pass"], merged["raw_fullok_true"], ",".join(merged["dll_md5_distinct_in_final_view"])))
        if merged["raw_fullok_not_true"]:
            print("  raw fullOk not True: " + ", ".join(merged["raw_fullok_not_true"]))
    all_pass = all(b["overall"] == "PASS" for b in batches)
    print("OVERALL STRICT VERDICT: %s" % ("PASS" if all_pass else "FAIL"))
    return all_pass


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description="atom_l2_batch / Player L2 fullOk 严格核验器（wf-l2-fullok/1）")
    ap.add_argument("--summary", action="append", default=[], help="atom_l2_batch summary.json（可多次；顺序即合入优先级）")
    ap.add_argument("--manifest", default=None, help="覆盖 manifest 路径（仅单批有效；多批请各自用 meta.manifest）")
    ap.add_argument("--merge", action="store_true", help="输出跨批按 fixture 去重的最终覆盖视图（后者覆盖前者）")
    ap.add_argument("--verify-logs", action="store_true", help="只读校验日志 md5/字节数与 RESULT 原文一致性")
    ap.add_argument("--json", action="store_true", help="输出 JSON")
    ap.add_argument("--out", default=None, help="把 JSON 报告另存到文件（可与 --json 同用）")
    ns = ap.parse_args(argv)
    if not ns.summary:
        ap.print_help(sys.stderr)
        return 2
    if ns.manifest and len(ns.summary) > 1:
        print("--manifest 只能搭配单个 --summary", file=sys.stderr)
        return 2
    try:
        batches = [evaluate_batch(p, ns.manifest, ns.verify_logs) for p in ns.summary]
    except FatalError as e:
        print("FATAL: %s" % e, file=sys.stderr)
        return 2
    merged = merge_batches(batches) if len(batches) > 1 else None
    report = {"schema": SCHEMA, "tool": "check_l2_fullok.py", "evaluated_at_utc": _utc_now(),
              "rule": "PASS <=> rc==0 AND ran==planned AND prepOk AND afterPlayOk AND expiryOk AND fullOk (native bool, consistent) AND notHit==0 AND summary parsed fields consistent",
              "overall": "PASS" if all(b["overall"] == "PASS" for b in batches) else "FAIL",
              "batches": batches, "reason_histogram": reason_histogram(batches)}
    if merged is not None:
        report["merged"] = merged
    if ns.json:
        txt = json.dumps(report, ensure_ascii=False, indent=1)
        print(txt)
    else:
        print_human(batches, merged, ns.merge or len(batches) > 1)
    if ns.out:
        with open(ns.out, "w", encoding="utf-8", newline="\n") as f:
            json.dump(report, f, ensure_ascii=False, indent=1)
            f.write("\n")
    return 0 if report["overall"] == "PASS" else 1


if __name__ == "__main__":
    sys.exit(main())
