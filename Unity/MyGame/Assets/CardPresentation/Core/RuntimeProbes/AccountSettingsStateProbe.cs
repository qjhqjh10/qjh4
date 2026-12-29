// AccountSettingsStateProbe.cs — 会话446 · 账号界面组（D3 设置 / A6 账户 / D4 资料）复刻侧「只读领域状态」可选探针
//
// 为什么单独一份：通用 ShellRuntimeProbe 的 snapshot/watch 只能看 UI 节点属性；音量是否真写进 AudioMixer、画质/Vsync/FPS
// 是否落到运行时、PlayerPrefs 里持久化了什么、账户 / 资料当前的内部索引是什么，都不是节点属性。本探针只在显式启用时
// 把「当前内存 + PlayerPrefs 只读快照」写到独立文件 domain_state_account.jsonl，不碰共享 runtime_trace.jsonl，也不改 diff。
//
// 门控：仅 WF_RUNTIME_DIR 非空时启用（与 ShellRuntimeProbe 同一把闸）；未设置 ⇒ 不建对象、不建文件、不读任何状态。
//   WF_RUNTIME_SCENARIO 可选，只记进 meta/事件。
//
// 输出：<WF_RUNTIME_DIR>/domain_state_account.jsonl（UTF-8 无 BOM、LF、invariant 数字）
//   {"schema":"wf-domain-state/1","kind":"meta", "domain":"account","probe":"AccountSettingsStateProbe/1","side":"replica",...}
//   {"schema":"wf-domain-state/1","kind":"state","domain":"account","seq":N,"name":"<调用方给的检查点名>","scenario":"...",
//    "t_ms":..,"app_time_s":..,"frame":..,"utc_ms":..,
//    "state":{"audio":{...},"general":{...},"graphics":{...},"locale":{...},"account":{...},"profile":{...},"system":{...}},
//    "unavailable":{"<字段路径>":"<为什么没读到>"}}
//   {"schema":"wf-domain-state/1","kind":"error","code":"bad_json|unknown_cmd|exception","msg":"...",...}
//   {"schema":"wf-domain-state/1","kind":"ack","cmd":"state|stop|ping","seq":N,"ok":true,...}
//
// 触发（旁路控制文件，独立于共享 control.jsonl；共享 wf_runtime_run.py 不改）：
//   向 <WF_RUNTIME_DIR>/account_control.jsonl 追加一行 JSON：
//     {"seq":1,"cmd":"state","name":"settings_open"}   → 立刻把当前状态写成一条 kind:"state"（name 必填建议带，用于对齐场景检查点）
//     {"seq":2,"cmd":"ping"}                           → 仅回 ack
//     {"seq":3,"cmd":"stop"}                           → flush + 关闭（进程退出也会收尾）
//   后续接入：runner 在关键 marker/输入之后追加同 seq 的 account_control 行即可；不要求与 runtime_trace 同拍。
//
// 只读边界（重要）：
//   · 不调用任何 setter、不点按钮、不 SetActive、不 Save、不写 PlayerPrefs、不触发产品 Save()/Load() 懒初始化。
//   · WarpforgeAudio 的公开 getter 会调 Ensure()（懒建/加载 mixer）；这里反射读私有 _music/_fx/_vo/_mixer 原值；
//     mixer 存在时只调 AudioMixer.GetFloat（纯读）。未初始化就如实写 mixerLoaded=false。
//   · GeneralFlags / AutoZoom / SuperSampling / TextInHand / AccountState 的公开 getter 可能触发懒 Load；这里一律读
//     PlayerPrefs 原始键或私有字段，未加载就写 loaded=false / null，不替产品「提前加载」。
//   · ProfileData 同样只读私有字段 _saveTried/_nameOverride/_avatarIndex/_titleIndex/_loaded/_avatars/_titles。
//     因此本探针在资料页从未打开时不会催生存档；读不到名字（_loaded=false）写 null 并记 unavailable。
//   · 反射字段名对应当前源码（2026-12-26 会话446）；日后产品改名 ⇒ 对应字段落 null + unavailable，不崩、不猜。
//
// 与 diff 的接入（本轮不改 wf_runtime_diff.py）：
//   · 这是「领域状态」不是 snapshot；建议后续 diff 读本文件 kind=state 行：按 (scenario, name) 对齐 checkpoint，再对
//     state.* 叶子逐项比较：audio.music/fx/voiceOver 与 audio.mixer.* 数值容差 1e-3；布尔/整数/枚举严格；
//     profile.playerName / title / avatarId 等身份字符串逐字；locale.* 逐字。
//   · 原版侧当前没有等价只读状态探针：原版 audio 可参考既有 AudioDiagProbe 的 audiodiag.tsv（启动后一次快照，非只读序列），
//     其余设置/资料持久化字段在离线 mod 化客户端不可当 vanilla ⇒ 本文件多数项先只作复刻 L2 证据；能双端对拍的仍走 UI snapshot/watch。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Audio;
using UObject = UnityEngine.Object;

