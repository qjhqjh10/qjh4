// BattleLogRankBadge.cs — 对局历史行 `Score Icon (1)`（原版字段 `armyImage`）的**可见性规则**
// （SHELL-D4-013 ① · 会话446）。
//
// ============================ 原版真值 ============================
// 原版 `BattleLogPlayerDisplay.Initialize`（d:/2/tools/decomp_full/BattleLogPlayerDisplay__Initialize.c，
// Ghidra 原始 C 第 95–205 行；ILSpy 版同法但泛型类型检查被 Cpp2IL 搅乱，以 Ghidra 为准）：
//   · 初值 `flag2 = false`；结尾 `armyImage.gameObject.SetActive(flag2)`（:186 `SetActive(lVar9,uVar8)`，
//     uVar8=1 只在成功取到阵营图标那一支写入，其余 0）。
//   · 进入「置 true」那一支要同时过：
//       ① 有 `rankedEvent = IRankedEvent.GetRankedEventBySeason(MatchSeason, Classic)`；
//       ② `rankedDivision = rankedEvent.GetDivisionByPoints(currentRating)`（:120-123）非 null；
//       ③ 类型检查：`rankedDivision is RankedDivisionV2`（:127-131）**且不是** `RankedDivisionV3`
//          （:137-147 `bVar3` 命中 V3 ⇒ `plVar14 != null` ⇒ 跳去隐藏）；
//       ④ `currentRating >= 2500 || ((RankedDivisionV2)rankedDivision).IsLegendary`（+0x58；:125-146；
//          ≥2500 时短路径不读 IsLegendary，但仍要过 ③ 的 V2/非V3 类型检查）；
//       ⑤ `heroCard = PlayerDataManager.GetHeroCard(data.Hero)` 的 `op_Implicit(heroCard)` 为真（:157-159）。
//          然后才 `armyImage.sprite = ArmyIcons.GetArmyIcon(cardArmy)` + `flag2 = true`（:163-172）。
//   · 同一 `flag2` 还控制 `ratingImage` 是否换 LiveOps 的 RankingIcon（:188-208）；不满足时
//     `ratingImage` 仍保留出厂 sprite `40k_UI_icon_ranked_Skirmish` 且**始终显示**（从不 SetActive(false)）。
//   · `currentRating = Math.Max(1, Math.Max(data.EventXp, data.RankedRating))`（:71-78）。
// 取证交叉：`取证/会话440/D4_p2/原版P2静态取证.md` §C.3.4 #6–#7、§C.4 C10；原版实拍 orig/12、refs/05
// （练习 / 铁 I）每边只有一枚金色 rank 图标，没有蓝/红阵营小徽。
//
// ============================ 复刻侧的数据边界 ============================
// 本工程的对局记录是**本地记录**（`BattleLogData.Match`，原版那格在服务器）。🆕 会话451 起真实单机新记录已由
// `BattleLogScore.BuildMatch` 落 `Season` 与 `ownGlobalRating/enemyGlobalRating` 等数值输入（🔶 本地离线排位账本，原版数值分支的 Score 串）；
// 但本机**没有**原版的排位事件对象 / `RankedDivisionV2/V3` 段位视图（本地数值分支 = 原版 `division == null` 那一支）。
// ⇒ 生产记录**无法证明**原版 ②③④ 任一前置成立 ⇒ 一律按原版的落空分支处理：`Score Icon (1)` **隐藏**（原版数值分支同样不置 flag2）。
//    ⛔ 不再把 prefab 出厂图（Sororitas）或按督军名反解的阵营图无条件画上屏（实拍多出的蓝/红小徽）。
// 记录模型（`BattleLogData.Match` 的 partial 另一半，见本文件下方）留一格**快照**：
//    `OwnModernRankArmyGlyph / EnemyModernRankArmyGlyph` = 写记录时按上面的原版规则算出的 `flag2`
//    （`ArmyGlyphEligible(...) == true` 且该督军卡已解析）。真实记录不写（`BattleLogScore` 不置）⇒ false（旧档/录像兜底行同）。
//    将来若接入真实排位事件数据，只要在写记录时按原版输入调用 `ArmyGlyphEligible` 填这格即可；
//    自检用合成夹具把它置 true 来验正控（有资格 + 卡可解析 → 才画真实阵营图标）。
//  ⚠️ 这不是把分支删掉：规则（纯函数）与正控渲染都在；缺的只是本地没有的排位远端输入，如实留账。
using System;

namespace CardPresentation
{
    public static partial class BattleLogData
    {
        /// <summary>原版 `rankedDivision` 的运行时形状（Ghidra 类型检查的可观察结果）。
        /// `Legacy` = 旧制段位（不是 V2）；`V2Only` = V2 且不是 V3；`V3` = 命中 RankedDivisionV3 检查。</summary>
        public enum RankDivisionShape
        {
            None = 0,     // 没有排位事件 / GetDivisionByPoints 返回 null
            Legacy = 1,   // 旧制 / 非 V2
            V2Only = 2,   // RankedDivisionV2 且非 V3
            V3 = 3,       // 命中原版对 RankedDivisionV3 的类型检查（:137-147 会被挡下）
        }

        public partial class Match
        {
            /// <summary>原版 `BattleLogPlayerDisplay.Initialize` 的 `flag2`（我方 `armyImage` 是否显示）。
            /// 只有写记录时按原版规则确认成立才置 true；本地无排位事件输入 ⇒ 真实记录恒 false。
            /// 旧 JSON 没有这两格 ⇒ 反序列化默认 false。**不要**为「好看」手工置 true。</summary>
            public bool OwnModernRankArmyGlyph, EnemyModernRankArmyGlyph;
        }

        /// <summary>
        /// 原版 `flag2` 的纯规则（Ghidra `BattleLogPlayerDisplay__Initialize.c` :121-172）。
        /// 返回 true **仅当**：有段位对象、形状是 V2 且不是 V3、`currentRating ≥ 2500` 或该段位 `IsLegendary`、
        /// 且本方督军卡已解析（`heroCardResolved`）。
        /// <para>`currentRating` 由调用方按原版先算好：`max(1, max(EventXp, RankedRating))`。</para>
        /// </summary>
        public static bool ArmyGlyphEligible(RankDivisionShape shape, bool isLegendary, int currentRating, bool heroCardResolved)
        {
            if (!heroCardResolved) return false;
            if (shape != RankDivisionShape.V2Only) return false;
            return currentRating >= 2500 || isLegendary;
        }
    }
}
