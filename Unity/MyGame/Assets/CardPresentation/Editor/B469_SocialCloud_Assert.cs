// B469_SocialCloud_Assert.cs — 会话469 · 自有云社交客户端契约/状态机断言（好友快照 / 资料卡云快照 / 决斗信令 / 断线清理 / 本地到期看门狗 / 聊天跨账号隔离 / 联盟邀请-取消）
//
// 🔶 自己设计（非原版 · 服务器相关）：断的是我们自建 `/__social` 四座桥的客户端口径（SocialCloudFriendsBridge / SocialCloudDuelBridge /
//    SocialCloudChatBridge / SocialCloudAllianceBridge）与 SocialProfile 的云快照投影；不是官方 PlayFab/Photon 行为。全程不联网：
//    假传输注入回包，不读 env、不写玩家真档、不建真实窗口（等待模态窗/资料窗的像素级观感留给真 Player 动态验收）。
// 怎么跑：`Unity.exe -batchmode -quit -projectPath D:/4/Unity/MyGame -executeMethod B469_SocialCloud_Assert.Run -logFile <log>`
// 覆盖：
//   A 默认关：四桥零网络/零接管；pid 形状判据（seed-* / legacy-* / local-player 不再被误当云 pid）；离线资料快照无云字段。
//   B 好友：friends.list 叠加 + presence 在线态 → SocialProfile.BuildSnapshot 取到自有云公开档案四字段（只读投影，不改离线表）；
//     friends.add（按 pid）Pending→Ack 更新叠加、应答前不乐观加入、busy 拒重入、404 不加入；登出降级撤回叠加、在途写如实作废。
//   C 决斗：先查解析失败不发 duel.send；Pending ack 前 State 仍 Idle；ack pending → InviteSent（事件一次）；重复 inbox pending 不入队/
//     不再抛事件；取消成功；取消被服务器终态拒绝（duel_not_pending+state=accepted）如实收口为 accepted 而不是「撤回未送达」；
//     收到方 accept 只回执不开局（State 仍 Idle、NetMatchmaking 未接局、Target* 记录）；重复/终态幂等；拒绝；发送方 cancelled 清理；
//     本地到期看门狗（收到的挂起邀请过期自动移除、计数）；断线放弃的外发邀请重连后自动补 duel.cancel 并按服务器终态收口（含网络失败重试）；
//     重连换账号不拿新账号令牌取消旧账号邀请。
//   D 聊天：发送未确认期间登出/换号 ⇒ 旧账号回退行不写共用聊天表（跨账号隔离）；同账号传输降级仍走本机回退并如实提示（既有口径不回退）。
//   E 联盟：自有云在线时资料卡邀请/取消走 alliance.invite / alliance.cancelInvite；Pending 期间不显示已邀请，Ack 后才切换；取消按邀请 id。
using System;
using System.Collections.Generic;
using CardPresentation;
using CardPresentation.Net;
using UnityEngine;

public static class B469_SocialCloud_Assert
{
    static readonly CheckSink _sink = new CheckSink("[SocialCloud469] ");
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void Eq<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static bool Has(string hay, string needle) { return !string.IsNullOrEmpty(hay) && hay.IndexOf(needle, StringComparison.Ordinal) >= 0; }

    const string Dev = "dev-social469-0001";
    const string Base = "http://127.0.0.1:1/t/pathtoken";
    const long Now = 1798000000000L;      // 夹具基准「服务器时间」（毫秒）

    // ============================================================ 假传输（记账 + 可按调用精准回包；Script 队列用于登录回包）

    sealed class FakeCall
    {
        public SocialCloudHttpRequest Request;
        public Action<SocialCloudHttpResponse> Callback;
        public string Url { get { return Request != null ? (Request.Url ?? "") : ""; } }
        public string Body { get { return Request != null ? (Request.JsonBody ?? "") : ""; } }
    }

    sealed class FakeTransport : ISocialCloudTransport
    {
        public readonly List<FakeCall> Calls = new List<FakeCall>();
        readonly Queue<SocialCloudHttpResponse> _scripted = new Queue<SocialCloudHttpResponse>();
        readonly Queue<Action> _pending = new Queue<Action>();

        public void Script(int status, string body)
        {
            _scripted.Enqueue(new SocialCloudHttpResponse { Status = status, Body = body ?? "", ErrorCode = "", Error = "" });
        }

        public void Post(SocialCloudHttpRequest request, Action<SocialCloudHttpResponse> onMainThread)
        {
            Calls.Add(new FakeCall { Request = request, Callback = onMainThread });
            if (_scripted.Count > 0 && onMainThread != null)
            {
                var resp = _scripted.Dequeue();
                _pending.Enqueue(delegate { onMainThread(resp); });
            }
        }

        public void DrainMainThread()
        {
            int n = _pending.Count;
            for (int i = 0; i < n; i++) _pending.Dequeue()();
        }

        public void Respond(FakeCall c, int status, string body, string errorCode = "")
        {
            if (c == null || c.Callback == null) return;
            c.Callback(new SocialCloudHttpResponse { Status = status, Body = body ?? "", ErrorCode = errorCode ?? "", Error = errorCode ?? "" });
        }

        public FakeCall FindLast(string op)
        {
            for (int i = Calls.Count - 1; i >= 0; i--) if (Has(Calls[i].Url, "op=" + op)) return Calls[i];
            return null;
        }

        public int CountOp(string op)
        {
            int n = 0;
            for (int i = 0; i < Calls.Count; i++) if (Has(Calls[i].Url, "op=" + op)) n++;
            return n;
        }

        public int CountOpBody(string op, string bodyNeedle)
        {
            int n = 0;
            for (int i = 0; i < Calls.Count; i++) if (Has(Calls[i].Url, "op=" + op) && Has(Calls[i].Body, bodyNeedle)) n++;
            return n;
        }
    }

    static SocialCloudConfig EnabledConfig()
    {
        return SocialCloudConfig.Parse(delegate(string k)
        {
            if (k == SocialCloudConfig.EnvEnabled) return "1";
            if (k == SocialCloudConfig.EnvUrl) return Base;
            return null;
        });
    }

    static string LoginJson(string name, string pid, string sess)
    {
        return "{\"ok\":true,\"pid\":\"" + pid + "\",\"name\":\"" + name + "\",\"state\":\"active\",\"guest\":false,\"sess\":\"" + sess + "\",\"expiresAt\":\"2027-12-31T00:00:00.000Z\",\"expiresAtEpoch\":1830297600,\"expiresAtMs\":1830297600000}";
    }

    static SocialCloudResult DoLogin(FakeTransport fake, string name, string pid, string sess)
    {
        fake.Script(200, LoginJson(name, pid, sess));
        SocialCloudResult got = null;
        SocialCloudRuntime.Login(name, "pw-social469", delegate(SocialCloudResult r) { got = r; });
        SocialCloudRuntime.PumpForTest(0f);
        return got;
    }

    /// <summary>全新运行时（默认清掉所有桥的静态态；隔离本地离线仓库，不碰真实档）。</summary>
    static void Boot(out FakeTransport fake)
    {
        SocialCloudRuntime.ResetForTest();
        SocialCloudChatBridge.ResetForTest();
        SocialCloudFriendsBridge.ResetForTest();
        SocialCloudAllianceBridge.ResetForTest();
        SocialCloudDuelBridge.ResetForTest();
        ChallengeManager.Reset();
        SocialOfflineStore.BeginTestIsolation();
        fake = new FakeTransport();
        SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
    }

    // ============================================================ 夹具：按 social_v2.py 实际回包形状（测试数据）

    static string FriendsListJson(long rev, string extraFriends)
    {
        return "{\"ok\":true,\"friends\":[{\"pid\":\"p-bob\",\"name\":\"bob\",\"online\":true,\"lastSeen\":" + (Now - 5000) + ",\"lastSeenAt\":\"2026-12-27T10:00:00.000Z\",\"guest\":false,"
             + "\"profile\":{\"name\":\"bob\",\"avatarId\":\"av_ultra_calgar\",\"titleId\":\"title_avenging\",\"borderId\":\"border_gold\"}}"
             + (string.IsNullOrEmpty(extraFriends) ? "" : "," + extraFriends)
             + "],\"rev\":" + rev + ",\"serverTime\":" + Now + ",\"serverTimeIso\":\"2026-12-27T10:00:00.000Z\"}";
    }

    const string FriendCarol = "{\"pid\":\"OFFLINE2222222222\",\"name\":\"carol\",\"online\":false,\"lastSeen\":0,\"lastSeenAt\":\"\",\"guest\":false,\"profile\":{\"name\":\"carol\",\"avatarId\":\"\",\"titleId\":\"\",\"borderId\":\"\"}}";

    static string FriendsAddOk(long rev, string friendRows)
    {
        return "{\"ok\":true,\"friends\":[" + friendRows + "],\"already\":false,\"added\":[],\"rev\":" + rev + ",\"serverTime\":" + Now + "}";
    }

    static readonly string BobRow = "{\"pid\":\"p-bob\",\"name\":\"bob\",\"online\":true,\"lastSeen\":" + Now + ",\"lastSeenAt\":\"\",\"guest\":false,\"profile\":{\"name\":\"bob\",\"avatarId\":\"av_ultra_calgar\",\"titleId\":\"title_avenging\",\"borderId\":\"border_gold\"}}";

