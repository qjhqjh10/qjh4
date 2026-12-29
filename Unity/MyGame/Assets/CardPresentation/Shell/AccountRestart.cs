// AccountRestart.cs — 会话462 · 切身份后的受控重启（拉起同 exe 新实例 + 退出旧实例；失败保留「手动重开」兜底）
//
// 为什么重启：D4 的各存档存储都是按进程启动时的 SaveRoot.Path 读写且在静态字段缓存了数据；运行中改根会串档（见交付文档 §四）。
// 原版离线 PC 不同 pid 登录也是「搬完档 + CloudSaveProbe.RestartNow() 伪重启」。D4 没有对应 RestartSession，只能在 OS 层重开。
//
// 🔶 自己设计（生命周期/测试基建，非原版）：拉起第二进程在本机是否被允许（单实例锁等）**尚未真机验证**。
//   · 新实例若存活超过观察窗 ⇒ 旧实例 Application.Quit（身份已落盘，新进程启动时选新档）。
//   · 拉起失败/新实例秒退 ⇒ 仍退出旧实例，由玩家**手动重新打开游戏**落到已提交的新身份（产品提示见 LastOutcome）；
//     ⛔ 不回滚已提交身份，避免「旧进程仍在写旧档、磁盘身份已是新档」两边不一致。
//   · Editor 宿主绝不拉起/退出（返回 false）；自检可设 DisabledForTests 只看提交结果。
using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace CardPresentation
{
    public static class AccountRestart
    {
        /// <summary>仅自检：禁止真正起进程/退出 Player（身份仍写盘到隔离根）。</summary>
        public static bool DisabledForTests;

        /// <summary>最近一次尝试的可读结果（只含进程 id/异常类型，不含命令行/令牌）。探针可读。</summary>
        public static string LastOutcome = "";
        public static int SpawnAttempts;
        public static int SpawnSuccesses;
        public static int SpawnFailures;

        /// <summary>真实 Player 才自动重启；Editor 宿主只提交身份不重启。</summary>
        public static bool IsInteractivePlayer
        {
            get
            {
                if (DisabledForTests) return false;
                try { return !Application.isEditor; } catch { return false; }
            }
        }

        static string Quote(string a)
        {
            if (a == null) return "\"\"";
            return "\"" + a.Replace("\"", "\\\"") + "\"";
        }

        /// <summary>尝试用同一 exe、同一参数、继承当前环境（含测试隔离根）拉起新实例。只观察存活，不向新进程传任何秘密。</summary>
        public static bool TryRelaunch(out string reason)
        {
            reason = "";
            if (!IsInteractivePlayer) { reason = "not-interactive-player(editor or disabled-for-test)"; LastOutcome = reason; return false; }
            SpawnAttempts++;
            try
            {
                string exe = null;
                try { using (Process self = Process.GetCurrentProcess()) { exe = self.MainModule != null ? self.MainModule.FileName : null; } } catch { exe = null; }
                if (string.IsNullOrEmpty(exe)) { reason = "exe-path-unavailable"; SpawnFailures++; LastOutcome = reason; return false; }

                string[] argv = Environment.GetCommandLineArgs();
                var sb = new StringBuilder();
                for (int i = 1; i < argv.Length; i++) { if (sb.Length > 0) sb.Append(' '); sb.Append(Quote(argv[i])); }
                var psi = new ProcessStartInfo
                {
                    FileName = exe, Arguments = sb.ToString(), UseShellExecute = false,
                    WorkingDirectory = Environment.CurrentDirectory
                };
                // 🆕 会话469 r3（仅诊断桥 · 最小接线）：**真正 spawn 之前**先让旧进程关闭 WfD4Agent 的 8770 监听/已接受连接。
                //   不改重启流程/身份/存档：只多这一句（Agent 未启用/Editor/未监听时为空操作）。为什么必须在这里：Windows Winsock 句柄默认可继承，
                //   父还开着监听时 Process.Start 起的子进程会继承该 socket；父退出后 netstat 仍见 LISTENING 属已退父 PID（P_acct2_a.log），
                //   子进程自己 bind 永远冲突。先关后 spawn ⇒ 子进程无幽灵句柄可继承，可直接 bind；60 s 后台重试仍保留兜底。
                try { WfReplicaAgent.StopForHandoff(); } catch (Exception) { }
                Process np = Process.Start(psi);
                if (np == null) { reason = "process-start-returned-null"; SpawnFailures++; LastOutcome = reason; return false; }
                bool exitedEarly = false;
                try { exitedEarly = np.WaitForExit(1200) && np.HasExited; } catch { exitedEarly = false; }
                if (exitedEarly)
                {
                    string ec = "";
                    try { ec = np.ExitCode.ToString(); } catch { ec = "?"; }
                    reason = "new-instance-exited-early(code=" + ec + ")";
                    SpawnFailures++; LastOutcome = reason;
                    Debug.LogWarning("[AccountRestart] " + reason + " ⇒ 旧实例将退出，请玩家手动重新打开游戏（新身份已落盘）");
                    return false;
                }
                reason = "spawned pid=" + np.Id;
                SpawnSuccesses++; LastOutcome = reason;
                Debug.Log("[AccountRestart] 已拉起新实例 " + reason + " ⇒ 退出旧实例");
                return true;
            }
            catch (Exception e)
            {
                reason = "spawn-exception:" + e.GetType().Name;
                SpawnFailures++; LastOutcome = reason;
                Debug.LogWarning("[AccountRestart] 拉起新实例失败：" + e.GetType().Name + " ⇒ 旧实例将退出，请玩家手动重新打开游戏（新身份已落盘）");
                return false;
            }
        }

        /// <summary>退出旧实例（仅真实 Player；Editor 无操作）。</summary>
        public static void QuitOldInstance()
        {
            if (!IsInteractivePlayer) return;
            try { Debug.Log("[AccountRestart] Application.Quit()（旧实例退出，新身份由下次启动载入）"); } catch { }
            try { Application.Quit(); } catch { }
        }
    }
}
