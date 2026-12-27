// SocialCloudAccountLogoutUi_Assert.cs — 会话454 · 设置→账户页「登出」可见入口断言（🔶 自有云在线态）
//
// 背景：真实 Player 注册成功后账号页进入已登录版式，但原版 `Logout Button` 在 BuildAccountPage 里被 SetActive(false)、
//       `RefreshAccount()` 也从不点亮它 ⇒ 界面没有登出入口。修的判据：仅 `AccountCloudLogoutVisible`（Enabled ∧ 云在线）时显示。
// 怎么跑：`Unity.exe -batchmode -quit -projectPath D:/4/Unity/MyGame -executeMethod SocialCloudAccountLogoutUi_Assert.Run -logFile <log>`
//       或宿主内 `SocialCloudAccountLogoutUi_Assert.Run()` 后读 `Pass` / `Fail`。全程不联网：假传输注入，不读 env、不写盘、不碰 PlayerPrefs。
using System;
using System.Collections.Generic;
using CardPresentation;
using UnityEngine;

public static class SocialCloudAccountLogoutUi_Assert
{
    static readonly CheckSink _sink = new CheckSink("[SocialCloudAccountUi] ");
    public static int Pass { get { return _sink.Pass; } }
    public static int Fail { get { return _sink.Fail; } }

    static void Tr(bool c, string msg) { MenuCheck.True(_sink, c, msg); }
    static void Eq<T>(T got, T want, string msg) { MenuCheck.Check(_sink, got, want, msg); }

    const string Dev = "dev-account-ui-0001";
    const string Base = "http://127.0.0.1:1/t/pathtoken";
    const string LoginOkAlice =
        "{\"ok\":true,\"pid\":\"p-alice\",\"name\":\"alice\",\"state\":\"active\",\"guest\":false,\"sess\":\"SESS-SECRET-UI-1\",\"expiresAt\":\"2027-01-01T00:00:00.000Z\",\"expiresAtEpoch\":1798761600,\"expiresAtMs\":1798761600000}";

    /// <summary>最小假传输：Post 只记账；有预设回包就排进主线程队列，只有 DrainMainThread（PumpForTest 驱动）才回调。不联网。</summary>
    sealed class FakeTransport : ISocialCloudTransport
    {
        public readonly List<SocialCloudHttpRequest> Calls = new List<SocialCloudHttpRequest>();
        readonly Queue<SocialCloudHttpResponse> _scripted = new Queue<SocialCloudHttpResponse>();
        readonly Queue<Action> _pending = new Queue<Action>();

        public void Script(int status, string body)
        {
            _scripted.Enqueue(new SocialCloudHttpResponse { Status = status, Body = body ?? "" });
        }

