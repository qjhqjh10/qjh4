// EventBadgeController.cs — 原版 `EventBadgeController : SingletonBehaviour<EventBadgeController>`（给「有活动角标的事件」建角标）。
//
// ============================ 判据（第一权威 = 反编译，本轮现读）============================
//   · `out_cpp2il_dev_ilspy/EventBadgeController.cs`（`Awake` 全文 160 行）
//   · `decomp_full/EventBadgeController.__c___Awake_b__0_0.c` = 谓词
//     `LiveOpsAssetUtility.GetComponentReference(e, 0x19 /*25 = EventComponentReferenceType.EventBadge*/) != null`
//   ⇒ `Awake()` 逐句：
//       `base.Awake();`
//       `foreach (e in LiveOpsManager.GetAllEvents().Where(e => GetComponentReference(e, EventBadge) != null)) {`
//           `ref = GetComponentReference(e, EventBadge); if (string.IsNullOrWhiteSpace(ref.AssetGUID)) continue;`
//           `badge = Instantiate(new ComponentReference<EventBadge>(GUID).Load(), transform);`
//           `badge.Initialize(e); }`
//
// ============================ 我们这边缺的两格（⛔ 别当成「已复刻」）============================
//   ① **GUID → prefab 的装载口**：原版走 Addressables（`ComponentReference<EventBadge>(GUID).Load()`）。
//      本仓没有 Addressables；**2026-11-04（B142-E34）三源复核**：离线 `assets_full` 按字段名 0 命中 · AssetRipper 导出只有脚本 ·
//      安卓 1.35.0 的 `UnityDataAssetPack.apk`（= 远端 Addressables 包，460 个引用脚本里 459 个可解析）722 个 `MonoScript` **无 `EventBadge`**
//      ⇒ 那个 prefab **本机拿不到**（它是活动组件 `EventComponents[25]` 的远端引用）。⇒ 这里建的是**没有视觉节点的逻辑壳**，并出声一次。
//   ② **数据侧当前恒 0**：本仓 `LiveOpsLocalCatalog` 的 13 份 SO 里**没有任何一份带 `Components[25]`**
//      （`EventBadge = 25` 只出现在枚举里）⇒ 本地跑起来**一个角标都不会建**（这是如实结果，不是 bug）。
//      判据 = `grep -c EventBadge Shell/LiveOpsLocalCatalog.cs` = 1（只有枚举那一行）。
//
// ============================ 🆕 会话453 · N-07b/N-07d 本地回落（🔶 自己设计（非原版））============================
//   prefab 不可得 / 目录无 `Components[25]` 这两件事**没有变** ⇒ 上面 ①② 仍如实：原版路径 `EnsureBadges()` 仍建逻辑壳（新档 0 个）。
//   为让「本地有可领活动奖励」在界面上看得见，另设一条**自设计**的本地回落角标（⛔ 不是原版 EventBadge prefab 的复刻）：
//     · 通知类型 = `LocalEventRewardBadge`（走 `Shell/BadgeNotifications.cs` 那一套 通知→聚合器→UiBadgeNotification 链）；
//     · provider = `LocalEventRewardBadgeProvider`（本文件尾部）：只读 `MilestoneLocalSimulation.TakeLocalSnapshot()`，
//       5 档里 `state == Unlocked`（够分且未领）的档数 > 0 ⇒ 每档发一条；0 档 ⇒ 不发；
//     · 渲染 = 主菜单 **REWARDS** 导航钮（左竖第 4 颗，0-based `idx = MainMenuRuntime.RewardsNavIndex = 3`，`NavItemShown(3) == true`）
//       ⚠️ 2026-12-27（会话455 · 用户口径）：奖励（Rewards）界面隐藏（`MainMenuRuntime.RewardsHidden = true` ⇒ `NavItemShown(3) == false`）⇒ 该钮整颗 `SetActive(false)`、不建命中区，
//       本回落角标的定义/provider 接线**保留但不再显示**（无处可见）；未删本地奖励逻辑，恢复 = `RewardsHidden` 改回 `false`。
//       上**原版就有**的 `Badge Highlight` + `OneText`（`UiBadgeNotification`，接线见 `MainMenuRuntime.NavBadgeDefs(3)`）—— 复用既有官方样式红点，不自造美术、
//       ⛔ 不改 `EventBadge.Bind(...)` 的 6 件契约 / 8 拍时间轴 / `ShowNotification` 的既有语义；
//     · 🔴 N-07d 更正（运行期实证 `_tmp_view/s453_accept/player_s453a.log`）：N-07b 原把定义/provider 挂在 **EVENT** 导航钮（左竖第 6 颗，`idx >= 5`），
//       但 EVENT 钮按 2026-10-24 口径在 `MainMenuRuntime.NavItemShown` 恒隐藏（节点 `SetActive(false)`、不建命中区）⇒ 挂那里的回落角标**永远画不出来**。
//       现改挂**可见的 REWARDS 钮**；隐藏的 EVENT 钮**保持隐藏**，它的定义表只留原口径 `EventNavBadge`（在期 Parent 活动），不再挂本回落。
//     · 聚合（判据 = `UiBadgeNotificationManager.GetCount`）：红点计数 = 对 `defs` **逐条求和**。REWARDS 原有的 `RewardsBadge`（useFilter `parentId=""`）
//       继续数 Missions / Campaign / Forge；`LocalEventRewardBadge` 是独立通知类型（直接派生 `BadgeNotification`，不是 `RewardsBadge` 子类）
//       ⇒ 只在 REWARDS 这颗上与原计数**相加**（合计 = 既有可领 + 本地可领档数），互不顶替；本地 0 档 ⇒ 贡献 0 ⇒ 既有红点计数/显隐逐值不变。
//     · 可领取后消失：`SkirmishEventWindow.CollectClicked` 成功领奖后调 `UiBadgeNotificationManager.Refresh()` → 广播 `LocalEventRewardBadge` →
//       REWARDS 钮的 `UiBadgeNotification.Recount()` → 本地档数降/归 0 ⇒ 可见的 REWARDS 红点计数减/灭（仍有其它可领时只减本地那部分）。
//     · ⚠️ 主菜单顶栏 `Shell/TopBar.cs` 只有齿轮/信箱/挑战/头像/资源条，**没有活动入口**；本地回落现在借的是 REWARDS 钮的原版红点位，
//       ⛔ 不冒充 TopBar Inbox 的未读邮件红点，也不动 `EventNavBadgeProvider` 的「在期 Parent 活动」口径。
//   ⛔ 不声称原版保真：原版 EventBadge prefab 节点树 / ToastNotifications 触发时序仍缺判据；这条只是本地可用的替代显现。
//   只读诊断：`EventBadgeController.LastCreatedCount/LastSource`（原版路径建了几个/来源与原因）+
//             `LocalEventRewardBadgeProvider.LastCreatedCount/LastSource/LastReason/LastClaimableTiers/...`（回落路径）。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版 `EventBadgeController`（单例）。⚠️ 原版基类是 `SingletonBehaviour&lt;T&gt;`；
    /// 本仓没有那个基类（`SingletonInitializableBehaviour&lt;T&gt;` 是**另一条**链：还要等 `OnInitializationComplete`）
    /// ⇒ 这里用最小静态单例，差异如实记在账 `日常_奖励` 第 12 行。</summary>
    public class EventBadgeController : MonoBehaviour
    {
        static EventBadgeController _instance;

        /// <summary>当前实例（没建过 = null）。</summary>
        public static EventBadgeController InstanceOrNull { get { return _instance; } }

        /// <summary>上一次 `EnsureBadges()` 建出几个（自检/诊断用）。</summary>
        public int LastBuiltForTest { get; private set; }

        // ---- 只读诊断（🆕 会话453 · N-07b）：原版路径最近一次 `EnsureBadges()` 建了几个逻辑壳 / 来源是什么（静态，探针无实例也能读）。
        //   ⚠️ 本机目录 13 份 SO 无 `Components[25]` ⇒ 这里通常 0 且来源写明「原版路径 0 个」；本地可见回落角标不在这里建，
        //   走 `LocalEventRewardBadgeProvider`（见文件头 N-07b/N-07d 段；宿主 = 可见的 REWARDS 导航钮 idx=3）。
        public static int LastCreatedCount { get; private set; }
        public static string LastSource { get; private set; } = "（尚未调用 EnsureBadges）";

        void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
            LastBuiltForTest = EnsureBadges();
        }

        /// <summary>原版 `Awake()` 的循环体（`base.Awake()` 之后那一段）。返回建了几个。</summary>
        public int EnsureBadges()
        {
            int n = 0;
            foreach (var evt in LiveOpsManager.GetAllEvents(false))
            {
                string guid = BadgeGuid(evt);
                if (string.IsNullOrEmpty(guid)) continue;          // 原版：谓词 `!= null` + `IsNullOrWhiteSpace(GUID) ⇒ continue`
                BuildBadge(evt);
                n++;
            }
            LastCreatedCount = n;
            LastSource = n > 0
                ? "LiveOpsLocalCatalog.Events 的 EventComponents[25] GUID（原版路径；prefab 不可得 ⇒ 逻辑壳）"
                : "无：LiveOpsLocalCatalog 13 份 SO 无 EventComponents[25] ⇒ 原版路径建 0 个（本地可见回落角标走 LocalEventRewardBadgeProvider，🔶 自己设计（非原版））";
            if (n > 0)
                Debug.LogWarning("[EventBadgeController] 建了 " + n + " 个角标的**逻辑壳** —— 🔴 视觉节点没绑："
                               + "EventBadge prefab 本机拿不到（2026-11-04 B142-E34 三源复核：离线 `assets_full` 字段名 0 命中 · "
                               + "AR 导出只有脚本 · 安卓 1.35.0 包 722 个 MonoScript 无 `EventBadge`）⇒ `Bind` 无节点可交（账 `日常/奖励` 第 12 行）");
            return n;
        }

        /// <summary>原版 `Instantiate(ComponentReference&lt;EventBadge&gt;(GUID).Load(), transform)` + `Initialize(e)`。
        /// ⚠️ 我们**Load 不了 prefab**（见文件头 ①）⇒ 只 `AddComponent` 建壳。返回建出来的件（自检口用）。</summary>
        EventBadge BuildBadge(ILiveOps evt)
        {
            var go = new GameObject("Event Badge (" + (evt.GetID() ?? "?") + ")");
            go.transform.SetParent(transform, false);
            var badge = go.AddComponent<EventBadge>();
            badge.Initialize(evt);                                  // id = evt.GetID()（判据与旁证 → EventBadge 文件头 ②）
            return badge;
        }

        /// <summary>该事件的 `EventComponents[EventBadge = 25]` 的 GUID（没有 ⇒ null）。
        /// 数据源 = `LocalLiveOpsEvent.Local.Components`（离线目录逐份照 SO 抄的 `KeyValuePair&lt;int,string&gt;[]`）。</summary>
        public static string BadgeGuid(ILiveOps evt)
        {
            var local = (evt as LocalLiveOpsEvent)?.Local;
            if (local?.Components == null) return null;
            for (int i = 0; i < local.Components.Length; i++)
                if (local.Components[i].Key == (int)LiveOpsComponentRef.EventBadge)
                    return local.Components[i].Value;
            return null;
        }

