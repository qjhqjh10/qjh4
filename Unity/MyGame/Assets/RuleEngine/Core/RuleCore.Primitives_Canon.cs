// RuleCore.Primitives_Canon.cs — M1-06b 共享 helper 中性化（会话517 · 线E）· truth DTO 规范串（canon）+ 载体座位解析
//
// 纯结构搬移：自 StructuredAbility_GatedTrait.cs（W8 带闸加特性旧竖切宿主）原样整段迁出（同 partial 类 RuleCore）。
//   · GtCanonValue   ← 原 :197-227（:197 分节注释 + 递归反射规范串；仅 GtCanon* 用的专用 helper）
//   · GtCanonAbility ← 原 :229-244 · GtCanonLogic ← 原 :246-249（整段 :197-249，零漂移快照对拍口径逐字不变）
//   · GtResolveSeat  ← 原 :331-340（载体所在座位/格；不在棋盘但 OwnerSeat 已知 ⇒ (OwnerSeat,-1)）
// 被 AtomEngine（20+ 处）、Ash73/Codex145/FollowUp410/GatedStatBuff/GatedControlR3/Mob300/Mob97/Pray655/Rally97/Root OwnerKit 等调用；旧名零改动。
// 旧宿主只留指针注释；其 24 卡事实表、canon 形状闸、GtApplyTrait*/R2 入口等旧 lane 逻辑原样不动。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ── truth DTO → 规范串（与 snapshot.py 同算法；只读反射 public 字段）──────────────────────────
        static string GtCanonValue(object v)
        {
            if (v == null) return null;
            string s = v as string;
            if (s != null) return s.Length == 0 ? null : "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            if (v is bool) return ((bool)v) ? "true" : null;
            if (v is int) { int x = (int)v; return x == 0 ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is long) { long x = (long)v; return x == 0L ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is uint) { uint x = (uint)v; return x == 0u ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is short) { short x = (short)v; return x == 0 ? null : x.ToString(CultureInfo.InvariantCulture); }
            if (v is float) { float x = (float)v; return x == 0f ? null : x.ToString("R", CultureInfo.InvariantCulture); }
            if (v is double) { double x = (double)v; return x == 0d ? null : x.ToString("R", CultureInfo.InvariantCulture); }
            var arr = v as IEnumerable;
            if (arr != null)
            {
                var items = new List<string>();
                foreach (var it in arr) { string c = GtCanonValue(it); if (c != null) items.Add(c); }
                return items.Count == 0 ? null : "[" + string.Join(",", items.ToArray()) + "]";
            }
            var fs = v.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(fs, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            var parts = new List<string>();
            for (int i = 0; i < fs.Length; i++)
            {
                string c = GtCanonValue(fs[i].GetValue(v));
                if (c != null) parts.Add(fs[i].Name + "=" + c);
            }
            parts.Sort(StringComparer.Ordinal);   // 字段已按名排序；这里保证即使反射返回顺序不同也逐字节确定
            return parts.Count == 0 ? null : string.Join(";", parts.ToArray());
        }

        /// <summary>ability 头（不含 logic 数组）的规范串；logic 缺失时返回 null。</summary>
        internal static string GtCanonAbility(CardAbilitiesTruth.AbilityDto ab)
        {
            if (ab == null) return null;
            var parts = new List<string>();
            var fs = typeof(CardAbilitiesTruth.AbilityDto).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Array.Sort(fs, (a, b) => string.CompareOrdinal(a.Name, b.Name));
            for (int i = 0; i < fs.Length; i++)
            {
                if (fs[i].Name == "logic") continue;
                string c = GtCanonValue(fs[i].GetValue(ab));
                if (c != null) parts.Add(fs[i].Name + "=" + c);
            }
            parts.Sort(StringComparer.Ordinal);
            return parts.Count == 0 ? null : string.Join(";", parts.ToArray());
        }

        internal static string GtCanonLogic(CardAbilitiesTruth.LogicDto lg)
        {
            return lg == null ? null : GtCanonValue(lg);
        }

        /// <summary>载体所在座位/格；不在棋盘但 OwnerSeat 已知 ⇒ (OwnerSeat,-1)（供 IsRightContext 的待死档）。</summary>
        static bool GtResolveSeat(BattleContext ctx, UnitState carrier, out int owner, out int slot)
        {
            owner = -1; slot = -1;
            if (carrier == null) return false;
            int o, s;
            if (FindUnit(ctx, carrier, out o, out s)) { owner = o; slot = s; return true; }
            if (carrier.OwnerSeat >= 0) { owner = carrier.OwnerSeat; slot = -1; return true; }
            return false;
        }

    }
}
