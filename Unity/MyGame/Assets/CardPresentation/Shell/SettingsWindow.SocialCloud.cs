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
        /// <summary>🆕 会话462 云存档：登出前正在限时冲刷账号档（防重复点击；完成后才调 RequestLogout）。</summary>
        bool _cloudLogoutInFlight;
        /// <summary>账号页 Register 请求在途（防双击重复提交）。</summary>
        bool _cloudRegisterInFlight;
        /// <summary>登录弹窗 Login 请求在途。⛔ `TickLoginWait` 见它直接 return（不是写在这一档的旧离线等待）。</summary>
        bool _cloudLoginInFlight;
        /// <summary>`AccountContinueAsCloudGuest` 在途。</summary>
        bool _cloudGuestInFlight;
        /// <summary>本次提交的账号名（仅用于回包 Name 为空时的回退显示；⛔ 不存密码）。</summary>
        string _cloudLoginSubmittedName = "";
        string _cloudRegisterSubmittedName = "";
        /// <summary>🆕 会话469：本次登录提交前是否释放过旧账号（A）的在线云会话（A→B 直换 / 同号重登）；失败时须还原 A。</summary>
        bool _cloudSwitchPrevReleased;

        /// <summary>🆕 会话469：登录/预取/提交任一步失败时还原切号前的旧账号云会话（只还原一次；没有暂存则无操作）。</summary>
        void CloudRollbackDirectSwitchIfNeeded(string why)
        {
            if (!_cloudSwitchPrevReleased) return;
            _cloudSwitchPrevReleased = false;
            try
            {
                AccountSessionController.RollbackDirectAccountSwitch(delegate(bool ok)
                {
                    Debug.Log("[Settings][SocialCloud] 直换/重登失败（" + (why ?? "") + "）⇒ 旧账号云会话还原=" + ok + "（产品身份与本地档从未切换）");
                });
            }
            catch (Exception e) { Debug.LogWarning("[Settings][SocialCloud] 还原旧账号云会话异常：" + e.GetType().Name); }
        }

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
            _cloudSwitchPrevReleased = false;
            BeginLoginWaiting();   // 原版等待态：白字 TryingToLogin + 齿轮亮 + 两输入框与登录钮不可交互
            Debug.Log("[Settings][SocialCloud] 🔶 account.login -> 请求在途（nameLen=" + name.Length + "）；TickLoginWait 已暂停离线 0.6s 收尾");
            try
            {
                // 🆕 会话469 · A→B 直换（不经游客）：运行时不接受在线态再 Login（already_online）。
                //   已登录账号 A 时先把 A 的运行时令牌暂存内存并释放 A 的云会话（产品身份 A 的本地档/保管箱都不动）；
                //   新账号登录成功由 AcceptLogin 提交切换；任一步失败 → CloudRollbackDirectSwitchIfNeeded 还原 A。
                if (AccountGuestPolicy.Active && AccountIdentityStore.IsLoggedIn && !string.IsNullOrEmpty(name))
                    _cloudSwitchPrevReleased = AccountSessionController.BeginDirectAccountSwitch();
                // 回调可能在 Login 内同步到达（本地拒绝/假传输）；闸已先置 true 且等待态已亮。
                SocialCloudRuntime.Login(name, pw, CloudOnLoginResult);
            }
            catch (Exception e)
            {
                _cloudLoginInFlight = false;
                _cloudLoginSubmittedName = "";
                LoginShowMessage(CloudMsgOffline, Color.red);
                Debug.LogWarning("[Settings][SocialCloud] 🔶 account.login 派发异常 " + e.GetType().Name + " -> 离线失败提示，窗保持打开、未写账号态");
                CloudRollbackDirectSwitchIfNeeded("dispatch-exception");
            }
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关 · 会话454）：账号页原版预建的 `Logout Button` 是否点亮 = 自有云已启用且当前云在线。
        /// 原版 prefab 里它出厂恒关、`Refresh` 不碰；只在自有云在线（注册账号 / 云游客）时复用这颗原版钮（原版词条/几何）作出入口。
        /// 默认关 / 离线 / 仅本地 `SignIn` 自检注入（`Registered` 但非云在线）⇒ false，维持原版隐藏。</summary>
        public bool AccountCloudLogoutVisible
        {
            // 🆕 会话462 · 严格照原版离线 PC：AccountTab 预建的 Logout Button 恒隐藏（原版 Refresh 从不点亮它）；
            //   可见的退出入口是登录窗里登录钮正上方的「游客模式」钮（SettingsWindow.AccountGuestUi.cs）。
            //   Editor 旧宿主（AccountGuestPolicy.Active=false）保留会话454 的便利显示，避免旧断言全红。
            get
            {
                if (AccountGuestPolicy.Active) return false;
                return AccountState.IsCloudOnline && SocialCloudRuntime.Enabled;
            }
        }

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：登出/游客模式钮 = AccountSessionController.RequestLogout：
        /// 提交 guest 产品身份（切回 profiles/guest）→ 尽力 presence.offline + 清内存云会话/删 DPAPI 令牌 → 真实 Player 受控重启。
        /// 不是只清内存：原版离线「登出回登录前游客档」的 D4 等价。</summary>
        void CloudAccountLogout()
        {
            if (_cloudLogoutInFlight) return;   // 🆕 会话462 云存档：登出前冲刷在途，防重复提交
            // 🆕 会话462 云存档：登出前先把账号档里尚未上传的改动限时 PUT 一次（只上行；失败也继续登出，本地脏档留给下次登录对账）。
            //    FlushBeforeLogout 无需上传时会同步回调；需要网络时在主线程 Tick 完成后回调。回调里再提交 RequestLogout。
            if (AccountSessionController.IsLoggedIn && SocialCloudRuntime.Enabled)
            {
                _cloudLogoutInFlight = true;
                AccountCloudSave.FlushBeforeLogout(delegate(bool flushed)
                {
                    _cloudLogoutInFlight = false;
                    try { CloudAccountLogoutCommit(flushed); }
                    catch (Exception e) { Debug.LogWarning("[Settings][SocialCloud] 登出冲刷回调异常：" + e.GetType().Name); try { CloudAccountLogoutCommit(false); } catch (Exception) { } }
                });
                if (_cloudLogoutInFlight) CloudAccountShow("正在保存云端存档…", Color.white, "logout flush -> 请求在途（限时；失败不阻断登出）");
                return;
            }
            CloudAccountLogoutCommit(false);
        }

        void CloudAccountLogoutCommit(bool preflushOk)
        {
            string before = "";
            try { var st = SocialCloudRuntime.Status; if (st != null) before = st.Mode ?? ""; } catch { before = ""; }
            _cloudLoginSubmittedName = "";
            _cloudRegisterSubmittedName = "";
            string err;
            AccountLogoutOutcome outcome = AccountSessionController.RequestLogout(out err);
            if (outcome == AccountLogoutOutcome.Failed)
            {
                Debug.LogWarning("[Settings][SocialCloud] 退出登录失败：" + (err ?? "?") + "（保持当前账号，不切档）");
                CloudAccountShow(string.IsNullOrEmpty(err) ? "退出登录失败，请稍后重试" : ("退出登录失败：" + err), AcErrColor, "logout failed");
                return;
            }
            if (outcome == AccountLogoutOutcome.AlreadyGuest)
            {
                try { MessageToast.Show("当前已是游客模式", false); } catch { }
                RefreshAccount();
                return;
            }
            // LoggedOutInProcess（Editor/自检）或 Restarting（真实 Player：旧实例 Application.Quit 已由控制器调用）
            RefreshAccount();
            Debug.Log("[Settings][SocialCloud] 账号页退出登录（" + before + " -> offline_guest）：产品身份 guest，游客档 profiles/guest；云端登出前冲刷=" + (preflushOk ? "已同步/无需上传" : "未上传成功（本地脏档保留，下次登录对账）") + "；结果=" + outcome);
        }

        // ============================================================ 可选：云游客入口（留给后续 UI / 自检；⛔ 不挂到任何原版隐藏钮上）

        /// <summary>🔶 自己设计（非原版 · 服务器相关）：显式继续为「自有云游客」（`account.guest`）—— 成功同样是云在线（`OnlineCloudGuest`，心跳照常），
        /// 结果写在原版账号页错误行，登录版式复用原版已登录那一支。默认关 / 不可达 ⇒ 不假装成功、保持离线游客。
        /// 目前**没有可见按钮**调用它（原版账号页没有云游客控件，本笔不加自绘控件）。</summary>
        public void AccountContinueAsCloudGuest()
        {
            if (AccountGuestPolicy.Active)
            {
                // 🆕 会话462：真实 Player 不启用隐形的「云游客」入口 —— 产品游客 = 离线游客（本地 profiles/guest），
                //   不是服务端随机分配 pid 的云游客；「游客模式」钮走 AccountLogout 回本地游客档。仅 Editor 旧用例保留 API。
                Debug.Log("[Settings][SocialCloud] 🔶 account.guest ignored：产品两态只认离线游客/登录账号；云游客无可见入口、不参与身份");
                return;
            }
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
                // 🆕 会话462 · 照原版离线：注册（含同设备前两账号自动批准 active）**不自动登录**，不写账号身份、不切档、不装会话。
                //   提示玩家自己点「切换账户」用新账号登录；成功提示走原生 toast，不覆盖账号页常驻红字。
                Debug.Log("[Settings][SocialCloud] account.register 成功（未登录）：pid=" + (r.Pid ?? "") + " state=" + (r.State ?? "") + " ⇒ 保持离线游客/原状态，请玩家自行登录");
                if (this == null) return;
                string okMsg = "注册成功（同一设备前两个账号自动通过），请点「切换账户」用新账号登录";
                try { MessageToast.Show(okMsg, false); } catch { }
                CloudAccountShow(okMsg, Color.white, "register active(register-only；未登录)");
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

            // 🆕 会话462 云存档：注册账号登录成功、且不是同账号热刷新 ⇒ 在 AcceptLogin 提交身份之前异步预取新 pid 云档。
            //    · 预取期间保持登录等待态（_cloudLoginInFlight=true ⇒ TickLoginWait 不扣时、不提前收尾）。
            //    · 无档/有档已落地 → CanSwitch=true → 走原 AcceptLogin（DPAPI/闸/写身份/受控重启）。
            //    · 云不可达/坏包/外来载荷 → CanSwitch=false → 这里回滚本次新云会话，保持原身份原档、登录窗给暂时提示。
            if (r != null && r.Success && !r.IsGuest)
            {
                string pid = r.Pid ?? "";
                bool sameAccount = AccountSessionController.IsLoggedIn && string.Equals(AccountSessionController.AccountPid, pid, StringComparison.Ordinal);
                if (!sameAccount && SocialCloudRuntime.Enabled)
                {
                    _cloudLoginInFlight = true;   // 继续等待：云存档预取完成后才收尾
                    SocialCloudResult captured = r;
                    string submittedCaptured = submitted;
                    Debug.Log("[Settings][SocialCloud] account.login 成功 → 先读取云存档（pid=" + pid + "），完成后再提交账号切换");
                    try
                    {
                        AccountCloudSave.PrepareLoginSwitch(captured, delegate(AccountCloudLoginPlan plan)
                        {
                            _cloudLoginInFlight = false;
                            if (plan == null || !plan.CanSwitch)
                            {
                                string code = plan != null ? (plan.ErrorCode ?? "") : "null_plan";
                                string msg = plan != null && !string.IsNullOrEmpty(plan.ErrorMessage) ? plan.ErrorMessage : "云端存档暂时读不到，账号未切换，请稍后重试";
                                Debug.LogWarning("[Settings][SocialCloud] 云存档预取未通过 code=" + code + " ⇒ 保持原身份/原档，回滚本次新云会话");
                                try { SocialCloudRuntime.Logout(); } catch (Exception) { }   // 尚未写 DPAPI 令牌/身份；只撤运行时新会话
                                CloudRollbackDirectSwitchIfNeeded("prepare-plan-" + code);
                                try { if (this != null) LoginShowMessage(msg, Color.red); } catch (Exception) { }
                                return;
                            }
                            try { CloudCommitAccountLogin(captured, submittedCaptured, plan); }
                            catch (Exception e)
                            {
                                Debug.LogWarning("[Settings][SocialCloud] 云存档预取后提交登录异常：" + e.GetType().Name);
                                try { SocialCloudRuntime.Logout(); } catch (Exception) { }
                                CloudRollbackDirectSwitchIfNeeded("commit-exception");
                                try { if (this != null) LoginShowMessage("登录切换失败，已保持原身份，请稍后重试", Color.red); } catch (Exception) { }
                            }
                        });
                    }
                    catch (Exception e)
                    {
                        _cloudLoginInFlight = false;
                        Debug.LogWarning("[Settings][SocialCloud] 云存档预取派发异常：" + e.GetType().Name + " ⇒ 保持原身份/原档");
                        try { SocialCloudRuntime.Logout(); } catch (Exception) { }
                        CloudRollbackDirectSwitchIfNeeded("prepare-dispatch-exception");
                        LoginShowMessage("云端存档暂时读不到，账号未切换，请稍后重试", Color.red);
                    }
                    return;
                }
            }
            CloudCommitAccountLogin(r, submitted, null);
        }

        /// <summary>🆕 会话462：账号登录的统一提交（云存档预取通过后 / 同号热刷新 / 失败回包共用）。</summary>
        void CloudCommitAccountLogin(SocialCloudResult r, string submitted, AccountCloudLoginPlan plan)
        {
            if (r != null && r.Success)
            {
                string nm = !string.IsNullOrEmpty(r.Name) ? r.Name : submitted;
                if (r.IsGuest)
                {
                    LoginShowMessage("云游客会话不是账号登录，请使用玩家名与密码登录", Color.red);
                    try { SocialCloudRuntime.Logout(); } catch { }
                    CloudRollbackDirectSwitchIfNeeded("guest-result");
                    return;
                }
                string errMsg;
                AccountLoginOutcome outcome = AccountSessionController.AcceptLogin(r, submitted, out errMsg);
                if (outcome == AccountLoginOutcome.Failed)
                {
                    Debug.LogWarning("[Settings][SocialCloud] account.login 成功回包但账号未切换：" + (errMsg ?? "?") + " ⇒ 保持原身份/原档");
                    CloudRollbackDirectSwitchIfNeeded("accept-failed");
                    LoginShowMessage(string.IsNullOrEmpty(errMsg) ? "登录失败，请稍后重试" : errMsg, Color.red);
                    return;
                }
                // 🆕 会话469：新账号已提交（或同号热更新）⇒ 清掉直换暂存（旧账号内存令牌不留）。
                AccountSessionController.ClearDirectAccountSwitch();
                _cloudSwitchPrevReleased = false;
                string cloudTag = plan == null ? "" : (plan.AppliedCloud ? ("；云存档已应用 rev=" + plan.Rev + " files=" + plan.FileCount + (string.IsNullOrEmpty(plan.BackupName) ? "" : (" 旧本地备份=" + plan.BackupName))) : (plan.CloudHadSave ? "；云存档已预取" : "；云端无档（新账号档，不复制游客档）"));
                Debug.Log("[Settings][SocialCloud] account.login 成功：pid=" + (r.Pid ?? "") + " guest=" + r.IsGuest + " outcome=" + outcome
                          + (outcome == AccountLoginOutcome.Restarting ? "（身份已提交，受控重启/手动重开兜底）" : "（同号热更新或自检模式）") + cloudTag);
                if (outcome == AccountLoginOutcome.HotUpdated)
                {
                    // 同号热刷新 / Editor 非交互：立即请求一次对账（新进程重启路径由启动钩子自行对账）。
                    try { AccountCloudSave.RequestSync("login"); } catch (Exception) { }
                }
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
                // 待审批（含注册 pending 后再登录被 403 account_pending 拒）：黄字提示，窗保持打开、输入框与钮按长度闸恢复、未登录。
                LoginShowMessage(CloudMsgPendingLogin, CloudPendingColor);
                Debug.Log("[Settings][SocialCloud] 🔶 account.login 待审批：runtime state=" + mode + " code=" + code + " http=" + http + "；窗保持打开，未登录");
                return;
            }
            bool transport = CloudIsTransportFailure(r);
            string msg = CloudAuthFailureMessage(r, false);
            CloudRollbackDirectSwitchIfNeeded("login-failed:" + code);
            LoginShowMessage(msg, Color.red);
            Debug.LogWarning("[Settings][SocialCloud] 🔶 account.login 失败：code=" + code + " http=" + http + " mode=" + mode + (transport ? " -> 无法连接自有云，离线游客回退（未写账号态）" : " -> 被拒绝（未写账号态）"));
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
