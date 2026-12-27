// LeaderboardLocalSimulation.cs — 会话452 施工子代理：排行榜的**本地离线模拟数据源**
//
// 🔶 自己设计（非原版）：原版 `LeaderboardWindow` 的行来自服务器 `LeaderboardManager` / 各 `RankingDataProvider`
//    （官方线上榜，已关服；本机没有任何缓存）。用户 2026-12-27 口径：本地离线版可做的用内嵌数据/本地模拟补上。
//   本文件就是那份**离线对手榜**：名字/公会/头像/分数全部是本地内嵌的自设计样本，**不是官方玩家/官方分数**；
//   只有 `IsSelf` 那一行来自本机真实可算的数据：
//     · 分数 = `RankedData.LocalLedgerRating(fast)`（会话451 的本地排位账本：经典用 classic、小冲突用 fast；干净新档=0）；
//     · 名字 = `ProfileData.PlayerName`（`LeaderboardRow.EffectiveName` 也会对 IsSelf 取本机玩家名）；
//     · 头像 = `ProfileData.AvatarArt`；不编「所属联盟」（本机无联盟档 ⇒ Guild 留空，原版空串整格关掉）。
//   赛季：`showCurrent=false`（上一赛季）时离线对手的分数按确定性公式换一张表；本机自己那份账本**没有历史赛季档**
//   （`LocalRankedLedger` 只存当前季）⇒ 上一赛季里的自己行同样是当前本地分（如实近似，不是伪造历史）。
//   阵营筛选：`selectedArmy` ∈ `CampaignData.Armies`；空 = 全部。玩家行/Armies 页按种子所属阵营过滤，联盟页按联盟所属阵营过滤。
//   本机玩家固定记在 Ultramarines（默认头像/默认战役阵营同源）；选别的阵营时自己行不入榜（真过滤，不特殊照顾）。
//   轮抽榜（`Draft`）：原版默认 `Alliances`（Skulls Variant）⇒ 用同一批联盟种子 × 骷髅倍率；没有本机行。
//   `Embedded`：原版嵌入版无生产入口 ⇒ 按经典口径给一份，只为不空表。
//
// ⛔ 别把这些分数写成官方数值；官方线上榜动态真值仍须原版+服务器（见交付 md §动态补采）。
using System;
using System.Collections.Generic;
using System.Globalization;

namespace CardPresentation
{
    /// <summary>排行榜的本地离线模拟（🔶 自设计；口径见文件头）。纯函数/纯数据，不写任何存档。</summary>
    public static class LeaderboardLocalSimulation
    {
        public const string DesignNote = "🔶 自设计离线对手榜（非官方线上数据）";
        public const string SelfArmy = "Ultramarines";

        sealed class PlayerSeed
        {
            public string Name, Guild, Army, Badge;
            public int Tier, Base;
            public PlayerSeed(string name, string guild, string army, string badge, int tier, int baseScore)
            { Name = name; Guild = guild; Army = army; Badge = badge; Tier = tier; Base = baseScore; }
        }

        sealed class AllianceSeed
        {
            public string Name, Army, Badge;
            public int Tier, Base;
            public AllianceSeed(string name, string army, string badge, int tier, int baseScore)
            { Name = name; Army = army; Badge = badge; Tier = tier; Base = baseScore; }
        }

