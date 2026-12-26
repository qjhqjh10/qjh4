// ShellTraceProbe.cs — 会话438 WP0-B · 复刻外壳运行时只读遥测（开发期量具，默认关闭）
//
// 用法：只在进程环境变量 WF_SHELL_TRACE_DIR=<目录> 时启用；不设 = 零开销（只读一次环境变量）。
// 输出：<目录>/shell_trace.jsonl，schema = wf-shell-trace/1。
//
// 首批落点 = 收藏→张牌 / 风格 的卡牌入场动画（CollectionWindow.PlayCardAnimateIn 注册）。
// 采样在 LateUpdate 做，读的是驱动后的最终属性；每帧内容先攒内存，一组播完再写盘，避免 I/O 扰动曲线。
// 本文件不改任何生产布局/动画；关闭时 Register 直接返回。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    public static class ShellTraceProbe
    {
        public const string Schema = "wf-shell-trace/1";

        static readonly string Dir = Environment.GetEnvironmentVariable("WF_SHELL_TRACE_DIR");
        public static bool Enabled { get { return !string.IsNullOrEmpty(Dir); } }

        static StreamWriter _writer;
        static bool _initTried;

        sealed class Target
        {
            public int Order;
            public Transform T;
            public CollectionWindow.CellFade Fade;
            public string Cell;
            public float TargetY;
            public float StartY;
        }

        sealed class Group
        {
            public string Scenario;
            public double T0;
            public double Deadline;
            public int Frames;
            public readonly List<Target> Targets = new List<Target>();
            public readonly StringBuilder Lines = new StringBuilder();
        }

        static readonly List<Group> _groups = new List<Group>();
        static GameObject _pumpGo;

        static string N(double v) { return v.ToString("0.######", CultureInfo.InvariantCulture); }
        static string F(float v) { return v.ToString("0.######", CultureInfo.InvariantCulture); }

        static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c < ' ') sb.Append(' ');
                else sb.Append(c);
            }
            return sb.ToString();
        }

        static void WriteLine(string line)
        {
            if (_writer == null) return;
            try { _writer.WriteLine(line); } catch { }
        }

        static void Ensure()
        {
            if (!Enabled || _initTried) return;
            _initTried = true;
            try
            {
                Directory.CreateDirectory(Dir);
                _writer = new StreamWriter(Path.Combine(Dir, "shell_trace.jsonl"), false, new UTF8Encoding(false));
                _writer.AutoFlush = true;
                WriteLine("{\"kind\":\"meta\",\"schema\":\"" + Schema + "\",\"side\":\"replica\",\"unity\":\"" + Esc(Application.unityVersion)
                    + "\",\"screen\":\"" + Screen.width + "x" + Screen.height + "\",\"targetFps\":" + Application.targetFrameRate
                    + ",\"vsync\":" + (QualitySettings.vSyncCount > 0 ? "true" : "false") + "}");
                _pumpGo = new GameObject("~ShellTracePump");
                UnityEngine.Object.DontDestroyOnLoad(_pumpGo);
                _pumpGo.AddComponent<ShellTracePump>();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ShellTraceProbe] 初始化失败（遥测关闭，不影响游戏）：" + e.Message);
                _writer = null;
            }
        }

        static double NowSec() { return (double)Time.realtimeSinceStartup; }

        /// <summary>打一个外部可读的标记（事件对齐用）。</summary>
        public static void Marker(string name, string detail = "")
        {
            Ensure();
            if (_writer == null) return;
            WriteLine("{\"kind\":\"marker\",\"name\":\"" + Esc(name) + "\",\"detail\":\"" + Esc(detail)
                + "\",\"t_ms\":" + N(NowSec() * 1000.0) + ",\"frame\":" + Time.frameCount + "}");
        }

        /// <summary>
        /// 注册一格卡牌入场采样。必须在该格 BuildCardAnimateInTween 刚返回后调用：
        /// 此刻 localPosition.y = 终位 + 200，alpha = 0，DOTween 尚未推进第一帧。
        /// </summary>
        public static void RegisterCardMotion(string scenario, int order, Transform cellT, CollectionWindow.CellFade fade)
        {
            if (!Enabled) return;
            Ensure();
            if (_writer == null || cellT == null || fade == null) return;
            double now = NowSec();
            Group g = null;
            for (int i = _groups.Count - 1; i >= 0; i--)
                if (_groups[i].Scenario == scenario) { g = _groups[i]; break; }
            if (g == null)
            {
                g = new Group { Scenario = scenario, T0 = now };
                _groups.Add(g);
                WriteLine("{\"kind\":\"trigger\",\"scenario\":\"" + Esc(scenario) + "\",\"t_ms\":" + N(now * 1000.0) + ",\"frame\":" + Time.frameCount + "}");
            }
            var t = new Target { Order = order, T = cellT, Fade = fade, Cell = cellT.name, StartY = cellT.localPosition.y };
            // 会话439：复刻 cellT.localPosition 是世界单位；CardAnimateRise=200 是设计 px，须经 LayoutSpace.Px 换算。
            t.TargetY = t.StartY - LayoutSpace.Px(CollectionWindow.CardAnimateRise);   // 初始位 = 终位 + 200 设计px（= 1.851852 世界单位）
            g.Targets.Add(t);
            double end = g.T0 + order * (double)CollectionWindow.CardAnimateDelayStep + CollectionWindow.CardAnimateDuration + 0.25;
            if (end > g.Deadline) g.Deadline = end;
        }

        /// <summary>由隐藏 pump 的 LateUpdate 每帧调。</summary>
        internal static void Tick()
        {
            if (_groups.Count == 0 || _writer == null) return;
            double now = NowSec();
            for (int gi = _groups.Count - 1; gi >= 0; gi--)
            {
                Group g = _groups[gi];
                int frame = Time.frameCount;
                double tms = (now - g.T0) * 1000.0;
                for (int i = 0; i < g.Targets.Count; i++)
                {
                    Target t = g.Targets[i];
                    if (t.T == null || t.Fade == null) continue;
                    Vector3 lp = t.T.localPosition;
                    float a = t.Fade.Alpha;
                    float cg = t.Fade.cg != null ? t.Fade.cg.alpha : -1f;
                    float card = t.Fade.card != null ? t.Fade.card.Alpha : -1f;
                    float bar = t.Fade.bars != null && t.Fade.bars.Length > 0 && t.Fade.bars[0] != null ? t.Fade.bars[0].Tint.a : -1f;
                    float lab = t.Fade.labels != null && t.Fade.labels.Length > 0 && t.Fade.labels[0] != null ? t.Fade.labels[0].color.a : -1f;
                    g.Lines.Append("{\"kind\":\"sample\",\"scenario\":\"").Append(Esc(g.Scenario))
                        .Append("\",\"target\":").Append(t.Order)
                        .Append(",\"cell\":\"").Append(Esc(t.Cell)).Append('"')
                        .Append(",\"t_ms\":").Append(N(tms))
                        .Append(",\"frame\":").Append(frame)
                        .Append(",\"dt_ms\":").Append(F(Time.unscaledDeltaTime * 1000f))
                        .Append(",\"scaled_dt_ms\":").Append(F(Time.deltaTime * 1000f))
                        .Append(",\"app_time_s\":").Append(N((double)Time.time))
                        .Append(",\"x\":").Append(F(lp.x))
                        .Append(",\"y\":").Append(F(lp.y))
                        .Append(",\"start_y\":").Append(F(t.StartY))
                        .Append(",\"target_y\":").Append(F(t.TargetY))
                        .Append(",\"alpha\":").Append(F(a))
                        .Append(",\"cg_alpha\":").Append(F(cg))
                        .Append(",\"card_alpha\":").Append(F(card))
                        .Append(",\"bar_alpha\":").Append(F(bar))
                        .Append(",\"label_alpha\":").Append(F(lab))
                        .Append(",\"scale\":").Append(F(t.T.localScale.x))
                        .Append("}\n");
                }
                g.Frames++;
                if (now >= g.Deadline)
                {
                    try
                    {
                        _writer.Write(g.Lines.ToString());
                        _writer.Flush();
                    }
                    catch { }
                    g.Lines.Length = 0;
                    WriteLine("{\"kind\":\"group_done\",\"scenario\":\"" + Esc(g.Scenario) + "\",\"targets\":" + g.Targets.Count
                        + ",\"frames\":" + g.Frames + ",\"t_ms\":" + N(tms) + ",\"frame\":" + frame + "}");
                    _groups.RemoveAt(gi);
                }
            }
        }

        public static void Flush()
        {
            if (_writer == null) return;
            for (int gi = 0; gi < _groups.Count; gi++)
            {
                try { _writer.Write(_groups[gi].Lines.ToString()); } catch { }
                _groups[gi].Lines.Length = 0;
            }
            try { _writer.Flush(); } catch { }
        }
    }

    /// <summary>隐藏采样泵：只在 ShellTraceProbe 启用后创建。</summary>
    public sealed class ShellTracePump : MonoBehaviour
    {
        void LateUpdate() { ShellTraceProbe.Tick(); }
        void OnApplicationQuit() { ShellTraceProbe.Flush(); }
    }
}
