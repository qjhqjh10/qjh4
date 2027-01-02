// B573_AtomRegistryManifest_Assert.cs — 会话517 · 基础框架 Wave1（线 K）· M1-01 注册表描述符 manifest + M1-02 统一执行上下文 + M1-03 集中 LegacyOwnerGuard
//
// ⚠ Editor 程序集边界（会话517 返工）：本仓没有 InternalsVisibleTo，Editor 断言只能碰产品 public 成员。
//   本文件**只调用** Core/StructuredAbility_AtomKernelForTest.cs 的公共 ForTest 门面（只读快照/干跑/探针/种子）与既有的 public *ForTest 属性；
//   ⛔ 不直接引用任何产品 internal 类型（AtomExecChannel/AtomRowHandler/AtomLegacyOwnerScope/…），不继承 internal 基类。
//
// 被测（只在隔离镜像里）：
//   · Core/StructuredAbility_AtomRegistryManifest.cs（只读描述符表、封表、重复键启动失败、自省、干跑校验）
//   · Core/StructuredAbility_AtomExecLedger.cs（统一执行台账/令牌分配器）+ Core/StructuredAbility_AtomKernelForTest.cs（公共门面）
//   · Core/StructuredAbility_AtomLegacyOwnerGuard.cs（集中只读旧 owner 守卫）
//   · Core/StructuredAbility_AtomComposer.cs（EnsureKernel/Reset/注册 API/DispatchRows/内核计数投影改用上述件）+ 10 个自定义 Dispatch 正文帧 + ActiveAbility。
// 口径：只读；不跑 Unity / 游戏 / Player；不写真目录。期望常量来源：
//   · 注册表键/次序 = 原始未改代码在 net8 跑出的 [DUMPREG] 快照（evidence/registry_groundtruth_original.txt）；
//   · 旧 owner 决策 = 原始未改代码在全卡池上的 [DUMPOWN] 快照（evidence/legacy_owner_groundtruth_original.txt；各作用域条数 + SHA256）。
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B573_AtomRegistryManifest_Assert
{
    const string Tag = "[B573REG]";
    const string KernelCh = "kernel.v23";
    const string FollowUpCh = "frame.eventctx_followup410";
    const string ActiveCh = "frame.active_ability";

    // ── M1-01 现状键（原始代码实测；顺序敏感）────────────────────────────────────────────────────────────
    // 会话517 Wave2 三试点合并实测（P-DRAW Draw / P-DMG Damage+Stun / P-SELF CardEffect）：原 26 handler 中 TacticSelfBuff.AddStats/AddTrait 随退役帧摘除；
    // 表尾按 manifest 追加序新增 Draw,Damage,Stun,CardEffect（28 = 26 − 2 + 4）；其余 24 键序逐字不变。
    static readonly string[] ExpectedKinds =
    {
        "Heal", "AddStats", "AddTrait", "LineA.FixedDamage", "LineA.Stun", "LineA.DrawExpanded", "LineA.Draw", "LineA.RemoveTrait", "LineA.Destroy", "LineA.BuffMana", "LineA.CreateFixed", "LineA.Recall",
        "LineA.AutoPlayFromHand", "LineA.Reanimate", "LineA.SummonFixed", "LineA.VfxOnly", "BuffOthers2.AddStats", "BuffOthers2.AddTrait",
        "LineC.BuffSelfStats", "LineC.BuffSelfTrait", "TacticUtility.ResetDuty", "TacticUtility.HandBuffCost", "TacticCostChange.BuffEffectCost", "EventCtx.FollowUpSchedule",
        "Draw", "Damage", "Stun", "CardEffect",
    };
    static readonly string[] ExpectedShapes =
    {
        "ta30_chosen", "linea_ca0_draw_any", "linea_ca0_draw_expanded", "linea_ca60_mana", "linea_ca100_create_fixed", "linea_ca250_autoplay_ta140", "linea_ta10_only_remnants", "linea_ca70_summon_fixed", "linea_ca3_vfx_neutral",
        "ta10_allfiltered_clean", "ta120_friendly_hero", "ta90_target_if_meets_criteria", "ta110_adjacent_to_chosen", "ta113_adjacent_to_friendly_warlord", "ta115_adjacent_to_enemy_warlord", "ta20_ca40_self", "ta10_enemy_random_crop", "ta10_carrier_allfiltered",
        "tacticutility_ca50_handbuff", "costchange_card_zones", "eventctx_ca320_schedule",
    };
    // 会话517 Wave2 三试点合并实测：帧表 20→17（摘 trigger0_tactic_selfbuff / trigger0_tactic_draw_next / trigger0_tactic_damage_next 三个退役帧位）；其余 17 键序/Order 逐字不变。
    static readonly string[] ExpectedFrames =
    {
        "trigger0_tactic_costchange_bulk", "trigger0_tactic", "trigger0_tactic_damage_bulk", "trigger0_tactic_buffothers_bulk", "trigger0_tactic_buffothers3_bulk", "linea_reanimate_tactic", "linea_summon_variant_tactic",
        "trigger605_faith", "trigger600_spiritstone", "trigger605_tactic_faith", "trigger600_tactic_spiritstone", "trigger690_teleport", "trigger240_whileinplayvariable", "trigger0_tactic_utility_bulk", "trigger0_tactic_atom_mix",
        "trigger400_active_duty_fixed_stun", "trigger0_tactic_followup410",
    };
    static readonly int[] ExpectedFrameOrders = { -20, 0, 5, 5, 6, 40, 44, 100, 100, 100, 100, 100, 100, 100, 120, 130, 130 };

    // 会话517 Wave2 三试点合并实测：manifest 仍 16 条 = 原 16 − 3 退役描述符（frame.tactic_selfbuff / frame.tactic_draw_next / frame.tactic_damage_next）
    // + 表尾追加 3 个新原子描述符（atom.draw Order16 / atom.damage_stun Order17 / atom.card_effect Order18，Category=新增枚举 Atom）。
    // Order 保留历史值（Boot 实序=数组声明序，数值 0,1,2,3,4,6,7,8,9,10,11,14,15,16,17,18 严格递增、非连续：5/12/13 随退役留空）。
    static readonly string[] ExpectedModuleIds =
    {
        "builtin.targets", "builtin.atoms", "builtin.frames", "slot.lineA", "slot.lineB", "frame.buffothers_bulk", "frame.buffothers3", "slot.lineC", "frame.tactic_utility_bulk",
        "frame.tactic_costchange", "frame.tactic_atom_mix", "frame.active_ability", "frame.eventctx_followup410", "atom.draw", "atom.damage_stun", "atom.card_effect",
    };
    static readonly int[] ExpectedModuleOrders = { 0, 1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 14, 15, 16, 17, 18 };
    static readonly string[] ExpectedModuleCategories =
    {
        "Builtin", "Builtin", "Builtin", "Slot", "Slot", "BodyFrame", "BodyFrame", "Slot", "BodyFrame", "BodyFrame", "BodyFrame", "TimingFrame", "TimingFrame", "Atom", "Atom", "Atom",
    };
    // Reset 委托：原 10 个模块带 Reset（旧 17 次硬编码归零的归属）。三试点退役的三帧（selfbuff/draw_next/damage_next）及其 Reset 委托随描述符一并摘除；
    // 现恰 7 个仍受管模块带 Reset（LineA 复合 8 个：7 原子 + 它注册的 DamageBulk 帧）。新三原子无自有计数（Reset=null，逐原子计数全走 kernel.v23）。
    static readonly string[] ExpectedResetIds = { "slot.lineA", "frame.buffothers_bulk", "frame.buffothers3", "frame.tactic_utility_bulk", "frame.tactic_costchange", "frame.tactic_atom_mix", "frame.eventctx_followup410" };
    static readonly string[] ExpectedResetMethods = { "ResetRowComposerLineACounters", "ResetBuffOthersBulkCounters", "ResetBuffOthers3Counters", "ResetTacticUtilityBulkCounters", "ResetTacticCostChangeCounters", "ResetTacticAtomMixCounters", "ResetAtomFollowUp410Counters" };
    // 历史令牌前缀：描述符声明 == 台账通道声明。退役的 atomtsb/atomdrn/atomtdn 不再由描述符声明（台账仍保留三通道声明，见 ManagedChannels）；新三原子沿用 kernel 的 atomv23，无自有前缀。
    static readonly string[] ExpectedPrefixIds = { "frame.buffothers_bulk", "frame.buffothers3", "frame.tactic_utility_bulk", "frame.tactic_costchange", "frame.tactic_atom_mix", "frame.active_ability", "frame.eventctx_followup410" };
    static readonly string[] ExpectedPrefixes = { "atombob", "atombob3", "atomtub", "atomcc", "atommix", "atomact", "atomv23" };

    // ── M1-02 台账通道（描述符 Id 对应）────────────────────────────────────────────────────────────────────
    static readonly string[] ManagedChannels = { KernelCh, "frame.tactic_selfbuff", "frame.buffothers_bulk", "frame.buffothers3", "frame.tactic_utility_bulk", "frame.tactic_costchange", "frame.tactic_atom_mix", "frame.tactic_draw_next", "frame.tactic_damage_next", "frame.tactic_damage_bulk", FollowUpCh };
    // 会话517 Wave2：退役三帧的台账通道声明仍保留（AtomExecLedger 未改，公开 *ForTest 只读投影仍可归零），但已不受 manifest Reset 管辖、生产也不再写入。
    static readonly string[] RetiredChannels = { "frame.tactic_selfbuff", "frame.tactic_draw_next", "frame.tactic_damage_next" };

    // ── M1-03 旧 owner 守卫：原始代码在全卡池上的逐卡决策快照（条数 + 排序后 SHA256）──────────────────────────────
    static readonly string[][] GuardScopes =
    {
        new[] { "BuffOthersBulk", "81", "b8d967979933faf64146b58b9066a516898acf12eab026d78a5142b35e34d10d" },
        new[] { "CostChange", "87", "abd68a0351ba915095bdf0158c51a0a16ee2004c8c9798ffa33c0f2ac38ab2b4" },
        new[] { "TacticAtomMix", "108", "957cebbbb9cc19eb36bad7670807924ce080e2323cb8b97e7cf9497dc0669023" },
        new[] { "TacticDamageBulkAtom", "8", "cb9488f9177b36051d879bcb273d858d9e51e1b6157d7041c9700a85e1abaefa" },
        new[] { "TacticDamageBulk", "30", "d3aa87431bb87d9b59b17d0a106c1b947a36e5cd0b695fdf3bc95e859bbfeede" },
        new[] { "DamageHealYield", "15", "e8234840488b877dc3e0bc3c61482fae3f268fe7820b219eaff6b84bedcb4ab9" },
        new[] { "DrawNextYield", "1", "26c835666d1ea80f42f8feab309ce71fe4c5ef0b8c0e81edba445c2bd641e135" },
    };
    static readonly string[] ScopeNames = { "BuffOthersBulk", "CostChange", "TacticAtomMix", "TacticDamageBulkAtom", "TacticDamageBulk", "DamageHealYield", "DrawNextYield" };

    sealed class Proj
    {
        internal readonly string Name; internal readonly Func<int> Get; internal readonly Action<int> Set;
        internal Proj(string name, Func<int> get, Action<int> set) { Name = name; Get = get; Set = set; }
    }
    // 公共门面种子字段（runs/steps/hits/declined/drift/castSeq 或 extra:<name>）→ 旧 *ForTest 只读投影 应读到同值。
    static Proj S(string channelId, string field, Func<int> legacyGetter)
    {
        return new Proj(field, legacyGetter, v => RuleCore.AtomExecSeedFieldForTest(channelId, field, v));
    }

    static bool Same(string[] a, string[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        return true;
    }
    static string Join(string[] a) { return a == null ? "null" : string.Join(",", a); }
    static string[] SplitLines(string[] lines)
    {
        var list = new List<string>(); if (lines != null) list.AddRange(lines); return list.ToArray();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  M1-01 · 描述符 manifest
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionManifest(OwnerAssertReporter R)
    {
        var m = RuleCore.AtomRegistryManifestForTest();
        R.Ok(m != null && m.Length == 16 && RuleCore.AtomRegistryManifestCountForTest == 16, "m101.manifest.entryCount16", "count=" + (m == null ? -1 : m.Length));
        if (m == null || m.Length != 16) return;
        int idBad = 0, orderBad = 0, catBad = 0, regNull = 0, capBad = 0, timingBad = 0, dupId = 0;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < m.Length; i++)
        {
            var d = m[i];
            if (d.Id != ExpectedModuleIds[i]) idBad++;
            if (d.Order != ExpectedModuleOrders[i]) orderBad++;
            if (d.Category != ExpectedModuleCategories[i]) catBad++;
            if (!d.HasRegister || string.IsNullOrEmpty(d.RegisterMethodName)) regNull++;
            if (d.Capabilities == null || d.Capabilities.Length == 0) capBad++;
            if (string.IsNullOrEmpty(d.Timing)) timingBad++;
            if (!seen.Add(d.Id)) dupId++;
        }
        R.Ok(idBad == 0 && dupId == 0, "m101.manifest.idsStableUniqueInDeclaredOrder", "bad=" + idBad + " dup=" + dupId + " ids=" + Join(ExpectedModuleIds));
        // 原断言为 d.Order==下标（0..15 连续）；退役后保留历史 Order 且非连续，语义不变：声明序=Boot 注册序，逐项精确等于合入后真值（含新原子 16/17/18）。
        R.Ok(orderBad == 0, "m101.manifest.declaredOrdersExactAndInBootOrder.nonContiguousHistoricPlus16_17_18", "bad=" + orderBad);
        R.Ok(catBad == 0, "m101.manifest.categories", "bad=" + catBad);
        R.Ok(regNull == 0, "m101.manifest.allHaveRegisterDelegate", "null=" + regNull);
        R.Ok(capBad == 0 && timingBad == 0, "m101.manifest.capabilityAndTimingFieldsReservedForIntrospection", "capEmpty=" + capBad + " timingEmpty=" + timingBad);

        // Reset 委托：恰好 10 个模块带 Reset（= 旧 17 次硬编码归零的归属）；方法名逐一对应旧 Reset*。
        var resetIds = new List<string>(); var resetMethods = new List<string>();
        for (int i = 0; i < m.Length; i++) if (m[i].HasReset) { resetIds.Add(m[i].Id); resetMethods.Add(m[i].ResetMethodName); }
        R.Ok(Same(resetIds.ToArray(), ExpectedResetIds), "m101.reset.delegatesOn7SurvivingModulesSameOrder.retired3Removed", "got=" + string.Join(",", resetIds));
        R.Ok(Same(resetMethods.ToArray(), ExpectedResetMethods), "m101.reset.methodNamesMatchLegacyResetFunctions.retired3Removed", "got=" + string.Join(",", resetMethods));

        // 历史令牌前缀：描述符声明 == 台账通道声明。
        int pBad = 0; var pGot = new List<string>(); var pIds = new List<string>();
        for (int i = 0; i < m.Length; i++)
        {
            if (m[i].LegacyTokenPrefix == null) continue;
            pIds.Add(m[i].Id); pGot.Add(m[i].LegacyTokenPrefix);
            var snap = RuleCore.AtomExecSnapshotForTest(m[i].Id);
            if (snap == null || !string.Equals(snap.TokenPrefix, m[i].LegacyTokenPrefix, StringComparison.Ordinal)) pBad++;
        }
        R.Ok(Same(pIds.ToArray(), ExpectedPrefixIds) && Same(pGot.ToArray(), ExpectedPrefixes) && pBad == 0, "m101.prefix.legacyTokenPrefixesPreservedInDescriptorsAndLedger", "ids=" + string.Join(",", pIds) + " prefixes=" + string.Join(",", pGot) + " mismatch=" + pBad);
        var allIds = RuleCore.AtomExecDeclaredChannelIdsForTest();
        int managedSeen = 0; foreach (var id in allIds) if (Array.IndexOf(ManagedChannels, id) >= 0) managedSeen++;
        R.Ok(allIds.Length == 12 && managedSeen == 11 && allIds.Length - managedSeen == 1, "m102.ledger.channelTableDeclared12", "channels=" + allIds.Length + " managed=" + managedSeen + " ids=" + Join(allIds));

        // 三张表键与原始代码实测快照逐字一致（含顺序/Order）。
        var kinds = RuleCore.AtomRegistryRegisteredKindsForTest(); var shapes = RuleCore.AtomRegistryRegisteredShapesForTest(); var frames = RuleCore.AtomRegistryRegisteredFramesForTest(); var orders = RuleCore.AtomRegistryRegisteredFrameOrdersForTest();
        R.Ok(Same(kinds, ExpectedKinds) && kinds.Length == 28, "m101.registry.handlers28KindsOrderExact.old26MinusSelfBuff2PlusNew4", "n=" + kinds.Length + " got=" + string.Join(",", kinds));
        R.Ok(Same(shapes, ExpectedShapes) && shapes.Length == 21, "m101.registry.adapters21ShapesOrderExact", "n=" + shapes.Length + " got=" + string.Join(",", shapes));
        R.Ok(Same(frames, ExpectedFrames) && frames.Length == 17, "m101.registry.frames17KeysEvalOrderExact.retired3Removed", "n=" + frames.Length + " got=" + string.Join(",", frames));
        R.Ok(orders != null && orders.Length == ExpectedFrameOrders.Length, "m101.registry.frameOrdersCount", "n=" + (orders == null ? -1 : orders.Length));
        bool ordOk = orders != null && orders.Length == ExpectedFrameOrders.Length;
        for (int i = 0; ordOk && i < orders.Length; i++) if (orders[i] != ExpectedFrameOrders[i]) ordOk = false;
        R.Ok(ordOk, "m101.registry.frameOrdersExactUnchanged", "got=" + (orders == null ? "null" : string.Join(",", orders)));
        R.Ok(RuleCore.AtomRegistryIsSealedForTest, "m101.seal.sealedAfterBoot", "sealed=" + RuleCore.AtomRegistryIsSealedForTest);

        // 自省面（M1-05 预留）：Boot 成员记录 "ModuleId|Table|Key|Order" 自动得出，与三张表闭合。
        var members = RuleCore.AtomRegistryBootMembersForTest();
        int mcH = 0, mcA = 0, mcF = 0, badMod = 0, badKey = 0, badFmt = 0;
        var kindSet = new HashSet<string>(kinds, StringComparer.Ordinal); var shapeSet = new HashSet<string>(shapes, StringComparer.Ordinal); var frameSet = new HashSet<string>(frames, StringComparer.Ordinal);
        var per = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < members.Length; i++)
        {
            var parts = members[i].Split('|');
            if (parts.Length != 4) { badFmt++; continue; }
            string mod = parts[0], table = parts[1], key = parts[2]; int ord; if (!int.TryParse(parts[3], out ord)) { badFmt++; continue; }
            if (Array.IndexOf(ExpectedModuleIds, mod) < 0) badMod++;
            int c; per.TryGetValue(mod, out c); per[mod] = c + 1;
            if (table == "handler") { mcH++; if (!kindSet.Contains(key)) badKey++; }
            else if (table == "adapter") { mcA++; if (!shapeSet.Contains(key)) badKey++; }
            else if (table == "frame") { mcF++; if (!frameSet.Contains(key)) badKey++; }
            else badKey++;
        }
        R.Ok(members.Length == 66 && badFmt == 0 && mcH == 28 && mcA == 21 && mcF == 17 && badMod == 0 && badKey == 0, "m101.introspect.bootMembers66MatchRegistries.h28a21f17", "total=" + members.Length + " handler=" + mcH + " adapter=" + mcA + " frame=" + mcF + " badMod=" + badMod + " badKey=" + badKey + " badFmt=" + badFmt);
        int emptyMod = 0; var perText = new StringBuilder(); for (int i = 0; i < ExpectedModuleIds.Length; i++) { int c; per.TryGetValue(ExpectedModuleIds[i], out c); if (c <= 0) emptyMod++; perText.Append(ExpectedModuleIds[i]).Append('=').Append(c).Append(' '); }
        R.Ok(emptyMod == 0, "m101.introspect.everyModuleRegisteredSomething", perText.ToString());
    }

    static void SectionDuplicateAndSeal(OwnerAssertReporter R)
    {
        var idsAll = (string[])ExpectedModuleIds.Clone();
        var dupFull = RuleCore.AtomRegistryDryRunValidateIdsForTest(idsAll);
        int accFull = RuleCore.AtomRegistryDryRunAcceptedCountIdsForTest(idsAll);
        R.Ok(dupFull != null && dupFull.Length == 0 && accFull == 66, "m101.dryrun.fullManifestNoDuplicate.accepted66.h28a21f17", "dups=" + (dupFull == null ? -1 : dupFull.Length) + " accepted=" + accFull);

        // 同键重复（handler）：builtin.atoms 两次 → Heal/AddStats/AddTrait 三键均被拒。
        var dupH = RuleCore.AtomRegistryDryRunValidateIdsForTest(new[] { "builtin.atoms", "builtin.atoms" });
        R.Ok(dupH != null && dupH.Length == 3 && dupH[0] == "handler:Heal" && dupH[1] == "handler:AddStats" && dupH[2] == "handler:AddTrait", "m101.dup.handlerKeysRejected", "dups=" + Join(dupH));
        R.Ok(RuleCore.AtomRegistryDryRunAcceptedCountIdsForTest(new[] { "builtin.atoms" }) == 3, "m101.dryrun.singleAtomsModuleAccepted3", "accepted=" + RuleCore.AtomRegistryDryRunAcceptedCountIdsForTest(new[] { "builtin.atoms" }));

        // 同键重复（adapter）：builtin.targets 两次 → ta30_chosen 被拒。
        var dupA = RuleCore.AtomRegistryDryRunValidateIdsForTest(new[] { "builtin.targets", "builtin.targets" });
        R.Ok(dupA != null && dupA.Length == 1 && dupA[0] == "adapter:ta30_chosen", "m101.dup.adapterKeyRejected", "dups=" + Join(dupA));
        // 同键重复（frame）：会话517 Wave2 适配——原夹具 frame.tactic_damage_next 随退役帧摘除；改用现 manifest 中「只登记一个入口帧」的 frame.tactic_atom_mix（Order=120）两次 → trigger0_tactic_atom_mix 被拒（重复键拒绝语义不变）。
        var dupF = RuleCore.AtomRegistryDryRunValidateIdsForTest(new[] { "frame.tactic_atom_mix", "frame.tactic_atom_mix" });
        R.Ok(dupF != null && dupF.Length == 1 && dupF[0] == "frame:trigger0_tactic_atom_mix", "m101.dup.frameKeyRejected", "dups=" + Join(dupF));

        // 干跑不动活表：跑完上面若干次后，三张表仍与原始快照逐字一致。
        var kinds = RuleCore.AtomRegistryRegisteredKindsForTest(); var shapes = RuleCore.AtomRegistryRegisteredShapesForTest(); var frames = RuleCore.AtomRegistryRegisteredFramesForTest();
        R.Ok(Same(kinds, ExpectedKinds) && Same(shapes, ExpectedShapes) && Same(frames, ExpectedFrames) && RuleCore.AtomRegistryIsSealedForTest, "m101.dryrun.liveTablesUntouchedStillExact.sealed", "kinds=" + kinds.Length + " shapes=" + shapes.Length + " frames=" + frames.Length);

        // 封表：Boot 之后经真实注册 API 再登记（handler/adapter/frame）一律抛 InvalidOperationException；空参数仍按旧 API 返回 false。
        R.Ok(RuleCore.AtomRegistryNullRegisterReturnsFalseForTest(), "m101.api.nullStillReturnsFalse", "null-safe");
        string ph = RuleCore.AtomRegistryProbeRegisterAfterBootForTest("handler");
        R.Ok(ph != null && ph.StartsWith("THREW_INVALIDOPERATION:", StringComparison.Ordinal) && ph.IndexOf("封表", StringComparison.Ordinal) >= 0, "m101.seal.registerHandlerAfterBootThrows", "probe=" + ph);
        string pa = RuleCore.AtomRegistryProbeRegisterAfterBootForTest("adapter");
        R.Ok(pa != null && pa.StartsWith("THREW_INVALIDOPERATION:", StringComparison.Ordinal) && pa.IndexOf("封表", StringComparison.Ordinal) >= 0, "m101.seal.registerAdapterAfterBootThrows", "probe=" + pa);
        string pf = RuleCore.AtomRegistryProbeRegisterAfterBootForTest("frame");
        R.Ok(pf != null && pf.StartsWith("THREW_INVALIDOPERATION:", StringComparison.Ordinal) && pf.IndexOf("封表", StringComparison.Ordinal) >= 0, "m101.seal.registerFrameAfterBootThrows", "probe=" + pf);
        var kinds2 = RuleCore.AtomRegistryRegisteredKindsForTest(); var shapes2 = RuleCore.AtomRegistryRegisteredShapesForTest(); var frames2 = RuleCore.AtomRegistryRegisteredFramesForTest();
        R.Ok(Same(kinds2, ExpectedKinds) && Same(shapes2, ExpectedShapes) && Same(frames2, ExpectedFrames), "m101.seal.rejectedRegistrationsLeftTablesUnchanged", "k=" + kinds2.Length + " s=" + shapes2.Length + " f=" + frames2.Length);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  M1-02 · 统一执行上下文：台账语义 + 令牌分配 + 旧 ForTest 只读投影
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static int AR(RuleCore.AtomExecChannelSnapshotForTest s, string atom) { return s == null ? -1 : s.AtomRunsOf(atom); }
    static int AIdx(RuleCore.AtomExecChannelSnapshotForTest s, string atom) { return s == null || s.AtomNames == null ? -1 : Array.IndexOf(s.AtomNames, atom); }
    static int ASteps(RuleCore.AtomExecChannelSnapshotForTest s, string atom) { int i = AIdx(s, atom); return i < 0 ? -1 : s.AtomSteps[i]; }
    static int AHits(RuleCore.AtomExecChannelSnapshotForTest s, string atom) { int i = AIdx(s, atom); return i < 0 ? -1 : s.AtomHits[i]; }
    static int ADeclined(RuleCore.AtomExecChannelSnapshotForTest s, string atom) { int i = AIdx(s, atom); return i < 0 ? -1 : s.AtomDeclined[i]; }
    static string Desc(RuleCore.AtomExecChannelSnapshotForTest s) { return "runs=" + s.Runs + " steps=" + s.Steps + " hits=" + s.Hits + " declined=" + s.Declined + " drift=" + s.Drift + " castSeq=" + s.CastSeq + " atoms=[" + s.AtomsText + "]"; }

    static void SectionLedgerUnit(OwnerAssertReporter R)
    {
        RuleCore.AtomExecResetChannelForTest(KernelCh);
        var run = RuleCore.AtomExecBeginRunForTest(KernelCh, "CARDX");
        var k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Runs == 1 && k.Steps == 0 && run.CastToken == "atomv23:CARDX#1", "m102.run.beginCountsRunAllocatesToken.atomv23", "runs=" + k.Runs + " token=" + run.CastToken);
        string a = run.Step("B573.Atom");
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(a == "B573.Atom" && k.Steps == 1 && AR(k, "B573.Atom") == 1 && ASteps(k, "B573.Atom") == 1 && AHits(k, "B573.Atom") == 0 && ADeclined(k, "B573.Atom") == 0, "m102.atom.stepRecordedByAtomName", Desc(k));
        run.StepDone(a, 0);
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(AHits(k, "B573.Atom") == 0 && ADeclined(k, "B573.Atom") == 1 && k.Hits == 0 && k.Declined == 0, "m102.atom.zeroHitStepDeclinedOnAtomOnly", Desc(k));
        run.Step("B573.Atom"); run.StepDone(a, 3);
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Steps == 2 && AR(k, "B573.Atom") == 1 && ASteps(k, "B573.Atom") == 2 && AHits(k, "B573.Atom") == 3 && ADeclined(k, "B573.Atom") == 1, "m102.atom.sameAtomSecondStepRunsStaysOne", Desc(k));
        string b = run.Step("B573.Other"); run.StepDone(b, 2);
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Steps == 3 && AR(k, "B573.Other") == 1 && ASteps(k, "B573.Other") == 1 && AHits(k, "B573.Other") == 2 && ADeclined(k, "B573.Other") == 0, "m102.atom.secondAtomTrackedSeparately", k.AtomsText);
        run.Finish(5);
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Hits == 5 && k.Declined == 0 && k.Runs == 1 && k.Steps == 3, "m102.run.finishAddsChannelHits", Desc(k));
        R.Ok(k.AtomsText == "B573.Atom(runs=1 steps=2 hits=3 declined=1 drift=0); B573.Other(runs=1 steps=1 hits=2 declined=0 drift=0)", "m102.atom.atomsTextFirstSeenOrderAndCounts", k.AtomsText);
        var run2 = RuleCore.AtomExecBeginRunForTest(KernelCh, "CARDY");
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(run2.CastToken == "atomv23:CARDY#2" && k.Runs == 2, "m102.run.secondRunNextSeq", "token=" + run2.CastToken + " runs=" + k.Runs);
        run2.Step("B573.Other"); run2.StepDone("B573.Other", 0); run2.Finish(0);
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Hits == 5 && k.Declined == 1 && AR(k, "B573.Other") == 2 && ASteps(k, "B573.Other") == 2 && ADeclined(k, "B573.Other") == 1, "m102.run.zeroTotalHitsDeclinesChannelOnce", Desc(k));
        bool d1 = RuleCore.AtomExecNoteDriftForTest(KernelCh, "CARDZ", "why-one"), d2 = RuleCore.AtomExecNoteDriftForTest(KernelCh, "CARDZ", "why-one"), d3 = RuleCore.AtomExecNoteDriftForTest(KernelCh, "CARDZ", "why-two");
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(d1 && !d2 && d3 && k.Drift == 2, "m102.drift.sameCardSameWhyDeduped.differentWhyCounts", "d1=" + d1 + " d2=" + d2 + " d3=" + d3 + " drift=" + k.Drift);
        RuleCore.AtomExecResetChannelForTest(KernelCh);
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        bool reNote = RuleCore.AtomExecNoteDriftForTest(KernelCh, "CARDZ", "why-one");
        R.Ok(k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Drift == 0 && k.CastSeq == 0 && k.AtomsText == "" && k.NonZeroCount() == 0 && reNote, "m102.reset.channelFullyCleared.dedupeForgotten", Desc(k) + " reNote=" + reNote);
        RuleCore.AtomExecResetChannelForTest(KernelCh);

        // 每个受管通道：令牌 = <历史前缀>:<CardId>#<自增序号>；FollowUp410 借内核序号（自有 CastSeq 不动）。
        int tokBad = 0; var tokDetail = new StringBuilder();
        for (int i = 0; i < ManagedChannels.Length; i++)
        {
            string id = ManagedChannels[i];
            RuleCore.AtomExecResetChannelForTest(KernelCh); RuleCore.AtomExecResetChannelForTest(id);
            string pre = RuleCore.AtomExecSnapshotForTest(id).TokenPrefix;
            string t1 = RuleCore.AtomExecNextTokenForTest(id, "Z"); string t2 = RuleCore.AtomExecNextTokenForTest(id, "Z");
            var cs = RuleCore.AtomExecSnapshotForTest(id); var ks = RuleCore.AtomExecSnapshotForTest(KernelCh);
            bool owns = id != FollowUpCh;
            bool ok = t1 == pre + ":Z#1" && t2 == pre + ":Z#2" && (owns ? (cs.CastSeq == 2) : (cs.CastSeq == 0 && ks.CastSeq == 2));
            if (!ok) { tokBad++; tokDetail.Append(id).Append("→").Append(t1).Append(",").Append(t2).Append("; "); }
            RuleCore.AtomExecResetChannelForTest(id); RuleCore.AtomExecResetChannelForTest(KernelCh);
        }
        R.Ok(tokBad == 0, "m102.token.everyChannelHistoricalPrefixAndOwnSeq.followupBorrowsKernelSeq", "bad=" + tokBad + " " + tokDetail);

        // BeginRun 只动本通道 Runs：分族帧令牌/计数不串内核。
        string dnId = "frame.tactic_draw_next";
        RuleCore.AtomExecResetChannelForTest(dnId); RuleCore.AtomExecResetChannelForTest(KernelCh);
        var fr = RuleCore.AtomExecBeginRunForTest(dnId, "C1");
        var dns = RuleCore.AtomExecSnapshotForTest(dnId); var ksn = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(fr.CastToken == "atomdrn:C1#1" && dns.Runs == 1 && dns.CastSeq == 1 && ksn.Runs == 0 && ksn.CastSeq == 0, "m102.run.frameChannelIsolatedFromKernel", "token=" + fr.CastToken + " dnRuns=" + dns.Runs + " kRuns=" + ksn.Runs + " kSeq=" + ksn.CastSeq);
        RuleCore.AtomExecResetChannelForTest(dnId);

        // NoteDirectStep（FollowUp 出队重放走内核行的口径）：只加 steps/逐原子，不加内核 runs/declined。
        RuleCore.AtomExecResetChannelForTest(KernelCh);
        RuleCore.AtomExecNoteDirectStepForTest(KernelCh, "Heal", 0);
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Runs == 0 && k.Steps == 1 && k.Hits == 0 && k.Declined == 0 && AR(k, "Heal") == 0 && ASteps(k, "Heal") == 1 && ADeclined(k, "Heal") == 1, "m102.directStep.followupReplayCountsStepsAndAtomNotRuns", Desc(k));
        RuleCore.AtomExecResetChannelForTest(KernelCh);
    }

    static void CheckProjection(OwnerAssertReporter R, string scope, string ch, Proj[] fields)
    {
        RuleCore.AtomExecResetChannelForTest(ch);
        int bad = 0; var detail = new StringBuilder();
        for (int i = 0; i < fields.Length; i++) fields[i].Set(101 + i);
        for (int i = 0; i < fields.Length; i++) { int got = fields[i].Get(); if (got != 101 + i) { bad++; detail.Append(fields[i].Name).Append("=").Append(got).Append("(want ").Append(101 + i).Append(") "); } }
        R.Ok(bad == 0, "m102.proj." + scope + ".legacyForTestReadsLedgerChannel", "fields=" + fields.Length + " bad=" + bad + " " + detail);
        RuleCore.AtomExecResetChannelForTest(ch);
        int nz = 0; for (int i = 0; i < fields.Length; i++) if (fields[i].Get() != 0) nz++;
        R.Ok(nz == 0, "m102.proj." + scope + ".channelResetZeroesLegacyProjections", "nonzero=" + nz);
    }

    static void SectionProjection(OwnerAssertReporter R)
    {
        // 内核 v23 九计数（旧 9 个 ForTest 名不变）
        CheckProjection(R, "kernel", KernelCh, new[]
        {
            S(KernelCh, "runs", () => RuleCore.StructuredAtomRowComposerRunsForTest), S(KernelCh, "steps", () => RuleCore.StructuredAtomRowComposerStepsForTest), S(KernelCh, "hits", () => RuleCore.StructuredAtomRowComposerHitsForTest),
            S(KernelCh, "declined", () => RuleCore.StructuredAtomRowComposerDeclinedForTest), S(KernelCh, "drift", () => RuleCore.StructuredAtomRowComposerDriftForTest),
            S(KernelCh, "extra:healCalls", () => RuleCore.StructuredAtomRowComposerHealsForTest), S(KernelCh, "extra:healActual", () => RuleCore.StructuredAtomRowComposerHealActualForTest),
            S(KernelCh, "extra:statHits", () => RuleCore.StructuredAtomRowComposerStatHitsForTest), S(KernelCh, "extra:traitHits", () => RuleCore.StructuredAtomRowComposerTraitHitsForTest),
        });

        string sb = "frame.tactic_selfbuff";
        CheckProjection(R, "selfbuff", sb, new[]
        {
            S(sb, "runs", () => RuleCore.StructuredTacticSelfBuffRunsForTest), S(sb, "steps", () => RuleCore.StructuredTacticSelfBuffStepsForTest), S(sb, "hits", () => RuleCore.StructuredTacticSelfBuffHitsForTest),
            S(sb, "declined", () => RuleCore.StructuredTacticSelfBuffDeclinedForTest), S(sb, "drift", () => RuleCore.StructuredTacticSelfBuffDriftRejectsForTest),
            S(sb, "extra:statHits", () => RuleCore.StructuredTacticSelfBuffStatHitsForTest), S(sb, "extra:traitHits", () => RuleCore.StructuredTacticSelfBuffTraitHitsForTest),
        });

        string bo2 = "frame.buffothers_bulk";
        CheckProjection(R, "buffothers2", bo2, new[]
        {
            S(bo2, "runs", () => RuleCore.StructuredBuffOthersBulkRunsForTest), S(bo2, "steps", () => RuleCore.StructuredBuffOthersBulkStepsForTest), S(bo2, "hits", () => RuleCore.StructuredBuffOthersBulkHitsForTest),
            S(bo2, "declined", () => RuleCore.StructuredBuffOthersBulkDeclinedForTest), S(bo2, "drift", () => RuleCore.StructuredBuffOthersBulkDriftRejectsForTest),
            S(bo2, "extra:statHits", () => RuleCore.StructuredBuffOthersBulkStatHitsForTest), S(bo2, "extra:traitHits", () => RuleCore.StructuredBuffOthersBulkTraitHitsForTest),
        });

        string bo3 = "frame.buffothers3";
        CheckProjection(R, "buffothers3", bo3, new[]
        {
            S(bo3, "runs", () => RuleCore.StructuredBuffOthers3RunsForTest), S(bo3, "steps", () => RuleCore.StructuredBuffOthers3StepsForTest), S(bo3, "hits", () => RuleCore.StructuredBuffOthers3HitsForTest),
            S(bo3, "declined", () => RuleCore.StructuredBuffOthers3DeclinedForTest), S(bo3, "drift", () => RuleCore.StructuredBuffOthers3DriftRejectsForTest),
            S(bo3, "extra:statHits", () => RuleCore.StructuredBuffOthers3StatHitsForTest), S(bo3, "extra:traitHits", () => RuleCore.StructuredBuffOthers3TraitHitsForTest),
        });

        string ut = "frame.tactic_utility_bulk";
        CheckProjection(R, "utilitybulk", ut, new[]
        {
            S(ut, "runs", () => RuleCore.StructuredTacticUtilityRunsForTest), S(ut, "steps", () => RuleCore.StructuredTacticUtilityStepsForTest), S(ut, "hits", () => RuleCore.StructuredTacticUtilityHitsForTest),
            S(ut, "declined", () => RuleCore.StructuredTacticUtilityDeclinedForTest), S(ut, "drift", () => RuleCore.StructuredTacticUtilityDriftRejectsForTest),
            S(ut, "extra:resetDutyHits", () => RuleCore.StructuredTacticUtilityResetHitsForTest), S(ut, "extra:handBuffHits", () => RuleCore.StructuredTacticUtilityHandBuffHitsForTest),
        });

        string cc = "frame.tactic_costchange";
        CheckProjection(R, "costchange", cc, new[]
        {
            S(cc, "runs", () => RuleCore.StructuredTacticCostChangeRunsForTest), S(cc, "steps", () => RuleCore.StructuredTacticCostChangeStepsForTest), S(cc, "hits", () => RuleCore.StructuredTacticCostChangeHitsForTest),
            S(cc, "declined", () => RuleCore.StructuredTacticCostChangeDeclinedForTest), S(cc, "drift", () => RuleCore.StructuredTacticCostChangeDriftRejectsForTest),
            S(cc, "extra:cardsPinned", () => RuleCore.StructuredTacticCostChangeCardsPinnedForTest),
        });

        string mx = "frame.tactic_atom_mix";
        CheckProjection(R, "atommix", mx, new[]
        {
            S(mx, "runs", () => RuleCore.StructuredTacticAtomMixRunsForTest), S(mx, "steps", () => RuleCore.StructuredTacticAtomMixStepsForTest), S(mx, "hits", () => RuleCore.StructuredTacticAtomMixHitsForTest),
            S(mx, "declined", () => RuleCore.StructuredTacticAtomMixDeclinedForTest), S(mx, "drift", () => RuleCore.StructuredTacticAtomMixDriftRejectsForTest),
        });

        string dr = "frame.tactic_draw_next";
        CheckProjection(R, "drawnext", dr, new[]
        {
            S(dr, "runs", () => RuleCore.StructuredTacticDrawNextRunsForTest), S(dr, "steps", () => RuleCore.StructuredTacticDrawNextStepsForTest), S(dr, "hits", () => RuleCore.StructuredTacticDrawNextHitsForTest),
            S(dr, "declined", () => RuleCore.StructuredTacticDrawNextDeclinedForTest), S(dr, "drift", () => RuleCore.StructuredTacticDrawNextDriftRejectsForTest),
        });

        string dn = "frame.tactic_damage_next";
        CheckProjection(R, "damagenext", dn, new[]
        {
            S(dn, "runs", () => RuleCore.StructuredTacticDamageNextRunsForTest), S(dn, "steps", () => RuleCore.StructuredTacticDamageNextStepsForTest), S(dn, "hits", () => RuleCore.StructuredTacticDamageNextHitsForTest),
            S(dn, "declined", () => RuleCore.StructuredTacticDamageNextDeclinedForTest), S(dn, "drift", () => RuleCore.StructuredTacticDamageNextDriftRejectsForTest),
            S(dn, "extra:handScaledRows", () => RuleCore.StructuredTacticDamageNextHandScaledRowsForTest), S(dn, "extra:stunRows", () => RuleCore.StructuredTacticDamageNextStunRowsForTest),
            S(dn, "extra:hurtCalls", () => RuleCore.StructuredTacticDamageNextHurtCallsForTest), S(dn, "extra:stunCalls", () => RuleCore.StructuredTacticDamageNextStunCallsForTest),
        });

        string db = "frame.tactic_damage_bulk";
        CheckProjection(R, "damagebulk", db, new[]
        {
            S(db, "runs", () => RuleCore.StructuredTacticDamageBulkRunsForTest), S(db, "steps", () => RuleCore.StructuredTacticDamageBulkStepsForTest), S(db, "hits", () => RuleCore.StructuredTacticDamageBulkHitsForTest),
            S(db, "declined", () => RuleCore.StructuredTacticDamageBulkDeclinedForTest), S(db, "drift", () => RuleCore.StructuredTacticDamageBulkDriftRejectsForTest),
            S(db, "extra:rolls", () => RuleCore.StructuredTacticDamageBulkRollsForTest),
        });

        CheckProjection(R, "active", ActiveCh, new[]
        {
            S(ActiveCh, "runs", () => RuleCore.ActiveAtomExecutionsForTest), S(ActiveCh, "steps", () => RuleCore.ActiveAtomStepsForTest), S(ActiveCh, "hits", () => RuleCore.ActiveAtomHitsForTest),
            S(ActiveCh, "declined", () => RuleCore.ActiveAtomDeclinesForTest), S(ActiveCh, "drift", () => RuleCore.ActiveAtomDriftRejectsForTest), S(ActiveCh, "extra:attempts", () => RuleCore.ActiveAtomAttemptsForTest),
        });

        CheckProjection(R, "followup410", FollowUpCh, new[]
        {
            S(FollowUpCh, "runs", () => RuleCore.AtomFollowUp410RunsForTest), S(FollowUpCh, "steps", () => RuleCore.AtomFollowUp410StepsForTest), S(FollowUpCh, "drift", () => RuleCore.AtomFollowUp410DriftForTest),
            S(FollowUpCh, "extra:scheduled", () => RuleCore.AtomFollowUp410ScheduledForTest), S(FollowUpCh, "extra:dequeued", () => RuleCore.AtomFollowUp410DequeuedForTest),
            S(FollowUpCh, "extra:gatePass", () => RuleCore.AtomFollowUp410GatePassForTest), S(FollowUpCh, "extra:gateReject", () => RuleCore.AtomFollowUp410GateRejectForTest),
            S(FollowUpCh, "extra:gateUnsupported", () => RuleCore.AtomFollowUp410GateUnsupportedForTest), S(FollowUpCh, "extra:followHits", () => RuleCore.AtomFollowUp410FollowHitsForTest),
        });
        RuleCore.AtomExecResetChannelForTest(KernelCh);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  M1-01/M1-02 · Reset 走描述符：一次清空受管通道；两次幂等；Active 与旧行为一致不被内核 Reset 清
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionReset(OwnerAssertReporter R)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest();
        for (int i = 0; i < ManagedChannels.Length; i++) RuleCore.AtomExecDirtyChannelForTest(ManagedChannels[i]);
        int retiredDirtySeeded = 0; for (int i = 0; i < RetiredChannels.Length; i++) if (RuleCore.AtomExecSnapshotForTest(RetiredChannels[i]).NonZeroCount() != 0) retiredDirtySeeded++;
        RuleCore.AtomExecDirtyChannelForTest(ActiveCh);
        var acBefore = RuleCore.AtomExecSnapshotForTest(ActiveCh);
        int activeBefore = acBefore.NonZeroCount();
        R.Ok(activeBefore == 26, "m102.reset.precondition.dirtyChannelsAndActive", "activeDirtyItems=" + activeBefore + " (6 scalars + 19 extras + 1 atom probe) " + Desc(acBefore));

        RuleCore.ResetStructuredAtomRowComposerForTest();
        // 会话517 Wave2 最小原位适配（三试点合并实测）：manifest Reset 只按仍带 Reset 委托的 7 个描述符清理受管通道。
        // 受管且受清 8 条 = kernel.v23 + buffothers_bulk + buffothers3 + utility_bulk + costchange + atom_mix + damage_bulk（LineA 复合 Reset 清）+ followup410；
        // 退役三帧 atomtsb/atomdrn/atomtdn（frame.tactic_selfbuff / frame.tactic_draw_next / frame.tactic_damage_next）不再有描述符/Reset 委托：仍被台账声明、但生产不再写入、也不随 manifest Reset —— 本轮灌脏后应原样保留（非零）。
        int left = 0; var detail = new StringBuilder();
        for (int i = 0; i < ManagedChannels.Length; i++)
        {
            if (Array.IndexOf(RetiredChannels, ManagedChannels[i]) >= 0) continue;
            var s = RuleCore.AtomExecSnapshotForTest(ManagedChannels[i]); int nz = s.NonZeroCount(); if (nz != 0) { left++; detail.Append(s.Id).Append("=").Append(nz).Append("; "); }
        }
        int retiredStillDirty = 0; var retiredDetail = new StringBuilder();
        for (int i = 0; i < RetiredChannels.Length; i++)
        {
            var s = RuleCore.AtomExecSnapshotForTest(RetiredChannels[i]); int nz = s.NonZeroCount(); if (nz != 0) retiredStillDirty++; retiredDetail.Append(s.Id).Append("=").Append(nz).Append("; ");
        }
        R.Ok(left == 0 && retiredDirtySeeded == 3 && retiredStillDirty == 3, "m102.reset.kernelResetClearsAll8ManagedChannelsViaDescriptors.retired3NotManagedUntouched", "stillDirty=" + left + " " + detail + " retiredSeeded=" + retiredDirtySeeded + " retiredAfterReset=" + retiredStillDirty + " " + retiredDetail);
        var acAfter = RuleCore.AtomExecSnapshotForTest(ActiveCh);
        R.Ok(acAfter.NonZeroCount() == activeBefore && acAfter.Runs == 3 && acAfter.Steps == 4 && acAfter.Hits == 5 && acAfter.Declined == 6 && acAfter.Drift == 8 && acAfter.CastSeq == 8 && acAfter.Extra("attempts") == 9 && acAfter.Extra("statHits") == 9 && AR(acAfter, "B573Probe") == 1, "m102.reset.activeChannelNotTouchedByKernelResetLegacyParity", "before=" + activeBefore + " after=" + acAfter.NonZeroCount() + " " + Desc(acAfter));

        RuleCore.ResetStructuredAtomRowComposerForTest();   // 第二次：幂等
        int left2 = 0; for (int i = 0; i < ManagedChannels.Length; i++) { if (Array.IndexOf(RetiredChannels, ManagedChannels[i]) >= 0) continue; if (RuleCore.AtomExecSnapshotForTest(ManagedChannels[i]).NonZeroCount() != 0) left2++; }
        int retiredStillDirty2 = 0; for (int i = 0; i < RetiredChannels.Length; i++) if (RuleCore.AtomExecSnapshotForTest(RetiredChannels[i]).NonZeroCount() != 0) retiredStillDirty2++;
        var acAfter2 = RuleCore.AtomExecSnapshotForTest(ActiveCh);
        R.Ok(left2 == 0 && retiredStillDirty2 == 3 && acAfter2.NonZeroCount() == activeBefore && acAfter2.Runs == 3 && acAfter2.Steps == 4, "m102.reset.secondKernelResetIdempotent.staysZeroActiveUntouched.retiredStillNotManaged", "dirtyAfter2nd=" + left2 + " retiredAfter2nd=" + retiredStillDirty2 + " activeRuns=" + acAfter2.Runs + " activeSteps=" + acAfter2.Steps);

        RuleCore.ResetActiveAtomForTest();
        var acReset = RuleCore.AtomExecSnapshotForTest(ActiveCh);
        R.Ok(acReset.NonZeroCount() == 0 && RuleCore.ActiveAtomAttemptsForTest == 0 && RuleCore.ActiveAtomExecutionsForTest == 0 && RuleCore.ActiveAtomStepsForTest == 0 && RuleCore.ActiveAtomHitsForTest == 0 && RuleCore.ActiveAtomDeclinesForTest == 0 && RuleCore.ActiveAtomDriftRejectsForTest == 0, "m102.reset.activeOwnResetClearsItsLedgerChannel", Desc(acReset));
        // 逐通道自清（通道 Reset 完整可重复）。
        int bad = 0; for (int i = 0; i < ManagedChannels.Length; i++) { string id = ManagedChannels[i]; RuleCore.AtomExecDirtyChannelForTest(id); RuleCore.AtomExecResetChannelForTest(id); if (RuleCore.AtomExecSnapshotForTest(id).NonZeroCount() != 0) bad++; }
        R.Ok(bad == 0, "m102.reset.channelResetIsCompleteAndRepeatable", "bad=" + bad);
        RuleCore.ResetStructuredAtomRowComposerForTest();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  M1-02 · 真实出牌：内核 v23 行原子经台账记账，旧 9 个 ForTest 读到的值与台账/旧口径一致，令牌 atomv23:TL43#seq
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B573_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B573_HERO0") }, new List<CardDef> { Hero("B573_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int PlayTacticAt(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int placed; int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool SrcHas(UnitState u, string needle)
    {
        if (u == null || u.TempBuffs == null || needle == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && b.Src != null && b.Src.IndexOf(needle, StringComparison.Ordinal) >= 0) return true; }
        return false;
    }
    static int CountLog(BattleContext ctx, string needle)
    {
        int n = 0; if (ctx == null || ctx.Events == null) return n;
        for (int i = 0; i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(needle, StringComparison.Ordinal) >= 0) n++;
        return n;
    }

    static void SectionRealDispatch(OwnerAssertReporter R)
    {
        var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
        var card = Get(pool, "TL43");
        R.Ok(pool != null && pool.Count >= 1142 && card != null, "m102.real.hostPoolAndTL43", "pool=" + (pool == null ? -1 : pool.Count) + " TL43=" + (card != null));
        if (card == null) return;
        RuleCore.ResetStructuredAtomRowComposerForTest();

        // A：TL43 自然打出，目标 1/4 血 → Heal actual=3（stepHits1）+ AddStats（stepHits1）；token atomv23:TL43#1。
        var ctxA = Ctx(pool, 57301);
        var chA = Place(ctxA, 0, 2, Troop("B573_TL43_TARGET_A", 2, 4, 1));
        Place(ctxA, 0, 6, Troop("B573_TL43_OTHER_A", 3, 5, 1));
        Place(ctxA, 1, 0, Troop("B573_TL43_ENEMY_A", 2, 4, 1));
        chA.Health = 1;
        int codeA = PlayTacticAt(ctxA, card, 2);
        R.Ok(codeA == RuleCodes.OK && chA.Health == 4 && chA.IsAlive && SrcHas(chA, "atomv23:TL43#1"), "m102.real.A.tl43NaturalPlay.heal3.ledgerTokenAtomv23Seq1", "code=" + codeA + " hp=" + chA.Health + " src1=" + SrcHas(chA, "atomv23:TL43#1"));
        var k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Runs == 1 && k.Steps == 2 && k.Hits == 2 && k.Declined == 0 && k.Drift == 0 && k.CastSeq == 1, "m102.real.A.kernelChannelCounts", Desc(k));
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == 2 && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0
            && RuleCore.StructuredAtomRowComposerHealsForTest == 1 && RuleCore.StructuredAtomRowComposerHealActualForTest == 3 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 1 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0,
            "m102.real.A.legacy9ForTestProjections.runs1steps2hits2heals1healActual3statHits1", "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " heals=" + RuleCore.StructuredAtomRowComposerHealsForTest + " healActual=" + RuleCore.StructuredAtomRowComposerHealActualForTest + " statHits=" + RuleCore.StructuredAtomRowComposerStatHitsForTest);
        R.Ok(AR(k, "Heal") == 1 && ASteps(k, "Heal") == 1 && AHits(k, "Heal") == 1 && ADeclined(k, "Heal") == 0 && AR(k, "AddStats") == 1 && ASteps(k, "AddStats") == 1 && AHits(k, "AddStats") == 1 && ADeclined(k, "AddStats") == 0, "m102.real.A.perAtomHealAndAddStats", k.AtomsText);
        R.Ok(CountLog(ctxA, "runs=1 steps=2 hits=2 declined=0 drift=0 heals=1 healActual=3 statHits=1 traitHits=0") >= 1, "m102.real.A.loggedCountersSameAsLedger", "logHits=" + CountLog(ctxA, "runs=1 steps=2 hits=2 declined=0 drift=0 heals=1 healActual=3 statHits=1 traitHits=0"));

        // B：不 Reset，续打第二张 TL43（满血目标 actual=0 → 该步 hits0，但整次总 hits=1 不 declined）；令牌序号续 #2；累计 runs2 steps4 hits3 heals2 healActual3 statHits2。
        var ctxB = Ctx(pool, 57302);
        var chB = Place(ctxB, 0, 2, Troop("B573_TL43_TARGET_B", 2, 4, 1));
        Place(ctxB, 0, 6, Troop("B573_TL43_OTHER_B", 3, 5, 1));
        Place(ctxB, 1, 0, Troop("B573_TL43_ENEMY_B", 2, 4, 1));
        int codeB = PlayTacticAt(ctxB, card, 2);
        R.Ok(codeB == RuleCodes.OK && chB.Health == 4 && chB.Attack == 2 + 2 && SrcHas(chB, "atomv23:TL43#2"), "m102.real.B.secondNaturalPlay.fullHealthActual0.statApplied.ledgerTokenSeq2", "code=" + codeB + " hp=" + chB.Health + " atk=" + chB.Attack + " src2=" + SrcHas(chB, "atomv23:TL43#2"));
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(k.Runs == 2 && k.Steps == 4 && k.Hits == 3 && k.Declined == 0 && k.Drift == 0 && k.CastSeq == 2, "m102.real.B.cumulativeKernelChannelCounts", Desc(k));
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 2 && RuleCore.StructuredAtomRowComposerStepsForTest == 4 && RuleCore.StructuredAtomRowComposerHitsForTest == 3 && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 2 && RuleCore.StructuredAtomRowComposerHealActualForTest == 3 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 2,
            "m102.real.B.cumulativeLegacyProjections.runs2steps4hits3declined0heals2healActual3statHits2", "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " declined=" + RuleCore.StructuredAtomRowComposerDeclinedForTest + " heals=" + RuleCore.StructuredAtomRowComposerHealsForTest + " healActual=" + RuleCore.StructuredAtomRowComposerHealActualForTest + " statHits=" + RuleCore.StructuredAtomRowComposerStatHitsForTest);
        R.Ok(AR(k, "Heal") == 2 && ASteps(k, "Heal") == 2 && AHits(k, "Heal") == 1 && ADeclined(k, "Heal") == 1 && AR(k, "AddStats") == 2 && ASteps(k, "AddStats") == 2 && AHits(k, "AddStats") == 2 && ADeclined(k, "AddStats") == 0, "m102.real.B.perAtomCounters.heal0HitDeclined.addStats2Hits", k.AtomsText);

        RuleCore.ResetStructuredAtomRowComposerForTest();
        k = RuleCore.AtomExecSnapshotForTest(KernelCh);
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 0 && RuleCore.StructuredAtomRowComposerStepsForTest == 0 && RuleCore.StructuredAtomRowComposerHitsForTest == 0 && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerHealActualForTest == 0 && k.AtomsText == "" && k.CastSeq == 0 && k.NonZeroCount() == 0, "m102.real.afterResetAllZeroAtomsEmptySeqZero", Desc(k));
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  M1-03 · 集中 LegacyOwnerGuard：规则表/整池逐卡决策 == 原始实现快照
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static string Sha256Lines(List<string> lines)
    {
        lines.Sort(StringComparer.Ordinal);
        string joined = string.Join("\n", lines);
        using (var sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(joined));
            var sb = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
            return sb.ToString();
        }
    }

    static void SectionGuard(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 规则表结构（公共摘要 "Scope|RuleId|Owner|FixedReason"）
        R.Ok(RuleCore.AtomLegacyOwnerRuleCountForTest == 35, "m103.guard.ruleCount35", "count=" + RuleCore.AtomLegacyOwnerRuleCountForTest);
        var expectCounts = new Dictionary<string, int> { { "BuffOthersBulk", 11 }, { "CostChange", 13 }, { "TacticAtomMix", 4 }, { "TacticDamageBulkAtom", 2 }, { "TacticDamageBulk", 3 }, { "DamageHealYield", 1 }, { "DrawNextYield", 1 } };
        var table = RuleCore.AtomLegacyOwnerRuleTableForTest();
        var gotCounts = new Dictionary<string, int>(StringComparer.Ordinal); var ids = new HashSet<string>(StringComparer.Ordinal);
        int cntBad = 0, idDup = 0, fmtBad = 0;
        for (int i = 0; i < table.Length; i++)
        {
            var p = table[i].Split('|'); if (p.Length != 4) { fmtBad++; continue; }
            string scope = p[0], ruleId = p[1], owner = p[2];
            int c; gotCounts.TryGetValue(scope, out c); gotCounts[scope] = c + 1;
            if (!ids.Add(ruleId)) idDup++;
            if (string.IsNullOrEmpty(owner) || string.IsNullOrEmpty(ruleId)) cntBad++;
            string[] listed = RuleCore.AtomLegacyOwnerRuleIdsForTest(scope);
            if (listed == null || Array.IndexOf(listed, ruleId) < 0) cntBad++;
        }
        bool countsOk = gotCounts.Count == expectCounts.Count; foreach (var kv in expectCounts) { int c; gotCounts.TryGetValue(kv.Key, out c); if (c != kv.Value) countsOk = false; }
        R.Ok(table.Length == 35 && fmtBad == 0 && countsOk && cntBad == 0 && idDup == 0, "m103.guard.ruleTableWellFormed.perScopeCountsAndUniqueIds", "rows=" + table.Length + " fmtBad=" + fmtBad + " countsOk=" + countsOk + " bad=" + cntBad + " dup=" + idDup);
        var rawBuff = RuleCore.AtomLegacyOwnerRuleIdsForTest("BuffOthersBulk");
        var rawCost = RuleCore.AtomLegacyOwnerRuleIdsForTest("CostChange");
        var mix = RuleCore.AtomLegacyOwnerRuleIdsForTest("TacticAtomMix");
        R.Ok(rawBuff.Length == 11 && rawBuff[0] == "buffothers.yield.structured_traitbuff_wave1" && rawBuff[10] == "buffothers.yield.structured_gsc45"
            && rawCost.Length == 13 && rawCost[0] == "costchange.yield.v18_fact_atom_cost_change_reduce" && rawCost[1] == "costchange.yield.v21_fact_heal_buff" && rawCost[2] == "costchange.yield.structured_costbuff_wave1" && rawCost[12] == "costchange.yield.structured_specialbuff_w5"
            && mix.Length == 4 && mix[0] == "mix.yield.structured_body_owner" && mix[1] == "mix.yield.linec_paid_tactic_frame" && mix[2] == "mix.yield.linec_paid_trigger_frame" && mix[3] == "mix.yield.legacy_atom_lane_v9_v11",
            "m103.guard.ruleOrderPreserved.firstLastAndFactTablesFirst", "buff=" + rawBuff[0] + "…" + rawBuff[10] + " cost=" + rawCost[0] + "," + rawCost[1] + "… | mix=" + string.Join(",", mix));
        var ret = RuleCore.AtomLegacyOwnerRetainedInfoForTest();
        var retIds = new List<string>(); int retBad = 0;
        for (int i = 0; i < ret.Length; i++) { var p = ret[i].Split('|'); if (p.Length != 3 || string.IsNullOrEmpty(p[1]) || string.IsNullOrEmpty(p[2])) { retBad++; continue; } retIds.Add(p[0]); }
        R.Ok(retIds.Count == 4 && retBad == 0 && retIds.Contains("trigger_frames.keyword_preempt") && retIds.Contains("enchant_buff.w5_yield") && retIds.Contains("linec_paid.spirit_owner_preempt") && retIds.Contains("kernel.gate.fact_card_exclusion"), "m103.guard.retainedInPlaceRegistered4", string.Join(",", retIds));

        // 空卡安全
        int nullBad = 0; foreach (var sn in ScopeNames) if (RuleCore.AtomLegacyOwnerWhyForTest(sn, null) != null || RuleCore.AtomLegacyOwnerIsClaimedForTest(sn, null)) nullBad++;
        R.Ok(nullBad == 0, "m103.guard.nullCardNeverClaimed", "bad=" + nullBad);

        // 典型让路案例（手钉）
        CardDef um36 = Get(pool, "UM36"); CardDef tl43 = Get(pool, "TL43");
        string drawWhy = RuleCore.AtomLegacyOwnerWhyForTest("DrawNextYield", um36);
        R.Ok(um36 != null && drawWhy == "旧结构化 DrawDeck owner 优先（让回旧 lane：UM36 等旧白名单卡）" && RuleCore.AtomLegacyOwnerWhyForTest("DrawNextYield", tl43) == null, "m103.guard.drawNext.UM36YieldsExactLegacyReason.otherCardNull", "why=" + drawWhy);
        int fourBad = 0;
        foreach (var id in new[] { "SOR43", "DA47", "TAU55", "SW54" })
        {
            var c = new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0);
            if (!RuleCore.AtomLegacyOwnerIsClaimedForTest("TacticDamageBulkAtom", c)) fourBad++;
            string mw = RuleCore.AtomLegacyOwnerWhyForTest("TacticAtomMix", c);
            if (mw != "让路 旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）") fourBad++;
            string dw = RuleCore.AtomLegacyOwnerWhyForTest("TacticDamageBulk", c);
            if (dw != "旧通用原子 lane（v9 多行战术伤害 / v11 定值伤害事实表）owner 优先（让回旧 lane，truth 漂移时也不接手）") fourBad++;
        }
        var fakeOther = new CardDef("sor43", "x", "tactic", "", "common", "Test", 1, 0, 0, 0);
        R.Ok(fourBad == 0 && !RuleCore.AtomLegacyOwnerIsClaimedForTest("TacticDamageBulkAtom", fakeOther) && !RuleCore.AtomLegacyOwnerIsClaimedForTest("TacticDamageBulkAtom", tl43), "m103.guard.damageBulk.reverseYieldFourCards.v9CaseSensitive.otherCardsNotClaimed", "bad=" + fourBad);

        // 整池逐卡：每个作用域的「哪些卡 + 逐字原因」与原实现快照（条数+SHA256）完全一致。
        var lines = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        for (int i = 0; i < ScopeNames.Length; i++) lines[ScopeNames[i]] = new List<string>();
        int fwdBad = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            string id = c.Id ?? "";
            for (int s = 0; s < ScopeNames.Length; s++)
            {
                string sn = ScopeNames[s];
                string why = RuleCore.AtomLegacyOwnerWhyForTest(sn, c);
                if (why != null) lines[sn].Add(sn + "|" + id + "|" + (sn == "TacticDamageBulkAtom" ? "true" : why));   // 该作用域旧实现返回 bool；快照按 true 记
            }
            string rawB = RuleCore.AtomLegacyOwnerWhyForTest("BuffOthersBulk", c); if (RuleCore.BuffOthersBulkLegacyOwnerWhyForTest(c) != rawB) fwdBad++;
            string rawC = RuleCore.AtomLegacyOwnerWhyForTest("CostChange", c); if (RuleCore.CostChangeLegacyOwnerWhyForTest(c) != rawC) fwdBad++;
            string mixW = RuleCore.AtomLegacyOwnerWhyForTest("TacticAtomMix", c); if (RuleCore.TacticAtomMixLegacyOwnerWhyForTest(c) != mixW) fwdBad++;
            bool atomClaim = RuleCore.AtomLegacyOwnerIsClaimedForTest("TacticDamageBulkAtom", c); if (RuleCore.TacticDamageBulkLegacyAtomOwnerForTest(c) != atomClaim) fwdBad++;
        }
        R.Ok(fwdBad == 0, "m103.guard.legacyForwarderFunctionsAgreeWithGuardOnWholePool", "pool=" + pool.Count + " mismatch=" + fwdBad);
        int hashBad = 0; var detail = new StringBuilder();
        for (int s = 0; s < GuardScopes.Length; s++)
        {
            string sn = GuardScopes[s][0]; int wantN = int.Parse(GuardScopes[s][1]); string wantH = GuardScopes[s][2];
            string gotH = Sha256Lines(lines[sn]); int gotN = lines[sn].Count;
            bool ok = gotN == wantN && gotH == wantH;
            if (!ok) hashBad++;
            detail.Append(sn).Append("=").Append(gotN).Append("/").Append(gotH.Substring(0, 12)).Append(ok ? "✓ " : "✗ ");
            R.Ok(ok, "m103.guard.poolDecisionSnapshot." + sn + ".identicalToOriginal", "n=" + gotN + "(want " + wantN + ") sha=" + gotH + "(want " + wantH + ")");
        }
        R.Ok(hashBad == 0, "m103.guard.allSevenScopesMatchOriginalSnapshotOverWholePool", "pool=" + pool.Count + " " + detail);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            R.Section("MANIFEST", delegate { SectionManifest(R); });
            R.Section("DUP_SEAL", delegate { SectionDuplicateAndSeal(R); });
            R.Section("LEDGER", delegate { SectionLedgerUnit(R); });
            R.Section("PROJECTION", delegate { SectionProjection(R); });
            R.Section("RESET", delegate { SectionReset(R); });
            R.Section("REAL", delegate { SectionRealDispatch(R); });
            List<CardDef> pool = null;
            try { pool = CardDatabase.Load(); } catch (Exception e) { R.Ok(false, "m103.guard.hostPoolLoad", e.GetType().Name + ": " + e.Message); }
            if (pool != null && pool.Count > 0) R.Section("GUARD", delegate { SectionGuard(R, pool); });
            else R.Ok(false, "m103.guard.hostPoolMissing", "pool=" + (pool == null ? -1 : pool.Count));
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally
        {
            try { RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetActiveAtomForTest(); } catch { }
        }
        R.Finish();
    }
}
