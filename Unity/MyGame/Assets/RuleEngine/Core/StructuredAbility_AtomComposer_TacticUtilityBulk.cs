// StructuredAbility_AtomComposer_TacticUtilityBulk.cs — 会话513 · 线 healmana · 普通战术正文 trigger0「中频实用族」通用原子批量线（B560）
//
// ── 范围（只认 truth 形状，⛔ 无卡号白名单；新文件自带 handler + 入口帧，不改旧 owner/旧断言/truth/Resources）──────────
//   本线覆盖普通打出战术（truth cardType=20；runtime 可为 tactic/defence）唯一 ability trigger0 的正文，新增两个通用原子：
//     · TacticUtility.ResetDuty（ca475 resetDuty）：原版 `AbilityLogic__PlayAbility.c:1934-1959`（case 0x1db）遍历 possibleTargets，
//         逐目标 `BattleManager__AddResetDuty(bm, target, target.isPlayer, priority, checkIfCasterInPlay, thisCard, blockPlayerActions)`。
//         `BattleManager__AddResetDuty.c:34/98` 只组一条 `BattleAction(0x57=87 resetDuty)` 入自动动作队列（无 trait 判断）；
//         `BattleManager__ResolveResetDuty.c:5-9` 出队时对传进来的那张**无条件**写 `*(byte*)(target+0x4c)=0`（= UnitState.ActiveAbilityUsed）→
//         `CardScript__UpdateFigures`（表现层刷新；引擎侧数值现算，无陈旧副本）。⇒ 唯一原语 = 既有 `RuleCore.AddResetDuty(ctx, target, ActionPriority.Instant)`
//         （RuleCore.cs:16111；该原语正是为 chosenAbility 475「落点」而建、今天无调用方；⛔ 本文件不复制状态机、不直接清字段）。0 RNG / 0 新存储。
//         语义边界：原语只清 +0x4c（ActiveAbilityUsed），不清 DutyUsed（那是旧近似位）/Exhausted/AttacksThisTurn/SummonSickness；入队→出队才清，同步段不清。
//     · （ca50 buffHand 见文件尾部，若本批证据不足则不注册 —— 以 RegisterRowComposerTacticUtilityBulk 实际注册为准）
//
// ── 入口帧 trigger0_tactic_utility_bulk（Order=100；默认，晚于内置 trigger0_tactic=0 与 reanimate 40 / summon_variant 44）──────
//   只在内置帧与既有专属帧**都不认领**之后才被问到（AtomComposerDecodeAnyFrame 按 Order 升序取首个 TryDecodeTruth=true）。
//   整卡闸（纯 truth）：cardType==20；hasActiveAbility/hasAlternativeAbility==0；keyword==0；targeted∈{0,1}；cardTraits 严格为空
//     （静态特性层含 Ephemeral 一律不归本帧 ⇒ 隐藏卡 Lead by Example / Cadian Honour 明确 NotMine）；abilities 恰 1 条且 trigger==0、
//     triggerValue/priority/abilityContext/randomAbilityChoice 全 0；ability 级 criteria 同内置闸 I（acting/board/multiCount 严格缺席、targetCriteria 过闸）。
//   与内置帧的**两处**差异（均只放宽、仅服务新原子，⛔ 不改变内置帧行为）：
//     ① logic 行数 ≥1（内置只收 ≥2；单行留给内置/旧单原子 lane；本帧只在解码出至少一行 TacticUtility.* kind 时才认领）；
//     ② 卡级 `maxTargets` 不参与闸：它是卡面选靶/AI 元数据（AM47 truth maxTargets=1、targeted=0；运行期投影只核 Targeted，行内裁剪由各行 criteria 自管）。
//   行解码复用内核 AtomComposerDecodeRowList（既有目标适配器 + 已注册原子 handler + 本文件新 handler）；任何一行 Rejected/无人认领 ⇒ 整卡 false 零计数零 Drift。
//   运行期投影 RuntimeProjectionWhy：自含只读审计（同内置帧 ①–⑦ 口径），唯一放宽 ⑦：运行期 unitConditions 除 ab=-3 role="targetscore" 外，
//     还放行 ab=-3 role="nontarget"（= truth 卡级 nonTargetScoringCriteria[] 的 AI 评分投影，rules 不消费；先例 LineC_PaidTactics.LineCPaidTacticIsScoringMetadata）。
//     任一不符 ⇒ 本帧独立 DriftRejects +1（同卡同因去重）+ 内核 NoteDrift ⇒ 整卡回落旧路（⛔ 零计数零半执行）。
//   执行：自有 Dispatch（不复用内置九计数寄存器；独立 runs/steps/hits/resetDutyHits/declined/drift）。PreExecutionGuard：chosen 带 Synapse 让旧复读路。
//   接线（共享文件最小追加，见报告）：AtomComposer.AtomComposerEnsureKernel 在 LineC 之后 +1 行 RegisterRowComposerTacticUtilityBulk()；
//     ResetStructuredAtomRowComposerForTest 尾 +1 行 ResetTacticUtilityBulkCounters()。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string TacticUtilityBulkFrameKey = "trigger0_tactic_utility_bulk";
        internal const string TacticUtilityKindResetDuty = "TacticUtility.ResetDuty";
        internal const string TacticUtilityKindHandBuffCost = "TacticUtility.HandBuffCost";
        internal const string TacticUtilityLogRoot = "原子引擎[TacticUtilityBulk]";

        // ── 私有载荷 ───────────────────────────────────────────────────────────────────────────────────────
        sealed class TacticUtilityResetDutyPayload : AtomRowPayload
        {
            internal int Priority;                         // 恒 ActionPriority.Instant（缺省 priority=0 的普通技能档）
            internal int DormantBuff, DormantDamage, DormantHeal, DormantHandBuff, DormantManaBuff;   // 只读诊断：同行不读残键，⛔ 不施加
        }

        sealed class TacticUtilityHandBuffCostPayload : AtomRowPayload
        {
            internal int CostChange, HandPlayersAffected, LimitedUses, NumberOfUses, UntilEndOfTurn;
            internal int Ta, HandFriendlyUnits, HandEnemyUnits, HandIncludeMinions, HandIncludeSpells, HandKeywordFilter, HandMaxTargets;
            internal int DormantSummonCount;               // 只读诊断：同行 summon 残键，⛔ 不召唤
        }

        // ── 独立计数（只经本文件读写；不触碰内置九计数/旧 _atomKit/v21/v22）────────────────────────────────────
        static int _tacticUtilityRuns, _tacticUtilitySteps, _tacticUtilityHits, _tacticUtilityDeclined, _tacticUtilityDriftRejects, _tacticUtilityResetHits, _tacticUtilityHandBuffHits, _tacticUtilityCastSeq;
        static readonly HashSet<string> _tacticUtilityDriftNoted = new HashSet<string>(StringComparer.Ordinal);

        public static int StructuredTacticUtilityRunsForTest { get { return _tacticUtilityRuns; } }
        public static int StructuredTacticUtilityStepsForTest { get { return _tacticUtilitySteps; } }
        public static int StructuredTacticUtilityHitsForTest { get { return _tacticUtilityHits; } }
        public static int StructuredTacticUtilityDeclinedForTest { get { return _tacticUtilityDeclined; } }
        public static int StructuredTacticUtilityDriftRejectsForTest { get { return _tacticUtilityDriftRejects; } }
        public static int StructuredTacticUtilityResetHitsForTest { get { return _tacticUtilityResetHits; } }
        public static int StructuredTacticUtilityHandBuffHitsForTest { get { return _tacticUtilityHandBuffHits; } }

        public static void ResetStructuredTacticUtilityForTest() { ResetTacticUtilityBulkCounters(); }
        internal static void ResetTacticUtilityBulkCounters()
        {
            _tacticUtilityRuns = 0; _tacticUtilitySteps = 0; _tacticUtilityHits = 0; _tacticUtilityDeclined = 0; _tacticUtilityDriftRejects = 0;
            _tacticUtilityResetHits = 0; _tacticUtilityHandBuffHits = 0; _tacticUtilityCastSeq = 0;
            _tacticUtilityDriftNoted.Clear();
        }
        static string TacticUtilityCountersText()
        {
            return "runs=" + _tacticUtilityRuns + " steps=" + _tacticUtilitySteps + " hits=" + _tacticUtilityHits + " declined=" + _tacticUtilityDeclined
                + " drift=" + _tacticUtilityDriftRejects + " resetDutyHits=" + _tacticUtilityResetHits + " handBuffHits=" + _tacticUtilityHandBuffHits;
        }
        static void TacticUtilityNoteDrift(string cardId, string why)
        {
            string key = (cardId ?? "?") + "|" + (why ?? "?");
            if (!_tacticUtilityDriftNoted.Add(key)) return;
            _tacticUtilityDriftRejects++;
            UnityEngine.Debug.LogWarning("[B560UTILITY] " + TacticUtilityBulkFrameKey + "「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps/hits）。");
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 LineC 之后调用一次）：只追加注册本线 handler 与帧；⛔ 不注册/不改任何目标适配器。</summary>
        internal static void RegisterRowComposerTacticUtilityBulk()
        {
            AtomComposerRegisterTargetAdapter(TacticUtilityCa50HandBuffAdapter.Instance);
            AtomComposerRegisterHandler(TacticUtilityResetDutyHandler.Instance);
            AtomComposerRegisterHandler(TacticUtilityHandBuffCostHandler.Instance);
            AtomComposerRegisterEntryFrame(TacticUtilityBulkTrigger0Frame.Instance);
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  非单位目标适配器 · tacticutility_ca50_handbuff（ca50 buffHand 行的 truth 目标形状：chosenAbility==50 且逻辑级 targetCriteria 严格中性）
        //    · 原版 ca50 支只读 logic.handBuff(+0x60)，不调 GetTargets / 不读逻辑级 targetCriteria / playersAffected；收件手牌由 handBuff.targetCriteria 定。
        //    · Resolve 不调 ResolveUnitTargets：直接 Ok + 空表。只认 ca50；其它 ca 一律 NotMine（不抢内置 ta30 / 线 A / 线 B / 线 C 任何行）。
        //    · 注册在内核列尾（晚于内置 ta30_chosen 与线 A ca0/ca60/ca100/ca250/ca70/ca3 等）：ca50 行此前无任何适配器认领，不改变旧分派。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal const string TacticUtilityShapeCa50HandBuff = "tacticutility_ca50_handbuff";

        internal sealed class TacticUtilityCa50HandBuffAdapter : AtomRowTargetAdapter
        {
            internal static readonly TacticUtilityCa50HandBuffAdapter Instance = new TacticUtilityCa50HandBuffAdapter();
            TacticUtilityCa50HandBuffAdapter() { }

            internal override string Shape { get { return TacticUtilityShapeCa50HandBuff; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Player; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != 50) return false;
                var c = lg.targetCriteria;
                if (!AtomRowComposerCriteriaStrictNeutral(c)) return false;   // 带逻辑级 criteria 的 ca50 行不归本适配器（交旧路/其它线）
                spec = new AtomRowTargetSpec { Shape = TacticUtilityShapeCa50HandBuff, Ta = c != null ? c.targetsAffected : 0, Subject = AtomRowTargetSubject.Player, Criteria = c };
                return true;
            }

            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                return new AtomRowTargetResolution { Status = TargetStatus.Ok, Targets = new List<UnitState>() };
            }
        }

        static bool TacticUtilityIsNewKind(string kind)
        {
            return string.Equals(kind, TacticUtilityKindResetDuty, StringComparison.Ordinal) || string.Equals(kind, TacticUtilityKindHandBuffCost, StringComparison.Ordinal);
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 1 · TacticUtility.ResetDuty（ca475 · 已注册封闭单位适配器目标 → 唯一原语 RuleCore.AddResetDuty）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticUtilityResetDutyHandler : AtomRowHandler
        {
            internal static readonly TacticUtilityResetDutyHandler Instance = new TacticUtilityResetDutyHandler();
            TacticUtilityResetDutyHandler() { }

            internal override string Kind { get { return TacticUtilityKindResetDuty; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 475) return AtomRowDecodeOutcome.NotMine;
                // ① 修饰：本帧只收无闸固定形（ca475 支只读 possibleTargets/priority/actingCard；概率/倍率/玩家归属不吃）。
                if (lg.playersAffected != 0) { why = "ca475 resetDuty playersAffected=" + lg.playersAffected + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.furtherMultiplier != 0) { why = "ca475 resetDuty furtherMultiplier=" + lg.furtherMultiplier + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "ca475 resetDuty chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "ca475 resetDuty checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "ca475 resetDuty multiplier 非缺席/any（动态数量不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                // ② 目标：必须是已注册封闭单位目标适配器提供的单位行（ResolveUnitTargets 唯一解算；ta30/ta10 clean… 均可组合）。
                string tw = LineAClosedUnitTargetWhy(row, dc.Target);
                if (tw != null) { why = "ca475 resetDuty 只收密封单位目标行（" + tw + "）"; return AtomRowDecodeOutcome.Rejected; }
                // ③ 同行兄弟载荷：原版 ca475 支（PlayAbility.c:1934-1959）只遍历 possibleTargets 调 AddResetDuty，不读 damage/heal/buff/handBuff/manaBuff/summon。
                //    只收「中性 或 既有封闭残形可严格解码」的休眠残块（只入闸/诊断，⛔ 不施加）。
                int dd = 0, dh = 0, dHand = 0, dMana = 0, dBuff = 0;
                string dw = AtomBuiltinDormantDamageWhy(lg.damage);
                if (dw != null) { why = "ca475 resetDuty 同行休眠 damage 不在封闭残形：" + dw; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthDamageNeutral(lg.damage)) dd = 1;
                string hw = AtomBuiltinDormantHealWhy(lg, out dh);
                if (hw != null) { why = "ca475 resetDuty 同行休眠 heal 不在封闭残形：" + hw; return AtomRowDecodeOutcome.Rejected; }
                string hbw = AtomBuiltinDormantHandBuffWhy(lg.handBuff);
                if (hbw != null) { why = "ca475 resetDuty 同行休眠 handBuff 不在封闭残形：" + hbw; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) dHand = 1;
                string mbw = AtomBuiltinDormantManaBuffWhy(lg.manaBuff);
                if (mbw != null) { why = "ca475 resetDuty 同行休眠 manaBuff 不在封闭残形：" + mbw; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) dMana = 1;
                if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff))
                {
                    int bt, tn, tv, dm, dr, da, dhp, dex;
                    string bw = AtomRowComposerDecodeDormantBuff(lg.buff, out bt, out tn, out tv, out dm, out dr, out da, out dhp, out dex);
                    if (bw != null) { why = "ca475 resetDuty 同行休眠 buff 不在封闭残形：" + bw; return AtomRowDecodeOutcome.Rejected; }
                    dBuff = bt;
                }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "ca475 resetDuty 同行休眠 summon 非中性（ca475 不读；本形不收）"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new TacticUtilityResetDutyPayload
                {
                    Priority = (int)ActionPriority.Instant, DormantBuff = dBuff, DormantDamage = dd, DormantHeal = dh, DormantHandBuff = dHand, DormantManaBuff = dMana,
                };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec.Step.Payload as TacticUtilityResetDutyPayload;
                var ctx = ec.Ctx; var targets = ec.Targets ?? new List<UnitState>(); string by = ec.By;
                if (p == null || ctx == null) return 0;
                int hits = 0;
                var priority = (ActionPriority)p.Priority;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    bool wasUsed = t.ActiveAbilityUsed;
                    // 唯一原语：RuleCore.AddResetDuty —— 原版 AddResetDuty 组 BattleAction(0x57) 入自动队列；ResolveResetDuty 才无条件清 +0x4c。
                    bool queued = AddResetDuty(ctx, t, priority);
                    if (queued) { _tacticUtilityResetHits++; hits++; }
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 ca475 resetDuty（" + (ec.Step.TargetShape ?? "?") + " · priority=Instant）⇒ 唯一原语 AddResetDuty " + (queued ? "已受理" : "受理失败") + "（原版组 BattleAction(0x57) 入队列；出队 ResolveResetDuty 无条件写 +0x4c=0 = ActiveAbilityUsed + UpdateFigures 表现刷新；wasUsed=" + (wasUsed ? 1 : 0) + "；不清 DutyUsed/Exhausted/AttacksThisTurn/SummonSickness）");
                }
                ctx.Log(by + "：ca475 resetDuty（TacticUtility.ResetDuty · 同行休眠残键只入闸/诊断、⛔不施加[dormantBuff=" + p.DormantBuff + " damage=" + p.DormantDamage + " heal=" + p.DormantHeal + " handBuff=" + p.DormantHandBuff + " manaBuff=" + p.DormantManaBuff + "]）⇒ 目标 " + targets.Count + " 个 · 入队 " + hits + "；计数[" + TacticUtilityCountersText() + "]");
                return hits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  行原子 2 · TacticUtility.HandBuffCost（ca50 buffHand · 固定减费手牌效果 → 唯一原语 RunHandBuffRowOfEnchantment）
        //    原版 AbilityLogic__PlayAbility.c:1377-1454（iVar8==0x32）：只读 logic.handBuff(+0x60) → GetNewInstanceOfThisEffect →
        //    写 cardEffect 的来源/未用字段 → handBuff.playersAffected∈{0,10,20} 时 BattleManager__AddHandEffect(owner, handEffect…)。
        //    同行 damage/heal/buff/summon/manaBuff 一概不读 ⇒ 只收封闭残形；缓存在手牌侧的实际贴付/次数/新进手牌补挂全在既有 B115_W20 原语里。
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticUtilityHandBuffCostHandler : AtomRowHandler
        {
            internal static readonly TacticUtilityHandBuffCostHandler Instance = new TacticUtilityHandBuffCostHandler();
            TacticUtilityHandBuffCostHandler() { }

            internal override string Kind { get { return TacticUtilityKindHandBuffCost; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Other; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null) return AtomRowDecodeOutcome.NotMine;
                if (lg.chosenAbility != 50) return AtomRowDecodeOutcome.NotMine;
                // ① 修饰：只收无闸固定形（ca50 不读 lg.playersAffected / multiplier / fm / chance / checkIfCasterInPlay）。
                if (lg.playersAffected != 0) { why = "ca50 buffHand playersAffected=" + lg.playersAffected + "≠0（ca50 读 handBuff.playersAffected，不读逻辑级）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.furtherMultiplier != 0) { why = "ca50 buffHand furtherMultiplier=" + lg.furtherMultiplier + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "ca50 buffHand chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "ca50 buffHand checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "ca50 buffHand multiplier 非缺席/any"; return AtomRowDecodeOutcome.Rejected; }
                // ② 目标：ca50 收件人是手牌（handBuff.targetCriteria），不读逻辑级 targetCriteria；本形只收严格缺席/中性。
                if (!AtomRowComposerCriteriaStrictNeutral(lg.targetCriteria)) { why = "ca50 buffHand 逻辑级 targetCriteria 非严格中性（ca50 不读它，只收缺席形）"; return AtomRowDecodeOutcome.Rejected; }
                // ③ 同行兄弟载荷（休眠残键）：damage/heal/buff/handBuff 逻辑级/ manaBuff 只收中性；summon 只收「固定模板列表 + summonAllTargets」残形（只入闸，⛔ 不召唤）。
                if (!PilotTruthDamageNeutral(lg.damage)) { why = "ca50 buffHand 同行 damage 非中性（不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal)) { why = "ca50 buffHand 同行 heal 非中性（不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.buff != null && !PilotTruthBuffNeutral(lg.buff)) { why = "ca50 buffHand 同行 logic.buff 非中性（ca50 不读 buffEffect；不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "ca50 buffHand 同行 manaBuff 非中性（不归本形）"; return AtomRowDecodeOutcome.Rejected; }
                int dormantSummon = 0;
                if (!PilotTruthSummonNeutral(lg.summon))
                {
                    var sm = lg.summon;
                    if (sm.unitsToSummon == null || sm.unitsToSummon.Length == 0) { why = "ca50 buffHand 同行休眠 summon 无模板列表（不在封闭残形）"; return AtomRowDecodeOutcome.Rejected; }
                    if (sm.summonAllTargets == 0) { why = "ca50 buffHand 同行休眠 summon.summonAllTargets=0（只收 summonAllTargets=1 的封闭残形）"; return AtomRowDecodeOutcome.Rejected; }
                    if (sm.isForEnemy != 0 || sm.createAtPos != 0 || sm.moveToPos != 0 || sm.summonAllTargets != 1 || sm.chooseCardInPlay != 0 || sm.keepEffects != 0 || sm.shouldRemoveFromCemetery != 0)
                    { why = "ca50 buffHand 同行休眠 summon 夹带其它旗标（不在封闭残形）"; return AtomRowDecodeOutcome.Rejected; }
                    dormantSummon = sm.unitsToSummon.Length;
                }
                // ④ 活性载荷 handBuff（HandEffect）：cardEffect = buffType2 changeCost 固定负值；playersAffected∈{0,10,20}；limitedUses/numberOfUses∈{0,1}。
                var h = lg.handBuff;
                if (h == null) { why = "ca50 buffHand handBuff 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (h.playersAffected != 0 && h.playersAffected != 10 && h.playersAffected != 20) { why = "ca50 buffHand handBuff.playersAffected=" + h.playersAffected + "∉{0,10,20}"; return AtomRowDecodeOutcome.Rejected; }
                if (h.limitedUses != 0 && h.limitedUses != 1) { why = "ca50 buffHand handBuff.limitedUses=" + h.limitedUses + "∉{0,1}"; return AtomRowDecodeOutcome.Rejected; }
                if (h.numberOfUses != 0 && h.numberOfUses != 1) { why = "ca50 buffHand handBuff.numberOfUses=" + h.numberOfUses + "∉{0,1}"; return AtomRowDecodeOutcome.Rejected; }
                var ce = h.cardEffect;
                if (ce == null) { why = "ca50 buffHand handBuff.cardEffect 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.buffType != 2) { why = "ca50 buffHand cardEffect.buffType=" + ce.buffType + "≠2(changeCost)（手牌侧只建模了 changeCost）"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.costChange >= 0) { why = "ca50 buffHand cardEffect.costChange=" + ce.costChange + "≥0（本形只收减费）"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.costValueOptions != 0 || ce.randomValueChange != 0) { why = "ca50 buffHand cardEffect 动态取值/随机值≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.untilEndOfTurn != 0) { why = "ca50 buffHand cardEffect.untilEndOfTurn=" + ce.untilEndOfTurn + "≠0（本形只收永久手牌减费；限时档由既有 v18/旧主路处理）"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.untilPlayerTurnStart != 0 || ce.untilEnemyTurnStart != 0 || ce.untilFollowingPlayerTurnStart != 0 || ce.untilNextAttack != 0) { why = "ca50 buffHand cardEffect 夹带其它 until* 旗标"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.trait != 0 || ce.traitValue != 0 || ce.newRace != 0 || ce.markOfChaosType != 0 || ce.daemonHostType != 0 || ce.mutationType != 0) { why = "ca50 buffHand cardEffect 夹带非 changeCost 载荷格"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.meleeAttackChange != 0 || ce.meleeAttackValueOptions != 0 || ce.rangeAttackChange != 0 || ce.rangeAttackValueOptions != 0 || ce.armourChange != 0 || ce.armourValueOptions != 0 || ce.healthChange != 0 || ce.healthValueOptions != 0) { why = "ca50 buffHand cardEffect 夹带属性增量"; return AtomRowDecodeOutcome.Rejected; }
                if (ce.permanentBuff != 0 || ce.doNotStack != 0 || ce.extrinsic != 0 || ce.extrinsicVariable != 0 || ce.triggerEnchantAnim != 0) { why = "ca50 buffHand cardEffect 夹带 permanent/doNotStack/extrinsic/表现旗标"; return AtomRowDecodeOutcome.Rejected; }
                if (!string.IsNullOrEmpty(ce.effectName) || !string.IsNullOrEmpty(ce.effectText) || (ce.enchantment != null && (ce.enchantment.m_FileID != 0 || ce.enchantment.m_PathID != 0))) { why = "ca50 buffHand cardEffect 夹带文本/附魔引用"; return AtomRowDecodeOutcome.Rejected; }
                var c = h.targetCriteria;
                if (c == null) { why = "ca50 buffHand handBuff.targetCriteria 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (c.targetsAffected != 50) { why = "ca50 buffHand handBuff.targetCriteria.targetsAffected=" + c.targetsAffected + "≠50(inHandFiltered)"; return AtomRowDecodeOutcome.Rejected; }
                if (c.friendlyUnits != 1 || c.enemyUnits != 0) { why = "ca50 buffHand handBuff.targetCriteria 只收 friendlyUnits=1 enemyUnits=0（实际 " + c.friendlyUnits + "/" + c.enemyUnits + "）"; return AtomRowDecodeOutcome.Rejected; }
                if (c.includeHero != 0 || c.includeMinions != 1 || c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) { why = "ca50 buffHand handBuff.targetCriteria 只收 includeMinions=1 其余卡种/自身旗标 0"; return AtomRowDecodeOutcome.Rejected; }
                if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0 || c.excludeRace != 0 || c.excludeTrait != 0 || c.excludeCondition != 0) { why = "ca50 buffHand handBuff.targetCriteria 夹带排除旗标"; return AtomRowDecodeOutcome.Rejected; }
                if (c.chosenArmy != 0 || c.armyFilter != 0 || c.traitsFilter != 0 || c.conditionsFilter != 0) { why = "ca50 buffHand handBuff.targetCriteria 夹带阵营/特性/条件筛选（只收 keywordFilter 封闭档）"; return AtomRowDecodeOutcome.Rejected; }
                if (c.keywordFilter != 0 && c.keywordFilter != 5 && c.keywordFilter != 10) { why = "ca50 buffHand handBuff.targetCriteria.keywordFilter=" + c.keywordFilter + "∉{0,5 Infantry,10 Vehicle}"; return AtomRowDecodeOutcome.Rejected; }
                if (c.maxTargets != 0 || c.targetSelectMethod != 0 || c.selectFromChooseResolution != 0) { why = "ca50 buffHand handBuff.targetCriteria 夹带裁剪/选择集格"; return AtomRowDecodeOutcome.Rejected; }
                if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) { why = "ca50 buffHand handBuff.targetCriteria 夹带数值/稀有度筛选"; return AtomRowDecodeOutcome.Rejected; }
                if (c.spellType != 0 || c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) { why = "ca50 buffHand handBuff.targetCriteria 夹带 spellType/棋盘标量"; return AtomRowDecodeOutcome.Rejected; }
                if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) { why = "ca50 buffHand handBuff.targetCriteria 夹带白名单/排除附魔表"; return AtomRowDecodeOutcome.Rejected; }
                if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) { why = "ca50 buffHand handBuff.targetCriteria 夹带 countCriteria"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new TacticUtilityHandBuffCostPayload
                {
                    CostChange = ce.costChange, HandPlayersAffected = h.playersAffected, LimitedUses = h.limitedUses, NumberOfUses = h.numberOfUses, UntilEndOfTurn = ce.untilEndOfTurn,
                    Ta = c.targetsAffected, HandFriendlyUnits = c.friendlyUnits, HandEnemyUnits = c.enemyUnits, HandIncludeMinions = c.includeMinions, HandIncludeSpells = c.includeSpells,
                    HandKeywordFilter = c.keywordFilter, HandMaxTargets = c.maxTargets, DormantSummonCount = dormantSummon,
                };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override string RuntimeProjectionWhy(AtomRowProjectionContext pc)
            {
                if (pc == null || pc.Card == null || pc.Truth == null) return "runtime abilityHeal 核对上下文为空";
                return AtomBuiltinRuntimeRowHealColumnWhy(pc.Card, pc.Truth, pc.AbilityIndex, pc.LogicIndex);
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec.Step.Payload as TacticUtilityHandBuffCostPayload;
                var ctx = ec.Ctx; string by = ec.By;
                if (p == null || ctx == null || ec.Card == null) return 0;
                // 唯一已验 ca50 原语（B115_W20）：读运行期 abilityBuffs 里该 (ab,lg) 的 handBuff 行（编译期投影已逐格 == truth）→ AttachHandAbilityBuff。
                var spec = new CardDef.TriggerAbilityIndexSpec
                {
                    Ab = ec.Step.AbilityIndex, Lg = ec.Step.LogicIndex, Trigger = 0, TriggerValue = 0, Ca = 50,
                    Ta = 0, Pa = 0, Fm = 0, Mult = 0,
                };
                int applied = RunHandBuffRowOfEnchantment(ctx, ec.Owner, null, ec.Card, spec, by);
                _tacticUtilityHandBuffHits += applied;
                ctx.Log(by + "：ca50 buffHand（TacticUtility.HandBuffCost · cardEffect buffType=2 changeCost=" + p.CostChange + " 固定 · untilEndOfTurn=" + p.UntilEndOfTurn + "（永久手牌减费）· playersAffected=" + p.HandPlayersAffected + " · limitedUses/numberOfUses=" + p.LimitedUses + "/" + p.NumberOfUses
                    + " · targetCriteria ta50 friendly minions keywordFilter=" + p.HandKeywordFilter + " · 同行休眠 summon 残键 " + p.DormantSummonCount + " 个只入闸/⛔不召唤）⇒ 唯一原语 RunHandBuffRowOfEnchantment（B115_W20）落到手牌 " + applied + " 张；施放方 seat=" + ec.Owner + "；计数[" + TacticUtilityCountersText() + "]");
                return applied;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_utility_bulk（Order=100；晚于内置 0 / reanimate 40 / summon_variant 44）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class TacticUtilityBulkTrigger0Frame : AtomRowEntryFrame
        {
            internal static readonly TacticUtilityBulkTrigger0Frame Instance = new TacticUtilityBulkTrigger0Frame();
            TacticUtilityBulkTrigger0Frame() { }

            internal override string FrameKey { get { return TacticUtilityBulkFrameKey; } }
            internal override int Order { get { return 100; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }

            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id); }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (tc.cardType != 20) { why = "cardType=" + tc.cardType + "≠20(Tactic)"; return false; }
                if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) { why = "hasActiveAbility/hasAlternativeAbility 非零"; return false; }
                if (tc.keyword != 0) { why = "keyword=" + tc.keyword + "≠0"; return false; }
                if (tc.targeted != 0 && tc.targeted != 1) { why = "targeted=" + tc.targeted + "∉{0,1}"; return false; }
                if (tc.cardTraits != null && tc.cardTraits.Length != 0) { why = "卡级 cardTraits 非空（静态特性层不归本帧）"; return false; }
                var abils = tc.abilities;
                if (abils == null || abils.Length != 1 || abils[0] == null) { why = "整卡 abilities 不是恰 1 条"; return false; }
                var ab = abils[0];
                if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                { why = "ability 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 trigger0）"; return false; }
                var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
                if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                { why = "ability 级 acting/target/board/multiCount criteria 闸非缺席" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code); return false; }
                var lgs = ab.logic;
                if (lgs == null || lgs.Length < 1) { why = "logic 行数为空"; return false; }
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps;
                if (!AtomComposerDecodeRowList(card, tc, 0, cid, display, out steps, out why) || steps == null) return false;
                if (steps.Count != lgs.Length) { why = "内部 steps 数≠truth 行数"; return false; }
                bool anyOwn = false;
                for (int i = 0; i < steps.Count; i++)
                {
                    var st = steps[i];
                    if (st == null || st.Handler == null) { why = "step" + i + " 未绑定原子 handler"; return false; }
                    if (TacticUtilityIsNewKind(st.Kind)) anyOwn = true;
                }
                if (!anyOwn) { why = "整卡无 TacticUtility.* 行（不抢既有内置/线 A/线 B/线 C 原子）"; return false; }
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

            /// <summary>运行期 unitConditions 的只读 AI 评分元数据（本帧口径；同 LineC_PaidTactics 先例）：内置放行 ab=-3 role="targetscore"；本帧另放行 ab=-3 role="nontarget"（卡级 nonTargetScoringCriteria 的投影）。</summary>
            static bool TacticUtilityIsScoringMetadata(CardDef.ConditionSpec c)
            {
                if (c == null) return false;
                if (AtomRowComposerIsScoringMetadata(c)) return true;
                return c.Ability == -3 && string.Equals(c.Role, "nontarget", StringComparison.Ordinal);
            }

            /// <summary>运行期投影（只读审计；口径 = 内置 trigger0_tactic.RuntimeProjectionWhy，仅 ⑦ 的 AI 评分元数据多放行 role="nontarget"）。
            /// 不符 ⇒ 本帧独立 DriftRejects++（去重）并返回原因 ⇒ 内核 NoteDrift + 整卡 false 零计数零执行。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = TacticUtilityRuntimeProjectionCore(card, tc, plan);
                if (why != null) TacticUtilityNoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            static string TacticUtilityRuntimeProjectionCore(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                if (card == null || tc == null || tc.abilities == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
                var steps = plan.Steps;
                if (tc.abilities.Length == 0 || tc.abilities[0] == null || tc.abilities[0].logic == null) return "内部 truth/steps 为空";
                if (steps.Count != tc.abilities[0].logic.Length) return "内部 steps 数≠truth 行数";
                // ① 卡级：卡种 / 目标旗 / 静态 trait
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
                // ③ TriggerAbilityRowsOf(0) = truth 全部 trigger0 行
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
                // ④ 36 格逐行 + damage/heal/mana/summon 逐行（含 truth 之外不得多出行）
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
                        var lgD = tc.abilities[ai].logic[li];
                        string cw = AtomCodex145RuntimeCriteriaWhy(cs, lgD.targetCriteria, ai, li);
                        if (cw != null) return cw;
                        var rd = card.AbilityDamageAt(ai, li);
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
                        // summon 投影：非 TacticUtility 行沿用既有严格审计；ca50 HandBuffCost 行的同行休眠 summon 残形由本帧按「truth ⇔ 运行期逐格（ids/all）一致」只读核对。
                        if (st.Handler == TacticUtilityHandBuffCostHandler.Instance && !PilotTruthSummonNeutral(lgD.summon))
                        {
                            string sw0 = TacticUtilityDormantSummonProjectionWhy(card.AbilitySummonAt(ai, li), lgD.summon, ai, li);
                            if (sw0 != null) return sw0;
                        }
                        else
                        {
                            string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), lgD.summon, ai, li);
                            if (sw != null) return "v23 " + sw;
                        }
                    }
                }
                // ⑤ abilityBuffs：内置 AddStats handler 的整卡钩统一审计 truth 非中性 buff/handBuff 的运行期旁表镜像
                string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
                if (bw != null) return bw;
                // ⑦ 闸列 / 条件：评分元数据（targetscore / nontarget）只读放行；role=target 条件行与 truth 双向逐行核对；其余一律漂移。
                if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0 || card.AbilityActingCriteriaAt(0) != null) return "runtime abilityActingCriteria 非空/未知";
                if (!card.AbilityLevelCriteriaVersioned || card.AbilityLevelCriteriaRowCount != 0 || card.AbilityLevelCriteriaAt(0) != null) return "runtime abilityLevelCriteria 非空/未知";
                if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
                var targetCondRows = new List<CardDef.ConditionSpec>();
                for (int i = 0; i < card.Conditions.Count; i++)
                {
                    var cnd = card.Conditions[i];
                    if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                    if (TacticUtilityIsScoringMetadata(cnd)) continue;
                    if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                    return "runtime unitConditions[" + i + "] 非评分元数据行（ability=" + cnd.Ability + " logic=" + cnd.Logic + " role=" + (cnd.Role ?? "null") + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
                }
                string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc, targetCondRows);
                if (tcw != null) return tcw;
                return null;
            }

            /// <summary>ca50 行同行休眠 summon 残形的只读投影核对：truth.unitsToSummon 列表（原序）⇔ 运行期 abilitySummon.ids；all ⇔ truth.summonAllTargets。
            /// 只核镜像，⛔ 不召唤（ca50 支不读 summon）。返回 null=吻合。</summary>
            static string TacticUtilityDormantSummonProjectionWhy(CardDef.AbilitySummonSpec rt, CardAbilitiesTruth.SummonDto sm, int ai, int li)
            {
                if (sm == null) return "truth summon 缺席";
                if (rt == null) return "runtime abilitySummon(" + ai + "," + li + ") 缺投影行（truth 同行休眠 summon 残形）";
                if (rt.Ab != ai || rt.Lg != li) return "runtime abilitySummon(" + ai + "," + li + ") Ab/Lg=" + rt.Ab + "/" + rt.Lg + " 不符";
                var ids = rt.UnitsToSummon ?? new string[0];
                var tids = sm.unitsToSummon ?? new string[0];
                if (ids.Length != tids.Length) return "runtime abilitySummon(" + ai + "," + li + ").unitsToSummon 数=" + ids.Length + "≠truth " + tids.Length;
                for (int k = 0; k < tids.Length; k++) if (!string.Equals(ids[k] ?? "", tids[k] ?? "", StringComparison.Ordinal)) return "runtime abilitySummon(" + ai + "," + li + ").unitsToSummon[" + k + "]=" + (ids[k] ?? "null") + "≠truth " + (tids[k] ?? "null");
                if (rt.SummonAllTargets != sm.summonAllTargets) return "runtime abilitySummon(" + ai + "," + li + ").summonAllTargets=" + rt.SummonAllTargets + "≠truth " + sm.summonAllTargets;
                if (rt.IsForEnemy != sm.isForEnemy || rt.CreateAtPos != sm.createAtPos || rt.MoveToPos != sm.moveToPos || rt.ChooseCardInPlay != sm.chooseCardInPlay || rt.KeepEffects != sm.keepEffects || rt.ShouldRemoveFromCemetery != sm.shouldRemoveFromCemetery)
                    return "runtime abilitySummon(" + ai + "," + li + ") 旗标与 truth 投影不一致（enemy/cap/mv/choose/keep/cem）";
                return null;
            }

            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log("原子引擎[" + TacticUtilityBulkFrameKey + "]·" + plan.CardId + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）");
                    return false;
                }
                return true;
            }

            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                _tacticUtilityRuns++;
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = TacticUtilityLogRoot + "·" + plan.CardId;
                string castToken = "atomtub:" + plan.CardId + "#" + (++_tacticUtilityCastSeq);
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    _tacticUtilitySteps++;
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    totalHits += st.Handler.ExecuteRow(ec);
                }
                fired = totalHits;
                _tacticUtilityHits += totalHits;
                if (totalHits == 0) _tacticUtilityDeclined++;
                ctx.Log(byRoot + "·tactic：" + TacticUtilityBulkFrameKey + " 普通战术 trigger0 实用原子结算完成 " + n + " 步（按 truth 行序逐行调用既有唯一原语；fired=" + fired + "）；计数[" + TacticUtilityCountersText() + "]");
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  ForTest（仅供断言/诊断；与生产共用同一帧/解码/投影/调度/原语，⛔ 生产侧别调）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        public sealed class TacticUtilityBulkSnapshot
        {
            public string CardId, Name, FrameKey;
            public int RowCount, CardType, Keyword, Targeted, MaxTargets;
            public string[] Kind, TargetShape, RowLogicCanons;
            public int[] Ca, Ta, Priority, CostChange, HandPlayersAffected, LimitedUses, NumberOfUses, DormantBuff, DormantSummonCount;
        }

        static TacticUtilityBulkSnapshot TacticUtilityBulkSnapshotOf(AtomRowComposerPlan p)
        {
            var tc = p.Truth; int n = p.Steps.Count;
            var s = new TacticUtilityBulkSnapshot
            {
                CardId = p.CardId, Name = p.Name, FrameKey = p.FrameKey, RowCount = n, CardType = tc.cardType, Keyword = tc.keyword, Targeted = tc.targeted, MaxTargets = tc.maxTargets,
                Kind = new string[n], TargetShape = new string[n], RowLogicCanons = new string[n], Ca = new int[n], Ta = new int[n], Priority = new int[n], CostChange = new int[n],
                HandPlayersAffected = new int[n], LimitedUses = new int[n], NumberOfUses = new int[n], DormantBuff = new int[n], DormantSummonCount = new int[n],
            };
            for (int i = 0; i < n; i++)
            {
                var st = p.Steps[i];
                s.Kind[i] = st.Kind; s.TargetShape[i] = st.TargetShape ?? ""; s.RowLogicCanons[i] = GtCanonLogic(st.Logic) ?? ""; s.Ca[i] = st.Ca; s.Ta[i] = st.Target != null ? st.Target.Ta : -1;
                var rp = st.Payload as TacticUtilityResetDutyPayload;
                if (rp != null) { s.Priority[i] = rp.Priority; s.DormantBuff[i] = rp.DormantBuff; }
                var hp = st.Payload as TacticUtilityHandBuffCostPayload;
                if (hp != null) { s.CostChange[i] = hp.CostChange; s.HandPlayersAffected[i] = hp.HandPlayersAffected; s.LimitedUses[i] = hp.LimitedUses; s.NumberOfUses[i] = hp.NumberOfUses; s.DormantSummonCount[i] = hp.DormantSummonCount; }
            }
            return s;
        }

        static CardDef TacticUtilitySynthCard(CardAbilitiesTruth.CardDto tc)
        {
            string id = string.IsNullOrEmpty(tc.id) ? "B560_SYNTH" : tc.id;
            string name = string.IsNullOrEmpty(tc.name) ? id : tc.name;
            return new CardDef(id, name, "tactic", "", "common", "Test", 0, 0, 0, 0);
        }

        /// <summary>ForTest 纯 truth 解码：与生产 TryDecodeTruth 同一实现（占位 CardDef 只承载 id/name）。返回 null=NotMine/Rejected（why 为原因），零计数。</summary>
        public static TacticUtilityBulkSnapshot TacticUtilityBulkDecodeSnapshotForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            if (tc == null) { why = "truth 为空"; return null; }
            var placeholder = TacticUtilitySynthCard(tc);
            AtomComposerEnsureKernel();
            AtomRowComposerPlan plan;
            if (!TacticUtilityBulkTrigger0Frame.Instance.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null) return null;
            return TacticUtilityBulkSnapshotOf(plan);
        }

        /// <summary>ForTest：以给定 truth DTO 驱动同一帧真实执行体（TryDecodeTruth → PreExecutionGuard → PreResolveTargets → TryPayGate → Dispatch；同一 handler/原语/计数）。不查 truth 文件、不绕过形状闸。</summary>
        public static bool TacticUtilityBulkTryExecuteForTest(BattleContext ctx, int owner, CardDef card, CardAbilitiesTruth.CardDto tc, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || tc == null || owner < 0 || owner > 1) return false;
            AtomComposerEnsureKernel();
            var frame = TacticUtilityBulkTrigger0Frame.Instance;
            AtomRowComposerPlan plan; string why;
            if (!frame.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return false;
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            string deny;
            if (!frame.TryPayGate(req, plan, out deny)) return false;
            return frame.Dispatch(req, plan, resolved, out fired);
        }

        /// <summary>ForTest：对给定 truth DTO 解出 plan 后调用与生产同一 RuntimeProjectionWhy（含本帧独立 Drift 记账）。返回 null=吻合；planWhy 非空=truth 不属本帧。</summary>
        public static string TacticUtilityBulkRuntimeProbeForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var frame = TacticUtilityBulkTrigger0Frame.Instance;
            AtomRowComposerPlan plan;
            if (!frame.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return frame.RuntimeProjectionWhy(card, tc, plan);
        }
    }
}
