// LocalRankedLedger.cs — 单机结算用的**本地离线排位账本**（classic / fast 两份独立状态 + 纯算法）。会话451。
//
// ============================ 这是什么、不是什么 ============================
// 🔶 自己设计（非原版）：服务器相关，照原版假服务器 WfOfflineProbe/Server/Ranked.cs 与 server.py 的排位设计移植到本机单机结算；
//    K=32 / bot 哈希分 / 0–120 标尺 / 反暂停 均为离线自设计，不是官方数值。
//
//   · 原版排位分在远端服务器（`RankedV3Event.OnMatchFinished` 只上报、回包才是新分；官方服务器已关、算法不可得）。
//     复刻的旧 `RankedData.Points/LossStreak/_season` 是**原版客户端字段的本地半边**（Points 只有测试注入口才动），
//     本机实存里还是测试残留（points=100 / season=2）⇒ ⛔ 不能拿它们当本局战绩的输入或初值。
//   · 离线版要按「本机实际战绩」给出每局的分与增减（战斗记录 `Score` = 原版数值分支 `"{rating} ({XPChange:+#;-#;0})"`）。
//     可用的现成口径只有原版离线工程里的**假服务器**：`E:/warpforge/05_工具/mod/WfOfflineProbe/Server/Ranked.cs`
//     与 `E:/warpforge/05_工具/server/server.py`（两份逐字同步的自设计实现）。本文件把它的**未暂停**算法移植到本机单机结算。
//   · 假服务器的 Honours 规则注释自称来自官方 FAQ / Steam 公告（Iron–Diamond：胜 +1 / 负 −1 / 3 连胜起每胜 +2 /
//     Iron 不掉 / Bronze 与各段 Rank1 保护 / 传奇用 Elo / 每阵营每季 2 个失败护盾）——本会话**没有联网复核**，
//     只照假服务器源码逐行移植。K=32、bot 名哈希分、0–120 的累计荣誉标尺、传奇下限 120、非传奇 `opp=old`、
//     以及「反暂停」全是离线自设计，⛔ 不得对用户说成官方数值 / 官方 Elo。
//   · 假服务器当前 `PromotionPaused=True`（用户 2026-11-26 给原版离线定的产品开关：永远显示铁 I）会把 new/delta 归零。
//     本地账本**故意不跟这个暂停开关**（反暂停）：否则每局恒 0，又回到「Score 不随战绩变」。这是 🔶 自设计。
//
// ============================ 谁在用 ============================
//   · 唯一写点 = `BattleDriver.RecordBattleLog()` → `BattleLogScore.BuildMatch()` → `RankedData.SettleLocalLedger()` → 本文件 `Apply`。
//     （`BattleLogScore` 只对：Classic 且 `RankedData.IsRanked==true` 的非平局 → classic 账本；单机小冲突非平局 → fast 账本。）
//   · 状态持久化在 `RankedData` 的存档新字段 `localClassic / localFast`（`ranked.json` / 中央档 `PlayerSeason`），
//     老档缺这两个键 ⇒ `Normalize(null)` = 干净初值（rating 0 / streak 0 / season 1 …）。
//   · ⛔ 本文件不读写 `PlayerRankDisplay`、不碰旧 `RankedData.points/isRanked/lossStreak/season` 的语义。
//   · 「平局不调账本」「非排位不改任何账本字段」在 `Apply` 入口就早退（只读回显，`Changed=false`，调用方不落盘）。
//
// ============================ 对照假服务器时的取舍（如实记） ============================
//   ✅ 已移植：30 行段位阶梯 + 传奇行（seals 2/3/4/5/5/5 · 0–120 累计荣誉）；胜/负/连胜（赛前 streak>=2 每胜 +2，负清零连胜）；
//      损失地板（Iron 不掉 / Bronze 与各段 Rank1 保护 / 其余不掉出本大段）；传奇 Elo（K=32、expected、Math.Round 银行家舍入、
//      胜至少 +1 负至少 −1、new=max(120, old+d)、delta=new−old 实际差）；AI 对手分名哈希（±150、0 下限）；
//      失败护盾（每阵营每季 2 次、仅传奇输局消耗、delta=0/new=old、护盾耗尽后正常掉分）；`opp`（非传奇=old；
//      传奇=BotOpponentRating(名空则用 id)）；`maxRating/wins/losses/streak/byArmy/byArmyMax`（后两者给将来用）；
//      赛季结算 rollover（2027-03-01T00:00:00Z 起 season 2；Iron–Diamond 行下标 −2；传奇 >120+500 留 120，否则 Diamond 4=110；
//      清战绩/连胜/阵营分/护盾）。
//   ⛔ 未移植（都不影响 `Score` 的 new/delta/opp）：
//      · `RecordSeason` 的按赛季分桶留档 `seasons{...}`（假服务器只给以后按赛季调卡用；本账本不写它）；
//      · `FillEndMatch / ApplyLeaderboard / InjectPlayerStatistics / InjectLiveOps`（排行榜/资料页下发口；本单只做战斗记录分）；
//      · 假服务器的幂等闸 `_finish_signature`（它是结算请求层；本机是单次结算调用，同局只结算一次由驱动既有闸保证）；
//      · `PromotionPaused` 暂停（拍板反暂停，见上）。
//   ⚠️ 假服务器 `Read()` 的 rollover 在任何读取时都跑；本账本只在**计分非平局**结算开头检查 `season < 当前赛季` 再滚
//      （非排位 / 平局「完全不动账本」= 拍板 D4）。当前日期 2026-12-27 赛季号 = 1，干净新账本 season=1 ⇒ 生产不会触发滚动。
//   ⚠️ 假服务器的护盾/byArmy 只认 13 个旧阵营前缀（UM…SW，CardArmy 枚举名）；新阵营 `MECH…` 等认不出 ⇒ 无护盾、不进 byArmy，
//      但 Elo 照算（与假服务器 `ArmyEnumOf` 返回空串的分支一致）。
//   ⚠️ 平局：假服务器对 ranked 分支的平局整段跳过（不调本函数）⇒ 本账本 `Draw` 同样不改任何字段（分数/连胜/胜负场都不动）。
using System;
using System.Collections.Generic;