        // 13 名离线对手（每个阵营 1 名 · 内嵌自设计名字/分数）。头像从本机已装头像清单轮流取（不新造图）。
        static readonly PlayerSeed[] Players =
        {
            new PlayerSeed("Marneus Calgar",   "Adeptus Ultramar",           "Ultramarines",      "UM_Forge_Badge",   4, 248),
            new PlayerSeed("Ghazghkull Thraka", "Goff Waaagh",               "Goff",              "GOFF_Forge_Badge", 4, 236),
            new PlayerSeed("Eldrad Ulthran",   "Saim-Hann Council",          "SaimHann",          "SH_Forge_Badge",   3, 221),
            new PlayerSeed("Abaddon Despoiler","Black Legion Warband",       "BlackLegion",       "BL_Forge_Badge",   3, 209),
            new PlayerSeed("Azrael Inner Circle","Dark Angels Inner Circle", "DarkAngels",        "DA_Forge_Badge",   3, 197),
            new PlayerSeed("Zahndrekh Overlord","Sautekh Dynasty",           "Sautekh",           "SAU_Forge_Badge",  3, 184),
            new PlayerSeed("Shadowsun Cadre",  "Tau Empire Cadre",           "TauEmpire",         "TAU_Forge_Badge",  2, 171),
            new PlayerSeed("Broodlord Talon",  "Genestealer Cult",           "Genestealers",      "GSC_Forge_Badge",  2, 158),
            new PlayerSeed("Celestine Living Saint","Adepta Sororitas",      "Sororitas",         "SOR_Forge_Badge",  2, 144),
            new PlayerSeed("Hive Tyrant Swarm","Leviathan Fleet",            "Leviathan",         "LEV_Forge_Badge",  2, 131),
            new PlayerSeed("Lucius Eternal",   "Emperors Children Host",     "EmperorsChildren",  "EC_Forge_Badge",   2, 118),
            new PlayerSeed("Bjorn Fell-Handed","Space Wolves Pack",          "SpaceWolves",       "SW_Forge_Badge",   1, 103),
            new PlayerSeed("Lord Castellan Creed","Astra Militarum Regiment", "AstraMilitarum",   "AM_Forge_Badge",   1, 88),
        };

        // 8 个离线联盟（Alliances 页签 / 轮抽榜默认页）。badge id 取本机已装 `AllianceBadgeArt.Entries`，tier 1..4。
        static readonly AllianceSeed[] Alliances =
        {
            new AllianceSeed("Adeptus Ultramar",       "Ultramarines",     "UM_Forge_Badge",   4, 2480),
            new AllianceSeed("Goff Waaagh",            "Goff",             "GOFF_Forge_Badge", 4, 2260),
            new AllianceSeed("Saim-Hann Council",      "SaimHann",         "SH_Forge_Badge",   3, 2050),
            new AllianceSeed("Black Legion Warband",   "BlackLegion",      "BL_Forge_Badge",   3, 1870),
            new AllianceSeed("Dark Angels Inner Circle","DarkAngels",      "DA_Forge_Badge",   3, 1690),
            new AllianceSeed("Sautekh Dynasty",        "Sautekh",          "SAU_Forge_Badge",  2, 1520),
            new AllianceSeed("Tau Empire Cadre",       "TauEmpire",        "TAU_Forge_Badge",  2, 1360),
            new AllianceSeed("Adepta Sororitas",       "Sororitas",        "SOR_Forge_Badge",  1, 1190),
        };

        static int KindSalt(LeaderboardKind k)
        {
            switch (k)
            {
                case LeaderboardKind.Skirmish: return 1;
                case LeaderboardKind.Draft: return 2;
                default: return 0;
            }
        }

        /// <summary>离线对手的当季/上季分（确定性；🔶 自设计）。小冲突与经典/轮抽用不同曲线，三个榜肉眼可区分。</summary>
        static int SeedScore(LeaderboardKind k, int baseScore, int index, bool current)
        {
            int s = baseScore;
            if (k == LeaderboardKind.Skirmish) s = 40 + ((baseScore * 5 + index * 17) % 231);          // 40..270
            else if (k == LeaderboardKind.Draft) s = baseScore * 3 + 17;                                 // 骷髅分尺度（联盟页）
            if (!current) s = Math.Max(1, s + (((index * 53 + KindSalt(k) * 19) % 71) - 35));           // 上一赛季：确定性洗牌
            return s;
        }

        static string AvatarFor(int index)
        {
            try
            {
                var list = ProfileData.Avatars;
                if (list != null && list.Count > 0)
                {
                    int n = list.Count;
                    for (int k = 0; k < n; k++)
                    {
                        var it = list[(index + k) % n];
                        if (it != null && !string.IsNullOrEmpty(it.Art)) return it.Art;
                    }
                }
            }
            catch (Exception) { /* 清单读不到 ⇒ 用本机当前头像/空（LeaderboardRow 对空 Avatar 不画图，仍出行） */ }
            return null;
        }

        static string SelfAvatar()
        {
            try { var a = ProfileData.AvatarArt; if (!string.IsNullOrEmpty(a)) return a; } catch (Exception) { }
            return AvatarFor(0);
        }

        static string SelfName()
        {
            try { var n = ProfileData.PlayerName; if (!string.IsNullOrEmpty(n)) return n; } catch (Exception) { }
            return "Player";
        }

