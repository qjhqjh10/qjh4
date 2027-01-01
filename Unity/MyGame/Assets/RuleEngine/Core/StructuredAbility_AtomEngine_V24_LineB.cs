// StructuredAbility_AtomEngine_V24_LineB.cs — 会话505 · 并行扩展槽 · 线 B「目标面/闸」（把现有 Heal/AddStats/AddTrait 扩到 ta10 / ta20 / ta120 / ta90 / ta110、maxTargets 随机裁剪、条件过滤）
//
// ── 约定（三线并行：各改各的槽，⛔ 不改 V23 外观 / AtomComposer 内核 / Builtin* / AtomEngine.cs / 别的槽）──────────
//   · 本槽只由 RuleCore.AtomComposerEnsureKernel() 在进程内首次进入内核时调用一次（已在内核 lock 内、内置 ta30_chosen 注册之后）；⛔ 不要别处调用。
//   · 在这里注册线 B 自己的目标适配器（AtomRowTargetAdapter 子类；Shape 全局唯一，建议 "ta10_..." 等；⛔ 与内置 "ta30_chosen" 撞键——重复键忽略返回 false）。
//   · 新适配器实现放自己新建的 Core 文件（namespace RuleEngine；可继承 AtomUnitTargetAdapterBase）：
//       – TryClassify(tc, ai, li, lg, out spec, out why)：只认领自己负责的 truth targetCriteria 形状（如 pure ta10/ta20/ta120/ta90/ta110；条件/筛选格按真实读放开），
//          产出 AtomRowTargetSpec { Shape, Ta, Subject=Unit, Criteria, FriendlyUnits/EnemyUnits/Include*/MaxTargets/TargetSelectMethod… }，可放 AdapterData。
//       – Resolve(rc)：⛔ 不新造平行解算器；继承 AtomUnitTargetAdapterBase 即默认走共享契约 ResolveUnitTargets（CasterSeat=rc.Owner, ThisCard=null, ActingCard=null, Chosen=rc.Chosen, CriteriaRow=行 truth, Role=rc.Role, CommitRandom=true）。
//          需 acting/this 归属（ta120 actingCard 等）或随机提交策略时覆盖 BuildRequest（可读 rc.Binding / rc.Step / rc.Resolved 前序步目标表）。
//       – AcceptsTargetStatus(status)：默认只收 Ok/Empty（Indeterminate/Unsupported/NeedsRandomCommit/NeedsChoice/InvalidRequest ⇒ 整卡不认领零计数）；随机裁剪提交/三值策略覆盖此方法（并确保 CommitRandom 时机/顺序有实读依据与 RNG 断言）。
//       – RuntimeProjectionWhy(pc)：行级运行期投影附加核对（36 格 criteria 通用核对已在内置帧，不需重复）；返回 null=吻合。
//   · 范围提醒：内置 handler（Heal/AddStats/AddTrait）解码时把 ta 写进 StatRow/TimedRow/TraitRow 的 Ta 与池旗标（来自 spec.Criteria）；它们目前只接受 Subject=Unit 行。
//       线 B 若发现某 atom 的限时/永久原语需要额外上下文，应在自己模块处理或提出接口需求，⛔ 不直接改 BuiltinAtoms（若确需内核新增通用能力，交主对话裁定）。
//   · maxTargets 随机裁剪：随机裁剪属于 Resolve（预解阶段，全部行先解齐后才 runs++/执行）；⛔ 不在 handler.ExecuteRow 内掷骰。
//   · 禁止：按卡号认领；在自建 Resolve 里重写一套筛选/裁剪公式绕过 ResolveUnitTargets；修改 truth/CardDef/旧 9 计数口径；在本槽注册原子/入口帧。
//   · 详细成员契约/示例/断言写法 → _tmp_view/s505_agents/composer_base/API.md。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 B 注册槽（会话505 · B1 目标面扩展 I）：只注册本线目标适配器，顺序在内置 ta30_chosen 之后、LineC 之前。
        /// 模块：Core/StructuredAbility_AtomComposer_LineB_Targets.cs；不注册任何原子 handler / 入口帧。</summary>
        internal static void RegisterRowComposerLineB()
        {
            // ta10 allFiltered 干净封闭形（只收可交 ResolveUnitTargets/TargetCriteriaEval.Matches 确定性解的格；其余 NotMine 零 Drift）。
            AtomComposerRegisterTargetAdapter(LineBTa10AllFilteredCleanAdapter.Instance);   // Shape = "ta10_allfiltered_clean"
            // ta120 friendlyHero（显式 ActingCard=WarlordOfSide(ctx, owner) → 施放方督军单例）。
            AtomComposerRegisterTargetAdapter(LineBTa120FriendlyHeroAdapter.Instance);      // Shape = "ta120_friendly_hero"
            // 会话508 · 线 B 扩展 II（模块 StructuredAbility_AtomComposer_LineB_Ta90Ta110.cs；只收共享契约 ResolveUnitTargets 完整处理的封闭形）：
            // ta90 targetIfMeetsCriteria：施放时点定目标 Chosen 入单例池 → 唯一谓词 TargetCriteriaEval.Matches 全套常规格 → Ok[chosen]/Empty。
            AtomComposerRegisterTargetAdapter(LineBTa90TargetIfMeetsCriteriaAdapter.Instance);   // Shape = "ta90_target_if_meets_criteria"
            // ta110 adjacentToTargetIfMeetsCriteria：以 Chosen 为锚 → MobEvent300Rules.AdjacentUnits 原序（不含锚点）→ Matches → Resolver 尾段裁剪（随机档 CommitRandom）。
            AtomComposerRegisterTargetAdapter(LineBTa110AdjacentToChosenAdapter.Instance);       // Shape = "ta110_adjacent_to_chosen"
            // 会话511 · Wave4 · 目标面 II（模块 StructuredAbility_AtomComposer_LineB_TargetsII.cs）：督军相邻族（GetTargets.c:1061-1080）
            // ta113 adjacentToFriendlyWarlordIfMeetsCriteria：CasterSeat 侧督军两翼首员原序 → 唯一 Matches → Resolver 尾段裁剪。
            AtomComposerRegisterTargetAdapter(LineBTa113AdjacentToFriendlyWarlordAdapter.Instance);   // Shape = "ta113_adjacent_to_friendly_warlord"
            // ta115 adjacentToEnemyWarlordIfMeetsCriteria：对方督军两翼首员原序 → 同一 Matches → 同一裁剪。
            AtomComposerRegisterTargetAdapter(LineBTa115AdjacentToEnemyWarlordAdapter.Instance);     // Shape = "ta115_adjacent_to_enemy_warlord"
            // ta20 self 不注册：内置 handler 只认 ca20/ca30，且战术正文无在场 UnitState thisCard（详见模块头注）。
        }
    }
}
