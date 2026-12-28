// AccountGuestP0_Assert.cs — 会话462 · 账号/离线游客 P0 纯逻辑自检（不跑游戏、不发网络、不碰真实存档根）
//
// 入口（Editor 批处理 -executeMethod）：CardPresentation.AccountGuestP0_Assert.Run
//   · 全部在系统临时目录的随机子目录里做，结束 finally 清理；不改 PlayerPrefs/注册表、不调 DPAPI 写盘。
//   · 只断言纯逻辑：默认云端点解析（用 dummy 基址，不读真实生产值）、identity 读写、旧单档→profiles/guest 复制迁移、
//     guest/acct 两档根隔离、无效 pid 拒绝、提示短句与门控真值表、令牌内存夹具。
//   · 真机 Player 行为（受控重启/DPAPI/UI 点击）不在此文件范围，见交付文档 §五待真机核。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    public static class AccountGuestP0_Assert
    {
        static int _pass, _fail;

        static void Check(bool ok, string name, string detail = "")
        {
            if (ok) { _pass++; Debug.Log("[AccountGuestP0] PASS " + name); }
            else { _fail++; Debug.LogError("[AccountGuestP0] FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
        }

        static string Join(params string[] parts) { return string.Join("/", parts); }

        public static void Run()
        {
            _pass = 0; _fail = 0;
            string tmp = Path.Combine(Path.GetTempPath(), "wf_accountguest_p0_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string oldRootOverride = AccountIdentityStore.RootOverrideForTest;
            bool oldForce = SaveRoot.ProductProfilesForTest;
            try
            {
                Directory.CreateDirectory(tmp);

                // ---- A. 默认云端点（显式关/覆盖/默认开；dummy 基址绝不打真云）----
                var env = new Dictionary<string, string>();
                var cOn = SocialCloudConfig.ParseCore(delegate(string k) { string v; return env.TryGetValue(k, out v) ? v : null; }, true, "https://unit.invalid/t/dummy-token");
                Check(cOn.Enabled && cOn.BaseUrl == "https://unit.invalid/t/dummy-token", "默认开：未设 env 用内置基址（dummy）", "enabled=" + cOn.Enabled + " err=" + cOn.ConfigError);
                env[SocialCloudConfig.EnvEnabled] = "0";
                var cOff = SocialCloudConfig.ParseCore(delegate(string k) { string v; return env.TryGetValue(k, out v) ? v : null; }, true, "https://unit.invalid/t/dummy-token");
                Check(!cOff.Enabled && !cOff.FlagOn, "显式 0 = 关（回退开关）");
                env.Clear(); env[SocialCloudConfig.EnvUrl] = "http://127.0.0.1:8799/t/dummy-token";
                var cLoop = SocialCloudConfig.ParseCore(delegate(string k) { string v; return env.TryGetValue(k, out v) ? v : null; }, true, "https://unit.invalid/t/dummy-token");
                Check(cLoop.Enabled && cLoop.BaseUrl == "http://127.0.0.1:8799/t/dummy-token", "env 回环 URL 覆盖内置基址");
                var cLegacy = SocialCloudConfig.Parse(delegate(string k) { return null; });
                Check(!cLegacy.Enabled, "Parse(Func) 旧语义仍默认关（Editor 单测不意外连生产）");

                // ---- B. 身份 / 根 / 旧单档迁移（全在 tmp）----
                AccountIdentityStore.RootOverrideForTest = tmp;
                SaveRoot.ProductProfilesForTest = true;
                SaveRoot.ResetProfileBindingForTest();
                AccountIdentityStore.ResetCacheForTest();
                File.WriteAllText(Path.Combine(tmp, "WarpforgeDecks.json"), "{\"legacy\":true}", new UTF8Encoding(false));
                Directory.CreateDirectory(Path.Combine(tmp, "WarpforgeSave"));
                File.WriteAllText(Path.Combine(tmp, "WarpforgeSave", "_ours_LocalPlayerId.json"), "{\"_v\":1,\"localPlayerId\":\"LOCAL-LEGACY000001\"}", new UTF8Encoding(false));

                string p0 = SaveRoot.Path;
                string expectGuest = Path.Combine(tmp, "profiles", "guest");
                Check(string.Equals(Path.GetFullPath(p0), Path.GetFullPath(expectGuest), StringComparison.OrdinalIgnoreCase), "首次启动无身份 = 默认游客档 profiles/guest", p0);
                Check(!AccountIdentityStore.IsLoggedIn && AccountIdentityStore.ActiveKey == "guest", "新身份 = guest / 未登录");
                Check(File.Exists(Path.Combine(tmp, "WarpforgeDecks.json")), "迁移后旧根原文件保留作备份");
                Check(File.Exists(Path.Combine(expectGuest, "WarpforgeDecks.json")) && File.Exists(Path.Combine(expectGuest, "WarpforgeSave", "_ours_LocalPlayerId.json")), "旧单档已复制进 profiles/guest（文件+目录）");
                Check(AccountGuestPolicy.Active && !AccountGuestPolicy.SocialVisible && !AccountGuestPolicy.ChatAllowed, "游客：Social/Chat 门控关");
                Check(AccountGuestPolicy.ConnectionHint == "未连接服务器", "游客常驻短句 = 未连接服务器", AccountGuestPolicy.ConnectionHint);
                Check(string.Equals(p0, SaveRoot.Path, StringComparison.OrdinalIgnoreCase), "本进程根只绑定一次（重复取 Path 不变）");

                string pid = "OFFLINE1234567890";
                Check(!AccountIdentityStore.ValidPid("OFFLINE123456789A") && !AccountIdentityStore.ValidPid("acct-x") && AccountIdentityStore.ValidPid(pid), "pid 仅接受 OFFLINE+10 位十进制");
                Check(AccountIdentityStore.WriteForTest(tmp, true, pid, "测试账号"), "写入账号身份夹具");
                AccountIdentityStore.ResetCacheForTest();
                SaveRoot.ResetProfileBindingForTest();
                string p1 = SaveRoot.Path;
                string expectAcct = Path.Combine(tmp, "profiles", "acct-" + pid);
                Check(string.Equals(Path.GetFullPath(p1), Path.GetFullPath(expectAcct), StringComparison.OrdinalIgnoreCase), "新进程账号态选 profiles/acct-<pid>", p1);
                Check(AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pid && AccountIdentityStore.AccountName == "测试账号", "身份读回 pid/账号名");
                Check(AccountGuestPolicy.SocialVisible && AccountGuestPolicy.ChatAllowed && AccountGuestPolicy.ChatAlwaysVisibleForAccount, "账号态：Social/Chat 放行、聊天常驻条件成立");
                Check(AccountGuestPolicy.ConnectionHint == "已连接服务器", "账号常驻短句 = 已连接服务器", AccountGuestPolicy.ConnectionHint);

                // 两档互不可见：各写一份同名文件不同内容，交叉读。
                File.WriteAllText(Path.Combine(p1, "WarpforgeDecks.json"), "ACCOUNT_ONLY", new UTF8Encoding(false));
                Check(File.ReadAllText(Path.Combine(expectGuest, "WarpforgeDecks.json")) == "{\"legacy\":true}", "账号档写入不覆盖游客档旧文件");
                Check(!File.Exists(Path.Combine(p1, "WarpforgeSave", "_ours_LocalPlayerId.json")), "新账号目录不继承游客内部存档（未做任何种子/复制）");

                Check(AccountIdentityStore.SwitchToGuest(), "账号 → guest 切换写盘");
                AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
                Check(!AccountIdentityStore.IsLoggedIn && string.Equals(Path.GetFullPath(SaveRoot.Path), Path.GetFullPath(expectGuest), StringComparison.OrdinalIgnoreCase), "登出后新进程根回到 profiles/guest");
                Check(File.Exists(Path.Combine(expectAcct, "WarpforgeDecks.json")), "登出后账号档保留在原 profiles/acct-<pid> 目录");
                Check(!AccountIdentityStore.SwitchToAccount("bad-pid", "x"), "非法 pid 不得切账号");

                // ---- C. 令牌内存夹具（不调 crypt32/不写真实盘）----
                SocialCloudTokenStore.SaveForTest(new SocialCloudTokenSnapshot { pid = pid, token = "unit-token", name = "测试账号", expiresAt = "" });
                Check(SocialCloudTokenStore.LoadForTest(pid) != null && SocialCloudTokenStore.LoadForTest(pid).token == "unit-token", "令牌夹具：同 pid 可读");
                Check(SocialCloudTokenStore.LoadForTest("OFFLINE0000000000") == null, "令牌夹具：异 pid 拒绝");
                SocialCloudTokenStore.ClearForTest();
            }
            catch (Exception e)
            {
                _fail++;
                Debug.LogError("[AccountGuestP0] EXCEPTION " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            finally
            {
                SaveRoot.ProductProfilesForTest = oldForce;
                AccountIdentityStore.RootOverrideForTest = oldRootOverride;
                SaveRoot.ResetProfileBindingForTest();
                AccountIdentityStore.ResetCacheForTest();
                SocialCloudTokenStore.ClearForTest();
                try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
            }
            Debug.Log("[AccountGuestP0] 结果：通过 " + _pass + " / 失败 " + _fail);
        }
    }
}
