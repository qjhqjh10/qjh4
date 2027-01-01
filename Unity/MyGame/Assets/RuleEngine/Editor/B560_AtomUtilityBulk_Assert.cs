// B560_AtomUtilityBulk_Assert.cs — 会话513 · 线 healmana：普通战术正文 trigger0 实用原子批量线（TacticUtility.ResetDuty / TacticUtility.HandBuffCost）
//
// 被测（产品 Core/StructuredAbility_AtomComposer_TacticUtilityBulk.cs；经内核 AtomComposer.cs 两行最小接线注册）：
//   · 帧 trigger0_tactic_utility_bulk（Order=100，晚于内置 trigger0_tactic=0 / reanimate 40 / summon_variant 44）：只在既有帧都不认领时才被问到。
//   · TacticUtility.ResetDuty（ca475 resetDuty）：modifiers 全中性、已注册封闭单位目标适配器、同行休眠残块只入闸 → 逐目标唯一原语 RuleCore.AddResetDuty(ctx,target,ActionPriority.Instant)。
//   · TacticUtility.HandBuffCost（ca50 buffHand）：固定负 costChange、buffType2、until* 全零（永久手牌减费）、playersAffected∈{0,10,20}、limitedUses/numberOfUses∈{0,1}、
//       handBuff.targetCriteria ta50 friendly minions keywordFilter∈{0,5,10}；同行休眠 summon 固定列表残形只入闸不召唤 → 唯一原语 RunHandBuffRowOfEnchantment（B115_W20）。
//   · 独立计数 runs/steps/hits/declined/drift/resetDutyHits/handBuffHits；Dispatch 不调 base ⇒ 内置 v23 九计数逐字不变。
// 原版依据见产品文件头（PlayAbility.c:1934-1959 ca475 / BattleManager__AddResetDuty.c / __ResolveResetDuty.c；PlayAbility.c:1377-1454 ca50 / PlayerHand__AddHandEffect.c）。
// 夹具：真池 CardDatabase.Load + live truth（CardAbilitiesTruth.Find）+ 合成督军/部队/真池 ASH81·ASH62·AM12；合成 truth DTO 只进内存不写文件。
// 仅 Editor/ownerprobe L1 实现级；不是原版动态对拍/批验收。不跑 Unity/游戏/git，不改 truth/台账/Resources/旧断言。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B560_AtomUtilityBulk_Assert
{
    const string Tag = "B560UTILITY";
    const int SeedBase = 560000;
    static readonly string[] LiveIds = { "AM47", "GOF53", "SOR61" };

    // ── 计数访问器（只读 ForTest）──────────────────────────────────────────────────────────────────────────
    static int URuns { get { return RuleCore.StructuredTacticUtilityRunsForTest; } }
    static int USteps { get { return RuleCore.StructuredTacticUtilityStepsForTest; } }
    static int UHits { get { return RuleCore.StructuredTacticUtilityHitsForTest; } }
    static int UDeclined { get { return RuleCore.StructuredTacticUtilityDeclinedForTest; } }
    static int UDrift { get { return RuleCore.StructuredTacticUtilityDriftRejectsForTest; } }
    static int UReset { get { return RuleCore.StructuredTacticUtilityResetHitsForTest; } }
    static int UHand { get { return RuleCore.StructuredTacticUtilityHandBuffHitsForTest; } }
    static void ResetAll() { RuleCore.ResetStructuredAtomRowComposerForTest(); }

    sealed class Kit
    {
        public int URuns, USteps, UHits, UDeclined, UDrift, UReset, UHand;
        public int BRuns, BSteps, BHits, BDeclined, BDrift, BHeals, BHealActual, BStatHits, BTraitHits;
        public int OldExec, OldApplied, OldSteps, OldDeclined, OldDrift, DrawRows, DrawTutors;
    }
    static Kit Now()
    {
        return new Kit
        {
            URuns = URuns, USteps = USteps, UHits = UHits, UDeclined = UDeclined, UDrift = UDrift, UReset = UReset, UHand = UHand,
            BRuns = RuleCore.StructuredAtomRowComposerRunsForTest, BSteps = RuleCore.StructuredAtomRowComposerStepsForTest, BHits = RuleCore.StructuredAtomRowComposerHitsForTest,
            BDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, BDrift = RuleCore.StructuredAtomRowComposerDriftForTest, BHeals = RuleCore.StructuredAtomRowComposerHealsForTest,
            BHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, BStatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, BTraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            OldExec = RuleCore.StructuredAtomExecutionsForTest, OldApplied = RuleCore.StructuredAtomAppliedForTest, OldSteps = RuleCore.StructuredAtomStepsForTest, OldDeclined = RuleCore.StructuredAtomDeclinedForTest, OldDrift = RuleCore.StructuredAtomDriftRejectsForTest,
            DrawRows = RuleCore.StructuredAtomRowComposerDrawExpandedRowsForTest, DrawTutors = RuleCore.StructuredAtomRowComposerDrawExpandedTutorDrawsForTest,
        };
    }
    static bool BuiltinSame(Kit a, Kit b)
    {
        return a.BRuns == b.BRuns && a.BSteps == b.BSteps && a.BHits == b.BHits && a.BDeclined == b.BDeclined && a.BDrift == b.BDrift && a.BHeals == b.BHeals && a.BHealActual == b.BHealActual && a.BStatHits == b.BStatHits && a.BTraitHits == b.BTraitHits;
    }
    // 会话513 最小原位适配：非成员负向名单含 3a52026b… Cadian Honour——全池只读 Owns 问到它时新帧形状可解但运行期投影不符，内核如实记 Drift 恰+1（零执行、非本 Utility 帧计数）。其余内置八计数与旧计数必须逐项不变。
    static bool BuiltinSameOnlyCadianBoundaryDrift(Kit a, Kit b)
    {
        return b.BRuns == a.BRuns && b.BSteps == a.BSteps && b.BHits == a.BHits && b.BDeclined == a.BDeclined && b.BDrift == a.BDrift + 1 && b.BHeals == a.BHeals && b.BHealActual == a.BHealActual && b.BStatHits == a.BStatHits && b.BTraitHits == a.BTraitHits;
    }
    static bool OldSame(Kit a, Kit b)
    {
        return a.OldExec == b.OldExec && a.OldApplied == b.OldApplied && a.OldSteps == b.OldSteps && a.OldDeclined == b.OldDeclined && a.OldDrift == b.OldDrift;
    }
    static bool OwnZero(Kit a) { return a.URuns == 0 && a.USteps == 0 && a.UHits == 0 && a.UDeclined == 0 && a.UDrift == 0 && a.UReset == 0 && a.UHand == 0; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KD(Kit b, Kit a)
    {
        return "own[runs" + Signed(a.URuns - b.URuns) + " steps" + Signed(a.USteps - b.USteps) + " hits" + Signed(a.UHits - b.UHits) + " declined" + Signed(a.UDeclined - b.UDeclined) + " drift" + Signed(a.UDrift - b.UDrift) + " reset" + Signed(a.UReset - b.UReset) + " hand" + Signed(a.UHand - b.UHand) + "]"
            + " builtinSame=" + BuiltinSame(b, a) + " oldSame=" + OldSame(b, a) + " drawRows" + Signed(a.DrawRows - b.DrawRows) + " tutors" + Signed(a.DrawTutors - b.DrawTutors);
    }
    static bool NoOwnEffect(Kit b, Kit a) { return b.URuns == a.URuns && b.USteps == a.USteps && b.UHits == a.UHits && b.UDeclined == a.UDeclined && b.UDrift == a.UDrift && b.UReset == a.UReset && b.UHand == a.UHand && BuiltinSame(b, a) && OldSame(b, a); }

    // ── 夹具（同 B556：真池 + 合成督军/部队；不跑 Unity/游戏）──────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B560_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(5);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B560_HERO0") }, new List<CardDef> { Hero("B560_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 12; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string St(UnitState u)
    {
        return u == null ? "null" : ("used=" + (u.ActiveAbilityUsed ? 1 : 0) + " duty=" + (u.DutyUsed ? 1 : 0) + " exh=" + (u.Exhausted ? 1 : 0) + " atkTurn=" + u.AttacksThisTurn + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " tmp=" + TempCount(u));
    }
    static void Pump(BattleContext ctx) { RuleCore.PumpActionQueues(ctx); }
    static int HandIndexOf(BattleContext ctx, int p, string cardId) { var h = ctx.Players[p].Hand; for (int i = 0; i < h.Count; i++) if (h[i] != null && h[i].Card != null && h[i].Card.Id == cardId) return i; return -1; }
    static bool HandHas(BattleContext ctx, int p, string cardId) { return HandIndexOf(ctx, p, cardId) >= 0; }

    // ── 合成 truth DTO（只进内存；⛔ 不写 truth 文件）────────────────────────────────────────────────────────
    static CardAbilitiesTruth.LogicDto Rd(int ta)
    {
        return new CardAbilitiesTruth.LogicDto { chosenAbility = 475, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta } };
    }
    static CardAbilitiesTruth.CardDto Tc(string id, params CardAbilitiesTruth.LogicDto[] lgs)
    {
        return new CardAbilitiesTruth.CardDto { id = id, name = id, cardType = 20, abilities = new[] { new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = lgs } } };
    }
    static CardDef Tactic(string id) { return new CardDef(id, id, "tactic", "", "common", "Test", 0, 0, 0, 0); }
    static void Rej(OwnerAssertReporter R, string label, CardAbilitiesTruth.CardDto tc, string needle)
    {
        string why; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tc, out why);
        R.Ok(s == null && why != null && why.IndexOf(needle, StringComparison.Ordinal) >= 0, "NEG." + label, "snapshot=" + (s != null ? "ACCEPTED" : "null") + " why=" + why);
    }

    // ==================================================================================================
    //  DATA：live truth 精确形状 + 自然认领门 + 非成员
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); Kit k0 = Now();
        var a = Get(pool, "AM47"); var g = Get(pool, "GOF53"); var s = Get(pool, "SOR61");
        R.Ok(pool != null && pool.Count >= 1100 && a != null && g != null && s != null, "DATA.host.liveCardsPresent", "pool=" + (pool != null ? pool.Count : -1) + " AM47=" + (a != null) + " GOF53=" + (g != null) + " SOR61=" + (s != null));
        if (a == null || g == null || s == null) return;
        var ta = CardAbilitiesTruth.Find("AM47"); var tg = CardAbilitiesTruth.Find("GOF53"); var ts = CardAbilitiesTruth.Find("SOR61");
        R.Ok(ta != null && tg != null && ts != null && ta.cardType == 20 && ta.abilities != null && ta.abilities.Length == 1 && ta.abilities[0].trigger == 0 && ta.abilities[0].logic.Length == 2, "DATA.truth.AM47.oneTrigger0AbilityTwoRows", "truth=" + (ta != null));
        if (ta == null || tg == null || ts == null) return;
        string why;
        var sa = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out why);
        R.Ok(sa != null && sa.CardId == "AM47" && sa.FrameKey == "trigger0_tactic_utility_bulk" && sa.RowCount == 2 && sa.CardType == 20 && sa.MaxTargets == 1 && sa.Targeted == 0, "DATA.decode.AM47.frameRows.cardMaxTargets1Allowed", sa == null ? ("null why=" + why) : ("frame=" + sa.FrameKey + " rows=" + sa.RowCount + " cardMaxT=" + sa.MaxTargets + " targeted=" + sa.Targeted));
        if (sa == null) return;
        R.Ok(sa.Kind[0] == "TacticUtility.ResetDuty" && sa.Ca[0] == 475 && sa.Ta[0] == 10 && sa.TargetShape[0] == "ta10_allfiltered_clean" && sa.Priority[0] == (int)ActionPriority.Instant && sa.DormantBuff[0] == 0 && sa.Kind[1] == "LineA.DrawExpanded" && sa.Ca[1] == 0 && sa.TargetShape[1] == "linea_ca0_draw_expanded",
            "DATA.decode.AM47.row0ResetDuty_ta10clean_row1DrawExpanded", "k0=" + sa.Kind[0] + "/ca" + sa.Ca[0] + "/ta" + sa.Ta[0] + "/" + sa.TargetShape[0] + "/prio" + sa.Priority[0] + " k1=" + sa.Kind[1] + "/ca" + sa.Ca[1] + "/" + sa.TargetShape[1]);
        var sg = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out why);
        R.Ok(sg != null && sg.RowCount == 1 && sg.CardType == 20 && sg.Targeted == 0 && sg.Kind[0] == "TacticUtility.HandBuffCost" && sg.Ca[0] == 50 && sg.TargetShape[0] == "tacticutility_ca50_handbuff" && sg.CostChange[0] == -2 && sg.HandPlayersAffected[0] == 0 && sg.LimitedUses[0] == 1 && sg.NumberOfUses[0] == 1 && sg.DormantSummonCount[0] == 2,
            "DATA.decode.GOF53.singleRowHandBuffCost.permanent_cost-2_uses1_dormantSummon2", sg == null ? ("null why=" + why) : ("kind=" + sg.Kind[0] + " cost=" + sg.CostChange[0] + " pa=" + sg.HandPlayersAffected[0] + " uses=" + sg.LimitedUses[0] + "/" + sg.NumberOfUses[0] + " dormantSummon=" + sg.DormantSummonCount[0]));
        var ss = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ts, out why);
        R.Ok(ss != null && ss.RowCount == 1 && ss.CardType == 20 && ss.Kind[0] == "TacticUtility.HandBuffCost" && ss.Ca[0] == 50 && ss.CostChange[0] == -2 && ss.HandPlayersAffected[0] == 0 && ss.LimitedUses[0] == 1 && ss.NumberOfUses[0] == 1 && ss.DormantSummonCount[0] == 2,
            "DATA.decode.SOR61.singleRowHandBuffCost.permanent_cost-2_uses1_dormantSummon2", ss == null ? ("null why=" + why) : ("kind=" + ss.Kind[0] + " cost=" + ss.CostChange[0] + " pa=" + ss.HandPlayersAffected[0] + " uses=" + ss.LimitedUses[0] + "/" + ss.NumberOfUses[0] + " dormantSummon=" + ss.DormantSummonCount[0]));
        Kit kPure = Now();
        R.Ok(OwnZero(kPure) && NoOwnEffect(k0, kPure), "DATA.decodePure.zeroCountersZeroDriftZeroRng", KD(k0, kPure));
        // 自然认领门（同生产分流：旧 atom lane / v18 / v21 优先 → 本帧 decode → 运行期投影）
        ResetAll(); bool oa = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(a); bool og = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(g); bool os = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(s);
        var na = RuleCore.StructuredAtomRowComposerSnapshotForTest(a); var ng = RuleCore.StructuredAtomRowComposerSnapshotForTest(g); var ns = RuleCore.StructuredAtomRowComposerSnapshotForTest(s);
        R.Ok(oa && og && os && na != null && na.Length == 1 && ng != null && ng.Length == 1 && ns != null && ns.Length == 1, "DATA.gate.naturalClaims.AM47_GOF53_SOR61", "AM47=" + oa + " GOF53=" + og + " SOR61=" + os);
        R.Ok(na != null && na.Length == 1 && na[0].StepKinds != null && na[0].StepKinds.Length == 2 && na[0].StepKinds[0] == "TacticUtility.ResetDuty" && na[0].StepKinds[1] == "LineA.DrawExpanded", "DATA.gate.AM47.kinds.ResetDuty_DrawExpanded", na != null && na.Length == 1 && na[0].StepKinds != null ? string.Join("/", na[0].StepKinds) : "none");
        R.Ok(ng != null && ng.Length == 1 && ng[0].StepKinds != null && ng[0].StepKinds.Length == 1 && ng[0].StepKinds[0] == "TacticUtility.HandBuffCost" && ns != null && ns.Length == 1 && ns[0].StepKinds != null && ns[0].StepKinds.Length == 1 && ns[0].StepKinds[0] == "TacticUtility.HandBuffCost", "DATA.gate.GOF53_SOR61.kinds.HandBuffCost", "GOF53=" + (ng != null && ng.Length == 1 ? string.Join("/", ng[0].StepKinds) : "none") + " SOR61=" + (ns != null && ns.Length == 1 ? string.Join("/", ns[0].StepKinds) : "none"));
        var kGate = Now();
        R.Ok(UDrift == 0 && OwnZero(kGate) && NoOwnEffect(k0, kGate), "DATA.gate.pureReadOnly.zeroOwnCounters.zeroDrift.oldCountersUnchanged", KD(k0, kGate));
        // 非成员：这些 live 卡不被本帧认领（仍归旧路/其它 owner），且解码给出封闭拒因
        // 会话513 最小原位适配：隐藏 cc118386… Lead by Example 在 buffothers2 与 healmana 同时存在时由组合世界正当整卡认领（kinds=BuffOthers2.AddStats/TacticUtility.ResetDuty，见实测 50 集与 B558 跨 owner 协同），移出本帧非成员负向名单；其余 13 张仍不被 v23 认领且本帧解码给出封闭拒因。
        string[] notOurs = { "SW60", "AM49", "DA40", "SOR74", "UM45", "TAU51", "TL47", "GOF103", "SAU55", "DA43", "SOR59", "SOR39", "3a52026b99bb56f40aa9dc130fc66f34" };
        var bad = new StringBuilder(); int nNeg = 0;
        foreach (var id in notOurs)
        {
            var c = Get(pool, id); var t = CardAbilitiesTruth.Find(id); if (c == null || t == null) { bad.Append(id).Append(":missing "); continue; }
            if (RuleCore.StructuredAtomOwnsRowComposerTacticForTest(c)) bad.Append(id).Append(":CLAIMED ");
            string w; var sn = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(t, out w);
            if (sn != null || string.IsNullOrEmpty(w)) bad.Append(id).Append(":noWhy "); else nNeg++;
        }
        R.Ok(bad.Length == 0 && nNeg == notOurs.Length && UDrift == 0 && BuiltinSameOnlyCadianBoundaryDrift(k0, Now()) && OldSame(k0, Now()), "DATA.nonMembers.rejectedNotClaimed.onlyCadianBoundaryKernelDrift1.zeroOwnCountersZeroDrift", "n=" + nNeg + "/" + notOurs.Length + " bad=[" + bad + "] " + KD(k0, Now()) + " lastWhy=" + LastWhy(ts));
        ResetAll();
    }
    static string LastWhy(CardAbilitiesTruth.CardDto tc) { string w; RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tc, out w); return w; }

    // ==================================================================================================
    //  POS_LIVE：三张 live 卡经生产入口（真 PlayCard / 真池 CardDef）
    // ==================================================================================================
    static void SectionPosLive(OwnerAssertReporter R, List<CardDef> pool)
    {
        // A) AM47 真手牌自然打出（P1 17 能 = 20-3；耗尽/主动位复位；督军+部队；敌方不动；定向抽部队）
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 1); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var h0 = p0.Warlord; var h1 = p1.Warlord;
        var a = Place(ctx, 0, 0, Troop("B560_A", 2, 5, 1)); var b = Place(ctx, 0, 1, Troop("B560_B", 3, 6, 1)); var e = Place(ctx, 1, 5, Troop("B560_E", 4, 7, 1)); var e2 = Place(ctx, 1, 6, Troop("B560_E2", 1, 2, 1));
        if (a == null || b == null || e == null || e2 == null) { R.Ok(false, "POS.AM47.natural.setup", "missing"); return; }
        h0.ActiveAbilityUsed = true; h0.DutyUsed = true; a.ActiveAbilityUsed = true; b.ActiveAbilityUsed = true; b.DutyUsed = true; e.ActiveAbilityUsed = true; e.DutyUsed = true; e2.ActiveAbilityUsed = false; h1.ActiveAbilityUsed = true;
        string ea0 = St(e), eb0 = St(e2), h10 = St(h1); int h0hp = h0.Health, ahp = a.Health, bhp = b.Health;
        var tac = new CardDef("B560_TACDECK", "TacDeck", "tactic", "", "common", "Test", 1, 0, 0, 0); var trp = new CardDef("B560_TRPDECK", "TrpDeck", "unit", "", "common", "Test", 1, 2, 2, 1);
        p0.Deck.Clear(); p0.Deck.Add(ctx.NewInstance(tac)); p0.Deck.Add(ctx.NewInstance(tac)); p0.Deck.Add(ctx.NewInstance(trp));
        var card = Get(pool, "AM47"); p0.Hand.Add(ctx.NewInstance(card)); int idx = p0.Hand.Count - 1;
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out _, null); Pump(ctx); Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 3 && p0.Energy == 17, "POS.AM47.natural.playedPaid3", "code=" + code + " energy=" + p0.Energy);
        R.Ok(h0.ActiveAbilityUsed == false && a.ActiveAbilityUsed == false && b.ActiveAbilityUsed == false, "POS.AM47.natural.friendlyWarlordAndAllUnitsRecharged", "h0 " + St(h0) + " | a " + St(a) + " | b " + St(b));
        R.Ok(e.ActiveAbilityUsed && e2.ActiveAbilityUsed == false && St(e) == ea0 && St(e2) == eb0 && St(h1) == h10, "POS.AM47.natural.enemyUntouched", "e " + St(e) + " | e2 " + St(e2) + " | h1 " + St(h1));
        R.Ok(h0.DutyUsed && b.DutyUsed && e.DutyUsed && h0.Health == h0hp && a.Health == ahp && b.Health == bhp && TempCount(a) == 0 && TempCount(b) == 0, "POS.AM47.natural.primitiveOnlyClearsActiveAbilityUsed.dutyFlagHpTempUntouched", "h0 " + St(h0) + " | b " + St(b));
        int ti = HandIndexOf(ctx, 0, "B560_TRPDECK");
        R.Ok(ti >= 0 && !HandHas(ctx, 0, "B560_TACDECK") && p0.Hand.Count == 1 && p0.Deck.Count == 2 && p0.Discard.Count == 1, "POS.AM47.natural.tutorsOnlyTroop_playedCardToDiscard", "hand=" + p0.Hand.Count + " ti=" + ti + " deck=" + p0.Deck.Count + " discard=" + p0.Discard.Count + " first=" + (p0.Hand.Count > 0 ? p0.Hand[0].Card.Id : "-"));
        R.Ok(k1.URuns - k0.URuns == 1 && k1.USteps - k0.USteps == 2 && k1.UHits - k0.UHits == 4 && k1.UReset - k0.UReset == 3 && k1.UHand == k0.UHand && k1.UDeclined == k0.UDeclined && k1.UDrift == k0.UDrift && BuiltinSame(k0, k1) && OldSame(k0, k1) && k1.DrawRows - k0.DrawRows == 1 && k1.DrawTutors - k0.DrawTutors == 1,
            "POS.AM47.natural.counters.runs1_steps2_hits4_reset3_builtinNineUnchanged", KD(k0, k1));
        R.Ok(ctx.RandomNumbersIndex == ri0, "POS.AM47.natural.singleTroopCandidate.noRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);

        // B) AM47 直驱同一帧（合成对手/候选）：2 候选抢 1 槽 → RNG 恰 1 格；耗尽/攻击次数/职责位原语不清；敌方不动
        ResetAll();
        var c2 = Ctx(pool, SeedBase + 2); var q0 = c2.Players[0]; var q1 = c2.Players[1]; var w0 = q0.Warlord; var w1 = q1.Warlord;
        var u = Place(c2, 0, 0, Troop("B560_U", 2, 5, 1)); var foe = Place(c2, 1, 5, Troop("B560_FOE", 4, 7, 1));
        if (u == null || foe == null) { R.Ok(false, "POS.AM47.direct.setup", "missing"); return; }
        w0.ActiveAbilityUsed = true; w0.DutyUsed = true; u.ActiveAbilityUsed = true; u.DutyUsed = true; u.Exhausted = true; u.AttacksThisTurn = 2; foe.ActiveAbilityUsed = true; w1.ActiveAbilityUsed = true;
        string foe0 = St(foe), w10 = St(w1); int w0hp = w0.Health, uhp = u.Health, uatk = u.Attack;
        q0.Deck.Clear(); q0.Deck.Add(c2.NewInstance(Troop("B560_T1", 2, 2, 1))); q0.Deck.Add(c2.NewInstance(Troop("B560_T2", 3, 3, 1))); q0.Deck.Add(c2.NewInstance(Troop("B560_T3", 4, 4, 1)));
        var dto = CardAbilitiesTruth.Find("AM47"); var cardDef = Tactic("AM47"); int ri1 = c2.RandomNumbersIndex; Kit d0 = Now(); int fired;
        bool ok = RuleCore.TacticUtilityBulkTryExecuteForTest(c2, 0, cardDef, dto, null, out fired); Pump(c2); Kit d1 = Now();
        int drawn = (HandHas(c2, 0, "B560_T1") ? 1 : 0) + (HandHas(c2, 0, "B560_T2") ? 1 : 0) + (HandHas(c2, 0, "B560_T3") ? 1 : 0);
        R.Ok(ok && fired == 3 && w0.ActiveAbilityUsed == false && u.ActiveAbilityUsed == false, "POS.AM47.direct.fired3.resetWarlordAndUnit", "ok=" + ok + " fired=" + fired + " w0 " + St(w0) + " | u " + St(u));
        R.Ok(u.Exhausted && u.AttacksThisTurn == 2 && u.DutyUsed && w0.DutyUsed && u.Attack == uatk && u.Health == uhp && w0.Health == w0hp && TempCount(u) == 0, "POS.AM47.direct.leavesExhaustedAttacksThisTurnDutyUsedHpUntouched", "u " + St(u) + " | w0 " + St(w0));
        R.Ok(St(foe) == foe0 && St(w1) == w10 && foe.ActiveAbilityUsed, "POS.AM47.direct.enemyUntouched", "foe " + St(foe) + " | w1 " + St(w1));
        R.Ok(drawn == 1 && q0.Hand.Count == 1 && q0.Deck.Count == 2, "POS.AM47.direct.tutorPickedExactlyOneOfTwoCandidates", "drawn=" + drawn + " hand=" + q0.Hand.Count + " deck=" + q0.Deck.Count);
        R.Ok(c2.RandomNumbersIndex - ri1 == 1, "POS.AM47.direct.twoCandidatesOneSlot.rngExactly1", "riΔ=" + (c2.RandomNumbersIndex - ri1));
        R.Ok(d1.URuns - d0.URuns == 1 && d1.USteps - d0.USteps == 2 && d1.UHits - d0.UHits == 3 && d1.UReset - d0.UReset == 2 && d1.UHand == d0.UHand && d1.UDeclined == d0.UDeclined && d1.UDrift == 0 && BuiltinSame(d0, d1) && OldSame(d0, d1) && d1.DrawRows - d0.DrawRows == 1 && d1.DrawTutors - d0.DrawTutors == 1,
            "POS.AM47.direct.counters.runs1_steps2_hits3_reset2_draw1", KD(d0, d1));

        // C) GOF53 真手牌自然打出：手牌中真载具 ASH81 4→2、步兵/战术/牌库不动；休眠 summon 不召唤任何单位；0 RNG
        ResetAll();
        var c3 = Ctx(pool, SeedBase + 3); var r0 = c3.Players[0];
        var defV = Get(pool, "ASH81"); var defI = Get(pool, "ASH62"); var defT = Get(pool, "AM47"); var g53 = Get(pool, "GOF53"); var i61 = Get(pool, "SOR61");
        if (defV == null || defI == null || defT == null || g53 == null || i61 == null) { R.Ok(false, "POS.GOF53.setup", "missing pool cards"); return; }
        var iv = c3.NewInstance(defV); var ii = c3.NewInstance(defI); var it = c3.NewInstance(defT); r0.Hand.Add(iv); r0.Hand.Add(ii); r0.Hand.Add(it);
        int v0 = RuleCore.CostOf(c3, 0, iv), i0 = RuleCore.CostOf(c3, 0, ii), t0 = RuleCore.CostOf(c3, 0, it);
        int board0 = 0; for (int sl = 0; sl < BoardSpec.Size; sl++) if (r0.Board[sl] != null) board0++;
        int deckBefore = r0.Deck.Count, ri3 = c3.RandomNumbersIndex; Kit g0 = Now();
        r0.Hand.Add(c3.NewInstance(g53)); int gidx = r0.Hand.Count - 1;
        int gcode = RuleCore.PlayCard(c3, 0, gidx, -1, out _, null); Pump(c3); Kit g1 = Now();
        int board1 = 0; for (int sl = 0; sl < BoardSpec.Size; sl++) if (r0.Board[sl] != null) board1++;
        R.Ok(gcode == RuleCodes.OK && r0.Energy == 20 && r0.Hand.Count == 3 && r0.Discard.Count == 1, "POS.GOF53.natural.defenceCost0Played", "code=" + gcode + " energy=" + r0.Energy + " hand=" + r0.Hand.Count + " discard=" + r0.Discard.Count);
        R.Ok(v0 == 4 && i0 == 4 && t0 == 3 && RuleCore.CostOf(c3, 0, iv) == 2 && RuleCore.CostOf(c3, 0, ii) == 4 && RuleCore.CostOf(c3, 0, it) == 3, "POS.GOF53.natural.vehicle4to2_infantryAndTacticUntouched", "ASH81 " + v0 + "→" + RuleCore.CostOf(c3, 0, iv) + " ASH62 " + i0 + "→" + RuleCore.CostOf(c3, 0, ii) + " AM47 " + t0 + "→" + RuleCore.CostOf(c3, 0, it));
        R.Ok(board1 == board0 && r0.Deck.Count == deckBefore && c3.RandomNumbersIndex == ri3, "POS.GOF53.natural.dormantSummonNotExecuted.zeroRng", "board " + board0 + "→" + board1 + " deck " + deckBefore + "→" + r0.Deck.Count + " riΔ=" + (c3.RandomNumbersIndex - ri3));
        R.Ok(g1.URuns - g0.URuns == 1 && g1.USteps - g0.USteps == 1 && g1.UHits - g0.UHits == 1 && g1.UHand - g0.UHand == 1 && g1.UReset == g0.UReset && g1.UDeclined == g0.UDeclined && g1.UDrift == 0 && BuiltinSame(g0, g1) && OldSame(g0, g1), "POS.GOF53.natural.counters.runs1_steps1_hits1_hand1_builtinNineUnchanged", KD(g0, g1));

        // D) SOR61 直驱同一帧：步兵 ASH62 4→2、AM12 3→1；载具 ASH81、战术、牌库、敌方手牌不动；休眠 summon 不召唤
        ResetAll();
        var c4 = Ctx(pool, SeedBase + 4); var s0 = c4.Players[0]; var s1 = c4.Players[1];
        var jv = c4.NewInstance(defV); var ji = c4.NewInstance(defI); var jt = c4.NewInstance(defT); var j2 = c4.NewInstance(Get(pool, "AM12"));
        var oval = c4.NewInstance(defV); s0.Hand.Add(jv); s0.Hand.Add(ji); s0.Hand.Add(jt); s0.Hand.Add(j2); s1.Hand.Add(oval);
        int jv0 = RuleCore.CostOf(c4, 0, jv), ji0 = RuleCore.CostOf(c4, 0, ji), jt0 = RuleCore.CostOf(c4, 0, jt), j20 = RuleCore.CostOf(c4, 0, j2), ov0 = RuleCore.CostOf(c4, 1, oval);
        int b0 = 0; for (int sl = 0; sl < BoardSpec.Size; sl++) { if (s0.Board[sl] != null) b0++; if (s1.Board[sl] != null) b0++; }
        int ri4 = c4.RandomNumbersIndex; Kit s4 = Now(); int fired4;
        bool ok4 = RuleCore.TacticUtilityBulkTryExecuteForTest(c4, 0, i61, CardAbilitiesTruth.Find("SOR61"), null, out fired4); Pump(c4); Kit s5 = Now();
        int b1 = 0; for (int sl = 0; sl < BoardSpec.Size; sl++) { if (s0.Board[sl] != null) b1++; if (s1.Board[sl] != null) b1++; }
        R.Ok(ok4 && fired4 == 2 && j20 == 3 && ji0 == 4 && j20 == 3, "POS.SOR61.direct.fired2", "ok=" + ok4 + " fired=" + fired4);
        R.Ok(RuleCore.CostOf(c4, 0, ji) == 2 && RuleCore.CostOf(c4, 0, j2) == 1, "POS.SOR61.direct.infantryASH62_4to2_AM12_3to1", "ASH62 " + ji0 + "→" + RuleCore.CostOf(c4, 0, ji) + " AM12 " + j20 + "→" + RuleCore.CostOf(c4, 0, j2));
        R.Ok(RuleCore.CostOf(c4, 0, jv) == jv0 && jv0 == 4 && RuleCore.CostOf(c4, 0, jt) == jt0 && jt0 == 3 && RuleCore.CostOf(c4, 1, oval) == ov0 && ov0 == 4, "POS.SOR61.direct.vehicleTacticEnemyHandUntouched", "ASH81 " + jv0 + "→" + RuleCore.CostOf(c4, 0, jv) + " AM47 " + jt0 + "→" + RuleCore.CostOf(c4, 0, jt) + " enemyASH81 " + ov0 + "→" + RuleCore.CostOf(c4, 1, oval));
        R.Ok(b1 == b0 && c4.RandomNumbersIndex == ri4 && s0.Deck.Count == 12 && s0.Discard.Count == 0, "POS.SOR61.direct.noSummon.zeroRng.deckUntouched", "board " + b0 + "→" + b1 + " riΔ=" + (c4.RandomNumbersIndex - ri4) + " deck=" + s0.Deck.Count + " discard=" + s0.Discard.Count);
        R.Ok(s5.URuns - s4.URuns == 1 && s5.USteps - s4.USteps == 1 && s5.UHits - s4.UHits == 2 && s5.UHand - s4.UHand == 2 && s5.UReset == s4.UReset && s5.UDeclined == s4.UDeclined && s5.UDrift == 0 && BuiltinSame(s4, s5) && OldSame(s4, s5), "POS.SOR61.direct.counters.runs1_steps1_hits2_hand2_builtinNineUnchanged", KD(s4, s5));
        ResetAll();
    }

    // ==================================================================================================
    //  POS_SYNTH：同一帧/原语的一般形状（ta30 点定 + 休眠 buff 不施加；无目标空表；满血/重复清位幂等）
    // ==================================================================================================
    static void SectionPosSynth(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① ca475 ta30 点定 + 同行休眠 buff bt1 health+2（不施加）：只清点定者 ActiveAbilityUsed，生命/攻/甲/TempBuff 不动，旁人不被清
        ResetAll();
        var ctx = Ctx(pool, SeedBase + 11); var w0 = ctx.Players[0].Warlord; var chosen = Place(ctx, 0, 0, Troop("B560_CH", 2, 5, 1)); var other = Place(ctx, 0, 1, Troop("B560_OT", 3, 6, 1)); var foe = Place(ctx, 1, 5, Troop("B560_EN", 4, 7, 1));
        if (chosen == null || other == null || foe == null) { R.Ok(false, "SYNTH.chosen.setup", "missing"); return; }
        w0.ActiveAbilityUsed = true; chosen.ActiveAbilityUsed = true; other.ActiveAbilityUsed = true; foe.ActiveAbilityUsed = true;
        var lg = Rd(30); lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 2 };
        var tc = Tc("B560_SYNTH_RD30_BUFFDORMANT", lg); string why; var snap = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tc, out why);
        R.Ok(snap != null && snap.RowCount == 1 && snap.Kind[0] == "TacticUtility.ResetDuty" && snap.Ta[0] == 30 && snap.TargetShape[0] == "ta30_chosen" && snap.DormantBuff[0] == 1, "SYNTH.rd30.dormantBuffDecodedAsResidue", snap == null ? ("null:" + why) : ("kind=" + snap.Kind[0] + "/" + snap.TargetShape[0] + " dormantBuff=" + snap.DormantBuff[0]));
        Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex; int fired;
        bool ok = RuleCore.TacticUtilityBulkTryExecuteForTest(ctx, 0, Tactic("B560_SYNTH_RD30_BUFFDORMANT"), tc, chosen, out fired); Pump(ctx); Kit k1 = Now();
        R.Ok(ok && fired == 1 && chosen.ActiveAbilityUsed == false && chosen.DutyUsed == false && w0.ActiveAbilityUsed && other.ActiveAbilityUsed && foe.ActiveAbilityUsed, "SYNTH.rd30.onlyChosenClearedOthersStay", "ok=" + ok + " fired=" + fired + " chosen " + St(chosen) + " | other " + St(other) + " | w0 " + St(w0) + " | foe " + St(foe));
        R.Ok(chosen.Health == 5 && chosen.MaxHealth == 5 && chosen.Attack == 2 && chosen.Armor == 0 && TempCount(chosen) == 0, "SYNTH.rd30.dormantBuffNeverApplied", St(chosen));
        R.Ok(k1.URuns - k0.URuns == 1 && k1.USteps - k0.USteps == 1 && k1.UHits - k0.UHits == 1 && k1.UReset - k0.UReset == 1 && k1.UHand == k0.UHand && k1.UDrift == 0 && BuiltinSame(k0, k1) && OldSame(k0, k1) && ctx.RandomNumbersIndex == ri0, "SYNTH.rd30.countersAndZeroRng", KD(k0, k1));
        // ② 重复施放幂等：已为 false 再清仍计 1 次入队/命中；无 TempBuff/属性漂移
        int fired2; bool ok2 = RuleCore.TacticUtilityBulkTryExecuteForTest(ctx, 0, Tactic("B560_SYNTH_RD30_BUFFDORMANT"), tc, chosen, out fired2); Pump(ctx);
        R.Ok(ok2 && fired2 == 1 && chosen.ActiveAbilityUsed == false && chosen.Health == 5 && TempCount(chosen) == 0 && URuns == 2 && UReset == 2 && UHand == 0, "SYNTH.rd30.repeatOnAlreadyClearIdempotent", "ok=" + ok2 + " fired=" + fired2 + " " + St(chosen) + " runs=" + URuns + " reset=" + UReset);
        // ③ chosen=null：ResolveUnitTargets 对 ta30 无点定给 Ok 空表（非非接受态）⇒ 帧认领但 0 目标：fired0/hits0/declined1/reset0；零状态零 RNG
        ResetAll(); int chUsed0 = chosen.ActiveAbilityUsed ? 1 : 0; Kit z0 = Now(); int f3; int ri3 = ctx.RandomNumbersIndex;
        bool ok3 = RuleCore.TacticUtilityBulkTryExecuteForTest(ctx, 0, Tactic("B560_SYNTH_RD30_BUFFDORMANT"), tc, null, out f3); Kit z1 = Now();
        R.Ok(ok3 && f3 == 0 && z1.URuns - z0.URuns == 1 && z1.USteps - z0.USteps == 1 && z1.UHits == z0.UHits && z1.UReset == z0.UReset && z1.UHand == z0.UHand && z1.UDeclined - z0.UDeclined == 1 && z1.UDrift == 0 && BuiltinSame(z0, z1) && OldSame(z0, z1) && ctx.RandomNumbersIndex == ri3 && chosen.Health == 5 && (chosen.ActiveAbilityUsed ? 1 : 0) == chUsed0, "SYNTH.rd30.nullChosen.emptyTargetTable.claimedDeclined1_zeroStateZeroRng", "ok=" + ok3 + " fired=" + f3 + " " + KD(z0, z1));

        // ④ ca50 休眠 summon 固定列表残形：只登记记录/贴当前手牌，⛔ 不召唤 GOF1；新进手牌的载具也吃减费（先记记录后贴牌）
        ResetAll();
        var c2 = Ctx(pool, SeedBase + 12); var r0 = c2.Players[0]; var r1 = c2.Players[1];
        var defV = Get(pool, "ASH81"); var defI = Get(pool, "ASH62"); var g53 = Get(pool, "GOF53");
        if (defV == null || defI == null || g53 == null) { R.Ok(false, "SYNTH.handbuff.setup", "missing"); return; }
        var vh = c2.NewInstance(defV); r0.Hand.Add(vh);
        int b0 = 0; for (int sl = 0; sl < BoardSpec.Size; sl++) { if (r0.Board[sl] != null) b0++; if (r1.Board[sl] != null) b0++; }
        Kit h0 = Now(); int ri5 = c2.RandomNumbersIndex; int f5;
        bool ok5 = RuleCore.TacticUtilityBulkTryExecuteForTest(c2, 0, g53, CardAbilitiesTruth.Find("GOF53"), null, out f5); Pump(c2); Kit h1 = Now();
        int b1 = 0; for (int sl = 0; sl < BoardSpec.Size; sl++) { if (r0.Board[sl] != null) b1++; if (r1.Board[sl] != null) b1++; }
        R.Ok(ok5 && f5 == 1 && RuleCore.CostOf(c2, 0, vh) == 2 && c2.RandomNumbersIndex == ri5, "SYNTH.handbuff.currentHandVehicleDiscounted.noRng", "ok=" + ok5 + " fired=" + f5 + " cost=" + RuleCore.CostOf(c2, 0, vh));
        R.Ok(b1 == b0 && r0.Deck.Count == 12 && r1.Deck.Count == 12, "SYNTH.handbuff.dormantSummonNeverSummoned", "board " + b0 + "→" + b1 + " decks=" + r0.Deck.Count + "/" + r1.Deck.Count);
        // 新进手牌：真抽牌/入手入口 RuleCore.Draw 抽到牌库顶的载具 → 记录补挂 → 4→2
        r0.Deck.Clear(); r0.Deck.Add(c2.NewInstance(defV)); int deckN = r0.Deck.Count;
        RuleCore.Draw(c2, 0); Pump(c2);
        int newIdx = r0.Hand.Count - 1; bool newIsVeh = r0.Hand.Count == 2 && r0.Hand[newIdx].Card.Id == defV.Id;
        R.Ok(newIsVeh && RuleCore.CostOf(c2, 0, r0.Hand[newIdx]) == 2 && r0.Deck.Count == deckN - 1, "SYNTH.handbuff.laterDrawnVehicleAlsoDiscountedViaExistingRecord", "hand=" + r0.Hand.Count + " newVeh=" + newIsVeh + " cost=" + (newIsVeh ? RuleCore.CostOf(c2, 0, r0.Hand[newIdx]) : -1));
        R.Ok(h1.URuns - h0.URuns == 1 && h1.USteps - h0.USteps == 1 && h1.UHits - h0.UHits == 1 && h1.UHand - h0.UHand == 1 && h1.UReset == h0.UReset && h1.UDeclined == h0.UDeclined && h1.UDrift == 0 && BuiltinSame(h0, h1) && OldSame(h0, h1), "SYNTH.handbuff.counters.runs1_steps1_hits1_hand1", KD(h0, h1));
        // ⑤ ca50 空手：记录照样登记但 fired0 declined1；无手牌命中不改任何 CostOf
        ResetAll();
        var c3 = Ctx(pool, SeedBase + 13); Kit e0 = Now(); int f6;
        bool ok6 = RuleCore.TacticUtilityBulkTryExecuteForTest(c3, 0, g53, CardAbilitiesTruth.Find("GOF53"), null, out f6); Pump(c3); Kit e1 = Now();
        R.Ok(ok6 && f6 == 0 && e1.URuns - e0.URuns == 1 && e1.USteps - e0.USteps == 1 && e1.UHits == e0.UHits && e1.UHand == e0.UHand && e1.UDeclined - e0.UDeclined == 1 && e1.UDrift == 0 && BuiltinSame(e0, e1), "SYNTH.handbuff.emptyHand.claimedFired0_declined1", "ok=" + ok6 + " fired=" + f6 + " " + KD(e0, e1));
        ResetAll();
    }

    // ==================================================================================================
    //  NEG：truth 原位突变-还原（live GOF53 / AM47 / 合成 DTO）；封闭闸逐格
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R)
    {
        ResetAll(); Kit k0 = Now();
        var tg = CardAbilitiesTruth.Find("GOF53"); var lg = tg.abilities[0].logic[0]; var h = lg.handBuff; var ce = h.cardEffect; var c = h.targetCriteria;
        int hits = 0;
        int cc = ce.costChange; try { ce.costChange = 1; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("≥0", StringComparison.Ordinal) >= 0) hits++; } finally { ce.costChange = cc; }
        int ue = ce.untilEndOfTurn; try { ce.untilEndOfTurn = 1; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("untilEndOfTurn=1", StringComparison.Ordinal) >= 0) hits++; } finally { ce.untilEndOfTurn = ue; }
        int lu = h.limitedUses; try { h.limitedUses = 2; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("limitedUses=2", StringComparison.Ordinal) >= 0) hits++; } finally { h.limitedUses = lu; }
        int bt = ce.buffType; try { ce.buffType = 1; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("buffType=1", StringComparison.Ordinal) >= 0) hits++; } finally { ce.buffType = bt; }
        int kf = c.keywordFilter; try { c.keywordFilter = 7; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("keywordFilter=7", StringComparison.Ordinal) >= 0) hits++; } finally { c.keywordFilter = kf; }
        int hp = h.playersAffected; try { h.playersAffected = 30; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("playersAffected=30", StringComparison.Ordinal) >= 0) hits++; } finally { h.playersAffected = hp; }
        int cv = ce.costValueOptions; try { ce.costValueOptions = 1; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("动态取值", StringComparison.Ordinal) >= 0) hits++; } finally { ce.costValueOptions = cv; }
        int sa = lg.summon.summonAllTargets; try { lg.summon.summonAllTargets = 0; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("summonAllTargets=0", StringComparison.Ordinal) >= 0) hits++; } finally { lg.summon.summonAllTargets = sa; }
        var oldBuff = lg.buff; try { lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 12 }; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("logic.buff 非中性", StringComparison.Ordinal) >= 0) hits++; } finally { lg.buff = oldBuff; }
        var oldMult = lg.multiplier; try { lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out w); if (s == null && w != null && w.IndexOf("multiplier", StringComparison.Ordinal) >= 0) hits++; } finally { lg.multiplier = oldMult; }
        string wr; var back = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(tg, out wr);
        R.Ok(hits == 10 && back != null && back.CostChange[0] == -2 && back.DormantSummonCount[0] == 2, "NEG.liveGOF53.tenClosureMutationsRejected.thenRestoredAccepted", "hits=" + hits + "/10 restored=" + (back != null ? back.CostChange[0] + "/" + back.DormantSummonCount[0] : "null:" + wr));

        var ta = CardAbilitiesTruth.Find("AM47"); var rl = ta.abilities[0].logic[0]; int h2 = 0;
        int fm = rl.furtherMultiplier; try { rl.furtherMultiplier = 1; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("furtherMultiplier=1", StringComparison.Ordinal) >= 0) h2++; } finally { rl.furtherMultiplier = fm; }
        int pa = rl.playersAffected; try { rl.playersAffected = 10; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("playersAffected=10", StringComparison.Ordinal) >= 0) h2++; } finally { rl.playersAffected = pa; }
        int ch = rl.chanceOfHappening; try { rl.chanceOfHappening = 25; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("chanceOfHappening=25", StringComparison.Ordinal) >= 0) h2++; } finally { rl.chanceOfHappening = ch; }
        int ck = rl.checkIfCasterInPlay; try { rl.checkIfCasterInPlay = 1; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("checkIfCasterInPlay=1", StringComparison.Ordinal) >= 0) h2++; } finally { rl.checkIfCasterInPlay = ck; }
        var oldRb = rl.buff; try { rl.buff = new CardAbilitiesTruth.BuffDto { buffType = 2, costChange = -1 }; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("休眠 buff", StringComparison.Ordinal) >= 0) h2++; } finally { rl.buff = oldRb; }
        var oldSum = rl.summon; try { rl.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF1", "GOF1" }, summonAllTargets = 1 }; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("summon 非中性", StringComparison.Ordinal) >= 0) h2++; } finally { rl.summon = oldSum; }
        var oldMult2 = rl.multiplier; try { rl.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("multiplier", StringComparison.Ordinal) >= 0) h2++; } finally { rl.multiplier = oldMult2; }
        var oldTc = rl.targetCriteria; try { rl.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; string w; var s = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out w); if (s == null && w != null && w.IndexOf("targetCriteria 非已注册目标形状", StringComparison.Ordinal) >= 0) h2++; } finally { rl.targetCriteria = oldTc; }
        string wb = null; var backA = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(ta, out wb);
        R.Ok(h2 == 8 && backA != null && backA.RowCount == 2 && backA.Kind[0] == "TacticUtility.ResetDuty", "NEG.liveAM47.eightClosureMutationsRejected.thenRestoredAccepted", "hits=" + h2 + "/8 restored=" + (backA != null) + " " + wb);
        Kit kAfter = Now();
        R.Ok(NoOwnEffect(k0, kAfter) && OwnZero(kAfter), "NEG.liveMutations.pureDecode.zeroCountersZeroDrift", KD(k0, kAfter));

        // 合成 DTO 封闭闸逐格
        var okTc = Tc("B560_NEG_BASE", Rd(30)); string baseWhy; var baseSnap = RuleCore.TacticUtilityBulkDecodeSnapshotForTest(okTc, out baseWhy);
        R.Ok(baseSnap != null && baseSnap.Kind[0] == "TacticUtility.ResetDuty" && baseSnap.Ta[0] == 30, "NEG.synth.baselineAccepted", baseSnap == null ? baseWhy : baseSnap.Kind[0]);
        { var t = Tc("B560_NEG_TA20", Rd(20)); Rej(R, "rd.ta20.unsupportedTargetShape", t, "targetCriteria 非已注册目标形状"); }
        { var t = Tc("B560_NEG_TA30DIRTY", new CardAbilitiesTruth.LogicDto { chosenAbility = 475, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, friendlyUnits = 1 } }); Rej(R, "rd.ta30WithResidualFilter.notClosed", t, "targetCriteria 非已注册目标形状"); }
        { var t = Tc("B560_NEG_HEALONLY", new CardAbilitiesTruth.LogicDto { chosenAbility = 20, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 } }); Rej(R, "singleRowHealOnly.noNewKindNotStolen", t, "整卡无 TacticUtility"); }
        { var t = Tc("B560_NEG_DMGONLY", new CardAbilitiesTruth.LogicDto { chosenAbility = 10, targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 } }); Rej(R, "singleRowDamageOnly.noNewKindNotStolen", t, "整卡无 TacticUtility"); }
        { var t = Tc("B560_NEG_ABSENT", Rd(30)); t.keyword = 5; Rej(R, "card.keyword5", t, "keyword=5"); }
        { var t = Tc("B560_NEG_TARGETED2", Rd(30)); t.targeted = 2; Rej(R, "card.targeted2", t, "targeted=2"); }
        { var t = Tc("B560_NEG_ACTIVE", Rd(30)); t.hasActiveAbility = 1; Rej(R, "card.activeAbility", t, "hasActiveAbility"); }
        { var t = Tc("B560_NEG_ALT", Rd(30)); t.hasAlternativeAbility = 1; Rej(R, "card.alternativeAbility", t, "hasActiveAbility"); }
        { var t = Tc("B560_NEG_TRAITS", Rd(30)); t.cardTraits = new[] { new CardAbilitiesTruth.CardTraitDto { name = "ephemeral", _trait = 5 } }; Rej(R, "card.cardTraitsEphemeral", t, "cardTraits 非空"); }
        { var t = Tc("B560_NEG_TWOLOGIC", Rd(30), Rd(30)); /* 两行同 ca475 ta30 皆可解 → 本帧允许（非负例）；改测两 ability */ var t2 = Tc("B560_NEG_TWOABIL", Rd(30)); t2.abilities = new[] { t2.abilities[0], new CardAbilitiesTruth.AbilityDto { trigger = 10, logic = new[] { Rd(30) } } }; Rej(R, "card.twoAbilities", t2, "整卡 abilities 不是恰 1 条"); }
        { var t = Tc("B560_NEG_TRIGGER10", Rd(30)); t.abilities[0].trigger = 10; Rej(R, "ability.trigger10", t, "ability 头"); }
        { var t = Tc("B560_NEG_TV1", Rd(30)); t.abilities[0].triggerValue = 1; Rej(R, "ability.triggerValue1", t, "ability 头"); }
        { var t = Tc("B560_NEG_PRIO1", Rd(30)); t.abilities[0].priority = 1; Rej(R, "ability.priority1", t, "ability 头"); }
        { var t = Tc("B560_NEG_ACTING", Rd(30)); t.abilities[0].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; Rej(R, "ability.actingCardCriteriaPresent", t, "acting/target/board"); }
        { var t = Tc("B560_NEG_EMPTY", new CardAbilitiesTruth.LogicDto[0]); Rej(R, "logic.empty", t, "logic 行数为空"); }
        Kit kEnd = Now();
        R.Ok(NoOwnEffect(k0, kEnd) && kEnd.UDrift == 0 && BuiltinSame(k0, kEnd) && OldSame(k0, kEnd), "NEG.allPureDecode.zeroCountersZeroDrift", KD(k0, kEnd));
        ResetAll();
    }

    // ==================================================================================================
    //  DRIFT：运行期投影不符 ⇒ 本帧独立 Drift+1（去重）零执行；还原恢复；非成员静默
    // ==================================================================================================
    static void SectionDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); Kit k0 = Now();
        var a = Get(pool, "AM47"); var g = Get(pool, "GOF53"); var s = Get(pool, "SOR61"); var wrong = Get(pool, "TL43");
        if (a == null || g == null || s == null || wrong == null) { R.Ok(false, "DRIFT.setup", "missing card"); return; }
        string pw;
        string rwA = RuleCore.TacticUtilityBulkRuntimeProbeForTest(a, CardAbilitiesTruth.Find("AM47"), out pw); Kit k1 = Now();
        R.Ok(rwA == null && pw == null && NoOwnEffect(k0, k1), "DRIFT.live.AM47.projectionClean", "rw=" + (rwA ?? "null") + " planWhy=" + (pw ?? "null") + " " + KD(k0, k1));
        string rwG = RuleCore.TacticUtilityBulkRuntimeProbeForTest(g, CardAbilitiesTruth.Find("GOF53"), out pw); Kit k2 = Now();
        R.Ok(rwG == null && pw == null && NoOwnEffect(k1, k2), "DRIFT.live.GOF53.projectionClean.handBuffAndDormantSummonMirrorsMatch", "rw=" + (rwG ?? "null") + " planWhy=" + (pw ?? "null") + " " + KD(k1, k2));
        string rwS = RuleCore.TacticUtilityBulkRuntimeProbeForTest(s, CardAbilitiesTruth.Find("SOR61"), out pw); Kit k3 = Now();
        R.Ok(rwS == null && pw == null && NoOwnEffect(k2, k3), "DRIFT.live.SOR61.projectionClean", "rw=" + (rwS ?? "null") + " planWhy=" + (pw ?? "null") + " " + KD(k2, k3));
        // 错配卡：拿 AM47 truth 喂 TL43 CardDef ⇒ 运行期投影不符
        ResetAll(); Kit d0 = Now();
        string rw1 = RuleCore.TacticUtilityBulkRuntimeProbeForTest(wrong, CardAbilitiesTruth.Find("AM47"), out pw); Kit d1 = Now();
        string rw2 = RuleCore.TacticUtilityBulkRuntimeProbeForTest(wrong, CardAbilitiesTruth.Find("AM47"), out pw); Kit d2 = Now();
        R.Ok(rw1 != null && pw == null && d1.UDrift - d0.UDrift == 1 && d1.URuns == d0.URuns && d1.USteps == d0.USteps && d1.UHits == d0.UHits && d1.UReset == d0.UReset && d1.UHand == d0.UHand && BuiltinSame(d0, d1) && OldSame(d0, d1), "DRIFT.runtime.mismatchedCardDef.ownDrift+1.zeroExecutionCounters", "card=TL43 why=" + rw1 + " " + KD(d0, d1));
        R.Ok(rw2 != null && string.Equals(rw1, rw2, StringComparison.Ordinal) && d2.UDrift == d1.UDrift && BuiltinSame(d1, d2) && OldSame(d1, d2), "DRIFT.runtime.sameCardSameCause.deduped.driftStays1", "rw2=" + rw2 + " " + KD(d1, d2));
        // 非本帧形状：TL43 自己的 truth ⇒ 不解码、不记 Drift、不给原因（静默交旧路）
        string pw3; Kit d3 = Now(); string rw3 = RuleCore.TacticUtilityBulkRuntimeProbeForTest(wrong, CardAbilitiesTruth.Find("TL43"), out pw3); Kit d4 = Now();
        R.Ok(rw3 == null && !string.IsNullOrEmpty(pw3) && NoOwnEffect(d3, d4), "DRIFT.runtime.nonMemberTruth.notDecoded.noDrift.silentFallback", "planWhy=" + pw3);
        // 漂移整卡不认领：真 AM47 CardDef + 原位把 truth.targeted 0→1（帧闸仍放行：targeted∈{0,1}；运行期 Targeted=0 不符）⇒ 门返回 false、本帧 Drift+1、零计数零执行；还原恢复认领
        ResetAll(); var realTa = CardAbilitiesTruth.Find("AM47"); int tv0 = realTa.targeted; bool ownMut = true;
        try { realTa.targeted = 1; ownMut = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(a); } finally { realTa.targeted = tv0; }
        Kit e1 = Now();
        bool ownBack = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(a); Kit e2 = Now();
        bool kernelDriftOnly = e1.URuns == k0.URuns && e1.USteps == k0.USteps && e1.UHits == k0.UHits && e1.UReset == k0.UReset && e1.UHand == k0.UHand && e1.UDeclined == k0.UDeclined
            && e1.BRuns == k0.BRuns && e1.BSteps == k0.BSteps && e1.BHits == k0.BHits && e1.BDeclined == k0.BDeclined && e1.BHeals == k0.BHeals && e1.BHealActual == k0.BHealActual && e1.BStatHits == k0.BStatHits && e1.BTraitHits == k0.BTraitHits
            && e1.BDrift - k0.BDrift == 1 && OldSame(k0, e1) && e1.DrawRows == k0.DrawRows && e1.DrawTutors == k0.DrawTutors;
        bool restoredSame = e2.UDrift == 1 && e2.BDrift == e1.BDrift && e2.URuns == e1.URuns && e2.BRuns == e1.BRuns && e2.BSteps == e1.BSteps && e2.UHits == e1.UHits && OldSame(e1, e2);
        R.Ok(ownMut == false && UDrift == 1 && kernelDriftOnly && ownBack && restoredSame, "DRIFT.gate.targetedTruthMutation.notClaimed.ownDrift+1.kernelDrift+1.zeroExecCounters.restoredClaimedNoSecondDrift", "ownMut=" + ownMut + " ownDrift=" + UDrift + " kernelDriftΔ=" + (e1.BDrift - k0.BDrift) + " ownBack=" + ownBack + " " + KD(k0, e2) + " e2same=" + restoredSame);
        ResetAll(); Kit z = Now();
        R.Ok(UDrift == 0 && OwnZero(z) && BuiltinSame(k0, z) && OldSame(k0, z), "DRIFT.reset.clearsCountersAndNoted", KD(k0, z));
        ResetAll();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { R.Ok(false, "host.pool.load", "pool empty"); R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS_LIVE", delegate { SectionPosLive(R, pool); });
            R.Section("POS_SYNTH", delegate { SectionPosSynth(R, pool); });
            R.Section("NEG", delegate { SectionNeg(R); });
            R.Section("DRIFT", delegate { SectionDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
