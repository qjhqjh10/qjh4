# -*- coding: utf-8 -*-
"""atomkit · landing/wave_landing.py — 参数化波次落账引擎（原子引擎 Editor L1 落账的通用版）。

背景：会话495 的 update_ledger_s495{,_v5,_v6,_v7}.py 每波复制 ~110 行，只有 CARDS/COMMON/证据条目/日期不同，
且「先写 evidence 再验 rows」——rows 断言失败会留下半落账。本引擎把同一语义参数化成一份 wave 规格（JSON）：
  evidence       证据条目（路径/定位/关键读数/来源/备注；sha256/md5/size 现算；SRC 类自动给 key 追加哈希）
  evidence_refresh  对已有证据行（如 EV-484-OWNERPROBE-PROGRAM）刷新哈希+关键读数里的 md5/size+备注
                    （字段：prefix 行首id / file 被刷新文件 / tag 幂等判重标记 / note 要追加的整段原文，可含 {md5} {size}）
  rows           行落账（uid→name/batch/tag/note；owner/COMMON/evidence_ids；未开工→已实现(Editor绿)）
全部先在内存里算完并校验，再写盘（两文件都通过预检才动盘）；`--dry-run` 只预演并给出「落账后文件 md5 预测」。

产物：--spec 规格文件 / 由 make_wave_scripts.py 生成的内嵌 SPEC 独立脚本都调用本文件的 main()。
自测：selftest/test_landing.py 用会话495 v7 做字节级等价对拍（沙盒副本，不碰正本台账）。
🔶 工具（非原版）。
"""
from __future__ import annotations

import argparse
import ast
import hashlib
import json
import os
import re
import sys
import tempfile
from pathlib import Path

TOOL = "atomkit.wave_landing"
VERSION = "1.0.0"
SCHEMA = "atomkit.wave_landing.spec/1"
LEDGER_DIR_DEFAULT = "Unity/资料/完全复刻/判据/战斗引擎分批台账"
EVIDENCE_FILE = "evidence_index.tsv"
ROWS_FILE = "ability_rows_v50.tsv"
EV_COLS = 14
ROW_COLS = 23
ROW_COLS_EXPECTED = ("row_uid", "name", "batch_id", "row_status", "current_owner", "owner", "evidence_ids", "updated_at", "run_notes")


class LandingError(RuntimeError):
    """规格/台账预检失败（不写盘）。"""


def _b(s):
    return str(s).encode("utf-8")


def sha_md5_bytes(data: bytes):
    return hashlib.sha256(data).hexdigest(), hashlib.md5(data).hexdigest(), len(data)


def file_hashes(path):
    """流式 sha256/md5/size（与 legacy fm() 同口径：4 MiB 分块）。"""
    h1 = hashlib.sha256()
    h2 = hashlib.md5()
    n = 0
    with open(path, "rb") as f:
        while True:
            b = f.read(4 * 1024 * 1024)
            if not b:
                break
            h1.update(b)
            h2.update(b)
            n += len(b)
    return h1.hexdigest(), h2.hexdigest(), n


def _bad_field(s):
    return any(c in s for c in ("\t", "\n", "\r"))


# ----------------------------------------------------------------------------- 规格


def row_evidence_ids(spec):
    r = spec.get("rows") or {}
    evs = r.get("evidence_ids")
    if evs is None or evs == "auto":
        out = []
        for e in spec.get("evidence", []):
            if str(e.get("kind", "")).startswith("player"):
                continue
            if e.get("attach_to_rows") is False:
                continue
            out.append(e["id"])
        return out
    if isinstance(evs, str):
        return [x for x in evs.split(";") if x]
    return list(evs)


