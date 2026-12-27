// SocialCloudCore_Assert.cs — 会话453 · 自建云社交增强 Stage 0：纯静态自检（配置解析 / 会话状态机 / 运行时回退）
//
// 🔶 自己设计（非原版 · 服务器相关）：断的是我们自己 `/__social` 客户端核心的口径，不是官方行为。
//
// 怎么跑：`SocialCloudCore_Assert.Run(sink)`（独立静态入口；Stage 0 未改任何既有宿主，主对话把它挂进需要的自检宿主即可）。
//   · 全程不联网：用 FakeTransport 注入 Scripted 响应或手动 Respond；不读 env（配置用 Dictionary 走 SocialCloudConfig.Parse）、
//     不建 GameObject、不碰 PlayerPrefs（InstallForTest 带 devId，绕开持久化）。
//   · 运行时组在 finally 里 SocialCloudRuntime.ResetForTest()，不把静态态漏给后续自检。
//   · 断的是：默认关闭零网络；非法配置拒绝；账号/会话/心跳请求形状；主线程队列（未 Pump 前回调不触发）；
//     400/403/409/2xx-ok:false 语义失败原样 code 且不算成功；401 清会话回 OfflineGuest；超时/5xx/畸形 → DegradedOffline 停心跳保令牌；
//     Refresh 轮换令牌恢复在线；注册/登录待审批 → PendingApproval 不心跳；云游客；Logout 后停拍；快照/结果不泄漏令牌或 dev。
using System;
using System.Collections.Generic;
using CardPresentation;
using UnityEngine;

public static class SocialCloudCore_Assert
{
    // ============================================================ 辅助

    static void Eq<X>(CheckSink s, X got, X want, string msg) { MenuCheck.Check(s, got, want, msg); }
    static void Ok(CheckSink s, bool c, string msg) { MenuCheck.True(s, c, msg); }
    static bool Has(string hay, string needle)
    {
        return !string.IsNullOrEmpty(hay) && hay.IndexOf(needle, StringComparison.Ordinal) >= 0;
    }

    sealed class FakeReply
    {
        public int Status;
        public string Body;
        public string ErrorCode;
    }

    sealed class FakeCall
    {
        public SocialCloudHttpRequest Request;
        public Action<SocialCloudHttpResponse> Callback;
    }

    /// <summary>假传输：Post 只记录并按 Scripted 队列把完成回调排进 _pending；只有 DrainMainThread（由 PumpForTest 驱动）才真正回调 ⇒ 模拟生产「后台完成 → 主线程排空」。</summary>
    sealed class FakeTransport : ISocialCloudTransport
    {
        public readonly List<FakeCall> Calls = new List<FakeCall>();
        public readonly Queue<FakeReply> Scripted = new Queue<FakeReply>();
        readonly Queue<Action> _pending = new Queue<Action>();
        public int DrainCalls;

        public void Script(int status, string body, string errorCode = "")
        {
            Scripted.Enqueue(new FakeReply { Status = status, Body = body ?? "", ErrorCode = errorCode ?? "" });
        }

        public void Post(SocialCloudHttpRequest request, Action<SocialCloudHttpResponse> onMainThread)
        {
            Calls.Add(new FakeCall { Request = request, Callback = onMainThread });
            if (Scripted.Count > 0)
            {
                var r = Scripted.Dequeue();
                _pending.Enqueue(delegate
                {
                    if (onMainThread != null)
                        onMainThread(new SocialCloudHttpResponse { Status = r.Status, Body = r.Body, ErrorCode = r.ErrorCode, Error = r.ErrorCode });
                });
            }
        }

        public void DrainMainThread()
        {
            DrainCalls++;
            int n = _pending.Count;            // 只排空本次进入时已在队列里的（新完成的留到下一拍，行为确定）
            for (int i = 0; i < n; i++) { var a = _pending.Dequeue(); a(); }
        }

        public FakeCall Last { get { return Calls[Calls.Count - 1]; } }

        public void Respond(int index, int status, string body, string errorCode = "")
        {
            var c = Calls[index];
            c.Callback(new SocialCloudHttpResponse { Status = status, Body = body ?? "", ErrorCode = errorCode ?? "", Error = errorCode ?? "" });
        }

        public void RespondLast(int status, string body, string errorCode = "")
        {
            Respond(Calls.Count - 1, status, body, errorCode);
        }
    }

    static SocialCloudConfig ConfigFrom(Dictionary<string, string> env)
    {
        return SocialCloudConfig.Parse(delegate(string k)
        {
            string v;
            return env != null && env.TryGetValue(k, out v) ? v : null;
        });
    }

    static Dictionary<string, string> Env(params string[] kv)
    {
        var d = new Dictionary<string, string>();
        for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
        return d;
    }

