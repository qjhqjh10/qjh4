// B552_AtomReanimateUnit_Assert.cs — 会话512 续作 · 线 reanimate · 部队上下文（Rally trigger0 / Artifice560 ca320 调度词 / trigger410）ca430 原子入口
//
// 被测 = StructuredAbility_AtomComposer_LineA_Reanimate_Units.cs（计划/运行期投影/执行/计数/ForTest 谓词）＋最小接线：
//        StructuredAbility_AtomEngine.cs StructuredAtomHandlesKeyword 顶部、StructuredAbilityPilot.cs ExecuteStructuredPilotKeyword/Trigger 顶部、
//        EffectResolver.cs FireTriggerByNumberWithSink pilotOwned OR 链尾。
// 原版依据（Ghidra/clean）：AbilityLogic__PlayAbility.c:1738-1765 ca430 逐 possibleTargets AddTransformFromRemnant（target 来自 GetTargets：ta30 取 chosen / ta10 过滤+maxTargets 随机裁剪 GetRandomInt）；
//   trigger0 = ThisCardPlayed（部队 Rally 词条由 FireTriggerOnBoard("rally", chosen) 进入）；trigger410 = FollowUpResolution（ca320 followAfterResolution 结算尾由 FollowUpResolutionPlayed 再 OnTrigger(410)）；
//   SAU11 truth ab0 trigger560 Artifice ca320 为调度行（无直接效果），ab1 trigger410 ca430 ta10 onlyRemnants maxTargets=1；SAU19 truth ab0 trigger46 Talent ca100（旧 TalentGrant），ab1 trigger0 Rally ca430 ta30 chosen。
// 仅 L1 实现级自测；不是原版动态对拍/验收。
using System;
using System.Collections.Generic;
using RuleEngine;

public static class B552_AtomReanimateUnit_Assert
{
    const string Tag = "B552REANIMUNIT";
    const int SeedBase = 552000;
    const string IdSau10 = "SAU10", IdSau8 = "SAU8", IdSau9 = "SAU9", IdSau11 = "SAU11", IdSau19 = "SAU19", IdSau20 = "SAU20", IdSau40 = "SAU40", IdSau41 = "SAU41", IdSau49 = "SAU49";
    static List<CardDef> _pool;

