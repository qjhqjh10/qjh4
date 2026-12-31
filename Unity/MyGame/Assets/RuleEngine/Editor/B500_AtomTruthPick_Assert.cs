// B500_AtomTruthPick_Assert.cs — 会话496 · GOF72「Dead Choppy」truth 选靶规格投影（StructuredAbility_AtomTruthPick.cs）
//
// 口径：真卡池 CardDatabase.Load + live truth（只读）。主证据 = 既有消费者入口：
//   RuleCore.TacticPickTarget/TacticPickSide、RuleCore.TryGetAtomTacticTruthPick、RuleCore.CanPlayTactic、RuleCore.PlayTargetPool、
//   RuleCore.PlayCard(ctx,0,handIdx,slot,chosen)（真手牌→PlayTactic→原子 v6）。⛔ 不跑 UI/表现层（CardInteraction/BattleDriver 的 Unity-only 断言由主对话 Player/编辑器验证）。
//   · SPEC：GOF72 旧正文 PickTarget=null/PickSide=""；有效规格 = own/troop/Count=1（非 random/auto），缓存稳定且零计数；
//           全池扫描：只有 GOF72 从旧 null 变为非 null；旧正文 PickTarget 非空的卡全部原引用返回；旧 PickSide 逐字不变；TAU73/DA50/SAU44 仍 null/""；
//           v6/v7 其余 11 张逐张与旧值一致且 TryGet 均 false。
//   · POOL：PlayTargetPool(ctx,0,GOF72) = 己方存活非残骸部队全体（Vehicle/Infantry/Beast 都进）− 不含己方督军/敌方任何单位/己方残骸；数量随棋盘变化。
//   · CANPLAY：CanPlayTactic 无目标/督军格/己方空位（敌方同号有人）→ ErrNoTargetAvailable；己方 Vehicle/非 Vehicle/Beast 格 → OK；
//           chosen 合法（slot=-1）→ OK 且 chosen 优先于非法 slot；chosen=敌方/己方督军/己方残骸 → 拒；纯谓词零状态零计数。
//   · PLAY：PlayCard 无目标/督军格/己方空位 → 拒且能量/手牌/墓地/计数/单位指纹零变化；
//           slot=己方 Vehicle → 只 bloodthirst(220)=1 永久、Atk/Rng/Armor/Health 不变、他者全不动、exec1 steps2 buffed1 declined0；
//           slot=己方非 Vehicle 部队 → 只近战+2、无 bloodthirst、他者全不动；显式 chosen 优先于 slot；chosen=敌方 → 拒零变化。
//   · REG：旧 lane 代表经 PlayCard 仍按旧口径工作（AM45 v6 own/troop；TAU43 v7 own/unit；DA50 v7 targeted=0 自动全体）。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / Player 由主对话权威复跑。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B500_AtomTruthPick_Assert
{
    const string Tag = "B500ATOMTP";
    const int SeedBase = 500000;
    const int KwInfantry = 5;
    const int KwVehicle = 10;
    const int KwBeast = 35;
    const string E01 = "e01e8e933ad574b44bce5473ae486667";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }
    static bool ZeroCounts() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0; }

    // v6/v7 其余 11 张（ordinal 排序 = AM45, AM50, DA50, GOF101, SAU44, SOR40, TAU43, TAU73, TAU74, UM33, e01…）
    static readonly string[] PeerIds = { "AM45", "AM50", "DA50", "GOF101", "SAU44", "SOR40", "TAU43", "TAU73", "TAU74", "UM33", E01 };
    static readonly string[] PeerSide = { "own", "own", "", "own", "", "own", "own", "", "own", "own", "own" };
    static readonly string[] PeerKind = { "troop", "troop", null, "unit", null, "troop", "unit", null, "unit", "troop", "unit" };

    // ==================================================================================================
    //  夹具（同 B497 口径：真卡池 + synth 兵关键词显式 AttachKeywordId）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B500_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        string sub = keywordId == KwInfantry ? "Infantry" : keywordId == KwVehicle ? "Vehicle" : keywordId == KwBeast ? "Beast" : "Other";
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: sub);
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B500_HERO0") }, new List<CardDef> { Hero("B500_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    /// <summary>标准对局棋盘：己方 0=Vehicle·1=Infantry·2空·3=残骸(Infantry)·4=督军·5=Beast·6=Infantry2·7/8空；敌方 0=Infantry·1=Beast·2=Vehicle·3=残骸·4=督军。</summary>
    sealed class Arena
    {
        public BattleContext Ctx;
        public UnitState Veh, Inf, Rem, InfB, Beast, Hero0;
        public UnitState EInf, EBeast, EVeh, ERem, Hero1;
    }

    static Arena BuildArena(List<CardDef> pool, int seed)
    {
        var a = new Arena();
        a.Ctx = Ctx(pool, seed);
        a.Veh = PlaceReady(a.Ctx, 0, 0, FakeUnit("B500_OWN_VEH", 3, 6, 1, KwVehicle));
        a.Inf = PlaceReady(a.Ctx, 0, 1, FakeUnit("B500_OWN_INF", 2, 4, 1, KwInfantry));
        a.Rem = PlaceReady(a.Ctx, 0, 3, FakeUnit("B500_OWN_REMNANT", 2, 2, 0, KwInfantry));
        a.Beast = PlaceReady(a.Ctx, 0, 5, FakeUnit("B500_OWN_BEAST", 1, 3, 0, KwBeast));
        a.InfB = PlaceReady(a.Ctx, 0, 6, FakeUnit("B500_OWN_INF2", 1, 4, 0, KwInfantry));
        a.EInf = PlaceReady(a.Ctx, 1, 0, FakeUnit("B500_FOE_INF", 2, 4, 1, KwInfantry));
        a.EBeast = PlaceReady(a.Ctx, 1, 1, FakeUnit("B500_FOE_BEAST", 2, 3, 0, KwBeast));
        a.EVeh = PlaceReady(a.Ctx, 1, 2, FakeUnit("B500_FOE_VEH", 3, 5, 1, KwVehicle));
        a.ERem = PlaceReady(a.Ctx, 1, 3, FakeUnit("B500_FOE_REMNANT", 2, 2, 0, KwInfantry));
        a.Hero0 = a.Ctx.Players[0].Warlord;
        a.Hero1 = a.Ctx.Players[1].Warlord;
        if (a.Rem != null) a.Rem.IsRemnant = true;
        if (a.ERem != null) a.ERem.IsRemnant = true;
        return a;
    }

    static bool ArenaReady(Arena a)
    {
        return a != null && a.Ctx != null && a.Veh != null && a.Inf != null && a.Rem != null && a.Beast != null && a.InfB != null
            && a.EInf != null && a.EBeast != null && a.EVeh != null && a.ERem != null && a.Hero0 != null && a.Hero1 != null
            && a.Rem.IsRemnant && a.Rem.IsAlive && a.ERem.IsRemnant && a.ERem.IsAlive && a.Veh.IsAlive && a.Inf.IsAlive && a.Beast.IsAlive && a.InfB.IsAlive;
    }

    static int Arm(BattleContext ctx, CardDef card) { ctx.Players[0].Hand.Add(ctx.NewInstance(card)); return ctx.Players[0].Hand.Count - 1; }

    static string Stat(UnitState u) { return u == null ? "null" : u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth; }

    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        var list = u.TraitEffects;
        if (list != null) for (int i = 0; i < list.Count; i++) { var r = list[i]; if (r == null) continue; sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append('@').Append(r.TimingBits).Append(r.Extrinsic ? "X" : "").Append(r.StructuredW2 ? "W" : "").Append(';'); }
        return "recs[" + sb + "] temp=" + (u.TempBuffs == null ? -1 : u.TempBuffs.Count);
    }

    static string Full(UnitState u) { return u == null ? "null" : Stat(u) + " | " + TraitDump(u); }
    static bool NoTemp(UnitState u) { return u != null && u.TempBuffs != null && u.TempBuffs.Count == 0; }

    static int RecCount(UnitState u, string key)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == 0 && !r.Extrinsic && r.StructuredW2) n++; }
        return n;
    }

    /// <summary>全棋盘单位完整指纹（用于「不该被碰」的对照）。</summary>
    static string BoardPrint(Arena a)
    {
        return Full(a.Veh) + " || " + Full(a.Inf) + " || " + Full(a.Rem) + " || " + Full(a.Beast) + " || " + Full(a.InfB) + " || " + Full(a.Hero0)
            + " || " + Full(a.EInf) + " || " + Full(a.EBeast) + " || " + Full(a.EVeh) + " || " + Full(a.ERem) + " || " + Full(a.Hero1);
    }

    static string OthersPrint(Arena a, bool excludeVeh, bool excludeInf)
    {
        var parts = new List<string>();
        if (!excludeVeh) parts.Add(Full(a.Veh));
        if (!excludeInf) parts.Add(Full(a.Inf));
        parts.Add(Full(a.Rem)); parts.Add(Full(a.Beast)); parts.Add(Full(a.InfB)); parts.Add(Full(a.Hero0));
        parts.Add(Full(a.EInf)); parts.Add(Full(a.EBeast)); parts.Add(Full(a.EVeh)); parts.Add(Full(a.ERem)); parts.Add(Full(a.Hero1));
        return string.Join(" || ", parts.ToArray());
    }

    // ==================================================================================================
    //  SPEC
    // ==================================================================================================
    static void SectionSpec(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        RuleCore.ResetAtomTruthPickCacheForTest();
        var gof = Get(pool, "GOF72");
        List<EffectOp> ops = gof != null ? EffectText.Parse(gof.Desc, out _, out _, card: gof) : null;
        var oldT = EffectText.PickTarget(ops);
        string oldS = EffectText.PickSide(ops);
        R.Ok(gof != null && ops != null && oldT == null && oldS == "", "spec.GOF72.oldTextHasNoPickSpec", "oldT=" + (oldT == null ? "null" : oldT.Side + "/" + oldT.Kind) + " oldS=" + (oldS ?? "null"));

        EffectTargetSpec proj;
        bool got = RuleCore.TryGetAtomTacticTruthPick(gof, out proj);
        R.Ok(got && proj != null, "spec.GOF72.TryGetAtomTacticTruthPick.true", "got=" + got + " spec=" + (proj == null ? "null" : proj.Raw));
        R.Ok(proj != null && proj.Side == "own" && proj.Kind == "troop" && proj.Count == 1 && !proj.Random && !proj.Auto && !string.IsNullOrEmpty(proj.Raw),
            "spec.GOF72.fields.own/troop/count1/notRandom/notAuto", proj == null ? "null" : proj.Side + "/" + proj.Kind + "/" + proj.Count + " raw=" + proj.Raw);
        var effT = RuleCore.TacticPickTarget(gof, ops);
        string effS = RuleCore.TacticPickSide(gof, ops);
        R.Ok(ReferenceEquals(effT, proj) && effS == "own", "spec.GOF72.TacticPickTarget/Side.useProjection", "effSide=" + (effS ?? "null") + " sameRef=" + ReferenceEquals(effT, proj));
        var effT2 = RuleCore.TacticPickTarget(gof, ops);
        R.Ok(ReferenceEquals(effT, effT2) && effS == "own" && ZeroCounts(), "spec.GOF72.projectionCachedStable.zeroAtomCounters", "sameRef=" + ReferenceEquals(effT, effT2) + " " + Counters());

        // 全池扫描（非单位卡，按表现层/SimpleAI 同一入参 Parse(desc, card)）：只有 GOF72 从 null 变非空；旧规格逐字原样。
        var projT = new List<string>(); var projS = new List<string>();
        int oldMismatch = 0, oldNonNull = 0, oldNull = 0, tacticScanned = 0; string firstMismatch = "";
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null || c.IsUnit) continue;
            tacticScanned++;
            List<EffectOp> cps;
            try { cps = EffectText.Parse(c.Desc, out _, out _, card: c); } catch { oldMismatch++; if (firstMismatch.Length == 0) firstMismatch = c.Id + ":parseThrow"; continue; }
            var ot = EffectText.PickTarget(cps); string os = EffectText.PickSide(cps);
            var nt = RuleCore.TacticPickTarget(c, cps); string ns = RuleCore.TacticPickSide(c, cps);
            if (ot != null)
            {
                oldNonNull++;
                if (!ReferenceEquals(nt, ot) || !ReferenceEquals(ot, EffectText.PickTarget(cps)) || ns != os || ns != ot.Side) { oldMismatch++; if (firstMismatch.Length == 0) firstMismatch = c.Id + ":oldChanged"; }
            }
            else
            {
                oldNull++;
                if (nt != null) projT.Add(c.Id);
                if (!string.IsNullOrEmpty(ns)) projS.Add(c.Id);
            }
        }
        R.Ok(projT.Count == 1 && projT[0] == "GOF72" && projS.Count == 1 && projS[0] == "GOF72", "spec.sweep.onlyGof72GetsProjection", "projectedTarget=[" + string.Join(",", projT.ToArray()) + "] projectedSide=[" + string.Join(",", projS.ToArray()) + "] scanned=" + tacticScanned + " oldNonNull=" + oldNonNull + " oldNull=" + oldNull);
        R.Ok(oldMismatch == 0 && oldNonNull >= 8, "spec.sweep.oldSpecsUntouched", "oldMismatch=" + oldMismatch + " " + firstMismatch + " oldNonNull=" + oldNonNull + " oldNull=" + oldNull);

        // v6/v7 其余 11 张：旧文字规格逐字原值（同引用），TryGet 均 false。
        for (int i = 0; i < PeerIds.Length; i++)
        {
            string id = PeerIds[i]; var c = Get(pool, id);
            var pops = c != null ? EffectText.Parse(c.Desc, out _, out _, card: c) : null;
            var oT = EffectText.PickTarget(pops); string oS = EffectText.PickSide(pops);
            var nT = RuleCore.TacticPickTarget(c, pops); string nS = RuleCore.TacticPickSide(c, pops);
            EffectTargetSpec ps; bool pg = RuleCore.TryGetAtomTacticTruthPick(c, out ps);
            bool sameT = oT == null ? nT == null : ReferenceEquals(nT, oT);
            bool expOk = oS == PeerSide[i] && (oT == null ? PeerKind[i] == null : oT.Kind == PeerKind[i]) && (PeerKind[i] != null || oT == null);
            bool ok = c != null && !pg && ps == null && sameT && nS == oS && expOk;
            R.Ok(ok, "spec.peer." + (id.Length > 8 ? "e01" : id), "old=" + (oT == null ? "null" : oT.Side + "/" + oT.Kind) + " new=" + (nT == null ? "null" : nT.Side + "/" + nT.Kind) + " oldSide=" + (oS ?? "null") + " newSide=" + (nS ?? "null") + " projected=" + pg + " expected=" + PeerSide[i] + "/" + (PeerKind[i] ?? "null"));
        }
        RuleCore.ResetAtomTruthPickCacheForTest();
        ResetMine();
    }

    // ==================================================================================================
    //  POOL
    // ==================================================================================================
    static bool Has(List<UnitState> pool, UnitState u) { return u != null && pool.Contains(u); }

    static void SectionPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var gof = Get(pool, "GOF72");
        var a = BuildArena(pool, SeedBase + 10);
        R.Ok(gof != null && ArenaReady(a), "pool.setup", a == null || a.Ctx == null ? "null" : "remnant=" + Full(a.Rem));
        if (gof == null || !ArenaReady(a)) return;
        var p = RuleCore.PlayTargetPool(a.Ctx, 0, gof);
        R.Ok(p != null && p.Count == 4 && Has(p, a.Veh) && Has(p, a.Inf) && Has(p, a.Beast) && Has(p, a.InfB), "pool.GOF72.ownLivingNonRemnantTroopsAllIncludingVehicle", "count=" + (p == null ? -1 : p.Count) + " [" + (p == null ? "" : string.Join(",", p.ConvertAll(x => x.Name).ToArray())) + "]");
        R.Ok(p != null && !Has(p, a.Hero0), "pool.GOF72.excludesOwnWarlord", "hero0=" + a.Hero0.Name + " inPool=" + Has(p, a.Hero0));
        R.Ok(p != null && !Has(p, a.EInf) && !Has(p, a.EBeast) && !Has(p, a.EVeh) && !Has(p, a.ERem) && !Has(p, a.Hero1), "pool.GOF72.excludesEveryEnemyUnit", "enemyInPool=" + (Has(p, a.EInf) || Has(p, a.EBeast) || Has(p, a.EVeh) || Has(p, a.ERem) || Has(p, a.Hero1)));
        R.Ok(p != null && a.Rem.IsRemnant && a.Rem.IsAlive && !Has(p, a.Rem) && p.Count == 4, "pool.GOF72.excludesOwnLivingRemnant", "remnant alive=" + a.Rem.IsAlive + " inPool=" + Has(p, a.Rem) + " count=" + (p == null ? -1 : p.Count));
        R.Ok(ZeroCounts(), "pool.GOF72.queryPurePredicate.zeroCounters", Counters());

        // 数量随棋盘变化：只剩一个己方 Vehicle（+督军）→ 池恰 1；全空 → 0。
        var a2 = BuildArena(pool, SeedBase + 11);
        if (ArenaReady(a2))
        {
            foreach (int s in new[] { 1, 3, 5, 6 }) a2.Ctx.Players[0].Board[s] = null;
            var p2 = RuleCore.PlayTargetPool(a2.Ctx, 0, gof);
            var a3 = BuildArena(pool, SeedBase + 12);
            if (ArenaReady(a3)) for (int s = 0; s < BoardSpec.Size; s++) if (s != BoardSpec.WarlordSlot) a3.Ctx.Players[0].Board[s] = null;
            var p3 = a3 != null ? RuleCore.PlayTargetPool(a3.Ctx, 0, gof) : null;
            R.Ok(p2 != null && p2.Count == 1 && Has(p2, a2.Veh) && p3 != null && p3.Count == 0, "pool.GOF72.countFollowsBoard.4vs1vs0", "p=" + (p == null ? -1 : p.Count) + " p2=" + (p2 == null ? -1 : p2.Count) + " p3=" + (p3 == null ? -1 : p3.Count));
        }
        else R.Ok(false, "pool.dynamic.setup", "second arena not ready");
        ResetMine();
    }

    // ==================================================================================================
    //  CANPLAY（纯谓词）
    // ==================================================================================================
    static void SectionCanPlay(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var gof = Get(pool, "GOF72");
        var a = BuildArena(pool, SeedBase + 20);
        R.Ok(gof != null && ArenaReady(a), "canplay.setup", "gof=" + (gof != null));
        if (gof == null || !ArenaReady(a)) return;
        var ctx = a.Ctx; int idx = Arm(ctx, gof);
        int e0 = ctx.Players[0].Energy, h0 = ctx.Players[0].Hand.Count, d0 = ctx.Players[0].Discard.Count, ri0 = ctx.RandomNumbersIndex; string print0 = BoardPrint(a);
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, -1) == RuleCodes.ErrNoTargetAvailable, "canplay.noTarget.slotMinus1.chosenNull.rejected", "code=" + RuleCore.CanPlayTactic(ctx, 0, idx, -1));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, 4) == RuleCodes.ErrNoTargetAvailable, "canplay.ownWarlordSlot4.chosenNull.rejected", "code=" + RuleCore.CanPlayTactic(ctx, 0, idx, 4));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, 0) == RuleCodes.OK, "canplay.ownVehicleSlot0.ok", "code=" + RuleCore.CanPlayTactic(ctx, 0, idx, 0));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, 1) == RuleCodes.OK, "canplay.ownNonVehicleInfantrySlot1.ok", "code=" + RuleCore.CanPlayTactic(ctx, 0, idx, 1));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, 5) == RuleCodes.OK, "canplay.ownNonVehicleBeastSlot5.ok", "code=" + RuleCore.CanPlayTactic(ctx, 0, idx, 5));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, 2) == RuleCodes.ErrNoTargetAvailable, "canplay.ownEmptySlot2EvenEnemyThere.rejected", "own2=" + (ctx.Players[0].Board[2] == null ? "null" : "unit") + " enemy2=" + a.EVeh.Name + " code=" + RuleCore.CanPlayTactic(ctx, 0, idx, 2));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, -1, a.Veh) == RuleCodes.OK, "canplay.explicitOwnVehicleChosen.slotMinus1.ok", "code=" + RuleCore.CanPlayTactic(ctx, 0, idx, -1, a.Veh));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, 1, a.EVeh) == RuleCodes.ErrNoTargetAvailable, "canplay.explicitEnemyChosen.rejected", "chosen=" + a.EVeh.Name + " code=" + RuleCore.CanPlayTactic(ctx, 0, idx, 1, a.EVeh));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, -1, a.Hero0) == RuleCodes.ErrNoTargetAvailable, "canplay.explicitOwnWarlordChosen.rejected", "chosen=" + a.Hero0.Name + " code=" + RuleCore.CanPlayTactic(ctx, 0, idx, -1, a.Hero0));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, -1, a.Rem) == RuleCodes.ErrNoTargetAvailable, "canplay.explicitOwnRemnantChosen.rejected", "chosen=" + a.Rem.Name + " code=" + RuleCore.CanPlayTactic(ctx, 0, idx, -1, a.Rem));
        R.Ok(RuleCore.CanPlayTactic(ctx, 0, idx, 4, a.Veh) == RuleCodes.OK, "canplay.explicitLegalChosenOutranksBadSlot.ok", "slot4(chosen=veh) code=" + RuleCore.CanPlayTactic(ctx, 0, idx, 4, a.Veh));
        R.Ok(ctx.Players[0].Energy == e0 && ctx.Players[0].Hand.Count == h0 && ctx.Players[0].Discard.Count == d0 && ctx.RandomNumbersIndex == ri0 && BoardPrint(a) == print0 && ZeroCounts(), "canplay.purePredicate.zeroStateZeroCounters", Counters() + " energy=" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count);
        ResetMine();
    }

    // ==================================================================================================
    //  PLAY（真手牌 → PlayCard → PlayTactic → 原子 v6）
    // ==================================================================================================
    static void SectionPlay(OwnerAssertReporter R, List<CardDef> pool)
    {
        var gof = Get(pool, "GOF72");

        // ---- 负例 1：无目标 slot=-1 chosen=null ----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 30); if (gof == null || !ArenaReady(a)) { R.Ok(false, "play.noTarget.setup", "not ready"); return; }
            int idx = Arm(a.Ctx, gof); var inst = a.Ctx.Players[0].Hand[idx];
            int e0 = a.Ctx.Players[0].Energy, h0 = a.Ctx.Players[0].Hand.Count, d0 = a.Ctx.Players[0].Discard.Count, ri0 = a.Ctx.RandomNumbersIndex; string bp = BoardPrint(a);
            int code = RuleCore.PlayCard(a.Ctx, 0, idx, -1);
            R.Ok(code == RuleCodes.ErrNoTargetAvailable, "play.noTarget.rejected", "code=" + code + " " + Counters());
            R.Ok(a.Ctx.Players[0].Energy == e0 && a.Ctx.Players[0].Hand.Count == h0 && ReferenceEquals(a.Ctx.Players[0].Hand[idx], inst) && a.Ctx.Players[0].Discard.Count == d0 && a.Ctx.RandomNumbersIndex == ri0 && BoardPrint(a) == bp && ZeroCounts(),
                "play.noTarget.zeroChange.energy/hand/discard/board/counters", "energy=" + a.Ctx.Players[0].Energy + " hand=" + a.Ctx.Players[0].Hand.Count + " discard=" + a.Ctx.Players[0].Discard.Count + " " + Counters());
        }
        // ---- 负例 2：督军格 slot=4 ----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 31); if (!ArenaReady(a)) { R.Ok(false, "play.warlordSlot.setup", "not ready"); return; }
            int idx = Arm(a.Ctx, gof); int e0 = a.Ctx.Players[0].Energy, h0 = a.Ctx.Players[0].Hand.Count, d0 = a.Ctx.Players[0].Discard.Count, ri0 = a.Ctx.RandomNumbersIndex; string bp = BoardPrint(a);
            int code = RuleCore.PlayCard(a.Ctx, 0, idx, 4);
            R.Ok(code == RuleCodes.ErrNoTargetAvailable && a.Ctx.Players[0].Energy == e0 && a.Ctx.Players[0].Hand.Count == h0 && a.Ctx.Players[0].Discard.Count == d0 && a.Ctx.RandomNumbersIndex == ri0 && BoardPrint(a) == bp && ZeroCounts(),
                "play.warlordSlot4.rejectedZeroChange", "code=" + code + " energy=" + a.Ctx.Players[0].Energy + " " + Counters());
        }
        // ---- 负例 3：己方空位（敌方同号有单位）----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 32); if (!ArenaReady(a)) { R.Ok(false, "play.ownEmptySlot.setup", "not ready"); return; }
            int idx = Arm(a.Ctx, gof); int e0 = a.Ctx.Players[0].Energy, h0 = a.Ctx.Players[0].Hand.Count, d0 = a.Ctx.Players[0].Discard.Count, ri0 = a.Ctx.RandomNumbersIndex; string bp = BoardPrint(a);
            int code = RuleCore.PlayCard(a.Ctx, 0, idx, 2);
            R.Ok(code == RuleCodes.ErrNoTargetAvailable && a.Ctx.Players[0].Energy == e0 && a.Ctx.Players[0].Hand.Count == h0 && a.Ctx.Players[0].Discard.Count == d0 && a.Ctx.RandomNumbersIndex == ri0 && BoardPrint(a) == bp && ZeroCounts(),
                "play.ownEmptySlot2EvenEnemyThere.rejectedZeroChange", "code=" + code + " energy=" + a.Ctx.Players[0].Energy + " " + Counters());
        }

        // ---- 正例 A：slot=己方 Vehicle(0) → 只 bloodthirst(220) 永久 ----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 33); if (!ArenaReady(a)) { R.Ok(false, "play.veh.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, gof);
            int atk0 = a.Veh.Attack, rng0 = a.Veh.RangedAttack, arm0 = a.Veh.Armor, hp0 = a.Veh.Health, mhp0 = a.Veh.MaxHealth;
            string others0 = OthersPrint(a, true, false); int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex;
            int code = RuleCore.PlayCard(ctx, 0, idx, 0);
            R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && ctx.RandomNumbersIndex == ri0,
                "play.vehSlot0.ok.paid3.leftHandToDiscard.noRng", "code=" + code + " energy=" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count + " rng=" + ctx.RandomNumbersIndex + "/" + ri0);
            R.Ok(a.Veh.Attack == atk0 && a.Veh.RangedAttack == rng0 && a.Veh.Armor == arm0 && a.Veh.Health == hp0 && a.Veh.MaxHealth == mhp0 && a.Veh.IsAlive,
                "play.vehChosen.statsUntouched.noMelee", Stat(a.Veh));
            R.Ok(a.Veh.Has("bloodthirst") && a.Veh.KwValue("bloodthirst") == 1 && RecCount(a.Veh, "bloodthirst") == 1 && NoTemp(a.Veh),
                "play.vehChosen.bloodthirst220.recordValue1.permanent", Stat(a.Veh) + " | " + TraitDump(a.Veh));
            R.Ok(OthersPrint(a, true, false) == others0, "play.vehChosen.onlyChosenAffected.infantryBeastRemnantHeroesEnemiesUntouched", "before=" + others0 + " || after=" + OthersPrint(a, true, false));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "play.vehChosen.counters.exec1Steps2Buffed1Declined0", Counters());
        }
        // ---- 正例 B：slot=己方非 Vehicle 部队 Infantry(1) → 只近战+2、无 bloodthirst ----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 34); if (!ArenaReady(a)) { R.Ok(false, "play.inf.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, gof);
            int atk0 = a.Inf.Attack, rng0 = a.Inf.RangedAttack, arm0 = a.Inf.Armor, hp0 = a.Inf.Health, mhp0 = a.Inf.MaxHealth;
            string others0 = OthersPrint(a, false, true); int e0 = ctx.Players[0].Energy, ri0 = ctx.RandomNumbersIndex;
            int code = RuleCore.PlayCard(ctx, 0, idx, 1);
            R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && ctx.RandomNumbersIndex == ri0,
                "play.infSlot1.ok.paid3.leftHandToDiscard.noRng", "code=" + code + " energy=" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count + " rng=" + ctx.RandomNumbersIndex + "/" + ri0);
            R.Ok(a.Inf.Attack == atk0 + 2 && a.Inf.RangedAttack == rng0 && a.Inf.Armor == arm0 && a.Inf.Health == hp0 && a.Inf.MaxHealth == mhp0 && !a.Inf.Has("bloodthirst") && a.Inf.KwValue("bloodthirst") == 0 && RecCount(a.Inf, "bloodthirst") == 0 && NoTemp(a.Inf),
                "play.infChosen.onlyMeleePlus2.noBloodThirst", Stat(a.Inf) + " | " + TraitDump(a.Inf));
            R.Ok(OthersPrint(a, false, true) == others0, "play.infChosen.onlyChosenAffected.vehicleBeastRemnantHeroesEnemiesUntouched", "before=" + others0 + " || after=" + OthersPrint(a, false, true));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "play.infChosen.counters.exec1Steps2Buffed1Declined0", Counters());
        }
        // ---- 正例 C：显式 chosen 优先于 slot（slot 指步兵，chosen=Vehicle → 加给 Vehicle；步兵不动）----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 35); if (!ArenaReady(a)) { R.Ok(false, "play.chosenPriority.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, gof);
            int vAtk0 = a.Veh.Attack, vRng0 = a.Veh.RangedAttack; string inf0 = Full(a.Inf);
            int code = RuleCore.PlayCard(ctx, 0, idx, 1, a.Veh);
            R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == 17 && a.Veh.Attack == vAtk0 && a.Veh.RangedAttack == vRng0 && a.Veh.Has("bloodthirst") && a.Veh.KwValue("bloodthirst") == 1 && RecCount(a.Veh, "bloodthirst") == 1,
                "play.chosenOutranksSlot.chosenVehicleGotBloodThirst", "code=" + code + " veh=" + Full(a.Veh));
            R.Ok(Full(a.Inf) == inf0 && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0, "play.chosenOutranksSlot.slotInfantryUntouched.counters", "inf=" + Full(a.Inf) + " " + Counters());
        }
        // ---- 正例 D：显式 chosen + slot=-1（不带格号）→ 仍按对象结算 ----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 36); if (!ArenaReady(a)) { R.Ok(false, "play.chosenNoSlot.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, gof);
            int iAtk0 = a.Inf.Attack, iRng0 = a.Inf.RangedAttack; string veh0 = Full(a.Veh);
            int code = RuleCore.PlayCard(ctx, 0, idx, -1, a.Inf);
            R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == 17 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && a.Inf.Attack == iAtk0 + 2 && a.Inf.RangedAttack == iRng0 && !a.Inf.Has("bloodthirst") && Full(a.Veh) == veh0 && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0,
                "play.chosenExplicitWithSlotMinus1.worksAsObjectTarget", "code=" + code + " inf=" + Full(a.Inf) + " " + Counters());
        }
        // ---- 负例 4：显式 chosen=敌方单位 → 拒、零变化 ----
        ResetMine();
        {
            var a = BuildArena(pool, SeedBase + 37); if (!ArenaReady(a)) { R.Ok(false, "play.enemyChosen.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, gof); int e0 = ctx.Players[0].Energy, h0 = ctx.Players[0].Hand.Count, d0 = ctx.Players[0].Discard.Count, ri0 = ctx.RandomNumbersIndex; string bp = BoardPrint(a);
            int code = RuleCore.PlayCard(ctx, 0, idx, 2, a.EVeh);
            R.Ok(code == RuleCodes.ErrNoTargetAvailable && ctx.Players[0].Energy == e0 && ctx.Players[0].Hand.Count == h0 && ctx.Players[0].Discard.Count == d0 && ctx.RandomNumbersIndex == ri0 && BoardPrint(a) == bp && ZeroCounts(),
                "play.enemyChosen.rejectedZeroChange", "code=" + code + " energy=" + ctx.Players[0].Energy + " " + Counters());
        }
        ResetMine();
    }

    // ==================================================================================================
    //  REG（旧 lane 代表经同一 PlayCard 仍按旧口径）
    // ==================================================================================================
    static void SectionReg(OwnerAssertReporter R, List<CardDef> pool)
    {
        // AM45（v6 · own/troop）：近战+2 远程+2 + Concussive(930)，exec1 steps2 buffed2
        ResetMine();
        {
            var am45 = Get(pool, "AM45"); var a = BuildArena(pool, SeedBase + 40);
            if (am45 == null || !ArenaReady(a)) { R.Ok(false, "reg.AM45.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, am45);
            int atk0 = a.Inf.Attack, rng0 = a.Inf.RangedAttack, hp0 = a.Inf.Health, ri0 = ctx.RandomNumbersIndex;
            int code = RuleCore.PlayCard(ctx, 0, idx, 1);
            R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == 18 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && a.Inf.Attack == atk0 + 2 && a.Inf.RangedAttack == rng0 + 2 && a.Inf.Health == hp0 && a.Inf.Has("concussive") && RecCount(a.Inf, "concussive") == 1,
                "reg.AM45.oldOwnTroopSpec.stats+2/+2.concussive930", "code=" + code + " " + Full(a.Inf));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "reg.AM45.counters", Counters());
        }
        // TAU43（v7 timed · own/unit）：Armour+3 untilPlayerTurnStart + vanguard，exec1 steps2 buffed2
        ResetMine();
        {
            var tau43 = Get(pool, "TAU43"); var a = BuildArena(pool, SeedBase + 41);
            if (tau43 == null || !ArenaReady(a)) { R.Ok(false, "reg.TAU43.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, tau43);
            int atk0 = a.Inf.Attack, arm0 = a.Inf.Armor, ri0 = ctx.RandomNumbersIndex;
            int code = RuleCore.PlayCard(ctx, 0, idx, 1);
            R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == 18 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && a.Inf.Attack == atk0 && a.Inf.Armor == arm0 + 3 && a.Inf.Has("vanguard") && a.Inf.KwValue("vanguard") == 1,
                "reg.TAU43.oldOwnUnitSpec.armour+3.vanguard", "code=" + code + " " + Full(a.Inf));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "reg.TAU43.counters", Counters());
        }
        // DA50（v7 timed · targeted=0 · 旧 PickTarget=null）：自动全体照旧（不进选靶态、slot=-1 自然打出）
        ResetMine();
        {
            var da50 = Get(pool, "DA50"); var a = BuildArena(pool, SeedBase + 42);
            if (da50 == null || !ArenaReady(a)) { R.Ok(false, "reg.DA50.setup", "not ready"); return; }
            var ctx = a.Ctx; int idx = Arm(ctx, da50);
            var ops = RuleCore.TacticOpsOf(da50, ctx); bool stillNoSpec = EffectText.PickTarget(ops) == null && RuleCore.TacticPickTarget(da50, ops) == null && RuleCore.TacticPickSide(da50, ops) == "" && EffectText.PickSide(ops) == "";
            int code = RuleCore.PlayCard(ctx, 0, idx, -1);
            R.Ok(stillNoSpec && code == RuleCodes.OK && ctx.Players[0].Energy == 17 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && Exec == 1 && Steps == 2 && Buffed > 0 && Declined == 0 && Drift == 0,
                "reg.DA50.targeted0.autoAllUnchanged", "stillNoSpec=" + stillNoSpec + " code=" + code + " energy=" + ctx.Players[0].Energy + " " + Counters());
        }
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("SPEC", delegate { SectionSpec(R, pool); });
            R.Section("POOL", delegate { SectionPool(R, pool); });
            R.Section("CANPLAY", delegate { SectionCanPlay(R, pool); });
            R.Section("PLAY", delegate { SectionPlay(R, pool); });
            R.Section("REG", delegate { SectionReg(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); RuleCore.ResetAtomTruthPickCacheForTest(); }
        R.Finish();
    }
}
