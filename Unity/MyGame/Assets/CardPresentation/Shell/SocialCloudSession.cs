// SocialCloudSession.cs — 会话453 · 自建云社交增强 Stage 0：会话状态机（纯内存、只在主线程被驱动）
//
// 🔶 自己设计（非原版 · 服务器相关）：自建 `/__social` 的会话/在线态模型；不是原版 PlayFab 登录态。
//
// 状态：
//   OfflineGuest        默认。未启用 / 未登录 / 已登出 / 401 失效后都在这里 —— 零网络，本地离线模拟照旧。
//   Connecting          一次 account.register / login / guest 正在途（同一时刻只允许一个认证请求，其它认证调用得 "busy"）。
//   OnlineRegistered    已登录注册账号（响应 guest:false）。
//   OnlineCloudGuest    已用云游客会话登录（account.guest 或响应 guest:true）。
//   PendingApproval     注册被接受但账号待审批（state:"pending"，无会话令牌 ⇒ 不发心跳、不算在线）。
//   DegradedOffline     请求在途时传输失败 / 超时 / 5xx / 响应畸形 ⇒ 本地回退生效。会话令牌**保留**（仅用于 Refresh / WhoAmI / 重新认证重试），
//                       不发心跳；但 401 永不保留（见 ApplyUnauthorized ⇒ OfflineGuest）。
//
// 令牌只在本对象内存里（internal Token，不进任何快照/日志）；**不保存密码**。Stage 0 不做持久化登录
// （将来若要「记住登录」须走系统安全存储：Windows DPAPI / Android Keystore，⛔ 明文落盘）。
// 本类不含任何 Unity API ⇒ 可被 Editor 自检直接驱动。
using System;

namespace CardPresentation
{
    /// <summary>🔶 自己设计（非原版）：自建云社交会话 / 在线态。</summary>
    public enum SocialCloudMode
    {
        OfflineGuest = 0,
        Connecting = 1,
        OnlineRegistered = 2,
        OnlineCloudGuest = 3,
        PendingApproval = 4,
        DegradedOffline = 5,
    }

    /// <summary>状态枚举的文本 / 判定助手（日志、探针快照、线协议名）。</summary>
    public static class SocialCloudModes
    {
        /// <summary>是否是「云在线」（注册或云游客）。</summary>
        public static bool IsOnline(SocialCloudMode m)
        {
            return m == SocialCloudMode.OnlineRegistered || m == SocialCloudMode.OnlineCloudGuest;
        }

        /// <summary>日志/探针用的稳定小写名（不是服务器协议字段）。</summary>
        public static string ToWire(SocialCloudMode m)
        {
            switch (m)
            {
                case SocialCloudMode.Connecting: return "connecting";
                case SocialCloudMode.OnlineRegistered: return "online_registered";
                case SocialCloudMode.OnlineCloudGuest: return "online_cloud_guest";
                case SocialCloudMode.PendingApproval: return "pending_approval";
                case SocialCloudMode.DegradedOffline: return "degraded_offline";
                default: return "offline_guest";
            }
        }
    }

    /// <summary>🔶 自己设计（非原版）：会话状态机 + 内存里的身份/令牌。只在主线程读写（运行时泵保证）。</summary>
    public sealed class SocialCloudSession
    {
        /// <summary>当前状态（默认 OfflineGuest）。</summary>
        public SocialCloudMode Mode { get; private set; }
        /// <summary>⛔ 仅内存；绝不出现在日志/快照/回调结果里（运行时只在 X-WF-Session 头里用它）。</summary>
        internal string Token { get; private set; }
        /// <summary>服务器账号 pid（在线 / 待审批 / 降级保留时可能非空）。</summary>
        public string Pid { get; private set; }
        /// <summary>服务器账号名（不是本地显示名）。</summary>
        public string Name { get; private set; }
        /// <summary>会话过期时刻（服务端原样字符串；未知 = ""）。</summary>
        public string ExpiresAt { get; private set; }
        /// <summary>当前会话是否是云游客（account.guest）。</summary>
        public bool IsGuest { get; private set; }
        /// <summary>当前是否处于待审批态。</summary>
        public bool IsPending { get { return Mode == SocialCloudMode.PendingApproval; } }
        /// <summary>当前是否云在线。</summary>
        public bool IsOnline { get { return SocialCloudModes.IsOnline(Mode); } }
        /// <summary>内存里是否还留着会话令牌（不暴露令牌本身）。</summary>
        public bool HasToken { get { return !string.IsNullOrEmpty(Token); } }
        /// <summary>本在线会话内成功 presence.beat 的次数（进入在线时清零）。</summary>
        public int BeatCount { get; private set; }
        /// <summary>最近一次失败/语义拒绝的代码（"" = 无）。</summary>
        public string LastErrorCode { get; private set; }
        /// <summary>最近一次完成请求的 HTTP 状态码（0 = 没有 HTTP 响应，例如超时/网络失败）。</summary>
        public int LastHttpStatus { get; private set; }

        /// <summary>进入 Connecting 之前所处的非连接态（语义失败时原样退回）。</summary>
        SocialCloudMode _authFrom;

