// StructuredAbilityPilot.cs — 会话 462 · 真值旁表驱动的第一批结构化直派（最小竖切）
//
// 目标：为**显式白名单的卡 × 整条通道**建立唯一结构化 owner；其余卡/通道逐字走旧正文路。
// 当前白名单（只此两例，均以 cards_truth.json 的 abilities[].logic 为第一来源）：
//   · AM10 Cadian Standard Bearer：普通 trigger 0 / ca70 summonUnit → unitsToSummon=[AM5]
//       raw/反编译：AbilityLogic__PlayAbility.c:723-878 · 取卡 AbilityLogic__GetCardToSummon.c · 落位 AddSummonUnit。
//   · SW13 Wolf Guard Headtaker：普通 trigger 0 / ca100 createCardInHand → unitsToSummon=[SW5]
//       raw/反编译：AbilityLogic__PlayAbility.c:986-1037 · BattleManager.AddNewCardToHand。
// 执行体不自造第二套效果：从 truth DTO 建「仅含该真值行」的临时 CardDef 载荷视图与行索引，然后调用
// 现有 EnchantmentExecutor_B115 的实数执行器；它们内部再用 DeployFree / AddCardToHandWithinLimit 原子。
// 路由只替换旧 ResolveOps 的正文结算；触发信号/广播/队列道与其它尾部保持原状。⛔ 同一条通道禁止双跑。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal sealed class StructuredPilotPlan
        {
            public string CardId;
            public int Ca;
            public string SummonCardId;
            public CardAbilitiesTruth.LogicDto Logic;
            public int AbilityIndex;
            public int LogicIndex;
        }

        // 只供测试观察/复位；产品判断不读它们。
        public static int StructuredPilotExecutionsForTest { get; private set; }
        public static void ResetStructuredPilotForTest() { StructuredPilotExecutionsForTest = 0; }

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
            // 白名单两例的 truth 不导出 buff；若出现任何字段即不属于试点已知形状 ⇒ 不接管。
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

        /// <summary>
        /// 严格白名单 + truth 形状闸。只有全部条件成立才归结构化 owner；缺表、卡型不符或以后 truth 真变了形状
        /// 都返回 false，让整条通道仍走旧路（⛔ 不半读、不默认0补洞）。
        /// </summary>
        static bool TryGetStructuredPilotPlan(CardDef card, out StructuredPilotPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            bool isSummon = string.Equals(card.Id, "AM10", StringComparison.Ordinal);
            bool isCreate = string.Equals(card.Id, "SW13", StringComparison.Ordinal);
            if (!isSummon && !isCreate) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) return false;
            var ab = tc.abilities[0];
            if (ab == null || ab.trigger != 0 || ab.triggerValue != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!PilotTruthCriteriaNeutral(ab.actingCardCriteria) || !PilotTruthCriteriaNeutral(ab.targetCriteria)
                || !PilotTruthCriteriaNeutral(ab.boardCriteria) || !PilotTruthCriteriaNeutral(ab.multiCountCriteria)) return false;
            if (ab.logic == null || ab.logic.Length != 1) return false;
            var lg = ab.logic[0];
            if (lg == null) return false;
            int ca = isSummon ? 70 : 100;
            string targetId = isSummon ? "AM5" : "SW5";
            if (lg.chosenAbility != ca || lg.playersAffected != 10 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return false;
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthCriteriaNeutral(lg.targetCriteria) || !PilotTruthCriteriaNeutral(lg.multiplier)) return false;
            var sm = lg.summon;
            if (sm == null || sm.unitsToSummon == null || sm.unitsToSummon.Length != 1 || sm.unitsToSummon[0] != targetId) return false;
            if (sm.isForEnemy != 0 || sm.summonAllTargets != 0 || sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0) return false;
            // AM10 真值显式 createAtPos=14/moveToPos=14；SW13 真值省略这两个非执行字段（默认0，ca100 不读落位）。
            if (isSummon) { if (sm.createAtPos != 14 || sm.moveToPos != 14) return false; }
            else { if (sm.createAtPos != 0 || sm.moveToPos != 0) return false; }
            plan = new StructuredPilotPlan { CardId = card.Id, Ca = ca, SummonCardId = targetId, Logic = lg, AbilityIndex = 0, LogicIndex = 0 };
            return true;
        }

        /// <summary>关键词入口的唯一所有权判据：只拥有两张白名单卡的 `rally`（ThisCardPlayed=0）整条通道。</summary>
        internal static bool StructuredPilotOwnsKeyword(CardDef card, string keyword)
        {
            if (string.IsNullOrEmpty(keyword) || !string.Equals(keyword, KeywordTable.Rally, StringComparison.OrdinalIgnoreCase)) return false;
            StructuredPilotPlan p;
            return TryGetStructuredPilotPlan(card, out p);
        }

        /// <summary>数值触发入口的唯一所有权判据：只拥有两张白名单卡的 trigger 0。</summary>
        internal static bool StructuredPilotOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            if (triggerNumber != 0) return false;
            StructuredPilotPlan p;
            return TryGetStructuredPilotPlan(card, out p);
        }

        public static bool StructuredPilotOwnsKeywordForTest(CardDef card, string keyword) { return StructuredPilotOwnsKeyword(card, keyword); }
        public static bool StructuredPilotOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredPilotOwnsTriggerNumber(card, triggerNumber); }

        static CardDef BuildStructuredPilotTruthFacade(CardDef live, StructuredPilotPlan plan)
        {
            var sm = plan.Logic.summon;
            // 空 Desc / 空 keywords ⇒ 这个视图不构建任何正文解析产物；规则字段只装 truth 的 summonCriteria。
            var f = new CardDef(live.Id, live.Name, live.Type, "", live.Rarity, live.Faction, live.Cost, live.Attack, live.Health, live.RangedAttack,
                                keywords: null, fromOriginalPool: true, subtype: live.Subtype);
            f.AttachAbilitySummon(new[]
            {
                new CardDef.AbilitySummonSpec
                {
                    Ab = plan.AbilityIndex, Lg = plan.LogicIndex,
                    CreateAtPos = sm.createAtPos, MoveToPos = sm.moveToPos, SummonAllTargets = sm.summonAllTargets,
                    ChooseCardInPlay = sm.chooseCardInPlay, KeepEffects = sm.keepEffects, ShouldRemoveFromCemetery = sm.shouldRemoveFromCemetery,
                    IsForEnemy = sm.isForEnemy, UnitsToSummon = (string[])sm.unitsToSummon.Clone(),
                },
            });
            return f;
        }

        static int RunStructuredPilotPlan(BattleContext ctx, UnitState carrier, StructuredPilotPlan plan, UnitState chosen, UnitState acting, string by)
        {
            if (ctx == null || carrier == null || plan == null || carrier.Card == null) return 0;
            var facade = BuildStructuredPilotTruthFacade(carrier.Card, plan);
            var row = new CardDef.TriggerAbilityIndexSpec
            {
                Ab = plan.AbilityIndex, Lg = plan.LogicIndex, Trigger = 0, TriggerValue = 0, Ca = plan.Ca, Pa = plan.Logic.playersAffected,
                Fm = plan.Logic.furtherMultiplier, Mult = 0, Ta = -1,
            };
            StructuredPilotExecutionsForTest++;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ 结构化试点：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            // 复用既有真实 handler：不复制 DeployFree / AddCardToHandWithinLimit 的规则。
            if (plan.Ca == 70)
                return RunSummonUnitRowOfEnchantment(ctx, owner, carrier, facade, row, acting ?? carrier, chosen, by);
            if (plan.Ca == 100)
                return RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier, facade, row, acting ?? carrier, chosen, by);
            return 0;
        }

        /// <summary>关键词队列体内调用：只有 FireTriggerAt 已确认归结构化才进入。返回实际成功的动作数。</summary>
        internal static int ExecuteStructuredPilotKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            StructuredPilotPlan plan;
            if (!StructuredPilotOwnsKeyword(carrier != null ? carrier.Card : null, keyword) || !TryGetStructuredPilotPlan(carrier.Card, out plan)) return 0;
            return RunStructuredPilotPlan(ctx, carrier, plan, chosen, carrier, "结构化·" + plan.CardId + "·" + keyword);
        }

        /// <summary>数值触发队列体内调用：只有 trigger 0 白名单进入。</summary>
        internal static int ExecuteStructuredPilotTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            StructuredPilotPlan plan;
            if (triggerNumber != 0 || !StructuredPilotOwnsTriggerNumber(carrier != null ? carrier.Card : null, triggerNumber) || !TryGetStructuredPilotPlan(carrier.Card, out plan)) return 0;
            return RunStructuredPilotPlan(ctx, carrier, plan, target, acting, "结构化·" + plan.CardId + "·trigger0");
        }
    }
}
