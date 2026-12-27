// SocialCloudChatAlliance_Assert.cs — 会话454 · 自建云聊天：Alliance 频道接入 + 云在线不混显离线样例 + 游标独立/清理（纯静态自检）
//
// 🔶 自己设计（非原版 · 服务器相关）：断的是我们自建 `/__social` 聊天桥（Shell/SocialCloudChatBridge.cs）的客户端口径，不是官方行为。
// 怎么跑：`Unity.exe -batchmode -quit -projectPath D:/4/Unity/MyGame -executeMethod SocialCloudChatAlliance_Assert.Run -logFile <log>`
//       或宿主内直接调 `SocialCloudChatAlliance_Assert.Run()` 后读 `Pass` / `Fail`。
// 覆盖（全程不联网：FakeTransport 注入回包；不读 env、不写真档、不建 ChatPanel）：
//   A 默认关 / 离线：两频道都不归云；视图取数口返回原表本体（离线样例/本地模拟原样可见）；发送分叉返回 false（走旧本地路径）。
//   B 云在线但联盟 overlay 未到：Global 归云（离线样例只是不画、底表仍在）；Alliance 仍本地旧行为；Global chat.history 走 channel=Global 并并入云消息。
//   C 云联盟 overlay 到位：Alliance 归云；只画本盟云来源行（本地模拟 / 他盟云行不画）；Alliance chat.history 用 channel=Alliance + 自己的 after=0 游标；
//     回包里的错频道/错盟条目被丢弃；chat.send 发 channel=Alliance 且回执成功才入表（Source=Cloud/AllianceId=盟）；失败回退本机回显（Source=CloudFallback）并提示未送达；
//     translate / report 仍走桥；Global ↔ Alliance 切页各自按本地最大 ServerId 重算游标、互不污染。
//   D 登出：两频道都不再归云；取数口回到原表本体（离线样例 + 本地模拟 + 历史照旧可见）；游标/轮询清空；旧本地发送路径照常。
using System;
using System.Collections.Generic;
using CardPresentation;
using UnityEngine;

public static class SocialCloudChatAlliance_Assert
{
    static readonly CheckSink _sink = new CheckSink("[SocialCloudChat454] ");
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void Eq<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static bool Has(string hay, string needle) { return !string.IsNullOrEmpty(hay) && hay.IndexOf(needle, StringComparison.Ordinal) >= 0; }

    const string Dev = "dev-chat454-0001";
    const string Base = "http://127.0.0.1:1/t/pathtoken";
    const string Gid = "allyr2bab0d9";

    // ---- 按 social_v2.py 实际回包形状的夹具（全部为测试数据）----
    const string LoginOkAlice =
        "{\"ok\":true,\"pid\":\"p-alice\",\"name\":\"alice\",\"state\":\"active\",\"guest\":false,\"sess\":\"SESS-SECRET-454\",\"expiresAt\":\"2027-01-01T00:00:00.000Z\",\"expiresAtEpoch\":1798761600,\"expiresAtMs\":1798761600000}";
    const string StateWithAlliance =
        "{\"ok\":true,\"current\":{\"id\":\"" + Gid + "\",\"name\":\"r2 Ally\",\"desc\":\"\",\"region\":\"Global\",\"badgeId\":\"\",\"badgeTier\":0,\"role\":\"Leader\","
        + "\"members\":[{\"pid\":\"p-alice\",\"name\":\"alice\",\"role\":\"Leader\",\"isLeader\":true,\"joinedAtMs\":1},{\"pid\":\"p-bob\",\"name\":\"bob\",\"role\":\"Member\",\"isLeader\":false,\"joinedAtMs\":2}],"
        + "\"memberCount\":2,\"rev\":5,\"createdAtMs\":1},\"invitations\":[],\"rev\":5,\"serverTime\":1700000000000}";
    const string ListOk = "{\"ok\":true,\"groups\":[],\"total\":0,\"rev\":5,\"serverTime\":1700000000000}";
    const string HistoryGlobal1 =
        "{\"ok\":true,\"channel\":\"Global\",\"messages\":[{\"id\":100,\"channel\":\"Global\",\"senderPid\":\"p-bob\",\"senderName\":\"bob\",\"text\":\"hello from cloud global\",\"ts\":1700000100000,\"tsIso\":\"2023-11-14T22:15:00.000Z\"}],"
        + "\"nextCursor\":100,\"latestId\":100,\"hasMore\":false,\"limit\":100,\"rev\":6}";
    // 故意掺入：别的频道一条（102）、别的盟一条（103）⇒ 客户端必须丢弃，只并 101。
    const string HistoryAllianceMixed =
        "{\"ok\":true,\"channel\":\"Alliance\",\"allianceId\":\"" + Gid + "\",\"messages\":["
        + "{\"id\":101,\"channel\":\"Alliance\",\"allianceId\":\"" + Gid + "\",\"senderPid\":\"p-bob\",\"senderName\":\"bob\",\"text\":\"ally hello from bob\",\"ts\":1700000105000,\"tsIso\":\"2023-11-14T22:15:05.000Z\"},"
        + "{\"id\":102,\"channel\":\"Global\",\"senderPid\":\"p-bob\",\"senderName\":\"bob\",\"text\":\"WRONG-channel-should-not-import\",\"ts\":1700000106000},"
        + "{\"id\":103,\"channel\":\"Alliance\",\"allianceId\":\"ally-other\",\"senderPid\":\"p-carol\",\"senderName\":\"carol\",\"text\":\"WRONG-alliance-should-not-import\",\"ts\":1700000107000}"
        + "],\"nextCursor\":101,\"latestId\":101,\"hasMore\":false,\"limit\":100,\"rev\":8}";
    const string AckAlliance150 =
        "{\"ok\":true,\"message\":{\"id\":150,\"channel\":\"Alliance\",\"allianceId\":\"" + Gid + "\",\"senderPid\":\"p-alice\",\"senderName\":\"alice\",\"text\":\"hello ally from alice\",\"ts\":1700000150000,\"tsIso\":\"2023-11-14T22:22:30.000Z\"},\"id\":150,\"rev\":9}";
    const string HistoryGlobal2 =
        "{\"ok\":true,\"channel\":\"Global\",\"messages\":[{\"id\":110,\"channel\":\"Global\",\"senderPid\":\"p-bob\",\"senderName\":\"bob\",\"text\":\"second global while cursors stay separate\",\"ts\":1700000200000,\"tsIso\":\"2023-11-14T22:30:00.000Z\"}],"
        + "\"nextCursor\":110,\"latestId\":110,\"hasMore\":false,\"limit\":100,\"rev\":12}";

