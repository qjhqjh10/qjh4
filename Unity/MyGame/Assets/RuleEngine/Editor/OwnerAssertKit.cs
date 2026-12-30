// OwnerAssertKit.cs — 会话485 · 结构化 owner 断言公共夹具（优化建议①）
//
// OwnerAssertReporter：统一 PASS/FAIL/GAP 行格式 + 末尾汇总行（ownerprobe 与 Unity 断言日志同一格式）。
// OwnerDriftMatrix  ：从 live truth CardDto 反射出全部数值/字符串叶子，逐个内存突变 → 调被测 owner 的所有权探针 →
//                     期望「不再认领（整条回落）」→ 原值还原。把过去每个 owner 手写 36–68 条漂移用例变成一行调用。
// 只供 Editor 断言；⛔ 不参与游戏逻辑、不改产品。truth 只改内存 DTO，用例间逐字段还原。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using RuleEngine;

/// <summary>断言报告器：格式与既有 B4xx 断言一致（[TAG] PASS/FAIL/GAP 行 + 汇总行）。</summary>
public sealed class OwnerAssertReporter
{
    readonly string _tag;
    int _pass, _fail, _gap;

    public OwnerAssertReporter(string tag) { _tag = string.IsNullOrEmpty(tag) ? "OWNER" : tag; }
    public int Pass { get { return _pass; } }
    public int Fail { get { return _fail; } }
    public int GapCount { get { return _gap; } }
    public int Total { get { return _pass + _fail + _gap; } }

    public bool Ok(bool cond, string name, string detail = "")
    {
        if (cond) { _pass++; Debug.Log("[" + _tag + "] PASS " + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail)); return true; }
        _fail++;
        Debug.Log("[" + _tag + "] FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
        return false;
    }

    public void Gap(string name, string detail = "")
    {
        _gap++;
        Debug.Log("[" + _tag + "] GAP " + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail));
    }

    /// <summary>跑一个场景段；段内托管异常记 FAIL（不中断其它段）。</summary>
    public void Section(string section, Action body)
    {
        try { body(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message); }
    }

    /// <summary>末尾必须调一次：打汇总行（ownerprobe 取日志最后一条 TOTAL/PASS= 汇总）。</summary>
    public void Finish()
    {
        Debug.Log("[" + _tag + "] PASS=" + _pass + " FAIL=" + _fail + " GAP=" + _gap + " TOTAL=" + (_pass + _fail + _gap));
    }
}

/// <summary>
/// 自动漂移矩阵：对 CardDto.abilities 树里的每个数值/字符串叶子逐个突变，期望 owner 拒绝认领（返回 false）。
/// 口径：只覆盖普通 abilities（ctx=normal）的 ability 头字段与 logic 字段（GtCanonAbility/GtCanonLogic 所序列化的那些类型）。
/// 不覆盖：active/alt 能力、数组元素、运行期投影对象（CardDef.*）。运行期漂移仍需各 owner 自己的负例。
/// 用法（断言里）：
///   var bad = OwnerDriftMatrix.Run("AM60", delegate { return RuleCore.&lt;Owner&gt;OwnsForTest(card); }, delegate(string path) { /* 每个用例开始前清理计数，可空 */ });
///   R.Ok(bad.Count == 0, "DRIFT.truthMatrix.allRejected", OwnerDriftMatrix.Join(bad));
/// </summary>
public static class OwnerDriftMatrix
{
    sealed class Slot
    {
        public string Path;
        public Action Apply;
        public Action Revert;
    }

    static bool IsLeaf(Type t) { return t == typeof(int) || t == typeof(long) || t == typeof(string) || t == typeof(float) || t == typeof(bool); }

