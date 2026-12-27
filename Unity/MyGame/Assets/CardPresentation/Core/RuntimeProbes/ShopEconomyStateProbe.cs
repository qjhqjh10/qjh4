// ShopEconomyStateProbe.cs — 会话446 · C 域（商店 / 经济 / 库存 / 开包）专用只读状态探针
//
// 目的：通用底座 ShellRuntimeProbe（wf-runtime-trace/1）只读界面节点；本探针另写独立文件
//   <WF_RUNTIME_DIR>/domain_state_shop.jsonl   （schema = wf-domain-state-shop/1，一行一个 JSON 对象）
// 抓「运行期真实经济状态」：真实 Wallet 各币种/内存与盘上读数、真实 Inventories（Containers/DropTables/Shop/Cards/AltArts/Wildcards）、
//   商店页/报价/价格状态与可购判定、离线账本回执与购买/拒绝计数、已打开商店/详情/开包窗的只读控件状态（Interactable/灰/文本等）。
//
// 门控（默认完全静默）：仅当环境变量 WF_RUNTIME_DIR 非空才安装；未设置 ⇒ 不建对象、不开文件、零每帧开销。
//   WF_SHOP_STATE_INTERVAL_MS  可选，周期采样毫秒（默认 1000；0 = 只在控制文件的 marker/snapshot/stop 时写）。
// 控制：与通用底座共读 <dir>/control.jsonl（各自维护偏移；只读不改写）。只响应当前协议已有命令：
//   {"cmd":"marker","name":...}   → 立即写一行 why="marker", marker=<name>
//   {"cmd":"snapshot","name":...} → 立即写一行 why="snapshot", marker=<name>
//   {"cmd":"stop"}                → 写一行 why="stop" 后停写
//   watch_begin/watch_end/ping/其它 → 本探针忽略（归通用底座）；不发明新的控制命令。
// 只读边界（🔴 不改、不 Grant、不存盘、不调任何写口 / 购买 / 开包 / Setup / Show / 静态 ResetForTest）：
//   · Wallet：只走公开读口 Wallet.Of(key)（首次读按产品原逻辑从 _ours_Wallet 懒加载进内存，等价于任意 UI 读余额）与快照 Wallet.Gold；
//     盘上读数直接 File.ReadAllText(SaveCenter.PathOf("_ours_Wallet")) + JsonUtility 读 DTO —— 不调用 SaveCenter.GetRaw/Get（它们在坏档时会隔离/改写/出声）。
//   · 库存：BoosterOpenOwned.OwnedCount / BoosterInventoryStore.EnsureLoaded（与 UI 第一次读库存同一条懒加载；只登记内存对象+读盘，不改数量）；
//     全部条目走 Inventory<T>.SnapshotAmounts()（只读拷贝）。盘上读数直接读 InventoryStore.StorePath(name) 与 SaveCenter.PathOf("_ours_Inventory."+name) 原文件。
//   · 商店：只读 ShopData.Pages/Offers/OwnedOf/AvailableOf/SoldOut/IsVip/GoldPageMounted、ShopPriceRules 纯函数；它们内部只会做产品原本的惰性播种/读盘。
//   · 界面：只读公开 getter（WindowButton.Interactable/SoftDisabled/GrayedForTest/Hovered/Pressed、Label.Text、ImageQuad.Grey/Tint、WindowButton.OnClick 不触发），
//     TopBar.LastBuilt.Counters；BoosterInfoPopup 的私有 _loading 只反射读 bool（读不到写 null）。绝不调用 RefreshGray / ApplyTintInstant / ForceMeshUpdate 等可能改状态的方法。
//   · 不读/不写任何真实原版存档；本探针对的是复刻 Player 进程（孤立测试档请由 runner 的 env/by_side 注入既有 override，本文件不设计写口）。
//
// 输出大结构（top-level，各段独立 try/catch；失败段 = null 并在 errors[] 记 {section,type,msg}，绝不抛进游戏）：
//   schema,kind="state",seq,why,marker,ctl_seq,t_ms,app_time_s,frame,utc,utc_ms,probe,unity,is_editor,interval_ms,error_count,errors[],
//   wallet, shop_pages, shop_vip, shop_price_book, ledger, inventory, counters, ui_windows, ui_shop, ui_hud, ui_info_popup, ui_open_window
// 逐字段语义见 Unity/资料/完全复刻/方案/运行时探针分域/Shop_Economy_Probe_设计.md（本文件是唯一实现；文档与这里同步维护）。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>C 域经济状态只读探针（MonoBehaviour 类名 = 文件名；仅 WF_RUNTIME_DIR 非空时由 AutoBoot 挂到 DontDestroyOnLoad 泵上）。</summary>
    public sealed class ShopEconomyStateProbe : MonoBehaviour
    {
        public const string Schema = "wf-domain-state-shop/1";
        public const string ProbeName = "ShopEconomyStateProbe/1";
        public const string StateFileName = "domain_state_shop.jsonl";
        public const int DefaultIntervalMs = 1000;

        // ============================================================ 静态状态
        static string _dir, _outPath, _ctlPath;
        static StreamWriter _writer;
        static GameObject _pumpGo;
        static bool _stopped;
        static long _ctlOffset;
        static readonly List<byte> _ctlPending = new List<byte>();
        const int ControlLineHardCapBytes = 1024 * 1024;
        static double _intervalMs = DefaultIntervalMs;
        static double _nextPeriodicMs;
        static bool _bootEmitted;
        static int _seq;

        public static bool Enabled { get { return !string.IsNullOrEmpty(_dir) && _writer != null; } }
        public static string OutputPath { get { return _outPath; } }
        public static double IntervalMs { get { return _intervalMs; } }

        static double NowMs() { return (double)Time.realtimeSinceStartup * 1000.0; }
        static long UtcMs() { try { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } catch { return 0; } }

        static double ReadIntervalMs()
        {
            string s = null;
            try { s = Environment.GetEnvironmentVariable("WF_SHOP_STATE_INTERVAL_MS"); } catch { }
            if (!string.IsNullOrEmpty(s))
            {
                double v;
                if (double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0.0)
                    return v;
            }
            return DefaultIntervalMs;
        }

        // ============================================================ 生命周期
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            try { if (_writer != null) { _writer.Flush(); _writer.Dispose(); } } catch { }
            _writer = null; _pumpGo = null; _stopped = false; _ctlOffset = 0; _ctlPending.Clear();
            _intervalMs = DefaultIntervalMs; _nextPeriodicMs = 0; _bootEmitted = false; _seq = 0; _outPath = null; _ctlPath = null; _dir = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot() { try { Install(); } catch { /* 探针绝不影响启动 */ } }

        /// <summary>安装只读状态探针。未设 WF_RUNTIME_DIR 直接返回 false（零对象、零文件）。幂等。</summary>
        public static bool Install()
        {
            string dir = null;
            try { dir = Environment.GetEnvironmentVariable("WF_RUNTIME_DIR"); } catch { }
            if (string.IsNullOrEmpty(dir)) return false;
            if (_writer != null && _pumpGo != null) return true;
            try
            {
                Directory.CreateDirectory(dir);
                _dir = dir;
                _outPath = Path.Combine(dir, StateFileName);
                _ctlPath = Path.Combine(dir, "control.jsonl");
                _intervalMs = ReadIntervalMs();
                _writer = new StreamWriter(_outPath, false, new UTF8Encoding(false));
                _writer.NewLine = "\n";
                _writer.AutoFlush = true;
                _stopped = false; _ctlOffset = 0; _ctlPending.Clear(); _bootEmitted = false; _nextPeriodicMs = 0; _seq = 0;
                _pumpGo = new GameObject("~ShopEconomyStateProbe");
                UnityEngine.Object.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<ShopEconomyStateProbe>();
                return true;
            }
            catch (Exception e)
            {
                try { Debug.LogWarning("[ShopEconomyStateProbe] 初始化失败（探针关闭，不影响游戏）：" + e.Message); } catch { }
                try { if (_writer != null) _writer.Dispose(); } catch { }
                _writer = null; _pumpGo = null;
                return false;
            }
        }

        void LateUpdate()
        {
            if (_stopped || _writer == null) return;
            try
            {
                double now = NowMs();
                PollControl(now);
                if (_stopped || _writer == null) return;
                if (!_bootEmitted)
                {
                    EmitState("boot", null, -1);
                    _bootEmitted = true;
                    _nextPeriodicMs = NowMs() + _intervalMs;
                }
                else if (_intervalMs > 0.0 && now >= _nextPeriodicMs)
                {
                    EmitState("periodic", null, -1);
                    _nextPeriodicMs = NowMs() + _intervalMs;
                }
            }
            catch (Exception e) { try { EmitError("tick", e); } catch { } }
        }

        void OnApplicationQuit()
        {
            if (_writer == null) return;
            try { if (!_stopped) { EmitState("quit", null, -1); _stopped = true; } } catch { }
            try { _writer.Flush(); } catch { }
        }

        void OnDestroy()
        {
            if (!ReferenceEquals(gameObject, _pumpGo)) return;
            try { if (_writer != null) { _writer.Flush(); _writer.Dispose(); } } catch { }
            _writer = null; _pumpGo = null; _stopped = false;
        }

        // ============================================================ 控制文件增量读（与底座共读同一文件，各自偏移）
        static void PollControl(double now)
        {
            if (string.IsNullOrEmpty(_ctlPath)) return;
            long len;
            try { var fi = new FileInfo(_ctlPath); if (!fi.Exists) return; len = fi.Length; }
            catch { return; }
            if (len < _ctlOffset) { _ctlOffset = 0; _ctlPending.Clear(); }
            if (len == _ctlOffset) return;
            try
            {
                using (var fs = new FileStream(_ctlPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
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
                                    HandleControlLine(line, now);
                                    if (_stopped || _writer == null) return;
                                }
                                else _ctlOffset = fs.Position - (n - i - 1);
                            }
                            else if (b == (byte)'\r') { /* skip CR */ }
                            else
                            {
                                _ctlPending.Add(b);
                                if (_ctlPending.Count > ControlLineHardCapBytes)
                                {
                                    _ctlPending.Clear();
                                    EmitError("control", "line_too_long", "control line exceeded " + ControlLineHardCapBytes + " bytes without newline; dropped");
                                }
                            }
                        }
                        _ctlOffset = fs.Position;
                    }
                }
            }
            catch (IOException) { /* 正在写入：下一帧再读 */ }
            catch (UnauthorizedAccessException) { }
            catch (Exception e) { EmitError("control_read", e); }
        }

        static void HandleControlLine(string rawLine, double now)
        {
            string line = rawLine == null ? "" : rawLine.Trim().TrimStart('\uFEFF');
            if (line.Length == 0) return;
            string cmd, name; int seq;
            if (!TryParseFlatControl(line, out cmd, out name, out seq))
            {
                EmitError("control_parse", "bad_control", "control line is not a flat JSON object: " + Trunc(line, 160));
                return;
            }
            cmd = (cmd ?? "").Trim().ToLowerInvariant();
            int ci = cmd.IndexOf(':');
            if (ci > 0) { if (string.IsNullOrEmpty(name)) name = cmd.Substring(ci + 1); cmd = cmd.Substring(0, ci); }
            try
            {
                if (cmd == "marker") EmitState("marker", name, seq);
                else if (cmd == "snapshot") EmitState("snapshot", name, seq);
                else if (cmd == "stop")
                {
                    EmitState("stop", name, seq);
                    _stopped = true;
                    try { if (_writer != null) _writer.Flush(); } catch { }
                }
                // 其余命令（watch_begin/watch_end/ping/未知）归通用底座，本探针不处理也不记错。
            }
            catch (Exception e) { EmitError("control_handle:" + cmd, e); }
        }

        static string Trunc(string s, int n) { if (s == null) return ""; return s.Length <= n ? s : s.Substring(0, n) + "…"; }

        // ---- 极简扁平 JSON 控制行解析（只取 cmd/name 字符串与 seq 整数；嵌套值跳过）
        static void SkipWs(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++; }

        static bool ReadJsonString(string s, ref int i, out string val)
        {
            val = null;
            if (i >= s.Length || s[i] != '"') return false;
            i++;
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') { val = sb.ToString(); return true; }
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) return false;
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
                        if (i + 4 > s.Length) return false;
                        int code;
                        if (!int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)) return false;
                        sb.Append((char)code); i += 4; break;
                    default: return false;
                }
            }
            return false;
        }

        static bool TryParseFlatControl(string s, out string cmd, out string name, out int seq)
        {
            cmd = null; name = null; seq = -1;
            int i = 0;
            SkipWs(s, ref i);
            if (i >= s.Length || s[i] != '{') return false;
            i++;
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) return false;
                if (s[i] == '}') { i++; SkipWs(s, ref i); return i >= s.Length; }
                if (s[i] == ',') { i++; continue; }
                string key;
                if (!ReadJsonString(s, ref i, out key)) return false;
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != ':') return false;
                i++;
                SkipWs(s, ref i);
                if (i >= s.Length) return false;
                if (s[i] == '"')
                {
                    string sv;
                    if (!ReadJsonString(s, ref i, out sv)) return false;
                    if (key == "cmd") cmd = sv; else if (key == "name") name = sv;
                }
                else if (s[i] == '-' || (s[i] >= '0' && s[i] <= '9'))
                {
                    int st = i;
                    while (i < s.Length && (s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E' || (s[i] >= '0' && s[i] <= '9'))) i++;
                    int iv;
                    if (key == "seq" && int.TryParse(s.Substring(st, i - st), NumberStyles.Integer, CultureInfo.InvariantCulture, out iv)) seq = iv;
                }
                else if (s[i] == '{' || s[i] == '[')
                {
                    int depth = 0;
                    while (i < s.Length)
                    {
                        char c = s[i];
                        if (c == '"') { string dummy; if (!ReadJsonString(s, ref i, out dummy)) return false; continue; }
                        if (c == '{' || c == '[') depth++;
                        else if (c == '}' || c == ']') { depth--; i++; if (depth <= 0) break; continue; }
                        i++;
                    }
                }
                else
                {
                    while (i < s.Length && s[i] != ',' && s[i] != '}' && !char.IsWhiteSpace(s[i])) i++;
                }
            }
        }

        // ============================================================ 输出 DTO（只用于读盘上原始 JSON；中央档顶层的 _v 由 JsonUtility 忽略）
        [Serializable]
        public sealed class WalletDiskDto { public int _v; public WalletEntry[] gold; }

        [Serializable]
        public sealed class InvDiskDto { public int _v; public int version; public InvDiskRow[] rows; }

        [Serializable]
        public sealed class InvDiskRow { public string k; public int amount; public int extra; public bool hasExtra; }

        // ============================================================ JSON 写入器（自有；不依赖 ShellRuntimeProbe 的私有 RtJson）
        sealed class Jw
        {
            readonly StringBuilder _sb;
            readonly List<bool> _first = new List<bool>();
            bool _afterKey;
            public Jw(int cap) { _sb = new StringBuilder(cap); }
            void Prefix()
            {
                if (_afterKey) { _afterKey = false; return; }
                if (_first.Count > 0) { int i = _first.Count - 1; if (!_first[i]) _sb.Append(','); _first[i] = false; }
            }
            public Jw BeginObj() { Prefix(); _sb.Append('{'); _first.Add(true); return this; }
            public Jw EndObj() { _sb.Append('}'); if (_first.Count > 0) _first.RemoveAt(_first.Count - 1); return this; }
            public Jw BeginArr() { Prefix(); _sb.Append('['); _first.Add(true); return this; }
            public Jw EndArr() { _sb.Append(']'); if (_first.Count > 0) _first.RemoveAt(_first.Count - 1); return this; }
            public Jw K(string k)
            {
                int i = _first.Count - 1;
                if (i >= 0) { if (!_first[i]) _sb.Append(','); _first[i] = false; }
                AppendQuoted(k ?? "");
                _sb.Append(':');
                _afterKey = true;
                return this;
            }
            public Jw Raw(string json) { Prefix(); _sb.Append(string.IsNullOrEmpty(json) ? "null" : json); return this; }
            public Jw Str(string v) { Prefix(); if (v == null) _sb.Append("null"); else AppendQuoted(v); return this; }
            public Jw Num(int v) { Prefix(); _sb.Append(v.ToString(CultureInfo.InvariantCulture)); return this; }
            public Jw Num(long v) { Prefix(); _sb.Append(v.ToString(CultureInfo.InvariantCulture)); return this; }
            public Jw Num(float v) { Prefix(); if (float.IsNaN(v) || float.IsInfinity(v)) _sb.Append("null"); else _sb.Append(((double)v).ToString("0.######", CultureInfo.InvariantCulture)); return this; }
            public Jw Num(double v) { Prefix(); if (double.IsNaN(v) || double.IsInfinity(v)) _sb.Append("null"); else _sb.Append(v.ToString("0.######", CultureInfo.InvariantCulture)); return this; }
            public Jw Bool(bool v) { Prefix(); _sb.Append(v ? "true" : "false"); return this; }
            public Jw Null() { Prefix(); _sb.Append("null"); return this; }
            public Jw P(string k, string v) { K(k); return Str(v); }
            public Jw P(string k, int v) { K(k); return Num(v); }
            public Jw P(string k, long v) { K(k); return Num(v); }
            public Jw P(string k, float v) { K(k); return Num(v); }
            public Jw P(string k, double v) { K(k); return Num(v); }
            public Jw P(string k, bool v) { K(k); return Bool(v); }
            public Jw PF(string k, float? v) { K(k); if (v.HasValue) return Num(v.Value); return Null(); }
            public Jw PI(string k, int? v) { K(k); if (v.HasValue) return Num(v.Value); return Null(); }
            public Jw PB(string k, bool? v) { K(k); if (v.HasValue) return Bool(v.Value); return Null(); }
            public Jw Tint(Color c) { K("tint").BeginArr().Num(c.r).Num(c.g).Num(c.b).Num(c.a).EndArr(); return this; }
            public override string ToString() { return _sb.ToString(); }
            void AppendQuoted(string s)
            {
                _sb.Append('"');
                for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i];
                    switch (c)
                    {
                        case '"': _sb.Append("\\\""); break;
                        case '\\': _sb.Append("\\\\"); break;
                        case '\b': _sb.Append("\\b"); break;
                        case '\f': _sb.Append("\\f"); break;
                        case '\n': _sb.Append("\\n"); break;
                        case '\r': _sb.Append("\\r"); break;
                        case '\t': _sb.Append("\\t"); break;
                        default:
                            if (c < (char)0x20) _sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                            else _sb.Append(c);
                            break;
                    }
                }
                _sb.Append('"');
            }
        }

        // ============================================================ 行级写出 / 错误
        static void EmitError(string where, Exception e) { EmitError(where, e != null ? e.GetType().Name : "error", e != null ? e.Message : null); }

        static void EmitError(string where, string type, string msg)
        {
            if (_writer == null) return;
            try
            {
                var w = new Jw(256);
                w.BeginObj().P("schema", Schema).P("kind", "error").P("seq", ++_seq).P("where", where ?? "").P("type", type ?? "").P("msg", msg ?? "")
                 .P("t_ms", NowMs()).P("frame", Time.frameCount).P("utc_ms", UtcMs()).EndObj();
                _writer.WriteLine(w.ToString());
                _writer.Flush();
            }
            catch { }
        }

        delegate void SectionBody(Jw w);

        static string ErrJson(string section, Exception e)
        {
            var w = new Jw(192);
            w.BeginObj().P("section", section ?? "").P("type", e != null ? e.GetType().Name : "error").P("msg", e != null ? (e.Message ?? "") : "").EndObj();
            return w.ToString();
        }

        static string BuildSection(string name, List<string> errors, SectionBody body)
        {
            try
            {
                var w = new Jw(4096);
                w.BeginObj();
                body(w);
                w.EndObj();
                return w.ToString();
            }
            catch (Exception e) { errors.Add(ErrJson(name, e)); return null; }
        }

        // ============================================================ 状态行组装
        static void EmitState(string why, string marker, int ctlSeq)
        {
            if (_writer == null) return;
            var errors = new List<string>();
            // 顺序：shop_pages 先读会触发产品原本的惰性播种（Inventories.Shop / BoosterInventoryStore），inventory 随后取完整内存态。
            string shopPages = BuildSection("shop_pages", errors, WriteShopPages);
            string wallet = BuildSection("wallet", errors, WriteWallet);
            string shopVip = BuildSection("shop_vip", errors, WriteShopVip);
            string priceBook = BuildSection("shop_price_book", errors, WriteShopPriceBook);
            string ledger = BuildSection("ledger", errors, WriteLedger);
            string inventory = BuildSection("inventory", errors, WriteInventory);
            string counters = BuildSection("counters", errors, WriteCounters);
            string uiWindows = BuildSection("ui_windows", errors, WriteUiWindows);
            string uiShop = BuildSection("ui_shop", errors, WriteShopUi);
            string uiHud = BuildSection("ui_hud", errors, WriteHudUi);
            string uiInfo = BuildSection("ui_info_popup", errors, WriteInfoUi);
            string uiOpen = BuildSection("ui_open_window", errors, WriteOpenUi);

            var w = new Jw(65536);
            w.BeginObj();
            w.P("schema", Schema).P("kind", "state").P("seq", ++_seq).P("why", why ?? "").P("marker", marker).P("ctl_seq", ctlSeq);
            w.P("t_ms", NowMs()).P("app_time_s", (double)Time.time).P("frame", Time.frameCount);
            w.P("utc", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)).P("utc_ms", UtcMs());
            w.P("probe", ProbeName).P("unity", SafeUnityVersion()).P("is_editor", SafeIsEditor()).P("interval_ms", _intervalMs);
            w.P("error_count", errors.Count);
            w.K("errors").BeginArr();
            for (int i = 0; i < errors.Count; i++) w.Raw(errors[i]);
            w.EndArr();
            w.K("wallet").Raw(wallet);
            w.K("shop_pages").Raw(shopPages);
            w.K("shop_vip").Raw(shopVip);
            w.K("shop_price_book").Raw(priceBook);
            w.K("ledger").Raw(ledger);
            w.K("inventory").Raw(inventory);
            w.K("counters").Raw(counters);
            w.K("ui_windows").Raw(uiWindows);
            w.K("ui_shop").Raw(uiShop);
            w.K("ui_hud").Raw(uiHud);
            w.K("ui_info_popup").Raw(uiInfo);
            w.K("ui_open_window").Raw(uiOpen);
            w.EndObj();
            _writer.WriteLine(w.ToString());
            _writer.Flush();
        }

        static string SafeUnityVersion() { try { return Application.unityVersion; } catch { return null; } }
        static bool SafeIsEditor() { try { return Application.isEditor; } catch { return false; } }

        // ============================================================ A. 钱包（真实 Wallet + 顶栏规划键 + 商店价键 + 盘上 _ours_Wallet）
        static readonly GameCurrency[] MoneyCurrencies =
        {
            GameCurrency.gold, GameCurrency.crystals, GameCurrency.blackStones, GameCurrency.realMoney, GameCurrency.free,
            GameCurrency.unavailable, GameCurrency.raidMedals, GameCurrency.gachaTickets, GameCurrency.campaignPoints, GameCurrency.energy,
        };

        static string CurrencyName(int code)
        {
            try
            {
                if (Enum.IsDefined(typeof(GameCurrency), code)) return ((GameCurrency)code).ToString();
            }
            catch { }
            return "undefined_" + code.ToString(CultureInfo.InvariantCulture);
        }

        static bool IsDefaultTopbarCurrency(int currency)
        {
            try
            {
                var d = MainMenuRuntime.DefaultCurrencies;
                if (d != null) for (int i = 0; i < d.Length; i++) if (d[i] == currency) return true;
            }
            catch { }
            return false;
        }

        static bool TopbarLists(int currency)
        {
            try
            {
                var specs = MainMenuRuntime.CounterSpecs;
                if (specs != null) for (int i = 0; i < specs.Length; i++) if (specs[i] != null && specs[i].Currency == currency) return true;
                var es = MainMenuRuntime.EnergySpec;
                if (es != null && es.Currency == currency) return true;
            }
            catch { }
            return false;
        }

        static string TopbarWalletKeyOf(int currency)
        {
            try
            {
                var specs = MainMenuRuntime.CounterSpecs;
                if (specs != null) for (int i = 0; i < specs.Length; i++) if (specs[i] != null && specs[i].Currency == currency) return specs[i].WalletKey;
                var es = MainMenuRuntime.EnergySpec;
                if (es != null && es.Currency == currency) return es.WalletKey;
            }
            catch { }
            return null;
        }

        static List<string> CandidateWalletKeys(out HashSet<string> topKeys, out HashSet<string> shopKeys, out bool orphanGold)
        {
            topKeys = new HashSet<string>(StringComparer.Ordinal);
            shopKeys = new HashSet<string>(StringComparer.Ordinal);
            var all = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                var specs = MainMenuRuntime.CounterSpecs;
                if (specs != null) for (int i = 0; i < specs.Length; i++)
                {
                    var s = specs[i];
                    if (s == null || string.IsNullOrEmpty(s.WalletKey)) continue;
                    topKeys.Add(s.WalletKey); all.Add(s.WalletKey);
                }
                var es = MainMenuRuntime.EnergySpec;
                if (es != null && !string.IsNullOrEmpty(es.WalletKey)) { topKeys.Add(es.WalletKey); all.Add(es.WalletKey); }
            }
            catch { }
            try
            {
                for (int i = 0; i < MoneyCurrencies.Length; i++)
                {
                    string k = ShopPriceRules.WalletKeyOf(MoneyCurrencies[i]);
                    if (!string.IsNullOrEmpty(k)) { shopKeys.Add(k); all.Add(k); }
                }
            }
            catch { }
            // CardDetailPopup.SellSpareCards（CardSell）写 Wallet.Grant("gold", …)：静态核到的遗留/孤儿键（不是顶栏键，也不是 ShopPriceRules 的键）。
            orphanGold = all.Add("gold");
            var list = new List<string>(all);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        static void PutIntMapRows(Jw w, string key, List<KeyValuePair<string, int>> sorted)
        {
            w.K(key).BeginArr();
            for (int i = 0; i < sorted.Count; i++) w.BeginObj().P("key", sorted[i].Key).P("amount", sorted[i].Value).EndObj();
            w.EndArr();
        }

        static void WriteWallet(Jw w)
        {
            w.P("start_amount", Wallet.StartAmount);
            w.P("save_key", Wallet.SaveKey);
            w.P("rules", "🔶 离线自设计钱包：未记账键返回 StartAmount(2000)；Grant/扣款落 _ours_Wallet。本探针只读，不 Grant、不保存。");

            // 1) 顶栏规划表（MainMenuRuntime.CounterSpecs；TopBar.BuildResourcesBar 按 ShouldShow 过滤后建树）
            w.K("topbar_specs").BeginArr();
            var specs = MainMenuRuntime.CounterSpecs;
            if (specs != null)
            {
                for (int i = 0; i < specs.Length; i++)
                {
                    var s = specs[i];
                    if (s == null) continue;
                    int owned = 0, max = 0; bool show = false; string counterText = null;
                    try { owned = MainMenuRuntime.OwnedOf(s.Currency); } catch { }
                    try { max = MainMenuRuntime.MaxOf(s.Currency); } catch { }
                    try { show = MainMenuRuntime.ShouldShow(s.Currency); } catch { }
                    try { counterText = MainMenuRuntime.CounterText(owned, max); } catch { }
                    w.BeginObj();
                    w.P("order", i).P("currency", s.Currency).P("currency_name", CurrencyName(s.Currency)).P("icon", s.Icon).P("wallet_key", s.WalletKey);
                    w.P("default_visible", IsDefaultTopbarCurrency(s.Currency)).P("max_amount", max).P("should_show", show).P("owned_via_topbar", owned).P("counter_text", counterText);
                    if (!string.IsNullOrEmpty(s.WalletKey)) w.P("wallet_amount_at_topbar_key", Wallet.Of(s.WalletKey));
                    else w.K("wallet_amount_at_topbar_key").Null();
                    w.EndObj();
                }
            }
            w.EndArr();

            // 2) 能量（单独一张表；EnergyInResourcesBar=false 时不进顶栏）
            w.K("energy_spec").BeginObj();
            var es = MainMenuRuntime.EnergySpec;
            if (es != null)
            {
                int owned = 0; bool show = false;
                try { owned = MainMenuRuntime.OwnedOf(es.Currency); } catch { }
                try { show = MainMenuRuntime.ShouldShow(es.Currency); } catch { }
                w.P("currency", es.Currency).P("currency_name", CurrencyName(es.Currency)).P("icon", es.Icon).P("wallet_key", es.WalletKey).P("max_amount", es.MaxAmount)
                 .P("owned_via_topbar", owned).P("should_show", show).P("listed_in_resources_bar", MainMenuRuntime.EnergyInResourcesBar);
                w.K("wallet_amount_at_topbar_key").Null();
            }
            w.EndObj();

            // 3) 商店价键（ShopPriceRules.WalletKeyOf）↔ 顶栏键 对照（只读列出，不改产品）
            w.K("shop_price_keys").BeginArr();
            for (int ci = 0; ci < MoneyCurrencies.Length; ci++)
            {
                var c = MoneyCurrencies[ci];
                int code = (int)c;
                string shopKey = null; try { shopKey = ShopPriceRules.WalletKeyOf(c); } catch { }
                string topKey = TopbarWalletKeyOf(code);
                bool listed = TopbarLists(code);
                int topOwned = 0; if (listed) { try { topOwned = MainMenuRuntime.OwnedOf(code); } catch { } }
                bool isWallet = c == GameCurrency.gold || c == GameCurrency.crystals || c == GameCurrency.blackStones || c == GameCurrency.gachaTickets
                             || c == GameCurrency.campaignPoints || c == GameCurrency.energy || c == GameCurrency.raidMedals;
                string alignment;
                if (!isWallet) alignment = "not_a_wallet_currency";
                else if (shopKey != null && topKey != null && string.Equals(shopKey, topKey, StringComparison.Ordinal)) alignment = "same_key";
                else if (shopKey != null && topKey != null) alignment = "different_keys";
                else if (shopKey != null) alignment = "shop_key_not_read_by_topbar";
                else if (topKey != null) alignment = "topbar_key_not_used_by_shop";
                else alignment = "neither_side_has_wallet_key";

                w.BeginObj();
                w.P("currency", code).P("currency_name", CurrencyName(code)).P("wallet_currency", isWallet);
                w.P("shop_wallet_key", shopKey);
                if (!string.IsNullOrEmpty(shopKey)) w.P("shop_amount_for_key", Wallet.Of(shopKey)); else w.K("shop_amount_for_key").Null();
                w.P("topbar_listed", listed).P("topbar_wallet_key", topKey).P("topbar_owned", topOwned);
                w.P("topbar_displays_zero_when_unlisted", !listed && isWallet);
                w.P("alignment", alignment);
                w.EndObj();
            }
            w.EndArr();

            // 4) 候选键（先各读一次 Of：触发 Wallet 自身的一次性懒加载，等价任意 UI 读余额；不写任何值）
            HashSet<string> topKeys, shopKeys; bool orphanGold;
            var cand = CandidateWalletKeys(out topKeys, out shopKeys, out orphanGold);
            var candAmount = new Dictionary<string, int>(StringComparer.Ordinal);
            var candBooked = new Dictionary<string, bool>(StringComparer.Ordinal);
            for (int i = 0; i < cand.Count; i++)
            {
                string k = cand[i];
                try { candAmount[k] = Wallet.Of(k); } catch { candAmount[k] = 0; }
            }
            var booked = new List<KeyValuePair<string, int>>();
            try { foreach (var kv in Wallet.Gold) booked.Add(kv); } catch (Exception e) { throw new Exception("Wallet.Gold 枚举失败: " + e.Message); }
            booked.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            var memBooked = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < booked.Count; i++) { memBooked[booked[i].Key] = booked[i].Value; if (!candBooked.ContainsKey(booked[i].Key)) candBooked[booked[i].Key] = true; }
            for (int i = 0; i < cand.Count; i++) if (!candBooked.ContainsKey(cand[i])) candBooked[cand[i]] = false;

            w.K("memory_raw").BeginObj();
            w.P("booked_key_count", booked.Count);
            PutIntMapRows(w, "booked", booked);
            w.EndObj();

            w.K("candidate_keys").BeginArr();
            for (int i = 0; i < cand.Count; i++)
            {
                string k = cand[i];
                bool isBooked = false; try { isBooked = Wallet.Gold.ContainsKey(k); } catch { }
                int amt = 0; candAmount.TryGetValue(k, out amt);
                w.BeginObj().P("key", k).P("amount", amt).P("booked_in_memory", isBooked).P("is_unbooked_default", !isBooked)
                 .P("used_by_topbar_specs", topKeys.Contains(k)).P("used_by_shop_price_rules", shopKeys.Contains(k)).P("orphan_card_sell_key", orphanGold && k == "gold").EndObj();
            }
            w.EndArr();

            // 5) 盘上 _ours_Wallet 原文（纯读；不经 SaveCenter.GetRaw，避免坏档隔离副作用）
            string path = null; try { path = SaveCenter.PathOf(Wallet.SaveKey); } catch { }
            bool exists = false; int bytes = 0; string readErr = null; string raw = null;
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    exists = true;
                    raw = File.ReadAllText(path, Encoding.UTF8);
                    bytes = raw != null ? Encoding.UTF8.GetByteCount(raw) : 0;
                }
            }
            catch (Exception e) { readErr = e.GetType().Name + ": " + e.Message; }
            bool parsed = false; int diskV = -1; string parseErr = null; var diskRows = new List<KeyValuePair<string, int>>();
            if (raw != null)
            {
                try
                {
                    var dto = JsonUtility.FromJson<WalletDiskDto>(raw);
                    if (dto != null)
                    {
                        parsed = true; diskV = dto._v;
                        if (dto.gold != null) for (int i = 0; i < dto.gold.Length; i++)
                        {
                            var e = dto.gold[i];
                            if (e != null && !string.IsNullOrEmpty(e.key)) diskRows.Add(new KeyValuePair<string, int>(e.key, e.amount));
                        }
                    }
                }
                catch (Exception e) { parseErr = e.GetType().Name + ": " + e.Message; }
            }
            diskRows.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            var diskMap = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < diskRows.Count; i++) diskMap[diskRows[i].Key] = diskRows[i].Value;

            w.K("disk").BeginObj();
            w.P("path", path).P("exists", exists).P("bytes", bytes).P("read_ok", readErr == null).P("read_error", readErr)
             .P("parsed", parsed).PI("v", parsed ? (int?)diskV : null).P("parse_error", parseErr).P("row_count", diskRows.Count);
            PutIntMapRows(w, "rows", diskRows);
            w.EndObj();

            // 6) 内存记账（Wallet.Gold）vs 盘上行
            var inMemNotDisk = new List<string>();
            var diskNotMem = new List<string>();
            var mismatch = new List<string>();
            for (int i = 0; i < booked.Count; i++)
            {
                int dv;
                if (!diskMap.TryGetValue(booked[i].Key, out dv)) inMemNotDisk.Add(booked[i].Key);
                else if (dv != booked[i].Value) mismatch.Add(booked[i].Key);
            }
            if (!exists) { inMemNotDisk.Clear(); for (int i = 0; i < booked.Count; i++) inMemNotDisk.Add(booked[i].Key); mismatch.Clear(); }
            for (int i = 0; i < diskRows.Count; i++) if (!memBooked.ContainsKey(diskRows[i].Key)) diskNotMem.Add(diskRows[i].Key);
            w.K("memory_vs_disk").BeginObj();
            w.P("consistent", readErr == null && parseErr == null && inMemNotDisk.Count == 0 && diskNotMem.Count == 0 && mismatch.Count == 0);
            w.P("disk_absent", !exists);
            w.K("in_memory_not_on_disk").BeginArr(); for (int i = 0; i < inMemNotDisk.Count; i++) w.Str(inMemNotDisk[i]); w.EndArr();
            w.K("on_disk_not_in_memory").BeginArr(); for (int i = 0; i < diskNotMem.Count; i++) w.Str(diskNotMem[i]); w.EndArr();
            w.K("amount_mismatch_keys").BeginArr(); for (int i = 0; i < mismatch.Count; i++) w.Str(mismatch[i]); w.EndArr();
            w.EndObj();
        }

        // ============================================================ B. 商店页 / 报价 / 价格状态（真实 ShopData）
        static void WriteShopPages(Jw w)
        {
            var pages = ShopData.Pages;
            int pageCount = pages != null ? pages.Length : 0;
            w.P("pages_count", pageCount);
            w.P("legacy_fixture_pages", ShopStorefrontManifest.LegacyFixturePagesForTest);
            w.P("gold_page_mounted", ShopData.GoldPageMounted);
            // 🆕 会话451续/452：生产=1页签「增强包」/13 货架/内嵌开包模拟器配置价 0=免费体验开包（非经济系统）；以下为只读诊断字段（本地离线模拟，不联网）。
            w.P("production_packs_active", ShopStorefrontManifest.ProductionPacksActive).P("economy_mode", "free_opening_simulator_nonofficial");
            w.P("economy_config_loaded", SafeBool(() => ShopEconomyConfig.Loaded)).P("economy_config_error", SafeToString(() => ShopEconomyConfig.LoadError ?? ""));
            var eco = ShopEconomyConfig.Data;
            w.P("economy_currency", eco != null ? (eco.currency ?? "") : "").P("economy_default_booster_price", eco != null ? eco.defaultBoosterPrice : 0).P("economy_entry_count", SafeInt(() => ShopEconomyConfig.EntryCount));
            w.P("economy_self_designed_nonofficial", true);
            w.P("legacy_migration_ran", SafeBool(() => ShopLegacyBoosterMigration.Ran)).P("legacy_migration_last_moved", SafeInt(() => ShopLegacyBoosterMigration.LastMovedCount)).P("legacy_migration_total_moved", SafeInt(() => ShopLegacyBoosterMigration.TotalMoved)).P("legacy_migration_save_failed", SafeInt(() => ShopLegacyBoosterMigration.LastSaveFailed));
            // 🆕 会话453（N-05 · 只读诊断）：旧版已购卡包入口（🔶 自设计，非在售）。只读库存计数；全 0 ⇒ 入口不建任何节点。
            w.P("legacy_inventory_expected_variants", ShopLegacyInventoryEntry.ExpectedLegacyVariants)
             .P("legacy_inventory_owned_kinds", SafeInt(() => ShopLegacyInventoryEntry.OwnedLegacyKindCount()))
             .P("legacy_inventory_owned_total", SafeInt(() => ShopLegacyInventoryEntry.TotalLegacyOwned()))
             .P("legacy_inventory_opens", SafeInt(() => ShopTabPage.LegacyContainerOpens))
             .P("legacy_inventory_refusals", SafeInt(() => ShopTabPage.LegacyOpenRefusals))
             .P("legacy_inventory_last_opened", SafeToString(() => ShopTabPage.LastLegacyOpenedId ?? ""));
            int totOffers = 0, priced = 0, freeN = 0, rmUnknown = 0, rmPriced = 0, unavailable = 0, other = 0, purchasable = 0, ownedPositive = 0, soldOut = 0, realContainers = 0, realGold = 0, tradeBlocked = 0, withGrants = 0;

            w.K("pages").BeginArr();
            for (int p = 0; p < pageCount; p++)
            {
                var spec = pages[p];
                var arr = ShopData.Offers(p);
                if (arr == null) arr = new ShopOffer[0];
                int cTotal = arr.Length, cPriced = 0, cFree = 0, cRmUnknown = 0, cRmPriced = 0, cUnavail = 0, cOther = 0, cPurch = 0, cOwnedPos = 0, cSoldOut = 0, cBlocked = 0;
                w.BeginObj();
                w.P("index", p).P("stable_id", spec.StableId).P("key", spec.Key).P("label", spec.Label).P("prefab", spec.Prefab);
                w.P("tab", SafeToString(() => spec.Tab.ToString())).P("term", spec.Term);
                string termText = null; try { if (!string.IsNullOrEmpty(spec.Icon) || !string.IsNullOrEmpty(spec.Term)) termText = Loc.T(spec.Term); } catch { }
                w.P("term_text", termText);
                w.P("icon", spec.Icon).P("kind", SafeToString(() => spec.Kind.ToString())).P("builder", SafeToString(() => spec.Builder.ToString()))
                 .P("flexible", spec.Flexible).P("enabled", spec.Enabled).P("timer_as_text", spec.TimerAsText).P("source", spec.Source).P("note", spec.Note);
                w.P("is_real_shelf_page", p == ShopData.RealPacksPage);
                w.P("offers_count", cTotal);
                w.K("offers").BeginArr();
                for (int i = 0; i < cTotal; i++)
                {
                    ShopOffer o = arr[i];
                    ShopPrice pr = o.Price;
                    int owned = ShopData.OwnedOf(p, i);
                    int avail = ShopData.AvailableOf(p, i);
                    bool so = ShopData.SoldOut(p, i);
                    string status = SafeToString(() => pr.Status.ToString());
                    bool canPay = false; bool afford = false; string plain = null; string text = null; string iconArt = null; bool iconSlot = false; string wk = null;
                    try { canPay = ShopPriceRules.IsPurchasable(pr); } catch { }
                    try { afford = ShopPriceRules.CanAfford(pr); } catch { }
                    try { plain = ShopPriceRules.PlainText(pr); } catch { }
                    try { text = ShopPriceRules.Text(pr, o.StrikeThrough); } catch { }
                    try { iconArt = ShopPriceRules.IconArtFor(pr.Currency); } catch { }
                    try { iconSlot = ShopPriceRules.HasPriceIconSlot(pr); } catch { }
                    try { wk = ShopPriceRules.WalletKeyOf(pr.Currency); } catch { }

                    totOffers++;
                    if (status == "CurrencyPriced") { priced++; cPriced++; } else if (status == "Free") { freeN++; cFree++; }
                    else if (status == "RealMoneyUnknown") { rmUnknown++; cRmUnknown++; } else if (status == "RealMoneyPriced") { rmPriced++; cRmPriced++; }
                    else if (status == "Unavailable") { unavailable++; cUnavail++; } else { other++; cOther++; }
                    if (canPay) { purchasable++; cPurch++; }
                    if (owned > 0) { ownedPositive++; cOwnedPos++; }
                    if (so) { soldOut++; cSoldOut++; }
                    bool isRC = o.IsRealContainerOffer, isRG = o.IsRealGoldOffer;
                    if (isRC) realContainers++;
                    if (isRG) realGold++;
                    bool blocked = !string.IsNullOrEmpty(o.TradeBlockReason);
                    if (blocked) { tradeBlocked++; cBlocked++; }
                    int grantsCount = o.Grants != null ? o.Grants.Length : 0;
                    if (grantsCount > 0) withGrants++;

                    w.BeginObj();
                    w.P("index", i).P("name", o.Name).P("type", o.Type);
                    w.P("kind", SafeToString(() => o.Kind.ToString())).P("source", SafeToString(() => o.Source.ToString()))
                     .P("name_source", SafeToString(() => o.NameSource.ToString())).P("type_source", SafeToString(() => o.TypeSource.ToString()));
                    w.P("owned", owned).P("available", avail).P("available_max", o.AvailableMax).P("available_state_raw", o.Available).P("sold_out", so);
                    w.P("rarity", o.Rarity).P("strike_through", o.StrikeThrough).P("timed", o.Timed).P("new_discount", o.NewDiscount).P("grants_count", grantsCount);
                    w.K("price").BeginObj();
                    w.P("currency", (int)pr.Currency).P("currency_name", CurrencyName((int)pr.Currency)).P("amount", pr.Amount).P("iap_localized_price", pr.IapLocalizedPrice)
                     .P("source", SafeToString(() => pr.Source.ToString())).P("status", status).P("plain_text", plain).P("text", text);
                    w.P("is_real_money", SafeBool(() => pr.IsRealMoney)).P("has_iap_price", SafeBool(() => pr.HasIapPrice));
                    w.P("purchasable_offline", canPay).P("can_afford", afford).P("has_icon_slot_by_rule", iconSlot).P("icon_art", iconArt).P("wallet_key_for_currency", wk);
                    w.EndObj();
                    w.P("container_id", o.ContainerId).P("is_real_container_offer", isRC).P("is_real_gold_offer", isRG).P("gold_tier", o.GoldTier).P("gold_amount", o.GoldAmount);
                    w.P("trade_block_reason", o.TradeBlockReason).P("price_evidence", o.PriceEvidence);
                    w.P("background_art", o.BackgroundArt).P("art", o.Art).P("background_source", o.BackgroundSource).P("art_source", o.ArtSource);
                    w.P("description_term", o.DescriptionTerm).P("item_id", o.ItemId).P("item_id_reason", o.ItemIdReason);
                    w.P("container_army", o.ContainerArmy).P("container_type_code", o.ContainerTypeCode).P("container_name_key", o.ContainerNameKey)
                     .P("legendary_id", o.LegendaryId).P("preview_sprite", o.PreviewSprite).P("container_src", o.ContainerSrc).P("name_evidence", o.NameEvidence).P("type_evidence", o.TypeEvidence);
                    w.K("slot_ids").BeginArr(); if (o.SlotIds != null) for (int s = 0; s < o.SlotIds.Length; s++) w.Str(o.SlotIds[s]); w.EndArr();
                    w.EndObj();
                }
                w.EndArr(); // offers
                w.K("summary").BeginObj();
                w.P("offers_count", cTotal).P("currency_priced", cPriced).P("free", cFree).P("real_money_unknown", cRmUnknown).P("real_money_priced", cRmPriced)
                 .P("unavailable", cUnavail).P("other_status", cOther).P("purchasable_offline", cPurch).P("owned_positive", cOwnedPos).P("sold_out", cSoldOut).P("trade_blocked", cBlocked);
                w.EndObj();
                w.EndObj(); // page
            }
            w.EndArr(); // pages

            w.K("summary").BeginObj();
            w.P("total_offers", totOffers).P("currency_priced", priced).P("free", freeN).P("real_money_unknown", rmUnknown).P("real_money_priced", rmPriced)
             .P("unavailable", unavailable).P("other_status", other).P("purchasable_offline", purchasable).P("owned_positive", ownedPositive).P("sold_out", soldOut)
             .P("real_container_offers", realContainers).P("real_gold_offers", realGold).P("with_grants", withGrants).P("trade_blocked", tradeBlocked);
            w.EndObj();
        }

        static string SafeToString(Func<string> f) { try { return f(); } catch { return null; } }
        static bool SafeBool(Func<bool> f) { try { return f(); } catch { return false; } }

        static void WriteShopVip(Jw w)
        {
            w.P("is_vip", ShopData.IsVip).P("can_purchase_formula", ShopData.CanPurchase())
             .P("required_item_id", ShopData.RequiredItemId).P("vip_expires_known", ShopData.VipExpiresAt.HasValue)
             .P("vip_page_index", ShopTabPage.VipPage).P("vip_status_items_source", "ShopData.IsVip/CanPurchase；真实资格与到期时刻本地无输入，仅记录当前运行时读数");
        }

        static void WriteShopPriceBook(Jw w)
        {
            w.K("price_book").BeginObj();
            w.P("production_verified_count", OfflineBoosterPriceBook.ProductionVerifiedCount).P("synthetic_count_for_test", OfflineBoosterPriceBook.SyntheticCountForTest)
             .P("offline_self_designed_economy_count", SafeInt(() => OfflineBoosterPriceBook.OfflineSelfDesignedEconomyCount)).EndObj();
            w.K("tables").BeginObj();
            w.P("booster_tables_loaded", BoosterTables.Loaded).P("container_count", BoosterTables.ContainerCount).P("droptable_count", BoosterTables.DropTableCount).P("load_error", BoosterTables.LoadError)
             .P("expected_containers", BoosterOfferShelf.ExpectedContainers).P("expected_droptables", BoosterOfferShelf.ExpectedDropTables).P("expected_slots", BoosterOfferShelf.ExpectedSlots)
             // 🆕 会话451续：内嵌 offline_mod overlay（🔶 自设计，非官方掉落表；与官方 11/34 分开计数）
             .P("offline_mod_loaded", SafeBool(() => BoosterTables.OfflineModLoaded)).P("offline_mod_container_count", SafeInt(() => BoosterTables.OfflineModContainerCount)).P("offline_mod_droptable_count", SafeInt(() => BoosterTables.OfflineModDropTableCount)).P("offline_mod_load_error", BoosterTables.OfflineModLoadError)
             .EndObj();
            w.K("guarantee").BeginObj();
            w.P("threshold", BoosterInfoPopup.GuaranteeThreshold).P("counter_storage_supported", false).P("real_counter_fn_at_zero", BoosterInfoPopup.RealGuaranteeCounter(0));
            BoosterInfoPopup last = null; try { last = BoosterInfoPopup.LastOpened; } catch { }
            if (last != null) { w.P("last_popup_shown_counter", last.ShownCounter).P("last_popup_slider_fill_w", last.SliderFillW); }
            else { w.K("last_popup_shown_counter").Null(); w.K("last_popup_slider_fill_w").Null(); }
            w.P("note", "复刻商店代码里只有 BoosterInfoPopup.GuaranteeThreshold=30 与展示用 RealGuaranteeCounter(0)/CounterSample；未找到卡包保底计数的内存或落盘字段，本探针如实记 null/false，不推断不写入。");
            w.EndObj();
        }

        static void WriteLedger(Jw w)
        {
            w.P("success_count", OfflineShopLedger.SuccessCount).P("failure_count", OfflineShopLedger.FailureCount).P("rollback_incomplete_count", OfflineShopLedger.RollbackIncompleteCount);
            ShopTradeOutcome oc = OfflineShopLedger.LastOutcome;
            w.K("last_outcome").BeginObj();
            w.P("has_outcome", !(string.IsNullOrEmpty(oc.Reason) && string.IsNullOrEmpty(oc.ContainerId) && oc.Failure == ShopTradeFailure.None && !oc.Success && oc.WalletBefore == 0 && oc.WalletAfter == 0 && oc.OwnedBefore == 0 && oc.OwnedAfter == 0));
            w.P("success", oc.Success).P("failure", SafeToString(() => oc.Failure.ToString())).P("reason", oc.Reason).P("container_id", oc.ContainerId);
            w.P("currency", (int)oc.Currency).P("currency_name", CurrencyName((int)oc.Currency)).P("price_amount", oc.PriceAmount).P("price_evidence", oc.PriceEvidence).P("wallet_key", oc.WalletKey);
            w.P("wallet_before", oc.WalletBefore).P("wallet_after", oc.WalletAfter).P("owned_before", oc.OwnedBefore).P("owned_after", oc.OwnedAfter);
            w.P("wallet_debited", oc.WalletDebited).P("rolled_back", oc.RolledBack).P("rollback_incomplete", oc.RollbackIncomplete).P("persisted", oc.Persisted);
            w.EndObj();
        }

        // ============================================================ C. 库存（真实 Inventories + 盘上 containers/droptables/shop 原文件对照）
        static SortedDictionary<string, int> SortedSnap<T>(Inventory<T> inv, out int nonzero, out long total) where T : class
        {
            var result = new SortedDictionary<string, int>(StringComparer.Ordinal);
            nonzero = 0; total = 0;
            if (inv == null) return result;
            var snap = inv.SnapshotAmounts();
            if (snap == null) return result;
            foreach (var kv in snap) { result[kv.Key] = kv.Value; if (kv.Value != 0) nonzero++; total += kv.Value; }
            return result;
        }

        static void PutInvMemory(Jw w, SortedDictionary<string, int> rows, int nonzero, long total, bool includeRows, bool includeOwned)
        {
            w.P("entry_count", rows.Count).P("nonzero_count", nonzero).P("total_units", total);
            if (includeRows)
            {
                w.K("rows").BeginArr();
                foreach (var kv in rows) w.BeginObj().P("id", kv.Key).P("amount", kv.Value).P("nonzero", kv.Value != 0).EndObj();
                w.EndArr();
            }
            if (includeOwned)
            {
                w.K("owned").BeginArr();
                foreach (var kv in rows) if (kv.Value > 0) w.BeginObj().P("id", kv.Key).P("amount", kv.Value).EndObj();
                w.EndArr();
            }
        }

        sealed class DiskInv
        {
            public string Path; public bool Exists, ReadOk, Parsed; public int Bytes, V, Version; public string ReadError, ParseError;
            public List<InvDiskRow> Rows = new List<InvDiskRow>();
        }

        static DiskInv ReadDiskInv(string path)
        {
            var d = new DiskInv { Path = path, V = -1, Version = -1 };
            string raw = null;
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) { d.Exists = true; raw = File.ReadAllText(path, Encoding.UTF8); d.ReadOk = true; d.Bytes = raw != null ? Encoding.UTF8.GetByteCount(raw) : 0; }
                else d.ReadOk = true;
            }
            catch (Exception e) { d.ReadError = e.GetType().Name + ": " + e.Message; d.ReadOk = false; }
            if (raw != null)
            {
                try
                {
                    var dto = JsonUtility.FromJson<InvDiskDto>(raw);
                    if (dto != null)
                    {
                        d.Parsed = true; d.V = dto._v; d.Version = dto.version;
                        if (dto.rows != null) for (int i = 0; i < dto.rows.Length; i++) { if (dto.rows[i] != null) d.Rows.Add(dto.rows[i]); }
                    }
                }
                catch (Exception e) { d.ParseError = e.GetType().Name + ": " + e.Message; }
            }
            return d;
        }

        static void PutOneDisk(Jw w, string prop, string path, SortedDictionary<string, int> memory)
        {
            var d = ReadDiskInv(path);
            w.K(prop).BeginObj();
            w.P("path", d.Path).P("exists", d.Exists).P("bytes", d.Bytes).P("read_ok", d.ReadOk).P("read_error", d.ReadError)
             .P("parsed", d.Parsed).PI("v", d.Parsed && d.V >= 0 ? (int?)d.V : null).PI("version", d.Parsed && d.Version >= 0 ? (int?)d.Version : null).P("parse_error", d.ParseError).P("row_count", d.Rows.Count);
            var diskMap = new Dictionary<string, int>(StringComparer.Ordinal);
            w.K("rows").BeginArr();
            for (int i = 0; i < d.Rows.Count; i++)
            {
                var r = d.Rows[i];
                if (r == null || string.IsNullOrEmpty(r.k)) continue;
                diskMap[r.k] = r.amount;
                w.BeginObj().P("k", r.k).P("amount", r.amount).P("extra", r.extra).P("has_extra", r.hasExtra).EndObj();
            }
            w.EndArr();
            var ids = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var kv in memory) if (kv.Value != 0) ids.Add(kv.Key);
            foreach (var k in diskMap.Keys) ids.Add(k);
            int memN = 0, diskN = 0;
            w.K("mismatches").BeginArr();
            foreach (var id in ids)
            {
                int mv, dv; bool hasM = memory.TryGetValue(id, out mv); if (!hasM) mv = 0; bool hasD = diskMap.TryGetValue(id, out dv); if (!hasD) dv = 0;
                if (mv != dv) { if (hasM) memN++; else diskN++; w.BeginObj().P("id", id).P("memory", mv).P("disk", dv).P("in_memory", hasM).P("on_disk", hasD).EndObj(); }
            }
            w.EndArr();
            bool clean = d.ReadOk && d.ParseError == null && (d.Exists ? d.Parsed : true);
            w.P("memory_vs_disk_consistent", clean && memN == 0 && diskN == 0);
            w.EndObj();
        }

        static void PutInvDisk(Jw w, string storeName, SortedDictionary<string, int> memory)
        {
            w.K("disk").BeginObj();
            string legacy = null, central = null;
            try { legacy = InventoryStore.StorePath(storeName); } catch { }
            try { central = SaveCenter.PathOf(SaveKeys.OursInventoryPrefix + storeName); } catch { }
            PutOneDisk(w, "legacy", legacy, memory);
            PutOneDisk(w, "central", central, memory);
            w.EndObj();
        }

        static void WriteInventory(Jw w)
        {
            w.P("inventory_store_on", InventoryStore.StoreOn).P("save_center_store_on", SaveCenter.StoreOn);
            w.P("inventory_override_dir", InventoryStore.OverrideDir).P("save_center_override_root", SaveCenter.OverrideRoot);
            w.P("inventory_last_store_path", InventoryStore.LastStorePath).P("inventory_last_store_error", InventoryStore.LastStoreError);
            w.P("containers_save_name", BoosterInventoryStore.ContainersName).P("droptables_save_name", BoosterInventoryStore.DropTablesName);
            string loadErr = null;
            try { BoosterInventoryStore.EnsureLoaded(); } catch (Exception e) { loadErr = e.GetType().Name + ": " + e.Message; }
            w.P("ensure_loaded_ok", loadErr == null).P("ensure_load_error", loadErr);

            int nz; long tot;
            var cont = SortedSnap<ContainerItem>(Inventories.Containers, out nz, out tot);
            w.K("containers").BeginObj().P("kind", "Inventory<ContainerItem>（原版 ShopContainerInventory 的离线等价）").P("store_name", BoosterInventoryStore.ContainersName);
            PutInvMemory(w, cont, nz, tot, true, true); PutInvDisk(w, BoosterInventoryStore.ContainersName, cont); w.EndObj();

            var drops = SortedSnap<DropTableItemRef>(Inventories.DropTables, out nz, out tot);
            w.K("droptables").BeginObj().P("kind", "Inventory<DropTableItemRef>（DropTableItem 未展开掉落表）").P("store_name", BoosterInventoryStore.DropTablesName);
            PutInvMemory(w, drops, nz, tot, true, true); PutInvDisk(w, BoosterInventoryStore.DropTablesName, drops); w.EndObj();

            var shop = SortedSnap<ShopItem>(Inventories.Shop, out nz, out tot);
            w.K("shop_fixture").BeginObj().P("kind", "Inventory<ShopItem>（旧 fixture 拥有数 + 限购余数；与 Containers 是两份账）").P("store_name", ShopData.InventoryName);
            PutInvMemory(w, shop, nz, tot, true, true); PutInvDisk(w, ShopData.InventoryName, shop); w.EndObj();

            var alt = SortedSnap<AltArtUnlock>(Inventories.AltArts, out nz, out tot);
            w.K("altarts").BeginObj().P("kind", "AlternateArtInventory（仅内存快照；是否播种取决于收藏入口是否走过）"); PutInvMemory(w, alt, nz, tot, true, false); w.EndObj();

            var wild = SortedSnap<InventoryWildcard>(Inventories.Wildcards, out nz, out tot);
            w.K("wildcards").BeginObj().P("kind", "WildcardInventory（条目表 + 发出信号；数量正本另在 CardProgress）"); PutInvMemory(w, wild, nz, tot, true, false); w.EndObj();

            var cards = SortedSnap<RuleEngine.CardDef>(Inventories.Cards, out nz, out tot);
            w.K("cards_summary").BeginObj().P("kind", "CardInventory（全解锁播种；只给汇总不逐卡铺行，避免每行上千条）"); PutInvMemory(w, cards, nz, tot, false, false); w.EndObj();

            w.K("owned_counts").BeginArr();
            var rows = BoosterTables.Containers;
            if (rows != null) for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i]; if (r == null || string.IsNullOrEmpty(r.id)) continue;
                int owned = 0; try { owned = BoosterOpenOwned.OwnedCount(r.id); } catch { }
                w.BeginObj().P("id", r.id).P("owned", owned).P("slots", r.slots != null ? r.slots.Length : 0).EndObj();
            }
            w.EndArr();

            w.K("inventory_manager_raw").BeginObj();
            int rawCount = 0; try { var rawInv = InventoryManager.RawInventory; rawCount = rawInv != null ? rawInv.Count : 0; } catch { }
            w.P("raw_inventory_count", rawCount).P("finished_unpack", SafeBool(() => InventoryManager.FinishedUnpack)).P("pending_expiry_count", SafeInt(() => InventoryManager.PendingExpiryCount));
            int vc = -1; try { var v = InventoryManager.VirtualCurrencies; vc = v != null ? v.Count : 0; } catch { }
            w.P("virtual_currencies_count", vc).EndObj();
        }

        static int SafeInt(Func<int> f) { try { return f(); } catch { return -1; } }

        // ============================================================ D. 计数（购买回执 / 拒绝 / 开包统计；全部公开只读 getter）
        static void WriteCounters(Jw w)
        {
            w.K("shop_actions").BeginObj();
            w.P("purchase_failed_calls", ShopTabPage.PurchaseFailedCalls).P("last_purchase_fail_result", ShopTabPage.LastPurchaseFailResult)
             .P("last_purchase_fail_page", ShopTabPage.LastPurchaseFailPage).P("last_purchase_fail_index", ShopTabPage.LastPurchaseFailIndex);
            w.P("sold_out_refusals", ShopTabPage.SoldOutRefusals).P("last_sold_out_page", ShopTabPage.LastSoldOutPage).P("last_sold_out_index", ShopTabPage.LastSoldOutIndex);
            w.P("owned_refusals", ShopTabPage.OwnedRefusals).P("last_owned_page", ShopTabPage.LastOwnedPage).P("last_owned_index", ShopTabPage.LastOwnedIndex);
            w.P("afford_refusals", ShopTabPage.AffordRefusals).P("last_afford_page", ShopTabPage.LastAffordPage).P("last_afford_index", ShopTabPage.LastAffordIndex);
            w.P("owned_opens", ShopTabPage.OwnedOpens).P("last_owned_open_page", ShopTabPage.LastOwnedOpenPage).P("last_owned_open_index", ShopTabPage.LastOwnedOpenIndex);
            w.P("price_refusals", ShopTabPage.PriceRefusals).P("last_price_refused_page", ShopTabPage.LastPriceRefusedPage).P("last_price_refused_index", ShopTabPage.LastPriceRefusedIndex);
            w.P("trade_refusals", ShopTabPage.TradeRefusals).P("last_trade_refused_page", ShopTabPage.LastTradeRefusedPage).P("last_trade_refused_index", ShopTabPage.LastTradeRefusedIndex);
            w.P("real_container_opens", ShopTabPage.RealContainerOpens).P("real_open_refusals", ShopTabPage.RealOpenRefusals);
            w.P("offer_missing_art_warnings", ShopTabPage.OfferMissingArtWarnings).P("gold_info_requests", ShopTabPage.GoldInfoRequests)
             .P("last_gold_info_page", ShopTabPage.LastGoldInfoPage).P("last_gold_info_index", ShopTabPage.LastGoldInfoIndex);
            bool waitingPresent = false; try { waitingPresent = ShopTabPage.LastWaitingPopup != null; } catch { }
            w.P("last_waiting_popup_present", waitingPresent).P("last_waiting_popup_had_no_button", ShopTabPage.LastWaitingPopupHadNoButton);
            w.EndObj();
            w.K("booster_open_owned").BeginObj();
            w.P("unmapped_note_count", BoosterOpenOwned.UnmappedNoteCount).P("rollback_save_fail_count", BoosterOpenOwned.RollbackSaveFailCount).EndObj();
            w.P("note", "计数为进程级单调累计；对拍用 marker 前后差值，不把绝对值当基线。");
        }

        // ============================================================ E. 界面只读状态（Interactable/灰/文本/位置/滚动等；general probe 不读这些自定义字段）
        static Transform N(Transform root, string path)
        {
            if (root == null || string.IsNullOrEmpty(path)) return null;
            try { return root.Find(path); } catch { return null; }
        }
        static Label Lbl(Transform root, string path)
        {
            var t = N(root, path); if (t == null) return null;
            try { return t.GetComponent<Label>(); } catch { return null; }
        }
        static string LabelTextAt(Transform root, string path)
        {
            var l = Lbl(root, path); if (l == null) return null;
            try { return l.Text; } catch { return null; }
        }
        static bool NodeActive(Transform root, string path)
        {
            var t = N(root, path); return t != null && t.gameObject != null && t.gameObject.activeInHierarchy;
        }
        static WindowButton Btn(Transform root, string path)
        {
            var t = N(root, path); if (t == null) return null;
            try { return t.GetComponent<WindowButton>(); } catch { return null; }
        }

        static void PutButton(Jw w, string key, WindowButton b)
        {
            w.K(key).BeginObj();
            if (b == null) { w.P("present", false).EndObj(); return; }
            bool inter = true, soft = false, gray = false, hov = false, press = false;
            try { inter = b.Interactable; soft = b.SoftDisabled; gray = b.GrayedForTest; hov = b.Hovered; press = b.Pressed; } catch { }
            w.P("present", true).P("interactable", inter).P("soft_disabled", soft).P("grayed", gray).P("hovered", hov).P("pressed", press).EndObj();
        }

        static ShopWindow FindShopLive()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                {
                    var l = wm.openWindows;
                    for (int i = l.Count - 1; i >= 0; i--) { var x = l[i] as ShopWindow; if (x != null && x.gameObject != null && x.gameObject.activeInHierarchy) return x; }
                    for (int i = l.Count - 1; i >= 0; i--) { var x = l[i] as ShopWindow; if (x != null && x.gameObject != null) return x; }
                }
            }
            catch { }
            try
            {
                var arr = UnityEngine.Object.FindObjectsByType<ShopWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (arr != null) for (int i = arr.Length - 1; i >= 0; i--) { var x = arr[i]; if (x != null && x.gameObject != null && x.gameObject.activeInHierarchy) return x; }
            }
            catch { }
            return null;
        }

        static BoosterInfoPopup FindInfoLive()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                {
                    var l = wm.openWindows;
                    for (int i = l.Count - 1; i >= 0; i--) { var x = l[i] as BoosterInfoPopup; if (x != null && x.gameObject != null && x.gameObject.activeInHierarchy) return x; }
                    for (int i = l.Count - 1; i >= 0; i--) { var x = l[i] as BoosterInfoPopup; if (x != null && x.gameObject != null) return x; }
                }
            }
            catch { }
            try { var last = BoosterInfoPopup.LastOpened; if (last != null) return last; } catch { }
            return null;
        }

        static BoosterPackOpenWindow FindOpenLive()
        {
            try
            {
                var wm = WindowsManager.Instance;
                if (wm != null && wm.openWindows != null)
                {
                    var l = wm.openWindows;
                    for (int i = l.Count - 1; i >= 0; i--) { var x = l[i] as BoosterPackOpenWindow; if (x != null && x.gameObject != null && x.gameObject.activeInHierarchy) return x; }
                    for (int i = l.Count - 1; i >= 0; i--) { var x = l[i] as BoosterPackOpenWindow; if (x != null && x.gameObject != null) return x; }
                }
            }
            catch { }
            try { var last = BoosterPackOpenWindow.LastOpened; if (last != null) return last; } catch { }
            return null;
        }

        static void WriteUiWindows(Jw w)
        {
            WindowsManager wm = null; try { wm = WindowsManager.Instance; } catch { }
            w.P("manager_present", wm != null);
            if (wm == null) return;
            w.K("open_windows").BeginArr();
            try
            {
                var l = wm.openWindows;
                if (l != null) for (int i = 0; i < l.Count; i++)
                {
                    var win = l[i]; if (win == null || win.gameObject == null) continue;
                    w.BeginObj().P("name", win.gameObject.name).P("class", win.GetType().Name).P("state", SafeToString(() => win.CurrentState.ToString()))
                     .P("active_self", SafeBool(() => win.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => win.gameObject.activeInHierarchy)).P("is_open", SafeBool(() => win.IsOpen())).EndObj();
                }
            }
            catch (Exception e) { w.K("enumeration_error").Str(e.GetType().Name + ": " + e.Message); }
            w.EndArr();
            string cur = null, pop = null, baseName = null;
            try { if (wm.currentWindow != null && wm.currentWindow.gameObject != null) cur = wm.currentWindow.gameObject.name; } catch { }
            try { if (wm.popUpWindow != null && wm.popUpWindow.gameObject != null) pop = wm.popUpWindow.gameObject.name; } catch { }
            try { if (wm.BaseMenu != null && wm.BaseMenu.gameObject != null) baseName = wm.BaseMenu.gameObject.name; } catch { }
            w.P("current_window", cur).P("popup_window", pop).P("base_menu", baseName);
        }

        static void WriteShopUi(Jw w)
        {
            var shop = FindShopLive();
            w.P("found", shop != null);
            if (shop == null || shop.gameObject == null) return;
            w.P("active_self", SafeBool(() => shop.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => shop.gameObject.activeInHierarchy))
             .P("class", shop.GetType().Name).P("current_tab", SafeToString(() => shop.CurrentTab.ToString())).P("tabs_initialized", SafeBool(() => shop.TabsInitializedForTest));
            var tb = shop.tabButtons;
            w.K("tab_buttons").BeginObj();
            if (tb != null)
            {
                w.P("present", true).P("current_type", SafeToString(() => tb.CurrentType.ToString())).P("current_visual_index", SafeInt(() => tb.CurrentVisualIndex))
                 .P("options_count", tb.options != null ? tb.options.Count : 0).P("master_prefab_present", tb.tabButtonPrefab != null).P("master_prefab_active_self", tb.tabButtonPrefab != null && SafeBool(() => tb.tabButtonPrefab.activeSelf)).EndObj();
            }
            else { w.P("present", false).EndObj(); }

            w.K("tabs").BeginArr();
            if (shop.tabs != null) for (int i = 0; i < shop.tabs.Count; i++)
            {
                var t = shop.tabs[i];
                w.BeginObj().P("index", i).P("present", t != null).P("class", t != null ? t.GetType().Name : null);
                if (t != null && t.gameObject != null)
                {
                    w.P("go_name", t.gameObject.name).P("active_self", SafeBool(() => t.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => t.gameObject.activeInHierarchy));
                    var sp = t as ShopTabPage; if (sp != null) w.P("tab_type", SafeToString(() => sp.Type.ToString()));
                }
                w.EndObj();
            }
            w.EndArr();

            w.K("pages").BeginArr();
            if (shop.tabs != null) for (int p = 0; p < shop.tabs.Count; p++)
            {
                ShopTabPage pg = null; try { pg = shop.PageOf(p); } catch { }
                if (pg == null) continue;
                w.BeginObj();
                w.P("index", p).P("go_name", pg.gameObject != null ? pg.gameObject.name : null).P("active_self", SafeBool(() => pg.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => pg.gameObject.activeInHierarchy));
                w.P("tab_type", SafeToString(() => pg.Type.ToString())).P("is_flexible_page", SafeBool(() => pg.IsFlexiblePage)).P("is_real_offer_page", SafeBool(() => pg.IsRealOfferPage)).P("is_real_gold_page", SafeBool(() => pg.IsRealGoldPage));
                w.P("offer_cells", SafeInt(() => pg.OfferCells)).P("gold_cells", SafeInt(() => pg.GoldCells)).P("drawer_cells", SafeInt(() => pg.DrawerCells)).P("fallback_cells", SafeInt(() => pg.FallbackCells))
                 .P("no_art_offers_count", pg.NoArtOffers != null ? pg.NoArtOffers.Count : 0).P("vip_status_shown", SafeBool(() => pg.VipStatusShown)).P("vip_block_shown", SafeBool(() => pg.VipBlockShown))
                 .P("last_auto_opened_offer", SafeInt(() => pg.LastAutoOpenedOffer));

                w.K("scroll").BeginObj();
                MenuScroll sc = null; try { sc = pg.GridScroll; } catch { }
                if (sc != null) w.P("present", true).P("offset", sc.Offset).P("min_offset", sc.MinOffset).P("max_offset", sc.MaxOffset).P("view_size", sc.ViewSize).P("vertical", sc.Vertical).P("velocity", sc.Velocity).P("dragging", sc.Dragging).P("elastic", sc.Elastic).P("locked", sc.Locked).P("focus_animating", SafeBool(() => sc.FocusAnimating));
                else w.P("present", false);
                w.EndObj();

                w.K("cells").BeginArr();
                Transform content = null; try { content = pg.transform.Find("Packs Scroll View/Viewport/Content"); } catch { }
                if (content != null) for (int c = 0; c < content.childCount; c++)
                {
                    Transform cell = null; try { cell = content.GetChild(c); } catch { }
                    if (cell == null) continue;
                    string nm = cell.name ?? "";
                    if (nm.StartsWith("BoosterOfferContainer_", StringComparison.Ordinal))
                    {
                        w.BeginObj();
                        w.P("index", ParseSuffix(nm)).P("kind", "packs").P("node_name", nm).P("active_self", SafeBool(() => cell.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => cell.gameObject.activeInHierarchy));
                        w.P("name_text", LabelTextAt(cell, "name-bg/name")).P("type_text", LabelTextAt(cell, "name-bg/type"));
                        w.P("price_text", LabelTextAt(cell, "name-bg/Price Display Button/Generic UI Button/Price Display/text")).P("ready_text", LabelTextAt(cell, "name-bg/Available Counter"));
                        w.P("icon_present", NodeActive(cell, "name-bg/Price Display Button/Generic UI Button/Price Display/icon")).P("bg_present", N(cell, "background") != null).P("fg_present", N(cell, "foreground") != null);
                        var bgq = N(cell, "name-bg/Price Display Button/Generic UI Button"); ImageQuad iq = bgq != null ? bgq.GetComponent<ImageQuad>() : null;
                        float? grey = null, ta = null; if (iq != null) { try { grey = iq.Grey; } catch { } try { ta = iq.Tint.a; } catch { } }
                        w.PF("price_btn_grey", grey).PF("price_btn_tint_alpha", ta);
                        PutButton(w, "price_button", Btn(cell, "name-bg/Price Display Button/Hit"));
                        PutButton(w, "whole_button", Btn(cell, "raycast target"));
                        w.EndObj();
                    }
                    else if (nm.StartsWith("InAppShopContainer_", StringComparison.Ordinal))
                    {
                        w.BeginObj();
                        w.P("index", ParseSuffix(nm)).P("kind", "gold").P("node_name", nm).P("active_self", SafeBool(() => cell.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => cell.gameObject.activeInHierarchy));
                        w.P("title_text", LabelTextAt(cell, "name-bg/name")).P("subtitle_text", LabelTextAt(cell, "name-bg/subtitle")).P("price_text", LabelTextAt(cell, "name-bg/Price Display Button/Generic UI Button/Price Display/text"));
                        w.P("icon_present", false).P("bg_present", N(cell, "background") != null).P("fg_present", N(cell, "foreground") != null);
                        var bgq = N(cell, "name-bg/Price Display Button/Generic UI Button"); ImageQuad iq = bgq != null ? bgq.GetComponent<ImageQuad>() : null;
                        float? grey = null, ta = null; if (iq != null) { try { grey = iq.Grey; } catch { } try { ta = iq.Tint.a; } catch { } }
                        w.PF("price_btn_grey", grey).PF("price_btn_tint_alpha", ta);
                        PutButton(w, "price_button", Btn(cell, "name-bg/Price Display Button/Hit"));
                        PutButton(w, "whole_button", Btn(cell, "raycast target"));
                        w.EndObj();
                    }
                    else if (nm.StartsWith("CatalogItemShopContainer_", StringComparison.Ordinal))
                    {
                        w.BeginObj();
                        w.P("index", ParseSuffix(nm)).P("kind", "catalog_sample").P("node_name", nm).P("active_self", SafeBool(() => cell.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => cell.gameObject.activeInHierarchy));
                        w.P("name_text", LabelTextAt(cell, "Name")).P("type_text", LabelTextAt(cell, "Type")).P("count_text", LabelTextAt(cell, "Text (TMP)")).P("ready_text", LabelTextAt(cell, "Available Counter"));
                        w.P("price_text", LabelTextAt(cell, "Button Text")).P("icon_present", NodeActive(cell, "Price Icon")).P("bg_present", N(cell, "background") != null).P("art_present", N(cell, "Art") != null).P("art_placeholder_present", N(cell, "ArtPlaceholder") != null);
                        var bgq = N(cell, "Generic UI Button"); ImageQuad iq = bgq != null ? bgq.GetComponent<ImageQuad>() : null;
                        float? grey = null, ta = null; if (iq != null) { try { grey = iq.Grey; } catch { } try { ta = iq.Tint.a; } catch { } }
                        w.PF("price_btn_grey", grey).PF("price_btn_tint_alpha", ta);
                        PutButton(w, "price_button", Btn(cell, "Hit"));
                        PutButton(w, "whole_button", null);
                        w.EndObj();
                    }
                }
                w.EndArr();
                w.EndObj(); // page
            }
            w.EndArr(); // pages
        }

        static int ParseSuffix(string name)
        {
            if (string.IsNullOrEmpty(name)) return -1;
            int us = name.LastIndexOf('_');
            if (us < 0 || us + 1 >= name.Length) return -1;
            int v;
            return int.TryParse(name.Substring(us + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : -1;
        }

        static void WriteHudUi(Jw w)
        {
            TopBar.Parts parts = null; try { parts = TopBar.LastBuilt; if (parts != null && parts.Root == null) parts = null; } catch { parts = null; }
            w.P("built", parts != null).P("energy_in_resources_bar", MainMenuRuntime.EnergyInResourcesBar);
            if (parts == null) return;
            w.P("root_name", parts.Root.name).P("root_active_in_hierarchy", SafeBool(() => parts.Root.gameObject.activeInHierarchy));
            Transform rb = null; try { rb = parts.Root.Find("Resources Bar"); } catch { }
            w.P("resources_bar_present", rb != null).P("resources_bar_active_self", rb != null && SafeBool(() => rb.gameObject.activeSelf));
            w.K("counters").BeginArr();
            if (parts.Counters != null) for (int i = 0; i < parts.Counters.Count; i++)
            {
                var c = parts.Counters[i]; if (c == null) continue;
                w.BeginObj();
                w.P("order", i).P("currency", c.Spec != null ? c.Spec.Currency : -1).P("currency_name", c.Spec != null ? CurrencyName(c.Spec.Currency) : null)
                 .P("icon", c.Spec != null ? c.Spec.Icon : null).P("wallet_key", c.Spec != null ? c.Spec.WalletKey : null);
                w.P("shown", c.Shown).P("value", c.Value).P("target", c.Target).P("from", c.From).P("t", c.T).P("animating", c.Animating);
                if (c.Label != null) { w.P("label_text", SafeToString(() => c.Label.Text)).P("label_active_in_hierarchy", SafeBool(() => c.Label.gameObject.activeInHierarchy)).P("label_active_self", SafeBool(() => c.Label.gameObject.activeSelf)); }
                else { w.K("label_text").Null(); w.K("label_active_in_hierarchy").Null(); w.K("label_active_self").Null(); }
                w.EndObj();
            }
            w.EndArr();
        }

        static FieldInfo InfoLoadingField()
        {
            try { return typeof(BoosterInfoPopup).GetField("_loading", BindingFlags.Instance | BindingFlags.NonPublic); } catch { return null; }
        }

        static void WriteInfoUi(Jw w)
        {
            var info = FindInfoLive();
            w.P("alive", info != null);
            if (info == null || info.gameObject == null) return;
            w.P("active_self", SafeBool(() => info.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => info.gameObject.activeInHierarchy)).P("is_open", SafeBool(() => info.IsOpen()));
            w.P("page", SafeInt(() => info.Page)).P("index", SafeInt(() => info.Index));
            w.P("shown_title", SafeToString(() => info.ShownTitle)).P("shown_category", SafeToString(() => info.ShownCategory)).P("shown_price", SafeToString(() => info.ShownPrice)).P("shown_counter", SafeToString(() => info.ShownCounter));
            w.P("slider_fill_w", SafeFloat(() => info.SliderFillW)).P("buy_calls", SafeInt(() => info.BuyCallsForTest)).P("missing_art_count", info.MissingArt != null ? info.MissingArt.Count : 0).P("tip_hovers", BoosterInfoPopup.TipHovers);
            bool? loading = null; try { var f = InfoLoadingField(); if (f != null) { var v = f.GetValue(info); if (v is bool) loading = (bool)v; } } catch { }
            w.PB("loading_private", loading);
            WindowButton bb = null; try { bb = info.BuyButtonForTest; } catch { }
            PutButton(w, "buy_button", bb);
            w.P("host_present", info.Host != null);
        }

        static float SafeFloat(Func<float> f) { try { return f(); } catch { return float.NaN; } }

        static string CardStateName(int st)
        {
            switch (st)
            {
                case 0: return "None"; case 1: return "Back"; case 2: return "Ready"; case 3: return "Opening"; case 4: return "Shaking"; case 5: return "Open"; default: return "Unknown";
            }
        }

        static void WriteOpenUi(Jw w)
        {
            var op = FindOpenLive();
            w.P("alive", op != null);
            if (op == null || op.gameObject == null) return;
            w.P("active_self", SafeBool(() => op.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => op.gameObject.activeInHierarchy)).P("is_open", SafeBool(() => op.IsOpen()));
            w.P("page", SafeInt(() => op.Page)).P("index", SafeInt(() => op.Index)).P("army", SafeToString(() => op.Army));
            w.P("opened_from_real_container", SafeBool(() => op.OpenedFromRealContainer)).P("opened_container_id", SafeToString(() => op.OpenedContainerId)).P("opened_seed", SafeInt(() => op.OpenedSeed)).P("open_failure_reason", SafeToString(() => op.OpenFailureReason));
            w.P("cards_left", SafeInt(() => op.CardsLeft)).P("time_alive", SafeFloat(() => op.TimeAlive)).P("helper_hidden", SafeBool(() => op.HelperHidden)).P("window_open_done", SafeBool(() => op.WindowOpenDone));
            w.P("protection_delay", SafeFloat(() => op.ProtectionDelay)).P("quick_opens", SafeInt(() => op.QuickOpens)).P("open_anim_starts", SafeInt(() => op.OpenAnimStarts))
             .P("open_timeline_requested", SafeBool(() => op.OpenTimelineRequested)).P("open_t", SafeFloat(() => op.OpenT)).P("played_fx_count", op.PlayedFx != null ? op.PlayedFx.Count : 0).P("missing_art_count", op.MissingArt != null ? op.MissingArt.Count : 0);
            w.P("visual_item_present", op.VisualItem != null).P("visual_item_prefab", SafeToString(() => op.VisualItemPrefab));

            w.K("background").BeginObj();
            if (op.BgQuad != null) { w.P("present", true); try { w.Tint(op.BgQuad.Tint); } catch { w.K("tint").Null(); } }
            else w.P("present", false).K("tint").Null();
            w.EndObj();

            w.K("discover").BeginObj();
            var dn = op.DiscoverNode;
            w.P("present", dn != null);
            if (dn != null) w.P("active_self", SafeBool(() => dn.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => dn.gameObject.activeInHierarchy)).P("label_text", LabelTextAt(dn, "Text"));
            w.EndObj();
            w.K("close").BeginObj();
            var cn = op.CloseNode;
            w.P("present", cn != null);
            if (cn != null) w.P("active_self", SafeBool(() => cn.gameObject.activeSelf)).P("active_in_hierarchy", SafeBool(() => cn.gameObject.activeInHierarchy)).P("label_text", LabelTextAt(cn, "Text")).P("collider_present", N(cn, "Collider") != null);
            w.EndObj();
            WindowButton cs = null; try { cs = op.CloseSurfaceHit; } catch { }
            PutButton(w, "close_surface_button", cs);

            w.K("cards").BeginArr();
            int n = op.Cards != null ? op.Cards.Length : 0;
            for (int i = 0; i < n; i++)
            {
                var c = op.Cards[i];
                w.BeginObj().P("slot", i).P("card_present", c != null);
                if (c != null)
                {
                    w.P("id", SafeToString(() => c.Id)).P("name", SafeToString(() => c.Name)).P("rarity", SafeToString(() => c.Rarity)).P("rarity_int", SafeInt(() => BoosterPackOpenWindow.RarityInt(c)))
                     .P("type", SafeToString(() => c.Type)).P("faction", SafeToString(() => c.Faction));
                }
                w.EndObj();
            }
            w.EndArr();

            w.K("slots").BeginArr();
            for (int i = 0; i < 5; i++)
            {
                w.BeginObj().P("slot", i);
                int st = (op.CardStates != null && i < op.CardStates.Length) ? op.CardStates[i] : -1;
                w.P("state", st).P("state_name", CardStateName(st)).P("opened", op.Opened != null && i < op.Opened.Length && op.Opened[i]);
                Transform sn = (op.SlotNodes != null && i < op.SlotNodes.Length) ? op.SlotNodes[i] : null;
                Transform cnt = (op.ContentNodes != null && i < op.ContentNodes.Length) ? op.ContentNodes[i] : null;
                w.P("slot_node_present", sn != null).P("content_node_present", cnt != null);
                if (sn != null)
                {
                    Vector3 ls = Vector3.one, lp = Vector3.zero; try { ls = sn.localScale; lp = sn.localPosition; } catch { }
                    w.K("local_scale").BeginArr().Num(ls.x).Num(ls.y).Num(ls.z).EndArr();
                    w.K("local_position").BeginArr().Num(lp.x).Num(lp.y).Num(lp.z).EndArr();
                }
                else { w.K("local_scale").Null(); w.K("local_position").Null(); }
                if (cnt != null)
                {
                    w.P("back_container_active", NodeActive(cnt, "Cardback Container")).P("back_cardback_active", NodeActive(cnt, "Cardback Container/Cardback")).P("back_sdf_active", NodeActive(cnt, "Cardback Container/Cardback Shadow SDF"));
                    w.P("face_active", NodeActive(cnt, "2DCard")).P("up_badge_active", NodeActive(cnt, "Card Ready for level up")).P("new_badge_active", NodeActive(cnt, "New Card Badge")).P("ban_icon_active", NodeActive(cnt, "Ban Icon"));
                }
                WindowButton hit = (op.SlotHits != null && i < op.SlotHits.Length) ? op.SlotHits[i] : null;
                PutButton(w, "hit_button", hit);
                w.EndObj();
            }
            w.EndArr();
        }
    }
}
