// StructuredAbility_AtomRegistryManifest.cs — 会话517 · 基础框架 M1-01：注册表描述符 manifest（唯一 append-only 登记口）
//
// ── 这是什么 ─────────────────────────────────────────────────────────────────────────────────────────────────
//   把原先写死在 AtomComposer.cs `AtomComposerEnsureKernel` 里的 16 次注册调用、以及 `ResetStructuredAtomRowComposerForTest`
//   里的 17 次归零调用，收成一张**只读描述符表** `AtomRegistryManifest`：
//     · 每个注册模块一条 `AtomRegistryModuleDescriptor`：稳定 Id、类别 Category、声明序 Order、注册委托 Register、重置委托 Reset，
//       外加给 M1-05 注册表自省预留的能力描述字段（Timing / Capabilities）与旧帧历史令牌前缀 LegacyTokenPrefix（M1-02 兼容投影用）。
//     · EnsureKernel 只做「按 manifest 顺序逐个调用 Register」；Reset 只做「内核自有通道归零 + 按 manifest 顺序逐个调用 Reset（非 null 者）」。
//     · 表只读（static readonly 数组，对外只给 IReadOnlyList）；运行期没有任何增删改入口。
//
// ── 行为等价（逐字）────────────────────────────────────────────────────────────────────────────────────────────
//   · 注册顺序 = 原 EnsureKernel 的调用顺序（Order 0..15 即原文本先后）：内置目标 → 内置原子 → 内置帧 → 线 A → 线 B →
//     TacticSelfBuff → BuffOthersBulk(BuffOthers2) → BuffOthers3 → 线 C → TacticUtilityBulk → TacticCostChange → TacticAtomMix →
//     TacticDrawNext → TacticDamageNext → ActiveAbility → EventCtxFollowUp410。
//     handler 按注册先后询问、目标适配器按注册先后询问、入口帧按 Order 升序同 Order 稳定 —— 全部与现状逐字一致，未改任何 Order。
//   · 各模块的注册函数体一行未改；Reset 委托就是原先被硬编码调用的那些 Reset* 函数（LineA 槽的 7 个原子计数 + 它注册的 DamageBulk 帧合为一个 Reset 委托）。
//   · 重复键：Boot 期间任何一次注册返回「已存在」⇒ 立即抛 InvalidOperationException（启动失败，不再静默先注册者优先）；
//     Boot 之外（已封表）再调注册 API ⇒ 同样抛 InvalidOperationException。空对象/空键仍返回 false（参数非法，不是重复键）。
//   · Boot 正常结束即封表（AtomRegistryIsSealed=true）。`AtomRegistryDryRunValidate(manifest)` 供断言在不污染活表的前提下演练重复键拒绝。
//
// ── 为 M1-05 预留的自省面（只读）──────────────────────────────────────────────────────────────────────────────
//   · AtomRegistryManifestEntries：全部描述符（Id/Category/Order/Register/Reset/LegacyTokenPrefix/Timing/Capabilities）。
//   · AtomRegistrySelfDescribe()：按模块列出 Boot 时实际登记成功的 {Kind, Key, Order}（handler / adapter / frame 三类），自动得出不手抄。
//   · AtomRegistryRegisteredKinds()/Shapes()/Frames()：当前三张表的键（有序：handler 注册序 / adapter 注册序 / frame 评估序）。
// =====================================================================================================================

using System;
using System.Collections.Generic;

namespace RuleEngine
{
    /// <summary>注册模块类别（M1-01 描述符字段；只读）。</summary>
    internal enum AtomRegistryModuleCategory
    {
        Builtin,        // 内核内置（目标/原子/帧）
        Atom,           // 生产级通用正文原子模块（唯一正文帧通用路径可调度；只向全局原子表登记 atom.* 条目；会话517 P-DRAW M2-01）
        Slot,           // 并行扩展槽（线 A/B/C；模块文件自带多个原子/适配器/帧）
        BodyFrame,      // 普通战术正文分族帧（trigger0，按 Order 插在内置帧之后）
        TimingFrame,    // 非普通正文时机帧（主动/事件后续等；阶段2 迁移）
    }

