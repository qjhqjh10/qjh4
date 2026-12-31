# -*- coding: utf-8 -*-
"""gatekit selftest · rtnorm.py — 把探针落盘的真实运行期投影规范成 GateHarness 的 RtCard JSON（只读输入）。

两类真实来源（均在 _tmp_view scratch，只读）：
  · v7：_tmp_view/s495_agents/atom_v7/rt/<card>.json（probe 序列化的 CardDef 投影，完整值行）。
  · v8：_tmp_view/s496_agents/atom_v8/probe_post_filtered.txt 的 [Z8] rtRow/rtBuff/rtCrit/rtDmg/rtSummon/rt: 行。
探针未打印的格（v8 的 26 个未打印 criteria 格、summon 除 ab/lg/units 外的 7 个旗标；v7 的版本/条件旗标）按「该卡 B498/B499 正向实跑已过闸」填中性默认；
边界见 REPORT：对拍针对已落盘投影值 + 手写 NEG 实际改到的格。
🔶 工具/原型（非原版）。
"""
from __future__ import annotations

import json
import re
from pathlib import Path

# JSON camelCase（truth / rt dump）→ 产品运行期 CountSetSpec 读到的 PascalCase 字段名
CRIT_RT_FIELDS = [
    ("playerTurn", "PlayerTurn"), ("targetsAffected", "TargetsAffected"), ("chosenArmy", "ChosenArmy"), ("armyFilter", "ArmyFilter"),
    ("keywordFilter", "KeywordFilter"), ("traitsFilter", "TraitsFilter"), ("maxTargets", "MaxTargets"), ("targetSelectMethod", "TargetSelectMethod"),
    ("attackFilter", "AttackFilter"), ("attackFilterOption", "AttackFilterOption"), ("currentHealthFilter", "CurrentHealthFilter"), ("currentHealthFilterOption", "CurrentHealthFilterOption"),
    ("manaCostFilter", "ManaCostFilter"), ("manaCostFilterOption", "ManaCostFilterOption"), ("rarityFilter", "RarityFilter"), ("rarityFilterOption", "RarityFilterOption"),
    ("spellType", "SpellType"), ("friendlyUnits", "FriendlyUnits"), ("enemyUnits", "EnemyUnits"), ("includeHero", "IncludeHero"), ("includeMinions", "IncludeMinions"),
    ("includeSpells", "IncludeSpells"), ("includeWhispers", "IncludeWhispers"), ("includeWeapons", "IncludeWeapons"), ("includeRemnants", "IncludeRemnants"), ("includeHeroParts", "IncludeHeroParts"),
    ("includeSelf", "IncludeSelf"), ("excludeNotSelf", "ExcludeNotSelf"), ("excludeSimilarCards", "ExcludeSimilarCards"), ("excludeTargetted", "ExcludeTargetted"),
    ("excludeFriendlyHero", "ExcludeFriendlyHero"), ("excludeEnemyHero", "ExcludeEnemyHero"), ("excludeRace", "ExcludeRace"), ("excludeTrait", "ExcludeTrait"),
    ("selectFromChooseResolution", "SelectFromChooseResolution"),
]
# 手写闸实际读到的运行期整格（35 个 int）——NEG 运行期矩阵的「受校验字段」来源
RT_CRIT_INT_FIELDS = [p for _, p in CRIT_RT_FIELDS]
BUFF_FIELDS = [("ab", "Ab"), ("lg", "Lg"), ("buffType", "BuffType"), ("trait", "Trait"), ("traitValue", "TraitValue"), ("newRace", "NewRace"),
               ("meleeAttackChange", "MeleeAttackChange"), ("meleeAttackValueOptions", "MeleeAttackValueOptions"), ("rangeAttackChange", "RangeAttackChange"), ("rangeAttackValueOptions", "RangeAttackValueOptions"),
               ("armourChange", "ArmourChange"), ("armourValueOptions", "ArmourValueOptions"), ("healthChange", "HealthChange"), ("healthValueOptions", "HealthValueOptions"),
               ("costChange", "CostChange"), ("costValueOptions", "CostValueOptions"), ("randomValueChange", "RandomValueChange"), ("permanentBuff", "PermanentBuff"), ("doNotStack", "DoNotStack"),
               ("markOfChaosType", "MarkOfChaosType"), ("daemonHostType", "DaemonHostType"), ("mutationType", "MutationType"), ("extrinsic", "Extrinsic"), ("extrinsicVariable", "ExtrinsicVariable"),
               ("untilEndOfTurn", "UntilEndOfTurn"), ("untilPlayerTurnStart", "UntilPlayerTurnStart"), ("untilEnemyTurnStart", "UntilEnemyTurnStart"),
               ("untilFollowingPlayerTurnStart", "UntilFollowingPlayerTurnStart"), ("untilNextAttack", "UntilNextAttack")]
