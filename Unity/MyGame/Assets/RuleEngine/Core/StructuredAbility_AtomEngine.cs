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
        // 会话496 · v8：部队关键词路 AddTrait 组合（ca40 buffSelf ta20 self；永久 / untilEndOfTurn；独立 lane `keyword_unit_addtrait`，⛔ 不改 v1–v7 认领/计数/快照面）
        internal const string AtomLaneKeywordUnitAddTrait = "keyword_unit_addtrait";
        internal const string AtomUnitAddTraitShapeSelf = "ta20_self_ca40_buffSelf";
        // 会话496续 · v9：纯固定伤害多行战术正文 lane `tactic_body_damage_rows`（四卡八行；不认卡号，机读 canon 固定快照＋live truth 逐格＋运行期投影；⛔ 不改 v1–v8 口径/计数/快照面）
        internal const string AtomLaneTacticDamageRows = "tactic_body_damage_rows";
        internal const string AtomTacticDamageRowsShapeChosenTa30 = "ta30_chosen";
        internal const string AtomTacticDamageRowsShapeAdjacentEnemyHmrTa110 = "ta110_adjacent_enemy_hmr";
        // 会话497 · v10：普通打出的正向属性增益战术参数化 lane（不认卡号；事实表 canon + 逐格白名单 + 运行期投影；独立 lane，⛔ 不改 v1–v9 认领/计数/快照面）
        internal const string AtomLaneTacticPositiveStats = "tactic_body_positive_stats";
        // 会话498 · v11：定值普通伤害能力族参数化 lane `tactic_body_fixed_damage`（ca10 doDamage 固定 min==max>0 Normal/vo0 · 1..4 行 · ta30/ta10 仅敌/ta110 · 休眠 buff/summon 只入闸不施放；独立 lane，⛔ 不改 v1–v10 认领/计数/快照面）
        internal const string AtomLaneTacticFixedDamage = "tactic_body_fixed_damage";
        internal const int AtomFixedDamageMaxRows = 4;
        internal const string AtomFixedDamageShapeChosenTa30 = "ta30_chosen";
        internal const string AtomFixedDamageShapeAdjacentEnemyHmrTa110 = "ta110_adjacent_enemy_hmr";
        // 会话498 · v12：部队关键词路正向属性增益 AddStats 参数化 lane `keyword_unit_positive_stats`（ca40 buffSelf ta20 self / ca30 buffOthers ta10 友军含自己；bt1 正向固定增量；永久/EOT；独立 lane，⛔ 不改 v1–v11）
        internal const string AtomLaneKeywordUnitPositiveStats = "keyword_unit_positive_stats";
        internal const int AtomKwPosMaxRows = 4;
        internal const string AtomKwPosShapeSelfTa20 = "ta20_self_buffSelf";
        // 会话499 · v13：普通正文「单步 AddTrait（TbApplyTrait）」参数化 lane `body_single_addtrait`（战术正文 trigger0 + 部队 Rally trigger0 关键词；机读 canon 事实表＋逐格＋运行期投影；独立 lane，⛔ 不改 v1–v12）
        internal const string AtomLaneBodySingleAddTrait = "body_single_addtrait";
        internal const int AtomSingleAddTraitMaxRows = 3;
        internal const string AtomSingleAddTraitKeyRally = "rally";
        // 会话499 · v14：W3-EC 第一刀 部队关键词多步 lane `keyword_unit_ec_actions`（EC18 Stimulation710 / EC24 Cruelty720；独立 lane，不改 v1–v13 口径）
        internal const string AtomLaneKeywordUnitEcActions = "keyword_unit_ec_actions";
        internal const int AtomEcMaxRows = 2;
        // 会话500 · v15：普通卡固定治疗参数化 lane `heal_fixed`（ta30 点定 chosen；部队 Rally trigger0 或战术正文 trigger0；唯一口 RuleCore.HealUnit；独立 lane，⛔ 不改 v1–v14 认领/计数/快照面）
        internal const string AtomLaneHealFixed = "heal_fixed";
        internal const string AtomHealFixedName = "Heal";
        internal const string AtomHealFixedKeyRally = "rally";
        // 会话500 · v16：EC21 多 ability 关键词路 lane `keyword_unit_ec_multi_ability`（owner `atom_keyword_unit_ec_multi_ability`；715→ab0 自疗2 / 710→ab1 永久远程+1；按 requested keyword 选 ability；独立 lane，⛔ 不改 v1–v15）
        internal const string AtomLaneEcMultiAbility = "keyword_unit_ec_multi_ability";
        internal const string AtomEcMultiKeywordEcstasy = "ecstasy";
        internal const string AtomEcMultiKeywordStimulation = "stimulation";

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
            // 会话499 · v14 末尾追加（前四项顺序不动）：EC Stimulation710 / Cruelty720
            new AtomTriggerBinding { Trigger = 710, Keyword = KeywordTable.Stimulation },
            new AtomTriggerBinding { Trigger = 720, Keyword = KeywordTable.Cruelty },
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
            /// <summary>v10：正向属性增益战术步骤的目标形状/到期逐格规格（旧 v1–v9 步骤为 null，不参与旧行为）。</summary>
            public AtomPosStatsRowSpec PosStats;
            /// <summary>v11：定值普通伤害步骤的逐格真值规格（含休眠 buff 残键登记；旧 v1–v10 步骤为 null，不参与旧行为）。</summary>
            public AtomFixedDamageRowSpec FixedDamage;
            /// <summary>v12：部队关键词路 AddStats 步骤的逐格真值规格（旧 v1–v11 步骤为 null，不参与旧行为）。</summary>
            public AtomKwPosRowSpec KwPos;
            /// <summary>v13：普通正文单步 AddTrait 步骤的逐格真值规格（旧 v1–v12 步骤为 null，不参与旧行为）。</summary>
            public AtomSingleAddTraitRowSpec SingleTrait;
            /// <summary>v14：EC 关键词部队多步行规格（旧 v1–v13 步骤为 null，不参与旧行为）。</summary>
            public AtomEcRowSpec Ec;
            /// <summary>v15：普通卡固定治疗步骤的真值规格（旧 v1–v14 步骤为 null，不参与旧行为）。</summary>
            public AtomHealFixedRowSpec HealFixed;
            /// <summary>v16：EC21 多 ability 单步规格（旧 v1–v15 步骤为 null，不参与旧行为）。</summary>
            public AtomEcMultiRowSpec EcMulti;
            /// <summary>v17：部队关键词固定模板召唤步骤的真值规格（旧 v1–v16 步骤为 null，不参与旧行为）。</summary>
            public AtomSummonFixedRowSpec SummonFixed;
            /// <summary>v18：普通战术正文手牌减费步骤的真值规格（旧 v1–v17 步骤为 null，不参与旧行为）。</summary>
            public AtomCostReduceRowSpec CostReduce;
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
            // 会话499 · v14：W3-EC 部队关键词多步 lane（独立；事实表未命中静默 false 零计数零 Drift，v13 Rally 前缀/下方旧分流逐字不变）。
            if (TryCompileUnitKeywordEcActionsPlan(card, tc, out plan)) return true;
            // 会话499 · v13：部队 Rally(trigger0) 单步 AddTrait 参数化 lane（独立；事实表未命中静默 false，零计数零 Drift，下方旧分流逐字不变）。
            if (TryCompileUnitRallySingleAddTraitPlan(card, tc, out plan)) return true;
            // 会话500 · v15：普通卡固定治疗参数化 lane（部队 Rally trigger0 · ta30；独立；事实表未命中静默 false，零计数零 Drift，下方旧分流逐字不变）。
            if (TryCompileUnitRallyHealFixedPlan(card, tc, out plan)) return true;
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            string kw = null;
            for (int i = 0; i < _atomTriggerBindings.Length && kw == null; i++)
                if (ab.trigger == _atomTriggerBindings[i].Trigger) kw = _atomTriggerBindings[i].Keyword;
            if (kw == null) return false;                                   // 未登记触发号：不是本引擎的目标形状

            // 会话496 · v8：部队关键词路 [AddTrait ×2/×3]（ca40 buffSelf ta20 self；永久/untilEndOfTurn；自有 canon+逐格+运行期投影闸，⛔ 不认卡号）。
            //   自有 ability 头口径（含 GSC69 abilityContext=0 与 SOR27 ctx40）；未命中返回 false 照旧走下面旧形状（v1–v7 逐字未动）。
            if (TryCompileUnitKeywordAddTraitPlan(card, tc, ab, kw, out plan)) return true;
            // 会话498 · v12：部队关键词路正向属性增益 AddStats 参数化 lane（独立；事实表未命中静默 false，零计数零 Drift；旧分流逐字不变）。
            if (TryCompileUnitKeywordPositiveStatsPlan(card, tc, ab, kw, out plan)) return true;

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
            // 会话499 · v13：普通正文单步 AddTrait 参数化 lane（独立；事实表未命中静默 false，零计数零 Drift，下方旧分流逐字不变）。
            if (TryCompileTacticSingleAddTraitPlan(card, tc, out plan)) return true;
            // 会话500 · v15：普通卡固定治疗参数化 lane（战术正文 trigger0 · ta30；独立；事实表未命中静默 false，零计数零 Drift，下方旧分流逐字不变）。
            if (TryCompileTacticHealFixedPlan(card, tc, out plan)) return true;
            // 会话498 · v11：定值普通伤害能力族参数化 lane（独立；事实表未命中静默 false，零计数零 Drift，下方旧分流逐字不变）。
            if (TryCompileTacticFixedDamagePlan(card, tc, out plan)) return true;
            // 会话497 · v10：正向属性增益战术参数化 lane（独立；事实表未命中静默 false，零计数零 Drift，下方旧分流逐字不变）。
            if (TryCompileTacticPositiveStatsPlan(card, tc, out plan)) return true;
            // 会话495 · v6：纯增益战术正文 AddStats/AddTrait 永久组合（独立 lane `tactic_body_buffonly`；不认卡号，只认整卡 canon 固定快照）。
            // 会话496续 · v9：纯固定伤害多行战术正文（独立 lane `tactic_body_damage_rows`；不认卡号，只认整卡 canon 固定快照＋逐格＋运行期投影）。
            //   ⛔ 仅当 truth 逐字命中 v9 四对 canon 之一才接管；未命中静默 false（零计数零 Drift），下方旧分流逐字不变。
            if (TryCompileTacticDamageRowsPlan(card, tc, out plan)) return true;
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
            // 会话512 续作 · 线 reanimate：部队 Rally(trigger0)/调度关键词(ca320 sibling) 的 ca430 封闭形先问 LineA.Reanimate 部队入口。
            if (LineAReanimateHandlesUnitKeyword(carrier.Card, keyword)) return true;
            // v22：EC19 Threnodic Noise Marine 整卡 lane（仅事实表 EC19 × ecstasy；事实快筛先于 v20/v17/v16/v19/v15/v13/通用绑定；
            //   truth 漂移静默 false 零计数零 Drift，运行期投影漂移只记一次 Drift 并直接交回旧路，⛔ 不再落其它 Atom 路重复编译）。
            if (AtomEc19RequestEntry(carrier.Card, keyword) != null)
            {
                AtomEc19Plan ec19Plan;
                return TryCompileAtomEc19Plan(carrier.Card, keyword, out ec19Plan) && ec19Plan != null && ec19Plan.Lane == AtomLaneEc19;
            }
            // v20：trigger145 Codex 单位整卡（六卡事实表 × codex；事实快筛先于 v17/v16/v19/v15/v13/通用绑定；truth/运行期漂移只记一次 Drift 并直接交回旧路，⛔ 不再落其它 Atom 路重复编译）。
            if (AtomCodex145RequestEntry(carrier.Card, keyword) != null)
            {
                AtomCodex145Plan codex145Plan;
                return TryCompileAtomCodex145Plan(carrier.Card, keyword, out codex145Plan) && codex145Plan != null && codex145Plan.Lane == AtomLaneCodex145Unit;
            }
            // v17：部队关键词路固定模板召唤 lane（仅事实表四卡 × Artifice560/Strike580/Codex145；事实快筛先于 v16/v15/v13/旧绑定；漂移只记一次 Drift 并直接交回旧路，⛔ 不再落其它 Atom 路重复编译）。
            if (AtomSummonFixedRequestEntry(carrier.Card, keyword) != null)
            {
                StructuredAtomPlan summonFixedPlan;
                return TryCompileUnitSummonFixedPlan(carrier.Card, keyword, out summonFixedPlan) && summonFixedPlan != null && summonFixedPlan.Lane == AtomLaneKeywordUnitSummonFixed;
            }
            // v16：EC21 多 ability 关键词路（仅 ecstasy/stimulation；事实表先筛，非 EC21/其它词立即 false 零编译；漂移只记一次并直接交回旧路，⛔ 不再落 v15/v13/通用重复编译）。
            if (AtomEcMultiRequestCard(carrier.Card, keyword))
            {
                StructuredAtomPlan multiPlan;
                return TryCompileEcMultiAbilityPlan(carrier.Card, keyword, out multiPlan) && multiPlan != null && multiPlan.Lane == AtomLaneEcMultiAbility;
            }
            // v19：普通卡 Rally 点定眩晕 lane（仅事实表 GSC21/SAU17 × rally；事实快筛先于 v15/v13/通用绑定；漂移只记一次 Drift 并直接交回旧路，⛔ 不再落其它 Atom 路重复编译）。
            if (AtomCtlStunRequestEntry(carrier.Card, keyword) != null)
            {
                AtomCtlStunPlan ctlStunPlan;
                return TryCompileAtomCtlStunPlan(carrier.Card, keyword, out ctlStunPlan) && ctlStunPlan != null && ctlStunPlan.Lane == AtomLaneControlStun;
            }
            // v15：部队 Rally 固定治疗 lane（仅关键词 rally；事实表先筛，非本 lane 立即 false 不编译；旧绑定表不扩、TriggerBindingCount 仍 6）。
            if (StructuredAtomRallyHealFixedOwnsKeyword(carrier.Card, keyword)) return true;
            if (AtomHealFixedIsRallyCard(carrier.Card, keyword)) return false;   // v15 事实表卡漂移：本次已记 Drift，直接交回旧路，⛔ 不再让 v13/通用路重复编译同一张卡
            // v13：部队 Rally 单步 AddTrait lane（仅关键词 rally；旧绑定表不扩、TriggerBindingCount 仍 4；未命中静默 false）。
            if (StructuredAtomRallySingleAddTraitOwnsKeyword(carrier.Card, keyword)) return true;
            // 会话507 · W3-D2a：ca100 多模板随机池普通卡（truth/runtime 封闭形状、无卡号白名单；旧 v1–v22 全部未认领才到这里；未命中/不符静默 false）。
            if (StructuredChoiceCa100HandlesKeyword(carrier.Card, keyword)) return true;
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
            // v22：EC19 Threnodic Noise Marine 整卡两行（TbApplyTrait → HealUnit；独立计数/独立执行体，先按事实表+requested keyword 筛，非本 lane 立即 false 零计数零编译；漂移仅编译时记一次 Drift 并直接返回 false，⛔ 不再落 v20/v17/v19/v16/v15/v13/通用重复编译）。
            if (AtomEc19RequestEntry(carrier.Card, keyword) != null)
                return TryExecuteStructuredAtomEc19Keyword(ctx, carrier, keyword, chosen, out fired);
            // v20：trigger145 Codex 单位整卡（唯一原语 Draw/HealUnit/ScbApplyAddStats/TbApplyTrait；独立执行体先按事实表/关键词筛，非本 lane 立即 false 零计数；旧 v1–v19 分支逐字未动）。
            if (AtomCodex145RequestEntry(carrier.Card, keyword) != null)
                return TryExecuteStructuredAtomCodex145Keyword(ctx, carrier, keyword, chosen, out fired);
            // v17：部队关键词路固定模板召唤（Artifice560/Strike580/Codex145；事实快筛非本 lane 立即 false 零计数零编译；事实卡 runtime 漂移由编译记一次 Drift 并直接返回 false，⛔ 不再落 v16/v15/v13/通用重复编译）。
            if (AtomSummonFixedRequestEntry(carrier.Card, keyword) != null)
                return TryExecuteStructuredAtomSummonFixedKeyword(ctx, carrier, keyword, chosen, out fired);
            // v16：EC21 多 ability 关键词路（先按事实表+requested keyword 筛，非本 lane 立即 false 零计数零编译；漂移仅编译时记一次 Drift 并直接返回 false，⛔ 不再落旧路重复编译）。
            if (AtomEcMultiRequestCard(carrier.Card, keyword))
                return TryExecuteStructuredAtomEcMultiKeyword(ctx, carrier, keyword, out fired);
            // v19：普通卡 Rally 点定眩晕（唯一口 CtlStunOne；独立执行体，先按事实表/关键词筛，非本 lane 立即 false 零计数；旧 v1–v17 分支逐字未动）。
            if (AtomCtlStunRequestEntry(carrier.Card, keyword) != null)
                return TryExecuteStructuredAtomCtlStunKeyword(ctx, carrier, keyword, chosen, out fired);
            // v15：部队 Rally 固定治疗（唯一口 HealUnit；独立执行体，先按事实表/关键词筛，非本 lane 立即 false 零计数；旧 v1–v14 分支逐字未动）。
            if (TryExecuteStructuredAtomRallyHealFixedKeyword(ctx, carrier, keyword, chosen, out fired)) return true;
            if (AtomHealFixedIsRallyCard(carrier.Card, keyword)) return false;   // v15 事实表卡漂移：已记 Drift 且整卡零计数零状态，直接回落旧路，⛔ 不再让 v13/通用路重复编译
            // v13：部队 Rally(trigger0) 单步 AddTrait 独立分支（非 rally/未命中返回 false 零计数，下方旧关键词执行体逐字继续）。
            if (TryExecuteStructuredAtomRallySingleAddTraitKeyword(ctx, carrier, keyword, chosen, out fired)) return true;
            // 会话507 · W3-D2a：ca100 多模板随机池（部队关键词路 670/580/680；旧 v1–v22/事实表全部未认领之后；独立计数 _choiceCa100Kit，不触 _atomKit）。
            if (TryExecuteStructuredChoiceCa100Keyword(ctx, carrier, keyword, chosen, out fired)) return true;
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
            // v8：部队关键词路 AddTrait 组合（SOR27 Rage 永久 / GSC69 Ambush untilEndOfTurn）⇒ 独立执行体；v1–v5 原路径逐字未动。
            if (plan.Lane == AtomLaneKeywordUnitAddTrait)
                return TryExecuteStructuredAtomUnitAddTraitKeyword(ctx, owner, carrier, plan, out fired);
            // v12：部队关键词路正向属性增益参数化 AddStats（独立 lane；目标表解齐/Synapse 口径/计数/原语委派都在执行体内，旧 v1–v11 分支逐字未动）。
            if (plan.Lane == AtomLaneKeywordUnitPositiveStats)
                return TryExecuteStructuredAtomUnitPositiveStatsKeyword(ctx, owner, carrier, plan, out fired);
            // v14：EC 部队关键词多步 lane（EC18 AddStats→Heal / EC24 AddStats→AddTrait；独立执行体，旧 v1–v13 分支逐字未动）。
            if (plan.Lane == AtomLaneKeywordUnitEcActions)
                return TryExecuteStructuredAtomEcKeyword(ctx, owner, carrier, plan, out fired);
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
            // v18：普通战术正文 ca50 buffHand 固定减费 lane（仅事实表登记卡在此专属分流；未登记卡下方旧分流逐字不变）。
            if (AtomCostReduceIsFactCard(card)) return TryExecuteStructuredAtomHandCostReduceTactic(ctx, owner, card, chosen, out fired);
            // v21：普通战术正文 治疗＋增益/特性 混合整卡 lane（仅事实表登记卡在此专属分流；漂移整卡拒认交回旧路；未登记卡下方旧分流逐字不变）。
            if (AtomHealBuffIsFactCard(card)) return TryExecuteStructuredAtomHealBuffTactic(ctx, owner, card, chosen, out fired);
            StructuredAtomPlan plan;
            // v23 接线前置：旧通用原子编译（v4/v6/v7/v9/v10/v11/v13/v15…）先判；下面 v23 只在旧编译 false 且未记旧 Drift 时尝试（旧 v1–v22 行为逐字不变）。
            int oldAtomDriftBeforeV23 = _atomKit.DriftRejects;
            if (!TryCompileStructuredAtomPlan(card, out plan))
            {
                // v23：通用行序列组合执行器（不认卡号、无逐卡事实表；truth 封闭形状 + 运行期投影）。旧 v1–v22 全部未认领才到这里；
                // 旧 lane 运行期漂移（上面已记旧 Drift）⇒ v23 不接手，逐字 return false 交回旧 ResolveOps 正文主路。未命中静默 false 零计数零 Drift。
                if (_atomKit.DriftRejects == oldAtomDriftBeforeV23 && TryExecuteStructuredAtomRowComposerTactic(ctx, owner, card, chosen, out fired)) return true;
                // 会话507 · W3-D2a：ca100 多模板随机池（普通战术正文；旧 v1–v23 全部未认领且旧 Drift 未增才尝试；独立计数 _choiceCa100Kit）。
                if (_atomKit.DriftRejects == oldAtomDriftBeforeV23 && TryExecuteStructuredChoiceCa100Tactic(ctx, owner, card, chosen, out fired)) return true;
                // 会话509 · D2b：ca70/ca100 动态池纯随机（普通战术正文 trigger0；旧 v1–v23/D2a 全部未认领且旧 Drift 未增才尝试；独立计数 _choiceDynKit）。
                if (_atomKit.DriftRejects == oldAtomDriftBeforeV23 && TryExecuteStructuredChoiceDynamicPoolTactic(ctx, owner, card, chosen, out fired)) return true;
                // 会话511 · Wave4 · enchant：普通战术正文 ca30 buffType12/15 附魔文本型活性 buff 挂载（独立 owner `_enchBuffKit`；旧 v1–v23/D2a/D2b/W5 均未认领才尝试；无卡号白名单、封闭形状闸）。
                if (_atomKit.DriftRejects == oldAtomDriftBeforeV23 && TryExecuteStructuredEnchantBuffTactic(ctx, owner, card, chosen, out fired)) return true;
                return false;
            }
            // v6：纯增益战术正文 [AddStats/AddTrait ×2] 永久（独立 lane；Synapse 守卫/目标表解齐/计数都在执行体内，旧 v4/v5 分支逐字未动）。
            if (plan.Lane == AtomLaneTacticBuffOnly)
                return TryExecuteStructuredAtomBuffOnlyTactic(ctx, owner, card, chosen, plan, out fired);
            // v7：限时/混合 [AddStats/AddTrait ×2]（独立 lane；目标表解齐/Synapse 守卫/计数/到期原语委派都在执行体内，旧 v6/v4/v5 分支逐字未动）。
            if (plan.Lane == AtomLaneTacticBuffOnlyTimed)
                return TryExecuteStructuredAtomBuffOnlyTimedTactic(ctx, owner, card, chosen, plan, out fired);
            // v9：纯固定伤害多行战术（独立 lane；目标表按 truth 行序先解齐再逐行走唯一 Hurt；旧 v2–v8 分支逐字未动）。
            if (plan.Lane == AtomLaneTacticDamageRows)
                return TryExecuteStructuredAtomTacticDamageRows(ctx, owner, card, chosen, plan, out fired);
            // v13：普通正文单步 AddTrait 参数化 lane（独立；Synapse 守卫/目标表解齐/计数/TbApplyTrait 委派都在执行体内，旧 v2–v12 分支逐字未动）。
            if (plan.Lane == AtomLaneBodySingleAddTrait)
                return TryExecuteStructuredAtomSingleAddTraitTactic(ctx, owner, card, chosen, plan, out fired);
            // v15：普通卡固定治疗战术正文（唯一口 HealUnit；独立执行体，旧 v1–v14 分支逐字未动）。
            if (plan.Lane == AtomLaneHealFixed)
                return TryExecuteStructuredAtomHealFixedTactic(ctx, owner, card, chosen, plan, out fired);
            // v10：普通打出的正向属性增益战术参数化 lane（独立；旧 v1–v9 分支逐字未动）。
            if (plan.Lane == AtomLaneTacticPositiveStats)
                return TryExecuteStructuredAtomTacticPositiveStats(ctx, owner, card, chosen, plan, out fired);
            // v11：定值普通伤害能力族（独立 lane；目标表按 truth 行序先解齐再逐行走唯一 Hurt；旧 v1–v10 分支逐字未动）。
            if (plan.Lane == AtomLaneTacticFixedDamage)
                return TryExecuteStructuredAtomTacticFixedDamage(ctx, owner, card, chosen, plan, out fired);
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
        /// <summary>逐步目标解算 · 会话501 起为薄适配：把 v4 的 (shape, chosen, truth criteria 行) 原样喂给共享只读契约 RuleCore.ResolveUnitTargets（Core/RuleCore.TargetContracts.cs · TargetResolver v1），再按旧返回形态回填。null=判不了（gap，整卡回落旧路）；空表=合法 0 目标。</summary>
        /// <remarks>
        /// 来源/口径：本函数原先手写的 ta30 点定 / ta90 先入池再过 TargetCriteriaEval.Matches / ta110 AdjacentUnits 原序再过 Matches，已整段收进契约（离线原版 AbilityLogic.GetTargets.c 的 [T2]/[T3] 与 P0 直接档），本函数不再自带任何筛选或裁剪逻辑。
        /// 入参映射（逐项对旧实现）：ThisCard=null、ActingCard=null（战术正文无载体；旧 Matches 第 6 参 / actingCard 参即 null，不是漏填）、Chosen=chosen、CasterSeat=owner（旧 Matches 第 2 参 owner）、
        ///   CriteriaRow=st.Logic.targetCriteria、Role=Buff（v1 不读，仅语义标注）、CommitRandom=true（真实结算口径；v4 canon maxTargets=0 ⇒ 契约尾段不进裁剪、0 次 GetRandomInt，游标不动）。
        /// v4 canon 封闭（TryCompileTacticBuffOthersPlan + AtomBuffOthersTa90Why/Ta110Why/CriteriaRestZeroWhy）：编译计划两步恒带 lg0/lg1（非 null），shape 与 criteria.targetsAffected 对绑（ta30↔30 / ta90↔90 / ta110↔110）、
        ///   conditionsFilter=0 且 excludeCondition=0 ⇒ 契约不造 cond、maxTargets=0 且 targetSelectMethod=0 ⇒ 不进随机档；故契约对 Ok/Empty/Indeterminate 三态以外不产出任何东西。
        /// 返回映射：Ok ⇒ new List&lt;UnitState&gt;(res.Ordered)（旧实现也每次回新 List，调用方可自由持有）；Empty ⇒ new List&lt;UnitState&gt;()；Indeterminate ⇒ null，gap=res.Detail（即同一 Matches 的 gap 原文；ta90 旧码原样透传，ta110 旧码对空 gap 兜底「TargetCriteriaEval.Matches 返回 null」，逐形保留）；
        ///   Unsupported/InvalidRequest/NeedsRandomCommit/NeedsChoice ⇒ null+gap 出声（不静默空表、不半执行）。后四态在编译计划可达域内不可能出现（criteria_row_missing / criteria_map_failed 的日志文案按旧「criteria 映射为空」保持）。
        /// 主对话裁定（会话501）：唯一有意行为差 = ta110 且 chosen!=null 但 !chosen.IsAlive —— 旧 v4 未判活仍取相邻并可能给活邻居加 buff；契约回 Empty（与 Status 面 v9/v13 一致、与自然出牌不可选死目标一致）。接受契约收紧；
        ///   Editor/B515_AtomV4Resolver_Assert.cs 用直调执行入口钉死：claimed=true、fired=0、executions=1、steps=2、buffed=0、declined=1、邻居零变化、RNG 游标不动。调用点/Synapse 整卡守卫/施加原语/计数与日志文案均未改。
        /// 回滚：把本函数（含本注释）恢复为会话500 的 44 行手写版（eng_v4_resolver/v4resolver.patch 反向应用，或 apply_v4resolver.py 的 OLD_BLOCK）；无数据/存档/schema/日志格式变更。
        /// </remarks>
        static List<UnitState> AtomBuffOthersResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            if (st == null) { gap = "step null"; return null; }
            string shape = st.TargetShape;
            bool ta30 = shape == AtomBuffShapeChosenTa30;
            bool ta90 = shape == AtomBuffShapeFriendlyBeastTa90;
            bool ta110 = shape == AtomBuffShapeAdjacentFriendlyMinionsTa110;
            if (!ta30 && !ta90 && !ta110) { gap = "未知 TargetShape=" + (shape ?? "null"); return null; }
            // 旧 :1516：ta90/ta110 在 chosen==null 时直接回空表（不映射 criteria、不记 gap、不碰随机）。契约对 ta90/ta110 的 null chosen 同样回 Empty（不经尾段裁剪）。
            if (!ta30 && chosen == null) return new List<UnitState>();

            var req = new UnitTargetRequest
            {
                Ctx = ctx,
                CasterSeat = owner,              // 旧 Matches 第 2 参 owner（thisCard.isPlayer 基准）
                ThisCard = null,                 // 战术正文无载体：旧 Matches 第 6 参传 null
                ActingCard = null,               // 旧实现从不给 actingCard（v4 形状也不含 ta120/80）
                Chosen = chosen,                 // ta30 直接档唯一输入 / ta90 候选兼 targetCard / ta110 锚点
                CriteriaRow = st.Logic != null ? st.Logic.targetCriteria : null, // 编译计划两步恒带 lg0/lg1；契约按 targetsAffected 分派（canon 与 shape 对绑）
                Role = TargetPayloadRole.Buff,   // v1 未消费，仅语义标注
                CommitRandom = true,             // 生产结算口径；v4 canon maxTargets=0 ⇒ 契约尾段不裁、零抽取
            };
            UnitTargetResolution res = ResolveUnitTargets(req);
            switch (res.Status)
            {
                case TargetStatus.Ok:
                    // 旧实现每次都回新 List；这里同样回新 List，调用方/日志/计数零改动。
                    return new List<UnitState>(res.Ordered);
                case TargetStatus.Empty:
                    return new List<UnitState>();
                case TargetStatus.Indeterminate:
                    // Matches 三值 null（唯一合法来源 = 谓词判不了）。旧 ta90 原样透传 gap（空则调用方日志打 "?"）；
                    // 旧 ta110 对空 gap 兜底固定文案。契约 Detail 即 Matches 的 gap 原文 ⇒ 逐形还原旧日志。
                    gap = ta90 ? res.Detail : (string.IsNullOrEmpty(res.Detail) ? "TargetCriteriaEval.Matches 返回 null" : res.Detail);
                    return null;
                default:
                    // NeedsRandomCommit / NeedsChoice / Unsupported / InvalidRequest：v4 canon 不产出（非裁剪、直接档/筛选档、criteria 已封闭）。
                    // 万一出现：按旧「判不了 ⇒ null」同义回落整卡（不半执行、不掷骰、不空表冒充成功）；旧 set==null 的 gap 文案保持。
                    if (res.Error == "criteria_row_missing" || res.Error == "criteria_map_failed") gap = "criteria 映射为空";
                    else gap = !string.IsNullOrEmpty(res.Detail) ? res.Detail
                        : !string.IsNullOrEmpty(res.Error) ? res.Error
                        : ("resolver status=" + res.Status);
                    return null;
            }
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

        /// <summary>v6 逐步目标解算 · 会话502 起为薄适配：把 v6 的 (shape, chosen, truth criteria 行) 原样喂给共享只读契约 RuleCore.ResolveUnitTargets（Core/RuleCore.TargetContracts.cs · TargetResolver v1），再按旧返回形态回填。null=判不了（gap，整卡回落旧路）；空表=合法 0 目标。</summary>
        /// <remarks>
        /// 来源/口径：本函数原先手写的 ta30 点定 / ta10 经波3 ResolveStructuredDamageHealWave3Targets（carrier=null）/ ta90 先判身份再过 TargetCriteriaEval.Matches，已收进契约（离线原版 AbilityLogic.GetTargets.c 的 [T2]/[T3] 与 ta10 公共池），本函数不再自带任何筛选、建池、排序或裁剪逻辑。
        /// 入参映射（逐项对旧实现）：ThisCard=null、ActingCard=null（战术正文无载体；旧 Matches 第 6 参 / actingCard 参即 null，不是漏填）、Chosen=chosen、CasterSeat=owner、CriteriaRow=st.Logic.targetCriteria、Role=Buff（v1 不读）、CommitRandom=true（真实结算口径）。
        /// v6 canon 封闭（TryCompileTacticBuffOnlyPlan → AtomBuffOnlyRowTruthWhy / AtomBuffOnlyTa10InfantryWhy / AtomBuffOnlyTa90VehicleWhy + AtomBuffOthersCriteriaRestZeroWhy）：两步恒带非 null 的 lg 与 targetCriteria；
        ///   criteria.targetsAffected 与 shape 对绑（ta30↔30 / ta10↔10 / ta90↔90）；conditionsFilter=excludeCondition=0 ⇒ 契约不造 cond（旧 ta90 固定传 null、旧 ta10 合成行条件位恒 0）；maxTargets=targetSelectMethod=0 ⇒ 不进裁剪、0 次 GetRandomInt；selectFromChooseResolution=0、excludeEnchantments 空、friendly/enemy∈{0,1} ⇒ 契约形状闸全过。
        /// ta10：旧走 Wave3 的 ta10 分支 = 按 owner→对方枚举双方棋盘存活单位 + 存活督军 → Matches（carrier=null、chosen、cond=null、actingCard=null）→ StableSortByPlayOrder；契约 TargetContractsPoolTa10 + Matches + ApplyTrim 同池同序同筛选；canon maxTargets=0 ⇒ 零裁剪零 RNG。编译计划的 ta10 步骤恒带 Wave3 只读视图；旧「缺 Wave3 视图」guard 与 gap 文案保留（非 canon 直构 step 才可能触达）。
        /// 返回映射：Ok ⇒ new List&lt;UnitState&gt;(res.Ordered)；Empty ⇒ new List&lt;UnitState&gt;()；ta90 chosen==null 仍提前回空表（旧不映射 criteria、不记 gap）；Indeterminate/gap：ta90 = Matches 的 gap 原文（空则旧兜底「TargetCriteriaEval.Matches 返回 null」），ta10 = 旧固定文案「ta10 波3 目标解算返回 null」并照旧记一次 NoteStructuredDamageHealTargetGap 诊断警告，ta30 = Detail；Unsupported/InvalidRequest/NeedsRandomCommit/NeedsChoice ⇒ null+gap 出声（criteria_row_missing / criteria_map_failed 按旧「criteria 映射为空」），不静默空表、不半执行。
        /// 主对话裁定（会话502）：v6 canon 可达域内新旧逐分支等价（无死锚点/裁剪差）；仅编译计划不可产出的退化输入（ta30 且 st.Logic/targetCriteria 为 null：旧回 [chosen]/空表，今契约缺行 ⇒ null+gap）改走出声回退。Editor/B518_AtomV6V7Resolver_Assert.cs 的 WIRE 段以合成 step 直调本函数钉住「已切契约」，其余为真行为回归。
        /// 回滚：把本函数（含本注释）恢复为会话501 收尾的 39 行手写版（eng_v6v7_resolver/v6v7resolver.patch 反向，或 apply_v6v7resolver.py 的 OLD_V6_BLOCK）；无数据/存档/schema/日志格式变更。
        /// </remarks>
        static List<UnitState> AtomBuffOnlyResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            if (st == null) { gap = "step null"; return null; }
            string shape = st.TargetShape;
            bool ta30 = shape == AtomBuffOnlyShapeChosenTa30;
            bool ta10 = shape == AtomBuffOnlyShapeFriendlyInfantryTa10;
            bool ta90 = shape == AtomBuffOnlyShapeFriendlyVehicleTa90 || shape == AtomBuffOnlyShapeFriendlyNonVehicleTa90;
            if (!ta30 && !ta10 && !ta90) { gap = "未知 TargetShape=" + (shape ?? "null"); return null; }
            // 旧 ta90 chosen==null：直接回空表（不映射 criteria、不记 gap）；契约同样回 Empty，提前返回保持旧顺序。
            if (ta90 && chosen == null) return new List<UnitState>();
            // 旧 ta10 缺 Wave3 只读视图 ⇒ null + 专属 gap；编译计划 ta10 步骤恒带视图，保留 guard 仅为非 canon 直构 step 逐字同旧。
            if (ta10 && st.Wave3 == null) { gap = "ta10 缺 Wave3 只读视图"; return null; }

            var req = new UnitTargetRequest
            {
                Ctx = ctx,
                CasterSeat = owner,              // 旧 Matches 第 2 参 owner / Wave3 的 owner
                ThisCard = null,                 // 战术正文无载体：旧 Matches 第 6 参传 null（Wave3 的 carrier 亦为 null）
                ActingCard = null,               // 旧实现从不给 actingCard（v6 形状也不含 ta120/ta80）
                Chosen = chosen,                 // ta30 唯一输入 / ta90 候选兼 targetCard / ta10 仅作 Matches 的 targetCard 透传
                CriteriaRow = st.Logic != null ? st.Logic.targetCriteria : null, // 编译计划两步恒带 lg（canon 已核）；契约按 targetsAffected 分派
                Role = TargetPayloadRole.Buff,   // v1 未消费，仅语义标注
                CommitRandom = true,             // 生产结算口径；v6 canon maxTargets=0 ⇒ 契约尾段不裁、零抽取
            };
            UnitTargetResolution res = ResolveUnitTargets(req);
            switch (res.Status)
            {
                case TargetStatus.Ok:
                    return new List<UnitState>(res.Ordered);   // 旧实现每次回新 List
                case TargetStatus.Empty:
                    return new List<UnitState>();
                case TargetStatus.Indeterminate:
                    if (ta10)
                    {
                        // 旧 Wave3 判不了时经 NoteStructuredDamageHealTargetGap 留一行诊断警告（按卡去重，文本=Matches gap 原文）；旧适配再统一回填固定文案。
                        NoteStructuredDamageHealTargetGap(st.Wave3 != null ? st.Wave3.CardId : null, string.IsNullOrEmpty(res.Detail) ? "TargetCriteriaEval.Matches 返回 null" : res.Detail);
                        gap = "ta10 波3 目标解算返回 null";
                        return null;
                    }
                    // ta90：Matches 三值 null 的唯一合法来源；旧码空 gap 兜底固定文案，非空原样透传。ta30 契约不产出 Indeterminate。
                    gap = string.IsNullOrEmpty(res.Detail) ? "TargetCriteriaEval.Matches 返回 null" : res.Detail;
                    return null;
                default:
                    // NeedsRandomCommit / NeedsChoice / Unsupported / InvalidRequest：v6 canon 不产出（非裁剪、直接档/筛选档、criteria 已封闭）；万一出现按旧「判不了 ⇒ null」出声回退整卡。
                    if (ta10)
                    {
                        if (res.Error == "criteria_map_failed") NoteStructuredDamageHealTargetGap(st.Wave3 != null ? st.Wave3.CardId : null, "criteria 映射为空");   // 旧 Wave3 同源（truth criteria 映射失败）
                        gap = "ta10 波3 目标解算返回 null";
                        return null;
                    }
                    if (res.Error == "criteria_row_missing" || res.Error == "criteria_map_failed") gap = "criteria 映射为空";
                    else gap = !string.IsNullOrEmpty(res.Detail) ? res.Detail
                        : !string.IsNullOrEmpty(res.Error) ? res.Error
                        : ("resolver status=" + res.Status);
                    return null;
            }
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

        /// <summary>v7 逐步目标解算 · 会话502 起为薄适配：把 v7 的 (shape, chosen, truth criteria 行) 原样喂给共享只读契约 RuleCore.ResolveUnitTargets（Core/RuleCore.TargetContracts.cs · TargetResolver v1），再按旧返回形态回填。null=判不了（gap，整卡回落旧路）；空表=合法 0 目标。</summary>
        /// <remarks>
        /// 来源/口径：本函数原先手写的 ta30 点定 / ta10 经波3 ResolveStructuredDamageHealWave3Targets（carrier=null）/ ta90 先判身份再过 TargetCriteriaEval.Matches（trait1240 当前态含运行时授予、keyword5 步兵），已收进契约（离线原版 AbilityLogic.GetTargets.c 的 [T2]/[T3] 与 ta10 公共池），本函数不再自带任何筛选、建池、排序或裁剪逻辑。
        /// 入参映射（逐项对旧实现）：ThisCard=null、ActingCard=null（战术正文无载体；旧 Matches 第 6 参 / actingCard 参即 null，不是漏填）、Chosen=chosen、CasterSeat=owner、CriteriaRow=st.Logic.targetCriteria、Role=Buff（v1 不读）、CommitRandom=true（真实结算口径）。
        /// v7 canon 封闭（TryCompileTacticBuffOnlyTimedPlan → AtomTimedBuffOnlyRowTruthWhy / AtomTimedBuffOnlyCriteriaShapeWhy + AtomTimedBuffOnlyCriteriaRestZeroWhy）：两步恒带非 null 的 lg 与 targetCriteria；
        ///   criteria.targetsAffected 与 shape 对绑（ta30↔30 / ta10↔10 / ta90↔90）；conditionsFilter=excludeCondition=0 ⇒ 契约不造 cond（旧 ta90 固定传 null、旧 ta10 合成行条件位恒 0）；maxTargets=targetSelectMethod=0 ⇒ 不进裁剪、0 次 GetRandomInt；selectFromChooseResolution=0、excludeEnchantments 空、friendly/enemy∈{0,1} ⇒ 契约形状闸全过。
        /// ta10 形状（T10-HM / T10-HM-680）：旧走 Wave3 的 ta10 分支 = 按 owner→对方枚举双方棋盘存活单位 + 存活督军（含己方督军，includeHero=1）→ Matches（carrier=null、chosen、cond=null、actingCard=null；traitsFilter 读当前 trait）→ StableSortByPlayOrder；契约 TargetContractsPoolTa10 + Matches + ApplyTrim 同池同序同筛选（存活督军在 Board[WarlordSlot]，OwnerOf 定位到施放方）；canon maxTargets=0 ⇒ 零裁剪零 RNG。编译计划 ta10 步骤恒带 Wave3 只读视图；旧「缺 Wave3 视图」guard 与 gap 文案保留（非 canon 直构 step 才可能触达）。
        /// 返回映射：Ok ⇒ new List&lt;UnitState&gt;(res.Ordered)；Empty ⇒ new List&lt;UnitState&gt;()；ta90 chosen==null 仍提前回空表（旧不映射 criteria、不记 gap）；Indeterminate/gap：ta90 = Matches 的 gap 原文（空则旧兜底「TargetCriteriaEval.Matches 返回 null」），ta10 = 旧固定文案「ta10 波3 目标解算返回 null」并照旧记一次 NoteStructuredDamageHealTargetGap 诊断警告，ta30 = Detail；Unsupported/InvalidRequest/NeedsRandomCommit/NeedsChoice ⇒ null+gap 出声（criteria_row_missing / criteria_map_failed 按旧「criteria 映射为空」），不静默空表、不半执行。执行体的到期/突触守卫、施加原语与计数日志均未改。
        /// 主对话裁定（会话502）：v7 canon 可达域内新旧逐分支等价（无死锚点/裁剪差）；仅编译计划不可产出的退化输入（ta30 且 st.Logic/targetCriteria 为 null：旧回 [chosen]/空表，今契约缺行 ⇒ null+gap）改走出声回退。Editor/B518_AtomV6V7Resolver_Assert.cs 的 WIRE 段以合成 step 直调本函数钉住「已切契约」，其余为真行为回归。
        /// 回滚：把本函数（含本注释）恢复为会话501 收尾的 41 行手写版（eng_v6v7_resolver/v6v7resolver.patch 反向，或 apply_v6v7resolver.py 的 OLD_V7_BLOCK）；无数据/存档/schema/日志格式变更。
        /// </remarks>
        static List<UnitState> AtomTimedBuffOnlyResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            if (st == null) { gap = "step null"; return null; }
            string shape = st.TargetShape;
            bool ta30 = shape == AtomBuffOnlyShapeChosenTa30;
            bool ta10 = shape == AtomTimedBuffOnlyShapeHeroMinionsTa10 || shape == AtomTimedBuffOnlyShapeHeroMinionsTrait680Ta10;
            bool ta90 = shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240Ta90 || shape == AtomTimedBuffOnlyShapeHeroMinionsTrait1240ExcludeTa90 || shape == AtomTimedBuffOnlyShapeInfantryMinionsTa90;
            if (!ta30 && !ta10 && !ta90) { gap = "未知 TargetShape=" + (shape ?? "null"); return null; }
            // 旧 ta90 chosen==null：直接回空表（不映射 criteria、不记 gap）；契约同样回 Empty，提前返回保持旧顺序。
            if (ta90 && chosen == null) return new List<UnitState>();
            // 旧 ta10 缺 Wave3 只读视图 ⇒ null + 专属 gap；编译计划 ta10 步骤恒带视图，保留 guard 仅为非 canon 直构 step 逐字同旧。
            if (ta10 && st.Wave3 == null) { gap = "ta10 缺 Wave3 只读视图"; return null; }

            var req = new UnitTargetRequest
            {
                Ctx = ctx,
                CasterSeat = owner,              // 旧 Matches 第 2 参 owner / Wave3 的 owner
                ThisCard = null,                 // 战术正文无载体：旧 Matches 第 6 参传 null（Wave3 的 carrier 亦为 null）
                ActingCard = null,               // 旧实现从不给 actingCard（v7 形状也不含 ta120/ta80）
                Chosen = chosen,                 // ta30 唯一输入 / ta90 候选兼 targetCard / ta10 仅作 Matches 的 targetCard 透传
                CriteriaRow = st.Logic != null ? st.Logic.targetCriteria : null, // 编译计划两步恒带 lg（canon 已核）；契约按 targetsAffected 分派（6 种 v7 形状）
                Role = TargetPayloadRole.Buff,   // v1 未消费，仅语义标注
                CommitRandom = true,             // 生产结算口径；v7 canon maxTargets=0 ⇒ 契约尾段不裁、零抽取
            };
            UnitTargetResolution res = ResolveUnitTargets(req);
            switch (res.Status)
            {
                case TargetStatus.Ok:
                    return new List<UnitState>(res.Ordered);   // 旧实现每次回新 List
                case TargetStatus.Empty:
                    return new List<UnitState>();
                case TargetStatus.Indeterminate:
                    if (ta10)
                    {
                        // 旧 Wave3 判不了时经 NoteStructuredDamageHealTargetGap 留一行诊断警告（按卡去重，文本=Matches gap 原文）；旧适配再统一回填固定文案。
                        NoteStructuredDamageHealTargetGap(st.Wave3 != null ? st.Wave3.CardId : null, string.IsNullOrEmpty(res.Detail) ? "TargetCriteriaEval.Matches 返回 null" : res.Detail);
                        gap = "ta10 波3 目标解算返回 null";
                        return null;
                    }
                    // ta90：Matches 三值 null 的唯一合法来源；旧码空 gap 兜底固定文案，非空原样透传。ta30 契约不产出 Indeterminate。
                    gap = string.IsNullOrEmpty(res.Detail) ? "TargetCriteriaEval.Matches 返回 null" : res.Detail;
                    return null;
                default:
                    // NeedsRandomCommit / NeedsChoice / Unsupported / InvalidRequest：v7 canon 不产出（非裁剪、直接档/筛选档、criteria 已封闭）；万一出现按旧「判不了 ⇒ null」出声回退整卡。
                    if (ta10)
                    {
                        if (res.Error == "criteria_map_failed") NoteStructuredDamageHealTargetGap(st.Wave3 != null ? st.Wave3.CardId : null, "criteria 映射为空");   // 旧 Wave3 同源（truth criteria 映射失败）
                        gap = "ta10 波3 目标解算返回 null";
                        return null;
                    }
                    if (res.Error == "criteria_row_missing" || res.Error == "criteria_map_failed") gap = "criteria 映射为空";
                    else gap = !string.IsNullOrEmpty(res.Detail) ? res.Detail
                        : !string.IsNullOrEmpty(res.Error) ? res.Error
                        : ("resolver status=" + res.Status);
                    return null;
            }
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
        /// v7 `tactic_body_buffonly_timed` 同样不经本面（旧 B496 notOurs 里的 SAU44 等仍读空快照）；v7 走 StructuredAtomBuffOnlyTimedSnapshotForTest。
        /// v8 `keyword_unit_addtrait` 同样不经本面（旧 B492/B494 的通用认领面仍冻结在 v1–v5）；v8 走 StructuredAtomUnitAddTraitSnapshotForTest。</summary>
        public static AtomEngineSnapshot[] StructuredAtomSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan)) return new AtomEngineSnapshot[0];
            if (plan.Lane == AtomLaneTacticBuffOnly || plan.Lane == AtomLaneTacticBuffOnlyTimed || plan.Lane == AtomLaneKeywordUnitAddTrait || plan.Lane == AtomLaneTacticDamageRows || plan.Lane == AtomLaneTacticPositiveStats || plan.Lane == AtomLaneTacticFixedDamage || plan.Lane == AtomLaneKeywordUnitPositiveStats || plan.Lane == AtomLaneBodySingleAddTrait || plan.Lane == AtomLaneKeywordUnitEcActions || plan.Lane == AtomLaneHealFixed || plan.Lane == AtomLaneEcMultiAbility) return new AtomEngineSnapshot[0];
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

        // ==========================================================================================
        //  会话496 · v8：部队关键词路 lane `keyword_unit_addtrait`（不认卡号；ca40 buffSelf ta20 self 的 AddTrait 组合：永久 / untilEndOfTurn）
        //  认领面（live truth + canon 固定快照 + 逐格 + 运行期投影，任一不符整卡回落旧路）：
        //    · truth 形状一（SOR27 Penitent Engine）：trigger130 Rage/Penitence · abilityContext40 · canon.ability="abilityContext=40;trigger=130"；
        //      logic[0] ca40 buffSelf ta20 self trait460 flank 永久 · logic[1] ca40 buffSelf ta20 self trait350 blast traitValue2 永久。
        //      EN「Penitence: Gain Flank and Blast 2」；触发点 = Hurt→FireTriggerOnBoard(ctx,u,KeywordTable.Penitence)（RuleCore.cs:9289；doubleRage :9330 同一口第二次）。
        //      两条 logic 各自一次 AddTrait（永久 → TbApplyTrait Expiry=TbPerm → ApplyTraitEffect timingBits0，不建 TempBuff）。
        //      同一单位再次受伤（Rage 再触发）或 doubleRage 同拍第二次：按既有 ApplyTraitEffect add 语义叠加（flank 层数+1 / blast +2），不另建存储。
        //    · truth 形状二（GSC69 Jackal Outrider）：trigger670 Ambush · abilityContext0 · canon.ability="trigger=670"；
        //      logic[0..2] 三行 ca40 buffSelf ta20 self，均 buff.untilEndOfTurn=1，trait 460 flank / 350 blast v2 / 930 concussive（纯存在词 traitValue0）。
        //      EN「Ambush: Gain Flank, Blast 2 and Concussive this turn」；触发点 = 卡主自己回合翻开伏击：DeclareAttack 面朝下出手（RuleCore.cs:6497-6520，先翻开 FireTriggerAt(ambush) 再续攻）或自己回合面朝下挨伤害（:9039-9077）。
        //      三行各自一个独立限时步骤：TbApplyTrait Expiry=TbUntilEndOfTurn → timingBits0x01 记录 + AddTempBuff{IsKeyword=true,Owner=TargetOwner=施放者,UntilMyNextTurn=false} → 回合末 EnqueueEndOfTurnEffectRemovals 扫 !UntilMyNextTurn 撤除（与 v7 限时 Trait 同一到期原语，无第二套到期器）。
        //  原版语义（d:/2 反编译实读，详见报告 §原版证据）：
        //    · AbilityLogic__PlayAbility buffSelf 支（可读 IL2CSharp AbilityLogic.cs:649-700）：ca40 新建 CardEffect 副本，targetCard=thisCard、enchantingCard=thisCard、originalIsPlayer=thisCard.isPlayer，
        //      AdjustCardEffect 后 BattleManager.AddEffect(thisCard, …) ⇒ 目标恒为载体自己（不看 chosen / targetCriteria / playersAffected）。
        //      Ghidra AbilityLogic__PlayAbility.c:1310-1395 同一支。
        //    · GSC69 每行 playersAffected=10（PlayersAffected.Self，AbilityLogic.cs:14 字段 doc 标注 "DrawCard, DiscardWholeHand"）；ca40 路径不读它 ⇒ 原版休眠/仅投影镜像。
        //      本 lane 仅容许 truth pa∈{0,10} 且 runtime TriggerAbilityRowsOf(trigger)[i].Pa == truth pa（SOR27 0 / GSC69 10；选 20 Enemy 一律拒）。
        //    · GSC69 abilityContext=0：truth canon 只有 trigger=670（GtCanonAbility 只列非零字段）；上轮 ctx40 早闸不适用于它 ⇒ 本 lane 在旧头闸之前自审（仅自己封闭形状通过后返回 true）。
        //    · CardScript__AddEffect.c:460-697 case3：buffType3 只读 trait(+0x3c)/traitValue(+0x40)/timing 位，同 trait 同刻倒序合并（TraitStackAdd ⇒ 值累加，见既有 ApplyTraitEffect）；不施加任何属性增量。
        //      本 lane 因此只收四项属性增量全 0 的 bt3 行（不收 v6/v7 的休眠增量例外；本批两卡 truth/runtime 皆 0）。
        //  施加原语（复用唯一实现，⛔ 不新造存储/到期器）：
        //    · AddTrait 恒走既有 `TbApplyTrait(ctx, target=carrier, StructuredTraitBuffRow{TraitNumber,TraitValue,Expiry}, owner, source, by)`（StructuredAbility_TraitBuff.cs:560）：
        //      TbTraitKeyOfNumber 既有映射已含 350 blast / 460 flank / 930 concussive（v6 补键）——本批 TraitBuff 零改动、TimedStatBuff 零改动。
        //      Expiry：本 lane 0=TbPerm（永久，无 TempBuff）· 1=TbUntilEndOfTurn（限时关键词 TempBuff，回合末撤）。
        //    · 🔴 既有引擎键别名缺口（会话496续已从消费端收口；本 lane 只写规范键，⛔ 不镜像遗留键）：
        //      TbApplyTrait 对 930 写入 `_keywords["concussive"]` 与 TraitEffects 记录 Trait="concussive"（规范键；B497 断言施加面旧键 concussion 不存在）。
        //      卡面静态 trait 经 CardDef 别名表 :8335 "concussive"→"concussion" 归一、GivePayload.GiveKw 也归一到遗留键 `concussion`；以前攻击侧只读遗留键 ⇒ 运行时只挂规范键对攻击不生效。
        //      现在攻击眩晕的两个消费点 RuleCore.cs:7459（主攻击）/ :17614（反击口）都改走唯一判定口 RuleCore.HasConcussiveTrait(u) = Has("concussion") || Has("concussive")（RuleCore.ConcussiveTrait.cs）⇒ 本 lane 的规范键直接被消费，无需也不得再镜像第二份键/第二条 TempBuff。
        //      预存遗留键 `concussion` 原样保留、不被误摘；重复施放只按 TbApplyTrait 的 add 语义叠规范层。记录账只有 TbApplyTrait 建的那一条规范记录；计数 buffed 只按 TbApplyTrait 成功次数。v1–v7 行为一字不动。
        //  计数（原 _atomKit=B492ATOM，不新增名字）：executions 每卡 1 · steps 每行 1 · buffed 每次 TbApplyTrait 成功 +1（每行每目标；本 lane 每行恒 1 目标载体）·
        //    declined 仅合计 0 次成功 · applied/stunned 恒 0 · drift 仅运行期投影不符。0 RNG。
        //  版本化只读审计：通用 StructuredAtomSnapshotForTest 仍只报 v1–v5（新 lane 返回空）；v6/v7 专属面不看新 lane；新增 StructuredAtomOwnsUnitAddTraitKeywordForTest / StructuredAtomUnitAddTraitSnapshotForTest。
        //  Synapse：同 v1–v5 关键词部队路（及 W2 兵种关键词路）口径 —— ca40 buffSelf 只作用于载体自身、不选他者、不是友方战术复读，不做让路守卫；载体带 Synapse 仍由本 lane 正常施加自身 Trait（断言见 B499 EDGE）。
        // ==========================================================================================

        sealed class AtomUnitAddTraitRowSpec
        {
            public string Shape;
            public int TraitNumber, TraitValue, Expiry, PlayersAffected;
        }

        sealed class AtomUnitAddTraitCanonShape
        {
            public int Trigger, AbilityContext;
            public string AbilityCanon;
            public string[] LogicCanons;
        }

        /// <summary>规则卡（wf_rulecard.py show SOR27/GSC69）机读 canon 原样登记：两条固定整卡 truth 形状快照（⛔ 不写卡号；顺序=shape[0] 永久两条 / shape[1] untilEndOfTurn 三条）。</summary>
        static readonly AtomUnitAddTraitCanonShape[] _atomUnitAddTraitCanonShapes =
        {
            new AtomUnitAddTraitCanonShape
            {
                Trigger = 130, AbilityContext = 40, AbilityCanon = "abilityContext=40;trigger=130",
                LogicCanons = new[]
                {
                    "buff=buffType=3;trait=460;chosenAbility=40;targetCriteria=targetsAffected=20",
                    "buff=buffType=3;trait=350;traitValue=2;chosenAbility=40;targetCriteria=targetsAffected=20",
                },
            },
            new AtomUnitAddTraitCanonShape
            {
                Trigger = 670, AbilityContext = 0, AbilityCanon = "trigger=670",
                LogicCanons = new[]
                {
                    "buff=buffType=3;trait=460;untilEndOfTurn=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
                    "buff=buffType=3;trait=350;traitValue=2;untilEndOfTurn=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
                    "buff=buffType=3;trait=930;untilEndOfTurn=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
                },
            },
        };

        /// <summary>v8 时限白名单（Trait 侧）：五个 until* 全 0 ⇒ 0 永久；仅 untilEndOfTurn==1 ⇒ 1；其余一律拒（本 lane 不收 untilPlayerTurnStart/Enemy/Following/NextAttack）。</summary>
        static string AtomUnitAddTraitExpiryWhy(CardAbilitiesTruth.BuffDto b, out int expiry)
        {
            expiry = AtomTimedExpiryPermanent;
            if (b == null) return "buff 缺席";
            int e = b.untilEndOfTurn, s = b.untilPlayerTurnStart, en = b.untilEnemyTurnStart, f = b.untilFollowingPlayerTurnStart, n = b.untilNextAttack;
            if (e == 0 && s == 0 && en == 0 && f == 0 && n == 0) { expiry = AtomTimedExpiryPermanent; return null; }
            if (e == 1 && s == 0 && en == 0 && f == 0 && n == 0) { expiry = AtomTimedExpiryEndOfTurn; return null; }
            return "until* 不在 v8 部队关键词 AddTrait 白名单（仅全0永久 / 仅untilEndOfTurn=1；实得 end=" + e + " playerStart=" + s + " enemyStart=" + en + " following=" + f + " nextAttack=" + n + "）";
        }

        /// <summary>v8 单行 AddTrait 封闭判定（truth）：buffType3 · trait∈{350 blast,460 flank,930 concussive} · trait350 取1..3 其余纯存在词 traitValue=0 · 时限按 AtomUnitAddTraitExpiryWhy · 四项属性增量全0 · 其余旗标/文本/附魔中性。返回 null=吻合。</summary>
        static string AtomUnitAddTraitBuffWhy(CardAbilitiesTruth.BuffDto b, out int trait, out int traitValue, out int expiry)
        {
            trait = traitValue = expiry = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            if (b.trait != 350 && b.trait != 460 && b.trait != 930) return "trait=" + b.trait + " 不在 v8 封闭集合{350 blast,460 flank,930 concussive}";
            if (b.trait == 350)
            {
                if (b.traitValue != 1 && b.traitValue != 2 && b.traitValue != 3) return "trait350(blast) 的 traitValue=" + b.traitValue + " 不在 1/2/3";
            }
            else if (b.traitValue != 0) return "纯存在词 trait" + b.trait + " 的 traitValue=" + b.traitValue + "≠0";
            int exp; string ewhy = AtomUnitAddTraitExpiryWhy(b, out exp); if (ewhy != null) return ewhy;
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0) return "bt3 行带属性增量（本 lane 要求四项全 0；原版 case3 不施加任何属性增量，也不收休眠残值）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带 valueOptions 动态取值";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "夹带费用/随机增量";
            if (b.newRace != 0 || b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return "夹带 newRace/triggerEnchantAnim/extrinsic 旗标";
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 permanentBuff/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带 enchantment 引用";
            trait = b.trait; traitValue = b.traitValue; expiry = exp;
            return null;
        }

        /// <summary>v8 truth 单行逐格解码：ca40 buffSelf · ta20 self · playersAffected∈{0,10} · 兄弟载荷全中性 · buff 过 AtomUnitAddTraitBuffWhy。返回 null=吻合。</summary>
        static string AtomUnitAddTraitRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomUnitAddTraitRowSpec spec)
        {
            spec = new AtomUnitAddTraitRowSpec();
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 40) return "chosenAbility=" + lg.chosenAbility + "≠40(buffSelf)";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + " 不在 {0缺省,10 Self}（ca40 不读；20 Enemy 不受理）";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性（truth 残值/注入）";
            if (!PilotTruthHealNeutral(lg.heal)) return "heal 非中性";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "targetCriteria：" + cwhy;
            int tr, tv, exp; string bwhy = AtomUnitAddTraitBuffWhy(lg.buff, out tr, out tv, out exp);
            if (bwhy != null) return "AddTrait：" + bwhy;
            spec.Shape = AtomUnitAddTraitShapeSelf; spec.TraitNumber = tr; spec.TraitValue = tv; spec.Expiry = exp; spec.PlayersAffected = lg.playersAffected;
            return null;
        }

        /// <summary>v8 运行期 ta20 self 投影（36 格；普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomUnitAddTraitRuntimeCriteriaSelfOk(CardDef.CountSetSpec s)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == 20 && s.FriendlyUnits == 0 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 0 && s.IncludeRemnants == 0 && s.IncludeSelf == 0
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v8 运行期五个 until* 位逐格等于该行到期编码（仅编码 0 永久 / 1 untilEndOfTurn）。</summary>
        static bool AtomUnitAddTraitRuntimeUntilOk(int end, int start, int enemy, int following, int nextAttack, int expiry)
        {
            if (expiry == AtomTimedExpiryPermanent) return end == 0 && start == 0 && enemy == 0 && following == 0 && nextAttack == 0;
            if (expiry == AtomTimedExpiryEndOfTurn) return end == 1 && start == 0 && enemy == 0 && following == 0 && nextAttack == 0;
            return false;
        }

        /// <summary>v8 运行期 AddTrait 行逐格核对（buffType3 / trait 号 / 原 traitValue / 四增量全0 / 旗标中性 / 五个 until* 与到期编码相等）。</summary>
        static bool AtomRuntimeUnitAddTraitRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, AtomUnitAddTraitRowSpec r)
        {
            if (b == null || r == null) return false;
            if (b.Ab != 0 || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != 3 || b.Trait != r.TraitNumber || b.TraitValue != r.TraitValue || b.NewRace != 0) return false;
            if (b.MeleeAttackChange != 0 || b.RangeAttackChange != 0 || b.ArmourChange != 0 || b.HealthChange != 0) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (!AtomUnitAddTraitRuntimeUntilOk(b.UntilEndOfTurn, b.UntilPlayerTurnStart, b.UntilEnemyTurnStart, b.UntilFollowingPlayerTurnStart, b.UntilNextAttack, r.Expiry)) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>v8 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomUnitKeywordAddTraitRuntimeProjectionWhy(CardDef card, AtomUnitAddTraitCanonShape shape, AtomUnitAddTraitRowSpec[] specs)
        {
            if (shape == null || specs == null || specs.Length == 0 || shape.LogicCanons == null || specs.Length != shape.LogicCanons.Length) return "v8 内部形状表不一致";
            int n = specs.Length;
            if (!card.IsUnit || card.CardType != 0) return "v8 runtime 不是部队 cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != 0) return "v8 runtime Targeted=" + card.Targeted + "≠0";
            var rows = card.TriggerAbilityRowsOf(shape.Trigger);
            if (rows == null || rows.Length != n) return "v8 runtime TriggerAbilityRowsOf(" + shape.Trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠" + n;
            for (int i = 0; i < n; i++)
            {
                var rr = rows[i];
                if (rr == null || rr.Ab != 0 || rr.Lg != i || rr.Trigger != shape.Trigger || rr.TriggerValue != 0 || rr.Ca != 40 || rr.Pa != specs[i].PlayersAffected)
                    return "v8 runtime trigger 行[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger" + shape.Trigger + ",TV0,Ca40,Pa" + specs[i].PlayersAffected + "}";
            }
            if (!card.AbilityTargetCriteriaVersioned) return "v8 runtime abilityTargetCriteria 未知（旧表）";
            for (int i = 0; i < n; i++)
                if (!AtomUnitAddTraitRuntimeCriteriaSelfOk(card.AbilityTargetCriteriaAt(0, i))) return "v8 runtime AbilityTargetCriteriaAt(0," + i + ") 不是 truth ta20 self 投影";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != n) return "v8 runtime abilityBuffs 行数=" + (buffs == null ? "null" : buffs.Count.ToString()) + "≠" + n + "（truth " + n + " 行各一 AddTrait 原子）";
            var seen = new bool[n];
            for (int i = 0; i < buffs.Count; i++)
            {
                var b = buffs[i];
                if (b == null) return "v8 runtime abilityBuffs 有空行";
                int lg = b.Lg;
                if (lg < 0 || lg >= n) return "v8 runtime abilityBuffs 行 lg=" + lg + " 越界";
                if (seen[lg]) return "v8 runtime abilityBuffs 行" + lg + " 重复";
                if (!AtomRuntimeUnitAddTraitRowOk(b, lg, specs[lg])) return "v8 runtime abilityBuffs 行" + lg + " 不匹配 truth AddTrait 原子（trait=" + b.Trait + " tv=" + b.TraitValue + " type=" + b.BuffType + " lg=" + b.Lg + "）";
                seen[lg] = true;
            }
            for (int i = 0; i < n; i++) if (!seen[i]) return "v8 runtime abilityBuffs 缺 truth 行" + i + " AddTrait 原子";
            for (int i = 0; i < n; i++)
            {
                var d = card.AbilityDamageAt(0, i);
                if (d == null || d.Ab != 0 || d.Lg != i || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return "v8 runtime abilityDamage(0," + i + ") 非全零中性占位";
                if (card.AbilityHealAt(0, i) != null) return "v8 runtime abilityHeal(0," + i + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, i) != null) return "v8 runtime abilityMana(0," + i + ") 非空（truth 无能量载荷）";
                if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, i), i)) return "v8 runtime abilitySummon(0," + i + ") 不是全零中性占位";
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v8 runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v8 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v8 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v8 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v8 runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            for (int i = 0; i < n; i++) if (card.TryGetCondition(0, i, "target", out cs)) return "v8 runtime unitConditions 有 (0," + i + ",target) 行";
            return null;
        }

        /// <summary>v8 编译：整卡 canon 固定快照（含 ability canon 与逐行 canon 序列）→ 绑定关键字同触发号 → ability/逐行逐格 → 运行期投影。不认卡号；任一不符 false（仅运行期投影不符记 Drift）。</summary>
        static bool TryCompileUnitKeywordAddTraitPlan(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.AbilityDto ab, string kw, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null || ab == null || kw == null) return false;
            if (tc.cardType != 0 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) return false;
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 2 || lgs.Length > 3) return false;
            // ── ① 整卡 canon 固定快照：ability canon + 每行 canon 逐字相等；不命中 ⇒ 静默 false（非本形状/truth 漂移，零计数零 Drift）──
            string liveAb = GtCanonAbility(ab);
            AtomUnitAddTraitCanonShape shape = null;
            for (int k = 0; k < _atomUnitAddTraitCanonShapes.Length && shape == null; k++)
            {
                var cand = _atomUnitAddTraitCanonShapes[k];
                if (cand.Trigger != ab.trigger || cand.LogicCanons.Length != lgs.Length) continue;
                if (!string.Equals(liveAb ?? "", cand.AbilityCanon ?? "", StringComparison.Ordinal)) continue;
                bool all = true;
                for (int i = 0; i < lgs.Length && all; i++)
                    if (lgs[i] == null || !string.Equals(GtCanonLogic(lgs[i]) ?? "", cand.LogicCanons[i], StringComparison.Ordinal)) all = false;
                if (all) shape = cand;
            }
            if (shape == null) return false;
            // ── ② 绑定关键字同触发号 + ability 头（GSC69 abilityContext=0 由 canon 与本处双层核对；旧 ctx40 早闸在其后才跑）──
            if (ab.trigger != AtomTriggerBoundTo(kw)) return false;
            if (ab.trigger != shape.Trigger || ab.abilityContext != shape.AbilityContext) return false;
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            int n = lgs.Length;
            var specs = new AtomUnitAddTraitRowSpec[n];
            for (int i = 0; i < n; i++)
            {
                var lg = lgs[i];
                if (lg == null) return false;
                AtomUnitAddTraitRowSpec sp;
                if (AtomUnitAddTraitRowTruthWhy(lg, out sp) != null) return false;
                specs[i] = sp;
            }
            // ── ③ 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路（⛔ 不半执行）──
            string rwhy = AtomUnitKeywordAddTraitRuntimeProjectionWhy(card, shape, specs);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            var steps = new List<StructuredAtomStep>(n);
            string atom = null;
            for (int i = 0; i < n; i++)
            {
                var sp = specs[i]; var lg = lgs[i];
                if (TbTraitKeyOfNumber(sp.TraitNumber) == null) return false;
                // StructuredTraitBuffRow.Expiry 直接取 0/1（= TbPerm/TbUntilEndOfTurn）；永久不建 TempBuff，限时由 TbApplyTrait 建既有 TempBuff。
                var tr = new StructuredTraitBuffRow
                {
                    CardId = card.Id, Name = display, Tactic = false, Keyword = kw, TriggerNumber = shape.Trigger, Ca = 40, Pa = sp.PlayersAffected,
                    TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, Expiry = sp.Expiry, Ta = 20,
                };
                steps.Add(new StructuredAtomStep
                {
                    Kind = AtomAddTraitName, LogicIndex = i, Ca = 40, Amount = 0, Logic = lg, Wave3 = null, AddStats = null, TimedStats = null,
                    TargetShape = sp.Shape, Trait = tr, TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, DormantMelee = 0, DormantRange = 0, Expiry = sp.Expiry,
                });
                atom = atom == null ? AtomAddTraitName : atom + "+" + AtomAddTraitName;
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = atom, Keyword = kw, Lane = AtomLaneKeywordUnitAddTrait,
                TriggerNumber = shape.Trigger, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }


        static string AtomUnitAddTraitExpiryLabel(int expiry)
        {
            if (expiry == TbUntilEndOfTurn) return "untilEndOfTurn(本回合结束撤)";
            return "permanent(永久无到期)";
        }

        /// <summary>v8 执行体（关键词路 ca40 buffSelf）：按 truth 行序逐行对载体自己 TbApplyTrait；永久无 TempBuff / untilEndOfTurn 走既有关键词 TempBuff 回合末撤；930 只写规范键 concussive（攻击眩晕消费口 RuleCore.HasConcussiveTrait 同时认 concussive/concussion，⛔ 不镜像遗留键）。0 RNG。</summary>
        static bool TryExecuteStructuredAtomUnitAddTraitKeyword(BattleContext ctx, int owner, UnitState carrier, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null || plan == null || plan.Steps == null || plan.Steps.Count < 2 || plan.Lane != AtomLaneKeywordUnitAddTrait) return false;
            int n = plan.Steps.Count;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.Kind != AtomAddTraitName || st.Trait == null || st.TargetShape != AtomUnitAddTraitShapeSelf) return false;
                if (st.Trait.TraitNumber != st.TraitNumber || st.Trait.TraitValue != st.TraitValue || st.Trait.Expiry != st.Expiry) return false;
                if (st.Expiry != TbPerm && st.Expiry != TbUntilEndOfTurn) return false;
                if (string.IsNullOrEmpty(TbTraitKeyOfNumber(st.Trait.TraitNumber))) return false;
            }
            // ca40 buffSelf：原版目标恒为载体自己（AbilityLogic.cs:649-700 / PlayAbility.c:1310-1395）。chosen/targetCriteria/playersAffected 不参与选取；载体已死/残骸由 TbApplyTrait 原语判。
            _atomKit.Inc("executions");
            int buffHits = 0;
            string source = string.IsNullOrEmpty(carrier.Name) ? plan.CardId : carrier.Name;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                var tr = st.Trait;
                string keyword = TbTraitKeyOfNumber(tr.TraitNumber);
                int writeVal = TbInternalValue(tr.TraitValue);
                int timingBits = TbTimingBits(tr.Expiry);
                bool timed = tr.Expiry != TbPerm;
                string by = "原子引擎[" + AtomAddTraitName + "]·" + plan.CardId + "·" + plan.Keyword + "·step" + i;
                _atomKit.Inc("steps");
                int stepHits = 0;
                var t = carrier;
                int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                int kv0 = t.KwValue(keyword);
                int rec0 = AtomTimedBuffOnlyTraitRecordCount(t, keyword, timingBits);
                bool ok = TbApplyTrait(ctx, t, tr, owner, source, by);
                int kv1 = t.KwValue(keyword);
                int rec1 = AtomTimedBuffOnlyTraitRecordCount(t, keyword, timingBits);
                int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                if (ok) { stepHits = 1; buffHits++; _atomKit.Inc("buffed"); }
                int slot = MobEvent300Rules.SlotOf(ctx, t);
                // before→after：已有⇔KwValue>0；新挂=原先没有该 trait；合并/叠加=原先已有记录（并入既有记录或新挂一条 timing 不同的记录叠在已有层数上）。
                string state = !ok ? "未生效" : (kv0 > 0 ? ("已有→" + (rec1 > rec0 ? "新挂记录叠加" : "并入已有记录合并")) : "新挂");
                string detail = "#0 " + (t.Name ?? "?") + "(slot=" + slot + ",载体自己" + (t.IsRemnant ? ",残骸" : "") + (t.IsAlive ? "" : ",已死") + ") "
                    + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + " 写入层数 " + writeVal + "：KwValue " + kv0 + "→" + kv1 + "，记录 " + rec0 + "→" + rec1 + " · " + state
                    + (timed ? " · 限时TempBuff " + tb0 + "→" + tb1 : " · 永久无TempBuff")
                    + (ok ? " ✓" : " ✗未生效");
                ctx.Log(by + "：组合步骤 " + i + "/" + n + " ca40 buffSelf（" + st.TargetShape + " · " + AtomUnitAddTraitExpiryLabel(tr.Expiry) + " addTrait(3) " + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + "（写入层数 " + writeVal + "））⇒ 生效 " + stepHits + "/1 个目标：" + detail + "；计数[" + _atomKit.CountersText() + "]");
            }
            fired = buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·" + plan.Keyword + "：按 truth logic 行序组合结算完成 " + n + " 步（buffHits=" + buffHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v8 只读自检门：是否命中部队关键词路 AddTrait 组合（独立 lane `keyword_unit_addtrait`；不改旧 v1–v7 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsUnitAddTraitKeywordForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneKeywordUnitAddTrait;
        }

        /// <summary>v8 只读审计快照（仅供断言/诊断）：仅当卡命中 `keyword_unit_addtrait` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v7 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomUnitAddTraitSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneKeywordUnitAddTrait) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        /// <summary>直接调同一执行入口（绕开 FireTriggerAt 泵；仅供断言验三态/计数；⛔ 生产侧别调）。</summary>
        public static bool StructuredAtomTryExecuteKeywordForTest(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            return TryExecuteStructuredAtomKeyword(ctx, carrier, keyword, chosen, out fired);
        }

        // ==========================================================================================
        //  会话496续 · v9：纯固定伤害多行战术正文 lane `tactic_body_damage_rows`（不认卡号；4 卡 8 行）
        //  整卡封闭形状（live truth + canon 机读固定快照 + 逐格 + 运行期投影，任一不符整卡回落旧路）：
        //    · truth：可见战术 cardType=20 · hasActiveAbility/hasAlternativeAbility=0 · targeted 与 canon 对绑定期望一致
        //      （SOR43=1；DA47/TAU55/SW54=0）· 恰 1 条 ability（trigger0 ThisCardPlayed · triggerValue/priority/abilityContext/randomAbilityChoice=0；
        //      actingCardCriteria/targetCriteria/boardCriteria/multiCountCriteria 全缺席；GtCanonAbility=(null)）· 恰 2 条 logic。
        //    · 每行（按 truth 行序）：chosenAbility=10 doDamage · playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay=0 ·
        //      multiplier 缺席 · buff/heal/handBuff/manaBuff/summon 全中性（AtomLogicCoreNeutral 原口径）· damage{min==max>0, damageType=0, valueOptions=0}；
        //      两行可不同目标形状/数值/筛选。canon.logic[0..1] 须逐字等于规则卡机读产出的四对固定快照之一（⛔ 不手改字面量）。
        //  四对 truth 形状（以现场亲核 cards_truth.json + wf_rulecard.py runtime 为准）：
        //    · SOR43 Cleansing Flames（targeted=1）：[ta30 点定 chosen · 固定 3] → [ta110 enemyUnits=1 includeHero+includeMinions+includeRemnants · 固定 3]
        //        点定敌人与其相邻敌人各 3；ta110 不含 chosen 自己 ⇒ 不双打。
        //    · DA47 Blacksword Missiles：两行 ta10 enemyUnits=1 includeHero+includeMinions+includeRemnants traitsFilter=390(flying) ·
        //        row0 excludeTrait 缺省(0)=只取带 flying → 固定 3；row1 excludeTrait=1=只取不带 flying → 固定 1。两行互补互斥：飞行敌人只吃 3、其余敌人只吃 1。
        //    · TAU55 Relentless Fusillade：两行 ta10 enemyUnits=1 includeHero+includeMinions+includeRemnants traitsFilter=1170(markerlight) ·
        //        row0 excludeTrait=1=不带 markerlight → 固定 2；row1 excludeTrait 缺省(0)=带 markerlight → 固定 4。两行互斥：无 markerlight 敌人只吃 2；
        //        带 markerlight 敌人只吃 row1 的 4（= 基础 2 + 额外 2，卡面 EN「2 ... plus 2 additional ... with Markerlight」；⛔ 不是 2+4=6）。
        //    · SW54 Fenrisian Monstrosities：row0 ta10 friendlyUnits=1+enemyUnits=1 includeHero+includeMinions+includeRemnants 无 trait 筛 → 固定 3（双方督军/部队/残骸全体）；
        //        row1 ta10 enemyUnits=1 includeHero+includeMinions（**includeRemnants=0**）traitsFilter=1260(huntMark) 无 excludeTrait → 固定 2。
        //        row0、row1 命中同一目标时按行序累计 3+2=5（带 huntMark 的敌方督军/部队）；残骸不在 row1 池 ⇒ 残骸只吃 row0 的 3。
        //  原版锚点（d:/2 只读；本轮实读核对）：
        //    · AbilityLogic__PlayAbility.c:1461-1508 ca10：GetValueFromCriteria 算一次值（vo0 且 min==max ⇒ 取 min 不掷），建 DamageInfo 后 DealMultiDamage 入队；
        //      固定伤害 0 骰。伤害口复用唯一 `RuleCore.Hurt`（与 RunStructuredDamageHealWave3Row 固定值支同参：actingCard=null、deathType=DeathTypeOfSource(ctx,0)、DamageKind.Spell）。
        //    · AbilityLogic__GetTargets.c:192-203 ta30：只把 targetCard(param_5) 入池（非 null 才入），不筛不裁；null ⇒ 空表。
        //    · AbilityLogic__GetTargets.c:972-989 ta10：按 thisCard.isPlayer 取 friendly/enemy 两侧 GetUnitsInPlayList(includeHero,includeMinions,…,includeRemnants,…)
        //      → 公共 FilterMethods.CheckIfMeetsCriteria（:216-228 friendlyUnits/enemyUnits；:273-278 includeRemnants；:280-293 卡种；:314-317 traitsFilter/excludeTrait）。
        //      excludeTrait 真值（FilterMethods__MeetsTraitCriteria.c 全文）：traitsFilter==0 ⇒ true；excludeTrait!=0 ⇒ 只留**没有**该 trait 的候选；否则只留带该 trait 的。
        //      故 DA47 row1 excludeTrait=1 与 TAU55 row0 excludeTrait=1 都是「排除带该词者」，与各自另一行互斥不叠加。summonRift(730) 门沿用既有 TargetCriteriaEval。
        //    · AbilityLogic__GetTargets.c:1046-1060 ta110：targetsAffected==0x6e(110) 且 targetCard(param_5)!=null ⇒ 候选池 = BattleManager.GetAdjacentUnits(bm,targetCard)；
        //      随后 :1081-1095 同尾段逐候选 FilterMethods.CheckIfMeetsCriteria（enemyUnits=1 / includeHero+includeMinions+includeRemnants ⇒ 敌方督军+部队+残骸）。
        //      BattleManager__GetAdjacentUnits.c:5-22 按 targetCard.isPlayer 取该方 MinionManager；MinionManager__GetAdjacentUnits.c / clean MinionManager.cs:1283-1331：
        //      锚点=督军 ⇒ 先左翼 [0] 后右翼 [0]（各非空才加）；锚点=某翼第 i 个 ⇒ 先外侧 i+1（若有）再内侧（i>0 取 i-1，否则该方督军）；不扫另一翼、不含锚点自己、不滤死活。
        //      引擎等价 = 既有 `MobEvent300Rules.AdjacentUnits(ctx, chosen)`（原序、不含自己、含督军/残骸/已死者）；本 lane 不改共享 Wave3，也不改该原语。
        //  执行（同步逐行、0 RNG、fold=1 每行一次固定值）：
        //    ① 计数/Hurt 之前，按原版「两行先后各自 GetTargets 入队、之后才统一结算」的语义，在**任何伤害之前**按 truth 行序把两行目标表全部解出：
        //       ta30 → [chosen]（null ⇒ 空）；ta10 → 复用 B02 波3 唯一解算器 ResolveStructuredDamageHealWave3Targets（完整 truth criteria → Matches；
        //       Pool=双方棋盘存活单位(PlayOrder 稳定序)+存活督军；maxTargets=0 不裁）；ta110 → 仅当 chosen 非 null 且存活才取 AdjacentUnits(ctx, chosen)，
        //       逐候选 TargetCriteriaEval.Matches(owner, set, cand, cond=null, carrier=null, targetCard=chosen, actingCard:null)；结果 null 或 Matches 返回 null（判不了）
        //       ⇒ 整卡 false、零计数、零状态、零日志，回落旧路（⛔ 不半执行）。空表 = 合法 0 目标。
        //    ② 两表定格后才 Inc(executions)，再按 truth 行序逐行：本行 Inc(steps)；对解出的每个目标，若 null 或 !IsAlive 则跳过（= 原版 _ResolveMultiDamage 的 IsInPlay 跳过；
        //      也是 SW54 row0 同步打死/移走的目标在 row1 不再受伤的口径），否则调唯一 `Hurt` 固定 st.Amount 点；命中数 h += 1；h>0 时 Inc(applied,h)。
        //    ③ 日志：每行 `原子引擎[FixedDamage]·CARD·stepN：组合步骤 N/2 doDamage 固定 X 点（shape；truth 行序 N，先行解齐目标表再按序 Hurt）⇒ 命中 h/N 个目标：…；计数[…]`；
        //       汇总 `原子引擎[FixedDamage+FixedDamage]·CARD·tactic：按 truth logic 行序组合结算完成 2 步（damageHits=…）；计数[…]`。
        //    ④ 计数（沿用 B492ATOM 原 kit，不新增名字）：executions 每卡 1 · steps 每行 1（认领即恒 2）· applied = 实际对存活目标调用 Hurt 的次数累计（按行按目标，每目标每次 1）·
        //       declined 仅当两行命中合计 0 · stunned/buffed 恒 0 · drift 仅运行期投影不符（truth/canon 不符静默 false 不记 Drift）。fired = damageHits。
        //  时序边界（如实声明，⛔ 不宣称逐拍等价）：原版 DealMultiDamage 整表动作入队 + pending damage 后由泵逐目标结算，本 lane 沿用 v1–v8「同步 Hurt 逐目标、同步死亡清理与广播」；
        //    SW54 row0 的伤害/死亡/触发在 row1 落伤害前已同步发生，但 row1 目标表已按原版在伤害前定格（被 row0 打死的带标记敌人留在表里、执行时因 !IsAlive 跳过，与 _ResolveMultiDamage IsInPlay 跳过净结果一致）；
        //    「row0 致死触发/反应改变了幸存者的 huntMark/站位」等中间态与原版入队后才发生的状态变更之间的差异未做 L0a 对拍。SOR43 ta110 在 row0 之前定格 ⇒ 点定目标被 row0 打死仍照打其相邻者。
        //  版本化只读审计：通用 StructuredAtomSnapshotForTest 仍只报 v1–v5（v9 返回空）；v6/v7/v8 专属面不看 v9；新增 StructuredAtomOwnsTacticDamageRowsForTest / StructuredAtomTacticDamageRowsSnapshotForTest。
        // ==========================================================================================

        sealed class AtomTacticDamageRowsRowSpec
        {
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants, TraitsFilter, ExcludeTrait, Amount;
            public string Shape;
        }

        sealed class AtomTacticDamageRowsCanonShape
        {
            public int Targeted;
            public string[] LogicCanons;
        }

        /// <summary>规则卡机读 canon 原样登记：四对固定整卡 truth 快照（⛔ 不写卡号；顺序：DA47／SOR43／SW54／TAU55）。</summary>
        static readonly AtomTacticDamageRowsCanonShape[] _atomTacticDamageRowsCanonShapes =
        {
            new AtomTacticDamageRowsCanonShape
            {   // 形状 A（DA47）：[飞行敌人 3] → [其余敌人 1]（excludeTrait=1 排除带 flying 者）
                Targeted = 0,
                LogicCanons = new[]
                {
                    "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=390",
                    "chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=390",
                },
            },
            new AtomTacticDamageRowsCanonShape
            {   // 形状 B（SOR43）：[点定敌人 3] → [其相邻敌人 3]
                Targeted = 1,
                LogicCanons = new[]
                {
                    "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=targetsAffected=30",
                    "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
                },
            },
            new AtomTacticDamageRowsCanonShape
            {   // 形状 C（SW54）：[双方督军+部队+残骸 3] → [敌方带 huntMark 的督军+部队 额外 2]
                Targeted = 0,
                LogicCanons = new[]
                {
                    "chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10",
                    "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10;traitsFilter=1260",
                },
            },
            new AtomTacticDamageRowsCanonShape
            {   // 形状 D（TAU55）：[无 markerlight 敌人 2（排除行在前）] → [带 markerlight 敌人 4]
                Targeted = 0,
                LogicCanons = new[]
                {
                    "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;excludeTrait=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=1170",
                    "chosenAbility=10;damage=maxDamage=4;minDamage=4;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=1170",
                },
            },
        };

        /// <summary>v9 行形状审计标签（只读快照/日志用；执行按真值字段，不认标签）。</summary>
        static string AtomTacticDamageRowsShapeLabel(AtomTacticDamageRowsRowSpec sp)
        {
            if (sp == null) return null;
            if (sp.Ta == 30) return AtomTacticDamageRowsShapeChosenTa30;
            if (sp.Ta == 110) return AtomTacticDamageRowsShapeAdjacentEnemyHmrTa110;
            string side = sp.FriendlyUnits != 0 && sp.EnemyUnits != 0 ? "all_units" : sp.EnemyUnits != 0 ? "enemy" : "friendly";
            string types = (sp.IncludeHero != 0 ? "h" : "") + (sp.IncludeMinions != 0 ? "m" : "") + (sp.IncludeRemnants != 0 ? "r" : "");
            string s = "ta10_" + side + "_" + types;
            if (sp.TraitsFilter > 0) s += "_trait" + sp.TraitsFilter + (sp.ExcludeTrait != 0 ? "_exclude" : "_include");
            return s;
        }

        /// <summary>v9 truth 单行逐格：ca10 doDamage 固定正整数 Normal/vo0 · 兄弟载荷全中性 · criteria 逐格封闭（ta30 / ta110 敌方H+M+R / ta10 任意 friendly/enemy/include/traits/excludeTrait 组合）。返回 null=吻合。</summary>
        static string AtomTacticDamageRowsRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomTacticDamageRowsRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 10) return "chosenAbility=" + lg.chosenAbility + "≠10(doDamage)";
            if (!AtomLogicCoreNeutral(lg)) return "playersAffected/furtherMultiplier/chance/checkIfCasterInPlay/multiplier/buff/heal/handBuff/manaBuff/summon 非中性";
            var d = lg.damage;
            if (d == null || d.minDamage <= 0 || d.minDamage != d.maxDamage || d.damageType != 0 || d.valueOptions != 0) return "damage 不是固定正整数 Normal/vo0";
            var c = lg.targetCriteria;
            if (c == null) return "targetCriteria 缺席";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0
                || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0)
                return "夹带其它 include/exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0) return "夹带 army/keyword/excludeRace 筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0 || c.maxTargets != 0 || c.targetSelectMethod != 0) return "夹带 conditions/maxTargets/selectMethod";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            var sp = new AtomTacticDamageRowsRowSpec { Amount = d.minDamage };
            if (c.targetsAffected == 30)
            {
                if (c.friendlyUnits != 0 || c.enemyUnits != 0 || c.includeHero != 0 || c.includeMinions != 0 || c.includeRemnants != 0 || c.traitsFilter != 0 || c.excludeTrait != 0)
                    return "ta30 之外夹带其它 criteria 维度";
                sp.Ta = 30; sp.Shape = AtomTacticDamageRowsShapeLabel(sp);
                spec = sp; return null;
            }
            if (c.targetsAffected == 110)
            {
                if (c.friendlyUnits != 0 || c.enemyUnits != 1 || c.includeHero != 1 || c.includeMinions != 1 || c.includeRemnants != 1 || c.traitsFilter != 0 || c.excludeTrait != 0)
                    return "ta110 不是仅敌方 hero+minions+remnants 全含 enemy=" + c.enemyUnits + " h/m/r=" + c.includeHero + "/" + c.includeMinions + "/" + c.includeRemnants;
                sp.Ta = 110; sp.EnemyUnits = 1; sp.IncludeHero = 1; sp.IncludeMinions = 1; sp.IncludeRemnants = 1; sp.Shape = AtomTacticDamageRowsShapeLabel(sp);
                spec = sp; return null;
            }
            if (c.targetsAffected == 10)
            {
                if ((c.friendlyUnits != 0 && c.friendlyUnits != 1) || (c.enemyUnits != 0 && c.enemyUnits != 1) || (c.friendlyUnits | c.enemyUnits) == 0)
                    return "ta10 friendlyUnits/enemyUnits=" + c.friendlyUnits + "/" + c.enemyUnits + " 不在 {0,1} 且至少一侧";
                if ((c.includeHero != 0 && c.includeHero != 1) || (c.includeMinions != 0 && c.includeMinions != 1) || (c.includeRemnants != 0 && c.includeRemnants != 1))
                    return "ta10 include 旗标越界 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants;
                if ((c.includeHero | c.includeMinions | c.includeRemnants) == 0) return "ta10 三种候选都不含";
                if (c.traitsFilter < 0) return "traitsFilter 为负";
                if (c.excludeTrait != 0 && c.excludeTrait != 1) return "excludeTrait=" + c.excludeTrait + " 不在 {0,1}";
                if (c.excludeTrait != 0 && c.traitsFilter == 0) return "excludeTrait=1 但 traitsFilter=0";
                sp.Ta = 10; sp.FriendlyUnits = c.friendlyUnits; sp.EnemyUnits = c.enemyUnits; sp.IncludeHero = c.includeHero; sp.IncludeMinions = c.includeMinions; sp.IncludeRemnants = c.includeRemnants;
                sp.TraitsFilter = c.traitsFilter; sp.ExcludeTrait = c.excludeTrait; sp.Shape = AtomTacticDamageRowsShapeLabel(sp);
                spec = sp; return null;
            }
            return "targetsAffected=" + c.targetsAffected + " 不在 v9 封闭形状{10,30,110}";
        }

        /// <summary>v9 运行期 36 格投影：逐格等于该行 truth 解码值（普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomTacticDamageRowsRuntimeCriteriaOk(CardDef.CountSetSpec s, AtomTacticDamageRowsRowSpec r)
        {
            if (s == null || r == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == r.Ta && s.FriendlyUnits == r.FriendlyUnits && s.EnemyUnits == r.EnemyUnits && s.IncludeHero == r.IncludeHero && s.IncludeMinions == r.IncludeMinions && s.IncludeRemnants == r.IncludeRemnants
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == r.TraitsFilter && s.ExcludeTrait == r.ExcludeTrait
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v9 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomTacticDamageRowsRuntimeProjectionWhy(CardDef card, AtomTacticDamageRowsCanonShape shape, AtomTacticDamageRowsRowSpec[] specs)
        {
            if (shape == null || specs == null || specs.Length != 2 || shape.LogicCanons == null || shape.LogicCanons.Length != 2) return "v9 内部形状表不一致";
            if (card.IsUnit || card.CardType != 20) return "v9 runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != shape.Targeted) return "v9 runtime Targeted=" + card.Targeted + "≠" + shape.Targeted;
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != 2) return "v9 runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠2";
            for (int i = 0; i < 2; i++)
            {
                var rr = rows[i];
                if (rr == null || rr.Ab != 0 || rr.Lg != i || rr.Trigger != 0 || rr.TriggerValue != 0 || rr.Ca != 10 || rr.Pa != 0)
                    return "v9 runtime trigger 行[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger0,TV0,Ca10,Pa0}";
            }
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读；ta 以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned) return "v9 runtime abilityTargetCriteria 未知（旧表）";
            for (int i = 0; i < 2; i++)
                if (!AtomTacticDamageRowsRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, i), specs[i]))
                    return "v9 runtime AbilityTargetCriteriaAt(0," + i + ") 与 truth 行" + i + " 形状不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 0) return "v9 runtime abilityBuffs 行数=" + (buffs == null ? "null（未知）" : buffs.Count.ToString()) + "≠0（truth 无 buff 载荷）";
            for (int i = 0; i < 2; i++)
            {
                var rd = card.AbilityDamageAt(0, i);
                if (rd == null || rd.Ab != 0 || rd.Lg != i || rd.Min != specs[i].Amount || rd.Max != specs[i].Amount || rd.Type != 0 || rd.ValueOptions != 0)
                    return "v9 runtime abilityDamage(0," + i + ") 与 truth 行" + i + " 固定 " + specs[i].Amount + " 点不一致";
                if (card.AbilityHealAt(0, i) != null) return "v9 runtime abilityHeal(0," + i + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, i) != null) return "v9 runtime abilityMana(0," + i + ") 非空（truth 无能量载荷）";
                if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, i), i)) return "v9 runtime abilitySummon(0," + i + ") 不是全零中性占位";
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v9 runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v9 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v9 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v9 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v9 runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            if (card.TryGetCondition(0, 0, "target", out cs) || card.TryGetCondition(0, 1, "target", out cs)) return "v9 runtime unitConditions 有 (0,lg,target) 行";
            return null;
        }

        /// <summary>v9 编译：整卡 canon 固定快照（ability 须为 null + 两行 canon 逐字相等）→ 头/逐行逐格 → 运行期投影。不认卡号；任一不符 false（仅运行期投影不符记 Drift）。</summary>
        static bool TryCompileTacticDamageRowsPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            if (tc.cardType != 20 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null) return false;
            var ab = abils[0];
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 2 || lgs[0] == null || lgs[1] == null) return false;
            // ── ① 整卡 canon 固定快照：ability canon 必须为 (null)，两行 logic canon 逐字相等；不命中 ⇒ 静默 false（非本形状/truth 漂移，零计数零 Drift）──
            string liveAb = GtCanonAbility(ab);
            if (!string.IsNullOrEmpty(liveAb)) return false;
            string live0 = GtCanonLogic(lgs[0]) ?? "";
            string live1 = GtCanonLogic(lgs[1]) ?? "";
            AtomTacticDamageRowsCanonShape shape = null;
            for (int k = 0; k < _atomTacticDamageRowsCanonShapes.Length && shape == null; k++)
            {
                var cand = _atomTacticDamageRowsCanonShapes[k];
                if (cand.LogicCanons == null || cand.LogicCanons.Length != 2) continue;
                if (string.Equals(live0, cand.LogicCanons[0], StringComparison.Ordinal) && string.Equals(live1, cand.LogicCanons[1], StringComparison.Ordinal)) shape = cand;
            }
            if (shape == null) return false;
            // ── ② truth 整卡/ability 头/逐行逐格（canon 已锁死，仍显式复核语义）──
            if (tc.targeted != shape.Targeted) return false;
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria)
                || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var specs = new AtomTacticDamageRowsRowSpec[2];
            for (int i = 0; i < 2; i++)
            {
                AtomTacticDamageRowsRowSpec sp;
                if (AtomTacticDamageRowsRowTruthWhy(lgs[i], out sp) != null || sp == null) return false;
                specs[i] = sp;
            }
            // ── ③ 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路（⛔ 不半执行）──
            string rwhy = AtomTacticDamageRowsRuntimeProjectionWhy(card, shape, specs);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            var steps = new List<StructuredAtomStep>(2);
            for (int i = 0; i < 2; i++)
            {
                var sp = specs[i]; var lg = lgs[i];
                var row = new StructuredDamageHealWave3Row
                {
                    CardId = card.Id, TriggerNumber = 0, Keyword = null, Ca = 10, Ta = sp.Ta,
                    Amount = sp.Amount, MaxAmount = sp.Amount, DamageType = 0, ValueOptions = 0,
                    FriendlyUnits = sp.FriendlyUnits, EnemyUnits = sp.EnemyUnits,
                    IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeRemnants = sp.IncludeRemnants,
                    ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                    KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = sp.TraitsFilter, ExcludeTrait = sp.ExcludeTrait,
                };
                var w3 = new StructuredDamageHealWave3Plan
                {
                    Row = row, CardId = card.Id, TriggerNumber = 0, Ca = 10, Ta = sp.Ta, Keyword = null, TacticLane = true, Logic = lg,
                };
                steps.Add(new StructuredAtomStep { Kind = AtomFixedDamageName, LogicIndex = i, Ca = 10, Amount = sp.Amount, Logic = lg, Wave3 = w3, TargetShape = sp.Shape });
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = AtomFixedDamageName + "+" + AtomFixedDamageName, Keyword = null, Lane = AtomLaneTacticDamageRows,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = specs[0].Amount, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v9 ta110 目标解算：GetAdjacentUnits(bm, chosen) 原序（MobEvent300Rules.AdjacentUnits）逐候选 TargetCriteriaEval.Matches；null=判不了；已死/空锚点 ⇒ 空表。</summary>
        static List<UnitState> AtomTacticDamageRowsResolveAdjacent(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            var res = new List<UnitState>(2);
            if (chosen == null || !chosen.IsAlive) return res;      // GetTargets.c ta110 仅 targetCard!=null 才取相邻；直调入口对已死锚点不取相邻（自然 PlayCard 不可选已死目标）
            var tc = st != null && st.Logic != null ? st.Logic.targetCriteria : null;
            var set = EnvActingCriteriaFromTruth(tc);
            if (set == null) { gap = "criteria 映射为空"; return null; }
            var raw = MobEvent300Rules.AdjacentUnits(ctx, chosen);
            for (int i = 0; i < raw.Count; i++)
            {
                var cand = raw[i];
                if (cand == null || res.Contains(cand)) continue;
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, cand, null, null, chosen, out g, actingCard: null);
                if (ok == null) { gap = string.IsNullOrEmpty(g) ? "TargetCriteriaEval.Matches 返回 null" : g; return null; }
                if (ok.Value) res.Add(cand);
            }
            return res;
        }

        /// <summary>v9 执行体：按 truth 行序先在原盘面解齐两行目标表（判不了 ⇒ 计数前 false 整卡回落），再逐行对每个存活目标走唯一 Hurt；0 RNG。</summary>
        static bool TryExecuteStructuredAtomTacticDamageRows(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Steps == null || plan.Steps.Count != 2 || plan.Lane != AtomLaneTacticDamageRows) return false;
            int n = plan.Steps.Count;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.Kind != AtomFixedDamageName || st.Ca != 10 || st.LogicIndex != i || st.Amount <= 0 || st.Logic == null || st.Wave3 == null || string.IsNullOrEmpty(st.TargetShape)) return false;
            }
            // ① 计数/Hurt 之前：按原版「两行先后各自 GetTargets 入队、之后才统一结算」的语义，在任何伤害之前按 truth 行序把两行目标表全部解出。
            //    ta30 点定 chosen（RunStructuredDamageHealWave3Targets ta30 支）/ ta10 复用波3唯一解算器 / ta110 本 lane 自解相邻敌方表。
            //    任一行判不了（null）⇒ 整卡不认领、零计数、零状态改动、零原子日志，回落旧路（⛔ 不半执行）。
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                string gap = null;
                List<UnitState> list;
                if (st.TargetShape == AtomTacticDamageRowsShapeAdjacentEnemyHmrTa110)
                    list = AtomTacticDamageRowsResolveAdjacent(ctx, owner, chosen, st, out gap);
                else
                {
                    list = ResolveStructuredDamageHealWave3Targets(ctx, owner, null, chosen, st.Wave3);
                    if (list == null) gap = "波3 唯一解算器返回 null（ca10/ta=" + st.Wave3.Ta + "）";
                }
                if (list == null)
                {
                    ctx.Log("原子引擎[" + AtomFixedDamageName + "]·" + plan.CardId + "·step" + i + "：固定伤害行目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            // ② 两表定格后才计数，并按 truth 行序逐行落伤害：每目标唯一 Hurt（与 RunStructuredDamageHealWave3Row 固定值支同参；actingCard=null、deathType=DeathTypeOfSource(ctx,0)、DamageKind.Spell）。
            _atomKit.Inc("executions");
            int damageHits = 0;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                var targets = resolved[i];
                _atomKit.Inc("steps");
                string byD = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i;
                int stepHits = 0;
                string detail = "";
                for (int j = 0; j < targets.Count; j++)
                {
                    var t = targets[j];
                    if (t == null) continue;
                    if (!t.IsAlive)
                    {
                        if (detail.Length > 0) detail += "；";
                        detail += "#" + j + " " + (t.Name ?? "?") + " 已死/已离场略过";
                        continue;
                    }
                    int hp0 = t.Health, slot = MobEvent300Rules.SlotOf(ctx, t);
                    bool wasRemnant = t.IsRemnant;
                    Hurt(ctx, t, st.Amount, byD + "·伤害", actingCard: null, deathType: DeathTypeOfSource(ctx, 0), kind: DamageKind.Spell);
                    stepHits++;
                    if (detail.Length > 0) detail += "；";
                    detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (wasRemnant ? ",残骸" : "") + ") HP " + hp0 + "→" + t.Health + (t.IsAlive ? "" : " ☠");
                }
                damageHits += stepHits;
                if (stepHits > 0) _atomKit.Inc("applied", stepHits);
                ctx.Log(byD + "：组合步骤 " + i + "/" + n + " doDamage 固定 " + st.Amount + " 点（" + st.TargetShape + "；truth 行序 " + i + "，先行解齐目标表再按序 Hurt）⇒ 命中 " + stepHits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
            }
            fired = damageHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 " + n + " 步（damageHits=" + damageHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v9 只读自检门：是否命中纯固定伤害多行战术正文（独立 lane `tactic_body_damage_rows`；不改旧 v1–v8 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsTacticDamageRowsForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticDamageRows;
        }

        /// <summary>v9 只读审计快照（仅供断言/诊断）：仅当卡命中 `tactic_body_damage_rows` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v8 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomTacticDamageRowsSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneTacticDamageRows) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        // ==========================================================================================
        //  会话497 · v10：L2 能力族参数化首个试点 lane `tactic_body_positive_stats`
        //  普通打出的正向属性增益战术：ca30 buffOthers · buffType1 addStats · 只加 melee/range/health/armour 正值
        //  （任意非空组合；永久 或 已审限时 untilEndOfTurn / untilPlayerTurnStart）。不认卡号做执行；canon 只是每卡真值事实表。
        //  ⛔ 独立 lane：v1–v9 的编译分支/谓词/执行体/日志/计数/快照面逐字不动；新 lane 仅在通用 StructuredAtomSnapshotForTest 的排除名单里出现。
        //
        //  认领面（任一不符 ⇒ 整卡不落到本 lane；运行期投影不符才记 _atomKit.Drift + 整卡回落旧路，⛔ 不半执行）：
        //    · truth：cardType=20 战术 · hasActiveAbility/hasAlternativeAbility=0 · 恰 1 条 ability · ability.trigger=0（ThisCardPlayed）·
        //      triggerValue/priority/randomAbilityChoice=0 · abilityContext ∈ {0, 50}（50 仅见于隐藏 Combat Elixir 战术；见下原版证据）·
        //      acting/target/board/multiCount criteria 全缺席 · logic 行数 1..4。
        //    · 每行：chosenAbility=30 · multiplier 缺席 · furtherMultiplier ∈ {0,1}（恒等；无 dynamic 倍率）· playersAffected ∈ {0,10}（ca30 不读的休眠残键）·
        //      chanceOfHappening/checkIfCasterInPlay=0 · heal/handBuff/manaBuff 中性（truth 缺席；运行期 heal/mana 必须 null）·
        //      buff 恰为 AtomTimedAddStatsWhy 封闭形状：buffType=1、四增量全 ≥0 且至少一项 >0、四个 *ValueOptions=0、cost/random/trait/newRace=0、
        //      extrinsic/extrinsicVariable/triggerEnchantAnim=0、permanentBuff/doNotStack/markOfChaos/daemonHost/mutation=0、effectName/effectText 空、无附魔引用；
        //      时限只允许 永久（五个 until* 全 0）/ 仅 untilEndOfTurn=1 / 仅 untilPlayerTurnStart=1（expiry 0/1/2）。
        //      ⛔ 负增量、全 0、动态 VO、AddTrait、附魔、doNotStack、extrinsic、enemy/following/nextAttack 时限一律拒。
        //    · 非读载荷（damage/summon 等）按 ops K04 白名单 + 原版实读：ca30 只消费 logic.buff + possibleTargets + 通用倍率；
        //      本 lane **不施放** damage/summon，只把它们的 truth 投影当作休眠残键入闸（canon 锁真值；运行期投影须与 truth 逐格相等）——
        //      因此「truth 有 damage/summon 残键」不阻止认领，残键的漂移仍会令 canon/投影整卡回落。
        //    · 目标形状（truth targetCriteria 逐格白名单；其余维度全 0/空）：
        //        ta30：点定 chosen（AbilityLogic__GetTargets.c:192-207 只把 targetCard 入池即返回；friendlyUnits/includeMinions/keywordFilter/maxTargets 对 ta30 不参与筛/裁）。
        //              允许 friendlyUnits=includeMinions=0，或同为 1 且可带 keywordFilter≥0 / maxTargets∈{0,1}（休眠镜像；均入闸与投影，⛔ 不筛不掷）。
        //        ta10：仅己方（friendlyUnits=1、enemyUnits=0）· includeHero/includeMinions ∈{0,1} 至少一个 · includeRemnants=0 · keywordFilter≥0 ·
        //              maxTargets=0（不裁不掷）；复用波3 唯一解算器 ResolveStructuredDamageHealWave3Targets（池序 PlayOrder；死活/残骸/阵营由原语判）。
        //    · canon：`_atomPosStatsCanons` = 规则卡 wf_rulecard.py show 机读 canon.ability[0] / canon.logic[i] 原样登记（11 卡 14 行），
        //      GtCanonAbility/GtCanonLogic 须逐字相等；另登记 runtime unitConditions 签名（见 AtomPosStatsConditionsSig）。
        //    · 运行期投影（只读 CardDef/CardDatabase）：非部队且 CardType=20 · Targeted 与事实表一致 · TriggerAbilityIndices 与 TriggerAbilityRowsOf(0)
        //      都恰 n 行且逐行 {Ab0,Lg=i,Trigger0,TriggerValue0,Ca30,Pa=truth.playersAffected}（Ta/Fm/Mult 运行期恒 -1 哨兵不读）·
        //      AbilityTargetCriteriaVersioned 且 AbilityTargetCriteriaAt(0,i) 36 格等于 truth 行 i 形状（playerTurn -1/0 哨兵容许）·
        //      AbilityBuffsOf 恰 n 行、按 Lg 一一对应且每格满足 AtomRuntimeTimedAddStatsRowOk（buffType/四增量/时限位/全部旗标）·
        //      每行 AbilityDamageAt 等于 truth.damage 投影（缺省=全零占位）、AbilityHealAt/AbilityManaBuffAt 为 null 且无 sole ·
        //      AbilitySummonAt 的 unitsToSummon 与各旗标等于 truth.summon 投影（缺省=全零占位）· acting/level criteria 列已知且为空 ·
        //      ConditionsVersioned 且 card.Conditions 的规范签名等于事实表登记值（空 / cardtarget276 / avail kw10 / cardtarget277）。
        //  原版证据（本轮亲读 d:/2/tools/decomp_full + d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp）：
        //    · AbilityLogic__PlayAbility.c:126-237：chance 仅 0<chance<100 掷骰（本 lane 恒 0）；local_178 = multiplier 目标数（缺席 ⇒ 1），:236 仅 fm>0 才乘 ⇒ fm=0/1 均 fold=1。
        //      :1179-1224：ca30/31 支只取 logic.buffEffect(+0x50) 克隆 → AdjustCardEffect(logic,&eff,target,fold,bm,0) → 写归属字段 → BattleManager.AddEffect；
        //      不引用 logic.damage/summon/heal/handBuff/manaBuff/playersAffected；目标表 = 第二回 GetTargets(logic.targetCriteria)。
        //    · AbilityLogic__AdjustCardEffect.c:17-59：buffType ∈{1,3,90,2,10,70,85,95} 时对四属性/费用调用 NewBuffStat(vo,change,target,fold,…)；本 lane VO 全 0、fold=1 ⇒ 原值。
        //    · CardScript__AddEffect.c:331-457 / CardScript__RemoveEffect.c:43-47,147-186：buffType1 入 activeEffects、同刻同源合并、到期摘除——由既有唯一原语承载（见下）。
        //    · CardAbility.cs:CanTriggerAbility：trigger=ThisCardPlayed(0) 支只查 acting/target/board criteria，**不调 IsRightContext** ⇒ abilityContext=50 不阻挡普通打出触发；
        //      AbilityContext.cs: InPlayOrCementery=50；SpellType.cs: CombatElixir=260；全库字符串检索 CombatElixir 仅 CardPlayedCount.cs（任务计数），无出牌合法性限制；
        //      spellType 的特殊规则分支只针对 Trap/SecretOrder/DefensiveCard/Secret/Sabotage/SpoilOfWar/Mutation 等，不含 260。
        //    · AbilityLogic__GetTargets.c:192-207 ta30 只把 targetCard 加入并返回（不筛 keywordFilter/maxTargets，不掷骰）；:972-1100 ta10 本方池 → FilterMethods.CheckIfMeetsCriteria。
        //    · CardDef.cs:2254-2278 role=avail = targetsAvailableCounter，原版只服务 UI；cardtarget 276/277 由既有 ConditionEval.cs:429-441 判定（上游选靶，不属本 lane 正文执行）。
        //  落状态（全部复用既有唯一原语；⛔ 不新造存储/到期器/第二套统计/RNG；0 摇）：
        //    · 永久 AddStats：ScbApplyAddStats(ctx,t,row,fold:1,by)（StructuredAbility_StatCostBuff.cs:372）——一条 truth 行的多属性增量由该原语一次施加。
        //    · 限时 AddStats：TsbApplyAddStats(ctx,t,StructuredTimedStatBuffRow,owner,castToken,by)（StructuredAbility_TimedStatBuff.cs:375）——
        //      每次施放一个来源令牌 `atomv10:CARD#seq`（同 v7 口径，仅 armour 同源合并标签用）；EOT → 既有回合末 TempBuff 清理；PTS → 施放者下回合开始清理。
        //    · 多行（Grisly Feast 4 行）：按 truth 行序逐行独立步骤；行 0/1 PTS 近战、行 2/3 永久生命，互不合并；同一次施放共享 castToken。
        //  计数（沿用 B492ATOM 原 kit，不新增名字）：executions 每卡 1 · steps 每行 1 · buffed 每行每目标成功调用一次原语 +1（一行多增量仍只 +1；与 v4/v6/v7 同口径）·
        //    declined 仅整卡合计 0 次成功 · applied/stunned 恒 0 · drift 仅运行期投影不符（truth/canon 不符静默 false 不算 drift）。fired = buffHits。0 RNG。
        //  Synapse 守卫：同 v6/v7 —— 先按行序解齐全部目标表，chosen 或任一已解目标带 KeywordTable.Synapse ⇒ 让回旧复读路（不计数、不改状态、不施加；仅留一行说明日志）。
        //  版本化只读审计：通用 StructuredAtomSnapshotForTest 对新 lane 返回空；v6/v7/v8/v9 专属面不看新 lane；新增 StructuredAtomOwnsPositiveStatsTacticForTest / StructuredAtomPositiveStatsSnapshotForTest。
        // ==========================================================================================


        /// <summary>v10 单行规格（只读；执行按真值字段）。Buff 复用 v7 规格承载 Kind/四增量/Expiry；其余为目标形状逐格真值。</summary>
        sealed class AtomPosStatsRowSpec
        {
            public AtomBuffOnlyRowSpec Buff = new AtomBuffOnlyRowSpec();
            public string Shape;
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants, IncludeSelf, KeywordFilter, ExcludeRace, TraitsFilter, ExcludeTrait, MaxTargets, TargetSelectMethod;
        }

        /// <summary>v10 每卡真值事实表一行（wf_rulecard 机读 canon + runtime unitConditions 签名 + truth targeted）。</summary>
        sealed class AtomPosStatsCanonEntry
        {
            public string CardId, Name, AbilityCanon, ConditionsSig;
            public int Targeted;
            public string[] LogicCanons;
        }

        /// <summary>v10 每次限时施放的来源身份序号（仅作 TsbApplyAddStats 的 Src 标签；不参与规则计数/RNG）。</summary>
        static int _atomPositiveStatSourceSeq;

        /// <summary>v10 固定事实表（规则卡 wf_rulecard.py show 机读 canon 原样登记；⛔ 不写执行分支，执行体对 11 卡同一套）。</summary>
        static readonly AtomPosStatsCanonEntry[] _atomPosStatsCanons =
        {
            new AtomPosStatsCanonEntry
            {   // Skorflense · 隐藏 Combat Elixir（ctx50）· ta30 +2 远程 永久
                CardId = "4eec3b13d157dae48b14ed412169e692", Name = "Skorflense", Targeted = 1, AbilityCanon = "abilityContext=50",
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=buffType=1;rangeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Deploy Anchors · 隐藏 · ta30 +5 远程 永久（runtime cardtarget cond276 isBattlesuitOrVehicle：上游选靶闸）
                CardId = "507f79fa60945d04e93fe806aca912b7", Name = "Deploy Anchors", Targeted = 1, AbilityCanon = null,
                ConditionsSig = "{-3|-1|cardtarget|276|isBattlesuitOrVehicle|0|-1|-1|-1|null|null|null|null|null}",
                LogicCanons = new[]
                {
                    "buff=buffType=1;rangeAttackChange=5;chosenAbility=30;targetCriteria=targetsAffected=30",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Follower of Gork · 隐藏 · ta30（休眠 friendly/minions 镜像）+2 近战 +2 生命 永久（休眠 damage 1-2/type5/vo8 不施放）
                CardId = "6ba4b132d24528844a86304f8ce67833", Name = "Follower of Gork", Targeted = 1, AbilityCanon = null,
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=buffType=1;healthChange=2;meleeAttackChange=2;chosenAbility=30;damage=damageType=5;maxDamage=2;minDamage=1;valueOptions=8;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=30",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Paragon of Ultramar · 隐藏 · ta10 己方部队 +1 近战 +1 远程 untilEndOfTurn（休眠 damage 1-3/type5/vo90、playersAffected=10 不施放/不读）
                CardId = "7693f2b21b2f85644b739da990bc2216", Name = "Paragon of Ultramar", Targeted = 0, AbilityCanon = null,
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=buffType=1;meleeAttackChange=1;rangeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;playersAffected=10;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=10",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Shivversplint · 隐藏 Combat Elixir（ctx50）· ta30 +1 护甲 永久
                CardId = "9215799995ff7a941b14737e27021032", Name = "Shivversplint", Targeted = 1, AbilityCanon = "abilityContext=50",
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=armourChange=1;buffType=1;chosenAbility=30;targetCriteria=targetsAffected=30",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Ramshackle · 隐藏 · ta30（休眠 friendly/minions/kw10/max1 镜像；GetTargets ta30 不筛不裁）+4 生命 永久（休眠 damage 3-5/type5/vo8）；runtime avail kw10 仅 UI
                CardId = "98d3c65702746b04baf7f5ead1a9e507", Name = "Ramshackle", Targeted = 1, AbilityCanon = null,
                ConditionsSig = "{-3|-1|avail|0|null|0|-1|-1|-1|null|null|null|-1,10,0,0,10,0,0,0,0,0,0,0,0,0,0,0,0,1,0,0,1,0,0,0,0,0,0,0,0,0,0,0,0,0,0|||null}",
                LogicCanons = new[]
                {
                    "buff=buffType=1;healthChange=4;chosenAbility=30;damage=damageType=5;maxDamage=5;minDamage=3;valueOptions=8;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;maxTargets=1;targetsAffected=30",
                },
            },
            new AtomPosStatsCanonEntry
            {   // GOF33 'Ard as Nails · 可见 · ta10 己方督军+部队 +2 生命 永久（休眠 summon=[6ba4b132…]、playersAffected=10 不读不召）
                CardId = "GOF33", Name = "'Ard as Nails", Targeted = 0, AbilityCanon = null,
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=buffType=1;healthChange=2;chosenAbility=30;playersAffected=10;summon=unitsToSummon=[\"6ba4b132d24528844a86304f8ce67833\"];targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                },
            },
            new AtomPosStatsCanonEntry
            {   // GOF45 Get'em ladz! · 可见 · ta10 己方督军+部队 +2 近战 untilEndOfTurn（休眠 damage 2-4/type5/vo8；furtherMultiplier=1 恒等）
                CardId = "GOF45", Name = "Get'em ladz!", Targeted = 0, AbilityCanon = null,
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=buffType=1;meleeAttackChange=2;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=4;minDamage=2;valueOptions=8;furtherMultiplier=1;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Xylocil · 隐藏 Combat Elixir（ctx50）· ta30 +2 近战 永久
                CardId = "aa45079b714e3ff498549e533c5954a1", Name = "Xylocil", Targeted = 1, AbilityCanon = "abilityContext=50",
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Grisly Feast · 隐藏 · 4 行：[督军 近战+1 PTS] → [Infantry 部队 近战+1 PTS] → [督军 生命+1 永久] → [Infantry 部队 生命+1 永久]
                CardId = "b3735ef3d1408d544b0947e31f898e20", Name = "Grisly Feast", Targeted = 0, AbilityCanon = null,
                ConditionsSig = "none",
                LogicCanons = new[]
                {
                    "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;targetsAffected=10",
                    "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10",
                    "buff=buffType=1;healthChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;targetsAffected=10",
                    "buff=buffType=1;healthChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10",
                },
            },
            new AtomPosStatsCanonEntry
            {   // Speshul Dose · 隐藏 · ta30 +3 近战 +1 生命 永久（runtime cardtarget cond277 isInfrantryOrBeast：上游选靶闸）
                CardId = "d19e8b68aaa9a884781d06697ad237a6", Name = "Speshul Dose", Targeted = 1, AbilityCanon = null,
                ConditionsSig = "{-3|-1|cardtarget|277|isInfrantryOrBeast|0|-1|-1|-1|null|null|null|null|null}",
                LogicCanons = new[]
                {
                    "buff=buffType=1;healthChange=1;meleeAttackChange=3;chosenAbility=30;targetCriteria=targetsAffected=30",
                },
            },
        };

        static AtomPosStatsCanonEntry AtomPosStatsCanonOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomPosStatsCanons.Length; i++)
                if (string.Equals(_atomPosStatsCanons[i].CardId, id, StringComparison.Ordinal)) return _atomPosStatsCanons[i];
            return null;
        }

        static string AtomPosStatsExpiryLabel(int expiry)
        {
            if (expiry == AtomTimedExpiryEndOfTurn) return "untilEndOfTurn(本回合结束撤)";
            if (expiry == AtomTimedExpiryPlayerTurnStart) return "untilPlayerTurnStart(施放者下个回合开始撤)";
            return "permanent(永久无到期)";
        }

        /// <summary>v10 形状审计标签（只读快照/日志用；执行只按真值字段，不认标签）。</summary>
        static string AtomPosStatsShapeLabel(AtomPosStatsRowSpec r)
        {
            if (r == null) return null;
            if (r.Ta == 30)
            {
                string s = "ta30_chosen";
                if (r.FriendlyUnits != 0) s += "_friendly";
                if (r.IncludeMinions != 0) s += "_minions";
                if (r.KeywordFilter != 0) s += "_kw" + r.KeywordFilter;
                if (r.MaxTargets != 0) s += "_max" + r.MaxTargets;
                return s;
            }
            string t = r.Ta == 10 ? "ta10_friendly" : ("ta" + r.Ta + "_friendly");
            if (r.IncludeHero != 0 && r.IncludeMinions != 0) t += "_hero_minions";
            else if (r.IncludeHero != 0) t += "_hero";
            else if (r.IncludeMinions != 0) t += "_minions";
            if (r.KeywordFilter == 5) t += "_infantry";
            else if (r.KeywordFilter != 0) t += "_kw" + r.KeywordFilter;
            return t;
        }

        /// <summary>v10 truth 目标 criteria 参数化白名单解码（ta30 点定 / ta10 己方全体筛选）。返回 null=吻合并把形状写进 sp。</summary>
        static string AtomPosStatsDecodeCriteria(CardAbilitiesTruth.CriteriaDto c, AtomPosStatsRowSpec sp)
        {
            if (c == null) return "targetCriteria 缺席";
            if (sp == null) return "内部 spec 为空";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0
                || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0)
                return "夹带其它 include/exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "夹带 army/excludeRace/traits 筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "夹带 conditionsFilter/excludeCondition";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            if (c.enemyUnits != 0) return "enemyUnits=" + c.enemyUnits + "≠0（本 lane 仅己方目标）";
            if (c.friendlyUnits != 0 && c.friendlyUnits != 1) return "friendlyUnits=" + c.friendlyUnits + " 不在{0,1}";
            if (c.includeHero != 0 && c.includeHero != 1) return "includeHero=" + c.includeHero + " 不在{0,1}";
            if (c.includeMinions != 0 && c.includeMinions != 1) return "includeMinions=" + c.includeMinions + " 不在{0,1}";
            if (c.includeRemnants != 0) return "includeRemnants=" + c.includeRemnants + "≠0（残骸不归本 lane 目标形状）";
            if (c.keywordFilter < 0) return "keywordFilter=" + c.keywordFilter + " 为负";
            if (c.targetsAffected == 30)
            {
                // AbilityLogic__GetTargets.c:192-207：ta30 只放 chosen；以下额外格仅作 truth/runtime 一致性镜像，不参与筛/裁。
                if (c.includeHero != 0) return "ta30 夹带 includeHero";
                if (c.friendlyUnits != c.includeMinions) return "ta30 friendlyUnits=" + c.friendlyUnits + "/includeMinions=" + c.includeMinions + " 不在{(0,0),(1,1)}";
                if (c.keywordFilter != 0 && c.friendlyUnits != 1) return "ta30 带 keywordFilter 但非友方部队镜像形状";
                if (c.maxTargets != 0 && c.maxTargets != 1) return "ta30 maxTargets=" + c.maxTargets + " 不在{0,1}";
                if (c.maxTargets != 0 && c.friendlyUnits != 1) return "ta30 带 maxTargets 但非友方部队镜像形状";
            }
            else if (c.targetsAffected == 10)
            {
                if (c.friendlyUnits != 1) return "ta10 friendlyUnits=" + c.friendlyUnits + "≠1（仅己方全体）";
                if ((c.includeHero | c.includeMinions) == 0) return "ta10 不带 hero/minions 任一";
                if (c.maxTargets != 0) return "ta10 maxTargets=" + c.maxTargets + "≠0（本 lane 不裁不掷）";
            }
            else return "targetsAffected=" + c.targetsAffected + " 不在{10,30}";
            sp.Ta = c.targetsAffected; sp.FriendlyUnits = c.friendlyUnits; sp.EnemyUnits = 0; sp.IncludeHero = c.includeHero; sp.IncludeMinions = c.includeMinions;
            sp.IncludeRemnants = 0; sp.IncludeSelf = 0; sp.KeywordFilter = c.keywordFilter; sp.ExcludeRace = 0; sp.TraitsFilter = 0; sp.ExcludeTrait = 0;
            sp.MaxTargets = c.maxTargets; sp.TargetSelectMethod = 0;
            return null;
        }

        /// <summary>v10 truth 单行逐格解码：ca30 + 永久/EOT/PTS 正向 addStats + 白名单目标形状。返回 null=吻合。</summary>
        static string AtomPosStatsRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomPosStatsRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 30) return "chosenAbility=" + lg.chosenAbility + "≠30(buffOthers)";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + " 不在{0,10}";
            if (lg.furtherMultiplier != 0 && lg.furtherMultiplier != 1) return "furtherMultiplier=" + lg.furtherMultiplier + " 不在{0,1}（本 lane 只允许缺省或恒等1）";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非空（动态倍率不归本 lane）";
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) return "heal/handBuff/manaBuff 非中性（不在本 lane 白名单）";
            var sp = new AtomPosStatsRowSpec();
            int m, r, a, h, exp;
            string bwhy = AtomTimedAddStatsWhy(lg.buff, out m, out r, out a, out h, out exp);
            if (bwhy != null) return "AddStats：" + bwhy;
            sp.Buff.Kind = AtomAddStatsName; sp.Buff.Melee = m; sp.Buff.Ranged = r; sp.Buff.Armour = a; sp.Buff.Health = h; sp.Buff.Expiry = exp;
            string cwhy = AtomPosStatsDecodeCriteria(lg.targetCriteria, sp);
            if (cwhy != null) return cwhy;
            sp.Shape = AtomPosStatsShapeLabel(sp);
            sp.Buff.Shape = sp.Shape;
            spec = sp;
            return null;
        }

        /// <summary>v10 运行期 36 格投影：逐格等于 truth 行解码值（普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomPosStatsRuntimeCriteriaOk(CardDef.CountSetSpec s, AtomPosStatsRowSpec r)
        {
            if (s == null || r == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == r.Ta && s.FriendlyUnits == r.FriendlyUnits && s.EnemyUnits == r.EnemyUnits && s.IncludeHero == r.IncludeHero && s.IncludeMinions == r.IncludeMinions && s.IncludeRemnants == r.IncludeRemnants
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == r.KeywordFilter && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == r.MaxTargets && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v10 休眠残键投影：runtime abilitySummon 与 truth.summon 逐格相同（缺省/全零 ⇒ 中性占位；truth 有模板表 ⇒ 模板与旗标照真值入闸，⛔ 不召唤）。</summary>
        static string AtomPosStatsDormantSummonWhy(CardDef.AbilitySummonSpec s, CardAbilitiesTruth.SummonDto t, int lg)
        {
            if (s == null) return "runtime abilitySummon(0," + lg + ") 为 null";
            if (s.Ab != 0 || s.Lg != lg) return "runtime abilitySummon(0," + lg + ") Ab/Lg 占位不符";
            int enemy = t != null ? t.isForEnemy : 0, createAt = t != null ? t.createAtPos : 0, moveTo = t != null ? t.moveToPos : 0;
            int all = t != null ? t.summonAllTargets : 0, choose = t != null ? t.chooseCardInPlay : 0, keep = t != null ? t.keepEffects : 0, cem = t != null ? t.shouldRemoveFromCemetery : 0;
            if (s.IsForEnemy != enemy || s.CreateAtPos != createAt || s.MoveToPos != moveTo || s.SummonAllTargets != all || s.ChooseCardInPlay != choose || s.KeepEffects != keep || s.ShouldRemoveFromCemetery != cem)
                return "runtime abilitySummon(0," + lg + ") 旗标与 truth 投影不一致";
            string[] tu = t != null ? t.unitsToSummon : null;
            int tn = tu != null ? tu.Length : 0;
            int sn = s.UnitsToSummon != null ? s.UnitsToSummon.Length : 0;
            if (sn != tn) return "runtime abilitySummon(0," + lg + ") unitsToSummon 个数 " + sn + "≠truth " + tn;
            for (int k = 0; k < tn; k++)
                if (!string.Equals(s.UnitsToSummon[k], tu[k], StringComparison.Ordinal)) return "runtime abilitySummon(0," + lg + ") unitsToSummon[" + k + "] 与 truth 不一致";
            return null;
        }

        static void AtomPosStatsAppendStringArray(StringBuilder sb, string[] a)
        {
            if (a == null) return;
            for (int i = 0; i < a.Length; i++) { if (i > 0) sb.Append('+'); sb.Append(a[i] ?? ""); }
        }

        /// <summary>v10 runtime CountSetSpec 规范签名（仅用于与事实表登记的隐藏卡 unitConditions 逐字比较；null ⇒ "null"）。</summary>
        static string AtomPosStatsCountSetSig(CardDef.CountSetSpec s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder();
            sb.Append(s.PlayerTurn).Append(',').Append(s.TargetsAffected).Append(',').Append(s.ChosenArmy).Append(',').Append(s.ArmyFilter).Append(',').Append(s.KeywordFilter).Append(',').Append(s.TraitsFilter)
              .Append(',').Append(s.MaxTargets).Append(',').Append(s.TargetSelectMethod).Append(',').Append(s.AttackFilter).Append(',').Append(s.AttackFilterOption)
              .Append(',').Append(s.CurrentHealthFilter).Append(',').Append(s.CurrentHealthFilterOption).Append(',').Append(s.ManaCostFilter).Append(',').Append(s.ManaCostFilterOption)
              .Append(',').Append(s.RarityFilter).Append(',').Append(s.RarityFilterOption).Append(',').Append(s.SpellType).Append(',').Append(s.FriendlyUnits).Append(',').Append(s.EnemyUnits)
              .Append(',').Append(s.IncludeHero).Append(',').Append(s.IncludeMinions).Append(',').Append(s.IncludeSpells).Append(',').Append(s.IncludeWhispers).Append(',').Append(s.IncludeWeapons)
              .Append(',').Append(s.IncludeRemnants).Append(',').Append(s.IncludeHeroParts).Append(',').Append(s.IncludeSelf).Append(',').Append(s.ExcludeNotSelf).Append(',').Append(s.ExcludeSimilarCards)
              .Append(',').Append(s.ExcludeTargetted).Append(',').Append(s.ExcludeFriendlyHero).Append(',').Append(s.ExcludeEnemyHero).Append(',').Append(s.ExcludeRace).Append(',').Append(s.ExcludeTrait)
              .Append(',').Append(s.SelectFromChooseResolution).Append('|');
            AtomPosStatsAppendStringArray(sb, s.FilterSpecificCardIds);
            sb.Append('|');
            AtomPosStatsAppendStringArray(sb, s.ExcludeEnchantmentIds);
            return sb.ToString();
        }

        /// <summary>v10 runtime unitConditions 规范签名（空 ⇒ "none"；只读，不参与执行）。</summary>
        static string AtomPosStatsConditionsSig(CardDef card)
        {
            var conds = card != null ? card.Conditions : null;
            if (conds == null || conds.Count == 0) return "none";
            var sb = new StringBuilder();
            for (int i = 0; i < conds.Count; i++)
            {
                var cd = conds[i];
                if (cd == null) { if (sb.Length > 0) sb.Append(';'); sb.Append("{null}"); continue; }
                if (sb.Length > 0) sb.Append(';');
                sb.Append('{').Append(cd.Ability).Append('|').Append(cd.Logic).Append('|').Append(cd.Role ?? "null").Append('|').Append(cd.Condition).Append('|').Append(cd.Name ?? "null").Append('|').Append(cd.Exclude ? '1' : '0')
                  .Append('|').Append(cd.CountOption).Append('|').Append(cd.StatOption).Append('|').Append(cd.ReferenceValue).Append('|')
                  .Append(AtomPosStatsCountSetSig(cd.CountSet)).Append('|').Append(AtomPosStatsCountSetSig(cd.MultiplierSet)).Append('|').Append(AtomPosStatsCountSetSig(cd.MultiSet))
                  .Append('|').Append(AtomPosStatsCountSetSig(cd.AvailSet)).Append('|').Append(AtomPosStatsCountSetSig(cd.ChoiceSet)).Append('}');
            }
            return sb.ToString();
        }

        /// <summary>v10 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomPosStatsRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomPosStatsRowSpec[] specs, AtomPosStatsCanonEntry entry)
        {
            if (entry == null || specs == null || specs.Length < 1 || specs.Length > 4 || entry.LogicCanons == null || specs.Length != entry.LogicCanons.Length) return "v10 内部事实表/规格不一致";
            int n = specs.Length;
            if (card.IsUnit || card.CardType != 20) return "v10 runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != entry.Targeted) return "v10 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + entry.Targeted + " 不一致";
            var lgs = tc.abilities[0].logic;
            var all = card.TriggerAbilityIndices;
            if (all == null || all.Length != n) return "v10 runtime TriggerAbilityIndices 行数=" + (all == null ? "null" : all.Length.ToString()) + "≠" + n;
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != n) return "v10 runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠" + n;
            for (int i = 0; i < n; i++)
            {
                var rr = rows[i]; var ar = all[i]; int pa = lgs[i].playersAffected;
                if (rr == null || rr.Ab != 0 || rr.Lg != i || rr.Trigger != 0 || rr.TriggerValue != 0 || rr.Ca != 30 || rr.Pa != pa)
                    return "v10 runtime trigger 行[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger0,TV0,Ca30,Pa" + pa + "}";
                if (ar == null || ar.Ab != 0 || ar.Lg != i || ar.Trigger != 0 || ar.TriggerValue != 0 || ar.Ca != 30 || ar.Pa != pa)
                    return "v10 runtime trigger 索引[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger0,TV0,Ca30,Pa" + pa + "}";
            }
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读；形状以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned) return "v10 runtime abilityTargetCriteria 未知（旧表）";
            for (int i = 0; i < n; i++)
                if (!AtomPosStatsRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, i), specs[i]))
                    return "v10 runtime AbilityTargetCriteriaAt(0," + i + ") 与 truth 行" + i + " 形状(" + specs[i].Shape + ")不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != n) return "v10 runtime abilityBuffs 行数=" + (buffs == null ? "null" : buffs.Count.ToString()) + "≠" + n + "（truth " + n + " 行各一正向 addStats）";
            var seen = new bool[n];
            for (int k = 0; k < buffs.Count; k++)
            {
                var b = buffs[k];
                if (b == null) return "v10 runtime abilityBuffs 有空行";
                if (b.Lg < 0 || b.Lg >= n) return "v10 runtime abilityBuffs[" + k + "] 的 lg=" + b.Lg + " 越界";
                if (seen[b.Lg]) return "v10 runtime abilityBuffs lg=" + b.Lg + " 重复";
                if (!AtomRuntimeTimedAddStatsRowOk(b, b.Lg, specs[b.Lg].Buff))
                    return "v10 runtime abilityBuffs[" + k + "](lg=" + b.Lg + ") 与 truth 行" + b.Lg + " 正向 addStats 逐格不符";
                seen[b.Lg] = true;
            }
            for (int i = 0; i < n; i++) if (!seen[i]) return "v10 runtime abilityBuffs 缺 truth 行" + i;
            for (int i = 0; i < n; i++)
            {
                var lg = lgs[i];
                var d = card.AbilityDamageAt(0, i);
                int emin = lg.damage != null ? lg.damage.minDamage : 0, emax = lg.damage != null ? lg.damage.maxDamage : 0;
                int etype = lg.damage != null ? lg.damage.damageType : 0, evo = lg.damage != null ? lg.damage.valueOptions : 0;
                if (d == null || d.Ab != 0 || d.Lg != i || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo)
                    return "v10 runtime abilityDamage(0," + i + ") 与 truth 休眠投影不一致（该块 ca30 不读，仅入闸）";
                if (card.AbilityHealAt(0, i) != null) return "v10 runtime abilityHeal(0," + i + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, i) != null) return "v10 runtime abilityMana(0," + i + ") 非空（truth 无能量载荷）";
                string swhy = AtomPosStatsDormantSummonWhy(card.AbilitySummonAt(0, i), lg.summon, i);
                if (swhy != null) return swhy;
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v10 runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v10 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v10 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v10 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            if (!card.ConditionsVersioned || card.Conditions == null) return "v10 runtime unitConditions 未知（旧表）";
            string csig = AtomPosStatsConditionsSig(card);
            if (!string.Equals(csig, entry.ConditionsSig ?? "none", StringComparison.Ordinal)) return "v10 runtime unitConditions 与固定事实表不一致（实得 " + csig + "）";
            return null;
        }

        static StructuredStatCostBuffRow AtomPosStatsCostRow(string cardId, AtomPosStatsRowSpec r)
        {
            return new StructuredStatCostBuffRow
            {
                CardId = cardId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Ta = r.Ta,
                Melee = r.Buff.Melee, Ranged = r.Buff.Ranged, Armour = r.Buff.Armour, Health = r.Buff.Health,
                FriendlyUnits = r.FriendlyUnits, EnemyUnits = 0, IncludeHero = r.IncludeHero, IncludeMinions = r.IncludeMinions, IncludeSelf = 0,
                KeywordFilter = r.KeywordFilter, TraitsFilter = 0,
            };
        }

        /// <summary>v10 限时 AddStats 交给既有 TsbApplyAddStats 的只读行（Expiry 映射到 TtbUntil*；Name=卡名作 SourceCard）。</summary>
        static StructuredTimedStatBuffRow AtomPosStatsTimedRow(string cardId, string display, AtomPosStatsRowSpec r)
        {
            return new StructuredTimedStatBuffRow
            {
                CardId = cardId, Name = display, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0,
                Melee = r.Buff.Melee, Ranged = r.Buff.Ranged, Armour = r.Buff.Armour, Health = r.Buff.Health,
                Expiry = r.Buff.Expiry == AtomTimedExpiryEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                Ta = r.Ta, FriendlyUnits = r.FriendlyUnits, EnemyUnits = 0, IncludeHero = r.IncludeHero, IncludeMinions = r.IncludeMinions, IncludeSelf = 0,
                KeywordFilter = r.KeywordFilter, TraitsFilter = 0,
            };
        }

        /// <summary>v10 编译：事实表 canon 逐字命中 → ability 头/逐行逐格白名单 → 运行期投影。不认卡号分支；truth/canon 不符静默 false，仅运行期投影不符记 Drift。</summary>
        static bool TryCompileTacticPositiveStatsPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            if (tc.cardType != 20 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return false;
            var entry = AtomPosStatsCanonOf(card.Id);
            if (entry == null) return false;                                   // 不在本波事实表：静默 false（零计数零 Drift），下方旧分流逐字不变
            if (tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null) return false;
            var ab = tc.abilities[0];
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 1 || lgs.Length > 4 || lgs.Length != entry.LogicCanons.Length) return false;
            for (int i = 0; i < lgs.Length; i++) if (lgs[i] == null) return false;
            // ── ① 每卡真值事实表：canon.ability + 每行 canon.logic + targeted 逐字相等；不命中 ⇒ 静默 false ──
            if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanon ?? "", StringComparison.Ordinal)) return false;
            for (int i = 0; i < lgs.Length; i++)
                if (!string.Equals(GtCanonLogic(lgs[i]) ?? "", entry.LogicCanons[i], StringComparison.Ordinal)) return false;
            if (tc.targeted != entry.Targeted) return false;
            // ── ② ability 头（canon 已锁；显式复核语义）──
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0) return false;
            if (ab.abilityContext != 0 && ab.abilityContext != 50) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            // ── ③ 逐行参数化白名单解码 ──
            var specs = new AtomPosStatsRowSpec[lgs.Length];
            for (int i = 0; i < lgs.Length; i++)
            {
                AtomPosStatsRowSpec sp;
                if (AtomPosStatsRowTruthWhy(lgs[i], out sp) != null || sp == null) return false;
                specs[i] = sp;
            }
            // ── ④ 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路（⛔ 不半执行）──
            string rwhy = AtomPosStatsRuntimeProjectionWhy(card, tc, specs, entry);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            int n = specs.Length;
            var kinds = new string[n];
            var steps = new List<StructuredAtomStep>(n);
            for (int i = 0; i < n; i++)
            {
                var sp = specs[i]; var lg = lgs[i];
                StructuredDamageHealWave3Plan w3 = null;
                if (sp.Ta == 10)
                {
                    // ta10：复用波3 唯一目标解算器的只读视图（Logic=truth lg 供 TargetCriteriaEval.Matches；maxTargets=0 不裁不掷）。
                    var row = new StructuredDamageHealWave3Row
                    {
                        CardId = card.Id, TriggerNumber = 0, Keyword = null, Ca = 30, Ta = 10,
                        Amount = 0, MaxAmount = 0, DamageType = 0, ValueOptions = 0,
                        FriendlyUnits = sp.FriendlyUnits, EnemyUnits = 0, IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeRemnants = 0,
                        ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                        KeywordFilter = sp.KeywordFilter, ExcludeRace = 0, TraitsFilter = 0, ExcludeTrait = 0,
                    };
                    w3 = new StructuredDamageHealWave3Plan { Row = row, CardId = card.Id, TriggerNumber = 0, Ca = 30, Ta = 10, Keyword = null, TacticLane = true, Logic = lg };
                }
                var addRow = AtomPosStatsCostRow(card.Id, sp);
                var trow = sp.Buff.Expiry == AtomTimedExpiryPermanent ? null : AtomPosStatsTimedRow(card.Id, display, sp);
                kinds[i] = AtomAddStatsName;
                steps.Add(new StructuredAtomStep
                {
                    Kind = AtomAddStatsName, LogicIndex = i, Ca = 30, Amount = 0, Logic = lg, Wave3 = w3, AddStats = addRow, TimedStats = trow,
                    TargetShape = sp.Shape, Expiry = sp.Buff.Expiry, PosStats = sp,
                });
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = string.Join("+", kinds), Keyword = null, Lane = AtomLaneTacticPositiveStats,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v10 逐步目标解算：ta30 点定 [chosen]（GetTargets.c:192-207 原样）；ta10 波3 唯一解算器。null=判不了（gap）。</summary>
        static List<UnitState> AtomPosStatsResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            var sp = st != null ? st.PosStats : null;
            if (st == null || sp == null) { gap = "step/规格为 null"; return null; }
            if (sp.Ta == 30)
            {
                // ta30 只把 targetCard 放进池（非 null 才放），不筛不裁不掷；friendlyUnits/includeMinions/keywordFilter/maxTargets 对 ta30 不参与。
                var one = new List<UnitState>(1);
                if (chosen != null) one.Add(chosen);
                return one;
            }
            if (sp.Ta == 10)
            {
                // GetTargets.c:972-989 ta10：本方在场池 → FilterMethods.CheckIfMeetsCriteria（friendly=1 / includeHero / includeMinions / keywordFilter）。
                if (st.Wave3 == null) { gap = "ta10 缺 Wave3 只读视图"; return null; }
                var list = ResolveStructuredDamageHealWave3Targets(ctx, owner, null, chosen, st.Wave3);
                if (list == null) { gap = "ta10 波3 目标解算返回 null"; return null; }
                return list;
            }
            gap = "未知 Ta=" + sp.Ta;
            return null;
        }

        /// <summary>v10 执行体：解齐各行目标表 → Synapse 守卫 → 计数 → 按 truth 行序逐行逐目标走唯一原语（永久 ScbApplyAddStats / 限时 TsbApplyAddStats）。0 RNG。</summary>
        static bool TryExecuteStructuredAtomTacticPositiveStats(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Steps == null || plan.Lane != AtomLaneTacticPositiveStats) return false;
            int n = plan.Steps.Count;
            if (n < 1 || n > 4) return false;
            // ① 防御性步骤核对 + 按 truth 行序解出各行目标表（空表合法=该行 0 目标；null=判不了 ⇒ 整卡 false 零计数零状态，⛔ 不半执行）。
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.Kind != AtomAddStatsName || st.Ca != 30 || st.LogicIndex != i || st.Logic == null || st.AddStats == null || st.PosStats == null || string.IsNullOrEmpty(st.TargetShape)) return false;
                if (st.Expiry != AtomTimedExpiryPermanent && st.Expiry != AtomTimedExpiryEndOfTurn && st.Expiry != AtomTimedExpiryPlayerTurnStart) return false;
                if (st.Expiry == AtomTimedExpiryPermanent) { if (st.TimedStats != null) return false; }
                else { if (st.TimedStats == null || st.TimedStats.Expiry != (st.Expiry == AtomTimedExpiryEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart)) return false; }
                string gap;
                var list = AtomPosStatsResolveTargets(ctx, owner, chosen, st, out gap);
                if (list == null)
                {
                    ctx.Log("原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i + "：目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            // ② Synapse 守卫（与 v4/v6/v7/W2/B03 同口径，在计数与施加之前）：chosen 或任一已解目标带突触 ⇒ 整卡 false、零计数、零状态，让回旧复读路。
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                return false;
            }
            for (int i = 0; i < n; i++)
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
            // ③ 各行目标表都确定且无突触：记账并逐行按 truth 行序施加。
            _atomKit.Inc("executions");
            int buffHits = 0;
            // 每次施放一个新来源令牌（= 原版每次打出的战术牌是不同 enchantingCard 实例；仅 TsbApplyAddStats 的 Src 标签用）。同一次施放的各行共享。
            string castToken = "atomv10:" + plan.CardId + "#" + (++_atomPositiveStatSourceSeq);
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                var targets = resolved[i];
                _atomKit.Inc("steps");
                var w = st.AddStats;
                bool timed = st.Expiry != AtomTimedExpiryPermanent;
                string by = "原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·step" + i;
                int stepHits = 0;
                bool anyTarget = false;
                string detail = "";
                for (int j = 0; j < targets.Count; j++)
                {
                    var t = targets[j];
                    if (t == null) continue;
                    anyTarget = true;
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
                ctx.Log(by + "：组合步骤 " + i + "/" + n + " ca30 buffOthers（" + st.TargetShape + " · " + AtomPosStatsExpiryLabel(st.Expiry) + " addStats 固定值 fold=1）melee+" + w.Melee + " ranged+" + w.Ranged + " armour+" + w.Armour + " health+" + w.Health
                    + " ⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标" + (anyTarget ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
            }
            fired = buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 " + n + " 步（buffHits=" + buffHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v10 只读自检门：是否命中普通打出的正向属性增益战术参数化 lane（独立 lane；不改旧 v1–v9 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsPositiveStatsTacticForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticPositiveStats;
        }

        /// <summary>v10 只读审计快照（仅供断言/诊断）：仅当卡命中 `tactic_body_positive_stats` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v9 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomPositiveStatsSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneTacticPositiveStats) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        // ==========================================================================================
        //  会话498 · v11：定值普通伤害能力族参数化 lane `tactic_body_fixed_damage`
        //  普通打出的战术（cardType=20 · 恰 1 条 normal ability trigger0 · logic 行数 1..4）：每行 ca10 doDamage ·
        //  damage{min==max>0, damageType=0(Normal), valueOptions=0} · 兄弟载荷 heal/handBuff/manaBuff/damage 之外全中性 ·
        //  行上可带**休眠残键** buff（buffType1 addStats 固定整数增量，可正可负，± untilPlayerTurnStart=1）与零引用 summon 占位：
        //  只逐格登记入闸/运行期投影，⛔ 不施放、不掷骰、不改属性/生命/护甲、不召唤、不设 TempBuff。不认卡号做执行；canon 只是每卡真值事实表。
        //  ⛔ 独立 lane：v1–v10 的编译分支/谓词/执行体/日志/计数/快照面逐字不动；新 lane 仅在通用 StructuredAtomSnapshotForTest 的排除名单里追加一项。
        //
        //  认领面（任一不符 ⇒ 整卡不落到本 lane；运行期投影不符才记 _atomKit.Drift + 整卡回落旧路，⛔ 不半执行）：
        //    · truth：cardType=20 战术 · hasActiveAbility/hasAlternativeAbility=0 · 恰 1 条 ability · trigger=0（ThisCardPlayed）·
        //      triggerValue/priority/abilityContext/randomAbilityChoice=0 · acting/target/board/multiCount criteria 全缺席 · logic 行数 1..4。
        //      ⛔ 多 ability 卡（UM37 带第二条 trigger145 Codex）整卡不收——本 lane 没有 Codex 触发入口，也不半执行其正文。
        //    · 每行：chosenAbility=10 · playersAffected=0 · furtherMultiplier=0 · chanceOfHappening=0 · checkIfCasterInPlay=0 · multiplier 缺席 ·
        //      heal/handBuff/manaBuff 中性 · summon 中性（DTO 可见字段全零/空；见下 unitsToSummon_null 边界）· damage 固定 min==max>0 type0 vo0。
        //    · 休眠 buff 白名单（AtomFixedDamageDormantBuffTruthWhy）：缺席/全零 = none；否则 buffType=1、四属性固定整数增量
        //      melee/range/armour/health（可正可负可零，至少一项非 0）、四个属性 *ValueOptions=0、cost/random/trait/newRace/mark/daemon/mutation=0、
        //      extrinsic/extrinsicVariable/permanentBuff/doNotStack/triggerEnchantAnim=0、effectName/effectText 空、enchantment 零引用、
        //      untilEndOfTurn/untilEnemyTurnStart/untilFollowingPlayerTurnStart/untilNextAttack=0、untilPlayerTurnStart∈{0,1}。
        //      负增量（9238 rangeAttackChange=-2）只入闸/投影，⛔ 绝不施加；任何白名单外的 buff 形状（附魔、trait、动态 VO、其它时限…）⇒ 整卡不收。
        //    · 目标形状（truth targetCriteria 逐格白名单；其余维度全 0/空，traits/keyword/army/exclude*/conditions/maxTargets 裁剪等一律不收）：
        //        ta30：点定 chosen（AbilityLogic__GetTargets.c:192-207 只把 targetCard 入池即返回；其余格不参与筛/裁/掷）。
        //              truth 允许携带**休眠镜像**：enemyUnits/includeHero/includeMinions/includeRemnants/maxTargets ∈{0,1}（friendlyUnits 必 0）；
        //              逐格记入 spec 并须与运行期 36 格投影逐格相等；执行时忽略（9238 row0 镜像 enemy/H/M/R=1；eb17 row0 镜像 maxTargets=1）。
        //        ta10：仅敌方（enemyUnits=1、friendlyUnits=0）· includeHero/includeMinions/includeRemnants ∈{0,1} 至少一个 · maxTargets=0（不裁不掷）；
        //              复用波3 唯一解算器 ResolveStructuredDamageHealWave3Targets（池序 PlayOrder；死活/残骸/阵营由原语判）。
        //        ta110：恰 enemyUnits=1、includeHero=includeMinions=includeRemnants=1、friendlyUnits=0、maxTargets=0（相邻敌方督军+部队+残骸）；
        //              复用 v9 的相邻解算 AtomTacticDamageRowsResolveAdjacent（MobEvent300Rules.AdjacentUnits 原序，不含锚点自己，逐候选 TargetCriteriaEval.Matches）。
        //    · canon：`_atomFixedDamageCanons` = 规则卡 wf_rulecard.py show 机读 canon.ability[0] / canon.logic[i] 原样登记（4 卡 6 行），
        //      GtCanonAbility/GtCanonLogic 须逐字相等；truth 任一可见字段漂移 ⇒ 静默 false（零计数零 Drift 零状态零日志零 RNG，下方旧分流照常）。
        //    · 运行期投影（只读 CardDef/CardDatabase，AtomFixedDamageRuntimeProjectionWhy）：非部队且 CardType=20 · Targeted 与事实表一致 ·
        //      TriggerAbilityIndices 与 TriggerAbilityRowsOf(0) 都恰 n 行且逐行 {Ab0,Lg=i,Trigger0,TriggerValue0,Ca10,Pa0} ·
        //      AbilityTargetCriteriaVersioned 且 AbilityTargetCriteriaAt(0,i) 36 格等于 truth 行 i 形状（含 ta30 镜像格；playerTurn -1/0 哨兵容许）·
        //      AbilityBuffsOf 按 Lg 一一对应：每行休眠 buff 的全部运行期字段与 truth 逐格相等（buffType/四增量含负值/untilPlayerTurnStart/全部旗标），
        //      truth 无 buff 的 lg 运行期也不得多行；缺行/多行/重复/Lg 越界均拒 ·
        //      AbilityDamageAt(0,i) 等于 truth 固定伤害（Ab0/Lg=i/Min=Max=Amount/Type0/ValueOptions0）· AbilityHealAt/AbilityManaBuffAt 为 null 且无 sole ·
        //      AbilitySummonAt(0,i) 与 truth.summon 投影逐格相同（缺省/全零 ⇒ 中性占位；复用 v10 AtomPosStatsDormantSummonWhy；⛔ 不召唤）·
        //      acting/level criteria 列已知且为空 · ConditionsVersioned 且 card.Conditions 为空且无 (0,i,"target") 行。
        //  原版证据（d:/2/tools/decomp_full 只读；本波实读）：
        //    · AbilityLogic__PlayAbility.c:1461-1508 case 10/0xd（ca10 doDamage）：只读 logic.damage(+0x40)，GetValueFromCriteria 整表算一次值，
        //      建 DamageInfo(actingCard=casterCard, value, type, …) 后 BattleManager.DealMultiDamage(整张目标表)；分支内不引用 logic.buff / summon /
        //      heal / handBuff / manaBuff / playersAffected。⇒ ca10 行上的 buff/summon 残键是原版不读的休眠数据（与 v10 ca30 同口径）。
        //    · :126-237 通用前导：chanceOfHappening 仅 0<chance<100 掷骰；local_178=multiplier 目标数（本 lane multiplier 缺席、fold 不参与 ca10）。
        //    · AbilityLogic__GetValueFromCriteria.c:25-44：valueOptions=0 且 min==max ⇒ 直接返回 min，不掷骰 ⇒ 固定值 0 RNG。
        //    · AbilityLogic__GetTargets.c:192-207 ta30 只放 targetCard（非 null 才放）即返回：不筛 enemy/include/maxTargets，不掷骰；
        //      :972-989 ta10 按 isPlayer 取敌方池 GetUnitsInPlayList(includeHero/includeMinions/includeRemnants…) → FilterMethods.CheckIfMeetsCriteria；
        //      :1046-1060 ta110 候选池 = BattleManager.GetAdjacentUnits(bm, targetCard) → 公共 FilterMethods.CheckIfMeetsCriteria。
        //    · BattleManager__GetAdjacentUnits.c + MinionManager__GetAdjacentUnits.c（v9 已实读）：锚点为某翼第 i 个 ⇒ 外侧 i+1 再内侧；锚点=督军 ⇒ 左翼[0]后右翼[0]；
        //      不扫另一翼、不含锚点自己、原序；引擎等价 MobEvent300Rules.AdjacentUnits。
        //    · BattleManager__DealMultiDamage.c:40-107 / _ResolveMultiDamage：整表入队 + RecordPendingDamage；执行时对每目标 IsInPlay 跳过、ReceiveDamage。
        //      引擎沿用 v1–v9 的同步口径：逐目标存活则调唯一 RuleCore.Hurt（actingCard:null、deathType:DeathTypeOfSource(ctx,0)=Tactic30、DamageKind.Spell），
        //      目标表在伤害前按 truth 行序一次性定格，执行时 !IsAlive 略过；⛔ 不宣称与原版入队/待结逐拍等价。
        //  执行（同步逐行、0 RNG）：
        //    ① 计数/Hurt 之前按 truth 行序解齐所有行目标表（ta30 → [chosen]；ta10 → 波3 唯一解算器；ta110 → v9 相邻解算）。任一行 null（判不了）
        //       ⇒ 整卡 false、零计数、零状态、零 RNG，仅留一行判不了说明日志，回落旧路（⛔ 不半执行）。空表合法。
        //    ② 表定格后 Inc(executions)，逐行 Inc(steps)；对每个非 null 且 IsAlive 的目标调唯一 Hurt 扣 st.Amount；命中 h>0 时 Inc(applied,h)。
        //       目标已死/已离场（含被前面行当场打死/移走者）记入日志明细并略过。休眠 buff/summon 全程零调用、零字段写入。
        //    ③ 日志与 v9 同格式：每行 `原子引擎[FixedDamage]·CARD·stepN：组合步骤 N/n doDamage 固定 X 点（shape；truth 行序 N，先行解齐目标表再按序 Hurt）⇒ 命中 h/total 个目标：…；计数[…]`；
        //       汇总 `原子引擎[FixedDamage(+FixedDamage…)]·CARD·tactic：按 truth logic 行序组合结算完成 n 步（damageHits=H）；计数[…]`。
        //    ④ 计数（沿用 B492ATOM 原 kit，不新增名字）：executions 每卡 1 · steps 每行 1 · applied = 实际 Hurt 调用次数（按行按目标）· declined 仅合计 0 ·
        //       stunned/buffed 恒 0 · drift 仅运行期投影不符（truth/canon 不符静默 false 不记 Drift）。fired = damageHits。0 RNG。
        //  边界（如实登记）：
        //    · truth 的 `summon.unitsToSummon_null=1`（eb17 两行）是原版 SummonCriteria 的空 PPtr 引用槽残键；CardAbilitiesTruth.SummonDto 未声明该键、
        //      规则卡 canon 也不含它，运行期投影为 ids=0/全旗标 0 的中性占位。本 lane 锁 canon + DTO 可见格 + 运行期中性占位；该 null 槽在 ca10 下不被读、
        //      不可通过 DTO 注入漂移（truth 漂移 NEG 只能覆盖 DTO 可见格）。它绝不触发任何召唤。
        //    · 隐藏卡 eb17/9238（engine 实体 inventoryOptions=10/show=0/cantBeRandomlyCreated=1，带 ephemeral 静态 trait）：仅正文结算归本 lane；
        //      真实获取途径/UI 可玩/Ephemeral 清理/旧正文解析出的出牌规格未在本波证明。
        //    · 未收：UM37（双 ability：tr0 正文 + tr145 Codex，无 Atom Codex 入口）；SOR8（部队 trigger130 Rage，自伤可能重入，未证）；
        //      GSC72/ASH21/EC29/SW33（部队 tr0 正文：Atom 仅登记关键词触发的部队入口，trigger0 无入口）——全部零认领，旧路照常。
        //  版本化只读审计：通用 StructuredAtomSnapshotForTest 对新 lane 返回空；v6–v10 专属面不看新 lane；
        //    新增 StructuredAtomOwnsFixedDamageBodyForTest(CardDef) / StructuredAtomFixedDamageBodySnapshotForTest(CardDef)。
        // ==========================================================================================

        /// <summary>v11 单行规格（只读；执行按真值字段）。Amount=固定伤害值；其余为 truth 逐格投影（ta30 镜像只入闸/审计，不参与筛/裁）；休眠 buff 只登记不施放。</summary>
        sealed class AtomFixedDamageRowSpec
        {
            public int Amount;
            public string Shape;
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants, MaxTargets;
            public bool HasDormantBuff;
            public int DormantMelee, DormantRanged, DormantArmour, DormantHealth, DormantUntilPlayerTurnStart;
        }

        /// <summary>v11 每卡真值事实表一行（wf_rulecard 机读 canon 原样登记 + truth targeted）。</summary>
        sealed class AtomFixedDamageCanonEntry
        {
            public string CardId, Name, AbilityCanon;
            public int Targeted;
            public string[] LogicCanons;
        }

        /// <summary>v11 固定事实表（规则卡 wf_rulecard.py show 机读 canon 原样登记；ordinal 卡号序；⛔ 不手改字面量、不写执行分支，执行体对 4 卡同一套）。</summary>
        static readonly AtomFixedDamageCanonEntry[] _atomFixedDamageCanons =
        {
            new AtomFixedDamageCanonEntry
            {   // 9238… Master of the Fleet · 隐藏 · [点定敌人 1（ta30 休眠镜像 enemy/H/M/R=1）] → [其相邻敌人 1]；两行休眠 buff bt1 range-2 untilPlayerTurnStart
                CardId = "9238c27730a0c424288d46ed0f4a742c", Name = "Master of the Fleet", Targeted = 1, AbilityCanon = null,
                LogicCanons = new[]
                {
                    "buff=buffType=1;rangeAttackChange=-2;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=30",
                    "buff=buffType=1;rangeAttackChange=-2;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
                },
            },
            new AtomFixedDamageCanonEntry
            {   // SAU38 Extermination Protocol · 可见 · [点定 2]；休眠 buff bt1 range+2（永久标记全 0）
                CardId = "SAU38", Name = "Extermination Protocol", Targeted = 1, AbilityCanon = null,
                LogicCanons = new[]
                {
                    "buff=buffType=1;rangeAttackChange=2;chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=targetsAffected=30",
                },
            },
            new AtomFixedDamageCanonEntry
            {   // TL42 Darkened Skies · 可见 · [敌方督军+部队+残骸 全体 1]；休眠 buff bt1 health+3
                CardId = "TL42", Name = "Darkened Skies", Targeted = 0, AbilityCanon = null,
                LogicCanons = new[]
                {
                    "buff=buffType=1;healthChange=3;chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10",
                },
            },
            new AtomFixedDamageCanonEntry
            {   // eb17… Particle Whip · 隐藏 · [点定 8（ta30 休眠镜像 maxTargets=1）] → [其相邻敌人 3]；两行休眠 buff bt1 melee+1 untilPlayerTurnStart + 零引用 summon 占位
                CardId = "eb17cd22c6a5d7941a7456838d927ab1", Name = "Particle Whip", Targeted = 1, AbilityCanon = null,
                LogicCanons = new[]
                {
                    "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=8;minDamage=8;targetCriteria=maxTargets=1;targetsAffected=30",
                    "buff=buffType=1;meleeAttackChange=1;untilPlayerTurnStart=1;chosenAbility=10;damage=maxDamage=3;minDamage=3;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110",
                },
            },
        };

        static AtomFixedDamageCanonEntry AtomFixedDamageCanonOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomFixedDamageCanons.Length; i++)
                if (string.Equals(_atomFixedDamageCanons[i].CardId, id, StringComparison.Ordinal)) return _atomFixedDamageCanons[i];
            return null;
        }

        /// <summary>v11 形状审计标签（只读快照/日志用；执行按真值字段，不认标签）。</summary>
        static string AtomFixedDamageShapeLabel(AtomFixedDamageRowSpec sp)
        {
            if (sp == null) return null;
            if (sp.Ta == 30) return AtomFixedDamageShapeChosenTa30;
            if (sp.Ta == 110) return AtomFixedDamageShapeAdjacentEnemyHmrTa110;
            string side = sp.FriendlyUnits != 0 && sp.EnemyUnits != 0 ? "all_units" : sp.EnemyUnits != 0 ? "enemy" : "friendly";
            string types = (sp.IncludeHero != 0 ? "h" : "") + (sp.IncludeMinions != 0 ? "m" : "") + (sp.IncludeRemnants != 0 ? "r" : "");
            return "ta10_" + side + "_" + types;
        }

        /// <summary>v11 休眠 buff 残键白名单（⛔ 只登记不施放）：缺席/全零=none；否则 bt1 addStats 固定整数增量（可负）+ untilPlayerTurnStart∈{0,1}，其余字段必须全 0/空。返回 null=吻合并写入 sp。</summary>
        static string AtomFixedDamageDormantBuffTruthWhy(CardAbilitiesTruth.BuffDto b, AtomFixedDamageRowSpec sp)
        {
            if (sp == null) return "内部 spec 为空";
            if (b == null) return null;
            bool allZero = b.triggerEnchantAnim == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.untilEndOfTurn == 0
                && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0
                && b.untilNextAttack == 0 && b.buffType == 0 && b.trait == 0 && b.traitValue == 0 && b.newRace == 0
                && b.meleeAttackChange == 0 && b.meleeAttackValueOptions == 0 && b.rangeAttackChange == 0
                && b.rangeAttackValueOptions == 0 && b.armourChange == 0 && b.armourValueOptions == 0
                && b.healthChange == 0 && b.healthValueOptions == 0 && b.costChange == 0 && b.costValueOptions == 0
                && b.randomValueChange == 0 && b.permanentBuff == 0 && b.doNotStack == 0 && b.markOfChaosType == 0
                && b.daemonHostType == 0 && b.mutationType == 0 && string.IsNullOrEmpty(b.effectName)
                && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0));
            if (allZero) return null;
            if (b.buffType != 1) return "buffType=" + b.buffType + "≠1（休眠白名单只收 addStats 固定值形状）";
            if (b.untilEndOfTurn != 0 || (b.untilPlayerTurnStart != 0 && b.untilPlayerTurnStart != 1) || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0)
                return "until* 时限位不在白名单（只容全 0 或仅 untilPlayerTurnStart=1）";
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.permanentBuff != 0 || b.doNotStack != 0)
                return "extrinsic/extrinsicVariable/permanentBuff/doNotStack/triggerEnchantAnim 非零";
            if (b.trait != 0 || b.traitValue != 0 || b.newRace != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0)
                return "trait/traitValue/newRace/markOfChaosType/daemonHostType/mutationType 非零";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0)
                return "属性 *ValueOptions 非零（动态值不归本 lane）";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "costChange/costValueOptions/randomValueChange 非零";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "effectName/effectText 非空";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "enchantment 引用非零";
            if (b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0) return "buffType=1 但四属性增量全 0";
            sp.HasDormantBuff = true;
            sp.DormantMelee = b.meleeAttackChange; sp.DormantRanged = b.rangeAttackChange; sp.DormantArmour = b.armourChange; sp.DormantHealth = b.healthChange;
            sp.DormantUntilPlayerTurnStart = b.untilPlayerTurnStart;
            return null;
        }

        /// <summary>v11 truth 单行逐格解码：ca10 固定正整数 Normal/vo0 · 兄弟载荷中性（休眠 buff 白名单入闸、summon 须中性）· 白名单目标形状 ta30/ta10 仅敌/ta110。返回 null=吻合。</summary>
        static string AtomFixedDamageRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomFixedDamageRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 10) return "chosenAbility=" + lg.chosenAbility + "≠10(doDamage)";
            if (lg.playersAffected != 0 || lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0)
                return "playersAffected/furtherMultiplier/chanceOfHappening/checkIfCasterInPlay 非 0（本 lane 只收缺省 0）";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非空（动态倍率不归本 lane）";
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) return "heal/handBuff/manaBuff 非中性（不在本 lane 白名单）";
            if (!PilotTruthSummonNeutral(lg.summon)) return "summon 非中性（本 lane 只容休眠的零引用占位，⛔ 不召唤）";
            var d = lg.damage;
            if (d == null || d.minDamage <= 0 || d.minDamage != d.maxDamage || d.damageType != 0 || d.valueOptions != 0) return "damage 不是固定正整数 Normal/vo0";
            var sp = new AtomFixedDamageRowSpec { Amount = d.minDamage };
            string bwhy = AtomFixedDamageDormantBuffTruthWhy(lg.buff, sp);
            if (bwhy != null) return "休眠 buff：" + bwhy;
            var c = lg.targetCriteria;
            if (c == null) return "targetCriteria 缺席";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0
                || c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0)
                return "夹带其它 include/exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "夹带 army/keyword/traits 筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0 || c.targetSelectMethod != 0) return "夹带 conditions/maxTargets 裁剪方式/selectMethod";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            if (c.maxTargets != 0 && c.maxTargets != 1) return "maxTargets=" + c.maxTargets + " 不在{0,1}";
            if (c.targetsAffected == 30)
            {
                // GetTargets.c:192-207：ta30 只把 targetCard 放入池即返回；以下镜像格只入 truth/runtime 一致性闸，⛔ 不筛不裁不掷。
                if (c.friendlyUnits != 0) return "ta30 夹带 friendlyUnits=" + c.friendlyUnits + "≠0";
                if (c.enemyUnits != 0 && c.enemyUnits != 1) return "ta30 镜像 enemyUnits=" + c.enemyUnits + " 不在{0,1}";
                if (c.includeHero != 0 && c.includeHero != 1) return "ta30 镜像 includeHero=" + c.includeHero + " 不在{0,1}";
                if (c.includeMinions != 0 && c.includeMinions != 1) return "ta30 镜像 includeMinions=" + c.includeMinions + " 不在{0,1}";
                if (c.includeRemnants != 0 && c.includeRemnants != 1) return "ta30 镜像 includeRemnants=" + c.includeRemnants + " 不在{0,1}";
                sp.Ta = 30; sp.EnemyUnits = c.enemyUnits; sp.IncludeHero = c.includeHero; sp.IncludeMinions = c.includeMinions; sp.IncludeRemnants = c.includeRemnants; sp.MaxTargets = c.maxTargets;
            }
            else if (c.targetsAffected == 110)
            {
                if (c.friendlyUnits != 0 || c.enemyUnits != 1 || c.includeHero != 1 || c.includeMinions != 1 || c.includeRemnants != 1 || c.maxTargets != 0)
                    return "ta110 不是仅敌方 hero+minions+remnants 全含且 maxTargets=0（enemy=" + c.enemyUnits + " h/m/r=" + c.includeHero + "/" + c.includeMinions + "/" + c.includeRemnants + " max=" + c.maxTargets + "）";
                sp.Ta = 110; sp.EnemyUnits = 1; sp.IncludeHero = 1; sp.IncludeMinions = 1; sp.IncludeRemnants = 1; sp.MaxTargets = 0;
            }
            else if (c.targetsAffected == 10)
            {
                if (c.friendlyUnits != 0 || c.enemyUnits != 1) return "ta10 不是仅敌方（friendlyUnits=" + c.friendlyUnits + " enemyUnits=" + c.enemyUnits + "）";
                if (c.maxTargets != 0) return "ta10 maxTargets=" + c.maxTargets + "≠0（本 lane 不裁不掷）";
                if ((c.includeHero != 0 && c.includeHero != 1) || (c.includeMinions != 0 && c.includeMinions != 1) || (c.includeRemnants != 0 && c.includeRemnants != 1))
                    return "ta10 include 旗标越界 hero=" + c.includeHero + " minions=" + c.includeMinions + " remnants=" + c.includeRemnants;
                if ((c.includeHero | c.includeMinions | c.includeRemnants) == 0) return "ta10 三种候选都不含";
                sp.Ta = 10; sp.EnemyUnits = 1; sp.IncludeHero = c.includeHero; sp.IncludeMinions = c.includeMinions; sp.IncludeRemnants = c.includeRemnants; sp.MaxTargets = 0;
            }
            else return "targetsAffected=" + c.targetsAffected + " 不在 v11 封闭形状{10,30,110}";
            sp.Shape = AtomFixedDamageShapeLabel(sp);
            spec = sp;
            return null;
        }

        /// <summary>v11 运行期 36 格投影：逐格等于 truth 行解码值（含 ta30 镜像格；普通卡 playerTurn=-1/0 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomFixedDamageRuntimeCriteriaOk(CardDef.CountSetSpec s, AtomFixedDamageRowSpec r)
        {
            if (s == null || r == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == r.Ta && s.FriendlyUnits == r.FriendlyUnits && s.EnemyUnits == r.EnemyUnits && s.IncludeHero == r.IncludeHero && s.IncludeMinions == r.IncludeMinions && s.IncludeRemnants == r.IncludeRemnants
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == r.MaxTargets && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v11 运行期休眠 buff 行逐格核对：只在 truth 确有休眠 buff 时调用；Ab/Lg/at=buffEffect、buffType1、四增量（含负）、untilPlayerTurnStart、全部旗标与 truth 相等。</summary>
        static bool AtomFixedDamageRuntimeBuffRowOk(CardDatabase.AbilityBuffSpec b, int expectedLg, AtomFixedDamageRowSpec r)
        {
            if (b == null || r == null || !r.HasDormantBuff) return false;
            if (b.Ab != 0 || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != 1 || b.MeleeAttackChange != r.DormantMelee || b.RangeAttackChange != r.DormantRanged || b.ArmourChange != r.DormantArmour || b.HealthChange != r.DormantHealth) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != r.DormantUntilPlayerTurnStart || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>v11 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomFixedDamageRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomFixedDamageRowSpec[] specs, AtomFixedDamageCanonEntry entry)
        {
            if (entry == null || specs == null || specs.Length < 1 || specs.Length > AtomFixedDamageMaxRows || entry.LogicCanons == null || specs.Length != entry.LogicCanons.Length) return "v11 内部事实表/规格不一致";
            int n = specs.Length;
            if (card.IsUnit || card.CardType != 20) return "v11 runtime 不是战术卡 type=" + card.Type + " cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != entry.Targeted) return "v11 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + entry.Targeted + " 不一致";
            var lgs = tc.abilities[0].logic;
            var all = card.TriggerAbilityIndices;
            if (all == null || all.Length != n) return "v11 runtime TriggerAbilityIndices 行数=" + (all == null ? "null" : all.Length.ToString()) + "≠" + n;
            var rows = card.TriggerAbilityRowsOf(0);
            if (rows == null || rows.Length != n) return "v11 runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠" + n;
            for (int i = 0; i < n; i++)
            {
                var rr = rows[i]; var ar = all[i];
                if (rr == null || rr.Ab != 0 || rr.Lg != i || rr.Trigger != 0 || rr.TriggerValue != 0 || rr.Ca != 10 || rr.Pa != 0)
                    return "v11 runtime trigger 行[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger0,TV0,Ca10,Pa0}";
                if (ar == null || ar.Ab != 0 || ar.Lg != i || ar.Trigger != 0 || ar.TriggerValue != 0 || ar.Ca != 10 || ar.Pa != 0)
                    return "v11 runtime trigger 索引[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger0,TV0,Ca10,Pa0}";
            }
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读；形状以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned) return "v11 runtime abilityTargetCriteria 未知（旧表）";
            for (int i = 0; i < n; i++)
                if (!AtomFixedDamageRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(0, i), specs[i]))
                    return "v11 runtime AbilityTargetCriteriaAt(0," + i + ") 与 truth 行" + i + " 形状(" + specs[i].Shape + ")不一致";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v11 runtime abilityBuffs 未知（null）";
            var seen = new bool[n];
            for (int k = 0; k < buffs.Count; k++)
            {
                var b = buffs[k];
                if (b == null) return "v11 runtime abilityBuffs 有空行";
                if (b.Lg < 0 || b.Lg >= n) return "v11 runtime abilityBuffs[" + k + "] 的 lg=" + b.Lg + " 越界";
                if (seen[b.Lg]) return "v11 runtime abilityBuffs lg=" + b.Lg + " 重复";
                if (!AtomFixedDamageRuntimeBuffRowOk(b, b.Lg, specs[b.Lg]))
                    return "v11 runtime abilityBuffs[" + k + "](lg=" + b.Lg + ") 与 truth 行" + b.Lg + " 休眠 buff 逐格不符";
                seen[b.Lg] = true;
            }
            for (int i = 0; i < n; i++)
            {
                if (specs[i].HasDormantBuff && !seen[i]) return "v11 runtime abilityBuffs 缺 truth 行" + i + " 的休眠 buff 投影";
                if (!specs[i].HasDormantBuff && seen[i]) return "v11 runtime abilityBuffs 行" + i + " 多出 truth 没有的 buff";
            }
            for (int i = 0; i < n; i++)
            {
                var lg = lgs[i];
                var d = card.AbilityDamageAt(0, i);
                if (d == null || d.Ab != 0 || d.Lg != i || d.Min != specs[i].Amount || d.Max != specs[i].Amount || d.Type != 0 || d.ValueOptions != 0)
                    return "v11 runtime abilityDamage(0," + i + ") 与 truth 行" + i + " 固定 " + specs[i].Amount + " 点不一致";
                if (card.AbilityHealAt(0, i) != null) return "v11 runtime abilityHeal(0," + i + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, i) != null) return "v11 runtime abilityMana(0," + i + ") 非空（truth 无能量载荷）";
                string swhy = AtomPosStatsDormantSummonWhy(card.AbilitySummonAt(0, i), lg.summon, i);
                if (swhy != null) return "v11 " + swhy;
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v11 runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v11 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v11 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v11 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v11 runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec cs;
            if (card.TryGetCondition(0, 0, "target", out cs)) return "v11 runtime unitConditions 有 (0,0,target) 行";
            return null;
        }

        /// <summary>v11 编译：事实表 canon 逐字命中 → ability 头/逐行逐格白名单 → 运行期投影。不认卡号分支；truth/canon 不符静默 false，仅运行期投影不符记 Drift。</summary>
        static bool TryCompileTacticFixedDamagePlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            if (tc.cardType != 20 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return false;
            var entry = AtomFixedDamageCanonOf(card.Id);
            if (entry == null) return false;                                   // 不在本波事实表：静默 false（零计数零 Drift），下方旧分流逐字不变
            if (tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null) return false;
            var ab = tc.abilities[0];
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 1 || lgs.Length > AtomFixedDamageMaxRows || lgs.Length != entry.LogicCanons.Length) return false;
            for (int i = 0; i < lgs.Length; i++) if (lgs[i] == null) return false;
            // ── ① 每卡真值事实表：canon.ability + 每行 canon.logic + targeted 逐字相等；不命中 ⇒ 静默 false（非本形状/truth 漂移，零计数零 Drift）──
            if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanon ?? "", StringComparison.Ordinal)) return false;
            for (int i = 0; i < lgs.Length; i++)
                if (!string.Equals(GtCanonLogic(lgs[i]) ?? "", entry.LogicCanons[i], StringComparison.Ordinal)) return false;
            if (tc.targeted != entry.Targeted) return false;
            // ── ② ability 头（canon 已锁；显式复核语义）──
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            // ── ③ 逐行参数化白名单解码 ──
            var specs = new AtomFixedDamageRowSpec[lgs.Length];
            for (int i = 0; i < lgs.Length; i++)
            {
                AtomFixedDamageRowSpec sp;
                if (AtomFixedDamageRowTruthWhy(lgs[i], out sp) != null || sp == null) return false;
                specs[i] = sp;
            }
            // ── ④ 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路（⛔ 不半执行）──
            string rwhy = AtomFixedDamageRuntimeProjectionWhy(card, tc, specs, entry);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            int n = specs.Length;
            var kinds = new string[n];
            var steps = new List<StructuredAtomStep>(n);
            for (int i = 0; i < n; i++)
            {
                var sp = specs[i]; var lg = lgs[i];
                StructuredDamageHealWave3Plan w3 = null;
                if (sp.Ta == 10)
                {
                    // ta10：复用波3 唯一目标解算器的只读视图（Logic=truth lg 供 TargetCriteriaEval.Matches；仅敌方 H/M/R 子集；maxTargets=0 不裁不掷）。
                    var row = new StructuredDamageHealWave3Row
                    {
                        CardId = card.Id, TriggerNumber = 0, Keyword = null, Ca = 10, Ta = 10,
                        Amount = sp.Amount, MaxAmount = sp.Amount, DamageType = 0, ValueOptions = 0,
                        FriendlyUnits = 0, EnemyUnits = 1, IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeRemnants = sp.IncludeRemnants,
                        ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                        KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = 0, ExcludeTrait = 0,
                    };
                    w3 = new StructuredDamageHealWave3Plan { Row = row, CardId = card.Id, TriggerNumber = 0, Ca = 10, Ta = 10, Keyword = null, TacticLane = true, Logic = lg };
                }
                kinds[i] = AtomFixedDamageName;
                steps.Add(new StructuredAtomStep { Kind = AtomFixedDamageName, LogicIndex = i, Ca = 10, Amount = sp.Amount, Logic = lg, Wave3 = w3, TargetShape = sp.Shape, FixedDamage = sp });
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = card.Name ?? tc.name, Atom = string.Join("+", kinds), Keyword = null, Lane = AtomLaneTacticFixedDamage,
                TriggerNumber = 0, OwnerCost = card.Cost, Amount = specs[0].Amount, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v11 逐步目标解算：ta30 点定 [chosen]（不筛不裁不掷）；ta10 波3 唯一解算器；ta110 v9 相邻原序解算。null=判不了（gap）。</summary>
        static List<UnitState> AtomFixedDamageResolveTargets(BattleContext ctx, int owner, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            var sp = st != null ? st.FixedDamage : null;
            if (st == null || sp == null) { gap = "step/规格为 null"; return null; }
            if (sp.Ta == 30)
            {
                // GetTargets.c:192-207：ta30 只把 targetCard 放进池（非 null 才放），不筛不裁不掷；enemy/include/maxTargets 镜像对 ta30 不参与。
                var one = new List<UnitState>(1);
                if (chosen != null) one.Add(chosen);
                return one;
            }
            if (sp.Ta == 10)
            {
                if (st.Wave3 == null) { gap = "ta10 缺 Wave3 只读视图"; return null; }
                var list = ResolveStructuredDamageHealWave3Targets(ctx, owner, null, chosen, st.Wave3);
                if (list == null) { gap = "ta10 波3 唯一解算器返回 null"; return null; }
                return list;
            }
            if (sp.Ta == 110)
            {
                var list = AtomTacticDamageRowsResolveAdjacent(ctx, owner, chosen, st, out gap);
                if (list == null && string.IsNullOrEmpty(gap)) gap = "ta110 相邻解算判不了";
                return list;
            }
            gap = "未知 Ta=" + sp.Ta;
            return null;
        }

        /// <summary>v11 执行体：按 truth 行序先在原盘面解齐全部目标表（判不了 ⇒ 计数前 false 整卡回落），再逐行对每个存活目标走唯一 Hurt；休眠 buff/summon 全程不施放；0 RNG。</summary>
        static bool TryExecuteStructuredAtomTacticFixedDamage(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Steps == null || plan.Lane != AtomLaneTacticFixedDamage) return false;
            int n = plan.Steps.Count;
            if (n < 1 || n > AtomFixedDamageMaxRows) return false;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.Kind != AtomFixedDamageName || st.Ca != 10 || st.LogicIndex != i || st.Amount <= 0 || st.Logic == null || st.FixedDamage == null || st.FixedDamage.Amount != st.Amount || string.IsNullOrEmpty(st.TargetShape)) return false;
                if (st.FixedDamage.Ta != 30 && st.FixedDamage.Ta != 10 && st.FixedDamage.Ta != 110) return false;
            }
            // ① 计数/Hurt 之前：按原版「各行先后各自 GetTargets 入队、之后才统一结算」的语义，在任何伤害之前按 truth 行序把全部目标表解出。
            //    任一行判不了（null）⇒ 整卡不认领、零计数、零状态改动、零原子日志之外仅一行判不了说明，回落旧路（⛔ 不半执行）。
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                string gap;
                var list = AtomFixedDamageResolveTargets(ctx, owner, chosen, st, out gap);
                if (list == null)
                {
                    ctx.Log("原子引擎[" + AtomFixedDamageName + "]·" + plan.CardId + "·step" + i + "：固定伤害行目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            // ② 全部目标表定格后才计数，并按 truth 行序逐行落伤害：每目标唯一 Hurt（与 v9 / RunStructuredDamageHealWave3Row 固定值支同参；actingCard=null、deathType=DeathTypeOfSource(ctx,0)、DamageKind.Spell）。
            //    行上的休眠 buff（正/负增量、untilPlayerTurnStart）与零引用 summon 占位在此处零引用：不施加、不召唤、不写 TempBuff。
            _atomKit.Inc("executions");
            int damageHits = 0;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                var targets = resolved[i];
                _atomKit.Inc("steps");
                string byD = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i;
                int stepHits = 0;
                string detail = "";
                for (int j = 0; j < targets.Count; j++)
                {
                    var t = targets[j];
                    if (t == null) continue;
                    if (!t.IsAlive)
                    {
                        if (detail.Length > 0) detail += "；";
                        detail += "#" + j + " " + (t.Name ?? "?") + " 已死/已离场略过";
                        continue;
                    }
                    int hp0 = t.Health, slot = MobEvent300Rules.SlotOf(ctx, t);
                    bool wasRemnant = t.IsRemnant;
                    Hurt(ctx, t, st.Amount, byD + "·伤害", actingCard: null, deathType: DeathTypeOfSource(ctx, 0), kind: DamageKind.Spell);
                    stepHits++;
                    if (detail.Length > 0) detail += "；";
                    detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (wasRemnant ? ",残骸" : "") + ") HP " + hp0 + "→" + t.Health + (t.IsAlive ? "" : " ☠");
                }
                damageHits += stepHits;
                if (stepHits > 0) _atomKit.Inc("applied", stepHits);
                ctx.Log(byD + "：组合步骤 " + i + "/" + n + " doDamage 固定 " + st.Amount + " 点（" + st.TargetShape + "；truth 行序 " + i + "，先行解齐目标表再按序 Hurt）⇒ 命中 " + stepHits + "/" + targets.Count + " 个目标" + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
            }
            fired = damageHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·tactic：按 truth logic 行序组合结算完成 " + n + " 步（damageHits=" + damageHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v11 只读自检门：是否命中定值普通伤害能力族 lane（独立 lane `tactic_body_fixed_damage`；不改旧 v1–v10 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsFixedDamageBodyForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneTacticFixedDamage;
        }

        /// <summary>v11 只读审计快照（仅供断言/诊断）：仅当卡命中 `tactic_body_fixed_damage` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v10 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomFixedDamageBodySnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneTacticFixedDamage) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        // ==========================================================================================
        //  会话498 · v12：部队关键词路正向属性增益参数化 lane `keyword_unit_positive_stats`
        //  适用：部队 cardType=0 · 恰 1 ability · trigger ∈ 既有 `_atomTriggerBindings`（本波事实表只用 301 Regiment / 670 Ambush）· 每行
        //    ca40 buffSelf（原版恒作用载体自己）或 ca30 buffOthers（自动选 ta10 友方池）· 载荷 buffType=1 正向固定 addStats（任意非空组合）
        //    · 时限 永久 或 untilEndOfTurn。不认卡号做执行；canon 只是每卡真值事实表。独立 lane：v1–v11 编译/执行/计数/快照逐字不动。
        //
        //  认领面（live truth + 机读 canon 固定事实表 + 逐格白名单 + 运行期投影；任一不符整卡不落到本 lane）：
        //    · truth：cardType=0 · hasActiveAbility/hasAlternativeAbility/targeted=0 · 恰 1 ability；ability canon/逐行 logic canon 须逐字等于事实表登记。
        //      trigger=事实表值且等于 `AtomTriggerBoundTo(kw)`（调用方由绑定表把 trigger→keyword）· abilityContext=事实表值∈{0 Play,40 InPlayOrDying,50 InPlayOrCementery} ·
        //      triggerValue/priority/randomAbilityChoice=0 · acting/target/multiCount criteria 全缺席。
        //    · 每行：chosenAbility∈{40 buffSelf,30 buffOthers} · playersAffected∈{0,10}（ca40 不读；ca30 亦只按目标表；只入闸与运行期投影，⛔ 不据此选人）·
        //      furtherMultiplier=0 · chanceOfHappening=0 · checkIfCasterInPlay=0 · multiplier 缺席 · damage 中性 · heal/handBuff/manaBuff 中性 · summon 中性 ·
        //      buff 恰为 AtomTimedAddStatsWhy 封闭形状：buffType=1、四增量全 ≥0 且至少一项 >0、四个属性 *ValueOptions=0、cost/random/trait/newRace=0、
        //      extrinsic/extrinsicVariable/triggerEnchantAnim/permanentBuff/doNotStack/markOfChaos/daemonHost/mutation=0、effectName/effectText 空、无附魔引用；
        //      时限仅 永久（五个 until* 全0 ⇒ expiry0）或 仅 untilEndOfTurn=1（expiry1）。⛔ PTS/Enemy/Following/NextAttack、负值、全0、动态VO、AddTrait、附魔一律拒。
        //    · 目标形状（truth targetCriteria 逐格；其余维度全 0/空）：
        //        ca40：仅 ta20 self（AtomOnlyTaWhy(c,20)）—— 原版 buffSelf 用 AbilityData.thisCard 建 AbilityData/AddEffect，目标恒为载体自己；
        //              truth 的 targetCriteria/playersAffected（GSC32 pa=10）不参与选谁；运行期 36 格与 trigger 行 Pa 仍逐格钉住 truth。
        //        ca30：仅 ta10 { friendlyUnits=1, enemyUnits=0, includeMinions=1, includeHero∈{0,1}, includeSelf∈{0,1}, includeRemnants=0, maxTargets=0, targetSelectMethod=0 }，
        //              其余筛选/条件/白名单全 0/空。复用 B02 波3 唯一解算器 ResolveStructuredDamageHealWave3Targets（carrier=本载体供 includeSelf；chosen=null；
        //              TargetCriteriaEval.Matches 判 friendly/includeHero/includeMinions/includeSelf；池序 PlayOrder；maxTargets0 不裁不掷）。
        //              AM37 truth = includeHero=1 includeMinions=1 includeSelf=1 ⇒ 己方督军 + 全部在场存活非残骸友方部队 + 载体自己；敌方/残骸/已死不含。
        //    · 运行期投影（只读 CardDef/CardDatabase；任一不符 ⇒ _atomKit.Drift + 整卡回落旧路，⛔ 不半执行）：非英雄部队 IsUnit && CardType=0 && Targeted=0 ·
        //      TriggerAbilityRowsOf(trigger) 与 TriggerAbilityIndices 都恰 n 行且逐行 {Ab0,Lg=i,Trigger=事实表,TriggerValue0,Ca=truth.Ca,Pa=truth.playersAffected} ·
        //      AbilityTargetCriteriaVersioned 且 AbilityTargetCriteriaAt(0,i) 36 格逐格等于 truth 形状（normal 卡 playerTurn=-1/0 哨兵容许）·
        //      AbilityBuffsOf 恰 n 行按 Lg 一一对应且每行过 AtomRuntimeTimedAddStatsRowOk（类型/四增量/五个 until*/全部旗标/附魔）·
        //      AbilityDamageAt 每行全零中性占位 · AbilityHealAt/AbilityManaBuffAt null 且无 sole · AbilitySummonAt 全零中性占位 ·
        //      acting/level criteria 列已知为空 · ConditionsVersioned 且 card.Conditions 为空且无 (0,i,"target") 行。
        //  原版证据（本轮实读 / 既有锚点）：
        //    · AbilityLogic__PlayAbility.c:1308-1380 可读 AbilityLogic.cs:649-700（GhIDra iVar8==0x28 ca40 buffSelf 本轮实读 1300–1405）：新建 AbilityData 复制 thisCard，
        //      GetNewInstanceOfThisEffect(logic.buffEffect) → targetCard=thisCard、enchantingCard=thisCard、originalIsPlayer=thisCard.isPlayer → AdjustCardEffect → AddEffect(thisCard,…)；
        //      分支不读 logic.playersAffected/targetCriteria ⇒ buffSelf 恒作用载体自己（ta20 self 为真值形状；GSC32 pa10 是休眠镜像）。fold = local_178 × possibleTargets.Count(=[thisCard]→1) =1，fm0。
        //    · AbilityLogic__PlayAbility.c:1179-1224 / AbilityLogic__AdjustCardEffect.c:17-59（v10 已实读并沿用）：ca30/31 遍历 possibleTargets，每目标 AdjustCardEffect → AddEffect 一次；
        //      logic.buff(+0x50) 的 buffType1 属性增量按固定值 fold1；不读 damage/heal/summon/playersAffected。untilEndOfTurn 位由既有 CardScript.AddEffect/TempBuff 到期链承载。
        //    · AbilityLogic__GetTargets.c:972-989（v5/v10 已实读并沿用）：ta10 按 thisCard.isPlayer 建本方池 GetUnitsInPlayList(includeHero,includeMinions,…,includeSelf) → CheckIfMeetsCriteria；
        //      includeHero/includeMinions 卡种白名单 + includeSelf 自指 + friendlyUnits 阵营闸由唯一 TargetCriteriaEval.Matches 复刻（本轮重读 TargetCriteriaEval.cs:93-330 核实）。
        //    · 触发点：Regiment(301) ← EffectResolver.FireMobOrRegimentOnSameSide（同侧非攻击者 Regiment 接收者，FireTriggerAt(kw="regiment")）；Ambush(670) ← 卡主自己回合 DeclareAttack 翻开/挨打揭示时 FireTriggerAt(kw="ambush")（v8/GSC69 既有实读）。
        //      关键词入口沿用既有 RuleCore.FireTriggerAt structuredPilotOwned → StructuredAbilityPilot.ExecuteStructuredPilotKeyword → TryExecuteStructuredAtomKeyword。
        //    · ctx 白名单 {0,40,50}：40 为既有 v3/v5/v8；0 见 v8 GSC69；50=InPlayOrCementery 见 v10 实读 AbilityContext.cs 与 CardAbility.ThisCardPlayed 不调 IsRightContext；
        //      关键词接收者都来自在场棋盘 sweep（EffectResolver.FireMobOrRegimentOnSameSide / 伏击揭示），在场即满足 40/50 的在场条件。本波事实表实际只用 50(AM14) 与 40(AM37/GSC32)。
        //  落状态（全部复用既有唯一原语；⛔ 不新造存储/到期器/第二套统计/RNG；0 摇）：
        //    · 永久 AddStats：ScbApplyAddStats(ctx,target,StructuredStatCostBuffRow,fold:1,by)（StructuredAbility_StatCostBuff.cs:372）。
        //    · untilEndOfTurn AddStats：TsbApplyAddStats(ctx,target,StructuredTimedStatBuffRow,owner,castToken,by)（StructuredAbility_TimedStatBuff.cs:375）——
        //      每次触发一个来源令牌 `atomv12:CARD#seq`（同 v7/v10 口径；仅 armour 同源合并标签用）；ranged 等走既有 TempBuff ranged=Δ·stat Owner=TargetOwner=owner UntilMyNextTurn=false，既有 EndTurn 清理链回合末撤。
        //    · ca40 buffSelf：目标表恒 [carrier]（无视 chosen/truth 休眠 pa）；ca30：先用波3唯一解算器按 truth 行序解齐全部行目标表（null ⇒ 计数前 false 整卡回落；空表合法）。
        //      行内所有目标共享同一现状快照？否——逐目标同步施加、逐个读 before→after；本波三卡各 1 行。
        //  Synapse：沿用 v1–v5/v8 关键词部队路口径——ca40 只作用于载体自身、ca30 为触发式自动群体增益、无玩家 chosen / 无战术复读，不做 v10 战术路 Synapse 让路；本波三卡均无 Synapse。
        //  计数（原 _atomKit=B492ATOM，不新增名字）：executions 每卡 1 · steps 每行 1 · buffed 每行每目标成功调用原语 +1 · declined 仅整卡合计 0 ·
        //    applied/stunned 恒 0 · drift 仅运行期投影不符（truth/canon 不符静默 false 不算 drift）。fired = buffHits。0 RNG。
        //  日志：by=`原子引擎[AddStats]·CARD·keyword·stepN`；行文 `组合步骤 i/n ca40 buffSelf|ca30 buffOthers（shape · 到期 addStats 固定值 fold=1）melee+… ⇒ 生效 h/N 个目标：…；计数[…]`；
        //    汇总 `原子引擎[AddStats]·CARD·keyword：按 truth logic 行序组合结算完成 n 步（buffHits=H）；计数[…]`（格式同 v10，附关键词作 lane 标识）。
        //  版本化只读审计：通用 StructuredAtomSnapshotForTest 对新 lane 返回空；v6–v11 专属面不看新 lane；新增
        //    StructuredAtomOwnsKeywordUnitPositiveStatsForTest / StructuredAtomKeywordUnitPositiveStatsSnapshotForTest。
        // ==========================================================================================

        /// <summary>v12 单行规格（只读；执行按真值字段）。Buff 复用 v7 AtomBuffOnlyRowSpec 承载四增量/到期；其余为 truth 逐格。</summary>
        sealed class AtomKwPosRowSpec
        {
            public string Shape;
            public int Ca, PlayersAffected, Expiry;
            public AtomBuffOnlyRowSpec Buff = new AtomBuffOnlyRowSpec();
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants, IncludeSelf;
        }

        /// <summary>v12 每卡真值事实表一行（wf_rulecard 机读 canon 原样登记：ability canon + 逐行 logic canon + trigger/context）。</summary>
        sealed class AtomKwPosCanonEntry
        {
            public string CardId, Name, AbilityCanon;
            public int Trigger, AbilityContext;
            public string[] LogicCanons;
        }

        /// <summary>v12 固定事实表（wf_rulecard.py show 机读 canon；ordinal 卡号序 AM14/AM37/GSC32；⛔ 不手改字面量、不写执行分支，执行体对三卡同一套）。</summary>
        static readonly AtomKwPosCanonEntry[] _atomKwPosCanons =
        {
            new AtomKwPosCanonEntry
            {   // AM14 Autocannon Squad · 可见部队 · tr301 Regiment ctx50 · ca40 buffSelf ta20 self · 永久 ranged+1
                CardId = "AM14", Name = "Autocannon Squad", Trigger = 301, AbilityContext = 50, AbilityCanon = "abilityContext=50;trigger=301",
                LogicCanons = new[]
                {
                    "buff=buffType=1;rangeAttackChange=1;chosenAbility=40;targetCriteria=targetsAffected=20",
                },
            },
            new AtomKwPosCanonEntry
            {   // AM37 Rogal Dorn Tank · 可见部队 · tr301 Regiment ctx40 · ca30 buffOthers ta10 friendly hero+minions+self · untilEndOfTurn ranged+1
                CardId = "AM37", Name = "Rogal Dorn Tank", Trigger = 301, AbilityContext = 40, AbilityCanon = "abilityContext=40;trigger=301",
                LogicCanons = new[]
                {
                    "buff=buffType=1;rangeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;includeSelf=1;targetsAffected=10",
                },
            },
            new AtomKwPosCanonEntry
            {   // GSC32 Abominant · 可见部队 · tr670 Ambush ctx40 · ca40 buffSelf ta20 self · playersAffected=10 休眠镜像 · 永久 armour+1
                CardId = "GSC32", Name = "Abominant", Trigger = 670, AbilityContext = 40, AbilityCanon = "abilityContext=40;trigger=670",
                LogicCanons = new[]
                {
                    "buff=armourChange=1;buffType=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
                },
            },
        };

        static AtomKwPosCanonEntry AtomKwPosCanonOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomKwPosCanons.Length; i++)
                if (string.Equals(_atomKwPosCanons[i].CardId, id, StringComparison.Ordinal)) return _atomKwPosCanons[i];
            return null;
        }

        /// <summary>v12 ca30 目标形状解码（truth criteria 逐格白名单）：ta10 friendlyUnits=1 includeMinions=1 includeHero/includeSelf∈{0,1} includeRemnants=0；其余全 0/空。返回 null=吻合。</summary>
        static string AtomKwPosDecodeFriendlyCriteria(CardAbilitiesTruth.CriteriaDto c, AtomKwPosRowSpec sp)
        {
            if (c == null) return "targetCriteria 缺席";
            if (sp == null) return "内部 spec 为空";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0)
                return "夹带 includeSpells/Whispers/Weapons/HeroParts";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "夹带 exclude* 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "夹带 army/keyword/traits 筛选";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "夹带 conditionsFilter/excludeCondition";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            if (c.targetsAffected != 10) return "ca30 目标形状只收 ta10 friendly（targetsAffected=" + c.targetsAffected + "）";
            if (c.friendlyUnits != 1 || c.enemyUnits != 0) return "不是仅己方 friendlyUnits/enemyUnits=" + c.friendlyUnits + "/" + c.enemyUnits;
            if (c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "≠1（本 lane ca30 只收含友方非残骸部队的 ta10 池）";
            if (c.includeHero != 0 && c.includeHero != 1) return "includeHero=" + c.includeHero + " 不在{0,1}";
            if (c.includeSelf != 0 && c.includeSelf != 1) return "includeSelf=" + c.includeSelf + " 不在{0,1}";
            if (c.includeRemnants != 0) return "includeRemnants=" + c.includeRemnants + "≠0（本 lane ta10 目标形状不含残骸）";
            if (c.maxTargets != 0) return "maxTargets=" + c.maxTargets + "≠0（本 lane 不裁不掷）";
            sp.Ta = 10; sp.FriendlyUnits = 1; sp.EnemyUnits = 0; sp.IncludeHero = c.includeHero; sp.IncludeMinions = 1; sp.IncludeRemnants = 0; sp.IncludeSelf = c.includeSelf;
            sp.Shape = "ta10_friendly_minions" + (c.includeHero != 0 ? "_hero" : "") + (c.includeSelf != 0 ? "_self" : "");
            return null;
        }

        /// <summary>v12 truth 单行逐格解码：ca40 buffSelf ta20 self 或 ca30 buffOthers ta10 友军含自己 · bt1 正向固定 AddStats 永久/EOT · 其余载荷中性。返回 null=吻合。</summary>
        static string AtomKwPosRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomKwPosRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            int ca = lg.chosenAbility;
            if (ca != 40 && ca != 30) return "chosenAbility=" + ca + " 不在{40 buffSelf,30 buffOthers}";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + " 不在{0缺省,10 Self}（休眠格；20 Enemy 不受理）";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席（动态倍率不归本 lane）";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性（truth 残值/注入；本 lane 不结算伤害）";
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) return "heal/handBuff/manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性（本 lane 不召唤）";
            int m, r, a, h, exp;
            string bwhy = AtomTimedAddStatsWhy(lg.buff, out m, out r, out a, out h, out exp);
            if (bwhy != null) return "AddStats：" + bwhy;
            if (exp != AtomTimedExpiryPermanent && exp != AtomTimedExpiryEndOfTurn) return "到期不是永久/untilEndOfTurn（expiry=" + exp + "；PTS 不在 v12 白名单）";
            var sp = new AtomKwPosRowSpec { Ca = ca, PlayersAffected = lg.playersAffected, Expiry = exp };
            if (ca == 40)
            {
                string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20);
                if (cwhy != null) return "ca40 buffSelf criteria：" + cwhy;
                sp.Ta = 20; sp.FriendlyUnits = 0; sp.EnemyUnits = 0; sp.IncludeHero = 0; sp.IncludeMinions = 0; sp.IncludeRemnants = 0; sp.IncludeSelf = 0;
                sp.Shape = AtomKwPosShapeSelfTa20;
            }
            else
            {
                string cwhy = AtomKwPosDecodeFriendlyCriteria(lg.targetCriteria, sp);
                if (cwhy != null) return "ca30 buffOthers criteria：" + cwhy;
            }
            sp.Buff.Kind = AtomAddStatsName; sp.Buff.Shape = sp.Shape; sp.Buff.Melee = m; sp.Buff.Ranged = r; sp.Buff.Armour = a; sp.Buff.Health = h; sp.Buff.Expiry = exp;
            spec = sp;
            return null;
        }

        /// <summary>v12 运行期 ta10 friendly 36 格投影：逐格等于 truth 行解码值（normal 卡 playerTurn=-1/0 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomKwPosRuntimeCriteriaFriendlyOk(CardDef.CountSetSpec s, AtomKwPosRowSpec r)
        {
            if (s == null || r == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == 10 && s.FriendlyUnits == 1 && s.EnemyUnits == 0 && s.IncludeHero == r.IncludeHero && s.IncludeMinions == 1 && s.IncludeRemnants == 0 && s.IncludeSelf == r.IncludeSelf
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v12 运行期投影闸（只读 CardDef/CardDatabase）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomKwPosRuntimeProjectionWhy(CardDef card, AtomKwPosCanonEntry entry, AtomKwPosRowSpec[] specs)
        {
            if (entry == null || specs == null || specs.Length < 1 || specs.Length > AtomKwPosMaxRows || entry.LogicCanons == null || specs.Length != entry.LogicCanons.Length) return "v12 内部事实表/规格不一致";
            int n = specs.Length;
            if (!card.IsUnit || card.CardType != 0) return "v12 runtime 不是部队 cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != 0) return "v12 runtime Targeted=" + card.Targeted + "≠0";
            var rows = card.TriggerAbilityRowsOf(entry.Trigger);
            if (rows == null || rows.Length != n) return "v12 runtime TriggerAbilityRowsOf(" + entry.Trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠" + n;
            var all = card.TriggerAbilityIndices;
            if (all == null || all.Length != n) return "v12 runtime TriggerAbilityIndices 行数=" + (all == null ? "null" : all.Length.ToString()) + "≠" + n;
            for (int i = 0; i < n; i++)
            {
                var sp = specs[i];
                if (sp == null || sp.Buff == null) return "v12 内部行规格为空";
                var rr = rows[i]; var ar = all[i];
                if (rr == null || rr.Ab != 0 || rr.Lg != i || rr.Trigger != entry.Trigger || rr.TriggerValue != 0 || rr.Ca != sp.Ca || rr.Pa != sp.PlayersAffected)
                    return "v12 runtime trigger 行[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger" + entry.Trigger + ",TV0,Ca" + sp.Ca + ",Pa" + sp.PlayersAffected + "}";
                if (ar == null || ar.Ab != 0 || ar.Lg != i || ar.Trigger != entry.Trigger || ar.TriggerValue != 0 || ar.Ca != sp.Ca || ar.Pa != sp.PlayersAffected)
                    return "v12 runtime trigger 索引[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger" + entry.Trigger + ",TV0,Ca" + sp.Ca + ",Pa" + sp.PlayersAffected + "}";
            }
            // 普通卡运行期 Ta/Fm/Mult 恒 -1 哨兵（坑15）：⛔ 不读作语义；形状以 truth（已核）+ 下面 36 格投影为准。
            if (!card.AbilityTargetCriteriaVersioned) return "v12 runtime abilityTargetCriteria 未知（旧表）";
            for (int i = 0; i < n; i++)
            {
                var sp = specs[i]; var cs = card.AbilityTargetCriteriaAt(0, i);
                if (sp.Ca == 40) { if (sp.Ta != 20 || !AtomUnitAddTraitRuntimeCriteriaSelfOk(cs)) return "v12 runtime AbilityTargetCriteriaAt(0," + i + ") 不是 truth ca40 ta20 self 投影"; }
                else if (sp.Ca == 30) { if (!AtomKwPosRuntimeCriteriaFriendlyOk(cs, sp)) return "v12 runtime AbilityTargetCriteriaAt(0," + i + ") 与 truth ca30 行" + i + " 形状(" + sp.Shape + ")不一致"; }
                else return "v12 runtime Ca 不在{30,40}";
            }
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != n) return "v12 runtime abilityBuffs 行数=" + (buffs == null ? "null" : buffs.Count.ToString()) + "≠" + n + "（truth " + n + " 行各一 AddStats）";
            var seen = new bool[n];
            for (int k = 0; k < buffs.Count; k++)
            {
                var b = buffs[k];
                if (b == null) return "v12 runtime abilityBuffs 有空行";
                if (b.Lg < 0 || b.Lg >= n) return "v12 runtime abilityBuffs[" + k + "] 的 lg=" + b.Lg + " 越界";
                if (seen[b.Lg]) return "v12 runtime abilityBuffs lg=" + b.Lg + " 重复";
                if (!AtomRuntimeTimedAddStatsRowOk(b, b.Lg, specs[b.Lg].Buff)) return "v12 runtime abilityBuffs[" + k + "](lg=" + b.Lg + ") 与 truth 行" + b.Lg + " 正向 addStats/到期逐格不符";
                seen[b.Lg] = true;
            }
            for (int i = 0; i < n; i++) if (!seen[i]) return "v12 runtime abilityBuffs 缺 truth 行" + i;
            for (int i = 0; i < n; i++)
            {
                var d = card.AbilityDamageAt(0, i);
                if (d == null || d.Ab != 0 || d.Lg != i || d.Min != 0 || d.Max != 0 || d.ValueOptions != 0 || d.Type != 0) return "v12 runtime abilityDamage(0," + i + ") 非全零中性占位";
                if (card.AbilityHealAt(0, i) != null) return "v12 runtime abilityHeal(0," + i + ") 非空（truth 无治疗载荷）";
                if (card.AbilityManaBuffAt(0, i) != null) return "v12 runtime abilityMana(0," + i + ") 非空（truth 无能量载荷）";
                if (!AtomBuffOthersRuntimeSummonNeutral(card.AbilitySummonAt(0, i), i)) return "v12 runtime abilitySummon(0," + i + ") 不是全零中性占位";
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v12 runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v12 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v12 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v12 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v12 runtime unitConditions 非空/未知（truth 外层无此列；隐藏卡陷阱）";
            CardDef.ConditionSpec csDrop;
            for (int i = 0; i < n; i++) if (card.TryGetCondition(0, i, "target", out csDrop)) return "v12 runtime unitConditions 有 (0," + i + ",target) 行";
            return null;
        }

        static StructuredStatCostBuffRow AtomKwPosAddStatsRow(CardDef card, AtomKwPosCanonEntry entry, string keyword, AtomKwPosRowSpec sp)
        {
            return new StructuredStatCostBuffRow
            {
                CardId = card.Id, TriggerNumber = entry.Trigger, Keyword = keyword, Ca = sp.Ca, Pa = sp.PlayersAffected,
                Melee = sp.Buff.Melee, Ranged = sp.Buff.Ranged, Armour = sp.Buff.Armour, Health = sp.Buff.Health,
                Ta = sp.Ta, FriendlyUnits = sp.FriendlyUnits, EnemyUnits = 0, IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeSelf = sp.IncludeSelf,
                KeywordFilter = 0, TraitsFilter = 0,
            };
        }

        static StructuredTimedStatBuffRow AtomKwPosTimedRow(CardDef card, string display, AtomKwPosCanonEntry entry, string keyword, AtomKwPosRowSpec sp)
        {
            return new StructuredTimedStatBuffRow
            {
                CardId = card.Id, Name = display, Tactic = false, Keyword = keyword, TriggerNumber = entry.Trigger, Ca = sp.Ca, Pa = sp.PlayersAffected,
                Melee = sp.Buff.Melee, Ranged = sp.Buff.Ranged, Armour = sp.Buff.Armour, Health = sp.Buff.Health,
                Expiry = sp.Expiry == AtomTimedExpiryEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart,
                Ta = sp.Ta, FriendlyUnits = sp.FriendlyUnits, EnemyUnits = 0, IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeSelf = sp.IncludeSelf,
                KeywordFilter = 0, TraitsFilter = 0,
            };
        }

        /// <summary>v12 编译：事实表 canon/trigger/context 逐字命中 → ability/逐行逐格白名单 → 运行期投影。不认卡号分支；truth/canon 不符静默 false，仅运行期投影不符记 Drift。</summary>
        static bool TryCompileUnitKeywordPositiveStatsPlan(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.AbilityDto ab, string kw, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null || ab == null || kw == null) return false;
            if (tc.cardType != 0 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) return false;
            var entry = AtomKwPosCanonOf(card.Id);
            if (entry == null) return false;                                   // 不在本波事实表：静默 false（零计数零 Drift），下方旧分流逐字不变
            var lgs = ab.logic;
            if (lgs == null || lgs.Length < 1 || lgs.Length > AtomKwPosMaxRows || lgs.Length != entry.LogicCanons.Length) return false;
            for (int i = 0; i < lgs.Length; i++) if (lgs[i] == null) return false;
            // ── ① 事实表：绑定关键字→触发号一致；ability canon + 每行 logic canon 逐字相等；不命中 ⇒ 静默 false ──
            if (AtomTriggerBoundTo(kw) != entry.Trigger) return false;
            if (ab.trigger != entry.Trigger) return false;
            if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanon ?? "", StringComparison.Ordinal)) return false;
            for (int i = 0; i < lgs.Length; i++)
                if (!string.Equals(GtCanonLogic(lgs[i]) ?? "", entry.LogicCanons[i], StringComparison.Ordinal)) return false;
            // ── ② ability 头（canon 已锁；显式复核语义）──
            if (ab.abilityContext != entry.AbilityContext) return false;
            if (ab.abilityContext != 0 && ab.abilityContext != 40 && ab.abilityContext != 50) return false;
            if (ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            // ── ③ 逐行参数化白名单解码 ──
            var specs = new AtomKwPosRowSpec[lgs.Length];
            for (int i = 0; i < lgs.Length; i++)
            {
                AtomKwPosRowSpec sp;
                if (AtomKwPosRowTruthWhy(lgs[i], out sp) != null || sp == null) return false;
                specs[i] = sp;
            }
            // ── ④ 运行期投影闸：任一不符 ⇒ Drift 记账 + 整卡回落旧路（⛔ 不半执行）──
            string rwhy = AtomKwPosRuntimeProjectionWhy(card, entry, specs);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            int n = specs.Length;
            var kinds = new string[n];
            var steps = new List<StructuredAtomStep>(n);
            for (int i = 0; i < n; i++)
            {
                var sp = specs[i]; var lg = lgs[i];
                StructuredDamageHealWave3Plan w3 = null;
                if (sp.Ca == 30)
                {
                    // ca30 buffOthers ta10 友方：复用波3 唯一解算器的只读视图（carrier=本载体供 includeSelf；maxTargets=0 不裁不掷）。
                    var row = new StructuredDamageHealWave3Row
                    {
                        CardId = card.Id, TriggerNumber = entry.Trigger, Keyword = kw, Ca = 30, Ta = 10,
                        Amount = 0, MaxAmount = 0, DamageType = 0, ValueOptions = 0,
                        FriendlyUnits = 1, EnemyUnits = 0, IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeRemnants = 0,
                        ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = 0, TargetSelectMethod = 0,
                        KeywordFilter = 0, ExcludeRace = 0, TraitsFilter = 0, ExcludeTrait = 0,
                    };
                    w3 = new StructuredDamageHealWave3Plan { Row = row, CardId = card.Id, TriggerNumber = entry.Trigger, Ca = 30, Ta = 10, Keyword = kw, TacticLane = false, Logic = lg };
                }
                var addRow = AtomKwPosAddStatsRow(card, entry, kw, sp);
                var trow = sp.Expiry == AtomTimedExpiryPermanent ? null : AtomKwPosTimedRow(card, display, entry, kw, sp);
                kinds[i] = AtomAddStatsName;
                steps.Add(new StructuredAtomStep
                {
                    Kind = AtomAddStatsName, LogicIndex = i, Ca = sp.Ca, Amount = 0, Logic = lg, Wave3 = w3, AddStats = addRow, TimedStats = trow,
                    TargetShape = sp.Shape, Expiry = sp.Expiry, KwPos = sp,
                });
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = string.Join("+", kinds), Keyword = kw, Lane = AtomLaneKeywordUnitPositiveStats,
                TriggerNumber = entry.Trigger, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v12 每次触发的来源身份序号（仅作 TsbApplyAddStats 的 Src 标签；不参与规则计数/RNG）。</summary>
        static int _atomKeywordPosSourceSeq;

        /// <summary>v12 执行体（关键词路）：① 计数前按 truth 行序解齐目标表（ca40→[carrier]；ca30→波3唯一解算器，判不了整卡 false 零计数零状态）；② 逐行逐目标调既有 ScbApplyAddStats(永久,fold1) 或 TsbApplyAddStats(EOT,来源令牌)；0 RNG。</summary>
        static bool TryExecuteStructuredAtomUnitPositiveStatsKeyword(BattleContext ctx, int owner, UnitState carrier, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null || plan == null || plan.Steps == null || plan.Lane != AtomLaneKeywordUnitPositiveStats) return false;
            int n = plan.Steps.Count;
            if (n < 1 || n > AtomKwPosMaxRows) return false;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i]; var sp = st != null ? st.KwPos : null;
                if (st == null || sp == null || st.Kind != AtomAddStatsName || st.LogicIndex != i || st.Logic == null || st.Amount != 0 || st.AddStats == null || sp.Buff == null || string.IsNullOrEmpty(st.TargetShape)) return false;
                if (st.TargetShape != sp.Shape || st.Ca != sp.Ca) return false;
                if (sp.Ca == 40) { if (sp.Ta != 20 || st.Wave3 != null || st.TargetShape != AtomKwPosShapeSelfTa20) return false; }
                else if (sp.Ca == 30) { if (sp.Ta != 10 || st.Wave3 == null) return false; }
                else return false;
                if (sp.Expiry == AtomTimedExpiryPermanent) { if (st.TimedStats != null) return false; }
                else if (sp.Expiry == AtomTimedExpiryEndOfTurn) { if (st.TimedStats == null || st.TimedStats.Expiry != TtbUntilEndOfTurn) return false; }
                else return false;
                var w = st.AddStats; var b = sp.Buff;
                if (w.Melee != b.Melee || w.Ranged != b.Ranged || w.Armour != b.Armour || w.Health != b.Health || w.Ca != sp.Ca || w.Ta != sp.Ta || w.Pa != sp.PlayersAffected) return false;
            }
            // ① 计数与施加之前，按 truth 行序解齐全部目标表。判不了（null）⇒ 零计数零状态 false（⛔ 不半执行）；空表合法。
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i]; var sp = st.KwPos;
                List<UnitState> list;
                if (sp.Ca == 40)
                {
                    // ca40 buffSelf：原版以 thisCard 为目标（AbilityLogic.cs:649-700 / PlayAbility.c:1308-1380），不看 chosen/targetCriteria/playersAffected。
                    list = new List<UnitState>(1) { carrier };
                }
                else
                {
                    list = ResolveStructuredDamageHealWave3Targets(ctx, owner, carrier, null, st.Wave3);
                    if (list == null)
                    {
                        ctx.Log("原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·" + plan.Keyword + "·step" + i + "：ca30 buffOthers 目标解算判不了（波3 唯一解算器返回 null）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                        return false;
                    }
                }
                resolved[i] = list;
            }
            // ② 全部目标表定格后才计数并按 truth 行序施加。
            _atomKit.Inc("executions");
            int buffHits = 0;
            string castToken = "atomv12:" + plan.CardId + "#" + (++_atomKeywordPosSourceSeq);
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i]; var sp = st.KwPos; var targets = resolved[i];
                _atomKit.Inc("steps");
                var w = st.AddStats;
                bool timed = sp.Expiry != AtomTimedExpiryPermanent;
                bool selfBuff = sp.Ca == 40;
                string by = "原子引擎[" + AtomAddStatsName + "]·" + plan.CardId + "·" + plan.Keyword + "·step" + i;
                int stepHits = 0; bool anyTarget = false; string detail = "";
                for (int j = 0; j < targets.Count; j++)
                {
                    var t = targets[j];
                    if (t == null) continue;
                    anyTarget = true;
                    int atk0 = t.Attack, rng0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, mhp0 = t.MaxHealth;
                    int tb0 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    bool ok = timed ? TsbApplyAddStats(ctx, t, st.TimedStats, owner, castToken, by) : ScbApplyAddStats(ctx, t, w, 1, by);
                    int tb1 = t.TempBuffs != null ? t.TempBuffs.Count : -1;
                    if (ok) { stepHits++; buffHits++; _atomKit.Inc("buffed"); }
                    int slot = MobEvent300Rules.SlotOf(ctx, t);
                    if (detail.Length > 0) detail += "；";
                    detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (ReferenceEquals(t, carrier) ? ",自己" : "") + (t.IsRemnant ? ",残骸" : "") + (t.IsAlive ? "" : ",已死") + ") "
                        + "Attack " + atk0 + "→" + t.Attack + " RangedAttack " + rng0 + "→" + t.RangedAttack
                        + " Armour " + arm0 + "→" + t.Armor + " Health " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth
                        + (timed ? " TempBuffs " + tb0 + "→" + tb1 : "")
                        + (ok ? " ✓" : " ✗未生效");
                }
                ctx.Log(by + "：组合步骤 " + i + "/" + n + (selfBuff ? " ca40 buffSelf" : " ca30 buffOthers") + "（" + st.TargetShape + " · " + AtomPosStatsExpiryLabel(sp.Expiry) + " addStats 固定值 fold=1）melee+" + w.Melee + " ranged+" + w.Ranged + " armour+" + w.Armour + " health+" + w.Health
                    + " ⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标" + (anyTarget ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
            }
            fired = buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·" + plan.Keyword + "：按 truth logic 行序组合结算完成 " + n + " 步（buffHits=" + buffHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v12 只读自检门：是否命中部队关键词路正向属性增益参数化 lane（独立 lane `keyword_unit_positive_stats`；不改旧 v1–v11 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsKeywordUnitPositiveStatsForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneKeywordUnitPositiveStats;
        }

        /// <summary>v12 只读审计快照（仅供断言/诊断）：仅当卡命中 `keyword_unit_positive_stats` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v11 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneKeywordUnitPositiveStats) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }
        // ==========================================================================================
        //  会话499 · v13：普通正文「单步 AddTrait（TbApplyTrait）」参数化 lane `body_single_addtrait`
        //  适用：ca30 buffOthers · buffType=3 addTrait · 每行恰一步 AddTrait（无 AddStats/伤害/治疗/召唤/抽牌混合）。
        //    A. 战术正文：cardType=20 · trigger0 ThisCardPlayed · targeted 与事实表一致 · 恰 1 ability（ab0）· 1..3 行；
        //    B. 部队 Rally：cardType=0 · truth 相关 ability trigger=0（原版 ThisCardPlayed；卡面 Rally）· 关键词 "rally" 发射点
        //       = 从手牌打出的该单位自己（原版 `BattleManager._ResolvePlayCardFromHand_d__447__MoveNext.c:1081` → `CardScript__ResolveCardPlayed` →
        //       `RawCardScript__OnCardPlayedWithTarget`：thisCard==cardPlayed ⇒ TriggerAbilities(ThisCardPlayed=0, manager, thisCard=this, cardPlayed, targetCard)）；
        //       carrier = 打出的单位自身（ta100 相邻锚点 = thisCard）、chosen = 玩家点定目标（Rally targeted 卡）；与 A 的区别只是载体/发射口，不另造规则。
        //  不认卡号做执行；`_atomSingleAddTraitFacts` 只是每卡机读 canon 事实表（canon 原样登记，逐字比对）；执行体对全表同一套。
        //  ⛔ 独立 lane：v1–v12 的编译分支/谓词/执行体/日志/计数/快照面逐字不动；本 lane 只在通用 StructuredAtomSnapshotForTest 排除名单出现 +
        //     Atom 关键词入口前缀独立 rally 分支（旧绑定表不扩、TriggerBindingCount 仍 4）。
        //
        //  认领面（live truth + 机读 canon 固定事实表 + 逐格白名单 + 运行期投影；任一不符整卡不落到本 lane；仅运行期投影不符记 Drift）：
        //    · 整卡 truth：cardType/hasActiveAbility/hasAlternativeAbility/targeted 与事实表；全部 ability 的 GtCanonAbility / 每行 GtCanonLogic 逐字等于事实表。
        //      （TAU12 的 abilities[0] trigger46 Talent ca100 归既有 TalentGrant；本 lane 只执行其 abilities[1] trigger0 Rally 行，但整卡 canon 一并钉住。）
        //    · 目标 ability 头：trigger=0=事实表 Trigger · triggerValue/priority/randomAbilityChoice/abilityContext=0 · acting/target/board/multiCount criteria 全缺席。
        //    · 每待执行行（truth 行序）：chosenAbility=30 buffOthers · playersAffected∈{0,10}（ca30 不读；休眠）· furtherMultiplier∈{0,1}（恒等）·
        //      chanceOfHappening=0 · checkIfCasterInPlay=0 · multiplier 缺席 · heal/handBuff/manaBuff 全中性。
        //      damage/summon 为 ca30 不读的休眠残键：truth 原值只入 canon/运行期投影闸，⛔ 不掷骰/不伤害/不召唤（Flickerjump damage 1-3 type5 vo90、Path 2-4 type5、GOF64 0-0 type5；
        //      TAU12 Rally 行 summon=[f279c5cf… Structural Analyzer] 与 TAU12/SAU47 休眠 buff 行同理）。
        //      buff 恰为 AtomSingleAddTraitBuffWhy 封闭形状：buffType=3；trait ∈ {70 stealth, 350 blast, 390 flying, 460 flank, 480 vulnerable, 1120 shuriken}；
        //      带值词（350 blast / 480 vulnerable / 1120 shuriken，与 TbIsValuedTrait 同口径）traitValue 必为正整数；纯存在词（70/390/460）traitValue 必为 0；
        //      活动行四项属性增量全 0 且 VO 全 0；cost/random/newRace/triggerEnchantAnim/extrinsic/extrinsicVariable/permanentBuff/doNotStack/markOfChaos/daemonHost/mutation=0；
        //      effectName/effectText 空、无附魔引用。时限复用 v7 白名单 AtomTimedBuffOnlyExpiryWhy：全0 永久 / 仅 untilEndOfTurn=1 / 仅 untilPlayerTurnStart=1（编码 0/1/2）。
        //      四项属性残值（meleeAttackChange=2）只出现在 SAU47 未认领的 ca3 doOnlyVfx 兄弟行 —— 该行归 B14 免测证据、不执行；本 lane 的投影闸逐格钉住它（只入闸不施放）。
        //    · 目标形状（truth targetCriteria 逐格；白名单解码 AtomSingleAddTraitDecodeCriteria；maxTargets/targetSelectMethod 恒 0 ⇒ 0 RNG）：
        //        ta30  ：点定 chosen（GetTargets.c:192-207 只把 targetCard 入池即返；friendlyUnits/includeHero/includeMinions 等镜像格仅入闸/投影，不筛不裁）。
        //        ta10  ：自动池：friendlyUnits/enemyUnits/includeHero/includeMinions 白名单；复用 B02 波3 唯一解算器 ResolveStructuredDamageHealWave3Targets
        //                （carrier=null；TargetCriteriaEval.Matches 判阵营/include/关键词/trait；池序 PlayOrder；已死/残骸剔除）。
        //        ta90  ：chosen 满足条件才生效：GetTargets.c:747-760 先入池 → FilterMethods.CheckIfMeetsCriteria 常规格；引擎唯一判据 TargetCriteriaEval.Matches（ta90 身份相符后继续常规筛；
        //                含 MeetsTraitCriteria 当前 trait 表 → u.Has，静态/运行期授予都算）。chosen=null ⇒ 空表。
        //        ta100 ：adjacentToSelfIfMeetsCriteria：GetTargets.c:1001-1009 pooled=GetAdjacentUnits(bm,param_3=thisCard) → 公共 CheckIfMeetsCriteria；
        //                复用既有 ta100 唯一解算 TbResolveAdjacentTargetsByCriteria（thisCard=carrier；逐候选 Matches 含 ta100 相邻尾判 CandidateAdjacentTo）。仅部队 Rally 有载体。
        //        ta110 ：adjacentToTargetIfMeetsCriteria：GetTargets.c:1046-1059 targetCard!=null ⇒ pooled=GetAdjacentUnits(bm,targetCard) → 公共筛；
        //                复用 MobEvent300Rules.AdjacentUnits(ctx,chosen) 原序 + TargetCriteriaEval.Matches(thisCard=carrier/战术null, targetCard=chosen)。
        //    · 运行期投影（AtomSingleAddTraitRuntimeProjectionWhy；只读 CardDef/CardDatabase/truth）：卡种/IsUnit/Targeted · TriggerAbilityIndices 整卡每行 Ab:Lg:Trigger:TriggerValue:Ca:Pa 等于 truth ·
        //      TriggerAbilityRowsOf(0) = truth 全部 trigger0 行（逐行 Ab:Lg:Trigger:TriggerValue:Ca:Pa；含未认领兄弟行如 SAU47 lg1 ca3，本 lane 只执行事实表 OwnedLogic 子集）· AbilityTargetCriteriaAt(Ab,Lg) 36 格逐格等于解码规格 ·
        //      AbilityBuffsOf 恰为 truth 全部 buffType!=0 行（Ab,Lg,非 handBuff 一一对应；活动 AddTrait 行走 AtomRuntimeSingleAddTraitRowOk；未认领兄弟行只做 truth 投影比对）·
        //      全 truth 行 AbilityDamageAt 等于 truth.damage 投影（休眠，含 type5/vo90）· heal/mana 空 · AbilitySummonAt 等于 truth.summon 投影（TAU12 [f279…] 休眠）·
        //      acting/level criteria 列已知为空 · ConditionsVersioned 且 Conditions 规范签名（AtomPosStatsConditionsSig）等于事实表登记（隐藏卡陷阱）。
        //  原版证据（本轮亲读 d:/2/tools/decomp_full + d:/2/tools/cpp2il/out_il2csharp）：
        //    · ca30 buffOthers：AbilityLogic__PlayAbility.c:1176-1224（每目标一次 AdjustCardEffect→AddEffect；不读 damage/summon/heal/handBuff/manaBuff/playersAffected）；
        //      AdjustCardEffect.c:17-59 buffType3 不做数值折叠；CardScript__AddEffect.c:461-697 case3 只读 trait(+0x3c)/traitValue(+0x40)/时限位/extrinsic/合并键；
        //      残骸 CardScript__AddEffect.c:159-170 对 buffType3 整条拒收（由 TbApplyTrait 原语判）。
        //    · Rally(trigger0)：AbilityTrigger.cs:3 ThisCardPlayed=0；_ResolvePlayCardFromHand…:1081 → CardScript.cs:7970-7975 → RawCardScript.cs:798-816：thisCard==cardPlayed 且（!targeted 或 targetCard!=null）⇒
        //      TriggerAbilities(ThisCardPlayed, manager, thisCard=自己, cardPlayed=自己, targetCard)；非点定战术 CardScript.cs:5881-5887 NonTargetSpellPlayed(this,this,0) 同口。
        //    · 落状态全部复用唯一原语 TbApplyTrait（StructuredAbility_TraitBuff.cs）：永久 TbPerm→ApplyTraitEffect timingBits0 不建 TempBuff；EOT→timingBits1 + IsKeyword TempBuff{Owner=TargetOwner=施放者,UntilMyNextTurn=false}
        //      回合末既有 EnqueueEndOfTurnEffectRemovals 撤；PTS→timingBits2 + UntilMyNextTurn=true 施放者下回合 Begin 撤；到期 ApplyTempBuffRemoval 只减本层/摘词。
        //      共享点唯一扩动：TbTraitKeyOfNumber 纯增量 +`case 390: return "flying";`（flying 为纯存在词、内部层数 1；CardDef.Flying/TargetCriteriaEval.TraitNameOf(390) 同字）。⛔ 不新造存储/到期器/RNG。
        //    · 带值词内部层数 = traitValue（shuriken1/blast3/vulnerable2；KwValue 相加）；纯存在词 stealth/flying/flank traitValue0 → 内部层数 1。
        //  Synapse：战术正文路沿用 v4/v6/v7/v10 口径 —— 先按 truth 行序解齐全部目标表，chosen 或任一已解目标带 KeywordTable.Synapse ⇒ false 零计数零状态让回旧复读路。
        //    部队 Rally 路沿用 v8/v12 口径：ca30 是触发时自动选邻近/目标池的部队能力，无友方战术复读；不做 Synapse 让路（TAU12/TL27 均非 Synapse 载体）。
        //  计数（沿用 B492ATOM 原 kit，不新增名字）：executions 每卡每次执行 1 · steps 每认领 AddTrait 行 1（SAU47 只计 lg0；ca3 兄弟行归 B14）· buffed 每次 TbApplyTrait 成功 +1（每行每目标）·
        //    declined 仅整卡合计 0 次成功 · applied/stunned 恒 0 · drift 仅运行期投影不符。fired=buffHits。0 RNG。
        //  版本化只读审计：通用 StructuredAtomSnapshotForTest 对新 lane 返回空；v6–v12 专属面不看新 lane；新增 StructuredAtomOwnsBodySingleAddTraitForTest / StructuredAtomBodySingleAddTraitSnapshotForTest。
        // ==========================================================================================

        /// <summary>v13 单行真值规格（只读；执行只按真值字段，不认标签）。</summary>
        sealed class AtomSingleAddTraitRowSpec
        {
            public string Shape;
            public int Ta, FriendlyUnits, EnemyUnits, IncludeHero, IncludeMinions, IncludeRemnants, IncludeSelf, KeywordFilter, ExcludeRace, TraitsFilter, ExcludeTrait, MaxTargets, TargetSelectMethod;
            public int TraitNumber, TraitValue, Expiry;
        }

        /// <summary>v13 每卡机读 canon 事实表（规则卡 wf_rulecard.py show 输出原样登记；⛔ 不手改字面量、不写执行分支）。</summary>
        sealed class AtomSingleAddTraitFactEntry
        {
            public string CardId, Name, Keyword, ConditionsSig;
            public int CardType, Targeted, Trigger, AbilityIndex, AbilityContext;
            public int[] OwnedLogic;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
        }

        /// <summary>v13 固定事实表（6 卡 9 行：可见 4 卡 5 行 SAU47/GOF64/TAU12/TL27；隐藏 2 卡 4 行 Flickerjump/Path of the Warrior）。</summary>
        static readonly AtomSingleAddTraitFactEntry[] _atomSingleAddTraitFacts =
        {
            new AtomSingleAddTraitFactEntry
            {   // Flickerjump · 隐藏 SaimHann 战术 · 0 费 targeted=1 · [ta30 chosen shuriken1 EOT] → [ta30 chosen flying EOT] → [ta90 chosen 有 stealth 者 flank 永久]（休眠 damage 1-3 type5 vo90；隐藏 nontarget cond canAttack）
                CardId = "67adbc7f7bce2bd4c8f6937fab3134e5", Name = "Flickerjump", CardType = 20, Targeted = 1, Trigger = 0, AbilityIndex = 0, AbilityContext = 0, Keyword = null,
                OwnedLogic = new[] { 0, 1, 2 },
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=3;trait=1120;traitValue=1;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=30",
                        "buff=buffType=3;trait=390;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=30",
                        "buff=buffType=3;trait=460;chosenAbility=30;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=friendlyUnits=1;includeMinions=1;targetsAffected=90;traitsFilter=70",
                    },
                },
                ConditionsSig = "{-3|0|nontarget|10|canAttack|0|-1|-1|-1|null|null|null|null|null}",
            },
            new AtomSingleAddTraitFactEntry
            {   // Path of the Warrior · 隐藏 SaimHann 战术 · 2 费 targeted=0 · ta10 己方督军+全部部队 shuriken1 EOT（休眠 damage 2-4 type5；隐藏 cardtarget cond isWarlordOrVehicle）
                CardId = "1bfe0893592c9dd40bed8d68d5d2b516", Name = "Path of the Warrior", CardType = 20, Targeted = 0, Trigger = 0, AbilityIndex = 0, AbilityContext = 0, Keyword = null,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=3;trait=1120;traitValue=1;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;maxDamage=4;minDamage=2;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                    },
                },
                ConditionsSig = "{-3|-1|cardtarget|275|isWarlordOrVehicle|0|-1|-1|-1|null|null|null|null|null}",
            },
            new AtomSingleAddTraitFactEntry
            {   // SAU47 Curse of the Phaeron · 可见 Sautekh 战术 OverlordPower · 4 费 targeted=0 · lg0 ca30 ta10 敌方全部非残骸部队 vulnerable2 永久；lg1 ca3 doOnlyVfx 归 B14 免测证据（休眠 buff trait480 melee+2/tv0 只入投影不施放）
                CardId = "SAU47", Name = "Curse of the Phaeron", CardType = 20, Targeted = 0, Trigger = 0, AbilityIndex = 0, AbilityContext = 0, Keyword = null,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=3;trait=480;traitValue=2;chosenAbility=30;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=10",
                        "buff=buffType=3;meleeAttackChange=2;trait=480;chosenAbility=3;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=10",
                    },
                },
                ConditionsSig = "none",
            },
            new AtomSingleAddTraitFactEntry
            {   // GOF64 Pyromaniaks · 可见 Goff 战术 · 3 费 targeted=0 · ta10 己方督军+全部部队 blast3 EOT（休眠 damage 0-0 type5 vo0）
                CardId = "GOF64", Name = "Pyromaniaks", CardType = 20, Targeted = 0, Trigger = 0, AbilityIndex = 0, AbilityContext = 0, Keyword = null,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=3;trait=350;traitValue=3;untilEndOfTurn=1;chosenAbility=30;damage=damageType=5;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10",
                    },
                },
                ConditionsSig = "none",
            },
            new AtomSingleAddTraitFactEntry
            {   // TAU12 Darkstrider · 可见 Tau 部队（Infantry kw5）· 3 费 targeted=0 · 整卡 [ab0 trigger46 Talent ca100 → Structural Analyzer 归既有 TalentGrant] + [ab1 trigger0 Rally ca30 ta100 相邻己方 Drone 部队 stealth 永久]（休眠 summon f279… 不召唤）
                CardId = "TAU12", Name = "Darkstrider", CardType = 0, Targeted = 0, Trigger = 0, AbilityIndex = 1, AbilityContext = 0, Keyword = "rally",
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { "trigger=46", null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "chosenAbility=100;summon=unitsToSummon=[\"f279c5cf1c3e16e4db6b9df4d941ad11\"]",
                    },
                    new[]
                    {
                        "buff=buffType=3;trait=70;chosenAbility=30;summon=unitsToSummon=[\"f279c5cf1c3e16e4db6b9df4d941ad11\"];targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=30;targetsAffected=100",
                    },
                },
                ConditionsSig = "none",
            },
            new AtomSingleAddTraitFactEntry
            {   // TL27 Exocrine · 可见 Leviathan 部队（Monster kw15 · 静态 blast5/rally）· 8 费 targeted=1 · [ta30 chosen vulnerable2 永久] → [ta110 与 chosen 相邻的敌方非残骸部队 vulnerable2 永久]
                CardId = "TL27", Name = "Exocrine", CardType = 0, Targeted = 1, Trigger = 0, AbilityIndex = 0, AbilityContext = 0, Keyword = "rally",
                OwnedLogic = new[] { 0, 1 },
                AbilityCanons = new string[] { null },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "buff=buffType=3;trait=480;traitValue=2;chosenAbility=30;targetCriteria=targetsAffected=30",
                        "buff=buffType=3;trait=480;traitValue=2;chosenAbility=30;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=110",
                    },
                },
                ConditionsSig = "none",
            },
        };

        static AtomSingleAddTraitFactEntry AtomSingleAddTraitFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomSingleAddTraitFacts.Length; i++)
                if (string.Equals(_atomSingleAddTraitFacts[i].CardId, id, StringComparison.Ordinal)) return _atomSingleAddTraitFacts[i];
            return null;
        }

        /// <summary>v13 活动行 bt3 AddTrait 封闭判定：trait∈{70,350,390,460,480,1120}；带值词 tv>0、纯存在词 tv=0；时限按 AtomTimedBuffOnlyExpiryWhy；四增量全0；其余旗标/文本/附魔中性。返回 null=吻合。</summary>
        static string AtomSingleAddTraitBuffWhy(CardAbilitiesTruth.BuffDto b, out int trait, out int traitValue, out int expiry)
        {
            trait = traitValue = expiry = 0;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3(addTrait)";
            bool valued = b.trait == 350 || b.trait == 480 || b.trait == 1120;
            bool presence = b.trait == 70 || b.trait == 390 || b.trait == 460;
            if (!valued && !presence) return "trait=" + b.trait + " 不在 v13 封闭集合{70 stealth,350 blast,390 flying,460 flank,480 vulnerable,1120 shuriken}";
            if (valued)
            {
                if (b.traitValue < 1) return "带值词 trait" + b.trait + " 的 traitValue=" + b.traitValue + " 必须为正";
            }
            else if (b.traitValue != 0) return "纯存在词 trait" + b.trait + " 的 traitValue=" + b.traitValue + "≠0";
            int exp; string ewhy = AtomTimedBuffOnlyExpiryWhy(b, out exp); if (ewhy != null) return ewhy;
            if (b.meleeAttackChange != 0 || b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0) return "活动 bt3 行带属性增量（本 lane 活动行四项必全 0；属性残值只在未认领兄弟行，仅入投影不施放）";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带 valueOptions 动态取值";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0) return "夹带费用/随机增量";
            if (b.newRace != 0 || b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0) return "夹带 newRace/triggerEnchantAnim/extrinsic 旗标";
            if (b.permanentBuff != 0 || b.doNotStack != 0 || b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "夹带 permanentBuff/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带 effectName/effectText";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带 enchantment 引用";
            trait = b.trait; traitValue = b.traitValue; expiry = exp;
            return null;
        }

        /// <summary>v13 形状审计标签（只读快照/日志用；执行只按真值字段，不认标签）。</summary>
        static string AtomSingleAddTraitShapeLabel(AtomSingleAddTraitRowSpec r)
        {
            if (r == null) return null;
            if (r.Ta == 30) return "ta30_chosen";
            var sb = new StringBuilder("ta").Append(r.Ta);
            if (r.Ta == 100) sb.Append("_adjacent_self"); else if (r.Ta == 110) sb.Append("_adjacent_target");
            if (r.FriendlyUnits != 0) sb.Append("_friendly");
            if (r.EnemyUnits != 0) sb.Append("_enemy");
            if (r.IncludeHero != 0) sb.Append("_hero");
            if (r.IncludeMinions != 0) sb.Append("_minions");
            if (r.IncludeRemnants != 0) sb.Append("_remnants");
            if (r.KeywordFilter != 0) sb.Append("_kw").Append(r.KeywordFilter);
            if (r.TraitsFilter != 0) sb.Append("_trait").Append(r.TraitsFilter);
            if (r.ExcludeTrait != 0) sb.Append("_excludeTrait");
            if (r.ExcludeRace != 0) sb.Append("_excludeRace");
            if (r.MaxTargets != 0) sb.Append("_max").Append(r.MaxTargets);
            return sb.ToString();
        }

        /// <summary>v13 truth 目标 criteria 参数化白名单解码（ta30 点定 / ta10 自动池 / ta90 chosen 过筛 / ta100 自身相邻 / ta110 chosen 相邻）。返回 null=吻合并写 sp。</summary>
        static string AtomSingleAddTraitDecodeCriteria(CardAbilitiesTruth.CriteriaDto c, AtomSingleAddTraitRowSpec sp)
        {
            if (c == null) return "targetCriteria 缺席";
            if (sp == null) return "内部 spec 为空";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "夹带 spells/whispers/weapons/heroParts/includeSelf";
            if (c.includeRemnants != 0) return "includeRemnants=" + c.includeRemnants + "≠0（本 lane 不含残骸目标）";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "夹带其它 exclude 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0) return "夹带 chosenArmy/armyFilter";
            if (c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0（本 lane 无排除关键词形状）";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "夹带 conditionsFilter/excludeCondition";
            if (c.maxTargets != 0) return "maxTargets=" + c.maxTargets + "≠0（本 lane 不裁不掷）";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0
                || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0
                || c.spellType != 0 || c.selectFromChooseResolution != 0) return "夹带其它筛选维度";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            if (c.friendlyUnits != 0 && c.friendlyUnits != 1) return "friendlyUnits=" + c.friendlyUnits + " 不在{0,1}";
            if (c.enemyUnits != 0 && c.enemyUnits != 1) return "enemyUnits=" + c.enemyUnits + " 不在{0,1}";
            if (c.includeHero != 0 && c.includeHero != 1) return "includeHero=" + c.includeHero + " 不在{0,1}";
            if (c.includeMinions != 0 && c.includeMinions != 1) return "includeMinions=" + c.includeMinions + " 不在{0,1}";
            if (c.keywordFilter < 0) return "keywordFilter=" + c.keywordFilter + " 为负";
            if (c.traitsFilter < 0) return "traitsFilter=" + c.traitsFilter + " 为负";
            if (c.excludeTrait != 0) return "excludeTrait=" + c.excludeTrait + "≠0（本 lane 无排除 trait 形状）";
            int ta = c.targetsAffected;
            if (ta != 30 && ta != 10 && ta != 90 && ta != 100 && ta != 110) return "targetsAffected=" + ta + " 不在{10,30,90,100,110}";
            if (ta == 10 && (c.includeHero | c.includeMinions) == 0) return "ta10 不带 hero/minions 任一（空池形状）";
            if ((ta == 90 || ta == 100 || ta == 110) && (c.includeHero | c.includeMinions) == 0) return "ta" + ta + " 不带 hero/minions 任一（空池形状）";
            sp.Ta = ta; sp.FriendlyUnits = c.friendlyUnits; sp.EnemyUnits = c.enemyUnits; sp.IncludeHero = c.includeHero; sp.IncludeMinions = c.includeMinions;
            sp.IncludeRemnants = 0; sp.IncludeSelf = 0; sp.KeywordFilter = c.keywordFilter; sp.ExcludeRace = 0; sp.TraitsFilter = c.traitsFilter; sp.ExcludeTrait = 0;
            sp.MaxTargets = c.maxTargets; sp.TargetSelectMethod = 0;
            return null;
        }

        /// <summary>v13 truth 单行逐格解码：ca30 buffOthers + AddTrait 封闭形状 + 白名单目标形状；damage/summon 只作休眠残键。返回 null=吻合。</summary>
        static string AtomSingleAddTraitRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomSingleAddTraitRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 30) return "chosenAbility=" + lg.chosenAbility + "≠30(buffOthers)";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + " 不在{0,10}";
            if (lg.furtherMultiplier != 0 && lg.furtherMultiplier != 1) return "furtherMultiplier=" + lg.furtherMultiplier + " 不在{0,1}";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席（动态倍率不归本 lane）";
            if (!PilotTruthHealNeutral(lg.heal) || !PilotTruthHandBuffNeutral(lg.handBuff) || !PilotTruthManaNeutral(lg.manaBuff)) return "heal/handBuff/manaBuff 非中性";
            var sp = new AtomSingleAddTraitRowSpec();
            int tr, tv, exp;
            string bwhy = AtomSingleAddTraitBuffWhy(lg.buff, out tr, out tv, out exp);
            if (bwhy != null) return "AddTrait：" + bwhy;
            string cwhy = AtomSingleAddTraitDecodeCriteria(lg.targetCriteria, sp);
            if (cwhy != null) return cwhy;
            sp.TraitNumber = tr; sp.TraitValue = tv; sp.Expiry = exp;
            sp.Shape = AtomSingleAddTraitShapeLabel(sp);
            spec = sp;
            return null;
        }

        /// <summary>v13 运行期 36 格投影：逐格等于 truth 行解码规格（普通卡 playerTurn=-1 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomSingleAddTraitRuntimeCriteriaOk(CardDef.CountSetSpec s, AtomSingleAddTraitRowSpec r)
        {
            if (s == null || r == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == r.Ta && s.FriendlyUnits == r.FriendlyUnits && s.EnemyUnits == r.EnemyUnits && s.IncludeHero == r.IncludeHero && s.IncludeMinions == r.IncludeMinions && s.IncludeRemnants == r.IncludeRemnants
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == r.KeywordFilter && s.ExcludeRace == 0 && s.TraitsFilter == r.TraitsFilter && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v13 运行期活动 AddTrait 行逐格核对（Ab/Lg/buffType3/trait/traitValue/四增量全0/旗标中性/五 until* 位=到期编码/无附魔）。</summary>
        static bool AtomRuntimeSingleAddTraitRowOk(CardDatabase.AbilityBuffSpec b, int expectedAb, int expectedLg, AtomSingleAddTraitRowSpec r)
        {
            if (b == null || r == null) return false;
            if (b.Ab != expectedAb || b.Lg != expectedLg || b.IsHandBuff) return false;
            if (b.BuffType != 3 || b.Trait != r.TraitNumber || b.TraitValue != r.TraitValue || b.NewRace != 0) return false;
            if (b.MeleeAttackChange != 0 || b.RangeAttackChange != 0 || b.ArmourChange != 0 || b.HealthChange != 0) return false;
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return false;
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return false;
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return false;
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return false;
            if (!AtomTimedBuffOnlyRuntimeUntilOk(b.UntilEndOfTurn, b.UntilPlayerTurnStart, b.UntilEnemyTurnStart, b.UntilFollowingPlayerTurnStart, b.UntilNextAttack, r.Expiry)) return false;
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return false;
            return true;
        }

        /// <summary>v13 未认领兄弟行（SAU47 lg1 ca3 doOnlyVfx）的休眠 buff 投影比对：runtime 每格等于 truth（含 dormant melee+2），⛔ 不执行。</summary>
        static string AtomSingleAddTraitRuntimeDormantBuffWhy(CardDatabase.AbilityBuffSpec b, int ab, int lg, CardAbilitiesTruth.BuffDto t)
        {
            if (b == null || t == null) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 映射缺失";
            if (b.Ab != ab || b.Lg != lg || b.IsHandBuff) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") Ab/Lg/hand 标记不符";
            if (b.BuffType != t.buffType || b.Trait != t.trait || b.TraitValue != t.traitValue || b.NewRace != t.newRace) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 类型/trait 与 truth 休眠投影不一致";
            if (b.MeleeAttackChange != t.meleeAttackChange || b.MeleeAttackValueOptions != t.meleeAttackValueOptions || b.RangeAttackChange != t.rangeAttackChange || b.RangeAttackValueOptions != t.rangeAttackValueOptions) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") melee/range 与 truth 休眠投影不一致";
            if (b.ArmourChange != t.armourChange || b.ArmourValueOptions != t.armourValueOptions || b.HealthChange != t.healthChange || b.HealthValueOptions != t.healthValueOptions) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") armour/health 与 truth 休眠投影不一致";
            if (b.CostChange != t.costChange || b.CostValueOptions != t.costValueOptions || b.RandomValueChange != t.randomValueChange) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") cost/random 与 truth 不一致";
            if (b.PermanentBuff != t.permanentBuff || b.DoNotStack != t.doNotStack || b.MarkOfChaosType != t.markOfChaosType || b.DaemonHostType != t.daemonHostType || b.MutationType != t.mutationType) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 旗标与 truth 不一致";
            if (b.Extrinsic != t.extrinsic || b.ExtrinsicVariable != t.extrinsicVariable) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") extrinsic 与 truth 不一致";
            if (b.UntilEndOfTurn != t.untilEndOfTurn || b.UntilPlayerTurnStart != t.untilPlayerTurnStart || b.UntilEnemyTurnStart != t.untilEnemyTurnStart || b.UntilFollowingPlayerTurnStart != t.untilFollowingPlayerTurnStart || b.UntilNextAttack != t.untilNextAttack) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") until* 与 truth 不一致";
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return "v13 runtime abilityBuffs(ab" + ab + ",lg" + lg + ") 夹带附魔引用";
            if (t.triggerEnchantAnim != 0 || !string.IsNullOrEmpty(t.effectName) || !string.IsNullOrEmpty(t.effectText)) return "v13 truth 休眠 buff 行带不该有的表现/文本载荷";
            return null;
        }

        /// <summary>v13 休眠召唤投影：runtime abilitySummon 与 truth.summon 逐格相同（缺省/全零 ⇒ 中性占位；TAU12 [f279…] 照真值入闸，⛔ 不召唤）。</summary>
        static string AtomSingleAddTraitRuntimeSummonWhy(CardDef.AbilitySummonSpec s, CardAbilitiesTruth.SummonDto t, int ab, int lg)
        {
            if (s == null) return "v13 runtime abilitySummon(" + ab + "," + lg + ") 缺失/未知";
            if (s.Ab != ab || s.Lg != lg) return "v13 runtime abilitySummon(" + ab + "," + lg + ") Ab/Lg 占位不符";
            int enemy = t != null ? t.isForEnemy : 0, createAt = t != null ? t.createAtPos : 0, moveTo = t != null ? t.moveToPos : 0;
            int all = t != null ? t.summonAllTargets : 0, choose = t != null ? t.chooseCardInPlay : 0, keep = t != null ? t.keepEffects : 0, cem = t != null ? t.shouldRemoveFromCemetery : 0;
            if (s.IsForEnemy != enemy || s.CreateAtPos != createAt || s.MoveToPos != moveTo || s.SummonAllTargets != all || s.ChooseCardInPlay != choose || s.KeepEffects != keep || s.ShouldRemoveFromCemetery != cem)
                return "v13 runtime abilitySummon(" + ab + "," + lg + ") 旗标与 truth 投影不一致";
            string[] tu = t != null ? t.unitsToSummon : null;
            int tn = tu != null ? tu.Length : 0;
            int sn = s.UnitsToSummon != null ? s.UnitsToSummon.Length : 0;
            if (sn != tn) return "v13 runtime abilitySummon(" + ab + "," + lg + ") unitsToSummon 个数 " + sn + "≠truth " + tn;
            for (int k = 0; k < tn; k++)
                if (!string.Equals(s.UnitsToSummon[k], tu[k], StringComparison.Ordinal)) return "v13 runtime abilitySummon(" + ab + "," + lg + ") unitsToSummon[" + k + "] 与 truth 不一致";
            return null;
        }

        /// <summary>v13 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomSingleAddTraitRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomSingleAddTraitRowSpec[] specs, AtomSingleAddTraitFactEntry entry)
        {
            if (entry == null || specs == null || entry.OwnedLogic == null || specs.Length != entry.OwnedLogic.Length) return "v13 内部事实表/规格不一致";
            int n = specs.Length;
            if (n < 1 || n > AtomSingleAddTraitMaxRows) return "v13 行数 " + n + " 越界";
            if (card == null || tc == null || tc.abilities == null) return "v13 runtime/truth 为空";
            if (card.CardType != entry.CardType || card.IsUnit != (entry.CardType == 0)) return "v13 runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与事实表 " + entry.CardType + " 不一致";
            if (card.Targeted != entry.Targeted) return "v13 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + entry.Targeted + " 不一致";
            if (entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length || tc.abilities[entry.AbilityIndex] == null) return "v13 事实表 AbilityIndex 越界";
            // ── 整卡 TriggerAbilityIndices = truth 全部 (ab,lg) 行的 Ab:Lg:Trigger:TriggerValue:Ca:Pa ──
            var all = card.TriggerAbilityIndices;
            if (all == null) return "v13 runtime TriggerAbilityIndices 未知（旧表）";
            var expIdx = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0 == null || ab0.logic == null) return "v13 truth abilities[" + ai + "] 结构异常";
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    if (lg0 == null) return "v13 truth abilities[" + ai + "].logic[" + li + "] 为 null";
                    expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expIdx.Count) return "v13 runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
            for (int i = 0; i < expIdx.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "v13 runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "v13 runtime TriggerAbilityIndices[" + i + "]=" + sig + " 与 truth " + expIdx[i] + " 不一致";
            }
            // ── TriggerAbilityRowsOf(0) = truth 全部 trigger0 行（含未认领兄弟行，如 SAU47 lg1 ca3；本 lane 只执行 OwnedLogic 子集） ──
            var rows = card.TriggerAbilityRowsOf(entry.Trigger);
            var expRows = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != entry.Trigger) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "v13 runtime TriggerAbilityRowsOf(" + entry.Trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "v13 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "v13 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "]=" + rsig + " 与 truth " + expRows[i] + " 不一致";
            }
            var ownAb = tc.abilities[entry.AbilityIndex];
            for (int k = 0; k < n; k++)
            {
                int li = entry.OwnedLogic[k]; var sp = specs[k];
                if (sp == null || li < 0 || li >= ownAb.logic.Length || ownAb.logic[li] == null) return "v13 事实表 OwnedLogic[" + k + "]= " + li + " 越界";
                if (ownAb.trigger != entry.Trigger) return "v13 事实表 OwnedLogic 所属 ability trigger 与 Trigger 不一致";
            }
            // ── 36 格逐格 ──
            if (!card.AbilityTargetCriteriaVersioned) return "v13 runtime abilityTargetCriteria 未知（旧表）";
            for (int k = 0; k < n; k++)
            {
                int li = entry.OwnedLogic[k]; var sp = specs[k];
                if (!AtomSingleAddTraitRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(entry.AbilityIndex, li), sp))
                    return "v13 runtime AbilityTargetCriteriaAt(" + entry.AbilityIndex + "," + li + ") 与 truth 行" + li + " 形状(" + sp.Shape + ")不一致";
            }
            // ── abilityBuffs：truth 全部 buffType!=0 行都必须有且仅有一条 runtime 投影 ──
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v13 runtime abilityBuffs 未知（旧表）";
            var expBuffs = new List<int[]>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab1 = tc.abilities[ai];
                for (int li = 0; li < ab1.logic.Length; li++)
                {
                    var b0 = ab1.logic[li].buff;
                    if (b0 != null && b0.buffType != 0) expBuffs.Add(new[] { ai, li });
                }
            }
            if (buffs.Count != expBuffs.Count) return "v13 runtime abilityBuffs 行数=" + buffs.Count + "≠truth 非零载荷行数 " + expBuffs.Count;
            var used = new bool[buffs.Count];
            for (int e = 0; e < expBuffs.Count; e++)
            {
                int ai = expBuffs[e][0], li = expBuffs[e][1];
                int found = -1;
                for (int q = 0; q < buffs.Count; q++)
                {
                    var bq = buffs[q];
                    if (!used[q] && bq != null && bq.Ab == ai && bq.Lg == li) { found = q; break; }
                }
                if (found < 0) return "v13 runtime abilityBuffs 缺 truth 行(ab" + ai + ",lg" + li + ")";
                used[found] = true;
                var b = buffs[found]; var tb = tc.abilities[ai].logic[li].buff;
                int kOwned = -1;
                if (ai == entry.AbilityIndex) for (int k = 0; k < n; k++) if (entry.OwnedLogic[k] == li) kOwned = k;
                if (kOwned >= 0)
                {
                    if (!AtomRuntimeSingleAddTraitRowOk(b, ai, li, specs[kOwned]))
                        return "v13 runtime abilityBuffs(ab" + ai + ",lg" + li + ") 与 truth 活动 AddTrait 行逐格不符（type=" + b.BuffType + " trait=" + b.Trait + " tv=" + b.TraitValue + " melee=" + b.MeleeAttackChange + " hand=" + b.IsHandBuff + "）";
                }
                else
                {
                    string dwy = AtomSingleAddTraitRuntimeDormantBuffWhy(b, ai, li, tb);
                    if (dwy != null) return dwy;
                }
            }
            // ── damage/heal/mana/summon：整卡全部 truth 行逐行投影（休眠只入闸） ──
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg = ab2.logic[li];
                    var d = card.AbilityDamageAt(ai, li);
                    int emin = lg.damage != null ? lg.damage.minDamage : 0, emax = lg.damage != null ? lg.damage.maxDamage : 0;
                    int etype = lg.damage != null ? lg.damage.damageType : 0, evo = lg.damage != null ? lg.damage.valueOptions : 0;
                    if (d == null || d.Ab != ai || d.Lg != li || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo)
                        return "v13 runtime abilityDamage(" + ai + "," + li + ") 与 truth 休眠投影不一致（ca30 不读，仅入闸）";
                    if (card.AbilityHealAt(ai, li) != null) return "v13 runtime abilityHeal(" + ai + "," + li + ") 非空（truth 无治疗载荷）";
                    if (card.AbilityManaBuffAt(ai, li) != null) return "v13 runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                    string swhy = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lg.summon, ai, li);
                    if (swhy != null) return swhy;
                }
            }
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v13 runtime 载荷列未知（旧表）";
            if (card.AbilityHealSole() != null || card.AbilityManaBuffSole() != null) return "v13 runtime abilityHeal/abilityMana 有行（truth 无载荷）";
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v13 runtime abilityActingCriteria 非空/未知（truth 缺席）";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v13 runtime abilityLevelCriteria 非空/未知（truth 缺席）";
            if (!card.ConditionsVersioned || card.Conditions == null) return "v13 runtime unitConditions 未知（旧表）";
            string csig = AtomPosStatsConditionsSig(card);
            if (!string.Equals(csig, entry.ConditionsSig ?? "none", StringComparison.Ordinal)) return "v13 runtime unitConditions 与固定事实表不一致（实得 " + csig + "）";
            return null;
        }

        /// <summary>v13 整卡 truth canon 闸：全部 ability 的 GtCanonAbility + 每行 GtCanonLogic 逐字等于事实表；卡种/targeted 同事实表。</summary>
        static bool AtomSingleAddTraitWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomSingleAddTraitFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != entry.CardType || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != entry.Targeted) return false;
            var abils = tc.abilities;
            if (abils == null || entry.AbilityCanons == null || entry.LogicCanons == null || abils.Length != entry.AbilityCanons.Length || abils.Length != entry.LogicCanons.Length) return false;
            for (int a = 0; a < abils.Length; a++)
            {
                var ab = abils[a];
                if (ab == null) return false;
                if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanons[a] ?? "", StringComparison.Ordinal)) return false;
                var lgs = ab.logic; var want = entry.LogicCanons[a];
                if (lgs == null || want == null || lgs.Length != want.Length) return false;
                for (int l = 0; l < lgs.Length; l++)
                {
                    if (lgs[l] == null) return false;
                    if (!string.Equals(GtCanonLogic(lgs[l]) ?? "", want[l] ?? "", StringComparison.Ordinal)) return false;
                }
            }
            return true;
        }

        /// <summary>v13 编译公共体：事实表 canon 逐字命中 → 目标 ability 头/逐行逐格 → 运行期投影。truth/canon 不符静默 false 零 Drift；仅运行期投影不符记 Drift。</summary>
        static bool TryCompileSingleAddTraitPlan(CardDef card, CardAbilitiesTruth.CardDto tc, int expectedCardType, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            var entry = AtomSingleAddTraitFactOf(card.Id);
            if (entry == null || entry.CardType != expectedCardType) return false;       // 不在事实表/卡种不符：静默 false（零计数零 Drift）
            if (!AtomSingleAddTraitWholeTruthMatches(tc, entry)) return false;
            var ab = tc.abilities[entry.AbilityIndex];
            if (entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length || ab == null) return false;
            if (ab.trigger != entry.Trigger || ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0 || ab.abilityContext != entry.AbilityContext) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || entry.OwnedLogic == null) return false;
            int n = entry.OwnedLogic.Length;
            if (n < 1 || n > AtomSingleAddTraitMaxRows) return false;
            var specs = new AtomSingleAddTraitRowSpec[n];
            for (int k = 0; k < n; k++)
            {
                int li = entry.OwnedLogic[k];
                if (li < 0 || li >= lgs.Length || lgs[li] == null) return false;
                if (k > 0 && li <= entry.OwnedLogic[k - 1]) return false;
                AtomSingleAddTraitRowSpec sp;
                if (AtomSingleAddTraitRowTruthWhy(lgs[li], out sp) != null || sp == null) return false;
                if (string.IsNullOrEmpty(TbTraitKeyOfNumber(sp.TraitNumber))) return false;
                if (sp.Ta == 10 && entry.CardType != 20) return false;
                if (sp.Ta == 100 && entry.CardType != 0) return false;
                specs[k] = sp;
            }
            string rwhy = AtomSingleAddTraitRuntimeProjectionWhy(card, tc, specs, entry);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            bool tactic = entry.CardType == 20;
            var steps = new List<StructuredAtomStep>(n);
            var kinds = new string[n];
            for (int k = 0; k < n; k++)
            {
                int li = entry.OwnedLogic[k]; var lg = lgs[li]; var sp = specs[k];
                StructuredDamageHealWave3Plan w3 = null;
                if (sp.Ta == 10)
                {
                    // ta10：复用 B02 波3 唯一解算器的只读视图（Logic=truth lg 供 TargetCriteriaEval.Matches；maxTargets=0 不裁不掷）。
                    var row = new StructuredDamageHealWave3Row
                    {
                        CardId = card.Id, TriggerNumber = entry.Trigger, Keyword = entry.Keyword, Ca = 30, Ta = 10,
                        Amount = 0, MaxAmount = 0, DamageType = 0, ValueOptions = 0,
                        FriendlyUnits = sp.FriendlyUnits, EnemyUnits = sp.EnemyUnits, IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeRemnants = sp.IncludeRemnants,
                        ConditionsFilter = 0, ExcludeCondition = 0, MaxTargets = sp.MaxTargets, TargetSelectMethod = sp.TargetSelectMethod,
                        KeywordFilter = sp.KeywordFilter, ExcludeRace = sp.ExcludeRace, TraitsFilter = sp.TraitsFilter, ExcludeTrait = sp.ExcludeTrait,
                    };
                    w3 = new StructuredDamageHealWave3Plan { Row = row, CardId = card.Id, TriggerNumber = entry.Trigger, Ca = 30, Ta = 10, Keyword = entry.Keyword, TacticLane = tactic, Logic = lg };
                }
                var tr = new StructuredTraitBuffRow
                {
                    CardId = card.Id, Name = display, Tactic = tactic, Keyword = entry.Keyword, TriggerNumber = entry.Trigger, Ca = 30, Pa = lg.playersAffected,
                    TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, Expiry = sp.Expiry, Ta = sp.Ta,
                    FriendlyUnits = sp.FriendlyUnits, EnemyUnits = sp.EnemyUnits, IncludeHero = sp.IncludeHero, IncludeMinions = sp.IncludeMinions, IncludeSelf = sp.IncludeSelf,
                    KeywordFilter = sp.KeywordFilter, TraitsFilter = sp.TraitsFilter, ExcludeTrait = sp.ExcludeTrait, MaxTargets = sp.MaxTargets, TargetSelectMethod = sp.TargetSelectMethod,
                };
                kinds[k] = AtomAddTraitName;
                steps.Add(new StructuredAtomStep
                {
                    Kind = AtomAddTraitName, LogicIndex = li, Ca = 30, Amount = 0, Logic = lg, Wave3 = w3, AddStats = null, TimedStats = null,
                    TargetShape = sp.Shape, Trait = tr, TraitNumber = sp.TraitNumber, TraitValue = sp.TraitValue, DormantMelee = 0, DormantRange = 0,
                    Expiry = sp.Expiry, SingleTrait = sp,
                });
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = string.Join("+", kinds), Keyword = entry.Keyword, Lane = AtomLaneBodySingleAddTrait,
                TriggerNumber = entry.Trigger, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lgs[entry.OwnedLogic[0]], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v13 战术正文编译（cardType=20 单 ability trigger0；只读 live truth + 事实表 + 运行期投影）。</summary>
        static bool TryCompileTacticSingleAddTraitPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            return TryCompileSingleAddTraitPlan(card, tc, 20, out plan);
        }

        /// <summary>v13 部队 Rally 编译（cardType=0；事实表 Keyword="rally"；只读 live truth + 事实表 + 运行期投影）。</summary>
        static bool TryCompileUnitRallySingleAddTraitPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            var entry = card != null ? AtomSingleAddTraitFactOf(card.Id) : null;
            if (entry == null || entry.CardType != 0 || !string.Equals(entry.Keyword, AtomSingleAddTraitKeyRally, StringComparison.Ordinal)) return false;
            return TryCompileSingleAddTraitPlan(card, tc, 0, out plan);
        }

        /// <summary>v13 逐步目标解算（只复用原版口径：ta30 点定 / ta10 波3唯一解算器 / ta90 Matches(chosen) / ta100 TbResolveAdjacentTargetsByCriteria(carrier) / ta110 AdjacentUnits(chosen)+Matches）。null=判不了（gap）。</summary>
        static List<UnitState> AtomSingleAddTraitResolveTargets(BattleContext ctx, int owner, UnitState carrier, UnitState chosen, StructuredAtomStep st, out string gap)
        {
            gap = null;
            var sp = st != null ? st.SingleTrait : null;
            if (st == null || sp == null || st.Logic == null) { gap = "step/规格为 null"; return null; }
            bool tactic = st.Trait != null && st.Trait.Tactic;
            if (sp.Ta == 30)
            {
                // AbilityLogic__GetTargets.c:192-207：ta30 只把 targetCard 放进池（非 null 才放），不筛不裁；其余镜像格不参与。
                var one = new List<UnitState>(1);
                if (chosen != null) one.Add(chosen);
                return one;
            }
            if (sp.Ta == 10)
            {
                // GetTargets.c:972-989 ta10：本方/敌方在场池 → FilterMethods.CheckIfMeetsCriteria（friendly/enemy/includeHero/includeMinions/keyword/traits）。
                if (st.Wave3 == null) { gap = "ta10 缺 Wave3 只读视图"; return null; }
                var list = ResolveStructuredDamageHealWave3Targets(ctx, owner, tactic ? null : carrier, chosen, st.Wave3);
                if (list == null) { gap = "ta10 波3 目标解算返回 null"; return null; }
                return list;
            }
            if (sp.Ta == 90)
            {
                // GetTargets.c:747-760：chosen 非空先入池 → FilterMethods.CheckIfMeetsCriteria（候选==targetCard 才继续常规格：阵营/卡种/关键词/当前 trait…）。
                var res = new List<UnitState>(1);
                if (chosen == null) return res;
                var set = EnvActingCriteriaFromTruth(st.Logic.targetCriteria);
                if (set == null) { gap = "ta90 criteria 映射为空"; return null; }
                string g;
                bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, chosen, null, tactic ? null : carrier, chosen, out g, actingCard: null);
                if (ok == null) { gap = string.IsNullOrEmpty(g) ? "ta90 TargetCriteriaEval.Matches 返回 null" : "ta90 " + g; return null; }
                if (ok.Value) res.Add(chosen);
                return res;
            }
            if (sp.Ta == 100)
            {
                // GetTargets.c:1001-1009：pooled = GetAdjacentUnits(bm, thisCard) → 公共 CheckIfMeetsCriteria（thisCard 相邻尾判）。
                if (carrier == null) { gap = "ta100 需要载体 thisCard（仅部队 Rally 有载体）"; return null; }
                var list = TbResolveAdjacentTargetsByCriteria(ctx, owner, carrier, st.Logic.targetCriteria, chosen, "原子引擎[" + AtomAddTraitName + "]·ta100");
                if (list == null) { gap = "ta100 TbResolveAdjacentTargetsByCriteria 返回 null"; return null; }
                return list;
            }
            if (sp.Ta == 110)
            {
                // GetTargets.c:1046-1059：targetCard!=null ⇒ pooled = GetAdjacentUnits(bm, targetCard) → 公共筛；原序由 MobEvent300Rules.AdjacentUnits 保留。
                var res = new List<UnitState>(2);
                if (chosen == null || !chosen.IsAlive) return res;
                var set = EnvActingCriteriaFromTruth(st.Logic.targetCriteria);
                if (set == null) { gap = "ta110 criteria 映射为空"; return null; }
                var raw = MobEvent300Rules.AdjacentUnits(ctx, chosen);
                for (int i = 0; i < raw.Count; i++)
                {
                    var cand = raw[i];
                    if (cand == null || res.Contains(cand)) continue;
                    string g;
                    bool? ok = TargetCriteriaEval.Matches(ctx, owner, set, cand, null, tactic ? null : carrier, chosen, out g, actingCard: null);
                    if (ok == null) { gap = string.IsNullOrEmpty(g) ? "ta110 TargetCriteriaEval.Matches 返回 null" : "ta110 " + g; return null; }
                    if (ok.Value) res.Add(cand);
                }
                return res;
            }
            gap = "未知 Ta=" + sp.Ta;
            return null;
        }

        /// <summary>v13 防御性步骤核对（编译期已封闭；到不了 false）。</summary>
        static bool AtomSingleAddTraitStepsValid(StructuredAtomPlan plan, out int n)
        {
            n = 0;
            if (plan == null || plan.Steps == null || plan.Lane != AtomLaneBodySingleAddTrait || plan.TriggerNumber != 0) return false;
            n = plan.Steps.Count;
            if (n < 1 || n > AtomSingleAddTraitMaxRows) return false;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                if (st == null || st.SingleTrait == null || st.Trait == null || st.Logic == null) return false;
                var sp = st.SingleTrait;
                if (st.Kind != AtomAddTraitName || st.Ca != 30 || st.Amount != 0 || st.LogicIndex != i || string.IsNullOrEmpty(st.TargetShape)) return false;
                if (st.TraitNumber != sp.TraitNumber || st.TraitValue != sp.TraitValue || st.Expiry != sp.Expiry) return false;
                if (st.Trait.TraitNumber != sp.TraitNumber || st.Trait.TraitValue != sp.TraitValue || st.Trait.Expiry != sp.Expiry) return false;
                if (st.Expiry != AtomTimedExpiryPermanent && st.Expiry != AtomTimedExpiryEndOfTurn && st.Expiry != AtomTimedExpiryPlayerTurnStart) return false;
                if (string.IsNullOrEmpty(TbTraitKeyOfNumber(sp.TraitNumber))) return false;
                if (sp.Ta == 10) { if (st.Wave3 == null || !ReferenceEquals(st.Wave3.Logic, st.Logic)) return false; }
                else if (st.Wave3 != null) return false;
                if (sp.Ta != 30 && sp.Ta != 10 && sp.Ta != 90 && sp.Ta != 100 && sp.Ta != 110) return false;
            }
            return true;
        }

        /// <summary>v13 公共执行体：所有目标表已解齐且无 Synapse 放行后，逐行逐目标调既有唯一原语 TbApplyTrait（永久/限时到期由该原语与既有回合链承载）。0 RNG。</summary>
        static bool AtomSingleAddTraitRunCore(BattleContext ctx, int owner, string source, StructuredAtomPlan plan, List<UnitState>[] resolved, out int fired)
        {
            fired = 0;
            int n = plan.Steps.Count;
            _atomKit.Inc("executions");
            int buffHits = 0;
            bool tactic = plan.Keyword == null;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                var tr = st.Trait;
                var targets = resolved[i];
                _atomKit.Inc("steps");
                string keyword = TbTraitKeyOfNumber(tr.TraitNumber);
                int writeVal = TbInternalValue(tr.TraitValue);
                int timingBits = TbTimingBits(tr.Expiry);
                bool timed = tr.Expiry != TbPerm;
                string by = "原子引擎[" + AtomAddTraitName + "]·" + plan.CardId + (tactic ? "" : "·" + plan.Keyword) + "·step" + i;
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
                    string state = !ok ? "未生效" : (kv0 > 0 ? ("已有→" + (rec1 > rec0 ? "新挂记录叠加" : "并入已有记录合并")) : "新挂");
                    detail += "#" + j + " " + (t.Name ?? "?") + "(slot=" + slot + (t.IsRemnant ? ",残骸" : "") + (t.IsAlive ? "" : ",已死") + ") "
                        + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + " 写入层数 " + writeVal + "：KwValue " + kv0 + "→" + kv1 + "，记录 " + rec0 + "→" + rec1 + " · " + state
                        + (timed ? " · 限时TempBuff " + tb0 + "→" + tb1 : " · 永久无TempBuff")
                        + (ok ? " ✓" : " ✗未生效");
                }
                ctx.Log(by + "：组合步骤 " + i + "/" + n + " ca30 buffOthers（" + st.TargetShape + " · " + AtomTimedBuffOnlyExpiryLabel(tr.Expiry) + " addTrait(3) " + keyword + "(" + tr.TraitNumber + ") traitValue=" + tr.TraitValue + "（写入层数 " + writeVal + "）· 休眠 damage/summon 仅入闸/投影、⛔不施放 [CardScript__AddEffect.c:461-697 case3]）⇒ 生效 " + stepHits + "/" + targets.Count + " 个目标"
                    + (detail.Length > 0 ? "：" + detail : "（目标表为空）") + "；计数[" + _atomKit.CountersText() + "]");
            }
            fired = buffHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + (tactic ? "·tactic" : "·" + plan.Keyword) + "：按 truth logic 行序组合结算完成 " + n + " 步（buffHits=" + buffHits + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v13 战术正文执行体：先按 truth 行序解齐全部目标表（判不了 ⇒ 计数前 false）→ Synapse 守卫（chosen/任一目标）→ 唯一原语 TbApplyTrait。0 RNG。</summary>
        static bool TryExecuteStructuredAtomSingleAddTraitTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Lane != AtomLaneBodySingleAddTrait || plan.Keyword != null) return false;
            int n;
            if (!AtomSingleAddTraitStepsValid(plan, out n)) return false;
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                string gap;
                var list = AtomSingleAddTraitResolveTargets(ctx, owner, null, chosen, st, out gap);
                if (list == null)
                {
                    ctx.Log("原子引擎[" + st.Kind + "]·" + plan.CardId + "·step" + i + "：目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            // Synapse 守卫（与 v4/v6/v7/v10 同口径，在计数与施加之前）：chosen 或任一已解目标带突触 ⇒ 整卡 false、零计数、零状态，让回旧复读路。
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                return false;
            }
            for (int i = 0; i < n; i++)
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
            string source = string.IsNullOrEmpty(card.Name) ? plan.CardId : card.Name;
            return AtomSingleAddTraitRunCore(ctx, owner, source, plan, resolved, out fired);
        }

        /// <summary>是否命中部队 Rally 单步 AddTrait lane（只读；仅关键词 "rally" 且整卡编译命中）。</summary>
        static bool StructuredAtomRallySingleAddTraitOwnsKeyword(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            if (!string.Equals(keyword, AtomSingleAddTraitKeyRally, StringComparison.OrdinalIgnoreCase)) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan)) return false;
            return plan.Lane == AtomLaneBodySingleAddTrait && string.Equals(plan.Keyword, AtomSingleAddTraitKeyRally, StringComparison.Ordinal);
        }

        /// <summary>v13 部队 Rally 关键词执行体（关键词入口前缀独立分支；非 rally/非本 lane 返回 false 零计数，旧关键词路径逐字继续）。</summary>
        static bool TryExecuteStructuredAtomRallySingleAddTraitKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (!string.Equals(keyword, AtomSingleAddTraitKeyRally, StringComparison.OrdinalIgnoreCase)) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(carrier.Card, out plan)) return false;
            if (plan.Lane != AtomLaneBodySingleAddTrait || !string.Equals(plan.Keyword, AtomSingleAddTraitKeyRally, StringComparison.Ordinal)) return false;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) return false;                                   // 取不到归属 ⇒ 不认领，交回后续链
            int n;
            if (!AtomSingleAddTraitStepsValid(plan, out n)) return false;
            // 部队 Rally 路：载体=打出的单位自身（thisCard）；chosen=Rally 点定目标（可为 null）。无友方战术复读 ⇒ 不做 Synapse 让路（同 v8/v12）。
            var resolved = new List<UnitState>[n];
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i];
                string gap;
                var list = AtomSingleAddTraitResolveTargets(ctx, owner, carrier, chosen, st, out gap);
                if (list == null)
                {
                    ctx.Log("原子引擎[" + st.Kind + "]·" + plan.CardId + "·" + plan.Keyword + "·step" + i + "：目标解算判不了（" + (gap ?? "?") + "）⇒ 整卡不认领、回落旧路（⛔ 不半执行）");
                    return false;
                }
                resolved[i] = list;
            }
            string source = string.IsNullOrEmpty(carrier.Name) ? plan.CardId : carrier.Name;
            return AtomSingleAddTraitRunCore(ctx, owner, source, plan, resolved, out fired);
        }

        /// <summary>v13 只读自检门：是否命中普通正文单步 AddTrait 参数化 lane（独立 lane `body_single_addtrait`；战术正文 + 部队 Rally；不改旧 v1–v12 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsBodySingleAddTraitForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneBodySingleAddTrait;
        }

        /// <summary>v13 只读审计快照（仅供断言/诊断）：仅当卡命中 `body_single_addtrait` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v12 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomBodySingleAddTraitSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneBodySingleAddTrait) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        // ==========================================================================================
        //  会话499 · v14：W3-EC 第一刀 — 部队关键词路 lane `keyword_unit_ec_actions`（owner `atom_keyword_unit_ec_actions`）
        //  适用（只此两卡四行，全部可见 EC 部队 cardType=0 / single ability[0] / 两行 logic / 0 RNG / 0 选择）：
        //    · EC18 Glittering Myriad Infractor · trigger710 Stimulation（被己方战术点选的载体自身受激）：
        //        row0 ca40 buffSelf ta20 永久 AddStats melee+1 range+1（playersAffected=10 为 ca40 不读镜像；ScbApplyAddStats fold1）
        //        row1 ca20 doHeal 固定自疗 1（heal{1,1,vo0} ta20 self；唯一治疗口 RuleCore.HealUnit；truth 同行 buff{bt1,+1攻+1远+1血}是 ca20 不读残键，只入闸/投影，绝不加属性/不抬 MaxHealth）
        //    · EC24 Slaanesh's Spawn · trigger720 Cruelty（行动方带词载体自己）：
        //        row0 ca40 buffSelf ta20 永久 AddStats melee+1（ScbApplyAddStats fold1）
        //        row1 ca40 buffSelf ta20 永久 AddTrait trait460 flank tv0（TbApplyTrait TraitNumber460/TraitValue0/TbPerm）；
        //             truth 同 buff 的 meleeAttackChange=1 是 bt3 休眠残键（CardScript__AddEffect.c:461-520 case3 只读 trait/traitValue/时限，不施加属性；同 r19 AM45/UM33 先例）——只入闸/投影，执行绝不施加第二次攻
        //  不认卡号做执行；`_atomEcFacts` 每卡登记 wf_rulecard 机读整卡 canon（当前均恰 1 ability）；执行体对两卡同一套按 Kind 分派。
        //  ⛔ 独立 lane：v1–v13 的认领/执行/计数/快照面不动；只在 `_atomTriggerBindings` 末尾追加 710/720、TryCompile 在 v13 Rally 前加本 lane 钩、
        //     关键词执行体 owner 确定后按 plan.Lane 加本 lane 分派、通用快照排除名单追加本 lane，代码全部追加在文件末。
        //  认领面 = live truth 整卡 canon 逐字 == 事实表 → ability 头逐格 → 每行逐格白名单 → 运行期投影；truth/canon 不符静默 false 零计数零 Drift；仅运行期投影不符 _atomKit.Drift + 整卡回落旧路。
        //  计数：沿用 B492ATOM 原 kit —— executions 每卡每次执行 1 · steps 每 logic 行 1 · buffed 每次成功 ScbApplyAddStats/TbApplyTrait +1 · declined 仅 fired==0 · applied/stunned 恒 0 · drift 仅投影不符。
        //        HealUnit 不计入 buffed/applied（旧字段语义保持：buffed=属性/Trait 原语成功次数、applied=伤害命中）；独立诊断计数 `_atomEcHealCalls`（调用次数）/`_atomEcHealActual`（实际回血点数之和=HealUnit 返回值>0 累加，满血/溢疗按0记）·
        //        fired = buffHits + healHits（healHits=实际治疗量>0 的行数）；故满血 EC18 fired=1(仅属性) declined0，受伤触发 fired=2(buff+heal) buffed仍1。0 RNG/0 新存储。
        // ==========================================================================================

        sealed class AtomEcRowSpec
        {
            public string Kind, Shape;
            public int Ca, PlayersAffected, Expiry;
            public int Melee, Ranged, Armour, Health;
            public int TraitNumber, TraitValue, DormantMelee, DormantRange, DormantArmour, DormantHealth;
            public int HealAmount;
        }

        sealed class AtomEcFactEntry
        {
            public string CardId, Name, Keyword, AbilityCanon;
            public int Trigger, AbilityContext;
            public string[] LogicCanons;
        }

        static readonly AtomEcFactEntry[] _atomEcFacts =
        {
            new AtomEcFactEntry
            {   // EC18 Glittering Myriad Infractor · 可见 EC 部队 · 2费 2/2/3/0 Infantry · 单 ability trigger710（ctx缺省=0 Play，不落键）
                // row0 ca40 bt1 +1近战+1远程 永久（pa10 休眠镜像）；row1 ca20 固定自疗1（buff bt1 +1/+1/+1血为 ca20 休眠残键）
                CardId = "EC18", Name = "Glittering Myriad Infractor", Keyword = "stimulation", Trigger = 710, AbilityContext = 0,
                AbilityCanon = "trigger=710",
                LogicCanons = new[]
                {
                    "buff=buffType=1;meleeAttackChange=1;rangeAttackChange=1;chosenAbility=40;playersAffected=10;targetCriteria=targetsAffected=20",
                    "buff=buffType=1;healthChange=1;meleeAttackChange=1;rangeAttackChange=1;chosenAbility=20;heal=maxValue=1;minValue=1;playersAffected=10;targetCriteria=targetsAffected=20",
                },
            },
            new AtomEcFactEntry
            {   // EC24 Slaanesh's Spawn · 可见 EC 部队/恶魔 · 3费 3/0/2/0 Daemon · 单 ability trigger720（ctx缺省=0）
                // row0 ca40 bt1 +1近战 永久；row1 ca40 bt3 trait460 flank tv0 永久 + 休眠 melee+1
                CardId = "EC24", Name = "Slaanesh's Spawn", Keyword = "cruelty", Trigger = 720, AbilityContext = 0,
                AbilityCanon = "trigger=720",
                LogicCanons = new[]
                {
                    "buff=buffType=1;meleeAttackChange=1;chosenAbility=40;targetCriteria=targetsAffected=20",
                    "buff=buffType=3;meleeAttackChange=1;trait=460;chosenAbility=40;targetCriteria=targetsAffected=20",
                },
            },
        };

        static int _atomEcHealCalls;
        static int _atomEcHealActual;
        /// <summary>v14 只读诊断：本 lane 调 RuleCore.HealUnit 的次数（累计，ResetStructuredAtomEcForTest 清零）。</summary>
        public static int StructuredAtomEcHealCallsForTest { get { return _atomEcHealCalls; } }
        /// <summary>v14 只读诊断：本 lane 经 HealUnit 实际回血点数之和（满血/溢疗/被拒为0；累计，Reset 清零）。</summary>
        public static int StructuredAtomEcHealActualForTest { get { return _atomEcHealActual; } }
        public static void ResetStructuredAtomEcForTest() { _atomEcHealCalls = 0; _atomEcHealActual = 0; }

        static AtomEcFactEntry AtomEcFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomEcFacts.Length; i++)
                if (string.Equals(_atomEcFacts[i].CardId, id, StringComparison.Ordinal)) return _atomEcFacts[i];
            return null;
        }

        static bool AtomEcWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomEcFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != 0 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) return false;
            var abils = tc.abilities;
            if (abils == null || abils.Length != 1 || abils[0] == null || entry.LogicCanons == null) return false;
            var ab = abils[0];
            if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanon ?? "", StringComparison.Ordinal)) return false;
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != entry.LogicCanons.Length) return false;
            for (int i = 0; i < lgs.Length; i++)
            {
                if (lgs[i] == null) return false;
                if (!string.Equals(GtCanonLogic(lgs[i]) ?? "", entry.LogicCanons[i] ?? "", StringComparison.Ordinal)) return false;
            }
            return true;
        }

        /// <summary>v14 行解码 A：ca40 buffSelf ta20 永久正向固定 AddStats（复用 v12 AtomTimedAddStatsWhy 的封闭 AddStats 形状；四增量全≥0且至少一项>0，VO全0，各种旗标中性）。</summary>
        static string AtomEcDecodeAddStatsRow(CardAbilitiesTruth.LogicDto lg, out AtomEcRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 40) return "AddStats 行 chosenAbility=" + lg.chosenAbility + "≠40";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + " 不在{0,10}";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性";
            if (!PilotTruthHealNeutral(lg.heal)) return "heal 非中性";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "criteria：" + cwhy;
            int m, r, a, h, exp;
            string bwhy = AtomTimedAddStatsWhy(lg.buff, out m, out r, out a, out h, out exp);
            if (bwhy != null) return "AddStats：" + bwhy;
            if (exp != AtomTimedExpiryPermanent) return "到期不是永久 exp=" + exp;
            if (m < 0 || r < 0 || a < 0 || h < 0 || m + r + a + h <= 0) return "四增量不是正向固定值";
            var sp = new AtomEcRowSpec { Kind = AtomAddStatsName, Shape = "ta20_self_addstats_permanent", Ca = 40, PlayersAffected = lg.playersAffected, Expiry = exp, Melee = m, Ranged = r, Armour = a, Health = h };
            spec = sp;
            return null;
        }

        /// <summary>v14 行解码 B1：ca40 buffSelf bt3 trait460(flank) tv0 永久；允许且只记录 meleeAttackChange≥0 休眠残值（只入闸/投影，不施加）。</summary>
        static string AtomEcDecodeAddTraitRow(CardAbilitiesTruth.LogicDto lg, out AtomEcRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 40) return "AddTrait 行 chosenAbility=" + lg.chosenAbility + "≠40";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected 不在{0,10}";
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return "fm/chance/checkCaster 非零";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性";
            if (!PilotTruthHealNeutral(lg.heal)) return "heal 非中性";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "criteria：" + cwhy;
            var b = lg.buff;
            if (b == null) return "buff 缺席";
            if (b.buffType != 3) return "buffType=" + b.buffType + "≠3";
            if (b.trait != 460 || !string.Equals(TbTraitKeyOfNumber(b.trait), "flank", StringComparison.Ordinal)) return "trait=" + b.trait + " 不是 460 flank";
            if (b.traitValue != 0) return "flank 为纯存在词，traitValue 必为0（实得 " + b.traitValue + "）";
            if (b.meleeAttackChange < 0) return "休眠 melee 残键为负";
            if (b.rangeAttackChange != 0 || b.armourChange != 0 || b.healthChange != 0) return "bt3 行带 melee 以外的属性增量";
            if (b.meleeAttackValueOptions != 0 || b.rangeAttackValueOptions != 0 || b.armourValueOptions != 0 || b.healthValueOptions != 0) return "属性增量带动态 VO";
            if (b.costChange != 0 || b.costValueOptions != 0 || b.randomValueChange != 0 || b.newRace != 0) return "cost/random/newRace 非零";
            if (b.triggerEnchantAnim != 0 || b.extrinsic != 0 || b.extrinsicVariable != 0 || b.permanentBuff != 0 || b.doNotStack != 0) return "表现/extrinsic/permanent/doNotStack 旗标非零";
            if (b.markOfChaosType != 0 || b.daemonHostType != 0 || b.mutationType != 0) return "派系特殊类型非零";
            if (b.untilEndOfTurn != 0 || b.untilPlayerTurnStart != 0 || b.untilEnemyTurnStart != 0 || b.untilFollowingPlayerTurnStart != 0 || b.untilNextAttack != 0) return "bt3 在本 lane 只收永久（until* 必须全0）";
            if (b.enchantment != null && (b.enchantment.m_FileID != 0 || b.enchantment.m_PathID != 0)) return "夹带附魔引用";
            if (!string.IsNullOrEmpty(b.effectName) || !string.IsNullOrEmpty(b.effectText)) return "夹带表现文本";
            var sp = new AtomEcRowSpec { Kind = AtomAddTraitName, Shape = "ta20_self_addtrait_flank_perm_dormant_melee", Ca = 40, PlayersAffected = lg.playersAffected, Expiry = AtomTimedExpiryPermanent, TraitNumber = 460, TraitValue = 0, DormantMelee = b.meleeAttackChange };
            spec = sp;
            return null;
        }

        /// <summary>v14 行解码 B2：ca20 doHeal 固定正向自疗 ta20 self；truth 同行 buff 是 ca20 不读的残键，仅以 AddStats 形状校验入闸/投影，绝不施放。</summary>
        static string AtomEcDecodeHealRow(CardAbilitiesTruth.LogicDto lg, out AtomEcRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 20) return "Heal 行 chosenAbility=" + lg.chosenAbility + "≠20";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected 不在{0,10}";
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return "fm/chance/checkCaster 非零";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "criteria：" + cwhy;
            var h = lg.heal;
            if (h == null || h.valueOptions != 0 || h.minValue <= 0 || h.minValue != h.maxValue) return "heal 不是固定正值（须 vo0 且 min==max>0）";
            // 休眠 buff：只校验其是合法的固定正向 bt1（与 v12 同封闭形状）并登记残值，不执行。
            int m, r, a, hp, exp;
            string bwhy = AtomTimedAddStatsWhy(lg.buff, out m, out r, out a, out hp, out exp);
            if (bwhy != null) return "Heal 行休眠 buff 残键形状异常：" + bwhy;
            if (exp != AtomTimedExpiryPermanent) return "Heal 行休眠 buff 到期非永久";
            var sp = new AtomEcRowSpec { Kind = "Heal", Shape = "ta20_self_heal_fixed", Ca = 20, PlayersAffected = lg.playersAffected, Expiry = exp, HealAmount = h.minValue, DormantMelee = m, DormantRange = r, DormantArmour = a, DormantHealth = hp };
            spec = sp;
            return null;
        }

        /// <summary>v14 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomEcRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomEcFactEntry entry, AtomEcRowSpec[] specs)
        {
            if (card == null || tc == null || entry == null || specs == null || specs.Length != 2) return "v14 内部事实/规格不一致";
            if (!card.IsUnit || card.CardType != 0) return "v14 runtime 不是部队 cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != 0) return "v14 runtime Targeted=" + card.Targeted + "≠0";
            if (tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 2) return "v14 truth abilities 形状异常";
            var ownAb = tc.abilities[0];
            // ① TriggerAbilityIndices 整卡逐行 = truth (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
            var all = card.TriggerAbilityIndices;
            if (all == null || all.Length != 2) return "v14 runtime TriggerAbilityIndices 行数=" + (all == null ? "null" : all.Length.ToString()) + "≠2";
            for (int i = 0; i < 2; i++)
            {
                var ar = all[i]; var lg0 = ownAb.logic[i];
                string sig = ar == null ? "null" : (ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa);
                string exp = "0:" + i + ":" + ownAb.trigger + ":" + ownAb.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected;
                if (!string.Equals(sig, exp, StringComparison.Ordinal)) return "v14 runtime TriggerAbilityIndices[" + i + "]=" + sig + " 与 truth " + exp + " 不一致";
            }
            // ② TriggerAbilityRowsOf(trigger) 恰两行 {Ab0,Lg i,Trigger truth,TV0,Ca truth,Pa truth}
            var rows = card.TriggerAbilityRowsOf(entry.Trigger);
            if (rows == null || rows.Length != 2) return "v14 runtime TriggerAbilityRowsOf(" + entry.Trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠2";
            for (int i = 0; i < 2; i++)
            {
                var rr = rows[i]; var sp = specs[i];
                if (rr == null || rr.Ab != 0 || rr.Lg != i || rr.Trigger != entry.Trigger || rr.TriggerValue != 0 || rr.Ca != sp.Ca || rr.Pa != sp.PlayersAffected)
                    return "v14 runtime trigger 行[" + i + "] 不是 {Ab0,Lg" + i + ",Trigger" + entry.Trigger + ",TV0,Ca" + sp.Ca + ",Pa" + sp.PlayersAffected + "}";
            }
            // ③ 36 格：两行都须为纯 ta20 self（复用 v8 严格判据；normal 卡 playerTurn -1/0 哨兵容许）
            if (!card.AbilityTargetCriteriaVersioned) return "v14 runtime abilityTargetCriteria 未知（旧表）";
            for (int i = 0; i < 2; i++)
                if (!AtomUnitAddTraitRuntimeCriteriaSelfOk(card.AbilityTargetCriteriaAt(0, i))) return "v14 runtime AbilityTargetCriteriaAt(0," + i + ") 不是纯 ta20 self 投影";
            // ④ abilityBuffs：truth 两行各一条（row0 bt1；EC18 row1 bt1 残键 / EC24 row1 bt3），逐格等于 truth；活动行另过形状 validator
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null || buffs.Count != 2) return "v14 runtime abilityBuffs 行数=" + (buffs == null ? "null" : buffs.Count.ToString()) + "≠2";
            var seen = new bool[2];
            for (int q = 0; q < buffs.Count; q++)
            {
                var b = buffs[q];
                if (b == null || b.Ab != 0 || b.Lg < 0 || b.Lg > 1) return "v14 runtime abilityBuffs[" + q + "] Ab/Lg 越界或为空";
                int i = b.Lg;
                if (seen[i]) return "v14 runtime abilityBuffs lg=" + i + " 重复";
                seen[i] = true;
                var tb = ownAb.logic[i].buff;
                string eq = AtomSingleAddTraitRuntimeDormantBuffWhy(b, 0, i, tb);
                if (eq != null) return "v14 runtime abilityBuffs 行" + i + " 与 truth 投影不一致：" + eq;
                if (specs[i].Kind == AtomAddStatsName)
                {
                    var a0 = specs[i];
                    var buffSpec = new AtomBuffOnlyRowSpec { Kind = AtomAddStatsName, Shape = a0.Shape, Melee = a0.Melee, Ranged = a0.Ranged, Armour = a0.Armour, Health = a0.Health, Expiry = a0.Expiry };
                    if (!AtomRuntimeTimedAddStatsRowOk(b, i, buffSpec)) return "v14 runtime abilityBuffs 行" + i + " 与活动 AddStats 形状不符（type=" + b.BuffType + " melee=" + b.MeleeAttackChange + " ranged=" + b.RangeAttackChange + " health=" + b.HealthChange + "）";
                }
            }
            if (!seen[0] || !seen[1]) return "v14 runtime abilityBuffs 缺 truth 行";
            // ⑤ damage/heal/mana/summon：逐行与 truth 原值比对（damage 全零中性；EC18 row1 heal{1,1,vo0} 必须真投影；休眠 buff 绝不执行）
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v14 runtime 载荷列未知（旧表）";
            if (card.AbilityManaBuffSole() != null) return "v14 runtime abilityMana 有行（truth 无能量载荷）";
            for (int i = 0; i < 2; i++)
            {
                var lg = ownAb.logic[i];
                var d = card.AbilityDamageAt(0, i);
                int emin = lg.damage != null ? lg.damage.minDamage : 0, emax = lg.damage != null ? lg.damage.maxDamage : 0, etype = lg.damage != null ? lg.damage.damageType : 0, evo = lg.damage != null ? lg.damage.valueOptions : 0;
                if (d == null || d.Ab != 0 || d.Lg != i || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo) return "v14 runtime abilityDamage(0," + i + ") 与 truth 不一致";
                var heal = card.AbilityHealAt(0, i);
                int hmin = lg.heal != null ? lg.heal.minValue : 0, hmax = lg.heal != null ? lg.heal.maxValue : 0, hvo = lg.heal != null ? lg.heal.valueOptions : 0;
                if (hmin == 0 && hmax == 0 && hvo == 0) { if (heal != null) return "v14 runtime abilityHeal(0," + i + ") 非空（truth 无治疗载荷）"; }
                else if (heal == null || heal.Ab != 0 || heal.Lg != i || heal.Min != hmin || heal.Max != hmax || heal.ValueOptions != hvo) return "v14 runtime abilityHeal(0," + i + ") 与 truth 固定自疗不一致";
                if (card.AbilityManaBuffAt(0, i) != null) return "v14 runtime abilityMana(0," + i + ") 非空（truth 无能量载荷）";
                string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(0, i), lg.summon, 0, i);
                if (sw != null) return sw;
            }
            // ⑥ 闸列/隐藏条件
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v14 runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v14 runtime abilityLevelCriteria 非空/未知";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v14 runtime unitConditions 非空/未知";
            CardDef.ConditionSpec csDrop;
            for (int i = 0; i < 2; i++) if (card.TryGetCondition(0, i, "target", out csDrop)) return "v14 runtime unitConditions 有 (0," + i + ",target) 行";
            return null;
        }

        /// <summary>v14 编译：事实表 canon → ability 头/逐行解码 → 运行期投影。只认 EC18/EC24；其余静默 false 零计数零 Drift。</summary>
        static bool TryCompileUnitKeywordEcActionsPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            var entry = AtomEcFactOf(card.Id);
            if (entry == null) return false;
            if (AtomTriggerBoundTo(entry.Keyword) != entry.Trigger) return false;
            if (!AtomEcWholeTruthMatches(tc, entry)) return false;
            var ab = tc.abilities[0];
            if (ab.trigger != entry.Trigger || ab.abilityContext != entry.AbilityContext || ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || lgs.Length != 2 || lgs[0] == null || lgs[1] == null) return false;
            var specs = new AtomEcRowSpec[2];
            AtomEcRowSpec s0 = null, s1 = null;
            if (AtomEcDecodeAddStatsRow(lgs[0], out s0) != null || s0 == null) return false;
            string w1;
            if (lgs[1].chosenAbility == 20) w1 = AtomEcDecodeHealRow(lgs[1], out s1);
            else if (lgs[1].chosenAbility == 40) w1 = AtomEcDecodeAddTraitRow(lgs[1], out s1);
            else w1 = "第二行既非 ca20 自疗也非 ca40 休眠残键 AddTrait";
            if (w1 != null || s1 == null) return false;
            specs[0] = s0; specs[1] = s1;
            string rwhy = AtomEcRuntimeProjectionWhy(card, tc, entry, specs);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            var steps = new List<StructuredAtomStep>(2);
            var kinds = new string[2];
            // row0：永久 AddStats → StructuredStatCostBuffRow 只读视图（执行走唯一 ScbApplyAddStats fold1）
            var addRow = new StructuredStatCostBuffRow
            {
                CardId = card.Id, TriggerNumber = entry.Trigger, Keyword = entry.Keyword, Ca = 40, Pa = s0.PlayersAffected,
                Melee = s0.Melee, Ranged = s0.Ranged, Armour = s0.Armour, Health = s0.Health,
                Ta = 20, FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeSelf = 0, KeywordFilter = 0, TraitsFilter = 0,
            };
            kinds[0] = AtomAddStatsName;
            steps.Add(new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = 0, Ca = 40, Amount = 0, Logic = lgs[0], Wave3 = null, AddStats = addRow, TargetShape = s0.Shape, Expiry = 0, Ec = s0 });
            // row1：Heal（唯一 HealUnit）或 AddTrait（唯一 TbApplyTrait，永久 TbPerm；休眠 melee 只留在 spec/snapshot）
            if (s1.Kind == "Heal")
            {
                kinds[1] = "Heal";
                steps.Add(new StructuredAtomStep { Kind = "Heal", LogicIndex = 1, Ca = 20, Amount = s1.HealAmount, Logic = lgs[1], Wave3 = null, AddStats = null, Trait = null, TargetShape = s1.Shape, Expiry = 0, Ec = s1 });
            }
            else
            {
                var tr = new StructuredTraitBuffRow
                {
                    CardId = card.Id, Name = display, Tactic = false, Keyword = entry.Keyword, TriggerNumber = entry.Trigger, Ca = 40, Pa = s1.PlayersAffected,
                    TraitNumber = s1.TraitNumber, TraitValue = s1.TraitValue, Expiry = TbPerm, Ta = 20,
                    FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeSelf = 0, KeywordFilter = 0, TraitsFilter = 0, ExcludeTrait = 0, MaxTargets = 0, TargetSelectMethod = 0,
                };
                kinds[1] = AtomAddTraitName;
                steps.Add(new StructuredAtomStep { Kind = AtomAddTraitName, LogicIndex = 1, Ca = 40, Amount = 0, Logic = lgs[1], Wave3 = null, AddStats = null, TimedStats = null, TargetShape = s1.Shape, Trait = tr, TraitNumber = s1.TraitNumber, TraitValue = s1.TraitValue, DormantMelee = s1.DormantMelee, DormantRange = 0, Expiry = 0, Ec = s1 });
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = string.Join("+", kinds), Keyword = entry.Keyword, Lane = AtomLaneKeywordUnitEcActions,
                TriggerNumber = entry.Trigger, OwnerCost = card.Cost, Amount = 0, Truth = tc, Ability = ab, Logic = lgs[0], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v14 执行体：严格按 truth 行序 row0 AddStats → row1 Heal 或 AddTrait；目标恒 carrier 自己（ca40 buffSelf 恒 thisCard；ca20 ta20 self 自疗）；0 RNG/0 新存储。</summary>
        static bool TryExecuteStructuredAtomEcKeyword(BattleContext ctx, int owner, UnitState carrier, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null || plan == null || plan.Steps == null || plan.Lane != AtomLaneKeywordUnitEcActions) return false;
            int n = plan.Steps.Count;
            if (n != 2) return false;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i]; var sp = st != null ? st.Ec : null;
                if (st == null || sp == null || st.LogicIndex != i || st.Logic == null || string.IsNullOrEmpty(st.Kind) || st.Wave3 != null || !string.Equals(st.Kind, sp.Kind, StringComparison.Ordinal) || !string.Equals(st.TargetShape, sp.Shape, StringComparison.Ordinal)) return false;
                if (i == 0)
                {
                    if (st.Kind != AtomAddStatsName || sp.Ca != 40 || st.Ca != 40 || st.AddStats == null || st.Trait != null || st.Amount != 0) return false;
                    var w = st.AddStats;
                    if (w.Melee != sp.Melee || w.Ranged != sp.Ranged || w.Armour != sp.Armour || w.Health != sp.Health || w.Ta != 20 || w.Ca != 40) return false;
                }
                else if (st.Kind == "Heal")
                {
                    if (sp.Ca != 20 || st.Ca != 20 || st.AddStats != null || st.Trait != null || st.Amount != sp.HealAmount || sp.HealAmount <= 0) return false;
                }
                else if (st.Kind == AtomAddTraitName)
                {
                    if (sp.Ca != 40 || st.Ca != 40 || st.AddStats != null || st.TimedStats != null || st.Trait == null || sp.TraitNumber != 460 || sp.TraitValue != 0) return false;
                    var t = st.Trait;
                    if (t.TraitNumber != 460 || t.TraitValue != 0 || t.Expiry != TbPerm || t.Ta != 20 || t.Ca != 40 || st.TraitNumber != 460 || st.TraitValue != 0 || st.DormantMelee != sp.DormantMelee) return false;
                }
                else return false;
            }
            _atomKit.Inc("executions");
            int buffHits = 0, healHits = 0;
            string source = string.IsNullOrEmpty(carrier.Name) ? plan.CardId : carrier.Name;
            for (int i = 0; i < n; i++)
            {
                var st = plan.Steps[i]; var sp = st.Ec;
                _atomKit.Inc("steps");
                string by = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·" + plan.Keyword + "·step" + i;
                if (st.Kind == AtomAddStatsName)
                {
                    int a0 = carrier.Attack, r0 = carrier.RangedAttack, ar0 = carrier.Armor, h0 = carrier.Health, mh0 = carrier.MaxHealth;
                    bool ok = ScbApplyAddStats(ctx, carrier, st.AddStats, 1, by);
                    if (ok) { buffHits++; _atomKit.Inc("buffed"); }
                    ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca40 buffSelf 永久 addStats melee+" + sp.Melee + " ranged+" + sp.Ranged + " armour+" + sp.Armour + " health+" + sp.Health + "（fold=1）⇒ " + (ok ? "已施加到 " + carrier.Name + "（Attack " + a0 + "→" + carrier.Attack + " RangedAttack " + r0 + "→" + carrier.RangedAttack + " Armour " + ar0 + "→" + carrier.Armor + " Health " + h0 + "/" + mh0 + "→" + carrier.Health + "/" + carrier.MaxHealth + "）" : "未施加") + "；计数[" + _atomKit.CountersText() + "]");
                }
                else if (st.Kind == AtomAddTraitName)
                {
                    int a0 = carrier.Attack, r0 = carrier.RangedAttack, ar0 = carrier.Armor, h0 = carrier.Health, mh0 = carrier.MaxHealth;
                    bool ok = TbApplyTrait(ctx, carrier, st.Trait, owner, source, by);
                    if (ok) { buffHits++; _atomKit.Inc("buffed"); }
                    ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca40 buffSelf bt3 AddTrait trait=" + st.TraitNumber + "(" + (TbTraitKeyOfNumber(st.TraitNumber) ?? "?") + ") tv=" + st.TraitValue + " 到期=永久（休眠 melee+" + st.DormantMelee + " 只入闸/投影，不施加）⇒ " + (ok ? "已施加到 " + carrier.Name + "（Attack " + a0 + "→" + carrier.Attack + " RangedAttack " + r0 + "→" + carrier.RangedAttack + " Armour " + ar0 + "→" + carrier.Armor + " Health " + h0 + "/" + mh0 + "→" + carrier.Health + "/" + carrier.MaxHealth + " Has(flank)=" + carrier.Has("flank") + "）" : "未施加") + "；计数[" + _atomKit.CountersText() + "]");
                }
                else if (st.Kind == "Heal")
                {
                    int h0 = carrier.Health, mh0 = carrier.MaxHealth;
                    _atomEcHealCalls++;
                    int actual = HealUnit(ctx, carrier, st.Amount, false);
                    if (actual > 0) { _atomEcHealActual += actual; healHits++; }
                    ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca20 doHeal 固定自疗 " + st.Amount + "（唯一口 RuleCore.HealUnit；truth 残键 buff 不施放）⇒ Health " + h0 + "/" + mh0 + "→" + carrier.Health + "/" + carrier.MaxHealth + " 实际治疗=" + actual + "；原子计数[" + _atomKit.CountersText() + "] 本lane累计 healCalls=" + _atomEcHealCalls + " healed=" + _atomEcHealActual);
                }
                else return false; // 编译期已封闭；到不了（计数前防御）
            }
            fired = buffHits + healHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·" + plan.Keyword + "：v14 EC 两步按 truth 行序结算完成（buffHits=" + buffHits + " healHits=" + healHits + "，实际治疗=" + _atomEcHealActual + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v14 只读自检门：是否命中 EC 关键词部队多步 lane（独立 lane；不改 v1–v13 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsKeywordUnitEcActionsForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneKeywordUnitEcActions;
        }

        /// <summary>v14 只读审计快照（仅供断言/诊断）：仅当卡命中 `keyword_unit_ec_actions` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v13 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomKeywordUnitEcActionsSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneKeywordUnitEcActions) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        // ==========================================================================================
        //  会话500 · v15：普通卡「固定治疗」参数化 lane `heal_fixed`（owner `atom_heal_fixed`）
        //  适用（只此两卡两行，整卡闭合）：
        //    · GOF18 Painboy Sniklaw · 可见 Goff 部队（5费 6/3/6/0 Infantry · 静态 talent+rally · targeted=1）
        //        abilities[0] trigger0 ThisCardPlayed（卡面 Rally；关键词入口 "rally"）：ca20 doHeal heal{3,3,vo0} · ta30 点定 chosen；
        //        同行 summon{unitsToSummon=[Sawbonez b4d6d186eb95a3f468013c5be649ee3b]} 是 ca20 不读的休眠残键（只入闸/投影，⛔不召唤）；
        //        abilities[1] trigger46 Talent ca100（Sawbonez）归既有 TalentGrant（整卡 canon 一并钉住，本 lane 不执行）。
        //    · 6e6d14006d8e9514b83a6c99e572081c Quail · 隐藏 EmperorsChildren 战术 CombatElixir(spellType260) · 0费 targeted=1
        //        单 ability trigger0 ctx50(InPlayOrCementery)：ca20 doHeal heal{2,2,vo0} · ta30 点定 chosen；无任何休眠载荷。
        //  不认卡号做执行；`_atomHealFixedFacts` 只是每卡机读 canon 事实表（wf_rulecard.py show 原样登记）；执行体对两卡同一套。
        //  ⛔ 独立 lane：v1–v14 的编译分支/谓词/执行体/日志/计数/快照面逐字不动；本 lane 只在
        //     TryCompileStructuredAtomPlan（部队 Rally 前缀，v13 行之后）、TryCompileTacticAtomPlan（战术正文前缀，v13 行之后）、
        //     StructuredAtomHandlesKeyword / TryExecuteStructuredAtomKeyword（v13 rally 分支之前；事实表互斥，非本 lane 不编译）、TryExecuteStructuredAtomTactic（按 plan.Lane 分派）、
        //     通用快照排除名单末尾出现；旧绑定表不扩（TriggerBindingCount 仍 6，rally 仍不登记）。
        //
        //  原版证据（本轮实读 d:/2/tools/decomp_full + d:/2/tools/cpp2il/out_il2csharp）：
        //    · 入口：战术/部队从手牌打出，同一张卡既作 thisCard 又作 cardPlayed，targetCard=action+0x20 玩家点定
        //      （BattleManager._ResolvePlayCardFromHand_d__447__MoveNext.c:1081 → CardScript__ResolveCardPlayed → RawCardScript__OnCardPlayedWithTarget：
        //       thisCard==cardPlayed 且（!targeted 或 targetCard!=null）⇒ TriggerAbilities(ThisCardPlayed=0, manager, thisCard, cardPlayed, targetCard)）。
        //      引擎落点：RuleCore.PlayCardCore:4221 FireTriggerOnBoard(ctx, unit, KeywordTable.Rally, chosen)（部队 Rally → 关键词 "rally" → Pilot → Atom）；
        //      战术正文 tr0 targeted：PlayTacticBodyDeferred → RunTacticBodyOpsWithGatedTraitR2Owner → … → RunTacticBodyOpsWithDamageHealOwner 顶部 Atom（chosen=玩家点定）。
        //    · ca20 doHeal：AbilityLogic__PlayAbility.c:1262-1306 —— healCriteria(+0x48) 的 valueOptions/min/max 经 GetValueFromCriteria 算一次；
        //      目标表 Count<2 ⇒ HealOneCharacter(targets[0],…)，否则 HealMultipleCharacters(targets,…)；只读 healCriteria / targets / multiplier：
        //      不读 buff/handBuff/manaBuff/summon/damage。GetValueFromCriteria.c:32-36：vo0 且 min==max ⇒ 直接返回 min（不掷骰）。
        //    · ta30 target：AbilityLogic__GetTargets.c:192-207 —— 仅 targetCard!=null 时加入静态池即返；不筛阵营/卡种/残骸/关键词、不裁剪（0 RNG）。
        //      ⇒ chosen 是残骸（仍在场 inPlay、1/1 满血）合法进池但治疗量 0；chosen 为 null ⇒ 空表不施放；chosen 已死 ⇒ 不在场不施放。
        //    · 落地：BattleManager__HealOneCharacter.c:17-120 入队 AddAutoActionToQueue 并 RecordPendingHealing；
        //      BattleManager._ResolveHeal_d__491__MoveNext.c:94-112/121-129 对 IsInPlay（CardState ∈{2,15,3,17}）的目标才调 CardScript__Heal
        //      （CardScript__IsInPlay.c:3-14；残骸 cardState 仍 inPlay ⇒ 可进但满血）；CardScript._Heal_d__468__MoveNext.c:103-137：
        //      Health>0 → 非 corrupt(0x140) → 实际量=min(请求, MaxHealth−Health) → healed>0 才播/记；_ResolveHeal…:89 LogHeal。
        //      ⇒ 本 lane 唯一落地口 = RuleCore.HealUnit(ctx, target, amount, false)（同口径：≤0 拒 / corrupt 拒 / min(MaxHealth−Health) 封顶 / healed>0 才 Emit Heal + Tally.AddHealDone）。
        //  Synapse：战术正文路沿用 v4/v6/v7/v10/v13 口径 —— chosen 带 KeywordTable.Synapse ⇒ false 零计数零状态让回旧复读路；部队 Rally 路同 v8/v12/v13 不做（无友方战术复读）。
        //  计数（沿用 B492ATOM 原 kit，旧字段语义不变）：executions 每卡每次执行 1 · steps 每认领 Heal 行 1（每卡恒 1）· buffed 恒 0（仅成功 Scb/Tb 计）· applied/stunned 恒 0 · declined 仅整卡合计 0 次实际回血 ·
        //    drift 仅运行期投影不符。独立诊断（⛔ 不读写 v14 专属 _atomEcHealCalls/_atomEcHealActual）：_atomHealFixedCalls = 调 RuleCore.HealUnit 次数（仅对候选表中非 null 且 IsAlive 的目标；ta30 至多 1）；
        //    _atomHealFixedActual = 实际回血点数之和（HealUnit 返回值>0 累加，满血/溢疗/corrupt 为 0）。fired = healHits（实际回血>0 的行数，恒 0/1）。
        //    故满血/残骸/corrupt：exec1 steps1 calls1 actual0 declined1 fired0；受伤实际回血>0：declined0 fired1；chosen null/已死：calls0 actual0 declined1 fired0。0 RNG/0 新存储。
        //  版本化只读审计：通用 StructuredAtomSnapshotForTest 对新 lane 返回空；v6–v14 专属面不看新 lane；
        //    新增 StructuredAtomOwnsHealFixedForTest / StructuredAtomHealFixedSnapshotForTest / StructuredAtomHealFixedCallsForTest / StructuredAtomHealFixedActualForTest / ResetStructuredAtomHealFixedForTest。
        // ==========================================================================================

        sealed class AtomHealFixedRowSpec
        {
            public string Shape;
            public int Ca, Amount, Ta;
        }

        sealed class AtomHealFixedFactEntry
        {
            public string CardId, Name, Keyword;
            public int CardType, Targeted, Trigger, AbilityIndex, AbilityContext;
            public int[] OwnedLogic;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
        }

        static readonly AtomHealFixedFactEntry[] _atomHealFixedFacts =
        {
            new AtomHealFixedFactEntry
            {   // GOF18 Painboy Sniklaw · 可见 Goff 部队 · 5费 6/3/6/0 Infantry · 静态 talent(845)+rally(10) · targeted=1 useOverDraw=1
                // ab0 trigger0 Rally：ca20 doHeal heal{3,3,vo0} ta30 chosen；同行休眠 summon=[Sawbonez b4d6…] 只入闸/投影不召唤
                // ab1 trigger46 Talent：ca100 createCardInHand [Sawbonez] 归 structured_talentgrant_wave1（本 lane 不执行，只锁整卡 canon）
                CardId = "GOF18", Name = "Painboy Sniklaw", CardType = 0, Targeted = 1, Trigger = 0, AbilityIndex = 0, AbilityContext = 0, Keyword = "rally",
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { null, "trigger=46" },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "chosenAbility=20;heal=maxValue=3;minValue=3;summon=unitsToSummon=[\"b4d6d186eb95a3f468013c5be649ee3b\"];targetCriteria=targetsAffected=30",
                    },
                    new[]
                    {
                        "chosenAbility=100;summon=unitsToSummon=[\"b4d6d186eb95a3f468013c5be649ee3b\"]",
                    },
                },
            },
            new AtomHealFixedFactEntry
            {   // 6e6d… Quail · 隐藏 EmperorsChildren 战术 CombatElixir(spellType260) · 0费 targeted=1 · 单 ability trigger0 ctx50
                // 单行 ca20 doHeal heal{2,2,vo0} ta30 chosen；无 buff/summon/damage 残键
                CardId = "6e6d14006d8e9514b83a6c99e572081c", Name = "Quail", CardType = 20, Targeted = 1, Trigger = 0, AbilityIndex = 0, AbilityContext = 50, Keyword = null,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new string[] { "abilityContext=50" },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "chosenAbility=20;heal=maxValue=2;minValue=2;targetCriteria=targetsAffected=30",
                    },
                },
            },
        };

        static int _atomHealFixedCalls;
        static int _atomHealFixedActual;
        /// <summary>v15 只读诊断：本 lane 调 RuleCore.HealUnit 的次数（累计，ResetStructuredAtomHealFixedForTest 清零；⛔ 与 v14 EC 计数互不相干）。</summary>
        public static int StructuredAtomHealFixedCallsForTest { get { return _atomHealFixedCalls; } }
        /// <summary>v15 只读诊断：本 lane 经 HealUnit 实际回血点数之和（满血/溢疗/corrupt/被拒为 0；累计，Reset 清零）。</summary>
        public static int StructuredAtomHealFixedActualForTest { get { return _atomHealFixedActual; } }
        public static void ResetStructuredAtomHealFixedForTest() { _atomHealFixedCalls = 0; _atomHealFixedActual = 0; }

        static AtomHealFixedFactEntry AtomHealFixedFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomHealFixedFacts.Length; i++)
                if (string.Equals(_atomHealFixedFacts[i].CardId, id, StringComparison.Ordinal)) return _atomHealFixedFacts[i];
            return null;
        }

        /// <summary>v15 整卡 truth canon 闸：全部 ability 的 GtCanonAbility + 每行 GtCanonLogic 逐字等于事实表；卡种/targeted/无主动替代同事实表。</summary>
        static bool AtomHealFixedWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomHealFixedFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != entry.CardType || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != entry.Targeted) return false;
            var abils = tc.abilities;
            if (abils == null || entry.AbilityCanons == null || entry.LogicCanons == null || abils.Length != entry.AbilityCanons.Length || abils.Length != entry.LogicCanons.Length) return false;
            for (int a = 0; a < abils.Length; a++)
            {
                var ab = abils[a];
                if (ab == null) return false;
                if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanons[a] ?? "", StringComparison.Ordinal)) return false;
                var lgs = ab.logic; var want = entry.LogicCanons[a];
                if (lgs == null || want == null || lgs.Length != want.Length) return false;
                for (int l = 0; l < lgs.Length; l++)
                {
                    if (lgs[l] == null) return false;
                    if (!string.Equals(GtCanonLogic(lgs[l]) ?? "", want[l] ?? "", StringComparison.Ordinal)) return false;
                }
            }
            return true;
        }

        /// <summary>v15 活动行解码：ca20 doHeal 固定正值（vo0 且 min==max>0；金额只取 heal.minValue）+ ta30 纯点定（AtomChosenTa30Why）。
        /// playersAffected∈{0,10} 为 ca20 不读的休眠镜像；damage/buff/handBuff/manaBuff/multiplier 必须中性/缺席；summon 是 ca20 不读的休眠残键（GOF18 带 Sawbonez），仅入闸/运行期投影比对，⛔ 不召唤。返回 null=吻合。</summary>
        static string AtomHealFixedRowTruthWhy(CardAbilitiesTruth.LogicDto lg, out AtomHealFixedRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 20) return "chosenAbility=" + lg.chosenAbility + "≠20(doHeal)";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + " 不在{0,10}";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席（动态倍率不归本 lane）";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性（ca20 只读治疗块，本 lane 不收带伤害行）";
            if (!PilotTruthBuffNeutral(lg.buff)) return "buff 非中性（ca20 只读治疗块，本 lane 不收带残键 buff 行）";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            var h = lg.heal;
            if (h == null || h.valueOptions != 0 || h.minValue <= 0 || h.minValue != h.maxValue) return "heal 不是固定正值（须 vo0 且 min==max>0；实得 min=" + (h != null ? h.minValue : 0) + " max=" + (h != null ? h.maxValue : 0) + " vo=" + (h != null ? h.valueOptions : 0) + "）";
            string cwhy = AtomChosenTa30Why(lg.targetCriteria);
            if (cwhy != null) return "criteria：" + cwhy;
            spec = new AtomHealFixedRowSpec { Shape = "ta30_chosen", Ca = 20, Amount = h.minValue, Ta = 30 };
            return null;
        }

        /// <summary>v15 运行期 36 格投影：纯 ta30 点定（普通卡 playerTurn=-1/0 哨兵容许；其余 35 格全 0/空；空数组 null/[] 等价）。</summary>
        static bool AtomHealFixedRuntimeCriteriaOk(CardDef.CountSetSpec s, AtomHealFixedRowSpec r)
        {
            if (s == null || r == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == r.Ta && r.Ta == 30 && s.FriendlyUnits == 0 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 0 && s.IncludeRemnants == 0
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v15 运行期投影闸（只读 CardDef/CardDatabase/truth）。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomHealFixedRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomHealFixedFactEntry entry, AtomHealFixedRowSpec[] specs)
        {
            if (card == null || tc == null || entry == null || specs == null || entry.OwnedLogic == null || specs.Length != entry.OwnedLogic.Length || specs.Length != 1) return "v15 内部事实/规格不一致";
            if (tc.abilities == null || entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length || tc.abilities[entry.AbilityIndex] == null) return "v15 事实表 AbilityIndex 越界";
            if (card.CardType != entry.CardType || card.IsUnit != (entry.CardType == 0)) return "v15 runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与事实表 " + entry.CardType + " 不一致";
            if (card.Targeted != entry.Targeted) return "v15 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + entry.Targeted + " 不一致";
            var ownAb = tc.abilities[entry.AbilityIndex];
            // ① TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
            var all = card.TriggerAbilityIndices;
            if (all == null) return "v15 runtime TriggerAbilityIndices 未知（旧表）";
            var expIdx = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0 == null || ab0.logic == null) return "v15 truth abilities[" + ai + "] 结构异常";
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    if (lg0 == null) return "v15 truth abilities[" + ai + "].logic[" + li + "] 为 null";
                    expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expIdx.Count) return "v15 runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
            for (int i = 0; i < expIdx.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "v15 runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "v15 runtime TriggerAbilityIndices[" + i + "]=" + sig + " 与 truth " + expIdx[i] + " 不一致";
            }
            // ② TriggerAbilityRowsOf(entry.Trigger) = truth 全部该 trigger 行（本 lane 只执行 OwnedLogic 子集；GOF18 的 ab1 Talent 行不在其中但整卡 canon 已锁）
            var rows = card.TriggerAbilityRowsOf(entry.Trigger);
            var expRows = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != entry.Trigger) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (rows == null || rows.Length != expRows.Count) return "v15 runtime TriggerAbilityRowsOf(" + entry.Trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "v15 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "v15 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "]=" + rsig + " 与 truth " + expRows[i] + " 不一致";
            }
            int ownedLi = entry.OwnedLogic[0]; var sp = specs[0];
            if (ownedLi < 0 || ownedLi >= ownAb.logic.Length || ownAb.logic[ownedLi] == null) return "v15 事实表 OwnedLogic[0]=" + ownedLi + " 越界";
            if (ownAb.trigger != entry.Trigger) return "v15 事实表 OwnedLogic 所属 ability trigger 与 Trigger 不一致";
            // ③ 36 格逐格（活动行纯 ta30 点定）
            if (!card.AbilityTargetCriteriaVersioned) return "v15 runtime abilityTargetCriteria 未知（旧表）";
            if (!AtomHealFixedRuntimeCriteriaOk(card.AbilityTargetCriteriaAt(entry.AbilityIndex, ownedLi), sp)) return "v15 runtime AbilityTargetCriteriaAt(" + entry.AbilityIndex + "," + ownedLi + ") 与 truth 行" + ownedLi + " 形状(" + sp.Shape + ")不一致";
            // ④ abilityBuffs：truth 无任何非零 buff 载荷（整卡 canon 已锁）⇒ 运行期必须为空表（null=整列未知也拒）
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v15 runtime abilityBuffs 未知（旧表）";
            if (buffs.Count != 0) return "v15 runtime abilityBuffs 行数=" + buffs.Count + "≠0（truth 无 buff 载荷）";
            // ⑤ damage/heal/mana/summon：整卡全部 truth 行逐行投影（休眠 summon 只入闸/投影，⛔ 不召唤；heal 是真活动载荷）
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v15 runtime 载荷列未知（旧表）";
            if (card.AbilityManaBuffSole() != null) return "v15 runtime abilityMana 有行（truth 无能量载荷）";
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg = ab2.logic[li];
                    var d = card.AbilityDamageAt(ai, li);
                    int emin = lg.damage != null ? lg.damage.minDamage : 0, emax = lg.damage != null ? lg.damage.maxDamage : 0, etype = lg.damage != null ? lg.damage.damageType : 0, evo = lg.damage != null ? lg.damage.valueOptions : 0;
                    if (d == null || d.Ab != ai || d.Lg != li || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo) return "v15 runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致（ca20 不读伤害；只入闸）";
                    var heal = card.AbilityHealAt(ai, li);
                    int hmin = lg.heal != null ? lg.heal.minValue : 0, hmax = lg.heal != null ? lg.heal.maxValue : 0, hvo = lg.heal != null ? lg.heal.valueOptions : 0;
                    if (hmin == 0 && hmax == 0 && hvo == 0) { if (heal != null) return "v15 runtime abilityHeal(" + ai + "," + li + ") 非空（truth 无治疗载荷）"; }
                    else if (heal == null || heal.Ab != ai || heal.Lg != li || heal.Min != hmin || heal.Max != hmax || heal.ValueOptions != hvo) return "v15 runtime abilityHeal(" + ai + "," + li + ") 与 truth 固定治疗不一致";
                    if (card.AbilityManaBuffAt(ai, li) != null) return "v15 runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                    string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lg.summon, ai, li);
                    if (sw != null) return "v15 " + sw;
                }
            }
            var sole = card.AbilityHealSole();
            if (sole == null || sole.Ab != entry.AbilityIndex || sole.Lg != ownedLi || sole.Min != sp.Amount || sole.Max != sp.Amount || sole.ValueOptions != 0) return "v15 runtime abilityHeal 唯一行与事实表活动治疗(ab" + entry.AbilityIndex + ",lg" + ownedLi + "," + sp.Amount + ")不一致";
            // ⑥ 闸列/隐藏条件：truth 两卡均无任何 ability/level criteria 行、无 unitConditions
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v15 runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v15 runtime abilityLevelCriteria 非空/未知";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v15 runtime unitConditions 非空/未知";
            CardDef.ConditionSpec csDrop;
            if (card.TryGetCondition(entry.AbilityIndex, ownedLi, "target", out csDrop)) return "v15 runtime unitConditions 有活动行 target 条件";
            return null;
        }

        /// <summary>v15 编译公共体：事实表 canon 逐字命中 → 目标 ability 头/逐行逐格 → 运行期投影。truth/canon 不符静默 false 零 Drift；仅运行期投影不符记 Drift。</summary>
        static bool TryCompileHealFixedPlan(CardDef card, CardAbilitiesTruth.CardDto tc, int expectedCardType, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || tc == null) return false;
            var entry = AtomHealFixedFactOf(card.Id);
            if (entry == null || entry.CardType != expectedCardType) return false;       // 不在事实表/卡种不符：静默 false（零计数零 Drift）
            if (!AtomHealFixedWholeTruthMatches(tc, entry)) return false;
            if (entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length) return false;
            var ab = tc.abilities[entry.AbilityIndex];
            if (ab == null) return false;
            if (ab.trigger != entry.Trigger || ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0 || ab.abilityContext != entry.AbilityContext) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || entry.OwnedLogic == null || entry.OwnedLogic.Length != 1) return false;
            int li = entry.OwnedLogic[0];
            if (li < 0 || li >= lgs.Length || lgs[li] == null) return false;
            AtomHealFixedRowSpec sp;
            if (AtomHealFixedRowTruthWhy(lgs[li], out sp) != null || sp == null) return false;
            string rwhy = AtomHealFixedRuntimeProjectionWhy(card, tc, entry, new[] { sp });
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            var steps = new List<StructuredAtomStep>(1)
            {
                new StructuredAtomStep { Kind = AtomHealFixedName, LogicIndex = li, Ca = 20, Amount = sp.Amount, Logic = lgs[li], Wave3 = null, AddStats = null, Trait = null, TimedStats = null, TargetShape = sp.Shape, Expiry = 0, Ec = null, HealFixed = sp },
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = AtomHealFixedName, Keyword = entry.Keyword, Lane = AtomLaneHealFixed,
                TriggerNumber = entry.Trigger, OwnerCost = card.Cost, Amount = sp.Amount, Truth = tc, Ability = ab, Logic = lgs[li], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v15 战术正文编译（cardType=20；事实表 Keyword=null；只读 live truth + 事实表 + 运行期投影）。</summary>
        static bool TryCompileTacticHealFixedPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            var entry = card != null ? AtomHealFixedFactOf(card.Id) : null;
            if (entry == null || entry.CardType != 20 || entry.Keyword != null) return false;
            return TryCompileHealFixedPlan(card, tc, 20, out plan);
        }

        /// <summary>v15 部队 Rally 编译（cardType=0；事实表 Keyword="rally"；只读 live truth + 事实表 + 运行期投影）。</summary>
        static bool TryCompileUnitRallyHealFixedPlan(CardDef card, CardAbilitiesTruth.CardDto tc, out StructuredAtomPlan plan)
        {
            plan = null;
            var entry = card != null ? AtomHealFixedFactOf(card.Id) : null;
            if (entry == null || entry.CardType != 0 || !string.Equals(entry.Keyword, AtomHealFixedKeyRally, StringComparison.Ordinal)) return false;
            return TryCompileHealFixedPlan(card, tc, 0, out plan);
        }

        /// <summary>v15 防御性步骤核对（编译期已封闭；到不了 false）。</summary>
        static bool AtomHealFixedStepsValid(StructuredAtomPlan plan, out int n)
        {
            n = 0;
            if (plan == null || plan.Steps == null || plan.Lane != AtomLaneHealFixed || plan.TriggerNumber != 0) return false;
            n = plan.Steps.Count;
            if (n != 1) return false;
            var st = plan.Steps[0];
            if (st == null || st.HealFixed == null || st.Logic == null) return false;
            var sp = st.HealFixed;
            if (st.Kind != AtomHealFixedName || st.Ca != 20 || sp.Ca != 20 || st.Amount != sp.Amount || sp.Amount <= 0) return false;
            if (sp.Ta != 30 || !string.Equals(sp.Shape, "ta30_chosen", StringComparison.Ordinal) || !string.Equals(st.TargetShape, sp.Shape, StringComparison.Ordinal)) return false;
            if (st.Wave3 != null || st.AddStats != null || st.TimedStats != null || st.Trait != null || st.Ec != null) return false;
            if (st.LogicIndex < 0 || st.Logic.chosenAbility != 20 || st.Logic.heal == null || st.Logic.heal.minValue != sp.Amount) return false;
            return true;
        }

        /// <summary>v15 公共执行体：ta30 点定 chosen（GetTargets.c:192-207 只把非 null targetCard 入池，不筛不裁）→ 存活目标逐一经唯一口 RuleCore.HealUnit(ctx,t,amount,false) 落地。0 RNG/0 新存储。</summary>
        static bool AtomHealFixedRunCore(BattleContext ctx, int owner, StructuredAtomPlan plan, UnitState chosen, bool tactic, out int fired)
        {
            fired = 0;
            _atomKit.Inc("executions");
            var st = plan.Steps[0];
            _atomKit.Inc("steps");
            string by = "原子引擎[" + AtomHealFixedName + "]·" + plan.CardId + (tactic ? "" : "·" + plan.Keyword) + "·step0";
            int healHits = 0;
            if (chosen == null)
            {
                ctx.Log(by + "：ca20 doHeal 固定 " + st.Amount + " · ta30_chosen 空表（chosen=null）⇒ 0 目标不施放；计数[" + _atomKit.CountersText() + "]");
            }
            else if (!chosen.IsAlive)
            {
                ctx.Log(by + "：ca20 doHeal 固定 " + st.Amount + " · ta30_chosen 目标 " + (chosen.Name ?? "?") + " 已不在场（IsAlive=false）⇒ 不施放（原版 _ResolveHeal 只对 IsInPlay 目标调 Heal）；计数[" + _atomKit.CountersText() + "]");
            }
            else
            {
                int h0 = chosen.Health, mh0 = chosen.MaxHealth;
                _atomHealFixedCalls++;
                int actual = HealUnit(ctx, chosen, st.Amount, false);
                if (actual > 0) { _atomHealFixedActual += actual; healHits++; }
                ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca20 doHeal 固定治疗 " + st.Amount + " · ta30_chosen 点定 " + (chosen.Name ?? "?") + (chosen.IsRemnant ? "（残骸）" : "") + " → 唯一口 RuleCore.HealUnit（休眠 summon 仅入闸/投影、⛔不召唤/不施放其它残键）⇒ Health " + h0 + "/" + mh0 + "→" + chosen.Health + "/" + chosen.MaxHealth + " 实际治疗=" + actual + "；原子计数[" + _atomKit.CountersText() + "] 本lane累计 healCalls=" + _atomHealFixedCalls + " healed=" + _atomHealFixedActual);
            }
            fired = healHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + (tactic ? "·tactic" : "·" + plan.Keyword) + "：v15 固定治疗结算完成 1 步（healHits=" + healHits + "，实际治疗=" + _atomHealFixedActual + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v15 战术正文执行体：cardType=20 · 单活动行 ta30 chosen 固定治疗；Synapse 让路同 v4/v6/v7/v10/v13（计数前 false 零状态）。</summary>
        static bool TryExecuteStructuredAtomHealFixedTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, StructuredAtomPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || plan == null || plan.Lane != AtomLaneHealFixed || plan.Keyword != null) return false;
            int n;
            if (!AtomHealFixedStepsValid(plan, out n)) return false;
            if (chosen != null && chosen.Has(KeywordTable.Synapse))
            {
                ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                return false;
            }
            return AtomHealFixedRunCore(ctx, owner, plan, chosen, true, out fired);
        }

        /// <summary>v15 只读事实表快筛：该卡是否登记为「部队 Rally 固定治疗」且请求关键词为 rally（不编译、不计数、不记 Drift）。</summary>
        static bool AtomHealFixedIsRallyCard(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            if (!string.Equals(keyword, AtomHealFixedKeyRally, StringComparison.OrdinalIgnoreCase)) return false;
            var entry = AtomHealFixedFactOf(card.Id);
            return entry != null && entry.CardType == 0 && string.Equals(entry.Keyword, AtomHealFixedKeyRally, StringComparison.Ordinal);
        }

        /// <summary>是否命中部队 Rally 固定治疗 lane（只读；仅关键词 "rally" 且整卡编译命中）。</summary>
        static bool StructuredAtomRallyHealFixedOwnsKeyword(CardDef card, string keyword)
        {
            if (!AtomHealFixedIsRallyCard(card, keyword)) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan)) return false;
            return plan.Lane == AtomLaneHealFixed && string.Equals(plan.Keyword, AtomHealFixedKeyRally, StringComparison.Ordinal);
        }

        /// <summary>v15 部队 Rally 关键词执行体（关键词入口前缀独立分支；非 rally/非本 lane 返回 false 零计数，旧关键词路径逐字继续）。</summary>
        static bool TryExecuteStructuredAtomRallyHealFixedKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (!AtomHealFixedIsRallyCard(carrier.Card, keyword)) return false;
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(carrier.Card, out plan)) return false;
            if (plan.Lane != AtomLaneHealFixed || !string.Equals(plan.Keyword, AtomHealFixedKeyRally, StringComparison.Ordinal)) return false;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) return false;                                   // 取不到归属 ⇒ 不认领，交回后续链
            int n;
            if (!AtomHealFixedStepsValid(plan, out n)) return false;
            // 部队 Rally 路：载体=打出的单位自身（thisCard）；chosen=Rally 点定目标（可为 null）。无友方战术复读 ⇒ 不做 Synapse 让路（同 v8/v12/v13）。
            return AtomHealFixedRunCore(ctx, owner, plan, chosen, false, out fired);
        }

        /// <summary>v15 只读自检门：是否命中普通卡固定治疗参数化 lane（独立 lane `heal_fixed`；战术正文 + 部队 Rally；不改旧 v1–v14 ForTest 认领集）。</summary>
        public static bool StructuredAtomOwnsHealFixedForTest(CardDef card)
        {
            if (card == null) return false;
            StructuredAtomPlan plan;
            return TryCompileStructuredAtomPlan(card, out plan) && plan.Lane == AtomLaneHealFixed;
        }

        /// <summary>v15 只读审计快照（仅供断言/诊断）：仅当卡命中 `heal_fixed` lane 时返回 1 条，否则空数组（⛔ 不含 v1–v14 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomHealFixedSnapshotForTest(CardDef card)
        {
            StructuredAtomPlan plan;
            if (!TryCompileStructuredAtomPlan(card, out plan) || plan.Lane != AtomLaneHealFixed) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        // ==========================================================================================
        //  会话500 · v16：EC21 多 ability 关键词路 lane `keyword_unit_ec_multi_ability`（owner `atom_keyword_unit_ec_multi_ability`）
        //  只此一张整卡闭合（全部可见常规卡）：
        //    · EC21 Malgarash the Adamant · EmperorsChildren 部队 Minion/Infantry · 5费 近战3 远程5 血5 甲1 · 印 ecstasy=2、stimulation
        //      abilities[0] trigger715 Ecstasy ctx40：单行 ca20 doHeal ta20 self heal{2,2,vo0}，无 buff/damage/summon 等残键
        //        ⇒ 受伤越线（RuleCore.CheckEcstasyCrossing 无回合闸，原版 ResolveDamageDealt/AddEffect/哨戒预判）时只经唯一口 RuleCore.HealUnit(ctx, carrier, 2, false) 自疗2。
        //      abilities[1] trigger710 Stimulation ctx缺省0：单行 ca40 buffSelf ta20，bt1 rangeAttackChange=+1 永久；truth.heal{2,2,vo0} 是 ca40 不读的休眠残键
        //        ⇒ 只经 ScbApplyAddStats(fold=1) 给载体自己永久 RangedAttack+1；休眠 heal 只入闸/投影，⛔不治疗、不抬血、不碰 v14/v15 计数。
        //  按 requested keyword 选 ability：715→ab0 Heal；710→ab1 AddStats；其它词/未知/非 EC21 立即 false 零计数零状态零 RNG 零日志。
        //  事实表登记整卡两 ability 的 GtCanonAbility/GtCanonLogic；live truth 整卡 canon 逐字命中→两 ability 头/两行解码→整卡运行期投影（两 ability 全查）。
        //  ⛔ 独立 lane：v1–v15 执行体/事实表/计数/绑定表逐字不动；绑定表保持6条（715/710 原已在表）。本 lane 不接无 keyword 的 TryCompileStructuredAtomPlan，
        //     只在 StructuredAtomHandlesKeyword / TryExecuteStructuredAtomKeyword 最前独立分支；运行期漂移 _atomKit.Drift 仅记一次并直接返回 false，⛔ 不再落 v15/v13/通用重复编译。
        //  计数（沿用 B492ATOM 原 kit）：executions 每次触发1 · steps 单行1 · buffed 仅 ScbApplyAddStats 成功 +1（715 Heal 路恒0）· applied/stunned 恒0 · declined 仅 fired==0 · drift 仅运行期投影不符。
        //    本 lane 专属诊断（⛔ 不读写 v14 _atomEcHealCalls/_atomEcHealActual、v15 _atomHealFixedCalls/_atomHealFixedActual）：
        //    _atomEcMultiHealCalls = 调 RuleCore.HealUnit 次数（Heal 路每次 +1；AddStats 路恒不增）；_atomEcMultiHealActual = HealUnit 实际回血返回值>0 累加。
        //    fired = healHits + buffHits（healHits = 实际治疗>0 的 Heal 行数，恒0/1；buffHits = Scb 成功次数，恒0/1）。0 RNG / 0 新存储。
        // ==========================================================================================

        sealed class AtomEcMultiRowSpec
        {
            public string Kind, Shape;
            public int Ca, PlayersAffected, Expiry;
            public int Melee, Ranged, Armour, Health;
            public int HealAmount;
            public int DormantHealMin, DormantHealMax, DormantHealValueOptions;
        }

        sealed class AtomEcMultiFactEntry
        {
            public string CardId, Name;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
        }

        static readonly AtomEcMultiFactEntry[] _atomEcMultiFacts =
        {
            new AtomEcMultiFactEntry
            {   // EC21 Malgarash the Adamant · 2 ability 各1行；truth abilities 顺序 [ab0 715, ab1 710]（运行期 abilityTriggers 顺序 [710,715] 仅展示，⛔不据此配 ability）
                // ab0 canon 无 buff；ab1 canon 的 heal{2,2} 是 ca40 休眠残键（运行期 abilityHeal 只投影 ab0 一行）
                CardId = "EC21", Name = "Malgarash the Adamant",
                AbilityCanons = new[]
                {
                    "abilityContext=40;trigger=715",
                    "trigger=710",
                },
                LogicCanons = new[]
                {
                    new[]
                    {
                        "chosenAbility=20;heal=maxValue=2;minValue=2;targetCriteria=targetsAffected=20",
                    },
                    new[]
                    {
                        "buff=buffType=1;rangeAttackChange=1;chosenAbility=40;heal=maxValue=2;minValue=2;targetCriteria=targetsAffected=20",
                    },
                },
            },
        };

        static int _atomEcMultiHealCalls;
        static int _atomEcMultiHealActual;
        /// <summary>v16 只读诊断：本 lane 调 RuleCore.HealUnit 的次数（仅 ecstasy 715 自疗路；累计，ResetStructuredAtomEcMultiForTest 清零；⛔与 v14/v15 计数互不相干）。</summary>
        public static int StructuredAtomEcMultiHealCallsForTest { get { return _atomEcMultiHealCalls; } }
        /// <summary>v16 只读诊断：本 lane 经 HealUnit 实际回血点数之和（满血/溢疗/corrupt/被拒为0；累计，Reset 清零）。</summary>
        public static int StructuredAtomEcMultiHealActualForTest { get { return _atomEcMultiHealActual; } }
        public static void ResetStructuredAtomEcMultiForTest() { _atomEcMultiHealCalls = 0; _atomEcMultiHealActual = 0; }

        static AtomEcMultiFactEntry AtomEcMultiFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomEcMultiFacts.Length; i++)
                if (string.Equals(_atomEcMultiFacts[i].CardId, id, StringComparison.Ordinal)) return _atomEcMultiFacts[i];
            return null;
        }

        /// <summary>v16 快筛：是否 EC21 事实卡 + requested keyword（经既有绑定表规范化，大小写不敏感）属于本 lane 的 ecstasy/stimulation；不编译不计数不记 Drift。</summary>
        static bool AtomEcMultiRequestCard(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            if (AtomEcMultiFactOf(card.Id) == null) return false;
            string k = AtomKeywordOf(keyword);
            return string.Equals(k, AtomEcMultiKeywordEcstasy, StringComparison.Ordinal) || string.Equals(k, AtomEcMultiKeywordStimulation, StringComparison.Ordinal);
        }

        /// <summary>v16 整卡 truth canon 闸：两 ability 全部 GtCanonAbility + 每行 GtCanonLogic 逐字等于事实表；卡种/主动/替代/targeted 恰为普通部队。</summary>
        static bool AtomEcMultiWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomEcMultiFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != 0 || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != 0) return false;
            var abils = tc.abilities;
            if (abils == null || entry.AbilityCanons == null || entry.LogicCanons == null || abils.Length != entry.AbilityCanons.Length || abils.Length != entry.LogicCanons.Length) return false;
            for (int a = 0; a < abils.Length; a++)
            {
                var ab = abils[a];
                if (ab == null) return false;
                if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanons[a] ?? "", StringComparison.Ordinal)) return false;
                var lgs = ab.logic; var want = entry.LogicCanons[a];
                if (lgs == null || want == null || lgs.Length != want.Length) return false;
                for (int l = 0; l < lgs.Length; l++)
                {
                    if (lgs[l] == null) return false;
                    if (!string.Equals(GtCanonLogic(lgs[l]) ?? "", want[l] ?? "", StringComparison.Ordinal)) return false;
                }
            }
            return true;
        }

        /// <summary>v16 整卡 truth ability 头闸：ab0=715 ctx40、ab1=710 ctx0，各恰1行，两 ability 均无 acting/target/board/multiCount 级 criteria 闸。</summary>
        static bool AtomEcMultiTruthAbilitiesOk(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null || tc.abilities == null || tc.abilities.Length != 2) return false;
            var a0 = tc.abilities[0]; var a1 = tc.abilities[1];
            if (a0 == null || a1 == null) return false;
            if (a0.trigger != 715 || a0.abilityContext != 40 || a0.triggerValue != 0 || a0.priority != 0 || a0.randomAbilityChoice != 0) return false;
            if (a1.trigger != 710 || a1.abilityContext != 0 || a1.triggerValue != 0 || a1.priority != 0 || a1.randomAbilityChoice != 0) return false;
            if (!TruthCriteriaAbsent(a0.actingCardCriteria) || !TruthCriteriaAbsent(a0.targetCriteria) || !TruthCriteriaAbsent(a0.boardCriteria) || !TruthCriteriaAbsent(a0.multiCountCriteria)) return false;
            if (!TruthCriteriaAbsent(a1.actingCardCriteria) || !TruthCriteriaAbsent(a1.targetCriteria) || !TruthCriteriaAbsent(a1.boardCriteria) || !TruthCriteriaAbsent(a1.multiCountCriteria)) return false;
            if (a0.logic == null || a0.logic.Length != 1 || a0.logic[0] == null) return false;
            if (a1.logic == null || a1.logic.Length != 1 || a1.logic[0] == null) return false;
            return true;
        }

        /// <summary>v16 行解码 A（EC21 ab0）：ca20 doHeal 固定自疗2 ta20 self；无任何 buff/damage/mana/summon/handBuff 残键。</summary>
        static string AtomEcMultiDecodeHealTruth(CardAbilitiesTruth.LogicDto lg, out AtomEcMultiRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 20) return "Heal 行 chosenAbility=" + lg.chosenAbility + "≠20";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected 不在{0,10}";
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return "fm/chance/checkCaster 非零";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席";
            if (!PilotTruthDamageNeutral(lg.damage)) return "ca20 行 damage 非中性";
            if (!PilotTruthBuffNeutral(lg.buff)) return "ca20 行 buff 非中性（EC21 ab0 无任何 buff 载荷）";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "criteria：" + cwhy;
            var h = lg.heal;
            if (h == null || h.valueOptions != 0 || h.minValue != 2 || h.maxValue != 2) return "heal 不是固定 2（须 vo0 且 min==max==2；实得 min=" + (h != null ? h.minValue : 0) + " max=" + (h != null ? h.maxValue : 0) + " vo=" + (h != null ? h.valueOptions : 0) + "）";
            spec = new AtomEcMultiRowSpec { Kind = AtomHealFixedName, Shape = "ta20_self_heal_fixed", Ca = 20, PlayersAffected = lg.playersAffected, Expiry = 0, HealAmount = 2 };
            return null;
        }

        /// <summary>v16 行解码 B（EC21 ab1）：ca40 buffSelf 永久 bt1 rangeAttackChange=+1 ta20 self；truth.heal{2,2,vo0} 为 ca40 不读休眠残键，只登记入闸/投影，⛔不施放。</summary>
        static string AtomEcMultiDecodeAddStatsTruth(CardAbilitiesTruth.LogicDto lg, out AtomEcMultiRowSpec spec)
        {
            spec = null;
            if (lg == null) return "logic 行缺席";
            if (lg.chosenAbility != 40) return "AddStats 行 chosenAbility=" + lg.chosenAbility + "≠40";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected 不在{0,10}";
            if (lg.furtherMultiplier != 0 || lg.chanceOfHappening != 0 || lg.checkIfCasterInPlay != 0) return "fm/chance/checkCaster 非零";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席";
            if (!PilotTruthDamageNeutral(lg.damage)) return "ca40 行 damage 非中性";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            if (!AtomSummonNeutral(lg.summon)) return "summon 非中性";
            string cwhy = AtomOnlyTaWhy(lg.targetCriteria, 20); if (cwhy != null) return "criteria：" + cwhy;
            int m, r, a, h, exp;
            string bwhy = AtomTimedAddStatsWhy(lg.buff, out m, out r, out a, out h, out exp);
            if (bwhy != null) return "AddStats：" + bwhy;
            if (exp != AtomTimedExpiryPermanent) return "AddStats 到期不是永久 exp=" + exp;
            if (m != 0 || r != 1 || a != 0 || h != 0) return "EC21 ab1 只收固定 ranged+1（实得 melee=" + m + " ranged=" + r + " armour=" + a + " health=" + h + "）";
            var dh = lg.heal;
            if (dh == null || dh.valueOptions != 0 || dh.minValue != 2 || dh.maxValue != 2) return "ca40 休眠 heal 残键不是固定{2,2,vo0}";
            spec = new AtomEcMultiRowSpec { Kind = AtomAddStatsName, Shape = "ta20_self_addstats_range1_perm_dormant_heal2", Ca = 40, PlayersAffected = lg.playersAffected, Expiry = exp, Melee = 0, Ranged = 1, Armour = 0, Health = 0, HealAmount = 0, DormantHealMin = dh.minValue, DormantHealMax = dh.maxValue, DormantHealValueOptions = dh.valueOptions };
            return null;
        }

        /// <summary>v16 运行期 abilityBuffs 行逐格：全卡唯一行必须 {Ab1,Lg0,!IsHandBuff,BuffType1,Ranged+1,其余增量/费用/旗标/时限全0}。</summary>
        static string AtomEcMultiRuntimeBuffWhy(CardDatabase.AbilityBuffSpec b, AtomEcMultiRowSpec sp)
        {
            if (b == null || sp == null) return "abilityBuffs[0] 为空";
            if (b.Ab != 1 || b.Lg != 0 || b.IsHandBuff) return "abilityBuffs[0] 占位不是 {Ab1,Lg0,!IsHandBuff}（实得 Ab=" + b.Ab + " Lg=" + b.Lg + " hand=" + b.IsHandBuff + "）";
            if (b.BuffType != 1 || b.MeleeAttackChange != sp.Melee || b.RangeAttackChange != sp.Ranged || b.ArmourChange != sp.Armour || b.HealthChange != sp.Health)
                return "abilityBuffs[0] 不是 bt1 固定 melee+0 ranged+1 armour+0 health+0（实得 type=" + b.BuffType + " melee=" + b.MeleeAttackChange + " ranged=" + b.RangeAttackChange + " armour=" + b.ArmourChange + " health=" + b.HealthChange + "）";
            if (b.MeleeAttackValueOptions != 0 || b.RangeAttackValueOptions != 0 || b.ArmourValueOptions != 0 || b.HealthValueOptions != 0) return "abilityBuffs[0] 带动态 valueOptions";
            if (b.CostChange != 0 || b.CostValueOptions != 0 || b.RandomValueChange != 0) return "abilityBuffs[0] 夹带费用/随机增量";
            if (b.Trait != 0 || b.TraitValue != 0 || b.NewRace != 0) return "abilityBuffs[0] 夹带 trait/newRace";
            if (b.PermanentBuff != 0 || b.DoNotStack != 0 || b.MarkOfChaosType != 0 || b.DaemonHostType != 0 || b.MutationType != 0) return "abilityBuffs[0] 夹带 permanent/doNotStack/markOfChaos/daemonHost/mutation 旗标";
            if (b.Extrinsic != 0 || b.ExtrinsicVariable != 0) return "abilityBuffs[0] 夹带 extrinsic 旗标";
            if (b.UntilEndOfTurn != 0 || b.UntilPlayerTurnStart != 0 || b.UntilEnemyTurnStart != 0 || b.UntilFollowingPlayerTurnStart != 0 || b.UntilNextAttack != 0) return "abilityBuffs[0] 不是永久（until* 非零）";
            if (!string.IsNullOrEmpty(b.EnchantmentId) || b.EnchantmentPathId != 0) return "abilityBuffs[0] 夹带附魔引用";
            return null;
        }

        /// <summary>v16 运行期投影闸（只读 CardDef/CardDatabase/live truth）：整卡两 ability 全查，任一漂移返回原因。返回 null=全符。</summary>
        static string AtomEcMultiRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomEcMultiFactEntry entry, AtomEcMultiRowSpec s0, AtomEcMultiRowSpec s1)
        {
            if (card == null || tc == null || entry == null || s0 == null || s1 == null) return "v16 内部事实/规格不一致";
            if (!card.IsUnit || card.CardType != 0) return "v16 runtime 不是部队 cardType=" + card.CardType + " isUnit=" + card.IsUnit;
            if (card.Targeted != 0) return "v16 runtime Targeted=" + card.Targeted + "≠0";
            if (tc.abilities == null || tc.abilities.Length != 2 || tc.abilities[0] == null || tc.abilities[1] == null
                || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1 || tc.abilities[0].logic[0] == null
                || tc.abilities[1].logic == null || tc.abilities[1].logic.Length != 1 || tc.abilities[1].logic[0] == null) return "v16 truth abilities 形状异常";
            // ① 运行期 triggerAbilityIndices 整卡逐行 = truth 两 ability 顺序 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
            var all = card.TriggerAbilityIndices;
            if (all == null) return "v16 runtime TriggerAbilityIndices 未知（旧表）";
            if (all.Length != 2) return "v16 runtime TriggerAbilityIndices 行数=" + all.Length + "≠2";
            string[] expIdx = { "0:0:715:0:20:0", "1:0:710:0:40:0" };
            for (int i = 0; i < 2; i++)
            {
                var ar = all[i];
                if (ar == null) return "v16 runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "v16 runtime TriggerAbilityIndices[" + i + "]=" + sig + " 与事实 " + expIdx[i] + " 不一致";
            }
            // ② 两条 trigger 各自的行投影（715 只应回 ab0/lg0；710 只应回 ab1/lg0）
            var r715 = card.TriggerAbilityRowsOf(715);
            if (r715 == null || r715.Length != 1 || r715[0] == null) return "v16 runtime TriggerAbilityRowsOf(715) 行数≠1";
            string s715 = r715[0].Ab + ":" + r715[0].Lg + ":" + r715[0].Trigger + ":" + r715[0].TriggerValue + ":" + r715[0].Ca + ":" + r715[0].Pa;
            if (!string.Equals(s715, expIdx[0], StringComparison.Ordinal)) return "v16 runtime TriggerAbilityRowsOf(715)[0]=" + s715 + " 与事实 " + expIdx[0] + " 不一致";
            var r710 = card.TriggerAbilityRowsOf(710);
            if (r710 == null || r710.Length != 1 || r710[0] == null) return "v16 runtime TriggerAbilityRowsOf(710) 行数≠1";
            string s710 = r710[0].Ab + ":" + r710[0].Lg + ":" + r710[0].Trigger + ":" + r710[0].TriggerValue + ":" + r710[0].Ca + ":" + r710[0].Pa;
            if (!string.Equals(s710, expIdx[1], StringComparison.Ordinal)) return "v16 runtime TriggerAbilityRowsOf(710)[0]=" + s710 + " 与事实 " + expIdx[1] + " 不一致";
            // ③ 两 ability 两行 36 格逐格纯 ta20 self（normal 卡 playerTurn -1/0 哨兵容许）
            if (!card.AbilityTargetCriteriaVersioned) return "v16 runtime abilityTargetCriteria 未知（旧表）";
            for (int ai = 0; ai < 2; ai++)
                if (!AtomUnitAddTraitRuntimeCriteriaSelfOk(card.AbilityTargetCriteriaAt(ai, 0))) return "v16 runtime AbilityTargetCriteriaAt(" + ai + ",0) 不是纯 ta20 self 投影";
            // ④ abilityBuffs：truth/runtime 唯一行 {Ab1,Lg0,BuffType1,Ranged+1}（ab0 无 buff；ab1 同行休眠 heal 不产生 buff 行）
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v16 runtime abilityBuffs 未知（旧表）";
            if (buffs.Count != 1) return "v16 runtime abilityBuffs 行数=" + buffs.Count + "≠1（只应 ab1/lg0 ranged+1）";
            string bwhy = AtomEcMultiRuntimeBuffWhy(buffs[0], s1); if (bwhy != null) return "v16 " + bwhy;
            // ⑤ 载荷列整卡逐行投影
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "v16 runtime 载荷列未知（旧表）";
            if (card.AbilityManaBuffSole() != null || card.AbilityManaBuffAt(0, 0) != null || card.AbilityManaBuffAt(1, 0) != null) return "v16 runtime abilityMana 有行（truth 两行均无能量载荷）";
            var heal0 = card.AbilityHealAt(0, 0);
            if (heal0 == null || heal0.Ab != 0 || heal0.Lg != 0 || heal0.Min != 2 || heal0.Max != 2 || heal0.ValueOptions != 0) return "v16 runtime abilityHeal(0,0) 与 truth 固定自疗{2,2,vo0}不一致";
            if (card.AbilityHealAt(1, 0) != null) return "v16 runtime abilityHeal(1,0) 非空（truth ab1 的 heal{2,2} 是 ca40 不读休眠残键，运行期不得投影为治疗行）";
            var soleHeal = card.AbilityHealSole();
            if (soleHeal == null || soleHeal.Ab != 0 || soleHeal.Lg != 0 || soleHeal.Min != 2 || soleHeal.Max != 2 || soleHeal.ValueOptions != 0) return "v16 runtime abilityHeal 不是唯一一行 ab0/lg0 固定自疗2";
            var sums = card.AbilitySummons;
            if (sums == null || sums.Length != 2) return "v16 runtime abilitySummon 行数=" + (sums == null ? "null" : sums.Length.ToString()) + "≠2";
            for (int ai = 0; ai < 2; ai++)
            {
                var lg = tc.abilities[ai].logic[0];
                var d = card.AbilityDamageAt(ai, 0);
                int emin = lg.damage != null ? lg.damage.minDamage : 0, emax = lg.damage != null ? lg.damage.maxDamage : 0, etype = lg.damage != null ? lg.damage.damageType : 0, evo = lg.damage != null ? lg.damage.valueOptions : 0;
                if (d == null || d.Ab != ai || d.Lg != 0 || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo) return "v16 runtime abilityDamage(" + ai + ",0) 与 truth 投影不一致";
                string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, 0), lg.summon, ai, 0);
                if (sw != null) return "v16 " + sw;
            }
            // ⑥ 闸列/隐藏条件：truth 两 ability 均无 ability/level criteria 行、无 unitConditions
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v16 runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v16 runtime abilityLevelCriteria 非空/未知";
            var conds = card.Conditions;
            if (!card.ConditionsVersioned || conds == null || conds.Count != 0) return "v16 runtime unitConditions 非空/未知";
            CardDef.ConditionSpec csDrop;
            if (card.TryGetCondition(0, 0, "target", out csDrop) || card.TryGetCondition(1, 0, "target", out csDrop)) return "v16 runtime unitConditions 有 (ab,lg0,target) 行";
            return null;
        }

        /// <summary>v16 按 requested keyword 编译：先整卡事实/truth/两行解码/整卡运行期投影（任一漂移仅记一次 Drift 并 false），再选唯一 ability：715→ab0 Heal / 710→ab1 AddStats。</summary>
        static bool TryCompileEcMultiAbilityPlan(CardDef card, string keyword, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            var entry = AtomEcMultiFactOf(card.Id);
            if (entry == null) return false;
            string k = AtomKeywordOf(keyword);
            if (k == null) return false;
            bool heal = string.Equals(k, AtomEcMultiKeywordEcstasy, StringComparison.Ordinal);
            bool stim = string.Equals(k, AtomEcMultiKeywordStimulation, StringComparison.Ordinal);
            if (!heal && !stim) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            if (!AtomEcMultiWholeTruthMatches(tc, entry)) return false;
            if (!AtomEcMultiTruthAbilitiesOk(tc)) return false;
            AtomEcMultiRowSpec s0, s1;
            if (AtomEcMultiDecodeHealTruth(tc.abilities[0].logic[0], out s0) != null || s0 == null) return false;
            if (AtomEcMultiDecodeAddStatsTruth(tc.abilities[1].logic[0], out s1) != null || s1 == null) return false;
            string rwhy = AtomEcMultiRuntimeProjectionWhy(card, tc, entry, s0, s1);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            var selectedAb = heal ? tc.abilities[0] : tc.abilities[1];
            var selectedLg = selectedAb.logic[0];
            var steps = new List<StructuredAtomStep>(1);
            if (heal)
            {
                steps.Add(new StructuredAtomStep { Kind = AtomHealFixedName, LogicIndex = 0, Ca = 20, Amount = 2, Logic = selectedLg, Wave3 = null, AddStats = null, Trait = null, TimedStats = null, TargetShape = s0.Shape, Expiry = 0, Ec = null, HealFixed = null, EcMulti = s0 });
            }
            else
            {
                var addRow = new StructuredStatCostBuffRow
                {
                    CardId = card.Id, TriggerNumber = 710, Keyword = AtomEcMultiKeywordStimulation, Ca = 40, Pa = s1.PlayersAffected,
                    Melee = 0, Ranged = 1, Armour = 0, Health = 0,
                    Ta = 20, FriendlyUnits = 0, EnemyUnits = 0, IncludeHero = 0, IncludeMinions = 0, IncludeSelf = 0, KeywordFilter = 0, TraitsFilter = 0,
                };
                steps.Add(new StructuredAtomStep { Kind = AtomAddStatsName, LogicIndex = 0, Ca = 40, Amount = 0, Logic = selectedLg, Wave3 = null, AddStats = addRow, Trait = null, TimedStats = null, TargetShape = s1.Shape, Expiry = 0, Ec = null, HealFixed = null, EcMulti = s1 });
            }
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = heal ? AtomHealFixedName : AtomAddStatsName, Keyword = k, Lane = AtomLaneEcMultiAbility,
                TriggerNumber = heal ? 715 : 710, OwnerCost = card.Cost, Amount = heal ? 2 : 0, Truth = tc, Ability = selectedAb, Logic = selectedLg, Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v16 防御性步骤核对（编译期已封闭；到不了 false）。</summary>
        static bool AtomEcMultiStepsValid(StructuredAtomPlan plan, out AtomEcMultiRowSpec sp, out bool heal)
        {
            sp = null; heal = false;
            if (plan == null || plan.Steps == null || plan.Lane != AtomLaneEcMultiAbility || plan.Truth == null || plan.Ability == null || plan.Logic == null) return false;
            if (plan.Steps.Count != 1) return false;
            var st = plan.Steps[0];
            if (st == null || st.EcMulti == null || st.Logic == null || string.IsNullOrEmpty(st.Kind)) return false;
            sp = st.EcMulti;
            if (!string.Equals(st.TargetShape, sp.Shape, StringComparison.Ordinal)) return false;
            if (string.Equals(sp.Kind, AtomHealFixedName, StringComparison.Ordinal))
            {
                heal = true;
                if (!string.Equals(plan.Keyword, AtomEcMultiKeywordEcstasy, StringComparison.Ordinal) || plan.TriggerNumber != 715 || plan.Amount != 2) return false;
                if (st.Kind != AtomHealFixedName || st.Ca != 20 || sp.Ca != 20 || st.Amount != 2 || sp.HealAmount != 2 || st.LogicIndex != 0) return false;
                if (st.Wave3 != null || st.AddStats != null || st.TimedStats != null || st.Trait != null || st.Ec != null || st.HealFixed != null) return false;
                if (sp.Melee != 0 || sp.Ranged != 0 || sp.Armour != 0 || sp.Health != 0 || st.Logic.chosenAbility != 20) return false;
                return string.Equals(sp.Shape, "ta20_self_heal_fixed", StringComparison.Ordinal);
            }
            if (string.Equals(sp.Kind, AtomAddStatsName, StringComparison.Ordinal))
            {
                heal = false;
                if (!string.Equals(plan.Keyword, AtomEcMultiKeywordStimulation, StringComparison.Ordinal) || plan.TriggerNumber != 710 || plan.Amount != 0) return false;
                if (st.Kind != AtomAddStatsName || st.Ca != 40 || sp.Ca != 40 || st.Amount != 0 || st.LogicIndex != 0) return false;
                if (st.Wave3 != null || st.AddStats == null || st.TimedStats != null || st.Trait != null || st.Ec != null || st.HealFixed != null) return false;
                var w = st.AddStats;
                if (w.Melee != 0 || w.Ranged != 1 || w.Armour != 0 || w.Health != 0 || w.Ta != 20 || w.Ca != 40) return false;
                if (w.Pa != sp.PlayersAffected || sp.Melee != 0 || sp.Ranged != 1 || sp.Armour != 0 || sp.Health != 0) return false;
                if (sp.DormantHealMin != 2 || sp.DormantHealMax != 2 || sp.DormantHealValueOptions != 0 || st.Logic.chosenAbility != 40) return false;
                return string.Equals(sp.Shape, "ta20_self_addstats_range1_perm_dormant_heal2", StringComparison.Ordinal);
            }
            return false;
        }

        /// <summary>v16 执行体：按 requested keyword 已选定唯一 ability 的单步——ecstasy715→HealUnit(carrier,2) 自疗；stimulation710→ScbApplyAddStats(carrier, Ranged+1, fold1)。0 RNG / 0 新存储。</summary>
        static bool TryExecuteStructuredAtomEcMultiKeyword(BattleContext ctx, UnitState carrier, string keyword, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            StructuredAtomPlan plan;
            if (!TryCompileEcMultiAbilityPlan(carrier.Card, keyword, out plan) || plan == null || plan.Lane != AtomLaneEcMultiAbility) return false;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) return false;                                   // 取不到归属 ⇒ 不认领零计数，交回后续链
            AtomEcMultiRowSpec sp; bool heal;
            if (!AtomEcMultiStepsValid(plan, out sp, out heal)) return false;
            _atomKit.Inc("executions");
            var st = plan.Steps[0];
            _atomKit.Inc("steps");
            string by = "原子引擎[" + st.Kind + "]·" + plan.CardId + "·" + plan.Keyword + "·step0";
            int buffHits = 0, healHits = 0;
            if (heal)
            {
                int h0 = carrier.Health, mh0 = carrier.MaxHealth;
                _atomEcMultiHealCalls++;
                int actual = HealUnit(ctx, carrier, st.Amount, false);
                if (actual > 0) { _atomEcMultiHealActual += actual; healHits++; }
                ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca20 doHeal 固定自疗 " + st.Amount + " · ta20 self（唯一口 RuleCore.HealUnit）⇒ Health " + h0 + "/" + mh0 + "→" + carrier.Health + "/" + carrier.MaxHealth + " 实际治疗=" + actual + "；原子计数[" + _atomKit.CountersText() + "] 本lane累计 healCalls=" + _atomEcMultiHealCalls + " healed=" + _atomEcMultiHealActual);
            }
            else
            {
                int a0 = carrier.Attack, r0 = carrier.RangedAttack, ar0 = carrier.Armor, h0 = carrier.Health, mh0 = carrier.MaxHealth;
                bool ok = ScbApplyAddStats(ctx, carrier, st.AddStats, 1, by);
                if (ok) { buffHits++; _atomKit.Inc("buffed"); }
                ctx.Log(by + "：trigger " + plan.TriggerNumber + " → ca40 buffSelf 永久 addStats melee+0 ranged+1 armour+0 health+0（fold=1；truth 同行 heal{2,2} 是 ca40 不读休眠残键，只入闸/投影、⛔不治疗）⇒ " + (ok ? "已施加到 " + carrier.Name + "（Attack " + a0 + "→" + carrier.Attack + " RangedAttack " + r0 + "→" + carrier.RangedAttack + " Armour " + ar0 + "→" + carrier.Armor + " Health " + h0 + "/" + mh0 + "→" + carrier.Health + "/" + carrier.MaxHealth + "）" : "原语未施加") + "；原子计数[" + _atomKit.CountersText() + "] 本lane累计 healCalls=" + _atomEcMultiHealCalls + " healed=" + _atomEcMultiHealActual);
            }
            fired = buffHits + healHits;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + plan.Atom + "]·" + plan.CardId + "·" + plan.Keyword + "：v16 EC21 单步按 truth ability[" + (heal ? 0 : 1) + "] 结算完成（buffHits=" + buffHits + " healHits=" + healHits + "，实际治疗=" + _atomEcMultiHealActual + "）；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v16 只读自检门：EC21 且 requested keyword 命中即整卡编译/投影成功（ecstasy→715 Heal，stimulation→710 AddStats；其它词/卡 false 不编译不记 Drift）。</summary>
        public static bool StructuredAtomOwnsEcMultiAbilityForTest(CardDef card, string keyword)
        {
            if (!AtomEcMultiRequestCard(card, keyword)) return false;
            StructuredAtomPlan plan;
            return TryCompileEcMultiAbilityPlan(card, keyword, out plan) && plan != null && plan.Lane == AtomLaneEcMultiAbility;
        }

        /// <summary>v16 只读审计快照（仅供断言/诊断）：仅当 EC21 且 requested keyword 整卡编译/投影命中时返回 1 条；否则空数组（⛔ 不含 v1–v15 lane）。</summary>
        public static AtomEngineSnapshot[] StructuredAtomEcMultiAbilitySnapshotForTest(CardDef card, string keyword)
        {
            if (!AtomEcMultiRequestCard(card, keyword)) return new AtomEngineSnapshot[0];
            StructuredAtomPlan plan;
            if (!TryCompileEcMultiAbilityPlan(card, keyword, out plan) || plan == null || plan.Lane != AtomLaneEcMultiAbility) return new AtomEngineSnapshot[0];
            return AtomSnapshotFromPlan(plan);
        }

        // ==========================================================================================
        //  会话500 · v17：部队关键词路固定模板召唤 `keyword_unit_summon_fixed`（owner `atom_summon_fixed`）
        //  只此四张可见常规整卡闭合（整卡 canon 事实表；按 requested keyword 选 owned ability）：
        //    · SAU28 Ghost Ark · SAU34 Monolith（Artifice560，ab0/ab1）→ ca70 summonUnit [SAU5 Necron Warrior]
        //        sibling Talent trigger46 ca100 归 TalentGrant；本 lane 只执行 Artifice 的 ca70 行，整卡 canon 一并锁住。
        //    · GOF61 Rukkatrukk Squigbuggy（Strike580，ab0）→ ca70 summonUnit [GOF3 Bomb Squig]
        //        sibling Unstable trigger81 ca10 归 Unstable81；本 lane 只执行 Strike 的 ca70 行，整卡 canon 一并锁住。
        //    · UM17 Primaris Impulsor（Codex145，唯一 ability）→ ca70 summonUnit [UM6 Primaris Intercessor]。
        //  原版语义（只读实读见 _tmp_view/s500_research/summon_fixed/REPORT.md §三、anchors_suggested.tsv A152–A166）：
        //    · AbilityLogic__PlayAbility.c:723-741/186-237：local_178=multiplier 目标数（any⇒1）× fm(>0才乘)；ca70 每轮调 GetCardToSummon。
        //      本表四行 multiplier 缺省、fm=0 ⇒ repeats=1（不读 RNG）。
        //    · AbilityLogic__GetCardToSummon.c:191-208：unitsToSummon 非空且 summonAllTargets=0 ⇒ GetRandomInt(0,Count) 取一张；
        //      Count=1 时 MatchData__GetRandomInt.c:17-21 直接返 min 不推进游标 ⇒ 0 真随机、0 新存储。
        //    · PlayAbility.c:744-756/759-793/814-860：isForEnemy=0 ⇒ side=thisCard.isPlayer；createAtPos=0 self ⇒ GetNextSlotToCard(manager,thisCard)
        //      （贴施法者自身向外相邻格）；ca70 不读 moveToPos/buffEffect/damage 等休眠残键。
        //    · AddSummonUnit.c:41-111 入队；_ResolveSummonUnit_d__510__MoveNext.c:55-114/180-195 在召唤方新建实例、伏击翻面、BroadcastUnitSummoned；
        //      落场/广播全权委派既有唯一原语 RuleCore.DeployFree（经 B115 RunSummonUnitRowOfEnchantment），本 lane 不另造入场/附魔/广播。
        //  ⛔ 独立 lane：v1–v16 绑定表/编译/执行/计数/快照面逐字不动；不改 `_atomTriggerBindings`（仍6条、strike仍-1、rally仍不登记）。
        //     仅在 StructuredAtomHandlesKeyword / TryExecuteStructuredAtomKeyword 最前独立事实快筛+前缀分支；不进通用 TryCompileStructuredAtomPlan / 通用快照。
        //     非事实表卡/非本卡关键词立即 false 零计数零编译零 Drift；事实表卡在 truth/runtime 形状漂移时：truth 静默 false 零 Drift，
        //     runtime 仅 _atomKit.Drift 记一次并直接交回旧路（⛔ 不再让 v15/v13/通用路重复编译同一张卡）。
        //  计数（沿用 B492ATOM 原 kit，旧字段语义不变）：executions 每次认领执行1 · steps 每认领 summon 行1 · buffed/applied/stunned 恒0（只有 Scb/Tb/Hurt 才计）
        //     · declined 仅 fired==0（例如满场/无空格） · drift 仅运行期投影不符。
        //     本 lane 专属诊断（⛔ 不读写 v14 _atomEcHeal*/v15 _atomHealFixed*/v16 _atomEcMultiHeal*）：
        //     _atomSummonFixedRuns = 调 B115 RunSummonUnitRowOfEnchantment 次数；_atomSummonFixedSummoned = 实际新单位落地数之和（B115 返回成功 DeployFree 的张数）。
        //     fired = summoned（实际新单位张数；成功=1，满场=0；认领但 0 张时 declined++）。0 RNG / 0 新存储 / 不写 PersistentEffects。
        //  版本化只读审计：StructuredAtomOwnsSummonFixedForTest / StructuredAtomSummonFixedSnapshotForTest /
        //     StructuredAtomSummonFixedRunsForTest / StructuredAtomSummonFixedSummonedForTest / ResetStructuredAtomSummonFixedForTest。
        // ==========================================================================================

        internal const string AtomLaneKeywordUnitSummonFixed = "keyword_unit_summon_fixed";
        internal const string AtomSummonFixedOwner = "atom_summon_fixed";
        internal const string AtomSummonFixedName = "SummonUnit";
        internal const string AtomSummonFixedShapeSelf = "single_fixed_self";

        sealed class AtomSummonFixedRowSpec
        {
            public string Shape, TemplateId;
            public int Ca, AbilityIndex, LogicIndex, Trigger;
            public int CreateAtPos, MoveToPos, SummonAllTargets, IsForEnemy, ChooseCardInPlay, KeepEffects, ShouldRemoveFromCemetery;
            public int PlayersAffected, FurtherMultiplier, Repeats;
        }

        sealed class AtomSummonFixedFactEntry
        {
            public string CardId, Name, Keyword, TemplateId;
            public int CardType, Targeted, Trigger, AbilityIndex, ExpectedBuffRows;
            public int[] OwnedLogic;
            public string[] AbilityCanons;
            public string[][] LogicCanons;
        }

        // 机读 canon 事实表：wf_rulecard.py show 原样登记（cards_engine 运行期投影另由 runtime 闸核对）。
        static readonly AtomSummonFixedFactEntry[] _atomSummonFixedFacts =
        {
            new AtomSummonFixedFactEntry
            {   // GOF61 · Goff 部队 6费 3/5/5/1 · Strike+Unstable · ab0 owned；ab1 Unstable81 已实现（整卡 canon 一并锁）
                CardId = "GOF61", Name = "Rukkatrukk Squigbuggy", Keyword = "strike", TemplateId = "GOF3",
                CardType = 0, Targeted = 0, Trigger = 580, AbilityIndex = 0, ExpectedBuffRows = 1,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new[] { "trigger=580", "abilityContext=40;trigger=81" },
                LogicCanons = new[]
                {
                    new[] { "chosenAbility=70;playersAffected=10;summon=unitsToSummon=[\"GOF3\"]" },
                    new[] { "buff=buffType=3;trait=40;chosenAbility=10;damage=damageType=5;maxDamage=3;minDamage=1;valueOptions=90;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=1;targetsAffected=10" },
                },
            },
            new AtomSummonFixedFactEntry
            {   // SAU28 · Sautekh 部队 7费 5/5/9/0 Flying+Artifice · ab0 owned；ab1 Talent ca100 → TalentGrant（整卡 canon 一并锁）
                CardId = "SAU28", Name = "Ghost Ark", Keyword = "artifice", TemplateId = "SAU5",
                CardType = 0, Targeted = 0, Trigger = 560, AbilityIndex = 0, ExpectedBuffRows = 0,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new[] { "trigger=560", "trigger=46" },
                LogicCanons = new[]
                {
                    new[] { "chosenAbility=70;summon=unitsToSummon=[\"SAU5\"]" },
                    new[] { "chosenAbility=100;summon=unitsToSummon=[\"27a4b748a7bf358499f038aa09895ead\"]" },
                },
            },
            new AtomSummonFixedFactEntry
            {   // SAU34 · Sautekh 部队 10费 8/10/10/3 Talent+Artifice · ab1 owned（⚠ab0 是 Talent，不是本 lane）；ab0 Talent ca100 → TalentGrant
                CardId = "SAU34", Name = "Monolith", Keyword = "artifice", TemplateId = "SAU5",
                CardType = 0, Targeted = 0, Trigger = 560, AbilityIndex = 1, ExpectedBuffRows = 0,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new[] { "trigger=46", "trigger=560" },
                LogicCanons = new[]
                {
                    new[] { "chosenAbility=100;summon=unitsToSummon=[\"eb17cd22c6a5d7941a7456838d927ab1\"]" },
                    new[] { "chosenAbility=70;summon=unitsToSummon=[\"SAU5\"]" },
                },
            },
            new AtomSummonFixedFactEntry
            {   // UM17 · Ultramarines 部队 5费 3/3/6/0 Codex · 单 ability 单行
                CardId = "UM17", Name = "Primaris Impulsor", Keyword = "codex", TemplateId = "UM6",
                CardType = 0, Targeted = 0, Trigger = 145, AbilityIndex = 0, ExpectedBuffRows = 0,
                OwnedLogic = new[] { 0 },
                AbilityCanons = new[] { "trigger=145" },
                LogicCanons = new[]
                {
                    new[] { "chosenAbility=70;summon=unitsToSummon=[\"UM6\"]" },
                },
            },
        };

        static int _atomSummonFixedRuns;
        static int _atomSummonFixedSummoned;
        /// <summary>v17 只读诊断：本 lane 调 B115 RunSummonUnitRowOfEnchantment 的累计次数（ResetStructuredAtomSummonFixedForTest 清零；⛔ 与 v14/v15/v16 计数互不相干）。</summary>
        public static int StructuredAtomSummonFixedRunsForTest { get { return _atomSummonFixedRuns; } }
        /// <summary>v17 只读诊断：本 lane 经 B115 DeployFree 实际落地的新单位张数之和（累计，Reset 清零）。</summary>
        public static int StructuredAtomSummonFixedSummonedForTest { get { return _atomSummonFixedSummoned; } }
        public static void ResetStructuredAtomSummonFixedForTest() { _atomSummonFixedRuns = 0; _atomSummonFixedSummoned = 0; }

        /// <summary>v17 只读审计快照（仅供断言/诊断；不参与执行）。</summary>
        public sealed class AtomSummonFixedSnapshot
        {
            public string CardId, Name, Owner, Atom, Keyword, Lane, Shape, TemplateId;
            public int TriggerNumber, AbilityIndex, LogicIndex, Ca, PlayersAffected, CreateAtPos, MoveToPos, SummonAllTargets, IsForEnemy, ChooseCardInPlay, KeepEffects, ShouldRemoveFromCemetery, FurtherMultiplier, Repeats;
        }

        static AtomSummonFixedFactEntry AtomSummonFixedFactOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _atomSummonFixedFacts.Length; i++)
                if (string.Equals(_atomSummonFixedFacts[i].CardId, id, StringComparison.Ordinal)) return _atomSummonFixedFacts[i];
            return null;
        }

        /// <summary>v17 关键词规范化：只认本 lane 三个已实读会由 FireTriggerAt 送进 Pilot/Atom 的词；其余 null（不改旧绑定表）。</summary>
        static string AtomSummonFixedCanonicalKeyword(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return null;
            if (string.Equals(keyword, KeywordTable.Artifice, StringComparison.OrdinalIgnoreCase)) return "artifice";
            if (string.Equals(keyword, KeywordTable.Strike, StringComparison.OrdinalIgnoreCase)) return "strike";
            if (string.Equals(keyword, KeywordTable.Codex, StringComparison.OrdinalIgnoreCase)) return "codex";
            return null;
        }

        /// <summary>v17 事实快筛（不编译、不计数、不记 Drift）：卡在四卡事实表、卡种=部队、且 requested keyword 正是该卡的 owned keyword。</summary>
        static AtomSummonFixedFactEntry AtomSummonFixedRequestEntry(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return null;
            var entry = AtomSummonFixedFactOf(card.Id);
            if (entry == null || entry.CardType != 0) return null;
            string k = AtomSummonFixedCanonicalKeyword(keyword);
            if (k == null || !string.Equals(k, entry.Keyword, StringComparison.Ordinal)) return null;
            return entry;
        }

        /// <summary>v17 整卡 truth canon 闸：全部 ability 的 GtCanonAbility + 每行 GtCanonLogic 逐字等于事实表；卡种/targeted/主动/替代同事实表。</summary>
        static bool AtomSummonFixedWholeTruthMatches(CardAbilitiesTruth.CardDto tc, AtomSummonFixedFactEntry entry)
        {
            if (tc == null || entry == null) return false;
            if (tc.cardType != entry.CardType || tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0 || tc.targeted != entry.Targeted) return false;
            var abils = tc.abilities;
            if (abils == null || entry.AbilityCanons == null || entry.LogicCanons == null || abils.Length != entry.AbilityCanons.Length || abils.Length != entry.LogicCanons.Length) return false;
            for (int a = 0; a < abils.Length; a++)
            {
                var ab = abils[a];
                if (ab == null) return false;
                if (!string.Equals(GtCanonAbility(ab) ?? "", entry.AbilityCanons[a] ?? "", StringComparison.Ordinal)) return false;
                var lgs = ab.logic; var want = entry.LogicCanons[a];
                if (lgs == null || want == null || lgs.Length != want.Length) return false;
                for (int l = 0; l < lgs.Length; l++)
                {
                    if (lgs[l] == null) return false;
                    if (!string.Equals(GtCanonLogic(lgs[l]) ?? "", want[l] ?? "", StringComparison.Ordinal)) return false;
                }
            }
            return true;
        }

        /// <summary>v17 活动行解码：ca70 summonUnit 固定单模板、self 落点、己方、非全召/不选牌/不带附魔；fm=0；multiplier 缺省；其余载荷必中性（本批四行 owned 行无残键；pa=10 是 ca70 不读的休眠镜像，GOF61 带）。</summary>
        static string AtomSummonFixedRowTruthWhy(CardAbilitiesTruth.LogicDto lg, AtomSummonFixedFactEntry entry, out AtomSummonFixedRowSpec spec)
        {
            spec = null;
            if (lg == null || entry == null) return "logic/事实行缺席";
            if (lg.chosenAbility != 70) return "chosenAbility=" + lg.chosenAbility + "≠70(summonUnit)";
            if (lg.playersAffected != 0 && lg.playersAffected != 10) return "playersAffected=" + lg.playersAffected + " 不在{0,10}";
            if (lg.furtherMultiplier != 0) return "furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!TruthCriteriaAbsent(lg.multiplier)) return "multiplier 非缺席（动态轮数不归本批）";
            if (!TruthCriteriaAbsent(lg.targetCriteria)) return "targetCriteria 非缺席（本批 ca70 固定单模板不消费目标表）";
            if (!PilotTruthDamageNeutral(lg.damage)) return "damage 非中性（ca70 不读；本批 owned 行无伤害残键）";
            if (!PilotTruthBuffNeutral(lg.buff)) return "buff 非中性（ca70 不读；本批 owned 行无 buff 残键）";
            if (!PilotTruthHealNeutral(lg.heal)) return "heal 非中性";
            if (!PilotTruthHandBuffNeutral(lg.handBuff)) return "handBuff 非中性";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "manaBuff 非中性";
            var sm = lg.summon;
            if (sm == null) return "summon 块缺席（不是固定模板召唤）";
            var ids = sm.unitsToSummon;
            if (ids == null || ids.Length != 1 || string.IsNullOrEmpty(ids[0])) return "unitsToSummon 不是恰1个非空 id";
            if (!string.Equals(ids[0], entry.TemplateId, StringComparison.Ordinal)) return "unitsToSummon[0]=" + ids[0] + "≠事实模板 " + entry.TemplateId;
            if (sm.summonAllTargets != 0) return "summonAllTargets=" + sm.summonAllTargets + "≠0（本批单模板非 allFlag）";
            if (sm.isForEnemy != 0) return "isForEnemy=" + sm.isForEnemy + "≠0";
            if (sm.createAtPos != 0) return "createAtPos=" + sm.createAtPos + "≠0(self)";
            if (sm.moveToPos != 0) return "moveToPos=" + sm.moveToPos + "≠0";
            if (sm.chooseCardInPlay != 0) return "chooseCardInPlay=" + sm.chooseCardInPlay + "≠0";
            if (sm.keepEffects != 0) return "keepEffects=" + sm.keepEffects + "≠0";
            if (sm.shouldRemoveFromCemetery != 0) return "shouldRemoveFromCemetery=" + sm.shouldRemoveFromCemetery + "≠0";
            spec = new AtomSummonFixedRowSpec
            {
                Shape = AtomSummonFixedShapeSelf, TemplateId = entry.TemplateId, Ca = 70,
                AbilityIndex = entry.AbilityIndex, LogicIndex = entry.OwnedLogic[0], Trigger = entry.Trigger,
                CreateAtPos = 0, MoveToPos = 0, SummonAllTargets = 0, IsForEnemy = 0, ChooseCardInPlay = 0, KeepEffects = 0, ShouldRemoveFromCemetery = 0,
                PlayersAffected = lg.playersAffected, FurtherMultiplier = 0, Repeats = 1,
            };
            return null;
        }

        /// <summary>v17 运行期 36 格中性（owned 行 truth targetCriteria 缺席；normal 卡 playerTurn -1/0 哨兵容许；空数组 null/[] 等价）。</summary>
        static bool AtomSummonFixedRuntimeCriteriaNeutral(CardDef.CountSetSpec s)
        {
            if (s == null) return false;
            if ((s.FilterSpecificCardIds != null && s.FilterSpecificCardIds.Length > 0) || (s.ExcludeEnchantmentIds != null && s.ExcludeEnchantmentIds.Length > 0)) return false;
            if (s.PlayerTurn != -1 && s.PlayerTurn != 0) return false;
            return s.TargetsAffected == 0 && s.FriendlyUnits == 0 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 0 && s.IncludeRemnants == 0
                && s.IncludeSpells == 0 && s.IncludeWhispers == 0 && s.IncludeWeapons == 0 && s.IncludeHeroParts == 0 && s.IncludeSelf == 0
                && s.ExcludeNotSelf == 0 && s.ExcludeSimilarCards == 0 && s.ExcludeTargetted == 0 && s.ExcludeFriendlyHero == 0 && s.ExcludeEnemyHero == 0
                && s.ChosenArmy == 0 && s.ArmyFilter == 0 && s.KeywordFilter == 0 && s.ExcludeRace == 0 && s.TraitsFilter == 0 && s.ExcludeTrait == 0
                && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                && s.AttackFilter == 0 && s.AttackFilterOption == 0 && s.CurrentHealthFilter == 0 && s.CurrentHealthFilterOption == 0
                && s.ManaCostFilter == 0 && s.ManaCostFilterOption == 0 && s.RarityFilter == 0 && s.RarityFilterOption == 0
                && s.SpellType == 0 && s.SelectFromChooseResolution == 0;
        }

        /// <summary>v17 运行期投影闸（只读 CardDef/CardDatabase/live truth）。整卡：全部行 identity/abilitySummon/damage 投影；owned 行：36格+无 target 条件；buff 行数。返回 null=全符；否则给 Drift 原因。</summary>
        static string AtomSummonFixedRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomSummonFixedFactEntry entry, AtomSummonFixedRowSpec sp)
        {
            if (card == null || tc == null || entry == null || sp == null) return "v17 内部事实/规格不一致";
            if (card.CardType != entry.CardType || card.IsUnit != (entry.CardType == 0)) return "v17 runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与事实表 " + entry.CardType + " 不一致";
            if (card.Targeted != entry.Targeted) return "v17 runtime Targeted=" + card.Targeted + " 与事实表 targeted=" + entry.Targeted + " 不一致";
            if (tc.abilities == null || entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length || tc.abilities[entry.AbilityIndex] == null) return "v17 事实表 AbilityIndex 越界";
            if (entry.OwnedLogic == null || entry.OwnedLogic.Length != 1) return "v17 事实表 OwnedLogic 形状异常";
            int ownedLi = entry.OwnedLogic[0];
            var ownedAb = tc.abilities[entry.AbilityIndex];
            if (ownedAb.trigger != entry.Trigger || ownedAb.logic == null || ownedLi < 0 || ownedLi >= ownedAb.logic.Length || ownedAb.logic[ownedLi] == null) return "v17 事实表 owned ability/logic 越界或 trigger 不符";
            // ① TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
            var all = card.TriggerAbilityIndices;
            if (all == null) return "v17 runtime TriggerAbilityIndices 未知（旧表）";
            var expIdx = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0 == null || ab0.logic == null) return "v17 truth abilities[" + ai + "] 结构异常";
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    if (lg0 == null) return "v17 truth abilities[" + ai + "].logic[" + li + "] 为 null";
                    expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (all.Length != expIdx.Count) return "v17 runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
            for (int i = 0; i < expIdx.Count; i++)
            {
                var ar = all[i];
                if (ar == null) return "v17 runtime TriggerAbilityIndices[" + i + "] 为空";
                string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "v17 runtime TriggerAbilityIndices[" + i + "]=" + sig + " 与 truth " + expIdx[i] + " 不一致";
            }
            // ② TriggerAbilityRowsOf(owned trigger) = truth 该 trigger 全部行（本批恰 owned ability 的 all rows；SAU34 owned ab1）
            var rows = card.TriggerAbilityRowsOf(entry.Trigger);
            var expRows = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab0 = tc.abilities[ai];
                if (ab0.trigger != entry.Trigger) continue;
                for (int li = 0; li < ab0.logic.Length; li++)
                {
                    var lg0 = ab0.logic[li];
                    expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                }
            }
            if (expRows.Count != entry.OwnedLogic.Length) return "v17 事实表 OwnedLogic 数≠truth trigger 行数（内部）";
            if (rows == null || rows.Length != expRows.Count) return "v17 runtime TriggerAbilityRowsOf(" + entry.Trigger + ") 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
            for (int i = 0; i < expRows.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return "v17 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "] 为空";
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "v17 runtime TriggerAbilityRowsOf(" + entry.Trigger + ")[" + i + "]=" + rsig + " 与 truth " + expRows[i] + " 不一致";
            }
            // ③ owned 行 36 格逐格纯中性（truth targetCriteria 缺席）；兄弟行条件/目标由各自旧 owner 管，本 lane 只锁整卡身份/summon/damage 与 owned 行
            if (!card.AbilityTargetCriteriaVersioned) return "v17 runtime abilityTargetCriteria 未知（旧表）";
            if (!AtomSummonFixedRuntimeCriteriaNeutral(card.AbilityTargetCriteriaAt(entry.AbilityIndex, ownedLi))) return "v17 runtime AbilityTargetCriteriaAt(" + entry.AbilityIndex + "," + ownedLi + ") 不是中性投影（truth owned 行 targetCriteria 缺席）";
            // ④ abilitySummon：整卡每一 truth 行逐行投影（兄弟行也必须与 truth 同形：SAU28/34 sibling Talent 的造牌 id、GOF61 sibling Unstable 的零引用占位；本 lane 绝不执行兄弟行）
            if (!card.HasAbilitySummon) return "v17 runtime abilitySummon 列未知（旧表）";
            var sums = card.AbilitySummons;
            if (sums == null || sums.Length != expIdx.Count) return "v17 runtime abilitySummon 行数=" + (sums == null ? "null" : sums.Length.ToString()) + "≠truth 全部 logic 行数 " + expIdx.Count;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg2 = ab2.logic[li];
                    string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lg2.summon, ai, li);
                    if (sw != null) return "v17 " + sw;
                    if (ai == entry.AbilityIndex && li == ownedLi)
                    {
                        var sOwned = card.AbilitySummonAt(ai, li);
                        if (sOwned == null || sOwned.UnitsToSummon == null || sOwned.UnitsToSummon.Length != 1 || !string.Equals(sOwned.UnitsToSummon[0], sp.TemplateId, StringComparison.Ordinal)) return "v17 runtime owned abilitySummon(" + ai + "," + li + ") 不是单模板 " + sp.TemplateId;
                    }
                }
            }
            // ⑤ damage 整卡逐行投影（GOF61 sibling Unstable 的 damage{1..3,type5,vo90} 是旧属性 owner 的载荷；本 lane 只核运行期表未被别的形状污染，不执行）
            if (!card.HasAbilityDamage) return "v17 runtime abilityDamage 列未知（旧表）";
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    var lg2 = ab2.logic[li];
                    var d = card.AbilityDamageAt(ai, li);
                    int emin = lg2.damage != null ? lg2.damage.minDamage : 0, emax = lg2.damage != null ? lg2.damage.maxDamage : 0, etype = lg2.damage != null ? lg2.damage.damageType : 0, evo = lg2.damage != null ? lg2.damage.valueOptions : 0;
                    if (d == null || d.Ab != ai || d.Lg != li || d.Min != emin || d.Max != emax || d.Type != etype || d.ValueOptions != evo) return "v17 runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
                }
            }
            // ⑥ 本批四卡 truth 无任何 heal / mana 载荷；buff 行数=事实表（GOF61 唯一 sibling Unstable 的 trait buff；其余0）
            if (!card.HasAbilityHeal || !card.HasAbilityManaBuff) return "v17 runtime abilityHeal/abilityMana 列未知（旧表）";
            if (card.AbilityHealSole() != null) return "v17 runtime abilityHeal 有行（truth 四卡无治疗载荷）";
            if (card.AbilityManaBuffSole() != null) return "v17 runtime abilityMana 有行（truth 四卡无能量载荷）";
            var buffs = CardDatabase.AbilityBuffsOf(card);
            if (buffs == null) return "v17 runtime abilityBuffs 未知（旧表）";
            if (buffs.Count != entry.ExpectedBuffRows) return "v17 runtime abilityBuffs 行数=" + buffs.Count + "≠事实表 " + entry.ExpectedBuffRows;
            // ⑦ 闸列：truth 全部 ability 无 acting/level criteria 行；owned 行无活动 target 条件（兄弟 GOF61 ab1 condition 属 Unstable81，不归本 lane）
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "v17 runtime abilityActingCriteria 非空/未知";
            if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "v17 runtime abilityLevelCriteria 非空/未知";
            if (!card.ConditionsVersioned) return "v17 runtime unitConditions 未知（旧表）";
            CardDef.ConditionSpec csDrop;
            if (card.TryGetCondition(entry.AbilityIndex, ownedLi, "target", out csDrop)) return "v17 runtime unitConditions 在 owned 行有 target 条件（truth owned 行无）";
            return null;
        }

        /// <summary>v17 按 requested keyword 编译部队 lane：事实快筛 → 整卡 live truth canon → owned ability 头/行逐格 → 运行期全卡投影 → 单步计划。truth 漂移静默 false；runtime 漂移仅记一次 Drift。</summary>
        static bool TryCompileUnitSummonFixedPlan(CardDef card, string keyword, out StructuredAtomPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            var entry = AtomSummonFixedRequestEntry(card, keyword);
            if (entry == null) return false;
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            if (!AtomSummonFixedWholeTruthMatches(tc, entry)) return false;
            if (tc.abilities == null || entry.AbilityIndex < 0 || entry.AbilityIndex >= tc.abilities.Length) return false;
            var ab = tc.abilities[entry.AbilityIndex];
            if (ab == null) return false;
            if (ab.trigger != entry.Trigger || ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0 || ab.abilityContext != 0) return false;
            if (!TruthCriteriaAbsent(ab.actingCardCriteria) || !TruthCriteriaAbsent(ab.targetCriteria) || !TruthCriteriaAbsent(ab.boardCriteria) || !TruthCriteriaAbsent(ab.multiCountCriteria)) return false;
            var lgs = ab.logic;
            if (lgs == null || entry.OwnedLogic == null || entry.OwnedLogic.Length != 1) return false;
            int li = entry.OwnedLogic[0];
            if (li < 0 || li >= lgs.Length || lgs[li] == null) return false;
            AtomSummonFixedRowSpec sp;
            if (AtomSummonFixedRowTruthWhy(lgs[li], entry, out sp) != null || sp == null) return false;
            string rwhy = AtomSummonFixedRuntimeProjectionWhy(card, tc, entry, sp);
            if (rwhy != null) { _atomKit.Drift(card.Id + "：" + rwhy); return false; }

            string display = card.Name ?? tc.name;
            var steps = new List<StructuredAtomStep>(1)
            {
                new StructuredAtomStep { Kind = AtomSummonFixedName, LogicIndex = li, Ca = 70, Amount = sp.Repeats, Logic = lgs[li], Wave3 = null, AddStats = null, Trait = null, TimedStats = null, TargetShape = sp.Shape, Expiry = 0, Ec = null, HealFixed = null, EcMulti = null, SummonFixed = sp },
            };
            plan = new StructuredAtomPlan
            {
                CardId = card.Id, Name = display, Atom = AtomSummonFixedName, Keyword = entry.Keyword, Lane = AtomLaneKeywordUnitSummonFixed,
                TriggerNumber = entry.Trigger, OwnerCost = card.Cost, Amount = sp.Repeats, Truth = tc, Ability = ab, Logic = lgs[li], Wave3 = null, Steps = steps,
            };
            return true;
        }

        /// <summary>v17 防御性步骤核对（编译期已封闭；到不了 false）。</summary>
        static bool AtomSummonFixedStepsValid(StructuredAtomPlan plan, out AtomSummonFixedRowSpec sp)
        {
            sp = null;
            if (plan == null || plan.Steps == null || plan.Lane != AtomLaneKeywordUnitSummonFixed || plan.Truth == null || plan.Ability == null || plan.Logic == null) return false;
            if (plan.Steps.Count != 1) return false;
            var st = plan.Steps[0];
            if (st == null || st.SummonFixed == null || st.Logic == null) return false;
            sp = st.SummonFixed;
            if (st.Kind != AtomSummonFixedName || plan.Atom != AtomSummonFixedName || st.Ca != 70 || sp.Ca != 70 || st.Amount != sp.Repeats || sp.Repeats != 1) return false;
            if (!string.Equals(sp.Shape, AtomSummonFixedShapeSelf, StringComparison.Ordinal) || !string.Equals(st.TargetShape, sp.Shape, StringComparison.Ordinal)) return false;
            if (sp.CreateAtPos != 0 || sp.MoveToPos != 0 || sp.SummonAllTargets != 0 || sp.IsForEnemy != 0 || sp.ChooseCardInPlay != 0 || sp.KeepEffects != 0 || sp.ShouldRemoveFromCemetery != 0 || sp.FurtherMultiplier != 0) return false;
            if (sp.PlayersAffected != 0 && sp.PlayersAffected != 10) return false;
            if (string.IsNullOrEmpty(sp.TemplateId) || st.LogicIndex != sp.LogicIndex || sp.AbilityIndex < 0 || sp.Trigger <= 0) return false;
            if (st.Wave3 != null || st.AddStats != null || st.TimedStats != null || st.Trait != null || st.PosStats != null || st.FixedDamage != null || st.KwPos != null || st.SingleTrait != null || st.Ec != null || st.HealFixed != null || st.EcMulti != null) return false;
            if (st.Logic.chosenAbility != 70 || st.Logic.summon == null || st.Logic.summon.unitsToSummon == null || st.Logic.summon.unitsToSummon.Length != 1 || !string.Equals(st.Logic.summon.unitsToSummon[0], sp.TemplateId, StringComparison.Ordinal)) return false;
            if (plan.TriggerNumber != sp.Trigger || plan.Logic != st.Logic || plan.Ability == null || plan.Ability.trigger != sp.Trigger) return false;
            return true;
        }

        /// <summary>v17 关键词执行体：事实卡+正确词 → 编译/投影 → 构造 B115 只读行视图 → RunSummonUnitRowOfEnchantment（唯一落场口 DeployFree）。0 RNG / 0 新存储。</summary>
        static bool TryExecuteStructuredAtomSummonFixedKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (AtomSummonFixedRequestEntry(carrier.Card, keyword) == null) return false;
            StructuredAtomPlan plan;
            if (!TryCompileUnitSummonFixedPlan(carrier.Card, keyword, out plan) || plan == null || plan.Lane != AtomLaneKeywordUnitSummonFixed) return false;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) return false;                                   // 取不到归属 ⇒ 不认领零计数，交回后续链
            AtomSummonFixedRowSpec sp;
            if (!AtomSummonFixedStepsValid(plan, out sp)) return false;
            _atomKit.Inc("executions");
            var st = plan.Steps[0];
            _atomKit.Inc("steps");
            string by = "原子引擎[" + AtomSummonFixedName + "]·" + plan.CardId + "·" + plan.Keyword + "·step0";
            var row = new CardDef.TriggerAbilityIndexSpec
            {
                Ab = sp.AbilityIndex, Lg = sp.LogicIndex, Trigger = sp.Trigger, TriggerValue = 0, Ca = 70,
                Pa = st.Logic.playersAffected, Fm = st.Logic.furtherMultiplier, Mult = 0, Ta = -1,
            };
            _atomSummonFixedRuns++;
            int summoned = RunSummonUnitRowOfEnchantment(ctx, owner, carrier, carrier.Card, row, carrier, chosen, by);
            if (summoned < 0) summoned = 0;
            if (summoned > 0) _atomSummonFixedSummoned += summoned;
            fired = summoned;
            if (fired == 0) _atomKit.Inc("declined");
            ctx.Log("原子引擎[" + AtomSummonFixedName + "]·" + plan.CardId + "·" + plan.Keyword + "：v17 summon_fixed 固定模板 " + sp.TemplateId + " · trigger " + sp.Trigger + " → ca70 summonUnit（truth 编译；落点=self 贴施法者相邻格；B115→DeployFree 唯一落场口）⇒ 实际召出 " + summoned + " 个；计数[" + _atomKit.CountersText() + "]");
            return true;
        }

        /// <summary>v17 只读自检门：仅事实表四卡 × 正确 keyword，且整卡编译/投影命中才 true；其它词/卡/null 立即 false 零计数零 Drift。</summary>
        public static bool StructuredAtomOwnsSummonFixedForTest(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return false;
            if (AtomSummonFixedRequestEntry(card, keyword) == null) return false;
            StructuredAtomPlan plan;
            return TryCompileUnitSummonFixedPlan(card, keyword, out plan) && plan != null && plan.Lane == AtomLaneKeywordUnitSummonFixed;
        }

        /// <summary>v17 只读审计快照（仅供断言/诊断）：仅事实卡 × 正确 keyword 且整卡编译/投影命中时返回 1 条，否则空数组（⛔ 不含 v1–v16 lane）。</summary>
        public static AtomSummonFixedSnapshot[] StructuredAtomSummonFixedSnapshotForTest(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return new AtomSummonFixedSnapshot[0];
            if (AtomSummonFixedRequestEntry(card, keyword) == null) return new AtomSummonFixedSnapshot[0];
            StructuredAtomPlan plan;
            if (!TryCompileUnitSummonFixedPlan(card, keyword, out plan) || plan == null || plan.Lane != AtomLaneKeywordUnitSummonFixed) return new AtomSummonFixedSnapshot[0];
            AtomSummonFixedRowSpec sp;
            if (!AtomSummonFixedStepsValid(plan, out sp)) return new AtomSummonFixedSnapshot[0];
            return new[]
            {
                new AtomSummonFixedSnapshot
                {
                    CardId = plan.CardId, Name = plan.Name, Owner = AtomSummonFixedOwner, Atom = plan.Atom, Keyword = plan.Keyword, Lane = plan.Lane,
                    Shape = sp.Shape, TemplateId = sp.TemplateId, TriggerNumber = sp.Trigger, AbilityIndex = sp.AbilityIndex, LogicIndex = sp.LogicIndex, Ca = sp.Ca,
                    PlayersAffected = sp.PlayersAffected, CreateAtPos = sp.CreateAtPos, MoveToPos = sp.MoveToPos, SummonAllTargets = sp.SummonAllTargets, IsForEnemy = sp.IsForEnemy,
                    ChooseCardInPlay = sp.ChooseCardInPlay, KeepEffects = sp.KeepEffects, ShouldRemoveFromCemetery = sp.ShouldRemoveFromCemetery, FurtherMultiplier = sp.FurtherMultiplier, Repeats = sp.Repeats,
                },
            };
        }
    }
}
