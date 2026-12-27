// AllianceTrophyModel.cs — 联盟奖杯的**本地模型**（原版 `AllianceTrophy` / `AllianceTrophyData` 的本地半边）
//
// ============================ 判据（逐个方法体可读）============================
// · `AllianceTrophy.CurrentTier`（`AllianceTrophy.cs:97`，getter 可读）：
//       `Math.Max(save.tier, Enumerable.Count(challenge.rewards, r => r.targetValue <= save.groupScore))`
//   ⇒ 当前档 = **已达成里程碑数**，且**不低于**存档里记过的档（`save.tier` 是服务端记的最高档）。
// · `AllianceTrophy.GetTargetMilestone()`（`:228`）：
//       `var m = Enumerable.ElementAtOrDefault(challenge.rewards, CurrentTier)`；取不到 ⇒ `Enumerable.Last(rewards)`。
// · `AllianceTrophy.GetCurrentStatus()`（`:270`）：`new GroupBadge { trophy = Data, tierLevel = CurrentTier }`。
// · `AllianceTrophyData` 字段（`AllianceTrophyData.cs` 现读）：`id / title / description / challenge(MissionChallenge) /
//   keepPointsOnLeave / hideIfNotAchieved / dontShowProgress / reward(LoadableReference<AllianceBadge>)`。
// · `MissionChallenge.rewards` 其实是 **`ChallengeMilestone[]`**（字段名 historical）：每项
//   `{ difficulty, targetValue, rewards[] }` —— **`targetValue` 就是里程碑阈值**。
//
// ============================ 本地能做 / 不能做 ============================
// ✅ 本地能做（本文件）：档位换算、目标里程碑、状态（trophy + tierLevel）、可见性（`hideIfNotAchieved`）、
//    「进度变了重算档」这一条订阅语义的本地等价（`OnProgress`）。
// ❌ 仍是服务器：**`save.groupScore`（公会总分）与 `save.tier`（服务端记住的最高档）** —— 原版从
//    `AllianceTrophySave`（公会存档，PlayFab Groups 下发）拿；本地没有 ⇒ `WhyNoGroupScore`，
//    默认 0，由 `SetScoreForTest` / 将来的真数据入口注入。
// ❌ **奖杯定义（官方真值）**：本地只有 **1 份**原版 SO `Default_Trophy.asset`
//    （`assetripper_out/ExportedProject/Assets/MonoBehaviour/Default_Trophy.asset`，`challengeType 2`、
//     `targetValue 0`、`targetId Default_Badge`）—— 成套的 `AllianceTrophyData` SO **不在本地**
//    （`assets_full` 只有奖杯**图**：`bundle_alliancesbadgesimages_assets_all/Sprite/Alliance_Trophies_*.json`）。
//
// ============================ 🆕 会话451：离线占位奖杯集（🔶 自己设计/离线占位，非官方真值） ============================
//   会话450 口径：官方活动/奖杯这类纯运营数据关服后查不到，假服务器回包里的自设计值只能当**离线行为参考**、不得冒充官方。
//   假服务器 `E:/warpforge/05_工具/server/tools/add_all_configs.py:743-812, ~897+` 的 `AlliancesConfig.trophies` 为了让原版
//   奖杯页有内容，自设计了 **14 条**：`Default_Trophy`（原版 SO）+ `Trophy_1..13`（13 个阵营奖杯占位：id↔army 是标题语义软判据、
//   里程碑一律 `[10,25,50]`、奖励一律 `Default_Badge`、描述借 `Default_Trophy` 的描述词条——源码注释自注「兜底、不是判据」）。
//   用户 2026-12-27 口径：假服务器/离线 mod 有设计、原版客户端有真实消费点的，照它机制补齐并标 🔶。
//   ⇒ `EnsureDefaultDefs()`（= 假服务器同款 `AlliancesConfig.trophies` 的本地投影）装 **Default_Trophy（官方 SO 映射）
//      + 13 条 `IsOfflinePlaceholder=true` 的占位定义**；标题词条用官方 13 语言表里真实存在的
//      `SocialMenu/Alliances/Trophy/Trophy_1..13`（Honoured Company…Wolves of Fenris），其余数值/描述是 🔶 占位、不是官方真值。
//   🆕 会话453（N-08b）：假服务器现行模板把 13 条 reward 全指 `Default_Badge` ⇒ 驱动原版时 13 格同图。本地另有官方
//      **`AllianceBadge` 资产 16 份**（`bundle_cosmeticsso_assets_all` 实读；13 枚 `*_Forge_Badge` 的 `cardArmy` 与占位 army 一一对应）。
//      复刻**只在离线占位定义上**把 `RewardBadgeId` 改为该阵营官方 Forge 徽章 id（`AllianceBadgeArt.TryGetForgeBadgeIdForArmy`，🔶 自己设计的
//      占位映射：官方图是真的、官方「哪枚奖杯发哪枚徽章」的关系仍查不到）。官方 `Default_Trophy` 不变；描述仍借 Default 词条，
//      但 `TrophyInfoPopup` 对占位条目追加 `OfflinePlaceholderNotice`（明示非官方/占位），安装时也打一行日志。
//   ⇒ 原版 `AllianceTrophiesView.Draw` 的计数语义一并归位：**格子数 = 可见定义数**（`VisibleCountOrMinusOne`），
//      **页头「You have achieved N trophies!」的 N = 其中 `CurrentTier > 0` 的枚数**（`AchievedVisibleCount`；旧实现两者共用
//      可见数，只因当时只有 Default 一条而恰好相等）。假服务器占位下 14 格可见、只有 Default 已达成（tier=1）⇒ 页头仍是单数 1。
//   ⇒ 本地无真实 `groupScore/tier`（服务器下发）⇒ 占位的 13 枚都停在第 0 档（进度 0/10）；不伪造进度。
//   ⇒ 若日后拿到原版 16 套 `AllianceTrophyData` SO，以原版定义覆盖本占位集（`SetDefsForTest` 或改 `EnsureDefaultDefs`）。
//   空表时（未入盟/复位后）`BuildTrophyRows` 仍退回原来的 `SocialData.AllianceTrophies` 计数（**行为不变**）。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>一个奖杯的定义（= 原版 `AllianceTrophyData` 的本地最小等价）。
    /// `MilestoneTargets` = `MissionChallenge.rewards[i].targetValue`。</summary>
    public sealed class AllianceTrophyDef
    {
        public string Id;
        public string TitleTerm;          // 原版 `title`（LocalizedLabel → 词条 key）
        public string DescTerm;           // 原版 `description`
        public int[] MilestoneTargets;    // 升序（原版表就是升序；本类不排序、按原顺序用）
        public string RewardBadgeId;      // 原版 `reward`（AllianceBadge 的 id）
        public bool KeepPointsOnLeave;    // 原版 `keepPointsOnLeave`
        public bool HideIfNotAchieved;    // 原版 `hideIfNotAchieved`
        public bool DontShowProgress;     // 原版 `dontShowProgress`
        /// <summary>🆕 **2026-10-25（N9 · 账 73/76/89）**：原版 `AllianceTrophy.IsFeatured` ——
        /// `AllianceTrophiesView.Draw` **只对 `IsFeatured` 为真的那一枚**调 `ToggleSelected` 点亮描边
        /// （判据 `AllianceTrophiesView__Draw.c:192-196`）。⚠️ 本地没有可读的真值 ⇒ 默认 `false`。</summary>
        public bool IsFeatured;
        /// <summary>🆕 会话451：🔶 离线占位定义（照假服务器自设计的 `AlliancesConfig.trophies` 投影；不是原版 SO 真值）。`Default_Trophy` 为 false。</summary>
        public bool IsOfflinePlaceholder;
        /// <summary>🆕 会话451：占位挑战的 `GamesPlayed.army`（原版 `CardArmy` 枚举数值：10 UM / 20 ORK / …；仅占位定义带值）。</summary>
        public int Army;
    }

    /// <summary>一个奖杯的进度态（= 原版 `AllianceTrophySave` 的那两个字段）。</summary>
    public struct AllianceTrophyState
    {
        public int GroupScore;   // 公会总分（服务器下发）
        public int SavedTier, PlayerScore;   // SavedTier = 服务端记住的最高档（原版 `AllianceTrophySave.tier` +0x40）· PlayerScore = 原版 `AllianceTrophySave.playerScore`（+0x3c，`RewardService.CollectSingleReward` 里写死 1）
    }

    /// <summary>联盟奖杯本地模型（档位换算 / 目标里程碑 / 可见性）。</summary>
    public static class AllianceTrophyModel
    {
        public const string WhyNoGroupScore =
            "判据不可及：`save.groupScore` / `save.tier` 来自公会存档 `AllianceTrophySave`" +
            "（PlayFab Groups 下发，离线无）；本类默认全是 0，由 `SetScoreForTest` 或将来真数据入口注入";

        public const string WhyNoDefs =
            "本地只有 1 份模板 `Default_Trophy.asset`；成套 `AllianceTrophyData` SO 不在本地" +
            "（assets_full 只有奖杯图）⇒ `Defs` 默认空，行为退回 `SocialData.AllianceTrophies` 计数";

        static AllianceTrophyDef[] _defs = Array.Empty<AllianceTrophyDef>();
        static readonly Dictionary<string, AllianceTrophyState> _states =
            new Dictionary<string, AllianceTrophyState>();
        static bool _warnedDefs;

        public static AllianceTrophyDef[] Defs { get { return _defs; } }
        public static bool HasDefs { get { return _defs != null && _defs.Length > 0; } }

        // ============================================================ 🆕 2026-12-26（会话446 · 联盟离线 S2 / 审计 S4.1）
        // 原版唯一一份在本地可得的奖杯定义 = `d:/2/tools/assetripper_out/ExportedProject/Assets/MonoBehaviour/Default_Trophy.asset`
        // 实读：id Default_Trophy · title `SocialMenu/Alliances/Trophy/Default_Trophy` · description
        // `SocialMenu/Alliances/Trophies/Default_Trophy/Description` · challenge = ConstantChallenge(targetValue 0) ⇒
        // rewards = [ { difficulty 0, targetValue 0, rewards [] } ] ⇒ MilestoneTargets = { 0 } · keepPointsOnLeave 0 ·
        // hideIfNotAchieved 0 · dontShowProgress 0 · reward targetId `Default_Badge`。
        // `IsFeatured`：本地定义表只有这一枚 ⇒ 默认选中它（`AllianceTrophiesView.Draw` 对 IsFeatured 的那枚 ToggleSelected）。
        // ⚠️ 其余 15 套 `AllianceTrophyData` SO / 里程碑 / 奖励档位本地查不到 ⇒ **不编**（Defs 只有这一条）。
        // 安装时机：只在「已入盟」的刷新路径（`SocialData.EnsureAllianceTrophyDefaults`）—— 未入盟时定义表保持空，
        // 旧自检（`AllianceTrophyModel.ResetForTest` 后按 `VisibleCountOrMinusOne == -1` 退回计数）的语义不被扰动。
        public const string DefaultTrophyId = "Default_Trophy";
        /// <summary>🆕 会话451：离线占位定义条数（`Trophy_1..13`；照假服务器 `AlliancesConfig.trophies` 的自设计占位，🔶 非官方真值）。</summary>
        public const int OfflinePlaceholderCount = 13;
        /// <summary>自动装上的定义总数 = 1 条原版 SO + 13 条离线占位。</summary>
        public const int OfflineDefCount = OfflinePlaceholderCount + 1;
        /// <summary>占位定义借用的描述词条（假服务器配置同款：`Trophy_1..13` 本地没有独立描述词条，借 `Default_Trophy` 的描述**兜底**，不是判据）。</summary>
        public const string OfflinePlaceholderDescTerm = "SocialMenu/Alliances/Trophies/Default_Trophy/Description";
        /// <summary>🆕 会话453（N-08b）：13 条离线占位奖杯的详情弹窗（`TrophyInfoPopup`）追加的 🔶 边界说明（自拟中文，不是官方词条）。
        /// 明示：定义/数值/描述是离线占位、非官方；徽记只是按阵营借官方 Forge 徽章图，不冒充官方奖杯奖励表。</summary>
        public const string OfflinePlaceholderNotice = "【离线占位·非官方】官方未提供此奖杯的独立定义；描述借自默认奖杯，徽记图按阵营取该阵营官方 Forge 徽章作占位，并非官方奖杯奖励表。";
        static bool _loggedPlaceholderProjection;
        /// <summary>🔶 假服务器占位 `Trophy_1..13` 的 `GamesPlayed.army`（`add_all_configs.py` 2026-11-07 B168 S3 软判据映射：标题语义 ↔ 阵营，不是字段级官方判据）。</summary>
        public static readonly int[] OfflinePlaceholderArmies = { 10, 50, 20, 60, 40, 30, 80, 70, 90, 100, 110, 120, 130 };
        /// <summary>假服务器占位里程碑（三条 `[10,25,50]`；🔶 自设计，非官方阈值）。</summary>
        public static readonly int[] OfflinePlaceholderMilestones = { 10, 25, 50 };
        /// <summary>定义表是不是由 <see cref="EnsureDefaultDefs"/> 自动装上的（测试复位只撤这一种，不撤自检注入的）。</summary>
        public static bool DefaultDefsAutoInstalled { get; private set; }

        /// <summary>装「原版可得 + 离线占位」定义集（幂等；已有任何定义 ⇒ 不覆盖、返回 false）。
        /// <para>🆕 会话451：= 离线假服务器 `AlliancesConfig.trophies` 的 14 条投影 —— 第 1 条 `Default_Trophy` 来自原版 SO 实读；
        /// 其后 13 条 `Trophy_1..13` 是 **🔶 离线占位**（`IsOfflinePlaceholder=true`，标题用官方词条表里存在的
        /// `SocialMenu/Alliances/Trophy/Trophy_N`，里程碑 `[10,25,50]`、奖励 = 🔶 该占位阵营的官方 Forge 徽章 id（见 `AllianceBadgeArt.TryGetForgeBadgeIdForArmy`；假服务器现行模板写 `Default_Badge`）、`keepPointsOnLeave=true`、
        /// `hideIfNotAchieved=false`、`dontShowProgress=false`、`IsFeatured=false` 全照假服务器配置；不是官方数值）。</para>
        /// <para>只给假服务器配置里那 13 条做占位：`Trophy_SM2` / `Trophy_UMRF2`（官方词条存在但假服务器配置未列）不装。</para></summary>
        public static bool EnsureDefaultDefs()
        {
            if (_defs != null && _defs.Length > 0) return false;
            var list = new List<AllianceTrophyDef>(OfflineDefCount);
            list.Add(new AllianceTrophyDef
            {
                Id = DefaultTrophyId,
                TitleTerm = "SocialMenu/Alliances/Trophy/Default_Trophy",
                DescTerm = "SocialMenu/Alliances/Trophies/Default_Trophy/Description",
                MilestoneTargets = new[] { 0 },
                RewardBadgeId = AllianceBadgeArt.DefaultBadgeId,
                KeepPointsOnLeave = false, HideIfNotAchieved = false, DontShowProgress = false, IsFeatured = true,
                IsOfflinePlaceholder = false, Army = 0,
            });
            for (int i = 0; i < OfflinePlaceholderCount; i++)
            {
                int n = i + 1;
                int army = OfflinePlaceholderArmies[i];
                // 🔶 自己设计（非原版 · N-08b）：占位奖杯的徽记图 = 该阵营的官方 Forge 徽章（SO 的 cardArmy 字段实证一一对应）。
                // 官方 Trophy_N.reward 真值查不到；这只是本地占位映射，UI 弹窗/日志都明示非官方。
                string badgeId;
                if (!AllianceBadgeArt.TryGetForgeBadgeIdForArmy(army, out badgeId))
                    badgeId = AllianceBadgeArt.DefaultBadgeId;   // 查不到阵营 Forge 徽章才回落到官方 Default（现有 13 阵营全命中）
                list.Add(new AllianceTrophyDef
                {
                    Id = "Trophy_" + n,
                    TitleTerm = "SocialMenu/Alliances/Trophy/Trophy_" + n,
                    DescTerm = OfflinePlaceholderDescTerm,   // 🔶 借用兜底（假服务器同款；不是 Trophy_N 的官方描述）
                    MilestoneTargets = (int[])OfflinePlaceholderMilestones.Clone(),
                    RewardBadgeId = badgeId,                 // 🔶 占位映射：官方 Forge 徽章图（不是假服务器模板的 Default_Badge；也不是官方奖杯奖励表）
                    KeepPointsOnLeave = true, HideIfNotAchieved = false, DontShowProgress = false, IsFeatured = false,
                    IsOfflinePlaceholder = true, Army = army,
                });
            }
            _defs = list.ToArray();
            for (int i = 0; i < _defs.Length; i++)
                _states[_defs[i].Id] = new AllianceTrophyState { GroupScore = 0, SavedTier = 0, PlayerScore = 0 };
            _warnedDefs = false;
            DefaultDefsAutoInstalled = true;
            if (!_loggedPlaceholderProjection)
            {
                _loggedPlaceholderProjection = true;
                var sb = new System.Text.StringBuilder();
                for (int i = 1; i < _defs.Length; i++)
                {
                    if (i > 1) sb.Append(" · ");
                    sb.Append(_defs[i].Id).Append("(army ").Append(_defs[i].Army).Append(")→").Append(_defs[i].RewardBadgeId);
                }
                Debug.Log("[AllianceTrophy] 装入 14 条定义：1 条官方 SO Default_Trophy + 13 条 🔶 离线占位 Trophy_1..13（非官方定义）。"
                        + "占位徽记 = 🔶 自己设计的占位映射，用各阵营官方 AllianceBadge Forge 图（非假服务器模板的 Default_Badge，也非官方奖杯奖励表）；"
                        + "描述借 Default_Trophy 并在详情弹窗标注离线占位。映射：" + sb);
            }
            return true;
        }

        /// <summary>撤掉自动装上的定义集（原版默认 + 13 条离线占位；测试复位 / 离盟后的模型复位；自检注入的定义不动）。</summary>
        public static void RemoveDefaultDefsIfAutoInstalled()
        {
            if (!DefaultDefsAutoInstalled) return;
            if (_defs != null)
                for (int i = 0; i < _defs.Length; i++) if (_defs[i] != null && !string.IsNullOrEmpty(_defs[i].Id)) _states.Remove(_defs[i].Id);
            _defs = Array.Empty<AllianceTrophyDef>();
            _warnedDefs = false;
            DefaultDefsAutoInstalled = false;
        }

        // ============================================================ 档位（1:1 复刻）
        /// <summary>= `AllianceTrophy.CurrentTier`：`Math.Max(SavedTier, 已达成里程碑数)`。
        /// 「已达成」= `milestone.targetValue &lt;= GroupScore`（原版谓词的比较方向可读）。</summary>
        public static int CurrentTier(AllianceTrophyDef def, AllianceTrophyState state)
        {
            if (def == null || def.MilestoneTargets == null) return Math.Max(0, state.SavedTier);
            int reached = 0;
            for (int i = 0; i < def.MilestoneTargets.Length; i++)
                if (def.MilestoneTargets[i] <= state.GroupScore) reached++;
            return Math.Max(Math.Max(0, state.SavedTier), reached);
        }

        /// <summary>= `AllianceTrophy.GetTargetMilestone()`：`ElementAtOrDefault(milestones, CurrentTier)`；
        /// 越界 ⇒ **最后一条**（原版 `Enumerable.Last`）。没有里程碑 ⇒ 返回 `int.MinValue`（调用方据此不画）。</summary>
        public static int TargetMilestone(AllianceTrophyDef def, AllianceTrophyState state)
        {
            if (def == null || def.MilestoneTargets == null || def.MilestoneTargets.Length == 0) return int.MinValue;
            int tier = CurrentTier(def, state);
            return tier < def.MilestoneTargets.Length
                ? def.MilestoneTargets[tier]
                : def.MilestoneTargets[def.MilestoneTargets.Length - 1];
        }

        /// <summary>= `AllianceTrophy.GetCurrentStatus()`：`(trophyId, tierLevel)`（原版 `GroupBadge` 那两个字段）。</summary>
        public static void CurrentStatus(AllianceTrophyDef def, AllianceTrophyState state,
                                         out string trophyId, out int tierLevel)
        {
            trophyId = def != null ? def.Id : null;
            tierLevel = CurrentTier(def, state);
        }

        /// <summary>`hideIfNotAchieved` 的本地判定（原版字段语义：一档都没到就整格不显示）。</summary>
        public static bool IsVisible(AllianceTrophyDef def, AllianceTrophyState state)
        {
            if (def == null) return false;
            if (!def.HideIfNotAchieved) return true;
            return CurrentTier(def, state) > 0;
        }

        /// <summary>`BuildTrophyRows` 用的格数：**有定义表 ⇒ 可见定义数**；没有 ⇒ `-1`（调用方退回旧计数）。</summary>
        public static int VisibleCountOrMinusOne
        {
            get
            {
                if (!HasDefs)
                {
                    if (!_warnedDefs) { _warnedDefs = true; Debug.Log("[AllianceTrophy] " + WhyNoDefs); }
                    return -1;
                }
                int n = 0;
                for (int i = 0; i < _defs.Length; i++)
                    if (IsVisible(_defs[i], StateOf(_defs[i]))) n++;
                return n;
            }
        }

        /// <summary>🆕 会话451：原版 `AllianceTrophiesView.Draw` 页头 «You have achieved N trophies!» 的 N —— 遍历奖杯列表，
        /// 对每枚先跳过 `hideIfNotAchieved` 且 0 分的，再按 `CurrentTier &gt; 0` 计数（ilspy `AllianceTrophiesView.cs:177-194` 的
        /// `allianceTrophy2 += (currentTier &gt; 0)`，`achievedTrophiesCount.text` 在 `:264-277` 用它选单数/复数词条）。
        /// 无定义表 ⇒ 返回 `-1`（调用方退回 `SocialData.AllianceTrophies`，与 `VisibleCountOrMinusOne` 同约定）。
        /// ⚠️ 与 `VisibleCountOrMinusOne`（= 网格格数 / 可见定义数）**不是同一个数**：装上 13 条离线占位后 14 格可见但只有 Default 达成。</summary>
        public static int AchievedVisibleCount
        {
            get
            {
                if (!HasDefs)
                {
                    if (!_warnedDefs) { _warnedDefs = true; Debug.Log("[AllianceTrophy] " + WhyNoDefs); }
                    return -1;
                }
                int n = 0;
                for (int i = 0; i < _defs.Length; i++)
                {
                    var d = _defs[i]; if (d == null) continue;
                    var s = StateOf(d);
                    if (!IsVisible(d, s)) continue;
                    if (CurrentTier(d, s) > 0) n++;
                }
                return n;
            }
        }

        /// <summary>`BuildTrophyRows` 的第 i 格对应哪个定义（**只数可见的**，与格数口径一致）。
        /// 越界 / 无定义表 ⇒ null（调用方按「无数据」处理）。</summary>
        public static AllianceTrophyDef VisibleAt(int index)
        {
            if (!HasDefs || index < 0) return null;
            int n = 0;
            for (int i = 0; i < _defs.Length; i++)
            {
                if (!IsVisible(_defs[i], StateOf(_defs[i]))) continue;
                if (n == index) return _defs[i];
                n++;
            }
            return null;
        }

        public static AllianceTrophyState StateOf(AllianceTrophyDef def)
        {
            AllianceTrophyState s;
            if (def != null && def.Id != null && _states.TryGetValue(def.Id, out s)) return s;
            return new AllianceTrophyState();
        }

        /// <summary>进度更新（= 原版 `AllianceTrophy.OnChallengeUpdate` 的本地等价：写分 → 重算档）。
        /// 返回 (旧档, 新档)；调用方可据此决定要不要重画那一格。</summary>
        public static void OnProgress(string trophyId, int groupScore, out int tierBefore, out int tierAfter)
        {
            var def = Find(trophyId);
            var st = StateOf(def);
            tierBefore = CurrentTier(def, st);
            st.GroupScore = Math.Max(0, groupScore);
            if (def != null && def.Id != null) _states[def.Id] = st;
            tierAfter = CurrentTier(def, st);
        }

        public static AllianceTrophyDef Find(string id)
        {
            if (string.IsNullOrEmpty(id) || _defs == null) return null;
            for (int i = 0; i < _defs.Length; i++)
                if (_defs[i] != null && _defs[i].Id == id) return _defs[i];
            return null;
        }

        // ============================================================ 自检 / 测试口
        public static void SetDefsForTest(AllianceTrophyDef[] defs)
        {
            _defs = defs ?? Array.Empty<AllianceTrophyDef>();
            _warnedDefs = false;
            DefaultDefsAutoInstalled = false;
        }

        public static void SetScoreForTest(string trophyId, int groupScore, int savedTier = 0)
        {
            _states[trophyId] = new AllianceTrophyState { GroupScore = Math.Max(0, groupScore), SavedTier = Math.Max(0, savedTier) };
        }

        public static void ResetForTest()
        {
            _defs = Array.Empty<AllianceTrophyDef>();
            _states.Clear();
            _warnedDefs = false;
            DefaultDefsAutoInstalled = false;
        }

        /// <summary>自检：**含一条灭自证**（阈值两侧必须换档；任何「恒返回同一档」的实现过不了）。</summary>
        public static bool SelfCheck(out string why)
        {
            why = null;
            ResetForTest();
            var def = new AllianceTrophyDef
            {
                Id = "selfcheck",
                MilestoneTargets = new[] { 100, 300, 600 },
                HideIfNotAchieved = true,
            };
            SetDefsForTest(new[] { def });

            SetScoreForTest(def.Id, 0);
            var s0 = StateOf(def);
            if (CurrentTier(def, s0) != 0) { why = "0 分应 0 档"; return false; }
            if (IsVisible(def, s0)) { why = "hideIfNotAchieved 且 0 档 ⇒ 不该可见"; return false; }
            if (TargetMilestone(def, s0) != 100) { why = "0 档的目标应是第一个里程碑 100"; return false; }

            SetScoreForTest(def.Id, 99);
            var s99 = StateOf(def);
            SetScoreForTest(def.Id, 100);
            var s100 = StateOf(def);
            // 🔴 灭自证：阈值两侧跨档
            if (CurrentTier(def, s99) == CurrentTier(def, s100))
            { why = "99 与 100 同档（档位没按 targetValue 比较）"; return false; }
            if (CurrentTier(def, s100) != 1) { why = "100 分应 1 档"; return false; }

            SetScoreForTest(def.Id, 300);
            var s300 = StateOf(def);
            if (CurrentTier(def, s300) != 2) { why = "300 分应 2 档"; return false; }
            if (TargetMilestone(def, s300) != 600) { why = "2 档的目标应是 600"; return false; }

            // 满档之后目标退化成最后一个（原版 ElementAtOrDefault 取不到 ⇒ Last）
            SetScoreForTest(def.Id, 9999);
            var sMax = StateOf(def);
            if (CurrentTier(def, sMax) != 3) { why = "超满分应到第 3 档（3 个里程碑）"; return false; }
            if (TargetMilestone(def, sMax) != 600) { why = "满档目标应为最后一条 600"; return false; }

            // SavedTier 是下界（原版 Math.Max(save.tier, reached)）
            var sSaved = new AllianceTrophyState { GroupScore = 0, SavedTier = 2 };
            if (CurrentTier(def, sSaved) != 2) { why = "SavedTier=2 应把档位托到 2"; return false; }

            // 空定义 ⇒ VisibleCount 返回 -1（调用方退回旧计数，不静默变成 0 格）
            ResetForTest();
            if (VisibleCountOrMinusOne != -1) { why = "空定义表应返回 -1"; return false; }

            ResetForTest();
            return true;
        }

        // ============================================================ 领取（追加区 · 2026-10-29 B97_W7 · 账 日常_奖励:680）
        /// <summary>= 原版 `RewardService.CollectSingleReward` 里「奖励是联盟奖杯 ⇒ 写存档三格」那一支。
        /// <para>判据（`d:/2/tools/decomp_full/RewardService__CollectSingleReward.c:120-126` 现读）：
        /// `save+0x38 = 1` · `save+0x3c = 1` · `save+0x40 = quantity`；偏移与 `AllianceTrophySave : ChallengeProgress`
        /// 的字段序逐格吻合（`groupScore 0x38 / playerScore 0x3c / tier 0x40`，见 `cpp2il/out_cpp2il_dev_ilspy/AllianceTrophySave.cs`）。</para>
        /// <para>🔴 三格全是**硬赋**（`= 1` / `= 1` / `= quantity`），⛔ 不是 `+=`、也不是取 max。</para>
        /// <para>原版是 `Enumerable.FirstOrDefault(trophies, x => x.Data.GetID() == 奖励.GetID())` —— **命中才写**，
        /// 找不到那件奖杯 ⇒ 三格都不动、也不报错 ⇒ 本表没有该 id 时返回 `false`（本类默认无定义表，见 `WhyNoDefs`）。</para></summary>
        public static bool MarkCollected(string trophyId, int quantity)
        {
            if (string.IsNullOrEmpty(trophyId)) return false;
            var def = Find(trophyId);
            if (def == null) return false;                          // 原版 FirstOrDefault 未命中：什么都不写
            var st = StateOf(def);
            st.GroupScore = 1;                                      // 原版 `.c:120`（+0x38）
            st.PlayerScore = 1;                                     // 原版 `.c:122`（+0x3c）
            st.SavedTier = quantity;                                // 原版 `.c:126`（+0x40）= 奖励数量
            _states[def.Id] = st;
            return true;
        }
    }
}