    static List<Slot> Collect(object node, string prefix, List<Slot> into)
    {
        if (node == null) return into;
        var ty = node.GetType();
        if (ty.IsArray || (typeof(IEnumerable).IsAssignableFrom(ty) && ty != typeof(string))) return into; // 数组/集合不展开（v1 边界）
        foreach (var f in ty.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (f.IsStatic || f.IsInitOnly) continue;
            object val = f.GetValue(node);
            string path = prefix + "." + f.Name;
            Type ft = f.FieldType;
            if (IsLeaf(ft))
            {
                var capturedField = f; var capturedNode = node; var capturedVal = val;
                if (ft == typeof(int))
                {
                    int orig = val == null ? 0 : (int)val;
                    int mut = orig == 0 ? 1 : orig + 1;
                    into.Add(new Slot { Path = path, Apply = delegate { capturedField.SetValue(capturedNode, mut); }, Revert = delegate { capturedField.SetValue(capturedNode, orig); } });
                }
                else if (ft == typeof(long))
                {
                    long orig = val == null ? 0L : (long)val;
                    long mut = orig == 0L ? 1L : orig + 1L;
                    into.Add(new Slot { Path = path, Apply = delegate { capturedField.SetValue(capturedNode, mut); }, Revert = delegate { capturedField.SetValue(capturedNode, orig); } });
                }
                else if (ft == typeof(float))
                {
                    float orig = val == null ? 0f : (float)val;
                    float mut = orig + 0.5f;
                    into.Add(new Slot { Path = path, Apply = delegate { capturedField.SetValue(capturedNode, mut); }, Revert = delegate { capturedField.SetValue(capturedNode, orig); } });
                }
                else if (ft == typeof(bool))
                {
                    bool orig = val != null && (bool)val;
                    into.Add(new Slot { Path = path, Apply = delegate { capturedField.SetValue(capturedNode, !orig); }, Revert = delegate { capturedField.SetValue(capturedNode, orig); } });
                }
                else // string
                {
                    string orig = (string)val;
                    string mut = string.IsNullOrEmpty(orig) ? "X" : orig + "X";
                    into.Add(new Slot { Path = path, Apply = delegate { capturedField.SetValue(capturedNode, mut); }, Revert = delegate { capturedField.SetValue(capturedNode, orig); } });
                }
            }
            else if (ft.IsClass && ft.Namespace == typeof(CardAbilitiesTruth.CardDto).Namespace)
            {
                if (val == null)
                {
                    // 缺席嵌套类（反序列化未物化）：物化一个默认实例并只改其中一个叶子再撤回为 null。
                    object fresh = Activator.CreateInstance(ft);
                    var inner = new List<Slot>();
                    Collect(fresh, path, inner);
                    foreach (var s in inner)
                    {
                        var cap = s;
                        into.Add(new Slot { Path = cap.Path, Apply = delegate { f.SetValue(node, fresh); cap.Apply(); }, Revert = delegate { cap.Revert(); f.SetValue(node, null); } });
                    }
                }
                else Collect(val, path, into);
            }
        }
        return into;
    }

    /// <summary>跑自动漂移矩阵；返回「突变后 owner 仍认领」的坏用例路径列表（空 = 全部正确拒绝）。</summary>
    public static List<string> Run(string cardId, Func<bool> ownerClaims, Action<string> beforeEach = null)
    {
        var bad = new List<string>();
        var tc = CardAbilitiesTruth.Find(cardId);
        if (tc == null || tc.abilities == null) { bad.Add("(truth 缺卡)"); return bad; }
        if (!ownerClaims()) { bad.Add("(基线:突变前 owner 未认领)"); return bad; }
        var prefix = "$." + cardId + ".abilities";
        var slots = new List<Slot>();
        for (int ai = 0; ai < tc.abilities.Length; ai++)
        {
            var ab = tc.abilities[ai];
            if (ab == null) continue;
            // Collect 遍历 public 实例字段；logic 是数组，Collect 跳过数组 ⇒ 只收 ability 头字段（含嵌套 criteria）。
            Collect(ab, prefix + "[" + ai + "]", slots);
            for (int li = 0; li < (ab.logic == null ? 0 : ab.logic.Length); li++)
            {
                var lg = ab.logic[li];
                if (lg != null) Collect(lg, prefix + "[" + ai + "].logic[" + li + "]", slots);
            }
        }
        foreach (var s in slots)
        {
            if (beforeEach != null) beforeEach(s.Path);
            bool claimed;
            try { s.Apply(); claimed = ownerClaims(); }
            finally { s.Revert(); }
            if (claimed) bad.Add(s.Path);
        }
        if (!ownerClaims()) bad.Add("(还原后 owner 不再认领)");
        return bad;
    }

