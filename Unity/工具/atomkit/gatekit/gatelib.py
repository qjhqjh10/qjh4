# -*- coding: utf-8 -*-
"""gatekit · gatelib.py — lane 政策 DSL 解析 + live truth → canon/行事实导出（纯 Python，只读仓库）。

DSL 一行一条指令（# 注释）：lane / class / cardtype / rows / bind / chosen / pa / expiries / atom / shape / cards。
逐卡事实 **不手写**：由 live cards_truth.json + 规则档案 tools/gt_canon.py（只读）导出，快照锚定在生成时。
🔶 工具/原型（非原版）。
"""
from __future__ import annotations

import importlib.util
import json
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO_DEFAULT = HERE.parents[3]  # gatekit → atomkit → 工具 → Unity → repo
TOOLS_REL = "Unity/资料/完全复刻/判据/原版规则档案/tools/gt_canon.py"
TRUTH_REL = "Unity/MyGame/Assets/RuleEngine/Resources/cards_truth.json"
VERSION = "0.1.0-proto"

UNTIL_FIELDS = ("untilEndOfTurn", "untilPlayerTurnStart", "untilEnemyTurnStart", "untilFollowingPlayerTurnStart", "untilNextAttack")
EXPIRY_BITS = {0: (0, 0, 0, 0, 0), 1: (1, 0, 0, 0, 0), 2: (0, 1, 0, 0, 0)}
# 真值形状字段（DSL shape 的 11 个命名参数）→ truth criteria JSON 字段名
SHAPE_FIELDS = {"ta": "targetsAffected", "friendly": "friendlyUnits", "enemy": "enemyUnits", "hero": "includeHero", "minions": "includeMinions",
                "remnants": "includeRemnants", "self": "includeSelf", "kw": "keywordFilter", "exRace": "excludeRace", "traits": "traitsFilter", "exTrait": "excludeTrait"}
SHAPE_DEFAULTS = {k: 0 for k in SHAPE_FIELDS}
STATS = ("melee", "ranged", "armour", "health")
INC_FIELDS = {"melee": "meleeAttackChange", "ranged": "rangeAttackChange", "armour": "armourChange", "health": "healthChange"}
TRIGGER_KEYWORDS = {130: "penitence", 301: "regiment", 670: "ambush", 715: "ecstasy"}
CLASS_NAMES = {"v7": "GateFactsV7Timed", "v8": "GateFactsV8Unit"}


def load_module(path, name):
    sp = importlib.util.spec_from_file_location(name, str(path))
    m = importlib.util.module_from_spec(sp)
    sp.loader.exec_module(m)
    return m


def load_gt(repo):
    return load_module(Path(repo) / TOOLS_REL, "gatekit_gt_canon")


def load_truth(repo):
    return json.loads((Path(repo) / TRUTH_REL).read_text(encoding="utf-8-sig"))


def truth_index(truth):
    raw = truth["cards"]
    return raw if isinstance(raw, dict) else {c.get("id"): c for c in raw}


