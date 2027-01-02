// StructuredAbility_AtomComposer_EventCtxFollowUp410.cs — 会话516 · 线 eventctx_exec：事件上下文泵首个竖切（trigger410 FollowUpResolution follow-up 票据 + ca320 通用调度原子 + EC40 整卡闭合）
//
// ── 这是什么（只加通用能力；无卡号白名单/无逐卡事实表；不改内置帧/旧 lane/旧 owner 原表/truth）────────────────────────
//   把「followAfterResolution(320) 调度 → 前段动作结算完成 → 动作队列出队才发 trigger410 → 闸按届时盘面判 → 结算 410 ability」做成通用事件上下文泵的
//   第一条竖切；整卡闭合两卡 = EC40 Embrace the Pain（3 truth 行：ab0 lg0 ca10 ta30 固定 2 Normal；ab0 lg1 ca320 调度；ab1 trigger410 ctx50 lg0 ca20 ta30 固定治 5）
//   与 UM39 Inspired Retribution（2 truth 行：ab0 lg0 ca320 调度；ab1 trigger410 ctx50 lg0 ca110 ta30 毁 —— 同一泵、同一出队体，只是 410 行换成 LineA.Destroy）。
//
// ── 原版第一权威（d:/2/tools/decomp_full，只读复核；规则卡 evidence/rulecard/EC40.md 同步摘录）────────────────────────────
//   · AbilityLogic__PlayAbility.c:2244-2248 / :2473-2478：ca320(0x140) 支不读本行 buffEffect / furtherMultiplier / targetCriteria 结果；AbilityData 与 bm 非空时
//     `AddFollowAfterResolution(bm, thisCard=abilityData+0x10, targetCard=abilityData+0x20, priority=abilityData+0x44, block=false)` 后 return ——
//     传 thisCard（调度卡本身）而非 actingCard；ca320 行的 targetCriteria / damage / buff 全是 SO 残留（休眠残块，只入闸不施加）。
//   · BattleManager__AddFollowAfterResolution.c:28-32,80：构造 BattleAction(actionType=0x3a=58, casterCard=param_2, actingCard=param_2=调度卡, targetCard=param_3=入队目标) →
//     AddAutoActionToQueue(bm, action, priority, 0) —— 只入队，不在调用里同步执行，也不直接发任何 trigger。
//   · BattleManager__AddAutoActionToQueue.c:47-48 等：按 priority(0/1/2/3) 进四条道，稍后出队。
//   · BattleManager__ResolveAction.c:4700-4746：出队到 actionType 0x3a 走 case 0x3a → ResolveFollowAfterResolution。
//   · BattleManager__ResolveFollowAfterResolution.c:379-380：actingCard 非空 → CardScript.FollowUpResolutionPlayed(actingCard=调度卡, targetCard=入队目标)。
//   · CardScript__FollowUpResolutionPlayed.c:5-9：`OnTrigger(raw, 0x19a=410, bm, thisCard=this, actingCard=this, targetCard=入队目标)` ——
//     410 的唯一来源；this=acting=调度卡，target=入队目标（与 EC40 的「对同一目标 T 治 5」一致）。
//   · RawCardScript__TriggerAbilities.c:148-186 + CardAbility__CanTriggerAbility.c:71-73,126-141：trigger 相等后 IsRightContext(ctx50=在场[不含待死]或墓地) →
//     actingCardCriteria → targetCriteria(candidate=targetCard) → boardCriteria；任一假不触发。410 不在 abilityContext 豁免表。
//   · FilterMethods__MeetsConditionCriteria.c:253-257,384-388 + CardScript__EnoughPendingDamageToDie.c:31-57：cond220 枚举名 dealtKillDmg 误导，实为「将死」；
//     excludeCondition=1 只取反一次 ⇒ 只放行「未将死/未死」的候选。⇒ 前段伤害把 T 打到 0/将死 ⇒ 410 闸拒 ⇒ 不治疗，死亡流程照走。
//   · AbilityLogic__PlayAbility.c:1262-1306（ca20 doHeal 只读 healCriteria，固定 vo0 min==max 不掷骰）+ CardScript__Heal 唯一治疗口 HealUnit（封顶/实际量原语负责）。
//   · AbilityLogic__PlayAbility.c:1461-1508（ca10 doDamage 只读 damageCriteria；vo0 min==max 固定不掷骰）→ DealMultiDamage → 唯一伤害口 Hurt。
//
// ── 复刻落点（机制，不是近似）────────────────────────────────────────────────────────────────────────────────────────
//   ① 入口帧 AtomFollowUp410TacticFrame（FrameKey=trigger0_tactic_followup410，Order=130 末位，ParticipatesInTacticBodyCompile=true）：
//      只认领「普通战术 trigger0 正文以 ca320 结尾 + 同卡紧跟一条 trigger410 ctx50 后续 ability，且整卡全部行可被既有原子/本调度原子解出」的封闭形。
//      plan.Steps = trigger0 ability 的行（EC40 = [LineA.FixedDamage 2, EventCtx.FollowUpSchedule]），由内核默认 PreResolveTargets → Dispatch 逐行执行。
//      trigger410 ability 的行不进 plan.Steps：它们在票据出队、闸通过后才解码执行（内核 AtomComposerDecodeRowList 同一解码器；本帧编译期与投影期都先验证可解码）。
//   ② ca320 调度原子：目标适配器 eventctx_ca320_schedule（Subject=Unit；Resolve 直接 Ok[chosen]，⛔ 不调 ResolveUnitTargets、不筛不裁不掷骰）
//      + handler EventCtx.FollowUpSchedule（三态解码；休眠残块闸；ExecuteRow 用 ctx.ActionQueue 的既有唯一入队原语 EnqueueAbility 排一张票据）。
//      票据 AtomFollowUp410Ticket = {调度卡 CardDef（本次打出的那一份模板）、施放座位、入队目标 UnitState（同一实例引用）、入队时目标座位快照、priority、道}；
//      priority = truth ability[0].priority（EC40=0 ⇒ ActionPriority.Player 道，与原版 AddAutoActionToQueue 同号映射）。
//      票据是本次调用的栈局部对象、随队列项闭包捕获；不写 BattleContext 常驻字段、不建第二套队列/随机/到期器（「何时跑」只由 ActionPump 泵点决定）。
//   ③ 出队体 AtomFollowUp410ResolveTicket（泵点 ActionPump.PumpActionQueues 在 tactic-body 动作返回、FlushDeaths 清理死亡、PlayTacticBodyDeferred 把该份实例放进弃牌堆之后才取到它）：
//      a) 以出队当刻盘面构造 TruthAbilityTriggerContext{Trigger=410, OwnerSeat=施放座位, Slot=-1, ActingCard=载体预览, TargetCard=票据目标, ActingSide=施放座位, TargetSide=入队时座位快照}；
//      b) 载体 = ctx.Players[owner].Discard 中本次打出的那一份 CardInstance 的只读预览 `new UnitState(inst,false)`（先例 PlayTargetPoolAsIfDeployed；纯构造、不消耗实例号、不写 inst）；
//      c) `TruthAbilityGate.Evaluate(ctx, carrier, truth.abilities[1], trig)` —— 既有唯一三闸求值器（trigger → abilityContext ctx50（IsRightContext 按 Instance 查弃牌堆）→ acting → target（TargetCriteriaEval.Matches ta10 常规 15 步：友/敌旗标、卡种 includeHero/includeMinions、excludeRemnants、cond220+exclude 取反、阵营…）→ board）；
//      d) 仅 Pass 才执行：先按注册目标适配器（ta30_chosen，源=票据目标=T 同一实例）把 410 ability 各行目标全部解齐；任一不可接受 ⇒ 整 ability 不执行（不半执行）；再逐行 handler.ExecuteRow（EC40 = AtomHealHandler → HealUnit(ctx,T,5,false)）。
//      e) 计数也复用内核既有口径：出队执行时对每行 `_atomRowComposerSteps++`，命中累加 `_atomRowComposerHits`；Heal handler 自记 `_atomRowComposerHealCalls/HealActual`。
//   ④ 目标绑定：ta30_chosen 适配器读 rc.Chosen。首段（trigger0 行）内核传 req.Chosen = 玩家点定 T；410 段本泵传票据目标 = 入队目标 = 同一个 T 实例（原版 AbilityData.targetCard 即入队目标）。
//      同适配器、两个来源；Event.Target 恒等入队目标，不另建目标账。
//   ⑤ 让路/不双结算：EC40 由本帧在 TryExecuteStructuredAtomTactic 认领后，PlayTacticBodyDeferred 的旧正文 ResolveOps 整段不跑；尾段表现拍由既有 data-driven 闸
//      `AbilityLayerOwns320Row(EC40)==true` 早已让给 cardax（DispatchCardAbility320 只发 EmitFollowUpResolution 的 EvtKind.Trigger 表现信号 + 一条无声日志，不结算 truth 410 行）；
//      本泵不调用旧 RunFollowAfterResolutionRow（它 acting=chosen 且立即发，且走旧正文 ResolveOps）。旧 owner 卡 GOF31/ASH73 在 GatedTrait 链与 B116 的既有分支里先被认领，本帧 Order=130 永不被问到；
//      LineA.Reanimate 等既有 ca320 路径不经本帧（本帧只认普通战术 trigger0 且末行 ca320 + 410 ctx50 的封闭形，行原子只在 shape=eventctx_ca320_schedule 时认领）。
//   ⑥ 独立计数：_atomFollowUp410*（Runs/Steps/Scheduled/Dequeued/GatePass/GateReject/GateUnsupported/FollowHits/DriftRejects/TicketSeq）；只读 ForTest 属性 + Reset；不改旧 _atomKit/v21/v22。
//
// ── 诚实边界 ────────────────────────────────────────────────────────────────────────────────────────────────────────
//   · 只到 Editor/ownerprobe L1（离屏宿主）；不是原版动态对拍/批验收。Unity Editor 权威与 Player L2 未跑。
//   · 首版封闭形只收「410 ability 的行全部由既有原子解出（AtomHealHandler ca20 固定治 · 或 LineA.Destroy ca110）且 gate 形状 = 中性或 ta10 友/敌旗标+includeHero/Minions+cond220(exclude∈{0,1})+其余中性」。
//     整卡闭合两卡：EC40（ca10 → ca320 → 410 ca20 治 5）、UM39 Inspired Retribution（ca320 → 410 ca110 ta30 毁；前段为空，只有调度行）。
//     其余 T410 卡（前段缺原子 / 410 行是增益/特性/模板 / gate 带攻击力或关键词筛选）一律 NotMine 静默回落旧路，零计数零 Drift。
//   · 表现层观感未验（Events 信号仍是既有 cardax 拍；本泵只发 ctx.Log，不发/不改表现事件）。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        internal const string AtomFollowUp410FrameKey = "trigger0_tactic_followup410";
        internal const string AtomFollowUp410ScheduleKind = "EventCtx.FollowUpSchedule";
        internal const string AtomFollowUp410ShapeCa320 = "eventctx_ca320_schedule";
        internal const string AtomFollowUp410LogRoot = "原子引擎[RowComposer]";
        internal const int AtomFollowUp410Trigger = 410;
        internal const int AtomFollowUp410CaSchedule = 320;
        internal const int AtomFollowUp410FollowAbilityIndex = 1;

        // ── 载荷（handler 私有；只读值，不写回 truth/CardDef）──────────────────────────────────────────────────
        sealed class AtomFollowUp410SchedulePayload : AtomRowPayload
        {
            internal int Priority;
            internal int DormantDamageMin, DormantDamageMax;   // 只作闸/诊断，⛔ ExecuteRow 不施加
        }

        /// <summary>follow-up 票据（原版 BattleAction type58 的等价上下文）：只带入队那一刻的事实；不写 ctx 常驻字段。</summary>
        internal sealed class AtomFollowUp410Ticket
        {
            internal long Seq;
            internal CardDef Card;
            internal int Owner;
            internal UnitState Target;
            internal int TargetSeat;
            internal int Priority;
            internal ActionPriority Lane;
            internal int AbilityIndex;
        }

        // ── 独立计数 ───────────────────────────────────────────────────────────────────────────────────────────
        // M1-02：帧级计数/去重全部落在内核台账通道（Id=AtomExecChannels.EventCtxFollowUp410；令牌按历史口径借内核 atomv23 序号）；
        //   以下只是只读兼容投影。_atomFollowUp410TicketSeq 是票据编号分配器（不是计数），仍随本帧 Reset 归零。
        static AtomExecChannel AtomFollowUp410Ledger { get { return AtomExecLedger.Channel(AtomExecChannels.EventCtxFollowUp410); } }
        internal const string AtomFollowUp410ExtraScheduled = "scheduled";
        internal const string AtomFollowUp410ExtraDequeued = "dequeued";
        internal const string AtomFollowUp410ExtraGatePass = "gatePass";
        internal const string AtomFollowUp410ExtraGateReject = "gateReject";
        internal const string AtomFollowUp410ExtraGateUnsupported = "gateUnsupported";
        internal const string AtomFollowUp410ExtraFollowHits = "followHits";
        static long _atomFollowUp410TicketSeq;

        public static int AtomFollowUp410RunsForTest { get { return AtomFollowUp410Ledger.Runs; } }
        public static int AtomFollowUp410StepsForTest { get { return AtomFollowUp410Ledger.Steps; } }
        public static int AtomFollowUp410ScheduledForTest { get { return AtomFollowUp410Ledger.Extra(AtomFollowUp410ExtraScheduled); } }
        public static int AtomFollowUp410DequeuedForTest { get { return AtomFollowUp410Ledger.Extra(AtomFollowUp410ExtraDequeued); } }
        public static int AtomFollowUp410GatePassForTest { get { return AtomFollowUp410Ledger.Extra(AtomFollowUp410ExtraGatePass); } }
        public static int AtomFollowUp410GateRejectForTest { get { return AtomFollowUp410Ledger.Extra(AtomFollowUp410ExtraGateReject); } }
        public static int AtomFollowUp410GateUnsupportedForTest { get { return AtomFollowUp410Ledger.Extra(AtomFollowUp410ExtraGateUnsupported); } }
        public static int AtomFollowUp410FollowHitsForTest { get { return AtomFollowUp410Ledger.Extra(AtomFollowUp410ExtraFollowHits); } }
        public static int AtomFollowUp410DriftForTest { get { return AtomFollowUp410Ledger.Drift; } }

        internal static void ResetAtomFollowUp410Counters()
        {
            AtomFollowUp410Ledger.Reset();
            _atomFollowUp410TicketSeq = 0;
        }
        public static void ResetAtomFollowUp410ForTest() { ResetAtomFollowUp410Counters(); }

        static void AtomFollowUp410NoteDrift(string cardId, string why)
        {
            if (!AtomFollowUp410Ledger.NoteDrift(cardId, why)) return;
            UnityEngine.Debug.LogWarning("[B571FUP410] " + AtomFollowUp410FrameKey + "「" + (cardId ?? "?") + "」运行期投影漂移（" + why + "）⇒ 整卡回落旧路（⛔ 不半执行、不计 runs/steps、不排票据）。");
        }

        /// <summary>内核接线（仅由 AtomComposerEnsureKernel 在 lock 内、末位调用一次）：注册调度目标适配器 + 调度原子 handler + 本帧。幂等（重复键被内核忽略）。</summary>
        internal static void RegisterRowComposerEventCtxFollowUp410()
        {
            AtomComposerRegisterTargetAdapter(AtomFollowUp410Ca320ScheduleAdapter.Instance);
            AtomComposerRegisterHandler(AtomFollowUp410ScheduleHandler.Instance);
            AtomComposerRegisterEntryFrame(AtomFollowUp410TacticFrame.Instance);
        }

        // ── truth 形状辅助（纯读）──────────────────────────────────────────────────────────────────────────────
        /// <summary>松预筛：普通战术 + 恰 2 条 ability（ab0 trigger0 / ab1 trigger410 ctx50）。只用于适配器/处理器认领自家行前的归属判定；严格封闭闸在帧里。</summary>
        static bool AtomFollowUp410TruthIsTacticWith410(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null || tc.cardType != 20 || tc.abilities == null || tc.abilities.Length != 2) return false;
            var a0 = tc.abilities[0]; var a1 = tc.abilities[1];
            return a0 != null && a1 != null && a0.trigger == 0 && a1.trigger == AtomFollowUp410Trigger && a1.abilityContext == 50;
        }

        /// <summary>ca320 行「不读块」的封闭残形闸：修饰全中性；damage 中性或固定正等值 Normal vo0；heal/buff/handBuff/manaBuff/summon 必须中性。
        /// 返回 null=可入闸（残块只记录不施加）；非 null=Rejected 原因。EC40 实读：damage 2..2 t0 vo0（残块）、其余中性。</summary>
        static string AtomFollowUp410Ca320RowResidueWhy(CardAbilitiesTruth.LogicDto lg)
        {
            if (lg == null) return "logic 为空";
            if (lg.playersAffected != 0) return "ca320 行 playersAffected=" + lg.playersAffected + "≠0";
            if (lg.furtherMultiplier != 0) return "ca320 行 furtherMultiplier=" + lg.furtherMultiplier + "≠0";
            if (lg.chanceOfHappening != 0) return "ca320 行 chanceOfHappening=" + lg.chanceOfHappening + "≠0";
            if (lg.checkIfCasterInPlay != 0) return "ca320 行 checkIfCasterInPlay=" + lg.checkIfCasterInPlay + "≠0";
            if (!AtomRowComposerCriteriaStrictNeutral(lg.multiplier)) return "ca320 行 multiplier 非中性（ca320 不读；封闭残形只收中性）";
            string dw = AtomBuiltinDormantDamageWhy(lg.damage);
            if (dw != null) return "ca320 休眠 damage 不在封闭残形：" + dw;
            if (!PilotTruthHealNeutral(lg.heal)) return "ca320 行 heal 非中性（ca320 不读；本封闭形只收中性残形）";
            if (!PilotTruthBuffNeutral(lg.buff)) return "ca320 行 buff 非中性（ca320 不读；本封闭形只收中性残形）";
            if (!AtomRowComposerHandBuffNeutral(lg.handBuff)) return "ca320 行 handBuff 非中性（ca320 不读；本封闭形只收中性残形）";
            if (!PilotTruthManaNeutral(lg.manaBuff)) return "ca320 行 manaBuff 非中性（ca320 不读；本封闭形只收中性残形）";
            if (!PilotTruthSummonNeutral(lg.summon)) return "ca320 行 summon 非中性（ca320 不读；本封闭形只收中性残形）";
            return AtomFollowUp410Ca320CriteriaResidueWhy(lg.targetCriteria);
        }

        /// <summary>ca320 行内 targetCriteria 是 SO 残形（原版 :2473-2478 不读）：封闭放行「ta20 self + 仅友/敌旗标 includeHero/includeMinions + cond220/exclude + 其余全中性」。
        /// EC40 实读 ta20 friendly1 enemy1 includeHero1 includeMinions1 cond220 exclude1；UM39 实读纯 ta20。其余形状（ta≠20/带阵营/关键词/特性/数值筛选/裁剪/白名单/countCriteria）一律拒认。</summary>
        static string AtomFollowUp410Ca320CriteriaResidueWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "ca320 行 targetCriteria 缺席（残形只收 ta20）";
            if (c.targetsAffected != 20) return "ca320 行 targetCriteria.targetsAffected=" + c.targetsAffected + "≠20（残形只收 ta20 self）";
            if (c.friendlyUnits != 0 && c.friendlyUnits != 1) return "ca320 残形 friendlyUnits=" + c.friendlyUnits + "∉{0,1}";
            if (c.enemyUnits != 0 && c.enemyUnits != 1) return "ca320 残形 enemyUnits=" + c.enemyUnits + "∉{0,1}";
            if (c.includeHero != 0 && c.includeHero != 1) return "ca320 残形 includeHero=" + c.includeHero + "∉{0,1}";
            if (c.includeMinions != 0 && c.includeMinions != 1) return "ca320 残形 includeMinions=" + c.includeMinions + "∉{0,1}";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "ca320 残形夹带其它 include* 旗标";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "ca320 残形夹带其它 exclude* 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "ca320 残形夹带阵营/关键词/特性筛选";
            if (c.conditionsFilter != 0 && c.conditionsFilter != 220) return "ca320 残形 conditionsFilter=" + c.conditionsFilter + "∉{0,220}";
            if (c.excludeCondition != 0 && c.excludeCondition != 1) return "ca320 残形 excludeCondition=" + c.excludeCondition + "∉{0,1}";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "ca320 残形夹带数值筛选";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "ca320 残形夹带 spellType/selectFromChooseResolution";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "ca320 残形夹带 maxTargets/targetSelectMethod";
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return "ca320 残形夹带白名单/排除附魔";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "ca320 残形夹带棋盘标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "ca320 残形夹带 countCriteria";
            return null;
        }

        /// <summary>trigger410 ability 级 targetCriteria（真闸，不是残形）的封闭形状闸：中性，或 ta10 + 仅 {friendlyUnits,enemyUnits,includeHero,includeMinions}∈{0,1} + conditionsFilter∈{0,220} + excludeCondition∈{0,1} + 其余全中性；
        /// 至少放行一侧（friendly/enemy 不能同时 0）。保证 TruthAbilityGate.Evaluate → TargetCriteriaEval.Matches ta10 常规档对任何候选恒可判（Pass/Reject，不落 Unsupported）。</summary>
        static string AtomFollowUp410GateCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (AtomRowComposerCriteriaStrictNeutral(c)) return null;
            if (c.targetsAffected != 10) return "410 闸 targetCriteria.targetsAffected=" + c.targetsAffected + "≠10（本泵只收 ta10 常规筛 / 或中性无闸）";
            if (c.friendlyUnits != 0 && c.friendlyUnits != 1) return "410 闸 friendlyUnits=" + c.friendlyUnits + "∉{0,1}";
            if (c.enemyUnits != 0 && c.enemyUnits != 1) return "410 闸 enemyUnits=" + c.enemyUnits + "∉{0,1}";
            if (c.friendlyUnits == 0 && c.enemyUnits == 0) return "410 闸 friendlyUnits=enemyUnits=0（两侧都不放行）";
            if (c.includeHero != 0 && c.includeHero != 1) return "410 闸 includeHero=" + c.includeHero + "∉{0,1}";
            if (c.includeMinions != 0 && c.includeMinions != 1) return "410 闸 includeMinions=" + c.includeMinions + "∉{0,1}";
            if (c.includeHero == 0 && c.includeMinions == 0) return "410 闸 includeHero=includeMinions=0（智军/部队都不收）";
            if (c.includeSpells != 0 || c.includeWhispers != 0 || c.includeWeapons != 0 || c.includeRemnants != 0 || c.includeHeroParts != 0 || c.includeSelf != 0) return "410 闸夹带其它 include* 旗标";
            if (c.excludeNotSelf != 0 || c.excludeSimilarCards != 0 || c.excludeTargetted != 0 || c.excludeFriendlyHero != 0 || c.excludeEnemyHero != 0) return "410 闸夹带其它 exclude* 旗标";
            if (c.chosenArmy != 0 || c.armyFilter != 0 || c.keywordFilter != 0 || c.excludeRace != 0 || c.traitsFilter != 0 || c.excludeTrait != 0) return "410 闸夹带阵营/关键词/特性筛选（本版未接）";
            if (c.conditionsFilter != 0 && c.conditionsFilter != 220) return "410 闸 conditionsFilter=" + c.conditionsFilter + "（本版只接 220 将死）";
            if (c.excludeCondition != 0 && c.excludeCondition != 1) return "410 闸 excludeCondition=" + c.excludeCondition + "∉{0,1}";
            if (c.attackFilter != 0 || c.attackFilterOption != 0 || c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0 || c.manaCostFilter != 0 || c.manaCostFilterOption != 0 || c.rarityFilter != 0 || c.rarityFilterOption != 0) return "410 闸夹带数值筛选（本版未接）";
            if (c.spellType != 0 || c.selectFromChooseResolution != 0) return "410 闸夹带 spellType/selectFromChooseResolution";
            if (c.maxTargets != 0 || c.targetSelectMethod != 0) return "410 闸夹带 maxTargets/targetSelectMethod";
            if ((c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) || (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0)) return "410 闸夹带白名单/排除附魔";
            if (c.playerTurn != 0 || c.countOptions != 0 || c.triggerIf != 0 || c.referenceValue != 0) return "410 闸夹带棋盘标量";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "410 闸夹带 countCriteria";
            return null;
        }

        // ── 目标适配器：ca320 调度行（eventctx_ca320_schedule；收件人=入队目标 chosen 本身）──────────────────────────
        internal sealed class AtomFollowUp410Ca320ScheduleAdapter : AtomRowTargetAdapter
        {
            internal static readonly AtomFollowUp410Ca320ScheduleAdapter Instance = new AtomFollowUp410Ca320ScheduleAdapter();
            AtomFollowUp410Ca320ScheduleAdapter() { }
            internal override string Shape { get { return AtomFollowUp410ShapeCa320; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.Unit; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || lg.chosenAbility != AtomFollowUp410CaSchedule) return false;
                if (!AtomFollowUp410TruthIsTacticWith410(tc)) return false;
                if (abilityIndex != 0) return false;   // 只认 trigger0 正文 ability 里的 ca320 行（调度卡自身的 410 跟随 ability 不含 ca320）
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, lg.targetCriteria);
                return true;
            }

            /// <summary>ca320 不调 ResolveUnitTargets（不筛/不裁/不掷骰）；收件人 = rc.Chosen（玩家点定的入队目标）本身；chosen=null ⇒ Empty。</summary>
            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc)
            {
                var res = new AtomRowTargetResolution { Status = TargetStatus.Ok };
                if (rc != null && rc.Chosen != null) res.Targets.Add(rc.Chosen);
                return res;
            }
        }

        // ── 原子 handler：ca320 followAfterResolution → 排票据（EventCtx.FollowUpSchedule）──────────────────────────
        internal sealed class AtomFollowUp410ScheduleHandler : AtomRowHandler
        {
            internal static readonly AtomFollowUp410ScheduleHandler Instance = new AtomFollowUp410ScheduleHandler();
            AtomFollowUp410ScheduleHandler() { }

            internal override string Kind { get { return AtomFollowUp410ScheduleKind; } }

            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || lg.chosenAbility != AtomFollowUp410CaSchedule) return AtomRowDecodeOutcome.NotMine;
                // ⛔ 只认本泵适配器判出的调度行（其它 lane 的 ca320 行不归本 handler，避免改变既有帧的解码结果）。
                if (dc == null || dc.Target == null || !string.Equals(dc.Target.Shape, AtomFollowUp410ShapeCa320, StringComparison.Ordinal)) return AtomRowDecodeOutcome.NotMine;
                if (!AtomFollowUp410TruthIsTacticWith410(dc.Truth) || dc.AbilityIndex != 0) return AtomRowDecodeOutcome.NotMine;
                string rw = AtomFollowUp410Ca320RowResidueWhy(lg);
                if (rw != null) { why = rw; return AtomRowDecodeOutcome.Rejected; }
                int pri = 0;
                var tc = dc.Truth;
                if (tc != null && tc.abilities != null && tc.abilities.Length > 0 && tc.abilities[0] != null) pri = tc.abilities[0].priority;
                if (pri < 0 || pri > 3) { why = "ca320 调度：ability[0].priority=" + pri + " 不是合法 ActionPriority 道号"; return AtomRowDecodeOutcome.Rejected; }
                var p = new AtomFollowUp410SchedulePayload { Priority = pri };
                if (lg.damage != null && !PilotTruthDamageNeutral(lg.damage)) { p.DormantDamageMin = lg.damage.minDamage; p.DormantDamageMax = lg.damage.maxDamage; }
                row.Payload = p;
                return AtomRowDecodeOutcome.Accepted;
            }

            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                if (ec == null || ec.Ctx == null || ec.Step == null || ec.Card == null) return 0;
                var ctx = ec.Ctx; var by = ec.By ?? (AtomFollowUp410LogRoot + "·ca320");
                var payload = ec.Step.Payload as AtomFollowUp410SchedulePayload;
                if (payload == null) { ctx.Log(by + "：ca320 followAfterResolution 载荷缺失 ⇒ 不排票据（不计命中）"); return 0; }
                var targets = ec.Targets;
                if (targets == null || targets.Count == 0 || targets[0] == null)
                {
                    ctx.Log(by + "：ca320 followAfterResolution（EventCtx.FollowUpSchedule）⇒ 无合法入队目标（chosen=null）⇒ ⛔ 不排票据、不掷骰、不改状态（原版 targetCard=空时 410 无候选可判）");
                    return 0;
                }
                var t = targets[0];
                int seat = -1;
                try { seat = OwnerOf(ctx, t); } catch { seat = -1; }
                var lane = (ActionPriority)payload.Priority;
                var tk = new AtomFollowUp410Ticket
                {
                    Seq = ++_atomFollowUp410TicketSeq, Card = ec.Card, Owner = ec.Owner, Target = t, TargetSeat = seat,
                    Priority = payload.Priority, Lane = lane, AbilityIndex = AtomFollowUp410FollowAbilityIndex,
                };
                string label = "followup410:" + (ec.Card.Name ?? ec.Card.Id ?? "?") + "#" + tk.Seq;
                bool ok = EnqueueAbility(ctx, lane, label, () => AtomFollowUp410ResolveTicket(ctx, tk), actor: null);
                if (!ok)
                {
                    ctx.Log(by + "：ca320 followAfterResolution ⇒ 票据入队失败（EnqueueAbility=false）⇒ 不排程、不重试；目标=" + (t.Name ?? "?") + "#" + t.InstanceId);
                    return 0;
                }
                AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraScheduled, 1);
                ctx.Log(by + "：ca320 followAfterResolution（EventCtx.FollowUpSchedule · 调度卡=「" + (ec.Card.Name ?? ec.Card.Id ?? "?") + "」· 入队目标=「" + (t.Name ?? "?") + "」#inst" + t.InstanceId + " seat=" + seat + " · priority=" + payload.Priority + " ⇒ 道 " + lane + "）⇒ 票据 #" + tk.Seq + " 入队（label=" + label + "）：只排程、⛔ 非立即结算，待前段动作结算完成/出队后由泵点发 trigger410；休眠 damage 残块 " + payload.DormantDamageMin + ".." + payload.DormantDamageMax + " 只入闸不施加");
                return 1;
            }
        }

        // ── 出队体：410 当拍过 TruthAbilityGate，通过才解码执行 410 ability 的行 ──────────────────────────────────────
        internal static void AtomFollowUp410ResolveTicket(BattleContext ctx, AtomFollowUp410Ticket tk)
        {
            if (ctx == null || tk == null || tk.Card == null) return;
            AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraDequeued, 1);
            string cid = tk.Card.Id ?? "?";
            string byRoot = AtomFollowUp410LogRoot + "·" + cid;
            string byF = byRoot + "·followup410";
            ctx.Log(byF + "：票据 #" + tk.Seq + " 出队（原版 ActionType58/priority=" + tk.Priority + " 道=" + tk.Lane + "）⇒ 此刻发 trigger410：this=acting=调度卡「" + (tk.Card.Name ?? cid) + "」，target=入队目标「" + (tk.Target != null ? tk.Target.Name : "null") + "」" + (tk.Target != null ? "#inst" + tk.Target.InstanceId : "") + "（同实例引用）");
            var tc = CardAbilitiesTruth.Find(cid);
            if (tc == null || tc.abilities == null || tc.abilities.Length <= tk.AbilityIndex || tc.abilities[tk.AbilityIndex] == null)
            {
                AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGateUnsupported, 1);
                ctx.Log(byF + "：truth/ability[" + tk.AbilityIndex + "] 缺失 ⇒ 410 不结算（保守：不治疗、不改状态）");
                return;
            }
            var ab1 = tc.abilities[tk.AbilityIndex];
            // 载体 = 本次打出的那一份牌（此刻已在施放方弃牌堆）；只读预览，不消耗实例号、不写 inst。
            CardInstance inst = AtomFollowUp410FindCemeteryInstance(ctx, tk.Owner, tk.Card);
            UnitState carrier = null;
            if (inst != null)
            {
                try { carrier = new UnitState(inst, false); } catch { carrier = null; }
            }
            int? targetSide = tk.TargetSeat >= 0 ? (int?)tk.TargetSeat : null;
            var trig = new TruthAbilityTriggerContext
            {
                TriggerNumber = AtomFollowUp410Trigger, Keyword = "followupresolution", OwnerSeat = tk.Owner, Slot = -1,
                ActingCard = carrier, TargetCard = tk.Target, ActingSide = tk.Owner, TargetSide = targetSide,
            };
            GateResult g;
            try { g = TruthAbilityGate.Evaluate(ctx, carrier, ab1, trig); }
            catch (Exception e)
            {
                AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGateUnsupported, 1);
                ctx.Log(byF + "：TruthAbilityGate.Evaluate 抛 " + e.GetType().Name + "：" + e.Message + " ⇒ 410 不结算（保守：不治疗）");
                return;
            }
            if (g == null || g.Verdict == GateVerdict.Unsupported)
            {
                AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGateUnsupported, 1);
                ctx.Log(byF + "：CanTriggerAbility(410) 判不了（Unsupported）：" + (g != null ? g.Reason : "gate null") + " ⇒ 保守不结算（⛔ 不把判不了当通过；已认领封闭形不应到达此支）");
                return;
            }
            if (g.Verdict == GateVerdict.Reject)
            {
                AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGateReject, 1);
                ctx.Log(byF + "：CanTriggerAbility(410) 拒绝（" + (g.Reason ?? "criteria 不满足") + "）⇒ 本条 trigger410 不触发：整条 410 ability 不结算（原版 RawCardScript.TriggerAbilities → CanTriggerAbility=false ⇒ 不触发、不治疗、不发触发信号）；目标「" + (tk.Target != null ? tk.Target.Name : "null") + "」health=" + (tk.Target != null ? tk.Target.Health : -999) + " alive=" + (tk.Target != null && tk.Target.IsAlive) + " 走原死亡流程");
                return;
            }
            // ── Pass：解码 410 ability 的行（同一内核解码器；编译期/投影期已验可解码；此处再解一次保证与当刻注册表一致）──
            string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
            List<AtomRowComposerRowPlan> rows; string dw;
            if (!AtomComposerDecodeRowList(tk.Card, tc, tk.AbilityIndex, cid, display, out rows, out dw) || rows == null || rows.Count == 0)
            {
                AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGateUnsupported, 1);
                ctx.Log(byF + "：闸已通过但 410 行列表解码失败（" + (dw ?? "?") + "）⇒ 整 ability 不执行（⛔ 不半执行）");
                return;
            }
            // 目标预解（全部行先解齐，任一不接受 ⇒ 整 ability 不执行）
            var table = new List<UnitState>[rows.Count];
            for (int k = 0; k < rows.Count; k++)
            {
                var st = rows[k];
                if (st == null || st.TargetAdapter == null || st.Handler == null) { AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGateUnsupported, 1); ctx.Log(byF + "：410 行[" + k + "] 绑定不完整 ⇒ 整 ability 不执行"); return; }
                var rc = new AtomRowTargetResolveContext
                {
                    Ctx = ctx, Owner = tk.Owner, Card = tk.Card, Plan = null, Step = st, StepIndex = k, Chosen = tk.Target, Binding = null,
                    Role = st.Handler.TargetRole, CommitRandom = true, Resolved = table,
                };
                AtomRowTargetResolution res;
                try { res = st.TargetAdapter.Resolve(rc); } catch { res = null; }
                if (res == null || !st.TargetAdapter.AcceptsTargetStatus(res.Status))
                {
                    AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGateUnsupported, 1);
                    ctx.Log(byF + "：410 行[" + k + "]（" + st.Kind + "）目标预解状态=" + (res == null ? "null" : res.Status.ToString()) + " ⇒ 整 ability 不执行（⛔ 不半执行、不掷骰）");
                    return;
                }
                table[k] = res.Targets ?? new List<UnitState>();
            }
            AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraGatePass, 1);
            ctx.Log(byF + "：CanTriggerAbility(410) 通过（载体在墓地/在场 ctx50 ✓；" + (g.FieldsRead != null && g.FieldsRead.Length > 0 ? "读闸字段 " + string.Join(",", g.FieldsRead) : "无附加条件闸") + "）⇒ 执行 410 ability[" + tk.AbilityIndex + "] 共 " + rows.Count + " 行（this=acting=「" + (tk.Card.Name ?? cid) + "」，target=「" + (tk.Target != null ? tk.Target.Name : "null") + "」）");
            string sourceName = string.IsNullOrEmpty(tk.Card.Name) ? cid : tk.Card.Name;
            string castToken = AtomExecLedger.NextToken(AtomExecChannels.Kernel, cid);   // 历史口径：借内核 atomv23 序号
            int totalHits = 0;
            for (int k = 0; k < rows.Count; k++)
            {
                var st = rows[k];
                AtomFollowUp410Ledger.Steps++;
                string by = byRoot + "·f" + k;
                var ec = new AtomRowExecuteContext
                {
                    Ctx = ctx, Owner = tk.Owner, Card = tk.Card, Plan = null, Step = st, StepIndex = k, Targets = table[k], By = by, ByRoot = byRoot,
                    SourceName = sourceName, CastToken = castToken, Frame = null, Binding = null,
                };
                int h = st.Handler.ExecuteRow(ec);
                AtomExecKernel.NoteDirectStep(AtomExecAtomKindOf(st), h);   // 内核 steps/hits 及逐原子统计（不增内核 runs/declined，沿用旧口径）
                if (h > 0) AtomFollowUp410Ledger.AddExtra(AtomFollowUp410ExtraFollowHits, h);
                totalHits += h;
            }
            AtomExecKernel.Hits += totalHits;
            ctx.Log(byF + "：trigger410 出队结算完成 " + rows.Count + " 步（fired=" + totalHits + "；" + AtomRowComposerCountersText() + "）");
        }

        /// <summary>在施放方弃牌堆里找本次打出的那一份实例（PlayTacticBodyDeferred 在正文队列体末尾 ps.Discard.Add(inst)）。优先同一 CardDef 引用，其次同 id 取最新。</summary>
        static CardInstance AtomFollowUp410FindCemeteryInstance(BattleContext ctx, int owner, CardDef card)
        {
            if (ctx == null || ctx.Players == null || card == null || owner < 0 || owner >= ctx.Players.Length) return null;
            var ps = ctx.Players[owner];
            var d = ps != null ? ps.Discard : null;
            if (d == null) return null;
            for (int i = d.Count - 1; i >= 0; i--) { var x = d[i]; if (x != null && ReferenceEquals(x.Card, card)) return x; }
            string id = card.Id;
            if (!string.IsNullOrEmpty(id))
                for (int i = d.Count - 1; i >= 0; i--) { var x = d[i]; if (x != null && x.Card != null && string.Equals(x.Card.Id, id, StringComparison.Ordinal)) return x; }
            return null;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  入口帧 · trigger0_tactic_followup410（普通战术正文：trigger0 行以 ca320 结尾 + 同卡 trigger410 ctx50 后续 ability）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomFollowUp410TacticFrame : AtomRowEntryFrame
        {
            internal static readonly AtomFollowUp410TacticFrame Instance = new AtomFollowUp410TacticFrame();
            AtomFollowUp410TacticFrame() { }

            internal override string FrameKey { get { return AtomFollowUp410FrameKey; } }
            /// <summary>130：晚于全部既有战术正文帧（costchange -20 / selfbuff -10 / tactic0 0 / buffothers 5,6 / LineC 100 / utility 100 / atommix 120）⇒ 旧认领面逐字优先。</summary>
            internal override int Order { get { return 130; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc) { return card != null && tc != null && !string.IsNullOrEmpty(card.Id) && tc.abilities != null && tc.abilities.Length == 2; }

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
                if (tc.cardTraits != null && tc.cardTraits.Length != 0) { why = "卡级 cardTraits 非空（静态特性层不归本帧）"; return false; }
                if (tc.abilities == null || tc.abilities.Length != 2 || tc.abilities[0] == null || tc.abilities[1] == null) { why = "整卡 abilities 不是恰 2 条（trigger0 正文 + trigger410 后续）"; return false; }
                var ab0 = tc.abilities[0]; var ab1 = tc.abilities[1];
                // ── ability[0] · trigger0 ThisCardPlayed：头/闸中性；priority = 票据道号 ──
                if (ab0.trigger != 0) { why = "ability[0].trigger=" + ab0.trigger + "≠0"; return false; }
                if (ab0.triggerValue != 0 || ab0.abilityContext != 0 || ab0.randomAbilityChoice != 0) { why = "ability[0] 头 triggerValue/abilityContext/randomAbilityChoice=" + ab0.triggerValue + "/" + ab0.abilityContext + "/" + ab0.randomAbilityChoice + " 非全零"; return false; }
                if (ab0.priority < 0 || ab0.priority > 3) { why = "ability[0].priority=" + ab0.priority + " 不是合法 ActionPriority 道号"; return false; }
                if (!AtomRowComposerCriteriaStrictNeutral(ab0.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab0.targetCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab0.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab0.multiCountCriteria))
                { why = "ability[0] 带 ability 级 acting/target/board/multiCount 闸（trigger0 正文本帧只收无闸形）"; return false; }
                if (ab0.logic == null || ab0.logic.Length < 1) { why = "ability[0].logic 为空"; return false; }
                int n0 = ab0.logic.Length;
                for (int li = 0; li < n0; li++)
                {
                    var lg = ab0.logic[li];
                    if (lg == null) { why = "ability[0].logic[" + li + "] 为 null"; return false; }
                    bool isSched = lg.chosenAbility == AtomFollowUp410CaSchedule;
                    if (li == n0 - 1) { if (!isSched) { why = "ability[0] 末行 chosenAbility=" + lg.chosenAbility + "≠320（正文须以 followAfterResolution 调度行收尾）"; return false; } }
                    else if (isSched) { why = "ability[0].logic[" + li + "] 是 ca320 但不在末行（本版只收末尾单一调度行）"; return false; }
                }
                // ── ability[1] · trigger410 FollowUpResolution：ctx50；ability 级 acting/board/multiCount 中性；targetCriteria 过封闭闸形 ──
                if (ab1.trigger != AtomFollowUp410Trigger) { why = "ability[1].trigger=" + ab1.trigger + "≠410"; return false; }
                if (ab1.abilityContext != 50) { why = "ability[1].abilityContext=" + ab1.abilityContext + "≠50(InPlayOrCemetery)"; return false; }
                if (ab1.triggerValue != 0 || ab1.priority != 0 || ab1.randomAbilityChoice != 0) { why = "ability[1] 头 triggerValue/priority/randomAbilityChoice=" + ab1.triggerValue + "/" + ab1.priority + "/" + ab1.randomAbilityChoice + " 非全零"; return false; }
                if (!AtomRowComposerCriteriaStrictNeutral(ab1.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab1.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab1.multiCountCriteria))
                { why = "ability[1] 带 acting/board/multiCount 闸（本泵首版只收 targetCriteria 一道可判闸）"; return false; }
                string gw = AtomFollowUp410GateCriteriaWhy(ab1.targetCriteria);
                if (gw != null) { why = gw; return false; }
                if (ab1.logic == null || ab1.logic.Length < 1) { why = "ability[1].logic 为空"; return false; }

                AtomComposerEnsureKernel();
                string cid = tc.id ?? card.Id;
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                // ① trigger0 正文行：内核既有适配器/原子三态分派（EC40 = LineA.FixedDamage + EventCtx.FollowUpSchedule）
                List<AtomRowComposerRowPlan> rows0; string dw;
                if (!AtomComposerDecodeRowList(card, tc, 0, cid, display, out rows0, out dw) || rows0 == null) { why = "ability[0] 行列表不可解：" + (dw ?? "?"); return false; }
                if (rows0.Count != n0) { why = "ability[0] 内部 steps 数≠truth 行数"; return false; }
                var last = rows0[n0 - 1];
                if (last == null || !string.Equals(last.Kind, AtomFollowUp410ScheduleKind, StringComparison.Ordinal) || last.Target == null || !string.Equals(last.Target.Shape, AtomFollowUp410ShapeCa320, StringComparison.Ordinal))
                { why = "ability[0] 末行未由 EventCtx.FollowUpSchedule 解码（kind=" + (last != null ? last.Kind : "null") + "）"; return false; }
                for (int i = 0; i < n0 - 1; i++)
                {
                    var st = rows0[i];
                    if (st == null || st.Handler == null || st.TargetAdapter == null) { why = "ability[0] step" + i + " 绑定不完整"; return false; }
                    if (string.Equals(st.Kind, AtomFollowUp410ScheduleKind, StringComparison.Ordinal)) { why = "ability[0] step" + i + " 不应为调度原子"; return false; }
                }
                // ② trigger410 后续行：只收全部由 AtomHealHandler（ca20 固定治疗）解出的形状（首版竖切；其余原子后续波再开）
                List<AtomRowComposerRowPlan> rows1; string dw1;
                if (!AtomComposerDecodeRowList(card, tc, 1, cid, display, out rows1, out dw1) || rows1 == null) { why = "ability[1] 行列表不可解：" + (dw1 ?? "?"); return false; }
                if (rows1.Count != ab1.logic.Length) { why = "ability[1] 内部 steps 数≠truth 行数"; return false; }
                for (int i = 0; i < rows1.Count; i++)
                {
                    var st = rows1[i];
                    if (st == null || st.Handler == null || st.TargetAdapter == null) { why = "ability[1] step" + i + " 绑定不完整"; return false; }
                    bool fHeal = string.Equals(st.Kind, AtomRowComposerKindHeal, StringComparison.Ordinal) && st.Ca == 20;
                    bool fDestroy = string.Equals(st.Kind, LineAAtomDestroyKind, StringComparison.Ordinal) && st.Ca == 110;
                    if (!fHeal && !fDestroy) { why = "ability[1] logic[" + i + "] kind=" + (st != null ? st.Kind : "null") + "/ca" + (st != null ? st.Ca : -1) + " 不在本泵首版封闭形（只收 ca20 by AtomHealHandler 或 ca110 by LineA.Destroy）"; return false; }
                }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = rows0, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = 0, TriggerValue = 0, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.None, ActingCard = AtomRowActorSource.None,
                    },
                };
                return true;
            }

            /// <summary>运行期投影（只读 CardDef/CardDatabase/truth）：卡级 → TriggerAbilityIndices 全行 → TriggerAbilityRowsOf(0)/(410) → 全部 ability 的逐行 36 格 criteria/abilityDamage/heal/mana/summon/ability acting 列 → abilityLevelCriteria（ability 级 targetCriteria 镜像）→ unitConditions role=target 镜像 → abilityBuffs 旁表（handler 整卡钩）。
            /// 任一不符 ⇒ 本帧独立 Drift（同卡同因去重）+ 内核亦按框架口径记一次；整卡不认领零计数零状态。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                string why = AtomFollowUp410RuntimeProjectionCore(card, tc, plan);
                if (why != null) AtomFollowUp410NoteDrift(plan != null ? plan.CardId : (card != null ? card.Id : "?"), why);
                return why;
            }

            /// <summary>本帧自有调度：内核默认 PreResolveTargets（解析 trigger0 各行的入队目标表）→ 本 Dispatch（runs++/steps++/逐行 handler.ExecuteRow；EC40 = Hurt 2 → 排票据）。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                bool ok = AtomComposerDispatchRows(req, plan, resolved, out fired);
                if (ok) AtomFollowUp410Ledger.Runs++;
                return ok;
            }

            /// <summary>让路守卫：chosen 带 Synapse（突触复读）时与既有战术帧同口径交回旧路（零计数零状态；旧 RepeatTacticOnAdjacent 只认 ResolveOps）。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                if (req == null || req.Ctx == null || plan == null) return false;
                var chosen = req.Chosen;
                if (chosen != null && chosen.Has(KeywordTable.Synapse))
                {
                    req.Ctx.Log(AtomFollowUp410LogRoot + "·" + plan.CardId + "：chosen 带突触（Synapse）⇒ followup410 帧不认领、让回旧复读路（零计数、零状态、不排票据）");
                    return false;
                }
                return true;
            }
        }

        // ── 运行期投影核心（只读；与内置 trigger0_tactic 的通用审计体同口径，按多 ability + 410 后续行适配）──────────────
        static string AtomFollowUp410RuntimeProjectionCore(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
        {
            if (card == null || tc == null || tc.abilities == null || plan == null || plan.Steps == null || plan.Steps.Count == 0) return "内部 truth/steps 为空";
            if (tc.abilities.Length != 2 || tc.abilities[0] == null || tc.abilities[1] == null || tc.abilities[0].logic == null || tc.abilities[1].logic == null) return "内部 truth abilities 结构异常";
            var ab0 = tc.abilities[0]; var ab1 = tc.abilities[1];
            int n0 = ab0.logic.Length, n1 = ab1.logic.Length;
            if (plan.Steps.Count != n0) return "内部 steps 数≠truth trigger0 行数";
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
                var abq = tc.abilities[ai];
                if (abq == null || abq.logic == null) return "truth abilities[" + ai + "] 结构异常";
                for (int li = 0; li < abq.logic.Length; li++)
                {
                    var lg0 = abq.logic[li];
                    if (lg0 == null) return "truth abilities[" + ai + "].logic[" + li + "] 为 null";
                    expIdx.Add(ai + ":" + li + ":" + abq.trigger + ":" + abq.triggerValue + ":" + lg0.chosenAbility + ":" + lg0.playersAffected);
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
            // ③ TriggerAbilityRowsOf(0) / (410) 分别 = truth 对应 trigger 的全部行
            if (!AtomFollowUp410RowsMatch(card.TriggerAbilityRowsOf(0), tc, 0)) return "runtime TriggerAbilityRowsOf(0) 与 truth trigger0 行不一致（行数/Ab:Lg:Trigger:TriggerValue:Ca:Pa）";
            if (!AtomFollowUp410RowsMatch(card.TriggerAbilityRowsOf(AtomFollowUp410Trigger), tc, AtomFollowUp410Trigger)) return "runtime TriggerAbilityRowsOf(410) 与 truth trigger410 行不一致（行数/Ab:Lg:Trigger:TriggerValue:Ca:Pa）";
            // ④ 列存在性
            if (!card.AbilityTargetCriteriaVersioned) return "runtime abilityTargetCriteria 未知（旧表）";
            if (!card.HasAbilityDamage || !card.HasAbilityHeal || !card.HasAbilityManaBuff || !card.HasAbilitySummon) return "runtime 载荷列未知（旧表）";
            // 重新解码 410 行（纯读）以取 handler 钩
            List<AtomRowComposerRowPlan> rows1; string dw1;
            if (!AtomComposerDecodeRowList(card, tc, 1, plan.CardId, plan.Name, out rows1, out dw1) || rows1 == null) return "runtime trigger410 行解码失败：" + (dw1 ?? "?");
            if (rows1.Count != n1) return "runtime trigger410 内部 steps 数≠truth 行数";
            for (int ai = 0; ai <= tc.abilities.Length; ai++)
            {
                for (int li = 0; li < 8; li++)
                {
                    bool truthHas = ai < tc.abilities.Length && tc.abilities[ai] != null && tc.abilities[ai].logic != null && li < tc.abilities[ai].logic.Length && tc.abilities[ai].logic[li] != null;
                    var cs = card.AbilityTargetCriteriaAt(ai, li);
                    if (!truthHas)
                    {
                        if (cs != null) return "runtime 多出 abilityTargetCriteria(" + ai + "," + li + ")（truth 无此行）";
                        if (card.AbilityDamageAt(ai, li) != null) return "runtime 多出 abilityDamage(" + ai + "," + li + ")（truth 无此行）";
                        if (card.AbilityHealAt(ai, li) != null) return "runtime 多出 abilityHeal(" + ai + "," + li + ")（truth 无此行）";
                        if (card.AbilityManaBuffAt(ai, li) != null) return "runtime 多出 abilityMana(" + ai + "," + li + ")（truth 无此行）";
                        continue;
                    }
                    var lg = tc.abilities[ai].logic[li];
                    string cw = AtomCodex145RuntimeCriteriaWhy(cs, lg.targetCriteria, ai, li);
                    if (cw != null) return cw;
                    // abilityDamage：truth 每行都有投影行，逐格相等
                    var rd = card.AbilityDamageAt(ai, li);
                    var d = lg.damage;
                    int emin = d != null ? d.minDamage : 0, emax = d != null ? d.maxDamage : 0, etype = d != null ? d.damageType : 0, evo = d != null ? d.valueOptions : 0;
                    if (rd == null || rd.Ab != ai || rd.Lg != li || rd.Min != emin || rd.Max != emax || rd.Type != etype || rd.ValueOptions != evo)
                        return "runtime abilityDamage(" + ai + "," + li + ") 与 truth 投影不一致";
                    AtomRowComposerRowPlan st = ai == 0 ? AtomBuiltinFrameFindStep(plan.Steps, ai, li) : AtomBuiltinFrameFindStep(rows1, ai, li);
                    if (st == null || st.Handler == null) return "runtime 行(" + ai + "," + li + ") 无已绑定原子 handler";
                    var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = ai, LogicIndex = li };
                    string hp = st.Handler.RuntimeProjectionWhy(pc);
                    if (hp != null) return hp;
                    if (st.TargetAdapter != null) { string ap = st.TargetAdapter.RuntimeProjectionWhy(pc); if (ap != null) return ap; }
                    string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                    if (mp != null) return mp;
                }
            }
            // ⑤ abilityBuffs 旁表（truth 每行非中性 buff/handBuff 的投影镜像；handler 整卡钩，内置 AddStats 兼管）
            string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
            if (bw != null) return bw;
            // ⑥ 逐行 summon 投影（两 ability 全行；本封闭形全中性占位）
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab2 = tc.abilities[ai];
                for (int li = 0; li < ab2.logic.Length; li++)
                {
                    string sw = AtomSingleAddTraitRuntimeSummonWhy(card.AbilitySummonAt(ai, li), ab2.logic[li].summon, ai, li);
                    if (sw != null) return "v23 " + sw;
                }
            }
            // ⑦ abilityActingCriteria：本封闭形必须为空/零行（acting 闸未接）。abilityLevelCriteria：只允许 truth ability 级 targetCriteria 的运行期镜像。
            if (!card.AbilityActingCriteriaVersioned || card.AbilityActingCriteriaRowCount != 0) return "runtime abilityActingCriteria 非空/未知（本封闭形 acting 闸须全缺席）";
            for (int ai = 0; ai < tc.abilities.Length; ai++) if (card.AbilityActingCriteriaAt(ai) != null) return "runtime abilityActingCriteria[" + ai + "] 非空（本封闭形 acting 闸须全缺席）";
            if (!card.AbilityLevelCriteriaVersioned) return "runtime abilityLevelCriteria 未知（旧表）";
            int expLv = 0;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var abq = tc.abilities[ai];
                bool truthActive = abq != null && abq.targetCriteria != null && !AtomRowComposerCriteriaStrictNeutral(abq.targetCriteria);
                var got = card.AbilityLevelCriteriaAt(ai);
                if (truthActive) expLv++;
                if (!truthActive) { if (got != null) return "runtime abilityLevelCriteria(" + ai + ") 多出（truth ability 级 targetCriteria 中性/缺席）"; continue; }
                if (got == null) return "runtime abilityLevelCriteria(" + ai + ") 缺失（truth ability 级 targetCriteria 非中性）";
                string lw = AtomCodex145RuntimeCriteriaWhy(got, abq.targetCriteria, ai, -1);
                if (lw != null) return lw;
            }
            if (card.AbilityLevelCriteriaRowCount != expLv) return "runtime abilityLevelCriteria 行数=" + card.AbilityLevelCriteriaRowCount + "≠truth 非中性 ability 级 targetCriteria " + expLv;
            // ⑧ unitConditions：只放行卡级 AI 评分元数据 + role=target 条件投影行（必须与 truth conditionsFilter/excludeCondition 双向逐行吻合）
            if (!card.ConditionsVersioned || card.Conditions == null) return "runtime unitConditions 未知/空引用";
            var targetCondRows = new List<CardDef.ConditionSpec>();
            for (int i = 0; i < card.Conditions.Count; i++)
            {
                var cnd = card.Conditions[i];
                if (cnd == null) return "runtime unitConditions[" + i + "] 为空";
                if (AtomRowComposerIsScoringMetadata(cnd)) continue;
                if (string.Equals(cnd.Role, "target", StringComparison.Ordinal)) { targetCondRows.Add(cnd); continue; }
                return "runtime unitConditions[" + i + "] 非评分元数据行（ability=" + cnd.Ability + " logic=" + cnd.Logic + " role=" + (cnd.Role ?? "null") + " cond=" + cnd.Condition + "）⇒ 疑执行闸漂移";
            }
            string tcw = AtomRowComposerRuntimeTargetConditionsWhy(tc, targetCondRows);
            if (tcw != null) return tcw;
            return null;
        }

        static bool AtomFollowUp410RowsMatch(CardDef.TriggerAbilityIndexSpec[] rows, CardAbilitiesTruth.CardDto tc, int trigger)
        {
            var exp = new List<string>(8);
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai];
                if (ab == null || ab.trigger != trigger || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li];
                    if (lg == null) return false;
                    exp.Add(ai + ":" + li + ":" + ab.trigger + ":" + ab.triggerValue + ":" + lg.chosenAbility + ":" + lg.playersAffected);
                }
            }
            if (rows == null || rows.Length != exp.Count) return false;
            for (int i = 0; i < exp.Count; i++)
            {
                var rr = rows[i];
                if (rr == null) return false;
                string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                if (!string.Equals(rsig, exp[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        // ── 只读 ForTest 诊断（⛔ 生产侧别调）──────────────────────────────────────────────────────────────────
        /// <summary>ForTest：本帧对给定真值 DTO 的解码结果摘要（trigger0 行 kinds/shape/ca + 410 后续行 kinds）。返回 null=NotMine/Rejected。</summary>
        public static string AtomFollowUp410DecodeProbeForTest(CardAbilitiesTruth.CardDto tc, out string why)
        {
            why = null;
            if (tc == null) { why = "truth 为空"; return null; }
            AtomComposerEnsureKernel();
            var placeholder = tc.id != null ? new CardDef(tc.id, string.IsNullOrEmpty(tc.name) ? tc.id : tc.name, "tactic", "", "common", "Test", 0, 0, 0, 0) : null;
            if (placeholder == null) { why = "tc.id 为空"; return null; }
            AtomRowComposerPlan plan;
            if (!AtomFollowUp410TacticFrame.Instance.TryDecodeTruth(placeholder, tc, out plan, out why) || plan == null) return null;
            var sb = new StringBuilder();
            sb.Append("frame=" + plan.FrameKey + " trigger0Rows=" + plan.Steps.Count + "[");
            for (int i = 0; i < plan.Steps.Count; i++) { if (i > 0) sb.Append(","); var st = plan.Steps[i]; sb.Append("ab" + st.AbilityIndex + ".lg" + st.LogicIndex + ":ca" + st.Ca + ":" + st.Kind + ":" + (st.TargetShape ?? "?")); }
            sb.Append("]");
            List<AtomRowComposerRowPlan> rows1; string w1;
            if (AtomComposerDecodeRowList(placeholder, tc, 1, tc.id, string.IsNullOrEmpty(tc.name) ? tc.id : tc.name, out rows1, out w1) && rows1 != null)
            {
                sb.Append(" trigger410Rows=" + rows1.Count + "[");
                for (int i = 0; i < rows1.Count; i++) { if (i > 0) sb.Append(","); var st = rows1[i]; sb.Append("ab" + st.AbilityIndex + ".lg" + st.LogicIndex + ":ca" + st.Ca + ":" + st.Kind + ":" + (st.TargetShape ?? "?")); }
                sb.Append("]");
            }
            else sb.Append(" trigger410Rows=UNDECODABLE{" + (w1 ?? "?") + "}");
            return sb.ToString();
        }

        /// <summary>ForTest：对给定真值 DTO 解出 plan 后调用与生产同一 RuntimeProjectionWhy（含本帧独立 Drift 记账）。返回 null=吻合；planWhy 非空=truth 不属本帧。</summary>
        public static string AtomFollowUp410RuntimeProbeForTest(CardDef card, CardAbilitiesTruth.CardDto tc, out string planWhy)
        {
            planWhy = null;
            if (card == null || tc == null) { planWhy = "card/truth 为空"; return null; }
            AtomComposerEnsureKernel();
            AtomRowComposerPlan plan;
            if (!AtomFollowUp410TacticFrame.Instance.IsEligible(card, tc) || !AtomFollowUp410TacticFrame.Instance.TryDecodeTruth(card, tc, out plan, out planWhy) || plan == null) return null;
            return AtomFollowUp410TacticFrame.Instance.RuntimeProjectionWhy(card, tc, plan);
        }
    }
}
