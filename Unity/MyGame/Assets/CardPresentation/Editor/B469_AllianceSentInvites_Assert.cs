// B469_AllianceSentInvites_Assert.cs — 会话469 · 联盟外发邀请持久化：客户端消费 `alliance.state.sentInvites`（水合 / 对账 / 重启后取消）
//
// 🔶 自己设计（非原版 · 服务器相关）：断的是我们自建 `/__social` 联盟桥（SocialCloudAllianceBridge）对**新服务端纯追加字段** `sentInvites`
//    的客户端口径；不改原版行为。全程不联网：假传输注入回包，不读 env、不写玩家真档、不建真实窗口（真 Player 双端复验由主对话做）。
// 怎么跑：`Unity.exe -batchmode -quit -projectPath D:/4/Unity/MyGame -executeMethod B469_AllianceSentInvites_Assert.Run -logFile <log>`
// 覆盖（与服务端 `_tmp_view/s469_deploy/test_sent_invites.py` 对偶）：
//   A 旧服务端（响应无 `sentInvites` 键）：行为逐字同旧——本会话 Ack 后内存跟踪、后续旧格式轮询不清映射；重启后映射为空、取消报「没有找到可以取消的邀请。」且不发 op。
//   B 新服务端：启动首拍由 `sentInvites` 水合 `_sent` 与 overlay（2 条）→ 重启后取消发对 opId/invitationId → 取消在途时服务器快照先缺该条也保留映射 →
//     Ack 后清映射恢复「邀请」→ 再取消第二条 → 刷新对账清空。
//   C 过滤：非 pending（cancelled/accepted/declined/expired）、已过期（expiresAtMs<=serverTime）、到期边界、重复项、他团条目不显示；id 缺省回退 `id` 别名；
//     服务器后续不再列出即按权威移除（已接受后不再显示）。
//   D 邀请在途：Ack 前即便服务器快照已列新邀请也不提前点亮；Ack(pending) 后写入并显示；之后服务器 sentInvites 为空（如已接受）⇒ 移除。
//   E 降级：邀请人已是普通成员时仍水合自己的外发记录；取消被客户端角色闸拦住不派发（服务器端同口径 403，见 Python 测试）。
//   F 取消遇终态拒绝 409 invite_not_pending：既有局部收口移除水合映射、按钮恢复、随后 state 不复活。
// 断言数：A 10 + B 18 + C 13 + D 11 + E 6 + F 7 = 65 条 Tr（期望 Pass=65 Fail=0；截至交付仅 Roslyn 编译通过，Editor/Player 实跑由主对话执行）。
using System;
using System.Collections.Generic;
using CardPresentation;
using CardPresentation.Net;
using UnityEngine;

