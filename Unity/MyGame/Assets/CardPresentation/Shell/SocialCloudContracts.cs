// SocialCloudContracts.cs — 会话453 · 自建云社交增强 Stage 0：op 名 / JSON 契约 DTO（JsonUtility）
//
// 🔶 自己设计（非原版 · 服务器相关）：`/__social` 的 op 命名、请求/响应 JSON 全部是我们为离线复刻自建的（不是官方 PlayFab 契约）。
//    服务端对端模块：`E:/warpforge/05_工具/server/social_v2.py`（2026-12-27 施工时已落盘并逐段读过；
//    文档 `SOCIAL_V2_API.md` 当时尚未落盘 ⇒ 字段名/类型/可选性**以 social_v2.py 实际校验代码为准**，文档落盘后如有出入再收口）。
//
// 通用约定（与 social_v2.py 一致）：
//   · 请求：`POST {base}/__social?op=<op>`，UTF-8 JSON 体；需要登录态的 op 带请求头 `X-WF-Session: <sess>`（绝不从 URL/体取会话）。
//   · 响应：`{ "ok": true, ... }` 或 `{ "ok": false, "code": "...", "error": "...", ...可选 extra }`；
//           HTTP 401 = 会话无效/过期（含登录 401 bad_credentials）；403 = 无权限/账号非 active；400 = 校验失败；404 = 不存在；
//           409 = 冲突；429 = 限流；500 = 服务端故障（code storage_error/internal_error）；200+ok:false 也是语义失败（如 chat.translate 的 unavailable）。
//   · op 名大小写敏感（唯二大写：`alliance.cancelInvite` / `acceptInvite` / `rejectInvite` 里的 Invite）。
//   · JsonUtility 只认 public 字段（无属性、无字典）；字段名逐字 = JSON 键名，⛔ 不要改成 PascalCase。
//   · Stage 0 只用 account.* / session.* / presence.* 与通用信封；其余功能的请求类一并给出，供后续 Stage 的功能桥直接 JsonUtility.ToJson 后走
//     `SocialCloudRuntime.Post(op, json, cb)`，响应原文在 `SocialCloudResult.ResponseJson` 里由功能桥自行解析。
//   · ⚠️ JsonUtility **总是把字段写出来**（没有「省略空可选字段」）：下面的类按 social_v2.py 的可选性逐条选型，凡是「空串/0 会被服务端判非法」
//     的可选项一律不加进万能 DTO，而是拆成对应的必填变体（如举报 / 联盟操作）。要用到未覆盖的可选字段（如 rev/expectedRev/region），
//     功能桥可直接拼 JSON 字符串走 `Post`。
using System;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：`/__social` 全部 op 名常量（逐字 = 线上契约）。</summary>
    public static class SocialCloudOps
    {
        // 账号 / 会话（PUBLIC_OPS = 前三个，无需会话头；account.refresh / session.whoami 需会话头）
        public const string AccountRegister = "account.register";
        public const string AccountLogin = "account.login";
        public const string AccountGuest = "account.guest";
        public const string AccountRefresh = "account.refresh";
        public const string SessionWhoAmI = "session.whoami";
        // 在线状态
        public const string PresenceBeat = "presence.beat";
        public const string PresenceOffline = "presence.offline";
        // 名册 / 好友
        public const string DirectoryList = "directory.list";
        public const string FriendsList = "friends.list";
        public const string FriendsAdd = "friends.add";
        public const string FriendsRemove = "friends.remove";
        // 聊天 / 翻译 / 审核
        public const string ChatSend = "chat.send";
        public const string ChatHistory = "chat.history";
        public const string ChatTranslate = "chat.translate";
        public const string ModerationReport = "moderation.report";
        // 决斗邀请（仅信令；接受只回执，不自动开局）
        public const string DuelSend = "duel.send";
        public const string DuelInbox = "duel.inbox";
        public const string DuelRespond = "duel.respond";
        public const string DuelCancel = "duel.cancel";
        // 联盟
        public const string AllianceState = "alliance.state";
        public const string AllianceList = "alliance.list";
        public const string AllianceCreate = "alliance.create";
        public const string AllianceInvite = "alliance.invite";
        public const string AllianceCancelInvite = "alliance.cancelInvite";
        public const string AllianceAcceptInvite = "alliance.acceptInvite";
        public const string AllianceRejectInvite = "alliance.rejectInvite";
        public const string AllianceLeave = "alliance.leave";
        public const string AllianceJoin = "alliance.join";
        public const string AllianceOp = "alliance.op";
    }

    /// <summary>聊天频道枚举值（服务端只认这两个，大小写敏感）。</summary>
    public static class SocialCloudChannels
    {
        public const string Global = "Global";
        public const string Alliance = "Alliance";
    }

    /// <summary>决斗邀请的 mode 枚举值（服务端只认这两个，大小写敏感）。</summary>
    public static class SocialCloudDuelModes
    {
        public const string Skirmish = "Skirmish";
        public const string Classic = "Classic";
    }

    // ============================================================ 通用信封 / 认证响应

    /// <summary>通用响应信封：ok / code / error（服务端的额外字段如 extra/rev/serverTime 由功能桥从 ResponseJson 自解）。</summary>
    [Serializable]
    public class SocialCloudEnvelope
    {
        public bool ok;
        public string code;
        public string error;
    }

    /// <summary>认证类 op（account.register / login / guest / refresh / session.whoami）的响应。
    /// social_v2.py 签发字段：ok、pid、name、state、guest、sess、expiresAt(ISO-8601 字符串，如 2026-12-27T09:10:11.123Z)、expiresAtEpoch、expiresAtMs。</summary>
    [Serializable]
    public class SocialCloudAuthResponse
    {
        public bool ok;
        public string code;
        public string error;
        public string pid;
        public string name;
        public string sess;
        /// <summary>过期时刻（ISO-8601 UTC 字符串；服务端同时给 expiresAtEpoch / expiresAtMs 数值，见 ResponseJson）。</summary>
        public string expiresAt;
        public bool guest;
        /// <summary>账号状态："active" 或 "pending"（register 命中待审批账号时 ok:true,state:"pending"，无 sess，不进在线态）。</summary>
        public string state;
    }

    /// <summary>兜底解析用：字段同 <see cref="SocialCloudAuthResponse"/> 但不含 expiresAt（JsonUtility 忽略未知字段）——
    /// 仅当 expiresAt 的线上类型意外不是字符串导致强类型解析抛异常时使用，保证不把一次成功登录误判成 malformed。</summary>
    [Serializable]
    public class SocialCloudAuthResponseNoExpiry
    {
        public bool ok;
        public string code;
        public string error;
        public string pid;
        public string name;
        public string sess;
        public bool guest;
        public string state;
    }

    // ============================================================ 账号 / 会话请求

    /// <summary>`account.register {name,password,dev,guestPid?}`。guestPid 仅「游客升级绑定」时给；普通注册传 null（JsonUtility 写成 "" 或省略，
    /// 服务端都把空串当缺省并走新游客/新账号）。⚠️ password 只在本次请求体里出现，绝不落盘/进日志/进会话对象。</summary>
    [Serializable]
    public class AccountRegisterRequest
    {
        public string name;
        public string password;
        public string dev;
        public string guestPid;
    }

    /// <summary>`account.login {name,password,dev}`。服务端：200 ok:true → 在线；401 bad_credentials；403 account_pending / account_rejected / account_deleted / account_inactive。</summary>
    [Serializable]
    public class AccountLoginRequest
    {
        public string name;
        public string password;
        public string dev;
    }

    /// <summary>`account.guest {dev,guestPid?}`。空 guestPid（""/省略）= 服务端新分配 OFFLINE##########；给 guestPid 则续用该未绑账号的游客 pid。
    /// CloudGuest 传 null/"" 走新分配；后续「游客绑定/续用」可直接给 guestPid。服务端不落盘/不回显 dev。</summary>
    [Serializable]
    public class AccountGuestRequest
    {
        public string dev;
        public string guestPid;
    }

    /// <summary>`account.refresh` 无参（体 `{}`）。</summary>
    [Serializable]
    public class AccountRefreshRequest { }

    /// <summary>`session.whoami` 无参（体 `{}`）。响应：ok,pid,name,guest,state（无 sess/expiresAt）。</summary>
    [Serializable]
    public class SessionWhoAmIRequest { }

    // ============================================================ 在线状态 / 资料

    /// <summary>对外展示的资料（presence.beat 的 profile）。只含公开显示项，⛔ 不含 pid/dev/密码/令牌。
    /// 服务端约束：name ≤ 32 字符、avatarId/titleId/borderId ≤ 96 字符、不允许控制字符；空串合法。</summary>
    [Serializable]
    public class SocialCloudProfileDto
    {
        public string name;
        public string avatarId;
        public string titleId;
        public string borderId;
    }

    /// <summary>`presence.beat {profile}`。响应 ok:true + serverTime/serverTimeMs/serverTimeIso/online/name/profile。</summary>
    [Serializable]
    public class PresenceBeatRequest
    {
        public SocialCloudProfileDto profile;
    }

    /// <summary>`presence.offline` 无参（体 `{}`）。响应 ok:true + online:false/lastSeen…。</summary>
    [Serializable]
    public class PresenceOfflineRequest { }

    // ============================================================ 名册 / 好友

    /// <summary>`directory.list` 无参。响应含 players[]/rev/serverTime。</summary>
    [Serializable]
    public class DirectoryListRequest { }

    /// <summary>`friends.list` 无参。响应含 friends[]/rev/serverTime。</summary>
    [Serializable]
    public class FriendsListRequest { }

    /// <summary>`friends.add` / `friends.remove` `{targetPid}`。</summary>
    [Serializable]
    public class FriendTargetRequest
    {
        public string targetPid;
    }

    // ============================================================ 聊天 / 翻译 / 审核

    /// <summary>`chat.send {opId,channel,text}`。opId = 客户端幂等键（1..80 可打印字符）；channel ∈ "Global"/"Alliance"（见 SocialCloudChannels）；text 1..200 字符。</summary>
    [Serializable]
    public class ChatSendRequest
    {
        public string opId;
        public string channel;
        public string text;
    }

    /// <summary>`chat.history {channel,after?,limit?}`。after = 消息 id 数值游标（≥0，默认 0 = 从头）；limit = 1..100（默认 50；本类默认字段值 50，调用方别设 0）。
    /// 响应：messages[]/nextCursor/latestId/hasMore/rev。</summary>
    [Serializable]
    public class ChatHistoryRequest
    {
        public string channel;
        public long after;
        public int limit = 50;
    }

    /// <summary>`chat.translate {messageId?,text?,targetLang}`。⚠️ 服务端当前一律回 HTTP 200 `{ok:false,code:"unavailable"}`（未接翻译供应商，绝不伪造译文）⇒ 走 Post 会得到语义失败。</summary>
    [Serializable]
    public class ChatTranslateRequest
    {
        public long messageId;
        public string text;
        public string targetLang;
    }

    /// <summary>`moderation.report {messageId,reason}` —— 举报一条聊天消息（服务端按 messageId 找消息并自动解析频道/被举报人）。messageId ≥ 1；reason 必填（≤500 字符）。</summary>
    [Serializable]
    public class ModerationReportRequest
    {
        public long messageId;
        public string reason;
    }

    /// <summary>`moderation.report {reportedPid,reason}` —— 直接举报某玩家（无 messageId/channel）。reportedPid 必填且玩家须存在。</summary>
    [Serializable]
    public class ModerationReportPlayerRequest
    {
        public string reportedPid;
        public string reason;
    }

    /// <summary>`moderation.report {channel,reason}` —— 按频道举报（channel ∈ "Global"/"Alliance"；无 messageId/reportedPid）。</summary>
    [Serializable]
    public class ModerationReportChannelRequest
    {
        public string channel;
        public string reason;
    }

    // ============================================================ 决斗邀请（仅信令；接受只回执，不自动开局）

    /// <summary>`duel.send {opId,toPid,mode,playFirst}`。opId 幂等键必填；mode ∈ "Skirmish"/"Classic"（见 SocialCloudDuelModes）。
    /// playFirst 可省略（服务端缺省 = true）⇒ 本类字段默认 true，总是显式发送；要后手传 false。</summary>
    [Serializable]
    public class DuelSendRequest
    {
        public string opId;
        public string toPid;
        public string mode;
        public bool playFirst = true;
    }

    /// <summary>`duel.inbox {since?}`。since = 数值游标（≥0，默认 0 = 全部可见）。响应含 invitations[]/cursor/rev。</summary>
    [Serializable]
    public class DuelInboxRequest
    {
        public long since;
    }

    /// <summary>`duel.respond {id,accept}`。id = 邀请 id 字符串（如 "duel-1"）；accept 必填 bool。接受只把邀请置 accepted（信令回执），不自动开局。</summary>
    [Serializable]
    public class DuelRespondRequest
    {
        public string id;
        public bool accept;
    }

    /// <summary>`duel.cancel {id}`。id = 邀请 id 字符串；只有发起者可取消。</summary>
    [Serializable]
    public class DuelCancelRequest
    {
        public string id;
    }

    // ============================================================ 联盟

    /// <summary>`alliance.state` 无参（体 `{}`，带会话头）。响应含本盟/成员/待处理邀请等。</summary>
    [Serializable]
    public class AllianceStateRequest { }

    /// <summary>`alliance.list` 无参（体 `{}`，带会话头）。</summary>
    [Serializable]
    public class AllianceListRequest { }

    /// <summary>`alliance.create {opId,name,desc?,badgeId?,badgeTier?}`。opId 幂等键必填；name 3..24 字符；desc ≤300（"" 合法）；badgeId ≤64（"" 合法）；badgeTier 0..100。
    /// ⚠️ 服务端还接受可选 region（1..24 字符，缺省 "Global"；空串非法）——本类故意不含它（JsonUtility 不能省略空串）；要指定地区请用 Post 拼 JSON 加 "region"。</summary>
    [Serializable]
    public class AllianceCreateRequest
    {
        public string opId;
        public string name;
        public string desc;
        public string badgeId;
        public int badgeTier;
    }

    /// <summary>`alliance.join {opId,groupId}`。opId 幂等键必填；groupId 必填字符串（如 "ally-1"）。⚠️ 可选 rev/expectedRev 未列入本类；需要版本前置条件时用 Post 拼 JSON。</summary>
    [Serializable]
    public class AllianceJoinRequest
    {
        public string opId;
        public string groupId;
    }

    /// <summary>`alliance.invite {opId,groupId,targetPid}`。需要 Moderator 及以上角色。</summary>
    [Serializable]
    public class AllianceInviteRequest
    {
        public string opId;
        public string groupId;
        public string targetPid;
    }

    /// <summary>`alliance.cancelInvite {opId,invitationId}`（服务端也接受键名 id）。⚠️ 与任务初稿不同：服务端按邀请 id 取消，不是按 groupId/targetPid。</summary>
    [Serializable]
    public class AllianceCancelInviteRequest
    {
        public string opId;
        public string invitationId;
    }

    /// <summary>`alliance.acceptInvite {opId,invitationId}` / `alliance.rejectInvite {opId,invitationId}`（服务端也接受键名 id）。被邀请人本人操作。</summary>
    [Serializable]
    public class AllianceInviteDecisionRequest
    {
        public string opId;
        public string invitationId;
    }

    /// <summary>`alliance.leave {opId}`。opId 幂等键必填。⚠️ 可选 rev/expectedRev 未列入；需要版本前置条件时用 Post 拼 JSON。</summary>
    [Serializable]
    public class AllianceLeaveRequest
    {
        public string opId;
    }

    /// <summary>`alliance.op {opId,action,groupId,targetPid}` —— 成员管理类动作：action ∈ "promote"/"demote"/"transfer"/"kick"；targetPid 必填。</summary>
    [Serializable]
    public class AllianceOpMemberRequest
    {
        public string opId;
        public string action;
        public string groupId;
        public string targetPid;
    }

    /// <summary>`alliance.op {opId,action:"setBadge",groupId,badgeId,badgeTier}`。badgeId "" 合法、badgeTier 0..100 合法（两个键总会发送 ⇒ 服务端 changes 非空）。</summary>
    [Serializable]
    public class AllianceOpSetBadgeRequest
    {
        public string opId;
        public string action = "setBadge";
        public string groupId;
        public string badgeId;
        public int badgeTier;
    }

    /// <summary>`alliance.op {opId,action:"updateInfo",groupId,name,desc,region}`。⚠️ JsonUtility 总是把这三个键都发送 ⇒
    /// name 必须给合法值（3..24 字符）、region 必须给合法非空值（1..24 字符，如 "Global"）、desc 可 ""。只想改其中一项又不想带其它字段时用 Post 拼 JSON。</summary>
    [Serializable]
    public class AllianceOpUpdateInfoRequest
    {
        public string opId;
        public string action = "updateInfo";
        public string groupId;
        public string name;
        public string desc;
        public string region;
    }
}
