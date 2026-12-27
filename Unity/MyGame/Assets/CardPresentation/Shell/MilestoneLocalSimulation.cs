// MilestoneLocalSimulation.cs —— 「5 档里程碑」的**本地模拟表**（两扇活动窗的记分条共用）
//
// ============================ 这是什么 ============================
// 原版 `MilestoneScoreBar.Initialize(int currentScore, GenericScoringMilestone[] scoringMilestones, Sprite resourceIcon)`
// 的第 2 个实参**唯一来源 = LiveOps 服务端**（`ScoringEvent<TS,TD>` 的里程碑表；本仓等价物见
// `Shell/ScoringEvent.cs` 的 `GenericScoringMilestone`，消费点 = `Shell/RewardProgressBarPanel.cs` 的
// `RewardProgressBarPanel.Initialize`）。服务器已关服、13 份活动 SO 全部过期、
// `Shell/LiveOpsLocalCatalog.cs` 里**没有任何** milestone 数据（现读 0 命中）⇒ 判据在远端、本机永远拿不到。
//
// 🔶 自己设计（非原版）：两扇活动窗（`Shell/SkirmishEventWindow.cs` / `Shell/EnergySinglePlayerOnlyEventWindow.cs`）
//    的 5 档里程碑表 · 为什么必须自定：服务器已关服，`GenericScoringMilestone[]` 的判据在远端 LiveOps 事件实例上 ·
//    调度台 2026-10-29 裁定（`资料/完全复刻/待接线与排队项.md` 的 `未分类:430` 那一行）
//
// ============================ 取值口径（为什么是这几个数）============================
// 这张表只做一件事：让「**把真组件接上**」这一步**不改变任何可见像素** ——
//   · `score = 1256`：原版 prefab 里 5 行 `Score` 的 TMP **出厂原文都是 `'1256'`**
//     （判据 = `python -I -X utf8 d:/4/Unity/工具/menu_dump.py bundle_menus_assets_all "SkirmishModeEventWindow"
//       --depth 13 --relative --no-sprite`（同命令换 `"EnergySinglePlayerOnlyEventWindow"`）：
//       `Score Bar Line Level 1..5 ▸ Skull ▸ Score` 逐颗 `'1256'`）。
//     `GenericScoreBarLine.Initialize` 会把 `milestone.score` 写进那一格 ⇒ 取 1256 才能与改前逐字相同。
//   · `state = Unlocked`：prefab 出厂 `Highlight Crate` 的 `act = 1`（金色高亮**是亮着的**，
//     `Simple (0.98,0.801,0.0588,1)`）⇒ 原版出厂态就是「可领」。`GenericScoreBarLine.Initialize` 的
//     `Unlocked` 支 = **闭箱图**（`originalChest`）+ 高亮开，与今天两扇窗画的东西逐件相同
//     （`SkirmishEventWindow` 那颗高亮的 tint 我们本来画 alpha 0 ⇒ 开/关都看不见；
//       `EnergySinglePlayerOnlyEventWindow` 那颗画的是不透明金 ⇒ 保持开着）。
//   · `rewards = 空数组`：本地没有奖励对象（原版 `RewardService.Preview` 那一跳本来就走远端 LiveOps）。
//   · `currentScore = 0`：出厂 `Fill` 现读 0 宽（= 进度 0）⇒ `InterpolateMilestones(0, …) = 0`。
// ⛔ **别把这张表当成原版数据** —— 原版这一格来自服务器；接上真数据时把调用点换成服务端那份表即可。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation.ScoreBars
{
    /// <summary>`GenericScoringMilestone[]` 的本地模拟（判据/口径见文件头）。</summary>
    public static class MilestoneLocalSimulation
    {
        /// <summary>`Score` 那一格的 prefab 出厂原文（= 原版 5 行 TMP 的 `m_text`）。</summary>
        public const int FactoryScore = 1256;

        /// <summary>出厂进度 = 0（`Fill` 现读 0 宽）。</summary>
        public const int CurrentScore = 0;

        /// <summary>行数 = prefab 的 `scoringLines` 长度（`Score Bar Line Level 1..5`）。</summary>
        public const int LineCount = 5;

        static bool _warned;

        /// <summary>镜像 prefab 出厂态的 5 档表（口径见文件头）。</summary>
        public static GenericScoringMilestone[] CreateTable()
        {
            var a = new GenericScoringMilestone[LineCount];
            for (int i = 0; i < a.Length; i++)
                a[i] = new GenericScoringMilestone
                {
                    score = FactoryScore,
                    state = GenericScoringMilestoneState.Unlocked,      // = 出厂「高亮亮着」
                    rewards = Array.Empty<CampaignData.RewardSpec>(),
                };
            return a;
        }

        /// <summary>原版 `LiveOpsEventWindow.RefreshScore` 里那条**状态投影**：逐档算 `GenericScoringMilestone`。
        /// <para>判据 = `decomp_full/SkirmishEventWindow.__c__DisplayClass18_0___RefreshScore_b__0.c:22-30`：
        /// `currentScore &lt; scoreToUnlock ⇒ Locked`，否则 `i &lt; collectedRewards ? Collected : Unlocked`
        /// （同形实现见 `Shell/SkirmishEventWindow.cs` 的 `MilestoneStates` —— 本方法只是把它包成
        /// `GenericScoringMilestone[]`，⛔ 规则不写第二份）。</para>
        /// <para>⚠️ 这份**表的数据本身仍是服务器来的**（`thresholds` / `collectedRewards` 由调用方给）——
        /// 本方法只做「投影」这一跳，不发明数值。</para></summary>
        public static GenericScoringMilestone[] FromScore(int currentScore, IList<int> thresholds, int collectedRewards)
        {
            int n = thresholds == null ? 0 : thresholds.Count;
            var a = new GenericScoringMilestone[n];
            for (int i = 0; i < n; i++)
            {
                int state = currentScore < thresholds[i] ? 0 : (i < collectedRewards ? 2 : 1);
                a[i] = new GenericScoringMilestone
                {
                    score = thresholds[i],
                    state = (GenericScoringMilestoneState)state,
                    rewards = Array.Empty<CampaignData.RewardSpec>(),
                };
            }
            return a;
        }

        // ============================================================================================
        //  🆕 会话452：**小冲突本地离线活动模拟（🔶 自己设计，非原版）** —— 真实可玩的进度/领奖
        //
        //  原版 `SkirmishEventWindow.RefreshScore` 的 `currentScore` / `collectedRewards` / `milestones[]` 全来自服务端
        //  `IFastModeEvent`（已关服）。用户 2026-12-27：本地离线版可做的用内嵌数据/本地模拟补上。
        //  这里定义一档**本机可玩**的离线小冲突活动：
        //    · 进度分 = **本机真实小冲突胜场** × `LocalPointsPerWin`（胜场从 `BattleLogData.All` 里 `Mode=="Skirmish"` 且
        //      `Result==Victory` 的记录现数 —— 由 `BattleDriver` 真实结算写入的战斗记录，不是自增假数）；
        //    · 5 档阈值/奖励为**内嵌自设计配置**（下表，可改；不是官方运营数值）；
        //    · 状态投影 = 原版规则 `FromScore`：分不够 Locked / 够且未领 Unlocked / 已领 Collected（`collected` = 已领档数，顺序领）；
        //    · `Collect` = `TryClaimLocal()`：把当前 Unlocked 档的奖励经 `Wallet.Grant` 真发进本地钱包（落盘经 Wallet 自己），
        //      并把 `collected` 写进本机存档 `WarpforgeSkirmishEvent/skirmish_event.json`（重启后仍记得已领/箱子开图）。
        //  ⚠️ 旧 `CreateTable()` / `CurrentScore` **保持原义**（prefab 出厂态镜像），仍供 `EnergySinglePlayerOnlyEventWindow`
        //     与 `B97MINI2` 的「接组件零像素变化」断言使用；`SkirmishEventWindow` 生产改用本节的 `TakeLocalSnapshot()`。
        // ============================================================================================
        /// <summary>每场本地小冲突胜利折多少进度分（🔶 自设计配置，可改）。</summary>
        public const int LocalPointsPerWin = 10;
        /// <summary>5 档里程碑阈值（进度分；🔶 自设计配置，可改 ⇒ 对应当 1/3/6/10/15 胜）。</summary>
        public static readonly int[] LocalThresholds = { 10, 30, 60, 100, 150 };
        /// <summary>5 档可领奖励的货币键（🔶 自设计配置；用本机钱包已有货币）。</summary>
        public static readonly string[] LocalRewardCurrency =
        {
            CardPresentation.Wallet.KeyGold, CardPresentation.Wallet.KeyGold, CardPresentation.Wallet.KeyCrystals,
            CardPresentation.Wallet.KeyGold, CardPresentation.Wallet.KeyCrystals,
        };
        /// <summary>5 档可领奖励数量（🔶 自设计配置）。</summary>
        public static readonly int[] LocalRewardAmounts = { 100, 200, 50, 500, 150 };

        /// <summary>本地活动存档 DTO（落盘）。`collected` = 已领档数（0..5，顺序）。</summary>
        [Serializable]
        public class LocalEventState
        {
            public int version = 1;
            public int collected;
        }

        /// <summary>自检用：存档目录改道到临时目录（不改玩家真档）。</summary>
        public static string OverrideDir;
        public const string StoreFileName = "skirmish_event.json";
        static string StoreDir
        {
            get
            {
                return string.IsNullOrEmpty(OverrideDir)
                     ? System.IO.Path.Combine(CardPresentation.SaveRoot.Path, "WarpforgeSkirmishEvent")
                     : OverrideDir;
            }
        }
        /// <summary>本地活动存档路径。</summary>
        public static string StorePath { get { return System.IO.Path.Combine(StoreDir, StoreFileName); } }
        static bool StoreOn
        {
            get { return !string.IsNullOrEmpty(OverrideDir) || (Application.isPlaying && !Application.isBatchMode); }
        }

        static bool _localLoaded;
        static LocalEventState _localState;

        static LocalEventState LocalState()
        {
            if (_localLoaded && _localState != null) return _localState;
            _localLoaded = true;
            _localState = new LocalEventState();
            if (!StoreOn) return _localState;
            try
            {
                var path = StorePath;
                if (!System.IO.File.Exists(path)) return _localState;
                var dto = JsonUtility.FromJson<LocalEventState>(System.IO.File.ReadAllText(path));
                if (dto == null || dto.version != 1)
                {
                    Debug.LogWarning("[SkirmishLocal] 本地活动存档不可读/版本不认识（" + path + "）⇒ 按全新开始（已领 0 档）");
                    return _localState;
                }
                dto.collected = Mathf.Clamp(dto.collected, 0,LineCount);
                _localState = dto;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SkirmishLocal] 读本地活动存档失败（" + StorePath + "）：" + e.Message + " ⇒ 按全新开始（已领 0 档）");
                _localState = new LocalEventState();
            }
            return _localState;
        }

        /// <summary>把当前 `collected` 落盘（StoreOn 为假 ⇒ 只在内存，返回 false 不出错）。</summary>
        public static bool SaveLocalState()
        {
            var st = LocalState();
            if (!StoreOn) return false;
            try
            {
                var path = StorePath;
                var dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllText(path, JsonUtility.ToJson(st, true));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[SkirmishLocal] 本地活动存档写盘失败（" + StorePath + "）：" + e.Message + " ⇒ 本次已领只在内存里（关游戏会丢）");
                return false;
            }
        }

        /// <summary>自检用：忘掉内存缓存（下次按盘重新读）。</summary>
        public static void ReloadLocalStateForTest() { _localLoaded = false; _localState = null; }
        /// <summary>自检用：当前内存里已领档数。</summary>
        public static int LocalCollectedForTest { get { return LocalState().collected; } }
        /// <summary>自检用：直接设置已领档数（只改内存，不落盘）。</summary>
        public static void SetLocalCollectedForTest(int collected) { LocalState().collected = Mathf.Clamp(collected, 0, LineCount); }
        /// <summary>自检用：删掉本地活动存档并复位内存。</summary>
        public static void DeleteLocalStateForTest()
        {
            _localLoaded = true; _localState = new LocalEventState();
            if (!StoreOn) return;
            try { if (System.IO.File.Exists(StorePath)) System.IO.File.Delete(StorePath); }
            catch (Exception e) { Debug.LogWarning("[SkirmishLocal] 删本地活动存档失败（" + StorePath + "）：" + e.Message); }
        }

        /// <summary>数出真实小冲突胜场（`BattleLogData.All` 里 `Mode=="Skirmish"` 且 `Result==Victory`）。</summary>
        public static int CountLocalSkirmishWins(IList<CardPresentation.BattleLogData.Match> log)
        {
            if (log == null) return 0;
            int n = 0;
            for (int i = 0; i < log.Count; i++)
            {
                var m = log[i];
                if (m == null || m.Result != CardPresentation.BattleLogData.Outcome.Victory) continue;
                if (!string.Equals(m.Mode, "Skirmish", StringComparison.OrdinalIgnoreCase)) continue;
                n++;
            }
            return n;
        }

        /// <summary>本机当前小冲突胜场（读 `BattleLogData.All`）。</summary>
        public static int LocalWins() { return CountLocalSkirmishWins(CardPresentation.BattleLogData.All); }

        /// <summary>进度分 = 真实小冲突胜场 × `LocalPointsPerWin`。</summary>
        public static int LocalScoreOf(int wins) { return Math.Max(0, wins) * LocalPointsPerWin; }

        /// <summary>5 档奖励（每档 1 条，`RewardSpec.Id` = 钱包货币键）—— 供 `GenericScoreBarLine.ChestClicked` 预览。</summary>
        public static CampaignData.RewardSpec[] LocalRewardsOf(int tierIndex)
        {
            int i = Mathf.Clamp(tierIndex, 0, LineCount - 1);
            return new[] { new CampaignData.RewardSpec(LocalRewardCurrency[i], LocalRewardAmounts[i], 0) };
        }

        /// <summary>由（真实胜场, 已领档数）成 5 档 `GenericScoringMilestone[]`：阈值/奖励=内嵌配置；状态走原版 `FromScore` 规则。</summary>
        public static GenericScoringMilestone[] CreateLocalTable(int wins, int collected)
        {
            int score = LocalScoreOf(wins);
            var tbl = FromScore(score, LocalThresholds, Mathf.Clamp(collected, 0, LineCount));
            for (int i = 0; i < tbl.Length; i++) tbl[i].rewards = LocalRewardsOf(i);
            return tbl;
        }

        /// <summary>当前本地快照（一次算好：分/胜场/已领/表）。`Wins` 与 `Score` 同源。</summary>
        public sealed class LocalSnapshot
        {
            public int Wins, Score, Collected;
            public GenericScoringMilestone[] Table;
        }

        /// <summary>取当前本地离线小冲突活动快照（读 `BattleLogData.All` 真实胜场 + 本地存档已领数）。</summary>
        public static LocalSnapshot TakeLocalSnapshot()
        {
            int wins = LocalWins();
            int score = LocalScoreOf(wins);
            int collected = LocalState().collected;
            return new LocalSnapshot { Wins = wins, Score = score, Collected = collected, Table = CreateLocalTable(wins, collected) };
        }

        /// <summary>给定状态表里有没有 `Unlocked`（可领）。</summary>
        public static bool HasClaimable(GenericScoringMilestone[] table)
        {
            if (table == null) return false;
            for (int i = 0; i < table.Length; i++)
                if (table[i] != null && table[i].state == GenericScoringMilestoneState.Unlocked) return true;
            return false;
        }

        /// <summary>把当前可领档全部领掉：真发奖到 `Wallet`（Gold/Crystals，各自 `Wallet.Grant` 即落盘）+ 写本地已领档数。
        /// 没有可领档 ⇒ 返回 false 且不发任何东西。返回 true 时 `claimedNow` = 本次新领几档。</summary>
        public static bool TryClaimLocal(out int claimedNow, out int goldGained, out int crystalsGained)
        {
            claimedNow = 0; goldGained = 0; crystalsGained = 0;
            var st = LocalState();
            int wins = LocalWins();
            int score = LocalScoreOf(wins);
            int unlocked = 0;
            for (int i = 0; i < LocalThresholds.Length; i++) if (score >= LocalThresholds[i]) unlocked++;
            int from = Mathf.Clamp(st.collected, 0, LineCount);
            if (unlocked <= from) return false;
            for (int i = from; i < unlocked; i++)
            {
                string cur = LocalRewardCurrency[i];
                int amt = LocalRewardAmounts[i];
                if (amt <= 0 || string.IsNullOrEmpty(cur)) continue;
                CardPresentation.Wallet.Grant(cur, amt);       // ← 真发进本地钱包（持久由 Wallet 自己 Save）
                if (cur == CardPresentation.Wallet.KeyGold) goldGained += amt;
                else if (cur == CardPresentation.Wallet.KeyCrystals) crystalsGained += amt;
            }
            claimedNow = unlocked - from;
            st.collected = unlocked;
            SaveLocalState();
            Debug.Log("[SkirmishLocal] 领奖：本次新领 " + claimedNow + " 档（collected " + from + "→" + unlocked
                      + "），发放 gold+" + goldGained + " crystals+" + crystalsGained + "（🔶 本地离线活动自设计奖励）");
            return true;
        }

        static bool _localSaid;
        /// <summary>出声一次：屏幕上的进度来自本地离线模拟（真实胜场 + 内嵌阈值/奖励），不是官方活动。</summary>
        public static void LogLocalOnce(string who)
        {
            if (_localSaid) return;
            _localSaid = true;
            Debug.Log("[" + who + "] 小冲突记分条 = **本地离线活动模拟**（🔶 自己设计，非原版；`Shell/MilestoneLocalSimulation.cs`）："
                      + "进度分 = 本机真实小冲突胜场 × " + LocalPointsPerWin + "，阈值 [" + string.Join(",", LocalThresholds) + "]，"
                      + "奖励 [" + string.Join(",", LocalRewardAmounts) + "]，领奖走本地 Wallet。官方运营阈值/奖励不可得故自设。");
        }

        /// <summary>出声一次（每扇窗各一次没必要 ⇒ 全进程一次）：说明屏幕上那个 5 档表是**模拟的**。</summary>
        public static void LogOnce(string who)
        {
            if (_warned) return;
            _warned = true;
            Debug.LogWarning("[" + who + "] 记分条的 5 档里程碑用的是**本地模拟表**"
                           + "（`🔶 自己设计`，见 `Shell/MilestoneLocalSimulation.cs`）—— "
                           + "原版 `MilestoneScoreBar.Initialize` 的 `GenericScoringMilestone[]` 由 LiveOps 服务端下发，"
                           + "服务器已关服、本机 0 份活动数据 ⇒ 取值**镜像 prefab 出厂态**"
                           + "（score " + FactoryScore + " / state Unlocked / 进度 " + CurrentScore + "），"
                           + "⛔ 不是原版数据。");
        }

        /// <summary>自检用：清掉「已出声」标记。</summary>
        public static void ClearForTest() { _warned = false; }
    }
}
