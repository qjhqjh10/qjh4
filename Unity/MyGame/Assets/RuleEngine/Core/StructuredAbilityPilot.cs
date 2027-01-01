// StructuredAbilityPilot.cs — 会话 462 起 · 真值旁表驱动的结构化直派（显式白名单竖切）；会话 463 扩第 2 批
//
// 目标：为**显式白名单的卡 × 整条通道（truth ability 的 trigger）**建立唯一结构化 owner；其余卡/通道逐字走旧正文路。
// 当前白名单（15 张 = 462 的两张 + 463 按「同一路径、同一严格形状闸」扩的一族；均以 cards_truth.json 的 abilities[].logic 为第一来源）：
//   · ThisCardPlayed(0) / rally  —— 旧正文入口 `FireTriggerAt(..., rally)`（RuleCore.FireTriggerDeferred）：
//       AM10 ca70 → [AM5]（createAtPos/moveToPos=14） · SW13 ca100 → [SW5]（462 原两例）
//       TAU67 ca70 → [TAU67]（463：Rally: Deploy a Kroot Hound；同一次打出再造一张同名新实例）
//   · Artifice(560) / artifice —— 旧正文入口 `FireTriggerOnSide(..., KeywordTable.Artifice)` → `FireTriggerAt`：
//       SAU1  ca70 → [SAU1]                     SAU13 ca70 → [SAU1]（summonAllTargets=1、priority=3）
//       SAU69 ca70 → [SAU3]（createAtPos/moveToPos=14） · TL14 ca70 → [TL37]
//       GSC31 ca70 → [GSC5]（createAtPos=14；moveToPos 真值省略）
//   · ThisUnitDeath(80) / backlash —— 旧正文入口 `FireTriggerAt(..., KeywordTable.Backlash)`（CleanupDeaths）：
//       GOF83 ca70 → [GOF3]（createAtPos/moveToPos=14） · BL62 ca100 → [BL37] · SAU72 ca100 → [SAU49]
//   · Slay(120) / slay —— 旧正文入口 `FireTriggerAt(..., KeywordTable.Slay)`（RuleCore:6395）：
//       EC34 ca100 → [EC36] · DA8 ca0 drawCard（playersAffected=10 ⇒ 己方抽 1）
//   · Regiment(301) / regiment —— 旧正文入口 `FireMobOrRegimentOnSameSide` → `FireTriggerAt(..., regiment)`：
//       AM26 ca100 → [AM5]（abilityContext=40 由既有 EnqueueAbility 闸照旧消费）
//   · Strike(580) / strike —— 旧正文入口 `FireTriggerAt(..., KeywordTable.Strike)`（ResolveUnitAttacked）：
//       UM69 ca0 drawCard（playersAffected=10 ⇒ 己方抽 1）
//
// 纳入条件（缺一不纳；宁少勿错）：
//   ① 官方主池 unit，truth 的普通 abilities 恰一条、该 ability 的 logic 恰一行、trigger = 本卡唯一被接管的通道；
//   ② 整行形状与白名单表逐字段相等：除 chosenAbility/playersAffected=10/summon 外没有任何 damage/heal/buff/handBuff/manaBuff/
//      multiplier/targetCriteria/条件/概率/额外倍率；没有 choose / random 候选（summon.unitsToSummon 只有一个固定 id，
//      ca70 的 summonAllTargets=1 或 0 在这一个元素上都只得到同一张，取随机下标也不推进随机表：GetRandomInt(0,1) 不动游标）；
//   ③ 旧正文路实际解析出同语义的 ops（_tmp_view/s463_agents/_work_rule/ 审计；s462 audit462.json 的 triggers 计数 + scan_current.txt）：
//      全部是单条 deploy（1 个单位）或 create（1 张进手牌）或 draw 1；没有 condition/choose；truth ca 与手牌/场地去向一致；
//   ④ cards_engine 生成的 keywords 让旧入口真的以这个关键词调用 `FireTriggerAt`，本卡在旧路有正文可让路（否则 FireTriggerAt 的早闸就返回，不归本文件管）。
//   非空字段的消费方：
//      ca70  → `RunSummonUnitRowOfEnchantment`：summon 七格 + unitsToSummon 经 AbilitySummonSpec 消费；fm/mult 经 TryRepeats；pa=10 是闸值（执行器只看 owner）。
//      ca100 → `RunCreateCardInHandRowOfEnchantment`：同一份 AbilitySummonSpec；fm/mult；isForEnemy/位置由白名单保持真值默认。
//      ca0   → `RunDrawCardRowOfEnchantment`：row.Pa=10（自方）× row.Fm(缺省⇒1) × row.Mult=0（any⇒1）；无任何附加载荷。
//   执行体不自造第二套效果：从 truth DTO 建「仅含该真值行」的临时 CardDef 载荷视图与行索引，然后调用现有 EnchantmentExecutor_B115 的实数执行器；
//   它们内部再用 DeployFree / AddCardToHandWithinLimit / Draw 原子。路由只替换旧 ResolveOps 的正文结算；触发信号/广播/队列道与其它尾部保持原状。⛔ 同一条通道禁止双跑。
//   ⚠️ 本文件不是「全卡结构化完成」：主池 1621 普通行里仍只有下列 15 行被接管；其余 ca/触发/criteria/随机/选择/条件都走旧路。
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
            public int TriggerNumber;
            public string Keyword;
            public string SummonCardId;
            public CardAbilitiesTruth.LogicDto Logic;
            public int AbilityIndex;
            public int LogicIndex;
        }

        /// <summary>白名单表的一行：只登记「卡 × 通道」与审计快照里该 truth 行的精确形状；载荷执行值仍从 truth DTO 读出再逐项与本表核对。</summary>
        sealed class StructuredPilotWhitelistRow
        {
            public string CardId;
            public int TriggerNumber;
            public string Keyword;
            public int Ca;
            /// <summary>ca70/ca100：唯一候选卡 id；ca0 抽牌：null。</summary>
            public string TargetCardId;
            /// <summary>truth 省略的数值字段会被 DTO 读成 0；这里记的是「同一份 cards_truth.json 导出的 DTO 值」。</summary>
            public int CreateAtPos;
            public int MoveToPos;
            public int SummonAllTargets;
            public int AbilityContext;
            public int Priority;
        }

        static StructuredPilotWhitelistRow StructuredPilotRow(string id, int trigger, string keyword, int ca, string target,
                                                               int createAtPos = 0, int moveToPos = 0, int summonAllTargets = 0,
                                                               int abilityContext = 0, int priority = 0)
        {
            return new StructuredPilotWhitelistRow
            {
                CardId = id, TriggerNumber = trigger, Keyword = keyword, Ca = ca, TargetCardId = target,
                CreateAtPos = createAtPos, MoveToPos = moveToPos, SummonAllTargets = summonAllTargets,
                AbilityContext = abilityContext, Priority = priority,
            };
        }

        /// <summary>
        /// 会话 463 的显式「卡 × 通道」白名单（唯一一份）。前两行是 462 原两例；其余 13 行只按同一严格形状闸扩入，
        /// 每一行的 Desc↔truth 对照、旧路 op、目标卡身份见 `_tmp_view/s463_agents/rule_structured_b2.md` §2/§3。
        /// ⛔ 别在这里按名字/前缀/通配批量放行；新增一行必须先给出同等证据。
        /// </summary>
        static StructuredPilotWhitelistRow FindStructuredPilotWhitelistRow(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            switch (id)
            {
                // ── 会话 462 原两例（行为不变） ────────────────────────────────────────────────
                case "AM10":  return StructuredPilotRow("AM10",   0, KeywordTable.Rally,     70, "AM5",  createAtPos: 14, moveToPos: 14);
                case "SW13":  return StructuredPilotRow("SW13",   0, KeywordTable.Rally,    100, "SW5");
                // ── 会话 463 · ThisCardPlayed(0) rally：ca70 固定单体 ──────────────────────────
                case "TAU67": return StructuredPilotRow("TAU67",  0, KeywordTable.Rally,     70, "TAU67");
                // ── 会话 463 · Artifice(560)：ca70 固定单体（巧技）─────────────────────────────
                case "SAU1":  return StructuredPilotRow("SAU1", 560, KeywordTable.Artifice,  70, "SAU1");
                case "SAU13": return StructuredPilotRow("SAU13",560, KeywordTable.Artifice,  70, "SAU1",  summonAllTargets: 1, priority: 3);
                case "SAU69": return StructuredPilotRow("SAU69",560, KeywordTable.Artifice,  70, "SAU3",  createAtPos: 14, moveToPos: 14);
                case "TL14":  return StructuredPilotRow("TL14", 560, KeywordTable.Artifice,  70, "TL37");
                case "GSC31": return StructuredPilotRow("GSC31",560, KeywordTable.Artifice,  70, "GSC5",  createAtPos: 14);
                // ── 会话 463 · ThisUnitDeath(80) backlash：阵亡触发（载体照旧由 FireTriggerAt 的既有生命周期闸放行）──
                case "GOF83": return StructuredPilotRow("GOF83", 80, KeywordTable.Backlash,  70, "GOF3",  createAtPos: 14, moveToPos: 14);
                case "BL62":  return StructuredPilotRow("BL62",  80, KeywordTable.Backlash, 100, "BL37");
                case "SAU72": return StructuredPilotRow("SAU72", 80, KeywordTable.Backlash, 100, "SAU49");
                // ── 会话 463 · Slay(120)：ca100 进手牌 / ca0 自方抽 1 ──────────────────────────
                case "EC34":  return StructuredPilotRow("EC34", 120, KeywordTable.Slay,     100, "EC36");
                case "DA8":   return StructuredPilotRow("DA8",  120, KeywordTable.Slay,       0, null);
                // ── 会话 463 · Regiment(301) / Strike(580) ────────────────────────────────────
                case "AM26":  return StructuredPilotRow("AM26", 301, KeywordTable.Regiment, 100, "AM5", abilityContext: 40);
                case "UM69":  return StructuredPilotRow("UM69", 580, KeywordTable.Strike,     0, null);
                default: return null;
            }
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

        /// <summary>
        /// 严格白名单 + truth 形状闸。只有全部条件成立才归结构化 owner；缺表、卡型不符或以后 truth 真变了形状
        /// 都返回 false，让整条通道仍走旧路（⛔ 不半读、不默认0补洞）。
        /// </summary>
        static bool TryGetStructuredPilotPlan(CardDef card, out StructuredPilotPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var w = FindStructuredPilotWhitelistRow(card.Id);
            if (w == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1) return false;
            var ab = tc.abilities[0];
            // priority：truth 只导出非默认值（默认 1 不落键 ⇒ DTO 读 0）；这里比的是 DTO 读出的导出值。它只影响既有入队道，结构化执行器不读。
            if (ab == null || ab.trigger != w.TriggerNumber || ab.triggerValue != 0 || ab.abilityContext != w.AbilityContext
                || ab.randomAbilityChoice != 0 || ab.priority != w.Priority) return false;
            if (!PilotTruthCriteriaNeutral(ab.actingCardCriteria) || !PilotTruthCriteriaNeutral(ab.targetCriteria)
                || !PilotTruthCriteriaNeutral(ab.boardCriteria) || !PilotTruthCriteriaNeutral(ab.multiCountCriteria)) return false;
            if (ab.logic == null || ab.logic.Length != 1) return false;
            var lg = ab.logic[0];
            if (lg == null) return false;
            // 15 行全部 playersAffected=10、furtherMultiplier 缺省0（不放大遍数）、无概率/入场条件，且除本族载荷外全空。
            if (lg.chosenAbility != w.Ca || lg.playersAffected != 10 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return false;
            if (!PilotTruthDamageNeutral(lg.damage) || !PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !PilotTruthCriteriaNeutral(lg.targetCriteria) || !PilotTruthCriteriaNeutral(lg.multiplier)) return false;
            if (w.Ca == 0)
            {
                // ca0 drawCard：truth 行只有 {chosenAbility:0, playersAffected:10}；任何 summon/mana/handBuff/… 残留都不纳。
                if (!PilotTruthSummonNeutral(lg.summon)) return false;
                plan = new StructuredPilotPlan { CardId = card.Id, Ca = 0, TriggerNumber = w.TriggerNumber, Keyword = w.Keyword, SummonCardId = null, Logic = lg, AbilityIndex = 0, LogicIndex = 0 };
                return true;
            }
            if (w.TargetCardId == null || (w.Ca != 70 && w.Ca != 100)) return false;
            var sm = lg.summon;
            if (sm == null || sm.unitsToSummon == null || sm.unitsToSummon.Length != 1 || sm.unitsToSummon[0] != w.TargetCardId) return false;
            if (sm.isForEnemy != 0 || sm.summonAllTargets != w.SummonAllTargets || sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0) return false;
            // 463 的 ca70 既有真值：AM10 显式 14/14；TAU67/SAU1 等省略=0 self；GSC31 只写 createAtPos=14、moveToPos 省略=0（表演取起点，不参与落点）。
            // ca100 真值全部省略落位（0/0，ca100 不读）。逐张对照白名单表，值漂移就拒绝接管。
            if (sm.createAtPos != w.CreateAtPos || sm.moveToPos != w.MoveToPos) return false;
            plan = new StructuredPilotPlan { CardId = card.Id, Ca = w.Ca, TriggerNumber = w.TriggerNumber, Keyword = w.Keyword, SummonCardId = w.TargetCardId, Logic = lg, AbilityIndex = 0, LogicIndex = 0 };
            return true;
        }

        static bool StructuredPilotKeywordMatchesPlan(string keyword, StructuredPilotPlan plan)
        {
            if (string.IsNullOrEmpty(keyword) || plan == null || string.IsNullOrEmpty(plan.Keyword)) return false;
            return string.Equals(keyword, plan.Keyword, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>关键词入口的唯一所有权判据：卡在白名单，且请求的关键词正是该卡 truth 行的 trigger 所对应的队列入口。</summary>
        internal static bool StructuredPilotOwnsKeyword(CardDef card, string keyword)
        {
            StructuredPilotPlan p;
            return TryGetStructuredPilotPlan(card, out p) && StructuredPilotKeywordMatchesPlan(keyword, p);
        }

        /// <summary>数值触发入口的唯一所有权判据：卡在白名单，且 triggerNumber 正是该卡 truth 行的 trigger。
        /// （462 只认 0；463 随白名单扩到 560/80/120/301/580。两者都来自同一份 plan，不可能一张卡被两个通道各跑一次。）</summary>
        internal static bool StructuredPilotOwnsTriggerNumber(CardDef card, int triggerNumber)
        {
            StructuredPilotPlan p;
            return TryGetStructuredPilotPlan(card, out p) && p.TriggerNumber == triggerNumber;
        }

        public static bool StructuredPilotOwnsKeywordForTest(CardDef card, string keyword) { return StructuredPilotOwnsKeyword(card, keyword); }
        public static bool StructuredPilotOwnsTriggerForTest(CardDef card, int triggerNumber) { return StructuredPilotOwnsTriggerNumber(card, triggerNumber); }

        static CardDef BuildStructuredPilotTruthFacade(CardDef live, StructuredPilotPlan plan)
        {
            // 空 Desc / 空 keywords ⇒ 这个视图不构建任何正文解析产物；规则字段只装 truth 的 summonCriteria（ca0 drawCard 无载荷需要挂）。
            var f = new CardDef(live.Id, live.Name, live.Type, "", live.Rarity, live.Faction, live.Cost, live.Attack, live.Health, live.RangedAttack,
                                keywords: null, fromOriginalPool: true, subtype: live.Subtype);
            if (plan.Ca == 70 || plan.Ca == 100)
            {
                var sm = plan.Logic.summon;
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
            }
            return f;
        }

        static int RunStructuredPilotPlan(BattleContext ctx, UnitState carrier, StructuredPilotPlan plan, UnitState chosen, UnitState acting, string by)
        {
            if (ctx == null || carrier == null || plan == null || carrier.Card == null) return 0;
            var facade = BuildStructuredPilotTruthFacade(carrier.Card, plan);
            var row = new CardDef.TriggerAbilityIndexSpec
            {
                Ab = plan.AbilityIndex, Lg = plan.LogicIndex, Trigger = plan.TriggerNumber, TriggerValue = 0, Ca = plan.Ca, Pa = plan.Logic.playersAffected,
                Fm = plan.Logic.furtherMultiplier, Mult = 0, Ta = -1,
            };
            StructuredPilotExecutionsForTest++;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) { ctx.Log("⚠️ 结构化试点：" + carrier.Name + " 找不到 owner ⇒ 本行不结算"); return 0; }
            // 复用既有真实 handler：不复制 DeployFree / AddCardToHandWithinLimit / Draw 的规则。
            // 阵亡触发（backlash）也从同一个 carrier.OwnerSeat 取归属：UnitState.OwnerSeat 的既有契约就是「离场后仍保留座位」（见其 doc）。
            if (plan.Ca == 70)
                return RunSummonUnitRowOfEnchantment(ctx, owner, carrier, facade, row, acting ?? carrier, chosen, by);
            if (plan.Ca == 100)
                return RunCreateCardInHandRowOfEnchantment(ctx, owner, carrier, facade, row, acting ?? carrier, chosen, by);
            if (plan.Ca == 0)
                return RunDrawCardRowOfEnchantment(ctx, owner, carrier, facade, row, by);
            return 0;
        }

        /// <summary>关键词队列体内调用：只有 FireTriggerAt 已确认归结构化才进入。返回实际成功的动作数。</summary>
        internal static int ExecuteStructuredPilotKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, MobEvent300Snapshot mobEvent = null)
        {
            if (carrier == null) return 0;
            // 🆕 会话516 · actduty：主动能力帧 ActiveAbilityFrame（duty 固定伤/晕封闭形；非战术正文帧，只在这里由真实关键词队列体进入）。命中即返回 fired，旧文本 ResolveOps 不跑。
            int activeAtomFired;
            if (TryExecuteActiveAtomKeyword(ctx, carrier, keyword, chosen, out activeAtomFired)) return activeAtomFired;
            int laReanimKwFired;
            if (TryExecuteLineAReanimateUnitKeyword(ctx, carrier, keyword, chosen, out laReanimKwFired)) return laReanimKwFired;
            // 🆕 会话485 · B485-GOF79：GOF79 Beast Snagga Boy trigger0(Rally)+boardCriteria(己方 Beast≥1) → ca40 buffSelf 永久近战+1（自有白名单/整卡+运行期投影闸/独立计数；命中即返回，不与旧正文双发；漂移/闸不可判定 ⇒ false 原样下落）。
            int gof79Fired;
            if (TryExecuteStructuredGof79Keyword(ctx, carrier, keyword, chosen, out gof79Fired)) return gof79Fired;
            // 🆕 会话482 · B482-B：GOF97 Gargantuan Squiggoth abilities[1] trigger0 Rally → ca130 stun 两行（自有白名单/整卡+运行期形状闸/独立计数；命中即返回，不与旧正文双发；漂移 ⇒ false 原样下落）。
            int rally97Fired;
            if (TryExecuteStructuredRally97Keyword(ctx, carrier, keyword, chosen, out rally97Fired)) return rally97Fired;
            // 🆕 会话480 · B13：trigger145 Codex → ca260 模板立即触发（UM82 单行；自有白名单/严格形状闸/模板 token 闸/计数；命中即返回，不与后续 owner / 旧正文双发；形状漂移 ⇒ false 原样下落）。
            int codex145Fired;
            if (TryExecuteStructuredCodex145Keyword(ctx, carrier, keyword, chosen, out codex145Fired)) return codex145Fired;
            // 🆕 会话479 · T10：trigger300 Mob 最同构永久 addStats 两行（自有白名单/严格形状闸/计数；快照入参供 TruthAbilityGate 与目标池）。命中即返回，不与后续 owner 双发。
            int mob300Fired;
            if (TryExecuteStructuredMob300Keyword(ctx, carrier, keyword, mobEvent, out mob300Fired)) return mob300Fired;
            // 🆕 会话480 · B02：GOF97 Gargantuan Squiggoth trigger300 Mob → ca10 固定 1 点全体敌方伤害（自有单行白名单/整卡+ability 严格形状闸/快照入参；命中即返回，不与旧正文双发；形状或闸 Unsupported ⇒ false 原样下落）。
            int mob97Fired;
            if (TryExecuteStructuredMob97Keyword(ctx, carrier, keyword, mobEvent, out mob97Fired)) return mob97Fired;
            // 🆕 会话477 · W8：带 ability 级闸门的纯 addTrait（白名单 10 行；闸可判定才认领，Reject 认领并 0 效果，Unsupported 落回既有链）。
            int gtFired;
            if (TryExecuteStructuredGatedTraitKeyword(ctx, carrier, keyword, chosen, out gtFired)) return gtFired;
            // 🆕 会话479 · W8-R3a：带 ability 级闸门的控制/离场关键词行（GSC25 ambush670→destroy / TL17 strike580→stun；自有白名单/计数/严格形状闸；闸可判定才认领，Reject 认领并 0 效果，Unsupported 落回既有链）。
            int gcr3Fired;
            if (TryExecuteStructuredGatedControlR3Keyword(ctx, carrier, keyword, chosen, out gcr3Fired)) return gcr3Fired;
            // 🆕 会话477 · W6 B05-A：控制/离场（stun 3 + destroy 3 + recall 1；自己的严格形状闸；命中即返回，不落旧任何族）。
            if (StructuredControlClaimsKeyword(carrier.Card, keyword, chosen)) return ExecuteStructuredControlKeyword(ctx, carrier, keyword, chosen);
            // 🆕 会话476 · B11-A：active 固定直伤（duty/ferocity 4 行；自己的严格形状闸；命中即返回，不落旧任何族）。
            if (StructuredActiveDamageOwnsKeyword(carrier.Card, keyword)) return ExecuteStructuredActiveDamageKeyword(ctx, carrier, keyword, chosen);
            StructuredPilotPlan plan;
            if (TryGetStructuredPilotPlan(carrier.Card, out plan) && StructuredPilotKeywordMatchesPlan(keyword, plan))
                return RunStructuredPilotPlan(ctx, carrier, plan, chosen, carrier, "结构化·" + plan.CardId + "·" + keyword);
            // 🆕 会话469 · B02：白名单 15 例未命中 ⇒ 交伤害/治疗族入口（自己的严格形状闸；不归它管的卡返回 0，与原行为一致）。
            // 会话474 · B03 波1：属性/费用数值增益族（自己的严格形状闸；未命中返回 0 再交 B02）。
            // 🆕 会话476 · B04 W2：buffType3 addTrait 族（永久 29 + 限时 12；先问本波 owner，命中即单 owner；未命中/漂移返回 false 再落既有链）。
            if (StructuredTraitBuffOwnsKeyword(carrier.Card, keyword)) return ExecuteStructuredTraitBuffKeyword(ctx, carrier, keyword, chosen);
            // 会话475 · B03 波2：限时 addStats 族（先问本波 owner；未命中/漂移返回 false 再落波1；各自严格形状闸、互斥）。
            if (StructuredTimedStatBuffOwnsKeyword(carrier.Card, keyword)) return ExecuteStructuredTimedStatBuffKeyword(ctx, carrier, keyword, chosen);
            if (StructuredStatCostBuffOwnsKeyword(carrier.Card, keyword)) return ExecuteStructuredStatCostBuffKeyword(ctx, carrier, keyword, chosen);
            // 🆕 会话475 · B03 费用子波（buffType2 changeCost；独立白名单/计数；未命中返回 0 再交 B02）。
            if (StructuredCostBuffOwnsKeyword(carrier.Card, keyword)) return ExecuteStructuredCostBuffKeyword(ctx, carrier, keyword, chosen);
            // 会话476 · W4 B07-A：资源族（rally→任务点等）关键词回退（未命中返回 0 再交 B02/B06）。
            if (StructuredManaHandBuffOwnsKeyword(carrier.Card, keyword)) return ExecuteStructuredManaHandBuffKeyword(ctx, carrier, keyword, chosen);
            // 🆕 会话474 · B06 波2：B02/B03 也未命中（返回值 0）⇒ 交抽牌/牌库流转族的关键词路定向抽牌入口（自己的严格形状闸；不归它管的卡返回 0）。
            int dh = ExecuteStructuredDamageHealKeyword(ctx, carrier, keyword, chosen);
            if (dh != 0) return dh;
            int dd = ExecuteStructuredDrawDeckKeyword(ctx, carrier, keyword, chosen);
            if (dd != 0) return dd;
            // 🆕 会话492 · 可组合原子引擎 v1（形状驱动、不认卡号）：既有 owner 全未命中后由它接；不归它管的返回 false 保持原返回值 0。
            int atomFired;
            if (TryExecuteStructuredAtomKeyword(ctx, carrier, keyword, chosen, out atomFired)) return atomFired;
            // 会话512 续 · 通用触发帧注册表（trigger690 Teleport 等一次性兵种事件帧）：全部旧 owner 之后问新帧；不认领返回 false 保持原返回值 0。
            int atomTriggerFrameFired;
            if (AtomTriggerFramesTryExecuteKeyword(ctx, carrier, keyword, out atomTriggerFrameFired)) return atomTriggerFrameFired;
            return 0;
        }

        /// <summary>数值触发队列体内调用：只有 triggerNumber == 该卡 truth 行的 trigger 才进入（462 的 0 与 463 的 560/80/120/301/580 同一判据）。</summary>
        internal static int ExecuteStructuredPilotTrigger(BattleContext ctx, UnitState carrier, int triggerNumber, UnitState acting, UnitState target)
        {
            if (carrier == null) return 0;
            int laReanimTrgFired;
            if (TryExecuteLineAReanimateUnitTrigger(ctx, carrier, triggerNumber, acting, target, out laReanimTrgFired)) return laReanimTrgFired;
            // 🆕 会话479 · T10：trigger300 Mob 数值入口（同关键词路同一份形状闸/快照/计数）。
            int mob300Fired;
            if (TryExecuteStructuredMob300Trigger(ctx, carrier, triggerNumber, acting, target, out mob300Fired)) return mob300Fired;
            // 🆕 会话477 · W8：数值触发链留口（本切片 10 行全关键词通道，无行认领 ⇒ false 照旧往下）。
            int gtFired;
            if (TryExecuteStructuredGatedTraitTrigger(ctx, carrier, triggerNumber, acting, target, out gtFired)) return gtFired;
            StructuredPilotPlan plan;
            if (TryGetStructuredPilotPlan(carrier.Card, out plan) && plan.TriggerNumber == triggerNumber)
                return RunStructuredPilotPlan(ctx, carrier, plan, target, acting, "结构化·" + plan.CardId + "·trigger" + triggerNumber);
            // 🆕 会话469 · B02：白名单 15 例未命中 ⇒ 交伤害/治疗族数值触发入口（自己的严格形状闸；不归它管的卡返回 0）。
            // 会话474 · B03 波1：属性/费用数值增益族（自己的严格形状闸；未命中返回 0 再交 B02）。
            // 会话475 · B03 波2：限时 addStats 族（先问本波 owner；未命中/漂移返回 false 再落波1；各自严格形状闸、互斥）。
            // 🆕 会话477 · W6 B05-A：本族 7 行全在关键词/战术通道（rally/codex/teleport/strike + tactic），无数值触发行；此处不插入，保持原链。
            // 🆕 会话476 · B04 W2：仅 Keyword==null 的 addTrait 兵种行（SW10 trigger195）；关键词触发的行不在此认领。
            if (StructuredTraitBuffOwnsTriggerNumber(carrier.Card, triggerNumber)) return ExecuteStructuredTraitBuffTrigger(ctx, carrier, triggerNumber, acting, target);
            if (StructuredTimedStatBuffOwnsTriggerNumber(carrier.Card, triggerNumber)) return ExecuteStructuredTimedStatBuffTrigger(ctx, carrier, triggerNumber, acting, target);
            if (StructuredStatCostBuffOwnsTriggerNumber(carrier.Card, triggerNumber)) return ExecuteStructuredStatCostBuffTrigger(ctx, carrier, triggerNumber, acting, target);
            // 🆕 会话475 · B03 费用子波（只认 kw 行 trigger 0；未命中返回 0 再交 B02）。
            if (StructuredCostBuffOwnsTriggerNumber(carrier.Card, triggerNumber)) return ExecuteStructuredCostBuffTrigger(ctx, carrier, triggerNumber, acting, target);
            // 会话476 · W4 B07-A：资源族数值触发回退。
            if (StructuredManaHandBuffOwnsTriggerNumber(carrier.Card, triggerNumber)) return ExecuteStructuredManaHandBuffTrigger(ctx, carrier, triggerNumber, acting, target);
            return ExecuteStructuredDamageHealTrigger(ctx, carrier, triggerNumber, acting, target);
        }
    }
}
