// UnityJsonShim.cs — ownerprobe 自带「Unity JsonUtility 兼容」反序列化层（会话484）
//
// 为什么不用 System.Text.Json 直接反序列化：
//   Unity 的 JsonUtility 不是「通用 JSON 映射器」，而是「把 JSON 灌进 Unity 序列化对象图」：
//     ① 只有 public 实例字段（或 [SerializeField] 私有字段）参与；属性 / static / readonly / const / [NonSerialized] 不参与；
//     ② 缺席的 [Serializable] 类字段会被【物化成非 null 的默认实例】（可递归），缺席的数组字段保持 null；
//        缺键字段保留默认构造 / 字段初值（如 `public int whileInPlayAnim = -1;` 缺键仍是 -1）；
//     ③ 声明类型没有 [Serializable] 的类字段被【整列忽略】—— JSON 里有值也不填、也不物化（B123 首跑 abilityHeal 实证）；
//     ④ 只看字段名（大小写敏感），多余键忽略；枚举按整数；float/double 用不变文化解析。
//   System.Text.Json 默认：缺嵌套对象 = null、缺字段 = 类型默认（抹掉字段初值）、无 [Serializable] 照样填 ⇒ 与 Unity 不同。
//   本文件用反射 + JsonDocument 按上面口径自己灌对象图；⛔ 不改产品源码、不抄产品 DTO 形状（对任何 [Serializable] DTO 通用）。
//
// ⚠️ 本层是「按实证行为复刻」不是 Unity 本体：覆盖范围与已知未证边界见 README.md「桩边界 / 与 Unity 可能差异」。
//    开启环境变量 OWNERPROBE_DIAG=1 时，遇到「类型不匹配而跳过」「整数字段给了小数」等边界会记诊断，结尾打印。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEngine; // 只取 [SerializeField] 特性（本工具自带桩）

namespace OwnerProbeHost
{
    public static class UnityJson
    {
        // ---------------- 诊断（OWNERPROBE_DIAG=1 时生效） ----------------
        public static bool Trace = false;
        public static long DiagObjects, DiagFieldsSet, DiagMaterialized, DiagLenientNumbers, DiagMismatch, DiagNullTreatedAsMaterialized;
        static readonly HashSet<string> DiagSeen = new HashSet<string>();
        public static readonly List<string> Diagnostics = new List<string>();
        static void Note(string s)
        {
            if (!Trace) return;
            if (DiagSeen.Add(s)) Diagnostics.Add(s);
        }
        public static void ResetDiagnostics()
        {
            DiagObjects = DiagFieldsSet = DiagMaterialized = DiagLenientNumbers = DiagMismatch = DiagNullTreatedAsMaterialized = 0;
            DiagSeen.Clear(); Diagnostics.Clear();
        }
        public static string DiagnosticsSummary()
        {
            return "objects=" + DiagObjects + " fieldsSet=" + DiagFieldsSet + " materialized=" + DiagMaterialized
                 + " lenientNumbers=" + DiagLenientNumbers + " mismatches=" + DiagMismatch + " nullMaterialized=" + DiagNullTreatedAsMaterialized
                 + " notes=" + Diagnostics.Count;
        }

        // ---------------- 类型分类 ----------------
        public enum Kind
        {
            Unsupported, Bool, SByte, Byte, Int16, UInt16, Int32, UInt32, Int64, UInt64, Single, Double, Char, String, Enum, Array, List, Object
        }

        public sealed class TInfo
        {
            public Kind Kind;
            public Type EnumUnderlying;
            public TInfo Elem;      // Array / List 的元素类型信息
        }

        sealed class FieldPlan
        {
            public FieldInfo Field;
            public string Name;
            public TInfo Info;
            public bool IsValueType;
        }

        sealed class TypePlan
        {
            public FieldPlan[] Fields;
        }

        static readonly Dictionary<Type, TypePlan> _plans = new Dictionary<Type, TypePlan>();
        static readonly object _lock = new object();
        static readonly object Missing = new object();