namespace CardPresentation
{
    /// <summary>本局结果三态（数值对齐 <see cref="BattleLogData.Outcome"/>：胜 0 / 负 1 / 平 2）。</summary>
    public enum LocalLedgerOutcome { Victory = 0, Defeat = 1, Draw = 2 }

    /// <summary>🔶 本地账本里的一个「阵营名 → int」格子（假服务器是 JSON object；`JsonUtility` 不序列化 Dictionary ⇒ 数组）。</summary>
    [Serializable]
    public class LocalRankedArmyInt
    {
        public string army;
        public int value;
    }

    /// <summary>🔶 一份本地离线排位账本的状态（形状照假服务器 `Ranked.Normalize` 的 `ranked` / `rankedFast` 对象）。
    /// 字段名 = `ranked.json` 里 `localClassic / localFast` 下的键名（改名 = 换存档形状）。</summary>
    [Serializable]
    public class LocalRankedState
    {
        /// <summary>当前分（荣誉累计 0…119，≥120 进传奇走 Elo）。</summary>
        public int rating;
        /// <summary>历史最高分。</summary>
        public int maxRating;
        public int wins;
        public int losses;
        /// <summary>平局场数。假服务器 `ApplyResult` 从不累加它（平局调用方直接跳过）⇒ 本移植同样恒 0。</summary>
        public int draws;
        /// <summary>账本赛季号（干净初值 1；与旧 `RankedData.SeasonNumber` 无关）。</summary>
        public int season = 1;
        /// <summary>**连胜**（假服务器的 `streak`；⛔ 不是旧 `RankedData.LossStreak` 的连败）。</summary>
        public int streak;
        /// <summary>`shields` 对应的赛季号（≠ season ⇒ 视为新赛季，清空护盾）。</summary>
        public int shieldsSeason = 1;
        /// <summary>传奇失败护盾：`CardArmy` 枚举名 → 本季剩余次数（没写过的阵营缺省 = 2）。</summary>
        public LocalRankedArmyInt[] shields = new LocalRankedArmyInt[0];
        /// <summary>按阵营的当前分（`CardArmy` 枚举名 → 分）。</summary>
        public LocalRankedArmyInt[] byArmy = new LocalRankedArmyInt[0];
        /// <summary>按阵营的历史最高分。</summary>
        public LocalRankedArmyInt[] byArmyMax = new LocalRankedArmyInt[0];
    }