    /// <summary>一条只读注册模块描述符。Boot 期间只读；无任何运行期写入口。</summary>
    internal sealed class AtomRegistryModuleDescriptor
    {
        internal readonly string Id;                          // 稳定 Id（跨会话不变；自省/日志/断言用）
        internal readonly AtomRegistryModuleCategory Category;// 类别
        internal readonly int Order;                          // 描述符声明序 = Boot 注册序（0 起，连续）
        internal readonly Action Register;                    // 注册委托（只调用 AtomComposerRegisterHandler/TargetAdapter/EntryFrame）
        internal readonly Action Reset;                       // 重置委托（null = 本模块不持有需随内核 Reset 归零的计数）
        internal readonly string Timing;                      // M1-05 预留：本模块所属归一化时机（C01… / C10 / C09 …）
        internal readonly string[] Capabilities;              // M1-05 预留：能力描述标签（只读拷贝；Boot 后可被自省导出）
        internal readonly string LegacyTokenPrefix;           // M1-02：本模块旧帧历史 castToken 前缀（null = 不自发令牌或沿用内核 atomv23）
        // M1-04：唯一通用正文帧（ThisCardPlayed）的全局原子表资格，由描述符声明（不按 kind 名/卡号写白名单）。
        //   · UnifiedBodyAtoms=true  ⇒ 本模块 Boot 登记的 handler/目标适配器可被通用正文帧的「通用接管路径」询问与调用。
        //   · UnifiedBodyCore=true   ⇒ 同时属于内核原生通用原子（内置 Heal/AddStats/AddTrait + ta30_chosen）：只在旧窄形路径或与至少一个 UnifiedBodyAtoms&&!UnifiedBodyCore 的新原子同行时参与。
        //   · 旧分族模块显式 false（它们只服务旧窄形路径，通用接管路径⛔不询问它们，避免借旧专用原子意外扩面）；
        //     之后试点新原子用 8 参构造（默认 true/false）即自动成为「新原子」，只登记到全局表即可被唯一正文帧调用，无需新入口帧。
        internal readonly bool UnifiedBodyAtoms;
        internal readonly bool UnifiedBodyCore;

        internal AtomRegistryModuleDescriptor(string id, AtomRegistryModuleCategory category, int order, Action register, Action reset, string timing, string legacyTokenPrefix, string[] capabilities, bool unifiedBodyAtoms = true, bool unifiedBodyCore = false)
        {
            Id = id; Category = category; Order = order; Register = register; Reset = reset; Timing = timing; LegacyTokenPrefix = legacyTokenPrefix;
            Capabilities = capabilities == null || capabilities.Length == 0 ? new string[0] : (string[])capabilities.Clone();
            UnifiedBodyAtoms = unifiedBodyAtoms; UnifiedBodyCore = unifiedBodyCore;
        }
    }

    /// <summary>Boot 成员记录（自省用）：某模块在 Boot 时实际登记进三张表的条目。</summary>
    internal sealed class AtomRegistryMember
    {
        internal readonly string ModuleId, Table, Key;
        internal readonly int Order;
        internal AtomRegistryMember(string moduleId, string table, string key, int order) { ModuleId = moduleId; Table = table; Key = key; Order = order; }
    }

