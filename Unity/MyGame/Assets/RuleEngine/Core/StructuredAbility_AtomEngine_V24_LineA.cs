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
            AtomComposerRegisterHandler(LineAFixedDamageHandler.Instance);   // Kind = "LineA.FixedDamage"
            AtomComposerRegisterHandler(LineAStunHandler.Instance);          // Kind = "LineA.Stun"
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
        }
    }
}