def validate_spec(spec):
    """结构与必填校验；失败抛 LandingError（附字段名）。"""
    if not isinstance(spec, dict):
        raise LandingError("spec 须为 JSON 对象")
    for k in ("date", "collector", "baseline_batch"):
        if not isinstance(spec.get(k), str) or not spec.get(k):
            raise LandingError("spec 缺字符串字段 %s" % k)
    if _bad_field(spec["date"]) or _bad_field(spec["collector"]) or _bad_field(spec["baseline_batch"]):
        raise LandingError("spec date/collector/baseline_batch 不得含 tab/换行")
    ev = spec.get("evidence")
    if not isinstance(ev, list):
        raise LandingError("spec.evidence 须为数组")
    ids = set()
    for i, e in enumerate(ev):
        if not isinstance(e, dict):
            raise LandingError("evidence[%d] 须为对象" % i)
        for k in ("id", "kind", "level", "path", "locator", "key_reading", "source_run", "notes"):
            if k not in e or not isinstance(e[k], str):
                raise LandingError("evidence[%d] 缺字符串字段 %s" % (i, k))
        if not e["id"] or _bad_field(e["id"]):
            raise LandingError("evidence[%d].id 非法" % i)
        if e["id"] in ids:
            raise LandingError("evidence id 重复: %s" % e["id"])
        ids.add(e["id"])
        for k in ("kind", "level", "path", "locator", "key_reading", "source_run", "notes"):
            if _bad_field(e[k]):
                raise LandingError("evidence %s.%s 含 tab/换行" % (e["id"], k))
    for i, r in enumerate(spec.get("evidence_refresh") or []):
        for k in ("prefix", "file", "tag", "note"):
            if not isinstance(r.get(k), str) or not r.get(k):
                raise LandingError("evidence_refresh[%d] 缺字符串字段 %s" % (i, k))
    rows = spec.get("rows")
    if not isinstance(rows, dict):
        raise LandingError("spec.rows 须为对象")
    for k in ("owner", "common"):
        if not isinstance(rows.get(k), str) or not rows.get(k):
            raise LandingError("spec.rows 缺字符串字段 %s" % k)
    if _bad_field(rows["common"]):
        raise LandingError("rows.common 含 tab/换行")
    cards = rows.get("cards")
    if not isinstance(cards, list) or not cards:
        raise LandingError("spec.rows.cards 须为非空数组")
    seen = set()
    for i, c in enumerate(cards):
        if not isinstance(c, dict):
            raise LandingError("rows.cards[%d] 须为对象" % i)
        for k in ("uid", "name", "batch", "tag", "note"):
            if not isinstance(c.get(k), str) or not c.get(k):
                raise LandingError("rows.cards[%d] 缺字符串字段 %s" % (i, k))
        for k in ("note",):
            if _bad_field(c[k]):
                raise LandingError("rows.cards[%d](%s).%s 含 tab/换行" % (i, c["uid"], k))
        if c["uid"] in seen:
            raise LandingError("rows.cards uid 重复: %s" % c["uid"])
        seen.add(c["uid"])
    for eid in row_evidence_ids(spec):
        if eid not in ids:
            raise LandingError("rows.evidence_ids 引用了未在 evidence 中声明的 %s" % eid)
    return True


# ----------------------------------------------------------------------------- 计算（纯内存预检）


