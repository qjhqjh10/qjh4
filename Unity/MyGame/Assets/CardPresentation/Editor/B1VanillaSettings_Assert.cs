// B1VanillaSettings_Assert.cs — 会话441 · B1「设置窗回 vanilla」行为断言（2026-12-26）
// 口径：原版 prefab / 反编译 / 官方 13 语言表；硬编码官方 EN/ZH 期望值，防 Loc 表被改回自拟。
// 宿主：B106W15_Assert.Run 末尾调用（计入同一 CheckSink）。
// 覆盖：账户页/登录弹窗占位为空；注册校验三态（InvalidEmail / InvalidPassword / 离线 ServiceUnavailable）；
//       登录弹窗非法邮箱、短密码、Forgot 无效/有效、合法凭据白字等待→红字失败（不关窗、不写账号）；
//       英文档 FPS Limit 官方大小写；退出确认两颗原版钮（Cancel 左 / Exit 右）；兑换码失败留原窗显示官方错误。
using System;
using CardPresentation;
using UnityEngine;

public static class B1VanillaSettings_Assert
{
    // 官方词条（Resources/official_loc_13lang.json 现读，硬编码作锚）
    const string ZhInvalidEmail = "无效的电子邮件地址";
    const string ZhInvalidPassword = "无效的密码";
    const string ZhConnErr = "连接服务器错误。请检查您的互联网连接并再试一次。如果问题仍然存在，请联系support@everguild.com";
    const string EnInvalidEmail = "Invalid Email Address";
    const string EnInvalidPassword = "Invalid Password";
    const string EnConnErr = "Error connecting to server. Please check your Internet connection and try again. If the problem persists, please contact support@everguild.com";
    const string EnRedeemFail = "Something went wrong. Please try again.";

    static bool Eq<X>(CheckSink s, X got, X want, string msg) { MenuCheck.Check(s, got, want, msg); return Equals(got, want); }
    static void Ok(CheckSink s, bool c, string msg) { MenuCheck.True(s, c, msg); }

    static Label LabelAt(Transform t, string path)
    {
        if (t == null || string.IsNullOrEmpty(path)) return null;
        var n = t.Find(path);
        return n != null ? n.GetComponent<Label>() : null;
    }

    static bool Press(Transform parent, string name)
    {
        var n = parent != null ? MenuCheck.FindChild(parent, name) : null;
        var wb = n != null ? n.GetComponentInChildren<WindowButton>(true) : null;
        if (wb == null || wb.onClick == null) return false;
        wb.onClick.Invoke();
        return true;
    }

    static bool TypeInto(TextInputField f, string text)
    {
        if (f == null) return false;
        f.EndEdit(false);
        f.BeginEdit();
        f.FeedText(text);
        f.Tick();
        return f.Value == text;
    }