        public SocialCloudSession()
        {
            _authFrom = SocialCloudMode.OfflineGuest;
            Token = null;
            Pid = "";
            Name = "";
            ExpiresAt = "";
            IsGuest = false;
            BeatCount = 0;
            LastErrorCode = "";
            LastHttpStatus = 0;
            Mode = SocialCloudMode.OfflineGuest;
        }

        // ============================================================ 认证开始

        /// <summary>尝试开始一次认证（register / login / guest）。成功 ⇒ Mode = Connecting 并返回 true；
        /// 已在 Connecting ⇒ reject="busy"；已云在线 ⇒ reject="already_online"（必须先 Logout 再换号）。</summary>
        public bool TryBeginAuth(out string rejectCode)
        {
            rejectCode = null;
            if (Mode == SocialCloudMode.Connecting) { rejectCode = "busy"; return false; }
            if (IsOnline) { rejectCode = "already_online"; return false; }
            _authFrom = Mode;
            Mode = SocialCloudMode.Connecting;
            LastErrorCode = "";
            LastHttpStatus = 0;
            return true;
        }

        // ============================================================ 认证结果

        /// <summary>认证成功：写入身份/令牌并进入 OnlineRegistered 或 OnlineCloudGuest。
        /// <paramref name="guestOp"/> = 本次是 account.guest；<paramref name="r"/>.guest 也为真则同样算云游客。</summary>
        public void CompleteAuthSuccess(SocialCloudAuthResponse r, bool guestOp, int httpStatus)
        {
            if (r == null) return;
            bool wasOnline = IsOnline;
            Token = r.sess;
            Pid = r.pid ?? "";
            Name = r.name ?? "";
            ExpiresAt = r.expiresAt ?? "";
            IsGuest = guestOp || r.guest;
            Mode = IsGuest ? SocialCloudMode.OnlineCloudGuest : SocialCloudMode.OnlineRegistered;
            if (!wasOnline) BeatCount = 0;
            _authFrom = Mode;
            LastErrorCode = "";
            LastHttpStatus = httpStatus;
        }

        /// <summary>注册被接受但待审批：无令牌、不算在线、不发心跳。保留服务端给的 pid/name 供界面展示。</summary>
        public void CompleteAuthPending(SocialCloudAuthResponse r, int httpStatus)
        {
            Token = null;
            Pid = r != null ? (r.pid ?? "") : "";
            Name = r != null ? (r.name ?? "") : "";
            ExpiresAt = "";
            IsGuest = false;
            BeatCount = 0;
            Mode = SocialCloudMode.PendingApproval;
            _authFrom = Mode;
            LastErrorCode = "";
            LastHttpStatus = httpStatus;
        }

        /// <summary>🆕 会话462：注册被服务端自动批准（active）—— 只记注册结果，**不安装会话令牌、不进入在线态**。
        /// 原版离线 PC 注册成功不自动登录（要玩家自己点切换账户登录）；_authFrom 保持注册前状态（正常是游客/降级）。</summary>
        public void CompleteRegisterOnly(SocialCloudAuthResponse r, int httpStatus)
        {
            Token = null;
            Pid = r != null ? (r.pid ?? "") : "";
            Name = r != null ? (r.name ?? "") : "";
            ExpiresAt = "";
            IsGuest = false;
            BeatCount = 0;
            Mode = (_authFrom == SocialCloudMode.Connecting) ? SocialCloudMode.OfflineGuest : _authFrom;
            if (Mode == SocialCloudMode.PendingApproval) Mode = SocialCloudMode.OfflineGuest;
            LastErrorCode = "";
            LastHttpStatus = httpStatus;
        }

        /// <summary>🆕 会话462：从 DPAPI 解密出来的会话快照恢复为 OnlineRegistered（仅启动恢复用；随后应立即 account.refresh 校验/轮换令牌）。</summary>
        public void RestorePersisted(string token, string pid, string name, string expiresAt)
        {
            Token = token ?? "";
            Pid = pid ?? "";
            Name = name ?? "";
            ExpiresAt = expiresAt ?? "";
            IsGuest = false;
            BeatCount = 0;
            Mode = string.IsNullOrEmpty(Token) ? SocialCloudMode.OfflineGuest : SocialCloudMode.OnlineRegistered;
            _authFrom = Mode;
            LastErrorCode = "";
            LastHttpStatus = 0;
        }

        /// <summary>认证请求被语义拒绝（400/403/409 或 2xx 的 ok:false）：退回认证前状态，只记错误码/HTTP 状态。⛔ 不算成功。</summary>
        public void FailAuthSemantic(string code, int httpStatus)
        {
            Mode = _authFrom;
            if (Mode == SocialCloudMode.Connecting) Mode = SocialCloudMode.OfflineGuest;   // 防御：绝不停在 Connecting
            // 上一次传输失败留下的「无令牌降级态」现在收到了服务端语义响应（网络是通的）⇒ 退回 OfflineGuest，别继续挂着降级。
            if (Mode == SocialCloudMode.DegradedOffline && !HasToken) Mode = SocialCloudMode.OfflineGuest;
            LastErrorCode = string.IsNullOrEmpty(code) ? "error" : code;
            LastHttpStatus = httpStatus;
        }

