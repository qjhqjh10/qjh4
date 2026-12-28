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

            // 同 pid 再登录：只刷新令牌/显示态，不切档不重启（原版离线 PC 同 pid 热更新）。
            if (wasLoggedIn && string.Equals(pid, AccountIdentityStore.AccountPid, StringComparison.Ordinal))
            {
                if (!SaveVaultFromRuntime(pid, nm)) { error = "无法安全保存登录状态（DPAPI），已保持原在线会话"; LastError = error; return AccountLoginOutcome.Failed; }
                SettingsWindow.AccountState.SetCloudOnline(nm, pid);
                LastError = ""; LoginCommitted++;
                Debug.Log(LogPrefix + "同账号 " + pid + " 再登录：令牌已轮换保存，不搬档不重启");
                RaiseChanged();
                return AccountLoginOutcome.HotUpdated;
            }

            // 不同身份（含 Guest→A）：先把新账号会话令牌加密落盘；失败则账号不切换，清掉本次内存登录态回原态。
            if (!SaveVaultFromRuntime(pid, nm))
            {
                error = "无法安全保存登录状态（DPAPI），账号未切换";
                LastError = error;
                try { SocialCloudRuntime.Logout(); } catch { }
                Debug.LogWarning(LogPrefix + "登录后 DPAPI 保存失败 ⇒ 回滚本次云会话，身份仍 " + prevKey);
                return AccountLoginOutcome.Failed;
            }

            string veto = CallCommitGate(prevKey, targetKey);
            if (!string.IsNullOrEmpty(veto))
            {
                error = veto;
                LastError = error;
                SocialCloudTokenStore.Delete();
                try { SocialCloudRuntime.Logout(); } catch { }
                return AccountLoginOutcome.Failed;
            }

            if (!AccountIdentityStore.SwitchToAccount(pid, nm))
            {
                error = "写入账号身份失败，账号未切换";
                LastError = error;
                SocialCloudTokenStore.Delete();
                try { SocialCloudRuntime.Logout(); } catch { }
                return AccountLoginOutcome.Failed;
            }

            SettingsWindow.AccountState.SetCloudOnline(nm, pid);
            LoginCommitted++; LastError = "";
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
                return;
            }
            string pid = AccountIdentityStore.AccountPid;
            string name = AccountIdentityStore.AccountName;
            BootRestoreAttempts++;
            LastAction = "boot-restore";
            SocialCloudTokenSnapshot snap = null;
            if (!string.IsNullOrEmpty(pid)) snap = SocialCloudTokenStore.Load(pid);
            if (snap == null)
            {
                LastBootRestore = "no-token-or-decrypt-failed";
                Debug.Log(LogPrefix + "boot: 产品身份 acct-" + pid + " 已加载本地档，但无可恢复的会话令牌 ⇒ 云社交暂不可用，需重新登录（本地档不丢）");
                return;
            }
            if (!SocialCloudRuntime.RestoreSessionFromVault(snap.token, snap.pid, string.IsNullOrEmpty(snap.name) ? name : snap.name, snap.expiresAt))
            {
                LastBootRestore = "runtime-restore-failed";
                return;
            }
            LastBootRestore = "restored-wait-refresh";
            // 恢复的账号名若为空，以身份文件记账名为准补全（用于红字/探针）；随后 Refresh 成功后以服务端规范名为准。
            try { SettingsWindow.AccountState.SetCloudOnline(string.IsNullOrEmpty(snap.name) ? name : snap.name, pid); } catch { }
            Debug.Log(LogPrefix + "boot: 已从 DPAPI 快照恢复账号 " + pid + " 内存会话 ⇒ 立即 account.refresh 校验/轮换令牌");
            try
            {
                SocialCloudRuntime.Refresh(delegate(SocialCloudResult r)
                {
                    if (r != null && r.Success)
                    {
                        BootRestoreSuccesses++; LastBootRestore = "refreshed-online";
                        string tk, tp, tn, te;
                        if (SocialCloudRuntime.ExportSessionForVault(out tk, out tp, out tn, out te))
                        {
                            bool saved = SocialCloudTokenStore.Save(tp, tk, tn, te);
                            try { SettingsWindow.AccountState.SetCloudOnline(string.IsNullOrEmpty(tn) ? name : tn, tp); } catch { }
                            Debug.Log(LogPrefix + "boot: account.refresh 成功，云会话在线；轮换令牌保存=" + saved);
                            RaiseChanged();
                        }
                    }
                    else
                    {
                        string code = r != null ? (r.Code ?? "") : "null";
                        int http = r != null ? r.HttpStatus : 0;
                        bool degraded = r != null && r.Mode == SocialCloudMode.DegradedOffline;
                        LastBootRestore = degraded ? "refresh-degraded-keep-token" : ("refresh-failed:" + code + "/" + http);
                        if (!degraded)
                        {
                            // 401/过期/语义失效：清本机令牌；产品身份与本地账号档仍保留（不自动降级游客）。
                            try { SocialCloudTokenStore.Delete(); } catch { }
                        }
                        Debug.LogWarning(LogPrefix + "boot: account.refresh 未成功 code=" + code + " http=" + http + (degraded ? " ⇒ 网络降级，保留令牌稍后重试语义；账号本地档可用" : " ⇒ 令牌已清，保留账号本地档，云社交需重新登录"));
                        RaiseChanged();
                    }
                });
            }
            catch (Exception e) { LastBootRestore = "refresh-dispatch-exception:" + e.GetType().Name; Debug.LogWarning(LogPrefix + "boot refresh dispatch failed " + e.GetType().Name); }
        }

        /// <summary>自检：清内存计数与事件订阅（不删盘）。</summary>
        public static void ResetForTest()
        {
            BeforeProfileCommit = null; AfterProfileCommitted = null; Changed = null;
            LastAction = ""; LastError = ""; LastBootRestore = "";
            LoginCommitted = 0; LogoutCommitted = 0; BootRestoreAttempts = 0; BootRestoreSuccesses = 0;
            SocialCloudTokenStore.ClearForTest();
            AccountIdentityStore.ResetCacheForTest();
        }
    }
}
