# -*- coding: utf-8 -*-
"""gatekit · negmatrix.py — 从声明式规格自动枚举 NEG 漂移矩阵（断言用）。

truth 侧：按 gt_canon DTO schema（= 产品 CardAbilitiesTruth.* 字段集）逐叶枚举，每叶改成一个必然不同的值；
           任何一格变化都会改 canon 串或触发显式闸 ⇒ 期望整卡 false、零计数、零 Drift。
运行期侧：按政策/事实（lane.Shapes / row facts / 到期码）构造期望投影，再对闸读到的每个格各改一次 ⇒ 期望 false + Drift、零计数、零状态。
输出 TSV（一行一例；name/scope/path/from/to/expect）；可由通用 NEG runner 读取，也可人读。
🔶 工具/原型（非原版）。
"""
from __future__ import annotations

import copy
import json

import gatelib as G

last_counts = {}
SCHEMAS = {}


def _schemas(gt):
    if not SCHEMAS:
        SCHEMAS.update(gt.SCHEMAS)
        SCHEMAS["LOGIC"] = gt.LOGIC
        SCHEMAS["ABILITY"] = gt.ABILITY
    return SCHEMAS


def _mut_int(v):
    v = int(v or 0)
    if v == 0:
        return 1
    if v == 1:
        return 2
    return 1


def _fmt(v):
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, str):
        return v
    return json.dumps(v, ensure_ascii=False)


def _walk(schema, orig, prefix, out, sc):
    """schema: gt_canon 字段类型表；orig: 当前值（可 None）；out: append {path(list),old,new}。"""
    if not isinstance(orig, dict):
        orig = {}
    for name in sorted(schema.keys()):
        kind = schema[name]
        cur = orig.get(name, None)
        p = prefix + [name]
        if isinstance(kind, tuple) and kind[0] == "obj":
            sub = kind[1]
            if sub == "PPTR":
                po = cur if isinstance(cur, dict) else {}
                for fn in sorted(sc["PPTR"].keys()):
                    old = po.get(fn, 0)
                    out.append({"path": p + [fn], "old": old, "new": _mut_int(old)})
            else:
                _walk(sc[sub], cur, p, out, sc)
        elif isinstance(kind, tuple) and kind[0] == "arr":
            sub = kind[1]
            old = list(cur) if isinstance(cur, list) else []
            add = "gatekit_mut" if sub == "str" else 1
            out.append({"path": p, "old": old, "new": old + [add]})
        elif kind == "str":
            old = cur if isinstance(cur, str) else ""
            out.append({"path": p, "old": old, "new": "gatekit_mut"})
        elif kind in ("int", "long"):
            old = int(cur or 0)
            out.append({"path": p, "old": old, "new": _mut_int(old)})
        else:
            raise ValueError("unknown schema kind %r at %s" % (kind, p))


def render_path(path):
    s = ""
    for k in path:
        if isinstance(k, int):
            s += "[%d]" % k
        else:
            s += ("." if s else "") + k
    return s


def truth_cases(lane, facts, truth, gt):
    """逐卡 × DTO schema 每个字段（含嵌套 payload/criteria/countCriteria）各一例。"""
    sc = _schemas(gt); idx = G.truth_index(truth); out = []
    for c in facts["cards"]:
        cid = c["card"]; base = idx[cid]
        leaves = []
        for f in ("cardType", "hasActiveAbility", "hasAlternativeAbility", "targeted"):
            old = int(base.get(f, 0) or 0); leaves.append({"path": [f], "old": old, "new": _mut_int(old), "scope": "card"})
        ab = base["abilities"][0]
        al = []; _walk(sc["ABILITY"], ab, ["abilities", 0], al, sc)
        for x in al:
            x["scope"] = "ability"; leaves.append(x)
        for li, lg in enumerate(ab["logic"]):
            ll = []; _walk(sc["LOGIC"], lg, ["abilities", 0, "logic", li], ll, sc)
            for x in ll:
                x["scope"] = "logic[%d]" % li; leaves.append(x)
        for x in leaves:
            ps = render_path(x["path"])
            short = ps.replace("abilities[0].", "")
            out.append({"name": "%s_%s" % (cid, short.replace("[", "").replace("]", "").replace(".", "_")), "card": cid, "scope": x["scope"], "path": x["path"], "path_str": ps, "old": x["old"], "new": x["new"], "expect_ok": False, "expect_drift": False})
    return out


