// WfReplicaAgent.cs — 会话461（2026-12-28）：D4 复刻 Player 的原生只读探针/监测桥 + CLI 后端。
//   用户要求：把原版游戏里的探针与检测工具也加进复刻游戏，并 CLI 化方便操作。
//   设计：Player 启动即监听 127.0.0.1:8770（WF_D4_AGENT=0 可关；WF_D4_AGENT_PORT 可改；编辑器不启用）。
//   HTTP/JSON POST {"op":"...","args":{...}}。只读；唯一写盘是显式 booster.rec.start 的 JSONL 录制。
//   配套 CLI：Unity/工具/wf_d4_agent.py。
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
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
        int _port;
        bool _on;
        long _seq;
        float _t0;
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
            try
            {
                _srv = new TcpListener(IPAddress.Loopback, port);
                _srv.Start();
                _port = port; _on = true;
                _accept = new Thread(AcceptLoop) { IsBackground = true, Name = "wf-d4-agent" };
                _accept.Start();
                Debug.Log("[WfD4Agent] listening http://127.0.0.1:" + port + "/ ops=ping,ui.tree,booster.roots,booster.snap,booster.rec.start/stop/status,quit");
            }
            catch (Exception e) { Debug.LogWarning("[WfD4Agent] bind failed port=" + port + " " + e.GetType().Name + ": " + e.Message); }
        }

        void OnDestroy() { if (_inst == this) _inst = null; StopRec(); try { if (_srv != null) _srv.Stop(); } catch { } _on = false; }

        // ───────────────────────── IPC 线程 ─────────────────────────
        void AcceptLoop()
        {
            while (_on)
            {
                TcpClient c = null;
                try { c = _srv.AcceptTcpClient(); } catch { break; }
                try { ThreadPool.QueueUserWorkItem(HandleClient, c); } catch { try { c.Close(); } catch { } }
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
            finally { try { c.Close(); } catch { } }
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
            var gr = t.GetComponent<Graphic>(); if (gr != null) { sb.Append(",\"gr\":{\"en\":").Append(gr.enabled ? "true" : "false").Append(",\"color\":").Append(Col(gr.color)); var im = gr as Image; if (im != null) sb.Append(",\"sprite\":").Append(Q(im.sprite != null ? im.sprite.name : "<null>")); sb.Append(",\"mat\":").Append(Q(gr.material != null ? gr.material.name : "<null>")).Append('}'); }
            var cr = t.GetComponent<CanvasRenderer>(); if (cr != null) { sb.Append(",\"cr\":{\"a\":").Append(N(cr.GetAlpha())).Append(",\"ia\":").Append(N(cr.GetInheritedAlpha())).Append(",\"color\":").Append(Col(cr.GetColor())).Append('}'); }
            var cg = t.GetComponent<CanvasGroup>(); if (cg != null) sb.Append(",\"cg\":{\"a\":").Append(N(cg.alpha)).Append('}');
            var mr = t.GetComponent<MeshRenderer>(); if (mr != null) sb.Append(",\"mr\":").Append(RendererJson(mr));
            var sr = t.GetComponent<SpriteRenderer>(); if (sr != null) sb.Append(",\"sr\":{\"en\":").Append(sr.enabled ? "true" : "false").Append(",\"sprite\":").Append(Q(sr.sprite != null ? sr.sprite.name : "<null>")).Append(",\"color\":").Append(Col(sr.color)).Append('}');
            var ps = t.GetComponent<ParticleSystem>(); if (ps != null) sb.Append(",\"ps\":").Append(PsJson(ps));
            var an = t.GetComponent<Animation>(); if (an != null) sb.Append(",\"anim\":").Append(AnimJson(an));
            var au = t.GetComponent<AudioSource>(); if (au != null) sb.Append(",\"src\":").Append(AudioJson(au));
            sb.Append('}'); return sb.ToString();
        }

        static void TMPText(Component c, ref string text)
        {
            try { var p = c.GetType().GetProperty("text"); if (p != null && p.PropertyType == typeof(string)) { var v = p.GetValue(c, null) as string; if (!string.IsNullOrEmpty(v) && (text == null || v.Length > text.Length)) text = v; } } catch { }
        }

        string RendererJson(Renderer r)
        {
            var sb = new StringBuilder(); sb.Append("{\"en\":").Append(r.enabled ? "true" : "false").Append(",\"active\":").Append(r.gameObject.activeInHierarchy ? "true" : "false").Append(",\"sort\":").Append(r.sortingOrder);
            var m = r.sharedMaterial; if (m != null) sb.Append(",\"mat\":").Append(Q(m.name)).Append(",\"shader\":").Append(Q(m.shader != null ? m.shader.name : "<null>")).Append(",\"queue\":").Append(m.renderQueue);
            try { sb.Append(",\"visible\":").Append(r.isVisible ? "true" : "false"); } catch { }
            try { sb.Append(",\"bounds\":{\"c\":").Append(V3(r.bounds.center)).Append(",\"s\":").Append(V3(r.bounds.size)).Append('}'); } catch { }
            var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) sb.Append(",\"mesh\":").Append(Q(mf.sharedMesh.name)).Append(",\"verts\":").Append(mf.sharedMesh.vertexCount);
            try { var mi = r.material; if (mi != null) sb.Append(",\"inst\":").Append(MatJson(mi)); } catch { }
            sb.Append('}'); return sb.ToString();
        }
        string MatJson(Material m)
        {
            var sb = new StringBuilder(); sb.Append("{\"name\":").Append(Q(m.name)).Append(",\"shader\":").Append(Q(m.shader != null ? m.shader.name : "<null>")).Append(",\"queue\":").Append(m.renderQueue);
            try { sb.Append(",\"kw\":").Append(Q(string.Join(",", m.shaderKeywords ?? new string[0]))); } catch { }
            sb.Append(",\"props\":{");
            string[] floats = { "_ExplodeRange", "_InflateDistance", "_MatCapIntensity", "_Intensity_Multiplier", "_StarsIntensity", "_StarScale", "_Stars_Movement", "_Stars_Quantity", "_Stars_Twirl", "_Twirl_Force_UV_1", "_Twirl_Force_UV_2", "_Twirl_Force_UV_3", "_Distort_Scale", "_Distort_Strength", "_AlphaClip", "_Cutoff", "_Smoothness", "_Glossiness", "_Cull", "_ZWrite", "_Surface", "_SrcBlend", "_DstBlend", "_FaceDilate", "_OutlineWidth", "_GradientScale", "_ScaleRatioA", "_Outline" };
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
