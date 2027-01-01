// StructuredAbility_AtomComposer_EntryFrames_EventTriggers.cs — 会话511 · Wave3 · 线 frames「通用触发帧注册表」骨架（trigger690 Teleport / trigger240 WhileInPlayVariable）
//
// ── 这是什么（只加通用能力；无卡号白名单/无卡号分支；不改内置帧/旧 lane/旧 owner 原表/truth）────────────────────────────
//   把「兵种关键词类触发时机」做成标准的 `AtomRowEntryFrame` 注册项（与 trigger0_tactic / trigger605_faith / trigger600_spiritstone 同一扩展点）：
//     · AtomTriggerEventFrameBase —— 事件型触发帧公共基类：Order=100（排在全部既有帧之后）、ParticipatesInTacticBodyCompile=false
//         （⛔ 不进 TryExecuteStructuredAtomTactic / StructuredAtomOwnsRowComposerTacticForTest / 快照；只由本帧自己的触发入口编译执行）。
//         行列表复用内核 `AtomComposerDecodeRowList`（目标适配器 + 原子 handler 三态分派，不另写解码器）；执行走基类默认
//         PreResolveTargets（逐行 TargetAdapter.Resolve → 唯一共享契约 ResolveUnitTargets）/ TryPayGate(no-op) / Dispatch（AtomComposerDispatchRows）。
//     · AtomTrigger690TeleportFrame   FrameKey="trigger690_teleport"           TriggerKind=690  Keyword="teleport"
//     · AtomTrigger240WhileInPlayVariableFrame FrameKey="trigger240_whileinplayvariable" TriggerKind=240 Keyword="whileinplayvariable"
//   注册：V24_LineC 槽尾追加 `RegisterRowComposerTriggerFrames();`（本文件提供；幂等；重复键被内核忽略）。
//
// ── 原版第一权威（d:/2/tools/decomp_full，本轮实读；只读复核，不改锚点表）──────────────────────────────────────────────────
//   【690 Teleport】
//     · RawCardScript__OnCardPlayedWithTarget.c:80-86：`if (CardScript__IsTheSameTurnDrawn(param_3)) RawCardScript__TriggerAbilities(raw,0x2b2,param_2,param_3,param_4,param_5,…)`
//       —— 0x2b2 = 690；只有当回合从牌库抽到的那份牌被打出时才在「刚打出的那张卡的 raw」上发 690。没有付费、没有扣款。
//     · CardScript__TriggerTeleport.c:14-17：`RawCardScript__OnTrigger(raw, 0x2b2, *(this+600), this, this, this, 0)` —— thisCard = actingCard = targetCard = 该单位自己。
//     · CardScript__ShouldTriggerTeleport.c:11-26：先 `RawCardScript__HasDefaultTrait(raw, 0x4ce=1230 teleport)`，再比 `card+0x310 == *(drawRecord+0x3f8)` 的当回合抽牌计数。
//     · RawCardScript__TriggerAbilities.c:199-265：逐个 ability 调 CardAbility__CanTriggerAbility(ability, trigger, bm, thisCard, actingCard, targetCard, …)；
//       通过者 RawCardScript__TriggerAbility(raw, ability, …)；`ability+0x40`（logic 列表）非空且 trigger!=0x19a 时逐个 AbilityLogic__PlayAbility(logic, bm, abilityData, trigger, 0)。
//     · CardAbility__CanTriggerAbility.c:71-73 `ability.trigger != trigger ⇒ 0`；690 不在 0/0x50/0x91/0xdc/500/600/0x25d 特判内 → :126-141 通用支：
//       `IsRightContext(ability, thisCard)` → `CheckIfMeetsCriteria(thisCard, actingCard, targetCard, ability.actingCardCriteria)` → `…(thisCard, targetCard, targetCard, ability.targetCriteria)` → `BoardAnalysis.MeetsCriteria(bm, ability.boardCriteria, thisCard, actingCard, targetCard, …)`。
//     · RawCardScript__TriggerAbility.c:25-32：`AbilityData__SetNewData(abilityData, thisCard=param_4, actingCard=param_5, targetCard=param_6, isPlayerTurn, trigger, …)`；
//       :34-54 只有 trigger==0x14 置 +0x40、trigger==0xf0 置 +0x41、trigger==600 且 thisCard==actingCard 才 `PlayerManager__UseMana(pm, ability.triggerValue, 5, 0, 0)` ⇒ 690 无扣费、无门槛。:73-105 按 logic 表序（randomAbilityChoice 才随机取一）逐条 PlayAbility。
//     ⇒ 帧语义结论：690 是「一次性事件帧」；承载者 this=acting=被传送单位自身；无付费；只结算 truth `abilities[ai].trigger==690` 的 ability；targetCard=自身只影响 acting/target 闸判定（live 7 卡这些闸全缺席）。
//     ⇒ 引擎既有等价触发点：RuleCore.cs:4332-4349（PlayCard 内 `inst.DrawnThisTurn && unit.Card.Has(KeywordTable.Teleport)` → `FireTriggerAt(ctx, unit, KeywordTable.Teleport, p, slot)` → 队列体）。
//   【240 WhileInPlayVariable】
//     · CardScript__UpdateWhileInPlay.c:14-20：`RawCardScript__UpdateWhileInPlay(raw, *(this+600), this, param_2 ? this : 0, 0)`（actingCard 取决于调用方给的刷新档）。
//     · RawCardScript__UpdateWhileInPlay.c:12-17：先 `TriggerAbilities(raw, 0x14=20, …)` 再 `TriggerAbilities(raw, 0xf0=240, …)`；targetCard=0。
//     · RawCardScript__TriggerAbilities.c:207-219：trigger==0xf0 且 `CanTriggerAbility==false` 且 `ability.trigger==0xf0` ⇒ `BattleManager__RemoveExtrinsicEffectsFrom(param_3, param_4, 1)`（先摘 extrinsic）；通过者才 TriggerAbility。
//     · RawCardScript__TriggerAbility.c:38-41：trigger==0xf0 ⇒ `abilityData+0x41 = 1`（WhileInPlayVariable 档标记）；:58-63 该档不播 PlayTriggerTraitAnim。
//     · BattleManagerSupport__BroadcastWhileInPlay.c:24-53 攻击方在场单位逐个（`IsInPlay ∧ HasWhileInPlayAbility`）→ `CardScript__UpdateWhileInPlay(card)`；:54-81 当前行动方手牌；:82-117 另一方手牌（排除 param_3/param_4）→ `UpdateWhileInPlay(card, param_2)`。
//     ⇒ 帧语义结论：240 不是一次性事件，而是「每个动作边界/广播周期先摘旧 extrinsic、再按当前局面重算重加」的持续档（同一动作可反复评估/摘除）；且含 在手牌档（truth abilityContext=10）与 extrinsic/extrinsicVariable 标记。
//       ⛔ 不能塞进一次性 FireTriggerAt 事件帧（会重复施加/漏摘除/破坏到期）；本轮只登记骨架帧并逐卡分诊，不认领任何 240 卡。
//
// ── 旧关键词 lane 冻结优先（不抢已由旧路处理的卡）────────────────────────────────────────────────────────────────────
//   `AtomTriggerLegacyOwnerPreempts(card, keyword, chosen)` = FireTriggerAt:12982 structuredPilotOwned 同一张旧 owner 表（仅取纯卡面判据；ctx 判据见
//   `AtomTriggerFramesHandlesKeyword` 的完整旧表）。凡是旧 pilot / DH / StatCostBuff / TimedStatBuff / CostBuff / TraitBuff(含 W71 aura) / ManaHandBuff /
//   DrawDeck / ActiveDamage / Control / Rally97 已登记该卡的，本帧一律不认领（TryDecodeTruth 直接 false + why 标旧 owner）。
//   live truth trigger690 7 卡中旧 owner 已认领 3 卡（DA17/DA30/DA67）⇒ 本帧排除；其余 4 卡由内核已注册目标适配器/原子 handler 三态分派评估。
//
// ── 本轮落地级别（诚实口径；详见报告 _tmp_view/s511_agents/frames/报告.md）──────────────────────────────────────────────
//   L1-骨架 + 只读分诊：两个帧已注册进 AtomRowEntryFrame 注册表；690 帧的 TryDecodeTruth 是「真解码」（复用内核 AtomComposerDecodeRowList +
//   全部已注册适配器/handler，封闭头部闸 + 旧 owner 让路 + 运行期投影核对），但 live truth 的 4 张非旧 lane 690 卡在现有适配器/原子下均不能整卡闭合 ⇒
//   自然认领 0 卡 0 行；因此**未改 RuleCore.cs / StructuredAbilityPilot.cs 热路接线**（无需接线即零行为变化；接线步骤见报告）。
//   240 帧 TryDecodeTruth 为骨架封闭拒绝（永远 false，零计数零 Drift）；`AtomTrigger240RowTriageForTest` 只读调用内核行解码给出逐卡根因（不认领、不执行、不计数）。
// =====================================================================================================================
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ── 常量 ───────────────────────────────────────────────────────────────────────────────────────────
        internal const string AtomTrigger690FrameKey = "trigger690_teleport";
        internal const string AtomTrigger240FrameKey = "trigger240_whileinplayvariable";
        internal const string AtomTrigger690Keyword = "teleport";
        internal const string AtomTrigger240Keyword = "whileinplayvariable";
        internal const int AtomTrigger690Number = 690;
        internal const int AtomTrigger240Number = 240;
        /// <summary>原版 `CardScript__ShouldTriggerTeleport.c:13` `HasDefaultTrait(raw, 0x4ce)` = 印刷特性 teleport 1230。</summary>
        internal const int AtomTriggerTeleportTraitNumber = 1230;

        // ── 独立计数（⛔ 不读写内置 9 字段 / 线 A/B/C 既有计数）──────────────────────────────────────────────────
        static int _atomTriggerFramesAttempts, _atomTriggerFramesRuns, _atomTriggerFramesSteps, _atomTriggerFramesHits, _atomTriggerFramesDeclined, _atomTriggerFramesDrift;
        static int _atomTriggerFramesCastSeq;
        static readonly HashSet<string> _atomTriggerFramesDriftNoted = new HashSet<string>(StringComparer.Ordinal);
        public static int AtomTriggerFramesAttemptsForTest { get { return _atomTriggerFramesAttempts; } }
        public static int AtomTriggerFramesRunsForTest { get { return _atomTriggerFramesRuns; } }
        public static int AtomTriggerFramesStepsForTest { get { return _atomTriggerFramesSteps; } }
        public static int AtomTriggerFramesHitsForTest { get { return _atomTriggerFramesHits; } }
        public static int AtomTriggerFramesDeclinedForTest { get { return _atomTriggerFramesDeclined; } }
        public static int AtomTriggerFramesDriftForTest { get { return _atomTriggerFramesDrift; } }
        public static void ResetAtomTriggerFramesForTest()
        {
            _atomTriggerFramesAttempts = 0; _atomTriggerFramesRuns = 0; _atomTriggerFramesSteps = 0; _atomTriggerFramesHits = 0; _atomTriggerFramesDeclined = 0; _atomTriggerFramesDrift = 0; _atomTriggerFramesCastSeq = 0;
            _atomTriggerFramesDriftNoted.Clear();
        }

        // ── 注册（由 V24_LineC 槽尾调用一次；幂等）────────────────────────────────────────────────────────────
        /// <summary>通用触发帧注册：trigger690 Teleport（真解码骨架）/ trigger240 WhileInPlayVariable（封闭拒绝骨架）。</summary>
        internal static void RegisterRowComposerTriggerFrames()
        {
            // 会话512 续：通用「在场载体作用域 ta10」目标适配器（只认 trigger690 行；排在既有适配器之后，ta10 clean 无 includeSelf 形仍归 ta10_allfiltered_clean 先认领）。
            AtomComposerRegisterTargetAdapter(AtomTriggerCarrierTa10Adapter.Instance);
            AtomComposerRegisterEntryFrame(AtomTrigger690TeleportFrame.Instance);
            AtomComposerRegisterEntryFrame(AtomTrigger240WhileInPlayVariableFrame.Instance);
        }

        // ── 公共基类 ─────────────────────────────────────────────────────────────────────────────────────
        internal abstract class AtomTriggerEventFrameBase : AtomRowEntryFrame
        {
            internal override int Order { get { return 100; } }
            internal override bool ParticipatesInTacticBodyCompile { get { return false; } }
            internal override bool RequiresPayment { get { return false; } }
            internal abstract string Keyword { get; }
            internal virtual bool IsEventTrigger { get { return true; } }
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc)
            {
                return card != null && tc != null && !string.IsNullOrEmpty(card.Id) && tc.abilities != null && tc.abilities.Length > 0;
            }
        }

        /// <summary>truth 卡面是否带印刷 teleport 特性 1230（`CardDef` cardTraits `_trait`）。纯读。</summary>
        internal static bool AtomTriggerTruthHasTrait(CardAbilitiesTruth.CardDto tc, int traitNumber)
        {
            if (tc == null || tc.cardTraits == null) return false;
            for (int i = 0; i < tc.cardTraits.Length; i++)
            {
                var tt = tc.cardTraits[i];
                if (tt != null && tt._trait == traitNumber) return true;
            }
            return false;
        }

        /// <summary>旧关键词 lane 冻结优先（纯卡面判据子集 = FireTriggerAt:12982 `structuredPilotOwned` 里的非 ctx 项；chosen 只在 Control ta30 用，可传 null）。
        /// 返回命中的旧 owner 名；null = 无旧 owner 登记该卡 ⇒ 可交新帧评估。⛔ 不调任何有副作用的函数。</summary>
        internal static string AtomTriggerLegacyOwnerPreempts(CardDef card, string keyword, UnitState chosen)
        {
            if (card == null || string.IsNullOrEmpty(keyword)) return null;
            if (StructuredPilotOwnsKeyword(card, keyword)) return "StructuredPilot";
            if (StructuredDamageHealOwnsKeyword(card, keyword)) return "StructuredDamageHeal";
            if (StructuredStatCostBuffOwnsKeyword(card, keyword)) return "StructuredStatCostBuff";
            if (StructuredTimedStatBuffOwnsKeyword(card, keyword)) return "StructuredTimedStatBuff";
            if (StructuredCostBuffOwnsKeyword(card, keyword)) return "StructuredCostBuff";
            if (StructuredTraitBuffOwnsKeyword(card, keyword)) return "StructuredTraitBuff";
            if (StructuredManaHandBuffOwnsKeyword(card, keyword)) return "StructuredManaHandBuff";
            if (StructuredDrawDeckOwnsKeyword(card, keyword)) return "StructuredDrawDeck";
            if (StructuredActiveDamageOwnsKeyword(card, keyword)) return "StructuredActiveDamage";
            if (StructuredControlClaimsKeyword(card, keyword, chosen)) return "StructuredControl";
            if (StructuredRally97OwnsKeyword(card, keyword)) return "StructuredRally97";
            return null;
        }

        /// <summary>未来接线用只读门：该单位此刻的 keyword 触发是否由本注册表的新事件帧认领（旧 lane 优先；需真题解码 + 运行期投影全过）。
        /// 本轮 live truth 自然认领 0 ⇒ 恒 false；⛔ 不记 Drift、不计数、不改状态。</summary>
        internal static bool AtomTriggerFramesHandlesKeyword(BattleContext ctx, UnitState u, string keyword, UnitState chosen, MobEvent300Snapshot mobEvent = null)
        {
            if (u == null || u.Card == null || string.IsNullOrEmpty(keyword)) return false;
            if (!string.Equals(keyword, AtomTrigger690Keyword, StringComparison.OrdinalIgnoreCase)) return false;
            if (AtomTriggerLegacyOwnerPreempts(u.Card, keyword, chosen) != null) return false;
            // ctx 相关旧 owner（FireTriggerAt:12982 其余项）——任一命中即旧 lane 已认领/已处理，本帧让路。
            if (StructuredGatedTraitHandlesKeyword(ctx, u, keyword, chosen)) return false;
            if (StructuredGatedControlR3HandlesKeyword(ctx, u, keyword, chosen)) return false;
            if (StructuredMob300HandlesKeyword(ctx, u, keyword, mobEvent)) return false;
            if (StructuredMob97HandlesKeyword(ctx, u, keyword, mobEvent)) return false;
            if (StructuredCodex145HandlesKeyword(ctx, u, keyword, chosen)) return false;
            if (StructuredGof79HandlesKeyword(ctx, u, keyword, chosen)) return false;
            if (StructuredAtomHandlesKeyword(ctx, u, keyword, chosen)) return false;
            var tc = CardAbilitiesTruth.Find(u.Card.Id);
            if (tc == null) return false;
            AtomRowComposerPlan plan; string why;
            if (!AtomTrigger690TeleportFrame.Instance.TryDecodeTruth(u.Card, tc, out plan, out why) || plan == null) return false;
            return AtomTrigger690TeleportFrame.Instance.RuntimeProjectionWhy(u.Card, tc, plan) == null;
        }

        /// <summary>未来接线入口（由 `ExecuteStructuredPilotKeyword` 在全部旧 owner 之后调用）：按关键词找本注册表的事件帧并执行。
        /// 返回 true = 已由新帧认领并结算（fired 为命中数，可为 0）；false = 不认领（零计数零状态，交回旧路）。本轮 live truth 恒 false。</summary>
        internal static bool AtomTriggerFramesTryExecuteKeyword(BattleContext ctx, UnitState carrier, string keyword, out int fired)
        {
            fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null || string.IsNullOrEmpty(keyword)) return false;
            if (!string.Equals(keyword, AtomTrigger690Keyword, StringComparison.OrdinalIgnoreCase)) return false;
            if (!AtomTriggerFramesHandlesKeyword(ctx, carrier, keyword, null)) return false;
            int owner = carrier.OwnerSeat;
            if (owner < 0 || owner > 1)
            {
                owner = -1; int slot;
                if (!FindUnit(ctx, carrier, out owner, out slot) || owner < 0) return false;
            }
            int f;
            bool ok = AtomTrigger690TeleportFrame.Instance.TryExecute(ctx, owner, carrier, out f);
            fired = f;
            return ok;
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  帧 1 · trigger690 Teleport（一次性事件；真解码 + 已注册适配器/原子三态分派）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomTrigger690TeleportFrame : AtomTriggerEventFrameBase
        {
            internal static readonly AtomTrigger690TeleportFrame Instance = new AtomTrigger690TeleportFrame();
            AtomTrigger690TeleportFrame() { }
            internal override string FrameKey { get { return AtomTrigger690FrameKey; } }
            internal override int TriggerKind { get { return AtomTrigger690Number; } }
            internal override string Keyword { get { return AtomTrigger690Keyword; } }

            /// <summary>640 实读形状闸：unit + truth 印刷 teleport(1230) + 至少一条 trigger==690 ability + 旧 owner 未登记。纯读。</summary>
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc)
            {
                if (!base.IsEligible(card, tc)) return false;
                if (tc.cardType != 0) return false;
                if (!AtomTriggerTruthHasTrait(tc, AtomTriggerTeleportTraitNumber)) return false;
                if (AtomTriggerLegacyOwnerPreempts(card, AtomTrigger690Keyword, null) != null) return false;
                return true;
            }

            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                if (card == null || string.IsNullOrEmpty(card.Id) || tc == null) { why = "card/truth 为空"; return false; }
                if (tc.cardType != 0) { why = "cardType=" + tc.cardType + "≠0(unit)（690 只收单位事件）"; return false; }
                if (!AtomTriggerTruthHasTrait(tc, AtomTriggerTeleportTraitNumber)) { why = "truth cardTraits 无 teleport(1230) 印刷特性"; return false; }
                string pre = AtomTriggerLegacyOwnerPreempts(card, AtomTrigger690Keyword, null);
                if (pre != null) { why = "旧关键词 lane 已登记本卡（" + pre + "，旧 owner 优先，新帧不抢）"; return false; }
                if (tc.abilities == null || tc.abilities.Length == 0) { why = "truth abilities 为空"; return false; }
                AtomComposerEnsureKernel();
                string cid = tc.id ?? card.Id;
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                var steps = new List<AtomRowComposerRowPlan>();
                int firstAi = -1; int firstTv = 0;
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab = tc.abilities[ai];
                    if (ab == null || ab.trigger != AtomTrigger690Number) continue;
                    if (ab.triggerValue != 0 || ab.priority != 0 || ab.randomAbilityChoice != 0 || ab.abilityContext != 0)
                    {
                        why = "ability[" + ai + "] 头 triggerValue/priority/randomAbilityChoice/abilityContext=" + ab.triggerValue + "/" + ab.priority + "/" + ab.randomAbilityChoice + "/" + ab.abilityContext + " 非全零（690 封闭形只收普通 Play 上下文）";
                        return false;
                    }
                    if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                    {
                        why = "ability[" + ai + "] 带 ability 级 acting/target/board/multiCount 闸（690 首版封闭形只收无闸形，闸求值未接）";
                        return false;
                    }
                    if (ab.logic == null || ab.logic.Length == 0) { why = "ability[" + ai + "] logic 为空"; return false; }
                    List<AtomRowComposerRowPlan> sub; string dw;
                    if (!AtomComposerDecodeRowList(card, tc, ai, cid, display, out sub, out dw) || sub == null)
                    {
                        why = "ability[" + ai + "] " + (dw ?? "行列表解码失败（已注册目标适配器/原子 handler 无法整 ability 闭合）");
                        return false;
                    }
                    for (int k = 0; k < sub.Count; k++) steps.Add(sub[k]);
                    if (firstAi < 0) { firstAi = ai; firstTv = ab.triggerValue; }
                }
                if (firstAi < 0 || steps.Count == 0) { why = "truth 无 trigger==690 的 ability（非本帧成员）"; return false; }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = AtomTrigger690Number, TriggerValue = firstTv, AbilityIndex = firstAi, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.CarrierUnit, ActingCard = AtomRowActorSource.CarrierUnit,
                    },
                };
                return true;
            }

            /// <summary>只读运行期投影：运行期卡仍为 truth 的 unit，且 `TriggerAbilityRowsOf(690)` 与 truth 全部 trigger==690 行逐项相等；steps 绑定完整。
            /// 不符 ⇒ 内核记一次 Drift + 整卡不认领（交回旧路）。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                if (card == null || tc == null || plan == null || plan.Steps == null || plan.Steps.Count == 0) return "内部 truth/steps 为空";
                if (card.CardType != tc.cardType || card.CardType != 0 || !card.IsUnit) return "runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth unit 不一致";
                var exp = new List<string>(8);
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab = tc.abilities[ai];
                    if (ab == null || ab.trigger != AtomTrigger690Number || ab.logic == null) continue;
                    for (int li = 0; li < ab.logic.Length; li++)
                    {
                        var lg = ab.logic[li];
                        if (lg == null) return "truth abilities[" + ai + "].logic[" + li + "] 为 null";
                        exp.Add(ai + ":" + li + ":" + ab.trigger + ":" + ab.triggerValue + ":" + lg.chosenAbility + ":" + lg.playersAffected);
                    }
                }
                var rows = card.TriggerAbilityRowsOf(AtomTrigger690Number);
                if (rows == null) return "runtime TriggerAbilityRowsOf(690) 未知（旧表）";
                if (rows.Length != exp.Count) return "runtime TriggerAbilityRowsOf(690) 行数=" + rows.Length + "≠truth " + exp.Count;
                for (int i = 0; i < exp.Count; i++)
                {
                    var rr = rows[i];
                    if (rr == null) return "runtime TriggerAbilityRowsOf(690)[" + i + "] 为空";
                    string rsig = rr.Ab + ":" + rr.Lg + ":" + rr.Trigger + ":" + rr.TriggerValue + ":" + rr.Ca + ":" + rr.Pa;
                    if (!string.Equals(rsig, exp[i], StringComparison.Ordinal)) return "runtime TriggerAbilityRowsOf(690)[" + i + "]=" + rsig + "≠truth " + exp[i];
                }
                for (int i = 0; i < plan.Steps.Count; i++)
                {
                    var st = plan.Steps[i];
                    if (st == null || st.Handler == null || st.TargetAdapter == null) return "steps[" + i + "] 绑定不完整";
                }
                return null;
            }

            /// <summary>通用执行入口（将来接线后由 ExecuteStructuredPilotKeyword 调用；本轮未接线）。真实执行前的运行期编译 + Drift 记账 + 内核帧执行链。</summary>
            internal bool TryExecute(BattleContext ctx, int owner, UnitState carrier, out int fired)
            {
                fired = 0;
                if (ctx == null || carrier == null || carrier.Card == null) return false;
                var tc = CardAbilitiesTruth.Find(carrier.Card.Id);
                if (tc == null) return false;
                _atomTriggerFramesAttempts++;
                AtomRowComposerPlan plan; string why;
                if (!IsEligible(carrier.Card, tc) || !TryDecodeTruth(carrier.Card, tc, out plan, out why) || plan == null) return false;
                string rwhy = RuntimeProjectionWhy(carrier.Card, tc, plan);
                if (rwhy != null)
                {
                    string key = plan.CardId + "|" + FrameKey + "|" + rwhy;
                    if (_atomTriggerFramesDriftNoted.Add(key)) { _atomTriggerFramesDrift++; UnityEngine.Debug.LogWarning("[B541ATOMTRIG] " + FrameKey + "「" + plan.CardId + "」运行期投影漂移（" + rwhy + "）⇒ 整卡回落旧路（零计数零半执行）。"); }
                    return false;
                }
                var req = new AtomRowExecutionRequest { Ctx = ctx, Owner = owner, Card = carrier.Card, Chosen = carrier };
                if (!PreExecutionGuard(req, plan)) return false;
                List<UnitState>[] resolved;
                if (!PreResolveTargets(req, plan, out resolved)) return false;
                string deny;
                if (!TryPayGate(req, plan, out deny)) return false;
                _atomTriggerFramesRuns++;
                bool ok = Dispatch(req, plan, resolved, out fired);
                _atomTriggerFramesHits += fired;
                return ok;
            }

            /// <summary>内核默认 Dispatch 已计 shared runs/steps；本帧额外步骤/空结果计数只读镜像（不影响旧计数语义）。</summary>
            internal override bool Dispatch(AtomRowExecutionRequest req, AtomRowComposerPlan plan, List<UnitState>[] resolved, out int fired)
            {
                bool ok = base.Dispatch(req, plan, resolved, out fired);
                if (ok)
                {
                    _atomTriggerFramesSteps += plan != null && plan.Steps != null ? plan.Steps.Count : 0;
                    if (fired == 0) _atomTriggerFramesDeclined++;
                }
                return ok;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  帧 2 · trigger240 WhileInPlayVariable（骨架：持续重算广播，本轮封闭拒绝；不认领任何卡）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class AtomTrigger240WhileInPlayVariableFrame : AtomTriggerEventFrameBase
        {
            internal static readonly AtomTrigger240WhileInPlayVariableFrame Instance = new AtomTrigger240WhileInPlayVariableFrame();
            AtomTrigger240WhileInPlayVariableFrame() { }
            internal override string FrameKey { get { return AtomTrigger240FrameKey; } }
            internal override int TriggerKind { get { return AtomTrigger240Number; } }
            internal override string Keyword { get { return AtomTrigger240Keyword; } }
            internal override bool IsEventTrigger { get { return false; } }

            /// <summary>仅 truth 带 trigger==240 ability 的卡（分诊入口）；⛔ 帧本身不认领。</summary>
            internal override bool IsEligible(CardDef card, CardAbilitiesTruth.CardDto tc)
            {
                if (!base.IsEligible(card, tc)) return false;
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab = tc.abilities[ai];
                    if (ab != null && ab.trigger == AtomTrigger240Number) return true;
                }
                return false;
            }

            /// <summary>封闭拒绝：240 是每动作边界的持续「先摘 extrinsic 再重加」广播（RawCardScript__UpdateWhileInPlay.c:17 + TriggerAbilities.c:207-219），
            /// 不是一次性事件；本轮没有通用 extrinsic 摘除/重算网关与 carrier 作用域记账（0 新存储红线）⇒ 永不产出 plan、零计数零 Drift。</summary>
            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null;
                why = "WhileInPlayVariable(240) 是持续重算广播（先 RemoveExtrinsicEffectsFrom 再重加），不是一次性事件帧；s511 仅注册骨架，未建模摘除/重算网关 ⇒ 封闭拒绝（交旧 Aura/TraitBuff/正文路）";
                return false;
            }

            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                return "trigger240 骨架帧不认领任何卡";
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        //  只读分诊（ForTest / 报告用；⛔ 不认领、不计数 runs/steps/hits、不记 Drift、不动状态/随机）
        // ════════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>Editor 程序集可见的只读门包装（本仓无 InternalsVisibleTo）：等价于将来接线时 `FireTriggerAt` 会问的 `AtomTriggerFramesHandlesKeyword`。
        /// 纯读、零计数、零 Drift；live truth 恒 false。</summary>
        public static bool AtomTriggerFramesHandlesKeywordForTest(BattleContext ctx, UnitState u, string keyword, UnitState chosen)
        {
            return AtomTriggerFramesHandlesKeyword(ctx, u, keyword, chosen);
        }

        /// <summary>Editor 程序集可见的 690 帧执行包装（将来接线后由 ExecuteStructuredPilotKeyword 调同一 TryExecute）。
        /// 未认领（owned=false）⇒ 0 次运行、零计数零状态；owned=true 才按内核帧链 PreResolve → TryPayGate → Dispatch 真执行。</summary>
        public static int AtomTrigger690TryExecuteForTest(BattleContext ctx, int owner, UnitState carrier, out bool owned, out int fired)
        {
            owned = false; fired = 0;
            if (ctx == null || carrier == null || carrier.Card == null) return 0;
            owned = AtomTriggerFramesHandlesKeyword(ctx, carrier, AtomTrigger690Keyword, null);
            if (!owned) return 0;
            int f;
            bool ok = AtomTriggerFramesTryExecuteKeyword(ctx, carrier, AtomTrigger690Keyword, out f);
            fired = f;
            return ok ? f : -1;
        }

        /// <summary>Editor 程序集可见：在场载体作用域 ta10 封闭形判定（纯读；null=放行，非 null=原因）。</summary>
        public static string AtomTriggerCarrierTa10CriteriaWhyForTest(CardAbilitiesTruth.CriteriaDto c)
        {
            return AtomTriggerCarrierTa10CriteriaWhy(c);
        }

        /// <summary>Editor 程序集可见：直接问载体 ta10 适配器对某行 truth 的分类结果（纯读；不经内核注册表分派）。
        /// 返回 "true|&lt;Shape&gt;" 或 "false|&lt;why&gt;"。用于证明它只认 trigger690 行。</summary>
        public static string AtomTriggerCarrierTa10ClassifyForTest(CardDef card, int abilityIndex, int logicIndex)
        {
            if (card == null) return "false|card 为空";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null || tc.abilities == null || abilityIndex < 0 || abilityIndex >= tc.abilities.Length) return "false|truth/ability 不存在";
            var ab = tc.abilities[abilityIndex];
            if (ab == null || ab.logic == null || logicIndex < 0 || logicIndex >= ab.logic.Length) return "false|logic 不存在";
            AtomRowTargetSpec spec; string why;
            bool ok = AtomTriggerCarrierTa10Adapter.Instance.TryClassify(tc, abilityIndex, logicIndex, ab.logic[logicIndex], out spec, out why);
            return ok && spec != null ? ("true|" + spec.Shape) : ("false|" + (why ?? "?"));
        }

        /// <summary>Editor 程序集可见：trigger690 帧对 live truth 解码出的行计划只读摘要（"ab{i}.lg{j}:ca{ca}|{Kind}|{TargetShape}"）；不认领/不计数/不记 Drift。</summary>
        public static string[] AtomTrigger690PlanForTest(CardDef card)
        {
            if (card == null) return new string[0];
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return new string[0];
            var f = AtomTrigger690TeleportFrame.Instance;
            if (!f.IsEligible(card, tc)) return new string[0];
            AtomRowComposerPlan plan; string why;
            if (!f.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return new string[0];
            var res = new string[plan.Steps.Count];
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                var st = plan.Steps[i];
                res[i] = "ab" + st.AbilityIndex + ".lg" + st.LogicIndex + ":ca" + st.Ca + "|" + (st.Kind ?? "?") + "|" + (st.TargetShape ?? "?");
            }
            return res;
        }

        /// <summary>已注册的触发帧键列表（按内核 Order 升序；ForTest）。</summary>
        public static string[] AtomTriggerFramesRegisteredForTest()
        {
            AtomComposerEnsureKernel();
            var list = new List<string>();
            for (int i = 0; i < _atomRowEntryFrameOrder.Count; i++)
            {
                var f = _atomRowEntryFrameOrder[i];
                if (f is AtomTriggerEventFrameBase) list.Add(f.FrameKey + "#" + f.TriggerKind + "#order" + f.Order + "#tacticBody=" + (f.ParticipatesInTacticBodyCompile ? 1 : 0));
            }
            return list.ToArray();
        }

        /// <summary>690 帧只读分诊：返回 "ACCEPTED|…" 或 "NOTMINE|&lt;why&gt;"（纯读；不记 Drift、不计数）。</summary>
        public static string AtomTrigger690DecodeWhyForTest(CardDef card)
        {
            if (card == null) return "NOTMINE|card 为空";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "NOTMINE|truth 不存在";
            AtomComposerEnsureKernel();
            var f = AtomTrigger690TeleportFrame.Instance;
            if (!f.IsEligible(card, tc))
            {
                string pre = AtomTriggerLegacyOwnerPreempts(card, AtomTrigger690Keyword, null);
                if (pre != null) return "LEGACY_PREEMPT|旧关键词 lane 已登记本卡（" + pre + "，旧 owner 优先，新帧不抢）";
                return "NOTMINE|IsEligible=false（非单位/无 teleport(1230) 印刷特性/无 truth abilities）";
            }
            AtomRowComposerPlan plan; string why;
            if (!f.TryDecodeTruth(card, tc, out plan, out why) || plan == null) return "NOTMINE|" + (why ?? "?");
            string rwhy = f.RuntimeProjectionWhy(card, tc, plan);
            if (rwhy != null) return "DRIFT|" + rwhy;
            return "ACCEPTED|abilities=" + plan.Steps.Count + " rows steps=" + plan.Steps.Count;
        }

        /// <summary>240 帧只读分诊：逐 trigger==240 ability 的头 + 内核行解码结果（纯读；帧本身永不认领）。
        /// 返回 "SKELETON|ab=… ctx=… | rows…" 形式，供报告列逐卡根因。</summary>
        public static string AtomTrigger240TriageForTest(CardDef card)
        {
            if (card == null) return "SKELETON|card 为空";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "SKELETON|truth 不存在";
            AtomComposerEnsureKernel();
            var f = AtomTrigger240WhileInPlayVariableFrame.Instance;
            if (!f.IsEligible(card, tc)) return "SKELETON|无 trigger240 ability";
            var sb = new StringBuilder();
            sb.Append("SKELETON|");
            bool first = true;
            for (int ai = 0; ai < tc.abilities.Length; ai++)
            {
                var ab = tc.abilities[ai];
                if (ab == null || ab.trigger != AtomTrigger240Number) continue;
                if (!first) sb.Append(" || ");
                first = false;
                string cardType = "type" + tc.cardType;
                sb.Append("ab" + ai + " " + cardType + " ctx" + ab.abilityContext + " tv" + ab.triggerValue + " pri" + ab.priority + " rand" + ab.randomAbilityChoice);
                if (ab.boardCriteria != null && !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria)) sb.Append(" +boardGate");
                if (ab.actingCardCriteria != null && !AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria)) sb.Append(" +actingGate");
                if (ab.targetCriteria != null && !AtomRowComposerCriteriaStrictNeutral(ab.targetCriteria)) sb.Append(" +abilityTargetGate");
                if (ab.logic == null || ab.logic.Length == 0) { sb.Append(" logicEmpty"); continue; }
                List<AtomRowComposerRowPlan> sub; string dw;
                if (AtomComposerDecodeRowList(card, tc, ai, tc.id ?? card.Id, string.IsNullOrEmpty(tc.name) ? card.Id : tc.name, out sub, out dw) && sub != null)
                    sb.Append(" rows=DECODABLE(" + sub.Count + ")");
                else
                    sb.Append(" rows=NOTDECODABLE{" + (dw ?? "?") + "}");
            }
            return sb.ToString();
        }

        /// <summary>全 live truth 扫描（只读）：给定卡池里带指定 trigger 的卡逐张分诊，按 cardId 升序。trigger 仅 690/240。
        /// ⛔ 不认领、不计数、不记 Drift、不掷骰。</summary>
        public static string[] AtomTriggerFramesScanForTest(List<CardDef> pool, int triggerKind)
        {
            if (triggerKind != AtomTrigger690Number && triggerKind != AtomTrigger240Number) return new string[0];
            AtomComposerEnsureKernel();
            var cards = new List<CardDef>();
            if (pool != null)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    var card = pool[i];
                    if (card == null || string.IsNullOrEmpty(card.Id)) continue;
                    var tc = CardAbilitiesTruth.Find(card.Id);
                    if (tc == null || tc.abilities == null) continue;
                    bool has = false;
                    for (int ai = 0; ai < tc.abilities.Length; ai++) { var ab = tc.abilities[ai]; if (ab != null && ab.trigger == triggerKind) { has = true; break; } }
                    if (has) cards.Add(card);
                }
            }
            cards.Sort(delegate (CardDef a, CardDef b) { return string.CompareOrdinal(a.Id, b.Id); });
            var res = new List<string>();
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                var tc = CardAbilitiesTruth.Find(card.Id);
                string name = tc != null ? tc.name : "";
                string line = triggerKind == AtomTrigger690Number ? AtomTrigger690DecodeWhyForTest(card) : AtomTrigger240TriageForTest(card);
                res.Add(card.Id + "\t" + name + "\t" + line);
            }
            return res.ToArray();
        }
    }
}
