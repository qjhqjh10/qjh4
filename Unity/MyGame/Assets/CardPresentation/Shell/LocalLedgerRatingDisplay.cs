// LocalLedgerRatingDisplay.cs — 会话453 · N-07a：资料页排名卡 / 排名页的「Global Rating」显示值
//
// 🔶 自己设计（非原版）：
//   原版 `ProfileTab` 的 `Current Rank` / `Highest Rank` 两张 `RankingDisplay` 卡，以及 `RankedTab` 排名页
//   `Top4/center/footer/MainRating/Global Rating` 那一格，显示的是**服务器下发**的玩家全局排位分
//   （PlayFab / `LeaderboardManager`）。关服后的离线版没有这条服务器数据 —— 复刻早期按用户「不编数字」口径
//   让它们显示预制体自带的空态串 `------`（资料页 `ProfileTab.Dash6` / 排名页 `RankedTab.ScoreEmpty`，两者逐字相同）。
//   会话451 已经有一份**本地离线排位账本**（`RankedData` 的 `localClassic` / `localFast`，本身也是 🔶 离线自设计数据）；
//   会话452 已在两扇模式窗的段位块（`RankedDivisionInfo.Build(preferLocalLedger:true, fastLedger)`）里把对应模式的
//   账本分填进 `Global Rating`。本类把同一份本地账本接到**与模式无关**的这两处页面（资料页两卡 + 排名页中间列）。
//
//   显示规则（🔶 我们定的，不是官方口径）：
//     · 候选 = 本地 classic（经典）账本 与 fast（小冲突）账本 里 `wins + losses > 0`（真打过计分对局）且 `rating > 0` 的那些；
//     · 取候选里 `rating` 最大的一个；**并列时取经典 classic**（读序 classic → fast，只有严格更大才替换）；
//     · 没有任何候选（干净新档 / 没有本地对局 / 账本分不为正）⇒ 返回「无值」，调用方原样保留各自的空态串，
//       一个字符都不改 —— 旧外观与旧断言（无对局时看到 `------`）保持不变。
//
//   ⛔ 只读：不读旧字段 `RankedData.Points`（那是另一份旧语义），不读服务器，不写账本 / 不改任何存档；
//   ⛔ 不碰段位名、段位大图、`Position`、封印，也不碰 `PlayerRankDisplay` 的默认传奇 7。
//   ⛔ 这些数字是本地离线账本分，不是官方线上分；日志里逐次写明取自哪本账本。
//
//   🆕 会话453 · N-07b（资料页「传奇点数」格）：原版那一格是官方传奇段位的点数（服务器数据），本地没有官方公式/来源。
//   按「缺口用本地状态补」的自设计口径，资料页把**同一份解析结果**只读映射到那一格（`ProfileTab.LegendaryPointsTextForTest`）：
//   有候选 ⇒ 显示该本地账本分（与同页 Global Rating 同一个数）；无候选 ⇒ 显示空态 `"0"`。
//   ⚠️ 这只是本地显示映射，不是官方传奇点数公式，也不代表本机段位真的到了传奇；日志 `purpose` 会写明是哪一格在取数。
using System;
using System.Globalization;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：「全局评分」的本地排位账本显示规则（文件头有完整口径）。</summary>
    public static class LocalLedgerRatingDisplay
    {
        /// <summary>口径摘要（日志 / 自检读口用）。</summary>
        public const string DesignNote =
            "🔶 自己设计（非原版）：资料页两卡 / 排名页的 Global Rating 取本地排位账本分；" +
            "候选 = wins+losses>0 且 rating>0 的 classic / fast 账本，取 rating 最高者（并列取经典）；无候选则保持原空态串；" +
            "资料页「传奇点数」格同值只读映射（有候选 = 该分，无候选 = 0），不是官方传奇点数公式/线上数据";

        /// <summary>一次解析的结果（只读快照；`HasValue=false` ⇒ 调用方用自己的空态串）。</summary>
        public struct Result
        {
            /// <summary>是否解析出一个可显示的正分。</summary>
            public bool HasValue;
            /// <summary>选中的本地账本分（>0）。</summary>
            public int Rating;
            /// <summary>来源：false = 经典 classic 账本；true = 小冲突 fast 账本。</summary>
            public bool Fast;
            /// <summary>来源账本的胜 / 负场数（只读快照，用于日志）。</summary>
            public int Wins, Losses;
            public string SourceLabel { get { return Fast ? "小冲突 fast 账本" : "经典 classic 账本"; } }
            /// <summary>要上屏的文本：有值 = 分数字符串；无值 = null（调用方保留自己的空态串）。</summary>
            public string Text { get { return HasValue ? Rating.ToString(CultureInfo.InvariantCulture) : null; } }
        }

        /// <summary>按文件头的 🔶 规则解析「全局评分」显示值（只读本地两份账本，不写任何东西）。
        /// <paramref name="caller"/> 只进日志，用来分辨是哪一扇页面在取数；
        /// <paramref name="purpose"/> 只进日志，写明是哪一格在取数（默认 `Global Rating`；资料页「传奇点数」传自己的名字，
        /// 免得日志把同一份本地账本分说成 Global Rating）。两者都不影响返回值。</summary>
        public static Result Resolve(string caller = null, string purpose = "Global Rating")
        {
            var none = new Result();
            string tag = string.IsNullOrEmpty(caller) ? "" : "[" + caller + "] ";
            string what = string.IsNullOrEmpty(purpose) ? "Global Rating" : purpose;
            try
            {
                var classic = RankedData.LocalLedgerSnapshotForTest(false);
                var fast = RankedData.LocalLedgerSnapshotForTest(true);
                bool classicOk = Eligible(classic);
                bool fastOk = Eligible(fast);

                var r = none;
                if (classicOk)
                {
                    r.HasValue = true; r.Rating = classic.rating; r.Fast = false;
                    r.Wins = classic.wins; r.Losses = classic.losses;
                }
                // 只有严格更大才替换 ⇒ 同分并列时保留先读的经典账本。
                if (fastOk && (!r.HasValue || fast.rating > r.Rating))
                {
                    r.HasValue = true; r.Rating = fast.rating; r.Fast = true;
                    r.Wins = fast.wins; r.Losses = fast.losses;
                }

                if (r.HasValue)
                {
                    string compare = classicOk && fastOk
                        ? "；两本都有对局：经典 " + classic.rating + "（" + classic.wins + " 胜 " + classic.losses + " 负） · 小冲突 "
                          + fast.rating + "（" + fast.wins + " 胜 " + fast.losses + " 负） ⇒ 取较高者"
                          + (classic.rating == fast.rating ? "（并列取经典）" : "")
                        : "";
                    Debug.Log("[LocalLedgerRatingDisplay] " + tag + "🔶 自己设计（非原版）：" + what + " 显示本地排位账本分 "
                              + r.Rating + " ← " + r.SourceLabel + "（" + r.Wins + " 胜 " + r.Losses + " 负）" + compare
                              + "。⚠️ 本地离线自设计数据，非官方线上分/非官方传奇点数；只读显示，不写账本、不改段位。");
                }
                else
                {
                    Debug.Log("[LocalLedgerRatingDisplay] " + tag + "🔶 本地排位账本没有可用的正分对局（经典 rating=" + SafeRating(classic)
                              + " wins=" + SafeWins(classic) + " losses=" + SafeLosses(classic) + " · 小冲突 rating=" + SafeRating(fast)
                              + " wins=" + SafeWins(fast) + " losses=" + SafeLosses(fast)
                              + "）⇒ " + what + " 用空态值（不编分数）。");
                }
                return r;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LocalLedgerRatingDisplay] " + tag + "读本地排位账本失败：" + e.GetType().Name + "：" + e.Message
                                 + " ⇒ " + what + " 用空态值（不影响段位等其他显示）");
                return none;
            }
        }

        /// <summary>有正分 ⇒ 分数字符串；否则原样返回 <paramref name="empty"/>（调用方自己的空态串，如 `Dash6` / `ScoreEmpty`）。</summary>
        public static string TextOr(string empty, string caller = null)
        {
            var r = Resolve(caller);
            return r.HasValue ? r.Text : empty;
        }

        /// <summary>候选条件（🔶 规则）：真打过（wins+losses&gt;0）且当前分 &gt; 0。</summary>
        static bool Eligible(LocalRankedState s)
        {
            return s != null && (s.wins + s.losses) > 0 && s.rating > 0;
        }

        static int SafeRating(LocalRankedState s) { return s == null ? 0 : s.rating; }
        static int SafeWins(LocalRankedState s) { return s == null ? 0 : s.wins; }
        static int SafeLosses(LocalRankedState s) { return s == null ? 0 : s.losses; }
    }
}
