// StructuredAbility_AtomComposer_LineC_Targets.cs — 会话507 · 线 C「付费帧第二档」目标适配器：ta10 敌方随从池 · 随机裁剪（SOR12 Retributor 形）
//
// ── 范围（只在 LineC 槽追加注册；⛔ 不改 LineB_Targets / Builtin* / 内核 / truth / 旧 lane；不按卡号白名单）──────────────
//   · SOR36 Exorcist 的 targetCriteria{ta10, enemyUnits=1, includeHero=1, includeMinions=1, includeRemnants=1, maxTargets=0} 已由线 B 既有的
//     `LineBTa10AllFilteredCleanAdapter`（Shape ta10_allfiltered_clean，注册在本适配器之前）分类；本文件不抢它，也不重复注册。
//   · 本文件只补线 B 明示「裁剪留 B2」的那一格：ta10 + maxTargets>0 的随机裁剪。线 B 的 clean 适配器对 maxTargets!=0 返回 NotMine，
//     内核按注册序继续问到本适配器。本适配器只认 chosenAbility==10（ca10 doDamage）的封闭形，不替其它原子/其它 ca 抢行。
//   🆕 会话509（LineA 目标面参数化）：本适配器分类放开到 chosenAbility∈{10 doDamage, 130 Stun}（LineA.FixedDamage / LineA.Stun 两个单位原子共用同一份封闭形；
//     Stun×ta10_enemy_random_crop 因此可组合，随机裁剪仍只在 ResolveUnitTargets 预解由 Resolver 掷骰）。其它 ca（20/30/40/110…）仍 NotMine，逐字旧行为：
//     例如 ca30 的 ta10 随机裁剪形不归 v23 也不触发旧 lane 编译副作用（B522 BL44 突变负例口径不变）；付费帧白名单未改仍只放行 FixedDamage+ta10 旧封闭形。
//
// ── 原版/共享契约锚点（只读实读；不改锚点表）──────────────────────────────────────────────────────────────────────────
//   · `d:/2/tools/decomp_full/AbilityLogic__GetTargets.c:972-990` ta10 allFiltered 建在场池；`:1081-1163` 公共 FilterMethods.CheckIfMeetsCriteria；
//     `:1164-1371` 尾段裁剪：checkMaxTargets && maxTargets>=1 && pool.Count>maxTargets 才裁；default（0/4 等）= 循环 N 次
//     `idx=BattleManager.GetRandomInt(0,pool.Count)` → Add(pool[idx]) → RemoveAt(idx) 无放回。SOR12 truth 未写 targetSelectMethod ⇒ 0（随机档）。
//   · 本工程唯一共享契约 `Core/RuleCore.TargetContracts.cs` → `ResolveUnitTargets`（ta10 分支 :872-927）：
//       – 建池 `TargetContractsPoolTa10(ctx, CasterSeat)`：双方棋盘存活单位 + 存活督军，StableSortByPlayOrder 升序（-1 末，稳定）；
//       – 逐候选唯一谓词 `TargetCriteriaEval.Matches(ctx, CasterSeat, set, candidate, cond, ThisCard=null, Chosen, gap, candSeat, ActingCard=null)`；
//       – 尾段 `TargetContractsApplyTrim(ctx, kept, tc, CommitRandom)`（:691-719）：maxTargets<=0 或 pool.Count<=maxTargets ⇒ 原表（零 RNG）；
//         否则 method∈{0,4} 随机档：CommitRandom=false ⇒ NeedsRandomCommit；true ⇒ 循环 maxTargets 次 `ctx.GetRandomInt(0, copy.Count)` 无放回。
//   · `BattleContextRandom.cs:62-70` GetRandomInt：预烧表 100 格，`RandomNumbers[RandomNumbersIndex % 100]`，`max<=min+1` 不消耗；否则游标++。
//   · 本适配器不筛选、不排序、不掷骰：只做 truth 形状归属；筛选/裁剪/随机全部交上面这一份共享实现。
//
// ── 封闭形（SOR12 实读；纯 truth 字段，不认卡号）──────────────────────────────────────────────────────────────────────
//   chosenAbility∈{10（ca10 doDamage → LineA.FixedDamage）, 130（ca130 Stun → LineA.Stun）}（会话509：只放开这两个已实读「遍历 possibleTargets 全量施加」的单位原子；其它 ca 仍让给别人/整卡不认）；
//   targetCriteria 非空且：targetsAffected==10；friendlyUnits==0；enemyUnits==1；includeMinions==1；
//   includeHero==0、includeRemnants==0、includeSpells==0、includeWhispers==0、includeWeapons==0、includeHeroParts==0（SOR12 只收存活非残骸敌方随从）；
//   includeSelf==0、excludeNotSelf==0、excludeSimilarCards==0、excludeTargetted==0、excludeFriendlyHero==0、excludeEnemyHero==0；
//   chosenArmy/armyFilter/keywordFilter/excludeRace/traitsFilter/excludeTrait==0；conditionsFilter==0 且 excludeCondition==0；
//   四组数值筛选（attack/currentHealth/manaCost/rarity 的 Filter 与 Option）全 0；spellType==0；selectFromChooseResolution==0；
//   filterSpecificCards / excludeEnchantments 缺席或空；playerTurn/countOptions/triggerIf/referenceValue==0；countCriteria 缺席或严格中性；
//   maxTargets ∈ [1, LineCPaidTa10RandomCropMaxTargetsCap]（正整数且有上限；SOR12=1）；
//   targetSelectMethod ∈ {0,4}（共享 TargetContractsApplyTrim 明确把 0/4 归同一随机抽签支；1/6/7 确定性排序档与其它值不归本随机适配器）。
//   任一不合 ⇒ TryClassify 返回 false（NotMine，why 仅诊断）：内核无其它适配器认领 ⇒ 整卡解码失败 NotMine 零状态零 Drift，旧路照常。
//   SOR12 实测 targetCriteria={targetsAffected:10, enemyUnits:1, includeMinions:1, maxTargets:1}，其余字段缺席(=0) ⇒ 全过。
//
// ── 请求口径（只读 rc；与线 B clean 适配器/内核默认口径同源）────────────────────────────────────────────────────────────
//   CasterSeat=rc.Owner（施放方 owner）；ThisCard=null、ActingCard=null（ta10 建池/Matches 不需要在场载体；不拿督军冒充自己）；
//   CriteriaRow=本行 truth targetCriteria；Role=rc.Role（LineA.FixedDamage 为 TargetPayloadRole.Damage）；CommitRandom=rc.CommitRandom（内核/付费 runner 传 true）。
//   Chosen：沿用 AtomUnitTargetAdapterBase 默认（=rc.Chosen）；本封闭形的 Matches 只在 ta30/ta90 读 targetCard，这里不读它。
//   状态：Ok（抽到 1..maxTargets 个）/ Empty（合法零命中：敌方无合格随从）都接受（基类默认 AcceptsTargetStatus）。其它状态不被接受 ⇒ 整帧不认领零计数。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 C 目标适配器键：ta10 敌方随从池随机裁剪（SOR12 形；只绑定 ca10 行）。</summary>
        internal const string LineCPaidShapeTa10EnemyRandomCrop = "ta10_enemy_random_crop";
        /// <summary>随机裁剪 maxTargets 的合理上限（棋盘同时在场单位远小于此值；超出视为不认识的形状，NotMine）。</summary>
        internal const int LineCPaidTa10RandomCropMaxTargetsCap = 16;
        /// <summary>会话507：付费单位帧（第二档）允许的行原子 Kind = 线 A 既有固定伤害（ca10）；与 LineAFixedDamageHandler.Kind 逐字一致。</summary>
        internal const string LineCPaidKindFixedDamage = "LineA.FixedDamage";

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 C 适配器 · ta10_enemy_random_crop（ca10 · 敌方存活随从池 · maxTargets>0 随机抽签）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineCTa10EnemyRandomCropAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineCTa10EnemyRandomCropAdapter Instance = new LineCTa10EnemyRandomCropAdapter();
            LineCTa10EnemyRandomCropAdapter() { }

            internal override string Shape { get { return LineCPaidShapeTa10EnemyRandomCrop; } }

            /// <summary>只认 chosenAbility∈{10,130}（会话509：LineA.FixedDamage/LineA.Stun）且 targetCriteria 属 LineCPaidTa10EnemyRandomCropCriteriaWhy 的封闭形；其余 NotMine。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                if (lg == null || (lg.chosenAbility != 10 && lg.chosenAbility != 130)) return false;
                string cw = LineCPaidTa10EnemyRandomCropCriteriaWhy(lg.targetCriteria);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(LineCPaidShapeTa10EnemyRandomCrop, AtomRowTargetSubject.Unit, lg.targetCriteria);
                return true;
            }

            // BuildRequest：沿用基类默认（CasterSeat=rc.Owner、ThisCard=null、ActingCard=null、CriteriaRow=行 truth targetCriteria、Role=rc.Role、CommitRandom=rc.CommitRandom）。
            // Resolve：基类统一走唯一共享契约 ResolveUnitTargets（⛔ 不覆盖、不另写筛选/裁剪/抽签）。
            // AcceptsTargetStatus：基类默认只收 Ok/Empty（随机裁剪在 CommitRandom=true 时由 Resolver 直接给 Ok，不返回 NeedsRandomCommit）。
        }

        /// <summary>ta10 敌方随从池随机裁剪的封闭形判定（纯函数，只读 truth criteria；返回 null=可交 ResolveUnitTargets，非 null=NotMine 原因）。
        /// ⛔ 这里不筛选候选、不排序、不裁剪、不掷骰：只是「这一行是否属本适配器认识的形状」。</summary>
        internal static string LineCPaidTa10EnemyRandomCropCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 10) return "targetsAffected=" + c.targetsAffected + "≠10";
            // 阵营/卡种旗：SOR12 实读 = 纯敌方 · 仅随从（includeHero/includeRemnants 缺省 0）。逐格精确钉住 ⇒ 任一旗标叶子被改写都离开封闭形。
            if (c.friendlyUnits != 0) return "friendlyUnits=" + c.friendlyUnits + "≠0（随机裁剪只收纯敌方池）";
            if (c.enemyUnits != 1) return "enemyUnits=" + c.enemyUnits + "≠1";
            if (c.includeMinions != 1) return "includeMinions=" + c.includeMinions + "≠1（SOR12 封闭形只收敌方随从）";
            if (c.includeHero != 0) return "includeHero=" + c.includeHero + "≠0（督军不在本封闭形；敌方全池形由 LineB clean 适配器的无裁剪档负责）";
            if (c.includeRemnants != 0) return "includeRemnants=" + c.includeRemnants + "≠0（残骸不在本封闭形）";
            if (c.includeSpells != 0) return "includeSpells=" + c.includeSpells + "≠0";
            if (c.includeWhispers != 0) return "includeWhispers=" + c.includeWhispers + "≠0";
            if (c.includeWeapons != 0) return "includeWeapons=" + c.includeWeapons + "≠0（原版死字段，严格收 0）";
            if (c.includeHeroParts != 0) return "includeHeroParts=" + c.includeHeroParts + "≠0（原版死字段，严格收 0）";
            if (c.includeSelf != 0) return "includeSelf=" + c.includeSelf + "≠0";
            if (c.excludeNotSelf != 0) return "excludeNotSelf=" + c.excludeNotSelf + "≠0";
            if (c.excludeSimilarCards != 0) return "excludeSimilarCards=" + c.excludeSimilarCards + "≠0";
            if (c.excludeTargetted != 0) return "excludeTargetted=" + c.excludeTargetted + "≠0";
            if (c.excludeFriendlyHero != 0) return "excludeFriendlyHero=" + c.excludeFriendlyHero + "≠0";
            if (c.excludeEnemyHero != 0) return "excludeEnemyHero=" + c.excludeEnemyHero + "≠0";
            // 阵营/关键词/特性筛选与条件：本批不放开（Matches 三值恒确定未逐族证明）。
            if (c.chosenArmy != 0) return "chosenArmy=" + c.chosenArmy + "≠0";
            if (c.armyFilter != 0) return "armyFilter=" + c.armyFilter + "≠0";
            if (c.keywordFilter != 0) return "keywordFilter=" + c.keywordFilter + "≠0";
            if (c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0";
            if (c.traitsFilter != 0) return "traitsFilter=" + c.traitsFilter + "≠0";
            if (c.excludeTrait != 0) return "excludeTrait=" + c.excludeTrait + "≠0";
            if (c.conditionsFilter != 0 || c.excludeCondition != 0) return "条件格非零（conditionsFilter=" + c.conditionsFilter + " excludeCondition=" + c.excludeCondition + "；随机裁剪本批不收条件）";
            // 四组数值筛选、法术类型、选择集来源。
            if (c.attackFilter != 0 || c.attackFilterOption != 0) return "attackFilter/Option=" + c.attackFilter + "/" + c.attackFilterOption + "≠0";
            if (c.currentHealthFilter != 0 || c.currentHealthFilterOption != 0) return "currentHealthFilter/Option=" + c.currentHealthFilter + "/" + c.currentHealthFilterOption + "≠0";
            if (c.manaCostFilter != 0 || c.manaCostFilterOption != 0) return "manaCostFilter/Option=" + c.manaCostFilter + "/" + c.manaCostFilterOption + "≠0";
            if (c.rarityFilter != 0 || c.rarityFilterOption != 0) return "rarityFilter/Option=" + c.rarityFilter + "/" + c.rarityFilterOption + "≠0";
            if (c.spellType != 0) return "spellType=" + c.spellType + "≠0";
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0";
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0) return "filterSpecificCards 非空（白名单不归随机裁剪封闭形）";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空（ResolveUnitTargets=exclude_enchantments_not_mapped）";
            // 棋盘向标量/嵌套 countCriteria：不在行级 Matches 读点里；非中性一律 NotMine。
            if (c.playerTurn != 0) return "playerTurn=" + c.playerTurn + "≠0";
            if (c.countOptions != 0) return "countOptions=" + c.countOptions + "≠0";
            if (c.triggerIf != 0) return "triggerIf=" + c.triggerIf + "≠0";
            if (c.referenceValue != 0) return "referenceValue=" + c.referenceValue + "≠0";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性";
            // 随机裁剪两格：maxTargets 必须为正整数且有上限；targetSelectMethod 只收共享裁剪支的随机档 {0,4}。
            if (c.maxTargets <= 0) return "maxTargets=" + c.maxTargets + "≤0（本适配器只收随机裁剪形；maxTargets==0 的干净形归线 B ta10_allfiltered_clean）";
            if (c.maxTargets > LineCPaidTa10RandomCropMaxTargetsCap) return "maxTargets=" + c.maxTargets + ">" + LineCPaidTa10RandomCropMaxTargetsCap + "（超出合理上限）";
            if (c.targetSelectMethod != 0 && c.targetSelectMethod != 4) return "targetSelectMethod=" + c.targetSelectMethod + "∉{0,4}（只收共享 TargetContractsApplyTrim 的随机抽签支；1/6/7 确定性裁剪及其它值不归本适配器）";
            return null;
        }
    }
}
