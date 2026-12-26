// ShellRuntimeProbe.cs — 会话446 · 复刻外壳「运行时动态探针」（只读量具，默认关闭）
//
// 目的：给「外壳域」（D1 主界面 / D3 设置 / D4 资料账户 / 社交 / 商店 …）提供统一的运行期采集口，
//       输出协议 schema = wf-runtime-trace/1，side = replica。原版对应件在 WfOfflineProbe 里，
//       两端只共享 JSONL 协议与语义键，不共享实现。
//
// 启用（只认环境变量，默认零影响）：
//   · WF_RUNTIME_DIR=<目录>      非空才启用；未设置 ⇒ Install 直接返回：不建对象、不 Hook、不建目录、不写一行。
//   · WF_RUNTIME_SCENARIO=<名字> 只记进 meta（可选）。
//   · 启用后自动建 DontDestroyOnLoad 的 ~ShellRuntimePump，在 LateUpdate 末段（读最终渲染值）轮询
//     <dir>/control.jsonl 并采样；OnApplicationQuit / OnDestroy 收尾。
//
// 输出（全部 UTF-8 无 BOM、LF 换行、invariant 数字）：
//   <dir>/runtime_trace.jsonl        首行 meta；之后 ack / marker / snapshot_ref / error / sample / group_done
//   <dir>/snapshots/<name>.json      稳定态快照（snapshot 命令写盘后回一条 snapshot_ref）
//
// 控制通道（runner 追加 JSON 行；每行一个对象）：
//   {"seq":1,"cmd":"marker","name":"m1"}
//   {"seq":2,"cmd":"snapshot","name":"open","targets":[{"key":"d4.tab.title","path":"Player Profile/Tab Title"},
//                                                        {"key":"home.nav","name":"Navigation Panel"},
//                                                        {"key":"labels","type":"Label"}]}
//        · targets / query 省略或为空 ⇒ 取 RuntimeProbeRegistry 全部已注册语义键（默认适配器集）。
//        · 每条 {key, path?, name?, type?, match?}；path=完整层次路径子串/后缀；name=精确优先、无精确再 contains
//          （match:"exact"|"contains" 可强制）；type=组件类型名或基类名（如 Label / ImageQuad / TMP_Text / Image /
//          CanvasGroup / Button / Renderer）。三项都缺省 ⇒ key 当注册键查 RuntimeProbeRegistry。
//        · 可选 max_nodes（默认 500，截断记 truncated + error truncated）。
//   {"seq":3,"cmd":"watch_begin","name":"g1","targets":[...],"props":["alpha","y","tintA","fontPx"],"max_ms":1500,"end_on":"watch_end"}
//        · targets/query 同上；props 缺省 = alpha,x,y,worldX,worldY,scaleX,scaleY；max_ms 缺省/<=0 = 10000（安全上限）；
//          max_frames 可选；end_on 缺省 "watch_end"（也可填一个 marker 名：该 marker 到达即收组；填 "marker" = 任意 marker）。
//   {"seq":4,"cmd":"watch_end"}   或 {"seq":4,"cmd":"watch_end","name":"g1"}
//   {"seq":5,"cmd":"ping"}  {"seq":6,"cmd":"stop"}（收活跃组 + flush；之后探针休眠）
//   未知 cmd / 坏 JSON / 未知 prop 一律写 kind:"error"（code = unknown_cmd / bad_json / unsupported …），不抛到游戏。
//
// 只读边界（🔴 很重要 —— 下面这些「公开 getter」在复刻里并【不是】纯读，探针一律绕开，改读它们背后的私有字段）：
//   · Label.WorldW / WorldH      → 有待兑现的折行（_pendWrapW >= 0）时会当场生成整块版面并重量（Label.cs EnsureMeasured）。
//   · Label.FontMaterialNow / FontMaterialName / RenderQueue → 内部读 TMP_Text.fontMaterial，getter 会 CreateMaterialInstance
//                                  并把 m_sharedMaterial 换成实例，还会 SetVerticesDirty/SetMaterialDirty。
//   · Label.CharacterCount / LineCount → 读 TMP_Text.textInfo，getter 在 m_textInfo==null 时会 new TMP_TextInfo（分配）。
//   · TMP_Text.fontMaterial / textInfo / preferredWidth/Height 同理（实例化 / 分配 / 跑排版计算）。
//   ⇒ 本文件只反射读字段 m_sharedMaterial / m_fontMaterial / m_textInfo / m_fontSizeBase / m_preferredWidth·Height /
//     Label._tmp / _tmpW / _tmpH / _measured / _pendWrapW …，以及 Material.HasProperty/GetColor/GetFloat、
//     Renderer.sharedMaterial、TMP 的只读属性（fontSize/fontStyle/alignment/margin/…）；不调任何 setter、
//     ForceMeshUpdate、SetText/SetColor、UI 事件。灰色 _GreyScale 走 ImageQuad.Grey（内部只 new 一个 MaterialPropertyBlock 读）。
//
// 时钟：t_ms = Time.realtimeSinceStartup*1000（进程单调墙钟）；app_time_s = Time.time（受 timeScale 影响的游戏时钟）；
//       scaled_dt_ms = Time.deltaTime*1000；unscaled_dt_ms = Time.unscaledDeltaTime*1000；time_scale = Time.timeScale；
//       utc_ms = 墙钟 UTC 毫秒。watch 样本另带 rel_ms / app_rel_s（相对 watch_begin），动画参数回归用 app_rel_s/rel_ms。
//
// 数值精度：float "0.########"、double "0.######"；NaN/Infinity ⇒ null（JSON 不支持非有限数）。
// 位置：screenRect 用真实屏幕像素、Unity 约定原点在左下；designRect 为 1920×1080 设计像素、原点左上（仅 D4 世界件估算）。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UObject = UnityEngine.Object;

namespace CardPresentation
{
    /// <summary>
    /// 语义目标注册表（域适配器扩展点）。
    /// 以后各域（D1/D3/D4/社交/商店）的只读适配器可在自己的 static ctor 或 [RuntimeInitializeOnLoadMethod] 里
    /// <see cref="RegisterTarget(string, Func{Component})"/>：key = 逻辑名（如 "d4.battlelog.row[2].result"），
    /// resolver 返回真实 GameObject 上的 Component（返回 null / 已销毁 ⇒ 该目标记 unresolved，不猜）。
    /// 本探针本轮除注册表外还支持 control 里直接用 path/name/type 查询；注册表本身不依赖任何域实现。
    /// </summary>
    public static class RuntimeProbeRegistry
    {
        static readonly Dictionary<string, Func<Component[]>> Map = new Dictionary<string, Func<Component[]>>();
        static readonly object Gate = new object();

        public static int Count { get { lock (Gate) return Map.Count; } }

        /// <summary>注册单个组件（Label / ImageQuad / TMP_Text / RectTransform …；Transform 是 Component）。</summary>
        public static void RegisterTarget(string key, Func<Component> resolver)
        {
            if (string.IsNullOrEmpty(key) || resolver == null) return;
            RegisterTarget(key, (Func<Component[]>)(() =>
            {
                Component c = resolver();
                return c == null ? null : new Component[] { c };
            }));
        }

        /// <summary>注册一组组件（一个语义目标可能对应多块；同一 GameObject 自动去重合并成一个节点）。</summary>
        public static void RegisterTarget(string key, Func<Component[]> resolver)
        {
            if (string.IsNullOrEmpty(key) || resolver == null) return;
            lock (Gate) Map[key] = resolver;
        }

        /// <summary>注册一个 GameObject（内部按它的 Transform 记；输出节点 key = 逻辑名）。</summary>
        public static void RegisterNode(string key, Func<GameObject> resolver)
        {
            if (string.IsNullOrEmpty(key) || resolver == null) return;
            RegisterTarget(key, (Func<Component[]>)(() =>
            {
                GameObject go = resolver();
                return go == null ? null : new Component[] { go.transform };
            }));
        }

        public static bool Unregister(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            lock (Gate) return Map.Remove(key);
        }

        public static void Clear() { lock (Gate) Map.Clear(); }

        /// <summary>当前已注册的键（按注册顺序的副本）。</summary>
        public static List<string> Keys { get { lock (Gate) return new List<string>(Map.Keys); } }

        public static bool Contains(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            lock (Gate) return Map.ContainsKey(key);
        }

        /// <summary>调用注册的解析器（只读）。异常不外抛，按「解析失败」处理并记入 out 的 error。</summary>
        public static bool TryResolve(string key, out Component[] components, out string error)
        {
            components = null; error = null;
            if (string.IsNullOrEmpty(key)) { error = "empty key"; return false; }
            Func<Component[]> f;
            lock (Gate) { if (!Map.TryGetValue(key, out f)) { error = "unregistered key"; return false; } }
            try { components = f(); }
            catch (Exception e) { error = "resolver threw: " + e.GetType().Name + ": " + e.Message; components = null; return false; }
            if (components == null) { error = "resolver returned null"; return false; }
            return true;
        }
    }

    public static class ShellRuntimeProbe
    {
        public const string Schema = "wf-runtime-trace/1";
        public const string Side = "replica";
        public const string ProbeName = "ShellRuntimeProbe/1";

        // ============================================================ 环境门控（只读一次）
        static string Env(string k)
        {
            try { return Environment.GetEnvironmentVariable(k); } catch { return null; }
        }
        static readonly string Dir = Env("WF_RUNTIME_DIR");
        static readonly string Scenario = Env("WF_RUNTIME_SCENARIO") ?? "";

        /// <summary>仅 WF_RUNTIME_DIR 非空时为 true。</summary>
        public static bool Enabled { get { return !string.IsNullOrEmpty(Dir); } }

        // ============================================================ 状态
        static StreamWriter _writer;
        static GameObject _pumpGo;
        static string _tracePath, _controlPath, _snapDir;
        static bool _stopped;

        // 控制文件增量读
        static long _ctlOffset;
        static readonly List<byte> _ctlPending = new List<byte>();
        const int ControlLineHardCapBytes = 4 * 1024 * 1024;

        // 当前命令上下文（写 error 时带上 seq；快照期间把 error 同时收进 snapshot.errors）
        static int _seqCtx = -1;
        static HashSet<string> _errOnce = new HashSet<string>();
        static List<Dictionary<string, object>> _collectErrors;
        const string CtxTarget = null; // 只作注释用（反射错误不绑定到具体节点，msg 里带字段名）

        // watch 只允许一个活跃组（同一时刻）
        static WatchGroup _active;

        // 默认 props（缺省时）
        static readonly string[] DefaultWatchProps = { "alpha", "x", "y", "worldX", "worldY", "scaleX", "scaleY" };

        // 所有 watch props 白名单（meta 里也公布；不在表里的名字 ⇒ error code "unsupported"）
        static readonly string[] SupportedProps =
        {
            "alpha", "cgAlphaSelf", "cgAlphaChain",
            "x", "y", "worldX", "worldY", "scaleX", "scaleY", "lossyScaleX", "lossyScaleY",
            "sizeW", "sizeH", "worldW", "worldH",
            "tint", "tintR", "tintG", "tintB", "tintA",
            "grey", "fill", "renderQueue", "absoluteDepth",
            "fontSize", "fontPx", "fontSizeMin", "fontSizeMax", "autoSizing",
            "color", "colorR", "colorG", "colorB", "colorA",
            "textHash", "text",
            "activeSelf", "activeInHierarchy", "enabled", "rendererEnabled", "sortingOrder",
        };

        // 数值格式
        const string FFmt = "0.########";
        const string DFmt = "0.######";

        // ============================================================ 安装 / 生命周期
        /// <summary>只读安装入口：未设 WF_RUNTIME_DIR 时立即返回 false（零对象、零文件、零 Hook）。</summary>
        public static bool Install()
        {
            if (!Enabled) return false;
            if (_pumpGo != null) return true;
            try
            {
                Directory.CreateDirectory(Dir);
                _snapDir = Path.Combine(Dir, "snapshots");
                Directory.CreateDirectory(_snapDir);
                _tracePath = Path.Combine(Dir, "runtime_trace.jsonl");
                _controlPath = Path.Combine(Dir, "control.jsonl");
                _writer = new StreamWriter(_tracePath, false, new UTF8Encoding(false));
                _writer.NewLine = "\n";
                _writer.AutoFlush = true;
                _stopped = false;
                _ctlOffset = 0;
                _ctlPending.Clear();
                _active = null;
                WriteMeta();
                _pumpGo = new GameObject("~ShellRuntimePump");
                UObject.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<ShellRuntimePump>();
                return true;
            }
            catch (Exception e)
            {
                try { Debug.LogWarning("[ShellRuntimeProbe] 初始化失败（探针关闭，不影响游戏）：" + e.Message); } catch { }
                try { if (_writer != null) _writer.Dispose(); } catch { }
                _writer = null; _pumpGo = null;
                return false;
            }
        }

        /// <summary>运行期自动安装（PlayerBuild 启动后一次；Editor Play 每次启动一次；编辑模式批处理不会触发）。</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            try { Install(); } catch { /* 探针绝不影响游戏启动 */ }
        }

        // 便利转发（域适配器也可直接用 RuntimeProbeRegistry）
        public static void RegisterTarget(string key, Func<Component> resolver) { RuntimeProbeRegistry.RegisterTarget(key, resolver); }
        public static void RegisterTarget(string key, Func<Component[]> resolver) { RuntimeProbeRegistry.RegisterTarget(key, resolver); }
        public static void RegisterNode(string key, Func<GameObject> resolver) { RuntimeProbeRegistry.RegisterNode(key, resolver); }
        public static void UnregisterTarget(string key) { RuntimeProbeRegistry.Unregister(key); }

        static void WriteMeta()
        {
            string locale = null, localeEff = null, sysLang = null;
            int localeRaw = -1;
            try { var cur = Loc.Current; locale = cur.ToString(); localeRaw = (int)cur; localeEff = Loc.Effective.ToString(); } catch { }
            try { sysLang = Application.systemLanguage.ToString(); } catch { }
            double nowMs = NowMs();
            long utcMs = UtcMs();
            var d = NewObj(
                "kind", "meta",
                "schema", Schema,
                "side", Side,
                "probe", ProbeName,
                "probeVersion", 1,
                "unity", SafeUnityVersion(),
                "platform", SafeStr(() => Application.platform.ToString()),
                "isEditor", SafeBool(() => Application.isEditor),
                "screen", SafeStr(() => Screen.width + "x" + Screen.height),
                "screenWidth", SafeInt(() => Screen.width),
                "screenHeight", SafeInt(() => Screen.height),
                "locale", locale,
                "localeRaw", localeRaw >= 0 ? (object)localeRaw : null,
                "localeEffective", localeEff,
                "systemLanguage", sysLang,
                "scenario", Scenario,
                "domain", Env("WF_RUNTIME_DOMAIN") ?? "",
                "utc", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                "utc_ms", utcMs,
                "startedAppTime", (double)Time.realtimeSinceStartup,
                "startedAppTimeMs", nowMs,
                "appTime", (double)Time.time,
                "frame", Time.frameCount,
                "timeScale", Time.timeScale,
                "targetFps", SafeInt(() => Application.targetFrameRate),
                "vsync", SafeBool(() => QualitySettings.vSyncCount > 0),
                "traceFile", "runtime_trace.jsonl",
                "controlFile", "control.jsonl",
                "snapshotsDir", "snapshots",
                "watchPropsSupported", new List<string>(SupportedProps),
                "watchDefaultProps", new List<string>(DefaultWatchProps),
                "alphaRule", "effectiveAlpha = cgAlphaChain * visualAlpha; Label(tmp): tmp.color.a * material._FaceColor.a (点阵: label.color.a); ImageQuad: Tint.a; TMP/Graphic: color.a; Renderer: sharedMaterial._Color.a(无则1)",
                "textHashAlg", "fnv1a64 over UTF-16 code units (low byte then high byte), 16 hex digits",
                "plainTextRule", "StripRich: 粗去 <...> 标签（不解析 noparse/转义），仅作 diff 提示",
                "notes", "只读；WorldW/H、FontMaterialNow、CharacterCount 等会实例化/排版的公开 getter 已绕开，改反射读私有原始字段"
            );
            WriteLine(RtJson.Serialize(d));
        }

        internal static void Tick()
        {
            if (_stopped) return;
            try
            {
                PollControl();
                if (_stopped) return;
                if (_active != null) SampleWatch();
            }
            catch (Exception e)
            {
                try { NoteError("exception", null, "Tick: " + e.GetType().Name + ": " + e.Message, "tick:" + e.GetType().Name + ":" + e.Message); } catch { }
            }
        }

