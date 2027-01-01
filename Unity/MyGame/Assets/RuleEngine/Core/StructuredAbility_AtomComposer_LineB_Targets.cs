// StructuredAbility_AtomComposer_LineB_Targets.cs — 会话505 · 线 B「目标面」扩展 I：ta120 friendlyHero ＋ ta10 allFiltered（干净封闭形）
//   🆕 会话506：ta10 条件格封闭白名单放开 { conditionsFilter==243 isPraying（UnitConditions） 且 excludeCondition∈{0,1} }（LineBTargetConditionWhy）⇒ SOR75 Devout Serenity 1 卡 2 行由 v23 整卡认领；其它筛选格/未证条件值不放宽。
//
// ── 这是什么（只做目标适配器；⛔ 不改内置 handler / 帧 / 内核 / RNG / 到期器）────────────────────────────────────
//   把内置三原子（Heal ca20 固定 / AddStats ca30 bt1 正增量 / AddTrait ca30 bt3 已映射 trait）的可达目标面从「纯 ta30 点定」
//   扩到两种既有解算器已开放、且 truth 形状可封闭证明的 ta：
//     · ta120 friendlyHero   —— A184 `AbilityLogic__GetTargets.c:721-735`：取 actingCard 一侧 `GetHero(actingCard.isPlayer)` 单例直接返回，
//                                不筛不裁不掷骰；A185 战术正文 abilityData.actingCard = 刚打出的战术牌本身（isPlayer=施放方）
//                                ⇒ 本适配器 BuildRequest 显式 ActingCard = WarlordOfSide(ctx, owner)（与 v21 r28 同口径；合同 TC[T4]/[V]）。
//                                仅收纯 ta120（AtomOnlyTaWhy(c,120)==null）。
//     · ta10 allFiltered     —— A/T1 `GetTargets.c:972-990` 建在场池 → `:1081-1163` 公共 CheckIfMeetsCriteria。
//                                本适配器只做「truth 形状归属」；收件人一律交既有唯一共享契约 ResolveUnitTargets（CasterSeat=owner,
//                                ThisCard=null, ActingCard=null, Chosen=rc.Chosen, CriteriaRow=行 truth targetCriteria, Role=本行 handler.TargetRole,
//                                CommitRandom=rc.CommitRandom）→ TargetCriteriaEval.Matches 逐候选判；⛔ 不另写筛选/不预裁/不掷骰。
//   严格封闭形（LineBTa10CleanCriteriaWhy）：只放行在「战术正文」上下文里可判、且 Matches 不会回 null 的格：
//     targetsAffected=10；friendlyUnits/enemyUnits ∈{0,1} 且至少一个为 1；includeHero/includeMinions/includeSpells/includeWhispers/includeRemnants ∈{0,1}；
//     includeSelf=0、excludeNotSelf=0（战术无在场 thisCard 载体，跳过这两格不是已证语义）；excludeSimilarCards=0（要 thisCard 比原卡）；
//     excludeFriendlyHero/excludeEnemyHero ∈{0,1}；includeWeapons/includeHeroParts=0（原版死字段，严格收 0）；
//     chosenArmy/armyFilter/keywordFilter/excludeRace/traitsFilter/excludeTrait=0（这些筛选族依赖候选当前关键词/特性/阵营或未登记值映射，本步未逐族实读+动态对拍其
//     Matches 三值是否恒确定：如 traitsFilter 未登记值会回 null ⇒ Resolver 整条 Indeterminate；故本步只收中性，B2 再按族证明后放开）；
//     conditionsFilter/excludeCondition：🆕 会话506 起只放开封闭白名单 { conditionsFilter==243 isPraying 且 excludeCondition∈{0,1} }
//       （`LineBTargetConditionWhy`；Resolver `TargetCriteriaEval.Matches` 第 ⑧ 步 → `ConditionEval.MeetsUnit` case 243 读 `u.Prayed` 恒确定、不回 null）；
//       其余条件值一律 NotMine（未证恒确定）；conditionsFilter=0 且 excludeCondition≠0 也 NotMine；
//     maxTargets=0、targetSelectMethod=0（随机/确定性裁剪留 B2；本步不掷骰）；四组数值筛选全 0；spellType=0；selectFromChooseResolution=0；
//     filterSpecificCards/excludeEnchantments 缺席或空；countCriteria 缺席/严格中性；playerTurn/countOptions/triggerIf/referenceValue=0。
//     任一不合 ⇒ TryClassify 返回 false（NotMine）：整卡在帧解码阶段静默不认领，零计数零 Drift 零状态，旧路照常。
//   已知限制（如实记录，交主对话裁定，⛔ 不在线 B 破槽）：
//     · 条件投影闸已由会话506 扩开：内置帧 `AtomTrigger0TacticFrame.RuntimeProjectionWhy` ⑦ 在保留评分元数据放行的同时，对 role=target 条件行
//       按 truth `targetCriteria.conditionsFilter/excludeCondition` 投影逐行双向核对（`AtomRowComposerRuntimeTargetConditionsWhy`），吻合才放行。
//       SOR75（ta10 友方 H+M；row0 AddTrait shield 永久；row1 Heal 3 只对 cond243 isPraying 的友方）因此整卡被 v23 认领。
//       SOR46 row1 仍为 ta90（本线未注册）⇒ 整卡 NotMine 零 Drift。
//     · ta20 self 不注册：内置三 handler 只认 ca20/ca30（ca40 buffSelf 不被内置 AddStats 接受）；内置帧只收 cardType20 战术，
//       ta20 要 ThisCard=在场 UnitState，战术正文没有这样的载体（原版 thisCard=打出的战术牌 RawCard 本身，不是棋盘单位）
//       ⇒ 传 ThisCard=null 只会 InvalidRequest；传督军冒充 self 是错的。且全 truth 无一条 builtin 可解码的 ta20 行。
//     · ta90/ta110/ta240 等未在 B1 范围；ta30_chosen 仍由内置适配器先认领（⛔ 不抢）。
//     · 内置三 handler 的日志文案里 "ta30_chosen" 字样是硬编码（API §5/§8.6）；行为/目标表来自本适配器，文案待主对话参数化。
// ── 原版权威 ───────────────────────────────────────────────────────────────────────────────────────────────
//   · d:/2/tools/decomp_full/AbilityLogic__GetTargets.c:184-191(self) · :193-207(target) · :721-737(ta120 friendlyHero) · :972-990 / :1081-1163(ta10 建池+Matches)。
//   · 合同实现：Core/RuleCore.TargetContracts.cs ResolveUnitTargets（ta120 必须显式 ActingCard；ta10 池=双方棋盘存活单位+存活督军稳定 PlayOrder 序）。
//   · 先例：StructuredAbility_AtomEngine_V21.cs（r28：ta120 传 ActingCard=WarlordOfSide(ctx,owner)、ta10 CasterSeat=owner/ThisCard=null/ActingCard=null）。
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 B 目标适配器键：ta120 friendlyHero（施放方督军单例）。</summary>
        internal const string LineBShapeTa120FriendlyHero = "ta120_friendly_hero";
        /// <summary>线 B 目标适配器键：ta10 allFiltered 干净封闭形（策略旗/含卡种旗；其余筛选格须中性）。</summary>
        internal const string LineBShapeTa10AllFilteredClean = "ta10_allfiltered_clean";

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 B 适配器 1 · ta120 friendlyHero（选择施放方督军；A184/A185）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineBTa120FriendlyHeroAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineBTa120FriendlyHeroAdapter Instance = new LineBTa120FriendlyHeroAdapter();
            LineBTa120FriendlyHeroAdapter() { }

            internal override string Shape { get { return LineBShapeTa120FriendlyHero; } }

            /// <summary>只认纯 ta120（其余 36 格/条件/白名单/裁剪全缺席）。Resource/运行期投影仍由内置帧通用核对。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                string cw = AtomOnlyTaWhy(c, 120);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            /// <summary>ta120 合同 [T4] 必须显式 ActingCard（不拿 ThisCard 冒充、不传 null）：战术正文 acting=打出的战术牌本身，isPlayer=施放方
            /// ⇒ ActingCard=WarlordOfSide(ctx, owner)（其座位=owner；ResolveUnitTargets 取 acting 一侧督军单例返回同一对象）。其余字段同 v23 默认口径。</summary>
            internal override UnitTargetRequest BuildRequest(AtomRowTargetResolveContext rc)
            {
                var ctx = rc != null ? rc.Ctx : null;
                int owner = rc != null ? rc.Owner : -1;
                return new UnitTargetRequest
                {
                    Ctx = ctx, CasterSeat = owner, ThisCard = null, ActingCard = WarlordOfSide(ctx, owner),
                    Chosen = rc != null ? rc.Chosen : null,
                    CriteriaRow = rc != null && rc.Step != null && rc.Step.Logic != null ? rc.Step.Logic.targetCriteria : null,
                    Role = rc != null ? rc.Role : TargetPayloadRole.Buff,
                    CommitRandom = rc != null && rc.CommitRandom,
                };
            }

            // Resolve（基类：BuildRequest → ResolveUnitTargets）/ AcceptsTargetStatus（默认只收 Ok/Empty）不覆盖。
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 B 适配器 2 · ta10 allFiltered（干净封闭形；收件人交 ResolveUnitTargets/TargetCriteriaEval.Matches）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineBTa10AllFilteredCleanAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineBTa10AllFilteredCleanAdapter Instance = new LineBTa10AllFilteredCleanAdapter();
            LineBTa10AllFilteredCleanAdapter() { }

            internal override string Shape { get { return LineBShapeTa10AllFilteredClean; } }

            /// <summary>true=该行 targetCriteria 属 ta10 干净封闭形。why=不合原因（仅诊断；内核在 NotMine 时不读）。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                string cw = LineBTa10CleanCriteriaWhy(c);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            // BuildRequest：用基类默认（v23 口径）—— ta10 在 v6/v7/v21 先例同为 CasterSeat=owner、ThisCard=null、ActingCard=null、Chosen=rc.Chosen、
            // CriteriaRow=行 truth targetCriteria、Role=本行 handler.TargetRole（Heal→Heal，其余 Buff）、CommitRandom=rc.CommitRandom（内核传 true）。
            // Resolve（基类统一 ResolveUnitTargets）/ AcceptsTargetStatus（默认只收 Ok/Empty；Indeterminate/Unsupported 等整卡拒认零计数）不覆盖。
        }

        /// <summary>ta10 干净封闭形判定：返回 null=可交 ResolveUnitTargets/TargetCriteriaEval.Matches 判；非 null=不归本适配器（NotMine，整卡不认领）。
        /// 只做「truth 形状归属」；⛔ 不在这里做任何候选筛选/裁剪/掷骰（筛选唯一实现 = TargetCriteriaEval.Matches）。</summary>
        internal static string LineBTa10CleanCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            // 阵营旗：原版 friendlyUnits/enemyUnits 是「该侧是否入池」的闸；全 0 时 ResolveUnitTargets 按 ta10_side_flags_invalid/未开放拒（旧 P0 兼容）。
            if (c.friendlyUnits != 0 && c.friendlyUnits != 1) return "friendlyUnits=" + c.friendlyUnits + "∉{0,1}";
            if (c.enemyUnits != 0 && c.enemyUnits != 1) return "enemyUnits=" + c.enemyUnits + "∉{0,1}";
            if (c.friendlyUnits == 0 && c.enemyUnits == 0) return "friendlyUnits/enemyUnits 全 0（未声明任何一侧，不是可解池形）";
            // 卡种白名单四格（原版 :280-293 实读的四格）：必须 0/1；允许 0（该卡种一律淘汰）。
            if (!LineBIsFlag01(c.includeHero)) return "includeHero=" + c.includeHero + "∉{0,1}";
            if (!LineBIsFlag01(c.includeMinions)) return "includeMinions=" + c.includeMinions + "∉{0,1}";
            if (!LineBIsFlag01(c.includeSpells)) return "includeSpells=" + c.includeSpells + "∉{0,1}";
            if (!LineBIsFlag01(c.includeWhispers)) return "includeWhispers=" + c.includeWhispers + "∉{0,1}";
            if (!LineBIsFlag01(c.includeRemnants)) return "includeRemnants=" + c.includeRemnants + "∉{0,1}";
            // 两格「原版从不读」的死字段：严格收 0（不借死字段放行未知语义）。
            if (c.includeWeapons != 0) return "includeWeapons=" + c.includeWeapons + "≠0（死字段，严格收 0）";
            if (c.includeHeroParts != 0) return "includeHeroParts=" + c.includeHeroParts + "≠0（死字段，严格收 0）";
            // 依赖「在场载体 thisCard」的两格：战术正文没有 UnitState 载体（Matches 会跳过 includeSelf/excludeNotSelf）。
            // 本步只收 0 的干净形（未经动态对拍的跳过语义不放开）。
            if (c.includeSelf != 0) return "includeSelf=" + c.includeSelf + "≠0（要载体 thisCard，战术正文无载体，本步不收）";
            if (c.excludeNotSelf != 0) return "excludeNotSelf=" + c.excludeNotSelf + "≠0（要载体 thisCard，本步不收）";
            // excludeSimilarCards 要拿 thisCard 比原卡；thisCard=null 时 Matches 回 null（Indeterminate）⇒ 形状层拒。
            if (c.excludeSimilarCards != 0) return "excludeSimilarCards=" + c.excludeSimilarCards + "≠0（要载体 thisCard）";
            // 英雄排除两格：Matches ④ 按候选卡种 hero/侧别确定性判（不依赖载体对象）⇒ 可放行 {0,1}。
            if (!LineBIsFlag01(c.excludeFriendlyHero)) return "excludeFriendlyHero=" + c.excludeFriendlyHero + "∉{0,1}";
            if (!LineBIsFlag01(c.excludeEnemyHero)) return "excludeEnemyHero=" + c.excludeEnemyHero + "∉{0,1}";
            if (c.excludeTargetted != 0) return "excludeTargetted=" + c.excludeTargetted + "≠0（未证）";
            // 阵营/关键词/特性筛选：依赖候选当前关键词/特性/阵营与未登记值映射，本步未逐族证明 Matches 三值恒确定（如 traitsFilter 未登记值回 null ⇒ Indeterminate）；只收中性，B2 再按族放开。
            if (c.chosenArmy != 0) return "chosenArmy=" + c.chosenArmy + "≠0（阵营筛选本步未放开）";
            if (c.armyFilter != 0) return "armyFilter=" + c.armyFilter + "≠0（阵营筛选本步未放开）";
            if (c.keywordFilter != 0) return "keywordFilter=" + c.keywordFilter + "≠0（本步只收无关键词筛选的干净形）";
            if (c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0（本步只收无关键词筛选的干净形）";
            if (c.traitsFilter != 0) return "traitsFilter=" + c.traitsFilter + "≠0（本步只收无特性筛选的干净形）";
            if (c.excludeTrait != 0) return "excludeTrait=" + c.excludeTrait + "≠0（本步只收无特性筛选的干净形）";
            // 条件格（会话506 线 B · SOR75）：truth 的 conditionsFilter/excludeCondition 运行期投影为 unitConditions(role=target) 行，
            // 内置帧 ⑦ 已改为按 truth 投影逐行双向核对后放行该类行。这里只放开「已实读 Resolver TargetCriteriaEval.Matches → ConditionEval
            // 在 ta10 预解上下文里能确定性判、不回 Indeterminate」的条件值（封闭集合 {243 isPraying}，见 LineBTargetConditionWhy）；其余未证值继续 NotMine。
            string condWhy = LineBTargetConditionWhy(c.conditionsFilter, c.excludeCondition);
            if (condWhy != null) return condWhy;
            // 裁剪两格：maxTargets>0 的随机/确定性裁剪（RNG 时机/次数）留 B2；本步只收不裁剪的干净形（零 RNG）。
            if (c.maxTargets != 0) return "maxTargets=" + c.maxTargets + "≠0（裁剪留 B2，本步只收 maxTargets==0）";
            if (c.targetSelectMethod != 0) return "targetSelectMethod=" + c.targetSelectMethod + "≠0（裁剪留 B2）";
            // 四组数值筛选（攻/血/费/稀有度）：option 4/5/7 要与载体比攻击（thisCard=null ⇒ Indeterminate）；未证值不放开。
            if (c.attackFilter != 0 || c.attackFilterOption != 0) return "attackFilter/Option=" + c.attackFilter + "/" + c.attackFilterOption + "≠0（数值筛选本步未放开）";
            if (c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return "currentHealthFilter/Option=" + c.currentHealthFilter + "/" + c.currentHealthFilterOption + "≠0（数值筛选本步未放开）";
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0) return "manaCostFilter/Option=" + c.manaCostFilter + "/" + c.manaCostFilterOption + "≠0（数值筛选本步未放开）";
            if (c.rarityFilter != 0 || c.rarityFilterOption != 0) return "rarityFilter/Option=" + c.rarityFilter + "/" + c.rarityFilterOption + "≠0（数值筛选本步未放开）";
            if (c.spellType != 0) return "spellType=" + c.spellType + "≠0（本步未放开）";
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（选择集另轨）";
            // 两张引用表：白名单可以确定性筛（Matches ⑫ 按 id）；但本步无 truth 候选需要它，先收空；排除附魔表 ResolveUnitTargets 明报 Unsupported ⇒ 必须空。
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空（白名单本步未放开）";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空（ResolveUnitTargets=exclude_enchantments_not_mapped）";
            // 棋盘向标量/嵌套 countCriteria：不在行级 TargetCriteriaEval 里；非中性一律 NotMine。
            if (c.playerTurn != 0) return "playerTurn=" + c.playerTurn + "≠0（board 标量，本步不收）";
            if (c.countOptions != 0) return "countOptions=" + c.countOptions + "≠0（board 标量，本步不收）";
            if (c.triggerIf != 0) return "triggerIf=" + c.triggerIf + "≠0（board 标量，本步不收）";
            if (c.referenceValue != 0) return "referenceValue=" + c.referenceValue + "≠0（board 标量，本步不收）";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性（本步不收）";
            return null;
        }

        static bool LineBIsFlag01(int v) { return v == 0 || v == 1; }

        /// <summary>线 B ta10 干净形本批唯一放行的非零条件值：`UnitConditions.isPraying = 243`（SOR75 row1）。</summary>
        internal const int LineBTa10CondIsPraying = 243;

        /// <summary>ta10 干净形的条件格封闭白名单（纯函数；返回 null=放行，非 null=NotMine 原因）。只做形状归属，不求值、不掷骰。
        /// 实读依据（Core/ConditionEval.cs `Match` switch；由 TargetCriteriaEval.Matches 第 ⑧ 步 `ConditionEval.MeetsUnit(ctx, candidate, cond, ex)` 调用）：
        ///   · 243 isPraying（case 243，原版 `MeetsConditionCriteria.c:294-297` 读 `isPraying(+0x67)`）：候选恒为非 null 的在场 UnitState ⇒ `return u.Prayed;`
        ///     是 bool 状态位，恒返回 true/false 永不 null；取反只在 Meets 出口做一次（`exclude ? !match : match`）⇒ excludeCondition∈{0,1} 同样恒确定。
        ///   · 其余条件值本批一律 NotMine（未证「恒确定」）：
        ///       - 40 damaged 读 EnoughPendingHealingToFull(ctx,u)（待治疗账本；本批未逐景对拍）；
        ///       - 110 要 thisUnit、且施法者 dropPod 时回 null；240/250 遇 spellType 未知的附魔回 null；241/242 缺 abilityTriggerPresence 回 null；
        ///         260 缺 ctx/owner 回 null；280/320 读可选卡列（未知回 null）；10/20/50/100/120/… 依赖候选当前特性/消耗等动态状态（未逐族证明）；
        ///         290/300/310 原版自己未实现（ConditionEval.KindOf = OriginalUnhandled，照抄 false 并出声）；未登记值回 null。
        ///   · conditionsFilter=0 且 excludeCondition≠0：没有条件值可判，且生成器对 role=target cond=0 不落行 ⇒ NotMine（保持 505 口径）。
        /// 结论：封闭集合 = { conditionsFilter==243 且 excludeCondition∈{0,1} }。</summary>
        internal static string LineBTargetConditionWhy(int conditionsFilter, int excludeCondition)
        {
            if (conditionsFilter == 0 && excludeCondition == 0) return null;
            if (conditionsFilter == 0) return "excludeCondition=" + excludeCondition + "≠0（无 conditionsFilter 条件值可判，本步拒认）";
            if (conditionsFilter != LineBTa10CondIsPraying)
                return "conditionsFilter=" + conditionsFilter + (excludeCondition != 0 ? " excludeCondition=" + excludeCondition : "") + "（本批只放开 243 isPraying；该条件值未证恒确定，本步拒认）";
            if (excludeCondition != 0 && excludeCondition != 1) return "excludeCondition=" + excludeCondition + "∉{0,1}（conditionsFilter=243 isPraying）";
            return null;
        }
    }
}
