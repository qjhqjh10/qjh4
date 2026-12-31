// gatekit selftest harness · 输入 stub（字段名/类型与产品 CardAbilitiesTruth.* DTO、CardDef.* / CardDatabase.AbilityBuffSpec 读到的投影一致）。
// 仅 net8 离线对拍用；不是产品源码，也不引用 RuleEngine。
using System.Collections.Generic;

namespace Gatekit
{
    // ── truth DTO 同形 stub（字段集 = gt_canon.py SCHEMAS，已与该工具对拍）──
    public class TruthPptr { public int m_FileID; public long m_PathID; }
    public class TruthEnchantment { public int m_FileID; public long m_PathID; }
    public class TruthDamage { public int valueOptions, minDamage, maxDamage, damageType; }
    public class TruthHeal { public int valueOptions, minValue, maxValue; }
    public class TruthManaBuff { public int manaAmount, friendlyPlayer, enemyPlayer, createMana, refillMana, untilEndOfTurn, psychicMana, plasmaMana, spiritStoneMana, faithMana, questPoints; }
    public class TruthSummon { public int isForEnemy; public string[] unitsToSummon; public int createAtPos, moveToPos, summonAllTargets, chooseCardInPlay, keepEffects, shouldRemoveFromCemetery; }
    public class TruthBuff
    {
        public int triggerEnchantAnim, extrinsic, extrinsicVariable, untilEndOfTurn, untilPlayerTurnStart, untilEnemyTurnStart, untilFollowingPlayerTurnStart, untilNextAttack;
        public int buffType, trait, traitValue, newRace;
        public int meleeAttackChange, meleeAttackValueOptions, rangeAttackChange, rangeAttackValueOptions, armourChange, armourValueOptions, healthChange, healthValueOptions;
        public int costChange, costValueOptions, randomValueChange, permanentBuff, doNotStack, markOfChaosType, daemonHostType, mutationType;
        public string effectName, effectText; public TruthPptr enchantment;
    }
    public class TruthCriteria
    {
        public int targetsAffected, friendlyUnits, enemyUnits, includeHero, includeMinions, includeSpells, includeWhispers, includeWeapons, includeRemnants, includeHeroParts, includeSelf;
        public int excludeNotSelf, excludeSimilarCards, excludeTargetted, excludeFriendlyHero, excludeEnemyHero, chosenArmy, armyFilter, keywordFilter, excludeRace, traitsFilter;
        public int conditionsFilter, excludeTrait, excludeCondition, maxTargets, targetSelectMethod, attackFilter, attackFilterOption, currentHealthFilter, currentHealthFilterOption;
        public int manaCostFilter, manaCostFilterOption, rarityFilter, rarityFilterOption, spellType, selectFromChooseResolution, playerTurn, countOptions, triggerIf, referenceValue;
        public string[] filterSpecificCards; public int[] excludeEnchantments; public TruthCriteria countCriteria;
    }
    public class TruthHandBuff { public TruthBuff cardEffect; public int playersAffected; public TruthCriteria targetCriteria; public int limitedUses, numberOfUses; }
    public class TruthLogic
    {
        public int chosenAbility, playersAffected, furtherMultiplier, chanceOfHappening, checkIfCasterInPlay;
        public TruthCriteria targetCriteria, multiplier; public TruthDamage damage; public TruthHeal heal; public TruthBuff buff; public TruthSummon summon; public TruthHandBuff handBuff; public TruthManaBuff manaBuff;
    }
    public class TruthAbility
    {
        public int trigger, triggerValue, priority, abilityContext, randomAbilityChoice;
        public TruthCriteria actingCardCriteria, targetCriteria, boardCriteria, multiCountCriteria; public TruthLogic[] logic;
    }
    public class TruthCard { public string id, name; public int cardType, targeted, hasActiveAbility, hasAlternativeAbility; public TruthAbility[] abilities; }

    // ── 运行期投影 stub（产品里由 CardDef / CardDatabase.AbilityBuffSpec 读到的同一批格）──
    public class RtRow { public int Ab, Lg, Trigger, TriggerValue, Ca, Pa; }
    public class RtCriteria
    {
        public int PlayerTurn, TargetsAffected, ChosenArmy, ArmyFilter, KeywordFilter, TraitsFilter, MaxTargets, TargetSelectMethod;
        public int AttackFilter, AttackFilterOption, CurrentHealthFilter, CurrentHealthFilterOption, ManaCostFilter, ManaCostFilterOption, RarityFilter, RarityFilterOption, SpellType;
        public int FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeSpells, IncludeWhispers, IncludeWeapons, IncludeRemnants, IncludeHeroParts, IncludeSelf;
        public int ExcludeNotSelf, ExcludeSimilarCards, ExcludeTargetted, ExcludeFriendlyHero, ExcludeEnemyHero, ExcludeRace, ExcludeTrait, SelectFromChooseResolution;
        public string[] FilterSpecificCardIds; public int[] ExcludeEnchantmentIds;
    }
    public class RtBuff
    {
        public int Ab, Lg; public bool IsHandBuff; public int BuffType, Trait, TraitValue, NewRace;
        public int MeleeAttackChange, MeleeAttackValueOptions, RangeAttackChange, RangeAttackValueOptions, ArmourChange, ArmourValueOptions, HealthChange, HealthValueOptions;
        public int CostChange, CostValueOptions, RandomValueChange, PermanentBuff, DoNotStack, MarkOfChaosType, DaemonHostType, MutationType, Extrinsic, ExtrinsicVariable;
        public int UntilEndOfTurn, UntilPlayerTurnStart, UntilEnemyTurnStart, UntilFollowingPlayerTurnStart, UntilNextAttack;
        public string EnchantmentId; public int EnchantmentPathId;
    }
    public class RtDamage { public int Ab, Lg, Min, Max, ValueOptions, Type; }
    public class RtHeal { public int Ab, Lg, Min, Max, ValueOptions; }
    public class RtMana { public int Ab, Lg, ManaAmount, FriendlyPlayer; }
    public class RtSummon { public int Ab, Lg, CreateAtPos, MoveToPos, SummonAllTargets, ChooseCardInPlay, KeepEffects, ShouldRemoveFromCemetery, IsForEnemy; public string[] UnitsToSummon; }
    public class RtCard
    {
        public int CardType, Targeted; public bool IsUnit;
        public RtRow[] TriggerRows; public bool TargetCritVersioned; public RtCriteria[] Criteria; public List<RtBuff> Buffs;
        public RtDamage[] Damage; public List<RtHeal> Heal; public List<RtMana> Mana; public RtSummon[] Summon;
        public bool HasAbilityDamage, HasAbilityHeal, HasAbilityManaBuff, HasAbilitySummon, HealSolePresent, ManaSolePresent;
        public bool ActingVersioned; public int ActingRowCount; public bool ActingRow0Present;
        public bool LevelVersioned; public int LevelRowCount; public bool LevelRow0Present;
        public bool ConditionsVersioned; public int ConditionsCount; public bool[] TargetConditions;
    }
}