def compute(spec, repo, dry_run=True):
    """校验并计算两个台账文件的新字节；不写盘。返回 (report, payload)。"""
    validate_spec(spec)
    repo = Path(repo)
    ledger = repo / spec.get("ledger_dir", LEDGER_DIR_DEFAULT)
    evp = ledger / EVIDENCE_FILE
    rowsp = ledger / ROWS_FILE
    if not evp.is_file():
        raise LandingError("evidence 文件不存在: %s" % evp)
    if not rowsp.is_file():
        raise LandingError("rows 文件不存在: %s" % rowsp)
    report = {"tool": TOOL, "version": VERSION, "wave": spec.get("wave", ""), "title": spec.get("title", ""),
              "repo": repo.as_posix(), "dry_run": bool(dry_run), "written": False, "warnings": []}

    # ---------------- evidence 追加
    raw = evp.read_bytes()
    if raw[:3] != b"\xef\xbb\xbf":
        raise LandingError("evidence_index.tsv 缺 UTF-8 BOM（拒绝改未知格式）")
    report["evidence_file"] = {"path": evp.as_posix(), "md5_before": hashlib.md5(raw).hexdigest(), "size_before": len(raw)}
    lines = raw.decode("utf-8-sig").split("\n")
    tr = lines[-1] == ""
    if tr:
        lines = lines[:-1]
    if len(lines[0].split("\t")) != EV_COLS:
        raise LandingError("evidence_index.tsv 表头列数 %d ≠ %d" % (len(lines[0].split("\t")), EV_COLS))
    ex = set(l.split("\t", 1)[0] for l in lines[1:])
    before_total = len(ex)
    prefixes = list(spec.get("hash_key_prefixes") or [])
    added = []
    skipped = []
    for e in spec["evidence"]:
        eid = e["id"]
        if eid in ex:
            skipped.append(eid)
            continue
        full = repo / e["path"]
        if not full.is_file():
            raise LandingError("证据文件不存在: %s（%s）" % (e["path"], eid))
        sha, md5, size = file_hashes(full)
        key = e["key_reading"]
        hash_in_key = bool(e.get("hash_in_key")) or any(eid.startswith(p) for p in prefixes)
        if hash_in_key:
            key = key + md5 + "；size " + str(size) + " B"
        fields = [eid, e.get("batch", spec["baseline_batch"]), e["kind"], e["level"], e["path"], e["locator"], key,
                  sha, md5, str(size), e["source_run"], spec["collector"], spec["date"], e["notes"]]
        if len(fields) != EV_COLS or any(_bad_field(x) for x in fields):
            raise LandingError("evidence %s 组装后有 %d 列或含非法字符" % (eid, len(fields)))
        lines.append("\t".join(fields))
        ex.add(eid)
        added.append({"id": eid, "kind": e["kind"], "level": e["level"], "path": e["path"], "sha256": sha, "md5": md5, "size": int(size), "hash_in_key": hash_in_key})
    after_total = len(ex)

    # ---------------- evidence_refresh（刷新已有行哈希/关键读数/备注）
    refreshes = []
    for r in spec.get("evidence_refresh") or []:
        full = repo / r["file"]
        if not full.is_file():
            raise LandingError("refresh 目标文件不存在: %s" % r["file"])
        sha, md5, size = file_hashes(full)
        hit = False
        for i, l in enumerate(lines):
            if not l.startswith(r["prefix"] + "\t"):
                continue
            f = l.split("\t")
            if len(f) != EV_COLS:
                raise LandingError("evidence 行 %s 列数 %d ≠ %d" % (r["prefix"], len(f), EV_COLS))
            old = {"sha256": f[7], "md5": f[8], "size": f[9], "key": f[6], "notes_len": len(f[13])}
            f[7] = sha
            f[8] = md5
            f[9] = str(size)
            f[6] = re.sub(r"md5 [0-9a-f]{32}；size \d+ B", "md5 %s；size %d B" % (md5, size), f[6])
            note_added = False
            if r["tag"] not in f[13]:
                # note = "；" 之后要追加的整段原文（含【…更新】标签）；tag 只用于幂等判重
                f[13] = f[13] + "；" + r["note"].format(md5=md5, size=size)
                note_added = True
            lines[i] = "\t".join(f)
            refreshes.append({"prefix": r["prefix"], "file": r["file"], "md5": md5, "sha256": sha, "size": int(size),
                              "old_md5": old["md5"], "old_size": old["size"], "note_added": note_added})
            hit = True
            break
        if not hit:
            report["warnings"].append("refresh 行未找到（未改）: %s" % r["prefix"])
            refreshes.append({"prefix": r["prefix"], "file": r["file"], "md5": md5, "sha256": sha, "size": int(size), "found": False})
    new_ev = b"\xef\xbb\xbf" + "\n".join(lines).encode("utf-8") + (b"\n" if tr else b"")
    report["evidence"] = {"before_total": before_total, "after_total": after_total, "appended": added, "skipped_existing": skipped,
                          "refresh": refreshes, "md5_after": hashlib.md5(new_ev).hexdigest(), "size_after": len(new_ev)}

    # ---------------- rows
    rraw = rowsp.read_bytes()
    if rraw[:3] != b"\xef\xbb\xbf":
        raise LandingError("ability_rows_v50.tsv 缺 UTF-8 BOM")
    if b"\r\n" in rraw:
        raise LandingError("ability_rows_v50.tsv 含 CRLF（期望 LF）")
    report["rows_file"] = {"path": rowsp.as_posix(), "md5_before": hashlib.md5(rraw).hexdigest(), "size_before": len(rraw)}
    rlines = rraw.decode("utf-8-sig").split("\n")
    if rlines[-1] != "":
        raise LandingError("ability_rows_v50.tsv 末尾无换行")
    hdr = rlines[0].split("\t")
    idx = {k: i for i, k in enumerate(hdr)}
    missing_cols = [k for k in ROW_COLS_EXPECTED if k not in idx]
    if missing_cols:
        raise LandingError("ability_rows_v50.tsv 表头缺列: %s" % missing_cols)
    rows_spec = spec["rows"]
    if _bad_field(rows_spec["owner"]):
        raise LandingError("rows.owner 含 tab/换行")
    evs = ";".join(row_evidence_ids(spec))
    if _bad_field(evs):
        raise LandingError("rows.evidence_ids 非法")
    want = {c["uid"]: c for c in rows_spec["cards"]}
    target_status = rows_spec.get("target_status", "已实现(Editor绿)")
    changed = []
    notes_len = {}
    for i in range(1, len(rlines) - 1):
        f = rlines[i].split("\t")
        if len(f) != ROW_COLS:
            raise LandingError("ability_rows_v50.tsv 第 %d 行有 %d 列 ≠ %d" % (i + 1, len(f), ROW_COLS))
        uid = f[0]
        if uid not in want:
            continue
        c = want[uid]
        if f[idx["name"]] != c["name"] or f[idx["batch_id"]] != c["batch"]:
            raise LandingError("行 %s 的 name/batch 不符：台账(name=%r,batch=%r) vs 规格(name=%r,batch=%r)" % (uid, f[idx["name"]], f[idx["batch_id"]], c["name"], c["batch"]))
        st = f[idx["row_status"]]
        if not st.startswith("未开工"):
            raise LandingError("行 %s 当前 row_status=%r 不是 未开工（拒绝二次落账/覆盖）" % (uid, st))
        nf = list(f)
        run_notes = rows_spec["common"] + c["name"] + "：" + c["note"]
        if _bad_field(c["tag"]) or _bad_field(target_status) or _bad_field(run_notes):
            raise LandingError("行 %s 的新字段含 tab/换行（tag/status/run_notes）" % uid)
        nf[idx["row_status"]] = target_status
        nf[idx["current_owner"]] = c["tag"]
        nf[idx["owner"]] = rows_spec["owner"]
        nf[idx["evidence_ids"]] = evs
        nf[idx["updated_at"]] = spec["date"]
        nf[idx["run_notes"]] = run_notes
        rlines[i] = "\t".join(nf)
        changed.append({"uid": uid, "name": c["name"], "batch": c["batch"], "tag": c["tag"], "run_notes_len": len(run_notes)})
        notes_len[uid] = len(run_notes)
    if len(changed) != len(want):
        missing = [u for u in want if u not in {x["uid"] for x in changed}]
        raise LandingError("rows 匹配 %d 行 ≠ 规格 %d 行；未找到/未改的 uid: %s" % (len(changed), len(want), missing))
    new_rows = b"\xef\xbb\xbf" + "\n".join(rlines).encode("utf-8")
    report["rows"] = {"count": len(changed), "target_status": target_status, "evidence_ids": [x for x in evs.split(";") if x],
                      "changed": changed, "md5_after": hashlib.md5(new_rows).hexdigest(), "size_after": len(new_rows)}
    payload = {"evidence": new_ev, "rows": new_rows, "evidence_path": evp, "rows_path": rowsp}
    return report, payload


