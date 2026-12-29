// SocialCloudFriendsBridge.cs — 会话453 · 好友（Friends）⇄ 可选自建云 `/__social` friends.* / directory.list 桥（在线态取 presence 心跳的服务器真值）
//
// 🔶 自己设计（非原版 · 服务器相关）：官方 PlayFab 好友（GetFriendsList / GetPlayerIdByName / AddFriendToList …）已不可用；
//   本文件只把**既有的离线好友功能**（Shell/SocialOfflineStore.cs · SocialData.Friend · Shell/FriendsTab.cs）接到我们自己的 `/__social`：
//     服务端 `E:/warpforge/05_工具/server/social_v2.py`（`_friends_*` / `_public_player_locked`）· 契约 `SOCIAL_V2_API.md` §6。
//
// ============================ 口径（与 SocialCloudRuntime / SocialCloudConfig / 其它自有云桥一致）============================
//   · **默认关闭**：`SocialCloudRuntime.Enabled == false` ⇒ `AutoBoot` 不建泵、`Tick` 立刻返回；`CloudOnlineNow` 恒 false、
//     `ActiveOverlayOrNull` 恒 null ⇒ `SocialData.Friends` 仍返回本地离线表 `_friends`，`FriendsTab` / `SocialOfflineStore`
//     每个分支逐字沿用旧离线行为（不建对象、不发网络、不碰盘、不改任何静态投影）。
//   · 只有 `SocialCloudRuntime.Enabled && Status.IsCloudOnline`（OnlineRegistered / OnlineCloudGuest）才进入**云叠加态**：
//       `friends.list`（在线 / 离线 / lastSeen / profile / guest 全部来自服务器，在线判定是服务端按 presence 心跳算的）
//       → 映射成 `SocialData.Friend { Name, Id=pid, Status=online?3(Connected):1(Disconnected), Online }` 放进**内存里的只读投影**
//       `_overlayFriends`；`SocialData.Friends` 在叠加生效时返回它（好友页 / 资料快照 / `SocialData.IsFriend` / `IsValidFriendName`
//       都自然读到云端真值）。⛔ 不写本地好友存档（`SaveKeys.FriendsData`），⛔ 不写 `_ours_Social*`；本地离线表 `SocialData.LocalFriends`
//       原样保留，离线样例 `offline-sample-*` / `offline-local-*` / `wf-seed-*` **永不被混进云端列表**。
//       在线瞬间（认证成功后的第一拍）叠加即激活为**空表**，首包回来再填 —— 在线时好友页不会闪现本地合成样例。
//   · 回退：登出 / 降级（DegradedOffline：传输失败·超时·5xx·畸形）/ 401（OfflineGuest）/ 账号切换 / 会话重启 ⇒ 立刻撤掉叠加，
//     `SocialData.Friends` 回到本地离线投影，并广播既有 `SocialOfflineStore.FriendsUpdated` + 好友页 `RefreshStatuses()` 重画；
//     本地离线表在云会话期间从未被改动 ⇒ 原样恢复。`ActiveOverlayOrNull` 还现查 `IsCloudOnline`，所以运行时尚未来得及被 Tick 收尸的
//     那一瞬间读路径也已经回落到本地表。
//   · 轮询：在线后立刻拉 `friends.list` + `directory.list`，之后 `friends.list` 每 5s、`directory.list` 每 15s（主线程 unscaled 时钟）；
//     写回包（friends.add / friends.remove）里的 `friends[]` 是权威最新列表 ⇒ 立即替换叠加；回包列表比已应用 rev 旧 / 畸形 / 失败
//     ⇒ 立刻重拉 friends.list（失败时连 directory.list 一起）以服务器为准。内容无变化不广播、不重建好友页。
//   · 加好友（FriendsTab 搜索框仍按名字）：云在线时**只**走 `directory.list` 名册解析真实云 pid —— 先查名册缓存（≤30s），
//     未命中则立刻重拉一次 `directory.list` 再解析；精确同名优先，否则忽略大小写**唯一**命中才采用；0 个 / 多个 ⇒ 可读错误，⛔ 不发请求、⛔ 不造假好友。
//     解析到后发 `friends.add {targetPid}`；只有回包 `ok:true` 才应用返回列表 + 成功 toast。语义失败（404 unknown_player /
//     400 cannot_friend_self / 429 …）按 code 给可读错误并重拉，⛔ 不落回离线 `AddFriendByName` 假装成功。合成 id
//     （`offline-*` / `offline_*` / `wf-seed*` / `wf-demo*` / `wf-sample*` / `seed-*` / `legacy-*`）一律拒绝，服务端回包里的合成 id 行也被丢弃。
//   · 删好友：云在线时行内 Delete（确认框之后）→ `friends.remove {targetPid}`；只有 `ok:true` 才用回包 `friends[]` 替换叠加 + toast。
//     失败如实提示；传输类失败（运行时降级）回退离线视图，等下次在线重新拉。
//   · 同一时刻只允许一条在途写命令（add 或 remove）；在途期间再点 ⇒ 可读「请稍后再试」，不排队。
//   · 映射字段（服务端玩家摘要白名单，逐字）：pid / name / online / lastSeen / lastSeenAt / profile{name,avatarId,titleId,borderId} / guest。
//     `Friend` 模型只承载 Name / Id / Status / Online；其余可选资料字段留在 `CloudFriendInfo`（`TryGetCloudFriend(pid)` 可读），
//     不发明段位/战绩等服务器未提供的资料。服务器只给 online 布尔 ⇒ 只有 Connected(3) / Disconnected(1)，**从不发明 Away(2)**。
//   · 加好友（按 pid · 聊天消息选项 / 联盟成员选项的 Add as a friend）：云在线时调用方先走 `TryBeginAddFriendByPid(pid, name, done)`
//     —— 用消息的 `senderPid` / 成员行的服务器 pid 直接发 `friends.add {targetPid}`（与按名路径共用同一套校验 / 在途互斥 / 回包应用 /
//     错误映射 / 重拉对账）。pid 缺失或为合成 id（`offline-*` 等）/ 是自己 / 已是好友 ⇒ 本地立即收口（可读 toast；⛔ 不发请求、⛔ 不写本地表、
//     ⛔ 不落回 `SocialOfflineStore.AddFriend` 假装成功）。云未启用 / 离线 / 降级 ⇒ 返回 false，调用方原样走旧离线 `AddFriend`。
//   · 边界（如实记）：① 云在线时叠加里只有服务器好友（本地离线样例与本地离线加的好友不上云、不显示）；
//       ② 其它同步离线写入口（脚本化 `SetFriendStatus`；直接 `RemoveFriend`）在云叠加生效时一律拒绝并如实返回失败（⛔ 不写本地表、不混进云列表、不假装成功）——它们尚未接自有云；
//       ③ 云好友的 Chat 邀请 / 即时决斗等其它入口不在本桥范围（`SocialCloudDuelBridge` 自带 friends/directory 解析，互不依赖）；
//       ④ 服务器没有段位/头像落盘等资料，资料窗仍走既有离线边界文案。
//   · 日志只写 op / pid / 名字 / rev / 计数 / 错误码 / HTTP 状态；⛔ 不写令牌、密码、请求头。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版 · 服务器相关）：自有云好友桥（全静态、只在主线程读写）。
    /// Play 模式由隐藏泵 <see cref="SocialCloudFriendsBridgePump"/> 每帧调 <see cref="Tick(float)"/>；自检用 <see cref="PumpForTest"/> / <see cref="Tick"/> 手动驱动。</summary>
    public static class SocialCloudFriendsBridge
    {
        public const string LogPrefix = "[CloudFriends] ";
        /// <summary>`friends.list` 轮询间隔（主线程 unscaled 秒；另在会话上线 / 写失败后立刻拉）。</summary>
        public const float FriendsPollIntervalSeconds = 5f;
        /// <summary>`directory.list` 轮询间隔（在线名册缓存；加好友缓存未命中时立刻重拉）。</summary>
        public const float DirectoryPollIntervalSeconds = 15f;
        /// <summary>名册缓存最长可用时间（超过则按名加好友时视为未命中，先重拉）。</summary>
        public const float DirectoryCacheMaxAgeSeconds = 30f;
        /// <summary>可恢复失败的快速重试间隔。</summary>
        public const float RetrySeconds = 1.5f;

        public const string KindAdd = "add";
        public const string KindRemove = "remove";

        // 自拟可读提示（🔶 仅自有云开启且在线时才会出现在既有 MessageToast / FriendsTab.LastAddFriendNotice）
        const string MsgBusy = "上一个好友操作仍在进行中，请稍后再试。";
        const string MsgSyncing = "自有云好友数据正在同步，请稍后重试。";
        const string MsgAddOffline = "自有云连接已中断（登录失效或网络异常）：添加好友的结果未确认（可能已生效，也可能没有）。已切回离线本地好友视图，恢复联网后将以服务器状态为准。";
        const string MsgRemoveOffline = "自有云连接已中断（登录失效或网络异常）：删除好友的结果未确认（可能已生效，也可能没有）。已切回离线本地好友视图，恢复联网后将以服务器状态为准。";
        const string MsgAddMalformedOnline = "自有云回包异常：添加好友的结果未确认，正在重新同步好友列表。";
        const string MsgRemoveMalformedOnline = "自有云回包异常：删除好友的结果未确认，正在重新同步好友列表。";
        const string MsgAddSessionChanged = "自有云账号已切换或会话已重启：之前的好友添加已作废、结果未确认（可能已生效，也可能没有）。已按当前账号重新同步好友列表。";
        const string MsgRemoveSessionChanged = "自有云账号已切换或会话已重启：之前的删除好友已作废、结果未确认（可能已生效，也可能没有）。已按当前账号重新同步好友列表。";

        // ============================================================ JSON 契约 DTO（逐字 = social_v2.py §6 实际回包；嵌套在本类内避免与其它桥重名）

        /// <summary>玩家摘要（目录 / 好友列表的每一项，白名单字段）。`profile` 复用 Contracts 的 `SocialCloudProfileDto{name,avatarId,titleId,borderId}`。</summary>
        [Serializable]
        public class CloudPlayerDto
        {
            public string pid;
            public string name;
            public bool online;
            public long lastSeen;
            public string lastSeenAt;
            public SocialCloudProfileDto profile;
            public bool guest;
        }

        /// <summary>`friends.list {}` → `{ok, friends[], rev, serverTime, serverTimeIso}`。</summary>
        [Serializable]
        public class FriendsListDto
        {
            public bool ok;
            public CloudPlayerDto[] friends;
            public long rev;
            public long serverTime;
            public string serverTimeIso;
        }

        /// <summary>`friends.add {targetPid}` → `{ok, friends[], already, added[], rev, serverTime, serverTimeIso}`。</summary>
        [Serializable]
        public class FriendsAddDto
        {
            public bool ok;
            public CloudPlayerDto[] friends;
            public bool already;
            public CloudPlayerDto[] added;
            public long rev;
            public long serverTime;
            public string serverTimeIso;
        }

        /// <summary>`friends.remove {targetPid}` → `{ok, removed(0|1), friends[], rev, serverTime, serverTimeIso}`。</summary>
        [Serializable]
        public class FriendsRemoveDto
        {
            public bool ok;
            public int removed;
            public CloudPlayerDto[] friends;
            public long rev;
            public long serverTime;
            public string serverTimeIso;
        }

        /// <summary>`directory.list {}` → `{ok, players[], rev, serverTime, serverTimeIso}`。</summary>
        [Serializable]
        public class DirectoryListDto
        {
            public bool ok;
            public CloudPlayerDto[] players;
            public long rev;
            public long serverTime;
            public string serverTimeIso;
        }

        // ============================================================ 只读模型（给 UI / 探针 / 自检）

        /// <summary>🔶 云端好友的完整摘要（比 `SocialData.Friend` 多带可选公开资料；只有服务器确实下发的字段，不做任何推断）。</summary>
        public sealed class CloudFriendInfo
        {
            public string Pid { get; internal set; }
            public string Name { get; internal set; }
            public bool Online { get; internal set; }
            public long LastSeenMs { get; internal set; }
            public string LastSeenAt { get; internal set; }
            public bool Guest { get; internal set; }
            public string ProfileName { get; internal set; }
            public string AvatarId { get; internal set; }
            public string TitleId { get; internal set; }
            public string BorderId { get; internal set; }
        }

        /// <summary>一次加/删好友尝试的收口结果（主线程回调）。⛔ 只有服务器 `ok:true` 才 `Success=true`。</summary>
        public sealed class SocialCloudFriendOpResult
        {
            public bool Success;
            /// <summary>"add" / "remove"。</summary>
            public string Kind = "";
            /// <summary>失败原因：服务端原样 code 或本地常量（busy / cloud_syncing / not_found / ambiguous_name / 网络…）；成功 = ""。</summary>
            public string Code = "";
            /// <summary>服务端 error 原文或本地代码细节。</summary>
            public string Error = "";
            /// <summary>可读中文说明（= toast / FriendsTab notice 用的那一条）。</summary>
            public string Message = "";
            public string TargetPid = "";
            public string TargetName = "";
            /// <summary>add：服务器 `already:true`（已是好友，未重复写入）。</summary>
            public bool Already;
            /// <summary>remove：服务器 `removed:1`（原本存在关系；0 = 本来就没有，幂等成功）。</summary>
            public bool Removed;
            /// <summary>成功回包里调用者的最新好友数；未知 = -1。</summary>
            public int FriendCount = -1;
            /// <summary>按名解析成功的来源：directory-exact / directory-ci。</summary>
            public string ResolvedBy = "";
            /// <summary>请求已发出但没拿到确定结果（传输失败 / 超时 / 5xx / 畸形 / 会话切换作废）⇒ 可能已生效也可能没有；⛔ 不是成功。</summary>
            public bool Unconfirmed;
        }

        // ============================================================ 内部状态（全在主线程读写）

        // ---- 云叠加投影（只内存；⛔ 不写盘）----
        static List<SocialData.Friend> _overlayFriends;        // null = 非叠加态（关闭/离线/降级/未上线）；非 null = 云在线叠加（上线瞬间为空表）
        static List<CloudFriendInfo> _overlayInfos = new List<CloudFriendInfo>();
        static readonly Dictionary<string, CloudFriendInfo> _overlayInfoByPid = new Dictionary<string, CloudFriendInfo>(StringComparer.Ordinal);
        static bool _friendsLoaded;                            // 本会话是否已收到过 friends.list 成功回包
        static long _friendsRev = -1;                          // 最近一次应用的服务器 rev（防旧包盖新）

        // ---- 名册缓存 ----
        static CloudPlayerDto[] _directory;
        static long _directoryRev = -1;
        static bool _directoryLoaded;
        static float _directoryAt = -1f;

        // ---- 会话 / 轮询 ----
        static bool _wasOnline;
        static string _sessionPid;
        static int _lastBeatCount;
        static float _clock, _nextFriendsAt, _nextDirectoryAt;
        static bool _friendsInFlight, _directoryInFlight, _needFriends, _needDirectory;
        static int _friendsSerial, _directorySerial;

        // ---- 写命令（同一时刻至多一条）----
        sealed class PendingAdd
        {
            public string TargetName, TargetPid, ResolvedBy;
            public Action<SocialCloudFriendOpResult> Done;
        }
        sealed class PendingRemove
        {
            public string TargetPid, TargetName;
            public Action<SocialCloudFriendOpResult> Done;
        }
        static PendingAdd _pendingAdd;
        static PendingRemove _pendingRemove;
        static readonly List<Action<bool>> _directoryWaiters = new List<Action<bool>>();

        // ---- 诊断计数 / 最近结果（探针 / 自检；不含任何令牌）----
        static string _lastError = "", _lastErrorMessage = "";
        static bool _lastOpSucceeded;
        static int _friendsPollCount, _friendsOkCount, _friendsFailCount;
        static int _directoryPollCount, _directoryOkCount, _directoryFailCount;
        static int _addDispatchCount, _addOkCount, _addErrCount;
        static int _removeDispatchCount, _removeOkCount, _removeErrCount;
        static int _overlayApplyCount;

        static SocialCloudFriendsBridgePump _pump;

        // ============================================================ 只读诊断口（探针 / 自检；不含任何令牌）

        /// <summary>当前是否满足「云端在线可用」：开关开 + 注册在线或云游客。</summary>
        public static bool CloudOnlineNow
        {
            get
            {
                try { return SocialCloudRuntime.Enabled && SocialCloudRuntime.Status.IsCloudOnline; }
                catch (Exception) { return false; }
            }
        }

        /// <summary>🔶 只读：当前是否处于云好友叠加态（运行时会话在线且桥已上线）。false ⇒ 一切读路径走本地离线表。</summary>
        public static bool OverlayActive
        {
            get { return _overlayFriends != null && CloudOnlineNow; }
        }

        /// <summary>给 <see cref="SocialData.Friends"/> 用的叠加列表：仅当叠加生效且运行时仍在线时返回（永不为 null 以外的空判）；否则 null。</summary>
        internal static List<SocialData.Friend> ActiveOverlayOrNull
        {
            get
            {
                if (_overlayFriends == null) return null;
                if (!CloudOnlineNow) return null;
                return _overlayFriends;
            }
        }

        public static int OverlayCount { get { return OverlayActive ? _overlayFriends.Count : 0; } }
        /// <summary>本会话是否已成功拉到过 friends.list（false 且在线 = 首包还在途，叠加暂时是空表）。</summary>
        public static bool FriendsLoaded { get { return _overlayFriends != null && _friendsLoaded; } }
        public static long FriendsRev { get { return _friendsRev; } }
        public static bool DirectoryLoaded { get { return _directoryLoaded && _directory != null; } }
        public static long DirectoryRev { get { return _directoryRev; } }
        public static int DirectoryCount { get { return _directory != null ? _directory.Length : 0; } }
        public static string SessionPid { get { return _sessionPid ?? ""; } }
        public static bool AddInFlight { get { return _pendingAdd != null; } }
        public static bool RemoveInFlight { get { return _pendingRemove != null; } }
        public static bool HasPendingWrite { get { return _pendingAdd != null || _pendingRemove != null; } }
        public static string LastError { get { return _lastError ?? ""; } }
        public static string LastErrorMessage { get { return _lastErrorMessage ?? ""; } }
        public static bool LastOpSucceeded { get { return _lastOpSucceeded; } }
        public static int FriendsPollCount { get { return _friendsPollCount; } }
        public static int FriendsOkCount { get { return _friendsOkCount; } }
        public static int FriendsFailCount { get { return _friendsFailCount; } }
        public static int DirectoryPollCount { get { return _directoryPollCount; } }
        public static int DirectoryOkCount { get { return _directoryOkCount; } }
        public static int DirectoryFailCount { get { return _directoryFailCount; } }
        public static int AddDispatchCount { get { return _addDispatchCount; } }
        public static int AddOkCount { get { return _addOkCount; } }
        public static int AddErrCount { get { return _addErrCount; } }
        public static int RemoveDispatchCount { get { return _removeDispatchCount; } }
        public static int RemoveOkCount { get { return _removeOkCount; } }
        public static int RemoveErrCount { get { return _removeErrCount; } }
        /// <summary>叠加内容（对 UI 可见的行）实际发生变化的次数（首包之前为空表）。</summary>
        public static int OverlayApplyCount { get { return _overlayApplyCount; } }

        /// <summary>🔶 按 pid 取云端好友扩展摘要（profile / lastSeen / guest）；叠加未生效或不在好友列表中 ⇒ false。</summary>
        public static bool TryGetCloudFriend(string pid, out CloudFriendInfo info)
        {
            info = null;
            if (string.IsNullOrEmpty(pid) || _overlayFriends == null || !CloudOnlineNow) return false;
            string k = pid.Trim();
            if (k.Length == 0) return false;
            return _overlayInfoByPid.TryGetValue(k, out info);
        }

        /// <summary>🔶 当前云端好友扩展摘要快照（顺序同服务器 `friends[]`）；叠加未生效 ⇒ 空表。</summary>
        public static List<CloudFriendInfo> CloudFriendInfosSnapshot()
        {
            var copy = new List<CloudFriendInfo>();
            if (_overlayFriends == null || !CloudOnlineNow) return copy;
            for (int i = 0; i < _overlayInfos.Count; i++) if (_overlayInfos[i] != null) copy.Add(_overlayInfos[i]);
            return copy;
        }

        /// <summary>🔶 从名册缓存按名字解析云 pid（精确同名优先，否则忽略大小写唯一命中）；只读、不触发网络。</summary>
        public static bool TryResolveCloudPidByName(string name, out string pid)
        {
            string via;
            string key = (name ?? "").Trim();
            if (key.Length == 0) { pid = null; return false; }
            return LookupDirectory(key, out pid, out via) == LookupKind.Found;
        }

        // ============================================================ Unity 启动（默认关 ⇒ 不建对象；只在 Enabled 时挂隐藏泵）

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            try
            {
                if (!SocialCloudRuntime.Enabled) return;   // 默认关：零 GameObject
                EnsurePump();
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "auto-boot failed: " + e.GetType().Name); }
        }

        static void EnsurePump()
        {
            if (_pump != null || !Application.isPlaying) return;
            var go = new GameObject("[WF] CloudFriendsBridge");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _pump = go.AddComponent<SocialCloudFriendsBridgePump>();
            Debug.Log(LogPrefix + "hidden pump started (social cloud enabled; friends.list poll every " + FriendsPollIntervalSeconds + "s, directory.list every " + DirectoryPollIntervalSeconds + "s)");
        }

        // ============================================================ 主线程泵（每帧 / 自检手动）

        /// <summary>主线程一拍：只在 `Enabled` 且云在线时累计时钟、调度 `friends.list` / `directory.list`；
        /// 离线 / 降级 / 登出 / 401 / 换号 / 会话重启 ⇒ 撤云叠加并按本地离线表恢复投影 + 广播刷新。</summary>
        public static void Tick(float deltaSeconds)
        {
            try
            {
                if (!SocialCloudRuntime.Enabled)
                {
                    if (_wasOnline || _overlayFriends != null || _pendingAdd != null || _pendingRemove != null || _friendsLoaded || _directoryLoaded || _directory != null)
                        OnWentOffline("disabled");
                    return;
                }
                SocialCloudStatus st;
                try { st = SocialCloudRuntime.Status; } catch (Exception) { return; }
                if (st == null || !st.IsCloudOnline)
                {
                    string mode = st != null && !string.IsNullOrEmpty(st.Mode) ? st.Mode : "offline";
                    if (_wasOnline || _overlayFriends != null || _pendingAdd != null || _pendingRemove != null || _friendsLoaded || _directoryLoaded || _directory != null)
                        OnWentOffline(mode);
                    return;
                }
                string pid = (st.Pid ?? "").Trim();
                if (pid.Length == 0) return;
                if (deltaSeconds < 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds)) deltaSeconds = 0f;
                _clock += deltaSeconds;
                int beat = st.BeatCount;
                bool restarted = _wasOnline && beat < _lastBeatCount;
                if (!_wasOnline || restarted || !string.Equals(_sessionPid, pid, StringComparison.Ordinal))
                {
                    PendingAdd oldAdd = _pendingAdd;
                    PendingRemove oldRemove = _pendingRemove;
                    bool switching = _wasOnline;
                    string oldPid = _sessionPid ?? "";
                    ClearSessionState();
                    _wasOnline = true;
                    _sessionPid = pid;
                    _lastBeatCount = beat;
                    // 在线瞬间就进入「云叠加 · 空表」：不再显示本地离线样例；首包回来再填充。
                    _overlayFriends = new List<SocialData.Friend>();
                    _nextFriendsAt = _clock;
                    _nextDirectoryAt = _clock;
                    _needFriends = true;
                    _needDirectory = true;
                    NotifyFriendsUiSafe();
                    Debug.Log(LogPrefix + (switching
                        ? "session switched/restarted (" + (oldPid.Length == 0 ? "<none>" : oldPid) + " -> " + pid + ", restarted=" + restarted + ")"
                        : "session online pid=" + pid)
                        + " ⇒ overlay reset; immediate friends.list + directory.list, then poll every " + FriendsPollIntervalSeconds + "s / " + DirectoryPollIntervalSeconds + "s");
                    FlushDirectoryWaiters(false);
                    if (oldAdd != null) DeliverAbandonedAdd(oldAdd, restarted ? "session_restarted" : "session_changed", MsgAddSessionChanged);
                    if (oldRemove != null) DeliverAbandonedRemove(oldRemove, restarted ? "session_restarted" : "session_changed", MsgRemoveSessionChanged);
                }
                _lastBeatCount = beat;
                if (!_friendsInFlight && (_needFriends || _clock >= _nextFriendsAt)) StartFriendsPoll();
                if (!_directoryInFlight && (_needDirectory || _clock >= _nextDirectoryAt)) StartDirectoryPoll();
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "tick failed: " + e.GetType().Name);
            }
        }

        /// <summary>自检用：驱动运行时主线程泵一拍 + 本桥一拍（假传输可在其中排空完成回调）。</summary>
        public static void PumpForTest(float deltaSeconds = 0f)
        {
            SocialCloudRuntime.PumpForTest(deltaSeconds);
            Tick(deltaSeconds);
        }

        /// <summary>自检/换局用：清空本桥全部静态态并撤掉云叠加（⛔ 不清运行时、不碰 PlayerPrefs、不碰离线存档）。</summary>
        public static void ResetForTest()
        {
            bool hadOverlay = _overlayFriends != null;
            _wasOnline = false; _sessionPid = null; _lastBeatCount = 0;
            _clock = 0f;
            ClearSessionState();
            _lastError = ""; _lastErrorMessage = ""; _lastOpSucceeded = false;
            _friendsPollCount = 0; _friendsOkCount = 0; _friendsFailCount = 0;
            _directoryPollCount = 0; _directoryOkCount = 0; _directoryFailCount = 0;
            _addDispatchCount = 0; _addOkCount = 0; _addErrCount = 0;
            _removeDispatchCount = 0; _removeOkCount = 0; _removeErrCount = 0;
            _overlayApplyCount = 0;
            _directoryWaiters.Clear();
            _pump = null;
            if (hadOverlay) NotifyFriendsUiSafe();
        }

        /// <summary>清掉会话级数据（叠加 / 缓存 / 在途票号 / 挂起写 / 待处理名册回调）。⛔ 不广播、不交付回调。</summary>
        static void ClearSessionState()
        {
            _overlayFriends = null;
            _overlayInfos = new List<CloudFriendInfo>();
            _overlayInfoByPid.Clear();
            _friendsLoaded = false; _friendsRev = -1;
            _directory = null; _directoryRev = -1; _directoryLoaded = false; _directoryAt = -1f;
            _friendsInFlight = false; _directoryInFlight = false; _needFriends = false; _needDirectory = false;
            _nextFriendsAt = 0f; _nextDirectoryAt = 0f;
            _friendsSerial++; _directorySerial++;
            _pendingAdd = null; _pendingRemove = null;
        }

        /// <summary>离开云在线态：撤叠加 → 还原本地离线投影 → 广播刷新；在途写如实记「结果未确认」并回调。</summary>
        static void OnWentOffline(string reason)
        {
            PendingAdd pa = _pendingAdd;
            PendingRemove pr = _pendingRemove;
            bool hadOnline = _wasOnline;
            bool hadOverlay = _overlayFriends != null;
            if (!hadOnline && !hadOverlay && pa == null && pr == null && !_friendsLoaded && !_directoryLoaded && _directory == null && _directoryWaiters.Count == 0)
                return;
            string why = string.IsNullOrEmpty(reason) ? SocialCloudCodes.DegradedOffline : reason;
            _wasOnline = false; _sessionPid = null; _lastBeatCount = 0;
            ClearSessionState();
            // 还原本地离线投影：若本进程还没载入过离线仓库，按正常启动口径载入一次（不写云数据）；已载入则本地表原样未动。
            try { if (!SocialOfflineStore.Loaded) SocialOfflineStore.EnsureLoaded(); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "restore offline store failed: " + e.GetType().Name); }
            if (hadOverlay) NotifyFriendsUiSafe();
            if (hadOnline || hadOverlay || pa != null || pr != null)
                Debug.LogWarning(LogPrefix + "offline/degraded (" + why + "): 云叠加已撤回到本地离线投影；在途写=" + ((pa != null || pr != null) ? "结果未确认(不是成功)" : "无"));
            FlushDirectoryWaiters(false);
            if (pa != null) DeliverAbandonedAdd(pa, why, MsgAddOffline);
            if (pr != null) DeliverAbandonedRemove(pr, why, MsgRemoveOffline);
        }

        static void DeliverAbandonedAdd(PendingAdd pa, string code, string msg)
        {
            if (pa == null) return;
            _addErrCount++; _lastOpSucceeded = false; _lastError = code ?? ""; _lastErrorMessage = msg ?? "";
            ToastError(msg);
            Debug.LogWarning(LogPrefix + "friends.add abandoned code=" + code + " target=" + (pa.TargetPid ?? "<unresolved>") + " name=\"" + (pa.TargetName ?? "") + "\" ⇒ 结果未确认（不是成功）");
            Deliver(pa.Done, new SocialCloudFriendOpResult
            {
                Success = false, Kind = KindAdd, Code = code ?? "", Error = code ?? "", Message = msg ?? "",
                TargetPid = pa.TargetPid ?? "", TargetName = pa.TargetName ?? "", ResolvedBy = pa.ResolvedBy ?? "", Unconfirmed = true,
            });
        }

        static void DeliverAbandonedRemove(PendingRemove pr, string code, string msg)
        {
            if (pr == null) return;
            _removeErrCount++; _lastOpSucceeded = false; _lastError = code ?? ""; _lastErrorMessage = msg ?? "";
            ToastError(msg);
            Debug.LogWarning(LogPrefix + "friends.remove abandoned code=" + code + " target=" + (pr.TargetPid ?? "") + " name=\"" + (pr.TargetName ?? "") + "\" ⇒ 结果未确认（不是成功）");
            Deliver(pr.Done, new SocialCloudFriendOpResult
            {
                Success = false, Kind = KindRemove, Code = code ?? "", Error = code ?? "", Message = msg ?? "",
                TargetPid = pr.TargetPid ?? "", TargetName = pr.TargetName ?? "", Unconfirmed = true,
            });
        }

        // ============================================================ 公开读/刷新入口

        /// <summary>🔶 立刻重拉好友列表 + 在线名册（仅云在线且有叠加态时；否则什么都不做）。</summary>
        public static void RefreshNow()
        {
            if (!CloudOnlineNow) return;
            RequestFriendsRefresh();
            RequestDirectoryRefresh();
        }

        /// <summary>🔶 立刻重拉 `directory.list`（仅云在线时）；`onDone` 在本次请求收口（成功或失败，主线程）回调一次。</summary>
        public static void RefreshDirectory(Action onDone = null)
        {
            if (!CloudOnlineNow) { SafeInvoke(onDone); FlushDirectoryWaiters(false); return; }
            if (onDone != null) _directoryWaiters.Add(delegate(bool ok) { SafeInvoke(onDone); });
            _directorySerial++;
            _directoryInFlight = false;
            _needDirectory = true;
            _nextDirectoryAt = _clock;
            StartDirectoryPoll();
        }

        // ============================================================ 轮询（读）

        static void StartFriendsPoll()
        {
            _needFriends = false;
            _friendsInFlight = true;
            int serial = ++_friendsSerial;
            _nextFriendsAt = _clock + FriendsPollIntervalSeconds;
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.FriendsList, "{}", delegate(SocialCloudResult r) { OnFriendsResult(serial, r); });
            }
            catch (Exception e)
            {
                if (serial == _friendsSerial) { _friendsInFlight = false; _nextFriendsAt = _clock + RetrySeconds; }
                Debug.LogWarning(LogPrefix + "friends.list dispatch threw " + e.GetType().Name);
            }
        }

        static void OnFriendsResult(int serial, SocialCloudResult r)
        {
            if (serial != _friendsSerial) return;                 // 已被更新的请求/会话切换作废 ⇒ 静默丢弃
            _friendsInFlight = false;
            _friendsPollCount++;
            if (r != null && r.Success)
            {
                var dto = ParseJson<FriendsListDto>(r.ResponseJson);
                if (dto == null || !dto.ok || dto.friends == null)
                {
                    _friendsFailCount++;
                    _lastError = SocialCloudCodes.MalformedResponse;
                    _nextFriendsAt = _clock + RetrySeconds;
                    Debug.LogWarning(LogPrefix + "friends.list malformed response (kept previous overlay); will retry");
                    return;
                }
                if (!ApplyFriendsList(dto.friends, dto.rev, "friends.list"))
                {
                    _needFriends = true; _nextFriendsAt = _clock;   // 比已应用 rev 旧 ⇒ 不覆盖，立刻重拉
                    return;
                }
                _friendsOkCount++;
                return;
            }
            _friendsFailCount++;
            string code = r != null ? (r.Code ?? "") : SocialCloudCodes.Network;
            int http = r != null ? r.HttpStatus : 0;
            _lastError = code;
            Debug.LogWarning(LogPrefix + "friends.list poll failed code=" + code + " http=" + http);
            if (!CloudOnlineNow) { OnWentOffline(code); return; }
            _nextFriendsAt = _clock + RetrySeconds;             // 语义失败但运行时仍在线 ⇒ 保留旧叠加，稍后重试
        }

        static void StartDirectoryPoll()
        {
            _needDirectory = false;
            _directoryInFlight = true;
            int serial = ++_directorySerial;
            _nextDirectoryAt = _clock + DirectoryPollIntervalSeconds;
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.DirectoryList, "{}", delegate(SocialCloudResult r) { OnDirectoryResult(serial, r); });
            }
            catch (Exception e)
            {
                if (serial == _directorySerial) { _directoryInFlight = false; _nextDirectoryAt = _clock + RetrySeconds; }
                Debug.LogWarning(LogPrefix + "directory.list dispatch threw " + e.GetType().Name);
                FlushDirectoryWaiters(false);
            }
        }

        static void OnDirectoryResult(int serial, SocialCloudResult r)
        {
            if (serial != _directorySerial) return;
            _directoryInFlight = false;
            _directoryPollCount++;
            if (r != null && r.Success)
            {
                var dto = ParseJson<DirectoryListDto>(r.ResponseJson);
                if (dto == null || !dto.ok || dto.players == null)
                {
                    _directoryFailCount++; _lastError = SocialCloudCodes.MalformedResponse;
                    _nextDirectoryAt = _clock + RetrySeconds;
                    Debug.LogWarning(LogPrefix + "directory.list malformed response (kept previous directory); will retry");
                    FlushDirectoryWaiters(false);
                    return;
                }
                _directory = dto.players;
                _directoryRev = dto.rev;
                _directoryLoaded = true;
                _directoryAt = _clock;
                _directoryOkCount++;
                FlushDirectoryWaiters(true);
                return;
            }
            _directoryFailCount++;
            string code = r != null ? (r.Code ?? "") : SocialCloudCodes.Network;
            int http = r != null ? r.HttpStatus : 0;
            _lastError = code;
            Debug.LogWarning(LogPrefix + "directory.list poll failed code=" + code + " http=" + http);
            if (!CloudOnlineNow) { OnWentOffline(code); return; }
            _nextDirectoryAt = _clock + RetrySeconds;
            FlushDirectoryWaiters(false);
        }

        static void FlushDirectoryWaiters(bool success)
        {
            if (_directoryWaiters.Count == 0) return;
            var copy = _directoryWaiters.ToArray();
            _directoryWaiters.Clear();
            for (int i = 0; i < copy.Length; i++)
            {
                try { if (copy[i] != null) copy[i](success); }
                catch (Exception e) { Debug.LogWarning(LogPrefix + "directory waiter threw " + e.GetType().Name); }
            }
        }

        /// <summary>作废在途 friends.list 并立刻重发一次（写回包不可用 / 过期 / 写失败后对账用）。</summary>
        static void RequestFriendsRefresh()
        {
            if (!CloudOnlineNow || _overlayFriends == null) return;
            _friendsSerial++;
            _friendsInFlight = false;
            _needFriends = true;
            _nextFriendsAt = _clock;
            StartFriendsPoll();
        }

        /// <summary>作废在途 directory.list 并立刻重发一次。</summary>
        static void RequestDirectoryRefresh()
        {
            if (!CloudOnlineNow) return;
            _directorySerial++;
            _directoryInFlight = false;
            _needDirectory = true;
            _nextDirectoryAt = _clock;
            StartDirectoryPoll();
        }

        // ============================================================ 服务器快照 → 内存叠加（只读投影；⛔ 不写盘）

        /// <summary>把一次 `friends[]` 快照应用为当前叠加。返回 false ⇒ 未应用（非叠加态 / rev 比已应用的旧）。</summary>
        static bool ApplyFriendsList(CloudPlayerDto[] rows, long rev, string source)
        {
            if (_overlayFriends == null) return false;
            if (rev < _friendsRev) return false;
            _friendsRev = rev;

            var newFriends = new List<SocialData.Friend>();
            var newInfos = new List<CloudFriendInfo>();
            int skipped, duplicates;
            ProjectRows(rows, newFriends, newInfos, out skipped, out duplicates);

            bool firstLoad = !_friendsLoaded;
            _friendsLoaded = true;
            bool changed = !SameFriendRows(_overlayFriends, newFriends);
            if (changed || firstLoad) _overlayFriends = newFriends;

            // 扩展摘要每次都跟服务器最新（lastSeen 会随心跳前进，但 UI 只看 name/online ⇒ 不因此重建好友页）。
            _overlayInfos = newInfos;
            _overlayInfoByPid.Clear();
            for (int i = 0; i < newInfos.Count; i++) _overlayInfoByPid[newInfos[i].Pid] = newInfos[i];

            if (skipped > 0 || duplicates > 0)
                Debug.LogWarning(LogPrefix + source + " ignored rows: skipped=" + skipped + " duplicates=" + duplicates + "（合成/离线 id 或无名字的行不进入云叠加）");
            if (changed)
            {
                _overlayApplyCount++;
                int onlineN = 0;
                for (int i = 0; i < newFriends.Count; i++) if (newFriends[i].Online) onlineN++;
                Debug.Log(LogPrefix + source + " overlay updated n=" + newFriends.Count + " online=" + onlineN + " rev=" + rev);
                NotifyFriendsUiSafe();
            }
            else if (firstLoad)
            {
                Debug.Log(LogPrefix + source + " first snapshot loaded n=" + newFriends.Count + " rev=" + rev);
            }
            return true;
        }

        /// <summary>服务器玩家摘要 → D4 `SocialData.Friend`（只 Connected(3)/Disconnected(1)）+ 扩展摘要。⛔ 合成 id / 空名字行丢弃。</summary>
        static void ProjectRows(CloudPlayerDto[] rows, List<SocialData.Friend> friends, List<CloudFriendInfo> infos, out int skipped, out int duplicates)
        {
            skipped = 0; duplicates = 0;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (rows == null) return;
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) { skipped++; continue; }
                string pid = (r.pid ?? "").Trim();
                if (!IsCloudPid(pid)) { skipped++; continue; }
                string name = (r.name ?? "").Trim();
                if (name.Length == 0 && r.profile != null) name = (r.profile.name ?? "").Trim();
                if (name.Length == 0) { skipped++; continue; }
                if (!seen.Add(pid)) { duplicates++; continue; }
                infos.Add(new CloudFriendInfo
                {
                    Pid = pid,
                    Name = name,
                    Online = r.online,
                    LastSeenMs = r.lastSeen,
                    LastSeenAt = r.lastSeenAt ?? "",
                    Guest = r.guest,
                    ProfileName = r.profile != null ? (r.profile.name ?? "") : "",
                    AvatarId = r.profile != null ? (r.profile.avatarId ?? "") : "",
                    TitleId = r.profile != null ? (r.profile.titleId ?? "") : "",
                    BorderId = r.profile != null ? (r.profile.borderId ?? "") : "",
                });
                friends.Add(new SocialData.Friend
                {
                    Name = name,
                    Id = pid,
                    Online = r.online,
                    Status = r.online ? 3 : 1,      // 原版 ChatPlayerStatus：3 Connected / 1 Disconnected（服务器只给 online 布尔 ⇒ 不发明 Away(2)）
                });
            }
        }

        static bool SameFriendRows(List<SocialData.Friend> a, List<SocialData.Friend> b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                var x = a[i]; var y = b[i];
                if (x == null || y == null) { if (x != y) return false; continue; }
                if (!string.Equals(x.Id ?? "", y.Id ?? "", StringComparison.Ordinal)) return false;
                if (!string.Equals(x.Name ?? "", y.Name ?? "", StringComparison.Ordinal)) return false;
                if (x.Status != y.Status || x.Online != y.Online) return false;
            }
            return true;
        }

        static void NotifyFriendsUiSafe()
        {
            try { SocialOfflineStore.NotifyFriendsChangedExternally(); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "friends UI notify failed: " + e.GetType().Name); }
        }

        // ============================================================ 加好友（按名字 → 名册解析真实云 pid → friends.add）

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：云在线时 FriendsTab 的 Add Friend 入口（名字来自搜索框 Trim 后）。
        /// 返回 false ⇔ 此刻不是云在线（调用方应走原离线 `SocialOfflineStore.AddFriendByName`）；返回 true ⇔ 云已接管
        /// （可能已发请求，也可能立即以可读错误收口 —— ⛔ 绝不落回离线假装成功）。`done` 在主线程恰好回调一次（若接管失败/成功都回调）。
        /// 云在线时若已有在途写 / 名册解析失败 / 查无此人 / 同名不唯一 / 服务器拒绝 / 传输失败 ⇒ `Success=false` + 可读 `Message`（同时有错误 toast）。</summary>
        public static bool TryBeginAddFriendByName(string rawName, Action<SocialCloudFriendOpResult> done = null)
        {
            if (!CloudOnlineNow) return false;
            string name = (rawName ?? "").Trim();
            var info = new SocialCloudFriendOpResult { Kind = KindAdd, TargetName = name };
            if (name.Length == 0)
            {
                DeliverLocalFailure(done, info, "bad_name", "请输入要添加的玩家名字。");
                return true;
            }
            if (_pendingAdd != null || _pendingRemove != null)
            {
                DeliverLocalFailure(done, info, SocialCloudCodes.Busy, MsgBusy);
                return true;
            }
            if (_overlayFriends == null)
            {
                DeliverLocalFailure(done, info, "cloud_syncing", MsgSyncing);
                return true;
            }
            SocialCloudStatus st;
            try { st = SocialCloudRuntime.Status; } catch (Exception) { st = null; }
            string myPid = st != null ? (st.Pid ?? "").Trim() : "";
            string myName = st != null ? (st.Name ?? "").Trim() : "";
            if (myName.Length > 0 && string.Equals(name, myName, StringComparison.OrdinalIgnoreCase))
            {
                DeliverLocalFailure(done, info, "cannot_friend_self", "不能添加自己为好友。");
                return true;
            }
            // 已经是好友（按名，忽略大小写）⇒ 不发重复请求
            for (int i = 0; i < _overlayFriends.Count; i++)
            {
                var f = _overlayFriends[i];
                if (f != null && string.Equals((f.Name ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase))
                {
                    info.Success = true; info.Already = true; info.TargetPid = f.Id ?? ""; info.TargetName = f.Name ?? name;
                    info.Message = "「" + name + "」已经在你的好友列表中。";
                    Deliver(done, info);
                    return true;
                }
            }
            // ① 先查名册缓存（精确同名优先 → 忽略大小写唯一命中）
            string pid; string via;
            LookupKind look = LookupDirectory(name, out pid, out via);
            if (look == LookupKind.Ambiguous)
            {
                DeliverLocalFailure(done, info, "ambiguous_name", "名册中有多个同名玩家「" + name + "」，无法唯一确定要添加谁，未发送好友请求。");
                return true;
            }
            if (look == LookupKind.Found && string.Equals(pid, myPid, StringComparison.Ordinal))
            {
                DeliverLocalFailure(done, info, "cannot_friend_self", "不能添加自己为好友。");
                return true;
            }
            var pa = new PendingAdd { TargetName = name, Done = done };
            if (look == LookupKind.Found)
            {
                // 已解析到真实云 pid：若该 pid 已在好友列表（名字大小写不同）⇒ 已是好友
                for (int i = 0; i < _overlayFriends.Count; i++)
                {
                    var f = _overlayFriends[i];
                    if (f != null && string.Equals(f.Id ?? "", pid, StringComparison.Ordinal))
                    {
                        info.Success = true; info.Already = true; info.TargetPid = f.Id ?? ""; info.TargetName = f.Name ?? name;
                        info.Message = "「" + (f.Name ?? name) + "」已经在你的好友列表中。";
                        Deliver(done, info);
                        return true;
                    }
                }
                pa.TargetPid = pid; pa.ResolvedBy = via;
                _pendingAdd = pa;
                SendAdd(pa);
                return true;
            }
            // ② 缓存未命中 / 过期 ⇒ 立刻重拉一次 directory.list，回包后再解析（期间 _pendingAdd 占位防重入）
            _pendingAdd = pa;
            _directoryWaiters.Add(delegate(bool ok) { OnDirectoryReadyForAdd(pa, ok); });
            try { RefreshDirectory(null); }
            catch (Exception e)
            {
                if (ReferenceEquals(_pendingAdd, pa))
                {
                    _pendingAdd = null;
                    _addErrCount++; _lastOpSucceeded = false;
                    Debug.LogWarning(LogPrefix + "directory refresh for add threw " + e.GetType().Name);
                    DeliverLocalFailure(pa.Done, info, SocialCloudCodes.InternalError, "好友名册刷新失败，请稍后重试。");
                }
            }
            return true;
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：云在线时「聊天消息选项 / 联盟成员选项」的 Add as a friend 入口（目标 pid = 消息的 senderPid / 成员的服务器 pid）。
        /// 返回 false ⇔ 此刻不是云在线（调用方原样走旧离线 `SocialOfflineStore.AddFriend`）；返回 true ⇔ 云已接管（可能已发 `friends.add`，
        /// 也可能立即以可读错误收口 —— ⛔ 绝不写本地离线表、⛔ 绝不落回离线假装成功）。`done` 在主线程恰好回调一次。
        /// pid 缺失 / 非法 / 合成 id（`offline-*` / `wf-seed*` …）⇒ `bad_pid`；是自己 ⇒ `cannot_friend_self`（不发请求）；
        /// 已是云好友 ⇒ `Success=true, Already=true`（不发重复请求）；否则走与按名路径相同的 `SendAdd` → `OnAddResult`
        /// （只有回包 `ok:true` 才应用 `friends[]` 叠加 + 成功 toast；失败按 code 映射可读错误并重拉对账；传输失败如实记未确认并回退离线视图）。</summary>
        public static bool TryBeginAddFriendByPid(string pid, string name, Action<SocialCloudFriendOpResult> done = null)
        {
            if (!CloudOnlineNow) return false;
            string targetPid = (pid ?? "").Trim();
            string display = (name ?? "").Trim();
            if (display.Length == 0) display = DirectoryNameForPid(targetPid);   // 名字只是展示用：缺失时从名册缓存补（只读）
            var info = new SocialCloudFriendOpResult { Kind = KindAdd, TargetPid = targetPid, TargetName = display };
            if (!IsCloudPid(targetPid))
            {
                DeliverLocalFailure(done, info, "bad_pid", "目标玩家标识不是有效的自有云账号，未发送好友请求。");
                return true;
            }
            if (display.Length == 0) display = targetPid;
            info.TargetName = display;
            if (_pendingAdd != null || _pendingRemove != null)
            {
                DeliverLocalFailure(done, info, SocialCloudCodes.Busy, MsgBusy);
                return true;
            }
            if (_overlayFriends == null)
            {
                DeliverLocalFailure(done, info, "cloud_syncing", MsgSyncing);
                return true;
            }
            SocialCloudStatus st;
            try { st = SocialCloudRuntime.Status; } catch (Exception) { st = null; }
            string myPid = st != null ? (st.Pid ?? "").Trim() : "";
            if (myPid.Length > 0 && string.Equals(targetPid, myPid, StringComparison.Ordinal))
            {
                DeliverLocalFailure(done, info, "cannot_friend_self", "不能添加自己为好友。");
                return true;
            }
            // 已经是好友（同一真实云 pid）⇒ 不发重复请求（与按名路径同一语义）
            for (int i = 0; i < _overlayFriends.Count; i++)
            {
                var f = _overlayFriends[i];
                if (f != null && string.Equals((f.Id ?? "").Trim(), targetPid, StringComparison.Ordinal))
                {
                    info.Success = true; info.Already = true; info.TargetPid = f.Id ?? targetPid; info.TargetName = f.Name ?? display;
                    info.Message = "「" + info.TargetName + "」已经在你的好友列表中。";
                    Deliver(done, info);
                    return true;
                }
            }
            var pa = new PendingAdd { TargetName = display, TargetPid = targetPid, ResolvedBy = "pid", Done = done };
            _pendingAdd = pa;
            SendAdd(pa);
            return true;
        }

        /// <summary>按真实云 pid 在名册缓存里找显示名（只读、不触发网络；找不到 = ""）。</summary>
        static string DirectoryNameForPid(string pid)
        {
            if (string.IsNullOrEmpty(pid) || _directory == null || !_directoryLoaded) return "";
            for (int i = 0; i < _directory.Length; i++)
            {
                var row = _directory[i];
                if (row == null || !string.Equals((row.pid ?? "").Trim(), pid, StringComparison.Ordinal)) continue;
                string rn = RowName(row);
                if (rn.Length > 0) return rn;
            }
            return "";
        }

        static void OnDirectoryReadyForAdd(PendingAdd pa, bool ok)
        {
            if (pa == null || !ReferenceEquals(_pendingAdd, pa)) return;
            if (!CloudOnlineNow)
            {
                FailPendingAdd(pa, SocialCloudCodes.DegradedOffline, MsgAddOffline, true);
                OnWentOffline(SocialCloudCodes.DegradedOffline);
                return;
            }
            if (!ok)
            {
                string code = string.IsNullOrEmpty(_lastError) ? SocialCloudCodes.Network : _lastError;
                FailPendingAdd(pa, code, "自有云名册刷新失败，未能添加好友，请稍后重试。", false);
                return;
            }
            string pid; string via;
            LookupKind look = LookupDirectory(pa.TargetName, out pid, out via);
            if (look == LookupKind.Ambiguous)
            {
                FailPendingAdd(pa, "ambiguous_name", "名册中有多个同名玩家「" + pa.TargetName + "」，无法唯一确定要添加谁，未发送好友请求。", false);
                return;
            }
            if (look != LookupKind.Found)
            {
                FailPendingAdd(pa, "not_found", "未在自有云名册中找到玩家「" + pa.TargetName + "」，未发送好友请求；请确认对方已注册自有云账号。", false);
                return;
            }
            string myPid = "";
            try { var st = SocialCloudRuntime.Status; if (st != null) myPid = (st.Pid ?? "").Trim(); } catch (Exception) { }
            if (myPid.Length > 0 && string.Equals(pid, myPid, StringComparison.Ordinal))
            {
                FailPendingAdd(pa, "cannot_friend_self", "不能添加自己为好友。", false);
                return;
            }
            pa.TargetPid = pid; pa.ResolvedBy = via;
            SendAdd(pa);
        }

        static void SendAdd(PendingAdd pa)
        {
            if (pa == null || !ReferenceEquals(_pendingAdd, pa)) return;
            if (!CloudOnlineNow) { FailPendingAdd(pa, SocialCloudCodes.DegradedOffline, MsgAddOffline, true); return; }
            string pid = (pa.TargetPid ?? "").Trim();
            if (!IsCloudPid(pid)) { FailPendingAdd(pa, "bad_pid", "目标玩家标识不是有效的自有云账号，未发送好友请求。", false); return; }
            string body;
            try { body = JsonUtility.ToJson(new FriendTargetRequest { targetPid = pid }); }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "friends.add body serialize failed " + e.GetType().Name);
                FailPendingAdd(pa, SocialCloudCodes.InternalError, "好友请求构造失败，请稍后重试。", false);
                return;
            }
            _addDispatchCount++;
            Debug.Log(LogPrefix + "friends.add -> target=" + pid + " name=\"" + pa.TargetName + "\" via=" + (pa.ResolvedBy ?? ""));
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.FriendsAdd, body, delegate(SocialCloudResult r) { OnAddResult(pa, pid, r); });
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "friends.add dispatch threw " + e.GetType().Name);
                if (ReferenceEquals(_pendingAdd, pa)) FailPendingAdd(pa, SocialCloudCodes.InternalError, "好友请求发送失败，请稍后重试。", true);
            }
        }

        static void OnAddResult(PendingAdd pa, string pid, SocialCloudResult r)
        {
            if (!ReferenceEquals(_pendingAdd, pa)) return;        // 已作废/被会话切换收走 ⇒ 静默
            _pendingAdd = null;
            string name = pa.TargetName ?? "";
            if (r != null && r.Success)
            {
                var dto = ParseJson<FriendsAddDto>(r.ResponseJson);
                if (dto == null || !dto.ok || dto.friends == null)
                {
                    _addErrCount++; _lastOpSucceeded = false;
                    string mm = CloudOnlineNow ? MsgAddMalformedOnline : MsgAddOffline;
                    _lastError = SocialCloudCodes.MalformedResponse; _lastErrorMessage = mm;
                    ToastError(mm);
                    Debug.LogWarning(LogPrefix + "friends.add ok envelope but malformed payload target=" + pid + " ⇒ 结果未确认，重拉对账");
                    var fres = new SocialCloudFriendOpResult
                    {
                        Success = false, Kind = KindAdd, Code = SocialCloudCodes.MalformedResponse, Error = SocialCloudCodes.MalformedResponse,
                        Message = mm, TargetPid = pid, TargetName = name, ResolvedBy = pa.ResolvedBy ?? "", Unconfirmed = true,
                    };
                    if (CloudOnlineNow) { RequestFriendsRefresh(); RequestDirectoryRefresh(); }
                    else OnWentOffline(SocialCloudCodes.MalformedResponse);
                    Deliver(pa.Done, fres);
                    return;
                }
                bool applied = ApplyFriendsList(dto.friends, dto.rev, "friends.add");
                _addOkCount++; _lastOpSucceeded = true; _lastError = ""; _lastErrorMessage = "";
                bool already = dto.already;
                var res = new SocialCloudFriendOpResult
                {
                    Success = true, Kind = KindAdd, Already = already, TargetPid = pid, TargetName = name, ResolvedBy = pa.ResolvedBy ?? "",
                    FriendCount = dto.friends.Length,
                    Message = already ? ("「" + name + "」已经在你的好友列表中。") : ("已添加好友「" + name + "」。"),
                };
                Toast(res.Message);
                Debug.Log(LogPrefix + "friends.add ok target=" + pid + " already=" + already + " rev=" + dto.rev + " n=" + dto.friends.Length + " via=" + (pa.ResolvedBy ?? ""));
                if (!applied) RequestFriendsRefresh();             // 回包列表比已应用 rev 旧 ⇒ 不覆盖，立刻重拉
                Deliver(pa.Done, res);
                return;
            }
            string code = r != null ? (r.Code ?? "") : SocialCloudCodes.Network;
            int http = r != null ? r.HttpStatus : 0;
            string rawErr = r != null ? (r.Error ?? "") : "";
            _addErrCount++; _lastOpSucceeded = false;
            if (CloudOnlineNow)
            {
                string msg = HumanError(KindAdd, code, rawErr, name);
                _lastError = code; _lastErrorMessage = msg;
                ToastError(msg);
                Debug.LogWarning(LogPrefix + "friends.add rejected/failed target=" + pid + " code=" + code + " http=" + http + " ⇒ 不加入好友，重拉 friends.list + directory.list（服务器为准）");
                var fres = new SocialCloudFriendOpResult
                {
                    Success = false, Kind = KindAdd, Code = code, Error = string.IsNullOrEmpty(rawErr) ? code : rawErr, Message = msg,
                    TargetPid = pid, TargetName = name, ResolvedBy = pa.ResolvedBy ?? "", Unconfirmed = (http == 0 || http >= 500),
                };
                RequestFriendsRefresh();
                RequestDirectoryRefresh();
                Deliver(pa.Done, fres);
                return;
            }
            // 运行时已降级 / 401 / 离线：结果未确认，立刻回退离线视图（不把这次点击算成功，也不假造好友）
            _lastError = code; _lastErrorMessage = MsgAddOffline;
            ToastError(MsgAddOffline);
            Debug.LogWarning(LogPrefix + "friends.add unconfirmed target=" + pid + " code=" + code + " http=" + http + " mode=" + ((r != null ? r.ModeName : "") ?? "") + " ⇒ 回退离线本地视图");
            var ores = new SocialCloudFriendOpResult
            {
                Success = false, Kind = KindAdd, Code = code, Error = string.IsNullOrEmpty(rawErr) ? code : rawErr, Message = MsgAddOffline,
                TargetPid = pid, TargetName = name, ResolvedBy = pa.ResolvedBy ?? "", Unconfirmed = true,
            };
            OnWentOffline(code);
            Deliver(pa.Done, ores);
        }

        static void FailPendingAdd(PendingAdd pa, string code, string message, bool unconfirmed)
        {
            if (pa == null || !ReferenceEquals(_pendingAdd, pa)) return;
            _pendingAdd = null;
            _addErrCount++; _lastOpSucceeded = false;
            _lastError = code ?? ""; _lastErrorMessage = message ?? "";
            ToastError(message);
            Debug.LogWarning(LogPrefix + "friends.add failed target=" + (string.IsNullOrEmpty(pa.TargetPid) ? "<unresolved>" : pa.TargetPid) + " name=\"" + (pa.TargetName ?? "") + "\" code=" + code + (unconfirmed ? " (unconfirmed)" : ""));
            Deliver(pa.Done, new SocialCloudFriendOpResult
            {
                Success = false, Kind = KindAdd, Code = code ?? "", Error = code ?? "", Message = message ?? "",
                TargetPid = pa.TargetPid ?? "", TargetName = pa.TargetName ?? "", ResolvedBy = pa.ResolvedBy ?? "", Unconfirmed = unconfirmed,
            });
        }

        // ============================================================ 名册查找（真实云 pid；精确同名 → 忽略大小写唯一）

        enum LookupKind { NotFound, Found, Ambiguous }

        static string RowName(CloudPlayerDto r)
        {
            if (r == null) return "";
            string n = (r.name ?? "").Trim();
            if (n.Length == 0 && r.profile != null) n = (r.profile.name ?? "").Trim();
            return n;
        }

        static LookupKind LookupDirectory(string name, out string pid, out string via)
        {
            pid = null; via = "";
            string key = (name ?? "").Trim();
            if (key.Length == 0) return LookupKind.NotFound;
            if (_directory == null || !_directoryLoaded || _directoryAt < 0f) return LookupKind.NotFound;
            if (_clock - _directoryAt > DirectoryCacheMaxAgeSeconds) return LookupKind.NotFound;
            var exact = new HashSet<string>(StringComparer.Ordinal);
            var ci = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _directory.Length; i++)
            {
                var row = _directory[i];
                if (row == null) continue;
                string rp = (row.pid ?? "").Trim();
                if (!IsCloudPid(rp)) continue;                     // 合成 / 非法 id 不参与解析
                string rn = RowName(row);
                if (rn.Length == 0) continue;
                if (string.Equals(rn, key, StringComparison.Ordinal)) exact.Add(rp);
                if (string.Equals(rn, key, StringComparison.OrdinalIgnoreCase)) ci.Add(rp);
            }
            if (exact.Count == 1)
            {
                foreach (var p in exact) pid = p;
                via = "directory-exact";
                return LookupKind.Found;
            }
            if (exact.Count > 1) return LookupKind.Ambiguous;
            if (ci.Count == 1)
            {
                foreach (var p in ci) pid = p;
                via = "directory-ci";
                return LookupKind.Found;
            }
            if (ci.Count > 1) return LookupKind.Ambiguous;
            return LookupKind.NotFound;
        }

        // ============================================================ 删好友（真实云好友 → friends.remove）

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：云在线时 FriendsTab 行内 Delete 确认框后的入口。
        /// 返回 false ⇔ 此刻不是云在线，或该行不是真实云 pid（合成/离线本地 id）⇒ 调用方原样走旧离线 `SocialOfflineStore.RemoveFriend`；
        /// 返回 true ⇔ 云已接管（已发 `friends.remove`，或立即以可读错误收口/成功回调）。云在线时绝不改动本地离线好友表。</summary>
        public static bool TryBeginRemoveFriend(SocialData.Friend friend, Action<SocialCloudFriendOpResult> done = null)
        {
            if (!CloudOnlineNow) return false;
            if (friend == null) return false;
            string pid = (friend.Id ?? "").Trim();
            if (!IsCloudPid(pid)) return false;                  // 合成 / 本地 id 不走云
            string name = (friend.Name ?? "").Trim();
            var info = new SocialCloudFriendOpResult { Kind = KindRemove, TargetPid = pid, TargetName = name };
            if (_pendingAdd != null || _pendingRemove != null)
            {
                DeliverLocalFailure(done, info, SocialCloudCodes.Busy, MsgBusy);
                return true;
            }
            if (_overlayFriends == null)
            {
                DeliverLocalFailure(done, info, "cloud_syncing", MsgSyncing);
                return true;
            }
            var pr = new PendingRemove { TargetPid = pid, TargetName = name, Done = done };
            _pendingRemove = pr;
            SendRemove(pr);
            return true;
        }

        static void SendRemove(PendingRemove pr)
        {
            if (pr == null || !ReferenceEquals(_pendingRemove, pr)) return;
            if (!CloudOnlineNow) { FailPendingRemove(pr, SocialCloudCodes.DegradedOffline, MsgRemoveOffline, true); return; }
            if (!IsCloudPid(pr.TargetPid)) { FailPendingRemove(pr, "bad_pid", "目标玩家标识不合法，删除好友未发送。", false); return; }
            string body;
            try { body = JsonUtility.ToJson(new FriendTargetRequest { targetPid = pr.TargetPid }); }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "friends.remove body serialize failed " + e.GetType().Name);
                FailPendingRemove(pr, SocialCloudCodes.InternalError, "删除好友请求构造失败，请稍后重试。", false);
                return;
            }
            _removeDispatchCount++;
            Debug.Log(LogPrefix + "friends.remove -> target=" + pr.TargetPid + " name=\"" + pr.TargetName + "\"");
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.FriendsRemove, body, delegate(SocialCloudResult r) { OnRemoveResult(pr, r); });
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "friends.remove dispatch threw " + e.GetType().Name);
                if (ReferenceEquals(_pendingRemove, pr)) FailPendingRemove(pr, SocialCloudCodes.InternalError, "删除好友请求发送失败，请稍后重试。", true);
            }
        }

        static void OnRemoveResult(PendingRemove pr, SocialCloudResult r)
        {
            if (!ReferenceEquals(_pendingRemove, pr)) return;
            _pendingRemove = null;
            string name = pr.TargetName ?? "";
            if (r != null && r.Success)
            {
                var dto = ParseJson<FriendsRemoveDto>(r.ResponseJson);
                if (dto == null || !dto.ok || dto.friends == null)
                {
                    _removeErrCount++; _lastOpSucceeded = false;
                    string mm = CloudOnlineNow ? MsgRemoveMalformedOnline : MsgRemoveOffline;
                    _lastError = SocialCloudCodes.MalformedResponse; _lastErrorMessage = mm;
                    ToastError(mm);
                    Debug.LogWarning(LogPrefix + "friends.remove ok envelope but malformed payload target=" + pr.TargetPid + " ⇒ 结果未确认，重拉对账");
                    var fres = new SocialCloudFriendOpResult
                    {
                        Success = false, Kind = KindRemove, Code = SocialCloudCodes.MalformedResponse, Error = SocialCloudCodes.MalformedResponse,
                        Message = mm, TargetPid = pr.TargetPid, TargetName = name, Unconfirmed = true,
                    };
                    if (CloudOnlineNow) RequestFriendsRefresh();
                    else OnWentOffline(SocialCloudCodes.MalformedResponse);
                    Deliver(pr.Done, fres);
                    return;
                }
                bool applied = ApplyFriendsList(dto.friends, dto.rev, "friends.remove");
                _removeOkCount++; _lastOpSucceeded = true; _lastError = ""; _lastErrorMessage = "";
                bool removed = dto.removed > 0;
                string msg = removed ? ("已删除好友「" + name + "」。") : ("「" + name + "」已不在好友列表中（服务器已确认）。");
                var res = new SocialCloudFriendOpResult
                {
                    Success = true, Kind = KindRemove, Removed = removed, TargetPid = pr.TargetPid, TargetName = name,
                    FriendCount = dto.friends.Length, Message = msg,
                };
                Toast(msg);
                Debug.Log(LogPrefix + "friends.remove ok target=" + pr.TargetPid + " removed=" + dto.removed + " rev=" + dto.rev + " n=" + dto.friends.Length);
                if (!applied) RequestFriendsRefresh();
                Deliver(pr.Done, res);
                return;
            }
            string code = r != null ? (r.Code ?? "") : SocialCloudCodes.Network;
            int http = r != null ? r.HttpStatus : 0;
            string rawErr = r != null ? (r.Error ?? "") : "";
            _removeErrCount++; _lastOpSucceeded = false;
            if (CloudOnlineNow)
            {
                string msg = HumanError(KindRemove, code, rawErr, name);
                _lastError = code; _lastErrorMessage = msg;
                ToastError(msg);
                Debug.LogWarning(LogPrefix + "friends.remove rejected/failed target=" + pr.TargetPid + " code=" + code + " http=" + http + " ⇒ 不删好友，重拉 friends.list（服务器为准）");
                var fres = new SocialCloudFriendOpResult
                {
                    Success = false, Kind = KindRemove, Code = code, Error = string.IsNullOrEmpty(rawErr) ? code : rawErr, Message = msg,
                    TargetPid = pr.TargetPid, TargetName = name, Unconfirmed = (http == 0 || http >= 500),
                };
                RequestFriendsRefresh();
                Deliver(pr.Done, fres);
                return;
            }
            _lastError = code; _lastErrorMessage = MsgRemoveOffline;
            ToastError(MsgRemoveOffline);
            Debug.LogWarning(LogPrefix + "friends.remove unconfirmed target=" + pr.TargetPid + " code=" + code + " http=" + http + " mode=" + ((r != null ? r.ModeName : "") ?? "") + " ⇒ 回退离线本地视图");
            var ores = new SocialCloudFriendOpResult
            {
                Success = false, Kind = KindRemove, Code = code, Error = string.IsNullOrEmpty(rawErr) ? code : rawErr, Message = MsgRemoveOffline,
                TargetPid = pr.TargetPid, TargetName = name, Unconfirmed = true,
            };
            OnWentOffline(code);
            Deliver(pr.Done, ores);
        }

        static void FailPendingRemove(PendingRemove pr, string code, string message, bool unconfirmed)
        {
            if (pr == null || !ReferenceEquals(_pendingRemove, pr)) return;
            _pendingRemove = null;
            _removeErrCount++; _lastOpSucceeded = false;
            _lastError = code ?? ""; _lastErrorMessage = message ?? "";
            ToastError(message);
            Debug.LogWarning(LogPrefix + "friends.remove failed target=" + (pr.TargetPid ?? "") + " code=" + code + (unconfirmed ? " (unconfirmed)" : ""));
            Deliver(pr.Done, new SocialCloudFriendOpResult
            {
                Success = false, Kind = KindRemove, Code = code ?? "", Error = code ?? "", Message = message ?? "",
                TargetPid = pr.TargetPid ?? "", TargetName = pr.TargetName ?? "", Unconfirmed = unconfirmed,
            });
        }

        // ============================================================ pid 校验 / 错误文案 / 小工具

        /// <summary>🔶 是否是可交给自有云的真实 pid 形状：非空、去空白后 ≤64、无控制字符，且不是本地合成 id
        /// （`offline-*` / `offline_*` / `wf-seed*` / `wf-demo*` / `wf-sample*` / `seed-*` / `legacy-*` / `local-player`）。
        /// ⚠️ 只是形状判据（与 `SocialCloudDuelBridge.IsResolvableCloudPid` / `SocialCloudAllianceBridge.IsCloudPlayerPid` 同口径）；存在性由服务端 friends.add 校验（404 unknown_player）。</summary>
        public static bool IsCloudPid(string pid)
        {
            if (string.IsNullOrEmpty(pid)) return false;
            string s;
            try { s = pid.Trim(); } catch (Exception) { return false; }
            if (s.Length == 0 || s.Length > 64) return false;
            for (int i = 0; i < s.Length; i++) { if (char.IsControl(s[i])) return false; }
            string low = s.ToLowerInvariant();
            if (low.StartsWith("offline-", StringComparison.Ordinal)) return false;     // offline-sample-* / offline-local-* 等
            if (low.StartsWith("offline_", StringComparison.Ordinal)) return false;
            if (low.StartsWith("wf-seed", StringComparison.Ordinal)) return false;      // wf-seed-*
            if (low.StartsWith("wf-demo", StringComparison.Ordinal)) return false;
            if (low.StartsWith("wf-sample", StringComparison.Ordinal)) return false;
            if (low.StartsWith("seed-", StringComparison.Ordinal)) return false;
            if (low.StartsWith("legacy-", StringComparison.Ordinal)) return false;
            if (low == "local-player") return false;
            return true;
        }

        static string HumanError(string kind, string code, string serverError, string targetName)
        {
            string c = code ?? "";
            string name = string.IsNullOrEmpty(targetName) ? "该玩家" : ("「" + targetName + "」");
            switch (c)
            {
                case "unknown_player": return "找不到" + name + "（对方可能已注销，或尚未完成自有云账号激活）。";
                case "cannot_friend_self": return "不能添加自己为好友。";
                case "bad_pid": return "目标玩家标识不合法。";
                case "bad_request": return "请求格式不正确。";
                case "rate_limited": return "操作过于频繁，请稍后再试。";
                case "unauthorized": case "not_authenticated": case "invalid_session": case "session_expired":
                    return "自有云登录已失效，请重新登录后再试。";
                case "account_inactive": case "account_pending": case "account_rejected": case "account_deleted":
                    return "自有云账号当前不可用。";
                case "degraded_offline": case "disabled": return "自有云连接不可用，操作未发送。";
                case "busy": return MsgBusy;
                case "cloud_syncing": return MsgSyncing;
                case "timeout": return "连接自有云超时。";
                case "network": return "无法连接自有云。";
                case "malformed_response": return "自有云回包异常。";
                case "server_error": case "internal_error": case "storage_error": return "自有云服务器暂时不可用。";
                case "invalid_argument": case "reserved_op": case "not_installed": return "自有云请求不可用，操作未发送。";
                default:
                    if (!string.IsNullOrEmpty(serverError)) return "操作失败：" + serverError + "（" + c + "）";
                    return "操作失败（" + (c.Length == 0 ? "unknown" : c) + "）。";
            }
        }

        /// <summary>本地立即拒绝（未发网络）：给出可读错误 toast + 回调失败结果（⛔ 不是成功、不改叠加）。</summary>
        static void DeliverLocalFailure(Action<SocialCloudFriendOpResult> done, SocialCloudFriendOpResult info, string code, string message)
        {
            if (info == null) info = new SocialCloudFriendOpResult();
            info.Success = false;
            info.Code = code ?? "";
            info.Error = code ?? "";
            info.Message = message ?? "";
            _lastError = info.Code; _lastErrorMessage = info.Message;
            ToastError(info.Message);
            Debug.LogWarning(LogPrefix + (info.Kind == KindRemove ? "friends.remove" : "friends.add") + " not sent code=" + info.Code + " name=\"" + (info.TargetName ?? "") + "\" ⇒ " + info.Message);
            Deliver(done, info);
        }

        static T ParseJson<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<T>(json); } catch (Exception) { return null; }
        }

        static void Deliver(Action<SocialCloudFriendOpResult> callback, SocialCloudFriendOpResult result)
        {
            if (callback == null) return;
            try { callback(result); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "callback threw " + e.GetType().Name); }
        }

        static void SafeInvoke(Action a)
        {
            if (a == null) return;
            try { a(); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "directory waiter threw " + e.GetType().Name); }
        }

        static void Toast(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try { MessageToast.Show(text, false); } catch (Exception) { }
        }

        static void ToastError(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try { MessageToast.ShowError(text, false); } catch (Exception) { }
        }
    }

    /// <summary>🔶 自己设计（非原版）：仅在 `SocialCloudRuntime.Enabled` 时由 <see cref="SocialCloudFriendsBridge"/> 建的隐藏泵（DontDestroyOnLoad）；每帧把 unscaled dt 交给桥。</summary>
    public sealed class SocialCloudFriendsBridgePump : MonoBehaviour
    {
        void Update()
        {
            SocialCloudFriendsBridge.Tick(Time.unscaledDeltaTime);
        }
    }
}
