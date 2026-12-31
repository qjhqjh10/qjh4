# -*- coding: utf-8 -*-
"""atomkit 自测 · lanespec 原型（gen_lane_facts.py）。

验证：用 v7 六卡规格从 live truth + gt_canon 生成 canon 期望表，与**提交版 v7**（git 3dc5b843）
StructuredAbility_AtomEngine.cs 内手写的 `_atomBuffOnlyTimedCanonPairs`（12 串）与
`_atomBuffOnlyTimedPairTargeted`（6 值）逐字/逐值一致；逐行事实（原子类型/增量/trait/until 位/到期码/criteria）抽查。
用法: python -I -X utf8 d:/4/Unity/工具/atomkit/selftest/test_lanespec.py [--out DIR]
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
KIT = HERE.parent
GEN = KIT / "lanespec/gen_lane_facts.py"
SPEC = KIT / "lanespec/examples/v7_timed_lane.json"
REPO = HERE.parents[3]
DEFAULT_OUT = REPO / "_tmp_view/s496_agents/method/selftest_lanespec"
V7_REV = "3dc5b843"
AE_REL = "Unity/MyGame/Assets/RuleEngine/Core/StructuredAbility_AtomEngine.cs"
ST = {"pass": 0, "fail": 0}
FAILS = []


def check(name, cond, detail=""):
    if cond:
        ST["pass"] += 1
        print("PASS  %s" % name)
    else:
        ST["fail"] += 1
        FAILS.append(name)
        print("FAIL  %s  %s" % (name, detail))


def eq(name, a, b):
    check(name, a == b, "expected=%r actual=%r" % (b, a))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(DEFAULT_OUT))
    ns = ap.parse_args()
    out = Path(ns.out).resolve()
    if out.exists():
        shutil.rmtree(out)
    out.mkdir(parents=True)
    print("atomkit selftest · lanespec prototype · out=%s" % out.as_posix())
    env = dict(**__import__("os").environ, PYTHONIOENCODING="utf-8")
    p = subprocess.run([sys.executable, "-I", "-X", "utf8", str(GEN), "--spec", str(SPEC), "--out", str(out)], capture_output=True, env=env)
    so = p.stdout.decode("utf-8", errors="replace")
    se = p.stderr.decode("utf-8", errors="replace")
    eq("gen rc0", p.returncode, 0)
    check("gen reports 6 cards / 12 rows / 0 warnings / 29 table lines", "cards=6 rows=12 canon_table_lines=29 warnings=0" in so, so + se[:200])
    facts = json.loads((out / "lane_facts.json").read_text(encoding="utf-8"))
    cs = (out / "canon_table.cs").read_text(encoding="utf-8")

    # 提交版 v7 手写快照
    g = subprocess.run(["git", "-C", str(REPO), "show", "%s:%s" % (V7_REV, AE_REL)], capture_output=True, timeout=60)
    eq("git show v7 AtomEngine rc0", g.returncode, 0)
    src = g.stdout
    md5 = hashlib.md5(src).hexdigest()
    print("v7 committed AtomEngine: lines %d md5 %s" % (len(src.splitlines()), md5))
    eq("v7 snapshot md5 is b356511b…", md5, "b356511baabdea4f047a18bcc4e0c180")
    s = src.decode("utf-8").replace("\r\n", "\n").split("\n")
    start = next(i for i, l in enumerate(s) if "_atomBuffOnlyTimedCanonPairs =" in l)
    end = next(i for i in range(start, start + 60) if s[i].strip() == "};")
    block = s[start:end + 1]

    def csharp_unquote(lit):
        return lit.replace('\\"', '"').replace("\\\\", "\\")

    actual_pairs = [csharp_unquote(m.group(1)) for l in block for m in [re.match(r'^\s+"(.*)",\s*$', l)] if m]
    gen_pairs = [r["canon"] for c in facts["cards"] for r in c["rows"]]
    eq("handwritten canon string count", len(actual_pairs), 12)
    eq("GENERATED canon 12/12 == handwritten v7", gen_pairs, actual_pairs)
    eq("generated C# canon literal lines == handwritten strings", [csharp_unquote(m.group(1)) for l in cs.split("\n") for m in [re.match(r'^\s+"(.*)",\s*$', l)] if m], actual_pairs)
    mrow = next(l for l in s[start:end + 4] if "_atomBuffOnlyTimedPairTargeted" in l)
    actual_targeted = [int(x) for x in re.search(r"\{\s*([0-9,\s]+)\s*\}", mrow).group(1).split(",")]
    eq("GENERATED targeted 6/6 == handwritten v7", [c["targeted"] for c in facts["cards"]], actual_targeted)
    check("generated targeted literal in C#", ("static readonly int[] _atomBuffOnlyTimedPairTargeted = { %s };" % ", ".join(map(str, actual_targeted))) in cs)
    def code_lines(text_lines):
        out = []
        for l in text_lines:
            x = re.sub(r"\s*//.*$", "", l).rstrip()
            if x.strip():
                out.append(x)
        return out

    actual_block = code_lines(s[start:next(i for i in range(start, end + 6) if "_atomBuffOnlyTimedPairTargeted" in s[i]) + 1])
    eq("generated C# == handwritten v7 block verbatim (comments/blank normalized)", code_lines(cs.split("\n")), actual_block)
    # 逐行事实抽查（与 v7 手写闸/交接口径一致）
    eq("facts card order/ids", [c["id"] for c in facts["cards"]], ["DA50", "GOF101", "SAU44", "TAU43", "TAU74", "e01e8e933ad574b44bce5473ae486667"])
    eq("facts targeted vector", [c["targeted"] for c in facts["cards"]], [0, 1, 0, 1, 1, 1])
    eq("facts all trigger0 & single ability[0] & ability_canon null", sorted({(c["ability_trigger"], c["ability_count"], c["ability_canon"]) for c in facts["cards"]}), [(0, 1, None)])
    exp = {
        "DA50": [("AddStats", 1, {"meleeAttackChange": 1}, {}, {}), ("AddTrait", 1, {}, {"trait": 350, "trait_value": 1}, {})],
        "GOF101": [("AddStats", 1, {"meleeAttackChange": 2}, {}, {"traitsFilter": 1240}), ("AddTrait", 0, {}, {"trait": 1240, "trait_value": 0}, {"traitsFilter": 1240, "excludeTrait": 1})],
        "SAU44": [("AddStats", 1, {"meleeAttackChange": 1}, {}, {}), ("AddStats", 1, {"meleeAttackChange": 2}, {}, {"traitsFilter": 680})],
        "TAU43": [("AddTrait", 2, {}, {"trait": 980, "trait_value": 0}, {}), ("AddStats", 2, {"armourChange": 3}, {}, {})],
        "TAU74": [("AddStats", 1, {"meleeAttackChange": 3}, {}, {}), ("AddTrait", 0, {}, {"trait": 460, "trait_value": 0}, {"keywordFilter": 5})],
        "e01e8e933ad574b44bce5473ae486667": [("AddStats", 2, {"meleeAttackChange": 3, "rangeAttackChange": 3}, {}, {}), ("AddTrait", 2, {}, {"trait": 310, "trait_value": 0}, {})],
    }
    for c in facts["cards"]:
        for r, (atom, expiry, stats, tr, extra_crit) in zip(c["rows"], exp[c["id"]]):
            ok = (r["atom"] == atom and r["expiry_code"] == expiry and r["stats"] == stats and r["trait"] == tr.get("trait", 0) and r["trait_value"] == tr.get("trait_value", 0) and all(r["criteria"].get(k) == v for k, v in extra_crit.items()) and r["criteria_rest_zero"] is True and r["chosen_ability"] == 30)
            check("facts %s row%d: %s expiry=%s" % (c["id"][:12], r["logic_index"], atom, expiry), ok, str(r))
    # 行级事实与生成 C# 行数：只是数据片段，不含闸/执行体
    nondata = [l for l in cs.split("\n") if l.strip() and not (l.strip().startswith("static readonly") or l.strip() in ("{", "};", "},") or l.strip().startswith('"') or l.strip().startswith("{   //"))]
    eq("generated C# is pure data (no logic lines outside tables)", nondata, [])
    print("\nprototype scope: generated %d lines of pure data (canon pairs + targeted); handwritten v7 product diff = 698 added lines" % cs.count("\n"))
    print("\nSELFTEST PASS=%d FAIL=%d" % (ST["pass"], ST["fail"]))
    if FAILS:
        print("FAILED: " + "; ".join(FAILS))
    return 0 if ST["fail"] == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
