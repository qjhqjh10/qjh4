// StructuredAbility_AtomComposer_LineA_Reanimate.cs — 会话511 · Wave4 · 线 reanimate · 原子引擎 v23–v24 通用原子：Reanimate（ca430 · chosenAbility=430）
//
// ── 范围（只注册进 LineA 槽；⛔ 不改内核调度 / Builtin* / V23 / AtomEngine / truth / 旧 lane 行为）──────────────────────────
//   · Kind = "LineA.Reanimate"：只解 `chosenAbility==430 reanimate` 行；其它 ca 一律 NotMine 让位。
//   · 新增目标适配器 linea_ta10_only_remnants：只认 ca430 行的 ta10 友方「只留残骸」封闭形（friendlyUnits=1 ∧ enemyUnits=0 ∧
//       includeMinions=1 ∧ includeRemnants=1 ∧ conditionsFilter=340 onlyRemnants ∧ excludeCondition=0 ∧ maxTargets∈{0,1} ∧ targetSelectMethod=0），
//       收件人表一律交既有唯一共享契约 ResolveUnitTargets（TargetCriteriaEval.Matches/ConditionEval.case340 + TargetContractsApplyTrim），⛔ 不另筛不掷骰。
//       ta30 纯点定行仍由内置 ta30_chosen 先认领（本模块不抢）。
//   · 新增入口帧 linea_reanimate_tactic（Order=40，仅产自本模块；内置 trigger0_tactic Order=0 先评估）：整卡闭合形 =
//       cardType20 战术 · 无 active/alt · keyword=0 · targeted∈{0,1} · maxTargets=0 · cardTraits 空或恰一项 ephemeral(5,value0) ·
//       abilities 恰 1 条 trigger0/头全零/ability 级四组 criteria 严格中性 · logic 全部 chosenAbility=430（且 ≥1 行）。
//       运行期投影整体复用内置帧同一套只读核对（AtomTrigger0TacticFrame.RuntimeProjectionWhy：卡级/触发索引表/36 格/damage·heal·mana·summon 列/条件行/abilityBuffs 旁表）；
//       漂移 → 内核记一次 Drift + 整卡 false 零计数零状态。chosen 带 Synapse ⇒ 同内置帧口径让回旧复读路（零计数零状态）。
//
// ── 原版实读（第一权威 = Ghidra 伪 C d:/2/tools/decomp_full/；可读旁证 = clean AbilityLogic.cs / BattleManager.cs）────────────
//   · AbilityEffect.reanimate = 430（枚举桩 AbilityEffect.cs:75；AbilityTrigger.Reanimated=570；BattleActionType.reanimate=73 / transformToRemnant=72）。
//   · AbilityLogic__PlayAbility.c:1738-1765（case 0x1ae）：只读 GetTargets 预解好的 possibleTargets(+0x78) 与 abilityData 的 priority(+0x44) / thisCard(+0x10) /
//       blockPlayerActions(+0x48) / checkIfCasterInPlay(+0x74)；同行 damage/heal/buff/handBuff/manaBuff/summon 与 playersAffected / furtherMultiplier 一概不读。
//       逐目标 i：`AddTransformFromRemnant(bm, target[i], waitToTransform=(i==count-1), priority, checkIfCasterInPlay, thisCard, blockPlayerActions)`；
//       目标为空表 ⇒ 循环体 0 次（无效果、不报错）。⇒ 本原子：修饰全中性、multiplier 严格缺席/any、兄弟载荷全中性、无自身概率/倍率/重复轮。
//   · BattleManager__AddTransformFromRemnant.c:3-100（clean BattleManager.cs:18593-18634）：立即 `targetCard.SetLeavingRemnant()`；
//       组 BattleAction(type 0x48=72 transformToRemnant, casterCheck, casterCard, blockPlayerActions)，waitToTransform 存动作位（+0xa8）→ AddAutoActionToQueue(priority)。
//       ⚠ 入队时即 SetLeavingRemnant 的「预排队可见性」本同步引擎无对应中间窗口（同其它同步入队原子，如实记）。
//   · BattleManager__ResolveTransformFromRemnant.c:85-92：targetCard.SetAsUnitTransforming() → CardScript.TransformFromRemnant(onComplete)；
//       waitForAnim 为假时 FinishResolvingAction。完成回调 = ____DisplayClass555_0___ResolveTransformFromRemnant_b__0.c（本仓 legacy 注释记作 B94/B97 已核次序）：
//       :8 ResetToValuesInHand(true) → :9 BroadcastUnitReanimated → :12 SetAsUnitInPlay(false) → :14 ResetSummonSickness →
//       :16 ActivateTraitsOnSummonOrEnchantment(1,true) → :18 UpdateWhileInPlay(true) → :20 CheckStun → :22 UpdateFigures →
//       :23 BroadcastWhileInPlay(false,target,0) → :27/:30 双方手牌 UpdateCardEffects(false) → :35 FinishResolvingAction。
//       ⇒ 同一个 CardScript 对象原地翻回（不新建实例、不换槽、不重取 PlayOrder）；部署当回合状态重算；会触发「被再造时」监听与 WhileInPlay。
//   · CardScript__TransformFromRemnant.c:10-13：`*(undefined2*)(card+0x65)=0`（isRemnant/isLeavingRemnant 两位一起清）→ BattleCardUI.ChangeCardToRemnant(ui,0,onComplete) → UpdateHealthText。
//   · BattleManagerSupport__BroadcastUnitReanimated.c:20-68 + CardScript__ReactToUnitReanimated.c:6-7：Signal.Raise(UnitReanimatedSignal)；
//       随后对 unitsInPlay 全部 + 当前回合方手牌（排除被再造者）+ 对手手牌（排除被再造者）逐个 `RawCardScript.OnTrigger(raw, 0x23a=570 Reanimated, bm, this=该监听卡, acting=unitReanimated, target=unitReanimated)`。
//       ⇒ trigger570 的「When Reanimated」监听是既有 BroadcastWhen/WhenEventKind.Reanimated 路的职责；本原子只按原版次序在其之前完成重置、之后继续进场收尾。
//
// ── 唯一原语 / 接线 ─────────────────────────────────────────────────────────────────────────────────────────────────────
//   · 重置原语 = `ReanimateRemnantInPlace(rem)`（EffectResolver.cs:17021；legacy DoReanimate 同一口：ActiveEffects/ActiveEnchantments 清空 + TransformBackFromRemnant）。
//     进场收尾 = 既有 `Auras.Recompose` → `BroadcastWhen(WhenEventKind.Reanimated)` → `RuleCore.ApplyDeployTurnState` → `CheckStun` → `ctx.Emit(EvtKind.Deploy, DeploySource.Reanimate)` → `ctx.Tally.AddReanimated`
//     —— 与 legacy DoReanimate 的「场上残骸原地翻回」支（EffectResolver.cs:15931-15988）逐调用同序；⛔ 不复制其墓地退路（原版 ca430 无此路）、不写新到期器/不造实例/不改 legacy。
//     ⚠ 本原子不新造平行原语：只做 ca430 的目标资格闸 + 逐目标按序调用上述既有口；重排的可见差异（同步 vs 协程动画等待）不在 L1 宣称。
//   · 目标资格（运行期）：收件人必须是「施放方座位 ps.Board 上、ReferenceEquals 命中、IsRemnant==true」的在场残骸；否则跳过（不计命中，不翻非残骸/敌方/已离场对象）。
//       原版合法目标面由 GetTargets/onlyRemnants(340) 决定；本闸只防越形目标被误重置（原版对非残骸 chosen 的行为未对拍，不猜）。
//   · 0 RNG（原子本体）：随机裁剪只发生在 ta10 maxTargets=1 且候选>1 时由共享 Resolver 掷骰（原版 GetTargets 的随机裁剪，非本原子）；ta30/全量档 0 骰。
//   · 计数：独立 _atomReanimate*（rows/targets/reanimated/skippedNull/skippedNotRemnant/skippedOffBoard + lastTa/lastShape/lastTargetCount）；
//       内核 runs/steps/hits/declined 仍由通用行执行器按口径累计（hits=实际翻回数）。ForTest 诊断口仅供 Editor/ownerprobe；⛔ 生产侧别调。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string LineAReanimateKind = "LineA.Reanimate";
        internal const int LineAReanimateCa = 430;
        internal const string LineAReanimateShapeTa10OnlyRemnants = "linea_ta10_only_remnants";
        internal const string LineAReanimateFrameTactic = "linea_reanimate_tactic";
        internal const int LineAReanimateOrder = 40;
        internal const int LineAReanimateTraitEphemeral = 5;   // DefinedTrait.ephemeral（truth cardTraits[]._trait=5）

        // ── 载荷（只读诊断；执行体不读原版不消费的列）────────────────────────────────────────────────────────────
        sealed class LineAReanimatePayload : AtomRowPayload
        {
            internal int Ca;                    // 恒 430
            internal int Ta;                    // 30 / 10
            internal int MaxTargets;            // 0/1（仅 ta10 有义）
            internal string TargetShape;        // ta30_chosen / linea_ta10_only_remnants
            internal int RowsExpected;          // 1（每行独立轮数 1；fm/chance/multiplier 非中性已在解码拒）
        }

        // ── 自有独立计数（⛔ 不读写旧 _atomKit / 内核 9 计数其它列）──────────────────────────────────────────────────
        static int _atomReanimateRows, _atomReanimateTargets, _atomReanimateReanimated, _atomReanimateSkippedNull, _atomReanimateSkippedNotRemnant, _atomReanimateSkippedOffBoard;
        static int _atomReanimateLastTa, _atomReanimateLastShape, _atomReanimateLastTargetCount;

        public static int StructuredAtomReanimateRowsForTest { get { return _atomReanimateRows; } }
        public static int StructuredAtomReanimateTargetsForTest { get { return _atomReanimateTargets; } }
        public static int StructuredAtomReanimateReanimatedForTest { get { return _atomReanimateReanimated; } }
        public static int StructuredAtomReanimateSkippedNullForTest { get { return _atomReanimateSkippedNull; } }
        public static int StructuredAtomReanimateSkippedNotRemnantForTest { get { return _atomReanimateSkippedNotRemnant; } }
        public static int StructuredAtomReanimateSkippedOffBoardForTest { get { return _atomReanimateSkippedOffBoard; } }
        public static int StructuredAtomReanimateLastTaForTest { get { return _atomReanimateLastTa; } }
        public static int StructuredAtomReanimateLastTargetCountForTest { get { return _atomReanimateLastTargetCount; } }

        internal static void ResetLineAReanimateCounters()
        {
            _atomReanimateRows = 0; _atomReanimateTargets = 0; _atomReanimateReanimated = 0; _atomReanimateSkippedNull = 0; _atomReanimateSkippedNotRemnant = 0; _atomReanimateSkippedOffBoard = 0;
            _atomReanimateLastTa = 0; _atomReanimateLastShape = 0; _atomReanimateLastTargetCount = 0;
            ResetLineAReanimateUnitCounters();   // 会话512 续作：部队 Rally/410 入口计数一并归零
        }
        public static void ResetStructuredAtomReanimateForTest() { ResetLineAReanimateCounters(); }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  目标适配器 · linea_ta10_only_remnants（ca430 行专用；纯形状归属，收件人交 ResolveUnitTargets）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineAReanimateOnlyRemnantsAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineAReanimateOnlyRemnantsAdapter Instance = new LineAReanimateOnlyRemnantsAdapter();
            LineAReanimateOnlyRemnantsAdapter() { }

            internal override string Shape { get { return LineAReanimateShapeTa10OnlyRemnants; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != LineAReanimateCa) return false;
                string cw = LineAReanimateOnlyRemnantsCriteriaWhy(lg.targetCriteria);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, lg.targetCriteria);
                return true;
            }
            // Resolve（基类 AtomUnitTargetAdapterBase → 唯一共享契约 ResolveUnitTargets：CasterSeat=owner, ThisCard=null, ActingCard=null, Chosen=rc.Chosen,
            // CriteriaRow=行 truth targetCriteria, Role=本行 handler.TargetRole, CommitRandom=rc.CommitRandom）/ AcceptsTargetStatus（默认只收 Ok/Empty）不覆盖。
        }

        /// <summary>ca430 的 ta10「友方只留残骸」封闭形：返回 null=可交 ResolveUnitTargets；非 null=不归本适配器（NotMine）。
        /// 逐格实读依据：truth 中 ca430 ta10 行只有 {SAU11, SAU20, SAU49} 三行，公共格 = friendlyUnits=1, includeMinions=1, includeRemnants=1, conditionsFilter=340 onlyRemnants；
        /// 其后由既有 TargetCriteriaEval.Matches（includeRemnants/ConditionEval case340 IsNecronRemnant）与 TargetContractsApplyTrim 决定收件人；本函数不筛不裁不掷骰。</summary>
        internal static string LineAReanimateOnlyRemnantsCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 1) return "friendlyUnits=" + c.friendlyUnits + "≠1（只收施放方友方池）";
            if (c.enemyUnits != 0) return "enemyUnits=" + c.enemyUnits + "≠0";
            if (c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "≠1";
            if (c.includeRemnants != 1) return "includeRemnants=" + c.includeRemnants + "≠1（ca430 只翻在场残骸）";
            if (c.includeHero != 0) return "includeHero=" + c.includeHero + "≠0";
            if (c.includeSpells != 0) return "includeSpells=" + c.includeSpells + "≠0";
            if (c.includeWhispers != 0) return "includeWhispers=" + c.includeWhispers + "≠0";
            if (c.includeWeapons != 0) return "includeWeapons=" + c.includeWeapons + "≠0（原版死字段，严格收 0）";
            if (c.includeHeroParts != 0) return "includeHeroParts=" + c.includeHeroParts + "≠0（原版死字段，严格收 0）";
            if (c.includeSelf != 0) return "includeSelf=" + c.includeSelf + "≠0（无载体，本步不收）";
            if (c.excludeNotSelf != 0) return "excludeNotSelf=" + c.excludeNotSelf + "≠0（无载体，本步不收）";
            if (c.excludeSimilarCards != 0) return "excludeSimilarCards=" + c.excludeSimilarCards + "≠0（要载体 thisCard）";
            if (c.excludeTargetted != 0) return "excludeTargetted=" + c.excludeTargetted + "≠0（未证）";
            if (c.excludeFriendlyHero != 0) return "excludeFriendlyHero=" + c.excludeFriendlyHero + "≠0";
            if (c.excludeEnemyHero != 0) return "excludeEnemyHero=" + c.excludeEnemyHero + "≠0";
            if (c.chosenArmy != 0) return "chosenArmy=" + c.chosenArmy + "≠0";
            if (c.armyFilter != 0) return "armyFilter=" + c.armyFilter + "≠0";
            if (c.keywordFilter != 0) return "keywordFilter=" + c.keywordFilter + "≠0";
            if (c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0";
            if (c.traitsFilter != 0) return "traitsFilter=" + c.traitsFilter + "≠0";
            if (c.excludeTrait != 0) return "excludeTrait=" + c.excludeTrait + "≠0";
            if (c.conditionsFilter != 340) return "conditionsFilter=" + c.conditionsFilter + "≠340 onlyRemnants";
            if (c.excludeCondition != 0) return "excludeCondition=" + c.excludeCondition + "≠0（onlyRemnants 必须正条件）";
            if (c.maxTargets != 0 && c.maxTargets != 1) return "maxTargets=" + c.maxTargets + "∉{0,1}（超出本批封闭形）";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0（随机裁剪由共享 Resolver 处理，只收缺省随机法）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0) return "attackFilter/Option=" + c.attackFilter + "/" + c.attackFilterOption + "≠0";
            if (c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return "currentHealthFilter/Option=" + c.currentHealthFilter + "/" + c.currentHealthFilterOption + "≠0";
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0) return "manaCostFilter/Option=" + c.manaCostFilter + "/" + c.manaCostFilterOption + "≠0";
            if (c.rarityFilter != 0 || c.rarityFilterOption != 0) return "rarityFilter/Option=" + c.rarityFilter + "/" + c.rarityFilterOption + "≠0";
            if (c.spellType != 0) return "spellType=" + c.spellType + "≠0";
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "夹带 board-only 标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "夹带 countCriteria";
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  原子 handler · LineA.Reanimate（ca430）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineAReanimateHandler : AtomRowHandler
        {
            internal static readonly LineAReanimateHandler Instance = new LineAReanimateHandler();
            LineAReanimateHandler() { }

            internal override string Kind { get { return LineAReanimateKind; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) { why = "LineA.Reanimate 行/Logic 为空"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chosenAbility != LineAReanimateCa) return AtomRowDecodeOutcome.NotMine;
                // ① 修饰：原版 ca430 支只读 possibleTargets / priority / thisCard / blockPlayerActions / checkIfCasterInPlay；不读概率、倍率、次数、playersAffected。
                if (row.Modifiers == null || !row.Modifiers.IsNeutral)
                {
                    why = "LineA.Reanimate 只收无闸固定形（playersAffected=" + lg.playersAffected + " furtherMultiplier=" + lg.furtherMultiplier + " chanceOfHappening=" + lg.chanceOfHappening + " checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "）";
                    return AtomRowDecodeOutcome.Rejected;
                }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "LineA.Reanimate multiplier 非缺席/any（动态倍率/重复次数原版 ca430 不读，本批不收）"; return AtomRowDecodeOutcome.Rejected; }
                // ② 同行兄弟载荷：原版 ca430 支一律不读。只收全中性；任何非中性（如 SAU40 ab1 lg0 的 buff bt1 health+3）一律拒认整行 → 整卡回落旧路。
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "LineA.Reanimate 同行 damage 非中性（ca430 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal)) { why = "LineA.Reanimate 同行 heal 非中性（ca430 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthBuffNeutral(lg.buff)) { why = "LineA.Reanimate 同行 buff 非中性（buffType=" + lg.buff.buffType + " trait=" + lg.buff.trait + " healthChange=" + lg.buff.healthChange + "；ca430 不读，本批只收中性残形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "LineA.Reanimate 同行 handBuff 非中性（ca430 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "LineA.Reanimate 同行 manaBuff 非中性（ca430 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "LineA.Reanimate 同行 summon 非中性（ca430 不读）"; return AtomRowDecodeOutcome.Rejected; }
                // ③ 目标行：已注册单位适配器实例 + shape/ta 一致 + 各自封闭形复检（内置 ta30_chosen 或本模块 ta10 onlyRemnants）。
                var t = dc != null ? dc.Target : null;
                string tw = LineAReanimateTargetClosedWhy(t, row.TargetAdapter);
                if (tw != null) { why = "LineA.Reanimate " + tw; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new LineAReanimatePayload { Ca = LineAReanimateCa, Ta = t.Ta, MaxTargets = t.MaxTargets, TargetShape = t.Shape, RowsExpected = 1 };
                return AtomRowDecodeOutcome.Accepted;
            }

            /// <summary>行级投影：ca430 不是 ca20 固定治疗读点 ⇒ 运行期 abilityHeal(ai,li) 必须为空（与线 A 其它原子同源）。其余列由入口帧通用逐行核。</summary>
            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                return AtomBuiltinRuntimeRowHealColumnWhy(pc != null ? pc.Card : null, pc != null ? pc.Truth : null, pc != null ? pc.AbilityIndex : -1, pc != null ? pc.LogicIndex : -1);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                if (ec == null || ec.Ctx == null || ec.Step == null) return 0;
                var ctx = ec.Ctx;
                var p = ec.Step.Payload as LineAReanimatePayload;
                string by = ec.By ?? "原子引擎[RowComposer]·reanimate";
                string source = string.IsNullOrEmpty(ec.SourceName) ? "Reanimate" : ec.SourceName;
                var targets = ec.Targets ?? new List<UnitState>();
                _atomReanimateRows++;
                _atomReanimateLastTa = p != null ? p.Ta : 0;
                _atomReanimateLastShape = p != null && string.Equals(p.TargetShape, LineAReanimateShapeTa10OnlyRemnants, StringComparison.Ordinal) ? 10 : (p != null && string.Equals(p.TargetShape, AtomRowComposerShapeTa30, StringComparison.Ordinal) ? 30 : 0);
                _atomReanimateLastTargetCount = targets.Count;
                if (p == null || p.Ca != LineAReanimateCa) { ctx.Log(by + "：ca430 Reanimate 载荷缺失/畸形 ⇒ 本步不执行（不计命中）"); return 0; }
                int owner = ec.Owner;
                if (owner < 0 || owner > 1 || ctx.Players == null || owner >= ctx.Players.Length || ctx.Players[owner] == null)
                {
                    ctx.Log(by + "：ca430 Reanimate（LineA.Reanimate）上下文缺施放方座位 ⇒ 不翻回（零状态）");
                    return 0;
                }
                var ps = ctx.Players[owner];
                int stepHits = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    _atomReanimateTargets++;
                    if (t == null) { _atomReanimateSkippedNull++; continue; }
                    // 资格闸：必须是施放方棋盘上现役的残骸对象（ReferenceEquals 定位格位；不信任外部给的下标）。
                    int slot = -1;
                    if (ps.Board != null) for (int s = 0; s < ps.Board.Length && s < BoardSpec.Size; s++) if (ReferenceEquals(ps.Board[s], t)) { slot = s; break; }
                    if (slot < 0)
                    {
                        _atomReanimateSkippedOffBoard++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」ca430 Reanimate ⇒ 目标不在施放方棋盘上（非本座残骸/已离场）⇒ 跳过（不计命中、零状态）");
                        continue;
                    }
                    if (!t.IsRemnant)
                    {
                        _atomReanimateSkippedNotRemnant++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」ca430 Reanimate ⇒ 目标不是在场残骸（IsRemnant=false，槽 " + slot + "）⇒ 跳过（不计命中、零状态）");
                        continue;
                    }
                    bool ok = LineAReanimateOneInPlace(ctx, owner, slot, t, by, source);
                    if (ok) { stepHits++; _atomReanimateReanimated++; }
                }
                ctx.Log(by + "：ca430 reanimate（" + LineAReanimateKind + " · " + (p.TargetShape ?? "?") + " ta" + p.Ta + " · 原版 PlayAbility case430 → AddTransformFromRemnant → ResolveTransformFromRemnant 回调；唯一重置口 ReanimateRemnantInPlace + 既有进场收尾）⇒ 目标 " + targets.Count + " 个 · 实际翻回 " + stepHits + " · skippedNull=" + _atomReanimateSkippedNull + " skippedNotRemnant=" + _atomReanimateSkippedNotRemnant + " skippedOffBoard=" + _atomReanimateSkippedOffBoard + "（0 RNG）");
                return stepHits;
            }
        }

        /// <summary>目标规格封闭白名单（ca430）：只认内置 ta30_chosen 或本模块 linea_ta10_only_remnants，并复检各自封闭形。</summary>
        internal static string LineAReanimateTargetClosedWhy(AtomRowTargetSpec t, AtomRowTargetAdapter adapter)
        {
            if (t == null) return "目标规格缺席";
            if (t.Subject != AtomRowTargetSubject.Unit) return "只收单位目标行（Subject=" + t.Subject + " shape=" + (t.Shape ?? "null") + "）";
            if (adapter == null) return "目标适配器未绑定";
            if (ReferenceEquals(adapter, AtomTa30ChosenTargetAdapter.Instance))
            {
                if (t.Ta != 30 || !string.Equals(t.Shape, AtomRowComposerShapeTa30, StringComparison.Ordinal)) return "ta30 适配器实例与 shape/ta 不一致（shape=" + (t.Shape ?? "null") + " ta=" + t.Ta + "）";
                string cw = AtomOnlyTaWhy(t.Criteria, 30);
                return cw == null ? null : "ta30_chosen truth 封闭形不成立：" + cw;
            }
            if (ReferenceEquals(adapter, LineAReanimateOnlyRemnantsAdapter.Instance))
            {
                if (t.Ta != 10 || !string.Equals(t.Shape, LineAReanimateShapeTa10OnlyRemnants, StringComparison.Ordinal)) return "ta10 适配器实例与 shape/ta 不一致（shape=" + (t.Shape ?? "null") + " ta=" + t.Ta + "）";
                string cw = LineAReanimateOnlyRemnantsCriteriaWhy(t.Criteria);
                return cw == null ? null : "linea_ta10_only_remnants truth 封闭形不成立：" + cw;
            }
            return "目标适配器 " + (adapter.Shape ?? "null") + " 不在 LineA.Reanimate 已证封闭白名单 {ta30_chosen, linea_ta10_only_remnants}";
        }

        /// <summary>单个在场残骸的原版回调整序（与 legacy DoReanimate 原地翻回支逐调用同序）：唯一重置口 ReanimateRemnantInPlace → 光环/Reanimated 广播/掉标 →
        /// ApplyDeployTurnState → CheckStun → Deploy(Reanimate) 信号 → 成就计数。失败仅可能因对象被原语判空；异常一律走 finally 清标。</summary>
        internal static bool LineAReanimateOneInPlace(BattleContext ctx, int owner, int slot, UnitState rem, string by, string source)
        {
            if (ctx == null || rem == null || !rem.IsRemnant) return false;
            var ps = ctx.Players != null && owner >= 0 && owner < ctx.Players.Length ? ctx.Players[owner] : null;
            if (ps == null || ps.Board == null || slot < 0 || slot >= ps.Board.Length || !ReferenceEquals(ps.Board[slot], rem)) return false;
            rem.MarkCardState(CardStateOptions.inPlayTransforming);
            if (ctx.CardStateProbe != null) ctx.CardStateProbe(rem);
            try
            {
                var back = ReanimateRemnantInPlace(rem);   // 唯一重置原语：清 ActiveEffects/ActiveEnchantments → TransformBackFromRemnant（ResetToValuesInHand(true) + IsRemnant/IsLeavingRemnant=false）
                if (back == null) return false;
                back.DeployedTurn = ctx.Turn;
                ps.Board[slot] = back;
                Auras.Recompose(ctx);
                BroadcastWhen(ctx, WhenEventKind.Reanimated, owner, rem.Card, back);
                rem.ClearCardStateMark();
                RuleCore.ApplyDeployTurnState(back);
                CheckStun(ctx, back, by);
                ctx.Log(by + "：「" + (source ?? "Reanimate") + "」把 " + (rem.Name ?? "?") + " 从**残骸**翻回来（槽 " + slot + " · 原地同对象 · LineA.Reanimate）");
                ctx.Emit(EvtKind.Deploy, owner, slot, rem.Name, deployFrom: DeploySource.Reanimate, instanceId: rem.InstanceId);
                if (ctx.CardStateProbe != null) ctx.CardStateProbe(rem);
                ctx.Tally.AddReanimated(owner);
                return true;
            }
            finally
            {
                rem.ClearCardStateMark();
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · linea_reanimate_tactic（Order=40；普通打出 trigger0 战术，整卡全部行 ca430）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineAReanimateTacticFrame : AtomRowEntryFrame
        {
            internal static readonly LineAReanimateTacticFrame Instance = new LineAReanimateTacticFrame();
            LineAReanimateTacticFrame() { }

            internal override string FrameKey { get { return LineAReanimateFrameTactic; } }
            internal override int Order { get { return LineAReanimateOrder; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }
            // ParticipatesInTacticBodyCompile 默认 true：由 TryExecuteStructuredAtomTactic → 内核 TryCompileAtomRowComposerPlan 询问。

            /// <summary>资格快速门：只有 truth 里确实含 chosenAbility=430 行的战术才进入本帧的 TryDecodeTruth；其它卡不参与、不覆盖内核诊断 why。</summary>
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc)
            {
                if (card == null || tc == null || tc.cardType != 20 || tc.abilities == null) return false;
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab = tc.abilities[ai];
                    if (ab == null || ab.logic == null) continue;
                    for (int li = 0; li < ab.logic.Length; li++) if (ab.logic[li] != null && ab.logic[li].chosenAbility == LineAReanimateCa) return true;
                }
                return false;
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (tc.cardType != 20) { why = "cardType=" + tc.cardType + "≠20(Tactic)"; return false; }
                if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { why = "hasActiveAbility/hasAlternativeAbility 非零"; return false; }
                if (tc.keyword != 0) { why = "keyword=" + tc.keyword + "≠0"; return false; }
                if (tc.targeted != 0 && tc.targeted != 1) { why = "targeted=" + tc.targeted + "∉{0,1}"; return false; }
                if (tc.maxTargets != 0) { why = "maxTargets=" + tc.maxTargets + "≠0"; return false; }
                string tw = LineAReanimateCardTraitsWhy(tc);
                if (tw != null) { why = tw; return false; }
                var abils = tc.abilities;
                if (abils == null || abils.Length != 1 || abils[0] == null) { why = "整卡 abilities 不是恰 1 条"; return false; }
                var ab = abils[0];
                if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                { why = "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0）"; return false; }
                if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                { why = "ability 级 acting/target/board/multiCount criteria 闸非缺席"; return false; }
                var lgs = ab.logic;
                if (lgs == null || lgs.Length < 1) { why = "logic 行数<1"; return false; }
                for (int li = 0; li < lgs.Length; li++)
                {
                    if (lgs[li] == null) { why = "logic[" + li + "] 为 null"; return false; }
                    if (lgs[li].chosenAbility != LineAReanimateCa) { why = "logic[" + li + "].chosenAbility=" + lgs[li].chosenAbility + "≠430 reanimate（本帧只收全部行为 ca430 的战术）"; return false; }
                }
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps;
                if (!AtomComposerDecodeRowList(card, tc, 0, cid, display, out steps, out why) || steps == null) return false;
                if (steps.Count != lgs.Length) { why = "内部 steps 数≠truth 行数"; return false; }
                for (int i = 0; i < steps.Count; i++)
                {
                    var st = steps[i];
                    if (st == null || !string.Equals(st.Kind, LineAReanimateKind, StringComparison.Ordinal)) { why = "内部 steps[" + i + "] 未被 LineA.Reanimate 认领"; return false; }
                    if (st.Target == null || st.Payload == null) { why = "内部 steps[" + i + "] 缺目标规格/载荷"; return false; }
                }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = ab.trigger, TriggerValue = ab.triggerValue, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.None, ActingCard = AtomRowActorSource.None,
                    },
                };
                return true;
            }

            /// <summary>运行期 unitConditions 的只读卡级元数据（本帧口径，不改内置帧 predicate）：ab=-3 的 targetscore / nontarget / cardtarget 三种 role。
            /// truth DTO 不导出 cards_engine 的 cardTargetScoringCriteria/nonTargetScoringCriteria，它们是 AI 评分/上游选靶门（PickGate）的只读投影；
            /// 原版 ca430 PlayAbility 支不读它们（只遍历 GetTargets 预解好的 possibleTargets）⇒ 本帧允许这三种卡级元数据行存在，其它任何 role 或 ability 级条件行一律仍算漂移。</summary>
            static bool LineAReanimateIsCardLevelMetadata(CardDef.ConditionSpec c)
            {
                if (c == null) return false;
                if (AtomRowComposerIsScoringMetadata(c)) return true;
                if (c.Ability != -3) return false;
                return string.Equals(c.Role, "cardtarget", StringComparison.Ordinal) || string.Equals(c.Role, "nontarget", StringComparison.Ordinal);
            }

            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                if (card == null || tc == null || tc.abilities == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
                var steps = plan.Steps;
                if (tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null) return "内部 truth/steps 为空（本帧只认恰 1 ability）";
                if (steps.Count != tc.abilities[0].logic.Length) return "内部 steps 数≠truth 行数";
                // ① 卡级：卡种 / 目标旗 / 静态 trait 与 truth 逐项相等（本帧允许的 trait 只有空或 [ephemeral(5) 0]，仍以 truth 为准逐项比）。
                if (card.CardType != 20 || card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth 20/tactic 不一致";
                if (card.Targeted != tc.targeted) return "runtime Targeted=" + card.Targeted + "≠truth " + tc.targeted;
                if (!card.CardTraitsKnown || card.CardTraits == null) return "runtime cardTraits 未知";
                int expTraitCount = tc.cardTraits != null ? tc.cardTraits.Length : 0;
                if (card.CardTraits.Count != expTraitCount) return "runtime cardTraits 条数=" + card.CardTraits.Count + "≠truth " + expTraitCount;
                for (int i = 0; i < expTraitCount; i++)
                {
                    var tt = tc.cardTraits[i]; var rt = card.CardTraits[i];
                    if (tt == null || rt == null) return "runtime cardTraits[" + i + "] 空项";
                    if (!string.Equals(tt.name ?? "", rt.Name ?? "", StringComparison.OrdinalIgnoreCase)) return "runtime cardTraits[" + i + "] name=" + (rt.Name ?? "null") + "≠truth " + (tt.name ?? "null");
                    if (rt.Value != tt._traitValue) return "runtime cardTraits[" + i + "] value=" + rt.Value + "≠truth " + tt._traitValue;
                }
                // ② TriggerAbilityIndices 整卡逐行 = truth 全部 (Ab:Lg:Trigger:TriggerValue:Ca:Pa)
                var all = card.TriggerAbilityIndices;
                if (all == null) return "runtime TriggerAbilityIndices 未知（旧表）";
                var expIdx = new List<string>(8);
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab0 = tc.abilities[ai];
                    if (ab0 == null || ab0.logic == null) return "truth abilities[" + ai + "] 结构异常";
                    for (int li = 0; li < ab0.logic.Length; li++)
                    {
                        var lg0 = ab0.logic[li];
                        if (lg0 == null) return "truth abilities[" + ai + "].logic[" + li + "] 为 null";
                        expIdx.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                    }
                }
                if (all.Length != expIdx.Count) return "runtime TriggerAbilityIndices 行数=" + all.Length + "≠truth " + expIdx.Count;
                for (int i = 0; i < expIdx.Count; i++)
                {
                    var ar = all[i];
                    if (ar == null) return "runtime TriggerAbilityIndices[" + i + "] 为空";
                    string sig = ar.Ab + ":" + ar.Lg + ":" + ar.Trigger + ":" + ar.TriggerValue + ":" + ar.Ca + ":" + ar.Pa;
                    if (!string.Equals(sig, expIdx[i], StringComparison.Ordinal)) return "runtime TriggerAbilityIndices[" + i + "]=" + sig + "≠truth " + expIdx[i];
                }
                // ③ TriggerAbilityRowsOf(0) = truth 全部 trigger0 行（本形状全部 trigger0）
                var rows = card.TriggerAbilityRowsOf(0);
                var expRows = new List<string>(8);
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab0 = tc.abilities[ai];
                    if (ab0.trigger != 0) continue;
                    for (int li = 0; li < ab0.logic.Length; li++)
                    {
                        var lg0 = ab0.logic[li];
                        expRows.Add(ai + ":" + li + ":" + ab0.trigger + ":" + ab0.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
                    }
                }
                if (rows == null || rows.Length != expRows.Count) return "runtime TriggerAbilityRowsOf(0) 行数=" + (rows == null ? "null" : rows.Length.ToString()) + "≠truth " + expRows.Count;
                for (int i = 0; i < expRows.Count; i++)
                {
                    var rr = rows[i];
                    if (rr == null) return "runtime TriggerAbilityRowsOf(0)[" + i + "] 为空";
                    string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                    if (!string.Equals(rsig, expRows[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(0)[" + i + "]=" + rsig + "≠truth " + expRows[i];
                }
                // ④ 36 格逐行 + damage/heal/mana 逐行（含 truth 之外不得多出行）；逐行钩交 handler/适配器。
                if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
                if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
                for (int ai = 0; ai <= tc.abilities.Length; ai++)
                {
                    for (int li = 0; li < 8; li++)
                    {
                        bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
                        var cs = card.AbilityTargetCriteriaAt(ai, li);
                        if (!truthHas)
                        {
                            if (cs != null) return "runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）";
                            var rd0 = card.AbilityDamageAt(ai, li);
                            if (rd0 != null) return "runtime 多出 abilityDamage(" + ai + "," + li + ")（truth 无此行）";
                            var rh0 = card.AbilityHealAt(ai, li);
                            if (rh0 != null) return "runtime abilityHeal(" + ai + "," + li + ") 非空（truth 该行非 ca20 固定治疗读点）";
                            if (card.AbilityManaBuffAt(ai, li) != null) return "runtime abilityMana(" + ai + "," + li + ") 非空（truth 无能量载荷）";
                            continue;
                        }
                        string cw = AtomCodex145RuntimeCriteriaWhy(cs, tc.abilities[ai].logic[li].targetCriteria, ai, li);
                        if (cw != null) return cw;
                        var rd = card.AbilityDamageAt(ai, li);
                        var lgD = tc.abilities[ai].logic[li];
                        var d = lgD.damage;
                        int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
                        if (rd == null || rd.Ab != ai || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo)
                            return "runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
                        var st = AtomBuiltinFrameFindStep(steps, ai, li);
                        if (st == null || st.Handler == null) return "runtime 行(" + ai + "," + li + ") 无已绑定原子 handler";
                        var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = ai, LogicIndex = li };
                        string hp = st.Handler.RuntimeProjectionWhy(pc);
                        if (hp != null) return hp;
                        if (st.TargetAdapter != null) { string ap = st.TargetAdapter.RuntimeProjectionWhy(pc); if (ap != null) return ap; }
                        string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                        if (mp != null) return mp;
                    }
                }
                // ⑤ abilityBuffs 旁表（内置 AddStats 等整卡钩）：truth 每行非中性 buff 运行期恰一行逐格相等；只投影不施加。
                string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
                if (bw != null) return bw;
                // ⑥ 逐行 summon 投影（ca430 行 summon 中性 ⇒ 运行期必须无对应投影）。
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab2 = tc.abilities[ai];
                    for (int li = 0; li < ab2.logic.Length; li++)
                    {
                        string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), ab2.logic[li].summon, ai, li);
                        if (sw != null) return "v23 " + sw;
                    }
                }
                // ⑦ 闸列 / 条件：abilityActingCriteria & abilityLevelCriteria 必须为空；unitConditions 只放行本帧只读卡级元数据 + role=target 条件投影行（与 truth 逐行双向核）。
                if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
                if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
                if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
                var targetCondRows = new List<CardDef.ConditionSpec>();
                for (int i = 0; i < card.Conditions.Count; i++)
                {
                    var cnd = card.Conditions[i];
                    if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                    if (LineAReanimateIsCardLevelMetadata(cnd)) continue;
                    if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                    return "runtime unitConditions[" + i + "] 非只读卡级元数据行（ability=" + cnd.Ability + " logic=" + cnd.Logic + " role=" + (cnd.Role ?? "null") + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
                }
                string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc, targetCondRows);
                if (tcw != null) return tcw;
                return null;
            }

            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + AtomRowComposerName + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ ca430 Reanimate 整卡不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }
        }

        /// <summary>本帧允许的卡级 cardTraits：空表，或恰一项 ephemeral(5, value 0)（Reanimate 牌自带）——其它静态特性层列出一律不认领（交旧路）。</summary>
        internal static string LineAReanimateCardTraitsWhy(CardAbilitiesTruth.CardDto tc)
        {
            var tr = tc != null ? tc.cardTraits : null;
            if (tr == null || tr.Length == 0) return null;
            if (tr.Length == 1 && tr[0] != null && tr[0]._trait == LineAReanimateTraitEphemeral && tr[0]._traitValue == 0) return null;
            return "卡级 cardTraits 不在本帧封闭形 {空, [ephemeral(5) value0]}（条数=" + tr.Length + "）";
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest 只读/合成诊断口（仅供 B546；⛔ 生产侧别调；不改变旧计数含义）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        static string LineAReanimateDecodeText(LineAReanimatePayload p)
        {
            return "Accepted|ca=" + p.Ca + ";ta=" + p.Ta + ";shape=" + p.TargetShape + ";maxTargets=" + p.MaxTargets + ";rounds=" + p.RowsExpected;
        }

        static AtomRowTargetSpec LineAReanimateClassifyForTest(int logicIndex, AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out AtomRowTargetAdapter adapter, out string why)
        {
            adapter = null; why = null;
            var lg = row != null ? row.Logic : null;
            AtomRowTargetSpec spec; string aw;
            if (AtomTa30ChosenTargetAdapter.Instance.TryClassify(null, 0, logicIndex, lg, out spec, out aw)) { adapter = AtomTa30ChosenTargetAdapter.Instance; return spec; }
            if (LineAReanimateOnlyRemnantsAdapter.Instance.TryClassify(null, 0, logicIndex, lg, out spec, out aw)) { adapter = LineAReanimateOnlyRemnantsAdapter.Instance; return spec; }
            why = aw ?? "targetCriteria 非已注册形状（ta=" + (lg != null && lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）";
            return null;
        }

        /// <summary>合成/真读 truth 行只读解码：走与内核相同的目标适配器两候选（内置 ta30_chosen、本模块 linea_ta10_only_remnants）+ 同一 handler.TryDecodeRow。
        /// 返回 "NotMine"（无适配器认领该目标形，内核将在目标阶段静默不认领） / "Rejected"（why=原因） / "Accepted|ca=430;ta=..;shape=..;maxTargets=..;rounds=1"。零计数零状态。</summary>
        public static string StructuredAtomRowComposerReanimateDecodeForTest(CardAbilitiesTruth.LogicDto lg, out string why)
        {
            why = null;
            AtomComposerEnsureKernel();
            if (lg == null) { why = "logic=null"; return "NotMine"; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            if (lg.chosenAbility != LineAReanimateCa) { why = "chosenAbility=" + lg.chosenAbility + "≠430"; return "NotMine"; }
            AtomRowTargetAdapter adapter;
            var spec = LineAReanimateClassifyForTest(0, null, row, out adapter, out why);
            if (spec == null) return "NotMine";
            row.Target = spec; row.TargetAdapter = adapter;
            var dc = new AtomRowDecodeContext { Card = null, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = "B546_SYNTH", DisplayName = "B546_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineAReanimateHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc == AtomRowDecodeOutcome.NotMine) return "NotMine";
            if (oc == AtomRowDecodeOutcome.Rejected) return "Rejected";
            return LineAReanimateDecodeText((LineAReanimatePayload)row.Payload);
        }

        static int LineAReanimateExecRowForTest(BattleContext ctx, int owner, CardDef caster, AtomRowComposerRowPlan row, AtomRowTargetSpec spec, AtomRowTargetAdapter adapter, UnitState chosen, string byPrefix, out string why)
        {
            why = null;
            AtomRowEntryBinding binding = new AtomRowEntryBinding { Trigger = 0, TriggerValue = 0, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0 };
            List<UnitState> targets;
            if (ReferenceEquals(adapter, AtomTa30ChosenTargetAdapter.Instance)) targets = chosen != null ? new List<UnitState>(1) { chosen } : new List<UnitState>();
            else
            {
                var rc = new AtomRowTargetResolveContext { Ctx = ctx, Owner = owner, Card = caster, Plan = null, Step = row, StepIndex = 0, Chosen = chosen, Binding = binding, Role = LineAReanimateHandler.Instance.TargetRole, CommitRandom = true, Resolved = null };
                AtomRowTargetResolution res = adapter.Resolve(rc);
                if (res == null || (res.Status != TargetStatus.Ok && res.Status != TargetStatus.Empty)) { why = "Resolve 状态=" + (res == null ? "null" : res.Status.ToString()) + " " + (res != null ? res.Error : ""); return 0; }
                targets = res.Targets ?? new List<UnitState>();
            }
            var ec = new AtomRowExecuteContext { Ctx = ctx, Owner = owner, Card = caster, Step = row, StepIndex = 0, Targets = targets, By = byPrefix + "·" + (caster != null ? caster.Id : "?"), ByRoot = byPrefix, SourceName = caster != null && !string.IsNullOrEmpty(caster.Name) ? caster.Name : (caster != null ? caster.Id : "?"), CastToken = "b546:forTest", Binding = binding };
            return LineAReanimateHandler.Instance.ExecuteRow(ec);
        }

        /// <summary>合成 DTO 直调：同一 handler.TryDecodeRow + 同一 ExecuteRow（不经内核 Dispatch/帧 ⇒ 只动本原子独立计数；runs/steps/hits 与旧计数不动）。
        /// ta30 ⇒ 收件人 [chosen]；ta10 onlyRemnants ⇒ 目标表由本模块适配器 → 共享 ResolveUnitTargets 预解（会按原版随机裁剪规则推进 ctx 随机游标）。返回 fired=实际翻回数；非 Accepted ⇒ 0 + why。</summary>
        public static int StructuredAtomRowComposerReanimateExecuteSyntheticForTest(BattleContext ctx, int owner, CardDef caster, CardAbilitiesTruth.LogicDto lg, UnitState chosen, out string why)
        {
            why = null;
            if (ctx == null || caster == null) { why = "ctx/caster=null"; return 0; }
            if (lg == null) { why = "logic=null"; return 0; }
            AtomComposerEnsureKernel();
            var row = new AtomRowComposerRowPlan { AbilityIndex = 0, LogicIndex = 0, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            if (lg.chosenAbility != LineAReanimateCa) { why = "NotMine chosenAbility≠430"; return 0; }
            AtomRowTargetAdapter adapter;
            var spec = LineAReanimateClassifyForTest(0, null, row, out adapter, out why);
            if (spec == null) { why = "NotMine " + (why ?? ""); return 0; }
            row.Target = spec; row.TargetAdapter = adapter;
            var dc = new AtomRowDecodeContext { Card = caster, Truth = null, Ability = null, AbilityIndex = 0, LogicIndex = 0, CardId = caster.Id ?? "B546_SYNTH", DisplayName = caster.Name ?? "B546_SYNTH", Target = spec };
            AtomRowDecodeOutcome oc = LineAReanimateHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = why ?? "NotMine"; return 0; }
            row.Handler = LineAReanimateHandler.Instance; row.Kind = LineAReanimateKind;
            return LineAReanimateExecRowForTest(ctx, owner, caster, row, spec, adapter, chosen, "B546合成DTO", out why);
        }

        /// <summary>真实 live truth 行直调：同一 handler 解码 + 同一 ExecuteRow（不经内核 Dispatch ⇒ 只动本原子独立计数）；目标表按该行 ta 形经同一适配器预解。
        /// 返回 fired=实际翻回数；why=非 Accepted/上下文问题原因。</summary>
        public static int StructuredAtomRowComposerReanimateExecuteTruthRowForTest(BattleContext ctx, int owner, CardDef card, int abilityIndex, int logicIndex, UnitState chosen, out string why)
        {
            why = null;
            if (ctx == null || card == null) { why = "ctx/card=null"; return 0; }
            AtomComposerEnsureKernel();
            var tc = CardAbilitiesTruth.Find(card.Id);
            var lg = tc != null && tc.abilities != null && abilityIndex >= 0 && abilityIndex < tc.abilities.Length && tc.abilities[abilityIndex] != null && tc.abilities[abilityIndex].logic != null && logicIndex >= 0 && logicIndex < tc.abilities[abilityIndex].logic.Length ? tc.abilities[abilityIndex].logic[logicIndex] : null;
            if (lg == null) { why = "truth 行不存在"; return 0; }
            var row = new AtomRowComposerRowPlan { AbilityIndex = abilityIndex, LogicIndex = logicIndex, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
            if (lg.chosenAbility != LineAReanimateCa) { why = "NotMine chosenAbility≠430"; return 0; }
            AtomRowTargetAdapter adapter;
            var spec = LineAReanimateClassifyForTest(logicIndex, null, row, out adapter, out why);
            if (spec == null) { why = "NotMine " + (why ?? ""); return 0; }
            row.Target = spec; row.TargetAdapter = adapter;
            var dc = new AtomRowDecodeContext { Card = card, Truth = tc, Ability = tc.abilities[abilityIndex], AbilityIndex = abilityIndex, LogicIndex = logicIndex, CardId = tc.id ?? card.Id, DisplayName = string.IsNullOrEmpty(tc.name) ? card.Id : tc.name, Target = spec };
            AtomRowDecodeOutcome oc = LineAReanimateHandler.Instance.TryDecodeRow(dc, row, out why);
            if (oc != AtomRowDecodeOutcome.Accepted) { if (oc == AtomRowDecodeOutcome.NotMine) why = why ?? "NotMine"; return 0; }
            row.Handler = LineAReanimateHandler.Instance; row.Kind = LineAReanimateKind;
            return LineAReanimateExecRowForTest(ctx, owner, card, row, spec, adapter, chosen, "B546合成", out why);
        }

        /// <summary>只读整卡诊断：直接问 linea_reanimate_tactic 帧的 TryDecodeTruth / RuntimeProjectionWhy（零计数零状态）。返回 "ok: kinds" / "decodeFail: …" / "runtimeDrift: …"。</summary>
        public static string StructuredAtomRowComposerReanimateFrameDiagForTest(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "null card";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth missing";
            AtomComposerEnsureKernel();
            AtomRowComposerPlan p; string why;
            if (!LineAReanimateTacticFrame.Instance.TryDecodeTruth(card, tc, out p, out why) || p == null) return "decodeFail: " + (why ?? "?");
            var kinds = new List<string>();
            for (int i = 0; i < p.Steps.Count; i++) kinds.Add(p.Steps[i].Kind + "/" + p.Steps[i].TargetShape);
            string rw = LineAReanimateTacticFrame.Instance.RuntimeProjectionWhy(card, tc, p);
            return rw == null ? "ok: " + string.Join(" ", kinds.ToArray()) : "runtimeDrift: " + rw;
        }
    }
}