def parse_lane(path):
    """解析 .lane 政策文件（不含逐卡事实）。"""
    lane = {"source": str(path), "atoms": [], "shapes": [], "cards": []}
    for ln, raw in enumerate(Path(path).read_text(encoding="utf-8-sig").splitlines(), 1):
        s = raw.strip()
        if not s or s.startswith("#"):
            continue
        parts = s.split()
        key, args = parts[0], parts[1:]
        if key == "lane":
            lane["name"] = args[0]
        elif key == "class":
            lane["cls"] = args[0]
            lane["className"] = CLASS_NAMES.get(args[0], "GateFacts" + args[0].capitalize())
        elif key == "cardtype":
            lane["cardType"] = int(args[0]); lane["kind"] = args[1]; lane["isUnit"] = args[1] == "unit"
        elif key == "rows":
            a, b = args[0].split(".."); lane["rowsMin"] = int(a); lane["rowsMax"] = int(b)
        elif key == "bind":
            lane["keywordBound"] = args[0] == "trigger"
        elif key == "chosen":
            lane["chosenAbility"] = int(args[0])
        elif key == "pa":
            lane["paAllowed"] = [int(x) for x in args if x.lstrip("-").isdigit()]
        elif key == "expiries":
            lane["expiries"] = {}
            for tok in args:
                nm, code = tok.split("="); lane["expiries"][nm] = int(code)
        elif key == "atom":
            lane["atoms"].append(_parse_atom(args, ln))
        elif key == "shape":
            sh = dict(SHAPE_DEFAULTS); sh["name"] = args[0]
            for tok in args[1:]:
                k, v = tok.split("="); sh[k] = int(v)
            lane["shapes"].append(sh)
        elif key == "cards":
            lane["cards"] = args
        else:
            raise ValueError("%s:%d 未知指令 %r" % (path, ln, key))
    for req in ("name", "cls", "className", "cardType", "isUnit", "rowsMin", "rowsMax", "keywordBound", "chosenAbility", "paAllowed", "expiries", "atoms", "shapes", "cards"):
        if req not in lane:
            raise ValueError("%s 缺指令 %s" % (path, req))
    return lane


def _parse_atom(args, ln):
    atom = {"kind": args[0], "traits": [], "numericTrait": 0, "numericMin": 1, "numericMax": 3, "dormant": [], "zero": [], "anyPositive": False}
    for tok in args[1:]:
        if tok == "nonneg":
            continue
        if tok == "anypos":
            atom["anyPositive"] = True
        elif tok.startswith("buffType="):
            atom["buffType"] = int(tok.split("=", 1)[1])
        elif tok.startswith("traits="):
            atom["traits"] = [int(x) for x in tok.split("=", 1)[1].split(",")]
        elif tok.startswith("numeric="):
            m = re.match(r"(\d+):(\d+)\.\.(\d+)$", tok.split("=", 1)[1])
            atom["numericTrait"], atom["numericMin"], atom["numericMax"] = map(int, m.groups())
        elif tok.startswith("dormant="):
            v = tok.split("=", 1)[1]; atom["dormant"] = [] if v == "none" else v.split(",")
        elif tok.startswith("zero="):
            atom["zero"] = tok.split("=", 1)[1].split(",")
        elif tok.startswith("else=") or tok.startswith("stats="):
            continue
        else:
            raise ValueError(".lane 第 %d 行未知 atom 词 %r" % (ln, tok))
    if "buffType" not in atom:
        raise ValueError(".lane 第 %d 行 atom 缺 buffType=" % ln)
    return atom


def match_shape(lane, crit):
    """truth criteria dict → 政策形状下标（全 40 个 truth 整格 = 形状值或 0；两数组空；countCriteria 缺席）。"""
    c = crit or {}
    for arr in ("filterSpecificCards", "excludeEnchantments"):
        if c.get(arr):
            return -1
    if c.get("countCriteria"):
        return -1
    for idx, sh in enumerate(lane["shapes"]):
        ok = True
        for k, v in SHAPE_FIELDS.items():
            if int(c.get(v, 0) or 0) != sh[k]:
                ok = False; break
        if not ok:
            continue
        # 其余 truth 整格必须为 0
        for k, v in c.items():
            if k in ("filterSpecificCards", "excludeEnchantments", "countCriteria") or k in SHAPE_FIELDS.values():
                continue
            if int(v or 0) != 0:
                ok = False; break
        if ok:
            return idx
    return -1


def expiry_code(lane, buff):
    bits = tuple(int(buff.get(k, 0) or 0) for k in UNTIL_FIELDS)
    for code in lane["expiries"].values():
        if EXPIRY_BITS.get(code) == bits:
            return code
    return None