def _atomic_write(path: Path, data: bytes):
    fd, tmp = tempfile.mkstemp(prefix=".atomkit_", suffix=".tmp", dir=str(path.parent))
    try:
        with os.fdopen(fd, "wb") as f:
            f.write(data)
        os.replace(tmp, str(path))
    finally:
        if os.path.exists(tmp):
            try:
                os.unlink(tmp)
            except OSError:
                pass


def apply(spec, repo, dry_run=False):
    """预检→（非 dry-run 时）原子写两文件。返回 report。"""
    report, payload = compute(spec, repo, dry_run)
    if not dry_run:
        _atomic_write(payload["evidence_path"], payload["evidence"])
        _atomic_write(payload["rows_path"], payload["rows"])
        report["written"] = True
    return report


# ----------------------------------------------------------------------------- dry-run 文本


def format_dry_run(report, spec):
    out = []
    out.append("[wave_landing] DRY-RUN wave=%s repo=%s" % (report.get("wave", ""), report.get("repo", "")))
    if report.get("title"):
        out.append("[wave_landing] title=%s" % report["title"])
    ev = report["evidence"]
    out.append("[evidence] appended=%d skipped_existing=%d total %d → %d ; evidence_index.tsv md5 %s → %s (predicted) size %d → %d" % (
        len(ev["appended"]), len(ev["skipped_existing"]), ev["before_total"], ev["after_total"],
        report["evidence_file"]["md5_before"], ev["md5_after"], report["evidence_file"]["size_before"], ev["size_after"]))
    for a in ev["appended"]:
        out.append("  + %s | batch=%s | %s/%s | path=%s | sha256=%s | md5=%s | size=%d%s" % (
            a["id"], spec["baseline_batch"], a["kind"], a["level"], a["path"], a["sha256"], a["md5"], a["size"],
            " | hash_in_key" if a["hash_in_key"] else ""))
    for a in ev["skipped_existing"]:
        out.append("  = %s (已存在，幂等跳过)" % a)
    refs = ev.get("refresh") or []
    if refs:
        out.append("[evidence.refresh] %d 项" % len(refs))
        for r in refs:
            if r.get("found") is False:
                out.append("  ! %s 未找到（legacy 同样静默不改，请核对 prefix）" % r["prefix"])
            else:
                out.append("  ~ %s | file=%s | md5 %s → %s | size %s → %d | key里md5/size已刷新 | note_added=%s" % (
                    r["prefix"], r["file"], r["old_md5"], r["md5"], r["old_size"], r["size"], r["note_added"]))
    rw = report["rows"]
    out.append("[rows] %d 行 → %s ; ability_rows_v50.tsv md5 %s → %s (predicted) size %d → %d" % (
        rw["count"], rw["target_status"], report["rows_file"]["md5_before"], rw["md5_after"], report["rows_file"]["size_before"], rw["size_after"]))
    out.append("  evidence_ids(%d): %s" % (len(rw["evidence_ids"]), ";".join(rw["evidence_ids"])))
    for c in rw["changed"]:
        out.append("  ~ %s | %s | %s | tag=%s | run_notes_len=%d" % (c["uid"], c["name"], c["batch"], c["tag"], c["run_notes_len"]))
    for w in report.get("warnings") or []:
        out.append("[warn] %s" % w)
    out.append("[result] dry-run: NO FILES WRITTEN. 预测 md5 与实际落账后应逐字节一致；实跑去掉 --dry-run；随后跑台账 tools/check_ledger.py 重生成 progress_summary.md 并校验。")
    return "\n".join(out)


