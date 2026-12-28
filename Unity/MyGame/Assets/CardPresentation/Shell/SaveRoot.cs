// SaveRoot.cs — **存档根目录的唯一解析口**（🆕 2026-11-03 · `B128`「存档独立化」）
//
// 为什么有这个文件：
//   · 原来 14 处存档各自算 `Application.persistentDataPath/<子目录>`（= `%USERPROFILE%\AppData\LocalLow\<公司>\<产品>\`），
//     **离开这台开发机就找不到自己的档**（换电脑 / 打包给别人跑 = 从零开始，而且没人说得清档在哪）。
//   · 用户 2026-11-03 定：存档根 = **`C:\warpforgesave`**（全小写）⇒ 游戏搬到别的电脑也能直接玩。
//   · 这是**独立的新游戏、与原版彻底分开** ⇒ 成就 / 等级 / 卡牌进度**全部从零开始**，
//     ⛔ **不迁移** `%LocalLow%` 那份旧数据（那份**永不删除**，本文件只做「以后写哪儿」）。
//
// 解析顺序（`Path`）：
//   ① `Override`（**只给自检** —— 注入了就用它，不碰玩家真档）；
//   ② `C:\warpforgesave`（能建目录、且能写一个探针文件再删掉）；
//   ③ 回落 `%USERPROFILE%\warpforgesave` —— 🔴 **回落时 `Debug.LogError` 大声报「C 盘不可写，已回落到 X」**（⛔ 不许静默失败）。
//
// 用法：
//   · 各存档类**只**用 `SaveRoot.Path` 拼根目录（⛔ 别再直接写 `Application.persistentDataPath`）；
//   · 启动时（`ShellRuntime.Awake`）调一次 `SaveRoot.Ensure()` —— 建目录 + 探针验可写 + 把**实际解析到的路径**打进日志（每进程只打一次）。
//
// 🔶 自己设计（非原版）：**存档根本身**。原版存档在服务端（`PlayerDataManager` / PlayFab），
//    服务器已关服 ⇒ 「档放哪」这条判据**在原版里根本不存在、本地永远拿不到**，必须我们定。
//    用户 2026-11-03 裁定：`C:\warpforgesave`（全小写）。
using System;
using System.IO;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>存档根目录的**唯一**解析口。见文件头。</summary>
    public static class SaveRoot
    {
        /// <summary>首选存档根（用户 2026-11-03 定：**全小写**）。</summary>
        public const string PrimaryRoot = @"C:\warpforgesave";

        /// <summary>回落目录名（拼在 `%USERPROFILE%` 下）。</summary>
        public const string FallbackDirName = "warpforgesave";

        /// <summary>可写探针文件名（建完立刻删，不留在盘上）。</summary>
        const string ProbeName = ".wf_saveroot_probe";

        /// <summary>自检注入口：`null` / 空 = 走真实解析（①→②→③）。⚠️ 自检用完必须还原成 `null`。</summary>
        public static string Override;

        static string _resolved;          // 解析结果（`null` = 还没解析过）
        static bool _logged;              // 「实际路径」只打一次
        static bool _fallbackSaid;        // 「C 盘不可写」只报一次（⛔ 不刷屏）
        static bool _allFailedSaid;       // 「首选与回落都写不进去」只报一次

        /// <summary>最近一次探针失败的原因（成功时 `null`）。日志之外还能被自检读。</summary>
        public static string LastError { get; private set; }

        /// <summary>存档根目录。解析顺序 = ⓪ 显式隔离根（env `WF_REPLICA_SAVE_ROOT`，会话447）① `Override` ② `C:\warpforgesave` ③ `%USERPROFILE%\warpforgesave`。
        /// <para>⚠️ 全都写不进去时**仍返回首选路径**（`C:\warpforgesave`）—— 让各存档类自己的写盘失败链去大声报错，
        /// ⛔ 不在这里返回 null 把 NRE 甩给 14 个消费方。</para></summary>
        public static string Path
        {
            get
            {
                // 🆕 会话462：产品身份两档（guest / acct-<pid>）。只在**真实 Player**（非 Editor；或自检显式 ForceProfilesForTest）启用：
                //   本进程第一次要路径时按 <BaseRoot>/WarpforgeAccount/identity.json 选定 <BaseRoot>/profiles/<activeKey>，
                //   之后整个进程不再改根（切身份由 AccountSessionController 写身份 + 受控重启，新进程重新选根）。
                //   Editor 自检宿主（Application.isEditor）默认仍走旧语义，既有断言不受影响；新断言用 ForceProfilesForTest + RootOverrideForTest 临时根验证。
                if (ProfileModeActive)
                {
                    // 本进程只绑一次根（之后不再读 identity/不再改路径）；切身份必须重启新进程重新绑定。
                    if (_profileRootBound != null) return _profileRootBound;
                    _profileRootBound = AccountIdentityStore.EnsureBoot(BaseRoot);
                    return _profileRootBound;
                }
                return BaseRoot;
            }
        }

        /// <summary>🆕 会话462：本进程是否处于「产品两档根」模式（真实 Player 恒真；Editor 自检仅显式 Force）。SaveCenter 等需要据此决定是否走 profiles 根，⛔ 不要在别处重复 !Application.isEditor 判断。</summary>
        public static bool ProfileModeActive
        {
            get
            {
                try { return ProductProfilesForTest || !Application.isEditor; }
                catch { return ProductProfilesForTest; }
            }
        }

        static string _profileRootBound;   // 🆕 会话462：本进程绑定的 profiles/<key> 根（null = 尚未绑 / Editor 非产品模式）
        /// <summary>🆕 会话462 自检专用：清掉本进程根绑定（仅 Editor 临时根测试；真实 Player 绝不调用）。</summary>
        public static void ResetProfileBindingForTest() { _profileRootBound = null; }

        /// <summary>🆕 会话462 · 自检专用：强制启用产品两档根解析（Editor 宿主里配合 AccountIdentityStore.RootOverrideForTest/WF_REPLICA_SAVE_ROOT 临时根）。用完还原 false。</summary>
        public static bool ProductProfilesForTest;

        /// <summary>🆕 会话462 · 存档基根（未套 profiles/&lt;key&gt;）。解析顺序与会话447 前逐字相同：隔离根 → Override → C:\warpforgesave → 用户目录回落。</summary>
        public static string BaseRoot
        {
            get
            {
                // 🆕 会话462：自检临时基根优先（只给 Editor 断言；真实 Player/RootOverride=null 时逐字走下面原解析）。
                if (!string.IsNullOrEmpty(AccountIdentityStore.RootOverrideForTest)) return AccountIdentityStore.RootOverrideForTest;
                if (!string.IsNullOrEmpty(IsolationRoot)) return IsolationRoot;
                if (!string.IsNullOrEmpty(Override)) return Override;
                if (_resolved == null) Resolve();
                return _resolved ?? PrimaryRoot;
            }
        }

        /// <summary>🔴 **启动时调一次**：解析根目录 → 建目录（不存在就建）→ 写探针再删掉验可写 → 把**实际路径**打进日志。
        /// <para>幂等：重复调用只会再验一次可写（目录已在就只写一个探针），日志每进程只打一次。</para>
        /// <para>返回 `false` = 首选与回落**都不可写**（已 `LogError`）。</para></summary>
        public static bool Ensure()
        {
            // 会话462：root 统一取 Path（生产 Player 会在此第一次选身份根并建 profiles/<key>；隔离/Override 仍是 BaseRoot 的输入）。
            string root = Path;

            if (string.IsNullOrEmpty(root))
            {
                // 走到这里 = Resolve 的最后一档也失败了（Resolve 内部已报过错）。
                return false;
            }

            if (!TryPrepare(root))
            {
                Debug.LogError("[SaveRoot] 存档根「" + root + "」**不可写**（" + (LastError ?? "未知原因")
                             + "）⇒ 本进程的存档会写失败（各存档类会各自报错）。");
                return false;
            }

            LogOnce(root);
            return true;
        }

        // ──────────────────────────────────────────────────────────────

        /// <summary>真实解析（不碰 `Override`）：⓪ 显式隔离根（env，会话447）→ ② `C:\warpforgesave` → ③ `%USERPROFILE%\warpforgesave`。</summary>
        static void Resolve()
        {
            // 🆕 会话447：显式存档隔离（env `WF_REPLICA_SAVE_ROOT` 非空才启用；默认关）。
            //   建目录 + 探针验可写；🔴 写不进去也**不回落**真实根 —— `_resolved` 仍是隔离根，让写盘失败出声。
            if (!string.IsNullOrEmpty(IsolationRoot))
            {
                string iso = IsolationRoot;
                if (!TryPrepare(iso) && !_isoErrSaid)
                {
                    _isoErrSaid = true;
                    Debug.LogError("[SaveIsolation] 隔离根不可写「" + iso + "」：" + (LastError ?? "未知原因")
                                 + " ⇒ 本进程的文件型存档会写失败；⛔ 绝不回落到真实存档根 " + PrimaryRoot
                                 + "（env=" + ReplicaSaveIsolation.EnvVar + "）");
                }
                _resolved = iso;
                return;
            }

            if (TryPrepare(PrimaryRoot))
            {
                _resolved = PrimaryRoot;
                return;
            }

            string user = null;
            try { user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); }
            catch (Exception e) { LastError = e.GetType().Name + ": " + e.Message; }
            string fallback = string.IsNullOrEmpty(user) ? null : System.IO.Path.Combine(user, FallbackDirName);

            if (!_fallbackSaid)
            {
                _fallbackSaid = true;
                Debug.LogError("[SaveRoot] **C 盘不可写**：" + PrimaryRoot + " 建不出 / 写不进（" + (LastError ?? "未知原因")
                             + "）⇒ 已回落到 " + (fallback ?? "<拿不到 %USERPROFILE%>"));
            }

            if (fallback != null && TryPrepare(fallback))
            {
                _resolved = fallback;
                return;
            }

            if (!_allFailedSaid)
            {
                _allFailedSaid = true;
                Debug.LogError("[SaveRoot] 首选「" + PrimaryRoot + "」与回落「" + (fallback ?? "<null>")
                             + "」**都写不进去** ⇒ 存档无法落盘（后续每条写盘都会各自报错）。");
            }
        }

        /// <summary>建目录 + 写一个探针文件再删掉（用来验「真的能写」，光 `Directory.Exists` 不算）。</summary>
        static bool TryPrepare(string dir)
        {
            if (string.IsNullOrEmpty(dir)) { LastError = "路径为空"; return false; }
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string probe = System.IO.Path.Combine(dir, ProbeName);
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                LastError = null;
                return true;
            }
            catch (Exception e)
            {
                LastError = e.GetType().Name + ": " + e.Message;
                return false;
            }
        }

        /// <summary>「存档根 = X」每进程只打一次（`Ensure()` 每次启动进游戏都要跑到，⛔ 不刷屏）。</summary>
        static void LogOnce(string dir)
        {
            if (_logged) return;
            _logged = true;
            string why = !string.IsNullOrEmpty(_isoRoot)
                       ? "隔离根 · env " + ReplicaSaveIsolation.EnvVar    // 会话447：env 未设时 _isoRoot 恒 null ⇒ 下面两档逐字同旧
                       : (string.IsNullOrEmpty(Override) ? "解析结果" : "⚠️ 自检注入 Override");
            Debug.Log("[SaveRoot] 存档根 = " + dir + "（" + why + "）");
        }

        // ── 类尾追加区（新成员一律加在这里，⛔ 别插进上面既有成员之间 —— 账按 `文件:行号` 引用）──

        // ══════════════════════════════════════════════════════════════════════════════════
        //  🆕 会话447 · 显式存档隔离（默认关；环境变量 `WF_REPLICA_SAVE_ROOT` 非空才启用）
        //
        //  唯一 env 口径 = `ReplicaSaveIsolation`（`Core/ReplicaSaveIsolation.cs`）：
        //    · 入口 ① `ReplicaSaveIsolation.AutoBoot()` = `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`
        //      （早于任何场景 Awake / 读档）；② `PlayerBoot.Boot()` 再补一道；③ 本类 `Path`/`Ensure` 的
        //      `IsolationRoot` 自己会懒读一次 env —— 即使有人更早读档，也先命中隔离根。
        //    · env 非空 ⇒ 隔离根 = 归一化后的绝对路径（自动建目录）；`Path` 恒返回它，**优先于**
        //      `Override` / 批处理沙箱 / `C:\warpforgesave`。写不进去也不回落真实根。
        //    · env 未设 / 空白 ⇒ `_isoRoot = null` ⇒ 上面每个分支、每条日志都与加本特性之前逐字节相同。
        //    · 目录布局与真实根**同形**（不另套一层）：`<隔离根>/WarpforgeSave/`、`<隔离根>/WarpforgeDecks.json`、
        //      `<隔离根>/WarpforgeReplays/` … 所以每个存档类不需要第二套路径。
        //    · ⚠️ 本特性只管**文件型**存档；Unity `PlayerPrefs`（Windows 注册表）不在其内 ⇒ 见使用说明。
        // ══════════════════════════════════════════════════════════════════════════════════

        static bool _isoProbed;      // env 懒问过没有（只问一次；自检改 env 走 ApplyIsolationFromEnvironment）
        static string _isoRoot;      // 归一化后的隔离根（null / 空 = 未启用 ⇒ 生产走旧路）
        static bool _isoLogged;      // 「存档隔离已启用」每进程只打一次
        static bool _isoErrSaid;     // 「隔离根不可写」只报一次（⛔ 不刷屏）

        /// <summary>显式隔离根（env `WF_REPLICA_SAVE_ROOT`；未设 ⇒ `null`）。第一次读会懒问一次 env（只读，不建目录）。</summary>
        public static string IsolationRoot
        {
            get { EnsureIsolationProbed(); return _isoRoot; }
        }

        /// <summary>本进程文件型存档是否被显式隔离（env 非空才为 true；默认 false ⇒ 旧行为）。</summary>
        public static bool IsIsolationActive
        {
            get { return !string.IsNullOrEmpty(IsolationRoot); }
        }

        /// <summary>第一次用到就记住 env 值（归一化）。⚠️ 之后 env 再变无效 —— 只给自检的入口是
        /// <see cref="ApplyIsolationFromEnvironment"/>（会重读并重置解析缓存）。</summary>
        static void EnsureIsolationProbed()
        {
            if (_isoProbed) return;
            _isoProbed = true;
            _isoRoot = ReplicaSaveIsolation.NormalizeRoot(ReplicaSaveIsolation.ReadEnvRaw());
        }

        /// <summary>重新读 env `WF_REPLICA_SAVE_ROOT` 并应用（启动最早时机调一次；自检改 env 后也调它）。
        /// <para>返回 `true` = 隔离生效（目录已建；建不出来时仍为 `true` 并已 `LogError`，⛔ 不回落真实根）。</para>
        /// <para>返回 `false` = env 未设 / 空白 ⇒ 清掉隔离状态，回到原有解析（默认 `C:\warpforgesave`）。</para>
        /// <para>⚠️ env 未设时本方法**不写任何日志、不建任何目录**。</para></summary>
        public static bool ApplyIsolationFromEnvironment()
        {
            string root = ReplicaSaveIsolation.NormalizeRoot(ReplicaSaveIsolation.ReadEnvRaw());
            _isoProbed = true;
            if (!string.Equals(_isoRoot, root, StringComparison.OrdinalIgnoreCase))
            {
                _isoRoot = root;
                _resolved = null;        // 重新解析：启用 ⇒ 算隔离根；清 env ⇒ 不残留旧隔离根
                _isoLogged = false;
                _isoErrSaid = false;
                LastError = null;
            }
            if (string.IsNullOrEmpty(_isoRoot)) return false;

            Resolve();                   // 建目录 + 探针验可写（失败 ⇒ 只出声一次，_resolved 仍是隔离根）
            LogIsolationOnce();
            return true;
        }

        /// <summary>隔离启用时打一行清楚的取证日志（含 env 名与隔离根）；env 未设时一句都不打。</summary>
        static void LogIsolationOnce()
        {
            if (_isoLogged) return;
            _isoLogged = true;
            if (_isoErrSaid) return;     // 不可写的 Error 已在 Resolve 里报过
            Debug.Log("[SaveIsolation] 存档隔离已启用 · env=" + ReplicaSaveIsolation.EnvVar + " · 隔离根=" + _isoRoot
                    + " · 真实根=" + PrimaryRoot + "（本进程文件型存档不读不写真实根；布局与真实根同形：WarpforgeSave/、WarpforgeDecks.json … 直接位于隔离根下。PlayerPrefs 不在本开关范围）");
        }
    }
}