        internal static void OnQuit()
        {
            try
            {
                if (_active != null) FinishWatch("quit");
                if (_writer != null) { _writer.Flush(); }
            }
            catch { }
        }

        internal static void OnPumpDestroyed(GameObject go)
        {
            if (!ReferenceEquals(go, _pumpGo)) return;
            try
            {
                if (_active != null) FinishWatch("pump_destroyed");
                if (_writer != null) { _writer.Flush(); _writer.Dispose(); }
            }
            catch { }
            _writer = null;
            _pumpGo = null;
            _ctlOffset = 0;
            _ctlPending.Clear();
            _stopped = false;
            _collectErrors = null;
            _active = null;
        }

        // ============================================================ 时间 / 基础写盘
        static double NowMs() { return (double)Time.realtimeSinceStartup * 1000.0; }
        static long UtcMs() { try { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } catch { return 0; } }
        static string F(float v) { if (float.IsNaN(v) || float.IsInfinity(v)) return "null"; return v.ToString(FFmt, CultureInfo.InvariantCulture); }
        static string Dv(double v) { if (double.IsNaN(v) || double.IsInfinity(v)) return "null"; return v.ToString(DFmt, CultureInfo.InvariantCulture); }
        static string Esc(string s) { var sb = new StringBuilder((s ?? "").Length + 8); RtJson.AppendQuoted(sb, s ?? ""); return sb.ToString().Substring(1, sb.Length - 2); }
        // 注：Esc 返回「不带外层引号」的转义正文；上面 Substring 去掉 AppendQuoted 加的两个引号。

        static void WriteLine(string line)
        {
            if (_writer == null) return;
            try { _writer.WriteLine(line); } catch { }
        }

        static void WriteAck(int seq, string cmd, string name, bool ok, string errorCode = null)
        {
            var a = NewAck(seq, cmd, name, ok);
            if (errorCode != null) a["error"] = errorCode;
            WriteLine(RtJson.Serialize(a));
        }

        static Dictionary<string, object> NewAck(int seq, string cmd, string name, bool ok)
        {
            var a = NewObj("kind", "ack", "seq", seq);
            if (cmd != null) a["cmd"] = cmd;
            if (!string.IsNullOrEmpty(name)) a["name"] = name;
            a["ok"] = ok;
            a["t_ms"] = NowMs();
            a["app_time_s"] = (double)Time.time;
            a["frame"] = Time.frameCount;
            a["utc_ms"] = UtcMs();
            return a;
        }

        /// <summary>写一条 kind:"error"（onceKey 非空则同一 key 本轮只写一次）；快照期间同时收进 snapshot.errors。</summary>
        static void NoteError(string code, string target, string msg, string onceKey = null, string prop = null, string scope = null)
        {
            if (onceKey != null)
            {
                if (_errOnce == null) _errOnce = new HashSet<string>();
                if (!_errOnce.Add(onceKey)) return;
            }
            var d = NewObj("kind", "error", "code", code);
            if (_seqCtx >= 0) d["seq"] = _seqCtx;
            if (target != null) d["target"] = target;
            if (prop != null) d["prop"] = prop;
            if (scope != null) d["scope"] = scope;
            if (msg != null) d["msg"] = msg;
            d["t_ms"] = NowMs();
            d["app_time_s"] = (double)Time.time;
            d["frame"] = Time.frameCount;
            d["utc_ms"] = UtcMs();
            WriteLine(RtJson.Serialize(d));
            if (_collectErrors != null) _collectErrors.Add(d);
        }

