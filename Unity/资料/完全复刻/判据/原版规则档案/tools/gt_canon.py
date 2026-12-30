# -*- coding: utf-8 -*-
"""gt_canon.py — RuleCore.GtCanonAbility / GtCanonLogic 的只读 Python 对等实现。

来源：会话480 UM82 子代理 `_tmp_view/s480_um82_agent/tools/canon_emu.py`（已用会话479 T9 三张卡
ASH43/ASH46/GOF41 与 TAU42 等已落地快照串逐字校准），主对话提升进规则档案工具，供所有规则卡/子代理直接读
canonical 快照串，不必每个 owner 重写序列化器。

口径（逐字照 C# StructuredAbility_GatedTrait.cs:191-263 GtCanonValue/GtCanonAbility/GtCanonLogic）：
  · 反射 DTO public 实例字段，按字段名 ordinal 排序；值为 null 的跳过；全空对象/数组 → null；顶层全空 → null。
  · int/long ==0 → null；string null/空 → null，否则加双引号并转义 \\ 与 "；数组为空或元素全 null → null。
  · Ability 跳过 logic；Logic 走 LogicDto 全套（含所有嵌套 DTO）。
  · 字段集必须与 Data/CardAbilitiesTruth.cs 的 DTO 对齐；该文件改字段时本文件需同步（verify 含已知快照串校准）。
"""
from __future__ import annotations

CRIT = {
    'targetsAffected': 'int', 'friendlyUnits': 'int', 'enemyUnits': 'int', 'includeHero': 'int', 'includeMinions': 'int',
    'includeSpells': 'int', 'includeWhispers': 'int', 'includeWeapons': 'int', 'includeRemnants': 'int', 'includeHeroParts': 'int',
    'includeSelf': 'int', 'excludeNotSelf': 'int', 'excludeSimilarCards': 'int', 'excludeTargetted': 'int', 'excludeFriendlyHero': 'int',
    'excludeEnemyHero': 'int', 'chosenArmy': 'int', 'armyFilter': 'int', 'keywordFilter': 'int', 'excludeRace': 'int', 'traitsFilter': 'int',
    'conditionsFilter': 'int', 'excludeTrait': 'int', 'excludeCondition': 'int', 'maxTargets': 'int', 'targetSelectMethod': 'int',
    'attackFilter': 'int', 'attackFilterOption': 'int', 'currentHealthFilter': 'int', 'currentHealthFilterOption': 'int',
    'manaCostFilter': 'int', 'manaCostFilterOption': 'int', 'rarityFilter': 'int', 'rarityFilterOption': 'int', 'spellType': 'int',
    'filterSpecificCards': ('arr', 'str'), 'excludeEnchantments': ('arr', 'int'), 'selectFromChooseResolution': 'int',
    'playerTurn': 'int', 'countOptions': 'int', 'triggerIf': 'int', 'referenceValue': 'int', 'countCriteria': ('obj', 'COUNT'),
}
COUNT = {k: CRIT[k] for k in list(CRIT.keys())[:36]}
COUNT.update({'filterSpecificCards': ('arr', 'str'), 'excludeEnchantments': ('arr', 'int'), 'selectFromChooseResolution': 'int'})
DMG = {'valueOptions': 'int', 'minDamage': 'int', 'maxDamage': 'int', 'damageType': 'int'}
HEAL = {'valueOptions': 'int', 'minValue': 'int', 'maxValue': 'int'}
PPTR = {'m_FileID': 'int', 'm_PathID': 'long'}
BUFF = {
    'triggerEnchantAnim': 'int', 'extrinsic': 'int', 'extrinsicVariable': 'int', 'untilEndOfTurn': 'int', 'untilPlayerTurnStart': 'int',
    'untilEnemyTurnStart': 'int', 'untilFollowingPlayerTurnStart': 'int', 'untilNextAttack': 'int', 'buffType': 'int', 'trait': 'int',
    'traitValue': 'int', 'newRace': 'int', 'meleeAttackChange': 'int', 'meleeAttackValueOptions': 'int', 'rangeAttackChange': 'int',
    'rangeAttackValueOptions': 'int', 'armourChange': 'int', 'armourValueOptions': 'int', 'healthChange': 'int', 'healthValueOptions': 'int',
    'costChange': 'int', 'costValueOptions': 'int', 'randomValueChange': 'int', 'permanentBuff': 'int', 'doNotStack': 'int',
    'markOfChaosType': 'int', 'daemonHostType': 'int', 'mutationType': 'int', 'effectName': 'str', 'effectText': 'str',
    'enchantment': ('obj', 'PPTR'),
}
SUMMON = {'isForEnemy': 'int', 'unitsToSummon': ('arr', 'str'), 'createAtPos': 'int', 'moveToPos': 'int', 'summonAllTargets': 'int',
          'chooseCardInPlay': 'int', 'keepEffects': 'int', 'shouldRemoveFromCemetery': 'int'}