#if UNITY_EDITOR
        // ============================================================ 结构性自检钩子（B92_N6b）
        /// <summary>结构性自检（不依赖场景/资产）。返回**问题清单**，空 = 通过。
        /// <para>⚠️ 本机数据下 `BadgeGuid` 对 13 份 SO **恒 null**（如实），所以这里只核「判据链路在」。 </para></summary>
        public static System.Collections.Generic.List<string> SelfCheck()
        {
            var errs = new System.Collections.Generic.List<string>();
            var t = typeof(EventBadgeController);
            if (t.GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public) == null)
                errs.Add("缺 `Awake()`（原版有）");
            if (t.GetMethod("BadgeGuid") == null) errs.Add("缺 `BadgeGuid` 读口");
            if ((int)LiveOpsComponentRef.EventBadge != 25) errs.Add("`LiveOpsComponentRef.EventBadge` ≠ 25（判据：`GetComponentReference(e, 0x19)`）");
            int with25 = 0, total = 0;
            foreach (var e in LiveOpsLocalCatalog.Events)
            {
                total++;
                if (BadgeGuidForLocal(e) != null) with25++;
            }
            if (total == 0) errs.Add("离线活动目录是空的（`LiveOpsLocalCatalog.Events`）");
            // 如实记录：本地 13 份 SO 里带 EventBadge 组件引用的应为 0（若某天 >0，说明数据补上了，那条账要回头改）
            Debug.Log("[EventBadgeController] 自检：离线目录 " + total + " 份活动，其中带 `EventComponents[25]` 的 = " + with25);
            return errs;
        }

        static string BadgeGuidForLocal(LiveOpsLocalEvent e)
        {
            if (e?.Components == null) return null;
            for (int i = 0; i < e.Components.Length; i++)
                if (e.Components[i].Key == (int)LiveOpsComponentRef.EventBadge) return e.Components[i].Value;
            return null;
        }