def apply_truth(tc, path):
    """返回 (mutated_copy, new_value)：沿 path 改写（中间缺席对象按需创建）。"""
    t = copy.deepcopy(tc); cur = t
    for k in path[:-1]:
        if isinstance(k, int):
            cur = cur[k]
        else:
            nxt = cur.get(k)
            if not isinstance(nxt, (dict, list)):
                nxt = {}; cur[k] = nxt
            cur = nxt
    return t, cur


# ── 运行期：由规格构造期望投影 + 逐格突变 ──────────────────────────────────────────────────────────
RT_CRIT_PAS = ["PlayerTurn", "TargetsAffected", "ChosenArmy", "ArmyFilter", "KeywordFilter", "TraitsFilter", "MaxTargets", "TargetSelectMethod", "AttackFilter", "AttackFilterOption", "CurrentHealthFilter", "CurrentHealthFilterOption", "ManaCostFilter", "ManaCostFilterOption", "RarityFilter", "RarityFilterOption", "SpellType", "FriendlyUnits", "EnemyUnits", "IncludeHero", "IncludeMinions", "IncludeSpells", "IncludeWhispers", "IncludeWeapons", "IncludeRemnants", "IncludeHeroParts", "IncludeSelf", "ExcludeNotSelf", "ExcludeSimilarCards", "ExcludeTargetted", "ExcludeFriendlyHero", "ExcludeEnemyHero", "ExcludeRace", "ExcludeTrait", "SelectFromChooseResolution"]
SHAPE_TO_RT = {"ta": "TargetsAffected", "friendly": "FriendlyUnits", "enemy": "EnemyUnits", "hero": "IncludeHero", "minions": "IncludeMinions", "remnants": "IncludeRemnants", "self": "IncludeSelf", "kw": "KeywordFilter", "exRace": "ExcludeRace", "traits": "TraitsFilter", "exTrait": "ExcludeTrait"}
RT_BUFF_NUM = ["Ab", "Lg", "BuffType", "Trait", "TraitValue", "NewRace", "MeleeAttackChange", "MeleeAttackValueOptions", "RangeAttackChange", "RangeAttackValueOptions", "ArmourChange", "ArmourValueOptions", "HealthChange", "HealthValueOptions", "CostChange", "CostValueOptions", "RandomValueChange", "PermanentBuff", "DoNotStack", "MarkOfChaosType", "DaemonHostType", "MutationType", "Extrinsic", "ExtrinsicVariable", "UntilEndOfTurn", "UntilPlayerTurnStart", "UntilEnemyTurnStart", "UntilFollowingPlayerTurnStart", "UntilNextAttack", "EnchantmentPathId"]
RT_BUFF_ALL = RT_BUFF_NUM + ["IsHandBuff", "EnchantmentId"]
RT_DMG_FIELDS = ["Ab", "Lg", "Min", "Max", "ValueOptions", "Type"]
RT_SUMMON_FIELDS = ["Ab", "Lg", "UnitsToSummon", "IsForEnemy", "CreateAtPos", "MoveToPos", "SummonAllTargets", "ChooseCardInPlay", "KeepEffects", "ShouldRemoveFromCemetery"]
EXP_BITS = {0: (0, 0, 0, 0, 0), 1: (1, 0, 0, 0, 0), 2: (0, 1, 0, 0, 0)}


def blank_criteria():
    d = {p: 0 for p in RT_CRIT_PAS}; d["PlayerTurn"] = -1
    d["FilterSpecificCardIds"] = []; d["ExcludeEnchantmentIds"] = []
    return d


