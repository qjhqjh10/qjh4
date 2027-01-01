// StructuredAbility_AtomComposer_LineB_Ta90Ta110.cs — 会话508 · 线 B「目标面」扩展 II：ta90 targetIfMeetsCriteria ＋ ta110 adjacentToTargetIfMeetsCriteria（封闭形）
//
// ── 这是什么（只做目标适配器；⛔ 不改内置 handler / 帧 / 内核 / ResolveUnitTargets / TargetCriteriaEval / RNG / 到期器）──────────
//   把「同一份 truth targetCriteria」已经能由唯一共享契约 `RuleCore.ResolveUnitTargets` 完整解算的两种 ta 形状，接进通用行序列组合器：
//     · ta90  targetIfMeetsCriteria              —— 施放时点定的目标 `Chosen` 先入单例候选池，再过公共筛选 `TargetCriteriaEval.Matches` 全套常规格；
//                                                    命中 ⇒ Ok[chosen]；不满足条件/筛选 ⇒ Empty；chosen null ⇒ Empty（见下方「原版口径与边界」）。
//     · ta110 adjacentToTargetIfMeetsCriteria    —— 以点定目标 `Chosen` 为锚取 `MobEvent300Rules.AdjacentUnits(ctx, Chosen)` 原序邻居表
//                                                    （不含锚点；不预滤死活/残骸），逐个过 `Matches`，保序去重；再按 maxTargets/method 交 Resolver 尾段裁剪。
//   两个适配器都继承 `AtomUnitTargetAdapterBase`：Resolve（基类）= BuildRequest（基类 v23 默认口径）→ `ResolveUnitTargets(req)`；
//   AcceptsTargetStatus（基类默认）只收 Ok/Empty。⛔ 本文件不筛选、不排序、不裁剪、不掷骰、不认卡号——只做「这一行 truth targetCriteria 是否属于封闭形」的形状闸。
//
// ── 请求口径（BuildRequest 用基类默认，不覆盖）──────────────────────────────────────────────────────────────────────
//   CasterSeat=rc.Owner（施放方）；ThisCard=null；ActingCard=null；Chosen=rc.Chosen（= 玩家点定/触发传入的目标，原版 targetCard）；
//   CriteriaRow=本行 truth targetCriteria；Role=rc.Role（内核传 handler.TargetRole：Heal→Heal、Stun→Stun、Damage→Damage、其余 Buff；Resolver/Matches 目前不消费 Role）；
//   CommitRandom=rc.CommitRandom（内核预解传 true；单测/只读查询传 false 时随机裁剪回 NeedsRandomCommit ⇒ 基类默认 Accepts 拒收 ⇒ 整卡不认领）。
//
// ── 原版证据（第一权威 d:/2/tools/decomp_full/AbilityLogic__GetTargets.c；只读实读；行号=Ghidra 文件行）──────────────────────
//   · 入口 `:156-158`：`param_5(targetCard)` 为 null 时 `param_5 = param_4(actingCard)` —— 会话510 实读订正：该回落只在 ta180 `choiceResolution` 分支体内（`:89` `if(iVar6==0xb4)` 块；clean `targetCard == null ? actingCard : targetCard` 仅用于 mutation 过滤），**不是所有 ta 共用**；ta90/ta110 的 `param_5==null` 就是空池（见「边界」②）。
//   · ta90 `:747-758`（0x5a）：`param_5 != null` ⇒ 把 param_5 追加进候选池；**不 return**，落到 `:1086-1098` 公共循环
//     `FilterMethods__CheckIfMeetsCriteria(thisCard=param_3, candidate, targetCard=param_5, criteria=param_2, 0)`；
//     `:1100-1149` 处理 selectFromChooseResolution 收窄（本适配器形状层拒收该格）；`:1150-1371` 才裁剪。⇒ ta90 ≠ ta30 直返：身份相符后还要过全部常规筛。
//   · ta110 `:1046-1059`（0x6e）：`param_5 != null` ⇒ `pooled = BattleManager__GetAdjacentUnits(bm, param_5)`；null 时不进该支（候选保持空）。
//     没有 `IsAlive` 前置判断；之后同样落 `:1086-1098` 公共 Matches 与尾段裁剪。`BattleManager__GetAdjacentUnits.c:5-18` 按锚点 `+0x40` 所属方取该方 MinionManager；
//     `MinionManager__GetAdjacentUnits.c:18-118` 只在该方两条部队 List（`+0x60/+0x68`，含督军位）里按引用定位锚点后取邻位，不读死活位 ⇒ 邻居表保留将死/已死/残骸对象，过滤交 Matches。
//   · Matches 口径（本仓唯一实现 Core/TargetCriteriaEval.cs `TargetCriteriaEval.Matches`）：case90 `:152-162` 先身份（候选==targetCard，null⇒判不了），相符 `break` 继续常规格；case110 无短路，直接走常规格。
//   · 共享契约实读（Core/RuleCore.TargetContracts.cs `ResolveUnitTargets` ta90/ta110 分支 :902-926）与上面一致：ta90 作用对象 = r.Chosen；ta110 锚点 = r.Chosen。
//
// ── 封闭形（`LineBTa90TargetIfMeetsCriteriaWhy` / `LineBTa110AdjacentToChosenWhy` → 同一份 `LineBTargetIfMeetsCriteriaClosedWhy`；纯 truth 字段）──
//   ⛔ 只放行「ResolveUnitTargets + TargetCriteriaEval.Matches 两个共享实现都完整消费、且不需要战术正文里不存在的载体 UnitState」的格；任一格未放行 ⇒ NotMine（整卡回落旧路、零计数零 Drift、零状态）。
//   · 主开关：targetsAffected 恰为 90（或 110）。
//   · 阵营/卡种旗（Matches ②⑤⑥，逐候选取值确定，不掷骰）：friendlyUnits/enemyUnits ∈{0,1} 且至少一侧=1（两侧皆 0 的退化形不是可解池形，拒认）；
//     includeHero/includeMinions/includeSpells/includeWhispers/includeRemnants ∈{0,1}；excludeFriendlyHero/excludeEnemyHero ∈{0,1}（Matches ④ 按候选卡种/侧别确定性判）。
//   · 死字段/原版不读：includeWeapons、includeHeroParts 必须 0（原版卡种白名单只读四格；照 ta10 干净形严格收 0）。
//   · 依赖在场载体 thisCard 的三格：includeSelf、excludeNotSelf、excludeSimilarCards 必须 0。战术正文 ThisCard=null：Matches ③ 会把前两格整段跳过（非等价于原版筛选 ⇒ 拒认）；
//     excludeSimilarCards 要拿 thisCard.Card 比原卡，ThisCard=null 时恒回 null（Indeterminate）。excludeTargetted 必须 0（Matches/Resolver 全链未消费该格，⛔ 不静默忽略）。
//   · 阵营/关键词/特性筛选族（只放开 Matches 有确定映射的封闭白名单；未映射值一律 NotMine）：
//       keywordFilter ∈ {0} ∪ {5 infantry,10 vehicle,15 monster,20 structure,25 battlesuit,30 drone,35 beast,40 daemon}（= Matches `KindWordOfKeyword` 可识别集）；
//         excludeRace ∈{0,1}；keywordFilter==0 时 excludeRace 必须 0（否则是无关键词却要排除的无意义形）。
//       traitsFilter ∈ {0} ∪ {5,70,80,100,310,330,390,480,610,650,680,730,780,910,975,980,1170,1185,1200,1240,1260}（= Matches `TraitNameOf` 可识别集）；
//         excludeTrait ∈{0,1}；traitsFilter==0 时 excludeTrait 必须 0。⛔ 不认识的 traitsFilter（如 985 camouflage 未登记）→ Matches 回 null，本适配器形状层直接 NotMine。
//   · 条件格：conditionsFilter==0 ⇒ excludeCondition 必须 0；conditionsFilter≠0 ⇒ 必须 `ConditionEval.KindOf(conditionsFilter)==Kind.Ok`（有求值分支的已映射条件），且 excludeCondition∈{0,1}。
//       Kind.OriginalUnhandled（290/300/310）/ Kind.ModelGap / Kind.UnknownValue 一律形状层 NotMine。已映射条件若在某个候选/局面上仍回 null（如缺上下文），
//       ResolveUnitTargets 回 Indeterminate ⇒ 基类 Accepts 只收 Ok/Empty ⇒ 整卡不认领零计数零 Drift（⛔ 不部分保留、不半执行）。
//   · 🆕 会话510「筛选维度扩展」：以下四族由唯一实现 `TargetCriteriaEval.Matches` 完整消费、逐候选三值确定，形状层按封闭取值域放行（⛔ 本文件仍不写任何筛选谓词）：
//       – 阵营 `chosenArmy` + `armyFilter`（Matches ⑭ → `ArmyPasses` → `ArmyPassesFor`，读候选 `CardDef.Faction` 字符串 OrdinalIgnoreCase；`CardArmy` 映射只认 `FactionOfArmy` 13 阵营 + Neutral=0）：
//           chosenArmy ∈ {0,10,20,30,40,50,60,70,80,90,100,110,120,130}（其余含 -1 未映射 ⇒ NotMine）；armyFilter ∈ {0 AnyArmy, 1 OnlyChosenArmy, 2 ExcludeChosenArmy, 3 OnlyChosenArmyOrNeutral}。
//           armyFilter=0 ⇒ 不筛（原版不读 chosenArmy）；1/2/3 ⇒ 逐候选比较（3：相等或候选 Faction=="Neutral"）。armyFilter∉{0,1,2,3}（含 -1、≥4 原版仅 LogError→true 的越界档）⇒ NotMine。
//           ArmyPassesFor 回 null 的情形（armyFilter=0 之外 chosenArmy 未映射 / 候选 Faction 空 / 候选 Card==null）⇒ 运行期 Resolver=Indeterminate ⇒ 整卡不认领（零半执行）。
//       – 四组数值筛选 `attack/currentHealth/manaCost/rarity` 的 `*Filter` + `*FilterOption`（Matches ⑪ → `StatGroupsPass` → `MeetsStatCriteria`；原版 `FilterMethods__CheckIfMeetsCriteria.c:320-377`）：
//           Option 封闭集 = {0 NotApplicable, 1 EqualTo, 2 EqualOrHigher, 3 EqualOrLower, 6 EqualOrLowerIncludingBastion, 8 RandomChance, 9 EqualToAlt, 10 EqualOrHigherAlt, 11 EqualOrLowerAlt}。
//           · Option=0：原版 `if (param_4 != 0)` 整组跳过（数值被忽略，不筛）；Filter 任意非 -1 值均无效果（休眠阈值照原版忽略）。
//           · Option=1/2/3：候选当前值 vs Filter（== / Filter<=stat / stat<=Filter）。攻击=候选`Attack`(当前近战)；血=候选`Health`(当前)；费=`RuleCore.CostOf(ctx, 候选侧, instance)`（instance==null 退回 `Card.Cost`，=原版 get_CurrentCost）；稀有度=`RarityOf(Card)`（None0/Common1/Rare2/Epic3/Legendary4/Special5）。
//           · Option=6：`stat + altValue <= Filter`（原版 case6 先加 altValue 再落 case3）。altValue 逐组照原版：攻=候选`RangedAttack`；血=候选`Bastion`(850)；费/稀有度=0（原版字面传 0）。
//           · Option=8：原版 `MeetsStatCriteria` switch **无 case 8**，落 default `return true` ⇒ 恒放行且不掷骰（零 RNG）；照抄。
//           · Option=9/10/11：`altValue == Filter` / `Filter <= altValue` / `altValue <= Filter`；altValue 同 Option6（攻=候选远程；血=候选堡垒；费/稀有度=0）。
//           · `*FilterOption==-1`(Unknown) ⇒ NotMine；`*Filter==-1`（没落哨兵；不论 Option 一律 NotMine —— Option=0 时 Matches 本会忽略 Filter，但 -1 是「未知数据」不是阈值，形状层从严不收）。
//           · Option 4/5/7（…ToThisUnitAttack）需拿载体 `thisCard.Attack` 比较；战术正文 ThisCard=null ⇒ `TryStatThisCardStat` 必回 null(Indeterminate) ⇒ 形状层 NotMine。其余（-1/≥12）未映射 ⇒ NotMine。
//           · 候选运行期缺数据（Card==null 读不到费/稀有度；稀有度串不认识；`StatArgsReady` 不满足）⇒ Matches 回 null → Resolver Indeterminate → 整卡不认领零计数零 Drift（不把「判不了」当淘汰）。
//       – 法术类型 `spellType`（Matches ⑦；原版 `CheckIfMeetsCriteria.c:294-297` 与候选 `rawCardData.spellType(+0x90)` 数值全等）：
//           只收 `SpellType` 枚举已映射值 {0 Normal} ∪ {10,20,30,40,50,60,70,80,90,95,100,110,120,130,140,150,160,170,180,190,200,210,220,230,240,250,260,265,270}。
//           spellType=0(Normal) ⇒ Matches 不筛；非零 ⇒ 候选 `CardDef.SpellType` 必须 == 该值（候选 SpellType<0「未知」⇒ null → Indeterminate；本仓 cards_engine 1142 张全带 spellType：unit/hero=0，tactic/defence 取值见枚举）。未映射值（如 1、5、-1、999）⇒ NotMine。
//       – selectFromChooseResolution 仍必须 0（选择集另轨；Resolver 明报不支持）。白名单/棋盘标量/未映射条件/载体内建格等其余格口径不变。
//   · 白名单/排除附魔表：filterSpecificCards、excludeEnchantments 缺席或空（非空拒认；前者本批未开放，后者 ResolveUnitTargets 明报 Unsupported）。
//   · 棋盘向标量/嵌套 countCriteria：playerTurn/countOptions/triggerIf/referenceValue 必须 0；countCriteria 缺席或 TruthCriteriaAbsent。
//   · 裁剪：maxTargets ≥ 0（0=不裁）；targetSelectMethod ∈ {0,1,4,6,7}（= ResolveUnitTargets `TargetContractsFilteredShapeWhy` 放行集）。
//       仅当 maxTargets≥1 且已筛池.Count>maxTargets 才触发：method 0/4 = 随机无放回抽 maxTargets 次（真实结算 CommitRandom=true → ctx.GetRandomInt，消耗 maxTargets 次游标；
//       CommitRandom=false → NeedsRandomCommit 零 RNG 且被 Accepts 拒收）；method 1/6/7 = Resolver 既有稳定排序/取表头，零 RNG。其它 method（2/3/5…）形状层 NotMine。
//   · ta90 单例池至多 1 个候选 ⇒ 任何 maxTargets≥1 都不会触发裁剪、永不掷骰（truth 里 ta90+maxTargets=1 是常见形，照 Resolver 原样放行）。ta110 邻居可为多目标 ⇒ 随机裁剪真实可达。
//
// ── 原版口径与边界（交主对话裁定；⛔ 本文件不伪补、不改 Resolver）──────────────────────────────────────────────────────────
//   ① 「选定目标」归属：原版 ta90/ta110 的 param_5 = 本轮 ability 的 targetCard（玩家点定/触发传入）；本 composer 的对应输入 = 内核 `AtomRowTargetResolveContext.Chosen`（= req.Chosen）。
//      适配器不读督军/NOT 本人/前序行目标充当锚点；多行共享同一 chosen（每行用各自 truth criteria 重新判）。
//   ② chosen=null：`ResolveUnitTargets` ta90 直接回 Empty、ta110 回 Empty。会话510 订正：原版 ta90 `:747-758` / ta110 `:1046-1059` 都只判自己的 `param_5(targetCard)!=null`，
//      不在这些分支回落 actingCard（`:156-158` 只在 ta180 块内，见上）⇒ Resolver 的 chosen=null ⇒ Empty 与原版一致，本适配器不拿 ThisCard/督军/ActingCard 冒充。
//      真实自然认领的 ta90/ta110 行均 targeted=1；targeted=0 的 ta90 邻形见 live truth 枚举。
//   ③ 锚点死亡：原版 ta110 分支只看 param_5!=null，MinionManager 取邻不读死活（刚死不立即离表时原版仍取邻）。会话510 起 `ResolveUnitTargets` 已去掉旧 `!Chosen.IsAlive ⇒ Empty` 前置：
//      锚点 null ⇒ Empty；已死但仍是棋盘列表成员 ⇒ 照常取邻（原序、不预滤死活邻居、交 Matches 判）；不在列表/已离场 ⇒ AdjacentUnits 定位不到 ⇒ Empty。本适配器只转调 Resolver，不再有该口径差。
//   ④ 原版 ta110 邻居池同样先过 `selectFromChooseResolution` 收窄（:1100-1149）——本适配器形状层已拒收该格，不会半执行。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 B 目标适配器键：ta90 targetIfMeetsCriteria（点定目标过条件/筛选；封闭形）。</summary>
        internal const string LineBShapeTa90TargetIfMeetsCriteria = "ta90_target_if_meets_criteria";
        /// <summary>线 B 目标适配器键：ta110 adjacentToTargetIfMeetsCriteria（以点定目标为锚取相邻原序；封闭形）。</summary>
        internal const string LineBShapeTa110AdjacentToChosen = "ta110_adjacent_to_chosen";

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 B 适配器 3 · ta90 targetIfMeetsCriteria（chosen 先入单例池 → Matches 全套 → Ok/Empty）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineBTa90TargetIfMeetsCriteriaAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineBTa90TargetIfMeetsCriteriaAdapter Instance = new LineBTa90TargetIfMeetsCriteriaAdapter();
            LineBTa90TargetIfMeetsCriteriaAdapter() { }

            internal override string Shape { get { return LineBShapeTa90TargetIfMeetsCriteria; } }

            /// <summary>只认 targetsAffected==90 且过 `LineBTa90TargetIfMeetsCriteriaWhy` 封闭形的行；其余 NotMine（why 仅诊断）。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                string cw = LineBTa90TargetIfMeetsCriteriaWhy(c);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            // BuildRequest / Resolve / AcceptsTargetStatus：全部沿用 AtomUnitTargetAdapterBase 默认（CasterSeat=rc.Owner, ThisCard=null, ActingCard=null,
            // Chosen=rc.Chosen, CriteriaRow=行 truth targetCriteria, Role=rc.Role, CommitRandom=rc.CommitRandom → ResolveUnitTargets；只收 Ok/Empty）。
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 B 适配器 4 · ta110 adjacentToTargetIfMeetsCriteria（chosen 为锚 → 相邻原序 → Matches → 裁剪）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineBTa110AdjacentToChosenAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineBTa110AdjacentToChosenAdapter Instance = new LineBTa110AdjacentToChosenAdapter();
            LineBTa110AdjacentToChosenAdapter() { }

            internal override string Shape { get { return LineBShapeTa110AdjacentToChosen; } }

            /// <summary>只认 targetsAffected==110 且过 `LineBTa110AdjacentToChosenWhy` 封闭形的行；其余 NotMine（why 仅诊断）。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                string cw = LineBTa110AdjacentToChosenWhy(c);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            // BuildRequest / Resolve / AcceptsTargetStatus：全部沿用基类默认（Chosen=rc.Chosen 即锚点；其余同 ta90 行）。
        }

        /// <summary>ta90 封闭形判定（纯函数；返回 null=可交 ResolveUnitTargets，非 null=NotMine 原因）。</summary>
        internal static string LineBTa90TargetIfMeetsCriteriaWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 90) return "targetsAffected=" + c.targetsAffected + "≠90";
            return LineBTargetIfMeetsCriteriaClosedWhy(c);
        }

        /// <summary>ta110 封闭形判定（纯函数；返回 null=可交 ResolveUnitTargets，非 null=NotMine 原因）。</summary>
        internal static string LineBTa110AdjacentToChosenWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 110) return "targetsAffected=" + c.targetsAffected + "≠110";
            return LineBTargetIfMeetsCriteriaClosedWhy(c);
        }

        /// <summary>ta90 / ta110 共用的封闭形形状闸（只读 truth criteria；不筛候选、不求值、不掷骰）。返回 null=放行。
        /// 🆕 会话511：`allowCardWhitelist` 缺省 false（ta90/ta110 旧闸逐字不变，旧断言/自然认领面不动）；仅目标面 II 的新相邻形状
        /// （ta113/ta115）传 true ⇒ 放开 `filterSpecificCards` 非空白名单（唯一实现 `TargetCriteriaEval.Matches` ⑫ 按候选 `CardDef.Id` Ordinal 全等筛，
        /// 候选 Card==null ⇒ 不命中淘汰，逐候选确定；`TargetContractsFilteredShapeWhy` 本就放行该表）。其余格口径完全相同。</summary>
        internal static string LineBTargetIfMeetsCriteriaClosedWhy(CardAbilitiesTruth.CriteriaDto c, bool allowCardWhitelist = false)
        {
            if (c == null) return "targetCriteria 缺席";
            // ── 阵营/卡种旗（Matches ②④⑤⑥：逐候选取值确定）──
            if (!LineBIsFlag01(c.friendlyUnits)) return "friendlyUnits=" + c.friendlyUnits + "∉{0,1}";
            if (!LineBIsFlag01(c.enemyUnits)) return "enemyUnits=" + c.enemyUnits + "∉{0,1}";
            if (c.friendlyUnits == 0 && c.enemyUnits == 0) return "friendlyUnits/enemyUnits 全 0（未声明任何一侧，不是可解池形）";
            if (!LineBIsFlag01(c.includeHero)) return "includeHero=" + c.includeHero + "∉{0,1}";
            if (!LineBIsFlag01(c.includeMinions)) return "includeMinions=" + c.includeMinions + "∉{0,1}";
            if (!LineBIsFlag01(c.includeSpells)) return "includeSpells=" + c.includeSpells + "∉{0,1}";
            if (!LineBIsFlag01(c.includeWhispers)) return "includeWhispers=" + c.includeWhispers + "∉{0,1}";
            if (!LineBIsFlag01(c.includeRemnants)) return "includeRemnants=" + c.includeRemnants + "∉{0,1}";
            if (!LineBIsFlag01(c.excludeFriendlyHero)) return "excludeFriendlyHero=" + c.excludeFriendlyHero + "∉{0,1}";
            if (!LineBIsFlag01(c.excludeEnemyHero)) return "excludeEnemyHero=" + c.excludeEnemyHero + "∉{0,1}";
            // ── 死字段：原版不读，严格收 0 ──
            if (c.includeWeapons != 0) return "includeWeapons=" + c.includeWeapons + "≠0（原版死字段，严格收 0）";
            if (c.includeHeroParts != 0) return "includeHeroParts=" + c.includeHeroParts + "≠0（原版死字段，严格收 0）";
            // ── 依赖在场载体 thisCard / Resolver 未消费的格：严格收 0 ──
            if (c.includeSelf != 0) return "includeSelf=" + c.includeSelf + "≠0（要载体 thisCard，战术正文无载体，本步不收）";
            if (c.excludeNotSelf != 0) return "excludeNotSelf=" + c.excludeNotSelf + "≠0（要载体 thisCard，战术正文无载体，本步不收）";
            if (c.excludeSimilarCards != 0) return "excludeSimilarCards=" + c.excludeSimilarCards + "≠0（要载体 thisCard 比原卡）";
            if (c.excludeTargetted != 0) return "excludeTargetted=" + c.excludeTargetted + "≠0（ResolveUnitTargets/TargetCriteriaEval 未消费该格）";
            // ── 关键词/阵营筛选（只放开 Matches KeywordPasses/KindWordOfKeyword 有确定映射的集）──
            if (c.keywordFilter != 0 && !LineBIsMappedKeywordFilter(c.keywordFilter))
                return "keywordFilter=" + c.keywordFilter + " 未映射（Matches KeywordPasses 回 null ⇒ 不收）";
            if (!LineBIsFlag01(c.excludeRace)) return "excludeRace=" + c.excludeRace + "∉{0,1}";
            if (c.keywordFilter == 0 && c.excludeRace != 0) return "excludeRace=" + c.excludeRace + "≠0 但 keywordFilter=0（无关键词可排除）";
            // 🆕 会话510：阵营筛选放开（Matches ⑭ ArmyPasses/ArmyPassesFor 逐候选读 CardDef.Faction；封闭映射见 LineBArmyFilterClosedWhy）。
            {
                string aw = LineBArmyFilterClosedWhy(c.chosenArmy, c.armyFilter);
                if (aw != null) return aw;
            }
            // ── 特性筛选（只放开 Matches TraitPasses/TraitNameOf 有确定映射的集）──
            if (c.traitsFilter != 0 && !LineBIsMappedTraitFilter(c.traitsFilter))
                return "traitsFilter=" + c.traitsFilter + " 未映射（Matches TraitPasses 回 null ⇒ 不收）";
            if (!LineBIsFlag01(c.excludeTrait)) return "excludeTrait=" + c.excludeTrait + "∉{0,1}";
            if (c.traitsFilter == 0 && c.excludeTrait != 0) return "excludeTrait=" + c.excludeTrait + "≠0 但 traitsFilter=0（无特性可排除）";
            // ── 条件格（ConditionEval.KindOf==Ok 的已映射条件；运行期 null ⇒ Indeterminate ⇒ 整卡不认领）──
            if (c.conditionsFilter == 0)
            {
                if (c.excludeCondition != 0) return "excludeCondition=" + c.excludeCondition + "≠0（无 conditionsFilter 条件值可判）";
            }
            else
            {
                if (!LineBIsFlag01(c.excludeCondition)) return "excludeCondition=" + c.excludeCondition + "∉{0,1}（conditionsFilter=" + c.conditionsFilter + "）";
                ConditionEval.Kind kind = ConditionEval.KindOf(c.conditionsFilter);
                if (kind != ConditionEval.Kind.Ok)
                    return "conditionsFilter=" + c.conditionsFilter + " 未映射/未支持（ConditionEval.KindOf=" + kind + "；只收 Kind.Ok 已映射条件）";
            }
            // ── 🆕 会话510：四组数值筛选放开（Matches ⑪ StatGroupsPass/MeetsStatCriteria 已完整消费；只收三值确定且不依赖载体 thisCard 的 Option）──
            {
                string fw;
                fw = LineBStatFilterClosedWhy("attackFilter", c.attackFilter, c.attackFilterOption); if (fw != null) return fw;
                fw = LineBStatFilterClosedWhy("currentHealthFilter", c.currentHealthFilter, c.currentHealthFilterOption); if (fw != null) return fw;
                fw = LineBStatFilterClosedWhy("manaCostFilter", c.manaCostFilter, c.manaCostFilterOption); if (fw != null) return fw;
                fw = LineBStatFilterClosedWhy("rarityFilter", c.rarityFilter, c.rarityFilterOption); if (fw != null) return fw;
                // 🆕 会话510：法术类型放开（Matches ⑦ 逐候选与 rawCardData.spellType 数值全等；只收 SpellType 枚举已映射值）
                fw = LineBSpellTypeFilterClosedWhy(c.spellType); if (fw != null) return fw;
            }
            // 选择集来源：另轨，仍严格中性
            if (c.selectFromChooseResolution != 0) return "selectFromChooseResolution=" + c.selectFromChooseResolution + "≠0（选择集另轨）";
            // ── 引用表：白名单本批未开放；排除附魔表 Resolver 明报 Unsupported ⇒ 必须空 ──
            if (c.filterSpecificCards != null && c.filterSpecificCards.Length > 0 && !allowCardWhitelist) return "filterSpecificCards 非空（白名单本步未放开）";
            if (c.excludeEnchantments != null && c.excludeEnchantments.Length > 0) return "excludeEnchantments 非空（ResolveUnitTargets=exclude_enchantments_not_mapped）";
            // ── 棋盘向标量/嵌套 countCriteria：不在行级 Matches 读点里；非中性一律 NotMine ──
            if (c.playerTurn != 0) return "playerTurn=" + c.playerTurn + "≠0（board 标量，本步不收）";
            if (c.countOptions != 0) return "countOptions=" + c.countOptions + "≠0（board 标量，本步不收）";
            if (c.triggerIf != 0) return "triggerIf=" + c.triggerIf + "≠0（board 标量，本步不收）";
            if (c.referenceValue != 0) return "referenceValue=" + c.referenceValue + "≠0（board 标量，本步不收）";
            if (c.countCriteria != null && !TruthCriteriaAbsent(c.countCriteria.ToCriteriaDto())) return "countCriteria 非中性（本步不收）";
            // ── 裁剪：只收 ResolveUnitTargets 尾段支持的 maxTargets≥0 / method∈{0,1,4,6,7} ──
            if (c.maxTargets < 0) return "maxTargets=" + c.maxTargets + "<0（非法裁剪上限）";
            int m = c.targetSelectMethod;
            if (m != 0 && m != 1 && m != 4 && m != 6 && m != 7)
                return "targetSelectMethod=" + m + "∉{0,1,4,6,7}（ResolveUnitTargets 对该选法 Unsupported/未开放）";
            return null;
        }

        /// <summary>Matches `KindWordOfKeyword` 可识别的 Keyword 枚举值（封闭白名单镜像；⛔ 不改判定）。</summary>
        internal static bool LineBIsMappedKeywordFilter(int v)
        {
            switch (v)
            {
                case 5: case 10: case 15: case 20: case 25: case 30: case 35: case 40: return true;
                default: return false;
            }
        }

        /// <summary>Matches `TraitNameOf` 可识别的 DefinedTrait 枚举值（封闭白名单镜像；未登记值如 985 camouflage 不在内）。</summary>
        internal static bool LineBIsMappedTraitFilter(int v)
        {
            switch (v)
            {
                case 5: case 70: case 80: case 100: case 310: case 330: case 390: case 480:
                case 610: case 650: case 680: case 730: case 780: case 910: case 975: case 980:
                case 1170: case 1185: case 1200: case 1240: case 1260:
                    return true;
                default: return false;
            }
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  🆕 会话510 · 筛选维度扩展：形状层封闭取值域（纯函数；只读 truth criteria 数值，不筛候选、不求值、不掷骰）
        //  证据：d:/2/tools/decomp_full/FilterMethods__{CheckIfMeetsCriteria,MeetsStatCriteria,MeetsArmyCriteria}.c +
        //        d:/2/Warpforge_code/Scripts/Assembly-CSharp/{StatFilterOptions,ArmyFilterOptions,CardArmy,SpellType}.cs +
        //        本仓唯一实现 TargetCriteriaEval.Matches ⑪⑭⑦ / StatGroupsPass / MeetsStatCriteria / ArmyPassesFor / RarityOf。
        //  ⛔ 这里只回答「这一行的取值是否落在唯一实现有确定映射的封闭域内」；真正的候选筛选永远只在 TargetCriteriaEval.Matches。
        // ════════════════════════════════════════════════════════════════════════════════════════════════

        /// <summary>会话510：`CardArmy` 封闭映射（= TargetCriteriaEval.FactionOfArmy 可识别的 13 阵营 + Neutral(0)；⛔ 不复制字符串表，只认这些整数）。</summary>
        internal static bool LineBIsMappedCardArmy(int army)
        {
            switch (army)
            {
                case 0: case 10: case 20: case 30: case 40: case 50: case 60: case 70:
                case 80: case 90: case 100: case 110: case 120: case 130: return true;
                default: return false;
            }
        }

        /// <summary>会话510：`chosenArmy` + `armyFilter` 的封闭形状闸（返回 null=放行交 Matches ⑭；非 null=NotMine 原因）。
        /// 原版 `MeetsArmyCriteria(cardArmy, chosenArmy, armyFilter)`：0 AnyArmy ⇒ true（不读 chosenArmy）；1 OnlyChosenArmy ⇒ 相等；
        /// 2 ExcludeChosenArmy ⇒ 不等；3 OnlyChosenArmyOrNeutral ⇒ 相等或候选为 Neutral；其余值原版只 LogError 后仍 true。
        /// ⇒ 只放行已映射的 {0,1,2,3}；越界值（含 -1）不是「已映射选项」，保持 NotMine。chosenArmy 须落在封闭 CardArmy 映射内（含 armyFilter=0 时的休眠值）。
        /// 运行期 null：armyFilter∈{1,2,3} 且候选 Card==null / Faction 空串 ⇒ ArmyPassesFor 回 null ⇒ Resolver Indeterminate ⇒ 整卡不认领（不半执行）。</summary>
        internal static string LineBArmyFilterClosedWhy(int chosenArmy, int armyFilter)
        {
            if (!LineBIsMappedCardArmy(chosenArmy))
                return "chosenArmy=" + chosenArmy + " 未映射（CardArmy 封闭集 {0 Neutral,10,20,30,40,50,60,70,80,90,100,110,120,130}；FactionOfArmy=null 或未知哨兵 ⇒ 不收）";
            if (armyFilter == 0 || armyFilter == 1 || armyFilter == 2 || armyFilter == 3) return null;
            return "armyFilter=" + armyFilter + " 未映射（ArmyFilterOptions 只收 {0 AnyArmy,1 OnlyChosenArmy,2 ExcludeChosenArmy,3 OnlyChosenArmyOrNeutral}；越界值原版仅 LogError→true，本闸 NotMine）";
        }

        /// <summary>会话510：`StatFilterOptions` 中「不依赖载体 thisCard、三值确定」的封闭集（攻/血/费/稀有度四组共用）。
        ///   · 0 NotApplicable：原版 `if (param_4 != 0)` 整组跳过（恒放行、不看 Filter）；
        ///   · 1 EqualTo / 2 EqualOrHigher / 3 EqualOrLower：候选当前值 vs Filter；
        ///   · 6 EqualOrLowerIncludingBastion：`stat + altValue <= Filter`（altValue 攻=候选远程 / 血=候选堡垒 / 费与稀有度=0）；
        ///   · 8 RandomChance：原版 MeetsStatCriteria 反编译 switch 无 case 8 ⇒ 落 default `return true`，不掷骰（Repo MeetsStatCriteria case8 同句）；
        ///   · 9 EqualToAlt / 10 EqualOrHigherAlt / 11 EqualOrLowerAlt：Filter 与 altValue 比较（altValue 同 6）。
        /// ⛔ 4 EqualOrLowerToThisUnitAttack / 5 HigherToThisUnitAttack / 7 LowerToThisUnitAttack：`TryStatThisCardStat` 要 thisCard.Attack；
        ///    战术正文 ThisCard=null ⇒ 必回 null(Indeterminate) ⇒ 永不收录（不是确定值）。-1 Unknown 与 ≥12 越界值未映射 ⇒ 不收。</summary>
        internal static bool LineBIsClosedStatOption(int option)
        {
            switch (option)
            {
                case 0: case 1: case 2: case 3: case 6: case 8: case 9: case 10: case 11:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>会话510：一组数值筛选（Filter + Option）的封闭形状闸。返回 null=放行交 Matches ⑪ StatGroupsPass；非 null=NotMine 原因。
        /// 只读 truth 两格：Option 必须 ∈ LineBIsClosedStatOption；Filter 不得是 -1（CountSetSpec.Unknown=「未知/没落」哨兵，StatArgsReady 会回 null ⇒ Indeterminate）。
        /// Option=0 时原版忽略 Filter（休眠阈值也照原版忽略，确定性放行）；Option≠0 时 Filter 为任意整数阈值（含 0，如「攻击力==0」「费用<=0」是合法比较）。</summary>
        internal static string LineBStatFilterClosedWhy(string name, int filter, int option)
        {
            if (!LineBIsClosedStatOption(option))
            {
                if (option == 4 || option == 5 || option == 7)
                    return name + "Option=" + option + " 需与载体 thisCard 近战攻击比较（战术正文 ThisCard=null ⇒ Matches 必回 Indeterminate；形状层 NotMine）";
                return name + "Option=" + option + " 未映射（StatFilterOptions 封闭集 {0,1,2,3,6,8,9,10,11}；" + name + "=" + filter + "）";
            }
            if (filter == CardDef.CountSetSpec.Unknown)
                return name + "=-1 未知（没落哨兵 ⇒ StatArgsReady 回 null；形状层 NotMine；" + name + "Option=" + option + "）";
            return null;
        }

        /// <summary>会话510：`SpellType` 枚举的非零已映射值（d:/2/Warpforge_code/Scripts/Assembly-CSharp/SpellType.cs 全 29 个；0 Normal 另计）。</summary>
        internal static bool LineBIsMappedSpellType(int spellType)
        {
            switch (spellType)
            {
                case 10: case 20: case 30: case 40: case 50: case 60: case 70: case 80:
                case 90: case 95: case 100: case 110: case 120: case 130: case 140: case 150:
                case 160: case 170: case 180: case 190: case 200: case 210: case 220: case 230:
                case 240: case 250: case 260: case 265: case 270:
                    return true;
                default: return false;
            }
        }

        /// <summary>会话510：`spellType` 形状闸（返回 null=放行交 Matches ⑦；非 null=NotMine）。
        /// 原版 `CheckIfMeetsCriteria.c:294-297`：`if (criteria.spellType != 0 && evaluated.rawCardData.spellType != criteria.spellType) return 0;`
        /// ⇒ 0 Normal 不筛；非零按整数全等比较。只收 SpellType 枚举已映射值；-1 Unknown（Matches ⑦ 回 null ⇒ Indeterminate）与未映射整数（1/5/999…）保持 NotMine。
        /// 运行期 null：候选 Card==null 或 `CardDef.SpellType<0`（自设/旧表未知）⇒ Matches 回 null ⇒ Resolver Indeterminate ⇒ 整卡不认领（零半执行）。</summary>
        internal static string LineBSpellTypeFilterClosedWhy(int spellType)
        {
            if (spellType == 0) return null;
            if (spellType == CardDef.CountSetSpec.Unknown) return "spellType=-1 未知（没落哨兵 ⇒ Matches ⑦ 回 null；NotMine）";
            if (!LineBIsMappedSpellType(spellType)) return "spellType=" + spellType + " 未映射（SpellType 枚举封闭集不含该值；0=Normal 不筛，非零须为枚举成员）";
            return null;
        }
    }
}
