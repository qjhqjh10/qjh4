// AccountSessionController.cs — 会话462 · 产品身份（Guest/Account）与会话恢复的唯一协调口
//
// 分工（两根轴，⛔ 不再混用）：
//   · 轴 A 产品身份：AccountIdentityStore（落盘 identity.json）→ 决定 SaveRoot.Path、账户版式、常驻红字、社交/聊天门控。
//     只在成功登录 / 成功登出时变；网络断/降级/401 不改产品身份与本地档。
//   · 轴 B 云传输：SocialCloudRuntime/Session（内存令牌 + 心跳）。令牌另由 SocialCloudTokenStore（DPAPI）保管，用于冷启恢复。
//
// 登录成功：DPAPI 存令牌 → 提交身份 acct-<pid> → 尽力拉起新进程；新进程以 profiles/acct-<pid> 启动并从 DPAPI 恢复云会话/Refresh。
// 登出：提交身份 guest → Runtime.Logout / 删令牌 → 拉起新进程回 profiles/guest。原版 PC 的「不同 pid 搬档+伪重启」语义在 D4 的等价实现。
//
// 🔶 自己设计（非原版 · 服务器相关 + 生命周期）：D4 自有 /__social 会话与 DPAPI 保管、受控重启均是 D4 适配；
//    产品规则（离线游客只本地、账号档独立、游客不继承、登出回游客、注册不自动登录）照 E:/warpforge 原版离线自设计。
// ⛔ 日志绝不输出密码/令牌/加密明文/带令牌 URL；只记 pid、账号名（已公开显示名）、generation、结果码。
using System;
using UnityEngine;

namespace CardPresentation
{
    public enum AccountLoginOutcome { Failed = 0, HotUpdated = 1, Restarting = 2 }
    public enum AccountLogoutOutcome { AlreadyGuest = 0, LoggedOutInProcess = 1, Restarting = 2, Failed = 3 }

    public static class AccountSessionController
    {
        public const string LogPrefix = "[AccountSession] ";

        /// <summary>切档提交前闸（给云同步层用）：入参 fromKey,toKey；返回 null/空 = 放行（调用方已完成必要 flush/上传）；返回非空 = 拒绝并原状态不变。
        /// 在身份文件落盘与 Runtime.Logout 之前同步调用；只许做同步本地 flush/决策，不要在这里阻塞网络等待。</summary>
        public static Func<string, string, string> BeforeProfileCommit;
        /// <summary>身份提交后事件（进程内状态已切换；真实 Player 随后退出由新进程接管）。参数 fromKey,toKey。</summary>
        public static Action<string, string> AfterProfileCommitted;
        /// <summary>产品身份/会话视图变化（主线程）；MainMenuRuntime 可选订阅刷新门控；Player 因重启不依赖它。</summary>
        public static event Action Changed;

        public static string LastAction = "";
        public static string LastError = "";
        public static string LastBootRestore = "";
        public static int LoginCommitted;
        public static int LogoutCommitted;
        public static int BootRestoreAttempts;
        public static int BootRestoreSuccesses;

        // ============================================================ 🆕 会话469 · 运行时云会话恢复/退避（401 过期、断网/5xx、切档失败）
        // 状态：none（未启用/游客）· restoring（已从保管箱恢复，等 Refresh 结果）· online（云会话有效）
        //       retry_wait（网络/5xx 瞬态：保留令牌，按退避重试 Refresh）· relogin_required（令牌缺失/损坏/被 401 拒绝：需重新登录，绝不自动死循环）
        public static string CloudSessionState = "none";
        public static string CloudSessionReason = "";
        public static int CloudRecoveryAttempts;
        public static int CloudRecoverySuccesses;
        public static int CloudReloginRequired;
        public static long NextCloudRecoveryAtMs;
        /// <summary>自检：可替换时钟（毫秒）；null = 真实 UTC。</summary>
        public static Func<long> NowMsForTest;
        /// <summary>自检：允许在 Editor/注入态驱动 TickCloudRecovery 与失败回滚（生产恒 false，仅真实 Player + 产品身份生效）。</summary>
        public static bool RecoveryEnabledForTest;
        /// <summary>自检：拦截「账号名绑定 ProfileData.PlayerName」的实际写入，避免批处理碰到真实档案静态态。</summary>
        public static Action<string, string> ProfileNameApplierForTest;
        /// <summary>自检：拦截「读取本机显示名」以模拟已持久化/占位两种档案态（不碰真实 ProfileData）；null = 读真实 ProfileData.PlayerName。</summary>
        public static Func<string> ProfileNameReaderForTest;
        public static string LastProfileNameBound = "";

        public const int RecoveryBaseDelayMs = 2000;
        public const int RecoveryMaxDelayMs = 60000;
        static bool _refreshInFlight;
        static bool _forceRefreshCheck;      // /__saved4 报 401 时：即使运行时自认为在线，也要强制做一次 Refresh 校验

        // ============================================================ 🆕 会话469 · /__saved4 401 的凭据代次与有界恢复（真机 P_cloud_a.log 根因修复）
        // 凭据代次：每次「服务端已确认的新凭据」（Refresh 成功 / 同号热更新 / 新账号登录）单调 +1；登出/失效也 +1 使旧回调作废。
        //   AccountCloudSave 的每个请求带发起时的代次；旧代次的迟到 401 一律忽略（即使轮换出的令牌字符串与旧的相同 —— 服务端 token 可能同秒确定性相同）。
        public static long CloudSessionGeneration { get; private set; }
        /// <summary>/__saved4 返回 401 的次数（含恢复中被去重/过期被忽略的，仅诊断）。</summary>
        public static int CloudTransport401Seen;
        /// <summary>为 /__saved4 401 实际发起过的恢复 Refresh 次数（累计，仅诊断）。</summary>
        public static int CloudTransport401Recoveries;
        /// <summary>自上次「云存档确认健康」以来、为 transport-401 已用掉的恢复次数；合法 refresh 串行完成不会重置它，只有成功上传/确认干净才清零。</summary>
        public static int CloudTransport401Streak;
        /// <summary>连续 transport-401 允许的自动恢复刷新次数：成功刷新 1 次后，新凭据仍被存档接口 401 ⇒ 停止自动 refresh，转需重新登录。</summary>
        public const int MaxTransport401Recoveries = 1;
        public static bool TransportAuthExhausted { get { return CloudSessionState == "relogin_required" && (CloudSessionReason ?? "").IndexOf("transport_401", StringComparison.Ordinal) >= 0; } }

