// SocialOfflineStore.cs — 会话446 · D4 复刻外壳社交域：**离线社交本地仓库**（好友 / 聊天历史 / 频道禁言）
//
// ============================================================================
//  🔶 自己设计（非原版）：原版好友表、聊天历史、禁言标志全在 PlayFab / Photon（已关服）。
//  本文件是**离线本地模拟后端**（local authoritative simulation），不是线上服务：
//    · 好友  → SaveCenter `SaveKeys.FriendsData`（原版 key 名；payload 是本仓自己的 `{schema,friends[]}`）
//    · 聊天  → SaveCenter `_ours_SocialChat`（🔶 离线新增 key；按频道存整份历史，上限沿用 ChatCache 100 条/频道）
//    · 禁言  → SaveCenter `_ours_SocialLocalState`（🔶 离线新增 key；按频道模拟 IsBannedFromChat，默认全 false）
//    · 屏蔽  → 沿用 `ChatCache.BlockPlayer` / `SaveKeys.BlockedPlayers`（既有落盘，不改形状）
//    · 联盟  → 不归本类写：`EnsureLoaded` 末尾委托 `SocialData.EnsureAllianceLoaded()`（键 `_ours_AllianceState`，见 `SocialData.AllianceRuntime.cs`）
//  跨账号真实同步**没有做**，也不声称做了；E:/warpforge 的离线 mod 不是本实现的判据。
//
//  S0.2 合成种子（同样 🔶）：清数据新档第一次载入时，若盘上没有对应 key，则写入最小一组**明确标注
//  “（离线样例）”** 的合成数据：3 个好友（Connected / Away / Disconnected 各一）+ 2 条 Global 聊天。
//  它们不是真人、不是官方文案；只用来让原版「有消息才显示 ChatPreview」的机制在离线新档自然点亮。
//  用户删光好友后盘上文件仍在（空表）⇒ 不会重新播种；只有 `ResetForTest()` 清盘后才回到新档。
//  🆕 会话451 · 隔离入口：① 环境变量 `WF_REPLICA_SOCIAL_SEEDS=0|false|off|no` ⇒ 本进程不播任何合成样例（好友/聊天/联盟演示种子），
//  新档保持空表且不写这几份档；② `ClearSamples()` 从当前档只移除样例好友/样例消息（保留用户自己的数据）；③ 整档隔离根沿用
//  `WF_REPLICA_SAVE_ROOT`（会话447）；④ 进程内自检仍用 `BeginTestIsolation()` / `ResetForTest()`。
//  假服务器已关服，真实跨账号好友/聊天不在本层范围。
//
//  单表原则：离线好友表的**本体**是 `SocialData.LocalFriends`（本仓库所有读盘/落盘/增删只碰它）；UI/读口读 `SocialData.Friends`。
//  🆕 会话453（🔶 自有云好友桥 `SocialCloudFriendsBridge`）：云在线时 `SocialData.Friends` 读口切到桥的内存云叠加（只读、只来自服务器），
//  本地离线表 `LocalFriends` 原样保留、绝不写进云数据；叠加生效期间本仓库的同步离线写口（AddFriend / AddFriendByName / RemoveFriend /
//  SetFriendStatus）一律拒绝并如实返回失败；登出/降级/401/换号后读口自动回到本地离线表。聊天表 `SocialData.ChatMessages` 的语义不变；
//  本类只负责「从盘载入 → 填表」「表变后整份写回盘」。聊天入站/发送统一走 `TryPost`（去重→屏蔽→TryCacheMessage→落盘→通知）。
// ============================================================================
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 离线社交仓库（本地模拟后端，见文件头）。</summary>
    public static class SocialOfflineStore
    {
        // ============================================================ 存档 key
        /// <summary>🔶 离线新增：聊天历史（`_ours_` 前缀由 SaveKeys.IsKnown 直接放行，不改 51 条键表）。</summary>
        public const string ChatHistoryKey = SaveKeys.OursPrefix + "SocialChat";
        /// <summary>🔶 离线新增：本地社交状态（频道禁言标志）。</summary>
        public const string LocalStateKey = SaveKeys.OursPrefix + "SocialLocalState";
        public const int Schema = 1;

        /// <summary>合成样例的显式标记（好友名 / 聊天发信人都带它，界面上一眼可辨）。</summary>
        public const string SampleMark = "（离线样例）";

        // ============================================================ 🆕 会话451 · 合成种子的隔离入口
        /// <summary>环境变量：设为 `0` / `false` / `off` / `no` ⇒ **本进程不播任何合成样例**（好友 3 条、Global 聊天 2 条、
        /// 以及联盟的演示邀请/目录种子 —— 见 `SocialData.AllianceRuntime.cs` 的 `EnsureAllianceLoaded` 同读本属性）。
        /// 未设 / 空 / 其他值 = 默认开（保留会话441 审计 S0.2 的「新档有离线样例 ⇒ 原版有消息才显示 ChatPreview 的机制自然点亮」）。
        /// <para>用法：`WF_REPLICA_SOCIAL_SEEDS=0` 直接起 Player（或在测试进程里 `Environment.SetEnvironmentVariable` 后
        /// `ResetForTest()` + `EnsureLoaded()`）。典型场景：不想在真实档里看到任何合成好友/消息，或要做干净新档对照。</para>
        /// <para>配套：要连已有真实档也一并隔离，用会话447 已提供的整档隔离根 `WF_REPLICA_SAVE_ROOT=&lt;临时目录&gt;`（`SaveRoot.IsolationRoot`）；
        /// 只是清掉**已经写进当前档**的样例（保留用户自己加的好友/消息）用 <see cref="ClearSamples"/>。</para></summary>
        public const string SeedEnvVar = "WF_REPLICA_SOCIAL_SEEDS";

        static bool SeedsEnabledByEnvironment()
        {
            // 🆕 会话462（用户口径 · 原版离线无合成好友/聊天种子）：**生产默认不再播种**。
            //   只有显式 WF_REPLICA_SOCIAL_SEEDS=1/true/on/yes 才开（对照/旧自检用）；Editor 自检的 ResetForTest 另以 _seedForceForTest 保旧用例。
            string raw;
            try { raw = Environment.GetEnvironmentVariable(SeedEnvVar); } catch (Exception) { return false; }
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string v = raw.Trim().ToLowerInvariant();
            return v == "1" || v == "true" || v == "on" || v == "yes";
        }

        static bool _seedForceForTest;   // 🆕 会话462：仅 ResetForTest 置 true（旧自检要样例）；生产/新档默认 false 不播种

        /// <summary>此刻新档是否允许自动播合成样例：生产默认**关**（会话462）；只有显式 env 开，或 Editor 自检 ResetForTest + env 未显式关。
        /// 旧的「未设=默认开」已废止 —— 游客聊天入口改为隐藏，不再靠合成消息证明可点；账号档更不应带假好友/假消息。联盟演示种子同读此格。</summary>
        public static bool SampleSeedsEnabled
        {
            get
            {
                string raw = null; try { raw = Environment.GetEnvironmentVariable(SeedEnvVar); } catch { }
                bool explicitOff = !string.IsNullOrWhiteSpace(raw) && !SeedsEnabledByEnvironment();
                if (explicitOff) return false;
                if (SeedsEnabledByEnvironment()) return true;
                return _seedEnabled && _seedForceForTest;
            }
        }

        // ============================================================ 可序列化 DTO（JsonUtility）
        [Serializable]
        public class FriendRecord
        {
            public string id;
            public string name;
            public int status;      // ChatPlayerStatus：0 Default / 1 Disconnected / 2 Away / 3 Connected
            public bool online;
        }

        [Serializable]
        public class FriendsFile
        {
            public int schema = Schema;
            public List<FriendRecord> friends = new List<FriendRecord>();
        }

        [Serializable]
        public class ChatRecord
        {
            public int type = SocialData.ChatMessage.TypeMessage;
            public string channel;
            public string sender;
            public string time;
            public long timestampMs;
            public string locData;
            public string targetPlayer;
            public int translationStatus;
            public string text;
            public bool mine;
            public string playerId;
            public string avatarArt;
            public float height;
            public string translatedText;
            // 🔶 自己设计（非原版 · 服务器相关 · 会话453 自建云聊天桥）：追加在末尾、旧档缺省 0 / null（JsonUtility 缺字段留默认）⇒ 旧聊天档照读、本地消息照写为 0 / ""。
            public long serverId;
            public string clientOpId;
            // 🔶 会话454：来源（0 本地 / 1 云回执或历史 / 2 云发送失败的本机回退回显）与联盟云消息的 allianceId；只供显示过滤，旧档缺省 0 / null。
            public int source;
            public string allianceId;
        }

        [Serializable]
        public class ChatHistoryFile
        {
            public int schema = Schema;
            public List<ChatRecord> messages = new List<ChatRecord>();
        }

        [Serializable]
        public class LocalStateFile
        {
            public int schema = Schema;
            public bool muteGlobal;
            public bool muteAlliance;
            public long seededAtMs;
        }

        // ============================================================ 状态
        static bool _loaded;
        static bool _seedEnabled = false;
        static bool _muteGlobal, _muteAlliance;
        static bool _lastSaveOk = true;
        static string _lastSaveError;

        /// <summary>🆕 会话453（🔶 自有云好友桥）：本地离线好友表**本体**（`SocialData.LocalFriends`）。本仓库所有读盘/落盘/增删只碰这一份；
        /// 云在线时 `SocialData.Friends` 读口会切到 `SocialCloudFriendsBridge` 的内存叠加 ⇒ 这里绝不能经读口写，免得把云数据落盘或把本地数据混进云列表。</summary>
        static List<SocialData.Friend> OfflineFriends { get { return SocialData.LocalFriends; } }

        /// <summary>🆕 会话453：自有云好友桥改动了读口投影（上线 / 轮询变化 / 写回包 / 回退离线）后，走既有好友变化广播 + 红点 + 好友页重画。</summary>
        internal static void NotifyFriendsChangedExternally()
        {
            RefreshFriendsUi();
        }

        /// <summary>最近一次落盘是否成功（批处理 / 没设 OverrideRoot 时没写盘也算「未失败」）。</summary>
        public static bool LastSaveOk { get { return _lastSaveOk; } }
        public static string LastSaveError { get { return _lastSaveError; } }
        /// <summary>盘上的仓库是否已载入（调试 / 断言用）。</summary>
        public static bool Loaded { get { return _loaded; } }

        /// <summary>聊天入站/发送/屏蔽后广播（参数 = 频道名；屏蔽清空可传 null）。</summary>
        public static event Action<string> ChatUpdated;
        /// <summary>好友表变化（添加/删除/在线状态）。</summary>
        public static event Action FriendsUpdated;

        static long NowMs() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

        // ============================================================ 生命周期

        /// <summary>载入离线仓库（幂等）。生产入口 = `MainMenuRuntime.Build()` 的最开头（登记红点 / 建预览之前）。</summary>
        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            // 单表：先把内存表清成干净状态再灌盘上的数据（本类只写好友/聊天/禁言三张表；联盟的成员/邀请/目录归
            // `SocialData.AllianceRuntime.cs` 的本地权威仓库，下面末尾只**委托它载入**，⛔ 不在这里直接写那些表）。
            OfflineFriends.Clear();
            SocialData.ChatMessages.Clear();
            _muteGlobal = false; _muteAlliance = false;

            LoadFriends();
            LoadLocalState();
            LoadChatHistory();
            // 联盟代理留的集成钩子（SocialData.AllianceRuntime.cs `AllianceAddFriendHandler`：成员选项 Add as a friend → 本仓库持久化加好友）
            EnsureAllianceFriendHookInstalled();
            // 🆕 会话447（接缝修复）：主菜单 Build 最开头就载入**联盟**离线仓库（读盘 / 新档种子），不再等玩家第一次点开社交窗：
            //   否则重开应用后、社交窗未打开前 `SocialData.Invitations` 还是空表 ⇒ 主菜单 SOCIAL 角标 / 联盟键红点数不到待处理邀请。
            //   幂等；EnsureAllianceLoaded 自己会 RaiseAllianceChanged 一次（红点按新数据重算）。
            SocialData.EnsureAllianceLoaded();
            UnityEngine.Debug.Log("[SocialStore] 🔶 离线社交仓库已载入：好友 " + OfflineFriends.Count + " 条 · 聊天 "
                                + SocialData.ChatMessages.Count + " 条 · 禁言 Global=" + _muteGlobal + " Alliance=" + _muteAlliance
                                + " · 联盟已入盟=" + SocialData.AllianceIsMember
                                + "（本地模拟后端，非跨账号同步）");
        }

        /// <summary>把联盟「成员选项 → Add as a friend」的持久化钩子挂到本仓库（幂等；仅在还没人挂时挂）。
        /// 无论谁先载入（EnsureAllianceLoaded / EnsureLoaded / 旧测试隔离）都保证钩子在位，不会退回「只写内存不落盘」那条旧兜底。</summary>
        public static void EnsureAllianceFriendHookInstalled()
        {
            if (SocialData.AllianceAddFriendHandler != null) return;
            SocialData.AllianceAddFriendHandler = delegate (string name, string id)
            {
                var r = AddFriend(string.IsNullOrEmpty(id) ? null : id, name);
                return r.Ok || r.Outcome == AddFriendOutcome.AlreadyFriend;
            };
        }

        /// <summary>自检隔离（不改盘）：把社交内存清空并**禁止**本进程再自动播种 —— 旧宿主（MainMenuScene 等）
        /// 仍按「空表夹具」跑的地方在开头调它。生产永远不调。</summary>
        public static void BeginTestIsolation()
        {
            SocialCloudFriendsBridge.ResetForTest();   // 🔶 会话453：撤掉自有云好友叠加（默认关时是空操作），旧宿主只隔离本地离线表
            _loaded = true;
            _seedEnabled = false;
            _seedForceForTest = false;
            _muteGlobal = false; _muteAlliance = false;
            OfflineFriends.Clear();
            SocialData.ChatMessages.Clear();
            ChatCache.ResetForTest();
            // 旧宿主也假设联盟邀请/公开目录为空：把联盟离线仓库一并按「未入盟空表」隔离（不删盘；联盟代理提供的测试钩子）
            SocialData.ResetAllianceOfflineForTest();
            EnsureAllianceFriendHookInstalled();
        }

        /// <summary>自检复位：清内存 + 清掉本仓落过的盘（**只在 `SaveCenter.OverrideRoot` 已指向临时目录时删文件**，
        /// 绝不碰玩家真档），并恢复「下次载入重新播种」。调用方负责先设/后还原 OverrideRoot。</summary>
        public static void ResetForTest()
        {
            SocialCloudFriendsBridge.ResetForTest();   // 🔶 会话453：撤掉自有云好友叠加（默认关时是空操作）
            _loaded = false;
            _seedEnabled = true;
            _seedForceForTest = true;   // 🆕 会话462：仅自检复位后为旧用例重新允许播种（生产从不调 ResetForTest）
            _muteGlobal = false; _muteAlliance = false;
            _lastSaveOk = true; _lastSaveError = null;
            OfflineFriends.Clear();
            SocialData.ChatMessages.Clear();
            ChatCache.ResetForTest();
            // 会话447：联盟离线仓库的内存态也一并复位成「未入盟空表」（不删盘的那一半走 ResetAllianceOfflineForTest）；
            // 同时保留 _allianceLoaded=true ⇒ 同进程后续 EnsureLoaded 不会又把它当新档播种（与旧自检的隔离口径一致）。
            SocialData.ResetAllianceOfflineForTest();
            if (!string.IsNullOrEmpty(SaveCenter.OverrideRoot))
            {
                WipeKeyFile(SaveKeys.FriendsData);
                WipeKeyFile(ChatHistoryKey);
                WipeKeyFile(LocalStateKey);
                WipeKeyFile(SaveKeys.BlockedPlayers);
                WipeKeyFile(SocialData.AllianceStateKey);   // 🆕 会话447：临时根里的联盟档也清掉（只动 OverrideRoot 指向的目录）
                SaveCenter.ResetForTest();
            }
            else
            {
                UnityEngine.Debug.Log("[SocialStore] ResetForTest：没设 SaveCenter.OverrideRoot ⇒ 只清内存、不动盘上任何文件");
            }
        }

        static void WipeKeyFile(string key)
        {
            try
            {
                string p = SaveCenter.PathOf(key);
                if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] WipeKeyFile(" + key + ") 出错：" + e.Message); }
        }

        /// <summary>自检用：模拟冷重启 —— 丢掉全部内存（含 ChatCache 的懒加载闩），保留盘上文件，重新 EnsureLoaded。
        /// 生产不调。</summary>
        public static void ReloadForTest()
        {
            SocialCloudFriendsBridge.ResetForTest();   // 🔶 会话453：撤掉自有云好友叠加（默认关时是空操作）
            _loaded = false;
            _muteGlobal = false; _muteAlliance = false;
            OfflineFriends.Clear();
            SocialData.ChatMessages.Clear();
            ChatCache.ResetForTest();
            EnsureLoaded();
        }

        // ============================================================ 好友：载入 / 播种 / 落盘

        static void LoadFriends()
        {
            if (SaveCenter.Exists(SaveKeys.FriendsData))
            {
                var dto = SaveCenter.Get<FriendsFile>(SaveKeys.FriendsData);
                if (dto == null || dto.friends == null)
                {
                    UnityEngine.Debug.LogWarning("[SocialStore] 好友档存在但读不出（坏档 / 未来版本 / 形状不符）⇒ 本进程按空表运行，**不覆盖**原文件");
                    return;
                }
                for (int i = 0; i < dto.friends.Count; i++)
                {
                    var r = dto.friends[i];
                    if (r == null || string.IsNullOrEmpty(r.name)) continue;
                    OfflineFriends.Add(new SocialData.Friend { Name = r.name, Id = r.id ?? "", Status = r.status, Online = r.online });
                }
                return;
            }
            if (!SampleSeedsEnabled) return;
            SeedFriends();
            PersistFriends();
        }

        /// <summary>🔶 合成种子：覆盖 Connected(3) / Away(2) / Disconnected(1) 各一，全带「（离线样例）」后缀。</summary>
        static void SeedFriends()
        {
            OfflineFriends.Add(new SocialData.Friend { Name = "Vesper" + SampleMark, Id = "offline-sample-vesper", Status = 3, Online = true });
            OfflineFriends.Add(new SocialData.Friend { Name = "Kestrel" + SampleMark, Id = "offline-sample-kestrel", Status = 2, Online = true });
            OfflineFriends.Add(new SocialData.Friend { Name = "Bram" + SampleMark, Id = "offline-sample-bram", Status = 1, Online = false });
        }

        static bool PersistFriends()
        {
            if (!SaveCenter.StoreOn) { _lastSaveOk = true; return false; }
            var dto = new FriendsFile();
            for (int i = 0; i < OfflineFriends.Count; i++)
            {
                var f = OfflineFriends[i];
                if (f == null) continue;
                dto.friends.Add(new FriendRecord { id = f.Id ?? "", name = f.Name ?? "", status = f.Status, online = f.Online });
            }
            bool ok = SaveCenter.Set(SaveKeys.FriendsData, dto);
            _lastSaveOk = ok;
            _lastSaveError = ok ? null : "SaveCenter.Set(FriendsData) 失败：" + (SaveCenter.LastWriteError ?? "?");
            if (!ok) UnityEngine.Debug.LogWarning("[SocialStore] 好友表**没能落盘** ⇒ " + _lastSaveError);
            return ok;
        }

        // ============================================================ 好友：写 API

        public enum AddFriendOutcome { Added, AlreadyFriend, InvalidName, CannotResolve, CloudOnline }
        public sealed class AddFriendResult
        {
            public AddFriendOutcome Outcome;
            public SocialData.Friend Friend;
            public bool Saved;
            public bool Ok { get { return Outcome == AddFriendOutcome.Added; } }
        }

        /// <summary>离线目录策略（🔶 自己设计）：名字 1..32 字符，且只含字母/数字/汉字、空白与 `_ - . ' · ( ) （ ）`。
        /// 满足 `SupportMethods.IsValidFriendName` 但不在这个「离线可解析名册」里的名字 ⇒ 官方 `Demo/FriendsMenu/CantFind`。
        /// 符合的任意名字都可加（因为已关服，无法真的按名字查 PlayFab id；这是明示的模拟边界）。</summary>
        public static bool CanResolveOfflineName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string s = name.Trim();
            if (s.Length < 1 || s.Length > 32) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)) continue;
                if ("_-.'·()（）".IndexOf(c) >= 0) continue;
                return false;
            }
            return true;
        }

        static string LocalIdForName(string name)
        {
            // 稳定的本地合成 id（FNV-1a 32bit）：同一名字重复查询得到同一 id；不是 PlayFab id。
            string s = (name ?? "").Trim().ToLowerInvariant();
            uint h = 2166136261u;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619u; }
            return "offline-local-" + h.ToString("x8");
        }

        /// <summary>按显示名加好友（FriendsTab 的 Add Friend 用）。</summary>
        public static AddFriendResult AddFriendByName(string name)
        {
            return AddFriendCore(null, name);
        }

        /// <summary>按 id + 显示名加好友（聊天选项 Add as a friend 用，原版传 message.playerId）。
        /// 结果与落盘是真实的（本机离线仓库）；跨账号好友请求仍不在离线范围。</summary>
        public static AddFriendResult AddFriend(string playerId, string displayName)
        {
            return AddFriendCore(playerId, displayName);
        }

        static AddFriendResult AddFriendCore(string playerId, string displayName)
        {
            EnsureLoaded();
            string name = (displayName ?? "").Trim();
            string pid = string.IsNullOrEmpty(playerId) ? "" : playerId.Trim();
            var res = new AddFriendResult();
            // 🔶 会话453（自有云好友桥）：云在线叠加生效时好友表以服务器为准 ⇒ 这个**同步离线写口**不写本地表、不混进云列表、不假装成功。
            //   好友页 Add Friend 走 SocialCloudFriendsBridge.TryBeginAddFriendByName（friends.add）；其余同步入口（聊天/联盟成员选项）如实返回失败，见桥头注释。
            if (SocialCloudFriendsBridge.OverlayActive)
            {
                res.Outcome = AddFriendOutcome.CloudOnline;
                UnityEngine.Debug.LogWarning("[SocialStore] 离线加好友被拒：自有云好友叠加生效中（名字=\"" + name + "\"）⇒ 请走自有云 friends.add，不写本地离线表。");
                return res;
            }
            if (name.Length == 0 || string.Equals(name, ProfileData.PlayerName, StringComparison.OrdinalIgnoreCase))
            {
                res.Outcome = AddFriendOutcome.InvalidName; return res;
            }
            if (AlreadyFriend(pid, name)) { res.Outcome = AddFriendOutcome.AlreadyFriend; return res; }
            if (!CanResolveOfflineName(name)) { res.Outcome = AddFriendOutcome.CannotResolve; return res; }
            if (pid.Length == 0) pid = LocalIdForName(name);
            var f = new SocialData.Friend { Name = name, Id = pid, Status = 1, Online = false };   // 新加的本机好友：离线未知在线态 ⇒ Disconnected(1)
            OfflineFriends.Add(f);
            res.Friend = f;
            res.Saved = PersistFriends();
            res.Outcome = AddFriendOutcome.Added;
            RefreshFriendsUi();
            UnityEngine.Debug.Log("[SocialStore] 🔶 离线加好友成功：「" + name + "」 id=" + pid + (res.Saved ? " · 已落盘" : " · 未落盘（批处理/未开写盘门）"));
            return res;
        }

        static bool AlreadyFriend(string playerId, string name)
        {
            for (int i = 0; i < OfflineFriends.Count; i++)
            {
                var f = OfflineFriends[i];
                if (f == null) continue;
                if (!string.IsNullOrEmpty(playerId) && f.Id == playerId) return true;
                if (!string.IsNullOrEmpty(name) && string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>好友表里有没有这个显示名（忽略大小写）。读口 = `SocialData.Friends`（🔶 会话453：云叠加生效时查云端好友名，否则本地离线表）。</summary>
        public static bool IsFriendName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var list = SocialData.Friends;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && string.Equals(list[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>删好友（按 id 优先、其次按名）。真移除 + 整表落盘 + 刷新；不存在 ⇒ false。
        /// 🔶 会话453：只操作本地离线表 `OfflineFriends`；自有云叠加生效时直接返回 false（云在线删好友走 SocialCloudFriendsBridge → friends.remove）。</summary>
        public static bool RemoveFriend(string playerId, string name)
        {
            EnsureLoaded();
            if (SocialCloudFriendsBridge.OverlayActive)
            {
                UnityEngine.Debug.LogWarning("[SocialStore] 离线删好友被拒：自有云好友叠加生效中 ⇒ 请走自有云 friends.remove，本地离线表保持不变。");
                return false;
            }
            int at = -1;
            for (int i = 0; i < OfflineFriends.Count; i++)
            {
                var f = OfflineFriends[i];
                if (f == null) continue;
                if (!string.IsNullOrEmpty(playerId) && f.Id == playerId) { at = i; break; }
                if (string.IsNullOrEmpty(playerId) && !string.IsNullOrEmpty(name) && string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) { at = i; break; }
            }
            if (at < 0) return false;
            string who = OfflineFriends[at].Name;
            OfflineFriends.RemoveAt(at);
            bool saved = PersistFriends();
            RefreshFriendsUi();
            UnityEngine.Debug.Log("[SocialStore] 已删除好友「" + who + "」" + (saved ? " · 已落盘" : " · 未落盘"));
            return true;
        }

        /// <summary>脚本化在线状态（🔶 本地模拟在线表）：status = ChatPlayerStatus 0..3；落盘 + 刷新。找不到 ⇒ false。
        /// 🔶 会话453：云叠加生效时在线状态是服务器真值（presence 心跳）⇒ 拒绝本地脚本改写、返回 false。</summary>
        public static bool SetFriendStatus(string playerIdOrName, int status)
        {
            EnsureLoaded();
            if (SocialCloudFriendsBridge.OverlayActive)
            {
                UnityEngine.Debug.LogWarning("[SocialStore] SetFriendStatus 被拒：自有云好友叠加生效中，在线状态以服务器为准。");
                return false;
            }
            if (status < 0) status = 0; if (status > 3) status = 3;
            for (int i = 0; i < OfflineFriends.Count; i++)
            {
                var f = OfflineFriends[i];
                if (f == null) continue;
                if (f.Id == playerIdOrName || string.Equals(f.Name, playerIdOrName, StringComparison.OrdinalIgnoreCase))
                {
                    f.Status = status; f.Online = status == 2 || status == 3;
                    PersistFriends();
                    RefreshFriendsUi();
                    return true;
                }
            }
            return false;
        }

        static void RefreshFriendsUi()
        {
            try { var h = FriendsUpdated; if (h != null) h(); } catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] FriendsUpdated 订阅者抛异常：" + e.Message); }
            try { UiBadgeNotificationManager.Refresh(typeof(FriendsBadge)); } catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] 好友红点刷新失败：" + e.Message); }
            try
            {
                var sw = SocialWindow.LastOpened;
                if (sw != null && sw.PageFriends != null) sw.PageFriends.RefreshStatuses();
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] 刷新好友页失败：" + e.Message); }
        }

        // ============================================================ 本地状态（禁言）

        static void LoadLocalState()
        {
            if (!SaveCenter.Exists(LocalStateKey)) return;
            var dto = SaveCenter.Get<LocalStateFile>(LocalStateKey);
            if (dto == null) { UnityEngine.Debug.LogWarning("[SocialStore] 本地社交状态档读不出 ⇒ 禁言按默认 false"); return; }
            _muteGlobal = dto.muteGlobal; _muteAlliance = dto.muteAlliance;
        }

        static bool PersistLocalState()
        {
            if (!SaveCenter.StoreOn) return false;
            var dto = new LocalStateFile { muteGlobal = _muteGlobal, muteAlliance = _muteAlliance, seededAtMs = NowMs() };
            bool ok = SaveCenter.Set(LocalStateKey, dto);
            if (!ok) UnityEngine.Debug.LogWarning("[SocialStore] 本地社交状态**没能落盘**：" + (SaveCenter.LastWriteError ?? "?"));
            return ok;
        }

        /// <summary>频道是否处于本地模拟禁言（0 = Global / 1 = Alliance）。默认全 false。🔶 不是真实服务器封禁。</summary>
        public static bool IsChannelMuted(int channelType)
        {
            EnsureLoaded();
            if (channelType == 0) return _muteGlobal;
            if (channelType == 1) return _muteAlliance;
            return false;
        }

        /// <summary>设/清某频道的本地模拟禁言并落盘；立即让已开着的聊天窗按当前频道重查禁言闸。🔶 测试/本地模拟用。</summary>
        public static bool SetChannelMuted(int channelType, bool muted)
        {
            EnsureLoaded();
            if (channelType == 0) _muteGlobal = muted;
            else if (channelType == 1) _muteAlliance = muted;
            else { UnityEngine.Debug.LogWarning("[SocialStore] SetChannelMuted：未知频道号 " + channelType); return false; }
            bool saved = PersistLocalState();
            try { var cp = ChatPanel.LastOpened; if (cp != null && cp.CurrentState == WindowState.Open) cp.CheckChatBan(); } catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] 刷新禁言显示失败：" + e.Message); }
            UnityEngine.Debug.Log("[SocialStore] 🔶 本地模拟禁言：频道 " + (channelType == 0 ? "Global" : "Alliance") + " ⇒ " + muted + (saved ? " · 已落盘" : " · 未落盘"));
            return true;
        }

        /// <summary>自检用：两频道禁言清回默认 false（并落盘清掉）。</summary>
        public static void ClearMutesForTest()
        {
            EnsureLoaded();
            if (!_muteGlobal && !_muteAlliance) return;
            _muteGlobal = false; _muteAlliance = false;
            PersistLocalState();
            try { var cp = ChatPanel.LastOpened; if (cp != null && cp.CurrentState == WindowState.Open) cp.CheckChatBan(); } catch { }
        }

        // ============================================================ 聊天：载入 / 播种 / 落盘

        /// <summary>联盟频道当前是否已订阅：须本地已在盟（`SocialData.AllianceName` 非空 —— 原版 `IsInGroup`）且
        /// `FeatureChecker(Alliances)` 开着。Global 恒订阅。</summary>
        public static bool IsAllianceChannelActive()
        {
            return FeatureChecker.IsEnabled(FeatureChecker.Alliances) && !string.IsNullOrEmpty(SocialData.AllianceName);
        }

        static void LoadChatHistory()
        {
            if (SaveCenter.Exists(ChatHistoryKey))
            {
                var dto = SaveCenter.Get<ChatHistoryFile>(ChatHistoryKey);
                if (dto == null || dto.messages == null)
                {
                    UnityEngine.Debug.LogWarning("[SocialStore] 聊天历史档存在但读不出 ⇒ 本进程按空历史运行，**不覆盖**原文件");
                    return;
                }
                for (int i = 0; i < dto.messages.Count; i++)
                {
                    var r = dto.messages[i];
                    if (r == null) continue;
                    if (!string.IsNullOrEmpty(r.playerId) && ChatCache.CheckBlockedList(r.playerId)) continue;   // 重启后屏蔽仍过滤
                    if (string.IsNullOrEmpty(r.channel)) r.channel = "Global";
                    // 会话447：翻译请求是内存态（原版 `TranslationService.Translate` 的回调只改内存字段）；若上次退出/阻断时
                    // 恰好停在 `Translating(1)`，重启后不能永远挂着「正在转换」⇒ 载入时归回 Normal(0)。离线也绝不会有 Translated 存档。
                    int trans = r.translationStatus == 1 ? 0 : r.translationStatus;
                    // 🔶 会话454：旧档（会话453 落盘的云消息没有 source 字段）按 ServerId>0 / 带 opId 的回退行认回「云来源」；其余保持本地来源 0。
                    int source = r.source;
                    if (source == SocialData.ChatMessage.SourceLocal && (r.serverId > 0 || !string.IsNullOrEmpty(r.clientOpId))) source = SocialData.ChatMessage.SourceCloud;
                    SocialData.ChatMessages.Add(new SocialData.ChatMessage
                    {
                        Type = r.type, Channel = r.channel, Sender = r.sender ?? "", Time = r.time ?? "", TimestampMs = r.timestampMs,
                        LocData = r.locData, TargetPlayer = r.targetPlayer, TranslationStatus = trans, Text = r.text ?? "",
                        Mine = r.mine, PlayerId = r.playerId, AvatarArt = r.avatarArt, Height = r.height, TranslatedText = r.translatedText,
                        ServerId = r.serverId, ClientOpId = r.clientOpId, Source = source, AllianceId = r.allianceId,
                    });
                }
                return;
            }
            if (!SampleSeedsEnabled) return;
            SeedGlobalChat();
            PersistChatHistory();
        }

        /// <summary>🔶 合成样例：Global 两条，发信人/正文都明示是离线样例（不冒充官方公告或真人）。</summary>
        static void SeedGlobalChat()
        {
            long now = NowMs();
            SocialData.ChatMessages.Add(new SocialData.ChatMessage
            {
                Type = SocialData.ChatMessage.TypeMessage, Channel = "Global", Sender = "Vesper" + SampleMark, PlayerId = "offline-sample-vesper",
                Text = "【离线样例】欢迎来到本地聊天，这是一条本机合成消息。", TimestampMs = now - 120000, Mine = false, Time = "",
            });
            SocialData.ChatMessages.Add(new SocialData.ChatMessage
            {
                Type = SocialData.ChatMessage.TypeMessage, Channel = "Global", Sender = "Orin" + SampleMark, PlayerId = "offline-sample-orin",
                Text = "【离线样例】好友与聊天记录会保存在这台设备上。", TimestampMs = now - 45000, Mine = false, Time = "",
            });
        }

        static bool PersistChatHistory()
        {
            if (!SaveCenter.StoreOn) { _lastSaveOk = true; return false; }
            var dto = new ChatHistoryFile();
            var all = SocialData.ChatMessages;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (m == null) continue;
                dto.messages.Add(new ChatRecord
                {
                    type = m.Type, channel = m.Channel ?? "Global", sender = m.Sender ?? "", time = m.Time ?? "", timestampMs = m.TimestampMs,
                    locData = m.LocData, targetPlayer = m.TargetPlayer,
                    // 会话447：瞬态 `Translating(1)` 不写进档（请求随进程/界面消失，原版只在内存里翻三态）
                    translationStatus = m.TranslationStatus == 1 ? 0 : m.TranslationStatus, text = m.Text ?? "",
                    mine = m.Mine, playerId = m.PlayerId, avatarArt = m.AvatarArt, height = m.Height, translatedText = m.TranslatedText,
                    serverId = m.ServerId, clientOpId = m.ClientOpId, source = m.Source, allianceId = m.AllianceId ?? "",
                });
            }
            bool ok = SaveCenter.Set(ChatHistoryKey, dto);
            _lastSaveOk = ok;
            _lastSaveError = ok ? null : "SaveCenter.Set(SocialChat) 失败：" + (SaveCenter.LastWriteError ?? "?");
            if (!ok) UnityEngine.Debug.LogWarning("[SocialStore] 聊天历史**没能落盘** ⇒ " + _lastSaveError);
            return ok;
        }

        // ============================================================ 🆕 会话451 · 清掉已落盘的合成样例（只动样例，不碰用户数据）

        public sealed class ClearSamplesResult
        {
            public int FriendsRemoved;
            public int MessagesRemoved;
            public bool FriendsSaved;
            public bool ChatSaved;
            public bool RemovedAnything { get { return FriendsRemoved > 0 || MessagesRemoved > 0; } }
        }

        /// <summary>是不是仓库自己播的合成好友（种子 3 条 / 从样例聊天加为好友的也算样例来源）：名字带 <see cref="SampleMark"/> 或 id 以 `offline-sample-` 开头。</summary>
        public static bool IsSampleFriend(SocialData.Friend f)
        {
            if (f == null) return false;
            string id = f.Id ?? "";
            return (!string.IsNullOrEmpty(f.Name) && f.Name.EndsWith(SampleMark, StringComparison.Ordinal))
                || id.StartsWith("offline-sample-", StringComparison.Ordinal);
        }

        /// <summary>是不是仓库自己播的合成聊天消息：发信人带 <see cref="SampleMark"/> / PlayerId 以 `offline-sample-` 开头 / 正文以「【离线样例】」开头。</summary>
        public static bool IsSampleMessage(SocialData.ChatMessage m)
        {
            if (m == null) return false;
            string id = m.PlayerId ?? "";
            return (!string.IsNullOrEmpty(m.Sender) && m.Sender.EndsWith(SampleMark, StringComparison.Ordinal))
                || id.StartsWith("offline-sample-", StringComparison.Ordinal)
                || (!string.IsNullOrEmpty(m.Text) && m.Text.StartsWith("【离线样例】", StringComparison.Ordinal));
        }

        /// <summary>🆕 会话451（审计 S0.2「种子必须集中可配置、可清空」的「可清空」口）：从**当前档**移除合成样例好友与合成样例聊天消息，
        /// 重建好友页/预览/聊天窗并落盘；**用户自己加的好友、发的消息、联盟系统事件、屏蔽名单、禁言状态一律不动**。
        /// 幂等（没有样例时什么都不写盘）。⚠️ 只清好友/聊天样例；联盟的 `wf-seed-*` 演示目录/邀请属于另一份档 `_ours_AllianceState`，
        /// 不在这里动（新档不想播种请用 <see cref="SeedEnvVar"/>=0；已入盟的真实本地状态更不能被这里清掉）。</summary>
        public static ClearSamplesResult ClearSamples()
        {
            EnsureLoaded();
            var res = new ClearSamplesResult();
            var fr = OfflineFriends;        // 🔶 会话453：清样例只动本地离线表本体（云叠加是只读投影，不碰）
            for (int i = fr.Count - 1; i >= 0; i--)
                if (IsSampleFriend(fr[i])) { fr.RemoveAt(i); res.FriendsRemoved++; }
            var msgs = SocialData.ChatMessages;
            for (int i = msgs.Count - 1; i >= 0; i--)
                if (IsSampleMessage(msgs[i])) { msgs.RemoveAt(i); res.MessagesRemoved++; }
            if (res.FriendsRemoved > 0)
            {
                res.FriendsSaved = PersistFriends();
                RefreshFriendsUi();
            }
            if (res.MessagesRemoved > 0)
            {
                res.ChatSaved = PersistChatHistory();
                RefreshAfterChatChange(null);       // 通知主菜单预览/聊天窗/联盟预览重算（空历史 ⇒ 预览照原版隐藏）
            }
            UnityEngine.Debug.Log("[SocialStore] ClearSamples：移除样例好友 " + res.FriendsRemoved + " 条 · 样例消息 " + res.MessagesRemoved
                                + " 条（保留用户自己的数据）" + (res.RemovedAnything ? " · 已落盘 好友=" + res.FriendsSaved + " 聊天=" + res.ChatSaved : " · 无需改动"));
            return res;
        }

        // ============================================================ 聊天：统一写口

        public sealed class ChatPostResult
        {
            public bool Posted;
            public bool Duplicate;
            public bool Filtered;
            public bool Saved;
            public string Reason;
            public bool Ok { get { return Posted; } }
        }

        /// <summary>频道名是否允许写入：Global 恒可；Alliance 仅入盟后（且 FeatureChecker 开）。</summary>
        public static bool IsChannelWritable(string channel)
        {
            if (channel == "Global") return true;
            if (channel == "Alliance") return IsAllianceChannelActive();
            return false;
        }

        /// <summary>= 原版 `ChatGlobalManager.SendChatMessage` + `ProcessReceivedChatMessage` + `TryCacheMessage` 合并成的
        /// **唯一离线写口**（🔶 本地模拟投递：不发布到 Photon，对端收不到）：
        /// 校验频道/正文长度 → `ChatCache.IsMessageRepeated` 去重 → 屏蔽过滤 → `ChatCache.TryCacheMessage`（含 100 条/频道裁旧）
        /// → 整份历史落盘 → 广播刷新聊天窗与主菜单预览。</summary>
        public static ChatPostResult TryPost(string channel, SocialData.ChatMessage msg)
        {
            EnsureLoaded();
            var res = new ChatPostResult();
            if (msg == null) { res.Reason = "null"; return res; }
            channel = string.IsNullOrEmpty(channel) ? (string.IsNullOrEmpty(msg.Channel) ? "Global" : msg.Channel) : channel;
            if (!IsChannelWritable(channel)) { res.Reason = "channel_inactive"; return res; }
            bool textType = msg.Type == SocialData.ChatMessage.TypeMessage || msg.Type == SocialData.ChatMessage.TypeAnnouncement;
            if (textType)
            {
                if (string.IsNullOrWhiteSpace(msg.Text)) { res.Reason = "empty"; return res; }
                if (msg.Text.Length > ChatSend.CharLimit) { res.Reason = "too_long"; return res; }
            }
            if (string.IsNullOrEmpty(msg.Sender) && msg.Mine) msg.Sender = ProfileData.PlayerName;
            if (msg.TimestampMs <= 0) msg.TimestampMs = NowMs();
            msg.Channel = channel;
            // 原版 ChatGlobalManager.SendChatMessage：先判重（只比该频道缓存末条的五格）；重复 ⇒ 不发布、也不入缓存
            if (ChatCache.IsMessageRepeated(channel, msg)) { res.Duplicate = true; res.Reason = "duplicate"; return res; }
            // 原版 TryCacheMessage：屏蔽名单按 playerId 过滤
            if (!string.IsNullOrEmpty(msg.PlayerId) && ChatCache.CheckBlockedList(msg.PlayerId)) { res.Filtered = true; res.Reason = "blocked"; return res; }
            ChatCache.TryCacheMessage(channel, msg);
            res.Posted = true;
            res.Saved = PersistChatHistory();
            RefreshAfterChatChange(channel);
            return res;
        }

        /// <summary>= 原版 `ChatGlobalManager.BlockPlayer`（沿用 `ChatCache.BlockPlayer` 落盘屏蔽名单）+ 🔶 离线为可验证
        /// **立即**把该玩家的历史从本地表/预览里清掉（原版只影响之后收到的消息；这是本地演示口径）。
        /// 返回 false ⇔ 没有可用的玩家 id（离线夹具的残缺消息）：此时**什么都没屏蔽**，调用方必须如实提示而不能报成功。</summary>
        public static bool BlockPlayer(string playerId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(playerId)) { UnityEngine.Debug.LogWarning("[SocialStore] BlockPlayer：该消息没有 PlayerId ⇒ 原版按 playerId 拉黑，离线无法定位到玩家，未屏蔽。"); return false; }
            ChatCache.BlockPlayer(playerId);
            var all = SocialData.ChatMessages;
            bool removed = false;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var m = all[i];
                if (m != null && m.PlayerId == playerId) { all.RemoveAt(i); removed = true; }
            }
            if (removed) PersistChatHistory();
            RefreshAfterChatChange(null);
            UnityEngine.Debug.Log("[SocialStore] 已屏蔽玩家 id=" + playerId + "（本地落盘；历史清除 " + (removed ? "是" : "否") + " · 🔶 离线立即隐藏口径）");
            return true;
        }

        /// <summary>🔶 会话454：云的「频道接管态」变化（登录/登出/降级/入盟/退盟/换盟）后让聊天窗与两处预览按当前过滤重画。
        /// 只重画视图，不删/不改本地聊天存档（离线样例原样留在 `_ours_SocialChat.json` 里）。</summary>
        internal static void RefreshChatViews() { RefreshAfterChatChange(null); }

        /// <summary>🔶 会话454补：只刷新两处预览（`ChatUpdated(null)` → 联盟页预览；主菜单 Global 预览），不碰聊天窗行/存档。
        /// 用在「在线点过 ChatPreview（已收起）→ 关闭 ChatPanel」之后把入口重新 Show 出来；离线不调用（保持原「读了就收」）。</summary>
        internal static void RefreshChatPreviewViews()
        {
            try { var h = ChatUpdated; if (h != null) h(null); } catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] ChatUpdated 订阅者抛异常：" + e.Message); }
            try
            {
                var menu = MainMenuRuntime.InstanceOrFind();
                if (menu != null) menu.UpdateChatPreviews();
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] 刷新主菜单预览失败：" + e.Message); }
        }

        static void RefreshAfterChatChange(string channel)
        {
            try { var h = ChatUpdated; if (h != null) h(channel); } catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] ChatUpdated 订阅者抛异常：" + e.Message); }
            try
            {
                var cp = ChatPanel.LastOpened;
                if (cp != null && cp.CurrentState == WindowState.Open) cp.RefreshMessages();
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] 刷新聊天窗失败：" + e.Message); }
            // 主菜单那块 ChatPreview 只订阅 Global（`channelType = 0`）；Alliance 频道的消息由联盟页自己的预览（ChatUpdated 订阅者）刷新。
            if (channel == null || channel == "Global")
            {
                try
                {
                    var menu = MainMenuRuntime.InstanceOrFind();
                    if (menu != null) menu.UpdateChatPreviews();
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[SocialStore] 刷新主菜单预览失败：" + e.Message); }
            }
        }

        // ============================================================ 🆕 会话453 · 自建云聊天桥的本地落库口（🔶 自己设计 · 服务器相关）
        /// <summary>🔶 自己设计（非原版 · 服务器相关）：把**已由 `SocialCloudChatBridge` 判过 ServerId/opId 去重与己方回声对账**的云端消息并入本机聊天表（会话454：channel 可为 Global 或 Alliance；行上的 Source/AllianceId 由桥填好，本方法照存照落盘）。
        /// 唯一调用方 = 桥（回执 / 历史页 / 回退行就地升级后的提交）。与 <see cref="TryPost"/> 的差别：
        ///   · 不套 `ChatCache.IsMessageRepeated`（那只比频道末条五格，挡不住「同 id 再次到达」；云端去重由桥按 ServerId/opId 做完）；
        ///   · 仍逐条走 `ChatCache.TryCacheMessage` ⇒ 屏蔽名单（`CheckBlockedList(PlayerId)`）与 100 条/频道裁旧照旧生效；
        ///   · 一批只整份落盘一次、广播一次（`PersistChatHistory` + `RefreshAfterChatChange`），避免一页 100 条刷 100 次 UI。
        /// <paramref name="reconciledExisting"/> = 桥已就地改过表里某条既有回退行（需落盘+刷新）。离线本地写口 <see cref="TryPost"/> 未改。</summary>
        public static int ImportCloudChat(string channel, List<SocialData.ChatMessage> freshMessages, bool reconciledExisting)
        {
            EnsureLoaded();
            channel = string.IsNullOrEmpty(channel) ? "Global" : channel;
            int added = 0;
            if (freshMessages != null)
            {
                for (int i = 0; i < freshMessages.Count; i++)
                {
                    var msg = freshMessages[i];
                    if (msg == null) continue;
                    msg.Channel = channel;
                    if (!string.IsNullOrEmpty(msg.PlayerId) && ChatCache.CheckBlockedList(msg.PlayerId)) continue;   // 与 TryPost / TryCacheMessage 同一道屏蔽过滤
                    ChatCache.TryCacheMessage(channel, msg);
                    added++;
                }
            }
            if (added > 0 || reconciledExisting)
            {
                PersistChatHistory();
                RefreshAfterChatChange(channel);
            }
            return added;
        }
    }
}
