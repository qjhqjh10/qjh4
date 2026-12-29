// AccountCloudSave.cs — 会话 462 · D4 账号云存档客户端（🔶 自己设计（服务器相关 + D4 适配）；产品规则参考原版离线 CloudSaveProbe）
//
// 口径（_tmp_view/s462_agents/cloud_save_sync_spec.md）：
//   · 离线游客 / OnlineCloudGuest 永不上云；只有产品身份 = Account（AccountIdentityStore.IsLoggedIn）且活动 profile = acct-<pid>，
//     并且运行时 /__social 会话是同一 pid 的在线注册账号（ExportSessionForVault 可取到令牌）才自动同步。
//   · 传输：HTTP GET/PUT `{SocialCloudConfig.BaseUrl}/__saved4`，`X-WF-Session` 只进请求头；令牌/URL 不进日志/探针/状态。
//   · 载荷：D4CloudBundle 核心 zip→base64；回放可选第二包按剩余预算选最新，一局都放不下只传核心。
//   · 登录新 pid：Settings 在 AccountSessionController.AcceptLogin 之前调 PrepareLoginSwitch —— 先 GET 新号云档：
//        404/无档 → CanSwitch=true（不种子、不复制 guest）；有档 → 校验→备份本地(若有)→写入尚未激活的目标 profile→CanSwitch=true；
//        网络失败/坏包/外来载荷 → CanSwitch=false（不切身份、不碰任何 profile）。
//   · 已登录运行：每帧轻量扫描（1 s 读核心小档比对 contentHash）；启动/周期(30 s)/重聚焦先对账 GET；本地脏且云端未变→PUT(baseRev=marker.rev)；
//        无标记+云有档→备份本地后应用云档；真冲突（两边都改）→默认自动云优先：备份本地 → 应用云档 → 受控重启（会话 371 原版口径）；
//        409 → 不原地重试，转对账（同内容只对齐 marker）；401/网络失败 → 保留账号身份与本地脏档，Blocked/Backoff 重试。
//   · 应用到「活动」账号档：先 stage + pending_apply.json → 受控重启 → 新进程极早（SubsystemRegistration）ApplyPendingOnBoot 落地并写 marker；
//        登录预取是写尚未激活的目标目录，可直接落地。备份/暂存/marker 全在 <BaseRoot>/WarpforgeAccount/cloud/<pid>/（profile 外，永不进云包）。
//   · 登出/切档前：Settings 先调 FlushBeforeLogout（限时一次上行，不下载不冲突不删云）；失败也放行回游客，账号本地脏档保留下次对账。
//   · 普通退出/失焦：限时同步冲刷 / 异步提前冲刷；进程被强杀靠下次启动本地 hash 与 marker 对比补传。
// ⛔ 不改 AccountIdentityStore 身份文件；不读 guest；不调用 del；不修改 SocialCloudRuntime / 保存格式；⛔ 日志绝不含令牌/密码/完整 URL。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>只读状态快照（可进日志/探针；不含令牌、BaseUrl、原始 hash 以外的秘密）。</summary>
    public sealed class AccountCloudStatus
    {
        public bool Enabled;
        public string State = "disabled";
        public string Pid = "";
        public int LastSyncedRev;
        public string LastSyncedHash = "";
        public string LocalHash = "";
        public bool PendingUpload;
        public string LastErrorCode = "";
        public int LastHttpStatus;
        public int LastWireChars;
        public long LastSyncUtcMs;
        public string LastBackupName = "";
        public string LastAction = "";
    }

    /// <summary>登录前预取的结果计划。CanSwitch=false ⇒ 调用方不得 AcceptLogin，应回滚本次新云会话并保留原身份原档。</summary>
    public sealed class AccountCloudLoginPlan
    {
        public bool CanSwitch;
        public bool CloudHadSave;
        public bool AppliedCloud;
        public bool TargetHadLocalContent;
        public int Rev;
        public int FileCount;
        public string ContentHashPrefix = "";
        public string BackupName = "";
        public bool ReplayMerged;
        public string ErrorCode = "";
        public string ErrorMessage = "";
    }

    [Serializable]
    internal sealed class CloudSyncMarker
    {
        public int schema = 1;
        public string pid = "";
        public int rev;
        public string hash = "";          // 核心内容 contentHash（与 D4BundleManifest.contentHash 同一算法）
        public string format = "d4save";
        public int formatVersion = 1;
        public string bundle = "core";
        public int fileCount;
        public string replayHash = "";
        public int replayCount;
        public long updatedAtMs;
        public long syncedAtMs;
    }

    [Serializable]
    internal sealed class CloudPendingApply
    {
        public int schema = 1;
        public string opId = "";
        public string pid = "";
        public string targetKey = "";
        public int toRev;
        public string contentHash = "";
        public string replayHash = "";
        public long createdAtMs;
        public string backupPath = "";    // 完整备份 zip（仅本机私有目录）
        public string stageDir = "";
        public string coreBase64 = "";    // 重启后重新校验再落地；不写日志
        public string replayBase64 = "";
    }

    /// <summary>运行时泵（真实 Player 才创建；Editor/自检手动 Tick/InstallForTest）。</summary>
    public sealed class AccountCloudSavePump : MonoBehaviour
    {
        void Update()
        {
            try { AccountCloudSave.Tick(Time.unscaledDeltaTime); } catch (Exception e) { Debug.LogWarning("[AccountCloudSave] tick threw " + e.GetType().Name); }
        }
        void OnApplicationFocus(bool hasFocus)
        {
            try { AccountCloudSave.OnApplicationFocusChanged(hasFocus); } catch (Exception) { }
        }
        void OnApplicationPause(bool paused)
        {
            try { if (paused) AccountCloudSave.OnApplicationFocusChanged(false); } catch (Exception) { }
        }
        void OnApplicationQuit()
        {
            try { AccountCloudSave.OnApplicationQuit(); } catch (Exception) { }
        }
    }

    public static class AccountCloudSave
    {
        public const string LogPrefix = "[AccountCloudSave] ";
        public const string Saved4Route = "/__saved4";
        public const string CoreFileKey = "d4save.core.v1.b64";
        public const string ReplaysFileKey = "d4save.replays.v1.b64";

        // ---- 节奏（起点照原版会话 362）----
        public const int ScanIntervalMs = 1000;
        public const int FastDebounceMs = 3000;
        public const int MinFastIntervalMs = 5000;
        public const int RegularTickMs = 20000;
        public const int PeriodicPullMs = 30000;
        public const int DefaultLogoutBudgetMs = 3000;
        public const int DefaultExitBudgetMs = 2500;
        /// <summary>🆕 会话469：断网/5xx/429/408 瞬态退避上限（20 s → 40 s → 80 s → 160 s → 300 s 封顶）。</summary>
        public const int MaxBackoffMs = 300000;

        // ---- 静态状态（主线程读写；网络回调只在主线程泵里执行）----
        static bool _installed;
        static ICloudSaveTransport _transport;
        static AccountCloudSavePump _pump;
        static bool _injected;
        static string _testBaseRoot = "";
        static string _testBaseUrl = "";
        static string _testPid = "";
        static string _testToken = "";
        static bool _testOnline;
        static bool _testGuest;
        static long _testNowMs;
        static long _testSessionEpoch;

        static string _state = "disabled";
        static string _lastError = "";
        static int _lastHttp;
        static string _lastAction = "";
        static int _lastSyncedRev;
        static string _lastSyncedHash = "";
        static long _lastSyncUtcMs;
        static string _lastBackupName = "";
        static int _lastWireChars;
        static bool _pendingUpload;

        static string _authPid = "";
        static string _authKey = "";
        static string _authProfileDir = "";
        static string _authBaseRoot = "";
        static string _blockedTokenFp = "";
        static bool _unsupported;
        static bool _majorError;                 // 非瞬态拒绝（400/413 等）：等待本地变化/手动 RequestSync 再试
        static CloudSyncMarker _marker;
        static bool _markerLoaded;

        static bool _initialDone;
        static bool _busy;
        static string _opKind = "";
        static int _opSeq;
        static int _logoutSeq;
        static bool _suppressAutoSync;           // 等待受控重启/正在应用
        static bool _suppressExitFlush;
        static int _exitFlushStarted;

        static bool _scanWanted = true;
        static bool _forceUploadNow;
        static bool _localHashInit;
        static bool _hasLocalContent;
        static string _localHash = "";
        static long _lastChangeAtMs;
        static long _lastUploadAtMs;
        static long _nextScanAtMs;
        static long _nextReconcileAtMs;
        static long _nextPeriodicAtMs;
        static long _nextUploadAtMs;
        static int _transientFailures;           // 🆕 会话469：连续瞬态失败计数（只影响退避间隔/日志频率；成功即清零）

        static LogoutRequest _logoutReq;

        sealed class AuthSnap
        {
            public string Pid = "";
            public string Token = "";
            public string BaseUrl = "";
            public string Key = "";
            public string ProfileDir = "";
            public string BaseRoot = "";
            public int TimeoutMs = 8000;
            public string TokenFp = "";
            /// <summary>🆕 会话469：请求发起时的云凭据代次（AccountSessionController.CloudSessionGeneration）。迟到的旧代次 401 不得阻塞新会话。</summary>
            public long SessionGen;
        }

        sealed class LogoutRequest
        {
            public long StartMs;
            public int BudgetMs;
            public int Epoch;
            public Action<bool> Done;
            public bool UploadStarted;
            public bool Finished;
        }

        sealed class Saved4Reply
        {
            public bool ok;
            public bool exists;
            public int rev;
            public string hash = "";
            public double updatedAt;
            public string err = "";
            public string code = "";
            public string coreB64 = "";
            public string replayB64 = "";
            public bool sawCore;
            public bool sawFiles;
            public bool sawReplay;
        }

        enum FetchKind { Ok, NotFound, Unauthorized, Forbidden, Transient, Rejected, BadResponse }
        sealed class FetchOutcome
        {
            public FetchKind Kind;
            public int Status;
            public string Err = "";
            public Saved4Reply Reply;
        }

        enum PutKind { Ok, Conflict, Unauthorized, Forbidden, Transient, Rejected }
        sealed class PutOutcome
        {
            public PutKind Kind;
            public int Status;
            public int Rev;
            public double UpdatedAt;
            public string Err = "";
        }

        // ============================================================ 启动钩子（真实 Player；Editor 默认不启用产品档）

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void EarlyBootHook()
        {
            try
            {
                if (Application.isEditor && !SaveRoot.ProductProfilesForTest) return;
                string profileDir = SaveRoot.Path;   // 触发身份解析；此时任何 store 还没读档
                if (AccountIdentityStore.IsLoggedIn)
                    ApplyPendingOnBoot(profileDir, AccountIdentityStore.AccountPid);
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "early boot hook failed " + e.GetType().Name); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartRuntimePump()
        {
            try
            {
                if (_injected) return;
                if (Application.isEditor && !SaveRoot.ProductProfilesForTest) return;
                EnsureInstalled();
                if (_pump == null && Application.isPlaying && _transport != null && !_injected)
                {
                    var go = new GameObject("[WF] AccountCloudSavePump");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    _pump = go.AddComponent<AccountCloudSavePump>();
                }
            }
            catch (Exception e) { Debug.LogWarning(LogPrefix + "pump start failed " + e.GetType().Name); }
        }

        static void EnsureInstalled()
        {
            if (_injected) return;
            if (_transport == null) _transport = new HttpCloudSaveTransport();
            _installed = true;
        }

        // ============================================================ 自检注入 / 重置

        /// <summary>仅自检：注入假传输 + 临时根 + 假在线账号会话；不读生产配置、不碰 DPAPI/真实档、不建 GameObject。</summary>
        public static void InstallForTest(ICloudSaveTransport transport, string baseRootOverride, string baseUrl, string accountPid, string token)
        {
            _injected = true;
            _transport = transport;
            _testBaseRoot = baseRootOverride ?? "";
            _testBaseUrl = (baseUrl ?? "").TrimEnd('/');
            _testPid = accountPid ?? "";
            _testToken = token ?? "";
            _testOnline = !string.IsNullOrEmpty(_testToken);
            _testGuest = false;
            _testNowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _installed = true;
            ResetRuntimeState();
        }

        /// <summary>仅自检：改假时钟推进（毫秒）。</summary>
        public static void AdvanceForTest(long deltaMs) { _testNowMs += Math.Max(0, deltaMs); }
        /// <summary>仅自检：改注入的会话态（模拟登出/令牌轮换/游客）。</summary>
        public static void SetTestSessionForTest(string pid, string token, bool online, bool guest)
        {
            _testPid = pid ?? ""; _testToken = token ?? ""; _testOnline = online; _testGuest = guest;
        }
        public static long NowMsForTest() { return NowMs(); }

        public static void ResetForTest()
        {
            _injected = false;
            _installed = false;
            _transport = null;
            _testBaseRoot = ""; _testBaseUrl = ""; _testPid = ""; _testToken = ""; _testOnline = false; _testGuest = false;
            ResetRuntimeState();
        }

        static void ResetRuntimeState()
        {
            _opSeq++;
            _state = _injected ? "idle" : "disabled";
            _lastError = ""; _lastHttp = 0; _lastAction = "";
            _lastSyncedRev = 0; _lastSyncedHash = ""; _lastSyncUtcMs = 0; _lastBackupName = ""; _lastWireChars = 0; _pendingUpload = false;
            _authPid = ""; _authKey = ""; _authProfileDir = ""; _authBaseRoot = ""; _blockedTokenFp = "";
            _unsupported = false; _majorError = false; _marker = null; _markerLoaded = false;
            _initialDone = false; _busy = false; _opKind = "";
            _suppressAutoSync = false; _suppressExitFlush = false; Interlocked.Exchange(ref _exitFlushStarted, 0);
            _scanWanted = true; _forceUploadNow = false; _localHashInit = false; _hasLocalContent = false; _localHash = "";
            _lastChangeAtMs = 0; _lastUploadAtMs = 0; _nextScanAtMs = 0; _nextReconcileAtMs = 0; _nextPeriodicAtMs = 0; _nextUploadAtMs = 0;
            _transientFailures = 0;
            _logoutReq = null;
        }

        // ============================================================ 只读状态

        public static AccountCloudStatus Status
        {
            get
            {
                var s = new AccountCloudStatus
                {
                    Enabled = _injected ? !string.IsNullOrEmpty(_testBaseUrl) : SocialCloudRuntime.Enabled,
                    State = _state,
                    Pid = _authPid,
                    LastSyncedRev = _lastSyncedRev,
                    LastSyncedHash = _lastSyncedHash,
                    LocalHash = _localHash,
                    PendingUpload = _pendingUpload,
                    LastErrorCode = _lastError,
                    LastHttpStatus = _lastHttp,
                    LastWireChars = _lastWireChars,
                    LastSyncUtcMs = _lastSyncUtcMs,
                    LastBackupName = _lastBackupName,
                    LastAction = _lastAction,
                };
                return s;
            }
        }

        static long NowMs()
        {
            if (_injected) return _testNowMs;
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        static string Fp16(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            return D4CloudBundle.Sha256Hex(Encoding.UTF8.GetBytes(token)).Substring(0, 16);
        }

        static void SetState(string st, string action = null)
        {
            if (st == null) return;
            _state = st;
            if (action != null) _lastAction = action;
        }

        static void NoteError(string code, int http = 0)
        {
            _lastError = code ?? "";
            _lastHttp = http;
        }

        static void Log(string kind, string detail)
        {
            // detail 只允许 pid/rev/短 hash/字节数/状态码/错误码/文件名；⛔ 不得传 token、密码、BaseUrl 或档案内容。
            try { Debug.Log(LogPrefix + kind + " " + (detail ?? "")); } catch (Exception) { }
        }

        static void LogWarn(string kind, string detail)
        {
            try { Debug.LogWarning(LogPrefix + kind + " " + (detail ?? "")); } catch (Exception) { }
        }

        // ============================================================ 路径（全部经 SaveRoot/AccountIdentityStore；不硬编码）

        static string ProdBaseRoot { get { return AccountIdentityStore.RootDir; } }
        static string BaseRootFor(string baseRootOverride) { return _injected ? (_testBaseRoot ?? "") : (string.IsNullOrEmpty(baseRootOverride) ? ProdBaseRoot : baseRootOverride); }

        static string CloudWorkDir(string baseRoot, string pid)
        {
            return Path.Combine(AccountIdentityStore.AccountDir(baseRoot), "cloud", pid);
        }
        static string MarkerPath(string baseRoot, string pid) { return Path.Combine(CloudWorkDir(baseRoot, pid), "sync.json"); }
        static string BackupsDir(string baseRoot, string pid) { return Path.Combine(CloudWorkDir(baseRoot, pid), "backups"); }
        static string StageRoot(string baseRoot, string pid) { return Path.Combine(CloudWorkDir(baseRoot, pid), "stage"); }
        static string PendingPath(string baseRoot, string pid) { return Path.Combine(CloudWorkDir(baseRoot, pid), "pending_apply.json"); }

        // ============================================================ 原子本地写 / 读

        static void AtomicWriteBytes(string path, byte[] data)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            File.WriteAllBytes(tmp, data ?? new byte[0]);
            try
            {
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch (Exception)
            {
                try { if (File.Exists(path)) File.Delete(path); } catch (Exception) { }
                File.Move(tmp, path);
            }
        }

        static void AtomicWriteText(string path, string text)
        {
            AtomicWriteBytes(path, new UTF8Encoding(false).GetBytes(text ?? ""));
        }

        static CloudSyncMarker ReadMarker(string baseRoot, string pid)
        {
            try
            {
                string p = MarkerPath(baseRoot, pid);
                if (!File.Exists(p)) return null;
                var m = JsonUtility.FromJson<CloudSyncMarker>(File.ReadAllText(p, Encoding.UTF8));
                if (m == null || m.schema != 1 || m.pid != pid || m.rev <= 0 || string.IsNullOrEmpty(m.hash)) return null;
                return m;
            }
            catch (Exception) { return null; }
        }

        static void WriteMarker(AuthSnap auth, CloudSyncMarker m)
        {
            try
            {
                AtomicWriteText(MarkerPath(auth.BaseRoot, auth.Pid), JsonUtility.ToJson(m, false));
                _marker = m; _markerLoaded = true;
                _lastSyncedRev = m.rev; _lastSyncedHash = m.hash; _lastSyncUtcMs = m.syncedAtMs;
            }
            catch (Exception e) { LogWarn("MARKER-WRITE-FAIL", e.GetType().Name + "（下次对账按内容 hash 对齐）"); }
        }

        // ============================================================ 鉴权门控

        static bool TryGetLiveAuth(out AuthSnap a)
        {
            a = new AuthSnap();
            if (_injected)
            {
                if (!_testOnline || _testGuest) return false;
                if (string.IsNullOrEmpty(_testBaseUrl) || !AccountIdentityStore.ValidPid(_testPid) || string.IsNullOrEmpty(_testToken)) return false;
                string key = "acct-" + _testPid;
                a.Pid = _testPid; a.Token = _testToken; a.BaseUrl = _testBaseUrl; a.Key = key;
                a.BaseRoot = _testBaseRoot ?? "";
                a.ProfileDir = AccountIdentityStore.ProfileDirForKey(a.BaseRoot, key);
                a.TimeoutMs = 8000; a.TokenFp = Fp16(_testToken);
                a.SessionGen = AccountSessionController.CloudSessionGeneration;
                return true;
            }
            // 产品身份必须先过：游客 / 身份非法 ⇒ 不读任何令牌、不发任何请求。
            if (!AccountIdentityStore.IsLoggedIn) return false;
            string pid = AccountIdentityStore.AccountPid ?? "";
            string activeKey = AccountIdentityStore.ActiveKey ?? "";
            if (!AccountIdentityStore.ValidPid(pid) || activeKey != "acct-" + pid) return false;
            string token, tpid, tname, texp;
            if (!SocialCloudRuntime.ExportSessionForVault(out token, out tpid, out tname, out texp)) return false;
            if (string.IsNullOrEmpty(token) || tpid != pid) return false;   // 运行时 pid 必须与产品账号一致（防串号上传）
            var cfg = SocialCloudConfig.FromEnvironment();
            if (cfg == null || !cfg.Enabled || string.IsNullOrEmpty(cfg.BaseUrl)) return false;
            string baseRoot = ProdBaseRoot;
            a.Pid = pid; a.Token = token; a.BaseUrl = cfg.BaseUrl.TrimEnd('/'); a.Key = activeKey;
            a.BaseRoot = baseRoot;
            a.ProfileDir = AccountIdentityStore.ProfileDirForKey(baseRoot, activeKey);
            if (string.IsNullOrEmpty(a.ProfileDir)) return false;
            a.TimeoutMs = cfg.TimeoutMs > 0 ? cfg.TimeoutMs : 8000;
            a.TokenFp = Fp16(token);
            a.SessionGen = AccountSessionController.CloudSessionGeneration;
            return true;
        }

        static bool IsAuthStillSame(AuthSnap a)
        {
            if (a == null) return false;
            AuthSnap now;
            if (!TryGetLiveAuth(out now)) return false;
            // 🆕 会话469：令牌字符串 + 凭据代次都要一致。服务端 refresh 可能在同一秒签发出与旧令牌完全相同的字符串，
            //   只看字符串会把「恢复前发出的旧请求之迟到 401」误当成新凭据被拒；代次一变即视为旧凭据的在途响应。
            return now.Pid == a.Pid && now.Key == a.Key && string.Equals(now.Token, a.Token, StringComparison.Ordinal) && now.SessionGen == a.SessionGen;
        }

        // ============================================================ 公开生命周期 API

        /// <summary>本地写口提示（可选；不接也能靠 1 s 扫描发现变化）。area 只用于日志，不参与决定是否上传。</summary>
        public static void NotifyLocalWrite(string area)
        {
            if (!_injected && !AccountIdentityStore.IsLoggedIn) return;
            long now = NowMs();
            _lastChangeAtMs = now;
            _scanWanted = true;
            _nextScanAtMs = 0;
            if (_majorError) { _majorError = false; _nextUploadAtMs = now; }
        }

        /// <summary>请求尽快对账（同号再登录 / Refresh 成功 / 用户重试）。不动身份。</summary>
        public static void RequestSync(string why)
        {
            if (_busy) return;
            long now = NowMs();
            _forceUploadNow = false;
            if (_unsupported || _majorError) { _unsupported = false; _majorError = false; }
            _blockedTokenFp = "";
            _transientFailures = 0;
            _initialDone = false;
            _nextReconcileAtMs = now;
            _scanWanted = true; _nextScanAtMs = 0;
            _lastAction = why ?? "request";
        }

        /// <summary>🆕 会话469：会话层已确认新凭据（Refresh 成功 / 同号热更新 / 新登录）时回调（主线程、在 Refresh 结果处理内）。
        /// 职责：① 无条件清 auth_blocked 的令牌指纹（新凭据已确认可用，旧码只靠 fp 不等 ⇒ 同字符串轮换/迟到 401 永久卡死）；
        ///       ② 若之前处于 auth_blocked / 有待传脏档 ⇒ 重新进入首轮对账（重扫本地→云端未变则带新代次上传），dirty 不丢；
        ///       ③ 仅当调用方是真实安装态（或自检显式开启 RecoveryEnabledForTest 的注入态）才动作，不干扰隔离的纯 CloudSave 单测。</summary>
        public static void OnSessionRecovered(string why, string pid)
        {
            try
            {
                if (!_injected && !_installed) return;
                if (_injected && !AccountSessionController.RecoveryEnabledForTest) return;
                if (!string.IsNullOrEmpty(pid))
                {
                    if (_injected) { if (!string.Equals(_testPid, pid, StringComparison.Ordinal)) return; }
                    else if (!AccountIdentityStore.IsLoggedIn || !string.Equals(AccountIdentityStore.AccountPid, pid, StringComparison.Ordinal)) return;
                }
                bool wasBlocked = !string.IsNullOrEmpty(_blockedTokenFp) || _state == "auth_blocked";
                string hadFp = FpShort(_blockedTokenFp);
                _blockedTokenFp = "";
                _transientFailures = 0;
                _forceUploadNow = false;
                _scanWanted = true; _nextScanAtMs = 0;
                if (wasBlocked || _pendingUpload || !_initialDone)
                {
                    _initialDone = false; _nextReconcileAtMs = NowMs();
                    if (_state == "auth_blocked" || _state == "local_only_no_session" || _state == "disabled") { _state = "reconciling"; _lastAction = "session-recovered:" + (why ?? ""); }
                    NoteError("");
                    _pendingUpload = true;
                }
                Log("SESSION-RECOVERED", "why=" + (why ?? "") + " clearedAuthBlocked=" + wasBlocked + (wasBlocked ? " oldFp=" + hadFp : "") + " ⇒ 已解阻并重新对账/续传本地脏档（gen=" + AccountSessionController.CloudSessionGeneration + "）");
            }
            catch (Exception e) { LogWarn("SESSION-RECOVERED-ERR", e.GetType().Name); }
        }
        static string FpShort(string fp) { return string.IsNullOrEmpty(fp) ? "" : fp.Substring(0, Math.Min(6, fp.Length)); }

        /// <summary>主线程每帧拍（由 AccountCloudSavePump 调用；Editor 自检手动 Tick）。</summary>
        public static void Tick(float unscaledDeltaSeconds)
        {
            try
            {
                if (_injected) { if (_transport != null) _transport.DrainMainThread(); }
                else
                {
                    EnsureInstalled();
                    if (_transport != null) _transport.DrainMainThread();
                }
                if (_transport == null) return;
                long now = NowMs();
                // 🆕 会话469：先泵一把云会话恢复（启动/运行中断网 5xx 退避 Refresh；401 过期则明确转需重新登录）。自检注入默认不触发。
                if (!_injected || AccountSessionController.RecoveryEnabledForTest)
                {
                    try { AccountSessionController.TickCloudRecovery(); } catch (Exception) { }
                }

                // 登出等待中的限时上行优先；同一时刻只允许一个同步网络操作。
                if (_logoutReq != null) { TickLogout(now); return; }
                if (_busy) return;

                if (_suppressAutoSync) return;
                if (!_injected && !AccountIdentityStore.IsLoggedIn)
                {
                    if (_state != "guest") { SetState("guest"); }
                    return;
                }
                AuthSnap auth;
                if (!TryGetLiveAuth(out auth))
                {
                    // 账号产品身份可保留但无可恢复会话（或产品为游客/配置关闭）→ 本地照常，零网络。
                    _pendingUpload = false;
                    _initialDone = false;
                    if (_injected || !AccountIdentityStore.IsLoggedIn) SetState(_injected ? "local_only_no_session" : "guest");
                    else SetState("local_only_no_session");
                    return;
                }
                AdoptAuthIfChanged(auth, now);
                if (_blockedTokenFp == auth.TokenFp) { SetState("auth_blocked"); return; }
                if (_unsupported || _majorError) return;
                if (_suppressAutoSync) return;

                if (!_initialDone)
                {
                    if (now >= _nextReconcileAtMs) StartReconcile(auth, "initial", now);
                    return;
                }

                // ---- 已首轮完成：扫描本地 →
                if (_scanWanted || now >= _nextScanAtMs)
                {
                    if (!ScanLocal(auth, now)) return;
                }
                if (!_hasLocalContent)
                {
                    _pendingUpload = false;
                    // 首次生成档尚未落盘：CleanEmpty；若之前有 marker 而本地核心被清空，也不盲传空包。
                    SetState(_marker == null ? "clean_empty" : "clean");
                    if (_marker != null && now >= _nextPeriodicAtMs) StartReconcile(auth, "periodic", now);
                    return;
                }
                if (_marker == null)
                {
                    // 首轮时云端与本地都空（无 marker）；现在本地首次有内容 ⇒ 回对账（云可能已被另一设备建档）
                    _pendingUpload = true;
                    _initialDone = false;
                    _nextReconcileAtMs = now;
                    SetState("dirty", "first-content");
                    return;
                }
                bool dirty = !string.Equals(_localHash, _marker.hash, StringComparison.Ordinal);
                _pendingUpload = dirty;
                if (dirty)
                {
                    long quiet = now - _lastChangeAtMs;
                    long sinceUpload = now - _lastUploadAtMs;
                    bool due = _forceUploadNow || (quiet >= FastDebounceMs && sinceUpload >= MinFastIntervalMs);
                    if (due && now >= _nextUploadAtMs)
                    {
                        _forceUploadNow = false;
                        StartUpload(auth, _marker.rev, "auto", 0, null);
                    }
                    else SetState("dirty", "debounce");
                    // 本地脏时不做周期下行，避免未上传进度被自己触发的云端旧版覆盖
                    return;
                }
                _forceUploadNow = false;
                if (now >= _nextPeriodicAtMs)
                {
                    StartReconcile(auth, "periodic", now);
                    return;
                }
                SetState("clean");
            }
            catch (Exception e)
            {
                LogWarn("TICK-ERR", e.GetType().Name + ": " + e.Message);
                FinishBusy();
            }
        }

        static void AdoptAuthIfChanged(AuthSnap auth, long now)
        {
            if (_authPid == auth.Pid && _authKey == auth.Key && _authBaseRoot == auth.BaseRoot) return;
            _authPid = auth.Pid; _authKey = auth.Key; _authBaseRoot = auth.BaseRoot; _authProfileDir = auth.ProfileDir;
            _blockedTokenFp = ""; _unsupported = false; _majorError = false;
            _markerLoaded = true;
            _marker = ReadMarker(auth.BaseRoot, auth.Pid);
            _lastSyncedRev = _marker != null ? _marker.rev : 0;
            _lastSyncedHash = _marker != null ? _marker.hash : "";
            _lastSyncUtcMs = _marker != null ? _marker.syncedAtMs : 0;
            _initialDone = false; _pendingUpload = false;
            _localHashInit = false; _hasLocalContent = false; _localHash = "";
            _scanWanted = true; _nextScanAtMs = 0;
            _lastChangeAtMs = now; _lastUploadAtMs = 0; _nextUploadAtMs = 0; _nextPeriodicAtMs = 0;
            _nextReconcileAtMs = now; _forceUploadNow = false;
            _transientFailures = 0;
            Log("IDENTITY", "pid=" + auth.Pid + " key=" + auth.Key + " marker=" + (_marker != null ? ("rev" + _marker.rev) : "none"));
        }

        static void FinishBusy()
        {
            _busy = false; _opKind = "";
        }

        /// <summary>🆕 会话469：下一次瞬态失败的重试间隔（指数退避封顶）；每次调用记一次失败。</summary>
        static long NextTransientDelayMs()
        {
            int n = _transientFailures < 0 ? 0 : _transientFailures;
            if (_transientFailures < 8) _transientFailures++;
            long d = (long)RegularTickMs << Math.Min(n, 4);
            if (d > MaxBackoffMs) d = MaxBackoffMs;
            return d;
        }
        static void ResetTransientBackoff() { _transientFailures = 0; }
        public static int TransientFailuresForTest { get { return _transientFailures; } }

        /// <summary>轻量扫描：捕获核心包内容哈希并与 marker 比较。返回 false = 本轮读盘失败（退避，不当作变化）。</summary>
        static bool ScanLocal(AuthSnap auth, long now)
        {
            _nextScanAtMs = now + ScanIntervalMs;
            _scanWanted = false;
            D4BundleCapture cap = D4CloudBundle.CaptureCore(auth.ProfileDir, auth.Pid, now);
            if (!cap.Ok)
            {
                // 正被其他写口改写/IO 抖动：保持旧判断，下个扫描周期再看；不写 marker、不上传半份。
                LogWarn("SCAN-SKIP", cap.ErrorCode + " " + cap.ErrorDetail);
                return false;
            }
            bool has = cap.FileCount > 0;
            if (!_localHashInit || !string.Equals(cap.ContentHash, _localHash, StringComparison.Ordinal))
            {
                bool had = _localHashInit;
                _localHash = cap.ContentHash; _hasLocalContent = has; _localHashInit = true;
                if (!had || has) _lastChangeAtMs = now;   // 首建基线也需静默 debounce
                _lastWireChars = cap.Base64 != null ? cap.Base64.Length : 0;
            }
            else { _hasLocalContent = has; }
            return true;
        }

        // ============================================================ GET 云档 / 解析

        static void SendGet(AuthSnap auth, string url, Action<CloudSaveHttpResponse> done)
        {
            var req = new CloudSaveHttpRequest { Method = "GET", Url = url, Session = auth.Token, JsonBody = "", TimeoutMs = Math.Max(3000, Math.Min(30000, auth.TimeoutMs)) };
            _transport.Send(req, done);
        }

        static bool LooksLikeUnknownOp(int status, string body)
        {
            if (status == 405) return true;
            if (status != 400 && status != 404) return false;
            string b = (body ?? "").ToLowerInvariant();
            return b.IndexOf("unknown_op", StringComparison.Ordinal) >= 0 || b.IndexOf("bad_op", StringComparison.Ordinal) >= 0
                || b.IndexOf("unknown op", StringComparison.Ordinal) >= 0 || b.IndexOf("bad op", StringComparison.Ordinal) >= 0
                || b.IndexOf("unsupported_op", StringComparison.Ordinal) >= 0 || b.IndexOf("invalid_op", StringComparison.Ordinal) >= 0;
        }

        /// <summary>GET 当前账号云档；自动兼容 `/__saved4?op=get` 与裸 `/__saved4`（结果回落一次）。</summary>
        static void FetchSaved(AuthSnap auth, Action<FetchOutcome> done)
        {
            string primary = auth.BaseUrl + Saved4Route + "?op=get";
            SendGet(auth, primary, delegate(CloudSaveHttpResponse resp)
            {
                if (resp != null && resp.Status > 0 && LooksLikeUnknownOp(resp.Status, resp.Body))
                {
                    SendGet(auth, auth.BaseUrl + Saved4Route, delegate(CloudSaveHttpResponse resp2) { done(ClassifyFetch(resp2)); });
                    return;
                }
                done(ClassifyFetch(resp));
            });
        }

        static FetchOutcome ClassifyFetch(CloudSaveHttpResponse resp)
        {
            var o = new FetchOutcome();
            if (resp == null) { o.Kind = FetchKind.Transient; o.Err = "null_response"; return o; }
            o.Status = resp.Status;
            if (resp.Status == 0) { o.Kind = FetchKind.Transient; o.Err = string.IsNullOrEmpty(resp.ErrorCode) ? "network" : resp.ErrorCode; return o; }
            if (resp.Status == 404) { o.Kind = FetchKind.NotFound; o.Err = "not_found"; return o; }
            if (resp.Status == 401) { o.Kind = FetchKind.Unauthorized; o.Err = "unauthorized"; return o; }
            if (resp.Status == 403) { o.Kind = FetchKind.Forbidden; o.Err = "forbidden"; return o; }
            if (resp.Status >= 500 || resp.Status == 429 || resp.Status == 408) { o.Kind = FetchKind.Transient; o.Err = "http_" + resp.Status; return o; }
            if (resp.Status != 200)
            {
                o.Kind = resp.Status == 400 ? FetchKind.BadResponse : FetchKind.Rejected;
                o.Err = ReadServerErr(resp.Body, "http_" + resp.Status);
                return o;
            }
            Saved4Reply rep;
            string perr;
            if (!TryParseSavedReply(resp.Body, out rep, out perr))
            {
                o.Kind = FetchKind.BadResponse; o.Err = perr ?? "malformed_response"; return o;
            }
            o.Reply = rep;
            if (!rep.ok && string.IsNullOrEmpty(rep.code) && string.IsNullOrEmpty(rep.err))
            {
                o.Kind = FetchKind.BadResponse; o.Err = "ok_false"; return o;
            }
            // ok:false 的语义响应按错误；ok:true 或缺省 ok 的存档文档按 Ok
            if (!rep.ok && (rep.code != "" || rep.err != "")) { o.Kind = FetchKind.BadResponse; o.Err = rep.code != "" ? rep.code : "server_error"; return o; }
            o.Kind = FetchKind.Ok;
            return o;
        }

        static string ReadServerErr(string body, string fallback)
        {
            try
            {
                LiveOpsJson j = LiveOpsJson.Parse(body ?? "");
                if (j != null)
                {
                    string e;
                    if (j.TryGetString("code", out e) && !string.IsNullOrEmpty(e)) return e;
                    if (j.TryGetString("err", out e) && !string.IsNullOrEmpty(e)) return e;
                    if (j.TryGetString("error", out e) && !string.IsNullOrEmpty(e)) return e;
                }
            }
            catch (Exception) { }
            return fallback ?? "error";
        }

        static bool TryParseSavedReply(string body, out Saved4Reply rep, out string err)
        {
            rep = null; err = "";
            LiveOpsJson j;
            try { j = LiveOpsJson.Parse(body ?? ""); } catch (Exception) { j = null; }
            if (j == null) { err = "malformed_json"; return false; }
            rep = new Saved4Reply();
            long lv;
            bool bv;
            string sv;
            if (j.TryGetBool("ok", out bv)) rep.ok = bv;
            if (j.TryGetBool("exists", out bv)) rep.exists = bv;
            if (j.TryGetLong("rev", out lv)) rep.rev = lv > int.MaxValue ? int.MaxValue : (int)lv;
            if (j.TryGetString("hash", out sv)) rep.hash = sv ?? "";
            if (j.TryGetString("err", out sv)) rep.err = sv ?? "";
            if (j.TryGetString("error", out sv) && string.IsNullOrEmpty(rep.err)) rep.err = sv ?? "";
            if (j.TryGetString("code", out sv)) rep.code = sv ?? "";
            double dv; long tmp;
            if (j.TryGetLong("updatedAt", out tmp)) rep.updatedAt = tmp;
            LiveOpsJson files = j.GetObject("files");
            if (files != null)
            {
                rep.sawFiles = true;
                LiveOpsJson child;
                if (files.Contains(CoreFileKey))
                {
                    rep.sawCore = true;
                    string s;
                    if (files.TryGetString(CoreFileKey, out s)) rep.coreB64 = s ?? "";
                    else if ((child = files.GetObject(CoreFileKey)) != null && child.TryGetString("b64", out s)) rep.coreB64 = s ?? "";
                }
                if (files.Contains(ReplaysFileKey))
                {
                    rep.sawReplay = true;
                    string s;
                    if (files.TryGetString(ReplaysFileKey, out s)) rep.replayB64 = s ?? "";
                    else if ((child = files.GetObject(ReplaysFileKey)) != null && child.TryGetString("b64", out s)) rep.replayB64 = s ?? "";
                }
            }
            return true;
        }

        static bool IsReplyNoSave(Saved4Reply r)
        {
            if (r == null) return false;
            if (!string.IsNullOrEmpty(r.coreB64)) return false;
            if (r.sawFiles && r.rev > 0 && !r.exists && r.sawReplay) return false;
            if (!r.sawFiles) return r.exists == false || r.rev <= 0;
            return false;
        }

        static bool IsReplyEmptySave(Saved4Reply r)
        {
            // 某些服务器空档用 200 {ok:true,rev:0} 或 {exists:false}
            return r != null && !r.sawCore && (r.exists == false || r.rev <= 0);
        }

        static void BlockAuth(AuthSnap auth, int status, string err)
        {
            // 🆕 会话469：迟到的旧凭据代次 401（恢复已完成/换号/登出）⇒ 忽略：不写 blocked、不通知恢复、不覆盖新会话状态；只安排一次重新对账。
            long curGen = AccountSessionController.CloudSessionGeneration;
            if (auth == null || auth.SessionGen != curGen)
            {
                Log("AUTH-401-STALE", "http=" + status + " err=" + (err ?? "") + " reqGen=" + (auth != null ? auth.SessionGen : -1) + " curGen=" + curGen + " ⇒ 旧凭据迟到 401 已忽略（不阻塞新会话）；安排重新对账");
                _initialDone = false; _nextReconcileAtMs = NowMs(); _scanWanted = true; _nextScanAtMs = 0; _pendingUpload = true;
                return;
            }
            _blockedTokenFp = auth.TokenFp;
            _pendingUpload = false;
            NoteError(err ?? "unauthorized", status);
            SetState("auth_blocked", "auth");
            LogWarn("AUTH-BLOCKED", "http=" + status + " err=" + (err ?? "") + " gen=" + auth.SessionGen);
            // 🆕 会话469：同一令牌被 /__saved4 判 401 ⇒ 通知会话层做一次受控恢复（Refresh 轮换→新凭据续传；新凭据仍 401→有界停止转需重登）。
            //   本层不原地重放旧令牌；恢复成功由 OnSessionRecovered 按「代次」清 blocked 并续传，而不是只靠 fp 不等。
            try { AccountSessionController.OnCloudTransportUnauthorized(auth.TokenFp, err, status, auth.SessionGen); } catch (Exception) { }
        }

        // ============================================================ 对账（初始 / 周期 / 409 / 重聚焦）

        static void StartReconcile(AuthSnap auth, string why, long now)
        {
            if (_busy) return;
            _busy = true; _opKind = "reconcile"; int op = ++_opSeq;
            _lastAction = why;
            SetState("reconciling", why);
            int generation = op;
            FetchSaved(auth, delegate(FetchOutcome fo)
            {
                if (generation != _opSeq) return;                 // 已被重置/顶替
                if (_logoutReq != null) { FinishBusy(); return; } // 登出等待中：丢掉下行机会，只走上行 flush
                if (!IsAuthStillSame(auth)) { FinishBusy(); if (_state != "guest") SetState("stale_discarded"); return; }
                HandleReconcile(auth, why, fo);
            });
        }

        static void HandleReconcile(AuthSnap auth, string why, FetchOutcome fo)
        {
            long now = NowMs();
            _lastHttp = fo != null ? fo.Status : 0;
            if (fo == null) fo = new FetchOutcome { Kind = FetchKind.Transient, Err = "null_outcome" };
            if (fo.Kind == FetchKind.Unauthorized) { FinishBusy(); BlockAuth(auth, fo.Status, fo.Err); return; }
            if (fo.Kind == FetchKind.Forbidden) { FinishBusy(); _majorError = true; NoteError("forbidden", fo.Status); SetState("error", why); return; }
            if (fo.Kind == FetchKind.Transient)
            {
                FinishBusy();
                NoteError(fo.Err, fo.Status);
                SetState("backoff", why);
                long retryMs = NextTransientDelayMs();
                if (!_initialDone) _nextReconcileAtMs = now + retryMs;
                else _nextPeriodicAtMs = now + retryMs;
                Log("BACKOFF", "GET transient err=" + fo.Err + " http=" + fo.Status + " attempt=" + _transientFailures + " retryMs=" + retryMs + "（指数退避；本地档不动）");
                return;
            }
            if (fo.Kind == FetchKind.Rejected || fo.Kind == FetchKind.BadResponse)
            {
                FinishBusy();
                NoteError(fo.Err, fo.Status);
                SetState("error", why);
                ResetTransientBackoff();
                // 400/畸形：下个周期再试，不覆盖本地
                if (!_initialDone) _nextReconcileAtMs = now + RegularTickMs; else _nextPeriodicAtMs = now + RegularTickMs;
                return;
            }

            bool absent = fo.Kind == FetchKind.NotFound || IsReplyNoSave(fo.Reply) || IsReplyEmptySave(fo.Reply);
            D4BundleCapture local = D4CloudBundle.CaptureCore(auth.ProfileDir, auth.Pid, now);
            if (!local.Ok)
            {
                FinishBusy(); NoteError(local.ErrorCode, 0); SetState("backoff", why);
                if (!_initialDone) _nextReconcileAtMs = now + 1500; else _nextPeriodicAtMs = now + 1500;
                LogWarn("RECONCILE-LOCAL-READ", local.ErrorCode + " " + local.ErrorDetail);
                return;
            }
            bool hasLocal = local.FileCount > 0;
            _localHash = local.ContentHash; _hasLocalContent = hasLocal; _localHashInit = true; _lastChangeAtMs = now;
            _lastWireChars = local.Base64 != null ? local.Base64.Length : 0;

            if (absent)
            {
                if (!hasLocal)
                {
                    FinishBusy();
                    _initialDone = true; _pendingUpload = false;
                    ResetTransientBackoff();
                    try { AccountSessionController.NotifyCloudSaveHealthy(); } catch (Exception) { }
                    _nextPeriodicAtMs = now + PeriodicPullMs;
                    SetState(_marker == null ? "clean_empty" : "clean", why);
                    return;
                }
                // 云端无档（或已被删）⇒ 以本地为源首传 baseRev=0；若他机同时建档→409→再对账
                FinishBusy();
                StartUpload(auth, 0, "first-upload", _initialDone ? 1 : 0, null);
                return;
            }

            Saved4Reply rep = fo.Reply;
            if (!rep.sawFiles)
            {
                FinishBusy(); _unsupported = true; NoteError("malformed_cloud_reply", fo.Status); SetState("bad_response", why);
                return;
            }
            if (!rep.sawCore || string.IsNullOrEmpty(rep.coreB64))
            {
                FinishBusy(); _unsupported = true; _initialDone = true; NoteError("foreign_cloud_payload", fo.Status);
                SetState("foreign_cloud_payload", why);
                LogWarn("FOREIGN-PAYLOAD", "cloud files 无 " + CoreFileKey + "，不应用、不覆盖");
                return;
            }
            int cloudRev = rep.rev;
            if (cloudRev <= 0) { FinishBusy(); _unsupported = true; NoteError("bad_cloud_rev", fo.Status); SetState("bad_response", why); return; }
            D4BundleVerifyResult v = D4CloudBundle.UnpackAndVerify(rep.coreB64, D4CloudPolicy.BundleCore, auth.Pid);
            if (!v.Ok) { FinishBusy(); _unsupported = true; _initialDone = true; NoteError(v.ErrorCode, fo.Status); SetState("bad_cloud_bundle", why); LogWarn("VERIFY-FAIL", v.ErrorCode + " " + v.ErrorDetail); return; }
            D4BundleVerifyResult vr = null;
            if (rep.sawReplay && !string.IsNullOrEmpty(rep.replayB64))
            {
                vr = D4CloudBundle.UnpackAndVerify(rep.replayB64, D4CloudPolicy.BundleReplays, auth.Pid);
                if (!vr.Ok) { FinishBusy(); _unsupported = true; _initialDone = true; NoteError("replay_" + vr.ErrorCode, fo.Status); SetState("bad_cloud_bundle", why); LogWarn("VERIFY-REPLAY-FAIL", vr.ErrorCode); return; }
            }
            string cloudHash = v.Manifest.contentHash;
            if (!string.IsNullOrEmpty(rep.hash) && !string.Equals(rep.hash, cloudHash, StringComparison.Ordinal))
            {
                FinishBusy(); _unsupported = true; _initialDone = true; NoteError("server_hash_mismatch", fo.Status); SetState("bad_cloud_bundle", why); return;
            }

            CloudSyncMarker mk = ReadMarker(auth.BaseRoot, auth.Pid);
            _marker = mk; _markerLoaded = true;

            if (!hasLocal)
            {
                // 云端有档、本地空：应用（无本地可备份）
                BeginApplyActive(auth, why, "empty-local", v, vr, rep, cloudHash, now);
                return;
            }
            if (string.Equals(local.ContentHash, cloudHash, StringComparison.Ordinal))
            {
                // 内容一致：只对齐标记（含上次上传成功但 marker 未写的恢复）
                var m = new CloudSyncMarker
                {
                    pid = auth.Pid, rev = cloudRev, hash = cloudHash, format = "d4save", formatVersion = 1, bundle = "core",
                    fileCount = v.EntryCount, replayHash = vr != null ? vr.Manifest.contentHash : "", replayCount = vr != null ? vr.EntryCount : 0,
                    updatedAtMs = (long)Math.Round(rep.updatedAt), syncedAtMs = now,
                };
                WriteMarker(auth, m);
                FinishBusy();
                _initialDone = true; _pendingUpload = false; _unsupported = false; NoteError("");
                ResetTransientBackoff();
                try { AccountSessionController.NotifyCloudSaveHealthy(); } catch (Exception) { }
                _lastChangeAtMs = now; _nextPeriodicAtMs = now + PeriodicPullMs;
                SetState("clean", why);
                return;
            }
            if (mk == null)
            {
                // 无可用标记 + 云有档 + 本地有不同内容 ⇒ 先整份备份本地，再静默应用云端（不询问）
                BeginApplyActive(auth, why, "first-sync", v, vr, rep, cloudHash, now);
                return;
            }
            bool localDirty = !string.Equals(local.ContentHash, mk.hash, StringComparison.Ordinal);
            bool cloudNewer = cloudRev != mk.rev;
            if (localDirty && !cloudNewer)
            {
                // 仅本地新：以上次确认的 rev 上传（这里用刚 GET 到的 cloudRev，相同）
                FinishBusy();
                _initialDone = true;
                StartUpload(auth, cloudRev, "local-update", 0, null);
                return;
            }
            if (localDirty && cloudNewer)
            {
                // 真冲突：会话 371 口径 —— 已登入默认云端，不询问；先整份备份本地（含未上传进度）再应用并受控重启
                Log("CONFLICT", "localRev=" + mk.rev + " cloudRev=" + cloudRev + " ⇒ 自动云优先（先备份本地）");
                BeginApplyActive(auth, why, "conflict", v, vr, rep, cloudHash, now);
                return;
            }
            if (!localDirty && cloudNewer)
            {
                BeginApplyActive(auth, why, "cloud-newer", v, vr, rep, cloudHash, now);
                return;
            }
            // 本地不脏、rev 相同、hash 却不同：标记与实际不符（人工改盘/异常）⇒ 以云端为准前先备份本地
            LogWarn("RECONCILE", "标记 rev 相同但内容 hash 不同 ⇒ 备份本地后应用云端");
            BeginApplyActive(auth, why, "conflict", v, vr, rep, cloudHash, now);
        }

        // ============================================================ 上传（PUT）

        static string BuildPutBody(int baseRev, string contentHash, D4BundleCapture core, D4BundleCapture replays)
        {
            var files = LiveOpsJson.NewObject();
            var coreObj = LiveOpsJson.NewObject();
            coreObj.Set("b64", core.Base64);
            files.Set(CoreFileKey, coreObj);
            if (replays != null && replays.Ok && replays.FileCount > 0 && !string.IsNullOrEmpty(replays.Base64))
            {
                var robj = LiveOpsJson.NewObject();
                robj.Set("b64", replays.Base64);
                files.Set(ReplaysFileKey, robj);
            }
            var root = LiveOpsJson.NewObject();
            root.Set("baseRev", (long)baseRev);
            root.Set("hash", contentHash);
            root.Set("device", "d4-pc");
            root.Set("platform", "d4-windows");
            root.Set("files", files);
            return root.ToJson();
        }

        static D4BundleCapture BuildOptionalReplays(AuthSnap auth, string coreB64, long now)
        {
            int coreLen = coreB64 != null ? coreB64.Length : 0;
            int remaining = D4CloudPolicy.MaxWireChars - coreLen - 256; // 留 JSON 包装/字段余量
            if (remaining < 64) return null;
            D4BundleCapture r = D4CloudBundle.CaptureReplays(auth.ProfileDir, auth.Pid, now, remaining);
            if (r == null || !r.Ok || r.FileCount <= 0) return null;
            return r;
        }

        static void SendPut(AuthSnap auth, string url, string body, Action<CloudSaveHttpResponse> done)
        {
            int timeout = Math.Max(auth.TimeoutMs, 15000);
            if (timeout > 30000) timeout = 30000;
            // 与本地 d4_save.py / server.py 实际接线对齐：POST /__saved4（默认 op=put；200/409/400/413）。
            var req = new CloudSaveHttpRequest { Method = "POST", Url = url, Session = auth.Token, JsonBody = body, TimeoutMs = timeout };
            _transport.Send(req, done);
        }

        static void PutWithFallback(AuthSnap auth, string body, Action<CloudSaveHttpResponse> done)
        {
            // 实际服务端只支持 GET/POST（PUT → 405 method_not_allowed，见 d4_save.py handle）。先 POST；若遇到只收 PUT 的
            // 其他实现回 405，则回落一次 PUT（不改语义，body 原样）；400 且疑似缺 op 时补 `?op=put` 重试一次。
            SendPut(auth, auth.BaseUrl + Saved4Route, body, delegate(CloudSaveHttpResponse resp)
            {
                if (resp != null && resp.Status == 405)
                {
                    int timeout = Math.Max(auth.TimeoutMs, 15000); if (timeout > 30000) timeout = 30000;
                    var req = new CloudSaveHttpRequest { Method = "PUT", Url = auth.BaseUrl + Saved4Route, Session = auth.Token, JsonBody = body, TimeoutMs = timeout };
                    _transport.Send(req, done);
                    return;
                }
                if (resp != null && resp.Status == 400 && LooksLikeUnknownOp(resp.Status, resp.Body))
                {
                    SendPut(auth, auth.BaseUrl + Saved4Route + "?op=put", body, delegate(CloudSaveHttpResponse resp2) { done(resp2); });
                    return;
                }
                done(resp);
            });
        }

        static PutOutcome ClassifyPut(CloudSaveHttpResponse resp)
        {
            var o = new PutOutcome();
            if (resp == null) { o.Kind = PutKind.Transient; o.Err = "null_response"; return o; }
            o.Status = resp.Status;
            if (resp.Status == 0) { o.Kind = PutKind.Transient; o.Err = string.IsNullOrEmpty(resp.ErrorCode) ? "network" : resp.ErrorCode; return o; }
            if (resp.Status == 401) { o.Kind = PutKind.Unauthorized; o.Err = "unauthorized"; return o; }
            if (resp.Status == 403) { o.Kind = PutKind.Forbidden; o.Err = "forbidden"; return o; }
            if (resp.Status == 409) { o.Kind = PutKind.Conflict; o.Err = "conflict"; return o; }
            if (resp.Status >= 500 || resp.Status == 429 || resp.Status == 408) { o.Kind = PutKind.Transient; o.Err = "http_" + resp.Status; return o; }
            if (resp.Status != 200 && resp.Status != 201)
            {
                o.Kind = PutKind.Rejected; o.Err = ReadServerErr(resp.Body, "http_" + resp.Status); return o;
            }
            Saved4Reply rep; string perr;
            if (!TryParseSavedReply(resp.Body, out rep, out perr)) { o.Kind = PutKind.Transient; o.Err = perr ?? "malformed_response"; return o; }
            if (rep.rev > 0 && rep.ok) { o.Kind = PutKind.Ok; o.Rev = rep.rev; o.UpdatedAt = rep.updatedAt; return o; }
            if (rep.rev > 0 && string.IsNullOrEmpty(rep.code) && string.IsNullOrEmpty(rep.err) && resp.Status == 200)
            {
                // 有的实现成功回包不带 ok:true，只带 rev/size
                o.Kind = PutKind.Ok; o.Rev = rep.rev; o.UpdatedAt = rep.updatedAt; return o;
            }
            if (rep.err == "conflict" || rep.code == "conflict" || rep.code == "baseRev_stale")
            {
                o.Kind = PutKind.Conflict; o.Err = "conflict"; return o;
            }
            o.Kind = PutKind.Rejected; o.Err = string.IsNullOrEmpty(rep.code) ? (string.IsNullOrEmpty(rep.err) ? "put_rejected" : rep.err) : rep.code;
            return o;
        }

        /// <summary>上传当前核心快照（+预算内回放）。回调 code：0 成功 · 1 冲突 · 2 瞬态失败 · 3 鉴权失败 · 4 非瞬态拒绝/本地读失败。</summary>
        static void StartUpload(AuthSnap auth, int baseRev, string why, int flags, Action<int> done)
        {
            if (_busy) { if (done != null) done(2); return; }
            long now = NowMs();
            D4BundleCapture core = D4CloudBundle.CaptureCore(auth.ProfileDir, auth.Pid, now);
            if (!core.Ok) { NoteError(core.ErrorCode, 0); _nextUploadAtMs = now + FastDebounceMs; if (done != null) done(2); return; }
            if (core.FileCount == 0 || string.IsNullOrEmpty(core.Base64)) { if (done != null) done(4); return; }
            if (core.Base64.Length > D4CloudPolicy.MaxWireChars)
            {
                _majorError = true; NoteError("core_too_large", 0); SetState("core_too_large", why);
                LogWarn("CORE-TOO-LARGE", "wireChars=" + core.Base64.Length + " budget=" + D4CloudPolicy.MaxWireChars + "（不截断核心进度）");
                if (done != null) done(4);
                return;
            }
            D4BundleCapture replays = BuildOptionalReplays(auth, core.Base64, now);
            string body = BuildPutBody(baseRev, core.ContentHash, core, replays);
            int wire = core.Base64.Length + (replays != null ? replays.Base64.Length : 0);
            _lastWireChars = wire;
            _busy = true; _opKind = "upload"; int op = ++_opSeq;
            _lastAction = why;
            SetState("uploading", why);
            string snapshotHash = core.ContentHash;
            int snapshotFiles = core.FileCount;
            string replayHash = replays != null ? replays.ContentHash : "";
            int replayCount = replays != null ? replays.FileCount : 0;
            int baseRevUsed = baseRev;
            PutWithFallback(auth, body, delegate(CloudSaveHttpResponse resp)
            {
                if (op != _opSeq) return;
                if (!IsAuthStillSame(auth))
                {
                    FinishBusy();
                    if (done != null) done(3);
                    return;
                }
                PutOutcome po = ClassifyPut(resp);
                long t = NowMs();
                _lastHttp = po.Status;
                if (po.Kind == PutKind.Ok)
                {
                    var m = new CloudSyncMarker
                    {
                        pid = auth.Pid, rev = po.Rev, hash = snapshotHash, format = "d4save", formatVersion = 1, bundle = "core",
                        fileCount = snapshotFiles, replayHash = replayHash, replayCount = replayCount,
                        updatedAtMs = (long)Math.Round(po.UpdatedAt), syncedAtMs = t,
                    };
                    WriteMarker(auth, m);
                    FinishBusy();
                    _initialDone = true; _pendingUpload = false; _unsupported = false; _majorError = false; NoteError("");
                    ResetTransientBackoff();
                    try { AccountSessionController.NotifyCloudSaveHealthy(); } catch (Exception) { }
                    _lastUploadAtMs = t; _lastChangeAtMs = t; _nextUploadAtMs = 0; _nextPeriodicAtMs = t + PeriodicPullMs;
                    // 不把当前本地 hash 强行改写成快照 hash：上传期间若又有写入，下个扫描会看到差异并保持 dirty。
                    _scanWanted = true; _nextScanAtMs = 0;
                    SetState("clean", why);
                    Log("UPLOAD", why + " ⇒ rev=" + po.Rev + " coreHash=" + Hash8(snapshotHash) + " wireChars=" + wire + " replays=" + replayCount);
                    if (done != null) done(0);
                    return;
                }
                FinishBusy();
                if (po.Kind == PutKind.Conflict)
                {
                    ResetTransientBackoff();
                    NoteError("conflict", po.Status);
                    _initialDone = false; _nextReconcileAtMs = t + 300; _pendingUpload = true;
                    SetState("reconciling", "409");
                    Log("CONFLICT", why + " PUT 409（云端已被别处更新）baseRev=" + baseRevUsed + " ⇒ 转对账，不原地重试");
                    if (done != null) done(1);
                    return;
                }
                if (po.Kind == PutKind.Unauthorized) { BlockAuth(auth, po.Status, po.Err); if (done != null) done(3); return; }
                if (po.Kind == PutKind.Forbidden) { _majorError = true; NoteError("forbidden", po.Status); SetState("error", why); if (done != null) done(4); return; }
                if (po.Kind == PutKind.Transient)
                {
                    long retryMs = NextTransientDelayMs();
                    NoteError(po.Err, po.Status); _pendingUpload = true; _nextUploadAtMs = t + retryMs;
                    if (!_initialDone) _nextReconcileAtMs = t + retryMs;
                    SetState("backoff", why);
                    LogWarn("UPLOAD-BACKOFF", why + " err=" + po.Err + " http=" + po.Status + " attempt=" + _transientFailures + " retryMs=" + retryMs + "（本地 dirty 保留）");
                    if (done != null) done(2);
                    return;
                }
                // Rejected：超限/参数等非瞬态；保持本地，较长时间后再试（避免每拍撞）
                _majorError = true; NoteError(po.Err, po.Status); _pendingUpload = true;
                SetState(po.Err == "too_large" || po.Err == "payload_too_large" || po.Err == "core_too_large" || po.Err == "save_too_large" ? "core_too_large" : "error", why);
                LogWarn("UPLOAD-REJECTED", why + " err=" + po.Err + " http=" + po.Status);
                if (done != null) done(4);
            });
        }

        static string Hash8(string h) { return string.IsNullOrEmpty(h) ? "" : h.Substring(0, Math.Min(8, h.Length)); }

        // ============================================================ 应用云档到活动账号（待重启） / 启动极早落地

        static void BeginApplyActive(AuthSnap auth, string why, string backupKind, D4BundleVerifyResult core, D4BundleVerifyResult replays, Saved4Reply rep, string cloudHash, long now)
        {
            // 注意：调用时 _busy=true（对账操作在途）；出错路径统一 FinishBusy。
            string backupFull = "";
            try
            {
                if (Directory.Exists(auth.ProfileDir) && Directory.GetFiles(auth.ProfileDir, "*", SearchOption.AllDirectories).Length > 0)
                {
                    backupFull = BackupLocalZip(auth.ProfileDir, auth.BaseRoot, auth.Pid, backupKind, _localHash, now);
                    if (!string.IsNullOrEmpty(backupFull)) { _lastBackupName = Path.GetFileName(backupFull); Log("BACKUP", backupKind + " ⇒ " + _lastBackupName); }
                }
            }
            catch (Exception e)
            {
                FinishBusy(); NoteError("backup_failed", 0); SetState("backoff", why); _nextPeriodicAtMs = now + RegularTickMs; _initialDone = true;
                LogWarn("BACKUP-FAIL", backupKind + " " + e.GetType().Name + " ⇒ 不应用云端，保持本地");
                return;
            }
            string opId = DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string stageDir = Path.Combine(StageRoot(auth.BaseRoot, auth.Pid), opId);
            string stageErr;
            if (!StageVerifiedFiles(stageDir, core, replays, out stageErr))
            {
                FinishBusy(); NoteError("stage_failed", 0); SetState("backoff", why); _nextPeriodicAtMs = now + RegularTickMs; _initialDone = true;
                LogWarn("STAGE-FAIL", stageErr ?? "");
                return;
            }
            var p = new CloudPendingApply
            {
                opId = opId, pid = auth.Pid, targetKey = auth.Key, toRev = rep.rev, contentHash = cloudHash,
                replayHash = replays != null ? replays.Manifest.contentHash : "", createdAtMs = now,
                backupPath = backupFull, stageDir = stageDir, coreBase64 = rep.coreB64 ?? "", replayBase64 = replays != null ? (rep.replayB64 ?? "") : "",
            };
            try { AtomicWriteText(PendingPath(auth.BaseRoot, auth.Pid), JsonUtility.ToJson(p, false)); }
            catch (Exception e)
            {
                FinishBusy(); NoteError("pending_write_failed", 0); SetState("backoff", why); _nextPeriodicAtMs = now + RegularTickMs; _initialDone = true;
                LogWarn("PENDING-WRITE-FAIL", e.GetType().Name);
                return;
            }
            FinishBusy();
            SetState("applying_pending_restart", why);
            _initialDone = true; _pendingUpload = false;
            _suppressAutoSync = true; _suppressExitFlush = true;   // 旧进程在 pending 落地前不再自动同步/退出冲刷
            Log("APPLY-PENDING", why + " ⇒ rev=" + rep.rev + " hash=" + Hash8(cloudHash) + " replays=" + (replays != null ? replays.EntryCount : 0) + " ⇒ 受控重启");
            if (_injected || Application.isEditor)
            {
                // 自检/Editor：不真重启；由测试显式调 ApplyPendingOnBoot 模拟新进程（成功后会清 _suppressAutoSync）。
                return;
            }
            // 真实 Player：旧进程停止一切同步/退出冲刷，拉起新实例后退出；pending 由新进程极早落地。
            try
            {
                string reason;
                bool ok = AccountRestart.TryRelaunch(out reason);
                Log("RESTART", "apply cloud ⇒ relaunch ok=" + ok + " reason=" + (reason ?? ""));
            }
            catch (Exception e) { LogWarn("RESTART", e.GetType().Name); }
            try { AccountRestart.QuitOldInstance(); } catch (Exception) { }
        }

        static bool WriteFileUnder(string root, string rel, byte[] data)
        {
            if (!D4CloudPolicy.IsSafeRelativePath(rel)) return false;
            string full = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            string rootFull = Path.GetFullPath(root);
            string fullCheck = Path.GetFullPath(full);
            if (!fullCheck.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase)) return false;
            string dir = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(full, data ?? new byte[0]);
            return true;
        }

        static bool StageVerifiedFiles(string stageDir, D4BundleVerifyResult core, D4BundleVerifyResult replays, out string err)
        {
            err = "";
            try
            {
                string coreDir = Path.Combine(stageDir, "core");
                foreach (KeyValuePair<string, byte[]> kv in core.Files)
                    if (!WriteFileUnder(coreDir, kv.Key, kv.Value)) { err = "stage_path_invalid"; return false; }
                if (replays != null && replays.Files.Count > 0)
                {
                    string rDir = Path.Combine(stageDir, "replays");
                    foreach (KeyValuePair<string, byte[]> kv in replays.Files)
                        if (!WriteFileUnder(rDir, kv.Key, kv.Value)) { err = "stage_replay_path_invalid"; return false; }
                }
                return true;
            }
            catch (Exception e) { err = e.GetType().Name; return false; }
        }

        /// <summary>
        /// 重启后、任何 store 读档之前调用（真实 Player 由 SubsystemRegistration 钩子自动调；Editor 自检手动调模拟新进程）。
        /// 纯本地文件 IO、零网络：重新校验 pending 内保存的原始包 → 原子替换受管核心文件 + 合并可选回放 → 写 marker → 清 pending/stage。
        /// 返回 true = 有一个待应用事务且已成功落地；无 pending 返回 false。失败则尽量从备份恢复并保留原 marker。
        /// </summary>
        public static bool ApplyPendingOnBoot(string activeProfileDir, string activeAccountPid)
        {
            if (!AccountIdentityStore.ValidPid(activeAccountPid)) return false;
            string baseRoot = _injected ? _testBaseRoot : AccountIdentityStore.RootDir;
            string pp = PendingPath(baseRoot, activeAccountPid);
            if (!File.Exists(pp)) return false;
            CloudPendingApply p = null;
            try { p = JsonUtility.FromJson<CloudPendingApply>(File.ReadAllText(pp, Encoding.UTF8)); }
            catch (Exception e) { LogWarn("APPLY-BOOT", "pending 读取失败 " + e.GetType().Name); return false; }
            if (p == null || p.schema != 1 || p.pid != activeAccountPid || p.targetKey != "acct-" + activeAccountPid)
            {
                LogWarn("APPLY-BOOT", "pending 校验失败（pid/key 不匹配）⇒ 不应用");
                return false;
            }
            D4BundleVerifyResult core = D4CloudBundle.UnpackAndVerify(p.coreBase64, D4CloudPolicy.BundleCore, activeAccountPid);
            if (!core.Ok || !string.Equals(core.Manifest.contentHash, p.contentHash, StringComparison.Ordinal))
            {
                LogWarn("APPLY-BOOT", "pending 核心包复核失败 " + (core != null ? core.ErrorCode : "null") + " ⇒ 保持本地/备份");
                return false;
            }
            D4BundleVerifyResult replays = null;
            if (!string.IsNullOrEmpty(p.replayBase64))
            {
                replays = D4CloudBundle.UnpackAndVerify(p.replayBase64, D4CloudPolicy.BundleReplays, activeAccountPid);
                if (!replays.Ok || !string.Equals(replays.Manifest.contentHash, p.replayHash, StringComparison.Ordinal))
                {
                    LogWarn("APPLY-BOOT", "pending 回放包复核失败 ⇒ 本次只应用核心包");
                    replays = null;
                }
            }
            string replacedDir = Path.Combine(CloudWorkDir(baseRoot, activeAccountPid), "replaced", p.opId ?? "op");
            string aerr;
            if (!ApplyVerifiedToDirectory(activeProfileDir, activeAccountPid, core, replays, replacedDir, out aerr))
            {
                LogWarn("APPLY-BOOT-FAIL", aerr ?? "apply_failed");
                if (!string.IsNullOrEmpty(p.backupPath) && File.Exists(p.backupPath)) { try { RestoreBackupZip(p.backupPath, activeProfileDir); Log("APPLY-BOOT-ROLLBACK", "已从备份恢复"); } catch (Exception e) { LogWarn("APPLY-BOOT-ROLLBACK-FAIL", e.GetType().Name); } }
                return false;
            }
            var m = new CloudSyncMarker
            {
                pid = activeAccountPid, rev = p.toRev, hash = p.contentHash, format = "d4save", formatVersion = 1, bundle = "core",
                fileCount = core.EntryCount, replayHash = replays != null ? replays.Manifest.contentHash : "", replayCount = replays != null ? replays.EntryCount : 0,
                updatedAtMs = p.createdAtMs, syncedAtMs = NowMs(),
            };
            try { AtomicWriteText(MarkerPath(baseRoot, activeAccountPid), JsonUtility.ToJson(m, false)); } catch (Exception e) { LogWarn("APPLY-BOOT-MARKER-FAIL", e.GetType().Name); return false; }
            _marker = m; _markerLoaded = true; _lastSyncedRev = m.rev; _lastSyncedHash = m.hash; _lastSyncUtcMs = m.syncedAtMs;
            try { File.Delete(pp); } catch (Exception) { }
            try { if (!string.IsNullOrEmpty(p.stageDir) && Directory.Exists(p.stageDir)) Directory.Delete(p.stageDir, true); } catch (Exception) { }
            try { if (Directory.Exists(replacedDir)) Directory.Delete(replacedDir, true); } catch (Exception) { }
            _initialDone = true; _pendingUpload = false; _suppressAutoSync = false; _suppressExitFlush = false; _scanWanted = true; _nextScanAtMs = 0; _nextPeriodicAtMs = NowMs() + PeriodicPullMs;
            SetState("clean", "applied-on-boot");
            Log("APPLIED", "rev=" + m.rev + " hash=" + Hash8(m.hash) + " files=" + core.EntryCount + " replays=" + (replays != null ? replays.EntryCount : 0));
            return true;
        }

        static bool ApplyVerifiedToDirectory(string profileDir, string pid, D4BundleVerifyResult core, D4BundleVerifyResult replays, string replacedDir, out string err)
        {
            err = "";
            if (!core.Ok) { err = "core_not_ok"; return false; }
            if (string.IsNullOrEmpty(profileDir)) { err = "no_profile_dir"; return false; }
            var touched = new List<string>();      // 目标相对路径（本次写过/删过的核心文件）——失败时回滚
            var removedOld = new List<string>();
            try
            {
                Directory.CreateDirectory(profileDir);
                List<string> oldManaged = D4CloudPolicy.EnumerateCoreFiles(profileDir);
                var incoming = new HashSet<string>(core.Files.Keys, StringComparer.Ordinal);
                // 1) 旧受管核心文件：全部先保存到 replacedDir（回滚副本）；不在新快照里的稍后移出受管集合
                foreach (string rel in oldManaged)
                {
                    string full = Path.Combine(profileDir, rel.Replace('/', Path.DirectorySeparatorChar));
                    string keep = Path.Combine(replacedDir, rel.Replace('/', Path.DirectorySeparatorChar));
                    string kd = Path.GetDirectoryName(keep);
                    if (!string.IsNullOrEmpty(kd)) Directory.CreateDirectory(kd);
                    if (File.Exists(full)) File.Copy(full, keep, true);
                }
                // 2) 原子写新核心文件
                foreach (KeyValuePair<string, byte[]> kv in core.Files)
                {
                    if (!D4CloudPolicy.IsManagedCoreRelative(kv.Key)) { err = "not_allowed:" + kv.Key; throw new InvalidDataException(err); }
                    string full = Path.Combine(profileDir, kv.Key.Replace('/', Path.DirectorySeparatorChar));
                    bool existedBefore = File.Exists(full);
                    AtomicWriteBytes(full, kv.Value);
                    touched.Add(kv.Key + (existedBefore ? "" : "\u0001new"));
                }
                // 3) 删除旧受管但不在新快照里的文件（已备份于 replacedDir）；非受管（设备设置/网络/被排除文件）一律不碰
                foreach (string rel in oldManaged)
                {
                    if (incoming.Contains(rel)) continue;
                    string full = Path.Combine(profileDir, rel.Replace('/', Path.DirectorySeparatorChar));
                    try { if (File.Exists(full)) { File.Delete(full); removedOld.Add(rel); } } catch (Exception) { }
                }
                // 4) 回放可选：只增/覆盖快照里的（合并语义，不删本机其它回放；新→旧上限 50 由 ReplayStore 读取时自己修剪）
                if (replays != null && replays.Ok)
                {
                    foreach (KeyValuePair<string, byte[]> kv in replays.Files)
                    {
                        if (!D4CloudPolicy.IsManagedReplayRelative(kv.Key)) { err = "replay_not_allowed"; throw new InvalidDataException(err); }
                        string full = Path.Combine(profileDir, kv.Key.Replace('/', Path.DirectorySeparatorChar));
                        string keep = Path.Combine(replacedDir, kv.Key.Replace('/', Path.DirectorySeparatorChar));
                        string kd = Path.GetDirectoryName(keep);
                        if (!string.IsNullOrEmpty(kd)) Directory.CreateDirectory(kd);
                        bool existed = File.Exists(full);
                        if (existed) File.Copy(full, keep, true);
                        AtomicWriteBytes(full, kv.Value);
                        touched.Add(kv.Key + (existed ? "" : "\u0001new"));
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                err = e.GetType().Name + ":" + (e.Message ?? "");
                // 回滚：恢复 replacedDir 中保存的旧文件；删除本次新增且原先不存在的文件
                try
                {
                    for (int i = touched.Count - 1; i >= 0; i--)
                    {
                        bool isNew = touched[i].EndsWith("\u0001new", StringComparison.Ordinal);
                        string rel = isNew ? touched[i].Substring(0, touched[i].Length - 4) : touched[i];
                        string full = Path.Combine(profileDir, rel.Replace('/', Path.DirectorySeparatorChar));
                        string keep = Path.Combine(replacedDir, rel.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(keep)) { try { File.Copy(keep, full, true); } catch (Exception) { } }
                        else if (isNew) { try { if (File.Exists(full)) File.Delete(full); } catch (Exception) { } }
                    }
                    for (int i = removedOld.Count - 1; i >= 0; i--)
                    {
                        string rel = removedOld[i];
                        string full = Path.Combine(profileDir, rel.Replace('/', Path.DirectorySeparatorChar));
                        string keep = Path.Combine(replacedDir, rel.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(keep) && !File.Exists(full)) { try { Directory.CreateDirectory(Path.GetDirectoryName(full)); File.Copy(keep, full, true); } catch (Exception) { } }
                    }
                }
                catch (Exception) { }
                return false;
            }
        }

        // ============================================================ 本地备份（zip 到 profile 外私有目录）

        static string BackupKindPrefix(string kind)
        {
            if (kind == "first") return "local_backup_first_";
            if (kind == "conflict") return "local_backup_conflict_";
            if (kind == "cloud") return "cloud_backup_";
            return "local_backup_" + (string.IsNullOrEmpty(kind) ? "manual" : kind) + "_";
        }

        /// <summary>把 profileDir 当前全部文件打成 zip 备份（⛔ 在 cloud/&lt;pid&gt;/backups/，不在 profile 内，永不上传）。失败抛异常由调用方决定中止。</summary>
        static string BackupLocalZip(string profileDir, string baseRoot, string pid, string kind, string localHash, long now)
        {
            if (string.IsNullOrEmpty(profileDir) || !Directory.Exists(profileDir)) return "";
            var files = new List<string>(Directory.GetFiles(profileDir, "*", SearchOption.AllDirectories));
            if (files.Count == 0) return "";
            string dir = BackupsDir(baseRoot, pid);
            Directory.CreateDirectory(dir);
            string hash8 = string.IsNullOrEmpty(localHash) ? "x" : localHash.Substring(0, Math.Min(8, localHash.Length));
            string prefix = BackupKindPrefix(kind);
            if (kind == "first" || kind == "conflict")
            {
                string pat = prefix + hash8 + "_*.zip";
                string[] existing = Directory.GetFiles(dir, pat);
                if (existing.Length > 0) return existing[0];   // 同内容已备份过 ⇒ 幂等复用
            }
            string name = prefix + hash8 + "_" + now.ToString(CultureInfo.InvariantCulture) + ".zip";
            string fullOut = Path.Combine(dir, name);
            string tmp = fullOut + ".tmp";
            string rootFull = Path.GetFullPath(profileDir);
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create, false, new UTF8Encoding(false)))
            {
                foreach (string f in files)
                {
                    string rel = f.Substring(rootFull.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
                    if (!D4CloudPolicy.IsSafeRelativePath(rel)) continue;
                    ZipArchiveEntry e = zip.CreateEntry(rel, System.IO.Compression.CompressionLevel.Optimal);
                    byte[] data = File.ReadAllBytes(f);
                    using (Stream s = e.Open()) { if (data.Length > 0) s.Write(data, 0, data.Length); }
                }
            }
            if (File.Exists(fullOut)) File.Delete(fullOut);
            File.Move(tmp, fullOut);
            return fullOut;
        }

        static void RestoreBackupZip(string backupPath, string profileDir)
        {
            if (!File.Exists(backupPath)) return;
            Directory.CreateDirectory(profileDir);
            using (var fs = new FileStream(backupPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read, false, new UTF8Encoding(false)))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    if (!D4CloudPolicy.IsSafeRelativePath(e.FullName)) continue;
                    string full = Path.Combine(profileDir, e.FullName.Replace('/', Path.DirectorySeparatorChar));
                    string dir = Path.GetDirectoryName(full);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    using (Stream src = e.Open())
                    using (var ms = new MemoryStream())
                    {
                        src.CopyTo(ms);
                        File.WriteAllBytes(full, ms.ToArray());
                    }
                }
            }
        }

        // ============================================================ 登录前预取（Settings 在 AcceptLogin 之前调）

        /// <summary>
        /// 登录成功回调（主线程）→ 在 AcceptLogin 前预取新 pid 云档。完成回调一定在主线程且恰一次。
        /// · 同账号/同 pid 已登录：CanSwitch=true（不预取，走热刷新）。
        /// · 无档(404/200 exists:false/rev0)：CanSwitch=true，不创建内容、不复制 guest（返回 CloudHadSave=false）。
        /// · 有档：校验→stage→（目标已有本地则先备份）→写入尚未激活的 profiles/acct-&lt;pid&gt;→写 marker→CanSwitch=true。
        /// · 网络/5xx/401/403/坏 JSON/坏包/外来载荷/备份写失败：CanSwitch=false（调用方必须回滚本次新云会话，保持原身份原档）。
        /// </summary>
        public static void PrepareLoginSwitch(SocialCloudResult r, Action<AccountCloudLoginPlan> done)
        {
            var plan = new AccountCloudLoginPlan();
            Action<AccountCloudLoginPlan> deliver = delegate(AccountCloudLoginPlan p)
            {
                try { if (done != null) done(p); }
                catch (Exception e) { LogWarn("PREPARE-CALLBACK-ERR", e.GetType().Name); }
            };
            try
            {
                if (r == null || !r.Success || r.IsGuest) { plan.ErrorCode = "not_account_login"; plan.ErrorMessage = "不是注册账号登录"; deliver(plan); return; }
                string pid = r.Pid ?? "";
                if (!AccountIdentityStore.ValidPid(pid)) { plan.ErrorCode = "bad_pid"; plan.ErrorMessage = "服务器没有返回有效账号 ID"; deliver(plan); return; }
                // 同一产品账号热刷新：无需预取，不下载不覆盖。
                if (!_injected && AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pid)
                {
                    plan.CanSwitch = true; deliver(plan); return;
                }
                // 云同步配置关闭/不可用：账号登录不依赖云存档；放行切档为本地账号态（后续会话可用时补同步）。
                AuthSnap auth = new AuthSnap();
                if (_injected)
                {
                    if (string.IsNullOrEmpty(_testBaseUrl) || string.IsNullOrEmpty(_testToken) || _testGuest || _testPid != pid)
                    { plan.ErrorCode = "no_test_session"; plan.ErrorMessage = "测试会话不可用"; deliver(plan); return; }
                    auth.Pid = pid; auth.Token = _testToken; auth.BaseUrl = _testBaseUrl.TrimEnd('/'); auth.Key = "acct-" + pid;
                    auth.BaseRoot = _testBaseRoot ?? ""; auth.ProfileDir = AccountIdentityStore.ProfileDirForKey(auth.BaseRoot, auth.Key); auth.TimeoutMs = 8000;
                }
                else
                {
                    string token, tpid, tname, texp;
                    if (!SocialCloudRuntime.ExportSessionForVault(out token, out tpid, out tname, out texp) || tpid != pid || string.IsNullOrEmpty(token))
                    { plan.ErrorCode = "no_session"; plan.ErrorMessage = "尚未拿到云端会话，无法读取云存档"; deliver(plan); return; }
                    SocialCloudConfig cfg = SocialCloudConfig.FromEnvironment();
                    if (cfg == null || !cfg.Enabled || string.IsNullOrEmpty(cfg.BaseUrl))
                    {
                        // 显式关闭云 / 配置不可用：允许本地账号登录（不读取不覆盖云档），后续开启后按普通对账。
                        plan.CanSwitch = true; deliver(plan); return;
                    }
                    auth.Pid = pid; auth.Token = token; auth.BaseUrl = cfg.BaseUrl.TrimEnd('/'); auth.Key = "acct-" + pid;
                    auth.BaseRoot = AccountIdentityStore.RootDir;
                    auth.ProfileDir = AccountIdentityStore.ProfileDirForKey(auth.BaseRoot, auth.Key);
                    auth.TimeoutMs = cfg.TimeoutMs > 0 ? cfg.TimeoutMs : 8000;
                    if (string.IsNullOrEmpty(auth.ProfileDir)) { plan.ErrorCode = "bad_profile_path"; plan.ErrorMessage = "账号存档路径不可用"; deliver(plan); return; }
                }

                FetchSaved(auth, delegate(FetchOutcome fo) { HandlePrepareFetch(auth, fo, plan, deliver); });
            }
            catch (Exception e)
            {
                plan.CanSwitch = false; plan.ErrorCode = "exception:" + e.GetType().Name; plan.ErrorMessage = "读取云存档异常，已保持原身份";
                deliver(plan);
            }
        }

        static string LoginErrText(string code)
        {
            switch (code ?? "")
            {
                case "cloud_unreachable": return "暂时连不上云端存档，请检查网络后重试（账号未切换）";
                case "unauthorized": case "forbidden": return "云端登录已失效，请重新登录（账号未切换）";
                case "bad_cloud_bundle": case "foreign_cloud_payload": case "bad_response": case "malformed_cloud_reply": return "云端存档格式异常，未切换账号、未改动本地档";
                case "backup_failed": return "无法备份本机旧档，已中止读取云存档（账号未切换）";
                case "apply_failed": return "写入账号存档失败，已中止切换（原身份原档保持）";
                default: return "云存档暂不可用，请稍后重试（账号未切换）";
            }
        }

        static void HandlePrepareFetch(AuthSnap auth, FetchOutcome fo, AccountCloudLoginPlan plan, Action<AccountCloudLoginPlan> deliver)
        {
            try
            {
                if (fo == null) fo = new FetchOutcome { Kind = FetchKind.Transient, Err = "null" };
                if (fo.Kind == FetchKind.Transient) { plan.ErrorCode = "cloud_unreachable"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); LogWarn("PREPARE", "GET transient err=" + fo.Err + " http=" + fo.Status + " ⇒ 不切档"); deliver(plan); return; }
                if (fo.Kind == FetchKind.Unauthorized || fo.Kind == FetchKind.Forbidden) { plan.ErrorCode = fo.Kind == FetchKind.Unauthorized ? "unauthorized" : "forbidden"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); deliver(plan); return; }
                if (fo.Kind == FetchKind.Rejected || fo.Kind == FetchKind.BadResponse) { plan.ErrorCode = "bad_response"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); deliver(plan); return; }

                long now = NowMs();
                bool absent = fo.Kind == FetchKind.NotFound || IsReplyNoSave(fo.Reply) || IsReplyEmptySave(fo.Reply);
                string targetDir = auth.ProfileDir;
                if (absent)
                {
                    // 不创建目录、不写入、绝不从 guest 复制任何内容；目标若已有本机旧档则原样保留（重启后由对账上传/合并）。
                    plan.CanSwitch = true; plan.CloudHadSave = false; plan.AppliedCloud = false;
                    D4BundleCapture old = Directory.Exists(targetDir) ? D4CloudBundle.CaptureCore(targetDir, auth.Pid, now) : null;
                    plan.TargetHadLocalContent = old != null && old.Ok && old.FileCount > 0;
                    Log("PREPARE", "pid=" + auth.Pid + " 云端无档 ⇒ 放行切档（目标本地已有内容=" + plan.TargetHadLocalContent + "；不种子/不复制 guest）");
                    deliver(plan);
                    return;
                }
                Saved4Reply rep = fo.Reply;
                if (!rep.sawFiles) { plan.ErrorCode = "malformed_cloud_reply"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); deliver(plan); return; }
                if (!rep.sawCore || string.IsNullOrEmpty(rep.coreB64)) { plan.ErrorCode = "foreign_cloud_payload"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); LogWarn("PREPARE", "云端包无 D4 核心载荷 ⇒ 拒绝切档、不覆盖"); deliver(plan); return; }
                if (rep.rev <= 0) { plan.ErrorCode = "bad_response"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); deliver(plan); return; }
                D4BundleVerifyResult v = D4CloudBundle.UnpackAndVerify(rep.coreB64, D4CloudPolicy.BundleCore, auth.Pid);
                if (!v.Ok) { plan.ErrorCode = "bad_cloud_bundle"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); LogWarn("PREPARE", "核心包校验失败 " + v.ErrorCode + " ⇒ 不切档"); deliver(plan); return; }
                D4BundleVerifyResult vr = null;
                if (rep.sawReplay && !string.IsNullOrEmpty(rep.replayB64))
                {
                    vr = D4CloudBundle.UnpackAndVerify(rep.replayB64, D4CloudPolicy.BundleReplays, auth.Pid);
                    if (!vr.Ok) { plan.ErrorCode = "bad_cloud_bundle"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); LogWarn("PREPARE", "回放包校验失败 ⇒ 不切档"); deliver(plan); return; }
                }
                string cloudHash = v.Manifest.contentHash;
                if (!string.IsNullOrEmpty(rep.hash) && !string.Equals(rep.hash, cloudHash, StringComparison.Ordinal)) { plan.ErrorCode = "bad_cloud_bundle"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); deliver(plan); return; }

                // 目标目录已有内容：先备份（local_backup_first_*；同名同 hash 已有则复用）
                D4BundleCapture local = Directory.Exists(targetDir) ? D4CloudBundle.CaptureCore(targetDir, auth.Pid, now) : null;
                plan.TargetHadLocalContent = local != null && local.Ok && local.FileCount > 0;
                string backupFull = "";
                if (plan.TargetHadLocalContent)
                {
                    try { backupFull = BackupLocalZip(targetDir, auth.BaseRoot, auth.Pid, "first", local.ContentHash, now); _lastBackupName = string.IsNullOrEmpty(backupFull) ? "" : Path.GetFileName(backupFull); }
                    catch (Exception e) { plan.ErrorCode = "backup_failed"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); LogWarn("PREPARE", "备份目标旧本地档失败 " + e.GetType().Name + " ⇒ 不切档"); deliver(plan); return; }
                    Log("BACKUP", "first（登录预取目标已有本地档）⇒ " + _lastBackupName);
                }
                string opId = "prep-" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string stageDir = Path.Combine(StageRoot(auth.BaseRoot, auth.Pid), opId);
                string serr;
                if (!StageVerifiedFiles(stageDir, v, vr, out serr)) { plan.ErrorCode = "apply_failed"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); LogWarn("PREPARE", "stage 写失败 " + (serr ?? "")); deliver(plan); return; }
                string replacedDir = Path.Combine(CloudWorkDir(auth.BaseRoot, auth.Pid), "replaced", opId);
                string aerr;
                if (!ApplyVerifiedToDirectory(targetDir, auth.Pid, v, vr, replacedDir, out aerr))
                {
                    plan.ErrorCode = "apply_failed"; plan.ErrorMessage = LoginErrText(plan.ErrorCode);
                    LogWarn("PREPARE", "写入目标 profile 失败 " + (aerr ?? ""));
                    // 尽量把目标目录恢复原样：若原先不存在则删除新建的空/残目录（只删我们建的受管文件；不删用户原档）
                    if (!plan.TargetHadLocalContent) { try { if (Directory.Exists(targetDir) && Directory.GetFiles(targetDir, "*", SearchOption.AllDirectories).Length == 0) Directory.Delete(targetDir, true); } catch (Exception) { } }
                    deliver(plan); return;
                }
                try
                {
                    var m = new CloudSyncMarker
                    {
                        pid = auth.Pid, rev = rep.rev, hash = cloudHash, format = "d4save", formatVersion = 1, bundle = "core",
                        fileCount = v.EntryCount, replayHash = vr != null ? vr.Manifest.contentHash : "", replayCount = vr != null ? vr.EntryCount : 0,
                        updatedAtMs = (long)Math.Round(rep.updatedAt), syncedAtMs = now,
                    };
                    AtomicWriteText(MarkerPath(auth.BaseRoot, auth.Pid), JsonUtility.ToJson(m, false));
                }
                catch (Exception e)
                {
                    plan.ErrorCode = "apply_failed"; plan.ErrorMessage = LoginErrText(plan.ErrorCode); LogWarn("PREPARE", "marker 写失败 " + e.GetType().Name);
                    // marker 写失败：数据已落地但不切档；用备份恢复目标旧内容（若有），新号则清掉受管副本
                    try { if (!string.IsNullOrEmpty(backupFull) && File.Exists(backupFull)) RestoreBackupZip(backupFull, targetDir); else if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true); } catch (Exception) { }
                    deliver(plan); return;
                }
                try { if (Directory.Exists(stageDir)) Directory.Delete(stageDir, true); } catch (Exception) { }
                try { if (Directory.Exists(replacedDir)) Directory.Delete(replacedDir, true); } catch (Exception) { }
                plan.CanSwitch = true; plan.CloudHadSave = true; plan.AppliedCloud = true; plan.Rev = rep.rev; plan.FileCount = v.EntryCount;
                plan.ContentHashPrefix = Hash8(cloudHash); plan.BackupName = string.IsNullOrEmpty(backupFull) ? "" : Path.GetFileName(backupFull); plan.ReplayMerged = vr != null;
                Log("PREPARE", "pid=" + auth.Pid + " 云档 rev=" + rep.rev + " hash=" + plan.ContentHashPrefix + " files=" + v.EntryCount + " replays=" + (vr != null ? vr.EntryCount : 0) + " ⇒ 已落目标 profile（旧本地已备=" + plan.TargetHadLocalContent + "）");
                deliver(plan);
            }
            catch (Exception e)
            {
                plan.CanSwitch = false; plan.ErrorCode = "apply_failed"; plan.ErrorMessage = LoginErrText(plan.ErrorCode);
                LogWarn("PREPARE-ERR", e.GetType().Name + " " + e.Message);
                deliver(plan);
            }
        }

        // ============================================================ 登出前限时冲刷 / 失焦 / 退出

        /// <summary>
        /// 登出/切回游客前调用（Settings.CloudAccountLogout 的异步前置）。只做一次最终上行（不 GET、不应用、不弹冲突、不 del 云端）；
        /// 网络失败/超时/409 也回调 done(false)，调用方照常登出，账号本地脏档与旧 marker 保留，下次登录首轮对账。
        /// 无需上传（游客/无会话/干净/无 marker）立即同步回调 true。回调在主线程恰一次。
        /// </summary>
        public static void FlushBeforeLogout(Action<bool> done, int budgetMs = DefaultLogoutBudgetMs)
        {
            try
            {
                EnsureInstalled();
                if (_injected) { if (_transport != null) _transport.DrainMainThread(); }
                if (!_injected && !AccountIdentityStore.IsLoggedIn)
                {
                    if (done != null) done(true);
                    return;
                }
                AuthSnap a;
                if (!TryGetLiveAuth(out a))
                {
                    // 没有在线会话（离线/降级/游客）：本机已落盘的账号档保留，交给下次登录对账。
                    if (done != null) done(false);
                    return;
                }
                if (_busy || _logoutReq != null)
                {
                    // 已有同步操作在途：等 Tick 用完预算；超时直接放行登出（迟到响应按鉴权变化丢弃）
                }
                long now = NowMs();
                var req = new LogoutRequest { StartMs = now, BudgetMs = Math.Max(300, budgetMs), Epoch = ++_logoutSeq, Done = done };
                _logoutReq = req;
                _lastAction = "logout-flush";
                // 若当前不忙且无需网络（干净/无会话）会在此同步回调；需要上传/等待在途操作则异步，由后续 Tick 继续。
                TickLogout(now);
            }
            catch (Exception e)
            {
                LogWarn("LOGOUT-FLUSH-DISPATCH", e.GetType().Name);
                try { if (done != null) done(false); } catch (Exception) { }
            }
        }

        static void FinishLogout(LogoutRequest req, bool ok, string why)
        {
            if (req == null || req.Finished) return;
            req.Finished = true;
            if (ReferenceEquals(_logoutReq, req)) _logoutReq = null;
            Log("LOGOUT-FLUSH", why + " ok=" + ok);
            try { if (req.Done != null) req.Done(ok); } catch (Exception e) { LogWarn("LOGOUT-CALLBACK-ERR", e.GetType().Name); }
        }

        static void TickLogout(long now)
        {
            LogoutRequest req = _logoutReq;
            if (req == null || req.Finished) return;
            if (_busy)
            {
                // 🆕 会话469 修复：上传已发出但传输挂住/慢于预算时也必须按预算收口（旧码只对「等前一个操作」判超时，
                //   UploadStarted=true 后死等回调，而 PUT 超时 15 s 远大于登出预算 3 s ⇒ UI 卡在「正在保存云端存档…」）。
                //   超时只放行登出，不取消/不丢本地脏档；迟到响应过了鉴权门控会被丢弃（若服务端其实已收下，则下次对账按内容 hash 对齐）。
                if (now - req.StartMs > req.BudgetMs) FinishLogout(req, false, req.UploadStarted ? "budget-timeout-upload-inflight" : "budget-timeout-waiting-inflight");
                return; // 在途自动操作完成后再继续（若登出已超时放行，迟到响应由鉴权门控丢弃）
            }
            if (req.UploadStarted) return;
            AuthSnap auth;
            if (!TryGetLiveAuth(out auth)) { FinishLogout(req, false, "no-session"); return; }
            AdoptAuthIfChanged(auth, now);   // 确保本进程已认领该账号（登出可能在后台首拍之前发生）
            D4BundleCapture local = D4CloudBundle.CaptureCore(auth.ProfileDir, auth.Pid, now);
            if (!local.Ok) { FinishLogout(req, false, "local-read-failed"); return; }
            if (local.FileCount == 0) { FinishLogout(req, true, "nothing-to-upload"); return; }
            CloudSyncMarker mk = ReadMarker(auth.BaseRoot, auth.Pid);
            if (mk == null) { FinishLogout(req, false, "no-sync-marker（留给下次登录首轮对账）"); return; }
            if (string.Equals(local.ContentHash, mk.hash, StringComparison.Ordinal)) { FinishLogout(req, true, "already-synced"); return; }
            req.UploadStarted = true;
            _initialDone = true; // 让 StartUpload 回调按正常成功路径写 marker
            LogoutRequest captured = req;
            StartUpload(auth, mk.rev, "logout-flush", 0, delegate(int code)
            {
                if (code == 0) FinishLogout(captured, true, "uploaded");
                else FinishLogout(captured, false, "code=" + code);
            });
        }

        /// <summary>失焦/暂停：异步上行未上传改动（只 PUT；干净时触发一次对账由 Tick 调度）。</summary>
        static void OnFocusLost()
        {
            if (_injected || _busy || _logoutReq != null || _suppressAutoSync) return;
            if (!AccountIdentityStore.IsLoggedIn) return;
            AuthSnap auth;
            if (!TryGetLiveAuth(out auth) || _blockedTokenFp == auth.TokenFp) return;
            if (!_initialDone) return;
            _forceUploadNow = true;
            _lastChangeAtMs = 0;
        }

        static void OnFocusGained()
        {
            if (_injected || _busy || _logoutReq != null || _suppressAutoSync) return;
            if (!AccountIdentityStore.IsLoggedIn) return;
            if (!_initialDone && !_unsupported && !_majorError) return;
            _initialDone = false; _nextReconcileAtMs = NowMs(); _scanWanted = true; _nextScanAtMs = 0;
            _lastAction = "refocus";
        }

        internal static void OnApplicationFocusChanged(bool hasFocus)
        {
            if (hasFocus) OnFocusGained(); else OnFocusLost();
        }

        /// <summary>普通退出（Pump.OnApplicationQuit）：账号在线且有未上传改动时，在预算内同步等待一次 PUT。幂等；切档/应用云档时抑制。</summary>
        public static void OnApplicationQuit()
        {
            try { FlushOnExit(DefaultExitBudgetMs); } catch (Exception) { }
        }

        /// <summary>
        /// 同步阻塞至多 budgetMs 做一次最终上传（只上行；只在真实 Player 退出时用；自检/注入返回 false 不等待）。
        /// 本地档已由各 store 落盘；超时/离线直接放弃，下次启动按 marker 对比补传。
        /// </summary>
        public static bool FlushOnExit(int budgetMs)
        {
            if (_injected) return false;
            if (Interlocked.Exchange(ref _exitFlushStarted, 1) != 0) return false;
            try
            {
                if (_suppressExitFlush || _suppressAutoSync || _logoutReq != null) return false;
                if (!AccountIdentityStore.IsLoggedIn) return false;
                EnsureInstalled();
                AuthSnap auth;
                if (!TryGetLiveAuth(out auth)) { Log("EXIT", "无可恢复云会话 ⇒ 退出不上传（账号本地档保留）"); return false; }
                long now = NowMs();
                D4BundleCapture core = D4CloudBundle.CaptureCore(auth.ProfileDir, auth.Pid, now);
                if (!core.Ok || core.FileCount == 0) return false;
                CloudSyncMarker mk = ReadMarker(auth.BaseRoot, auth.Pid);
                if (mk == null) { Log("EXIT", "无同步标记 ⇒ 留给下次启动对账，不盲传"); return false; }
                if (string.Equals(core.ContentHash, mk.hash, StringComparison.Ordinal)) return true;
                if (core.Base64.Length > D4CloudPolicy.MaxWireChars) { LogWarn("EXIT", "核心过大 ⇒ 不上传"); return false; }
                D4BundleCapture replays = BuildOptionalReplays(auth, core.Base64, now);
                string body = BuildPutBody(mk.rev, core.ContentHash, core, replays);
                bool finished = false; PutOutcome po = null;
                PutWithFallback(auth, body, delegate(CloudSaveHttpResponse resp)
                {
                    try { po = ClassifyPut(resp); } catch (Exception) { po = new PutOutcome { Kind = PutKind.Transient, Err = "classify_exception" }; }
                    finished = true;
                });
                var sw = System.Diagnostics.Stopwatch.StartNew();
                int budget = Math.Max(200, budgetMs);
                while (!finished && sw.ElapsedMilliseconds < budget)
                {
                    _transport.DrainMainThread();
                    if (!finished) Thread.Sleep(10);
                }
                if (!finished || po == null) { LogWarn("EXIT", "退出冲刷超预算/无响应 ⇒ 放弃等待（下次启动补传）"); return false; }
                _lastHttp = po.Status;
                if (po.Kind == PutKind.Ok)
                {
                    var m = new CloudSyncMarker
                    {
                        pid = auth.Pid, rev = po.Rev, hash = core.ContentHash, format = "d4save", formatVersion = 1, bundle = "core",
                        fileCount = core.FileCount, replayHash = replays != null ? replays.ContentHash : "", replayCount = replays != null ? replays.FileCount : 0,
                        updatedAtMs = (long)Math.Round(po.UpdatedAt), syncedAtMs = NowMs(),
                    };
                    WriteMarker(auth, m);
                    _initialDone = true; _pendingUpload = false; _marker = m;
                    Log("EXIT-UPLOAD", "ok rev=" + po.Rev + " hash=" + Hash8(core.ContentHash));
                    return true;
                }
                LogWarn("EXIT", "退出冲刷未成功 code=" + po.Kind + " http=" + po.Status + "（本地档案已落盘，下次补传）");
                return false;
            }
            catch (Exception e)
            {
                LogWarn("EXIT-ERR", e.GetType().Name);
                return false;
            }
        }

        // ============================================================ 便利只读（探针/自检）

        public static string ComputeLocalCoreHashForTest(string profileDir, string accountPid, long nowMs)
        {
            D4BundleCapture c = D4CloudBundle.CaptureCore(profileDir, accountPid, nowMs);
            return c.Ok ? c.ContentHash : "";
        }
    }
}