        sealed class Row
        {
            public string Name, Guild, Army, Avatar, Badge;
            public int Tier, Score;
            public bool IsSelf;
        }

        /// <summary>本机玩家在离线对手榜里的名次（1 起；不含联盟页）。🔶 自设计：与 `Rows(...Player/Armies, current)` 同一套排序。</summary>
        public static int SelfPosition(LeaderboardKind kind, string selectedArmy, bool current)
        {
            var rows = Build(kind, LeaderboardTab.Player, selectedArmy, current);
            for (int i = 0; i < rows.Count; i++) if (rows[i].IsSelf) return i + 1;
            return 0;
        }

        /// <summary>主入口：排行榜某页签的本地离线行。返回值永远是非 null 的新 List（可能为空：例如选了一个没有离线种子的未知阵营）。</summary>
        public static List<LeaderboardRowData> Rows(LeaderboardKind kind, LeaderboardTab tab, string selectedArmy, bool current)
        {
            var src = Build(kind, tab, selectedArmy, current);
            var outRows = new List<LeaderboardRowData>(src.Count);
            for (int i = 0; i < src.Count; i++)
            {
                var r = src[i];
                outRows.Add(new LeaderboardRowData
                {
                    Rank = i + 1,
                    Name = r.Name ?? string.Empty,
                    Guild = r.IsSelf ? string.Empty : (r.Guild ?? string.Empty),
                    Points = r.Score.ToString(CultureInfo.InvariantCulture),
                    Avatar = r.Avatar,
                    IsSelf = r.IsSelf,
                    Badge = r.Badge,
                    BadgeTier = r.Tier,
                });
            }
            return outRows;
        }

        static List<Row> Build(LeaderboardKind kind, LeaderboardTab tab, string selectedArmy, bool current)
        {
            bool armyFilter = !string.IsNullOrEmpty(selectedArmy);
            var rows = new List<Row>();
            if (tab == LeaderboardTab.Alliances)
            {
                for (int i = 0; i < Alliances.Length; i++)
                {
                    var a = Alliances[i];
                    if (armyFilter && a.Army != selectedArmy) continue;
                    rows.Add(new Row
                    {
                        Name = string.Empty, Guild = a.Name, Army = a.Army,
                        Badge = a.Badge, Tier = a.Tier,
                        Score = SeedScore(kind, a.Base, i, current),
                    });
                }
            }
            else
            {
                for (int i = 0; i < Players.Length; i++)
                {
                    var p = Players[i];
                    if (armyFilter && p.Army != selectedArmy) continue;
                    rows.Add(new Row
                    {
                        Name = p.Name, Guild = p.Guild, Army = p.Army,
                        Avatar = AvatarFor(i), Badge = p.Badge, Tier = p.Tier,
                        Score = SeedScore(kind, p.Base, i, current),
                    });
                }
                // 本机行：经典/小冲突/嵌入版才有；轮抽榜默认只走 Alliances，不造本机行。
                if (kind != LeaderboardKind.Draft && (!armyFilter || selectedArmy == SelfArmy))
                {
                    bool fast = kind == LeaderboardKind.Skirmish;
                    int rating = 0;
                    try { rating = RankedData.LocalLedgerRating(fast); } catch (Exception) { rating = 0; }
                    if (rating < 0) rating = 0;
                    rows.Add(new Row
                    {
                        Name = SelfName(), Guild = string.Empty, Army = SelfArmy,
                        Avatar = SelfAvatar(), Score = rating, IsSelf = true,
                    });
                }
            }
            rows.Sort((a, b) =>
            {
                int c = b.Score.CompareTo(a.Score);
                if (c != 0) return c;
                if (a.IsSelf != b.IsSelf) return a.IsSelf ? 1 : -1;
                return string.CompareOrdinal(a.Name ?? a.Guild ?? string.Empty, b.Name ?? b.Guild ?? string.Empty);
            });
            return rows;
        }

        /// <summary>给日志/断言用的一行概述（不是 UI）。</summary>
        public static string Describe(LeaderboardKind kind, LeaderboardTab tab, string selectedArmy, bool current)
        {
            int n = Rows(kind, tab, selectedArmy, current).Count;
            return "🔶 离线模拟榜 " + kind + "/" + tab + " army=" + (selectedArmy ?? "全部") + (current ? " 当前赛季" : " 上一赛季") + " rows=" + n;
        }
    }
}
