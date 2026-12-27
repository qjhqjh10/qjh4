// SettingsWindow.SocialCloud.cs — 会话453 · 设置窗账号页 ⇄ 可选自建云客户端（SocialCloudRuntime）接线（slice social-account-ui）
//
// 🔶 自己设计（非原版 · 服务器相关）：原版账号页的 Register / Login / Logout 全部走官方 PlayFab（已关服）。
//    本 partial 只在「可选自建云」开关打开且配置有效（`SocialCloudRuntime.Enabled == true`，由环境变量 WF_REPLICA_SOCIAL_CLOUD 决定）
//    时，把**既有的原版控件**（账号页 Register 钮 / 输入框 / 错误行、Login Window 弹窗 / 登录钮 / 等待态 / 错误行）接到
//    自建 `/__social` 的 `account.register / account.login / account.guest / presence.offline`；不是官方协议、不替代本地离线模拟。
//
// 口径（与 SocialCloudRuntime / SocialCloudConfig 头注释一致）：
//   · **默认关闭**（开关未设/非 1|on|true，或开了但配置非法）：本文件的入口一个都不跑，SettingsWindow.cs 里各入口的旧离线路径逐字不变
//     （原版「连接服务器错误」官方词条、0.6s 固定等待收尾、AccountState 不写、零网络）。`SocialCloudRuntime.Enabled` 只是现读配置，不建对象/不起线程/不发请求。
//   · 开启后也**不自动联网**：只有玩家点原版 Register / Login Button（或将来显式调 `AccountContinueAsCloudGuest`）才发一次认证请求。
//   · 成功只认真实回包：`r.Success == true` 才 `AccountState.SetCloudOnline(r.Name, r.Pid)`（仅内存云在线字段，⛔ 不伪造 PlayFab 回包）。
//     注册待审批（r.Pending / code=pending / state=pending）→ 只写原版账号页错误行，不登录；登录遇到待审批（403 account_pending）→ 只写原版弹窗错误行，不关窗。
//     语义失败（409 name_taken / 400 bad_name·bad_password·bad_request / 401 bad_credentials / 403 account_rejected·account_deleted·account_inactive 等）→ 中文可读提示，不写账号态。
//     传输失败 / 超时 / 5xx / 畸形 / 降级（Mode=DegradedOffline）→ 明确告知「无法连接自有云，已保持离线游客模式」，账号态保持原样（离线游客/本地）。
//   · 可见 UI 只用原版已有的两行错误行（账号页 `_acError` / 登录弹窗 `_lwError`）；不新增可见控件；`🔶` 标记只出现在日志里。
//   · 日志只写 op / 结果 code / HTTP / 会话模式 / pid / 自拟状态；⛔ 绝不写密码、令牌或请求体。密码只在本次调用参数里出现，不保存；提交的名字只留作回包缺名时的回退显示。
//   · 等待态：登录继续用原版 `BeginLoginWaiting()`（白字 TryingToLogin + 齿轮 + 两输入框与钮禁用）；在途期间 `_cloudLoginInFlight=true`，
//     `TickLoginWait` 直接 return（不扣 0.6s 倒计时、不走离线 `FinishLoginWaiting`），由真实回包收尾（成功关窗 / 失败或待审批恢复控件并显示提示）。
using System;
using UnityEngine;

namespace CardPresentation
{
    public partial class SettingsWindow
    {
        // ---- 校验规则（与自建服务端 AccountStore 同口径：名字去首尾空白后 2..20 字符、密码至少 6 位；最终以服务端校验为准）----
        const int CloudAccountNameMin = 2;
        const int CloudAccountNameMax = 20;
        const int CloudPasswordMin = 6;

        // ---- 自拟中文提示（🔶 仅自建云开启时才会出现在原版错误行里；官方词条路径未改）----
        const string CloudMsgRegistering = "正在注册…";
        const string CloudMsgPendingRegister = "注册已提交，等待管理员批准（账号待审核）";
        const string CloudMsgPendingLogin = "账号待审核：请等待管理员批准后再登录";
        const string CloudMsgGuestConnecting = "正在连接自有云游客…";
        const string CloudMsgOffline = "无法连接自有云，已保持离线游客模式";
        const string CloudMsgNameLength = "账号名长度需为 2–20 个字符";
        const string CloudMsgPasswordLength = "密码至少需要 6 位";
        const string CloudMsgAlreadyCloud = "当前已登录自有云账号，请先退出登录后再试";

