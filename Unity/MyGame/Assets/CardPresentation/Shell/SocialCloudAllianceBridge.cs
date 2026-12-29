// SocialCloudAllianceBridge.cs — 会话453 · 联盟（Alliances）⇄ 可选自建云 `/__social` 联盟 op 桥（alliance.state / list / create / join / invite / cancelInvite / acceptInvite / rejectInvite / leave / op）
//
// 🔶 自己设计（非原版 · 服务器相关）：官方 PlayFab Groups（1068…1081）已不可用；本文件只把**既有的离线联盟功能**
//    （Shell/SocialData.AllianceRuntime.cs 的 `Alliance*` 写命令 + `AlliancesTab` / `AllianceSearchTab` / `AllianceMemberTab` /
//    `AllianceGeneralBinding` / `AllianceMemberOptionsPopup` / `SocialProfile` 的邀请按钮）接到我们自己的 `/__social` 联盟 op（服务端
//    `E:/warpforge/05_工具/server/social_v2.py` · 契约 `SOCIAL_V2_API.md` §9；2026-12-27 施工时逐段读过服务端校验代码）。
//
// ============================ 口径（与 SocialCloudRuntime / SocialCloudConfig 一致）============================
//   · **默认关闭**：`SocialCloudRuntime.Enabled == false` ⇒ `AutoBoot` 不建泵、`Tick` 立刻返回；`CloudOnlineNow` 恒 false ⇒
//     SocialData 的每个 `Alliance*` 写命令都走原离线分支（逐字不变）；不建对象、不发网络、不碰盘、不改任何静态投影。
//   · 只有 `SocialCloudRuntime.Enabled && Status.IsCloudOnline`（OnlineRegistered / OnlineCloudGuest）才走云。DegradedOffline /
//     OfflineGuest / PendingApproval / Offline ⇒ **当次调用直接落回原离线本地行为**（不排队、不假装发过、不碰自有云）。
//   · **读**（`alliance.state` 每 3s + 认证/操作后立刻；`alliance.list` 每 9s + 操作后 + 搜索钮触发）：把服务器 `current` / `invitations` / `groups`
//     映射进**内存里的云叠加态**（`SocialData.AllianceCloudApplyOverlay`），既有静态表 `AllianceName / Members / Invitations /
//     OpenAlliances / MyRoleId …` 由它投影；⛔ **不写**本地离线存档 `_ours_AllianceState`、⛔ 不上传本地演示种子 `wf-seed-*`
//     （只在 `alliance.list` 返回的服务器真实列表里选）。内容无变化时不重新投影、不广播（避免轮询把联盟页每 3s 重建一次）。
//     云离线 / 降级 / 登出 / 401 / 换号 ⇒ 撤叠加态并按本地离线存档原样重投影（`AllianceCloudClearOverlay`）。
//   · **写**（create / join / acceptInvite / rejectInvite / invite / cancelInvite / leave / promote / demote / transfer / kick /
//     updateInfo / setBadge）：云在线时一律走服务器，带客户端幂等键 `opId`（`wfally-<GUID N>`）；**⛔ 不做乐观成功**：
//     `AllianceOpResult` 新增 additive `Pending/OpId` —— 请求发出后返回 `Waiting(opId)`（`Ok=false, Pending=true, Error=""`），
//     ⛔ 不置 Ok、不改本地离线存档、不写本地 SentInvites；只有收到服务器 `ok:true` 回包才把回包里的 group/invitation 补进云快照、
//     清 Pending 并广播 `AllianceChanged`（UI 由既有订阅重画）。随后立刻重新 `alliance.state + alliance.list` 对账。
//     · 语义拒绝（4xx 或 2xx ok:false：403 forbidden / 409 group_full·name_taken·already_in_alliance / 404 …）：清 Pending、
//       发可读错误横幅（`MessageToast`）、广播 `AllianceChanged` 让按钮恢复，再重新拉 state/list（服务端为唯一真相）。
//     · 传输超时 / 网络 / 5xx / 畸形回包 / 客户端取消：**结果未知** ⇒ 标 Unconfirmed（`_unconfirmedCount`、不当作成功），
//       运行时会因此降级 Offline ⇒ 本桥按离线切换撤叠加态、回本地离线视图；下次恢复在线后重新拉 state 以服务器为准。
//     · 同一时刻只允许一条在途写命令（第二条直接 Fail 可读提示，不排队、不并发乱序）。
//   · 映射（服务器 group → D4 本地模型）：`id/name/desc/region/badgeId/badgeTier/members[].{pid→Id,name,role}`；
//     成员 `IsPlayer` = pid 等于本会话自有云身份 pid；当前成员角色取服务器（`group.role` 对 actor 的角色；缺省退回成员自身 role）；
//     `Rating=0 / DraftRating=0 / RankedRating="" / DraftRating="" / Season=0`（服务器不提供段位/奖杯，不发明数值）；
//     `MemberMax=20`（服务器固定容量）；`Privacy=0`（服务器联盟均开放加入）；`LastActivityMs=0`（服务器不提供活跃时间）；
//     在线状态未知 ⇒ `Online=false, Status=0`（归一后 Disconnected(1)：他人状态点透明、自己仍按原版「自己恒绿」）。
//     `badgeId==""` / `badgeTier==0` 由既有 `NormalizeAllianceGroup` 按 D4 默认徽章兜底（与原版默认奖杯回落同口径）。
//   · 已知服务端边界（如实记，不伪装）：
//       ① `alliance.state.invitations` 只回**收到**的 pending 邀请；🆕 会话469：新服务端在同一响应**纯追加** `sentInvites` =
//          本 actor 作为邀请人（fromPid）发出、仍 pending 的外发邀请摘要（仅本人可见，按 createdAtMs 升序）。本桥把它水合/对账进
//          内存映射 `_sent`（`invitationId` 用于取消/按钮文案）⇒ 重启、重连、换设备后仍显示「已邀请」并能取消；
//          服务器不再列出的旧映射（已接受/已拒绝/已过期/已被撤回/团已解散）按服务器权威移除；取消 Ack 前不清在途那条、邀请 Ack 前
//          不提前点亮。**旧服务端（无 `sentInvites` 键）**：行为逐字同旧——只在内存跟踪本会话经本桥发出的邀请，重启后不能取消，
//          再次邀请时服务端按（团, 目标）去重返回同一条 pending（`already:true`）。⛔ 仍不持久化、不写离线存档/PlayerPrefs。
//          边界：`sentInvites` 只列 fromPid == 本人的记录；若另一版主已发出同团同目标邀请，本人再邀会得到 `already:true` + 对方的邀请，
//          该条在下次 `alliance.state` 对账时会按 `sentInvites` 规则移除（按钮回到「邀请」，再点仍幂等 `already:true`，不会重复发邀请）。
//       ② 服务器邀请形状不含被邀团的 memberCount/badge/region；本桥用 `alliance.list` 的同一 groupId 快照补全（真实值）。
//          目录尚未到达时该邀请行成员数为 0 ⇒ 既有 `FillInvitations` 过滤（MemberCount>0）会暂时隐藏，目录到达后自动出现。
//       ③ 服务器联盟没有 privacy 字段（均开放加入）：云模式建盟选 Private、或把当前盟改 Private ⇒ 诚实 Fail，不假装成功。
//       ④ 云模式建盟/改盟/改徽章等由服务器定成败；不走本地离线 `CommitAllianceState`，不写本地离线存档、不追加本地离线联盟系统聊天事件。
//       ⑤ `alliance.list` 的 `query` 只做 name/desc 匹配；D4 列表本身只按 Name 过滤 ⇒ 桥一律拉全量列表，由既有 UI 本地过滤（不发 query）。
//   · 日志只写 op / 动作 / opId / groupId / 邀请 id / pid / rev / 错误码 / HTTP 状态；⛔ 不写令牌、密码、请求头。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版 · 服务器相关）：自有云联盟桥（全静态、只在主线程读写）。
    /// Play 模式由隐藏泵 <see cref="SocialCloudAllianceBridgePump"/> 每帧调 <see cref="Tick(float)"/>；自检用 <see cref="PumpForTest"/> / <see cref="Tick(float)"/> 手动驱动。</summary>
    public static class SocialCloudAllianceBridge
    {
        public const string LogPrefix = "[CloudAlliance] ";
        /// <summary>`alliance.state` 轮询间隔（unscaled 秒）。</summary>
        public const float StatePollIntervalSeconds = 3f;
        /// <summary>`alliance.list` 轮询间隔（unscaled 秒；另在会话开始 / 写操作回包 / 搜索钮时立即拉）。</summary>
        public const float DirectoryPollIntervalSeconds = 9f;
        /// <summary>服务器固定联盟容量（social_v2.py `MAX_MEMBERS = 20`）。</summary>
        public const int ServerCapacity = 20;
        public const int ServerNameMinLength = 3;
        public const int ServerNameMaxLength = 24;

        // 写命令 kind（诊断 / 日志用）
        public const string KindCreate = "create", KindJoin = "join", KindInvite = "invite", KindCancelInvite = "cancelInvite",
            KindAcceptInvite = "acceptInvite", KindRejectInvite = "rejectInvite", KindLeave = "leave",
            KindPromote = "promote", KindDemote = "demote", KindTransfer = "transfer", KindKick = "kick",
            KindUpdateInfo = "updateInfo", KindSetBadge = "setBadge";

        const string MsgNotReady = "自有云联盟数据正在同步，请稍后重试。";
        const string MsgBusy = "上一个联盟操作仍在进行中，请稍后再试。";
        const string MsgOfflineUnconfirmed = "网络异常：联盟操作结果未确认（可能已生效，也可能没有）。已切回离线本地视图，恢复联网后会以服务器状态为准。";
        const string MsgUnauthorized = "自有云登录已失效，请重新登录后再试。";
        const string MsgOnlineUnconfirmed = "网络异常：联盟操作结果未确认，正在重新同步服务器状态，请以刷新后的显示为准。";

        // ============================================================ JSON 契约 DTO（逐字 = social_v2.py `_alliance_*` 实际回包；嵌套在本类内避免与其它桥重名）

        [Serializable]
        public class GroupDto
        {
            public string id;
            public string name;
            public string desc;
            public string region;
            public string badgeId;
            public int badgeTier;
            /// <summary>调用者（actor）在该团的角色：Leader/Admin/Moderator/Member；非成员 = null。⚠️ JsonUtility 把 null 读成 null/空串，按空处理。</summary>
            public string role;
            public MemberDto[] members;
            public int memberCount;
            public int rev;
            public long createdAtMs;
        }

        [Serializable]
        public class MemberDto
        {
            public string pid;
            public string name;
            public string role;
            public bool isLeader;
            public long joinedAtMs;
        }

        [Serializable]
        public class InvitationDto
        {
            public string id;
            public string groupId;
            public string groupName;
            public string fromPid;
            public string fromName;
            public string targetPid;
            public string targetName;
            public string state;
            public long createdAtMs;
            public long expiresAtMs;
        }

        /// <summary>🆕 会话469：`alliance.state.sentInvites[]` 的一项（服务器 `_invite_public` 全字段 + `invitationId` 别名）。
        /// 只列「本 actor 作为邀请人（fromPid）发出、sweep 后仍 pending」的联盟邀请；旧服务端没有该字段。</summary>
        [Serializable]
        public class SentInviteDto
        {
            public string invitationId;
            /// <summary>= invitationId（服务器同一值）；留作兼容直接复用 `_invite_public` 形状。</summary>
            public string id;
            public string groupId;
            public string groupName;
            public string fromPid;
            public string targetPid;
            public string targetName;
            public string state;
            public long createdAtMs;
            public long expiresAtMs;
        }

        [Serializable]
        public class StateDto
        {
            public bool ok;
            public GroupDto current;
            public InvitationDto[] invitations;
            /// <summary>🆕 会话469（纯追加 · 可选）：旧服务端响应没有这个键 ⇒ JsonUtility 留 null；是否「服务端带此字段」以原始 JSON 键为准（见 ApplySentInvitesFromState），不靠数组是否为 null 猜。</summary>
            public SentInviteDto[] sentInvites;
            public long rev;
            public long serverTime;
        }

        [Serializable]
        public class ListDto
        {
            public bool ok;
            public GroupDto[] groups;
            public int total;
            public long rev;
            public long serverTime;
        }

        [Serializable]
        public class GroupAckDto
        {
            public bool ok;
            public GroupDto group;
            public long rev;
            public bool already;
        }

        [Serializable]
        public class InviteAckDto
        {
            public bool ok;
            public InvitationDto invitation;
            public bool already;
            public long rev;
        }

        [Serializable]
        public class AcceptAckDto
        {
            public bool ok;
            public InvitationDto invitation;
            public GroupDto group;
            public bool already;
            public long rev;
        }

        [Serializable]
        public class LeaveAckDto
        {
            public bool ok;
            public string left;
            public bool dissolved;
            public long rev;
        }

        [Serializable]
        public class OpAckDto
        {
            public bool ok;
            public GroupDto group;
            public string action;
            public long rev;
            public int newRole;
            public bool changed;
            public string targetPid;
            public string kickedPid;
            public string newLeaderPid;
        }

        // ---- 请求体（只含该 op 真正要发的键；⛔ 不用"总是写全部字段"的通用 DTO 免得把空串/0 发给会拒收的可选字段）----

        [Serializable] sealed class CreateBody { public string opId, name, desc, region, badgeId; public int badgeTier; }
        [Serializable] sealed class JoinBody { public string opId, groupId; }
        [Serializable] sealed class InviteBody { public string opId, groupId, targetPid; }
        [Serializable] sealed class InviteDecisionBody { public string opId, invitationId; }
        [Serializable] sealed class LeaveBody { public string opId; }
        [Serializable] sealed class MemberOpBody { public string opId, action, groupId, targetPid; }
        [Serializable] sealed class UpdateInfoBody { public string opId, action, groupId, desc, region; }
        [Serializable] sealed class SetBadgeBody { public string opId, action, groupId, badgeId; public int badgeTier; }

        // ============================================================ 内部状态（全在主线程读写）

        sealed class SentInvite
        {
            public string InvitationId, GroupId, TargetId, TargetName;
            public long CreatedAtMs, ExpiresAtMs;
        }

        sealed class PendingOp
        {
            public string OpId, Kind, WireOp, GroupId, InvitationId, TargetKey, TargetPid, TargetName, Name, Desc, Region, BadgeId;
            public int BadgeTier, Mode;
        }

        static StateDto _state;                 // 最近一次 alliance.state 快照（或回包补丁后的快照）
        static ListDto _directory;              // 最近一次 alliance.list 快照
        static bool _stateLoaded;
        static long _lastAppliedRev = -1;       // 最近一次「回包补丁」写入的全局 rev（防旧 state 回包把补丁倒回去）
        static readonly List<SentInvite> _sent = new List<SentInvite>();
        static PendingOp _pending;
        static string _appliedSignature;
        static readonly List<Action> _directoryWaiters = new List<Action>();

        static bool _wasOnline;
        static string _sessionPid;
        static int _lastBeatCount;
        static float _clock, _nextStateAt, _nextListAt;
        static bool _stateInFlight, _listInFlight, _needState, _needList;
        static int _stateSerial, _listSerial;

        static string _lastError = "", _lastErrorMessage = "";
        static bool _lastOpSucceeded;
        static int _settlementSerial;
        static string _lastSettlementKind = "";
        static int _statePollCount, _stateOkCount, _stateFailCount, _listPollCount, _listOkCount, _listFailCount;
        static int _dispatchCount, _ackOkCount, _ackErrCount, _unconfirmedCount, _overlayApplyCount;

        static SocialCloudAllianceBridgePump _pump;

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
        /// <summary>是否有等待服务器确认的写命令。</summary>
        public static bool HasPendingOp { get { return _pending != null; } }
        public static string PendingKind { get { return _pending != null ? (_pending.Kind ?? "") : ""; } }
        public static string PendingOpId { get { return _pending != null ? (_pending.OpId ?? "") : ""; } }
        public static bool StateLoaded { get { return _stateLoaded; } }
        public static bool DirectoryLoaded { get { return _directory != null; } }
        public static string SessionPid { get { return _sessionPid ?? ""; } }
        public static long StateRev { get { return _state != null ? _state.rev : 0; } }
        public static string CurrentGroupId { get { return _state != null && IsRealGroup(_state.current) ? _state.current.id : ""; } }
        public static int TrackedSentInviteCount { get { return _sent.Count; } }
        public static string LastError { get { return _lastError ?? ""; } }
        public static string LastErrorMessage { get { return _lastErrorMessage ?? ""; } }
        /// <summary>最近一次结算的写命令是否成功（服务器 ok:true）。</summary>
        public static bool LastOpSucceeded { get { return _lastOpSucceeded; } }
        /// <summary>写命令结算序号（每次 ack 成功 / 语义拒绝 / 结果未确认 +1；UI 用来判断「我那条 pending 是否已收口」）。</summary>
        public static int SettlementSerial { get { return _settlementSerial; } }
        public static string LastSettlementKind { get { return _lastSettlementKind ?? ""; } }
        public static bool StateInFlight { get { return _stateInFlight; } }
        public static bool ListInFlight { get { return _listInFlight; } }
        public static int StatePollCount { get { return _statePollCount; } }
        public static int StateOkCount { get { return _stateOkCount; } }
        public static int StateFailCount { get { return _stateFailCount; } }
        public static int ListPollCount { get { return _listPollCount; } }
        public static int ListOkCount { get { return _listOkCount; } }
        public static int ListFailCount { get { return _listFailCount; } }
        public static int DispatchCount { get { return _dispatchCount; } }
        public static int AckOkCount { get { return _ackOkCount; } }
        public static int AckErrCount { get { return _ackErrCount; } }
        public static int UnconfirmedCount { get { return _unconfirmedCount; } }
        public static int OverlayApplyCount { get { return _overlayApplyCount; } }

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
            var go = new GameObject("[WF] CloudAllianceBridge");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _pump = go.AddComponent<SocialCloudAllianceBridgePump>();
            Debug.Log(LogPrefix + "hidden pump started (social cloud enabled; state poll every " + StatePollIntervalSeconds + "s, list every " + DirectoryPollIntervalSeconds + "s)");
        }

        // ============================================================ 主线程泵（每帧 / 自检手动）

        /// <summary>主线程一拍：只在 `Enabled` 且云在线时轮询 `alliance.state` / `alliance.list`；离线/降级/登出/换号 ⇒ 撤云叠加回离线投影。</summary>
        public static void Tick(float deltaSeconds)
        {
            try
            {
                if (!SocialCloudRuntime.Enabled)
                {
                    if (_wasOnline || _pending != null || _state != null || _directory != null || SocialData.AllianceCloudOverlayActive) OnWentOffline("disabled");
                    return;
                }
                SocialCloudStatus st;
                try { st = SocialCloudRuntime.Status; }
                catch (Exception) { return; }
                if (st == null || !st.IsCloudOnline)
                {
                    string mode = st != null && !string.IsNullOrEmpty(st.Mode) ? st.Mode : "offline";
                    if (_wasOnline || _pending != null || _state != null || _directory != null || SocialData.AllianceCloudOverlayActive) OnWentOffline(mode);
                    return;
                }
                string pid = (st.Pid ?? "").Trim();
                if (pid.Length == 0) return;
                if (deltaSeconds < 0f || float.IsNaN(deltaSeconds)) deltaSeconds = 0f;
                _clock += deltaSeconds;
                int beat = st.BeatCount;
                bool restarted = _wasOnline && beat < _lastBeatCount;
                if (!_wasOnline || restarted || !string.Equals(_sessionPid, pid, StringComparison.Ordinal))
                {
                    if (_wasOnline)
                    {
                        // 会话切换 / 重启（不经过离线态的换号）：清掉旧会话的挂起项、快照与叠加，旧回包由 serial 作废。
                        bool hadPending = _pending != null;
                        int staleSerial = _settlementSerial;
                        ResetSessionScoped();
                        Debug.LogWarning(LogPrefix + "session switched (" + (_sessionPid ?? "<none>") + " -> " + pid + ") pending=" + hadPending
                                         + " settlementSerial=" + staleSerial + " ⇒ 旧会话快照/在途命令作废，不当作成功");
                        // 旧账号的云投影立刻撤掉（回本地离线投影），新会话的 state/list 到达后再叠加；旧在途回包由 serial/op 校验作废。
                        if (SocialData.AllianceCloudOverlayActive) SocialData.AllianceCloudClearOverlay(false);
                        else if (hadPending) SocialData.AllianceCloudNotifyUi();
                    }
                    _wasOnline = true;
                    _sessionPid = pid;
                    _lastBeatCount = beat;
                    _nextStateAt = _clock;
                    _nextListAt = _clock;
                    _needState = true;
                    _needList = true;
                    Debug.Log(LogPrefix + "session online pid=" + pid + " ⇒ 立即拉 alliance.state + alliance.list，之后每 "
                              + StatePollIntervalSeconds + "s / " + DirectoryPollIntervalSeconds + "s 轮询");
                }
                _lastBeatCount = beat;
                if (!_stateInFlight && (_needState || _clock >= _nextStateAt)) StartStatePoll();
                if (!_listInFlight && (_needList || _clock >= _nextListAt)) StartListPoll();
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
            bool active = SocialData.AllianceCloudOverlayActive;
            _state = null; _directory = null; _stateLoaded = false; _lastAppliedRev = -1;
            _sent.Clear(); _pending = null; _appliedSignature = null; _directoryWaiters.Clear();
            _wasOnline = false; _sessionPid = null; _lastBeatCount = 0;
            _clock = 0f; _nextStateAt = 0f; _nextListAt = 0f;
            _stateInFlight = false; _listInFlight = false; _needState = false; _needList = false;
            _stateSerial++; _listSerial++;
            _lastError = ""; _lastErrorMessage = ""; _lastOpSucceeded = false; _settlementSerial = 0; _lastSettlementKind = "";
            _statePollCount = 0; _stateOkCount = 0; _stateFailCount = 0; _listPollCount = 0; _listOkCount = 0; _listFailCount = 0;
            _dispatchCount = 0; _ackOkCount = 0; _ackErrCount = 0; _unconfirmedCount = 0; _overlayApplyCount = 0;
            _pump = null;
            if (active) SocialData.AllianceCloudClearOverlay(false);
        }

        // ============================================================ 轮询（读）

        static void StartStatePoll()
        {
            _needState = false;
            _stateInFlight = true;
            int serial = ++_stateSerial;
            _nextStateAt = _clock + StatePollIntervalSeconds;
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.AllianceState, "{}", delegate(SocialCloudResult r) { OnStateResult(serial, r); });
            }
            catch (Exception e)
            {
                if (serial == _stateSerial) { _stateInFlight = false; _nextStateAt = _clock + 1f; }
                Debug.LogWarning(LogPrefix + "alliance.state dispatch threw " + e.GetType().Name);
            }
        }

        static void StartListPoll()
        {
            _needList = false;
            _listInFlight = true;
            int serial = ++_listSerial;
            _nextListAt = _clock + DirectoryPollIntervalSeconds;
            try
            {
                SocialCloudRuntime.Post(SocialCloudOps.AllianceList, "{}", delegate(SocialCloudResult r) { OnListResult(serial, r); });
            }
            catch (Exception e)
            {
                if (serial == _listSerial) { _listInFlight = false; _nextListAt = _clock + 1.5f; }
                Debug.LogWarning(LogPrefix + "alliance.list dispatch threw " + e.GetType().Name);
                FlushDirectoryWaiters();
            }
        }

        static void OnStateResult(int serial, SocialCloudResult r)
        {
            if (serial != _stateSerial) return;                 // 已被更新的请求/回包补丁取代 ⇒ 静默作废
            _stateInFlight = false;
            _statePollCount++;
            if (r != null && r.Success)
            {
                var dto = Parse<StateDto>(r.ResponseJson);
                if (dto == null)
                {
                    _stateFailCount++;
                    _lastError = SocialCloudCodes.MalformedResponse;
                    _nextStateAt = _clock + 1f;
                    Debug.LogWarning(LogPrefix + "alliance.state malformed response (kept previous snapshot)");
                    return;
                }
                if (dto.rev < _lastAppliedRev)
                {
                    // 比已确认的写回包还旧的快照：不覆盖补丁，下一拍立刻重拉。
                    _needState = true; _nextStateAt = _clock;
                    return;
                }
                _state = dto;
                _stateLoaded = true;
                _stateOkCount++;
                if (dto.rev > _lastAppliedRev) _lastAppliedRev = dto.rev;
                // 🆕 会话469：新服务端带 `sentInvites` ⇒ 以它水合/对账外发映射（重启后可取消）；旧服务端无此键 ⇒ 沿用旧的仅本会话 Prune。
                if (!ApplySentInvitesFromState(dto, r.ResponseJson)) PruneSentForCurrent();
                RebuildOverlayAndApply(false);
                return;
            }
            _stateFailCount++;
            string code = r != null ? (r.Code ?? "") : SocialCloudCodes.Network;
            int http = r != null ? r.HttpStatus : 0;
            _lastError = code;
            _nextStateAt = _clock + 1f;
            Debug.LogWarning(LogPrefix + "alliance.state poll failed code=" + code + " http=" + http);
            if (!CloudOnlineNow) OnWentOffline(code);
        }

        static void OnListResult(int serial, SocialCloudResult r)
        {
            if (serial != _listSerial) return;
            _listInFlight = false;
            _listPollCount++;
            if (r != null && r.Success)
            {
                var dto = Parse<ListDto>(r.ResponseJson);
                if (dto == null)
                {
                    _listFailCount++;
                    _lastError = SocialCloudCodes.MalformedResponse;
                    _nextListAt = _clock + 1.5f;
                    Debug.LogWarning(LogPrefix + "alliance.list malformed response (kept previous directory)");
                    FlushDirectoryWaiters();
                    return;
                }
                _directory = dto;
                _listOkCount++;
                if (_stateLoaded && _state != null) RebuildOverlayAndApply(false);
                FlushDirectoryWaiters();
                return;
            }
            _listFailCount++;
            string code = r != null ? (r.Code ?? "") : SocialCloudCodes.Network;
            int http = r != null ? r.HttpStatus : 0;
            _lastError = code;
            _nextListAt = _clock + 1.5f;
            Debug.LogWarning(LogPrefix + "alliance.list poll failed code=" + code + " http=" + http);
            bool explicitRefresh = _directoryWaiters.Count > 0;      // 搜索钮等显式刷新：失败要让用户看见（后台轮询失败只记日志并稍后重试）
            if (explicitRefresh) ToastError("联盟目录刷新失败（" + HumanError(code, r != null ? r.Error : null, "") + "）");
            FlushDirectoryWaiters();
            if (!CloudOnlineNow) OnWentOffline(code);
        }

        /// <summary>🔶 自己设计：立即重拉 alliance.list（搜索钮 / 需要目录的调用方）；`onDone` 在本次请求收口（成功或失败，主线程）回调一次。</summary>
        public static void RefreshDirectory(Action onDone = null)
        {
            if (!CloudOnlineNow)
            {
                SafeInvoke(onDone);
                return;
            }
            if (onDone != null) _directoryWaiters.Add(onDone);
            _listSerial++;
            _listInFlight = false;
            _needList = true;
            _nextListAt = _clock;
            StartListPoll();
        }

        static void FlushDirectoryWaiters()
        {
            if (_directoryWaiters.Count == 0) return;
            var copy = _directoryWaiters.ToArray();
            _directoryWaiters.Clear();
            for (int i = 0; i < copy.Length; i++) SafeInvoke(copy[i]);
        }

        static void SafeInvoke(Action a)
        {
            if (a == null) return;
            try { a(); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "directory waiter threw " + e.GetType().Name); }
        }

        /// <summary>作废在途读请求并立刻各发一次新的 state / list（写回包后对账用）。</summary>
        static void ForceRefresh(bool state, bool directory)
        {
            if (!CloudOnlineNow) return;
            if (state)
            {
                _stateSerial++;
                _stateInFlight = false;
                _needState = true;
                _nextStateAt = _clock;
                StartStatePoll();
            }
            if (directory)
            {
                _listSerial++;
                _listInFlight = false;
                _needList = true;
                _nextListAt = _clock;
                StartListPoll();
            }
        }

        // ============================================================ 会话离线 / 换号清理

        static void ResetSessionScoped()
        {
            _state = null; _directory = null; _stateLoaded = false; _lastAppliedRev = -1;
            _sent.Clear(); _pending = null; _appliedSignature = null;
            _stateInFlight = false; _listInFlight = false;
            _needState = false; _needList = false;
            _stateSerial++; _listSerial++;
            _nextStateAt = _clock; _nextListAt = _clock;
        }

        static void OnWentOffline(string reason)
        {
            bool hadOnline = _wasOnline;
            bool hadPending = _pending != null;
            bool overlay = SocialData.AllianceCloudOverlayActive;
            if (!hadOnline && !hadPending && !overlay && _state == null && _directory == null)
            {
                FlushDirectoryWaiters();
                return;
            }
            string pendingKind = _pending != null ? (_pending.Kind ?? "") : "";
            _pending = null;
            bool unconfirmed = false;
            if (hadPending)
            {
                unconfirmed = true;
                _unconfirmedCount++;
                _settlementSerial++;
                _lastSettlementKind = pendingKind;
                _lastOpSucceeded = false;
                _lastErrorMessage = MsgOfflineUnconfirmed;
                _lastError = string.IsNullOrEmpty(reason) ? SocialCloudCodes.DegradedOffline : reason;
            }
            _wasOnline = false; _sessionPid = null; _lastBeatCount = 0;
            _state = null; _directory = null; _stateLoaded = false; _lastAppliedRev = -1;
            _sent.Clear(); _appliedSignature = null;
            _stateInFlight = false; _listInFlight = false; _needState = false; _needList = false;
            _nextStateAt = 0f; _nextListAt = 0f;
            _stateSerial++; _listSerial++;
            if (overlay) SocialData.AllianceCloudClearOverlay(false);      // 撤云叠加 → 按本地离线存档原样重投影 + 广播
            else if (hadPending || hadOnline) SocialData.AllianceCloudNotifyUi();
            FlushDirectoryWaiters();
            if (hadOnline || hadPending || overlay)
                Debug.LogWarning(LogPrefix + "offline/degraded (" + reason + "): 云叠加已撤回到本地离线投影；在途命令=" + (hadPending ? "结果未确认(不是成功)" : "无"));
            if (unconfirmed) ToastError(MsgOfflineUnconfirmed);
        }

        // ============================================================ 服务器快照 → 内存云叠加 → SocialData 投影

        static bool IsRealGroup(GroupDto g)
        {
            return g != null && !string.IsNullOrEmpty(g.id) && !string.IsNullOrEmpty(g.name);
        }

        static bool IsTerminalOrPendingInvitation(InvitationDto inv)
        {
            if (inv == null || string.IsNullOrEmpty(inv.id)) return false;
            string s = (inv.state ?? "").Trim().ToLowerInvariant();
            return s.Length == 0 || s == "pending";
        }

        /// <summary>服务器角色名 → D4 `GroupRole`（0..3）；认不出 ⇒ fallback。</summary>
        static int RoleIdOf(string role, int fallback)
        {
            if (string.IsNullOrEmpty(role)) return fallback;
            switch (role.Trim().ToLowerInvariant())
            {
                case "leader": return 3;
                case "admin": return 2;
                case "moderator": return 1;
                case "member": return 0;
                default: return fallback;
            }
        }

        static string RoleNameOf(int roleId)
        {
            switch (roleId)
            {
                case 3: return "Leader";
                case 2: return "Admin";
                case 1: return "Moderator";
                default: return "Member";
            }
        }

        /// <summary>把服务器 group 映射为 D4 `AllianceGroupDto`（不发明评分/奖杯/在线状态；见文件头映射口径）。id/name 缺失 ⇒ null（JsonUtility 可能把 null 物化成空对象）。</summary>
        static SocialData.AllianceGroupDto MapGroup(GroupDto d)
        {
            if (!IsRealGroup(d)) return null;
            int actorRole = RoleIdOf(d.role, -1);
            var g = new SocialData.AllianceGroupDto
            {
                Id = d.id, Name = d.name, Desc = d.desc ?? "",
                Region = string.IsNullOrEmpty(d.region) ? "Global" : d.region,
                Privacy = 0, Rating = 0, DraftRating = 0,
                BadgeId = d.badgeId ?? "", BadgeTier = d.badgeTier,
                MemberMax = ServerCapacity, Season = 0, LastActivityMs = 0,
                Members = new List<SocialData.AllianceMemberDto>(),
            };
            if (d.members != null)
            {
                for (int i = 0; i < d.members.Length; i++)
                {
                    var m = d.members[i];
                    if (m == null || string.IsNullOrEmpty(m.pid)) continue;
                    int mr = RoleIdOf(m.role, -1);
                    if (mr < 0) mr = 0;
                    var mm = new SocialData.AllianceMemberDto
                    {
                        Id = m.pid, Name = m.name ?? "", RoleId = mr, Role = RoleNameOf(mr),
                        Online = false, Status = 0,        // 服务器 group 不提供在线状态 ⇒ 未知（既有 Normalize 归为 Disconnected(1)：他人透明、自己恒绿）
                        IsPlayer = string.Equals(m.pid, _sessionPid, StringComparison.Ordinal),
                        AvatarArt = null, Rating = 0, Season = 0, DraftRating = "", RankedRating = "",
                    };
                    g.Members.Add(mm);
                }
            }
            // 当前成员角色以服务器 group.role（actor 的角色）为准；成员自身 role 作缺省。
            if (actorRole >= 0)
            {
                for (int i = 0; i < g.Members.Count; i++)
                {
                    if (!g.Members[i].IsPlayer) continue;
                    g.Members[i].RoleId = actorRole;
                    g.Members[i].Role = RoleNameOf(actorRole);
                }
            }
            return g;
        }

        static SocialData.AllianceGroupDto CloneGroup(SocialData.AllianceGroupDto s)
        {
            if (s == null) return null;
            var c = new SocialData.AllianceGroupDto
            {
                Id = s.Id, Name = s.Name, Desc = s.Desc, Region = s.Region, Privacy = s.Privacy, Rating = s.Rating,
                DraftRating = s.DraftRating, BadgeId = s.BadgeId, BadgeTier = s.BadgeTier, MemberMax = s.MemberMax,
                Season = s.Season, LastActivityMs = s.LastActivityMs, Members = new List<SocialData.AllianceMemberDto>(),
            };
            if (s.Members != null)
                for (int i = 0; i < s.Members.Count; i++)
                {
                    var m = s.Members[i]; if (m == null) continue;
                    c.Members.Add(new SocialData.AllianceMemberDto
                    {
                        Id = m.Id, Name = m.Name, Role = m.Role, RoleId = m.RoleId, Online = m.Online, Status = m.Status,
                        IsPlayer = m.IsPlayer, AvatarArt = m.AvatarArt, Rating = m.Rating, Season = m.Season,
                        DraftRating = m.DraftRating, RankedRating = m.RankedRating,
                    });
                }
            return c;
        }

        static GroupDto FindWireGroup(string groupId)
        {
            if (string.IsNullOrEmpty(groupId) || _directory == null || _directory.groups == null) return null;
            for (int i = 0; i < _directory.groups.Length; i++)
            {
                var g = _directory.groups[i];
                if (IsRealGroup(g) && string.Equals(g.id, groupId, StringComparison.Ordinal)) return g;
            }
            return null;
        }

        /// <summary>用当前 wire 快照拼出 D4 形态的叠加态（当前盟 + 客服目录 + 收到 pending 邀请 + 跟踪中的外发邀请：新服务端由 `sentInvites` 水合，旧服务端仅本会话 ack 跟踪）。</summary>
        static SocialData.AllianceStateDto BuildOverlay()
        {
            var st = new SocialData.AllianceStateDto { Schema = 1 };
            if (_state == null) return st;
            var cur = MapGroup(_state.current);
            string curId = null;
            if (cur != null) { st.Current = cur; curId = cur.Id; }
            if (_directory != null && _directory.groups != null)
            {
                for (int i = 0; i < _directory.groups.Length; i++)
                {
                    var g = MapGroup(_directory.groups[i]);
                    if (g != null) st.Catalog.Add(g);
                }
            }
            if (_state.invitations != null)
            {
                for (int i = 0; i < _state.invitations.Length; i++)
                {
                    var inv = _state.invitations[i];
                    if (!IsTerminalOrPendingInvitation(inv)) continue;
                    if (curId != null && string.Equals(inv.groupId, curId, StringComparison.Ordinal)) continue;
                    var wire = FindWireGroup(inv.groupId);
                    var mapped = MapGroup(wire);
                    var ig = mapped != null ? CloneGroup(mapped) : new SocialData.AllianceGroupDto
                    {
                        Id = inv.groupId ?? "", Name = inv.groupName ?? "", Desc = "", Region = "", Privacy = 0,
                        BadgeId = "", BadgeTier = 0, MemberMax = ServerCapacity, Season = 0, LastActivityMs = 0,
                        Members = new List<SocialData.AllianceMemberDto>(),
                    };
                    if (string.IsNullOrEmpty(ig.Name)) continue;
                    st.Invited.Add(ig);
                }
            }
            if (cur != null)
            {
                for (int i = 0; i < _sent.Count; i++)
                {
                    var s = _sent[i];
                    if (s == null || !string.Equals(s.GroupId, cur.Id, StringComparison.Ordinal)) continue;
                    st.SentInvites.Add(new SocialData.AllianceSentInviteDto { TargetId = s.TargetId ?? "", TargetName = s.TargetName ?? "" });
                }
            }
            return st;
        }

        /// <summary>把当前快照重建为叠加态并交给 SocialData 投影。内容与上次投影逐字相同 ⇒ 默认不重投影不广播（`force` 时只广播，让 UI 重画 pending 态）。</summary>
        static void RebuildOverlayAndApply(bool force)
        {
            if (!_stateLoaded || _state == null)
            {
                if (force) SocialData.AllianceCloudNotifyUi();
                return;
            }
            var st = BuildOverlay();
            string sig = null;
            try { sig = JsonUtility.ToJson(st); }
            catch (Exception) { sig = null; }
            bool same = sig != null && string.Equals(sig, _appliedSignature, StringComparison.Ordinal) && SocialData.AllianceCloudOverlayActive;
            if (same)
            {
                if (force) SocialData.AllianceCloudNotifyUi();
                return;
            }
            _appliedSignature = sig;
            _overlayApplyCount++;
            SocialData.AllianceCloudApplyOverlay(st);
        }

        static void PruneSentForCurrent()
        {
            string curId = _state != null && IsRealGroup(_state.current) ? _state.current.id : null;
            if (curId == null)
            {
                if (_sent.Count > 0) _sent.Clear();
                return;
            }
            for (int i = _sent.Count - 1; i >= 0; i--)
                if (_sent[i] == null || !string.Equals(_sent[i].GroupId, curId, StringComparison.Ordinal)) _sent.RemoveAt(i);
        }

        /// <summary>原始 JSON 顶层是否带某个键（容忍逗号/冒号旁空白；跳过字符串值里被反斜杠转义的同名文本）。用于区分「旧服务端没有 sentInvites 键」与「新服务端明确给了空数组」。</summary>
        static bool JsonHasTopLevelKey(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return false;
            string needle = "\"" + key + "\"";
            int from = 0;
            while (from < json.Length)
            {
                int idx = json.IndexOf(needle, from, StringComparison.Ordinal);
                if (idx < 0) return false;
                from = idx + needle.Length;
                if (idx > 0 && json[idx - 1] == '\\') continue;       // \"sentInvites\" 是字符串内容，不是键
                int p = from;
                while (p < json.Length && (json[p] == ' ' || json[p] == '\t' || json[p] == '\r' || json[p] == '\n')) p++;
                if (p < json.Length && json[p] == ':') return true;
            }
            return false;
        }

        static SentInvite FindSentIn(List<SentInvite> list, string invitationId)
        {
            if (list == null || string.IsNullOrEmpty(invitationId)) return null;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && string.Equals(list[i].InvitationId, invitationId, StringComparison.Ordinal)) return list[i];
            return null;
        }

        /// <summary>🆕 会话469：用 `alliance.state.sentInvites`（服务器权威 · 仅本人外发 pending）水合/对账内存映射 `_sent`。
        /// 返回 false = 旧服务端响应（原始 JSON 无 `sentInvites` 键，调用方沿用旧 PruneSentForCurrent；`_sent` 不被本函数改动）。
        /// 返回 true 时 `_sent` 重建为「当前盟 + 服务器仍列为 pending」的条目，并遵守既有 ack 口径：
        ///   · 已接受/已拒绝/已过期/已撤回/团已解散的旧映射不在列表里 ⇒ 移除（不重复显示）；
        ///   · 取消在途（`_pending.Kind==cancelInvite`）：即使服务器快照已先不含该条，也保留到 Ack/失败结算（Ack 前不乐观切回「邀请」）；
        ///   · 邀请在途（`_pending.Kind==invite`）：服务器已先落库但 Ack 尚未到时，不把这条新邀请提前点亮（Ack 后才切到「已邀请」）；
        ///   · 与当前盟无关的历史外发（已离盟/被踢者自己发出的）不跟踪（与旧 PruneSentForCurrent 同口径，且此时也无取消权限）。</summary>
        static bool ApplySentInvitesFromState(StateDto dto, string rawJson)
        {
            if (dto == null || !JsonHasTopLevelKey(rawJson, "sentInvites")) return false;
            var fresh = new List<SentInvite>();
            string curId = IsRealGroup(dto.current) ? dto.current.id : null;
            long serverNow = dto.serverTime;
            string cancelInFlight = _pending != null && _pending.Kind == KindCancelInvite ? (_pending.InvitationId ?? "") : "";
            bool inviteInFlight = _pending != null && _pending.Kind == KindInvite;
            string inviteGroup = inviteInFlight ? (_pending.GroupId ?? "") : "";
            string inviteTarget = inviteInFlight ? (_pending.TargetPid ?? "") : "";
            if (curId != null && dto.sentInvites != null)
            {
                for (int i = 0; i < dto.sentInvites.Length; i++)
                {
                    var s = dto.sentInvites[i];
                    if (s == null) continue;
                    string id = !string.IsNullOrEmpty(s.invitationId) ? s.invitationId : s.id;
                    if (string.IsNullOrEmpty(id)) continue;
                    string state = (s.state ?? "").Trim().ToLowerInvariant();
                    if (state.Length > 0 && state != "pending") continue;                 // 非 pending 一律不显示（服务器已过滤，这里再兜一层）
                    if (s.expiresAtMs > 0 && serverNow > 0 && s.expiresAtMs <= serverNow) continue;   // 已过期（按响应 serverTime）
                    string gid = !string.IsNullOrEmpty(s.groupId) ? s.groupId : curId;
                    if (!string.Equals(gid, curId, StringComparison.Ordinal)) continue;     // 只跟踪当前盟
                    if (FindSentIn(fresh, id) != null) continue;                            // 去重
                    if (inviteInFlight && FindSentByInvitationId(id) == null
                        && string.Equals(gid, inviteGroup, StringComparison.Ordinal)
                        && string.Equals(s.targetPid ?? "", inviteTarget ?? "", StringComparison.Ordinal))
                        continue;                                                           // 本次邀请 Ack 前不提前点亮（Ack 处理里写入并随后对账）
                    fresh.Add(new SentInvite
                    {
                        InvitationId = id, GroupId = gid, TargetId = s.targetPid ?? "", TargetName = s.targetName ?? "",
                        CreatedAtMs = s.createdAtMs, ExpiresAtMs = s.expiresAtMs,
                    });
                }
            }
            if (!string.IsNullOrEmpty(cancelInFlight) && curId != null && FindSentIn(fresh, cancelInFlight) == null)
            {
                var held = FindSentByInvitationId(cancelInFlight);
                if (held != null && string.Equals(held.GroupId ?? "", curId, StringComparison.Ordinal)) fresh.Add(held);
            }
            _sent.Clear();
            _sent.AddRange(fresh);
            return true;
        }

        // ============================================================ 写命令：公共部件

        static SocialData.AllianceOpResult Fail(string msg) { return SocialData.AllianceOpResult.Fail(msg); }

        static string NewOpId()
        {
            return "wfally-" + Guid.NewGuid().ToString("N");
        }

        /// <summary>云写命令的前置闸：在线 + 已有服务器快照（叠加态生效） + 没有在途写命令。</summary>
        static bool EnsureReady(out SocialData.AllianceOpResult failure)
        {
            failure = default(SocialData.AllianceOpResult);
            if (!CloudOnlineNow) { failure = Fail("自有云不在线。"); return false; }
            if (_pending != null) { failure = Fail(MsgBusy); return false; }
            if (!_stateLoaded || _state == null || !SocialData.AllianceCloudOverlayActive) { failure = Fail(MsgNotReady); return false; }
            return true;
        }

        /// <summary>发出写命令：置 Pending（⛔ 不置 Ok）→ `SocialCloudRuntime.Post` → 广播让 UI 进「等待确认」态。
        /// 若假传输同步收口，则如实按回包结果返回 Success / Fail（真实 HTTP 一定异步 ⇒ 返回 `Waiting(opId)`）。</summary>
        static SocialData.AllianceOpResult StartOp(PendingOp op, string body)
        {
            _pending = op;
            _dispatchCount++;
            Debug.Log(LogPrefix + "dispatch " + op.WireOp + " kind=" + op.Kind + " opId=" + op.OpId + " group=" + (op.GroupId ?? "") + " target=" + (op.TargetPid ?? "") + " (awaiting ack)");
            try
            {
                SocialCloudRuntime.Post(op.WireOp, body, delegate(SocialCloudResult r) { OnOpResult(op, r); });
            }
            catch (Exception e)
            {
                if (ReferenceEquals(_pending, op))
                {
                    _pending = null;
                    _lastOpSucceeded = false;
                    _unconfirmedCount++;
                    _settlementSerial++;
                    _lastSettlementKind = op.Kind;
                    _lastError = SocialCloudCodes.InternalError;
                    _lastErrorMessage = MsgOnlineUnconfirmed;
                    Debug.LogWarning(LogPrefix + "dispatch threw " + e.GetType().Name + " opId=" + op.OpId + " ⇒ 结果未确认");
                    if (SocialData.AllianceCloudOverlayActive) SocialData.AllianceCloudNotifyUi();
                    ToastError(MsgOnlineUnconfirmed);
                    return Fail(MsgOnlineUnconfirmed);
                }
                return _lastOpSucceeded ? SocialData.AllianceOpResult.Success : Fail(string.IsNullOrEmpty(_lastErrorMessage) ? "操作失败。" : _lastErrorMessage);
            }
            if (!ReferenceEquals(_pending, op))
                return _lastOpSucceeded ? SocialData.AllianceOpResult.Success : Fail(string.IsNullOrEmpty(_lastErrorMessage) ? "操作失败。" : _lastErrorMessage);
            SocialData.AllianceCloudNotifyUi();      // 让既有 UI 重画「等待确认 / 禁用」态（不改数据）
            return SocialData.AllianceOpResult.Waiting(op.OpId);
        }

        static void OnOpResult(PendingOp op, SocialCloudResult r)
        {
            if (op == null) return;
            if (!ReferenceEquals(op, _pending) || _pending == null || !string.Equals(op.OpId, _pending.OpId, StringComparison.Ordinal)) return;   // 旧会话/已被清理 ⇒ 忽略

            if (r == null)
            {
                SettleUnconfirmed(op, SocialCloudCodes.Network, MsgOnlineUnconfirmed);
                return;
            }
            if (r.Success)
            {
                OnOpAck(op, r.ResponseJson);
                return;
            }

            string code = r.Code ?? "";
            int http = r.HttpStatus;
            bool ambiguous = code == SocialCloudCodes.Timeout || code == SocialCloudCodes.Network || code == SocialCloudCodes.ServerError
                             || code == SocialCloudCodes.MalformedResponse || code == SocialCloudCodes.InternalError || code == SocialCloudCodes.Cancelled;
            if (ambiguous)
            {
                // 传输超时/断网/5xx/畸形/被取消：⛔ 不当作成功、也不当作明确拒绝 —— 结果未知。
                bool stillOnline = CloudOnlineNow;
                SettleUnconfirmed(op, code, stillOnline ? MsgOnlineUnconfirmed : MsgOfflineUnconfirmed);
                if (!stillOnline) OnWentOffline(code);
                return;
            }

            if (http == 401 || code == SocialCloudCodes.Unauthorized)
            {
                // 令牌失效：服务器拒绝，未执行；运行时已回 OfflineGuest ⇒ 立刻撤叠加回离线投影。
                _pending = null;
                _lastOpSucceeded = false;
                _ackErrCount++;
                _settlementSerial++;
                _lastSettlementKind = op.Kind;
                _lastError = code.Length > 0 ? code : SocialCloudCodes.Unauthorized;
                _lastErrorMessage = MsgUnauthorized;
                Debug.LogWarning(LogPrefix + op.Kind + " rejected: unauthorized http=" + http + " opId=" + op.OpId + " ⇒ 回离线视图");
                ToastError(MsgUnauthorized);
                OnWentOffline(_lastError);
                return;
            }

            // 明确拒绝：4xx（401 已排除）或 2xx ok:false（语义错误码）或本地「未发出」拒绝（busy / degraded_offline / not_authenticated / disabled / invalid_argument …）
            string msg = HumanError(code, r.Error, op.Kind);
            _pending = null;
            _lastOpSucceeded = false;
            _ackErrCount++;
            _settlementSerial++;
            _lastSettlementKind = op.Kind;
            _lastError = code;
            _lastErrorMessage = msg;
            Debug.LogWarning(LogPrefix + op.Kind + " rejected code=" + code + " http=" + http + " opId=" + op.OpId + " msg=" + msg);
            // 局部对账：取消邀请遇到过期/已终态 ⇒ 丢掉本地跟踪；接受/拒绝遇到过期/终态/不存在 ⇒ 先从本地快照摘掉该邀请（随后仍以 state 为准）。
            if (op.Kind == KindCancelInvite && (code == "invite_expired" || code == "invite_not_pending" || code == "invitation_not_found"))
                RemoveSentByInvitationId(op.InvitationId);
            if ((op.Kind == KindAcceptInvite || op.Kind == KindRejectInvite) && (code == "invite_expired" || code == "invite_not_pending" || code == "invitation_not_found"))
                RemoveIncomingFromSnapshot(op.InvitationId);
            if (CloudOnlineNow)
            {
                RebuildOverlayAndApply(true);       // 清 Pending 后必须广播（内容未变也广播）让按钮恢复
                ToastError(msg);
                ForceRefresh(true, true);            // 服务器是唯一真相：立刻重新对账（例如 already_in_alliance / rev 冲突会纠正陈旧快照）
            }
            else
            {
                OnWentOffline(code);                 // 运行时已离线（degraded_offline / disabled / not_authenticated…）
                ToastError(msg);
            }
        }

        static void SettleUnconfirmed(PendingOp op, string code, string msg)
        {
            _pending = null;
            _lastOpSucceeded = false;
            _unconfirmedCount++;
            _settlementSerial++;
            _lastSettlementKind = op.Kind;
            _lastError = code ?? "";
            _lastErrorMessage = msg ?? "";
            Debug.LogWarning(LogPrefix + op.Kind + " outcome UNCONFIRMED code=" + code + " opId=" + op.OpId + " ⇒ 不当作成功；待重新拉取 alliance.state 对账");
            ToastError(msg);
            if (CloudOnlineNow)
            {
                RebuildOverlayAndApply(true);
                ForceRefresh(true, false);
            }
        }

        static void OnOpAck(PendingOp op, string json)
        {
            bool patched = ApplyAckToSnapshot(op, json);
            _pending = null;
            _lastOpSucceeded = true;
            _ackOkCount++;
            _settlementSerial++;
            _lastSettlementKind = op.Kind;
            _lastError = "";
            _lastErrorMessage = "";
            if (op.Kind == KindCreate)
            {
                // 原版建盟成功回调扣 createAlliancePrice；离线默认占位价 = 0，不碰钱包。这里与离线成功后同口径落账。
                try
                {
                    string feeErr;
                    if (!AllianceCreationPrice.TryCharge(out feeErr))
                        Debug.LogWarning(LogPrefix + "create ack ok 但本地建盟费用扣款失败：" + (feeErr ?? "") + "（服务器联盟已创建，不因此回滚）");
                }
                catch (Exception e) { Debug.LogWarning(LogPrefix + "create fee charge threw " + e.GetType().Name); }
            }
            Debug.Log(LogPrefix + "ack ok kind=" + op.Kind + " opId=" + op.OpId + " patched=" + patched + " rev=" + (_state != null ? _state.rev : 0) + " ⇒ 清 Pending 并刷新 state/list");
            RebuildOverlayAndApply(true);           // 回包已确认为成功 ⇒ 投影新快照 + 广播（内容相同也广播以清 pending 禁用态）
            ForceRefresh(true, true);
        }

        /// <summary>把服务器 ok:true 回包里的 group / invitation 补进 wire 快照（只在确认后调用）。返回是否取到了可用的回包对象。</summary>
        static bool ApplyAckToSnapshot(PendingOp op, string json)
        {
            if (_state == null) _state = new StateDto { ok = true };
            _stateLoaded = true;
            switch (op.Kind)
            {
                case KindCreate:
                {
                    var a = Parse<GroupAckDto>(json);
                    var g = a != null ? a.group : null;
                    if (!IsRealGroup(g)) { Debug.LogWarning(LogPrefix + "create ack missing group; relying on refetch"); return false; }
                    _state.current = g;
                    if (a.rev > _state.rev) _state.rev = a.rev;
                    if (a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    _sent.Clear();
                    return true;
                }
                case KindJoin:
                {
                    var a = Parse<GroupAckDto>(json);
                    var g = a != null ? a.group : null;
                    if (!IsRealGroup(g)) { Debug.LogWarning(LogPrefix + "join ack missing group; relying on refetch"); return false; }
                    _state.current = g;
                    if (a.rev > _state.rev) _state.rev = a.rev;
                    if (a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    RemoveIncomingForGroup(g.id);
                    _sent.Clear();
                    return true;
                }
                case KindAcceptInvite:
                {
                    var a = Parse<AcceptAckDto>(json);
                    var g = a != null ? a.group : null;
                    string invId = a != null && a.invitation != null && !string.IsNullOrEmpty(a.invitation.id) ? a.invitation.id : op.InvitationId;
                    if (a != null && a.rev > _state.rev) _state.rev = a.rev;
                    if (a != null && a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    if (!IsRealGroup(g)) { Debug.LogWarning(LogPrefix + "acceptInvite ack missing group; relying on refetch"); return false; }
                    RemoveIncomingFromSnapshot(invId);
                    _state.current = g;
                    _sent.Clear();
                    return true;
                }
                case KindRejectInvite:
                {
                    var a = Parse<InviteAckDto>(json);
                    if (a != null && a.rev > _state.rev) _state.rev = a.rev;
                    if (a != null && a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    RemoveIncomingFromSnapshot(op.InvitationId);
                    return true;
                }
                case KindInvite:
                {
                    var a = Parse<InviteAckDto>(json);
                    var inv = a != null ? a.invitation : null;
                    if (inv == null || string.IsNullOrEmpty(inv.id)) { Debug.LogWarning(LogPrefix + "invite ack missing invitation; relying on refetch"); return false; }
                    if (a.rev > _state.rev) _state.rev = a.rev;
                    if (a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    string gid = !string.IsNullOrEmpty(inv.groupId) ? inv.groupId : (!string.IsNullOrEmpty(op.GroupId) ? op.GroupId : CurrentGroupId);
                    var entry = FindSentByInvitationId(inv.id);
                    if (entry == null)
                    {
                        entry = new SentInvite { InvitationId = inv.id };
                        _sent.Add(entry);
                    }
                    entry.GroupId = gid;
                    entry.TargetId = !string.IsNullOrEmpty(inv.targetPid) ? inv.targetPid : (op.TargetPid ?? "");
                    entry.TargetName = !string.IsNullOrEmpty(inv.targetName) ? inv.targetName : (op.TargetName ?? "");
                    entry.CreatedAtMs = inv.createdAtMs;
                    entry.ExpiresAtMs = inv.expiresAtMs;
                    string st = (inv.state ?? "").Trim().ToLowerInvariant();
                    if (st.Length > 0 && st != "pending")
                    {
                        // 幂等回放时服务器会把邀请刷新为当前状态（如已接受/已过期/已取消）⇒ 不再是待处理，不进 SentInvites。
                        _sent.Remove(entry);
                        Debug.Log(LogPrefix + "invite ack replay state=" + st + " ⇒ 不记入待处理外发邀请");
                    }
                    return true;
                }
                case KindCancelInvite:
                {
                    var a = Parse<InviteAckDto>(json);
                    if (a != null && a.rev > _state.rev) _state.rev = a.rev;
                    if (a != null && a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    string invId = a != null && a.invitation != null && !string.IsNullOrEmpty(a.invitation.id) ? a.invitation.id : op.InvitationId;
                    RemoveSentByInvitationId(invId);
                    if (!string.Equals(invId, op.InvitationId, StringComparison.Ordinal) && !string.IsNullOrEmpty(op.InvitationId)) RemoveSentByInvitationId(op.InvitationId);
                    return true;
                }
                case KindLeave:
                {
                    var a = Parse<LeaveAckDto>(json);
                    if (a != null && a.rev > _state.rev) _state.rev = a.rev;
                    if (a != null && a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    _state.current = null;
                    _sent.Clear();
                    return true;
                }
                case KindPromote:
                case KindDemote:
                case KindTransfer:
                case KindKick:
                case KindUpdateInfo:
                case KindSetBadge:
                {
                    var a = Parse<OpAckDto>(json);
                    var g = a != null ? a.group : null;
                    if (a != null && a.rev > _state.rev) _state.rev = a.rev;
                    if (a != null && a.rev > _lastAppliedRev) _lastAppliedRev = a.rev;
                    if (!IsRealGroup(g)) { Debug.LogWarning(LogPrefix + op.Kind + " ack missing group; relying on refetch"); return false; }
                    _state.current = g;
                    return true;
                }
                default:
                    return false;
            }
        }

        static SentInvite FindSentByInvitationId(string invitationId)
        {
            if (string.IsNullOrEmpty(invitationId)) return null;
            for (int i = 0; i < _sent.Count; i++)
                if (_sent[i] != null && string.Equals(_sent[i].InvitationId, invitationId, StringComparison.Ordinal)) return _sent[i];
            return null;
        }

        static void RemoveSentByInvitationId(string invitationId)
        {
            if (string.IsNullOrEmpty(invitationId)) return;
            for (int i = _sent.Count - 1; i >= 0; i--)
                if (_sent[i] == null || string.Equals(_sent[i].InvitationId, invitationId, StringComparison.Ordinal)) _sent.RemoveAt(i);
        }

        static void RemoveIncomingFromSnapshot(string invitationId)
        {
            if (_state == null || _state.invitations == null || string.IsNullOrEmpty(invitationId)) return;
            var keep = new List<InvitationDto>();
            for (int i = 0; i < _state.invitations.Length; i++)
            {
                var inv = _state.invitations[i];
                if (inv == null) continue;
                if (string.Equals(inv.id, invitationId, StringComparison.Ordinal)) continue;
                keep.Add(inv);
            }
            _state.invitations = keep.ToArray();
        }

        static void RemoveIncomingForGroup(string groupId)
        {
            if (_state == null || _state.invitations == null || string.IsNullOrEmpty(groupId)) return;
            var keep = new List<InvitationDto>();
            for (int i = 0; i < _state.invitations.Length; i++)
            {
                var inv = _state.invitations[i];
                if (inv == null) continue;
                if (string.Equals(inv.groupId, groupId, StringComparison.Ordinal)) continue;
                keep.Add(inv);
            }
            _state.invitations = keep.ToArray();
        }

        // ============================================================ 错误码 → 可读中文（🔶 自拟文案；服务端 code 原样保留在日志/LastError）

        static string HumanError(string code, string serverError, string kind)
        {
            switch (code ?? "")
            {
                case "forbidden": return "没有权限执行该操作（需要更高的联盟角色）。";
                case "not_invitee": return "只有被邀请人本人可以处理这条邀请。";
                case "not_in_alliance": return kind == KindLeave ? "你不在任何联盟中。" : "你当前不在任何联盟中。";
                case "invitation_not_found": return "该联盟邀请不存在或已失效。";
                case "invite_expired": return "该联盟邀请已过期。";
                case "invite_not_pending": return "该邀请已被处理（可能已接受、拒绝或撤回）。";
                case "already_in_alliance": return "你已在一个联盟中（如需加入其他联盟请先退出当前联盟）。";
                case "name_taken": return "已存在同名的联盟。";
                case "bad_name": return "联盟名称需为 3–24 个可打印字符。";
                case "bad_desc": return "联盟描述不合法或过长。";
                case "bad_region": return "语言/地区不合法。";
                case "bad_badge_id": return "联盟徽章标识不合法。";
                case "bad_badge_tier": return "联盟徽章档位不合法。";
                case "group_full": return "该联盟已满员（20 人）。";
                case "group_not_found": return "该联盟不存在或已解散。";
                case "already_member": return "该玩家已经在本联盟中。";
                case "target_in_other_alliance": return "该玩家已经在其他联盟中。";
                case "unknown_player": return "找不到该玩家（对方可能没有自有云账号）。";
                case "cannot_invite_self": return "不能邀请自己。";
                case "invalid_target": return "不能对自己执行此操作。";
                case "target_not_member": return "该成员已不在本联盟中。";
                case "invalid_role_change": return "对方的当前角色无法执行该变更。";
                case "bad_action": return "服务器不支持该联盟操作。";
                case "bad_action_fields": return "联盟操作字段不合法。";
                case "no_changes": return "没有提供任何修改内容。";
                case "bad_pid": return "目标玩家标识不合法。";
                case "bad_invitation_id": return "邀请标识不合法。";
                case "bad_group_id": return "联盟标识不合法。";
                case "bad_op_id": case "op_id_required": return "请求标识不合法。";
                case "idempotency_conflict": return "操作标识冲突，请重试。";
                case "rev_conflict": case "bad_expected_rev": return "联盟状态已变化，请刷新后重试。";
                case "bad_query": return "搜索条件不合法。";
                case "bad_request": return "请求格式不正确。";
                case "rate_limited": return "操作过于频繁，请稍后再试。";
                case "account_pending": return "账号正在等待管理员审批，尚不能使用联盟功能。";
                case "account_rejected": case "account_deleted": case "account_inactive": return "账号当前不可用。";
                case "busy": return "正在认证中，请稍候再试。";
                case "timeout": return "连接自有云超时。";
                case "network": return "无法连接自有云。";
                case "malformed_response": return "自有云回包异常。";
                case "server_error": return "自有云服务器暂时不可用。";
                case "degraded_offline": case "disabled": return "自有云连接不可用，操作未发送。";
                case "not_authenticated": return "尚未登录自有云，操作未发送。";
                case "invalid_argument": case "reserved_op": case "not_installed": return "自有云请求不可用，操作未发送。";
                default:
                    if (!string.IsNullOrEmpty(serverError)) return "操作失败：" + serverError + "（" + code + "）";
                    return "操作失败（" + (string.IsNullOrEmpty(code) ? "unknown" : code) + "）。";
            }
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

        static T Parse<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<T>(json); } catch (Exception) { return null; }
        }

        // ============================================================ 快照查找小工具（与 SocialData 离线口径一致：id 优先，其次名字精确→忽略大小写）

        static bool SameKey(SocialData.AllianceGroupDto g, string key)
        {
            if (g == null || string.IsNullOrEmpty(key)) return false;
            if (!string.IsNullOrEmpty(g.Id) && string.Equals(g.Id, key, StringComparison.Ordinal)) return true;
            if (!string.IsNullOrEmpty(g.Name))
            {
                if (string.Equals(g.Name, key, StringComparison.Ordinal)) return true;
                if (string.Equals(g.Name, key, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        static SocialData.AllianceGroupDto FindGroupIn(List<SocialData.AllianceGroupDto> list, string key)
        {
            if (list == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < list.Count; i++) if (SameKey(list[i], key)) return list[i];
            return null;
        }

        static SocialData.AllianceMemberDto FindSelf(SocialData.AllianceGroupDto g)
        {
            if (g == null || g.Members == null) return null;
            for (int i = 0; i < g.Members.Count; i++) if (g.Members[i] != null && g.Members[i].IsPlayer) return g.Members[i];
            return null;
        }

        static SocialData.AllianceMemberDto FindMember(SocialData.AllianceGroupDto g, string key)
        {
            if (g == null || string.IsNullOrEmpty(key) || g.Members == null) return null;
            for (int i = 0; i < g.Members.Count; i++)
                if (g.Members[i] != null && !string.IsNullOrEmpty(g.Members[i].Id) && string.Equals(g.Members[i].Id, key, StringComparison.Ordinal)) return g.Members[i];
            for (int i = 0; i < g.Members.Count; i++)
                if (g.Members[i] != null && string.Equals(g.Members[i].Name, key, StringComparison.Ordinal)) return g.Members[i];
            return null;
        }

        static bool NameExistsIn(SocialData.AllianceStateDto st, string nm)
        {
            if (st == null || string.IsNullOrEmpty(nm)) return false;
            if (st.Current != null && string.Equals((st.Current.Name ?? "").Trim(), nm, StringComparison.OrdinalIgnoreCase)) return true;
            return ListHasName(st.Catalog, nm) || ListHasName(st.Invited, nm);
        }

        static bool ListHasName(List<SocialData.AllianceGroupDto> list, string nm)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && string.Equals((list[i].Name ?? "").Trim(), nm, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>是否是可交给自有云的真实 pid 候选（与既有 `SocialCloudDuelBridge.IsResolvableCloudPid` 同口径 + 排除 `local-player` / `seed-` / `legacy-`）。
        /// ⚠️ 只是形状判据：云游客 pid 形如 `OFFLINE##########`（大写、无连字符）—— 合法；本地合成样例 `offline-sample-*` / `offline-local-*` / `wf-seed-*` 等被排除。
        /// 最终存在性由服务端校验（邀请 404 unknown_player → 可读错误）。</summary>
        public static bool IsCloudPlayerPid(string pid)
        {
            if (string.IsNullOrEmpty(pid)) return false;
            string s;
            try { s = pid.Trim(); } catch (Exception) { return false; }
            if (s.Length == 0 || s.Length > 64) return false;
            for (int i = 0; i < s.Length; i++) if (char.IsControl(s[i])) return false;
            string low = s.ToLowerInvariant();
            if (low.StartsWith("offline-", StringComparison.Ordinal)) return false;
            if (low.StartsWith("offline_", StringComparison.Ordinal)) return false;
            if (low.StartsWith("wf-seed", StringComparison.Ordinal)) return false;
            if (low.StartsWith("wf-demo", StringComparison.Ordinal)) return false;
            if (low.StartsWith("wf-sample", StringComparison.Ordinal)) return false;
            if (low.StartsWith("seed-", StringComparison.Ordinal)) return false;
            if (low.StartsWith("legacy-", StringComparison.Ordinal)) return false;
            if (low == "local-player") return false;
            return true;
        }

        static string InviteEligibilityMessage(string why)
        {
            switch (why)
            {
                case "viewer_not_in_alliance": return "你不在任何联盟中，不能邀请玩家。";
                case "viewer_member_missing": return "当前联盟里找不到你自己的成员记录。";
                case "viewer_role_below_moderator": return "只有版主、管理员或领袖可以邀请玩家。";
                case "target_is_self": return "不能邀请自己。";
                case "target_is_member": return "该玩家已经在本联盟中。";
                case "alliance_full": return "联盟已满员，无法继续邀请。";
                case "target_unknown": return "找不到要邀请的玩家。";
                case "target_not_cloud_pid": return "该玩家没有自有云账号标识（离线模拟玩家），无法通过自有云发送邀请。";
                default: return "暂时无法邀请该玩家。";
            }
        }

        /// <summary>找一条收到的 pending 邀请：key 可 = 邀请 id / groupId / 群名（UI 列表行按群名 `m.Name` 调进来）。</summary>
        static InvitationDto ResolveIncomingInvitation(string key)
        {
            if (_state == null || _state.invitations == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < _state.invitations.Length; i++)
            {
                var inv = _state.invitations[i];
                if (!IsTerminalOrPendingInvitation(inv)) continue;
                if (string.Equals(inv.id, key, StringComparison.Ordinal)) return inv;
            }
            for (int i = 0; i < _state.invitations.Length; i++)
            {
                var inv = _state.invitations[i];
                if (!IsTerminalOrPendingInvitation(inv)) continue;
                if (!string.IsNullOrEmpty(inv.groupId) && string.Equals(inv.groupId, key, StringComparison.Ordinal)) return inv;
            }
            for (int i = 0; i < _state.invitations.Length; i++)
            {
                var inv = _state.invitations[i];
                if (!IsTerminalOrPendingInvitation(inv)) continue;
                if (!string.IsNullOrEmpty(inv.groupName) && string.Equals(inv.groupName, key, StringComparison.Ordinal)) return inv;
            }
            for (int i = 0; i < _state.invitations.Length; i++)
            {
                var inv = _state.invitations[i];
                if (!IsTerminalOrPendingInvitation(inv)) continue;
                if (!string.IsNullOrEmpty(inv.groupName) && string.Equals(inv.groupName, key, StringComparison.OrdinalIgnoreCase)) return inv;
            }
            return null;
        }

        // ============================================================ 写命令实现（由 SocialData.Alliance* 在 CloudOnlineNow 时转入；⛔ 不在此造假成功）

        public static SocialData.AllianceOpResult CloudAcceptInvitation(string nameOrId)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            if (st.Current != null) return Fail("你已在一个联盟中。");
            var inv = ResolveIncomingInvitation(nameOrId);
            if (inv == null) return Fail("该联盟邀请不存在或已被撤回。");
            var snap = FindGroupIn(st.Invited, inv.groupId ?? "") ?? FindGroupIn(st.Invited, inv.groupName ?? "");
            if (snap != null)
            {
                int cnt = snap.Members != null ? snap.Members.Count : 0;
                int max = snap.MemberMax > 0 ? snap.MemberMax : ServerCapacity;
                if (cnt >= max) return Fail("该联盟已满员，暂时无法加入。");
            }
            var op = new PendingOp { OpId = NewOpId(), Kind = KindAcceptInvite, WireOp = SocialCloudOps.AllianceAcceptInvite, InvitationId = inv.id, GroupId = inv.groupId ?? "" };
            string body = JsonUtility.ToJson(new InviteDecisionBody { opId = op.OpId, invitationId = inv.id });
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudRejectInvitation(string nameOrId)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            var inv = ResolveIncomingInvitation(nameOrId);
            if (inv == null) return Fail("该联盟邀请不存在或已被撤回。");
            var op = new PendingOp { OpId = NewOpId(), Kind = KindRejectInvite, WireOp = SocialCloudOps.AllianceRejectInvite, InvitationId = inv.id, GroupId = inv.groupId ?? "" };
            string body = JsonUtility.ToJson(new InviteDecisionBody { opId = op.OpId, invitationId = inv.id });
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudJoinOpen(string nameOrId)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            if (st.Current != null) return Fail("你已在一个联盟中。");
            if (_directory == null) return Fail(MsgNotReady);       // 目录（alliance.list）还没到 ⇒ 不能把「目录为空」误报成该联盟不存在
            var g = FindGroupIn(st.Catalog, nameOrId);
            if (g == null) return Fail("该联盟不存在或已解散。");
            if (g.Privacy != 0) return Fail("该联盟不开放加入。");
            int max = g.MemberMax > 0 ? g.MemberMax : ServerCapacity;
            if (g.Members != null && g.Members.Count >= max) return Fail("该联盟已满员，暂时无法加入。");
            if (string.IsNullOrEmpty(g.Id)) return Fail("该联盟不存在或已解散。");
            var op = new PendingOp { OpId = NewOpId(), Kind = KindJoin, WireOp = SocialCloudOps.AllianceJoin, GroupId = g.Id, TargetName = g.Name };
            string body = JsonUtility.ToJson(new JoinBody { opId = op.OpId, groupId = g.Id });
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudCreateGroup(string name, string desc, string language, int privacy)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            string nm = (name ?? "").Trim();
            string ds = (desc ?? "").Trim();
            if (nm.Length == 0) return Fail("请输入联盟名称。");
            if (nm.Length < ServerNameMinLength || nm.Length > ServerNameMaxLength)
                return Fail("联盟名称需为 " + ServerNameMinLength + "–" + ServerNameMaxLength + " 个字符（自有云限制）。");
            if (ds.Length > SocialData.AllianceDescMaxLength) return Fail("联盟描述不能超过 " + SocialData.AllianceDescMaxLength + " 个字符。");
            if (privacy != 0 && privacy != 1) return Fail("请选择隐私设置。");
            if (privacy == 1) return Fail("自有云联盟当前均为开放加入，暂不支持创建私密联盟。");
            if (string.IsNullOrEmpty(language)) language = SocialData.GroupLanguages[0];
            if (Array.IndexOf(SocialData.GroupLanguages, language) < 0) return Fail("请选择语言。");
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            if (st.Current != null) return Fail("你已在一个联盟中。");
            if (NameExistsIn(st, nm)) return Fail("已存在同名的联盟：" + nm);
            if (!AllianceCreationPrice.HasEnoughCurrency())
                return Fail("货币不足，无法支付建盟费用（需要 " + AllianceCreationPrice.Amount + "，现有 " + AllianceCreationPrice.OwnedCountForFee() + "）。");
            var op = new PendingOp { OpId = NewOpId(), Kind = KindCreate, WireOp = SocialCloudOps.AllianceCreate, Name = nm, Desc = ds, Region = language, GroupId = "" };
            string body = JsonUtility.ToJson(new CreateBody { opId = op.OpId, name = nm, desc = ds, region = language, badgeId = "", badgeTier = 0 });
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudLeave()
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            if (st.Current == null) return Fail("你不在任何联盟中。");
            var op = new PendingOp { OpId = NewOpId(), Kind = KindLeave, WireOp = SocialCloudOps.AllianceLeave, GroupId = st.Current.Id };
            string body = JsonUtility.ToJson(new LeaveBody { opId = op.OpId });
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudInvitePlayer(string targetId, string targetName)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            string why = SocialData.AllianceInviteEligibility(targetId, targetName);
            if (!string.IsNullOrEmpty(why)) return Fail(InviteEligibilityMessage(why));
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null || st.Current == null) return Fail("你不在任何联盟中，不能邀请玩家。");
            if (SocialData.AllianceHasInvitedPlayer(targetId, targetName)) return Fail("已经向该玩家发出过邀请。");
            string pid = (targetId ?? "").Trim();
            var op = new PendingOp
            {
                OpId = NewOpId(), Kind = KindInvite, WireOp = SocialCloudOps.AllianceInvite,
                GroupId = st.Current.Id, TargetPid = pid, TargetName = (targetName ?? "").Trim(),
            };
            string body = JsonUtility.ToJson(new InviteBody { opId = op.OpId, groupId = st.Current.Id, targetPid = pid });
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudCancelInvitation(string targetId, string targetName)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            if (st.Current == null) return Fail("你不在任何联盟中。");
            var self = FindSelf(st.Current);
            if (self == null) return Fail("当前联盟里找不到你自己的成员记录。");
            if (self.RoleId < 1) return Fail("只有版主、管理员或领袖可以取消邀请。");
            SentInvite hit = null;
            if (!string.IsNullOrEmpty(targetId))
            {
                for (int i = 0; i < _sent.Count; i++)
                    if (_sent[i] != null && string.Equals(_sent[i].TargetId, targetId, StringComparison.Ordinal)) { hit = _sent[i]; break; }
            }
            else if (!string.IsNullOrEmpty(targetName))
            {
                string want = targetName.Trim();
                for (int i = 0; i < _sent.Count; i++)
                    if (_sent[i] != null && string.Equals((_sent[i].TargetName ?? "").Trim(), want, StringComparison.OrdinalIgnoreCase)) { hit = _sent[i]; break; }
            }
            if (hit == null || string.IsNullOrEmpty(hit.InvitationId))
            {
                Debug.LogWarning(LogPrefix + "cancelInvite：未跟踪到该目标的待处理外发邀请（可能已接受/已拒绝/已过期/已被撤回；新服务端按 alliance.state.sentInvites 对账，旧服务端仅在内存跟踪本会话发出的邀请）");
                return Fail("没有找到可以取消的邀请。");
            }
            var op = new PendingOp { OpId = NewOpId(), Kind = KindCancelInvite, WireOp = SocialCloudOps.AllianceCancelInvite, InvitationId = hit.InvitationId, GroupId = hit.GroupId ?? st.Current.Id, TargetPid = hit.TargetId, TargetName = hit.TargetName };
            string body = JsonUtility.ToJson(new InviteDecisionBody { opId = op.OpId, invitationId = hit.InvitationId });
            return StartOp(op, body);
        }

        static SocialData.AllianceOpResult StartMemberOp(string kind, string wireAction, string targetKey)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            var g = st.Current;
            if (g == null) return Fail("你不在任何联盟中。");
            var self = FindSelf(g);
            if (self == null) return Fail("当前联盟里找不到你自己的成员记录。");
            var tgt = FindMember(g, targetKey);
            if (tgt == null) return Fail("找不到该成员。");
            bool selfTarget = ReferenceEquals(tgt, self) || tgt.IsPlayer || (!string.IsNullOrEmpty(self.Id) && string.Equals(tgt.Id, self.Id, StringComparison.Ordinal));
            string action = wireAction;
            switch (kind)
            {
                case KindPromote:
                    if (selfTarget) return Fail("不能对自己执行此操作。");
                    if (!(self.RoleId > tgt.RoleId)) return Fail("你的角色不足以管理该成员。");
                    if (tgt.RoleId >= 3) return Fail("对方已经是领袖。");
                    // 离线 `AllianceChangeRoleCore(true)` 对 Admin 目标的语义 = 转交领导权；服务器要求走 transfer（promote Admin 会被 403）。
                    if (self.RoleId == 3 && tgt.RoleId == 2) action = "transfer";
                    break;
                case KindDemote:
                    if (selfTarget) return Fail("不能对自己执行此操作。");
                    if (!(self.RoleId > tgt.RoleId)) return Fail("你的角色不足以管理该成员。");
                    if (tgt.RoleId <= 0) return Fail("对方已是最低角色，无法降级。");
                    break;
                case KindTransfer:
                    if (selfTarget) return Fail("不能把领导权转交给自己。");
                    if (self.RoleId != 3) return Fail("只有领袖可以转交领导权。");
                    if (tgt.RoleId >= 3) return Fail("对方已经是领袖。");
                    break;
                case KindKick:
                    if (selfTarget) return Fail("不能踢出自己。");
                    if (!(self.RoleId > tgt.RoleId)) return Fail("你的角色不足以管理该成员。");
                    break;
                default:
                    return Fail("服务器不支持该联盟操作。");
            }
            if (string.IsNullOrEmpty(tgt.Id)) return Fail("找不到该成员。");
            var op = new PendingOp { OpId = NewOpId(), Kind = kind, WireOp = SocialCloudOps.AllianceOp, GroupId = g.Id, TargetPid = tgt.Id, TargetName = tgt.Name ?? "", TargetKey = targetKey };
            string body = JsonUtility.ToJson(new MemberOpBody { opId = op.OpId, action = action, groupId = g.Id, targetPid = tgt.Id });
            Debug.Log(LogPrefix + kind + " target=" + tgt.Id + " role=" + tgt.RoleId + " selfRole=" + self.RoleId + " ⇒ wire action=" + action);
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudPromote(string targetKey) { return StartMemberOp(KindPromote, "promote", targetKey); }
        public static SocialData.AllianceOpResult CloudDemote(string targetKey) { return StartMemberOp(KindDemote, "demote", targetKey); }
        public static SocialData.AllianceOpResult CloudTransferLeadership(string targetKey) { return StartMemberOp(KindTransfer, "transfer", targetKey); }
        public static SocialData.AllianceOpResult CloudKick(string targetKey) { return StartMemberOp(KindKick, "kick", targetKey); }

        public static SocialData.AllianceOpResult CloudUpdateCurrentGroup(string description, int privacy, string language)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            if (privacy != 0 && privacy != 1) return Fail("请选择隐私设置。");
            string ds = (description ?? "").Trim();
            if (ds.Length > SocialData.AllianceDescMaxLength) return Fail("联盟描述不能超过 " + SocialData.AllianceDescMaxLength + " 个字符。");
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            var g = st.Current;
            if (g == null) return Fail("你不在任何联盟中。");
            var self = FindSelf(g);
            if (self == null) return Fail("当前联盟里找不到你自己的成员记录。");
            if (self.RoleId < 2) return Fail("只有管理员或领袖可以修改联盟设置。");
            if (privacy == 1) return Fail("自有云联盟均为开放加入，暂不支持把联盟设为私密。");
            string lang = language;
            if (string.IsNullOrEmpty(lang)) lang = g.Region;
            bool known = Array.IndexOf(SocialData.GroupLanguages, lang) >= 0;
            if (!known && !string.Equals(lang, g.Region, StringComparison.Ordinal)) return Fail("请选择语言。");
            if (string.IsNullOrEmpty(lang) || lang.Length > 24) return Fail("请选择语言。");
            var op = new PendingOp { OpId = NewOpId(), Kind = KindUpdateInfo, WireOp = SocialCloudOps.AllianceOp, GroupId = g.Id, Desc = ds, Region = lang };
            string body = JsonUtility.ToJson(new UpdateInfoBody { opId = op.OpId, action = "updateInfo", groupId = g.Id, desc = ds, region = lang });
            return StartOp(op, body);
        }

        public static SocialData.AllianceOpResult CloudUpdateCurrentBadge(string badgeId, int tier)
        {
            SocialData.EnsureAllianceLoaded();
            SocialData.AllianceOpResult fail;
            if (!EnsureReady(out fail)) return fail;
            var st = SocialData.AllianceCloudOverlaySnapshot();
            if (st == null) return Fail(MsgNotReady);
            var g = st.Current;
            if (g == null) return Fail("你不在任何联盟中。");
            var self = FindSelf(g);
            if (self == null) return Fail("当前联盟里找不到你自己的成员记录。");
            if (self.RoleId < 2) return Fail("只有管理员或领袖可以更换联盟徽章。");
            string sprite;
            if (string.IsNullOrEmpty(badgeId)) badgeId = AllianceBadgeArt.DefaultBadgeId;
            if (!AllianceBadgeArt.TryGetSpriteName(badgeId, out sprite) && badgeId != AllianceBadgeArt.DefaultBadgeId)
                return Fail("未知的徽章：" + badgeId);
            int t = Mathf.Clamp(tier <= 0 ? 1 : tier, 1, 4);
            if (badgeId.Length > 64) return Fail("联盟徽章标识不合法。");
            var op = new PendingOp { OpId = NewOpId(), Kind = KindSetBadge, WireOp = SocialCloudOps.AllianceOp, GroupId = g.Id, BadgeId = badgeId, BadgeTier = t };
            string body = JsonUtility.ToJson(new SetBadgeBody { opId = op.OpId, action = "setBadge", groupId = g.Id, badgeId = badgeId, badgeTier = t });
            return StartOp(op, body);
        }
    }

    /// <summary>🔶 自己设计（非原版）：仅在 `SocialCloudRuntime.Enabled` 时由 <see cref="SocialCloudAllianceBridge"/> 建的隐藏泵（DontDestroyOnLoad）；每帧把 unscaled dt 交给桥。</summary>
    public sealed class SocialCloudAllianceBridgePump : MonoBehaviour
    {
        void Update()
        {
            SocialCloudAllianceBridge.Tick(Time.unscaledDeltaTime);
        }
    }
}
