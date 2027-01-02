// RuleCore.Primitives_PilotTruth.cs — M1-06b 共享 helper 中性化（会话517 · 线E）· truth DTO「中性载荷」谓词
//
// 纯结构搬移：PilotTruth*Neutral 系列自 StructuredAbilityPilot.cs（旧 pilot15 白名单宿主）原样整段迁出（同 partial 类 RuleCore）。
//   · PilotTruthCriteriaNeutral ← 原 :123-137 · PilotTruthBuffNeutral ← 原 :139-152 · PilotTruthDamageNeutral ← 原 :154-159
//   · PilotTruthHealNeutral ← 原 :161-164 · PilotTruthHandBuffNeutral ← 原 :166-170 · PilotTruthManaNeutral ← 原 :172-178
//   · PilotTruthSummonNeutral ← 原 :180-188（连续整段 :123-188，含两处 JsonUtility 语义注释）
// 被 AtomEngine 与几乎所有 AtomComposer handler 帧调用（判断行里附带载荷是否中性）；旧名/调用点零改动。
// 旧宿主只留一行指针注释；其 15 卡白名单表、形状闸、TryGetStructuredPilotPlan、派发逻辑原样不动。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        static bool PilotTruthCriteriaNeutral(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return true;
            return c.targetsAffected == 0 && c.friendlyUnits == 0 && c.enemyUnits == 0 && c.includeHero == 0
                && c.includeMinions == 0 && c.includeSpells == 0 && c.includeWhispers == 0 && c.includeWeapons == 0
                && c.includeRemnants == 0 && c.includeHeroParts == 0 && c.includeSelf == 0 && c.excludeNotSelf == 0
                && c.excludeSimilarCards == 0 && c.excludeTargetted == 0 && c.excludeFriendlyHero == 0
                && c.excludeEnemyHero == 0 && c.chosenArmy == 0 && c.armyFilter == 0 && c.keywordFilter == 0
                && c.excludeRace == 0 && c.traitsFilter == 0 && c.conditionsFilter == 0 && c.excludeTrait == 0
                && c.excludeCondition == 0 && c.maxTargets == 0 && c.targetSelectMethod == 0 && c.attackFilter == 0
                && c.attackFilterOption == 0 && c.currentHealthFilter == 0 && c.currentHealthFilterOption == 0
                && c.manaCostFilter == 0 && c.manaCostFilterOption == 0 && c.rarityFilter == 0 && c.rarityFilterOption == 0
                && c.spellType == 0 && (c.filterSpecificCards == null || c.filterSpecificCards.Length == 0)
                && (c.excludeEnchantments == null || c.excludeEnchantments.Length == 0) && c.selectFromChooseResolution == 0;
        }

        static bool PilotTruthBuffNeutral(CardAbilitiesTruth.BuffDto b)
        {
            if (b == null) return true;
            // 白名单 15 例的 truth 均不导出 buff；若出现任何字段即不属于已审计形状 ⇒ 不接管。
            return b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilEndOfTurn == 0
                && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0
                && b.untilNextAttack == 0 && b.buffType == 0 && b.trait == 0 && b.traitValue == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0
                && b.rangeAttackValueOptions == 0 && b.armourChange == 0 && b.armourValueOptions == 0
                && b.healthChange == 0 && b.healthValueOptions == 0 && b.costChange == 0 && b.costValueOptions == 0
                && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0
                && b.daemonHostType == 0 && b.mutationType == 0 && string.IsNullOrEmpty(b.effectName)
                && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
        }

        // Unity JsonUtility 会把「JSON 里省略的可序列化对象」物化成非 null 的默认实例（不同于 .NET System.Text.Json 的 null）。
        // 所以这里必须按**字段值是否全默认**判，不能拿 `damage/heal/handBuff == null` 当「没有」——否则真 Unity 路径会把两例都拒掉。
        static bool PilotTruthDamageNeutral(CardAbilitiesTruth.DamageDto d)
        {
            return d == null || (d.valueOptions == 0 && d.minDamage == 0 && d.maxDamage == 0 && d.damageType == 0);
        }

        static bool PilotTruthHealNeutral(CardAbilitiesTruth.HealDto h)
        {
            return h == null || (h.valueOptions == 0 && h.minValue == 0 && h.maxValue == 0);
        }

        static bool PilotTruthHandBuffNeutral(CardAbilitiesTruth.HandBuffDto h)
        {
            return h == null || (h.playersAffected == 0 && h.limitedUses == 0 && h.numberOfUses == 0
                                 && PilotTruthCriteriaNeutral(h.targetCriteria) && PilotTruthBuffNeutral(h.cardEffect));
        }

        static bool PilotTruthManaNeutral(CardAbilitiesTruth.ManaBuffDto m)
        {
            if (m == null) return true;
            return m.manaAmount == 0 && m.friendlyPlayer == 0 && m.enemyPlayer == 0 && m.createMana == 0 && m.refillMana == 0
                && m.untilEndOfTurn == 0 && m.psychicMana == 0 && m.plasmaMana == 0 && m.spiritStoneMana == 0
                && m.faithMana == 0 && m.questPoints == 0;
        }

        // 会话 463：ca0 drawCard 的白名单行在 truth 里**没有 summon**。Unity JsonUtility 会把省略的嵌套对象物化成全零默认实例，
        // 所以「没有」必须与「有但全默认」等价；只要写了任何一位（含一个候选 id）就不是无载荷形状 ⇒ 整条不接管。
        static bool PilotTruthSummonNeutral(CardAbilitiesTruth.SummonDto sm)
        {
            if (sm == null) return true;
            if (sm.unitsToSummon != null && sm.unitsToSummon.Length > 0) return false;
            return sm.isForEnemy == 0 && sm.createAtPos == 0 && sm.moveToPos == 0 && sm.summonAllTargets == 0
                && sm.chooseCardInPlay == 0 && sm.keepEffects == 0 && sm.shouldRemoveFromCemetery == 0;
        }

    }
}