    /// <summary>一局结算的输出（= 假服务器 `{old, delta, new, opp, streak}` + 本账本的附加状态）。</summary>
    public struct LocalRankedResult
    {
        public int Old, Delta, New, Opp, Streak;
        /// <summary>结算后的账本赛季号（= 原版 `BattleLogMatch.MatchSeason` 的本地来源）。</summary>
        public int Season;
        /// <summary>结算前的账本赛季号（rollover 诊断用）。</summary>
        public int PrevSeason;
        /// <summary>结算时（rollover 之后、加分之前）是否已在传奇段（≥120）。</summary>
        public bool InLegend;
        /// <summary>这局是否消耗了失败护盾。</summary>
        public bool ShieldUsed;
        /// <summary>账本是否真的被改写（true ⇔ 计分且非平局）。false ⇒ 调用方不应落盘。</summary>
        public bool Changed;
        /// <summary>这局开头是否做了赛季 rollover。</summary>
        public bool RolledOver;
    }

    /// <summary>本地离线排位账本的纯算法（无 Unity 依赖，可独立编译对拍）。全部规则出处见文件头。</summary>
    public static class LocalRankedLedger
    {
        // ---- 常量：照 `Server/Ranked.cs` / `server.py`（🔶 离线自设计，非官方数值；见文件头） ----
        static readonly int[] Seals = { 2, 3, 4, 5, 5, 5 };   // Iron..Diamond 每小段所需荣誉
        const int RanksPerDivision = 5;
        const int LegendDivision = 7;
        /// <summary>🔶 传奇 Elo 的 K 因子（照假服务器取 32；官方未公布）。</summary>
        public const int EloK = 32;
        /// <summary>每阵营每季的传奇失败护盾次数（假服务器注释称官方口径；实现自定）。</summary>
        public const int ShieldsPerSeason = 2;
        /// <summary>赛季结束时刻 = 2027-03-01T00:00:00Z（用户 2026-11-26 定：2027 年 2 月最后一天结束）。</summary>
        public const long SeasonEndMs = 1803859200000L;
        const int SeasonDemoteRows = 2;
        const int LegendaryKeepMin = 500;
        const int LandingDivision = 6;            // Diamond
        const int LandingRank = 4;                // Diamond 4 = 110
        /// <summary>传奇段起点 = 0–120 标尺的顶端（假服务器 `RANKED_LEGENDARY`）。</summary>
        public const int LegendaryRating = 120;

        /// <summary>🔶 自测试时钟注入（ms since Unix epoch）。`null` = 用真实 UTC 时钟。生产不写它。</summary>
        public static long? NowMsForTest;

        struct Row
        {
            public int Division, Rank, Mmr;
            public bool PreventLosingSeals, PreventLosingRank;
        }

        static readonly Row[] Rows = BuildLayout();

        static Row[] BuildLayout()
        {
            var rows = new List<Row>();
            int mmr = 0;
            for (int d = 1; d <= Seals.Length; d++)
            {
                int need = Seals[d - 1];
                for (int rk = 1; rk <= RanksPerDivision; rk++)
                {
                    rows.Add(new Row
                    {
                        Division = d,
                        Rank = rk,
                        Mmr = mmr,
                        PreventLosingSeals = d == 1,
                        PreventLosingRank = (d == 2) || (d >= 3 && rk == 1),
                    });
                    mmr += need;
                }
            }
            rows.Add(new Row { Division = LegendDivision, Rank = 1, Mmr = mmr, PreventLosingSeals = false, PreventLosingRank = false });
            return rows.ToArray();
        }