        /// <summary>待审批提示色（原版错误行是红色；待审批不是失败也不是成功，用琥珀色区分）。🔶 自己设计。</summary>
        static readonly Color CloudPendingColor = new Color(1f, 0.84f, 0.25f, 1f);

        // ---- 在途闸（全部只在主线程读写；回调第一句清零）----
        /// <summary>账号页 Register 请求在途（防双击重复提交）。</summary>
        bool _cloudRegisterInFlight;
        /// <summary>登录弹窗 Login 请求在途。⛔ `TickLoginWait` 见它直接 return（不是写在这一档的旧离线等待）。</summary>
        bool _cloudLoginInFlight;
        /// <summary>`AccountContinueAsCloudGuest` 在途。</summary>
        bool _cloudGuestInFlight;
        /// <summary>本次提交的账号名（仅用于回包 Name 为空时的回退显示；⛔ 不存密码）。</summary>
        string _cloudLoginSubmittedName = "";
        string _cloudRegisterSubmittedName = "";

        // ============================================================ 入口（由 SettingsWindow.cs 的 `if (SocialCloudRuntime.Enabled)` 小分支调用）

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：账号页 Register Button（原版 AccountTab.Register → PlayFab）。
        /// 用 `_acEmail` 当**账号名**、`_acPwd` 当密码；校验通过后调 `SocialCloudRuntime.Register`；结果全部落回原版账号页错误行。</summary>
        void CloudAccountRegister()
        {
            if (_cloudRegisterInFlight)
            {
                Debug.Log("[Settings][SocialCloud] 🔶 account.register ignored：已有注册请求在途（防重复提交）");
                return;
            }
            string name = (_acEmail != null ? _acEmail.Text : "").Trim();
            string pw = _acPwd != null ? _acPwd.Text : "";
            if (_acError != null) _acError.SetColor(AcErrColor);
            ShowAccountErrorText("");   // 与原版 Register 第一句相同：先清错误行

            if (name.Length < CloudAccountNameMin || name.Length > CloudAccountNameMax)
            {
                CloudAccountShow(CloudMsgNameLength, AcErrColor, "account.register 本地校验失败：账号名长度=" + name.Length + "（要求 2..20，未发请求）");
                return;
            }
            if (string.IsNullOrEmpty(pw) || pw.Length < CloudPasswordMin)
            {
                CloudAccountShow(CloudMsgPasswordLength, AcErrColor, "account.register 本地校验失败：密码长度不足（要求 ≥6，未发请求）");
                return;
            }

            _cloudRegisterInFlight = true;
            _cloudRegisterSubmittedName = name;
            CloudAccountShow(CloudMsgRegistering, Color.white, "account.register -> 请求在途（nameLen=" + name.Length + "）");
            try
            {
                // 回调可能在 Register 内同步到达（本地拒绝/假传输），因此闸已先置 true。
                SocialCloudRuntime.Register(name, pw, CloudOnRegisterResult);
            }
            catch (Exception e)
            {
                _cloudRegisterInFlight = false;
                _cloudRegisterSubmittedName = "";
                CloudAccountShow(CloudMsgOffline, AcErrColor, "account.register 派发异常 " + e.GetType().Name + " -> 离线游客回退（未写账号态）");
            }
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：登录弹窗那颗 `Login Button`（原版 BasicLoginWithEmailWindow.LoginButtonClick → PlayFab）。</summary>
        void CloudLoginSubmit()
        {
            if (_lwWaiting || _cloudLoginInFlight)
            {
                Debug.Log("[Settings][SocialCloud] 🔶 account.login ignored：登录请求在途（原版那颗钮此时不可点）");
                return;
            }
            string name = (_lwEmail != null ? _lwEmail.Text : "").Trim();
            string pw = _lwPwd != null ? _lwPwd.Text : "";
            if (name.Length < CloudAccountNameMin || name.Length > CloudAccountNameMax)
            {
                LoginShowMessage(CloudMsgNameLength, Color.red);
                Debug.Log("[Settings][SocialCloud] 🔶 account.login 本地校验失败：账号名长度=" + name.Length + "（要求 2..20，未发请求）");
                return;
            }
            if (string.IsNullOrEmpty(pw) || pw.Length < CloudPasswordMin)
            {
                LoginShowMessage(CloudMsgPasswordLength, Color.red);
                Debug.Log("[Settings][SocialCloud] 🔶 account.login 本地校验失败：密码长度不足（要求 ≥6，未发请求）");
                return;
            }

            _cloudLoginInFlight = true;
            _cloudLoginSubmittedName = name;
            BeginLoginWaiting();   // 原版等待态：白字 TryingToLogin + 齿轮亮 + 两输入框与登录钮不可交互
            Debug.Log("[Settings][SocialCloud] 🔶 account.login -> 请求在途（nameLen=" + name.Length + "）；TickLoginWait 已暂停离线 0.6s 收尾");
            try
            {
                // 回调可能在 Login 内同步到达（本地拒绝/假传输）；闸已先置 true 且等待态已亮。
                SocialCloudRuntime.Login(name, pw, CloudOnLoginResult);
            }
            catch (Exception e)
            {
                _cloudLoginInFlight = false;
                _cloudLoginSubmittedName = "";
                LoginShowMessage(CloudMsgOffline, Color.red);
                Debug.LogWarning("[Settings][SocialCloud] 🔶 account.login 派发异常 " + e.GetType().Name + " -> 离线失败提示，窗保持打开、未写账号态");
            }
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关 · 会话454）：账号页原版预建的 `Logout Button` 是否点亮 = 自有云已启用且当前云在线。
        /// 原版 prefab 里它出厂恒关、`Refresh` 不碰；只在自有云在线（注册账号 / 云游客）时复用这颗原版钮（原版词条/几何）作出入口。
        /// 默认关 / 离线 / 仅本地 `SignIn` 自检注入（`Registered` 但非云在线）⇒ false，维持原版隐藏。</summary>
        public bool AccountCloudLogoutVisible
        {
            get { return AccountState.IsCloudOnline && SocialCloudRuntime.Enabled; }
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：登出。尽力通知 `presence.offline`（不等待/不重试）并清云会话；
        /// 再清账号页内存云在线态并刷新回未登录版式（`RefreshAccount` 同时把 `Logout Button` 关回隐藏、恢复注册钮与可编辑输入框）。</summary>
        void CloudAccountLogout()
        {
            string before = "";
            try
            {
                var st = SocialCloudRuntime.Status;
                if (st != null) before = st.Mode ?? "";
            }
            catch (Exception) { before = ""; }
            try
            {
                SocialCloudRuntime.Logout();   // 同步：清令牌/身份回 OfflineGuest；在途认证/心跳的迟到回调作废（cancelled）
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Settings][SocialCloud] 🔶 account.logout threw " + e.GetType().Name);
            }
            AccountState.ClearCloudOnline();
            AccountState.SignOut();
            _cloudLoginSubmittedName = "";
            _cloudRegisterSubmittedName = "";
            RefreshAccount();   // Registered 已回 false：RefreshAccount 隐藏 Logout、恢复 Register 钮与可编辑空输入框；on=false ⇒ 不会弹订阅窗
            Debug.Log("[Settings][SocialCloud] 🔶 账号页 Logout：自有云登出（before=" + before + " -> offline_guest）；已回退离线游客 / 本地离线模拟照常；Logout 钮已随 RefreshAccount 关回隐藏");
        }

        // ============================================================ 可选：云游客入口（留给后续 UI / 自检；⛔ 不挂到任何原版隐藏钮上）

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：显式继续为「自有云游客」（`account.guest`）—— 成功同样是云在线（`OnlineCloudGuest`，心跳照常），
        /// 结果写在原版账号页错误行，登录版式复用原版已登录那一支。默认关 / 不可达 ⇒ 不假装成功、保持离线游客。
        /// 目前**没有可见按钮**调用它（原版账号页没有云游客控件，本笔不加自绘控件）。</summary>
        public void AccountContinueAsCloudGuest()
        {
            if (!SocialCloudRuntime.Enabled)
            {
                Debug.Log("[Settings][SocialCloud] 🔶 account.guest ignored：自有云未启用 ⇒ 保持离线游客（逐字旧行为）");
                return;
            }
            if (_cloudGuestInFlight)
            {
                Debug.Log("[Settings][SocialCloud] 🔶 account.guest ignored：已有云游客请求在途");
                return;
            }
            _cloudGuestInFlight = true;
            CloudAccountShow(CloudMsgGuestConnecting, Color.white, "account.guest -> 请求在途");
            try
            {
                SocialCloudRuntime.CloudGuest(CloudOnGuestResult);
            }
            catch (Exception e)
            {
                _cloudGuestInFlight = false;
                CloudAccountShow(CloudMsgOffline, AcErrColor, "account.guest 派发异常 " + e.GetType().Name + " -> 离线游客回退（未写账号态）");
            }
        }

        // ============================================================ 回调（均在主线程；第一句清闸）

        void CloudOnRegisterResult(SocialCloudResult r)
        {
            _cloudRegisterInFlight = false;
            string submitted = _cloudRegisterSubmittedName ?? "";
            _cloudRegisterSubmittedName = "";

            if (r != null && r.Success)
            {
                string nm = !string.IsNullOrEmpty(r.Name) ? r.Name : submitted;
                // 仅内存云在线态（服务端名 + 服务端 pid）；⛔ 不写盘、不伪造 PlayFab。
                AccountState.SetCloudOnline(nm, r.Pid);
                Debug.Log("[Settings][SocialCloud] 🔶 account.register 成功：mode=" + (r.ModeName ?? "") + " pid=" + (r.Pid ?? "") + " -> 自有云在线（复用原版已登录版式）");
                if (this == null) return;
                RefreshAccount();
                return;
            }

            string code = r != null ? (r.Code ?? "") : "";
            int http = r != null ? r.HttpStatus : 0;
            string mode = r != null ? (r.ModeName ?? "") : "";
            if (CloudIsPending(r))
            {
                // 待审批：不是登录；AccountState 不写、不 Refresh；runtime 自己停在 PendingApproval（无令牌、不心跳）。
                CloudAccountShow(CloudMsgPendingRegister, CloudPendingColor, "account.register 待审批：runtime state=" + mode + " code=" + code + " http=" + http + "（未登录、保持离线游客）");
                return;
            }
            bool transport = CloudIsTransportFailure(r);
            string msg = CloudAuthFailureMessage(r, true);
            CloudAccountShow(msg, AcErrColor, "account.register 失败：code=" + code + " http=" + http + " mode=" + mode + (transport ? " -> 无法连接自有云，离线游客回退（未写账号态）" : " -> 被拒绝（未写账号态）"));
        }

        void CloudOnLoginResult(SocialCloudResult r)
        {
            _cloudLoginInFlight = false;
            string submitted = _cloudLoginSubmittedName ?? "";
            _cloudLoginSubmittedName = "";

            if (r != null && r.Success)
            {
                string nm = !string.IsNullOrEmpty(r.Name) ? r.Name : submitted;
                AccountState.SetCloudOnline(nm, r.Pid);
                Debug.Log("[Settings][SocialCloud] 🔶 account.login 成功：mode=" + (r.ModeName ?? "") + " pid=" + (r.Pid ?? "") + " guest=" + r.IsGuest + " -> 自有云在线");
                if (this == null) return;
                if (_lwLoading != null) _lwLoading.gameObject.SetActive(false);
                if (_lwError != null) _lwError.SetColor(AcErrColor);
                ShowLoginErrorText("");
                HideLoginWindow();
                RefreshAccount();
                return;
            }

            string code = r != null ? (r.Code ?? "") : "";
            int http = r != null ? r.HttpStatus : 0;
            string mode = r != null ? (r.ModeName ?? "") : "";
            if (CloudIsPending(r))
            {
                // 待审批（含注册 pending 后再登录被 403 account_pending 拒）：黄字提示、窗保持打开、输入框与钮按长度闸恢复、未登录。
                LoginShowMessage(CloudMsgPendingLogin, CloudPendingColor);
                Debug.Log("[Settings][SocialCloud] 🔶 account.login 待审批：runtime state=" + mode + " code=" + code + " http=" + http + "；窗保持打开，未登录");
                return;
            }
            bool transport = CloudIsTransportFailure(r);
            string msg = CloudAuthFailureMessage(r, false);
            LoginShowMessage(msg, Color.red);
            Debug.LogWarning("[Settings][SocialCloud] 🔶 account.login 失败：code=" + code + " http=" + http + " mode=" + mode + (transport ? " -> 无法连接自有云，离线游客回退（未写账号态）" : " -> 被拒绝（未写账号态）") + "；窗保持打开");
        }

        void CloudOnGuestResult(SocialCloudResult r)
        {
            _cloudGuestInFlight = false;
            if (r != null && r.Success)
            {
                AccountState.SetCloudOnline(r.Name, r.Pid);
                Debug.Log("[Settings][SocialCloud] 🔶 account.guest 成功：mode=" + (r.ModeName ?? "") + " pid=" + (r.Pid ?? "") + " guest=" + r.IsGuest + " -> 自有云游客在线");
                if (this == null) return;
                RefreshAccount();
                return;
            }
            string code = r != null ? (r.Code ?? "") : "";
            int http = r != null ? r.HttpStatus : 0;
            string mode = r != null ? (r.ModeName ?? "") : "";
            if (CloudIsPending(r))
            {
                CloudAccountShow(CloudMsgPendingLogin, CloudPendingColor, "account.guest 待审批：runtime state=" + mode + " code=" + code + " http=" + http + "（未登录）");
                return;
            }
            bool transport = CloudIsTransportFailure(r);
            string msg = CloudAuthFailureMessage(r, false);
            CloudAccountShow(msg, AcErrColor, "account.guest 失败：code=" + code + " http=" + http + " mode=" + mode + (transport ? " -> 无法连接自有云，离线游客回退（未写账号态）" : " -> 被拒绝（未写账号态）"));
        }

        // ============================================================ UI 写入口（只碰原版已有的两行错误行）

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：账号页错误行写一条自建云状态/提示（先定色再写，写法同账号页既有 ShowAccountErrorText）。</summary>
        void CloudAccountShow(string msg, Color color, string logTag)
        {
            Debug.Log("[Settings][SocialCloud] 🔶 " + logTag + " | 账号页错误行 = " + msg);
            if (this == null) return;   // 窗口树已销毁：运行时/账号态与日志照常，不碰旧树控件
            if (_acError != null) _acError.SetColor(color);
            ShowAccountErrorText(msg);
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：原版登录弹窗失败分支 `LoginShowError` 的「自拟文案」变体（同形：
        /// 结束等待态 · 藏齿轮 · 两输入框恢复可交互 · 错误块亮 · 按钮按长度闸重算 · 窗不关）。官方词条路径 `LoginShowError` 未改。</summary>
        void LoginShowMessage(string msg) { LoginShowMessage(msg, Color.red); }

        void LoginShowMessage(string msg, Color color)
        {
            _lwWaiting = false;
            _loginWaitTimer = 0f;
            if (_lwLoading != null) _lwLoading.gameObject.SetActive(false);
            if (_lwEmail != null) _lwEmail.SetInteractable(true);
            if (_lwPwd != null) _lwPwd.SetInteractable(true);
            if (_lwErrorBox != null) _lwErrorBox.gameObject.SetActive(true);
            if (_lwError != null) _lwError.SetColor(color);
            ShowLoginErrorText(msg ?? "");
            CheckLoginButtonState();
        }

        // ============================================================ 结果分类 / 文案映射（纯函数，日志只记 code/http/mode）

        /// <summary>是否「待审批」（注册 pending：code=pending/Mode=PendingApproval/Pending=true；登录被拒：code=account_pending/Pending=true/Mode=PendingApproval）。</summary>
        static bool CloudIsPending(SocialCloudResult r)
        {
            if (r == null) return false;
            if (r.Pending) return true;
            if (r.Mode == SocialCloudMode.PendingApproval) return true;
            string c = (r.Code ?? "").Trim().ToLowerInvariant();
            return c == SocialCloudCodes.Pending || c == "account_pending";
        }

        /// <summary>是否「连不上自有云」一类（超时/网络/5xx/畸形响应/降级/未启用/组件缺失/内部派发失败）⇒ 统一回退离线游客文案。</summary>
        static bool CloudIsTransportFailure(SocialCloudResult r)
        {
            if (r == null) return true;
            if (r.Mode == SocialCloudMode.DegradedOffline) return true;
            if (r.HttpStatus >= 500) return true;
            string c = (r.Code ?? "").Trim().ToLowerInvariant();
            switch (c)
            {
                case SocialCloudCodes.Timeout:
                case SocialCloudCodes.Network:
                case SocialCloudCodes.ServerError:
                case SocialCloudCodes.MalformedResponse:
                case SocialCloudCodes.DegradedOffline:
                case SocialCloudCodes.Disabled:
                case SocialCloudCodes.NotInstalled:
                case SocialCloudCodes.InternalError:
                case "storage_error":
                    return true;
            }
            return false;
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：把自建云认证失败的 `r.Code` 映射成可读中文（不把英文 Error 直接印给玩家、也不吞掉未知码）。
        /// <paramref name="registering"/> 只影响待审批/401 的措辞。⛔ 绝不包含密码/令牌。</summary>
        static string CloudAuthFailureMessage(SocialCloudResult r, bool registering)
        {
            if (r == null) return CloudMsgOffline;
            string code = (r.Code ?? "").Trim();
            string lc = code.ToLowerInvariant();

            if (CloudIsPending(r)) return registering ? CloudMsgPendingRegister : CloudMsgPendingLogin;
            if (CloudIsTransportFailure(r)) return CloudMsgOffline;

            switch (lc)
            {
                case "name_taken": return "该账号名已被注册，请换一个名称";
                case "bad_name": return "账号名无效：需为 2–20 个字符且不含控制字符";
                case "bad_password": return "密码不符合要求：至少需要 6 位";
                case "bad_request": return "请求无效，请检查账号名和密码";
                case SocialCloudCodes.InvalidArgument: return "请求无效，请检查账号名和密码";
                case "bad_credentials": return "账号名或密码错误";
                case SocialCloudCodes.Unauthorized:
                case "invalid_session":
                case "session_expired": return "登录凭据无效或登录状态已失效，请重新登录";
                case "account_pending": return CloudMsgPendingLogin;
                case "account_rejected": return "账号审核未通过，无法登录";
                case "account_deleted": return "该账号已被删除，无法登录";
                case "account_inactive": return "该账号当前不可用，无法登录";
                case SocialCloudCodes.Busy: return "已有账号请求正在处理中，请稍候再试";
                case SocialCloudCodes.AlreadyOnline: return CloudMsgAlreadyCloud;
                case SocialCloudCodes.Cancelled: return "请求已取消，请重试";
                case SocialCloudCodes.NotAuthenticated: return "尚未登录自有云，请重新登录";
                case SocialCloudCodes.ReservedOp: return "自有云请求无效，请稍后重试";
                case "unknown_op": return "自有云服务不支持该操作（版本可能不匹配）";
                case "rate_limited":
                case "too_many_requests": return "请求过于频繁，请稍后再试";
            }
            if (r.HttpStatus == 401) return registering ? "自有云拒绝了注册请求（HTTP 401）" : "登录凭据无效或登录状态已失效，请重新登录";
            if (r.HttpStatus == 403) return "账号当前不可用，无法登录";
            if (r.HttpStatus == 429) return "请求过于频繁，请稍后再试";
            if (lc.Length == 0 || lc.StartsWith("http_", StringComparison.Ordinal)) return "自有云返回了意外响应，请稍后再试";
            return "自有云账号操作失败（错误码：" + code + "）";
        }

        // ============================================================ 自检夹具（Editor 断言用）

        /// <summary>Editor 断言夹具（会话454 · 🔶 仅自检）：只建 `Account Tab` 那一棵（含原版预建的 `Logout Button`）。
        /// 与 <see cref="BuildCogFixtureForTest"/> 同形：⛔ 不调 `Create`/`Open`（不写静态 `Instance`、不碰玩家档）。跑完由调用方销毁。</summary>
        public static SettingsWindow BuildAccountCloudFixtureForTest(Transform parent)
        {
            var go = new GameObject("SettingsWindow_AccountCloud_Fixture");
            if (parent != null) go.transform.SetParent(parent, false);
            var w = go.AddComponent<SettingsWindow>();
            w.type = WindowType.Popup;
            var page = Node(w.transform, "AccountCloud Fixture Page", 0f, 0f, 1920f, 1080f);
            w.BuildAccountPage(page);
            return w;
        }
    }
}