public static class B469_AllianceSentInvites_Assert
{
    static readonly CheckSink _sink = new CheckSink("[AllianceSent469] ");
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }

    const string Dev = "dev-social469-inv";
    const string Base = "http://127.0.0.1:1/t/pathtoken";
    const long Now = 1798000000000L;      // 夹具基准「服务器时间」（毫秒）
    const string Gid = "ally-469-s";
    const string Gname = "Ally469Sent";

    // ============================================================ 假传输（记账 + 可按调用精准回包；与 B469_SocialCloud_Assert 同形，独立一份避免互相改）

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

        public void Respond(FakeCall c, int status, string body)
        {
            if (c == null || c.Callback == null) return;
            c.Callback(new SocialCloudHttpResponse { Status = status, Body = body ?? "", ErrorCode = "", Error = "" });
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
    }

    static bool Has(string hay, string needle) { return !string.IsNullOrEmpty(hay) && hay.IndexOf(needle, StringComparison.Ordinal) >= 0; }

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
        SocialCloudRuntime.Login(name, "pw-social469-inv", delegate(SocialCloudResult r) { got = r; });
        SocialCloudRuntime.PumpForTest(0f);
        return got;
    }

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

    // ============================================================ 夹具：按 social_v2.py `_alliance_state_locked` 补丁后实际回包形状（测试数据）

    static string StateBody(long rev, long serverTime, string role, bool newServer, string sentItemsJson, string invitationsJson = "[]")
    {
        bool leader = role == "Leader";
        return "{\"ok\":true,\"current\":{\"id\":\"" + Gid + "\",\"name\":\"" + Gname + "\",\"desc\":\"d\",\"region\":\"Global\",\"badgeId\":\"\",\"badgeTier\":0,\"role\":\"" + role + "\","
             + "\"members\":[{\"pid\":\"p-alice\",\"name\":\"alice\",\"role\":\"" + role + "\",\"isLeader\":" + (leader ? "true" : "false") + ",\"joinedAtMs\":1}],"
             + "\"memberCount\":1,\"rev\":" + rev + ",\"createdAtMs\":1},\"invitations\":" + (invitationsJson ?? "[]") + ","
             + (newServer ? ("\"sentInvites\":[" + (sentItemsJson ?? "") + "],") : "")
             + "\"rev\":" + rev + ",\"serverTime\":" + serverTime + ",\"serverTimeIso\":\"2026-12-27T10:00:00.000Z\"}";
    }

    /// <summary>补丁后服务端 sentInvites 的一项 = `_invite_public` 全字段 + invitationId 别名；alias=false 模拟只带 id（客户端应回退 id）。</summary>
    static string SentItem(string id, string targetPid, string targetName, long createdMs, long expiresMs, string state = "pending", string groupId = Gid, bool alias = true)
    {
        return "{\"id\":\"" + id + "\"," + (alias ? "\"invitationId\":\"" + id + "\"," : "")
             + "\"groupId\":\"" + groupId + "\",\"groupName\":\"" + Gname + "\",\"fromPid\":\"p-alice\",\"fromName\":\"alice\","
             + "\"targetPid\":\"" + targetPid + "\",\"targetName\":\"" + targetName + "\",\"state\":\"" + state + "\","
             + "\"createdAtMs\":" + createdMs + ",\"expiresAtMs\":" + expiresMs + ",\"respondedAt\":null,\"respondedAtMs\":null,\"resolvedBy\":null}";
    }

    static string InviteAck(string id, string targetPid, string targetName, string state, long rev, bool already = false)
    {
        return "{\"ok\":true,\"invitation\":{\"id\":\"" + id + "\",\"groupId\":\"" + Gid + "\",\"groupName\":\"" + Gname + "\",\"fromPid\":\"p-alice\",\"fromName\":\"alice\","
             + "\"targetPid\":\"" + targetPid + "\",\"targetName\":\"" + targetName + "\",\"state\":\"" + state + "\",\"createdAtMs\":" + Now + ",\"expiresAtMs\":" + (Now + 86400000L) + ","
             + "\"respondedAt\":null,\"respondedAtMs\":null,\"resolvedBy\":null},\"already\":" + (already ? "true" : "false") + ",\"rev\":" + rev + "}";
    }

    static string CancelAck(string id, string targetPid, string targetName, long rev)
    {
        return "{\"ok\":true,\"invitation\":{\"id\":\"" + id + "\",\"groupId\":\"" + Gid + "\",\"groupName\":\"" + Gname + "\",\"fromPid\":\"p-alice\",\"fromName\":\"alice\","
             + "\"targetPid\":\"" + targetPid + "\",\"targetName\":\"" + targetName + "\",\"state\":\"cancelled\",\"createdAtMs\":" + (Now - 5000) + ",\"expiresAtMs\":" + (Now + 86400000L) + ","
             + "\"respondedAt\":\"2026-12-27T10:00:00.000Z\",\"respondedAtMs\":" + Now + ",\"resolvedBy\":\"p-alice\"},\"already\":false,\"rev\":" + rev + "}";
    }

    /// <summary>驱动桥发 alliance.state 并回包：优先用已存在的未回包轮询（如 Ack 后 ForceRefresh 立刻发的），否则推进 3.1s 让桥新发一次。</summary>
    sealed class Drv
    {
        public FakeTransport Fake;
        public FakeCall LastState;

        public void FeedNew(long rev, long serverTime, string role, string sentItemsJson, string invitationsJson = "[]")
        {
            var c = Next();
            Fake.Respond(c, 200, StateBody(rev, serverTime, role, true, sentItemsJson, invitationsJson));
        }

        public void FeedLegacy(long rev, long serverTime, string role = "Leader")
        {
            var c = Next();
            Fake.Respond(c, 200, StateBody(rev, serverTime, role, false, null));
        }

        FakeCall Next()
        {
            var c = Fake.FindLast("alliance.state");
            if (c == null || ReferenceEquals(c, LastState))
            {
                SocialCloudAllianceBridge.Tick(3.1f);
                c = Fake.FindLast("alliance.state");
            }
            LastState = c;
            return c;
        }
    }

    // 说明：Editor 断言程序集只能读 SocialData 的 public 读口 —— `AllianceHasInvitedPlayer` / `AllianceSentInviteCount` 在云叠加生效时
    // 读的就是桥投影到 overlay 的 `SentInvites`（TargetId + TargetName）；下面用「按 pid 查」「只按名字查」两种方式验证投影内容。

    // ============================================================ Run

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "B469 联盟外发邀请持久化：sentInvites 水合 / 旧服务端兼容 / 重启后取消 / 在途保护 / 过期与非 pending 过滤（假传输，不联网）");
        try
        {
            SectionA_LegacyServer();
            SectionB_HydrateAndCancelAfterRestart();
            SectionC_FilterAndServerAuthority();
            SectionD_InviteInFlight();
            SectionE_DemotedInviter();
            SectionF_TerminalReject();
        }
        catch (Exception e)
        {
            Debug.LogError("[AllianceSent469] 断言异常: " + e);
            Tr(false, "断言执行异常（见上方堆栈）：" + e.GetType().Name + " " + e.Message);
        }
        finally
        {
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
        Debug.Log("[AllianceSent469] 结果 Pass=" + Pass + " Fail=" + Fail);
    }

    // ============================================================ A 旧服务端（无 sentInvites 键）兼容

    static void SectionA_LegacyServer()
    {
        MenuCheck.Section(_sink, "A 旧服务端：响应无 sentInvites 键 ⇒ 逐字走旧行为（不报错、不清本会话映射；重启后仍不能取消、不发 op）");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-l");
        Tr(login != null && login.Success && SocialCloudRuntime.Status.IsCloudOnline, "A0（前提）alice 在线（p-alice）");
        if (login == null || !login.Success) return;
        SocialCloudAllianceBridge.ResetForTest();
        var drv = new Drv { Fake = fake };
        drv.FeedLegacy(5, Now);
        Tr(SocialCloudAllianceBridge.StateLoaded && SocialCloudAllianceBridge.StateOkCount == 1 && SocialCloudAllianceBridge.LastError == "", "A1 旧格式 state 正常解析：StateLoaded、StateOk=1、LastError 空（缺 sentInvites 不报错）");
        Tr(SocialData.AllianceCloudOverlayActive && SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialCloudAllianceBridge.CurrentGroupId == Gid, "A2 旧服务端：overlay 生效（当前盟 ally-469-s）、外发跟踪 0");

        var invRes = SocialData.AllianceInvitePlayer("p-carol", "carol");
        var invCall = fake.FindLast("alliance.invite");
        Tr(invRes.Pending && invCall != null && Has(invCall.Body, "\"targetPid\":\"p-carol\""), "A3 旧服务端：InvitePlayer 仍派发 alliance.invite 并返回 Pending");
        fake.Respond(invCall, 200, InviteAck("ainv-L1", "p-carol", "carol", "pending", 6));
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && SocialData.AllianceSentInviteCount == 1 && SocialData.AllianceHasInvitedPlayer("p-carol", "carol"), "A4 旧服务端：邀请 Ack 后本会话内存跟踪 1 条（按钮切「取消邀请」）");

        drv.FeedLegacy(6, Now + 1000);
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && SocialData.AllianceSentInviteCount == 1 && SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialCloudAllianceBridge.LastError == "", "A5 旧服务端：下一次无 sentInvites 的 state 轮询不会清掉内存映射（仍 1 条、已邀请=true）——不被新客户端误判为「服务器权威空表」");

        // 模拟客户端重启（同进程清静态态；旧服务端不会补发外发列表）
        SocialCloudAllianceBridge.ResetForTest();
        drv.LastState = fake.FindLast("alliance.state");
        drv.FeedLegacy(8, Now + 4000);
        Tr(SocialCloudAllianceBridge.StateLoaded && SocialCloudAllianceBridge.StatePollCount == 1 && SocialCloudAllianceBridge.StateOkCount == 1 && SocialCloudAllianceBridge.TrackedSentInviteCount == 0, "A6 旧服务端 + 重启（ResetForTest 后重拉 state）：解析正常、外发映射 0 条（旧限制原样）");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceSentInviteCount == 0, "A7 旧服务端重启后按钮回「邀请」（无持久化映射，旧行为）");
        int before = fake.CountOp("alliance.cancelInvite");
        var cancelRes = SocialData.AllianceCancelInvitation("p-carol", "carol");
        Tr(!cancelRes.Ok && !cancelRes.Pending && cancelRes.Error == "没有找到可以取消的邀请。", "A8 旧服务端重启后取消：本地失败「没有找到可以取消的邀请。」（旧行为）");
        Tr(fake.CountOp("alliance.cancelInvite") == before && !SocialCloudAllianceBridge.HasPendingOp, "A9 且不派发 alliance.cancelInvite、不留 Pending");
    }

    // ============================================================ B 新服务端：水合 → 重启后取消 → Ack 清映射 → 在途保护

    static void SectionB_HydrateAndCancelAfterRestart()
    {
        MenuCheck.Section(_sink, "B 新服务端：启动首拍由 sentInvites 水合 _sent → 重启后取消发对 opId/invitationId → 取消在途保留 → Ack 后恢复「邀请」");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-b");
        Tr(login != null && login.Success && SocialCloudRuntime.Status.IsCloudOnline, "B0（前提）alice 在线（p-alice）");
        if (login == null || !login.Success) return;
        SocialCloudAllianceBridge.ResetForTest();
        var drv = new Drv { Fake = fake };

        long exp1 = Now + 86400000L, exp2 = Now + 86405000L;
        string item1 = SentItem("ainv-H1", "p-carol", "carol", Now - 60000, exp1);
        string item2 = SentItem("ainv-H2", "p-erin", "erin", Now - 30000, exp2);
        drv.FeedNew(20, Now, "Leader", item1 + "," + item2);
        Tr(SocialCloudAllianceBridge.StateLoaded && SocialCloudAllianceBridge.StatePollCount == 1 && SocialCloudAllianceBridge.StateOkCount == 1 && SocialCloudAllianceBridge.LastError == "", "B1 新格式 state 解析：StateLoaded、StateOk=1、LastError 空");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 2 && SocialData.AllianceSentInviteCount == 2 && SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceHasInvitedPlayer("p-erin", "erin") && !SocialData.AllianceHasInvitedPlayer("p-gina", "gina"), "B2 启动首拍即由 sentInvites 水合 _sent：2 条；carol/erin 显示已邀请、gina 未邀请");
        Tr(SocialData.AllianceCloudOverlayActive && SocialData.AllianceHasInvitedPlayer("", "carol") && SocialData.AllianceHasInvitedPlayer("", "erin") && !SocialData.AllianceHasInvitedPlayer("", "gina"), "B3 overlay.SentInvites 投影出服务器条目的 TargetName：仅按名字查 carol/erin=true、gina=false（叠加态生效中）");

        var dup = SocialData.AllianceInvitePlayer("p-carol", "carol");
        Tr(!dup.Ok && !dup.Pending && dup.Error == "已经向该玩家发出过邀请。" && fake.CountOp("alliance.invite") == 0, "B4 水合后目标已显示已邀请：再点邀请被本地拒（不重复发 alliance.invite）");

        // ---- 重启后的会话第一次取消：映射只可能来自 sentInvites 水合
        var res1 = SocialData.AllianceCancelInvitation("p-carol", "carol");
        var c1 = fake.FindLast("alliance.cancelInvite");
        string opId1 = SocialCloudAllianceBridge.PendingOpId;
        Tr(res1.Pending && !res1.Ok && SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.PendingKind == "cancelInvite" && fake.CountOp("alliance.cancelInvite") == 1, "B5 重启后取消 carol：找到水合映射并派发 alliance.cancelInvite（Pending=true、PendingKind=cancelInvite、调用 1 次）");
        Tr(c1 != null && !string.IsNullOrEmpty(opId1) && opId1.StartsWith("wfally-", StringComparison.Ordinal) && res1.OpId == opId1 && Has(c1.Body, "\"opId\":\"" + opId1 + "\"") && Has(c1.Body, "\"invitationId\":\"ainv-H1\""), "B6 取消请求体带新 opId（wfally-… = PendingOpId）与服务器邀请 id=ainv-H1（来自 sentInvites 水合）");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 2 && SocialData.AllianceSentInviteCount == 2 && SocialData.AllianceHasInvitedPlayer("p-carol", "carol"), "B7 取消 Ack 前不乐观切回：carol 仍显示已邀请、跟踪 2 条");

        // ---- 取消在途保护：服务器其实已先处理完 cancel（rev21 sentInvites 只剩 H2），但 Ack 尚未回到客户端
        drv.FeedNew(21, Now + 3500, "Leader", item2);
        Tr(SocialCloudAllianceBridge.StateOkCount == 2 && SocialCloudAllianceBridge.TrackedSentInviteCount == 2 && SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceHasInvitedPlayer("p-erin", "erin") && SocialData.AllianceSentInviteCount == 2, "B8 取消在途保护：state 已先不含 ainv-H1 时仍保留该映射（carol 仍已邀请、2 条不闪回），StateOk=2");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 2 && SocialData.AllianceSentInviteCount == 2 && SocialData.AllianceHasInvitedPlayer("", "carol") && SocialData.AllianceHasInvitedPlayer("", "erin"), "B9 在途期间投影仍为 2 条（按名字查 carol/erin 仍=已邀请，不发虚假的「邀请」中间态）");

        fake.Respond(c1, 200, CancelAck("ainv-H1", "p-carol", "carol", 21));
        Tr(!SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.AckOkCount == 1 && SocialCloudAllianceBridge.LastSettlementKind == "cancelInvite", "B10 取消 Ack ok：清 Pending、LastOpSucceeded=true、AckOk=1、LastSettlementKind=cancelInvite");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && !SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceHasInvitedPlayer("p-erin", "erin") && SocialData.AllianceSentInviteCount == 1, "B11 Ack 后移除 ainv-H1：carol 按钮恢复「邀请」、erin 仍「取消邀请」，剩 1 条");

        drv.FeedNew(21, Now + 4000, "Leader", item2);
        Tr(SocialCloudAllianceBridge.StateOkCount == 3 && SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && !SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceHasInvitedPlayer("p-erin", "erin") && SocialCloudAllianceBridge.LastError == "", "B12 Ack 后紧跟的刷新 state（rev21 sentInvites 仅 H2）对账一致：仍 1 条、carol 未邀请、erin 已邀请");

        var res2 = SocialData.AllianceCancelInvitation("p-erin", "erin");
        var c2 = fake.FindLast("alliance.cancelInvite");
        string opId2 = SocialCloudAllianceBridge.PendingOpId;
        Tr(res2.Pending && c2 != null && c2 != c1 && !string.IsNullOrEmpty(opId2) && opId2 != opId1 && Has(c2.Body, "\"opId\":\"" + opId2 + "\"") && Has(c2.Body, "\"invitationId\":\"ainv-H2\""), "B13 再取消 erin：新 opId（≠ 上一笔）+ invitationId=ainv-H2");
        Tr(!string.IsNullOrEmpty(opId1) && Has(c1.Body, "\"opId\":\"" + opId1 + "\"") && !Has(c2.Body, opId1), "B14 两笔取消各自 opId 不同，请求体不串用");
        fake.Respond(c2, 200, CancelAck("ainv-H2", "p-erin", "erin", 22));
        drv.FeedNew(22, Now + 5000, "Leader", "");
        Tr(!SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.AckOkCount == 2, "B15 第二次取消 Ack ok：无 Pending、LastOpSucceeded、AckOk=2");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && !SocialData.AllianceHasInvitedPlayer("p-erin", "erin") && !SocialData.AllianceHasInvitedPlayer("", "carol") && SocialData.AllianceCloudOverlayActive, "B16 取消 Ack + state(sentInvites=[]) 对账后映射清空：0 条、两目标按钮均恢复「邀请」（按 pid 与按名字查都 false），overlay 仍生效");
        Tr(SocialCloudAllianceBridge.StateOkCount == 4 && SocialCloudAllianceBridge.AckErrCount == 0 && SocialCloudAllianceBridge.LastError == "", "B17 全程 StateOk=4、AckErr=0、LastError 空");
    }

    // ============================================================ C 过滤：非 pending / 已过期 / 边界 / 重复 / 他团 + 服务器权威移除

    static void SectionC_FilterAndServerAuthority()
    {
        MenuCheck.Section(_sink, "C 过滤与权威：非 pending、已过期/到期边界、重复、他团、非本人团的一律不显示；id 别名回退；服务器后续不再列出 ⇒ 移除");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-c");
        Tr(login != null && login.Success, "C0（前提）alice 在线");
        if (login == null || !login.Success) return;
        SocialCloudAllianceBridge.ResetForTest();
        var drv = new Drv { Fake = fake };

        long future = Now + 86400000L;
        // 顺序故意打乱：服务器真实会按 createdAtMs 排序，客户端只消费其列出的 pending；这里验证非法/过期条目被滤掉且重复 id 不重复计数。
        string items = string.Join(",", new string[]
        {
            SentItem("ainv-F1", "p-carol", "carol", Now - 50000, future),                       // 有效 · 正常带 invitationId
            SentItem("ainv-F2", "p-frank", "frank", Now - 90000, Now - 1000),                    // state 仍写 pending 但 expiresAtMs 已过（早于 serverTime）⇒ 不显示
            SentItem("ainv-F3", "p-gina", "gina", Now - 40000, future, "cancelled"),             // 已撤回 ⇒ 不显示
            SentItem("ainv-F4", "p-hank", "hank", Now - 30000, future, "accepted"),              // 已接受 ⇒ 不显示
            SentItem("ainv-F5", "p-ivy", "ivy", Now - 30000, future, "declined"),                // 已拒绝 ⇒ 不显示
            SentItem("ainv-F6", "p-judy", "judy", Now - 30000, future, "expired"),               // 已过期态 ⇒ 不显示
            SentItem("ainv-F7", "p-kate", "kate", Now - 20000, future, "pending", Gid, false),   // 有效 · 仅 id 无 invitationId 别名 ⇒ 回退 id
            SentItem("ainv-F1", "p-carol", "carol", Now - 50000, future),                       // 重复 id ⇒ 去重只算 1 条
            SentItem("ainv-F8", "p-other", "other", Now - 10000, future, "pending", "ally-other-469"), // 他团外发 ⇒ 当前盟不跟踪
            SentItem("ainv-F9", "p-edge", "edge", Now - 10000, Now),                            // expiresAtMs == serverTime 边界 ⇒ 视为已过期不显示
            SentItem("ainv-FZ", "p-zero", "zero", Now - 10000, 0)                               // expiresAtMs 缺省 0 = 未提供过期时间 ⇒ 仍按 pending 接受
        });
        drv.FeedNew(30, Now, "Leader", items);
        Tr(SocialCloudAllianceBridge.StateLoaded && SocialCloudAllianceBridge.StateOkCount == 1 && SocialCloudAllianceBridge.LastError == "", "C1 含各种非法/过期条目的 state 仍正常解析（StateOk=1、LastError 空）");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 3 && SocialData.AllianceSentInviteCount == 3, "C2 只水合有效 pending：ainv-F1(carol) + ainv-F7(kate，仅 id) + ainv-FZ(zero)；共 3 条（重复 F1 去重）");
        Tr(SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceHasInvitedPlayer("p-kate", "kate") && SocialData.AllianceHasInvitedPlayer("p-zero", "zero"), "C3 有效条目显示已邀请：carol / kate / zero");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-frank", "frank") && !SocialData.AllianceHasInvitedPlayer("p-gina", "gina") && !SocialData.AllianceHasInvitedPlayer("p-hank", "hank") && !SocialData.AllianceHasInvitedPlayer("p-ivy", "ivy") && !SocialData.AllianceHasInvitedPlayer("p-judy", "judy"), "C4 已过期（过期时间早于 serverTime）/cancelled/accepted/declined/expired 一律不显示");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-edge", "edge") && !SocialData.AllianceHasInvitedPlayer("p-other", "other"), "C5 到期边界 expiresAtMs==serverTime 不显示；他团（ally-other-469）外发不显示");
        Tr(SocialData.AllianceSentInviteCount == 3 && SocialData.AllianceHasInvitedPlayer("", "carol") && SocialData.AllianceHasInvitedPlayer("", "kate") && SocialData.AllianceHasInvitedPlayer("", "zero") && !SocialData.AllianceHasInvitedPlayer("", "frank") && !SocialData.AllianceHasInvitedPlayer("", "other"), "C6 overlay.SentInvites 只投影 3 条有效项：按名字查 carol/kate/zero=true、frank/other=false（名称对应且无多余项）");

        // ---- 服务器权威移除：carol 已接受（rev31 只列 F7/FZ）⇒ F1 旧映射消失；以后不复现
        drv.FeedNew(31, Now + 1000, "Leader",
            SentItem("ainv-F7", "p-kate", "kate", Now - 20000, future, "pending", Gid, false) + "," + SentItem("ainv-FZ", "p-zero", "zero", Now - 10000, 0));
        Tr(SocialCloudAllianceBridge.StateOkCount == 2 && SocialCloudAllianceBridge.TrackedSentInviteCount == 2 && SocialData.AllianceSentInviteCount == 2, "C7 服务器不再列出 ainv-F1（如对方已接受）⇒ 旧映射移除，剩 F7/FZ 共 2 条");
        Tr(!SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialData.AllianceHasInvitedPlayer("p-kate", "kate") && SocialData.AllianceHasInvitedPlayer("p-zero", "zero"), "C8 carol 恢复「邀请」（不再显示已接受/已过期）；kate/zero 仍「取消邀请」");

        // ---- 再取消 kate：水合的仅 id 条目也能发对 invitationId
        var res = SocialData.AllianceCancelInvitation("p-kate", "kate");
        var call = fake.FindLast("alliance.cancelInvite");
        Tr(res.Pending && call != null && Has(call.Body, "\"invitationId\":\"ainv-F7\"") && Has(call.Body, "\"opId\":\"wfally-"), "C9 仅 id（无 invitationId 别名）水合的 kate：取消请求仍带 invitationId=ainv-F7 + opId");
        // 返回前先模拟服务器空表（全处理完）：取消在途仍保留 kate
        drv.FeedNew(32, Now + 2000, "Leader", "");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && SocialData.AllianceHasInvitedPlayer("p-kate", "kate") && !SocialData.AllianceHasInvitedPlayer("p-zero", "zero"), "C10 取消在途 + 服务器空表：kate 保留到 Ack；已不在表的 zero 已移除（1 条）");
        fake.Respond(call, 200, CancelAck("ainv-F7", "p-kate", "kate", 32));
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("p-kate", "kate") && SocialCloudAllianceBridge.LastOpSucceeded, "C11 kate 取消 Ack 后清空：0 条、按钮恢复「邀请」、LastOpSucceeded");
        drv.FeedNew(32, Now + 2500, "Leader", "");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialCloudAllianceBridge.StateOkCount == 4 && SocialCloudAllianceBridge.LastError == "", "C12 刷新 state(sentInvites=[]) 后仍 0 条、StateOk=4、无错误");
    }

    // ============================================================ D 邀请在途不提前点亮；Ack 后可见；服务器权威移除

    static void SectionD_InviteInFlight()
    {
        MenuCheck.Section(_sink, "D 邀请在途：Ack 前即便服务器快照已列新邀请也不提前显示；Ack(pending) 后显示；之后 sentInvites 为空 ⇒ 移除");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-d");
        Tr(login != null && login.Success, "D0（前提）alice 在线");
        if (login == null || !login.Success) return;
        SocialCloudAllianceBridge.ResetForTest();
        var drv = new Drv { Fake = fake };
        drv.FeedNew(40, Now, "Leader", "");
        Tr(SocialCloudAllianceBridge.StateLoaded && SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialCloudAllianceBridge.StateOkCount == 1 && SocialCloudAllianceBridge.StateRev == 40, "D1 初始 state rev40 sentInvites=[]：水合 0 条、StateOk=1");

        var res = SocialData.AllianceInvitePlayer("p-lena", "lena");
        var invCall = fake.FindLast("alliance.invite");
        Tr(res.Pending && invCall != null && Has(invCall.Body, "\"targetPid\":\"p-lena\"") && Has(invCall.Body, "\"groupId\":\"" + Gid + "\"") && Has(invCall.Body, "\"opId\":\"wfally-"), "D2 新服务端邀请 p-lena：派发 alliance.invite（opId/groupId/targetPid）并返回 Pending");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("p-lena", "lena"), "D3 邀请 Ack 前不乐观点亮：跟踪 0、lena 未显示已邀请");

        string n1 = SentItem("ainv-N1", "p-lena", "lena", Now + 500, Now + 86400000L + 500);
        drv.FeedNew(41, Now + 1000, "Leader", n1);
        Tr(SocialCloudAllianceBridge.StateOkCount == 2 && SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.PendingKind == "invite", "D4 邀请在途期间 state 正常应用（StateOk=2、Pending 仍 invite）");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("p-lena", "lena") && !SocialData.AllianceHasInvitedPlayer("", "lena"), "D5 邀请在途保护：服务器快照 rev41 已先列出 ainv-N1，但 Ack 未到前不水合、不提前显示（0 条、lena 未邀请）");

        fake.Respond(invCall, 200, InviteAck("ainv-N1", "p-lena", "lena", "pending", 41));
        Tr(!SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.AckOkCount == 1, "D6 邀请 Ack ok(pending)：清 Pending、LastOpSucceeded、AckOk=1");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && SocialData.AllianceSentInviteCount == 1 && SocialData.AllianceHasInvitedPlayer("p-lena", "lena") && SocialData.AllianceHasInvitedPlayer("", "lena"), "D7 Ack 后才点亮：跟踪 1 条、lena 显示已邀请（按 pid 与按名字查均 true）、overlay 投影 1 条");

        drv.FeedNew(41, Now + 2000, "Leader", n1);
        Tr(SocialCloudAllianceBridge.StateOkCount == 3 && SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && SocialData.AllianceHasInvitedPlayer("p-lena", "lena") && SocialData.AllianceSentInviteCount == 1, "D8 Ack 后刷新 state（rev41 仍列 ainv-N1）：对账保留 1 条、不重复");

        drv.FeedNew(42, Now + 3000, "Leader", "");
        Tr(SocialCloudAllianceBridge.StateOkCount == 4 && SocialCloudAllianceBridge.LastError == "", "D9 下一次 state（rev42 sentInvites=[]，如对方已接受/版主撤回/过期）正常应用");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("p-lena", "lena") && !SocialData.AllianceHasInvitedPlayer("", "lena"), "D10 服务器权威：已不在 sentInvites 的本会话 Ack 映射也被移除（0 条、lena 恢复「邀请」，按 pid 与按名字查均 false）");
    }

    // ============================================================ E 降级后的邀请人：记录仍可水合；取消被角色闸拦住不派发

    static void SectionE_DemotedInviter()
    {
        MenuCheck.Section(_sink, "E 降级：邀请人已是普通成员时仍水合自己的外发记录；客户端取消被角色闸拦住不派发（服务端同口径 403）");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-e");
        Tr(login != null && login.Success, "E0（前提）alice 在线");
        if (login == null || !login.Success) return;
        SocialCloudAllianceBridge.ResetForTest();
        var drv = new Drv { Fake = fake };
        drv.FeedNew(50, Now, "Member", SentItem("ainv-D1", "p-carol", "carol", Now - 1000, Now + 86400000L));
        Tr(SocialCloudAllianceBridge.StateLoaded && SocialCloudAllianceBridge.StateOkCount == 1, "E1 普通成员视角 state 正常解析（StateOk=1）");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && SocialData.AllianceSentInviteCount == 1 && SocialData.AllianceHasInvitedPlayer("p-carol", "carol"), "E2 邀请人已被降为 Member：仍水合自己发出的 ainv-D1（1 条、carol 显示已邀请）");
        Tr(SocialData.AllianceInviteEligibility("p-gina", "gina") == "viewer_role_below_moderator", "E3 普通成员不能邀请新玩家（既有资格判据不变）");
        int before = fake.CountOp("alliance.cancelInvite");
        var res = SocialData.AllianceCancelInvitation("p-carol", "carol");
        Tr(!res.Ok && !res.Pending && res.Error == "只有版主、管理员或领袖可以取消邀请。", "E4 普通成员点取消：客户端角色闸拒绝「只有版主、管理员或领袖可以取消邀请。」");
        Tr(fake.CountOp("alliance.cancelInvite") == before && !SocialCloudAllianceBridge.HasPendingOp && SocialCloudAllianceBridge.TrackedSentInviteCount == 1, "E5 不派发 alliance.cancelInvite、无 Pending；水合映射保留（服务器端同口径 403，见 Python 测试）");
    }

    // ============================================================ F 取消遇服务器终态拒绝：既有局部收口移除水合映射

    static void SectionF_TerminalReject()
    {
        MenuCheck.Section(_sink, "F 取消遇 409 invite_not_pending（对方已接受）：明确失败 + 既有局部收口移除水合映射，按钮恢复，随后 state 不复活");
        FakeTransport fake;
        Boot(out fake);
        var login = DoLogin(fake, "alice", "p-alice", "sess-alice-f");
        Tr(login != null && login.Success, "F0（前提）alice 在线");
        if (login == null || !login.Success) return;
        SocialCloudAllianceBridge.ResetForTest();
        var drv = new Drv { Fake = fake };
        drv.FeedNew(60, Now, "Leader", SentItem("ainv-R1", "p-carol", "carol", Now - 1000, Now + 86400000L));
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 1 && SocialData.AllianceHasInvitedPlayer("p-carol", "carol"), "F1（前提）水合 1 条：carol 已邀请（ainv-R1）");
        var res = SocialData.AllianceCancelInvitation("p-carol", "carol");
        var c = fake.FindLast("alliance.cancelInvite");
        Tr(res.Pending && c != null && Has(c.Body, "\"invitationId\":\"ainv-R1\"") && Has(c.Body, "\"opId\":\"wfally-"), "F2 取消派发 alliance.cancelInvite（invitationId=ainv-R1 + opId）");
        fake.Respond(c, 409, "{\"ok\":false,\"code\":\"invite_not_pending\",\"error\":\"invitation is already accepted\",\"state\":\"accepted\"}");
        Tr(!SocialCloudAllianceBridge.HasPendingOp && !SocialCloudAllianceBridge.LastOpSucceeded && SocialCloudAllianceBridge.AckErrCount == 1 && SocialCloudAllianceBridge.LastError == "invite_not_pending", "F3 409 invite_not_pending：不是成功（LastOpSucceeded=false、AckErr=1、LastError=invite_not_pending）、已清 Pending");
        Tr(SocialCloudAllianceBridge.LastErrorMessage == "该邀请已被处理（可能已接受、拒绝或撤回）。", "F4 可读错误文案保持既有口径");
        Tr(SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && SocialData.AllianceSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialCloudAllianceBridge.LastSettlementKind == "cancelInvite", "F5 终态拒绝触发既有局部收口：水合映射被移除、carol 恢复「邀请」、0 条");
        drv.FeedNew(61, Now + 1000, "Leader", "");
        Tr(SocialCloudAllianceBridge.StateOkCount == 2 && SocialCloudAllianceBridge.TrackedSentInviteCount == 0 && !SocialData.AllianceHasInvitedPlayer("p-carol", "carol") && SocialCloudAllianceBridge.LastError == "invite_not_pending", "F6 随后的 state 对账（rev61 sentInvites=[]）一致、不复活（StateOk=2；LastError 保留最近错误码 invite_not_pending）");
    }
}