# ----------------------------------------------------------------------------- 入口


def main(argv=None, default_spec=None):
    ap = argparse.ArgumentParser(prog="wave_landing.py", description="atomkit 参数化波次落账（证据追加/刷新 + 行状态）")
    ap.add_argument("--spec", default=None, help="wave 规格 JSON（生成脚本已内嵌 SPEC，可不给）")
    ap.add_argument("--repo", default=None, help="仓库根（默认 spec.repo 或 D:/4）")
    ap.add_argument("--dry-run", action="store_true", help="只预检+打印计划/预测 md5，不写任何文件")
    ap.add_argument("--report", default=None, help="把机器可读报告写到该 JSON（dry-run 也可）")
    ns = ap.parse_args(argv)
    try:
        if ns.spec:
            spec = json.loads(Path(ns.spec).read_text(encoding="utf-8-sig"))
        elif default_spec is not None:
            spec = default_spec
        else:
            ap.error("需要 --spec SPEC.json（或使用 make_wave_scripts.py 生成的内嵌 SPEC 脚本）")
        repo = ns.repo or spec.get("repo") or "D:/4"
        if ns.dry_run:
            report, _ = compute(spec, repo, dry_run=True)
            print(format_dry_run(report, spec))
        else:
            report = apply(spec, repo, dry_run=False)
            print("evidence appended %d total %d" % (len(report["evidence"]["appended"]), report["evidence"]["after_total"]))
            print("rows changed %d" % report["rows"]["count"])
        if ns.report:
            rp = Path(ns.report)
            rp.parent.mkdir(parents=True, exist_ok=True)
            rp.write_text(json.dumps(report, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
        return 0
    except LandingError as e:
        print("[wave_landing] ERROR: %s" % e, file=sys.stderr)
        return 2
    except (OSError, ValueError, KeyError) as e:
        print("[wave_landing] ERROR(%s): %s" % (type(e).__name__, e), file=sys.stderr)
        return 2


# <<<ENTRY>>>
if __name__ == "__main__":
    sys.exit(main())
# <<<END ENTRY>>>
