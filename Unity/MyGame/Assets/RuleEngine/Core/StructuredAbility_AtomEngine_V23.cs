// StructuredAbility_AtomEngine_V23.cs — 会话504 · 原子引擎 v23：通用行序列组合执行器（lane `tactic_body_row_composer` / owner `atom_row_composer`）
//                                      会话505 起：本文件只保留**兼容外观**（对外入口名/签名不变）；实现已拆到扩展内核。
//
// ── 会话505 拆分后去哪看 ─────────────────────────────────────────────────────────────────────────────────
//   · 扩展内核（行计划模型、原子/目标/入口帧注册表、编译流水、通用预解/调度、9 计数、Drift、ForTest 快照）：
//       Core/StructuredAbility_AtomComposer.cs
//   · 内置原子 handler（Heal / AddStats / AddTrait：解码 + 跑运行期投影钩 + 执行调用唯一原语）：Core/StructuredAbility_AtomComposer_BuiltinAtoms.cs
//   · 内置目标适配器（ta30_chosen → ResolveUnitTargets）：Core/StructuredAbility_AtomComposer_BuiltinTargets.cs
//   · 内置入口帧（trigger0_tactic：整卡闸 + 运行期投影 + Synapse 让路）：Core/StructuredAbility_AtomComposer_BuiltinFrames.cs
//   · 并行扩展槽（初始空实现）：Core/StructuredAbility_AtomEngine_V24_LineA.cs / _LineB.cs / _LineC.cs
//   ⛔ 后续并行线不要改本文件；新原子/目标适配器/入口帧只在各自模块 + 自己槽文件注册（见 _tmp_view/s505_agents/composer_base/API.md）。
//
// ── 原 v23 契约（504，行为/认领/日志/计数逐字保持）──────────────────────────────────────────────────────────
//   普通战术 cardType20、恰一 ability trigger0 ThisCardPlayed、≥2 行、每行 ta30_chosen；原子 = ca20 固定 Heal（HealUnit）/ ca30 bt1 固定非负正增量
//   AddStats（永久 ScbApplyAddStats · EOT/PTS TsbApplyAddStats，令牌 atomv23:<CardId>#seq）/ ca30 bt3 已映射 AddTrait（永久/EOT/PTS TbApplyTrait）。
//   休眠残键只入闸/投影不施加；all rows 先经 ResolveUnitTargets 预解（非 Ok/Empty 整卡不认领零计数）；chosen 带 Synapse 让回旧复读路；0 RNG / 0 新存储 / 0 新到期器。
//   认领 4 卡 8 行：TL43 / ASH50 / TL45 / UM42。旧 lane 优先：AtomEngine.TryExecuteStructuredAtomTactic 仍只在旧编译 false 且旧 Drift 未增时调用本入口。
//   AtomRowComposerSnapshot 字段 / 9 个计数 ForTest / ResetStructuredAtomRowComposerForTest 名字与口径不变（定义在内核，RuleCore partial 同一成员）。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>v23 战术正文执行体（兼容外观 → 内核 AtomComposerExecuteTactic）。false = 不归本 lane（调用方 return false 交回旧 ResolveOps 主路）；true = 已按 truth 行序整卡结算。</summary>
        internal static bool TryExecuteStructuredAtomRowComposerTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired)
        {
            return AtomComposerExecuteTactic(ctx, owner, card, chosen, out fired);
        }

        /// <summary>v23 只读自检门（兼容外观 → 内核 AtomComposerOwnsTacticForGate）：该 CardDef 是否由通用行序列组合执行器认领。不计数 runs/steps/hits；属形状而投影漂移时记一次 Drift。</summary>
        public static bool StructuredAtomOwnsRowComposerTacticForTest(CardDef card)
        {
            return AtomComposerOwnsTacticForGate(card);
        }

        /// <summary>v23 只读审计快照（兼容外观 → 内核 AtomComposerSnapshotArrayForGate）：仅当该卡由本 lane 认领返回 1 条，否则空数组。</summary>
        public static AtomRowComposerSnapshot[] StructuredAtomRowComposerSnapshotForTest(CardDef card)
        {
            return AtomComposerSnapshotArrayForGate(card);
        }
    }
}
