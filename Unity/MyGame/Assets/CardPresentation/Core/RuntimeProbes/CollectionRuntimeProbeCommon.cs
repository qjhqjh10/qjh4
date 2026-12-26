// CollectionRuntimeProbeCommon.cs — 会话446 · B 域（收藏 / 卡牌详情 / 卡组编辑 / 奖励养成）专用探针的公共小件
//
// 只给同目录三件用：CollectionProbeMap.cs（语义键注册）、CollectionRuntimeProbeInteraction.cs（交互轨迹）、
// CollectionRuntimeProbeState.cs（领域状态/持久化）。⚠️ 不改 ShellRuntimeProbe.cs，也不进 wf-runtime-trace/1 的共享 trace。
// 本文件：① 极小的 JSON 序列化器（B 域专用输出文件用，UTF-8 无 BOM、LF、invariant 数字）；② 纯读取反射助手；
//        ③ Transform 路径助手。全部只读、不写游戏对象、不调用任何 setter / SetActive / 保存 / 奖励领取。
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
    /// <summary>B 域专用探针的 JSON 输出（Dictionary<string,object> / List / 标量；NaN/Inf ⇒ null）。</summary>
    internal static class CollectionProbeJson
    {
        public static string Serialize(object o)
        {
            var sb = new StringBuilder(512);
            Write(sb, o, 0);
            return sb.ToString();
        }

        static void Write(StringBuilder sb, object o, int depth)
        {
            if (depth > 24) { sb.Append("null"); return; }
            if (o == null) { sb.Append("null"); return; }
            if (o is string) { AppendQuoted(sb, (string)o); return; }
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
                if (float.IsNaN(f) || float.IsInfinity(f)) sb.Append("null");
                else sb.Append(f.ToString("0.######", CultureInfo.InvariantCulture));
                return;
            }
            if (o is double)
            {
                double d = (double)o;
                if (double.IsNaN(d) || double.IsInfinity(d)) sb.Append("null");
                else sb.Append(d.ToString("0.######", CultureInfo.InvariantCulture));
                return;
            }
            if (o is Enum) { AppendQuoted(sb, o.ToString()); return; }
            var map = o as IDictionary;
            if (map != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (DictionaryEntry e in map)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    AppendQuoted(sb, Convert.ToString(e.Key, CultureInfo.InvariantCulture) ?? "");
                    sb.Append(':');
                    Write(sb, e.Value, depth + 1);
                }
                sb.Append('}');
                return;
            }
            var en = o as IEnumerable;
            if (en != null)
            {
                sb.Append('[');
                bool first = true;
                foreach (object x in en)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Write(sb, x, depth + 1);
                }
                sb.Append(']');
                return;
            }
            if (o is Vector2) { var v = (Vector2)o; sb.Append('[').Append(v.x.ToString("0.######", CultureInfo.InvariantCulture)).Append(',').Append(v.y.ToString("0.######", CultureInfo.InvariantCulture)).Append(']'); return; }
            if (o is Vector3) { var v = (Vector3)o; sb.Append('[').Append(v.x.ToString("0.######", CultureInfo.InvariantCulture)).Append(',').Append(v.y.ToString("0.######", CultureInfo.InvariantCulture)).Append(',').Append(v.z.ToString("0.######", CultureInfo.InvariantCulture)).Append(']'); return; }
            AppendQuoted(sb, Convert.ToString(o, CultureInfo.InvariantCulture) ?? "");
        }

        static void AppendQuoted(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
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
            sb.Append('"');
        }
    }

    /// <summary>B 域专用探针的公共小件（env / 对象构造 / 文件哈希 / 路径）。</summary>
    internal static class CollectionProbeIo
    {
        public static string Env(string k)
        {
            try { return Environment.GetEnvironmentVariable(k); } catch { return null; }
        }

        public static string EnvOr(string k, string fallback)
        {
            string v = Env(k);
            return string.IsNullOrEmpty(v) ? fallback : v;
        }

        public static Dictionary<string, object> Obj(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            if (kv == null) return d;
            for (int i = 0; i + 1 < kv.Length; i += 2)
            {
                string k = kv[i] as string;
                if (k == null) continue;
                d[k] = kv[i + 1];
            }
            return d;
        }

        public static List<object> Arr(IEnumerable items)
        {
            var l = new List<object>();
            if (items == null) return l;
            foreach (object x in items) l.Add(x);
            return l;
        }

        public static double NowMs() { return (double)Time.realtimeSinceStartup * 1000.0; }
        public static long UtcMs() { try { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); } catch { return 0; } }
        public static string IsoNow() { return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture); }

        public static double? Dbl(double v) { return double.IsNaN(v) || double.IsInfinity(v) ? (double?)null : v; }
        public static double? Dbl(float v) { return float.IsNaN(v) || float.IsInfinity(v) ? (double?)null : (double)v; }

        public static string PathOf(Transform t)
        {
            if (t == null) return null;
            try
            {
                var parts = new List<string>(8);
                Transform cur = t;
                int guard = 0;
                while (cur != null && guard++ < 96)
                {
                    parts.Add(cur.name);
                    cur = cur.parent;
                }
                parts.Reverse();
                return string.Join("/", parts.ToArray());
            }
            catch { return null; }
        }

        /// <summary>FNV-1a 64 over raw bytes (16 hex digits)，给状态哈希/文件指纹用。</summary>
        public static string Fnv64Hex(byte[] data, int offset, int count)
        {
            ulong h = 14695981039346656037UL;
            int end = Math.Min(data.Length, offset + count);
            for (int i = offset; i < end; i++)
            {
                h ^= data[i];
                h *= 1099511628211UL;
            }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        public static string Fnv64Text(string s)
        {
            if (s == null) s = "";
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                h ^= (byte)(c & 0xFF); h *= 1099511628211UL;
                h ^= (byte)(c >> 8); h *= 1099511628211UL;
            }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        static readonly Dictionary<string, string[]> DigestCache = new Dictionary<string, string[]>(StringComparer.Ordinal);

        /// <summary>只读文件指纹：{exists,bytes,mtime_utc,fnv1a64,error}；按 (path, length, mtime) 缓存，不写盘。</summary>
        public static Dictionary<string, object> FileDigest(string path)
        {
            var d = new Dictionary<string, object>();
            if (string.IsNullOrEmpty(path)) { d["available"] = false; d["reason"] = "path_null"; return d; }
            try
            {
                var fi = new FileInfo(path);
                d["available"] = true;
                d["path"] = path;
                if (!fi.Exists) { d["exists"] = false; return d; }
                string stamp = fi.Length.ToString(CultureInfo.InvariantCulture) + "|" + fi.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture);
                string[] cached;
                if (!DigestCache.TryGetValue(path, out cached) || cached == null || cached[0] != stamp)
                {
                    string hex;
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        ulong h = 14695981039346656037UL;
                        var buf = new byte[65536];
                        int n;
                        while ((n = fs.Read(buf, 0, buf.Length)) > 0)
                            for (int i = 0; i < n; i++) { h ^= buf[i]; h *= 1099511628211UL; }
                        hex = h.ToString("x16", CultureInfo.InvariantCulture);
                    }
                    cached = new string[] { stamp, hex };
                    DigestCache[path] = cached;
                }
                d["exists"] = true;
                d["bytes"] = fi.Length;
                d["mtime_utc"] = fi.LastWriteTimeUtc.ToString("o", CultureInfo.InvariantCulture);
                d["fnv1a64"] = cached[1];
                return d;
            }
            catch (Exception e) { d["available"] = true; d["exists"] = false; d["error"] = e.GetType().Name + ": " + e.Message; return d; }
        }
    }

    /// <summary>只读反射助手（读私有字段/属性；找不到返回 null，不猜、不抛）。</summary>
    internal static class CollectionProbeReflect
    {
        static readonly BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly Dictionary<string, FieldInfo> FieldCache = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);

        public static FieldInfo FindField(Type type, string name, bool isStatic)
        {
            if (type == null || string.IsNullOrEmpty(name)) return null;
            string key = (isStatic ? "S|" : "I|") + type.FullName + "|" + name;
            FieldInfo fi;
            if (FieldCache.TryGetValue(key, out fi)) return fi;
            try
            {
                Type cur = type;
                while (cur != null)
                {
                    fi = cur.GetField(name, (isStatic ? Stat : Inst) | BindingFlags.DeclaredOnly);
                    if (fi != null) break;
                    cur = cur.BaseType;
                }
            }
            catch { fi = null; }
            FieldCache[key] = fi;
            return fi;
        }

        public static object GetField(object obj, string name)
        {
            if (obj == null) return null;
            try
            {
                var fi = FindField(obj.GetType(), name, false);
                return fi != null ? fi.GetValue(obj) : null;
            }
            catch { return null; }
        }

        public static object GetStatic(Type type, string name)
        {
            try
            {
                var fi = FindField(type, name, true);
                return fi != null ? fi.GetValue(null) : null;
            }
            catch { return null; }
        }

        public static object GetStaticProp(Type type, string name)
        {
            try
            {
                Type cur = type;
                while (cur != null)
                {
                    var pi = cur.GetProperty(name, Stat | BindingFlags.DeclaredOnly);
                    if (pi != null) return pi.GetValue(null, null);
                    cur = cur.BaseType;
                }
            }
            catch { }
            return null;
        }
    }
}