    static string InvitationJson(string id, string fromPid, string fromName, string toPid, string toName, string mode, bool playFirst, string state, long updatedSeq, long createdMs, long expiresMs)
    {
        return "{\"id\":\"" + id + "\",\"fromPid\":\"" + fromPid + "\",\"toPid\":\"" + toPid + "\",\"fromName\":\"" + fromName + "\",\"toName\":\"" + toName + "\",\"mode\":\"" + mode + "\",\"playFirst\":" + (playFirst ? "true" : "false")
             + ",\"state\":\"" + state + "\",\"createdAt\":\"2026-12-27T10:00:00.000Z\",\"expiresAt\":\"2026-12-27T10:05:00.000Z\",\"createdAtMs\":" + createdMs + ",\"expiresAtMs\":" + expiresMs + ",\"updatedSeq\":" + updatedSeq + ",\"respondedAt\":null,\"resolvedBy\":null}";
    }

    static string SendAck( string invJson, long rev, bool replay = false)
    {
        return "{\"ok\":true,\"invitation\":" + invJson + ",\"rev\":" + rev + ",\"idempotentReplay\":" + (replay ? "true" : "false") + "}";
    }

    static string InboxJson(long cursor, long serverTime, params string[] invitations)
    {
        return "{\"ok\":true,\"invitations\":[" + string.Join(",", invitations) + "],\"cursor\":" + cursor + ",\"rev\":" + cursor + ",\"serverTime\":" + serverTime + "}";
    }

    static string RespondAck(string invJson, bool already, long rev)
    {
        return "{\"ok\":true,\"invitation\":" + invJson + ",\"already\":" + (already ? "true" : "false") + ",\"rev\":" + rev + "}";
    }

    const string CancelAckCancelled =
        "{\"ok\":true,\"invitation\":{\"id\":\"duel-101\",\"fromPid\":\"p-alice\",\"toPid\":\"p-bob\",\"fromName\":\"alice\",\"toName\":\"bob\",\"mode\":\"Skirmish\",\"playFirst\":true,\"state\":\"cancelled\",\"updatedSeq\":103,\"resolvedBy\":\"p-alice\"},\"already\":false,\"rev\":12}";

    const string CancelRejectedAccepted =
        "{\"ok\":false,\"code\":\"duel_not_pending\",\"error\":\"duel invitation is already accepted\",\"state\":\"accepted\"}";

