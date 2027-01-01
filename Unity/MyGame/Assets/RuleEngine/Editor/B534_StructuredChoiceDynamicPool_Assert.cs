// B534_StructuredChoiceDynamicPool_Assert.cs — 会话509 · D2b · ca70 / ca100「动态池纯随机」普通战术通用 owner 断言（Editor L1 / ownerprobe）
//
// 被测产品：Core/StructuredChoice_DynamicPool.cs（namespace RuleEngine · partial RuleCore）＋ AtomEngine.cs 一处接线。
// 口径：真卡池 CardDatabase.Load + live truth。正例全部走真实生产链 `RuleCore.PlayTactic`（真手牌 → 真扣费 → AtomEngine.TryExecuteStructuredAtomTactic →
//   本 owner → B115 RunSummonUnitRowOfEnchantment / RunCreateCardInHandRowOfEnchantment → GetCardsToSummon 支④ → DeployFree / AddCardToHandWithinLimit）；
//   负例走真 ForTest 入口 `StructuredAtomTryExecuteTacticForTest`（与生产同一执行链）或只读认领谓词；合成小池通过临时替换 `CardDef.RawCardPoolProvider`（try/finally 原样还原）。
// 读数只读真实状态：棋盘单位/实例 id、手牌/弃牌/牌库实例、ctx.RandomNumbersIndex 游标、ctx.CreatedByOf、counters、ctx.Events。
// ⚠️ 候选域/顺序：本断言钉的是**本仓现有唯一原语 B115.ScanCollectionForSummon 扫 CardDef.RawCardPool 的顺序**（cards_engine.json 文件序）；
//    原版 fullCardCollection 的域/序（AssetBundle cardlist 加载序）未复现，见产品文件头与 REPORT。本断言的“通过”不等于原版 RNG 对位已证。
// TAG `[B534DYPOOL]`。目标认领面（全池自然扫描）：EC48(3行) + GOF48(1行 fm8) + GSC52(2行) + SAU50(3行) + TL72(4行)（ca70 五卡13行）+ TL53(3行)（ca100 一卡3行）= 6卡16行。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B534_StructuredChoiceDynamicPool_Assert
{
    const string Tag = "B534DYPOOL";
    const string EC48 = "EC48", GOF48 = "GOF48", GSC52 = "GSC52", SAU50 = "SAU50", TL53 = "TL53", TL72 = "TL72";
    static readonly string[] TargetIds = { EC48, GOF48, GSC52, SAU50, TL53, TL72 };
    const int TraceSabotage = 230;

    // ── 候选表（读自真实扫描：CardDef.RawCardPool 顺序 + MatchesRawCard 过滤 + 剔 cantBeRandomlyCreated；见 REPORT 读数）──
    static readonly string[] Ec48Cands = { "EC33", "EC35", "EC32", "EC34", "EC24" };                         // 5：EC 步兵 kw40 费≤5
    static readonly string[] Gsc52Cands = { "GSC5", "GSC7", "GSC13", "GSC8", "GSC68" };                        // 5：GSC 费≤2
    static readonly string[] Sau50Cands = { "SAU2", "SAU67", "SAU3", "SAU4", "SAU5", "SAU6" };                 // 6：Sautekh 费≤2
    static readonly string[] Tl72Cands = { "TL2", "TL3", "TL60", "TL61", "TL4" };                              // 5：Leviathan 费≤2
    static readonly string[] Gof48Cands =                                                                     // 30：Goff 费≤4
    {
        "GOF79", "GOF80", "GOF83", "GOF84", "GOF78", "GOF81", "GOF87", "GOF82", "GOF85", "GOF86",
        "GOF11", "GOF3", "GOF15", "GOF13", "GOF1", "GOF8", "GOF2", "GOF55", "GOF57", "GOF12",
        "GOF66", "GOF9", "GOF14", "GOF4", "GOF65", "GOF6", "GOF5", "GOF56", "GOF10", "GOF7",
    };
    static readonly string[] Tl53Cands = { "TL67", "TL7", "TL8", "TL2", "TL60", "TL66", "TL1", "TL75", "TL4", "TL10" };   // 10：Leviathan traitsFilter650

    static List<CardDef> _pool;

    // ── 本 owner 独立计数 ──
    static int Exec { get { return RuleCore.StructuredChoiceDynExecutionsForTest; } }
    static int Rows { get { return RuleCore.StructuredChoiceDynRowsForTest; } }
    static int Summoned { get { return RuleCore.StructuredChoiceDynSummonedForTest; } }
    static int Created { get { return RuleCore.StructuredChoiceDynCreatedForTest; } }
    static int Overflow { get { return RuleCore.StructuredChoiceDynOverflowForTest; } }
    static int Drift { get { return RuleCore.StructuredChoiceDynDriftRejectsForTest; } }
    static string Counters() { return RuleCore.StructuredChoiceDynCountersForTest() + ",drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredChoiceDynForTest(); }

    // ── 其它 owner / 旧计数（只读前后快照；本 owner 认领执行时必须零增量）──
    sealed class OldKit
    {
        public int AtomExec, AtomSteps, AtomApplied, AtomStunned, AtomBuffed, AtomDeclined, AtomDrift;
        public int RowRuns, RowSteps, RowHits, RowDeclined, RowDrift, RowHeals, RowHealActual, RowStatHits, RowTraitHits;
        public int Gsc45Exec, TalentExec, D2aExec, D2aRows, D2aCreated, D2aOverflow;
    }
    static OldKit OldNow()
    {
        return new OldKit
        {
            AtomExec = RuleCore.StructuredAtomExecutionsForTest, AtomSteps = RuleCore.StructuredAtomStepsForTest, AtomApplied = RuleCore.StructuredAtomAppliedForTest,
            AtomStunned = RuleCore.StructuredAtomStunnedForTest, AtomBuffed = RuleCore.StructuredAtomBuffedForTest, AtomDeclined = RuleCore.StructuredAtomDeclinedForTest,
            AtomDrift = RuleCore.StructuredAtomDriftRejectsForTest,
            RowRuns = RuleCore.StructuredAtomRowComposerRunsForTest, RowSteps = RuleCore.StructuredAtomRowComposerStepsForTest, RowHits = RuleCore.StructuredAtomRowComposerHitsForTest,
            RowDeclined = RuleCore.StructuredAtomRowComposerDeclinedForTest, RowDrift = RuleCore.StructuredAtomRowComposerDriftForTest, RowHeals = RuleCore.StructuredAtomRowComposerHealsForTest,
            RowHealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, RowStatHits = RuleCore.StructuredAtomRowComposerStatHitsForTest, RowTraitHits = RuleCore.StructuredAtomRowComposerTraitHitsForTest,
            Gsc45Exec = RuleCore.StructuredGsc45ExecutionsForTest, TalentExec = RuleCore.StructuredTalentGrantExecutionsForTest,
            D2aExec = RuleCore.StructuredChoiceCa100ExecutionsForTest, D2aRows = RuleCore.StructuredChoiceCa100RowsForTest,
            D2aCreated = RuleCore.StructuredChoiceCa100CreatedForTest, D2aOverflow = RuleCore.StructuredChoiceCa100OverflowForTest,
        };
    }
    static bool OldSame(OldKit a, OldKit b)
    {
        return a.AtomExec == b.AtomExec && a.AtomSteps == b.AtomSteps && a.AtomApplied == b.AtomApplied && a.AtomStunned == b.AtomStunned && a.AtomBuffed == b.AtomBuffed
            && a.AtomDeclined == b.AtomDeclined && a.AtomDrift == b.AtomDrift
            && a.RowRuns == b.RowRuns && a.RowSteps == b.RowSteps && a.RowHits == b.RowHits && a.RowDeclined == b.RowDeclined && a.RowDrift == b.RowDrift
            && a.RowHeals == b.RowHeals && a.RowHealActual == b.RowHealActual && a.RowStatHits == b.RowStatHits && a.RowTraitHits == b.RowTraitHits
            && a.Gsc45Exec == b.Gsc45Exec && a.TalentExec == b.TalentExec
            && a.D2aExec == b.D2aExec && a.D2aRows == b.D2aRows && a.D2aCreated == b.D2aCreated && a.D2aOverflow == b.D2aOverflow;
    }
    static string OldText(OldKit k)
    {
        return "atom=" + k.AtomExec + "/" + k.AtomSteps + "/" + k.AtomApplied + "/" + k.AtomBuffed + "/" + k.AtomStunned + "/" + k.AtomDeclined + "/drift" + k.AtomDrift
            + " rowComposer=" + k.RowRuns + "/" + k.RowSteps + "/" + k.RowHits + "/" + k.RowDeclined + "/" + k.RowDrift
            + " gsc45=" + k.Gsc45Exec + " talent=" + k.TalentExec + " d2a=" + k.D2aExec + "/" + k.D2aRows + "/" + k.D2aCreated + "/" + k.D2aOverflow;
    }
    static void ResetAllCounters()
    {
        ResetMine();
        RuleCore.ResetStructuredAtomForTest();
        RuleCore.ResetStructuredAtomRowComposerForTest();
        RuleCore.ResetStructuredGsc45ForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredChoiceCa100ForTest();
    }

    // ── 夹具（全部走真卡池；PAD/HERO 为自建合成卡）──
    static CardDef Get(string id)
    {
        if (_pool == null || id == null) return null;
        for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B534_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ready(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B534_HERO0") }, new List<CardDef> { Hero("B534_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    static void ClearHandsDiscards(BattleContext ctx) { for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Discard.Clear(); } }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int PlayTacticFromHand(BattleContext ctx, int seat, CardDef card, out int playedInstId, out int energyBefore, out int energyAfter)
    {
        playedInstId = -1; energyBefore = energyAfter = -1;
        if (ctx == null || card == null) return -999;
        var ps = ctx.Players[seat];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst); playedInstId = inst.Id;
        int idx = ps.Hand.Count - 1; energyBefore = ps.Energy;
        int code = RuleCore.PlayTactic(ctx, seat, idx, -1);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        return code;
    }
    static void FillRandom(BattleContext ctx, int value) { for (int i = 0; i < ctx.RandomNumbers.Length; i++) ctx.RandomNumbers[i] = value; }
    static void SetRolls(BattleContext ctx, int startCursor, params int[] raw) { for (int k = 0; k < raw.Length; k++) ctx.RandomNumbers[(startCursor + k) % ctx.RandomNumbers.Length] = raw[k]; }
    static int CountSignals(BattleContext ctx, EvtKind kind) { int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) n++; } return n; }
    static int LogContains(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }

    static List<UnitState> SummonedInOrder(BattleContext ctx, int seat, CardDef caster)
    {
        var list = new List<UnitState>();
        var brd = ctx.Players[seat].Board;
        for (int s = 0; s < brd.Length; s++)
        {
            var u = brd[s]; if (u == null || u.Card == null || u.Instance == null || u.IsWarlord) continue;
            if (!ReferenceEquals(ctx.CreatedByOf(u.Instance), caster)) continue;
            list.Add(u);
        }
        list.Sort(delegate (UnitState a, UnitState b) { return a.Instance.Id.CompareTo(b.Instance.Id); });   // NewInstance 序号 = 结算轮次顺序
        return list;
    }
    static List<CardInstance> CreatedIn(List<CardInstance> zone, BattleContext ctx, CardDef caster)
    {
        var list = new List<CardInstance>();
        if (zone == null) return list;
        for (int i = 0; i < zone.Count; i++) { var m = zone[i]; if (m != null && m.Card != null && ReferenceEquals(ctx.CreatedByOf(m), caster)) list.Add(m); }
        return list;
    }
    static int NonWarlordUnits(BattleContext ctx, int seat)
    {
        int n = 0; var brd = ctx.Players[seat].Board;
        for (int s = 0; s < brd.Length; s++) { var u = brd[s]; if (u != null && !u.IsWarlord) n++; }
        return n;
    }
    static bool SeqEq(string[] a, string[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        return true;
    }
    static bool IntArrEq(int[] a, int[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
    static int[] Fill(int n, int v) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = v; return a; }
    static string Join(string[] a) { return a == null ? "null" : string.Join(",", a); }

    // ==================================================================================================
    //  DATA：全池自然扫描恰 6 卡 16 行；快照逐格；邻形/旧 owner 零抢占、零 Drift
    // ==================================================================================================
    static RuleCore.StructuredChoiceDynSnapshot SnapOf(RuleCore.StructuredChoiceDynSnapshot[] snaps, string id)
    {
        if (snaps == null) return null;
        for (int i = 0; i < snaps.Length; i++) if (snaps[i] != null && snaps[i].CardId == id) return snaps[i];
        return null;
    }
    static void SectionData(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(_pool != null && _pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
        R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);

        var snaps = RuleCore.StructuredChoiceDynSnapshotsForTest();
        var ids = new List<string>(); int totalRows = 0;
        if (snaps != null) for (int i = 0; i < snaps.Length; i++) if (snaps[i] != null) { ids.Add(snaps[i].CardId); totalRows += snaps[i].Rows; }
        R.Ok(snaps != null && snaps.Length == 6 && string.Join(",", ids.ToArray()) == "EC48,GOF48,GSC52,SAU50,TL53,TL72", "DATA.snapshots.exactly6cards(EC48,GOF48,GSC52,SAU50,TL53,TL72)", "n=" + (snaps == null ? -1 : snaps.Length) + " ids=" + string.Join(",", ids.ToArray()));
        R.Ok(totalRows == 16, "DATA.snapshots.totalRows=16(ca70:3+1+2+3+4=13;ca100:3)", "rows=" + totalRows);

        var se = SnapOf(snaps, EC48);
        R.Ok(se != null && se.Name == "Carnival of Excess" && se.CardType == 20 && se.Trigger == 0 && se.TriggerValue == 0 && se.Rows == 3
            && IntArrEq(se.Ca, new[] { 70, 70, 70 }) && IntArrEq(se.FurtherMultiplier, new[] { 0, 0, 0 }) && IntArrEq(se.IsForEnemy, new[] { 0, 0, 0 })
            && IntArrEq(se.CreateAtPos, new[] { 14, 14, 14 }) && IntArrEq(se.MoveToPos, new[] { 14, 14, 14 }) && IntArrEq(se.PlannedRounds, new[] { 1, 1, 1 })
            && IntArrEq(se.TargetsAffected, new[] { 10, 10, 10 }) && IntArrEq(se.ChosenArmy, new[] { 120, 120, 120 }) && IntArrEq(se.ArmyFilter, new[] { 1, 1, 1 })
            && IntArrEq(se.KeywordFilter, new[] { 40, 40, 40 }) && IntArrEq(se.TraitsFilter, new[] { 0, 0, 0 }) && IntArrEq(se.ManaCostFilter, new[] { 5, 5, 5 }) && IntArrEq(se.ManaCostFilterOption, new[] { 3, 3, 3 }),
            "DATA.snapshot.EC48.tactic.trigger0.3rows.ca70.fm0.cap14.mv14.army120.kw40.mana5/3.planned1", se == null ? "null" : "rows=" + se.Rows + " ca=" + Join(new[] { se.Ca[0].ToString() }));

        var sg = SnapOf(snaps, GOF48);
        R.Ok(sg != null && sg.Name == "Rok Invasion" && sg.CardType == 20 && sg.Trigger == 0 && sg.Rows == 1
            && IntArrEq(sg.Ca, new[] { 70 }) && IntArrEq(sg.FurtherMultiplier, new[] { 8 }) && IntArrEq(sg.IsForEnemy, new[] { 0 })
            && IntArrEq(sg.CreateAtPos, new[] { 0 }) && IntArrEq(sg.MoveToPos, new[] { 0 }) && IntArrEq(sg.PlannedRounds, new[] { 8 })
            && IntArrEq(sg.ChosenArmy, new[] { 20 }) && IntArrEq(sg.KeywordFilter, new[] { 0 }) && IntArrEq(sg.ManaCostFilter, new[] { 4 }) && IntArrEq(sg.ManaCostFilterOption, new[] { 3 }),
            "DATA.snapshot.GOF48.tactic.trigger0.1row.ca70.fm8.cap0.mv0.army20.mana4/3.planned8", sg == null ? "null" : "rows=" + sg.Rows);

        var s52 = SnapOf(snaps, GSC52);
        R.Ok(s52 != null && s52.Name == "Summon the Cult" && s52.CardType == 20 && s52.Trigger == 0 && s52.Rows == 2
            && IntArrEq(s52.Ca, new[] { 70, 70 }) && IntArrEq(s52.FurtherMultiplier, new[] { 0, 0 }) && IntArrEq(s52.CreateAtPos, new[] { 0, 0 }) && IntArrEq(s52.MoveToPos, new[] { 0, 0 }) && IntArrEq(s52.PlannedRounds, new[] { 1, 1 })
            && IntArrEq(s52.ChosenArmy, new[] { 90, 90 }) && IntArrEq(s52.KeywordFilter, new[] { 0, 0 }) && IntArrEq(s52.ManaCostFilter, new[] { 2, 2 }) && IntArrEq(s52.ManaCostFilterOption, new[] { 1, 1 }),
            "DATA.snapshot.GSC52.tactic.trigger0.2rows.ca70.fm0.cap0.army90.mana2/1.planned1", s52 == null ? "null" : "rows=" + s52.Rows);

        var s50 = SnapOf(snaps, SAU50);
        R.Ok(s50 != null && s50.Name == "Dimensional Breach" && s50.CardType == 20 && s50.Trigger == 0 && s50.Rows == 3
            && IntArrEq(s50.Ca, new[] { 70, 70, 70 }) && IntArrEq(s50.FurtherMultiplier, new[] { 0, 0, 0 }) && IntArrEq(s50.CreateAtPos, new[] { 0, 0, 0 }) && IntArrEq(s50.PlannedRounds, new[] { 1, 1, 1 })
            && IntArrEq(s50.ChosenArmy, new[] { 40, 40, 40 }) && IntArrEq(s50.ManaCostFilter, new[] { 2, 2, 2 }) && IntArrEq(s50.ManaCostFilterOption, new[] { 1, 1, 1 }),
            "DATA.snapshot.SAU50.tactic.trigger0.3rows.ca70.fm0.army40.mana2/1.planned1", s50 == null ? "null" : "rows=" + s50.Rows);

        var s72 = SnapOf(snaps, TL72);
        R.Ok(s72 != null && s72.Name == "Tyranid Invasion" && s72.CardType == 20 && s72.Trigger == 0 && s72.Rows == 4
            && IntArrEq(s72.Ca, new[] { 70, 70, 70, 70 }) && IntArrEq(s72.FurtherMultiplier, new[] { 0, 0, 0, 0 }) && IntArrEq(s72.CreateAtPos, new[] { 0, 0, 0, 0 }) && IntArrEq(s72.PlannedRounds, new[] { 1, 1, 1, 1 })
            && IntArrEq(s72.ChosenArmy, new[] { 60, 60, 60, 60 }) && IntArrEq(s72.ManaCostFilter, new[] { 2, 2, 2, 2 }) && IntArrEq(s72.ManaCostFilterOption, new[] { 1, 1, 1, 1 }),
            "DATA.snapshot.TL72.tactic.trigger0.4rows.ca70.fm0.army60.mana2/1.planned1", s72 == null ? "null" : "rows=" + s72.Rows);

        var s53 = SnapOf(snaps, TL53);
        R.Ok(s53 != null && s53.Name == "Swarming Masses" && s53.CardType == 20 && s53.Trigger == 0 && s53.Rows == 3
            && IntArrEq(s53.Ca, new[] { 100, 100, 100 }) && IntArrEq(s53.FurtherMultiplier, new[] { 1, 1, 1 }) && IntArrEq(s53.IsForEnemy, new[] { 0, 0, 0 })
            && IntArrEq(s53.CreateAtPos, new[] { 0, 0, 0 }) && IntArrEq(s53.MoveToPos, new[] { 0, 0, 0 }) && IntArrEq(s53.PlannedRounds, new[] { 1, 1, 1 })
            && IntArrEq(s53.TargetsAffected, new[] { 10, 10, 10 }) && IntArrEq(s53.ChosenArmy, new[] { 60, 60, 60 }) && IntArrEq(s53.ArmyFilter, new[] { 1, 1, 1 })
            && IntArrEq(s53.TraitsFilter, new[] { 650, 650, 650 }) && IntArrEq(s53.ManaCostFilter, new[] { 0, 0, 0 }) && IntArrEq(s53.ManaCostFilterOption, new[] { 0, 0, 0 }),
            "DATA.snapshot.TL53.tactic.trigger0.3rows.ca100.fm1.cap0.army60.traits650.mana0.planned1", s53 == null ? "null" : "rows=" + s53.Rows);

        // 运行时卡面与 truth 常识对齐
        var ec = Get(EC48); var gf = Get(GOF48); var g52 = Get(GSC52); var sau = Get(SAU50); var tl53 = Get(TL53); var tl72 = Get(TL72);
        R.Ok(ec != null && ec.Name == "Carnival of Excess" && ec.CardType == 20 && !ec.IsUnit && ec.SpellType == 0 && ec.Cost == 7 && ec.Faction == "EmperorsChildren", "DATA.card.EC48.cost7.tactic.spellType0.EmperorsChildren");
        R.Ok(gf != null && gf.Name == "Rok Invasion" && gf.CardType == 20 && !gf.IsUnit && gf.SpellType == 0 && gf.Cost == 10 && gf.Faction == "Goff", "DATA.card.GOF48.cost10.tactic.spellType0.Goff");
        R.Ok(g52 != null && g52.Name == "Summon the Cult" && g52.CardType == 20 && !g52.IsUnit && g52.Cost == 3 && g52.Faction == "Genestealers", "DATA.card.GSC52.cost3.tactic.Genestealers");
        R.Ok(sau != null && sau.Name == "Dimensional Breach" && sau.CardType == 20 && !sau.IsUnit && sau.Cost == 5 && sau.Faction == "Sautekh", "DATA.card.SAU50.cost5.tactic.Sautekh");
        R.Ok(tl72 != null && tl72.Name == "Tyranid Invasion" && tl72.CardType == 20 && !tl72.IsUnit && tl72.Cost == 6 && tl72.Faction == "Leviathan", "DATA.card.TL72.cost6.tactic.Leviathan");
        R.Ok(tl53 != null && tl53.Name == "Swarming Masses" && tl53.CardType == 20 && !tl53.IsUnit && tl53.Cost == 4 && tl53.Faction == "Leviathan", "DATA.card.TL53.cost4.tactic.Leviathan");
        if (ec == null || gf == null || g52 == null || sau == null || tl53 == null || tl72 == null) return;

        bool ownAll = true; for (int i = 0; i < TargetIds.Length; i++) if (!RuleCore.StructuredChoiceDynOwnsCardForTest(Get(TargetIds[i]))) ownAll = false;
        R.Ok(ownAll, "DATA.owns.sixCardsTrue");
        R.Ok(RuleCore.StructuredChoiceDynWhyForTest(null) == "null card" && !RuleCore.StructuredChoiceDynOwnsCardForTest(null), "DATA.nullCardRejected");
        var unknown = new CardDef("B534_NO_TRUTH", "No Truth", "tactic", "", "common", "Test", 1, 0, 0, 0);
        R.Ok(!RuleCore.StructuredChoiceDynOwnsCardForTest(unknown) && RuleCore.StructuredChoiceDynWhyForTest(unknown) == "truth missing", "DATA.unknownIdSilentReject(truthMissing)");
        R.Ok(Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0, "DATA.readonlyClaimsCountersZeroDriftZero", Counters());

        // truth 形状闸（不看运行期）：恰 6 卡通过；邻近的隐藏 SO 6bce1717…（Indomitus Crusade · ca70 动态但 playersAffected=10 未审计残值）拒认；空/未知 id 拒认
        bool truthSix = true; for (int i = 0; i < TargetIds.Length; i++) if (!RuleCore.StructuredChoiceDynTruthShapeForTest(TargetIds[i])) truthSix = false;
        R.Ok(truthSix && !RuleCore.StructuredChoiceDynTruthShapeForTest("6bce17171773ce044ac88728f5ea1d33") && !RuleCore.StructuredChoiceDynTruthShapeForTest("ASH44") && !RuleCore.StructuredChoiceDynTruthShapeForTest("GOF107")
            && !RuleCore.StructuredChoiceDynTruthShapeForTest("UM75") && !RuleCore.StructuredChoiceDynTruthShapeForTest("GSC64") && !RuleCore.StructuredChoiceDynTruthShapeForTest("EC28") && !RuleCore.StructuredChoiceDynTruthShapeForTest("EC31")
            && !RuleCore.StructuredChoiceDynTruthShapeForTest(null) && !RuleCore.StructuredChoiceDynTruthShapeForTest("") && !RuleCore.StructuredChoiceDynTruthShapeForTest("B534_NO_TRUTH"),
            "DATA.truthShape.sixPass.hidden6bce(pa10).neighbourRowsAndBadIdsReject", "EC48=" + RuleCore.StructuredChoiceDynTruthShapeForTest(EC48) + " 6bce=" + RuleCore.StructuredChoiceDynTruthShapeForTest("6bce17171773ce044ac88728f5ea1d33"));

        // 全池自然扫描：只有上述 6 卡被认领
        int claimed = 0; var claimedIds = new List<string>();
        for (int i = 0; i < _pool.Count; i++) { var x = _pool[i]; if (x == null) continue; if (RuleCore.StructuredChoiceDynOwnsCardForTest(x)) { claimed++; claimedIds.Add(x.Id); } }
        claimedIds.Sort(StringComparer.Ordinal);
        R.Ok(claimed == 6 && string.Join(",", claimedIds.ToArray()) == "EC48,GOF48,GSC52,SAU50,TL53,TL72", "DATA.pool.exactNaturalClaimSet.6cards", "total=" + claimed + " ids=" + string.Join(",", claimedIds.ToArray()));

        // 邻形 / 部分卡 / 旧 owner 卡 ⇒ 整卡拒认零 Drift
        string[] neighbours = { "ASH44", "GOF107", "UM75", "GSC64", "TL40", "TL69", "GSC29", "UM118", "SAU57", "GSC44", "c0ddba6cc45944f46a65f4fd93bcc0a5", "SOR42",
                                "EC28", "EC31", "GOF84", "GOF94", "BL32", "DA36", "UM90", "AM70",
                                "EC52", "GSC15", "GSC7", "GSC27", "GSC70", "GSC45", "GOF61", "SAU1", "BL23", "BL36", "AM10", "TAU67", "TL14", "AM1", "UM17", "GOF87", "SAU28", "SAU34", "GOF18" };
        string bad = ""; int checkedN = 0, missingN = 0;
        for (int i = 0; i < neighbours.Length; i++)
        {
            var c = Get(neighbours[i]);
            if (c == null) { missingN++; continue; }
            checkedN++;
            if (RuleCore.StructuredChoiceDynOwnsCardForTest(c)) bad += neighbours[i] + "(claimed) ";
            string why = RuleCore.StructuredChoiceDynWhyForTest(c);
            if (why != null && !why.StartsWith("truth", StringComparison.Ordinal)) bad += neighbours[i] + "(" + why + ") ";
        }
        R.Ok(bad == "" && checkedN >= 30 && Drift == 0, "DATA.negative.neighboursPartialCardsOldOwnersAllRejectedZeroDrift", "checked=" + checkedN + " missing=" + missingN + " bad=" + bad + " " + Counters());
        R.Ok(Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0, "DATA.afterFullPoolEnumerationsCountersStillZero", Counters());

        // 旧 owner 仍持有
        R.Ok(RuleCore.StructuredTalentGrantOwnsForTest(Get("BL23")) && RuleCore.StructuredTalentGrantOwnsForTest(Get("BL36")) && RuleCore.StructuredGsc45OwnsTacticForTest(Get("GSC45"))
            && RuleCore.StructuredAtomOwnsSummonFixedForTest(Get("GOF61"), "strike") && RuleCore.StructuredPilotOwnsKeywordForTest(Get("SAU1"), "artifice"),
            "DATA.boundary.oldOwnersStillOwn.BL23/BL36(TalentGrant).GSC45.GOF61strike(atomv17).SAU1artifice(pilot)");
        R.Ok(RuleCore.StructuredChoiceCa100OwnsCardForTest(Get("EC52")) && RuleCore.StructuredChoiceCa100OwnsCardForTest(Get("GSC15")) && RuleCore.StructuredChoiceCa100OwnsCardForTest(Get("GSC27"))
            && RuleCore.StructuredChoiceCa100OwnsCardForTest(Get("GSC7")) && RuleCore.StructuredChoiceCa100OwnsCardForTest(Get("GSC70")),
            "DATA.boundary.D2aStillOwnsItsFiveCards");
        bool oursStealsD2a = false; foreach (var id in new[] { "EC52", "GSC15", "GSC7", "GSC27", "GSC70", "GSC45", "GOF61", "SAU1", "BL23", "BL36" }) if (RuleCore.StructuredChoiceDynOwnsCardForTest(Get(id))) oursStealsD2a = true;
        R.Ok(!oursStealsD2a, "DATA.boundary.newOwnerDoesNotClaimAnyOldOwnerCard");
        ResetMine();
        R.Ok(Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0, "DATA.resetClearsCounters", Counters());
    }

    // ==================================================================================================
    //  TRUTH：live truth 逐叶突变（自动矩阵）＋ 手工数组/行数/卡级/翻转/残值 负例
    // ==================================================================================================
    static void TruthReject(OwnerAssertReporter R, string id, string label, Action mutate, Action restore)
    {
        ResetMine(); bool owns = true; string det = "";
        mutate();
        try { owns = RuleCore.StructuredChoiceDynOwnsCardForTest(Get(id)); det = Counters(); }
        finally { restore(); }
        R.Ok(!owns && Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0, "TRUTH.rej." + id + "." + label + ".silentRejectZeroCountersZeroDrift", "owns=" + owns + " " + det);
        ResetMine();
    }
    static void TruthPassesButRuntimeDrift(OwnerAssertReporter R, string id, string label, Action mutate, Action restore)
    {
        // truth 合法（例如 fm 是另一个正整数 / isForEnemy=1 / 允许的筛选格改了值），但活运行期卡没跟着变 ⇒ 运行期投影必须抓到并拒认（只记 Drift，零执行）
        ResetMine(); bool owns = true; string det = "";
        mutate();
        try { owns = RuleCore.StructuredChoiceDynOwnsCardForTest(Get(id)); det = Counters(); }
        finally { restore(); }
        R.Ok(!owns && Drift >= 1 && Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0, "TRUTH.runtimeDriftCaught." + id + "." + label + ".rejectedWithDriftZeroExec", "owns=" + owns + " " + det);
        ResetMine();
    }

    static void SectionTruthDrift(OwnerAssertReporter R)
    {
        ResetMine();
        for (int i = 0; i < TargetIds.Length; i++)
        {
            string id = TargetIds[i];
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredChoiceDynOwnsCardForTest(Get(id)); });
            R.Ok(bad != null && bad.Count == 0, "TRUTH.matrix." + id + ".everyLeafMutationRejects", OwnerDriftMatrix.Join(bad, 6));
        }
        ResetMine();
        bool allOwned = true; for (int i = 0; i < TargetIds.Length; i++) if (!RuleCore.StructuredChoiceDynOwnsCardForTest(Get(TargetIds[i]))) allOwned = false;
        R.Ok(allOwned && Drift == 0 && Exec == 0, "TRUTH.matrix.restoredAllSixOwned.zeroDrift", Counters());

        // ── EC48（ca70 动态 · 12 叶）──
        var tc = CardAbilitiesTruth.Find(EC48); var ab = tc.abilities[0]; var lg = ab.logic[0]; var crit = lg.targetCriteria; var sm = lg.summon;
        int oTrigger = ab.trigger; ab.trigger = 1; TruthReject(R, EC48, "ability.trigger0to1", delegate { }, delegate { ab.trigger = oTrigger; });
        int oTV = ab.triggerValue; ab.triggerValue = 1; TruthReject(R, EC48, "ability.triggerValue0to1", delegate { }, delegate { ab.triggerValue = oTV; });
        int oPri = ab.priority; ab.priority = 1; TruthReject(R, EC48, "ability.priority0to1", delegate { }, delegate { ab.priority = oPri; });
        int oCtx = ab.abilityContext; ab.abilityContext = 50; TruthReject(R, EC48, "ability.abilityContext0to50", delegate { }, delegate { ab.abilityContext = oCtx; });
        int oRnd = ab.randomAbilityChoice; ab.randomAbilityChoice = 1; TruthReject(R, EC48, "ability.randomAbilityChoice0to1", delegate { }, delegate { ab.randomAbilityChoice = oRnd; });
        var oBoard = ab.boardCriteria; ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { triggerIf = 1, referenceValue = 1 }; TruthReject(R, EC48, "ability.boardCriteria.triggerIf1(闸)", delegate { }, delegate { ab.boardCriteria = oBoard; });
        var oAct = ab.actingCardCriteria; ab.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; TruthReject(R, EC48, "ability.actingCardCriteria非中性", delegate { }, delegate { ab.actingCardCriteria = oAct; });
        var oAbT = ab.targetCriteria; ab.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }; TruthReject(R, EC48, "ability.targetCriteria非中性", delegate { }, delegate { ab.targetCriteria = oAbT; });
        var oMulti = ab.multiCountCriteria; ab.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; TruthReject(R, EC48, "ability.multiCountCriteria非中性", delegate { }, delegate { ab.multiCountCriteria = oMulti; });
        int oCardType = tc.cardType; tc.cardType = 0; TruthReject(R, EC48, "card.cardType20to0(unit)", delegate { }, delegate { tc.cardType = oCardType; });
        int oHA = tc.hasActiveAbility; tc.hasActiveAbility = 1; TruthReject(R, EC48, "card.hasActiveAbility1", delegate { }, delegate { tc.hasActiveAbility = oHA; });
        int oHAlt = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; TruthReject(R, EC48, "card.hasAlternativeAbility1", delegate { }, delegate { tc.hasAlternativeAbility = oHAlt; });
        int oTgt = tc.targeted; tc.targeted = 1; TruthReject(R, EC48, "card.targeted1", delegate { }, delegate { tc.targeted = oTgt; });
        var oActive = tc.activeAbility; tc.activeAbility = new CardAbilitiesTruth.ActiveAbilityDto { manaCost = 1 }; TruthReject(R, EC48, "card.activeAbility载荷虽旗标0", delegate { }, delegate { tc.activeAbility = oActive; });
        var oAbis = tc.abilities; tc.abilities = new[] { ab, new CardAbilitiesTruth.AbilityDto { trigger = 0, logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 70 } } } }; TruthReject(R, EC48, "abilities.len2(extra)", delegate { }, delegate { tc.abilities = oAbis; });
        var oLogic = ab.logic; ab.logic = new[] { lg, new CardAbilitiesTruth.LogicDto { chosenAbility = 30 } }; TruthReject(R, EC48, "logic.appendSiblingCa30", delegate { }, delegate { ab.logic = oLogic; });
        int oCa = lg.chosenAbility; lg.chosenAbility = 30; TruthReject(R, EC48, "logic.chosenAbility30", delegate { }, delegate { lg.chosenAbility = oCa; });
        lg.chosenAbility = 72; TruthReject(R, EC48, "logic.chosenAbility72(只ca72取buff)", delegate { }, delegate { lg.chosenAbility = oCa; });
        lg.chosenAbility = 100; TruthReject(R, EC48, "logic.chosenAbility70to100(ca100不收cap14)", delegate { }, delegate { lg.chosenAbility = oCa; });
        int oPa = lg.playersAffected; lg.playersAffected = 10; TruthReject(R, EC48, "logic.playersAffected10(未审计残值)", delegate { }, delegate { lg.playersAffected = oPa; });
        int oFm = lg.furtherMultiplier; lg.furtherMultiplier = -1; TruthReject(R, EC48, "logic.furtherMultiplier-1", delegate { }, delegate { lg.furtherMultiplier = oFm; });
        int oChance = lg.chanceOfHappening; lg.chanceOfHappening = 1; TruthReject(R, EC48, "logic.chanceOfHappening1", delegate { }, delegate { lg.chanceOfHappening = oChance; });
        int oCheck = lg.checkIfCasterInPlay; lg.checkIfCasterInPlay = 1; TruthReject(R, EC48, "logic.checkIfCasterInPlay1", delegate { }, delegate { lg.checkIfCasterInPlay = oCheck; });
        var oMult = lg.multiplier; lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150 }; TruthReject(R, EC48, "logic.multiplier非any(targetsAffected150)", delegate { }, delegate { lg.multiplier = oMult; });

        // EC48 targetCriteria（真值活对象逐格改→还原）
        crit.selectFromChooseResolution = 1; TruthReject(R, EC48, "criteria.selectFromChooseResolution1", delegate { }, delegate { crit.selectFromChooseResolution = 0; });
        crit.conditionsFilter = 1; TruthReject(R, EC48, "criteria.conditionsFilter1(未消费)", delegate { }, delegate { crit.conditionsFilter = 0; });
        crit.excludeCondition = 1; TruthReject(R, EC48, "criteria.excludeCondition1(未消费)", delegate { }, delegate { crit.excludeCondition = 0; });
        crit.friendlyUnits = 0; TruthReject(R, EC48, "criteria.friendlyUnits0", delegate { }, delegate { crit.friendlyUnits = 1; });
        crit.maxTargets = 0; TruthReject(R, EC48, "criteria.maxTargets0", delegate { }, delegate { crit.maxTargets = 1; });
        crit.includeMinions = 0; TruthReject(R, EC48, "criteria.includeMinions0", delegate { }, delegate { crit.includeMinions = 1; });
        crit.targetsAffected = 20; TruthReject(R, EC48, "criteria.targetsAffected20(只收ta10)", delegate { }, delegate { crit.targetsAffected = 10; });
        crit.includeSpells = 1; TruthReject(R, EC48, "criteria.includeSpells1(未审计固定格)", delegate { }, delegate { crit.includeSpells = 0; });
        crit.enemyUnits = 1; TruthReject(R, EC48, "criteria.enemyUnits1(棋盘格未读)", delegate { }, delegate { crit.enemyUnits = 0; });
        crit.excludeEnemyHero = 1; TruthReject(R, EC48, "criteria.excludeEnemyHero1", delegate { }, delegate { crit.excludeEnemyHero = 0; });
        crit.targetSelectMethod = 1; TruthReject(R, EC48, "criteria.targetSelectMethod1", delegate { }, delegate { crit.targetSelectMethod = 0; });
        crit.playerTurn = 1; TruthReject(R, EC48, "criteria.playerTurn1(board自有)", delegate { }, delegate { crit.playerTurn = 0; });
        var oFsc = crit.filterSpecificCards; crit.filterSpecificCards = new[] { "EC33" }; TruthReject(R, EC48, "criteria.filterSpecificCards非空(白名单形未纳入)", delegate { }, delegate { crit.filterSpecificCards = oFsc; });
        var oExE = crit.excludeEnchantments; crit.excludeEnchantments = new[] { 1 }; TruthReject(R, EC48, "criteria.excludeEnchantments非空", delegate { }, delegate { crit.excludeEnchantments = oExE; });
        var oCount = crit.countCriteria; crit.countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10 }; TruthReject(R, EC48, "criteria.countCriteria非中性", delegate { }, delegate { crit.countCriteria = oCount; });

        // EC48 summon
        var oIds = sm.unitsToSummon; sm.unitsToSummon = new[] { "EC33" }; TruthReject(R, EC48, "summon.unitsToSummon非空[EC33]", delegate { }, delegate { sm.unitsToSummon = oIds; });
        int oEnemy = sm.isForEnemy; sm.isForEnemy = 2; TruthReject(R, EC48, "summon.isForEnemy2", delegate { }, delegate { sm.isForEnemy = oEnemy; });
        int oCap = sm.createAtPos; sm.createAtPos = 1; TruthReject(R, EC48, "summon.createAtPos1(不在{0,14})", delegate { }, delegate { sm.createAtPos = oCap; });
        int oMv = sm.moveToPos; sm.moveToPos = 1; TruthReject(R, EC48, "summon.moveToPos1(不在{0,14})", delegate { }, delegate { sm.moveToPos = oMv; });
        int oAll = sm.summonAllTargets; sm.summonAllTargets = 1; TruthReject(R, EC48, "summon.summonAllTargets1(整池全取)", delegate { }, delegate { sm.summonAllTargets = oAll; });
        int oChoose = sm.chooseCardInPlay; sm.chooseCardInPlay = 1; TruthReject(R, EC48, "summon.chooseCardInPlay1(支③)", delegate { }, delegate { sm.chooseCardInPlay = oChoose; });
        int oKeep = sm.keepEffects; sm.keepEffects = 1; TruthReject(R, EC48, "summon.keepEffects1", delegate { }, delegate { sm.keepEffects = oKeep; });
        int oCem = sm.shouldRemoveFromCemetery; sm.shouldRemoveFromCemetery = 1; TruthReject(R, EC48, "summon.shouldRemoveFromCemetery1", delegate { }, delegate { sm.shouldRemoveFromCemetery = oCem; });

        // EC48 残值
        var oDmg = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 2 }; TruthReject(R, EC48, "residue.damage非中性(非GOF48形)", delegate { }, delegate { lg.damage = oDmg; });
        var oBuff = lg.buff; lg.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; TruthReject(R, EC48, "residue.buff非中性(非GOF48形)", delegate { }, delegate { lg.buff = oBuff; });
        var oHeal = lg.heal; lg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; TruthReject(R, EC48, "residue.heal非中性", delegate { }, delegate { lg.heal = oHeal; });
        var oManaB = lg.manaBuff; lg.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; TruthReject(R, EC48, "residue.manaBuff非中性", delegate { }, delegate { lg.manaBuff = oManaB; });
        var oHandB = lg.handBuff; lg.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; TruthReject(R, EC48, "residue.handBuff非中性", delegate { }, delegate { lg.handBuff = oHandB; });

        // EC48 truth 合法但运行期没变的形状 ⇒ 必须 Drift 拒认
        sm.isForEnemy = 1; TruthPassesButRuntimeDrift(R, EC48, "summon.isForEnemy0to1(truth合法·runtime仍旧)", delegate { }, delegate { sm.isForEnemy = oEnemy; });
        ab.logic = new[] { lg, new CardAbilitiesTruth.LogicDto { chosenAbility = 70, targetCriteria = crit, summon = sm } }; TruthPassesButRuntimeDrift(R, EC48, "logic.appendDuplicateCa70Row(行数漂移)", delegate { }, delegate { ab.logic = oLogic; });
        int oSp = crit.spellType; crit.spellType = 1; TruthPassesButRuntimeDrift(R, EC48, "criteria.spellType0to1(允许筛选格·runtime旧)", delegate { }, delegate { crit.spellType = oSp; });
        int oCA = crit.chosenArmy; crit.chosenArmy = 121; TruthPassesButRuntimeDrift(R, EC48, "criteria.chosenArmy120to121(允许筛选格·runtime旧)", delegate { }, delegate { crit.chosenArmy = oCA; });
        int oTAF = crit.targetsAffected; crit.targetsAffected = 10; // 保持
        R.Ok(RuleCore.StructuredChoiceDynOwnsCardForTest(Get(EC48)) && Drift == 0, "TRUTH.EC48.restoredOwned", Counters());

        // ── GOF48（fm=8 + 休眠 damage/buff 残值成对）──
        var tg = CardAbilitiesTruth.Find(GOF48); var ag = tg.abilities[0]; var lgg = ag.logic[0]; var dg = lgg.damage; var bg = lgg.buff;
        R.Ok(dg != null && bg != null, "TRUTH.GOF48.fixtureHasDamageAndBuffResidue");
        if (dg != null && bg != null)
        {
            dg.minDamage = 4; TruthReject(R, GOF48, "residue.damage.min3to4", delegate { }, delegate { dg.minDamage = 3; });
            dg.maxDamage = 6; TruthReject(R, GOF48, "residue.damage.max5to6", delegate { }, delegate { dg.maxDamage = 5; });
            dg.damageType = 0; TruthReject(R, GOF48, "residue.damage.type5to0", delegate { }, delegate { dg.damageType = 5; });
            dg.valueOptions = 0; TruthReject(R, GOF48, "residue.damage.valueOptions8to0", delegate { }, delegate { dg.valueOptions = 8; });
            bg.trait = 931; TruthReject(R, GOF48, "residue.buff.trait930to931", delegate { }, delegate { bg.trait = 930; });
            bg.buffType = 1; TruthReject(R, GOF48, "residue.buff.buffType3to1", delegate { }, delegate { bg.buffType = 3; });
            int oTraitV = bg.traitValue; bg.traitValue = 1; TruthReject(R, GOF48, "residue.buff.traitValue0to1", delegate { }, delegate { bg.traitValue = oTraitV; });
            int oMAtk = bg.meleeAttackChange; bg.meleeAttackChange = 1; TruthReject(R, GOF48, "residue.buff.meleeAttack+1(非纯trait)", delegate { }, delegate { bg.meleeAttackChange = oMAtk; });
            string oEN = bg.effectName; bg.effectName = "x"; TruthReject(R, GOF48, "residue.buff.effectName非空", delegate { }, delegate { bg.effectName = oEN; });
            int oUET = bg.untilEndOfTurn; bg.untilEndOfTurn = 1; TruthReject(R, GOF48, "residue.buff.untilEndOfTurn1", delegate { }, delegate { bg.untilEndOfTurn = oUET; });
            var oPPtr = bg.enchantment; bg.enchantment = new CardAbilitiesTruth.PPtrDto { m_FileID = 1, m_PathID = 2 }; TruthReject(R, GOF48, "residue.buff.enchantment非空", delegate { }, delegate { bg.enchantment = oPPtr; });
            var oDG = lgg.damage; lgg.damage = new CardAbilitiesTruth.DamageDto(); TruthReject(R, GOF48, "residue.damage中性而buff仍GOF48(不成对)", delegate { }, delegate { lgg.damage = oDG; });
            var oBG = lgg.buff; lgg.buff = new CardAbilitiesTruth.BuffDto(); TruthReject(R, GOF48, "residue.buff中性而damage仍GOF48(不成对)", delegate { }, delegate { lgg.buff = oBG; });
            var oHG = lgg.heal; lgg.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; TruthReject(R, GOF48, "residue.heal非中性", delegate { }, delegate { lgg.heal = oHG; });
            // fm 的 truth 合法变异（8→9）由自动矩阵覆盖；这里再钉 truth 负向与 runtime 投影
            int oFmG = lgg.furtherMultiplier; lgg.furtherMultiplier = -1; TruthReject(R, GOF48, "logic.furtherMultiplier-1", delegate { }, delegate { lgg.furtherMultiplier = oFmG; });
            var oMultG = lgg.multiplier; lgg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; TruthReject(R, GOF48, "logic.multiplier非any", delegate { }, delegate { lgg.multiplier = oMultG; });
            var oSumG = lgg.summon; lgg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF79" } }; TruthReject(R, GOF48, "summon.unitsToSummon非空[GOF79]", delegate { }, delegate { lgg.summon = oSumG; });
            lgg.summon = new CardAbilitiesTruth.SummonDto { createAtPos = 14 }; TruthPassesButRuntimeDrift(R, GOF48, "summon.createAtPos0to14(truth合法·runtime旧)", delegate { }, delegate { lgg.summon = oSumG; });
        }

        // ── TL53（ca100 动态 · fm=1 × 3 行 · 残值全中性）──
        var t5 = CardAbilitiesTruth.Find(TL53); var a5 = t5.abilities[0]; var l5 = a5.logic[0]; var c5 = l5.targetCriteria;
        int oCa5 = l5.chosenAbility; l5.chosenAbility = 30; TruthReject(R, TL53, "logic.chosenAbility30", delegate { }, delegate { l5.chosenAbility = oCa5; });
        l5.chosenAbility = 70; TruthPassesButRuntimeDrift(R, TL53, "logic.chosenAbility100to70(truth合法ca70·runtime旧)", delegate { }, delegate { l5.chosenAbility = oCa5; });
        int oPa5 = l5.playersAffected; l5.playersAffected = 10; TruthReject(R, TL53, "logic.playersAffected10", delegate { }, delegate { l5.playersAffected = oPa5; });
        int oFm5 = l5.furtherMultiplier; l5.furtherMultiplier = -1; TruthReject(R, TL53, "logic.furtherMultiplier-1", delegate { }, delegate { l5.furtherMultiplier = oFm5; });
        int oCh5 = l5.chanceOfHappening; l5.chanceOfHappening = 1; TruthReject(R, TL53, "logic.chanceOfHappening1", delegate { }, delegate { l5.chanceOfHappening = oCh5; });
        int oCk5 = l5.checkIfCasterInPlay; l5.checkIfCasterInPlay = 1; TruthReject(R, TL53, "logic.checkIfCasterInPlay1", delegate { }, delegate { l5.checkIfCasterInPlay = oCk5; });
        var oMu5 = l5.multiplier; l5.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150 }; TruthReject(R, TL53, "logic.multiplier非any", delegate { }, delegate { l5.multiplier = oMu5; });
        var oSu5 = l5.summon; l5.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "TL67" } }; TruthReject(R, TL53, "summon.unitsToSummon非空[TL67]", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { createAtPos = 1 }; TruthReject(R, TL53, "summon.createAtPos1(ca100只收0)", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { createAtPos = 14 }; TruthReject(R, TL53, "summon.createAtPos14(ca100只收0)", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { moveToPos = 14 }; TruthReject(R, TL53, "summon.moveToPos14(ca100只收0)", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { isForEnemy = 2 }; TruthReject(R, TL53, "summon.isForEnemy2", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { isForEnemy = 1 }; TruthPassesButRuntimeDrift(R, TL53, "summon.isForEnemy1(truth合法·runtime旧)", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { summonAllTargets = 1 }; TruthReject(R, TL53, "summon.summonAllTargets1", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { chooseCardInPlay = 1 }; TruthReject(R, TL53, "summon.chooseCardInPlay1", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { keepEffects = 1 }; TruthReject(R, TL53, "summon.keepEffects1", delegate { }, delegate { l5.summon = oSu5; });
        l5.summon = new CardAbilitiesTruth.SummonDto { shouldRemoveFromCemetery = 1 }; TruthReject(R, TL53, "summon.shouldRemoveFromCemetery1", delegate { }, delegate { l5.summon = oSu5; });
        var oD5 = l5.damage; l5.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1 }; TruthReject(R, TL53, "residue.damage非中性", delegate { }, delegate { l5.damage = oD5; });
        var oB5 = l5.buff; l5.buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; TruthReject(R, TL53, "residue.buff非中性", delegate { }, delegate { l5.buff = oB5; });
        var oH5 = l5.heal; l5.heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; TruthReject(R, TL53, "residue.heal非中性", delegate { }, delegate { l5.heal = oH5; });
        var oMb5 = l5.manaBuff; l5.manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; TruthReject(R, TL53, "residue.manaBuff非中性", delegate { }, delegate { l5.manaBuff = oMb5; });
        var oHb5 = l5.handBuff; l5.handBuff = new CardAbilitiesTruth.HandBuffDto { playersAffected = 10 }; TruthReject(R, TL53, "residue.handBuff非中性", delegate { }, delegate { l5.handBuff = oHb5; });
        c5.selectFromChooseResolution = 1; TruthReject(R, TL53, "criteria.selectFromChooseResolution1", delegate { }, delegate { c5.selectFromChooseResolution = 0; });
        c5.conditionsFilter = 1; TruthReject(R, TL53, "criteria.conditionsFilter1", delegate { }, delegate { c5.conditionsFilter = 0; });
        c5.friendlyUnits = 0; TruthReject(R, TL53, "criteria.friendlyUnits0", delegate { }, delegate { c5.friendlyUnits = 1; });
        c5.includeMinions = 0; TruthReject(R, TL53, "criteria.includeMinions0", delegate { }, delegate { c5.includeMinions = 1; });
        c5.maxTargets = 0; TruthReject(R, TL53, "criteria.maxTargets0", delegate { }, delegate { c5.maxTargets = 1; });
        c5.targetsAffected = 20; TruthReject(R, TL53, "criteria.targetsAffected20", delegate { }, delegate { c5.targetsAffected = 10; });
        var oFsc5 = c5.filterSpecificCards; c5.filterSpecificCards = new[] { "TL67" }; TruthReject(R, TL53, "criteria.filterSpecificCards非空", delegate { }, delegate { c5.filterSpecificCards = oFsc5; });
        int oTr5 = c5.traitsFilter; c5.traitsFilter = 0; TruthPassesButRuntimeDrift(R, TL53, "criteria.traitsFilter650to0(允许筛选格·runtime旧)", delegate { }, delegate { c5.traitsFilter = oTr5; });
        int oArm5 = c5.chosenArmy; c5.chosenArmy = 20; TruthPassesButRuntimeDrift(R, TL53, "criteria.chosenArmy60to20(允许筛选格·runtime旧)", delegate { }, delegate { c5.chosenArmy = oArm5; });
        int oTg5 = t5.targeted; t5.targeted = 1; TruthReject(R, TL53, "card.targeted1", delegate { }, delegate { t5.targeted = oTg5; });
        int oType5 = t5.cardType; t5.cardType = 0; TruthReject(R, TL53, "card.cardType20to0", delegate { }, delegate { t5.cardType = oType5; });

        // ── GSC52：ca70→ca100 的 truth 合法但运行期仍旧 ⇒ Drift ──
        var t52 = CardAbilitiesTruth.Find(GSC52); var a52 = t52.abilities[0]; var l52 = a52.logic[0];
        int oCa52 = l52.chosenAbility; l52.chosenAbility = 100; TruthPassesButRuntimeDrift(R, GSC52, "logic.chosenAbility70to100(truth合法ca100空summon·runtime旧)", delegate { }, delegate { l52.chosenAbility = oCa52; });
        var oSu52 = l52.summon; l52.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GSC7" } }; TruthReject(R, GSC52, "summon.unitsToSummon[GSC7](原为缺席)", delegate { }, delegate { l52.summon = oSu52; });
        var oSu72 = CardAbilitiesTruth.Find(TL72).abilities[0].logic[0].summon; CardAbilitiesTruth.Find(TL72).abilities[0].logic[0].summon = new CardAbilitiesTruth.SummonDto { createAtPos = 3 }; TruthReject(R, TL72, "summon.createAtPos3(不在{0,14})", delegate { }, delegate { CardAbilitiesTruth.Find(TL72).abilities[0].logic[0].summon = oSu72; });
        ResetMine();
        R.Ok(allOwnedAfterRestore() && Drift == 0 && Exec == 0, "TRUTH.manualAllRestored.sixOwnedZeroDriftZeroExec", Counters());
    }
    static bool allOwnedAfterRestore() { for (int i = 0; i < TargetIds.Length; i++) if (!RuleCore.StructuredChoiceDynOwnsCardForTest(Get(TargetIds[i]))) return false; return true; }

    // ==================================================================================================
    //  NEG：truth 篡改后走生产入口 ⇒ 本 owner 拒认、零计数、零状态、零 RNG（整卡回落旧路，不半执行）
    // ==================================================================================================
    static void NegCase(OwnerAssertReporter R, string id, int seed, string label, Action mutate, Action restore, bool expectRuntimeDrift)
    {
        ResetMine();
        ResetAllCounters();
        var ctx = Ready(seed); ClearHandsDiscards(ctx); ctx.Players[0].Energy = 20; ctx.Players[0].MaxEnergy = 20;
        FillRandom(ctx, 0);
        int ri0 = ctx.RandomNumbersIndex;
        int h0 = ctx.Players[0].Hand.Count, h1 = ctx.Players[1].Hand.Count, d0 = ctx.Players[0].Discard.Count, d1 = ctx.Players[1].Discard.Count, deck0 = ctx.Players[0].Deck.Count, deck1 = ctx.Players[1].Deck.Count;
        OldKit ok0 = OldNow();
        mutate();
        int fired = -9; bool claimed = true; string err = "";
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(id), null, out fired); }
        catch (Exception e) { err = e.GetType().Name + ":" + e.Message; }
        finally { restore(); }
        OldKit ok1 = OldNow();
        bool driftOk = expectRuntimeDrift ? (Drift >= 1) : (Drift == 0);
        bool ok = err == "" && !claimed && fired == 0 && Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && driftOk
            && ctx.RandomNumbersIndex == ri0 && ctx.Players[0].Hand.Count == h0 && ctx.Players[1].Hand.Count == h1
            && ctx.Players[0].Discard.Count == d0 && ctx.Players[1].Discard.Count == d1 && ctx.Players[0].Deck.Count == deck0 && ctx.Players[1].Deck.Count == deck1
            && NonWarlordUnits(ctx, 0) == 0 && NonWarlordUnits(ctx, 1) == 0 && ctx.Players[0].Energy == 20 && OldSame(ok0, ok1);
        R.Ok(ok, "NEG." + id + "." + label + ".declinedZeroCountersZeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " err=" + err + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " units=" + NonWarlordUnits(ctx, 0) + "/" + NonWarlordUnits(ctx, 1) + " " + Counters() + " oldΔ=" + (!OldSame(ok0, ok1) ? OldText(ok1) : "0"));
        ResetAllCounters();
    }

    static void SectionNegativeBehavior(OwnerAssertReporter R)
    {
        // EC48 (ca70)
        var tE = CardAbilitiesTruth.Find(EC48); var aE = tE.abilities[0]; var lE = aE.logic[0]; var cE = lE.targetCriteria; var sE = lE.summon;
        int seed = 534400;
        var oIdsE = sE.unitsToSummon; sE.unitsToSummon = new[] { "EC33" }; NegCase(R, EC48, seed++, "unitsToSummon[EC33]", delegate { }, delegate { sE.unitsToSummon = oIdsE; }, false);
        int oAllE = sE.summonAllTargets; sE.summonAllTargets = 1; NegCase(R, EC48, seed++, "summonAllTargets1", delegate { }, delegate { sE.summonAllTargets = oAllE; }, false);
        int oChE = sE.chooseCardInPlay; sE.chooseCardInPlay = 1; NegCase(R, EC48, seed++, "chooseCardInPlay1", delegate { }, delegate { sE.chooseCardInPlay = oChE; }, false);
        int oFmE = lE.furtherMultiplier; lE.furtherMultiplier = -1; NegCase(R, EC48, seed++, "furtherMultiplier-1", delegate { }, delegate { lE.furtherMultiplier = oFmE; }, false);
        var oMuE = lE.multiplier; lE.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150 }; NegCase(R, EC48, seed++, "multiplierTa150", delegate { }, delegate { lE.multiplier = oMuE; }, false);
        cE.selectFromChooseResolution = 1; NegCase(R, EC48, seed++, "selectFromChooseResolution1", delegate { }, delegate { cE.selectFromChooseResolution = 0; }, false);
        cE.conditionsFilter = 100; NegCase(R, EC48, seed++, "conditionsFilter100", delegate { }, delegate { cE.conditionsFilter = 0; }, false);
        int oChanceE = lE.chanceOfHappening; lE.chanceOfHappening = 1; NegCase(R, EC48, seed++, "chanceOfHappening1", delegate { }, delegate { lE.chanceOfHappening = oChanceE; }, false);
        int oEnE = sE.isForEnemy; sE.isForEnemy = 2; NegCase(R, EC48, seed++, "isForEnemy2", delegate { }, delegate { sE.isForEnemy = oEnE; }, false);
        int oPaE = lE.playersAffected; lE.playersAffected = 10; NegCase(R, EC48, seed++, "playersAffected10", delegate { }, delegate { lE.playersAffected = oPaE; }, false);
        int oCapE = sE.createAtPos; sE.createAtPos = 1; NegCase(R, EC48, seed++, "createAtPos1", delegate { }, delegate { sE.createAtPos = oCapE; }, false);
        int oTrE = aE.trigger; aE.trigger = 580; NegCase(R, EC48, seed++, "trigger0to580", delegate { }, delegate { aE.trigger = oTrE; }, false);
        cE.friendlyUnits = 0; NegCase(R, EC48, seed++, "criteria.friendlyUnits0", delegate { }, delegate { cE.friendlyUnits = 1; }, false);
        cE.includeMinions = 0; NegCase(R, EC48, seed++, "criteria.includeMinions0", delegate { }, delegate { cE.includeMinions = 1; }, false);
        var oLogicE = aE.logic; aE.logic = new[] { lE, new CardAbilitiesTruth.LogicDto { chosenAbility = 30 } }; NegCase(R, EC48, seed++, "appendCa30Row", delegate { }, delegate { aE.logic = oLogicE; }, false);
        aE.logic = new[] { lE, new CardAbilitiesTruth.LogicDto { chosenAbility = 70, targetCriteria = cE, summon = sE } }; NegCase(R, EC48, seed++, "appendDuplicateCa70Row(runtimeProjection)", delegate { }, delegate { aE.logic = oLogicE; }, true);
        int oArmE = cE.chosenArmy; cE.chosenArmy = 121; NegCase(R, EC48, seed++, "chosenArmy120to121(truthOK·runtimeDrift)", delegate { }, delegate { cE.chosenArmy = oArmE; }, true);

        // GSC52 (ca70, summon缺席)
        var t52 = CardAbilitiesTruth.Find(GSC52); var a52 = t52.abilities[0]; var l52 = a52.logic[0]; var c52 = l52.targetCriteria;
        var oSu52 = l52.summon; l52.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GSC7" } }; NegCase(R, GSC52, seed++, "summon.unitsToSummon[GSC7]", delegate { }, delegate { l52.summon = oSu52; }, false);
        l52.summon = new CardAbilitiesTruth.SummonDto { summonAllTargets = 1 }; NegCase(R, GSC52, seed++, "summon.summonAllTargets1", delegate { }, delegate { l52.summon = oSu52; }, false);
        var oFsc52 = c52.filterSpecificCards; c52.filterSpecificCards = new[] { "GSC7" }; NegCase(R, GSC52, seed++, "criteria.filterSpecificCards[GSC7]", delegate { }, delegate { c52.filterSpecificCards = oFsc52; }, false);
        int oCa52 = l52.chosenAbility; l52.chosenAbility = 100; NegCase(R, GSC52, seed++, "chosenAbility70to100(truthOK·runtimeDrift)", delegate { }, delegate { l52.chosenAbility = oCa52; }, true);

        // GOF48 (ca70 fm8 + 残值)
        var tG = CardAbilitiesTruth.Find(GOF48); var aG = tG.abilities[0]; var lG = aG.logic[0]; var dG = lG.damage; var bG = lG.buff;
        dG.minDamage = 4; NegCase(R, GOF48, seed++, "residue.damage.min3to4", delegate { }, delegate { dG.minDamage = 3; }, false);
        bG.trait = 931; NegCase(R, GOF48, seed++, "residue.buff.trait930to931", delegate { }, delegate { bG.trait = 930; }, false);
        var oSuG = lG.summon; lG.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF79" } }; NegCase(R, GOF48, seed++, "summon.unitsToSummon[GOF79]", delegate { }, delegate { lG.summon = oSuG; }, false);
        int oFmG = lG.furtherMultiplier; lG.furtherMultiplier = -1; NegCase(R, GOF48, seed++, "furtherMultiplier-1", delegate { }, delegate { lG.furtherMultiplier = oFmG; }, false);

        // TL53 (ca100 fm1 ×3)
        var t5 = CardAbilitiesTruth.Find(TL53); var a5 = t5.abilities[0]; var l5 = a5.logic[0]; var c5 = l5.targetCriteria;
        int oFm5 = l5.furtherMultiplier; l5.furtherMultiplier = -1; NegCase(R, TL53, seed++, "furtherMultiplier-1", delegate { }, delegate { l5.furtherMultiplier = oFm5; }, false);
        var oD5 = l5.damage; l5.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1 }; NegCase(R, TL53, seed++, "residue.damage.min1", delegate { }, delegate { l5.damage = oD5; }, false);
        var oSu5 = l5.summon; l5.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "TL67" } }; NegCase(R, TL53, seed++, "summon.unitsToSummon[TL67]", delegate { }, delegate { l5.summon = oSu5; }, false);
        l5.summon = new CardAbilitiesTruth.SummonDto { summonAllTargets = 1 }; NegCase(R, TL53, seed++, "summonAllTargets1", delegate { }, delegate { l5.summon = oSu5; }, false);
        l5.summon = new CardAbilitiesTruth.SummonDto { chooseCardInPlay = 1 }; NegCase(R, TL53, seed++, "chooseCardInPlay1", delegate { }, delegate { l5.summon = oSu5; }, false);
        l5.summon = new CardAbilitiesTruth.SummonDto { createAtPos = 1 }; NegCase(R, TL53, seed++, "createAtPos1", delegate { }, delegate { l5.summon = oSu5; }, false);
        int oCa5 = l5.chosenAbility; l5.chosenAbility = 30; NegCase(R, TL53, seed++, "chosenAbility30", delegate { }, delegate { l5.chosenAbility = oCa5; }, false);
        int oTr5 = c5.traitsFilter; c5.traitsFilter = 0; NegCase(R, TL53, seed++, "traitsFilter650to0(truthOK·runtimeDrift)", delegate { }, delegate { c5.traitsFilter = oTr5; }, true);
        l5.chosenAbility = 70; NegCase(R, TL53, seed++, "chosenAbility100to70(truthOK·runtimeDrift)", delegate { }, delegate { l5.chosenAbility = oCa5; }, true);
        l5.furtherMultiplier = 2; NegCase(R, TL53, seed++, "furtherMultiplier1to2(truthOK·runtimeDrift)", delegate { }, delegate { l5.furtherMultiplier = oFm5; }, true);
        ResetAllCounters();
    }

    // ==================================================================================================
    //  DRIFT（运行期投影）：truth 通过但 runtime 行/载荷/轮数/准则漂移 ⇒ kit.Drift + 拒认；恢复后仍认领
    // ==================================================================================================
    static void DriftMut(OwnerAssertReporter R, string label, CardDef card, Action mutate, Action restore)
    {
        ResetMine(); bool owns = true; string det = "";
        mutate();
        try { owns = RuleCore.StructuredChoiceDynOwnsCardForTest(card); det = Counters(); }
        finally { restore(); }
        R.Ok(!owns && Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift >= 1, "DRIFT.runtime." + label + ".rejectedWithDriftCounter", "owns=" + owns + " " + det);
        ResetMine();
        R.Ok(RuleCore.StructuredChoiceDynOwnsCardForTest(card) && Drift == 0, "DRIFT.runtime." + label + ".restoredOwnsAgain");
        ResetMine();
    }
    static void SectionRuntimeDrift(OwnerAssertReporter R)
    {
        var ec = Get(EC48); var gf = Get(GOF48); var g52 = Get(GSC52); var sau = Get(SAU50); var tl53 = Get(TL53); var tl72 = Get(TL72);

        int c0 = ec.TriggerAbilityIndices[0].Ca; DriftMut(R, "EC48.triggerRows[0].Ca70to100", ec, delegate { ec.TriggerAbilityIndices[0].Ca = 100; }, delegate { ec.TriggerAbilityIndices[0].Ca = c0; });
        int l1 = ec.TriggerAbilityIndices[1].Lg; DriftMut(R, "EC48.triggerRows[1].Lg1to2", ec, delegate { ec.TriggerAbilityIndices[1].Lg = 2; }, delegate { ec.TriggerAbilityIndices[1].Lg = l1; });
        int t0 = ec.TriggerAbilityIndices[0].Trigger; DriftMut(R, "EC48.triggerRows[0].Trigger0to580", ec, delegate { ec.TriggerAbilityIndices[0].Trigger = 580; }, delegate { ec.TriggerAbilityIndices[0].Trigger = t0; });
        int p1 = ec.TriggerAbilityIndices[2].Pa; DriftMut(R, "EC48.triggerRows[2].Pa0to10", ec, delegate { ec.TriggerAbilityIndices[2].Pa = 10; }, delegate { ec.TriggerAbilityIndices[2].Pa = p1; });
        int e0 = ec.AbilitySummons[0].IsForEnemy; DriftMut(R, "EC48.summon[0].IsForEnemy0to1", ec, delegate { ec.AbilitySummons[0].IsForEnemy = 1; }, delegate { ec.AbilitySummons[0].IsForEnemy = e0; });
        int cap0 = ec.AbilitySummons[0].CreateAtPos; DriftMut(R, "EC48.summon[0].CreateAtPos14to0", ec, delegate { ec.AbilitySummons[0].CreateAtPos = 0; }, delegate { ec.AbilitySummons[0].CreateAtPos = cap0; });
        int mv2 = ec.AbilitySummons[2].MoveToPos; DriftMut(R, "EC48.summon[2].MoveToPos14to0", ec, delegate { ec.AbilitySummons[2].MoveToPos = 0; }, delegate { ec.AbilitySummons[2].MoveToPos = mv2; });
        var id1 = ec.AbilitySummons[1].UnitsToSummon; DriftMut(R, "EC48.summon[1].UnitsToSummon[]to[EC33]", ec, delegate { ec.AbilitySummons[1].UnitsToSummon = new[] { "EC33" }; }, delegate { ec.AbilitySummons[1].UnitsToSummon = id1; });
        int all1 = ec.AbilitySummons[1].SummonAllTargets; DriftMut(R, "EC48.summon[1].SummonAllTargets0to1", ec, delegate { ec.AbilitySummons[1].SummonAllTargets = 1; }, delegate { ec.AbilitySummons[1].SummonAllTargets = all1; });
        int cho1 = ec.AbilitySummons[1].ChooseCardInPlay; DriftMut(R, "EC48.summon[1].ChooseCardInPlay0to1", ec, delegate { ec.AbilitySummons[1].ChooseCardInPlay = 1; }, delegate { ec.AbilitySummons[1].ChooseCardInPlay = cho1; });
        var cr0 = ec.AbilityTargetCriteriaAt(0, 0);
        int arm = cr0.ChosenArmy; DriftMut(R, "EC48.targetCriteria(0,0).ChosenArmy120to90", ec, delegate { cr0.ChosenArmy = 90; }, delegate { cr0.ChosenArmy = arm; });
        int kw = cr0.KeywordFilter; DriftMut(R, "EC48.targetCriteria(0,0).KeywordFilter40to0", ec, delegate { cr0.KeywordFilter = 0; }, delegate { cr0.KeywordFilter = kw; });
        int mf = cr0.ManaCostFilter; DriftMut(R, "EC48.targetCriteria(0,0).ManaCostFilter5to4", ec, delegate { cr0.ManaCostFilter = 4; }, delegate { cr0.ManaCostFilter = mf; });
        int mo = cr0.ManaCostFilterOption; DriftMut(R, "EC48.targetCriteria(0,0).ManaCostFilterOption3to1", ec, delegate { cr0.ManaCostFilterOption = 1; }, delegate { cr0.ManaCostFilterOption = mo; });
        int ta0 = cr0.TargetsAffected; DriftMut(R, "EC48.targetCriteria(0,0).TargetsAffected10to20", ec, delegate { cr0.TargetsAffected = 20; }, delegate { cr0.TargetsAffected = ta0; });
        int fu0 = cr0.FriendlyUnits; DriftMut(R, "EC48.targetCriteria(0,0).FriendlyUnits1to0", ec, delegate { cr0.FriendlyUnits = 0; }, delegate { cr0.FriendlyUnits = fu0; });
        int mx0 = cr0.MaxTargets; DriftMut(R, "EC48.targetCriteria(0,0).MaxTargets1to0", ec, delegate { cr0.MaxTargets = 0; }, delegate { cr0.MaxTargets = mx0; });
        int im0 = cr0.IncludeMinions; DriftMut(R, "EC48.targetCriteria(0,0).IncludeMinions1to0", ec, delegate { cr0.IncludeMinions = 0; }, delegate { cr0.IncludeMinions = im0; });
        int sf0 = cr0.SelectFromChooseResolution; DriftMut(R, "EC48.targetCriteria(0,0).SelectFromChooseResolution0to1", ec, delegate { cr0.SelectFromChooseResolution = 1; }, delegate { cr0.SelectFromChooseResolution = sf0; });
        int tr0 = cr0.TraitsFilter; DriftMut(R, "EC48.targetCriteria(0,0).TraitsFilter0to650", ec, delegate { cr0.TraitsFilter = 650; }, delegate { cr0.TraitsFilter = tr0; });
        var cr2 = ec.AbilityTargetCriteriaAt(0, 2); int af2 = cr2.ArmyFilter; DriftMut(R, "EC48.targetCriteria(0,2).ArmyFilter1to2", ec, delegate { cr2.ArmyFilter = 2; }, delegate { cr2.ArmyFilter = af2; });
        var ecAt = ec.AbilityTargets[0]; int fmE = ecAt.FurtherMultiplier[0]; DriftMut(R, "EC48.abilityMultipliers.fm[0]0to1", ec, delegate { ecAt.FurtherMultiplier[0] = 1; }, delegate { ecAt.FurtherMultiplier[0] = fmE; });
        int taE = ecAt.TargetsAffected[1]; DriftMut(R, "EC48.abilityTargets.ta[1]10to20", ec, delegate { ecAt.TargetsAffected[1] = 20; }, delegate { ecAt.TargetsAffected[1] = taE; });

        int capG = gf.AbilitySummons[0].CreateAtPos; DriftMut(R, "GOF48.summon[0].CreateAtPos0to14", gf, delegate { gf.AbilitySummons[0].CreateAtPos = 14; }, delegate { gf.AbilitySummons[0].CreateAtPos = capG; });
        int mvG = gf.AbilitySummons[0].MoveToPos; DriftMut(R, "GOF48.summon[0].MoveToPos0to14", gf, delegate { gf.AbilitySummons[0].MoveToPos = 14; }, delegate { gf.AbilitySummons[0].MoveToPos = mvG; });
        var crG = gf.AbilityTargetCriteriaAt(0, 0); int mfG = crG.ManaCostFilter; DriftMut(R, "GOF48.targetCriteria(0,0).ManaCostFilter4to5", gf, delegate { crG.ManaCostFilter = 5; }, delegate { crG.ManaCostFilter = mfG; });
        int afG = crG.ArmyFilter; DriftMut(R, "GOF48.targetCriteria(0,0).ArmyFilter1to2", gf, delegate { crG.ArmyFilter = 2; }, delegate { crG.ArmyFilter = afG; });
        int trG = crG.TraitsFilter; DriftMut(R, "GOF48.targetCriteria(0,0).TraitsFilter0to650", gf, delegate { crG.TraitsFilter = 650; }, delegate { crG.TraitsFilter = trG; });
        var gfAt = gf.AbilityTargets[0]; int fmG = gfAt.FurtherMultiplier[0]; DriftMut(R, "GOF48.abilityMultipliers.fm[0]8to9", gf, delegate { gfAt.FurtherMultiplier[0] = 9; }, delegate { gfAt.FurtherMultiplier[0] = fmG; });
        DriftMut(R, "GOF48.abilityMultipliers.fm[0]8to0", gf, delegate { gfAt.FurtherMultiplier[0] = 0; }, delegate { gfAt.FurtherMultiplier[0] = fmG; });

        int c5 = tl53.TriggerAbilityIndices[0].Ca; DriftMut(R, "TL53.triggerRows[0].Ca100to70", tl53, delegate { tl53.TriggerAbilityIndices[0].Ca = 70; }, delegate { tl53.TriggerAbilityIndices[0].Ca = c5; });
        int e5 = tl53.AbilitySummons[0].IsForEnemy; DriftMut(R, "TL53.summon[0].IsForEnemy0to1", tl53, delegate { tl53.AbilitySummons[0].IsForEnemy = 1; }, delegate { tl53.AbilitySummons[0].IsForEnemy = e5; });
        int cap5 = tl53.AbilitySummons[0].CreateAtPos; DriftMut(R, "TL53.summon[0].CreateAtPos0to14", tl53, delegate { tl53.AbilitySummons[0].CreateAtPos = 14; }, delegate { tl53.AbilitySummons[0].CreateAtPos = cap5; });
        var id5 = tl53.AbilitySummons[2].UnitsToSummon; DriftMut(R, "TL53.summon[2].UnitsToSummon[]to[TL67]", tl53, delegate { tl53.AbilitySummons[2].UnitsToSummon = new[] { "TL67" }; }, delegate { tl53.AbilitySummons[2].UnitsToSummon = id5; });
        var cr5 = tl53.AbilityTargetCriteriaAt(0, 0); int tr5 = cr5.TraitsFilter; DriftMut(R, "TL53.targetCriteria(0,0).TraitsFilter650to0", tl53, delegate { cr5.TraitsFilter = 0; }, delegate { cr5.TraitsFilter = tr5; });
        int arm5 = cr5.ChosenArmy; DriftMut(R, "TL53.targetCriteria(0,0).ChosenArmy60to20", tl53, delegate { cr5.ChosenArmy = 20; }, delegate { cr5.ChosenArmy = arm5; });
        int sf5 = cr5.SelectFromChooseResolution; DriftMut(R, "TL53.targetCriteria(0,0).SelectFromChooseResolution0to1", tl53, delegate { cr5.SelectFromChooseResolution = 1; }, delegate { cr5.SelectFromChooseResolution = sf5; });
        var cr51 = tl53.AbilityTargetCriteriaAt(0, 1); int fu51 = cr51.FriendlyUnits; DriftMut(R, "TL53.targetCriteria(0,1).FriendlyUnits1to0", tl53, delegate { cr51.FriendlyUnits = 0; }, delegate { cr51.FriendlyUnits = fu51; });
        var tlAt = tl53.AbilityTargets[0]; int fm5 = tlAt.FurtherMultiplier[1]; DriftMut(R, "TL53.abilityMultipliers.fm[1]1to2", tl53, delegate { tlAt.FurtherMultiplier[1] = 2; }, delegate { tlAt.FurtherMultiplier[1] = fm5; });
        DriftMut(R, "TL53.abilityMultipliers.fm[1]1to0", tl53, delegate { tlAt.FurtherMultiplier[1] = 0; }, delegate { tlAt.FurtherMultiplier[1] = fm5; });

        // 合成漂移卡
        ResetMine();
        var fake = new CardDef("EC48", "Carnival of Excess", "tactic", "", "common", "EmperorsChildren", 7, 0, 0, 0);
        bool fakeOwns = RuleCore.StructuredChoiceDynOwnsCardForTest(fake);
        R.Ok(!fakeOwns && Drift >= 1 && Exec == 0 && Rows == 0 && Summoned == 0, "DRIFT.runtime.fakeCardDefNoPayload.rejectedWithDrift", "owns=" + fakeOwns + " " + Counters());
        ResetMine();
        var fakeWrongName = new CardDef("EC48", "Carnival of Excess X", "tactic", "", "common", "EmperorsChildren", 7, 0, 0, 0);
        R.Ok(!RuleCore.StructuredChoiceDynOwnsCardForTest(fakeWrongName) && Drift >= 1 && Exec == 0, "DRIFT.runtime.fakeCardDefWrongName.rejectedWithDrift", Counters());
        ResetMine();
        var fakeUnknown = new CardDef("B534_FAKE_UNKNOWN", "Unknown", "tactic", "", "common", "Test", 1, 0, 0, 0);
        R.Ok(!RuleCore.StructuredChoiceDynOwnsCardForTest(fakeUnknown) && Drift == 0 && Exec == 0, "DRIFT.runtime.fakeUnknownIdSilentNoDrift", Counters());
        ResetMine();
        R.Ok(allOwnedAfterRestore() && Drift == 0, "DRIFT.runtime.allRestoredSixOwnedZeroDrift", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS_ca70：自然 PlayTactic（真手牌 → 真扣费 → 本 owner → B115 → 真棋盘）
    // ==================================================================================================
    static void CheckCa70Natural(OwnerAssertReporter R, string id, int seed, int[] rolls, string[] expectedIds, int expectRows, int expectRng, int expectCost)
    {
        ResetAllCounters();
        var card = Get(id);
        if (card == null) { R.Ok(false, "POS." + id + ".cardMissing"); return; }
        var ctx = Ready(seed); ClearHandsDiscards(ctx);
        var ps = ctx.Players[0]; var foe = ctx.Players[1]; ps.Energy = 20; ps.MaxEnergy = 20;
        int h0 = ps.Hand.Count, h1 = foe.Hand.Count, d0 = ps.Discard.Count, d1 = foe.Discard.Count, deck0 = ps.Deck.Count, deck1 = foe.Deck.Count;
        int ri0 = ctx.RandomNumbersIndex; OldKit ok0 = OldNow(); ctx.ClearSignals();
        FillRandom(ctx, 0); SetRolls(ctx, ri0, rolls);
        int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
        string label = "POS." + id + ".naturalPlay.rolls[" + string.Join(",", Array.ConvertAll(rolls, x => x.ToString())) + "]";

        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 20 - expectCost, label + ".ok.cost" + expectCost + ".energy20to" + (20 - expectCost), "code=" + code + " energy " + eb + "→" + ea);
        R.Ok(ctx.RandomNumbersIndex - ri0 == expectRng, label + ".rngDelta" + expectRng + "(oneGetRandomIntPerExecutedRound)", "delta=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(Exec == 1 && Rows == expectRows && Summoned == expectedIds.Length && Created == 0 && Overflow == 0 && Drift == 0, label + ".counters.exec1.rows" + expectRows + ".summoned" + expectedIds.Length + ".created0.overflow0.drift0", Counters());

        var units = SummonedInOrder(ctx, 0, card);
        var got = new List<string>(); bool fresh = true, by = true, template = true; var uniq = new HashSet<int>(); uniq.Add(inst);
        for (int i = 0; i < units.Count; i++)
        {
            var u = units[i]; got.Add(u.Card.Id);
            if (u.Instance == null || u.Instance.Id <= 0 || !uniq.Add(u.Instance.Id)) fresh = false;
            if (!ReferenceEquals(ctx.CreatedByOf(u.Instance), card)) by = false;
            if (u.Card != null && !ReferenceEquals(u.Card, Get(u.Card.Id))) template = false;
        }
        R.Ok(SeqEq(got.ToArray(), expectedIds), label + ".boardSummonsInRoundOrder=" + string.Join(">", expectedIds), "got=" + string.Join(">", got.ToArray()) + " n=" + units.Count);
        R.Ok(fresh && units.Count == expectedIds.Length, label + ".eachSummonFreshDistinctInstance(notTemplateNotPlayed)", "units=" + units.Count + " uniq=" + uniq.Count);
        R.Ok(by && template, label + ".eachSummon.createdBy=casterCardDef.usesRawPoolTemplate", "by=" + by + " template=" + template);
        R.Ok(NonWarlordUnits(ctx, 0) == expectedIds.Length && NonWarlordUnits(ctx, 1) == 0, label + ".onlyCasterBoardGetsUnits", "own=" + NonWarlordUnits(ctx, 0) + " foe=" + NonWarlordUnits(ctx, 1));
        R.Ok(ps.Hand.Count == h0 && foe.Hand.Count == h1 && ps.Discard.Count == d0 + 1 && ps.Discard[ps.Discard.Count - 1].Id == inst && foe.Discard.Count == d1 && ps.Deck.Count == deck0 && foe.Deck.Count == deck1,
            label + ".handEmpty.foeUntouched.onlyPlayedCardInDiscard.decksUntouched", "hand=" + ps.Hand.Count + "/" + foe.Hand.Count + " disc=" + ps.Discard.Count + "/" + foe.Discard.Count + " dLast=" + (ps.Discard.Count > 0 ? ps.Discard[ps.Discard.Count - 1].Id : -1) + " inst=" + inst);
        OldKit ok1 = OldNow();
        R.Ok(OldSame(ok0, ok1), label + ".oldCountersZeroDelta(atom/rowComposer/gsc45/talent/d2a)", OldText(ok1));
        ResetAllCounters();
    }

    static void SectionPositiveCa70(OwnerAssertReporter R)
    {
        // EC48：3 行 · 候选5（EC 步兵 kw40 费≤5）· rolls 0,1,2 → EC33,EC35,EC32
        CheckCa70Natural(R, EC48, 534001, new[] { 0, 1, 2 }, new[] { "EC33", "EC35", "EC32" }, 3, 3, 7);
        // GSC52：2 行 · 候选5 · rolls 3,4 → GSC8,GSC68
        CheckCa70Natural(R, GSC52, 534002, new[] { 3, 4 }, new[] { "GSC8", "GSC68" }, 2, 2, 3);
        // SAU50：3 行 · 候选6 · rolls 5,4,3 → SAU6,SAU5,SAU4
        CheckCa70Natural(R, SAU50, 534003, new[] { 5, 4, 3 }, new[] { "SAU6", "SAU5", "SAU4" }, 3, 3, 5);
        // TL72：4 行 · 候选5 · rolls 0,1,2,3 → TL2,TL3,TL60,TL61
        CheckCa70Natural(R, TL72, 534004, new[] { 0, 1, 2, 3 }, new[] { "TL2", "TL3", "TL60", "TL61" }, 4, 4, 6);
        // GOF48：1 行 fm=8 ⇒ 8 轮 · 候选30 · rolls 0..7 → GOF79,GOF80,GOF83,GOF84,GOF78,GOF81,GOF87,GOF82
        var gofExpected = new[] { "GOF79", "GOF80", "GOF83", "GOF84", "GOF78", "GOF81", "GOF87", "GOF82" };
        CheckCa70Natural(R, GOF48, 534005, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, gofExpected, 1, 8, 10);

        // GOF48 残值灭自证：8 个单位都来自候选池；没有因休眠 damage{3..5} 掉血；没有因休眠 buff{trait930} 多挂特性
        {
            ResetMine(); var ctx = Ready(534006); ClearHandsDiscards(ctx); var card = Get(GOF48); int ri0 = ctx.RandomNumbersIndex; OldKit ok0 = OldNow();
            int hp0 = ctx.Players[0].Warlord.Health, hp1 = ctx.Players[1].Warlord.Health;
            FillRandom(ctx, 0); SetRolls(ctx, ri0, 0, 1, 2, 3, 4, 5, 6, 7);
            int inst, eb, ea; PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var units = SummonedInOrder(ctx, 0, card); bool allPool = units.Count == 8, noExtraTrait = true;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i]; bool known = false; for (int k = 0; k < Gof48Cands.Length; k++) if (Gof48Cands[k] == u.Card.Id) known = true;
                if (!known) allPool = false;
                if (u.Has("concussive") != u.Card.Has("concussive")) noExtraTrait = false;   // 原版 ca70 不读 buff；GOF42/930 若被误施放会挂 concussive
            }
            R.Ok(allPool, "POS.GOF48.all8SummonsFrom30CardPool", "n=" + units.Count);
            R.Ok(noExtraTrait, "POS.GOF48.dormantBuff_trait930_concussiveNotAppliedToAnySummon", "checked=" + units.Count);
            R.Ok(ctx.Players[0].Warlord.Health == hp0 && ctx.Players[1].Warlord.Health == hp1, "POS.GOF48.dormantDamage3to5_notDealtToAnyWarlord", "hp " + hp0 + "→" + ctx.Players[0].Warlord.Health + " / " + hp1 + "→" + ctx.Players[1].Warlord.Health);
            R.Ok(OldSame(ok0, OldNow()) && Drift == 0, "POS.GOF48.oldCountersZeroDelta", OldText(OldNow()));
            ResetAllCounters();
        }

        // TL72 取模边界：候选5 · raw[999,1003,1004,1006] %5 = [4,3,4,1] → TL4,TL61,TL4,TL3（重复模板两实例各自全新）
        CheckCa70Natural(R, TL72, 534007, new[] { 999, 1003, 1004, 1006 }, new[] { "TL4", "TL61", "TL4", "TL3" }, 4, 4, 6);
        // GOF48 取模边界 fm8：候选30 · raw[29,30,31,59,60,61,89,90] %30 = [29,0,1,29,0,1,29,0] → GOF7,GOF79,GOF80,GOF7,GOF79,GOF80,GOF7,GOF79
        CheckCa70Natural(R, GOF48, 534008, new[] { 29, 30, 31, 59, 60, 61, 89, 90 }, new[] { "GOF7", "GOF79", "GOF80", "GOF7", "GOF79", "GOF80", "GOF7", "GOF79" }, 1, 8, 10);

        // 多种子自然随机（不写表）：GOF48 每局恰 8 个新单位、全来自30池、互异实例、createdBy=GOF48、RNGΔ8、跨局覆盖≥2模板
        ResetAllCounters();
        var seen = new HashSet<string>(); bool multiOk = true; string det = "";
        int[] seeds = { 534301, 534302, 534303, 534304, 534305, 534306, 534307, 534308 };
        for (int s = 0; s < seeds.Length; s++)
        {
            var cx = Ready(seeds[s]); ClearHandsDiscards(cx); cx.Players[0].Energy = 20; cx.Players[0].MaxEnergy = 20; int ri = cx.RandomNumbersIndex;
            int ix, ebx, eax; int codex = PlayTacticFromHand(cx, 0, Get(GOF48), out ix, out ebx, out eax);
            var us = SummonedInOrder(cx, 0, Get(GOF48)); bool ok = codex == RuleCodes.OK && us.Count == 8 && cx.RandomNumbersIndex - ri == 8 && ebx == 20 && eax == 10 && cx.Players[1].Hand.Count == 0 && cx.Players[0].Discard.Count == 1;
            var ids = new HashSet<int>(); ids.Add(ix);
            for (int i = 0; i < us.Count && ok; i++)
            {
                var u = us[i]; bool known = false; for (int k = 0; k < Gof48Cands.Length; k++) if (Gof48Cands[k] == u.Card.Id) known = true;
                if (!known || u.Instance == null || !ids.Add(u.Instance.Id) || !ReferenceEquals(cx.CreatedByOf(u.Instance), Get(GOF48))) { ok = false; break; }
                seen.Add(u.Card.Id);
            }
            if (!ok || Exec != s + 1 || Rows != s + 1 || Summoned != (s + 1) * 8 || Created != 0 || Overflow != 0) { multiOk = false; det += " seed" + seeds[s] + "=FAIL(exec " + Exec + " rows " + Rows + " summoned " + Summoned + " n " + us.Count + " rngΔ" + (cx.RandomNumbersIndex - ri) + ")"; }
        }
        R.Ok(multiOk, "POS.GOF48.multiSeed8.everyNaturalPlay8freshPoolUnits.fm8.rngDelta8", det);
        R.Ok(seen.Count >= 2 && seen.Count <= 30, "POS.GOF48.multiSeed8.templateDiversity(notFixed)", "distinct=" + seen.Count + "/30");
        ResetAllCounters();
    }

    // ==================================================================================================
    //  POS_ca100：TL53 自然 PlayTactic（3 行 × fm1 ⇒ 3 轮 → 3 张新牌进施放方手）
    // ==================================================================================================
    static void CheckTl53Natural(OwnerAssertReporter R, string label, int seed, int[] rolls, string[] expectedIds)
    {
        ResetAllCounters();
        var card = Get(TL53); var ctx = Ready(seed); ClearHandsDiscards(ctx);
        var ps = ctx.Players[0]; var foe = ctx.Players[1]; ps.Energy = 20; ps.MaxEnergy = 20;
        int deck0 = ps.Deck.Count, deck1 = foe.Deck.Count, foeH = foe.Hand.Count, foeD = foe.Discard.Count; int sab0 = ctx.Tally.SabotageOf(0), sab1 = ctx.Tally.SabotageOf(1);
        int ri0 = ctx.RandomNumbersIndex; OldKit ok0 = OldNow(); ctx.ClearSignals();
        FillRandom(ctx, 0); SetRolls(ctx, ri0, rolls);
        int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 16, label + ".ok.cost4.energy20to16", "code=" + code + " energy " + eb + "→" + ea);
        R.Ok(ctx.RandomNumbersIndex - ri0 == rolls.Length, label + ".rngDelta" + rolls.Length + "(3rows×fm1)", "delta=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(Exec == 1 && Rows == 3 && Summoned == 0 && Created == expectedIds.Length && Overflow == 0 && Drift == 0, label + ".counters.exec1.rows3.summoned0.created" + expectedIds.Length + ".overflow0.drift0", Counters());
        var made = CreatedIn(ps.Hand, ctx, card); var got = new List<string>(); bool fresh = true, by = true; var uniq = new HashSet<int>(); uniq.Add(inst);
        for (int i = 0; i < made.Count; i++)
        {
            var m = made[i]; got.Add(m.Card.Id);
            if (m.Id <= 0 || !uniq.Add(m.Id)) fresh = false;
            if (!ReferenceEquals(ctx.CreatedByOf(m), card)) by = false;
        }
        R.Ok(SeqEq(got.ToArray(), expectedIds), label + ".casterHandCreatedInRoundOrder=" + string.Join(">", expectedIds), "got=" + string.Join(">", got.ToArray()));
        R.Ok(fresh && made.Count == expectedIds.Length, label + ".eachCreatedFreshDistinctInstance(notTemplateNotPlayed)", "made=" + made.Count + " uniq=" + uniq.Count);
        R.Ok(by, label + ".eachCreated.createdBy=TL53CardDef", "by=" + by);
        R.Ok(ps.Hand.Count == made.Count && foe.Hand.Count == foeH && foe.Discard.Count == foeD && ps.Discard.Count == 1 && ps.Discard[0].Id == inst && ps.Deck.Count == deck0 && foe.Deck.Count == deck1,
            label + ".cardsInCasterHandOnly.foeUntouched.playedCardInDiscard.decksUntouched", "hand0=" + ps.Hand.Count + " hand1=" + foe.Hand.Count + " disc0=" + ps.Discard.Count + " disc1=" + foe.Discard.Count + " d0id=" + (ps.Discard.Count > 0 ? ps.Discard[0].Id : -1) + " inst=" + inst);
        R.Ok(ctx.Tally.SabotageOf(0) == sab0 && ctx.Tally.SabotageOf(1) == sab1 && CountSignals(ctx, EvtKind.SabotageCreated) == 0 && NonWarlordUnits(ctx, 0) == 0 && NonWarlordUnits(ctx, 1) == 0,
            label + ".noSabotageTallyOrSignal.noUnitsDeployed", "tally=" + ctx.Tally.SabotageOf(0) + "/" + ctx.Tally.SabotageOf(1) + " signals=" + CountSignals(ctx, EvtKind.SabotageCreated) + " units=" + NonWarlordUnits(ctx, 0) + "/" + NonWarlordUnits(ctx, 1));
        OldKit ok1 = OldNow(); R.Ok(OldSame(ok0, ok1), label + ".oldCountersZeroDelta", OldText(ok1));
        ResetAllCounters();
    }
    static void SectionPositiveCa100(OwnerAssertReporter R)
    {
        CheckTl53Natural(R, "POS.TL53.naturalPlay.rolls[0,1,2]", 534101, new[] { 0, 1, 2 }, new[] { "TL67", "TL7", "TL8" });
        CheckTl53Natural(R, "POS.TL53.duplicateRolls[6,6,6]", 534102, new[] { 6, 6, 6 }, new[] { "TL1", "TL1", "TL1" });   // 有放回：同一模板可重复抽中，每张仍是全新实例
        CheckTl53Natural(R, "POS.TL53.moduloRolls[999,1003,1004]%10=[9,3,4]", 534103, new[] { 999, 1003, 1004 }, new[] { "TL10", "TL2", "TL60" });

        // 多种子自然随机（不写表）：每局恰 3 张、全来自10池、实例全新互异、createdBy=TL53、RNGΔ3、跨局覆盖≥2模板（允许同模板重复出现）
        ResetAllCounters();
        var seen = new HashSet<string>(); bool multiOk = true; string det = "";
        int[] seeds = { 534201, 534202, 534203, 534204, 534205, 534206, 534207, 534208, 534209, 534210, 534211, 534212 };
        for (int s = 0; s < seeds.Length; s++)
        {
            var cx = Ready(seeds[s]); ClearHandsDiscards(cx); cx.Players[0].Energy = 20; cx.Players[0].MaxEnergy = 20; int ri = cx.RandomNumbersIndex;
            int ix, ebx, eax; int codex = PlayTacticFromHand(cx, 0, Get(TL53), out ix, out ebx, out eax);
            var h = cx.Players[0].Hand; bool ok = codex == RuleCodes.OK && h.Count == 3 && cx.RandomNumbersIndex - ri == 3 && ebx == 20 && eax == 16 && cx.Players[1].Hand.Count == 0 && cx.Players[0].Discard.Count == 1;
            var ids = new HashSet<int>(); ids.Add(ix);
            for (int i = 0; i < h.Count && ok; i++)
            {
                var m = h[i]; bool known = false; for (int k = 0; k < Tl53Cands.Length; k++) if (Tl53Cands[k] == m.Card.Id) known = true;
                if (!known || m.Id <= 0 || !ids.Add(m.Id) || !ReferenceEquals(cx.CreatedByOf(m), Get(TL53))) { ok = false; break; }
                seen.Add(m.Card.Id);
            }
            if (!ok || Exec != s + 1 || Rows != (s + 1) * 3 || Created != (s + 1) * 3 || Overflow != 0 || Summoned != 0) { multiOk = false; det += " seed" + seeds[s] + "=FAIL(exec " + Exec + " rows " + Rows + " created " + Created + " hand " + h.Count + ")"; }
        }
        R.Ok(multiOk, "POS.TL53.multiSeed12.everyNaturalPlay3freshPoolCards.rngDelta3", det);
        R.Ok(seen.Count >= 2 && seen.Count <= 10, "POS.TL53.multiSeed12.templateDiversity(notFixed)", "distinct=" + seen.Count + "/10");
        ResetAllCounters();
    }

    // ==================================================================================================
    //  SYN：临时替换 RawCardPoolProvider 为合成小池（try/finally 原样还原）——候选顺序/域/RNG N≤1 不耗游标
    // ==================================================================================================
    static void SectionSyntheticPool(OwnerAssertReporter R)
    {
        ResetAllCounters();
        var orig = CardDef.RawCardPoolProvider;
        try
        {
            // (1) GSC52 候选只剩 GSC7（N=1）：每轮 GetRandomInt(0,1) 直接返0不耗游标 ⇒ 2轮召唤2个GSC7、rngΔ0
            ResetMine();
            CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("GSC7") }; };
            { var ctx = Ready(534140); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GSC52), out inst, out eb, out ea);
              var us = SummonedInOrder(ctx, 0, Get(GSC52)); bool fresh = us.Count == 2 && us[0].Instance.Id != us[1].Instance.Id && us[0].Instance.Id != inst && us[1].Instance.Id != inst;
              R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && Exec == 1 && Rows == 2 && Summoned == 2 && Created == 0 && Drift == 0 && us.Count == 2 && us[0].Card.Id == "GSC7" && us[1].Card.Id == "GSC7" && fresh && eb == 20 && ea == 17,
                  "SYN.N1.GSC52.pool[GSC7].2summons.rngDelta0(max<=min+1不耗游标)", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " n=" + us.Count + " " + Counters()); }
            // (2) GSC52 候选为空（N=0）：两轮都空转、不耗游标、不召唤、不崩；计数 rows2 summoned0 exec1
            ResetMine();
            CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get(EC48) }; };
            { var ctx = Ready(534141); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GSC52), out inst, out eb, out ea);
              R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && Exec == 1 && Rows == 2 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0 && NonWarlordUnits(ctx, 0) == 0 && NonWarlordUnits(ctx, 1) == 0 && ctx.Players[0].Discard.Count == 1 && ctx.Players[0].Discard[0].Id == inst && ea == 17,
                  "SYN.N0.GSC52.pool[EC48].emptyCandidates.rows2.summoned0.rngDelta0", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters()); }
            // (3) 过滤正负例 GSC52：池 [EC33(EC阵营✗), GSC7✓, TL2(Leviathan✗), GSC68✓(kw10仍收·过滤keyword=0), GSC15(费4>2✗), EC48(战术✗)] ⇒ 候选 [GSC7,GSC68] 保持池序
            ResetMine();
            CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("EC33"), Get("GSC7"), Get("TL2"), Get("GSC68"), Get("GSC15"), Get(EC48) }; };
            { var ctx = Ready(534142); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1); int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GSC52), out inst, out eb, out ea);
              var us = SummonedInOrder(ctx, 0, Get(GSC52)); string got = ""; foreach (var u in us) got += u.Card.Id + ",";
              R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 2 && got == "GSC7,GSC68," && Exec == 1 && Rows == 2 && Summoned == 2 && Drift == 0,
                  "SYN.filter.GSC52.pool[EC33,GSC7,TL2,GSC68,GSC15,EC48].keepsOnlyGSC7,GSC68_inPoolOrder", "got=" + got + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters() + " " + RuleCore.StructuredChoiceDynWhyForTest(Get(GSC52))); }
            // (4) 过滤正负例 EC48：池 [EC29(Heldrake:EC但kw10≠40且费8>5✗), EC33✓, EC48(战术✗), EC35✓(费5≤5·kw40)] ⇒ 候选 [EC33,EC35] 保持池序；rolls[1,0,0]→EC35,EC33,EC33
            ResetMine();
            CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("EC29"), Get("EC33"), Get(EC48), Get("EC35") }; };
            { var ctx = Ready(534146); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 1, 0, 0); int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(EC48), out inst, out eb, out ea);
              var us = SummonedInOrder(ctx, 0, Get(EC48)); string got = ""; foreach (var u in us) got += u.Card.Id + ",";
              R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 3 && got == "EC35,EC33,EC33," && Exec == 1 && Rows == 3 && Summoned == 3 && Drift == 0,
                  "SYN.filter.EC48.pool[EC29,EC33,EC48,EC35].keepsOnlyEC33,EC35_kw40_cost<=5_inPoolOrder", "got=" + got + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters()); }
            // (5) 过滤正负例 TL53：池 [TL3(Leviathan但无trait650✗), TL67✓, TL1✓, EC33(阵营✗), TL2✓] ⇒ 候选 [TL67,TL1,TL2] 保持池序；rolls[0,1,2]→TL67,TL1,TL2
            ResetMine();
            CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("TL3"), Get("TL67"), Get("TL1"), Get("EC33"), Get("TL2") }; };
            { var ctx = Ready(534143); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2); int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(TL53), out inst, out eb, out ea);
              var made = CreatedIn(ctx.Players[0].Hand, ctx, Get(TL53)); string got = ""; foreach (var m in made) got += m.Card.Id + ",";
              R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 3 && got == "TL67,TL1,TL2," && Exec == 1 && Rows == 3 && Created == 3 && Overflow == 0 && Drift == 0 && ctx.Players[1].Hand.Count == 0,
                  "SYN.filter.TL53.pool[TL3,TL67,TL1,EC33,TL2].keepsOnlyTL67,TL1,TL2_traits650_inPoolOrder", "got=" + got + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters()); }
            // (6) TL53 N=1：3 行各取 TL67，不耗游标，3 张全新实例
            ResetMine();
            CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("TL67") }; };
            { var ctx = Ready(534144); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(TL53), out inst, out eb, out ea);
              var made = CreatedIn(ctx.Players[0].Hand, ctx, Get(TL53)); bool fresh = made.Count == 3 && made[0].Id != made[1].Id && made[1].Id != made[2].Id && made[0].Id != inst; string got = ""; foreach (var m in made) got += m.Card.Id + ",";
              R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && got == "TL67,TL67,TL67," && fresh && Exec == 1 && Rows == 3 && Created == 3 && Overflow == 0 && Drift == 0 && ea == 16,
                  "SYN.N1.TL53.pool[TL67].3freshCopies.rngDelta0", "got=" + got + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " fresh=" + fresh + " " + Counters()); }
            // (7) TL53 N=0：三行空转不耗游标、不造牌不溢出
            ResetMine();
            CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get(EC48) }; };
            { var ctx = Ready(534145); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(TL53), out inst, out eb, out ea);
              R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && Exec == 1 && Rows == 3 && Created == 0 && Overflow == 0 && Summoned == 0 && Drift == 0 && ctx.Players[0].Hand.Count == 0 && ctx.Players[1].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && ctx.Players[0].Discard[0].Id == inst && ea == 16,
                  "SYN.N0.TL53.pool[EC48].emptyCandidates.rows3.created0.overflow0.rngDelta0", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters()); }
        }
        finally { CardDef.RawCardPoolProvider = orig; ResetAllCounters(); }
        R.Ok(CardDef.RawCardPool != null && CardDef.RawCardPool.Count == _pool.Count && allOwnedAfterRestore() && Drift == 0 && Exec == 0, "SYN.providerRestored.realPoolBack.sixOwned", "pool=" + (CardDef.RawCardPool == null ? -1 : CardDef.RawCardPool.Count));
    }

    // ==================================================================================================
    //  LIMIT：满手（ca100）/ 满场（ca70）边界
    // ==================================================================================================
    static void SectionLimits(OwnerAssertReporter R)
    {
        // (1) TL53 自然出牌：手牌 9 张白板 + TL53（打出离手→9）→ row0 TL67 进手到10，row1 TL7 / row2 TL8 溢出进收牌方弃牌堆；最后原 TL53 也进弃牌
        ResetAllCounters();
        {
            var card = Get(TL53); var ctx = Ready(534130); FillRandom(ctx, 0);
            for (int k = 0; k < 9; k++) ctx.Players[0].Hand.Add(ctx.NewInstance(Pad(0, k)));
            int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var ps = ctx.Players[0]; var madeHand = CreatedIn(ps.Hand, ctx, card);
            R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 3 && Exec == 1 && Rows == 3 && Created == 1 && Overflow == 2 && Summoned == 0 && Drift == 0,
                "LIMIT.handFull.TL53.9padsPlusPlayed.rows3.created1.overflow2.rngDelta3(allRowsRoll)", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters());
            R.Ok(ps.Hand.Count == 10 && madeHand.Count == 1 && madeHand[0].Card.Id == "TL67" && ps.Hand[9].Id == madeHand[0].Id && ReferenceEquals(ctx.CreatedByOf(madeHand[0]), card) && ea == 16,
                "LIMIT.handFull.TL53.row0=TL67LandsAs10thCard.createdBy=TL53", "hand=" + ps.Hand.Count + " made=" + madeHand.Count + " last=" + (ps.Hand.Count > 0 ? ps.Hand[ps.Hand.Count - 1].Card.Id : "?"));
            bool padsIntact = true; for (int k = 0; k < 9; k++) if (ps.Hand[k].Card.Id != "B534_PAD_0_" + k) padsIntact = false;
            R.Ok(padsIntact, "LIMIT.handFull.TL53.ninePadsUntouchedOrderPreserved");
            var spill = CreatedIn(ps.Discard, ctx, card); string spillSeq = ""; foreach (var m in spill) spillSeq += m.Card.Id + ",";
            R.Ok(spill.Count == 2 && spillSeq == "TL7,TL8," && spill[0].Id != spill[1].Id && spill[0].Id != inst && spill[1].Id != inst && ps.Discard.Count == 3 && ps.Discard[2].Id == inst,
                "LIMIT.handFull.TL53.overflow=[TL7,TL8]FreshInstancesInDiscard.thenPlayedTL53", "spill=" + spillSeq + " discard=" + ps.Discard.Count + " last=" + (ps.Discard.Count > 0 ? ps.Discard[ps.Discard.Count - 1].Id : -1) + " inst=" + inst);
            R.Ok(ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Discard.Count == 0 && NonWarlordUnits(ctx, 0) == 0, "LIMIT.handFull.TL53.foeUntouched.nothingDeployed");
            ResetAllCounters();
        }
        // (2) TL53 手牌已满10，直接用生产入口（ForTest）结算：3 行全溢出（每行仍先掷模板）→ created0 overflow3 fired0 claimed=true
        ResetMine();
        {
            var card = Get(TL53); var ctx = Ready(534131); FillRandom(ctx, 0);
            for (int k = 0; k < 10; k++) ctx.Players[0].Hand.Add(ctx.NewInstance(Pad(0, k)));
            int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
            int fired = -9; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired);
            var ps = ctx.Players[0]; var spill = CreatedIn(ps.Discard, ctx, card); string spillSeq = ""; foreach (var m in spill) spillSeq += m.Card.Id + ",";
            R.Ok(claimed && fired == 0 && ctx.RandomNumbersIndex - ri0 == 3 && Exec == 1 && Rows == 3 && Created == 0 && Overflow == 3 && Summoned == 0 && Drift == 0,
                "LIMIT.handFull.TL53.alreadyFull10.direct.claimed.fired0.rows3.created0.overflow3.rngDelta3", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters());
            R.Ok(ps.Hand.Count == 10 && spillSeq == "TL67,TL7,TL8," && spill.Count == 3, "LIMIT.handFull.TL53.alreadyFull10.handUntouched.all3OverflowInDiscardOrder", "hand=" + ps.Hand.Count + " spill=" + spillSeq);
            bool padsIntact = true; for (int k = 0; k < 10; k++) if (ps.Hand[k].Card.Id != "B534_PAD_0_" + k) padsIntact = false;
            R.Ok(padsIntact && ps.Discard[0].Id != ps.Discard[1].Id && ps.Discard[1].Id != ps.Discard[2].Id && !ReferenceEquals(ctx.CreatedByOf(spill[0]), null) && ReferenceEquals(ctx.CreatedByOf(spill[0]), card),
                "LIMIT.handFull.TL53.alreadyFull10.padsIntact.overflowInstancesFreshDistinct.createdBy=TL53");
            ResetAllCounters();
        }
        // (3) GOF48（1 行 fm=8）满场：P0 棋盘 8 格先占 fill 个 ⇒ 只剩 8-fill 格。
        //     🆕 会话511 · d2bfix 订正为原版口径：原版 `AbilityLogic__PlayAbility.c:733-875` 固定跑 local_178=8 轮，每轮先 `GetCardToSummon` 掷骰
        //     （候选 30≥2 ⇒ 每轮耗 1 枚，`MatchData__GetRandomInt.c:18-25`）；`AddSummonUnit` 只入队，出队时满场才失败（`_ResolveSummonUnit…MoveNext.c:64,256`）。
        //     B115 已改：`boardFull` 只闩住后续 `DeployFree`、不再当循环条件（旧期望 rngΔ3/2/1 = 旧 B115 提前停轮的非原版行为，已作废）。
        //     fill=6 → 2 落地 + 余 6 轮照掷不落场 = rngΔ8；fill=7 → 1 落地 + 余 7 轮照掷 = rngΔ8；fill=8 → 0 落地 + 8 轮照掷 = rngΔ8。
        int[] fills = { 6, 7, 8 }; int[] expSummoned = { 2, 1, 0 }; int[] expRng = { 8, 8, 8 }; int[] slots = { 0, 1, 2, 3, 5, 6, 7, 8 };
        for (int fi = 0; fi < fills.Length; fi++)
        {
            ResetAllCounters();
            int fill = fills[fi];
            var card = Get(GOF48); var ctx = Ready(534110 + fill); FillRandom(ctx, 0);
            for (int k = 0; k < fill; k++) Place(ctx, 0, slots[k], Pad(0, k));
            int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card);
            R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == expRng[fi] && Exec == 1 && Rows == 1 && Summoned == expSummoned[fi] && Created == 0 && Overflow == 0 && Drift == 0 && ea == 10,
                "LIMIT.boardFull.GOF48.free" + (8 - fill) + ".B115FixedRoundsBoardFullOnlyLatchesDeploy.summoned" + expSummoned[fi] + ".rngDelta" + expRng[fi], "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters());
            bool allGof79 = us.Count == expSummoned[fi]; var ids = new HashSet<int>(); ids.Add(inst);
            for (int i = 0; i < us.Count; i++) { if (us[i].Card.Id != "GOF79" || !ids.Add(us[i].Instance.Id) || !ReferenceEquals(ctx.CreatedByOf(us[i].Instance), card)) allGof79 = false; }
            R.Ok(allGof79 && NonWarlordUnits(ctx, 0) == fill + expSummoned[fi] && NonWarlordUnits(ctx, 1) == 0,
                "LIMIT.boardFull.GOF48.free" + (8 - fill) + ".landsRaw0Candidate(s)OnlyInFreeSlotsFreshDistinct.foeBoardEmpty", "own=" + NonWarlordUnits(ctx, 0) + " foe=" + NonWarlordUnits(ctx, 1) + " summoned=" + us.Count);
            R.Ok(ctx.Players[0].Discard.Count == 1 && ctx.Players[0].Discard[0].Id == inst, "LIMIT.boardFull.GOF48.free" + (8 - fill) + ".playedCardStillGoesToDiscard");
            ResetAllCounters();
        }
        // (4) TL72（4 行 × fm0 ⇒ 每行单独调用 B115 repeats=1）：同样占 6 格只剩 2 格 ⇒ 4 行各掷 1 次（两张落地、两张 Draw 后 DeployFree 失败）rngΔ4 summoned2
        ResetAllCounters();
        {
            var card = Get(TL72); var ctx = Ready(534120); FillRandom(ctx, 0);
            for (int k = 0; k < 6; k++) Place(ctx, 0, slots[k], Pad(0, k));
            int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card); bool allTl2 = us.Count == 2 && us[0].Card.Id == "TL2" && us[1].Card.Id == "TL2" && us[0].Instance.Id != us[1].Instance.Id;
            R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 4 && Exec == 1 && Rows == 4 && Summoned == 2 && Created == 0 && Overflow == 0 && Drift == 0 && ea == 14,
                "LIMIT.boardFull.TL72.free2of8.4rowsEachRollOnce.summoned2.rngDelta4", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters());
            R.Ok(allTl2 && NonWarlordUnits(ctx, 0) == 8 && NonWarlordUnits(ctx, 1) == 0, "LIMIT.boardFull.TL72.free2.onlyFirst2RowsLand(TL2x2Fresh).boardNowFull.foeBoardEmpty", "summoned=" + us.Count + " own=" + NonWarlordUnits(ctx, 0));
            ResetAllCounters();
        }
    }

    // ==================================================================================================
    //  EDGE：isForEnemy=1（truth+runtime 同步合成）、归属对称、空参数、owner=1
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R)
    {
        var ec = Get(EC48); var tl53 = Get(TL53);
        // (1) EC48 仅 row0 改 isForEnemy=1（真值+运行期同步）⇒ row0 的 EC33 去对手棋盘；row1/row2 的 EC35/EC32 留己方
        ResetAllCounters();
        {
            var tc = CardAbilitiesTruth.Find(EC48); var logic = tc.abilities[0].logic; int oldT = logic[0].summon.isForEnemy; var sp0 = ec.AbilitySummonAt(0, 0); int oldR = sp0.IsForEnemy;
            logic[0].summon.isForEnemy = 1; sp0.IsForEnemy = 1;
            try
            {
                var ctx = Ready(534150); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
                int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, ec, out inst, out eb, out ea);
                var mine = SummonedInOrder(ctx, 0, ec); var foeU = SummonedInOrder(ctx, 1, ec);
                string mineSeq = ""; foreach (var u in mine) mineSeq += u.Card.Id + ","; string foeSeq = ""; foreach (var u in foeU) foeSeq += u.Card.Id + ",";
                R.Ok(code == RuleCodes.OK && RuleCore.StructuredChoiceDynOwnsCardForTest(ec) && ctx.RandomNumbersIndex - ri0 == 3 && Exec == 1 && Rows == 3 && Summoned == 3 && Drift == 0 && mineSeq == "EC35,EC32," && foeSeq == "EC33,",
                    "EDGE.isForEnemy.mixedRow0Only.EC48.row0→foeBoard[EC33].rows1_2→ownBoard[EC35,EC32]", "mine=" + mineSeq + " foe=" + foeSeq + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters());
                bool foeBy = foeU.Count == 1 && ReferenceEquals(ctx.CreatedByOf(foeU[0].Instance), ec);
                R.Ok(foeBy && NonWarlordUnits(ctx, 0) == 2 && NonWarlordUnits(ctx, 1) == 1, "EDGE.isForEnemy.mixedRow0Only.foeUnitCreatedBy=Caster.EC48.board2vs1", "foeBy=" + foeBy + " own=" + NonWarlordUnits(ctx, 0) + " foe=" + NonWarlordUnits(ctx, 1));
            }
            finally { logic[0].summon.isForEnemy = oldT; sp0.IsForEnemy = oldR; ResetAllCounters(); }
        }
        // (2) EC48 全3行 isForEnemy=1 ⇒ 三个单位全进对手棋盘（含对手督军所在棋盘），createdBy=施放者 EC48
        ResetAllCounters();
        {
            var tc = CardAbilitiesTruth.Find(EC48); var logic = tc.abilities[0].logic; int[] oldT = new int[3]; int[] oldR = new int[3];
            for (int i = 0; i < 3; i++) { oldT[i] = logic[i].summon.isForEnemy; logic[i].summon.isForEnemy = 1; var sp = ec.AbilitySummonAt(0, i); oldR[i] = sp.IsForEnemy; sp.IsForEnemy = 1; }
            try
            {
                var ctx = Ready(534151); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
                int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, ec, out inst, out eb, out ea);
                var foeU = SummonedInOrder(ctx, 1, ec); string seq = ""; foreach (var u in foeU) seq += u.Card.Id + ",";
                R.Ok(code == RuleCodes.OK && RuleCore.StructuredChoiceDynOwnsCardForTest(ec) && ctx.RandomNumbersIndex - ri0 == 3 && Exec == 1 && Rows == 3 && Summoned == 3 && Drift == 0 && seq == "EC33,EC35,EC32," && NonWarlordUnits(ctx, 0) == 0 && NonWarlordUnits(ctx, 1) == 3,
                    "EDGE.isForEnemy.allRows.ca70.EC48.all3→foeBoard.ownBoardEmpty", "seq=" + seq + " own=" + NonWarlordUnits(ctx, 0) + " foe=" + NonWarlordUnits(ctx, 1) + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + Counters());
                bool by = foeU.Count == 3; for (int i = 0; i < foeU.Count; i++) if (!ReferenceEquals(ctx.CreatedByOf(foeU[i].Instance), ec)) by = false;
                R.Ok(by && foeU.Count == 3, "EDGE.isForEnemy.allRows.ca70.everyFoeUnitCreatedBy=Caster.EC48", "by=" + by);
            }
            finally { for (int i = 0; i < 3; i++) { logic[i].summon.isForEnemy = oldT[i]; ec.AbilitySummonAt(0, i).IsForEnemy = oldR[i]; } ResetAllCounters(); }
        }
        // (3) TL53 全3行 isForEnemy=1 ⇒ 三张新牌进对手手牌（hand1），施放者手空，弃牌仅原 TL53，createdBy=TL53
        ResetAllCounters();
        {
            var tc = CardAbilitiesTruth.Find(TL53); var logic = tc.abilities[0].logic; var oldT = new CardAbilitiesTruth.SummonDto[3]; int[] oldR = new int[3];
            for (int i = 0; i < 3; i++) { oldT[i] = logic[i].summon; logic[i].summon = new CardAbilitiesTruth.SummonDto { isForEnemy = 1 }; var sp = tl53.AbilitySummonAt(0, i); oldR[i] = sp.IsForEnemy; sp.IsForEnemy = 1; }
            try
            {
                var ctx = Ready(534152); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
                int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, tl53, out inst, out eb, out ea);
                var made = CreatedIn(ctx.Players[1].Hand, ctx, tl53); string seq = ""; foreach (var m in made) seq += m.Card.Id + ",";
                bool by = made.Count == 3; for (int i = 0; i < made.Count; i++) if (!ReferenceEquals(ctx.CreatedByOf(made[i]), tl53) || made[i].Id == inst) by = false;
                R.Ok(code == RuleCodes.OK && RuleCore.StructuredChoiceDynOwnsCardForTest(tl53) && ctx.RandomNumbersIndex - ri0 == 3 && Exec == 1 && Rows == 3 && Created == 3 && Overflow == 0 && Drift == 0 && seq == "TL67,TL7,TL8,",
                    "EDGE.isForEnemy.allRows.ca100.TL53.all3→foeHand[TL67,TL7,TL8]", "seq=" + seq + " hand1=" + ctx.Players[1].Hand.Count + " " + Counters());
                R.Ok(by && ctx.Players[0].Hand.Count == 0 && ctx.Players[1].Hand.Count == 3 && ctx.Players[0].Discard.Count == 1 && ctx.Players[0].Discard[0].Id == inst && ctx.Players[1].Discard.Count == 0,
                    "EDGE.isForEnemy.TL53.foeHandGot3CreatedBy=TL53.casterHandEmpty.playedTL53InCasterDiscard", "by=" + by + " hand0=" + ctx.Players[0].Hand.Count + " hand1=" + ctx.Players[1].Hand.Count + " disc0=" + ctx.Players[0].Discard.Count + " disc1=" + ctx.Players[1].Discard.Count);
            }
            finally { for (int i = 0; i < 3; i++) { logic[i].summon = oldT[i]; tl53.AbilitySummonAt(0, i).IsForEnemy = oldR[i]; } ResetAllCounters(); }
        }
        // (4) 座位对称：owner=1 直调生产入口（ForTest）EC48 → 单位进座位1棋盘；TL53 → 新牌进座位1手牌
        ResetAllCounters();
        {
            var ctx = Ready(534153); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
            int fired = -9; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 1, ec, null, out fired);
            var us = SummonedInOrder(ctx, 1, ec); string seq = ""; foreach (var u in us) seq += u.Card.Id + ",";
            R.Ok(claimed && fired == 3 && ctx.RandomNumbersIndex - ri0 == 3 && Exec == 1 && Rows == 3 && Summoned == 3 && Drift == 0 && seq == "EC33,EC35,EC32," && NonWarlordUnits(ctx, 0) == 0 && NonWarlordUnits(ctx, 1) == 3 && ReferenceEquals(ctx.CreatedByOf(us[0].Instance), ec),
                "EDGE.owner1.EC48.direct.summon3ToSeat1Board.createdByCaster", "claimed=" + claimed + " fired=" + fired + " seq=" + seq + " board0=" + NonWarlordUnits(ctx, 0) + " board1=" + NonWarlordUnits(ctx, 1) + " " + Counters());
            ResetAllCounters();
        }
        ResetAllCounters();
        {
            var ctx = Ready(534154); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
            int fired = -9; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 1, tl53, null, out fired);
            var made = CreatedIn(ctx.Players[1].Hand, ctx, tl53); string seq = ""; foreach (var m in made) seq += m.Card.Id + ",";
            R.Ok(claimed && fired == 3 && ctx.RandomNumbersIndex - ri0 == 3 && Exec == 1 && Rows == 3 && Created == 3 && Overflow == 0 && Drift == 0 && seq == "TL67,TL7,TL8," && ctx.Players[0].Hand.Count == 0 && ctx.Players[1].Discard.Count == 0,
                "EDGE.owner1.TL53.direct.create3ToSeat1Hand.createdByCaster", "claimed=" + claimed + " fired=" + fired + " seq=" + seq + " " + Counters());
            ResetAllCounters();
        }
        // (5) 空/非法参数：不认领、零计数、零状态
        {
            ResetMine();
            int fired = -9;
            bool a = RuleCore.StructuredAtomTryExecuteTacticForTest(null, 0, ec, null, out fired);
            bool b = RuleCore.StructuredAtomTryExecuteTacticForTest(Ready(534155), 2, ec, null, out fired);
            var ctx = Ready(534156); bool c = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, null, null, out fired);
            bool d = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, unknownCard(), null, out fired);
            R.Ok(!a && !b && !c && !d && fired == 0 && Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0, "EDGE.nullCtx.owner2.nullCard.unknownCard.allDeclinedZeroCounters", "a=" + a + " b=" + b + " c=" + c + " d=" + d + " fired=" + fired + " " + Counters());
            ResetAllCounters();
        }
    }
    static CardDef unknownCard() { return new CardDef("B534_UNKNOWN_CARD", "Unknown", "tactic", "", "common", "Test", 1, 0, 0, 0); }

    // ==================================================================================================
    //  OLD：旧 lane 优先不变、零串扰
    // ==================================================================================================
    static void SectionOldOwners(OwnerAssertReporter R)
    {
        ResetAllCounters();
        var ctx = Ready(534900); ClearHandsDiscards(ctx); ctx.Players[0].Energy = 20; ctx.Players[0].MaxEnergy = 20;
        var ec52 = Get("EC52"); int ri0 = ctx.RandomNumbersIndex; FillRandom(ctx, 0); SetRolls(ctx, ri0, 0, 1, 2);
        OldKit ok0 = OldNow();
        int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, ec52, out inst, out eb, out ea);
        OldKit ok1 = OldNow();
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 16 && ctx.Players[0].Hand.Count == 3 && ctx.RandomNumbersIndex - ri0 == 3,
            "OLD.D2a.naturalPlayEC52StillWorks.cost4.hand3.rngDelta3", "code=" + code + " energy " + ea + " hand=" + ctx.Players[0].Hand.Count + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(ok1.D2aExec == 1 && ok1.D2aRows == 3 && ok1.D2aCreated == 3 && ok1.D2aOverflow == 0 && ok0.D2aExec == 0, "OLD.D2a.EC52OwnedByD2aNotNewOwner(d2a.exec1.rows3.created3)", OldText(ok1));
        R.Ok(Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0, "OLD.newOwnerCountersZeroDuringD2aExecution(noCrosstalk)", Counters());
        R.Ok(ok1.AtomExec == ok0.AtomExec && ok1.RowRuns == ok0.RowRuns && ok1.Gsc45Exec == ok0.Gsc45Exec && ok1.TalentExec == ok0.TalentExec, "OLD.otherLanesZeroDeltaDuringD2aExecution", OldText(ok1));

        // 旧 owner 认领谓词仍为真（不被新 owner 抢占）
        ResetAllCounters();
        R.Ok(RuleCore.StructuredTalentGrantOwnsForTest(Get("BL23")) && RuleCore.StructuredTalentGrantOwnsForTest(Get("BL36")) && RuleCore.StructuredGsc45OwnsTacticForTest(Get("GSC45")),
            "OLD.TalentGrant(BL23/BL36).Gsc45(GSC45)ownStillTrue");
        R.Ok(RuleCore.StructuredAtomOwnsSummonFixedForTest(Get("GOF61"), "strike") && RuleCore.StructuredAtomOwnsSummonFixedForTest(Get("SAU28"), "artifice") && RuleCore.StructuredPilotOwnsKeywordForTest(Get("SAU1"), "artifice"),
            "OLD.AtomSummonFixed(GOF61,SAU28).Pilot(SAU1)ownStillTrue");
        var snaps = RuleCore.StructuredChoiceCa100SnapshotsForTest();
        R.Ok(snaps != null && snaps.Length == 5 && RuleCore.StructuredChoiceCa100OwnsCardForTest(Get("EC52")) && !RuleCore.StructuredChoiceCa100OwnsCardForTest(tl53Card()),
            "OLD.D2aSnapshotSetStillExactly5.notClaimingTL53", "d2aSnaps=" + (snaps == null ? -1 : snaps.Length));
        ResetAllCounters();
        R.Ok(Exec == 0 && Rows == 0 && Summoned == 0 && Created == 0 && Overflow == 0 && Drift == 0, "OLD.resetAllCountersAtEnd", Counters());
    }
    static CardDef tl53Card() { return Get(TL53); }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            if (_pool == null || _pool.Count == 0) { R.Ok(false, "host.pool.missing", "pool=" + (_pool == null ? -1 : _pool.Count)); R.Finish(); return; }
            if (!CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.truth.missing"); R.Finish(); return; }
            ResetAllCounters();
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("TRUTH", delegate { SectionTruthDrift(R); });
            R.Section("NEG", delegate { SectionNegativeBehavior(R); });
            R.Section("DRIFT", delegate { SectionRuntimeDrift(R); });
            R.Section("POS_CA70", delegate { SectionPositiveCa70(R); });
            R.Section("POS_CA100", delegate { SectionPositiveCa100(R); });
            R.Section("SYN", delegate { SectionSyntheticPool(R); });
            R.Section("LIMIT", delegate { SectionLimits(R); });
            R.Section("EDGE", delegate { SectionEdge(R); });
            R.Section("OLD", delegate { SectionOldOwners(R); });
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetAllCounters();
            R.Finish();
        }
    }
}
