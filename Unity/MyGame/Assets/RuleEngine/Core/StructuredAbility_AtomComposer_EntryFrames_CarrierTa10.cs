// StructuredAbility_AtomComposer_EntryFrames_CarrierTa10.cs — 会话512 续作 · 线 frames：通用「在场载体作用域 ta10」目标适配器（供一次性兵种事件帧如 trigger690 Teleport 使用）
//
// ── 为什么需要（原版实读 + 上一轮分诊）────────────────────────────────────────────────────────────────────
//   · trigger690（`RawCardScript__OnCardPlayedWithTarget.c:80-86` 当回合抽到并打出 → `TriggerAbilities(raw,0x2b2,…)`；`CardScript__TriggerTeleport.c:14-17` this=acting=target=该单位）
//     的落脚点是「该单位自己」。`RawCardScript__TriggerAbility.c:25-32` 把 thisCard/actingCard/targetCard 写进 AbilityData；`AbilityLogic__PlayAbility` 逐条 logic 结算时以该单位作为
//     thisCard/actingCard。行内 `targetCriteria.targetsAffected=10`（allFiltered）的 `includeSelf=1` 需要拿 thisCard 比较候选（TargetCriteriaEval.Matches ③），
//     而既有 `ta10_allfiltered_clean` 是给「战术正文无在场载体（thisCard=null）」设计的封闭形，明确拒 includeSelf≠0；`ta20_ca40_self` 只认 ca40 的 ta20。
//     ⇒ DA37 Deathwing Knight Master lg1（ca30 bt1 ta10 友方英雄+随从+includeSelf=1）与 DA65 Chaplain Gabutheron 两行（ca30 bt1/bt3 同 ta10 形）被目标形状卡住。
//   · 本适配器只补这一个通用形状：ta10 + 友/敌旗 + 卡种旗 + includeSelf∈{0,1} + 其余严格中性；把 ThisCard=ActingCard=rc.Chosen（本次触发的在场载体）交唯一共享契约
//     `ResolveUnitTargets` → `TargetCriteriaEval.Matches`（含 includeSelf/excludeNotSelf 判定），不另写筛选/裁剪/随机。
//
// ── 作用域（保证旧 lane 零影响）────────────────────────────────────────────────────────────────────────────
//   · 仅认领「所属 ability 的 truth trigger == 690」的行（`AtomTrigger690Number`）：其它帧（trigger0 战术正文 / 605·600 付费 / 240 骨架）一律 NotMine，零认领面变化。
//   · 注册在 V24_LineC 槽尾（`RegisterRowComposerTriggerFrames` 内），顺序在所有既有适配器之后：ta10 无 includeSelf 的干净形仍由 `ta10_allfiltered_clean` 先认领（DA37 lg0 不变）。
//   · 无卡号白名单/卡号分支；形状纯读 truth criteria。目标池/顺序/筛选/死活口径全部沿用 ResolveUnitTargets 唯一合同（[T1]/[T3]/[T7] 注）。
//   · 0 RNG（maxTargets=0 不裁剪）、0 新存储、0 新计数（目标适配器本身不计账；执行计数仍归入口帧/原子）。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>适配器键：在场载体作用域 ta10（trigger690 等一次性兵种事件帧专用；ThisCard=ActingCard=载体）。</summary>
        internal const string AtomTriggerShapeTa10Carrier = "ta10_carrier_allfiltered";

        internal sealed class AtomTriggerCarrierTa10Adapter : AtomUnitTargetAdapterBase
        {
            internal static readonly AtomTriggerCarrierTa10Adapter Instance = new AtomTriggerCarrierTa10Adapter();
            AtomTriggerCarrierTa10Adapter() { }

            internal override string Shape { get { return AtomTriggerShapeTa10Carrier; } }

            /// <summary>只认 trigger==690 的 ability 行 + `AtomTriggerCarrierTa10CriteriaWhy`==null 的纯形状。不读候选/不掷骰。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (tc == null || lg == null || tc.abilities == null || abilityIndex < 0 || abilityIndex >= tc.abilities.Length) return false;
                var ab = tc.abilities[abilityIndex];
                if (ab == null || ab.trigger != AtomTrigger690Number) { why = "非 trigger690 载体事件行（本适配器作用域外）"; return false; }
                var c = lg.targetCriteria;
                string cw = AtomTriggerCarrierTa10CriteriaWhy(c);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            /// <summary>载体作用域请求：ThisCard=ActingCard=rc.Chosen（本次触发的在场单位）；CasterSeat=owner；Chosen 同传（本封闭形不读 excludeTargetted）。
            /// CriteriaRow=该行 truth；Role 由 handler 决定；CommitRandom=rc.CommitRandom（maxTargets=0 时不掷骰）。</summary>
            internal override UnitTargetRequest BuildRequest(AtomRowTargetResolveContext rc)
            {
                var carrier = rc != null ? rc.Chosen : null;
                return new UnitTargetRequest
                {
                    Ctx = rc != null ? rc.Ctx : null,
                    CasterSeat = rc != null ? rc.Owner : -1,
                    ThisCard = carrier,
                    ActingCard = carrier,
                    Chosen = carrier,
                    CriteriaRow = rc != null && rc.Step != null && rc.Step.Logic != null ? rc.Step.Logic.targetCriteria : null,
                    Role = rc != null ? rc.Role : TargetPayloadRole.Buff,
                    CommitRandom = rc != null && rc.CommitRandom,
                };
            }
            // Resolve（基类：BuildRequest → ResolveUnitTargets）/ AcceptsTargetStatus（默认只收 Ok/Empty；其余整卡不认领零计数）不覆盖。
        }

        /// <summary>在场载体作用域 ta10 的已核封闭 criteria 形：返回 null=可交 ResolveUnitTargets/Matches；非 null=NotMine 原因（仅诊断）。纯读。
        /// 放行：targetsAffected==10；friendlyUnits/enemyUnits∈{0,1} 且至少一侧入池；includeHero/includeMinions/includeSpells/includeWhispers/includeRemnants∈{0,1}；
        /// includeSelf∈{0,1}（有在场载体 thisCard 才能比较）；其余排除旗/阵营/关键词/特性/条件/四组数值/法术类型/两张引用表/裁剪/棋盘标量/嵌套 countCriteria 一律严格中性；
        /// 原版死字段 includeWeapons/includeHeroParts 严格收 0。筛选与 includeSelf 判定只由 TargetCriteriaEval.Matches 执行，这里不筛不裁不掷骰。</summary>
        internal static string AtomTriggerCarrierTa10CriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            if (c.friendlyUnits != 0 && c.friendlyUnits != 1) return "friendlyUnits=" + c.friendlyUnits + "∉{0,1}";
            if (c.enemyUnits != 0 && c.enemyUnits != 1) return "enemyUnits=" + c.enemyUnits + "∉{0,1}";
            if (c.friendlyUnits == 0 && c.enemyUnits == 0) return "friendlyUnits/enemyUnits 全 0（未声明任何一侧）";
            if (c.includeHero != 0 && c.includeHero != 1) return "includeHero=" + c.includeHero + "∉{0,1}";
            if (c.includeMinions != 0 && c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "∉{0,1}";
            if (c.includeSpells != 0 && c.includeSpells != 1) return "includeSpells=" + c.includeSpells + "∉{0,1}";
            if (c.includeWhispers != 0 && c.includeWhispers != 1) return "includeWhispers=" + c.includeWhispers + "∉{0,1}";
            if (c.includeRemnants != 0 && c.includeRemnants != 1) return "includeRemnants=" + c.includeRemnants + "∉{0,1}";
            if (c.includeWeapons != 0) return "includeWeapons=" + c.includeWeapons + "≠0（原版死字段，严格收 0）";
            if (c.includeHeroParts != 0) return "includeHeroParts=" + c.includeHeroParts + "≠0（原版死字段，严格收 0）";
            if (c.includeSelf != 0 && c.includeSelf != 1) return "includeSelf=" + c.includeSelf + "∉{0,1}";
            // 排除旗严格中性（本版无 truth 实例需要；不借未证语义放开）。
            if (c.excludeNotSelf != 0) return "excludeNotSelf=" + c.excludeNotSelf + "≠0（未开放）";
            if (c.excludeSimilarCards != 0) return "excludeSimilarCards=" + c.excludeSimilarCards + "≠0（未开放）";
            if (c.excludeTargetted != 0) return "excludeTargetted=" + c.excludeTargetted + "≠0（未开放）";
            if (c.excludeFriendlyHero != 0) return "excludeFriendlyHero=" + c.excludeFriendlyHero + "≠0（未开放）";
            if (c.excludeEnemyHero != 0) return "excludeEnemyHero=" + c.excludeEnemyHero + "≠0（未开放）";
            // 阵营/关键词/特性/条件/数值/法术类型/选择集筛选：严格中性（未逐族实读载体上下文下的三值确定性；本批不含这些格）。
            if (c.chosenArmy != 0) return "chosenArmy=" + c.chosenArmy + "≠0（筛选本版未开放）";
            if (c.armyFilter != 0) return "armyFilter=" + c.armyFilter + "≠0（筛选本版未开放）";
            if (c.keywordFilter != 0) return "keywordFilter=" + c.keywordFilter + "≠0（筛选本版未开放）";
            if (c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0（筛选本版未开放）";
            if (c.traitsFilter != 0) return "traitsFilter=" + c.traitsFilter + "≠0（筛选本版未开放）";
            if (c.excludeTrait != 0) return "excludeTrait=" + c.excludeTrait + "≠0（筛选本版未开放）";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "conditionsFilter/excludeCondition=" + c.conditionsFilter + "/" + c.excludeCondition + "（条件筛选本版未开放）";
            if (c.attackFilter != 0 || c.attackFilterOption != 0) return "attackFilter/Option=" + c.attackFilter + "/" + c.attackFilterOption + "≠0（数值筛选本版未开放）";
            if (c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return "currentHealthFilter/Option=" + c.currentHealthFilter + "/" + c.currentHealthFilterOption + "≠0（数值筛选本版未开放）";
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0) return "manaCostFilter/Option=" + c.manaCostFilter + "/" + c.manaCostFilterOption + "≠0（数值筛选本版未开放）";
            if (c.rarityFilter != 0 || c.rarityFilterOption != 0) return "rarityFilter/Option=" + c.rarityFilter + "/" + c.rarityFilterOption + "≠0（数值筛选本版未开放）";
            if (c.spellType != 0) return "spellType=" + c.spellType + "≠0（本版未开放）";
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（选择集另轨）";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空（白名单本版未开放）";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空（未映射）";
            // 裁剪：不裁剪 → 0 RNG。
            if (c.maxTargets != 0) return "maxTargets=" + c.maxTargets + "≠0（裁剪本版未开放）";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0（裁剪本版未开放）";
            // 棋盘向标量/嵌套 countCriteria：行级 criteria 不读，一律中性。
            if (c.playerTurn != 0) return "playerTurn=" + c.playerTurn + "≠0（board 标量）";
            if (c.countOptions != 0) return "countOptions=" + c.countOptions + "≠0（board 标量）";
            if (c.triggerIf != 0) return "triggerIf=" + c.triggerIf + "≠0（board 标量）";
            if (c.referenceValue != 0) return "referenceValue=" + c.referenceValue + "≠0（board 标量）";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性";
            return null;
        }
    }
}
