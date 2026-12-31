# -*- coding: utf-8 -*-
"""atomkit 自测 · landing（wave_landing.py / make_wave_scripts.py / legacy_to_spec.py）。

核心对拍：以会话495 v7 落账为规格来源，在**沙盒副本**里分别跑
  A = 旧脚本 update_ledger_s495_v7.py（仅把 REPO 常量改成沙盒 A；不碰正本）
  B = legacy_to_spec 抽规格 → make_wave_scripts 生成草稿 → --dry-run → 实跑（沙盒 B）
比对：B 落账后 evidence_index.tsv / ability_rows_v50.tsv 与 A **逐字节相同**；stdout 相同；
      dry-run 预测的落账后 md5 == 实际；沙盒新增 7 条证据行与 12 条行落账与真实正本对应行逐字节相同；
      预检失败路径不写盘（原子性）。
基线台账 = git 只读 `git show 3dc5b843^:<台账文件>`（会话494 末 444 态，v7 的 12 行皆 未开工(待批)）。
用法: python -I -X utf8 d:/4/Unity/工具/atomkit/selftest/test_landing.py [--out DIR]
不运行 Unity/Player；除沙盒目录外不写任何文件（结束时校验正本 md5 未变）。
"""
from __future__ import annotations

import argparse
import hashlib
import importlib.util
import json
import os
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
KIT = HERE.parent
LAND = KIT / "landing"
REPO = HERE.parents[3]
LEDGER_REL = "Unity/资料/完全复刻/判据/战斗引擎分批台账"
LEGACY_V7 = REPO / "_tmp_view/s495_atoms/update_ledger_s495_v7.py"
DEFAULT_OUT = REPO / "_tmp_view/s496_agents/method/selftest_landing"
BASE_REV = "3dc5b843^"

STATE = {"pass": 0, "fail": 0}
FAILS = []


def _load_wl():
    sp = importlib.util.spec_from_file_location("atomkit_wave_landing", str(LAND / "wave_landing.py"))
    m = importlib.util.module_from_spec(sp)
    sp.loader.exec_module(m)
    return m


WL = _load_wl()


def check(name, cond, detail=""):
    if cond:
        STATE["pass"] += 1
        print("PASS  %s" % name)
    else:
        STATE["fail"] += 1
        FAILS.append(name)
        print("FAIL  %s  %s" % (name, detail))


def eq(name, actual, expected):
    check(name, actual == expected, "expected=%r actual=%r" % (expected, actual))


def md5b(b):
    return hashlib.md5(b).hexdigest()


def md5f(p):
    return md5b(Path(p).read_bytes())


def run(args, timeout=180):
    env = os.environ.copy()
    env["PYTHONIOENCODING"] = "utf-8"
    p = subprocess.run([sys.executable, "-I", "-X", "utf8"] + [str(a) for a in args], capture_output=True, env=env, timeout=timeout)
    return p.returncode, p.stdout.decode("utf-8", errors="replace"), p.stderr.decode("utf-8", errors="replace")


