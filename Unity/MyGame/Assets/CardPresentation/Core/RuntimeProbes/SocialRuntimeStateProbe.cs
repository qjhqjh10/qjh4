// SocialRuntimeStateProbe.cs — 会话446 分域施工 · 社交域专用「只读逻辑状态」探针（默认休眠、独立输出）
//
// 为什么单独一件：通用 ShellRuntimeProbe（Core/ShellRuntimeProbe.cs）管的是「可视属性」snapshot/watch；
//   好友/禁言/徽章计数/窗口栈/弹窗标志这些是纯逻辑态，不在它的语义里。本件不改通用底座、不改 runner：
//   同一个 WF_RUNTIME_DIR、同一个 control.jsonl 只读旁听，另写自己的文件：
//
//     <WF_RUNTIME_DIR>/domain_state_social.jsonl     输出（每次 Install 新建/截断；UTF-8 无 BOM、LF、invariant）
//     <WF_RUNTIME_DIR>/state_request.txt             可选手动触发（内容变化 ⇒ 每个非空行触发一次 state）
//     <WF_RUNTIME_DIR>/control.jsonl                 只读 tail（与 ShellRuntimeProbe 同一份；本探针不写它、不 ack 回它）
//
// 门控：只有环境变量 WF_RUNTIME_DIR 非空才 Install；未设置 ⇒ 不建对象、不建目录、不写一行、不读任何字段。
//       WF_RUNTIME_STATE_INTERVAL = 周期采样毫秒（整数；默认 1000；<=0 关周期，只留 marker/snapshot/请求触发；>0 最小 50）。
//       WF_RUNTIME_STATE_INTERVAL 不设置且 WF_RUNTIME_DIR 没设时什么都不发生。
//
// 行 schema（schema = "wf-domain-state/1"，domain = "social"，side = "replica"）：
//   {"kind":"meta",  schema,domain,side,probe,probe_version,unity,platform,is_editor,interval_ms,
//                    control_file,request_file,output_file,utc,utc_ms,started_t_ms,started_app_time_s,frame}
//   {"kind":"marker",schema,domain,probe,seq,name,t_ms,app_time_s,frame,utc_ms}           ← 旁听到 control 的 marker
//   {"kind":"state", schema,domain,side,probe,seq,reason,t_ms,app_time_s,frame,utc_ms,
//                    state_hash,changed_sections[],data{…},errors[?]}
//         reason = "boot" | "periodic" | "marker:<name>" | "snapshot:<name>" | "watch_begin:<name>" | "watch_end:<name>" | "request:<line>"
//         state_hash = FNV-1a 64（UTF-8）over Json(data)；changed_sections = 与上一份 state 比哈希变了的顶层节
//   {"kind":"ack",   schema,cmd,name?,seq,t_ms,frame,utc_ms}                              ← ping / stop
//   {"kind":"error", schema,section,error_type,message,t_ms,frame,utc_ms}                 ← 同一 section+type+message 只写一次
//
// 只读边界（🔴 不调用任何可能懒加载/播种/落盘/刷新 UI 的方法）：
//   · SocialOfflineStore.Loaded / LastSaveOk / LastSaveError 是纯 getter；_muteGlobal/_muteAlliance/_seedEnabled 反射读私有静态字段
//     （⛔ 不调 IsChannelMuted：它内部先 EnsureLoaded()，仓库没载入时会播种并写盘）。
//   · SocialData.AllianceLoaded / AllianceLastPersistOk 纯 getter；联盟快照反射读私有静态 _allianceStateDto
//     （⛔ 不调 AllianceSnapshotForTest()/AllianceIsMember：未载入时会 EnsureAllianceLoaded()）。
//   · ChatCache._blocked/_blockedLoaded 反射读（⛔ 不调 BlockedPlayers：会 EnsureBlockedLoaded()）。
//   · 好友/联盟/聊天列表只 foreach 现有公开静态 List 的字段；不调任何 *ForTest 写口/Reset/Reload/Ensure/Refresh/Recount/TryPost/AddFriend…
//   · 界面只读已建节点的组件公开纯 getter：Label.Text（只返回 _text，不重排）、ImageQuad.FillAmount/Tint、WindowButton.Interactable/SoftDisabled、
//     TextInputField.Value/Editing、AllianceDropdownBox.Value/IsOpen/CheckShownRow、GameWindow.CurrentState、TabButtons.CurrentVisualIndex、
//     ChatPanel.OptionsFor/OptionsPanel、AllianceGeneralBinding.Editing/Shown/LastEditError、弹窗 View/HasData/BtnNode/BtnText/MessageShown…
//   · 不调 Label.ForceMeshUpdate/WorldW/CharacterCount、不调 TMP getter、不调 WindowsManager.Get()（可能 EnsureHost 建对象）、
//     不调 SocialData.Text()/AllianceTrophyModel.VisibleCountOrMinusOne（会解析卡组串/写告警标记）、不调 ChatBanProvider 委托（只报是否注入）。
//   · 读不到/字段改名 → 该节写 {_error:"…"} 并另写 kind:"error" 行，不让其它节丢数据；整次 Tick 异常也只写 error 行。
//
// 与通用 snapshot/watch 分工：本文件只给「状态前后」；矩形/字体/材质/alpha 曲线/可见性估计仍由 ShellRuntimeProbe + SocialProbeMap 负责。

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    public static class SocialRuntimeStateProbe
    {
        public const string Schema = "wf-domain-state/1";
        public const string Domain = "social";
        public const string Side = "replica";
        public const string ProbeName = "SocialRuntimeStateProbe/1";
        public const int ProbeVersion = 1;
        public const string FileName = "domain_state_social.jsonl";
        public const int DefaultIntervalMs = 1000;
        public const int MinIntervalMs = 50;

        // ============================================================ 迷你有序 JSON 模型（确定性输出；不依赖第三方库）

        sealed class JO
        {
            public readonly List<KeyValuePair<string, object>> Items = new List<KeyValuePair<string, object>>();
            public JO Add(string k, object v) { Items.Add(new KeyValuePair<string, object>(k, v)); return this; }
        }

        static class Json
        {
            public static string Serialize(object o) { var sb = new StringBuilder(512); Write(sb, o); return sb.ToString(); }

            static void Write(StringBuilder sb, object o)
            {
                if (o == null) { sb.Append("null"); return; }
                var s = o as string;
                if (s != null) { WriteString(sb, s); return; }
                if (o is bool) { sb.Append(((bool)o) ? "true" : "false"); return; }
                if (o is int) { sb.Append(((int)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is long) { sb.Append(((long)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is short) { sb.Append(((short)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is byte) { sb.Append(((byte)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is uint) { sb.Append(((uint)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is ulong) { sb.Append(((ulong)o).ToString(CultureInfo.InvariantCulture)); return; }
                if (o is float)
                {
                    float f = (float)o;
                    if (float.IsNaN(f) || float.IsInfinity(f)) sb.Append("null"); else sb.Append(f.ToString("R", CultureInfo.InvariantCulture));
                    return;
                }
                if (o is double)
                {
                    double d = (double)o;
                    if (double.IsNaN(d) || double.IsInfinity(d)) sb.Append("null"); else sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                    return;
                }
                var jo = o as JO;
                if (jo != null)
                {
                    sb.Append('{');
                    for (int i = 0; i < jo.Items.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        WriteString(sb, jo.Items[i].Key);
                        sb.Append(':');
                        Write(sb, jo.Items[i].Value);
                    }
                    sb.Append('}');
                    return;
                }
                var dict = o as IDictionary<string, object>;
                if (dict != null)
                {
                    sb.Append('{'); bool first = true;
                    foreach (var kv in dict)
                    {
                        if (!first) sb.Append(','); first = false;
                        WriteString(sb, kv.Key); sb.Append(':'); Write(sb, kv.Value);
                    }
                    sb.Append('}');
                    return;
                }
                if (o is Enum) { WriteString(sb, o.ToString()); return; }
                var en = o as IEnumerable;
                if (en != null)
                {
                    sb.Append('['); bool first = true;
                    foreach (var it in en) { if (!first) sb.Append(','); first = false; Write(sb, it); }
                    sb.Append(']');
                    return;
                }
                WriteString(sb, Convert.ToString(o, CultureInfo.InvariantCulture));
            }

            static void WriteString(StringBuilder sb, string s)
            {
                sb.Append('"');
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
                        default:
                            if (c < 0x20 || c == '\u2028' || c == '\u2029') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                            else sb.Append(c);
                            break;
                    }
                }
                sb.Append('"');
            }
        }

        // ============================================================ 环境门控 / 安装

        static string Env(string k) { try { return Environment.GetEnvironmentVariable(k); } catch { return null; } }
        static readonly string Dir = Env("WF_RUNTIME_DIR");
        static readonly string IntervalRaw = Env("WF_RUNTIME_STATE_INTERVAL");

        /// <summary>仅 WF_RUNTIME_DIR 非空时为 true。</summary>
        public static bool Enabled { get { return !string.IsNullOrEmpty(Dir); } }

        static StreamWriter _writer;
        static GameObject _pumpGo;
        static string _outPath, _ctlPath, _reqPath;
        static bool _stopped;
        static int _intervalMs = DefaultIntervalMs;
        static long _seq;
        static double _nextPeriodicMs;
        static long _ctlOffset;
        static readonly List<byte> _ctlPending = new List<byte>();
        const int ControlLineHardCapBytes = 4 * 1024 * 1024;
        static string _reqLast;
        static Dictionary<string, string> _sectionHashes;
        static readonly HashSet<string> _errOnce = new HashSet<string>();

        static int ParseInterval(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return DefaultIntervalMs;
            int v;
            if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return DefaultIntervalMs;
            if (v <= 0) return 0;
            return v < MinIntervalMs ? MinIntervalMs : v;
        }

        /// <summary>只读安装：未设 WF_RUNTIME_DIR 立即返回 false（零对象、零文件、零读取）。</summary>
        public static bool Install()
        {
            if (!Enabled) return false;
            if (_pumpGo != null) return true;
            try
            {
                Directory.CreateDirectory(Dir);
                _outPath = Path.Combine(Dir, FileName);
                _ctlPath = Path.Combine(Dir, "control.jsonl");
                _reqPath = Path.Combine(Dir, "state_request.txt");
                _intervalMs = ParseInterval(IntervalRaw);
                _writer = new StreamWriter(_outPath, false, new UTF8Encoding(false));
                _writer.NewLine = "\n";
                _writer.AutoFlush = true;
                _stopped = false; _seq = 0; _ctlOffset = 0; _ctlPending.Clear(); _reqLast = null;
                _sectionHashes = new Dictionary<string, string>();
                _errOnce.Clear();
                WriteMeta();
                _nextPeriodicMs = _intervalMs > 0 ? NowMs() + _intervalMs : double.MaxValue;
                _pumpGo = new GameObject("~SocialRuntimeStatePump");
                UnityEngine.Object.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<SocialRuntimeStatePump>();
                try { EmitState("boot"); } catch (Exception e) { NoteError("boot", e); }
                return true;
            }
            catch (Exception e)
            {
                try { Debug.LogWarning("[SocialRuntimeStateProbe] 初始化失败（探针关闭，不影响游戏）：" + e.Message); } catch { }
                try { if (_writer != null) _writer.Dispose(); } catch { }
                _writer = null; _pumpGo = null;
                return false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            try { Install(); } catch { /* 探针绝不影响启动 */ }
        }

        // ============================================================ 时钟 / 写行

        static double NowMs() { return (double)Time.realtimeSinceStartup * 1000.0; }
        static long UtcMs() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }
        static object Num(double v, int digits)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return null;
            double p = Math.Pow(10, digits);
            return Math.Round(v * p) / p;
        }
        static object Num(float v, int digits) { return Num((double)v, digits); }

        static void WriteLine(string s) { if (_writer != null) _writer.WriteLine(s); }

        static string Fnv1a64Hex(string s)
        {
            ulong h = 14695981039346656037UL;
            byte[] b = Encoding.UTF8.GetBytes(s ?? "");
            for (int i = 0; i < b.Length; i++) { h ^= b[i]; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        static void WriteMeta()
        {
            string unity = null, platform = null; bool isEditor = false;
            try { unity = Application.unityVersion; } catch { }
            try { platform = Application.platform.ToString(); } catch { }
            try { isEditor = Application.isEditor; } catch { }
            var j = new JO()
                .Add("kind", "meta").Add("schema", Schema).Add("domain", Domain).Add("side", Side)
                .Add("probe", ProbeName).Add("probe_version", ProbeVersion)
                .Add("unity", unity).Add("platform", platform).Add("is_editor", isEditor)
                .Add("interval_ms", _intervalMs)
                .Add("control_file", "control.jsonl").Add("request_file", "state_request.txt").Add("output_file", FileName)
                .Add("state_request_rule", "文件内容与上次不同 ⇒ 每个非空行(trim,<=120字)触发一次 state(reason=request:<line>)；内容清空可复位")
                .Add("utc", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)).Add("utc_ms", UtcMs())
                .Add("started_t_ms", Num(NowMs(), 3)).Add("started_app_time_s", Num(Time.time, 6)).Add("frame", Time.frameCount);
            WriteLine(Json.Serialize(j));
        }

        static void NoteError(string section, Exception e)
        {
            try
            {
                string key = section + "|" + e.GetType().Name + "|" + e.Message;
                if (!_errOnce.Add(key)) return;
                if (_writer == null) return;
                var j = new JO().Add("kind", "error").Add("schema", Schema).Add("domain", Domain).Add("probe", ProbeName)
                    .Add("section", section).Add("error_type", e.GetType().Name).Add("message", e.Message)
                    .Add("t_ms", Num(NowMs(), 3)).Add("frame", Time.frameCount).Add("utc_ms", UtcMs());
                WriteLine(Json.Serialize(j));
            }
            catch { }
        }

        // ============================================================ 泵

        internal static void Tick()
        {
            if (_stopped || _writer == null) return;
            try
            {
                PollControl();
                if (_stopped) return;
                PollRequest();
                if (_stopped) return;
                if (_intervalMs > 0 && NowMs() >= _nextPeriodicMs)
                {
                    _nextPeriodicMs = NowMs() + _intervalMs;
                    EmitState("periodic");
                }
            }
            catch (Exception e) { NoteError("tick", e); }
        }

        internal static void Shutdown(string why)
        {
            if (_writer == null) return;
            try { _writer.Flush(); _writer.Dispose(); } catch { }
            _writer = null; _stopped = true; _pumpGo = null;
        }

        // ============================================================ 控制通道（只读 tail control.jsonl；不写它）

        static string JsonStringField(string line, string field)
        {
            if (string.IsNullOrEmpty(line)) return null;
            string pat = "\"" + field + "\"";
            int i = line.IndexOf(pat, StringComparison.Ordinal);
            if (i < 0) return null;
            i += pat.Length;
            while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
            if (i >= line.Length || line[i] != ':') return null;
            i++;
            while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
            if (i >= line.Length || line[i] != '"') return null;
            i++;
            var sb = new StringBuilder();
            while (i < line.Length)
            {
                char c = line[i++];
                if (c == '"') break;
                if (c == '\\' && i < line.Length)
                {
                    char n = line[i++];
                    switch (n)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 <= line.Length)
                            {
                                int code;
                                if (int.TryParse(line.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)) sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(n); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        static void PollControl()
        {
            if (!File.Exists(_ctlPath)) return;
            long len = new FileInfo(_ctlPath).Length;
            if (len < _ctlOffset) { _ctlOffset = 0; _ctlPending.Clear(); }
            if (len == _ctlOffset) return;
            long remaining = len - _ctlOffset;
            if (remaining > 4L * 1024L * 1024L) remaining = 4L * 1024L * 1024L;
            byte[] buf = new byte[(int)remaining];
            int total = 0;
            using (var fs = new FileStream(_ctlPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                fs.Seek(_ctlOffset, SeekOrigin.Begin);
                while (total < buf.Length)
                {
                    int r = fs.Read(buf, total, buf.Length - total);
                    if (r <= 0) break;
                    total += r;
                }
            }
            _ctlOffset += total;
            for (int i = 0; i < total; i++)
            {
                byte b = buf[i];
                if (b == (byte)'\n')
                {
                    if (_ctlPending.Count > 0)
                    {
                        string line = Encoding.UTF8.GetString(_ctlPending.ToArray()).Trim();
                        _ctlPending.Clear();
                        if (line.Length > 0) HandleControlLine(line);
                        if (_stopped) return;
                    }
                }
                else if (b != (byte)'\r' && _ctlPending.Count < ControlLineHardCapBytes) _ctlPending.Add(b);
            }
        }

        static void HandleControlLine(string line)
        {
            string cmd = JsonStringField(line, "cmd");
            string name = JsonStringField(line, "name");
            if (string.IsNullOrEmpty(cmd)) return;
            switch (cmd)
            {
                case "marker":
                    EmitMarker(name ?? "");
                    EmitState("marker:" + (name ?? ""));
                    break;
                case "snapshot":
                    EmitState("snapshot:" + (name ?? ""));
                    break;
                case "watch_begin":
                    EmitState("watch_begin:" + (name ?? ""));
                    break;
                case "watch_end":
                    EmitState(string.IsNullOrEmpty(name) ? "watch_end" : "watch_end:" + name);
                    break;
                case "ping":
                    EmitAck("ping", name);
                    break;
                case "stop":
                    EmitAck("stop", name);
                    if (_writer != null) { try { _writer.Flush(); } catch { } }
                    _stopped = true;
                    break;
                default:
                    break; // 未知指令由通用探针记 error；本件不重复报
            }
        }

        static void EmitMarker(string name)
        {
            long seq = ++_seq;
            var j = new JO().Add("kind", "marker").Add("schema", Schema).Add("domain", Domain).Add("probe", ProbeName)
                .Add("seq", seq).Add("name", name)
                .Add("t_ms", Num(NowMs(), 3)).Add("app_time_s", Num(Time.time, 6)).Add("frame", Time.frameCount).Add("utc_ms", UtcMs());
            WriteLine(Json.Serialize(j));
        }

        static void EmitAck(string cmd, string name)
        {
            long seq = ++_seq;
            var j = new JO().Add("kind", "ack").Add("schema", Schema).Add("domain", Domain).Add("probe", ProbeName)
                .Add("cmd", cmd);
            if (!string.IsNullOrEmpty(name)) j.Add("name", name);
            j.Add("seq", seq).Add("t_ms", Num(NowMs(), 3)).Add("frame", Time.frameCount).Add("utc_ms", UtcMs());
            WriteLine(Json.Serialize(j));
        }

        // ============================================================ 手动触发 state_request.txt

        static void PollRequest()
        {
            try
            {
                if (!File.Exists(_reqPath)) { _reqLast = null; return; }
                string raw;
                using (var fs = new FileStream(_reqPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (fs.Length > 1024 * 1024) return;
                    using (var sr = new StreamReader(fs, Encoding.UTF8, true)) raw = sr.ReadToEnd();
                }
                if (raw == _reqLast) return;
                _reqLast = raw;
                if (string.IsNullOrWhiteSpace(raw)) return;
                string[] lines = raw.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string s = (lines[i] ?? "").Trim();
                    if (s.Length == 0) continue;
                    if (s.Length > 120) s = s.Substring(0, 120);
                    EmitState("request:" + s);
                    if (_stopped) return;
                }
            }
            catch (Exception e) { NoteError("state_request", e); }
        }

        // ============================================================ state 行（节哈希 / changed_sections）

        static JO CaptureAll(List<object> errors)
        {
            var data = new JO();
            data.Add("storage", Safe("storage", () => BuildStorage(), errors));
            data.Add("friends", Safe("friends", () => BuildFriends(), errors));
            data.Add("blocked", Safe("blocked", () => BuildBlocked(), errors));
            data.Add("challenge", Safe("challenge", () => BuildChallenge(), errors));
            data.Add("badges", Safe("badges", () => BuildBadges(), errors));
            data.Add("chat", Safe("chat", () => BuildChat(), errors));
            data.Add("previews", Safe("previews", () => BuildPreviews(), errors));
            data.Add("alliance", Safe("alliance", () => BuildAlliance(), errors));
            data.Add("windows", Safe("windows", () => BuildWindows(), errors));
            data.Add("social_window", Safe("social_window", () => BuildSocialWindow(), errors));
            data.Add("alliances_search", Safe("alliances_search", () => BuildAlliancesSearch(), errors));
            data.Add("alliance_member", Safe("alliance_member", () => BuildAllianceMember(), errors));
            data.Add("friends_tab", Safe("friends_tab", () => BuildFriendsTab(), errors));
            data.Add("duel", Safe("duel", () => BuildDuel(), errors));
            data.Add("member_options", Safe("member_options", () => BuildMemberOptions(), errors));
            data.Add("popup", Safe("popup", () => BuildPopup(), errors));
            return data;
        }

        static object Safe(string section, Func<object> read, List<object> errors)
        {
            try { return read(); }
            catch (Exception e)
            {
                string msg = e.GetType().Name + ": " + e.Message;
                errors.Add(new JO().Add("section", section).Add("type", e.GetType().Name).Add("message", e.Message));
                NoteError(section, e);
                return new JO().Add("_error", msg);
            }
        }

        static void EmitState(string reason)
        {
            var errors = new List<object>();
            JO data = CaptureAll(errors);
            var hashes = new Dictionary<string, string>();
            var changed = new List<object>();
            for (int i = 0; i < data.Items.Count; i++)
            {
                string k = data.Items[i].Key;
                string h = Fnv1a64Hex(Json.Serialize(data.Items[i].Value));
                hashes[k] = h;
                string old;
                if (_sectionHashes == null || !_sectionHashes.TryGetValue(k, out old) || old != h) changed.Add(k);
            }
            _sectionHashes = hashes;
            string dataJson = Json.Serialize(data);
            long seq = ++_seq;
            var line = new JO().Add("kind", "state").Add("schema", Schema).Add("domain", Domain).Add("side", Side).Add("probe", ProbeName)
                .Add("seq", seq).Add("reason", reason ?? "")
                .Add("t_ms", Num(NowMs(), 3)).Add("app_time_s", Num(Time.time, 6)).Add("frame", Time.frameCount).Add("utc_ms", UtcMs())
                .Add("state_hash", Fnv1a64Hex(dataJson)).Add("changed_sections", changed).Add("data", data);
            if (errors.Count > 0) line.Add("errors", errors);
            WriteLine(Json.Serialize(line));
        }

        // ============================================================ 反射 / 安全取值（全只读）

        const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags InstAny = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static object StaticField(Type t, string name)
        {
            try { var fi = t.GetField(name, StaticAny); return fi != null ? fi.GetValue(null) : null; } catch { return null; }
        }

        static object InstField(object obj, string name)
        {
            try
            {
                if (obj == null) return null;
                var fi = obj.GetType().GetField(name, InstAny);
                return fi != null ? fi.GetValue(obj) : null;
            }
            catch { return null; }
        }

        static bool StaticBool(Type t, string name, bool fallback)
        {
            object v = StaticField(t, name);
            return v is bool ? (bool)v : fallback;
        }

        static Transform Child(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (c != null && c.name == name) return c;
            }
            return null;
        }

        static string PathOf(Transform t)
        {
            if (t == null) return null;
            var parts = new List<string>(8);
            Transform cur = t; int guard = 0;
            while (cur != null && guard++ < 128) { parts.Add(cur.name); cur = cur.parent; }
            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }

        static string LabelText(Label lb) { return lb != null ? lb.Text : null; }

        static string RoleName(int role)
        {
            switch (role) { case 0: return "Member"; case 1: return "Moderator"; case 2: return "Admin"; case 3: return "Leader"; default: return null; }
        }

        static string ChatTypeName(int t)
        {
            switch (t)
            {
                case 0: return "Practice"; case 10: return "DeletePractice"; case 20: return "Join"; case 30: return "Leave";
                case 40: return "AskLeadership"; case 50: return "Message"; case 60: return "KickPlayer"; case 70: return "InvitePlayer";
                case 80: return "Promoted"; case 90: return "Demoted"; case 100: return "Announcement"; case 110: return "PracticeMatchStarted";
                case 120: return "PracticeMatchEnd"; case 130: return "Rally"; case 140: return "ReplayShare"; case 150: return "DeckShare";
                case 160: return "RewardShare"; default: return "Unknown";
            }
        }

        // ============================================================ storage（SaveCenter / 仓库私有门控）

        static object BuildStorage()
        {
            bool overrideSet = false; string rootDir = null, lastErr = null; bool storeOn = false, lastWriteOk = false;
            try { overrideSet = !string.IsNullOrEmpty(SaveCenter.OverrideRoot); } catch { }
            try { rootDir = SaveCenter.RootDir; } catch { }
            try { storeOn = SaveCenter.StoreOn; } catch { }
            try { lastWriteOk = SaveCenter.LastWriteOk; } catch { }
            try { lastErr = SaveCenter.LastWriteError; } catch { }
            var j = new JO();
            j.Add("save_center", new JO()
                .Add("override_root_set", overrideSet).Add("root_dir", rootDir).Add("store_on", storeOn)
                .Add("last_write_ok", lastWriteOk).Add("last_write_error", lastErr));
            j.Add("social_store", new JO()
                .Add("loaded", SocialOfflineStore.Loaded).Add("last_save_ok", SocialOfflineStore.LastSaveOk)
                .Add("last_save_error", SocialOfflineStore.LastSaveError)
                .Add("seed_enabled", StaticBool(typeof(SocialOfflineStore), "_seedEnabled", true))
                .Add("mute_global", StaticBool(typeof(SocialOfflineStore), "_muteGlobal", false))
                .Add("mute_alliance", StaticBool(typeof(SocialOfflineStore), "_muteAlliance", false)));
            j.Add("alliance_store", new JO()
                .Add("loaded", SocialData.AllianceLoaded).Add("last_persist_ok", SocialData.AllianceLastPersistOk)
                .Add("disk_state_dto_present", StaticField(typeof(SocialData), "_allianceStateDto") != null));
            j.Add("disk_probe_note", "磁盘文件存在性/字节数/mtime/hash 由 runner 侧读盘，不经探针");
            return j;
        }

        // ============================================================ friends / blocked / challenge / badges

        static object BuildFriends()
        {
            var list = new List<object>();
            var src = SocialData.Friends;
            if (src != null)
            {
                for (int i = 0; i < src.Count; i++)
                {
                    var f = src[i];
                    if (f == null) { list.Add(null); continue; }
                    list.Add(new JO().Add("name", f.Name).Add("id", f.Id).Add("status", f.Status).Add("online", f.Online));
                }
            }
            return new JO()
                .Add("loaded", SocialOfflineStore.Loaded).Add("last_save_ok", SocialOfflineStore.LastSaveOk)
                .Add("last_save_error", SocialOfflineStore.LastSaveError)
                .Add("count", list.Count).Add("list", list);
        }

        static object BuildBlocked()
        {
            bool loaded = StaticBool(typeof(ChatCache), "_blockedLoaded", false);
            var ids = new List<object>();
            var raw = StaticField(typeof(ChatCache), "_blocked") as IList;
            if (raw != null) for (int i = 0; i < raw.Count; i++) ids.Add(raw[i] as string);
            return new JO().Add("loaded", loaded).Add("count", ids.Count).Add("player_ids", ids);
        }

        static object BuildChallenge()
        {
            var pending = new List<object>();
            var src = ChallengeData.PendingPracticeMatches;
            if (src != null)
            {
                for (int i = 0; i < src.Count; i++)
                {
                    var c = src[i];
                    if (c == null) { pending.Add(null); continue; }
                    pending.Add(new JO().Add("player_name", c.PlayerName).Add("mode_key", c.ModeKey).Add("player_first", c.PlayerFirst));
                }
            }
            return new JO()
                .Add("pending_count", ChallengeData.PendingCount).Add("pending", pending)
                .Add("manager_state", ChallengeManager.State.ToString())
                .Add("target_player_name", ChallengeManager.TargetPlayerName)
                .Add("target_mode_key", ChallengeManager.TargetModeKey)
                .Add("target_player_first", ChallengeManager.TargetPlayerFirst);
        }

        static object BuildBadges()
        {
            var j = new JO();
            var byType = new Dictionary<string, int>(StringComparer.Ordinal);
            int friendsCount = 0, allianceCount = 0, socialCount = 0, challengeCount = 0;
            var notif = UiBadgeNotificationManager.Notifications;
            if (notif != null)
            {
                foreach (var kv in notif)
                {
                    if (kv.Key == null) continue;
                    int c = kv.Value != null ? kv.Value.Count : 0;
                    string tn = kv.Key.Name;
                    int prev; byType.TryGetValue(tn, out prev); byType[tn] = prev + c;
                    if (typeof(FriendsBadge).IsAssignableFrom(kv.Key)) friendsCount += c;
                    if (typeof(AlliancesNotificationBadge).IsAssignableFrom(kv.Key)) allianceCount += c;
                    if (typeof(SocialBadge).IsAssignableFrom(kv.Key)) socialCount += c;
                    if (typeof(ChallengeMatch).IsAssignableFrom(kv.Key)) challengeCount += c;
                }
            }
            var dict = new JO();
            var names = new List<string>(byType.Keys); names.Sort(StringComparer.Ordinal);
            for (int i = 0; i < names.Count; i++) dict.Add(names[i], byType[names[i]]);
            j.Add("provider_count", UiBadgeNotificationManager.ProviderCount);
            j.Add("manager_notifications", dict);
            j.Add("friends_badge_count", friendsCount);
            j.Add("alliances_badge_count", allianceCount);
            j.Add("social_badge_count", socialCount);
            j.Add("challenge_match_count", challengeCount);

            var live = new List<KeyValuePair<string, object>>();
            var arr = UnityEngine.Object.FindObjectsByType<UiBadgeNotification>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (arr != null)
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    var b = arr[i];
                    if (b == null) continue;
                    var defs = new List<object>();
                    if (b.notificationDefinitions != null)
                        for (int k = 0; k < b.notificationDefinitions.Count; k++)
                        {
                            var d = b.notificationDefinitions[k];
                            defs.Add(d != null && d.Type != null ? d.Type.Name : null);
                        }
                    var bj = new JO()
                        .Add("path", PathOf(b.transform))
                        .Add("active_self", b.gameObject.activeSelf).Add("active_in_hierarchy", b.gameObject.activeInHierarchy)
                        .Add("current_count", b.CurrentCount).Add("current_alpha", Num(b.CurrentAlpha, 6))
                        .Add("target_fade", Num(b.TargetFade, 6)).Add("fading", b.Fading).Add("show_counter", b.showCounter)
                        .Add("definitions", defs);
                    live.Add(new KeyValuePair<string, object>(PathOf(b.transform) ?? "", bj));
                }
            }
            live.Sort((a, b2) => string.CompareOrdinal(a.Key, b2.Key));
            var liveList = new List<object>();
            for (int i = 0; i < live.Count; i++) liveList.Add(live[i].Value);
            j.Add("live", liveList);
            return j;
        }

        // ============================================================ chat：仓库、消息、禁言、窗口态

        static object BuildChat()
        {
            var j = new JO();
            j.Add("store_loaded", SocialOfflineStore.Loaded);
            j.Add("last_save_ok", SocialOfflineStore.LastSaveOk);
            j.Add("last_save_error", SocialOfflineStore.LastSaveError);

            var msgs = new List<object>();
            var byChannel = new Dictionary<string, int>(StringComparer.Ordinal);
            var byType = new Dictionary<string, int>(StringComparer.Ordinal);
            var all = SocialData.ChatMessages;
            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    var m = all[i];
                    if (m == null) { msgs.Add(null); continue; }
                    string ch = m.Channel ?? "";
                    int c; byChannel.TryGetValue(ch, out c); byChannel[ch] = c + 1;
                    string tn = ChatTypeName(m.Type);
                    int tc; byType.TryGetValue(tn, out tc); byType[tn] = tc + 1;
                    msgs.Add(new JO()
                        .Add("type", m.Type).Add("type_name", tn).Add("channel", m.Channel).Add("sender", m.Sender)
                        .Add("text", m.Text).Add("timestamp_ms", m.TimestampMs).Add("time_text", m.Time).Add("mine", m.Mine)
                        .Add("player_id", m.PlayerId).Add("translation_status", m.TranslationStatus).Add("translated_text", m.TranslatedText)
                        .Add("loc_data", m.LocData).Add("target_player", m.TargetPlayer).Add("avatar_art", m.AvatarArt)
                        .Add("height", Num(m.Height, 4)));
                }
            }
            var chJo = new JO(); var chNames = new List<string>(byChannel.Keys); chNames.Sort(StringComparer.Ordinal);
            for (int i = 0; i < chNames.Count; i++) chJo.Add(chNames[i], byChannel[chNames[i]]);
            var tyJo = new JO(); var tyNames = new List<string>(byType.Keys); tyNames.Sort(StringComparer.Ordinal);
            for (int i = 0; i < tyNames.Count; i++) tyJo.Add(tyNames[i], byType[tyNames[i]]);
            j.Add("messages", new JO().Add("total", msgs.Count).Add("by_channel", chJo).Add("by_type", tyJo).Add("list", msgs));

            bool muteG = StaticBool(typeof(SocialOfflineStore), "_muteGlobal", false);
            bool muteA = StaticBool(typeof(SocialOfflineStore), "_muteAlliance", false);
            bool provider = false;
            try { provider = ChatPanel.ChatBanProvider != null; } catch { }
            j.Add("ban", new JO().Add("local_muted_global", muteG).Add("local_muted_alliance", muteA)
                .Add("chat_ban_provider_present", provider)
                .Add("note", "provider 存在时产品以 provider 为准；本探针不调用该委托，实际收发闸读 panel.send_button_interactable/input_hint_text/input_editing"));
            j.Add("unread", new JO().Add("available", false).Add("reason", "Shell 社交没有未读计数字段；角标计数见 badges（UiBadgeNotification 运行值）"));
            j.Add("panel", BuildChatPanel());
            return j;
        }

        static object InputState(TextInputField f)
        {
            if (f == null) return new JO().Add("exists", false);
            return new JO().Add("exists", true)
                .Add("active_in_hierarchy", f.gameObject.activeInHierarchy)
                .Add("value", f.Value).Add("editing", f.Editing)
                .Add("text_label_text", f.TextLabel != null ? f.TextLabel.Text : null)
                .Add("placeholder_label_text", f.PlaceholderLabel != null ? f.PlaceholderLabel.Text : null);
        }

        static object BuildChatPanel()
        {
            var w = ChatPanel.LastOpened;
            if (w == null) return new JO().Add("exists", false);
            var j = new JO().Add("exists", true).Add("name", w.name)
                .Add("state", w.CurrentState.ToString()).Add("is_open", w.CurrentState == WindowState.Open)
                .Add("active_self", w.gameObject.activeSelf).Add("active_in_hierarchy", w.gameObject.activeInHierarchy);

            var chans = new List<object>();
            if (w.ActiveChannels != null) for (int i = 0; i < w.ActiveChannels.Count; i++) chans.Add(w.ActiveChannels[i]);
            j.Add("active_channels", chans).Add("current_channel", w.CurrentChannelName).Add("current_channel_type", w.CurrentChannelType());
            j.Add("starting_channel_pending", w.StartingChannel);
            j.Add("built_messages", w.BuiltMessages).Add("current_tab", w.CurrentTab.ToString());
            j.Add("current_tab_view", w.CurrentTabView != null ? w.CurrentTabView.GetType().Name : null);
            j.Add("current_tab_view_name", w.CurrentTabView != null ? w.CurrentTabView.name : null);

            var tb = w.tabButtons;
            if (tb == null) j.Add("tab_buttons", null);
            else
            {
                var opts = new List<object>();
                if (tb.options != null)
                    for (int i = 0; i < tb.options.Count; i++)
                    {
                        var o = tb.options[i];
                        if (o == null) { opts.Add(null); continue; }
                        var wb = o.button;
                        opts.Add(new JO().Add("index", i).Add("type", o.type.ToString())
                            .Add("button_present", wb != null).Add("interactable", wb != null ? (object)wb.Interactable : null)
                            .Add("selected_by_visual_index", tb.CurrentVisualIndex == i));
                    }
                j.Add("tab_buttons", new JO().Add("current_type", tb.CurrentType.ToString())
                    .Add("current_visual_index", tb.CurrentVisualIndex).Add("option_count", opts.Count).Add("options", opts));
            }

            var tabs = new List<object>();
            if (w.tabs != null)
                for (int i = 0; i < w.tabs.Count; i++)
                {
                    var t = w.tabs[i];
                    if (t == null) { tabs.Add(null); continue; }
                    var ct = t as ChatTab;
                    var tj = new JO().Add("class", t.GetType().Name).Add("name", t.name).Add("channel", ct != null ? ct.Channel : null)
                        .Add("type", t.Type.ToString()).Add("active_self", t.gameObject.activeSelf).Add("active_in_hierarchy", t.gameObject.activeInHierarchy);
                    if (ct != null)
                        tj.Add("built_rows", ct.BuiltRows).Add("built_time_labels", ct.BuiltTimeLabels)
                          .Add("content_bottom", Num(ct.ContentBottom, 3)).Add("is_sliding", ct.IsSliding).Add("slide_progress", Num(ct.SlideProgress, 6));
                    tabs.Add(tj);
                }
            j.Add("tabs", tabs);

            bool provider = false; try { provider = ChatPanel.ChatBanProvider != null; } catch { }
            int ctype = w.CurrentChannelType();
            bool? localBanned = null;
            if (!provider)
            {
                bool mg = StaticBool(typeof(SocialOfflineStore), "_muteGlobal", false);
                bool ma = StaticBool(typeof(SocialOfflineStore), "_muteAlliance", false);
                localBanned = ctype == 0 ? mg : ma;
            }
            var sendBtn = InstField(w, "_sendBtn") as WindowButton;
            var hint = InstField(w, "_inputHint") as Label;
            var addBtn = InstField(w, "_optAddFriend") as WindowButton;
            TextInputField input = null;
            try { input = ChatSend.InputOf(w); } catch { }
            j.Add("send_button_present", sendBtn != null);
            j.Add("send_button_interactable", sendBtn != null ? (object)sendBtn.Interactable : null);
            j.Add("input_hint_text", hint != null ? hint.Text : null);
            j.Add("ban_provider_present", provider);
            j.Add("effective_banned_current", localBanned.HasValue ? (object)localBanned.Value : null);
            j.Add("input", InputState(input));

            bool optActive = false;
            try { optActive = w.OptionsPanel != null && w.OptionsPanel.activeInHierarchy; } catch { }
            j.Add("options_panel_active", optActive);
            var of = w.OptionsFor;
            j.Add("options_for", of == null ? null : (object)new JO().Add("sender", of.Sender).Add("player_id", of.PlayerId)
                .Add("text", of.Text).Add("type", of.Type).Add("channel", of.Channel));
            j.Add("options_add_friend_interactable", addBtn != null ? (object)addBtn.Interactable : null);
            j.Add("options_add_friend_present", addBtn != null);
            return j;
        }

        // ============================================================ previews（主菜单 Global 两行 + 联盟页 Alliance 两行）

        static object LabelState(Label lb)
        {
            if (lb == null) return new JO().Add("exists", false);
            return new JO().Add("exists", true)
                .Add("active_self", lb.gameObject.activeSelf).Add("active_in_hierarchy", lb.gameObject.activeInHierarchy)
                .Add("text", lb.Text);
        }

        static object BuildPreviews()
        {
            var j = new JO();
            MainMenuRuntime m = null;
            try { m = MainMenuRuntime.InstanceOrFind(); } catch { }
            if (m == null) j.Add("main_menu", new JO().Add("available", false));
            else
            {
                var mm = new JO().Add("available", true).Add("visible", m.ChatPreviewVisible).Add("tweening", m.ChatPreviewTweening);
                var container = InstField(m, "_chatPreviewContainer") as ImageQuad;
                if (container == null) mm.Add("container", new JO().Add("exists", false));
                else
                {
                    var cj = new JO().Add("exists", true).Add("active_self", container.gameObject.activeSelf)
                        .Add("active_in_hierarchy", container.gameObject.activeInHierarchy).Add("fill_amount", Num(container.FillAmount, 6));
                    try { cj.Add("tint_alpha", Num(container.Tint.a, 6)); } catch { cj.Add("tint_alpha", null); }
                    mm.Add("container", cj);
                }
                mm.Add("row0", LabelState(InstField(m, "_chatPreviewRow1") as Label));
                mm.Add("row1", LabelState(InstField(m, "_chatPreviewRow2") as Label));
                var icon = InstField(m, "_chatPreviewIcon") as Transform;
                if (icon == null) mm.Add("icon", new JO().Add("exists", false));
                else mm.Add("icon", new JO().Add("exists", true).Add("active_self", icon.gameObject.activeSelf)
                    .Add("scale_x", Num(icon.localScale.x, 6)).Add("scale_y", Num(icon.localScale.y, 6)));
                j.Add("main_menu", mm);
            }

            SocialWindow sw = SocialWindow.LastOpened;
            AlliancesTab page = null;
            try { page = sw != null ? sw.PageAlliances : null; } catch { }
            AllianceMemberTab member = null;
            try { member = page != null ? page.Member : null; } catch { }
            if (member == null) j.Add("alliance_tab", new JO().Add("available", false));
            else
            {
                var aj = new JO().Add("available", true)
                    .Add("member_variant_active", member.gameObject.activeInHierarchy)
                    .Add("visible", member.ChatPreviewVisible)
                    .Add("preview_count", member.AllianceChannelPreviewCount);
                aj.Add("row0", LabelState(InstField(member, "_previewRow1") as Label));
                aj.Add("row1", LabelState(InstField(member, "_previewRow2") as Label));
                j.Add("alliance_tab", aj);
            }
            return j;
        }

        // ============================================================ alliance：原始 DTO / UI 数据源 / 奖杯模型

        static object BuildAlliance()
        {
            var j = new JO();
            bool loaded = SocialData.AllianceLoaded;
            object rawObj = StaticField(typeof(SocialData), "_allianceStateDto");
            var dto = rawObj as SocialData.AllianceStateDto;
            bool isMember = (dto != null && dto.Current != null) || !string.IsNullOrEmpty(SocialData.AllianceName);
            int selfRole = 0; try { selfRole = SocialData.SelfRoleId(); } catch { }
            int chCount = 0; try { chCount = SocialData.AllianceChannelMessageCount(); } catch { }
            j.Add("loaded", loaded).Add("last_persist_ok", SocialData.AllianceLastPersistOk).Add("is_member", isMember);
            j.Add("name", SocialData.AllianceName).Add("my_role_id", SocialData.MyRoleId).Add("self_role_id", selfRole)
                .Add("self_role", RoleName(selfRole)).Add("alliance_trophies_header_count", SocialData.AllianceTrophies)
                .Add("member_cap", SocialData.MemberCap).Add("current_season", SocialData.CurrentSeason)
                .Add("channel_message_count", chCount);
            j.Add("snapshot", dto == null ? null : (object)StateDtoJo(dto));

            // UI 实际读的三张静态表（SocialData.Invitations / OpenAlliances / Members）
            var inv = new List<object>();
            var srcInv = SocialData.Invitations;
            if (srcInv != null) for (int i = 0; i < srcInv.Count; i++)
            {
                var x = srcInv[i]; if (x == null) { inv.Add(null); continue; }
                inv.Add(new JO().Add("name", x.Name).Add("region", x.Region).Add("members", x.Members).Add("member_max", x.MemberMax)
                    .Add("rating", x.Rating).Add("badge_id", x.BadgeId).Add("badge_tier", x.BadgeTier));
            }
            var open = new List<object>();
            var srcOpen = SocialData.OpenAlliances;
            if (srcOpen != null) for (int i = 0; i < srcOpen.Count; i++)
            {
                var x = srcOpen[i]; if (x == null) { open.Add(null); continue; }
                open.Add(new JO().Add("id", x.Id).Add("name", x.Name).Add("region", x.Region).Add("rating", x.Rating)
                    .Add("members", x.Members).Add("member_max", x.MemberMax).Add("privacy", x.Privacy)
                    .Add("badge_id", x.BadgeId).Add("badge_tier", x.BadgeTier).Add("description", x.Description)
                    .Add("draft_rating", x.DraftRating).Add("last_activity_ms", x.LastActivityMs));
            }
            var mem = new List<object>();
            var srcMem = SocialData.Members;
            if (srcMem != null) for (int i = 0; i < srcMem.Count; i++)
            {
                var x = srcMem[i]; if (x == null) { mem.Add(null); continue; }
                mem.Add(new JO().Add("index", x.Index).Add("id", x.Id).Add("name", x.Name).Add("role", x.Role).Add("role_id", x.RoleId)
                    .Add("online", x.Online).Add("status", x.Status).Add("is_player", x.IsPlayer).Add("rating", x.Rating)
                    .Add("season", x.Season).Add("draft_rating", x.DraftRating).Add("ranked_rating", x.RankedRating).Add("avatar_art", x.AvatarArt));
            }
            j.Add("ui_backing", new JO().Add("invitations", inv).Add("open_alliances", open).Add("members", mem));

            // 奖杯模型（只读 Defs/StateOf/CurrentTier/IsVisible；⛔ 不读 VisibleCountOrMinusOne 以免写 _warnedDefs）
            var trophies = new List<object>();
            var defs = AllianceTrophyModel.Defs;
            bool hasDefs = AllianceTrophyModel.HasDefs;
            if (defs != null)
            {
                for (int i = 0; i < defs.Length; i++)
                {
                    var d = defs[i];
                    if (d == null) { trophies.Add(null); continue; }
                    var st = AllianceTrophyModel.StateOf(d);
                    int tier = AllianceTrophyModel.CurrentTier(d, st);
                    bool visible = AllianceTrophyModel.IsVisible(d, st);
                    var targets = new List<object>();
                    if (d.MilestoneTargets != null) for (int k = 0; k < d.MilestoneTargets.Length; k++) targets.Add(d.MilestoneTargets[k]);
                    trophies.Add(new JO().Add("id", d.Id).Add("title_term", d.TitleTerm).Add("desc_term", d.DescTerm)
                        .Add("milestone_targets", targets).Add("reward_badge_id", d.RewardBadgeId)
                        .Add("keep_points_on_leave", d.KeepPointsOnLeave).Add("hide_if_not_achieved", d.HideIfNotAchieved)
                        .Add("dont_show_progress", d.DontShowProgress).Add("is_featured", d.IsFeatured)
                        .Add("state", new JO().Add("group_score", st.GroupScore).Add("saved_tier", st.SavedTier).Add("player_score", st.PlayerScore))
                        .Add("current_tier", tier).Add("visible", visible));
                }
            }
            j.Add("trophies", new JO().Add("has_defs", hasDefs).Add("default_defs_auto_installed", AllianceTrophyModel.DefaultDefsAutoInstalled)
                .Add("count", trophies.Count).Add("list", trophies));
            return j;
        }

        static object MemberDtoJo(SocialData.AllianceMemberDto m)
        {
            if (m == null) return null;
            return new JO().Add("id", m.Id).Add("name", m.Name).Add("role", m.Role).Add("role_id", m.RoleId)
                .Add("online", m.Online).Add("status", m.Status).Add("is_player", m.IsPlayer).Add("avatar_art", m.AvatarArt)
                .Add("rating", m.Rating).Add("season", m.Season).Add("draft_rating", m.DraftRating).Add("ranked_rating", m.RankedRating);
        }

        static object GroupJo(SocialData.AllianceGroupDto g)
        {
            if (g == null) return null;
            var members = new List<object>();
            if (g.Members != null) for (int i = 0; i < g.Members.Count; i++) members.Add(MemberDtoJo(g.Members[i]));
            return new JO().Add("id", g.Id).Add("name", g.Name).Add("desc", g.Desc).Add("region", g.Region).Add("privacy", g.Privacy)
                .Add("rating", g.Rating).Add("draft_rating", g.DraftRating).Add("badge_id", g.BadgeId).Add("badge_tier", g.BadgeTier)
                .Add("member_max", g.MemberMax).Add("season", g.Season).Add("last_activity_ms", g.LastActivityMs)
                .Add("member_count", members.Count).Add("members", members);
        }

        static object StateDtoJo(SocialData.AllianceStateDto s)
        {
            if (s == null) return null;
            var cat = new List<object>();
            if (s.Catalog != null) for (int i = 0; i < s.Catalog.Count; i++) cat.Add(GroupJo(s.Catalog[i]));
            var inv = new List<object>();
            if (s.Invited != null) for (int i = 0; i < s.Invited.Count; i++) inv.Add(GroupJo(s.Invited[i]));
            return new JO().Add("schema", s.Schema).Add("current", GroupJo(s.Current)).Add("catalog", cat).Add("invited", inv);
        }

        // ============================================================ windows（栈/顶窗）

        static object WinBrief(GameWindow w)
        {
            if (w == null) return null;
            return new JO().Add("class", w.GetType().Name).Add("name", w.name).Add("state", w.CurrentState.ToString())
                .Add("active_self", w.gameObject.activeSelf).Add("active_in_hierarchy", w.gameObject.activeInHierarchy)
                .Add("window_type", w.type.ToString());
        }

        static object BuildWindows()
        {
            var wm = WindowsManager.Instance;
            if (wm == null) return new JO().Add("available", false);
            var open = new List<object>();
            if (wm.openWindows != null) for (int i = 0; i < wm.openWindows.Count; i++) open.Add(WinBrief(wm.openWindows[i]));
            return new JO().Add("available", true).Add("current_window", WinBrief(wm.currentWindow))
                .Add("popup_window", WinBrief(wm.popUpWindow)).Add("open_count", open.Count).Add("open_windows", open);
        }

        // ============================================================ 社交窗口 / 两页状态

        static object BuildSocialWindow()
        {
            var w = SocialWindow.LastOpened;
            if (w == null) return new JO().Add("exists", false);
            var j = new JO().Add("exists", true).Add("name", w.name).Add("state", w.CurrentState.ToString())
                .Add("is_open", w.CurrentState == WindowState.Open)
                .Add("active_self", w.gameObject.activeSelf).Add("active_in_hierarchy", w.gameObject.activeInHierarchy);
            var tb = w.tabButtons;
            if (tb == null) j.Add("tab_buttons", null);
            else
            {
                var opts = new List<object>();
                if (tb.options != null)
                    for (int i = 0; i < tb.options.Count; i++)
                    {
                        var o = tb.options[i];
                        if (o == null) { opts.Add(null); continue; }
                        var wb = o.button;
                        opts.Add(new JO().Add("index", i).Add("type", o.type.ToString())
                            .Add("button_present", wb != null).Add("interactable", wb != null ? (object)wb.Interactable : null)
                            .Add("selected_by_visual_index", tb.CurrentVisualIndex == i));
                    }
                j.Add("tab_buttons", new JO().Add("current_type", tb.CurrentType.ToString())
                    .Add("current_visual_index", tb.CurrentVisualIndex).Add("option_count", opts.Count).Add("options", opts));
            }
            j.Add("current_tab", w.CurrentTab.ToString());
            j.Add("current_tab_view", w.CurrentTabView != null ? w.CurrentTabView.GetType().Name : null);

            var tabs = new List<object>();
            if (w.tabs != null)
                for (int i = 0; i < w.tabs.Count; i++)
                {
                    var t = w.tabs[i];
                    tabs.Add(t == null ? null : (object)new JO().Add("class", t.GetType().Name).Add("name", t.name).Add("type", t.Type.ToString())
                        .Add("active_self", t.gameObject.activeSelf).Add("active_in_hierarchy", t.gameObject.activeInHierarchy));
                }
            j.Add("tabs", tabs);

            var pa = w.PageAlliances; var pf = w.PageFriends;
            j.Add("page_alliances_exists", pa != null).Add("page_alliances_active", pa != null && pa.gameObject.activeInHierarchy);
            j.Add("page_friends_exists", pf != null).Add("page_friends_active", pf != null && pf.gameObject.activeInHierarchy);
            string branch = "none";
            try
            {
                if (pa != null && pa.gameObject.activeInHierarchy)
                {
                    if (pa.Member != null && pa.Member.gameObject.activeInHierarchy) branch = "member";
                    else if (pa.Search != null && pa.Search.gameObject.activeInHierarchy) branch = "search";
                }
            }
            catch { }
            j.Add("alliances_branch", branch);
            var badges = new List<object>();
            for (int i = 0; i < w.Badges.Length; i++)
            {
                var q = w.Badges[i];
                if (q == null) { badges.Add(null); continue; }
                var nb = q.GetComponent<UiBadgeNotification>();
                badges.Add(new JO().Add("index", i).Add("active_self", q.gameObject.activeSelf).Add("tint_alpha", Num(q.Tint.a, 6))
                    .Add("notification_present", nb != null)
                    .Add("notification_count", nb != null ? (object)nb.CurrentCount : null)
                    .Add("notification_alpha", nb != null ? (object)Num(nb.CurrentAlpha, 6) : null)
                    .Add("notification_target", nb != null ? (object)Num(nb.TargetFade, 6) : null));
            }
            j.Add("page_badges", badges);
            return j;
        }

        static object DropdownState(AllianceDropdownBox box)
        {
            if (box == null) return new JO().Add("exists", false);
            return new JO().Add("exists", true).Add("value", box.Value).Add("is_open", box.IsOpen)
                .Add("node_active", box.Node != null && box.Node.gameObject.activeInHierarchy)
                .Add("check_shown_row", box.CheckShownRow);
        }

        static object BuildAlliancesSearch()
        {
            SocialWindow sw = SocialWindow.LastOpened;
            AlliancesTab page = null; AllianceSearchTab s = null;
            try { page = sw != null ? sw.PageAlliances : null; s = page != null ? page.Search : null; } catch { }
            if (s == null) return new JO().Add("exists", false);
            var j = new JO().Add("exists", true).Add("active_self", s.gameObject.activeSelf).Add("active_in_hierarchy", s.gameObject.activeInHierarchy)
                .Add("on_create_tab", s.OnCreateTab).Add("showing_details", s.ShowingDetails)
                .Add("join_view_active", s.JoinAllianceView != null && s.JoinAllianceView.activeInHierarchy)
                .Add("create_view_active", s.CreateAllianceView != null && s.CreateAllianceView.activeInHierarchy)
                .Add("details_view_active", s.GeneralDetailsView != null && s.GeneralDetailsView.activeInHierarchy);
            j.Add("search_input", InputState(s.SearchInput));
            j.Add("create_name_input", InputState(s.NameInput));
            j.Add("create_desc_input", InputState(s.DescInput));
            j.Add("create_language_dropdown", DropdownState(s.LanguageBoxForTest));
            j.Add("create_privacy_dropdown", DropdownState(s.PrivacyBoxForTest));
            j.Add("last_create_name", s.LastCreateName).Add("last_create_desc", s.LastCreateDesc)
                .Add("last_create_language", s.LastCreateLanguage).Add("last_create_privacy", s.LastCreatePrivacy);
            j.Add("join_refusals", s.JoinRefusals).Add("last_join_alliance", s.LastJoinAlliance).Add("last_join_source", s.LastJoinSource);
            j.Add("server_refusals", s.ServerRefusals).Add("last_server_action", s.LastServerAction)
                .Add("last_server_subject", s.LastServerSubject).Add("last_server_source", s.LastServerSource);
            var b = s.DetailBindingForTest;
            if (b != null)
                j.Add("detail_binding", new JO().Add("variant", b.Variant.ToString()).Add("viewing_key", b.ViewingKey)
                    .Add("editing", b.Editing).Add("shown_present", b.Shown != null)
                    .Add("name_text", LabelText(b.NameLabel)).Add("alliance_rating_text", LabelText(b.AllianceRatingLabel))
                    .Add("draft_rating_text", LabelText(b.DraftRatingLabel)).Add("region_text", LabelText(b.RegionLabel))
                    .Add("desc_text", LabelText(b.DescLabel)).Add("members_text", LabelText(b.MembersLabel)));
            else j.Add("detail_binding", null);
            return j;
        }

        static bool ActiveSelf(Transform t) { return t != null && t.gameObject.activeSelf; }

        static object BuildAllianceMember()
        {
            SocialWindow sw = SocialWindow.LastOpened;
            AlliancesTab page = null; AllianceMemberTab m = null;
            try { page = sw != null ? sw.PageAlliances : null; m = page != null ? page.Member : null; } catch { }
            if (m == null) return new JO().Add("exists", false);
            var j = new JO().Add("exists", true).Add("active_self", m.gameObject.activeSelf).Add("active_in_hierarchy", m.gameObject.activeInHierarchy)
                .Add("on_trophy_tab", m.OnTrophyTab).Add("selected_trophy", m.SelectedTrophy)
                .Add("general_view_active", m.GeneralView != null && m.GeneralView.activeInHierarchy)
                .Add("trophies_view_active", m.TrophiesView != null && m.TrophiesView.activeInHierarchy)
                .Add("chat_preview_visible", m.ChatPreviewVisible).Add("alliance_channel_preview_count", m.AllianceChannelPreviewCount)
                .Add("trophy_header_text", LabelText(InstField(m, "_trophyNameLabel") as Label))
                .Add("trophy_count_text", LabelText(InstField(m, "_trophyCountLabel") as Label));
            var b = m.GeneralBinding;
            if (b == null) j.Add("general_binding", null);
            else
            {
                var bj = new JO().Add("variant", b.Variant.ToString()).Add("viewing_key", b.ViewingKey)
                    .Add("editing", b.Editing).Add("last_edit_error", b.LastEditError)
                    .Add("shown", b.Shown != null ? GroupJo(b.Shown) : null)
                    .Add("name_text", LabelText(b.NameLabel)).Add("alliance_rating_text", LabelText(b.AllianceRatingLabel))
                    .Add("draft_rating_text", LabelText(b.DraftRatingLabel)).Add("region_text", LabelText(b.RegionLabel))
                    .Add("desc_text", LabelText(b.DescLabel)).Add("members_text", LabelText(b.MembersLabel));
                var ch = b.Chrome;
                if (ch == null) bj.Add("edit_chrome", null);
                else
                {
                    var cj = new JO().Add("languages_active", ActiveSelf(ch.Languages)).Add("privacy_active", ActiveSelf(ch.Privacy))
                        .Add("edit_active", ActiveSelf(ch.Edit)).Add("confirm_active", ActiveSelf(ch.Confirm))
                        .Add("cancel_active", ActiveSelf(ch.Cancel)).Add("region_active", ActiveSelf(ch.Region))
                        .Add("desc_input", InputState(ch.DescInput))
                        .Add("language_dropdown", DropdownState(ch.LangBox)).Add("privacy_dropdown", DropdownState(ch.PrivBox));
                    bj.Add("edit_chrome", cj);
                }
                j.Add("general_binding", bj);
            }
            return j;
        }

        static object BuildFriendsTab()
        {
            SocialWindow sw = SocialWindow.LastOpened;
            FriendsTab f = null;
            try { f = sw != null ? sw.PageFriends : null; } catch { }
            if (f == null) return new JO().Add("exists", false);
            return new JO().Add("exists", true).Add("active_self", f.gameObject.activeSelf).Add("active_in_hierarchy", f.gameObject.activeInHierarchy)
                .Add("built_rows", f.BuiltRows).Add("search_input", InputState(f.SearchInput))
                .Add("last_add_friend_name", f.LastAddFriendName).Add("last_add_friend_notice", f.LastAddFriendNotice)
                .Add("last_duel_name", f.LastDuelName);
        }

        // ============================================================ duel / member_options / popup

        static object ModeState(DuelPopupWindow d, bool skirmish)
        {
            Transform hit = null; try { hit = skirmish ? d.SkirmishHit : d.ClassicHit; } catch { }
            Transform node = hit != null ? hit.parent : null;
            var j = new JO().Add("node_exists", node != null);
            if (node == null) return j;
            j.Add("active_self", node.gameObject.activeSelf).Add("active_in_hierarchy", node.gameObject.activeInHierarchy);
            WindowButton wb = null; try { wb = hit.GetComponent<WindowButton>(); } catch { }
            j.Add("interactable", wb != null ? (object)wb.Interactable : null).Add("soft_disabled", wb != null ? (object)wb.SoftDisabled : null);
            var txt = Child(node, "Button Text");
            var lb = txt != null ? txt.GetComponent<Label>() : null;
            j.Add("text", lb != null ? lb.Text : null);
            var icon = Child(node, skirmish ? "Skirmish image" : "Classic Image");
            j.Add("icon_active_self", icon != null && icon.gameObject.activeSelf);
            return j;
        }

        static object BuildDuel()
        {
            var d = DuelPopupWindow.LastOpened;
            if (d == null) return new JO().Add("exists", false);
            return new JO().Add("exists", true).Add("name", d.name).Add("state", d.CurrentState.ToString())
                .Add("is_open", d.CurrentState == WindowState.Open).Add("active_self", d.gameObject.activeSelf).Add("active_in_hierarchy", d.gameObject.activeInHierarchy)
                .Add("opponent_name", d.OpponentName).Add("player_id", d.PlayerId)
                .Add("message_text", d.MessageLabel != null ? d.MessageLabel.Text : null)
                .Add("skirmish", ModeState(d, true)).Add("classic", ModeState(d, false));
        }

        static object BuildMemberOptions()
        {
            var p = AllianceMemberOptionsPopup.LastOpened;
            if (p == null) return new JO().Add("exists", false);
            var j = new JO().Add("exists", true).Add("name", p.name).Add("state", p.CurrentState.ToString())
                .Add("is_open", p.CurrentState == WindowState.Open).Add("active_self", p.gameObject.activeSelf).Add("active_in_hierarchy", p.gameObject.activeInHierarchy)
                .Add("has_data", p.HasData);
            var v = p.View;
            j.Add("view", new JO().Add("name", v.Name).Add("id", v.Id).Add("role", v.Role).Add("role_name", RoleName(v.Role))
                .Add("is_self", v.IsSelf).Add("is_friend", v.IsFriend).Add("same_group", v.SameGroup)
                .Add("my_role", v.MyRole).Add("outrank", v.Outrank));
            string[] names = { "Challenge", "Add as a friend", "Profile", "Promote", "Demote", "Kick", "Quit", "Debug Add Skulls" };
            string[] keys = { "challenge", "add_friend", "profile", "promote", "demote", "kick", "quit", "debug_add_skulls" };
            var btns = new List<object>();
            for (int i = 0; i < names.Length; i++)
            {
                Transform node = null; Label lb = null;
                try { node = p.BtnNode(i); lb = p.BtnText(i); } catch { }
                btns.Add(new JO().Add("key", keys[i]).Add("node_name", names[i]).Add("node_exists", node != null)
                    .Add("visible", node != null && node.gameObject.activeSelf).Add("active_in_hierarchy", node != null && node.gameObject.activeInHierarchy)
                    .Add("text", lb != null ? lb.Text : null));
            }
            j.Add("buttons", btns).Add("last_confirmation_text", p.LastConfirmationText)
                .Add("name_label_text", p.NameLabel != null ? p.NameLabel.Text : null)
                .Add("anchor_present", p.Anchor.HasValue);
            return j;
        }

        static PopUpGameWindow ActiveMessagePopup()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                    for (int i = wm.openWindows.Count - 1; i >= 0; i--)
                    {
                        var p = wm.openWindows[i] as PopUpGameWindow;
                        if (p != null && p.gameObject.activeInHierarchy && p.CurrentState == WindowState.Open) return p;
                    }
            }
            catch { }
            try
            {
                var arr = UnityEngine.Object.FindObjectsByType<PopUpGameWindow>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                if (arr != null)
                    for (int i = arr.Length - 1; i >= 0; i--)
                    {
                        var p = arr[i];
                        if (p != null && p.gameObject.activeInHierarchy && p.CurrentState == WindowState.Open) return p;
                    }
            }
            catch { }
            return null;
        }

        static object BuildPopup()
        {
            var p = ActiveMessagePopup();
            if (p == null) return new JO().Add("exists", false);
            var sec = InstField(p, "_secondaryNode") as Transform;
            var prim = InstField(p, "_primaryNode") as Transform;
            return new JO().Add("exists", true).Add("name", p.name).Add("prefab_name", p.PrefabName)
                .Add("two_buttons", p.TwoButtons).Add("has_secondary", p.HasSecondary)
                .Add("state", p.CurrentState.ToString()).Add("active_self", p.gameObject.activeSelf).Add("active_in_hierarchy", p.gameObject.activeInHierarchy)
                .Add("message_key", p.MessageKey).Add("primary_key", p.PrimaryKey).Add("secondary_key", p.SecondaryKey)
                .Add("message_text", p.MessageShown).Add("primary_text", p.PrimaryShown).Add("secondary_text", p.SecondaryShown)
                .Add("primary_visible", prim != null ? prim.gameObject.activeSelf : p.PrimaryVisible)
                .Add("secondary_visible", sec != null && sec.gameObject.activeSelf);
        }
    }

    /// <summary>专用状态探针的只读泵（仅 WF_RUNTIME_DIR 非空时由 SocialRuntimeStateProbe.Install 建）。</summary>
    public sealed class SocialRuntimeStatePump : MonoBehaviour
    {
        void LateUpdate()
        {
            try { SocialRuntimeStateProbe.Tick(); } catch { }
        }

        void OnApplicationQuit()
        {
            try { SocialRuntimeStateProbe.Shutdown("quit"); } catch { }
        }

        void OnDestroy()
        {
            try { SocialRuntimeStateProbe.Shutdown("destroyed"); } catch { }
        }
    }
}
