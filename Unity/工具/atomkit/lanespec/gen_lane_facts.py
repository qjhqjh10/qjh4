# -*- coding: utf-8 -*-
"""atomkit · lanespec/gen_lane_facts.py — 原型：从 live truth 生成原子 lane 的 canon 期望表 + 逐行事实 JSON。

定位：会话496 方法优化 C 的「下一项优化」小原型（不是完整 codegen，不生成闸/执行体/断言）。
输入（lane 规格 JSON）::

    {"lane": "tactic_body_buffonly_timed", "symbol": "_atomBuffOnlyTimed",
     "cards": ["DA50", "GOF101", "SAU44", "TAU43", "TAU74", "e01e8e933ad574b44bce5473ae486667"],
     "rows_per_card": 2}

读取 `Resources/cards_truth.json` + 规则档案工具 `tools/gt_canon.py`（只读），对每张卡按 truth 原序取
ability[0].logic[0..rows-1]：canon_logic 串、targeted、每行 buff 事实（类型/四增量/trait/五 until* 位）与
targetCriteria 事实（ta=targetsAffected、friendlyUnits/includeHero/includeMinions/keywordFilter/
traitsFilter/excludeTrait）。输出：
  <out>/lane_facts.json   机读逐行事实（可给人工对照闸/断言期望）
  <out>/canon_table.cs    与手写 v7 `_atomBuffOnlyTimedCanonPairs` / `_...PairTargeted` 同形的 C# 数据片段
  stdout                  覆盖统计 + 生成行数
自测：selftest/test_lanespec.py —— 用 v7 六卡验证生成 canon 12/12、targeted 6/6 与提交版 v7 源码逐字一致。
🔶 工具/原型（非原版）。
"""
from __future__ import annotations

import argparse
import importlib.util
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO_DEFAULT = HERE.parents[3]  # HERE=…/atomkit/lanespec → parents[0]=atomkit,[1]=工具,[2]=Unity,[3]=repo
TOOLS_REL = "Unity/资料/完全复刻/判据/原版规则档案/tools/gt_canon.py"
TRUTH_REL = "Unity/MyGame/Assets/RuleEngine/Resources/cards_truth.json"
UNTIL_BITS = ("untilEndOfTurn", "untilPlayerTurnStart", "untilEnemyTurnStart", "untilFollowingPlayerTurnStart", "untilNextAttack")
CRIT_FIELDS = ("targetsAffected", "friendlyUnits", "enemyUnits", "includeHero", "includeMinions", "includeSelf", "excludeTrait",
               "keywordFilter", "traitsFilter", "excludeRace", "maxTargets", "includeRemnants", "excludeNotSelf")
VERSION = "0.1.0-proto"


def _load(path, name):
    sp = importlib.util.spec_from_file_location(name, str(path))
    m = importlib.util.module_from_spec(sp)
    sp.loader.exec_module(m)
    return m


def _nonzero(d, keys):
    return {k: int(d.get(k, 0) or 0) for k in keys if int(d.get(k, 0) or 0) != 0}


