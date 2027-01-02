// B575_AtomUnifiedBody_Assert.cs — 会话517 · 基础框架 M1-04 · 唯一普通正文执行体 AtomThisCardPlayedFrame（trigger0_tactic）Editor 断言（net8 ownerprobe 可运行）
//
// 被测：Core/StructuredAbility_AtomComposer_UnifiedBodyFrame.cs（新增：唯一 ThisCardPlayed 通用帧 + 头闸/路由/过滤解码/通用投影审计）
//       Core/StructuredAbility_AtomRegistryManifest.cs（描述符 UnifiedBodyAtoms/Core 资格声明 + 来源判定）
//       Core/StructuredAbility_AtomComposer.cs（登记来源记录、AtomComposerDecodeRowListUnified 过滤式三态分派）
//       Core/StructuredAbility_AtomComposer_BuiltinFrames.cs（注册新帧，键仍 trigger0_tactic/Order0；旧类留只读兼容）
//       Core/StructuredAbility_AtomLegacyOwnerGuard.cs（AnyClaimed 统一让路）+ Core/StructuredAbility_AtomUnifiedBodyForTest.cs（公共 ForTest 接线/合成探针）
// 口径：真池 CardDatabase.Load + live truth；合成探针只记录 fired=1，不改血/攻/特性/牌区/资源/RNG；不跑 Unity/游戏/Player；不写真目录。
// 覆盖：登记身份；旧全池认领 76 不变；旧帧优先（新原子已登记仍让路旧专门帧/旧 owner）；临时退役 DrawNext+DamageNext 后统一帧经基类 DispatchRows
//       调用全局新原子表接管 6 卡（4 Draw + GSC59/GOF30），多原子组合 GOF30=ProbeCa10+ProbeCa130；令牌/计数/逐原子走 AtomExecLedger kernel.v23；
//       休眠残块只记录不施加/不拒认；负例：无新原子不扩面、缺一行原子整卡不半执行、旧 lane/旧帧计数零。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B575_AtomUnifiedBody_Assert
{
    const string Tag = "[B575UNIFIED]";
    const string K = "B575.ProbeCa0", D = "B575.ProbeCa10", S = "B575.ProbeCa130";
    const string DrawCardsCsv = "ASH53,SOR58,dcbd28525888ce54aaa93a47ba4de1e6,c4ff279078605aa42942c8dd16b77147";
    const string DmgCardsCsv = "GSC59,GOF30";
    static readonly string[] DrawCards = { "ASH53", "SOR58", "dcbd28525888ce54aaa93a47ba4de1e6", "c4ff279078605aa42942c8dd16b77147" };

    static void CleanupAll()
    {
        try { RuleCore.AtomUnifiedBodyRestoreFramesForTest(); } catch { }
        try { RuleCore.AtomUnifiedBodyProbeResetForTest(); } catch { }
        try { RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetActiveAtomForTest(); } catch { }
    }

    // ── 夹具（同 B569/B573 口径：真池 + 合成白板单位；不跑 Unity）────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B575_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 1, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B575_HERO0") }, new List<CardDef> { Hero("B575_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 20; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static bool SrcHas(UnitState u, string needle)
    {
        if (u == null || u.TempBuffs == null || needle == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && b.Src != null && b.Src.IndexOf(needle, StringComparison.Ordinal) >= 0) return true; }
        return false;
    }
    static string SnapText(RuleCore.AtomExecChannelSnapshotForTest s)
    {
        return "runs=" + s.Runs + " steps=" + s.Steps + " hits=" + s.Hits + " declined=" + s.Declined + " drift=" + s.Drift + " seq=" + s.CastSeq + " atoms=[" + s.AtomsText + "]";
    }
    static int ClaimCount(List<CardDef> pool, out int unifiedProbeCount)
    {
        int n = 0; unifiedProbeCount = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            if (!RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) continue;
            n++;
            if (RuleCore.AtomUnifiedBodyDecodeOwnerForTest(c).StartsWith("trigger0_tactic|B575.", StringComparison.Ordinal)) unifiedProbeCount++;
        }
        return n;
    }
    // 会话517 Wave2 最小原位适配：三试点已合入 —— 合成探针（B575.ProbeCa0/10/130，后置登记）不再接管六张试点卡；
    // 由 manifest 生产原子 Draw / Damage / Stun 先手经同一唯一正文帧通用路径解码（通用解码串 = 真实原子 kind + 复用的既有全局目标适配器形状）。
    static string ExpectedGeneric(string id)
    {
        switch (id)
        {
            case "ASH53": return "OK|Draw|targets:linea_ca0_draw_any";
            case "SOR58": return "OK|Draw|targets:linea_ca0_draw_expanded";
            case "dcbd28525888ce54aaa93a47ba4de1e6": return "OK|Draw|targets:linea_ca0_draw_any";
            case "c4ff279078605aa42942c8dd16b77147": return "OK|Draw|targets:linea_ca0_draw_expanded";
            case "GSC59": return "OK|Damage|targets:ta10_allfiltered_clean";
            case "GOF30": return "OK|Damage+Stun|targets:ta30_chosen+ta30_chosen";
        }
        return null;
    }
    static readonly string[] MergedFrames17 = { "trigger0_tactic_costchange_bulk", "trigger0_tactic", "trigger0_tactic_damage_bulk", "trigger0_tactic_buffothers_bulk", "trigger0_tactic_buffothers3_bulk", "linea_reanimate_tactic", "linea_summon_variant_tactic", "trigger605_faith", "trigger600_spiritstone", "trigger605_tactic_faith", "trigger600_tactic_spiritstone", "trigger690_teleport", "trigger240_whileinplayvariable", "trigger0_tactic_utility_bulk", "trigger0_tactic_atom_mix", "trigger400_active_duty_fixed_stun", "trigger0_tactic_followup410" };
    static readonly int[] MergedOrders17 = { -20, 0, 5, 5, 6, 40, 44, 100, 100, 100, 100, 100, 100, 100, 120, 130, 130 };
    static bool SameSeq<T>(T[] a, T[] b) { if (a == null || b == null || a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (!object.Equals(a[i], b[i])) return false; return true; }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  FRAME：登记身份 + 描述符资格声明
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionFrame(OwnerAssertReporter R)
    {
        CleanupAll();
        string info = RuleCore.AtomUnifiedBodyRegisteredFrameInfoForTest();
        R.Ok(info == "trigger0_tactic|AtomThisCardPlayedFrame|0|unified", "m104.frame.registeredTrigger0TacticIsUnifiedThisCardPlayedFrameOrder0", "info=" + info);
        var frames = RuleCore.AtomRegistryRegisteredFramesForTest(); var orders = RuleCore.AtomRegistryRegisteredFrameOrdersForTest();
        // 会话517 Wave2 最小原位适配（三试点合并实测）：帧表 20→17（trigger0_tactic_selfbuff / trigger0_tactic_draw_next / trigger0_tactic_damage_next 三个退役帧位摘除），
        // 其余 17 键序与 Order 逐字不变（trigger0_tactic 仍 Order0）；由逐项精确等于合并后真值替代旧 20 键快照（不放宽）。
        R.Ok(SameSeq(frames, MergedFrames17) && SameSeq(orders, MergedOrders17),
            "m104.frame.registryKeySetAndOrderSurviving17Unchanged.threeRetiredFramesGone", "n=" + frames.Length + " [0..4]=" + frames[0] + "," + frames[1] + "," + frames[2] + "," + frames[3] + "," + frames[4] + " orders=" + orders[0] + "," + orders[1] + "," + orders[2] + "," + orders[3]);
        var m = RuleCore.AtomRegistryManifestForTest();
        int elig = 0, core = 0, legacyFlagged = 0; bool targetsOk = false, atomsOk = false, legacyClean = true;
        bool drawOk = false, dmgOk = false, ceOk = false;
        for (int i = 0; i < m.Length; i++)
        {
            var d = m[i];
            if (d.UnifiedBodyAtoms) elig++;
            if (d.UnifiedBodyCore) core++;
            if (d.Id == "builtin.targets") targetsOk = d.UnifiedBodyAtoms && d.UnifiedBodyCore;
            if (d.Id == "builtin.atoms") atomsOk = d.UnifiedBodyAtoms && d.UnifiedBodyCore;
            // 会话517 Wave2 三试点新原子（manifest 表尾 atom.draw Order16 / atom.damage_stun Order17 / atom.card_effect Order18）：
            // 8 参描述符默认 ⇒ UnifiedBodyAtoms=true 且 UnifiedBodyCore=false（可被唯一正文帧通用路径调用，但不是内核原生核心、不靠它们扩旧窄形面）。
            if (d.Id == "atom.draw") drawOk = d.Order == 16 && d.UnifiedBodyAtoms && !d.UnifiedBodyCore;
            else if (d.Id == "atom.damage_stun") dmgOk = d.Order == 17 && d.UnifiedBodyAtoms && !d.UnifiedBodyCore;
            else if (d.Id == "atom.card_effect") ceOk = d.Order == 18 && d.UnifiedBodyAtoms && !d.UnifiedBodyCore;
            if (d.Id != "builtin.targets" && d.Id != "builtin.atoms" && d.Id != "atom.draw" && d.Id != "atom.damage_stun" && d.Id != "atom.card_effect")
            {
                if (d.UnifiedBodyAtoms || d.UnifiedBodyCore) legacyClean = false; else legacyFlagged++;
            }
        }
        // 合并后实测：eligible=5（两核心 builtin.targets/atoms + 三新原子）、core=2、legacy flagged 11 全 false、新三原子各 true/false（Category=Atom 由 B573 manifest 断言钉死）。
        R.Ok(elig == 5 && core == 2 && targetsOk && atomsOk && drawOk && dmgOk && ceOk, "m104.capability.coreStill2Builtin.plusNewAtomDrawDamageStunCardEffectEligibleNonCore", "eligible=" + elig + " core=" + core + " targetsOk=" + targetsOk + " atomsOk=" + atomsOk + " drawOk=" + drawOk + " dmgOk=" + dmgOk + " ceOk=" + ceOk);
        R.Ok(legacyClean && legacyFlagged == 11, "m104.capability.legacy11SpecializedModulesExplicitlyNotUnifiedEligible.newAtoms3Separate", "legacyFlagged=" + legacyFlagged + " clean=" + legacyClean);
        R.Ok(RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest == 0 && RuleCore.AtomUnifiedBodyRetiredFrameCountForTest == 0, "m104.frame.noProbeNoRetireAtBoot", "probes=" + RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest + " retired=" + RuleCore.AtomUnifiedBodyRetiredFrameCountForTest);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  LEGACY：旧窄形路径行为/认领逐字不变（帧换实现但键/Order/旧原子/旧计数/令牌不变）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionLegacy(OwnerAssertReporter R, List<CardDef> pool)
    {
        CleanupAll();
        int up; int n = ClaimCount(pool, out up);
        R.Ok(n == 76 && up == 0, "m104.legacy.poolClaimSetStill76ByOldFramesAndLegacyPath", "claims=" + n + " unifiedProbe=" + up + " pool=" + pool.Count);

        string tl43Owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "TL43"));
        R.Ok(tl43Owner == "trigger0_tactic|Heal+AddStats", "m104.legacy.TL43.ownedByTrigger0TacticWithOldCoreAtomsHealAddStats", tl43Owner);
        // 会话517 Wave2 最小原位适配（三试点合并实测）：六张试点卡已由旧专门帧（trigger0_tactic_draw_next / trigger0_tactic_damage_next，均已退役）换主到唯一正文帧 trigger0_tactic 的通用路径（生产原子 Draw / Damage / Damage+Stun）；
        // 未参与试点的代表卡 AM47 仍由旧专门帧 trigger0_tactic_utility_bulk 原样认领；TL43 旧窄形另在上下两条精确断言。期望按合并后真实 owner 逐张钉死（非放宽）。
        string[][] expectOwner =
        {
            new[] { "ASH53", "trigger0_tactic|Draw" }, new[] { "SOR58", "trigger0_tactic|Draw" }, new[] { "dcbd28525888ce54aaa93a47ba4de1e6", "trigger0_tactic|Draw" }, new[] { "c4ff279078605aa42942c8dd16b77147", "trigger0_tactic|Draw" },
            new[] { "GSC59", "trigger0_tactic|Damage" }, new[] { "GOF30", "trigger0_tactic|Damage+Stun" },
            new[] { "AM47", "trigger0_tactic_utility_bulk|TacticUtility.ResetDuty+LineA.DrawExpanded" },
        };
        int ob = 0; var od = new StringBuilder();
        for (int i = 0; i < expectOwner.Length; i++) { string got = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, expectOwner[i][0])); if (got != expectOwner[i][1]) { ob++; od.Append(expectOwner[i][0]).Append("=").Append(got).Append("; "); } }
        R.Ok(ob == 0, "m104.legacy.eightRepresentativeCardsOwnerMapMerged.survivingSpecialistAm47Kept.newAtomsOwnSix", "bad=" + ob + " " + od);
        // 会话517 Wave2 最小原位适配：UM36 仍不被 v23 认领（owner=NONE）；末位诊断文案现来自新原子（旧 damage_next 已摘，不再出现 structured_drawdeck 字样）。
        // 但「让路旧结构化 DrawDeck owner」的语义未变且更直接地由通用路径诊断证明：TryDecodeTruthGeneric 对 UM36 返回 让路旧 owner/旧通用原子 lane（LegacyOwnerGuard）。
        string um36Owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "UM36"));
        string um36Generic = RuleCore.AtomUnifiedBodyGenericWhyForTest(Get(pool, "UM36"));
        R.Ok(um36Owner.StartsWith("NONE|", StringComparison.Ordinal) && um36Generic != null && um36Generic.StartsWith("让路旧 owner", StringComparison.Ordinal) && um36Owner.IndexOf("非本伤害族", StringComparison.Ordinal) >= 0, "m104.legacy.UM36.stillUnclaimedAndGenericPathYieldsToOldStructuredDrawDeckOwnerGuard", "owner=" + um36Owner + " genericWhy=" + um36Generic);
        string am66Owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "AM66")); string am5Owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "AM5"));
        R.Ok(am66Owner.StartsWith("NONE|", StringComparison.Ordinal) && am5Owner.StartsWith("NONE|", StringComparison.Ordinal), "m104.legacy.heroAndUnitCardsNotClaimedByOrdinaryBody", "AM66=" + am66Owner + " AM5=" + am5Owner);

        // TL43 旧窄形真实执行：仍走旧核心原子 Heal+AddStats、令牌 atomv23:TL43#1、旧 9 计数原值。
        RuleCore.ResetStructuredAtomRowComposerForTest();
        var ctx = Ctx(pool, 57510);
        var tl43 = Get(pool, "TL43"); var chosen = Place(ctx, 0, 2, Troop("B575_TL43_TARGET", 2, 4)); Place(ctx, 0, 6, Troop("B575_TL43_OTHER", 3, 5)); Place(ctx, 1, 0, Troop("B575_TL43_ENEMY", 2, 4));
        chosen.Health = 1; int fired;
        bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl43, chosen, out fired); RuleCore.PumpActionQueues(ctx);
        var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
        R.Ok(ok && fired == 2 && chosen.Health == 4 && chosen.Attack == 4 && SrcHas(chosen, "atomv23:TL43#1"), "m104.legacy.TL43.unifiedFrameLegacyPath.executesHealAndAddStats.sameOutcomeAndToken", "ok=" + ok + " fired=" + fired + " hp=" + chosen.Health + " atk=" + chosen.Attack + " src=" + SrcHas(chosen, "atomv23:TL43#1"));
        R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 2 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Heal(runs=1 steps=1 hits=1 declined=0 drift=0); AddStats(runs=1 steps=1 hits=1 declined=0 drift=0)",
            "m104.legacy.TL43.ledgerKernelRuns1Steps2Hits2AtomsHealAddStats", SnapText(snap));
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == 2 && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0 && RuleCore.StructuredAtomRowComposerHealsForTest == 1 && RuleCore.StructuredAtomRowComposerHealActualForTest == 3 && RuleCore.StructuredAtomRowComposerStatHitsForTest == 1 && RuleCore.StructuredAtomRowComposerTraitHitsForTest == 0,
            "m104.legacy.TL43.legacy9ForTestUnchanged", "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest + " heals=" + RuleCore.StructuredAtomRowComposerHealsForTest + " healActual=" + RuleCore.StructuredAtomRowComposerHealActualForTest + " statHits=" + RuleCore.StructuredAtomRowComposerStatHitsForTest);
        R.Ok(RuleCore.AtomUnifiedBodyProbeTraceForTest().Length == 0, "m104.legacy.TL43.noProbeInvoked", "trace=" + RuleCore.AtomUnifiedBodyProbeTraceForTest().Length);
        CleanupAll();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  PRIORITY：新通用原子已登记，但旧专门帧仍注册 ⇒ 统一帧让路、旧帧照常认领（不截胡/不双跑/不扩面）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    // 会话517 Wave2 最小原位适配（三试点合并实测）：本节原名「旧专门帧仍注册 ⇒ 统一帧让路」。三帧已随试点退役，本节改为验证真实现状下的优先级：
    // 后置登记的合成探针（selftest.unified_probe，Handler 表尾追加）与生产原子形状冲突时，先注册的生产原子 Draw/Damage/Stun 先手接管六张试点卡；合成探针一次都不被询问/执行（零 trace）。
    static void SectionProbeRegisteredOldFramesStillOwn(OwnerAssertReporter R, List<CardDef> pool)
    {
        CleanupAll();
        RuleCore.AtomUnifiedBodyProbeRegisterForTest(K, 0, DrawCardsCsv);
        RuleCore.AtomUnifiedBodyProbeRegisterForTest(D, 10, DmgCardsCsv);
        RuleCore.AtomUnifiedBodyProbeRegisterForTest(S, 130, DmgCardsCsv);
        R.Ok(RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest == 3, "m104.priority.threeSyntheticProbesRegisteredAfterProduction.noNewFrame", "probes=" + RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest + " frames=" + RuleCore.AtomRegistryRegisteredFramesForTest().Length);

        int ob = 0; var od = new StringBuilder();
        foreach (var id in DrawCards) { string got = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, id)); if (got != "trigger0_tactic|Draw") { ob++; od.Append(id).Append("=").Append(got).Append("; "); } }
        string g59 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GSC59")); string g30 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GOF30"));
        if (g59 != "trigger0_tactic|Damage") { ob++; od.Append("GSC59=").Append(g59).Append("; "); }
        if (g30 != "trigger0_tactic|Damage+Stun") { ob++; od.Append("GOF30=").Append(g30).Append("; "); }
        R.Ok(ob == 0, "m104.priority.realProductionAtomsDecodeAllSixPilotCardsBeforeLaterSyntheticProbes", "bad=" + ob + " " + od);

        string w53 = RuleCore.AtomUnifiedBodyGenericWhyForTest(Get(pool, "ASH53")); string w59 = RuleCore.AtomUnifiedBodyGenericWhyForTest(Get(pool, "GSC59")); string w30 = RuleCore.AtomUnifiedBodyGenericWhyForTest(Get(pool, "GOF30"));
        string d53 = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "ASH53")); string d59 = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "GSC59")); string d30 = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "GOF30"));
        bool realNotProbe = d53 == ExpectedGeneric("ASH53") && d59 == ExpectedGeneric("GSC59") && d30 == ExpectedGeneric("GOF30")
            && d53.IndexOf("B575.", StringComparison.Ordinal) < 0 && d59.IndexOf("B575.", StringComparison.Ordinal) < 0 && d30.IndexOf("B575.", StringComparison.Ordinal) < 0;
        R.Ok(w53 == "OK" && w59 == "OK" && w30 == "OK" && realNotProbe,
            "m104.priority.unifiedGenericPathServedByRealProductionAtomsNotLaterSyntheticProbes", "ASH53=" + w53 + "/" + d53 + " | GSC59=" + w59 + "/" + d59 + " | GOF30=" + w30 + "/" + d30);
        string wu = RuleCore.AtomUnifiedBodyGenericWhyForTest(Get(pool, "UM36"));
        R.Ok(wu != null && wu.StartsWith("让路旧 owner", StringComparison.Ordinal), "m104.priority.unifiedGenericPathDeclinesToLegacyOwnerGuard.UM36", wu);

        int up; int n = ClaimCount(pool, out up);
        R.Ok(n == 76 && up == 0, "m104.priority.withProbesRegisteredClaimsStillExactly76.ownedByRealAtomsNotSyntheticProbes", "claims=" + n + " syntheticProbeOwned=" + up);
        R.Ok(RuleCore.AtomUnifiedBodyProbeTraceForTest().Length == 0, "m104.priority.noSyntheticProbeExecutedWhileRealProductionAtomsOwn", "trace=" + RuleCore.AtomUnifiedBodyProbeTraceForTest().Length);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  TAKEOVER：模拟试点退役 DrawNext+DamageNext（只摘帧）⇒ 同一统一帧经基类 DispatchRows 调用全局新原子表接管，无新入口帧
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionTakeover(OwnerAssertReporter R, List<CardDef> pool)
    {
        bool r1 = RuleCore.AtomUnifiedBodyRetireFrameForTest("trigger0_tactic_draw_next");
        bool r2 = RuleCore.AtomUnifiedBodyRetireFrameForTest("trigger0_tactic_damage_next");
        var frames = RuleCore.AtomRegistryRegisteredFramesForTest();
        bool removed = Array.IndexOf(frames, "trigger0_tactic_draw_next") < 0 && Array.IndexOf(frames, "trigger0_tactic_damage_next") < 0;
        // 会话517 Wave2 最小原位适配（三试点合并实测）：trigger0_tactic_draw_next / trigger0_tactic_damage_next 已随 P-DRAW/P-DMG 从 manifest 永久摘除、源码留作回退；
        // RetireFrameForTest 对已不在入口帧表的键返回 false（无帧可摘），临时退役计数保持 0、帧表保持合并后的 17。六卡此时已由生产原子经统一帧接管（下方逐卡钉死）。
        R.Ok(!r1 && !r2 && removed && frames.Length == 17 && RuleCore.AtomUnifiedBodyRetiredFrameCountForTest == 0 && RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest == 3 && SameSeq(frames, MergedFrames17), "m104.takeover.retireAlreadyRetiredOldFramesIsNoOp.framesStay17RealAtomsAlreadyOwn", "r1=" + r1 + " r2=" + r2 + " frames=" + frames.Length + " retired=" + RuleCore.AtomUnifiedBodyRetiredFrameCountForTest + " probes=" + RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest);

        int ob = 0; var od = new StringBuilder();
        // 会话517 Wave2 最小原位适配：实际接管者 = 生产原子 Draw（四张抽牌卡）/ Damage（GSC59）/ Damage+Stun（GOF30）；合成探针（B575.*）不再出现。
        foreach (var id in DrawCards) { string got = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, id)); if (got != "trigger0_tactic|Draw") { ob++; od.Append(id).Append("=").Append(got).Append("; "); } string gw = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, id)); if (gw != ExpectedGeneric(id)) { ob++; od.Append(id).Append(" generic=").Append(gw).Append("; "); } }
        string g59 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GSC59")); string g59w = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "GSC59"));
        if (g59 != "trigger0_tactic|Damage" || g59w != ExpectedGeneric("GSC59")) { ob++; od.Append("GSC59=").Append(g59).Append("/").Append(g59w).Append("; "); }
        string g30 = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GOF30")); string g30w = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "GOF30"));
        if (g30 != "trigger0_tactic|Damage+Stun" || g30w != ExpectedGeneric("GOF30")) { ob++; od.Append("GOF30=").Append(g30).Append("/").Append(g30w).Append("; "); }
        R.Ok(ob == 0, "m104.takeover.unifiedFrameOwnsAllSixCardsViaRealGlobalAtomsExistingAdapters.MultiAtomGOF30DamageStun", "bad=" + ob + " " + od);
        R.Ok(g59w == "OK|Damage|targets:ta10_allfiltered_clean" && g30w == "OK|Damage+Stun|targets:ta30_chosen+ta30_chosen" && RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "ASH53")) == "OK|Draw|targets:linea_ca0_draw_any" && RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "SOR58")) == "OK|Draw|targets:linea_ca0_draw_expanded",
            "m104.takeover.genericDecodeRealAtomsReuseGlobalTargetAdapters.ta10_ta30_lineaCa0", "GSC59=" + g59w + " GOF30=" + g30w);

        string tl43Owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "TL43")); string am47Owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "AM47")); string um36Owner = RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "UM36"));
        R.Ok(tl43Owner == "trigger0_tactic|Heal+AddStats" && am47Owner == "trigger0_tactic_utility_bulk|TacticUtility.ResetDuty+LineA.DrawExpanded" && um36Owner.StartsWith("NONE|", StringComparison.Ordinal), "m104.takeover.otherOwnersUntouched.TL43Legacy.AM47Utility.UM36OldOwner", "TL43=" + tl43Owner + " | AM47=" + am47Owner + " | UM36=" + um36Owner);
        int up; int n = ClaimCount(pool, out up);
        int realOwned = 0; foreach (var id in DrawCards) if (RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, id)) == "trigger0_tactic|Draw") realOwned++;
        if (RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GSC59")) == "trigger0_tactic|Damage") realOwned++;
        if (RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GOF30")) == "trigger0_tactic|Damage+Stun") realOwned++;
        // 合并实测：全池仍 76；六张试点卡经唯一正文帧由真实生产原子接管（realOwned=6），后置合成探针被先手生产原子挡在前面、一张也不归探针（up=0）；其余 70 张不动。
        R.Ok(n == 76 && up == 0 && realOwned == 6, "m104.takeover.poolClaimsStill76.sixPilotCardsTakenOverByUnifiedFrameViaRealAtoms70Untouched.syntheticProbe0", "claims=" + n + " syntheticProbeOwned=" + up + " realAtomOwned=" + realOwned);

        // ── 真实执行 1：GOF30 两行不同新原子（ca10 + ca130）→ 基类 DispatchRows 逐行调用全局表；hits2；单令牌贯穿两行 ──
        RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.AtomUnifiedBodyProbeClearTraceForTest();
        var ctx = Ctx(pool, 57521);
        var e1 = Place(ctx, 1, 1, Troop("B575_GOF30_E1", 3, 6)); var e2 = Place(ctx, 1, 2, Troop("B575_GOF30_E2", 2, 4)); var f1 = Place(ctx, 0, 1, Troop("B575_GOF30_F1", 2, 6));
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; int h0hp0 = h0.Health, h1hp0 = h1.Health, ri = ctx.RandomNumbersIndex; int fired;
        bool ok = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF30"), e1, out fired); RuleCore.PumpActionQueues(ctx);
        var snap = RuleCore.AtomExecSnapshotForTest("kernel.v23"); var trace = RuleCore.AtomUnifiedBodyProbeTraceForTest();
        // 会话517 Wave2 最小原位适配（三试点合并实测）：真实生产原子 Damage（truth step0）/Stun（truth step1）接管执行；后置合成探针一次都没被调用（trace 空）。
        // 生产语义（与 B578 互证）：目标 e1 受 1 点固定伤害 6→5 并真眩晕（Attack3/Armor0 不变）；同行休眠 heal 残块与休眠眩晕 buff 不施加、不掷骰（RNGΔ0、两督军/友军/旁敌血量不动）；整卡 ok fired=2。
        R.Ok(ok && fired == 2 && trace.Length == 0 && snap.Runs == 1 && snap.Steps == 2 && snap.CastSeq == 1 && snap.AtomsText.StartsWith("Damage(", StringComparison.Ordinal) && snap.AtomsText.IndexOf("; Stun(", StringComparison.Ordinal) > 0, "m104.exec.GOF30.realAtomsDispatchRowsDamageThenStun.sameCastRunSeq1.syntheticProbeBypassed", "ok=" + ok + " fired=" + fired + " trace=" + string.Join(" ; ", trace) + " " + SnapText(snap));
        R.Ok(snap.Runs == 1 && snap.Steps == 2 && snap.Hits == 2 && snap.Declined == 0 && snap.Drift == 0 && snap.CastSeq == 1 && snap.AtomsText == "Damage(runs=1 steps=1 hits=1 declined=0 drift=0); Stun(runs=1 steps=1 hits=1 declined=0 drift=0)", "m104.exec.GOF30.kernelLedgerRuns1Steps2Hits2PerAtomDamageStunStatsTokenSeq1", SnapText(snap));
        R.Ok(RuleCore.StructuredAtomRowComposerRunsForTest == 1 && RuleCore.StructuredAtomRowComposerStepsForTest == 2 && RuleCore.StructuredAtomRowComposerHitsForTest == 2 && RuleCore.StructuredAtomRowComposerDeclinedForTest == 0 && RuleCore.StructuredAtomRowComposerDriftForTest == 0, "m104.exec.GOF30.legacyKernelForTestProjectionsMirrorLedger", "runs=" + RuleCore.StructuredAtomRowComposerRunsForTest + " steps=" + RuleCore.StructuredAtomRowComposerStepsForTest + " hits=" + RuleCore.StructuredAtomRowComposerHitsForTest);
        R.Ok(e1.Health == 5 && e1.MaxHealth == 6 && e1.Armor == 0 && e1.Attack == 3 && e1.Has(KeywordTable.Stun) && e2.Health == 4 && f1.Health == 6 && h0.Health == h0hp0 && h1.Health == h1hp0 && ctx.RandomNumbersIndex == ri,
            "m104.exec.GOF30.realAtomsDamage1AndStunApplied.dormantHealAndDormantBuffNotApplied.noRng", "e1 hp=" + e1.Health + " max=" + e1.MaxHealth + " arm=" + e1.Armor + " atk=" + e1.Attack + " stun=" + e1.Has(KeywordTable.Stun) + " e2=" + e2.Health + " f1=" + f1.Health + " h=" + h0.Health + "/" + h1.Health + " rngΔ=" + (ctx.RandomNumbersIndex - ri));
        R.Ok(RuleCore.StructuredTacticDrawNextRunsForTest == 0 && RuleCore.StructuredTacticDrawNextStepsForTest == 0 && RuleCore.StructuredTacticDrawNextHitsForTest == 0 && RuleCore.StructuredTacticDamageNextRunsForTest == 0 && RuleCore.StructuredTacticDamageNextStepsForTest == 0 && RuleCore.StructuredTacticDamageNextHitsForTest == 0 && RuleCore.StructuredTacticDamageNextHurtCallsForTest == 0 && RuleCore.StructuredTacticDamageNextStunCallsForTest == 0 && RuleCore.StructuredTacticDamageNextHandScaledRowsForTest == 0 && RuleCore.StructuredTacticDamageNextStunRowsForTest == 0,
            "m104.exec.GOF30.retiredOldFrameChannelsAllZero.noDoubleRun", "drawNext=" + RuleCore.StructuredTacticDrawNextRunsForTest + "/" + RuleCore.StructuredTacticDrawNextStepsForTest + "/" + RuleCore.StructuredTacticDrawNextHitsForTest + " damageNext=" + RuleCore.StructuredTacticDamageNextRunsForTest + "/" + RuleCore.StructuredTacticDamageNextStepsForTest + "/" + RuleCore.StructuredTacticDamageNextHitsForTest + "/" + RuleCore.StructuredTacticDamageNextHurtCallsForTest + "/" + RuleCore.StructuredTacticDamageNextStunCallsForTest);

        // ── 真实执行 2：GSC59 单行 ca10 vo80 → 统一帧通用路径经 ta10_allfiltered_clean 预解、新原子 ProbeCa10，令牌 #1，hits1 ──
        RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.AtomUnifiedBodyProbeClearTraceForTest();
        var ctx2 = Ctx(pool, 57522); var g1 = Place(ctx2, 1, 1, Troop("B575_GSC59_E1", 2, 5)); var gh1 = ctx2.Players[1].Warlord; int ghp = g1.Health, ghhp = gh1.Health, gri = ctx2.RandomNumbersIndex; int fired2;
        bool ok2 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx2, 0, Get(pool, "GSC59"), null, out fired2); RuleCore.PumpActionQueues(ctx2);
        var snap2 = RuleCore.AtomExecSnapshotForTest("kernel.v23"); var tr2 = RuleCore.AtomUnifiedBodyProbeTraceForTest();
        // 会话517 Wave2 最小原位适配：真实生产原子 Damage（HandScaled vo80）接管；合成探针 trace 空。
        // 本夹具敌手牌 0 张 ⇒ 公式 0 + 1×0 = 0 点：仍对 敌督军+敌单位 两个目标各调一次 0 伤 Hurt（fired=2/hits=2），HP 不变、RNGΔ0（与 B578 动态 n=0 读数一致）。
        R.Ok(ok2 && fired2 == 2 && tr2.Length == 0 && snap2.Runs == 1 && snap2.Steps == 1 && snap2.CastSeq == 1 && g1.Health == ghp && gh1.Health == ghhp && ctx2.RandomNumbersIndex == gri, "m104.exec.GSC59.realDamageAtomSingleRow.tokenSeq1.targetsWarlordPlusUnit.fired2ZeroAmountKeepsHp.noRng", "ok=" + ok2 + " fired=" + fired2 + " trace=" + string.Join(" ; ", tr2) + " hp=" + g1.Health + "/" + gh1.Health + " rngΔ=" + (ctx2.RandomNumbersIndex - gri));
        R.Ok(snap2.Runs == 1 && snap2.Steps == 1 && snap2.Hits == 2 && snap2.Declined == 0 && snap2.Drift == 0 && snap2.CastSeq == 1 && snap2.AtomsText == "Damage(runs=1 steps=1 hits=2 declined=0 drift=0)", "m104.exec.GSC59.kernelLedgerAndPerAtomDamageOnly.hits2", SnapText(snap2));
        R.Ok(RuleCore.StructuredTacticDamageNextRunsForTest == 0 && RuleCore.StructuredTacticDamageNextHandScaledRowsForTest == 0 && RuleCore.StructuredTacticDamageNextHurtCallsForTest == 0 && RuleCore.StructuredTacticDrawNextRunsForTest == 0, "m104.exec.GSC59.oldDamageNextChannelZero", "dnRuns=" + RuleCore.StructuredTacticDamageNextRunsForTest + " handRows=" + RuleCore.StructuredTacticDamageNextHandScaledRowsForTest + " hurt=" + RuleCore.StructuredTacticDamageNextHurtCallsForTest);

        // ── 真实执行 3：ASH53 纯抽牌 ca0 → 统一帧通用路径经既有 linea_ca0_draw_any 适配器、新原子 ProbeCa0；不改手牌/牌库/资源/RNG ──
        RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.AtomUnifiedBodyProbeClearTraceForTest();
        var ctx3 = Ctx(pool, 57523); int hand0 = ctx3.Players[0].Hand.Count, deck0 = ctx3.Players[0].Deck.Count, en0 = ctx3.Players[0].Energy, ri3 = ctx3.RandomNumbersIndex; int fired3;
        bool ok3 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx3, 0, Get(pool, "ASH53"), null, out fired3); RuleCore.PumpActionQueues(ctx3);
        var snap3 = RuleCore.AtomExecSnapshotForTest("kernel.v23"); var tr3 = RuleCore.AtomUnifiedBodyProbeTraceForTest();
        // 会话517 Wave2 最小原位适配：真实生产原子 Draw（顶抽 fm5）接管；合成探针 trace 空。真实语义 = 从己方牌库顶逐张抽 5 张入手（fired=5/hits=5）：手牌 0→5、牌库 20→15；不扣能量、不掷骰。
        R.Ok(ok3 && fired3 == 5 && tr3.Length == 0 && snap3.Runs == 1 && snap3.Steps == 1 && snap3.CastSeq == 1 && ctx3.Players[0].Hand.Count == hand0 + 5 && ctx3.Players[0].Deck.Count == deck0 - 5 && ctx3.Players[0].Energy == en0 && ctx3.RandomNumbersIndex == ri3, "m104.exec.ASH53.realDrawAtomSingleRow.tokenSeq1.topDraws5.hand+5.deck-5.noEnergyNoRng", "ok=" + ok3 + " fired=" + fired3 + " trace=" + string.Join(" ; ", tr3) + " hand=" + ctx3.Players[0].Hand.Count + "(was " + hand0 + ") deck=" + ctx3.Players[0].Deck.Count + "(was " + deck0 + ") energy=" + ctx3.Players[0].Energy + "(was " + en0 + ") rngΔ=" + (ctx3.RandomNumbersIndex - ri3));
        R.Ok(snap3.Runs == 1 && snap3.Steps == 1 && snap3.Hits == 5 && snap3.Declined == 0 && snap3.Drift == 0 && snap3.CastSeq == 1 && snap3.AtomsText == "Draw(runs=1 steps=1 hits=5 declined=0 drift=0)", "m104.exec.ASH53.kernelLedgerAndPerAtomDrawOnly.hits5", SnapText(snap3));
        R.Ok(RuleCore.StructuredTacticDrawNextRunsForTest == 0 && RuleCore.StructuredTacticDrawNextStepsForTest == 0 && RuleCore.StructuredTacticDrawNextHitsForTest == 0 && RuleCore.StructuredTacticDamageNextRunsForTest == 0, "m104.exec.ASH53.oldDrawNextChannelZero.noDoubleRun", "drawNext=" + RuleCore.StructuredTacticDrawNextRunsForTest + "/" + RuleCore.StructuredTacticDrawNextStepsForTest + "/" + RuleCore.StructuredTacticDrawNextHitsForTest + " damageNextRuns=" + RuleCore.StructuredTacticDamageNextRunsForTest);
        RuleCore.AtomUnifiedBodyProbeClearTraceForTest();
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    //  NEGATIVE：无新原子不扩面；缺一行原子整卡不半执行；恢复旧帧/注销探针后回原状
    // ══════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionNegative(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 会话517 Wave2 最小原位适配（三试点合并实测）：生产原子 Draw/Damage/Stun 已常驻全局表且无公共 ForTest 可注销它们；
        // 本节改为以合并后的真实边界证同一语义：① 合成探针全注销后，六张试点卡仍由生产原子（非探针、非仅内核核心）经唯一正文帧接管，池仍恰 76 不扩面；
        // ② 整卡不半执行：真池边界卡（row0 可被生产 Damage 接受、row1 无可接原子/被 Stun 封闭闸拒认）通用路径整卡 DECLINE，整卡执行零台账零状态零日志。
        // 1) 注销所有合成探针。
        RuleCore.AtomUnifiedBodyProbeResetForTest();
        int up0; int n0 = ClaimCount(pool, out up0);
        string w53 = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "ASH53")); string w59 = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "GSC59")); string w30 = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, "GOF30"));
        R.Ok(RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest == 0 && n0 == 76 && up0 == 0, "m104.neg.syntheticProbesAllRemoved.realProductionAtomsAloneStillExactly76.noProbeOwner.noCollateralExpansion", "probes=" + RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest + " claims=" + n0 + " syntheticProbeOwned=" + up0);
        R.Ok(w53 == ExpectedGeneric("ASH53") && w59 == ExpectedGeneric("GSC59") && w30 == ExpectedGeneric("GOF30"), "m104.neg.afterProbeReset.genericDecodeStableServedByRealProductionAtomsDrawDamageStun", "ASH53=" + w53 + " | GSC59=" + w59 + " | GOF30=" + w30);

        // 2) 整卡不半执行（真池边界卡，生产原子常驻、零合成探针）：ASH45 / AM42 / BL73 形——row0 ca10 固定伤害可被生产 Damage 单独接受，row1 ca130 普通中性无休眠残块被 Stun 封闭闸拒认 ⇒ 整卡在 logic[1] DECLINE；
        //    EC42 形——row0 同上，row1 chosenAbility=320 无任何通用原子 ⇒ 整卡在 logic[1] DECLINE。
        var boundary = new[] { new[] { "ASH45", "130" }, new[] { "AM42", "130" }, new[] { "BL73", "130" }, new[] { "EC42", "320" } };
        int bd = 0; var bdetail = new StringBuilder();
        for (int i = 0; i < boundary.Length; i++)
        {
            string bw = RuleCore.AtomUnifiedBodyTryDecodeGenericForTest(Get(pool, boundary[i][0]));
            bool owned = Get(pool, boundary[i][0]) != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(Get(pool, boundary[i][0]));
            if (bw == null || !bw.StartsWith("DECLINE|", StringComparison.Ordinal) || bw.IndexOf("logic[1]", StringComparison.Ordinal) < 0 || bw.IndexOf(boundary[i][1], StringComparison.Ordinal) < 0 || owned) bd++;
            bdetail.Append(boundary[i][0]).Append("=").Append(bw).Append(" owned=").Append(owned).Append(" ; ");
        }
        R.Ok(bd == 0, "m104.neg.partialAtoms.row0AcceptableByRealDamage.row1MissingOrRefusedWholeCardDeclinedAtLogic1", "bad=" + bd + " " + bdetail);
        RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.AtomUnifiedBodyProbeClearTraceForTest();
        // 选择 EC42（row0 ca10 可被生产 Damage 单独接受；row1 chosenAbility=320 无任何通用原子 ⇒ 通用路径整卡 DECLINE）。EC42 不被任何旧原子 lane 认领，故 ForTest 生产入口也必须整卡拒绝：ok=false fired=0、零台账、零状态、零新日志。
        // （同形 EC41 一并复核；ASH45/AM42/BL73 同属通用路径 DECLINE，但旧 v9 旧 lane 仍整卡认领执行，不用于「零执行」读数，见报告。）
        string negDetail = ""; bool negAllOk = true;
        foreach (var negId in new[] { "EC42", "EC41" })
        {
            var nctx = Ctx(pool, 57531); var ne1 = Place(nctx, 1, 1, Troop("B575_NEG_" + negId, 3, 6)); int nhp0 = ne1.Health; int nri0 = nctx.RandomNumbersIndex; int nev0 = nctx.Events.Count; int nfired = -1;
            bool nok = RuleCore.StructuredAtomTryExecuteTacticForTest(nctx, 0, Get(pool, negId), ne1, out nfired); RuleCore.PumpActionQueues(nctx);
            var nsnap = RuleCore.AtomExecSnapshotForTest("kernel.v23");
            bool one = !nok && nfired == 0 && nsnap.Runs == 0 && nsnap.Steps == 0 && nsnap.Hits == 0 && nsnap.Declined == 0 && nsnap.Drift == 0 && nsnap.CastSeq == 0 && nsnap.AtomsText == "" && RuleCore.StructuredAtomRowComposerRunsForTest == 0 && RuleCore.AtomUnifiedBodyProbeTraceForTest().Length == 0
                && ne1.IsAlive && ne1.Health == nhp0 && ne1.Armor == 0 && !ne1.Has(KeywordTable.Stun) && nctx.RandomNumbersIndex == nri0 && nctx.Events.Count == nev0;
            if (!one) negAllOk = false;
            negDetail += negId + ":ok=" + nok + " fired=" + nfired + " " + SnapText(nsnap) + " legacyRuns=" + RuleCore.StructuredAtomRowComposerRunsForTest + " trace=" + RuleCore.AtomUnifiedBodyProbeTraceForTest().Length + " e1hp=" + ne1.Health + "/" + nhp0 + " stun=" + ne1.Has(KeywordTable.Stun) + " rngΔ=" + (nctx.RandomNumbersIndex - nri0) + " newEvents=" + (nctx.Events.Count - nev0) + " ; ";
            RuleCore.AtomUnifiedBodyProbeClearTraceForTest();
        }
        R.Ok(negAllOk, "m104.neg.EC42_EC41.row0DamageNeverHalfExecuted.wholeCardRefused.okFalseFired0.unifiedZeroRunsStepsHitsTokenProbeTrace.noState.noLog", negDetail);

        // 3) 已退役帧不可再经 ForTest 恢复；清探针后帧表/登记身份保持合并后原状（17 帧、统一帧仍注册、六卡仍归生产原子），池认领 76。
        RuleCore.AtomUnifiedBodyRestoreFramesForTest(); RuleCore.AtomUnifiedBodyProbeResetForTest();
        var frames = RuleCore.AtomRegistryRegisteredFramesForTest();
        int up; int n = ClaimCount(pool, out up);
        R.Ok(SameSeq(frames, MergedFrames17) && frames.Length == 17 && Array.IndexOf(frames, "trigger0_tactic_draw_next") < 0 && Array.IndexOf(frames, "trigger0_tactic_damage_next") < 0 && Array.IndexOf(frames, "trigger0_tactic_selfbuff") < 0 && RuleCore.AtomUnifiedBodyRetiredFrameCountForTest == 0 && RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest == 0,
            "m104.restore.alreadyRetiredFramesStayAbsent.frames17MergedOrder.probes0", "n=" + frames.Length + " retired=" + RuleCore.AtomUnifiedBodyRetiredFrameCountForTest + " probes=" + RuleCore.AtomUnifiedBodyProbeRegisteredCountForTest + " idxDrawNext=" + Array.IndexOf(frames, "trigger0_tactic_draw_next") + " idxDamageNext=" + Array.IndexOf(frames, "trigger0_tactic_damage_next") + " idxSelfBuff=" + Array.IndexOf(frames, "trigger0_tactic_selfbuff"));
        R.Ok(n == 76 && up == 0 && RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "ASH53")) == "trigger0_tactic|Draw" && RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GSC59")) == "trigger0_tactic|Damage" && RuleCore.AtomUnifiedBodyDecodeOwnerForTest(Get(pool, "GOF30")) == "trigger0_tactic|Damage+Stun" && RuleCore.AtomUnifiedBodyRegisteredFrameInfoForTest() == "trigger0_tactic|AtomThisCardPlayedFrame|0|unified",
            "m104.restore.claimsStay76RealAtomsOwnViaUnifiedFrame.unifiedFrameStillRegistered", "claims=" + n + " syntheticProbeOwned=" + up);
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            SectionFrame(R);
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142 && CardAbilitiesTruth.Count >= 1351, "m104.host.poolAndTruthLoaded", "pool=" + (pool == null ? -1 : pool.Count) + " truth=" + CardAbilitiesTruth.Count);
            if (pool != null && pool.Count > 0)
            {
                R.Section("LEGACY", delegate { SectionLegacy(R, pool); });
                R.Section("PRIORITY", delegate { SectionProbeRegisteredOldFramesStillOwn(R, pool); });
                R.Section("TAKEOVER", delegate { SectionTakeover(R, pool); });
                R.Section("NEGATIVE", delegate { SectionNegative(R, pool); });
            }
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { CleanupAll(); }
        R.Finish();
    }
}