    // ============================================================ Run

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "B469 自有云社交：好友快照 / 决斗断线清理与本地到期 / 聊天跨账号隔离 / 联盟邀请（假传输，不联网）");
        string savedNotice = ChatPanel.LastOfflineNotice;
        try
        {
            SectionA_DefaultOff();
            SectionB_FriendsAndProfile();
            SectionC_Duel();
            SectionD_ChatCrossAccount();
            SectionE_AllianceInvite();
        }
        catch (Exception e)
        {
            Debug.LogError("[SocialCloud469] 断言异常: " + e);
            Tr(false, "断言执行异常（见上方堆栈）：" + e.GetType().Name + " " + e.Message);
        }
        finally
        {
            try { ChatPanel.LastOfflineNotice = savedNotice; } catch (Exception) { }
            try
            {
                ChallengeManager.Reset();
                SocialCloudDuelBridge.ResetForTest();
                SocialCloudAllianceBridge.ResetForTest();
                SocialCloudFriendsBridge.ResetForTest();
                SocialCloudChatBridge.ResetForTest();
                SocialCloudRuntime.ResetForTest();
            }
            catch (Exception) { }
        }
        Debug.Log("[SocialCloud469] 结果 Pass=" + Pass + " Fail=" + Fail);
    }

    // ============================================================ A 默认关 / pid 形状判据

    static void SectionA_DefaultOff()
    {
        MenuCheck.Section(_sink, "A 默认关：四桥零网络/零接管；pid 形状判据一致；离线资料快照无云字段");
        SocialCloudRuntime.ResetForTest();
        SocialCloudChatBridge.ResetForTest();
        SocialCloudFriendsBridge.ResetForTest();
        SocialCloudAllianceBridge.ResetForTest();
        SocialCloudDuelBridge.ResetForTest();
        ChallengeManager.Reset();
        SocialOfflineStore.BeginTestIsolation();
        var fake = new FakeTransport();
        SocialCloudRuntime.InstallForTest(new SocialCloudConfig(), fake, Dev);
        Tr(!SocialCloudRuntime.Enabled, "A0 默认关：Enabled=false");
        bool acked;
        bool handled = SocialCloudDuelBridge.TryHandleDuelModePressed("Skirmish", "Bob", "p-bob", out acked);
        Tr(!handled && !acked, "A1 默认关：决斗入口不接管（handled=false, acked=false）");
        bool addByName = SocialCloudFriendsBridge.TryBeginAddFriendByName("bob");
        bool addByPid = SocialCloudFriendsBridge.TryBeginAddFriendByPid("p-bob", "bob");
        Tr(!addByName && !addByPid, "A2 默认关：好友入口均不接管（返回 false ⇒ 走离线旧路径）");
        Eq(fake.Calls.Count, 0, "A3 默认关：零网络请求");
        Eq(ChallengeManager.State, DuelState.Idle, "A4 默认关：决斗态 Idle");
        Tr(!SocialCloudDuelBridge.IsResolvableCloudPid("seed-x") && !SocialCloudDuelBridge.IsResolvableCloudPid("legacy-x") && !SocialCloudDuelBridge.IsResolvableCloudPid("local-player"), "A5 决斗 pid 判据与好友/联盟对齐：seed-* / legacy-* / local-player 不再是可发云 pid");
        Tr(!SocialCloudDuelBridge.IsResolvableCloudPid("offline-sample-bob") && !SocialCloudDuelBridge.IsResolvableCloudPid("OFFLINE-123") && !SocialCloudDuelBridge.IsResolvableCloudPid("wf-seed-1") && !SocialCloudDuelBridge.IsResolvableCloudPid("wf-demo-1") && !SocialCloudDuelBridge.IsResolvableCloudPid("wf-sample-1"), "A6 合成样例 id（offline-*/OFFLINE-*/wf-seed/wf-demo/wf-sample）仍被拒");
        Tr(SocialCloudDuelBridge.IsResolvableCloudPid("OFFLINE3108138112") && SocialCloudDuelBridge.IsResolvableCloudPid("p-bob"), "A7 真实云账号 pid 形状（OFFLINE########## 大写无连字符 / p-bob）可解析");
        Tr(!SocialCloudFriendsBridge.IsCloudPid("local-player") && !SocialCloudFriendsBridge.IsCloudPid("seed-a") && !SocialCloudFriendsBridge.IsCloudPid("legacy-a") && !SocialCloudFriendsBridge.IsCloudPid("offline-local-a") && SocialCloudFriendsBridge.IsCloudPid("OFFLINE3108138112"), "A8 好友 pid 判据：local-player/seed-*/legacy-*/offline-* 拒；OFFLINE########## 接受");
        var snap = SocialProfile.BuildSnapshot("bob", "p-bob");
        Tr(snap != null && !snap.CloudProfileAvailable && string.IsNullOrEmpty(SocialProfile.CloudIdentitySummary(snap)), "A9 默认关：离线资料快照无云档案（CloudProfileAvailable=false、摘要为空）");
        Eq(snap.FriendStatusText, "无本机好友记录", "A10 默认关：离线资料快照仍按本机离线仓库口径（无好友记录）");
    }

    // ============================================================ B 好友叠加 + 资料卡云快照 + 加好友

    static void SectionB_FriendsAndProfile()
    {
        MenuCheck.Section(_sink, "B 好友：friends.list 叠加 → 资料卡云快照；friends.add Pending/Ack/404/断线作废；登出回退离线");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-1");
        Tr(login != null && login.Success && SocialCloudRuntime.Status.IsCloudOnline && SocialCloudRuntime.Status.Mode == "online_registered", "B0（前提）假传输登录成功 ⇒ online_registered pid=p-alice");
        if (login == null || !login.Success) return;

        Tr(SocialCloudFriendsBridge.CloudOnlineNow && !SocialCloudFriendsBridge.OverlayActive, "B1 在线初始：CloudOnlineNow=true、叠加尚未上线（OverlayActive=false）");

        SocialCloudFriendsBridge.Tick(0f);
        var listCall = fake.FindLast("friends.list");
        var dirCall = fake.FindLast("directory.list");
        Tr(listCall != null && dirCall != null, "B2 首拍立即发 friends.list + directory.list");
        fake.Respond(listCall, 200, FriendsListJson(7, ""));
        Tr(SocialCloudFriendsBridge.OverlayActive && SocialCloudFriendsBridge.FriendsLoaded && SocialCloudFriendsBridge.FriendsRev == 7, "B3 friends.list 回包 ⇒ 叠加生效（loaded, rev=7）");
        Eq(SocialData.Friends.Count, 1, "B4 叠加投影：SocialData.Friends = 服务器 1 位好友（不再显示本地离线样例）");
        var fb = SocialData.Friends[0];
        Tr(fb != null && fb.Name == "bob" && fb.Id == "p-bob" && fb.Online && fb.Status == 3, "B5 好友行：bob / p-bob / Connected(3) 来自服务器 online 真值");
        SocialCloudFriendsBridge.CloudFriendInfo ci;
        Tr(SocialCloudFriendsBridge.TryGetCloudFriend("p-bob", out ci) && ci != null && ci.AvatarId == "av_ultra_calgar" && ci.TitleId == "title_avenging" && ci.BorderId == "border_gold" && ci.ProfileName == "bob" && ci.Online && !ci.Guest, "B6 CloudFriendInfo 保留公开档案四字段（profile.name/avatarId/titleId/borderId）与在线/访客标记");

        // ---- 资料卡：在线云好友快照（只读，不改离线数据）----
        var snap = SocialProfile.BuildSnapshot("bob", "p-bob");
        Tr(snap.CloudProfileAvailable && snap.CloudName == "bob" && snap.CloudAvatarId == "av_ultra_calgar" && snap.CloudTitleId == "title_avenging" && snap.CloudBorderId == "border_gold", "B7 SocialProfile.BuildSnapshot(p-bob) 命中自有云好友快照四字段");
        Tr(snap.CloudOnline && snap.FriendStatus == 3 && snap.FriendStatusText == "Connected（在线）" && !snap.IsOfflineSample, "B8 云快照状态：在线、Connected、不是离线样例");
        Tr(Has(SocialProfile.CloudIdentitySummary(snap), "av_ultra_calgar") && Has(SocialProfile.CloudIdentitySummary(snap), "title_avenging") && Has(SocialProfile.CloudIdentitySummary(snap), "border_gold") && Has(SocialProfile.CloudIdentitySummary(snap), "头像："), "B9 资料卡摘要只呈现服务器下发值（头像/称号/边框）");
        var byNameOnly = SocialProfile.BuildSnapshot("bob");
        Tr(byNameOnly.CloudProfileAvailable && byNameOnly.PlayerId == "p-bob" && byNameOnly.CloudTitleId == "title_avenging", "B10 只给名字（排行榜入口口径）：先按云好友叠加定位 pid，再取同一份云快照");
        var unknown = SocialProfile.BuildSnapshot("stranger", "p-stranger");
        Tr(!unknown.CloudProfileAvailable && string.IsNullOrEmpty(SocialProfile.CloudIdentitySummary(unknown)), "B11 不在云好友里 / 无下发的玩家：不伪造云快照（CloudProfileAvailable=false）");
        Tr(SocialProfile.CloudBoundaryNote.IndexOf("自有云好友列表", StringComparison.Ordinal) >= 0 && SocialProfile.OfflineBoundaryNote.IndexOf("离线资料", StringComparison.Ordinal) >= 0 && SocialProfile.CloudBoundaryNote != SocialProfile.OfflineBoundaryNote, "B12 云快照边界文案与离线边界文案分离（在线不再谎称离线资料）");

        // ---- 加好友：按 pid，应答前不乐观加入 ----
        Tr(SocialCloudFriendsBridge.IsCloudPid("OFFLINE2222222222") && !SocialData.Friends.Exists(delegate(SocialData.Friend x) { return x != null && x.Id == "OFFLINE2222222222"; }), "B13 前提：目标 carol(OFFLINE2222222222) 尚不在好友列表");
        SocialCloudFriendsBridge.SocialCloudFriendOpResult done1 = null;
        bool took = SocialCloudFriendsBridge.TryBeginAddFriendByPid("OFFLINE2222222222", "carol", delegate(SocialCloudFriendsBridge.SocialCloudFriendOpResult r) { done1 = r; });
        var addCall = fake.FindLast("friends.add");
        Tr(took && addCall != null && Has(addCall.Body, "targetPid") && Has(addCall.Body, "OFFLINE2222222222") && done1 == null && SocialCloudFriendsBridge.AddInFlight, "B14 按 pid 加好友：已派发 friends.add{targetPid}，Ack 前回调未完成、不当作成功");
        Eq(SocialData.Friends.Count, 1, "B15 Ack 前好友叠加仍是 1 条（不乐观加入）");
        SocialCloudFriendsBridge.SocialCloudFriendOpResult doneBusy = null;
        bool took2 = SocialCloudFriendsBridge.TryBeginAddFriendByPid("p-other", "other", delegate(SocialCloudFriendsBridge.SocialCloudFriendOpResult r) { doneBusy = r; });
        Tr(took2 && doneBusy != null && !doneBusy.Success && doneBusy.Code == SocialCloudCodes.Busy && fake.CountOp("friends.add") == 1, "B16 在途写未收口时再次添加 ⇒ 本地 busy 拒重入、不再发请求");
        fake.Respond(addCall, 200, FriendsAddOk(8, BobRow + "," + FriendCarol));
        Tr(done1 != null && done1.Success && !done1.Already && done1.FriendCount == 2 && done1.TargetPid == "OFFLINE2222222222" && done1.ResolvedBy == "pid", "B17 friends.add Ack ok：回调 Success、FriendCount=2、去重键=pid");
        Eq(SocialCloudFriendsBridge.OverlayCount, 2, "B18 Ack 后叠加 2 条（bob + carol）");
        Eq(SocialCloudFriendsBridge.FriendsRev, 8L, "B19 已应用 rev=8");
        var snapCarol = SocialProfile.BuildSnapshot("carol", "OFFLINE2222222222");
        Tr(snapCarol.CloudProfileAvailable && !snapCarol.CloudOnline && snapCarol.CloudName == "carol" && string.IsNullOrEmpty(snapCarol.CloudTitleId), "B20 新好友 carol：云快照可用、离线(Disconnected)、未下发的称号为空不编造");

        // ---- 404 unknown_player：不加入、如实失败 ----
        SocialCloudFriendsBridge.SocialCloudFriendOpResult done404 = null;
        bool took404 = SocialCloudFriendsBridge.TryBeginAddFriendByPid("p-ghost", "ghost", delegate(SocialCloudFriendsBridge.SocialCloudFriendOpResult r) { done404 = r; });
        var add404 = fake.FindLast("friends.add");
        Tr(took404 && add404 != null && Has(add404.Body, "p-ghost"), "B21（前提）对 p-ghost 发出 friends.add");
        fake.Respond(add404, 404, "{\"ok\":false,\"code\":\"unknown_player\",\"error\":\"player does not exist\"}");
        Tr(done404 != null && !done404.Success && done404.Code == "unknown_player" && !done404.Unconfirmed, "B22 404 unknown_player：明确失败、非未确认、Success=false");
        Eq(SocialCloudFriendsBridge.OverlayCount, 2, "B23 404 后好友叠加仍 2 条（ghost 未加入）");
        Tr(!SocialCloudFriendsBridge.AddInFlight, "B24 失败后 AddInFlight 清空（可重试）");

        // ---- 断线：在途 add 如实作废 + 叠加撤回离线 ----
        SocialCloudFriendsBridge.SocialCloudFriendOpResult doneDrop = null;
        bool tookDrop = SocialCloudFriendsBridge.TryBeginAddFriendByPid("p-third", "third", delegate(SocialCloudFriendsBridge.SocialCloudFriendOpResult r) { doneDrop = r; });
        var addDrop = fake.FindLast("friends.add");
        Tr(tookDrop && addDrop != null && SocialCloudFriendsBridge.AddInFlight, "B25（前提）对 p-third 在途 friends.add");
        SocialCloudRuntime.Logout();
        SocialCloudFriendsBridge.Tick(0f);
        Tr(!SocialCloudFriendsBridge.OverlayActive && !SocialCloudFriendsBridge.CloudOnlineNow, "B26 登出后 Tick：云叠加撤回到离线投影");
        Tr(doneDrop != null && !doneDrop.Success && doneDrop.Unconfirmed && doneDrop.Code != "ok", "B27 在途 friends.add 随登出作废：回调一次、Success=false、Unconfirmed=true（不当作成功）");
        Tr(!SocialCloudFriendsBridge.TryGetCloudFriend("p-bob", out ci) || ci == null, "B28 登出后云好友摘要不可再读（不残留在线 presence/资料）");
        Tr(SocialData.Friends.Count == 0, "B29 登出后 SocialData.Friends 回离线仓库（隔离态 0 条，不残留云好友）");
        var snapOff = SocialProfile.BuildSnapshot("bob", "p-bob");
        Tr(!snapOff.CloudProfileAvailable && string.IsNullOrEmpty(SocialProfile.CloudIdentitySummary(snapOff)), "B30 登出后资料快照云字段消失（不把旧云快照当离线数据）");
    }

    // ============================================================ C 决斗信令状态机

    static void SectionC_Duel()
    {
        MenuCheck.Section(_sink, "C 决斗：先查解析 / ack 前不置态 / 重复入站 / 取消遇终态 / 接受不开局 / 拒绝 / 断线清理 / 本地到期看门狗");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-2");
        Tr(login != null && login.Success && SocialCloudRuntime.Status.Pid == "p-alice", "C0（前提）alice 在线 pid=p-alice");
        if (login == null || !login.Success) return;
        ChallengeManager.Reset();
        SocialCloudDuelBridge.ResetForTest();

        // ---- 首拍 inbox：同步服务器时钟 ----
        SocialCloudDuelBridge.Tick(0f);
        var inbox0 = fake.FindLast("duel.inbox");
        Tr(inbox0 != null && Has(inbox0.Body, "\"since\":0"), "C1 首拍 duel.inbox since=0");
        fake.Respond(inbox0, 200, InboxJson(0, Now));
        Tr(SocialCloudDuelBridge.PollOkCount == 1 && SocialCloudDuelBridge.Cursor == 0 && SocialCloudDuelBridge.InboxPollCount == 1, "C2 空 inbox：PollOk=1、cursor=0");
        Tr(Math.Abs(SocialCloudDuelBridge.ServerOffsetMs - (Now - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())) < 5000, "C3 inbox.serverTime 已用于校正本地时钟偏移（|offset-期望|<5s）");

        // ---- 合成/解析失败：不发 duel.send ----
        ChallengeManager.ClearDuelAttemptForTest();
        bool handled = ChallengeManager.HandleDuelModePressed("Skirmish", "Sample Bob", "offline-sample-bob");
        Tr(handled == false && ChallengeManager.State == DuelState.Idle, "C4 解析前不置 InviteSent：HandleDuelModePressed 返回 false、State 仍 Idle");
        // 产品顺序：缓存未命中 ⇒ 先发 friends.list；其回包仍解析不到才发 directory.list（同步假传输里 directory.list 在 friends.list 回包之后才出现）。
        var fl = fake.FindLast("friends.list");
        Tr(fl != null && Has(fl.Body, "{}"), "C5a 缓存未命中的合成 id：先按需刷新 friends.list（入口不直接发 duel.send）");
        if (fl == null) return;
        fake.Respond(fl, 200, "{\"ok\":true,\"friends\":[],\"rev\":1,\"serverTime\":1}");
        var dl = fake.FindLast("directory.list");
        Tr(dl != null, "C5b friends.list 仍未命中 ⇒ 继续刷新 directory.list，回包后再决定（解析成功才 duel.send）");
        if (dl == null) return;
        fake.Respond(dl, 200, "{\"ok\":true,\"players\":[],\"rev\":1,\"serverTime\":1}");
        Eq(fake.CountOp("duel.send"), 0, "C6 名册查无此人：零 duel.send（不向合成 id 发请求）");
        Tr(ChallengeManager.LastDuelBoundary == ChallengeManager.DuelOfflineBoundaryKey && ChallengeManager.State == DuelState.Idle, "C7 解析失败回退离线边界（LastDuelBoundary=offline_no_transport，State Idle）");
        Tr(!SocialCloudDuelBridge.HasSendInFlight && string.IsNullOrEmpty(SocialCloudDuelBridge.ActiveInvitationId), "C8 解析失败后无在途发送/无活动邀请残留");

        // ---- 合法发送：ack pending → InviteSent ----
        int sentEvents = 0; string evName = null, evMode = null; bool evFirst = false;
        Action<string, string, bool> onSent = delegate(string n, string m, bool f) { sentEvents++; evName = n; evMode = m; evFirst = f; };
        ChallengeManager.InvitationSent += onSent;
        try
        {
            long created = Now, expires = Now + 300000;
            long localBefore = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            bool handled1 = ChallengeManager.HandleDuelModePressed("Skirmish", "Bob", "p-bob");
            var send1 = fake.FindLast("duel.send");
            Tr(send1 != null && Has(send1.Body, "toPid") && Has(send1.Body, "p-bob") && Has(send1.Body, "\"mode\":\"Skirmish\"") && Has(send1.Body, "\"playFirst\":true"), "C9 duel.send 请求：toPid=p-bob · mode=Skirmish · playFirst=true");
            Tr(handled1 == false && ChallengeManager.State == DuelState.Idle && sentEvents == 0 && SocialCloudDuelBridge.HasSendInFlight, "C10 ack 之前：State 仍 Idle、InvitationSent 未抛、HasSendInFlight=true（不提前宣称已发出）");
            string inv101 = InvitationJson("duel-101", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "pending", 101, Math.Max(created, localBefore), Math.Max(expires, localBefore + 300000));
            fake.Respond(send1, 200, "{\"ok\":true,\"invitation\":" + inv101 + ",\"rev\":10,\"idempotentReplay\":false}");
            Tr(ChallengeManager.State == DuelState.InviteSent && sentEvents == 1 && evName == "Bob" && evMode == "Skirmish" && evFirst, "C11 ack pending ⇒ State=InviteSent，InvitationSent 恰好 1 次（对手名 Bob · Skirmish · 先手=true）");
            Tr(SocialCloudDuelBridge.ActiveInvitationId == "duel-101" && SocialCloudDuelBridge.ActiveTargetPid == "p-bob" && SocialCloudDuelBridge.ActiveMode == "Skirmish" && ChallengeManager.TargetInvitationId == "duel-101", "C12 活动邀请/目标/模式与 ChallengeManager.TargetInvitationId 同步");
            Tr(!SocialCloudDuelBridge.HasSendInFlight && SocialCloudDuelBridge.SendCount == 1, "C13 ack 后在途发送清空、SendCount=1");

            // ---- 在途/活动期间重复点模式：busy 提示、不再发 ----
            bool dupHandled = SocialCloudDuelBridge.TryHandleDuelModePressed("Classic", "Bob", "p-bob", out bool dummy);
            Tr(dupHandled && !dummy && fake.CountOp("duel.send") == 1 && ChallengeManager.State == DuelState.InviteSent && sentEvents == 1, "C14 活动邀请期间重复点模式：cloud 接管但不发第二条 duel.send、不重复抛事件、状态不变");

            // ---- 自己发出的 pending 回显 + 重复：不入队、不再抛事件 ----
            SocialCloudDuelBridge.Tick(2f);
            var inbox1 = fake.FindLast("duel.inbox");
            Tr(inbox1 != null && inbox1 != inbox0 && SocialCloudDuelBridge.Cursor == 0, "C15 2s 后第二轮 duel.inbox（cursor 仍 0）");
            long lastNow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string inv101b = InvitationJson("duel-101", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "pending", 101, Math.Max(created, lastNow), Math.Max(expires, lastNow + 300000));
            fake.Respond(inbox1, 200, InboxJson(101, lastNow, inv101b));
            Tr(ChallengeData.PendingCount == 0 && SocialCloudDuelBridge.IncomingAddedCount == 0 && sentEvents == 1 && ChallengeManager.State == DuelState.InviteSent, "C16 自己发出的 pending 回显绝不入挂起队列/不重抛事件；仍 InviteSent");
            Eq(SocialCloudDuelBridge.Cursor, 101L, "C17 inbox cursor 推进到 101");
            SocialCloudDuelBridge.Tick(2f);
            var inboxDup = fake.FindLast("duel.inbox");
            fake.Respond(inboxDup, 200, InboxJson(101, lastNow, inv101b));
            Tr(ChallengeData.PendingCount == 0 && sentEvents == 1 && SocialCloudDuelBridge.KnownInvitationCount == 1, "C18 重复回显同一 pending（updatedSeq 不增）：去重、不重复入队/不重复提示");
            Tr(SocialCloudDuelBridge.OutgoingResolvedCount == 0 && SocialCloudDuelBridge.CancelCount == 0, "C19 尚无终态/撤回计数");

            // ---- 发起方取消（仍在 pending）：duel.cancel → 已确认 cancelled ----
            ChallengeManager.CancelDueling(true);
            var cancel1 = fake.FindLast("duel.cancel");
            Tr(cancel1 != null && Has(cancel1.Body, "duel-101"), "C20 等待窗「取消」/CancelDueling：duel.cancel{id=duel-101}");
            Tr(ChallengeManager.State == DuelState.Idle && string.IsNullOrEmpty(SocialCloudDuelBridge.ActiveInvitationId) && SocialCloudDuelBridge.CancelCount == 1, "C21 本地立即复位 Idle、活动邀请清空、CancelCount=1");
            fake.Respond(cancel1, 200, CancelAckCancelled);
            Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 0 && SocialCloudDuelBridge.AbandonedResolvedCount == 0, "C22 正常在线取消成功：不进入「断线放弃」表");
            ChallengeManager.InvitationSent -= onSent;
        }
        finally { ChallengeManager.InvitationSent -= onSent; }

        // ---- 取消被服务器按终态拒绝：对方已接受 ⇒ 如实收口 accepted（不再误报「未送达/等 TTL」）----
        long c2Now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ChallengeManager.ClearDuelAttemptForTest();
        ChallengeManager.HandleDuelModePressed("Classic", "Bob", "p-bob");
        var send2 = fake.FindLast("duel.send");
        string inv102pending = InvitationJson("duel-102", "p-alice", "alice", "p-bob", "bob", "Classic", true, "pending", 102, c2Now, c2Now + 300000);
        fake.Respond(send2, 200, SendAck(inv102pending, 11));
        Tr(ChallengeManager.State == DuelState.InviteSent && SocialCloudDuelBridge.ActiveInvitationId == "duel-102" && SocialCloudDuelBridge.ActiveMode == "Classic", "C23（前提）第二条邀请 duel-102 已 InviteSent（经典）");
        int resolvedBefore = SocialCloudDuelBridge.OutgoingResolvedCount;
        ChallengeManager.CancelDueling(true);
        var cancel2 = fake.FindLast("duel.cancel");
        Tr(cancel2 != null && Has(cancel2.Body, "duel-102") && ChallengeManager.State == DuelState.Idle, "C24 本地点取消立即复位并发 duel.cancel{duel-102}");
        fake.Respond(cancel2, 409, CancelRejectedAccepted);
        Tr(SocialCloudDuelBridge.LastResolvedInvitationId == "duel-102" && SocialCloudDuelBridge.LastResolvedState == "accepted" && SocialCloudDuelBridge.OutgoingResolvedCount == resolvedBefore + 1, "C25 cancel 被拒 duel_not_pending+state=accepted ⇒ 按服务器终态收口 accepted（LastResolvedState=accepted，OutgoingResolved+1）");
        Tr(SocialCloudDuelBridge.LastError == "cancel:duel_not_pending", "C26 原始错误码保留在 LastError 供诊断（不伪装撤回成功）");
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 0, "C27 终态拒绝属正常收口，不进入断线待清理");
        SocialCloudDuelBridge.Tick(2f);
        var inboxAfter102 = fake.FindLast("duel.inbox");
        string inv102accepted = InvitationJson("duel-102", "p-alice", "alice", "p-bob", "bob", "Classic", true, "accepted", 105, c2Now, c2Now + 300000);
        fake.Respond(inboxAfter102, 200, InboxJson(105, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), inv102accepted));
        Tr(SocialCloudDuelBridge.OutgoingResolvedCount == resolvedBefore + 1 && SocialCloudDuelBridge.LastResolvedState == "accepted", "C28 随后 inbox 的 accepted 终态是重复确认：不再二次计数/不重复提示");
        Tr(NetMatchmaking.InLobbyMatch == false && NetMatchmaking.HasOpponent == false && ChallengeManager.State == DuelState.Idle, "C29 接受/取消全程未调用开局：NetMatchmaking 未进入匹配/无对手、State Idle（只信令不开局）");

        // ================= 收到方视角：换号 bob =================
        SocialCloudRuntime.Logout();
        SocialCloudDuelBridge.Tick(0f);
        var loginB = DoLogin(fake, "bob", "p-bob", "sess-bob-1");
        Tr(loginB != null && loginB.Success && SocialCloudRuntime.Status.Pid == "p-bob", "C30（前提）切换为 bob 在线 pid=p-bob");
        if (loginB == null || !loginB.Success) return;
        SocialCloudDuelBridge.Tick(0f);
        var inboxB0 = fake.FindLast("duel.inbox");
        Tr(inboxB0 != null && Has(inboxB0.Body, "\"since\":0"), "C31 新会话首拍 duel.inbox since=0");
        long tB = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string inv103pending = InvitationJson("duel-103", "p-alice", "alice", "p-bob", "bob", "Skirmish", false, "pending", 201, tB, tB + 300000);
        fake.Respond(inboxB0, 200, InboxJson(201, tB, inv103pending));
        Tr(SocialCloudDuelBridge.IncomingAddedCount == 1 && SocialCloudDuelBridge.PendingMappedCount == 1 && ChallengeData.PendingCount == 1, "C32 bob 收到 alice 的 pending 邀请：入挂起队列 pending=1");
        var pend = ChallengeData.PendingPracticeMatches;
        var pc = pend != null && pend.Count > 0 ? pend[0] : null;
        Tr(pc != null && pc.IsCloudInvitation && pc.InvitationId == "duel-103" && pc.PlayerName == "alice" && pc.ModeKey == "Skirmish" && pc.PlayerFirst == false && pc.FromPid == "p-alice" && pc.ToPid == "p-bob", "C33 PracticeChallenge 保真：id/FromPid/ToPid/名字/模式/先手位（playFirst=false 原样带过，不在信令层改规则）");
        Tr(ChallengeManager.State == DuelState.Idle, "C34 收到邀请不改发起方状态机（bob State 仍 Idle，挂起走 ChallengeData）");

        // 重复 pending 回显：不重复入队/不重复 toast
        SocialCloudDuelBridge.Tick(2f);
        var inboxBDup = fake.FindLast("duel.inbox");
        fake.Respond(inboxBDup, 200, InboxJson(201, tB, inv103pending));
        Tr(SocialCloudDuelBridge.IncomingAddedCount == 1 && ChallengeData.PendingCount == 1, "C35 重复 pending 回显（同 updatedSeq）：去重，不重复入队");

        // 接受：只发 respond accept=true；ack accepted → 移出挂起；不开局
        bool acceptedSync = SocialCloudDuelBridge.TryAcceptIncoming(pc);
        var respondAccept = fake.FindLast("duel.respond");
        Tr(respondAccept != null && Has(respondAccept.Body, "duel-103") && Has(respondAccept.Body, "\"accept\":true"), "C36 点接受 ⇒ duel.respond{id=duel-103, accept=true}");
        Tr(!acceptedSync && ChallengeData.PendingCount == 1 && ChallengeManager.State == DuelState.Idle, "C37 accept ack 前：仍挂起、State Idle、未提前宣称接受成功");
        bool againWhileInFlight = SocialCloudDuelBridge.TryAcceptIncoming(pc);
        Tr(!againWhileInFlight && fake.CountOp("duel.respond") == 1 && AcceptedRespondCount(fake) == 1 && SocialCloudDuelBridge.RespondCount == 1, "C38 同一邀请应答在途时重复点接受被忽略（不再发第二个 duel.respond、RespondCount 不增）");
        long tB2 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string inv103accepted = InvitationJson("duel-103", "p-alice", "alice", "p-bob", "bob", "Skirmish", false, "accepted", 203, tB, tB + 300000);
        fake.Respond(respondAccept, 200, RespondAck(inv103accepted, false, 13));
        Tr(ChallengeData.PendingCount == 0 && SocialCloudDuelBridge.PendingMappedCount == 0 && SocialCloudDuelBridge.RespondCount == 1, "C39 服务器 ack accepted：挂起移出（pending=0）、RespondCount=1");
        Tr(SocialCloudDuelBridge.LastError == "" && SocialCloudDuelBridge.OutgoingResolvedCount == resolvedBefore + 1, "C40 bob 接受不改 alice 侧计数、无错误残留");
        Tr(ChallengeManager.TargetPlayerName == "alice" && ChallengeManager.TargetModeKey == "Skirmish" && ChallengeManager.TargetPlayerFirst == false && ChallengeManager.State == DuelState.Idle, "C41 接受后只记本地元数据（alice/Skirmish/先手位），State 保持 Idle、不调 TryChallengeMatchStart");
        Tr(NetMatchmaking.InLobbyMatch == false && NetMatchmaking.HasOpponent == false && NetMatchmaking.Waiting == false, "C42 接受全程不开局：NetMatchmaking 未进入匹配/等待/有对手");
        // 重复 ack / 迟到终态：幂等
        fake.Respond(respondAccept, 200, RespondAck(inv103accepted, true, 13));
        SocialCloudDuelBridge.Tick(2f);
        var inboxBAccepted = fake.FindLast("duel.inbox");
        fake.Respond(inboxBAccepted, 200, InboxJson(203, tB2, inv103accepted));
        Tr(ChallengeData.PendingCount == 0 && SocialCloudDuelBridge.IncomingAddedCount == 1 && SocialCloudDuelBridge.RespondCount == 1, "C43 重复 accept ack（already）与随后 inbox accepted 终态：不重复入队/不重复计数/不回退状态");

        // 拒绝：duel.respond accept=false
        SocialCloudDuelBridge.Tick(2f);
        var inboxB2 = fake.FindLast("duel.inbox");
        string inv104pending = InvitationJson("duel-104", "p-alice", "alice", "p-bob", "bob", "Classic", true, "pending", 204, tB, tB + 300000);
        fake.Respond(inboxB2, 200, InboxJson(204, tB2, inv104pending));
        Tr(ChallengeData.PendingCount == 1 && SocialCloudDuelBridge.IncomingAddedCount == 2, "C44 第二条 pending（duel-104 经典）入队");
        bool declined = ChallengeManager.CancelPracticeMatchAndRefresh("alice");
        var respondDecline = fake.FindLast("duel.respond");
        Tr(declined && respondDecline != null && Has(respondDecline.Body, "duel-104") && Has(respondDecline.Body, "\"accept\":false"), "C45 收到方拒绝/撤挂起（原版入口 CancelPracticeMatchAndRefresh）⇒ 立即移出本地并 duel.respond accept=false");
        Tr(ChallengeData.PendingCount == 0 && ChallengeManager.State == DuelState.Idle, "C46 拒绝后挂起=0、State 仍 Idle");
        string inv104declined = InvitationJson("duel-104", "p-alice", "alice", "p-bob", "bob", "Classic", true, "declined", 205, tB, tB + 300000);
        fake.Respond(respondDecline, 200, RespondAck(inv104declined, false, 14));
        Tr(SocialCloudDuelBridge.RespondCount == 2 && ChallengeData.PendingCount == 0 && SocialCloudDuelBridge.IncomingAddedCount == 2, "C47 拒绝 ack declined 收口幂等（不重新入队、不重复计数）");

        // 发送方撤回：inbox terminal cancelled 清掉 bob 的挂起
        SocialCloudDuelBridge.Tick(2f);
        var inboxB3 = fake.FindLast("duel.inbox");
        string inv105pending = InvitationJson("duel-105", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "pending", 206, tB, tB + 300000);
        fake.Respond(inboxB3, 200, InboxJson(206, tB2, inv105pending));
        Tr(ChallengeData.PendingCount == 1 && SocialCloudDuelBridge.IncomingAddedCount == 3, "C48 第三条 pending（duel-105）入队");
        SocialCloudDuelBridge.Tick(2f);
        var inboxB4 = fake.FindLast("duel.inbox");
        string inv105cancelled = InvitationJson("duel-105", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "cancelled", 207, tB, tB + 300000);
        fake.Respond(inboxB4, 200, InboxJson(207, tB2, inv105cancelled));
        Tr(ChallengeData.PendingCount == 0 && SocialCloudDuelBridge.PendingMappedCount == 0 && SocialCloudDuelBridge.IncomingAddedCount == 3, "C49 inbox 终态 cancelled（对方撤回）：挂起移除、不重复计入队");

        // 本地到期看门狗（收到方）：服务器终态没到，按 expiresAtMs + 宽限 本地收口
        SocialCloudDuelBridge.Tick(2f);
        var inboxB5 = fake.FindLast("duel.inbox");
        long tExp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string inv106expired = InvitationJson("duel-106", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "pending", 208, tExp - 310000, tExp - 10000);
        fake.Respond(inboxB5, 200, InboxJson(208, tExp, inv106expired));
        Tr(ChallengeData.PendingCount == 1 && SocialCloudDuelBridge.IncomingAddedCount == 4, "C50 第四条 pending（duel-106，expiresAtMs 已过 10s）先按服务器原样入队");
        int expBefore = SocialCloudDuelBridge.LocalExpiryCount;
        SocialCloudDuelBridge.Tick(0f);
        Tr(SocialCloudDuelBridge.LocalExpiryCount == expBefore + 1 && ChallengeData.PendingCount == 0 && SocialCloudDuelBridge.PendingMappedCount == 0, "C51 本地到期看门狗：收到方的过期 pending 自动移出挂起队列（LocalExpiryCount+1），不等服务器终态");
        Tr(SocialCloudDuelBridge.KnownInvitationCount >= 1, "C52 本地收口的邀请仍在已知表（幂等防回退）");
        // 迟到的服务器终态：即使与本地临时 expired 不同，也以服务器为准、不重新入队
        SocialCloudDuelBridge.Tick(2f);
        var inboxB6 = fake.FindLast("duel.inbox");
        string inv106override = InvitationJson("duel-106", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "accepted", 210, tExp - 310000, tExp - 10000);
        fake.Respond(inboxB6, 200, InboxJson(210, tExp, inv106override));
        Tr(ChallengeData.PendingCount == 0 && SocialCloudDuelBridge.IncomingAddedCount == 4 && SocialCloudDuelBridge.LocalExpiryCount == expBefore + 1, "C53 服务器权威终态覆盖 local_ttl 临时终态：不重新入队、不再计入队、看门狗不重复计数");

        // ================= 回到 alice：断线放弃的外发邀请重连清理 =================
        SocialCloudRuntime.Logout();
        SocialCloudDuelBridge.Tick(0f);
        var loginA2 = DoLogin(fake, "alice", "p-alice", "sess-alice-3");
        Tr(loginA2 != null && loginA2.Success && SocialCloudRuntime.Status.Pid == "p-alice", "C54（前提）切回 alice 在线");
        if (loginA2 == null || !loginA2.Success) return;
        SocialCloudDuelBridge.Tick(0f);
        var inboxA3 = fake.FindLast("duel.inbox");
        Tr(inboxA3 != null && Has(inboxA3.Body, "\"since\":0"), "C55 alice 新会话 duel.inbox since=0（游标随会话清零）");
        long t3 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        fake.Respond(inboxA3, 200, InboxJson(105, t3));
        Eq(fake.CountOp("duel.cancel"), 2, "C56 此刻只有前两条正常取消的 duel.cancel（无残留待清理）");

        // ---- 发送 duel-201 → 在线后掉线（Logout 模拟降级/离线）→ 重连自动补撤回 → 409 accepted 如实告知 ----
        ChallengeManager.ClearDuelAttemptForTest();
        ChallengeManager.HandleDuelModePressed("Classic", "Bob", "p-bob");
        var send201 = fake.FindLast("duel.send");
        long e201 = t3 + 300000;
        string inv201pending = InvitationJson("duel-201", "p-alice", "alice", "p-bob", "bob", "Classic", true, "pending", 301, t3, e201);
        fake.Respond(send201, 200, SendAck(inv201pending, 20));
        Tr(ChallengeManager.State == DuelState.InviteSent && SocialCloudDuelBridge.ActiveInvitationId == "duel-201", "C57（前提）duel-201 已 InviteSent");
        int outBefore201 = SocialCloudDuelBridge.OutgoingResolvedCount;
        int cancelBefore201 = fake.CountOp("duel.cancel");
        SocialCloudRuntime.Logout();
        SocialCloudDuelBridge.Tick(0f);
        Tr(ChallengeManager.State == DuelState.Idle && string.IsNullOrEmpty(SocialCloudDuelBridge.ActiveInvitationId), "C58 掉线/登出当拍：本地 State 回 Idle、活动邀请清空（不留悬空等待）");
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 1 && SocialCloudDuelBridge.AbandonedResolvedCount == 0, "C59 被放弃的外发邀请记入待清理（AbandonedOutgoingCount=1）");
        Eq(fake.CountOp("duel.cancel"), cancelBefore201, "C60 离线时不发 duel.cancel（无网络）");
        Tr(SocialCloudDuelBridge.OutgoingResolvedCount == outBefore201, "C61 离线当拍不宣称已收口");

        var loginA3 = DoLogin(fake, "alice", "p-alice", "sess-alice-4");
        Tr(loginA3 != null && loginA3.Success, "C62（前提）同一账号 alice 重连成功");
        if (loginA3 == null || !loginA3.Success) return;
        int callsBeforeReconnectTick = fake.Calls.Count;
        SocialCloudDuelBridge.Tick(0f);
        var cancel201 = fake.FindLast("duel.cancel");
        var inboxA4 = fake.FindLast("duel.inbox");
        Tr(cancel201 != null && Has(cancel201.Body, "duel-201") && fake.CountOp("duel.cancel") == cancelBefore201 + 1, "C63 重连首拍自动补发 duel.cancel{duel-201}（断线清理；同一账号 pid）");
        Tr(inboxA4 != null && Has(inboxA4.Body, "\"since\":0"), "C64 重连首拍同时恢复 duel.inbox since=0");
        Tr(ChallengeManager.State == DuelState.Idle, "C65 重连补撤回不改本地状态（仍 Idle）");
        // 服务器说：已 accepted（对方在掉线期间接受了）
        fake.Respond(cancel201, 409, CancelRejectedAccepted);
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 0 && SocialCloudDuelBridge.AbandonedResolvedCount == 1, "C66 补撤回被拒 duel_not_pending(state=accepted)：待清理收口（AbandonedOutgoing=0, Resolved=1）");
        Tr(SocialCloudDuelBridge.LastResolvedInvitationId == "duel-201" && SocialCloudDuelBridge.LastResolvedState == "accepted" && SocialCloudDuelBridge.OutgoingResolvedCount == outBefore201 + 1, "C67 放弃的邀请按服务器真值收口为 accepted（LastResolved* 更新、OutgoingResolved+1，如实告知对方已接受）");
        long t4 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string inv201accepted = InvitationJson("duel-201", "p-alice", "alice", "p-bob", "bob", "Classic", true, "accepted", 305, t3, e201);
        fake.Respond(inboxA4, 200, InboxJson(305, t4, inv201accepted));
        Tr(SocialCloudDuelBridge.AbandonedResolvedCount == 1 && SocialCloudDuelBridge.OutgoingResolvedCount == outBefore201 + 1, "C68 随后 inbox accepted 终态不再重复收口/不重复 toast");

        // ---- 待清理撤回遇到传输失败：保留跟踪并按轮询节拍重试；成功后收口 ----
        ChallengeManager.ClearDuelAttemptForTest();
        ChallengeManager.HandleDuelModePressed("Skirmish", "Bob", "p-bob");
        var send202 = fake.FindLast("duel.send");
        string inv202pending = InvitationJson("duel-202", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "pending", 310, t4, t4 + 300000);
        fake.Respond(send202, 200, SendAck(inv202pending, 21));
        Tr(ChallengeManager.State == DuelState.InviteSent && SocialCloudDuelBridge.ActiveInvitationId == "duel-202", "C69（前提）duel-202 已 InviteSent");
        SocialCloudRuntime.Logout();
        SocialCloudDuelBridge.Tick(0f);
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 1 && ChallengeManager.State == DuelState.Idle, "C70 再次掉线：duel-202 进入待清理");
        int cancelBefore202 = fake.CountOp("duel.cancel");
        var loginA4 = DoLogin(fake, "alice", "p-alice", "sess-alice-5");
        Tr(loginA4 != null && loginA4.Success, "C71（前提）alice 再次重连成功");
        if (loginA4 == null || !loginA4.Success) return;
        SocialCloudDuelBridge.Tick(0f);
        var cancel202a = fake.FindLast("duel.cancel");
        var inboxA5 = fake.FindLast("duel.inbox");
        Tr(cancel202a != null && Has(cancel202a.Body, "duel-202") && fake.CountOp("duel.cancel") == cancelBefore202 + 1, "C72 重连首拍补发 duel.cancel{duel-202}");
        fake.Respond(cancel202a, 0, "", "network");
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 1 && SocialCloudDuelBridge.AbandonedResolvedCount == 1, "C73 补撤回传输失败：不当作已取消、待清理保留（AbandonedOutgoing=1）");
        Tr(SocialCloudRuntime.Mode == SocialCloudMode.DegradedOffline, "C74（环境事实）业务 op 传输失败使运行时降级回退（保留令牌/身份）");
        // 降到离线清理后重新登录，下一轮轮询节拍重试
        SocialCloudRuntime.Logout();
        SocialCloudDuelBridge.Tick(0f);
        var loginA5 = DoLogin(fake, "alice", "p-alice", "sess-alice-6");
        Tr(loginA5 != null && loginA5.Success, "C75（前提）传输失败降级后重新登录 alice 成功");
        if (loginA5 == null || !loginA5.Success) return;
        int cancelBeforeRetry = fake.CountOp("duel.cancel");
        SocialCloudDuelBridge.Tick(0f);
        var inboxA6 = fake.FindLast("duel.inbox");
        if (fake.CountOp("duel.cancel") == cancelBeforeRetry) { SocialCloudDuelBridge.Tick(2f); inboxA6 = fake.FindLast("duel.inbox"); }
        var cancel202b = fake.FindLast("duel.cancel");
        Tr(cancel202b != null && cancel202b != cancel202a && Has(cancel202b.Body, "duel-202") && fake.CountOp("duel.cancel") >= cancelBeforeRetry + 1, "C76 未确认的补撤回未被遗忘：下一轮轮询节拍重新发送 duel.cancel{duel-202}");
        string inv202cancelled = InvitationJson("duel-202", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "cancelled", 312, t4, t4 + 300000);
        fake.Respond(cancel202b, 200, RespondAck(inv202cancelled, false, 22));
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 0 && SocialCloudDuelBridge.AbandonedResolvedCount == 2 && SocialCloudDuelBridge.LastResolvedState == "cancelled", "C77 重试撤回成功：待清理收口为 cancelled（Resolved=2）");
        if (inboxA6 != null && inboxA6.Callback != null)
        {
            // inboxA6 若尚未回包可能仍挂着 _inboxInFlight；回一个空页避免影响后续拍
            if (SocialCloudDuelBridge.InboxInFlight) fake.Respond(inboxA6, 200, InboxJson(312, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        }
        SocialCloudDuelBridge.Tick(2f);
        var inboxA7 = fake.FindLast("duel.inbox");
        if (inboxA7 != null && inboxA7 != inboxA6 && SocialCloudDuelBridge.InboxInFlight) fake.Respond(inboxA7, 200, InboxJson(312, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

        // ---- 外发邀请本地到期看门狗 ----
        long t5 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ChallengeManager.ClearDuelAttemptForTest();
        ChallengeManager.HandleDuelModePressed("Skirmish", "Bob", "p-bob");
        var send203 = fake.FindLast("duel.send");
        Tr(send203 != null && Has(send203.Body, "p-bob") && ChallengeManager.State == DuelState.Idle && SocialCloudDuelBridge.HasSendInFlight, "C78（前提）新邀请 duel.send 已派发：ack 前 State 仍 Idle、HasSendInFlight=true（不提前置 InviteSent）");
        if (send203 == null) return;
        string inv203short = InvitationJson("duel-203", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "pending", 320, t5 - 320000, t5 - 20000);
        fake.Respond(send203, 200, SendAck(inv203short, 23));
        Tr(ChallengeManager.State == DuelState.InviteSent && SocialCloudDuelBridge.ActiveInvitationId == "duel-203", "C79 ack pending 时服务器给的 expiresAtMs 已过期 ⇒ ack 仍先按服务器原样进入 InviteSent");
        int exp2 = SocialCloudDuelBridge.LocalExpiryCount;
        int resBefore203 = SocialCloudDuelBridge.OutgoingResolvedCount;
        SocialCloudDuelBridge.Tick(0f);
        Tr(SocialCloudDuelBridge.LocalExpiryCount == exp2 + 1 && SocialCloudDuelBridge.OutgoingResolvedCount == resBefore203 + 1, "C80 本地到期看门狗（外发）：过期邀请自动收口（LocalExpiryCount+1、OutgoingResolved+1）");
        Tr(ChallengeManager.State == DuelState.Idle && string.IsNullOrEmpty(SocialCloudDuelBridge.ActiveInvitationId) && SocialCloudDuelBridge.LastResolvedState == "expired" && SocialCloudDuelBridge.LastResolvedInvitationId == "duel-203", "C81 看门狗收口后 State 回 Idle、Active 清空、LastResolvedState=expired（不等到 2s 轮询/不无限挂等待窗）");
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 0, "C82 看门狗收口属到期，不进断线待清理/不补 cancel");
        // 回包后轮询：服务器权威终态 expired 不重复收口
        if (SocialCloudDuelBridge.InboxInFlight) { var pendingInbox = fake.FindLast("duel.inbox"); fake.Respond(pendingInbox, 200, InboxJson(312, t5)); }
        SocialCloudDuelBridge.Tick(2f);
        var inboxA8 = fake.FindLast("duel.inbox");
        string inv203expired = InvitationJson("duel-203", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "expired", 325, t5 - 320000, t5 - 20000);
        fake.Respond(inboxA8, 200, InboxJson(325, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), inv203expired));
        Tr(SocialCloudDuelBridge.LocalExpiryCount == exp2 + 1 && SocialCloudDuelBridge.OutgoingResolvedCount == resBefore203 + 1, "C83 服务器 expired 终态到达：与本地临时终态一致，不重复计数/不重复提示");

        // ---- 孤儿清理：重连换了账号 ⇒ 不拿新账号令牌取消旧账号邀请 ----
        ChallengeManager.ClearDuelAttemptForTest();
        ChallengeManager.HandleDuelModePressed("Skirmish", "Bob", "p-bob");
        var send204 = fake.FindLast("duel.send");
        long t6 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string inv204pending = InvitationJson("duel-204", "p-alice", "alice", "p-bob", "bob", "Skirmish", true, "pending", 330, t6, t6 + 300000);
        fake.Respond(send204, 200, SendAck(inv204pending, 24));
        Tr(SocialCloudDuelBridge.ActiveInvitationId == "duel-204", "C84（前提）duel-204 已 InviteSent");
        SocialCloudRuntime.Logout();
        SocialCloudDuelBridge.Tick(0f);
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 1 && ChallengeManager.State == DuelState.Idle, "C85 掉线后 duel-204 记入待清理（属于 p-alice）");
        int cancel204Before = fake.CountOpBody("duel.cancel", "duel-204");
        var loginOther = DoLogin(fake, "bob", "p-bob", "sess-bob-2");
        Tr(loginOther != null && loginOther.Success && SocialCloudRuntime.Status.Pid == "p-bob", "C86（前提）重连的是另一个账号 bob");
        if (loginOther == null || !loginOther.Success) return;
        SocialCloudDuelBridge.Tick(0f);
        Tr(SocialCloudDuelBridge.AbandonedOutgoingCount == 0, "C87 换号重连：旧账号的待清理跟踪被丢弃（AbandonedOutgoing=0）");
        Eq(fake.CountOpBody("duel.cancel", "duel-204"), cancel204Before, "C88 ⛔ 不拿 bob 的令牌对 alice 的邀请发 duel.cancel（旧邀请交服务器 TTL 过期）");
        Tr(SocialCloudDuelBridge.AbandonedResolvedCount == 2, "C89 换号丢弃不计入「按终态收口」（Resolved 仍 2）");
    }

    static int AcceptedRespondCount(FakeTransport fake)
    {
        int n = 0;
        for (int i = 0; i < fake.Calls.Count; i++)
            if (Has(fake.Calls[i].Url, "op=duel.respond") && Has(fake.Calls[i].Body, "\"accept\":true")) n++;
        return n;
    }

    // ============================================================ D 聊天：跨账号回退隔离 + 同账号降级回退保留

    static void SectionD_ChatCrossAccount()
    {
        MenuCheck.Section(_sink, "D 聊天：发送未确认期间登出/换号 ⇒ 旧账号不写共用表；同账号传输降级仍本机回退+如实提示");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-d");
        Tr(login != null && login.Success && SocialCloudRuntime.Status.IsCloudOnline, "D0（前提）alice 在线");
        if (login == null || !login.Success) return;
        SocialCloudChatBridge.ResetForTest();
        SocialOfflineStore.BeginTestIsolation();
        Tr(SocialCloudChatBridge.IsChannelCloudActive("Global"), "D1（前提）云在线 Global 归云接管");

        var tpl = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeMessage, Channel = "Global", Sender = "alice", Mine = true, Text = "ghost-after-logout-469", TimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
        bool dispatched = SocialCloudChatBridge.TryBeginSendOnChannel("Global", "ghost-after-logout-469", tpl);
        var sendCall = fake.FindLast("chat.send");
        Tr(dispatched && sendCall != null && Has(sendCall.Body, "ghost-after-logout-469") && SocialCloudChatBridge.SendDispatchCount == 1, "D2 已派发 chat.send（回执前不写表）");
        Eq(CountText("ghost-after-logout-469"), 0, "D3 回执前本地表无该消息");
        SocialCloudRuntime.Logout();
        fake.Respond(sendCall, 200, "{\"ok\":true,\"message\":{\"id\":9001,\"channel\":\"Global\",\"senderPid\":\"p-alice\",\"senderName\":\"alice\",\"text\":\"ghost-after-logout-469\",\"ts\":" + Now + "},\"id\":9001,\"rev\":1}");
        Tr(SocialCloudChatBridge.SessionChangedDropCount == 1 && SocialCloudChatBridge.SendAckCount == 0, "D4 回包到达时会话世代已变（cancelled）：不记 Ack 成功，计 SessionChangedDropCount=1");
        Eq(CountText("ghost-after-logout-469"), 0, "D5 跨账号隔离：旧账号 alice 的回退行不写进共用聊天表（0 条）");
        Eq(SocialCloudChatBridge.SendFallbackCount, 1, "D6 计一次失败回退（未成 Ack）");
        Tr(ChatPanel.LastOfflineNotice == SocialCloudChatBridge.SessionChangedDropNotice && SocialCloudChatBridge.SessionChangedDropNotice != SocialCloudChatBridge.OfflineSendFallbackNotice, "D7 向用户如实提示「登录状态已变化，不再回显」，不谎称仅本机回显");
        Tr(!Has(ChatPanel.LastOfflineNotice, "🔶"), "D8 玩家可见文案不含字体缺失的 🔶 符号");

        // ---- 对照：同账号传输降级仍走既有本机回退 ----
        SocialCloudChatBridge.ResetForTest();
        SocialOfflineStore.BeginTestIsolation();
        SocialCloudRuntime.Logout();
        var login2 = DoLogin(fake, "alice", "p-alice", "sess-alice-d2");
        Tr(login2 != null && login2.Success && SocialCloudChatBridge.IsChannelCloudActive("Global"), "D9（前提）同一账号 alice 重新在线");
        if (login2 == null || !login2.Success) return;
        var tpl2 = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeMessage, Channel = "Global", Sender = "alice", Mine = true, Text = "local-fallback-469", TimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
        bool dispatched2 = SocialCloudChatBridge.TryBeginSendOnChannel("Global", "local-fallback-469", tpl2);
        var sendCall2 = fake.FindLast("chat.send");
        Tr(dispatched2 && sendCall2 != null, "D10 派发第二条 chat.send");
        fake.Respond(sendCall2, 0, "", "network");
        Tr(SocialCloudRuntime.Mode == SocialCloudMode.DegradedOffline, "D11 传输失败 ⇒ 运行时降级回退（保留令牌/身份 pid）");
        Tr(SocialCloudChatBridge.SessionChangedDropCount == 0 && SocialCloudChatBridge.SendFallbackCount == 1, "D12 同账号降级：不走跨账号丢弃（SessionChangedDrop=0），按既有口径本机回退（SendFallback=1）");
        var fb = FindText("local-fallback-469");
        Tr(fb != null && fb.Mine && fb.ServerId == 0 && fb.Source == SocialData.ChatMessage.SourceCloudFallback && fb.Channel == "Global", "D13 同账号降级回退行：本机回显、Mine、ServerId=0、Source=CloudFallback、频道 Global（既有 C29–C31 口径不回退）");
        Tr(ChatPanel.LastOfflineNotice == SocialCloudChatBridge.OfflineSendFallbackNotice, "D14 回退时仍是「离线边界：消息未送达云端，仅在本机回显。」");
        Tr(!SocialCloudChatBridge.IsCloudOnline && SocialCloudChatBridge.PendingCloudTranslationCount == 0, "D15 降级后 IsCloudOnline=false（后续发送回旧本地路径）");
    }

    static int CountText(string text)
    {
        int n = 0;
        var all = SocialData.ChatMessages;
        for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].Text == text) n++;
        return n;
    }

    static SocialData.ChatMessage FindText(string text)
    {
        var all = SocialData.ChatMessages;
        for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].Text == text) return all[i];
        return null;
    }

    // ============================================================ E 联盟：资料卡邀请/取消走云 op（Pending 不乐观，Ack 才切换）

    const string Gid469 = "ally-469-a";

    static string StateLeaderOnly(long rev)
    {
        return "{\"ok\":true,\"current\":{\"id\":\"" + Gid469 + "\",\"name\":\"Ally469\",\"desc\":\"d\",\"region\":\"Global\",\"badgeId\":\"\",\"badgeTier\":0,\"role\":\"Leader\","
             + "\"members\":[{\"pid\":\"p-alice\",\"name\":\"alice\",\"role\":\"Leader\",\"isLeader\":true,\"joinedAtMs\":1}],"
             + "\"memberCount\":1,\"rev\":" + rev + ",\"createdAtMs\":1},\"invitations\":[],\"rev\":" + rev + ",\"serverTime\":" + Now + "}";
    }

    static void SectionE_AllianceInvite()
    {
        MenuCheck.Section(_sink, "E 联盟：自有云在线时资料卡 InvitePlayer/CancelInvitation 走 alliance.invite / cancelInvite；Pending 不乐观、Ack 才切换");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-e");
        Tr(login != null && login.Success && SocialCloudRuntime.Status.IsCloudOnline, "E0（前提）alice 在线（p-alice）");
        if (login == null || !login.Success) return;
        SocialCloudAllianceBridge.ResetForTest();

        SocialCloudAllianceBridge.Tick(0f);
        var stCall = fake.FindLast("alliance.state");
        var listCall = fake.FindLast("alliance.list");
        Tr(stCall != null && listCall != null, "E1 首拍发 alliance.state + alliance.list");
        fake.Respond(stCall, 200, StateLeaderOnly(5));
        fake.Respond(listCall, 200, "{\"ok\":true,\"groups\":[],\"total\":0,\"rev\":5,\"serverTime\":" + Now + "}");
        Tr(SocialData.AllianceCloudOverlayActive && SocialCloudAllianceBridge.CurrentGroupId == Gid469 && SocialCloudAllianceBridge.StateLoaded, "E2 云联盟 overlay 生效：当前盟 ally-469-a（领袖视角）");
        Tr(SocialData.AllianceInviteEligibility("p-carol", "carol") == "", "E3 领袖可邀请非成员的云账号 p-carol（资格判据通过）");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialCloudAllianceBridge.TrackedSentInviteCount == 0, "E4 邀请前：未邀请、外发跟踪 0");

        // 邀请：Pending → Ack
        var inviteRes = SocialData.AllianceInvitePlayer("p-carol", "carol");
        var invCall = fake.FindLast("alliance.invite");
        Tr(inviteRes.Pending && !inviteRes.Ok && !string.IsNullOrEmpty(inviteRes.OpId) && SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.PendingKind == "invite", "E5 InvitePlayer 云在线 ⇒ alliance.invite 已派发、返回 Pending（⛔ Ok=false，不提前成功）");
        Tr(invCall != null && Has(invCall.Body, "targetPid") && Has(invCall.Body, "p-carol") && Has(invCall.Body, "groupId") && Has(invCall.Body, Gid469) && Has(invCall.Body, "opId"), "E6 请求体：opId/groupId=ally-469-a/targetPid=p-carol");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceSentInviteCount == 0, "E7 Ack 前不乐观切换：按钮仍应是「邀请」（AllianceHasInvitedPlayer=false、SentInviteCount=0）");
        var busyInvite = SocialData.AllianceInvitePlayer("p-carol", "carol");
        Tr(!busyInvite.Ok && !busyInvite.Pending && fake.CountOp("alliance.invite") == 1, "E8 在途写未确认时再次邀请 ⇒ 本地拒绝（不再发第二个 alliance.invite）");
        string ackInvite = "{\"ok\":true,\"invitation\":{\"id\":\"ainv-469-1\",\"groupId\":\"" + Gid469 + "\",\"groupName\":\"Ally469\",\"fromPid\":\"p-alice\",\"fromName\":\"alice\",\"targetPid\":\"p-carol\",\"targetName\":\"carol\",\"state\":\"pending\",\"createdAtMs\":" + Now + ",\"expiresAtMs\":" + (Now + 86400000) + "},\"already\":false,\"rev\":6}";
        fake.Respond(invCall, 200, ackInvite);
        Tr(!SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.AckOkCount == 1, "E9 ack ok：清 Pending、LastOpSucceeded=true、AckOk=1");
        Tr(SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceSentInviteCount == 1 && SocialCloudAllianceBridge.TrackedSentInviteCount == 1, "E10 Ack 后按钮真值切换：已邀请（CancelInvitation）、外发跟踪 1 条（ainv-469-1）");

        // 取消邀请：按服务器邀请 id → Ack 后移除
        var cancelRes = SocialData.AllianceCancelInvitation("p-carol", "carol");
        var cancelCall = fake.FindLast("alliance.cancelInvite");
        Tr(cancelRes.Pending && !cancelRes.Ok && SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.PendingKind == "cancelInvite", "E11 CancelInvitation 云在线 ⇒ alliance.cancelInvite 已派发、返回 Pending");
        Tr(cancelCall != null && Has(cancelCall.Body, "invitationId") && Has(cancelCall.Body, "ainv-469-1") && Has(cancelCall.Body, "opId"), "E12 取消请求体带服务器邀请 id=ainv-469-1 + opId");
        Tr(SocialData.AllianceHasInvitedPlayer("p-carol", "carol"), "E13 取消 Ack 前仍显示已邀请（不乐观切回）");
        fake.Respond(cancelCall, 200, "{\"ok\":true,\"invitation\":{\"id\":\"ainv-469-1\",\"groupId\":\"" + Gid469 + "\",\"state\":\"cancelled\",\"targetPid\":\"p-carol\",\"targetName\":\"carol\"},\"already\":false,\"rev\":7}");
        Tr(!SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.AckOkCount == 2, "E14 取消 ack ok ⇒ 清 Pending、LastOpSucceeded、AckOk=2");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceSentInviteCount == 0 && SocialCloudAllianceBridge.TrackedSentInviteCount == 0, "E15 Ack 后移除外发跟踪：按钮恢复「邀请」（AllianceHasInvitedPlayer=false、SentInviteCount=0）");

        // 服务器拒绝（403 forbidden / 409 等）：不切换、不伪造成功
        var invRes2 = SocialData.AllianceInvitePlayer("p-carol", "carol");
        var invCall2 = fake.FindLast("alliance.invite");
        Tr(invRes2.Pending && invCall2 != null && invCall2 != invCall, "E16 再次邀请派发新请求");
        fake.Respond(invCall2, 403, "{\"ok\":false,\"code\":\"forbidden\",\"error\":\"Moderator or higher role required\"}");
        Tr(!SocialCloudAllianceBridge.HasPendingOp && !SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.AckErrCount == 1 && SocialCloudAllianceBridge.LastError == "forbidden", "E17 403 forbidden：明确拒绝（非成功）、清 Pending、LastError=forbidden、AckErr=1");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialCloudAllianceBridge.TrackedSentInviteCount == 0, "E18 被拒后仍不显示已邀请（不伪造成功）");
    }
}
