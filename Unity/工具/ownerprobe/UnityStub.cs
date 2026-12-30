// UnityStub.cs — ownerprobe 的 UnityEngine 最小桩（会话484；独立于 Unity/工具/ruleprobe/Stub.cs，不改旧工具）
//
// 与 ruleprobe/Stub.cs 的关键区别：
//   · Debug.Log/LogError 不再是空实现 ⇒ 断言 PASS/FAIL/GAP 行与产品警告真实输出（宿主据此判红绿/汇总）；
//   · Resources.Load<TextAsset>(path) 真读盘（Unity/MyGame/Assets/RuleEngine/Resources/<path>.json）；
//   · JsonUtility 走 UnityJsonShim（按 Unity JsonUtility 实证语义灌 [Serializable] DTO，不是 System.Text.Json 默认语义）。
// ⚠️ 桩只服务「RuleEngine Core/Data + 自包含 Editor 断言」在 net8 下离屏运行；不提供渲染/场景/UnityEditor API。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OwnerProbeHost
{
    /// <summary>宿主与 UnityEngine 桩之间的桥：输出采集 + 资源根目录。</summary>
    public static class Host
    {
        public static bool Verbose;
        public static bool Quiet;          // 只留断言 Tag 行与宿主行（压掉产品普通 Log）
        public static string ResourceRoot;
        public static List<string> ResourceRoots;   // Unity Resources.Load 搜全工程所有 Resources/ 目录（不止 RuleEngine/Resources）
        static readonly object _lock = new object();
        public static readonly List<string> LogLines = new List<string>();
        public static readonly List<string> ErrorLines = new List<string>();
        public static int LineFail, LineGap, LinePass, WarnCount, ErrorCount;
        public static int PlainErrorPrinted, PlainErrorSuppressed, WarnPrinted;
        public const int MaxPlainErrorPrint = 12;   // 产品 LogError 噪声（如卡表缺键逐卡提示，Unity 侧也有 3 万+ 行）默认只放前几条；断言 FAIL/GAP 行永远全放
        static System.Diagnostics.Stopwatch _clock;

        public static void Begin()
        {
            lock (_lock) { LogLines.Clear(); ErrorLines.Clear(); LineFail = LineGap = LinePass = WarnCount = ErrorCount = 0; PlainErrorPrinted = PlainErrorSuppressed = WarnPrinted = 0; }
            _clock = System.Diagnostics.Stopwatch.StartNew();
        }

        public static void EnsureResourceRoot()
        {
            if (ResourceRoots != null) return;
            var env = Environment.GetEnvironmentVariable("OWNERPROBE_RESOURCES");
            if (!string.IsNullOrEmpty(env) && Directory.Exists(env))
            {
                ResourceRoot = Path.GetFullPath(env);
                ResourceRoots = new List<string> { ResourceRoot };   // 显式覆盖（如篡改副本测试）⇒ 只认这一个根，不回落正本
                return;
            }
            if (!string.IsNullOrEmpty(ResourceRoot) && Directory.Exists(ResourceRoot))
            {
                // Program --resources：只认这一个根
                ResourceRoots = new List<string> { Path.GetFullPath(ResourceRoot) };
                return;
            }
            // 从程序集位置往上找 ownerprobe.csproj：bin/Debug/net8.0 → 工具目录
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 12 && dir != null; i++, dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, "ownerprobe.csproj")))
                {
                    var toolDir = dir.FullName;
                    var cand = Path.GetFullPath(Path.Combine(toolDir, "..", "..", "MyGame", "Assets", "RuleEngine", "Resources"));
                    if (Directory.Exists(cand)) { ResourceRoot = cand; BuildRoots(cand); return; }
                }
            }
            var env2 = Environment.GetEnvironmentVariable("OWNERPROBE_TOOL_DIR");
            if (!string.IsNullOrEmpty(env2))
            {
                var cand = Path.GetFullPath(Path.Combine(env2, "..", "..", "MyGame", "Assets", "RuleEngine", "Resources"));
                if (Directory.Exists(cand)) { ResourceRoot = cand; BuildRoots(cand); return; }
            }
            throw new DirectoryNotFoundException("ownerprobe: 找不到 RuleEngine/Resources；请设 OWNERPROBE_RESOURCES=<绝对路径>");
        }

        // 与 Unity 一致：Resources.Load 认「全工程任意名为 Resources 的目录」。按 RuleEngine/Resources 优先，再扫 Assets/*/Resources、Assets/Resources。
        static void BuildRoots(string ruleEngineResources)
        {
            var roots = new List<string>();
            roots.Add(ruleEngineResources);
            try
            {
                var reDir = new DirectoryInfo(ruleEngineResources);
                var assetsRoot = reDir.Parent != null && reDir.Parent.Parent != null ? reDir.Parent.Parent.FullName : null;
                if (assetsRoot != null)
                {
                    var top = Path.Combine(assetsRoot, "Resources");
                    if (Directory.Exists(top) && !roots.Contains(top)) roots.Add(top);
                    foreach (var sub in Directory.GetDirectories(assetsRoot))
                    {
                        var r = Path.Combine(sub, "Resources");
                        if (Directory.Exists(r) && !roots.Contains(r)) roots.Add(r);
                    }
                }
            }
            catch { /* 扫描失败不影响主根 */ }
            ResourceRoots = roots;
        }

        static bool IsAssertTagLine(string line)
        {
            return line.StartsWith("[", StringComparison.Ordinal) && line.IndexOf(']') > 1;
        }

        public static void OnLog(string level, string msg, Exception ex = null)
        {
            if (msg == null) msg = "null";
            if (ex != null) msg = msg + "\n" + ex;
            lock (_lock)
            {
                if (level == "LOG")
                {
                    LogLines.Add(msg);
                    if (msg.IndexOf(" PASS ", StringComparison.Ordinal) >= 0) LinePass++;
                    if (msg.IndexOf(" FAIL ", StringComparison.Ordinal) >= 0) LineFail++;
                    if (msg.IndexOf(" GAP ", StringComparison.Ordinal) >= 0) LineGap++;
                    bool isSummary = msg.IndexOf("TOTAL", StringComparison.Ordinal) >= 0 || msg.IndexOf("FAIL=", StringComparison.Ordinal) >= 0;
                    bool print = Verbose || (!Quiet && msg.IndexOf(" PASS ", StringComparison.Ordinal) < 0) || isSummary || (Quiet && IsAssertTagLine(msg) && !msg.Contains(" PASS "));
                    if (print) Console.Out.WriteLine(msg);
                }
                else if (level == "WARN")
                {
                    WarnCount++;
                    if (Verbose || WarnPrinted < 40) { WarnPrinted++; Console.Error.WriteLine(msg); }
                }
                else
                {
                    ErrorLines.Add(msg);
                    ErrorCount++;
                    bool failLike = msg.IndexOf(" FAIL ", StringComparison.Ordinal) >= 0 || msg.IndexOf(" GAP ", StringComparison.Ordinal) >= 0 || msg.StartsWith("[ownerprobe]", StringComparison.Ordinal);
                    if (failLike) { if (msg.IndexOf(" FAIL ", StringComparison.Ordinal) >= 0) LineFail++; if (msg.IndexOf(" GAP ", StringComparison.Ordinal) >= 0) LineGap++; Console.Error.WriteLine(msg); }
                    else if (Verbose || PlainErrorPrinted < MaxPlainErrorPrint) { PlainErrorPrinted++; Console.Error.WriteLine(msg); }
                    else PlainErrorSuppressed++;
                }
            }
        }

        public static void RecordException(Exception e)
        {
            lock (_lock) { ErrorLines.Add("EXCEPTION " + e); ErrorCount++; }
        }
    }
}