def runtime_from_entry(lane, entry):
    """由政策/行事实构造期望的 CardDef 投影（合成基准；正例 8/8 已在真实 rt 投影上验过）。"""
    rows = entry["rows"]; n = len(rows)
    crit = []
    for r in rows:
        c = blank_criteria(); sh = lane["shapes"][r["shape"]]
        for k, pas in SHAPE_TO_RT.items():
            c[pas] = sh[k]
        crit.append(c)
    buffs = []
    for i, r in enumerate(rows):
        b = {p: 0 for p in RT_BUFF_NUM}; b["IsHandBuff"] = False; b["EnchantmentId"] = ""
        b.update({"Ab": 0, "Lg": i, "BuffType": r["buffType"], "Trait": r["trait"], "TraitValue": r["traitValue"], "MeleeAttackChange": r["melee"], "RangeAttackChange": r["ranged"], "ArmourChange": r["armour"], "HealthChange": r["health"], "NewRace": 0})
        for k, bit in zip(["UntilEndOfTurn", "UntilPlayerTurnStart", "UntilEnemyTurnStart", "UntilFollowingPlayerTurnStart", "UntilNextAttack"], EXP_BITS[r["expiry"]]):
            b[k] = bit
        buffs.append(b)
    return {"CardType": lane["cardType"], "Targeted": entry["targeted"], "IsUnit": lane["isUnit"],
            "TriggerRows": [{"Ab": 0, "Lg": i, "Trigger": entry["trigger"], "TriggerValue": 0, "Ca": r["ca"], "Pa": r["pa"]} for i, r in enumerate(rows)],
            "TargetCritVersioned": True, "Criteria": crit, "Buffs": buffs,
            "Damage": [{"Ab": 0, "Lg": i, "Min": 0, "Max": 0, "ValueOptions": 0, "Type": 0} for i in range(n)],
            "Heal": [], "Mana": [],
            "Summon": [{"Ab": 0, "Lg": i, "CreateAtPos": 0, "MoveToPos": 0, "SummonAllTargets": 0, "ChooseCardInPlay": 0, "KeepEffects": 0, "ShouldRemoveFromCemetery": 0, "IsForEnemy": 0, "UnitsToSummon": []} for i in range(n)],
            "HasAbilityDamage": True, "HasAbilityHeal": True, "HasAbilityManaBuff": True, "HasAbilitySummon": True, "HealSolePresent": False, "ManaSolePresent": False,
            "ActingVersioned": True, "ActingRowCount": 0, "ActingRow0Present": False, "LevelVersioned": True, "LevelRowCount": 0, "LevelRow0Present": False,
            "ConditionsVersioned": True, "ConditionsCount": 0, "TargetConditions": [False] * n}


def _mut_rt(field, expected):
    """运行期某格的突变：必须 != 期望；类型按字段。"""
    if isinstance(expected, bool):
        return not expected
    if field == "IsHandBuff":
        return not bool(expected)
    if field == "EnchantmentId":
        return "gatekit_mut"
    if field == "UnitsToSummon":
        return list(expected) + ["gatekit_mut"]
    if field == "FilterSpecificCardIds":
        return list(expected) + ["gatekit_mut"]
    if field == "ExcludeEnchantmentIds":
        return list(expected) + [1]
    return _mut_int(expected)


def runtime_cases(lane, facts):
    """→ [{name, card, scope, row, field, old, new, op}]；op=set/drop/dup/null/append。"""
    out = []
    for e in facts["cards"]:
        cid = e["card"]; n = len(e["rows"]); base = runtime_from_entry(lane, e)
        def add(scope, row, field, old, new, op="set"):
            out.append({"name": "%s_%s" % (cid, ("%s_%s" % (scope, field)).replace("[", "").replace("]", "").replace(" ", "_")), "card": cid, "entry": e["ordinal"], "scope": scope, "row": row, "field": field, "old": old, "new": new, "op": op, "expect_ok": False, "expect_drift": True})
        # 卡级 / 版本旗标
        for f in ("CardType", "IsUnit", "Targeted", "TargetCritVersioned", "HasAbilityDamage", "HasAbilityHeal", "HasAbilityManaBuff", "HasAbilitySummon", "HealSolePresent", "ManaSolePresent", "ActingVersioned", "ActingRow0Present", "LevelVersioned", "LevelRow0Present", "ConditionsVersioned"):
            add("card", -1, f, base[f], _mut_rt(f, base[f]))
        add("card", -1, "ActingRowCount", 0, 1); add("card", -1, "LevelRowCount", 0, 1); add("card", -1, "ConditionsCount", 0, 1)
        for i in range(n):
            add("target-condition", i, "TargetConditions", False, True)
        add("structure", -1, "TriggerRows.len-1", n, n - 1, "drop"); add("structure", -1, "TriggerRows.dup0", n, n + 1, "dup")
        add("structure", -1, "Buffs.len-1", n, n - 1, "bdrop"); add("structure", -1, "Buffs.dup0", n, n + 1, "bdup"); add("structure", -1, "Buffs.null0", n, n, "bnull")
        for i in range(n):
            # trigger 行
            for f in ("Ab", "Lg", "Trigger", "TriggerValue", "Ca", "Pa"):
                exp = base["TriggerRows"][i][f]; add("triggerRow", i, f, exp, _mut_rt(f, exp))
            # criteria 35 int + 2 arrays
            c = base["Criteria"][i]
            for f in RT_CRIT_PAS + ["FilterSpecificCardIds", "ExcludeEnchantmentIds"]:
                exp = c[f]; add("criteria", i, f, exp, _mut_rt(f, exp) if f not in ("FilterSpecificCardIds", "ExcludeEnchantmentIds") else _mut_rt(f, exp))
            # buff 行
            b = base["Buffs"][i]
            for f in RT_BUFF_ALL:
                exp = b[f]; add("buff", i, f, exp, _mut_rt(f, exp))
            # damage 行
            for f in RT_DMG_FIELDS[2:]:
                exp = base["Damage"][i][f]; add("damage", i, f, exp, _mut_rt(f, exp))
            add("damage", i, "Ab", 0, 1); add("damage", i, "Lg", i, (i + 1) % max(n, 1) if n > 1 else 1)
            # heal / mana 注入
            add("heal", i, "attachRow", 0, 1); add("mana", i, "attachRow", 0, 1)
            # summon 行
            s = base["Summon"][i]
            for f in RT_SUMMON_FIELDS:
                exp = s[f]; add("summon", i, f, exp, _mut_rt(f, exp))
    # 行计数为1时 Lg 的突变由 _mut_int(0)=1 已覆盖（不在此过滤）
    return out


