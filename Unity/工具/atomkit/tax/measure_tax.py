# -*- coding: utf-8 -*-
"""atomkit · tax/measure_tax.py — 量化原子引擎 v4–v7 各波「脚手架税」（只读源码/报告，写 --out 目录）。

数据源（全部只读）：
  v3 final / v7 final / B495–B498：git 只读 `git show 3dc5b843:<path>`（v7 提交快照，不受之后并行改动影响）
  v4/v5/v6 中间终态：会话495 子代理 scratch 的 before 快照
    _tmp_view/s495_agents/atom_v5/AtomEngine_before_v5.cs   (=v4 终态 1085 行)
    _tmp_view/s495_agents/atom_v6/AtomEngine_before_v6.cs   (=v5 终态 1517 行)
    _tmp_view/s495_agents/atom_v7/AtomEngine_before_v7.cs   (=v6 终态 2089 行)
  v7 新增行分类：difflib 以 v6 终态→v7 终态逐行对齐；按**函数/成员行段归属**归桶（词法级启发式，非 C# AST）：
    执行体内 `ctx.Log(...)`/`detail +=` 整句、日志专用变量(by/detail/stepHits/slot 等)与 `_atomKit.Inc`/计数字段行 → 日志/计数；
    其余施加/目标/row 适配为执行体核心；注释/空行单列（仍计入各归属桶总数，头部 44 行说明块单列）。
输出：<out>/wave_sizes.tsv · <out>/v7_composition.tsv · <out>/summary.json + stdout 摘要。
用法: python -I -X utf8 d:/4/Unity/工具/atomkit/tax/measure_tax.py [--out DIR]
"""
from __future__ import annotations

import argparse
import difflib
import hashlib
import json
import subprocess
import sys
from collections import OrderedDict
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[3]
OUT_DEFAULT = REPO / "_tmp_view/s496_agents/method/tax"
V7_REV = "3dc5b843"
AE = "Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomEngine.cs"
TB = "Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_TraitBuff.cs"
ASSERTS = {
    "v4": "Unity/MyGame/Assets/RuleEngine/Editor/B495_AtomBuffOthers_Assert.cs",
    "v5": "Unity/MyGame/Assets/RuleEngine/Editor/B496_AtomEc7Bl73_Assert.cs",
    "v6": "Unity/MyGame/Assets/RuleEngine/Editor/B497_AtomBuffOnly_Assert.cs",
    "v7": "Unity/MyGame/Assets/RuleEngine/Editor/B498_AtomBuffOnlyTimed_Assert.cs",
}
ASSERT_COUNTS = {"v4": 191, "v5": 253, "v6": 464, "v7": 731}
ROWS = {"v4": 6, "v5": 3, "v6": 12, "v7": 12}


def git_show(rev, rel):
    p = subprocess.run(["git", "-C", str(REPO), "show", "%s:%s" % (rev, rel)], capture_output=True)
    if p.returncode != 0:
        raise RuntimeError("git show 失败 %s:%s" % (rev, rel))
    return p.stdout


