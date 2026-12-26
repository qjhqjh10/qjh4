// GameplayProbeSupport.cs — 玩法域（E：战斗/选秀/教程/回放/音频/特效/性能）只读运行时探针的共用小工具
//
// 会话446/447 · 仅被同目录 BattleRuntimeProbe.cs / AudioRuntimeProbe.cs / PerfRuntimeProbe.cs 使用。
// 这里只有：环境变量读取、JSON 转义与序列化、限长落盘、报错去重、时间助手。**不引用任何产品状态**，
// 不调用任何会改游戏的方法；默认休眠由三个探针各自的 env 门控负责。
//
// 证据口径：探针只写「自己读到的原始值」；读不到的写 null / 记 error，绝不推测后填数。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    internal static class GameplayProbeIo
    {
        public static string Env(string key)
        {
            try { return Environment.GetEnvironmentVariable(key); } catch { return null; }
        }

        public static string CleanDir(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.Trim();
            return s.Length == 0 ? null : s;
        }

        public static int EnvInt(string key, int fallback, int min, int max)
        {
            string s = Env(key);
            if (string.IsNullOrEmpty(s)) return fallback;
            int v;
            if (!int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) return fallback;
            if (v < min) v = min;
            if (v > max) v = max;
            return v;
        }

        /// <summary>与外壳探针同口径：t_ms = Time.realtimeSinceStartup * 1000（进程单调墙钟，毫秒）。</summary>
        public static double NowMs() { return (double)Time.realtimeSinceStartup * 1000.0; }

        /// <summary>UTC 毫秒（Unix epoch）。</summary>
        public static long UtcMs() { return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }

        public static string UtcIso() { return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture); }

        /// <summary>把字符串按 JSON 规则写进 sb（不含两侧引号）。</summary>
        public static void AppendEscaped(StringBuilder sb, string s)
        {
            if (s == null) return;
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
                        if (c < 0x20 || c == '\u2028' || c == '\u2029')
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
        }

        public static string Esc(string s)
        {
            if (s == null) return "";
            var sb = new StringBuilder(s.Length + 8);
            AppendEscaped(sb, s);
            return sb.ToString();
        }

        public static string FloatText(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "null";
            return v.ToString("R", CultureInfo.InvariantCulture);
        }

        public static string FloatText(float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return "null";
            return v.ToString("R", CultureInfo.InvariantCulture);
        }

        public static double Round(double v, int digits)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return v;
            return Math.Round(v, digits, MidpointRounding.AwayFromZero);
        }

        public static string ShortEx(Exception e)
        {
            if (e == null) return "";
            return e.GetType().Name + ": " + e.Message;
        }
    }

    /// <summary>有序 JSON 对象（只在真正要写一条记录时用；逐帧热路径用 JT 流式写 StringBuilder）。</summary>
    internal sealed class JObj
    {
        readonly List<KeyValuePair<string, object>> _items = new List<KeyValuePair<string, object>>(12);
        public JObj Add(string key, object value) { _items.Add(new KeyValuePair<string, object>(key, value)); return this; }
        public List<KeyValuePair<string, object>> Items { get { return _items; } }
    }

    /// <summary>JSON 数组。</summary>
    internal sealed class JArr : List<object>
    {
        public new JArr Add(object v) { base.Add(v); return this; }
    }

    internal static class GameplayProbeJson
    {
        public static string Serialize(object v)
        {
            var sb = new StringBuilder(512);
            Write(sb, v);
            return sb.ToString();
        }

        public static void Write(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append("null"); return; }
            if (v is string) { sb.Append('"'); GameplayProbeIo.AppendEscaped(sb, (string)v); sb.Append('"'); return; }
            if (v is bool) { sb.Append(((bool)v) ? "true" : "false"); return; }
            if (v is int) { JT.AppendInt(sb, (int)v); return; }
            if (v is long) { JT.AppendLong(sb, (long)v); return; }
            if (v is float) { sb.Append(GameplayProbeIo.FloatText((float)v)); return; }
            if (v is double) { sb.Append(GameplayProbeIo.FloatText((double)v)); return; }
            if (v is JObj)
            {
                var o = (JObj)v;
                sb.Append('{');
                for (int i = 0; i < o.Items.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append('"'); GameplayProbeIo.AppendEscaped(sb, o.Items[i].Key); sb.Append("\":");
                    Write(sb, o.Items[i].Value);
                }
                sb.Append('}');
                return;
            }
            if (v is JArr)
            {
                var a = (JArr)v;
                sb.Append('[');
                for (int i = 0; i < a.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    Write(sb, a[i]);
                }
                sb.Append(']');
                return;
            }
            // 兜底：其它值一律转义成字符串（不把未识别类型静默写成假数字）
            sb.Append('"'); GameplayProbeIo.AppendEscaped(sb, Convert.ToString(v, CultureInfo.InvariantCulture)); sb.Append('"');
        }
    }

    /// <summary>
    /// 流式 JSON 文本助手（把若干 "key":value 直接追加进 StringBuilder）。
    /// 用于 BattleRuntimeProbe 每帧构建状态载荷：零 JObj / 字典分配，只有变化时才 ToString 落盘。
    /// </summary>
    internal static class JT
    {
        public static void AppendInt(StringBuilder sb, int v)
        {
            if (v == 0) { sb.Append('0'); return; }
            if (v < 0)
            {
                sb.Append('-');
                long l = -(long)v;
                AppendLong(sb, l);
                return;
            }
            int start = sb.Length;
            int x = v;
            while (x > 0) { sb.Append((char)('0' + (x % 10))); x /= 10; }
            int end = sb.Length - 1;
            while (start < end)
            {
                char t = sb[start]; sb[start] = sb[end]; sb[end] = t;
                start++; end--;
            }
        }

        public static void AppendLong(StringBuilder sb, long v)
        {
            if (v == 0) { sb.Append('0'); return; }
            if (v < 0) { sb.Append('-'); }
            // 取无符号绝对值（避免 long.MinValue 溢出）
            ulong x = v < 0 ? (ulong)(-(v + 1)) + 1UL : (ulong)v;
            int start = sb.Length;
            while (x > 0) { sb.Append((char)('0' + (int)(x % 10UL))); x /= 10UL; }
            int end = sb.Length - 1;
            while (start < end)
            {
                char t = sb[start]; sb[start] = sb[end]; sb[end] = t;
                start++; end--;
            }
        }

        public static void AppendQuoted(StringBuilder sb, string s)
        {
            if (s == null) { sb.Append("null"); return; }
            sb.Append('"'); GameplayProbeIo.AppendEscaped(sb, s); sb.Append('"');
        }

        public static void AppendBool(StringBuilder sb, bool v) { sb.Append(v ? "true" : "false"); }

        public static void AppendFloat(StringBuilder sb, float v)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) { sb.Append("null"); return; }
            sb.Append(v.ToString("R", CultureInfo.InvariantCulture));
        }

        public static void AppendDouble(StringBuilder sb, double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) { sb.Append("null"); return; }
            sb.Append(v.ToString("R", CultureInfo.InvariantCulture));
        }

        public static void Key(StringBuilder sb, ref bool first, string key)
        {
            if (!first) sb.Append(',');
            first = false;
            sb.Append('"').Append(key).Append("\":");
        }

        public static void Int(StringBuilder sb, ref bool first, string key, int v) { Key(sb, ref first, key); AppendInt(sb, v); }
        public static void Long(StringBuilder sb, ref bool first, string key, long v) { Key(sb, ref first, key); AppendLong(sb, v); }
        public static void Bool(StringBuilder sb, ref bool first, string key, bool v) { Key(sb, ref first, key); AppendBool(sb, v); }
        public static void Str(StringBuilder sb, ref bool first, string key, string v) { Key(sb, ref first, key); AppendQuoted(sb, v); }
        public static void Flt(StringBuilder sb, ref bool first, string key, float v) { Key(sb, ref first, key); AppendFloat(sb, v); }
        public static void Dbl(StringBuilder sb, ref bool first, string key, double v) { Key(sb, ref first, key); AppendDouble(sb, v); }
        public static void Null(StringBuilder sb, ref bool first, string key) { Key(sb, ref first, key); sb.Append("null"); }

        public static void BoolN(StringBuilder sb, ref bool first, string key, bool? v)
        {
            Key(sb, ref first, key);
            if (v.HasValue) AppendBool(sb, v.Value); else sb.Append("null");
        }

        public static void IntN(StringBuilder sb, ref bool first, string key, int? v)
        {
            Key(sb, ref first, key);
            if (v.HasValue) AppendInt(sb, v.Value); else sb.Append("null");
        }

        public static void FltN(StringBuilder sb, ref bool first, string key, float? v)
        {
            Key(sb, ref first, key);
            if (v.HasValue) AppendFloat(sb, v.Value); else sb.Append("null");
        }

        public static void IntArr(StringBuilder sb, ref bool first, string key, IList<int> list)
        {
            Key(sb, ref first, key);
            sb.Append('[');
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++) { if (i > 0) sb.Append(','); AppendInt(sb, list[i]); }
            }
            sb.Append(']');
        }

        public static void StrArr(StringBuilder sb, ref bool first, string key, IList<string> list)
        {
            Key(sb, ref first, key);
            sb.Append('[');
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++) { if (i > 0) sb.Append(','); AppendQuoted(sb, list[i]); }
            }
            sb.Append(']');
        }
    }

    /// <summary>去重报错：同一个 code 只往 trace 里写一次（避免每帧刷屏），另提供计数。</summary>
    internal sealed class ProbeErrorOnce
    {
        readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);
        public int Suppressed { get; private set; }
        public bool First(string code) { return _seen.Add(code ?? ""); }
    }

    /// <summary>
    /// 只追加的 UTF-8(无 BOM) 文本落盘器，带近似字节上限。打开/写入失败不抛给游戏：置 Ok=false / Broken 并保留 LastError。
    /// AutoFlush=false；调用方按帧/定时 Flush。
    /// </summary>
    internal sealed class GameplayTraceFile
    {
        StreamWriter _w;
        long _maxBytes;
        long _bytes;
        public readonly string Path;
        public string LastError { get; private set; }
        public bool Capped { get; private set; }
        public bool Broken { get; private set; }
        public bool Ok { get { return _w != null && !Broken; } }
        public long BytesWritten { get { return _bytes; } }

        public GameplayTraceFile(string path, long maxBytes)
        {
            Path = path;
            _maxBytes = maxBytes;
            try
            {
                _w = new StreamWriter(path, false, new UTF8Encoding(false));
                _w.NewLine = "\n";
                _w.AutoFlush = false;
            }
            catch (Exception e)
            {
                LastError = GameplayProbeIo.ShortEx(e);
                _w = null;
            }
        }

        public bool WriteLine(string line)
        {
            if (_w == null || Broken) return false;
            if (line == null) return false;
            try
            {
                if (_maxBytes > 0 && _bytes > 0 && _bytes + line.Length + 1 > _maxBytes)
                {
                    if (!Capped)
                    {
                        Capped = true;
                        _w.WriteLine("{\"kind\":\"error\",\"code\":\"max_bytes_reached\",\"msg\":\"trace cap reached; further records dropped\",\"limit_bytes\":" + _maxBytes + "}");
                        _w.Flush();
                    }
                    return false;
                }
                _w.WriteLine(line);
                _bytes += (long)line.Length + 1;
                return true;
            }
            catch (Exception e)
            {
                Broken = true;
                LastError = GameplayProbeIo.ShortEx(e);
                return false;
            }
        }

        public void Flush()
        {
            if (_w == null || Broken) return;
            try { _w.Flush(); } catch (Exception e) { Broken = true; LastError = GameplayProbeIo.ShortEx(e); }
        }

        public void Dispose()
        {
            if (_w == null) return;
            try { _w.Flush(); } catch { }
            try { _w.Dispose(); } catch { }
            _w = null;
        }
    }
}