def apply_runtime_case(base, case):
    m = copy.deepcopy(base); op = case["op"]; scope = case["scope"]; i = case["row"]
    if op == "set":
        if scope == "card":
            m[case["field"]] = case["new"]
        elif scope == "target-condition":
            m["TargetConditions"][i] = case["new"]
        elif scope == "triggerRow":
            m["TriggerRows"][i][case["field"]] = case["new"]
        elif scope == "criteria":
            m["Criteria"][i][case["field"]] = case["new"]
        elif scope == "buff":
            m["Buffs"][i][case["field"]] = case["new"]
        elif scope == "damage":
            m["Damage"][i][case["field"]] = case["new"]
        elif scope == "summon":
            m["Summon"][i][case["field"]] = case["new"]
        elif scope == "heal":
            m["Heal"] = list(m.get("Heal") or []) + [{"Ab": 0, "Lg": i, "Min": 1, "Max": 1, "ValueOptions": 0}]
        elif scope == "mana":
            m["Mana"] = list(m.get("Mana") or []) + [{"Ab": 0, "Lg": i, "ManaAmount": 1, "FriendlyPlayer": 1}]
        else:
            raise ValueError(case)
    elif op == "drop":
        m["TriggerRows"] = m["TriggerRows"][:-1]
    elif op == "dup":
        m["TriggerRows"] = m["TriggerRows"] + [copy.deepcopy(m["TriggerRows"][0])]
    elif op == "bdrop":
        m["Buffs"] = m["Buffs"][:-1]
    elif op == "bdup":
        m["Buffs"] = m["Buffs"] + [copy.deepcopy(m["Buffs"][0])]
    elif op == "bnull":
        m["Buffs"][0] = None
    else:
        raise ValueError(case)
    return m


def export(lane, facts, truth, gt, out_dir):
    """写 neg_truth_<cls>.tsv / neg_runtime_<cls>.tsv；返回计数。"""
    global last_counts
    cls = lane["cls"]
    tc = truth_cases(lane, facts, truth, gt)
    rc = runtime_cases(lane, facts)
    p1 = out_dir / ("neg_truth_%s.tsv" % cls); p2 = out_dir / ("neg_runtime_%s.tsv" % cls)
    with open(p1, "w", encoding="utf-8", newline="\n") as f:
        f.write("case_id\tclass\tlane\tcard\tscope\tpath\tfrom\tto\texpect_ok\texpect_drift\n")
        for x in tc:
            f.write("%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\n" % (x["name"], cls, lane["name"], x["card"], x["scope"], x["path_str"], _fmt(x["old"]), _fmt(x["new"]), "false", "false"))
    with open(p2, "w", encoding="utf-8", newline="\n") as f:
        f.write("case_id\tclass\tlane\tcard\tscope\trow\tfield\tfrom\tto\texpect_ok\texpect_drift\n")
        for x in rc:
            f.write("%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\n" % (x["name"], cls, lane["name"], x["card"], x["scope"], "n/a" if x["row"] < 0 else str(x["row"]), x["field"], _fmt(x["old"]), _fmt(x["new"]), "false", "true"))
    last_counts = {"neg_truth": len(tc), "neg_runtime": len(rc), "neg_truth_tsv": p1.name, "neg_runtime_tsv": p2.name}
    last_counts = dict(last_counts)
    return last_counts