    sealed class Kit
    {
        public int OE, ODecl, ODrift;
        public int Runs, Steps, Hits, Declined, Drift, Heals, StatHits, TraitHits;
        public int RRows, RTargets, RReanim, RSkipNull, RSkipNotRem, RSkipOff;
        public int UnitKw, UnitTrg, UnitSched, UnitDrift;
    }
    static Kit Now()
    {
        return new Kit
        {
            OE = RuleCore.StructuredAtomExecutionsForTest, ODecl = RuleCore.StructuredAtomDeclinedForTest, ODrift = RuleCore.StructuredAtomDriftRejectsForTest,
            Runs = RuleCore.StructuredAtomRowComposerRunsForTest, Steps = RuleCore.StructuredAtomRowComposerStepsForTest, Hits = RuleCore.StructuredAtomRowComposerHitsForTest, Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, Drift = RuleCore.StructuredAtomRowComposerDriftForTest,
            Heals = RuleCore.StructuredAtomRowComposerHealsForTest, StatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, TraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            RRows = RuleCore.StructuredAtomReanimateRowsForTest, RTargets = RuleCore.StructuredAtomReanimateTargetsForTest, RReanim = RuleCore.StructuredAtomReanimateReanimatedForTest, RSkipNull = RuleCore.StructuredAtomReanimateSkippedNullForTest, RSkipNotRem = RuleCore.StructuredAtomReanimateSkippedNotRemnantForTest, RSkipOff = RuleCore.StructuredAtomReanimateSkippedOffBoardForTest,
            UnitKw = RuleCore.StructuredAtomReanimateUnitKeywordRunsForTest, UnitTrg = RuleCore.StructuredAtomReanimateUnitTriggerRunsForTest, UnitSched = RuleCore.StructuredAtomReanimateUnitSchedulerPassesForTest, UnitDrift = RuleCore.StructuredAtomReanimateUnitDriftForTest,
        };
    }
    static bool KernelOldSame(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && a.OE == b.OE && a.ODecl == b.ODecl && a.ODrift == b.ODrift; }
    static bool OwnZero(Kit a) { return a.RRows == 0 && a.RTargets == 0 && a.RReanim == 0 && a.RSkipNull == 0 && a.RSkipNotRem == 0 && a.RSkipOff == 0; }
    static bool NothingMoved(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.StatHits == 0 && a.TraitHits == 0 && OwnZero(a) && a.OE == 0 && a.ODrift == 0 && a.UnitKw == 0 && a.UnitTrg == 0 && a.UnitSched == 0 && a.UnitDrift == 0; }
    static string KD(Kit a) { return "kernel[runs=" + a.Runs + " steps=" + a.Steps + " hits=" + a.Hits + " declined=" + a.Declined + " drift=" + a.Drift + " heals=" + a.Heals + " stat=" + a.StatHits + " trait=" + a.TraitHits + "] own[rows=" + a.RRows + " targets=" + a.RTargets + " reanim=" + a.RReanim + " skipNull=" + a.RSkipNull + " skipNotRem=" + a.RSkipNotRem + " skipOff=" + a.RSkipOff + "] unit[kw=" + a.UnitKw + " trg=" + a.UnitTrg + " sched=" + a.UnitSched + " drift=" + a.UnitDrift + "] old[oe=" + a.OE + " decl=" + a.ODecl + " drift=" + a.ODrift + "]"; }
    static void ResetAll() { RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); }

    static CardDef Get(string id) { if (_pool == null || id == null) return null; for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B552_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef ForeignUnit(string id, int attack, int health) { var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 1, null, subtype: "Infantry"); c.AttachKeywordId(5); return c; }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B552_HERO0") }, new List<CardDef> { Hero("B552_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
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
    static UnitState PlaceRemnant(BattleContext ctx, int p, int slot, CardDef card)
    {
        var u = Place(ctx, p, slot, card);
        if (u == null) return null;
        u.IsRemnant = true; u.Health = 1; u.SummonSickness = true; u.Exhausted = true;
        return u;
    }
    static int LogCount(BattleContext ctx, string needle) { int n = 0; for (int i = 0; i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static int ReanimateDeploys(BattleContext ctx, int owner, int slot, int instanceId)
    {
        int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Deploy && e.DeployFrom == DeploySource.Reanimate && e.Player == owner && e.Slot == slot && e.InstanceId == instanceId) n++; }
        return n;
    }
    static int ReanimateDeploysTotal(BattleContext ctx) { int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Deploy && e.DeployFrom == DeploySource.Reanimate) n++; } return n; }
    static int FreePlaySlot(PlayerState ps)
    {
        int[] order = { 5, 6, 7, 8, 3, 2, 1, 0 };
        for (int i = 0; i < order.Length; i++) if (ps.Board[order[i]] == null) return order[i];
        return -1;
    }
    static UnitState PlayFromHand(BattleContext ctx, int p, CardDef card, UnitState chosen, out int code, out int landed)
    {
        code = -99; landed = -1;
        var ps = ctx.Players[p]; var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int slot = FreePlaySlot(ps);
        code = RuleCore.PlayCard(ctx, p, ps.Hand.Count - 1, slot, out landed, chosen);
        RuleCore.PumpActionQueues(ctx);
        if (landed >= 0 && BoardSpec.IsValid(landed) && ps.Board[landed] != null && ReferenceEquals(ps.Board[landed].Instance, inst)) return ps.Board[landed];
        return null;
    }
    static string ReanimatedNames(UnitState a, UnitState b, UnitState c)
    {
        var l = new List<string>(); if (a != null && !a.IsRemnant) l.Add("A"); if (b != null && !b.IsRemnant) l.Add("B"); if (c != null && !c.IsRemnant) l.Add("C"); return string.Join("+", l.ToArray());
    }

    // ── A：封闭形谓词 + 全池影响面 ───────────────────────────────────────────────────────────────────────────
    static void SectionOwn(OwnerAssertReporter R)
    {
        ResetAll(); var k0 = Now();
        var sau19 = Get(IdSau19); var sau11 = Get(IdSau11); var sau10 = Get(IdSau10);
        R.Ok(RuleCore.LineAReanimateHandlesUnitKeyword(sau19, "rally") && !RuleCore.LineAReanimateHandlesUnitKeyword(sau19, "artifice") && !RuleCore.LineAReanimateHandlesUnitKeyword(sau19, "strike") && !RuleCore.LineAReanimateHandlesUnitTriggerNumber(sau19, 410) && !RuleCore.LineAReanimateHandlesUnitTriggerNumber(sau19, 0), "own.SAU19.keywordRallyOnly.not410", "");
        R.Ok(RuleCore.LineAReanimateHandlesUnitKeyword(sau11, "artifice") && RuleCore.LineAReanimateHandlesUnitKeyword(sau11, "ARTIFICE") && !RuleCore.LineAReanimateHandlesUnitKeyword(sau11, "rally") && RuleCore.LineAReanimateHandlesUnitTriggerNumber(sau11, 410) && !RuleCore.LineAReanimateHandlesUnitTriggerNumber(sau11, 560), "own.SAU11.keywordArtificeScheduler.trigger410Only", "");
        R.Ok(!RuleCore.LineAReanimateHandlesUnitKeyword(sau19, null) && !RuleCore.LineAReanimateHandlesUnitKeyword(null, "rally") && !RuleCore.LineAReanimateHandlesUnitTriggerNumber(null, 410), "own.nullSafe", "");
        string[] neg = { IdSau20, IdSau40, IdSau41, IdSau49, IdSau10, "TAU12", "SAU17" };
        for (int i = 0; i < neg.Length; i++)
        {
            var c = Get(neg[i]); if (c == null) { R.Ok(true, "own.neg." + neg[i] + ".notInPool", ""); continue; }
            bool hit = RuleCore.LineAReanimateHandlesUnitKeyword(c, "rally") || RuleCore.LineAReanimateHandlesUnitKeyword(c, "artifice") || RuleCore.LineAReanimateHandlesUnitKeyword(c, "strike") || RuleCore.LineAReanimateHandlesUnitKeyword(c, "codex") || RuleCore.LineAReanimateHandlesUnitTriggerNumber(c, 410) || RuleCore.LineAReanimateHandlesUnitTriggerNumber(c, 0);
            R.Ok(!hit, "own.neg." + neg[i] + ".notClaimedByUnitReanimate", "");
        }
        // 全池枚举：只有 SAU19(rally) 与 SAU11(artifice+410) 命中本部队入口；其余 ca430 行（含战术 27a4/SAU41/SAU49 已由战术帧）不被部队入口抢。
        ResetAll(); var hits = new List<string>(); string[] kws = { "rally", "artifice", "strike", "codex", "mob", "regiment" };
        for (int ci = 0; ci < _pool.Count; ci++)
        {
            var c = _pool[ci]; if (c == null || string.IsNullOrEmpty(c.Id)) continue;
            for (int k = 0; k < kws.Length; k++) if (RuleCore.LineAReanimateHandlesUnitKeyword(c, kws[k])) hits.Add(c.Id + ":kw=" + kws[k]);
            if (RuleCore.LineAReanimateHandlesUnitTriggerNumber(c, 410)) hits.Add(c.Id + ":trg=410");
        }
        hits.Sort(StringComparer.Ordinal);
        string joined = string.Join(",", hits.ToArray());
        R.Ok(joined == "SAU11:kw=artifice,SAU11:trg=410,SAU19:kw=rally", "own.poolEnum.exact.SAU11artifice+410.SAU19rally", joined);
        R.Ok(NothingMoved(Now()), "own.predicatesReadOnly.zeroCountersZeroDrift", KD(Now()));
    }

    // ── B：Rally（真实 PlayCard SAU19）正例 + chosen 边界 ──────────────────────────────────────────────────
    static void SectionRally(OwnerAssertReporter R)
    {
        ResetAll(); var sau19 = Get(IdSau19); var tpl = Get(IdSau10);
        var ctx = Ctx(SeedBase + 1); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var rem = PlaceRemnant(ctx, 0, 2, tpl); var enemyRem = PlaceRemnant(ctx, 1, 2, tpl);
        int ri0 = ctx.RandomNumbersIndex, tally0 = ctx.Tally.ReanimatedOf(0), tally1 = ctx.Tally.ReanimatedOf(1), ev0 = ctx.Events.Count; ctx.ClearSignals(); var k0 = Now();
        int code = -99, landed = -1; int firedIn = -1; bool claimed = false; string ex = "";
        try { var played = PlayFromHand(ctx, 0, sau19, rem, out code, out landed); claimed = played != null; firedIn = RuleCore.StructuredAtomRowComposerHitsForTest; } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k1 = Now();
        R.Ok(ex == "" && claimed && code == 0 && landed >= 0 && p0.Board[landed] != null && p0.Board[landed].Card != null && p0.Board[landed].Card.Id == IdSau19 && p0.Board[landed].IsAlive, "rally.SAU19.realPlayCard.landedUnit", "ex=" + ex + " code=" + code + " landed=" + landed);
        R.Ok(ReferenceEquals(p0.Board[2], rem) && !rem.IsRemnant && rem.IsAlive && rem.Health == tpl.Health && rem.MaxHealth == tpl.Health && rem.DeployedTurn == ctx.Turn && rem.SummonSickness && !rem.IsLeavingRemnant, "rally.SAU19.chosenRemnantReanimatedInPlace.ta30.sameRefSameSlot.fullHealth.enterPlayState", "isRem=" + rem.IsRemnant + " hp=" + rem.Health + "/" + rem.MaxHealth + " sick=" + rem.SummonSickness + " turn=" + rem.DeployedTurn + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(enemyRem.IsRemnant && enemyRem.Health == 1 && ctx.Tally.ReanimatedOf(0) - tally0 == 1 && ctx.Tally.ReanimatedOf(1) == tally1 && ReanimateDeploys(ctx, 0, 2, rem.InstanceId) == 1 && ReanimateDeploys(ctx, 1, 2, enemyRem.InstanceId) == 0 && ctx.RandomNumbersIndex == ri0, "rally.SAU19.tally+1.oneReanimateDeploySignal.enemyRemnantUntouched.zeroRng", "tallyΔ=" + (ctx.Tally.ReanimatedOf(0) - tally0) + " sig=" + ReanimateDeploys(ctx, 0, 2, rem.InstanceId) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(k1.UnitKw - k0.UnitKw == 1 && k1.UnitTrg == k0.UnitTrg && k1.UnitSched == k0.UnitSched && k1.UnitDrift == 0 && k1.RRows - k0.RRows == 1 && k1.RTargets - k0.RTargets == 1 && k1.RReanim - k0.RReanim == 1 && k1.RSkipNotRem == k0.RSkipNotRem && k1.RSkipOff == k0.RSkipOff && k1.RSkipNull == k0.RSkipNull && KernelOldSame(k0, k1), "rally.SAU19.counters.unitKw+1.ownRows1Targets1Reanim1.kernelAndOldUntouched", KD(k1));
        R.Ok(LogCount(ctx, "原子引擎[RowComposer]·SAU19·unit-rally") >= 1 && LogCount(ctx, "ca430 reanimate（LineA.Reanimate · ta30_chosen") >= 1 && LogCount(ctx, "RALLY：「Reanimate a friendly Remnant」把") == 0 && LogCount(ctx, "「Reanimation Protocol」") == 0 && LogCount(ctx, "触发 RALLY") >= 1, "rally.SAU19.atomRanLegacyTextSuppressed.noDoubleReanimate", "own=" + LogCount(ctx, "unit-rally") + " legacyText=" + LogCount(ctx, "RALLY：「Reanimate a friendly Remnant」把") + " triggerLog=" + LogCount(ctx, "触发 RALLY") + " " + (ctx.Events.Count > ev0 ? ctx.Events[ctx.Events.Count - 1] : ""));

        // chosen=null：Rally 被结构化认领，ta30 预解为空 → 0 命中零状态零 RNG（不猜随机目标）。
        ResetAll(); ctx = Ctx(SeedBase + 2); var carrier = Place(ctx, 0, 1, sau19); var remN = PlaceRemnant(ctx, 0, 2, tpl); ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        bool r = false; ex = ""; try { r = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, null, null); RuleCore.PumpActionQueues(ctx); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k2 = Now();
        R.Ok(ex == "" && r && remN.IsRemnant && remN.Health == 1 && carrier.IsAlive && carrier.Health == sau19.Health && ctx.Tally.ReanimatedOf(0) == 0 && ReanimateDeploysTotal(ctx) == 0 && ctx.RandomNumbersIndex == ri0, "rally.SAU19.nullChosen.emptyTargets.zeroFiredZeroStateZeroRng", "r=" + r + " ex=" + ex + " stillRem=" + remN.IsRemnant + " hp=" + remN.Health);
        R.Ok(k2.UnitKw == k0.UnitKw + 1 && k2.RRows == k0.RRows + 1 && k2.RTargets == k0.RTargets && k2.RReanim == k0.RReanim && KernelOldSame(k0, k2), "rally.SAU19.nullChosen.counters.kwRuns1rows1targets0reanim0", KD(k2));

        // chosen=在场活单位（非残骸，绕过 PlayCard 合法性直打 Rally 入口）：原子认领但跳过该目标 → fired0 零状态。
        ResetAll(); ctx = Ctx(SeedBase + 3); carrier = Place(ctx, 0, 1, sau19); var live = Place(ctx, 0, 2, tpl); live.SummonSickness = false; live.Exhausted = false; int hp0 = live.Health; ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        r = false; ex = ""; try { r = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 1, live, null); RuleCore.PumpActionQueues(ctx); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k3 = Now();
        R.Ok(ex == "" && r && !live.IsRemnant && live.Health == hp0 && live.SummonSickness == false && live.Exhausted == false && ctx.Tally.ReanimatedOf(0) == 0 && ReanimateDeploysTotal(ctx) == 0 && ctx.RandomNumbersIndex == ri0, "rally.SAU19.chosenLiveUnit.notRemnant.skippedZeroStateZeroRng", "r=" + r + " isRem=" + live.IsRemnant + " hp=" + live.Health + " sick=" + live.SummonSickness);
        R.Ok(k3.UnitKw == k0.UnitKw + 1 && k3.RRows == k0.RRows + 1 && k3.RTargets == k0.RTargets + 1 && k3.RReanim == k0.RReanim && k3.RSkipNotRem - k0.RSkipNotRem == 1 && KernelOldSame(k0, k3), "rally.SAU19.chosenLiveUnit.counters.skipNotRemnant1.reanim0", KD(k3));
    }

    // ── C：trigger410 / Artifice 调度词（SAU11）───────────────────────────────────────────────────────────
    static void SectionFollow410(OwnerAssertReporter R)
    {
        ResetAll(); var sau11 = Get(IdSau11); var tA = Get(IdSau10); var tB = Get(IdSau8); var tC = Get(IdSau9);
        var ctx = Ctx(SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var carrier = Place(ctx, 0, 1, sau11); var a = PlaceRemnant(ctx, 0, 2, tA); var b = PlaceRemnant(ctx, 0, 3, tB); var c = PlaceRemnant(ctx, 0, 6, tC);
        var live = Place(ctx, 0, 0, tA); live.SummonSickness = false; live.Exhausted = false; var enemyRem = PlaceRemnant(ctx, 1, 2, tA);
        int liveHp = live.Health, eHp = enemyRem.Health, carrierHp = carrier.Health; int ri0 = ctx.RandomNumbersIndex, tally0 = ctx.Tally.ReanimatedOf(0), tally1 = ctx.Tally.ReanimatedOf(1); ctx.ClearSignals(); var k0 = Now();
        bool r = false; string ex = "";
        try { r = RuleCore.FireTriggerAtForTest(ctx, carrier, "artifice", 0, 1, null, null); RuleCore.PumpActionQueues(ctx); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k1 = Now();
        string picked = ReanimatedNames(a, b, c); int reanimCount = (a.IsRemnant ? 0 : 1) + (b.IsRemnant ? 0 : 1) + (c.IsRemnant ? 0 : 1);
        bool pickedFull = true;
        if (!a.IsRemnant) pickedFull &= a.Health == tA.Health && ReferenceEquals(p0.Board[2], a);
        if (!b.IsRemnant) pickedFull &= b.Health == tB.Health && ReferenceEquals(p0.Board[3], b);
        if (!c.IsRemnant) pickedFull &= c.Health == tC.Health && ReferenceEquals(p0.Board[6], c);
        R.Ok(ex == "" && r && reanimCount == 1 && pickedFull && ((a.IsRemnant && a.Health == 1) || (b.IsRemnant && b.Health == 1) || (c.IsRemnant && c.Health == 1)) && ((a.IsRemnant || b.IsRemnant || c.IsRemnant) ? true : false), "artifice.SAU11.keyword560.chainTo410.atomReanimatesRandomlyTrimmedSingleTarget", "r=" + r + " ex=" + ex + " picked=" + picked + " a=" + a.IsRemnant + "/" + a.Health + " b=" + b.IsRemnant + "/" + b.Health + " c=" + c.IsRemnant + "/" + c.Health);
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1, "artifice.SAU11.threeCandidates.max1.sharedResolverConsumedExactly1RandomDraw", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " picked=" + picked);
        R.Ok(live.IsRemnant == false && live.Health == liveHp && live.SummonSickness == false && live.Exhausted == false && enemyRem.IsRemnant && enemyRem.Health == eHp && carrier.IsAlive && carrier.Health == carrierHp && ctx.Tally.ReanimatedOf(0) - tally0 == 1 && ctx.Tally.ReanimatedOf(1) == tally1, "artifice.SAU11.onlyOneOwnRemnantReanimated.liveUnitEnemyRemnantCarrierUntouched.tally+1", "picked=" + picked + " live=" + live.IsRemnant + "/" + live.Health + " enemy=" + enemyRem.IsRemnant + " tallyΔ=" + (ctx.Tally.ReanimatedOf(0) - tally0));
        int sigs = ReanimateDeploys(ctx, 0, 2, a.InstanceId) + ReanimateDeploys(ctx, 0, 3, b.InstanceId) + ReanimateDeploys(ctx, 0, 6, c.InstanceId);
        R.Ok(sigs == 1 && ReanimateDeploys(ctx, 1, 2, enemyRem.InstanceId) == 0, "artifice.SAU11.exactlyOneDeploySignalSourceReanimate", "sigs=" + sigs);
        R.Ok(k1.UnitSched - k0.UnitSched == 1 && k1.UnitTrg - k0.UnitTrg == 1 && k1.UnitKw == k0.UnitKw && k1.UnitDrift == 0 && k1.RRows - k0.RRows == 1 && k1.RTargets - k0.RTargets == 1 && k1.RReanim - k0.RReanim == 1 && k1.RSkipNotRem == k0.RSkipNotRem && k1.RSkipOff == k0.RSkipOff && KernelOldSame(k0, k1), "artifice.SAU11.counters.schedulerPass1.triggerRun1.ownRows1Targets1Reanim1.kernelUntouched", KD(k1));
        R.Ok(LogCount(ctx, "SAU11·unit-artifice：ca320 followAfterResolution 调度行") >= 1 && LogCount(ctx, "SAU11·trigger410·step0") >= 1 && LogCount(ctx, "ca430 reanimate（LineA.Reanimate · linea_ta10_only_remnants ta10") >= 1 && LogCount(ctx, "ARTIFICE：「Reanimate a random friendly Remnant」把") == 0 && LogCount(ctx, "触发 ARTIFICE") >= 1, "artifice.SAU11.logs.schedulerClaimThenAtomAt410.legacyKeywordTextSuppressed.noDoubleReanimate", "sched=" + LogCount(ctx, "调度行（truth") + " atom=" + LogCount(ctx, "SAU11·trigger410·step0") + " legacyText=" + LogCount(ctx, "ARTIFICE：「Reanimate a random friendly Remnant」把") + " triggerLog=" + LogCount(ctx, "触发 ARTIFICE"));

        // 单候选：maxTargets=1 且候选数=1 ⇒ 不裁剪、0 RNG；直接走数值 trigger410 入口。
        ResetAll(); ctx = Ctx(SeedBase + 11); carrier = Place(ctx, 0, 1, sau11); var only = PlaceRemnant(ctx, 0, 2, tA); ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        r = false; ex = ""; try { r = RuleCore.FireTriggerByNumberForTest(ctx, carrier, 410, 0, 1, null, null); RuleCore.PumpActionQueues(ctx); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k2 = Now();
        R.Ok(ex == "" && r && !only.IsRemnant && only.Health == tA.Health && only.MaxHealth == tA.Health && only.SummonSickness && only.DeployedTurn == ctx.Turn && ReferenceEquals(ctx.Players[0].Board[2], only) && ctx.RandomNumbersIndex == ri0 && ctx.Tally.ReanimatedOf(0) == 1 && ReanimateDeploys(ctx, 0, 2, only.InstanceId) == 1, "trigger410.SAU11.directNumeric.oneCandidate.noTrim.zeroRng.reanimatedOnce", "r=" + r + " ex=" + ex + " isRem=" + only.IsRemnant + " hp=" + only.Health + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " tally=" + ctx.Tally.ReanimatedOf(0));
        R.Ok(k2.UnitTrg - k0.UnitTrg == 1 && k2.UnitKw == k0.UnitKw && k2.UnitSched == k0.UnitSched && k2.RRows - k0.RRows == 1 && k2.RTargets - k0.RTargets == 1 && k2.RReanim - k0.RReanim == 1 && KernelOldSame(k0, k2), "trigger410.SAU11.directNumeric.counters.unitTrg1.rows1targets1reanim1.kernelUntouched", KD(k2));

        // 无己方残骸（只有己方活兵 + 敌方残骸）：已结构化认领（r=true）0 目标 0 命中 零状态 零 RNG。
        ResetAll(); ctx = Ctx(SeedBase + 12); carrier = Place(ctx, 0, 1, sau11); var live2 = Place(ctx, 0, 2, tA); live2.SummonSickness = false; live2.Exhausted = false; var enemyRem2 = PlaceRemnant(ctx, 1, 2, tA); int lHp2 = live2.Health; ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); k0 = Now();
        r = false; ex = ""; try { r = RuleCore.FireTriggerByNumberForTest(ctx, carrier, 410, 0, 1, null, null); RuleCore.PumpActionQueues(ctx); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
        var k3 = Now();
        R.Ok(ex == "" && r && live2.IsRemnant == false && live2.Health == lHp2 && live2.SummonSickness == false && enemyRem2.IsRemnant && enemyRem2.Health == 1 && ctx.Tally.ReanimatedOf(0) == 0 && ReanimateDeploysTotal(ctx) == 0 && ctx.RandomNumbersIndex == ri0 && carrier.IsAlive, "trigger410.SAU11.zeroOwnRemnants.claimedZeroFired.zeroStateZeroRng", "r=" + r + " ex=" + ex + " live=" + live2.IsRemnant + " enemy=" + enemyRem2.IsRemnant + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(k3.UnitTrg == k0.UnitTrg + 1 && k3.RRows == k0.RRows + 1 && k3.RTargets == k0.RTargets && k3.RReanim == k0.RReanim && k3.RSkipNotRem == k0.RSkipNotRem && KernelOldSame(k0, k3), "trigger410.SAU11.zeroCandidates.counters.unitTrg1.rows1targets0reanim0", KD(k3));
    }

    // ── D：运行期投影漂移 → 不认领、旧路接手、自有零执行零状态零 RNG；还原恢复 ─────────────────────────────
    static void SectionDrift(OwnerAssertReporter R)
    {
        // SAU19：改运行期 TriggerAbilityIndices 的 ca430 行 Ca → 430→30。谓词 false + unitDrift 恰 1；真实 PlayCard 旧正文接手翻回一次、本原子零计数。
        ResetAll(); var sau19 = Get(IdSau19); var tpl = Get(IdSau10);
        R.Ok(RuleCore.LineAReanimateHandlesUnitKeyword(sau19, "rally") && RuleCore.StructuredAtomReanimateUnitDriftForTest == 0, "drift.SAU19.baselineOwnedZeroDrift", "");
        ResetAll(); var rt19 = sau19.TriggerAbilityIndices; int idx19 = -1; for (int i = 0; i < rt19.Length; i++) if (rt19[i] != null && rt19[i].Ca == 430) idx19 = i;
        if (idx19 < 0) { R.Ok(false, "drift.SAU19.fixture", "no ca430 runtime row"); return; }
        try
        {
            rt19[idx19].Ca = 30;
            bool owned = RuleCore.LineAReanimateHandlesUnitKeyword(sau19, "rally"); int dr = RuleCore.StructuredAtomReanimateUnitDriftForTest;
            R.Ok(!owned && dr == 1 && OwnZero(Now()) && Now().Runs == 0 && Now().Steps == 0 && Now().Hits == 0 && Now().UnitKw == 0 && Now().UnitTrg == 0 && Now().UnitSched == 0 && Now().OE == 0, "drift.SAU19.runtimeCaMismatch.predicateFalse.unitDriftExactlyOnce.zeroCounters", "owned=" + owned + " dr=" + dr + " " + KD(Now()));
            RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(SeedBase + 20); var rem = PlaceRemnant(ctx, 0, 2, tpl); int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); var k0 = Now();
            int code = -99, landed = -1; string ex = ""; UnitState played = null;
            try { played = PlayFromHand(ctx, 0, sau19, rem, out code, out landed); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
            var k1 = Now();
            R.Ok(ex == "" && played != null && code == 0 && rem.IsRemnant == false && rem.Health == tpl.Health && k1.UnitKw == 0 && k1.RRows == 0 && k1.RTargets == 0 && k1.RReanim == 0 && k1.UnitTrg == 0 && k1.UnitSched == 0 && k1.UnitDrift == 1 && KernelOldSame(k0, k1) && LogCount(ctx, "原子引擎[RowComposer]·SAU19") == 0, "drift.SAU19.playCard.fallsBackLegacyText.reanimatedOnce.ourCountersZero.unitDrift1", "ex=" + ex + " isRem=" + rem.IsRemnant + " hp=" + rem.Health + " " + KD(k1));
        }
        finally { rt19[idx19].Ca = 430; }
        ResetAll();
        R.Ok(RuleCore.LineAReanimateHandlesUnitKeyword(sau19, "rally") && RuleCore.StructuredAtomReanimateUnitDriftForTest == 0 && RuleCore.LineAReanimateHandlesUnitTriggerNumber(Get(IdSau11), 410), "drift.SAU19.restored.ownedAgainZeroDrift", "");

        // SAU11：改运行期 trigger410 行的 Ca → 430→30。关键词/数值谓词 false + unitDrift 恰 1；旧路 keyword560 文本仍翻回一次，本原子零计数；直接 410 不归我们（不抛）。
        ResetAll(); var sau11 = Get(IdSau11);
        ResetAll(); var rt11 = sau11.TriggerAbilityIndices; int idx11 = -1; for (int i = 0; i < rt11.Length; i++) if (rt11[i] != null && rt11[i].Ca == 430) idx11 = i;
        if (idx11 < 0) { R.Ok(false, "drift.SAU11.fixture", "no ca430 runtime row"); return; }
        try
        {
            rt11[idx11].Ca = 30;
            bool kwOwned = RuleCore.LineAReanimateHandlesUnitKeyword(sau11, "artifice"); bool trgOwned = RuleCore.LineAReanimateHandlesUnitTriggerNumber(sau11, 410); int dr = RuleCore.StructuredAtomReanimateUnitDriftForTest;
            R.Ok(!kwOwned && !trgOwned && dr >= 1 && !RuleCore.LineAReanimateHandlesUnitTriggerNumber(sau11, 560) && OwnZero(Now()), "drift.SAU11.runtimeCaMismatch.keywordAndTriggerPredicatesFalse.unitDriftNoted.zeroOwnCounters", "kw=" + kwOwned + " trg=" + trgOwned + " dr=" + dr + " " + KD(Now()));
            R.Ok(dr == 1, "drift.SAU11.unitDriftDedupedOncePerCardCause", "dr=" + dr);
            RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
            var ctx = Ctx(SeedBase + 21); var carrier = Place(ctx, 0, 1, sau11); var rem = PlaceRemnant(ctx, 0, 2, tpl); int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); var k0 = Now();
            bool rr = false; string ex = ""; try { rr = RuleCore.FireTriggerAtForTest(ctx, carrier, "artifice", 0, 1, null, null); RuleCore.PumpActionQueues(ctx); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; }
            var k1 = Now();
            R.Ok(ex == "" && rr && rem.IsRemnant == false && rem.Health == tpl.Health && k1.UnitKw == 0 && k1.UnitTrg == 0 && k1.UnitSched == 0 && k1.RRows == 0 && k1.RReanim == 0 && k1.UnitDrift == 1 && KernelOldSame(k0, k1) && LogCount(ctx, "原子引擎[RowComposer]·SAU11") == 0, "drift.SAU11.artifice.fallsBackLegacyText.reanimatedOnce.ourCountersZero.unitDrift1", "ex=" + ex + " r=" + rr + " isRem=" + rem.IsRemnant + " hp=" + rem.Health + " " + KD(k1));
        }
        finally { rt11[idx11].Ca = 430; }
        ResetAll();
        R.Ok(RuleCore.LineAReanimateHandlesUnitTriggerNumber(sau11, 410) && RuleCore.LineAReanimateHandlesUnitKeyword(sau11, "artifice") && RuleCore.StructuredAtomReanimateUnitDriftForTest == 0 && RuleCore.LineAReanimateHandlesUnitKeyword(sau19, "rally"), "drift.SAU11.restored.ownedAgainZeroDrift", "");
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            R.Section("OWN", delegate { SectionOwn(R); });
            R.Section("RALLY", delegate { SectionRally(R); });
            R.Section("FOLLOW410", delegate { SectionFollow410(R); });
            R.Section("DRIFT_RUNTIME", delegate { SectionDrift(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