        // ============================================================ 降级 / 401 / 登出

        /// <summary>传输失败 / 超时 / 5xx / 畸形响应：进入 DegradedOffline（本地回退）。
        /// <paramref name="keepToken"/>=true 时保留原会话令牌（仅用于重试）；没有令牌时清掉残留身份字段。
        /// ⛔ 401 不走这里（走 <see cref="ApplyUnauthorized"/>）。</summary>
        public void FailToDegraded(string code, int httpStatus, bool keepToken)
        {
            if (!keepToken) ClearIdentity();
            Mode = SocialCloudMode.DegradedOffline;
            if (!HasToken) { Pid = ""; Name = ""; ExpiresAt = ""; IsGuest = false; }
            _authFrom = SocialCloudMode.DegradedOffline;
            LastErrorCode = string.IsNullOrEmpty(code) ? "network" : code;
            LastHttpStatus = httpStatus;
        }

        /// <summary>HTTP 401：会话无效。**清空内存令牌/身份**，回到 OfflineGuest（不保留、不可重试）。</summary>
        public void ApplyUnauthorized(string code, int httpStatus)
        {
            ClearIdentity();
            Mode = SocialCloudMode.OfflineGuest;
            _authFrom = SocialCloudMode.OfflineGuest;
            BeatCount = 0;
            LastErrorCode = string.IsNullOrEmpty(code) ? "unauthorized" : code;
            LastHttpStatus = httpStatus > 0 ? httpStatus : 401;
        }

        /// <summary>主动登出：清空内存令牌/身份，回 OfflineGuest。不发网络（presence.offline 的尽力通知由运行时另发，不依赖本对象）。</summary>
        public void Logout()
        {
            ClearIdentity();
            Mode = SocialCloudMode.OfflineGuest;
            _authFrom = SocialCloudMode.OfflineGuest;
            BeatCount = 0;
            LastErrorCode = "";
            LastHttpStatus = 0;
        }

        void ClearIdentity()
        {
            Token = null;
            Pid = "";
            Name = "";
            ExpiresAt = "";
            IsGuest = false;
        }

        // ============================================================ 带令牌的会话 op 结果

        /// <summary>account.refresh 成功：换用新令牌（若响应给了），补全缺失字段，恢复/保持在线态（含从 DegradedOffline 恢复）。</summary>
        public void ApplyRefreshSuccess(SocialCloudAuthResponse r, int httpStatus)
        {
            if (r == null) return;
            bool wasOnline = IsOnline;
            if (!string.IsNullOrEmpty(r.sess)) Token = r.sess;
            if (!string.IsNullOrEmpty(r.pid)) Pid = r.pid;
            if (!string.IsNullOrEmpty(r.name)) Name = r.name;
            if (!string.IsNullOrEmpty(r.expiresAt)) ExpiresAt = r.expiresAt;
            if (r.guest) IsGuest = true;
            Mode = IsGuest ? SocialCloudMode.OnlineCloudGuest : SocialCloudMode.OnlineRegistered;
            if (!wasOnline) BeatCount = 0;
            _authFrom = Mode;
            LastErrorCode = "";
            LastHttpStatus = httpStatus;
        }

        /// <summary>session.whoami 成功：用响应刷新 pid/name/guest；恢复/保持在线态。令牌不变。</summary>
        public void ApplyWhoAmISuccess(SocialCloudAuthResponse r, int httpStatus)
        {
            if (r == null) return;
            bool wasOnline = IsOnline;
            if (!string.IsNullOrEmpty(r.pid)) Pid = r.pid;
            if (!string.IsNullOrEmpty(r.name)) Name = r.name;
            if (!string.IsNullOrEmpty(r.expiresAt)) ExpiresAt = r.expiresAt;
            if (r.guest) IsGuest = true;
            if (!wasOnline)
            {
                Mode = IsGuest ? SocialCloudMode.OnlineCloudGuest : SocialCloudMode.OnlineRegistered;
                BeatCount = 0;
            }
            _authFrom = Mode;
            LastErrorCode = "";
            LastHttpStatus = httpStatus;
        }

        /// <summary>普通带令牌 op 成功（仅云在线时调用）：记 HTTP 状态、清最近错误。</summary>
        public void NoteSuccess(int httpStatus)
        {
            if (!IsOnline) return;
            LastHttpStatus = httpStatus;
            LastErrorCode = "";
        }

        /// <summary>语义拒绝（400/403/409 或 2xx 的 ok:false）：状态不变，只记错误码与 HTTP 状态。</summary>
        public void NoteSemanticError(string code, int httpStatus)
        {
            LastErrorCode = string.IsNullOrEmpty(code) ? "error" : code;
            LastHttpStatus = httpStatus;
        }

        /// <summary>一次 presence.beat 成功：计数 +1，清最近错误，记 HTTP 状态。</summary>
        public void NoteBeatSuccess(int httpStatus)
        {
            BeatCount++;
            LastErrorCode = "";
            LastHttpStatus = httpStatus;
        }
    }
}