RT_BUFF_FIELDS = [p for _, p in BUFF_FIELDS] + ["IsHandBuff", "EnchantmentId", "EnchantmentPathId"]


def _blank_crit():
    d = {p: 0 for p in RT_CRIT_INT_FIELDS}
    d["FilterSpecificCardIds"] = []
    d["ExcludeEnchantmentIds"] = []
    return d


def norm_criteria_json(c):
    d = {}
    for j, p in CRIT_RT_FIELDS:
        d[p] = int(c.get(j, 0) or 0)
    d["FilterSpecificCardIds"] = list(c.get("filterSpecificCards") or [])
    d["ExcludeEnchantmentIds"] = list(c.get("excludeEnchantments") or [])
    return d


def norm_v7_dump(doc):
    """rt/<card>.json → RtCard dict。"""
    p = doc["projection"]
    n = len([r for r in p["abilityTargetCriteria"] if r.get("ab", 0) == 0 and r.get("trigger", 0) == 0])
    crit_sorted = sorted([r for r in p["abilityTargetCriteria"] if r.get("ab", 0) == 0], key=lambda r: r["lg"])
    rows = [{"Ab": r["ab"], "Lg": r["lg"], "Trigger": r["trigger"], "TriggerValue": r["triggerValue"], "Ca": r["ca"], "Pa": r["pa"]} for r in p["triggerAbilityIndices"]]
    buffs = []
    for b in p["abilityBuffs"]:
        o = {}
        for j, pn in BUFF_FIELDS:
            o[pn] = int(b.get(j, 0) or 0)
        o["IsHandBuff"] = (b.get("at") != "buffEffect")
        o["EnchantmentId"] = ""
        o["EnchantmentPathId"] = 0
        buffs.append(o)
    damage = [{"Ab": r["ab"], "Lg": r["lg"], "Min": r["min"], "Max": r["max"], "ValueOptions": r["opt"], "Type": r["type"]} for r in sorted(p["abilityDamage"], key=lambda r: r["lg"])]
    summon = []
    for s in sorted(p["abilitySummon"], key=lambda r: r["lg"]):
        summon.append({"Ab": s["ab"], "Lg": s["lg"], "CreateAtPos": s["cap"], "MoveToPos": s["mv"], "SummonAllTargets": s["all"], "ChooseCardInPlay": s["choose"], "KeepEffects": s["keep"], "ShouldRemoveFromCemetery": s["cem"], "IsForEnemy": s["enemy"], "UnitsToSummon": list(s.get("ids") or [])})
    return {"CardType": p["cardType"], "Targeted": p["targeted"], "IsUnit": p["cardType"] == 0,
            "TriggerRows": rows, "TargetCritVersioned": True,
            "Criteria": [norm_criteria_json(r["criteria"]) for r in crit_sorted],
            "Buffs": buffs, "Damage": damage, "Heal": [], "Mana": [], "Summon": summon,
            "HasAbilityDamage": True, "HasAbilityHeal": True, "HasAbilityManaBuff": True, "HasAbilitySummon": True, "HealSolePresent": False, "ManaSolePresent": False,
            "ActingVersioned": True, "ActingRowCount": 0, "ActingRow0Present": False, "LevelVersioned": True, "LevelRowCount": 0, "LevelRow0Present": False,
            "ConditionsVersioned": True, "ConditionsCount": 0, "TargetConditions": [False] * len(rows)}


_KV = re.compile(r"(\w+)=(\S+)")
_RTBUFF_MAP = {"ab": "Ab", "lg": "Lg", "type": "BuffType", "trait": "Trait", "tv": "TraitValue", "newRace": "NewRace", "perm": "PermanentBuff", "dns": "DoNotStack", "moc": "MarkOfChaosType", "dh": "DaemonHostType", "mut": "MutationType", "uEoT": "UntilEndOfTurn", "uPTS": "UntilPlayerTurnStart", "uETS": "UntilEnemyTurnStart", "uF": "UntilFollowingPlayerTurnStart", "uNA": "UntilNextAttack"}
_RTCRIT_MAP = {"pt": "PlayerTurn", "ta": "TargetsAffected", "fr": "FriendlyUnits", "en": "EnemyUnits", "hero": "IncludeHero", "min": "IncludeMinions", "rem": "IncludeRemnants", "self": "IncludeSelf", "kwF": "KeywordFilter", "traitsF": "TraitsFilter", "exTrait": "ExcludeTrait", "exRace": "ExcludeRace", "max": "MaxTargets", "tsm": "TargetSelectMethod"}


