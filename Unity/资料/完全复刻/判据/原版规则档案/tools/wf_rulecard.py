#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""wf_rulecard.py — D4 复刻 · 原版规则档案（战斗引擎子代理的"规则卡"工具）

只读：cards_truth.json / enchantment_templates.json / cards_engine.json（仅卡面描述）/
      战斗引擎分批台账 ability_rows_v50.tsv / d:/2 枚举签名桩 / d:/2 反编译（仅锚点校验与 find）。
不改产品代码、不改 truth、不改台账。

用法（建议 python -I -X utf8）：
  python -I -X utf8 wf_rulecard.py show UM82
  python -I -X utf8 wf_rulecard.py show "UM82|normal|0|0"     # 也可直接给 row_uid
  python -I -X utf8 wf_rulecard.py decomp ca260
  python -I -X utf8 wf_rulecard.py decomp trigger145
  python -I -X utf8 wf_rulecard.py find "TriggerOtherCardAbility"
  python -I -X utf8 wf_rulecard.py pending --by ca --top 15
  python -I -X utf8 wf_rulecard.py verify

口径（⛔ 不要越界）：
  · L1 机械解码 = 原值 + 枚举名，确定无损；truth 省略的键 = SO 默认 0/false/空。
  · L2 语义锚点 = atlas/anchors.tsv 的人工/子代理实读结论，带 file:line+校验片段；verify 可复验。
  · K04 的 ca→读块表只作"休眠块"提示（已注明 ca260 经会话479 T9 实读订正）；不是语义真值本身。
  · 工具不替原版做决定：待核清单只列风险点，最终以原版反编译/动态为准。
