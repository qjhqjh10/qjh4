// StructuredAbility_AtomEngine_V24_LineC.cs — 会话505 · 并行扩展槽 · 线 C「触发帧」（EntryFrame：付费 trigger605 UseFaith / trigger600 UseSpiritStone、后续关键词触发/时点帧/闸）
//
// ── 约定（三线并行：各改各的槽，⛔ 不改 V23 外观 / AtomComposer 内核 / Builtin* / AtomEngine.cs / 别的槽）──────────
//   · 本槽只由 RuleCore.AtomComposerEnsureKernel() 在进程内首次进入内核时调用一次（已在内核 lock 内、内置 trigger0_tactic 注册之后）；⛔ 不要别处调用。
//   · 在这里注册线 C 自己的入口帧（AtomRowEntryFrame 子类；FrameKey 全局唯一，建议 "trigger605_faith" 等；⛔ 与内置 "trigger0_tactic" 撞键）。
//   · 新帧实现放自己新建的 Core 文件（namespace RuleEngine）；可继承 AtomRowEntryFrame 并只覆盖差异，默认执行链 = 通用行执行器：
//       – Order（默认 100）：内置 trigger0_tactic=0 先评估；内置只认普通战术 trigger0，不认的新形状才轮到新帧。若新帧要抢内置已认领形状，必须在主对话裁定后显式设更小 Order（并有认领面证据）。
//       – TriggerKind / RequiresPayment（触发条件）、Binding（TryDecodeTruth 里填 AtomRowEntryBinding：Trigger、TriggerValue、AbilityIndex、RequiresPayment、PaymentAmount、Caster/ThisCard/ActingCard 归属）。
//       – TryDecodeTruth(card, tc, out plan, out why)：纯读 truth 的整卡/ability 形状闸（如 trigger=605、triggerValue 付费量、ability 头各闸）；行列表复用内核 AtomComposerDecodeRowList(card, tc, abilityIndex, payloadCardId, displayName, out steps, out why)；
//           plan.Lane 用 AtomLaneRowComposer，Frame=this，FrameKey=FrameKey，Binding=自己的绑定；帧不认的形状返回 false + why（静默交下一帧/整卡非成员零 Drift）。
//       – RuntimeProjectionWhy(card, tc, plan)：只读运行期投影（trigger 行/条件/闸列按新帧口径），返回 null=吻合；不符 ⇒ 内核记一次 Drift + 整卡 false。
//       – PreExecutionGuard(req, plan)：让路/前置守卫（默认 true）；PreResolveTargets(req, plan, out resolved)：默认内核按行序逐行适配器预解（可覆盖以改 CasterSeat/Chosen 归属）；
//       – TryPayGate(req, plan, out denyWhy)：付费闸骨架（默认放行）。内核执行顺序：Guard → PreResolveTargets → TryPayGate → Dispatch。扣费/可用性/不足不扣/失败不扣等原版语义由线 C 实读后在新帧内实现（可覆盖 Dispatch 或 TryPayGate/Guard）。
//       – Dispatch(req, plan, resolved, out fired)：默认 AtomComposerDispatchRows（runs/steps/hits/declined 口径与日志同内置；令牌 atomv23:<CardId>#seq）。新帧若需不同计数/日志前缀，覆盖 Dispatch，但 ⛔ 不得改旧 9 个計数的含义（内置帧恒走默认）。
//   · 触发入口：内核 TryExecuteStructuredAtomRowComposerTactic 只由 AtomEngine.TryExecuteStructuredAtomTactic 在普通战术正文路径调用；付费/关键词触发若不在该路径，线 C 负责在自己模块接入真实触发层并经内核的帧机制执行（⛔ 不改 AtomEngine.cs/V23；若确需主对话加接线点，先交主对话裁定）。
//   · 禁止：按卡号白名单；在帧里直接结算行（绕过 handler/目标适配器）；吞掉 Drift；改内置 frame/Builtin*；在本槽注册原子/目标适配器。
//   · 详细成员契约/示例/断言写法 → _tmp_view/s505_agents/composer_base/API.md。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 C 注册槽（初始为空；行为与拆分前完全一致）。在这里注册线 C 的入口帧。</summary>
        internal static void RegisterRowComposerLineC()
        {
            // 线 C 在此注册（示例）：
            //   AtomComposerRegisterEntryFrame(LineCTrigger605FaithFrame.Instance);   // FrameKey = "trigger605_faith", Order = 100
            //   AtomComposerRegisterEntryFrame(LineCTrigger600SpiritStoneFrame.Instance);
        }
    }
}
