// StructuredAbility_AtomEngine.cs — 会话492 · 长期方向试点：可组合原子执行器 + 通用表驱动（v1 只含 1 个原子 FixedDamage）
//
// ── 为什么有它（和既有 StructuredAbility_*.cs 的区别）──────────────────────────────────────────────────────
//   会话469–486 的 owner 绝大多数是「一族/一张卡一个文件」：白名单写死卡号、每条新形状再写一个 owner。
//   本文件试点另一条路：**不认卡号，只认 truth 形状**。一条普通 ability 的 truth 只要逐格满足「固定伤害原子」的封闭形状，
//   就由同一个通用执行器处理；触发器通过一张「绑定表」（关键字 ↔ trigger 号）声明，不写进原子逻辑；
//   原子只管「谁受伤、几点」。以后要加的是新原子（AddStats/Heal/Draw/Stun…）与它们的有序组合，而不是给每张卡写类。
//
// ── v1 范围（严格、保守；不支持的一律不认领，旧路原样）────────────────────────────────────────────────────
//   原子 FixedDamage：normal ca10 doDamage · damage { min==max>0, damageType=0, valueOptions=0 }（固定点伤、不掷骰）·
//     targetCriteria ta10 allFiltered · **仅敌方**（enemyUnits=1、friendlyUnits=0）· includeHero/includeMinions/includeRemnants 任意 ·
//     conditionsFilter 缺省 或 {220 将死, excludeCondition=1} · maxTargets 0 或 1（targetSelectMethod=0 随机取1）·
//     traitsFilter 可带（include 型；如 AM29 的 flying=390）· 其余 criteria 维度全 0/空。
//   整卡形状：truth 恰 1 条 normal ability、恰 1 条 logic；cardType=0 部队；hasActiveAbility=0、hasAlternativeAbility=0、targeted=0；
//     ability: trigger ∈ 绑定表、triggerValue=0、priority=0、abilityContext=40(InPlayOrDying)、randomAbilityChoice=0、
//               actingCardCriteria/targetCriteria/boardCriteria/multiCountCriteria 全缺省；
//     logic: chosenAbility=10、playersAffected=0、furtherMultiplier=0、chanceOfHappening=0、checkIfCasterInPlay=0、multiplier 缺省；
//            heal/buff/handBuff/manaBuff/summon 全中性（⛔ 不读休眠残值）；damage 恰为上述固定点伤。
//   运行期投影闸：CardDef 是部队、TriggerAbilityRowsOf(trigger) 恰 1 行 {Ab0,Lg0,Ca10,Pa0,TriggerValue0}、
//     AbilityDamageAt(0,0)={Min==max,Max==max,Type0,ValueOptions0}、AbilityBuffsOf(card) 为空。不符 ⇒ kit.Drift + 整条回落旧路。
//
//   触发器绑定表（v1 只登记原版里经 `FireTriggerAt` 发关键词的四个；每个触发号都已有既有引擎触发点）：
//     regiment  → 301  Regiment（己方单位攻击时，同侧其它 Regiment 单位）       FireMobOrRegimentOnSameSide → FireTriggerAt(kw="regiment")
//     penitence → 130  Rage（该单位受到＞0伤害且未死；doubleRage 同拍再来一次）   Hurt → FireTriggerOnBoard(kw="penitence")
//     ecstasy   → 715  Ecstasy（狂喜阈值跨越）                                  Hurt → CheckEcstasyCrossing → FireTriggerOnBoard(kw="ecstasy")
//     ambush    → 670  Ambush（伏击揭示）                                       DeclareAttack / Reveal → FireTriggerAt(kw="ambush")
//   ⛔ 未登记的关键字/触发号（UseFaith605、UnitReceivesMarkOfChaos510、Rally0 等）一律不归本引擎；它们由各自既有 owner/旧路处理。
//   ⛔ SOR8 Arco-flagellant（trigger130，目标 friendly+enemy 双方含自身；自伤可能再次触发 Rage）v1 明确不收：需先有原版动态证据。
//
// ── 原版语义（全部来自已落账的既有证据；本原子不新造公式）────────────────────────────────────────────────
//   · ca10 doDamage：`AbilityLogic__PlayAbility.c:1461-1508`，`GetValueFromCriteria.c:32-36`（vo0 且 min==max ⇒ 返回 min，不掷骰），
//     建一个 DamageInfo 打整张目标表；固定伤害原子 = 该路径的最简形态。
//   · 目标池/条件/maxTargets 裁剪：与 B02 波3 已审的 `AbilityLogic__GetTargets.c` ta10 同一套；本文件**直接复用**
//     波3 的唯一目标解算器 `ResolveStructuredDamageHealWave3Targets` 与执行体 `RunStructuredDamageHealWave3Row`（伤害落在唯一 `RuleCore.Hurt`），
//     ⛔ 不复制第二套选靶/伤害公式，也不改波3 的表/计数/断言。波3 plan 在这里只是由 truth 现编出来的只读视图。
//   · 为什么敢按通用形状放行：以上每个字段都在执行前逐格校验；任何一格不在白名单形状内（例如带 buff、带 furtherMultiplier、带 multiplier、
//     目标含友方、maxTargets>1、vo90 区间、valueOptions≠0、多 ability/logic…）⇒ 编译失败 ⇒ 不认领，旧路照原样，不半执行。
//
// ── 接线（只加，不改既有语义）─────────────────────────────────────────────────────────────────────────────
//   · RuleCore.cs FireTriggerAt 两处 OR 链尾各追加 `|| StructuredAtomHandlesKeyword(ctx, u, keyword, chosen)`（早闸 + structuredPilotOwned）。
//   · StructuredAbilityPilot.cs ExecuteStructuredPilotKeyword 末尾：旧 owner 全部未命中后 `TryExecuteStructuredAtomKeyword(...)`。
//     ⇒ 任何已被既有 owner 认领的行轮不到本引擎；本引擎只吃旧链返回 0 且 truth 形状命中的行。
//   · 本引擎自有计数（OwnerAuditKit）：executions（认领并进入执行体）/ applied（Hurt 命中≥1 次）/ declined（认领但 0 目标）/ drift。
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomEngineTag = "B492ATOM";
        internal const string AtomFixedDamageName = "FixedDamage";
        internal const string AtomStunName = "Stun";
        internal const string AtomAddStatsName = "AddStats";
        internal const string AtomLaneKeywordUnit = "keyword_unit";
        internal const string AtomLaneTacticBody = "tactic_body";
        // 会话495 · v4：战术正文 [AddStats buffOthers, AddStats buffOthers]（独立 lane，⛔ 不污染 v2 的 ForTest 认领集）
        internal const string AtomLaneTacticBuffOthers = "tactic_body_buffothers";
        internal const string AtomBuffShapeChosenTa30 = "ta30_chosen";
        internal const string AtomBuffShapeFriendlyBeastTa90 = "ta90_friendly_beast";
        internal const string AtomBuffShapeAdjacentFriendlyMinionsTa110 = "ta110_adjacent_friendly_minions";
        // 会话495 · v5：关键词部队路 AddStats 扩到 ca30 buffOthers ta10 友方全体含自己（EC7 · 独立 lane，⛔ 不改 v3 的 ca40/ta20 口径）
        internal const string AtomLaneKeywordUnitAddStatsFriendly = "keyword_unit_addstats_friendly";
        internal const string AtomAddStatsShapeFriendlyMinionsSelfTa10 = "ta10_friendly_minions_self";
        // 会话495 · v5：战术 [FixedDamage→Stun] 的第二种 Stun 目标形状 ta90 仅敌方部队（BL73 · 独立 lane，⛔ 不改 v2 的 ta30 口径/ForTest 认领集）
        internal const string AtomLaneTacticBodyDamageStunTa90 = "tactic_body_damage_stun_ta90";
        internal const string AtomStunShapeEnemyMinionsTa90 = "ta90_enemy_minions";
        // 会话495 · v6：纯增益战术正文 [AddStats/AddTrait ×2] 永久（P1 ta30 三卡 + P2 选靶形状 TAU73/AM50/GOF72 · 独立 lane，⛔ 不改 v2/v4/v5 口径/ForTest 认领集）
        internal const string AtomAddTraitName = "AddTrait";
        internal const string AtomLaneTacticBuffOnly = "tactic_body_buffonly";
        internal const string AtomBuffOnlyShapeChosenTa30 = "ta30_chosen";
        internal const string AtomBuffOnlyShapeFriendlyInfantryTa10 = "ta10_friendly_minions_kw5";
        internal const string AtomBuffOnlyShapeFriendlyVehicleTa90 = "ta90_friendly_minions_kw10";
        internal const string AtomBuffOnlyShapeFriendlyNonVehicleTa90 = "ta90_friendly_minions_kw10_exclude";
        // 会话495 · v7：同一 AddStats/AddTrait 原子的限时/混合形状（untilEndOfTurn / untilPlayerTurnStart；独立 lane `tactic_body_buffonly_timed`，⛔ 不改 v6 永久 lane 的认领/计数/快照面）
        internal const string AtomLaneTacticBuffOnlyTimed = "tactic_body_buffonly_timed";
        internal const string AtomTimedBuffOnlyShapeHeroMinionsTa10 = "ta10_friendly_hero_minions";
        internal const string AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10 = "ta10_friendly_hero_minions_trait680";
        internal const string AtomTimedBuffOnlyShapeHeroMinionsTrait1240Ta90 = "ta90_friendly_hero_minions_trait1240";
        internal const string AtomTimedBuffOnlyShapeHeroMinionsTrait1240ExcludeTa90 = "ta90_friendly_hero_minions_trait1240_exclude";
        internal const string AtomTimedBuffOnlyShapeInfantryMinionsTa90 = "ta90_friendly_minions_kw5";
        // v7 步骤到期编码（0/1/2 与既有 TbPerm/TbUntilEndOfTurn/TbUntilPlayerTurnStart 同值；AddStats 侧映射到 TtbUntil*）
        internal const int AtomTimedExpiryPermanent = 0;
        internal const int AtomTimedExpiryEndOfTurn = 1;
        internal const int AtomTimedExpiryPlayerTurnStart = 2;

        /// <summary>触发器绑定表一行：原版 trigger 号 ↔ FireTriggerAt 的关键字。原子本身不认识它们，只按表核对。</summary>
        sealed class AtomTriggerBinding
        {
            public int Trigger;
            public string Keyword;
        }

        // v1：只登记经 FireTriggerAt 发关键词、且触发点已在引擎里的四个。顺序固定，仅用于诊断/断言。
        static readonly AtomTriggerBinding[] _atomTriggerBindings =
        {
            new AtomTriggerBinding { Trigger = 130, Keyword = KeywordTable.Penitence },
            new AtomTriggerBinding { Trigger = 301, Keyword = KeywordTable.Regiment },
            new AtomTriggerBinding { Trigger = 670, Keyword = KeywordTable.Ambush },
            new AtomTriggerBinding { Trigger = 715, Keyword = KeywordTable.Ecstasy },
        };

        /// <summary>一个原子步骤（会话493 起 plan 是步骤列表：按 truth ability.logic 行序组合；v1 单原子即长度 1）。</summary>
        sealed class StructuredAtomStep
        {
            public string Kind;              // FixedDamage / Stun / AddStats
            public int LogicIndex, Ca, Amount;
            public CardAbilitiesTruth.LogicDto Logic;
            /// <summary>需要按 truth criteria 选靶的步骤（FixedDamage；或 ta10 多目标 Stun）交给波3 唯一目标解算器的只读视图；ta30 点定 Stun 为 null。</summary>
            public StructuredDamageHealWave3Plan Wave3;
            /// <summary>AddStats 步骤交给 B03 唯一永久属性原语 ScbApplyAddStats 的只读视图（v3 ca40 ta20 ⇒ 载体自己；v4 ca30 ⇒ 逐步目标表）。</summary>
            public StructuredStatCostBuffRow AddStats;
            /// <summary>v4 友方选靶形状（AtomBuffShape*）；v1–v3 步骤为 null。</summary>
            public string TargetShape;
            /// <summary>v6：AddTrait 步骤交给既有 TbApplyTrait 的只读视图（仅永久；AddStats 步骤为 null）。</summary>
            public StructuredTraitBuffRow Trait;
            /// <summary>v6：AddTrait 步骤的 trait 号 / 原 traitValue，以及 bt3 行内休眠属性增量（只入闸/投影/审计，⛔ 执行时忽略）。</summary>
            public int TraitNumber, TraitValue, DormantMelee, DormantRange;
            /// <summary>v7：本步到期种类（AtomTimedExpiry*：0 永久 / 1 untilEndOfTurn / 2 untilPlayerTurnStart）；旧 lane 恒 0（永久）。</summary>
            public int Expiry;
            /// <summary>v7：限时 AddStats 步骤交给既有 B03 波2 原语 TsbApplyAddStats 的只读视图（永久 AddStats / AddTrait 行为 null）。</summary>
            public StructuredTimedStatBuffRow TimedStats;
        }

        /// <summary>由 truth 现编的一份原子执行计划（只读视图；不缓存、不写回 DTO/CardDef）。</summary>
        sealed class StructuredAtomPlan
        {
            public string CardId, Name, Atom, Keyword, Lane;
            public int TriggerNumber, OwnerCost, Amount;
            public CardAbilitiesTruth.CardDto Truth;
            public CardAbilitiesTruth.AbilityDto Ability;
            public CardAbilitiesTruth.LogicDto Logic;
            /// <summary>词法顺序 = truth ability.logic[] 行序；执行器按此序逐原子结算。</summary>
            public List<StructuredAtomStep> Steps;
            /// <summary>交给波3 唯一目标解算/执行体的只读视图（v1 关键词单原子用；多步计划中每步自带 Wave3）。</summary>
            public StructuredDamageHealWave3Plan Wave3;
        }

        /// <summary>审计快照（DATA 断言用；不参与执行）。</summary>
        public sealed class AtomEngineSnapshot
        {
            public string CardId, Name, Atom, Keyword, Lane;
            public int TriggerNumber, Amount;
            public string[] StepKinds;
            public int[] StepAmounts;
            // 会话495 v4（只增字段，旧断言不读）：逐步目标形状 / 四条属性增量（来自 truth 永久 addStats）。
            public string[] StepTargetShapes;
            public int[] StepMelee, StepRanged, StepArmour, StepHealth;
            // 会话495 v6（只增字段，旧断言不读）：逐步 AddTrait 的 trait 号 / 原 traitValue / bt3 休眠属性增量（非 Trait 行恒 0）。
            public int[] StepTraits, StepTraitValues, StepDormantMelee, StepDormantRanged;
            // 会话495 v7（只增字段，旧断言不读）：逐步到期编码（0 永久 / 1 untilEndOfTurn / 2 untilPlayerTurnStart；v1–v6 恒 0）。
            public int[] StepExpiry;
        }

        static readonly OwnerAuditKit _atomKit = new OwnerAuditKit(AtomEngineTag, "*", "executions", "applied", "stunned", "buffed", "steps", "declined");

        public static int StructuredAtomExecutionsForTest { get { return _atomKit.Get("executions"); } }
        public static int StructuredAtomAppliedForTest { get { return _atomKit.Get("applied"); } }
        public static int StructuredAtomStunnedForTest { get { return _atomKit.Get("stunned"); } }
        public static int StructuredAtomBuffedForTest { get { return _atomKit.Get("buffed"); } }
        public static int StructuredAtomStepsForTest { get { return _atomKit.Get("steps"); } }
        public static int StructuredAtomDeclinedForTest { get { return _atomKit.Get("declined"); } }
        public static int StructuredAtomDriftRejectsForTest { get { return _atomKit.DriftRejects; } }
        public static string StructuredAtomCountersForTest { get { return _atomKit.CountersText(); } }
        public static void ResetStructuredAtomForTest() { _atomKit.Reset(); }

        public static int StructuredAtomTriggerBindingCountForTest { get { return _atomTriggerBindings.Length; } }
        public static int StructuredAtomTriggerOfKeywordForTest(string keyword)
        {
            string k = AtomKeywordOf(keyword);
            return k == null ? -1 : AtomTriggerBoundTo(k);
        }

        static string AtomKeywordOf(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return null;
            for (int i = 0; i < _atomTriggerBindings.Length; i++)
                if (string.Equals(_atomTriggerBindings[i].Keyword, keyword, StringComparison.OrdinalIgnoreCase)) return _atomTriggerBindings[i].Keyword;
            return null;
        }

        static int AtomTriggerBoundTo(string canonicalKeyword)
        {
            for (int i = 0; i < _atomTriggerBindings.Length; i++)
                if (string.Equals(_atomTriggerBindings[i].Keyword, canonicalKeyword, StringComparison.Ordinal)) return _atomTriggerBindings[i].Trigger;
            return -1;
        }

        // ── truth 形状（固定伤害原子 v1；逐格显式判定，⛔ 不拿对象 != null 判缺席：JsonUtility 会把省略对象物化成全零）──────────────
        static bool AtomSummonNeutral(CardAbilitiesTruth.SummonDto s)
        {
            if (s == null) return true;
            if (s.unitsToSummon != null && s.unitsToSummon.Length > 0) return false;
            return s.isForEnemy == 0 && s.createAtPos == 0 && s.moveToPos == 0 && s.summonAllTargets == 0
                && s.chooseCardInPlay == 0 && s.keepEffects == 0 && s.shouldRemoveFromCemetery == 0;
        }

        /// <summary>关卡 DTO 是否是「仅敌方 ta10」固定伤害原子允许的 criteria；返回 null=吻合，否则原因。</summary>
        static string AtomEnemyTa10CriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 0 || c.enemyUnits != 1) return "不是仅敌方 friendly=" + c.friendlyUnits + " enemy=" + c.enemyUnits;
            if (c.includeHero < 0 || c.includeHero > 1 || c.includeMinions < 0 || c.includeMinions > 1 || c.includeRemnants < 0 || c.includeRemnants > 1)
                return "include 旗标越界 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants;
            if (c.includeHero == 0 && c.includeMinions == 0 && c.includeRemnants == 0) return "三种候选都不含";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0
                || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0)
                return "夹带其它 include/exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.excludeTrait != 0) return "夹带 army/keyword/excludeRace/excludeTrait 筛选";
            if (c.traitsFilter < 0) return "traitsFilter 为负";
            bool condNone = c.conditionsFilter == 0 && c.excludeCondition == 0;
            bool condDying = c.conditionsFilter == 220 && c.excludeCondition == 1;
            if (!condNone && !condDying) return "conditionsFilter/excludeCondition=" + c.conditionsFilter + "/" + c.excludeCondition + " 不在白名单";
            if (c.maxTargets != 0 && c.maxTargets != 1) return "maxTargets=" + c.maxTargets + " 只支持 0/1";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        /// <summary>原子编译：仅凭 live truth + CardDef，不认卡号。true ⇒ plan 可执行；false ⇒ 不认领（非目标形状不算 drift）。</summary>
        static bool TryCompileStructuredAtomPlan(CardDef card, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;

            // 1) 整卡级：部队（关键词路单原子）或战术（正文路多原子组合）；其余卡种不归本引擎
            if (tc.cardType == 20) return TryCompileTacticAtomPlan(card, tc, out plan);
            if (tc.cardType != 0) return false;
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            string kw = null;
            for (int i = 0; i < _atomTriggerBindings.Length && kw == null; i++)
                if (ab.trigger == _atomTriggerBindings[i].Trigger) kw = _atomTriggerBindings[i].Keyword;
            if (kw == null) return false;                                   // 未登记触发号：不是本引擎的目标形状

            // 2) ability 头：恰为 ctx40 的被动触发；无任何 ability 级 criteria 闸（门由触发点+目标 criteria 承担）
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 40 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || lgs.Length == 0 || lgs[0] == null) return false;
            // 会话494 · v3 第三原子 AddStats（ca40 buffSelf ta20 永久 addStats）：
            //   两行组合仅 [AddStats, Stun(ta10 敌方筛选随机1)]（GSC28）；单行可为纯 AddStats（AM25/EC25/GSC9）。
            if (lgs.Length == 2) return TryCompileUnitAddStatsThenStunPlan(card, tc, ab, lgs[0], lgs[1], kw, out plan);
            if (lgs.Length != 1) return false;
            var lg = lgs[0];
            if (lg.chosenAbility == 40) return TryCompileUnitAddStatsSelfPlan(card, tc, ab, lg, kw, out plan);
            // 会话495 · v5：ca30 buffOthers ta10 友方全体（EC7 · ecstasy715）；未命中封闭形状返回 false 照旧。
            if (lg.chosenAbility == 30) return TryCompileUnitAddStatsFriendlyPlan(card, tc, ab, lg, kw, out plan);
            if (lg.chosenAbility != 10) return false;

            // 3) logic：只有 ca10 + 固定点伤 + 仅敌方 ta10；其余载荷必须全中性
            if (lg.chosenAbility != 10 || lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return false;
            if (!TruthCriteriaAbsent(lg.multiplier)) return false;
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthBuffNeutral(lg.buff) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !AtomSummonNeutral(lg.summon)) return false;
            var d = lg.damage;
            if (d == null || d.minDamage <= 0 || d.minDamage != d.maxDamage || d.damageType != 0 || d.valueOptions != 0) return false;
            string cwhy = AtomEnemyTa10CriteriaWhy(lg.targetCriteria);
            if (cwhy != null) return false;

            // 4) 运行期投影闸（只读 CardDef/CardDatabase；不符 = Drift 并整条回落）
            string rwhy = AtomRuntimeProjectionWhy(card, ab.trigger, d.minDamage);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            var tc2 = lg.targetCriteria;
            var row = new StructuredDamageHealWave3Row
            {
                CardId = card.Id, TriggerNumber = ab.trigger, Keyword = kw, Ca = 10, Ta = 10,
                Amount = d.minDamage, MaxAmount = d.maxDamage, DamageType = 0, ValueOptions = 0,
                FriendlyUnits = 0, EnemyUnits = 1,
                IncludeHero = tc2.includeHero, IncludeMinions = tc2.includeMinions, IncludeRemnants = tc2.includeRemnants,
                ConditionsFilter = tc2.conditionsFilter, ExcludeCondition = tc2.excludeCondition,
                MaxTargets = tc2.maxTargets, TargetSelectMethod = 0,
                KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = tc2.traitsFilter, ExcludeTrait = 0,
            };
            var w3 = new StructuredDamageHealWave3Plan
            {
                Row = row, CardId = card.Id, TriggerNumber = ab.trigger, Ca = 10, Ta = 10, Keyword = kw, TacticLane = false, Logic = lg,
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomFixedDamageName, Keyword = kw, Lane = AtomLaneKeywordUnit,
                TriggerNumber = ab.trigger, OwnerCost = card.Cost, Amount = d.minDamage, Truth = tc, Ability = ab, Logic = lg,
                Wave3 = w3,
                Steps = new List<StructuredAtomStep>
                {
                    new StructuredAtomStep { Kind = AtomFixedDamageName, LogicIndex = 0, Ca = 10, Amount = d.minDamage, Logic = lg, Wave3 = w3 },
                },
            };
            return true;
        }

        // ==========================================================================================
        //  会话493 · 组合试点：战术正文多原子计划。步骤来自 truth ability.logic[] 行序，全部被支持才认领。
        //  v2 只开放一个封闭组合形状：targeted 战术 · trigger0 ThisCardPlayed · 恰 2 条 logic：
        //    [0] ca10 FixedDamage：ta30 点定目标、固定 min==max>0、type0/vo0、其余载荷全中性；
        //    [1] ca130 Stun      ：ta30 同一目标；truth 里的 damage 是 ca130 不读的休眠残值（运行期投影同形），只入形状闸不施放。
        //  ⛔ 本 v2 lane 不收 GOF30/GOF52（带 buff/summon 兄弟载荷等）；它们仍归旧路。
        //  会话495 v5：同组合的第二 Stun 目标形状 ta90 仅敌方部队（BL73）走独立 lane `tactic_body_damage_stun_ta90`
        //  （TryCompileTacticDamageStunTa90Plan / TryExecuteStructuredAtomDamageStunTa90Tactic）；⛔ 不改本 lane 的 ta30 口径与 ForTest 认领集。
        // ==========================================================================================
        static string AtomChosenTa30Why(CardAbilitiesTruth.CriteriaDto c) { return AtomOnlyTaWhy(c, 30); }

        /// <summary>criteria 恰为「仅 targetsAffected=expected」其余全 0/空（ta30 点定目标 / ta20 自身）。</summary>
        static string AtomOnlyTaWhy(CardAbilitiesTruth.CriteriaDto c, int expected)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != expected) return "targetsAffected=" + c.targetsAffected + "≠" + expected;
            if (c.friendlyUnits != 0 || c.enemyUnits != 0 || c.includeHero != 0 || c.includeMinions != 0 || c.includeSpells != 0 || c.includeWhispers != 0
                || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0 || c.excludeNotSelf != 0
                || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0
                || c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0
                || c.conditionsFilter != 0 || c.excludeTrait != 0 || c.excludeCondition != 0 || c.maxTargets != 0 || c.targetSelectMethod != 0
                || c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0 || c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0)
                return "ta" + expected + " 之外夹带其它 criteria 维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        /// <summary>logic 的非 buff 兄弟载荷全中性（AddStats 原子允许 lg.buff 是合法的 buffType1 addStats）。</summary>
        static bool AtomLogicCoreNonBuffNeutral(CardAbilitiesTruth.LogicDto lg)
        {
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return false;
            if (!TruthCriteriaAbsent(lg.multiplier)) return false;
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff)
                || !PilotTruthManaNeutral(lg.manaBuff) || !AtomSummonNeutral(lg.summon)) return false;
            return true;
        }

        static bool AtomLogicCoreNeutral(CardAbilitiesTruth.LogicDto lg)
        {
            return AtomLogicCoreNonBuffNeutral(lg) && PilotTruthBuffNeutral(lg.buff);
        }

        // ==========================================================================================
        //  会话494 · v3 第三原子 AddStats（ca40 buffSelf · ta20 self · buffType1 addStats 永久；只读复用 B03 ScbApplyAddStats）
        //   + 第二个组合形状（部队关键词路）：[AddStats 自己, Stun ta10 敌方随机1]（GSC28 Hulking Aberrant · ambush 670）
        //  ⛔ 不收：ctx≠40（AM14 ctx50）、playersAffected/furtherMultiplier≠0、带时限 until*/valueOptions/doNotStack/permanentBuff/
        //           extrinsic/trait/costChange/附带 enchantment 的 buff；不收 buffType≠1；不收 buffOthers/ca30；不收 ta10/ta30 玩家可选目标等。
        // ==========================================================================================
        /// <summary>lg.buff 恰为永久 addStats(buffType1)：近战/远程/护甲/生命四项 delta 非负且至少一项 &gt;0，其余字段全中性。返回 null=吻合。</summary>
        static string AtomPermanentAddStatsWhy(CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health)
        {
            melee = ranged = armour = health = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1(addStats)";
            if (b.meleeAttackChange < 0 || b.rangeAttackChange < 0 || b.armourChange < 0 || b.healthChange < 0) return "出现负属性增量";
            if (b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0) return "四项属性增量全 0";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带 valueOptions 动态取值";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "夹带费用/随机增量";
            if (b.trait != 0 || b.traitValue != 0 || b.newRace != 0) return "夹带 trait/newRace";
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return "extrinsic/触发器标记非零";
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "带时限 until* 旗标（非永久）";
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 permanent/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带 enchantment 引用";
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange;
            return null;
        }

        static bool AtomRuntimeAddStatsRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, int melee, int ranged, int armour, int health)
        {
            if (b == null) return false;
            if (b.Ab != 0 || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != 1 || b.MeleeAttackChange != melee || b.RangeAttackChange != ranged || b.ArmourChange != armour || b.HealthChange != health) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        static StructuredStatCostBuffRow AtomAddStatsSelfRow(string cardId, int trigger, string keyword, int melee, int ranged, int armour, int health)
        {
            return new StructuredStatCostBuffRow
            {
                CardId = cardId, TriggerNumber = trigger, Keyword = keyword, Ca = 40, Pa = 0, Ta = 20,
                Melee = melee, Ranged = ranged, Armour = armour, Health = health,
                FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeSelf = 0, KeywordFilter = 0, TraitsFilter = 0,
            };
        }

        /// <summary>单行纯 AddStats：整卡 1 ability 1 logic = ca40 buffSelf 永久 addStats（AM25 / EC25 / GSC9）。</summary>
        static bool TryCompileUnitAddStatsSelfPlan(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg, string kw, out StructuredAtomPlan plan)
        {
            plan = null;
            if (lg == null || lg.chosenAbility != 40) return false;
            if (!AtomLogicCoreNonBuffNeutral(lg) || !PilotTruthDamageNeutral(lg.damage)) return false;
            if (AtomOnlyTaWhy(lg.targetCriteria, 20) != null) return false;
            int melee, ranged, armour, health;
            if (AtomPermanentAddStatsWhy(lg.buff, out melee, out ranged, out armour, out health) != null) return false;

            // 运行期投影闸：部队；trigger 行恰1 {Ab0,Lg0,trigger,TV0,Ca40,Pa0}；abilityBuffs 恰1 行匹配；无伤害正载荷。
            if (!card.IsUnit || card.CardType != 0) { _atomKit.Drift(card.Id + "：runtime 不是部队"); return false; }
            var rows = card.TriggerAbilityRowsOf(ab.trigger);
            var rr = rows != null && rows.Length == 1 ? rows[0] : null;
            if (rr == null || rr.Ab != 0 || rr.Lg != 0 || rr.Trigger != ab.trigger || rr.TriggerValue != 0 || rr.Ca != 40 || rr.Pa != 0) { _atomKit.Drift(card.Id + "：runtime trigger 行不是 {Ab0,Lg0,Ca40}"); return false; }
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 1 || !AtomRuntimeAddStatsRowOk(buffs[0], 0, melee, ranged, armour, health)) { _atomKit.Drift(card.Id + "：runtime abilityBuffs 与 truth 永久 addStats 不一致"); return false; }

            var addRow = AtomAddStatsSelfRow(card.Id, ab.trigger, kw, melee, ranged, armour, health);
            var step = new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = 0, Ca = 40, Amount = 0, Logic = lg, AddStats = addRow };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomAddStatsName, Keyword = kw, Lane = AtomLaneKeywordUnit,
                TriggerNumber = ab.trigger, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lg, Wave3 = null,
                Steps = new List<StructuredAtomStep> { step },
            };
            return true;
        }

        // ==========================================================================================
        //  会话495 · v5：AddStats 扩到 ca30 buffOthers ta10 友方全体含自己（关键词部队路 · EC7 Tormentor Obsessionist）
        //  整卡封闭形状（不认卡号）：
        //    cardType=0 部队 · hasActiveAbility/hasAlternativeAbility/targeted=0 · 恰 1 ability（空占位不算）·
        //    ability: trigger=715 Ecstasy（已在 _atomTriggerBindings，不新增触发器）· triggerValue/priority/randomAbilityChoice=0 ·
        //             abilityContext=40 InPlayOrDying · acting/target/board/multiCount criteria 全缺席 · canon.ability = "abilityContext=40;trigger=715"；
        //    logic[0]: chosenAbility=30 buffOthers（⛔ 不是 ca40 buffSelf）· playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay=0 ·
        //              multiplier 缺席 · damage/heal/handBuff/manaBuff/summon 全中性（休眠残值不读）·
        //              buff 过 AtomPermanentAddStatsWhy（buffType1 addStats 永久固定增量，无 until*/valueOptions/extrinsic/...；truth: rangeAttackChange=2）·
        //              targetCriteria 逐格仅 { targetsAffected=10 allFiltered, friendlyUnits=1, includeMinions=1, includeSelf=1 }，其余 33 格全 0/空 ·
        //              canon.logic[0] = 固定机读快照 AtomEc7LogicCanon（任何 delta/筛选/上下文漂移都不再命中）。
        //  原版（已落账锚点 + 本轮复核，d:/2/tools/decomp_full）：
        //    · AbilityLogic__PlayAbility.c:1179-1224（ca30/31）：遍历 possibleTargets，每目标 GetNewInstanceOfThisEffect → AdjustCardEffect(...,local_178,...) →
        //      非 extrinsic 时 BattleManager.AddEffect 一次；无外层重复循环（A052/A053）。:185-237 fold：multiplier 缺省 ⇒ local_178=1，:236 仅 fm>0 才乘 ⇒ truth fm0 ⇒ fold=1。
        //    · AbilityLogic__GetTargets.c:972-989（ta10）：以 thisCard.isPlayer 选本方池 GetUnitsInPlayList(...) → 公共 FilterMethods.CheckIfMeetsCriteria。
        //      includeMinions=1/includeHero=0/includeRemnants=0/includeSelf=1/friendlyUnits=1 ⇒ 己方在场非残骸部队（含载体自己）；不含督军、不含敌方、不含残骸。
        //      maxTargets=0 ⇒ 不裁不掷骰。
        //    · CardScript__AddEffect.c:331-457 buffType1（B03 实读）：落状态唯一原语 = ScbApplyAddStats(ctx,target,row,fold:1,by)。
        //  落地：目标表直接复用 B02 波3 唯一解算器 ResolveStructuredDamageHealWave3Targets（完整 truth criteria → EnvActingCriteriaFromTruth →
        //        TargetCriteriaEval.Matches；carrier=thisCard 供 includeSelf；池序=PlayOrder）；⛔ 不直接抄 ScbResolveTargets 的旧 fake row。
        //  计数（B492ATOM 原 kit，不新增名字）：executions 每卡 1 · steps 1 · buffed=成功施加的目标数 · declined 仅合计 0 · applied/stunned 不增 · RNG 0。
        //  漂移：truth 形状/canon 不符 ⇒ false（旧路）；truth 命中但运行期投影任一格不符 ⇒ _atomKit.Drift + false（旧路）；目标解算判不了 ⇒ 计数前 false 整卡回落。
        // ==========================================================================================
        internal const string AtomEc7AbilityCanon = "abilityContext=40;trigger=715";
        internal const string AtomEc7LogicCanon = "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;includeSelf=1;targetsAffected=10";

        /// <summary>EC7 封闭 criteria：仅 targetsAffected=10 · friendlyUnits=1 · includeMinions=1 · includeSelf=1，其余 33 格全 0/空。返回 null=吻合。</summary>
        static string AtomEc7CriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "不是仅己方 friendly=" + c.friendlyUnits + " enemy=" + c.enemyUnits;
            if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0 || c.includeSelf != 1)
                return "不是「己方非残骸部队含自己」 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants + " self=" + c.includeSelf;
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0) return "夹带其它 include 旗标";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "夹带 exclude* 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.excludeTrait != 0 || c.traitsFilter != 0) return "夹带 army/keyword/traits 筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "夹带 conditionsFilter/excludeCondition";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "maxTargets=" + c.maxTargets + "/selectMethod=" + c.targetSelectMethod + "≠0（本簇不裁不掷）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        /// <summary>运行期 CountSetSpec 是否恰为 EC7 的 ta10{友方,部队,含自己} 投影（普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomEc7RuntimeCriteriaOk(CardDef.CountSetSpec s)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == 10 && s.FriendlyUnits == 1 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 1 && s.IncludeRemnants == 0 && s.IncludeSelf == 1
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v5 EC7 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomEc7RuntimeProjectionWhy(CardDef card, int melee, int ranged, int armour, int health)
        {
            if (!card.IsUnit || card.CardType != 0) return "runtime 不是部队 cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            var rows = card.TriggerAbilityRowsOf(715);
            if (rows == null || rows.Length != 1) return "runtime TriggerAbilityRowsOf(715) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠1";
            var rr = rows[0];
            if (rr == null || rr.Ab != 0 || rr.Lg != 0 || rr.Trigger != 715 || rr.TriggerValue != 0 || rr.Ca != 30 || rr.Pa != 0) return "runtime trigger 行不是 {Ab0,Lg0,Trigger715,TV0,Ca30,Pa0}";
            // 普通卡运行期行 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读作语义；ta/筛选以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned || !AtomEc7RuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 0))) return "runtime AbilityTargetCriteriaAt(0,0) 与 truth ta10{友方,部队,含自己} 不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 1 || !AtomRuntimeAddStatsRowOk(buffs[0], 0, melee, ranged, armour, health)) return "runtime abilityBuffs 与 truth 永久 addStats 不一致（应仅 1 行 lg0）";
            var d = card.AbilityDamageAt(0, 0);
            if (d == null || d.Ab != 0 || d.Lg != 0 || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return "runtime abilityDamage(0,0) 非全零中性占位";
            if (card.AbilityHealAt(0, 0) != null) return "runtime abilityHeal(0,0) 非空（truth 无治疗载荷）";
            if (card.AbilityManaBuffAt(0, 0) != null) return "runtime abilityMana(0,0) 非空（truth 无能量载荷）";
            if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, 0), 0)) return "runtime abilitySummon(0,0) 不是全零中性占位";
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            if (card.TryGetCondition(0, 0, "target", out cs)) return "runtime unitConditions 有 (0,0,target) 行";
            return null;
        }

        static StructuredStatCostBuffRow AtomEc7AddStatsRow(string cardId, string keyword, int melee, int ranged, int armour, int health)
        {
            return new StructuredStatCostBuffRow
            {
                CardId = cardId, TriggerNumber = 715, Keyword = keyword, Ca = 30, Pa = 0, Ta = 10,
                Melee = melee, Ranged = ranged, Armour = armour, Health = health,
                FriendlyUnits = 1, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 1, IncludeSelf = 1, KeywordFilter = 0, TraitsFilter = 0,
            };
        }

        /// <summary>v5 编译：live truth 逐格 + 整卡 canon 快照 + 运行期投影。true ⇒ plan 可执行；任一不符 false（旧路）。</summary>
        static bool TryCompileUnitAddStatsFriendlyPlan(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg, string kw, out StructuredAtomPlan plan)
        {
            plan = null;
            if (lg == null || lg.chosenAbility != 30) return false;
            if (tc == null || ab == null) return false;
            // ── 只认 ecstasy(715) 绑定（ca30 buffOthers 的其它触发号本 lane 不收）──
            if (!string.Equals(kw, KeywordTable.Ecstasy, StringComparison.Ordinal)) return false;
            // ── truth 整卡级 / ability 头（与上层同口径，自包含再核一次）──
            if (tc.cardType != 0 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) return false;
            if (ab.trigger != 715 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 40 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            if (!string.Equals(GtCanonAbility(ab), AtomEc7AbilityCanon, StringComparison.Ordinal)) return false;
            // ── truth logic：ca30 buffOthers · 永久固定 addStats · ta10 友方部队含自己；兄弟载荷全中性 ──
            if (!AtomLogicCoreNonBuffNeutral(lg) || !PilotTruthDamageNeutral(lg.damage)) return false;
            if (AtomEc7CriteriaWhy(lg.targetCriteria) != null) return false;
            int melee, ranged, armour, health;
            if (AtomPermanentAddStatsWhy(lg.buff, out melee, out ranged, out armour, out health) != null) return false;
            if (!string.Equals(GtCanonLogic(lg), AtomEc7LogicCanon, StringComparison.Ordinal)) return false;

            // ── 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路 ──
            string rwhy = AtomEc7RuntimeProjectionWhy(card, melee, ranged, armour, health);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            var row = new StructuredDamageHealWave3Row
            {
                CardId = card.Id, TriggerNumber = 715, Keyword = kw, Ca = 30, Ta = 10,
                Amount = 0, MaxAmount = 0, DamageType = 0, ValueOptions = 0,
                FriendlyUnits = 1, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 1, IncludeRemnants = 0,
                ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = 0, ExcludeTrait = 0,
            };
            var w3 = new StructuredDamageHealWave3Plan
            {
                Row = row, CardId = card.Id, TriggerNumber = 715, Ca = 30, Ta = 10, Keyword = kw, TacticLane = false, Logic = lg,
            };
            var addRow = AtomEc7AddStatsRow(card.Id, kw, melee, ranged, armour, health);
            var step = new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = 0, Ca = 30, Amount = 0, Logic = lg, Wave3 = w3, AddStats = addRow, TargetShape = AtomAddStatsShapeFriendlyMinionsSelfTa10 };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomAddStatsName, Keyword = kw, Lane = AtomLaneKeywordUnitAddStatsFriendly,
                TriggerNumber = 715, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lg, Wave3 = null,
                Steps = new List<StructuredAtomStep> { step },
            };
            return true;
        }

        /// <summary>部队关键词两行组合 [AddStats 自己, Stun 敌方 ta10 随机1]（GSC28 ambush）。</summary>
        static bool TryCompileUnitAddStatsThenStunPlan(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg0, CardAbilitiesTruth.LogicDto lg1, string kw, out StructuredAtomPlan plan)
        {
            plan = null;
            if (lg0 == null || lg1 == null) return false;
            // 步骤0：AddStats（ca40 buffSelf ta20 永久 addStats）
            if (lg0.chosenAbility != 40) return false;
            if (!AtomLogicCoreNonBuffNeutral(lg0) || !PilotTruthDamageNeutral(lg0.damage)) return false;
            if (AtomOnlyTaWhy(lg0.targetCriteria, 20) != null) return false;
            int melee, ranged, armour, health;
            if (AtomPermanentAddStatsWhy(lg0.buff, out melee, out ranged, out armour, out health) != null) return false;
            // 步骤1：Stun（ca130 · ta10 敌方 · 属性筛选 traitsFilter/excludeTrait · cond220 excl · maxTargets1 随机1）
            if (lg1.chosenAbility != 130) return false;
            if (!AtomLogicCoreNeutral(lg1) || !PilotTruthDamageNeutral(lg1.damage)) return false;
            if (AtomUnitStunTa10Why(lg1.targetCriteria) != null) return false;

            if (!card.IsUnit || card.CardType != 0) { _atomKit.Drift(card.Id + "：runtime 不是部队"); return false; }
            var rows = card.TriggerAbilityRowsOf(ab.trigger);
            if (rows == null || rows.Length != 2) { _atomKit.Drift(card.Id + "：runtime trigger 行数≠2"); return false; }
            var r0 = rows[0]; var r1 = rows[1];
            if (r0 == null || r0.Ab != 0 || r0.Lg != 0 || r0.Trigger != ab.trigger || r0.TriggerValue != 0 || r0.Ca != 40 || r0.Pa != 0) { _atomKit.Drift(card.Id + "：runtime trigger 行[0] 不是 {Ab0,Lg0,Ca40}"); return false; }
            if (r1 == null || r1.Ab != 0 || r1.Lg != 1 || r1.Trigger != ab.trigger || r1.TriggerValue != 0 || r1.Ca != 130 || r1.Pa != 0) { _atomKit.Drift(card.Id + "：runtime trigger 行[1] 不是 {Ab0,Lg1,Ca130}"); return false; }
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 1 || !AtomRuntimeAddStatsRowOk(buffs[0], 0, melee, ranged, armour, health)) { _atomKit.Drift(card.Id + "：runtime abilityBuffs 与 truth 步骤0 addStats 不一致（应仅 logic0 一行）"); return false; }

            var addRow = AtomAddStatsSelfRow(card.Id, ab.trigger, kw, melee, ranged, armour, health);
            var tc1 = lg1.targetCriteria;
            var stunRow = new StructuredDamageHealWave3Row
            {
                CardId = card.Id, TriggerNumber = ab.trigger, Keyword = kw, Ca = 130, Ta = 10,
                Amount = 0, MaxAmount = 0, DamageType = 0, ValueOptions = 0,
                FriendlyUnits = 0, EnemyUnits = 1,
                IncludeHero = tc1.includeHero, IncludeMinions = tc1.includeMinions, IncludeRemnants = tc1.includeRemnants,
                ConditionsFilter = tc1.conditionsFilter, ExcludeCondition = tc1.excludeCondition,
                MaxTargets = tc1.maxTargets, TargetSelectMethod = 0,
                KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = tc1.traitsFilter, ExcludeTrait = tc1.excludeTrait,
            };
            var stunView = new StructuredDamageHealWave3Plan { Row = stunRow, CardId = card.Id, TriggerNumber = ab.trigger, Ca = 130, Ta = 10, Keyword = kw, TacticLane = false, Logic = lg1 };
            var steps = new List<StructuredAtomStep>
            {
                new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = 0, Ca = 40, Amount = 0, Logic = lg0, AddStats = addRow },
                new StructuredAtomStep { Kind = AtomStunName, LogicIndex = 1, Ca = 130, Amount = 0, Logic = lg1, Wave3 = stunView },
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomAddStatsName + "+" + AtomStunName, Keyword = kw, Lane = AtomLaneKeywordUnit,
                TriggerNumber = ab.trigger, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lg0, Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>ca130 Stun 的关键词部队目标 criteria：ta10 仅敌方、督军/随从/残骸可选、traitsFilter 可带且 excludeTrait∈{0,1}、cond 缺省或220+excl1、maxTargets 必须 1（随机取1）。</summary>
        static string AtomUnitStunTa10Why(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 0 || c.enemyUnits != 1) return "不是仅敌方";
            if (c.includeHero < 0 || c.includeHero > 1 || c.includeMinions < 0 || c.includeMinions > 1 || c.includeRemnants < 0 || c.includeRemnants > 1) return "include 旗标越界";
            if (c.includeHero == 0 && c.includeMinions == 0 && c.includeRemnants == 0) return "三种候选都不含";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0
                || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "夹带其它 include/exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return "夹带 army/keyword/excludeRace 筛选";
            if (c.traitsFilter < 0 || (c.excludeTrait != 0 && c.excludeTrait != 1)) return "traitsFilter/excludeTrait 越界";
            bool condNone = c.conditionsFilter == 0 && c.excludeCondition == 0;
            bool condDying = c.conditionsFilter == 220 && c.excludeCondition == 1;
            if (!condNone && !condDying) return "conditionsFilter/excludeCondition 不在白名单";
            if (c.maxTargets != 1 || c.targetSelectMethod != 0) return "maxTargets=" + c.maxTargets + "/selectMethod=" + c.targetSelectMethod + " 只支持 max1 随机";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        static bool TryCompileTacticAtomPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return false;
            // 会话495 · v6：纯增益战术正文 AddStats/AddTrait 永久组合（独立 lane `tactic_body_buffonly`；不认卡号，只认整卡 canon 固定快照）。
            //   ⛔ 仅当 truth 两行逐字命中 v6 六对 canon 之一才接管；其它任何卡（含 v2/v4/v5 旧卡、TAU73 式 targeted=0 的未收编战术）
            //   在这里一律静默 false（零计数零 Drift），下方旧分流逐字不变。targeted 现在由各 lane 自己核：v6 按 canon 对核对，旧 lane 要求 1。
            if (TryCompileTacticBuffOnlyPlan(card, tc, out plan)) return true;
            // 会话495 · v7：纯增益战术正文限时/混合形状（独立 lane `tactic_body_buffonly_timed`；不认卡号，只认整卡 canon 固定快照）。
            //   ⛔ 只在 truth 两行逐字命中 v7 六对 canon 之一时接管；未命中静默 false（零计数零 Drift），下方旧分流逐字不变。
            if (TryCompileTacticBuffOnlyTimedPlan(card, tc, out plan)) return true;
            if (tc.targeted != 1) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 2 || lgs[0] == null || lgs[1] == null) return false;
            var lg0 = lgs[0]; var lg1 = lgs[1];

            // 会话495 · v4：整卡恰两行 ca30 buffOthers 永久 addStats（T30/T90/T110 封闭形状）⇒ 独立 lane；不命中即回落旧路。
            if (lg0.chosenAbility == 30) return TryCompileTacticBuffOthersPlan(card, tc, ab, lg0, lg1, out plan);

            // 步骤 0：FixedDamage（ca10 · ta30 chosen · 固定点伤）
            if (lg0.chosenAbility != 10 || !AtomLogicCoreNeutral(lg0)) return false;
            if (AtomChosenTa30Why(lg0.targetCriteria) != null) return false;
            var d0 = lg0.damage;
            if (d0 == null || d0.minDamage <= 0 || d0.minDamage != d0.maxDamage || d0.damageType != 0 || d0.valueOptions != 0) return false;

            // 步骤 1：Stun（ca130 · 缓冲 damage 为休眠残值：缺省或正固定值同型，只入闸不施放）
            if (lg1.chosenAbility != 130 || !AtomLogicCoreNeutral(lg1)) return false;
            var d1 = lg1.damage;
            bool dormantAbsent = d1 == null || (d1.minDamage == 0 && d1.maxDamage == 0 && d1.damageType == 0 && d1.valueOptions == 0);
            bool dormantFixed = d1 != null && d1.minDamage > 0 && d1.minDamage == d1.maxDamage && d1.damageType == 0 && d1.valueOptions == 0;
            if (!dormantAbsent && !dormantFixed) return false;
            // 会话495 · v5：Stun 目标形状二 ta90 仅敌方部队（BL73）⇒ 独立 lane `tactic_body_damage_stun_ta90`；
            // ta30（ASH45/AM42）仍逐字走下方原 v2 路径（同 lane、同日志、同计数口径）。
            if (AtomChosenTa30Why(lg1.targetCriteria) != null)
                return TryCompileTacticDamageStunTa90Plan(card, tc, ab, lg0, lg1, d0, d1, out plan);

            // 运行期投影闸：战术卡、两行 ca/trigger 一致、damage 投影与 truth 各 logic 行一致（含 stun 行缓冲）、无 buffs/无其它正载荷。
            string rwhy = AtomTacticRuntimeProjectionWhy(card, d0, d1);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            var row0 = new StructuredDamageHealWave3Row
            {
                CardId = card.Id, TriggerNumber = 0, Keyword = null, Ca = 10, Ta = 30,
                Amount = d0.minDamage, MaxAmount = d0.maxDamage, DamageType = 0, ValueOptions = 0,
                FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeRemnants = 0,
                ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = 0, ExcludeTrait = 0,
            };
            var w30 = new StructuredDamageHealWave3Plan
            {
                Row = row0, CardId = card.Id, TriggerNumber = 0, Ca = 10, Ta = 30, Keyword = null, TacticLane = true, Logic = lg0,
            };
            var steps = new List<StructuredAtomStep>
            {
                new StructuredAtomStep { Kind = AtomFixedDamageName, LogicIndex = 0, Ca = 10, Amount = d0.minDamage, Logic = lg0, Wave3 = w30 },
                new StructuredAtomStep { Kind = AtomStunName, LogicIndex = 1, Ca = 130, Amount = 0, Logic = lg1, Wave3 = null },
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomFixedDamageName + "+" + AtomStunName, Keyword = null, Lane = AtomLaneTacticBody,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = d0.minDamage, Truth = tc, Ability = ab, Logic = lg0, Steps = steps, Wave3 = null,
            };
            return true;
        }

        // ==========================================================================================
        //  会话495 · v4：AddStats 扩到 ca30 buffOthers（整卡认领；不认卡号，只认 live truth canon + 运行期投影封闭形状）
        //  形状：tactical(cardType20) · triggered 0 · ctx0 · 单 ability · 恰两行 ca30/pa0/fm0/multiplier空/chance0 ·
        //        buffType1 addStats 永久固定增量（AtomPermanentAddStatsWhy 原样复用）；兄弟载荷全中性。
        //        行序：row0 必 T30 点定 chosen（ta30 只放 targetCard，不筛不裁）；row1 ∈
        //          T30  AtomOnlyTaWhy(c,30)                              同一点定 chosen（TL44：护甲+2 → 生命+1）
        //          T90  {ta90, friendlyUnits=1, includeMinions=1, keywordFilter=35 Beast}（GOF98：生命+2 → 若为友方野兽部队再近战+2）
        //          T110 {ta110, friendlyUnits=1, includeMinions=1}          （AM74：远程+2 → chosen 的相邻友方部队再远程+2）
        //  原版（本轮实读 d:/2/tools/decomp_full）：
        //    · AbilityLogic__PlayAbility.c:1179-1224：ca30 遍历 possibleTargets，每目标 AdjustCardEffect(logic,&eff,abilityData,local_178,bm) 后
        //      AddEffect 一次；无外层重复。:185-237：local_178 = multiplier 目标数（multiplier 缺席 ⇒ 1），:236 仅 fm>0 才再乘 ⇒ 本簇 fold=1。
        //    · AbilityLogic__GetTargets.c:192-207 ta30 只 Add(targetCard) 即返回；:747-759 ta90 非空 targetCard 先入池、不返回，落 :1081-1095
        //      公共 FilterMethods.CheckIfMeetsCriteria（ta90 身份相符后仍过常规格：friendly/includeMinions/keywordFilter）；:1046-1060 ta110
        //      pooled = GetAdjacentUnits(bm,targetCard)，同样落公共筛。maxTargets=0 ⇒ :1164 起裁剪支不进 ⇒ 0 摇。
        //    · CardScript__AddEffect.c:331-457 buffType1（已有 B03 实读）：落状态唯一原语 = ScbApplyAddStats(ctx,target,row,fold,by)。
        //  Synapse 守卫：三张都是给友方点定目标；chosen 带突触 ⇒ TryExecuteStructuredAtomTactic 在计数前返回 false，整卡交回旧正文链
        //  （与 B03 StructuredStatCostBuffOwnsTacticBody / Ash73 / FollowUp410 同口径，旧 RepeatTacticOnAdjacent 才认 ResolveOps）。
        //  整卡漂移：truth 任一行不再逐格命中，或 GtCanonAbility/GtCanonLogic 不逐字等于规则卡机读产出的固定快照 ⇒ false（旧路）；
        //  truth 命中但运行期投影任一格不符 ⇒ _atomKit.Drift + false（旧路）。⛔ 不半执行、不改 v1–v3 lane/计数语义。
        //  计数（B492ATOM 原 kit，不新增名字）：executions 每张认领一次；steps 每行一次；buffed = 每行对每个目标成功 ScbApplyAddStats 的次数累计；
        //  declined 仅当整卡两行合计 0 次成功施加；drift 仅运行期投影不符。三张 fm0/multiplier空/maxTargets0 ⇒ RNG 0 摇。
        // ==========================================================================================

        /// <summary>规则卡（wf_rulecard.py show TL44/GOF98/AM74）机读产出的 canon.logic[0..1] 原样登记：三对固定整卡 truth 快照（⛔ 不手改字面量）。</summary>
        static readonly string[,] _atomBuffOthersCanonPairs =
        {
            {   // 形状 A（TL44）：[T30 护甲+2] → [T30 生命+1]
                "buff=armourChange=2;buffType=1;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=1;healthChange=1;chosenAbility=30;targetCriteria=targetsAffected=30",
            },
            {   // 形状 B（GOF98）：[T30 生命+2] → [T90 友方随从 Beast 近战+2]
                "buff=buffType=1;healthChange=2;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=35;targetsAffected=90",
            },
            {   // 形状 C（AM74）：[T30 远程+2] → [T110 相邻友方随从 远程+2]
                "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=110",
            },
        };

        /// <summary>ta90 封闭 criteria：仅 targetsAffected=90 · friendlyUnits=1 · includeMinions=1 · keywordFilter=35(Beast)，其余 32 格全 0/空。</summary>
        static string AtomBuffOthersTa90Why(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 90) return "targetsAffected=" + c.targetsAffected + "≠90";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "不是仅己方 friendly=" + c.friendlyUnits + " enemy=" + c.enemyUnits;
            if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0) return "不是「仅部队」 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants;
            if (c.keywordFilter != 35) return "keywordFilter=" + c.keywordFilter + "≠35(Beast)";
            if (c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0（Beast 须为包含型筛选）";
            return AtomBuffOthersCriteriaRestZeroWhy(c);
        }

        /// <summary>ta110 封闭 criteria：仅 targetsAffected=110 · friendlyUnits=1 · includeMinions=1，其余 33 格全 0/空（maxTargets=0 不裁）。</summary>
        static string AtomBuffOthersTa110Why(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 110) return "targetsAffected=" + c.targetsAffected + "≠110";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "不是仅己方 friendly=" + c.friendlyUnits + " enemy=" + c.enemyUnits;
            if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0) return "不是「仅部队」 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants;
            if (c.keywordFilter != 0) return "keywordFilter=" + c.keywordFilter + "≠0";
            return AtomBuffOthersCriteriaRestZeroWhy(c);
        }

        /// <summary>T90/T110 已单独核过 targetsAffected/friendly/enemy/includeHero/includeMinions/includeRemnants/keywordFilter；其余维度必须全中性。</summary>
        static string AtomBuffOthersCriteriaRestZeroWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0
                || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0)
                return "夹带其它 include/exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.excludeTrait != 0 || c.traitsFilter != 0) return "夹带 army/traits 筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "夹带 conditionsFilter/excludeCondition";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "maxTargets=" + c.maxTargets + "/selectMethod=" + c.targetSelectMethod + "≠0（本簇不裁不掷）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        /// <summary>运行期 CountSetSpec 是否恰为该形状的投影（普通卡投影 playerTurn=-1 哨兵不判；空数组 null/[] 等价）。</summary>
        static bool AtomBuffOthersRuntimeCriteriaOk(CardDef.CountSetSpec s, string shape)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            int ta, fr, minions, kw;
            if (shape == AtomBuffShapeChosenTa30) { ta = 30; fr = 0; minions = 0; kw = 0; }
            else if (shape == AtomBuffShapeFriendlyBeastTa90) { ta = 90; fr = 1; minions = 1; kw = 35; }
            else if (shape == AtomBuffShapeAdjacentFriendlyMinionsTa110) { ta = 110; fr = 1; minions = 1; kw = 0; }
            else return false;
            return s.TargetsAffected == ta && s.FriendlyUnits == fr && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == minions
                && s.IncludeRemnants == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == kw && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        static bool AtomBuffOthersRuntimeSummonNeutral(CardDef.AbilitySummonSpec s, int lg)
        {
            if (s == null) return false;
            if (s.Ab != 0 || s.Lg != lg) return false;
            if (s.UnitsToSummon != null && s.UnitsToSummon.Length > 0) return false;
            return s.IsForEnemy == 0 && s.CreateAtPos == 0 && s.MoveToPos == 0 && s.SummonAllTargets == 0 && s.ChooseCardInPlay == 0 && s.KeepEffects == 0 && s.ShouldRemoveFromCemetery == 0;
        }

        /// <summary>v4 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomBuffOthersRuntimeProjectionWhy(CardDef card, string shape0, int m0, int r0, int a0, int h0, string shape1, int m1, int r1, int a1, int h1)
        {
            if (card.IsUnit || card.CardType != 20) return "runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 2) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠2";
            var r0r = rows[0]; var r1r = rows[1];
            if (r0r == null || r0r.Ab != 0 || r0r.Lg != 0 || r0r.Trigger != 0 || r0r.TriggerValue != 0 || r0r.Ca != 30 || r0r.Pa != 0) return "runtime trigger 行[0] 不是 {Ab0,Lg0,Trigger0,TV0,Ca30,Pa0}";
            if (r1r == null || r1r.Ab != 0 || r1r.Lg != 1 || r1r.Trigger != 0 || r1r.TriggerValue != 0 || r1r.Ca != 30 || r1r.Pa != 0) return "runtime trigger 行[1] 不是 {Ab0,Lg1,Trigger0,TV0,Ca30,Pa0}";
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵：⛔ 不读；ta 以 truth（已核）+ 下面 36 格投影为准。
            if (!AtomBuffOthersRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 0), shape0)) return "runtime AbilityTargetCriteriaAt(0,0) 与 truth 行0 形状不一致";
            if (!AtomBuffOthersRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 1), shape1)) return "runtime AbilityTargetCriteriaAt(0,1) 与 truth 行1 形状不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 2) return "runtime abilityBuffs 行数=" + (buffs == null ? "null" : buffs.Count.ToString()) + "≠2（truth 两行各一永久 addStats）";
            bool ok0 = false, ok1 = false;
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (AtomRuntimeAddStatsRowOk(b, 0, m0, r0, a0, h0)) { if (ok0) return "runtime abilityBuffs 行0 重复"; ok0 = true; }
                else if (AtomRuntimeAddStatsRowOk(b, 1, m1, r1, a1, h1)) { if (ok1) return "runtime abilityBuffs 行1 重复"; ok1 = true; }
                else return "runtime abilityBuffs 有行不匹配 truth 任一行永久 addStats（lg=" + (b != null ? b.Lg.ToString() : "null") + "）";
            }
            if (!ok0 || !ok1) return "runtime abilityBuffs 缺 truth 行0或行1 的永久 addStats";
            for (int lg = 0; lg < 2; lg++)
            {
                var d = card.AbilityDamageAt(0, lg);
                if (d == null || d.Ab != 0 || d.Lg != lg || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return "runtime abilityDamage(0," + lg + ") 非全零中性占位";
                if (card.AbilityHealAt(0, lg) != null) return "runtime abilityHeal(0," + lg + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, lg) != null) return "runtime abilityMana(0," + lg + ") 非空（truth 无能量载荷）";
                if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, lg), lg)) return "runtime abilitySummon(0," + lg + ") 不是全零中性占位";
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            if (card.TryGetCondition(0, 0, "target", out cs) || card.TryGetCondition(0, 1, "target", out cs)) return "runtime unitConditions 有 (0,lg,target) 行";
            return null;
        }

        static StructuredStatCostBuffRow AtomBuffOthersAddStatsRow(string cardId, string shape, int melee, int ranged, int armour, int health)
        {
            int ta = shape == AtomBuffShapeFriendlyBeastTa90 ? 90 : shape == AtomBuffShapeAdjacentFriendlyMinionsTa110 ? 110 : 30;
            int fr = shape == AtomBuffShapeChosenTa30 ? 0 : 1;
            return new StructuredStatCostBuffRow
            {
                CardId = cardId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Ta = ta,
                Melee = melee, Ranged = ranged, Armour = armour, Health = health,
                FriendlyUnits = fr, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = fr, IncludeSelf = 0,
                KeywordFilter = shape == AtomBuffShapeFriendlyBeastTa90 ? 35 : 0, TraitsFilter = 0,
            };
        }

        /// <summary>v4 编译：live truth 逐格 + 整卡 canon 快照 + 运行期投影。true ⇒ plan 可执行；任一不符 false（旧路）。</summary>
        static bool TryCompileTacticBuffOthersPlan(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg0, CardAbilitiesTruth.LogicDto lg1, out StructuredAtomPlan plan)
        {
            plan = null;
            // ── truth 整卡级 ──
            if (tc.cardType != 20 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 1) return false;
            // ── truth ability 头 ──
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            if (GtCanonAbility(ab) != null) return false;   // 规则卡 canon.ability[0] = (null)：ability 级不得有任何非零字段

            // ── truth logic[0]：必 T30 点定 + 永久固定 addStats；兄弟载荷全中性 ──
            if (lg0 == null || lg1 == null) return false;
            if (lg0.chosenAbility != 30 || lg1.chosenAbility != 30) return false;
            if (!AtomLogicCoreNonBuffNeutral(lg0) || !AtomLogicCoreNonBuffNeutral(lg1)) return false;
            if (!PilotTruthDamageNeutral(lg0.damage) || !PilotTruthDamageNeutral(lg1.damage)) return false;
            if (AtomOnlyTaWhy(lg0.targetCriteria, 30) != null) return false;
            int m0, r0, a0, h0, m1, r1, a1, h1;
            if (AtomPermanentAddStatsWhy(lg0.buff, out m0, out r0, out a0, out h0) != null) return false;
            if (AtomPermanentAddStatsWhy(lg1.buff, out m1, out r1, out a1, out h1) != null) return false;

            // ── truth logic[1]：仅 T30 / T90-FRIENDLY-BEAST / T110-FRIENDLY-MINIONS 三种逐格封闭形状 ──
            string shape0 = AtomBuffShapeChosenTa30, shape1;
            if (AtomOnlyTaWhy(lg1.targetCriteria, 30) == null) shape1 = AtomBuffShapeChosenTa30;
            else if (AtomBuffOthersTa90Why(lg1.targetCriteria) == null) shape1 = AtomBuffShapeFriendlyBeastTa90;
            else if (AtomBuffOthersTa110Why(lg1.targetCriteria) == null) shape1 = AtomBuffShapeAdjacentFriendlyMinionsTa110;
            else return false;

            // ── 整卡 canon 快照（两行须逐字等于三对机读快照之一；delta/target 任何漂移 ⇒ 不再命中）──
            string live0 = GtCanonLogic(lg0), live1 = GtCanonLogic(lg1);
            bool canonHit = false;
            for (int k = 0; k < _atomBuffOthersCanonPairs.GetLength(0); k++)
                if (string.Equals(live0, _atomBuffOthersCanonPairs[k, 0], StringComparison.Ordinal) && string.Equals(live1, _atomBuffOthersCanonPairs[k, 1], StringComparison.Ordinal)) { canonHit = true; break; }
            if (!canonHit) return false;

            // ── 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路 ──
            string rwhy = AtomBuffOthersRuntimeProjectionWhy(card, shape0, m0, r0, a0, h0, shape1, m1, r1, a1, h1);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            var row0 = AtomBuffOthersAddStatsRow(card.Id, shape0, m0, r0, a0, h0);
            var row1 = AtomBuffOthersAddStatsRow(card.Id, shape1, m1, r1, a1, h1);
            var steps = new List<StructuredAtomStep>
            {
                new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = 0, Ca = 30, Amount = 0, Logic = lg0, AddStats = row0, TargetShape = shape0 },
                new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = 1, Ca = 30, Amount = 0, Logic = lg1, AddStats = row1, TargetShape = shape1 },
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomAddStatsName + "+" + AtomAddStatsName, Keyword = null, Lane = AtomLaneTacticBuffOthers,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lg0, Wave3 = null, Steps = steps,
            };
            return true;
        }

        // ==========================================================================================
        //  会话495 · v5：战术 [FixedDamage → Stun] 第二 Stun 形状 ta90 仅敌方非残骸部队（BL73 Malicious Volleys · 2 行）
        //  整卡封闭形状（不认卡号）：tactical(cardType20) · hasActive/hasAlternative=0 · targeted=1 · 单 ability trigger0 ctx0 ·
        //    acting/target/board/multiCount criteria 缺席 · canon.ability=(null) ·
        //    logic[0] ca10 FixedDamage：ta30 点定 chosen · 固定 min==max>0 type0 vo0 · 其余中性（与 v2 同步闸同口径）；
        //    logic[1] ca130 Stun：ta90 targetIfMeetsCriteria · enemyUnits=1 · includeMinions=1（其余全 0：friendly/hero/remnants/keyword/traits/cond/maxTargets/exclude*/…）·
        //              行内 damage{min=max>0,type0,vo0} 是 ca130 不读的休眠残值（运行期投影同形）—— 只入形状闸/投影闸，⛔ 不施放。
        //    canon.logic[0..1] 逐字等于规则卡机读快照 AtomBl73CanonLogic0/1（伤害 2/2、目标形状、休眠缓冲全锁死）；任何漂移 ⇒ false 旧路。
        //  原版（本轮实读 d:/2/tools/decomp_full；均为静态证据，未做 L0a 动态对拍）：
        //    · AbilityLogic__PlayAbility.c:1461-1508（ca10）→ GetValueFromCriteria.c:32-36 vo0 且 min==max ⇒ 取 min 不掷骰；DealMultiDamage（A073–A077）。
        //    · PlayAbility.c:642-657（ca130）：逐 possibleTarget 调 AddStun（只入队），不读行内 damage/buff/chance/multiplier，无随机。
        //    · GetTargets.c:747-759（ta90）：targetCard 非空先入池、不 return → 落 :1081-1095 公共 FilterMethods.CheckIfMeetsCriteria；
        //      CheckIfMeetsCriteria.c:193-201：候选≠targetCard ⇒ false；身份相符继续常规格 → enemyUnits=1 / includeMinions=1 / includeRemnants=0 / includeHero=0
        //      ⇒ 只有「敌方、卡种 Minion、非残骸」的 chosen 留在池；敌方督军（cardType Hero，includeHero=0）、友方（enemyUnits 闸）、残骸（includeRemnants=0）被剔。
        //      maxTargets=0 ⇒ 不裁不掷骰。
        //    · RawCardScript__TriggerAbility.c:75-104：randomAbilityChoice=0 ⇒ 按 ability.logic 原序逐行 PlayAbility；两行入参同一 targetCard=chosen。
        //  语义：row0 对 chosen 造成 2 点 Normal（复用 v2 的 RunStructuredDamageHealWave3Row → 唯一 Hurt，actingCard=null 战术死因）；随后 row1 对 ta90 目标表的每个目标 CtlStunOne。
        //  时序边界：原版两行各自入队（DealMultiDamage / AddStun）后由泵结算；GetTargets/screening 在入队同步阶段先于任何伤害，故本案在 row0 之前先解 row1 目标表
        //    （判不了 ⇒ 计数前整卡 false 回落，⛔ 不半执行）；row0 同步 Hurt 后对预解出的候选调 CtlStunOne —— 被 row0 打死/离场的候选由原语 IsUnitInPlay 返回 false，
        //    不施加 stun（net 结果：致死⇒applied1/stunned0）。此为沿用 v2 同步 Hurt→CtlStunOne 的既定边界，⛔ 不宣称与原版逐拍/中间态等价。
        //  计数（B492ATOM 原 kit）：executions 每卡 1 · steps 2 · applied=row0 Hurt 命中数 · stunned=row1 CtlStunOne 成功数 · declined 仅合计 0 · RNG 0。
        //  漂移：truth 形状/canon 不符 ⇒ false；truth 命中但运行期投影任一格不符 ⇒ _atomKit.Drift + false；整卡回落旧路。
        // ==========================================================================================
        internal const string AtomBl73CanonLogic0 = "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=targetsAffected=30";
        internal const string AtomBl73CanonLogic1 = "chosenAbility=130;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=90";

        /// <summary>BL73 row1 封闭 criteria：仅 targetsAffected=90 · enemyUnits=1 · includeMinions=1，其余 33 格全 0/空。返回 null=吻合。</summary>
        static string AtomDamageStunTa90CriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 90) return "targetsAffected=" + c.targetsAffected + "≠90";
            if (c.enemyUnits != 1 || c.friendlyUnits != 0) return "不是仅敌方 friendly=" + c.friendlyUnits + " enemy=" + c.enemyUnits;
            if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0) return "不是「仅敌方部队」 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants;
            if (c.keywordFilter != 0 || c.excludeRace != 0) return "夹带 keywordFilter/excludeRace";
            if (c.includeSelf != 0) return "includeSelf=" + c.includeSelf + "≠0";
            return AtomBuffOthersCriteriaRestZeroWhy(c);
        }

        /// <summary>BL73 运行期 36 格投影：lg0=仅 ta30；lg1=仅 ta90{enemyUnits=1, includeMinions=1}（playerTurn=-1 哨兵容许）。</summary>
        static bool AtomBl73RuntimeCriteriaOk(CardDef.CountSetSpec s, int lg)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            int ta = lg == 0 ? 30 : 90, en = lg == 0 ? 0 : 1, minions = lg == 0 ? 0 : 1;
            return s.TargetsAffected == ta && s.FriendlyUnits == 0 && s.EnemyUnits == en && s.IncludeHero == 0 && s.IncludeMinions == minions
                && s.IncludeRemnants == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v5 BL73 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomDamageStunTa90RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.DamageDto d0, CardAbilitiesTruth.DamageDto d1)
        {
            if (card.IsUnit || card.CardType != 20) return "runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 2) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠2";
            var r0 = rows[0]; var r1 = rows[1];
            if (r0 == null || r0.Ab != 0 || r0.Lg != 0 || r0.Trigger != 0 || r0.TriggerValue != 0 || r0.Ca != 10 || r0.Pa != 0) return "runtime trigger 行[0] 不是 {Ab0,Lg0,Trigger0,TV0,Ca10,Pa0}";
            if (r1 == null || r1.Ab != 0 || r1.Lg != 1 || r1.Trigger != 0 || r1.TriggerValue != 0 || r1.Ca != 130 || r1.Pa != 0) return "runtime trigger 行[1] 不是 {Ab0,Lg1,Trigger0,TV0,Ca130,Pa0}";
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读；ta 以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
            if (!AtomBl73RuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 0), 0)) return "runtime AbilityTargetCriteriaAt(0,0) 与 truth ta30 点定不一致";
            if (!AtomBl73RuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 1), 1)) return "runtime AbilityTargetCriteriaAt(0,1) 与 truth ta90{敌方,部队} 不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs != null && buffs.Count > 0) return "runtime abilityBuffs 非空（truth 无 buff 载荷）";
            var rd0 = card.AbilityDamageAt(0, 0);
            if (rd0 == null || rd0.Ab != 0 || rd0.Lg != 0 || rd0.Min != d0.minDamage || rd0.Max != d0.maxDamage || rd0.Type != 0 || rd0.ValueOptions != 0) return "runtime abilityDamage(0,0) 与 truth 步骤0 FixedDamage 不一致";
            var rd1 = card.AbilityDamageAt(0, 1);
            if (rd1 == null || rd1.Ab != 0 || rd1.Lg != 1 || rd1.Min != d1.minDamage || rd1.Max != d1.maxDamage || rd1.Type != 0 || rd1.ValueOptions != 0) return "runtime abilityDamage(0,1) 休眠缓冲与 truth 不一致";
            if (card.AbilityHealAt(0, 0) != null || card.AbilityHealAt(0, 1) != null) return "runtime abilityHeal(0,*) 非空（truth 无治疗载荷）";
            if (card.AbilityManaBuffAt(0, 0) != null || card.AbilityManaBuffAt(0, 1) != null) return "runtime abilityMana(0,*) 非空（truth 无能量载荷）";
            if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, 0), 0) || !AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, 1), 1)) return "runtime abilitySummon(0,*) 不是全零中性占位";
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            if (card.TryGetCondition(0, 0, "target", out cs) || card.TryGetCondition(0, 1, "target", out cs)) return "runtime unitConditions 有 (0,lg,target) 行";
            return null;
        }

        /// <summary>v5 BL73 编译：live truth 逐格 + 整卡两行 canon 固定快照 + 运行期投影。true ⇒ plan 可执行；任一不符 false（旧路）。</summary>
        static bool TryCompileTacticDamageStunTa90Plan(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg0, CardAbilitiesTruth.LogicDto lg1, CardAbilitiesTruth.DamageDto d0, CardAbilitiesTruth.DamageDto d1, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null || ab == null || lg0 == null || lg1 == null || d0 == null || d1 == null) return false;
            // ── truth 整卡级 / ability 头 ──
            if (tc.cardType != 20 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 1) return false;
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            if (GtCanonAbility(ab) != null) return false;
            // ── truth logic[0]：FixedDamage ca10 ta30 固定点伤，载荷全中性 ──
            if (lg0.chosenAbility != 10 || !AtomLogicCoreNeutral(lg0)) return false;
            if (AtomChosenTa30Why(lg0.targetCriteria) != null) return false;
            if (d0.minDamage <= 0 || d0.minDamage != d0.maxDamage || d0.damageType != 0 || d0.valueOptions != 0) return false;
            // ── truth logic[1]：Stun ca130 ta90 仅敌方部队；行内 damage 必须为休眠正固定值（不施放）──
            if (lg1.chosenAbility != 130 || !AtomLogicCoreNeutral(lg1)) return false;
            if (AtomDamageStunTa90CriteriaWhy(lg1.targetCriteria) != null) return false;
            if (d1.minDamage <= 0 || d1.minDamage != d1.maxDamage || d1.damageType != 0 || d1.valueOptions != 0) return false;

            // ── 整卡 canon 固定快照（规则卡机读两行；任何数值/目标/休眠缓冲漂移 ⇒ 不再命中）──
            if (!string.Equals(GtCanonLogic(lg0), AtomBl73CanonLogic0, StringComparison.Ordinal)) return false;
            if (!string.Equals(GtCanonLogic(lg1), AtomBl73CanonLogic1, StringComparison.Ordinal)) return false;

            // ── 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路 ──
            string rwhy = AtomDamageStunTa90RuntimeProjectionWhy(card, d0, d1);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            var row0 = new StructuredDamageHealWave3Row
            {
                CardId = card.Id, TriggerNumber = 0, Keyword = null, Ca = 10, Ta = 30,
                Amount = d0.minDamage, MaxAmount = d0.maxDamage, DamageType = 0, ValueOptions = 0,
                FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeRemnants = 0,
                ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = 0, ExcludeTrait = 0,
            };
            var w30 = new StructuredDamageHealWave3Plan
            {
                Row = row0, CardId = card.Id, TriggerNumber = 0, Ca = 10, Ta = 30, Keyword = null, TacticLane = true, Logic = lg0,
            };
            var steps = new List<StructuredAtomStep>
            {
                new StructuredAtomStep { Kind = AtomFixedDamageName, LogicIndex = 0, Ca = 10, Amount = d0.minDamage, Logic = lg0, Wave3 = w30, TargetShape = AtomBuffShapeChosenTa30 },
                new StructuredAtomStep { Kind = AtomStunName, LogicIndex = 1, Ca = 130, Amount = 0, Logic = lg1, Wave3 = null, TargetShape = AtomStunShapeEnemyMinionsTa90 },
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomFixedDamageName + "+" + AtomStunName, Keyword = null, Lane = AtomLaneTacticBodyDamageStunTa90,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = d0.minDamage, Truth = tc, Ability = ab, Logic = lg0, Steps = steps, Wave3 = null,
            };
            return true;
        }

        static string AtomTacticRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.DamageDto d0, CardAbilitiesTruth.DamageDto d1)
        {
            if (card.IsUnit || card.CardType != 20) return "runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 2) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠2";
            var r0 = rows[0]; var r1 = rows[1];
            if (r0 == null || r0.Ab != 0 || r0.Lg != 0 || r0.Trigger != 0 || r0.TriggerValue != 0 || r0.Ca != 10 || r0.Pa != 0) return "runtime trigger 行[0] 不是 {Ab0,Lg0,Ca10}";
            if (r1 == null || r1.Ab != 0 || r1.Lg != 1 || r1.Trigger != 0 || r1.TriggerValue != 0 || r1.Ca != 130 || r1.Pa != 0) return "runtime trigger 行[1] 不是 {Ab0,Lg1,Ca130}";
            var rd0 = card.AbilityDamageAt(0, 0);
            if (rd0 == null || rd0.Min != d0.minDamage || rd0.Max != d0.maxDamage || rd0.Type != 0 || rd0.ValueOptions != 0) return "runtime abilityDamage(0,0) 与 truth 步骤0 FixedDamage 不一致";
            if (d1 != null && d1.minDamage > 0)
            {
                var rd1 = card.AbilityDamageAt(0, 1);
                if (rd1 == null || rd1.Min != d1.minDamage || rd1.Max != d1.maxDamage || rd1.Type != 0 || rd1.ValueOptions != 0) return "runtime abilityDamage(0,1) 休眠缓冲与 truth 不一致";
            }
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs != null && buffs.Count > 0) return "runtime abilityBuffs 非空（truth 无 buff 载荷）";
            return null;
        }

        static string AtomRuntimeProjectionWhy(CardDef card, int trigger, int amount)
        {
            if (!card.IsUnit || card.CardType != 0) return "runtime 不是部队 cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            var rows = card.TriggerAbilityRowsOf(trigger);
            if (rows == null || rows.Length != 1) return "runtime TriggerAbilityRowsOf(" + trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠1";
            var r = rows[0];
            if (r == null || r.Ab != 0 || r.Lg != 0 || r.Trigger != trigger || r.TriggerValue != 0 || r.Ca != 10 || r.Pa != 0)
                return "runtime trigger 行投影漂移";
            var d = card.AbilityDamageAt(0, 0);
            if (d == null || d.Ab != 0 || d.Lg != 0 || d.Min != amount || d.Max != amount || d.Type != 0 || d.ValueOptions != 0)
                return "runtime abilityDamage(0,0) 与 truth 固定点伤不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs != null && buffs.Count > 0) return "runtime abilityBuffs 非空（truth 无 buff 载荷）";
            return null;
        }

        /// <summary>只读所有权谓词：是否命中已登记关键字 + truth/runtime 形状。不改状态、不计数（除 runtime Drift 记账）。</summary>
        internal static bool StructuredAtomHandlesKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen)
        {
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            string k = AtomKeywordOf(keyword);
            if (k == null) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(carrier.Card, out plan)) return false;
            return string.Equals(plan.Keyword, k, StringComparison.Ordinal);
        }

        /// <summary>关键词队列体执行入口。false = 不归本引擎（旧路/后续链路继续）；true = 已认领（fired = Hurt 命中次数，0 = 合法无目标）。</summary>
        internal static bool TryExecuteStructuredAtomKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            string k = AtomKeywordOf(keyword);
            if (k == null) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(carrier.Card, out plan)) return false;
            if (!string.Equals(plan.Keyword, k, StringComparison.Ordinal)) return false;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) return false;                                   // 取不到归属 ⇒ 不认领，交回后续链
            // v5：EC7 关键词路 ca30 buffOthers ta10 友方全体（含自己）⇒ 独立执行体；v1–v4 原路径逐字未动。
            if (plan.Lane == AtomLaneKeywordUnitAddStatsFriendly)
                return TryExecuteStructuredAtomFriendlyAddStatsKeyword(ctx, owner, carrier, plan, out fired);
            _atomKit.Inc("executions");
            int damageHits = 0, stunHits = 0, buffHits = 0;
            bool single = plan.Steps != null && plan.Steps.Count == 1;
            string source = string.IsNullOrEmpty(carrier.Name) ? plan.CardId : carrier.Name;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                var st = plan.Steps[i];
                _atomKit.Inc("steps");
                if (st.Kind == AtomFixedDamageName)
                {
                    // 单原子 v1 保持旧日志前缀（无 step 后缀）；多步组合加 stepN。
                    string byD = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·" + plan.Keyword + (single ? "" : "·step" + i);
                    int h = RunStructuredDamageHealWave3Row(ctx, owner, carrier, st.Wave3, chosen, actingCard: carrier, by: byD);
                    damageHits += h;
                    if (h > 0) _atomKit.Inc("applied", h);
                    ctx.Log(byD + "：trigger " + plan.TriggerNumber + " → ca10 固定 " + st.Amount + " 点伤害（truth 编译，无卡号白名单）· 本次 " + h + " 个目标；计数[" + _atomKit.CountersText() + "]");
                }
                else if (st.Kind == AtomAddStatsName)
                {
                    string byA = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·" + plan.Keyword + (single ? "" : "·step" + i);
                    var w = st.AddStats;
                    bool ok = w != null && ScbApplyAddStats(ctx, carrier, w, 1, byA);
                    if (ok) { buffHits++; _atomKit.Inc("buffed"); }
                    ctx.Log(byA + "：trigger " + plan.TriggerNumber + " → ca40 buffSelf 永久 addStats（melee+" + (w != null ? w.Melee : 0) + " ranged+" + (w != null ? w.Ranged : 0) + " armour+" + (w != null ? w.Armour : 0) + " health+" + (w != null ? w.Health : 0) + "）⇒ " + (ok ? "已施加到 " + carrier.Name + "（Attack=" + carrier.Attack + " RangedAttack=" + carrier.RangedAttack + " Armour=" + carrier.Armor + " Health=" + carrier.Health + "/" + carrier.MaxHealth + "）" : "未施加") + "；计数[" + _atomKit.CountersText() + "]");
                }
                else if (st.Kind == AtomStunName)
                {
                    string byS = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·" + plan.Keyword + (single ? "" : "·step" + i);
                    int h = AtomStunByStep(ctx, owner, carrier, chosen, st, byS, source);
                    stunHits += h;
                    if (h > 0) _atomKit.Inc("stunned", h);
                }
                else return false;   // 编译期已封闭；防御性不半执行（到不了）
            }
            fired = damageHits + stunHits + buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            if (!single) ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·" + plan.Keyword + "：按 truth logic 行序组合结算完成 " + plan.Steps.Count + " 步（damageHits=" + damageHits + " buffHits=" + buffHits + " stunHits=" + stunHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>Stun 原子步骤统一执行：步骤带 Wave3 选靶视图 ⇒ 用波3 唯一目标解算器（ta10 等）；否则 ta30 点定目标直接用 chosen。逐个走 CtlStunOne。</summary>
        static int AtomStunByStep(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredAtomStep st, string by, string source)
        {
            List<UnitState> targets;
            if (st.Wave3 != null)
            {
                targets = ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, chosen, st.Wave3);
                if (targets == null) { ctx.Log(by + "：ca130 Stun 目标解算判不了 ⇒ 本步不施加（不猜、不全场乱晕）"); return 0; }
            }
            else targets = chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();
            int stunned = 0;
            for (int i = 0; i < targets.Count; i++) if (CtlStunOne(ctx, targets[i], by, source)) stunned++;
            ctx.Log(by + "：ca130 Stun（truth 原子步骤）⇒ " + stunned + "/" + targets.Count + " 个目标结算");
            return stunned;
        }

        /// <summary>
        /// 战术正文多原子组合执行入口（会话493）。false = 不归本引擎（调用方继续既有战术链/旧 ResolveOps）；true = 已认领并已按 truth 行序逐原子结算。
        /// 唯一接线点：StructuredAbility_DamageHeal.RunTacticBodyOpsWithDamageHealOwner 顶部（既有 owner 链末端、旧 ResolveOps 之前）。
        /// </summary>
        internal static bool TryExecuteStructuredAtomTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || owner < 0 || owner > 1) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan)) return false;
            // v6：纯增益战术正文 [AddStats/AddTrait ×2] 永久（独立 lane；Synapse 守卫/目标表解齐/计数都在执行体内，旧 v4/v5 分支逐字未动）。
            if (plan.Lane == AtomLaneTacticBuffOnly)
                return TryExecuteStructuredAtomBuffOnlyTactic(ctx, owner, card, chosen, plan, out fired);
            // v7：限时/混合 [AddStats/AddTrait ×2]（独立 lane；目标表解齐/Synapse 守卫/计数/到期原语委派都在执行体内，旧 v6/v4/v5 分支逐字未动）。
            if (plan.Lane == AtomLaneTacticBuffOnlyTimed)
                return TryExecuteStructuredAtomBuffOnlyTimedTactic(ctx, owner, card, chosen, plan, out fired);
            if (plan.Lane == AtomLaneTacticBuffOthers)
            {
                // v4：给友方点定目标的战术。chosen 带突触 ⇒ 整卡让回旧路（旧 RepeatTacticOnAdjacent 只认 ResolveOps）；⛔ 不计数、不改状态、不吞复读。
                if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
                return TryExecuteStructuredAtomBuffOthersTactic(ctx, owner, card, chosen, plan, out fired);
            }
            // v5：BL73 [FixedDamage→Stun ta90 敌方部队] 独立 lane（旧 v2 ta30 lane 的下方执行体逐字未动）。
            if (plan.Lane == AtomLaneTacticBodyDamageStunTa90)
                return TryExecuteStructuredAtomDamageStunTa90Tactic(ctx, owner, card, chosen, plan, out fired);
            if (plan.Lane != AtomLaneTacticBody || plan.Steps == null || plan.Steps.Count == 0) return false;
            _atomKit.Inc("executions");
            int damageHits = 0, stunHits = 0;
            string source = string.IsNullOrEmpty(card.Name) ? plan.CardId : card.Name;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                var st = plan.Steps[i];
                _atomKit.Inc("steps");
                if (st.Kind == AtomFixedDamageName)
                {
                    string byD = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i;
                    int h = RunStructuredDamageHealWave3Row(ctx, owner, null, st.Wave3, chosen, actingCard: null, by: byD);
                    damageHits += h;
                    if (h > 0) _atomKit.Inc("applied", h);
                    ctx.Log(byD + "：组合步骤 " + i + "/" + plan.Steps.Count + " doDamage 固定 " + st.Amount + " 点（ta30 点定目标）⇒ 命中 " + h + "；计数[" + _atomKit.CountersText() + "]");
                }
                else if (st.Kind == AtomStunName)
                {
                    string byS = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i;
                    bool ok = chosen != null && CtlStunOne(ctx, chosen, byS, source);
                    if (ok) { stunHits++; _atomKit.Inc("stunned"); }
                    ctx.Log(byS + "：组合步骤 " + i + "/" + plan.Steps.Count + " ca130 Stun（ta30 点定目标；truth 缓冲 damage 休眠不施放）⇒ " + (ok ? "已眩晕 " : "未施加（目标已不在场/免疫等）") + (chosen != null ? chosen.Name : "null") + "；计数[" + _atomKit.CountersText() + "]");
                }
                else return false;   // 编译期已封闭；防御性不半执行（到不了）
            }
            fired = damageHits + stunHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 " + plan.Steps.Count + " 步（damageHits=" + damageHits + " stunned=" + stunHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        // ==========================================================================================
        //  v5 执行体 A：EC7 关键词路 ca30 buffOthers ta10 友方全体含自己
        //   ① 计数前先用波3 唯一解算器取目标表（完整 Wave3 视图：Row.Ta=10/MaxTargets=0/cond0；Logic=truth lg 供 EnvActingCriteriaFromTruth ⇒ Matches 判 friendly/includeMinions/includeRemnants/includeSelf；
        //      carrier=thisCard 供 includeSelf；池序=PlayOrder）。null=判不了 ⇒ 日志 + false（零计数零状态，交回旧路）。空表=合法 0 目标（exec+1 steps+1 buffed0 declined+1）。
        //   ② 逐目标调 B03 唯一原语 ScbApplyAddStats(ctx,t,st.AddStats,fold:1,by)；每目标一次，成功即 buffed+1；日志逐个列 before→after。
        // ==========================================================================================
        static bool TryExecuteStructuredAtomFriendlyAddStatsKeyword(BattleContext ctx, int owner, UnitState carrier, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || plan == null || plan.Steps == null || plan.Steps.Count != 1) return false;
            var st = plan.Steps[0];
            if (st == null || st.Kind != AtomAddStatsName || st.AddStats == null || st.Wave3 == null || st.TargetShape != AtomAddStatsShapeFriendlyMinionsSelfTa10) return false;
            var w = st.AddStats;
            string by = "原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·" + plan.Keyword;
            var targets = ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, null, st.Wave3);
            if (targets == null)
            {
                ctx.Log(by + "：trigger " + plan.TriggerNumber + " ca30 buffOthers 目标解算判不了 ⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                return false;
            }
            _atomKit.Inc("executions");
            _atomKit.Inc("steps");
            int hits = 0;
            string detail = "";
            for (int j = 0; j < targets.Count; j++)
            {
                var t = targets[j];
                if (t == null) continue;
                int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                bool ok = ScbApplyAddStats(ctx, t, w, 1, by);
                if (ok) { hits++; _atomKit.Inc("buffed"); }
                int slot = MobEvent300Rules.SlotOf(ctx, t);
                if (detail.Length > 0) detail += "；";
                detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (ReferenceEquals(t, carrier) ? ",自己" : "") + ") "
                    + "Attack " + atk0 + "→" + t.Attack + " RangedAttack " + rng0 + "→" + t.RangedAttack
                    + " Armour " + arm0 + "→" + t.Armor + " Health " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth
                    + (ok ? " ✓" : " ✗未生效");
            }
            ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca30 buffOthers 永久 addStats（" + st.TargetShape + " · fold=1）melee+" + w.Melee + " ranged+" + w.Ranged + " armour+" + w.Armour + " health+" + w.Health
                + " ⇒ 生效 " + hits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
            fired = hits;
            if (fired == 0) _atomKit.Inc("declined");
            return true;
        }

        // ==========================================================================================
        //  v5 执行体 B：BL73 战术 [FixedDamage→Stun ta90 敌方非残骸部队]
        // ==========================================================================================
        static bool TryExecuteStructuredAtomDamageStunTa90Tactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Steps == null || plan.Steps.Count != 2) return false;
            var st0 = plan.Steps[0]; var st1 = plan.Steps[1];
            if (st0 == null || st0.Kind != AtomFixedDamageName || st0.Wave3 == null) return false;
            if (st1 == null || st1.Kind != AtomStunName || st1.TargetShape != AtomStunShapeEnemyMinionsTa90 || st1.Logic == null) return false;
            // ① 计数/伤害之前：先按原版入队时序解 row1 ta90 目标表（GetTargets.c:747-759：targetCard 非空先入池、不返回 → 公共 CheckIfMeetsCriteria；
            //    thisCard=null（战术无载体）、targetCard=chosen；enemyUnits=1/includeMinions=1/includeHero=0/includeRemnants=0）。判不了 ⇒ 整卡 false 零计数零状态。
            var stunTargets = new List<UnitState>(1);
            if (chosen != null)
            {
                var set = EnvActingCriteriaFromTruth(st1.Logic.targetCriteria);
                if (set == null)
                {
                    ctx.Log("原子引擎[" + AtomStunName + "]·" + plan.CardId + "·step1：ta90 目标解算判不了（criteria 映射为空）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                string gap;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, chosen, null, null, chosen, out gap, actingCard: null);
                if (ok == null)
                {
                    ctx.Log("原子引擎[" + AtomStunName + "]·" + plan.CardId + "·step1：ta90 目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                if (ok.Value) stunTargets.Add(chosen);
            }
            _atomKit.Inc("executions");
            int damageHits = 0, stunHits = 0;
            string source = string.IsNullOrEmpty(card.Name) ? plan.CardId : card.Name;
            // ② row0：与 v2 同一 FixedDamage 行（固定值、ta30 点定 chosen、唯一 Hurt；0 摇）。
            _atomKit.Inc("steps");
            string byD = "原子引擎[" + st0.Kind + "]·" + plan.CardId + "·step0";
            int h = RunStructuredDamageHealWave3Row(ctx, owner, null, st0.Wave3, chosen, actingCard: null, by: byD);
            damageHits += h;
            if (h > 0) _atomKit.Inc("applied", h);
            ctx.Log(byD + "：组合步骤 0/" + plan.Steps.Count + " doDamage 固定 " + st0.Amount + " 点（ta30 点定目标）⇒ 命中 " + h + "；计数[" + _atomKit.CountersText() + "]");
            // ③ row1：只对预解出的 ta90 目标（敌方非残骸部队）逐个 CtlStunOne；被 row0 打死/离场者在原语 IsUnitInPlay 处返回 false。truth 行内 damage 休眠不施放。
            _atomKit.Inc("steps");
            string byS = "原子引擎[" + st1.Kind + "]·" + plan.CardId + "·step1";
            int stunned = 0;
            for (int i = 0; i < stunTargets.Count; i++)
            {
                var t = stunTargets[i];
                if (t == null || !t.IsAlive) continue;   // 存活口径：已死者不施加（自然致死时 CtlStunOne 的 IsUnitInPlay 同样返回 false；这里显式挡住 Health≤0 的已死态）
                if (CtlStunOne(ctx, t, byS, source)) stunned++;
            }
            stunHits += stunned;
            if (stunned > 0) _atomKit.Inc("stunned", stunned);
            ctx.Log(byS + "：组合步骤 1/" + plan.Steps.Count + " ca130 Stun（" + st1.TargetShape + " · ta90 仅敌方非残骸部队；truth 行内 damage 休眠不施放）⇒ " + stunned + "/" + stunTargets.Count + " 个目标结算"
                + (chosen != null ? "（chosen=" + chosen.Name + (chosen.IsRemnant ? ",残骸" : "") + (chosen.IsAlive ? "" : ",已死") + "）" : "（chosen=null）") + "；计数[" + _atomKit.CountersText() + "]");
            fired = damageHits + stunHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 " + plan.Steps.Count + " 步（damageHits=" + damageHits + " stunned=" + stunHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        // ==========================================================================================
        //  v4 执行体（只在 TryCompileTacticBuffOthersPlan 成功且非 Synapse 后进入）
        // ==========================================================================================
        /// <summary>逐步目标解算（只复用原版口径：ta30 点定 / ta90 GetTargets+TargetCriteriaEval.Matches / ta110 AdjacentUnits+Matches）。null=判不了（gap）。</summary>
        static List<UnitState> AtomBuffOthersResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            var res = new List<UnitState>(2);
            if (st == null) { gap = "step null"; return null; }
            string shape = st.TargetShape;
            if (shape == AtomBuffShapeChosenTa30)
            {
                // AbilityLogic__GetTargets.c:192-207：ta30 只把 targetCard 放进池（非 null 才放），不筛不裁；死活/阵营由后续 AddEffect 原语判。
                if (chosen != null) res.Add(chosen);
                return res;
            }
            if (chosen == null) return res;   // ta90/ta110：GetTargets 仅当 targetCard!=null 才建池；null ⇒ 空表
            var tc = st.Logic != null ? st.Logic.targetCriteria : null;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { gap = "criteria 映射为空"; return null; }
            if (shape == AtomBuffShapeFriendlyBeastTa90)
            {
                // GetTargets.c:747-759：targetCard 非空先入池、不返回 → :1081-1095 公共 FilterMethods.CheckIfMeetsCriteria
                // （ta90：候选==targetCard 才继续常规格：friendlyUnits=1 / includeMinions=1 / keywordFilter=35 Beast）。本战术 thisCard=null（actingCard 不参与）。
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, chosen, null, null, chosen, out gap, actingCard: null);
                if (ok == null) return null;
                if (ok.Value) res.Add(chosen);
                return res;
            }
            if (shape == AtomBuffShapeAdjacentFriendlyMinionsTa110)
            {
                // GetTargets.c:1046-1060：候选池 = BattleManager.GetAdjacentUnits(bm, targetCard)（= 既有原版相邻表 MobEvent300Rules.AdjacentUnits，原序、不含自己）；
                // 随后同样落 :1081-1095 公共筛：friendlyUnits=1 / includeMinions=1 ⇒ 剔督军/残骸/非部队/敌方；通过者保序。maxTargets=0 不裁。
                var raw = MobEvent300Rules.AdjacentUnits(ctx, chosen);
                for (int i = 0; i < raw.Count; i++)
                {
                    var cand = raw[i];
                    if (cand == null) continue;
                    string g;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, cand, null, null, chosen, out g, actingCard: null);
                    if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                    if (ok.Value) res.Add(cand);
                }
                return res;
            }
            gap = "未知 TargetShape=" + (shape ?? "null");
            return null;
        }

        /// <summary>v4 执行：先按 truth 行序把两步行目标表全部解出（任一判不了 ⇒ 整卡 false、零计数、零状态改动，交回旧路）；再逐步对每个目标调 B03 唯一原语 ScbApplyAddStats(ctx,target,row,fold:1,by)；逐个记 before→after。</summary>
        static bool TryExecuteStructuredAtomBuffOthersTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Steps == null || plan.Steps.Count != 2) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse)) return false;
            int n = plan.Steps.Count;
            // ① 计数/落状态之前：逐步核步骤种类 + 解出目标表（空表合法 = 该步 0 目标；null = 判不了 ⇒ 整卡回落，⛔ 半执行）。
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.Kind != AtomAddStatsName || st.AddStats == null) return false;
                if (st.TargetShape != AtomBuffShapeChosenTa30 && st.TargetShape != AtomBuffShapeFriendlyBeastTa90 && st.TargetShape != AtomBuffShapeAdjacentFriendlyMinionsTa110) return false;
                string gap;
                var list = AtomBuffOthersResolveTargets(ctx, owner, chosen, st, out gap);
                if (list == null)
                {
                    ctx.Log("原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·step" + i + "：目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            // ② 两条目标表都确定后才记账并逐行按 truth 行序施加。
            _atomKit.Inc("executions");
            int buffHits = 0;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                var w = st.AddStats;
                var targets = resolved[i];
                _atomKit.Inc("steps");
                string by = "原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·step" + i;
                int stepHits = 0;
                string detail = "";
                for (int j = 0; j < targets.Count; j++)
                {
                    var t = targets[j];
                    if (t == null) continue;
                    int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                    bool ok = ScbApplyAddStats(ctx, t, w, 1, by);
                    if (ok) { stepHits++; buffHits++; _atomKit.Inc("buffed"); }
                    int slot = MobEvent300Rules.SlotOf(ctx, t);
                    if (detail.Length > 0) detail += "；";
                    detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (t.IsRemnant ? ",残骸" : "") + ") "
                        + "Attack " + atk0 + "→" + t.Attack + " RangedAttack " + rng0 + "→" + t.RangedAttack
                        + " Armour " + arm0 + "→" + t.Armor + " Health " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth
                        + (ok ? " ✓" : " ✗未生效");
                }
                ctx.Log(by + "：组合步骤 " + i + "/" + n + " ca30 buffOthers（" + st.TargetShape + " · 永久 addStats 固定值 fold=1）melee+" + w.Melee + " ranged+" + w.Ranged + " armour+" + w.Armour + " health+" + w.Health
                    + " ⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
            }
            fired = buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 " + n + " 步（buffHits=" + buffHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        // ==========================================================================================
        //  会话495 · v6：纯增益战术正文 lane `tactic_body_buffonly`（不认卡号；永久 AddStats / AddTrait 两行组合）
        //  整卡封闭形状：truth cardType=20 非部队 · hasActiveAbility/hasAlternativeAbility=0 · targeted 与 canon 对绑定的期望一致
        //    （P1 AM45/UM33/SOR40 与 AM50/GOF72 为 1；TAU73 为 0）· 恰 1 条 ability（trigger0/triggerValue0/priority0/abilityContext0/
        //    randomAbilityChoice0；acting/target/board/multiCount criteria 全缺席；GtCanonAbility=(null)）· logic.Length==2。
        //  每行（按 truth 行序）：chosenAbility=30 buffOthers · playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay=0 ·
        //    multiplier 缺席 · damage/heal/handBuff/manaBuff/summon 全中性 · 两行都必须是下列两种原子之一（封闭）：
        //    AddStats：buffType=1 · AtomPermanentAddStatsWhy 同口径（四项固定非负增量至少一项>0、valueOptions 全0、无 until*/旗标/文本/附魔）；
        //    AddTrait（新原子）：buffType=3 · trait ∈ {70 stealth, 80 shield, 220 bloodthirst, 350 blast, 930 concussive, 980 vanguard} ·
        //      纯存在词 traitValue 必须 0；数值词只允许 trait350(blast) 取 traitValue∈{1,2,3} · 其余旗标/文本/附魔全中性 · 时限全 0（本批只做永久）。
        //      ⚠️ 休眠属性例外：bt3 行允许带固定非负 meleeAttackChange/rangeAttackChange（valueOptions 全0），**逐格等于 truth 且运行期投影同形**，
        //        只入闸/投影/审计，执行时 ⛔ 不施加。原版证据（本轮亲自实读 d:/2/tools/decomp_full）：
        //        `CardScript__AddEffect.c:461-697`（case3 addTrait；本轮逐行实读回 d:/2/tools/decomp_full 原文件）对 param_2(CardEffect) 的读取：
        //        +0x3c(trait) / +0x40(traitValue) / +0x30(extrinsic) / +0x32..0x36(时限位) / +0x60(仅见下) / +0x78,+0x7c(合并键)。
        //        唯一涉属性格的读取 = :471-472「trait == 0x1ae(430) 时才看 +0x60(healthChange) != 0」的守卫 ⇒ 本批 trait 集合 {70,80,220,350,930,980}
        //        永不等于 430，该分支不可达（本闸对 bt3 也禁 healthChange!=0）。melee(+0x48)/range(+0x50)/armour(+0x58)/cost(+0x68) 及其 valueOptions 在 case3 中零读取。
        //        对照 case1 addStats `:331-457` 才读这些格并调 CardScript__AddArmour；AdjustCardEffect 虽把 bt3 的 +0x48/+0x50/... 折叠进 effect 副本，case3 不消费。
        //        AM45 卡面「+2 attack,+2 ranged and Concussive」/ UM33「+2 Melee and Vanguard」与 row0 已给 +2/+2、+2 一致 ⇒ row1 休眠属性只加一次、不施加。
        //    AddTrait 落状态唯一原语 = 既有 `TbApplyTrait(ctx,target,StructuredTraitBuffRow,owner,sourceName,by)`（B476 W2/会话477）：
        //      残骸拒 bt3（AddEffect.c:159-170）· UnitState.ApplyTraitEffect 合并/叠加（case3 ⑤；_traitEffects + _keywords 唯一账）· 永久 TimingBits=0 不建 TempBuff ·
        //      rec.StructuredW2=true（W2 同口径）· TbAfterTraitApplied（EmitStatusApplied / shield 发 GetsShield）。⛔ 不新造第二套 trait 存储、不改 TbApplyTrait 语义。
        //      本 lane 唯一共享点扩动：StructuredAbility_TraitBuff.cs 的 TbTraitKeyOfNumber 纯增量补 case 930 "concussive" / case 980 "vanguard"（原表缺；TbApplyTrait 内部按它取键）。
        //  目标形状（封闭枚举；其它维度全 0/空；maxTargets 恒 0 ⇒ 0 次随机）：
        //    T30    {ta30}                                                                        点定 chosen；null ⇒ 空表；不筛不裁（GetTargets.c:192-207）
        //    T10    {ta10, friendlyUnits=1, includeMinions=1, keywordFilter=5 Infantry}            TAU73 两行同池：友方在场非残骸、卡种 Minion、raw keyword==5（不含督军/自身/敌方/残骸/Vechicle 等非步兵）
        //    T90    {ta90, friendlyUnits=1, includeMinions=1, keywordFilter=10 Vehicle, excludeRace=0}  AM50 row1 / GOF72 row0：仅当 chosen 是友方非残骸 Vehicle 部队才取 chosen
        //    T90-EX {同上, excludeRace=1}                                                           GOF72 row1：仅当 chosen 是友方非残骸部队且**不是** Vehicle 才取 chosen
        //      原版（本轮亲自实读）：`AbilityLogic__GetTargets.c:747-760` ta90 仅当 targetCard 非空先入池、不返回 → `FilterMethods__CheckIfMeetsCriteria.c:193-201`
        //      候选≠targetCard ⇒ false；继续常规格 `:216-228` friendlyUnits/enemyUnits、`:273-278` includeRemnants、`:280-293` 卡种、`:304-313` keywordFilter/excludeRace。
        //      `:304-313` 真值：K=RawCardScript__IsKeyword(raw,keywordFilter)（`RawCardScript__IsKeyword.c:5` = *(int*)(raw+0x98)==param）；E=(excludeRace==0)；
        //      仅当 keywordFilter!=0 且 (E xor K) 时淘汰 ⇒ excludeRace=0 要求「有该关键词」；excludeRace=1 要求「没有该关键词」。
        //      故 GOF72（Dead Choppy）：row0 给友方 Vehicle 部队 Blood Thirst（chosen Vehicle 时 row1 exclude 不过 ⇒ 只挂 trait）；
        //      row1 给**非 Vehicle** 的友方部队 +2 近战（chosen 非 Vehicle 时 row0 include 不过 ⇒ 只加近战）。两行互斥、各按 chosen 自身条件。
        //      引擎既有 `TargetCriteriaEval.Matches`（→ KeywordPasses/KeywordHas，比 CardDef.KeywordId = raw keyword）已逐句复刻，直接复用未改。
        //    T10 复用 B02 波3 唯一解算器 `ResolveStructuredDamageHealWave3Targets`（carrier=null=战术无载体，完整 truth criteria → Matches；maxTargets0 不裁不掷；池序 PlayOrder）。
        //  canon 固定快照：`_atomBuffOnlyCanonPairs` 六对 = 规则卡机读 canon.logic[0..1] 原样登记；truth 两行须逐字相等（任何 delta/trait/traitValue/target 漂移不再命中）。
        //  运行期投影闸（任一不符 ⇒ _atomKit.Drift + false 整卡回落旧路，不半执行）：战术卡且 Targeted 与期望一致 · TriggerAbilityRowsOf(0) 恰 2 行 {Ab0,Lg0/i,Tr0,TV0,Ca30,Pa0} ·
        //    36 格 AbilityTargetCriteriaAt(0,i) 逐格等于该行形状（普通卡 Ta/Fm/Mult=-1 哨兵不读）· AbilityBuffsOf 恰 2 行按 Lg 配对逐格等于 truth（AddTrait 含休眠属性）·
        //    abilityDamage(0,i) 全零中性 · heal/mana 空 · summon 全零占位 · acting/level criteria 空 · unitConditions 无行。
        //  执行：① 先按 truth 行序把两行目标表全部解出（判不了 ⇒ 计数前 false 整卡回落）→ ② Synapse 守卫：chosen 或任一已解目标带 KeywordTable.Synapse ⇒ false 零计数零状态让回旧复读路（与 v4/W2 同口径）
        //        → ③ 计数并逐行施加：AddStats 逐目标既有 ScbApplyAddStats(ctx,t,row,fold:1,by)；AddTrait 逐目标既有 TbApplyTrait(ctx,t,row,owner,source,by)；0 RNG。
        //  计数（B492ATOM 原 kit，不新增名字）：executions 每卡 1 · steps 每行 1 · buffed 每次成功施加 +1（Stats/Trait 每目标各算 1；TAU73 N 步兵 = 2N；AM50 载具 = 2、非载具 = 1）·
        //    declined 仅整卡两行合计 0 次成功 · applied/stunned 本 lane 恒 0 · drift 仅运行期投影不符。
        // ==========================================================================================

        /// <summary>v6 一行 truth 解出的只读规格（不参与执行状态）。</summary>
        sealed class AtomBuffOnlyRowSpec
        {
            public string Kind, Shape;
            public int Melee, Ranged, Armour, Health;
            public int TraitNumber, TraitValue, DormantMelee, DormantRange;
            /// <summary>v7（只增字段；v6 行恒 0=永久）：到期编码 AtomTimedExpiry*。</summary>
            public int Expiry;
        }

        /// <summary>规则卡（wf_rulecard.py show AM45/UM33/SOR40/TAU73/AM50/GOF72）机读 canon.logic[0..1] 原样登记：六对固定整卡 truth 快照（⛔ 不手改字面量）；顺序同 _atomBuffOnlyPairTargeted。</summary>
        static readonly string[,] _atomBuffOnlyCanonPairs =
        {
            {   // 形状 1：AM45 Thunderous Charge —— [T30 近战+2/远程+2] → [T30 trait930 concussive（休眠 melee+2/range+2）]
                "buff=buffType=1;meleeAttackChange=2;rangeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=3;meleeAttackChange=2;rangeAttackChange=2;trait=930;chosenAbility=30;targetCriteria=targetsAffected=30",
            },
            {   // 形状 2：UM33 Pariah Vanguard —— [T30 近战+2] → [T30 trait980 vanguard（休眠 melee+2）]
                "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=3;meleeAttackChange=2;trait=980;chosenAbility=30;targetCriteria=targetsAffected=30",
            },
            {   // 形状 3：SOR40 Inspiring Oratory —— [T30 trait80 shield] → [T30 trait980 vanguard]
                "buff=buffType=3;trait=80;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=3;trait=980;chosenAbility=30;targetCriteria=targetsAffected=30",
            },
            {   // 形状 4：TAU73 Hidden Hunters —— [T10 友方步兵近战+1] → [T10 友方步兵 trait70 stealth]（targeted=0）
                "buff=buffType=1;meleeAttackChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10",
                "buff=buffType=3;trait=70;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10",
            },
            {   // 形状 5：AM50 Thermal Weaponry —— [T30 trait350 blast traitValue=3] → [T90 仅友方 Vehicle 部队 护甲+1]
                "buff=buffType=3;trait=350;traitValue=3;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=armourChange=1;buffType=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=90",
            },
            {   // 形状 6：GOF72 Dead Choppy —— [T90 友方 Vehicle 部队 trait220 bloodthirst] → [T90 友方非 Vehicle 部队 近战+2（excludeRace=1）]
                "buff=buffType=3;trait=220;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=90",
                "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=excludeRace=1;friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=90",
            },
        };

        /// <summary>与 _atomBuffOnlyCanonPairs 同一行的 truth `targeted` 期望（规则卡 runtime 投影：AM45/UM33/SOR40/AM50/GOF72=1；TAU73=0）。</summary>
        static readonly int[] _atomBuffOnlyPairTargeted = { 1, 1, 1, 0, 1, 1 };

        /// <summary>v6 AddTrait 原子封闭判定：buffType=3 · trait∈{70,80,220,350,930,980} · 纯存在词 traitValue=0 / 仅 trait350 允许 1..3 · 仅允许固定非负休眠 melee/range 增量 · 其余旗标全中性 · 永久（until* 全 0）。返回 null=吻合。</summary>
        static string AtomPermanentAddTraitWhy(CardAbilitiesTruth.BuffDto b, out int trait, out int traitValue, out int dormantMelee, out int dormantRange)
        {
            trait = traitValue = dormantMelee = dormantRange = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            if (b.trait != 70 && b.trait != 80 && b.trait != 220 && b.trait != 350 && b.trait != 930 && b.trait != 980) return "trait=" + b.trait + " 不在本批永久封闭集合{70,80,220,350,930,980}";
            if (b.trait == 350)
            {
                if (b.traitValue != 1 && b.traitValue != 2 && b.traitValue != 3) return "trait350(blast) 的 traitValue=" + b.traitValue + " 不在 1/2/3";
            }
            else if (b.traitValue != 0) return "纯存在词 trait" + b.trait + " 的 traitValue=" + b.traitValue + "≠0";
            // 本批只做永久：任一 until* 非 0 一律拒（限时形状 T2 本轮不做）
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "带时限 until* 旗标（本批只做永久）";
            // 休眠属性例外：允许固定非负 melee/range 增量（valueOptions 必须 0），armour/health 必须 0
            if (b.meleeAttackChange < 0 || b.rangeAttackChange < 0) return "休眠属性增量为负";
            if (b.armourChange != 0 || b.healthChange != 0) return "bt3 行带 armour/health 增量（不在休眠例外）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带 valueOptions 动态取值";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "夹带费用/随机增量";
            if (b.newRace != 0 || b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return "夹带 newRace/triggerEnchantAnim/extrinsic 旗标";
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 permanentBuff/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带 enchantment 引用";
            trait = b.trait; traitValue = b.traitValue; dormantMelee = b.meleeAttackChange; dormantRange = b.rangeAttackChange;
            return null;
        }

        /// <summary>v6 运行期 AddTrait 行逐格核对（含休眠属性与 truth 相等；全部旗标/时限/附魔中性）。</summary>
        static bool AtomRuntimeAddTraitRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, int traitNumber, int traitValue, int dormantMelee, int dormantRange)
        {
            if (b == null) return false;
            if (b.Ab != 0 || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != 3 || b.Trait != traitNumber || b.TraitValue != traitValue || b.NewRace != 0) return false;
            if (b.MeleeAttackChange != dormantMelee || b.RangeAttackChange != dormantRange || b.ArmourChange != 0 || b.HealthChange != 0) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>v6 T10 封闭 criteria：仅 targetsAffected=10 · friendlyUnits=1 · includeMinions=1 · keywordFilter=5(Infantry)，其余全 0/空（TAU73 两行）。</summary>
        static string AtomBuffOnlyTa10InfantryWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "不是仅己方 friendly=" + c.friendlyUnits + " enemy=" + c.enemyUnits;
            if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0 || c.includeSelf != 0)
                return "不是「仅友方非残骸部队（不含自己/督军）」 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants + " self=" + c.includeSelf;
            if (c.keywordFilter != 5) return "keywordFilter=" + c.keywordFilter + "≠5(Infantry)";
            if (c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0（Infantry 须为包含型筛选）";
            return AtomBuffOthersCriteriaRestZeroWhy(c);
        }

        /// <summary>v6 T90 封闭 criteria：仅 targetsAffected=90 · friendlyUnits=1 · includeMinions=1 · keywordFilter=10(Vehicle) · excludeRace=expected(0 含 / 1 排除)，其余全 0/空。</summary>
        static string AtomBuffOnlyTa90VehicleWhy(CardAbilitiesTruth.CriteriaDto c, int excludeRace)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 90) return "targetsAffected=" + c.targetsAffected + "≠90";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "不是仅己方 friendly=" + c.friendlyUnits + " enemy=" + c.enemyUnits;
            if (c.includeMinions != 1 || c.includeHero != 0 || c.includeRemnants != 0 || c.includeSelf != 0)
                return "不是「仅友方非残骸部队（不含自己/督军）」 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants + " self=" + c.includeSelf;
            if (c.keywordFilter != 10) return "keywordFilter=" + c.keywordFilter + "≠10(Vehicle)";
            if (c.excludeRace != excludeRace) return "excludeRace=" + c.excludeRace + "≠" + excludeRace;
            return AtomBuffOthersCriteriaRestZeroWhy(c);
        }

        /// <summary>v6 truth 单行逐格解码：目标形状 ∈ {T30,T10-KW5,T90-KW10,T90-KW10-EXCL}；buff 恰为永久 AddStats 或 AddTrait 原子之一。返回 null=吻合。</summary>
        static string AtomBuffOnlyRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomBuffOnlyRowSpec spec)
        {
            spec = new AtomBuffOnlyRowSpec();
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 30) return "chosenAbility=" + lg.chosenAbility + "≠30";
            var c = lg.targetCriteria;
            if (AtomOnlyTaWhy(c, 30) == null) spec.Shape = AtomBuffOnlyShapeChosenTa30;
            else if (AtomBuffOnlyTa10InfantryWhy(c) == null) spec.Shape = AtomBuffOnlyShapeFriendlyInfantryTa10;
            else if (AtomBuffOnlyTa90VehicleWhy(c, 0) == null) spec.Shape = AtomBuffOnlyShapeFriendlyVehicleTa90;
            else if (AtomBuffOnlyTa90VehicleWhy(c, 1) == null) spec.Shape = AtomBuffOnlyShapeFriendlyNonVehicleTa90;
            else return "targetCriteria 不在 v6 封闭形状（T30/T10-KW5/T90-KW10/T90-KW10-EXCL）";
            var b = lg.buff;
            if (b == null) return "buff 缺席";
            if (b.buffType == 1)
            {
                int m, r, a, h;
                string why = AtomPermanentAddStatsWhy(b, out m, out r, out a, out h);
                if (why != null) return "AddStats：" + why;
                spec.Kind = AtomAddStatsName; spec.Melee = m; spec.Ranged = r; spec.Armour = a; spec.Health = h;
                return null;
            }
            if (b.buffType == 3)
            {
                int tr, tv, dm, dr;
                string why = AtomPermanentAddTraitWhy(b, out tr, out tv, out dm, out dr);
                if (why != null) return "AddTrait：" + why;
                spec.Kind = AtomAddTraitName; spec.TraitNumber = tr; spec.TraitValue = tv; spec.DormantMelee = dm; spec.DormantRange = dr;
                return null;
            }
            return "buffType=" + b.buffType + " 不在 v6 原子集合{1 addStats, 3 addTrait}";
        }

        /// <summary>v6 运行期 36 格投影：T30 / T10{友方,部队,kw5} / T90{友方,部队,kw10,exRace0|1}（普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomBuffOnlyRuntimeCriteriaOk(CardDef.CountSetSpec s, string shape)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            int ta, fr, minions, kw, exRace;
            if (shape == AtomBuffOnlyShapeChosenTa30) { ta = 30; fr = 0; minions = 0; kw = 0; exRace = 0; }
            else if (shape == AtomBuffOnlyShapeFriendlyInfantryTa10) { ta = 10; fr = 1; minions = 1; kw = 5; exRace = 0; }
            else if (shape == AtomBuffOnlyShapeFriendlyVehicleTa90) { ta = 90; fr = 1; minions = 1; kw = 10; exRace = 0; }
            else if (shape == AtomBuffOnlyShapeFriendlyNonVehicleTa90) { ta = 90; fr = 1; minions = 1; kw = 10; exRace = 1; }
            else return false;
            return s.TargetsAffected == ta && s.FriendlyUnits == fr && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == minions
                && s.IncludeRemnants == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == kw && s.ExcludeRace == exRace && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        static bool AtomBuffOnlyRuntimeBuffRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, AtomBuffOnlyRowSpec r)
        {
            if (b == null || r == null) return false;
            if (r.Kind == AtomAddStatsName) return AtomRuntimeAddStatsRowOk(b, expectedLg, r.Melee, r.Ranged, r.Armour, r.Health);
            if (r.Kind == AtomAddTraitName) return AtomRuntimeAddTraitRowOk(b, expectedLg, r.TraitNumber, r.TraitValue, r.DormantMelee, r.DormantRange);
            return false;
        }

        /// <summary>v6 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomBuffOnlyRuntimeProjectionWhy(CardDef card, int expectedTargeted, AtomBuffOnlyRowSpec r0, AtomBuffOnlyRowSpec r1)
        {
            if (card.IsUnit || card.CardType != 20) return "runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != expectedTargeted) return "runtime Targeted=" + card.Targeted + " 与 truth targeted=" + expectedTargeted + " 不一致";
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 2) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠2";
            var r0r = rows[0]; var r1r = rows[1];
            if (r0r == null || r0r.Ab != 0 || r0r.Lg != 0 || r0r.Trigger != 0 || r0r.TriggerValue != 0 || r0r.Ca != 30 || r0r.Pa != 0) return "runtime trigger 行[0] 不是 {Ab0,Lg0,Trigger0,TV0,Ca30,Pa0}";
            if (r1r == null || r1r.Ab != 0 || r1r.Lg != 1 || r1r.Trigger != 0 || r1r.TriggerValue != 0 || r1r.Ca != 30 || r1r.Pa != 0) return "runtime trigger 行[1] 不是 {Ab0,Lg1,Trigger0,TV0,Ca30,Pa0}";
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读；目标形状以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
            if (!AtomBuffOnlyRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 0), r0.Shape)) return "runtime AbilityTargetCriteriaAt(0,0) 与 truth 行0 形状(" + r0.Shape + ")不一致";
            if (!AtomBuffOnlyRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 1), r1.Shape)) return "runtime AbilityTargetCriteriaAt(0,1) 与 truth 行1 形状(" + r1.Shape + ")不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 2) return "runtime abilityBuffs 行数=" + (buffs == null ? "null" : buffs.Count.ToString()) + "≠2（truth 两行各一 AddStats/AddTrait 原子）";
            bool ok0 = false, ok1 = false;
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (AtomBuffOnlyRuntimeBuffRowOk(b, 0, r0)) { if (ok0) return "runtime abilityBuffs 行0 重复"; ok0 = true; }
                else if (AtomBuffOnlyRuntimeBuffRowOk(b, 1, r1)) { if (ok1) return "runtime abilityBuffs 行1 重复"; ok1 = true; }
                else return "runtime abilityBuffs 有行不匹配 truth 任一行原子（lg=" + (b != null ? b.Lg.ToString() : "null") + "；truth 行0=" + r0.Kind + "/" + r0.Shape + " 行1=" + r1.Kind + "/" + r1.Shape + "）";
            }
            if (!ok0 || !ok1) return "runtime abilityBuffs 缺 truth 行0或行1 原子";
            for (int lg = 0; lg < 2; lg++)
            {
                var d = card.AbilityDamageAt(0, lg);
                if (d == null || d.Ab != 0 || d.Lg != lg || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return "runtime abilityDamage(0," + lg + ") 非全零中性占位";
                if (card.AbilityHealAt(0, lg) != null) return "runtime abilityHeal(0," + lg + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, lg) != null) return "runtime abilityMana(0," + lg + ") 非空（truth 无能量载荷）";
                if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, lg), lg)) return "runtime abilitySummon(0," + lg + ") 不是全零中性占位";
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            if (card.TryGetCondition(0, 0, "target", out cs) || card.TryGetCondition(0, 1, "target", out cs)) return "runtime unitConditions 有 (0,lg,target) 行";
            return null;
        }

        static StructuredStatCostBuffRow AtomBuffOnlyAddStatsRow(string cardId, AtomBuffOnlyRowSpec r)
        {
            int ta = r.Shape == AtomBuffOnlyShapeFriendlyInfantryTa10 ? 10 : r.Shape == AtomBuffOnlyShapeFriendlyVehicleTa90 || r.Shape == AtomBuffOnlyShapeFriendlyNonVehicleTa90 ? 90 : 30;
            int fr = r.Shape == AtomBuffOnlyShapeChosenTa30 ? 0 : 1;
            int kw = r.Shape == AtomBuffOnlyShapeFriendlyInfantryTa10 ? 5 : (r.Shape == AtomBuffOnlyShapeFriendlyVehicleTa90 || r.Shape == AtomBuffOnlyShapeFriendlyNonVehicleTa90 ? 10 : 0);
            return new StructuredStatCostBuffRow
            {
                CardId = cardId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Ta = ta,
                Melee = r.Melee, Ranged = r.Ranged, Armour = r.Armour, Health = r.Health,
                FriendlyUnits = fr, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = fr, IncludeSelf = 0, KeywordFilter = kw, TraitsFilter = 0,
            };
        }

        /// <summary>v6 编译：live truth 两行 canon 逐字命中封闭表 + 逐格 + 运行期投影。true ⇒ plan 可执行；任一不符 false（不认领/旧路）；仅运行期投影不符记 Drift。</summary>
        static bool TryCompileTacticBuffOnlyPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            if (tc.cardType != 20 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 2 || lgs[0] == null || lgs[1] == null) return false;
            if (lgs[0].chosenAbility != 30) return false;   // v6 只可能是两行 ca30（旧 v2/v4/v5 在下面继续查自己的形状）
            // ── ① 整卡 canon 固定快照：truth 两行须逐字等于六对机读快照之一；不命中 ⇒ 静默 false（非本形状/truth 漂移，零计数零 Drift）──
            string live0 = GtCanonLogic(lgs[0]), live1 = GtCanonLogic(lgs[1]);
            int pair = -1;
            for (int k = 0; k < _atomBuffOnlyCanonPairs.GetLength(0); k++)
                if (string.Equals(live0, _atomBuffOnlyCanonPairs[k, 0], StringComparison.Ordinal) && string.Equals(live1, _atomBuffOnlyCanonPairs[k, 1], StringComparison.Ordinal)) { pair = k; break; }
            if (pair < 0) return false;
            // ── ② 整卡 / ability 头 + 逐行逐格（canon 命中的卡再显式核一遍；头部任何漂移 ⇒ false）──
            if (tc.targeted != _atomBuffOnlyPairTargeted[pair]) return false;
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            if (GtCanonAbility(ab) != null) return false;
            var specs = new AtomBuffOnlyRowSpec[2];
            for (int i = 0; i < 2; i++)
            {
                var lg = lgs[i];
                if (lg.chosenAbility != 30) return false;
                if (!AtomLogicCoreNonBuffNeutral(lg) || !PilotTruthDamageNeutral(lg.damage)) return false;
                AtomBuffOnlyRowSpec sp;
                if (AtomBuffOnlyRowTruthWhy(lg, out sp) != null) return false;
                specs[i] = sp;
            }
            // ── ③ 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路（⛔ 不半执行）──
            string rwhy = AtomBuffOnlyRuntimeProjectionWhy(card, tc.targeted, specs[0], specs[1]);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            var steps = new List<StructuredAtomStep>(2);
            for (int i = 0; i < 2; i++)
            {
                var sp = specs[i]; var lg = lgs[i];
                // ta10（TAU73 两行：AddStats 近战+1 与 AddTrait stealth）经波3 只读视图取完整目标表；T30/ta90 不走 Wave3（Wave3=null）。
                StructuredDamageHealWave3Plan w3 = null;
                if (sp.Shape == AtomBuffOnlyShapeFriendlyInfantryTa10)
                {
                    var row = new StructuredDamageHealWave3Row
                    {
                        CardId = card.Id, TriggerNumber = 0, Keyword = null, Ca = 30, Ta = 10,
                        Amount = 0, MaxAmount = 0, DamageType = 0, ValueOptions = 0,
                        FriendlyUnits = 1, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 1, IncludeRemnants = 0,
                        ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                        KeywordFilter = 5, ExcludeRace = 0, TraitsFilter = 0, ExcludeTrait = 0,
                    };
                    w3 = new StructuredDamageHealWave3Plan { Row = row, CardId = card.Id, TriggerNumber = 0, Ca = 30, Ta = 10, Keyword = null, TacticLane = true, Logic = lg };
                }
                if (sp.Kind == AtomAddStatsName)
                {
                    var addRow = AtomBuffOnlyAddStatsRow(card.Id, sp);
                    steps.Add(new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = i, Ca = 30, Amount = 0, Logic = lg, Wave3 = w3, AddStats = addRow, TargetShape = sp.Shape });
                }
                else
                {
                    var tr = new StructuredTraitBuffRow
                    {
                        CardId = card.Id, Name = display, Tactic = true, Ca = 30, Pa = 0,
                        TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, Expiry = TbPerm,
                    };
                    steps.Add(new StructuredAtomStep
                    {
                        Kind = AtomAddTraitName, LogicIndex = i, Ca = 30, Amount = 0, Logic = lg, Wave3 = w3, TargetShape = sp.Shape, Trait = tr,
                        TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, DormantMelee = sp.DormantMelee, DormantRange = sp.DormantRange,
                    });
                }
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = steps[0].Kind + "+" + steps[1].Kind, Keyword = null, Lane = AtomLaneTacticBuffOnly,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v6 逐步目标解算（只复用原版口径：ta30 点定 / ta10 波3 解算器 / ta90 TargetCriteriaEval.Matches 判 chosen）。null=判不了（gap）。</summary>
        static List<UnitState> AtomBuffOnlyResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            if (st == null) { gap = "step null"; return null; }
            string shape = st.TargetShape;
            if (shape == AtomBuffOnlyShapeChosenTa30)
            {
                // AbilityLogic__GetTargets.c:192-207：ta30 只把 targetCard 放进池（非 null 才放），不筛不裁；死活/残骸由后续施加原语判。
                var one = new List<UnitState>(1);
                if (chosen != null) one.Add(chosen);
                return one;
            }
            if (shape == AtomBuffOnlyShapeFriendlyInfantryTa10)
            {
                // GetTargets.c:972-989 ta10：本方在场池 → FilterMethods.CheckIfMeetsCriteria（friendlyUnits=1/includeMinions=1/keywordFilter=5）。
                if (st.Wave3 == null) { gap = "ta10 缺 Wave3 只读视图"; return null; }
                var list = ResolveStructuredDamageHealWave3Targets(ctx, owner, null, chosen, st.Wave3);
                if (list == null) { gap = "ta10 波3 目标解算返回 null"; return null; }
                return list;
            }
            if (shape == AtomBuffOnlyShapeFriendlyVehicleTa90 || shape == AtomBuffOnlyShapeFriendlyNonVehicleTa90)
            {
                // GetTargets.c:747-760：targetCard 非空先入池、不返回 → :1081-1095 公共 FilterMethods.CheckIfMeetsCriteria
                // （ta90：候选==chosen 才继续常规格：friendlyUnits=1 / includeMinions=1 / keywordFilter=10 Vehicle / excludeRace 0 含或 1 排除）。战术 thisCard=null。
                var res = new List<UnitState>(1);
                if (chosen == null) return res;
                var tc = st.Logic != null ? st.Logic.targetCriteria : null;
                var set = EnvActingCriteriaFromTruth(tc);
                if (set == null) { gap = "criteria 映射为空"; return null; }
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, chosen, null, null, chosen, out g, actingCard: null);
                if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                if (ok.Value) res.Add(chosen);
                return res;
            }
            gap = "未知 TargetShape=" + (shape ?? "null");
            return null;
        }

        static int AtomBuffOnlyTraitRecordCount(UnitState t, string keyword)
        {
            if (t == null || t.TraitEffects == null) return 0;
            int n = 0;
            for (int i = 0; i < t.TraitEffects.Count; i++)
            {
                var r = t.TraitEffects[i];
                if (r != null && r.Trait == keyword && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == 0 && !r.Extrinsic) n++;
            }
            return n;
        }

        /// <summary>v6 执行体：先解齐两行目标表 → Synapse 守卫（chosen 或任一已解目标）→ 计数 → 逐行逐目标施加既有唯一原语（ScbApplyAddStats / TbApplyTrait）。0 RNG。</summary>
        static bool TryExecuteStructuredAtomBuffOnlyTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Steps == null || plan.Steps.Count != 2) return false;
            // ① 防御性步骤核对 + 逐步解出目标表（空表合法=该行 0 目标；null=判不了 ⇒ 整卡 false 零计数零状态，⛔ 不半执行）。
            var resolved = new List<UnitState>[2];
            for (int i = 0; i < 2; i++)
            {
                var st = plan.Steps[i];
                if (st == null) return false;
                if (st.Kind == AtomAddStatsName) { if (st.AddStats == null) return false; }
                else if (st.Kind == AtomAddTraitName) { if (st.Trait == null || TbTraitKeyOfNumber(st.Trait.TraitNumber) == null) return false; }
                else return false;
                if (st.TargetShape != AtomBuffOnlyShapeChosenTa30 && st.TargetShape != AtomBuffOnlyShapeFriendlyInfantryTa10
                    && st.TargetShape != AtomBuffOnlyShapeFriendlyVehicleTa90 && st.TargetShape != AtomBuffOnlyShapeFriendlyNonVehicleTa90) return false;
                string gap;
                var list = AtomBuffOnlyResolveTargets(ctx, owner, chosen, st, out gap);
                if (list == null)
                {
                    ctx.Log("原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i + "：目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            // ② Synapse 守卫（与 v4/W2/B03 同口径，在计数与施加之前）：chosen 或任一已解目标带突触 ⇒ 整卡 false、零计数、零状态，让回旧复读路。
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                return false;
            }
            for (int i = 0; i < 2; i++)
            {
                var list = resolved[i];
                for (int j = 0; j < list.Count; j++)
                {
                    var t = list[j];
                    if (t != null && t.Has(KeywordTable.Synapse))
                    {
                        ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：step" + i + " 目标表含突触（Synapse）单位 " + (t.Name ?? "?") + " ⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                        return false;
                    }
                }
            }
            // ③ 两行目标表都确定且无突触：记账并逐行按 truth 行序施加。
            _atomKit.Inc("executions");
            int buffHits = 0;
            string source = string.IsNullOrEmpty(card.Name) ? plan.CardId : card.Name;
            for (int i = 0; i < 2; i++)
            {
                var st = plan.Steps[i];
                var targets = resolved[i];
                _atomKit.Inc("steps");
                if (st.Kind == AtomAddStatsName)
                {
                    var w = st.AddStats;
                    string by = "原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·step" + i;
                    int stepHits = 0;
                    string detail = "";
                    for (int j = 0; j < targets.Count; j++)
                    {
                        var t = targets[j];
                        if (t == null) continue;
                        int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                        bool ok = ScbApplyAddStats(ctx, t, w, 1, by);
                        if (ok) { stepHits++; buffHits++; _atomKit.Inc("buffed"); }
                        int slot = MobEvent300Rules.SlotOf(ctx, t);
                        if (detail.Length > 0) detail += "；";
                        detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (t.IsRemnant ? ",残骸" : "") + (t.IsAlive ? "" : ",已死") + ") "
                            + "Attack " + atk0 + "→" + t.Attack + " RangedAttack " + rng0 + "→" + t.RangedAttack
                            + " Armour " + arm0 + "→" + t.Armor + " Health " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth
                            + (ok ? " ✓" : " ✗未生效");
                    }
                    ctx.Log(by + "：组合步骤 " + i + "/2 ca30 buffOthers（" + st.TargetShape + " · 永久 addStats 固定值 fold=1）melee+" + w.Melee + " ranged+" + w.Ranged + " armour+" + w.Armour + " health+" + w.Health
                        + " ⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
                }
                else
                {
                    var tr = st.Trait;
                    string keyword = TbTraitKeyOfNumber(tr.TraitNumber);
                    int writeVal = TbInternalValue(tr.TraitValue);
                    string by = "原子引擎[" + AtomAddTraitName + "]·" + plan.CardId + "·step" + i;
                    int stepHits = 0;
                    string detail = "";
                    for (int j = 0; j < targets.Count; j++)
                    {
                        var t = targets[j];
                        if (t == null) continue;
                        int kv0 = t.KwValue(keyword);
                        int rec0 = AtomBuffOnlyTraitRecordCount(t, keyword);
                        bool ok = TbApplyTrait(ctx, t, tr, owner, source, by);
                        int kv1 = t.KwValue(keyword);
                        int rec1 = AtomBuffOnlyTraitRecordCount(t, keyword);
                        if (ok) { stepHits++; buffHits++; _atomKit.Inc("buffed"); }
                        int slot = MobEvent300Rules.SlotOf(ctx, t);
                        if (detail.Length > 0) detail += "；";
                        // before→after：已有⇔KwValue>0；新挂=原先没有该 trait；合并/叠加=原先已有（并入既有记录或在已有层数上再叠一条）。
                        string state = kv0 > 0 ? ("已有→" + (rec1 > rec0 ? "新挂记录叠加" : "并入已有记录合并")) : "新挂";
                        detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (t.IsRemnant ? ",残骸" : "") + (t.IsAlive ? "" : ",已死") + ") "
                            + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + " 写入层数 " + writeVal + "：KwValue " + kv0 + "→" + kv1 + "，记录 " + rec0 + "→" + rec1 + " · " + state
                            + (ok ? " ✓" : " ✗未生效");
                    }
                    ctx.Log(by + "：组合步骤 " + i + "/2 ca30 buffOthers（" + st.TargetShape + " · 永久 addTrait(3) " + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + "（写入层数 " + writeVal + "）· 休眠属性 melee+" + st.DormantMelee + " ranged+" + st.DormantRange
                        + " 仅入闸/投影、⛔不施加 [CardScript__AddEffect.c:461-697 case3 不施加属性增量（休眠）]）⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
                }
            }
            fired = buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 2 步（buffHits=" + buffHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        // ==========================================================================================
        //  会话495 · v7：纯增益战术正文 lane `tactic_body_buffonly_timed`（不认卡号；AddStats/AddTrait 的限时形状 T2 与混合到期）
        //  整卡封闭形状：truth cardType=20 非部队 · hasActiveAbility/hasAlternativeAbility=0 · targeted 与 canon 对绑定期望一致
        //    （DA50/SAU44 targeted=0；TAU43/e01/GOF101/TAU74 targeted=1）· 恰 1 条 ability（trigger0/triggerValue0/priority0/
        //    abilityContext0/randomAbilityChoice0；acting/target/board/multiCount criteria 全缺席；GtCanonAbility=(null)）· logic.Length==2。
        //  每行（按 truth 行序）：chosenAbility=30 buffOthers · playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay=0 ·
        //    multiplier 缺席 · damage/heal/handBuff/manaBuff/summon 全中性 · 每行是 AddStats 或 AddTrait 原子之一（封闭）。
        //  时限白名单（AtomTimedBuffOnlyExpiryWhy）：永久 = 五个 until* 全 0（编码 0）；限时 = 仅 untilEndOfTurn==1（编码 1）
        //    或仅 untilPlayerTurnStart==1（编码 2）；untilEnemyTurnStart / untilFollowingPlayerTurnStart / untilNextAttack / 多选 / 非 0/1 一律拒。
        //    ⛔ 两行各自编译成独立步骤、各自带到期位；不合并两行、不折算成一条记录（GOF101/TAU74 一限时一永久）。
        //  AddStats：buffType=1 · 仅四项固定非负增量至少一项>0、valueOptions 全0、无费用/随机/trait/newRace/旗标/文本/附魔；带上述时限。
        //  AddTrait：buffType=3 · trait ∈ {310 invulnerable, 350 blast, 460 flank, 980 vanguard, 1240 stomp} ·
        //    trait350(blast) traitValue∈{1,2,3}；其余纯存在词 traitValue 必须 0 · 其余旗标/文本/附魔全中性 · 时限同上 · 休眠 melee/range 增量沿用 v6（仅入闸/投影，⛔ 不施加）。
        //  canon 固定快照 `_atomBuffOnlyTimedCanonPairs` 六对 = 规则卡机读 canon.logic[0..1] 原样登记（ordinal 序：DA50, GOF101, SAU44, TAU43, TAU74, e01）；
        //    truth 两行须逐字相等 + 逐格复验；运行期投影任一不符 ⇒ _atomKit.Drift + false 整卡回落旧路（⛔ 不半执行）。
        //  目标形状（封闭；其余维度全 0/空；maxTargets 恒 0 ⇒ 0 RNG）：
        //    T30          {ta30} 点定 chosen，不筛不裁（GetTargets.c:192-207）—— TAU43/e01 两行、TAU74 row0。
        //    T10-HM       {ta10, friendlyUnits=1, includeHero=1, includeMinions=1} 己方在场非残骸督军+全部部队（含施放者督军）—— DA50/SAU44 row0。
        //    T10-HM-680   {同 T10-HM, traitsFilter=680} 同池再筛「当前带 DefinedTrait.frenzied=680」者 —— SAU44 row1（原版卡面字 Destroyer）。
        //    T90-HM-1240  {ta90, friendlyUnits=1, includeHero=1, includeMinions=1, traitsFilter=1240} 仅 chosen 自身为友方非残骸督军/部队且已有 stomp —— GOF101 row0。
        //    T90-HM-1240X {同 T90-HM-1240, excludeTrait=1} 仅 chosen 自身为友方非残骸督军/部队且**尚无** stomp —— GOF101 row1。
        //    T90-IM-KW5   {ta90, friendlyUnits=1, includeMinions=1, keywordFilter=5} 仅 chosen 自身为友方非残骸 Infantry 部队 —— TAU74 row1。
        //  原版目标判据（本轮实读 d:/2/tools/decomp_full/）：
        //    · AbilityLogic__GetTargets.c:747-760 ta90 仅当 targetCard 非空先入池、不返回；:972-989 ta10 建本方池（含督军由 includeHero 定）落公共筛。
        //    · FilterMethods__CheckIfMeetsCriteria.c:304-313 keywordFilter/excludeRace；:314-317 调 FilterMethods__MeetsTraitCriteria(candidate, traitsFilter, excludeTrait)。
        //    · FilterMethods__MeetsTraitCriteria.c:31-52 读候选 activeEffects(+0x128)（**当前**全部生效 trait：卡面静态 + 运行时永久/限时授予均在内），
        //      traitsFilter==0 ⇒ 放行；否则 excludeTrait==0 要求有该 trait、excludeTrait!=0 要求没有（param_3 取反）。⇒ 「已带 Stomp」含运行时刚获得的 stomp；「Destroyer」是当前 trait。
        //    · 引擎唯一判据 TargetCriteriaEval.Matches：TraitPasses（:720-731）→ TraitKeyOfName(TraitNameOf(680)="frenzied")="destroyer"（KeywordTable.Prefixes frenzied→Destroyer）、
        //      TraitNameOf(1240)="stomp" → u.Has(key) 读当前 _keywords（含运行时 AddKeyword）。ta10 复用波3 ResolveStructuredDamageHealWave3Targets（carrier=null；先棋盘格再督军；Pool=PlayOrder）。
        //      ⛔ 不复制第二套筛：直接复用 TargetCriteriaEval.Matches / 波3 解算器 / EnvActingCriteriaFromTruth。
        //  落状态（全部复用既有唯一原语，⛔ 不新造到期器/不建第二套存储）：
        //    · 限时 AddStats：既有 B03 波2 `TsbApplyAddStats(ctx,target,StructuredTimedStatBuffRow,owner,sourceToken,by)`（StructuredAbility_TimedStatBuff.cs:375-421）——
        //      attack/ranged 各登记一条 UnitState.TempBuff(Name="attack"/"ranged",Owner=TargetOwner=施放者,UntilMyNextTurn=(untilPlayerTurnStart))；armour 走既有 AddKeyword(Armour,Δ)+TempBuff("armour")。
        //      到期：EndTurn→EnqueueEndOfTurnEffectRemovals（RuleCore.cs:16835+）扫 !UntilMyNextTurn&&!UntilOpponentNextTurn；BeginTurn→EnqueueTurnSetupEffectRemovals（:17543+）扫 IsDueAtTurnStart(本回合方) 且 TargetOwner=施放者 ⇒ untilPlayerTurnStart 在**施放者**下回合开始撤。
        //    · 永久 AddStats（本批六卡没有，保留通用分支）：ScbApplyAddStats(ctx,t,row,fold:1,by) 同 v6。
        //    · AddTrait：既有 `TbApplyTrait(ctx,target,StructuredTraitBuffRow{TraitNumber,TraitValue,Expiry},owner,source,by)`（StructuredAbility_TraitBuff.cs:559-602）——
        //      Expiry = TbPerm(0)/TbUntilEndOfTurn(1)/TbUntilPlayerTurnStart(2)（与本 lane 0/1/2 同值）；timed ⇒ ApplyTraitEffect(timingBits=0x01/0x02) + AddTempBuff(IsKeyword=true,TraitRec=rec,Owner=TargetOwner=施放者,UntilMyNextTurn=(Expiry==TbUntilPlayerTurnStart))。
        //      到期 ApplyTempBuffRemoval（UnitState.cs:3848）：IsKeyword ⇒ RemoveKeyword(name,value)+ExpireTraitEffect(rec,value)，只撤这一层、同 trait 永久/卡面/其它 timing 记录不受影响。
        //      本 lane 共享点唯一扩动：StructuredAbility_TraitBuff.cs 的 TbTraitKeyOfNumber 纯增量补 `case 1240: return "stomp";`（原表缺；310/350/460/980 已在表内）。TbApplyTrait/到期语义零改动。
        //  执行：① 先按 truth 行序解出两行目标表（判不了 ⇒ 计数前 false 整卡回落）→ ② Synapse 守卫（chosen 或任一已解目标带 KeywordTable.Synapse ⇒ false 零计数零状态让回旧复读路）
        //        → ③ 计数并按行序逐目标施加；限时 Stats/Trait 由施放者回合时点自然到期，永久 Trait 不建 TempBuff 不随回合撤；0 RNG。
        //  计数（原 _atomKit=B492ATOM，不新增名字）：executions 每卡 1 · steps 每行 1 · buffed 每次成功施加 +1（Stats/Trait 每目标各算 1；DA50 N 目标 = 2N；SAU44 合格 Destroyer 两行各一次）·
        //    declined 仅两行合计 0 次成功 · applied/stunned 本族恒 0 · drift 仅运行期投影不符。
        // ==========================================================================================

        /// <summary>规则卡（wf_rulecard.py show 六卡）机读 canon.logic[0..1] 原样登记：v7 六对固定整卡 truth 快照（⛔ 不手改字面量）；顺序同 _atomBuffOnlyTimedPairTargeted。</summary>
        static readonly string[,] _atomBuffOnlyTimedCanonPairs =
        {
            {   // 0 DA50 Sacred Standard —— [T10 友方督军+部队 近战+1 untilEndOfTurn] → [同池 trait350 blast=1 untilEndOfTurn]
                "buff=buffType=1;meleeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                "buff=buffType=3;trait=350;traitValue=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
            },
            {   // 1 GOF101 Da Old Ways —— [T90 友方督军/部队 已有 stomp 者 近战+2 untilEndOfTurn] → [同池 excludeTrait=1 尚无 stomp 者 永久 trait1240 stomp]
                "buff=buffType=1;meleeAttackChange=2;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=90;traitsFilter=1240",
                "buff=buffType=3;trait=1240;chosenAbility=30;targetCriteria=excludeTrait=1;friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=90;traitsFilter=1240",
            },
            {   // 2 SAU44 Disruption Blades —— [T10 友方督军+部队 近战+1 untilEndOfTurn] → [同池 traitsFilter=680(Destroyer/frenzied) 者 近战+2 untilEndOfTurn]
                "buff=buffType=1;meleeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                "buff=buffType=1;meleeAttackChange=2;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10;traitsFilter=680",
            },
            {   // 3 TAU43 For The Greater Good —— [T30 点定 trait980 vanguard untilPlayerTurnStart] → [T30 点定 armour+3 untilPlayerTurnStart]
                "buff=buffType=3;trait=980;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=armourChange=3;buffType=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30",
            },
            {   // 4 TAU74 Thundering Rampage —— [T30 点定 近战+3 untilEndOfTurn] → [T90 友方 Infantry 部队 永久 trait460 flank]
                "buff=buffType=1;meleeAttackChange=3;untilEndOfTurn=1;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=3;trait=460;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=90",
            },
            {   // 5 e01e8e93… Rites of Penance —— [T30 点定 近战+3 远程+3 untilPlayerTurnStart] → [T30 点定 trait310 invulnerable untilPlayerTurnStart]
                "buff=buffType=1;meleeAttackChange=3;rangeAttackChange=3;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30",
                "buff=buffType=3;trait=310;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30",
            },
        };

        /// <summary>与 _atomBuffOnlyTimedCanonPairs 同一行的 truth `targeted` 期望（DA50/SAU44=0；其余四卡=1）。</summary>
        static readonly int[] _atomBuffOnlyTimedPairTargeted = { 0, 1, 0, 1, 1, 1 };

        /// <summary>v7 每次施放的来源身份计数（仅用于 TSB Src 标签识别同一实体牌；⛔ 不进任何规则计数/不参与 RNG）。</summary>
        static int _atomTimedStatSourceSeq;

        static string AtomTimedBuffOnlyExpiryLabel(int expiry)
        {
            if (expiry == AtomTimedExpiryEndOfTurn) return "untilEndOfTurn(本回合结束撤)";
            if (expiry == AtomTimedExpiryPlayerTurnStart) return "untilPlayerTurnStart(施放者下个回合开始撤)";
            return "permanent(永久无到期)";
        }

        /// <summary>v7 时限白名单：五个 until* 位全 0 ⇒ 0 永久；仅 untilEndOfTurn==1 ⇒ 1；仅 untilPlayerTurnStart==1 ⇒ 2；其余一律拒。</summary>
        static string AtomTimedBuffOnlyExpiryWhy(CardAbilitiesTruth.BuffDto b, out int expiry)
        {
            expiry = AtomTimedExpiryPermanent;
            if (b == null) return "buff 缺席";
            int e = b.untilEndOfTurn, s = b.untilPlayerTurnStart, en = b.untilEnemyTurnStart, f = b.untilFollowingPlayerTurnStart, n = b.untilNextAttack;
            if (e == 0 && s == 0 && en == 0 && f == 0 && n == 0) { expiry = AtomTimedExpiryPermanent; return null; }
            if (e == 1 && s == 0 && en == 0 && f == 0 && n == 0) { expiry = AtomTimedExpiryEndOfTurn; return null; }
            if (e == 0 && s == 1 && en == 0 && f == 0 && n == 0) { expiry = AtomTimedExpiryPlayerTurnStart; return null; }
            return "until* 旗标不在 v7 白名单（仅全0永久 / 仅untilEndOfTurn=1 / 仅untilPlayerTurnStart=1；实得 end=" + e + " playerStart=" + s + " enemyStart=" + en + " following=" + f + " nextAttack=" + n + "）";
        }

        /// <summary>v7 AddStats 原子封闭判定：固定非负四增量至少一项>0 · valueOptions 全0 · 其余载荷/旗标全中性 · 时限按白名单。返回 null=吻合。</summary>
        static string AtomTimedAddStatsWhy(CardAbilitiesTruth.BuffDto b, out int melee, out int ranged, out int armour, out int health, out int expiry)
        {
            melee = ranged = armour = health = expiry = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1(addStats)";
            if (b.meleeAttackChange < 0 || b.rangeAttackChange < 0 || b.armourChange < 0 || b.healthChange < 0) return "出现负属性增量";
            if (b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0) return "四项属性增量全 0";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带 valueOptions 动态取值";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "夹带费用/随机增量";
            if (b.trait != 0 || b.traitValue != 0 || b.newRace != 0) return "夹带 trait/newRace";
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return "extrinsic/触发器标记非零";
            int exp; string why = AtomTimedBuffOnlyExpiryWhy(b, out exp); if (why != null) return why;
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 permanent/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带 enchantment 引用";
            melee = b.meleeAttackChange; ranged = b.rangeAttackChange; armour = b.armourChange; health = b.healthChange; expiry = exp;
            return null;
        }

        /// <summary>v7 AddTrait 原子封闭判定：buffType=3 · trait∈{310,350,460,980,1240} · trait350 取1..3其余纯存在词 traitValue=0 · 固定非负休眠 melee/range 仅入闸 · 时限按白名单。返回 null=吻合。</summary>
        static string AtomTimedAddTraitWhy(CardAbilitiesTruth.BuffDto b, out int trait, out int traitValue, out int dormantMelee, out int dormantRange, out int expiry)
        {
            trait = traitValue = dormantMelee = dormantRange = expiry = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            if (b.trait != 310 && b.trait != 350 && b.trait != 460 && b.trait != 980 && b.trait != 1240) return "trait=" + b.trait + " 不在 v7 封闭集合{310,350,460,980,1240}";
            if (b.trait == 350)
            {
                if (b.traitValue != 1 && b.traitValue != 2 && b.traitValue != 3) return "trait350(blast) 的 traitValue=" + b.traitValue + " 不在 1/2/3";
            }
            else if (b.traitValue != 0) return "纯存在词 trait" + b.trait + " 的 traitValue=" + b.traitValue + "≠0";
            int exp; string why = AtomTimedBuffOnlyExpiryWhy(b, out exp); if (why != null) return why;
            // 休眠属性例外（同 v6）：bt3 行可带固定非负 melee/range（valueOptions 全0），只入闸/投影/审计，⛔ 执行忽略。
            if (b.meleeAttackChange < 0 || b.rangeAttackChange < 0) return "休眠属性增量为负";
            if (b.armourChange != 0 || b.healthChange != 0) return "bt3 行带 armour/health 增量（不在休眠例外）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带 valueOptions 动态取值";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "夹带费用/随机增量";
            if (b.newRace != 0 || b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return "夹带 newRace/triggerEnchantAnim/extrinsic 旗标";
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 permanentBuff/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带 enchantment 引用";
            trait = b.trait; traitValue = b.traitValue; dormantMelee = b.meleeAttackChange; dormantRange = b.rangeAttackChange; expiry = exp;
            return null;
        }

        /// <summary>v7 已由形状分支核过 targetsAffected/friendlyUnits/enemyUnits/includeHero/includeMinions/includeRemnants/includeSelf/keywordFilter/excludeRace/traitsFilter/excludeTrait；其余维度必须全中性。</summary>
        static string AtomTimedBuffOnlyCriteriaRestZeroWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0) return "夹带 spells/whispers/weapons/heroParts";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "夹带其它 exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0) return "夹带 army 筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "夹带 conditionsFilter/excludeCondition";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "maxTargets=" + c.maxTargets + "/selectMethod=" + c.targetSelectMethod + "≠0（本簇不裁不掷）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        /// <summary>v7 truth criteria 封闭解码：T30 / T10 友方督军+部队 / T10 同池 traitsFilter=680 / T90 友方督军或部队已有 trait1240 / 同池 excludeTrait=1 / T90 友方步兵部队。返回 null 且 shape 非空=命中。</summary>
        static string AtomTimedBuffOnlyCriteriaShapeWhy(CardAbilitiesTruth.CriteriaDto c, out string shape)
        {
            shape = null;
            if (c == null) return "targetCriteria 缺席";
            if (AtomOnlyTaWhy(c, 30) == null) { shape = AtomBuffOnlyShapeChosenTa30; return null; }
            string rest = AtomTimedBuffOnlyCriteriaRestZeroWhy(c);
            if (rest != null) return rest;
            if (c.targetsAffected == 10 && c.friendlyUnits == 1 && c.enemyUnits == 0 && c.includeHero == 1 && c.includeMinions == 1 && c.includeRemnants == 0 && c.includeSelf == 0 && c.keywordFilter == 0 && c.excludeRace == 0)
            {
                if (c.traitsFilter == 0 && c.excludeTrait == 0) { shape = AtomTimedBuffOnlyShapeHeroMinionsTa10; return null; }
                if (c.traitsFilter == 680 && c.excludeTrait == 0) { shape = AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10; return null; }
                return "ta10 友方督军+部队 的 traitsFilter/excludeTrait 组合不在 v7 封闭形状（traitsFilter=" + c.traitsFilter + " excludeTrait=" + c.excludeTrait + "）";
            }
            if (c.targetsAffected == 90 && c.friendlyUnits == 1 && c.enemyUnits == 0 && c.includeHero == 1 && c.includeMinions == 1 && c.includeRemnants == 0 && c.includeSelf == 0 && c.keywordFilter == 0 && c.excludeRace == 0 && c.traitsFilter == 1240)
            {
                if (c.excludeTrait == 0) { shape = AtomTimedBuffOnlyShapeHeroMinionsTrait1240Ta90; return null; }
                if (c.excludeTrait == 1) { shape = AtomTimedBuffOnlyShapeHeroMinionsTrait1240ExcludeTa90; return null; }
            }
            if (c.targetsAffected == 90 && c.friendlyUnits == 1 && c.enemyUnits == 0 && c.includeHero == 0 && c.includeMinions == 1 && c.includeRemnants == 0 && c.includeSelf == 0 && c.keywordFilter == 5 && c.excludeRace == 0 && c.traitsFilter == 0 && c.excludeTrait == 0)
            { shape = AtomTimedBuffOnlyShapeInfantryMinionsTa90; return null; }
            return "targetCriteria 不在 v7 限时封闭形状（T30/T10-HM/T10-HM-680/T90-HM-1240/T90-HM-1240X/T90-IM-KW5；实得 ta=" + c.targetsAffected + " friendly=" + c.friendlyUnits + " hero=" + c.includeHero + " minions=" + c.includeMinions + " kw=" + c.keywordFilter + " traitsFilter=" + c.traitsFilter + " excludeTrait=" + c.excludeTrait + "）";
        }

        /// <summary>v7 truth 单行逐格解码：目标形状六种之一；buff 恰为带白名单时限的 AddStats 或 AddTrait 原子之一（Expiry 写入 spec）。返回 null=吻合。</summary>
        static string AtomTimedBuffOnlyRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomBuffOnlyRowSpec spec)
        {
            spec = new AtomBuffOnlyRowSpec();
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 30) return "chosenAbility=" + lg.chosenAbility + "≠30";
            string shape; string swhy = AtomTimedBuffOnlyCriteriaShapeWhy(lg.targetCriteria, out shape);
            if (swhy != null) return swhy;
            spec.Shape = shape;
            var b = lg.buff;
            if (b == null) return "buff 缺席";
            if (b.buffType == 1)
            {
                int m, r, a, h, exp;
                string why = AtomTimedAddStatsWhy(b, out m, out r, out a, out h, out exp);
                if (why != null) return "AddStats：" + why;
                spec.Kind = AtomAddStatsName; spec.Melee = m; spec.Ranged = r; spec.Armour = a; spec.Health = h; spec.Expiry = exp;
                return null;
            }
            if (b.buffType == 3)
            {
                int tr, tv, dm, dr, exp;
                string why = AtomTimedAddTraitWhy(b, out tr, out tv, out dm, out dr, out exp);
                if (why != null) return "AddTrait：" + why;
                spec.Kind = AtomAddTraitName; spec.TraitNumber = tr; spec.TraitValue = tv; spec.DormantMelee = dm; spec.DormantRange = dr; spec.Expiry = exp;
                return null;
            }
            return "buffType=" + b.buffType + " 不在 v7 原子集合{1 addStats, 3 addTrait}";
        }

        /// <summary>v7 运行期 36 格投影（只读；普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）：六种封闭形状逐格。</summary>
        static bool AtomTimedBuffOnlyRuntimeCriteriaOk(CardDef.CountSetSpec s, string shape)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            int ta, fr, hero, minions, kw, exRace, traits, exTrait;
            if (shape == AtomBuffOnlyShapeChosenTa30) { ta = 30; fr = 0; hero = 0; minions = 0; kw = 0; exRace = 0; traits = 0; exTrait = 0; }
            else if (shape == AtomTimedBuffOnlyShapeHeroMinionsTa10) { ta = 10; fr = 1; hero = 1; minions = 1; kw = 0; exRace = 0; traits = 0; exTrait = 0; }
            else if (shape == AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10) { ta = 10; fr = 1; hero = 1; minions = 1; kw = 0; exRace = 0; traits = 680; exTrait = 0; }
            else if (shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240Ta90) { ta = 90; fr = 1; hero = 1; minions = 1; kw = 0; exRace = 0; traits = 1240; exTrait = 0; }
            else if (shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240ExcludeTa90) { ta = 90; fr = 1; hero = 1; minions = 1; kw = 0; exRace = 0; traits = 1240; exTrait = 1; }
            else if (shape == AtomTimedBuffOnlyShapeInfantryMinionsTa90) { ta = 90; fr = 1; hero = 0; minions = 1; kw = 5; exRace = 0; traits = 0; exTrait = 0; }
            else return false;
            return s.TargetsAffected == ta && s.FriendlyUnits == fr && s.EnemyUnits == 0 && s.IncludeHero == hero && s.IncludeMinions == minions
                && s.IncludeRemnants == 0 && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == kw && s.ExcludeRace == exRace && s.TraitsFilter == traits && s.ExcludeTrait == exTrait
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v7 运行期五个 until* 位逐格等于该 spec 的到期编码（且只允许编码 0/1/2）。</summary>
        static bool AtomTimedBuffOnlyRuntimeUntilOk(int end, int start, int enemy, int following, int nextAttack, int expiry)
        {
            if (expiry == AtomTimedExpiryPermanent) return end == 0 && start == 0 && enemy == 0 && following == 0 && nextAttack == 0;
            if (expiry == AtomTimedExpiryEndOfTurn) return end == 1 && start == 0 && enemy == 0 && following == 0 && nextAttack == 0;
            if (expiry == AtomTimedExpiryPlayerTurnStart) return end == 0 && start == 1 && enemy == 0 && following == 0 && nextAttack == 0;
            return false;
        }

        /// <summary>v7 运行期 AddStats 行逐格核对（固定增量/旗标/时限位与 truth spec 相等）。</summary>
        static bool AtomRuntimeTimedAddStatsRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, AtomBuffOnlyRowSpec r)
        {
            if (b == null || r == null) return false;
            if (b.Ab != 0 || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != 1 || b.MeleeAttackChange != r.Melee || b.RangeAttackChange != r.Ranged || b.ArmourChange != r.Armour || b.HealthChange != r.Health) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (!AtomTimedBuffOnlyRuntimeUntilOk(b.UntilEndOfTurn, b.UntilPlayerTurnStart, b.UntilEnemyTurnStart, b.UntilFollowingPlayerTurnStart, b.UntilNextAttack, r.Expiry)) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>v7 运行期 AddTrait 行逐格核对（trait 号/原值/休眠属性/旗标/时限位与 truth spec 相等）。</summary>
        static bool AtomRuntimeTimedAddTraitRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, AtomBuffOnlyRowSpec r)
        {
            if (b == null || r == null) return false;
            if (b.Ab != 0 || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != 3 || b.Trait != r.TraitNumber || b.TraitValue != r.TraitValue || b.NewRace != 0) return false;
            if (b.MeleeAttackChange != r.DormantMelee || b.RangeAttackChange != r.DormantRange || b.ArmourChange != 0 || b.HealthChange != 0) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (!AtomTimedBuffOnlyRuntimeUntilOk(b.UntilEndOfTurn, b.UntilPlayerTurnStart, b.UntilEnemyTurnStart, b.UntilFollowingPlayerTurnStart, b.UntilNextAttack, r.Expiry)) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        static bool AtomTimedBuffOnlyRuntimeBuffRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, AtomBuffOnlyRowSpec r)
        {
            if (b == null || r == null) return false;
            if (r.Kind == AtomAddStatsName) return AtomRuntimeTimedAddStatsRowOk(b, expectedLg, r);
            if (r.Kind == AtomAddTraitName) return AtomRuntimeTimedAddTraitRowOk(b, expectedLg, r);
            return false;
        }

        /// <summary>v7 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomTimedBuffOnlyRuntimeProjectionWhy(CardDef card, int expectedTargeted, AtomBuffOnlyRowSpec r0, AtomBuffOnlyRowSpec r1)
        {
            if (card.IsUnit || card.CardType != 20) return "v7 runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != expectedTargeted) return "v7 runtime Targeted=" + card.Targeted + " 与 truth targeted=" + expectedTargeted + " 不一致";
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 2) return "v7 runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠2";
            var r0r = rows[0]; var r1r = rows[1];
            if (r0r == null || r0r.Ab != 0 || r0r.Lg != 0 || r0r.Trigger != 0 || r0r.TriggerValue != 0 || r0r.Ca != 30 || r0r.Pa != 0) return "v7 runtime trigger 行[0] 不是 {Ab0,Lg0,Trigger0,TV0,Ca30,Pa0}";
            if (r1r == null || r1r.Ab != 0 || r1r.Lg != 1 || r1r.Trigger != 0 || r1r.TriggerValue != 0 || r1r.Ca != 30 || r1r.Pa != 0) return "v7 runtime trigger 行[1] 不是 {Ab0,Lg1,Trigger0,TV0,Ca30,Pa0}";
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读；目标形状以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned) return "v7 runtime abilityTargetCriteria 未知（旧表）";
            if (!AtomTimedBuffOnlyRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 0), r0.Shape)) return "v7 runtime AbilityTargetCriteriaAt(0,0) 与 truth 行0 形状(" + r0.Shape + ")不一致";
            if (!AtomTimedBuffOnlyRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, 1), r1.Shape)) return "v7 runtime AbilityTargetCriteriaAt(0,1) 与 truth 行1 形状(" + r1.Shape + ")不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 2) return "v7 runtime abilityBuffs 行数=" + (buffs == null ? "null" : buffs.Count.ToString()) + "≠2（truth 两行各一 AddStats/AddTrait 原子）";
            bool ok0 = false, ok1 = false;
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (AtomTimedBuffOnlyRuntimeBuffRowOk(b, 0, r0)) { if (ok0) return "v7 runtime abilityBuffs 行0 重复"; ok0 = true; }
                else if (AtomTimedBuffOnlyRuntimeBuffRowOk(b, 1, r1)) { if (ok1) return "v7 runtime abilityBuffs 行1 重复"; ok1 = true; }
                else return "v7 runtime abilityBuffs 有行不匹配 truth 任一行原子（lg=" + (b != null ? b.Lg.ToString() : "null") + "；truth 行0=" + r0.Kind + "/" + r0.Shape + "/exp" + r0.Expiry + " 行1=" + r1.Kind + "/" + r1.Shape + "/exp" + r1.Expiry + "）";
            }
            if (!ok0 || !ok1) return "v7 runtime abilityBuffs 缺 truth 行0或行1 原子";
            for (int lg = 0; lg < 2; lg++)
            {
                var d = card.AbilityDamageAt(0, lg);
                if (d == null || d.Ab != 0 || d.Lg != lg || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return "v7 runtime abilityDamage(0," + lg + ") 非全零中性占位";
                if (card.AbilityHealAt(0, lg) != null) return "v7 runtime abilityHeal(0," + lg + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, lg) != null) return "v7 runtime abilityMana(0," + lg + ") 非空（truth 无能量载荷）";
                if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, lg), lg)) return "v7 runtime abilitySummon(0," + lg + ") 不是全零中性占位";
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v7 runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v7 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v7 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v7 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v7 runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            if (card.TryGetCondition(0, 0, "target", out cs) || card.TryGetCondition(0, 1, "target", out cs)) return "v7 runtime unitConditions 有 (0,lg,target) 行";
            return null;
        }

        /// <summary>v7 形状 → 五行封闭字段：ta / friendly / includeHero / includeMinions / keywordFilter / traitsFilter / excludeTrait。</summary>
        static void AtomTimedBuffOnlyShapeFields(string shape, out int ta, out int friendly, out int hero, out int minions, out int kw, out int traits, out int exTrait)
        {
            ta = 30; friendly = 0; hero = 0; minions = 0; kw = 0; traits = 0; exTrait = 0;
            if (shape == AtomBuffOnlyShapeChosenTa30) return;
            ta = (shape == AtomTimedBuffOnlyShapeHeroMinionsTa10 || shape == AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10) ? 10 : 90;
            friendly = 1;
            if (shape == AtomTimedBuffOnlyShapeHeroMinionsTa10) { hero = 1; minions = 1; return; }
            if (shape == AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10) { hero = 1; minions = 1; traits = 680; return; }
            if (shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240Ta90) { hero = 1; minions = 1; traits = 1240; return; }
            if (shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240ExcludeTa90) { hero = 1; minions = 1; traits = 1240; exTrait = 1; return; }
            // T90-IM-KW5：仅友方 Infantry 部队
            hero = 0; minions = 1; kw = 5;
        }

        static StructuredStatCostBuffRow AtomTimedBuffOnlyAddStatsRow(string cardId, AtomBuffOnlyRowSpec r)
        {
            int ta, fr, hero, minions, kw, traits, exTrait;
            AtomTimedBuffOnlyShapeFields(r.Shape, out ta, out fr, out hero, out minions, out kw, out traits, out exTrait);
            return new StructuredStatCostBuffRow
            {
                CardId = cardId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Ta = ta,
                Melee = r.Melee, Ranged = r.Ranged, Armour = r.Armour, Health = r.Health,
                FriendlyUnits = fr, EnemyUnits = 0, IncludeHero = hero, IncludeMinions = minions, IncludeSelf = 0, KeywordFilter = kw, TraitsFilter = traits,
            };
        }

        /// <summary>v7 限时 AddStats 交给既有 TsbApplyAddStats 的只读行（Expiry 映射到 TtbUntil*；Name=卡名作 SourceCard）。</summary>
        static StructuredTimedStatBuffRow AtomTimedBuffOnlyTimedStatsRow(string cardId, string display, AtomBuffOnlyRowSpec r)
        {
            int ta, fr, hero, minions, kw, traits, exTrait;
            AtomTimedBuffOnlyShapeFields(r.Shape, out ta, out fr, out hero, out minions, out kw, out traits, out exTrait);
            return new StructuredTimedStatBuffRow
            {
                CardId = cardId, Name = display, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0,
                Melee = r.Melee, Ranged = r.Ranged, Armour = r.Armour, Health = r.Health,
                Expiry = r.Expiry == AtomTimedExpiryEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                Ta = ta, FriendlyUnits = fr, EnemyUnits = 0, IncludeHero = hero, IncludeMinions = minions, IncludeSelf = 0, KeywordFilter = kw, TraitsFilter = traits,
            };
        }

        /// <summary>v7 编译：live truth 两行 canon 逐字命中六对固定快照 + 逐格 + 运行期投影。true ⇒ plan；任一不符 false（不认领/旧路）；仅运行期投影不符记 Drift。</summary>
        static bool TryCompileTacticBuffOnlyTimedPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            if (tc.cardType != 20 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 2 || lgs[0] == null || lgs[1] == null) return false;
            if (lgs[0].chosenAbility != 30) return false;   // 只可能是两行 ca30（其余旧分流原样）
            // ── ① 整卡 canon 固定快照：truth 两行须逐字等于六对机读快照之一；不命中 ⇒ 静默 false（非本形状/truth 漂移，零计数零 Drift）──
            string live0 = GtCanonLogic(lgs[0]), live1 = GtCanonLogic(lgs[1]);
            int pair = -1;
            for (int k = 0; k < _atomBuffOnlyTimedCanonPairs.GetLength(0); k++)
                if (string.Equals(live0, _atomBuffOnlyTimedCanonPairs[k, 0], StringComparison.Ordinal) && string.Equals(live1, _atomBuffOnlyTimedCanonPairs[k, 1], StringComparison.Ordinal)) { pair = k; break; }
            if (pair < 0) return false;
            // ── ② 整卡 / ability 头 + 逐行逐格（canon 命中的卡再显式核一遍；头部任何漂移 ⇒ false）──
            if (tc.targeted != _atomBuffOnlyTimedPairTargeted[pair]) return false;
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            if (GtCanonAbility(ab) != null) return false;
            var specs = new AtomBuffOnlyRowSpec[2];
            for (int i = 0; i < 2; i++)
            {
                var lg = lgs[i];
                if (lg.chosenAbility != 30) return false;
                if (!AtomLogicCoreNonBuffNeutral(lg) || !PilotTruthDamageNeutral(lg.damage)) return false;
                AtomBuffOnlyRowSpec sp;
                if (AtomTimedBuffOnlyRowTruthWhy(lg, out sp) != null) return false;
                specs[i] = sp;
            }
            // ── ③ 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路（⛔ 不半执行）──
            string rwhy = AtomTimedBuffOnlyRuntimeProjectionWhy(card, tc.targeted, specs[0], specs[1]);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            var steps = new List<StructuredAtomStep>(2);
            for (int i = 0; i < 2; i++)
            {
                var sp = specs[i]; var lg = lgs[i];
                int ta, fr, hero, minions, kw, traits, exTrait;
                AtomTimedBuffOnlyShapeFields(sp.Shape, out ta, out fr, out hero, out minions, out kw, out traits, out exTrait);
                // ta10 形状（DA50 两行、SAU44 两行：己方督军+全部在场非残骸部队）复用波3 只读视图；T30/ta90 不走 Wave3（Wave3=null）。
                StructuredDamageHealWave3Plan w3 = null;
                if (ta == 10)
                {
                    var row = new StructuredDamageHealWave3Row
                    {
                        CardId = card.Id, TriggerNumber = 0, Keyword = null, Ca = 30, Ta = 10,
                        Amount = 0, MaxAmount = 0, DamageType = 0, ValueOptions = 0,
                        FriendlyUnits = 1, EnemyUnits = 0, IncludeHero = hero, IncludeMinions = minions, IncludeRemnants = 0,
                        ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                        KeywordFilter = kw, ExcludeRace = 0, TraitsFilter = traits, ExcludeTrait = exTrait,
                    };
                    w3 = new StructuredDamageHealWave3Plan { Row = row, CardId = card.Id, TriggerNumber = 0, Ca = 30, Ta = 10, Keyword = null, TacticLane = true, Logic = lg };
                }
                if (sp.Kind == AtomAddStatsName)
                {
                    var addRow = AtomTimedBuffOnlyAddStatsRow(card.Id, sp);
                    var trow = sp.Expiry == AtomTimedExpiryPermanent ? null : AtomTimedBuffOnlyTimedStatsRow(card.Id, display, sp);
                    steps.Add(new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = i, Ca = 30, Amount = 0, Logic = lg, Wave3 = w3, AddStats = addRow, TimedStats = trow, TargetShape = sp.Shape, Expiry = sp.Expiry });
                }
                else
                {
                    // StructuredTraitBuffRow.Expiry 直接取本 lane 的 0/1/2（= TbPerm/TbUntilEndOfTurn/TbUntilPlayerTurnStart）；永久不建 TempBuff，限时由 TbApplyTrait 建既有 TempBuff。
                    var tr = new StructuredTraitBuffRow
                    {
                        CardId = card.Id, Name = display, Tactic = true, Ca = 30, Pa = 0,
                        TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, Expiry = sp.Expiry,
                    };
                    steps.Add(new StructuredAtomStep
                    {
                        Kind = AtomAddTraitName, LogicIndex = i, Ca = 30, Amount = 0, Logic = lg, Wave3 = w3, TargetShape = sp.Shape, Trait = tr,
                        TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, DormantMelee = sp.DormantMelee, DormantRange = sp.DormantRange, Expiry = sp.Expiry,
                    });
                }
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = steps[0].Kind + "+" + steps[1].Kind, Keyword = null, Lane = AtomLaneTacticBuffOnlyTimed,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v7 逐步目标解算（只复用原版口径：ta30 点定 / ta10 波3 解算器 / ta90 TargetCriteriaEval.Matches 判 chosen 当前态）。null=判不了（gap）。</summary>
        static List<UnitState> AtomTimedBuffOnlyResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            if (st == null) { gap = "step null"; return null; }
            string shape = st.TargetShape;
            if (shape == AtomBuffOnlyShapeChosenTa30)
            {
                // AbilityLogic__GetTargets.c:192-207：ta30 只把 targetCard 放进池（非 null 才放），不筛不裁；死活/残骸由后续施加原语判。
                var one = new List<UnitState>(1);
                if (chosen != null) one.Add(chosen);
                return one;
            }
            if (shape == AtomTimedBuffOnlyShapeHeroMinionsTa10 || shape == AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10)
            {
                // GetTargets.c:972-989 ta10：本方在场池（含督军按 includeHero；不含残骸按 includeRemnants=0）→ FilterMethods.CheckIfMeetsCriteria
                // （friendlyUnits=1 / includeHero=1 / includeMinions=1 / [traitsFilter=680 当前 Destroyer]）。走波3 唯一解算器，maxTargets=0 不裁不掷。
                if (st.Wave3 == null) { gap = "ta10 缺 Wave3 只读视图"; return null; }
                var list = ResolveStructuredDamageHealWave3Targets(ctx, owner, null, chosen, st.Wave3);
                if (list == null) { gap = "ta10 波3 目标解算返回 null"; return null; }
                return list;
            }
            if (shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240Ta90 || shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240ExcludeTa90 || shape == AtomTimedBuffOnlyShapeInfantryMinionsTa90)
            {
                // GetTargets.c:747-760：targetCard 非空先入池、不返回 → :1081-1095 公共 FilterMethods.CheckIfMeetsCriteria
                // （ta90：候选==chosen 才继续常规格：friendlyUnits=1 / includeHero|includeMinions / keywordFilter=5 或 traitsFilter=1240 + excludeTrait）。
                // FilterMethods__MeetsTraitCriteria.c:31-52 读候选当前 activeEffects（静态卡面 + 运行时授予的永久/限时 trait 都算）⇒ 引擎 TargetCriteriaEval.TraitPasses → u.Has(key) 当前态。
                var res = new List<UnitState>(1);
                if (chosen == null) return res;
                var tc = st.Logic != null ? st.Logic.targetCriteria : null;
                var set = EnvActingCriteriaFromTruth(tc);
                if (set == null) { gap = "criteria 映射为空"; return null; }
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, chosen, null, null, chosen, out g, actingCard: null);
                if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                if (ok.Value) res.Add(chosen);
                return res;
            }
            gap = "未知 TargetShape=" + (shape ?? "null");
            return null;
        }

        /// <summary>v7 日志/审计：某目标身上该 trait + 该 timingBits 的 addTrait 生效记录条数（不含 extrinsic）。</summary>
        static int AtomTimedBuffOnlyTraitRecordCount(UnitState t, string keyword, int timingBits)
        {
            if (t == null || t.TraitEffects == null) return 0;
            int n = 0;
            for (int i = 0; i < t.TraitEffects.Count; i++)
            {
                var r = t.TraitEffects[i];
                if (r != null && r.Trait == keyword && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) n++;
            }
            return n;
        }

        /// <summary>v7 执行体：先解齐两行目标表 → Synapse 守卫（chosen 或任一已解目标）→ 计数 → 逐行逐目标施加既有唯一原语（限时/永久 AddStats：TsbApplyAddStats / ScbApplyAddStats；AddTrait：TbApplyTrait）。0 RNG、不建第二套到期器。</summary>
        static bool TryExecuteStructuredAtomBuffOnlyTimedTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Steps == null || plan.Steps.Count != 2) return false;
            // ① 防御性步骤核对 + 逐步解出目标表（空表合法=该行 0 目标；null=判不了 ⇒ 整卡 false 零计数零状态，⛔ 不半执行）。
            var resolved = new List<UnitState>[2];
            for (int i = 0; i < 2; i++)
            {
                var st = plan.Steps[i];
                if (st == null) return false;
                if (st.Kind == AtomAddStatsName)
                {
                    if (st.Expiry != AtomTimedExpiryPermanent && st.Expiry != AtomTimedExpiryEndOfTurn && st.Expiry != AtomTimedExpiryPlayerTurnStart) return false;
                    if (st.Expiry == AtomTimedExpiryPermanent) { if (st.AddStats == null) return false; }
                    else { if (st.TimedStats == null || st.AddStats == null) return false; }
                }
                else if (st.Kind == AtomAddTraitName)
                {
                    if (st.Trait == null || TbTraitKeyOfNumber(st.Trait.TraitNumber) == null) return false;
                    if (st.Trait.Expiry != AtomTimedExpiryPermanent && st.Trait.Expiry != AtomTimedExpiryEndOfTurn && st.Trait.Expiry != AtomTimedExpiryPlayerTurnStart) return false;
                }
                else return false;
                if (st.TargetShape != AtomBuffOnlyShapeChosenTa30 && st.TargetShape != AtomTimedBuffOnlyShapeHeroMinionsTa10 && st.TargetShape != AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10
                    && st.TargetShape != AtomTimedBuffOnlyShapeHeroMinionsTrait1240Ta90 && st.TargetShape != AtomTimedBuffOnlyShapeHeroMinionsTrait1240ExcludeTa90 && st.TargetShape != AtomTimedBuffOnlyShapeInfantryMinionsTa90) return false;
                string gap;
                var list = AtomTimedBuffOnlyResolveTargets(ctx, owner, chosen, st, out gap);
                if (list == null)
                {
                    ctx.Log("原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i + "：目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            // ② Synapse 守卫（与 v4/v6/W2/B03 同口径，在计数与施加之前）：chosen 或任一已解目标带突触 ⇒ 整卡 false、零计数、零状态，让回旧复读路。
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                return false;
            }
            for (int i = 0; i < 2; i++)
            {
                var list = resolved[i];
                for (int j = 0; j < list.Count; j++)
                {
                    var t = list[j];
                    if (t != null && t.Has(KeywordTable.Synapse))
                    {
                        ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：step" + i + " 目标表含突触（Synapse）单位 " + (t.Name ?? "?") + " ⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                        return false;
                    }
                }
            }
            // ③ 两行目标表都确定且无突触：记账并逐行按 truth 行序施加。
            _atomKit.Inc("executions");
            int buffHits = 0;
            string source = string.IsNullOrEmpty(card.Name) ? plan.CardId : card.Name;
            // 每次施放一个新来源令牌（= 原版每次打出的战术牌是不同 enchantingCard 实例；仅 TsbApplyAddStats 的 Src 标签用，影响同源护甲合并判定）。
            string castToken = "atomv7:" + plan.CardId + "#" + (++_atomTimedStatSourceSeq);
            for (int i = 0; i < 2; i++)
            {
                var st = plan.Steps[i];
                var targets = resolved[i];
                _atomKit.Inc("steps");
                if (st.Kind == AtomAddStatsName)
                {
                    var w = st.AddStats;
                    bool timed = st.Expiry != AtomTimedExpiryPermanent;
                    string by = "原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·step" + i;
                    int stepHits = 0;
                    string detail = "";
                    for (int j = 0; j < targets.Count; j++)
                    {
                        var t = targets[j];
                        if (t == null) continue;
                        int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                        int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        bool ok = timed ? TsbApplyAddStats(ctx, t, st.TimedStats, owner, castToken, by) : ScbApplyAddStats(ctx, t, w, 1, by);
                        int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        if (ok) { stepHits++; buffHits++; _atomKit.Inc("buffed"); }
                        int slot = MobEvent300Rules.SlotOf(ctx, t);
                        if (detail.Length > 0) detail += "；";
                        detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (t.IsRemnant ? ",残骸" : "") + (t.IsAlive ? "" : ",已死") + ") "
                            + "Attack " + atk0 + "→" + t.Attack + " RangedAttack " + rng0 + "→" + t.RangedAttack
                            + " Armour " + arm0 + "→" + t.Armor + " Health " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth
                            + (timed ? " TempBuffs " + tb0 + "→" + tb1 : "")
                            + (ok ? " ✓" : " ✗未生效");
                    }
                    ctx.Log(by + "：组合步骤 " + i + "/2 ca30 buffOthers（" + st.TargetShape + " · " + AtomTimedBuffOnlyExpiryLabel(st.Expiry) + " addStats 固定值 fold=1）melee+" + w.Melee + " ranged+" + w.Ranged + " armour+" + w.Armour + " health+" + w.Health
                        + " ⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
                }
                else
                {
                    var tr = st.Trait;
                    string keyword = TbTraitKeyOfNumber(tr.TraitNumber);
                    int writeVal = TbInternalValue(tr.TraitValue);
                    int timingBits = TbTimingBits(tr.Expiry);
                    bool timed = tr.Expiry != TbPerm;
                    string by = "原子引擎[" + AtomAddTraitName + "]·" + plan.CardId + "·step" + i;
                    int stepHits = 0;
                    string detail = "";
                    for (int j = 0; j < targets.Count; j++)
                    {
                        var t = targets[j];
                        if (t == null) continue;
                        int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        int kv0 = t.KwValue(keyword);
                        int rec0 = AtomTimedBuffOnlyTraitRecordCount(t, keyword, timingBits);
                        bool ok = TbApplyTrait(ctx, t, tr, owner, source, by);
                        int kv1 = t.KwValue(keyword);
                        int rec1 = AtomTimedBuffOnlyTraitRecordCount(t, keyword, timingBits);
                        int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                        if (ok) { stepHits++; buffHits++; _atomKit.Inc("buffed"); }
                        int slot = MobEvent300Rules.SlotOf(ctx, t);
                        if (detail.Length > 0) detail += "；";
                        // before→after：已有⇔KwValue>0（卡面静态/其它来源/永久记录）；新挂=原先没有该 trait；合并/叠加=原先已有记录（并入既有记录或新挂一条 timing 不同的记录叠在已有层数上）。
                        string state = kv0 > 0 ? ("已有→" + (rec1 > rec0 ? "新挂记录叠加" : "并入已有记录合并")) : "新挂";
                        detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (t.IsRemnant ? ",残骸" : "") + (t.IsAlive ? "" : ",已死") + ") "
                            + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + " 写入层数 " + writeVal + "：KwValue " + kv0 + "→" + kv1 + "，记录 " + rec0 + "→" + rec1 + " · " + state
                            + (timed ? " · 限时TempBuff " + tb0 + "→" + tb1 : " · 永久无TempBuff")
                            + (ok ? " ✓" : " ✗未生效");
                    }
                    ctx.Log(by + "：组合步骤 " + i + "/2 ca30 buffOthers（" + st.TargetShape + " · " + AtomTimedBuffOnlyExpiryLabel(tr.Expiry) + " addTrait(3) " + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + "（写入层数 " + writeVal + "）· 休眠属性 melee+" + st.DormantMelee + " ranged+" + st.DormantRange
                        + " 仅入闸/投影、⛔不施加 [CardScript__AddEffect.c:461-697 case3 不施加属性增量（休眠）]）⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
                }
            }
            fired = buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 2 步（buffHits=" + buffHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v7 只读自检门：是否命中纯增益战术正文限时/混合 AddStats/AddTrait 组合（独立 lane `tactic_body_buffonly_timed`；不改旧 v2–v6 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsTimedBuffTacticForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticBuffOnlyTimed;
        }

        /// <summary>v6 只读自检门：是否命中纯增益战术正文永久 AddStats/AddTrait 组合（独立 lane `tactic_body_buffonly`；不改旧 v2/v4/v5 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsBuffOnlyTacticForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticBuffOnly;
        }

        /// <summary>v4 只读自检门：是否命中 ca30 buffOthers 两行永久 addStats 封闭形状（独立 lane；不改旧 StructuredAtomOwnsTacticBodyForTest 的 v2 口径）。</summary>
        public static bool StructuredAtomOwnsBuffOthersTacticForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticBuffOthers;
        }

        /// <summary>v5 只读自检门：是否命中关键词部队路 ca30 buffOthers ta10 友方全体含自己（EC7 lane；不改旧 v3 口径）。</summary>
        public static bool StructuredAtomOwnsFriendlyAddStatsKeywordForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneKeywordUnitAddStatsFriendly;
        }

        /// <summary>v5 只读自检门：是否命中战术 [FixedDamage→Stun ta90 敌方部队]（BL73 lane；不改旧 v2 ForTest 认领集 AM42/ASH45）。</summary>
        public static bool StructuredAtomOwnsDamageStunTa90TacticForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticBodyDamageStunTa90;
        }

        /// <summary>战术正文所有权只读谓词（仅供断言/诊断）：战术卡且整份逻辑行可编译成原子计划（v2 [FixedDamage,Stun] 口径不变）。</summary>
        public static bool StructuredAtomOwnsTacticBodyForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticBody;
        }

        /// <summary>直接调同一战术执行入口（仅供断言；⛔ 生产侧别调）。</summary>
        public static bool StructuredAtomTryExecuteTacticForTest(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredAtomTactic(ctx, owner, card, chosen, out fired);
        }

        // ── 只读自检门（仅供 Editor 断言；⛔ 生产侧别调）──────────────────────────────────────────────────────
        public static bool StructuredAtomOwnsKeywordForTest(CardDef card, string keyword)
        {
            string k = AtomKeywordOf(keyword);
            if (k == null || card == null) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan)) return false;
            return string.Equals(plan.Keyword, k, StringComparison.Ordinal);
        }

        /// <summary>该卡若命中原子形状则返回其绑定关键字（如 regiment/penitence/ecstasy/ambush），否则 null。</summary>
        public static string StructuredAtomKeywordForCardForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) ? plan.Keyword : null;
        }

        /// <summary>把已编译计划投影成审计快照（唯一构建体；v1–v6 字段超集，旧断言只读自己的字段）。</summary>
        static AtomEngineSnapshot[] AtomSnapshotFromPlan(StructuredAtomPlan plan)
        {
            int n = plan.Steps != null ? plan.Steps.Count : 0;
            var kinds = new string[n]; var amts = new int[n];
            var shapes = new string[n]; var sm = new int[n]; var sr = new int[n]; var sa = new int[n]; var sh = new int[n];
            var str = new int[n]; var stv = new int[n]; var sdm = new int[n]; var sdr = new int[n];
            var sexp = new int[n]; // v7（只增）：逐步到期编码；旧 lane 的 Step.Expiry 恒 0
            for (int i = 0; i < n; i++)
            {
                kinds[i] = plan.Steps[i].Kind; amts[i] = plan.Steps[i].Amount; shapes[i] = plan.Steps[i].TargetShape;
                var w = plan.Steps[i].AddStats;
                if (w != null) { sm[i] = w.Melee; sr[i] = w.Ranged; sa[i] = w.Armour; sh[i] = w.Health; }
                // v6（只增）：AddTrait 步骤的 trait 号/原值/bt3 行内休眠增量；非 Trait 步骤保持 0。
                if (plan.Steps[i].Kind == AtomAddTraitName) { str[i] = plan.Steps[i].TraitNumber; stv[i] = plan.Steps[i].TraitValue; sdm[i] = plan.Steps[i].DormantMelee; sdr[i] = plan.Steps[i].DormantRange; }
                sexp[i] = plan.Steps[i].Expiry;
            }
            return new[]
            {
                new AtomEngineSnapshot { CardId = plan.CardId, Name = plan.Name, Atom = plan.Atom, Keyword = plan.Keyword, Lane = plan.Lane, TriggerNumber = plan.TriggerNumber, Amount = plan.Amount, StepKinds = kinds, StepAmounts = amts,
                    StepTargetShapes = shapes, StepMelee = sm, StepRanged = sr, StepArmour = sa, StepHealth = sh,
                    StepTraits = str, StepTraitValues = stv, StepDormantMelee = sdm, StepDormantRanged = sdr, StepExpiry = sexp },
            };
        }

        /// <summary>v1–v5 通用原子审计快照（只读；口径冻结）：只报告 v1–v5 lane 的计划，未命中/非该面返回空数组。
        /// v6 `tactic_body_buffonly` 不经本面（保持旧 B492–B496 的 ForTest 认领/计数面逐字不变；B496 data.allAtomClaims.v5Totals 锁 18 卡 25 行）；v6 走 StructuredAtomBuffOnlySnapshotForTest。
        /// v7 `tactic_body_buffonly_timed` 同样不经本面（旧 B496 notOurs 里的 SAU44 等仍读空快照）；v7 走 StructuredAtomBuffOnlyTimedSnapshotForTest。</summary>
        public static AtomEngineSnapshot[] StructuredAtomSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan)) return new AtomEngineSnapshot[0];
            if (plan.Lane == AtomLaneTacticBuffOnly || plan.Lane == AtomLaneTacticBuffOnlyTimed) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        /// <summary>v6 只读审计快照（仅供断言/诊断）：仅当卡命中 `tactic_body_buffonly` lane 时返回 1 条，否则空数组（⛔ 不含 v7 限时 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomBuffOnlySnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneTacticBuffOnly) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        /// <summary>v7 只读审计快照（仅供断言/诊断）：仅当卡命中 `tactic_body_buffonly_timed` lane 时返回 1 条，否则空数组。</summary>
        public static AtomEngineSnapshot[] StructuredAtomBuffOnlyTimedSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneTacticBuffOnlyTimed) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        /// <summary>直接调同一执行入口（绕开 FireTriggerAt 泵；仅供断言验三态/计数；⛔ 生产侧别调）。</summary>
        public static bool StructuredAtomTryExecuteKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredAtomKeyword(ctx, carrier, keyword, chosen, out fired);
        }
    }
}
