// StructuredAbility_AtomKernelForTest.cs — 会话517 · 线 K · 公共 ForTest 门面（Editor 程序集无 InternalsVisibleTo，只经这里读/驱动内核台账）
//
// 背景：产品内核类型（AtomRowHandler/AtomExecChannel/AtomRegistryModuleDescriptor/AtomLegacyOwnerGuard …）全是 internal；
//   本仓约定不设 InternalsVisibleTo，Assets/RuleEngine/Editor 的程序集只能访问 public 成员。本文件是**唯一**为断言新增的 public 面：
//     · M1-01 注册表：只读描述符快照 AtomRegistryModuleInfoForTest、三表键/Order、Boot 成员、干跑重复键校验（按模块 Id）、封表探针；
//     · M1-02 台账：只读通道快照 AtomExecChannelSnapshotForTest、执行上下文句柄 AtomExecRunHandleForTest、令牌/直步入口、ForTest 种子与通道清空；
//     · M1-03 守卫：按作用域名字询问 Why/IsClaimed、规则表/保留清单摘要、旧转发函数只读别名。
//   ⛔ 不改变任何产品行为/认领/计数语义：全是转发、只读快照或仅供断言造数与探针的显式 …ForTest 入口；新 Dummy 子类只在探针内实例化、永远不会注册成功（Boot 已封表）。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    public static partial class RuleCore
    {
        // ══════════════════════════════════════════════════════════════════════════════════════════════════
        //  M1-01 · 注册表描述符 manifest 只读快照 / 干跑 / 封表探针
        // ══════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>一条注册模块描述符的只读 ForTest 快照（公共类型；Editor 断言用）。</summary>
        public sealed class AtomRegistryModuleInfoForTest
        {
            public string Id, Category, Timing, LegacyTokenPrefix, ResetMethodName;
            public int Order;
            public bool HasRegister, HasReset;
            public bool UnifiedBodyAtoms, UnifiedBodyCore;   // M1-04：通用正文原子表资格（描述符声明；旧模块显式 false）
            public string[] Capabilities;
            public string RegisterMethodName;
        }

        /// <summary>只读：manifest 描述符条数（= 16）。</summary>
        public static int AtomRegistryManifestCountForTest { get { return _atomRegistryManifest.Length; } }

        /// <summary>只读：全部描述符快照（声明序 = Boot 序）。</summary>
        public static AtomRegistryModuleInfoForTest[] AtomRegistryManifestForTest()
        {
            var src = _atomRegistryManifest;
            var arr = new AtomRegistryModuleInfoForTest[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                var d = src[i];
                arr[i] = new AtomRegistryModuleInfoForTest
                {
                    Id = d.Id, Category = d.Category.ToString(), Order = d.Order, Timing = d.Timing, LegacyTokenPrefix = d.LegacyTokenPrefix,
                    HasRegister = d.Register != null, HasReset = d.Reset != null, ResetMethodName = d.Reset != null ? d.Reset.Method.Name : null, UnifiedBodyAtoms = d.UnifiedBodyAtoms, UnifiedBodyCore = d.UnifiedBodyCore,
                    RegisterMethodName = d.Register != null ? d.Register.Method.Name : null, Capabilities = (string[])d.Capabilities.Clone(),
                };
            }
            return arr;
        }

        /// <summary>只读：表是否已封（Boot 完成）。</summary>
        public static bool AtomRegistryIsSealedForTest { get { return AtomRegistryIsSealed; } }

        public static string[] AtomRegistryRegisteredKindsForTest() { return AtomRegistryRegisteredKinds(); }
        public static string[] AtomRegistryRegisteredShapesForTest() { return AtomRegistryRegisteredShapes(); }
        public static string[] AtomRegistryRegisteredFramesForTest() { return AtomRegistryRegisteredFrames(); }
        public static int[] AtomRegistryRegisteredFrameOrdersForTest() { return AtomRegistryRegisteredFrameOrders(); }

        /// <summary>Boot 成员记录摘要：每条 "ModuleId|Table|Key|Order"（自省面 M1-05 预留）。</summary>
        public static string[] AtomRegistryBootMembersForTest()
        {
            var m = AtomRegistrySelfDescribe();
            var a = new string[m.Length];
            for (int i = 0; i < m.Length; i++) a[i] = m[i].ModuleId + "|" + m[i].Table + "|" + m[i].Key + "|" + m[i].Order;
            return a;
        }

        static List<AtomRegistryModuleDescriptor> AtomRegistryModulesByIdsForTest(string[] ids)
        {
            var list = new List<AtomRegistryModuleDescriptor>();
            if (ids == null) return list;
            for (int k = 0; k < ids.Length; k++)
            {
                AtomRegistryModuleDescriptor found = null;
                for (int i = 0; i < _atomRegistryManifest.Length; i++) if (_atomRegistryManifest[i].Id == ids[k]) { found = _atomRegistryManifest[i]; break; }
                if (found == null) throw new ArgumentException("AtomRegistryDryRun: 未知模块 Id「" + ids[k] + "」");
                list.Add(found);
            }
            return list;
        }

        /// <summary>干跑：按模块 Id 序列（可重复=模拟撞键）验键，不写活表；返回重复键列表（"handler:Keys" 等）。</summary>
        public static string[] AtomRegistryDryRunValidateIdsForTest(string[] moduleIds)
        {
            return AtomRegistryDryRunValidate(AtomRegistryModulesByIdsForTest(moduleIds));
        }

        /// <summary>干跑：按模块 Id 序列统计被接受（键唯一）的登记数，不写活表。</summary>
        public static int AtomRegistryDryRunAcceptedCountIdsForTest(string[] moduleIds)
        {
            return AtomRegistryDryRunAcceptedCount(AtomRegistryModulesByIdsForTest(moduleIds));
        }

        /// <summary>封表探针：Boot 后经真实注册 API 尝试登记一个临时假件；返回 "THREW_INVALIDOPERATION:消息" / "RETURNED_TRUE|FALSE" / "THREW_OTHER:…"。</summary>
        public static string AtomRegistryProbeRegisterAfterBootForTest(string table)
        {
            try
            {
                bool r;
                if (table == "handler") r = AtomComposerRegisterHandler(new AtomKernelProbeDummyHandlerForTest());
                else if (table == "adapter") r = AtomComposerRegisterTargetAdapter(new AtomKernelProbeDummyAdapterForTest());
                else if (table == "frame") r = AtomComposerRegisterEntryFrame(new AtomKernelProbeDummyFrameForTest());
                else return "UNKNOWN_TABLE:" + table;
                return r ? "RETURNED_TRUE" : "RETURNED_FALSE";
            }
            catch (InvalidOperationException ex) { return "THREW_INVALIDOPERATION:" + ex.Message; }
            catch (Exception ex) { return "THREW_OTHER:" + ex.GetType().Name + ":" + ex.Message; }
        }

        /// <summary>旧 API 空参数语义探针：三处注册 API 传 null 仍返回 false、不抛。</summary>
        public static bool AtomRegistryNullRegisterReturnsFalseForTest()
        {
            return AtomComposerRegisterHandler(null) == false && AtomComposerRegisterTargetAdapter(null) == false && AtomComposerRegisterEntryFrame(null) == false;
        }

        // 仅供封表探针实例化的假件（私有嵌套；永不进入任何表）。
        sealed class AtomKernelProbeDummyHandlerForTest : AtomRowHandler
        {
            internal override string Kind { get { return "B573.Dummy"; } }
            internal override AtomRowDecodeOutcome TryDecodeRow(AtomRowDecodeContext dc, AtomRowComposerRowPlan row, out string why) { why = null; return AtomRowDecodeOutcome.NotMine; }
            internal override int ExecuteRow(AtomRowExecuteContext ec) { return 0; }
        }
        sealed class AtomKernelProbeDummyAdapterForTest : AtomRowTargetAdapter
        {
            internal override string Shape { get { return "b573_dummy"; } }
            internal override AtomRowTargetSubject Subject { get { return AtomRowTargetSubject.None; } }
            internal override bool TryClassify(CardAbilitiesTruth.CardDto tc, int abilityIndex, int logicIndex, CardAbilitiesTruth.LogicDto lg, out AtomRowTargetSpec spec, out string why) { spec = null; why = null; return false; }
            internal override AtomRowTargetResolution Resolve(AtomRowTargetResolveContext rc) { return null; }
        }
        sealed class AtomKernelProbeDummyFrameForTest : AtomRowEntryFrame
        {
            internal override string FrameKey { get { return "b573_dummy_frame"; } }
            internal override int TriggerKind { get { return -573; } }
            internal override bool TryDecodeTruth(CardDef card, CardAbilitiesTruth.CardDto tc, out AtomRowComposerPlan plan, out string why) { plan = null; why = null; return false; }
            internal override string RuntimeProjectionWhy(CardDef card, CardAbilitiesTruth.CardDto tc, AtomRowComposerPlan plan) { return null; }
        }

        // ══════════════════════════════════════════════════════════════════════════════════════════════════
        //  M1-02 · 统一台账：只读快照 / 执行句柄 / 令牌 / ForTest 种子
        // ══════════════════════════════════════════════════════════════════════════════════════════════════
        /// <summary>一条执行通道的只读 ForTest 快照（值拷贝；之后台账变化不影响它）。</summary>
        public sealed class AtomExecChannelSnapshotForTest
        {
            public string Id, TokenPrefix, Timing, TokenSeqOwner, AtomsText;
            public int Runs, Steps, Hits, Declined, Drift, CastSeq;
            public string[] ExtraNames; public int[] ExtraValues;
            public string[] AtomNames; public int[] AtomRuns, AtomSteps, AtomHits, AtomDeclined, AtomDrift;
            public int Extra(string name)
            {
                if (ExtraNames != null) for (int i = 0; i < ExtraNames.Length; i++) if (ExtraNames[i] == name) return ExtraValues[i];
                return 0;
            }
            public int NonZeroCount()
            {
                int n = 0;
                if (Runs != 0) n++; if (Steps != 0) n++; if (Hits != 0) n++; if (Declined != 0) n++; if (Drift != 0) n++; if (CastSeq != 0) n++;
                if (ExtraValues != null) for (int i = 0; i < ExtraValues.Length; i++) if (ExtraValues[i] != 0) n++;
                if (AtomNames != null) for (int i = 0; i < AtomNames.Length; i++) if (AtomRuns[i] != 0 || AtomSteps[i] != 0 || AtomHits[i] != 0 || AtomDeclined[i] != 0 || AtomDrift[i] != 0) n++;
                return n;
            }
            public int AtomRunsOf(string atom) { int i = Array.IndexOf(AtomNames, atom); return i < 0 ? 0 : AtomRuns[i]; }
        }

        static AtomExecChannelSnapshotForTest AtomExecSnapshotOf(AtomExecChannel ch)
        {
            var s = new AtomExecChannelSnapshotForTest
            {
                Id = ch.Id, TokenPrefix = ch.TokenPrefix, Timing = ch.Timing, TokenSeqOwner = ch.TokenSeqOwner ?? ch.Id, AtomsText = ch.AtomsText(),
                Runs = ch.Runs, Steps = ch.Steps, Hits = ch.Hits, Declined = ch.Declined, Drift = ch.Drift, CastSeq = ch.CastSeq,
            };
            var ex = ch.ExtrasSnapshot();
            s.ExtraNames = new string[ex.Length]; s.ExtraValues = new int[ex.Length];
            for (int i = 0; i < ex.Length; i++) { s.ExtraNames[i] = ex[i].Key; s.ExtraValues[i] = ex[i].Value; }
            var at = ch.AtomsSnapshot();
            s.AtomNames = new string[at.Length]; s.AtomRuns = new int[at.Length]; s.AtomSteps = new int[at.Length]; s.AtomHits = new int[at.Length]; s.AtomDeclined = new int[at.Length]; s.AtomDrift = new int[at.Length];
            for (int i = 0; i < at.Length; i++) { s.AtomNames[i] = at[i].Atom; s.AtomRuns[i] = at[i].Runs; s.AtomSteps[i] = at[i].Steps; s.AtomHits[i] = at[i].Hits; s.AtomDeclined[i] = at[i].Declined; s.AtomDrift[i] = at[i].Drift; }
            return s;
        }

        /// <summary>只读快照：某通道当前全部计数（未声明的 Id 会按台账规则惰性建通道，与运行时一致）。</summary>
        public static AtomExecChannelSnapshotForTest AtomExecSnapshotForTest(string channelId) { return AtomExecSnapshotOf(AtomExecLedger.Channel(channelId)); }

        /// <summary>只读：台账已声明的全部通道 Id（声明序）。</summary>
        public static string[] AtomExecDeclaredChannelIdsForTest()
        {
            var all = AtomExecLedger.SnapshotChannels();
            var a = new string[all.Length];
            for (int i = 0; i < all.Length; i++) a[i] = all[i].Id;
            return a;
        }

        /// <summary>清空某通道（等价旧 ResetXxxForTest 对自身计数的归零）。</summary>
        public static void AtomExecResetChannelForTest(string channelId) { AtomExecLedger.Reset(channelId); }

        /// <summary>分配一个本通道新令牌（格式 &lt;历史前缀&gt;:&lt;cardId&gt;#&lt;seq&gt;；FollowUp410 借内核序号）。</summary>
        public static string AtomExecNextTokenForTest(string channelId, string cardId) { return AtomExecLedger.NextToken(channelId, cardId); }

        /// <summary>不经 BeginRun 的直接步骤（FollowUp410 出队重放口径）：只加 Steps/逐原子，不加 Runs/通道 Declined。</summary>
        public static void AtomExecNoteDirectStepForTest(string channelId, string atomKind, int stepHits) { AtomExecLedger.Channel(channelId).NoteDirectStep(atomKind, stepHits); }

        /// <summary>ForTest 种子：单独设置通道某标量/扩展槽（field = runs/steps/hits/declined/drift/castSeq 或 extra:&lt;name&gt;），用于验证旧 *ForTest 只读投影。</summary>
        public static void AtomExecSeedFieldForTest(string channelId, string field, int value)
        {
            var ch = AtomExecLedger.Channel(channelId);
            switch (field)
            {
                case "runs": ch.Runs = value; break;
                case "steps": ch.Steps = value; break;
                case "hits": ch.Hits = value; break;
                case "declined": ch.Declined = value; break;
                case "drift": ch.Drift = value; break;
                case "castSeq": ch.CastSeq = value; break;
                default:
                    if (field != null && field.StartsWith("extra:", StringComparison.Ordinal)) { ch.SetExtra(field.Substring(6), value); break; }
                    throw new ArgumentException("AtomExecSeedField: 未知字段「" + field + "」");
            }
        }

        static readonly string[] AtomExecProbeExtraNamesForTest =
        {
            "healCalls", "healActual", "statHits", "traitHits", "resetDutyHits", "handBuffHits", "cardsPinned", "handScaledRows", "stunRows", "hurtCalls", "stunCalls", "rolls",
            "scheduled", "dequeued", "gatePass", "gateReject", "gateUnsupported", "followHits", "attempts",
        };

        /// <summary>ForTest 种子：把某通道灌脏（全部标量置非零、每个已知扩展槽置 9、加一个探针原子、记一次 Drift），用于 Reset 走描述符/幂等断言。</summary>
        public static void AtomExecDirtyChannelForTest(string channelId)
        {
            var ch = AtomExecLedger.Channel(channelId);
            ch.Runs = 3; ch.Steps = 4; ch.Hits = 5; ch.Declined = 6; ch.Drift = 7; ch.CastSeq = 8;
            for (int i = 0; i < AtomExecProbeExtraNamesForTest.Length; i++) ch.SetExtra(AtomExecProbeExtraNamesForTest[i], 9);
            var a = ch.Atom("B573Probe");
            a.Runs = 1; a.Steps = 2; a.Hits = 3; a.Declined = 4;
            ch.NoteDrift("B573", "dirty");   // Drift 7→8；去重集非空
        }

        /// <summary>ForTest 种子：向某通道的扩展槽累加（用于验证台账 Extras）。</summary>
        public static void AtomExecAddExtraForTest(string channelId, string name, int delta) { AtomExecLedger.Channel(channelId).AddExtra(name, delta); }

        /// <summary>ForTest：记一次 Drift（同卡同因去重；返回 true=首次计入，false=同因已记）。</summary>
        public static bool AtomExecNoteDriftForTest(string channelId, string cardId, string why) { return AtomExecLedger.Channel(channelId).NoteDrift(cardId, why); }

        /// <summary>一次施放执行上下文的公共句柄（内部包 AtomExecRun；只暴露 ForTest 需要的方法）。</summary>
        public sealed class AtomExecRunHandleForTest
        {
            internal AtomExecRun Run;
            internal AtomExecRunHandleForTest(AtomExecRun run) { Run = run; }
            public string CastToken { get { return Run.CastToken; } }
            public string Step(string atomKind) { return Run.Step(atomKind); }
            public void StepDone(string atomKind, int stepHits) { Run.StepDone(atomKind, stepHits); }
            public void AccumulateHits(int stepHits) { Run.AccumulateHits(stepHits); }
            public void Finish(int totalHits) { Run.Finish(totalHits); }
        }

        /// <summary>开始一次施放上下文：通道 Runs+1 并分配令牌（= 内核/各帧 Dispatch 用的同一个 AtomExecLedger.BeginRun）。</summary>
        public static AtomExecRunHandleForTest AtomExecBeginRunForTest(string channelId, string cardId) { return new AtomExecRunHandleForTest(AtomExecLedger.BeginRun(channelId, cardId)); }

        // ══════════════════════════════════════════════════════════════════════════════════════════════════
        //  M1-03 · 集中旧 owner 守卫：公共只读询问 / 规则表摘要 / 旧转发别名
        // ══════════════════════════════════════════════════════════════════════════════════════════════════
        internal static bool AtomLegacyOwnerScopeByName(string name, out AtomLegacyOwnerScope scope)
        {
            switch (name)
            {
                case "BuffOthersBulk": scope = AtomLegacyOwnerScope.BuffOthersBulk; return true;
                case "CostChange": scope = AtomLegacyOwnerScope.CostChange; return true;
                case "TacticAtomMix": scope = AtomLegacyOwnerScope.TacticAtomMix; return true;
                case "TacticDamageBulkAtom": scope = AtomLegacyOwnerScope.TacticDamageBulkAtom; return true;
                case "TacticDamageBulk": scope = AtomLegacyOwnerScope.TacticDamageBulk; return true;
                case "DamageHealYield": scope = AtomLegacyOwnerScope.DamageHealYield; return true;
                case "DrawNextYield": scope = AtomLegacyOwnerScope.DrawNextYield; return true;
                default: scope = AtomLegacyOwnerScope.BuffOthersBulk; return false;
            }
        }

        /// <summary>公共只读询问：card 在命名作用域下是否仍归旧 owner？null=否；非 null=旧实现逐字原因/结果。</summary>
        public static string AtomLegacyOwnerWhyForTest(string scope, CardDef card)
        {
            AtomLegacyOwnerScope sc;
            if (!AtomLegacyOwnerScopeByName(scope, out sc)) throw new ArgumentException("AtomLegacyOwnerWhy: 未知作用域「" + scope + "」");
            return AtomLegacyOwnerGuard.Why(sc, card);
        }

        public static bool AtomLegacyOwnerIsClaimedForTest(string scope, CardDef card)
        {
            AtomLegacyOwnerScope sc;
            if (!AtomLegacyOwnerScopeByName(scope, out sc)) throw new ArgumentException("AtomLegacyOwnerIsClaimed: 未知作用域「" + scope + "」");
            return AtomLegacyOwnerGuard.IsClaimed(sc, card);
        }

        /// <summary>只读：规则总数（= 35）。</summary>
        public static int AtomLegacyOwnerRuleCountForTest { get { return AtomLegacyOwnerGuard.Rules.Count; } }

        /// <summary>只读：全规则表摘要，每条 "Scope|RuleId|Owner|FixedReason（动态包装规则为空）"（声明序）。</summary>
        public static string[] AtomLegacyOwnerRuleTableForTest()
        {
            var rules = AtomLegacyOwnerGuard.Rules;
            var a = new string[rules.Count];
            for (int i = 0; i < rules.Count; i++) { var r = rules[i]; a[i] = r.Scope + "|" + r.RuleId + "|" + r.Owner + "|" + (r.FixedReason ?? ""); }
            return a;
        }

        /// <summary>只读：某作用域内按声明序的规则 Id。</summary>
        public static string[] AtomLegacyOwnerRuleIdsForTest(string scope)
        {
            AtomLegacyOwnerScope sc;
            if (!AtomLegacyOwnerScopeByName(scope, out sc)) throw new ArgumentException("AtomLegacyOwnerRuleIds: 未知作用域「" + scope + "」");
            return AtomLegacyOwnerGuard.RuleIds(sc);
        }

        /// <summary>只读：登记但保留原位的让路/优先判据摘要，每条 "Id|Site|Note"。</summary>
        public static string[] AtomLegacyOwnerRetainedInfoForTest()
        {
            var r = AtomLegacyOwnerGuard.RetainedInPlace;
            var a = new string[r.Count];
            for (int i = 0; i < r.Count; i++) a[i] = r[i].Id + "|" + r[i].Site + "|" + r[i].Note;
            return a;
        }

        // 旧内部转发函数名的公共只读别名（帧内旧调用点仍走同名 internal 转发；断言用这些核对转发与守卫一致）。
        public static string BuffOthersBulkLegacyOwnerWhyForTest(CardDef card) { return BuffOthersBulkLegacyOwnerWhy(card); }
        public static string CostChangeLegacyOwnerWhyForTest(CardDef card) { return CostChangeLegacyOwnerWhy(card); }
        public static string TacticAtomMixLegacyOwnerWhyForTest(CardDef card) { return TacticAtomMixLegacyOwnerWhy(card); }
        public static bool TacticDamageBulkLegacyAtomOwnerForTest(CardDef card) { return TacticDamageBulkLegacyAtomOwner(card); }
    }
}