namespace UnityEngine
{
    public static class Debug
    {
        public static void Log(object m) { OwnerProbeHost.Host.OnLog("LOG", m == null ? "null" : m.ToString()); }
        public static void LogWarning(object m) { OwnerProbeHost.Host.OnLog("WARN", m == null ? "null" : m.ToString()); }
        public static void LogError(object m) { OwnerProbeHost.Host.OnLog("ERROR", m == null ? "null" : m.ToString()); }
        public static void LogException(Exception e) { OwnerProbeHost.Host.OnLog("ERROR", "[Exception] " + (e == null ? "null" : e.ToString())); }
        public static void LogFormat(string fmt, params object[] args) { Log(args == null || args.Length == 0 ? fmt : string.Format(fmt, args)); }
        public static void LogWarningFormat(string fmt, params object[] args) { LogWarning(args == null || args.Length == 0 ? fmt : string.Format(fmt, args)); }
        public static void LogErrorFormat(string fmt, params object[] args) { LogError(args == null || args.Length == 0 ? fmt : string.Format(fmt, args)); }
        public static void Assert(bool condition, object message = null)
        {
            if (condition) return;
            LogError(message != null ? "[Assert] " + message : "[Assert] Assertion failed");
        }
    }

    /// <summary>🔶 近似桩（非 Unity 原生 PRNG 序列）：RuleEngine 的随机流走自己的 ctx 游标（RuleCore/BattleContextRandom），
    /// 当前被测链路不依赖 UnityEngine.Random 的序列。若将来断言依赖具体数值序列，以 Unity 为准。</summary>
    public static class Random
    {
        static System.Random _r = new System.Random(12345);
        public static long Calls;   // 诊断：被测链路到底有没有碰 UnityEngine.Random（没碰 ⇒ 非原生 PRNG 序列不影响本次读数）
        public static void InitState(int seed) { Calls++; _r = new System.Random(seed); }
        public static int Range(int minInclusive, int maxExclusive)
        {
            Calls++;
            if (minInclusive == maxExclusive) return minInclusive;
            if (maxExclusive < minInclusive) { int t = minInclusive; minInclusive = maxExclusive; maxExclusive = t; }
            return _r.Next(minInclusive, maxExclusive);
        }
        public static float Range(float minInclusive, float maxInclusive)
        {
            Calls++;
            if (minInclusive == maxInclusive) return minInclusive;
            double u = _r.NextDouble();
            return (float)(minInclusive + (maxInclusive - minInclusive) * u);
        }
        public static float value { get { Calls++; return (float)_r.NextDouble(); } }
    }

