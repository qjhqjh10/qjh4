// StructuredAbility_AtomLegacyOwnerGuard.cs — 会话517 · 基础框架 M1-03：集中的只读旧 owner 让路守卫 `AtomLegacyOwnerGuard`
//
// ── 这是什么 ─────────────────────────────────────────────────────────────────────────────────────────────────
//   原先散落在各正文帧里的「这张卡仍归旧 owner ⇒ 本帧不认领/让回旧 lane」判据，收成一张只读规则表 `_rules`：
//     每条规则 = { Scope（哪个时机/帧在问）, RuleId（稳定 Id）, Owner（旧 owner 标签）, FixedReason（固定结果文案，动态包装时为 null）, Decide(card) }。
//     统一入口：`AtomLegacyOwnerGuard.Why(scope, card)` ⇒ null=无旧 owner 认领（新帧可继续）；非 null=逐字的原因/结果（旧实现原字符串）。
//                 `AtomLegacyOwnerGuard.IsClaimed(scope, card)` ⇒ bool。
//   规则只读旧 owner 自己的既有归属谓词（Structured*OwnsTacticCard / AtomFixedDamageCanonOf / LineC*OwnsForTest …），⛔ 不复制它们的白名单表、
//   不改任何旧 owner、不写状态、不计数、不掷随机；每次 Why 都按表内声明的先后逐条问，首个命中即返回（与旧 if 链逐例同序同结果）。
//
// ── 已集中（M1-03 本波；逐字保留旧结果）──────────────────────────────────────────────────────────────────────
//   · BuffOthersBulk（旧 BuffOthersBulkLegacyOwnerWhy）：11 条旧结构化战术 owner 让路，原序。帧内旧函数名保留为同义转发。
//   · CostChange（旧 CostChangeLegacyOwnerWhy）：v18/v21 事实表 + 11 条旧 owner，原序。旧函数名保留为转发。
//   · TacticAtomMix（旧 TacticAtomMixLegacyOwnerWhy）：先问 BuffOthersBulk（按旧包装「让路 …（已落账旧结构化战术 owner 优先）」），
//       再问线 C 付费战术帧 / 付费触发帧 / 旧通用原子 lane（v9 四卡 + v11 定值伤害事实表）；原序原串。旧函数名保留为转发。
//       该表同时服务 DamageNext 的第一道让路（旧实现即调用 TacticAtomMixLegacyOwnerWhy）。
//   · TacticDamageBulkAtom（旧 TacticDamageBulkLegacyAtomOwner）：v11 定值伤害事实表（AtomFixedDamageCanonOf）+ v9 多行战术伤害四卡
//       SOR43/DA47/TAU55/SW54 的反向让路（「不是正例白名单，是防止旧 v9/v11 已落账卡被截胡」原注释口径）；旧 bool 函数保留为转发。
//   · TacticDamageBulk（帧内原三条 if 链）：DamageHeal → 线 C 付费战术帧 → 旧通用原子 lane；原序原串。
//   · DamageHealYield（DamageNext 帧内原第二条 if）：StructuredDamageHealOwnsTacticCard 的旧文案。
//   · DrawNextYield（DrawNext 帧内原 UM36 让路）：StructuredDrawDeckOwnsTacticCard 的旧文案「…UM36 等旧白名单卡」。
//
// ── 登记但保留原位（不硬抽；与帧私有状态/时机强耦合，阶段2 随对应时机迁移）──────────────────────────────────────
//   见 `RetainedInPlace`：
//     · trigger_frames.keyword_preempt：EntryFrames_EventTriggers.cs `AtomTriggerLegacyOwnerPreempts`（按 keyword + chosen 状态问 11 个旧关键词 owner）。
//     · enchant_buff.w5_yield：EnchantBuff.cs 候选 plan 构建时 StructuredSpecialBuffOwnsTacticCard 让回 W5（夹在附魔私有 plan/漂移计数之间）。
//     · linec_paid.spirit_owner_preempt：LineC_PaidFrames.cs `LineCPaidLegacySpiritOwnerPreempts`（付费灵石帧内部预占）。
//     · kernel.gate.fact_card_exclusion：内核只读门/调度排序里 v18/v21 事实卡直接不归 v23（是路由优先级，不是帧内 owner 名单；留在内核原位）。
//   ⛔ 本波不改上述四处任何一行；认领集合不变（76 卡 + 已落账旧行原样）。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>问守卫的作用域（= 哪个帧/哪道让路在问；稳定值，供自省/断言）。</summary>
        internal enum AtomLegacyOwnerScope
        {
            BuffOthersBulk,         // 旧 BuffOthersBulkLegacyOwnerWhy（原始 owner 原因，不带「让路」包装）
            CostChange,             // 旧 CostChangeLegacyOwnerWhy（原始 owner 原因）
            TacticAtomMix,          // 旧 TacticAtomMixLegacyOwnerWhy（最终原因文案，含「让路 …」包装）
            TacticDamageBulkAtom,   // 旧 TacticDamageBulkLegacyAtomOwner（bool：v9 四卡 / v11 定值伤害事实表）
            TacticDamageBulk,       // DamageBulk 帧解码期三条让路（最终原因文案）
            DamageHealYield,        // DamageNext 帧解码期第二条让路（StructuredDamageHeal 最终文案）
            DrawNextYield,          // DrawNext 帧解码期 UM36 等旧 DrawDeck 卡让路（最终原因文案）
        }

        /// <summary>一条只读让路规则。Decide 返回 null=这张卡不归本规则旧 owner；非 null=原因/结果（旧实现逐字字符串）。</summary>
        internal sealed class AtomLegacyOwnerRule
        {
            internal readonly AtomLegacyOwnerScope Scope;
            internal readonly string RuleId;        // 稳定 Id（守卫清单/断言/自省用）
            internal readonly string Owner;         // 旧 owner 标签
            internal readonly string FixedReason;   // 固定结果文案（动态包装规则为 null）
            internal readonly Func<CardDef, string> Decide;
            internal AtomLegacyOwnerRule(AtomLegacyOwnerScope scope, string ruleId, string owner, string fixedReason, Func<CardDef, string> decide)
            {
                Scope = scope; RuleId = ruleId; Owner = owner; FixedReason = fixedReason; Decide = decide;
            }
        }

        /// <summary>登记但保留原位的让路/优先判据（只读清单；M1-03 不抽这些强耦合项）。</summary>
        internal sealed class AtomLegacyOwnerRetained
        {
            internal readonly string Id, Site, Note;
            internal AtomLegacyOwnerRetained(string id, string site, string note) { Id = id; Site = site; Note = note; }
        }

        /// <summary>集中只读守卫：所有已收编的旧 owner 让路都经这里问一次。</summary>
        internal static class AtomLegacyOwnerGuard
        {
            // ── 固定文案工厂：只有谓词为真才产出原因，否则 null ────────────────────────────────────────────────
            static Func<CardDef, string> Fixed(Func<CardDef, bool> claims, string reason)
            {
                return card => claims(card) ? reason : null;
            }

            // ── 规则表（只读；同一 Scope 内顺序 = 旧 if 链顺序；⛔ 运行期不增删改）───────────────────────────────
            static readonly AtomLegacyOwnerRule[] _rules = BuildRules();

            static AtomLegacyOwnerRule[] BuildRules()
            {
                var rules = new List<AtomLegacyOwnerRule>();

                // ── Scope.BuffOthersBulk：原 BuffOthersBulkLegacyOwnerWhy（StructuredAbility_AtomComposer_TacticBuffOthers2.cs）──
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_traitbuff_wave1", "StructuredTraitBuff(TraitBuff wave1)", "旧 owner structured_traitbuff_wave1(B04W2)", Fixed(StructuredTraitBuffOwnsTacticCard, "旧 owner structured_traitbuff_wave1(B04W2)")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_timedstatbuff_wave1", "StructuredTimedStatBuff", "旧 owner structured_timedstatbuff_wave1", Fixed(StructuredTimedStatBuffOwnsTacticCard, "旧 owner structured_timedstatbuff_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_statcostbuff_wave1", "StructuredStatCostBuff", "旧 owner structured_statcostbuff_wave1", Fixed(StructuredStatCostBuffOwnsTacticCard, "旧 owner structured_statcostbuff_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_costbuff_wave1", "StructuredCostBuff", "旧 owner structured_costbuff_wave1", Fixed(StructuredCostBuffOwnsTacticCard, "旧 owner structured_costbuff_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_control_wave1", "StructuredControl", "旧 owner structured_control_wave1", Fixed(StructuredControlOwnsTacticCard, "旧 owner structured_control_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_damageheal", "StructuredDamageHeal", "旧 owner structured_damageheal", Fixed(StructuredDamageHealOwnsTacticCard, "旧 owner structured_damageheal")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_damageheal_wave3", "StructuredDamageHealWave3", "旧 owner structured_damageheal_wave3", Fixed(StructuredDamageHealWave3OwnsTacticCard, "旧 owner structured_damageheal_wave3")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_drawdeck", "StructuredDrawDeck", "旧 owner structured_drawdeck", Fixed(StructuredDrawDeckOwnsTacticCard, "旧 owner structured_drawdeck")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_manahandbuff", "StructuredManaHandBuff", "旧 owner structured_manahandbuff", Fixed(StructuredManaHandBuffOwnsTacticCard, "旧 owner structured_manahandbuff")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_specialbuff_w5", "StructuredSpecialBuff(W5)", "旧 owner structured_specialbuff(W5)", Fixed(StructuredSpecialBuffOwnsTacticCard, "旧 owner structured_specialbuff(W5)")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.BuffOthersBulk, "buffothers.yield.structured_gsc45", "StructuredGsc45", "旧 owner structured_gsc45", Fixed(StructuredGsc45OwnsTactic, "旧 owner structured_gsc45")));

                // ── Scope.CostChange：原 CostChangeLegacyOwnerWhy（StructuredAbility_AtomComposer_TacticCostChange.cs）──
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.v18_fact_atom_cost_change_reduce", "旧 v18 事实表 atom_cost_change_reduce", "旧 v18 事实表 atom_cost_change_reduce(GOF37/TL41)", Fixed(AtomCostReduceIsFactCard, "旧 v18 事实表 atom_cost_change_reduce(GOF37/TL41)")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.v21_fact_heal_buff", "旧 v21 事实表", "旧 v21 事实表", Fixed(AtomHealBuffIsFactCard, "旧 v21 事实表")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_costbuff_wave1", "StructuredCostBuff", "旧 owner structured_costbuff_wave1(UM74/…)", Fixed(StructuredCostBuffOwnsTacticCard, "旧 owner structured_costbuff_wave1(UM74/…)")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_manahandbuff_wave1", "StructuredManaHandBuff", "旧 owner structured_manahandbuff_wave1(AM40/GSC54/SAU60/TL54/UM53)", Fixed(StructuredManaHandBuffOwnsTacticCard, "旧 owner structured_manahandbuff_wave1(AM40/GSC54/SAU60/TL54/UM53)")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_gsc45", "StructuredGsc45", "旧 owner structured_gsc45", Fixed(StructuredGsc45OwnsTactic, "旧 owner structured_gsc45")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_damageheal", "StructuredDamageHeal", "旧 owner structured_damageheal", Fixed(StructuredDamageHealOwnsTacticCard, "旧 owner structured_damageheal")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_damageheal_wave3", "StructuredDamageHealWave3", "旧 owner structured_damageheal_wave3", Fixed(StructuredDamageHealWave3OwnsTacticCard, "旧 owner structured_damageheal_wave3")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_control_wave1", "StructuredControl", "旧 owner structured_control_wave1", Fixed(StructuredControlOwnsTacticCard, "旧 owner structured_control_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_traitbuff_wave1", "StructuredTraitBuff", "旧 owner structured_traitbuff_wave1", Fixed(StructuredTraitBuffOwnsTacticCard, "旧 owner structured_traitbuff_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_timedstatbuff_wave1", "StructuredTimedStatBuff", "旧 owner structured_timedstatbuff_wave1", Fixed(StructuredTimedStatBuffOwnsTacticCard, "旧 owner structured_timedstatbuff_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_statcostbuff_wave1", "StructuredStatCostBuff", "旧 owner structured_statcostbuff_wave1", Fixed(StructuredStatCostBuffOwnsTacticCard, "旧 owner structured_statcostbuff_wave1")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_drawdeck", "StructuredDrawDeck", "旧 owner structured_drawdeck", Fixed(StructuredDrawDeckOwnsTacticCard, "旧 owner structured_drawdeck")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.CostChange, "costchange.yield.structured_specialbuff_w5", "StructuredSpecialBuff(W5)", "旧 owner structured_specialbuff(W5)", Fixed(StructuredSpecialBuffOwnsTacticCard, "旧 owner structured_specialbuff(W5)")));

                // ── Scope.TacticAtomMix：原 TacticAtomMixLegacyOwnerWhy（StructuredAbility_AtomComposer_TacticAtomMix.cs；DamageNext 第一道让路也用它）──
                //   第 1 条：旧实现先问 BuffOthersBulkLegacyOwnerWhy，命中则按旧格式包装（内部原始原因仍在 BuffOthersBulk 作用域，不重复抄表）。
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticAtomMix, "mix.yield.structured_body_owner", "旧结构化战术 owner（BuffOthersBulk 表）", null,
                    card => { string bw = Why(AtomLegacyOwnerScope.BuffOthersBulk, card); return bw != null ? "让路 " + bw + "（已落账旧结构化战术 owner 优先）" : null; }));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticAtomMix, "mix.yield.linec_paid_tactic_frame", "旧线 C 付费战术帧", "让路 旧线 C 付费战术帧 owner 优先（让回旧 lane）", Fixed(LineCPaidTacticFrameOwnsForTest, "让路 旧线 C 付费战术帧 owner 优先（让回旧 lane）")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticAtomMix, "mix.yield.linec_paid_trigger_frame", "旧线 C 付费触发帧", "让路 旧线 C 付费触发帧 owner 优先（让回旧 lane）", Fixed(LineCPaidFrameOwnsForTest, "让路 旧线 C 付费触发帧 owner 优先（让回旧 lane）")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticAtomMix, "mix.yield.legacy_atom_lane_v9_v11", "旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）", "让路 旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）",
                    card => IsClaimed(AtomLegacyOwnerScope.TacticDamageBulkAtom, card) ? "让路 旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）" : null));

                // ── Scope.TacticDamageBulkAtom：原 TacticDamageBulkLegacyAtomOwner（StructuredAbility_AtomComposer_TacticDamageBulk.cs:116）──
                //   「⛔ 不是正例白名单，只是让路判据」：旧通用原子 lane 的固定归属（v11 私有事实表 + v9 已落账四卡）。
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticDamageBulkAtom, "legacy_atom.v11_fixed_damage_canon", "旧 v11 定值伤害（AtomFixedDamageCanonOf 私有事实表）", null,
                    card => string.IsNullOrEmpty(card.Id) ? null : (AtomFixedDamageCanonOf(card.Id) != null ? "v11_fixed_damage_canon" : null)));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticDamageBulkAtom, "legacy_atom.v9_multiline_tactic_damage_cards", "旧 v9 多行战术伤害已落账四卡（SOR43/DA47/TAU55/SW54）", null,
                    card =>
                    {
                        string id = card.Id;
                        if (string.IsNullOrEmpty(id)) return null;
                        return string.Equals(id, "SOR43", StringComparison.Ordinal) || string.Equals(id, "DA47", StringComparison.Ordinal)
                            || string.Equals(id, "TAU55", StringComparison.Ordinal) || string.Equals(id, "SW54", StringComparison.Ordinal) ? id : null;
                    }));

                // ── Scope.TacticDamageBulk：DamageBulk 帧 TryDecodeTruth 原三条 if（同一文件 :461-463）──
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticDamageBulk, "damage_bulk.yield.structured_damageheal", "StructuredDamageHeal", "旧结构化 DamageHeal 战术 owner 优先（让回旧 lane）", Fixed(StructuredDamageHealOwnsTacticCard, "旧结构化 DamageHeal 战术 owner 优先（让回旧 lane）")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticDamageBulk, "damage_bulk.yield.linec_paid_tactic_frame", "旧线 C 付费战术帧", "旧线 C 付费战术帧 owner 优先（让回旧 lane）", Fixed(LineCPaidTacticFrameOwnsForTest, "旧线 C 付费战术帧 owner 优先（让回旧 lane）")));
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.TacticDamageBulk, "damage_bulk.yield.legacy_atom_lane_v9_v11", "旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）", "旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）",
                    card => IsClaimed(AtomLegacyOwnerScope.TacticDamageBulkAtom, card) ? "旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）" : null));

                // ── Scope.DamageHealYield：DamageNext 帧 TryDecodeTruth 原第二条 if（StructuredAbility_AtomComposer_TacticDamageNext.cs:451）──
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.DamageHealYield, "damage_next.yield.structured_damageheal", "StructuredDamageHeal", "旧结构化 DamageHeal 战术 owner 优先（让回旧 lane）", Fixed(StructuredDamageHealOwnsTacticCard, "旧结构化 DamageHeal 战术 owner 优先（让回旧 lane）")));

                // ── Scope.DrawNextYield：DrawNext 帧 TryDecodeTruth 原 UM36 等旧 DrawDeck 卡让路（StructuredAbility_AtomComposer_TacticDrawNext.cs:218）──
                rules.Add(new AtomLegacyOwnerRule(AtomLegacyOwnerScope.DrawNextYield, "draw_next.yield.structured_drawdeck", "StructuredDrawDeck(wave1/B06；UM36 等旧白名单卡)", "旧结构化 DrawDeck owner 优先（让回旧 lane：UM36 等旧白名单卡）", Fixed(StructuredDrawDeckOwnsTacticCard, "旧结构化 DrawDeck owner 优先（让回旧 lane：UM36 等旧白名单卡）")));

                return rules.ToArray();
            }

            static readonly AtomLegacyOwnerRetained[] _retained = new[]
            {
                new AtomLegacyOwnerRetained("trigger_frames.keyword_preempt", "Core/StructuredAbility_AtomComposer_EntryFrames_EventTriggers.cs · AtomTriggerLegacyOwnerPreempts",
                    "按 keyword(+chosen) 依次问 11 个旧关键词 owner（StructuredPilot/…/StructuredRally97）；依赖事件帧私有 keyword/chosen 上下文，阶段2 随事件时机迁移。"),
                new AtomLegacyOwnerRetained("enchant_buff.w5_yield", "Core/StructuredAbility_AtomComposer_EnchantBuff.cs · TryGetStructuredEnchantBuffCandidatePlan",
                    "候选 plan 构建期 StructuredSpecialBuffOwnsTacticCard 让回旧 W5；夹在附魔私有 plan 与漂移计数之间，阶段2 附魔轨保留原位。"),
                new AtomLegacyOwnerRetained("linec_paid.spirit_owner_preempt", "Core/StructuredAbility_AtomComposer_LineC_PaidFrames.cs · LineCPaidLegacySpiritOwnerPreempts",
                    "付费灵石帧（trigger600）内部旧 owner 预占；付费帧本波只登记不改内部，阶段2 付费时机迁移时收编。"),
                new AtomLegacyOwnerRetained("kernel.gate.fact_card_exclusion", "Core/StructuredAbility_AtomComposer.cs · AtomRowComposerCompileForGate",
                    "只读门/调度排序中 v18/v21 事实卡（AtomCostReduceIsFactCard/AtomHealBuffIsFactCard）直接不归 v23；属跨 lane 路由优先级而非帧内 owner 名单，保留内核原位。"),
            };

            /// <summary>全部只读规则（声明顺序）。</summary>
            internal static IReadOnlyList<AtomLegacyOwnerRule> Rules { get { return _rules; } }

            /// <summary>登记但保留原位的让路/优先判据（只读清单）。</summary>
            internal static IReadOnlyList<AtomLegacyOwnerRetained> RetainedInPlace { get { return _retained; } }

            /// <summary>统一询问入口：card 在 scope 下是否仍归旧 owner？null=不归旧 owner（新帧可继续）；非 null=旧实现逐字原因/结果。</summary>
            internal static string Why(AtomLegacyOwnerScope scope, CardDef card)
            {
                if (card == null) return null;
                for (int i = 0; i < _rules.Length; i++)
                {
                    var r = _rules[i];
                    if (r.Scope != scope) continue;
                    string why = r.Decide(card);
                    if (why != null) return why;
                }
                return null;
            }

            /// <summary>统一询问入口（bool）：card 在 scope 下是否仍归旧 owner。</summary>
            internal static bool IsClaimed(AtomLegacyOwnerScope scope, CardDef card)
            {
                return Why(scope, card) != null;
            }

            /// <summary>M1-04：任一已登记作用域命中（该卡仍归某个旧 owner/旧通用原子 lane）⇒ true。供唯一通用正文帧接管前统一让路；只读、零计数。</summary>
            internal static bool AnyClaimed(CardDef card)
            {
                if (card == null) return false;
                for (int i = 0; i < _rules.Length; i++)
                {
                    var r = _rules[i];
                    if (r.Decide(card) != null) return true;
                }
                return false;
            }

            /// <summary>自省：某作用域内按声明顺序的规则 Id 列表（只读快照）。</summary>
            internal static string[] RuleIds(AtomLegacyOwnerScope scope)
            {
                var list = new List<string>();
                for (int i = 0; i < _rules.Length; i++) if (_rules[i].Scope == scope) list.Add(_rules[i].RuleId);
                return list.ToArray();
            }
        }
    }
}