    public static partial class RuleCore
    {
        // ── 只读描述符表（唯一登记口；顺序 = 原 EnsureKernel 调用顺序 = Order 0..15）──────────────────────────────
        static readonly AtomRegistryModuleDescriptor[] _atomRegistryManifest = new[]
        {
            new AtomRegistryModuleDescriptor("builtin.targets", AtomRegistryModuleCategory.Builtin, 0,
                AtomComposerRegisterBuiltinTargets, null, "C01", null, new[] { "selector.ta30_chosen" }, true, true),
            new AtomRegistryModuleDescriptor("builtin.atoms", AtomRegistryModuleCategory.Builtin, 1,
                AtomComposerRegisterBuiltinAtoms, null, "C01", null, new[] { "atom.Heal", "atom.AddStats", "atom.AddTrait" }, true, true),
            new AtomRegistryModuleDescriptor("builtin.frames", AtomRegistryModuleCategory.Builtin, 2,
                AtomComposerRegisterBuiltinFrames, null, "C01", null, new[] { "timing.trigger0_tactic" }, false, false),
            new AtomRegistryModuleDescriptor("slot.lineA", AtomRegistryModuleCategory.Slot, 3,
                RegisterRowComposerLineA, ResetRowComposerLineACounters, "C01", null, new[] { "atoms.LineA", "frames.linea_reanimate_tactic", "frames.linea_summon_variant_tactic", "frames.trigger0_tactic_damage_bulk" }, false, false),
            new AtomRegistryModuleDescriptor("slot.lineB", AtomRegistryModuleCategory.Slot, 4,
                RegisterRowComposerLineB, null, "C01", null, new[] { "selectors.LineB" }, false, false),
            // 会话517 Wave2 · P-SELF · M2-02：`frame.tactic_selfbuff`（Order -10 的 trigger0_tactic_selfbuff 分族帧）已退役、不再登记；
            // 源码 StructuredAbility_AtomComposer_TacticSelfBuff.cs 留作回退。其 ca40 buffSelf 自身增益由表尾全局通用原子 `atom.card_effect`（Kind=CardEffect）经唯一正文帧接管。
            new AtomRegistryModuleDescriptor("frame.buffothers_bulk", AtomRegistryModuleCategory.BodyFrame, 6,
                RegisterRowComposerBuffOthersBulk, ResetBuffOthersBulkCounters, "C01", "atombob", new[] { "timing.trigger0_tactic_buffothers_bulk" }, false, false),
            new AtomRegistryModuleDescriptor("frame.buffothers3", AtomRegistryModuleCategory.BodyFrame, 7,
                RegisterRowComposerBuffOthers3, ResetBuffOthers3Counters, "C01", "atombob3", new[] { "timing.trigger0_tactic_buffothers3_bulk" }, false, false),
            new AtomRegistryModuleDescriptor("slot.lineC", AtomRegistryModuleCategory.Slot, 8,
                RegisterRowComposerLineC, null, "C02/C09/C11", null, new[] { "atoms.LineC", "frames.LineC_paid", "frames.trigger_frames" }, false, false),
            new AtomRegistryModuleDescriptor("frame.tactic_utility_bulk", AtomRegistryModuleCategory.BodyFrame, 9,
                RegisterRowComposerTacticUtilityBulk, ResetTacticUtilityBulkCounters, "C01", "atomtub", new[] { "timing.trigger0_tactic_utility_bulk" }, false, false),
            new AtomRegistryModuleDescriptor("frame.tactic_costchange", AtomRegistryModuleCategory.BodyFrame, 10,
                RegisterRowComposerTacticCostChange, ResetTacticCostChangeCounters, "C01", "atomcc", new[] { "timing.trigger0_tactic_costchange_bulk" }, false, false),
            new AtomRegistryModuleDescriptor("frame.tactic_atom_mix", AtomRegistryModuleCategory.BodyFrame, 11,
                RegisterRowComposerTacticAtomMix, ResetTacticAtomMixCounters, "C01", "atommix", new[] { "timing.trigger0_tactic_atom_mix" }, false, false),
            // 会话517 M2-03（P-DMG 试点）：`frame.tactic_damage_next` 已退役 —— 不再登记 trigger0_tactic_damage_next 帧；GSC59/GOF30 由唯一正文帧 trigger0_tactic + 表尾新模块 `atom.damage_stun` 接管。
            //   ⛔ 源码 Core/StructuredAbility_AtomComposer_TacticDamageNext.cs 与 RegisterRowComposerTacticDamageNext/ResetTacticDamageNextCounters 原样保留作回退（只摘登记，不删文件）。
            new AtomRegistryModuleDescriptor("frame.active_ability", AtomRegistryModuleCategory.TimingFrame, 14,
                RegisterRowComposerActiveAbility, null, "C10", "atomact", new[] { "timing.trigger400_active_duty_fixed_stun" }, false, false),
            new AtomRegistryModuleDescriptor("frame.eventctx_followup410", AtomRegistryModuleCategory.TimingFrame, 15,
                RegisterRowComposerEventCtxFollowUp410, ResetAtomFollowUp410Counters, "C09", "atomv23", new[] { "timing.trigger410_followup", "atom.Schedule" }, false, false),
            new AtomRegistryModuleDescriptor("atom.draw", AtomRegistryModuleCategory.Atom, 16,
                RegisterRowComposerAtomDraw, null, "C01", null, new[] { "atom.Draw", "draw.top", "draw.tutor" }),
            // 会话517 Wave2 · P-DMG · M2-03：全局通用原子 Damage（Fixed/Range/HandScaled vo80）+ Stun（休眠残块只记不施加）。8 参构造默认 UnifiedBodyAtoms=true/UnifiedBodyCore=false。
            new AtomRegistryModuleDescriptor("atom.damage_stun", AtomRegistryModuleCategory.Atom, 17,
                RegisterRowComposerAtomDamageStun, null, "C01", null, new[] { "atom.Damage", "atom.Stun" }),
            // 会话517 Wave2 · P-SELF · M2-02：全局通用原子 CardEffect（O 线归一化名）的自身通道（ca40 buffSelf：bt1 属性 / bt3 特性）。
            // 8 参构造 ⇒ UnifiedBodyAtoms=true / UnifiedBodyCore=false：不是入口帧、不是内核核心，只由唯一正文帧的通用接管路径经全局原子表调用；
            // 无自有计数（Reset=null；runs/steps/hits/declined/逐原子全走 AtomExecLedger kernel.v23），无自有令牌（LegacyTokenPrefix=null）。
            new AtomRegistryModuleDescriptor("atom.card_effect", AtomRegistryModuleCategory.Atom, 18,
                RegisterRowComposerAtomCardEffect, null, "C01", null, new[] { "atom.CardEffect", "channel.Self.bt1_addStats", "channel.Self.bt3_addTrait" }),
        };