def derive(lane, truth, gtc):
    """对 lane.cards 逐卡导出快照条目（canon ability/logic + targeted/trigger/context + 逐行事实）。"""
    idx = truth_index(truth)
    out = {"lane": lane["name"], "class": lane["cls"], "version": VERSION, "entries": [], "cards": [], "warnings": []}
    seen = {}
    for ordinal, cid in enumerate(lane["cards"]):
        c = idx.get(cid)
        if not isinstance(c, dict):
            raise ValueError("truth 无卡 %s" % cid)
        abils = c.get("abilities") or []
        if len(abils) != 1:
            raise ValueError("%s abilities.len=%d（政策要求恰 1）" % (cid, len(abils)))
        ab = abils[0]; lgs = ab.get("logic") or []
        if not (lane["rowsMin"] <= len(lgs) <= lane["rowsMax"]):
            raise ValueError("%s logic.len=%d 不在政策 %d..%d" % (cid, len(lgs), lane["rowsMin"], lane["rowsMax"]))
        canon_ab = gtc.canon_ability(ab); canons = [gtc.canon_logic(lg) for lg in lgs]
        rows = []
        for li, lg in enumerate(lgs):
            crit = lg.get("targetCriteria") or {}
            shape = match_shape(lane, crit)
            if shape < 0:
                raise ValueError("%s row%d targetCriteria 不命中政策形状: %r" % (cid, li, crit))
            b = lg.get("buff") or {}
            atom = next((a for a in lane["atoms"] if a["buffType"] == int(b.get("buffType", 0) or 0)), None)
            if atom is None:
                raise ValueError("%s row%d buffType=%s 不在政策原子集合" % (cid, li, b.get("buffType")))
            exp = expiry_code(lane, b)
            if exp is None:
                raise ValueError("%s row%d until 位不在政策到期码: %r" % (cid, li, {k: b.get(k) for k in UNTIL_FIELDS if b.get(k)}))
            ca = int(lg.get("chosenAbility", 0) or 0); pa = int(lg.get("playersAffected", 0) or 0)
            if ca != lane["chosenAbility"]:
                raise ValueError("%s row%d chosenAbility=%d≠政策 %d" % (cid, li, ca, lane["chosenAbility"]))
            if pa not in lane["paAllowed"]:
                raise ValueError("%s row%d playersAffected=%d 不在政策白名单 %r" % (cid, li, pa, lane["paAllowed"]))
            if int(c.get("cardType", 0) or 0) != lane["cardType"]:
                raise ValueError("%s cardType=%s≠政策 %d" % (cid, c.get("cardType"), lane["cardType"]))
            inc = {k: int(b.get(f, 0) or 0) for k, f in INC_FIELDS.items()}
            rows.append({"logic_index": li, "canon": canons[li], "kind": atom["kind"], "buffType": atom["buffType"], "ca": ca, "pa": pa,
                         "shape": shape, "shape_name": lane["shapes"][shape]["name"], "melee": inc["melee"], "ranged": inc["ranged"], "armour": inc["armour"], "health": inc["health"],
                         "trait": int(b.get("trait", 0) or 0), "traitValue": int(b.get("traitValue", 0) or 0), "expiry": exp})
        entry = {"ordinal": len(out["entries"]), "card": cid, "name": c.get("name"), "abilityCanon": canon_ab, "logicCanons": canons,
                 "trigger": int(ab.get("trigger", 0) or 0), "abilityContext": int(ab.get("abilityContext", 0) or 0), "targeted": int(c.get("targeted", 0) or 0), "rows": rows}
        key = (canon_ab, tuple(canons))
        if key in seen:
            out["warnings"].append("%s 与 %s canon 形状相同 → 复用同一条目" % (cid, out["entries"][seen[key]]["card"]))
            entry["ordinal"] = seen[key]; entry["_merged_into"] = seen[key]
        else:
            seen[key] = len(out["entries"]); out["entries"].append(entry)
        out["cards"].append(entry)
    return out


def check_canon_key(entry):
    """canon 查表键（供 harness 正向/突变）：ability canon（null→""）+ 逐行 canon 序列。"""
    return {"ability": entry["abilityCanon"] or "", "logic": list(entry["logicCanons"])}
