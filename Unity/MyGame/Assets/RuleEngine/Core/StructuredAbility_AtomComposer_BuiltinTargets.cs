// StructuredAbility_AtomComposer_BuiltinTargets.cs — 会话505 · 扩展内核内置目标适配器：ta30_chosen（点定 chosen，单位目标）
//
// 来源 = 会话504 V23 的目标口径，逐字迁移：
//   · TryClassify：仅当 truth 行 targetCriteria 是「纯 ta30」（AtomOnlyTaWhy(c,30)==null；其余 35 格/条件/白名单/剪裁/棋盘标量全 0/空）才认领；否则 NotMine（交后续适配器/整卡拒认）。
//   · Resolve：经基类 AtomUnitTargetAdapterBase 默认 BuildRequest → 共享契约 ResolveUnitTargets：
//       CasterSeat=owner, ThisCard=null, ActingCard=null, Chosen=chosen, CriteriaRow=该行 truth targetCriteria, Role=本行 handler.TargetRole（Heal→Heal，其余 Buff）, CommitRandom=true。
//       ta30 直接档：chosen 非空 ⇒ Ok[chosen]；null ⇒ Empty[]；不筛不裁不掷骰（GetTargets.c:192-207 / [V6]）。
//   · AcceptsTargetStatus 用基类默认：只收 Ok/Empty；其它状态整卡不认领零计数（内核记 v23 原失败日志）。
// ⛔ 线 B 新目标适配器（ta10/ta20/ta120/ta90/ta110…）放自己的 Core 模块并注册进 LineB 槽；⛔ 不改本文件。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>内置目标适配器注册（仅由内核初始化调用；ta30_chosen 恒为第一个目标适配器）。</summary>
        internal static void AtomComposerRegisterBuiltinTargets()
        {
            AtomComposerRegisterTargetAdapter(AtomTa30ChosenTargetAdapter.Instance);
        }

        /// <summary>内置目标适配器 · ta30_chosen：点定单位目标（ta30 直接档）。</summary>
        internal sealed class AtomTa30ChosenTargetAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly AtomTa30ChosenTargetAdapter Instance = new AtomTa30ChosenTargetAdapter();
            AtomTa30ChosenTargetAdapter() { }

            internal override string Shape { get { return AtomRowComposerShapeTa30; } }

            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                string cw = AtomOnlyTaWhy(c, 30);
                if (cw != null) return false;
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            // Resolve / AcceptsTargetStatus / TargetRole 传入：全部用 AtomUnitTargetAdapterBase 默认实现（v23 原口径）。
        }
    }
}
