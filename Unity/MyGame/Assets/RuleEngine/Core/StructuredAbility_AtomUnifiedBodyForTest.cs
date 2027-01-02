// StructuredAbility_AtomUnifiedBodyForTest.cs — 会话517 · M1-04 · 唯一普通正文帧的公共 ForTest 接线（Editor 程序集只经 public 方法驱动；⛔ 生产路径不调用）
//
// 提供：
//   · 合成「新通用原子」探针登记/注销（绕过封表的显式 ForTest 后备门；仅测试进程内使用；来源标记为 UnifiedBodyAtoms=true/Core=false ⇒ 自动获得通用正文接管资格）。
//   · 已注册正文帧的临时退役/恢复（模拟试点线「摘除旧分族帧」：从入口帧表移除后，唯一正文帧通用路径自然接管；测试 finally 必须恢复）。
//   · 只读诊断：当前注册的 trigger0_tactic 是哪一个实现、某卡在真实注册表下由哪一帧解码、通用接管路径对某卡的解码结果与原因。
//   · 探针原子的执行轨迹（记录收到的 kind / castToken / cardId / stepIndex / owner / targets / By），证明经基类 DispatchRows 与 AtomExecLedger 台账。
// 探针原子不修改任何游戏状态（仅记录 + 返回 fired=1），只用于验证调度/路由/计数/令牌；真实试点原子由 P-* 线按同一 registration 接口提供。
// =====================================================================================================================