    sealed class FakeCall
    {
        public SocialCloudHttpRequest Request;
        public Action<SocialCloudHttpResponse> Callback;
    }

    /// <summary>最小假传输：Post 只记账；Script 过的回包进入主线程队列，由 Runtime.PumpForTest 排空；也可 RespondLast 直接回调。</summary>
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

        public FakeCall Last { get { return Calls.Count > 0 ? Calls[Calls.Count - 1] : null; } }

        public void RespondLast(int status, string body)
        {
            var c = Last;
            if (c == null || c.Callback == null) return;
            c.Callback(new SocialCloudHttpResponse { Status = status, Body = body ?? "", ErrorCode = "", Error = "" });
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

    static string BodyOf(FakeCall c) { return c != null && c.Request != null ? (c.Request.JsonBody ?? "") : ""; }
    static bool UrlIs(FakeCall c, string op) { return c != null && c.Request != null && Has(c.Request.Url, "op=" + op); }

    static SocialData.ChatMessage FindByServerId(long id, string channel)
    {
        var all = SocialData.ChatMessages;
        for (int i = 0; i < all.Count; i++)
            if (all[i] != null && all[i].ServerId == id && all[i].Channel == channel) return all[i];
        return null;
    }

    static bool VisibleHas(List<SocialData.ChatMessage> vis, SocialData.ChatMessage m)
    {
        for (int i = 0; i < vis.Count; i++) if (ReferenceEquals(vis[i], m)) return true;
        return false;
    }

    static SocialData.ChatMessage Template(string channel, string text)
    {
        return new SocialData.ChatMessage
        {
            Type = SocialData.ChatMessage.TypeMessage, Channel = channel, Sender = ProfileData.PlayerName ?? "alice-local",
            Text = text, Mine = true, AvatarArt = ProfileData.AvatarArt, TimestampMs = 1700000300000,
        };
    }

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "SocialCloud · 聊天 Alliance 接云 / 接管频道只画云来源行 / 游标独立与清理（假传输，不联网）");

