// SocialCloudDuelBridge.cs — 会话453 · 好友挑战 / 练习邀约 ⇄ 可选自建云 `/__social` 决斗信令桥（duel.send / duel.inbox / duel.respond / duel.cancel）
//
// 🔶 自己设计（非原版 · 服务器相关）：官方 PlayFab 私聊 + Photon 匹配已不可用；本文件只把**既有的练习邀约状态机**
//    （Shell/ChallengeManager.cs · Shell/ChallengeData.cs · Shell/DuelPopupWindow.cs）接到我们自己的 `/__social` 决斗信令（仅信令）：
//      · 发出：`duel.send {opId,toPid,mode,playFirst}` → 只有收到 `ok:true` 的邀请回包才置 `ChallengeManager.State=InviteSent` 并抛 `InvitationSent`；
//      · 收取：主线程每 `PollIntervalSeconds`(2s) 打一次 `duel.inbox {since}`，把**收到的 pending 邀请**写进既有 `ChallengeData.PendingPracticeMatches`
//        （additive 字段 InvitationId/FromPid/ToPid），重复轮询按 id+updatedSeq 去重；自己发出的邀请回显（fromPid==我）**绝不**当收到邀请入队；
//      · 应答：收到方按 OK → `duel.respond {id,accept:true}`；取消/拒绝 → `duel.respond {id,accept:false}`；
//        发出方撤回 → `duel.cancel {id}`（在本地 `Reset` 清字段之前先捕获邀请 id）；
//      · **只做信令**：任何 accepted 都不会调用 `ChallengeManager.TryChallengeMatchStart` / 开任何对局；只给如实提示「联机对局开局暂缓」。
//      · 等待态（会话454，照原版 `StartChallengeWithUser`）：`duel.send` ack pending 后在既有 `WindowsManager` 弹原版那扇单钮模态窗
//        `Demo/FriendsMenu/WaitingOpponent`（「等待对手...」/「取消」）压住决斗弹窗（原版 `ShowPopUp(…, "Demo/MainMenu/CancelButton", () => CancelDueling(fromClick:true))`）；
//        邀请终态 / 本地撤回 / 掉线时收起，底下决斗弹窗回前台（= 原版 `CancelDueling(fromClick:false) → HidePopUp → ShowPreviousWindow`），⛔ 仍不自动开局。
//
// 口径（与 SocialCloudRuntime / SocialCloudConfig / SettingsWindow.SocialCloud 头注释一致）：
//   · **默认关闭**：`SocialCloudRuntime.Enabled == false` ⇒ `Tick` 立刻返回（零网络/零对象）；`TryHandleDuelModePressed` 返回 false ⇒
//     ChallengeManager.HandleDuelModePressed 原样落回既有离线边界（同一 `LastDuel*`、同一 `State`、同一 `MessageToast`、同一日志）；其余入口只有 additive 空判。
//   · 只有 `SocialCloudRuntime.Status.IsCloudOnline`（注册在线或云游客）才发请求；DegradedOffline / OfflineGuest / pending 一律不走云。
//   · 传输/401/语义失败：`duel.send` 不置 InviteSent、不抛 InvitationSent，回到既有离线边界提示（后缀注明自有云失败原因）；
//     `duel.respond/cancel` 失败只如实提示并保持/复位既有本状态，⛔ 不伪造成功。
//   · 接收方 pid 解析：调用方给 (opponentName, playerId)。playerId 若像服务器真 pid（非 `offline-*` / `wf-seed*` / `wf-demo*` 等本地合成 id）直接用；
//     否则查 `friends.list` / `directory.list` 缓存（按名字），缓存未命中才按需拉一次 `friends.list → directory.list` 再解析；解析不到 ⇒ 回退离线边界 false。
//     ⚠️ D4 本地好友/联盟成员当前多是 `offline-sample-*` / `offline-local-*` / `wf-seed-*` 合成 id，在好友/聊天/联盟桥把云 pid 同步进来之前，
//        按名字解析只有对方在云目录/云好友里同名时才会命中（目录按名字匹配，不按本地样例名硬猜）。
//   · 状态寿命：桥的 cursor/映射/缓存只在内存、随会话（pid）切换、降级/离线、ResetForTest 清空；重连后 `duel.inbox since=0` 会重新拉到**收到的 pending**，
//     发出方的活动邀请若经历了离线/换号不会自动恢复（会如实日志，视为过期/待重发）。
//   · 日志只写 op / 邀请 id / pid / 模式 / 状态码，⛔ 不写任何会话令牌或请求头。toast 走既有 `MessageToast`（🔶 文案为本仓自拟）。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版 · 服务器相关）：好友挑战/练习邀约的自有云信令桥（全静态、只在主线程读写）。
    /// 主线程驱动口：Play 模式由隐藏泵 <see cref="SocialCloudDuelBridgePump"/> 每帧调 <see cref="Tick"/>；Editor 断言用 <see cref="PumpForTest"/> / <see cref="Tick"/> 手动驱动。</summary>
    public static class SocialCloudDuelBridge
    {
        public const string LogPrefix = "[CloudDuel] ";
        /// <summary>收件箱轮询间隔（秒；主线程 unscaled 累计）。</summary>
        public const float PollIntervalSeconds = 2f;
        /// <summary>收到方接受成功后如实弹出的提示（🔶 自拟文案）：只表示云端信令回执，不表示已开局。
        /// 🔴 会话454：玩家可见文案 ⛔ 不带 `🔶`（U+1F536）—— 游戏内 NotoSerifCJK SDF 没有这个字形，会显示成豆腐块 □ 并刷 TMP 缺字告警；
        /// 「自有云信令」几个字保留自设计语义。`🔶` 只留在日志 / 注释里。</summary>
        public const string AcceptedInfoNotice = "邀请已接受（自有云信令；联机对局开局暂缓）";
        /// <summary>原版 `ChallengeManager.StartChallengeWithUser` 等待对手时弹出的单钮模态窗（`WindowsManager__ShowPopUp` 实参键）：正文 / 取消钮。</summary>
        public const string WaitingOpponentMessageKey = "Demo/FriendsMenu/WaitingOpponent";
        public const string WaitingOpponentCancelKey = "Demo/MainMenu/CancelButton";
        /// <summary>`duel.send` 的 playFirst：原版弹窗路径不带先手选择 ⇒ 省略由服务端缺省 true；本桥显式发 true（与 DTO 默认一致）。</summary>
        public const bool DefaultPlayFirst = true;

        // ============================================================ JSON 契约 DTO（逐字 = social_v2.py `_duel_*` 实际回包；嵌套在本类内避免与其它桥重名）

        [Serializable]
        public class InvitationDto
        {
            public string id;
            public string fromPid;
            public string toPid;
            public string fromName;
            public string toName;
            public string mode;
            public bool playFirst;
            public string state;
            public string createdAt;
            public string expiresAt;
            public long updatedSeq;
            public string respondedAt;
            public string resolvedBy;
            // 会话469：服务器 `_duel_public` 实际还下发毫秒字段（expiresAtMs = 有效期真源）⇒ 收进 DTO 供本地到期看门狗用（JsonUtility 忽略缺字段）。
            public long createdAtMs;
            public long expiresAtMs;
            public long respondedAtMs;
        }

        [Serializable]
        public class SendResponseDto
        {
            public bool ok;
            public InvitationDto invitation;
            public long rev;
            public bool idempotentReplay;
        }

        [Serializable]
        public class InboxResponseDto
        {
            public bool ok;
            public InvitationDto[] invitations;
            public long cursor;
            public long rev;
            public long serverTime;
        }

        [Serializable]
        public class InvitationResponseDto
        {
            public bool ok;
            public InvitationDto invitation;
            public bool already;
            public long rev;
            public string code;
            public string error;
            public string state;
        }

        [Serializable]
        public class PlayerProfileDto
        {
            public string name;
        }

        [Serializable]
        public class PlayerRowDto
        {
            public string pid;
            public string name;
            public bool online;
            public bool guest;
            public PlayerProfileDto profile;
        }

        [Serializable]
        public class FriendsListResponseDto
        {
            public bool ok;
            public PlayerRowDto[] friends;
        }

        [Serializable]
        public class DirectoryListResponseDto
        {
            public bool ok;
            public PlayerRowDto[] players;
        }

        // ============================================================ 内部状态（全在主线程读写）

        /// <summary>邀请的内部视图（DTO 的字段 + 归一化）。</summary>
        sealed class InvitationView
        {
            public string Id, FromPid, ToPid, FromName, ToName, Mode, State, ExpiresAt, CreatedAt, ResolvedBy;
            public bool PlayFirst;
            public long UpdatedSeq;
            public long CreatedAtMs, ExpiresAtMs;

            public static InvitationView From(InvitationDto d)
            {
                if (d == null) return null;
                var v = new InvitationView();
                v.Id = (d.id ?? "").Trim();
                v.FromPid = (d.fromPid ?? "").Trim();
                v.ToPid = (d.toPid ?? "").Trim();
                v.FromName = d.fromName ?? "";
                v.ToName = d.toName ?? "";
                v.Mode = d.mode ?? "";
                v.PlayFirst = d.playFirst;
                v.State = (d.state ?? "").Trim().ToLowerInvariant();
                v.CreatedAt = d.createdAt ?? "";
                v.ExpiresAt = d.expiresAt ?? "";
                v.ResolvedBy = d.resolvedBy ?? "";
                v.UpdatedSeq = d.updatedSeq;
                v.CreatedAtMs = d.createdAtMs;
                v.ExpiresAtMs = d.expiresAtMs;
                return v;
            }

            /// <summary>会话469：从当前视图派生一条终态/临时终态（不改原对象）。本地到期看门狗用，resolvedBy = <see cref="LocalTtlResolver"/>。</summary>
            public InvitationView CloneAs(string state, string resolvedBy, long updatedSeq)
            {
                return new InvitationView
                {
                    Id = Id, FromPid = FromPid, ToPid = ToPid, FromName = FromName, ToName = ToName, Mode = Mode, State = state ?? "",
                    ExpiresAt = ExpiresAt, CreatedAt = CreatedAt, ResolvedBy = resolvedBy ?? "", PlayFirst = PlayFirst, UpdatedSeq = updatedSeq,
                    CreatedAtMs = CreatedAtMs, ExpiresAtMs = ExpiresAtMs,
                };
            }
        }

        /// <summary>会话469：断线/降级/异常 Reset 时本地已放弃、但服务器上可能仍 pending 的外发邀请（重连后自动补 duel.cancel，并按真实终态告知）。</summary>
        sealed class AbandonedOutgoing
        {
            public string Id, OwnerPid, TargetName, Mode;
        }

        /// <summary>一条在途的“点模式发起挑战”：先解析 pid（可能异步），再做 duel.send；只有 ack ok 才激活。</summary>
        sealed class PendingSend
        {
            public string OpId;
            public string Mode;
            public string OpponentName;
            public string PlayerIdArg;
            public string TargetPid;
            public bool PlayFirst = DefaultPlayFirst;
            public bool Settled;
            public bool AckedOk;
        }

        static readonly Dictionary<string, InvitationView> _known = new Dictionary<string, InvitationView>(StringComparer.Ordinal);
        static readonly Dictionary<string, PracticeChallenge> _pendingById = new Dictionary<string, PracticeChallenge>(StringComparer.Ordinal);
        static readonly HashSet<string> _respondInFlight = new HashSet<string>(StringComparer.Ordinal);
        static readonly HashSet<string> _cancelSentIds = new HashSet<string>(StringComparer.Ordinal);

        // ============================================================ 🔶 会话469：断线清理 + 本地到期看门狗（自己设计 · 非原版 · 服务器相关）
        /// <summary>本地到期看门狗：服务器 `inbox` 每拍已 sweep 过期，正常 ≤2 s 就会推 expired 终态；本看门狗只兜「终态迟迟没到」。
        /// 判定用服务器时间（`inbox.serverTime` 校正的偏移）比较 `expiresAtMs`，加宽限 <see cref="LocalExpiryGraceMs"/>；本地收口标记 <see cref="LocalTtlResolver"/>，
        /// 收到服务器权威终态时仍会覆盖并如实提示（见 ApplyInvitation）。</summary>
        public const long LocalExpiryGraceMs = 1500L;
        public const string LocalTtlResolver = "local_ttl";
        static long _serverOffsetMs;                 // serverTime - localNow（最近一次 inbox 成功回包校正）
        static bool _serverClockSynced;              // 只有成功收到带 serverTime 的 inbox 回包后才启用本地看门狗（避免用未校正的本地时钟误判到期）
        static int _localExpiryCount;
        static int _abandonedResolvedCount;
        static readonly List<AbandonedOutgoing> _abandoned = new List<AbandonedOutgoing>();
        static readonly Dictionary<string, AbandonedOutgoing> _abandonedById = new Dictionary<string, AbandonedOutgoing>(StringComparer.Ordinal);
        static readonly Dictionary<string, AbandonedOutgoing> _cancelMeta = new Dictionary<string, AbandonedOutgoing>(StringComparer.Ordinal);   // 已发 duel.cancel 的 id → 对手名/模式（回包终态提示用）

        static PendingSend _inFlightSend;
        static string _activeOutInvitationId;
        static string _activeOutMode, _activeOutTargetName, _activeOutTargetPid;
        static bool _activeOutPlayFirst;

        static bool _inboxInFlight;
        static float _pollTimer;
        static long _cursor;
        static float _clock;
        static bool _wasOnline;
        static string _sessionPid;
        static int _lastBeatCount;       // 观察到的运行时心跳计数（同一进程内只增；回退/重登后变小 ⇒ 新会话）

        // 会话454：发出去且已 ack pending 时，照原版 `StartChallengeWithUser` 弹出的「等待对手...」模态窗（本桥建的那一扇；只读诊断用）。
        static PopUpGameWindow _waitingPopup;
        static string _waitingPopupInvitationId;

        static readonly Dictionary<string, string> _friendsByName = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly Dictionary<string, string> _directoryByName = new Dictionary<string, string>(StringComparer.Ordinal);
        static float _friendsCacheAt = -1f, _directoryCacheAt = -1f;
        static bool _friendsRefreshing, _directoryRefreshing;
        static string _resolveNote = "";

        static string _lastError = "";
        static string _lastSentOpId;
        static string _lastAckInvitationId;
        static string _lastResolvedInvitationId;
        static string _lastResolvedState;
        static int _inboxPollCount, _pollOkCount, _pollFailCount, _sendCount, _respondCount, _cancelCount, _incomingAdded, _outgoingResolved;

        static SocialCloudDuelBridgePump _pump;

        // ============================================================ 只读诊断口（探针 / 自检）

        /// <summary>当前是否满足「云端在线可用」：开关开 + 注册在线或云游客。</summary>
        public static bool CloudOnlineNow { get { return SocialCloudRuntime.Enabled && SocialCloudRuntime.Status.IsCloudOnline; } }
        /// <summary>当前由本桥持有、等待回应的发出邀请 id（无 = null/空）。</summary>
        public static string ActiveInvitationId { get { return _activeOutInvitationId; } }
        public static string ActiveMode { get { return _activeOutMode; } }
        public static string ActiveTargetName { get { return _activeOutTargetName; } }
        public static string ActiveTargetPid { get { return _activeOutTargetPid; } }
        public static bool ActivePlayFirst { get { return _activeOutPlayFirst; } }
        public static bool HasSendInFlight { get { return _inFlightSend != null; } }
        public static bool InboxInFlight { get { return _inboxInFlight; } }
        public static long Cursor { get { return _cursor; } }
        public static string LastError { get { return _lastError ?? ""; } }
        public static string LastSentOpId { get { return _lastSentOpId; } }
        public static string LastAckInvitationId { get { return _lastAckInvitationId; } }
        public static string LastResolvedInvitationId { get { return _lastResolvedInvitationId; } }
        public static string LastResolvedState { get { return _lastResolvedState; } }
        public static string ResolveNote { get { return _resolveNote ?? ""; } }
        public static int InboxPollCount { get { return _inboxPollCount; } }
        public static int PollOkCount { get { return _pollOkCount; } }
        public static int PollFailCount { get { return _pollFailCount; } }
        public static int SendCount { get { return _sendCount; } }
        public static int RespondCount { get { return _respondCount; } }
        public static int CancelCount { get { return _cancelCount; } }
        public static int IncomingAddedCount { get { return _incomingAdded; } }
        public static int OutgoingResolvedCount { get { return _outgoingResolved; } }
        public static int PendingMappedCount { get { return _pendingById.Count; } }
        public static int KnownInvitationCount { get { return _known.Count; } }
        public static int FriendCacheCount { get { return _friendsByName.Count; } }
        public static int DirectoryCacheCount { get { return _directoryByName.Count; } }
        /// <summary>会话454（只读诊断）：本桥弹出的原版「等待对手...」模态窗是否还开着（没弹 / 已收起 = false）。</summary>
        public static bool WaitingOpponentShown { get { return _waitingPopup != null && _waitingPopup.CurrentState != WindowState.Closed; } }
        /// <summary>会话454（只读诊断）：等待窗对应的邀请 id（没弹 = null/空）。</summary>
        public static string WaitingOpponentInvitationId { get { return _waitingPopupInvitationId ?? ""; } }
        /// <summary>会话469（只读诊断）：本地到期看门狗累计收口的邀请数（外发 + 收到各算一条）。</summary>
        public static int LocalExpiryCount { get { return _localExpiryCount; } }
        /// <summary>会话469（只读诊断）：当前仍未收口的「断线前放弃、待重连撤回对账」外发邀请数。</summary>
        public static int AbandonedOutgoingCount { get { return _abandoned.Count; } }
        /// <summary>会话469（只读诊断）：放弃的外发邀请累计按服务器终态收口的条数。</summary>
        public static int AbandonedResolvedCount { get { return _abandonedResolvedCount; } }
        /// <summary>会话469（只读诊断）：最近一次 inbox 成功校正出的服务器时钟偏移（毫秒）。</summary>
        public static long ServerOffsetMs { get { return _serverOffsetMs; } }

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

        internal static void OnChallengeManagerStart()
        {
            try
            {
                if (SocialCloudRuntime.Enabled) EnsurePump();
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "start hook failed: " + e.GetType().Name); }
        }

        static void EnsurePump()
        {
            if (_pump != null || !Application.isPlaying) return;
            var go = new GameObject("[WF] CloudDuelBridge");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _pump = go.AddComponent<SocialCloudDuelBridgePump>();
            Debug.Log(LogPrefix + "hidden pump started (social cloud enabled; poll every " + PollIntervalSeconds + "s)");
        }

        // ============================================================ 主线程泵（每帧 / 自检手动）

        /// <summary>主线程一拍：只在 `SocialCloudRuntime.Enabled` 且云在线时累计时钟、按 2s 间隔发 `duel.inbox {since}`。
        /// 离线/降级/换号时清掉本会话的云端挂起项与活动邀请（如实回退 Idle），不自动重试。</summary>
        public static void Tick(float deltaSeconds)
        {
            try
            {
                if (!SocialCloudRuntime.Enabled)
                {
                    if (_wasOnline) OnWentOffline("disabled");
                    else if (_inFlightSend != null || !string.IsNullOrEmpty(_activeOutInvitationId) || _pendingById.Count > 0) OnWentOffline("disabled");
                    return;
                }
                var st = SocialCloudRuntime.Status;
                if (!st.IsCloudOnline)
                {
                    if (_wasOnline) OnWentOffline(string.IsNullOrEmpty(st.Mode) ? "offline" : st.Mode);
                    return;
                }
                string pid = st.Pid ?? "";
                if (string.IsNullOrEmpty(pid)) return;
                if (deltaSeconds < 0f || float.IsNaN(deltaSeconds)) deltaSeconds = 0f;
                _clock += deltaSeconds;
                int beatCount = st.BeatCount;
                bool sessionRestarted = _wasOnline && beatCount < _lastBeatCount;
                if (!_wasOnline || sessionRestarted || !string.Equals(_sessionPid, pid, StringComparison.Ordinal))
                {
                    if (_wasOnline)
                    {
                        FailInFlightSend(sessionRestarted ? "会话重启" : "会话切换（pid " + (_sessionPid ?? "<空>") + " → " + pid + "）");
                        ClearCloudOwnedLocalState(sessionRestarted ? "session_restarted" : "session_changed");
                    }
                    ResetSessionScoped();
                    // 会话469：断线前放弃的外发邀请只对「同一账号 pid」在重连后补撤回；换了账号 ⇒ 丢弃不属于当前账号的跟踪（不发他人邀请的 cancel）。
                    PruneAbandonedForPid(pid);
                    _wasOnline = true;
                    _sessionPid = pid;
                    _lastBeatCount = beatCount;
                    _pollTimer = 0f;
                    Debug.Log(LogPrefix + "session online pid=" + pid + " ⇒ cursor=0，开始 duel.inbox 轮询");
                    FlushAbandonedOutgoing(pid);     // 🔶 会话469：重连清理 —— 断线/降级时本地已放弃的邀请，向服务器补 duel.cancel（结果以服务器终态为准）
                }
                _lastBeatCount = beatCount;
                CheckLocalDeadlines();               // 🔶 会话469：本地到期看门狗（正常由 inbox 的服务器 expired 终态先收口；这里只兜底）
                _pollTimer -= deltaSeconds;
                if (!_inboxInFlight && _pollTimer <= 0f)
                {
                    _pollTimer = PollIntervalSeconds;
                    FlushAbandonedOutgoing(pid);     // 🔶 会话469：上一轮补撤回未确认（传输失败）的待清理邀请随轮询节奏重试
                    PollInbox();
                }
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

        /// <summary>自检/换局用：清空本桥全部静态态（⛔ 不清运行时；不碰 PlayerPrefs）。</summary>
        public static void ResetForTest()
        {
            HideWaitingOpponent("reset_for_test");
            _known.Clear();
            _pendingById.Clear();
            _respondInFlight.Clear();
            _cancelSentIds.Clear();
            _inFlightSend = null;
            _activeOutInvitationId = null;
            _activeOutMode = null; _activeOutTargetName = null; _activeOutTargetPid = null; _activeOutPlayFirst = false;
            _inboxInFlight = false;
            _pollTimer = 0f; _clock = 0f; _cursor = 0;
            _wasOnline = false; _sessionPid = null; _lastBeatCount = 0;
            _friendsByName.Clear(); _directoryByName.Clear();
            _friendsCacheAt = -1f; _directoryCacheAt = -1f;
            _friendsRefreshing = false; _directoryRefreshing = false;
            _resolveNote = "";
            _lastError = ""; _lastSentOpId = null; _lastAckInvitationId = null;
            _lastResolvedInvitationId = null; _lastResolvedState = null;
            _inboxPollCount = 0; _pollOkCount = 0; _pollFailCount = 0; _sendCount = 0; _respondCount = 0; _cancelCount = 0;
            _incomingAdded = 0; _outgoingResolved = 0;
            _serverOffsetMs = 0; _serverClockSynced = false; _localExpiryCount = 0; _abandonedResolvedCount = 0;
            _abandoned.Clear(); _abandonedById.Clear(); _cancelMeta.Clear();
            _pump = null;
        }

        // ============================================================ pid 解析（真实云 pid 才发；合成 id 一律不发）

        /// <summary>是否是可交给自有云的真实 pid 候选：非空、去空白后 ≤64、无控制字符、且不是本地合成样例 id
        /// （`offline-*` / `offline_*` / `wf-seed*` / `wf-demo*` / `wf-sample*` / `seed-*` / `legacy-*` / `local-player`）。
        /// 会话469：与 `SocialCloudFriendsBridge.IsCloudPid` / `SocialCloudAllianceBridge.IsCloudPlayerPid` 对齐（此前缺后三项，本地样例 id `seed-*`/`legacy-*` 会被误当云 pid 发 duel.send）。
        /// ⚠️ 只是形状判据；最终存在性由服务端 duel.send 校验（404 unknown_recipient 会回退离线边界）。</summary>
        public static bool IsResolvableCloudPid(string pid)
        {
            if (string.IsNullOrEmpty(pid)) return false;
            string s;
            try { s = pid.Trim(); } catch (Exception) { return false; }
            if (s.Length == 0 || s.Length > 64) return false;
            for (int i = 0; i < s.Length; i++) { if (char.IsControl(s[i])) return false; }
            string low = s.ToLowerInvariant();
            if (low.StartsWith("offline-", StringComparison.Ordinal)) return false;     // offline-sample-* / offline-local-* 等
            if (low.StartsWith("offline_", StringComparison.Ordinal)) return false;
            if (low.StartsWith("wf-seed", StringComparison.Ordinal)) return false;     // wf-seed-*
            if (low.StartsWith("wf-demo", StringComparison.Ordinal)) return false;
            if (low.StartsWith("wf-sample", StringComparison.Ordinal)) return false;
            if (low.StartsWith("seed-", StringComparison.Ordinal)) return false;
            if (low.StartsWith("legacy-", StringComparison.Ordinal)) return false;
            if (low == "local-player") return false;
            return true;
        }

        static bool TryDirectPid(string playerId, out string pid)
        {
            pid = null;
            if (!IsResolvableCloudPid(playerId)) return false;
            pid = playerId.Trim();
            return true;
        }

        static bool TryLookupCache(string name, out string pid)
        {
            pid = null;
            if (string.IsNullOrEmpty(name)) return false;
            string key = name.Trim();
            if (key.Length == 0) return false;
            string p;
            if (_friendsByName.TryGetValue(key, out p) && IsResolvableCloudPid(p)) { pid = p.Trim(); return true; }
            if (_directoryByName.TryGetValue(key, out p) && IsResolvableCloudPid(p)) { pid = p.Trim(); return true; }
            foreach (var kv in _friendsByName)
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase) && IsResolvableCloudPid(kv.Value)) { pid = kv.Value.Trim(); return true; }
            foreach (var kv in _directoryByName)
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase) && IsResolvableCloudPid(kv.Value)) { pid = kv.Value.Trim(); return true; }
            return false;
        }

        static void MergeRows(PlayerRowDto[] rows, Dictionary<string, string> into, string sourceTag)
        {
            if (rows == null) return;
            int added = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) continue;
                string p = r.pid ?? "";
                if (!IsResolvableCloudPid(p)) continue;
                string n = r.name ?? "";
                if (string.IsNullOrEmpty(n) && r.profile != null) n = r.profile.name ?? "";
                n = (n ?? "").Trim();
                if (n.Length == 0) continue;
                if (!into.ContainsKey(n)) added++;
                into[n] = p.Trim();
            }
            if (added > 0 || rows.Length > 0)
                Debug.Log(LogPrefix + sourceTag + " 缓存刷新：rows=" + rows.Length + " new=" + added + " total=" + into.Count);
        }

        // ============================================================ 发出：DuelPopupWindow.OnMode → HandleDuelModePressed → 本入口

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：尝试用自有云信令接管一次「挑战弹窗点模式」。
        /// 返回 false ⇒ 不归云管（开关关 / 非云在线 / 目标不可解析且无法异步解析 / 目标是自己的 pid）⇒ 调用方原样走既有离线边界；
        /// 返回 true ⇒ 云已接管（可能已发请求或在解析 pid / 等 ack）。<paramref name="ackedSynchronously"/> 只有在响应同步到达且 ok 时才为 true。
        /// ⛔ ack 之前绝不置 InviteSent、绝不抛 InvitationSent；ack ok 后由回调进入 InviteSent 并抛既有事件。</summary>
        public static bool TryHandleDuelModePressed(string mode, string opponentName, string playerId, out bool ackedSynchronously)
        {
            ackedSynchronously = false;
            string m = NormalizeMode(mode);
            string who = opponentName ?? "";
            string idArg = playerId ?? "";

            var st = SocialCloudRuntime.Status;
            if (!st.Enabled || !st.IsCloudOnline || string.IsNullOrEmpty(st.Pid)) return false;   // 默认关/离线/降级 ⇒ 逐字走原离线边界
            string myPid = st.Pid;

            if (_inFlightSend != null || !string.IsNullOrEmpty(_activeOutInvitationId))
            {
                string busyNotice = "已有一条等待回应的挑战邀请（自有云信令），请先等待回应或撤回。";
                try { MessageToast.Show(busyNotice, false); } catch (Exception) { }
                Debug.LogWarning(LogPrefix + "duel.send ignored：已有在途请求或待回应邀请（inflight=" + (_inFlightSend != null) + " active=" + (_activeOutInvitationId ?? "<无>") + "）");
                return true;   // 云已接管：不回退离线边界提示
            }

            string pid;
            if (TryDirectPid(idArg, out pid))
            {
                if (string.Equals(pid, myPid, StringComparison.Ordinal))
                {
                    Debug.LogWarning(LogPrefix + "duel.send 跳过：目标 pid 就是自己（" + pid + "）⇒ 回退离线边界");
                    return false;
                }
                var req = NewPending(m, who, idArg, pid);
                _inFlightSend = req;
                SendNow(req);
                ackedSynchronously = req.AckedOk;
                return true;
            }

            string name = who.Trim();
            if (name.Length == 0)
            {
                Debug.LogWarning(LogPrefix + "目标解析失败：既没有可用 pid（" + (idArg.Length == 0 ? "<空>" : idArg) + "）也没有对手名 ⇒ 回退离线边界");
                return false;
            }
            if (TryLookupCache(name, out pid))
            {
                if (string.Equals(pid, myPid, StringComparison.Ordinal))
                {
                    Debug.LogWarning(LogPrefix + "duel.send 跳过：按名字解析到的 pid 就是自己（" + pid + "）⇒ 回退离线边界");
                    return false;
                }
                var req = NewPending(m, who, idArg, pid);
                _inFlightSend = req;
                SendNow(req);
                ackedSynchronously = req.AckedOk;
                return true;
            }

            // 缓存未命中：按需刷新 friends.list → directory.list（异步解析；期间 State 保持 Idle，不发 duel.send）
            var pending = NewPending(m, who, idArg, null);
            _inFlightSend = pending;
            _resolveNote = "";
            Debug.Log(LogPrefix + "目标 pid 不可直接解析（对手=" + who + " id=" + (idArg.Length == 0 ? "<空>" : idArg) + "）⇒ 刷新 friends.list → directory.list（🔶 自有云名册；解析成功才 duel.send）");
            StartFriendsRefresh(pending);
            ackedSynchronously = pending.AckedOk;   // 仅当假传输把 friends/directory/duel.send 全部同步回调时才可能为 true
            return true;
        }

        static string NormalizeMode(string mode)
        {
            return string.Equals(mode, SocialCloudDuelModes.Classic, StringComparison.Ordinal) ? SocialCloudDuelModes.Classic : SocialCloudDuelModes.Skirmish;
        }

        static PendingSend NewPending(string mode, string opponentName, string playerIdArg, string targetPid)
        {
            var r = new PendingSend();
            r.Mode = mode;
            r.OpponentName = opponentName ?? "";
            r.PlayerIdArg = playerIdArg ?? "";
            r.TargetPid = targetPid;
            r.PlayFirst = DefaultPlayFirst;
            return r;
        }

        static string NewOpId()
        {
            return "duel-op-" + Guid.NewGuid().ToString("N");
        }

        // ---------------------------------------------------------- 按需刷新名册缓存（失败不崩；最终解析不到 ⇒ 离线边界）

        static void StartFriendsRefresh(PendingSend req)
        {
            _friendsRefreshing = true;
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.FriendsList, "{}", delegate(SocialCloudResult r) { OnFriendsForResolve(req, r); });
            }
            catch (Exception e)
            {
                _friendsRefreshing = false;
                Debug.LogWarning(LogPrefix + "friends.list 派发异常 " + e.GetType().Name);
                OnFriendsForResolve(req, null);
            }
        }

        static void OnFriendsForResolve(PendingSend req, SocialCloudResult r)
        {
            if (req == null || req.Settled || !ReferenceEquals(req, _inFlightSend)) return;
            _friendsRefreshing = false;
            if (r != null && r.Success)
            {
                var resp = ParseJson<FriendsListResponseDto>(r.ResponseJson);
                if (resp != null && resp.ok)
                {
                    MergeRows(resp.friends, _friendsByName, "friends.list");
                    _friendsCacheAt = _clock;
                }
                else _resolveNote = AppendNote(_resolveNote, "friends.list malformed");
            }
            else _resolveNote = AppendNote(_resolveNote, "friends.list " + (r != null ? (r.Code ?? "error") : "exception"));

            if (!CloudOnlineNow) { FailResolve(req, "cloud_offline"); return; }
            string pid;
            if (TryLookupCache(req.OpponentName, out pid))
            {
                string myPid = CurrentPid();
                if (string.Equals(pid, myPid, StringComparison.Ordinal)) { FailResolve(req, "不能挑战自己"); return; }
                req.TargetPid = pid;
                SendNow(req);
                return;
            }
            StartDirectoryRefresh(req);
        }

        static void StartDirectoryRefresh(PendingSend req)
        {
            _directoryRefreshing = true;
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.DirectoryList, "{}", delegate(SocialCloudResult r) { OnDirectoryForResolve(req, r); });
            }
            catch (Exception e)
            {
                _directoryRefreshing = false;
                Debug.LogWarning(LogPrefix + "directory.list 派发异常 " + e.GetType().Name);
                OnDirectoryForResolve(req, null);
            }
        }

        static void OnDirectoryForResolve(PendingSend req, SocialCloudResult r)
        {
            if (req == null || req.Settled || !ReferenceEquals(req, _inFlightSend)) return;
            _directoryRefreshing = false;
            if (r != null && r.Success)
            {
                var resp = ParseJson<DirectoryListResponseDto>(r.ResponseJson);
                if (resp != null && resp.ok)
                {
                    MergeRows(resp.players, _directoryByName, "directory.list");
                    _directoryCacheAt = _clock;
                }
                else _resolveNote = AppendNote(_resolveNote, "directory.list malformed");
            }
            else _resolveNote = AppendNote(_resolveNote, "directory.list " + (r != null ? (r.Code ?? "error") : "exception"));

            if (!CloudOnlineNow) { FailResolve(req, "cloud_offline"); return; }
            string pid;
            if (TryLookupCache(req.OpponentName, out pid))
            {
                string myPid = CurrentPid();
                if (string.Equals(pid, myPid, StringComparison.Ordinal)) { FailResolve(req, "不能挑战自己"); return; }
                req.TargetPid = pid;
                SendNow(req);
                return;
            }
            FailResolve(req, "未在自有云好友/名册中找到「" + req.OpponentName + "」" + (string.IsNullOrEmpty(_resolveNote) ? "" : "（" + _resolveNote + "）"));
        }

        static string AppendNote(string cur, string add)
        {
            if (string.IsNullOrEmpty(add)) return cur ?? "";
            if (string.IsNullOrEmpty(cur)) return add;
            return cur + "; " + add;
        }

        static void FailResolve(PendingSend req, string reason)
        {
            if (req == null || req.Settled) return;
            req.Settled = true;
            if (ReferenceEquals(_inFlightSend, req)) _inFlightSend = null;
            _lastError = "resolve:" + reason;
            Debug.LogWarning(LogPrefix + "目标解析失败（对手=" + req.OpponentName + " id=" + (req.PlayerIdArg.Length == 0 ? "<空>" : req.PlayerIdArg) + "）：" + reason + " ⇒ 回退离线边界（未发送 duel.send）");
            try { ChallengeManager.ShowOfflineDuelBoundary(req.Mode, req.OpponentName, req.PlayerIdArg, "自有云信令失败：" + reason); } catch (Exception) { }
        }

        // ---------------------------------------------------------- duel.send

        static void SendNow(PendingSend req)
        {
            if (req == null || req.Settled) return;
            if (!CloudOnlineNow) { FailResolve(req, "cloud_offline"); return; }
            if (!IsResolvableCloudPid(req.TargetPid))
            {
                // 防御：任何情况下都不向合成 id 发请求
                FailResolve(req, "目标 pid 不是真实云 pid（已拦截合成 id：" + (req.TargetPid ?? "<空>") + "）");
                return;
            }
            req.OpId = NewOpId();
            _lastSentOpId = req.OpId;
            _sendCount++;
            var body = JsonUtility.ToJson(new DuelSendRequest { opId = req.OpId, toPid = req.TargetPid, mode = req.Mode, playFirst = req.PlayFirst });
            Debug.Log(LogPrefix + "duel.send → opId=" + req.OpId + " toPid=" + req.TargetPid + " mode=" + req.Mode + " playFirst=" + req.PlayFirst
                      + "（🔶 自有云信令；等待服务器 ack 前 State 保持 Idle）");
            try { SocialCloudRuntime.Post(SocialCloudOps.DuelSend, body, delegate(SocialCloudResult r) { OnSendResult(req, r); }); }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "duel.send 派发异常 " + e.GetType().Name);
                OnSendResult(req, null);
            }
        }

        static void OnSendResult(PendingSend req, SocialCloudResult r)
        {
            if (req == null || req.Settled) return;     // 迟到结果（会话已断/已结算）⇒ 丢弃
            req.Settled = true;
            if (ReferenceEquals(_inFlightSend, req)) _inFlightSend = null;

            if (r != null && r.Success)
            {
                var resp = ParseJson<SendResponseDto>(r.ResponseJson);
                if (resp != null && resp.ok && resp.invitation != null && !string.IsNullOrEmpty((resp.invitation.id ?? "").Trim()))
                {
                    req.AckedOk = true;
                    ApplySendAck(req, resp.invitation);
                    return;
                }
                string detail = "malformed_response";
                _lastError = "send:" + detail;
                Debug.LogWarning(LogPrefix + "duel.send 回包异常（opId=" + req.OpId + "）：2xx 但无法解析 invitation ⇒ State 保持 " + ChallengeManager.State + "，回退离线边界提示");
                try { ChallengeManager.ShowOfflineDuelBoundary(req.Mode, req.OpponentName, req.PlayerIdArg, "自有云信令失败：" + detail); } catch (Exception) { }
                return;
            }

            string code = r != null ? (string.IsNullOrEmpty(r.Code) ? "error" : r.Code) : "exception";
            _lastError = "send:" + code;
            Debug.LogWarning(LogPrefix + "duel.send 失败（opId=" + req.OpId + " toPid=" + req.TargetPid + "）：code=" + code
                             + (r != null && !string.IsNullOrEmpty(r.Error) ? " error=" + r.Error : "") + " http=" + (r != null ? r.HttpStatus : 0)
                             + " ⇒ 保持 State=" + ChallengeManager.State + "、不置 InviteSent、不抛 InvitationSent；回退离线边界提示");
            try { ChallengeManager.ShowOfflineDuelBoundary(req.Mode, req.OpponentName, req.PlayerIdArg, "自有云信令失败：" + code); } catch (Exception) { }
        }

        static void ApplySendAck(PendingSend req, InvitationDto dto)
        {
            var view = InvitationView.From(dto);
            _lastAckInvitationId = view.Id;
            InvitationView existing;
            if (_known.TryGetValue(view.Id, out existing) && existing != null && existing.State != "pending" && view.State == "pending")
            {
                // inbox 回显已先看到更新（更低 updatedSeq 的 ack 快照不覆盖终态）
                view = existing;
            }
            _known[view.Id] = view;
            if (view.State == "pending")
            {
                ActivateOutgoing(req, view);
                return;
            }
            // 服务器 ack 直接回了终态（幂等回放 / 极快终态）：不进入 InviteSent（不抛虚假的 InvitationSent），只如实结算 + 提示
            Debug.LogWarning(LogPrefix + "duel.send ack 返回终态 state=" + view.State + "（opId=" + req.OpId + " id=" + view.Id + "）⇒ 不进入 InviteSent");
            _activeOutInvitationId = view.Id;
            _activeOutMode = string.IsNullOrEmpty(view.Mode) ? req.Mode : view.Mode;
            _activeOutTargetName = !string.IsNullOrEmpty(req.OpponentName) ? req.OpponentName : (!string.IsNullOrEmpty(view.ToName) ? view.ToName : view.ToPid);
            _activeOutTargetPid = string.IsNullOrEmpty(view.ToPid) ? req.TargetPid : view.ToPid;
            _activeOutPlayFirst = view.PlayFirst;
            ResolveOutgoing(view);
        }

        static void ActivateOutgoing(PendingSend req, InvitationView view)
        {
            _activeOutInvitationId = view.Id;
            _activeOutMode = string.IsNullOrEmpty(view.Mode) ? req.Mode : view.Mode;
            _activeOutTargetName = !string.IsNullOrEmpty(req.OpponentName) ? req.OpponentName : (!string.IsNullOrEmpty(view.ToName) ? view.ToName : view.ToPid);
            _activeOutTargetPid = string.IsNullOrEmpty(view.ToPid) ? req.TargetPid : view.ToPid;
            _activeOutPlayFirst = view.PlayFirst;
            _lastSentOpId = req.OpId;
            Debug.Log(LogPrefix + "duel.send 已确认（opId=" + req.OpId + "）：邀请 id=" + view.Id + " to=" + _activeOutTargetName + "(" + _activeOutTargetPid + ") mode=" + _activeOutMode
                      + " playFirst=" + view.PlayFirst + " expiresAt=" + view.ExpiresAt + " ⇒ State=InviteSent（🔶 自有云信令；开局暂缓）");
            ChallengeManager.CloudEnterInviteSent(view.Id, _activeOutTargetName, _activeOutMode, _activeOutPlayFirst);
            ShowWaitingOpponent(view.Id);   // 会话454 · 照原版 StartChallengeWithUser：发出后立即弹单钮「等待对手...」模态窗压住决斗弹窗（⛔ 不开局、不调 TryChallengeMatchStart）
        }

        // ============================================================ 收件箱：duel.inbox 轮询

        static void PollInbox()
        {
            if (_inboxInFlight) return;
            if (!CloudOnlineNow) return;
            _inboxInFlight = true;
            _inboxPollCount++;
            string body = JsonUtility.ToJson(new DuelInboxRequest { since = _cursor });
            try { SocialCloudRuntime.Post(SocialCloudOps.DuelInbox, body, OnInboxResult); }
            catch (Exception e)
            {
                _inboxInFlight = false;
                _pollFailCount++;
                _lastError = "inbox:exception:" + e.GetType().Name;
                Debug.LogWarning(LogPrefix + "duel.inbox 派发异常 " + e.GetType().Name + "（保持本地状态，等下一拍）");
            }
        }

        static void OnInboxResult(SocialCloudResult r)
        {
            _inboxInFlight = false;
            if (r == null || !r.Success)
            {
                _pollFailCount++;
                string code = r != null ? (string.IsNullOrEmpty(r.Code) ? "error" : r.Code) : "null";
                _lastError = "inbox:" + code;
                Debug.LogWarning(LogPrefix + "duel.inbox 失败：code=" + code + " http=" + (r != null ? r.HttpStatus : 0) + "（保持本地状态，不重试、等下一次轮询/回退）");
                return;
            }
            var resp = ParseJson<InboxResponseDto>(r.ResponseJson);
            if (resp == null || !resp.ok)
            {
                _pollFailCount++;
                _lastError = "inbox:malformed_response";
                Debug.LogWarning(LogPrefix + "duel.inbox 回包无法解析（2xx 但非 ok 信封）⇒ 保持本地状态");
                return;
            }
            _pollOkCount++;
            // 会话469：用服务器回包的 serverTime 校正本地时钟（本地到期看门狗只认服务器时基）。
            if (resp.serverTime > 0) { _serverOffsetMs = resp.serverTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); _serverClockSynced = true; }
            int applied = 0;
            if (resp.invitations != null)
            {
                for (int i = 0; i < resp.invitations.Length; i++)
                {
                    var dto = resp.invitations[i];
                    if (dto == null) continue;
                    var view = InvitationView.From(dto);
                    if (string.IsNullOrEmpty(view.Id)) continue;
                    // 逐条应用；游标只由服务器 cursor 推进（即使某条被去重/过滤）
                    ApplyInvitation(view, "inbox");
                    applied++;
                }
            }
            if (resp.cursor > _cursor) _cursor = resp.cursor;
            if (applied > 0)
                Debug.Log(LogPrefix + "duel.inbox since→ cursor=" + _cursor + " invitations=" + applied + "（去重后入队=" + ChallengeData.PendingCount + "）");
        }

        // ============================================================ 邀请状态应用（inbox + respond ack 共用；按 id + updatedSeq 去重）

        static void ApplyInvitation(InvitationView view, string source)
        {
            if (view == null || string.IsNullOrEmpty(view.Id)) return;
            string myPid = CurrentPid();
            if (string.IsNullOrEmpty(myPid)) return;
            bool own = string.Equals(view.FromPid, myPid, StringComparison.Ordinal);
            bool incoming = string.Equals(view.ToPid, myPid, StringComparison.Ordinal);
            if (!own && !incoming)
            {
                Debug.Log(LogPrefix + "忽略与当前会话无关的邀请 id=" + view.Id + "（from=" + view.FromPid + " to=" + view.ToPid + " source=" + source + "）");
                return;
            }

            InvitationView existing;
            bool hadExisting = _known.TryGetValue(view.Id, out existing) && existing != null;
            if (hadExisting)
            {
                if (existing.State != "pending")
                {
                    // 会话469：本地到期看门狗先落的临时终态（resolvedBy=local_ttl）不是权威 ⇒ 服务器终态仍可覆盖并如实提示；
                    // 其它终态不可翻转：重复回显 / 迟到的旧 pending 一律忽略（不重复 toast、不重复入队）。
                    if (!string.Equals(existing.ResolvedBy, LocalTtlResolver, StringComparison.Ordinal) || view.State == "pending")
                        return;
                    _known[view.Id] = view;
                    NoteAuthoritativeAfterLocalTtl(view, existing, own, source);
                    return;
                }
                if (view.State == "pending")
                {
                    if (view.UpdatedSeq > existing.UpdatedSeq) _known[view.Id] = view;   // 仅刷新元数据；pending 重复绝不再入队/不再提示
                    return;
                }
                // pending → terminal：应用
                _known[view.Id] = view;
            }
            else
            {
                _known[view.Id] = view;
            }

            if (own)
            {
                if (view.State == "pending")
                {
                    // 自己发出的邀请回显（echo suppression）：绝不作为收到邀请入队；若尚未 ack / 未知则不激活
                    if (string.Equals(view.Id, _activeOutInvitationId, StringComparison.Ordinal))
                        _activeOutMode = string.IsNullOrEmpty(view.Mode) ? _activeOutMode : view.Mode;
                    return;
                }
                if (string.Equals(view.Id, _activeOutInvitationId, StringComparison.Ordinal)) { ResolveOutgoing(view); return; }
                // 会话469：断线前已放弃（本地已回 Idle）的外发邀请 ⇒ 服务器终态到达时如实告知（尤其 accepted，不再静默吞掉）。
                AbandonedOutgoing orphan;
                if (_abandonedById.TryGetValue(view.Id, out orphan)) { ResolveAbandonedInvite(orphan, view.State, "inbox"); return; }
                // 非当前活动邀请的终态：历史或尚未 ack 的孤儿回显 ⇒ 静默记录；ack 到达时再按 _known 终态结算
                return;
            }

            // incoming（toPid == 我）
            if (view.State == "pending")
            {
                // existing pending 同 id 不会走到这里（上面已 return）⇒ 仅首次入队
                AddIncomingPending(view);
                return;
            }
            HandleIncomingTerminal(view);
        }

        static void AddIncomingPending(InvitationView view)
        {
            if (_pendingById.ContainsKey(view.Id)) return;
            string name = !string.IsNullOrEmpty(view.FromName) ? view.FromName : view.FromPid;
            var c = new PracticeChallenge();
            c.PlayerName = name;
            c.ModeKey = view.Mode;
            c.PlayerFirst = view.PlayFirst;
            c.InvitationId = view.Id;
            c.FromPid = view.FromPid;
            c.ToPid = view.ToPid;
            _pendingById[view.Id] = c;
            _incomingAdded++;
            ChallengeData.AddPending(c);
            try { ChallengeEngine.Initialize(); } catch (Exception) { }
            string notice = "收到挑战邀请：" + name + " · " + ModeDisplay(view.Mode) + "（自有云信令）";
            Toast(notice);
            Debug.Log(LogPrefix + "duel.inbox 新邀请 id=" + view.Id + " from=" + name + "(" + view.FromPid + ") mode=" + view.Mode + " playFirst=" + view.PlayFirst
                      + " expiresAt=" + view.ExpiresAt + " ⇒ ChallengeData.AddPending（pending=" + ChallengeData.PendingCount + "；State 保持 " + ChallengeManager.State + "）");
        }

        static void HandleIncomingTerminal(InvitationView view)
        {
            PracticeChallenge c;
            if (!_pendingById.TryGetValue(view.Id, out c) || c == null) c = ChallengeData.FindPendingByInvitationId(view.Id);
            if (c == null)
            {
                // 历史终态 / 已本地结算（接受/拒绝已处理）⇒ 不重复提示、不重复移除
                return;
            }
            RemoveLocalPending(view.Id);
            string name = c.PlayerName ?? "";
            string modeName = ModeDisplay(c.ModeKey);
            string notice;
            switch (view.State)
            {
                case "accepted":
                    notice = AcceptedInfoNotice;
                    ChallengeManager.CloudNoteIncomingAccepted(c);
                    break;
                case "declined":
                    notice = "已拒绝「" + name + "」的挑战邀请（自有云信令）";
                    break;
                case "cancelled":
                    notice = "「" + name + "」撤回了" + modeName + "挑战邀请（自有云信令）";
                    break;
                case "expired":
                    notice = "「" + name + "」的" + modeName + "挑战邀请已过期（自有云信令）";
                    break;
                default:
                    notice = "「" + name + "」的挑战邀请状态更新：" + view.State + "（自有云信令）";
                    break;
            }
            Toast(notice);
            Debug.Log(LogPrefix + "duel.inbox 邀请 " + view.Id + "（来自 " + name + " · " + view.Mode + "）→ " + view.State + "：已从挂起队列移除；" + notice);
        }

        static bool RemoveLocalPending(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            _pendingById.Remove(id);
            bool removed = ChallengeData.RemovePendingByInvitationId(id);
            if (removed)
            {
                try { ChallengeEngine.Initialize(); } catch (Exception) { }
            }
            return removed;
        }

        static void ResolveOutgoing(InvitationView view)
        {
            string who = _activeOutTargetName;
            if (string.IsNullOrEmpty(who)) who = !string.IsNullOrEmpty(view.ToName) ? view.ToName : view.ToPid;
            string mode = string.IsNullOrEmpty(_activeOutMode) ? view.Mode : _activeOutMode;
            HideWaitingOpponent("邀请终态 " + view.State);   // 会话454 · = 原版 CancelDueling(fromClick:false) → HidePopUp()：先收起等待窗，底下决斗弹窗回前台
            _activeOutInvitationId = null;
            ClearActiveOutMeta();
            bool wasActive = ChallengeManager.CloudSettleOutgoing(view.Id, view.State);
            _lastResolvedInvitationId = view.Id;
            _lastResolvedState = view.State;
            _outgoingResolved++;
            string modeName = ModeDisplay(mode);
            string notice;
            switch (view.State)
            {
                case "accepted": notice = "「" + who + "」已接受你的" + modeName + "挑战（自有云信令；联机对局开局暂缓）"; break;
                case "declined": notice = "「" + who + "」拒绝了你的" + modeName + "挑战（自有云信令）"; break;
                case "cancelled": notice = "给「" + who + "」的" + modeName + "挑战邀请已撤销（自有云信令）"; break;
                case "expired": notice = "给「" + who + "」的" + modeName + "挑战邀请已过期（自有云信令）"; break;
                default: notice = "给「" + who + "」的" + modeName + "挑战邀请状态更新：" + view.State + "（自有云信令）"; break;
            }
            Toast(notice);
            Debug.Log(LogPrefix + "自有云邀请 " + view.Id + "（对手 " + who + " · " + mode + "）→ " + view.State + "：State 回 Idle（wasActive=" + wasActive
                      + "）；" + (view.State == "accepted" ? "对方已接受，但联机对局开局暂缓，不自动开局。" : "不自动开局。") + " " + notice);
        }

        static void ClearActiveOutMeta()
        {
            _activeOutMode = null; _activeOutTargetName = null; _activeOutTargetPid = null; _activeOutPlayFirst = false;
        }

        /// <summary>`ChallengeManager.Reset()` 调：丢弃本地云端活动邀请跟踪（⛔ 此处不发网络）。
        /// 会话469：若重置时仍有未到终态的活动外发邀请（异常 Reset，非正常撤回/终态路径 —— 那两条会先清空活动 id），
        /// 先记入「已放弃」表；下一次在线 Tick 会补发一次 duel.cancel 并按服务器终态收口（断线清理），不再直接遗忘成幽灵邀请。</summary>
        public static void NotifyChallengeManagerReset()
        {
            // 会话454：Reset 意味着本地决斗态整体作废 ⇒ 还在场的「等待对手...」窗一并收起（未点取消按钮的 Reset 支；正常终态/撤回已在各自入口先收）
            HideWaitingOpponent("ChallengeManager.Reset");
            if (!string.IsNullOrEmpty(_activeOutInvitationId))
            {
                string id = _activeOutInvitationId;
                RememberAbandoned(id, null);
                Debug.Log(LogPrefix + "ChallengeManager.Reset：丢弃本地云端邀约跟踪 id=" + id + "（记入待重连清理；在线下一拍补 duel.cancel，⛔ 本方法内不发网络）");
                _activeOutInvitationId = null;
                ClearActiveOutMeta();
            }
        }

        // ============================================================ 发出方本地撤回（duel.cancel；在 Reset 清字段前捕获 id）

        /// <summary>`ChallengeManager.CancelPracticeInvitation` 在 `Reset` 之前调：先捕获的邀请 id 传进来，发 `duel.cancel {id}`；本地状态由调用方立即复位。</summary>
        public static void OnOutgoingInviteCancelledLocally(string invitationId)
        {
            string id = (invitationId ?? "").Trim();
            if (id.Length == 0) return;
            AbandonedOutgoing meta = null;
            if (string.Equals(_activeOutInvitationId, id, StringComparison.Ordinal))
            {
                meta = new AbandonedOutgoing { Id = id, OwnerPid = OwnerOf(id), TargetName = _activeOutTargetName ?? "", Mode = _activeOutMode ?? "" };
                _activeOutInvitationId = null;
                ClearActiveOutMeta();
                HideWaitingOpponent("本地撤回邀约 " + id);   // 会话454：撤回即收起等待窗（点窗上「取消」时 wrapper 已先关过 ⇒ 这里只清引用）
            }
            if (_cancelSentIds.Contains(id))
            {
                Debug.Log(LogPrefix + "duel.cancel 已发过，不重复发送：id=" + id);
                return;
            }
            if (!CloudOnlineNow)
            {
                // 会话469：离线时用户点了取消 ⇒ 本地已复位但 cancel 发不出去；记入待清理，重连后自动补发并按服务器终态收口。
                if (meta != null) RememberAbandonedMeta(meta, "本地撤回时离线");
                _lastError = "cancel:offline";
                Debug.LogWarning(LogPrefix + "duel.cancel 未发送：自有云不在线（id=" + id + "；本地状态已复位，重连后补撤回）");
                return;
            }
            if (meta != null) _cancelMeta[id] = meta;
            _cancelSentIds.Add(id);
            _cancelCount++;
            string body = JsonUtility.ToJson(new DuelCancelRequest { id = id });
            Debug.Log(LogPrefix + "duel.cancel → id=" + id + "（🔶 自有云信令；本地状态已立即复位）");
            try { SocialCloudRuntime.Post(SocialCloudOps.DuelCancel, body, delegate(SocialCloudResult r) { OnCancelResult(id, r); }); }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "duel.cancel 派发异常 " + e.GetType().Name + "（id=" + id + "；本地已复位）");
                OnCancelResult(id, null);
            }
        }

        static void OnCancelResult(string id, SocialCloudResult r)
        {
            AbandonedOutgoing orphan;
            _abandonedById.TryGetValue(id, out orphan);
            AbandonedOutgoing meta;
            _cancelMeta.TryGetValue(id, out meta);
            if (r != null && r.Success)
            {
                var resp = ParseJson<InvitationResponseDto>(r.ResponseJson);
                if (resp != null && resp.ok && resp.invitation != null && !string.IsNullOrEmpty((resp.invitation.id ?? "").Trim()))
                {
                    var view = InvitationView.From(resp.invitation);
                    _known[id] = view;
                    Debug.Log(LogPrefix + "duel.cancel 已确认：id=" + id + " state=" + view.State + " already=" + resp.already + "（本地状态此前已复位）");
                    if (orphan != null) ResolveAbandonedInvite(orphan, view.State == "pending" ? "cancelled" : view.State, "cancel_ack");
                }
                else
                {
                    Debug.LogWarning(LogPrefix + "duel.cancel 2xx 但回包无法解析：id=" + id + "（服务端已受理；以 inbox 对账为准）");
                }
                return;
            }
            string code = r != null ? (string.IsNullOrEmpty(r.Code) ? "error" : r.Code) : "exception";
            _lastError = "cancel:" + code;
            // 会话469：取消被拒若是「邀请已不在 pending」（duel_not_pending / duel_expired / invitation_not_found）⇒ 不是传输失败，
            // 而是对方已接受/拒绝/已过期或已不存在：按服务器终态如实收口（发出方不能再被提示「撤回未送达，将按 TTL 过期」）。
            string terminal = TerminalStateFromCancelError(code, r);
            if (terminal.Length > 0)
            {
                InvitationView known;
                _known.TryGetValue(id, out known);
                InvitationView tv = BuildTerminalView(id, terminal, "server:" + code, known, orphan ?? meta);
                tv.UpdatedSeq = Math.Max(tv.UpdatedSeq, (known != null ? known.UpdatedSeq : 0) + 1);
                _known[id] = tv;
                _cancelMeta.Remove(id);
                if (orphan != null) { ResolveAbandonedInvite(orphan, terminal, "cancel_rejected:" + code); return; }
                _lastResolvedInvitationId = id;
                _lastResolvedState = terminal;
                _outgoingResolved++;
                string who = tv.TargetName();
                string modeName = ModeDisplay(tv.Mode);
                string notice;
                switch (terminal)
                {
                    case "accepted": notice = "「" + who + "」已接受你的" + modeName + "挑战（自有云信令；联机对局开局暂缓）"; Toast(notice); break;
                    case "declined": notice = "「" + who + "」拒绝了你的" + modeName + "挑战（自有云信令）"; Toast(notice); break;
                    case "expired": notice = "给「" + who + "」的" + modeName + "挑战邀请已过期，未撤回（自有云信令）"; Toast(notice); break;
                    default: notice = "给「" + who + "」的" + modeName + "挑战邀请已是终态 " + terminal + "（自有云信令）"; Toast(notice); break;
                }
                Debug.Log(LogPrefix + "duel.cancel 被服务器按终态拒绝（id=" + id + " code=" + code + " state=" + terminal + "）⇒ 不是撤回成功、也不是传输失败；已按服务器终态收口：" + notice);
                return;
            }
            Debug.LogWarning(LogPrefix + "duel.cancel 未确认：id=" + id + " code=" + code + "（本地状态已复位；服务端邀请将按 TTL 过期，重连后按终态对账）");
            if (orphan != null)
            {
                // 重连清理的撤回未确认（超时/网络/5xx）：保留待清理项，允许下一轮轮询节拍重试。
                _cancelSentIds.Remove(id);
                _cancelMeta.Remove(id);
                Debug.LogWarning(LogPrefix + "重连清理 duel.cancel 未确认（id=" + id + " code=" + code + "）⇒ 保留待清理项，" + PollIntervalSeconds + "s 后随轮询重试，并按 inbox 服务器终态对账");
                return;
            }
            ToastError("撤回邀请未送达服务器（" + code + "）；本地已复位（自有云信令）");
        }

        /// <summary>duel.cancel 的语义错误码 → 服务器终态；非终态（超时/网络/401/5xx/其他）返回 ""。优先用错误信封里的 `state`（social_v2.py ApiError.extra 顶层字段）。</summary>
        static string TerminalStateFromCancelError(string code, SocialCloudResult r)
        {
            string c = (code ?? "").Trim().ToLowerInvariant();
            string srvState = "";
            try
            {
                if (r != null && !string.IsNullOrEmpty(r.ResponseJson))
                {
                    var err = ParseJson<InvitationResponseDto>(r.ResponseJson);
                    if (err != null && !string.IsNullOrEmpty(err.state)) srvState = err.state.Trim().ToLowerInvariant();
                }
            }
            catch (Exception) { }
            if (c == "duel_expired") return "expired";
            if (c == "duel_not_pending")
            {
                if (srvState == "accepted" || srvState == "declined" || srvState == "cancelled" || srvState == "expired") return srvState;
                return "closed";
            }
            if (c == "invitation_not_found") return "expired";
            return "";
        }

        static string TargetName(this InvitationView v)
        {
            if (v == null) return "";
            if (!string.IsNullOrEmpty(v.ToName)) return v.ToName;
            if (!string.IsNullOrEmpty(v.ToPid)) return v.ToPid;
            return "";
        }

        static InvitationView BuildTerminalView(string id, string state, string resolvedBy, InvitationView known, AbandonedOutgoing meta)
        {
            InvitationView tv = known != null
                ? known.CloneAs(state, resolvedBy, known.UpdatedSeq)
                : new InvitationView { Id = id ?? "", State = state ?? "", ResolvedBy = resolvedBy ?? "" };
            tv.State = state ?? "";
            tv.ResolvedBy = resolvedBy ?? "";
            if (meta != null)
            {
                if (string.IsNullOrEmpty(tv.ToName)) tv.ToName = meta.TargetName ?? "";
                if (string.IsNullOrEmpty(tv.Mode)) tv.Mode = meta.Mode ?? "";
                if (string.IsNullOrEmpty(tv.FromPid)) tv.FromPid = meta.OwnerPid ?? "";
            }
            return tv;
        }

        static string OwnerOf(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                InvitationView v;
                if (_known.TryGetValue(id, out v) && v != null && !string.IsNullOrEmpty(v.FromPid)) return v.FromPid;
            }
            return _sessionPid ?? CurrentPid();
        }

        // ============================================================ 🔶 会话469：放弃的外发邀请（断线清理 / 异常 Reset / 离线取消）

        static void RememberAbandoned(string id, string ownerPid)
        {
            if (string.IsNullOrEmpty(id)) return;
            string owner = !string.IsNullOrEmpty(ownerPid) ? ownerPid : OwnerOf(id);
            RememberAbandonedMeta(new AbandonedOutgoing { Id = id, OwnerPid = owner, TargetName = _activeOutTargetName ?? "", Mode = _activeOutMode ?? "" }, "放弃");
        }

        static void RememberAbandonedMeta(AbandonedOutgoing meta, string why)
        {
            if (meta == null || string.IsNullOrEmpty(meta.Id) || _abandonedById.ContainsKey(meta.Id)) return;
            if (string.IsNullOrEmpty(meta.OwnerPid)) meta.OwnerPid = OwnerOf(meta.Id);
            _abandoned.Add(meta);
            _abandonedById[meta.Id] = meta;
            Debug.LogWarning(LogPrefix + "邀请 " + meta.Id + "（对手 " + (meta.TargetName ?? "") + " · " + (meta.Mode ?? "") + "）记入待重连清理（" + why + "）：重连后若仍是同一账号 pid 将补发 duel.cancel，并按服务器终态收口");
        }

        /// <summary>重连换了账号：丢掉不属于当前 pid 的待清理项（⛔ 不拿新账号的令牌去取消旧账号的邀请）。</summary>
        static void PruneAbandonedForPid(string pid)
        {
            if (_abandoned.Count == 0) return;
            for (int i = _abandoned.Count - 1; i >= 0; i--)
            {
                var a = _abandoned[i];
                if (a == null) { _abandoned.RemoveAt(i); continue; }
                if (string.Equals(a.OwnerPid, pid, StringComparison.Ordinal)) continue;
                _abandoned.RemoveAt(i);
                _abandonedById.Remove(a.Id);
                Debug.LogWarning(LogPrefix + "待清理邀请 " + a.Id + " 属于旧账号 pid=" + (a.OwnerPid ?? "<空>") + "，当前 pid=" + pid + " ⇒ 丢弃跟踪（不跨账号撤回；原邀请由服务器 TTL 过期）");
            }
        }

        /// <summary>重连后对同一账号的待清理外发邀请补发 duel.cancel（每 id 只发一次）。</summary>
        static void FlushAbandonedOutgoing(string pid)
        {
            if (_abandoned.Count == 0 || !CloudOnlineNow) return;
            var copy = new List<AbandonedOutgoing>(_abandoned);
            for (int i = 0; i < copy.Count; i++)
            {
                var a = copy[i];
                if (a == null || !string.Equals(a.OwnerPid, pid, StringComparison.Ordinal)) continue;
                if (_cancelSentIds.Contains(a.Id)) continue;
                _cancelMeta[a.Id] = a;
                _cancelSentIds.Add(a.Id);
                _cancelCount++;
                string body = JsonUtility.ToJson(new DuelCancelRequest { id = a.Id });
                Debug.Log(LogPrefix + "duel.cancel → id=" + a.Id + "（🔶 会话469 重连清理：断线前已放弃的邀请，向服务器补撤回；终态以回包/inbox 为准，不开局）");
                string id = a.Id;
                try { SocialCloudRuntime.Post(SocialCloudOps.DuelCancel, body, delegate(SocialCloudResult r) { OnCancelResult(id, r); }); }
                catch (Exception e)
                {
                    Debug.LogWarning(LogPrefix + "duel.cancel（重连清理）派发异常 " + e.GetType().Name + "（id=" + id + "）");
                    OnCancelResult(id, null);
                }
            }
        }

        /// <summary>放弃的外发邀请按服务器终态收口（来自 cancel 回包 / cancel 拒绝里的 state / 重连 inbox 终态）。幂等：已收口则忽略。</summary>
        static void ResolveAbandonedInvite(AbandonedOutgoing orphan, string state, string source)
        {
            if (orphan == null || !_abandonedById.ContainsKey(orphan.Id)) return;
            _abandonedById.Remove(orphan.Id);
            _abandoned.Remove(orphan);
            _cancelMeta.Remove(orphan.Id);
            _cancelSentIds.Remove(orphan.Id);
            _abandonedResolvedCount++;
            _lastResolvedInvitationId = orphan.Id;
            _lastResolvedState = state;
            _outgoingResolved++;
            string who = orphan.TargetName ?? "";
            string modeName = ModeDisplay(orphan.Mode);
            Debug.Log(LogPrefix + "放弃的外发邀请 " + orphan.Id + "（对手 " + who + " · " + (orphan.Mode ?? "") + "）经 " + source + " 收口 → " + state + "（重连清理；不开局）");
            if (state == "accepted")
            {
                string notice = "「" + who + "」已接受你的" + modeName + "挑战（自有云信令；联机对局开局暂缓）";
                Toast(notice);
                Debug.Log(LogPrefix + "放弃后仍被接受的邀请已如实告知：" + notice);
            }
            else if (state == "declined")
            {
                Toast("「" + who + "」拒绝了你的" + modeName + "挑战（自有云信令）");
            }
        }

        // ============================================================ 🔶 会话469：本地到期看门狗（只兜底；服务器终态优先）

        /// <summary>用服务器时基（`inbox.serverTime` 校正）比较 `expiresAtMs`。仅处理仍 pending 的活动外发邀请与收到的挂起邀请；本地收口标 `resolvedBy=local_ttl`。</summary>
        static void CheckLocalDeadlines()
        {
            if (!CloudOnlineNow) return;
            if (!_serverClockSynced) return;     // 尚未用 inbox.serverTime 校正 ⇒ 不拿未校正的本地时钟判服务器邀请到期
            long nowServer = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + _serverOffsetMs;
            string active = _activeOutInvitationId;
            if (!string.IsNullOrEmpty(active))
            {
                InvitationView v;
                if (_known.TryGetValue(active, out v) && v != null && v.State == "pending" && v.ExpiresAtMs > 0 && nowServer >= v.ExpiresAtMs + LocalExpiryGraceMs)
                {
                    var tv = v.CloneAs("expired", LocalTtlResolver, v.UpdatedSeq);
                    _known[active] = tv;
                    _localExpiryCount++;
                    Debug.LogWarning(LogPrefix + "本地到期看门狗（外发）：邀请 " + active + " expiresAtMs=" + v.ExpiresAtMs + " 服务器时基≈" + nowServer
                                     + " 已过有效期 +" + LocalExpiryGraceMs + "ms 仍未收到服务器终态 ⇒ 本地按 expired 收口并收起等待窗（后续以 inbox 服务器终态为准）");
                    ResolveOutgoing(tv);
                }
            }
            if (_pendingById.Count > 0)
            {
                List<string> due = null;
                foreach (var kv in _pendingById)
                {
                    InvitationView v;
                    if (kv.Value == null || !_known.TryGetValue(kv.Key, out v) || v == null || v.State != "pending") continue;
                    if (v.ExpiresAtMs <= 0 || nowServer < v.ExpiresAtMs + LocalExpiryGraceMs) continue;
                    if (due == null) due = new List<string>();
                    due.Add(kv.Key);
                }
                if (due == null) return;
                for (int i = 0; i < due.Count; i++)
                {
                    string id = due[i];
                    InvitationView v; PracticeChallenge c;
                    if (!_pendingById.TryGetValue(id, out c) || c == null) continue;
                    if (!_known.TryGetValue(id, out v) || v == null || v.State != "pending") continue;
                    var tv = v.CloneAs("expired", LocalTtlResolver, v.UpdatedSeq);
                    _known[id] = tv;
                    _localExpiryCount++;
                    RemoveLocalPending(id);
                    string notice = "「" + (c.PlayerName ?? "") + "」的" + ModeDisplay(c.ModeKey) + "挑战邀请已过期（自有云信令）";
                    Toast(notice);
                    Debug.LogWarning(LogPrefix + "本地到期看门狗（收到）：邀请 " + id + " expiresAtMs=" + v.ExpiresAtMs + " 服务器时基≈" + nowServer
                                     + " 已过有效期 +" + LocalExpiryGraceMs + "ms 仍未收到服务器终态 ⇒ 本地按 expired 收口、移出挂起队列：" + notice);
                }
            }
        }

        /// <summary>本地看门狗先落的 local_ttl 临时终态被服务器权威终态覆盖时：记录；若权威终态不是 expired 或对方已接受/拒绝则如实提示。</summary>
        static void NoteAuthoritativeAfterLocalTtl(InvitationView view, InvitationView provisional, bool own, string source)
        {
            Debug.Log(LogPrefix + "收到服务器权威终态覆盖本地到期看门狗的临时终态：id=" + view.Id + " 本地=" + provisional.State + " → 服务器=" + view.State + "（source=" + source + "）");
            if (!own) return;
            if (view.State == "accepted")
            {
                string notice = "「" + view.TargetName() + "」已接受你的" + ModeDisplay(view.Mode) + "挑战（自有云信令；联机对局开局暂缓）";
                Toast(notice);
            }
            else if (view.State == "declined")
            {
                Toast("「" + view.TargetName() + "」拒绝了你的" + ModeDisplay(view.Mode) + "挑战（自有云信令）");
            }
        }

        // ============================================================ 收到方：接受 / 拒绝（只回执，⛔ 不调用 TryChallengeMatchStart）

        /// <summary>`ChallengeManager.AcceptPracticeChallenge` 对云端邀请（`PracticeChallenge.InvitationId` 非空）的落点（🔶 自有云信令）。
        /// 只发 `duel.respond {id,accept:true}`；ack ok 且 state=accepted 后才移除本地挂起项并提示 <see cref="AcceptedInfoNotice"/>。
        /// ⛔ 任何分支都不调用 `TryChallengeMatchStart` / `NetMatchmaking.TryStart` / 不开任何战斗。</summary>
        public static bool TryAcceptIncoming(PracticeChallenge incoming)
        {
            if (incoming == null || string.IsNullOrEmpty(incoming.InvitationId)) return false;
            string id = incoming.InvitationId;
            if (!CloudOnlineNow)
            {
                Debug.LogWarning(LogPrefix + "duel.respond accept=true 跳过：自有云不在线（id=" + id + "；保持本地挂起项，未开局）");
                return false;
            }
            InvitationView known;
            if (_known.TryGetValue(id, out known) && known != null && known.State != "pending")
            {
                Debug.LogWarning(LogPrefix + "duel.respond accept=true：邀请 " + id + " 已是终态 " + known.State + " ⇒ 不发请求");
                if (known.State != "accepted")
                {
                    RemoveLocalPending(id);
                    ToastError("接受邀请失败：邀请已" + known.State + "（自有云信令）");
                    return false;
                }
                return false;
            }
            if (_respondInFlight.Contains(id))
            {
                Debug.LogWarning(LogPrefix + "duel.respond accept=true ignored：同一邀请已有应答在途（id=" + id + "）");
                return false;
            }
            _respondInFlight.Add(id);
            _respondCount++;
            bool acceptedNow = false;
            string body = JsonUtility.ToJson(new DuelRespondRequest { id = id, accept = true });
            Debug.Log(LogPrefix + "duel.respond accept=true → id=" + id + "（🔶 自有云信令；仅回执，等待服务器确认前不开始对局）");
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.DuelRespond, body, delegate(SocialCloudResult r)
                {
                    OnAcceptResult(id, incoming, r);
                    InvitationView k;
                    if (_known.TryGetValue(id, out k) && k != null && k.State == "accepted") acceptedNow = true;
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "duel.respond 派发异常 " + e.GetType().Name + "（id=" + id + "）");
                OnAcceptResult(id, incoming, null);
            }
            return acceptedNow;
        }

        static void OnAcceptResult(string id, PracticeChallenge incoming, SocialCloudResult r)
        {
            _respondInFlight.Remove(id);
            string name = incoming != null && !string.IsNullOrEmpty(incoming.PlayerName) ? incoming.PlayerName : id;
            if (r != null && r.Success)
            {
                var resp = ParseJson<InvitationResponseDto>(r.ResponseJson);
                if (resp != null && resp.ok && resp.invitation != null && !string.IsNullOrEmpty((resp.invitation.id ?? "").Trim()))
                {
                    var view = InvitationView.From(resp.invitation);
                    Debug.Log(LogPrefix + "duel.respond accept=true 已确认：id=" + id + " state=" + view.State + " already=" + resp.already + "（🔶 自有云信令）");
                    ApplyInvitation(view, "respond");
                    if (view.State == "accepted")
                    {
                        Debug.Log(LogPrefix + "邀请已接受（🔶 自有云信令；联机对局开局暂缓）—— 来自 " + name + " · " + ModeDisplay(view.Mode) + "；未调用 TryChallengeMatchStart、未开始任何对局");
                        _lastError = "";
                    }
                    else if (view.State != "pending")
                    {
                        _lastError = "respond:" + view.State;
                        ToastError("接受邀请未成功：当前状态 " + view.State + "（自有云信令）");
                    }
                    return;
                }
                FailRespond(id, true, incoming, "malformed_response");
                return;
            }
            string code = r != null ? (string.IsNullOrEmpty(r.Code) ? "error" : r.Code) : "exception";
            FailRespond(id, true, incoming, code);
        }

        /// <summary>`ChallengeManager.CancelPracticeMatchAndRefresh` 对云端收到的挂起邀请的落点：本地已按离线回退立即移除，这里发 `duel.respond {id,accept:false}`。</summary>
        public static void OnIncomingInviteDeclinedLocally(PracticeChallenge c)
        {
            if (c == null || string.IsNullOrEmpty(c.InvitationId)) return;
            string id = c.InvitationId;
            _pendingById.Remove(id);
            if (!CloudOnlineNow)
            {
                _lastError = "respond:offline";
                Debug.LogWarning(LogPrefix + "duel.respond accept=false 未发送：自有云不在线（id=" + id + "；本地挂起项已按离线回退移除）");
                return;
            }
            InvitationView known;
            if (_known.TryGetValue(id, out known) && known != null && known.State != "pending")
            {
                Debug.Log(LogPrefix + "duel.respond accept=false 跳过：邀请 " + id + " 已是终态 " + known.State);
                return;
            }
            if (_respondInFlight.Contains(id))
            {
                Debug.LogWarning(LogPrefix + "duel.respond accept=false ignored：同一邀请已有应答在途（id=" + id + "）");
                return;
            }
            _respondInFlight.Add(id);
            _respondCount++;
            string body = JsonUtility.ToJson(new DuelRespondRequest { id = id, accept = false });
            Debug.Log(LogPrefix + "duel.respond accept=false → id=" + id + "（🔶 自有云信令；本地挂起项已移除）");
            try { SocialCloudRuntime.Post(SocialCloudOps.DuelRespond, body, delegate(SocialCloudResult r) { OnDeclineResult(id, c, r); }); }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "duel.respond 派发异常 " + e.GetType().Name + "（id=" + id + "）");
                OnDeclineResult(id, c, null);
            }
        }

        static void OnDeclineResult(string id, PracticeChallenge c, SocialCloudResult r)
        {
            _respondInFlight.Remove(id);
            string name = c != null && !string.IsNullOrEmpty(c.PlayerName) ? c.PlayerName : id;
            if (r != null && r.Success)
            {
                var resp = ParseJson<InvitationResponseDto>(r.ResponseJson);
                if (resp != null && resp.ok && resp.invitation != null && !string.IsNullOrEmpty((resp.invitation.id ?? "").Trim()))
                {
                    var view = InvitationView.From(resp.invitation);
                    Debug.Log(LogPrefix + "duel.respond accept=false 已确认：id=" + id + " state=" + view.State + " already=" + resp.already + "（🔶 自有云信令）");
                    ApplyInvitation(view, "respond");
                    if (view.State == "declined") Toast("已拒绝「" + name + "」的挑战邀请（自有云信令）");
                    else Toast("拒绝邀请已送达，当前状态 " + view.State + "（自有云信令）");
                    return;
                }
                FailRespond(id, false, c, "malformed_response");
                return;
            }
            string code = r != null ? (string.IsNullOrEmpty(r.Code) ? "error" : r.Code) : "exception";
            FailRespond(id, false, c, code);
        }

        static void FailRespond(string id, bool accept, PracticeChallenge c, string code)
        {
            _lastError = "respond:" + code;
            string name = c != null && !string.IsNullOrEmpty(c.PlayerName) ? c.PlayerName : id;
            bool terminal = code == "duel_expired" || code == "duel_not_pending" || code == "not_recipient" || code == "invitation_not_found";
            if (terminal)
            {
                bool removed = RemoveLocalPending(id);
                InvitationView known;
                if (_known.TryGetValue(id, out known) && known != null && known.State == "pending")
                {
                    known.State = code == "duel_expired" ? "expired" : "closed";
                    known.ResolvedBy = "local_error:" + code;
                }
                if (accept)
                {
                    Debug.LogWarning(LogPrefix + "duel.respond accept=true 失败：id=" + id + " code=" + code + "（邀请已不可应答）⇒ 移除本地挂起项 removed=" + removed + "；未开局");
                    ToastError("接受邀请失败：邀请已失效（" + code + "）（自有云信令）");
                }
                else
                {
                    Debug.LogWarning(LogPrefix + "duel.respond accept=false 失败：id=" + id + " code=" + code + "（邀请已不可应答；本地挂起项此前已移除 removed=" + removed + "）");
                    ToastError("拒绝未送达：邀请已失效（" + code + "）（自有云信令）");
                }
                return;
            }
            if (accept)
            {
                // 传输/401/5xx：保留本地挂起项，用户可在恢复后重试；⛔ 不先移除、不假装成功、不开局
                Debug.LogWarning(LogPrefix + "duel.respond accept=true 失败：id=" + id + "（来自 " + name + "）code=" + code + " ⇒ 保持本地挂起项与 State=" + ChallengeManager.State + "，未开局");
                ToastError("接受邀请失败：" + code + "（自有云信令）");
            }
            else
            {
                // 本地挂起项已按离线回退立即移除；如实告知对方可能仍看到 pending 直到 TTL 过期
                Debug.LogWarning(LogPrefix + "duel.respond accept=false 失败：id=" + id + " code=" + code + "（本地挂起项已移除；对方侧受邀记录可能保持 pending 直到过期）");
                ToastError("拒绝邀请未能送达服务器：" + code + "（自有云信令；本地已移除）");
            }
        }

        // ============================================================ 会话离线 / 换号清理

        static void OnWentOffline(string reason)
        {
            _wasOnline = false;
            _sessionPid = null;
            _lastBeatCount = 0;
            _inboxInFlight = false;
            _pollTimer = 0f;
            _friendsRefreshing = false;
            _directoryRefreshing = false;
            _respondInFlight.Clear();
            FailInFlightSend("离线/降级（" + reason + "）");
            ClearCloudOwnedLocalState(reason);
            _pollTimer = 0f;
        }

        static void FailInFlightSend(string why)
        {
            var req = _inFlightSend;
            _inFlightSend = null;
            if (req == null || req.Settled) return;
            req.Settled = true;
            _lastError = "send:cloud_offline";
            Debug.LogWarning(LogPrefix + why + "：在途 duel.send 作废（opId=" + (req.OpId ?? "<未发出>") + "）⇒ 回退离线边界，不置 InviteSent");
            try { ChallengeManager.ShowOfflineDuelBoundary(req.Mode, req.OpponentName, req.PlayerIdArg, "自有云信令失败：cloud_offline"); } catch (Exception) { }
        }

        static void ClearCloudOwnedLocalState(string reason)
        {
            HideWaitingOpponent("会话离线/换号（" + reason + "）");   // 会话454：掉线/换号 ⇒ 本地不再跟踪这条邀约，等待窗一并收起（不留悬空模态窗）
            // 1) 收到方：清掉全部云端来源的挂起邀请（按 id 精准移除；不动本地非云挂起项）
            var ids = new List<string>();
            foreach (var kv in _pendingById) if (!string.IsNullOrEmpty(kv.Key) && !ids.Contains(kv.Key)) ids.Add(kv.Key);
            var pend = ChallengeData.PendingPracticeMatches;
            if (pend != null)
            {
                for (int i = 0; i < pend.Count; i++)
                {
                    var c = pend[i];
                    if (c != null && c.IsCloudInvitation && !ids.Contains(c.InvitationId)) ids.Add(c.InvitationId);
                }
            }
            _pendingById.Clear();
            int removedCount = 0;
            for (int i = 0; i < ids.Count; i++) if (ChallengeData.RemovePendingByInvitationId(ids[i])) removedCount++;
            if (removedCount > 0) { try { ChallengeEngine.Initialize(); } catch (Exception) { } }
            // 2) 发出方：活动邀请回 Idle（不自动开局、不自动重发）
            if (!string.IsNullOrEmpty(_activeOutInvitationId))
            {
                string id = _activeOutInvitationId;
                string who = _activeOutTargetName;
                string mode = _activeOutMode;
                // 会话469：本地放弃 ≠ 服务器已取消；记入待清理，重连（同一 pid）后补 duel.cancel 并按服务器终态如实告知。
                RememberAbandonedMeta(new AbandonedOutgoing { Id = id, OwnerPid = OwnerOf(id), TargetName = who ?? "", Mode = mode ?? "" }, "会话离线/换号：" + reason);
                _activeOutInvitationId = null;
                ClearActiveOutMeta();
                bool settled = ChallengeManager.CloudSettleOutgoing(id, reason);
                Debug.LogWarning(LogPrefix + "会话离线/换号（" + reason + "）：放弃活动邀请跟踪 id=" + id + "（对手 " + (who ?? "<空>") + "）⇒ State 回 Idle（settled=" + settled + "；不自动开局）");
            }
            if (removedCount > 0)
                Debug.LogWarning(LogPrefix + "会话离线/换号（" + reason + "）：移除 " + removedCount + " 条云端来源的挂起挑战（本地来源的挂起项不动）");
        }

        static void ResetSessionScoped()
        {
            _known.Clear();
            _pendingById.Clear();
            _respondInFlight.Clear();
            _cancelSentIds.Clear();
            _friendsByName.Clear();
            _directoryByName.Clear();
            _friendsCacheAt = -1f; _directoryCacheAt = -1f;
            _friendsRefreshing = false; _directoryRefreshing = false;
            _resolveNote = "";
            _cursor = 0;
            _inboxInFlight = false;
        }

        // ============================================================ 小工具

        static T ParseJson<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (Exception) { return null; }
        }

        static string CurrentPid()
        {
            try
            {
                var st = SocialCloudRuntime.Status;
                return st.IsCloudOnline ? (st.Pid ?? "").Trim() : "";
            }
            catch (Exception) { return ""; }
        }

        /// <summary>线上 mode 枚举（"Skirmish"/"Classic"）→ 官方模式词条键（`MainMenu/GameMode/Skirmish`→小冲突 · `MainMenu/GameMode/Classic`→经典；其它一律当 Skirmish，同原桥口径）。
        /// 会话454：收到挑战确认框（ChallengeManager.OnChallengeButtonClick）与桥内 <see cref="ModeDisplay"/> 共用这一份映射
        /// —— 判据 = 原版 `ChallengeButton.OnButtonClick` 对 `PracticeMatchPending.isClassic` 取的就是这两条词条键再 `GetTermTranslation`（`cpp2il/out_cpp2il_dev_ilspy/ChallengeButton.cs`）。</summary>
        public static string ModeLocKey(string mode)
        {
            return string.Equals(mode, SocialCloudDuelModes.Classic, StringComparison.Ordinal) ? "MainMenu/GameMode/Classic" : "MainMenu/GameMode/Skirmish";
        }

        static string ModeDisplay(string mode)
        {
            string key = ModeLocKey(mode);
            try { return Loc.T(key); } catch (Exception) { return mode ?? ""; }
        }

        // ============================================================ 等待对手窗（会话454 · 原版 `ChallengeManager.StartChallengeWithUser` 的 UI 行为）

        /// <summary>照原版 `StartChallengeWithUser`：`duel.send` ack pending 后在既有 `WindowsManager` 弹单钮模态窗
        /// `Demo/FriendsMenu/WaitingOpponent`（= 原版 `WindowsManager__ShowPopUp(instance, "Demo/FriendsMenu/WaitingOpponent", localize:1, closeOnEsc:0, "Demo/MainMenu/CancelButton", () =&gt; CancelDueling(fromClick:true))`）。
        /// 它作为 Popup 叠在 `DuelPopupWindow` 上（后者被 `ToBackground()`、被压暗层吃射线挡住）⇒ 等待回应期间不能再点模式钮；⛔ 不调 TryChallengeMatchStart、不开局。</summary>
        static void ShowWaitingOpponent(string invitationId)
        {
            try
            {
                HideWaitingOpponent("重新弹出前收旧窗");
                var wm = WindowsManager.Get();
                if (wm == null)
                {
                    Debug.LogWarning(LogPrefix + "等待对手窗未弹出：取不到 WindowsManager（原版 StartChallengeWithUser 这一跳会 NRE）⇒ 决斗弹窗保持原样（可点）");
                    return;
                }
                // 走既有单钮弹窗通道（PopUpGameWindow.Term → Loc.T：键在官方 13 语表里，中/英等各取译文）；
                // 包装会先关窗再回调 ⇒ 点「取消」= 原版 CancelDueling(fromClick:true) → CancelPracticeInvitation → 云路径 duel.cancel。
                wm.ShowPopUp(WaitingOpponentMessageKey, WaitingOpponentCancelKey, OnWaitingOpponentCancelled);
                _waitingPopup = wm.popUpWindow as PopUpGameWindow;
                _waitingPopupInvitationId = invitationId;
                if (_waitingPopup == null)
                {
                    Debug.LogWarning(LogPrefix + "等待对手窗 ShowPopUp 之后 popUpWindow 不是 PopUpGameWindow ⇒ 终态无法自动收起（如实出声）");
                    return;
                }
                Debug.Log(LogPrefix + "等待对手窗已弹出（原版 StartChallengeWithUser 的 `" + WaitingOpponentMessageKey + "`）：\"" + (_waitingPopup.MessageShown ?? "")
                          + "\" · 按钮「" + (_waitingPopup.PrimaryShown ?? "") + "」· 邀请 " + invitationId
                          + "（模态压住决斗弹窗；⛔ 未调 TryChallengeMatchStart、未开局。点取消 = CancelDueling(fromClick:true) → duel.cancel）");
            }
            catch (Exception e)
            {
                _waitingPopup = null;
                _waitingPopupInvitationId = null;
                Debug.LogWarning(LogPrefix + "等待对手窗弹出异常：" + e.GetType().Name + "（决斗弹窗保持原样）");
            }
        }

        /// <summary>收起本桥建的那扇「等待对手...」窗（只在还开着时 Close ⇒ WindowsManager 把底下的 DuelPopupWindow 从 Background 带回 Open，= 原版 `CancelDueling(fromClick:false) → HidePopUp() → ShowPreviousWindow`）。
        /// 幂等；窗体已被别处销毁 / 已被 ShowPopUp 包装关掉 ⇒ 只清引用，不碰别人的弹窗。</summary>
        static void HideWaitingOpponent(string why)
        {
            var p = _waitingPopup;
            _waitingPopup = null;
            _waitingPopupInvitationId = null;
            if (p == null) return;                      // Unity 假 null：已销毁 / 从未弹出
            try
            {
                if (p.CurrentState != WindowState.Closed)
                {
                    p.Close();
                    Debug.Log(LogPrefix + "等待对手窗已收起（" + why + "）⇒ 底下决斗弹窗回前台（原版 CancelDueling(fromClick:false) → HidePopUp）");
                }
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "等待对手窗收起异常：" + e.GetType().Name); }
        }

        /// <summary>等待窗唯一那颗钮（`Demo/MainMenu/CancelButton`）的回调 = 原版 `StartChallengeWithUser` 的 `onSubmit`：`CancelDueling(fromClick:true)`。
        /// 本仓 `WindowsManager.ShowPopUp` 包装已先关窗再回调 ⇒ 这里只撤回：云端邀约走 `CancelPracticeInvitation` → `duel.cancel` + 状态回 Idle；⛔ 不开局。</summary>
        static void OnWaitingOpponentCancelled()
        {
            _waitingPopup = null;
            _waitingPopupInvitationId = null;
            Debug.Log(LogPrefix + "等待对手窗点了「" + WaitingOpponentCancelKey + "」⇒ 原版 CancelDueling(fromClick:true)：撤回当前邀约（云端邀请 → duel.cancel）");
            try { ChallengeManager.CancelDueling(true); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "等待对手窗取消失败：" + e.GetType().Name); }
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

    /// <summary>🔶 自己设计（非原版）：仅在 `SocialCloudRuntime.Enabled` 时由 <see cref="SocialCloudDuelBridge"/> 建的隐藏泵（DontDestroyOnLoad）；每帧把 unscaled dt 交给桥。</summary>
    public sealed class SocialCloudDuelBridgePump : MonoBehaviour
    {
        void Update()
        {
            SocialCloudDuelBridge.Tick(Time.unscaledDeltaTime);
        }
    }
}
