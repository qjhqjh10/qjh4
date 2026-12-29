// WfReplicaAgent.cs — 会话461（2026-12-28）：D4 复刻 Player 的原生只读探针/监测桥 + CLI 后端。
//   用户要求：把原版游戏里的探针与检测工具也加进复刻游戏，并 CLI 化方便操作。
//   设计：Player 启动即监听 127.0.0.1:8770（WF_D4_AGENT=0 可关；WF_D4_AGENT_PORT 可改；编辑器不启用）。
//   HTTP/JSON POST {"op":"...","args":{...}}。只读；唯一写盘是显式 booster.rec.start 的 JSONL 录制。
//   配套 CLI：Unity/工具/wf_d4_agent.py。
//   会话462 第二阶段（向后兼容，只追加键不删旧键）：ui.tree 节点新增 screenRect / interactable(+interactableInfo) /
//   raycastTarget / raycastSource / hittable / font / alpha；gr 增 enabled/alpha/raycastTarget/matBase/shader/queue/kw；
//   cr 增 effectiveAlpha；cg 增 enabled/interactable/blocksRaycasts/ignoreParentGroups；mr/mat 增 matBase/baseName。
//   全部只读自源码确认的公开成员；读不到的键不发（不伪造）。配套对拍：Unity/工具/wf_pair_diff.py。
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardPresentation
{
    public class WfReplicaAgent : MonoBehaviour
    {
        public const int DefaultPort = 8770;
        const string EnvSwitch = "WF_D4_AGENT";
        const string EnvPort = "WF_D4_AGENT_PORT";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static WfReplicaAgent _inst;
        TcpListener _srv;
        Thread _accept;
        volatile int _port;
        volatile bool _on;
        long _seq;
        float _t0;
        // ── 会话469（463-OBS-1 · 仅诊断桥）：受控重启时旧进程仍占端口 ⇒ 新进程首次 bind 失败后在后台线程有限重试。
        //    不改 AccountRestart 握手；不阻塞主线程；成功即止；日志只在首次失败 / 重试成功 / 最终放弃各一行（不刷屏）。
        //    🔴 r2 真 Player 实测（P_acct1_c.log）：旧父进程 Application.Quit 后 Unity 真正退出/释放端口 > 12 s（14 s 时旧父已退、新子进程还在），
        //       12 s 窗口太短 ⇒ 加长到 60 s（500 ms × 120 次）；另在 OnApplicationQuit 提前 Stop 监听 socket（仅诊断桥），双保险。
        //    🔴 r3 真 Player 实测（P_acct2_a.log）：窗口加到 60 s 后子进程仍 `gave up after 120 retries / 60579ms`，旧父 pid312 已退但 netstat 仍
        //       `127.0.0.1:8770 LISTENING PID 312`（+CLOSE_WAIT/ESTABLISHED 归 312）—— **Windows Winsock 句柄默认可继承**：父还在监听时
        //       Process.Start 起的子进程继承了父的监听/已接受 socket 句柄，父退出后"幽灵句柄"仍绑住端口，子进程自己永远 bind 冲突。
        //       ⇒ 治本：`AccountRestart.TryRelaunch` 在真正 `Process.Start` **之前**调 `WfReplicaAgent.StopForHandoff()`：先 Stop 监听、停 AcceptLoop、
        //       关闭全部已接受连接并 `_srv=null`，子进程就无从继承这些句柄；60 s 后台重试仍保留作兜底。
        public const int BindRetryIntervalMs = 500;     // 重试间隔 500 ms（250–500 ms 档）
        public const int BindRetryWindowMs = 60000;     // 最迟约 60 s 放弃：覆盖 Unity 慢退出（实测 >14 s）+ 受控重启观察窗，留足余量
        public const int BindRetryAttempts = BindRetryWindowMs / BindRetryIntervalMs;   // 120 次
        readonly object _srvGate = new object();
        volatile bool _destroyed;
        /// <summary>已接受、仍在处理/等待处理的客户端连接（受 TcpClient 默认可继承句柄影响，handoff 前必须一并 Close；见 StopForHandoff）。</summary>
        readonly ConcurrentDictionary<TcpClient, byte> _clients = new ConcurrentDictionary<TcpClient, byte>();
        sealed class Job { public string Op; public Dictionary<string, object> Args; public string Reply; public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false); }
        readonly ConcurrentQueue<Job> _q = new ConcurrentQueue<Job>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Application.isEditor) return;
            string sw = Environment.GetEnvironmentVariable(EnvSwitch);
            if (sw == "0" || string.Equals(sw, "off", StringComparison.OrdinalIgnoreCase)) return;
            if (_inst != null) return;
            var go = new GameObject("~WfD4Agent");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<WfReplicaAgent>();
        }

        void Awake()
        {
            _inst = this;
            _t0 = Time.realtimeSinceStartup;
            int port = DefaultPort;
            try { string ps = Environment.GetEnvironmentVariable(EnvPort); if (!string.IsNullOrEmpty(ps)) port = int.Parse(ps.Trim(), Inv); } catch { }
            string firstErr;
            if (TryListen(port, out firstErr))
            {
                Debug.Log("[WfD4Agent] listening http://127.0.0.1:" + port + "/ ops=ping,ui.tree,booster.roots,booster.snap,booster.rec.start/stop/status,quit");
                return;
            }
            // 会话469：首次失败不再放弃 —— 后台线程每 BindRetryIntervalMs 重试，至多 BindRetryAttempts 次（~BindRetryWindowMs）。
            Debug.LogWarning("[WfD4Agent] bind failed port=" + port + " " + (firstErr ?? "unknown") + " ⇒ 后台每 " + BindRetryIntervalMs + "ms 重试，至多 " + BindRetryAttempts + " 次 / ~" + BindRetryWindowMs + "ms（旧进程受控重启退出释放端口后即可接管；不阻塞主线程）");
            var retry = new Thread(delegate() { BindRetryLoop(port, firstErr); }) { IsBackground = true, Name = "wf-d4-agent-bind-retry" };
            retry.Start();
        }

        /// <summary>会话469：尝试在 127.0.0.1:port 起监听并起 AcceptLoop 线程。成功 ⇒ _srv/_port/_on 已发布并返回 true；失败 ⇒ err 非空、不发布半成品状态。
        /// 与 <see cref="OnDestroy"/> 共用 _srvGate：OnDestroy 先置 _destroyed ⇒ 迟到的 bind 成功会被立刻 Stop、不再起线程。</summary>
        bool TryListen(int port, out string err)
        {
            err = null;
            TcpListener srv = null;
            try
            {
                srv = new TcpListener(IPAddress.Loopback, port);
                srv.Start();
            }
            catch (Exception e)
            {
                err = e.GetType().Name + (e.Message != null ? ": " + e.Message : "");
                try { if (srv != null) srv.Stop(); } catch { }
                return false;
            }
            Thread accept;
            lock (_srvGate)
            {
                if (_destroyed) { try { srv.Stop(); } catch { } err = "destroyed"; return false; }
                _srv = srv; _port = port; _on = true;
                accept = new Thread(AcceptLoop) { IsBackground = true, Name = "wf-d4-agent" };
                _accept = accept;
            }
            try { accept.Start(); }
            catch (Exception e)
            {
                err = "accept_start " + e.GetType().Name + ": " + e.Message;
                lock (_srvGate) { _on = false; }
                try { srv.Stop(); } catch { }
                return false;
            }
            return true;
        }

        /// <summary>会话469：后台重试绑定（只诊断桥用；主线程不等待）。每 <see cref="BindRetryIntervalMs"/> ms 试一次、至多 <see cref="BindRetryAttempts"/> 次；
        /// 成功 ⇒ 一行带 retry #n / 耗时的 listening 日志并止；全部失败 ⇒ 只在最后一行 warning。OnDestroy ⇒ 最多 50 ms 内退出。
        /// 不碰 WF_D4_AGENT=0 / WF_D4_AGENT_PORT 解析与所有 op 契约（监听成功后仍是同一个 AcceptLoop / HandleClient / Dispatch）。</summary>
        void BindRetryLoop(int port, string firstErr)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            string lastErr = firstErr;
            for (int attempt = 1; attempt <= BindRetryAttempts; attempt++)
            {
                int slept = 0;
                while (slept < BindRetryIntervalMs)
                {
                    if (_destroyed) return;
                    int slice = Math.Min(50, BindRetryIntervalMs - slept);
                    Thread.Sleep(slice);
                    slept += slice;
                }
                if (_destroyed) return;
                string err;
                if (TryListen(port, out err))
                {
                    Debug.Log("[WfD4Agent] listening http://127.0.0.1:" + port + "/ ops=ping,ui.tree,booster.roots,booster.snap,booster.rec.start/stop/status,quit"
                            + "（port bind retry #" + attempt + " 成功，耗时 " + sw.ElapsedMilliseconds + "ms；首次失败 " + (firstErr ?? "unknown") + "）");
                    return;
                }
                if (_destroyed) return;
                if (!string.IsNullOrEmpty(err)) lastErr = err;
            }
            Debug.LogWarning("[WfD4Agent] bind failed port=" + port + " gave up after " + BindRetryAttempts + " retries / " + sw.ElapsedMilliseconds + "ms last=" + (lastErr ?? "unknown") + "（仅诊断桥未启用；游戏/存档不受影响）");
        }

        /// <summary>会话469 r3（仅诊断桥 · 受控重启交接）：由 <see cref="AccountRestart.TryRelaunch"/> 在**真正 `Process.Start` 之前**调用（旧父进程仍活着时）。
        /// Windows 上 Winsock socket 句柄默认可继承：父还开着 8770 监听/已接受连接时拉起子进程 ⇒ 子进程继承这些句柄，父退出后端口仍被占（netstat 显示
        /// LISTENING 属已退出的父 PID），子进程自己永远 bind 不上。这里在 spawn 前把本进程 Agent 的监听 socket Stop、`_srv=null`、停 AcceptLoop（有界 join）、
        /// 关闭全部已接受连接、置 `_destroyed` 让后台重试线程退出 ⇒ 子进程无从继承。幂等；不碰 AccountRestart 流程/游戏/存档/其它 socket。
        /// 返回 false = 本进程没有 Agent 实例（WF_D4_AGENT=0 / Editor / 尚未启动）；调用后旧进程不再服务 Agent（随后即 Application.Quit）。</summary>
        public static bool StopForHandoff()
        {
            WfReplicaAgent inst = _inst;
            if (inst == null) return false;
            try { return inst.StopListening(true); } catch { return false; }
        }

        /// <summary>会话469 r2/r3（仅诊断桥）：停监听。`handoffLog=true` 只在受控重启交接时打一行证据日志。幂等。</summary>
        void OnApplicationQuit() { StopListening(false); }

        bool StopListening(bool handoffLog)
        {
            TcpListener srv; Thread accept; int port; bool hadSrv; bool alreadyStopped;
            lock (_srvGate)
            {
                alreadyStopped = _destroyed && _srv == null && _accept == null;
                _destroyed = true; _on = false;
                srv = _srv; _srv = null;            // 只关闭本 Agent 的监听；清引用防后续误用
                accept = _accept; _accept = null;
                port = _port; hadSrv = srv != null;
            }
            try { if (srv != null) srv.Stop(); } catch { }     // 关监听 socket（内核句柄引用计数 -1；无其它进程/子进程继承时端口即刻释放）
            // 等 AcceptLoop 真正退出（_on=false + srv.Stop 后应立刻 break；有界 500 ms，绝不长阻塞主线程），再扫一遍已接受连接，关掉竞态窗口里刚 accept 的。
            if (accept != null && !ReferenceEquals(accept, Thread.CurrentThread))
            {
                try { if (accept.IsAlive) accept.Join(500); } catch { }
            }
            int closed = CloseAcceptedClients();
            if (handoffLog)
                Debug.Log("[WfD4Agent] StopForHandoff：监听 socket 已关闭（port=" + port + " listening=" + (hadSrv ? "closed" : "none") + "，已接受连接关闭 " + closed + " 个，后台重试停止）；旧进程不再服务 Agent，新子进程可直接 bind 8770（无幽灵句柄可继承）");
            return !alreadyStopped;
        }

        /// <summary>关闭并移除全部已接受客户端连接（StopHandoff / OnApplicationQuit / OnDestroy）；HandleClient 收尾也会自行移除。</summary>
        int CloseAcceptedClients()
        {
            int n = 0;
            try
            {
                foreach (var kv in _clients)
                {
                    TcpClient c = kv.Key; byte gone;
                    if (c != null && _clients.TryRemove(c, out gone)) { try { c.Close(); } catch { } n++; }
                }
            }
            catch { }
            return n;
        }

        void OnDestroy()
        {
            if (_inst == this) _inst = null;
            StopRec();
            StopListening(false);
        }

        // ───────────────────────── IPC 线程 ─────────────────────────
        void AcceptLoop()
        {
            while (_on)
            {
                TcpClient c = null;
                try { TcpListener srv = _srv; if (srv == null) break; c = srv.AcceptTcpClient(); } catch { break; }
                _clients[c] = 0;
                if (!_on || _destroyed) { byte gone; if (_clients.TryRemove(c, out gone)) { try { c.Close(); } catch { } } break; }
                try { ThreadPool.QueueUserWorkItem(HandleClient, c); }
                catch { byte gone; if (_clients.TryRemove(c, out gone)) { try { c.Close(); } catch { } } }
            }
        }

        void HandleClient(object state)
        {
            var c = state as TcpClient; if (c == null) return;
            try
            {
                c.ReceiveTimeout = 5000; c.SendTimeout = 8000;
                var ns = c.GetStream();
                var buf = new List<byte>(512); byte[] one = new byte[4096]; int headerEnd = -1, contentLen = 0;
                while (true)
                {
                    int n = ns.Read(one, 0, one.Length); if (n <= 0) break;
                    for (int i = 0; i < n; i++) buf.Add(one[i]);
                    if (buf.Count >= 4)
                    {
                        headerEnd = IndexOf(buf.ToArray(), new byte[] { 13, 10, 13, 10 });
                        if (headerEnd >= 0)
                        {
                            string head = Encoding.ASCII.GetString(buf.ToArray(), 0, headerEnd);
                            foreach (string line in head.Split('\n')) { string l = line.Trim(); if (l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) { int.TryParse(l.Substring(15).Trim(), out contentLen); break; } }
                            break;
                        }
                    }
                    if (buf.Count > (1 << 20)) break;
                }
                if (headerEnd < 0) { c.Close(); return; }
                int bodyStart = headerEnd + 4;
                while (buf.Count - bodyStart < contentLen) { int n = ns.Read(one, 0, one.Length); if (n <= 0) break; for (int i = 0; i < n; i++) buf.Add(one[i]); }
                int have = Math.Max(0, Math.Min(contentLen, buf.Count - bodyStart));
                string body = Encoding.UTF8.GetString(buf.ToArray(), bodyStart, have);
                string reply;
                string op = ""; Dictionary<string, object> args = null;
                try
                {
                    var root = new MiniJson(body).Parse() as Dictionary<string, object>;
                    if (root != null) { object o; if (root.TryGetValue("op", out o)) op = o as string ?? ""; if (root.TryGetValue("args", out o)) args = o as Dictionary<string, object>; }
                }
                catch (Exception e) { reply = "{\"ok\":false,\"error\":\"bad_json:" + Esc(e.Message) + "\"}"; Send(ns, reply); return; }
                if (args == null) args = new Dictionary<string, object>();
                if (op == "ping" || op == "sys.ping") reply = Ping();
                else if (op == "quit" || op == "sys.quit") { reply = "{\"ok\":true,\"bye\":true}"; Send(ns, reply); try { Application.Quit(); } catch { } return; }
                else
                {
                    var j = new Job { Op = (op ?? "").Trim().ToLowerInvariant(), Args = args };
                    _q.Enqueue(j);
                    if (!j.Done.Wait(10000)) reply = "{\"ok\":false,\"error\":\"timeout\"}"; else reply = j.Reply ?? "{\"ok\":false,\"error\":\"no_reply\"}";
                }
                Send(ns, reply);
            }
            catch (Exception e) { try { Send(c.GetStream(), "{\"ok\":false,\"error\":\"io:" + Esc(e.GetType().Name) + "\"}"); } catch { } }
            finally { byte gone; _clients.TryRemove(c, out gone); try { c.Close(); } catch { } }
        }

        static int IndexOf(byte[] b, byte[] pat) { for (int i = 0; i + pat.Length <= b.Length; i++) { bool ok = true; for (int k = 0; k < pat.Length; k++) if (b[i + k] != pat[k]) { ok = false; break; } if (ok) return i; } return -1; }
        static void Send(Stream ns, string s) { byte[] b = Encoding.UTF8.GetBytes(s ?? ""); string head = "HTTP/1.1 200 OK\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: " + b.Length + "\r\nConnection: close\r\n\r\n"; byte[] h = Encoding.ASCII.GetBytes(head); ns.Write(h, 0, h.Length); ns.Write(b, 0, b.Length); ns.Flush(); }

        string Ping()
        {
            float now = Time.realtimeSinceStartup;
            return "{\"ok\":true,\"pid\":" + System.Diagnostics.Process.GetCurrentProcess().Id + ",\"port\":" + _port + ",\"scene\":\"" + Esc(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) + "\",\"fps\":" + N(dtSafe(Time.smoothDeltaTime)) + ",\"frame\":" + Time.frameCount + ",\"uptime\":" + N(now - _t0) + ",\"recording\":" + (RecOn ? "true" : "false") + ",\"samples\":" + _samples + "}";
        }
        static float dtSafe(float dt) { return Mathf.Max(0.0001f, dt); }

        // ───────────────────────── 主线程 ─────────────────────────
        void Update()
        {
            for (int i = 0; i < 8; i++)
            {
                Job j;
                if (!_q.TryDequeue(out j)) break;
                try { j.Reply = Dispatch(j.Op, j.Args); } catch (Exception e) { j.Reply = "{\"ok\":false,\"error\":\"" + Esc(e.GetType().Name + ":" + e.Message) + "\"}"; }
                j.Done.Set();
            }
            RecFrame();
        }

        string Dispatch(string op, Dictionary<string, object> a)
        {
            switch (op)
            {
                case "ui.tree": return UiTree(a);
                case "booster.roots": return Roots(a);
                case "booster.snap": return "{\"ok\":true,\"snap\":" + Snapshot(Str(a, "root", "Booster"), SplitSkip(Str(a, "skip", ""))) + "}";
                case "booster.rec.start": return RecStart(a);
                case "booster.rec.stop": return RecStop();
                case "booster.rec.status": return RecStatus();
                case "env.state": return EnvState();
                case "cam.set": return CamSet(a);
                case "rt.grab": return RtGrab(a);
                case "mat.set": return MatSet(a);
                case "tint.set": return TintSet(a);
            }
            return "{\"ok\":false,\"error\":\"unknown_op:" + Esc(op) + "\"}";
        }

        // ───────────────────────── 小型 JSON ─────────────────────────
        static string N(float v) { if (float.IsNaN(v) || float.IsInfinity(v)) return "null"; return Math.Round((double)v, 4).ToString("0.####", Inv); }
        static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 8);
            foreach (char ch in s)
            {
                switch (ch) { case '"': sb.Append("\\\""); break; case '\\': sb.Append("\\\\"); break; case '\n': sb.Append("\\n"); break; case '\r': sb.Append("\\r"); break; case '\t': sb.Append("\\t"); break; default: if (ch < 32) sb.Append("\\u").Append(((int)ch).ToString("x4")); else sb.Append(ch); break; }
            }
            return sb.ToString();
        }
        static string Q(string s) { return "\"" + Esc(s) + "\""; }
        static string V2(Vector2 v) { return "[" + N(v.x) + "," + N(v.y) + "]"; }
        static string V3(Vector3 v) { return "[" + N(v.x) + "," + N(v.y) + "," + N(v.z) + "]"; }
        static string Col(Color c) { return "\"" + N(c.r) + "," + N(c.g) + "," + N(c.b) + "," + N(c.a) + "\""; }
        static string Str(Dictionary<string, object> a, string k, string d) { object o; return a != null && a.TryGetValue(k, out o) && o is string ? (string)o : d; }
        static float Num(Dictionary<string, object> a, string k, float d) { object o; if (a != null && a.TryGetValue(k, out o)) { if (o is double) return (float)(double)o; if (o is string) { float f; if (float.TryParse((string)o, NumberStyles.Float, Inv, out f)) return f; } } return d; }
        static bool Bool(Dictionary<string, object> a, string k, bool d) { object o; if (a != null && a.TryGetValue(k, out o)) { if (o is bool) return (bool)o; if (o is string) return (string)o == "1" || string.Equals((string)o, "true", StringComparison.OrdinalIgnoreCase); } return d; }
        static string[] SplitSkip(string s) { return string.IsNullOrEmpty(s) ? new string[0] : s.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries); }
        static string FullPath(Transform t) { var parts = new List<string>(); int g = 0; while (t != null && g++ < 96) { parts.Add(t.name); t = t.parent; } parts.Reverse(); return string.Join("/", parts.ToArray()); }
        static string RelPath(Transform t, Transform root) { var parts = new List<string>(); int g = 0; while (t != null && t != root && g++ < 96) { parts.Add(t.name); t = t.parent; } parts.Reverse(); return string.Join("/", parts.ToArray()); }

        sealed class MiniJson
        {
            readonly string s; int i;
            public MiniJson(string x) { s = x ?? ""; }
            public object Parse() { Skip(); return Val(); }
            void Skip() { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
            object Val()
            {
                Skip(); if (i >= s.Length) return null; char c = s[i];
                if (c == '{') { i++; var d = new Dictionary<string, object>(); while (true) { Skip(); if (i < s.Length && s[i] == '}') { i++; break; } string k = (string)Val(); Skip(); if (i < s.Length && s[i] == ':') i++; d[k] = Val(); Skip(); if (i < s.Length && s[i] == ',') { i++; continue; } if (i < s.Length && s[i] == '}') { i++; break; } break; } return d; }
                if (c == '[') { i++; var l = new List<object>(); while (true) { Skip(); if (i < s.Length && s[i] == ']') { i++; break; } l.Add(Val()); Skip(); if (i < s.Length && s[i] == ',') { i++; continue; } if (i < s.Length && s[i] == ']') { i++; break; } break; } return l; }
                if (c == '"') { i++; var sb = new StringBuilder(); while (i < s.Length) { char ch = s[i++]; if (ch == '"') break; if (ch == '\\' && i < s.Length) { char e = s[i++]; switch (e) { case 'n': sb.Append('\n'); break; case 'r': sb.Append('\r'); break; case 't': sb.Append('\t'); break; case 'u': if (i + 4 <= s.Length) { sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; } break; default: sb.Append(e); break; } } else sb.Append(ch); } return sb.ToString(); }
                if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
                if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
                if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
                int st = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E')) i++;
                double dv; return double.TryParse(s.Substring(st, i - st), NumberStyles.Float, Inv, out dv) ? (object)dv : null;
            }
        }

        // ───────────────────────── ui.tree ─────────────────────────
        string UiTree(Dictionary<string, object> a)
        {
            string filter = Str(a, "filter", ""); bool activeOnly = Bool(a, "activeOnly", true); int max = (int)Num(a, "max", 4000); int maxDepth = (int)Num(a, "depth", 0);
            var sb = new StringBuilder(); sb.Append("{\"ok\":true,\"nodes\":["); int n = 0;
            var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++) WalkTree(roots[r].transform, 0, filter, activeOnly, maxDepth, max, sb, ref n);
            sb.Append("],\"count\":").Append(n).Append("}");
            return sb.ToString();
        }

        void WalkTree(Transform t, int depth, string filter, bool activeOnly, int maxDepth, int max, StringBuilder sb, ref int n)
        {
            if (t == null || n >= max) return;
            bool ai = t.gameObject.activeInHierarchy;
            if ((!activeOnly || ai) && (maxDepth <= 0 || depth <= maxDepth))
            {
                string path = FullPath(t);
                if (string.IsNullOrEmpty(filter) || path.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 || t.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (n++ > 0) sb.Append(','); sb.Append(Node(t));
                }
            }
            int cc = t.childCount; for (int i = 0; i < cc; i++) WalkTree(t.GetChild(i), depth + 1, filter, activeOnly, maxDepth, max, sb, ref n);
        }

        string Node(Transform t)
        {
            var sb = new StringBuilder(); sb.Append("{\"name\":").Append(Q(t.name)).Append(",\"path\":").Append(Q(FullPath(t))).Append(",\"active\":").Append(t.gameObject.activeInHierarchy ? "true" : "false").Append(",\"lp\":").Append(V3(t.localPosition)).Append(",\"le\":").Append(V3(t.localEulerAngles)).Append(",\"ls\":").Append(V3(t.localScale));
            var rt = t as RectTransform; if (rt != null) sb.Append(",\"ap\":").Append(V2(rt.anchoredPosition)).Append(",\"sd\":").Append(V2(rt.sizeDelta)).Append(",\"rect\":").Append(V2(rt.rect.size));
            var comps = t.GetComponents<Component>(); sb.Append(",\"c\":[");
            bool first = true; string text = null;
            for (int i = 0; i < comps.Length; i++)
            {
                var c = comps[i]; if (c == null) continue;
                if (!first) sb.Append(','); first = false; sb.Append(Q(c.GetType().Name));
                TMPText(c, ref text);
            }
            sb.Append(']'); if (text != null) sb.Append(",\"text\":").Append(Q(text.Length > 120 ? text.Substring(0, 120) : text));
            // ── 🆕 会话462：旧键 en/color/sprite/mat 原样保留；只追加真实可读到的规范化键 ──
            var gr = t.GetComponent<Graphic>();
            if (gr != null)
            {
                sb.Append(",\"gr\":{\"en\":").Append(gr.enabled ? "true" : "false").Append(",\"enabled\":").Append(gr.enabled ? "true" : "false");
                sb.Append(",\"color\":").Append(Col(gr.color)).Append(",\"alpha\":").Append(N(gr.color.a)).Append(",\"raycastTarget\":").Append(gr.raycastTarget ? "true" : "false");
                var im = gr as Image; if (im != null) sb.Append(",\"sprite\":").Append(Q(im.sprite != null ? im.sprite.name : "<null>"));
                Material gm = null; try { gm = gr.material; } catch { }
                string gmName = gm != null ? (gm.name ?? "") : "<null>";
                string gmShader = gm != null && gm.shader != null ? gm.shader.name : "<null>";
                sb.Append(",\"mat\":").Append(Q(gmName)).Append(",\"matBase\":").Append(Q(MatBaseName(gmName))).Append(",\"shader\":").Append(Q(gmShader));
                if (gm != null)
                {
                    try { sb.Append(",\"queue\":").Append(gm.renderQueue); } catch { }
                    try { sb.Append(",\"kw\":").Append(Q(string.Join(",", gm.shaderKeywords ?? new string[0]))); } catch { }
                }
                sb.Append('}');
            }
            float crA = float.NaN, crIa = float.NaN;
            var cr = t.GetComponent<CanvasRenderer>();
            if (cr != null)
            {
                crA = cr.GetAlpha(); crIa = cr.GetInheritedAlpha();
                sb.Append(",\"cr\":{\"a\":").Append(N(crA)).Append(",\"ia\":").Append(N(crIa)).Append(",\"effectiveAlpha\":").Append(N(crA * crIa)).Append(",\"color\":").Append(Col(cr.GetColor())).Append('}');
            }
            var cg = t.GetComponent<CanvasGroup>();
            float cgA = float.NaN;
            if (cg != null)
            {
                cgA = cg.alpha;
                sb.Append(",\"cg\":{\"a\":").Append(N(cgA)).Append(",\"enabled\":").Append(cg.enabled ? "true" : "false").Append(",\"interactable\":").Append(cg.interactable ? "true" : "false").Append(",\"blocksRaycasts\":").Append(cg.blocksRaycasts ? "true" : "false").Append(",\"ignoreParentGroups\":").Append(cg.ignoreParentGroups ? "true" : "false").Append('}');
            }
            // 节点级有效 alpha（派生，非新读数）：CanvasRenderer.GetAlpha() × GetInheritedAlpha()（Unity 文档：后者=所有父 CanvasGroup alpha 的最终乘积）；只有 CanvasGroup 的节点退回 cg.alpha。
            float effAlpha; bool hasEffAlpha = false;
            if (cr != null) { effAlpha = crA * crIa; hasEffAlpha = Finite(crA) && Finite(crIa) && Finite(effAlpha); }
            else if (cg != null) { effAlpha = cgA; hasEffAlpha = Finite(effAlpha); }
            else effAlpha = 0f;
            if (hasEffAlpha) sb.Append(",\"alpha\":").Append(N(effAlpha));
            var mr = t.GetComponent<MeshRenderer>(); if (mr != null) sb.Append(",\"mr\":").Append(RendererJson(mr));
            var sr = t.GetComponent<SpriteRenderer>(); if (sr != null) sb.Append(",\"sr\":{\"en\":").Append(sr.enabled ? "true" : "false").Append(",\"sprite\":").Append(Q(sr.sprite != null ? sr.sprite.name : "<null>")).Append(",\"color\":").Append(Col(sr.color)).Append('}');
            var ps = t.GetComponent<ParticleSystem>(); if (ps != null) sb.Append(",\"ps\":").Append(PsJson(ps));
            var an = t.GetComponent<Animation>(); if (an != null) sb.Append(",\"anim\":").Append(AnimJson(an));
            var au = t.GetComponent<AudioSource>(); if (au != null) sb.Append(",\"src\":").Append(AudioJson(au));
            // ── 🆕 会话462：RectTransform 屏幕矩形（照原版 RectOf 语义：四角 TransformPoint→WorldToScreenPoint→左上原点 px；非 RectTransform 不发，不拿 Renderer.bounds 估）──
            if (rt != null) { string srj = ScreenRectJson(rt); if (srj != null) sb.Append(",\"screenRect\":").Append(srj); }
            // ── 🆕 会话462：TMP_Text / Label 字体明细（读不到的键不发）──
            string fontJson = null; try { fontJson = FontJson(t); } catch { }
            if (fontJson != null) sb.Append(",\"font\":").Append(fontJson);
            // ── 🆕 会话462：interactable（Selectable / WindowButton 真实可交互态）、raycastTarget/hittable ──
            try { AppendInteraction(sb, t, gr); } catch { }
            sb.Append('}'); return sb.ToString();
        }

        static bool Finite(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }

        /// <summary>材质实例名归一：与 ShellRuntimeProbe.StripInstance 同口径，去掉 Unity 的 " (Instance)" 后缀；'&lt;null&gt;' 保留为无材质标记。</summary>
        static string MatBaseName(string n)
        {
            if (string.IsNullOrEmpty(n)) return n ?? "";
            const string tag = " (Instance)";
            while (n.Length > tag.Length && n.EndsWith(tag, StringComparison.Ordinal)) n = n.Substring(0, n.Length - tag.Length);
            return n;
        }

        /// <summary>屏幕矩形 [x,y,w,h]：只对 RectTransform；相机取最近祖先 Canvas.worldCamera（Overlay=null 正确），无 Canvas 回退 Camera.main —— 与原版 ResolveCamera/RectOf 同源语义。失败返回 null（调用方不发键）。</summary>
        static string ScreenRectJson(RectTransform rt)
        {
            try
            {
                Rect r = rt.rect;
                if (!Finite(r.xMin) || !Finite(r.yMin) || !Finite(r.xMax) || !Finite(r.yMax)) return null;
                Camera cam = null;
                try { var canvas = rt.GetComponentInParent<Canvas>(true); if (canvas != null) cam = canvas.worldCamera; else cam = Camera.main; } catch { try { cam = Camera.main; } catch { } }
                Vector3 w0 = rt.TransformPoint(new Vector3(r.xMin, r.yMin, 0f));
                Vector3 w1 = rt.TransformPoint(new Vector3(r.xMin, r.yMax, 0f));
                Vector3 w2 = rt.TransformPoint(new Vector3(r.xMax, r.yMax, 0f));
                Vector3 w3 = rt.TransformPoint(new Vector3(r.xMax, r.yMin, 0f));
                Vector2 s0 = RectTransformUtility.WorldToScreenPoint(cam, w0);
                Vector2 s1 = RectTransformUtility.WorldToScreenPoint(cam, w1);
                Vector2 s2 = RectTransformUtility.WorldToScreenPoint(cam, w2);
                Vector2 s3 = RectTransformUtility.WorldToScreenPoint(cam, w3);
                if (!Finite(s0.x) || !Finite(s0.y) || !Finite(s1.x) || !Finite(s1.y) || !Finite(s2.x) || !Finite(s2.y) || !Finite(s3.x) || !Finite(s3.y)) return null;
                float minX = Mathf.Min(Mathf.Min(s0.x, s1.x), Mathf.Min(s2.x, s3.x));
                float maxX = Mathf.Max(Mathf.Max(s0.x, s1.x), Mathf.Max(s2.x, s3.x));
                float minY = Mathf.Min(Mathf.Min(s0.y, s1.y), Mathf.Min(s2.y, s3.y));
                float maxY = Mathf.Max(Mathf.Max(s0.y, s1.y), Mathf.Max(s2.y, s3.y));
                float top = Screen.height - maxY;
                float w = maxX - minX, h = maxY - minY;
                if (!Finite(top) || !Finite(w) || !Finite(h)) return null;
                return "[" + N(minX) + "," + N(top) + "," + N(w) + "," + N(h) + "]";
            }
            catch { return null; }
        }

        static void KV(StringBuilder sb, ref bool first, string k, string rawJson)
        {
            if (!first) sb.Append(',');
            first = false;
            sb.Append(Q(k)).Append(':').Append(rawJson);
        }

        /// <summary>🆕 会话462：TMP_Text（世界/UGUI）或 Label（TMP 后端/点阵后端）的字体明细。只读公开属性；点阵 Label 没有字号/对齐/fontStyle 就不发这些键（只发 backend/scale/color）。</summary>
        static string FontJson(Transform t)
        {
            TMP_Text tmp = null; try { tmp = t.GetComponent<TMP_Text>(); } catch { }
            if (tmp != null) return TmpFontJson(tmp);
            Label lab = null; try { lab = t.GetComponent<Label>(); } catch { }
            if (lab != null) return LabelFontJson(lab);
            return null;
        }

        static string TmpFontJson(TMP_Text tmp)
        {
            var sb = new StringBuilder(256); sb.Append('{'); bool first = true;
            try { bool ugui = tmp is TextMeshProUGUI; KV(sb, ref first, "backend", Q(ugui ? "TMP_UGUI" : "TMP")); } catch { }
            try { KV(sb, ref first, "component", Q(tmp.GetType().Name)); } catch { }
            try { KV(sb, ref first, "enabled", tmp.enabled ? "true" : "false"); } catch { }
            try { var fa = tmp.font; if (fa != null) KV(sb, ref first, "fontAsset", Q(fa.name)); } catch { }
            try { float v = tmp.fontSize; if (Finite(v)) KV(sb, ref first, "fontSize", N(v)); } catch { }
            try { float v = tmp.fontSizeMin; if (Finite(v)) KV(sb, ref first, "fontSizeMin", N(v)); } catch { }
            try { float v = tmp.fontSizeMax; if (Finite(v)) KV(sb, ref first, "fontSizeMax", N(v)); } catch { }
            try { KV(sb, ref first, "enableAutoSizing", tmp.enableAutoSizing ? "true" : "false"); } catch { }
            try { KV(sb, ref first, "color", Col(tmp.color)); } catch { }
            try { var al = tmp.alignment; KV(sb, ref first, "alignment", Q(al.ToString())); KV(sb, ref first, "alignmentInt", ((int)al).ToString(Inv)); } catch { }
            try { var fs = tmp.fontStyle; KV(sb, ref first, "fontStyle", Q(fs.ToString())); KV(sb, ref first, "fontStyleInt", ((int)fs).ToString(Inv)); } catch { }
            sb.Append('}'); return sb.ToString();
        }

        static string LabelFontJson(Label lab)
        {
            var sb = new StringBuilder(256); sb.Append('{'); bool first = true;
            try { KV(sb, ref first, "component", Q("Label")); } catch { }
            try { KV(sb, ref first, "enabled", lab.enabled ? "true" : "false"); } catch { }
            try { KV(sb, ref first, "color", Col(lab.color)); } catch { }
            bool hasTmp = false; try { hasTmp = lab.CanRenderChinese; } catch { }
            try { KV(sb, ref first, "backend", Q(hasTmp ? (lab.IsUgui ? "TMP_UGUI" : "TMP") : "Dot")); } catch { }
            if (!hasTmp)
            {
                // 点阵后端：只有整数档 scale + 烘进贴图的 color；没有 TMP 的 fontSize/min/max/alignment/fontStyle —— 一个都不发。
                try { KV(sb, ref first, "scale", lab.scale.ToString(Inv)); } catch { }
                sb.Append('}'); return sb.ToString();
            }
            try { float v = lab.FontSize; if (Finite(v)) KV(sb, ref first, "fontSize", N(v)); } catch { }
            try { float v = lab.FontSizeMin; if (Finite(v)) KV(sb, ref first, "fontSizeMin", N(v)); } catch { }
            try { float v = lab.FontSizeMax; if (Finite(v)) KV(sb, ref first, "fontSizeMax", N(v)); } catch { }
            try { KV(sb, ref first, "enableAutoSizing", lab.AutoSizing ? "true" : "false"); } catch { }
            try { var fs = lab.FontStyleNow; KV(sb, ref first, "fontStyle", Q(fs.ToString())); KV(sb, ref first, "fontStyleInt", ((int)fs).ToString(Inv)); } catch { }
            try { int ai = lab.AlignmentForTest; if (ai >= 0) { KV(sb, ref first, "alignment", Q(((TextAlignmentOptions)ai).ToString())); KV(sb, ref first, "alignmentInt", ai.ToString(Inv)); } } catch { }
            sb.Append('}'); return sb.ToString();
        }

        /// <summary>CanvasGroup.blocksRaycasts 祖先链（标准 UGUI 射线规则；ignoreParentGroups 处截断向上）。</summary>
        static bool CanvasGroupsAllowRaycasts(Transform t)
        {
            try
            {
                for (Transform cur = t; cur != null; cur = cur.parent)
                {
                    var cg = cur.GetComponent<CanvasGroup>();
                    if (cg == null || !cg.enabled) continue;
                    if (!cg.blocksRaycasts) return false;
                    if (cg.ignoreParentGroups) break;
                }
                return true;
            }
            catch { return true; }
        }

        /// <summary>🆕 会话462：真实可交互/可命中态。只读源码确认的成员：
        ///  · WindowButton：Interactable(get) / isActiveAndEnabled / SoftDisabled(get，仅变灰仍可点) / absorbOnly / 子级 active ImageQuad（PointerLayer.HitQuad 要求）/
        ///    最近 GameWindow.CurrentState == Background 时 PointerReachable=false / PointerLayer.InputBlocked / InputEnabled（HitButton 首句双闸）。
        ///    effective = activeEnabled &amp;&amp; Interactable &amp;&amp; !absorbOnly &amp;&amp; hasHitQuad &amp;&amp; !windowBackground &amp;&amp; !InputBlocked &amp;&amp; InputEnabled。
        ///    （allowClickWhenAlreadySelected/isOn 的「已选中 toggle 不再响应」属动作语义，不并入 interactable，也不调用未知委托。）
        ///  · Selectable（UGUI Button/Toggle/… 基类）：effective = IsActive() &amp;&amp; IsInteractable()；后者已含 raw m_Interactable 与 CanvasGroup 交互传播 m_GroupsAllowInteraction。
        ///  · raycastTarget：UGUI Graphic 发原始 gr.raycastTarget（节点级同值）；D4 自绘 WindowButton 无 Graphic，节点级 raycastTarget 给 PointerLayer 可命中态
        ///    （不含 Interactable 判定：不可交互的钮仍可成为命中候选，只是 Click 早退）。hittable = UGUI 有效（raycastTarget&amp;&amp;active&amp;&amp;enabled&amp;&amp;CanvasGroupsAllowRaycasts）或 WindowButton 可命中。
        ///  不伪造：节点既无 Selectable/WindowButton 就不发 interactable；既无 Graphic 又无 WindowButton 就不发 raycastTarget/hittable。</summary>
        static void AppendInteraction(StringBuilder sb, Transform t, Graphic gr)
        {
            WindowButton wb = null; try { wb = t.GetComponent<WindowButton>(); } catch { }
            Selectable sel = null; try { sel = t.GetComponent<Selectable>(); } catch { }
            if (wb != null)
            {
                bool raw = false, activeEnabled = false, absorb = false, soft = false, hasQuad = false;
                try { raw = wb.Interactable; } catch { }
                try { activeEnabled = wb.isActiveAndEnabled; } catch { }
                try { absorb = wb.absorbOnly; } catch { }
                try { soft = wb.SoftDisabled; } catch { }
                try { var q = wb.GetComponentInChildren<ImageQuad>(); hasQuad = q != null && q.gameObject.activeInHierarchy; } catch { }
                GameWindow win = null; try { win = wb.GetComponentInParent<GameWindow>(true); } catch { }
                bool winBg = false; string winState = null;
                try { if (win != null) { winState = win.CurrentState.ToString(); winBg = win.CurrentState == WindowState.Background; } } catch { }
                bool inputBlocked = false, inputEnabled = true;
                try { inputBlocked = PointerLayer.InputBlocked; } catch { }
                try { inputEnabled = PointerLayer.InputEnabled; } catch { }
                string reason = !activeEnabled ? "inactive_or_disabled" : !raw ? "interactable_false" : absorb ? "absorb_only" : !hasQuad ? "no_active_hit_quad" : winBg ? "window_background" : inputBlocked ? "pointer_input_blocked" : !inputEnabled ? "input_layer_disabled" : "ok";
                bool hit = activeEnabled && hasQuad && !winBg && !inputBlocked && inputEnabled;
                bool eff = hit && raw && !absorb;
                sb.Append(",\"interactable\":").Append(eff ? "true" : "false");
                sb.Append(",\"interactableInfo\":{\"kind\":\"WindowButton\",\"rawInteractable\":").Append(raw ? "true" : "false")
                  .Append(",\"activeEnabled\":").Append(activeEnabled ? "true" : "false").Append(",\"softDisabled\":").Append(soft ? "true" : "false")
                  .Append(",\"absorbOnly\":").Append(absorb ? "true" : "false").Append(",\"hasHitQuad\":").Append(hasQuad ? "true" : "false")
                  .Append(",\"windowBlocked\":").Append(winBg ? "true" : "false");
                if (winState != null) sb.Append(",\"windowState\":").Append(Q(winState));
                sb.Append(",\"inputBlocked\":").Append(inputBlocked ? "true" : "false").Append(",\"inputEnabled\":").Append(inputEnabled ? "true" : "false")
                  .Append(",\"hitCandidate\":").Append(hit ? "true" : "false").Append(",\"effective\":").Append(eff ? "true" : "false").Append(",\"reason\":").Append(Q(reason)).Append('}');
                sb.Append(",\"raycastTarget\":").Append(hit ? "true" : "false").Append(",\"raycastSource\":\"WindowButton.ImageQuad\",\"hittable\":").Append(hit ? "true" : "false");
                return;
            }
            if (sel != null)
            {
                bool raw = false, active = false, inter = false;
                try { raw = sel.interactable; } catch { }
                try { active = sel.IsActive(); } catch { try { active = sel.isActiveAndEnabled; } catch { } }
                try { inter = sel.IsInteractable(); } catch { inter = raw; }
                bool eff = active && inter;
                string reason = !active ? "inactive_or_disabled" : !raw ? "interactable_false" : !inter ? "canvas_group_blocks_interaction" : "ok";
                sb.Append(",\"interactable\":").Append(eff ? "true" : "false");
                sb.Append(",\"interactableInfo\":{\"kind\":\"Selectable\",\"component\":").Append(Q(sel.GetType().Name)).Append(",\"rawInteractable\":").Append(raw ? "true" : "false")
                  .Append(",\"activeEnabled\":").Append(active ? "true" : "false").Append(",\"isInteractable\":").Append(inter ? "true" : "false").Append(",\"effective\":").Append(eff ? "true" : "false").Append(",\"reason\":").Append(Q(reason)).Append('}');
            }
            if (gr != null)
            {
                bool rawRay = false, activeEnabled = false; try { rawRay = gr.raycastTarget; activeEnabled = gr.isActiveAndEnabled; } catch { }
                bool groups = CanvasGroupsAllowRaycasts(t);
                bool hit = rawRay && activeEnabled && groups;
                sb.Append(",\"raycastTarget\":").Append(rawRay ? "true" : "false").Append(",\"raycastSource\":\"Graphic\",\"hittable\":").Append(hit ? "true" : "false");
            }
        }

        static void TMPText(Component c, ref string text)
        {
            try { var p = c.GetType().GetProperty("text"); if (p != null && p.PropertyType == typeof(string)) { var v = p.GetValue(c, null) as string; if (!string.IsNullOrEmpty(v) && (text == null || v.Length > text.Length)) text = v; } } catch { }
        }

        string RendererJson(Renderer r)
        {
            var sb = new StringBuilder(); sb.Append("{\"en\":").Append(r.enabled ? "true" : "false").Append(",\"active\":").Append(r.gameObject.activeInHierarchy ? "true" : "false").Append(",\"sort\":").Append(r.sortingOrder);
            var m = r.sharedMaterial; if (m != null) sb.Append(",\"mat\":").Append(Q(m.name)).Append(",\"matBase\":").Append(Q(MatBaseName(m.name))).Append(",\"shader\":").Append(Q(m.shader != null ? m.shader.name : "<null>")).Append(",\"queue\":").Append(m.renderQueue);
            try { sb.Append(",\"visible\":").Append(r.isVisible ? "true" : "false"); } catch { }
            try { sb.Append(",\"bounds\":{\"c\":").Append(V3(r.bounds.center)).Append(",\"s\":").Append(V3(r.bounds.size)).Append('}'); } catch { }
            var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) sb.Append(",\"mesh\":").Append(Q(mf.sharedMesh.name)).Append(",\"verts\":").Append(mf.sharedMesh.vertexCount);
            // 🆕 会话469（只读采证）：这里原来写 `var mi = r.material;` —— `Renderer.material` 在**每次快照**都给
            //   每颗渲染器 new 一份实例并替换 `sharedMaterial`（trace 里名字从 `… (q3125)` 变成 `… (Instance)`；
            //   基于旧材质引用的 DOTween，如 `CardView.SetOutline`，会静默写到不再渲染的那一份上；TMP 重建后
            //   也会被再次实例化，污染「材质实例是否被换过」的观察）。改读 `sharedMaterial`：字段契约不变
            //   （`mr.inst` 仍是 name/baseName/shader/queue/kw/props 的对象），但不再触发实例化、不改渲染器状态。
            try { if (m != null) sb.Append(",\"inst\":").Append(MatJson(m)); } catch { }
            sb.Append('}'); return sb.ToString();
        }
        string MatJson(Material m)
        {
            var sb = new StringBuilder(); sb.Append("{\"name\":").Append(Q(m.name)).Append(",\"baseName\":").Append(Q(MatBaseName(m.name))).Append(",\"shader\":").Append(Q(m.shader != null ? m.shader.name : "<null>")).Append(",\"queue\":").Append(m.renderQueue);
            try { sb.Append(",\"kw\":").Append(Q(string.Join(",", m.shaderKeywords ?? new string[0]))); } catch { }
            sb.Append(",\"props\":{");
            // 🆕 会话469：float 表里原来混着 `_Outline`（它是 Color，在下面的 cols 表里按 `col:_Outline` 读）——
            //   `GetFloat("_Outline")` 每次都让 Unity 打一条 "doesn't have a float or range property '_Outline'"
            //   噪声（PK461J.log 大量重复），且从未产出 `_Outline` 浮点键。删除；`col:_Outline` 仍在、契约不变。
            string[] floats = { "_ExplodeRange", "_InflateDistance", "_MatCapIntensity", "_Intensity_Multiplier", "_StarsIntensity", "_StarScale", "_Stars_Movement", "_Stars_Quantity", "_Stars_Twirl", "_Twirl_Force_UV_1", "_Twirl_Force_UV_2", "_Twirl_Force_UV_3", "_Distort_Scale", "_Distort_Strength", "_AlphaClip", "_Cutoff", "_Smoothness", "_Glossiness", "_Cull", "_ZWrite", "_Surface", "_SrcBlend", "_DstBlend", "_FaceDilate", "_OutlineWidth", "_GradientScale", "_ScaleRatioA" };
            bool f = true; foreach (string p in floats) { try { if (m.HasProperty(p)) { if (!f) sb.Append(','); f = false; sb.Append(Q(p)).Append(':').Append(N(m.GetFloat(p))); } } catch { } }
            string[] cols = { "_Color", "_BaseColor", "_EmissionColor", "_ExplodeColor", "_Color_UV1_Top", "_Color_UV2_Top", "_Color_UV3_Top", "_Color_UV1_Bottom", "_Color_UV2_Bottom", "_Color_UV3_Bottom", "_Stars_Mask_SmoothStep", "_Outline", "_FaceColor" };
            foreach (string p in cols) { try { if (m.HasProperty(p)) { if (!f) sb.Append(','); f = false; sb.Append(Q("col:" + p)).Append(':').Append(Col(m.GetColor(p))); } } catch { } }
            string[] tex = { "_MainTex", "_DistortTex", "_ExplodeTex", "_MatCap", "_Normal_map" };
            foreach (string p in tex) { try { if (m.HasProperty(p)) { var tx = m.GetTexture(p); if (!f) sb.Append(','); f = false; sb.Append(Q("tex:" + p)).Append(':').Append(Q(tx != null ? tx.name + " " + tx.width + "x" + tx.height : "<null>")); } } catch { } }
            sb.Append("}}"); return sb.ToString();
        }

        string PsJson(ParticleSystem ps)
        {
            var sb = new StringBuilder(); sb.Append("{\"en\":").Append(ps.gameObject.activeInHierarchy ? "true" : "false").Append(",\"playing\":").Append(ps.isPlaying ? "true" : "false").Append(",\"emitting\":").Append(ps.isEmitting ? "true" : "false").Append(",\"stopped\":").Append(ps.isStopped ? "true" : "false").Append(",\"time\":").Append(N(ps.time)).Append(",\"count\":").Append(ps.particleCount);
            try { var m = ps.main; sb.Append(",\"duration\":").Append(N(m.duration)).Append(",\"loop\":").Append(m.loop ? "true" : "false").Append(",\"max\":").Append(m.maxParticles).Append(",\"sim\":").Append(Q(m.simulationSpace.ToString())).Append(",\"life\":").Append(N(m.startLifetime.constant)).Append(",\"speed\":").Append(N(m.startSpeed.constant)).Append(",\"startColor\":").Append(Col(m.startColor.color)); } catch { }
            var psr = ps.GetComponent<ParticleSystemRenderer>(); if (psr != null) { try { sb.Append(",\"sortOrder\":").Append(psr.sortingOrder).Append(",\"renderMode\":").Append(Q(psr.renderMode.ToString())); } catch { } sb.Append(",\"renderer\":").Append(RendererJson(psr)); }
            sb.Append('}'); return sb.ToString();
        }

        string AnimJson(Animation an)
        {
            var sb = new StringBuilder(); sb.Append("{\"en\":").Append(an.enabled ? "true" : "false").Append(",\"playing\":").Append(an.isPlaying ? "true" : "false");
            try { var c = an.clip; if (c != null) { sb.Append(",\"clip\":").Append(Q(c.name)).Append(",\"len\":").Append(N(c.length)); try { var st = an[c.name]; if (st != null) sb.Append(",\"time\":").Append(N(st.time)).Append(",\"speed\":").Append(N(st.speed)).Append(",\"weight\":").Append(N(st.weight)); } catch { } } } catch { }
            sb.Append('}'); return sb.ToString();
        }

        string AudioJson(AudioSource au)
        {
            var sb = new StringBuilder(); sb.Append("{\"en\":").Append(au.enabled ? "true" : "false").Append(",\"playing\":").Append(au.isPlaying ? "true" : "false").Append(",\"clip\":").Append(Q(au.clip != null ? au.clip.name : "<null>")).Append(",\"time\":").Append(N(au.time)).Append(",\"len\":").Append(N(au.clip != null ? au.clip.length : 0f)).Append(",\"vol\":").Append(N(au.volume)).Append(",\"pitch\":").Append(N(au.pitch)).Append('}'); return sb.ToString();
        }

        // ───────────────────────── booster trace ─────────────────────────
        string Roots(Dictionary<string, object> a)
        {
            string filter = Str(a, "filter", "Booster"); bool exact = Bool(a, "exact", false);
            var sb = new StringBuilder(); sb.Append("{\"ok\":true,\"filter\":").Append(Q(filter)).Append(",\"roots\":["); int n = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                if (exact ? t.name != filter : (filter.Length > 0 && t.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                if (n++ > 0) sb.Append(','); sb.Append("{\"name\":").Append(Q(t.name)).Append(",\"childCount\":").Append(t.childCount).Append(",\"path\":").Append(Q(FullPath(t))).Append('}');
            }
            sb.Append("],\"count\":").Append(n).Append('}'); return sb.ToString();
        }

        static List<Transform> FindRoots(string filter)
        {
            var res = new List<Transform>(); var seen = new HashSet<int>();
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                if (string.IsNullOrEmpty(filter)) continue;
                if (filter != "*" && t.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                bool parentHit = false; Transform p = t.parent; int g = 0;
                while (p != null && g++ < 96) { if (filter == "*" || p.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0) { parentHit = true; break; } p = p.parent; }
                if (parentHit) continue;
                if (seen.Add(t.GetInstanceID())) res.Add(t);
            }
            return res;
        }

        string Snapshot(string filter, string[] skip)
        {
            var sb = new StringBuilder(1 << 16); sb.Append("{\"t\":").Append(N(Time.time)).Append(",\"rt\":").Append(N(Time.realtimeSinceStartup)).Append(",\"fc\":").Append(Time.frameCount).Append(",\"dt\":").Append(N(Time.deltaTime)).Append(",\"udt\":").Append(N(Time.unscaledDeltaTime)).Append(",\"ts\":").Append(N(Time.timeScale));
            sb.Append(",\"roots\":[");
            var rl = FindRoots(filter); bool rf = true;
            for (int i = 0; i < rl.Count; i++)
            {
                if (!rf) sb.Append(','); rf = false; var rt = rl[i]; sb.Append("{\"name\":").Append(Q(rt.name)).Append(",\"path\":").Append(Q(FullPath(rt))).Append(",\"nodes\":[");
                int cnt = 0; WalkSnap(rt, rt, 0, skip, sb, ref cnt); sb.Append("]}");
            }
            sb.Append("],\"fx\":["); bool ff = true;
            foreach (var ps in Resources.FindObjectsOfTypeAll<ParticleSystem>())
            {
                if (ps == null || !ps.gameObject.activeInHierarchy) continue;
                bool pl = false; int pc = 0; try { pl = ps.isPlaying || ps.isEmitting; pc = ps.particleCount; } catch { }
                if (!pl && pc == 0) continue;
                if (!ff) sb.Append(','); ff = false; sb.Append("{\"go\":").Append(Q(ps.gameObject.name)).Append(",\"path\":").Append(Q(FullPath(ps.transform))).Append(",\"ps\":").Append(PsJson(ps)).Append('}');
            }
            sb.Append("],\"audio\":["); bool af = true;
            foreach (var au in Resources.FindObjectsOfTypeAll<AudioSource>())
            {
                if (au == null || !au.isPlaying) continue;
                if (!af) sb.Append(','); af = false; sb.Append("{\"go\":").Append(Q(au.gameObject.name)).Append(",\"path\":").Append(Q(FullPath(au.transform))).Append(",\"src\":").Append(AudioJson(au)).Append('}');
            }
            sb.Append("]}"); return sb.ToString();
        }

        void WalkSnap(Transform t, Transform root, int depth, string[] skip, StringBuilder sb, ref int cnt)
        {
            if (t == null || depth > 64) return;
            if (skip != null && skip.Length > 0 && t != root) { string rel = "/" + RelPath(t, root); for (int i = 0; i < skip.Length; i++) if (skip[i].Length > 0 && rel.IndexOf(skip[i], StringComparison.Ordinal) >= 0) return; }
            if (cnt++ > 0) sb.Append(',');
            string nj = Node(t);
            // 追加相对路径/局部坐标已包含；节点以完整绝对路径 path 标识
            sb.Append(nj);
            int cc = t.childCount; for (int i = 0; i < cc; i++) WalkSnap(t.GetChild(i), root, depth + 1, skip, sb, ref cnt);
        }

        // ───────────────────────── 渲染环境探针（只读；cam.set 仅诊断 A/B） ─────────────────────────
        string EnvState()
        {
            var sb = new StringBuilder(); sb.Append("{\"ok\":true,\"colorSpace\":").Append(Q(QualitySettings.activeColorSpace.ToString())).Append(",\"quality\":").Append(QualitySettings.GetQualityLevel()).Append(",\"antiAliasing\":").Append(QualitySettings.antiAliasing).Append(",\"vSync\":").Append(QualitySettings.vSyncCount).Append(",\"targetFrameRate\":").Append(Application.targetFrameRate);
            try { var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; sb.Append(",\"srp\":").Append(Q(rp != null ? rp.name : "<null>")); } catch { }
            sb.Append(",\"cameras\":[");
            var cams = Camera.allCameras; bool f = true;
            foreach (var c in cams)
            {
                if (c == null) continue; if (!f) sb.Append(','); f = false;
                sb.Append("{\"name\":").Append(Q(c.name)).Append(",\"enabled\":").Append(c.enabled ? "true" : "false").Append(",\"ortho\":").Append(c.orthographic ? "true" : "false").Append(",\"size\":").Append(N(c.orthographicSize)).Append(",\"fov\":").Append(N(c.fieldOfView)).Append(",\"allowHDR\":").Append(c.allowHDR ? "true" : "false").Append(",\"allowMSAA\":").Append(c.allowMSAA ? "true" : "false").Append(",\"path\":").Append(Q(c.actualRenderingPath.ToString())).Append(",\"depth\":").Append(N(c.depth)).Append(",\"clear\":").Append(Q(c.clearFlags.ToString())).Append(",\"bg\":").Append(Col(c.backgroundColor)).Append(",\"mask\":").Append(c.cullingMask).Append(",\"pos\":").Append(V3(c.transform.position)).Append(",\"near\":").Append(N(c.nearClipPlane)).Append(",\"far\":").Append(N(c.farClipPlane)).Append('}');
            }
            sb.Append("]}"); return sb.ToString();
        }

        string CamSet(Dictionary<string, object> a)
        {
            bool hdrSet = a.ContainsKey("hdr"), msaaSet = a.ContainsKey("msaa"); bool hdr = Bool(a, "hdr", true), msaa = Bool(a, "msaa", true);
            int n = 0;
            foreach (var c in Camera.allCameras)
            {
                if (c == null) continue;
                if (hdrSet) c.allowHDR = hdr; if (msaaSet) c.allowMSAA = msaa; n++;
            }
            if (a.ContainsKey("aa")) QualitySettings.antiAliasing = (int)Num(a, "aa", 0f);
            return "{\"ok\":true,\"cameras\":" + n + ",\"hdrSet\":" + (hdrSet ? "true" : "false") + ",\"msaaSet\":" + (msaaSet ? "true" : "false") + "}";
        }

        // ───────────────────────── 诊断：抓离屏 RT / 实时调底幕材质（A/B 实验用） ─────────────────────────
        string RtGrab(Dictionary<string, object> a)
        {
            string outp = Str(a, "out", ""); string name = Str(a, "name", "WfNebulaUI_RT");
            RenderTexture rt = null; foreach (var r in Resources.FindObjectsOfTypeAll<RenderTexture>()) if (r != null && r.name == name) { rt = r; break; }
            if (rt == null) return "{\"ok\":false,\"error\":\"rt_not_found\"}";
            try
            {
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false); tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = prev;
                Color c = tex.GetPixel(rt.width / 4, rt.height / 4); Color c2 = tex.GetPixel(rt.width / 2, rt.height / 2);
                byte[] png = tex.EncodeToPNG(); if (!string.IsNullOrEmpty(outp)) File.WriteAllBytes(outp, png);
                Destroy(tex);
                return "{\"ok\":true,\"w\":" + rt.width + ",\"h\":" + rt.height + ",\"p1\":" + Col(c) + ",\"center\":" + Col(c2) + ",\"png\":" + png.Length + "}";
            }
            catch (Exception e) { return "{\"ok\":false,\"error\":\"" + Esc(e.GetType().Name + ":" + e.Message) + "\"}"; }
        }

        Material ActiveBgMaterial(out ImageQuad quad)
        {
            quad = null; var w = BoosterPackOpenWindow.LastOpened; if (w == null) return null; quad = w.BgQuad; if (quad == null) return null;
            var mr = quad.GetComponent<MeshRenderer>(); return mr != null ? mr.material : null;
        }

        string MatSet(Dictionary<string, object> a)
        {
            ImageQuad q; var m = ActiveBgMaterial(out q); if (m == null) return "{\"ok\":false,\"error\":\"no_bg_material\"}";
            string prop = Str(a, "prop", ""); if (string.IsNullOrEmpty(prop)) return "{\"ok\":false,\"error\":\"missing_prop\"}";
            if (a.ContainsKey("r") || a.ContainsKey("g") || a.ContainsKey("b"))
            {
                Color old = m.HasProperty(prop) ? m.GetColor(prop) : Color.black;
                Color nc = new Color(Num(a, "r", old.r), Num(a, "g", old.g), Num(a, "b", old.b), Num(a, "a", old.a));
                if (!m.HasProperty(prop)) return "{\"ok\":false,\"error\":\"no_such_prop\"}";
                m.SetColor(prop, nc); return "{\"ok\":true,\"prop\":\"" + Esc(prop) + "\",\"old\":" + Col(old) + ",\"new\":" + Col(nc) + "}";
            }
            else
            {
                if (!m.HasProperty(prop)) return "{\"ok\":false,\"error\":\"no_such_prop\"}";
                float old = m.GetFloat(prop); float nv = Num(a, "value", old); m.SetFloat(prop, nv); return "{\"ok\":true,\"prop\":\"" + Esc(prop) + "\",\"old\":" + N(old) + ",\"new\":" + N(nv) + "}";
            }
        }

        string TintSet(Dictionary<string, object> a)
        {
            var w = BoosterPackOpenWindow.LastOpened; if (w == null || w.BgQuad == null) return "{\"ok\":false,\"error\":\"no_bg_quad\"}";
            Color old = w.BgQuad.Tint; Color nc = new Color(Num(a, "r", old.r), Num(a, "g", old.g), Num(a, "b", old.b), Num(a, "a", old.a)); w.BgQuad.SetTint(nc);
            return "{\"ok\":true,\"old\":" + Col(old) + ",\"new\":" + Col(nc) + "}";
        }

        // ───────────────────────── recorder ─────────────────────────
        StreamWriter _w; string _file = ""; bool _rec; string _recRoot = "Booster"; string[] _recSkip = new string[0]; float _recDt = 0.016f, _recMax = 60f, _recStartReal, _recLast = -9999f; int _samples, _frames, _errors, _maxSamples = 200000; string _lastErr = ""; long _bytes; bool RecOn { get { return _rec; } }

        string RecStart(Dictionary<string, object> a)
        {
            if (_rec) RecStop();
            _file = Str(a, "file", ""); if (string.IsNullOrEmpty(_file)) return "{\"ok\":false,\"error\":\"missing_file\"}";
            _recRoot = Str(a, "root", "Booster"); _recSkip = SplitSkip(Str(a, "skip", "")); _recDt = Mathf.Max(0.001f, Num(a, "dt", 0.016f)); _recMax = Num(a, "seconds", 60f); _maxSamples = (int)Num(a, "max_samples", 200000);
            _samples = 0; _frames = 0; _errors = 0; _lastErr = ""; _bytes = 0;
            try
            {
                string dir = Path.GetDirectoryName(_file); if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                _w = new StreamWriter(_file, false, new UTF8Encoding(false)); _w.AutoFlush = false;
                _recStartReal = Time.realtimeSinceStartup; _recLast = -9999f; _rec = true;
                _w.WriteLine("{\"header\":\"WfD4Trace v1\",\"root\":" + Q(_recRoot) + ",\"dt\":" + N(_recDt) + ",\"seconds\":" + N(_recMax) + ",\"skip\":" + Q(string.Join("|", _recSkip)) + ",\"unity\":" + Q(Application.unityVersion) + ",\"screen\":" + Q(Screen.width + "x" + Screen.height) + "}");
                return RecStatus();
            }
            catch (Exception e) { _rec = false; return "{\"ok\":false,\"error\":\"open_failed:" + Esc(e.GetType().Name + ":" + e.Message) + "\"}"; }
        }

        string RecStop()
        {
            bool was = _rec; _rec = false;
            try { if (_w != null) { try { _w.Flush(); } catch { } try { _file = _file; } catch { } try { _w.Dispose(); } catch { } _w = null; } } catch { }
            try { if (!string.IsNullOrEmpty(_file) && File.Exists(_file)) _bytes = new FileInfo(_file).Length; } catch { }
            return "{\"ok\":true,\"stopped\":" + (was ? "true" : "false") + ",\"file\":" + Q(_file) + ",\"samples\":" + _samples + ",\"frames\":" + _frames + ",\"errors\":" + _errors + ",\"lastError\":" + Q(_lastErr) + ",\"bytes\":" + _bytes + "}";
        }

        string RecStatus()
        {
            long b = _bytes; try { if (!string.IsNullOrEmpty(_file) && File.Exists(_file)) b = new FileInfo(_file).Length; } catch { }
            return "{\"ok\":true,\"recording\":" + (_rec ? "true" : "false") + ",\"file\":" + Q(_file) + ",\"root\":" + Q(_recRoot) + ",\"samples\":" + _samples + ",\"frames\":" + _frames + ",\"errors\":" + _errors + ",\"lastError\":" + Q(_lastErr) + ",\"bytes\":" + b + ",\"elapsed\":" + N(_rec ? Time.realtimeSinceStartup - _recStartReal : 0f) + "}";
        }

        void StopRec() { if (_rec) RecStop(); }

        void RecFrame()
        {
            if (!_rec || _w == null) return;
            try
            {
                _frames++;
                float now = Time.realtimeSinceStartup;
                if (now - _recStartReal > _recMax) { _lastErr = "auto_stop_seconds"; RecStop(); return; }
                if (_samples >= _maxSamples) { _lastErr = "auto_stop_samples"; RecStop(); return; }
                if (now - _recLast < _recDt) return;
                _recLast = now;
                string snap = Snapshot(_recRoot, _recSkip);
                _w.WriteLine(snap); _samples++;
                if ((_samples & 15) == 0) { try { _w.Flush(); } catch { } }
                if (_samples == 1 || (_samples % 50) == 0) { try { _w.Flush(); } catch { } }
            }
            catch (Exception e) { _errors++; _lastErr = e.GetType().Name + ":" + e.Message; if (_errors > 50) RecStop(); }
        }
    }
}