        // ---- 阵营前缀（照假服务器 `ArmyEnum`；CardArmy 枚举名） ----
        static readonly string[] ArmyPrefixes = { "UM", "GOF", "ASH", "SAU", "BL", "TL", "TAU", "SOR", "GSC", "AM", "DA", "EC", "SW" };
        static readonly string[] ArmyNames = { "Ultramarines", "Goff", "SaimHann", "Sautekh", "BlackLegion", "Leviathan", "TauEmpire", "Sororitas", "Genestealers", "AstraMilitarum", "DarkAngels", "EmperorsChildren", "SpaceWolves" };

        // ============================================================ 状态工具
        /// <summary>干净初值：rating 0 / maxRating 0 / wins 0 / losses 0 / draws 0 / season 1 / streak 0 / shieldsSeason 1 / 空表。</summary>
        public static LocalRankedState Fresh() { return new LocalRankedState(); }

        static LocalRankedArmyInt[] CleanMap(LocalRankedArmyInt[] src)
        {
            if (src == null || src.Length == 0) return new LocalRankedArmyInt[0];
            var d = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < src.Length; i++)
            {
                var e = src[i];
                if (e == null || string.IsNullOrEmpty(e.army)) continue;
                if (e.value < 0) continue;                    // 假服务器 Normalize：负值丢弃
                d[e.army] = e.value;                         // 同名后者为准
            }
            if (d.Count == 0) return new LocalRankedArmyInt[0];
            var keys = new List<string>(d.Keys);
            keys.Sort(StringComparer.Ordinal);               // 落盘顺序稳定（可逐字节比较）
            var arr = new LocalRankedArmyInt[keys.Count];
            for (int i = 0; i < keys.Count; i++) arr[i] = new LocalRankedArmyInt { army = keys[i], value = d[keys[i]] };
            return arr;
        }

        static bool TryGet(LocalRankedArmyInt[] arr, string key, out int value)
        {
            value = 0;
            if (arr == null || string.IsNullOrEmpty(key)) return false;
            for (int i = 0; i < arr.Length; i++)
            {
                var e = arr[i];
                if (e != null && e.army == key) { value = e.value; return true; }
            }
            return false;
        }

