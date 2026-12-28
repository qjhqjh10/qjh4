// SocialCloudRuntime.cs — 会话453 · 自建云社交增强（Stage 0 客户端核心）：默认休眠的单例启动 + 主线程泵 + 账号/会话/心跳 API
//
// 🔶 自己设计（非原版 · 服务器相关）：官方 PlayFab / Photon 社交后端已不可用；本类是「可选的自建云社交增强」的客户端核心
//    （配置 → 会话状态机 → 异步传输 → 心跳），把未来好友/聊天/邀请/联盟桥接到我们自己的 `/__social`。
//    ⛔ 不是官方行为、不是官方协议；不替代现有本地离线模拟。
//
// 口径：
//   · 🆕 会话462：真实 Player **默认启用**（内置 SocialCloudDefaults 基址）；显式 WF_REPLICA_SOCIAL_CLOUD=0 回退旧「默认关闭」：
//     `Bootstrap` 立刻 return —— 不建 GameObject、不起线程、不发网络、不碰 PlayerPrefs；所有 API 同步回 disabled。Editor 单测 Parse/InstallForTest 仍默认关。
//   · 账号登录成功后令牌交 SocialCloudTokenStore（Windows DPAPI）加密保管，供进程重启恢复；原始令牌仍只在内存/请求头出现、永不进日志。
//   · 启用时：`[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` 建一个 `DontDestroyOnLoad` 的泵（本类实例）；**不自动登录**，直到界面/调用方显式
//     调 Register / Login / CloudGuest。启用后所有状态变更都在主线程（Update 或主线程 API 调用内）。
//   · 在线（OnlineRegistered / OnlineCloudGuest）时每 `HeartbeatMs` 发一次 `presence.beat`（profile 取 ProfileData 的公开显示项：名字/头像 id/头衔 id/边框 id）；
//     登出 / 降级 / 401 即停。除心跳外**不做任何自动重试/自动重登**。
//   · 回退：传输失败 / 超时 / 5xx / 畸形响应 ⇒ DegradedOffline（本地回退照常；令牌保留仅用于 Refresh / WhoAmI / 重新认证）；
//     HTTP 401 ⇒ 清空内存会话回 OfflineGuest；400/403/409（及 2xx 的 ok:false）⇒ 原样把服务端 code 交给回调，⛔ 绝不算成功。
//   · 令牌只在 SocialCloudSession 内存里，只在 `X-WF-Session` 头里出现；本文件所有日志只写 op / 状态 / 错误码 / HTTP 状态，⛔ 不写令牌、密码、dev 原值、带令牌的 URL。
//   · Stage 0 只做核心：不改任何现有 UI/社交文件（ChallengeManager / ChatPanel / SocialData / SettingsWindow / Net* 均未动），
//     功能桥（好友/聊天/决斗/联盟界面接线）在后续 Stage；通用入口 `Post(op, json, cb)` 已为它们备好。
//
// 自检注入：`InstallForTest(config, fakeTransport, devId)` → 主线程 API + `PumpForTest(dt)` 驱动；`ResetForTest()` 还原。无 Unity 运行也可用（纯 EditMode 逻辑）。
using System;
using System.Globalization;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>本地/传输层错误码常量（服务端语义错误码原样透传，不在此表）。</summary>
    public static class SocialCloudCodes
    {
        public const string Disabled = "disabled";
        public const string Busy = "busy";
        public const string AlreadyOnline = "already_online";
        public const string NotAuthenticated = "not_authenticated";
        public const string DegradedOffline = "degraded_offline";
        public const string Cancelled = "cancelled";
        public const string InvalidArgument = "invalid_argument";
        public const string NotInstalled = "not_installed";
        public const string ReservedOp = "reserved_op";
        public const string InternalError = "internal_error";
        public const string Pending = "pending";
        public const string Timeout = "timeout";
        public const string Network = "network";
        public const string ServerError = "server_error";
        public const string MalformedResponse = "malformed_response";
        public const string Unauthorized = "unauthorized";
    }

    /// <summary>只读状态快照（日志 / 探针用）。⛔ 不含会话令牌、密码、dev id、带令牌的 URL。</summary>
    [Serializable]
    public sealed class SocialCloudStatus
    {
        /// <summary>开关打开且配置有效。</summary>
        public bool Enabled;
        /// <summary>offline_guest / connecting / online_registered / online_cloud_guest / pending_approval / degraded_offline。</summary>
        public string Mode;
        public string Pid;
        public string Name;
        /// <summary>= Enabled 且 Mode 是云在线（注册或云游客）。</summary>
        public bool IsCloudOnline;
        /// <summary>内存里是否保留会话令牌（不暴露令牌）。</summary>
        public bool HasSession;
        public string LastErrorCode;
        public int LastHttpStatus;
        public int BeatCount;
        /// <summary>开关开了但配置非法时的错误码（base_url_missing 等）；否则 ""。</summary>
        public string ConfigError;
    }

    /// <summary>一次云端 API 调用的结果（主线程回调）。⛔ 不含令牌。</summary>
    [Serializable]
    public sealed class SocialCloudResult
    {
        /// <summary>只有真正成功才算 true。注册「待审批」不算成功：Success=false 且 Pending=true、Code="pending"、Mode=PendingApproval。</summary>
        public bool Success;
        /// <summary>失败原因：本地/传输常量（SocialCloudCodes.*）或服务端原样 code；成功 = ""；待审批 = "pending"。</summary>
        public string Code;
        /// <summary>可展示的错误说明（服务端 error 或本地说明）；成功 = ""。</summary>
        public string Error;
        /// <summary>本次响应 HTTP 状态码；0 = 没有 HTTP 响应（本地拒绝 / 超时 / 网络失败）。</summary>
        public int HttpStatus;
        /// <summary>回调完成后的会话状态。</summary>
        public SocialCloudMode Mode;
        /// <summary>同 Mode 的稳定小写名。</summary>
        public string ModeName;
        public string Pid;
        public string Name;
        /// <summary>"active" / "pending" / ""。</summary>
        public string State;
        public string ExpiresAt;
        public bool IsGuest;
        /// <summary>注册被接受但需管理员审批。</summary>
        public bool Pending;
        /// <summary>2xx 成功响应的原文（后续 Stage 的功能桥自行 JsonUtility.FromJson 解析载荷）；失败/本地拒绝 = ""。</summary>
        public string ResponseJson;
    }

    /// <summary>🔶 自己设计（非原版 · 服务器相关）：自建云社交增强的运行时（泵 + 主线程 API）。全部公开静态方法只许在主线程调。</summary>
    public sealed class SocialCloudRuntime : MonoBehaviour
    {
        public const string LogPrefix = "[SocialCloud] ";
        /// <summary>持久化的随机安装 id 的 PlayerPrefs 键（只在启用后、需要请求 dev 时生成；不是硬件号）。</summary>
        public const string DevPrefsKey = "WF.Replica.SocialCloud.DevId.v1";

        // ---- 进程内状态（全在主线程读写；后台只碰传输层自己的队列）----
        static SocialCloudConfig _config;
        static bool _configTried;
        static SocialCloudSession _session;
        static ISocialCloudTransport _transport;
        static SocialCloudRuntime _pump;
        static bool _injected;
        static string _injectedDevId;
        static string _resolvedDevId;
        static float _clock;          // 泵累计的 unscaled 秒（自检可 PumpForTest 手动推进）
        static float _nextBeatAt;     // 下一次允许发 presence.beat 的时刻
        static bool _beatInFlight;
        static int _beatSeq;          // 心跳票号：每次发新拍 +1 ⇒ 旧拍迟到（哪怕 Refresh 换了令牌但字符串相同）也不会被当成新拍的结果
        static int _epoch;            // 会话世代：开始新认证 / 登出 / 401 / 换令牌时 +1 ⇒ 旧世代在途回调作废（不串台）

        // ============================================================ Unity 生命周期

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            try
            {
                if (_injected) return;
                EnsureConfigLoaded();
                if (_config == null || !_config.Enabled) return;   // 🔴 显式关/配置非法：到此为止 —— 零 GameObject / 零线程 / 零网络 / 零 PlayerPrefs
                EnsurePump();
                Debug.Log(LogPrefix + "enabled endpoint=" + _config.DescribeEndpointForLog() + " timeoutMs=" + _config.TimeoutMs
                          + " heartbeatMs=" + _config.HeartbeatMs + " (own-cloud Stage0 core; waits for explicit Register/Login/CloudGuest)");
                // 🆕 会话462：若产品身份是已登录账号且本机有 DPAPI 会话快照 ⇒ 恢复云在线并后台 account.refresh（不再让玩家输密码）。
                try { AccountSessionController.TryRestoreCloudSessionOnBoot(); } catch (Exception eR) { Debug.LogWarning(LogPrefix + "restore session hook failed: " + eR.GetType().Name); }
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "bootstrap failed: " + e.GetType().Name);
            }
        }

        void Update()
        {
            OnPumpUpdate(Time.unscaledDeltaTime);
        }

        void OnDestroy()
        {
            if (ReferenceEquals(_pump, this)) _pump = null;
        }

        /// <summary>泵的一拍（实例 Update 或自检 PumpForTest 调）：累计时钟 → 主线程排空传输完成队列 → 心跳调度。</summary>
        static void OnPumpUpdate(float dt)
        {
            try
            {
                if (_config == null || !_config.Enabled) return;
                if (dt > 0f) _clock += dt;
                if (_transport != null) _transport.DrainMainThread();
                TickBeat();
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "pump tick failed: " + e.GetType().Name);
            }
        }

        // ============================================================ 只读状态（探针 / 日志）

        /// <summary>当前配置是否启用且有效（首次访问时现读 env，不建对象）。</summary>
        public static bool Enabled
        {
            get { EnsureConfigLoaded(); return _config != null && _config.Enabled; }
        }

        /// <summary>当前会话态（默认 OfflineGuest）。</summary>
        public static SocialCloudMode Mode
        {
            get { return _session != null && Enabled ? _session.Mode : SocialCloudMode.OfflineGuest; }
        }

        /// <summary>只读状态快照（新对象；不含任何秘密）。</summary>
        public static SocialCloudStatus Status
        {
            get
            {
                EnsureConfigLoaded();
                var cfg = _config;
                var st = new SocialCloudStatus();
                st.Enabled = cfg != null && cfg.Enabled;
                st.ConfigError = cfg != null ? (cfg.ConfigError ?? "") : "";
                var s = _session;
                bool active = st.Enabled && s != null;
                var m = active ? s.Mode : SocialCloudMode.OfflineGuest;
                st.Mode = SocialCloudModes.ToWire(m);
                st.IsCloudOnline = active && s.IsOnline;
                st.HasSession = active && s.HasToken;
                st.Pid = active ? (s.Pid ?? "") : "";
                st.Name = active ? (s.Name ?? "") : "";
                st.LastErrorCode = active && !string.IsNullOrEmpty(s.LastErrorCode) ? s.LastErrorCode : st.ConfigError;
                st.LastHttpStatus = active ? s.LastHttpStatus : 0;
                st.BeatCount = active ? s.BeatCount : 0;
                return st;
            }
        }

        // ============================================================ 公开主线程 API（Stage 0）

        /// <summary>注册新账号（`account.register`，无需会话）。回调在主线程：成功 ⇒ Mode=OnlineRegistered 并开始心跳；
        /// 服务端回 state:"pending" ⇒ Success=false, Pending=true, Code="pending", Mode=PendingApproval（无令牌、不心跳）。</summary>
        public static void Register(string name, string password, Action<SocialCloudResult> callback)
        {
            StartAuth(SocialCloudOps.AccountRegister, name, password, false, callback);
        }

        /// <summary>登录注册账号（`account.login`，无需会话）。成功 ⇒ Mode=OnlineRegistered（或服务端 guest:true 时 OnlineCloudGuest）并开始心跳。</summary>
        public static void Login(string name, string password, Action<SocialCloudResult> callback)
        {
            StartAuth(SocialCloudOps.AccountLogin, name, password, false, callback);
        }

        /// <summary>登录云游客会话（`account.guest`，无需会话；dev = 本机安装 id / env 覆盖）。成功 ⇒ Mode=OnlineCloudGuest 并开始心跳。</summary>
        public static void CloudGuest(Action<SocialCloudResult> callback)
        {
            StartAuth(SocialCloudOps.AccountGuest, null, null, true, callback);
        }

        /// <summary>用内存里的会话令牌换新令牌（`account.refresh`）。云在线或 DegradedOffline（有令牌）时可调；新令牌到手即恢复在线并重启心跳。
        /// 401 ⇒ OfflineGuest；传输失败 ⇒ DegradedOffline（保留旧令牌）。</summary>
        public static void Refresh(Action<SocialCloudResult> callback)
        {
            StartSessionOp(SocialCloudOps.AccountRefresh, true, callback);
        }

        /// <summary>查询当前会话身份（`session.whoami`）。云在线或 DegradedOffline（有令牌）时可调；成功会用响应刷新 pid/name 并在降级时恢复在线。</summary>
        public static void WhoAmI(Action<SocialCloudResult> callback)
        {
            StartSessionOp(SocialCloudOps.SessionWhoAmI, false, callback);
        }

        /// <summary>🆕 会话462：仅供 AccountSessionController 在进程内取当前在线会话，交 SocialCloudTokenStore 用 DPAPI 加密。
        /// ⛔ 返回值含原始令牌，调用方不得写日志/探针/明文档；非在线/无令牌返回 false。</summary>
        public static bool ExportSessionForVault(out string token, out string pid, out string name, out string expiresAt)
        {
            token = ""; pid = ""; name = ""; expiresAt = "";
            try
            {
                EnsureConfigLoaded();
                var s = _session;
                if (_config == null || !_config.Enabled || s == null || !s.IsOnline || !s.HasToken) return false;
                if (s.IsGuest || s.Mode != SocialCloudMode.OnlineRegistered) return false;
                token = s.Token ?? ""; pid = s.Pid ?? ""; name = s.Name ?? ""; expiresAt = s.ExpiresAt ?? "";
                return !string.IsNullOrEmpty(token);
            }
            catch { return false; }
        }

        /// <summary>🆕 会话462：启动时用 DPAPI 解出的快照恢复内存会话（仍须随后调用 Refresh 换新令牌校验）。</summary>
        public static bool RestoreSessionFromVault(string token, string pid, string name, string expiresAt)
        {
            try
            {
                SocialCloudResult fail;
                if (!EnsureReady(out fail)) return false;
                if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(pid)) return false;
                var s = _session;
                if (s.Mode == SocialCloudMode.Connecting) return false;
                s.RestorePersisted(token, pid, name, expiresAt);
                _beatInFlight = false;
                _epoch++;
                _nextBeatAt = _clock + (_config.HeartbeatMs / 1000f);
                Debug.Log(LogPrefix + "restore: persisted -> " + SocialCloudModes.ToWire(s.Mode) + " pid=" + pid + "（令牌不出日志）");
                return s.IsOnline;
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "restore failed: " + e.GetType().Name); return false; }
        }

        /// <summary>登出（同步、无回调）：尽力发一发 `presence.offline`（不等待/不重试），随后立刻清空内存令牌与身份回 OfflineGuest。
        /// 在途的认证/心跳/Refresh 完成回来一律作废（code="cancelled" / 忽略）。</summary>
        public static void Logout()
        {
            try
            {
                EnsureConfigLoaded();
                var s = _session;
                if (s == null) return;
                var before = s.Mode;
                string token = s.Token;
                if (!string.IsNullOrEmpty(token) && _config != null && _config.Enabled && _transport != null)
                {
                    try
                    {
                        string url = _config.EndpointForOp(SocialCloudOps.PresenceOffline);
                        if (!string.IsNullOrEmpty(url))
                        {
                            var req = new SocialCloudHttpRequest { Url = url, Session = token, JsonBody = "{}", TimeoutMs = _config.TimeoutMs };
                            _transport.Post(req, delegate { /* 尽力而为：不重试、不改状态、不记令牌 */ });
                        }
                    }
                    catch (Exception) { /* 离线登出不受影响 */ }
                }
                _beatInFlight = false;
                _epoch++;
                s.Logout();
                if (before == SocialCloudMode.OfflineGuest) { /* 已离线：仅确保清理 */ }
                Debug.Log(LogPrefix + "logout: " + SocialCloudModes.ToWire(before) + " -> offline_guest");
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "logout failed: " + e.GetType().Name);
            }
        }

        /// <summary>后续 Stage 功能桥的通用入口：仅云在线时可用；`POST /__social?op=<op>`，体 = <paramref name="jsonBody"/>（null/空 ⇒ "{}"），
        /// 自动带 `X-WF-Session`。成功 ⇒ `Success=true`、`ResponseJson` = 响应原文（功能桥自行 JsonUtility 解析）；401/400/403/409/5xx/超时/网络/畸形按统一规则处理。
        /// ⛔ 不放行 account.* 之外的限制由后续桥自守；账号/会话 op 请走上面的专用方法（状态机只认专用方法）。</summary>
        public static void Post(string op, string jsonBody, Action<SocialCloudResult> callback)
        {
            try
            {
                SocialCloudResult fail;
                if (!EnsureReady(out fail)) { Deliver(callback, fail); return; }
                if (string.IsNullOrEmpty(op)) { Deliver(callback, LocalFailure(SocialCloudCodes.InvalidArgument, "op is empty", 0)); return; }
                // 账号/会话/在线状态类 op 由本类专用方法独占（状态机与令牌只在那些路径里流转）；通用 Post 只放行业务 op（好友/聊天/决斗/联盟等）。
                if (IsReservedOp(op)) { Deliver(callback, LocalFailure(SocialCloudCodes.ReservedOp, "use dedicated SocialCloudRuntime API for " + op, 0)); return; }
                var s = _session;
                if (s.Mode == SocialCloudMode.Connecting) { Deliver(callback, LocalFailure(SocialCloudCodes.Busy, "auth request in flight", 0)); return; }
                if (s.Mode == SocialCloudMode.DegradedOffline) { Deliver(callback, LocalFailure(SocialCloudCodes.DegradedOffline, "cloud degraded; local fallback active", 0)); return; }
                if (!s.IsOnline || !s.HasToken) { Deliver(callback, LocalFailure(SocialCloudCodes.NotAuthenticated, s.IsPending ? "account pending approval" : "no online session", 0)); return; }
                string url = _config.EndpointForOp(op);
                if (string.IsNullOrEmpty(url)) { Deliver(callback, LocalFailure(SocialCloudCodes.Disabled, "endpoint unavailable", 0)); return; }

                string body = string.IsNullOrEmpty(jsonBody) ? "{}" : jsonBody;
                int epoch = _epoch;
                var req = new SocialCloudHttpRequest { Url = url, Session = s.Token, JsonBody = body, TimeoutMs = _config.TimeoutMs };
                _transport.Post(req, delegate(SocialCloudHttpResponse resp) { HandleGenericResponse(op, epoch, resp, callback); });
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "post dispatch failed: " + e.GetType().Name);
                Deliver(callback, LocalFailure(SocialCloudCodes.InternalError, "dispatch failed", 0));
            }
        }

        // ============================================================ 自检注入（Editor 断言 / 诊断）

        /// <summary>自检专用：注入配置 + 假传输（不读 env、不建 GameObject、不碰 PlayerPrefs；dev 固定 = <paramref name="devId"/>）。
        /// 用完必须调 <see cref="ResetForTest"/> 还原。生产路径不调用。</summary>
        public static void InstallForTest(SocialCloudConfig config, ISocialCloudTransport transport, string devId = null)
        {
            TeardownPump();
            _config = config ?? new SocialCloudConfig();
            _configTried = true;
            _session = new SocialCloudSession();
            _transport = transport;
            _injected = true;
            _injectedDevId = string.IsNullOrEmpty(devId) ? "test-installation" : devId;
            _resolvedDevId = null;
            _clock = 0f; _nextBeatAt = 0f; _beatInFlight = false; _beatSeq = 0; _epoch = 0;
        }

        /// <summary>自检专用：撤掉注入/泵并清空全部静态态，回到「未加载配置」的出厂状态。</summary>
        public static void ResetForTest()
        {
            TeardownPump();
            _config = null; _configTried = false;
            _session = null; _transport = null;
            _injected = false; _injectedDevId = null; _resolvedDevId = null;
            _clock = 0f; _nextBeatAt = 0f; _beatInFlight = false; _beatSeq = 0; _epoch = 0;
        }

        /// <summary>自检专用：手动驱动泵一拍（排空假传输队列 + 心跳调度）。<paramref name="deltaSeconds"/> = 推进的虚拟秒数。</summary>
        public static void PumpForTest(float deltaSeconds = 0f)
        {
            OnPumpUpdate(deltaSeconds);
        }

        static bool IsReservedOp(string op)
        {
            if (string.IsNullOrEmpty(op)) return false;
            string o = op.Trim();
            return o.StartsWith("account.", StringComparison.OrdinalIgnoreCase)
                || o.StartsWith("session.", StringComparison.OrdinalIgnoreCase)
                || o.StartsWith("presence.", StringComparison.OrdinalIgnoreCase);
        }

        static void TeardownPump()
        {
            var p = _pump;
            _pump = null;
            if (p != null)
            {
                try
                {
                    if (p.gameObject != null)
                    {
                        p.gameObject.SetActive(false);                         // 先停 Update，Destroy 延后到帧末也不会再跑一拍
                        if (Application.isPlaying) UnityEngine.Object.Destroy(p.gameObject);
                    }
                }
                catch (Exception) { }
            }
        }

        // ============================================================ 内部：配置 / 泵 / 安装 id

        static void EnsureConfigLoaded()
        {
            if (_configTried && _config != null) return;
            _config = SocialCloudConfig.FromEnvironment();
            _configTried = true;
            if (_config.FlagOn && !_config.Enabled && !string.IsNullOrEmpty(_config.ConfigError))
                Debug.LogWarning(LogPrefix + "disabled: invalid config (" + _config.ConfigError + ")");
        }

        static void EnsurePump()
        {
            if (_session == null) _session = new SocialCloudSession();
            if (_transport == null) _transport = new HttpSocialCloudTransport();
            if (_pump == null && Application.isPlaying)
            {
                var go = new GameObject("[WF] SocialCloudRuntime");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _pump = go.AddComponent<SocialCloudRuntime>();
            }
        }

        static bool EnsureReady(out SocialCloudResult failure)
        {
            failure = null;
            EnsureConfigLoaded();
            var cfg = _config;
            if (cfg == null || !cfg.Enabled)
            {
                string err = cfg != null && !string.IsNullOrEmpty(cfg.ConfigError) ? cfg.ConfigError : "disabled";
                failure = LocalFailure(SocialCloudCodes.Disabled, err, 0);
                return false;
            }
            if (_session == null) _session = new SocialCloudSession();
            if (_transport == null)
            {
                if (_injected) { failure = LocalFailure(SocialCloudCodes.NotInstalled, "transport not installed", 0); return false; }
                _transport = new HttpSocialCloudTransport();
            }
            if (_pump == null && !_injected && Application.isPlaying)
            {
                try { EnsurePump(); }
                catch (Exception e) { Debug.LogWarning(LogPrefix + "pump create failed: " + e.GetType().Name); }
            }
            return true;
        }

        /// <summary>安装 id：env 覆盖优先；否则（仅在启用后第一次真正需要时）取 PlayerPrefs 里的随机 GUID（无则生成并保存）；
        /// 批处理/异常时退回本进程随机 GUID。⛔ 不读任何硬件号；原值不进日志。</summary>
        static string ResolveDevId()
        {
            if (_config != null && !string.IsNullOrEmpty(_config.DevOverride)) return _config.DevOverride;
            if (_injected) return string.IsNullOrEmpty(_injectedDevId) ? "test-installation" : _injectedDevId;
            if (!string.IsNullOrEmpty(_resolvedDevId)) return _resolvedDevId;
            try
            {
                if (Application.isBatchMode)
                {
                    _resolvedDevId = "proc-" + Guid.NewGuid().ToString("N");
                    return _resolvedDevId;
                }
                string v = PlayerPrefs.GetString(DevPrefsKey, "");
                if (string.IsNullOrEmpty(v) || v.Length < 16)
                {
                    v = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(DevPrefsKey, v);
                    PlayerPrefs.Save();
                }
                _resolvedDevId = v;
                return _resolvedDevId;
            }
            catch (Exception)
            {
                _resolvedDevId = "proc-" + Guid.NewGuid().ToString("N");
                return _resolvedDevId;
            }
        }

        // ============================================================ 内部：认证

        static void StartAuth(string op, string name, string password, bool guestOp, Action<SocialCloudResult> callback)
        {
            try
            {
                SocialCloudResult fail;
                if (!EnsureReady(out fail)) { Deliver(callback, fail); return; }
                var s = _session;
                var before = s.Mode;
                string reject;
                if (!s.TryBeginAuth(out reject))
                {
                    string err = reject == SocialCloudCodes.Busy ? "auth request already in flight" : "already online; logout first";
                    Deliver(callback, LocalFailure(reject, err, 0));
                    return;
                }
                _epoch++;
                int epoch = _epoch;
                _beatInFlight = false;
                _nextBeatAt = _clock;

                string url = _config.EndpointForOp(op);
                if (string.IsNullOrEmpty(url))
                {
                    s.FailAuthSemantic("invalid_config", 0);
                    Deliver(callback, LocalFailure(SocialCloudCodes.Disabled, "endpoint unavailable", 0));
                    return;
                }

                string dev = ResolveDevId();
                string body;
                if (op == SocialCloudOps.AccountRegister)
                    body = JsonUtility.ToJson(new AccountRegisterRequest { name = name ?? "", password = password ?? "", dev = dev, guestPid = null });
                else if (op == SocialCloudOps.AccountLogin)
                    body = JsonUtility.ToJson(new AccountLoginRequest { name = name ?? "", password = password ?? "", dev = dev });
                else
                    body = JsonUtility.ToJson(new AccountGuestRequest { dev = dev, guestPid = null });

                LogTransition(op, before);
                var req = new SocialCloudHttpRequest { Url = url, Session = null, JsonBody = body, TimeoutMs = _config.TimeoutMs };
                _transport.Post(req, delegate(SocialCloudHttpResponse resp) { HandleAuthResponse(op, guestOp, epoch, resp, callback); });
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "auth dispatch failed: " + e.GetType().Name);
                if (_session != null && _session.Mode == SocialCloudMode.Connecting) _session.FailAuthSemantic(SocialCloudCodes.InternalError, 0);
                Deliver(callback, LocalFailure(SocialCloudCodes.InternalError, "auth dispatch failed", 0));
            }
        }

        static void HandleAuthResponse(string op, bool guestOp, int epoch, SocialCloudHttpResponse resp, Action<SocialCloudResult> callback)
        {
            if (epoch != _epoch || _session == null || _session.Mode != SocialCloudMode.Connecting)
            {
                Deliver(callback, ResultFromSession(false, SocialCloudCodes.Cancelled, "cancelled", resp != null ? resp.Status : 0, false, ""));
                return;
            }
            var s = _session;
            var before = s.Mode;                       // Connecting
            SocialCloudEnvelope env; string code, error;
            int status = resp != null ? resp.Status : 0;
            var kind = Classify(resp, out env, out code, out error);

            if (kind == ResponseKind.Success)
            {
                bool parsed;
                var r = ParseAuthResponse(resp.Body, out parsed);
                if (!parsed || r == null || !r.ok) { AuthDegrade(SocialCloudCodes.MalformedResponse, status, "malformed auth response", callback); return; }
                string state = (r.state ?? "").Trim().ToLowerInvariant();
                if (state == "pending" || state == "pending_approval")
                {
                    s.CompleteAuthPending(r, status);
                    LogTransition(op + " pending", before);
                    string err = string.IsNullOrEmpty(r.error) ? "account pending approval" : r.error;
                    Deliver(callback, ResultFromSession(false, SocialCloudCodes.Pending, err, status, true, ""));
                    return;
                }
                // 🆕 会话462（照原版离线 PC）：注册被自动批准（active）只是注册成功，**不自动登录、不安装会话**。
                // 原版提示玩家自己点「切换账户」用新账号登录；这里留 Success=true 给 UI 提示成功，State="active" 便于区分。
                if (!guestOp && op == SocialCloudOps.AccountRegister)
                {
                    s.CompleteRegisterOnly(r, status);
                    _beatInFlight = false;
                    _epoch++;                     // 使任何旧世代心跳/回调失效；无令牌、不心跳
                    Debug.Log(LogPrefix + "account.register active(register-only)：未登录、未安装会话，等待玩家自行登录 pid=" + (r.pid ?? ""));
                    var rr = ResultFromSession(true, "", "", status, false, "");
                    rr.State = "active";
                    rr.Pid = r.pid ?? "";
                    rr.Name = r.name ?? "";
                    rr.IsGuest = false;
                    Deliver(callback, rr);
                    return;
                }
                if (string.IsNullOrEmpty(r.sess))
                {
                    AuthDegrade(SocialCloudCodes.MalformedResponse, status, "auth response missing sess", callback);
                    return;
                }
                s.CompleteAuthSuccess(r, guestOp, status);
                _beatInFlight = false;
                _nextBeatAt = _clock;                   // 下一次泵拍立即发首条 presence.beat
                LogTransition(op, before);
                // ⛔ 成功响应原文里有 sess 令牌 ⇒ 不进结果对象（ResponseJson 留空）；身份字段走 Pid/Name/ExpiresAt/IsGuest。
                Deliver(callback, ResultFromSession(true, "", "", status, false, ""));
                return;
            }
            if (kind == ResponseKind.Unauthorized)
            {
                s.ApplyUnauthorized(code, 401);
                _beatInFlight = false;
                _epoch++;
                LogTransition(op + " unauthorized", before);
                Deliver(callback, ResultFromSession(false, code, error, 401, false, BodyOrEmpty(resp)));
                return;
            }
            if (kind == ResponseKind.Semantic)
            {
                // 服务端实况（social_v2.py `_account_login_locked`）：待审批账号登录回 HTTP 403 {code:"account_pending"}。
                // 这不是「密码错」而是一个明确的账号状态 ⇒ 进入 PendingApproval（无令牌、不心跳、不算在线），错误码原样上交。
                if (op == SocialCloudOps.AccountLogin && string.Equals(code, "account_pending", StringComparison.OrdinalIgnoreCase))
                {
                    var pr = new SocialCloudAuthResponse { ok = true, code = code, error = error, state = "pending", pid = s.Pid, name = s.Name };
                    s.CompleteAuthPending(pr, status);
                    LogTransition(op + " pending", before);
                    Deliver(callback, ResultFromSession(false, code, string.IsNullOrEmpty(error) ? "account pending approval" : error, status, true, BodyOrEmpty(resp)));
                    return;
                }
                s.FailAuthSemantic(code, status);
                LogTransition(op + " rejected", before);
                Deliver(callback, ResultFromSession(false, code, error, status, false, BodyOrEmpty(resp)));
                return;
            }
            // ServerError / Malformed / Transport / UnexpectedStatus → 降级回退
            AuthDegrade(code, status, error, callback);
        }

        static void AuthDegrade(string code, int status, string error, Action<SocialCloudResult> callback)
        {
            var s = _session;
            var before = s != null ? s.Mode : SocialCloudMode.OfflineGuest;
            if (s != null) s.FailToDegraded(code, status, true);
            _beatInFlight = false;
            LogTransition("degraded", before);
            Deliver(callback, ResultFromSession(false, code, error, status, false, ""));
        }

        // ============================================================ 内部：带令牌的会话 op（Refresh / WhoAmI）

        static void StartSessionOp(string op, bool isRefresh, Action<SocialCloudResult> callback)
        {
            try
            {
                SocialCloudResult fail;
                if (!EnsureReady(out fail)) { Deliver(callback, fail); return; }
                var s = _session;
                if (s.Mode == SocialCloudMode.Connecting) { Deliver(callback, LocalFailure(SocialCloudCodes.Busy, "auth request in flight", 0)); return; }
                if (!s.HasToken || !(s.IsOnline || s.Mode == SocialCloudMode.DegradedOffline))
                {
                    Deliver(callback, LocalFailure(SocialCloudCodes.NotAuthenticated, s.IsPending ? "account pending approval" : "no session", 0));
                    return;
                }
                string url = _config.EndpointForOp(op);
                if (string.IsNullOrEmpty(url)) { Deliver(callback, LocalFailure(SocialCloudCodes.Disabled, "endpoint unavailable", 0)); return; }
                int epoch = _epoch;
                var req = new SocialCloudHttpRequest { Url = url, Session = s.Token, JsonBody = "{}", TimeoutMs = _config.TimeoutMs };
                _transport.Post(req, delegate(SocialCloudHttpResponse resp) { HandleSessionOpResponse(op, isRefresh, epoch, resp, callback); });
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "session op dispatch failed: " + e.GetType().Name);
                Deliver(callback, LocalFailure(SocialCloudCodes.InternalError, "dispatch failed", 0));
            }
        }

        static void HandleSessionOpResponse(string op, bool isRefresh, int epoch, SocialCloudHttpResponse resp, Action<SocialCloudResult> callback)
        {
            if (epoch != _epoch || _session == null || !_session.HasToken || !(_session.IsOnline || _session.Mode == SocialCloudMode.DegradedOffline))
            {
                Deliver(callback, ResultFromSession(false, SocialCloudCodes.Cancelled, "cancelled", resp != null ? resp.Status : 0, false, ""));
                return;
            }
            var s = _session;
            var before = s.Mode;                        // 以响应到达时的实际状态为准（在途期间可能被心跳失败降级过）
            SocialCloudEnvelope env; string code, error;
            int status = resp != null ? resp.Status : 0;
            var kind = Classify(resp, out env, out code, out error);
            if (kind == ResponseKind.Success)
            {
                bool parsed;
                var r = ParseAuthResponse(resp.Body, out parsed);
                if (!parsed || r == null || !r.ok) { DegradeKeepToken(SocialCloudCodes.MalformedResponse, status, "malformed session response", callback); return; }
                if (isRefresh)
                {
                    if (string.IsNullOrEmpty(r.sess)) { DegradeKeepToken(SocialCloudCodes.MalformedResponse, status, "refresh response missing sess", callback); return; }
                    string oldToken = s.Token;
                    s.ApplyRefreshSuccess(r, status);
                    if (!string.Equals(oldToken, s.Token, StringComparison.Ordinal)) _epoch++;   // 令牌轮换 ⇒ 旧令牌的在途回调作废
                    _beatInFlight = false;
                    _nextBeatAt = _clock;
                }
                else
                {
                    s.ApplyWhoAmISuccess(r, status);
                    if (!SocialCloudModes.IsOnline(before)) { _beatInFlight = false; _nextBeatAt = _clock; }
                }
                LogTransition(op, before);
                // ⛔ Refresh/WhoAmI 的成功响应可能含 sess（refresh 必有）⇒ 同样不把原文放进结果对象。
                Deliver(callback, ResultFromSession(true, "", "", status, false, ""));
                return;
            }
            if (kind == ResponseKind.Unauthorized)
            {
                GoUnauthorized(code, 401, op, before);
                Deliver(callback, ResultFromSession(false, code, error, 401, false, BodyOrEmpty(resp)));
                return;
            }
            if (kind == ResponseKind.Semantic)
            {
                s.NoteSemanticError(code, status);
                Debug.LogWarning(LogPrefix + op + " rejected code=" + code + " http=" + status);
                Deliver(callback, ResultFromSession(false, code, error, status, false, BodyOrEmpty(resp)));
                return;
            }
            DegradeKeepToken(code, status, error, callback);
        }

        static void DegradeKeepToken(string code, int status, string error, Action<SocialCloudResult> callback)
        {
            var s = _session;
            var before = s != null ? s.Mode : SocialCloudMode.OfflineGuest;
            if (s != null) s.FailToDegraded(code, status, true);
            _beatInFlight = false;
            LogTransition("degraded", before);
            Deliver(callback, ResultFromSession(false, code, error, status, false, ""));
        }

        static void GoUnauthorized(string code, int httpStatus, string tag, SocialCloudMode before)
        {
            var s = _session;
            if (s != null) s.ApplyUnauthorized(code, httpStatus);
            _beatInFlight = false;
            _epoch++;
            LogTransition(tag + " unauthorized", before);
        }

        // ============================================================ 内部：通用带令牌 op（后续 Stage 功能桥）

        static void HandleGenericResponse(string op, int epoch, SocialCloudHttpResponse resp, Action<SocialCloudResult> callback)
        {
            if (epoch != _epoch || _session == null)
            {
                Deliver(callback, ResultFromSession(false, SocialCloudCodes.Cancelled, "cancelled", resp != null ? resp.Status : 0, false, ""));
                return;
            }
            var s = _session;
            var before = s.Mode;
            SocialCloudEnvelope env; string code, error;
            int status = resp != null ? resp.Status : 0;
            var kind = Classify(resp, out env, out code, out error);

            if (kind == ResponseKind.Success)
            {
                if (s.IsOnline) s.NoteSuccess(status);
                Deliver(callback, ResultFromSession(true, "", "", status, false, BodyOrEmpty(resp)));
                return;
            }
            if (kind == ResponseKind.Unauthorized)
            {
                GoUnauthorized(code, 401, op, before);
                Deliver(callback, ResultFromSession(false, code, error, 401, false, BodyOrEmpty(resp)));
                return;
            }
            if (kind == ResponseKind.Semantic)
            {
                s.NoteSemanticError(code, status);
                Debug.LogWarning(LogPrefix + op + " rejected code=" + code + " http=" + status);
                Deliver(callback, ResultFromSession(false, code, error, status, false, BodyOrEmpty(resp)));
                return;
            }
            DegradeKeepToken(code, status, error, callback);
        }

        // ============================================================ 内部：presence 心跳

        static void TickBeat()
        {
            var s = _session;
            if (s == null || _config == null || !_config.Enabled) return;
            if (!s.IsOnline || !s.HasToken) return;
            if (_beatInFlight) return;
            if (_clock < _nextBeatAt) return;
            string url = _config.EndpointForOp(SocialCloudOps.PresenceBeat);
            if (string.IsNullOrEmpty(url)) return;

            int epoch = _epoch;
            string body;
            try
            {
                body = JsonUtility.ToJson(new PresenceBeatRequest { profile = BuildProfile() });
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "presence profile serialize failed: " + e.GetType().Name);
                return;   // 下一拍再试（不算心跳失败，不影响在线态）
            }
            _beatInFlight = true;
            int beatSeq = ++_beatSeq;
            var req = new SocialCloudHttpRequest { Url = url, Session = s.Token, JsonBody = body, TimeoutMs = _config.TimeoutMs };
            try
            {
                _transport.Post(req, delegate(SocialCloudHttpResponse resp) { HandleBeatResponse(epoch, beatSeq, resp); });
            }
            catch (Exception e)
            {
                if (epoch == _epoch && _beatInFlight)
                {
                    _beatInFlight = false;
                    var before = s.Mode;
                    s.FailToDegraded(SocialCloudCodes.Network, 0, true);
                    LogTransition("presence.beat dispatch failed (" + e.GetType().Name + ")", before);
                }
            }
        }

        static void HandleBeatResponse(int epoch, int beatSeq, SocialCloudHttpResponse resp)
        {
            if (epoch != _epoch || _session == null) return;     // 旧世代（已登出/换号/401/换令牌）⇒ 静默作废
            if (beatSeq != _beatSeq) return;                     // 旧一拍（已被取消/重启的新拍取代）⇒ 静默作废
            var s = _session;
            if (!_beatInFlight) return;
            _beatInFlight = false;
            if (!s.IsOnline) return;                             // 期间已降级/离线

            int status = resp != null ? resp.Status : 0;
            SocialCloudEnvelope env; string code, error;
            var kind = Classify(resp, out env, out code, out error);
            if (kind == ResponseKind.Success)
            {
                s.NoteBeatSuccess(status);
                _nextBeatAt = _clock + (_config.HeartbeatMs / 1000f);
                Debug.Log(LogPrefix + "presence.beat #" + s.BeatCount + " ok");
                return;
            }
            var before = s.Mode;
            if (kind == ResponseKind.Unauthorized)
            {
                GoUnauthorized(code, 401, SocialCloudOps.PresenceBeat, before);
                return;
            }
            // 心跳被语义拒绝 / 5xx / 畸形 / 传输失败：本地回退，令牌保留仅用于 Refresh/WhoAmI/重新认证，心跳停止。
            s.FailToDegraded(code, status, true);
            _beatInFlight = false;
            _nextBeatAt = _clock;
            LogTransition("presence.beat failed", before);
        }

        /// <summary>取公开显示资料（只在主线程调用）：名字 / 头像 id / 头衔 id / 边框 id。各项独立 try —— 任一项取不到就留空串，不影响其它项与心跳。
        /// ⛔ 只读 ProfileData 公开字段，不写任何存档、不含 pid/dev。</summary>
        static SocialCloudProfileDto BuildProfile()
        {
            var p = new SocialCloudProfileDto { name = "", avatarId = "", titleId = "", borderId = "" };
            try { string n = ProfileData.PlayerName; if (!string.IsNullOrEmpty(n)) p.name = n; } catch (Exception) { }
            try
            {
                int ai = ProfileData.AvatarIndex;
                var av = ProfileData.Avatars;
                if (av != null && ai >= 0 && ai < av.Count && av[ai] != null) p.avatarId = av[ai].Id ?? "";
            }
            catch (Exception) { }
            try
            {
                int ti = ProfileData.TitleIndex;
                var tt = ProfileData.Titles;
                if (tt != null && ti >= 0 && ti < tt.Count && tt[ti] != null) p.titleId = tt[ti].Id ?? "";
            }
            catch (Exception) { }
            try
            {
                var b = ProfileData.EquippedBorder;
                if (b != null) p.borderId = b.id ?? "";
            }
            catch (Exception) { }
            return p;
        }

        // ============================================================ 内部：响应分类 / 解析 / 结果构造 / 日志

        enum ResponseKind { Success, Unauthorized, Semantic, ServerError, Malformed, Transport, UnexpectedStatus }

        /// <summary>把原始 HTTP 结果分成：成功 / 401 / 语义拒绝（4xx 或 2xx 的 ok:false）/ 5xx / 畸形 / 传输失败（含超时）/ 意外状态。</summary>
        static ResponseKind Classify(SocialCloudHttpResponse resp, out SocialCloudEnvelope env, out string code, out string error)
        {
            env = null; code = ""; error = "";
            if (resp == null) { code = SocialCloudCodes.Network; error = code; return ResponseKind.Transport; }
            int st = resp.Status;
            if (st <= 0)
            {
                code = string.Equals(resp.ErrorCode, SocialCloudCodes.Timeout, StringComparison.OrdinalIgnoreCase)
                    ? SocialCloudCodes.Timeout : SocialCloudCodes.Network;
                error = code;
                return ResponseKind.Transport;
            }
            string body = resp.Body ?? "";
            bool parsed = TryParseEnvelope(body, out env);
            string srvCode = parsed && env != null && !string.IsNullOrEmpty(env.code) ? env.code : "";
            string srvErr = parsed && env != null && !string.IsNullOrEmpty(env.error) ? env.error : "";

            if (st == 401) { code = srvCode.Length > 0 ? srvCode : SocialCloudCodes.Unauthorized; error = srvErr; return ResponseKind.Unauthorized; }
            if (st >= 500) { code = srvCode.Length > 0 ? srvCode : SocialCloudCodes.ServerError; error = srvErr; return ResponseKind.ServerError; }
            if (st >= 400)
            {
                code = srvCode.Length > 0 ? srvCode : ("http_" + st.ToString(CultureInfo.InvariantCulture));
                error = srvErr;
                return ResponseKind.Semantic;
            }
            if (st < 200 || st >= 300)
            {
                code = srvCode.Length > 0 ? srvCode : ("http_" + st.ToString(CultureInfo.InvariantCulture));
                error = srvErr;
                return ResponseKind.UnexpectedStatus;
            }
            if (!parsed) { code = SocialCloudCodes.MalformedResponse; error = "response is not a valid envelope"; return ResponseKind.Malformed; }
            if (env.ok) return ResponseKind.Success;
            if (srvCode.Length == 0) { code = SocialCloudCodes.MalformedResponse; error = "error envelope missing code"; return ResponseKind.Malformed; }
            code = srvCode; error = srvErr;
            return ResponseKind.Semantic;
        }

        static bool TryParseEnvelope(string body, out SocialCloudEnvelope env)
        {
            env = null;
            if (string.IsNullOrEmpty(body)) return false;
            string t = body.TrimStart();
            if (t.Length == 0 || t[0] != '{') return false;
            if (!HasOkKey(t)) return false;
            try { env = JsonUtility.FromJson<SocialCloudEnvelope>(body); }
            catch (Exception) { env = null; return false; }
            return env != null;
        }

        /// <summary>JsonUtility 分不清「缺 ok 字段」与「ok:false」⇒ 先扫一遍是否真有 "ok" 键（后跟冒号）。</summary>
        static bool HasOkKey(string s)
        {
            int i = 0;
            while ((i = s.IndexOf("\"ok\"", i, StringComparison.Ordinal)) >= 0)
            {
                int j = i + 4;
                while (j < s.Length && (s[j] == ' ' || s[j] == '\t' || s[j] == '\r' || s[j] == '\n')) j++;
                if (j < s.Length && s[j] == ':') return true;
                i += 4;
            }
            return false;
        }

        /// <summary>解析认证类响应；若 expiresAt 的线上类型不是字符串导致强类型解析抛异常，退到不含 expiresAt 的同形 DTO 再解（不丢会话）。</summary>
        static SocialCloudAuthResponse ParseAuthResponse(string body, out bool ok)
        {
            ok = false;
            if (string.IsNullOrEmpty(body)) return null;
            try
            {
                var r = JsonUtility.FromJson<SocialCloudAuthResponse>(body);
                if (r != null) { ok = true; return r; }
            }
            catch (Exception) { }
            try
            {
                var n = JsonUtility.FromJson<SocialCloudAuthResponseNoExpiry>(body);
                if (n != null)
                {
                    ok = true;
                    return new SocialCloudAuthResponse
                    {
                        ok = n.ok, code = n.code, error = n.error, pid = n.pid, name = n.name,
                        sess = n.sess, expiresAt = "", guest = n.guest, state = n.state
                    };
                }
            }
            catch (Exception) { }
            return null;
        }

        static void LogTransition(string tag, SocialCloudMode before)
        {
            var s = _session;
            var after = s != null ? s.Mode : SocialCloudMode.OfflineGuest;
            string tail = "";
            if (s != null && !string.IsNullOrEmpty(s.LastErrorCode)) tail = " code=" + s.LastErrorCode + " http=" + s.LastHttpStatus;
            Debug.Log(LogPrefix + tag + ": " + SocialCloudModes.ToWire(before) + " -> " + SocialCloudModes.ToWire(after) + tail);
        }

        static string BodyOrEmpty(SocialCloudHttpResponse resp)
        {
            return resp != null && !string.IsNullOrEmpty(resp.Body) ? resp.Body : "";
        }

        static SocialCloudResult LocalFailure(string code, string error, int httpStatus)
        {
            var s = _session;
            bool active = _config != null && _config.Enabled && s != null;
            var mode = active ? s.Mode : SocialCloudMode.OfflineGuest;
            return new SocialCloudResult
            {
                Success = false,
                Code = code ?? "",
                Error = string.IsNullOrEmpty(error) ? (code ?? "") : error,
                HttpStatus = httpStatus,
                Mode = mode,
                ModeName = SocialCloudModes.ToWire(mode),
                Pid = active ? (s.Pid ?? "") : "",
                Name = active ? (s.Name ?? "") : "",
                State = active && s.IsPending ? "pending" : (active && s.IsOnline ? "active" : ""),
                ExpiresAt = active ? (s.ExpiresAt ?? "") : "",
                IsGuest = active && s.IsGuest,
                Pending = active && s.IsPending,
                ResponseJson = ""
            };
        }

        static SocialCloudResult ResultFromSession(bool success, string code, string error, int httpStatus, bool pending, string responseJson)
        {
            var s = _session;
            var mode = s != null ? s.Mode : SocialCloudMode.OfflineGuest;
            return new SocialCloudResult
            {
                Success = success,
                Code = code ?? "",
                Error = string.IsNullOrEmpty(error) ? (code ?? "") : error,
                HttpStatus = httpStatus,
                Mode = mode,
                ModeName = SocialCloudModes.ToWire(mode),
                Pid = s != null ? (s.Pid ?? "") : "",
                Name = s != null ? (s.Name ?? "") : "",
                State = s != null && s.IsPending ? "pending" : (s != null && s.IsOnline ? "active" : ""),
                ExpiresAt = s != null ? (s.ExpiresAt ?? "") : "",
                IsGuest = s != null && s.IsGuest,
                Pending = pending,
                ResponseJson = responseJson ?? ""
            };
        }

        static void Deliver(Action<SocialCloudResult> callback, SocialCloudResult result)
        {
            if (callback == null) return;
            try { callback(result); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "callback threw " + e.GetType().Name); }
        }
    }
}
