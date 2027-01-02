// StructuredAbility_AtomComposer_ActiveAbility.cs — 会话516 · 原子引擎提速波 · 主动/替代能力通用轨首竖切（V1）
//
// ── 这是什么 ──────────────────────────────────────────────────────────────────────────────────────────────
//   `ActiveAbilityFrame : AtomRowEntryFrame`（FrameKey = trigger400_active_duty_fixed_stun，TriggerKind = 400
//   ThisUnitAbilityUsed 伪时机，Order = 130，ParticipatesInTacticBodyCompile = false）+ 两个 active-safe 薄原子
//   `Active.FixedDamage`（ca10 固定正整数 Normal → 唯一原语 Hurt，actingCard = 施放者本体）与 `Active.Stun`
//   （ca130 → 唯一原语 CtlStunOne；同行 damage 是休眠残键，只入闸/投影、绝不施加）+ 一个仅本帧使用的封闭目标适配器
//   `active_ta30_chosen_duty_closed`（ta30 原版直返 targetCard；顺带承载 AM66 两行 ta30 上不参与筛选的旗标）。
//
//   整卡封闭形状（不认卡号、无逐卡事实表；V1 仅 duty 固定伤/晕两行簇）：
//     hasActiveAbility=1 · hasAlternativeAbility=0 · cardType∈{0 unit,10 hero} · cardTraits 含 duty(1220) 且不含
//     oath(1275)/ferocity(1265)/agenda(1235)/pray(1185)
//     activeAbility: manaCost=psychicCost=plasmaCost=0 · targeted=1 · needsLoading=0 ·
//                    targetCriteria = {ta10, enemyUnits=1, includeHero=1, includeMinions=1, includeRemnants=1}（其余全 0）
//     logic 恰 2 行且行序固定：
//       row0 ca10 doDamage：playersAffected=0 · furtherMultiplier∈{0,1} · chance=0 · checkIfCasterInPlay=0 · multiplier 中性 ·
//             damage 固定正整数 Normal（min==max>0 · damageType=0 · valueOptions=0）· 兄弟 heal/buff/handBuff/manaBuff/summon 全中性 ·
//             targetCriteria ∈ {纯 ta30} ∪ {ta30, enemyUnits=1, includeHero=1, includeMinions=1}
//       row1 ca130 Stun：playersAffected=0 · furtherMultiplier∈{0,1} · chance=0 · checkIfCasterInPlay=0 · multiplier 中性 ·
//             damage = 封闭休眠残形（固定正整数 Normal，只入闸/投影，不施加）· 兄弟 heal/buff/handBuff/manaBuff/summon 全中性 ·
//             targetCriteria ∈ {纯 ta30} ∪ {ta30, enemyUnits=1, includeHero=1, includeMinions=1} ∪ {ta90, enemyUnits=1, includeMinions=1}
//   现池（cards_engine 1142 张）自然认领 = AM68 Tempestus Scion（unit，2 行 fm=0；row1 ta90 仅敌方部队）与
//   AM66 Hektor Thenmann / Tempestor Prime（hero，2 行 fm=1；row1 ta30 点定者）——2 卡 4 行。truth 里同形的隐藏变体
//   66486b3f… 不在运行期卡池，无 CardDef、不可达，不另立事实表。
//
// ── 原版证据（第一权威 d:/2/tools/decomp_full/；会话516 实读）─────────────────────────────────────────────────
//   · 入口闸：CardScript__ResolveActiveAbilityPlayed.c:23-27 `hasActiveAbility(+0x220)==0 ⇒ LogWarning + return`；
//     :29-30 `+0x50++` / `+0x4c=1`（任何 active 发动都置）；:31-43 带 duty/ferocity/oath 重算 currentAttackType；
//     :46-… 走 RawCardScript.ResolveActiveAbility / 可用装填分支。duty 闸：BattleManager__CanUseActiveAbility.c:92-97
//     `HasCurrentTrait(duty) && usedActiveAbility(+0x4c) ⇒ 拒`（本局一次，不随回合清）。
//   · 选支与逐行：RawCardScript__ResolveActiveAbility.c:16-38 hasAlternativeAbility(=+0x2aa)==0 ⇒ 取 activeAbility(+0x260)；
//     :45-67 AbilityData.SetNewData(thisCard, cardPlayed, targetCard,…)；逐行 PlayAbility(logic[i], bm, data, 400, 0)
//     （trigger 400 = ThisUnitAbilityUsed 伪时机，行序 = activeAbilityLogic 原序）。
//   · ca10：AbilityLogic__PlayAbility.c:1461-1508 case 10/13：只读 logic.damageCriteria(+0x40) → GetValueFromCriteria 算一次值 →
//     DamageInfo(thisCard, value, type, …) → BattleManager.DealMultiDamage(… casterCard=thisCard …)；值选项 0 且 min==max 不掷骰。
//     本帧同旧 ActiveDamage/B02 口径：唯一原语 Hurt(amount=min, actingCard=施放者本体, deathType=DeathTypeOfSource(ctx,0), kind=Spell)。
//   · ca130：AbilityLogic__PlayAbility.c:642-657（iVar8==0x82）只遍历 possibleTargets 逐个 BattleManager.AddStun(…, thisCard=abilityData+0x10)；
//     不读 damage/buff/chance/multiplier；同行 damage{2,2,0,0} 是 SO 序列化残键（休眠，只入闸不施加）。
//     本帧唯一原语 CtlStunOne：含 IsUnit / IsUnitInPlay / unstunnable 免疫 / AddTraitSilently(100) 不叠层 / 重施加仍返真。
//   · 目标：AbilityLogic__GetTargets.c:192-206 ta30（0x1e）／ta220：param_5(targetCard)!=null ⇒ 直接入池并返回，不过任何筛选，
//     故 ta30 行上的 enemyUnits/includeHero/includeMinions 只是休眠旗标（AM66 两行即此形；纯 ta30 的 AM68 row0 同口径）。
//     :747-760 ta90（0x5a）：targetCard 先入单例池、不 return，落公共筛选 CheckIfMeetsCriteria(thisCard, candidate, targetCard, criteria)；
//     AM68 row1 {ta90, enemyUnits=1, includeMinions=1} ⇒ 仅敌方部队命中；敌方督军(includeHero=0)/残骸(includeRemnants=0) 被筛掉 ⇒ 空表。
//     根闸 BattleManager__IsValidActiveAbilityTarget / RawCardScript__IsValidActiveAbilityTarget：候选 InPlay、异侧 stealth/warded 等结构闸 +
//     ActiveAbility.targetCriteria 36 格 → 本帧复用唯一既有口 CanUseAbilityTarget(ctx,p,caster,seat,slot)（含 ActiveAbilityPickGate）。
//   · 动作经济：CardScript__UsedActiveAbility.c:23-33 非 oath ⇒ attacksThisTurn(+0x48)++·ActivateBloodThirst；duty ⇒ BroadcastUnitDuty；
//     ferocity/oath 分支不适用本帧（形状闸已排除三族）。duty 复位唯一口 BattleManager__ResolveResetDuty.c:1-14 无条件清 +0x4c
//     → 本帧入口复用既有 AddResetDuty/ResolveResetDuty；本帧自身不写任何新状态位（见下「经济归属」）。
//
// ── 接入方式（两条既有入口，单 owner；新帧只换「效果执行体」）────────────────────────────────────────────────────
//   ① 产品关键词路（AM68/AM66 真路由）：RuleCore.UseAlternativeCore(duty) → CanUseAlternative → [新]选靶改按 truth 根 criteria
//      ActiveAtomResolvePickForCard（可点敌方督军/随从/残骸，友方/空格/潜行/ward 拒）→ 原有动作经济/FireTriggerAt 脚手架不动
//      → FireTriggerAt 的 structuredPilotOwned OR 链 [新]含 ActiveAtomHandlesKeyword ⇒ FireTriggerDeferred 不再走旧 ResolveOps
//      → StructuredAbilityPilot.ExecuteStructuredPilotKeyword 最前 [新] TryExecuteActiveAtomKeyword → 本帧整卡 Dispatch。
//      旧文本 ops（EffectText 从 desc 解析出的 deal/stun）留在 FireTriggerAt 只作 EvtKind.Trigger 的原文/日志；绝不执行。
//   ② truth 原生 API：RuleCore.UseActiveAbility → CanUseActiveAbility [新] owned 卡按同一 resolver 校验 targetSlot
//      → UseActiveAbilityCore [新] 早分流 UseActiveAbilityCore_ActiveAtom（同序费用/经济/EvtKind.Ability/日志 → 本帧 Dispatch）。
//   经济归属：两路的外层入口在本帧 Dispatch 之前已按原版 ResolveActiveAbilityPlayed.c:29-30 置位（Exhausted/AttacksThisTurn/
//      LastAttackType/RecomputeAttackType/ActiveAbilityUsed/UsedActiveAbilityThisTurn；关键词路另有旧 EmitBloodThirst/DutyUsed）。
//      本帧 Dispatch 只结算行、不重写这些位（⛔ 两边都写），也不发第二份 EvtKind.Ability / 旧 DUTY 正文日志。
//   让路：旧 ActiveDamage 4 卡（单行 ca10）不满足本帧两行形状 ⇒ 仍由 structured_activedamage_wave1 独有；ca462 31 行、SW9、
//      其余 pray/agenda/oath/ferocity 与一切普通战术正文帧的认领面逐字不变（本帧不进战术正文编译）。
//   独立计数（不读写内核九计数 _atomRowComposer* / 旧 _atomKit / 旧 ActiveDamage 计数）：
//      attempts（进入 owned 执行编排次数）· execs（通过守卫/预解/付费后 Dispatch 次数）· steps（ExecuteRow 次数）·
//      hits（两原子 fired 之和：Hurt 对存活目标的调用数 + CtlStunOne 返回真次数）· declines（executed 但 hits==0）·
//      drift（运行期投影不符，同卡同因去重）。正常 2 卡执行 RNGΔ=0（v23 固定形两原子均不掷骰；ta90 单例池不触发裁剪）。
//   漂移：形状闸（ca/行数/行序/触发/根 criteria/目标形状/修饰/载荷形）纯读 truth，不符 ⇒ 静默 NotMine（零计数零 Drift）⇒ 旧路照常；
//      形状合但 CardDef 运行期投影（cards_engine activeAbilityLogic / activeAbilityTargets / activeAbilityPickCriteria）
//      与 truth 不一致 ⇒ 自有 Drift+1（去重）⇒ owns=false ⇒ 旧路照常（不半执行、不双跑）。
// =============================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ── 标识 ───────────────────────────────────────────────────────────────────────────────────────────
        internal const string ActiveAtomLane = "active_ability_atom";
        internal const string ActiveAtomFrameKey = "trigger400_active_duty_fixed_stun";
        internal const string ActiveAtomKindFixedDamage = "Active.FixedDamage";
        internal const string ActiveAtomKindStun = "Active.Stun";
        internal const string ActiveAtomShapeTa30Closed = "active_ta30_chosen_duty_closed";
        internal const string ActiveAtomLogRoot = "原子引擎[ActiveAbility]";
        internal const int ActiveAtomTrigger400 = 400;
        internal const int ActiveAtomTraitDuty = 1220;

        // ── 独立计数（⛔ 不读写 _atomRowComposer* 九计数 / 旧 _atomKit / 旧 ActiveDamage 计数）──────────────────────
        // M1-02：计数/令牌/去重全部落在内核台账通道（Id=AtomExecChannels.ActiveAbility；历史令牌前缀 atomact 由描述符声明）；旧名只是只读兼容投影。
        //   ⚠ 与旧行为一致：内核 ResetStructuredAtomRowComposerForTest 不归零本通道（描述符 Reset=null）；只有 ResetActiveAtomForTest 清本通道。
        static AtomExecChannel ActiveAtomLedger { get { return AtomExecLedger.Channel(AtomExecChannels.ActiveAbility); } }
        internal const string ActiveAtomExtraAttempts = "attempts";

        public static int ActiveAtomAttemptsForTest { get { return ActiveAtomLedger.Extra(ActiveAtomExtraAttempts); } }
        public static int ActiveAtomExecutionsForTest { get { return ActiveAtomLedger.Runs; } }
        public static int ActiveAtomStepsForTest { get { return ActiveAtomLedger.Steps; } }
        public static int ActiveAtomHitsForTest { get { return ActiveAtomLedger.Hits; } }
        public static int ActiveAtomDeclinesForTest { get { return ActiveAtomLedger.Declined; } }
        public static int ActiveAtomDriftRejectsForTest { get { return ActiveAtomLedger.Drift; } }
        public static string ActiveAtomFrameKeyForTest { get { return ActiveAtomFrameKey; } }
        public static void ResetActiveAtomForTest()
        {
            ActiveAtomLedger.Reset();
        }
        static string ActiveAtomCountersText()
        {
            var ch = ActiveAtomLedger;
            return "attempts=" + ch.Extra(ActiveAtomExtraAttempts) + " execs=" + ch.Runs + " steps=" + ch.Steps + " hits=" + ch.Hits
                + " declines=" + ch.Declined + " drift=" + ch.Drift;
        }
        /// <summary>运行期投影漂移：同卡同因只记一次（自有 Drift++），出声一次；整卡退出回落旧路，不半执行。</summary>
        static void ActiveAtomNoteDrift(string cardId, string why)
        {
            if (!ActiveAtomLedger.NoteDrift(cardId, why)) return;
            UnityEngine.Debug.LogWarning("[B572ACTDUTY] 原子引擎[" + ActiveAtomFrameKey + "] 「" + (cardId ?? "?") + "」运行期投影拒认（" + why
                + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 attempts/execs/steps、不掷随机、不改状态）。");
        }

        /// <summary>内核懒初始化 + 注册本帧（幂等）。仅由 AtomComposerEnsureKernel 末尾调用一次。</summary>
        internal static void RegisterRowComposerActiveAbility()
        {
            AtomComposerRegisterEntryFrame(ActiveAbilityFrame.Instance);   // FrameKey = trigger400_active_duty_fixed_stun, Order = 130
        }

        // ── 载荷 ───────────────────────────────────────────────────────────────────────────────────────────
        sealed class ActiveFixedDamagePayload : AtomRowPayload
        {
            internal int Amount;        // 固定正整数 Normal（truth min==max>0, type0, vo0）
        }

        sealed class ActiveStunPayload : AtomRowPayload
        {
            internal int Ca;            // 恒 130（只读诊断）
            internal int DormantDamageMin, DormantDamageMax;   // 同行休眠残键快照（只入闸/投影，⛔ 绝不施加）
        }

        // ── 封闭形状判定（纯读 truth criteria；无副作用、不筛候选、不掷骰）────────────────────────────────────
        /// <summary>truth criteria 逐格等于给定 6 格参数、其余 36 格/棋盘标量/引用表全中性。返回 true=封闭形命中。</summary>
        static bool ActiveAtomCriteriaExact(CardAbilitiesTruth.CriteriaDto c, int ta, int friendly, int enemy, int inclHero, int inclMinions, int inclRemnants)
        {
            if (!SadCriteriaMatches(c, ta, friendly, enemy, inclHero, inclMinions, inclRemnants)) return false;
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return false;
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return false;
            return true;
        }

        /// <summary>根闸封闭形：ta10 allFiltered · enemyUnits=1 · includeHero=1 · includeMinions=1 · includeRemnants=1（AM68/AM66 实读同形）。</summary>
        static bool ActiveAtomRootClosed(CardAbilitiesTruth.CriteriaDto c)
        {
            return ActiveAtomCriteriaExact(c, 10, 0, 1, 1, 1, 1);
        }

        /// <summary>logic 行 ta30 点定封闭形：纯 ta30（AM68 row0）或 ta30 + enemyUnits1/includeHero1/includeMinions1（AM66 两行；
        /// 原版 GetTargets ta30 直返 targetCard，这些旗标不参与筛选，只作封闭形状入闸）。</summary>
        static bool ActiveAtomTa30ClosedCriteria(CardAbilitiesTruth.CriteriaDto c)
        {
            return ActiveAtomCriteriaExact(c, 30, 0, 0, 0, 0, 0) || ActiveAtomCriteriaExact(c, 30, 0, 1, 1, 1, 0);
        }

        /// <summary>ca130 ta90 封闭形：ta90 + enemyUnits=1 + includeMinions=1（只敌方部队；不含督军/残骸）。由既有 LineB ta90 适配器
        /// 交唯一共享契约 ResolveUnitTargets + TargetCriteriaEval.Matches 解算。</summary>
        static bool ActiveAtomTa90ClosedCriteria(CardAbilitiesTruth.CriteriaDto c)
        {
            return ActiveAtomCriteriaExact(c, 90, 0, 1, 0, 1, 0);
        }

        static bool ActiveAtomHasTrait(CardAbilitiesTruth.CardDto tc, int traitId)
        {
            if (tc == null || tc.cardTraits == null) return false;
            for (int i = 0; i < tc.cardTraits.Length; i++)
                if (tc.cardTraits[i] != null && tc.cardTraits[i]._trait == traitId) return true;
            return false;
        }

        // ── 目标适配器（仅本帧私有使用，不进全局注册表 ⇒ 零战术正文认领面变化）──────────────────────────────────
        /// <summary>active 专属 ta30 点定适配器：TryClassify 只认 ActiveAtomTa30ClosedCriteria；Resolve 沿用
        /// AtomUnitTargetAdapterBase 默认 → 唯一共享契约 ResolveUnitTargets（ta30 直返 chosen / null ⇒ Empty，0 RNG）。</summary>
        internal sealed class ActiveTa30ClosedAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly ActiveTa30ClosedAdapter Instance = new ActiveTa30ClosedAdapter();
            ActiveTa30ClosedAdapter() { }

            internal override string Shape { get { return ActiveAtomShapeTa30Closed; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                if (!ActiveAtomTa30ClosedCriteria(c)) return false;
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  active-safe 原子 1 · Active.FixedDamage（ca10 固定正整数 Normal · ta30 点定 → 唯一原语 Hurt）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class ActiveFixedDamageHandler : AtomRowHandler
        {
            internal static readonly ActiveFixedDamageHandler Instance = new ActiveFixedDamageHandler();
            ActiveFixedDamageHandler() { }

            internal override string Kind { get { return ActiveAtomKindFixedDamage; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Damage; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                if (row == null || row.Logic == null) return AtomRowDecodeOutcome.NotMine;
                var lg = row.Logic;
                if (lg.chosenAbility != 10) return AtomRowDecodeOutcome.NotMine;
                if (dc == null || dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit)
                { why = "Active.FixedDamage 只收主动单位行"; return AtomRowDecodeOutcome.Rejected; }
                if (!ReferenceEquals(row.TargetAdapter, ActiveTa30ClosedAdapter.Instance) || !string.Equals(dc.Target.Shape, ActiveAtomShapeTa30Closed, StringComparison.Ordinal))
                { why = "Active.FixedDamage 只收 " + ActiveAtomShapeTa30Closed + "（实际 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                // ① 修饰：原版 ca10 只读 damageCriteria；fm∈{0,1} 均恒等（0=不乘；1=×1），其余档/概率/宫主在场一律拒。
                if (lg.playersAffected != 0) { why = "Active.FixedDamage playersAffected=" + lg.playersAffected + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (row.Modifiers.FurtherMultiplier != 0 && row.Modifiers.FurtherMultiplier != 1) { why = "Active.FixedDamage furtherMultiplier=" + row.Modifiers.FurtherMultiplier + "∉{0,1}"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "Active.FixedDamage chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "Active.FixedDamage checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "Active.FixedDamage multiplier 非缺席（动态数量/重复不在 V1）"; return AtomRowDecodeOutcome.Rejected; }
                // ② 本体 damageCriteria：固定正整数 Normal、vo0（不掷骰）。
                var d = lg.damage;
                if (d == null) { why = "Active.FixedDamage ca10 damage 缺席"; return AtomRowDecodeOutcome.Rejected; }
                if (d.valueOptions != 0) { why = "Active.FixedDamage valueOptions=" + d.valueOptions + "≠0（随机/动态取值不在 V1）"; return AtomRowDecodeOutcome.Rejected; }
                if (d.damageType != 0) { why = "Active.FixedDamage damageType=" + d.damageType + "≠0(Normal)"; return AtomRowDecodeOutcome.Rejected; }
                if (d.minDamage <= 0 || d.maxDamage <= 0 || d.minDamage != d.maxDamage) { why = "Active.FixedDamage damage{" + d.minDamage + ".." + d.maxDamage + "} 非固定正整数"; return AtomRowDecodeOutcome.Rejected; }
                // ③ 兄弟载荷：原版 ca10 不读它们；只收全中性残形。
                if (!PilotTruthHealNeutral(lg.heal)) { why = "Active.FixedDamage 兄弟 heal 非中性（ca10 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthBuffNeutral(lg.buff)) { why = "Active.FixedDamage 兄弟 buff 非中性（ca10 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "Active.FixedDamage 兄弟 handBuff 非中性（ca10 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "Active.FixedDamage 兄弟 manaBuff 非中性（ca10 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "Active.FixedDamage 兄弟 summon 非中性（ca10 不读）"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new ActiveFixedDamagePayload { Amount = d.minDamage };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as ActiveFixedDamagePayload : null;
                if (p == null || ec.Ctx == null || ec.Targets == null || ec.Carrier == null) return 0;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By; var carrier = ec.Carrier;
                int stepHits = 0; int deadSkipped = 0;
                int deathType = DeathTypeOfSource(ctx, 0);
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    if (!t.IsAlive)
                    {
                        deadSkipped++;
                        ctx.Log(by + "：「" + (t.Name ?? "?") + "」 " + ActiveAtomKindFixedDamage + " 固定 " + p.Amount + " 点 Normal ⇒ 目标已死/已离场，跳过 Hurt（不计命中）");
                        continue;
                    }
                    int hp0 = t.Health, mhp0 = t.MaxHealth; bool wasRemnant = t.IsRemnant;
                    // 唯一伤害口：与旧 ActiveDamage/B02 同参同口；actingCard = 施放者本体（原版 DealMultiDamage casterCard = thisCard）。
                    Hurt(ctx, t, p.Amount, by + "·伤害", actingCard: carrier, deathType: deathType, kind: DamageKind.Spell);
                    stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 " + ActiveAtomKindFixedDamage + " 固定 " + p.Amount + " 点 Normal（主动能力帧 · ta30 点定目标 · vo0/type0 不掷骰"
                        + (wasRemnant ? " · 残骸" : "") + "；fm=" + (ec.Step.Modifiers != null ? ec.Step.Modifiers.FurtherMultiplier : 0) + " 恒等）⇒ 唯一原语 Hurt(amount=" + p.Amount + ", actingCard=" + (carrier.Name ?? "?")
                        + ", deathType=DeathTypeOfSource(ctx,0)=" + deathType + ", kind=Spell) HP " + hp0 + "/" + mhp0 + "→" + t.Health + "/" + t.MaxHealth + (t.IsAlive ? "" : " ☠") + "（存活 " + (t.IsAlive ? 1 : 0) + "）");
                }
                ctx.Log(by + "：" + ActiveAtomKindFixedDamage + "（主动能力帧 · ca10 固定 " + p.Amount + " 点 Normal · 唯一原语 Hurt · actingCard=施放者 · 兄弟载荷只入闸不施加）⇒ 目标 " + targets.Count + " 个 · 命中(调用 Hurt) " + stepHits + " · 已死跳过 " + deadSkipped + "；计数[" + ActiveAtomCountersText() + "]");
                return stepHits;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  active-safe 原子 2 · Active.Stun（ca130 Stun · ta30 点定 / ta90 仅敌方部队 → 唯一原语 CtlStunOne）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class ActiveStunHandler : AtomRowHandler
        {
            internal static readonly ActiveStunHandler Instance = new ActiveStunHandler();
            ActiveStunHandler() { }

            internal override string Kind { get { return ActiveAtomKindStun; } }
            internal override TargetPayloadRole TargetRole { get { return TargetPayloadRole.Stun; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                if (row == null || row.Logic == null) return AtomRowDecodeOutcome.NotMine;
                var lg = row.Logic;
                if (lg.chosenAbility != 130) return AtomRowDecodeOutcome.NotMine;
                if (dc == null || dc.Target == null || dc.Target.Subject != AtomRowTargetSubject.Unit)
                { why = "Active.Stun 只收主动单位行"; return AtomRowDecodeOutcome.Rejected; }
                bool ta30 = ReferenceEquals(row.TargetAdapter, ActiveTa30ClosedAdapter.Instance) && string.Equals(dc.Target.Shape, ActiveAtomShapeTa30Closed, StringComparison.Ordinal);
                bool ta90 = ReferenceEquals(row.TargetAdapter, LineBTa90TargetIfMeetsCriteriaAdapter.Instance) && string.Equals(dc.Target.Shape, LineBShapeTa90TargetIfMeetsCriteria, StringComparison.Ordinal);
                if (!ta30 && !ta90)
                { why = "Active.Stun 只收 " + ActiveAtomShapeTa30Closed + " 或 " + LineBShapeTa90TargetIfMeetsCriteria + "（实际 " + (dc.Target != null ? dc.Target.Shape : "null") + "）"; return AtomRowDecodeOutcome.Rejected; }
                if (ta90 && !ActiveAtomTa90ClosedCriteria(lg.targetCriteria))
                { why = "Active.Stun ta90 行不是封闭形 {ta90 enemyUnits=1 includeMinions=1}"; return AtomRowDecodeOutcome.Rejected; }
                // ① 修饰：ca130 只遍历 possibleTargets 调 AddStun；fm∈{0,1} 恒等（AM66 两行 fm=1 / AM68 fm=0），概率/宫主在场/pa 一律拒。
                if (lg.playersAffected != 0) { why = "Active.Stun playersAffected=" + lg.playersAffected + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (row.Modifiers.FurtherMultiplier != 0 && row.Modifiers.FurtherMultiplier != 1) { why = "Active.Stun furtherMultiplier=" + row.Modifiers.FurtherMultiplier + "∉{0,1}"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.chanceOfHappening != 0) { why = "Active.Stun chanceOfHappening=" + lg.chanceOfHappening + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (lg.checkIfCasterInPlay != 0) { why = "Active.Stun checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) { why = "Active.Stun multiplier 非缺席"; return AtomRowDecodeOutcome.Rejected; }
                // ② 兄弟载荷：原版 ca130 一个都不读；damage 只收「封闭休眠固定正整数 Normal 残形」（只入闸/投影、绝不施加），其余必须中性。
                var d = lg.damage;
                if (d == null) { why = "Active.Stun 兄弟 damage 缺席（本帧只收封闭休眠残形 damage{固定正整数 Normal}）"; return AtomRowDecodeOutcome.Rejected; }
                if (d.valueOptions != 0 || d.damageType != 0 || d.minDamage <= 0 || d.minDamage != d.maxDamage)
                { why = "Active.Stun 兄弟休眠 damage{" + d.minDamage + ".." + d.maxDamage + ",type" + d.damageType + ",vo" + d.valueOptions + "} 不在封闭残形（固定正整数 Normal）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthHealNeutral(lg.heal)) { why = "Active.Stun 兄弟 heal 非中性（ca130 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthBuffNeutral(lg.buff)) { why = "Active.Stun 兄弟 buff 非中性（ca130 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) { why = "Active.Stun 兄弟 handBuff 非中性（ca130 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthManaNeutral(lg.manaBuff)) { why = "Active.Stun 兄弟 manaBuff 非中性（ca130 不读）"; return AtomRowDecodeOutcome.Rejected; }
                if (!PilotTruthSummonNeutral(lg.summon)) { why = "Active.Stun 兄弟 summon 非中性（ca130 不读）"; return AtomRowDecodeOutcome.Rejected; }
                row.Payload = new ActiveStunPayload { Ca = 130, DormantDamageMin = d.minDamage, DormantDamageMax = d.maxDamage };
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var p = ec != null && ec.Step != null ? ec.Step.Payload as ActiveStunPayload : null;
                if (p == null || ec.Ctx == null || ec.Targets == null) return 0;
                var ctx = ec.Ctx; var targets = ec.Targets; string by = ec.By; string source = ec.SourceName;
                int stepHits = 0;
                for (int k = 0; k < targets.Count; k++)
                {
                    var t = targets[k];
                    if (t == null) continue;
                    bool already = t.Has(KeywordTable.Stun);
                    bool ok = CtlStunOne(ctx, t, by, source);       // 唯一眩晕原语：IsUnit / IsUnitInPlay / unstunnable / AddTraitSilently(100) / 重施加返真
                    if (ok) stepHits++;
                    ctx.Log(by + "：「" + (t.Name ?? "?") + "」 " + ActiveAtomKindStun + "（主动能力帧 · " + (ec.Step.Target != null ? ec.Step.TargetShape : "?") + " · ta90 仅敌方部队 / ta30 点定者 · 不读休眠 damage=" + p.DormantDamageMin + " · 不读概率/倍率）⇒ 唯一原语 CtlStunOne(by=\"" + by + "\", source=\"" + (source ?? "?") + "\") " + (ok ? "返回真：已施加/重施加" : "返回假（非单位/不在场/残骸/unstunnable 免疫等）未施加") + (already ? "（此前已带 stun：不叠层、重播状态广播）" : "") + " Stun层=" + t.KwValue(KeywordTable.Stun));
                }
                ctx.Log(by + "：" + ActiveAtomKindStun + "（主动能力帧 · ca130 Stun · 唯一原语 CtlStunOne · 时限/免疫/重施加口径全在原语）⇒ 目标 " + targets.Count + " 个 · 成功 " + stepHits + "；计数[" + ActiveAtomCountersText() + "]");
                return stepHits;
            }
        }

        // ── active-safe 行解码（⛔ 不复用 AtomComposerDecodeRowList：它写死 tc.abilities[abilityIndex]）─────────────────
        /// <summary>从 truth.activeAbility.logic[] 按原序解码。目标适配器只问 [ActiveTa30ClosedAdapter（私有）, LineBTa90TargetIfMeetsCriteriaAdapter（既有线 B）]；
        /// 原子 handler 只问 [Active.FixedDamage, Active.Stun]。任一 NotMine 到底 → 整卡失败（静默零计数零 Drift）。</summary>
        internal static bool ActiveAtomDecodeRowList(CardDef card, CardAbilitiesTruth.CardDto tc, CardAbilitiesTruth.ActiveAbilityDto ab, out List<AtomRowComposerRowPlan> steps, out string why)
        {
            steps = new List<AtomRowComposerRowPlan>(); why = null;
            if (card == null || tc == null || ab == null || ab.logic == null) { why = "active 解码上下文为空"; return false; }
            var lgs = ab.logic;
            for (int li = 0; li < lgs.Length; li++)
            {
                var lg = lgs[li];
                if (lg == null) { why = "logic[" + li + "] 为 null"; return false; }
                var row = new AtomRowComposerRowPlan { AbilityIndex = CardDef.ActiveAbilityObject, LogicIndex = li, Ca = lg.chosenAbility, Logic = lg, Modifiers = AtomRowModifiers.FromLogic(lg) };
                AtomRowTargetSpec spec = null; AtomRowTargetAdapter specAdapter = null; string aw = null;
                if (ActiveTa30ClosedAdapter.Instance.TryClassify(tc, CardDef.ActiveAbilityObject, li, lg, out spec, out aw)) specAdapter = ActiveTa30ClosedAdapter.Instance;
                else if (LineBTa90TargetIfMeetsCriteriaAdapter.Instance.TryClassify(tc, CardDef.ActiveAbilityObject, li, lg, out spec, out aw)) specAdapter = LineBTa90TargetIfMeetsCriteriaAdapter.Instance;
                if (spec == null || specAdapter == null)
                { why = "logic[" + li + "] active targetCriteria 非本帧封闭形状（ta=" + (lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : -1) + "）"; return false; }
                row.Target = spec; row.TargetAdapter = specAdapter;
                var dc = new AtomRowDecodeContext
                {
                    Card = card, Truth = tc, Ability = null, AbilityIndex = CardDef.ActiveAbilityObject, LogicIndex = li,
                    CardId = tc.id ?? "?", DisplayName = string.IsNullOrEmpty(tc.name) ? (tc.id ?? "?") : tc.name, Target = spec,
                };
                AtomRowHandler chosenHandler = null; string rejectWhy = null;
                AtomRowHandler[] handlers = { ActiveFixedDamageHandler.Instance, ActiveStunHandler.Instance };
                for (int h = 0; h < handlers.Length; h++)
                {
                    var handler = handlers[h]; string hw;
                    AtomRowDecodeOutcome oc = handler.TryDecodeRow(dc, row, out hw);
                    if (oc == AtomRowDecodeOutcome.NotMine) continue;
                    if (oc == AtomRowDecodeOutcome.Rejected) { rejectWhy = hw ?? ("被 active 原子 " + handler.Kind + " 拒认"); break; }
                    chosenHandler = handler; break;
                }
                if (chosenHandler == null)
                {
                    why = rejectWhy != null ? ("logic[" + li + "] " + rejectWhy) : ("logic[" + li + "] chosenAbility=" + lg.chosenAbility + " 不在 active 原子 {" + ActiveAtomKindFixedDamage + "/" + ActiveAtomKindStun + "}");
                    return false;
                }
                if (row.Payload == null) { why = "logic[" + li + "] 原子 handler " + chosenHandler.Kind + " 接受但未产出载荷"; return false; }
                row.Handler = chosenHandler; row.Kind = chosenHandler.Kind;
                steps.Add(row);
            }
            return steps.Count == lgs.Length;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · ActiveAbilityFrame（非战术正文帧；trigger 400 ThisUnitAbilityUsed；duty 固定伤/晕 V1）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class ActiveAbilityFrame : AtomRowEntryFrame
        {
            internal static readonly ActiveAbilityFrame Instance = new ActiveAbilityFrame();
            ActiveAbilityFrame() { }

            internal override string FrameKey { get { return ActiveAtomFrameKey; } }
            internal override int Order { get { return 130; } }
            internal override int TriggerKind { get { return ActiveAtomTrigger400; } }
            internal override bool RequiresPayment { get { return false; } }
            /// <summary>⛔ 不参与「战术正文」编译 / 只读门 / 快照（内核 AtomComposerDecodeAnyFrame 跳过）；只由主动能力执行编排调用。</summary>
            internal override bool ParticipatesInTacticBodyCompile { get { return false; } }

            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc)
            {
                return card != null && tc != null && tc.hasActiveAbility == 1 && tc.hasAlternativeAbility == 0;
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id)) { why = "card 为空"; return false; }
                if (tc == null) { why = "truth 为空"; return false; }
                if (tc.hasActiveAbility != 1) { why = "hasActiveAbility=" + tc.hasActiveAbility + "≠1（原版 ResolveActiveAbilityPlayed 首句闸关）"; return false; }
                if (tc.hasAlternativeAbility != 0) { why = "hasAlternativeAbility=" + tc.hasAlternativeAbility + "≠0（替代支不在 V1）"; return false; }
                if (tc.cardType != 0 && tc.cardType != 10) { why = "cardType=" + tc.cardType + "∉{0 unit,10 hero}"; return false; }
                if (!ActiveAtomHasTrait(tc, ActiveAtomTraitDuty)) { why = "cardTraits 缺 duty(1220)"; return false; }
                if (ActiveAtomHasTrait(tc, 1275) || ActiveAtomHasTrait(tc, 1265) || ActiveAtomHasTrait(tc, 1235) || ActiveAtomHasTrait(tc, 1185))
                { why = "带 oath(1275)/ferocity(1265)/agenda(1235)/pray(1185) 特性（不在 V1 duty 封闭形）"; return false; }
                var ab = tc.activeAbility;
                if (ab == null || ab.logic == null) { why = "activeAbility/logic 缺失"; return false; }
                if (ab.manaCost != 0 || ab.psychicCost != 0 || ab.plasmaCost != 0)
                { why = "activeAbility 费用非零 mana=" + ab.manaCost + " psychic=" + ab.psychicCost + " plasma=" + ab.plasmaCost + "（V1 只收三费全 0）"; return false; }
                if (ab.targeted != 1) { why = "activeAbility.targeted=" + ab.targeted + "≠1（V1 只收显式点选）"; return false; }
                if (ab.needsLoading != 0) { why = "activeAbility.needsLoading=" + ab.needsLoading + "≠0（装填形不在 V1）"; return false; }
                if (!ActiveAtomRootClosed(ab.targetCriteria)) { why = "activeAbility.targetCriteria 非封闭根闸 {ta10, enemyUnits=1, includeHero=1, includeMinions=1, includeRemnants=1}"; return false; }
                var lgs = ab.logic;
                if (lgs.Length != 2) { why = "activeAbility.logic 行数=" + lgs.Length + "≠2（V1 封闭形 = ca10 固定伤害 → ca130 眩晕）"; return false; }
                for (int li = 0; li < lgs.Length; li++) if (lgs[li] == null) { why = "logic[" + li + "] 为 null"; return false; }
                List<AtomRowComposerRowPlan> steps;
                if (!ActiveAtomDecodeRowList(card, tc, ab, out steps, out why) || steps == null) return false;
                if (steps.Count != 2) { why = "内部 steps 数=" + steps.Count + "≠2"; return false; }
                // 行序也是封闭形的一部分：truth 原序固定 ca10 伤害 → ca130 眩晕（⛔ 不接受倒序/混排）。
                if (!string.Equals(steps[0].Kind, ActiveAtomKindFixedDamage, StringComparison.Ordinal) || !string.Equals(steps[1].Kind, ActiveAtomKindStun, StringComparison.Ordinal))
                { why = "activeAbility.logic 行序非 [ca10 Active.FixedDamage → ca130 Active.Stun]（实际 " + steps[0].Kind + " → " + steps[1].Kind + "）"; return false; }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = ActiveAtomLane, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc,
                    RootFriendly = ab.targetCriteria.friendlyUnits, RootEnemy = ab.targetCriteria.enemyUnits,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = ActiveAtomTrigger400, TriggerValue = 0, AbilityIndex = CardDef.ActiveAbilityObject, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.CarrierUnit, ThisCard = AtomRowActorSource.CarrierUnit, ActingCard = AtomRowActorSource.CarrierUnit,
                    },
                };
                return true;
            }

            /// <summary>运行期投影核对：不符 ⇒ 自有 Drift+1（去重）并返回原因 ⇒ 整卡 false 零计数零执行、旧路照常。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = ActiveAtomRuntimeProjectionCore(card, tc, plan);
                if (why != null) ActiveAtomNoteDrift(plan != null && plan.CardId != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>执行前守卫（防御性；普通前置闸已在两条外层入口完成）：ctx 未结束 · 载体活着且仍在 owner 棋盘 · owner==Active ·
            /// 非残骸/非眩晕/主动能力可用（含 jam 压制/教程隐藏）· 运行时确有 duty 行为键 · 点定目标仍存活且非待死。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null || req.Carrier == null || req.Card == null) return false;
                var ctx = req.Ctx; var self = req.Carrier;
                if (ctx.IsOver) { ctx.Log(ActiveAtomLogRoot + "·" + plan.CardId + "：战斗已结束 ⇒ 本帧不结算（零计数零状态）"); return false; }
                if (!self.IsAlive || self.Card == null || !ReferenceEquals(self.Card, req.Card)) return false;
                if (req.Owner != 0 && req.Owner != 1) return false;
                if (self.OwnerSeat != req.Owner || req.Owner != ctx.Active) return false;
                int o2, s2;
                if (!FindUnit(ctx, self, out o2, out s2) || o2 != req.Owner) return false;
                if (self.IsRemnant || self.IsStunned || !self.ActiveAbilityAvailable) return false;
                if (!self.HasFx(KeywordTable.Duty)) return false;
                var chosen = req.Chosen;
                if (chosen == null || !chosen.IsAlive || ctx.IsPendingDeath(chosen)) return false;
                return true;
            }

            /// <summary>自有 Dispatch：按 truth 行序逐行 handler.ExecuteRow；只累加自有 attempts/execs/steps/hits/declines（⛔ 不动内核九计数）。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                fired = 0;
                if (req == null || req.Ctx == null || plan == null || plan.Steps == null) return false;
                var ctx = req.Ctx;
                int n = plan.Steps.Count;
                var run = AtomExecLedger.BeginRun(AtomExecChannels.ActiveAbility, plan.CardId);
                string sourceName = string.IsNullOrEmpty(req.Card != null ? req.Card.Name : null) ? plan.CardId : req.Card.Name;
                string byRoot = ActiveAtomLogRoot + "·" + plan.CardId;
                string castToken = run.CastToken;
                int totalHits = 0;
                for (int i = 0; i < n; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null) return false;
                    var targets = resolved != null && i < resolved.Length && resolved[i] != null ? resolved[i] : new List<UnitState>();
                    string atomKind = run.Step(AtomExecAtomKindOf(st));
                    string by = byRoot + "·step" + i;
                    var ec = new AtomRowExecuteContext
                    {
                        Ctx = ctx, Owner = req.Owner, Card = req.Card, Carrier = req.Carrier, Plan = plan, Step = st, StepIndex = i, Targets = targets, By = by, ByRoot = byRoot,
                        SourceName = sourceName, CastToken = castToken, Frame = plan.Frame, Binding = plan.Binding,
                    };
                    int stepHits = st.Handler.ExecuteRow(ec);
                    totalHits += stepHits;
                    run.StepDone(atomKind, stepHits);
                    run.AccumulateHits(stepHits);         // 逐步累计，使 step 日志里的计数与本步实际一致
                }
                fired = totalHits;
                run.Finish(totalHits);
                ctx.Log(byRoot + "：主动能力帧 " + ActiveAtomFrameKey + "（duty · truth trigger 400 ThisUnitAbilityUsed · 按 truth 行序整卡结算）完成 " + n + " 步（fired=" + fired + "）；计数[" + ActiveAtomCountersText() + "]");
                return true;
            }
        }

        // ── 运行期投影（只读 CardDef/CardDatabase/truth；⛔ 不改任何对象）────────────────────────────────────────────
        static string ActiveAtomRuntimeCriteriaWhy(CardDef.CountSetSpec rt, CardAbilitiesTruth.CriteriaDto tr, string where)
        {
            if (tr == null) return where + " truth criteria 缺席";
            if (rt == null) return where + " 运行期投影缺行";
            if (rt.TargetsAffected != tr.targetsAffected) return where + " ta=" + rt.TargetsAffected + "≠truth " + tr.targetsAffected;
            if (rt.FriendlyUnits != tr.friendlyUnits) return where + " friendlyUnits=" + rt.FriendlyUnits + "≠truth " + tr.friendlyUnits;
            if (rt.EnemyUnits != tr.enemyUnits) return where + " enemyUnits=" + rt.EnemyUnits + "≠truth " + tr.enemyUnits;
            if (rt.IncludeHero != tr.includeHero) return where + " includeHero=" + rt.IncludeHero + "≠truth " + tr.includeHero;
            if (rt.IncludeMinions != tr.includeMinions) return where + " includeMinions=" + rt.IncludeMinions + "≠truth " + tr.includeMinions;
            if (rt.IncludeRemnants != tr.includeRemnants) return where + " includeRemnants=" + rt.IncludeRemnants + "≠truth " + tr.includeRemnants;
            if (rt.MaxTargets != tr.maxTargets) return where + " maxTargets=" + rt.MaxTargets + "≠truth " + tr.maxTargets;
            if (rt.TargetSelectMethod != tr.targetSelectMethod) return where + " targetSelectMethod=" + rt.TargetSelectMethod + "≠truth " + tr.targetSelectMethod;
            return null;
        }

        /// <summary>activeAbility 运行期投影自核（不调用 BuiltinAtoms 挂钩——那些只扫 tc.abilities[]）：hasActiveAbility/hasAlternativeAbility、
        /// cost/psychic/plasma/targeted、activeAbilityLogic(ab=-1) 逐行 ca/ta/fm/pa/gate/trigger/needsLoading/dmg、
        /// activeAbilityTargets(-1,lg) 与 activeAbilityPickCriteria(-1) 的 ta/池旗/裁剪位。返回 null=吻合。</summary>
        static string ActiveAtomRuntimeProjectionCore(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
        {
            if (card == null || tc == null || plan == null || plan.Steps == null) return "内部 truth/steps 为空";
            var ab = tc.activeAbility;
            if (ab == null || ab.logic == null) return "truth activeAbility 缺失";
            int n = ab.logic.Length;
            if (n != 2 || plan.Steps.Count != n) return "内部 steps 数=" + plan.Steps.Count + "≠truth 行数 " + n;
            if (card.HasActiveAbility != 1 || card.HasAlternativeAbility != 0)
                return "runtime HasActiveAbility/HasAlternativeAbility=" + card.HasActiveAbility + "/" + card.HasAlternativeAbility + "≠truth 1/0";
            if (!card.ActiveAbilityCostKnown || !card.ActiveAbilityLogicVersioned) return "runtime activeAbility 投影未知（旧卡表）";
            if (card.ActiveAbilityManaCost != ab.manaCost || card.ActiveAbilityPsychicCost != ab.psychicCost || card.ActiveAbilityPlasmaCost != ab.plasmaCost || card.ActiveAbilityTargeted != ab.targeted)
                return "runtime activeAbility 标量(mana=" + card.ActiveAbilityManaCost + ",psychic=" + card.ActiveAbilityPsychicCost + ",plasma=" + card.ActiveAbilityPlasmaCost + ",targeted=" + card.ActiveAbilityTargeted + ") 与 truth(" + ab.manaCost + "/" + ab.psychicCost + "/" + ab.plasmaCost + "/" + ab.targeted + ") 不一致";
            var grp = card.ActiveAbilityLogicGroup(CardDef.ActiveAbilityObject);
            if (grp == null || grp.Count != 1) return "runtime activeAbilityLogic(ab=-1) 投影条数=" + (grp == null ? "null" : grp.Count.ToString()) + "≠1（封闭形只认单条聚合规格）";
            var r = grp[0];
            if (r == null || r.Ability != CardDef.ActiveAbilityObject || r.Gate != 1 || r.Trigger != ActiveAtomTrigger400 || r.NeedsLoading != ab.needsLoading)
                return "runtime activeAbilityLogic 头(Able/Gate/Trigger/NeedsLoading) 漂移";
            if (r.ChosenAbility == null || r.TargetsAffected == null || r.FurtherMultiplier == null || r.PlayersAffected == null || r.Damage == null)
                return "runtime activeAbilityLogic 行数组缺失（ca/ta/fm/pa/dmg）";
            if (r.ChosenAbility.Length != n || r.TargetsAffected.Length != n || r.FurtherMultiplier.Length != n || r.PlayersAffected.Length != n || r.Damage.Length != n)
                return "runtime activeAbilityLogic 数组长度≠truth 行数 " + n;
            if (!card.ActiveAbilityTargetCriteriaVersioned) return "runtime activeAbilityTargets 列未知（旧卡表）";
            if (!card.ActiveAbilityPickCriteriaVersioned) return "runtime activeAbilityPickCriteria 列未知（旧卡表）";
            for (int i = 0; i < n; i++)
            {
                var lg = ab.logic[i];
                int lgTa = lg.targetCriteria != null ? lg.targetCriteria.targetsAffected : 0;
                if (r.ChosenAbility[i] != lg.chosenAbility) return "runtime activeAbilityLogic ca[" + i + "]=" + r.ChosenAbility[i] + "≠truth " + lg.chosenAbility;
                if (r.TargetsAffected[i] != lgTa) return "runtime activeAbilityLogic ta[" + i + "]=" + r.TargetsAffected[i] + "≠truth " + lgTa;
                if (r.FurtherMultiplier[i] != lg.furtherMultiplier) return "runtime activeAbilityLogic fm[" + i + "]=" + r.FurtherMultiplier[i] + "≠truth " + lg.furtherMultiplier;
                if (r.PlayersAffected[i] != lg.playersAffected) return "runtime activeAbilityLogic pa[" + i + "]=" + r.PlayersAffected[i] + "≠truth " + lg.playersAffected;
                var d = lg.damage != null ? lg.damage : new CardAbilitiesTruth.DamageDto();
                var rd = r.Damage[i];
                if (rd == null || rd.IsUnknown) return "runtime activeAbilityLogic dmg[" + i + "] 未知/缺席";
                if (rd.Min != d.minDamage || rd.Max != d.maxDamage || rd.Type != d.damageType || rd.ValueOptions != d.valueOptions)
                    return "runtime activeAbilityLogic dmg[" + i + "]=" + rd.Min + "/" + rd.Max + "/" + rd.Type + "/" + rd.ValueOptions + "≠truth " + d.minDamage + "/" + d.maxDamage + "/" + d.damageType + "/" + d.valueOptions;
                string rw = ActiveAtomRuntimeCriteriaWhy(card.ActiveAbilityTargetCriteriaAt(CardDef.ActiveAbilityObject, i), lg.targetCriteria, "runtime activeAbilityTargets(-1," + i + ")");
                if (rw != null) return rw;
            }
            string pwhy;
            var pset = card.ActiveAbilityPickCriteriaFor(CardDef.ActiveAbilityObject, out pwhy);
            if (pset == null) return "runtime activeAbilityPickCriteria(-1) 缺失" + (pwhy != null ? "（" + pwhy + "）" : "");
            string pw = ActiveAtomRuntimeCriteriaWhy(pset, ab.targetCriteria, "runtime activeAbilityPickCriteria(-1)");
            if (pw != null) return pw;
            return null;
        }

        // ── 编译 / 认领谓词（只读，零 attempts/execs 计数；投影漂移记自有 Drift 一次）──────────────────────────────
        /// <summary>owned 卡的整卡计划编译：truth 形状（TryDecodeTruth）+ 运行期投影。形状不符静默 false；投影不符自有 Drift+1 后 false。</summary>
        internal static bool ActiveAtomTryCompile(CardDef card, out AtomRowComposerPlan plan)
        {
            plan = null;
            if (card == null || string.IsNullOrEmpty(card.Id)) return false;
            AtomComposerEnsureKernel();
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return false;
            if (!ActiveAbilityFrame.Instance.IsEligible(card, tc)) return false;
            AtomRowComposerPlan p; string why;
            if (!ActiveAbilityFrame.Instance.TryDecodeTruth(card, tc, out p, out why) || p == null) return false;
            string rwhy = ActiveAbilityFrame.Instance.RuntimeProjectionWhy(card, tc, p);
            if (rwhy != null) return false;
            p.CardId = card.Id;
            p.Name = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
            p.Lane = ActiveAtomLane; p.FrameKey = ActiveAtomFrameKey; p.Frame = ActiveAbilityFrame.Instance; p.Truth = tc;
            plan = p;
            return true;
        }

        /// <summary>整卡 owned 判定（UseActiveAbility 两处入口调用）：编译 + 运行期投影全符才 true；纯只读，不计 attempts/execs。</summary>
        internal static bool ActiveAtomOwnsCard(CardDef card)
        {
            AtomRowComposerPlan plan;
            return ActiveAtomTryCompile(card, out plan);
        }

        /// <summary>关键词路认领谓词（FireTriggerAt 两处 OR 链 / UseAlternativeCore 选靶分支调用）：仅 keyword=duty 且整卡 owned。
        /// 纯只读编译；投影漂移时记一次自有 Drift 并返回 false（旧路照常）。</summary>
        internal static bool ActiveAtomHandlesKeyword(BattleContext ctx, UnitState u, string keyword, UnitState chosen = null)
        {
            if (u == null || u.Card == null || string.IsNullOrEmpty(keyword)) return false;
            if (!string.Equals(keyword, KeywordTable.Duty, StringComparison.OrdinalIgnoreCase)) return false;
            AtomRowComposerPlan plan;
            return ActiveAtomTryCompile(u.Card, out plan);
        }

        /// <summary>被动选靶（纯查询，不写状态不掷骰）：根部 truth 点选闸 + 既有唯一合法性口 CanUseAbilityTarget。
        /// 候选侧次序同 StructuredActiveDamageResolvePick：先敌方（RootEnemy>0）后己方（RootFriendly>0）。</summary>
        internal static int ActiveAtomResolvePick(BattleContext ctx, int p, UnitState caster, AtomRowComposerPlan plan, int targetSlot, out UnitState target, out int targetSeat)
        {
            target = null; targetSeat = -1;
            if (ctx == null || caster == null || caster.Card == null || plan == null) return RuleCodes.ErrTarget;
            if (p != 0 && p != 1) return RuleCodes.ErrTarget;
            if (!BoardSpec.IsValid(targetSlot)) return RuleCodes.ErrTarget;
            int first = plan.RootEnemy > 0 ? 1 - p : -1;
            int second = plan.RootFriendly > 0 ? p : -1;
            for (int i = 0; i < 2; i++)
            {
                int seat = i == 0 ? first : second;
                if (seat < 0 || seat > 1) continue;
                if (ctx.Players == null || ctx.Players[seat] == null || ctx.Players[seat].Board == null) continue;
                var cand = ctx.Players[seat].Board[targetSlot];
                if (cand == null) continue;
                if (CanUseAbilityTarget(ctx, p, caster, seat, targetSlot) != RuleCodes.OK) continue;
                target = cand; targetSeat = seat;
                return RuleCodes.OK;
            }
            return RuleCodes.ErrTarget;
        }

        /// <summary>按卡编译后再选靶（关键词路 / CanUseActiveAbility / 表现层高亮共用同一口）。非 owned 卡一律 ErrTarget。</summary>
        internal static int ActiveAtomResolvePickForCard(BattleContext ctx, int p, UnitState caster, int targetSlot, out UnitState target, out int targetSeat)
        {
            target = null; targetSeat = -1;
            AtomRowComposerPlan plan;
            if (ctx == null || caster == null || caster.Card == null || !ActiveAtomTryCompile(caster.Card, out plan)) return RuleCodes.ErrTarget;
            return ActiveAtomResolvePick(ctx, p, caster, plan, targetSlot, out target, out targetSeat);
        }

        // ── 执行编排（与内核 AtomComposerExecuteTactic 同序：Guard → 预解 → 付费闸 → Dispatch；自有计数）──────────────
        internal static bool TryExecuteActiveAtomPlan(BattleContext ctx, int owner, CardDef card, UnitState carrier, UnitState chosen, AtomRowComposerPlan plan, out int fired)
        {
            fired = 0;
            if (ctx == null || card == null || carrier == null || plan == null) return false;
            var frame = plan.Frame as ActiveAbilityFrame;
            if (frame == null) return false;
            ActiveAtomLedger.AddExtra(ActiveAtomExtraAttempts, 1);
            var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = card, Carrier = carrier, Chosen = chosen };
            if (!frame.PreExecutionGuard(req, plan)) return false;
            List<UnitState>[] resolved;
            if (!frame.PreResolveTargets(req, plan, out resolved)) return false;
            string denyWhy;
            if (!frame.TryPayGate(req, plan, out denyWhy)) return false;
            return frame.Dispatch(req, plan, resolved, out fired);
        }

        /// <summary>关键词队列体执行入口（StructuredAbilityPilot.ExecuteStructuredPilotKeyword 最前调用）。false = 不归本帧。</summary>
        internal static bool TryExecuteActiveAtomKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return false;
            if (!string.Equals(keyword, KeywordTable.Duty, StringComparison.OrdinalIgnoreCase)) return false;
            AtomRowComposerPlan plan;
            if (!ActiveAtomTryCompile(carrier.Card, out plan) || plan == null) return false;
            int owner = -1;
            if (carrier.OwnerSeat >= 0) owner = carrier.OwnerSeat; else FindUnit(ctx, carrier, out owner, out _);
            if (owner < 0) return false;
            return TryExecuteActiveAtomPlan(ctx, owner, carrier.Card, carrier, chosen, plan, out fired);
        }

        /// <summary>truth 原生主动入口 `RuleCore.UseActiveAbility` 的 owned 卡分流体：费用/动作经济/EvtKind.Ability/日志与旧
        /// UseActiveAbilityCore 同序同形（唯一差别：选靶走 truth 根闸；效果执行交 ActiveAbilityFrame；目标席位按 resolver 实得）。</summary>
        internal static int UseActiveAbilityCore_ActiveAtom(BattleContext ctx, int p, int slot, int targetSlot, UnitState u)
        {
            if (ctx == null || u == null || u.Card == null) return RuleCodes.ErrUnimplemented;
            AtomRowComposerPlan plan;
            if (!ActiveAtomTryCompile(u.Card, out plan) || plan == null) return RuleCodes.ErrUnimplemented;
            UnitState chosen; int targetSeat;
            if (ActiveAtomResolvePick(ctx, p, u, plan, targetSlot, out chosen, out targetSeat) != RuleCodes.OK) return RuleCodes.ErrTarget;

            // ---- 费用（原版 CanUseActiveAbility.c:60-70；truth 0 费封闭形 ⇒ 不扣费，保留同一落点）----
            if (u.Card.ActiveAbilityCostKnown)
            {
                int cost = u.Card.ActiveAbilityManaCost;
                if (cost > 0) SpendNormalMana(ctx, p, cost, u.Name + " 的主动能力", costType: AchievementTally.EnergyCostAbility);
            }
            else NoteActiveAbilityCostUnknown(u.Card);

            // ---- 动作经济（原版 ResolveActiveAbilityPlayed.c:29-30 开头置位；与 UseActiveAbilityCore 逐句同序）----
            u.LastAttackType = 4;
            u.Exhausted = true;
            u.AttacksThisTurn++;
            EmitBloodThirst(ctx, p, slot, u);
            u.UsedActiveAbilityThisTurn = u.ActiveAbilityUsed = true;
            RecomputeAttackTypeAfterActiveAbility(u);
            if (u.StepActiveAbilityLoading()) { ctx.Log($"{u.Name} 的主动能力**只装填、不发动**（needsLoading 装填支；）"); return RuleCodes.OK; }

            ctx.Emit(EvtKind.Ability, p, slot, u.Name,
                     keyword: KeywordTable.Ability,
                     effect: "activeAbility",
                     amount: 0,
                     targetPlayer: chosen != null ? targetSeat : -1,
                     targetSlot: chosen != null ? targetSlot : -1,
                     targetCardId: chosen != null ? chosen.Name : null,
                     instanceId: u.InstanceId, priority: 1);
            ctx.Log($"{ctx.Players[p].Name} 的 {u.Name} 发动主动能力");

            int fired;
            bool ok = TryExecuteActiveAtomPlan(ctx, p, u.Card, u, chosen, plan, out fired);
            ctx.AbilityTargetTable = null; ctx.AbilityTargetTableOwner = null; CheckWinner(ctx);
            return ok ? RuleCodes.OK : RuleCodes.ErrUnimplemented;
        }

        // ── ForTest（只读诊断；⛔ 生产侧别调）────────────────────────────────────────────────────────────────────
        public static bool ActiveAtomOwnsCardForTest(CardDef card) { AtomRowComposerPlan p; return ActiveAtomTryCompile(card, out p); }
        public static bool ActiveAtomOwnsKeywordForTest(CardDef card, string keyword)
        {
            if (card == null || string.IsNullOrEmpty(keyword) || !string.Equals(keyword, KeywordTable.Duty, StringComparison.OrdinalIgnoreCase)) return false;
            AtomRowComposerPlan p; return ActiveAtomTryCompile(card, out p);
        }
        public static bool ActiveAtomFrameRegisteredForTest
        {
            get
            {
                AtomComposerEnsureKernel();
                AtomRowEntryFrame f;
                return _atomRowEntryFramesByKey.TryGetValue(ActiveAtomFrameKey, out f) && ReferenceEquals(f, ActiveAbilityFrame.Instance) && !f.ParticipatesInTacticBodyCompile && f.TriggerKind == ActiveAtomTrigger400;
            }
        }
        /// <summary>诊断摘要："Kind@Shape|Kind@Shape"（未认领返回空串）。</summary>
        public static string ActiveAtomPlanSummaryForTest(CardDef card)
        {
            AtomRowComposerPlan p;
            if (!ActiveAtomTryCompile(card, out p) || p == null || p.Steps == null) return "";
            var parts = new string[p.Steps.Count];
            for (int i = 0; i < p.Steps.Count; i++) parts[i] = p.Steps[i].Kind + "@" + (p.Steps[i].Target != null ? p.Steps[i].Target.Shape : "?");
            return string.Join("|", parts);
        }
    }
}