"""
from __future__ import annotations

import argparse
import collections
import csv
import hashlib
import json
import os
import re
import sys
from pathlib import Path

VERSION = "0.7.1"
HERE = Path(__file__).resolve().parent
ARCHIVE = HERE.parent
REPO = ARCHIVE.parents[4]
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))
import gt_canon  # 同目录：GtCanonAbility/GtCanonLogic 的只读对等实现

RES = REPO / "Unity/MyGame/Assets/RuleEngine/Resources"
TRUTH = RES / "cards_truth.json"
TEMPLATES = RES / "enchantment_templates.json"
ENGINE = RES / "cards_engine.json"
LEDGER_DIR = REPO / "Unity/资料/完全复刻/判据/战斗引擎分批台账"
LEDGER = LEDGER_DIR / "ability_rows_v50.tsv"
K04 = REPO / "Unity/资料/卡牌制作_参数手册.md"
ANCHORS = ARCHIVE / "atlas/anchors.tsv"
TEMPLATE_INDEX = ARCHIVE / "atlas/template_path_ids.tsv"
RAW_CARDS = REPO / "Unity/资料/普查产出_1018/allcards_1350/cards_raw.json"
STUBS = Path(os.environ.get("WF_RULE_STUB_DIR", "d:/2/Warpforge_code/Scripts/Assembly-CSharp"))
GHIDRA = Path(os.environ.get("WF_RULE_DECOMP_DIR", "d:/2/tools/decomp_full"))
CLEAN = Path(os.environ.get("WF_RULE_CLEAN_DIR", "d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp"))

NEUTRAL = (None, 0, False, "", [], {})


def die(msg, rc=2):
    sys.stderr.write("wf_rulecard: " + msg + "\n")
    raise SystemExit(rc)


def read_json(path: Path):
    with open(path, "r", encoding="utf-8-sig") as f:
        return json.load(f)


def md5_file(path: Path) -> str:
    h = hashlib.md5()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


# ───────────────────────────── 枚举（原版签名桩，只读） ─────────────────────────────
_ENUMS = None


def enums():
    global _ENUMS
    if _ENUMS is not None:
        return _ENUMS
    out = {}
    if not STUBS.is_dir():
        _ENUMS = out
        return out
    for fn in sorted(os.listdir(STUBS)):
        if not fn.endswith(".cs"):
            continue
        try:
            text = open(STUBS / fn, encoding="utf-8-sig", errors="replace").read()
        except OSError:
            continue
        if "public enum " not in text:
            continue
        for m in re.finditer(r"public enum (\w+)\s*(?::\s*\w+\s*)?\{(.*?)\}", text, re.S):
            name, body = m.group(1), m.group(2)
            if name in out:
                continue
            vals, by = [], {}
            nxt = 0
            for part in body.split(","):
                part = part.strip()
                if not part:
                    continue
                mm = re.match(r"^(\w+)\s*=\s*(-?(?:0x[0-9a-fA-F]+|\d+))", part)
                if mm:
                    n, v = mm.group(1), int(mm.group(2), 0)
                else:
                    mm = re.match(r"^(\w+)", part)
                    if not mm:
                        continue
                    n, v = mm.group(1), nxt
                vals.append((n, v))
                by.setdefault(v, []).append(n)
                nxt = v + 1
            out[name] = {"name": name, "file": fn, "values": vals, "by_value": by}
    _ENUMS = out
    return out


def enum_name(ename: str, val):
    e = enums().get(ename)
    if e is None:
        return "UNKNOWN<enum %s 未在签名桩找到>" % ename
    if isinstance(val, bool) or not isinstance(val, int):
        return "UNKNOWN<%s=%r 非整数>" % (ename, val)
    names = e["by_value"].get(val)
    if not names:
        return "UNKNOWN<%s:%d 枚举桩无此项>" % (ename, val)
    return "/".join(names)


# ───────────────────────────── 顶层数据 ─────────────────────────────
_CACHE = {}


def truth():
    if "truth" not in _CACHE:
        d = read_json(TRUTH)
        _CACHE["truth"] = d
        _CACHE["truth_by_id"] = {c["id"]: c for c in d["cards"]}
    return _CACHE["truth"]


def truth_card(cid):
    truth()
    return _CACHE["truth_by_id"].get(cid)


def engine_by_id():
    if "engine" not in _CACHE:
        d = read_json(ENGINE)
        _CACHE["engine"] = {c["id"]: c for c in d["cards"]}
    return _CACHE["engine"]


def templates():
    if "templates" not in _CACHE:
        d = read_json(TEMPLATES)
        _CACHE["templates"] = d["templates"]
        _CACHE["tpl_by_id"] = {t["id"]: t for t in d["templates"]}
    return _CACHE["templates"]


def tpl_by_id(tid):
    templates()
    return _CACHE["tpl_by_id"].get(tid)


def ledger():
    if "ledger" not in _CACHE:
        with open(LEDGER, "r", encoding="utf-8-sig", newline="") as f:
            _CACHE["ledger"] = list(csv.DictReader(f, delimiter="\t"))
    return _CACHE["ledger"]


def card_label(cid):
    c = truth_card(cid)
    if c:
        return c.get("name") or cid
    e = engine_by_id().get(cid)
    if e:
        return e.get("name") or cid
    t = tpl_by_id(cid)
    if t:
        return t.get("name") or cid
    return cid


def short_label(cid, maxlen=34):
    s = "%s(%s)" % (card_label(cid), cid)
    return s if len(s) <= maxlen else s[: maxlen - 1] + "…"


# ───────────────────────────── 模板 path_id → uniqueId ─────────────────────────────
_PID2ID = None


def pid2id_map():
    global _PID2ID
    if _PID2ID is not None:
        return _PID2ID
    m = {}
    if TEMPLATE_INDEX.is_file():
        with open(TEMPLATE_INDEX, "r", encoding="utf-8-sig", newline="") as f:
            for r in csv.DictReader(f, delimiter="\t"):
                try:
                    m[int(r["path_id"])] = r["id"]
                except (KeyError, ValueError):
                    pass
    else:
        # 退化：直接读 67MB raw（慢但可用）
        try:
            raw = read_json(RAW_CARDS)["cards"]
            ids = {t["id"] for t in templates()}
            for c in raw:
                if c.get("uniqueId") in ids and isinstance(c.get("path_id"), int):
                    m[c["path_id"]] = c["uniqueId"]
        except Exception:
            pass
    _PID2ID = m
    return m


def describe_pid(pid):
    if not isinstance(pid, int):
        return "（非整数 path_id）"
    tid = pid2id_map().get(pid)
    if not tid:
        return "⚠ 无法解析 m_PathID=%s（模板索引缺项）" % pid
    t = tpl_by_id(tid)
    if not t:
        return "⚠ m_PathID %s → %s 不在 enchantment_templates.json" % (pid, tid)
    return "模板 %s「%s」/ %s" % (tid, t.get("name"), t.get("mName"))


# ───────────────────────────── K04：ca → 读哪些块（仅休眠提示） ─────────────────────────────
CA_READS = None
# 会话479 T9 实读订正：ca260 的模板取自 buffEffect.enchantment（不是 summonCriteria）；K04 §三该格为旧推断。
CA_READS_OVERRIDE = {
    260: {"blocks": {"targetCriteria", "multiplier", "buffEffect"}, "note": "会话479 T9 实读订正：模板取自 buffEffect.enchantment；K04 表原写 summonCriteria 不作数"},
}
_K04_TOKENS = {
    "playersAffected": "playersAffected", "targetCriteria": "targetCriteria", "furtherMultiplier": "furtherMultiplier",
    "damageCriteria": "damageCriteria", "healCriteria": "healCriteria", "buffEffect": "buffEffect",
    "summonCriteria": "summonCriteria", "handBuff": "handBuff", "manaBuff": "manaBuff", "multiplier": "multiplier",
}


def ca_reads():
    """从 Unity/资料/卡牌制作_参数手册.md（K04）§三解析 ca→读块。
    返回 {code: {'name','desc','blocks':set|None,'note'}}；blocks=None 表示 K04 无记录/无法判定。"""
    global CA_READS
    if CA_READS is not None:
        return CA_READS
    out = {}
    try:
        text = K04.read_text(encoding="utf-8")
    except OSError:
        CA_READS = out
        return out
    sec = text.split("## 三、", 1)[1].split("## 四、", 1)[0]
    raw = {}
    for line in sec.splitlines():
        if not line.startswith("|"):
            continue
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        if len(cells) < 3 or not re.fullmatch(r"\d+", cells[0]):
            continue
        code = int(cells[0])
        raw[code] = (cells[1].strip("`"), cells[2])

    def blocks_of(desc):
        d = re.sub(r"（[^（）]*）", "", desc)
        if "不读任何块" in d:
            return set()
        if "本条" in d and "其它块" in d:
            return {"*ALL*"}
        got = set()
        for tok in re.findall(r"`(\w+)`", d):
            if tok in _K04_TOKENS:
                got.add(_K04_TOKENS[tok])
        return got

    resolving = set()

    def resolve(code):
        if code in out:
            return out[code]
        if code not in raw or code in resolving:
            return {"name": "", "desc": "", "blocks": None, "note": ""}
        resolving.add(code)
        name, desc = raw[code]
        m = re.match(r"同\s*(\d+)", desc)
        if m:
            ref = resolve(int(m.group(1)))
            b = set(ref["blocks"]) if ref["blocks"] is not None else None
            note = "K04 写「同 %s」" % m.group(1)
        else:
            b = blocks_of(desc)
            note = ""
        if b is not None and code == 50:
            b = {"handBuff"}  # 只读 handBuff（其内部 playersAffected 不是 logic 块）
        out[code] = {"name": name, "desc": desc, "blocks": b, "note": note}
        resolving.discard(code)
        return out[code]

    for c in raw:
        resolve(c)
    for code, ov in CA_READS_OVERRIDE.items():
        if code in out and out[code]["blocks"] is not None:
            out[code] = {"name": out[code]["name"], "desc": out[code]["desc"], "blocks": set(ov["blocks"]), "note": ov["note"]}
    CA_READS = out
    return out


# truth 载荷键 → K04 的块名
TRUTH_KEY_TO_BLOCK = {
    "playersAffected": "playersAffected", "targetCriteria": "targetCriteria", "multiplier": "multiplier",
    "furtherMultiplier": "furtherMultiplier", "damage": "damageCriteria", "heal": "healCriteria",
    "buff": "buffEffect", "handBuff": "handBuff", "manaBuff": "manaBuff", "summon": "summonCriteria",
}


# ───────────────────────────── 解码：criteria / CardEffect / template ─────────────────────────────
CRIT_ENUM = {
    "chosenArmy": "CardArmy", "armyFilter": "ArmyFilterOptions", "keywordFilter": "Keyword",
    "traitsFilter": "DefinedTrait", "conditionsFilter": "UnitConditions", "spellType": "SpellType",
    "attackFilterOption": "StatFilterOptions", "currentHealthFilterOption": "StatFilterOptions",
    "manaCostFilterOption": "StatFilterOptions", "rarityFilterOption": "StatFilterOptions",
    "targetSelectMethod": "TargetSelectMethod",
}
BUFF_ENUM = {
    "buffType": "BuffType", "trait": "DefinedTrait", "newRace": "Keyword", "markOfChaosType": "MarkOfChaosType",
    "daemonHostType": "DaemonhostType", "mutationType": "MutationType",
    "meleeAttackValueOptions": "ChooseValueOptions", "rangeAttackValueOptions": "ChooseValueOptions",
    "armourValueOptions": "ChooseValueOptions", "healthValueOptions": "ChooseValueOptions",
    "costValueOptions": "ChooseValueOptions",
}
CARD_ENUM = {"army": "CardArmy", "cardType": "CardTypeOptions", "spellType": "SpellType", "rarity": "CardRarity", "keyword": "Keyword", "initiative": "Initiative"}
ABILITY_ENUM = {"trigger": "AbilityTrigger", "priority": "ActionPriority", "abilityContext": "AbilityContext"}


def _skip(v, raw):
    if v is None:
        return True
    if isinstance(v, (list, dict, str)):
        return len(v) == 0
    if raw:
        return v in (0, False) or v == -1
    return False


def crit_lines(c, raw=False, indent="    "):
    """把 TargetCriteria（truth 瘦身形 或 模板全形）译成带枚举名的行。"""
    out = []
    if not isinstance(c, dict):
        return out
    ta = c.get("targetsAffected", 0)
    if ta == -1 and raw:
        ta = 0
    suffix = "" if raw or "targetsAffected" in c else "（truth 省略 → SO 默认 0）"
    out.append("%stargetsAffected = %s · %s%s" % (indent, ta, enum_name("TargetsAffected", ta), suffix))
    if ta == 0:
        out.append("%s  ⚠ any(0)：原版字段 Tooltip —— 'Any' disregards all other filters" % indent)
    for k, v in c.items():
        if k == "targetsAffected":
            continue
        if _skip(v, raw):
            continue
        if k in CRIT_ENUM:
            note = ""
            if k == "conditionsFilter" and v == 220:
                note = "  ⚠ 枚举名 dealtKillDmg 误导：原版 MeetsConditionCriteria case220 = EnoughPendingDamageToDie「将死」；配合 excludeCondition=1 是排除将死（不是排除已受伤/曾击杀）"
            out.append("%s%s = %s · %s%s" % (indent, k, v, enum_name(CRIT_ENUM[k], v), note))
        elif k in ("filterSpecificCards", "excludeEnchantments") and isinstance(v, list):
            out.append("%s%s = [%s]" % (indent, k, ", ".join(short_label(str(x)) for x in v)))
        elif isinstance(v, (dict, list)):
            out.append("%s%s = %s" % (indent, k, json.dumps(v, ensure_ascii=False)))
        else:
            out.append("%s%s = %s" % (indent, k, v))
    return out


def _valopt_note(v):
    if v in (0,):
        return "Normal(固定/按基础值)"
    if v == 17:
        return "已证无规则效果（A069：AdjustCardEffect/NewBuffStat 对 17 无分支，返回传入 baseValue；原版残留，⛔ 不是待猜枚举）"
    return enum_name("ChooseValueOptions", v)


# ── v0.5.0：mechanic 锚点的自动关联（会话481 GOF31 工具反馈回填） ──
# anchors.tsv 里 kind=mechanic 的锚点 code 留空；v0.4.0 的 relevant_anchors 对空 code 直接 continue，
# 导致 A040+ 的机制锚点从未在规则卡里自动出现。现在改为按特征显式挂接（只挂真正相关的，避免每张卡倾倒全部 57 条）。
BLIND_TRAIT = 975  # DefinedTrait.blind（原版 HasCurrentTrait 0x3cf）
MECH_BLIND = ("A064", "A065", "A066", "A096", "A097")  # AddEffect case3 时限改写 / OnTurnSetup / 回合末首摘
MECH_OPT17 = ("A069",)                                  # NewBuffStat opt17 无分支
MECH_CA30_FM = ("A052", "A053", "A062", "A068")         # fm=数值系数；逐目标克隆后 AddEffect 入队；AdjustCardEffect
MECH_CA10_DMG = ("A073", "A074", "A075", "A076", "A077")  # opt0 不掷 / DealMultiDamage / 多目标协程 / type 掩码 / GetDeathType
MECH_OPT90 = ("A019", "A038")                           # 随机伤害 opt90：算值返回 min、每目标 GetRandomInt
MECH_CA260 = ("A008", "A010")                           # TriggerOtherCardAbility → OnTriggerEffectInCard → TriggerAbilities
MECH_FOLLOW = ("A040", "A041", "A042", "A043", "A044")  # ca320/325 → AddFollowAfterResolution(ActionType58) 入队→出队→FollowUpResolutionPlayed
# 会话482 新增锚点（GSC45 ca100/ca50 族 A098–A105；GOF97 Rally ca130/stun 族 A106–A115）同样按特征自动挂接
MECH_CA100 = ("A100", "A101", "A102", "A104", "A105")  # GetCardToSummon随机1 / ResolveCreateHandCard造牌广播 / 入手+CardCreated / AddCardNotDrawn满手入墓 / SetupCardInHand补给
MECH_CA50_HAND = ("A103", "A105")                      # PlayerHand.AddHandEffect / SetupCardInHand后进手牌补给
MECH_CA130_STUN = ("A107", "A108", "A109", "A110", "A111", "A112", "A113")  # AddStun入队/Stun闸/回合开始置位/回合末摘/OnCardPlayedWithTarget/TriggerAbilities/TriggerAbility
MECH_TA110_ADJ = ("A114", "A115")                      # MinionManager.GetAdjacentUnits(clean) / BattleManager.GetAdjacentUnits(clean)


def _autolink(codes, *ids):
    for i in ids:
        codes.add(("mech", i))


def buff_lines(b, raw=False, indent="    "):
    """CardEffect（truth 的 buff / handBuff.cardEffect，或模板 abilityBuffs 的 raw 行）。"""
    out = []
    if not isinstance(b, dict):
        return out
    has_trait = bool(b.get("trait"))
    for k, v in b.items():
        if k in ("at", "ab", "lg", "enchantmentPathId"):
            continue
        if k == "enchantment":
            if isinstance(v, dict):
                pid = v.get("m_PathID")
                if pid:
                    out.append("%senchantment = %s" % (indent, describe_pid(pid)))
            continue
        if k == "enchantmentId":
            if v:
                t = tpl_by_id(v)
                out.append("%senchantmentId = %s「%s」" % (indent, v, t.get("name") if t else "⚠未找到模板"))
            continue
        if k == "traitValue":
            if raw and not (v or has_trait):
                continue
            out.append("%straitValue = %s" % (indent, v))
            continue
        if _skip(v, raw):
            continue
        if k in BUFF_ENUM:
            if BUFF_ENUM[k] == "ChooseValueOptions":
                # v0.5.0：数值选项统一走 _valopt_note（opt17 已证无效果→不再渲染成 UNKNOWN 待猜）
                out.append("%s%s = %s · %s" % (indent, k, v, _valopt_note(v)))
            else:
                out.append("%s%s = %s · %s" % (indent, k, v, enum_name(BUFF_ENUM[k], v)))
        elif k in ("effectName", "effectText"):
            out.append('%s%s = "%s"' % (indent, k, v))
        else:
            out.append("%s%s = %s" % (indent, k, v))
    return out


def _bool_flags(m, mapping, indent="    "):
    out = []
    for k, label in mapping.items():
        if m.get(k):
            out.append("%s%s （%s）" % (indent, k, label))
    return out


MANA_FLAGS = {
    "friendlyPlayer": "己方玩家", "enemyPlayer": "敌方玩家", "createMana": "createMana 新建法力", "refillMana": "refillMana 回满/补满",
    "untilEndOfTurn": "直到回合末", "psychicMana": "灵能法力", "plasmaMana": "等离子法力", "spiritStoneMana": "灵魂石",
    "faithMana": "信仰", "questPoints": "任务点",
}
SUMMON_FLAGS = {"summonAllTargets": "召唤全部目标", "chooseCardInPlay": "chooseCardInPlay", "keepEffects": "保留效果",
                "shouldRemoveFromCemetery": "从墓地移除", "isForEnemy": "为敌方召唤"}


def template_decode(t, indent="  "):
    out = []
    p = indent
    zh = (" / " + t["nameZh"]) if t.get("nameZh") else ""
    out.append("%s模板 id=%s · name=%s%s · mName=%s" % (p, t.get("id"), t.get("name"), zh, t.get("mName")))
    out.append("%s  cardType=%s · %s ｜ spellType=%s · %s ｜ mana=%s psychic=%s plasma=%s ｜ targeted=%s whileInPlayAnim=%s" % (
        p, t.get("cardType"), enum_name("CardTypeOptions", t.get("cardType", 0)),
        t.get("spellType"), enum_name("SpellType", t.get("spellType", 0)),
        t.get("manaCost"), t.get("psychicCost"), t.get("plasmaCost"), t.get("targeted"), t.get("whileInPlayAnim")))
    if t.get("cardTraits"):
        out.append("%s  cardTraits=%s" % (p, t.get("cardTraits")))
    tc = truth_card(t.get("id"))
    tabs = (tc or {}).get("abilities") or []
    if tabs:
        out.append("%s  truth canon（GtCanonAbility/GtCanonLogic，live truth 卡 %s；可直接作 owner 形状闸快照串）:" % (p, t.get("id")))
        for ai, ta in enumerate(tabs):
            ac = gt_canon.canon_ability(ta)
            out.append("%s    canon.ability[%d] = %s" % (p, ai, ("(null)" if ac is None else ac)))
            for li, tl in enumerate(ta.get("logic") or []):
                lc = gt_canon.canon_logic(tl)
                out.append("%s    canon.logic[%d] = %s" % (p, li, ("(null)" if lc is None else lc)))
    owners = t.get("owners") or []
    if owners:
        parts = []
        for o in owners:
            parts.append("%s[%s] buffType=%s·%s trigger=%s·%s inPool=%s" % (
                o.get("id"), card_label(o.get("id")), o.get("buffType"), enum_name("BuffType", o.get("buffType", 0)),
                o.get("trigger"), enum_name("AbilityTrigger", o.get("trigger", 0)), o.get("inPool")))
        out.append("%s  owners（谁挂它）: %s；" % (p, " ｜ ".join(parts)))
    for ai, a in enumerate(t.get("abilities") or []):
        tg = a.get("trigger", -1)
        out.append("%s  ability[%d] trigger=%s · %s ｜ triggerValue=%s" % (p, ai, tg, enum_name("AbilityTrigger", tg), a.get("triggerValue", 0)))
        _tab = tabs[ai] if ai < len(tabs) else None
        _bc = (_tab or {}).get("boardCriteria")
        if isinstance(_bc, dict) and _bc:
            out.append("%s    ⚠ boardCriteria（模板 ability 级第三道闸）：enchantment_templates.json 不导出该对象，只在 truth 模板卡；运行期 CardDef 不带此闸，B115 也不查它 ⇒ owner 必须从 truth 快照校验并自行预检。" % p)
            for _bk, _bv in _bc.items():
                if _bk == "countCriteria" and isinstance(_bv, dict):
                    _cmax = _bv.get("maxTargets", 0)
                    out.append("%s      countCriteria（BoardAnalysis 用它调 GetTargets(checkMaxTargets=1) 做计数）:" % p)
                    out.extend(crit_lines(_bv, raw=True, indent=p + "        "))
                    if _cmax:
                        out.append("%s      ⚠⚠ countCriteria.maxTargets=%s > 0：预检 GetTargets(...,checkMaxTargets=1) 本身会随机裁剪并消耗随机数——合法池 N>maxTargets 时按 maxTargets 循环逐次 GetRandomInt 取（本处 maxTargets=1 ⇒ N>1 恰先掷1次并丢弃，仅使 count=1；N=1 不掷；N=0 被闸挡）。RNG 断言必须计入这次预检骰！" % (p, _cmax))
                elif _bk == "triggerIf":
                    out.append("%s      triggerIf = %s · %s（StatFilterOptions：1 EqualTo、2 EqualOrHigher 即 count≥referenceValue、3 EqualOrLower 即 count≤referenceValue；BoardAnalysis.MeetsCriteria）" % (p, _bv, enum_name("StatFilterOptions", _bv)))
                elif _bk == "countOptions":
                    out.append("%s      countOptions = %s · %s（0 AllTargets；10 EnemiesMinusAllies）" % (p, _bv, enum_name("CountOptions", _bv)))
                elif _bk == "playerTurn":
                    out.append("%s      playerTurn = %s · %s" % (p, _bv, enum_name("PlayersAffected", _bv)))
                else:
                    out.append("%s      %s = %s" % (p, _bk, _bv))
        for li, l in enumerate(a.get("logic") or []):
            ca, pa, ta, fm = l.get("ca"), l.get("pa"), l.get("ta"), l.get("fm")
            out.append("%s    logic[%d] ca=%s · %s ｜ pa=%s · %s ｜ ta=%s · %s ｜ fm=%s（-1=模板未导出/缺省）" % (
                p, li, ca, enum_name("AbilityEffect", ca), pa, enum_name("PlayersAffected", pa), ta, enum_name("TargetsAffected", ta), fm))
            _tl = ((_tab or {}).get("logic") or [])
            if ca == 15 and li < len(_tl) and isinstance((_tl[li] or {}).get("buff"), dict) and (_tl[li]["buff"] or {}):
                out.append("%s      ⚠ ca15 doDamageAndDestroySelf 的 buff 块（常见为指向模板自己的 enchantment）是数据残留/不消费：⛔ 不要额外挂附魔或再加 buff；其 effect 是固定伤害→自我摧毁（B115 RunDoDamageRowOfEnchantment(destroySelf:true) 已支持；但 B115 不查上面的 boardCriteria）。" % p)
            crit = l.get("criteria")
            if isinstance(crit, dict):
                out.append("%s      criteria:" % p)
                out.extend(crit_lines(crit, raw=True, indent=p + "        "))
            cond, ex, mult = l.get("cond", 0), l.get("ex", 0), l.get("mult", 0)
            if cond not in (0, -1, None):
                cn = ""
                if cond == 220:
                    cn = "  ⚠ 枚举名 dealtKillDmg 误导：实为 EnoughPendingDamageToDie「将死」（锚点 A035–A037）；excludeCondition=1 ⇒ 只排除将死，不是排除已受伤/曾击杀"
                out.append("%s      conditionsFilter(cond) = %s · %s%s" % (p, cond, enum_name("UnitConditions", cond), cn))
            if ex not in (0, -1, None):
                out.append("%s      excludeCondition(ex) = %s" % (p, ex))
            if mult not in (0, -1, None):
                out.append("%s      multiplier.targetsAffected(mult) = %s · %s" % (p, mult, enum_name("TargetsAffected", mult)))
            d = l.get("damage") or {}
            if any(d.get(k) not in (0, -1, None) for k in ("min", "max", "opt", "type")):
                out.append("%s      damage: min=%s max=%s type=%s · %s opt=%s · %s" % (
                    p, d.get("min"), d.get("max"), d.get("type"), enum_name("DamageType", d.get("type", 0)), d.get("opt"), _valopt_note(d.get("opt"))))
            h = l.get("heal") or {}
            if any(h.get(k) not in (0, -1, None) for k in ("min", "max", "opt")):
                out.append("%s      heal: min=%s max=%s opt=%s · %s" % (p, h.get("min"), h.get("max"), h.get("opt"), _valopt_note(h.get("opt"))))
            m = l.get("mana") or {}
            if m.get("amount") not in (0, -1, None) or any(m.get(k) for k in MANA_FLAGS):
                fl = [k for k in MANA_FLAGS if m.get(k)]
                out.append("%s      manaBuff: manaAmount=%s flags=%s" % (p, m.get("amount"), ",".join("%s(%s)" % (k, MANA_FLAGS[k]) for k in fl) or "无"))
            s = l.get("summon") or {}
            if (s.get("ids") or []) or any(s.get(k) not in (0, -1, None) for k in ("cap", "mv", "all", "choose", "keep", "cem", "enemy")):
                ids = s.get("ids")
                idtxt = "（ids 缺失/None）" if ids is None else "[" + ", ".join(short_label(str(x)) for x in ids) + "]"
                out.append("%s      summon: unitsToSummon=%s cap(createAtPos)=%s·%s mv(moveToPos)=%s·%s flags=%s" % (
                    p, idtxt, s.get("cap"), enum_name("PositionOption", max(0, s.get("cap", 0))), s.get("mv"), enum_name("PositionOption", max(0, s.get("mv", 0))),
                    ",".join("%s=%s" % (k, s.get(k)) for k in ("all", "choose", "keep", "cem", "enemy") if s.get(k) not in (0, -1, None)) or "无"))
    ab = t.get("abilityBuffs") or []
    if ab:
        out.append("%s  abilityBuffs（模板逐 (ab,lg) 的 CardEffect 载荷；只列非零）:" % p)
        for b in ab:
            toks = buff_lines(b, raw=True, indent=p + "    ")
            if toks:
                out.append("%s    at=%s ab=%s lg=%s:" % (p, b.get("at"), b.get("ab"), b.get("lg")))
                out.extend(toks)
    if t.get("permanentBuffs"):
        out.append("%s  permanentBuffs: %s" % (p, json.dumps(t.get("permanentBuffs"), ensure_ascii=False)[:300]))
    return out


def collect_template_codes(t, codes):
    for a in t.get("abilities") or []:
        tg = a.get("trigger", -1)
        if tg not in (-1, None):
            codes.add(("trigger", tg))
        for l in a.get("logic") or []:
            for k, kind in (("ca", "ca"), ("ta", "ta"), ("pa", "playersAffected"), ("mult", "ta")):
                v = l.get(k)
                if isinstance(v, int) and v not in (-1,):
                    codes.add((kind, v))
            for k in ("cond",):
                if isinstance(l.get(k), int) and l.get(k) not in (-1, 0):
                    codes.add(("condition", l.get(k)))
            d = l.get("damage") or {}
            if d.get("type") not in (0, -1, None):
                codes.add(("damageType", d.get("type")))
            if d.get("opt") not in (0, -1, None):
                codes.add(("valueOptions", d.get("opt")))
            h = l.get("heal") or {}
            if h.get("opt") not in (0, -1, None):
                codes.add(("valueOptions", h.get("opt")))
    for b in t.get("abilityBuffs") or []:
        if b.get("buffType"):
            codes.add(("buffType", b.get("buffType")))
        for k in ("trait", "newRace", "markOfChaosType", "daemonHostType", "mutationType"):
            if b.get(k):
                codes.add((k, b.get(k)))
        if b.get("trait") == BLIND_TRAIT:
            _autolink(codes, *MECH_BLIND)
        for k in ("meleeAttackValueOptions", "rangeAttackValueOptions", "armourValueOptions", "healthValueOptions", "costValueOptions"):
            if b.get(k) == 17:
                _autolink(codes, *MECH_OPT17)
            elif b.get(k) == 90:
                _autolink(codes, *MECH_OPT90)
    for o in t.get("owners") or []:
        if o.get("trigger"):
            codes.add(("trigger", o.get("trigger")))


# ───────────────────────────── 规则卡渲染 ─────────────────────────────
def truth_slice(card, ctx, ai, li):
    if ctx == "normal":
        abils = card.get("abilities") or []
        if ai < 0 or ai >= len(abils):
            return None, None
        ab = abils[ai]
    elif ctx == "active":
        ab = card.get("activeAbility")
        if not isinstance(ab, dict):
            return None, None
    elif ctx == "alt":
        ab = card.get("alternativeAbility")
        if not isinstance(ab, dict):
            return None, None
    else:
        return None, None
    logic = ab.get("logic") or []
    if li < 0 or li >= len(logic):
        return ab, None
    return ab, logic[li]


def _ability_meta_lines(ab, raw=False, indent="  "):
    out = []
    for k, v in ab.items():
        if k in ("logic", "abilities"):
            continue
        if k in ABILITY_ENUM:
            out.append("%s%s = %s · %s" % (indent, k, v, enum_name(ABILITY_ENUM[k], v)))
        elif k in ("targetCriteria", "actingCardCriteria") and isinstance(v, dict):
            out.append("%s%s（ability 级；与 logic 级 criteria 分开读）:" % (indent, k))
            out.extend(crit_lines(v, raw=raw, indent=indent + "    "))
        elif k == "boardCriteria" and isinstance(v, dict):
            out.append("%sboardCriteria（局面条件闸）:" % indent)
            for bk, bv in v.items():
                if bk == "countCriteria" and isinstance(bv, dict):
                    out.append("%s    countCriteria:" % indent)
                    out.extend(crit_lines(bv, raw=raw, indent=indent + "        "))
                elif bk == "playerTurn":
                    out.append("%s    playerTurn = %s · %s" % (indent, bv, enum_name("PlayersAffected", bv)))
                elif bk == "triggerIf":
                    out.append("%s    triggerIf = %s · %s" % (indent, bv, enum_name("StatFilterOptions", bv)))
                elif bk == "countOptions":
                    out.append("%s    countOptions = %s · %s" % (indent, bv, enum_name("CountOptions", bv)))
                else:
                    out.append("%s    %s = %s" % (indent, bk, bv))
        elif k == "multiCountCriteria" and isinstance(v, dict):
            out.append("%smultiCountCriteria（多段计数；TruthAbilityGate 现对其 Unsupported）:" % indent)
            out.extend(crit_lines(v, raw=raw, indent=indent + "    "))
        elif isinstance(v, (dict, list)):
            out.append("%s%s = %s" % (indent, k, json.dumps(v, ensure_ascii=False)))
        else:
            out.append("%s%s = %s" % (indent, k, v))
    return out


def render_truth_logic(l, codes, indent="    "):
    """返回 (lines, flags)。l = truth 的 logic 对象（瘦身形，只含非默认键）。"""
    out, flags = [], []
    ca = l.get("chosenAbility")
    codes.add(("ca", ca))
    # v0.5.0：按 ca 家族自动挂接机制锚点（见 _autolink 定义处）
    if ca == 260:
        _autolink(codes, *MECH_CA260)
    if ca in (320, 325):
        _autolink(codes, *MECH_FOLLOW)
    if ca == 325:
        _autolink(codes, "A057")  # GetRefCard = previousAbilityTargets[0]
    if ca == 238:
        _autolink(codes, "A063")  # AddScriptedForceAttack → ActionType67 入队
    if ca == 15:
        _autolink(codes, "A082", "A083", "A084", "A085", "A086", "A087")  # doDamageAndDestroySelf 动作75 全链
    if ca == 100:
        _autolink(codes, *MECH_CA100)
    if ca == 50:
        _autolink(codes, *MECH_CA50_HAND)
    if ca == 130:
        _autolink(codes, *MECH_CA130_STUN)
    out.append("%schosenAbility = %s · %s" % (indent, ca, enum_name("AbilityEffect", ca)))
    reads = ca_reads().get(ca)
    if reads and reads.get("blocks") is not None:
        b = reads["blocks"]
        btxt = "全部载荷块（跟进本条自己）" if "*ALL*" in b else ", ".join(sorted(b)) or "不读任何块"
        out.append("%s  K04 §三 读块（参考）: %s%s" % (indent, btxt, ("；" + reads["note"]) if reads.get("note") else ""))
    if "playersAffected" in l:
        v = l["playersAffected"]
        out.append("%splayersAffected = %s · %s" % (indent, v, enum_name("PlayersAffected", v)))
    if "targetCriteria" in l:
        out.append("%stargetCriteria（logic 级，选谁）:" % indent)
        tc = l["targetCriteria"]
        out.extend(crit_lines(tc, indent=indent + "    "))
        if tc.get("targetsAffected", 0):
            codes.add(("ta", tc.get("targetsAffected", 0)))
            if tc.get("targetsAffected") == 110:
                _autolink(codes, *MECH_TA110_ADJ)
        if tc.get("conditionsFilter"):
            codes.add(("condition", tc.get("conditionsFilter")))
    if "multiplier" in l:
        out.append("%smultiplier（动态倍率来源：按满足该 criteria 的数量乘/循环）:" % indent)
        mc = l["multiplier"]
        out.extend(crit_lines(mc, indent=indent + "    "))
        if mc.get("targetsAffected", 0):
            codes.add(("ta", mc.get("targetsAffected", 0)))
    if "furtherMultiplier" in l:
        if ca in (30, 31):
            # 会话481 工具反馈#2：A052/A053/A068 实读——ca30/31 的 local_178 只作 AdjustCardEffect 的 multiplierFactor 数值系数，不增施放次数
            out.append("%sfurtherMultiplier = %s（ca%s：只作 AdjustCardEffect 的 multiplierFactor 数值系数传入，不增施放次数/轮数；每目标一份效果仍按 possibleTargets 遍历一次。锚点 A052/A053/A068）" % (indent, l["furtherMultiplier"], ca))
            _autolink(codes, *MECH_CA30_FM)
        else:
            out.append("%sfurtherMultiplier = %s（次数/倍率再乘；具体是否作次数随 ca，见锚点）" % (indent, l["furtherMultiplier"]))
    if "chanceOfHappening" in l:
        out.append("%schanceOfHappening = %s（0/100 都是必中；1..99 才掷骰）" % (indent, l["chanceOfHappening"]))

    if "damage" in l:
        d = l["damage"]
        dt, opt = d.get("damageType", 0), d.get("valueOptions", 0)
        codes.add(("damageType", dt))
        if ca == 10:
            _autolink(codes, *MECH_CA10_DMG)
            if dt:
                _autolink(codes, "A088")
        if opt == 90:
            _autolink(codes, *MECH_OPT90)
        if opt:
            codes.add(("valueOptions", opt))
        out.append("%sdamage: minDamage=%s maxDamage=%s damageType=%s · %s valueOptions=%s · %s" % (
            indent, d.get("minDamage"), d.get("maxDamage"), dt, enum_name("DamageType", dt), opt, _valopt_note(opt)))
    if "heal" in l:
        h = l["heal"]
        opt = h.get("valueOptions", 0)
        if opt:
            codes.add(("valueOptions", opt))
        out.append("%sheal: minValue=%s maxValue=%s valueOptions=%s · %s" % (indent, h.get("minValue"), h.get("maxValue"), opt, _valopt_note(opt)))
    if "buff" in l:
        b = l["buff"]
        out.append("%sbuff（CardEffect）:" % indent)
        for k, v in b.items():
            if k == "buffType":
                codes.add(("buffType", v))
            elif k in ("trait", "newRace", "markOfChaosType", "daemonHostType", "mutationType") and v:
                codes.add((k, v))
            elif k.endswith("ValueOptions") and v:
                codes.add(("valueOptions", v))
        out.extend(buff_lines(b, raw=False, indent=indent + "    "))
        if isinstance(b.get("enchantment"), dict) and b["enchantment"].get("m_PathID"):
            tid = pid2id_map().get(b["enchantment"].get("m_PathID"))
            if tid and tpl_by_id(tid):
                collect_template_codes(tpl_by_id(tid), codes)
    if "handBuff" in l:
        hb = l["handBuff"]
        out.append("%shandBuff（HandEffect）:" % indent)
        for k, v in hb.items():
            if k == "cardEffect" and isinstance(v, dict):
                out.append("%s    cardEffect（CardEffect）:" % indent)
                out.extend(buff_lines(v, raw=False, indent=indent + "        "))
            elif k == "playersAffected":
                out.append("%s    playersAffected = %s · %s" % (indent, v, enum_name("PlayersAffected", v)))
            elif k == "targetCriteria" and isinstance(v, dict):
                out.append("%s    targetCriteria:" % indent)
                out.extend(crit_lines(v, indent=indent + "        "))
            else:
                out.append("%s    %s = %s" % (indent, k, v))
    if "manaBuff" in l:
        m = l["manaBuff"]
        out.append("%smanaBuff（ManaBuff）:" % indent)
        out.append("%s    manaAmount = %s" % (indent, m.get("manaAmount")))
        for k, v in m.items():
            if k == "manaAmount" or not v:
                continue
            out.append("%s    %s （%s）" % (indent, k, MANA_FLAGS.get(k, "")))
    if "summon" in l:
        s = l["summon"]
        out.append("%ssummon（SummonCriteria）:" % indent)
        for k, v in s.items():
            if k == "unitsToSummon" and isinstance(v, list):
                if not v:
                    out.append("%s    unitsToSummon = []（空表）" % indent)
                for i, uid in enumerate(v):
                    out.append("%s    unitsToSummon[%d] = %s" % (indent, i, short_label(str(uid), 60)))
            elif k in ("unitsToSummon_null", "unitsToSummon_unresolved"):
                out.append("%s    ⚠ %s = %s（引用槽为空/未解析，⛔ 不猜）" % (indent, k, v))
            elif k in ("createAtPos", "moveToPos"):
                try:
                    nm = enum_name("PositionOption", int(v))
                except Exception:
                    nm = "?"
                out.append("%s    %s = %s · %s" % (indent, k, v, nm))
            elif k in SUMMON_FLAGS:
                out.append("%s    %s （%s）" % (indent, k, SUMMON_FLAGS[k]))
            else:
                out.append("%s    %s = %s" % (indent, k, v))
    # 未知键
    known = {"chosenAbility", "playersAffected", "targetCriteria", "multiplier", "furtherMultiplier", "chanceOfHappening",
             "damage", "heal", "buff", "handBuff", "manaBuff", "summon"}
    for k in l:
        if k not in known:
            out.append("%s⚠ 未解码键 %s = %s" % (indent, k, json.dumps(l[k], ensure_ascii=False)))
            flags.append("未解码键 %s（需人工看原值）" % k)

    # ── 休眠块提示（K04） ──
    if reads and reads.get("blocks") is not None:
        b = reads["blocks"]
        dormant = []
        for k in l:
            if k in ("chosenAbility", "chanceOfHappening"):
                continue
            if k == "furtherMultiplier" and ca in (30, 31):
                continue  # 已在上方按 A052/A053/A068 标注为数值系数，不误报为「K04 称 ca30 不读 fm」的休眠脏数据
            blk = TRUTH_KEY_TO_BLOCK.get(k)
            if blk is None:
                continue
            if "*ALL*" not in b and blk not in b:
                dormant.append("%s(%s)" % (k, blk))
        if dormant:
            flags.append("⚠ K04 §三 称 ca%d 不读这些非默认块：%s —— 可能是原版脏数据；是否生效以锚点/动态为准，⛔ 不要当有效载荷实现" % (ca, "、".join(dormant)))
    # ── 待核清单（机械抽取） ──
    if "chanceOfHappening" in l and 0 < l["chanceOfHappening"] < 100:
        flags.append("RNG：chanceOfHappening=%s，每次要掷骰（0/100 必中）" % l["chanceOfHappening"])
    if "multiplier" in l:
        flags.append("动态倍率：multiplier 非空（按满足目标的计数作为倍率/次数；mult 语义随 ca）")
    if "furtherMultiplier" in l and l["furtherMultiplier"] not in (0, 1):
        flags.append("倍率/循环：furtherMultiplier=%s" % l["furtherMultiplier"])
    if "damage" in l:
        d = l["damage"]
        if d.get("valueOptions"):
            flags.append("伤害数值动态：valueOptions=%s · %s" % (d.get("valueOptions"), _valopt_note(d.get("valueOptions"))))
        if d.get("minDamage") != d.get("maxDamage"):
            flags.append("伤害区间/随机：min=%s max=%s（逐目标或整体掷骰以原版该 ca 支为准）" % (d.get("minDamage"), d.get("maxDamage")))
        if d.get("damageType"):
            flags.append("伤害类型非普通：damageType=%s · %s（死因/结算差异见原版 GetAdjustedDamage/DealMultiDamage）" % (d.get("damageType"), enum_name("DamageType", d.get("damageType"))))
        if d.get("minDamage") == 0 and d.get("maxDamage") == 0 and not d.get("valueOptions"):
            flags.append("伤害 min=max=0 且 valueOptions=0（字面零伤；原版是否仍挂附带效果/仍算命中要看该 ca 支）")
    if "heal" in l:
        h = l["heal"]
        if h.get("valueOptions"):
            flags.append("治疗数值动态：valueOptions=%s · %s" % (h.get("valueOptions"), _valopt_note(h.get("valueOptions"))))
        if h.get("minValue") != h.get("maxValue"):
            flags.append("治疗区间/随机：min=%s max=%s" % (h.get("minValue"), h.get("maxValue")))
    if "buff" in l:
        b = l["buff"]
        if isinstance(b.get("enchantment"), dict) or b.get("buffType") in (12, 15, 16):
            if "buffType" in b:
                flags.append("引用附魔模板：buffType=%s·%s → 见下方模板展开；原版是挂载还是立即触发由 ca/模板决定" % (b.get("buffType"), enum_name("BuffType", b.get("buffType", 0))))
            else:
                flags.append("引用附魔模板：truth 的 buff 只落了 enchantment（buffType 省略 → SO 默认 0 none）→ 见下方模板展开；是挂载还是立即触发由 ca/原版决定")
        for k in ("meleeAttackValueOptions", "rangeAttackValueOptions", "armourValueOptions", "healthValueOptions", "costValueOptions"):
            if b.get(k):
                if b.get(k) == 17:
                    # 会话481 工具反馈#5：A068/A069 已证 opt17 无规则效果（NewBuffStat 无分支返回 base），不再列成 UNKNOWN 待猜
                    flags.append("buff 数值选项 %s=17：已证无规则效果（A069：AdjustCardEffect/NewBuffStat 对 17 无分支，返回基础值不增不减；原版残留，⛔ 不要据此给治疗/加血，也不是待猜枚举）" % k)
                    _autolink(codes, *MECH_OPT17)
                else:
                    if b.get(k) == 90:
                        _autolink(codes, *MECH_OPT90)
                    flags.append("buff 数值动态：%s=%s · %s" % (k, b.get(k), _valopt_note(b.get(k))))
        if isinstance(b.get("trait"), int) and b.get("trait") == BLIND_TRAIT:
            # 会话481 工具反馈#3/#4：blind 的到期口径 + A096/A097 自动挂到 blind 行
            flags.append("blind 特性(975)口径：AddEffect case3 会强制改写时限位（A064–A066）；到期照原版——施放方挂上后，持盲单位本方回合开始只置 BlindedAtStartOfTurn(+0x56) 仍盲，到持盲方自己回合末 OnTurnEnd +0x56 支 RemoveActiveEffect(0x3cf)+RemoveTrait(0x3cf) 首摘（A096/A097；L0a GOF31_A_twoveh 旁证），早于施放方下回合开始。⛔ 不是拖到施放方 BeginTurn 才撤")
            _autolink(codes, *MECH_BLIND)
        durs = [k for k in ("untilEndOfTurn", "untilPlayerTurnStart", "untilEnemyTurnStart", "untilFollowingPlayerTurnStart", "untilNextAttack") if b.get(k)]
        if durs:
            extra = "（到期时点须照原版；blind 见下条）" if b.get("trait") == BLIND_TRAIT else "（到期时点须照原版）"
            flags.append("限时 buff：%s%s" % (",".join(durs), extra))
        for k in ("extrinsic", "extrinsicVariable", "permanentBuff", "doNotStack", "secretBuff", "questBuff", "usedEnchantment"):
            if b.get(k):
                flags.append("buff 特殊标志 %s=1" % k)
        if b.get("markOfChaosType"):
            flags.append("buff markOfChaosType=%s · %s" % (b.get("markOfChaosType"), enum_name("MarkOfChaosType", b.get("markOfChaosType"))))
    if "summon" in l:
        s = l["summon"]
        us = s.get("unitsToSummon")
        if isinstance(us, list) and len(us) > 1:
            flags.append("召唤随机：unitsToSummon 有 %d 个候选（原版 Tooltip：>1 时随机取一）" % len(us))
        for k in ("summonAllTargets", "isForEnemy", "chooseCardInPlay", "shouldRemoveFromCemetery", "keepEffects"):
            if s.get(k):
                flags.append("召唤特殊标志 %s=1" % k)
        if s.get("unitsToSummon_null") or s.get("unitsToSummon_unresolved"):
            flags.append("召唤引用有 null/unresolved 槽")
    if "handBuff" in l:
        flags.append("手牌 buff（HandEffect）：playersAffected/targetCriteria 决定作用手牌，数值在 cardEffect")
    if "manaBuff" in l:
        m = l["manaBuff"]
        fl = [k for k in MANA_FLAGS if m.get(k)]
        if m.get("createMana") or m.get("refillMana") or any(k in fl for k in ("untilEndOfTurn", "psychicMana", "plasmaMana", "spiritStoneMana", "faithMana", "questPoints")):
            flags.append("资源特殊：manaBuff=%s" % ",".join(fl))
    # 目标筛选里值得单列的
    tc = l.get("targetCriteria") or {}
    if isinstance(tc, dict):
        if tc.get("selectFromChooseResolution"):
            flags.append("目标池收窄：selectFromChooseResolution=1（由已选卡 raw 收窄并清空，见 GetTargets 尾段）")
        if tc.get("filterSpecificCards"):
            flags.append("目标白名单：filterSpecificCards 非空")
        if tc.get("conditionsFilter") or tc.get("excludeCondition"):
            cw = ""
            if tc.get("conditionsFilter") == 220:
                cw = "（⚠ dealtKillDmg 枚举名误导：实为将死 EnoughPendingDamageToDie；excludeCondition=1 ⇒ 只排除将死）"
            flags.append("目标条件筛选：conditionsFilter=%s · %s excludeCondition=%s%s" % (tc.get("conditionsFilter"), enum_name("UnitConditions", tc.get("conditionsFilter", 0)), tc.get("excludeCondition"), cw))
        if tc.get("targetSelectMethod"):
            flags.append("目标选取方式：targetSelectMethod=%s · %s" % (tc.get("targetSelectMethod"), enum_name("TargetSelectMethod", tc.get("targetSelectMethod"))))
    # UNKNOWN 枚举
    for ln in out:
        for m in re.findall(r"UNKNOWN<[^>]+>", ln):
            if m not in flags:
                flags.append("枚举未识别：%s（⛔ 不猜语义，查枚举桩/提 issue）" % m)
    return out, flags


def ability_flags(ab, ctx):
    flags = []
    if ctx == "normal":
        if isinstance(ab.get("targetCriteria"), dict):
            flags.append("ability 级 targetCriteria（候选闸）存在：与 logic 级 targetCriteria 分开，先过闸才进 logic")
        if isinstance(ab.get("actingCardCriteria"), dict):
            flags.append("actingCardCriteria 存在：acting 卡资格闸（this/acting/target 归属按 trigger 原版语义）")
        if isinstance(ab.get("boardCriteria"), dict):
            flags.append("boardCriteria 存在：局面条件闸（triggerIf/countCriteria/referenceValue/playerTurn）")
        if isinstance(ab.get("multiCountCriteria"), dict):
            flags.append("multiCountCriteria 存在：TruthAbilityGate 现一律 Unsupported；多段计数需另证")
        if ab.get("randomAbilityChoice"):
            flags.append("randomAbilityChoice=1：同 ability 多 logic 随机选（RNG）")
        if "triggerValue" in ab:
            flags.append("triggerValue=%s：阈值/次数等随 trigger 语义（如 600/605 为付费档，不是通用倍率）" % ab.get("triggerValue"))
        if "priority" in ab:
            flags.append("priority=%s · %s（触发优先级/入队时机）" % (ab.get("priority"), enum_name("ActionPriority", ab.get("priority"))))
    return flags


def _ability_active_note(ab, ctx):
    out = []
    if ctx == "active":
        out.append("  ctx=active：这是主动能力（卡面 activeAbility）；费用字段是主动能力的费用，不是出牌费用。")
    elif ctx == "alt":
        out.append("  ctx=alt：这是替代行动（alternativeAbility）。")
    return out


def relevant_anchors(codes):
    rows = load_anchors()
    hit = []
    for a in rows:
        if a.get("kind") == "mechanic":
            # v0.5.0：mechanic 锚点 code 留空，旧版 int() 抛错直接 continue ⇒ A040+ 永不出现。
            # 现按特征显式挂接（("mech", anchor_id) in codes），只列与本卡相关的机制锚点。
            if ("mech", a.get("anchor_id")) in codes:
                hit.append(a)
            continue
        try:
            code = int(a.get("code") or "")
        except ValueError:
            continue
        if (a.get("kind"), code) in codes:
            hit.append(a)
    return hit


def anchor_block(a):
    src = SOURCES.get(a.get("source", ""), GHIDRA)
    return "  [%s] %s:%s-%s  %s\n      结论：%s" % (a.get("source"), a.get("file"), a.get("line_start"), a.get("line_end"),
                                                   a.get("check_token", ""), a.get("conclusion", ""))


def render_card(card, rows, only_uid=None):
    """生成一张卡（或单行）的完整规则卡 Markdown 文本。"""
    cid = card["id"]
    eng = engine_by_id().get(cid, {})
    L = []
    zh = eng.get("nameZh") or ""
    L.append("# 规则卡 · %s · %s%s" % (cid, card.get("name"), (" / " + zh) if zh else ""))
    L.append("")
    _m = md5_file(Path(__file__).resolve())
    try:
        _cm = md5_file(HERE / "gt_canon.py")
    except OSError:
        _cm = "?"
    L.append("> 生成物（wf_rulecard.py v%s · md5 %s · gt_canon.py md5 %s）。L1=truth 原值+枚举名；L2=锚点实读；待核清单只是提示，不是结论。" % (VERSION, _m, _cm))
    L.append("")
    L.append("## 0. 卡面（只作人读；规则以 truth 为准）")
    L.append("")
    meta = []
    for k in ("army", "cardType", "spellType", "rarity", "keyword", "initiative"):
        if k in card:
            meta.append("%s=%s·%s" % (k, card.get(k), enum_name(CARD_ENUM[k], card.get(k))))
    L.append("- " + " ｜ ".join(meta))
    L.append("- 费用 manaCost=%s ｜ melee=%s range=%s health=%s armour=%s ｜ maxTargets=%s targeted=%s useOverDraw=%s hasActiveAbility=%s hasAlternativeAbility=%s" % (
        card.get("manaCost"), card.get("melee"), card.get("range"), card.get("health"), card.get("armour"),
        card.get("maxTargets"), card.get("targeted"), card.get("useOverDraw"), card.get("hasActiveAbility"), card.get("hasAlternativeAbility")))
    if eng.get("desc"):
        L.append("- EN: %s" % eng.get("desc"))
    if eng.get("descZh"):
        L.append("- ZH: %s" % eng.get("descZh"))
    if card.get("cardTraits"):
        tr = ", ".join("%s(%s=%s)" % (t.get("name"), enum_name("DefinedTrait", t.get("_trait", 0)), t.get("_traitValue")) for t in card.get("cardTraits") or [])
        L.append("- cardTraits: %s" % tr)
    L.append("")
    L.append("### truth abilities 全览（整卡形状；含空占位/未在台账单列的 ability；原生 trait 如 Stomp/Codex 属静态层，不一定是 logic 行）")
    L.append("")
    _abl = card.get("abilities") or []
    for _i, _a in enumerate(_abl):
        _can = gt_canon.canon_ability(_a) or "(null)"
        _lgs = _a.get("logic") or []
        if not _lgs:
            _d = "⚠ 无 logic（空占位/无效果树；不要凭空造行）"
        else:
            _d = "; ".join("logic[%d] ca=%s·%s" % (_j, _x.get("chosenAbility"), enum_name("AbilityEffect", _x.get("chosenAbility"))) for _j, _x in enumerate(_lgs))
        L.append("- `abilities[%d]` trigger=%s·%s ｜ canon=`%s` ｜ %s" % (_i, _a.get("trigger"), enum_name("AbilityTrigger", _a.get("trigger", 0)), _can, _d))
    for _k, _label in (("activeAbility", "activeAbility"), ("alternativeAbility", "alternativeAbility")):
        _a = card.get(_k)
        if isinstance(_a, dict):
            _lgs = _a.get("logic") or []
            _d = "; ".join("logic[%d] ca=%s·%s" % (_j, _x.get("chosenAbility"), enum_name("AbilityEffect", _x.get("chosenAbility"))) for _j, _x in enumerate(_lgs)) or "无 logic"
            L.append("- `%s`（非 normal AbilityDto，canon 规则不同）｜ %s" % (_label, _d))
    if not _abl and "activeAbility" not in card and "alternativeAbility" not in card:
        L.append("- （truth 无 abilities/active/alternative 节点）")
    L.append("")
    codes = set()
    tpl_ids = []
    shown_rows = []
    for r in rows:
        if only_uid and r["row_uid"] != only_uid:
            continue
        shown_rows.append(r)
        parts = r["row_uid"].split("|")
        if len(parts) != 4:
            L.append("⚠ 账本 row_uid 非四段：%s" % r["row_uid"])
            continue
        rid, ctx, ai, li = parts[0], parts[1], int(parts[2]), int(parts[3])
        ab, lg = truth_slice(card, ctx, ai, li)
        L.append("## 行 %s" % r["row_uid"])
        L.append("")
        L.append("- 账本：batch=`%s` ｜ row_status=**%s** ｜ current_owner=`%s` ｜ owner=`%s` ｜ updated_at=%s" % (
            r.get("batch_id", ""), r.get("row_status", ""), r.get("current_owner", ""), r.get("owner", ""), r.get("updated_at", "")))
        if r.get("run_notes"):
            L.append("- run_notes（账本原文）：%s" % str(r.get("run_notes")).replace("\r", " ").replace("\n", " "))
        if ab is None or lg is None:
            L.append("- ⚠ truth 中找不到该 (ctx, abilityIndex, logicIndex) 切片 —— 不猜。")
            L.append("")
            continue
        if ctx == "normal":
            loc = "%s.abilities[%d].logic[%d]" % (cid, ai, li)
        else:
            loc = "%s.%s.logic[%d]" % (cid, "activeAbility" if ctx == "active" else "alternativeAbility", li)
        L.append("- truth 定位：`cards_truth.json` → cards[id=`%s`] → `%s`（ctx=%s abilityIndex=%s logicIndex=%s）" % (rid, loc, ctx, ai, li))
        L.append("")
        if isinstance(ab.get("trigger"), int):
            codes.add(("trigger", ab["trigger"]))
        L.append("### 能力头（ability 级）")
        L.append("")
        L.append("```text")
        for ln in _ability_active_note(ab, ctx):
            L.append(ln)
        L.extend(_ability_meta_lines(ab, raw=False, indent="  "))
        L.append("  logic 条数 = %d（本行是 logic[%d]）" % (len(ab.get("logic") or []), li))
        if ctx == "normal":
            ac = gt_canon.canon_ability(ab)
            L.append("  canon.ability[%d] = %s   ← GtCanonAbility（truth DTO 非零字段规范串；可作 owner 形状闸快照）" % (ai, ("(null)" if ac is None else ac)))
            for ci, cl in enumerate(ab.get("logic") or []):
                lc = gt_canon.canon_logic(cl)
                L.append("  canon.logic[%d] = %s" % (ci, ("(null)" if lc is None else lc)))
        L.append("```")
        if ctx == "normal":
            L.append("")
            L.append("### 本行 logic[%d]（L1 解码）" % li)
            L.append("")
            L.append("```text")
            lines, flags = render_truth_logic(lg, codes)
            L.extend(lines)
            L.append("```")
            af = ability_flags(ab, ctx)
        else:
            L.append("")
            L.append("### 本行 logic[%d]（L1 解码）" % li)
            L.append("")
            L.append("```text")
            lines, flags = render_truth_logic(lg, codes)
            L.extend(lines)
            L.append("```")
            af = ability_flags(ab, ctx)
        # 同 ability 其它 logic 索引（提醒整卡/整 ability 形状）
        others = ab.get("logic") or []
        if len(others) > 1:
            L.append("")
            L.append("> 同一 ability 还有其它 logic（共 %d 条）：%s。整副形状/多行顺序按原版 abilityLogic 顺序结算。" % (
                len(others), ", ".join("logic[%d] ca=%s(%s)" % (i, x.get("chosenAbility"), enum_name("AbilityEffect", x.get("chosenAbility"))) for i, x in enumerate(others))))
        allflags = af + flags
        if allflags:
            L.append("")
            L.append("### 待核清单（机械抽取，⛔ 不是缺陷清单；逐条按原版锚点/动态裁决）")
            L.append("")
            for f in allflags:
                L.append("- [ ] %s" % f)
        # 模板引用（本行）
        refs = []
        for k in ("buff",):
            b = lg.get(k)
            if isinstance(b, dict) and isinstance(b.get("enchantment"), dict) and b["enchantment"].get("m_PathID"):
                refs.append(b["enchantment"]["m_PathID"])
        hb = lg.get("handBuff")
        if isinstance(hb, dict) and isinstance(hb.get("cardEffect"), dict):
            ce = hb["cardEffect"]
            if isinstance(ce.get("enchantment"), dict) and ce["enchantment"].get("m_PathID"):
                refs.append(ce["enchantment"]["m_PathID"])
        for pid in refs:
            tid = pid2id_map().get(pid)
            if tid and tpl_by_id(tid) and tid not in tpl_ids:
                tpl_ids.append(tid)
        L.append("")

    if tpl_ids:
        L.append("## 附魔模板展开（本卡引用的模板，L1/L2）")
        L.append("")
        for tid in tpl_ids:
            L.append("### 模板 %s「%s」（mName=%s）" % (tid, tpl_by_id(tid).get("name"), tpl_by_id(tid).get("mName")))
            L.append("")
            L.append("```text")
            L.extend(template_decode(tpl_by_id(tid)))
            L.append("```")
            L.append("")
        L.append("> 模板语义不是看字段就完：它由原版模板执行器/对应 owner 按 trigger+ca 解释；引用它的外层 ca 是「挂载」还是「立即触发」以原版为准。")
        L.append("> ⚠ 外层同形 ≠ 可复用 owner：必看四要素——模板 cardType（T9 战术模板 20 / UM82 单位模板 0）、模板 trigger、模板 ca（T9 ca10 ≠ SAU52 ca15）、有无模板 ability 级 boardCriteria；不同形状必须另立表/新 owner。")
        L.append("")

    hits = relevant_anchors(codes)
    L.append("## 反编译锚点（atlas/anchors.tsv；用 `wf_rulecard.py verify` 复验）")
    L.append("")
    if hits:
        L.append("```text")
        for a in hits:
            L.append(anchor_block(a))
        L.append("```")
    else:
        L.append("- 暂无已登记锚点命中。用 `wf_rulecard.py find <原版方法名/枚举名>` 在 clean C# 工程定位，再把实读结论登记进 atlas（不要贴整段反编译，只记 file:line+结论）。")
    L.append("")
    L.append("## 溯源")
    L.append("")
    L.append("- truth：`Unity/MyGame/Assets/RuleEngine/Resources/cards_truth.json`（md5 %s，%d 卡）" % (md5_file(TRUTH), len(truth()["cards"])))
    L.append("- 模板：`enchantment_templates.json`（%d 个）；模板 path_id→uniqueId 索引 `atlas/template_path_ids.tsv`" % len(templates()))
    L.append("- 台账：`ability_rows_v50.tsv`（md5 %s）" % md5_file(LEDGER))
    L.append("- 枚举名：`d:/2/Warpforge_code/Scripts/Assembly-CSharp/*.cs` 签名桩")
    L.append("- 反编译：Ghidra 伪 C `d:/2/tools/decomp_full/<类>__<方法>.c`；可读 C# `d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/<类>.cs`（部分方法体为空壳，以实际为准）")
    L.append("")
    return "\n".join(L)


# ───────────────────────────── 锚点 / 查找 ─────────────────────────────
SOURCES = {"ghidra": GHIDRA, "clean": CLEAN}


def load_anchors():
    if "anchors" not in _CACHE:
        rows = []
        if ANCHORS.is_file():
            with open(ANCHORS, "r", encoding="utf-8-sig", newline="") as f:
                rows = list(csv.DictReader(f, delimiter="\t"))
        _CACHE["anchors"] = rows
    return _CACHE["anchors"]


def verify_anchors(verbose=True):
    rows = load_anchors()
    ok = bad = 0
    for a in rows:
        src = SOURCES.get(a.get("source", ""), GHIDRA)
        p = src / a.get("file", "")
        errs = []
        if not p.is_file():
            errs.append("文件不存在")
        else:
            try:
                lines = p.read_text(encoding="utf-8-sig", errors="replace").splitlines()
                s, e = int(a["line_start"]), int(a["line_end"])
                if s < 1 or e < s or e > len(lines):
                    errs.append("行范围越界(文件%d行)" % len(lines))
                else:
                    chunk = "\n".join(lines[s - 1:e])
                    if a.get("check_token", "") not in chunk:
                        errs.append("校验片段不在该行范围")
            except Exception as ex:
                errs.append("读取/解析失败:%r" % ex)
        if errs:
            bad += 1
            if verbose:
                print("FAIL %s [%s] %s:%s-%s  %s" % (a.get("anchor_id"), a.get("source"), a.get("file"), a.get("line_start"), a.get("line_end"), "；".join(errs)))
        else:
            ok += 1
            if verbose:
                print("ok   %s [%s] %s:%s-%s kind=%s code=%s" % (a.get("anchor_id"), a.get("source"), a.get("file"), a.get("line_start"), a.get("line_end"), a.get("kind"), a.get("code")))
    return ok, bad


def cmd_decomp(args):
    q = (args.query or "").strip()
    rows = load_anchors()
    m = re.match(r"^(ca|trigger|buffType|ta|condition|cond|mechanic)?\s*[:#]?\s*(\d+)$", q, re.I)
    hits = []
    if re.match(r"^A\d{3}$", q, re.I):
        # v0.5.0：按锚点编号直查（如 decomp A096 / decomp A097 --show）
        hits = [a for a in rows if (a.get("anchor_id") or "").upper() == q.upper()]
    elif q.lower() == "mechanic":
        hits = [a for a in rows if a.get("kind") == "mechanic"]
    if m and not hits:
        kind = (m.group(1) or "").lower()
        if kind == "cond":
            kind = "condition"
        code = int(m.group(2))
        for a in rows:
            try:
                if int(a.get("code") or "") == code and (not kind or a.get("kind") == kind or kind == "mechanic"):
                    hits.append(a)
            except ValueError:
                pass
    if not hits:
        ql = q.lower()
        for a in rows:
            hay = " ".join([a.get("kind", ""), a.get("code", ""), a.get("enum_name", ""), a.get("topic", ""), a.get("conclusion", ""), a.get("check_token", "")]).lower()
            if ql and ql in hay:
                hits.append(a)
    if hits:
        print("锚点命中 %d 条（source: ghidra=decomp_full 伪C；clean=cpp2il 可读C#）" % len(hits))
        seen = set()
        for a in hits:
            key = (a.get("source"), a.get("file"), a.get("line_start"), a.get("line_end"), a.get("conclusion"))
            if key in seen:
                continue
            seen.add(key)
            print("- [%s#%s] %s [%s] %s:%s-%s (%s)" % (a.get("kind"), a.get("code"), a.get("enum_name") or "", a.get("source"), a.get("file"), a.get("line_start"), a.get("line_end"), a.get("topic") or ""))
            print("    片段: %s" % a.get("check_token"))
            print("    结论: %s" % a.get("conclusion"))
            if args.show:
                src = SOURCES.get(a.get("source", ""), GHIDRA)
                try:
                    lines = (src / a["file"]).read_text(encoding="utf-8-sig", errors="replace").splitlines()
                    s, e = int(a["line_start"]), int(a["line_end"])
                    print("    ── %s:%d-%d ──" % (a["file"], s, e))
                    for i in range(s - 1, min(e, len(lines))):
                        print("    %5d│ %s" % (i + 1, lines[i][:200]))
                except Exception as ex:
                    print("    (无法显示片段: %r)" % ex)
        return 0
    # 没命中锚点：给符号/枚举线索
    print("锚点表未登记「%s」。" % q)
    for en, e in enums().items():
        for n, v in e["values"]:
            if q.lower() in n.lower():
                print("  枚举线索: %s.%s = %s (%s)" % (en, n, v, e["file"]))
                break
    cands = []
    if GHIDRA.is_dir() and re.match(r"^[A-Za-z_][A-Za-z0-9_.]*$", q):
        key = q.split(".")[-1].lower()
        cands = sorted([x.name for x in GHIDRA.iterdir() if x.is_file() and key in x.name.lower()])[:12]
    if cands:
        print("Ghidra 同名候选（可用 `src <文件名> 起 止` 只读查看原文）：" + ", ".join(cands))
    print("下一步：用 `wf_rulecard.py find \"%s\"` 在 clean C# 工程定位方法/分支（或 `src`/直接读 d:/2/tools/decomp_full 对应 .c），实读后把结论登记到 atlas/anchors.tsv。" % q)
    return 1


def cmd_src(args):
    """只读打印反编译片段：src <file> <start> <end> [--clean]。默认 Ghidra decomp_full。"""
    root = CLEAN if args.clean else GHIDRA
    p = root / args.file
    if not p.is_file():
        cands = sorted([x.name for x in root.iterdir() if x.is_file() and args.file.lower() in x.name.lower()])[:15]
        print("文件不存在: %s" % p)
        if cands:
            print("候选: " + ", ".join(cands))
        return 1
    lines = p.read_text(encoding="utf-8-sig", errors="replace").splitlines()
    s = max(1, args.start); e = min(len(lines), args.end if args.end else s + 30)
    print("%s:%d-%d（共 %d 行，%s）" % (p.name, s, e, len(lines), "clean C#" if args.clean else "Ghidra 伪C"))
    for i in range(s - 1, e):
        print("%5d│ %s" % (i + 1, lines[i][:240]))
    return 0


def cmd_find(args):
    pat = args.text
    root = CLEAN if not args.ghidra else GHIDRA
    if not root.is_dir():
        die("目录不存在: %s" % root)
    rx = None
    if args.regex:
        try:
            rx = re.compile(pat)
        except re.error as ex:
            die("正则无效: %s" % ex)
    hits = 0
    files = sorted([p for p in root.iterdir() if p.is_file() and p.suffix in (".cs", ".c")]) if not args.file else [root / args.file]
    for p in files:
        try:
            text = p.read_text(encoding="utf-8-sig", errors="replace")
            lines = text.splitlines()
            tag = ""
            if root == CLEAN:
                # 仅提示文件形态；是否空壳以目标方法实际体为准（手册：第一权威仍 Ghidra）
                stubs = text.count("throw null;")
                if stubs >= 3:
                    tag += " [文件含 throw null 空壳×%d]" % stubs
            for i, line in enumerate(lines, 1):
                if (rx.search(line) if rx else pat in line):
                    ltag = tag + (" [该行含原始指针形态]" if root == CLEAN and "(byte*)" in line else "")
                    print("%s:%d:%s %s" % (p.name, i, ltag, line.strip()[:220]))
                    hits += 1
                    if hits >= args.max:
                        print("…（已截断，共显示 %d 条；用 --max 调整或加 --file）" % hits)
                        return 0
        except OSError:
            continue
    print("命中 %d 条（根=%s）；clean C# 文件部分方法体可能为空壳/损坏，第一权威是 Ghidra（decomp_full），用 `src` 看原文片段。" % (hits, root))
    return 0 if hits else 1


def coarse_shape_key(r):
    """粗形状指纹（仅用于 pending --by shape 找同构簇候选；不是 owner 严格闸/canonical 串）。"""
    parts = str(r.get("row_uid", "")).split("|")
    ab = lg = None
    if len(parts) == 4:
        try:
            ab, lg = truth_slice(truth_card(parts[0]), parts[1], int(parts[2]), int(parts[3]))
        except Exception:
            ab = lg = None
    if ab is None or lg is None:
        return "trigger=%s ca=%s (truth切片缺)" % (r.get("trigger") or "空", r.get("ca") or "")
    tg = ab.get("trigger", "空(主动)")
    ca = lg.get("chosenAbility")
    tc = lg.get("targetCriteria") or {}
    ta = tc.get("targetsAffected", 0)
    b = lg.get("buff") or {}
    bt = b.get("buffType", 0)
    durs = [k for k in ("untilEndOfTurn", "untilPlayerTurnStart", "untilEnemyTurnStart", "untilFollowingPlayerTurnStart", "untilNextAttack") if b.get(k)]
    dur = "+".join(durs) if durs else ("perm" if bt else "-")
    flags = []
    if tc.get("maxTargets", 0): flags.append("max%s" % tc.get("maxTargets"))
    if lg.get("furtherMultiplier") not in (0, None): flags.append("fm%s" % lg.get("furtherMultiplier"))
    if lg.get("multiplier"): flags.append("mult")
    if lg.get("chanceOfHappening"): flags.append("chance%s" % lg.get("chanceOfHappening"))
    if tc.get("friendlyUnits") or tc.get("enemyUnits"): flags.append(("F" if tc.get("friendlyUnits") else "") + ("E" if tc.get("enemyUnits") else ""))
    if tc.get("includeHero"): flags.append("hero")
    if tc.get("includeMinions"): flags.append("minions")
    if tc.get("includeSelf"): flags.append("self")
    if tc.get("includeRemnants"): flags.append("remnants")
    if tc.get("keywordFilter"): flags.append("kw%s" % tc.get("keywordFilter"))
    if tc.get("traitsFilter"): flags.append("tr%s" % tc.get("traitsFilter"))
    if tc.get("conditionsFilter"): flags.append("cond%s" % tc.get("conditionsFilter"))
    if tc.get("excludeCondition"): flags.append("exCond")
    if tc.get("filterSpecificCards"): flags.append("cardFilter")
    if tc.get("selectFromChooseResolution"): flags.append("chooseRes")
    if lg.get("summon"): flags.append("summon")
    if lg.get("handBuff"): flags.append("handBuff")
    if lg.get("manaBuff"): flags.append("manaBuff")
    if lg.get("heal"): flags.append("heal")
    return "trig%s ca%s(%s) ta%s buff%s dur=%s [%s]" % (tg, ca, enum_name("AbilityEffect", ca), ta, bt, dur, " ".join(flags) or "-")


# 会话485 v0.7.0：pending --by canon / family —— 按**完整 canon**（GtCanonAbility/GtCanonLogic 对等实现，
# 全部 public 实例字段，不止粗指纹那几个）聚类。canon=逐字相同；family=把「数值幅度」字段归一成 # 后的同形骨架
# （枚举/选择器/时限/开关保持原值，所以不会把不同语义的动作混成一族）。只读 truth/台账。
_FAMILY_MAGNITUDE_FIELDS = (
    "minDamage", "maxDamage", "minValue", "maxValue", "meleeAttackChange", "rangeAttackChange", "armourChange",
    "healthChange", "costChange", "randomValueChange", "manaAmount", "furtherMultiplier", "traitValue", "maxTargets",
)
_FAMILY_NUM_RE = re.compile(r"\b(" + "|".join(_FAMILY_MAGNITUDE_FIELDS) + r")=\d+")


def full_canon_parts(r):
    """返回 (trig, ability canon, logic canon, card_type)；切片缺失返回 None。canon 口径 = gt_canon（与 owner 快照同算法）。"""
    parts = str(r.get("row_uid", "")).split("|")
    if len(parts) != 4:
        return None
    try:
        card = truth_card(parts[0])
        if not card:
            return None
        ab, lg = truth_slice(card, parts[1], int(parts[2]), int(parts[3]))
    except Exception:
        return None
    if ab is None or lg is None:
        return None
    # trig 用台账的 trigger 列（空=战术正文/主动能力；"0"=ThisCardPlayed）——truth canon 对 0 省略，单看 canon 分不开这两种入口。
    return (str(r.get("trigger") if r.get("trigger") is not None else ""), gt_canon.canon_ability(ab) or "", gt_canon.canon_logic(lg) or "", card.get("cardType", ""))


def family_skeleton_key(trig, ab, lg):
    s = "trig[%s] ab[%s] lg[%s]" % (trig, ab, lg)
    return _FAMILY_NUM_RE.sub(lambda m: m.group(1) + "=#", s)


def cmd_pending(args):
    rows = ledger()
    status_filter = args.status
    sel = [r for r in rows if (r.get("row_status") or "").startswith(status_filter)]
    counter = collections.Counter()
    members = collections.defaultdict(list) if getattr(args, "uids", False) else None
    for r in sel:
        if args.by in ("canon", "family"):
            got = full_canon_parts(r)
            if got is None:
                key = "(truth切片缺) " + str(r.get("row_uid", ""))
            else:
                trig, ab, lg, _ct = got
                key = ("trig[%s] ab[%s] lg[%s]" % (trig, ab, lg)) if args.by == "canon" else family_skeleton_key(trig, ab, lg)
            if members is not None:
                members[key].append(str(r.get("row_uid", "")))
        elif args.by == "ca":
            key = "%s · %s" % (r.get("ca"), r.get("ca_name"))
        elif args.by == "trigger":
            key = "%s · %s" % (r.get("trigger") or "(空/主动能力)", r.get("trigger_name") or "")
        elif args.by == "batch":
            key = r.get("batch_id", "")
        elif args.by == "pair":
            key = "trigger=%s(%s) → ca=%s(%s)" % (r.get("trigger") or "空", r.get("trigger_name") or "", r.get("ca"), r.get("ca_name"))
        elif args.by == "shape":
            key = coarse_shape_key(r)
        else:
            key = r.get("ca_name", "")
        counter[key] += 1
    print("台账 %d 行；筛选 row_status 以「%s」开头 → %d 行；按 %s 聚合（Top %d）：" % (len(rows), status_filter, len(sel), args.by, args.top))
    if args.by in ("canon", "family"):
        ge2 = sum(1 for v in counter.values() if v >= 2)
        ge5 = sum(1 for v in counter.values() if v >= 5)
        print("（%s：distinct=%d；≥2 行的簇=%d；≥5 行的簇=%d）" % (args.by, len(counter), ge2, ge5))
    for k, v in counter.most_common(args.top):
        print("  %5d  %s" % (v, k))
        if members is not None:
            print("        rows: " + ", ".join(members[k][:16]) + (" …(+%d)" % (len(members[k]) - 16) if len(members[k]) > 16 else ""))
    return 0



# ─────────────────────────────────────────────────────────────────────────────
# 会话485 v0.7.0 · scaffold：从 live truth 生成「新 owner 脚手架」草稿（优化建议①）
#   · 只生成机械件：truth 审计快照（完整 canon）/ 整卡形状闸调用（OwnerTruthGate.CanonExact）/
#     OwnerAuditKit 计数与漂移记账 / ForTest 口 / 断言报告器骨架。
#   · ⛔ 不生成语义：运行期投影闸、原版锚点、入口挂接、执行体一律留 TODO(owner)，由施工者按规则卡 + 反编译实读手写。
#   · 产物要人工审阅后才入正本；未实现执行体前 TryExecute… 返回 false（不认领、不触计数）。
# ─────────────────────────────────────────────────────────────────────────────
def _cs_str(s):
    return '"' + (s or "").replace("\\", "\\\\").replace('"', '\\"') + '"'


def _pascal(name):
    parts = re.split(r"[^0-9A-Za-z]+", name or "")
    out = "".join(x[:1].upper() + x[1:] for x in parts if x)
    if not out:
        out = "Owner"
    if out[0].isdigit():
        out = "O" + out
    return out


def render_owner_scaffold(card_id, owner):
    card = truth_card(card_id)
    if not card:
        die("scaffold：truth 里找不到卡 %s" % card_id)
    abils = card.get("abilities") or []
    if not abils:
        die("scaffold：%s 没有普通 abilities（active-only 卡暂不支持脚手架）" % card_id)
    rows = []
    for ai, ab in enumerate(abils):
        ac = gt_canon.canon_ability(ab) or ""
        logic = ab.get("logic") or []
        if not logic:
            rows.append("                // ability[%d] 无 logic 行（live canon 仍须相等）" % ai)
        for li, lg in enumerate(logic):
            lc = gt_canon.canon_logic(lg) or ""
            rows.append("                new OwnerTruthRowSpec(%d, %d, %s, %s)," % (ai, li, _cs_str(ac), _cs_str(lc)))
    P = _pascal(owner)
    tag = "B485" + P
    lines = []
    A = lines.append
    A("// StructuredAbility_%s.cs — 会话485 · wf_rulecard.py v0.7.0 scaffold 生成草稿（优化建议①）" % P)
    A("//")
    A("// 卡：%s · %s（cardType=%s）" % (card_id, card.get("name", "?"), card.get("cardType", "?")))
    A("// ── 已由脚手架生成（机械件）──────────────────────────────────────────────────────────────")
    A("//   · 整卡 truth canon 审计快照（gt_canon 对等算法；等价于规则卡 show 的 canon 行）")
    A("//   · TryGetStructured%sPlan：白名单 id + OwnerTruthGate.CanonExact 整卡逐字闸（漂移 ⇒ kit.Drift ⇒ 回落）" % P)
    A("//   · OwnerAuditKit 命名计数 / 漂移拒绝计数 / 同类漂移只告警一次 / Reset / ForTest 口")
    A("// ── 施工者必须手写（TODO(owner)，脚手架不猜）────────────────────────────────────────────")
    A("//   · 运行期投影闸（CardDef.triggerAbilityIndices / abilityTargetCriteria / abilityDamage / …逐格核）")
    A("//   · 原版反编译实读结论（语义/顺序/随机/边界）与规则动作执行体（复用 Hurt/HealUnit/TargetCriteriaEval 等唯一原语）")
    A("//   · 唯一入口挂接（由主对话/整合者按批次决定）+ 真行为 Editor 断言（正例/负例/边界/运行期 DRIFT/旧路回归）")
    A("// ⛔ 在 TODO 全部完成前 TryExecuteStructured%s 恒返回 false（不认领、不触计数）。" % P)
    A("using System;")
    A("using System.Collections.Generic;")
    A("")
    A("namespace RuleEngine")
    A("{")
    A("    public static partial class RuleCore")
    A("    {")
    A("        internal const string %sTag = \"%s\";" % (P, tag))
    A("        internal const string %sCardId = %s;" % (P, _cs_str(card_id)))
    A("")
    A("        sealed class Structured%sRow" % P)
    A("        {")
    A("            public string CardId, Name;")
    A("            public OwnerTruthRowSpec[] Truth;")
    A("        }")
    A("")
    A("        sealed class Structured%sPlan" % P)
    A("        {")
    A("            public Structured%sRow Row;" % P)
    A("            public CardAbilitiesTruth.CardDto Truth;")
    A("            public string CardId;")
    A("        }")
    A("")
    A("        // 审计快照：live truth 实读经 GtCanonAbility/GtCanonLogic（与规则卡 canon 行同源；wf_rulecard.py scaffold 生成）。")
    A("        static readonly Structured%sRow[] _structured%sRows =" % (P, P))
    A("        {")
    A("            new Structured%sRow" % P)
    A("            {")
    A("                CardId = %sCardId, Name = %s," % (P, _cs_str(card.get("name", ""))))
    A("                Truth = new OwnerTruthRowSpec[]")
    A("                {")
    for r in rows:
        A(r)
    A("                },")
    A("            },")
    A("        };")
    A("")
    A("        static readonly OwnerAuditKit _%sKit = new OwnerAuditKit(%sTag, %sCardId, \"executions\", \"applied\", \"declined\");" % (P[:1].lower() + P[1:], P, P))
    A("")
    A("        /// <summary>诊断读数：执行体被调用并完成的次数（只增；Reset 仅供断言）。</summary>")
    A("        public static int Structured%sExecutionsForTest { get { return _%sKit.Get(\"executions\"); } }" % (P, P[:1].lower() + P[1:]))
    A("        /// <summary>诊断读数：执行体真正改变状态的次数。</summary>")
    A("        public static int Structured%sAppliedForTest { get { return _%sKit.Get(\"applied\"); } }" % (P, P[:1].lower() + P[1:]))
    A("        /// <summary>诊断读数：执行体按原版规则合法地不做事（如零目标/免疫）的次数。</summary>")
    A("        public static int Structured%sDeclinedForTest { get { return _%sKit.Get(\"declined\"); } }" % (P, P[:1].lower() + P[1:]))
    A("        /// <summary>诊断读数：白名单命中但 truth/运行期形状漂移被拒（整条回落）的累计次数。</summary>")
    A("        public static int Structured%sDriftRejectsForTest { get { return _%sKit.DriftRejects; } }" % (P, P[:1].lower() + P[1:]))
    A("")
    A("        public static void ResetStructured%sForTest() { _%sKit.Reset(); }" % (P, P[:1].lower() + P[1:]))
    A("")
    A("        static Structured%sRow FindStructured%sRow(string id)" % (P, P))
    A("        {")
    A("            if (string.IsNullOrEmpty(id)) return null;")
    A("            for (int i = 0; i < _structured%sRows.Length; i++)" % P)
    A("                if (string.Equals(_structured%sRows[i].CardId, id, StringComparison.Ordinal)) return _structured%sRows[i];" % (P, P))
    A("            return null;")
    A("        }")
    A("")
    A("        /// <summary>严格形状闸：白名单 id + live truth 整卡 canon 与快照逐字相等才返回 true；漂移 ⇒ kit.Drift（整条回落旧路）。</summary>")
    A("        static bool TryGetStructured%sPlan(CardDef card, out Structured%sPlan plan)" % (P, P))
    A("        {")
    A("            plan = null;")
    A("            if (card == null || string.IsNullOrEmpty(card.Id)) return false;")
    A("            var w = FindStructured%sRow(card.Id);" % P)
    A("            if (w == null) return false;")
    A("            string why;")
    A("            if (!OwnerTruthGate.CanonExact(card.Id, w.Truth, out why)) { return _%sKit.Drift(why); }" % (P[:1].lower() + P[1:]))
    A("            var tc = CardAbilitiesTruth.Find(card.Id);")
    A("            if (tc == null) { return _%sKit.Drift(\"truth 缺卡\"); }" % (P[:1].lower() + P[1:]))
    A("            // TODO(owner) 运行期投影闸：逐格核对 CardDef.triggerAbilityIndices / abilityTargetCriteria / abilityDamage / ...")
    A("            //   任一不符：return _%sKit.Drift(\"runtime ...\");  （不触计数、不改状态）" % (P[:1].lower() + P[1:]))
    A("            plan = new Structured%sPlan { Row = w, Truth = tc, CardId = card.Id };" % P)
    A("            return true;")
    A("        }")
    A("")
    A("        /// <summary>只读所有权探针（仅供断言/漂移矩阵）：当前 = 白名单 + truth 整卡闸；施工者补运行期闸后把这里改为完整认领判定。</summary>")
    A("        public static bool Structured%sOwnsForTest(CardDef card)" % P)
    A("        {")
    A("            Structured%sPlan plan;" % P)
    A("            return TryGetStructured%sPlan(card, out plan);" % P)
    A("        }")
    A("")
    A("        /// <summary>执行入口（脚手架占位：恒返回 false、不触计数）。施工者补运行期闸 + 原版语义执行体并挂唯一入口。</summary>")
    A("        internal static bool TryExecuteStructured%s(BattleContext ctx, int owner, CardDef card, UnitState chosen)" % P)
    A("        {")
    A("            Structured%sPlan plan;" % P)
    A("            if (!TryGetStructured%sPlan(card, out plan)) return false;" % P)
    A("            // TODO(owner) 执行体：按原版反编译实读实现；成功后 _%sKit.Inc(\"executions\"); _%sKit.Inc(\"applied\"); return true;" % (P[:1].lower() + P[1:], P[:1].lower() + P[1:]))
    A("            return false;")
    A("        }")
    A("    }")
    A("}")
    return "\n".join(lines) + "\n"


def render_assert_scaffold(card_id, owner):
    P = _pascal(owner)
    tag = "B485" + P
    lines = []
    A = lines.append
    A("// B485_%s_Assert.cs — 会话485 · wf_rulecard.py scaffold 生成草稿（断言骨架）" % P)
    A("// 用法：bash Unity/工具/ownerprobe/ownerprobe.sh -q B485_%s_Assert   （交回前必跑 rc=0；⛔ 离屏绿不是验收）" % P)
    A("// 施工者要写的分节（照既有 B4xx 断言口径）：DATA 快照与闸 / 正例 / 负例 / 边界 / 运行期 DRIFT / 旧路回归；")
    A("// 自动 truth 漂移矩阵一行调用：var bad = OwnerDriftMatrix.Run(\"%s\", delegate { return RuleCore.Structured%sOwnsForTest(card); });" % (card_id, P))
    A("public static class B485_%s_Assert" % P)
    A("{")
    A("    public static void Run()")
    A("    {")
    A("        var R = new OwnerAssertReporter(\"%s\");" % tag)
    A("        // TODO(owner) DATA：白名单/canon 快照与 live truth 相等；形状闸对非白名单返回 false。")
    A("        // TODO(owner) POS：真 PlayCard/真卡池；核对状态终值、RNG 次序/次数、计数。")
    A("        // TODO(owner) NEG/EDGE：每个筛选项、免疫/残骸/满手/死亡归属、跨回合时限。")
    A("        // TODO(owner) DRIFT.runtime：逐项改运行期投影 ⇒ 不认领、计数不增、旧路接手不抛。")
    A("        // TODO(owner) REGRESS：相邻旧 owner/旧路行为不变。")
    A("        R.Finish();")
    A("    }")
    A("}")
    return "\n".join(lines) + "\n"



# ─────────────────────────────────────────────────────────────────────────────
# 会话486 v0.7.1 · scaffold --family：从 pending 完整 canon 簇生成「一表多卡」家族 owner 草稿
#   · 与单卡 scaffold 的差别：白名单多行（同形簇全部 pending 行，一行一卡一 abilityIndex）；每行带该卡**整卡**
#     truth 快照（OwnerTruthGate.CanonExact 口径）；计数/ForTest/闸骨架同一份 OwnerAuditKit。
#   · ⛔ 仍不生成语义：运行期投影闸、入口挂接、执行体、断言分节全留 TODO(owner)。多行卡的兄弟行仍由旧路/其它 owner 负责，
#     本表只认领同形簇里的那一条 row_uid（AbilityIndex/LogicIndex 指认领行）。
# ─────────────────────────────────────────────────────────────────────────────
def render_family_scaffold(cid, owner):
    partial = [r for r in ledger() if (r.get("row_status") or "").startswith("未开工")]
    target_key = None
    for r in partial:
        if r.get("card_id") == cid:
            got = full_canon_parts(r)
            if got is not None:
                target_key = got[:3]; break
    if target_key is None:
        die("scaffold --family：未在 pending 找到 %s 的可解码行" % cid)
    members = []
    for r in partial:
        got = full_canon_parts(r)
        if got is not None and got[:3] == target_key:
            members.append((r, got[3]))
    if not members:
        die("scaffold --family：簇为空")
    P = _pascal(owner); tag = "B485" + P
    L = []; A = L.append
    A("// StructuredAbility_%s.cs — 会话486 · wf_rulecard.py v%s scaffold --family 生成草稿（一表多卡家族）" % (P, VERSION))
    A("//")
    A("// 同形簇（pending 完整 canon 逐字相同）：%d 行 / %d 卡；样本卡 %s；入口 trigger=%r" % (len(members), len(set(r["card_id"] for r, _ in members)), cid, target_key[0]))
    A("// 簇 canon：trig[%s] ab[%s] lg[%s]" % target_key)
    A("// ── 已生成（机械件）：家族白名单表（整卡 truth 快照）/ OwnerTruthGate.CanonExact 闸调用 / OwnerAuditKit 计数 / ForTest。")
    A("// ── TODO(owner)：运行期投影逐格闸（可读同目录 runtime_projection.json 或 `wf_rulecard.py runtime <卡> --json` 取期望）、")
    A("//    原版语义锚点、旧路让位与唯一入口热挂接、执行体、真行为断言。⛔ 草稿未完成前 TryExecute… 恒 false 不认领。")
    A("using System;")
    A("using System.Collections.Generic;")
    A("")
    A("namespace RuleEngine")
    A("{")
    A("    public static partial class RuleCore")
    A("    {")
    A("        internal const string %sTag = \"%s\";" % (P, tag))
    A("")
    A("        sealed class Structured%sRow" % P)
    A("        {")
    A("            public string CardId, TruthName;")
    A("            public int CardType, AbilityIndex, LogicIndex;")
    A("            public OwnerTruthRowSpec[] Truth;   // 该卡全部 normal ability/logic 的整卡快照")
    A("        }")
    A("")
    A("        sealed class Structured%sPlan" % P)
    A("        {")
    A("            public Structured%sRow Row;" % P)
    A("            public CardAbilitiesTruth.CardDto Truth;")
    A("            public string CardId;")
    A("        }")
    A("")
    A("        static readonly Structured%sRow[] _structured%sRows =" % (P, P))
    A("        {")
    for r, ct in members:
        card = truth_card(r["card_id"])
        parts = r["row_uid"].split("|")
        A("            new Structured%sRow" % P)
        A("            {")
        A("                CardId = %s, TruthName = %s, CardType = %s, AbilityIndex = %s, LogicIndex = %s," % (_cs_str(r["card_id"]), _cs_str(card.get("name", "")), int(card.get("cardType", 0) or 0), parts[2], parts[3]))
        A("                Truth = new OwnerTruthRowSpec[]")
        A("                {")
        for ai, ab in enumerate(card.get("abilities") or []):
            ac = gt_canon.canon_ability(ab) or ""
            lg = ab.get("logic") or []
            if not lg:
                A("                    // ability[%d] 无 logic 行（live canon 仍须相等）" % ai)
            for li, logic in enumerate(lg):
                A("                    new OwnerTruthRowSpec(%d, %d, %s, %s)," % (ai, li, _cs_str(ac), _cs_str(gt_canon.canon_logic(logic) or "")))
        A("                },")
        A("            },")
    A("        };")
    A("")
    K = P[:1].lower() + P[1:]
    A("        static readonly OwnerAuditKit _%sKit = new OwnerAuditKit(%sTag, \"%s\", \"executions\", \"applied\", \"declined\");" % (K, P, P))
    A("        public static int Structured%sFamilyCountForTest { get { return _structured%sRows.Length; } }" % (P, P))
    A("        public static int Structured%sExecutionsForTest { get { return _%sKit.Get(\"executions\"); } }" % (P, K))
    A("        public static int Structured%sAppliedForTest { get { return _%sKit.Get(\"applied\"); } }" % (P, K))
    A("        public static int Structured%sDeclinedForTest { get { return _%sKit.Get(\"declined\"); } }" % (P, K))
    A("        public static int Structured%sDriftRejectsForTest { get { return _%sKit.DriftRejects; } }" % (P, K))
    A("        public static void ResetStructured%sForTest() { _%sKit.Reset(); }" % (P, K))
    A("")
    A("        static Structured%sRow FindStructured%sRow(string id)" % (P, P))
    A("        {")
    A("            if (string.IsNullOrEmpty(id)) return null;")
    A("            for (int i = 0; i < _structured%sRows.Length; i++)" % P)
    A("                if (string.Equals(_structured%sRows[i].CardId, id, StringComparison.Ordinal)) return _structured%sRows[i];" % (P, P))
    A("            return null;")
    A("        }")
    A("")
    A("        /// <summary>白名单 id + 整卡 truth canon 逐字闸（OwnerTruthGate.CanonExact）；漂移 ⇒ kit.Drift 整条回落。</summary>")
    A("        static bool TryGetStructured%sPlan(CardDef card, out Structured%sPlan plan)" % (P, P))
    A("        {")
    A("            plan = null;")
    A("            if (card == null || string.IsNullOrEmpty(card.Id)) return false;")
    A("            var w = FindStructured%sRow(card.Id);" % P)
    A("            if (w == null) return false;")
    A("            string why;")
    A("            if (!OwnerTruthGate.CanonExact(card.Id, w.Truth, out why)) { return _%sKit.Drift(why); }" % K)
    A("            // TODO(owner) truth 显式语义复核 + 运行期投影逐格闸（期望值见 runtime_projection.json / runtime --json；勿忘 JsonUtility 全零中性）")
    A("            var tc = CardAbilitiesTruth.Find(card.Id);")
    A("            if (tc == null) { return _%sKit.Drift(\"truth 缺卡\"); }" % K)
    A("            plan = new Structured%sPlan { Row = w, Truth = tc, CardId = card.Id };" % P)
    A("            return true;")
    A("        }")
    A("")
    A("        /// <summary>只读所有权探针（供断言/漂移矩阵）；补完运行期闸后把这里改为完整认领判定。</summary>")
    A("        public static bool Structured%sOwnsForTest(CardDef card)" % P)
    A("        {")
    A("            Structured%sPlan plan;" % P)
    A("            return TryGetStructured%sPlan(card, out plan);" % P)
    A("        }")
    A("")
    A("        /// <summary>生成器产物中的认领行索引（供断言 DATA 逐行核）：row_uid 以 CardId|ctx|AbilityIndex|LogicIndex 组成。</summary>")
    A("        public static string[] Structured%sClaimedRowIdsForTest()" % P)
    A("        {")
    A("            var ids = new string[_structured%sRows.Length];" % P)
    A("            for (int i = 0; i < ids.Length; i++) { var w = _structured%sRows[i]; ids[i] = w.CardId + \"|normal|\" + w.AbilityIndex + \"|\" + w.LogicIndex; }" % P)
    A("            return ids;")
    A("        }")
    A("    }")
    A("}")
    return "\n".join(L) + "\n"

def cmd_scaffold(args):
    cid = str(args.key).split("|")[0]
    owner = args.owner or re.sub(r"[^0-9A-Za-z]", "", cid)
    P = _pascal(owner)
    out = Path(args.out) if args.out else (REPO / "_tmp_view/s485_scaffold" / P)
    out.mkdir(parents=True, exist_ok=True)
    if getattr(args, "family", False):
        owner_path = out / ("StructuredAbility_%s.cs" % P)
        owner_path.write_text(render_family_scaffold(cid, owner), encoding="utf-8", newline="\n")
        assert_path = out / ("B485_%s_Assert.cs" % P)
        assert_path.write_text(render_assert_scaffold(cid, owner), encoding="utf-8", newline="\n")
        # 同形簇每张卡的机读运行期投影（含认领行的卡各自一份 runtime/<CardId>.json，供运行期闸/漂移矩阵取期望）
        tk = None
        for r in ledger():
            if (r.get("row_status") or "").startswith("未开工") and r.get("card_id") == cid:
                g = full_canon_parts(r)
                if g is not None: tk = g[:3]; break
        rt_dir = out / "runtime"; rt_dir.mkdir(exist_ok=True)
        dumped = 0
        if tk is not None:
            for r in ledger():
                if not (r.get("row_status") or "").startswith("未开工"): continue
                g = full_canon_parts(r)
                if g is None or g[:3] != tk: continue
                rt = runtime_projection_json(r["card_id"])
                if rt is not None:
                    (rt_dir / (r["card_id"] + ".json")).write_text(json.dumps(rt, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n"); dumped += 1
        print("[scaffold --family v%s] sample=%s owner=%s  runtime_json=%d cards -> runtime/" % (VERSION, cid, P, dumped))
        print("  owner draft : %s (%d lines)" % (owner_path, len(owner_path.read_text(encoding="utf-8").splitlines())))
        print("  assert draft: %s (%d lines)" % (assert_path, len(assert_path.read_text(encoding="utf-8").splitlines())))
        print("  ⚠ 草稿≠产品：运行期闸/语义/执行体/入口/断言分节手写。")
        return 0
    owner_path = out / ("StructuredAbility_%s.cs" % P)
    assert_path = out / ("B485_%s_Assert.cs" % P)
    owner_path.write_text(render_owner_scaffold(cid, owner), encoding="utf-8", newline="\n")
    assert_path.write_text(render_assert_scaffold(cid, owner), encoding="utf-8", newline="\n")
    rt = runtime_projection_json(cid)
    if rt is not None:
        (out / "runtime_projection.json").write_text(json.dumps(rt, ensure_ascii=False, indent=1) + "\n", encoding="utf-8", newline="\n")
    print("[scaffold v%s] card=%s owner=%s" % (VERSION, cid, P))
    print("  owner  draft : %s  (%d lines)" % (owner_path, len(owner_path.read_text(encoding="utf-8").splitlines())))
    print("  assert draft : %s  (%d lines)" % (assert_path, len(assert_path.read_text(encoding="utf-8").splitlines())))
    print("  ⚠ 草稿 ≠ 产品：运行期闸/语义/执行体/入口/断言分节由施工者手写；入正本前人工审阅。")
    return 0


def cmd_verify(args):
    fails = 0
    print("== 1. 指纹 ==")
    print("truth     md5 %s  sha256 %s  卡数 %d" % (md5_file(TRUTH), hashlib.sha256(TRUTH.read_bytes()).hexdigest(), len(truth()["cards"])))
    print("templates md5 %s  个数 %d" % (md5_file(TEMPLATES), len(templates())))
    print("ledger    md5 %s  行数 %d" % (md5_file(LEDGER), len(ledger())))
    print("anchors   md5 %s  行数 %d" % (md5_file(ANCHORS) if ANCHORS.is_file() else "(缺)", len(load_anchors())))
    print("enums     从 %s 解析出 %d 个 public enum" % (STUBS, len(enums())))
    if len(enums()) < 150:
        print("FAIL 枚举桩解析数量异常"); fails += 1

    print("\n== 2. 台账逐行：row_uid→truth 切片 + trigger/ca 枚举名对比 ==")
    bad_slice = bad_trig = bad_ca = 0
    names_trig, names_ca = collections.Counter(), collections.Counter()
    for r in ledger():
        parts = r["row_uid"].split("|")
        ok = len(parts) == 4
        if ok:
            c = truth_card(parts[0])
            ok = c is not None
            if ok:
                ab, lg = truth_slice(c, parts[1], int(parts[2]), int(parts[3]))
                ok = ab is not None and lg is not None
                if ok and parts[1] == "normal" and lg.get("chosenAbility") != int(r["ca"]):
                    bad_ca += 1
        if not ok:
            bad_slice += 1
            if bad_slice <= 10:
                print("FAIL slice %s" % r["row_uid"])
        if r.get("trigger") not in ("", None):
            nm = enum_name("AbilityTrigger", int(r["trigger"]))
            names_trig[nm == r.get("trigger_name")] += 1
            if nm != r.get("trigger_name"):
                bad_trig += 1
                if bad_trig <= 10:
                    print("FAIL trigger %s truth=%s ledger=%s decoded=%s" % (r["row_uid"], r["trigger"], r.get("trigger_name"), nm))
        if r.get("ca") not in ("", None):
            nm = enum_name("AbilityEffect", int(r["ca"]))
            names_ca[nm == r.get("ca_name")] += 1
            if nm != r.get("ca_name"):
                bad_ca += 1
                if bad_ca <= 10:
                    print("FAIL ca %s truth=%s ledger=%s decoded=%s" % (r["row_uid"], r["ca"], r.get("ca_name"), nm))
    print("row_uid 切片失败 %d；trigger 名不一致 %d（比对 %d）；ca 行值/名不一致 %d（比对 %d）" % (bad_slice, bad_trig, sum(names_trig.values()), bad_ca, sum(names_ca.values())))
    fails += bad_slice + bad_trig + bad_ca

    print("\n== 3. 模板索引（path_id→uniqueId→enchantment_templates） ==")
    tids = {t["id"] for t in templates()}
    p2 = pid2id_map()
    bad_idx = sum(1 for pid, tid in p2.items() if tid not in tids)
    miss = len(tids - set(p2.values()))
    print("索引 %d 条；指向不存在模板 %d；模板未被索引 %d" % (len(p2), bad_idx, miss))
    fails += bad_idx + miss

    print("\n== 4. 锚点（文件存在 + 行范围 + 校验片段） ==")
    ok, bad = verify_anchors(verbose=args.verbose)
    print("锚点 ok=%d bad=%d" % (ok, bad))
    fails += bad

    print("\n== 5. 冒烟解码（已知行） ==")
    checks = [
        ("ASH83|normal|0|0", "UseSpiritStone", "buffOthers"),
        ("TAU42|normal|0|0", "ThisCardPlayed", "buffOthers"),
        ("UM82|normal|0|0", "Codex", "triggerEffectInCard"),
        ("GOF65|normal|0|0", "UnitAttack", None),
        ("GOF70|normal|0|0", "Mob", "buffSelf"),
    ]
    for uid, tname, caname in checks:
        r = next((x for x in ledger() if x["row_uid"] == uid), None)
        if not r:
            print("FAIL 冒烟行不存在 %s" % uid); fails += 1; continue
        parts = uid.split("|")
        c = truth_card(parts[0])
        ab, lg = truth_slice(c, parts[1], int(parts[2]), int(parts[3]))
        got_t = enum_name("AbilityTrigger", ab.get("trigger", -1))
        got_c = enum_name("AbilityEffect", lg.get("chosenAbility"))
        good = (got_t == tname) and (caname is None or got_c == caname)
        print("%s %s trigger=%s ca=%s" % ("ok  " if good else "FAIL", uid, got_t, got_c))
        if not good:
            fails += 1
    # 模板解析冒烟：UM82 的 m_PathID
    um = truth_card("UM82")
    lg = um["abilities"][0]["logic"][0]
    pid = (lg.get("buff") or {}).get("enchantment", {}).get("m_PathID")
    tid = pid2id_map().get(pid)
    t = tpl_by_id(tid) if tid else None
    if t:
        print("ok   UM82 模板 m_PathID=%s → %s「%s」trigger=%s ca=%s" % (pid, tid, t.get("name"), (t.get("abilities") or [{}])[0].get("trigger"), ((t.get("abilities") or [{}])[0].get("logic") or [{}])[0].get("ca")))
    else:
        print("FAIL UM82 模板解析 pid=%s" % pid); fails += 1

    print("\n== 6. GtCanonAbility/GtCanonLogic 对等实现校准（与已落地 owner/子代理实跑串逐字比） ==")
    # (cardId, abilityIndex, logicIndex, 期望 canon.ability（None=空串）, 期望 canon.logic)
    canon_cases = [
        ("UM82", 0, 0, "trigger=145",
         "buff=enchantment=m_PathID=-4255833173094542867;chosenAbility=260;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;includeSelf=1;targetsAffected=10"),
        ("ASH43", 0, 0, None,
         "buff=enchantment=m_PathID=5286042081437557910;chosenAbility=260;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10"),
        ("ASH46", 0, 0, None,
         "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"),
        ("ASH46", 0, 1, None,
         "buff=enchantment=m_PathID=5836081716097262346;chosenAbility=260;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=10"),
        ("GOF41", 0, 1, None,
         "buff=enchantment=m_PathID=2643992678453108964;chosenAbility=260;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10"),
        ("TAU42", 0, 0, None,
         'buff=buffType=12;effectText="ExperimentalDronesEffect";enchantment=m_PathID=-6317540647689107148;chosenAbility=30;targetCriteria=selectFromChooseResolution=1;targetsAffected=120'),
        ("d4ef67e300a56834f9cef7715118362f", 0, 0, None,
         "chosenAbility=10;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10"),
    ]
    for cid, abi, lgi, exp_a, exp_l in canon_cases:
        c = truth_card(cid)
        abis = (c or {}).get("abilities") or []
        ab = abis[abi] if abi < len(abis) else None
        lgs = (ab or {}).get("logic") or []
        lg = lgs[lgi] if lgi < len(lgs) else None
        ga = gt_canon.canon_ability(ab) if ab is not None else "<missing>"
        gl = gt_canon.canon_logic(lg) if lg is not None else "<missing>"
        good = (ga == exp_a) and (gl == exp_l)
        print("%s canon %s ability[%d] logic[%d] = %s" % ("ok  " if good else "FAIL", cid, abi, lgi, (gl or "(null)")[:120]))
        if not good:
            print("     got ability=%r want=%r" % (ga, exp_a)); print("     got logic=%r want=%r" % (gl, exp_l)); fails += 1

    print("\n== 7. v0.5.0 规则卡注解回归（会话481 GOF31 工具反馈回填） ==")
    try:
        _g = truth_card("GOF31")
        _gtext = render_card(_g, [r for r in ledger() if r["row_uid"].split("|")[0] == "GOF31"]) if _g else ""
    except Exception as _ex:
        _gtext = ""
        print("FAIL GOF31 渲染异常 %r" % (_ex,)); fails += 1
    ann_checks = [
        ("ca30 fm 标为数值系数", "ca30：只作 AdjustCardEffect 的 multiplierFactor", True),
        ("不再把 ca30 fm 误报为休眠脏数据", "称 ca30 不读这些非默认块：furtherMultiplier", False),
        ("opt17 标已证无规则效果", "已证无规则效果（A069：AdjustCardEffect/NewBuffStat 对 17 无分支", True),
        ("opt17 不再渲染 UNKNOWN 待猜", "UNKNOWN<ChooseValueOptions:17", False),
        ("blind 行挂 A096 OnTurnStart", "CardScript__OnTurnStart.c:123-126", True),
        ("blind 行挂 A097 OnTurnEnd", "CardScript__OnTurnEnd.c:130-134", True),
        ("blind 行提示回合末首摘口径", "持盲方自己回合末 OnTurnEnd +0x56 支", True),
        ("ca260 自动挂 A008/A010", "RawCardScript__OnTriggerEffectInCard", True),
        ("ca320 自动挂 A040", "BattleManager__AddFollowAfterResolution.c:28-32", True),
    ]
    for label, token, want in ann_checks:
        good = (token in _gtext) == want
        print("%s %s" % ("ok  " if good else "FAIL", label))
        if not good:
            fails += 1
    _nt = sum(1 for x in _gtext.splitlines() if x.startswith("  [ghidra]"))
    if _nt >= 20:
        print("ok   GOF31 规则卡自动带出锚点 %d 条（含 mechanic 自动挂接）" % _nt)
    else:
        print("FAIL GOF31 锚点仅 %d 条（mechanic 自动挂接未生效？）" % _nt)
        fails += 1

    print("\n== 8. v0.6.0 runtime 运行期投影预览 ==")
    try:
        _ash = render_runtime_projection("ASH73") or ""
        _rt_checks = [
            ("ASH73 triggerAbilityIndices 含 ca325 行", "ca=325"),
            ("ASH73 unitConditions cond220 行", "cond=220"),
            ("ASH73 unitConditions role target", "role=target"),
            ("ASH73 abilityTargetCriteria ta110", "ta=110"),
            ("普通卡条件读取口提示", "TryGetCondition(ab, lg, role"),
        ]
        for label, tok in _rt_checks:
            good = tok in _ash
            print("%s %s" % ("ok  " if good else "FAIL", label))
            if not good: fails += 1
        _eng = engine_by_id()
        _bad = []
        for _cid in _eng:
            try:
                _t = render_runtime_projection(_cid)
                if not _t or "运行期投影" not in _t: _bad.append(_cid)
            except Exception as _ex:
                _bad.append(_cid + ":" + type(_ex).__name__)
        print("%s runtime 投影全卡渲染 %d 张，异常 %d %s" % ("ok  " if not _bad else "FAIL", len(_eng), len(_bad), ("；".join(_bad[:5]) if _bad else "")))
        if _bad: fails += 1
    except Exception as _ex:
        print("FAIL runtime 投影冒烟异常 %r" % (_ex,)); fails += 1

    print("\n== 结果：%s（fails=%d） ==" % ("PASS" if fails == 0 else "FAIL", fails))
    return 0 if fails == 0 else 1


def cmd_show(args):
    q = args.key.strip()
    if "|" in q:
        cid = q.split("|")[0]
        card = truth_card(cid)
        if not card:
            die("truth 无此卡: %s" % cid)
        rows = [r for r in ledger() if r["row_uid"] == q]
        if not rows:
            die("台账无此 row_uid: %s" % q)
        text = render_card(card, rows, only_uid=q)
    else:
        card = truth_card(q)
        if card is None:
            # 允许模板 id/名字：直接展开模板
            t = tpl_by_id(q) or next((x for x in templates() if x.get("name", "").lower() == q.lower() or x.get("mName", "").lower() == q.lower()), None)
            if t:
                print("## 模板 %s「%s」" % (t["id"], t["name"]))
                print("```text"); print("\n".join(template_decode(t))); print("```")
                return 0
            die("truth 无此卡（也不是可解析的模板 id/名）: %s" % q)
        rows = [r for r in ledger() if r["row_uid"].split("|")[0] == q]
        if not rows:
            print("⚠ 该卡在 truth 但不在 1814 主台账（可能是模板/选项/池外变体）：只出卡面+原始 abilities。")
            text = "# 规则卡 · %s · %s\n\n```json\n%s\n```\n" % (q, card.get("name"), json.dumps(card.get("abilities"), ensure_ascii=False, indent=1))
        else:
            text = render_card(card, rows)
    if getattr(args, "out", None):
        p = Path(args.out)
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text + "\n", encoding="utf-8", newline="\n")
        sys.stderr.write("written %s (%d chars)\n" % (p, len(text)))
    else:
        print(text)
    return 0


def cmd_export(args):
    """批量导出规则卡：每张有行卡一个 <cardId>.md + index.tsv（可按台账状态前缀筛选）。"""
    rows = ledger()
    by = collections.OrderedDict()
    for r in rows:
        if args.status and not (r.get("row_status") or "").startswith(args.status):
            continue
        by.setdefault(r["row_uid"].split("|")[0], []).append(r)
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    n_rows = 0
    with open(out / "index.tsv", "w", encoding="utf-8", newline="\n") as idx:
        idx.write("card_id\tname\trows\trow_uids\tstatuses\tfile\n")
        for cid, rs in by.items():
            text = render_card(truth_card(cid), rs)
            fn = cid.replace("/", "_").replace("\\", "_") + ".md"
            (out / fn).write_text(text + "\n", encoding="utf-8", newline="\n")
            idx.write("%s\t%s\t%d\t%s\t%s\t%s\n" % (
                cid, str(truth_card(cid).get("name", "")).replace("\t", " "), len(rs),
                ";".join(r["row_uid"] for r in rs),
                ";".join(sorted({r.get("row_status", "") for r in rs})), fn))
            n_rows += len(rs)
    print("exported %d cards / %d rows -> %s (index.tsv)" % (len(by), n_rows, out))
    return 0


def _runtime_nonzero(d):
    """运行期投影字典 → 只留非中性字段（0/false/空 视为中性；-1 保留并标注）。"""
    out = []
    if not isinstance(d, dict):
        return out
    for k, v in d.items():
        if v in (0, False, "", None, []):
            continue
        out.append("%s=%s" % (k, v))
    return out


def render_runtime_projection(cid):
    """v0.6.0：cards_engine.json（v50）里该卡的**运行期投影预览**。
    新 owner 的运行时形状闸实际读的是这些列（经 CardDatabase→CardDef.Attach*/构造函数），不是 truth 直接可读。
    ⚠ 普通卡 triggerAbilityIndices 行没有 Ta/Fm/Mult（运行期恒 -1）；条件在 unitConditions ⇒ card.Conditions/TryGetCondition。"""
    eng = engine_by_id()
    c = eng.get(cid)
    L = []
    if c is None:
        return None
    L.append("# 运行期投影 · %s · %s（cards_engine.json v%s md5 %s）" % (cid, c.get("name", "?"), read_json(ENGINE).get("version", "?"), md5_file(ENGINE)))
    L.append("> 只是 cards_engine 投影读数（L1 数据层），**不是原版语义**；owner 运行期闸应逐列核这些值。")
    L.append("")

    def rows(key, cols, title, note=""):
        arr = c.get(key) or []
        L.append("## %s（%s，%d 行）%s" % (title, key, len(arr), (" ｜ " + note) if note else ""))
        if not arr:
            L.append("- （空）")
        for i, r in enumerate(arr):
            if not isinstance(r, dict):
                L.append("- [%d] %r" % (i, r)); continue
            if cols:
                txt = " · ".join("%s=%s" % (k, r.get(k)) for k in cols if k in r)
            elif isinstance(r.get("criteria"), dict):
                nz = _runtime_nonzero(r.get("criteria"))
                txt = "ab=%s lg=%s trigger=%s ｜ 非中性 %d 格：%s" % (r.get("ab"), r.get("lg"), r.get("trigger"), len(nz), "; ".join(nz) if nz else "（全中性 any）")
            else:
                txt = json.dumps(r, ensure_ascii=False)
            L.append("- [%d] %s" % (i, txt))
        L.append("")

    rows("triggerAbilityIndices", ["ab", "lg", "trigger", "triggerValue", "ca", "pa"], "触发行 triggerAbilityIndices",
         "普通卡这些行没有 Ta/Fm/Mult；运行期 row.Ta 等缺省 -1，⛔ 不要拿它核 truth 的 ta/fm")
    # 触发行的枚举名注解
    tgi = c.get("triggerAbilityIndices") or []
    if tgi:
        L.append("触发行枚举：")
        for r in tgi:
            if isinstance(r, dict):
                L.append("- ab%s/lg%s: trigger=%s·%s  ca=%s·%s  pa=%s·%s" % (
                    r.get("ab"), r.get("lg"), r.get("trigger"), enum_name("AbilityTrigger", r.get("trigger", 0)),
                    r.get("ca"), enum_name("AbilityEffect", r.get("ca", 0)), r.get("pa"), enum_name("PlayersAffected", r.get("pa", 0))))
        L.append("")
    atc = c.get("abilityTargetCriteria") or []
    L.append("## logic 级 36 格 abilityTargetCriteria（%d 行）" % len(atc))
    if not atc:
        L.append("- （空）")
    for i, r in enumerate(atc):
        if not isinstance(r, dict): continue
        cr = r.get("criteria") or {}
        nz = _runtime_nonzero(cr)
        L.append("- [%d] ab=%s lg=%s trigger=%s ｜ 非中性 %d 格：%s" % (i, r.get("ab"), r.get("lg"), r.get("trigger"), len(nz), ("; ".join(nz) if nz else "（全中性 any）")))
        ta = cr.get("targetsAffected", 0)
        if ta:
            L.append("      ta=%s·%s" % (ta, enum_name("TargetsAffected", ta)))
    L.append("")
    uc = c.get("unitConditions") or []
    L.append("## 条件 unitConditions（%s 行）" % (len(uc) if uc else 0))
    if not uc:
        L.append("- （空 = 无条件行；运行期仍应核 `card.ConditionsVersioned`）")
    for i, r in enumerate(uc):
        if not isinstance(r, dict): continue
        L.append("- [%d] ab=%s lg=%s role=%s cond=%s·%s ex=%s%s" % (
            i, r.get("ab"), r.get("lg"), r.get("role"), r.get("cond"), enum_name("UnitConditions", r.get("cond", 0)) if r.get("cond") is not None else "?",
            r.get("ex"), ("  ⚠ 枚举名 dealKillDmg 误导，原版 cond220 = EnoughPendingDamageToDie「将死」" if r.get("cond") == 220 else "")))
    L.append("> ⚠ 普通卡运行期读条件：`card.Conditions` / `card.TryGetCondition(ab, lg, role, out spec)`（来自 unitConditions）。`card.AbilityTargetConditionAt(ab,lg)` 只读附魔模板另存的字典，普通卡恒 null（会话483 ASH73 首跑 44/23 的根因）。role 常见 \"target\" / \"count\" 等，照行原值。")
    L.append("")
    rows("abilityDamage", ["ab", "lg", "min", "max", "opt", "type"], "伤害 abilityDamage", "type → DamageType 枚举；opt → ChooseValueOptions")
    ad = c.get("abilityDamage") or []
    if ad:
        L.append("伤害枚举：")
        for r in ad:
            if isinstance(r, dict):
                L.append("- ab%s/lg%s: type=%s·%s opt=%s·%s" % (r.get("ab"), r.get("lg"), r.get("type"), enum_name("DamageType", r.get("type", 0)), r.get("opt"), _valopt_note(r.get("opt", 0))))
        L.append("")
    rows("abilityActingCriteria", [], "ability 级 actingCardCriteria")
    rows("abilityLevelCriteria", [], "ability 级 level criteria")
    rows("abilityHeal", ["ab", "lg", "min", "max", "opt"], "治疗 abilityHeal")
    rows("abilityMana", ["ab", "lg", "amount"], "法力 abilityMana")
    sm = c.get("abilitySummon") or []
    if sm:
        L.append("## 召唤/造牌 abilitySummon（%d 行）" % len(sm))
        for i, r in enumerate(sm):
            if isinstance(r, dict):
                ids = r.get("ids") or []
                L.append("- [%d] ab=%s lg=%s ids=%d 个%s flags: cap=%s mv=%s all=%s choose=%s keep=%s cem=%s enemy=%s" % (
                    i, r.get("ab"), r.get("lg"), len(ids), (" [" + ", ".join(str(x) for x in ids) + "]") if ids else "", r.get("cap"), r.get("mv"), r.get("all"), r.get("choose"), r.get("keep"), r.get("cem"), r.get("enemy")))
        L.append("")
    ab = c.get("abilityBuffs") or []
    if ab:
        L.append("## 附魔/增益载荷 abilityBuffs（%d 行）" % len(ab))
        for i, r in enumerate(ab):
            if isinstance(r, dict):
                L.append("- [%d] %s" % (i, json.dumps(r, ensure_ascii=False)[:400]))
        L.append("")
    return "\n".join(L) + "\n"


def runtime_projection_json(cid):
    """v0.7.1：cards_engine 运行期投影的机读版（供生成器/子代理消费；≠原版语义）。
    返回 {card,name,engine_version,md5,projection:{triggerAbilityIndices,abilityTargetCriteria,unitConditions,
    abilityDamage,abilityHeal,abilityMana,abilitySummon,abilityBuffs,abilityActingCriteria,abilityLevelCriteria,...}}，
    只挑投影类数组/标量，不带整库。"""
    eng = engine_by_id()
    c = eng.get(cid)
    if not isinstance(c, dict):
        return None
    keys = ["cardType", "hasActiveAbility", "hasAlternativeAbility", "targeted", "maxTargets",
            "triggerAbilityIndices", "abilityTargetCriteria", "unitConditions", "abilityDamage", "abilityHeal",
            "abilityMana", "abilitySummon", "abilityBuffs", "abilityActingCriteria", "abilityLevelCriteria",
            "alternativeAbility", "activeAbility"]
    proj = {}
    for k in keys:
        if k in c:
            proj[k] = c[k]
    return {"card": cid, "name": c.get("name"), "engine_version": read_json(ENGINE).get("version"),
            "engine_md5": md5_file(ENGINE), "projection": proj}


def cmd_runtime(args):
    cid = (args.key or "").strip()
    if getattr(args, "json", False):
        data = runtime_projection_json(cid)
        if data is None:
            die("cards_engine.json 无此卡: %s" % cid)
        text = json.dumps(data, ensure_ascii=False, indent=1) + "\n"
    else:
        text = render_runtime_projection(cid)
        if text is None:
            die("cards_engine.json 无此卡: %s" % cid)
    if getattr(args, "out", None):
        p = Path(args.out); p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding="utf-8", newline="\n")
        sys.stderr.write("written %s (%d chars)\n" % (p, len(text)))
    else:
        sys.stdout.write(text)
    return 0


def cmd_owners(args):
    reg = ARCHIVE / "atlas/owner_caps.tsv"
    if not reg.is_file():
        die("缺 atlas/owner_caps.tsv")
    with open(reg, "r", encoding="utf-8-sig", newline="") as f:
        rows = list(csv.DictReader(f, delimiter="\t"))
    q = (args.tag or "").lower()
    for r in rows:
        hay = " ".join(r.values()).lower()
        if q and q not in hay:
            continue
        print("%-48s rows=%-3s %s" % (r.get("owner_tag"), r.get("implemented_rows"), r.get("family_file")))
        print("    入口: %s" % r.get("entry_hint"))
        print("    要点: %s" % r.get("notes"))
        print("    例:   %s" % r.get("example_rows"))
    return 0


def main(argv=None):
    argv = argv if argv is not None else sys.argv[1:]
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")
    except Exception:
        pass
    ap = argparse.ArgumentParser(prog="wf_rulecard.py", description="D4 原版规则档案：规则卡生成 / 反编译锚点查询 / 校验")
    ap.add_argument("--version", action="version", version=VERSION)
    sub = ap.add_subparsers(dest="cmd")
    p = sub.add_parser("show", help="看某张卡（或单个 row_uid/模板）的规则卡")
    p.add_argument("key")
    p.add_argument("--out", help="写入文件（默认打印 stdout）")
    p.set_defaults(func=cmd_show)
    p = sub.add_parser("row", help="同 show <row_uid>")
    p.add_argument("key")
    p.add_argument("--out")
    p.set_defaults(func=cmd_show)
    p = sub.add_parser("decomp", help="按代码/枚举名/关键词查已登记的反编译锚点")
    p.add_argument("query")
    p.add_argument("--show", action="store_true", help="显示反编译原文片段（长）")
    p.set_defaults(func=cmd_decomp)
    p = sub.add_parser("find", help="在 clean C# 工程（或 --ghidra）里按字面/正则找符号")
    p.add_argument("text")
    p.add_argument("--regex", action="store_true")
    p.add_argument("--ghidra", action="store_true")
    p.add_argument("--file", help="只搜一个文件（相对根）")
    p.add_argument("--max", type=int, default=30)
    p.set_defaults(func=cmd_find)
    p = sub.add_parser("pending", help="未开工行按 ca/trigger/批/组合 聚合")
    p.add_argument("--status", default="未开工")
    p.add_argument("--by", choices=["ca", "trigger", "batch", "pair", "shape", "canon", "family"], default="ca")
    p.add_argument("--top", type=int, default=15)
    p.add_argument("--uids", action="store_true", help="canon/family 时在每个簇下列出成员 row_uid（最多 16 个）")
    p.set_defaults(func=cmd_pending)
    p = sub.add_parser("scaffold", help="v0.7.0：从 live truth 生成新 owner 脚手架草稿（形状快照+闸+计数+断言骨架；不含语义）")
    p.add_argument("key", help="卡号，或 row_uid（取卡号部分）")
    p.add_argument("--owner", help="owner 短名（PascalCase 用；缺省取卡号字母数字）")
    p.add_argument("--out", help="输出目录（缺省 _tmp_view/s485_scaffold/<Owner>/）")
    p.add_argument("--family", action="store_true", help="v0.7.1：key 为卡号时按该卡 pending 行所属完整 canon 簇生成一表多卡家族草稿")
    p.set_defaults(func=cmd_scaffold)
    p = sub.add_parser("verify", help="校验指纹/枚举名/模板索引/锚点/冒烟解码")
    p.add_argument("--verbose", action="store_true")
    p.set_defaults(func=cmd_verify)
    p = sub.add_parser("export", help="批量导出规则卡：每卡一个 md + index.tsv（可按状态筛选）")
    p.add_argument("--out", required=True, help="输出目录（建议 _tmp_view/s480_rulecard/<子目录>）")
    p.add_argument("--status", default="", help="只导出 row_status 以该前缀开头的卡（空=全部；如 未开工）")
    p.set_defaults(func=cmd_export)
    p = sub.add_parser("src", help="只读打印反编译片段：src <file> start end [--clean]；文件名不存在时列候选")
    p.add_argument("file")
    p.add_argument("start", type=int)
    p.add_argument("end", type=int, nargs="?", default=0)
    p.add_argument("--clean", action="store_true", help="读 cpp2il 可读 C# 而不是 Ghidra（注意部分为空壳）")
    p.set_defaults(func=cmd_src)
    p = sub.add_parser("owners", help="查已落地 owner 能力登记表 atlas/owner_caps.tsv（可按标签/文件/关键词筛）")
    p.add_argument("tag", nargs="?", default="")
    p.set_defaults(func=cmd_owners)
    p = sub.add_parser("runtime", help="v0.6.0：cards_engine.json 运行期投影预览（triggerAbilityIndices/abilityTargetCriteria/unitConditions/abilityDamage 等）")
    p.add_argument("key")
    p.add_argument("--out")
    p.add_argument("--json", action="store_true", help="v0.7.1：机读 JSON（机读投影，供生成器/断言矩阵消费）")
    p.set_defaults(func=cmd_runtime)
    args = ap.parse_args(argv)
    if not getattr(args, "func", None):
        ap.print_help()
        return 2
    return args.func(args) or 0


if __name__ == "__main__":
    raise SystemExit(main())