def lines_of(raw):
    t = raw.decode("utf-8").replace("\r\n", "\n").split("\n")
    if t and t[-1] == "":
        t = t[:-1]
    return t


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(OUT_DEFAULT))
    ns = ap.parse_args(argv)
    out = Path(ns.out)
    out.mkdir(parents=True, exist_ok=True)
    s495 = REPO / "_tmp_view/s495_agents"
    snaps = OrderedDict([
        ("v3", lines_of(git_show("2336d52d", AE))),
        ("v4", lines_of((s495 / "atom_v5/AtomEngine_before_v5.cs").read_bytes())),
        ("v5", lines_of((s495 / "atom_v6/AtomEngine_before_v6.cs").read_bytes())),
        ("v6", lines_of((s495 / "atom_v7/AtomEngine_before_v7.cs").read_bytes())),
        ("v7", lines_of(git_show(V7_REV, AE))),
    ])
    wave_rows = []
    for a, b in zip(["v3", "v4", "v5", "v6"], ["v4", "v5", "v6", "v7"]):
        sm = difflib.SequenceMatcher(None, snaps[a], snaps[b], autojunk=False)
        added = deleted = 0
        for tag, i1, i2, j1, j2 in sm.get_opcodes():
            if tag in ("replace", "delete"):
                deleted += i2 - i1
            if tag in ("replace", "insert"):
                added += j2 - j1
        asrc = git_show(V7_REV, ASSERTS[b]).decode("utf-8")
        alines = len(asrc.splitlines())
        wave_rows.append({"wave": b, "rows_accepted": ROWS[b], "engine_lines_before": len(snaps[a]), "engine_lines_after": len(snaps[b]),
                          "engine_added": added, "engine_deleted": deleted, "assert_file": ASSERTS[b].split("/")[-1], "assert_lines": alines,
                          "assert_count": ASSERT_COUNTS[b], "assert_lines_per_row": round(alines / ROWS[b], 1),
                          "engine_added_per_row": round(added / ROWS[b], 1), "assert_per_engine_added": round(alines / added, 2)})
    # ---- v7 新增行归桶
    v7 = snaps["v7"]
    added = set()
    sm = difflib.SequenceMatcher(None, snaps["v6"], snaps["v7"], autojunk=False)
    for tag, i1, i2, j1, j2 in sm.get_opcodes():
        if tag in ("replace", "insert"):
            added.update(range(j1 + 1, j2 + 1))
    assert len(added) == 698, len(added)
    # 执行体内日志/计数行集合（按语句/关键字，显式清单可审计）
    log_stmt = set()
    i = 2522
    while i <= 2652:
        l = v7[i - 1].strip()
        if l.startswith("ctx.Log(") or l.startswith("detail +="):
            j = i
            while not v7[j - 1].rstrip().endswith(";"):
                j += 1
            log_stmt.update(range(i, j + 1))
            i = j + 1
            continue
        i += 1
    log_helpers = {2590, 2591, 2592, 2602, 2603, 2620, 2621, 2622, 2635, 2636}
    counter_lines = {2576, 2577, 2585, 2601, 2634, 2648, 2649}
    exec_aux = {n for n in (log_stmt | log_helpers | counter_lines) if n in added}

    def cat(n):
        if 2049 <= n <= 2079:
            return "canon_fixed_snapshot"
        if 2091 <= n <= 2219 or 2380 <= n <= 2465 or n == 2379:
            return "truth_gate_plus_plan_compile"
        if 2222 <= n <= 2351 or n == 2221:
            return "runtime_projection_gate"
        if (2353 <= n <= 2377 or 2468 <= n <= 2507 or 2522 <= n <= 2652 or n == 2467) and n not in exec_aux:
            return "execution_core_rows_targets_apply"
        if 2081 <= n <= 2089 or 2510 <= n <= 2520 or n in exec_aux or n == 2509:
            return "logs_and_counters"
        if 2654 <= n <= 2661 or n in (2732, 2740, 2746, 2767) or 2751 <= n <= 2757 or 2761 <= n <= 2766 or 2769 <= n <= 2775:
            return "fortest_snapshot_api"
        if 76 <= n <= 86 or 120 <= n <= 123 or 152 <= n <= 153 or 668 <= n <= 670 or 1225 <= n <= 1227 or 1531 <= n <= 1532:
            return "fields_consts_dispatch_patch"
        if 2004 <= n <= 2048:
            return "header_evidence_comment_block"
        if v7[n - 1].strip() == "":
            return "blank_separators"
        raise RuntimeError("未归类 v7 新增行 %d: %r" % (n, v7[n - 1]))

    LABEL = OrderedDict([
        ("canon_fixed_snapshot", "canon 固定快照/期望表"),
        ("truth_gate_plus_plan_compile", "truth 逐格闸+计划编译"),
        ("runtime_projection_gate", "运行期投影闸"),
        ("execution_core_rows_targets_apply", "执行体核心(row适配/目标/施加)"),
        ("logs_and_counters", "日志/计数"),
        ("fortest_snapshot_api", "ForTest 快照/认领 API"),
        ("fields_consts_dispatch_patch", "字段/常量/派发接线小补丁"),
        ("header_evidence_comment_block", "头部说明/证据注释块"),
        ("blank_separators", "空行分隔"),
    ])
    comp = OrderedDict((k, {"total": 0, "comment": 0, "blank": 0, "code": 0}) for k in LABEL)
    for n in sorted(added):
        k = cat(n)
        st = v7[n - 1].strip()
        kind = "blank" if not st else ("comment" if st.startswith(("//", "///", "/*", "*")) else "code")
        comp[k]["total"] += 1
        comp[k][kind] += 1
    assert sum(c["total"] for c in comp.values()) == 698
    with open(out / "wave_sizes.tsv", "w", encoding="utf-8", newline="\n") as f:
        cols = list(wave_rows[0].keys())
        f.write("\t".join(cols) + "\n")
        for r in wave_rows:
            f.write("\t".join(str(r[c]) for c in cols) + "\n")
    with open(out / "v7_composition.tsv", "w", encoding="utf-8", newline="\n") as f:
        f.write("category\tlabel\ttotal\tcomment\tblank\tcode\tpct_of_698\n")
        for k, c in comp.items():
            f.write("%s\t%s\t%d\t%d\t%d\t%d\t%.1f\n" % (k, LABEL[k], c["total"], c["comment"], c["blank"], c["code"], 100.0 * c["total"] / 698))
    summary = {"v7_added_total": 698, "waves": wave_rows, "v7_composition": comp, "labels": LABEL,
               "v7_source_md5": hashlib.md5("\r\n".join(v7).encode("utf-8") + b"\r\n").hexdigest()}
    (out / "summary.json").write_text(json.dumps(summary, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    print("wave\trows\tengine_before→after\tadded/deleted\tassert_lines\tassert_count\tengine_added/row\tassert_lines/row\tassert/added")
    for r in wave_rows:
        print("%s\t%d\t%d→%d\t+%d/-%d\t%d\t%d\t%.1f\t%.1f\t%.2f" % (r["wave"], r["rows_accepted"], r["engine_lines_before"], r["engine_lines_after"], r["engine_added"], r["engine_deleted"], r["assert_lines"], r["assert_count"], r["engine_added_per_row"], r["assert_lines_per_row"], r["assert_per_engine_added"]))
    print("\nv7 added 698 lines by bucket:")
    for k, c in comp.items():
        print("  %-38s %3d (%4.1f%%) comment=%d blank=%d code=%d" % (LABEL[k], c["total"], 100.0 * c["total"] / 698, c["comment"], c["blank"], c["code"]))
    exec_core = comp["execution_core_rows_targets_apply"]["total"]
    print("\n执行体核心 %d (%.1f%%)；其余 %d (%.1f%%)；其中 canon+truth闸+运行期投影 = %d (%.1f%%)" % (
        exec_core, 100.0 * exec_core / 698, 698 - exec_core, 100.0 * (698 - exec_core) / 698,
        comp["canon_fixed_snapshot"]["total"] + comp["truth_gate_plus_plan_compile"]["total"] + comp["runtime_projection_gate"]["total"],
        100.0 * (comp["canon_fixed_snapshot"]["total"] + comp["truth_gate_plus_plan_compile"]["total"] + comp["runtime_projection_gate"]["total"]) / 698))
    return 0


if __name__ == "__main__":
    sys.exit(main())