        // A→B 直换：释放旧运行时会话前暂存的旧账号会话（仅内存；绝不写日志/落盘）。
        static string _swTok = "", _swPid = "", _swName = "", _swExp = "";
        static bool _swPending;

        static long MsNow() { try { var f = NowMsForTest; if (f != null) return f(); } catch (Exception) { } return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

        /// <summary>退避毫秒：2 s → 4 s → 8 s → 16 s → 32 s → 60 s 封顶（attempts 从 0 起是已失败次数）。</summary>
        public static int RecoveryDelayMs(int failures)
        {
            if (failures < 0) failures = 0;
            if (failures > 5) failures = 5;
            long d = (long)RecoveryBaseDelayMs << failures;
            if (d > RecoveryMaxDelayMs) d = RecoveryMaxDelayMs;
            return (int)d;
        }

        /// <summary>账户页常驻提示：正常两态沿用 AccountGuestPolicy.ConnectionHint；仅云会话失效/重连中给更明确的红字状态（不写令牌/内部码）。</summary>
        public static string UiConnectionHint
        {
            get
            {
                if (!AccountIdentityStore.IsLoggedIn) return AccountGuestPolicy.HintOffline;
                if (CloudSessionState == "relogin_required") return "登录已过期，请重新登录";
                if (CloudSessionState == "retry_wait") return "网络不稳定，正在重新连接…";
                return AccountGuestPolicy.HintOnline;
            }
        }

        static bool RecoveryActive { get { return RecoveryEnabledForTest || (!Application.isEditor && AccountGuestPolicy.Active); } }

        public static bool IsLoggedIn { get { return AccountIdentityStore.IsLoggedIn; } }
        public static string AccountPid { get { return AccountIdentityStore.AccountPid; } }
        public static string AccountName { get { return AccountIdentityStore.AccountName; } }
        public static string ActiveKey { get { return AccountIdentityStore.ActiveKey; } }
        /// <summary>本进程当前使用的存档目录（真实 Player 在第一次取根后已固定；仅用于探针/诊断）。</summary>
        public static string ActiveProfileDir { get { try { return SaveRoot.Path; } catch { return ""; } } }
        public static string HintText { get { return AccountGuestPolicy.ConnectionHint; } }

        static void RaiseChanged()
        {
            try { var h = Changed; if (h != null) h(); } catch (Exception e) { Debug.LogWarning(LogPrefix + "Changed handler threw " + e.GetType().Name); }
        }

        static string CallCommitGate(string fromKey, string toKey)
        {
            try
            {
                var g = BeforeProfileCommit;
                if (g == null) return null;
                return g(fromKey, toKey) ?? "";
            }
            catch (Exception e)
            {
                Debug.LogWarning(LogPrefix + "BeforeProfileCommit threw " + e.GetType().Name + " ⇒ 保守拒绝切换");
                return "切档前保存/同步检查异常（" + e.GetType().Name + "）";
            }
        }

        static void NotifyCommitted(string fromKey, string toKey)
        {
            try { var h = AfterProfileCommitted; if (h != null) h(fromKey, toKey); } catch (Exception e) { Debug.LogWarning(LogPrefix + "AfterProfileCommitted threw " + e.GetType().Name); }
            RaiseChanged();
        }

        static bool SaveVaultFromRuntime(string pid, string fallbackName)
        {
            string token, tp, tn, te;
            if (!SocialCloudRuntime.ExportSessionForVault(out token, out tp, out tn, out te)) return false;
            if (!string.Equals(tp, pid, StringComparison.Ordinal)) return false;
            string nm = !string.IsNullOrEmpty(tn) ? tn : (fallbackName ?? "");
            return SocialCloudTokenStore.Save(pid, token, nm, te);
        }

        /// <summary>会话469：把 DPAPI 保管箱恢复成切换前的会话快照（仅在本次登录/切档失败回滚时用）。</summary>
        static void RestorePreviousVault(SocialCloudTokenSnapshot prev)
        {
            if (prev == null) { try { SocialCloudTokenStore.Delete(); } catch { } return; }
            if (!SocialCloudTokenStore.Save(prev.pid, prev.token, prev.name ?? "", prev.expiresAt ?? ""))
            {
                Debug.LogWarning(LogPrefix + "回滚旧账号令牌到保管箱失败（旧身份/旧本地档不受影响；下次启动可能需重新登录）");
            }
        }

        /// <summary>登录弹窗真实成功（main thread）后调用。r.Success && !r.IsGuest && pid 合法。失败时原状态不变（同号热刷新除外）。</summary>
        public static AccountLoginOutcome AcceptLogin(SocialCloudResult r, string fallbackName, out string error)
        {
            error = null;
            LastAction = "login";
            if (r == null || !r.Success) { error = "登录未成功"; LastError = error; return AccountLoginOutcome.Failed; }
            if (r.IsGuest) { error = "云游客会话不是账号登录"; LastError = error; return AccountLoginOutcome.Failed; }
            string pid = r.Pid ?? "";
            string nm = !string.IsNullOrEmpty(r.Name) ? r.Name : (fallbackName ?? "");
            if (!AccountIdentityStore.ValidPid(pid)) { error = "服务器没有返回有效账号 ID"; LastError = error; return AccountLoginOutcome.Failed; }

            bool wasLoggedIn = AccountIdentityStore.IsLoggedIn;
            string prevKey = AccountIdentityStore.ActiveKey;
            string targetKey = "acct-" + pid;
            // 会话469 · A→B 直换：先取出旧账号保管箱快照（只在内存），本次切换失败时回滚它，而不是把旧令牌一起删掉。
            SocialCloudTokenSnapshot prevVault = null;
            if (wasLoggedIn && !string.Equals(pid, AccountIdentityStore.AccountPid, StringComparison.Ordinal))
            {
                try { prevVault = SocialCloudTokenStore.Load(AccountIdentityStore.AccountPid); } catch (Exception) { prevVault = null; }
            }

            // 同 pid 再登录：只刷新令牌/显示态，不切档不重启（原版离线 PC 同 pid 热更新）。
            if (wasLoggedIn && string.Equals(pid, AccountIdentityStore.AccountPid, StringComparison.Ordinal))
            {
                if (!SaveVaultFromRuntime(pid, nm)) { error = "无法安全保存登录状态（DPAPI），已保持原在线会话"; LastError = error; return AccountLoginOutcome.Failed; }
                SettingsWindow.AccountState.SetCloudOnline(nm, pid);
                // 🆕 会话469 修复（真 Player P_acct1_b 复现）：同号热更新成功后必须把「登录已过期/重连中」状态清回 online，
                //   否则账户页常驻红字仍是「登录已过期，请重新登录」（UiConnectionHint 只看 CloudSessionState）。令牌已由上面轮换落盘，云会话确实有效。
                CloudSessionState = "online"; CloudSessionReason = ""; CloudRecoveryAttempts = 0; NextCloudRecoveryAtMs = 0; _refreshInFlight = false; _forceRefreshCheck = false;
                CloudRecoverySuccesses++; CloudTransport401Streak = 0;
                if (!string.IsNullOrEmpty(nm)) BindProfileDisplayName(nm, AccountIdentityStore.AccountName);
                LastError = ""; LoginCommitted++;
                Debug.Log(LogPrefix + "同账号 " + pid + " 再登录：令牌已轮换保存，不搬档不重启；云会话状态=online（账户页恢复「已连接服务器」）");
                AdvanceCloudCredential("login-hot", pid);
                RaiseChanged();
                return AccountLoginOutcome.HotUpdated;
            }

            // 不同身份（含 Guest→A / A→B）：先把新账号会话令牌加密落盘；失败则账号不切换，清掉本次内存登录态回原态。
            if (!SaveVaultFromRuntime(pid, nm))
            {
                error = "无法安全保存登录状态（DPAPI），账号未切换";
                LastError = error;
                try { SocialCloudRuntime.Logout(); } catch { }
                RestorePreviousVault(prevVault);
                Debug.LogWarning(LogPrefix + "登录后 DPAPI 保存失败 ⇒ 回滚本次云会话，身份仍 " + prevKey);
                return AccountLoginOutcome.Failed;
            }

            string veto = CallCommitGate(prevKey, targetKey);
            if (!string.IsNullOrEmpty(veto))
            {
                error = veto;
                LastError = error;
                try { SocialCloudRuntime.Logout(); } catch { }
                RestorePreviousVault(prevVault);
                return AccountLoginOutcome.Failed;
            }

            if (!AccountIdentityStore.SwitchToAccount(pid, nm))
            {
                error = "写入账号身份失败，账号未切换";
                LastError = error;
                try { SocialCloudRuntime.Logout(); } catch { }
                RestorePreviousVault(prevVault);
                return AccountLoginOutcome.Failed;
            }

            SettingsWindow.AccountState.SetCloudOnline(nm, pid);
            LoginCommitted++; LastError = "";
            CloudSessionState = "online"; CloudSessionReason = ""; CloudRecoveryAttempts = 0; NextCloudRecoveryAtMs = 0; _refreshInFlight = false; _forceRefreshCheck = false;
            CloudTransport401Streak = 0;
            AdvanceCloudCredential("login", pid);
            NotifyCommitted(prevKey, targetKey);
            Debug.Log(LogPrefix + "登录成功：产品身份 " + prevKey + " → " + targetKey + "（新档目录 profiles/" + targetKey + "；旧档保持原样）");

            if (!AccountRestart.IsInteractivePlayer)
            {
                // Editor / DisabledForTests：只提交身份与内存态，不拉起不退出。
                Debug.Log(LogPrefix + "非交互 Player / 自检：跳过进程重启（身份已写盘，仅下次真实启动选根）");
                return AccountLoginOutcome.HotUpdated;
            }

            string reason;
            bool ok = AccountRestart.TryRelaunch(out reason);
            Debug.Log(LogPrefix + "切账号档已提交；受控重启 ok=" + ok + " reason=" + reason + (ok ? "" : " ⇒ 手动重开兜底：退出旧实例后请玩家重新打开游戏"));
            AccountRestart.QuitOldInstance();
            return AccountLoginOutcome.Restarting;
        }

        /// <summary>登出/游客模式：只对已登录账号生效。提交 guest、清云会话与令牌；真实 Player 重启回游客档。</summary>
        public static AccountLogoutOutcome RequestLogout(out string error)
        {
            error = null;
            LastAction = "logout";
            if (!AccountIdentityStore.IsLoggedIn) { LastError = ""; return AccountLogoutOutcome.AlreadyGuest; }
            string prevKey = AccountIdentityStore.ActiveKey;
            string veto = CallCommitGate(prevKey, AccountIdentityStore.GuestKey);
            if (!string.IsNullOrEmpty(veto)) { error = veto; LastError = error; return AccountLogoutOutcome.Failed; }

            if (!AccountIdentityStore.SwitchToGuest())
            {
                error = "写入游客身份失败，账号未登出";
                LastError = error; return AccountLogoutOutcome.Failed;
            }
            LogoutCommitted++; LastError = "";
            CloudSessionState = "none"; CloudSessionReason = ""; CloudRecoveryAttempts = 0; NextCloudRecoveryAtMs = 0; _refreshInFlight = false; _forceRefreshCheck = false;
            CloudTransport401Streak = 0; CloudSessionGeneration++;
            ClearDirectAccountSwitch();
            try { SocialCloudRuntime.Logout(); } catch (Exception e) { Debug.LogWarning(LogPrefix + "Runtime.Logout threw " + e.GetType().Name); }
            SettingsWindow.AccountState.ClearCloudOnline();
            SettingsWindow.AccountState.SignOut();
            SocialCloudTokenStore.Delete();
            NotifyCommitted(prevKey, AccountIdentityStore.GuestKey);
            Debug.Log(LogPrefix + "登出成功：产品身份 " + prevKey + " → guest（账号档保留在 profiles/" + prevKey + "；游客档 profiles/guest）");

            if (!AccountRestart.IsInteractivePlayer)
            {
                Debug.Log(LogPrefix + "非交互 Player / 自检：跳过进程重启（身份已写盘，仅下次真实启动选根）");
                return AccountLogoutOutcome.LoggedOutInProcess;
            }
            string reason;
            bool ok = AccountRestart.TryRelaunch(out reason);
            Debug.Log(LogPrefix + "回游客档已提交；受控重启 ok=" + ok + " reason=" + reason + (ok ? "" : " ⇒ 手动重开兜底：退出旧实例后请玩家重新打开游戏"));
            AccountRestart.QuitOldInstance();
            return AccountLogoutOutcome.Restarting;
        }

        /// <summary>SocialCloudRuntime.Bootstrap 末尾调用：只对已登录产品身份尝试从 DPAPI 快照恢复云在线并 Refresh 校验/轮换令牌。</summary>
        public static void TryRestoreCloudSessionOnBoot()
        {
            if (!AccountGuestPolicy.Active) return;
            // 保证身份已落盘（若 Bootstrap 早于第一次 SaveRoot.Path，先补 EnsureBoot；幂等）。
            try { AccountIdentityStore.EnsureBoot(SaveRoot.BaseRoot); } catch (Exception eB) { Debug.LogWarning(LogPrefix + "boot ensure identity failed " + eB.GetType().Name); }
            if (!AccountIdentityStore.IsLoggedIn)
            {
                // 游客态绝不应保留账号令牌（登出/异常残留）：直接删除。
                if (SocialCloudTokenStore.Exists) { try { SocialCloudTokenStore.Delete(); Debug.Log(LogPrefix + "boot: 游客身份下发现残留 session.dat ⇒ 已删除"); } catch { } }
                CloudSessionState = "none"; CloudSessionReason = ""; _refreshInFlight = false;
                return;
            }
            string pid = AccountIdentityStore.AccountPid;
            string name = AccountIdentityStore.AccountName;
            // 🆕 会话469：账号名绑定本机显示名（主菜单左上/档案/云 presence 都读 ProfileData.PlayerName）。
            //   只在新账号档仍是默认占位名（或等于账号旧名）时写入账号名；玩家自己改过的本地名不覆盖。
            BindProfileDisplayName(name, null);
            BootRestoreAttempts++;
            LastAction = "boot-restore";
            SocialCloudTokenSnapshot snap = null;
            TokenLoadStatus ts = TokenLoadStatus.Missing;
            if (!string.IsNullOrEmpty(pid)) snap = SocialCloudTokenStore.LoadDetailed(pid, out ts);
            if (snap == null)
            {
                _refreshInFlight = false;
                if (ts == TokenLoadStatus.Missing || ts == TokenLoadStatus.Unsupported)
                {
                    // 没有可解密令牌（新账号档尚未登录云端/被 401 清理过）：需重新登录，云功能暂不可用，本地档照常。
                    CloudSessionState = "relogin_required"; CloudSessionReason = "token_" + ts.ToString().ToLowerInvariant();
                    LastBootRestore = "no-token-or-decrypt-failed";
                    try { SettingsWindow.AccountState.ClearCloudOnline(); } catch { }
                    Debug.Log(LogPrefix + "boot: 产品身份 acct-" + pid + " 已加载本地档，但无可恢复的会话令牌（" + ts + "）⇒ 云社交暂不可用，需重新登录（本地档不丢）");
                }
                else
                {
                    // 🆕 会话469：密文损坏/被替换/解密失败 ⇒ 不崩、不沿用、不泄露明文：把坏密文改名隔离（只移动密文），状态=需重新登录。
                    string q = SocialCloudTokenStore.QuarantineCorrupt();
                    CloudSessionState = "relogin_required"; CloudSessionReason = "token_" + ts.ToString().ToLowerInvariant();
                    LastBootRestore = "token-invalid:" + ts;
                    try { SettingsWindow.AccountState.ClearCloudOnline(); } catch { }
                    Debug.LogWarning(LogPrefix + "boot: 会话令牌不可用（" + ts + "）⇒ 已隔离为 " + (string.IsNullOrEmpty(q) ? "(隔离失败)" : q) + "；保留账号本地档，需重新登录云端（重新登录会覆盖旧密文）");
                }
                CloudReloginRequired++;
                RaiseChanged();
                return;
            }
            if (!SocialCloudRuntime.RestoreSessionFromVault(snap.token, snap.pid, string.IsNullOrEmpty(snap.name) ? name : snap.name, snap.expiresAt))
            {
                LastBootRestore = "runtime-restore-failed";
                CloudSessionState = "retry_wait"; CloudSessionReason = "runtime_restore_failed"; NextCloudRecoveryAtMs = MsNow() + RecoveryDelayMs(0);
                _refreshInFlight = false;
                Debug.LogWarning(LogPrefix + "boot: 保管箱会话恢复进运行时失败 ⇒ 稍后按退避重试");
                return;
            }
            LastBootRestore = "restored-wait-refresh";
            CloudSessionState = "restoring"; CloudSessionReason = ""; CloudRecoveryAttempts = 0; NextCloudRecoveryAtMs = 0;
            // 恢复的账号名若为空，以身份文件记账名为准补全（用于红字/探针）；随后 Refresh 成功后以服务端规范名为准。
            try { SettingsWindow.AccountState.SetCloudOnline(string.IsNullOrEmpty(snap.name) ? name : snap.name, pid); } catch { }
            Debug.Log(LogPrefix + "boot: 已从 DPAPI 快照恢复账号 " + pid + " 内存会话 ⇒ 立即 account.refresh 校验/轮换令牌");
            _refreshInFlight = true;
            string prevName = name;
            try
            {
                SocialCloudRuntime.Refresh(delegate(SocialCloudResult r) { OnRefreshOutcome(pid, prevName, r, "boot"); });
            }
            catch (Exception e)
            {
                _refreshInFlight = false;
                LastBootRestore = "refresh-dispatch-exception:" + e.GetType().Name;
                CloudSessionState = "retry_wait"; CloudSessionReason = "refresh_dispatch_exception"; NextCloudRecoveryAtMs = MsNow() + RecoveryDelayMs(0);
                Debug.LogWarning(LogPrefix + "boot refresh dispatch failed " + e.GetType().Name);
            }
        }

        static bool IsTransientRefreshFailure(SocialCloudResult r)
        {
            if (r == null) return true;
            if (r.Success) return false;
            if (r.Mode == SocialCloudMode.DegradedOffline) return true;
            if (r.HttpStatus >= 500 || r.HttpStatus == 429 || r.HttpStatus == 408) return true;
            string c = (r.Code ?? "").Trim().ToLowerInvariant();
            switch (c)
            {
                case SocialCloudCodes.Network:
                case SocialCloudCodes.Timeout:
                case SocialCloudCodes.ServerError:
                case SocialCloudCodes.DegradedOffline:
                case SocialCloudCodes.InternalError:
                case SocialCloudCodes.Cancelled:
                case "storage_error":
                    return true;
            }
            return r.HttpStatus == 0 && c != SocialCloudCodes.Unauthorized && c != SocialCloudCodes.NotAuthenticated;
        }

        /// <summary>Refresh（boot / 恢复重试 / 切档回滚）统一收口：成功 → 轮换令牌进保管箱并标 online；瞬态 → retry_wait 退避；401/语义拒绝 → relogin_required 并清保管箱。</summary>
        static void OnRefreshOutcome(string pid, string fallbackName, SocialCloudResult r, string tag)
        {
            _refreshInFlight = false;
            _forceRefreshCheck = false;
            if (r != null && r.Success)
            {
                if (!string.Equals(r.Pid ?? "", pid, StringComparison.Ordinal) && !string.IsNullOrEmpty(r.Pid))
                {
                    // 回包身份与产品账号不一致：绝不把别的账号令牌写进保管箱。
                    Debug.LogWarning(LogPrefix + tag + ": account.refresh 回包 pid 与当前账号不一致 ⇒ 丢弃本次结果");
                    CloudSessionState = "relogin_required"; CloudSessionReason = "refresh_pid_mismatch";
                    try { SocialCloudTokenStore.Delete(); } catch { }
                    RaiseChanged();
                    return;
                }
                BootRestoreSuccesses++;
                LastBootRestore = "refreshed-online";
                CloudSessionState = "online"; CloudSessionReason = ""; CloudRecoveryAttempts = 0; NextCloudRecoveryAtMs = 0; CloudRecoverySuccesses++;
                string tk, tp, tn, te;
                if (SocialCloudRuntime.ExportSessionForVault(out tk, out tp, out tn, out te))
                {
                    bool saved = SocialCloudTokenStore.Save(tp, tk, tn, te);
                    string nm = string.IsNullOrEmpty(tn) ? fallbackName : tn;
                    try { SettingsWindow.AccountState.SetCloudOnline(nm, tp); } catch { }
                    if (!string.IsNullOrEmpty(tn)) BindProfileDisplayName(tn, fallbackName);
                    Debug.Log(LogPrefix + tag + ": account.refresh 成功，云会话在线；轮换令牌保存=" + saved);
                }
                // 🆕 会话469：刷新成功=新凭据已确认。推进代次并明确通知云存档层清除 auth_blocked / 重扫脏档续传（旧码只改会话状态，不清 _blockedTokenFp）。
                AdvanceCloudCredential(tag, pid);
                RaiseChanged();
                return;
            }
            string code = r != null ? (r.Code ?? "") : "null";
            int http = r != null ? r.HttpStatus : 0;
            if (IsTransientRefreshFailure(r))
            {
                int delay = RecoveryDelayMs(CloudRecoveryAttempts > 0 ? CloudRecoveryAttempts - 1 : 0);
                NextCloudRecoveryAtMs = MsNow() + delay;
                CloudSessionState = "retry_wait"; CloudSessionReason = code + "/" + http;
                LastBootRestore = "refresh-degraded-keep-token";
                Debug.LogWarning(LogPrefix + tag + ": account.refresh 未成功 code=" + code + " http=" + http + " ⇒ 网络/服务瞬态降级，保留令牌，" + delay + " ms 后退避重试（账号本地档可用）");
                RaiseChanged();
                return;
            }
            // 401/过期/账号不可用等语义失效：清本机令牌与运行时内存会话；产品身份与本地账号档仍保留（不自动降级游客），明确需重新登录。
            try { if (SocialCloudRuntime.Mode != SocialCloudMode.OfflineGuest) SocialCloudRuntime.Logout(); } catch (Exception) { }
            try { SocialCloudTokenStore.Delete(); } catch { }
            CloudSessionState = "relogin_required"; CloudSessionReason = code + "/" + http; NextCloudRecoveryAtMs = 0; CloudReloginRequired++;
            CloudSessionGeneration++;
            LastBootRestore = "refresh-failed:" + code + "/" + http;
            try { SettingsWindow.AccountState.ClearCloudOnline(); } catch { }
            Debug.LogWarning(LogPrefix + tag + ": account.refresh 未成功 code=" + code + " http=" + http + " ⇒ 登录已失效：令牌已清，保留账号本地档，需重新登录");
            RaiseChanged();
        }

        /// <summary>🆕 会话469：主线程泵（由 AccountCloudSave.Tick 每帧调，幂等轻量）。
        /// 处理：① 启动/运行中断网或 5xx 导致的 DegradedOffline → 退避 Refresh 重连；
        ///       ② 运行中 401（心跳/业务 op/存档请求）清掉内存会话但保管箱仍有旧令牌 → 先尝试用保管箱恢复+Refresh；仍 401 ⇒ relogin_required 并删令牌，不再循环。
        /// 有限状态机：relogin_required 且无令牌时零网络、不再重试；只有成功后由新登录重新武装。</summary>
        public static void TickCloudRecovery()
        {
            try
            {
                if (!RecoveryActive) return;
                if (!AccountIdentityStore.IsLoggedIn) { if (CloudSessionState != "none") { CloudSessionState = "none"; CloudSessionReason = ""; _refreshInFlight = false; } return; }
                if (_refreshInFlight) return;
                if (!SocialCloudRuntime.Enabled) return;
                var st = SocialCloudRuntime.Status;
                if (st == null) return;
                if (st.IsCloudOnline && !_forceRefreshCheck)
                {
                    if (CloudSessionState != "online") { CloudSessionState = "online"; CloudSessionReason = ""; CloudRecoveryAttempts = 0; NextCloudRecoveryAtMs = 0; RaiseChanged(); }
                    return;
                }
                string mode = st.Mode ?? "";
                if (mode == "connecting") return;
                long now = MsNow();
                if (now < NextCloudRecoveryAtMs) return;
                string pid = AccountIdentityStore.AccountPid;
                TokenLoadStatus ts = TokenLoadStatus.Missing;
                var snap = SocialCloudTokenStore.LoadDetailed(pid, out ts);
                if (snap == null)
                {
                    if (CloudSessionState != "relogin_required")
                    {
                        CloudSessionState = "relogin_required"; CloudSessionReason = "token_" + ts.ToString().ToLowerInvariant(); CloudReloginRequired++;
                        try { if (ts != TokenLoadStatus.Missing && ts != TokenLoadStatus.Unsupported) SocialCloudTokenStore.QuarantineCorrupt(); } catch { }
                        try { if (SocialCloudRuntime.Mode != SocialCloudMode.OfflineGuest) SocialCloudRuntime.Logout(); } catch (Exception) { }
                        try { SettingsWindow.AccountState.ClearCloudOnline(); } catch { }
                        Debug.LogWarning(LogPrefix + "recovery: 无可用会话令牌（" + ts + "）⇒ 需重新登录（不再自动重试）");
                        RaiseChanged();
                    }
                    return;
                }
                _forceRefreshCheck = false;
                CloudRecoveryAttempts++;
                _refreshInFlight = true;
                Debug.Log(LogPrefix + "recovery: 云会话" + (st.IsCloudOnline ? "被存档接口判 401，强制校验" : "不可用") + " mode=" + mode + "，第 " + CloudRecoveryAttempts + " 次尝试恢复（pid=" + pid + "）");
                try
                {
                    bool hasLiveRuntimeToken = st.HasSession;
                    if (!hasLiveRuntimeToken)
                    {
                        // 运行时会话已被 401 清掉：先用保管箱快照装回，再立即 Refresh 校验（若已过期会得到 401 并停止）。
                        if (!SocialCloudRuntime.RestoreSessionFromVault(snap.token, snap.pid, string.IsNullOrEmpty(snap.name) ? AccountIdentityStore.AccountName : snap.name, snap.expiresAt))
                        {
                            _refreshInFlight = false;
                            NextCloudRecoveryAtMs = now + RecoveryDelayMs(CloudRecoveryAttempts - 1);
                            CloudSessionState = "retry_wait"; CloudSessionReason = "runtime_restore_failed";
                            return;
                        }
                    }
                    string fb = string.IsNullOrEmpty(snap.name) ? AccountIdentityStore.AccountName : snap.name;
                    SocialCloudRuntime.Refresh(delegate(SocialCloudResult r) { OnRefreshOutcome(pid, fb, r, "recovery"); });
                }
                catch (Exception e)
                {
                    _refreshInFlight = false;
                    NextCloudRecoveryAtMs = now + RecoveryDelayMs(CloudRecoveryAttempts - 1);
                    CloudSessionState = "retry_wait"; CloudSessionReason = "dispatch:" + e.GetType().Name;
                    Debug.LogWarning(LogPrefix + "recovery dispatch failed " + e.GetType().Name);
                }
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "TickCloudRecovery threw " + e.GetType().Name); }
        }

