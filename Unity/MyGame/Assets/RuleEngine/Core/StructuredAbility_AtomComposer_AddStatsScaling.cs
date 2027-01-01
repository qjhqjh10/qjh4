// StructuredAbility_AtomComposer_AddStatsScaling.cs — 会话508 · v23–v24 通用原子组合器 · ca30 bt1 AddStats 的「原版倍率」数值语义
//
// ── 原版实读（第一权威 = Ghidra 伪 C `d:/2/tools/decomp_full/`；可读旁证 = clean `AbilityLogic.cs`）──────────────
//   · 倍率前导（AbilityLogic__PlayAbility.c:185-237；clean AbilityLogic.cs:211-320）：
//       list12 = GetTargets(manager, this.multiplier(+0x30), abilityData, 1, 0)   ← 注意用的是 multiplier 这个 TargetCriteria，不是 targetCriteria(+0x28)
//       multiplier.targetsAffected(+0x10) == any(0)                   ⇒ local_178(num23) = 1
//       否则 targetsAffected ∈ {allFilteredCountTraits(210), targetCountTraits(220)} 且 traitsFilter≠0 ⇒ local_178 = Σ GetCurrentTraitValueWithModifiers(t, traitsFilter)
//       否则                                                          ⇒ local_178 = list12.Count（multiplier 条件命中的目标数）
//       if (0 < furtherMultiplier(+0x38)) local_178 = local_178 * furtherMultiplier      ← 只有 fm>0 才乘；fm==0 / fm<0 保持基准不乘
//     ⇒ 「目标数 × furtherMultiplier」的说法不精确：进入 local_178 的不是实际收件人表 possibleTargets 的个数，而是 multiplier 条件的命中数（默认 any ⇒ 1）。
//   · ca30/31 施放（AbilityLogic__PlayAbility.c:1182-1236；clean AbilityLogic.cs:800-835）：遍历 actual possibleTargets(+0x78)，
//       每个目标都 GetNewInstanceOfThisEffect(buffEffect) 后 AdjustCardEffect(..., local_178, ...) → BattleManager.AddEffect；各目标各自一份、同一倍率。
//     ⇒ 倍率在 AddEffect 之前已乘进 CardEffect 数值；与永久/限时（untilEndOfTurn/untilPlayerTurnStart…只是 CardEffect 时限旗标）无关，两条路径同口径；
//       目标是否已死/残骸/随后是否被 AddEffect 拒收也不反向影响倍数（倍率在循环前已定，与实际命中数无关）。
//   · AdjustCardEffect（AbilityLogic__AdjustCardEffect.c:10-50）：buffType∈{1,3,90,2,10,70,85,95} 时依次对
//       melee(+0x48,vo +0x4c) / range(+0x50,+0x54) / health(+0x60,+0x64) / armour(+0x58,+0x5c) / cost(+0x68,+0x6c) 调 NewBuffStat 并写回同一实例。
//       bt1 四项属性 + cost 同一函数同一倍率；本 composer 的 bt1 封闭形 costChange 必须为 0，故活性受缩放字段 = melee/ranged/armour/health 四项。
//   · NewBuffStat（AbilityLogic__NewBuffStat.c:60-68；clean AbilityLogic.cs:5598 起）：param_6 = multiplier(local_178)；param_4 = truth rawChange。
//       vo == 0(Normal 固定值)：`param_4 = param_4 * param_6; return param_4;` —— 32 位整数乘法（uint 入参/返回后写回 int），向下截断无取整，溢出按低 32 位回绕。
//       非 0 raw 的通用 uVar10 = raw * multiplier 仅服务 vo10.. 动态取值分支；本 composer 只收四属性 *ValueOptions==0，不走那些分支。
//
// ── 本 composer 的封闭形（v23/v24 内置 trigger0_tactic + LineB 多目标适配器共用 AtomAddStatsHandler）────────────────────────
//   AtomBuiltinRowPreambleCore(lg, allowAddStatsScaling) 只在 ca30 ∧ buff.buffType==1 时放行 furtherMultiplier（仍拒 playersAffected≠0 / chance / checkIfCasterInPlay /
//   非中性 multiplier / 休眠残键越形）。multiplier 仍必须严格中性/缺席 ⇒ multiplier.targetsAffected==any ⇒ 基准恒为 1 ⇒
//       有效倍率 effectiveMultiplier = furtherMultiplier > 0 ? furtherMultiplier : 1
//       每个目标每项属性实加 = truth rawChange × effectiveMultiplier（unchecked 32 位；health>0 同加当前与上限、armour 走护甲、攻/远走 AddStatMod，全由唯一原语负责）
//   ⇒ 单目标 fm=0：×1（不变）；多目标 fm=0：每个目标仍 ×1（不按目标个数放大）；单/多目标 fm=k>0：每个目标都 ×k（同一倍率，不随目标数再变）。
//   Heal / AddTrait（含 ca30 bt3 的休眠属性残键）仍经原单参 AtomBuiltinRowPreambleWhy ⇒ furtherMultiplier≠0 仍拒；⛔ 不碰旧 v4–v22 lane / v21 / LineC.BuffSelfStats（ca40 是另一支，见报告）。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>原版 PlayAbility 前导（:235-236）：仅 furtherMultiplier&gt;0 参与相乘；0 或缺省/负值保持基准。本 bt1 封闭形 multiplier 必为 any ⇒ 基准 1。</summary>
        internal static int AtomAddStatsEffectiveMultiplier(int furtherMultiplier)
        {
            return furtherMultiplier > 0 ? furtherMultiplier : 1;
        }

        /// <summary>原版 NewBuffStat vo0（:66-68）：truth rawChange × effectiveMultiplier，32 位整数乘法（unchecked：低 32 位回绕，无四舍五入/截断到 0）。</summary>
        internal static int AtomAddStatsScaleValue(int rawChange, int effectiveMultiplier)
        {
            return unchecked(rawChange * effectiveMultiplier);
        }

        /// <summary>限时路径的唯一原语 TsbApplyAddStats 没有 fold 形参：按有效倍率生成一份行副本（不改 payload 原件 / truth DTO；名称/时限/来源列逐格保留）。</summary>
        static StructuredTimedStatBuffRow AtomAddStatsScaledTimedRow(StructuredTimedStatBuffRow w, int effectiveMultiplier)
        {
            if (w == null) return null;
            return new StructuredTimedStatBuffRow
            {
                CardId = w.CardId, Name = w.Name, Tactic = w.Tactic, Keyword = w.Keyword, TriggerNumber = w.TriggerNumber, Ca = w.Ca, Pa = w.Pa,
                Melee = AtomAddStatsScaleValue(w.Melee, effectiveMultiplier), Ranged = AtomAddStatsScaleValue(w.Ranged, effectiveMultiplier),
                Armour = AtomAddStatsScaleValue(w.Armour, effectiveMultiplier), Health = AtomAddStatsScaleValue(w.Health, effectiveMultiplier),
                Expiry = w.Expiry, Ta = w.Ta, FriendlyUnits = w.FriendlyUnits, EnemyUnits = w.EnemyUnits, IncludeHero = w.IncludeHero, IncludeMinions = w.IncludeMinions, IncludeSelf = w.IncludeSelf,
                KeywordFilter = w.KeywordFilter, TraitsFilter = w.TraitsFilter,
            };
        }

        // ── 只读/诊断 ForTest（仅供 B529 合成夹具；⛔ 生产侧别调；不改变任何旧计数含义）────────────────────────────────
        /// <summary>原版倍率公式只读读数：furtherMultiplier → effectiveMultiplier（&gt;0 原值，否则 1）。</summary>
        public static int StructuredAtomAddStatsEffectiveMultiplierForTest(int furtherMultiplier)
        {
            return AtomAddStatsEffectiveMultiplier(furtherMultiplier);
        }

        /// <summary>原版 NewBuffStat vo0 固定值算式只读读数：truth rawChange × effectiveMultiplier（int 32 位 unchecked）。</summary>
        public static int StructuredAtomAddStatsScaledValueForTest(int rawChange, int furtherMultiplier)
        {
            return AtomAddStatsScaleValue(rawChange, AtomAddStatsEffectiveMultiplier(furtherMultiplier));
        }

        /// <summary>合成夹具专用：以给定 truth 原始增量/时限/furtherMultiplier 与显式目标表，直接调用同一 AtomAddStatsHandler.ExecuteRow（解码后执行体的同一入口）。
        /// expiry: TbPerm(0)/TbUntilEndOfTurn(1)/TbUntilPlayerTurnStart(2)。返回本步 statHits（原语返回真的目标数）；effectiveMultiplier 输出有效倍率。
        /// ⚠ 只练执行体 + 原语；认领/解码闸（fm 放行）由 B529 用 live truth 原位突变自然路径另验。计数只动真实 _atomRowComposerStatHits（runs/steps/hits/declined/drift 不走 Dispatch 不动）。</summary>
        public static int StructuredAtomRowComposerAddStatsSyntheticForTest(BattleContext ctx, int owner, UnitState[] targets,
            int melee, int ranged, int armour, int health, int expiry, int furtherMultiplier, out int effectiveMultiplier)
        {
            effectiveMultiplier = AtomAddStatsEffectiveMultiplier(furtherMultiplier);
            if (ctx == null || targets == null) return 0;
            if (expiry != TbPerm && expiry != TbUntilEndOfTurn && expiry != TbUntilPlayerTurnStart) throw new ArgumentOutOfRangeException("expiry");
            const string synthId = "B529_SYNTHETIC_ADDSTATS";
            var payload = new AtomAddStatsPayload { Melee = melee, Ranged = ranged, Armour = armour, Health = health, Expiry = expiry, FurtherMultiplier = furtherMultiplier };
            if (expiry == TbPerm)
            {
                payload.StatRow = new StructuredStatCostBuffRow { CardId = synthId, TriggerNumber = 0, Keyword = null, Ca = 30, Pa = 0, Melee = melee, Ranged = ranged, Armour = armour, Health = health, Ta = 30 };
            }
            else
            {
                payload.TimedRow = new StructuredTimedStatBuffRow
                {
                    CardId = synthId, Name = synthId, Tactic = true, Keyword = null, TriggerNumber = 0, Ca = 30, Pa = 0, Melee = melee, Ranged = ranged, Armour = armour, Health = health,
                    Expiry = expiry == TbUntilEndOfTurn ? TtbUntilEndOfTurn : TtbUntilPlayerTurnStart, Ta = 30,
                };
            }
            var row = new AtomRowComposerRowPlan
            {
                AbilityIndex = 0, LogicIndex = 0, Ca = 30, Kind = AtomRowComposerKindAddStats, Payload = payload, Handler = AtomAddStatsHandler.Instance,
                Modifiers = new AtomRowModifiers { FurtherMultiplier = furtherMultiplier },
            };
            var ec = new AtomRowExecuteContext
            {
                Ctx = ctx, Owner = owner, Step = row, StepIndex = 0, Targets = new List<UnitState>(targets),
                By = "B529合成·AddStats·expiry" + expiry + "·fm" + furtherMultiplier, ByRoot = "B529合成", SourceName = "B529合成",
                CastToken = "b529:synth:" + expiry + ":" + furtherMultiplier,
            };
            return AtomAddStatsHandler.Instance.ExecuteRow(ec);
        }
    }
}
