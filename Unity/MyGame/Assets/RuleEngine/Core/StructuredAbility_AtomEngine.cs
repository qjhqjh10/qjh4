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
            /// <summary>AddStats 步骤交给 B03 唯一永久属性原语 ScbApplyAddStats 的只读视图（ca40 buffSelf ta20 ⇒ 作用在载体自己）。</summary>
            public StructuredStatCostBuffRow AddStats;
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
        //  ⛔ 不收 BL73（stun 行 ta90 多目标）、GOF30/GOF52（带 buff/summon 兄弟载荷）；它们仍归旧路。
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
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 1) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 2 || lgs[0] == null || lgs[1] == null) return false;
            var lg0 = lgs[0]; var lg1 = lgs[1];

            // 步骤 0：FixedDamage（ca10 · ta30 chosen · 固定点伤）
            if (lg0.chosenAbility != 10 || !AtomLogicCoreNeutral(lg0)) return false;
            if (AtomChosenTa30Why(lg0.targetCriteria) != null) return false;
            var d0 = lg0.damage;
            if (d0 == null || d0.minDamage <= 0 || d0.minDamage != d0.maxDamage || d0.damageType != 0 || d0.valueOptions != 0) return false;

            // 步骤 1：Stun（ca130 · 同一 ta30 点定目标；缓冲 damage 为休眠残值：缺省或正固定值同型，只入闸不施放）
            if (lg1.chosenAbility != 130 || !AtomLogicCoreNeutral(lg1)) return false;
            if (AtomChosenTa30Why(lg1.targetCriteria) != null) return false;
            var d1 = lg1.damage;
            bool dormantAbsent = d1 == null || (d1.minDamage == 0 && d1.maxDamage == 0 && d1.damageType == 0 && d1.valueOptions == 0);
            bool dormantFixed = d1 != null && d1.minDamage > 0 && d1.minDamage == d1.maxDamage && d1.damageType == 0 && d1.valueOptions == 0;
            if (!dormantAbsent && !dormantFixed) return false;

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

        /// <summary>战术正文所有权只读谓词（仅供断言/诊断）：战术卡且整份逻辑行可编译成原子计划。</summary>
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

        public static AtomEngineSnapshot[] StructuredAtomSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan)) return new AtomEngineSnapshot[0];
            int n = plan.Steps != null ? plan.Steps.Count : 0;
            var kinds = new string[n]; var amts = new int[n];
            for (int i = 0; i < n; i++) { kinds[i] = plan.Steps[i].Kind; amts[i] = plan.Steps[i].Amount; }
            return new[]
            {
                new AtomEngineSnapshot { CardId = plan.CardId, Name = plan.Name, Atom = plan.Atom, Keyword = plan.Keyword, Lane = plan.Lane, TriggerNumber = plan.TriggerNumber, Amount = plan.Amount, StepKinds = kinds, StepAmounts = amts },
            };
        }

        /// <summary>直接调同一执行入口（绕开 FireTriggerAt 泵；仅供断言验三态/计数；⛔ 生产侧别调）。</summary>
        public static bool StructuredAtomTryExecuteKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredAtomKeyword(ctx, carrier, keyword, chosen, out fired);
        }
    }
}