#endif

        // ============================================================ 自检口（2026-11-04 · B142-E34）
        /// <summary>原版 `Awake()` 循环体的**单次**（`BuildBadge`）。生产路径当前恒 0 次
        /// （离线目录 13 份 SO 无一带 `EventComponents[25]`）⇒ 自检只能直接调这里。
        /// <para>⚠️ 建出来的仍是**逻辑壳**：视觉节点（`notificationHolder` 等 6 个）**仍为 null** ——
        /// 原版靠 prefab 序列化给，而该 prefab 本机拿不到（三源证据见文件头 ①）⇒ 自检里那条「视觉节点非空」
        /// 只对 `EventBadge.Bind(...)` 这个**口本身**成立（用替身对象验），⛔ 不是「已复刻视觉」。</para></summary>
        public EventBadge BuildBadgeForTest(ILiveOps evt) { return BuildBadge(evt); }
    }

    // ============================================================ 🆕 会话453 · N-07b/N-07d 本地回落角标（🔶 自己设计（非原版））
    //   ⛔ 不是原版 `EventBadge` prefab / `EventBadgeController.Awake` 的复刻。它是本机可用的**替代显现**：
    //   复用工程里已复刻的「通知 → UiBadgeNotificationManager → UiBadgeNotification（Badge Highlight + OneText）」红点链，
    //   在**REWARDS 导航钮**（左竖第 4 颗，`idx = MainMenuRuntime.RewardsNavIndex = 3`）上显示「本地可领未领的活动奖励档数」，
    //   由 `UiBadgeNotificationManager.GetCount` 与 REWARDS 原有 `RewardsBadge` 聚合计数（Missions/Campaign/Forge）逐条求和。
    //   🔴 N-07d：原 N-07b 挂在 EVENT 钮（idx 5）—— 那颗恒隐藏（`NavItemShown(5)==false`）⇒ 已移到 REWARDS 钮；EVENT 钮保持隐藏。
    //   ⚠️ 2026-12-27（会话455 · 用户口径）：奖励界面隐藏（`MainMenuRuntime.RewardsHidden = true`）⇒ REWARDS 钮也隐藏，本回落角标**不显示**
    //      （provider 与定义保留、只读无害；恢复 = `RewardsHidden` 改回 `false`）。见 `MainMenuRuntime.NavBadgeDefs(3)`。
    //   判据与边界 → `EventBadgeController.cs` 文件头「N-07b/N-07d 本地回落」段。

    /// <summary>🔶 自己设计（非原版）：本地活动奖励回落角标的通知类型（一条 = 一档够分且未领的本地小冲突里程碑奖励）。
    /// ⛔ 不是原版 `EventBadge`/`ToastNotificationHandler` 的通知；原版那类由 LiveOps 事件实例驱动，本地无数据。
    /// ⛔ 直接派生 <see cref="BadgeNotification"/>（不是 `RewardsBadge` 子类）：只被 REWARDS 钮的 `LocalEventRewardBadge` 定义计数，
    /// 不混进 Missions/Campaign/Forge 等页签的 `RewardsBadge` 过滤定义。</summary>
    public sealed class LocalEventRewardBadge : BadgeNotification { }

    /// <summary>🔶 自己设计（非原版）：本地活动奖励回落 provider（只读本地状态，确定性触发）。
    /// <para>**规则**：读 <see cref="CardPresentation.ScoreBars.MilestoneLocalSimulation.TakeLocalSnapshot"/>（会话452 的本地离线
    /// 小冲突活动模拟：进度分 = 本机真实小冲突胜场 × 10，5 档阈值/奖励为内嵌自设计配置，已领档数落本机存档）；
    /// 5 档表里 `state == GenericScoringMilestoneState.Unlocked`（分已够、尚未领）的档数 = N：</para>
    /// <list type="bullet">
    /// <item>N &gt; 0 ⇒ 发 N 条 <see cref="LocalEventRewardBadge"/> ⇒ **REWARDS 导航钮**（左竖第 4 颗，idx=3；⚠️ 2026-12-27 起按 `RewardsHidden` 隐藏 ⇒ 角标不显示，恢复后此条成立）红点计数 = REWARDS 原有聚合计数 + N（`UiBadgeNotification.Show()`）；</item>
    /// <item>N == 0（新档/未达第一档/已全部领完）⇒ 一条都不发 ⇒ 本地贡献 0（REWARDS 红点只剩原有 Missions/Campaign/Forge 计数；都为 0 才隐藏），**不编提示**；</item>
    /// <item>读状态异常 ⇒ 当 0 条处理并出声，不编提示。</item>
    /// </list>
    /// <para>⛔ 只读：不写存档/钱包/账本、不发奖（发奖仍只在 `SkirmishEventWindow.CollectClicked → TryClaimLocal`）、不联网；
    /// ⛔ 不触碰 `EventNavBadgeProvider`（在期 Parent 活动那条原口径），两者是不同的通知类型、互不计数。</para>
    /// <para>只读诊断（静态，供探针/自检在登记后读）：<see cref="LastCreatedCount"/>（最近一次发出的通知条数 =
    /// 回落角标计数）、<see cref="LastSource"/>、<see cref="LastReason"/>、<see cref="LastClaimableTiers"/>、
    /// <see cref="LastWins"/>/<see cref="LastScore"/>/<see cref="LastCollected"/>、<see cref="Evaluations"/>。</para></summary>
    public sealed class LocalEventRewardBadgeProvider : INotificationProvider
    {
        /// <summary>数据源标签（诊断/日志用）。</summary>
        public const string SourceLabel = "MilestoneLocalSimulation.TakeLocalSnapshot（本地小冲突活动模拟；🔶 自己设计（非原版），非官方 LiveOps 数据）";

        /// <summary>口径摘要（诊断/日志用）。⚠️ 2026-12-27（会话455 · 用户口径）：奖励界面隐藏（`MainMenuRuntime.RewardsHidden = true`）⇒
        /// 宿主 REWARDS 导航钮整颗 `SetActive(false)`、不建命中区 ⇒ 本回落角标**不显示、点不到**；定义/provider 只读保留，恢复 = `RewardsHidden` 改回 `false`。</summary>
        public const string RuleNote =
            "🔶 自己设计（非原版）：本地回落角标的设计宿主 = REWARDS 导航钮（左竖第 4 颗，idx=3；EVENT 钮仍隐藏；2026-12-27 起 RewardsHidden=true ⇒ 该钮隐藏、角标不显示）只读 MilestoneLocalSimulation 快照；" +
            "计数 = 5 档里 state==Unlocked（够分且未领）的档数与 REWARDS 原有 RewardsBadge 聚合计数相加；>0 亮并显示合计，本地 0 档贡献 0；不写存档/不声称原版 EventBadge prefab";

        public Type NotificationType { get { return typeof(LocalEventRewardBadge); } }
        public IEnumerable<INotificationProvider> ChildProviders { get { return null; } }

        // ---- 只读诊断（最近一次 CheckNotification 的结果快照；ResetDiagnosticsForTest 只清诊断，不动任何业务状态）----
        /// <summary>最近一次发出的通知条数（= 回落角标在聚合器里的计数）。</summary>
        public static int LastCreatedCount { get; private set; }
        /// <summary>最近一次取数来源。</summary>
        public static string LastSource { get; private set; } = "（尚未求值）";
        /// <summary>最近一次求值原因/结果（中文一句话，诊断/日志用）。</summary>
        public static string LastReason { get; private set; } = "（尚未求值）";
        /// <summary>最近一次快照里的可领未领档数（正常时 == <see cref="LastCreatedCount"/>）。</summary>
        public static int LastClaimableTiers { get; private set; }
        public static int LastWins { get; private set; }
        public static int LastScore { get; private set; }
        public static int LastCollected { get; private set; }
        /// <summary>provider 被聚合器求值的累计次数。</summary>
        public static int Evaluations { get; private set; }
        public static string LastEvaluatedUtc { get; private set; }

        static int _lastLoggedCount = -1;

        /// <summary>自检用：清掉诊断快照（只动本类静态诊断字段，不碰活动/账本/存档）。</summary>
        public static void ResetDiagnosticsForTest()
        {
            LastCreatedCount = 0; LastClaimableTiers = 0; LastWins = 0; LastScore = 0; LastCollected = 0;
            Evaluations = 0; LastEvaluatedUtc = null;
            LastSource = "（尚未求值）"; LastReason = "（尚未求值）"; _lastLoggedCount = -1;
        }

        /// <summary>数一张里程碑表里 `state == Unlocked`（够分且未领）的档数；null/空表 ⇒ 0。
        /// 纯只读；状态口径直接用 <see cref="CardPresentation.ScoreBars.MilestoneLocalSimulation"/> 的表（不另算阈值）。</summary>
        public static int CountClaimable(GenericScoringMilestone[] table)
        {
            if (table == null) return 0;
            int n = 0;
            for (int i = 0; i < table.Length; i++)
                if (table[i] != null && table[i].state == GenericScoringMilestoneState.Unlocked) n++;
            return n;
        }

        /// <summary>聚合器调用口：按当前本地快照发 0..N 条 <see cref="LocalEventRewardBadge"/>（N = 可领未领档数）。</summary>
        public IEnumerable<BadgeNotification> CheckNotification()
        {
            var emitted = new List<BadgeNotification>();
            int claimable = 0, wins = 0, score = 0, collected = 0;
            string reason;
            try
            {
                var snap = CardPresentation.ScoreBars.MilestoneLocalSimulation.TakeLocalSnapshot();
                if (snap != null)
                {
                    wins = snap.Wins; score = snap.Score; collected = snap.Collected;
                    claimable = CountClaimable(snap.Table);
                }
                if (claimable > 0)
                {
                    for (int i = 0; i < claimable; i++) emitted.Add(new LocalEventRewardBadge());
                    reason = "本地小冲突活动有可领未领 " + claimable + " 档（小冲突胜场 " + wins + " ⇒ 进度分 " + score
                             + "，已领 " + collected + "/" + CardPresentation.ScoreBars.MilestoneLocalSimulation.LineCount
                             + "）⇒ 发 " + claimable + " 条（回落角标亮，计数 " + claimable + "）";
                }
                else
                {
                    reason = "本地小冲突活动没有可领未领档（小冲突胜场 " + wins + " ⇒ 进度分 " + score + "，已领 " + collected
                             + "/" + CardPresentation.ScoreBars.MilestoneLocalSimulation.LineCount
                             + "；未达下一档或已全部领取）⇒ 不发（回落角标隐藏）";
                }
            }
            catch (Exception e)
            {
                emitted.Clear(); claimable = 0;
                reason = "读本地小冲突活动快照失败：" + e.GetType().Name + "：" + e.Message + " ⇒ 不发（回落角标隐藏，不编提示）";
                Debug.LogWarning("[LocalEventRewardBadgeProvider] " + reason);
            }

            LastCreatedCount = emitted.Count;
            LastClaimableTiers = claimable;
            LastWins = wins; LastScore = score; LastCollected = collected;
            LastSource = SourceLabel;
            LastReason = reason;
            LastEvaluatedUtc = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
            Evaluations++;
            if (LastCreatedCount != _lastLoggedCount)
            {
                _lastLoggedCount = LastCreatedCount;
                Debug.Log("[LocalEventRewardBadgeProvider] " + RuleNote + "；当前：" + reason + "；来源：" + SourceLabel + "。");
            }
            return emitted;
        }
    }
}