def extract_facts(truth, gtc, spec):
    out = {"lane": spec.get("lane"), "symbol": spec.get("symbol"), "source_truth_keys": sorted(truth.keys()),
           "cards": [], "warnings": []}
    rpc = int(spec.get("rows_per_card", 2))
    raw_cards = truth["cards"]
    index = raw_cards if isinstance(raw_cards, dict) else {c.get("id"): c for c in raw_cards}
    for ci, cid in enumerate(spec["cards"]):
        c = index.get(cid)
        if not isinstance(c, dict):
            raise ValueError("truth 无卡 %s" % cid)
        abs_ = c.get("abilities") or []
        entry = {"ordinal": ci, "id": cid, "name": c.get("name"), "targeted": int(c.get("targeted", 0)), "cardType": c.get("cardType"),
                 "hasActiveAbility": c.get("hasActiveAbility"), "hasAlternativeAbility": c.get("hasAlternativeAbility"),
                 "ability_count": len(abs_), "rows": []}
        if len(abs_) != 1:
            out["warnings"].append("%s abilities.len=%d ≠ 1（本原型只取 ability[0]）" % (cid, len(abs_)))
        if not abs_:
            raise ValueError("%s 无 abilities" % cid)
        ab = abs_[0]
        logic = ab.get("logic") or []
        if len(logic) != rpc:
            out["warnings"].append("%s logic.len=%d ≠ %d" % (cid, len(logic), rpc))
        entry["ability_trigger"] = int(ab.get("trigger", 0) or 0)
        entry["ability_canon"] = gtc.canon_ability(ab)
        for li, lg in enumerate(logic[:rpc]):
            b = lg.get("buff") or {}
            cr = lg.get("targetCriteria") or {}
            bt = int(b.get("buffType", 0) or 0)
            until = {k: int(b.get(k, 0) or 0) for k in UNTIL_BITS}
            nz_until = [k for k, v in until.items() if v]
            if not nz_until:
                expiry = 0
            elif nz_until == ["untilEndOfTurn"] and until["untilEndOfTurn"] == 1:
                expiry = 1
            elif nz_until == ["untilPlayerTurnStart"] and until["untilPlayerTurnStart"] == 1:
                expiry = 2
            else:
                expiry = None
            row = {"logic_index": li, "canon": gtc.canon_logic(lg), "chosen_ability": int(lg.get("chosenAbility", 0) or 0),
                   "buff_type": bt, "until": until, "expiry_code": expiry,
                   "stats": _nonzero(b, ("meleeAttackChange", "rangeAttackChange", "armourChange", "healthChange")),
                   "trait": int(b.get("trait", 0) or 0), "trait_value": int(b.get("traitValue", 0) or 0),
                   "dormant_stats": _nonzero(b, ("meleeAttackChange", "rangeAttackChange")),
                   "criteria": _nonzero(cr, CRIT_FIELDS),
                   "criteria_all_zero_except": None}
            if bt == 1:
                row["atom"] = "AddStats"
            elif bt == 3:
                row["atom"] = "AddTrait"
                row["dormant_stats"] = _nonzero(b, ("meleeAttackChange", "rangeAttackChange"))
            else:
                row["atom"] = "?(buffType=%d)" % bt
            if bt == 1:
                row["dormant_stats"] = {}
            row["criteria_rest_zero"] = all(int(v or 0) == 0 for k, v in cr.items() if k not in CRIT_FIELDS and k != "countCriteria") and not cr.get("countCriteria")
            entry["rows"].append(row)
        out["cards"].append(entry)
    return out


def _cs_str(s):
    return '"' + s.replace("\\", "\\\\").replace('"', '\\"') + '"'


def render_cs(facts, symbol):
    sym = symbol
    L = []
    L.append("        static readonly string[,] %sCanonPairs =" % sym)
    L.append("        {")
    for c in facts["cards"]:
        L.append("            {   // %d %s %s" % (c["ordinal"], c["id"], c["name"] or ""))
        for r in c["rows"]:
            L.append("                %s," % _cs_str(r["canon"] or ""))
        L.append("            },")
    L.append("        };")
    L.append("")
    L.append("        static readonly int[] %sPairTargeted = { %s };" % (sym, ", ".join(str(c["targeted"]) for c in facts["cards"])))
    return "\n".join(L) + "\n"


def main(argv=None):
    ap = argparse.ArgumentParser(description="原型：truth → 原子 lane canon 期望表 + 逐行事实 JSON")
    ap.add_argument("--spec", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--repo", default=str(REPO_DEFAULT))
    ns = ap.parse_args(argv)
    try:
        repo = Path(ns.repo)
        spec = json.loads(Path(ns.spec).read_text(encoding="utf-8-sig"))
        gtc = _load(repo / TOOLS_REL, "atomkit_gt_canon")
        truth = json.loads((repo / TRUTH_REL).read_text(encoding="utf-8-sig"))
        facts = extract_facts(truth, gtc, spec)
        out = Path(ns.out)
        out.mkdir(parents=True, exist_ok=True)
        (out / "lane_facts.json").write_text(json.dumps(facts, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
        cs = render_cs(facts, spec.get("symbol") or "_atomLane")
        (out / "canon_table.cs").write_text(cs, encoding="utf-8", newline="\n")
        nrows = sum(len(c["rows"]) for c in facts["cards"])
        print("[gen_lane_facts] v%s lane=%s cards=%d rows=%d canon_table_lines=%d warnings=%d out=%s" % (
            VERSION, facts["lane"], len(facts["cards"]), nrows, cs.count("\n"), len(facts["warnings"]), out.as_posix()))
        for w in facts["warnings"]:
            print("  warn:", w)
        return 0
    except Exception as e:
        print("[gen_lane_facts] ERROR: %s: %s" % (type(e).__name__, e), file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
