// StructuredAbility_AtomComposer_LineB_TargetsII.cs — 会话511 · Wave4 · 目标面 II：督军相邻族 ta113 / ta115（GetTargets 其它分支）
//
// ── 这是什么（只做目标适配器；⛔ 不改内置 handler / 帧 / 内核 / TargetCriteriaEval / RNG / 到期器；⛔ 认卡号）──────────────
//   把原版 `AbilityLogic.GetTargets` 的两个「督军相邻」分支接进通用行序列组合器：
//     · ta113 adjacentToFriendlyWarlordIfMeetsCriteria —— 锚点 = `GetHero(thisCard.isPlayer)`（施放方督军）→ `GetAdjacentUnits(督军)`：
//       左翼列表首员、右翼列表首员（两翼稠密表贴督军→外侧的上盘序；空翼跳过；不含督军本人；不预滤死活/残骸）→ 逐候选 `TargetCriteriaEval.Matches` 全套常规格 → 同一尾段裁剪。
//     · ta115 adjacentToEnemyWarlordIfMeetsCriteria  —— 同支，锚点 = `GetHero(thisCard.isPlayer == 0)`（对方督军）；池 = 对方两翼首员。
//   两个适配器都继承 `AtomUnitTargetAdapterBase`：Resolve（基类）= BuildRequest（基类 v23 默认口径）→ `RuleCore.ResolveUnitTargets(req)`；
//   AcceptsTargetStatus（基类默认）只收 Ok/Empty。⛔ 本文件不筛选、不排序、不裁剪、不掷骰——只做「这一行 truth targetCriteria 是否属于封闭形」的形状闸。
//
// ── 请求口径（BuildRequest 用基类默认，不覆盖）──────────────────────────────────────────────────────────────────────
//   CasterSeat=rc.Owner（施放方座位）；ThisCard=null；ActingCard=null；Chosen=rc.Chosen（ta113/ta115 不读 targetCard）；CriteriaRow=本行 truth targetCriteria；
//   Role=rc.Role；CommitRandom=rc.CommitRandom（内核预解传 true；只读查询传 false 时随机裁剪回 NeedsRandomCommit ⇒ 基类默认 Accepts 拒收 ⇒ 整卡不认领零 RNG）。
//   `thisCard.isPlayer` 替身 = rc.Owner（= r.CasterSeat）：战术正文 thisCard=刚打出的战术牌本身，其归属方=施放方；与既有 ta10 建池 / ta240 的 owner 口径一致。
//
// ── 原版证据（第一权威 d:/2/tools/decomp_full/；行号=Ghidra 文件行；clean 可读 C# 仅辅助定位）──────────────────────────────
//   · `AbilityLogic__GetTargets.c:1061-1070`（0x71）：`if (*(int *)(param_2 + 0x10) == 0x71) { uVar8 = BattleManager__GetHero(param_1, *(undefined1 *)(param_3 + 0x40), 0);
//       uVar8 = BattleManager__GetAdjacentUnits(param_1, uVar8, 0); ... }`（param_1=manager, param_2=criteria, param_3=thisCard）。clean `AbilityLogic.cs:3950-3953` 同形。
//   · `AbilityLogic__GetTargets.c:1071-1080`（0x73）：`uVar8 = BattleManager__GetHero(param_1, *(char *)(param_3 + 0x40) == '\0', 0); uVar8 = BattleManager__GetAdjacentUnits(param_1, uVar8, 0)`。clean `AbilityLogic.cs:3955-3958` 同形。
//   · 两支均不 return，落 `:1086-1098` 公共循环：`FilterMethods__CheckIfMeetsCriteria(param_3=thisCard, candidate, param_5=targetCard, param_2=criteria, 0)`，不满足者 Remove；
//     `:1100-1163` excludeSimilarCards / selectFromChooseResolution（本闸对前者收 0、后者收 0）；`:1164-1371` 尾段裁剪（见 RuleCore.TargetContracts.cs [T6]）。
//   · `AbilityLogic__GetTargets.c:208-218`：进筛选支前 `param_3(thisCard)==null` 直接抛；`:1063` 用 `*(undefined1 *)(param_3 + 0x40)` ⇒ thisCard 必须存在。
//   · `BattleManager__GetHero.c:2-17`：`param_2 != 0` 取 player 侧字段、否则 enemy 侧字段，返回 PlayerManager 的督军引用；PlayerManager 缺失 ⇒ 抛（FUN_1803f47a0）。
//   · `MinionManager__GetAdjacentUnits.c`（锚点 == GetHero(锚点.isPlayer) 分支）：先追加左翼列表 `+0x60` 第 0 项（非空时），再追加右翼列表 `+0x68` 第 0 项（非空时）→ 返回；
//     随从锚点才走「外侧 i+1、内侧 i-1 或督军」；全程不读死活/残骸。本仓唯一相邻原语 `MobEvent300Rules.AdjacentUnits(ctx, carrier)` 的督军分支即该序
//     （`BoardSlots.SlotOf(Left,i)` 贴督军→外侧；`DenseAt(Left,0)` 得左翼首员、`DenseAt(Right,0)` 得右翼首员；s510 B536 已用同一原语对拍 ta110）。
//   · `Matches` 口径（本仓唯一实现 Core/TargetCriteriaEval.cs `TargetCriteriaEval.Matches`）：ta113/ta115 不在特例短路表 ⇒ 逐候选走全部常规格
//     （②阵营旗以 owner 为 thisCard.isPlayer 替身、⑤⑥卡种旗、⑦spellType、⑧条件、⑨关键词、⑩特性、⑪四组数值、⑫白名单、⑬附魔、⑭阵营；⑮ ta100 尾判不适用）。
//   · 共享契约实读（Core/RuleCore.TargetContracts.cs `ResolveUnitTargets` 会话511 新增相邻族块）：ta113 锚点 = WarlordOfSide(ctx, CasterSeat)，
//     ta115 锚点 = WarlordOfSide(ctx, 1 - CasterSeat)；池/序/筛选/裁剪如上。
//
// ── 封闭形（`LineBTa113AdjacentToFriendlyWarlordWhy` / `LineBTa115AdjacentToEnemyWarlordWhy` → `LineBTargetIfMeetsCriteriaClosedWhy(c, allowCardWhitelist:true)`）──
//   · 主开关：targetsAffected 恰为 113（或 115）。其余格 = 会话508/510 的 ta90/ta110 封闭闸同一份实现（阵营旗/卡种旗/关键词/特性/条件/四组数值 Option/法术类型/阵营筛选），
//     唯一差别：本族传 `allowCardWhitelist:true` ⇒ 放开 `filterSpecificCards` 非空白名单（Matches ⑫ 按候选 `CardDef.Id` Ordinal 全等；确定、零 RNG）。
//     旧 ta90/ta110 调用不带该开关 ⇒ 旧闸/旧断言/旧自然认领面逐字不变。
//   · 仍需中性：includeWeapons/includeHeroParts/includeSelf/excludeNotSelf/excludeSimilarCards/excludeTargetted=0；selectFromChooseResolution=0；
//     excludeEnchantments 空；棋盘标量 playerTurn/countOptions/triggerIf/referenceValue=0；countCriteria 缺席或严格中性；maxTargets≥0；method∈{0,1,4,6,7}。
//   · 未映射/需载体 thisCard 近战攻击的数值 Option 4/5/7、未知条件 Kind≠Ok、未映射 keyword/trait/army/spellType/armyFilter、excludeEnchantments 非空 → NotMine（整卡回落旧路、零计数零 Drift）。
//   · ta90/ta110 旧适配器不在此文件；本文件只注册两个新 Shape，追加在内置与线 A/线 B 已有适配器之后。
// =====================================================================================================================
using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        /// <summary>线 B 目标适配器键：ta113 adjacentToFriendlyWarlordIfMeetsCriteria（施放方督军两翼首员原序；封闭形）。</summary>
        internal const string LineBShapeTa113AdjacentToFriendlyWarlord = "ta113_adjacent_to_friendly_warlord";
        /// <summary>线 B 目标适配器键：ta115 adjacentToEnemyWarlordIfMeetsCriteria（对方督军两翼首员原序；封闭形）。</summary>
        internal const string LineBShapeTa115AdjacentToEnemyWarlord = "ta115_adjacent_to_enemy_warlord";

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 B 适配器 5 · ta113 adjacentToFriendlyWarlordIfMeetsCriteria（Ghidra GetTargets.c:1061-1070）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineBTa113AdjacentToFriendlyWarlordAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineBTa113AdjacentToFriendlyWarlordAdapter Instance = new LineBTa113AdjacentToFriendlyWarlordAdapter();
            LineBTa113AdjacentToFriendlyWarlordAdapter() { }

            internal override string Shape { get { return LineBShapeTa113AdjacentToFriendlyWarlord; } }

            /// <summary>只认 targetsAffected==113 且过 `LineBTa113AdjacentToFriendlyWarlordWhy` 封闭形的行；其余 NotMine（why 仅诊断）。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                string cw = LineBTa113AdjacentToFriendlyWarlordWhy(c);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            // BuildRequest / Resolve / AcceptsTargetStatus：全部沿用 AtomUnitTargetAdapterBase 默认（CasterSeat=rc.Owner；ThisCard=null；ActingCard=null；
            // Chosen=rc.Chosen；CriteriaRow=行 truth targetCriteria；Role=rc.Role；CommitRandom=rc.CommitRandom → ResolveUnitTargets 相邻族 ta113；只收 Ok/Empty）。
        }

        // ════════════════════════════════════════════════════════════════════════════════════════════════
        //  线 B 适配器 6 · ta115 adjacentToEnemyWarlordIfMeetsCriteria（Ghidra GetTargets.c:1071-1080）
        // ════════════════════════════════════════════════════════════════════════════════════════════════
        internal sealed class LineBTa115AdjacentToEnemyWarlordAdapter : AtomUnitTargetAdapterBase
        {
            internal static readonly LineBTa115AdjacentToEnemyWarlordAdapter Instance = new LineBTa115AdjacentToEnemyWarlordAdapter();
            LineBTa115AdjacentToEnemyWarlordAdapter() { }

            internal override string Shape { get { return LineBShapeTa115AdjacentToEnemyWarlord; } }

            /// <summary>只认 targetsAffected==115 且过 `LineBTa115AdjacentToEnemyWarlordWhy` 封闭形的行；其余 NotMine（why 仅诊断）。</summary>
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why)
            {
                spec = null; why = null;
                var c = lg != null ? lg.targetCriteria : null;
                string cw = LineBTa115AdjacentToEnemyWarlordWhy(c);
                if (cw != null) { why = cw; return false; }
                spec = AtomRowTargetSpec.FromCriteria(Shape, AtomRowTargetSubject.Unit, c);
                return true;
            }

            // BuildRequest / Resolve / AcceptsTargetStatus：全部沿用基类默认（同 ta113 行；Resolver 以 CasterSeat 的对方督军为锚）。
        }

        /// <summary>ta113 封闭形判定（纯函数；返回 null=可交 ResolveUnitTargets，非 null=NotMine 原因）。</summary>
        internal static string LineBTa113AdjacentToFriendlyWarlordWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 113) return "targetsAffected=" + c.targetsAffected + "≠113";
            return LineBTargetIfMeetsCriteriaClosedWhy(c, true);
        }

        /// <summary>ta115 封闭形判定（纯函数；返回 null=可交 ResolveUnitTargets，非 null=NotMine 原因）。</summary>
        internal static string LineBTa115AdjacentToEnemyWarlordWhy(CardAbilitiesTruth.CriteriaDto c)
        {
            if (c == null) return "targetCriteria 缺席";
            if (c.targetsAffected != 115) return "targetsAffected=" + c.targetsAffected + "≠115";
            return LineBTargetIfMeetsCriteriaClosedWhy(c, true);
        }
    }
}
