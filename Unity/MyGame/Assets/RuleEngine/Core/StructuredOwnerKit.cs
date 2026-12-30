// StructuredOwnerKit.cs — 会话485 · 结构化 owner 公共审计/形状闸骨架（优化建议①）
//
// 是什么：新 owner 反复手写的「证明与隔离」机械件的公共实现——
//   · OwnerAuditKit     命名计数器 + 漂移拒绝计数 + 同类漂移只告警一次 + 复位 + 只读摘要；
//   · OwnerTruthRowSpec 一行期望的整卡 truth canon 快照（ability canon + logic canon，算法与 gt_canon/wf_rulecard 同源）；
//   · OwnerTruthGate    live truth 与快照逐字比对：整卡严格模式（CanonExact）要求每一条 ability/logic 都被快照覆盖，
//                       多一行/少一行/任何字段漂移都返回 false + 原因；子集模式（RowExact）只核某一行（关键词 owner 用）。
// ⛔ 本文件不含任何卡牌语义、不认领任何行、不碰旧 owner。它只回答「形状还和审计快照一模一样吗」并记账。
// 口径：canon 复用既有唯一实现 RuleCore.GtCanonAbility/GtCanonLogic（StructuredAbility_GatedTrait.cs）；
//       ⛔ 不在这里另写一套序列化。运行期投影闸 / 入口 / 执行体仍由各 owner 自己按原版写（脚手架只留 TODO）。
using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    /// <summary>结构化 owner 的审计记账器：命名计数 + 漂移拒绝计数 + 同类原因只告警一次。只增；Reset 仅供断言。</summary>
    public sealed class OwnerAuditKit
    {
        readonly string _tag;
        readonly string _cardId;
        readonly string[] _names;
        readonly int[] _counts;
        readonly Dictionary<string, int> _index;
        readonly HashSet<string> _driftReasons = new HashSet<string>(StringComparer.Ordinal);
        int _driftRejects;

        public OwnerAuditKit(string tag, string cardId, params string[] counterNames)
        {
            _tag = tag ?? "OWNER-KIT";
            _cardId = cardId ?? "?";
            if (counterNames == null) counterNames = new string[0];
            _names = new string[counterNames.Length];
            _counts = new int[counterNames.Length];
            _index = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < counterNames.Length; i++)
            {
                if (string.IsNullOrEmpty(counterNames[i])) throw new ArgumentException("OwnerAuditKit counter name empty");
                if (_index.ContainsKey(counterNames[i])) throw new ArgumentException("OwnerAuditKit duplicate counter: " + counterNames[i]);
                _names[i] = counterNames[i];
                _index[counterNames[i]] = i;
            }
        }

        public string Tag { get { return _tag; } }
        public string CardId { get { return _cardId; } }
        public string[] CounterNames { get { return (string[])_names.Clone(); } }
        /// <summary>白名单卡命中但形状/运行期漂移被拒的累计次数（每次拒绝都 +1）。</summary>
        public int DriftRejects { get { return _driftRejects; } }
        /// <summary>已记录的不同漂移原因个数（去重后）。</summary>
        public int DistinctDriftReasons { get { return _driftReasons.Count; } }

        public void Inc(string name, int delta = 1)
        {
            int i;
            if (!_index.TryGetValue(name, out i)) throw new ArgumentException("OwnerAuditKit unknown counter: " + name + " (tag=" + _tag + ")");
            _counts[i] += delta;
        }

        public int Get(string name)
        {
            int i;
            if (!_index.TryGetValue(name, out i)) throw new ArgumentException("OwnerAuditKit unknown counter: " + name + " (tag=" + _tag + ")");
            return _counts[i];
        }

        /// <summary>清零全部计数与漂移记账（仅供 Editor 断言；不参与游戏逻辑）。</summary>
        public void Reset()
        {
            for (int i = 0; i < _counts.Length; i++) _counts[i] = 0;
            _driftRejects = 0;
            _driftReasons.Clear();
        }

        /// <summary>
        /// 记录一次形状/运行期漂移并返回 false（便于 `return kit.Drift("…");`）。
        /// 同卡同原因只打一条 LogWarning；拒绝次数每次照加。
        /// </summary>
        public bool Drift(string reason)
        {
            _driftRejects++;
            string r = string.IsNullOrEmpty(reason) ? "(未注明原因)" : reason;
            if (_driftReasons.Add(r))
                UnityEngine.Debug.LogWarning("[" + _tag + "] 「" + _cardId + "」形状/运行期漂移（" + r + "）⇒ 整条回落旧路（⛔ 不半执行、不掷随机、不改状态、不触计数）。");
            return false;
        }

        /// <summary>只读摘要 "a=1,b=2"，供诊断/断言 detail。</summary>
        public string CountersText()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _names.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(_names[i]).Append('=').Append(_counts[i]);
            }
            return sb.ToString();
        }
    }

    /// <summary>一行 truth 审计期望：某 ability 下某 logic 行的规范串（GtCanon 口径）。</summary>
    public sealed class OwnerTruthRowSpec
    {
        public readonly int AbilityIndex;
        public readonly int LogicIndex;
        public readonly string AbilityCanon;
        public readonly string LogicCanon;
        public OwnerTruthRowSpec(int abilityIndex, int logicIndex, string abilityCanon, string logicCanon)
        {
            AbilityIndex = abilityIndex; LogicIndex = logicIndex; AbilityCanon = abilityCanon; LogicCanon = logicCanon;
        }
    }

    public static partial class RuleCore
    {
        /// <summary>truth 形状闸（只读 live truth；不改 state、不触计数；调用方拿到 false+reason 后自行 kit.Drift(reason)）。</summary>
        public static class OwnerTruthGate
        {
            static string Norm(string s) { return s ?? ""; }

            /// <summary>
            /// 整卡严格模式：rows 必须覆盖 live truth 的每一条 ability、每一条 logic（按 0 起始索引）；
            /// ability 头 canon 与每条 logic canon 逐字相等才 true。任何多/少/漂移 ⇒ false + reason。
            /// 只核普通 abilities（ctx=normal）；active/alt 能力行不在此列。
            /// </summary>
            public static bool CanonExact(string cardId, OwnerTruthRowSpec[] rows, out string reason)
            {
                reason = null;
                if (rows == null || rows.Length == 0) { reason = "快照为空"; return false; }
                var tc = CardAbilitiesTruth.Find(cardId);
                if (tc == null || tc.abilities == null) { reason = "truth 缺卡"; return false; }
                var abils = tc.abilities;
                // 1) 快照覆盖完整性：每个 ability 至少一条；logic 索引集合与 live 完全一致。
                var seenA = new bool[abils.Length];
                var covered = new Dictionary<int, HashSet<int>>();
                for (int i = 0; i < rows.Length; i++)
                {
                    var r = rows[i];
                    if (r == null) { reason = "快照行空"; return false; }
                    if (r.AbilityIndex < 0 || r.AbilityIndex >= abils.Length) { reason = "快照 ability[" + r.AbilityIndex + "] 越界 live=" + abils.Length; return false; }
                    seenA[r.AbilityIndex] = true;
                    HashSet<int> set;
                    if (!covered.TryGetValue(r.AbilityIndex, out set)) { set = new HashSet<int>(); covered[r.AbilityIndex] = set; }
                    if (!set.Add(r.LogicIndex)) { reason = "快照重复行 ability[" + r.AbilityIndex + "].logic[" + r.LogicIndex + "]"; return false; }
                }
                for (int a = 0; a < abils.Length; a++)
                {
                    if (!seenA[a]) { reason = "快照未覆盖 live ability[" + a + "]"; return false; }
                    var ab = abils[a];
                    if (ab == null) { reason = "live ability[" + a + "] 为 null"; return false; }
                    int liveLogic = ab.logic == null ? 0 : ab.logic.Length;
                    HashSet<int> set = covered[a];
                    if (set.Count != liveLogic) { reason = "ability[" + a + "] logic 行数漂移 live=" + liveLogic + " 快照=" + set.Count; return false; }
                }
                // 2) 逐字比对。
                for (int a = 0; a < abils.Length; a++)
                {
                    var ab = abils[a];
                    for (int i = 0; i < rows.Length; i++)
                    {
                        var r = rows[i];
                        if (r.AbilityIndex != a) continue;
                        if (!string.Equals(Norm(GtCanonAbility(ab)), Norm(r.AbilityCanon), StringComparison.Ordinal))
                        { reason = "ability[" + a + "] canonical 漂移 live=[" + (GtCanonAbility(ab) ?? "null") + "]"; return false; }
                        break;
                    }
                    if (ab.logic == null) continue;   // live 无 logic 行：上面已核行数=0 与 ability 头 canon
                    for (int l = 0; l < ab.logic.Length; l++)
                    {
                        OwnerTruthRowSpec hit = null;
                        for (int i = 0; i < rows.Length; i++) if (rows[i].AbilityIndex == a && rows[i].LogicIndex == l) { hit = rows[i]; break; }
                        if (hit == null) { reason = "快照未覆盖 live logic[" + a + "][" + l + "]"; return false; }
                        var lg = ab.logic[l];
                        string live = lg == null ? null : GtCanonLogic(lg);
                        if (!string.Equals(Norm(live), Norm(hit.LogicCanon), StringComparison.Ordinal))
                        { reason = "logic[" + a + "][" + l + "] canonical 漂移 live=[" + (live ?? "null") + "]"; return false; }
                    }
                }
                return true;
            }

            /// <summary>
            /// 子集模式：只核指定 ctx/ability/logic 这一行（及其所属 ability 头 canon）；用于「关键词 owner 只认领整卡里的某一行」。
            /// 不要求覆盖其它行。行不存在 / canon 不等 ⇒ false + reason。
            /// </summary>
            public static bool RowExact(string cardId, string ctx, int abilityIndex, int logicIndex, string abilityCanon, string logicCanon, out string reason)
            {
                reason = null;
                var tc = CardAbilitiesTruth.Find(cardId);
                if (tc == null) { reason = "truth 缺卡"; return false; }
                CardAbilitiesTruth.AbilityDto ab;
                if (ctx == "active" || ctx == "alt")
                {
                    // active/alt 的 ability 头字段与 normal 的 AbilityDto 不同：只核 logic canon，abilityCanon 必须为空（未使用）。
                    if (!string.IsNullOrEmpty(abilityCanon)) { reason = ctx + " 行不支持 ability canon 比对"; return false; }
                    var aa = ctx == "active" ? tc.activeAbility : tc.alternativeAbility;
                    if (aa == null || aa.logic == null || logicIndex < 0 || logicIndex >= aa.logic.Length) { reason = ctx + " logic[" + logicIndex + "] 不存在"; return false; }
                    var alg = aa.logic[logicIndex];
                    string alive = alg == null ? null : GtCanonLogic(alg);
                    if (!string.Equals(Norm(alive), Norm(logicCanon), StringComparison.Ordinal)) { reason = ctx + " logic[" + logicIndex + "] canonical 漂移 live=[" + (alive ?? "null") + "]"; return false; }
                    return true;
                }
                if (ctx != "normal") { reason = "未知 ctx=" + ctx; return false; }
                if (tc.abilities == null || abilityIndex < 0 || abilityIndex >= tc.abilities.Length) { reason = "ability[" + abilityIndex + "] 不存在"; return false; }
                ab = tc.abilities[abilityIndex];
                if (ab == null) { reason = "live ability[" + abilityIndex + "] 为 null"; return false; }
                if (!string.Equals(Norm(GtCanonAbility(ab)), Norm(abilityCanon), StringComparison.Ordinal))
                { reason = "ability[" + abilityIndex + "] canonical 漂移 live=[" + (GtCanonAbility(ab) ?? "null") + "]"; return false; }
                if (ab.logic == null || logicIndex < 0 || logicIndex >= ab.logic.Length) { reason = "logic[" + abilityIndex + "][" + logicIndex + "] 不存在"; return false; }
                var lg = ab.logic[logicIndex];
                string live = lg == null ? null : GtCanonLogic(lg);
                if (!string.Equals(Norm(live), Norm(logicCanon), StringComparison.Ordinal))
                { reason = "logic[" + abilityIndex + "][" + logicIndex + "] canonical 漂移 live=[" + (live ?? "null") + "]"; return false; }
                return true;
            }
        }
    }
}