HANDBUFF = {'cardEffect': ('obj', 'BUFF'), 'playersAffected': 'int', 'targetCriteria': ('obj', 'CRIT'), 'limitedUses': 'int', 'numberOfUses': 'int'}
MANA = {'manaAmount': 'int', 'friendlyPlayer': 'int', 'enemyPlayer': 'int', 'createMana': 'int', 'refillMana': 'int', 'untilEndOfTurn': 'int',
        'psychicMana': 'int', 'plasmaMana': 'int', 'spiritStoneMana': 'int', 'faithMana': 'int', 'questPoints': 'int'}
LOGIC = {'chosenAbility': 'int', 'playersAffected': 'int', 'furtherMultiplier': 'int', 'targetCriteria': ('obj', 'CRIT'), 'multiplier': ('obj', 'CRIT'),
         'damage': ('obj', 'DMG'), 'heal': ('obj', 'HEAL'), 'buff': ('obj', 'BUFF'), 'summon': ('obj', 'SUMMON'), 'handBuff': ('obj', 'HANDBUFF'),
         'manaBuff': ('obj', 'MANA'), 'chanceOfHappening': 'int', 'checkIfCasterInPlay': 'int'}
ABILITY = {'trigger': 'int', 'triggerValue': 'int', 'priority': 'int', 'abilityContext': 'int', 'randomAbilityChoice': 'int',
           'actingCardCriteria': ('obj', 'CRIT'), 'targetCriteria': ('obj', 'CRIT'), 'boardCriteria': ('obj', 'CRIT'), 'multiCountCriteria': ('obj', 'CRIT')}
SCHEMAS = {'CRIT': CRIT, 'COUNT': COUNT, 'DMG': DMG, 'HEAL': HEAL, 'PPTR': PPTR, 'BUFF': BUFF, 'SUMMON': SUMMON, 'HANDBUFF': HANDBUFF, 'MANA': MANA}


def canon_value(v, kind):
    if v is None:
        return None
    if isinstance(kind, tuple):
        k, sub = kind
        if k == 'obj':
            if not isinstance(v, dict):
                return None
            return canon_obj(v, SCHEMAS[sub])
        if k == 'arr':
            if not isinstance(v, list):
                return None
            items = [canon_value(x, sub) for x in v]
            items = [x for x in items if x is not None]
            return '[' + ','.join(items) + ']' if items else None
    if kind == 'str':
        s = v if isinstance(v, str) else None
        if not s:
            return None
        return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'
    if kind in ('int', 'long'):
        if isinstance(v, bool):
            return 'true' if v else None
        x = int(v)
        if x == 0:
            return None
        return str(x)
    raise ValueError(kind)


def canon_obj(d, schema):
    if not isinstance(d, dict):
        return None
    parts = []
    for name in sorted(schema.keys()):
        c = canon_value(d.get(name), schema[name])
        if c is not None:
            parts.append(name + '=' + c)
    parts.sort()
    return ';'.join(parts) if parts else None


def canon_ability(ab):
    """= RuleCore.GtCanonAbility(CardAbilitiesTruth.AbilityDto ab)：跳过 logic，其余字段按名排序。"""
    if not isinstance(ab, dict):
        return None
    return canon_obj(ab, ABILITY)


def canon_logic(lg):
    """= RuleCore.GtCanonLogic(LogicDto lg)。"""
    if not isinstance(lg, dict):
        return None
    return canon_obj(lg, LOGIC)