    public static string Join(List<string> bad, int max = 8)
    {
        if (bad == null || bad.Count == 0) return "(none)";
        var s = string.Join(", ", bad.GetRange(0, Math.Min(max, bad.Count)).ToArray());
        return bad.Count > max ? s + " …(+" + (bad.Count - max) + ")" : s;
    }
}

/// <summary>
/// 会话486 · 运行期投影反射漂移矩阵公共件（优化 v2）。从 Unstable81/F485 断言里那段手写 RunFieldMatrix 提炼：
/// 对任意 live 运行期对象（CardDef.TriggerAbilityIndexSpec / Criteria / ConditionSpec / CountSetSpec / DamageSpec / AbilityBuffSpec …）
/// 的全部 public 实例字段逐个生成「突变体→原值还原」闭包，交给被测 owner 的断言回调做「改一个字段 → 真跑入口 → 期望不认领+旧路接手」。
/// ⚠ 只做字段枚举/突变，不判绿；owner 的哨兵豁免（如 Ta/Fm/Mult=-1、handBuff 专用列）、计数清零、旧路读数检查由断言回调负责。
/// ⚠ 不支持属性/私有字段/数组元素/嵌套对象深改；嵌套对象请单独作为 target 传入。
/// 用法：
///   int n = OwnerRuntimeDriftKit.RunFields(specRow, "triggerAbilityIndices[0]", new[]{"Ta","Fm","Mult"}, delegate(string label, Action apply, Action restore) {
///       CheckRuntimeDrift(R, pool, label, apply, restore, seed++);
///   });
/// </summary>
public static class OwnerRuntimeDriftKit
{
    /// <summary>生成单个字段的突变值。不支持的类型返回 false（该字段被计数跳过）。</summary>
    public static bool TryMakeMutant(Type ft, object orig, out object mutant)
    {
        mutant = null;
        if (ft == typeof(int)) { int v = orig == null ? 0 : (int)orig; mutant = v + 1; return true; }
        if (ft == typeof(long)) { long v = orig == null ? 0L : (long)orig; mutant = v + 1L; return true; }
        if (ft == typeof(float)) { float v = orig == null ? 0f : (float)orig; mutant = v + 0.5f; return true; }
        if (ft == typeof(bool)) { bool v = orig != null && (bool)orig; mutant = !v; return true; }
        if (ft == typeof(string)) { string v = (string)orig; mutant = string.IsNullOrEmpty(v) ? "B486_DRIFT" : v + "X"; return true; }
        if (ft == typeof(string[])) { mutant = new[] { "B486_DRIFT" }; return true; }
        if (ft == typeof(int[])) { mutant = new[] { 1 }; return true; }
        if (orig == null && ft.IsClass && !ft.IsAbstract && ft.Namespace == typeof(CardDef).Namespace)
        {
            var ctor = ft.GetConstructor(Type.EmptyTypes);
            if (ctor != null) { mutant = Activator.CreateInstance(ft); return true; }
        }
        return false;
    }

    /// <summary>
    /// 遍历 target 的 public 实例字段（跳过 skipNames 列出的字段名），每字段调 runCase(label, apply, restore)。
    /// 返回实际执行的用例数；target==null 返回 -1。调用方保证 finally restore（本方法不代调 runCase）。
    /// </summary>
    public static int RunFields(object target, string group, string[] skipNames, Action<string, Action, Action> runCase)
    {
        if (target == null) return -1;
        if (runCase == null) throw new ArgumentNullException("runCase");
        var skip = new HashSet<string>(StringComparer.Ordinal);
        if (skipNames != null) for (int i = 0; i < skipNames.Length; i++) skip.Add(skipNames[i]);
        var fields = target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
        int cases = 0;
        for (int i = 0; i < fields.Length; i++)
        {
            var f = fields[i];
            if (f.IsStatic || f.IsInitOnly || skip.Contains(f.Name)) continue;
            object orig = f.GetValue(target);
            object mut;
            if (!TryMakeMutant(f.FieldType, orig, out mut)) continue;
            var field = f; var node = target; object o = orig; object m = mut;
            runCase(group + "." + field.Name, delegate { field.SetValue(node, m); }, delegate { field.SetValue(node, o); });
            cases++;
        }
        return cases;
    }
}
