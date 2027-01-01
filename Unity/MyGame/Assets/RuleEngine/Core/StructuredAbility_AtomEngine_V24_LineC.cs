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

            // 会话506 · 线 C 付费触发帧首波（实现见 StructuredAbility_AtomComposer_LineC_PaidRows.cs / _PaidFrames.cs；不认卡号，按 truth 封闭形状通用解码）：
            //   · 目标适配器 ta20_ca40_self：只认 chosenAbility==40 buffSelf 的 ta20 行（载体自己；不抢内置 ta30 / 线 B 形状）。
            //   · 两个行原子：LineC.BuffSelfStats（ca40 bt1 addStats → Scb/TsbApplyAddStats）/ LineC.BuffSelfTrait（ca40 bt3 addTrait → TbApplyTrait）。
            //     内置 Heal/AddStats/AddTrait 只认 ca20/ca30、对 ca40 返回 NotMine；线 A 三原子只认 ca10/ca130/ca0。
            //   · 两个入口帧：trigger605_faith（信仰=门槛、够则生效、一分不扣）/ trigger600_spiritstone（先判余额≥tv → 唯一原语扣 tv → 再逐行结算）。
            //     ParticipatesInTacticBodyCompile=false：不进 TryExecuteStructuredAtomTactic / 只读门 / 快照；只由真实付费触发入口（EffectResolver.FaithAbilityDeferred /
            //     StructuredAbility_GatedTrait.ResolveSpiritGroupWithGatedTraitR2）调用。
            AtomComposerRegisterTargetAdapter(LineCTa20Ca40SelfAdapter.Instance);      // Shape = "ta20_ca40_self"
            AtomComposerRegisterHandler(LineCBuffSelfStatsHandler.Instance);          // Kind = "LineC.BuffSelfStats"
            AtomComposerRegisterHandler(LineCBuffSelfTraitHandler.Instance);          // Kind = "LineC.BuffSelfTrait"
            AtomComposerRegisterEntryFrame(LineCTrigger605FaithFrame.Instance);       // FrameKey = "trigger605_faith", Order = 100
            AtomComposerRegisterEntryFrame(LineCTrigger600SpiritStoneFrame.Instance); // FrameKey = "trigger600_spiritstone", Order = 100

            // 会话507 · 线 C 付费帧第二档（实现见 StructuredAbility_AtomComposer_LineC_Targets.cs；不认卡号，按 truth 封闭形状通用解码）：
            //   · 目标适配器 ta10_enemy_random_crop：只认 chosenAbility==10 且 targetCriteria 为纯敌方·仅随从·maxTargets∈[1,16] 随机裁剪·method∈{0,4} 的封闭形（SOR12 形）；
            //     筛选/裁剪/随机全部交唯一共享 ResolveUnitTargets（CommitRandom=rc.CommitRandom）。SOR36 形（无裁剪 maxTargets==0）仍由线 B 已注册的 ta10_allfiltered_clean 分类，本适配器不抢。
            //   · 行原子沿用线 A 既有的 LineA.FixedDamage（其 ta10 闸只接受上面两个已注册干净适配器 + 各自封闭形）；本槽不新增 handler。
            //   · 两个付费帧（trigger605_faith 等）的行白名单同步放开「ca10 + LineA.FixedDamage + 已注册干净 ta10 适配器」；SOR12/SOR36 整卡由 trigger605_faith 自然认领，其他行为逐字不变。
            AtomComposerRegisterTargetAdapter(LineCTa10EnemyRandomCropAdapter.Instance); // Shape = "ta10_enemy_random_crop"

            // 会话510 · 线 C C1-b 付费战术复合帧（实现见 StructuredAbility_AtomComposer_LineC_PaidTactics.cs；不认卡号，按 truth 封闭形状整卡通用解码）：
            //   · 两个入口帧只作框架注册（ParticipatesInTacticBodyCompile=false ⇒ 不进内置正文只读门/快照），由 LineCPaidTacticExecuteCore 在真实战术正文队列体里调用；
            //     不新增 handler/适配器（复用内置 Heal/AddStats/AddTrait、线 A FixedDamage/Draw、线 B ta10_allfiltered_clean / ta110_adjacent_to_chosen 与内置 ta30_chosen）。
            AtomComposerRegisterEntryFrame(LineCTrigger605TacticFrame.Instance); // FrameKey = "trigger605_tactic_faith", Order = 100
            AtomComposerRegisterEntryFrame(LineCTrigger600TacticFrame.Instance); // FrameKey = "trigger600_tactic_spiritstone", Order = 100
            // 会话511 · Wave3 线 frames · 通用触发帧注册表骨架（实现见 StructuredAbility_AtomComposer_EntryFrames_EventTriggers.cs）：
            //   · AtomTrigger690TeleportFrame（FrameKey="trigger690_teleport"）真解码骨架；AtomTrigger240WhileInPlayVariableFrame（"trigger240_whileinplayvariable"）封闭拒绝骨架。
            //   · 均 ParticipatesInTacticBodyCompile=false，不参与战术正文编译/只读门/快照；live truth 自然认领 0 卡（见报告 s511 frames）。
            RegisterRowComposerTriggerFrames();
        }
    }
}
