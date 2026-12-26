// SororitasTalentLegacy.cs — SOR1 Erika Luminas 才能卡「Fury of the Righteous / 正义的怒火」的**用户拍板口径**（会话446）
//
// ============================ 口径（用户 2026-12-26 明确选定） ============================
//   用户原话：「SOR1 这个是以前的效果，我决定使用以前的效果」；随后在澄清选项里选定
//   **「经典用旧版 3/7，其余官方 5」**：
//     · 经典模式（`GameMode.Classic`）：旧版效果 —— 基础仍 `Deal 1 damage`；
//       信仰 ≥ 3：额外造成 2 点伤害（与基础合计 3 点）；信仰 ≥ 7：再对**同一目标**额外造成眩晕。
//       信仰是阈值不是开销（既有 `FaithOps` 口径，不扣信仰）；7 门槛不是「取代 3」——两条付费组各自按门槛激活，
//       所以信仰 ≥ 7 时 +2 伤害与眩晕都生效。
//     · 其余全部模式：官方现行效果 —— 信仰 ≥ 5：额外造成 2 点伤害；没有眩晕段、没有 3 门槛。
//   卡面显示层（`CardPresentation/Core/OfflineCardTextPatch.cs`）已经是这个口径：经典显示离线最终 3/7 改文，
//   其它模式显示官方 `Faith_cost_x,5`。本轮只把**规则结算**接到同一口径上。
//
// ============================ 为什么需要这一层 ============================
//   `cards_engine.json` 中该卡官方原始字段：`triggerAbilityIndices` ab1 trigger=605(UseFaith) **triggerValue=5**、
//   `abilityDamage` ab1=2；官方本地化 `Card_Description/8901…` en/zh 均是 `((Faith_cost_x,5))` 额外造成2点伤害。
//   但 `cards_engine.json` 的英文规则解析列 `Desc` 写的是 `4 ☀: Deal 2 additional damage` ⇒ 既有
//   `EffectText.Parse(Desc)`（`RuleCore.TacticOpsOf`）只产出 cost=4 的一段 deal2；既不是用户要的经典 3/7，
//   也不是官方 5。原版数据/规则引擎里都没有经典旧版 3/7 的机器可读数据（旧版只存在于用户认可的离线改文），
//   所以这里是**显式特例**，只认这一个卡 id、只在取「这一局实际要结算的战术 ops」时改写，不污染静态解析表/
//   官方本地化/卡片数据，也不影响其它 1128 张卡。
//
//   🔶 用户口径（非原版官方现行数据）：经典 3/7、其余 5 的数值来自用户 2026-12-26 拍板（经典旧版 3/7 的
//      来源 = 用户此前认可的离线最终改文 `E:/warpforge/10_安卓离线重建/src/cardtext.js:48` 的旧版效果）。
//      引擎接入方式（在 TacticOpsOf(card, ctx) 处改写 ops）是本工程既有规则引擎的实现手段，不是原版代码。
//
//   生效范围：`RuleCore.TacticOpsOf(card, ctx)`（`EffectResolver.CanPlayTactic` 与 `PlayTacticCore` 共用）——
//   `PlayTacticCore` 拿到的就是改写后的 ops，后续 `ChargePaidGroups`（信仰阈值判定）、`ResolveOps`（实际伤害/眩晕）、
//   `EmitTacticAbilityUseTriggers`（605 演出）全部读同一份 ⇒ 结算/演出不会各算各的。无 ctx 的静态解析口
//   `TacticOpsOf(card)` / `CardDef.FaithOps` / `EffectText` 工具保持原样，仅作静态分析。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    /// <summary>SOR1 才能卡的用户拍板口径改写（见文件头）。唯一入口 <see cref="Apply"/>，只读改写本次新解析出的 ops。</summary>
    public static class SororitasTalentLegacy
    {
        /// <summary>Fury of the Righteous（SOR1 Erika Luminas 的才能卡）。</summary>
        public const string Sor1TalentId = "8901e35c5de30eb48804da6651cfb132";

        public const int ClassicDamageThreshold = 3;
        public const int ClassicStunThreshold = 7;
        public const int OfficialDamageThreshold = 5;

        /// <summary>是否走经典旧版（只有明确 `GameMode.Classic`；其它模式一律官方现行）。</summary>
        public static bool UsesClassicLegacy(GameMode mode) { return mode == GameMode.Classic; }

        /// <summary>
        /// 把 `EffectText.Parse` 刚产出的 SOR1 ops 改成当前模式应结算的那一份。
        /// 只动本卡；其它卡 / 无法识别的解析结果一律原样返回（⛔ 不猜）。
        /// </summary>
        public static List<EffectOp> Apply(CardDef card, GameMode mode, List<EffectOp> ops)
        {
            if (card == null || ops == null) return ops;
            if (!string.Equals(card.Id, Sor1TalentId, StringComparison.Ordinal)) return ops;

            // 找到「信仰付费组的伤害段」：官方 Desc 解析为 `deal 2 additional damage`、cost=4、costKind=faith。
            // 只认这一段；基础 `Deal 1 damage`（cost 0）保持不动。
            EffectOp paidDamage = null;
            bool alreadyHasStun = false;
            for (int i = 0; i < ops.Count; i++)
            {
                var op = ops[i];
                if (op == null) continue;
                if (paidDamage == null && op.Verb == "deal" && op.Cost > 0 && op.Amount == 2
                    && EffectText.CostKindOf(op.CostKind) == "faith")
                    paidDamage = op;
                if (op.Verb == "stun" && op.Cost > 0 && EffectText.CostKindOf(op.CostKind) == "faith")
                    alreadyHasStun = true;
            }
            if (paidDamage == null) return ops;   // 数据改版/解析失败：不改写，保持原样可诊断

            if (UsesClassicLegacy(mode))
            {
                // ── 经典：旧版 3/7 ─────────────────────────────────────────────
                paidDamage.Cost = ClassicDamageThreshold;
                if (!alreadyHasStun)
                {
                    // 7 信仰：再对**同一目标**眩晕。`prev` = 上一条效果打中的那个目标（基础 1 + 额外 2 都打它）；
                    // 目标已死不转火到别的单位（DoStun 的 prev 支会映射棋盘占位者/空过）。
                    ops.Add(new EffectOp
                    {
                        Verb = "stun",
                        Amount = 1,
                        Cost = ClassicStunThreshold,
                        CostKind = "faith",
                        Source = "((Faith_cost_x,7))：额外造成眩晕（SOR1 经典旧版 · 用户口径）",
                        Target = new EffectTargetSpec
                        {
                            Raw = "(经典旧版 7 信仰：再眩晕上一条效果的目标 —— it)",
                            Side = "prev",
                            Kind = "prev",
                            Count = 1,
                        },
                    });
                }
            }
            else
            {
                // ── 其余模式：官方现行 5 信仰，只额外 2 点伤害、无眩晕 ─────────────
                paidDamage.Cost = OfficialDamageThreshold;
            }
            return ops;
        }
    }

    public static partial class RuleCore
    {
        /// <summary>
        /// 本局实际要结算的战术 ops = 静态解析 <see cref="TacticOpsOf(CardDef)"/> ＋ 用户拍板的模式口径改写
        /// （目前唯一一条：SOR1 经典旧版 3/7、其余官方 5，见 <see cref="SororitasTalentLegacy"/>）。
        /// 只给对局内消费方（`CanPlayTactic` / `PlayTacticCore`）用；静态分析/卡面工具仍用单参版。
        /// </summary>
        public static List<EffectOp> TacticOpsOf(CardDef card, BattleContext ctx)
        {
            var ops = TacticOpsOf(card);
            if (ctx == null) return ops;
            return SororitasTalentLegacy.Apply(card, ctx.PlayMode, ops);
        }
    }
}