def parse_v8_probe(text):
    """从 v8 探针输出抽 SOR27/GSC69 的运行期投影 → {id: RtCard}。只认 [Z8] 块；不依赖断言瞬时状态。"""
    out = {}
    cur = None; section = None
    for line in text.splitlines():
        m = re.search(r"\[Z8\] ==== (\S+) c=", line)
        if m:
            if cur is not None and "rt" in cur:
                out[cur["id"]] = cur  # 探针把两卡的投影块连续打印，natural flow 段在后 → 新块开头也要收上一块
            cur = {"id": m.group(1), "rows": [], "buffs": [], "crit": [], "dmg": [], "summon": [], "mods": {}, "meta": {}}; section = cur; continue
        if section is None:
            continue
        if "---- natural flow" in line:
            out[cur["id"]] = section; section = None; continue
        s = line.split("[Z8]", 1)[1].strip() if "[Z8]" in line else line.strip()
        m = re.match(r"name=.*? ct=(\d+) isUnit=(\w+)", s)
        if m:
            cur["meta"]["ct"] = int(m.group(1)); cur["meta"]["isUnit"] = m.group(2) == "True"; continue
        m = re.match(r"rtRow\[(\d+)\] (.*)$", s)
        if m:
            kv = dict(_KV.findall(m.group(2)))
            cur["rows"].append({"Ab": int(kv["ab"]), "Lg": int(kv["lg"]), "Trigger": int(kv["trig"]), "TriggerValue": int(kv["tv"]), "Ca": int(kv["ca"]), "Pa": int(kv["pa"])}); continue
        m = re.match(r"rtBuff\[(\d+)\] (.*)$", s)
        if m:
            b = {p: 0 for p in RT_BUFF_FIELDS}; b["IsHandBuff"] = False; b["EnchantmentId"] = ""; b["EnchantmentPathId"] = 0
            body = m.group(2)
            for k, v in re.findall(r"(\w+)=(\S+)", body):
                if k == "ab": b["Ab"] = int(v)
                elif k == "lg": b["Lg"] = int(v)
                elif k == "hand": b["IsHandBuff"] = (v == "True")
                elif k == "type": b["BuffType"] = int(v)
                elif k == "trait": b["Trait"] = int(v)
                elif k == "tv": b["TraitValue"] = int(v)
                elif k == "newRace": b["NewRace"] = int(v)
                elif k in ("m", "r", "a", "h"):
                    ch, vo = v.split("/"); pref = {"m": "MeleeAttack", "r": "RangeAttack", "a": "Armour", "h": "Health"}[k]
                    b[pref + "Change"] = int(ch); b[pref + "ValueOptions"] = int(vo)
                elif k == "cost":
                    c, cvo, rv = v.split("/"); b["CostChange"] = int(c); b["CostValueOptions"] = int(cvo); b["RandomValueChange"] = int(rv)
                elif k == "perm": b["PermanentBuff"] = int(v)
                elif k == "dns": b["DoNotStack"] = int(v)
                elif k == "moc": b["MarkOfChaosType"] = int(v)
                elif k == "dh": b["DaemonHostType"] = int(v)
                elif k == "mut": b["MutationType"] = int(v)
                elif k == "ext":
                    a, bvar = v.split("/"); b["Extrinsic"] = int(a); b["ExtrinsicVariable"] = int(bvar)
                elif k in ("uEoT", "uPTS", "uETS", "uF", "uNA"):
                    b[{"uEoT": "UntilEndOfTurn", "uPTS": "UntilPlayerTurnStart", "uETS": "UntilEnemyTurnStart", "uF": "UntilFollowingPlayerTurnStart", "uNA": "UntilNextAttack"}[k]] = int(v)
                elif k == "ench":
                    pass
            cur["buffs"].append(b); continue
        m = re.match(r"rtCrit\[(\d+)\] (.*)$", s)
        if m:
            c = _blank_crit(); kv = dict(_KV.findall(m.group(2)))
            for k, v in kv.items():
                if k in _RTCRIT_MAP: c[_RTCRIT_MAP[k]] = int(v)
                elif k == "arrays":
                    a, b = v.split("/"); c["_arrays"] = (int(a), int(b))
            cur["crit"].append(c); continue
        m = re.match(r"rtDmg\[(\d+)\] (.*)$", s)
        if m:
            kv = dict(_KV.findall(m.group(2)))
            cur["dmg"].append({"Ab": int(kv["ab"]), "Lg": int(kv["lg"]), "Min": int(kv["min"]), "Max": int(kv["max"]), "ValueOptions": int(kv["vo"]), "Type": int(kv["type"]), "_heal": kv.get("heal") == "True", "_mana": kv.get("mana") == "True"}); continue
        m = re.match(r"rtSummon\[(\d+)\] (.*)$", s)
        if m:
            kv = dict(_KV.findall(m.group(2)))
            cur["summon"].append({"Ab": int(kv["ab"]), "Lg": int(kv["lg"]), "CreateAtPos": 0, "MoveToPos": 0, "SummonAllTargets": 0, "ChooseCardInPlay": 0, "KeepEffects": 0, "ShouldRemoveFromCemetery": 0, "IsForEnemy": 0, "UnitsToSummon": [""] * int(kv["units"]) if int(kv["units"]) >= 0 else None}); continue
        if s.startswith("rt: "):
            m = re.search(r"flags=(\w+)/(\w+)/(\w+)/(\w+) HealSole=(\w+) ManaSole=(\w+) actingVer=(\w+) count=(\d+) lvlVer=(\w+) cnt=(\d+) condVer=(\w+) condCount=(-?\d+) targetCritVer=(\w+) targeted=(\d+)", s)
            if m:
                g = m.groups()
                cur["rt"] = {"HasAbilityDamage": g[0] == "True", "HasAbilityHeal": g[1] == "True", "HasAbilityManaBuff": g[2] == "True", "HasAbilitySummon": g[3] == "True", "HealSolePresent": g[4] != "False", "ManaSolePresent": g[5] != "False", "ActingVersioned": g[6] == "True", "ActingRowCount": int(g[7]), "LevelVersioned": g[8] == "True", "LevelRowCount": int(g[9]), "ConditionsVersioned": g[10] == "True", "ConditionsCount": int(g[11]), "TargetCritVersioned": g[12] == "True", "Targeted": int(g[13])}
            continue
    models = {}
    for cid, s in out.items():
        if "rt" not in s:
            continue
        r = s["rt"]
        crit = []
        for c in s["crit"]:
            n, m_ = c.pop("_arrays", (-1, -1))
            # arrays=-1 → null（探针里 null 长度打印 -1），0 → 空数组
            c["FilterSpecificCardIds"] = None if n < 0 else [""] * n
            c["ExcludeEnchantmentIds"] = None if m_ < 0 else [0] * m_
            crit.append(c)
        dmg = [{"Ab": d["Ab"], "Lg": d["Lg"], "Min": d["Min"], "Max": d["Max"], "ValueOptions": d["ValueOptions"], "Type": d["Type"]} for d in s["dmg"]]
        heal = [{"Ab": 0, "Lg": 0, "Min": 1, "Max": 1, "ValueOptions": 0}] if any(d["_heal"] for d in s["dmg"]) else []
        mana = [{"Ab": 0, "Lg": 0, "ManaAmount": 1, "FriendlyPlayer": 1}] if any(d["_mana"] for d in s["dmg"]) else []
        models[cid] = {"CardType": s["meta"]["ct"], "Targeted": r["Targeted"], "IsUnit": s["meta"]["isUnit"], "TriggerRows": s["rows"], "TargetCritVersioned": r["TargetCritVersioned"], "Criteria": crit, "Buffs": s["buffs"], "Damage": dmg, "Heal": heal, "Mana": mana, "Summon": s["summon"], "HasAbilityDamage": r["HasAbilityDamage"], "HasAbilityHeal": r["HasAbilityHeal"], "HasAbilityManaBuff": r["HasAbilityManaBuff"], "HasAbilitySummon": r["HasAbilitySummon"], "HealSolePresent": r["HealSolePresent"], "ManaSolePresent": r["ManaSolePresent"], "ActingVersioned": r["ActingVersioned"], "ActingRowCount": r["ActingRowCount"], "ActingRow0Present": False, "LevelVersioned": r["LevelVersioned"], "LevelRowCount": r["LevelRowCount"], "LevelRow0Present": False, "ConditionsVersioned": r["ConditionsVersioned"], "ConditionsCount": r["ConditionsCount"], "TargetConditions": [False] * len(s["rows"])}
    return models


def load_v7_models(repo, facts_v7):
    """按 lane facts 的卡片顺序读 rt/<card>.json。"""
    out = {}
    rt_dir = Path(repo) / "_tmp_view/s495_agents/atom_v7/rt"
    for c in facts_v7["entries"]:
        d = json.loads((rt_dir / (c["card"] + ".json")).read_text(encoding="utf-8"))
        out[c["card"]] = norm_v7_dump(d)
    return out


def load_v8_models(repo, probe_name="probe_post_filtered.txt"):
    p = Path(repo) / "_tmp_view/s496_agents/atom_v8" / probe_name
    return parse_v8_probe(p.read_text(encoding="utf-8", errors="replace"))
