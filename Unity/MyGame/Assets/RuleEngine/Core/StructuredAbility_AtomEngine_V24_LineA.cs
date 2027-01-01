// StructuredAbility_AtomEngine_V24_LineA.cs — 会话505 · 并行扩展槽 · 线 A「正文原子」（正文新原子：FixedDamage / Stun / Draw / buffMana / RemoveTrait / createCardInHand / SummonUnit …）
//
// ── 约定（三线并行：各改各的槽，⛔ 不改 V23 外观 / AtomComposer 内核 / Builtin* / AtomEngine.cs / 别的槽）──────────
//   · 本槽只由 RuleCore.AtomComposerEnsureKernel() 在进程内首次进入内核时调用一次（已在内核 lock 内、内置注册之后）；⛔ 不要别处调用。
//   · 在这里注册线 A 自己的原子 handler（AtomRowHandler 子类；Kind 全局唯一，建议以 "LineA." 或原子名命名，⛔ 与内置 Heal/AddStats/AddTrait 撞键）。
//   · 新原子实现放自己新建的 Core 文件（namespace RuleEngine；public static partial class RuleCore 内的嵌套类或独立 helper 均可），
//       载荷类继承 AtomRowPayload；解码/投影/执行全封装在自己的 handler 内（内核不认识任何新 Kind，没有 switch）。
//   · 非单位行（例如 Draw 抽施放方玩家）：handler 的 TryDecodeRow 需要一行非单位目标规格时，线 A 可在自己的模块里再写一个非单位 AtomRowTargetAdapter
//       （Subject = AtomRowTargetSubject.Player 或 None，Resolve 直接返回 Status=Ok、Targets 空表，不调 ResolveUnitTargets），并在本槽同时 AtomComposerRegisterTargetAdapter(...)。
//       注意：目标适配器按注册顺序询问，内置 ta30_chosen 最先；新适配器只应认领自己负责的 truth targetCriteria 形状（如 ta0/中性），不抢 ta30。
//   · handler 三态：NotMine（不是我的 ca/形状 → 内核继续问下一个）/ Accepted（填 row.Payload）/ Rejected（形状归我但不合 → 整卡拒认）。
//       内置 handler 只认 ca20 / ca30；其它 ca（ca0/ca10/ca60/ca70/ca100/ca130…）默认无人认领。若新原子与内置同 ca，须保证自己认领的形状不与内置封闭形状重叠。
//   · 执行：ExecuteRow(ec) 只用 ec.Step.Payload、ec.Targets（非单位行为空表，用 ec.Owner/ec.Ctx/ec.Binding）、ec.By/ec.CastToken 等；返回本步 fired（hits 口径自定并在断言钉住）。
//       只调用既有唯一原语（规则盒 HealUnit / Hurt / Draw / Scb… / Tb… 等），⛔ 不另造伤害/治疗/抽牌/到期器/RNG；写日志沿用 ec.By 前缀；新计数不要抢旧 9 个字段含义。
//   · 禁止：按卡号白名单/逐卡事实表认领；读取 row.Dormant 去施加；在 handler 里吞异常或改 truth/CardDef；在本槽注册内置键（重复键会被忽略返回 false）。
//   · 详细成员契约/示例/断言写法 → _tmp_view/s505_agents/composer_base/API.md。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 A 注册槽（初始为空；行为与拆分前完全一致）。在这里注册线 A 的原子 handler（及非单位行需要的目标适配器）。</summary>
        internal static void RegisterRowComposerLineA()
        {
            // 线 A · A1 正文原子（实现见 StructuredAbility_AtomComposer_LineA_RowAtoms.cs；不认卡号，只按 truth 封闭形状认领）：
            //   · 非单位目标适配器 linea_ca0_draw_any：只认 ca0 drawCard 且 targetCriteria 严格缺席/any 的行（Subject=Player，Resolve=Ok+空表）。
            //     注册在列尾：内置 ta30_chosen 最先问，本适配器不抢任何单位行。
            //   · 三个原子 handler：固定 Normal 伤害 ca10 → Hurt；无闸固定眩晕 ca130 → CtlStunOne；施放方固定 1 张抽牌 ca0 → RuleCore.Draw。
            AtomComposerRegisterTargetAdapter(LineACa0DrawAnyAdapter.Instance);
            // 会话512 draw2：ca0 抽牌扩容适配器 linea_ca0_draw_expanded（只认 ta65 定向抽 / ta0 带残格；旧严格中性 any 仍由上一行先认领）
            AtomComposerRegisterTargetAdapter(LineACa0DrawExpandedAdapter.Instance);
            AtomComposerRegisterHandler(LineAFixedDamageHandler.Instance);   // Kind = "LineA.FixedDamage"
            AtomComposerRegisterHandler(LineAStunHandler.Instance);          // Kind = "LineA.Stun"
            AtomComposerRegisterHandler(LineADrawExpandedHandler.Instance);  // Kind = "LineA.DrawExpanded"（会话512 draw2；须先于旧 Draw）
            AtomComposerRegisterHandler(LineADrawHandler.Instance);          // Kind = "LineA.Draw"
            // 会话506 · 线 A 第二阶段（A3）：ca30 buffOthers · buffType4 removeTrait（纯存在词 stealth(70)/camouflage(985) → 整条摘 trait）。
            //   实现见 StructuredAbility_AtomComposer_LineA_RemoveTrait.cs；不注册新适配器/帧（复用内置 ta30 与 LineB ta10_allfiltered_clean 等既有形状）。
            AtomComposerRegisterHandler(LineARemoveTraitHandler.Instance);   // Kind = "LineA.RemoveTrait"
            // 会话509 · 线 A 第四原子：ca110 destroy（只解 chosenAbility==110 行；已注册单位适配器 ta30/ta10 clean/ta90/ta110 封闭形 → 唯一原语 CtlDestroyOne；
            //   实现见 StructuredAbility_AtomComposer_LineA_Destroy.cs；不认卡号，不注册新适配器/帧）。
            AtomComposerRegisterHandler(LineADestroyHandler.Instance);       // Kind = "LineA.Destroy"
            // 会话509 · 线 A A4：ca60 buffMana 固定资源增量（实现见 StructuredAbility_AtomComposer_LineA_Mana.cs）。
            //   · 非单位适配器 linea_ca60_mana：只认 chosenAbility==60 的行（Subject=Player，Resolve=Ok+空表）；排在列尾、线 B/C 之前，不抢任何非 ca60 行。
            //   · handler LineA.BuffMana：manaBuff 固定正增量封闭形 → 既有唯一 ca60 行原语 RunManaBuffRowOfEnchantment；自带运行期 abilityMana 列核对钩。
            AtomComposerRegisterTargetAdapter(LineACa60ManaAdapter.Instance);
            AtomComposerRegisterHandler(LineAManaBuffHandler.Instance);       // Kind = "LineA.BuffMana"
            // 会话510 · 线 A A4：ca100 createCardInHand 固定模板确定造牌（实现见 StructuredAbility_AtomComposer_LineA_CreateFixed.cs）。
            //   · 非单位适配器 linea_ca100_create_fixed：只认 chosenAbility==100 且 unitsToSummon 非空 +（单模板 或 固定列表 all!=0）的行（Subject=Player，Resolve=Ok+空表）；
            //     排在列尾（内置 ta30_chosen 之后、线 B/C 之前）；动态池空表/多模板随机一律 NotMine 交 D2b/D2a/旧 owner。
            //   · handler LineA.CreateFixed：唯一原语 RunCreateCardInHandRowOfEnchantment（B115）；同行休眠残键只入闸/投影不施加。
            AtomComposerRegisterTargetAdapter(LineACa100CreateFixedAdapter.Instance);
            AtomComposerRegisterHandler(LineACreateFixedHandler.Instance);   // Kind = "LineA.CreateFixed"
            // 会话511 · Wave4 原子补全：ca140/150/300/301 Recall/回手·回牌库（实现见 StructuredAbility_AtomComposer_LineA_Recall.cs）。
            //   · 纯 handler：只收内置 ta30_chosen 单位行（目标适配器仍由内置提供，本槽不新增适配器）；非 ta30 目标域（ta20/ta10/ta50/ta60）一律 NotMine 交旧 owner。
            //   · 回手 → 唯一原语 DoReturn(hand)；回牌库 → DoReturn(deck/decktop, originalRecallInsert:true) 照原版 AddCardInPlayToDeck 单次随机槽/落顶仍吃随机。
            AtomComposerRegisterHandler(LineARecallHandler.Instance);   // Kind = "LineA.Recall"
            // 会话511 · 线 A Wave4 A5：ca250 autoPlayFromHand · ta140 previousAbilityTargets 直接携带闭形（实现见 StructuredAbility_AtomComposer_LineA_AutoPlay.cs）。
            //   · 非单位适配器 linea_ca250_autoplay_ta140：只认 chosenAbility==250 ∧ targetsAffected==140 ∧ selectFromChooseResolution==0 的行（Subject=Player，Resolve 不调 ResolveUnitTargets，仅前置闸）；
            //     排在列尾（内置 ta30_chosen 与既有线 A 适配器之后、线 B/C 之前）；ta150（过滤/多轮）/ta50（手牌选择窗 D1）一律 NotMine 交旧路。
            //   · handler LineA.AutoPlayFromHand：唯一原语 DeployFree(fromHand:true)（牌主棋盘、免费、兑现手牌加成/Rally、DeploySource=AutoPlayFromHand、TroopsPlayed++）。
            AtomComposerRegisterTargetAdapter(LineACa250AutoPlayAdapter.Instance);
            AtomComposerRegisterHandler(LineAAutoPlayHandler.Instance);   // Kind = "LineA.AutoPlayFromHand"
            // 会话511 · 线 reanimate：ca430 reanimate 原子 + ta10 onlyRemnants 适配器 + 专属战术入口帧（实现见 StructuredAbility_AtomComposer_LineA_Reanimate.cs）。
            //   · 适配器 linea_ta10_only_remnants：只认 ca430 行的 ta10 友方只留残骸封闭形，收件人交 ResolveUnitTargets；不抢 ta30（内置先问）。
            //   · handler LineA.Reanimate：唯一重置口 ReanimateRemnantInPlace + 既有进场收尾；修饰/兄弟载荷非中性或目标形未证 ⇒ Rejected 整卡回落旧路。
            //   · 帧 linea_reanimate_tactic（Order=40；内置 trigger0_tactic Order=0 先评估）：只收整卡全部行 ca430 的普通打出战术；运行期投影复用内置帧同一套只读核对。
            AtomComposerRegisterTargetAdapter(LineAReanimateOnlyRemnantsAdapter.Instance);
            AtomComposerRegisterHandler(LineAReanimateHandler.Instance);       // Kind = "LineA.Reanimate"
            AtomComposerRegisterEntryFrame(LineAReanimateTacticFrame.Instance);   // FrameKey = "linea_reanimate_tactic"
            // 会话512 · 线 summonbuff（战术正文召唤变体；实现见 StructuredAbility_AtomComposer_TacticSummonVariant.cs）。
            //   · 适配器 linea_ca70_summon_fixed：只认 ca70 确定模板行（单模板或 all!=0 固定列表）+ 休眠目标∈{严格中性,纯ta120}；Resolve=Ok+空表（不调 ResolveUnitTargets，0 RNG）。
            //   · 适配器 linea_ca3_vfx_neutral：只认「同卡 truth 含 ca70 行」的 ca3 中性空效果行（Subject=None）；其它 ca3 卡仍归 B14/旧路。
            //   · handler LineA.SummonFixed：唯一行原语 RunSummonUnitRowOfEnchantment（B115，逐轮 ca70 GetCardToSummon 支①② → DeployFree(Summon)）。
            //   · handler LineA.VfxOnly：ca3 doOnlyVfx 规则层 no-op（fired 恒 0）；同行 summon 等死载荷只入闸不施加。
            //   · 帧 linea_summon_variant_tactic（Order=44；内置 trigger0_tactic Order=0 先评估）：整卡全部行 ∈ {ca70 SummonFixed, ca3 VfxOnly 中性} 的普通打出战术。
            AtomComposerRegisterTargetAdapter(LineACa70SummonFixedAdapter.Instance);
            AtomComposerRegisterTargetAdapter(LineACa3VfxNeutralAdapter.Instance);
            AtomComposerRegisterHandler(LineASummonFixedHandler.Instance);      // Kind = "LineA.SummonFixed"
            AtomComposerRegisterHandler(LineAVfxOnlyHandler.Instance);          // Kind = "LineA.VfxOnly"
            AtomComposerRegisterEntryFrame(LineASummonVariantTacticFrame.Instance);   // FrameKey = "linea_summon_variant_tactic"
            // 会话513 damage2：普通战术 trigger0 ca10 doDamage 批量帧（只在本槽注册帧；私有 handler/适配器不进全局表）
            AtomComposerRegisterEntryFrame(TacticDamageBulkTrigger0Frame.Instance);
        }
    }
}