        string savedNotice = ChatPanel.LastOfflineNotice;
        try
        {
            // 隔离：清内存表、不播种、不读写真档（SaveCenter.StoreOn 在批处理无 OverrideRoot 时本来也不写）。
            SocialCloudRuntime.ResetForTest();
            SocialCloudAllianceBridge.ResetForTest();
            SocialCloudChatBridge.ResetForTest();
            SocialOfflineStore.BeginTestIsolation();
            ChatMessageRow.ResetTranslationStateForTest();

            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var seed1 = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeMessage, Channel = "Global", Sender = "Vesper" + SocialOfflineStore.SampleMark, PlayerId = "offline-sample-vesper", Text = "【离线样例】欢迎来到本地聊天，这是一条本机合成消息。", TimestampMs = now - 120000, Mine = false, Time = "" };
            var seed2 = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeMessage, Channel = "Global", Sender = "Orin" + SocialOfflineStore.SampleMark, PlayerId = "offline-sample-orin", Text = "【离线样例】好友与聊天记录会保存在这台设备上。", TimestampMs = now - 45000, Mine = false, Time = "" };
            var localAlly = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeMessage, Channel = "Alliance", Sender = "本地玩家", Text = "离线本地模拟：联盟频道旧消息", TimestampMs = now - 30000, Mine = true, Time = "" };
            var otherAllyCloud = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeMessage, Channel = "Alliance", Sender = "carol", PlayerId = "p-carol", Text = "旧联盟 ally-other 的云消息（换盟后不应混进新盟频道）", TimestampMs = now - 20000, Mine = false, ServerId = 77, Source = SocialData.ChatMessage.SourceCloud, AllianceId = "ally-other" };
            SocialData.ChatMessages.Add(seed1); SocialData.ChatMessages.Add(seed2); SocialData.ChatMessages.Add(localAlly); SocialData.ChatMessages.Add(otherAllyCloud);
            var archive = SocialData.ChatMessages;

            // ============================================================ A 默认关 / 离线：旧路径零变化
            MenuCheck.Section(_sink, "A 默认关 / 离线：两频道都不归云；视图取数口 = 原表本体");
            {
                var fake = new FakeTransport();
                SocialCloudRuntime.InstallForTest(new SocialCloudConfig(), fake, Dev);
                Tr(!SocialCloudRuntime.Enabled && !SocialCloudChatBridge.IsCloudOnline, "A0 默认关：Enabled=false 且 IsCloudOnline=false");
                Tr(!SocialCloudChatBridge.IsChannelCloudActive("Global") && !SocialCloudChatBridge.IsChannelCloudActive("Alliance"), "A1 默认关：Global / Alliance 均不归云");
                var vg = SocialCloudChatBridge.VisibleMessagesForChannel("Global");
                var va = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
                Tr(ReferenceEquals(vg, archive) && ReferenceEquals(va, archive), "A2 离线：VisibleMessagesForChannel 两频道都原样返回 SocialData.ChatMessages 本体（不新建/不过滤）");
                Tr(VisibleHas(vg, seed1) && VisibleHas(vg, seed2) && VisibleHas(va, localAlly), "A3 离线：离线样例两条 + 本地联盟模拟消息照旧可见");
                Tr(SocialCloudChatBridge.IsMessageVisible("Global", seed1) && SocialCloudChatBridge.IsMessageVisible("Alliance", localAlly), "A4 离线：IsMessageVisible 对本频道本地消息 = true");
                bool a1 = SocialCloudChatBridge.TryBeginSendOnChannel("Global", "offline hello", Template("Global", "offline hello"));
                bool a2 = SocialCloudChatBridge.TryBeginSendOnChannel("Alliance", "offline ally", Template("Alliance", "offline ally"));
                Tr(!a1 && !a2, "A5 默认关：TryBeginSendOnChannel 两频道都返回 false ⇒ 调用方走旧本地 TryPost 路径");
                Eq(fake.Calls.Count, 0, "A6 默认关：零网络请求");
                Eq(SocialCloudChatBridge.SendDispatchCount, 0, "A7 默认关：SendDispatchCount=0（桥未派发）");
            }

            // ============================================================ B 云在线、联盟 overlay 尚未到
            MenuCheck.Section(_sink, "B 云在线（已注册）但联盟 overlay 未到：Global 归云、Alliance 仍本地旧行为");
            var fakeT = new FakeTransport();
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fakeT, Dev);
            SocialCloudResult loginR = null;
            fakeT.Script(200, LoginOkAlice);
            SocialCloudRuntime.Login("alice", "pw-chat454", delegate(SocialCloudResult r) { loginR = r; });
            SocialCloudRuntime.PumpForTest(0f);
            Tr(loginR != null && loginR.Success && SocialCloudRuntime.Status.IsCloudOnline && SocialCloudRuntime.Status.Mode == "online_registered", "B0（前提）假传输登录成功 ⇒ online_registered");
            if (loginR == null || !loginR.Success) return;

            Tr(SocialCloudChatBridge.IsCloudOnline, "B1 IsCloudOnline=true");
            Tr(SocialCloudChatBridge.IsChannelCloudActive("Global"), "B2 Global 归云");
            Tr(!SocialCloudChatBridge.IsChannelCloudActive("Alliance") && SocialCloudChatBridge.CloudAllianceGroupId() == "", "B3 联盟 overlay 未到：Alliance 不归云、云盟 id 为空");
            var vgB = SocialCloudChatBridge.VisibleMessagesForChannel("Global");
            var vaB = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
            Tr(!ReferenceEquals(vgB, archive) && vgB.Count == 0, "B4 Global 归云：取数口=过滤快照，此刻 0 条云来源行（离线样例不画；实得 " + vgB.Count + "）");
            Tr(ReferenceEquals(vaB, archive) && VisibleHas(vaB, otherAllyCloud) && VisibleHas(vaB, localAlly), "B5 Alliance 不归云：取数口仍是原表本体（本地模拟/历史原样）");
            Eq(archive.Count, 4, "B6 底表原样保留 4 条（离线样例只是不画，未删除）");
            Tr(SocialOfflineStore.IsSampleMessage(seed1) && SocialOfflineStore.IsSampleMessage(seed2), "B7 离线样例仍在底表且仍可识别（不上传、不改写）");
            Tr(!SocialCloudChatBridge.IsMessageVisible("Global", seed1) && !SocialCloudChatBridge.IsMessageVisible("Global", localAlly), "B8 云接管期间 Global：本地样例/本地模拟 IsMessageVisible=false");
            Tr(!SocialCloudChatBridge.IsMessageVisible("Alliance", seed1) && SocialCloudChatBridge.IsMessageVisible("Alliance", localAlly), "B9 频道隔离：seed 属 Global 在 Alliance 视图为 false；Alliance 本地行在未接管时 true");
            bool bAllianceSend = SocialCloudChatBridge.TryBeginSendOnChannel("Alliance", "ally should stay local", Template("Alliance", "ally should stay local"));
            Tr(!bAllianceSend, "B10 在线但不在云联盟 overlay：Alliance 发送不归云（返回 false ⇒ 走旧本地模拟写口）");

            // ---- Global 历史轮询：channel=Global、cursor 从本地 Global 最大 ServerId(=0) 起算 ----
            int callsBeforeGlobal = fakeT.Calls.Count;
            SocialCloudChatBridge.TickForTest(true, "Global");
            var histG1 = fakeT.Last;
            Tr(fakeT.Calls.Count == callsBeforeGlobal + 1 && UrlIs(histG1, SocialCloudOps.ChatHistory), "B11 Tick(Global) 发出 1 条 chat.history");
            Tr(Has(BodyOf(histG1), "\"channel\":\"Global\"") && Has(BodyOf(histG1), "\"after\":0"), "B12 Global 历史请求体 channel=Global、after=0（本地种子 ServerId=0 不计入游标）");
            Eq(SocialCloudChatBridge.ActiveChannel, "Global", "B13 ActiveChannel=Global");
            Eq(SocialCloudChatBridge.ActiveAllianceId, "", "B14 Global 轮询不绑定联盟 id");
            fakeT.RespondLast(200, HistoryGlobal1);
            Eq(SocialCloudChatBridge.HistoryCursor, 100L, "B15 Global 历史并入后 cursor=100");
            var g100 = FindByServerId(100, "Global");
            Tr(g100 != null && g100.Source == SocialData.ChatMessage.SourceCloud && g100.Channel == "Global" && g100.AllianceId == null, "B16 id=100 并入 Global，Source=Cloud、无 AllianceId");
            Tr(g100 != null && g100.Sender == "bob" && g100.PlayerId == "p-bob" && !g100.Mine && g100.TimestampMs == 1700000100000L && g100.Text == "hello from cloud global", "B17 云端他人消息：Sender/PlayerId/时间戳/正文按服务端回包落地、Mine=false");
            var vgB2 = SocialCloudChatBridge.VisibleMessagesForChannel("Global");
            Tr(vgB2.Count == 1 && VisibleHas(vgB2, g100) && !VisibleHas(vgB2, seed1) && !VisibleHas(vgB2, seed2), "B18 Global 在线视图只剩 1 条云消息（离线样例不再混排）");
            Tr(ReferenceEquals(SocialCloudChatBridge.VisibleMessagesForChannel("Alliance"), archive), "B19 Global 的消息不污染 Alliance 视图（后者仍原表本体）");

            // ============================================================ C 联盟 overlay 到位：Alliance 归云
            MenuCheck.Section(_sink, "C 云联盟 overlay 到位：Alliance 归云、独立游标、发送/Ack/失败回退/翻译/举报");
            fakeT.Script(200, StateWithAlliance);
            fakeT.Script(200, ListOk);
            SocialCloudAllianceBridge.Tick(0f);
            SocialCloudRuntime.PumpForTest(0f);
            Tr(SocialData.AllianceCloudOverlayActive && SocialCloudAllianceBridge.CurrentGroupId == Gid, "C0（前提）alliance.state/list 假回包 ⇒ 云联盟 overlay 生效，CurrentGroupId=" + Gid);
            Tr(SocialCloudChatBridge.CloudAllianceGroupId() == Gid, "C1 CloudAllianceGroupId = 当前云盟 id");
            Tr(SocialCloudChatBridge.IsChannelCloudActive("Alliance") && SocialCloudChatBridge.IsChannelCloudActive("Global"), "C2 云在线 ∧ 当前在盟：Alliance 与 Global 都归云");
            Tr(!SocialCloudChatBridge.IsMessageVisible("Alliance", localAlly), "C3 Alliance 云接管：本地离线模拟消息不画");
            Tr(!SocialCloudChatBridge.IsMessageVisible("Alliance", otherAllyCloud), "C4 换盟隔离：旧盟 ally-other 的云消息不混进当前盟频道");
            var vaC = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
            Eq(vaC.Count, 0, "C5 接管初始：Alliance 云视图 0 条（底表里本地/他盟行只是不画）");
            Eq(archive.Count, 5, "C6 底表仍 5 条（2 样例 + 1 本地联盟 + 1 旧盟云 + 1 Global 云；未被过滤删除）");

            // ---- 切到 Alliance：停 Global 轮询，用 Alliance 自己的游标（不是 Global 的 100）----
            int callsBeforeAlly = fakeT.Calls.Count;
            SocialCloudChatBridge.TickForTest(true, "Alliance");
            var histA = fakeT.Last;
            Tr(fakeT.Calls.Count == callsBeforeAlly + 1 && UrlIs(histA, SocialCloudOps.ChatHistory), "C7 切到 Alliance：发出 1 条 chat.history（旧 Global 轮询已停）");
            Tr(Has(BodyOf(histA), "\"channel\":\"Alliance\"") && Has(BodyOf(histA), "\"after\":0"), "C8 Alliance 历史请求体 channel=Alliance、after=0（⛔ 不复用 Global 的 cursor=100；本地本地行/他盟行 ServerId 不计）");
            Eq(SocialCloudChatBridge.ActiveChannel, "Alliance", "C9 ActiveChannel=Alliance");
            Eq(SocialCloudChatBridge.ActiveAllianceId, Gid, "C10 ActiveAllianceId=当前云盟");
            Eq(SocialCloudChatBridge.HistoryRequestCount, 2, "C11 HistoryRequestCount：Global 1 + Alliance 1 = 2");
            fakeT.RespondLast(200, HistoryAllianceMixed);
            Eq(SocialCloudChatBridge.HistoryCursor, 101L, "C12 Alliance 历史并入后 cursor=101（独立于 Global 的 100）");
            var a101 = FindByServerId(101, "Alliance");
            Tr(a101 != null && a101.Source == SocialData.ChatMessage.SourceCloud && a101.AllianceId == Gid && a101.Sender == "bob" && a101.PlayerId == "p-bob" && !a101.Mine && a101.TimestampMs == 1700000105000L, "C13 同盟成员 bob 的消息落为 Alliance/Cloud/AllianceId=本盟，Sender=bob、时间戳=服务端 ts、Mine=false");
            Tr(FindByServerId(102, "Global") == null && FindByServerId(102, "Alliance") == null, "C14 回包混入的 Global 消息（id=102）被丢弃，未进任何频道");
            Tr(FindByServerId(103, "Alliance") == null, "C15 回包混入的他盟消息（id=103 alliance-other）被丢弃");
            var vaC2 = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
            Tr(vaC2.Count == 1 && VisibleHas(vaC2, a101), "C16 Alliance 在线视图 = 仅 bob 的云消息 1 条（本地模拟/旧盟/错频道都不在）");
            var vgC2 = SocialCloudChatBridge.VisibleMessagesForChannel("Global");
            Tr(vgC2.Count == 1 && VisibleHas(vgC2, g100) && !VisibleHas(vgC2, a101), "C17 Alliance 消息不污染 Global 视图（Global 仍只有 id=100）");

            // ---- Alliance 发送：先发请求不入表；Ack 成功才并入 ----
            int archiveBeforeSend = archive.Count;
            int dispatchBefore = SocialCloudChatBridge.SendDispatchCount;
            int ackBefore = SocialCloudChatBridge.SendAckCount;
            bool accepted = SocialCloudChatBridge.TryBeginSendOnChannel("Alliance", "hello ally from alice", Template("Alliance", "hello ally from alice"));
            var sendCall = fakeT.Last;
            Tr(accepted && SocialCloudChatBridge.SendDispatchCount == dispatchBefore + 1, "C18 Alliance 归云：TryBeginSendOnChannel 受理并派发 +1");
            Tr(UrlIs(sendCall, SocialCloudOps.ChatSend) && Has(BodyOf(sendCall), "\"channel\":\"Alliance\"") && Has(BodyOf(sendCall), "\"opId\":\"wfchat-\"") && Has(BodyOf(sendCall), "hello ally from alice"), "C19 chat.send 请求体：channel=Alliance + opId(wfchat-…) + 正文");
            Tr(archive.Count == archiveBeforeSend && SocialCloudChatBridge.SendAckCount == ackBefore, "C20 回执前不写本地表、不算 Ack 成功");
            Eq(SocialCloudChatBridge.PendingSendCount, 1, "C21 在途发送 1 条");
            fakeT.RespondLast(200, AckAlliance150);
            Tr(SocialCloudChatBridge.SendAckCount == ackBefore + 1 && SocialCloudChatBridge.PendingSendCount == 0, "C22 Ack 成功：SendAckCount+1、在途清零");
            var a150 = FindByServerId(150, "Alliance");
            Tr(a150 != null && archive.Count == archiveBeforeSend + 1, "C23 Ack 成功才并入本地表 +1");
            Tr(a150 != null && a150.Channel == "Alliance" && a150.Source == SocialData.ChatMessage.SourceCloud && a150.AllianceId == Gid && a150.Mine && a150.Sender == "alice" && a150.PlayerId == "p-alice" && a150.Text == "hello ally from alice" && a150.TimestampMs == 1700000150000L, "C24 己方 Alliance 回执行：Channel=Alliance / Source=Cloud / AllianceId=本盟 / Mine=true / Sender=服务端 senderName / 时间戳=服务端 ts");
            Tr(Has(BodyOf(sendCall), "\"opId\":\"" + (a150 != null ? (a150.ClientOpId ?? "") : "") + "\""), "C25 回执行 ClientOpId = 请求 opId（幂等键可对账）");
            var vaC3 = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
            Tr(vaC3.Count == 2 && VisibleHas(vaC3, a101) && VisibleHas(vaC3, a150), "C26 在线 Alliance 视图 = bob 的消息 + alice 自己的 Ack 行（共 2 条）");
            var vgC3 = SocialCloudChatBridge.VisibleMessagesForChannel("Global");
            Tr(vgC3.Count == 1 && VisibleHas(vgC3, g100), "C27 Global 视图仍只有 id=100（Alliance 的发送/并入不串到 Global）");

            // ---- Alliance 发送语义失败（403 not_in_alliance）：不伪造成功，本机回显 + 明确提示 ----
            string savedNotice2 = ChatPanel.LastOfflineNotice;
            bool accepted2 = SocialCloudChatBridge.TryBeginSendOnChannel("Alliance", "ally fail echo", Template("Alliance", "ally fail echo"));
            Tr(accepted2, "C28 第二次 Alliance 发送被异步受理");
            int ackBeforeFail = SocialCloudChatBridge.SendAckCount;
            int fallbackBefore = SocialCloudChatBridge.SendFallbackCount;
            fakeT.RespondLast(403, "{\"ok\":false,\"code\":\"not_in_alliance\",\"error\":\"Alliance channel requires alliance membership\"}");
            Tr(SocialCloudChatBridge.SendAckCount == ackBeforeFail && SocialCloudChatBridge.SendFallbackCount == fallbackBefore + 1, "C29 服务端 403：不记 Ack 成功，走回退 +1");
            Eq(ChatPanel.LastOfflineNotice, SocialCloudChatBridge.OfflineSendFallbackNotice, "C30 回退时给用户明确边界提示（未送达云端，仅本机回显）");
            SocialData.ChatMessage fb = null;
            for (int i = archive.Count - 1; i >= 0; i--) if (archive[i] != null && archive[i].Text == "ally fail echo") { fb = archive[i]; break; }
            Tr(fb != null && fb.Channel == "Alliance" && fb.ServerId == 0 && fb.Source == SocialData.ChatMessage.SourceCloudFallback && fb.AllianceId == Gid && fb.Mine && fb.ClientOpId == null,
               "C31 失败回退行：本机回显在 Alliance、ServerId=0、Source=CloudFallback、AllianceId=本盟；确定失败（4xx）不保留 opId");
            var vaC4 = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
            Tr(VisibleHas(vaC4, fb) && vaC4.Count == 3, "C32 失败回退行在云在线 Alliance 视图里照常可见（共 3 条），不假装是服务端消息");
            ChatPanel.LastOfflineNotice = savedNotice2;

            // ---- 翻译 / 举报：Alliance 云消息继续走桥（translate 恒 unavailable；report 按通用 messageId）----
            int transReq = SocialCloudChatBridge.TranslateRequestCount;
            int transFail = SocialCloudChatBridge.TranslateFailCount;
            bool trStarted = a101 != null && SocialCloudChatBridge.TryBeginCloudTranslate(null, a101);
            var trCall = fakeT.Last;
            Tr(trStarted && SocialCloudChatBridge.TranslateRequestCount == transReq + 1 && UrlIs(trCall, SocialCloudOps.ChatTranslate), "C33 Alliance 云消息点翻译 ⇒ 走桥发 chat.translate");
            Tr(Has(BodyOf(trCall), "\"messageId\":101") && Has(BodyOf(trCall), "\"targetLang\":\""), "C34 chat.translate 请求带服务端 messageId=101 + targetLang");
            fakeT.RespondLast(200, "{\"ok\":false,\"code\":\"unavailable\",\"error\":\"translation provider is not configured\"}");
            Tr(SocialCloudChatBridge.TranslateFailCount == transFail + 1 && a101 != null && a101.TranslationStatus == ChatMessageRow.TransNormal && string.IsNullOrEmpty(a101.TranslatedText), "C35 服务端 unavailable ⇒ 按失败收口：回 Normal、不伪造译文");
            Eq(ChatPanel.LastOfflineNotice, ChatMessageRow.OfflineTranslateNotice, "C36 翻译失败给既有离线边界提示");

            int repDispatch = SocialCloudChatBridge.ReportDispatchCount;
            int repOk = SocialCloudChatBridge.ReportOkCount;
            bool repStarted = a101 != null && SocialCloudChatBridge.TryReport(a101);
            var repCall = fakeT.Last;
            Tr(repStarted && SocialCloudChatBridge.ReportDispatchCount == repDispatch + 1 && UrlIs(repCall, SocialCloudOps.ModerationReport) && Has(BodyOf(repCall), "\"messageId\":101"), "C37 Alliance 云消息举报 ⇒ 走桥 moderation.report{messageId:101}（通用，不区分频道）");
            fakeT.RespondLast(200, "{\"ok\":true,\"reportId\":\"report-1\",\"rev\":13}");
            Tr(SocialCloudChatBridge.ReportOkCount == repOk + 1, "C38 服务端 ok:true ⇒ ReportOkCount+1（无可见状态变化）");

            // ---- 切回 Global：游标 = 本地 Global 最大 ServerId(100)，不被 Alliance 的 101/150 污染 ----
            int callsBeforeG2 = fakeT.Calls.Count;
            SocialCloudChatBridge.TickForTest(true, "Global");
            var histG2 = fakeT.Last;
            Tr(fakeT.Calls.Count == callsBeforeG2 + 1 && UrlIs(histG2, SocialCloudOps.ChatHistory), "C39 切回 Global：发出 1 条 chat.history");
            Tr(Has(BodyOf(histG2), "\"channel\":\"Global\"") && Has(BodyOf(histG2), "\"after\":100"), "C40 Global 历史请求体 channel=Global、after=100（不被 Alliance 的 150 推高）");
            Eq(SocialCloudChatBridge.ActiveChannel, "Global", "C41 ActiveChannel 回 Global");
            Eq(SocialCloudChatBridge.ActiveAllianceId, "", "C42 Global 轮询不带 AllianceId");
            fakeT.RespondLast(200, HistoryGlobal2);
            Eq(SocialCloudChatBridge.HistoryCursor, 110L, "C43 Global cursor=110（Alliance 本地最大 ServerId=150 没污染它）");
            var g110 = FindByServerId(110, "Global");
            Tr(g110 != null && g110.Channel == "Global" && g110.Source == SocialData.ChatMessage.SourceCloud && g110.AllianceId == null && g110.Sender == "bob", "C44 id=110 并入 Global（Sender=bob、AllianceId=null）");
            var vaC5 = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
            Tr(vaC5.Count == 3 && !VisibleHas(vaC5, g110) && VisibleHas(vaC5, a101) && VisibleHas(vaC5, a150), "C45 Global 新消息不污染 Alliance 视图（仍 3 条 Alliance 云/回退行）");

            // ---- 再切回 Alliance：游标 = 本地该盟最大 ServerId(150)，与 Global 的 110 独立 ----
            int callsBeforeA2 = fakeT.Calls.Count;
            SocialCloudChatBridge.TickForTest(true, "Alliance");
            var histA2 = fakeT.Last;
            Tr(fakeT.Calls.Count == callsBeforeA2 + 1 && UrlIs(histA2, SocialCloudOps.ChatHistory), "C46 再切回 Alliance：发出 1 条 chat.history");
            Tr(Has(BodyOf(histA2), "\"channel\":\"Alliance\"") && Has(BodyOf(histA2), "\"after\":150"), "C47 Alliance 历史请求体 channel=Alliance、after=150（本盟自己的服务端最大 id；不被 Global 的 110 拉低）");
            Eq(SocialCloudChatBridge.ActiveAllianceId, Gid, "C48 ActiveAllianceId 仍为本盟");
            fakeT.RespondLast(200, "{\"ok\":true,\"channel\":\"Alliance\",\"allianceId\":\"" + Gid + "\",\"messages\":[],\"nextCursor\":150,\"latestId\":150,\"hasMore\":false,\"limit\":100,\"rev\":14}");
            Eq(SocialCloudChatBridge.HistoryCursor, 150L, "C49 空页后 Alliance cursor 仍 150");
            Eq(SocialData.ChatMessages.Count, archive.Count, "C50 存档表条目数不变（过滤只影响视图）");

            // ============================================================ D 登出：回退本地旧行为
            MenuCheck.Section(_sink, "D 登出 / 降级：全部回退本地离线视图与本地模拟写口");
            SocialCloudRuntime.Logout();
            Tr(!SocialCloudChatBridge.IsCloudOnline && !SocialCloudRuntime.Status.IsCloudOnline, "D0 登出后 IsCloudOnline=false");
            SocialCloudChatBridge.TickForTest(true, "Alliance");
            Tr(!SocialCloudChatBridge.IsChannelCloudActive("Global") && !SocialCloudChatBridge.IsChannelCloudActive("Alliance") && SocialCloudChatBridge.CloudAllianceGroupId() == "", "D1 登出后两频道都不归云、云盟 id 为空");
            Tr(!SocialCloudChatBridge.PollingActive && SocialCloudChatBridge.ActiveChannel == "" && SocialCloudChatBridge.HistoryCursor == 0 && SocialCloudChatBridge.ActiveAllianceId == "", "D2 登出即停轮询并清空频道/盟绑定/游标（PollingActive=false, ActiveChannel=\"\", cursor=0）");
            var vgD = SocialCloudChatBridge.VisibleMessagesForChannel("Global");
            var vaD = SocialCloudChatBridge.VisibleMessagesForChannel("Alliance");
            Tr(ReferenceEquals(vgD, archive) && ReferenceEquals(vaD, archive), "D3 登出后取数口回到原表本体（不过滤）");
            Tr(VisibleHas(vgD, seed1) && VisibleHas(vgD, seed2), "D4 登出后两条本地离线样例原样恢复显示");
            Tr(VisibleHas(vaD, localAlly) && VisibleHas(vaD, otherAllyCloud), "D5 登出后本地联盟模拟消息 / 历史照旧显示（旧行为零变化）");
            Tr(SocialCloudChatBridge.IsMessageVisible("Global", seed1) && SocialCloudChatBridge.IsMessageVisible("Alliance", localAlly), "D6 登出后 IsMessageVisible 对本地消息 = true");
            Eq(archive.Count, 9, "D7 底表一条未删（4 初始 + g100 + a101 + a150 + 回退行 + g110 = 9）");
            Tr(SocialCloudChatBridge.IsCloudSourcedMessage(g110) && IsSampleStillLocal(seed1), "D8 来源标记只影响云接管时的显示；离线样例仍是本地来源");

            int callsBeforeOfflineSend = fakeT.Calls.Count;
            bool d8 = SocialCloudChatBridge.TryBeginSendOnChannel("Global", "offline after logout", Template("Global", "offline after logout"));
            bool d9 = SocialCloudChatBridge.TryBeginSendOnChannel("Alliance", "offline after logout", Template("Alliance", "offline after logout"));
            Tr(!d8 && !d9 && fakeT.Calls.Count == callsBeforeOfflineSend, "D9 登出后两频道发送分叉都返回 false 且桥零网络请求 ⇒ 走旧本地 TryPost");
            var localPost = new SocialData.ChatMessage { Type = SocialData.ChatMessage.TypeMessage, Channel = "Global", Sender = ProfileData.PlayerName ?? "本地玩家", Text = "离线本地模拟：登出后照常本机回显", Mine = true, TimestampMs = now, Source = SocialData.ChatMessage.SourceLocal };
            var pr = SocialOfflineStore.TryPost("Global", localPost);
            Tr(pr != null && pr.Posted && VisibleHas(SocialCloudChatBridge.VisibleMessagesForChannel("Global"), localPost), "D10 旧本地模拟写口照常：TryPost 成功且该本地消息离线视图立即可见");
        }
        catch (Exception e)
        {
            Tr(false, "「聊天 Alliance 接云 / 在线样例过滤」这一组抛异常：" + e.GetType().Name + "：" + e.Message);
        }
        finally
        {
            try { ChatMessageRow.ResetTranslationStateForTest(); } catch (Exception) { }
            try { SocialCloudAllianceBridge.ResetForTest(); } catch (Exception) { }
            try { SocialCloudChatBridge.ResetForTest(); } catch (Exception) { }
            try { SocialCloudRuntime.ResetForTest(); } catch (Exception) { }
            try { SocialData.ChatMessages.Clear(); } catch (Exception) { }
            ChatPanel.LastOfflineNotice = savedNotice;
            Debug.Log(_sink.P + "SocialCloudChatAlliance 合计：" + _sink.Pass + " 通过 / " + _sink.Fail + " 失败");
        }
    }

    static bool IsSampleStillLocal(SocialData.ChatMessage m)
    {
        return m != null && m.Source == SocialData.ChatMessage.SourceLocal && SocialOfflineStore.IsSampleMessage(m);
    }
}