namespace CardPresentation
{
    /// <summary>账号界面只读领域状态探针（默认休眠；仅 WF_RUNTIME_DIR 非空时启）。</summary>
    public static class AccountSettingsStateProbe
    {
        public const string Schema = "wf-domain-state/1";
        public const string Domain = "account";
        public const string ProbeName = "AccountSettingsStateProbe/1";
        public const string StateFileName = "domain_state_account.jsonl";
        public const string ControlFileName = "account_control.jsonl";

        static readonly BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        static string Env(string k) { try { return Environment.GetEnvironmentVariable(k); } catch { return null; } }
        public static bool Enabled { get { return !string.IsNullOrEmpty(Env("WF_RUNTIME_DIR")); } }

        // ============================================================ 安装 / 生命周期
        static AccountSettingsStatePump _pump;
        static StreamWriter _writer;
        static string _dir, _scenario;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            try
            {
                if (!Enabled) return;                 // 零对象 / 零文件 / 零反射
                Start();
            }
            catch { /* 探针绝不影响游戏启动 */ }
        }

        static void Start()
        {
            if (_pump != null) return;
            _dir = Env("WF_RUNTIME_DIR");
            _scenario = Env("WF_RUNTIME_SCENARIO") ?? "";
            Directory.CreateDirectory(_dir);
            string path = Path.Combine(_dir, StateFileName);
            _writer = new StreamWriter(path, false, new UTF8Encoding(false));
            _writer.NewLine = "\n";
            _writer.AutoFlush = true;
            var meta = new Jo();
            meta.S("schema", Schema).S("kind", "meta").S("domain", Domain).S("side", "replica").S("probe", ProbeName)
                .I("probeVersion", 1).S("scenario", _scenario)
                .S("utc", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture))
                .N("app_time_s", Time.time).I("frame", Time.frameCount)
                .S("trigger", "append JSON lines to " + ControlFileName + ": {\"seq\":N,\"cmd\":\"state\",\"name\":\"<checkpoint>\"} | ping | stop")
                .S("schemaNote", "wf-domain-state/1 独立文件；不是 wf-runtime-trace/1 snapshot，不参与通用 diff，待后续按 name 对齐接入");
            WriteLine(meta.End());
            var go = new GameObject("~AccountSettingsStatePump");
            UObject.DontDestroyOnLoad(go);
            _pump = go.AddComponent<AccountSettingsStatePump>();
        }

        static void WriteLine(string s)
        {
            try { if (_writer != null) _writer.WriteLine(s); } catch { }
        }

        static double NowMs() { try { return (double)Time.realtimeSinceStartup * 1000.0; } catch { return 0; } }
        static long UtcMs() { try { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } catch { return 0; } }

        internal static void Tick(AccountSettingsStatePump who)
        {
            if (!ReferenceEquals(who, _pump) || _writer == null) return;
            try { Poll(); }
            catch (Exception e)
            {
                var err = new Jo();
                err.S("schema", Schema).S("kind", "error").S("domain", Domain).S("code", "exception")
                   .S("msg", e.GetType().Name + ": " + e.Message).N("t_ms", NowMs()).N("utc_ms", UtcMs());
                WriteLine(err.End());
            }
        }

        internal static void Shutdown(AccountSettingsStatePump who)
        {
            if (!ReferenceEquals(who, _pump)) return;
            try { if (_writer != null) { _writer.Flush(); _writer.Dispose(); } } catch { }
            _writer = null;
            _pump = null;
            _ctlOffset = 0;
            _ctlPending.Clear();
            _seq = 0;
        }

        // ============================================================ 旁路控制文件（account_control.jsonl）
        static long _ctlOffset;
        static readonly List<byte> _ctlPending = new List<byte>();
        const int LineCapBytes = 256 * 1024;
        static int _seq;

        static void Poll()
        {
            if (string.IsNullOrEmpty(_dir)) return;
            string ctl = Path.Combine(_dir, ControlFileName);
            long len;
            try { var fi = new FileInfo(ctl); if (!fi.Exists) return; len = fi.Length; } catch { return; }
            if (len < _ctlOffset) { _ctlOffset = 0; _ctlPending.Clear(); }
            if (len == _ctlOffset) return;
            try
            {
                using (var fs = new FileStream(ctl, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    fs.Seek(_ctlOffset, SeekOrigin.Begin);
                    var buf = new byte[4096];
                    int n;
                    while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                    {
                        for (int i = 0; i < n; i++)
                        {
                            byte b = buf[i];
                            if (b == (byte)'\n')
                            {
                                if (_ctlPending.Count > 0)
                                {
                                    string line = Encoding.UTF8.GetString(_ctlPending.ToArray());
                                    _ctlPending.Clear();
                                    _ctlOffset = fs.Position - (n - i - 1);
                                    HandleLine(line);
                                    if (_writer == null) return;
                                }
                                else _ctlOffset = fs.Position - (n - i - 1);
                            }
                            else if (b != (byte)'\r')
                            {
                                _ctlPending.Add(b);
                                if (_ctlPending.Count > LineCapBytes) _ctlPending.Clear();
                            }
                        }
                        _ctlOffset = fs.Position;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static void HandleLine(string raw)
        {
            string line = raw == null ? "" : raw.Trim().TrimStart('\uFEFF');
            if (line.Length == 0) return;
            string cmd = (ReadJsonString(line, "cmd") ?? "").Trim().ToLowerInvariant();
            string name = ReadJsonString(line, "name") ?? "";
            int seq = ReadJsonInt(line, "seq", ++_seq);
            if (cmd.Length == 0)
            {
                WriteErr("bad_json", "control line has no string field \"cmd\": " + Clip(line, 120));
                return;
            }
            switch (cmd)
            {
                case "state":
                    EmitState(seq, name);
                    WriteAck("state", seq, true, name);
                    break;
                case "ping":
                    WriteAck("ping", seq, true, name);
                    break;
                case "stop":
                    WriteAck("stop", seq, true, name);
                    try { if (_writer != null) _writer.Flush(); } catch { }
                    Shutdown(_pump);
                    break;
                default:
                    WriteErr("unknown_cmd", "unknown cmd: " + Clip(cmd, 40));
                    break;
            }
        }

        static string Clip(string s, int n) { if (s == null) return ""; return s.Length <= n ? s : s.Substring(0, n); }

        static void WriteErr(string code, string msg)
        {
            var e = new Jo();
            e.S("schema", Schema).S("kind", "error").S("domain", Domain).S("code", code).S("msg", msg)
             .N("t_ms", NowMs()).N("app_time_s", Time.time).I("frame", Time.frameCount).N("utc_ms", UtcMs());
            WriteLine(e.End());
        }

        static void WriteAck(string cmd, int seq, bool ok, string name)
        {
            var a = new Jo();
            a.S("schema", Schema).S("kind", "ack").S("domain", Domain).S("cmd", cmd).I("seq", seq).B("ok", ok);
            if (!string.IsNullOrEmpty(name)) a.S("name", name);
            a.N("t_ms", NowMs()).N("app_time_s", Time.time).I("frame", Time.frameCount).N("utc_ms", UtcMs());
            WriteLine(a.End());
        }

        // 极简 JSON 字段读取（只服务旁路控制行）：找 "key" 后跟随的字符串/整数。非完整解析器。
        static int FindKey(string line, string key)
        {
            string pat = "\"" + key + "\"";
            int i = line.IndexOf(pat, StringComparison.Ordinal);
            if (i < 0) return -1;
            i += pat.Length;
            while (i < line.Length && (line[i] == ' ' || line[i] == '\t' || line[i] == ':')) i++;
            return i;
        }

        static string ReadJsonString(string line, string key)
        {
            int i = FindKey(line, key);
            if (i < 0 || i >= line.Length || line[i] != '"') return null;
            var sb = new StringBuilder();
            for (i = i + 1; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"') return sb.ToString();
                if (c == '\\' && i + 1 < line.Length)
                {
                    char e = line[++i];
                    if (e == 'n') sb.Append('\n');
                    else if (e == 't') sb.Append('\t');
                    else if (e == 'r') sb.Append('\r');
                    else if (e == 'u' && i + 4 < line.Length)
                    {
                        int code;
                        if (int.TryParse(line.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)) { sb.Append((char)code); i += 4; }
                    }
                    else sb.Append(e);
                }
                else sb.Append(c);
            }
            return null;
        }

        static int ReadJsonInt(string line, string key, int fallback)
        {
            int i = FindKey(line, key);
            if (i < 0) return fallback;
            int st = i;
            if (i < line.Length && line[i] == '-') i++;
            while (i < line.Length && line[i] >= '0' && line[i] <= '9') i++;
            int v;
            return int.TryParse(line.Substring(st, i - st), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        // ============================================================ 状态采集（只读）
        static object StaticField(Type t, string name)
        {
            if (t == null) return null;
            try
            {
                FieldInfo f = t.GetField(name, StaticAny);
                return f != null ? f.GetValue(null) : null;
            }
            catch { return null; }
        }

        static bool HasField(Type t, string name)
        {
            try { return t != null && t.GetField(name, StaticAny) != null; } catch { return false; }
        }

        static double? ToDouble(object v)
        {
            if (v == null) return null;
            try
            {
                if (v is float) { float f = (float)v; return float.IsNaN(f) || float.IsInfinity(f) ? (double?)null : (double)f; }
                if (v is double) { double d = (double)v; return double.IsNaN(d) || double.IsInfinity(d) ? (double?)null : d; }
                if (v is int) return (int)v;
                if (v is long) return (long)v;
                if (v is bool) return (bool)v ? 1.0 : 0.0;
                return null;
            }
            catch { return null; }
        }

        static double? PrefFloatOrNull(string key)
        {
            try { return PlayerPrefs.HasKey(key) ? (double?)PlayerPrefs.GetFloat(key, 0f) : null; } catch { return null; }
        }

        static long? PrefIntOrNull(string key)
        {
            try { return PlayerPrefs.HasKey(key) ? (long?)PlayerPrefs.GetInt(key, 0) : null; } catch { return null; }
        }

        static string ItemField(object listObj, int index, string field)
        {
            try
            {
                IList list = listObj as IList;
                if (list == null || index < 0 || index >= list.Count) return null;
                object item = list[index];
                if (item == null) return null;
                Type t = item.GetType();
                FieldInfo f = t.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) return f.GetValue(item) as string;
                PropertyInfo p = t.GetProperty(field, BindingFlags.Instance | BindingFlags.Public);
                return p != null ? p.GetValue(item, null) as string : null;
            }
            catch { return null; }
        }

        static void EmitState(int seq, string name)
        {
            var unavailable = new Jo();
            var st = new Jo();

            // ---------- audio（WarpforgeAudio 私有真值 + AudioMixer 实数 + GameStaticData 镜像；不触发 Ensure）
            try
            {
                var a = new Jo();
                Type wa = typeof(WarpforgeAudio);
                object m = StaticField(wa, "_music"), fx = StaticField(wa, "_fx"), vo = StaticField(wa, "_vo");
                a.N("music", ToDouble(m)).N("soundFx", ToDouble(fx)).N("voiceOver", ToDouble(vo));
                if (!HasField(wa, "_music")) unavailable.S("audio.music", "WarpforgeAudio._music field not found");
                object mixerObj = StaticField(wa, "_mixer");
                AudioMixer mixer = mixerObj as AudioMixer;
                bool mixerLoaded = mixer != null;
                a.B("mixerLoaded", mixerLoaded);
                var mx = new Jo();
                if (mixerLoaded)
                {
                    string[] pnames = { "VolumeMusic", "VolumeFX", "VolumeVoices", "VolumeJingles" };
                    string[] pkeys = { "VolumeMusic", "VolumeFX", "VolumeVoices", "VolumeJingles" };
                    for (int i = 0; i < pnames.Length; i++)
                    {
                        try
                        {
                            float v;
                            if (mixer.GetFloat(pnames[i], out v)) mx.N(pkeys[i], v);
                            else { mx.N(pkeys[i], null); unavailable.S("audio.mixer." + pkeys[i], "AudioMixer has no such exposed parameter"); }
                        }
                        catch (Exception e) { mx.N(pkeys[i], null); unavailable.S("audio.mixer." + pkeys[i], e.GetType().Name + ": " + e.Message); }
                    }
                }
                a.Raw("mixerParams", mx.End());
                var am = new Jo();
                am.N("musicVolumeMirror", GameStaticData.MusicVolume).N("soundFxVolumeMirror", GameStaticData.SoundFxVolume).N("voiceOversVolumeMirror", GameStaticData.VoiceOversVolume);
                a.Raw("gameStaticData", am.End());
                var prefs = new Jo();
                // 产品口径：三根滑条里只有音乐写 PlayerPrefs("MusicVolume")；FX/语音只写 mixer（不落 PlayerPrefs）
                prefs.N("MusicVolume", PrefFloatOrNull("MusicVolume"));
                a.Raw("prefsRaw", prefs.End());
                st.Raw("audio", a.End());
            }
            catch (Exception e) { unavailable.S("audio", e.GetType().Name + ": " + e.Message); }

            // ---------- general / graphics（原始 PlayerPrefs 键 + 内存 GameStaticData 字段）
            try
            {
                var g = new Jo();
                g.N("DisableBots", PrefIntOrNull("DisableBots")).N("DisableNotifications", PrefIntOrNull("DisableNotifications"))
                 .N("TouchInput", PrefIntOrNull("TouchInput")).N("SmallScreenUI", PrefIntOrNull("SmallScreenUI"))
                 .N("AutoZoom", PrefIntOrNull("AutoZoom")).N("SuperSampling", PrefIntOrNull("SuperSampling"))
                 .N("CardsTextInHand", PrefIntOrNull("CardsTextInHand"));
                var gm = new Jo();
                gm.B("touchInputMirror", GameStaticData.touchInput).B("useCombatAutoZoomMirror", GameStaticData.useCombatAutoZoom)
                  .S("cardsTextInHandFormatMirror", GameStaticData.cardsTextInHandFormat.ToString())
                  .B("smallScreenUIEnabled", SafeBool(() => SmallScreenUI.Enabled)).B("autoZoomEnabled", SafeBool(() => AutoZoom.Enabled));
                g.Raw("gameStaticData", gm.End());
                st.Raw("general", g.End());
            }
            catch (Exception e) { unavailable.S("general", e.GetType().Name + ": " + e.Message); }

            try
            {
                var gfx = new Jo();
                gfx.S("graphicsQuality", GameStaticData.graphicsQuality.ToString()).I("graphicsQualityInt", (int)GameStaticData.graphicsQuality)
                   .B("vsync", GameStaticData.vsync).I("fpsLimitIndex", GameStaticData.FPSLimit).B("useSuperSampling", GameStaticData.useSuperSampling)
                   .B("hiFps", GameStaticData.hiFPS);
                int ql = -1, vs = -1, targetFps = 0, sw = 0, sh = 0;
                bool fs = false; string fsm = null;
                try { ql = QualitySettings.GetQualityLevel(); } catch { }
                try { vs = QualitySettings.vSyncCount; } catch { }
                try { targetFps = Application.targetFrameRate; } catch { }
                try { sw = Screen.width; sh = Screen.height; } catch { }
                try { fs = Screen.fullScreen; } catch { }
                try { fsm = Screen.fullScreenMode.ToString(); } catch { }
                gfx.I("qualitySettingsLevel", ql).I("vSyncCount", vs).I("targetFrameRate", targetFps)
                   .I("screenWidth", sw).I("screenHeight", sh).B("fullScreen", fs).S("fullScreenMode", fsm);
                bool ssAllowed = false;
                try { ssAllowed = !Application.isMobilePlatform && GameStaticData.graphicsQuality == GameStaticData.EverguildQualitySetting.Ultra; } catch { }
                bool ssPref = false;
                try { ssPref = PlayerPrefs.GetInt("SuperSampling", 0) != 0; } catch { }
                gfx.B("superSamplingAllowedByQuality", ssAllowed).B("superSamplingRequestedByPref", ssPref).N("superSamplingTargetRenderScale", ssAllowed && ssPref ? 2.0 : 1.0);
                bool ssDirty = false;
                try { ssDirty = SuperSampling.Dirty; } catch { }
                gfx.B("superSamplingDirtyPendingApply", ssDirty);
                st.Raw("graphics", gfx.End());
            }
            catch (Exception e) { unavailable.S("graphics", e.GetType().Name + ": " + e.Message); }

            // ---------- locale（Loc 的当前值 / 生效值；公开只读 getter，首次可能懒读 PlayerPrefs）
            try
            {
                var l = new Jo();
                try { var cur = Loc.Current; l.S("current", cur.ToString()).I("currentRaw", (int)cur); } catch (Exception e) { l.S("current", null); unavailable.S("locale.current", e.GetType().Name + ": " + e.Message); }
                try { l.S("effective", Loc.Effective.ToString()); } catch (Exception e) { unavailable.S("locale.effective", e.GetType().Name + ": " + e.Message); }
                try { l.S("systemLanguage", Application.systemLanguage.ToString()); } catch { }
                st.Raw("locale", l.End());
            }
            catch (Exception e) { unavailable.S("locale", e.GetType().Name + ": " + e.Message); }

            // ---------- account（SettingWindow.AccountState 私有缓存；不调 getter 以免懒加载）
            try
            {
                var ac = new Jo();
                Type at = typeof(SettingsWindow.AccountState);
                object loaded = StaticField(at, "_loaded"), reg = StaticField(at, "_registered"), email = StaticField(at, "_email"), id = StaticField(at, "_id");
                object cloudOn = StaticField(at, "_cloudOnline"), cloudName = StaticField(at, "_cloudName"), cloudPid = StaticField(at, "_cloudPid");
                if (!HasField(at, "_registered")) unavailable.S("account.registered", "SettingsWindow.AccountState._registered field not found");
                // 🆕 会话462：账号/离线游客产品两态只读快照（不含令牌/密码）。productLoggedIn 来自落盘 identity，cloudOnline 是瞬态云会话。
                // 🆕 会话469：connectionHint 改读 AccountSessionController.UiConnectionHint —— 它就是账号页红字实际写入的文本
                //   （SettingsWindow.RefreshAccount → AccountGuestUi.ApplyAccountConnectionHint → ShowAccountErrorText(UiConnectionHint)）。
                //   两态常量 AccountGuestPolicy.ConnectionHint 只有 online/restoring 两态且仍返回它；账号档 retry_wait →「网络不稳定，正在重新连接…」、
                //   relogin_required →「登录已过期，请重新登录」只有 UiConnectionHint 有。同组追加云会话状态机的只读快照（state/reason/计数），
                //   只读 public 静态字段/getter，不触发任何加载、不写盘。
                bool prodOn = false, prodLogged = false; string prodKey = "", prodPid = "", prodName = "", profDir = "", hint = "", lastAct = "", lastBoot = "", restartLast = "";
                string cloudState = "", cloudReason = "";
                int cloudAttempts = -1, cloudSuccesses = -1, cloudRelogin = -1;
                try { prodOn = AccountGuestPolicy.Active; } catch { }
                try { prodLogged = AccountIdentityStore.IsLoggedIn; prodKey = AccountIdentityStore.ActiveKey ?? ""; prodPid = AccountIdentityStore.AccountPid ?? ""; prodName = AccountIdentityStore.AccountName ?? ""; } catch { }
                try { profDir = AccountSessionController.ActiveProfileDir ?? ""; } catch { }
                try { hint = AccountSessionController.UiConnectionHint ?? ""; } catch { }
                try { lastAct = AccountSessionController.LastAction ?? ""; lastBoot = AccountSessionController.LastBootRestore ?? ""; restartLast = AccountRestart.LastOutcome ?? ""; } catch { }
                try
                {
                    cloudState = AccountSessionController.CloudSessionState ?? "";
                    cloudReason = AccountSessionController.CloudSessionReason ?? "";
                    cloudAttempts = AccountSessionController.CloudRecoveryAttempts;
                    cloudSuccesses = AccountSessionController.CloudRecoverySuccesses;
                    cloudRelogin = AccountSessionController.CloudReloginRequired;
                }
                catch { }
                ac.B("stateLoaded", loaded as bool? ?? false).B("registered", reg as bool? ?? false)
                  .S("email", email as string ?? "").S("playerId", id as string ?? "")
                  .B("cloudOnline", cloudOn as bool? ?? false).S("cloudName", cloudName as string ?? "").S("cloudPid", cloudPid as string ?? "")
                  .B("productProfilesActive", prodOn).B("productLoggedIn", prodLogged).S("activeProfileKey", prodKey)
                  .S("accountPid", prodPid).S("accountName", prodName).S("profileDir", profDir).S("connectionHint", hint)
                  .S("connectionHintSource", "AccountSessionController.UiConnectionHint")
                  .S("cloudSessionState", cloudState).S("cloudSessionReason", cloudReason)
                  .I("cloudRecoveryAttempts", cloudAttempts).I("cloudRecoverySuccesses", cloudSuccesses).I("cloudReloginRequired", cloudRelogin)
                  .S("lastSessionAction", lastAct).S("lastBootRestore", lastBoot).S("lastRestartOutcome", restartLast);
                st.Raw("account", ac.End());
            }
            catch (Exception e) { unavailable.S("account", e.GetType().Name + ": " + e.Message); }

            // ---------- profile（ProfileData 私有字段；不触发 EnsureSave / EnsureLoad）
            try
            {
                var p = new Jo();
                Type pd = typeof(ProfileData);
                bool saveTried = StaticField(pd, "_saveTried") as bool? ?? false;
                bool dataLoaded = StaticField(pd, "_loaded") as bool? ?? false;
                object nameOverride = StaticField(pd, "_nameOverride");
                object ai = StaticField(pd, "_avatarIndex"), ti = StaticField(pd, "_titleIndex");
                object avatars = StaticField(pd, "_avatars"), titles = StaticField(pd, "_titles");
                int avatarIdx = ai as int? ?? -1, titleIdx = ti as int? ?? -1;
                if (!HasField(pd, "_avatarIndex")) unavailable.S("profile.avatarIndex", "ProfileData._avatarIndex field not found");
                if (!HasField(pd, "_titleIndex")) unavailable.S("profile.titleIndex", "ProfileData._titleIndex field not found");
                p.B("saveStateLoaded", saveTried).B("cosmeticsLoaded", dataLoaded)
                 .S("nameOverride", nameOverride as string)
                 .I("avatarIndex", avatarIdx).S("avatarId", saveTried ? ItemField(avatars, avatarIdx, "Id") : null).S("avatarName", saveTried ? ItemField(avatars, avatarIdx, "Name") : null)
                 .I("titleIndex", titleIdx).S("titleId", saveTried ? ItemField(titles, titleIdx, "Id") : null).S("titleName", saveTried ? ItemField(titles, titleIdx, "Name") : null);
                if (!saveTried) unavailable.S("profile.identity", "ProfileData._saveTried=false: state not yet loaded by product; probe did not trigger lazy EnsureSave()");
                else
                {
                    if ((nameOverride as string) == null) unavailable.S("profile.nameOverride", "ProfileData._nameOverride is null (product getter falls back to default name; raw override not stored yet)");
                    if ((avatars as IList) == null || avatarIdx < 0 || avatarIdx >= ((IList)avatars).Count) unavailable.S("profile.avatar", "avatars not loaded or avatarIndex out of range");
                    if ((titles as IList) == null || titleIdx < 0 || titleIdx >= ((IList)titles).Count) unavailable.S("profile.title", "titles not loaded or titleIndex out of range (maybe default starter title not resolved yet)");
                }
                st.Raw("profile", p.End());
            }
            catch (Exception e) { unavailable.S("profile", e.GetType().Name + ": " + e.Message); }

            // ---------- system
            try
            {
                var sy = new Jo();
                sy.S("appVersion", Application.version).S("unityVersion", Application.unityVersion).S("platform", Application.platform.ToString())
                  .B("isEditor", Application.isEditor).B("isMobilePlatform", Application.isMobilePlatform)
                  .N("timeScale", Time.timeScale).I("targetFrameRateMirror", Application.targetFrameRate);
                st.Raw("system", sy.End());
            }
            catch (Exception e) { unavailable.S("system", e.GetType().Name + ": " + e.Message); }

            var o = new Jo();
            o.S("schema", Schema).S("kind", "state").S("domain", Domain).S("side", "replica").S("probe", ProbeName)
             .I("seq", seq).S("name", name).S("scenario", _scenario)
             .N("t_ms", NowMs()).N("app_time_s", Time.time).I("frame", Time.frameCount)
             .S("scaled_dt_ms", Fmt(Time.deltaTime * 1000f)).S("unscaled_dt_ms", Fmt(Time.unscaledDeltaTime * 1000f)).N("time_scale", Time.timeScale)
             .N("utc_ms", UtcMs()).S("utc", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture))
             .Raw("state", st.End()).Raw("unavailable", unavailable.End());
            WriteLine(o.End());
        }

        static bool SafeBool(Func<bool> f) { try { return f(); } catch { return false; } }
        static string Fmt(float v) { return float.IsNaN(v) || float.IsInfinity(v) ? "null" : v.ToString("0.######", CultureInfo.InvariantCulture); }

        // ============================================================ 极简保序 JSON 写出器（UTF-8 安全转义；数字 invariant）
        sealed class Jo
        {
            readonly StringBuilder _sb = new StringBuilder(256);
            bool _first = true;
            public Jo() { _sb.Append('{'); }
            void Pre(string k)
            {
                if (!_first) _sb.Append(',');
                _first = false;
                _sb.Append('"').Append(Esc(k ?? "")).Append("\":");
            }
            public Jo S(string k, string v) { Pre(k); if (v == null) _sb.Append("null"); else _sb.Append('"').Append(Esc(v)).Append('"'); return this; }
            public Jo B(string k, bool v) { Pre(k); _sb.Append(v ? "true" : "false"); return this; }
            public Jo N(string k, double? v)
            {
                Pre(k);
                if (!v.HasValue || double.IsNaN(v.Value) || double.IsInfinity(v.Value)) _sb.Append("null");
                else _sb.Append(v.Value.ToString("0.########", CultureInfo.InvariantCulture));
                return this;
            }
            public Jo I(string k, long? v) { Pre(k); _sb.Append(v.HasValue ? v.Value.ToString(CultureInfo.InvariantCulture) : "null"); return this; }
            public Jo Raw(string k, string json) { Pre(k); _sb.Append(string.IsNullOrEmpty(json) ? "null" : json); return this; }
            public string End() { return _sb.ToString() + "}"; }

            static string Esc(string s)
            {
                var sb = new StringBuilder(s.Length + 8);
                foreach (char c in s)
                {
                    switch (c)
                    {
                        case '"': sb.Append("\\\""); break;
                        case '\\': sb.Append("\\\\"); break;
                        case '\n': sb.Append("\\n"); break;
                        case '\r': sb.Append("\\r"); break;
                        case '\t': sb.Append("\\t"); break;
                        case '\b': sb.Append("\\b"); break;
                        case '\f': sb.Append("\\f"); break;
                        default:
                            if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                            else sb.Append(c);
                            break;
                    }
                }
                return sb.ToString();
            }
        }
    }

    /// <summary>挂 ~AccountSettingsStatePump 的 LateUpdate 泵；只在探针启用时由 AccountSettingsStateProbe.Start 创建。</summary>
    public sealed class AccountSettingsStatePump : MonoBehaviour
    {
        void LateUpdate() { try { AccountSettingsStateProbe.Tick(this); } catch { } }
        void OnApplicationQuit() { try { AccountSettingsStateProbe.Shutdown(this); } catch { } }
        void OnDestroy() { try { AccountSettingsStateProbe.Shutdown(this); } catch { } }
    }
}