using System;
using System.Collections.Generic;
using System.Text;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        static readonly AtomRegistryModuleDescriptor AtomUnifiedProbeModuleDescriptorForTest =
            new AtomRegistryModuleDescriptor("selftest.unified_probe", AtomRegistryModuleCategory.Slot, -1, null, null, "C01", null, new[] { "selftest.unified_probe" }, true, false);
        static readonly List<AtomUnifiedBodyProbeHandlerForTest> _atomUnifiedProbeRegs = new List<AtomUnifiedBodyProbeHandlerForTest>();
        static readonly List<string> _atomUnifiedProbeTrace = new List<string>();
        static readonly List<KeyValuePair<int, AtomRowEntryFrame>> _atomUnifiedRetiredFrames = new List<KeyValuePair<int, AtomRowEntryFrame>>();

        sealed class AtomUnifiedProbePayloadForTest : AtomRowPayload
        {
            internal int Ca;
            internal bool HadBuff, HadDamage, HadHeal, HadSummon;   // 只记录同行兄弟块是否存在（休眠残块只记录不施加、不拒认）
        }

        /// <summary>合成新通用原子：对 chosenAbility==AcceptCa 的任意行都 Accepted（不看/不拒认任何休眠兄弟块）；ExecuteRow 只记轨迹并返回 fired=1。</summary>
        sealed class AtomUnifiedBodyProbeHandlerForTest : AtomRowHandler
        {
            internal readonly string ProbeKind;
            internal readonly int AcceptCa;
            internal readonly HashSet<string> OnlyCardIds;   // 仅合成探针用：把探针形状收窄到指定试点卡（模拟真实新原子的封闭形状门；⛔生产原子禁按卡号）；null=不按卡过滤
            internal AtomUnifiedBodyProbeHandlerForTest(string kind, int acceptCa, string onlyCardIdsCsv)
            {
                ProbeKind = kind; AcceptCa = acceptCa;
                if (!string.IsNullOrEmpty(onlyCardIdsCsv))
                {
                    OnlyCardIds = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var id in onlyCardIdsCsv.Split(',')) if (!string.IsNullOrEmpty(id)) OnlyCardIds.Add(id.Trim());
                }
            }
            internal override string Kind { get { return ProbeKind; } }
            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why)
            {
                why = null;
                var lg = row != null ? row.Logic : null;
                if (lg == null || lg.chosenAbility != AcceptCa) return AtomRowDecodeOutcome.NotMine;
                if (OnlyCardIds != null && (dc == null || string.IsNullOrEmpty(dc.CardId) || !OnlyCardIds.Contains(dc.CardId))) return AtomRowDecodeOutcome.NotMine;
                var pl = new AtomUnifiedProbePayloadForTest
                {
                    Ca = lg.chosenAbility,
                    HadBuff = lg.buff != null, HadDamage = lg.damage != null, HadHeal = lg.heal != null, HadSummon = lg.summon != null,
                };
                // 休眠兄弟块只入 row.Dormant 记录（绝不施加、不作拒认理由）。
                if (row.Dormant != null)
                {
                    if (lg.heal != null) row.Dormant.HealAmount = 1;
                    if (lg.buff != null) row.Dormant.BuffType = lg.buff.buffType;
                    if (lg.summon != null) row.Dormant.BuffTrait = 1;
                }
                row.Payload = pl;
                return AtomRowDecodeOutcome.Accepted;
            }
            internal override int ExecuteRow(AtomRowExecuteContext ec)
            {
                var pl = ec.Step != null ? ec.Step.Payload as AtomUnifiedProbePayloadForTest : null;
                _atomUnifiedProbeTrace.Add((ec.Step != null && ec.Step.Kind != null ? ec.Step.Kind : ProbeKind) + "|" + (ec.CastToken ?? "?") + "|" + (ec.Card != null ? ec.Card.Id : "?") + "|step" + ec.StepIndex + "|owner" + ec.Owner
                    + "|targets" + (ec.Targets != null ? ec.Targets.Count : 0) + "|ca" + (pl != null ? pl.Ca : -1) + "|dormant(heal=" + (pl != null && pl.HadHeal ? 1 : 0) + ")");
                return 1;   // 合成探针：每接受一行 fired=1（不改血/攻/特性/牌区/资源/RNG）
            }
        }

        /// <summary>ForTest：登记一个合成新通用原子（来源=selftest.unified_probe，UnifiedBodyAtoms=true/Core=false）。仅测试用后备门；重名/已存在抛。</summary>
        public static void AtomUnifiedBodyProbeRegisterForTest(string kind, int acceptChosenAbility, string onlyCardIdsCsv = null)
        {
            AtomComposerEnsureKernel();
            if (string.IsNullOrEmpty(kind)) throw new ArgumentException("probe kind 为空");
            if (_atomRowHandlersByKind.ContainsKey(kind)) throw new InvalidOperationException("probe kind 已存在：" + kind);
            var h = new AtomUnifiedBodyProbeHandlerForTest(kind, acceptChosenAbility, onlyCardIdsCsv);
            _atomRowHandlersByKind.Add(kind, h);
            _atomRowHandlerOrder.Add(h);
            _atomRowHandlerOrigin[h] = AtomUnifiedProbeModuleDescriptorForTest;
            _atomUnifiedProbeRegs.Add(h);
        }

        /// <summary>ForTest：注销全部合成探针原子（清轨迹）。恢复表到登记前。</summary>
        public static void AtomUnifiedBodyProbeResetForTest()
        {
            for (int i = _atomUnifiedProbeRegs.Count - 1; i >= 0; i--)
            {
                var h = _atomUnifiedProbeRegs[i];
                var list = _atomRowHandlerOrder;
                for (int k = list.Count - 1; k >= 0; k--) if (ReferenceEquals(list[k], h)) { list.RemoveAt(k); break; }
                AtomRowHandler gone; if (_atomRowHandlersByKind.TryGetValue(h.Kind, out gone) && ReferenceEquals(gone, h)) _atomRowHandlersByKind.Remove(h.Kind);
                _atomRowHandlerOrigin.Remove(h);
            }
            _atomUnifiedProbeRegs.Clear();
            _atomUnifiedProbeTrace.Clear();
        }

        public static int AtomUnifiedBodyProbeRegisteredCountForTest { get { return _atomUnifiedProbeRegs.Count; } }

        /// <summary>ForTest：合成探针执行轨迹（按调用序）。</summary>
        public static string[] AtomUnifiedBodyProbeTraceForTest() { return _atomUnifiedProbeTrace.ToArray(); }

        public static void AtomUnifiedBodyProbeClearTraceForTest() { _atomUnifiedProbeTrace.Clear(); }

        /// <summary>ForTest：临时退役一个已注册入口帧（按键）。返回 true=已移除；之后可被唯一正文帧通用路径接管。仅模拟试点摘帧。</summary>
        public static bool AtomUnifiedBodyRetireFrameForTest(string frameKey)
        {
            AtomComposerEnsureKernel();
            for (int i = 0; i < _atomRowEntryFrameOrder.Count; i++)
            {
                var f = _atomRowEntryFrameOrder[i];
                if (f == null || f.FrameKey != frameKey) continue;
                _atomRowEntryFrameOrder.RemoveAt(i);
                AtomRowEntryFrame gone; if (_atomRowEntryFramesByKey.TryGetValue(frameKey, out gone) && ReferenceEquals(gone, f)) _atomRowEntryFramesByKey.Remove(frameKey);
                _atomUnifiedRetiredFrames.Add(new KeyValuePair<int, AtomRowEntryFrame>(i, f));
                return true;
            }
            return false;
        }

        /// <summary>ForTest：按退役逆序、原下标恢复全部临时退役帧（入口帧表/键表回到原样）。</summary>
        public static void AtomUnifiedBodyRestoreFramesForTest()
        {
            for (int i = _atomUnifiedRetiredFrames.Count - 1; i >= 0; i--)
            {
                int at = _atomUnifiedRetiredFrames[i].Key; var f = _atomUnifiedRetiredFrames[i].Value;
                if (at < 0) at = 0; if (at > _atomRowEntryFrameOrder.Count) at = _atomRowEntryFrameOrder.Count;
                _atomRowEntryFrameOrder.Insert(at, f);
                _atomRowEntryFramesByKey[f.FrameKey] = f;
            }
            _atomUnifiedRetiredFrames.Clear();
        }

        public static int AtomUnifiedBodyRetiredFrameCountForTest { get { return _atomUnifiedRetiredFrames.Count; } }

        /// <summary>ForTest 只读：注册表里 trigger0_tactic 实际实现信息 "FrameKey|TypeName|Order|isUnified"。</summary>
        public static string AtomUnifiedBodyRegisteredFrameInfoForTest()
        {
            AtomComposerEnsureKernel();
            AtomRowEntryFrame f;
            if (!_atomRowEntryFramesByKey.TryGetValue(AtomRowComposerFrameTrigger0Tactic, out f) || f == null) return "MISSING";
            return f.FrameKey + "|" + f.GetType().Name + "|" + f.Order + "|" + (ReferenceEquals(f, AtomThisCardPlayedFrame.Instance) ? "unified" : "other");
        }

        /// <summary>ForTest 只读：按真实入口帧表（当前注册顺序/让路/运行期投影之前）解码该卡由哪一帧认领、行原子种类。格式 "frameKey|kind+kind" 或 "NONE|why"。</summary>
        public static string AtomUnifiedBodyDecodeOwnerForTest(CardDef card)
        {
            AtomComposerEnsureKernel();
            if (card == null || string.IsNullOrEmpty(card.Id)) return "NONE|card 为空";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "NONE|truth 缺失";
            AtomRowEntryFrame frame; AtomRowComposerPlan plan; string why;
            if (!AtomComposerDecodeAnyFrame(card, tc, out frame, out plan, out why) || plan == null) return "NONE|" + (why ?? "?");
            var sb = new StringBuilder();
            if (plan.Steps != null) for (int i = 0; i < plan.Steps.Count; i++) { if (i > 0) sb.Append('+'); sb.Append(AtomExecAtomKindOf(plan.Steps[i])); }
            return frame.FrameKey + "|" + sb;
        }

        /// <summary>ForTest 只读：直接问唯一正文帧的**通用接管路径**（不走旧窄形路径；用于观察路由/候选原子结果）。格式 "OK|kind+kind|targets:shape+shape" 或 "DECLINE|原因"。</summary>
        public static string AtomUnifiedBodyTryDecodeGenericForTest(CardDef card)
        {
            AtomComposerEnsureKernel();
            if (card == null || string.IsNullOrEmpty(card.Id)) return "DECLINE|card 为空";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "DECLINE|truth 缺失";
            AtomRowComposerPlan plan; string why;
            if (!AtomThisCardPlayedFrame.Instance.TryDecodeTruthGeneric(card, tc, out plan, out why) || plan == null) return "DECLINE|" + (why ?? "?");
            var k = new StringBuilder(); var t = new StringBuilder();
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                if (i > 0) { k.Append('+'); t.Append('+'); }
                k.Append(AtomExecAtomKindOf(plan.Steps[i]));
                t.Append(plan.Steps[i].Target != null ? plan.Steps[i].Target.Shape : "?");
            }
            return "OK|" + k + "|targets:" + t;
        }

        /// <summary>ForTest 只读：通用接管路径诊断原因（不做运行期投影/执行）。</summary>
        public static string AtomUnifiedBodyGenericWhyForTest(CardDef card)
        {
            AtomComposerEnsureKernel();
            if (card == null || string.IsNullOrEmpty(card.Id)) return "card 为空";
            var tc = CardAbilitiesTruth.Find(card.Id);
            if (tc == null) return "truth 缺失";
            AtomRowComposerPlan plan; string why;
            bool ok = AtomThisCardPlayedFrame.Instance.TryDecodeTruthGeneric(card, tc, out plan, out why);
            return ok ? "OK" : (why ?? "?");
        }
    }
}