        /// <summary>只读描述符表（唯一登记口）。</summary>
        internal static IReadOnlyList<AtomRegistryModuleDescriptor> AtomRegistryManifestEntries { get { return _atomRegistryManifest; } }

        /// <summary>LineA 槽的复合重置委托：原先硬编码在内核 Reset 里的 7 个 LineA 原子计数 + 该槽注册的 TacticDamageBulk 帧计数（各自 Reset 函数原样调用）。</summary>
        static void ResetRowComposerLineACounters()
        {
            ResetLineAManaBuffCounters();       // LineA.BuffMana
            ResetLineACreateFixedCounters();    // LineA.CreateFixed
            ResetLineARecallCounters();         // LineA.Recall
            ResetLineAAutoPlayCounters();       // LineA.AutoPlayFromHand
            ResetLineAReanimateCounters();      // LineA.Reanimate（内含 ResetLineAReanimateUnitCounters）
            ResetLineASummonVariantCounters();  // LineA.SummonFixed / LineA.VfxOnly
            ResetLineADrawExpandedCounters();   // LineA.DrawExpanded
            ResetTacticDamageBulkCounters();    // 线 A 槽尾注册的 trigger0_tactic_damage_bulk 帧
        }

        // ── Boot 期状态（仅内核读写）────────────────────────────────────────────────────────────────────────────
        static string _atomRegistryBootModuleId;
        static bool _atomComposerBooting;
        static bool _atomComposerRegistrySealed;
        static readonly List<AtomRegistryMember> _atomRegistryMembers = new List<AtomRegistryMember>();

        /// <summary>表是否已封（Boot 完成）。封表后任何注册 API 一律拒绝。</summary>
        internal static bool AtomRegistryIsSealed { get { return _atomComposerRegistrySealed; } }

        internal static void AtomRegistryNoteBootMember(string table, string key, int order)
        {
            if (!_atomComposerBooting || _atomRegistryBootModuleId == null) return;
            _atomRegistryMembers.Add(new AtomRegistryMember(_atomRegistryBootModuleId, table, key, order));
        }

        // ── M1-04：按「登记来源描述符」判断全局原子/适配器是否具备通用正文资格（Boot 后只读；未登记对象一律不合格）──
        internal static AtomRegistryModuleDescriptor AtomRegistryOriginOf(AtomRowHandler handler)
        {
            AtomRegistryModuleDescriptor d; return handler != null && _atomRowHandlerOrigin.TryGetValue(handler, out d) ? d : null;
        }
        internal static AtomRegistryModuleDescriptor AtomRegistryOriginOf(AtomRowTargetAdapter adapter)
        {
            AtomRegistryModuleDescriptor d; return adapter != null && _atomRowTargetAdapterOrigin.TryGetValue(adapter, out d) ? d : null;
        }
        /// <summary>该 handler 可被唯一正文帧的通用接管路径询问/调用（来源模块声明 UnifiedBodyAtoms）。</summary>
        internal static bool AtomRegistryHandlerUnifiedEligible(AtomRowHandler handler)
        {
            var d = AtomRegistryOriginOf(handler); return d != null && d.UnifiedBodyAtoms;
        }
        /// <summary>该 handler 是「新通用原子」（来源模块 UnifiedBodyAtoms 且非内核原生核心）：通用接管至少要有一行由它命中才启动。</summary>
        internal static bool AtomRegistryHandlerUnifiedNew(AtomRowHandler handler)
        {
            var d = AtomRegistryOriginOf(handler); return d != null && d.UnifiedBodyAtoms && !d.UnifiedBodyCore;
        }
        internal static bool AtomRegistryAdapterUnifiedEligible(AtomRowTargetAdapter adapter)
        {
            var d = AtomRegistryOriginOf(adapter); return d != null && d.UnifiedBodyAtoms;
        }

