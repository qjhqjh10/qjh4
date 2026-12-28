// BattleLogScore.cs — 战斗记录每行 `Score` 的**本地生产口径**（会话451 · 账 SHELL-D4-013②）。纯函数 + Match 组装；无 Unity 场景状态。
//
// ============================ 这是什么 ============================
// 原版 `Score` 不是存档字段，是 `BattleLogPlayerDisplay.Initialize`（Ghidra `d:/2/tools/decomp_full/BattleLogPlayerDisplay__Initialize.c`）
// 每帧按 `BattleLogPlayerData` 的四个量算出来的 `playerXp.text`：
//     EventXp(+0x38) ← 我方 `ownTotalExp` / 敌方 `enemyTotalExp`
//     XPChange(+0x3C) ← 我方 `ownExp` / 敌方 `enemyExp`
//     RankedRating(+0x40) ← 我方 `ownGlobalRating` / 敌方 `enemyGlobalRating`
//   currentRating = max(1, max(EventXp, RankedRating))
//   division = 排位事件.GetDivisionByPoints(currentRating)（原版离线由 LiveOps 事件对象给出；复刻本机没有那一套 ⇒ division = null）
//   数值分支（division==null 或不是 V2 族；或传奇且 V3+ZeroBasedRank，或传奇非 zero-based）：
//       String.Format("{0} ({1:+#;-#;0})", currentRating, XPChange)        ← InvariantCulture
//       ⚠️ 零值走第三段 `0` ⇒ **不带符号**（.NET 实测 `987 (0)` / `1 (0)` / `10 (0)`）；只有正数带 `+`、负数带 `-`。
//   名称分支（division 是 V2/V3 且「currentRating<2500 且 division 非传奇」）：DivisionLabel + " " + RankLabel（如 `Iron I` / `铁 I`）
//   ⇒ 原版永远非空；复刻旧码在 `BattleDriver.RecordBattleLog` 写死 `OwnScore = "", EnemyScore = ""` 是**复刻自己的缺口**。
//
// ============================ 本地生产数值怎么来（方案 B-可见 · 用户 2026-12-27 拍板） ============================
//   · 格式化 = 原版直译（上面全部分支都在本文件；生产本地无 division ⇒ 只走数值分支）。
//   · 数值输入 = 🔶 自己设计（非原版）：服务器相关，照原版假服务器 WfOfflineProbe/Server/Ranked.cs 与 server.py 的排位设计移植到本机单机结算；
//     K=32 / bot 哈希分 / 0–120 标尺 / 反暂停 均为离线自设计，不是官方数值。算法本体在 `Shell/LocalRankedLedger.cs`，
//     状态持久化在 `RankedData` 的 `localClassic / localFast`。⛔ 不读旧 `RankedData.Points/_season/_lossStreak` 当输入或初值，⛔ 不读写 `PlayerRankDisplay`。
//
//   | 场景                                              | 账本            | 我方 (exp,total,rating) | 敌方 (exp,total,rating) | MatchType | 落盘文本（例）                  |
//   |---------------------------------------------------|-----------------|-------------------------|-------------------------|-----------|---------------------------------|
//   | Classic 单人 bot，IsRanked=true，非平局            | classic 更新    | (delta, 0, new)         | (0, 0, opp)             | 10        | `1 (+1)` / `1 (0)`（首胜）     |
//   | Classic 单人 bot，IsRanked=false，非平局           | 不动（只读 old）| (0, 0, old)             | (0, 0, old)             | 170       | old=0 → `1 (0)`；old=13 → `13 (0)` |
//   | Classic 平局（无论开关）                           | 不调            | (0, 0, 0)               | (0, 0, 0)               | 10 / 170  | `1 (0)` / `1 (0)`             |
//   | 小冲突 Skirmish 单人 bot，非平局                   | fast 更新       | (delta, 0, new)         | (0, 0, opp)             | 210       | `1 (+1)` / `1 (0)`（首胜）     |
//   | 小冲突平局                                         | 不调            | (0, 0, 0)               | (0, 0, 0)               | 210       | `1 (0)` / `1 (0)`             |
//   | 练习 OfflinePractice / OwnDeckTraining（含卡组详情练习） | 不动       | (0, 0, 0)               | (0, 0, 0)               | 90        | `1 (0)` / `1 (0)`             |
//   | 教程 / 选秀 / 其它                                 | 不动            | (0, 0, 0)               | (0, 0, 0)               | 0         | `1 (0)` / `1 (0)`             |
//   | 联机 `_net != null`（新记录）                      | 不动            | 文本保持 `""`；8 个 int 全 0                      | 0         | `""` / `""`（本机不是服务器权威） |
//   | 回放 `_replaySession`                              | 不动            | 既有行为：不落新行；若被调用也按 `""`/0 防御（不改账本） | 0    | `""` / `""`                     |
//   | 旧档已有行 / 录像兜底 `FallbackRows`               | 不改写 / 不追溯；兜底行保持空串                   | —         | 保持 `""`                          |
//
//   · `OwnExp = 本局 delta`（B-可见；假服务器原填 0，这是唯一一处「明知假服务器填 0 而填实际值」的 🔶 本地映射）。
//   · `EnemyExp / OwnTotalExp / EnemyTotalExp` 恒 0（不复用 Collector XP，不伪造对手增减）——与假服务器同口径。
//   · `OwnGlobalRating = new`（计分）/ `old`（Classic 非排位）/ 0（其余）；`EnemyGlobalRating = opp`（opp：非传奇 = old；传奇 = bot 名哈希 🔶）。
//   · `Season` = 相关本地账本的 season（新账本从 1 起；⛔ 不取旧残留 `_season`）；联机行为 0。`MatchType` 照假服务器分支映射，不直接用 `Ctx.MatchType`。
//   · 平局/练习/非排位写成「零值 / 回显 old」是照假服务器现状的怪处（已有 rating 的玩家练习行仍回落 `1 (0)`）——拍板 D4 明示保留。
//   · 旧版 `BattleLogData.Match` 的 `OwnScore/EnemyScore` 存**写入时**格式化好的快照串（历史行不随当前分回溯）；新 int 字段是数值留证。
//   · 小冲突 bot 判定：复刻本机单机对手恒为 AI（`_net == null`；`BattleDriver.OpponentIsAi` / `Ctx.BotSeat>=0`）⇒ 210。假服务器的 200 支不入本地记录。
using System;
using System.Globalization;
using RuleEngine;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>本地离线排位账本的种类（决定 `RankedData.SettleLocalLedger(fast:…)` 读哪一份）。</summary>
    public enum LedgerKind { None = 0, Classic = 1, Fast = 2 }

    /// <summary>原版 `BattleLogPlayerDisplay.Initialize` 里 `rankedDivision` 的**纯数据视图**（原版是 `RankedDivisionV2/V3` 对象）。
    /// `Present=false` = `division == null`（本地生产恒此）。名称分支的两个标签由调用方按当前语档给（原版是已本地化的 `LocalizedString`）。</summary>
    public struct DivisionView
    {
        public bool Present;
        public BattleLogData.RankDivisionShape Shape;
        public bool IsLegendary;
        public string DivisionLabel;
        public string RankLabel;
    }

    /// <summary>`BattleDriver.RecordBattleLog` 交给本类的原始输入（全是结算时既有的值，⛔ 不另算一份）。</summary>
    public struct RecordInput
    {
        public BattleLogData.Outcome Outcome;
        public string OwnHeroName, EnemyHeroName, OwnName, EnemyName;
        public int OwnSkulls, EnemySkulls;
        public GameMode Mode;
        /// <summary>我方督军卡的原始 id（`PlayerState.Warlord.Card.Id`，如 `"UM46"`）——只给传奇护盾/byArmy 认阵营前缀用。</summary>
        public string OwnHeroRawId;
        /// <summary>`_net != null`：联机局（本机不结算，Score 保持空串、数值全 0）。</summary>
        public bool Online;
        /// <summary>`_replaySession`：回放（既有行为不落新行；这里只作防御）。</summary>
        public bool Replay;
        /// <summary>`RankedData.IsRanked`（经典排位窗的排名开关；只对 Classic 生效）。</summary>
        public bool ClassicRanked;
    }

    /// <summary>一局的分数结算结果（数值输入 + 两个快照串 + 取证用账本输出）。</summary>
    public sealed class ScoreNumbers
    {
        public int OwnExp, EnemyExp, OwnTotalExp, EnemyTotalExp, OwnGlobalRating, EnemyGlobalRating, Season, MatchType;
        public string OwnScore = "", EnemyScore = "";
        /// <summary>本局读了/写了哪份账本（`None` = 没碰）。</summary>
        public LedgerKind Ledger;
        /// <summary>账本是否被本局改写（= 计分且非平局且离线）。</summary>
        public bool Scored;
        /// <summary>是否向账本要了结果（`Classic`/`Fast`；含非排位回显）。</summary>
        public bool HasLedger;
        public int Old, Delta, New, Opp, Streak;
        /// <summary>取证原因码：online / replay / practice / classic-ranked / classic-unranked / classic-ranked-draw / classic-unranked-draw / skirmish-bot / skirmish-draw / unsupported-mode。</summary>
        public string Reason = "";
    }

    /// <summary>战斗记录 `Score` 的纯口径（原版格式化直译 + 本地生产数值）。</summary>
    public static class BattleLogScore
    {
        // ---- MatchType（照假服务器分支映射；⛔ 不是 `RuleEngine.MatchTypes.For(PlayMode)`，也不直接用 `Ctx.MatchType`） ----
        /// <summary>其它/未知（教程/选秀等假服务器不写日志的分支；联机本地行也记 0）。</summary>
        public const int MatchTypeOther = 0;
        /// <summary>经典计分（原版 `MatchType.Ranked`；假服务器 1089/1105 且 isRanked ⇒ 10）。</summary>
        public const int MatchTypeClassicRanked = 10;
        /// <summary>练习（假服务器 `onPracticeMatchFinished` ⇒ 90；`OfflinePractice` 与 `OwnDeckTraining` 都算）。</summary>
        public const int MatchTypePractice = 90;
        /// <summary>经典不计分（原版 `MatchType.Unranked`；假服务器 1089/1105 且 !isRanked ⇒ 170）。</summary>
        public const int MatchTypeClassicUnranked = 170;
        /// <summary>假服务器 `OnFastModeMatchFinished` 对手 id 非 AI ⇒ 200。复刻单机对手恒 AI ⇒ 本地行不产生；联机行留空。</summary>
        public const int MatchTypeSkirmishNonBot = 200;
        /// <summary>小冲突人机（假服务器 `OnFastModeMatchFinished` 且 opponentID 大写 == "AI" ⇒ 210）。</summary>
        public const int MatchTypeSkirmishBot = 210;
        /// <summary>假服务器离线 bot 的对手 id（`MatchData.SetBotOpponent` 那一路的 `opponentID`；只作传奇名哈希的空名兜底）。</summary>
        public const string LocalBotOpponentId = "AI";

        // ---- 原版 `BattleLogPlayerDisplay.Initialize` 硬编码的两个阈值（Ghidra .c:125-186 / :209-268） ----
        /// <summary>原版 `currentRating >= 2500`（`0x9c4`）直接按传奇/数值分支处理。</summary>
        public const int OriginalLegendaryThreshold = 2500;
        /// <summary>原版 V3 + ZeroBasedRank 时显示 `currentRating - 2500`。</summary>
        public const int OriginalZeroBasedOffset = 2500;

        /// <summary>原版 `FeatureConfig.Check("ZeroBasedRank")` 的本地替身：原版离线被 `RankedModeProbe` 后置为 false（模板也没有这个 key）。
        /// 生产恒 false；只有自检临时置 true 验直译分支。⛔ 不是我们的产品开关。</summary>
        public static bool ZeroBasedRank = false;

        // ============================================================ 原版格式化（直译）
        /// <summary>原版数值分支：`"{currentRating} ({XPChange:+#;-#;0})"`，InvariantCulture（千分位不分组）。
        /// <para>三段自定义格式逐段照原版字面量：正段 `+#`（如 `+1` / `+12`）、负段 `-#`（如 `-1` / `-12`）、**零段 `0`**。
        /// ⚠️ .NET 自定义数值格式里 **0 走第三段** ⇒ 零变化**不带符号**：`String.Format("{0} ({1:+#;-#;0})", 987, 0)` 实得 `987 (0)`；
        /// 本地同理 `1 (0)` / `10 (0)` / `13 (0)` / `120 (0)` / `987 (0)`。只有 `XPChange > 0` 才带 `+`、`< 0` 才带 `-`。
        /// （会话451 主对话裁定：以原版字面量 + .NET 实测为准，严格照原版，不做零值 `+0` 的改写。）</para></summary>
        public static string FormatNumeric(int currentRating, int xpChange)
        {
            return currentRating.ToString(CultureInfo.InvariantCulture)
                 + " (" + xpChange.ToString("+#;-#;0", CultureInfo.InvariantCulture) + ")";
        }

        /// <summary>原版 `BattleLogPlayerDisplay.Initialize` 最终文本的完整直译（Ghidra `.c:72-79, 100-124, 125-186, 209-268`）。
        /// <paramref name="eventXp"/> = `data.EventXp`（总经验）、<paramref name="rankedRating"/> = `data.RankedRating`、<paramref name="xpChange"/> = `data.XPChange`。
        /// 三者是**这一侧自己的**三元组（我方取 own*，敌方取 enemy*，⛔ 不镜像）。</summary>
        public static string FormatScore(int eventXp, int rankedRating, int xpChange, DivisionView division)
        {
            int currentRating = Math.Max(1, Math.Max(eventXp, rankedRating));
            bool v2Family = division.Present
                         && (division.Shape == BattleLogData.RankDivisionShape.V2Only || division.Shape == BattleLogData.RankDivisionShape.V3);
            if (!v2Family) return FormatNumeric(currentRating, xpChange);          // division == null / 非 V2 族 ⇒ 数值
            bool legendaryBranch = currentRating >= OriginalLegendaryThreshold || division.IsLegendary;
            if (legendaryBranch)
            {
                if (division.Shape == BattleLogData.RankDivisionShape.V3 && ZeroBasedRank)
                    return FormatNumeric(currentRating - OriginalZeroBasedOffset, xpChange);
                return FormatNumeric(currentRating, xpChange);
            }
            // 名称分支：两段已本地化的标签，一个空格相连（原版 `$"{DivisionLabel} {RankLabel}"`；实拍 `铁 I` / `Iron I`）。
            return (division.DivisionLabel ?? "") + " " + (division.RankLabel ?? "");
        }

        /// <summary>我方一格：`OwnTotalExp`→EventXp · `OwnGlobalRating`→RankedRating · `OwnExp`→XPChange。</summary>
        public static string FormatOwn(int ownExp, int ownTotalExp, int ownGlobalRating, DivisionView division)
        {
            return FormatScore(ownTotalExp, ownGlobalRating, ownExp, division);
        }

        /// <summary>敌方一格：`EnemyTotalExp`→EventXp · `EnemyGlobalRating`→RankedRating · `EnemyExp`→XPChange。自成三元组，不读我方字段。</summary>
        public static string FormatEnemy(int enemyExp, int enemyTotalExp, int enemyGlobalRating, DivisionView division)
        {
            return FormatScore(enemyTotalExp, enemyGlobalRating, enemyExp, division);
        }

        /// <summary>构造一个段位视图（原版 `division != null`）。`shape==None` ⇒ `Present=false`。</summary>
        public static DivisionView MakeDivisionView(BattleLogData.RankDivisionShape shape, bool isLegendary, string divisionLabel, string rankLabel)
        {
            var v = new DivisionView();
            if (shape == BattleLogData.RankDivisionShape.None) return v;
            v.Present = true;
            v.Shape = shape;
            v.IsLegendary = isLegendary;
            v.DivisionLabel = divisionLabel;
            v.RankLabel = rankLabel;
            return v;
        }

        /// <summary>从 `RankedData.DivisionOf` 的本地段位结果 + 形状造视图（标签走当前语档的官方 13 语言表 `Loc.T`）。
        /// 生产**不调用**（本地无排位事件对象）；供将来接真段位数据或自检名称分支用。</summary>
        public static DivisionView ViewFromRankedDivision(RankedDivision division, BattleLogData.RankDivisionShape shape)
        {
            if (!division.Known || shape == BattleLogData.RankDivisionShape.None) return new DivisionView();
            return MakeDivisionView(shape, division.IsLegendary,
                                    Loc.T(division.DivisionLabelKey), Loc.T(division.RankLabelKey));
        }

        // ============================================================ 本地生产数值（🔶 自设计 · 见文件头）
        /// <summary>算一局的数值输入 + 两个快照串；计分时**就地结算并落盘**对应本地账本（经 `RankedData.SettleLocalLedger`）。</summary>
        public static ScoreNumbers Compute(RecordInput inp)
        {
            var n = new ScoreNumbers();
            if (inp.Online) { n.Reason = "online"; return n; }        // 联机：空串 + 8 个 int 全 0；不碰账本
            if (inp.Replay) { n.Reason = "replay"; return n; }        // 防御：回放既有行为不落新行；即便被调也不计分

            switch (inp.Mode)
            {
                case GameMode.OfflinePractice:
                case GameMode.OwnDeckTraining:
                    n.MatchType = MatchTypePractice;
                    n.Season = RankedData.LocalLedgerSeason(false);
                    n.Reason = "practice";
                    break;

                case GameMode.Classic:
                {
                    n.MatchType = inp.ClassicRanked ? MatchTypeClassicRanked : MatchTypeClassicUnranked;
                    if (inp.Outcome == BattleLogData.Outcome.Draw)
                    {
                        // 平局：不调账本（连胜不断、分不动），写零输入（假服务器 ranked=None ⇒ 两个 rating 都是 0）。
                        n.Season = RankedData.LocalLedgerSeason(false);
                        n.Reason = inp.ClassicRanked ? "classic-ranked-draw" : "classic-unranked-draw";
                        break;
                    }
                    // 排位 → 更新 classic；非排位 → 传 isRanked=false（只回显 old，不改任何字段）。
                    var res = RankedData.SettleLocalLedger(false, inp.Outcome, inp.ClassicRanked,
                                                            inp.OwnHeroRawId, inp.EnemyName, LocalBotOpponentId);
                    FillFromLedger(n, res, LedgerKind.Classic);
                    if (inp.ClassicRanked)
                    {
                        // 我方 XPChange = 本局实际 delta（🔶 B-可见）；new = 结算后分；敌方 opp。
                        n.OwnExp = res.Delta;
                        n.OwnGlobalRating = res.New;
                        n.EnemyGlobalRating = res.Opp;
                        n.Reason = "classic-ranked";
                    }
                    else
                    {
                        // 非排位：我方 (0,0,old)、敌方 (0,0,old)；old<1 时格式化自然得 `1 (0)`。
                        n.OwnGlobalRating = res.Old;
                        n.EnemyGlobalRating = res.Opp;
                        n.Reason = "classic-unranked";
                    }
                    break;
                }

                case GameMode.Skirmish:
                {
                    // 复刻单机小冲突的对手恒为 AI（本机 `_net == null`）⇒ 假服务器 `opponentID=="AI"` 那一支 = 210。
                    n.MatchType = MatchTypeSkirmishBot;
                    if (inp.Outcome == BattleLogData.Outcome.Draw)
                    {
                        n.Season = RankedData.LocalLedgerSeason(true);
                        n.Reason = "skirmish-draw";
                        break;
                    }
                    // 小冲突单机 bot 局默认计入独立的 fast 账本（假服务器 FastRanked 未知/默认按排位）。
                    var res = RankedData.SettleLocalLedger(true, inp.Outcome, true,
                                                            inp.OwnHeroRawId, inp.EnemyName, LocalBotOpponentId);
                    FillFromLedger(n, res, LedgerKind.Fast);
                    n.OwnExp = res.Delta;
                    n.OwnGlobalRating = res.New;
                    n.EnemyGlobalRating = res.Opp;
                    n.Reason = "skirmish-bot";
                    break;
                }

                default:
                    // 教程 / 选秀 ClosedDeck / 回放模式枚举 / 其它：两边零输入，MatchType 0（未知），不碰账本。
                    n.MatchType = MatchTypeOther;
                    n.Season = RankedData.LocalLedgerSeason(false);
                    n.Reason = "unsupported-mode";
                    break;
            }

            // 原版数值分支（本地无 division 对象 ⇒ division = null）。己方/敌方各取自己的三元组。
            var noDivision = new DivisionView();
            n.OwnScore = FormatOwn(n.OwnExp, n.OwnTotalExp, n.OwnGlobalRating, noDivision);
            n.EnemyScore = FormatEnemy(n.EnemyExp, n.EnemyTotalExp, n.EnemyGlobalRating, noDivision);
            return n;
        }

        static void FillFromLedger(ScoreNumbers n, LocalRankedResult res, LedgerKind kind)
        {
            n.Ledger = kind;
            n.HasLedger = true;
            n.Scored = res.Changed;
            n.Old = res.Old; n.Delta = res.Delta; n.New = res.New; n.Opp = res.Opp; n.Streak = res.Streak;
            n.Season = res.Season;
        }

        // ============================================================ 旧 `RankedData` 排位闸（🆕 会话463 · BG-05）
        // 这是**旧字段**（`RankedData` 的 `points / isRanked / lossStreak / season / savedTier`）的准入判据，与上面新 Score 的
        // `Compute` / `LocalRankedLedger` **完全无关**：⛔ 不读旧字段、不改新账本输出、不动任何数值/公式。
        // 真源（原版假服务器两份逐字同口径的实现）：
        //   · `E:/warpforge/05_工具/server/server.py:8041-8071` 与 `WfOfflineProbe/Server/InjectionPipeline.cs:1334-1358`：
        //     排位结算只挂在 `OnRankedV2MatchFinished` / `OnRankedV3MatchFinished`（经典 → `state.ranked`）与
        //     `OnFastModeMatchFinished`（小冲突 → 独立的 `state.ranked_fast`）三支上；
        //     `onPracticeMatchFinished(520)` / 教程 / 选秀等根本不在排位分支里。
        //   · 平局：三分支都先 `if (... && draw) log(...)`，随后只在 `!draw` 时调用 `_ranked_apply_result` / `Ranked.ApplyResult`
        //     ⇒ 平局对哪本账都不落一笔（旧 `ApplyMatchResult` 自己会把平局算 +1 连败，所以**闸必须挡在调用前**）。
        //   · 经典非排位（`isRanked=false`）：`_ranked_apply_result` 入口 `if not is_ranked:` 只回显旧分（`server.py:7839-7842`；
        //     `Ranked.cs:307-312` 同）⇒ rating / streak / 战绩统统不动。
        //   · 小冲突：假服务器写的是**另一本** `ranked_fast`（`server.py:7835` 的 `r = self.state.ranked_fast if fast else self.state.ranked`；
        //     本地对应的新账本就是 `LocalRankedLedger` 的 `_localFast`，由 `Compute` 的 `case GameMode.Skirmish` 结算）。
        //     旧 `RankedData` 的旧字段只对应经典 `state.ranked` ⇒ 小冲突**不该**碰它（更不该因全局 `IsRanked` 开着而碰）。
        //   · 联机：分数由服务端权威，本机不结算（驱动原有 `_net == null` 闸）；回放不是真打（驱动原有 `_replaySession` 闸）。
        //   · `RankedData.cs` 的注释说平局 +1 是原版客户端 `RankedV3Event.OnMatchFinished` 的本地半边；这里照的是**假服务器**
        //     收局口径（会话451 报告 §四点名「与假服务器平局跳过不同」）。旧 `ApplyMatchResult` 本体语义**原样保留**，只在闸后调用。

        /// <summary>🆕 会话463（BG-05）：本局是否允许调用旧 `RankedData.ApplyMatchResult`（只读纯函数；无场景/存档副作用）。
        /// <para>允许 ⇔ `mode == Classic` ∧ `!online` ∧ `!replay` ∧ `classicRanked`（全局 `RankedData.IsRanked`）∧
        /// 结果是非平局（`Victory` / `Defeat`）。其余十四档 `GameMode`（小冲突 / 两种练习 / 教程 / 选秀 ClosedDeck /
        /// 回放 / 其它）一律不允许 —— 不再只看全局 `IsRanked`。</para>
        /// <para><paramref name="classicRanked"/> 在驱动里传的就是 `RankedData.IsRanked`；独立成参数是为了可测且不让本纯函数读存档。</para></summary>
        public static bool LegacyRankedGate(GameMode mode, bool online, bool replay, bool classicRanked, BattleLogData.Outcome outcome)
        {
            if (online || replay) return false;
            if (mode != GameMode.Classic) return false;
            if (!classicRanked) return false;
            if (outcome != BattleLogData.Outcome.Victory && outcome != BattleLogData.Outcome.Defeat) return false;
            return true;
        }

        /// <summary>🆕 会话463（BG-05）：旧排位闸的**唯一执行口**（生产调用点 = `BattleDriver.ShowEndPanelAndFreezeInput` 的收局段）。
        /// 先过 <see cref="LegacyRankedGate"/>；过了才原样调用 <see cref="RankedData.ApplyMatchResult"/>（公式/落盘均未改）。
        /// 没过 ⇒ 返回 <c>false</c>、<paramref name="score"/> 为 default、旧字段与新账本都不被读写。
        /// ⚠️ 本方法**不碰** `localClassic / localFast`，也不改 `Compute` 的新 Score 逐分输出。</summary>
        public static bool TrySettleLegacyRanked(GameMode mode, bool online, bool replay, bool classicRanked,
                                                 BattleLogData.Outcome outcome, out RankedMatchScore score)
        {
            score = new RankedMatchScore();
            if (!LegacyRankedGate(mode, online, replay, classicRanked, outcome)) return false;
            score = RankedData.ApplyMatchResult(outcome);
            return true;
        }

        /// <summary>组装一条 `BattleLogData.Match`（`BattleDriver.RecordBattleLog` 与自检口共用；唯一写 Score/新 int 字段的地方）。</summary>
        public static BattleLogData.Match BuildMatch(RecordInput inp)
        {
            var n = Compute(inp);
            var m = new BattleLogData.Match
            {
                Result = inp.Outcome,
                OwnHeroName = inp.OwnHeroName ?? "",
                EnemyHeroName = inp.EnemyHeroName ?? "",
                OwnName = inp.OwnName ?? "",
                EnemyName = inp.EnemyName ?? "",
                PlayerClan = "",
                EnemyClan = "",
                OwnSkulls = inp.OwnSkulls,
                EnemySkulls = inp.EnemySkulls,
                OwnScore = n.OwnScore ?? "",
                EnemyScore = n.EnemyScore ?? "",
                // 模式那行仍是 `PlayModeNames.Name(Ctx.PlayMode)`（原口径不变；不是原版本地化模式文案）。
                Mode = PlayModeNames.Name(inp.Mode),
                Pinned = false,
                RecordingIndex = -1,
                // ---- 会话451：Score 的数值输入（原版 BattleLogMatch 的 ownExp/enemyExp/ownTotalExp/enemyTotalExp/
                //      ownGlobalRating/enemyGlobalRating/season/matchType）× 本地口径。旧 JSON 缺这些键 ⇒ JsonUtility 默认 0。
                OwnExp = n.OwnExp,
                EnemyExp = n.EnemyExp,
                OwnTotalExp = n.OwnTotalExp,
                EnemyTotalExp = n.EnemyTotalExp,
                OwnGlobalRating = n.OwnGlobalRating,
                EnemyGlobalRating = n.EnemyGlobalRating,
                Season = n.Season,
                MatchType = n.MatchType,
            };
            Debug.Log("[BattleLog] Score own=`" + m.OwnScore + "` enemy=`" + m.EnemyScore + "`"
                    + " · own{exp=" + n.OwnExp + ",total=" + n.OwnTotalExp + ",rating=" + n.OwnGlobalRating + "}"
                    + " enemy{exp=" + n.EnemyExp + ",total=" + n.EnemyTotalExp + ",rating=" + n.EnemyGlobalRating + "}"
                    + " · mode=" + m.Mode + " outcome=" + inp.Outcome + " matchType=" + n.MatchType + " season=" + n.Season
                    + " ledger=" + n.Ledger.ToString().ToLowerInvariant() + " scored=" + (n.Scored ? "true" : "false")
                    + " reason=" + n.Reason
                    + (n.HasLedger ? " | old=" + n.Old + " delta=" + n.Delta + " new=" + n.New + " opp=" + n.Opp + " streak=" + n.Streak : ""));
            return m;
        }
    }
}