    public static void Run(SettingsWindow win, CheckSink s)
    {
        MenuCheck.Section(s, "⑥ 会话441 · B1：设置窗回 vanilla（账户/登录只落官方失败态；FPS Limit；退出两钮；兑换失败留原窗）");
        Ok(s, win != null, "（前提）拿到设置窗");
        if (win == null) return;

        var langWas = Loc.Current;
        bool locPersistWas = Loc.PersistOverride;
        bool accPersistWas = SettingsWindow.AccountState.PersistOverride;
        bool regWas = SettingsWindow.AccountState.Registered;
        string mailWas = SettingsWindow.AccountState.Email;
        var tabWas = win.Current;
        Loc.PersistOverride = true;
        SettingsWindow.AccountState.PersistOverride = true;
        SettingsWindow.AccountState.ResetForTest();
        try
        {
            Loc.SetLanguage(AvailableLanguages.Chinese);
            win.OpenTab(SettingsTab.Account);
            Ok(s, !win.AccountLoggedIn, "（前提）真实初态 = 未登录（旧自设计 PlayerPrefs 不驱动 UI）");

            // ---- ① 占位字：原版 Placeholder m_text 空串 ----
            var acPhE = LabelAt(win.AccountEmail != null ? win.AccountEmail.Root : null, "Text Area/Placeholder");
            var acPhP = LabelAt(win.AccountPassword != null ? win.AccountPassword.Root : null, "Text Area/Placeholder");
            Ok(s, acPhE != null && string.IsNullOrEmpty(acPhE.Text), "账户页 InputEmail 的 Placeholder 文案为空串（原版 m_text=\"\"）");
            Ok(s, acPhP != null && string.IsNullOrEmpty(acPhP.Text), "账户页 InputPassword 的 Placeholder 文案为空串");

            // ---- ② 注册：校验 → 官方错误；合法输入只落连接失败 ----
            win.AccountEmail.SetText("bad"); win.AccountPassword.SetText("123456"); win.AccountRegister();
            Eq(s, win.AccountError != null ? win.AccountError.Text : null, ZhInvalidEmail, "注册：邮箱 `bad` ⇒ 官方「无效的电子邮件地址」");
            Ok(s, !win.AccountLoggedIn, "…仍未登录");
            win.AccountEmail.SetText("new@example.invalid"); win.AccountPassword.SetText("12345"); win.AccountRegister();
            Eq(s, win.AccountError != null ? win.AccountError.Text : null, ZhInvalidPassword, "注册：密码 5 位 ⇒ 官方「无效的密码」");
            win.AccountPassword.SetText("123456"); win.AccountRegister();
            Eq(s, win.AccountError != null ? win.AccountError.Text : null, ZhConnErr, "注册：合法输入离线 ⇒ 官方连接失败文案");
            Ok(s, !win.AccountLoggedIn, "…不写 AccountState（⛔ 不假装注册成功）");
            Eq(s, SettingsWindow.AccountState.Email, "", "…AccountState.Email 仍为空");
            Ok(s, win.AccountPassword != null && win.AccountPassword.Text == "123456" && win.AccountPassword.Interactable,
               "…页面不切到已登录版式（密码框仍是刚输入的明文、仍可编辑，不是 10 颗星）");
            Ok(s, win.AccountError != null && win.AccountError.Text.IndexOf("local simulation", StringComparison.OrdinalIgnoreCase) < 0,
               "…错误行不含自拟 local simulation");

            // ---- ③ 登录弹窗 ----
            win.ShowLoginWindow();
            Ok(s, win.LoginWindowOpen, "（前提）登录弹窗已打开");
            var le = win.LoginWindowEmail; var lp = win.LoginWindowPassword;
            var lwPhE = LabelAt(le != null ? le.Root : null, "Text Area/Placeholder");
            var lwPhP = LabelAt(lp != null ? lp.Root : null, "Text Area/Placeholder");
            Ok(s, lwPhE != null && string.IsNullOrEmpty(lwPhE.Text), "登录弹窗 InputEmail 的 Placeholder 文案为空串");
            Ok(s, lwPhP != null && string.IsNullOrEmpty(lwPhP.Text), "登录弹窗 InputPassword 的 Placeholder 文案为空串");

            le.SetText("abcde"); lp.SetText("123456"); win.LoginWindowSubmit();
            Ok(s, !win.LoginWaitingForTest && win.LoginWindowOpen && !win.AccountLoggedIn, "登录：非法邮箱 abcde ⇒ 不等待、窗不关、未登录");
            Eq(s, win.LoginWindowError != null ? win.LoginWindowError.Text : null, ZhInvalidEmail, "…弹窗错误行 = 官方 InvalidEmailAddress");
            Ok(s, win.LoginWindowError != null && win.LoginWindowError.color == Color.red, "…红字");

            le.SetText("user@example.com"); lp.SetText("12345"); win.LoginWindowSubmit();
            Ok(s, !win.LoginWaitingForTest && win.LoginWindowOpen, "登录：密码 5 位 ⇒ 不同进入等待态");
            Eq(s, win.LoginWindowError != null ? win.LoginWindowError.Text : null, ZhInvalidPassword, "…弹窗错误行 = 官方 InvalidPassword");

            // Forgot Password（弹窗内）无效 / 有效
            le.SetText("bad"); lp.SetText("123456");
            Ok(s, Press(win.LoginWindowNode, "Forgot Password"), "（前提）点得到弹窗 Forgot Password");
            Eq(s, win.LoginWindowError != null ? win.LoginWindowError.Text : null, ZhInvalidEmail, "Forgot Password：无效邮箱 ⇒ 弹窗错误行官方 InvalidEmailAddress");
            le.SetText("user@example.com");
            Ok(s, Press(win.LoginWindowNode, "Forgot Password"), "（前提）再点 Forgot Password");
            Eq(s, win.LoginWindowError != null ? win.LoginWindowError.Text : null, ZhConnErr, "Forgot Password：有效邮箱离线 ⇒ 官方连接失败（⛔ 不谎称 ResetEmailSent）");
            Ok(s, win.LoginWindowOpen && !win.AccountLoggedIn, "…窗仍开、仍未登录");

            // 合法凭据：白字等待 → 超时走失败回调 A5
            win.ShowLoginWindow();   // 重置输入/错误行
            le.SetText("user@example.com"); lp.SetText("123456"); win.LoginWindowSubmit();
            Ok(s, win.LoginWaitingForTest, "登录：合法凭据 ⇒ 进入等待态");
            Eq(s, win.LoginWindowError != null ? win.LoginWindowError.Text : null, "登录中", "…等待字 = 官方中文「登录中」");
            Ok(s, win.LoginWindowError != null && win.LoginWindowError.color == Color.white, "…等待字为白色");
            win.PumpLoginWaitForTest(5f);
            Ok(s, !win.LoginWaitingForTest && win.LoginWindowOpen && !win.AccountLoggedIn, "推进 5 秒 ⇒ 失败收尾：窗保持打开、仍未登录");
            Eq(s, win.LoginWindowError != null ? win.LoginWindowError.Text : null, ZhConnErr, "…弹窗错误行 = 官方连接失败中文串");
            Ok(s, win.LoginWindowError != null && win.LoginWindowError.color == Color.red, "…失败字为红色");
            Ok(s, le.Text == "user@example.com" && lp.Text == "123456", "…输入保留");
            win.HideLoginWindow();

            // ---- ④ 英文档：同一入口给官方英文；FPS Limit 大小写 ----
            Loc.SetLanguage(AvailableLanguages.English);
            win.OpenTab(SettingsTab.Account);
            win.AccountEmail.SetText("new@example.invalid"); win.AccountPassword.SetText("123456"); win.AccountRegister();
            Eq(s, win.AccountError != null ? win.AccountError.Text : null, EnConnErr, "EN：注册合法输入离线 ⇒ 官方连接失败英文串");
            win.AccountEmail.SetText("bad"); win.AccountRegister();
            Eq(s, win.AccountError != null ? win.AccountError.Text : null, EnInvalidEmail, "EN：注册非法邮箱 ⇒ 官方 `Invalid Email Address`");
            win.AccountEmail.SetText("new@example.invalid"); win.AccountPassword.SetText("12345"); win.AccountRegister();
            Eq(s, win.AccountError != null ? win.AccountError.Text : null, EnInvalidPassword, "EN：注册短密码 ⇒ 官方 `Invalid Password`");
            Eq(s, Loc.T("Settings/Graphics/FrameLimit"), "FPS Limit", "EN：Graphics 页 `Settings/Graphics/FrameLimit` = 官方 `FPS Limit`（大写 L）");
            win.OpenTab(SettingsTab.Graphics);
            var fpsTitle = MenuCheck.FindChild(MenuCheck.FindChild(MenuCheck.FindChild(win.transform, "Graphics Tab"), "FPS Limit"), "Title");
            var fpsLb = fpsTitle != null ? fpsTitle.GetComponentInChildren<Label>(true) : null;
            Ok(s, fpsLb != null && fpsLb.Text == "FPS Limit", "EN：图像页 FPS 行标题实显 `FPS Limit`");

            // ---- ⑤ 退出确认：原版两颗钮（左 Cancel / 右 Exit） ----
            win.OpenTab(SettingsTab.General);
            var gtab = MenuCheck.FindChild(win.transform, "General Tab");
            Ok(s, gtab != null, "（前提）General Tab 取得到");
            if (gtab != null && Press(gtab, "Close Game Button"))
            {
                var pop = WindowsManager.Instance != null ? WindowsManager.Instance.popUpWindow as PopUpGameWindow : null;
                Ok(s, pop != null, "点 Exit Game ⇒ 出原版两钮确认窗（PopUpGameWindow）");
                if (pop != null)
                {
                    Eq(s, pop.MessageShown, "Exit game?", "…标题 = 官方 `Exit game?`");
                    Ok(s, pop.HasSecondary, "…有两颗钮（旧实现只有一颗 Exit）");
                    Eq(s, pop.PrimaryShown, "Cancel", "…左钮 = Cancel");
                    Eq(s, pop.SecondaryShown, "Exit", "…右钮 = Exit");
                    pop.Close();   // 只关窗，不点任何钮（点 Exit 在编辑器里不会退出，但这里不需要触发退出路径）
                }
            }
            else Ok(s, false, "（前提）点得到 General 页 Close Game Button（Hit/WindowButton 在）");

            // ---- ⑥ 兑换码：离线失败留在原 PromptPopup 的错误行，不弹自拟长文 ----
            SettingsWindow.ResetRedeemProbeForTest();
            win.OpenTab(SettingsTab.General);
            Ok(s, Press(gtab, "Redeem Code"), "（前提）点得到 Redeem Code");
            var rp = SettingsWindow.LastRedeemPromptForTest;
            Ok(s, rp != null && rp.gameObject.activeSelf && rp.HasInputRow, "兑换码：原版输入窗已打开且有输入行");
            if (rp != null && rp.HasInputRow)
            {
                Ok(s, TypeInto(rp.InputField, "FOO"), "（前提）输入行收到 `FOO`");
                var okBtn = MenuCheck.FindChild(rp.transform, "OkButton");
                var okWb = okBtn != null ? okBtn.GetComponentInChildren<WindowButton>(true) : null;
                Ok(s, okWb != null && okWb.onClick != null, "（前提）PromptPopup OkButton 绑了 onClick");
                if (okWb != null && okWb.onClick != null) okWb.onClick.Invoke();
                Eq(s, SettingsWindow.LastRedeemCodeForTest, "FOO", "提交值传到 TryRedeemCode");
                Eq(s, SettingsWindow.RedeemSubmitCount, 1, "提交计数 = 1");
                Ok(s, rp != null && rp.gameObject.activeSelf, "失败后原 PromptPopup **仍在屏上**（不再先关窗）");
                Ok(s, rp != null && rp.HasError, "…原窗错误行亮起（HasError）");
                Ok(s, rp != null && rp.HasInputRow && rp.InputField != null && rp.InputField.Value == "FOO",
                   "…重建后输入行仍在、已输入文本保留");
                var errOk = false;
                if (rp != null)
                    foreach (var lb in rp.GetComponentsInChildren<Label>(true))
                        if (lb != null && lb.Text == EnRedeemFail) { errOk = true; break; }
                Ok(s, errOk, "…屏上错误行文本 = 官方 `Something went wrong. Please try again.`");
                Ok(s, SettingsWindow.LastRedeemPopupShownForTest == false, "…没有另弹自拟 RedeemCodeUnavailable 弹窗");
                if (rp != null && rp.gameObject.activeSelf) rp.Close();
            }
        }
        finally
        {
            if (win.LoginWindowOpen) win.HideLoginWindow();
            Loc.SetLanguage(langWas);
            Loc.PersistOverride = locPersistWas;
            win.RefreshTexts();
            SettingsWindow.AccountState.RestoreForTest(regWas, mailWas);
            SettingsWindow.AccountState.PersistOverride = accPersistWas;
            win.OpenTab(tabWas);
        }

        // ---------------- ⑦ 🆕 2026-12-26（会话447 · 账号界面域）：设置控件「操作 → 生效 → 持久化/启动还原」接线 ----------------
        SettingsDomain_Assert.Run(win, s);
    }
}