    static SocialCloudConfig EnabledConfig(string url = "http://127.0.0.1:1/t/pathtoken", string timeout = null, string heartbeat = null)
    {
        var d = Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, url);
        if (timeout != null) d[SocialCloudConfig.EnvTimeoutMs] = timeout;
        if (heartbeat != null) d[SocialCloudConfig.EnvHeartbeatMs] = heartbeat;
        return ConfigFrom(d);
    }

    // ============================================================ 测试用响应原文（按 social_v2.py 实际回包形状）

    const string LoginOkAlice =
        "{\"ok\":true,\"pid\":\"p-alice\",\"name\":\"alice\",\"state\":\"active\",\"guest\":false,\"sess\":\"SESS-SECRET-1\",\"expiresAt\":\"2027-01-01T00:00:00.000Z\",\"expiresAtEpoch\":1798761600,\"expiresAtMs\":1798761600000}";
    const string RefreshOkAlice =
        "{\"ok\":true,\"pid\":\"p-alice\",\"name\":\"alice\",\"state\":\"active\",\"guest\":false,\"sess\":\"SESS-SECRET-2\",\"expiresAt\":\"2027-01-01T00:00:00.000Z\",\"expiresAtEpoch\":1798761600,\"expiresAtMs\":1798761600000}";
    const string GuestOk =
        "{\"ok\":true,\"pid\":\"OFFLINE1234567890\",\"name\":\"Guest 1234\",\"state\":\"active\",\"guest\":true,\"sess\":\"SESS-GUEST-1\",\"expiresAt\":\"2027-01-01T00:00:00.000Z\",\"expiresAtEpoch\":1798761600,\"expiresAtMs\":1798761600000}";
    const string GuestWhoAmI =
        "{\"ok\":true,\"pid\":\"OFFLINE1234567890\",\"name\":\"Guest Renamed\",\"guest\":true,\"state\":\"active\"}";
    const string RegisterPendingJson =
        "{\"ok\":true,\"pid\":\"p-carol\",\"name\":\"carol\",\"state\":\"pending\",\"guest\":false,\"auto\":false,\"already\":false}";
    const string AccountPendingJson =
        "{\"ok\":false,\"code\":\"account_pending\",\"error\":\"account is pending approval\"}";
    const string BeatOkJson =
        "{\"ok\":true,\"serverTime\":1798761600000,\"serverTimeMs\":1798761600000,\"serverTimeIso\":\"2027-01-01T00:00:00.000Z\",\"online\":true,\"name\":\"alice\",\"profile\":{\"name\":\"alice\",\"avatarId\":\"\",\"titleId\":\"\",\"borderId\":\"\"}}";
    const string FriendsOkJson = "{\"ok\":true,\"friends\":[],\"rev\":5,\"serverTime\":1798761600000,\"serverTimeIso\":\"2027-01-01T00:00:00.000Z\"}";
    const string TranslateUnavailableJson = "{\"ok\":false,\"code\":\"unavailable\",\"error\":\"translation provider is not configured\"}";
    const string ForbiddenJson = "{\"ok\":false,\"code\":\"not_in_alliance\",\"error\":\"Alliance channel requires alliance membership\"}";
    const string SessionExpiredJson = "{\"ok\":false,\"code\":\"session_expired\",\"error\":\"session has expired; login again\"}";
    const string BadCredsJson = "{\"ok\":false,\"code\":\"bad_credentials\",\"error\":\"invalid name or password\"}";
    const string NameTakenJson = "{\"ok\":false,\"code\":\"name_taken\",\"error\":\"name is already registered\"}";
    const string AccountRejectedJson = "{\"ok\":false,\"code\":\"account_rejected\",\"error\":\"account was rejected\"}";
    const string InternalErrorJson = "{\"ok\":false,\"code\":\"internal_error\",\"error\":\"internal error\"}";
    const string BadNameJson = "{\"ok\":false,\"code\":\"bad_name\",\"error\":\"invalid name\"}";

    // ============================================================ 入口

    public static void Run(CheckSink s)
    {
        MenuCheck.Section(s, "SocialCloud Stage0 · 配置解析（纯 env 字典，不联网）");
        RunConfig(s);
        MenuCheck.Section(s, "SocialCloud Stage0 · 会话状态机（纯内存）");
        RunSession(s);
        MenuCheck.Section(s, "SocialCloud Stage0 · 运行时（假传输，无网络/无 PlayerPrefs/无 GameObject）");
        try { RunRuntime(s); }
        finally { SocialCloudRuntime.ResetForTest(); }
    }

    // ============================================================ 配置

    static void RunConfig(CheckSink s)
    {
        var off = ConfigFrom(Env());
        Ok(s, !off.FlagOn && !off.Enabled, "env 全空 ⇒ 默认关闭");
        Eq(s, off.TimeoutMs, 8000, "默认超时 8000");
        Eq(s, off.HeartbeatMs, 10000, "默认心跳 10000");
        Eq(s, off.ConfigError, "", "默认无配置错误");

        string[] falsy = { "0", "false", "FALSE", "off", "no", "yes", "", "  ", "2", "on1" };
        bool allOff = true;
        foreach (var v in falsy)
        {
            var c = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, v, SocialCloudConfig.EnvUrl, "https://host/t/abc"));
            if (c.FlagOn || c.Enabled) allOff = false;
        }
        Ok(s, allOff, "开关只认 1/on/true：0/false/off/no/yes/空/2/on1 全关");

        string[] truthy = { "1", "on", "ON", "true", "True", "  TRUE  " };
        bool allOn = true;
        foreach (var v in truthy)
        {
            var c = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, v, SocialCloudConfig.EnvUrl, "https://host/t/abc/"));
            if (!(c.FlagOn && c.Enabled && c.BaseUrl == "https://host/t/abc")) allOn = false;
        }
        Ok(s, allOn, "开关 1/on/true（忽略大小写/首尾空白）⇒ 启用，基址去末尾 '/'");

        var noUrl = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1"));
        Ok(s, noUrl.FlagOn && !noUrl.Enabled && noUrl.ConfigError == "base_url_missing", "开了但无基址 ⇒ base_url_missing");
        var blankUrl = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "   "));
        Ok(s, !blankUrl.Enabled && blankUrl.ConfigError == "base_url_missing", "空白基址 ⇒ base_url_missing");
        var ftp = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "ftp://host/t/abc"));
        Ok(s, !ftp.Enabled && ftp.ConfigError == "base_url_scheme", "非 http(s) ⇒ base_url_scheme");
        var plainRemote = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "http://example.com:8080/t/abc"));
        Ok(s, !plainRemote.Enabled && plainRemote.ConfigError == "base_url_plain_http", "明文 http 非回环 ⇒ base_url_plain_http");
        var plainOther127 = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "http://127.0.0.2:8765/t/abc"));
        Ok(s, !plainOther127.Enabled && plainOther127.ConfigError == "base_url_plain_http", "明文 http 127.0.0.2 不算回环 ⇒ 拒绝");
        var query = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "https://host/t/abc?x=1"));
        Ok(s, !query.Enabled && query.ConfigError == "base_url_query", "基址带查询 ⇒ base_url_query");
        var userinfo = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "https://user:pw@host/t/abc"));
        Ok(s, !userinfo.Enabled && userinfo.ConfigError == "base_url_userinfo", "基址带用户信息 ⇒ base_url_userinfo");

        var loop4 = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "http://127.0.0.1:8765/t/abc/"));
        Ok(s, loop4.Enabled && loop4.BaseUrl == "http://127.0.0.1:8765/t/abc", "回环 127.0.0.1 允许明文 http 且去尾斜杠");
        var loopName = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "http://localhost:8765/t/abc"));
        Ok(s, loopName.Enabled, "回环 localhost 允许明文 http");
        var loop6 = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "http://[::1]:8765/t/abc/"));
        Ok(s, loop6.Enabled && loop6.BaseUrl == "http://[::1]:8765/t/abc", "回环 ::1 允许明文 http 且去尾斜杠");
        var httpsRemote = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "https://social.example.test/t/tok123"));
        Ok(s, httpsRemote.Enabled && httpsRemote.BaseUrl == "https://social.example.test/t/tok123", "https 远端允许");

        Eq(s, httpsRemote.EndpointForOp(SocialCloudOps.AccountLogin), "https://social.example.test/t/tok123/__social?op=account.login", "EndpointForOp = base + /__social?op=");
        Eq(s, httpsRemote.EndpointForOp(SocialCloudOps.AllianceCancelInvite), "https://social.example.test/t/tok123/__social?op=alliance.cancelInvite", "op 大写 Invite 保持原样");
        Eq(s, httpsRemote.DescribeEndpointForLog(), "https://social.example.test", "日志端点只写 scheme://authority（不含路径令牌）");
        Ok(s, !Has(httpsRemote.DescribeEndpointForLog(), "tok123"), "日志端点不含令牌路径");
        Ok(s, off.EndpointForOp(SocialCloudOps.AccountLogin) == null, "关闭时 EndpointForOp = null");

        var clamped = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "https://host/t/a",
            SocialCloudConfig.EnvTimeoutMs, "999", SocialCloudConfig.EnvHeartbeatMs, "100"));
        Ok(s, clamped.TimeoutMs == 1000 && clamped.HeartbeatMs == 2000, "数值下夹：timeout 999→1000，heartbeat 100→2000");
        var clampedHi = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "https://host/t/a",
            SocialCloudConfig.EnvTimeoutMs, "999999", SocialCloudConfig.EnvHeartbeatMs, "999999"));
        Ok(s, clampedHi.TimeoutMs == 30000 && clampedHi.HeartbeatMs == 25000, "数值上夹：timeout→30000，heartbeat→25000");
        var badNum = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "https://host/t/a",
            SocialCloudConfig.EnvTimeoutMs, "abc", SocialCloudConfig.EnvHeartbeatMs, "12.5"));
        Ok(s, badNum.TimeoutMs == 8000 && badNum.HeartbeatMs == 10000, "非数字 ⇒ 回默认 8000/10000");
        var midNum = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "https://host/t/a",
            SocialCloudConfig.EnvTimeoutMs, " 5000 ", SocialCloudConfig.EnvHeartbeatMs, "3000", SocialCloudConfig.EnvDev, " dev-xyz "));
        Ok(s, midNum.TimeoutMs == 5000 && midNum.HeartbeatMs == 3000 && midNum.DevOverride == "dev-xyz", "区间内原值生效 + dev 覆盖 trim");
    }

    // ============================================================ 会话状态机

    static void RunSession(CheckSink s)
    {
        var a = new SocialCloudSession();
        Ok(s, a.Mode == SocialCloudMode.OfflineGuest && !a.IsOnline && !a.HasToken && a.BeatCount == 0 && a.LastErrorCode == "", "新会话 = OfflineGuest，无令牌无心跳");
        string reject;
        Ok(s, a.TryBeginAuth(out reject) && a.Mode == SocialCloudMode.Connecting && reject == null, "TryBeginAuth ⇒ Connecting");
        string reject2;
        Ok(s, !a.TryBeginAuth(out reject2) && reject2 == "busy", "Connecting 中再次认证 ⇒ busy");
        a.CompleteAuthSuccess(new SocialCloudAuthResponse { ok = true, pid = "p1", name = "alice", sess = "TOK-A", expiresAt = "2027-01-01T00:00:00.000Z" }, false, 200);
        Ok(s, a.Mode == SocialCloudMode.OnlineRegistered && a.IsOnline && a.HasToken && !a.IsGuest && a.Pid == "p1" && a.Name == "alice" && a.ExpiresAt.StartsWith("2027-01-01"), "认证成功(guest:false) ⇒ OnlineRegistered");
        string reject3;
        Ok(s, !a.TryBeginAuth(out reject3) && reject3 == "already_online", "云在线时 TryBeginAuth ⇒ already_online");
        a.NoteBeatSuccess(200); a.NoteBeatSuccess(200);
        Ok(s, a.BeatCount == 2 && a.LastHttpStatus == 200 && a.LastErrorCode == "", "成功心跳 +2 且清错误");
        a.NoteSemanticError("not_in_alliance", 403);
        Ok(s, a.Mode == SocialCloudMode.OnlineRegistered && a.LastErrorCode == "not_in_alliance" && a.LastHttpStatus == 403 && a.BeatCount == 2, "语义错误只记码/状态，不改在线态与心跳数");
        a.ApplyUnauthorized("session_expired", 401);
        Ok(s, a.Mode == SocialCloudMode.OfflineGuest && !a.HasToken && a.Pid == "" && a.Name == "" && a.BeatCount == 0 && a.LastErrorCode == "session_expired" && a.LastHttpStatus == 401, "401 ⇒ 清令牌身份回 OfflineGuest，LastError=session_expired/401");

        // 云游客：响应 guest:true 或 guestOp 任一为真
        var g = new SocialCloudSession();
        g.TryBeginAuth(out reject);
        g.CompleteAuthSuccess(new SocialCloudAuthResponse { ok = true, pid = "OFFLINE0000000001", name = "Guest", sess = "TOK-G", guest = true }, false, 200);
        Ok(s, g.Mode == SocialCloudMode.OnlineCloudGuest && g.IsGuest && g.IsOnline && g.HasToken, "响应 guest:true ⇒ OnlineCloudGuest");
        var g2 = new SocialCloudSession();
        g2.TryBeginAuth(out reject);
        g2.CompleteAuthSuccess(new SocialCloudAuthResponse { ok = true, pid = "OFFLINE0000000002", name = "Guest2", sess = "TOK-G2", guest = false }, true, 200);
        Ok(s, g2.Mode == SocialCloudMode.OnlineCloudGuest && g2.IsGuest, "account.guest 成功即使响应未带 guest ⇒ OnlineCloudGuest");

        // 待审批：无令牌不在线不心跳；登录 account_pending 也走待审批
        var p = new SocialCloudSession();
        p.TryBeginAuth(out reject);
        p.CompleteAuthPending(new SocialCloudAuthResponse { ok = true, pid = "p2", name = "carol", state = "pending" }, 200);
        Ok(s, p.Mode == SocialCloudMode.PendingApproval && p.IsPending && !p.IsOnline && !p.HasToken && p.Pid == "p2" && p.BeatCount == 0, "Register pending ⇒ PendingApproval 无令牌");
        Ok(s, p.TryBeginAuth(out reject) && p.Mode == SocialCloudMode.Connecting, "PendingApproval 可再尝试登录");
        p.FailAuthSemantic("bad_credentials", 401);
        Ok(s, p.Mode == SocialCloudMode.PendingApproval && p.LastErrorCode == "bad_credentials" && p.LastHttpStatus == 401 && !p.HasToken, "待审批态认证语义失败 ⇒ 退回 PendingApproval（不丢待审批）");

        // 语义失败（从 OfflineGuest）
        var f = new SocialCloudSession();
        f.TryBeginAuth(out reject);
        f.FailAuthSemantic("name_taken", 409);
        Ok(s, f.Mode == SocialCloudMode.OfflineGuest && f.LastErrorCode == "name_taken" && f.LastHttpStatus == 409 && !f.HasToken, "认证 409 ⇒ 退回 OfflineGuest 记 name_taken/409");

        // 传输失败降级：有令牌保留，无令牌清身份；无令牌降级收到语义响应退回 OfflineGuest
        var d = new SocialCloudSession();
        d.TryBeginAuth(out reject);
        d.CompleteAuthSuccess(new SocialCloudAuthResponse { ok = true, pid = "p1", name = "alice", sess = "TOK-A" }, false, 200);
        d.FailToDegraded("timeout", 0, true);
        Ok(s, d.Mode == SocialCloudMode.DegradedOffline && !d.IsOnline && !d.IsPending && d.HasToken && d.Pid == "p1" && d.LastErrorCode == "timeout" && d.LastHttpStatus == 0, "在线超时 ⇒ DegradedOffline 保留令牌/身份/pid");
        string reject4; Ok(s, d.TryBeginAuth(out reject4) && d.Mode == SocialCloudMode.Connecting && d.HasToken, "降级态可重新认证（旧令牌暂留到出新结果）");
        d.ApplyRefreshSuccess(new SocialCloudAuthResponse { ok = true, pid = "p1", name = "alice", sess = "TOK-B", expiresAt = "2027-02-01T00:00:00.000Z", guest = false }, 200);
        Ok(s, d.Mode == SocialCloudMode.OnlineRegistered && d.HasToken && d.Pid == "p1" && d.BeatCount == 0 && d.ExpiresAt.StartsWith("2027-02-01") && d.LastErrorCode == "", "DegradedOffline + Refresh 成功 ⇒ 恢复 OnlineRegistered（新会话）");
        d.NoteBeatSuccess(200);
        Ok(s, d.BeatCount == 1, "恢复后心跳计数从 1 开始");

        var e = new SocialCloudSession();
        e.TryBeginAuth(out reject);
        e.FailToDegraded("network", 0, true);
        Ok(s, e.Mode == SocialCloudMode.DegradedOffline && !e.HasToken && e.Pid == "", "离线状态下登录网络失败 ⇒ DegradedOffline 无令牌");
        e.TryBeginAuth(out reject);
        e.FailAuthSemantic("bad_name", 400);
        Ok(s, e.Mode == SocialCloudMode.OfflineGuest && e.LastErrorCode == "bad_name" && e.LastHttpStatus == 400, "无令牌降级态→服务端语义响应 ⇒ 退回 OfflineGuest（不再挂降级）");

        var w = new SocialCloudSession();
        w.TryBeginAuth(out reject);
        w.CompleteAuthSuccess(new SocialCloudAuthResponse { ok = true, pid = "OFFLINE0000000003", name = "Guest", sess = "TOK-G3", guest = true }, true, 200);
        w.FailToDegraded("server_error", 503, true);
        w.ApplyWhoAmISuccess(new SocialCloudAuthResponse { ok = true, pid = "OFFLINE0000000003", name = "Guest Renamed", guest = true }, 200);
        Ok(s, w.Mode == SocialCloudMode.OnlineCloudGuest && w.IsGuest && w.Name == "Guest Renamed" && w.HasToken && w.BeatCount == 0, "云游客降级 + WhoAmI 成功 ⇒ 恢复 OnlineCloudGuest 并刷新名字");

        var lo = new SocialCloudSession();
        lo.TryBeginAuth(out reject);
        lo.CompleteAuthSuccess(new SocialCloudAuthResponse { ok = true, pid = "p1", name = "alice", sess = "TOK-A", guest = false }, false, 200);
        lo.NoteBeatSuccess(200); lo.NoteSemanticError("rate_limited", 429);
        lo.Logout();
        Ok(s, lo.Mode == SocialCloudMode.OfflineGuest && !lo.HasToken && lo.Pid == "" && lo.Name == "" && lo.BeatCount == 0 && lo.LastErrorCode == "" && lo.LastHttpStatus == 0, "Logout ⇒ OfflineGuest 清令牌/身份/计数/错误");
    }

    // ============================================================ 运行时（假传输）

    static void RunRuntime(CheckSink s)
    {
        const string Base = "http://127.0.0.1:1/t/pathtoken";
        const string Dev = "dev-install-0001";

        // ---- 1) 默认关闭：所有 API 同步失败 code=disabled，零网络、零回调丢失 ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(new SocialCloudConfig(), fake, Dev);
            SocialCloudResult r = null; int n = 0;
            SocialCloudRuntime.Register("alice", "pw", x => { r = x; n++; });
            Ok(s, n == 1 && r != null && !r.Success && r.Code == "disabled" && r.Mode == SocialCloudMode.OfflineGuest, "关闭：Register ⇒ 同步失败 code=disabled / OfflineGuest");
            r = null; SocialCloudRuntime.Login("alice", "pw", x => r = x);
            Ok(s, r != null && !r.Success && r.Code == "disabled", "关闭：Login ⇒ disabled");
            r = null; SocialCloudRuntime.CloudGuest(x => r = x);
            Ok(s, r != null && !r.Success && r.Code == "disabled", "关闭：CloudGuest ⇒ disabled");
            r = null; SocialCloudRuntime.Refresh(x => r = x);
            Ok(s, r != null && !r.Success && r.Code == "disabled", "关闭：Refresh ⇒ disabled");
            r = null; SocialCloudRuntime.WhoAmI(x => r = x);
            Ok(s, r != null && !r.Success && r.Code == "disabled", "关闭：WhoAmI ⇒ disabled");
            r = null; SocialCloudRuntime.Post(SocialCloudOps.FriendsList, "{}", x => r = x);
            Ok(s, r != null && !r.Success && r.Code == "disabled", "关闭：Post ⇒ disabled");
            SocialCloudRuntime.Logout();
            SocialCloudRuntime.PumpForTest(60f);   // 即便被驱动也不该有任何请求
            var st = SocialCloudRuntime.Status;
            Ok(s, !st.Enabled && st.Mode == "offline_guest" && !st.IsCloudOnline && !st.HasSession && st.BeatCount == 0, "关闭：快照 Enabled=false/offline_guest");
            Eq(s, fake.Calls.Count, 0, "关闭：全程零请求（含 Logout / 60s 泵）");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 2) 开了开关但配置非法：按 disabled 拒绝，零网络 ----
        {
            var fake = new FakeTransport();
            var cfg = ConfigFrom(Env(SocialCloudConfig.EnvEnabled, "1", SocialCloudConfig.EnvUrl, "http://example.com/t/x"));
            SocialCloudRuntime.InstallForTest(cfg, fake, Dev);
            SocialCloudResult r = null;
            SocialCloudRuntime.Register("a", "b", x => r = x);
            Ok(s, r != null && !r.Success && r.Code == "disabled" && r.Error == "base_url_plain_http" && fake.Calls.Count == 0, "非法配置：Register ⇒ disabled/base_url_plain_http 零网络");
            var st = SocialCloudRuntime.Status;
            Ok(s, !st.Enabled && st.ConfigError == "base_url_plain_http" && st.LastErrorCode == "base_url_plain_http" && st.Mode == "offline_guest", "非法配置：快照 Enabled=false ConfigError/LastErrorCode=base_url_plain_http");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 3) 登录 → 首拍心跳 → 周期心跳 → 通用 Post（成功/2xx ok:false/403）→ Logout ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig("http://127.0.0.1:1/t/pathtoken", null, "2000"), fake, Dev);
            fake.Script(200, LoginOkAlice);
            fake.Script(200, BeatOkJson);
            SocialCloudResult loginR = null; int loginCb = 0;
            SocialCloudRuntime.Login("alice", "pw-SECRET", x => { loginR = x; loginCb++; });
            Eq(s, fake.Calls.Count, 1, "Login 只发一个请求（不阻塞主线程）");
            var c0 = fake.Calls[0];
            Eq(s, c0.Request.Url, Base + "/__social?op=account.login", "Login URL = {base}/__social?op=account.login");
            Ok(s, string.IsNullOrEmpty(c0.Request.Session), "Login 不带会话头（PUBLIC op）");
            Eq(s, c0.Request.TimeoutMs, 8000, "请求超时取配置默认 8000");
            Ok(s, Has(c0.Request.JsonBody, "\"name\":\"alice\"") && Has(c0.Request.JsonBody, "\"password\":\"pw-SECRET\"") && Has(c0.Request.JsonBody, "\"dev\":\"" + Dev + "\""), "Login 请求体 {name,password,dev}");
            Ok(s, !Has(c0.Request.JsonBody, "sess"), "Login 请求体不含会话字段");
            Eq(s, loginCb, 0, "异步：主线程泵未排空前回调不触发");
            var stConn = SocialCloudRuntime.Status;
            Ok(s, stConn.Enabled && stConn.Mode == "connecting" && !stConn.IsCloudOnline && !stConn.HasSession && stConn.Pid == "", "Connecting 快照：未在线/无令牌/无 pid");
            SocialCloudResult busyR = null;
            SocialCloudRuntime.Login("bob", "pw", x => busyR = x);
            Ok(s, busyR != null && busyR.Code == "busy" && fake.Calls.Count == 1, "Connecting 中第二个认证调用 ⇒ busy 且零网络");

            SocialCloudRuntime.PumpForTest(0f);
            Eq(s, fake.DrainCalls, 1, "泵 Update 调传输 DrainMainThread");
            Eq(s, loginCb, 1, "泵排空后主线程回调恰好一次");
            Ok(s, loginR != null && loginR.Success && loginR.Code == "" && loginR.Mode == SocialCloudMode.OnlineRegistered && loginR.ModeName == "online_registered", "Login 成功 ⇒ Success / OnlineRegistered");
            Ok(s, loginR.Pid == "p-alice" && loginR.Name == "alice" && loginR.HttpStatus == 200 && !loginR.IsGuest && !loginR.Pending && loginR.State == "active", "Login 结果 pid/name/http200/非游客/active");
            Ok(s, loginR.ExpiresAt.StartsWith("2027-01-01") && !Has(loginR.ResponseJson, "SESS-SECRET-1"), "Login 结果带过期时刻、不带含 sess 的响应原文");

            Eq(s, fake.Calls.Count, 2, "登录成功后同一拍立即发首条 presence.beat");
            var b0 = fake.Calls[1];
            Eq(s, b0.Request.Url, Base + "/__social?op=presence.beat", "心跳 URL = {base}/__social?op=presence.beat");
            Eq(s, b0.Request.Session, "SESS-SECRET-1", "心跳带 X-WF-Session = 会话令牌");
            PresenceBeatRequest beatDto = null;
            try { beatDto = JsonUtility.FromJson<PresenceBeatRequest>(b0.Request.JsonBody); } catch (Exception) { }
            Ok(s, beatDto != null && beatDto.profile != null, "心跳体 {profile:{name,avatarId,titleId,borderId}} 可解析");
            Ok(s, !Has(b0.Request.JsonBody, "SESS-SECRET-1") && !Has(b0.Request.JsonBody, "pw-SECRET"), "心跳体不含令牌/密码");

            var stOn = SocialCloudRuntime.Status;
            Ok(s, stOn.Mode == "online_registered" && stOn.IsCloudOnline && stOn.HasSession && stOn.Pid == "p-alice" && stOn.Name == "alice" && stOn.BeatCount == 0 && stOn.LastHttpStatus == 200 && stOn.LastErrorCode == "", "在线快照（首拍未回：BeatCount=0，其余在线）");
            string snapJson = JsonUtility.ToJson(stOn);
            Ok(s, !Has(snapJson, "SESS-SECRET-1") && !Has(snapJson, Dev) && !Has(snapJson, "pathtoken"), "快照 JSON 不含令牌/安装 id/带令牌路径");

            SocialCloudResult alreadyR = null;
            SocialCloudRuntime.Login("bob", "pw", x => alreadyR = x);
            Ok(s, alreadyR != null && alreadyR.Code == "already_online" && fake.Calls.Count == 2, "云在线时再 Login ⇒ already_online 且零网络");

            SocialCloudRuntime.PumpForTest(0f);
            Eq(s, fake.Calls.Count, 2, "心跳在途：不叠加第二拍");
            var stBeat = SocialCloudRuntime.Status;
            Ok(s, stBeat.BeatCount == 1 && stBeat.LastHttpStatus == 200 && stBeat.LastErrorCode == "" && stBeat.IsCloudOnline, "首拍成功：BeatCount=1，LastHttpStatus=200");

            SocialCloudRuntime.PumpForTest(1.9f);
            Eq(s, fake.Calls.Count, 2, "未到 2000ms 心跳间隔不重发");
            SocialCloudRuntime.PumpForTest(0.2f);
            Eq(s, fake.Calls.Count, 3, "到 2000ms 间隔发第二拍");
            Eq(s, fake.Calls[2].Request.Url, Base + "/__social?op=presence.beat", "第二拍 presence.beat");
            Eq(s, fake.Calls[2].Request.Session, "SESS-SECRET-1", "第二拍仍用同一令牌");
            fake.RespondLast(200, BeatOkJson);
            Eq(s, SocialCloudRuntime.Status.BeatCount, 2, "第二拍成功：BeatCount=2");

            SocialCloudResult fr = null;
            SocialCloudRuntime.Post(SocialCloudOps.FriendsList, "{}", x => fr = x);
            Ok(s, fr == null && fake.Calls.Count == 4, "通用 Post 异步发出（假传输未排空）");
            var pc = fake.Calls[3];
            Eq(s, pc.Request.Url, Base + "/__social?op=friends.list", "Post URL op=friends.list");
            Eq(s, pc.Request.Session, "SESS-SECRET-1", "Post 自动带 X-WF-Session");
            Eq(s, pc.Request.JsonBody, "{}", "Post 体原样送出");
            fake.RespondLast(200, FriendsOkJson);
            Ok(s, fr != null && fr.Success && fr.Code == "" && fr.HttpStatus == 200 && fr.Mode == SocialCloudMode.OnlineRegistered, "Post 成功 ⇒ Success/OnlineRegistered");
            Ok(s, Has(fr.ResponseJson, "\"friends\":[]") && Has(fr.ResponseJson, "\"rev\":5"), "Post 成功把响应原文交回功能桥（ResponseJson）");

            SocialCloudResult tr = null;
            SocialCloudRuntime.Post(SocialCloudOps.ChatTranslate, "{\"messageId\":1,\"targetLang\":\"zh-CN\"}", x => tr = x);
            fake.RespondLast(200, TranslateUnavailableJson);
            Ok(s, tr != null && !tr.Success && tr.Code == "unavailable" && tr.Error == "translation provider is not configured" && tr.HttpStatus == 200 && tr.Mode == SocialCloudMode.OnlineRegistered, "200+ok:false ⇒ 语义失败 code=unavailable，不伪装成功、仍在线");
            var stSem = SocialCloudRuntime.Status;
            Ok(s, stSem.IsCloudOnline && stSem.BeatCount == 2 && stSem.LastErrorCode == "unavailable" && stSem.LastHttpStatus == 200, "语义失败：只记 LastErrorCode/HTTP，不降级不改 BeatCount");

            SocialCloudResult cr = null;
            SocialCloudRuntime.Post(SocialCloudOps.ChatSend, "{\"opId\":\"op-1\",\"channel\":\"Alliance\",\"text\":\"hi\"}", x => cr = x);
            fake.RespondLast(403, ForbiddenJson);
            Ok(s, cr != null && !cr.Success && cr.Code == "not_in_alliance" && cr.Error == "Alliance channel requires alliance membership" && cr.HttpStatus == 403 && cr.Mode == SocialCloudMode.OnlineRegistered, "403 ⇒ 语义失败原样 code=not_in_alliance，仍 OnlineRegistered");
            Ok(s, SocialCloudRuntime.Status.Mode == "online_registered" && SocialCloudRuntime.Status.LastErrorCode == "not_in_alliance" && SocialCloudRuntime.Status.HasSession, "403 不降级、不清会话");

            SocialCloudResult rsv = null; int beforeRsv = fake.Calls.Count;
            SocialCloudRuntime.Post(SocialCloudOps.AccountLogin, "{}", x => rsv = x);
            Ok(s, rsv != null && !rsv.Success && rsv.Code == "reserved_op" && fake.Calls.Count == beforeRsv, "通用 Post 拒绝账号/会话/在线状态类保留 op（reserved_op，零网络）");

            int beforeLogout = fake.Calls.Count;
            SocialCloudRuntime.Logout();
            Eq(s, fake.Calls.Count, beforeLogout + 1, "Logout 尽力发一发 presence.offline");
            var offCall = fake.Calls[fake.Calls.Count - 1];
            Eq(s, offCall.Request.Url, Base + "/__social?op=presence.offline", "登出通知 op=presence.offline");
            Eq(s, offCall.Request.Session, "SESS-SECRET-1", "登出通知带旧令牌");
            Eq(s, offCall.Request.JsonBody, "{}", "登出通知无参 {}");
            var stOut = SocialCloudRuntime.Status;
            Ok(s, stOut.Mode == "offline_guest" && !stOut.IsCloudOnline && !stOut.HasSession && stOut.Pid == "" && stOut.Name == "" && stOut.BeatCount == 0 && stOut.LastErrorCode == "" && stOut.LastHttpStatus == 0, "Logout 后快照：offline_guest / 无令牌 / 计数与错误清零");
            int afterLogout = fake.Calls.Count;
            SocialCloudRuntime.PumpForTest(30f);
            Eq(s, fake.Calls.Count, afterLogout, "Logout 后 30s 泵不再发任何心跳/请求");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 4) 注册待审批 + 待审批账号登录 ⇒ PendingApproval（无会话、不心跳） ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult rr = null; int n = 0;
            SocialCloudRuntime.Register("carol", "pw-carol", x => { rr = x; n++; });
            Eq(s, fake.Calls.Count, 1, "Register 发一个请求");
            var rc = fake.Calls[0];
            Eq(s, rc.Request.Url, Base + "/__social?op=account.register", "Register URL op=account.register");
            Ok(s, string.IsNullOrEmpty(rc.Request.Session), "Register 不带会话头");
            Ok(s, Has(rc.Request.JsonBody, "\"name\":\"carol\"") && Has(rc.Request.JsonBody, "\"password\":\"pw-carol\"") && Has(rc.Request.JsonBody, "\"dev\":\"" + Dev + "\""), "Register 体 {name,password,dev}");
            fake.RespondLast(200, RegisterPendingJson);
            Ok(s, n == 1 && rr != null && !rr.Success && rr.Pending && rr.Code == "pending" && rr.Mode == SocialCloudMode.PendingApproval && rr.ModeName == "pending_approval" && rr.State == "pending" && rr.Pid == "p-carol" && rr.Name == "carol" && rr.HttpStatus == 200 && !rr.IsGuest, "Register pending ⇒ Success=false, Pending=true, Code=pending, Mode=PendingApproval, pid/name 保留");
            var stp = SocialCloudRuntime.Status;
            Ok(s, stp.Mode == "pending_approval" && !stp.IsCloudOnline && !stp.HasSession && stp.Pid == "p-carol" && stp.BeatCount == 0, "待审批快照：pending_approval / 不在线 / 无会话");
            SocialCloudRuntime.PumpForTest(30f);
            Eq(s, fake.Calls.Count, 1, "PendingApproval 30s 不发心跳");

            SocialCloudResult lr = null;
            SocialCloudRuntime.Login("carol", "pw-carol", x => lr = x);
            Eq(s, fake.Calls.Count, 2, "待审批账号再尝试登录 ⇒ 发 account.login");
            Eq(s, fake.Calls[1].Request.Url, Base + "/__social?op=account.login", "Login URL op=account.login");
            fake.RespondLast(403, AccountPendingJson);
            Ok(s, lr != null && !lr.Success && lr.Pending && lr.Code == "account_pending" && lr.Error == "account is pending approval" && lr.HttpStatus == 403 && lr.Mode == SocialCloudMode.PendingApproval && lr.State == "pending" && lr.Pid == "p-carol", "登录待审批账号 403 account_pending ⇒ PendingApproval（原样 code，保留 pid）");
            var stp2 = SocialCloudRuntime.Status;
            Ok(s, stp2.Mode == "pending_approval" && !stp2.IsCloudOnline && !stp2.HasSession && stp2.BeatCount == 0, "待审批登录后仍无会话不发心跳");
            SocialCloudRuntime.PumpForTest(30f);
            Eq(s, fake.Calls.Count, 2, "仍不发心跳");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 5) 云游客 account.guest → OnlineCloudGuest；WhoAmI 刷新名字；心跳 ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult gr = null;
            SocialCloudRuntime.CloudGuest(x => gr = x);
            Eq(s, fake.Calls.Count, 1, "CloudGuest 发一个请求");
            var gc = fake.Calls[0];
            Eq(s, gc.Request.Url, Base + "/__social?op=account.guest", "CloudGuest URL op=account.guest");
            Ok(s, string.IsNullOrEmpty(gc.Request.Session) && Has(gc.Request.JsonBody, "\"dev\":\"" + Dev + "\""), "CloudGuest 不带会话头、体含 dev");
            Ok(s, !Has(gc.Request.JsonBody, "password"), "CloudGuest 体不含 password");
            fake.RespondLast(200, GuestOk);
            Ok(s, gr != null && gr.Success && gr.Mode == SocialCloudMode.OnlineCloudGuest && gr.IsGuest && gr.Pid == "OFFLINE1234567890" && gr.Name == "Guest 1234" && gr.HttpStatus == 200 && !gr.Pending, "CloudGuest 成功 ⇒ OnlineCloudGuest / IsGuest");
            var stg = SocialCloudRuntime.Status;
            Ok(s, stg.Mode == "online_cloud_guest" && stg.IsCloudOnline && stg.HasSession && stg.Pid == "OFFLINE1234567890", "云游客快照 online_cloud_guest");

            SocialCloudResult wr = null;
            SocialCloudRuntime.WhoAmI(x => wr = x);
            var wc = fake.Last;
            Eq(s, wc.Request.Url, Base + "/__social?op=session.whoami", "WhoAmI URL op=session.whoami");
            Eq(s, wc.Request.Session, "SESS-GUEST-1", "WhoAmI 带会话头");
            Eq(s, wc.Request.JsonBody, "{}", "WhoAmI 体 {}");
            fake.RespondLast(200, GuestWhoAmI);
            Ok(s, wr != null && wr.Success && wr.Mode == SocialCloudMode.OnlineCloudGuest && wr.IsGuest && wr.Name == "Guest Renamed" && wr.Pid == "OFFLINE1234567890" && wr.HttpStatus == 200, "WhoAmI 成功 ⇒ 名字刷新、仍 OnlineCloudGuest");
            Ok(s, !Has(wr.ResponseJson, "SESS-GUEST-1"), "WhoAmI 结果不带响应原文");

            SocialCloudRuntime.PumpForTest(0f);
            Eq(s, fake.Last.Request.Url, Base + "/__social?op=presence.beat", "游客在线同样发心跳");
            Eq(s, fake.Last.Request.Session, "SESS-GUEST-1", "游客心跳用游客令牌");
            fake.RespondLast(200, BeatOkJson);
            Eq(s, SocialCloudRuntime.Status.BeatCount, 1, "游客心跳成功 BeatCount=1");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 6) 心跳 401 ⇒ 清会话回 OfflineGuest，停心跳 ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult lr = null;
            SocialCloudRuntime.Login("alice", "pw", x => lr = x);
            fake.RespondLast(200, LoginOkAlice);
            Ok(s, lr != null && lr.Success && SocialCloudRuntime.Status.IsCloudOnline, "前置：登录在线");
            SocialCloudRuntime.PumpForTest(0f);
            Eq(s, fake.Calls.Count, 2, "前置：发出首拍心跳");
            Eq(s, fake.Last.Request.Url, Base + "/__social?op=presence.beat", "首拍 presence.beat");
            fake.RespondLast(401, SessionExpiredJson);
            var st = SocialCloudRuntime.Status;
            Ok(s, st.Mode == "offline_guest" && !st.IsCloudOnline && !st.HasSession && st.Pid == "" && st.Name == "" && st.BeatCount == 0 && st.LastErrorCode == "session_expired" && st.LastHttpStatus == 401, "心跳 401 ⇒ OfflineGuest：清令牌/身份，LastError=session_expired/401");
            int cnt = fake.Calls.Count;
            SocialCloudRuntime.PumpForTest(30f);
            Eq(s, fake.Calls.Count, cnt, "401 后不再发心跳");
            // 后续带令牌 op 本地拒绝
            SocialCloudResult pr = null;
            SocialCloudRuntime.Post(SocialCloudOps.FriendsList, "{}", x => pr = x);
            Ok(s, pr != null && !pr.Success && pr.Code == "not_authenticated" && fake.Calls.Count == cnt, "401 之后 Post ⇒ not_authenticated 且零网络");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 7) 心跳 5xx ⇒ DegradedOffline（保令牌、停心跳、本地回退）；Refresh 超时仍降级保令牌；Refresh 成功轮换令牌恢复在线 ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult lr = null;
            SocialCloudRuntime.Login("alice", "pw", x => lr = x);
            fake.RespondLast(200, LoginOkAlice);
            SocialCloudRuntime.PumpForTest(0f);
            Eq(s, fake.Calls.Count, 2, "前置：在线并发出首拍");
            fake.RespondLast(503, InternalErrorJson);
            var st = SocialCloudRuntime.Status;
            Ok(s, st.Mode == "degraded_offline" && !st.IsCloudOnline && st.HasSession && st.Pid == "p-alice" && st.BeatCount == 0 && st.LastErrorCode == "internal_error" && st.LastHttpStatus == 503, "心跳 503 ⇒ DegradedOffline：保留令牌/pid，停在线，LastError=internal_error/503");
            int cnt = fake.Calls.Count;
            SocialCloudRuntime.PumpForTest(30f);
            Eq(s, fake.Calls.Count, cnt, "降级后 30s 不再发心跳（不自动重试）");

            SocialCloudResult pr = null;
            SocialCloudRuntime.Post(SocialCloudOps.FriendsList, "{}", x => pr = x);
            Ok(s, pr != null && !pr.Success && pr.Code == "degraded_offline" && pr.Mode == SocialCloudMode.DegradedOffline && fake.Calls.Count == cnt, "降级时通用 Post ⇒ 本地拒绝 degraded_offline，零网络");

            SocialCloudResult rf1 = null;
            SocialCloudRuntime.Refresh(x => rf1 = x);
            Eq(s, fake.Calls.Count, cnt + 1, "Refresh 作为显式重试发 account.refresh");
            var rq1 = fake.Last;
            Eq(s, rq1.Request.Url, Base + "/__social?op=account.refresh", "Refresh URL op=account.refresh");
            Eq(s, rq1.Request.Session, "SESS-SECRET-1", "Refresh 带保留的旧令牌");
            Eq(s, rq1.Request.JsonBody, "{}", "Refresh 体 {}");
            fake.RespondLast(0, "", "timeout");
            Ok(s, rf1 != null && !rf1.Success && rf1.Code == "timeout" && rf1.HttpStatus == 0 && rf1.Mode == SocialCloudMode.DegradedOffline, "Refresh 超时 ⇒ 仍 DegradedOffline，code=timeout/http=0");
            Ok(s, SocialCloudRuntime.Status.HasSession && SocialCloudRuntime.Status.Mode == "degraded_offline" && SocialCloudRuntime.Status.LastErrorCode == "timeout", "Refresh 超时保留令牌（仅重试用）");

            SocialCloudResult rf2 = null;
            SocialCloudRuntime.Refresh(x => rf2 = x);
            Eq(s, fake.Calls.Count, cnt + 2, "再次 Refresh 发出请求");
            fake.RespondLast(200, RefreshOkAlice);
            Ok(s, rf2 != null && rf2.Success && rf2.Code == "" && rf2.Mode == SocialCloudMode.OnlineRegistered && rf2.Pid == "p-alice" && rf2.Name == "alice" && rf2.HttpStatus == 200 && !rf2.IsGuest, "Refresh 成功 ⇒ 恢复 OnlineRegistered（pid/name 保留/刷新）");
            Ok(s, !Has(rf2.ResponseJson, "SESS-SECRET-2") && !Has(rf2.ResponseJson, "SESS-SECRET-1"), "Refresh 结果不泄漏新旧令牌原文");
            var st2 = SocialCloudRuntime.Status;
            Ok(s, st2.Mode == "online_registered" && st2.IsCloudOnline && st2.HasSession && st2.BeatCount == 0 && st2.LastErrorCode == "" && st2.LastHttpStatus == 200, "Refresh 恢复后快照在线、BeatCount 复位、清错误");
            int beforeBeat = fake.Calls.Count;
            SocialCloudRuntime.PumpForTest(0f);
            Eq(s, fake.Calls.Count, beforeBeat + 1, "Refresh 恢复后立即重启心跳");
            var nb = fake.Last;
            Eq(s, nb.Request.Url, Base + "/__social?op=presence.beat", "恢复后的心跳 presence.beat");
            Eq(s, nb.Request.Session, "SESS-SECRET-2", "恢复后的心跳使用轮换后的新令牌");
            fake.RespondLast(200, BeatOkJson);
            Eq(s, SocialCloudRuntime.Status.BeatCount, 1, "恢复后的首拍成功 BeatCount=1");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 8) 登录超时 ⇒ DegradedOffline 无令牌；无令牌 Refresh 本地拒绝；重试登录 401 bad_credentials ⇒ OfflineGuest ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult tr = null;
            SocialCloudRuntime.Login("alice", "pw", x => tr = x);
            fake.RespondLast(0, "", "timeout");
            Ok(s, tr != null && !tr.Success && tr.Code == "timeout" && tr.HttpStatus == 0 && tr.Mode == SocialCloudMode.DegradedOffline && tr.Pid == "", "登录超时 ⇒ DegradedOffline（无令牌）code=timeout");
            var st = SocialCloudRuntime.Status;
            Ok(s, st.Mode == "degraded_offline" && !st.HasSession && !st.IsCloudOnline && st.LastErrorCode == "timeout" && st.LastHttpStatus == 0 && st.BeatCount == 0, "超时快照：degraded_offline / 无令牌 / LastError=timeout / http=0");
            int cnt = fake.Calls.Count;
            SocialCloudResult rr = null;
            SocialCloudRuntime.Refresh(x => rr = x);
            Ok(s, rr != null && !rr.Success && rr.Code == "not_authenticated" && fake.Calls.Count == cnt, "无令牌降级态 Refresh ⇒ not_authenticated 且零网络");
            SocialCloudResult wr = null;
            SocialCloudRuntime.Login("alice", "wrong", x => wr = x);
            Eq(s, fake.Calls.Count, cnt + 1, "重试 Login 发出网络");
            fake.RespondLast(401, BadCredsJson);
            Ok(s, wr != null && !wr.Success && wr.Code == "bad_credentials" && wr.Error == "invalid name or password" && wr.HttpStatus == 401 && wr.Mode == SocialCloudMode.OfflineGuest, "重试登录 401 bad_credentials ⇒ OfflineGuest，原样 code/error");
            var st2 = SocialCloudRuntime.Status;
            Ok(s, st2.Mode == "offline_guest" && st2.LastErrorCode == "bad_credentials" && st2.LastHttpStatus == 401 && !st2.IsCloudOnline && !st2.HasSession, "401 后快照 offline_guest / bad_credentials / 401");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 9) 畸形响应（非 JSON / 缺 ok / 2xx ok:false 缺 code）⇒ malformed_response + DegradedOffline ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult mr = null;
            SocialCloudRuntime.Register("dave", "pw", x => mr = x);
            fake.RespondLast(200, "<html>not json</html>");
            Ok(s, mr != null && !mr.Success && mr.Code == "malformed_response" && mr.HttpStatus == 200 && mr.Mode == SocialCloudMode.DegradedOffline, "200 非 JSON ⇒ malformed_response / DegradedOffline / http=200");
            Ok(s, SocialCloudRuntime.Status.Mode == "degraded_offline" && !SocialCloudRuntime.Status.IsCloudOnline, "畸形响应快照 degraded_offline");
            SocialCloudRuntime.ResetForTest();

            fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult er = null;
            SocialCloudRuntime.Login("dave", "pw", x => er = x);
            fake.RespondLast(200, "{\"hello\":1}");
            Ok(s, er != null && !er.Success && er.Code == "malformed_response" && er.Mode == SocialCloudMode.DegradedOffline, "200 缺 ok 键 ⇒ malformed_response / DegradedOffline");
            SocialCloudRuntime.ResetForTest();

            fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult gr = null;
            SocialCloudRuntime.Register("dave", "pw", x => gr = x);
            fake.RespondLast(200, "{\"ok\":false}");
            Ok(s, gr != null && !gr.Success && gr.Code == "malformed_response" && gr.Mode == SocialCloudMode.DegradedOffline, "2xx ok:false 缺 code ⇒ malformed_response / DegradedOffline");
            SocialCloudRuntime.ResetForTest();

            fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult br = null;
            SocialCloudRuntime.Login("dave", "pw", x => br = x);
            fake.RespondLast(200, "{\"ok\":true,\"pid\":\"p-dave\",\"name\":\"dave\",\"state\":\"active\",\"guest\":false}");
            Ok(s, br != null && !br.Success && br.Code == "malformed_response" && br.Mode == SocialCloudMode.DegradedOffline, "200 ok:true 但缺 sess ⇒ malformed_response / DegradedOffline（不冒充在线）");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 10) 语义拒绝 409/403/400：原样 code、不算成功、状态不变 ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult nr = null;
            SocialCloudRuntime.Register("bob", "pw", x => nr = x);
            fake.RespondLast(409, NameTakenJson);
            Ok(s, nr != null && !nr.Success && !nr.Pending && nr.Code == "name_taken" && nr.Error == "name is already registered" && nr.HttpStatus == 409 && nr.Mode == SocialCloudMode.OfflineGuest, "Register 409 name_taken ⇒ 语义失败 OfflineGuest（原样 code/error）");
            var st = SocialCloudRuntime.Status;
            Ok(s, st.Mode == "offline_guest" && !st.IsCloudOnline && !st.HasSession && st.LastErrorCode == "name_taken" && st.LastHttpStatus == 409, "409 快照 offline_guest / name_taken / 409");

            SocialCloudResult rj = null;
            SocialCloudRuntime.Login("bad", "pw", x => rj = x);
            fake.RespondLast(403, AccountRejectedJson);
            Ok(s, rj != null && !rj.Success && !rj.Pending && rj.Code == "account_rejected" && rj.HttpStatus == 403 && rj.Mode == SocialCloudMode.OfflineGuest, "Login 403 account_rejected ⇒ 语义失败 OfflineGuest");
            Eq(s, SocialCloudRuntime.Status.LastErrorCode, "account_rejected", "403 后快照 LastErrorCode=account_rejected");

            // 离线登录网络失败 ⇒ 无令牌降级；再试一次收到 400 语义拒绝 ⇒ 退回 OfflineGuest（不再挂降级）
            SocialCloudResult dr = null;
            SocialCloudRuntime.CloudGuest(x => dr = x);
            fake.RespondLast(0, "", "network");
            Ok(s, dr != null && !dr.Success && dr.Code == "network" && dr.Mode == SocialCloudMode.DegradedOffline && SocialCloudRuntime.Status.Mode == "degraded_offline" && !SocialCloudRuntime.Status.HasSession, "CloudGuest 传输失败 ⇒ DegradedOffline 无令牌 code=network");
            SocialCloudResult bad = null;
            SocialCloudRuntime.Register("x", "pw", x => bad = x);
            fake.RespondLast(400, BadNameJson);
            Ok(s, bad != null && !bad.Success && bad.Code == "bad_name" && bad.HttpStatus == 400 && bad.Mode == SocialCloudMode.OfflineGuest, "无令牌降级态收到 400 bad_name ⇒ 语义失败退回 OfflineGuest");
            Eq(s, SocialCloudRuntime.Status.Mode, "offline_guest", "无令牌降级 + 语义拒绝 ⇒ OfflineGuest");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 11) 回调抛异常不破坏泵 / 状态 ----
        {
            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudRuntime.Login("alice", "pw", x => { throw new InvalidOperationException("callback boom"); });
            fake.RespondLast(200, LoginOkAlice);
            Ok(s, SocialCloudRuntime.Status.Mode == "online_registered" && SocialCloudRuntime.Status.IsCloudOnline, "调用方回调抛异常：状态仍已正确切换为 OnlineRegistered");
            SocialCloudRuntime.PumpForTest(0f);
            Eq(s, fake.Calls.Count, 2, "回调抛异常后泵仍能继续发心跳");
            SocialCloudRuntime.ResetForTest();
        }

        // ---- 12) 关闭配置下 Install 后仍不触发任何 PlayerPrefs/env 读取路径（以零请求/纯离线快照为判据） ----
        {
            SocialCloudRuntime.ResetForTest();
            var st = SocialCloudRuntime.Status;
            // 注：此断言假设自检宿主的进程 env 没开 WF_REPLICA_SOCIAL_CLOUD（默认开发/批处理环境）。若环境真的开了开关也不应在此失败：只断「未在线」。
            Ok(s, !st.IsCloudOnline && !st.HasSession && st.BeatCount == 0, "重置后无残留在线态/会话/心跳");
        }
    }
}