        /// <summary>服务端已确认新凭据（Refresh 成功/同号热更新/新账号登录）：代次 +1，并通知云存档层清 auth_blocked、重扫脏档续传。</summary>
        static void AdvanceCloudCredential(string tag, string pid)
        {
            CloudSessionGeneration++;
            try { AccountCloudSave.OnSessionRecovered(tag, pid); }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "notify cloud save recovered threw " + e.GetType().Name); }
        }

        /// <summary>🆕 会话469：云存档层确认新凭据真正可用（成功上传 / 读对账已干净，无需再写）⇒ 清零 transport-401 连续恢复计数。
        /// ⚠️ 不在每次 GET 200 就清：若只有 POST 被 401，GET 成功会重置计数导致「读成功→写401→refresh→读成功→写401」无限刷新风暴。</summary>
        public static void NotifyCloudSaveHealthy()
        {
            if (CloudTransport401Streak == 0) return;
            Debug.Log(LogPrefix + "云存档接口已确认新会话可用（成功上传/对账干净）⇒ transport-401 连续恢复计数 " + CloudTransport401Streak + " → 0");
            CloudTransport401Streak = 0;
        }

        /// <summary>连续 transport-401 恢复已用尽：不再自动 Refresh，清令牌/运行时内存会话，明确转需重新登录（本地档保留、零死循环）。</summary>
        static void ExhaustTransportAuth(string code)
        {
            _forceRefreshCheck = false; _refreshInFlight = false; NextCloudRecoveryAtMs = 0;
            try { if (SocialCloudRuntime.Mode != SocialCloudMode.OfflineGuest) SocialCloudRuntime.Logout(); } catch (Exception) { }
            try { SocialCloudTokenStore.Delete(); } catch (Exception) { }
            CloudSessionState = "relogin_required"; CloudSessionReason = "transport_401_persistent"; CloudReloginRequired++;
            try { SettingsWindow.AccountState.ClearCloudOnline(); } catch (Exception) { }
            LogWarn_pub("云存档接口连续 401：已用 " + CloudTransport401Streak + "/" + MaxTransport401Recoveries + " 次恢复（Refresh 成功后新凭据仍被拒，code=" + (code ?? "") + "）⇒ 停止自动 refresh，清除失效令牌，需重新登录（本地档保留）");
            RaiseChanged();
        }
        static void LogWarn_pub(string msg) { try { Debug.LogWarning(LogPrefix + msg); } catch (Exception) { } }

        /// <summary>🆕 会话469：/__saved4 回 401 时由 AccountCloudSave 通知（同一令牌在云存档侧被拒，运行时可能还挂着旧在线态）。
        /// <paramref name="authGeneration"/> = 该请求发起时的 <see cref="CloudSessionGeneration"/>；-1 = 旧调用方/自检视为当前代。
        /// 规则：① 旧代次的迟到 401 直接忽略（不重复 refresh、不把新会话重新阻塞）；
        ///       ② 同一轮恢复已在途（_refreshInFlight/_forceRefreshCheck）时重复通知只去重，不叠加次数；
        ///       ③ 每次「确认健康」后最多为 transport-401 自动恢复 <see cref="MaxTransport401Recoveries"/> 次；新凭据仍被 401 ⇒ ExhaustTransportAuth → relogin_required（零自动重试）。
        /// 恢复成功由 <see cref="AdvanceCloudCredential"/> → AccountCloudSave.OnSessionRecovered 清 blocked 并续传。</summary>
        public static void OnCloudTransportUnauthorized(string tokenFingerprint, string code, int httpStatus, long authGeneration = -1)
        {
            LastCloudTransportAuthError = (code ?? "") + "/" + httpStatus;
            CloudTransport401Seen++;
            if (!RecoveryActive) return;
            if (!AccountIdentityStore.IsLoggedIn) return;
            long curGen = CloudSessionGeneration;
            if (authGeneration >= 0 && authGeneration != curGen)
            {
                Debug.Log(LogPrefix + "cloud transport 401 (" + (code ?? "") + ") 来自旧凭据代次 " + authGeneration + "（当前 " + curGen + "）⇒ 迟到响应忽略，不阻塞新会话、不重复恢复");
                return;
            }
            if (CloudSessionState == "relogin_required")
            {
                Debug.Log(LogPrefix + "cloud transport 401 (" + (code ?? "") + ") 已被判需重新登录（" + (CloudSessionReason ?? "") + "）⇒ 不再自动 refresh");
                return;
            }
            if (_refreshInFlight || _forceRefreshCheck)
            {
                Debug.Log(LogPrefix + "cloud transport 401 (" + (code ?? "") + ") 与本轮恢复重叠（刷新在途）⇒ 去重，不叠加恢复次数（streak=" + CloudTransport401Streak + "）");
                return;
            }
            if (CloudTransport401Streak >= MaxTransport401Recoveries)
            {
                ExhaustTransportAuth(code);
                return;
            }
            CloudTransport401Streak++; CloudTransport401Recoveries++;
            NextCloudRecoveryAtMs = 0;
            _forceRefreshCheck = true;
            if (CloudSessionState == "online" || CloudSessionState == "none" || CloudSessionState == "restoring") { CloudSessionState = "retry_wait"; CloudSessionReason = "transport_" + (code ?? "unauthorized"); }
            Debug.LogWarning(LogPrefix + "cloud transport 401 (" + (code ?? "") + ") ⇒ 安排一次会话恢复校验（第 " + CloudTransport401Streak + "/" + MaxTransport401Recoveries + " 次；不原地重放同一令牌）");
            TickCloudRecovery();
        }
        public static string LastCloudTransportAuthError = "";

        // ============================================================ 🆕 会话469 · 账号名绑定本机显示名

        /// <summary>纯函数：决定是否把账号名写入本机 ProfileData.PlayerName。
        /// 仅当本机名是空/默认占位名（玩家从未改名），或仍是账号上一次的名字（服务端改名跟随时）才写账号名；玩家自起的本地名不覆盖。
        /// 返回 null = 不改；否则为要写入的新名字。</summary>
        public static string DecideProfileNameBinding(string currentLocalName, string defaultPlaceholder, string accountName, string previousAccountName)
        {
            if (string.IsNullOrEmpty(accountName)) return null;
            string cur = currentLocalName ?? "";
            if (string.Equals(cur, accountName, StringComparison.Ordinal)) return null;
            bool untouched = cur.Length == 0 || (!string.IsNullOrEmpty(defaultPlaceholder) && string.Equals(cur, defaultPlaceholder, StringComparison.Ordinal));
            bool followedOldAccountName = !string.IsNullOrEmpty(previousAccountName) && string.Equals(cur, previousAccountName, StringComparison.Ordinal);
            if (!untouched && !followedOldAccountName) return null;
            return accountName;
        }

        /// <summary>把账号名绑定到本机显示名（真实 Player 经 ProfileData.PlayerName 公共 setter；自检可挂 ProfileNameReaderForTest/ProfileNameApplierForTest）。
        /// 令牌损坏/缺失路径同样在 TryRestoreCloudSessionOnBoot 最前面调用：本机若已持久化账号名（cur==accountName）⇒ 无需改写（不改写、不再写盘）；
        /// 若本机仍是默认占位/空 ⇒ 写入账号名并落盘。两种情况下绑定后 ProfileData.PlayerName（顶栏/档案/云 presence 的唯一读源）都等于账号名。</summary>
        public static void BindProfileDisplayName(string accountName, string previousAccountName)
        {
            try
            {
                if (string.IsNullOrEmpty(accountName)) return;
                var reader = ProfileNameReaderForTest;
                var testHook = ProfileNameApplierForTest;
                if (testHook != null)
                {
                    string curTest = reader != null ? (reader() ?? "") : ProfileData.PlayerName;
                    string pickTest = DecideProfileNameBinding(curTest, ProfileData.DefaultPlayerName, accountName, previousAccountName);
                    if (pickTest == null)
                    {
                        if (string.Equals(curTest, accountName, StringComparison.Ordinal))
                            Debug.Log(LogPrefix + "显示名已是账号名（本机已持久化，无需改写；顶栏/档案读同一 ProfileData.PlayerName）");
                        return;
                    }
                    testHook(curTest, pickTest);
                    LastProfileNameBound = pickTest;
                    return;
                }
                if (Application.isEditor && !SaveRoot.ProductProfilesForTest) return;   // Editor 自检宿主不碰真实档案静态态
                string cur = reader != null ? (reader() ?? "") : ProfileData.PlayerName;
                string pick = DecideProfileNameBinding(cur, ProfileData.DefaultPlayerName, accountName, previousAccountName);
                if (pick == null)
                {
                    if (string.Equals(cur, accountName, StringComparison.Ordinal))
                        Debug.Log(LogPrefix + "显示名已是账号名（本机已持久化，无需改写；顶栏/档案读同一 ProfileData.PlayerName）");
                    return;
                }
                ProfileData.PlayerName = pick;
                LastProfileNameBound = pick;
                Debug.Log(LogPrefix + "显示名绑定：本机玩家名 → 账号名（长度 " + pick.Length + "）");
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "显示名绑定失败 " + e.GetType().Name); }
        }

        // ============================================================ 🆕 会话469 · A→B 直换（不经游客中间态）

        public static bool HasPendingDirectSwitch { get { return _swPending; } }

        /// <summary>账号 A 在线时准备直接登录账号 B：把 A 的运行时令牌暂存内存 → 释放运行时在线态（仅云会话，不动产品身份/本地档/保管箱）。
        /// 返回 false = 当前没有可释放的在线注册会话（照常直接 Login）。失败时调用 RollbackDirectAccountSwitch 还原 A。</summary>
        public static bool BeginDirectAccountSwitch()
        {
            _swTok = _swPid = _swName = _swExp = ""; _swPending = false;
            try
            {
                if (!AccountIdentityStore.IsLoggedIn) return false;
                if (SocialCloudRuntime.Mode != SocialCloudMode.OnlineRegistered) return false;
                string tk, tp, tn, te;
                if (!SocialCloudRuntime.ExportSessionForVault(out tk, out tp, out tn, out te)) return false;
                if (!string.Equals(tp, AccountIdentityStore.AccountPid, StringComparison.Ordinal)) return false;
                _swTok = tk ?? ""; _swPid = tp ?? ""; _swName = tn ?? ""; _swExp = te ?? ""; _swPending = true;
                try { SocialCloudRuntime.Logout(); } catch (Exception) { }
                _refreshInFlight = false; CloudSessionState = "retry_wait"; CloudSessionReason = "switching_account"; NextCloudRecoveryAtMs = 0;
                Debug.Log(LogPrefix + "直接切号：已释放账号 " + _swPid + " 的运行时会话（产品身份/本地档/保管箱保持到新登录提交成功）");
                return true;
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "BeginDirectAccountSwitch threw " + e.GetType().Name); _swTok = _swPid = _swName = _swExp = ""; _swPending = false; return false; }
        }

        /// <summary>清掉直换暂存（新账号登录提交成功后调用）。</summary>
        public static void ClearDirectAccountSwitch() { _swTok = _swPid = _swName = _swExp = ""; _swPending = false; }

        /// <summary>新账号登录/预取失败：还原刚才释放的旧账号云会话（保管箱快照仍在 → RestoreSessionFromVault → Refresh 轮换并回写保管箱）。
        /// 回调参数 = 旧会话是否恢复在线；没有暂存时立即回调 false。</summary>
        public static void RollbackDirectAccountSwitch(Action<bool> done = null)
        {
            string tk = _swTok, tp = _swPid, tn = _swName, te = _swExp;
            bool pending = _swPending && !string.IsNullOrEmpty(tk);
            _swTok = _swPid = _swName = _swExp = ""; _swPending = false;
            if (!pending) { try { if (done != null) done(false); } catch { } return; }
            try
            {
                try { SocialCloudRuntime.Logout(); } catch (Exception) { }
                if (!RecoveryActive) { try { if (done != null) done(false); } catch { } return; }
                if (!SocialCloudRuntime.RestoreSessionFromVault(tk, tp, tn, te))
                {
                    CloudSessionState = "retry_wait"; CloudSessionReason = "rollback_restore_failed"; NextCloudRecoveryAtMs = MsNow() + RecoveryDelayMs(0);
                    try { if (done != null) done(false); } catch { }
                    return;
                }
                CloudSessionState = "restoring"; _refreshInFlight = true;
                Debug.Log(LogPrefix + "直接切号失败 ⇒ 还原旧账号 " + tp + " 的运行时会话并 Refresh 校验");
                SocialCloudRuntime.Refresh(delegate(SocialCloudResult r)
                {
                    OnRefreshOutcome(tp, tn, r, "switch-rollback");
                    bool ok = r != null && r.Success;
                    try { if (done != null) done(ok); } catch { }
                });
            }
            catch (Exception e)
            {
                _refreshInFlight = false;
                Debug.LogWarning(LogPrefix + "RollbackDirectAccountSwitch threw " + e.GetType().Name);
                try { if (done != null) done(false); } catch { }
            }
        }

        /// <summary>自检：清内存计数与事件订阅（不删盘）。</summary>
        public static void ResetForTest()
        {
            BeforeProfileCommit = null; AfterProfileCommitted = null; Changed = null;
            LastAction = ""; LastError = ""; LastBootRestore = "";
            LoginCommitted = 0; LogoutCommitted = 0; BootRestoreAttempts = 0; BootRestoreSuccesses = 0;
            CloudSessionState = "none"; CloudSessionReason = ""; CloudRecoveryAttempts = 0; CloudRecoverySuccesses = 0; CloudReloginRequired = 0;
            CloudSessionGeneration = 0; CloudTransport401Seen = 0; CloudTransport401Recoveries = 0; CloudTransport401Streak = 0;
            NextCloudRecoveryAtMs = 0; _refreshInFlight = false; _forceRefreshCheck = false; NowMsForTest = null; RecoveryEnabledForTest = false; ProfileNameApplierForTest = null; ProfileNameReaderForTest = null; LastProfileNameBound = "";
            LastCloudTransportAuthError = "";
            ClearDirectAccountSwitch();
            SocialCloudTokenStore.ClearForTest();
            AccountIdentityStore.ResetCacheForTest();
        }
    }
}
