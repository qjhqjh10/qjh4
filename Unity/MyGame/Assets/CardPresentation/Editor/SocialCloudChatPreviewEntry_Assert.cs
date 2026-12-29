// SocialCloudChatPreviewEntry_Assert.cs — 会话454补 · 真机 P0：自有云在线空历史时聊天入口不能消失（主菜单 ChatPreview 空态入口 + 关窗后恢复）
//
// 背景：云在线接管 Global 后预览只画云来源行；新账号尚无云消息 ⇒ picked=0 走旧「0 条 ⇒ 隐藏」⇒ 右上聊天入口整颗不见、ChatPanel 打不开、chat.history 永不启动。
// 断的判据（全程 EditMode 自检，FakeTransport 不联网；存档写 %TEMP%/wf_chatpreview454_<guid>，收尾清盘还原）：
//   A 离线（默认关）：Build 后本地种子 2 条 ⇒ ChatPreviewVisible=true、两行=种子、可点开（旧行为不变）。
//   B 云在线（假登录）+ 云历史 0 条：RefreshViewIfChanged（生产 MainMenu.Update 每帧调）⇒ 入口仍 visible、两行隐藏、容器 fill=0/α=0、图标 scale=1（空态只有圆图标，不显示离线样例/旧残留）。
//   C 点 ChatHit ⇒ 真开 ChatPanel（Global）；面板行数 0（不画样例）；驱动同一 Tick 入口 ⇒ 发 chat.history{channel:Global,after:0} 并 ActiveChannel=Global；空回包不产消息。
//   D 关闭 ChatPanel（ChatPreviewClicked 已把预览收起）⇒ OnPanelClosed 刷新预览 ⇒ 在线入口重新 visible（空态圆图标）；可再次点开。
//   E 再次打开并收到云消息（假回包 id=100 bob）⇒ 并入本地表、预览两行按云消息显示（第 1 行 bob、第 2 行隐藏）；再关窗入口仍 visible 且仍是最新云消息（无离线样例）。
//   F 登出 ⇒ 回旧离线行为：原表全量（样例+已落盘云历史）可见；把本地消息清空后 UpdateChatPreviews ⇒ 隐藏（旧「0 条 ⇒ 不 Show」不变）。
//
// 🔴 会话469 · SHELL-COLL-004 定性（审计注，不改期望）：报告456 的「跳过 IsSampleMessage」已在会话458 撤回（`MainMenuRuntime.UpdateChatPreviews` 取数循环不再调 IsSampleMessage）；
//   会话462 的产品口径由 `AccountGuestPolicy` 承担，但只在真实 Player（`ProfileModeActive=true`）启用，Editor 旧宿主默认 `Active=false`；
//   本文件未开 `ProductProfilesForTest`、且 `ResetForTest()` 允许旧种子 ⇒ A/F 的「离线样例可见、可点」与当前 Editor 模式产品一致，仍成立、不改。
//   真实消息/云消息路径（B/C/D/E：云在线空态只显圆图标、云消息到达后两行=bob、关窗恢复）照旧逐条断言、未放宽。
//   真实 Player 游客隐藏/账号常驻属会话462新口径，不在本旧文件断言范围（由账号/游客自检覆盖）。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CardPresentation;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SocialCloudChatPreviewEntry_Assert
{
    static readonly CheckSink _sink = new CheckSink("[SocialCloudPreview454] ");
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }
    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void Eq<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }
    static bool Has(string hay, string needle) { return !string.IsNullOrEmpty(hay) && hay.IndexOf(needle, StringComparison.Ordinal) >= 0; }

    const string Dev = "dev-chatpreview454-0001";
    const string Base = "http://127.0.0.1:1/t/pathtoken";
    const string LoginOkAlice =
        "{\"ok\":true,\"pid\":\"p-alice\",\"name\":\"alice\",\"state\":\"active\",\"guest\":false,\"sess\":\"SESS-SECRET-454P\",\"expiresAt\":\"2027-01-01T00:00:00.000Z\",\"expiresAtEpoch\":1798761600,\"expiresAtMs\":1798761600000}";
    const string HistoryEmptyGlobal = "{\"ok\":true,\"channel\":\"Global\",\"messages\":[],\"nextCursor\":0,\"latestId\":0,\"hasMore\":false,\"limit\":100,\"rev\":1}";
    const string HistoryOneCloudGlobal =
        "{\"ok\":true,\"channel\":\"Global\",\"messages\":[{\"id\":100,\"channel\":\"Global\",\"senderPid\":\"p-bob\",\"senderName\":\"bob\",\"text\":\"first cloud message from bob\",\"ts\":1700000100000,\"tsIso\":\"2023-11-14T22:15:00.000Z\"}],\"nextCursor\":100,\"latestId\":100,\"hasMore\":false,\"limit\":100,\"rev\":2}";

    sealed class FakeCall { public SocialCloudHttpRequest Request; public Action<SocialCloudHttpResponse> Callback; }

    sealed class FakeTransport : ISocialCloudTransport
    {
        public readonly List<FakeCall> Calls = new List<FakeCall>();
        readonly Queue<SocialCloudHttpResponse> _scripted = new Queue<SocialCloudHttpResponse>();
        readonly Queue<Action> _pending = new Queue<Action>();
        public void Script(int status, string body) { _scripted.Enqueue(new SocialCloudHttpResponse { Status = status, Body = body ?? "", ErrorCode = "", Error = "" }); }
        public void Post(SocialCloudHttpRequest request, Action<SocialCloudHttpResponse> onMainThread)
        {
            Calls.Add(new FakeCall { Request = request, Callback = onMainThread });
            if (_scripted.Count > 0 && onMainThread != null)
            {
                var resp = _scripted.Dequeue();
                _pending.Enqueue(delegate { onMainThread(resp); });
            }
        }
        public void DrainMainThread() { int n = _pending.Count; for (int i = 0; i < n; i++) _pending.Dequeue()(); }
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

    static Label PreviewLabel(MainMenuRuntime menu, int row)
    {
        if (menu == null) return null;
        var t = FindDeepByName(menu.transform, row == 1 ? "Message Preview" : "Message Preview (1)");
        return t != null ? t.GetComponent<Label>() : null;
    }

    static Transform FindDeepByName(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeepByName(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static void ResetRuntimeForTests()
    {
        try { ChatMessageRow.ResetTranslationStateForTest(); } catch (Exception) { }
        try { SocialCloudAllianceBridge.ResetForTest(); } catch (Exception) { }
        try { SocialCloudChatBridge.ResetForTest(); } catch (Exception) { }
        try { SocialCloudRuntime.ResetForTest(); } catch (Exception) { }
    }

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "SocialCloud · 在线空历史聊天入口（ChatPreview 空态图标可见可点 / 点击开窗起轮询 / 关窗恢复 / 离线旧行为不变）");

        string savedRoot = null, tempRoot = null;
        GameObject menuRoot = null; WindowsManager wm = null; bool wmOwned = false;
        string savedNotice = ChatPanel.LastOfflineNotice;
        try
        {
            savedRoot = SaveCenter.OverrideRoot;
            tempRoot = Path.Combine(Path.GetTempPath(), "wf_chatpreview454_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(tempRoot);
            SaveCenter.OverrideRoot = tempRoot;
            SaveCenter.ResetForTest();
            ChatCache.ResetForTest();
            SocialData.ResetForTest();
            SocialOfflineStore.ResetForTest();
            ResetRuntimeForTests();

            var fake = new FakeTransport();
            SocialCloudRuntime.InstallForTest(new SocialCloudConfig(), fake, Dev);   // 先默认关（离线）

            // 生产建场：空场景 + 正交相机 + LayoutSpace + MainMenuRuntime.Build（内含 EnsureLoaded 播种 → BuildChatPreview 末尾 UpdateChatPreviews）
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0.019607844f);
            cam.aspect = LayoutSpace.DesignAspect; LayoutSpace.Apply(cam);
            menuRoot = new GameObject("ChatPreviewP0_MainMenuProbe");
            var menu = menuRoot.AddComponent<MainMenuRuntime>();
            menu.Build();
            wmOwned = WindowsManager.Instance == null;
            wm = wmOwned ? WindowsManager.Get() : WindowsManager.Instance;
            Tr(menu != null && wm != null, "前提 0：MainMenuRuntime.Build 完成、WindowsManager 可用");

            // ============================================================ A 离线（默认关）：旧行为不变
            MenuCheck.Section(_sink, "A 离线（默认关）：本地种子 2 条 ⇒ 入口可见、两行=种子、可点");
            Tr(!SocialCloudRuntime.Enabled && !SocialCloudChatBridge.IsChannelCloudActive("Global"), "A0 默认关：Runtime 未启用、Global 不归云");
            Tr(SocialData.ChatMessages.Count == 2 && SocialOfflineStore.IsSampleMessage(SocialData.ChatMessages[0]) && SocialOfflineStore.IsSampleMessage(SocialData.ChatMessages[1]), "A1 离线新档：本地种子 Global 2 条（底表仍含离线样例）");
            var offR1 = PreviewLabel(menu, 1); var offR2 = PreviewLabel(menu, 2);
            Tr(menu.ChatPreviewVisible, "A2 离线有种子：ChatPreviewVisible=true（入口可见，旧行为）");
            Tr(offR1 != null && offR2 != null && offR1.gameObject.activeSelf && offR2.gameObject.activeSelf, "A3 离线两行预览都激活");
            Tr(offR1 != null && Has(offR1.Text, "Vesper") && Has(offR1.Text, "离线样例") && offR2 != null && Has(offR2.Text, "Orin") && Has(offR2.Text, "离线样例"), "A4 离线两行仍是原离线样例（Vesper / Orin）");
            var hit = FindDeepByName(menu.transform, "ChatHit");
            var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
            Tr(wb != null && wb.onClick != null, "A5 离线 ChatHit 命中件挂着可点回调");
            if (wb == null || wb.onClick == null) return;

            // ============================================================ B 云在线 + 云消息 0 条：入口仍必须可见
            MenuCheck.Section(_sink, "B 云在线（假登录）+ 云历史 0 条：入口空态可见（仅圆图标），两行隐藏、无离线样例/旧残留");
            SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
            SocialCloudResult loginR = null;
            fake.Script(200, LoginOkAlice);
            SocialCloudRuntime.Login("alice", "pw-preview454", delegate(SocialCloudResult r) { loginR = r; });
            SocialCloudRuntime.PumpForTest(0f);
            Tr(loginR != null && loginR.Success && SocialCloudChatBridge.IsCloudOnline && SocialCloudRuntime.Status.Mode == "online_registered", "B0（前提）假登录成功 ⇒ 云在线 registered");
            if (loginR == null || !loginR.Success) return;
            Eq(SocialCloudChatBridge.VisibleMessagesForChannel("Global").Count, 0, "B1 Global 归云且云来源行为 0（本地种子被过滤，只是不画）");
            Eq(SocialData.ChatMessages.Count, 2, "B2 底表仍有 2 条本地种子（未删）");

            SocialCloudChatBridge.RefreshViewIfChanged();   // = 生产 MainMenuRuntime.Update 每帧调用的同一入口
            Tr(menu.ChatPreviewVisible, "B3 ★ 云在线 Global 活跃 + 云消息 0 条 ⇒ ChatPreviewVisible=true（入口不消失）");
            var onR1 = PreviewLabel(menu, 1); var onR2 = PreviewLabel(menu, 2);
            Tr(onR1 != null && onR2 != null && !onR1.gameObject.activeSelf && !onR2.gameObject.activeSelf, "B4 空态两行预览保持隐藏（SetPreviewRow(null) ⇒ 节点 inactive：离线样例/旧文字不渲染）");
            var previewRoot = FindDeepByName(menu.transform, "ChatPreview");
            var containerTf = previewRoot != null ? FindDeepByName(previewRoot, "Container") : null;
            var cq = containerTf != null ? containerTf.GetComponent<ImageQuad>() : null;
            Tr(cq != null && cq.FillAmount <= 0.0001f && cq.Tint.a <= 0.0001f, "B6 空态底板不填充/不淡入（Container fill=0、alpha=0 ⇒ 不会出现一条空红条）");
            var iconTf = previewRoot != null ? FindDeepByName(previewRoot, "Button") : null;
            Tr(iconTf != null && iconTf.localScale.x >= 0.99f && iconTf.localScale.y >= 0.99f, "B7 空态圆图标直接到位（localScale≈1，无残余缩小）");
            Tr(!menu.ChatPreviewTweening, "B8 空态不跑出现动画（_cpTween=false）");

            // ============================================================ C 点击空态入口 → 真开 ChatPanel → 驱动 Tick 发 chat.history
            MenuCheck.Section(_sink, "C 点空态入口：真开 ChatPanel(Global)、面板不画样例、Tick 发 chat.history{Global,after:0}");
            wb.onClick();     // = 生产 ChatPreviewClicked：先 SetChatPreviewVisible(false) 再 OpenChat
            var chat = ChatPanel.LastOpened;
            Tr(chat != null && chat.CurrentState == WindowState.Open && chat.gameObject.activeInHierarchy, "C0 ★ 空态点 ChatHit ⇒ 真开 ChatPanel（LastOpened Open / activeInHierarchy）");
            Tr(!menu.ChatPreviewVisible, "C1 点击后预览收起（原版读了就收；在线关窗后由 D 段恢复）");
            if (chat == null) return;
            Eq(chat.CurrentChannelName, "Global", "C2 起始频道 = Global");
            var tab = chat.CurrentTabView as ChatTab;
            Tr(tab != null && tab.BuiltRows == 0, "C3 在线空历史：面板当前页 0 行（离线样例不混显；实得 " + (tab != null ? tab.BuiltRows : -1) + "）");

            int callsBeforeHist = fake.Calls.Count;
            SocialCloudChatBridge.TickForTest(chat.CurrentState == WindowState.Open, chat.CurrentChannelName);   // 与 ChatPanel.Update → Tick 同一段 TickCore
            var histCall = fake.Last;
            Tr(fake.Calls.Count == callsBeforeHist + 1 && histCall != null && histCall.Request != null && Has(histCall.Request.Url, "op=chat.history"), "C4 ★ 面板打开后第一拍即发 1 条 chat.history");
            Tr(histCall != null && Has(histCall.Request.JsonBody, "\"channel\":\"Global\"") && Has(histCall.Request.JsonBody, "\"after\":0"), "C5 请求体 channel=Global、after=0（cursor 从本地 Global 云行最大 ServerId=0 起算，本地种子不计）");
            Eq(SocialCloudChatBridge.ActiveChannel, "Global", "C6 ActiveChannel=Global（轮询已开始）");
            Tr(SocialCloudChatBridge.PollingActive, "C7 PollingActive=true");
            fake.RespondLast(200, HistoryEmptyGlobal);
            Eq(SocialCloudChatBridge.HistoryCursor, 0L, "C8 空历史回包：cursor 仍 0");
            Eq(SocialData.ChatMessages.Count, 2, "C9 空历史回包不产消息（底表仍只有 2 条本地种子）");
            Eq(menu.ChatPreviewVisible, false, "C10 面板开着时预览维持已收起（读了就收）");

            // ============================================================ D 关闭 ChatPanel → 在线入口必须重新可见（不能读一次就永久消失）
            MenuCheck.Section(_sink, "D 关闭 ChatPanel：Online ⇒ 预览重新 Show（空态圆图标），且可再次点开");
            chat.Close();
            SimulatePanelDisable(chat);   // Play 模式由 Unity 自动调 OnDisable；EditMode 批处理在此显式走同一生产钩子
            Tr(chat.CurrentState == WindowState.Closed && !chat.gameObject.activeSelf, "D0 ChatPanel 已关闭（OnDisable → OnPanelClosed）");
            Tr(!SocialCloudChatBridge.PollingActive && SocialCloudChatBridge.ActiveChannel == "" && SocialCloudChatBridge.HistoryCursor == 0, "D1 关窗即停轮询并清频道/游标");
            Tr(menu.ChatPreviewVisible, "D2 ★ 在线关闭聊天后入口重新可见（ChatPreviewVisible=true，不会永久消失）");
            var dR1 = PreviewLabel(menu, 1); var dR2 = PreviewLabel(menu, 2);
            Tr(dR1 != null && dR2 != null && !dR1.gameObject.activeSelf && !dR2.gameObject.activeSelf, "D3 关窗恢复的仍是空态：两行隐藏、无旧样例残留");
            Tr(cq != null && cq.FillAmount <= 0.0001f && cq.Tint.a <= 0.0001f && iconTf != null && iconTf.localScale.x >= 0.99f, "D4 恢复后仍是图标+空底板（fill=0 / α=0 / 图标 scale≈1）");

            wb.onClick();     // 再次点开（入口可重复使用；OpenByRef 对已关窗会新建实例）
            var chat2 = ChatPanel.LastOpened;
            Tr(chat2 != null && chat2.CurrentState == WindowState.Open && chat2.gameObject.activeInHierarchy, "D5 ★ 恢复后的入口可再次点开 ChatPanel（新实例 Open）");
            Tr(!menu.ChatPreviewVisible, "D6 第二次点击后预览再次收起");
            if (chat2 == null) return;
            Eq(chat2.CurrentChannelName, "Global", "D7 重开后起始频道 = Global");
            int callsBeforeHist2 = fake.Calls.Count;
            SocialCloudChatBridge.TickForTest(chat2.CurrentState == WindowState.Open, chat2.CurrentChannelName);
            var histCall2 = fake.Last;
            Tr(fake.Calls.Count == callsBeforeHist2 + 1 && histCall2 != null && IsHistory(histCall2) && Has(histCall2.Request.JsonBody, "\"channel\":\"Global\"") && Has(histCall2.Request.JsonBody, "\"after\":0"), "D8 重开后轮询按本地最大云 id=0 重新起算，再发 chat.history{Global,after:0}");

            // ============================================================ E 收到第一条云消息：入表 + 预览两行/入口联动；再关窗仍可见
            MenuCheck.Section(_sink, "E 云消息到达：并入本地表、预览显示云消息（非样例）；关窗后入口仍可见并保留最新云消息");
            fake.RespondLast(200, HistoryOneCloudGlobal);
            Eq(SocialCloudChatBridge.HistoryCursor, 100L, "E0 cursor 推进到 100");
            Eq(SocialData.ChatMessages.Count, 3, "E1 云消息 id=100 并入底表（本地种子 2 + 云 1）");
            SocialData.ChatMessage cloudMsg = null;
            for (int i = 0; i < SocialData.ChatMessages.Count; i++) if (SocialData.ChatMessages[i] != null && SocialData.ChatMessages[i].ServerId == 100) cloudMsg = SocialData.ChatMessages[i];
            Tr(cloudMsg != null && cloudMsg.Channel == "Global" && cloudMsg.Source == SocialData.ChatMessage.SourceCloud && cloudMsg.Sender == "bob" && cloudMsg.Text == "first cloud message from bob", "E2 并入行：Channel=Global / Source=Cloud / Sender=bob / 正文=服务端回包");
            Tr(menu.ChatPreviewVisible, "E3 收到云消息后预览可见（ImportCloudChat → RefreshAfterChatChange → UpdateChatPreviews → Show）");
            menu.StepChatPreview(1f);
            var eR1 = PreviewLabel(menu, 1); var eR2 = PreviewLabel(menu, 2);
            Tr(eR1 != null && eR1.gameObject.activeSelf && Has(eR1.Text, "bob") && Has(eR1.Text, "first cloud message from bob"), "E4 预览第 1 行 = 最新云消息（bob: first cloud message from bob）");
            Tr(eR2 != null && !eR2.gameObject.activeSelf, "E5 只有 1 条云消息：第 2 行收起（不拿离线种子补位）");
            Tr(!Has(eR1 != null ? eR1.Text : "", "离线样例") && !Has(eR2 != null ? eR2.Text : "", "离线样例"), "E6 预览不含离线样例");

            chat2.Close();
            SimulatePanelDisable(chat2);
            Tr(chat2.CurrentState == WindowState.Closed && !chat2.gameObject.activeSelf, "E7 再次关闭 ChatPanel");
            Tr(menu.ChatPreviewVisible, "E8 ★ 有云消息时关窗后入口仍可见");
            menu.StepChatPreview(1f);
            var e2R1 = PreviewLabel(menu, 1); var e2R2 = PreviewLabel(menu, 2);
            Tr(e2R1 != null && e2R1.gameObject.activeSelf && Has(e2R1.Text, "bob") && Has(e2R1.Text, "first cloud message from bob") && e2R2 != null && !e2R2.gameObject.activeSelf, "E9 关窗恢复后仍显示最新云消息 1 行、无离线样例补位");
            Tr(cq != null && cq.FillAmount >= 0.99f && cq.Tint.a >= 0.99f && iconTf != null && iconTf.localScale.x >= 0.99f, "E10 有消息时底板填充/淡入与图标动画收尾到终态（fill=1 / α=1 / scale=1）");

            // ============================================================ F 登出：回旧离线行为
            MenuCheck.Section(_sink, "F 登出/离线：恢复原离线显示口径（种子与原表照旧；离线 0 条仍隐藏）");
            SocialCloudRuntime.Logout();
            Tr(!SocialCloudChatBridge.IsCloudOnline, "F0 登出后 IsCloudOnline=false");
            SocialCloudChatBridge.RefreshViewIfChanged();   // = MainMenu.Update 下一拍
            Tr(menu.ChatPreviewVisible, "F1 登出后离线视图：本地种子仍在底表 ⇒ ChatPreviewVisible=true（离线旧行为）");
            menu.StepChatPreview(1f);
            var fR1 = PreviewLabel(menu, 1); var fR2 = PreviewLabel(menu, 2);
            Tr(fR1 != null && fR2 != null && fR1.gameObject.activeSelf && fR2.gameObject.activeSelf, "F2 登出后离线两行预览都激活（原表全量：种子 2 + 已落盘云 1 的末两条）");
            Tr(fR1 != null && Has(fR1.Text, "Orin") && Has(fR1.Text, "离线样例") && fR2 != null && Has(fR2.Text, "bob") && Has(fR2.Text, "first cloud message from bob"), "F3 登出后离线显示原表末两条（Orin 离线样例上移 + 已落盘云消息 bob；不再套云过滤）");
            Tr(ReferenceEquals(SocialCloudChatBridge.VisibleMessagesForChannel("Global"), SocialData.ChatMessages), "F4 登出后取数口原样返回 SocialData.ChatMessages 本体");

            // 离线清空 ⇒ 隐藏（旧「0 条 ⇒ 不 Show」逐字不变）
            SocialData.ChatMessages.Clear();
            menu.UpdateChatPreviews();
            var gR1 = PreviewLabel(menu, 1); var gR2 = PreviewLabel(menu, 2);
            Tr(!menu.ChatPreviewVisible && gR1 != null && gR2 != null && !gR1.gameObject.activeSelf && !gR2.gameObject.activeSelf, "F5 离线清空消息 ⇒ UpdateChatPreviews 隐藏入口、两行收起（旧行为不变；⛔ 只有云在线空态才保留入口）");
        }
        catch (Exception e)
        {
            Tr(false, "「在线空历史聊天入口」这一组抛异常：" + e.GetType().Name + "：" + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            try { if (wm != null) { wm.HidePopUp(true); wm.CloseAllWindows(); } } catch (Exception) { }
            try { if (menuRoot != null) UnityEngine.Object.DestroyImmediate(menuRoot); } catch (Exception) { }
            if (wmOwned)
            {
                try { if (wm != null) UnityEngine.Object.DestroyImmediate(wm.gameObject); } catch (Exception) { }
                try { var anchors = GameObject.Find("Window Anchors"); if (anchors != null) UnityEngine.Object.DestroyImmediate(anchors); } catch (Exception) { }
            }
            ResetRuntimeForTests();
            try
            {
                // 清临时盘 → 清内存 → 还原全局（SaveCenter.OverrideRoot 仍指向本件临时目录）
                SocialOfflineStore.ResetForTest();
                SocialData.ResetForTest();
                ChatCache.ResetForTest();
                SaveCenter.OverrideRoot = savedRoot;
                SaveCenter.ResetForTest();
                if (!string.IsNullOrEmpty(tempRoot) && Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
            }
            catch (Exception e) { Debug.LogWarning(_sink.P + "清理临时存档出声：" + e.Message); }
            ChatPanel.LastOfflineNotice = savedNotice;
            Debug.Log(_sink.P + "SocialCloudChatPreviewEntry 合计：" + _sink.Pass + " 通过 / " + _sink.Fail + " 失败");
        }
    }

    static bool IsHistory(FakeCall c) { return c != null && c.Request != null && Has(c.Request.Url, "op=chat.history"); }

    /// <summary>EditMode 批处理不会自动派发 MonoBehaviour.OnDisable（Play 模式由 Unity 自动调）；自检在 Close() 后经反射调同一条生产钩子。
    /// 若宿主环境已自动调过一次，再调一次是幂等的（轮询已清、无在途翻译、预览重算两次同值）。</summary>
    static void SimulatePanelDisable(ChatPanel chat)
    {
        if (chat == null) return;
        var mi = typeof(ChatPanel).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
        if (mi != null) mi.Invoke(chat, null);
    }
}