        static void AtomRegistryBootDuplicate(string table, string key)
        {
            string moduleId = _atomRegistryBootModuleId ?? "?";
            throw new InvalidOperationException("原子注册表启动失败：模块 " + moduleId + " 重复登记 " + table + " 键「" + key + "」（Boot 期间重复键一律拒绝；原注册表保持不变直到本次 Boot 中止）");
        }

        // ── 自省（M1-05 预留；全部只读、确定性次序）────────────────────────────────────────────────────────────────
        internal static AtomRegistryMember[] AtomRegistrySelfDescribe()
        {
            AtomComposerEnsureKernel();
            return _atomRegistryMembers.ToArray();
        }

        internal static string[] AtomRegistryRegisteredKinds()
        {
            AtomComposerEnsureKernel();
            var a = new string[_atomRowHandlerOrder.Count];
            for (int i = 0; i < a.Length; i++) a[i] = _atomRowHandlerOrder[i].Kind;
            return a;
        }

        internal static string[] AtomRegistryRegisteredShapes()
        {
            AtomComposerEnsureKernel();
            var a = new string[_atomRowTargetAdapterOrder.Count];
            for (int i = 0; i < a.Length; i++) a[i] = _atomRowTargetAdapterOrder[i].Shape;
            return a;
        }

        internal static string[] AtomRegistryRegisteredFrames()
        {
            AtomComposerEnsureKernel();
            var a = new string[_atomRowEntryFrameOrder.Count];
            for (int i = 0; i < a.Length; i++) a[i] = _atomRowEntryFrameOrder[i].FrameKey;
            return a;
        }

        internal static int[] AtomRegistryRegisteredFrameOrders()
        {
            AtomComposerEnsureKernel();
            var a = new int[_atomRowEntryFrameOrder.Count];
            for (int i = 0; i < a.Length; i++) a[i] = _atomRowEntryFrameOrder[i].Order;
            return a;
        }

        // ── 重复键拒绝的离线演练（不写活表；供 B573 断言）──────────────────────────────────────────────────────────
        /// <summary>干跑登记表：只记键、不碰三张活表。</summary>
        internal sealed class AtomRegistryDryRunTable
        {
            readonly HashSet<string> _kinds = new HashSet<string>(StringComparer.Ordinal);
            readonly HashSet<string> _shapes = new HashSet<string>(StringComparer.Ordinal);
            readonly HashSet<string> _frames = new HashSet<string>(StringComparer.Ordinal);
            internal readonly List<string> Duplicates = new List<string>();
            internal readonly List<string> Accepted = new List<string>();
            internal bool Add(string table, string key)
            {
                HashSet<string> set = table == "handler" ? _kinds : table == "adapter" ? _shapes : _frames;
                if (!set.Add(key)) { Duplicates.Add(table + ":" + key); return false; }
                Accepted.Add(table + ":" + key);
                return true;
            }
        }

        [ThreadStatic] static AtomRegistryDryRunTable _atomRegistryDryRun;

        /// <summary>对给定描述符序列做一次「只验键、不落表」的 Boot 演练：返回重复键列表（空 = 无重复）。活表一字不改。</summary>
        internal static string[] AtomRegistryDryRunValidate(IList<AtomRegistryModuleDescriptor> manifest)
        {
            AtomComposerEnsureKernel();
            if (manifest == null) return new string[0];
            var dry = new AtomRegistryDryRunTable();
            AtomRegistryDryRunTable prev = _atomRegistryDryRun;
            _atomRegistryDryRun = dry;
            try
            {
                for (int i = 0; i < manifest.Count; i++)
                {
                    var d = manifest[i];
                    if (d == null || d.Register == null) continue;
                    d.Register();
                }
            }
            finally { _atomRegistryDryRun = prev; }
            return dry.Duplicates.ToArray();
        }

        /// <summary>干跑：给定描述符序列中能被接受（键唯一）的条目数（不落活表）。</summary>
        internal static int AtomRegistryDryRunAcceptedCount(IList<AtomRegistryModuleDescriptor> manifest)
        {
            AtomComposerEnsureKernel();
            if (manifest == null) return 0;
            var dry = new AtomRegistryDryRunTable();
            AtomRegistryDryRunTable prev = _atomRegistryDryRun;
            _atomRegistryDryRun = dry;
            try { for (int i = 0; i < manifest.Count; i++) { var d = manifest[i]; if (d != null && d.Register != null) d.Register(); } }
            finally { _atomRegistryDryRun = prev; }
            return dry.Accepted.Count;
        }
    }
}