    public class TextAsset
    {
        public string text;
        public string name;
        public byte[] bytes { get { return text == null ? null : Encoding.UTF8.GetBytes(text); } }
        public override string ToString() { return text; }
    }

    /// <summary>真读盘的 Resources：只认 TextAsset（产品/Core 只向 Resources 要 TextAsset 文本表）。
    /// 文件 = &lt;OWNERPROBE_RESOURCES&gt;/&lt;path&gt;.json；找不到返回 null（同 Unity 缺资源）。</summary>
    public static class Resources
    {
        static readonly Dictionary<string, TextAsset> _cache = new Dictionary<string, TextAsset>(StringComparer.Ordinal);
        public static int LoadCount;
        public static readonly List<string> LoadedNames = new List<string>();
        public static T Load<T>(string path) where T : class
        {
            if (typeof(T) != typeof(TextAsset) || string.IsNullOrEmpty(path)) return null;
            LoadCount++;
            lock (_cache)
            {
                TextAsset ta;
                if (_cache.TryGetValue(path, out ta)) return ta as T;
                OwnerProbeHost.Host.EnsureResourceRoot();
                string rel = path.Replace('\\', '/').TrimStart('/');
                if (rel.StartsWith("RuleEngine/Resources/", StringComparison.Ordinal)) rel = rel.Substring("RuleEngine/Resources/".Length);
                string file = null;
                foreach (var root in OwnerProbeHost.Host.ResourceRoots)
                {
                    var cand = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar) + ".json");
                    if (File.Exists(cand)) { file = cand; break; }
                }
                if (file == null) { _cache[path] = null; return null; }
                string txt = File.ReadAllText(file, Encoding.UTF8);
                ta = new TextAsset { text = txt, name = Path.GetFileNameWithoutExtension(file) };
                _cache[path] = ta;
                LoadedNames.Add(path + "(" + txt.Length + " chars)");
                return ta as T;
            }
        }
        public static void ClearCache() { lock (_cache) { _cache.Clear(); LoadedNames.Clear(); LoadCount = 0; } }
    }

    public static class JsonUtility
    {
        public static T FromJson<T>(string json) { return OwnerProbeHost.UnityJson.FromJson<T>(json); }
        public static object FromJson(string json, Type type) { return OwnerProbeHost.UnityJson.FromJson(json, type); }
        public static void FromJsonOverwrite(string json, object objectToOverwrite) { OwnerProbeHost.UnityJson.FromJsonOverwrite(json, objectToOverwrite); }
        public static string ToJson(object obj) { return OwnerProbeHost.UnityJson.ToJson(obj, false); }
        public static string ToJson(object obj, bool prettyPrint) { return OwnerProbeHost.UnityJson.ToJson(obj, prettyPrint); }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)]
    public class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.Field)]
    public class TooltipAttribute : Attribute { public TooltipAttribute(string tooltip) { } }
    [AttributeUsage(AttributeTargets.Field)]
    public class HeaderAttribute : Attribute { public HeaderAttribute(string header) { } }
    [AttributeUsage(AttributeTargets.Field)]
    public class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }

    [AttributeUsage(AttributeTargets.Method)]
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute() { }
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type) { }
    }

    public enum RuntimeInitializeLoadType
    {
        AfterSceneLoad = 0,
        BeforeSceneLoad = 1,
        AfterAssembliesLoaded = 2,
        BeforeSplashScreen = 3,
        SubsystemRegistration = 4,
    }
}