        static bool HasSerializableAttribute(Type t)
        {
            if (t == null || t.IsAbstract || t.IsInterface || t.IsPrimitive || t.IsEnum || t.IsArray) return false;
            if (t == typeof(string) || t == typeof(decimal) || t == typeof(DateTime) || t == typeof(object)) return false;
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>)) return false;
            // Unity 只认显式 [Serializable]（System.SerializableAttribute；Inherited=false）
            return t.IsDefined(typeof(SerializableAttribute), false);
        }

        static TInfo Classify(Type t)
        {
            var info = new TInfo();
            if (t == typeof(bool)) { info.Kind = Kind.Bool; return info; }
            if (t == typeof(sbyte)) { info.Kind = Kind.SByte; return info; }
            if (t == typeof(byte)) { info.Kind = Kind.Byte; return info; }
            if (t == typeof(short)) { info.Kind = Kind.Int16; return info; }
            if (t == typeof(ushort)) { info.Kind = Kind.UInt16; return info; }
            if (t == typeof(int)) { info.Kind = Kind.Int32; return info; }
            if (t == typeof(uint)) { info.Kind = Kind.UInt32; return info; }
            if (t == typeof(long)) { info.Kind = Kind.Int64; return info; }
            if (t == typeof(ulong)) { info.Kind = Kind.UInt64; return info; }
            if (t == typeof(float)) { info.Kind = Kind.Single; return info; }
            if (t == typeof(double)) { info.Kind = Kind.Double; return info; }
            if (t == typeof(char)) { info.Kind = Kind.Char; return info; }
            if (t == typeof(string)) { info.Kind = Kind.String; return info; }
            if (t.IsEnum)
            {
                info.Kind = Kind.Enum;
                info.EnumUnderlying = Enum.GetUnderlyingType(t);
                return info;
            }
            if (t.IsArray)
            {
                if (t.GetArrayRank() != 1) return info;                 // Unity 不支持多维/jagged
                var et = t.GetElementType();
                if (et == null || et.IsArray) return info;
                var ei = Classify(et);
                if (ei.Kind == Kind.Unsupported || ei.Kind == Kind.Array || ei.Kind == Kind.List) return info;
                info.Kind = Kind.Array; info.Elem = ei; return info;
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>))
            {
                var et = t.GetGenericArguments()[0];
                if (et.IsArray) return info;
                var ei = Classify(et);
                if (ei.Kind == Kind.Unsupported || ei.Kind == Kind.Array || ei.Kind == Kind.List) return info;
                info.Kind = Kind.List; info.Elem = ei; return info;
            }
            if ((t.IsClass || t.IsValueType) && HasSerializableAttribute(t))
            {
                info.Kind = Kind.Object; return info;
            }
            return info; // Unsupported
        }

        static TypePlan GetPlan(Type type)
        {
            TypePlan plan;
            lock (_lock)
            {
                if (_plans.TryGetValue(type, out plan)) return plan;
            }
            var list = new List<FieldPlan>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            // 派生类字段优先（同名隐藏基类字段时以派生为准）；Unity 会序列化基类 public 字段
            for (var cur = type; cur != null && cur != typeof(object) && cur != typeof(ValueType); cur = cur.BaseType)
            {
                var fields = cur.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < fields.Length; i++)
                {
                    var f = fields[i];
                    if (f.IsStatic || f.IsLiteral || f.IsInitOnly) continue;
                    if (f.IsDefined(typeof(NonSerializedAttribute), false)) continue;
                    if (f.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue;
                    if (!f.IsPublic && !f.IsDefined(typeof(SerializeField), false)) continue;
                    if (seen.Contains(f.Name)) continue;
                    var info = Classify(f.FieldType);
                    if (info.Kind == Kind.Unsupported) continue;          // 与 Unity 一致：不参与序列化（不填、不物化）
                    seen.Add(f.Name);
                    list.Add(new FieldPlan { Field = f, Name = f.Name, Info = info, IsValueType = f.FieldType.IsValueType });
                }
            }
            plan = new TypePlan { Fields = list.ToArray() };
            lock (_lock) { _plans[type] = plan; }
            return plan;
        }

        static object CreateInstance(Type t)
        {
            if (t.IsValueType) return Activator.CreateInstance(t);
            try { return Activator.CreateInstance(t, true); }
            catch (MissingMethodException) { return RuntimeHelpers.GetUninitializedObject(t); }
        }

        // ---------------- 入口 ----------------
        public static T FromJson<T>(string json)
        {
            object o = FromJson(json, typeof(T));
            return o == null ? default(T) : (T)o;
        }

        public static object FromJson(string json, Type type)
        {
            if (json == null) throw new ArgumentNullException("json");
            if (type == null) throw new ArgumentNullException("type");
            var opts = new JsonDocumentOptions { MaxDepth = 256, AllowTrailingCommas = false, CommentHandling = JsonCommentHandling.Disallow };
            using (var doc = JsonDocument.Parse(json, opts))
            {
                return ReadRoot(type, doc.RootElement);
            }
        }

        public static void FromJsonOverwrite(string json, object objectToOverwrite)
        {
            if (objectToOverwrite == null) throw new ArgumentNullException("objectToOverwrite");
            if (json == null) throw new ArgumentNullException("json");
            var opts = new JsonDocumentOptions { MaxDepth = 256, AllowTrailingCommas = false, CommentHandling = JsonCommentHandling.Disallow };
            using (var doc = JsonDocument.Parse(json, opts))
            {
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object) throw new ArgumentException("JSON must represent an object type.");
                var t = objectToOverwrite.GetType();
                PopulateFields(t, objectToOverwrite, true, root);
            }
        }

        static object ReadRoot(Type type, JsonElement root)
        {
            if (root.ValueKind == JsonValueKind.Null)
                return type.IsValueType ? CreateInstance(type) : null;
            var info = Classify(type);
            if (info.Kind == Kind.Object)
            {
                if (root.ValueKind != JsonValueKind.Object)
                {
                    Note("root: expected object for " + type.Name + " got " + root.ValueKind);
                    return CreateInstance(type);
                }
                object inst = CreateInstance(type);
                PopulateFields(type, inst, true, root);
                return inst;
            }
            // 顶层非对象（Unity 只支持对象；这里宽限给数组/原始类型，仅便捷）
            object leaf = ReadLeafValue(info, type, root, null);
            return ReferenceEquals(leaf, Missing) ? (type.IsValueType ? CreateInstance(type) : null) : leaf;
        }

        // ---------------- 对象填充 ----------------
        // hasObj=false ⇒ 「空对象」语义：所有字段走缺席分支（字段初值保留；[Serializable] 类字段被物化）。
        static void PopulateFields(Type type, object instance, bool hasObj, JsonElement obj)
        {
            var plan = GetPlan(type);
            DiagObjects++;
            for (int k = 0; k < plan.Fields.Length; k++)
            {
                var pf = plan.Fields[k];
                JsonElement jv;
                bool present = false;
                if (hasObj)
                {
                    try { present = obj.TryGetProperty(pf.Name, out jv); }
                    catch (InvalidOperationException) { present = false; jv = default; }
                }
                else jv = default;
                if (present)
                {
                    if (jv.ValueKind == JsonValueKind.Null) { ApplyNull(instance, pf); continue; }
                    object val = ReadLeafValue(pf.Info, pf.Field.FieldType, jv, SafeGet(pf.Field, instance));
                    if (!ReferenceEquals(val, Missing))
                    {
                        pf.Field.SetValue(instance, val);
                        DiagFieldsSet++;
                    }
                }
                else
                {
                    ApplyMissing(instance, pf);
                }
            }
        }

        static object SafeGet(FieldInfo f, object instance)
        {
            try { return f.GetValue(instance); } catch { return null; }
        }

        // 缺席字段：只有 [Serializable] 类/结构体会被物化 / 递归补全；其余保持默认构造后的值（含字段初值）。
        static void ApplyMissing(object instance, FieldPlan pf)
        {
            if (pf.Info.Kind != Kind.Object) return;
            if (pf.IsValueType)
            {
                object boxed = pf.Field.GetValue(instance);
                PopulateFields(pf.Field.FieldType, boxed, false, default);
                pf.Field.SetValue(instance, boxed);
            }
            else
            {
                object cur = pf.Field.GetValue(instance);
                if (cur == null)
                {
                    object inst = CreateInstance(pf.Field.FieldType);
                    PopulateFields(pf.Field.FieldType, inst, false, default);
                    pf.Field.SetValue(instance, inst);
                    DiagMaterialized++;
                }
                else
                {
                    // 字段初值给了非 null 实例：保留它，并对其内部缺席的 [Serializable] 类字段同样递归补全
                    PopulateFields(pf.Field.FieldType, cur, false, default);
                }
            }
        }

        // JSON 显式 null：string → null；[Serializable] 类 → 同缺席（物化默认实例，Unity 序列化不支持 null 对象）；
        // 数组/List → null；原始类型/结构体 → 保持默认（不改写）。
        static void ApplyNull(object instance, FieldPlan pf)
        {
            switch (pf.Info.Kind)
            {
                case Kind.String:
                    pf.Field.SetValue(instance, null);
                    break;
                case Kind.Array:
                case Kind.List:
                    if (!pf.IsValueType) pf.Field.SetValue(instance, null);
                    break;
                case Kind.Object:
                    DiagNullTreatedAsMaterialized++;
                    Note("null: object field " + pf.Field.DeclaringType.Name + "." + pf.Name + " (" + pf.Field.FieldType.Name + ") treated as missing→materialized");
                    ApplyMissing(instance, pf);
                    break;
                default:
                    break;
            }
        }

        // ---------------- 值读取 ----------------
        static object ReadLeafValue(TInfo info, Type declaredType, JsonElement jv, object existing)
        {
            switch (info.Kind)
            {
                case Kind.Object:
                    return ReadObjectValue(info, declaredType, jv, existing);
                case Kind.Array:
                    {
                        if (jv.ValueKind != JsonValueKind.Array) { Mismatch(declaredType, jv); return Missing; }
                        int n = jv.GetArrayLength();
                        var elemType = declaredType.GetElementType();
                        var arr = Array.CreateInstance(elemType, n);
                        int i = 0;
                        foreach (var e in jv.EnumerateArray())
                        {
                            object ev = ReadElem(info.Elem, elemType, e);
                            if (!ReferenceEquals(ev, Missing)) arr.SetValue(ev, i);
                            i++;
                        }
                        return arr;
                    }
                case Kind.List:
                    {
                        if (jv.ValueKind != JsonValueKind.Array) { Mismatch(declaredType, jv); return Missing; }
                        var elemType = declaredType.GetGenericArguments()[0];
                        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elemType));
                        foreach (var e in jv.EnumerateArray())
                        {
                            object ev = ReadElem(info.Elem, elemType, e);
                            if (ReferenceEquals(ev, Missing)) ev = elemType.IsValueType ? Activator.CreateInstance(elemType) : null;
                            list.Add(ev);
                        }
                        return list;
                    }
                default:
                    return ParsePrimitive(info, declaredType, jv);
            }
        }

        static object ReadObjectValue(TInfo info, Type declaredType, JsonElement jv, object existing)
        {
            object inst = existing;
            if (inst == null) inst = CreateInstance(declaredType);
            if (jv.ValueKind == JsonValueKind.Object)
            {
                PopulateFields(declaredType, inst, true, jv);
            }
            else
            {
                Mismatch(declaredType, jv);
                // 非对象 token 灌给 [Serializable] 类字段：物化默认实例（并递归补全），不保留半旧状态
                inst = CreateInstance(declaredType);
                PopulateFields(declaredType, inst, false, default);
            }
            return inst;
        }

        static object ReadElem(TInfo info, Type et, JsonElement e)
        {
            if (e.ValueKind == JsonValueKind.Null)
            {
                if (info.Kind == Kind.Object)
                {
                    object inst = CreateInstance(et);
                    PopulateFields(et, inst, false, default);
                    DiagMaterialized++;
                    return inst;
                }
                if (info.Kind == Kind.String) return null;
                return Missing; // 原始类型 / 结构体：数组已零初始化
            }
            return ReadLeafValue(info, et, e, null);
        }

        static void Mismatch(Type t, JsonElement jv)
        {
            DiagMismatch++;
            Note("mismatch: " + t.Name + " ← JSON " + jv.ValueKind);
        }

        static bool TryIntegral(JsonElement jv, out long v)
        {
            v = 0;
            if (jv.ValueKind != JsonValueKind.Number) return false;
            if (jv.TryGetInt64(out v)) return true;
            double d;
            if (jv.TryGetDouble(out d) && !double.IsNaN(d) && !double.IsInfinity(d) && Math.Floor(d) == d && d >= -9.2233720368547758E18 && d < 9.2233720368547758E18)
            {
                v = (long)d;
                DiagLenientNumbers++;
                return true;
            }
            return false;
        }

        static bool TryUnsigned(JsonElement jv, out ulong v)
        {
            v = 0;
            if (jv.ValueKind != JsonValueKind.Number) return false;
            if (jv.TryGetUInt64(out v)) return true;
            double d;
            if (jv.TryGetDouble(out d) && !double.IsNaN(d) && !double.IsInfinity(d) && Math.Floor(d) == d && d >= 0 && d < 1.8446744073709552E19)
            {
                v = (ulong)d;
                DiagLenientNumbers++;
                return true;
            }
            return false;
        }

        static object ParsePrimitive(TInfo info, Type declaredType, JsonElement jv)
        {
            switch (info.Kind)
            {
                case Kind.Bool:
                    if (jv.ValueKind == JsonValueKind.True) return true;
                    if (jv.ValueKind == JsonValueKind.False) return false;
                    if (jv.ValueKind == JsonValueKind.Number)
                    {
                        long n; if (TryIntegral(jv, out n)) { DiagLenientNumbers++; return n != 0; }
                    }
                    if (jv.ValueKind == JsonValueKind.String)
                    {
                        var s = jv.GetString();
                        if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) { DiagLenientNumbers++; return true; }
                        if (string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) { DiagLenientNumbers++; return false; }
                    }
                    Mismatch(declaredType, jv); return Missing;
                case Kind.SByte:
                    { long n; if (TryIntegral(jv, out n) && n >= sbyte.MinValue && n <= sbyte.MaxValue) return (sbyte)n; Mismatch(declaredType, jv); return Missing; }
                case Kind.Byte:
                    { long n; if (TryIntegral(jv, out n) && n >= byte.MinValue && n <= byte.MaxValue) return (byte)n; Mismatch(declaredType, jv); return Missing; }
                case Kind.Int16:
                    { long n; if (TryIntegral(jv, out n) && n >= short.MinValue && n <= short.MaxValue) return (short)n; Mismatch(declaredType, jv); return Missing; }
                case Kind.UInt16:
                    { long n; if (TryIntegral(jv, out n) && n >= ushort.MinValue && n <= ushort.MaxValue) return (ushort)n; Mismatch(declaredType, jv); return Missing; }
                case Kind.Int32:
                    { long n; if (TryIntegral(jv, out n) && n >= int.MinValue && n <= int.MaxValue) return (int)n; Mismatch(declaredType, jv); return Missing; }
                case Kind.UInt32:
                    { ulong n; if (TryUnsigned(jv, out n) && n <= uint.MaxValue) return (uint)n; Mismatch(declaredType, jv); return Missing; }
                case Kind.Int64:
                    { long n; if (TryIntegral(jv, out n)) return n; Mismatch(declaredType, jv); return Missing; }
                case Kind.UInt64:
                    { ulong n; if (TryUnsigned(jv, out n)) return n; Mismatch(declaredType, jv); return Missing; }
                case Kind.Single:
                    if (jv.ValueKind != JsonValueKind.Number) { Mismatch(declaredType, jv); return Missing; }
                    { float f; if (jv.TryGetSingle(out f)) return f; double d; if (jv.TryGetDouble(out d)) { DiagLenientNumbers++; return (float)d; } Mismatch(declaredType, jv); return Missing; }
                case Kind.Double:
                    if (jv.ValueKind != JsonValueKind.Number) { Mismatch(declaredType, jv); return Missing; }
                    { double d; if (jv.TryGetDouble(out d)) return d; Mismatch(declaredType, jv); return Missing; }
                case Kind.Char:
                    if (jv.ValueKind == JsonValueKind.String) { var s = jv.GetString(); if (s != null && s.Length == 1) return s[0]; }
                    if (jv.ValueKind == JsonValueKind.Number) { long n; if (TryIntegral(jv, out n) && n >= 0 && n <= 65535) return (char)n; }
                    Mismatch(declaredType, jv); return Missing;
                case Kind.String:
                    if (jv.ValueKind == JsonValueKind.String) return jv.GetString();
                    Mismatch(declaredType, jv);
                    return Missing; // 非字符串 token 不硬转（Unity 对 string 字段的容错口径未证；记诊断）
                case Kind.Enum:
                    {
                        var ut = info.EnumUnderlying;
                        object num = ReadUnderlying(ut, jv);
                        if (num == null) { Mismatch(declaredType, jv); return Missing; }
                        return Enum.ToObject(declaredType, num);
                    }
                default:
                    Mismatch(declaredType, jv); return Missing;
            }
        }

        static object ReadUnderlying(Type ut, JsonElement jv)
        {
            if (ut == typeof(int)) { long n; if (TryIntegral(jv, out n) && n >= int.MinValue && n <= int.MaxValue) return (int)n; return null; }
            if (ut == typeof(uint)) { ulong n; if (TryUnsigned(jv, out n) && n <= uint.MaxValue) return (uint)n; return null; }
            if (ut == typeof(short)) { long n; if (TryIntegral(jv, out n) && n >= short.MinValue && n <= short.MaxValue) return (short)n; return null; }
            if (ut == typeof(ushort)) { long n; if (TryIntegral(jv, out n) && n >= ushort.MinValue && n <= ushort.MaxValue) return (ushort)n; return null; }
            if (ut == typeof(byte)) { long n; if (TryIntegral(jv, out n) && n >= byte.MinValue && n <= byte.MaxValue) return (byte)n; return null; }
            if (ut == typeof(sbyte)) { long n; if (TryIntegral(jv, out n) && n >= sbyte.MinValue && n <= sbyte.MaxValue) return (sbyte)n; return null; }
            if (ut == typeof(long)) { long n; if (TryIntegral(jv, out n)) return n; return null; }
            if (ut == typeof(ulong)) { ulong n; if (TryUnsigned(jv, out n)) return n; return null; }
            return null;
        }

        // ---------------- ToJson（次要；产品 DTO 只读回写几乎不用） ----------------
        static readonly JsonSerializerOptions ToJsonOpt = new JsonSerializerOptions
        {
            IncludeFields = true,
            PropertyNameCaseInsensitive = false,
        };

        public static string ToJson(object obj, bool prettyPrint = false)
        {
            if (obj == null) return "{}";
            var opt = prettyPrint ? new JsonSerializerOptions(ToJsonOpt) { WriteIndented = true } : ToJsonOpt;
            return JsonSerializer.Serialize(obj, obj.GetType(), opt);
        }
    }
}