def git_show(rev, rel):
    p = subprocess.run(["git", "-C", str(REPO), "show", "%s:%s" % (rev, rel)], capture_output=True, timeout=60)
    if p.returncode != 0:
        raise RuntimeError("git show 失败: %s" % p.stderr.decode("utf-8", errors="replace")[:300])
    return p.stdout


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(DEFAULT_OUT))
    ns = ap.parse_args()
    out = Path(ns.out).resolve()
    if out.exists():
        shutil.rmtree(out)
    out.mkdir(parents=True, exist_ok=True)
    print("atomkit selftest · landing · out=%s · python=%s" % (out.as_posix(), sys.version.split()[0]))
    for f in ("wave_landing.py", "make_wave_scripts.py", "legacy_to_spec.py"):
        check("tool present " + f, (LAND / f).is_file())
    check("legacy v7 readable", LEGACY_V7.is_file(), str(LEGACY_V7))

    # 正本指纹（全程不得变）
    real_ledger = REPO / LEDGER_REL
    real_before = {f: md5f(real_ledger / f) for f in ("evidence_index.tsv", "ability_rows_v50.tsv")}
    prog_md5_before = md5f(REPO / "Unity/工具/ownerprobe/Program.cs")
    print("real ledger before:", real_before, "Program.cs", prog_md5_before)

    # ---------------- 1. 反向抽取 v7 规格
    print("\n=== 1. legacy_to_spec：v7 旧脚本 → wave 规格 ===")
    spec_path = out / "v7_spec.json"
    rc, so, se = run([LAND / "legacy_to_spec.py", "--legacy", LEGACY_V7, "--out", spec_path])
    eq("extract rc0", rc, 0)
    check("extract prints counts", "evidence=7 refresh=1 cards=12 src_prefix=EV-495-V7-SRC" in so, so[:200])
    spec = json.loads(spec_path.read_text(encoding="utf-8"))
    eq("spec evidence ids", [e["id"] for e in spec["evidence"]], ["EV-495-V7-ASSERT", "EV-495-V7-OWNERPROBE", "EV-495-V7-RERUN-AFFECTED", "EV-495-V7-RULEENGINE-FULL", "EV-495-V7-SRC-ATOM", "EV-495-V7-SRC-B498", "EV-495-V7-SRC-TRAITBUFF"])
    eq("spec hash_key_prefixes", spec["hash_key_prefixes"], ["EV-495-V7-SRC"])
    eq("spec hash_in_key entries", [e["id"] for e in spec["evidence"] if e["hash_in_key"]], ["EV-495-V7-SRC-ATOM", "EV-495-V7-SRC-B498", "EV-495-V7-SRC-TRAITBUFF"])
    eq("spec refresh", [(r["prefix"], r["tag"], r["file"]) for r in spec["evidence_refresh"]], [("EV-484-OWNERPROBE-PROGRAM", "【495-v7更新】", "Unity/工具/ownerprobe/Program.cs")])
    check("spec refresh note starts tag & has {md5}/{size}", spec["evidence_refresh"][0]["note"].startswith("【495-v7更新】会话495第五段") and "{md5}" in spec["evidence_refresh"][0]["note"] and "{size}" in spec["evidence_refresh"][0]["note"], spec["evidence_refresh"][0]["note"])
    eq("spec meta", (spec["date"], spec["collector"], spec["baseline_batch"], spec["schema"]), ("2026-12-31", "主对话会话495（第五段·v7）", "B00_baseline_ledger", "atomkit.wave_landing.spec/1"))
    eq("spec rows meta", (spec["rows"]["owner"], spec["rows"]["target_status"], spec["rows"]["evidence_ids"]), ("主对话会话495（第五段·原子引擎v7 限时纯增益战术/Editor L1）", "已实现(Editor绿)", ["EV-495-V7-ASSERT", "EV-495-V7-OWNERPROBE", "EV-495-V7-RERUN-AFFECTED", "EV-495-V7-RULEENGINE-FULL", "EV-495-V7-SRC-ATOM", "EV-495-V7-SRC-B498", "EV-495-V7-SRC-TRAITBUFF"]))
    eq("spec 12 cards", [(c["uid"], c["name"], c["batch"], c["tag"]) for c in spec["rows"]["cards"]][:3], [("DA50|normal|0|0", "Sacred Standard", "B03_stat_cost_buff", "atom_buffonly_timed_addstats_addtrait"), ("DA50|normal|0|1", "Sacred Standard", "B04_trait_special_buff", "atom_buffonly_timed_addstats_addtrait"), ("TAU43|normal|0|0", "For The Greater Good", "B04_trait_special_buff", "atom_buffonly_timed_addstats_addtrait")])
    eq("spec cards count", len(spec["rows"]["cards"]), 12)
    check("spec common begins v7 header", spec["rows"]["common"].startswith("【495第五段落账·原子引擎 v7") and len(spec["rows"]["common"]) > 2000, str(len(spec["rows"]["common"])))

    # ---------------- 2. 生成草稿脚本
    print("\n=== 2. make_wave_scripts：规格 → 内嵌 SPEC 的落账脚本草稿 ===")
    gen = out / "update_ledger_generated_v7.py"
    rc, so, se = run([LAND / "make_wave_scripts.py", "--spec", spec_path, "--out", gen])
    eq("generate rc0", rc, 0)
    check("generate prints stats", "[make_wave_scripts] generated" in so and "spec_sha256=" in so, so[:200])
    gsrc = gen.read_text(encoding="utf-8")
    check("generated is self-describing", "AUTO-GENERATED by atomkit.landing.make_wave_scripts" in gsrc and "SPEC = json.loads(" in gsrc and "def compute(spec, repo, dry_run=True):" in gsrc)
    gmd5 = md5f(gen)
    print("generated:", gen.as_posix(), "lines", gsrc.count("\n"), "bytes", len(gsrc.encode("utf-8")), "md5", gmd5)
    rc, so, se = run(["-m", "py_compile", gen])
    eq("generated compiles (py_compile rc0)", rc, 0)

    # ---------------- 3. 基线 = git 只读父提交台账（444 态）
    print("\n=== 3. 沙盒基线（git show %s，只读）===" % BASE_REV)
    parent = out / "parent_snapshot"
    parent.mkdir()
    for f in ("evidence_index.tsv", "ability_rows_v50.tsv"):
        b = git_show(BASE_REV, LEDGER_REL + "/" + f)
        (parent / f).write_bytes(b)
    prev = (parent / "evidence_index.tsv").read_bytes()
    prows = (parent / "ability_rows_v50.tsv").read_bytes()
    eq("parent evidence md5", md5b(prev), "f3d241ac57b47e5f8e0410e518fc805b")
    eq("parent rows md5", md5b(prows), "3f2245d2cba735626ba894f20887b3cc")
    pev = prev.decode("utf-8-sig").split("\n")
    eq("parent evidence data rows", len([l for l in pev[1:] if l]), 220)
    prows_l = prows.decode("utf-8-sig").split("\n")
    eq("parent rows data count/cols", (len([l for l in prows_l[1:] if l]), sorted({len(l.split("\t")) for l in prows_l[1:] if l})), (1814, [23]))
    pby = {l.split("\t", 1)[0]: l.split("\t") for l in prows_l[1:] if l}
    eq("parent target rows all 未开工(待批)", sorted({pby[c["uid"]][16] for c in spec["rows"]["cards"]}), ["未开工(待批)"])

    # ---------------- 4. 沙盒 A/B：硬链接只读素材，复制台账
    print("\n=== 4. 沙盒 A（旧脚本）vs 沙盒 B（生成脚本）===")
    needed = [e["path"] for e in spec["evidence"]] + [r["file"] for r in spec["evidence_refresh"]]
    missing = [rel for rel in needed if not (REPO / rel).is_file()]
    eq("all evidence/refresh source files exist", missing, [])
    def populate(sb):
        """建沙盒：台账/源码(.cs) 复制冻结快照（防并行写手改动造成 A/B 输入漂移）；大日志硬链接只读。"""
        ld = sb / LEDGER_REL
        ld.mkdir(parents=True)
        for f in ("evidence_index.tsv", "ability_rows_v50.tsv"):
            shutil.copyfile(parent / f, ld / f)
        ncopy = nlink = 0
        for rel in needed:
            src = REPO / rel
            dst = sb / rel
            dst.parent.mkdir(parents=True, exist_ok=True)
            if rel.lower().endswith(".cs"):
                shutil.copyfile(src, dst)  # 冻结当时内容
                ncopy += 1
            else:
                try:
                    os.link(src, dst)
                    nlink += 1
                except OSError:
                    shutil.copyfile(src, dst)
                    ncopy += 1
        return ncopy, nlink

    frozen = []
    for nm in ("A", "B"):
        frozen.append(populate(out / ("sandbox_" + nm)))
    print("sandbox .cs frozen copies=%d, read-only hardlinks=%d (A,B same)" % frozen[0])
    sbA, sbB = out / "sandbox_A", out / "sandbox_B"
    ldA, ldB = sbA / LEDGER_REL, sbB / LEDGER_REL

    # 冻结的 Program.cs 快照哈希（A/B 共用同一份字节；若并行改过 live 源码，以冻结快照为准）
    prog_frozen_path = sbA / "Unity/工具/ownerprobe/Program.cs"
    prog_sha_f, prog_md5_f, prog_size_f = WL.file_hashes(prog_frozen_path)
    print("frozen Program.cs snapshot: md5 %s size %d (live md5 %s)" % (prog_md5_f, prog_size_f, prog_md5_before))

    # 旧脚本：仅替换 REPO 常量为沙盒 A
    legacy_src = LEGACY_V7.read_text(encoding="utf-8")
    old_line = 'REPO = r"D:/4"'
    check("legacy has REPO literal", old_line in legacy_src)
    patched = out / "legacy_v7_patched_sandboxA.py"
    patched.write_text(legacy_src.replace(old_line, 'REPO = r"%s"' % sbA.as_posix(), 1), encoding="utf-8", newline="\n")
    rc, soA, seA = run([patched])
    eq("A legacy rc0", rc, 0)
    eq("A legacy stdout legacy-format two lines", soA.splitlines(), ["evidence appended 7 total 227", "rows changed 12"])
    check("A legacy stderr empty", seA.strip() == "", seA[:200])
    a_ev = (ldA / "evidence_index.tsv").read_bytes()
    a_rows = (ldA / "ability_rows_v50.tsv").read_bytes()
    print("A outputs: evidence md5 %s (%d B) ; rows md5 %s (%d B)" % (md5b(a_ev), len(a_ev), md5b(a_rows), len(a_rows)))

    # 生成脚本 dry-run（沙盒 B）
    b_ev0, b_rows0 = md5f(ldB / "evidence_index.tsv"), md5f(ldB / "ability_rows_v50.tsv")
    dry_report = out / "dry_report.json"
    rc, soD, seD = run([gen, "--dry-run", "--repo", sbB, "--report", dry_report])
    eq("B dry-run rc0", rc, 0)
    check("dry-run stderr empty", seD.strip() == "", seD[:200])
    check("dry-run does NOT write files", md5f(ldB / "evidence_index.tsv") == b_ev0 and md5f(ldB / "ability_rows_v50.tsv") == b_rows0 and md5f(ldB / "evidence_index.tsv") == md5b(prev) and md5f(ldB / "ability_rows_v50.tsv") == md5b(prows))
    dj = json.loads(dry_report.read_text(encoding="utf-8"))
    check("dry-run banner/counts", "[wave_landing] DRY-RUN wave=v7-legacy" in soD and "[evidence] appended=7 skipped_existing=0 total 220 → 227" in soD and "[rows] 12 行 → 已实现(Editor绿)" in soD and "[result] dry-run: NO FILES WRITTEN." in soD, soD[:400])
    check("dry-run lists all appended ids", all(("+ " + e["id"] + " |") in soD for e in spec["evidence"]))
    check("dry-run refresh line", "~ EV-484-OWNERPROBE-PROGRAM | file=Unity/工具/ownerprobe/Program.cs | md5 2fd56007423f707e39e5536cdadd0941 → " in soD and "note_added=True" in soD, soD[-1][:100])
    eq("dry report appended ids", [a["id"] for a in dj["evidence"]["appended"]], [e["id"] for e in spec["evidence"]])
    eq("dry report totals", (dj["evidence"]["before_total"], dj["evidence"]["after_total"], len(dj["evidence"]["skipped_existing"])), (220, 227, 0))
    eq("dry report refresh old→new", [(r["old_md5"], r["md5"], r["old_size"], r["size"], r["note_added"]) for r in dj["evidence"]["refresh"]], [("2fd56007423f707e39e5536cdadd0941", prog_md5_f, "19759", prog_size_f, True)])
    eq("dry report predicted md5 vs legacy A actual", (dj["evidence"]["md5_after"], dj["rows"]["md5_after"]), (md5b(a_ev), md5b(a_rows)))
    eq("dry report rows count/status", (dj["rows"]["count"], dj["rows"]["target_status"], len(dj["rows"]["evidence_ids"])), (12, "已实现(Editor绿)", 7))
    check("dry report written=False", dj["written"] is False and dj["dry_run"] is True)

    # 生成脚本实跑（沙盒 B）
    real_report = out / "real_report_B.json"
    rc, soR, seR = run([gen, "--repo", sbB, "--report", real_report])
    eq("B generated rc0", rc, 0)
    check("B generated stderr empty", seR.strip() == "", seR[:200])
    eq("B stdout == legacy A stdout", soR, soA)
    b_ev = (ldB / "evidence_index.tsv").read_bytes()
    b_rows = (ldB / "ability_rows_v50.tsv").read_bytes()
    print("B outputs: evidence md5 %s (%d B) ; rows md5 %s (%d B)" % (md5b(b_ev), len(b_ev), md5b(b_rows), len(b_rows)))
    check("BYTE-IDENTICAL evidence_index.tsv (A==B)", a_ev == b_ev, "A md5 %s vs B md5 %s" % (md5b(a_ev), md5b(b_ev)))
    check("BYTE-IDENTICAL ability_rows_v50.tsv (A==B)", a_rows == b_rows, "A md5 %s vs B md5 %s" % (md5b(a_rows), md5b(b_rows)))
    rj = json.loads(real_report.read_text(encoding="utf-8"))
    eq("real report matches actual outputs & dry prediction", (rj["evidence"]["md5_after"], rj["rows"]["md5_after"], rj["written"]), (md5b(b_ev), md5b(b_rows), True))
    eq("dry prediction == real actual", (dj["evidence"]["md5_after"], dj["rows"]["md5_after"]), (md5b(b_ev), md5b(b_rows)))

    # ---------------- 5. 内容语义：与真实正本对应行比对
    print("\n=== 5. 落账内容语义（vs 真实正本对应行 / 规格）===")
    real_ev = (real_ledger / "evidence_index.tsv").read_bytes().decode("utf-8-sig").split("\n")
    real_rows = (real_ledger / "ability_rows_v50.tsv").read_bytes().decode("utf-8-sig").split("\n")
    real_ev_by = {l.split("\t", 1)[0]: l for l in real_ev[1:] if l}
    real_rows_by = {l.split("\t", 1)[0]: l for l in real_rows[1:] if l}
    bev_lines = b_ev.decode("utf-8-sig").split("\n")
    br_lines = b_rows.decode("utf-8-sig").split("\n")
    eq("B evidence BOM + trailing LF", (b_ev[:3], b_ev.endswith(b"\n"), b"\r\n" in b_ev), (b"\xef\xbb\xbf", True, False))
    eq("B rows BOM + trailing LF + LF-only", (b_rows[:3], b_rows.endswith(b"\n"), b"\r\n" in b_rows), (b"\xef\xbb\xbf", True, False))
    eq("B evidence data rows 220→227", len([l for l in bev_lines[1:] if l]), 227)
    # 追加的 7 行：哈希列 == 沙盒冻结文件实算；非哈希列与真实正本同 id 行相同。
    # 注：live 源码可能被并行写手（会话496 后续波）继续修改，故「是否与正本整行逐字节相同」只对哈希列仍一致的行成立，逐行打印不硬断言。
    n_row_eq_real = 0
    for a in spec["evidence"]:
        eid = a["id"]
        mine = [l for l in bev_lines[1:] if l.startswith(eid + "\t")]
        eq("evidence row count 1: " + eid, len(mine), 1)
        f = mine[0].split("\t")
        sha, md5, size = WL.file_hashes(sbB / a["path"])
        eq("evidence hashes == frozen file: " + eid, (len(f), f[7], f[8], f[9]), (14, sha, md5, str(size)))
        if a["hash_in_key"]:
            eq("SRC key = key_reading + md5/size: " + eid, f[6], a["key_reading"] + md5 + "；size " + str(size) + " B")
            real = real_ev_by.get(eid, "").split("\t")
            eq("SRC non-hash cols == real ledger: " + eid, [f[i] for i in (0, 1, 2, 3, 4, 5, 10, 11, 12, 13)], [real[i] for i in (0, 1, 2, 3, 4, 5, 10, 11, 12, 13)] if len(real) == 14 else None)
            same_real = mine[0] == real_ev_by.get(eid)
            print("      [info] %s whole-row==real-ledger(final v7 snapshot): %s" % (eid, same_real))
            n_row_eq_real += int(same_real)
        else:
            eq("evidence row == real ledger: " + eid, mine[0], real_ev_by.get(eid))
            n_row_eq_real += int(mine[0] == real_ev_by.get(eid))
    print("      [info] new evidence rows whole-row identical to real ledger: %d/7 (差异只可能来自 live 源码在 v7 落账后被后续波改动)" % n_row_eq_real)
    # EV-484 刷新行：哈希列 == 冻结 Program.cs；非哈希列键与备注 = parent 原文 + "；" + 【495-v7更新】…（带实算 md5/size）
    b484 = [l for l in bev_lines[1:] if l.startswith("EV-484-OWNERPROBE-PROGRAM\t")][0].split("\t")
    r484 = real_ev_by["EV-484-OWNERPROBE-PROGRAM"].split("\t")
    eq("EV-484 non-hash cols == real ledger", [b484[i] for i in (0, 1, 2, 3, 4, 5, 10, 11, 12)], [r484[i] for i in (0, 1, 2, 3, 4, 5, 10, 11, 12)])
    eq("EV-484 hashes refreshed to Program.cs", (b484[7], b484[8], b484[9]), (prog_sha_f, prog_md5_f, str(prog_size_f)))
    check("EV-484 key has new md5/size", ("md5 %s；size %d B" % (prog_md5_f, prog_size_f)) in b484[6], b484[6][-80:])
    want_note = "【495-v7更新】会话495第五段在 Baselines 追加 B498_AtomBuffOnlyTimed_Assert(731/0/0，与Unity s495 v7 main实跑一致)；哈希刷新为最终文件 md5 %s size %d B。" % (prog_md5_f, prog_size_f)
    p484_notes = [l for l in prev.decode("utf-8-sig").split("\n")[1:] if l.startswith("EV-484-OWNERPROBE-PROGRAM\t")][0].split("\t")[13]
    eq("EV-484 notes = parent notes + ；+ note(md5,size)", b484[13], p484_notes + "；" + want_note)
    eq("EV-484 notes identical to legacy A", a_ev.decode("utf-8-sig").split("\n")[180:181][0].split("\t")[13] if False else [l for l in a_ev.decode("utf-8-sig").split("\n") if l.startswith("EV-484-OWNERPROBE-PROGRAM\t")][0].split("\t")[13], b484[13])
    # 其余既有证据行一字未动
    parent_ev_lines = [l for l in prev.decode("utf-8-sig").split("\n")[1:] if l]
    changed_ev_parent = sum(1 for l in parent_ev_lines if l not in set(bev_lines[1:]))
    eq("evidence: exactly 1 pre-existing line changed (EV-484)", changed_ev_parent, 1)
    # 行落账：12 行与真实正本逐字节相同；其余行未动
    for c in spec["rows"]["cards"]:
        uid = c["uid"]
        mine = [l for l in br_lines[1:] if l.startswith(uid + "\t")]
        eq("landed row == real ledger: " + uid, (len(mine), mine[0] if mine else None), (1, real_rows_by.get(uid)))
    parent_rows_lines = [l for l in prows.decode("utf-8-sig").split("\n")[1:] if l]
    eq("rows: differing lines vs parent == 12", sum(1 for x, y in zip(parent_rows_lines, [l for l in br_lines[1:] if l]) if x != y) if len(parent_rows_lines) == len([l for l in br_lines[1:] if l]) else -1, 12)
    f0 = br_lines[1].split("\t") if br_lines[1] else []
    eq("rows: header unchanged", br_lines[0], prows.decode("utf-8-sig").split("\n")[0])
    # 抽查一行字段语义
    for c in spec["rows"]["cards"]:
        if c["uid"] == "TAU74|normal|0|1":
            f = [l for l in br_lines[1:] if l.startswith(c["uid"] + "\t")][0].split("\t")
            eq("TAU74 row fields", (f[16], f[17], f[18], f[19], f[21], f[22]), ("已实现(Editor绿)", c["tag"], spec["rows"]["owner"], ";".join(spec["rows"]["evidence_ids"]), spec["date"], spec["rows"]["common"] + c["name"] + "：" + c["note"]))
            break

    # ---------------- 6. 失败路径：预检不过不写盘（改进点）
    print("\n=== 6. 失败路径（原子预检：不写盘）===")
    before_fail = (md5f(ldB / "evidence_index.tsv"), md5f(ldB / "ability_rows_v50.tsv"))
    rc, so, se = run([gen, "--repo", sbB])
    check("re-run on landed sandbox refused (rc2, 未开工 check)", rc == 2 and "不是 未开工" in se, "rc=%s stderr=%s" % (rc, se[:160]))
    eq("re-run refused leaves both files untouched", (md5f(ldB / "evidence_index.tsv"), md5f(ldB / "ability_rows_v50.tsv")), before_fail)
    # 新鲜沙盒 C 上的负例
    sbC = out / "sandbox_C"
    populate(sbC)
    ldC = sbC / LEDGER_REL
    c0 = (md5f(ldC / "evidence_index.tsv"), md5f(ldC / "ability_rows_v50.tsv"))
    bad = json.loads(json.dumps(spec))
    bad["rows"]["cards"][0]["name"] = "Wrong Name"
    bp = out / "bad_name_spec.json"
    bp.write_text(json.dumps(bad, ensure_ascii=False, indent=1), encoding="utf-8")
    rc, so, se = run([LAND / "wave_landing.py", "--spec", bp, "--repo", sbC])
    check("wrong row name → rc2 refuses, names mismatch", rc == 2 and "name/batch 不符" in se and "DA50|normal|0|0" in se, se[:200])
    bad = json.loads(json.dumps(spec))
    bad["evidence"][0]["path"] = "_tmp_view/no_such_file_s496.log"
    bp2 = out / "bad_path_spec.json"
    bp2.write_text(json.dumps(bad, ensure_ascii=False, indent=1), encoding="utf-8")
    rc, so, se = run([LAND / "wave_landing.py", "--spec", bp2, "--repo", sbC])
    check("missing evidence file → rc2 refuses (nothing appended)", rc == 2 and "证据文件不存在" in se and so.strip() == "", (se[:160], so[:80]))
    bad = json.loads(json.dumps(spec))
    bad["rows"]["cards"].append(dict(bad["rows"]["cards"][0]))
    bp3 = out / "dup_uid_spec.json"
    bp3.write_text(json.dumps(bad, ensure_ascii=False, indent=1), encoding="utf-8")
    rc, so, se = run([LAND / "wave_landing.py", "--spec", bp3, "--repo", sbC, "--dry-run"])
    check("duplicate uid → rc2", rc == 2 and "uid 重复" in se, se[:160])
    bad = json.loads(json.dumps(spec))
    bad["rows"]["evidence_ids"] = bad["rows"]["evidence_ids"] + ["EV-NOT-DECLARED"]
    bp4 = out / "bad_eids_spec.json"
    bp4.write_text(json.dumps(bad, ensure_ascii=False, indent=1), encoding="utf-8")
    rc, so, se = run([LAND / "wave_landing.py", "--spec", bp4, "--repo", sbC, "--dry-run"])
    check("undeclared evidence id → rc2", rc == 2 and "EV-NOT-DECLARED" in se, se[:160])
    eq("sandbox C untouched by all refused runs", (md5f(ldC / "evidence_index.tsv"), md5f(ldC / "ability_rows_v50.tsv")), c0)

    # ---------------- 7. 正本未动
    print("\n=== 7. 正本只读核验 ===")
    real_after = {f: md5f(real_ledger / f) for f in ("evidence_index.tsv", "ability_rows_v50.tsv")}
    eq("real ledger untouched", real_after, real_before)
    eq("real ownerprobe/Program.cs untouched", md5f(REPO / "Unity/工具/ownerprobe/Program.cs"), prog_md5_before)
    print("\nSELFTEST PASS=%d FAIL=%d" % (STATE["pass"], STATE["fail"]))
    if FAILS:
        print("FAILED: " + "; ".join(FAILS))
    return 0 if STATE["fail"] == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
