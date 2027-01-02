// StructuredAbility_AtomComposer_UnifiedBodyFrame.cs — 会话517 · 基础框架 M1-04：唯一普通正文执行体 `AtomThisCardPlayedFrame`（注册键仍是 trigger0_tactic / Order=0）
//
// ── 一句话 ────────────────────────────────────────────────────────────────────────────────────────────────────
//   普通战术「打出」只有一个正文入口帧：TryDecodeTruth 只做**时机/整卡头闸绑定**，逐行交全局原子表（AtomComposerDecodeRowListCore 的三态分派），
//   执行走基类默认 AtomComposerDispatchRows（runs/steps/hits/declined/drift/逐原子/令牌全走 AtomExecLedger 的 kernel.v23 通道）。
//   ⛔ 本帧不为任何 ca/bt 组合写 if 链，不认卡号；新原子登记到全局表（来源模块声明 UnifiedBodyAtoms）即可被本帧调用，无需新入口帧。
//
// ── 两条路径（阶段1迁移期行为等价硬闸）────────────────────────────────────────────────────────────────────────
//   ① 旧窄形路径（逐字保留）：先问 `AtomTrigger0TacticFrame.Instance.TryDecodeTruth`（v23 原整卡闸：恰 1 ability trigger0、logic≥2、ta30/内置三原子等），
//      解码结果若**只**命中旧原子（不含任何新通用原子），直接沿用该 plan，仅把 plan.Frame 指回本帧（FrameKey 同为 trigger0_tactic）；
//      RuntimeProjectionWhy/PreExecutionGuard 复用旧类同一实现。⇒ 既有 v23 认领集合 76 卡/行为/日志/计数逐字不变。
//   ② 通用接管路径（为紧随其后的试点退役铺路；当前无新通用原子登记时恒不启动 ⇒ 零扩面）：
//      a) 时机/整卡头闸 `AtomUnifiedBodyHeadWhy`：只读 truth 头（cardType20 / 无主动替代 / 唯一 ThisCardPlayed ability[0] 头全零 / 其余 ability 非 trigger0 /
//         ability 级 acting·target·board·multiCount 中性 / logic≥1 / cardTraits 仅惰性 ephemeral(5,0) / maxTargets 0..16）与运行期卡型 tactic（非 Defence210）。
//         ⛔ 不看任何 ca/bt 行形状——行归原子 handler 自己认。
//      b) 仍注册的专门正文帧优先：遍历全局入口帧表里除本帧外仍注册、参与战术正文的帧（SelfBuff/BuffOthers2/3/DamageBulk/Reanimate/SummonVariant/Utility/
//         DrawNext/AtomMix/DamageNext/FollowUp410…），只要其 TryDecodeTruth 能解出 plan 即让路给它（零计数零 Drift；它随后是否运行期漂移由原流程决定）。
//         ⇒ 退役某分族帧 = 不再登记它（描述符/注册函数摘除），本帧自然接管其形状；不会截胡或双跑。
//      c) 旧 owner 优先：`AtomLegacyOwnerGuard.AnyClaimed(card)` 任一作用域命中（v9/v11/semantic/线C/旧结构化名单/DrawDeck/…）⇒ 让路旧 lane（零计数）。
//      d) 过滤式全局行解码 `AtomComposerDecodeRowListUnified`：目标适配器仍用全局表（纯形状识别/解算；新原子可复用既有 ta20_ca40_self 等选择器），原子 handler 只问来源描述符声明 `UnifiedBodyAtoms` 的
//         （内置核心 Heal/AddStats/AddTrait + 之后新登记的通用原子；旧分族专用原子一律不问）。至少一行由**新通用原子**（UnifiedBodyAtoms && !UnifiedBodyCore）命中才接管；
//         仅有内核核心原子命中时 decline（保持旧窄形路径的既有认领集合，不借核心原子扩面）。
//      e) 整卡全行可解且含新原子 ⇒ 产 plan（Frame=this；Binding Trigger=0/AbilityIndex=0/OwnerSeat），基类默认预解目标→付费闸 no-op→DispatchRows。
//         任一行无资格/被拒/无载荷 ⇒ 整卡 false 零计数零状态（⛔ 不半执行）。
//      f) 休眠残块：通用路径在帧层**不检查任何同行休眠块**——原子 handler 的 TryDecodeRow 只读本 ca 真正载荷，已证明休眠的兄弟块只记录（如需）不施加、不作拒认理由；
//         旧窄形路径仍由旧 handler 的原闸约束（退役前旧断言/旧行为不变）。
//
// ── R1/R2 口径（会话517 原版 L0a 校准）──────────────────────────────────────────────────────────────────────────
//   · R1 已定稿：后续 trigger410 ability 在出票兑现时取目标（FollowUp410 竖切沿用）；本帧只管 ability[0] 的 ThisCardPlayed 正文，不预解任何后续 ability 的目标。
//   · R2：兄弟 ability 致死目标在 410 前已被死亡结算清走（既有 FlushDeaths/FollowUp410 不动）；同一 ability 行间仍未定 ⇒ 本帧保持基类现行「整卡先预解再逐行执行」不变，不据此改口径。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>通用正文头闸（纯 truth 读；只判时机/整卡结构，不按 ca/bt 行形状）。返回 null=通过。</summary>
        internal static string AtomUnifiedBodyHeadWhy(CardAbilitiesTruth.CardDto tc)
        {
            if (tc == null) return "truth 为空";
            if (tc.cardType != 20) return "cardType=" + tc.cardType + "≠20(Tactic)";
            if (tc.hasActiveAbility != 0 || tc.hasAlternativeAbility != 0) return "hasActiveAbility/hasAlternativeAbility 非零";
            if (tc.keyword != 0) return "keyword=" + tc.keyword + "≠0（卡级静态关键词层不归正文帧）";
            if (tc.targeted != 0 && tc.targeted != 1) return "targeted=" + tc.targeted + "∉{0,1}";
            if (tc.maxTargets < 0 || tc.maxTargets > 16) return "maxTargets=" + tc.maxTargets + " 越界（0..16 展示元数据）";
            if (tc.cardTraits != null)
            {
                for (int i = 0; i < tc.cardTraits.Length; i++)
                {
                    var t = tc.cardTraits[i];
                    if (t == null || t._trait != 5 || t._traitValue != 0 || !string.Equals(t.name, "ephemeral", StringComparison.OrdinalIgnoreCase))
                        return "cardTraits[" + i + "] 不在惰性封闭集 {ephemeral(5,0)}（静态特性层不归正文帧）";
                }
            }
            var abils = tc.abilities;
            if (abils == null || abils.Length < 1 || abils[0] == null) return "truth 无 abilities[0]";
            var ab = abils[0];
            if (ab.trigger != 0 || ab.triggerValue != 0 || ab.priority != 0 || ab.abilityContext != 0 || ab.randomAbilityChoice != 0)
                return "ability[0] 头 trigger/triggerValue/priority/abilityContext/randomAbilityChoice 非全零（只收普通打出 ThisCardPlayed）";
            var tcGate = AtomGateStackCriteria.EvaluateAbilityTargetCriteria(ab.targetCriteria);
            if (!AtomRowComposerCriteriaStrictNeutral(ab.actingCardCriteria) || !tcGate.Passed || !AtomRowComposerCriteriaStrictNeutral(ab.boardCriteria) || !AtomRowComposerCriteriaStrictNeutral(ab.multiCountCriteria))
                return "ability[0] 级 acting/target/board/multiCount criteria 闸非中性" + (tcGate.Passed ? "" : "；targetCriteria 闸 I=" + tcGate.Code);
            if (ab.logic == null || ab.logic.Length < 1) return "ability[0].logic 为空";
            // 只把 ability[0] 当本次 ThisCardPlayed 正文：后续 ability 若也 trigger0，则正文跨多段、本帧不猜不丢行，整卡 NotMine 交旧路/旧 lane。
            for (int ai = 1; ai < abils.Length; ai++)
            {
                if (abils[ai] == null) continue;
                if (abils[ai].trigger == 0) return "abilities[" + ai + "] 也是 trigger==0（多段播放正文不归唯一正文帧）";
            }
            return null;
        }

        /// <summary>运行时卡面粗闸（与 truth 头闸配套；细粒度运行期投影再交旧 core 审计）。</summary>
        internal static string AtomUnifiedBodyRuntimeGateWhy(CardDef card)
        {
            if (card == null || string.IsNullOrEmpty(card.Id)) return "card 为空";
            if (!string.Equals(card.Type, "tactic", StringComparison.OrdinalIgnoreCase)) return "runtime card.Type=" + (card.Type ?? "null") + "≠tactic（非普通战术不归正文帧）";
            if (card.SpellType == 210) return "runtime SpellType=210(Defence)（防御卡不归普通正文帧）";
            return null;
        }

        /// <summary>旧窄形路径解码产物是否含任何「新通用原子」（来源模块 UnifiedBodyAtoms && !UnifiedBodyCore）。旧原子 plan 不含 ⇒ 走旧窄形路径逐字等价。</summary>
        internal static bool AtomUnifiedPlanUsesNewAtom(AtomRowComposerPlan plan)
        {
            if (plan == null || plan.Steps == null) return false;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                var st = plan.Steps[i];
                if (st != null && AtomRegistryHandlerUnifiedNew(st.Handler)) return true;
            }
            return false;
        }

        /// <summary>通用接管路由：是否仍有已注册的专门正文帧（除本帧外的 ParticipatesInTacticBodyCompile 入口帧）能解这张卡？有则让路给它。</summary>
        internal static bool AtomUnifiedBodySpecialistClaims(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowEntryFrame self, out string ownerFrameKey)
        {
            ownerFrameKey = null;
            for (int i = 0; i < _atomRowEntryFrameOrder.Count; i++)
            {
                var f = _atomRowEntryFrameOrder[i];
                if (f == null || ReferenceEquals(f, self)) continue;
                if (!f.ParticipatesInTacticBodyCompile) continue;
                if (!f.IsEligible(card, tc)) continue;
                AtomRowComposerPlan ignored; string iw;
                if (f.TryDecodeTruth(card, tc, out ignored, out iw) && ignored != null) { ownerFrameKey = f.FrameKey; return true; }
            }
            return false;
        }

        /// <summary>M1-04 通用接管路径的运行期投影审计（只读）：不套旧窄形 core 对「唯一 ability / 36 格逐列 / unitConditions 仅 target|score」的专用假设，
        /// 只核对 truth⇔plan 基本闭合，然后逐行调用所绑定原子 handler / 目标适配器的只读投影钩子（RuntimeProjectionWhy / RuntimeManaProjectionWhy，及适配器钩子），
        /// 最后调用整卡原子钩子 AtomComposerRunCardProjectionHooks。返回 null=吻合；非 null=Drift 原因（由上层记内核 Drift 一次并整卡回落旧路，零执行）。</summary>
        internal static string AtomUnifiedBodyRuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
        {
            if (card == null || tc == null || tc.abilities == null || tc.abilities.Length == 0 || tc.abilities[0] == null || tc.abilities[0].logic == null || plan == null || plan.Steps == null) return "通用正文投影：内部 truth/steps 为空";
            if (!plan.UnifiedGenericPath) return "通用正文投影：plan 非通用路径";
            var steps = plan.Steps; var lgs = tc.abilities[0].logic;
            if (steps.Count != lgs.Length) return "通用正文投影：内部 steps 数≠truth 行数";
            if (card.CardType != 20 || card.IsUnit) return "通用正文投影：runtime 卡种 cardType=" + card.CardType + " isUnit=" + card.IsUnit + " 与 truth 20/tactic 不一致";
            for (int i = 0; i < steps.Count; i++)
            {
                var st = steps[i]; var lg = lgs[i];
                if (st == null || st.Handler == null) return "通用正文投影：runtime 行(0," + i + ") 无已绑定原子 handler";
                if (st.LogicIndex != i || st.Ca != (lg != null ? lg.chosenAbility : int.MinValue)) return "通用正文投影：runtime 行(0," + i + ") 与 truth 行序/载荷身份不一致";
                var pc = new AtomRowProjectionContext { Card = card, Truth = tc, Plan = plan, Step = st, AbilityIndex = 0, LogicIndex = i };
                string hp = st.Handler.RuntimeProjectionWhy(pc);
                if (hp != null) return "通用正文投影：原子 " + st.Handler.Kind + " 行(0," + i + ") 投影不符：" + hp;
                if (st.TargetAdapter != null) { string ap = st.TargetAdapter.RuntimeProjectionWhy(pc); if (ap != null) return "通用正文投影：目标适配器 " + st.TargetAdapter.Shape + " 行(0," + i + ") 投影不符：" + ap; }
                string mp = st.Handler.RuntimeManaProjectionWhy(pc);
                if (mp != null) return "通用正文投影：原子 " + st.Handler.Kind + " 行(0," + i + ") mana 投影不符：" + mp;
            }
            string bw = AtomComposerRunCardProjectionHooks(card, tc, plan);
            if (bw != null) return "通用正文投影：整卡原子钩子不符：" + bw;
            return null;
        }

        /// <summary>M1-04 唯一普通正文执行体（ThisCardPlayed）。注册键 trigger0_tactic / Order=0 / TriggerKind=0 与旧内置帧一致。</summary>
        internal sealed class AtomThisCardPlayedFrame : AtomRowEntryFrame
        {
            internal static readonly AtomThisCardPlayedFrame Instance = new AtomThisCardPlayedFrame();
            AtomThisCardPlayedFrame() { }

            internal override string FrameKey { get { return AtomRowComposerFrameTrigger0Tactic; } }
            internal override int Order { get { return 0; } }
            internal override int TriggerKind { get { return 0; } }
            internal override bool RequiresPayment { get { return false; } }

            /// <summary>普通正文唯一入口：TryDecodeTruth = 时机/整卡绑定 + 行交全局原子表；不写任何 ca/bt 专属分支。</summary>
            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                // ① 旧窄形路径（逐字保留；仅当解码不含新通用原子时走）。
                AtomRowComposerPlan legacy; string legacyWhy;
                if (AtomTrigger0TacticFrame.Instance.TryDecodeTruth(card, tc, out legacy, out legacyWhy) && legacy != null && !AtomUnifiedPlanUsesNewAtom(legacy))
                {
                    legacy.Frame = this;   // 注册帧为本帧；FrameKey/Steps/Binding 逐字不变。
                    plan = legacy; why = null;
                    return true;
                }
                // ② 通用接管路径（过滤式全局原子表 + 专门帧/旧 owner 让路 + 新原子门槛）。
                AtomRowComposerPlan generic; string genericWhy;
                if (TryDecodeTruthGeneric(card, tc, out generic, out genericWhy) && generic != null)
                {
                    plan = generic; why = null;
                    return true;
                }
                // 两种路径都不认：对外保留旧窄形路径的原始 why（与升级前诊断逐字一致；通用路径拒因见 ForTest 诊断入口）。
                why = legacyWhy;
                return false;
            }

            /// <summary>通用接管解码（纯读、无状态、零计数）。why=通用路径诊断原因（不写任何日志/计数）。</summary>
            internal bool TryDecodeTruthGeneric(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why)
            {
                plan = null; why = null;
                string rg = AtomUnifiedBodyRuntimeGateWhy(card); if (rg != null) { why = "运行期卡闸：" + rg; return false; }
                string hg = AtomUnifiedBodyHeadWhy(tc); if (hg != null) { why = "时机/整卡头闸：" + hg; return false; }
                // a) 仍注册的专门正文帧优先（零计数零 Drift；不截胡、不双跑）。
                string owner;
                if (AtomUnifiedBodySpecialistClaims(card, tc, this, out owner)) { why = "让路已注册专门帧 " + owner; return false; }
                // b) 旧 owner / 旧通用原子 lane 优先（M1-03 集中守卫全部作用域任一命中即让路）。
                if (AtomLegacyOwnerGuard.AnyClaimed(card)) { why = "让路旧 owner/旧通用原子 lane（LegacyOwnerGuard）"; return false; }
                // c) 过滤式全局原子表解码（只问声明 UnifiedBodyAtoms 的适配器/原子；至少一行由新通用原子命中才接管）。
                var ab = tc.abilities[0];
                var lgs = ab.logic;
                string cid = tc.id ?? "?";
                string display = string.IsNullOrEmpty(tc.name) ? cid : tc.name;
                List<AtomRowComposerRowPlan> steps; string dw; bool usedNew;
                if (!AtomComposerDecodeRowListUnified(card, tc, 0, cid, display, out steps, out dw, out usedNew) || steps == null)
                { why = "通用行表解码失败：" + (dw ?? "?"); return false; }
                if (!usedNew) { why = "通用接管未启动：无新通用原子命中（仅内核核心原子不扩面；" + (steps.Count > 0 ? "steps=" + steps.Count : "0 steps") + "）"; return false; }
                if (steps.Count != lgs.Length) { why = "内部 steps 数≠truth 行数"; return false; }
                string cardName = string.IsNullOrEmpty(card.Name) ? (string.IsNullOrEmpty(tc.name) ? card.Id : tc.name) : card.Name;
                plan = new AtomRowComposerPlan
                {
                    CardId = card.Id, Name = cardName, Lane = AtomLaneRowComposer, FrameKey = FrameKey, Frame = this, Steps = steps, Truth = tc, UnifiedGenericPath = true,
                    Binding = new AtomRowEntryBinding
                    {
                        Trigger = ab.trigger, TriggerValue = ab.triggerValue, AbilityIndex = 0, RequiresPayment = false, PaymentAmount = 0,
                        Caster = AtomRowActorSource.OwnerSeat, ThisCard = AtomRowActorSource.None, ActingCard = AtomRowActorSource.None,
                    },
                };
                why = null;
                return true;
            }

            /// <summary>运行期投影审计：
            ///   · 旧窄形路径 plan（UnifiedGenericPath=false）⇒ 复用旧内置帧同一只读 core（卡级/触发索引/36格/逐行 handler+适配器钩子/整卡 abilityBuffs 钩子/条件投影），口径逐字不变。
            ///   · 通用接管路径 plan（UnifiedGenericPath=true）⇒ 通用审计 AtomUnifiedBodyRuntimeProjectionWhy：基本 truth/plan 闭合 + 逐行原子 handler/适配器只读钩子（含 mana 钩子）
            ///     + 整卡原子钩子。新原子自己的特殊投影列（如 multiplier 条件行、休眠块旁表）由该原子 handler 的钩子声明与核对；不再套旧窄形 core 的专用假设。</summary>
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan)
            {
                if (plan != null && plan.UnifiedGenericPath) return AtomUnifiedBodyRuntimeProjectionWhy(card, tc, plan);
                return AtomTrigger0TacticFrame.RuntimeProjectionCoreForUnified(card, tc, plan);
            }

            /// <summary>执行前守卫：chosen 带 Synapse（突触复读）⇒ 整卡让回旧复读路（零计数零状态；日志文案与旧内置帧逐字一致）。</summary>
            internal override bool PreExecutionGuard(AtomRowExecutionRequest req, AtomRowComposerPlan plan)
            {
                return AtomTrigger0TacticFrame.Instance.PreExecutionGuard(req, plan);
            }

            // PreResolveTargets / TryPayGate / Dispatch：全部用基类默认（AtomComposerPreResolveTargetsByRow / no-op / AtomComposerDispatchRows）。
        }
    }
}