        static void Put(ref LocalRankedArmyInt[] arr, string key, int value)
        {
            var list = new List<LocalRankedArmyInt>(arr ?? new LocalRankedArmyInt[0]);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].army == key)
                {
                    list[i] = new LocalRankedArmyInt { army = key, value = value };
                    arr = list.ToArray();
                    return;
                }
            }
            list.Add(new LocalRankedArmyInt { army = key, value = value });
            arr = list.ToArray();
        }

        /// <summary>与假服务器 `Ranked.Normalize` / `server.py _normalize_ranked` 同形：缺字段补默认、负数等非法值丢弃、⛔ 不抛。
        /// `null`（老档没有 `localClassic/localFast` 键，或 JsonUtility 读成 null）⇒ <see cref="Fresh"/>。</summary>
        public static LocalRankedState Normalize(LocalRankedState raw)
        {
            var o = new LocalRankedState();
            if (raw == null) return o;
            o.rating = raw.rating >= 0 ? raw.rating : 0;
            o.maxRating = raw.maxRating >= 0 ? raw.maxRating : 0;
            o.wins = raw.wins >= 0 ? raw.wins : 0;
            o.losses = raw.losses >= 0 ? raw.losses : 0;
            o.draws = raw.draws >= 0 ? raw.draws : 0;
            o.season = raw.season >= 0 ? raw.season : 1;
            o.streak = raw.streak >= 0 ? raw.streak : 0;
            o.byArmy = CleanMap(raw.byArmy);
            o.byArmyMax = CleanMap(raw.byArmyMax);
            var sh = CleanMap(raw.shields);
            int ss = (raw.shields != null && raw.shieldsSeason >= 0) ? raw.shieldsSeason : 1;
            if (ss != o.season) { sh = new LocalRankedArmyInt[0]; ss = o.season; }   // shieldsSeason≠season ⇒ 新赛季清盾
            o.shields = sh;
            o.shieldsSeason = ss;
            if (o.maxRating < o.rating) o.maxRating = o.rating;
            return o;
        }

        /// <summary>深拷贝一份（规范形）。自检快照/还原用。</summary>
        public static LocalRankedState Copy(LocalRankedState src) { return Normalize(src); }

        // ============================================================ 段位 / 分数查询（照假服务器）
        static Row RowFor(int points)
        {
            var row = Rows[0];
            for (int i = 0; i < Rows.Length; i++)
            {
                if (Rows[i].Mmr <= points) row = Rows[i];
                else break;
            }
            return row;
        }

        static int IndexOf(int points)
        {
            int idx = 0;
            for (int i = 0; i < Rows.Length; i++)
            {
                if (Rows[i].Mmr <= points) idx = i;
                else break;
            }
            return idx;
        }

        static int MmrOf(int division, int rank)
        {
            for (int i = 0; i < Rows.Length; i++)
                if (Rows[i].Division == division && Rows[i].Rank == rank) return Rows[i].Mmr;
            return LegendaryRating;
        }

        /// <summary>输一局能扣到的最低分；`-1` = 这一局不掉荣誉（Iron）。照 C# `Ranked.LossFloor`。
        /// `points<=0` ⇒ 返回 `points`（0）；Iron(div1) ⇒ -1；传奇 ⇒ 120；`preventLosingRank` ⇒ 本行起点；否则 ⇒ 所在大段起点。</summary>
        static int LossFloor(int points)
        {
            if (points <= 0) return points;
            var row = RowFor(points);
            if (row.Division == 1) return -1;
            if (row.Division == LegendDivision) return LegendaryRating;
            if (row.PreventLosingRank) return row.Mmr;
            for (int i = 0; i < Rows.Length; i++)
                if (Rows[i].Division == row.Division) return Rows[i].Mmr;
            return row.Mmr;
        }

        /// <summary>传奇 Elo 单局增减（🔶 K=32 照假服务器）。`Math.Round` 默认 = 银行家舍入（同 Python `round`）；
        /// 胜至少 +1、负至少 −1。</summary>
        static int EloDelta(int my, int opp, bool won)
        {
            double expected = 1.0 / (1.0 + Math.Pow(10.0, (opp - my) / 400.0));
            double score = won ? 1.0 : 0.0;
            int d = (int)Math.Round(EloK * (score - expected));   // ToEven；⛔ 别改成 AwayFromZero
            if (won && d < 1) d = 1;
            if (!won && d > -1) d = -1;
            return d;
        }

        /// <summary>🔶 AI 对手的传奇分（自设计）：按名字哈希落在 `[my-150, my+150]`，下限 0；名空 ⇒ `"AI"`。</summary>
        static int BotOpponentRating(string name, int my)
        {
            string s = string.IsNullOrEmpty(name) ? "AI" : name;
            long h = 0;
            foreach (char ch in s) h = (h * 131 + ch) & 0xFFFFFF;
            return Math.Max(0, my + (int)(h % 301) - 150);
        }

        /// <summary>`"UM46"` → `"UM"`（认不出返回空串）。照假服务器 `Ranked.Faction`：只认开头连续的大写 A–Z 前缀。</summary>
        public static string Faction(string unitId)
        {
            string s = (unitId ?? "").Trim();
            int i = 0;
            while (i < s.Length && s[i] >= 'A' && s[i] <= 'Z') i++;
            if (i == 0) return "";
            string p = s.Substring(0, i);
            for (int k = 0; k < ArmyPrefixes.Length; k++) if (ArmyPrefixes[k] == p) return p;
            return "";
        }

        /// <summary>`"UM46"` → `"Ultramarines"`（认不出返回空串）。照假服务器 `Ranked.ArmyEnumOf`。</summary>
        public static string ArmyEnumOf(string heroId)
        {
            string f = Faction(heroId);
            if (string.IsNullOrEmpty(f)) return "";
            for (int k = 0; k < ArmyPrefixes.Length; k++) if (ArmyPrefixes[k] == f) return ArmyNames[k];
            return "";
        }

        // ============================================================ 赛季
        /// <summary>当前赛季号（照假服务器）：`nowMs >= 2027-03-01T00:00:00Z` ⇒ 2，否则 1。</summary>
        public static int CurrentSeason(long nowMs)
        {
            return nowMs >= SeasonEndMs ? 2 : 1;
        }

        /// <summary>生产取当前赛季用的时钟（`NowMsForTest` 注入时用它）。</summary>
        public static int CurrentSeasonNow()
        {
            long now = NowMsForTest ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return CurrentSeason(now);
        }

        /// <summary>赛季结束 rollover（就地改 r）。照假服务器 `Ranked.Rollover` / `_ranked_rollover`：
        /// Iron–Diamond 行下标 −2（钳 0）；传奇 `> 120+500` 留 120，否则 Diamond 4 (=110)；清战绩/连胜/阵营分/护盾。</summary>
        static void Rollover(LocalRankedState r, int season)
        {
            int old = r.rating;
            int next;
            if (old >= LegendaryRating)
                next = (old > LegendaryRating + LegendaryKeepMin) ? LegendaryRating : MmrOf(LandingDivision, LandingRank);
            else
            {
                int idx = IndexOf(old);
                next = Rows[Math.Max(0, idx - SeasonDemoteRows)].Mmr;
            }
            r.rating = next;
            r.maxRating = next;
            r.wins = 0;
            r.losses = 0;
            r.draws = 0;
            r.streak = 0;
            r.byArmy = new LocalRankedArmyInt[0];
            r.byArmyMax = new LocalRankedArmyInt[0];
            r.shields = new LocalRankedArmyInt[0];
            r.season = season;
            r.shieldsSeason = season;
        }

        // ============================================================ 结算（唯一算法入口）
        /// <summary>
        /// 一局排位结算（🔶 移植自假服务器 `Ranked.ApplyResult`，**反暂停**：没有 `PromotionPaused` 归零）。
        /// <para>`outcome==Draw` 或 `isRanked==false`：**任何字段都不改**，只读回显（`Changed=false`；`Delta=0`；`Opp=Old`；`Streak` 原值）。</para>
        /// <para>计分非平局：先按 `currentSeason &gt; r.season` 做 rollover，再按「传奇 Elo / 荣誉胜 / 荣誉负」分支，
        /// 最后写 `rating / maxRating / byArmy / byArmyMax`。`delta = new - old` 是**钳位/保护后的实际差**（可能为 0 或负）。</para>
        /// </summary>
        public static LocalRankedResult Apply(LocalRankedState r, LocalLedgerOutcome outcome, bool isRanked,
                                               string playerHero, string opponentName, string opponentId, int currentSeason)
        {
            if (r == null) throw new ArgumentNullException("r");
            bool won = outcome == LocalLedgerOutcome.Victory;
            if (outcome == LocalLedgerOutcome.Draw || !isRanked)
            {
                // 平局：假服务器 ranked 分支整段跳过（分/连胜/胜负场都不动）。非排位：只回 new=old, delta=0, opp=old。
                return new LocalRankedResult
                {
                    Old = r.rating, Delta = 0, New = r.rating, Opp = r.rating, Streak = r.streak,
                    Season = r.season, PrevSeason = r.season, InLegend = r.rating >= LegendaryRating,
                    ShieldUsed = false, Changed = false, RolledOver = false,
                };
            }

            bool rolled = false;
            int prevSeason = r.season;
            if (currentSeason > r.season) { Rollover(r, currentSeason); rolled = true; }

            int old = r.rating;
            int opp = old;
            bool inLegend = old >= LegendaryRating;
            int delta, next;
            int streakNow;
            bool shieldUsed = false;

            if (inLegend)
            {
                // ---- 传奇：Elo（🔶 K=32 / bot 哈希分） + 失败护盾 ----
                opp = BotOpponentRating(string.IsNullOrEmpty(opponentName) ? opponentId : opponentName, old);
                if (!won)
                {
                    string army = ArmyEnumOf(playerHero);
                    if (!string.IsNullOrEmpty(army))
                    {
                        int left;
                        if (!TryGet(r.shields, army, out left)) left = ShieldsPerSeason;
                        if (left > 0)
                        {
                            Put(ref r.shields, army, left - 1);
                            r.shieldsSeason = r.season;
                            shieldUsed = true;
                        }
                    }
                }
                if (shieldUsed) { delta = 0; next = old; }
                else
                {
                    delta = EloDelta(old, opp, won);
                    next = Math.Max(LegendaryRating, old + delta);
                    delta = next - old;                        // 下限钳位后的实际差
                }
                r.streak = won ? r.streak + 1 : 0;
                if (won) r.wins = r.wins + 1; else r.losses = r.losses + 1;
                streakNow = r.streak;
            }
            else if (won)
            {
                // ---- Iron–Diamond 胜：+1；赛前已 2 连胜（本局是第 3 连胜起）每胜 +2 ----
                int streak = r.streak;
                delta = streak >= 2 ? 2 : 1;
                next = old + delta;
                r.streak = streak + 1;
                r.wins = r.wins + 1;
                streakNow = streak + 1;
            }
            else
            {
                // ---- Iron–Diamond 负：−1（受地板保护可能为 0）；连胜清零 ----
                r.streak = 0;
                r.losses = r.losses + 1;
                int floor = LossFloor(old);
                next = floor < 0 ? old : Math.Max(floor, old - 1);
                delta = next - old;
                streakNow = 0;
            }

            // ---- 写回（反暂停：假服务器此处会 if(PromotionPaused){next=0;delta=0;}，本账本故意不做） ----
            r.rating = next;
            r.maxRating = Math.Max(r.maxRating, next);
            string myArmy = ArmyEnumOf(playerHero);
            if (!string.IsNullOrEmpty(myArmy))
            {
                int prevVal;
                int cur = TryGet(r.byArmy, myArmy, out prevVal) ? Math.Max(0, prevVal + delta) : next;
                Put(ref r.byArmy, myArmy, cur);
                int maxPrev;
                if (!TryGet(r.byArmyMax, myArmy, out maxPrev)) maxPrev = 0;
                Put(ref r.byArmyMax, myArmy, Math.Max(maxPrev, cur));
            }

            return new LocalRankedResult
            {
                Old = old, Delta = delta, New = next, Opp = opp, Streak = streakNow,
                Season = r.season, PrevSeason = prevSeason, InLegend = inLegend,
                ShieldUsed = shieldUsed, Changed = true, RolledOver = rolled,
            };
        }

        // ============================================================ 自检只读针（⛔ 生产不用）
        /// <summary>段位阶梯的累计荣誉表（31 行：30 行 Iron–Diamond + 传奇行）。</summary>
        public static int[] MmrTableForTest()
        {
            var a = new int[Rows.Length];
            for (int i = 0; i < Rows.Length; i++) a[i] = Rows[i].Mmr;
            return a;
        }
        public static int LossFloorForTest(int points) { return LossFloor(points); }
        public static int EloDeltaForTest(int my, int opp, bool won) { return EloDelta(my, opp, won); }
        public static int BotOpponentRatingForTest(string name, int my) { return BotOpponentRating(name, my); }
        public static void RolloverForTest(LocalRankedState r, int season) { Rollover(r, season); }
        public static int RankOfForTest(int points, out int division, out int rank, out bool preventLosingRank)
        {
            var row = RowFor(points);
            division = row.Division; rank = row.Rank; preventLosingRank = row.PreventLosingRank;
            return row.Mmr;
        }
    }
}