        // ============================================================ 控制通道
        static void PollControl()
        {
            if (string.IsNullOrEmpty(_controlPath)) return;
            long len;
            try
            {
                var fi = new FileInfo(_controlPath);
                if (!fi.Exists) return;
                len = fi.Length;
            }
            catch { return; }
            if (len < _ctlOffset) { _ctlOffset = 0; _ctlPending.Clear(); }   // 文件被截断/重建 ⇒ 从头读
            if (len == _ctlOffset) return;
            try
            {
                using (var fs = new FileStream(_controlPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    fs.Seek(_ctlOffset, SeekOrigin.Begin);
                    var buf = new byte[8192];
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
                                    HandleControlLine(line);
                                    if (_stopped) return;
                                }
                                else _ctlOffset = fs.Position - (n - i - 1);
                            }
                            else if (b == (byte)'\r') { /* 跳过 CR */ }
                            else
                            {
                                _ctlPending.Add(b);
                                if (_ctlPending.Count > ControlLineHardCapBytes)
                                {
                                    _ctlPending.Clear();
                                    NoteError("bad_control", null, "control line exceeded " + ControlLineHardCapBytes + " bytes without newline; dropped", "ctl_overflow");
                                }
                            }
                        }
                        _ctlOffset = fs.Position;
                    }
                }
            }
            catch (IOException) { /* 文件正被写入/替换：下一帧再读 */ }
            catch (UnauthorizedAccessException) { }
            catch (Exception e) { NoteError("control_read_failed", null, e.GetType().Name + ": " + e.Message, "ctl_read:" + e.GetType().Name); }
        }

        static void HandleControlLine(string rawLine)
        {
            string line = rawLine == null ? "" : rawLine.Trim().TrimStart('\uFEFF');
            if (line.Length == 0) return;
            _seqCtx = -1;
            _errOnce = new HashSet<string>();
            _collectErrors = null;
            Dictionary<string, object> d;
            try
            {
                d = MiniJson.Parse(line) as Dictionary<string, object>;
                if (d == null) { NoteError("bad_control", null, "control line is not a JSON object"); return; }
            }
            catch (Exception e)
            {
                NoteError("bad_json", null, e.Message);
                return;
            }
            int seq = GetInt(d, "seq", -1);
            _seqCtx = seq;
            string cmd = (GetStr(d, "cmd", "") ?? "").Trim().ToLowerInvariant();
            string inlineName = null;
            int ci = cmd.IndexOf(':');
            if (ci > 0) { inlineName = cmd.Substring(ci + 1); cmd = cmd.Substring(0, ci); }
            string name = GetStr(d, "name", null);
            if (string.IsNullOrEmpty(name)) name = inlineName ?? "";
            try
            {
                switch (cmd)
                {
                    case "marker": HandleMarker(seq, d, name); break;
                    case "snapshot": HandleSnapshot(seq, d, name); break;
                    case "watch_begin": HandleWatchBegin(seq, d, name); break;
                    case "watch_end": HandleWatchEnd(seq, name); break;
                    case "ping": HandlePing(seq, name); break;
                    case "stop": HandleStop(seq, name); break;
                    default:
                        NoteError("unknown_cmd", null, "unknown cmd: '" + cmd + "'");
                        WriteAck(seq, cmd, name, false, "unknown_cmd");
                        break;
                }
            }
            catch (Exception e)
            {
                NoteError("exception", null, cmd + ": " + e.GetType().Name + ": " + e.Message);
                WriteAck(seq, cmd, name, false, "exception");
            }
        }

        // ---------- ping / stop / marker
        static void HandlePing(int seq, string name)
        {
            var a = NewAck(seq, "ping", name, true);
            a["pong"] = true;
            a["activeGroup"] = _active != null ? _active.Name : null;
            WriteLine(RtJson.Serialize(a));
        }

        static void HandleStop(int seq, string name)
        {
            WatchGroup g = _active != null ? FinishWatch("stop") : null;
            if (_writer != null) { try { _writer.Flush(); } catch { } }
            var a = NewAck(seq, "stop", name, true);
            a["flushed"] = true;
            if (g != null) { a["finished_group"] = g.Name; a["frames"] = g.Frames; }
            WriteLine(RtJson.Serialize(a));
            _stopped = true;
        }

        static void WriteMarkerLine(int seq, string name, string role, string detail)
        {
            var sb = new StringBuilder(256);
            sb.Append("{\"kind\":\"marker\",\"seq\":").Append(seq);
            sb.Append(",\"name\":\"").Append(Esc(name ?? "")).Append('"');
            if (!string.IsNullOrEmpty(role)) sb.Append(",\"role\":\"").Append(Esc(role)).Append('"');
            if (!string.IsNullOrEmpty(detail)) sb.Append(",\"detail\":\"").Append(Esc(detail)).Append('"');
            sb.Append(",\"t_ms\":").Append(Dv(NowMs()));
            sb.Append(",\"app_time_s\":").Append(Dv((double)Time.time));
            sb.Append(",\"frame\":").Append(Time.frameCount);
            sb.Append(",\"scaled_dt_ms\":").Append(F(Time.deltaTime * 1000f));
            sb.Append(",\"unscaled_dt_ms\":").Append(F(Time.unscaledDeltaTime * 1000f));
            sb.Append(",\"time_scale\":").Append(F(Time.timeScale));
            sb.Append(",\"utc_ms\":").Append(UtcMs());
            sb.Append('}');
            WriteLine(sb.ToString());
        }

        static void HandleMarker(int seq, Dictionary<string, object> d, string name)
        {
            WriteMarkerLine(seq, name, "marker", GetStr(d, "detail", null));
            bool endByMarker = _active != null && !string.IsNullOrEmpty(_active.EndOn) && _active.EndOn != "watch_end"
                               && (_active.EndOn == "marker" || _active.EndOn == name);
            if (endByMarker) FinishWatch("end_on_marker:" + name);
            WriteAck(seq, "marker", name, true);
        }

        // ============================================================ 查询解析
        sealed class ResolvedNode
        {
            public string BaseKey;
            public string FinalKey;   // 去重后的唯一 key（key, key#1, …）
            public GameObject Go;
            public string Path;
            public string Source;   // "registry" | "query"
        }

        static List<object> TargetsFromControl(Dictionary<string, object> d)
        {
            object raw = null;
            if (!d.TryGetValue("targets", out raw)) d.TryGetValue("query", out raw);
            if (raw == null) return null;
            var list = raw as List<object>;
            if (list != null) return list.Count == 0 ? null : list;
            var sub = raw as Dictionary<string, object>;
            if (sub != null)
            {
                object inner = null;
                if (sub.TryGetValue("targets", out inner) || sub.TryGetValue("query", out inner))
                {
                    var l2 = inner as List<object>;
                    if (l2 != null && l2.Count > 0) return l2;
                }
                return null;
            }
            if (raw is string)
            {
                string s = ((string)raw).Trim();
                if (s.Length == 0) return null;
                var one = new List<object>();
                one.Add(NewObj("key", s));
                return one;
            }
            return null;
        }

        /// <summary>解析 targets 列表；返回带唯一最终 key 的节点。未解析目标逐个写 error + 进 unresolved。</summary>
        static List<ResolvedNode> ResolveTargets(List<object> qList, SceneIndex index, out List<object> unresolved)
        {
            unresolved = new List<object>();
            var result = new List<ResolvedNode>();
            var usedKeys = new HashSet<string>();

            if (qList == null)
            {
                // 默认 = RuntimeProbeRegistry 全部注册键
                List<string> keys = RuntimeProbeRegistry.Keys;
                if (keys.Count == 0) NoteError("no_targets", null, "targets omitted and RuntimeProbeRegistry is empty");
                for (int ki = 0; ki < keys.Count; ki++)
                {
                    string key = keys[ki];
                    bool got = ResolveRegistryKey(key, usedKeys, result, unresolved);
                    if (!got) { /* error already noted inside */ }
                }
                return result;
            }

            for (int qi = 0; qi < qList.Count; qi++)
            {
                Dictionary<string, object> item = qList[qi] as Dictionary<string, object>;
                if (qList[qi] is string) item = NewObj("key", (string)qList[qi]);
                if (item == null)
                {
                    string kbad = "__target_" + qi;
                    unresolved.Add(NewObj("key", kbad, "reason", "bad_target", "query", qList[qi]));
                    NoteError("unresolved", kbad, "targets[" + qi + "] 不是对象");
                    continue;
                }
                string key = GetStr(item, "key", "");
                string path = GetStr(item, "path", null);
                string name = GetStr(item, "name", null);
                string type = GetStr(item, "type", null);
                bool hasSelector = !string.IsNullOrEmpty(path) || name != null || !string.IsNullOrEmpty(type);

                if (!hasSelector)
                {
                    if (string.IsNullOrEmpty(key)) { NoteError("unresolved", null, "targets[" + qi + "] 缺少 key 且无 path/name/type"); unresolved.Add(NewObj("key", null, "reason", "empty_target", "query", item)); continue; }
                    ResolveRegistryKey(key, usedKeys, result, unresolved);
                    continue;
                }

                string matchMode = (GetStr(item, "match", "") ?? "").Trim().ToLowerInvariant();
                // 精确优先：默认先找精确名；没有精确命中再用 contains
                var matched = new List<int>();
                string pNorm = path == null ? null : path.Trim().Replace('\\', '/');
                if (pNorm != null && pNorm.Length == 0) pNorm = null;
                if (pNorm != null && pNorm.StartsWith("/", StringComparison.Ordinal)) pNorm = pNorm.Substring(1);
                bool nameWanted = name != null;   // 空串 name 视为不筛选
                if (nameWanted && name.Length == 0) nameWanted = false;

                // 先过 path/type 过滤
                var candidates = new List<int>();
                for (int ni = 0; ni < index.Count; ni++)
                {
                    Transform tn = index.Transforms[ni];
                    if (tn == null) continue;
                    if (pNorm != null && index.Paths[ni].IndexOf(pNorm, StringComparison.Ordinal) < 0) continue;
                    if (!string.IsNullOrEmpty(type) && !MatchesType(tn.gameObject, type)) continue;
                    candidates.Add(ni);
                }
                if (nameWanted)
                {
                    if (matchMode == "contains")
                    {
                        for (int c = 0; c < candidates.Count; c++) { var g = index.Transforms[candidates[c]].gameObject; if (g.name.IndexOf(name, StringComparison.Ordinal) >= 0) matched.Add(candidates[c]); }
                    }
                    else if (matchMode == "exact")
                    {
                        for (int c = 0; c < candidates.Count; c++) { var g = index.Transforms[candidates[c]].gameObject; if (g.name == name) matched.Add(candidates[c]); }
                    }
                    else
                    {
                        for (int c = 0; c < candidates.Count; c++) { var g = index.Transforms[candidates[c]].gameObject; if (g.name == name) matched.Add(candidates[c]); }
                        if (matched.Count == 0)
                            for (int c = 0; c < candidates.Count; c++) { var g = index.Transforms[candidates[c]].gameObject; if (g.name.IndexOf(name, StringComparison.Ordinal) >= 0) matched.Add(candidates[c]); }
                    }
                }
                else matched = candidates;

                if (matched.Count == 0)
                {
                    unresolved.Add(NewObj("key", key, "reason", "no_match", "query", item));
                    NoteError("unresolved", key, "query 无匹配节点: " + RtJson.Serialize(item));
                    continue;
                }
                string baseKey = !string.IsNullOrEmpty(key) ? key : (index.Paths[matched[0]] ?? ("target_" + qi));
                for (int m = 0; m < matched.Count; m++)
                {
                    var tn = index.Transforms[matched[m]];
                    if (tn == null) continue;
                    result.Add(new ResolvedNode { BaseKey = baseKey, Go = tn.gameObject, Path = index.Paths[matched[m]], Source = "query" });
                }
            }

            // 统一发唯一 key（同名多条 ⇒ key, key#1, key#2 …）
            for (int i = 0; i < result.Count; i++) result[i].FinalKey = UniqueKey(result[i].BaseKey, usedKeys);
            return result;
        }

        static bool ResolveRegistryKey(string key, HashSet<string> usedKeys, List<ResolvedNode> result, List<object> unresolved)
        {
            Component[] comps; string err;
            if (!RuntimeProbeRegistry.TryResolve(key, out comps, out err))
            {
                unresolved.Add(NewObj("key", key, "reason", "registry_unresolved", "detail", err));
                NoteError("unresolved", key, "RuntimeProbeRegistry: " + err);
                return false;
            }
            var gos = new List<GameObject>();
            var seenGo = new HashSet<int>();
            for (int i = 0; i < comps.Length; i++)
            {
                var c = comps[i];
                if (c == null) continue;
                var go = c.gameObject;
                if (go == null) continue;
                int id = go.GetInstanceID();
                if (seenGo.Add(id)) gos.Add(go);
            }
            if (gos.Count == 0)
            {
                unresolved.Add(NewObj("key", key, "reason", "registry_null"));
                NoteError("unresolved", key, "RuntimeProbeRegistry 返回的组件全为 null/已销毁");
                return false;
            }
            for (int i = 0; i < gos.Count; i++)
            {
                result.Add(new ResolvedNode { BaseKey = key, Go = gos[i], Path = PathOf(gos[i].transform), Source = "registry" });
            }
            return true;
        }

        static string UniqueKey(string baseKey, HashSet<string> used)
        {
            if (string.IsNullOrEmpty(baseKey)) baseKey = "node";
            if (used.Add(baseKey)) return baseKey;
            for (int n = 1; ; n++)
            {
                string k = baseKey + "#" + n;
                if (used.Add(k)) return k;
            }
        }

        sealed class SceneIndex
        {
            public Transform[] Transforms;
            public string[] Paths;
            public int Count { get { return Transforms.Length; } }

            public static SceneIndex Build()
            {
                Transform[] all;
                try { all = UObject.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None); }
                catch { all = null; }
                if (all == null) all = new Transform[0];
                var list = new List<Transform>(all.Length);
                for (int i = 0; i < all.Length; i++)
                {
                    var t = all[i];
                    if (t == null) continue;
                    var go = t.gameObject;
                    if (!go.scene.IsValid()) continue;                    // 排除 Prefab 资产等非场景对象
                    if (t.parent == null && go.name == "~ShellRuntimePump") continue;   // 不把自己的泵算进场景
                    list.Add(t);
                }
                // 按完整路径序数排序（确定序；同路径天然相邻，内部次序不影响按 key 对齐）
                list.Sort((a, b) => string.CompareOrdinal(PathOf(a), PathOf(b)));
                var paths = new string[list.Count];
                for (int i = 0; i < list.Count; i++) paths[i] = PathOf(list[i]);
                return new SceneIndex { Transforms = list.ToArray(), Paths = paths };
            }
        }

        static string PathOf(Transform t)
        {
            if (t == null) return null;
            var parts = new List<string>(8);
            Transform cur = t;
            int guard = 0;
            while (cur != null && guard++ < 256) { parts.Add(cur.name); cur = cur.parent; }
            var sb = new StringBuilder(64);
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                if (sb.Length > 0) sb.Append('/');
                sb.Append(parts[i]);
            }
            return sb.ToString();
        }

        static bool MatchesType(GameObject go, string typeName)
        {
            if (go == null || string.IsNullOrEmpty(typeName)) return true;
            var comps = go.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                var c = comps[i];
                if (c == null) continue;
                Type ty = c.GetType();
                int guard = 0;
                while (ty != null && ty != typeof(object) && guard++ < 24)
                {
                    if (string.Equals(ty.Name, typeName, StringComparison.OrdinalIgnoreCase)) return true;
                    if (ty.FullName != null && string.Equals(ty.FullName, typeName, StringComparison.OrdinalIgnoreCase)) return true;
                    ty = ty.BaseType;
                }
            }
            return false;
        }

        // ============================================================ snapshot
        static void HandleSnapshot(int seq, Dictionary<string, object> d, string name)
        {
            _collectErrors = new List<Dictionary<string, object>>();
            if (string.IsNullOrEmpty(name)) name = "snapshot_" + seq;
            string safe = SafeFileName(name);
            string relFile = "snapshots/" + safe + ".json";
            string absFile = Path.Combine(_snapDir ?? Dir, safe + ".json");
            int maxNodes = GetInt(d, "max_nodes", 500);
            if (maxNodes <= 0) maxNodes = 500;

            var index = SceneIndex.Build();
            List<object> unresolved;
            var nodes = ResolveTargets(TargetsFromControl(d), index, out unresolved);
            bool truncated = false;
            if (nodes.Count > maxNodes)
            {
                NoteError("truncated", null, "snapshot matched " + nodes.Count + " nodes; capped at max_nodes=" + maxNodes);
                nodes = nodes.GetRange(0, maxNodes);
                truncated = true;
            }

            double nowMs = NowMs();
            long utcMs = UtcMs();
            var root = NewObj(
                "schema", Schema, "kind", "snapshot", "side", Side, "probe", ProbeName,
                "name", name, "seq", seq, "scenario", Scenario,
                "utc", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), "utc_ms", utcMs,
                "t_ms", nowMs, "app_time_s", (double)Time.time, "frame", Time.frameCount,
                "scaled_dt_ms", Time.deltaTime * 1000f, "unscaled_dt_ms", Time.unscaledDeltaTime * 1000f, "time_scale", Time.timeScale,
                "screen", NewObj("width", Screen.width, "height", Screen.height, "y_origin", "bottom-left"),
                "scene", SafeStr(() => SceneManager.GetActiveScene().name),
                "truncated", truncated
            );

            var nodeList = new List<object>();
            for (int i = 0; i < nodes.Count; i++)
            {
                try { nodeList.Add(CaptureNode(nodes[i].FinalKey, nodes[i].Go, nodes[i].Source)); }
                catch (Exception e)
                {
                    NoteError("exception", nodes[i].FinalKey, "CaptureNode: " + e.GetType().Name + ": " + e.Message);
                }
            }
            root["nodes"] = nodeList;
            root["node_count"] = nodeList.Count;
            root["unresolved"] = unresolved;
            root["errors"] = _collectErrors;
            try { root["windows"] = CaptureWindows(); } catch (Exception e) { NoteError("exception", null, "windows: " + e.Message); root["windows"] = null; }

            bool wrote = false; string writeErr = null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(absFile));
                File.WriteAllText(absFile, RtJson.Serialize(root) + "\n", new UTF8Encoding(false));
                wrote = true;
            }
            catch (Exception e)
            {
                writeErr = e.GetType().Name + ": " + e.Message;
                NoteError("snapshot_write_failed", null, writeErr);
            }

            if (wrote)
            {
                var sr = NewObj(
                    "kind", "snapshot_ref", "seq", seq, "name", name, "file", relFile,
                    "node_count", nodeList.Count, "unresolved_count", unresolved.Count, "truncated", truncated,
                    "t_ms", NowMs(), "app_time_s", (double)Time.time, "frame", Time.frameCount, "utc_ms", UtcMs()
                );
                WriteLine(RtJson.Serialize(sr));
                var a = NewAck(seq, "snapshot", name, true);
                a["file"] = relFile; a["node_count"] = nodeList.Count; a["unresolved_count"] = unresolved.Count; a["truncated"] = truncated;
                WriteLine(RtJson.Serialize(a));
            }
            else
            {
                WriteAck(seq, "snapshot", name, false, "snapshot_write_failed");
            }
            _collectErrors = null;
        }

        static Dictionary<string, object> CaptureWindows()
        {
            WindowsManager wm = null;
            try { wm = WindowsManager.Instance; } catch { }
            if (wm == null) return NewObj("available", false);
            var open = new List<object>();
            try
            {
                var list = wm.openWindows;
                if (list != null)
                    for (int i = 0; i < list.Count; i++)
                    {
                        var w = list[i];
                        if (w == null) continue;
                        open.Add(WindowInfo(w));
                    }
            }
            catch (Exception e) { NoteError("exception", null, "windows.openWindows: " + e.Message); }
            var d = NewObj("available", true, "openCount", open.Count, "open", open);
            try { d["current"] = wm.currentWindow != null ? WindowInfo(wm.currentWindow) : null; } catch { d["current"] = null; }
            try { d["popUp"] = wm.popUpWindow != null ? WindowInfo(wm.popUpWindow) : null; } catch { d["popUp"] = null; }
            try { d["baseMenu"] = wm.BaseMenu != null ? WindowInfo(wm.BaseMenu) : null; } catch { d["baseMenu"] = null; }
            return d;
        }

        static Dictionary<string, object> WindowInfo(GameWindow w)
        {
            if (w == null) return null;
            var go = w.gameObject;
            var d = NewObj("name", go.name, "path", PathOf(w.transform), "class", w.GetType().Name,
                "state", SafeStr(() => w.CurrentState.ToString()),
                "activeSelf", SafeBool(() => go.activeSelf), "activeInHierarchy", SafeBool(() => go.activeInHierarchy));
            try { d["hasType"] = w.HasType; d["windowType"] = w.HasType ? w.type.ToString() : null; } catch { }
            try { d["hasPlacement"] = w.HasPlacement; d["placement"] = w.HasPlacement ? w.placement.ToString() : null; } catch { }
            try { d["isBaseMenu"] = w.IsBaseMenu; } catch { }
            try { d["closeOnEsc"] = w.closeOnEsc; } catch { }
            try { d["queueBias"] = w.QueueBias; } catch { }
            return d;
        }

        // ---------- 节点归一化快照
        static Dictionary<string, object> CaptureNode(string key, GameObject go, string source)
        {
            var t = go.transform;
            var rt = t as RectTransform;
            Label[] labels = go.GetComponents<Label>();
            ImageQuad[] quads = go.GetComponents<ImageQuad>();
            TMP_Text[] tmps = go.GetComponents<TMP_Text>();
            Image[] images = go.GetComponents<Image>();
            RawImage[] raws = go.GetComponents<RawImage>();
            Graphic[] graphicsAll = go.GetComponents<Graphic>();
            var others = new List<Graphic>();
            for (int i = 0; i < graphicsAll.Length; i++)
            {
                var g = graphicsAll[i];
                if (g == null) continue;
                if (g is TMP_Text || g is Image || g is RawImage) continue;
                others.Add(g);
            }
            CanvasGroup[] cgs = go.GetComponents<CanvasGroup>();
            Selectable[] selectables = go.GetComponents<Selectable>();
            Renderer[] renderers = go.GetComponents<Renderer>();
            GameWindow[] gws = go.GetComponents<GameWindow>();

            Label label = labels.Length > 0 ? labels[0] : null;
            ImageQuad quad = quads.Length > 0 ? quads[0] : null;
            TMP_Text labelTmp = label != null ? LabelTmp(label) : null;
            TMP_Text tmp = labelTmp != null ? labelTmp : (tmps.Length > 0 ? tmps[0] : null);
            Image image = images.Length > 0 ? images[0] : null;
            RawImage raw = raws.Length > 0 ? raws[0] : null;
            Graphic other = others.Count > 0 ? others[0] : null;
            Graphic graphic = image != null ? (Graphic)image : raw != null ? (Graphic)raw : other;
            CanvasGroup cg = cgs.Length > 0 ? cgs[0] : null;
            Renderer primaryRenderer = renderers.Length > 0 ? renderers[0] : null;
            if (primaryRenderer == null && quad != null) primaryRenderer = FieldObj(quad, typeof(ImageQuad), "_mr") as Renderer;
            if (primaryRenderer == null && tmp != null) { try { primaryRenderer = tmp.GetComponent<Renderer>(); } catch { } }

            string kind;
            if (label != null) kind = "Label";
            else if (quad != null) kind = "ImageQuad";
            else if (tmp != null) kind = "TMP";
            else if (image != null) kind = "Image";
            else if (raw != null) kind = "RawImage";
            else if (other != null) kind = "Graphic";
            else if (primaryRenderer != null) kind = "Renderer";
            else if (cg != null) kind = "CanvasGroup";
            else kind = "GameObject";

            var d = NewObj("key", key, "path", PathOf(t), "name", go.name, "kind", kind, "source", source);
            d["activeSelf"] = SafeBool(() => go.activeSelf);
            d["activeInHierarchy"] = SafeBool(() => go.activeInHierarchy);
            d["layer"] = SafeInt(() => go.layer);
            d["layerName"] = SafeStr(() => LayerMask.LayerToName(go.layer));
            d["siblingIndex"] = SafeInt(() => t.GetSiblingIndex());
            d["tag"] = SafeStr(() => go.tag);
            d["scene"] = SafeStr(() => go.scene.name);
            d["childCount"] = SafeInt(() => t.childCount);

            // ---- components
            var comps = new List<object>();
            for (int i = 0; i < labels.Length; i++) if (labels[i] != null) comps.Add(CaptureLabel(labels[i], "direct"));
            for (int i = 0; i < quads.Length; i++) if (quads[i] != null) comps.Add(CaptureImageQuad(quads[i], "direct"));
            var addedTmp = new HashSet<int>();
            for (int i = 0; i < tmps.Length; i++)
            {
                var x = tmps[i];
                if (x == null) continue;
                comps.Add(CaptureTmp(x, "direct"));
                addedTmp.Add(x.GetInstanceID());
            }
            if (labelTmp != null && !addedTmp.Contains(labelTmp.GetInstanceID())) comps.Add(CaptureTmp(labelTmp, "label._tmp"));
            for (int i = 0; i < images.Length; i++) if (images[i] != null) comps.Add(CaptureImage(images[i], "direct"));
            for (int i = 0; i < raws.Length; i++) if (raws[i] != null) comps.Add(CaptureRawImage(raws[i], "direct"));
            for (int i = 0; i < others.Count; i++) comps.Add(CaptureGraphic(others[i], "direct"));
            for (int i = 0; i < cgs.Length; i++) if (cgs[i] != null) comps.Add(CaptureCanvasGroup(cgs[i]));
            for (int i = 0; i < selectables.Length; i++) if (selectables[i] != null) comps.Add(CaptureSelectable(selectables[i]));
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) comps.Add(CaptureRenderer(renderers[i]));
            for (int i = 0; i < gws.Length; i++) if (gws[i] != null) comps.Add(CaptureGameWindow(gws[i]));
            d["components"] = comps;

            // ---- visible_raw（只记原始量 + 明示规则的派生 alpha）
            bool? behaviourEnabled = null;
            if (label != null) behaviourEnabled = SafeBool(() => label.enabled);
            else if (quad != null) behaviourEnabled = SafeBool(() => quad.enabled);
            else if (tmp != null) behaviourEnabled = SafeBool(() => tmp.enabled);
            else if (image != null) behaviourEnabled = SafeBool(() => image.enabled);
            else if (raw != null) behaviourEnabled = SafeBool(() => raw.enabled);
            else if (other != null) behaviourEnabled = SafeBool(() => other.enabled);
            else if (cg != null) behaviourEnabled = SafeBool(() => cg.enabled);
            else if (primaryRenderer != null) behaviourEnabled = SafeBool(() => primaryRenderer.enabled);

            bool anyCg;
            float cgChain = CgChainProduct(t, out anyCg);
            float? visualAlpha = VisualAlpha(label, quad, tmp, graphic, primaryRenderer);
            float? effectiveAlpha = visualAlpha.HasValue ? (float?)(cgChain * visualAlpha.Value) : (anyCg ? (float?)cgChain : null);
            int? rq = PrimaryRenderQueue(label, quad, tmp, graphic, primaryRenderer);
            int? absDepth = null;
            try
            {
                CanvasRenderer cr = null;
                if (graphic != null) cr = graphic.canvasRenderer;
                if (cr == null && tmp != null) cr = tmp.canvasRenderer;
                if (cr != null) absDepth = cr.absoluteDepth;
            }
            catch { }

            d["visible_raw"] = NewObj(
                "activeSelf", d["activeSelf"], "activeInHierarchy", d["activeInHierarchy"],
                "graphicEnabled", behaviourEnabled,
                "rendererEnabled", primaryRenderer != null ? (object)SafeBool(() => primaryRenderer.enabled) : null,
                "cgAlphaSelf", cg != null ? (object)cg.alpha : null,
                "cgAlphaChain", cgChain, "anyCanvasGroup", anyCg,
                "visualAlpha", visualAlpha, "effectiveAlpha", effectiveAlpha,
                "renderQueue", rq, "absoluteDepth", absDepth
            );

            // ---- transform
            var td = NewObj("type", rt != null ? "RectTransform" : "Transform", "parent", t.parent != null ? t.parent.name : null);
            td["localPosition"] = Vec3(SafeV3(() => t.localPosition));
            td["position"] = Vec3(SafeV3(() => t.position));
            td["localScale"] = Vec3(SafeV3(() => t.localScale));
            td["lossyScale"] = Vec3(SafeV3(() => t.lossyScale));
            td["localEulerAngles"] = Vec3(SafeV3(() => t.localEulerAngles));
            td["eulerAngles"] = Vec3(SafeV3(() => t.eulerAngles));
            if (rt != null)
            {
                var rtd = NewObj();
                try { Rect r = rt.rect; rtd["rect"] = L(r.x, r.y, r.width, r.height); } catch { }
                rtd["anchoredPosition"] = Vec2(SafeV2(() => rt.anchoredPosition));
                rtd["sizeDelta"] = Vec2(SafeV2(() => rt.sizeDelta));
                rtd["pivot"] = Vec2(SafeV2(() => rt.pivot));
                rtd["anchorMin"] = Vec2(SafeV2(() => rt.anchorMin));
                rtd["anchorMax"] = Vec2(SafeV2(() => rt.anchorMax));
                rtd["offsetMin"] = Vec2(SafeV2(() => rt.offsetMin));
                rtd["offsetMax"] = Vec2(SafeV2(() => rt.offsetMax));
                td["rectTransform"] = rtd;
            }
            d["transform"] = td;

            // ---- 几何：screenRect / rawWorld / worldCorners / rendererBounds
            List<object> worldCorners = null, screenCorners = null;
            float[] screenRect = null, designRect = null;
            string screenRectSource = null; bool screenRectEstimated = true;
            Dictionary<string, object> rawWorld = null;

            if (rt != null)
            {
                try
                {
                    var wc = new Vector3[4];
                    rt.GetWorldCorners(wc);
                    Canvas canvas = FirstCanvasInParents(t);
                    Camera cam = null;
                    if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
                    worldCorners = new List<object>(4);
                    screenCorners = new List<object>(4);
                    float minSx = float.MaxValue, minSy = float.MaxValue, maxSx = float.MinValue, maxSy = float.MinValue;
                    float minWx = float.MaxValue, minWy = float.MaxValue, maxWx = float.MinValue, maxWy = float.MinValue;
                    float sumWx = 0f, sumWy = 0f, sumWz = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 w = wc[i];
                        worldCorners.Add(Vec3(w));
                        Vector2 sp = cam != null ? (Vector2)cam.WorldToScreenPoint(w) : new Vector2(w.x, w.y);
                        screenCorners.Add(Vec2(sp));
                        if (sp.x < minSx) minSx = sp.x; if (sp.x > maxSx) maxSx = sp.x;
                        if (sp.y < minSy) minSy = sp.y; if (sp.y > maxSy) maxSy = sp.y;
                        if (w.x < minWx) minWx = w.x; if (w.x > maxWx) maxWx = w.x;
                        if (w.y < minWy) minWy = w.y; if (w.y > maxWy) maxWy = w.y;
                        sumWx += w.x; sumWy += w.y; sumWz += w.z;
                    }
                    screenRect = new float[] { minSx, minSy, maxSx - minSx, maxSy - minSy };
                    screenRectSource = cam != null ? "RectTransform.GetWorldCorners→Camera(" + SafeStr(() => cam.name) + ").WorldToScreenPoint" : "RectTransform.GetWorldCorners→ScreenSpaceOverlay(screen px)";
                    screenRectEstimated = false;
                    rawWorld = NewObj(
                        "center", L(sumWx / 4f, sumWy / 4f, sumWz / 4f),
                        "size", L(maxWx - minWx, maxWy - minWy),
                        "worldW", maxWx - minWx, "worldH", maxWy - minWy,
                        "lossyScale", Vec3(SafeV3(() => t.lossyScale)),
                        "source", "RectTransform.GetWorldCorners(AABB)", "estimated", false);
                }
                catch (Exception e) { NoteError("exception", key, "RectTransform geometry: " + e.Message, "geom_rt:" + key); }
            }
            else
            {
                float rawW, rawH; Vector2 anchor = new Vector2(0.5f, 0.5f); string rawSrc = null;
                if (label != null)
                {
                    LabelWorldSize(label, out rawW, out rawH, out rawSrc);
                    try { anchor = label.anchor; } catch { }
                }
                else if (quad != null)
                {
                    rawW = SafeF(() => quad.WorldW); rawH = SafeF(() => quad.WorldH);
                    rawSrc = "ImageQuad.(WorldW,WorldH)+anchor";
                    try { anchor = quad.anchor; } catch { }
                }
                else { rawW = float.NaN; rawH = float.NaN; }

                if (rawSrc != null && !float.IsNaN(rawW) && !float.IsNaN(rawH) && rawW >= 0f && rawH >= 0f)
                {
                    Vector3 ls = SafeV3(() => t.lossyScale);
                    Vector3 pos = SafeV3(() => t.position);
                    Vector3 localOff = new Vector3((0.5f - anchor.x) * rawW, (0.5f - anchor.y) * rawH, 0f);
                    Vector3 wc0;
                    try { wc0 = pos + t.TransformVector(localOff); } catch { wc0 = pos + new Vector3(localOff.x * ls.x, localOff.y * ls.y, 0f); }
                    float sw = Mathf.Abs(rawW * ls.x), sh = Mathf.Abs(rawH * ls.y);
                    rawWorld = NewObj(
                        "center", Vec3(wc0), "size", L(sw, sh), "worldW", rawW, "worldH", rawH,
                        "anchor", Vec2(anchor), "lossyScale", Vec3(ls),
                        "source", rawSrc, "estimated", true);
                    string how;
                    screenRect = WorldBoundsToScreenRect(wc0, sw, sh, out how);
                    screenRectSource = "estimate: Transform.position+lossyScale+WorldW/H+anchor → " + how;
                    screenRectEstimated = true;
                    try
                    {
                        Vector2 dc = LayoutSpace.ToDesignPixel(wc0);
                        float dw = sw * LayoutSpace.PxPerWorldX;
                        float dh = sh * (LayoutSpace.DesignPxH / LayoutSpace.DesignHeight);
                        designRect = new float[] { dc.x - dw * 0.5f, dc.y - dh * 0.5f, dw, dh };
                    }
                    catch { }
                }
                else
                {
                    Bounds? rbd = TryRendererBounds(primaryRenderer);
                    if (rbd.HasValue)
                    {
                        Bounds b = rbd.Value;
                        rawWorld = NewObj("center", Vec3(b.center), "size", L(b.size.x, b.size.y), "worldW", b.size.x, "worldH", b.size.y,
                            "lossyScale", Vec3(SafeV3(() => t.lossyScale)), "source", "Renderer.bounds", "estimated", false);
                        string how;
                        screenRect = WorldBoundsToScreenRect(b.center, b.size.x, b.size.y, out how);
                        screenRectSource = "renderer.bounds→" + how;
                        screenRectEstimated = true;
                    }
                }
            }

            if (screenRect != null) d["screenRect"] = new List<object> { screenRect[0], screenRect[1], screenRect[2], screenRect[3] }; else d["screenRect"] = null;
            d["screenRectSource"] = screenRectSource;
            d["screenRectEstimated"] = screenRect != null ? (object)screenRectEstimated : null;
            d["screenRectYOrigin"] = "bottom-left";
            d["rawWorld"] = rawWorld;
            d["worldCorners"] = worldCorners;
            d["screenCorners"] = screenCorners;
            if (designRect != null) d["designRect"] = new List<object> { designRect[0], designRect[1], designRect[2], designRect[3] }; else d["designRect"] = null;
            d["designRectSource"] = designRect != null ? "estimate: LayoutSpace.ToDesignPixel(rawWorld.center); 1920x1080 top-left" : null;

            Bounds? rb = TryRendererBounds(primaryRenderer);
            d["rendererBounds"] = rb.HasValue ? (object)NewObj("center", Vec3(rb.Value.center), "size", Vec3(rb.Value.size), "extents", Vec3(rb.Value.extents), "source", "Renderer.bounds") : null;
            return d;
        }

        // ---------- 组件快照
        static Dictionary<string, object> CaptureTmp(TMP_Text tmp, string role)
        {
            var d = NewObj("type", "TMP_Text", "role", role, "class", tmp.GetType().Name, "enabled", SafeBool(() => tmp.enabled));
            string raw = "";
            try { raw = tmp.text ?? ""; } catch { }
            d["isUgui"] = SafeBool(() => tmp is TextMeshProUGUI);
            d["text"] = raw;
            d["plain"] = StripRich(raw);
            d["textHash"] = Fnv1a(raw);
            Color col = SafeColor(() => tmp.color);
            d["color"] = ColorArr(col);
            d["color32"] = null;
            {
                // TMP_Text 的顶点色原文是 protected Color32 m_fontColor32（没有公开 color32）；反射只读
                object c32o = FieldObj(tmp, typeof(TMP_Text), "m_fontColor32");
                if (c32o is Color32) { Color32 c32 = (Color32)c32o; d["color32"] = L((int)c32.r, (int)c32.g, (int)c32.b, (int)c32.a); }
            }
            d["raycastTarget"] = SafeBool(() => tmp.raycastTarget);
            d["fontSize"] = SafeF(() => tmp.fontSize);
            d["fontSizeBase"] = FieldF(tmp, typeof(TMP_Text), "m_fontSizeBase");
            d["fontSizeMin"] = SafeF(() => tmp.fontSizeMin);
            d["fontSizeMax"] = SafeF(() => tmp.fontSizeMax);
            d["enableAutoSizing"] = SafeBool(() => tmp.enableAutoSizing);
            FontStyles fs = FontStyles.Normal; try { fs = tmp.fontStyle; } catch { }
            d["fontStyle"] = fs.ToString(); d["fontStyleInt"] = (int)fs;
            TextAlignmentOptions al = TextAlignmentOptions.TopLeft; try { al = tmp.alignment; } catch { }
            d["alignment"] = al.ToString(); d["alignmentInt"] = (int)al;
            Vector4 mg = Vector4.zero; try { mg = tmp.margin; } catch { }
            d["margin"] = L(mg.x, mg.y, mg.z, mg.w);
            d["characterSpacing"] = SafeF(() => tmp.characterSpacing);
            d["paragraphSpacing"] = SafeF(() => tmp.paragraphSpacing);
            d["richText"] = SafeBool(() => tmp.richText);
            d["maxVisibleCharacters"] = SafeInt(() => tmp.maxVisibleCharacters);
            TextOverflowModes om = TextOverflowModes.Overflow; try { om = tmp.overflowMode; } catch { }
            d["overflow"] = om.ToString(); d["overflowInt"] = (int)om;
            TextWrappingModes wm = TextWrappingModes.NoWrap; try { wm = tmp.textWrappingMode; } catch { }
            d["wrappingMode"] = wm.ToString(); d["wrappingModeInt"] = (int)wm; d["wrapping"] = wm == TextWrappingModes.Normal;
            // ⚠️ 不读 tmp.textInfo getter（m_textInfo==null 时会 new）；反射拿私有字段，null 就如实报 null
            TMP_TextInfo ti = null;
            try { ti = FieldObj(tmp, typeof(TMP_Text), "m_textInfo") as TMP_TextInfo; } catch { }
            if (ti != null)
            {
                d["textInfoAllocated"] = true;
                d["characterCount"] = ti.characterCount;
                d["lineCount"] = ti.lineCount;
                d["wordCount"] = ti.wordCount;
                try { Bounds b = tmp.textBounds; d["textBounds"] = NewObj("center", Vec3(b.center), "size", Vec3(b.size), "extents", Vec3(b.extents)); }
                catch { d["textBounds"] = null; }
            }
            else
            {
                d["textInfoAllocated"] = false;
                d["characterCount"] = null; d["lineCount"] = null; d["wordCount"] = null; d["textBounds"] = null;
            }
            object pw = FieldF(tmp, typeof(TMP_Text), "m_preferredWidth");
            object ph = FieldF(tmp, typeof(TMP_Text), "m_preferredHeight");
            if (pw is float && ph is float) d["preferred"] = L((float)pw, (float)ph); else d["preferred"] = null;
            d["preferredSource"] = "TMP_Text.m_preferredWidth/Height 最近缓存值（未算过为 0；不调 preferredWidth getter）";
            Dictionary<string, object> font, mat;
            BuildFontAndMat(tmp, out font, out mat);
            d["font"] = font; d["mat"] = mat;
            return d;
        }

        static Dictionary<string, object> CaptureLabel(Label l, string role)
        {
            var d = NewObj("type", "Label", "role", role, "class", l.GetType().Name, "enabled", SafeBool(() => l.enabled));
            d["isUgui"] = SafeBool(() => l.IsUgui);
            string raw = ""; try { raw = l.Text ?? ""; } catch { }
            d["text"] = raw; d["plain"] = StripRich(raw); d["textHash"] = Fnv1a(raw);
            TMP_Text tmp = LabelTmp(l);
            bool hasTmp = tmp != null;
            d["backend"] = hasTmp ? (SafeBool(() => l.IsUgui) ? "TMP_UGUI" : "TMP") : "Dot";
            d["canRenderChinese"] = SafeBool(() => l.CanRenderChinese);
            d["color"] = ColorArr(SafeColor(() => l.color));
            d["anchor"] = Vec2(SafeV2(() => l.anchor));
            d["scaleLevel"] = SafeInt(() => l.scale);
            d["actualFace"] = SafeStr(() => l.ActualFace.ToString());
            d["face"] = SafeStr(() => l.Face.ToString());
            d["cjkFallbackFace"] = SafeBool(() => l.CjkFallbackFace);

            if (hasTmp)
            {
                FontStyles fs = FontStyles.Normal; try { fs = l.FontStyleNow; } catch { }
                d["fontStyle"] = fs.ToString(); d["fontStyleInt"] = (int)fs;
                d["fontSize"] = SafeF(() => l.FontSize);
                d["fontSizeBase"] = FieldF(tmp, typeof(TMP_Text), "m_fontSizeBase");
                d["fontPx"] = SafeF(() => l.FontPxNow);
                d["fontPxNow"] = SafeF(() => l.FontPxNow);
                d["autoSizing"] = SafeBool(() => l.AutoSizing);
                d["fontSizeMin"] = SafeF(() => l.FontSizeMin);
                d["fontSizeMax"] = SafeF(() => l.FontSizeMax);
                int alInt = -1; try { alInt = l.AlignmentForTest; } catch { }
                d["alignment"] = alInt;
                d["alignmentName"] = alInt >= 0 ? ((TextAlignmentOptions)alInt).ToString() : null;
                Vector4 mp = Vector4.zero; try { mp = l.MarginPx; } catch { }
                d["marginPx"] = L(mp.x, mp.y, mp.z, mp.w);
                Vector4 mr = Vector4.zero; try { object mo = FieldObj(l, typeof(Label), "_margin"); if (mo is Vector4) mr = (Vector4)mo; } catch { }
                d["marginRaw"] = L(mr.x, mr.y, mr.z, mr.w);
                d["characterSpacing"] = SafeF(() => l.CharSpacing);
                d["paragraphSpacing"] = SafeF(() => l.ParagraphSpacingNow);
                d["maxVisibleCharacters"] = SafeInt(() => l.MaxVisibleCharacters);
                TMP_TextInfo ti = null;
                try { ti = FieldObj(tmp, typeof(TMP_Text), "m_textInfo") as TMP_TextInfo; } catch { }
                if (ti != null)
                {
                    d["textInfoAllocated"] = true;
                    d["characterCount"] = ti.characterCount;
                    d["lineCount"] = ti.lineCount;
                }
                else
                {
                    d["textInfoAllocated"] = false;
                    d["characterCount"] = null;
                    d["lineCount"] = null;
                }
                d["wrapping"] = SafeBool(() => l.Wrapping);
                d["wrappingMode"] = SafeInt(() => l.WrappingMode);
                TextOverflowModes of = TextOverflowModes.Overflow; try { of = l.OverflowNow; } catch { }
                d["overflow"] = of.ToString(); d["overflowInt"] = (int)of;
                Dictionary<string, object> font, mat;
                BuildFontAndMat(tmp, out font, out mat);
                d["font"] = font; d["mat"] = mat;
            }
            else
            {
                d["fontStyle"] = null; d["fontStyleInt"] = null; d["fontSize"] = null; d["fontSizeBase"] = null;
                d["fontPx"] = null; d["fontPxNow"] = null; d["autoSizing"] = null; d["fontSizeMin"] = null; d["fontSizeMax"] = null;
                d["alignment"] = null; d["alignmentName"] = null; d["marginPx"] = null; d["marginRaw"] = null;
                d["characterSpacing"] = null; d["paragraphSpacing"] = null; d["maxVisibleCharacters"] = null;
                d["textInfoAllocated"] = false; d["characterCount"] = null; d["lineCount"] = null;
                d["wrapping"] = false; d["wrappingMode"] = -1; d["overflow"] = null; d["overflowInt"] = null;
                d["font"] = null;
                Material dotMat = LabelDotMaterial(l);
                d["mat"] = CaptureMaterial(dotMat);
            }
            d["vAlignTier"] = SafeStr(() => l.VAlignTier.ToString());
            d["vOffsetWorld"] = SafeF(() => l.VOffsetWorld);

            float rawW, rawH; string rawSrc;
            LabelWorldSize(l, out rawW, out rawH, out rawSrc);
            d["worldW"] = rawW; d["worldH"] = rawH; d["worldSizeSource"] = rawSrc;
            d["worldMeasured"] = FieldB(l, typeof(Label), "_measured");
            float? pend = FieldF(l, typeof(Label), "_pendWrapW");
            d["pendingWrapWidth"] = pend;
            d["pendingWrap"] = pend.HasValue && pend.Value >= 0f;
            d["texW"] = FieldI(l, typeof(Label), "_texW"); d["texH"] = FieldI(l, typeof(Label), "_texH");
            d["renderQueue"] = LabelQueueRaw(l);
            d["queueRequested"] = FieldI(l, typeof(Label), "_queue");
            d["lossyScale"] = Vec3(SafeV3(() => l.transform.lossyScale));
            return d;
        }

        static Dictionary<string, object> CaptureImageQuad(ImageQuad q, string role)
        {
            var d = NewObj("type", "ImageQuad", "role", role, "class", q.GetType().Name, "enabled", SafeBool(() => q.enabled));
            Texture tex = null; try { tex = q.Texture; } catch { }
            d["texture"] = tex != null ? tex.name : null;
            d["textureClass"] = tex != null ? tex.GetType().Name : null;
            if (tex != null) { try { d["textureSize"] = L(tex.width, tex.height); } catch { d["textureSize"] = null; } } else d["textureSize"] = null;
            d["worldW"] = SafeF(() => q.WorldW);
            d["worldH"] = SafeF(() => q.WorldH);
            d["aspect"] = FieldF(q, typeof(ImageQuad), "_aspect");
            Vector2 anchor = new Vector2(0.5f, 0.5f); try { anchor = q.anchor; } catch { }
            d["anchor"] = Vec2(anchor);
            Color tint = SafeColor(() => q.Tint);
            d["tint"] = ColorArr(tint);
            d["usesVertexTint"] = SafeBool(() => q.UsesVertexTint);
            object vtc = FieldObj(q, typeof(ImageQuad), "_vertexTintColor");
            d["vertexTintColor"] = vtc is Color ? (object)ColorArr((Color)vtc) : null;
            Color[] corners = null; try { corners = q.CornerColors; } catch { }
            if (corners != null)
            {
                var cl = new List<object>(corners.Length);
                for (int i = 0; i < corners.Length; i++) cl.Add(ColorArr(corners[i]));
                d["cornerColors"] = cl;
            }
            else d["cornerColors"] = null;
            d["cornerColorsOrder"] = "bl,br,tr,tl";
            d["renderQueue"] = SafeInt(() => q.RenderQueue);
            d["fillAmount"] = SafeF(() => q.FillAmount);
            d["grey"] = SafeF(() => q.Grey);
            d["greyField"] = FieldF(q, typeof(ImageQuad), "_grey");
            d["isNineSlice"] = SafeBool(() => q.IsNineSlice);
            try { d["nineSliceBorderWorld"] = L(q.NineSliceBorderWorld.x, q.NineSliceBorderWorld.y, q.NineSliceBorderWorld.z, q.NineSliceBorderWorld.w); } catch { d["nineSliceBorderWorld"] = null; }
            try { d["nineSliceUvBorder"] = L(q.NineSliceUvBorder.x, q.NineSliceUvBorder.y, q.NineSliceUvBorder.z, q.NineSliceUvBorder.w); } catch { d["nineSliceUvBorder"] = null; }
            d["skewX"] = FieldF(q, typeof(ImageQuad), "_skewX");
            d["skewY"] = FieldF(q, typeof(ImageQuad), "_skewY");
            object uv = FieldObj(q, typeof(ImageQuad), "_uv");
            d["uvRect"] = uv is Rect ? (object)L(((Rect)uv).x, ((Rect)uv).y, ((Rect)uv).width, ((Rect)uv).height) : null;
            d["uv1VertexCount"] = SafeInt(() => q.Uv1VertexCount);
            d["usesShineShader"] = SafeBool(() => q.UsesShineShader);
            d["softEdgeKidCount"] = SafeInt(() => q.SoftEdgeKidCount);
            Renderer r = FieldObj(q, typeof(ImageQuad), "_mr") as Renderer;
            if (r == null) { try { r = q.GetComponent<MeshRenderer>(); } catch { } }
            Material m = r != null ? r.sharedMaterial : null;
            d["material"] = CaptureMaterial(m);
            if (r != null)
            {
                var rd = NewObj("enabled", SafeBool(() => r.enabled), "sortingOrder", SafeInt(() => r.sortingOrder),
                    "sortingLayerName", SafeStr(() => r.sortingLayerName), "isVisible", SafeBool(() => r.isVisible));
                Bounds? bb = TryRendererBounds(r);
                if (bb.HasValue) { rd["boundsCenter"] = Vec3(bb.Value.center); rd["boundsSize"] = Vec3(bb.Value.size); }
                d["renderer"] = rd;
            }
            else d["renderer"] = null;
            return d;
        }

        static Dictionary<string, object> CaptureImage(Image img, string role)
        {
            var d = NewObj("type", "Image", "role", role, "class", img.GetType().Name, "enabled", SafeBool(() => img.enabled));
            d["color"] = ColorArr(SafeColor(() => img.color));
            d["raycastTarget"] = SafeBool(() => img.raycastTarget);
            Sprite sp = null; try { sp = img.sprite; } catch { }
            d["sprite"] = sp != null ? sp.name : null;
            d["spriteTexture"] = sp != null && sp.texture != null ? sp.texture.name : null;
            if (sp != null)
            {
                try { Rect r = sp.rect; d["spriteRect"] = L(r.x, r.y, r.width, r.height); } catch { d["spriteRect"] = null; }
                try { Vector4 b = sp.border; d["spriteBorder"] = L(b.x, b.y, b.z, b.w); } catch { d["spriteBorder"] = null; }
                try { d["spritePixelsPerUnit"] = sp.pixelsPerUnit; } catch { }
                try { d["spritePacked"] = sp.packed; } catch { }
            }
            else { d["spriteRect"] = null; d["spriteBorder"] = null; }
            Image.Type it = Image.Type.Simple; try { it = img.type; } catch { }
            d["imageType"] = it.ToString();
            d["fillMethod"] = SafeStr(() => img.fillMethod.ToString());
            d["fillOrigin"] = SafeInt(() => img.fillOrigin);
            d["fillAmount"] = SafeF(() => img.fillAmount);
            d["fillClockwise"] = SafeBool(() => img.fillClockwise);
            d["preserveAspect"] = SafeBool(() => img.preserveAspect);
            d["pixelsPerUnitMultiplier"] = SafeF(() => img.pixelsPerUnitMultiplier);
            d["useSpriteMesh"] = SafeBool(() => img.useSpriteMesh);
            d["alphaHitTestMinimumThreshold"] = SafeF(() => img.alphaHitTestMinimumThreshold);
            Material gm = null; try { gm = img.material; } catch { }
            d["material"] = CaptureMaterial(gm);
            AddCanvasRendererInfo(d, img);
            return d;
        }

        static Dictionary<string, object> CaptureRawImage(RawImage raw, string role)
        {
            var d = NewObj("type", "RawImage", "role", role, "class", raw.GetType().Name, "enabled", SafeBool(() => raw.enabled));
            d["color"] = ColorArr(SafeColor(() => raw.color));
            d["raycastTarget"] = SafeBool(() => raw.raycastTarget);
            Texture tex = null; try { tex = raw.texture; } catch { }
            d["texture"] = tex != null ? tex.name : null;
            d["textureClass"] = tex != null ? tex.GetType().Name : null;
            try { Rect r = raw.uvRect; d["uvRect"] = L(r.x, r.y, r.width, r.height); } catch { d["uvRect"] = null; }
            Material gm = null; try { gm = raw.material; } catch { }
            d["material"] = CaptureMaterial(gm);
            AddCanvasRendererInfo(d, raw);
            return d;
        }

        static Dictionary<string, object> CaptureGraphic(Graphic g, string role)
        {
            var d = NewObj("type", "Graphic", "role", role, "class", g.GetType().Name, "enabled", SafeBool(() => g.enabled));
            d["color"] = ColorArr(SafeColor(() => g.color));
            d["raycastTarget"] = SafeBool(() => g.raycastTarget);
            d["material"] = CaptureMaterial(SafeMaterial(() => g.material));
            // 旧版 uGUI Text（如 D4 壳里真用到）：补几个纯读字段
            var txt = g as Text;
            if (txt != null)
            {
                try { d["text"] = txt.text ?? ""; d["plain"] = StripRich(txt.text ?? ""); d["textHash"] = Fnv1a(txt.text ?? ""); } catch { }
                try { d["font"] = txt.font != null ? txt.font.name : null; } catch { }
                try { d["fontSize"] = txt.fontSize; } catch { }
                try { d["fontStyle"] = txt.fontStyle.ToString(); } catch { }
                try { d["alignment"] = txt.alignment.ToString(); } catch { }
                try { d["supportRichText"] = txt.supportRichText; } catch { }
                try { d["resizeTextForBestFit"] = txt.resizeTextForBestFit; } catch { }
            }
            AddCanvasRendererInfo(d, g);
            return d;
        }

        static void AddCanvasRendererInfo(Dictionary<string, object> d, Graphic g)
        {
            try
            {
                CanvasRenderer cr = g.canvasRenderer;
                if (cr == null) { d["absoluteDepth"] = null; d["relativeDepth"] = null; return; }
                d["absoluteDepth"] = cr.absoluteDepth;
                d["relativeDepth"] = cr.relativeDepth;
                d["cull"] = cr.cull;
            }
            catch { d["absoluteDepth"] = null; d["relativeDepth"] = null; }
        }

        static Dictionary<string, object> CaptureCanvasGroup(CanvasGroup cg)
        {
            var d = NewObj("type", "CanvasGroup", "class", cg.GetType().Name, "enabled", SafeBool(() => cg.enabled));
            d["alpha"] = SafeF(() => cg.alpha);
            d["interactable"] = SafeBool(() => cg.interactable);
            d["blocksRaycasts"] = SafeBool(() => cg.blocksRaycasts);
            d["ignoreParentGroups"] = SafeBool(() => cg.ignoreParentGroups);
            return d;
        }

        static Dictionary<string, object> CaptureSelectable(Selectable s)
        {
            var d = NewObj("type", "Selectable", "class", s.GetType().Name, "enabled", SafeBool(() => s.enabled));
            d["interactable"] = SafeBool(() => s.interactable);
            d["transition"] = SafeStr(() => s.transition.ToString());
            try { d["targetGraphic"] = s.targetGraphic != null ? s.targetGraphic.name : null; } catch { d["targetGraphic"] = null; }
            try
            {
                ColorBlock cb = s.colors;
                d["colors"] = NewObj("normalColor", ColorArr(cb.normalColor), "highlightedColor", ColorArr(cb.highlightedColor),
                    "pressedColor", ColorArr(cb.pressedColor), "selectedColor", ColorArr(cb.selectedColor),
                    "disabledColor", ColorArr(cb.disabledColor), "colorMultiplier", cb.colorMultiplier, "fadeDuration", cb.fadeDuration);
            }
            catch { d["colors"] = null; }
            try { d["navigationMode"] = s.navigation.mode.ToString(); } catch { }
            return d;
        }

        static Dictionary<string, object> CaptureRenderer(Renderer r)
        {
            var d = NewObj("type", "Renderer", "class", r.GetType().Name, "enabled", SafeBool(() => r.enabled));
            d["sortingOrder"] = SafeInt(() => r.sortingOrder);
            d["sortingLayerName"] = SafeStr(() => r.sortingLayerName);
            d["sortingLayerID"] = SafeInt(() => r.sortingLayerID);
            d["isVisible"] = SafeBool(() => r.isVisible);
            d["receiveShadows"] = SafeBool(() => r.receiveShadows);
            Bounds? bb = TryRendererBounds(r);
            if (bb.HasValue) { d["boundsCenter"] = Vec3(bb.Value.center); d["boundsSize"] = Vec3(bb.Value.size); d["boundsExtents"] = Vec3(bb.Value.extents); } else { d["boundsCenter"] = null; d["boundsSize"] = null; d["boundsExtents"] = null; }
            d["material"] = CaptureMaterial(SafeMaterial(() => r.sharedMaterial));
            var names = new List<object>();
            try { var ms = r.sharedMaterials; if (ms != null) for (int i = 0; i < ms.Length; i++) names.Add(ms[i] != null ? ms[i].name : null); } catch { }
            d["sharedMaterials"] = names;
            return d;
        }

        static Dictionary<string, object> CaptureGameWindow(GameWindow w)
        {
            var d = NewObj("type", "GameWindow", "class", w.GetType().Name, "enabled", SafeBool(() => w.enabled));
            d["state"] = SafeStr(() => w.CurrentState.ToString());
            try { d["hasType"] = w.HasType; d["windowType"] = w.HasType ? w.type.ToString() : null; } catch { }
            try { d["hasPlacement"] = w.HasPlacement; d["placement"] = w.HasPlacement ? w.placement.ToString() : null; } catch { }
            try { d["isBaseMenu"] = w.IsBaseMenu; } catch { }
            try { d["closeOnEsc"] = w.closeOnEsc; } catch { }
            try { d["blocksLeftNav"] = w.BlocksLeftNav; } catch { }
            try { d["queueBias"] = w.QueueBias; } catch { }
            try { d["extraScaleSmallScreen"] = w.extraScaleSmallScreen; } catch { }
            return d;
        }

        static void BuildFontAndMat(TMP_Text tmp, out Dictionary<string, object> font, out Dictionary<string, object> mat)
        {
            // 只反射读字段：TMP_Text.fontMaterial getter 会 CreateMaterialInstance + 改 m_sharedMaterial + SetVerticesDirty
            Material shared = FieldObj(tmp, typeof(TMP_Text), "m_sharedMaterial") as Material;
            Material inst = FieldObj(tmp, typeof(TMP_Text), "m_fontMaterial") as Material;
            Material eff = shared != null ? shared : inst;
            if (eff == null) { try { Graphic g = tmp as Graphic; if (g != null) eff = g.material; } catch { } }

            font = NewObj();
            TMP_FontAsset fa = null;
            try { fa = tmp.font; } catch { }
            font["asset"] = fa != null ? fa.name : null;
            var fallbacks = new List<object>();
            if (fa != null)
            {
                try { var list = fa.fallbackFontAssetTable; if (list != null) for (int i = 0; i < list.Count; i++) { var f = list[i]; if (f != null) fallbacks.Add(f.name); } } catch { }
                // 不读 fa.atlasTexture：该 getter 首次会写缓存 m_AtlasTexture（atlasTextures[0]）；字体资产名/材质名已够定位
                try { font["assetMaterial"] = fa.material != null ? fa.material.name : null; } catch { }
            }
            font["fallbackAssets"] = fallbacks;
            font["sharedMaterial"] = shared != null ? shared.name : null;
            font["sharedMaterialBase"] = shared != null ? StripInstance(shared.name) : null;
            font["runtimeMaterial"] = inst != null ? inst.name : null;
            font["runtimeMaterialBase"] = inst != null ? StripInstance(inst.name) : null;
            font["material"] = eff != null ? eff.name : null;
            font["materialBase"] = eff != null ? StripInstance(eff.name) : null;
            // 对应 Label.FontMaterialName 的语义（基名；但不触发实例化）
            font["materialName"] = eff != null ? StripInstance(eff.name) : "";
            font["shader"] = eff != null && eff.shader != null ? eff.shader.name : null;
            font["renderQueue"] = eff != null ? (object)SafeInt(() => eff.renderQueue) : null;
            bool same = false;
            try { same = shared != null && inst != null && shared.GetInstanceID() == inst.GetInstanceID(); } catch { }
            font["runtimeInstanceIsActive"] = same;
            mat = CaptureMaterial(eff);
        }

        static readonly string[] MatColorProps = { "_FaceColor", "_OutlineColor", "_UnderlayColor", "_GlowColor", "_Color", "_Color2", "_FaceColor2" };
        static readonly string[] MatFloatProps = {
            "_OutlineWidth", "_OutlineSoftness", "_FaceDilate", "_FaceSoftness", "_GradientScale",
            "_ScaleRatioA", "_ScaleRatioB", "_ScaleRatioC", "_UnderlayOffsetX", "_UnderlayOffsetY",
            "_UnderlayDilate", "_UnderlaySoftness", "_GlowOffset", "_GlowInner", "_GlowOuter", "_GlowPower",
            "_WeightNormal", "_WeightBold", "_Sharpness", "_VertexOffsetX", "_VertexOffsetY", "_ShaderFlags",
            "_GreyScale", "_Brightness", "_Contrast", "_Saturation", "_Hue_Offset", "_PerspectiveFilter"
        };

        /// <summary>只读抓一份材质：名字/shader/renderQueue + 白名单里的 TMP/通用颜色与浮点参数（HasProperty 后才 Get*）。</summary>
        static Dictionary<string, object> CaptureMaterial(Material m)
        {
            if (m == null) return null;
            string mn = null, sn = null; int rq = -1;
            try { mn = m.name; } catch { }
            try { sn = m.shader != null ? m.shader.name : null; } catch { }
            try { rq = m.renderQueue; } catch { }
            var d = NewObj("name", mn, "baseName", StripInstance(mn), "shader", sn, "renderQueue", rq,
                "instance", mn != null && mn.IndexOf(" (Instance)", StringComparison.Ordinal) >= 0);
            for (int i = 0; i < MatColorProps.Length; i++)
            {
                string p = MatColorProps[i];
                try { if (m.HasProperty(p)) d[p] = ColorArr(m.GetColor(p)); } catch { }
            }
            for (int i = 0; i < MatFloatProps.Length; i++)
            {
                string p = MatFloatProps[i];
                try { if (m.HasProperty(p)) d[p] = m.GetFloat(p); } catch { }
            }
            try { if (m.HasProperty("_MainTex")) { var tex = m.GetTexture("_MainTex"); d["mainTexture"] = tex != null ? tex.name : null; } } catch { }
            return d;
        }

        // ---------- 语义小工具（纯读）
        static TMP_Text LabelTmp(Label l)
        {
            if (l == null) return null;
            try { return FieldObj(l, typeof(Label), "_tmp") as TMP_Text; } catch { return null; }
        }

        static MeshRenderer LabelDotRenderer(Label l)
        {
            if (l == null) return null;
            try { return FieldObj(l, typeof(Label), "_mr") as MeshRenderer; } catch { return null; }
        }

        static Material LabelDotMaterial(Label l)
        {
            var mr = LabelDotRenderer(l);
            if (mr == null) return null;
            try { return mr.sharedMaterial; } catch { return null; }
        }

        static Material LabelEffectiveMaterial(Label l)
        {
            if (l == null) return null;
            TMP_Text tmp = LabelTmp(l);
            if (tmp != null) return TmpEffectiveMaterial(tmp);
            return LabelDotMaterial(l);
        }

        static Material TmpEffectiveMaterial(TMP_Text tmp)
        {
            if (tmp == null) return null;
            Material m = null;
            try { m = FieldObj(tmp, typeof(TMP_Text), "m_sharedMaterial") as Material; } catch { }
            if (m != null) return m;
            try { m = FieldObj(tmp, typeof(TMP_Text), "m_fontMaterial") as Material; } catch { }
            if (m != null) return m;
            try { Graphic g = tmp as Graphic; if (g != null) return g.material; } catch { }
            return null;
        }

        static int LabelQueueRaw(Label l)
        {
            if (l == null) return -1;
            bool ugui = false; try { ugui = l.IsUgui; } catch { }
            if (ugui) return -1;                           // 与 Label.RenderQueue 同口径：uGUI 档没有独立队列
            Material m = LabelEffectiveMaterial(l);
            if (m != null) { try { return m.renderQueue; } catch { } }
            return -1;
        }

        static void LabelWorldSize(Label l, out float w, out float h, out string source)
        {
            w = 0f; h = 0f; source = null;
            if (l == null) return;
            object tmpObj = null;
            try { tmpObj = FieldObj(l, typeof(Label), "_tmp"); } catch { }
            bool tmpDead = tmpObj == null;
            if (!tmpDead)
            {
                var uo = tmpObj as UObject;
                if (uo != null && uo == null) tmpDead = true;   // Unity fake-null（已销毁的 _tmp）
            }
            if (tmpDead)
            {
                int tw = 1, th = 1;
                try { object o = FieldObj(l, typeof(Label), "_texW"); if (o is int) tw = (int)o; object o2 = FieldObj(l, typeof(Label), "_texH"); if (o2 is int) th = (int)o2; } catch { }
                w = tw / 100f; h = th / 100f;             // 与 Label.WorldW/H 的点阵分支逐字同式（PixelsPerUnit=100f）
                source = "Label._texW/_texH/100 (dot backend)";
                return;
            }
            float? tw2 = FieldF(l, typeof(Label), "_tmpW"), th2 = FieldF(l, typeof(Label), "_tmpH");
            w = tw2 ?? 0f; h = th2 ?? 0f;
            source = "Label._tmpW/_tmpH (private raw; 不调 WorldW/WorldH getter，避免兑现待办排版)";
        }

        static float FaceAlpha(Material m)
        {
            if (m == null) return 1f;
            try { if (m.HasProperty("_FaceColor")) return m.GetColor("_FaceColor").a; } catch { }
            return 1f;
        }

        static float? VisualAlpha(Label label, ImageQuad quad, TMP_Text tmp, Graphic graphic, Renderer renderer)
        {
            if (label != null)
            {
                if (tmp != null)
                {
                    Color c = Color.white; try { c = tmp.color; } catch { }
                    return c.a * FaceAlpha(TmpEffectiveMaterial(tmp));
                }
                Color lc = Color.white; try { lc = label.color; } catch { }
                return lc.a;
            }
            if (quad != null)
            {
                try { return quad.Tint.a; } catch { return null; }
            }
            if (tmp != null)
            {
                Color c = Color.white; try { c = tmp.color; } catch { }
                return c.a * FaceAlpha(TmpEffectiveMaterial(tmp));
            }
            if (graphic != null)
            {
                try { return graphic.color.a; } catch { return null; }
            }
            if (renderer != null)
            {
                Material m = SafeMaterial(() => renderer.sharedMaterial);
                if (m != null)
                {
                    try { if (m.HasProperty("_Color")) return m.GetColor("_Color").a; } catch { }
                }
                return 1f;
            }
            return null;
        }

        static int? PrimaryRenderQueue(Label label, ImageQuad quad, TMP_Text tmp, Graphic graphic, Renderer renderer)
        {
            if (label != null) return LabelQueueRaw(label);
            if (quad != null) { try { return quad.RenderQueue; } catch { return null; } }
            if (tmp != null) { Material m = TmpEffectiveMaterial(tmp); if (m != null) { try { return m.renderQueue; } catch { } } return -1; }
            if (graphic != null) { try { Material m = graphic.material; return m != null ? m.renderQueue : -1; } catch { return -1; } }
            if (renderer != null) { Material m = SafeMaterial(() => renderer.sharedMaterial); if (m != null) { try { return m.renderQueue; } catch { } } return -1; }
            return null;
        }

        /// <summary>沿父链求 CanvasGroup.alpha 乘积（含自身）；某级 ignoreParentGroups=true ⇒ 含它之后停（它忽略更上层）。</summary>
        static float CgChainProduct(Transform t, out bool any)
        {
            any = false;
            float prod = 1f;
            Transform cur = t;
            int guard = 0;
            while (cur != null && guard++ < 128)
            {
                CanvasGroup cg = null;
                try { cg = cur.GetComponent<CanvasGroup>(); } catch { }
                if (cg != null)
                {
                    any = true;
                    try { prod *= cg.alpha; } catch { }
                    bool ignore = false; try { ignore = cg.ignoreParentGroups; } catch { }
                    if (ignore) break;
                }
                cur = cur.parent;
            }
            return prod;
        }

        static Canvas FirstCanvasInParents(Transform t)
        {
            try
            {
                var arr = t.GetComponentsInParent<Canvas>(true);
                return arr != null && arr.Length > 0 ? arr[0] : null;
            }
            catch { return null; }
        }

        static Bounds? TryRendererBounds(Renderer r)
        {
            if (r == null) return null;
            try { return r.bounds; } catch { return null; }
        }

        /// <summary>世界空间轴对齐框 → 屏幕像素矩形（非 RT 自绘件估算用）：优先 LayoutSpace.Cam（正交），否则用 LayoutSpace 归一化反推。</summary>
        static float[] WorldBoundsToScreenRect(Vector3 center, float w, float h, out string how)
        {
            Vector3 bl = new Vector3(center.x - w * 0.5f, center.y - h * 0.5f, center.z);
            Vector3 tr = new Vector3(center.x + w * 0.5f, center.y + h * 0.5f, center.z);
            string used;
            Vector2 a = EstimateWorldToScreen(bl, out used);
            Vector2 b = EstimateWorldToScreen(tr, out used);
            how = used;
            float x1 = Mathf.Min(a.x, b.x), y1 = Mathf.Min(a.y, b.y);
            float x2 = Mathf.Max(a.x, b.x), y2 = Mathf.Max(a.y, b.y);
            return new float[] { x1, y1, x2 - x1, y2 - y1 };
        }

        static Vector2 EstimateWorldToScreen(Vector3 world, out string how)
        {
            Camera cam = null;
            try { cam = LayoutSpace.Cam; } catch { }
            if (cam != null && cam.isActiveAndEnabled && cam.orthographic)
            {
                how = "Camera(" + SafeStr(() => cam.name) + ").WorldToScreenPoint(ortho,estimate)";
                try { Vector3 sp = cam.WorldToScreenPoint(world); return new Vector2(sp.x, sp.y); } catch { }
            }
            // 回落：LayoutSpace 的归一化映射（可见高恒 10 世界单位、宽度随宽高比；与相机正交参数无关）
            how = "LayoutSpace.VisibleWidth/VisibleHeight→Screen.width/height(estimate,no active ortho LayoutSpace.Cam)";
            float vw = LayoutSpace.VisibleWidth, vh = LayoutSpace.VisibleHeight;
            return new Vector2((world.x / vw + 0.5f) * Screen.width, (world.y / vh + 0.5f) * Screen.height);
        }

        static string StripInstance(string n)
        {
            if (string.IsNullOrEmpty(n)) return "";
            const string tag = " (Instance)";
            while (n.Length > tag.Length && n.EndsWith(tag, StringComparison.Ordinal)) n = n.Substring(0, n.Length - tag.Length);
            return n;
        }

        /// <summary>粗去富文本标签：去掉成对尖括号段（不处理 noparse / 转义 / sprite）；仅作 plain 提示。</summary>
        static string StripRich(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == '<')
                {
                    int close = s.IndexOf('>', i + 1);
                    if (close > i + 1)
                    {
                        // 只把形如 <tag...> 的当标签（下一个字符是字母或 '/'）；"<3" 这类保留
                        char nx = s[i + 1];
                        if (nx == '/' || nx == '#' || (nx >= 'a' && nx <= 'z') || (nx >= 'A' && nx <= 'Z'))
                        {
                            i = close + 1;
                            continue;
                        }
                    }
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        /// <summary>确定性文本哈希（FNV-1a 64，UTF-16 code unit 低字节后高字节），跨进程稳定；返回 16 位小写 hex。</summary>
        static string Fnv1a(string s)
        {
            if (s == null) s = "";
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                h ^= (byte)(c & 0xFF); h *= 1099511628211UL;
                h ^= (byte)((c >> 8) & 0xFF); h *= 1099511628211UL;
            }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        // ============================================================ watch
        sealed class WatchTarget
        {
            public string Key;
            public string Path;
            public GameObject Go;
            public Transform T;
            public RectTransform Rt;
            public Label Label;
            public ImageQuad Quad;
            public TMP_Text Tmp;         // Label._tmp 优先；否则本 GO 的第一个 TMP_Text
            public Graphic Graphic;      // 本 GO 的第一个非 TMP 的 Graphic（Image/RawImage/Text…）
            public Image Image;
            public Renderer Renderer;    // 主视觉的 Renderer（直接 / ImageQuad._mr / TMP 子件）
            public CanvasGroup SelfCg;
            public readonly List<CanvasGroup> CgChain = new List<CanvasGroup>();
            public readonly HashSet<string> Unsupported = new HashSet<string>();
            public bool Lost;
        }

        sealed class WatchGroup
        {
            public string Name;
            public int Seq;
            public double StartMs;
            public long StartUtcMs;
            public double StartAppTime;
            public int StartFrame;
            public double MaxMs;
            public int MaxFrames;
            public int MaxLines;
            public int MaxChars;
            public string EndOn;
            public List<string> Props;
            public readonly List<WatchTarget> Targets = new List<WatchTarget>();
            public readonly List<string> TargetKeys = new List<string>();
            public readonly Dictionary<string, object> TargetPaths = new Dictionary<string, object>();
            public readonly List<string> UnsupportedGlobal = new List<string>();
            public readonly HashSet<string> UnsupportedGlobalSet = new HashSet<string>();
            public readonly List<string> UnsupportedPairs = new List<string>();
            public readonly StringBuilder Lines = new StringBuilder();
            public int Frames;
            public int Samples;
            public int LostCount;
            public bool Truncated;
            public string StopReason;
        }

        static bool IsKnownProp(string p)
        {
            for (int i = 0; i < SupportedProps.Length; i++) if (SupportedProps[i] == p) return true;
            return false;
        }

        static List<string> ParseProps(Dictionary<string, object> d)
        {
            var rawList = new List<string>();
            object raw = null;
            if (!d.TryGetValue("props", out raw)) d.TryGetValue("properties", out raw);
            if (raw is List<object>)
            {
                var lo = (List<object>)raw;
                for (int i = 0; i < lo.Count; i++)
                {
                    string s = lo[i] as string;
                    if (!string.IsNullOrEmpty(s)) rawList.Add(s.Trim());
                }
            }
            else if (raw is string)
            {
                string s = (string)raw;
                string[] parts = s.Split(new char[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++) rawList.Add(parts[i].Trim());
            }
            var result = new List<string>();
            var seen = new HashSet<string>();
            for (int i = 0; i < rawList.Count; i++)
            {
                string p = rawList[i];
                if (p.Length == 0) continue;
                if (seen.Add(p)) result.Add(p);
            }
            if (result.Count == 0) result.AddRange(DefaultWatchProps);
            return result;
        }

        static WatchTarget BuildWatchTarget(ResolvedNode rn, HashSet<string> usedKeys)
        {
            var go = rn.Go;
            if (go == null) return null;
            var wt = new WatchTarget();
            wt.Key = UniqueKey(rn.BaseKey, usedKeys);
            wt.Path = PathOf(go.transform);
            wt.Go = go;
            wt.T = go.transform;
            wt.Rt = wt.T as RectTransform;
            try
            {
                wt.Label = go.GetComponent<Label>();
                wt.Quad = go.GetComponent<ImageQuad>();
                TMP_Text[] tmps = go.GetComponents<TMP_Text>();
                TMP_Text labelTmp = wt.Label != null ? LabelTmp(wt.Label) : null;
                wt.Tmp = labelTmp != null ? labelTmp : (tmps.Length > 0 ? tmps[0] : null);
                Graphic[] gs = go.GetComponents<Graphic>();
                for (int i = 0; i < gs.Length; i++)
                {
                    var g = gs[i];
                    if (g == null || g is TMP_Text) continue;
                    if (wt.Graphic == null) wt.Graphic = g;
                    if (wt.Image == null && g is Image) wt.Image = (Image)g;
                }
                Renderer[] rs = go.GetComponents<Renderer>();
                wt.Renderer = rs.Length > 0 ? rs[0] : null;
                if (wt.Renderer == null && wt.Quad != null) wt.Renderer = FieldObj(wt.Quad, typeof(ImageQuad), "_mr") as Renderer;
                if (wt.Renderer == null && wt.Tmp != null) { try { wt.Renderer = wt.Tmp.GetComponent<Renderer>(); } catch { } }
                wt.SelfCg = go.GetComponent<CanvasGroup>();
                // CanvasGroup 链：自身 → 父链；遇到 ignoreParentGroups=true 的（含它）就停
                Transform cur = wt.T;
                int guard = 0;
                while (cur != null && guard++ < 128)
                {
                    CanvasGroup c = cur.GetComponent<CanvasGroup>();
                    if (c != null)
                    {
                        wt.CgChain.Add(c);
                        bool ign = false; try { ign = c.ignoreParentGroups; } catch { }
                        if (ign) break;
                    }
                    cur = cur.parent;
                }
            }
            catch (Exception e)
            {
                NoteError("exception", wt.Key, "BuildWatchTarget: " + e.GetType().Name + ": " + e.Message);
            }
            return wt;
        }

        /// <summary>props 适用性（未知 prop 先由 IsKnownProp 挡掉）；不支持时给出人可读理由。</summary>
        static bool PropApplicable(WatchTarget wt, string p, out string why)
        {
            why = null;
            switch (p)
            {
                case "cgAlphaChain": case "x": case "y": case "worldX": case "worldY":
                case "scaleX": case "scaleY": case "lossyScaleX": case "lossyScaleY":
                case "activeSelf": case "activeInHierarchy":
                    return true;
                case "alpha":
                    if (wt.Label != null || wt.Quad != null || wt.Tmp != null || wt.Graphic != null || wt.Renderer != null || wt.CgChain.Count > 0) return true;
                    why = "no visual component / CanvasGroup to read alpha from"; return false;
                case "text": case "textHash":
                    if (wt.Label != null || wt.Tmp != null) return true;
                    why = "needs Label or TMP_Text"; return false;
                case "cgAlphaSelf": if (wt.SelfCg != null) return true; why = "no CanvasGroup on this GameObject"; return false;
                case "sizeW": case "sizeH": case "worldW": case "worldH":
                    if (wt.Rt != null || wt.Label != null || wt.Quad != null) return true;
                    why = "needs RectTransform / Label / ImageQuad"; return false;
                case "tint": case "tintR": case "tintG": case "tintB": case "tintA":
                    if (wt.Quad != null || wt.Tmp != null || wt.Graphic != null || wt.Label != null) return true;
                    why = "no ImageQuad/TMP/Graphic/Label color source"; return false;
                case "grey": if (wt.Quad != null) return true; why = "only ImageQuad exposes Grey(_GreyScale)"; return false;
                case "fill":
                    if (wt.Quad != null || wt.Image != null) return true;
                    why = "needs ImageQuad or UnityEngine.UI.Image"; return false;
                case "renderQueue":
                    if (wt.Label != null || wt.Quad != null || wt.Tmp != null || wt.Graphic != null || wt.Renderer != null) return true;
                    why = "no material/renderer"; return false;
                case "absoluteDepth":
                    if (wt.Tmp != null || wt.Graphic != null) return true;
                    why = "needs TMP_Text/Graphic canvasRenderer"; return false;
                case "fontSize": case "fontSizeMin": case "fontSizeMax": case "autoSizing":
                    if (wt.Label != null || wt.Tmp != null) return true;
                    why = "needs Label or TMP_Text"; return false;
                case "fontPx":
                    if (wt.Label != null) return true;
                    why = "only Label exposes FontPxNow"; return false;
                case "color": case "colorR": case "colorG": case "colorB": case "colorA":
                    if (wt.Label != null || wt.Tmp != null || wt.Quad != null || wt.Graphic != null) return true;
                    why = "no Label/TMP/ImageQuad/Graphic color"; return false;
                case "enabled":
                    if (wt.Label != null || wt.Quad != null || wt.Tmp != null || wt.Graphic != null || wt.SelfCg != null || wt.Renderer != null) return true;
                    why = "no primary behaviour/renderer"; return false;
                case "rendererEnabled": case "sortingOrder":
                    if (wt.Renderer != null) return true;
                    why = "no Renderer attached/resolved"; return false;
                default: why = "unknown prop"; return false;
            }
        }

        static void HandleWatchBegin(int seq, Dictionary<string, object> d, string name)
        {
            if (_active != null) FinishWatch("superseded");
            _collectErrors = null;
            if (string.IsNullOrEmpty(name)) name = "watch_" + seq;

            double startMs = NowMs();
            long startUtc = UtcMs();
            double startApp = (double)Time.time;
            int startFrame = Time.frameCount;
            WriteMarkerLine(seq, name, "watch_begin", null);   // 立即写 marker，先定锚

            var index = SceneIndex.Build();
            List<object> unresolved;
            var resolved = ResolveTargets(TargetsFromControl(d), index, out unresolved);
            var requested = ParseProps(d);
            double maxMs = GetDouble(d, "max_ms", double.NaN);
            if (double.IsNaN(maxMs)) maxMs = GetDouble(d, "ms", double.NaN);
            if (double.IsNaN(maxMs)) maxMs = GetDouble(d, "duration_ms", 10000.0);
            if (maxMs <= 0.0) maxMs = 10000.0;
            int maxFrames = GetInt(d, "max_frames", 0);
            if (maxFrames < 0) maxFrames = 0;
            int maxLines = GetInt(d, "max_lines", 200000);
            if (maxLines <= 0) maxLines = 200000;
            string endOn = GetStr(d, "end_on", "watch_end");
            if (string.IsNullOrEmpty(endOn)) endOn = "watch_end";

            var g = new WatchGroup
            {
                Name = name, Seq = seq, StartMs = startMs, StartUtcMs = startUtc, StartAppTime = startApp, StartFrame = startFrame,
                MaxMs = maxMs, MaxFrames = maxFrames, MaxLines = maxLines, MaxChars = 96 * 1024 * 1024, EndOn = endOn, Props = new List<string>()
            };

            // props：未知名字写一次 error；已知的进采样白名单
            for (int i = 0; i < requested.Count; i++)
            {
                string p = requested[i];
                if (!IsKnownProp(p))
                {
                    if (g.UnsupportedGlobalSet.Add(p)) g.UnsupportedGlobal.Add(p);
                    NoteError("unsupported", null, "watch prop '" + p + "' 不在支持白名单内（见 meta.watchPropsSupported）", "gp:" + p, p, "prop");
                    continue;
                }
                g.Props.Add(p);
            }

            var usedKeys = new HashSet<string>();
            for (int i = 0; i < resolved.Count; i++)
            {
                var wt = BuildWatchTarget(resolved[i], usedKeys);
                if (wt == null) continue;
                for (int pi = 0; pi < g.Props.Count; pi++)
                {
                    string p = g.Props[pi];
                    string why;
                    if (!PropApplicable(wt, p, out why))
                    {
                        wt.Unsupported.Add(p);
                        string pair = wt.Key + ":" + p;
                        if (g.UnsupportedPairs != null) g.UnsupportedPairs.Add(pair);
                        NoteError("unsupported", wt.Key, "prop '" + p + "' 不适用于该目标（" + why + "）", "tp:" + pair, p, "target");
                    }
                }
                g.Targets.Add(wt);
                g.TargetKeys.Add(wt.Key);
                g.TargetPaths[wt.Key] = wt.Path;
            }

            _active = g;
            if (g.Targets.Count == 0)
            {
                FinishWatch("no_targets");
            }

            var a = NewAck(seq, "watch_begin", name, true);
            a["props"] = new List<string>(g.Props);
            a["targets"] = new List<string>(g.TargetKeys);
            a["target_paths"] = g.TargetPaths;
            a["max_ms"] = g.MaxMs;
            a["end_on"] = g.EndOn;
            a["unsupported_props"] = new List<string>(g.UnsupportedGlobal);
            a["started"] = g.Targets.Count > 0;
            if (unresolved.Count > 0) a["unresolved_count"] = unresolved.Count;
            WriteLine(RtJson.Serialize(a));
        }

        static void HandleWatchEnd(int seq, string name)
        {
            if (_active == null)
            {
                var a0 = NewAck(seq, "watch_end", name, true);
                a0["active"] = false;
                a0["note"] = "no active watch group";
                WriteLine(RtJson.Serialize(a0));
                return;
            }
            string groupName = _active.Name;
            WatchGroup g = FinishWatch("watch_end");
            var a = NewAck(seq, "watch_end", name, true);
            a["group"] = g != null ? g.Name : groupName;
            if (g != null)
            {
                a["frames"] = g.Frames; a["samples"] = g.Samples; a["truncated"] = g.Truncated; a["reason"] = g.StopReason ?? "watch_end";
            }
            WriteLine(RtJson.Serialize(a));
        }

        static WatchGroup FinishWatch(string reason)
        {
            var g = _active;
            if (g == null) return null;
            _active = null;
            g.StopReason = reason;
            try
            {
                if (g.Lines.Length > 0)
                {
                    if (_writer != null) { _writer.Write(g.Lines.ToString()); g.Lines.Length = 0; }
                    else g.Lines.Length = 0;
                }
                if (_writer != null) _writer.Flush();
            }
            catch { }
            double nowMs = NowMs();
            var gd = NewObj(
                "kind", "group_done", "group", g.Name, "marker_run", g.Name, "seq", g.Seq,
                "frames", g.Frames, "samples", g.Samples, "lines", g.Samples,
                "targets", g.Targets.Count, "target_keys", new List<string>(g.TargetKeys), "target_paths", g.TargetPaths,
                "props", new List<string>(g.Props),
                "t_ms", nowMs, "rel_ms", Math.Max(0.0, nowMs - g.StartMs),
                "t0_ms", g.StartMs, "t0_utc_ms", g.StartUtcMs,
                "app_time_s", (double)Time.time, "app_rel_s", (double)Time.time - g.StartAppTime, "t0_app_time_s", g.StartAppTime,
                "frame", Time.frameCount, "start_frame", g.StartFrame, "utc_ms", UtcMs(),
                "reason", reason, "truncated", g.Truncated, "max_ms", g.MaxMs, "max_frames", g.MaxFrames, "end_on", g.EndOn,
                "unsupported_props", new List<string>(g.UnsupportedGlobal), "unsupported_pairs", new List<string>(g.UnsupportedPairs),
                "lost_targets", g.LostCount
            );
            WriteLine(RtJson.Serialize(gd));
            return g;
        }

        static void SampleWatch()
        {
            var g = _active;
            if (g == null) return;
            double nowMs = NowMs();
            double utcMs = UtcMs();
            int frame = Time.frameCount;
            float scaledDt = Time.deltaTime * 1000f, unscaledDt = Time.unscaledDeltaTime * 1000f, ts = Time.timeScale;
            double appTime = (double)Time.time;
            double relMs = nowMs - g.StartMs; if (relMs < 0) relMs = 0;
            double appRel = appTime - g.StartAppTime; if (appRel < 0) appRel = 0;

            g.Frames++;
            int alive = 0;
            var sb = g.Lines;
            for (int ti = 0; ti < g.Targets.Count; ti++)
            {
                var wt = g.Targets[ti];
                if (wt.Lost) continue;
                if (wt.Go == null)
                {
                    wt.Lost = true; g.LostCount++;
                    NoteError("target_lost", wt.Key, "watch 中目标对象已销毁/为空，停止采样该目标", "lost:" + wt.Key);
                    continue;
                }
                alive++;
                int mark = sb.Length;   // 半途异常时回滚这一条，别把残缺 JSON 留进缓冲
                try
                {
                    sb.Append("{\"kind\":\"sample\",\"marker_run\":\"").Append(Esc(g.Name)).Append("\",\"group\":\"").Append(Esc(g.Name))
                      .Append("\",\"target\":\"").Append(Esc(wt.Key)).Append("\",\"path\":\"").Append(Esc(wt.Path)).Append('"');
                    sb.Append(",\"frame\":").Append(frame);
                    sb.Append(",\"t_ms\":").Append(Dv(nowMs));
                    sb.Append(",\"rel_ms\":").Append(Dv(relMs));
                    sb.Append(",\"app_time_s\":").Append(Dv(appTime));
                    sb.Append(",\"app_rel_s\":").Append(Dv(appRel));
                    sb.Append(",\"scaled_dt_ms\":").Append(F(scaledDt));
                    sb.Append(",\"unscaled_dt_ms\":").Append(F(unscaledDt));
                    sb.Append(",\"time_scale\":").Append(F(ts));
                    sb.Append(",\"utc_ms\":").Append(utcMs);
                    sb.Append(",\"props\":{");
                    for (int pi = 0; pi < g.Props.Count; pi++)
                    {
                        string p = g.Props[pi];
                        if (pi > 0) sb.Append(',');
                        sb.Append('"').Append(p).Append("\":");
                        if (wt.Unsupported.Contains(p))
                        {
                            sb.Append("null");
                            continue;
                        }
                        try { AppendWatchValue(sb, wt, p); }
                        catch (Exception pe)
                        {
                            sb.Append("null");
                            NoteError("exception", wt.Key, "watch prop '" + p + "': " + pe.GetType().Name + ": " + pe.Message, "watch_exc:" + wt.Key + ":" + p, p, "target");
                        }
                    }
                    sb.Append("}}\n");
                    g.Samples++;
                }
                catch (Exception e)
                {
                    sb.Length = mark;
                    NoteError("exception", wt.Key, "sample: " + e.GetType().Name + ": " + e.Message, "sample_exc:" + wt.Key);
                }
            }

            if (alive == 0 && g.Targets.Count > 0)
            {
                FinishWatch("targets_destroyed");
                return;
            }
            if (g.Samples >= g.MaxLines || g.Lines.Length > g.MaxChars)
            {
                g.Truncated = true;
                NoteError("watch_truncated", null, "watch '" + g.Name + "' hit line/char cap (samples=" + g.Samples + ", max_lines=" + g.MaxLines + ")", "trunc:" + g.Name);
                FinishWatch("max_lines");
                return;
            }
            if (g.MaxFrames > 0 && g.Frames >= g.MaxFrames) { FinishWatch("max_frames"); return; }
            if (nowMs - g.StartMs >= g.MaxMs) { FinishWatch("timeout"); return; }
        }

        /// <summary>把一个 watch prop 的当前值（只读 getter）追加到 sample 的 props 对象里（不带 key、不带逗号）。</summary>
        static void AppendWatchValue(StringBuilder sb, WatchTarget wt, string p)
        {
            Transform t = wt.T;
            switch (p)
            {
                case "alpha": sb.Append(F(WatchEffectiveAlpha(wt))); return;
                case "cgAlphaSelf": sb.Append(F(wt.SelfCg != null ? wt.SelfCg.alpha : 1f)); return;
                case "cgAlphaChain": sb.Append(F(WatchCgChain(wt))); return;
                case "x": sb.Append(F(t.localPosition.x)); return;
                case "y": sb.Append(F(t.localPosition.y)); return;
                case "worldX": sb.Append(F(t.position.x)); return;
                case "worldY": sb.Append(F(t.position.y)); return;
                case "scaleX": sb.Append(F(t.localScale.x)); return;
                case "scaleY": sb.Append(F(t.localScale.y)); return;
                case "lossyScaleX": sb.Append(F(t.lossyScale.x)); return;
                case "lossyScaleY": sb.Append(F(t.lossyScale.y)); return;
                case "sizeW": sb.Append(F(WatchSizeW(wt))); return;
                case "sizeH": sb.Append(F(WatchSizeH(wt))); return;
                case "worldW": sb.Append(F(WatchSizeW(wt) * Mathf.Abs(t.lossyScale.x))); return;
                case "worldH": sb.Append(F(WatchSizeH(wt) * Mathf.Abs(t.lossyScale.y))); return;
                case "tint": AppendColor(sb, WatchTint(wt)); return;
                case "tintR": sb.Append(F(WatchTint(wt).r)); return;
                case "tintG": sb.Append(F(WatchTint(wt).g)); return;
                case "tintB": sb.Append(F(WatchTint(wt).b)); return;
                case "tintA": sb.Append(F(WatchTint(wt).a)); return;
                case "grey": sb.Append(F(wt.Quad != null ? wt.Quad.Grey : -1f)); return;
                case "fill":
                    if (wt.Quad != null) sb.Append(F(wt.Quad.FillAmount));
                    else if (wt.Image != null) sb.Append(F(wt.Image.fillAmount));
                    else sb.Append("null");
                    return;
                case "renderQueue": sb.Append(WatchRenderQueue(wt)); return;
                case "absoluteDepth":
                    {
                        CanvasRenderer cr = null;
                        if (wt.Tmp != null) cr = wt.Tmp.canvasRenderer; else if (wt.Graphic != null) cr = wt.Graphic.canvasRenderer;
                        if (cr != null) sb.Append(cr.absoluteDepth); else sb.Append("null");
                        return;
                    }
                case "fontSize": sb.Append(F(WatchFontSize(wt))); return;
                case "fontPx": sb.Append(F(wt.Label != null ? wt.Label.FontPxNow : 0f)); return;
                case "fontSizeMin": sb.Append(F(WatchFontSizeMin(wt))); return;
                case "fontSizeMax": sb.Append(F(WatchFontSizeMax(wt))); return;
                case "autoSizing": sb.Append(WatchAutoSizing(wt) ? "true" : "false"); return;
                case "color": AppendColor(sb, WatchColor(wt)); return;
                case "colorR": sb.Append(F(WatchColor(wt).r)); return;
                case "colorG": sb.Append(F(WatchColor(wt).g)); return;
                case "colorB": sb.Append(F(WatchColor(wt).b)); return;
                case "colorA": sb.Append(F(WatchColor(wt).a)); return;
                case "textHash": RtJson.AppendQuoted(sb, Fnv1a(WatchTextRaw(wt))); return;
                case "text": RtJson.AppendQuoted(sb, WatchTextRaw(wt)); return;
                case "activeSelf": sb.Append(wt.Go.activeSelf ? "true" : "false"); return;
                case "activeInHierarchy": sb.Append(wt.Go.activeInHierarchy ? "true" : "false"); return;
                case "enabled": sb.Append(WatchEnabled(wt) ? "true" : "false"); return;
                case "rendererEnabled": sb.Append(wt.Renderer != null && wt.Renderer.enabled ? "true" : "false"); return;
                case "sortingOrder": sb.Append(wt.Renderer != null ? wt.Renderer.sortingOrder : 0); return;
                default: sb.Append("null"); return;
            }
        }

        static float WatchCgChain(WatchTarget wt)
        {
            float v = 1f;
            var chain = wt.CgChain;
            for (int i = 0; i < chain.Count; i++) { var c = chain[i]; if (c != null) v *= c.alpha; }
            return v;
        }

        static float? WatchVisualAlpha(WatchTarget wt)
        {
            if (wt.Label != null)
            {
                if (wt.Tmp != null) return wt.Tmp.color.a * FaceAlpha(TmpEffectiveMaterial(wt.Tmp));
                return wt.Label.color.a;
            }
            if (wt.Quad != null) return wt.Quad.Tint.a;
            if (wt.Tmp != null) return wt.Tmp.color.a * FaceAlpha(TmpEffectiveMaterial(wt.Tmp));
            if (wt.Graphic != null) return wt.Graphic.color.a;
            if (wt.Renderer != null)
            {
                Material m = wt.Renderer.sharedMaterial;
                if (m != null) { try { if (m.HasProperty("_Color")) return m.GetColor("_Color").a; } catch { } }
                return 1f;
            }
            return null;
        }

        static float WatchEffectiveAlpha(WatchTarget wt)
        {
            float chain = WatchCgChain(wt);
            float? va = WatchVisualAlpha(wt);
            return chain * (va ?? 1f);
        }

        static float WatchSizeW(WatchTarget wt)
        {
            if (wt.Rt != null) return wt.Rt.rect.width;
            if (wt.Label != null) { float w, h; string s; LabelWorldSize(wt.Label, out w, out h, out s); return w; }
            if (wt.Quad != null) return wt.Quad.WorldW;
            return 0f;
        }

        static float WatchSizeH(WatchTarget wt)
        {
            if (wt.Rt != null) return wt.Rt.rect.height;
            if (wt.Label != null) { float w, h; string s; LabelWorldSize(wt.Label, out w, out h, out s); return h; }
            if (wt.Quad != null) return wt.Quad.WorldH;
            return 0f;
        }

        static Color WatchTint(WatchTarget wt)
        {
            if (wt.Quad != null) return wt.Quad.Tint;
            if (wt.Tmp != null) return wt.Tmp.color;
            if (wt.Graphic != null) return wt.Graphic.color;
            if (wt.Label != null) return wt.Label.color;
            return Color.white;
        }

        static Color WatchColor(WatchTarget wt)
        {
            if (wt.Label != null) return wt.Label.color;
            if (wt.Tmp != null) return wt.Tmp.color;
            if (wt.Quad != null) return wt.Quad.Tint;
            if (wt.Graphic != null) return wt.Graphic.color;
            return Color.white;
        }

        static string WatchRenderQueue(WatchTarget wt)
        {
            if (wt.Label != null) return LabelQueueRaw(wt.Label).ToString(CultureInfo.InvariantCulture);
            if (wt.Quad != null) return wt.Quad.RenderQueue.ToString(CultureInfo.InvariantCulture);
            if (wt.Tmp != null) { Material m = TmpEffectiveMaterial(wt.Tmp); return (m != null ? m.renderQueue : -1).ToString(CultureInfo.InvariantCulture); }
            if (wt.Graphic != null) { Material m = null; try { m = wt.Graphic.material; } catch { } return (m != null ? m.renderQueue : -1).ToString(CultureInfo.InvariantCulture); }
            if (wt.Renderer != null) { Material m = wt.Renderer.sharedMaterial; return (m != null ? m.renderQueue : -1).ToString(CultureInfo.InvariantCulture); }
            return "null";
        }

        static float WatchFontSize(WatchTarget wt)
        {
            if (wt.Label != null) return wt.Label.FontSize;
            if (wt.Tmp != null) return wt.Tmp.fontSize;
            return 0f;
        }
        static float WatchFontSizeMin(WatchTarget wt)
        {
            if (wt.Label != null) return wt.Label.FontSizeMin;
            if (wt.Tmp != null) return wt.Tmp.fontSizeMin;
            return 0f;
        }
        static float WatchFontSizeMax(WatchTarget wt)
        {
            if (wt.Label != null) return wt.Label.FontSizeMax;
            if (wt.Tmp != null) return wt.Tmp.fontSizeMax;
            return 0f;
        }
        static bool WatchAutoSizing(WatchTarget wt)
        {
            if (wt.Label != null) return wt.Label.AutoSizing;
            if (wt.Tmp != null) return wt.Tmp.enableAutoSizing;
            return false;
        }
        static string WatchTextRaw(WatchTarget wt)
        {
            if (wt.Label != null) return wt.Label.Text ?? "";
            if (wt.Tmp != null) return wt.Tmp.text ?? "";
            return "";
        }
        static bool WatchEnabled(WatchTarget wt)
        {
            if (wt.Label != null) return wt.Label.enabled;
            if (wt.Quad != null) return wt.Quad.enabled;
            if (wt.Tmp != null) return wt.Tmp.enabled;
            if (wt.Graphic != null) return wt.Graphic.enabled;
            if (wt.SelfCg != null) return wt.SelfCg.enabled;
            if (wt.Renderer != null) return wt.Renderer.enabled;
            return false;
        }

        static void AppendColor(StringBuilder sb, Color c)
        {
            sb.Append('[').Append(F(c.r)).Append(',').Append(F(c.g)).Append(',').Append(F(c.b)).Append(',').Append(F(c.a)).Append(']');
        }

        // ============================================================ 反射只读辅助（带缓存；缺字段/异常写 error 一次）
        static readonly Dictionary<string, FieldInfo> FieldCache = new Dictionary<string, FieldInfo>();

        static FieldInfo FindField(Type type, string name)
        {
            Type cur = type;
            int guard = 0;
            while (cur != null && cur != typeof(object) && guard++ < 32)
            {
                FieldInfo f = cur.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (f != null) return f;
                cur = cur.BaseType;
            }
            return null;
        }

        static object FieldObj(object obj, Type type, string name)
        {
            if (obj == null) return null;
            string key = type.FullName + "." + name;
            FieldInfo f;
            if (!FieldCache.TryGetValue(key, out f))
            {
                f = FindField(type, name);
                FieldCache[key] = f;
                if (f == null) NoteError("unsupported", null, "reflect_missing: " + key + "（TMP/复刻版本字段名变了？）", "reflect_field:" + key, null, "reflect");
            }
            if (f == null) return null;
            try { return f.GetValue(obj); }
            catch (Exception e)
            {
                NoteError("exception", null, "reflect_read_failed: " + key + ": " + e.Message, "reflect_read:" + key);
                return null;
            }
        }

        static float? FieldF(object obj, Type type, string name) { object v = FieldObj(obj, type, name); if (v is float) return (float)v; return null; }
        static int? FieldI(object obj, Type type, string name) { object v = FieldObj(obj, type, name); if (v is int) return (int)v; return null; }
        static bool? FieldB(object obj, Type type, string name) { object v = FieldObj(obj, type, name); if (v is bool) return (bool)v; return null; }

        // 安全读（Unity 对象被销毁后碰 getter 可能抛 MissingReferenceException；探针绝不外抛）
        static string SafeStr(Func<string> f) { try { return f(); } catch { return null; } }
        static bool SafeBool(Func<bool> f, bool fallback = false) { try { return f(); } catch { return fallback; } }
        static int SafeInt(Func<int> f, int fallback = 0) { try { return f(); } catch { return fallback; } }
        static float SafeF(Func<float> f, float fallback = 0f) { try { return f(); } catch { return fallback; } }
        static Vector3 SafeV3(Func<Vector3> f) { try { return f(); } catch { return Vector3.zero; } }
        static Vector2 SafeV2(Func<Vector2> f) { try { return f(); } catch { return Vector2.zero; } }
        static Color SafeColor(Func<Color> f) { try { return f(); } catch { return Color.white; } }
        static Material SafeMaterial(Func<Material> f) { try { return f(); } catch { return null; } }
        static string SafeUnityVersion() { try { return Application.unityVersion; } catch { return null; } }

        // ============================================================ 小工具（JSON 构造）
        static Dictionary<string, object> NewObj(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }
        static List<object> L(params object[] items) { return new List<object>(items); }
        static List<object> Vec3(Vector3 v) { return new List<object> { v.x, v.y, v.z }; }
        static List<object> Vec2(Vector2 v) { return new List<object> { v.x, v.y }; }
        static List<object> ColorArr(Color c) { return new List<object> { c.r, c.g, c.b, c.a }; }

        static string GetStr(Dictionary<string, object> d, string key, string fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v) && v is string) return (string)v;
            return fallback;
        }
        static int GetInt(Dictionary<string, object> d, string key, int fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v))
            {
                if (v is double) { double x = (double)v; if (x >= int.MinValue && x <= int.MaxValue) return (int)Math.Round(x); }
                if (v is int) return (int)v;
                if (v is long) return (int)(long)v;
                string s = v as string; int r; if (s != null && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out r)) return r;
            }
            return fallback;
        }
        static double GetDouble(Dictionary<string, object> d, string key, double fallback)
        {
            object v;
            if (d != null && d.TryGetValue(key, out v))
            {
                if (v is double) return (double)v;
                if (v is int) return (double)(int)v;
                if (v is long) return (double)(long)v;
                string s = v as string; double r; if (s != null && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out r)) return r;
            }
            return fallback;
        }
        static string SafeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "snapshot";
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length && sb.Length < 120; i++)
            {
                char c = name[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.';
                sb.Append(ok ? c : '_');
            }
            string s = sb.ToString().Trim('.');
            if (s.Length == 0) s = "snapshot";
            return s;
        }

        // ============================================================ 迷你 JSON 解析（控制行用；无外部依赖）
        static class MiniJson
        {
            public static object Parse(string s)
            {
                int i = 0;
                SkipWs(s, ref i);
                object v = ParseValue(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length) throw new FormatException("trailing characters at " + i);
                return v;
            }

            static void SkipWs(string s, ref int i)
            {
                while (i < s.Length)
                {
                    char c = s[i];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF') { i++; continue; }
                    break;
                }
            }

            static object ParseValue(string s, ref int i)
            {
                if (i >= s.Length) throw new FormatException("unexpected end of JSON");
                char c = s[i];
                if (c == '{') return ParseObject(s, ref i);
                if (c == '[') return ParseArray(s, ref i);
                if (c == '"') return ParseString(s, ref i);
                if (Match(s, i, "true")) { i += 4; return true; }
                if (Match(s, i, "false")) { i += 5; return false; }
                if (Match(s, i, "null")) { i += 4; return null; }
                if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber(s, ref i);
                throw new FormatException("unexpected char '" + c + "' at " + i);
            }

            static bool Match(string s, int i, string lit)
            {
                return i + lit.Length <= s.Length && string.CompareOrdinal(s, i, lit, 0, lit.Length) == 0;
            }

            static Dictionary<string, object> ParseObject(string s, ref int i)
            {
                var d = new Dictionary<string, object>();
                i++; // {
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return d; }
                while (true)
                {
                    SkipWs(s, ref i);
                    if (i >= s.Length || s[i] != '"') throw new FormatException("expected string key at " + i);
                    string k = ParseString(s, ref i);
                    SkipWs(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw new FormatException("expected ':' at " + i);
                    i++;
                    SkipWs(s, ref i);
                    object v = ParseValue(s, ref i);
                    d[k] = v;
                    SkipWs(s, ref i);
                    if (i >= s.Length) throw new FormatException("unterminated object");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("expected ',' or '}' at " + i);
                }
            }

            static List<object> ParseArray(string s, ref int i)
            {
                var a = new List<object>();
                i++; // [
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return a; }
                while (true)
                {
                    SkipWs(s, ref i);
                    a.Add(ParseValue(s, ref i));
                    SkipWs(s, ref i);
                    if (i >= s.Length) throw new FormatException("unterminated array");
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return a; }
                    throw new FormatException("expected ',' or ']' at " + i);
                }
            }

            static string ParseString(string s, ref int i)
            {
                var sb = new StringBuilder();
                i++; // opening quote
                while (i < s.Length)
                {
                    char c = s[i++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        if (i >= s.Length) throw new FormatException("unterminated escape");
                        char e = s[i++];
                        switch (e)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (i + 4 > s.Length) throw new FormatException("bad \\u escape at " + i);
                                int code;
                                if (!int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)) throw new FormatException("bad \\u escape at " + i);
                                sb.Append((char)code); i += 4; break;
                            default: throw new FormatException("bad escape \\" + e);
                        }
                    }
                    else sb.Append(c);
                }
                throw new FormatException("unterminated string");
            }

            static double ParseNumber(string s, ref int i)
            {
                int start = i;
                if (i < s.Length && s[i] == '-') i++;
                while (i < s.Length && ((s[i] >= '0' && s[i] <= '9') || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || s[i] == '+' || s[i] == '-')) i++;
                string sub = s.Substring(start, i - start);
                double v;
                if (!double.TryParse(sub, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) throw new FormatException("bad number '" + sub + "' at " + start);
                return v;
            }
        }

        // ============================================================ 迷你 JSON 序列化（对象图 → JSON；数字 invariant）
        static class RtJson
        {
            public static string Serialize(object o)
            {
                var sb = new StringBuilder(256);
                Write(sb, o);
                return sb.ToString();
            }

            public static void Write(StringBuilder sb, object o)
            {
                if (o == null) { sb.Append("null"); return; }
                if (o is string) { AppendQuoted(sb, (string)o); return; }
                if (o is bool) { sb.Append(((bool)o) ? "true" : "false"); return; }
                if (o is int) { sb.Append(((int)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is long) { sb.Append(((long)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is float) { sb.Append(F((float)o)); return; }
                if (o is double) { sb.Append(Dv((double)o)); return; }
                if (o is Color) { AppendColor(sb, (Color)o); return; }
                var dict = o as IDictionary<string, object>;
                if (dict != null)
                {
                    sb.Append('{');
                    bool first = true;
                    foreach (var kv in dict)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        AppendQuoted(sb, kv.Key);
                        sb.Append(':');
                        Write(sb, kv.Value);
                    }
                    sb.Append('}');
                    return;
                }
                var arr = o as IEnumerable;
                if (arr != null)
                {
                    sb.Append('[');
                    bool first = true;
                    foreach (var it in arr)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        Write(sb, it);
                    }
                    sb.Append(']');
                    return;
                }
                AppendQuoted(sb, Convert.ToString(o, CultureInfo.InvariantCulture));
            }

            public static void AppendQuoted(StringBuilder sb, string s)
            {
                sb.Append('"');
                if (!string.IsNullOrEmpty(s))
                {
                    for (int i = 0; i < s.Length; i++)
                    {
                        char c = s[i];
                        switch (c)
                        {
                            case '"': sb.Append("\\\""); break;
                            case '\\': sb.Append("\\\\"); break;
                            case '\b': sb.Append("\\b"); break;
                            case '\f': sb.Append("\\f"); break;
                            case '\n': sb.Append("\\n"); break;
                            case '\r': sb.Append("\\r"); break;
                            case '\t': sb.Append("\\t"); break;
                            case '\u2028': sb.Append("\\u2028"); break;
                            case '\u2029': sb.Append("\\u2029"); break;
                            default:
                                if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                                else sb.Append(c);
                                break;
                        }
                    }
                }
                sb.Append('"');
            }
        }
    }

    /// <summary>隐藏采样泵：只有 ShellRuntimeProbe.Install 成功后才创建（DontDestroyOnLoad）。</summary>
    public sealed class ShellRuntimePump : MonoBehaviour
    {
        void LateUpdate() { ShellRuntimeProbe.Tick(); }
        void OnApplicationQuit() { ShellRuntimeProbe.OnQuit(); }
        void OnDestroy() { ShellRuntimeProbe.OnPumpDestroyed(gameObject); }
    }
}