        public void Post(SocialCloudHttpRequest request, Action<SocialCloudHttpResponse> onMainThread)
        {
            Calls.Add(request);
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

    static bool On(Transform t) { return t != null && t.gameObject.activeSelf; }

    public static void Run()
    {
        _sink.Pass = 0; _sink.Fail = 0;
        MenuCheck.Section(_sink, "SocialCloud · 账号页 Logout 可见入口（默认关/离线隐藏；自有云在线显示；点击登出清云态并恢复未登录版式）");

        bool wasReg = SettingsWindow.AccountState.Registered;
        string wasMail = SettingsWindow.AccountState.Email;
        bool wasPersist = SettingsWindow.AccountState.PersistOverride;
        DemoData demo = null;
        bool wasShown = false;
        SettingsWindow w = null;
        try
        {
            SettingsWindow.AccountState.PersistOverride = true;   // 自检不写玩家档
            SettingsWindow.AccountState.ResetForTest();
            // 自检期间屏蔽原版「登录后首次自动弹订阅新闻通讯确认窗」（`RefreshAccount(on=true)` 会走 `MaybeShowNewsletterPopup`）：
            // 只改内存位、不 Save；finally 还原。否则本地 `SignIn` 夹具那一拍可能弹窗/写玩家档，打断断言。
            demo = DemoDataStore.Current;
            if (demo != null) { wasShown = demo.suscriptionPopupShowed; demo.suscriptionPopupShowed = true; }
            w = SettingsWindow.BuildAccountCloudFixtureForTest(null);
            Tr(w != null, "前提 0：`BuildAccountCloudFixtureForTest` 建出了账户页（走生产 `BuildAccountPage`）");
            if (w == null) return;

            var page = MenuCheck.FindChild(w.transform, "Account Tab");
            var reg = MenuCheck.FindChild(page, "Register Button");
            var reset = MenuCheck.FindChild(page, "Reset Password");
            var news = MenuCheck.FindChild(page, "Subscribe Newsletter");
            var sw = MenuCheck.FindChild(page, "Switch Account Button");
            var logout = MenuCheck.FindChild(page, "Logout Button");
            Tr(page != null && reg != null && reset != null && news != null && sw != null && logout != null,
               "前提 1：账户页里原版控件 `Register Button` / `Reset Password` / `Subscribe Newsletter` / `Switch Account Button` / `Logout Button` 都在（原版 GO 名）");
            if (page == null || reg == null || reset == null || news == null || sw == null || logout == null) return;
            var hit = logout.Find("Hit");   // 直接子件：Logout Button > Hit（透明命中区，挂 WindowButton）
            var wb = hit != null ? hit.GetComponent<WindowButton>() : null;
            Tr(wb != null && wb.onClick != null, "前提 2：`Logout Button/Hit` 挂着 `WindowButton.onClick`（可点入口已接线）");
            if (wb == null || wb.onClick == null) return;
            Tr(SettingsWindow.AcSwitchR < SettingsWindow.AcLogoutL && SettingsWindow.AcSwitchR < SettingsWindow.AcLogoutR
               && SettingsWindow.AcSwitchL < SettingsWindow.AcSwitchR,
               "前提 3：原版设计坐标 `Switch Account Button` [" + SettingsWindow.AcSwitchL + "," + SettingsWindow.AcSwitchR
               + "] 完全在 `Logout Button` [" + SettingsWindow.AcLogoutL + "," + SettingsWindow.AcLogoutR + "] 左侧（无重叠，同一行）");

            // ---------------- A 默认关（Enabled=false）：零行为变化 ----------------
            {
                var fake = new FakeTransport();
                SocialCloudRuntime.InstallForTest(new SocialCloudConfig(), fake, Dev);
                SettingsWindow.AccountState.ResetForTest();
                w.RefreshAccount();
                Tr(!SocialCloudRuntime.Enabled && SocialCloudRuntime.Status.Mode == "offline_guest", "A0 默认关：Runtime Enabled=false / offline_guest");
                Tr(!w.AccountCloudLogoutVisible, "A1 默认关 + 未登录：`AccountCloudLogoutVisible` = false");
                Tr(!On(logout), "A2 默认关 + 未登录：`Logout Button` 保持原版出厂隐藏");
                Tr(On(reg) && On(sw) && !On(reset) && !On(news), "A3 默认关 + 未登录：Register 显示 / Switch 显示 / Reset·Newsletter 隐藏（原版版式不变）");

                // 原版/自检的本地 SignIn 注入（Registered=true 但不是自有云在线）⇒ ⛔ 不能因此点亮 Logout
                SettingsWindow.AccountState.SignIn("selfcheck@example.invalid");
                w.RefreshAccount();
                Tr(SettingsWindow.AccountState.Registered && !SettingsWindow.AccountState.IsCloudOnline, "A4 本地自检 SignIn：Registered=true 但 IsCloudOnline=false");
                Tr(!w.AccountCloudLogoutVisible && !On(logout),
                   "A5 本地已登录版式（默认关 / 非云在线）：`Logout Button` 仍隐藏（🧨 若按 Registered 开关 ⇒ 本条红，原版离线多出一颗登出钮）");
                Tr(!On(reg) && On(reset) && On(news), "A6 本地已登录版式：Register 隐藏 / Reset·Newsletter 显示（原版 `Refresh` 不变）");
                Eq(fake.Calls.Count, 0, "A7 默认关：全程零网络请求（含 RefreshAccount）");
                SettingsWindow.AccountState.ResetForTest();
                w.RefreshAccount();
            }

            // ---------------- B 开关注入但离线（Enabled ∧ !IsCloudOnline） ----------------
            {
                var fake = new FakeTransport();
                var cfg = EnabledConfig();
                Tr(cfg.Enabled, "B0（前提）配置解析：开关开 + 合法 URL ⇒ Enabled=true");
                SocialCloudRuntime.InstallForTest(cfg, fake, Dev);
                SettingsWindow.AccountState.ResetForTest();
                w.RefreshAccount();
                Tr(SocialCloudRuntime.Enabled && !SocialCloudRuntime.Status.IsCloudOnline && !SettingsWindow.AccountState.IsCloudOnline, "B1 开关开但未登录云：Runtime 离线、账号页非云在线");
                Tr(!w.AccountCloudLogoutVisible && !On(logout), "B2 Enabled + 离线：`Logout Button` 隐藏（不是开关开就显示）");
                Tr(On(reg) && On(sw) && !On(reset) && !On(news), "B3 Enabled + 离线：未登录版式不变（Register 显示）");
                Eq(fake.Calls.Count, 0, "B4 Enabled + 离线 + RefreshAccount：零网络请求（不自动登录）");
            }

            // ---------------- C 自有云在线（假传输真登录 ⇒ runtime online_registered） ----------------
            {
                var fake = new FakeTransport();
                SocialCloudRuntime.InstallForTest(EnabledConfig(), fake, Dev);
                SettingsWindow.AccountState.ResetForTest();
                fake.Script(200, LoginOkAlice);
                SocialCloudResult loginR = null;
                SocialCloudRuntime.Login("alice", "pw-ui-test", delegate(SocialCloudResult r) { loginR = r; });
                SocialCloudRuntime.PumpForTest(0f);   // 排空主线程回调 ⇒ 登录成功并立即发首拍 presence.beat
                Tr(loginR != null && loginR.Success && SocialCloudRuntime.Status.Mode == "online_registered" && SocialCloudRuntime.Status.IsCloudOnline,
                   "C0（前提）假传输登录成功：Runtime 快照 = online_registered / IsCloudOnline");
                if (loginR == null || !loginR.Success) return;

                // 成功回调写云在线（与 CloudOnRegisterResult / CloudOnLoginResult 成功后同两行），再走生产 RefreshAccount
                SettingsWindow.AccountState.SetCloudOnline(loginR.Name, loginR.Pid);
                w.RefreshAccount();
                Tr(w.AccountCloudLogoutVisible, "C1 Enabled + 自有云在线：`AccountCloudLogoutVisible` = true");
                Tr(logout.gameObject.activeInHierarchy, "C2 Enabled + 自有云在线：原版 `Logout Button` 在屏幕上显示（activeInHierarchy）");
                Tr(PointerLayer.HitQuadForTest(wb) != null, "C3 显示后命中区生效（`PointerLayer.HitQuadForTest(WindowButton)` 非 null ⇒ 可接收点击）");
                Tr(On(sw) && !On(reg) && On(reset) && On(news), "C4 已登录版式：Switch 仍显示 / Register 隐藏 / Reset·Newsletter 显示（原版分支不变）");
                Eq(w.AccountEmail != null ? w.AccountEmail.Text : null, "alice", "C5 登录版式：账号名回填 `alice`");
                Eq(w.AccountPassword != null ? w.AccountPassword.Text : null, "**********", "C6 登录版式：密码框掩码 10 颗星");
                Tr(w.AccountEmail != null && !w.AccountEmail.Interactable && w.AccountPassword != null && !w.AccountPassword.Interactable,
                   "C7 登录版式：两颗输入框禁编辑");
                var lb = logout.GetComponentInChildren<Label>(true);
                Eq(lb != null ? lb.Text : null, Loc.T("Settings/Account/Logout"),
                   "C8 按钮文案 = 原版官方词条 `Settings/Account/Logout`（走 `Loc.T`，不是硬编码英文）");

                // ---------------- D 点击「登出」：走既有 AccountLogout → CloudAccountLogout ----------------
                int callsBefore = fake.Calls.Count;
                wb.onClick();   // = 命中区 WindowButton 的点击回调（与 SettingsScene.Click 同法）
                Eq(SocialCloudRuntime.Status.Mode, "offline_guest", "D1 点击后 Runtime 快照回 offline_guest");
                Tr(!SocialCloudRuntime.Status.IsCloudOnline && !SocialCloudRuntime.Status.HasSession, "D2 点击后 Runtime 无云在线 / 无会话令牌");
                Tr(!SettingsWindow.AccountState.IsCloudOnline && !SettingsWindow.AccountState.Registered, "D3 点击后账号页内存云在线态已清，Registered 回 false");
                Eq(SettingsWindow.AccountState.Email ?? "", "", "D4 点击后账号页 Email 清空");
                Tr(!w.AccountCloudLogoutVisible, "D5 点击后 `AccountCloudLogoutVisible` = false");
                Tr(!On(logout), "D6 点击后 `RefreshAccount` 把 `Logout Button` 关回隐藏");
                Tr(On(reg) && On(sw) && !On(reset) && !On(news), "D7 恢复未登录版式：Register 重新显示 / Switch 显示 / Reset·Newsletter 隐藏");
                Eq(w.AccountEmail != null ? w.AccountEmail.Text : null, "", "D8 恢复离线游客：邮箱（账号名）输入框清空");
                Eq(w.AccountPassword != null ? w.AccountPassword.Text : null, "", "D9 恢复离线游客：密码输入框清空");
                Tr(w.AccountEmail != null && w.AccountEmail.Interactable && w.AccountPassword != null && w.AccountPassword.Interactable,
                   "D10 恢复离线游客：两颗输入框恢复可编辑");
                Eq(w.AccountEmail != null ? w.AccountEmail.Text : "", "", "D11 离线回退：输入框空串");
                Tr(fake.Calls.Count == callsBefore + 1, "D12 登出尽力发了 1 条 presence.offline（假传输只记账，不等待/不重试）");
                var lastCall = fake.Calls.Count > 0 ? fake.Calls[fake.Calls.Count - 1] : null;
                Tr(lastCall != null && lastCall.Url != null && lastCall.Url.EndsWith("op=" + SocialCloudOps.PresenceOffline, StringComparison.Ordinal),
                   "D13 最后一条请求 URL = …?op=presence.offline");
                Tr(lastCall != null && lastCall.Session == "SESS-SECRET-UI-1", "D14 presence.offline 用登出前会话令牌带上 X-WF-Session（仅内存请求对象，日志不打印）");
            }
        }
        catch (Exception e)
        {
            Tr(false, "「账号页 Logout 可见入口」这一组抛异常：" + e.GetType().Name + "：" + e.Message);
        }
        finally
        {
            if (demo != null) demo.suscriptionPopupShowed = wasShown;
            if (w != null) UnityEngine.Object.DestroyImmediate(w.gameObject);
            SettingsWindow.AccountState.RestoreForTest(wasReg, wasMail);
            SettingsWindow.AccountState.PersistOverride = wasPersist;
            SocialCloudRuntime.ResetForTest();
            Debug.Log(_sink.P + "SocialCloudAccountLogoutUi 合计：" + _sink.Pass + " 通过 / " + _sink.Fail + " 失败");
        }
    }
}
