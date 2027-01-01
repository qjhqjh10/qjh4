// B528_ChoiceD2aMultiTemplate_Assert.cs — 会话507 · W3-D2a · ca100 createCardInHand「多模板随机池」普通卡通用 owner 断言（Editor L1 / ownerprobe）
//
// 被测产品：Core/StructuredChoice_Ca100MultiTemplate.cs（namespace RuleEngine · partial RuleCore）＋ AtomEngine.cs 三行接线。
// 口径：真卡池 CardDatabase.Load + live truth。全部正例走真实生产链（RuleCore.PlayTactic / RuleCore.PlayCard 自然出牌 → 既有触发点
//   Ambush/Strike/Uprising → FireTriggerAt → ExecuteStructuredPilotKeyword → TryExecuteStructuredAtomKeyword → 本 owner → B115 行执行器）；
//   仅边界段（满手全溢出/seat 对称/错关键词/直调门）走既有公开 ForTest 入口（StructuredAtomTryExecuteTacticForTest / …KeywordForTest）。
//   读数只读真实状态：手牌/弃牌/牌库实例、ctx.RandomNumbersIndex 游标、ctx.CreatedByOf、ctx.Tally.SabotageOf、ctx.Signals、本 owner 独立计数。
//   原版语义/锚点见 Core/StructuredChoice_Ca100MultiTemplate.cs 头注与同目录 REPORT.md（d:/4/_tmp_view/s507_agents/d2a/REPORT.md）。
// TAG `[B528CHD2A]`。目标认领面：EC52(3行) + GSC15/GSC7/GSC27/GSC70(各1行) = 5卡7行（全 visible）。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B528_ChoiceD2aMultiTemplate_Assert
{
    const string Tag = "B528CHD2A";
    const string EC52 = "EC52", GSC15 = "GSC15", GSC7 = "GSC7", GSC27 = "GSC27", GSC70 = "GSC70";
    const string KAmbush = "ambush", KStrike = "strike", KUprising = "uprising";
    const int TraceSabotage = 230, TraceElixir = 260;

    // EC52 truth summon.unitsToSummon 顺序（6 个 Combat Elixir：spellType 260 · tactic · cost 0）
    static readonly string[] EcIds =
    {
        "5a8a11b2a89796f48b34fbec8db6f452",   // 0 Antrak Silk
        "70199b6f183ec364082ca16e62f3d0cb",   // 1 Heliotrophos
        "6e6d14006d8e9514b83a6c99e572081c",   // 2 Quail
        "9215799995ff7a941b14737e27021032",   // 3 Shivversplint
        "4eec3b13d157dae48b14ed412169e692",   // 4 Skorflense
        "aa45079b714e3ff498549e533c5954a1",   // 5 Xylocil
    };
    static readonly string[] EcNames = { "Antrak Silk", "Heliotrophos", "Quail", "Shivversplint", "Skorflense", "Xylocil" };
    // GSC15/GSC7/GSC27/GSC70 truth summon.unitsToSummon 顺序（4 个 Sabotage token：spellType 230 · cost 2/3/2/2）
    static readonly string[] GscIds =
    {
        "7c666a04c1b9e8b4e9a96247e9fe115a",   // 0 Cult Propaganda      cost 2
        "334a32d196d46ed4387bf3740cce069b",   // 1 Improvised Barricade cost 3
        "68909cf02f472734ea391665e0d28e15",   // 2 Jammed Communications cost 2
        "a7bb23355a30d344e9d2decf976d91e1",   // 3 Poisoned Supplies    cost 2
    };
    static readonly string[] GscNames = { "Cult Propaganda", "Improvised Barricade", "Jammed Communications", "Poisoned Supplies" };
    static readonly int[] GscCosts = { 2, 3, 2, 2 };

    static List<CardDef> _pool;

    // ── 本 owner 独立计数 ──
    static int Exec { get { return RuleCore.StructuredChoiceCa100ExecutionsForTest; } }
    static int Rows { get { return RuleCore.StructuredChoiceCa100RowsForTest; } }
    static int Created { get { return RuleCore.StructuredChoiceCa100CreatedForTest; } }
    static int Overflow { get { return RuleCore.StructuredChoiceCa100OverflowForTest; } }
    static int Drift { get { return RuleCore.StructuredChoiceCa100DriftRejectsForTest; } }
    static string Counters() { return RuleCore.StructuredChoiceCa100CountersForTest() + ",drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredChoiceCa100ForTest(); }

    // ── 其它 owner / 旧计数（只读前后快照；本 owner 认领执行时必须零增量）──
    sealed class OldKit
    {
        public int AtomExec, AtomSteps, AtomApplied, AtomStunned, AtomBuffed, AtomDeclined, AtomDrift;
        public int RowRuns, RowSteps, RowHits, RowDeclined, RowDrift, RowHeals, RowHealActual, RowStatHits, RowTraitHits;
        public int Gsc45Exec, TalentExec;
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
        };
    }
    static bool OldSame(OldKit a, OldKit b)
    {
        return a.AtomExec == b.AtomExec && a.AtomSteps == b.AtomSteps && a.AtomApplied == b.AtomApplied && a.AtomStunned == b.AtomStunned && a.AtomBuffed == b.AtomBuffed
            && a.AtomDeclined == b.AtomDeclined && a.AtomDrift == b.AtomDrift
            && a.RowRuns == b.RowRuns && a.RowSteps == b.RowSteps && a.RowHits == b.RowHits && a.RowDeclined == b.RowDeclined && a.RowDrift == b.RowDrift
            && a.RowHeals == b.RowHeals && a.RowHealActual == b.RowHealActual && a.RowStatHits == b.RowStatHits && a.RowTraitHits == b.RowTraitHits
            && a.Gsc45Exec == b.Gsc45Exec && a.TalentExec == b.TalentExec;
    }
    static string OldText(OldKit k)
    {
        return "atom=" + k.AtomExec + "/" + k.AtomSteps + "/" + k.AtomApplied + "/" + k.AtomBuffed + "/" + k.AtomStunned + "/" + k.AtomDeclined + "/drift" + k.AtomDrift
            + " rowComposer=" + k.RowRuns + "/" + k.RowSteps + "/" + k.RowHits + "/" + k.RowDeclined + "/" + k.RowDrift
            + " gsc45=" + k.Gsc45Exec + " talent=" + k.TalentExec;
    }
    static void ResetAllCounters()
    {
        ResetMine();
        RuleCore.ResetStructuredAtomForTest();
        RuleCore.ResetStructuredAtomRowComposerForTest();
        RuleCore.ResetStructuredGsc45ForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
    }

    // ── 夹具（id 均带 B528_ 前缀；全部走真卡池）──
    static CardDef Get(string id)
    {
        if (_pool == null) return null;
        for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B528_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef PlainTactic(string id) { var c = new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0); c.AttachCardTraits(new string[0]); return c; }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B528_HERO0") }, new List<CardDef> { Hero("B528_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static BattleContext Ready(int seed)
    {
        var ctx = Ctx(seed);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    static void ClearHandsDiscards(BattleContext ctx)
    {
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Discard.Clear(); }
    }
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
    static int PlayUnitFromHand(BattleContext ctx, int seat, CardDef card, int targetSlot, out int placed)
    {
        placed = -1;
        if (ctx == null || card == null) return -999;
        ctx.Players[seat].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[seat].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, seat, idx, targetSlot, out placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static void FullRound(BattleContext ctx)
    {
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
    }
    static void FillRandom(BattleContext ctx, int value) { for (int i = 0; i < ctx.RandomNumbers.Length; i++) ctx.RandomNumbers[i] = value; }
    static void SetRolls(BattleContext ctx, int startCursor, params int[] raw)
    {
        for (int k = 0; k < raw.Length; k++) ctx.RandomNumbers[(startCursor + k) % ctx.RandomNumbers.Length] = raw[k];
    }
    static int CountSignals(BattleContext ctx, EvtKind kind) { int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) n++; } return n; }
    static BattleEvent FirstSignal(BattleContext ctx, EvtKind kind) { for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == kind) return e; } return null; }
    static int CountSpellType(List<CardInstance> list, int spellType) { int n = 0; for (int i = 0; i < list.Count; i++) { var x = list[i]; if (x != null && x.Card != null && x.Card.SpellType == spellType) n++; } return n; }
    static int LogContains(BattleContext ctx, int from, string needle)
    {
        int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n;
    }
    static string EvAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }

    // ==================================================================================================
    //  DATA：全池恰认领 5 卡 7 行；runtime/truth 快照；邻形/部分卡/旧 owner 零抢占、零 Drift
    // ==================================================================================================
    static RuleCore.StructuredChoiceCa100Snapshot SnapOf(RuleCore.StructuredChoiceCa100Snapshot[] snaps, string id)
    {
        if (snaps == null) return null;
        for (int i = 0; i < snaps.Length; i++) if (snaps[i] != null && snaps[i].CardId == id) return snaps[i];
        return null;
    }
    static bool SeqEq(string[] a, string[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        return true;
    }
    static bool AllEq(int[] a, int v) { if (a == null) return false; for (int i = 0; i < a.Length; i++) if (a[i] != v) return false; return true; }
    static string[] Repeat(string[] a, int times)
    {
        var l = new List<string>(); for (int t = 0; t < times; t++) l.AddRange(a); return l.ToArray();
    }

    static void SectionData(OwnerAssertReporter R)
    {
        ResetMine();
        R.Ok(_pool != null && _pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
        R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);

        var snaps = RuleCore.StructuredChoiceCa100SnapshotsForTest();
        var snapIds = new List<string>();
        if (snaps != null) for (int i = 0; i < snaps.Length; i++) if (snaps[i] != null) snapIds.Add(snaps[i].CardId);
        snapIds.Sort(StringComparer.Ordinal);
        R.Ok(snaps != null && snaps.Length == 5 && string.Join(",", snapIds.ToArray()) == "EC52,GSC15,GSC27,GSC7,GSC70", "DATA.snapshots.exactly5cards(EC52,GSC15,GSC27,GSC7,GSC70)", "n=" + (snaps == null ? -1 : snaps.Length) + " ids=" + string.Join(",", snapIds.ToArray()));
        int totalRows = 0; if (snaps != null) for (int i = 0; i < snaps.Length; i++) if (snaps[i] != null) totalRows += snaps[i].Rows;
        R.Ok(totalRows == 7, "DATA.snapshots.totalRows=7(EC52x3+4unitsx1)", "rows=" + totalRows);

        var ec52 = Get(EC52); var g15 = Get(GSC15); var g7 = Get(GSC7); var g27 = Get(GSC27); var g70 = Get(GSC70);
        R.Ok(ec52 != null && g15 != null && g7 != null && g27 != null && g70 != null, "DATA.fiveCardsInRealPool");
        if (ec52 == null || g15 == null || g7 == null || g27 == null || g70 == null) return;

        // 运行时卡面（truth 真值旁证）
        R.Ok(ec52.Name == "Mercurial Host" && ec52.Cost == 4 && ec52.CardType == 20 && !ec52.IsUnit && ec52.SpellType == 0, "DATA.card.EC52.MercurialHost.cost4.tactic.cardType20.spellType0", "name=" + ec52.Name + " cost=" + ec52.Cost + " type=" + ec52.CardType + " unit=" + ec52.IsUnit);
        R.Ok(g15.Name == "Acolyte Specialist" && g15.Cost == 4 && g15.CardType == 0 && g15.IsUnit && g15.Attack == 2 && g15.RangedAttack == 5 && g15.Health == 5 && g15.Has(KAmbush), "DATA.card.GSC15.AcolyteSpecialist.cost4.2/5/5.Ambush", "name=" + g15.Name + " cost=" + g15.Cost + " " + g15.Attack + "/" + g15.RangedAttack + "/" + g15.Health);
        R.Ok(g7.Name == "Neophyte Hybrid" && g7.Cost == 2 && g7.CardType == 0 && g7.IsUnit && g7.Attack == 1 && g7.RangedAttack == 3 && g7.Health == 3 && g7.Has(KAmbush), "DATA.card.GSC7.NeophyteHybrid.cost2.1/3/3.Ambush", "name=" + g7.Name + " cost=" + g7.Cost + " " + g7.Attack + "/" + g7.RangedAttack + "/" + g7.Health);
        R.Ok(g27.Name == "Achilles Ridgerunner" && g27.Cost == 6 && g27.CardType == 0 && g27.IsUnit && g27.Attack == 3 && g27.RangedAttack == 5 && g27.Health == 6 && g27.Has(KStrike), "DATA.card.GSC27.AchillesRidgerunner.cost6.3/5/6.Strike", "name=" + g27.Name + " cost=" + g27.Cost + " " + g27.Attack + "/" + g27.RangedAttack + "/" + g27.Health);
        R.Ok(g70.Name == "Jackal Specialist" && g70.Cost == 5 && g70.CardType == 0 && g70.IsUnit && g70.Attack == 3 && g70.RangedAttack == 5 && g70.Health == 5 && g70.Has(KUprising), "DATA.card.GSC70.JackalSpecialist.cost5.3/5/5.Uprising", "name=" + g70.Name + " cost=" + g70.Cost + " " + g70.Attack + "/" + g70.RangedAttack + "/" + g70.Health);

        var se = SnapOf(snaps, EC52);
        R.Ok(se != null && se.Name == "Mercurial Host" && se.CardType == 20 && se.Trigger == 0 && se.Keyword == null && se.Rows == 3
            && se.PlayersAffected != null && se.PlayersAffected.Length == 3 && AllEq(se.PlayersAffected, 10)
            && se.IsForEnemy != null && se.IsForEnemy.Length == 3 && AllEq(se.IsForEnemy, 0)
            && se.FurtherMultiplier != null && se.FurtherMultiplier.Length == 3 && AllEq(se.FurtherMultiplier, 0)
            && SeqEq(se.TemplateIds, Repeat(EcIds, 3)), "DATA.snapshot.EC52.tactic.trigger0.keywordNull.3rows.pa10.enemy0.fm0.ids=6tokensX3order", se == null ? "null" : "rows=" + se.Rows + " tmplN=" + (se.TemplateIds == null ? -1 : se.TemplateIds.Length));
        var s15 = SnapOf(snaps, GSC15);
        R.Ok(s15 != null && s15.Name == "Acolyte Specialist" && s15.CardType == 0 && s15.Trigger == 670 && s15.Keyword == KAmbush && s15.Rows == 1
            && AllEq(s15.PlayersAffected, 20) && AllEq(s15.IsForEnemy, 1) && AllEq(s15.FurtherMultiplier, 0) && SeqEq(s15.TemplateIds, GscIds), "DATA.snapshot.GSC15.unit.trigger670.ambush.1row.pa20.enemy1.fm0.4idsorder", s15 == null ? "null" : "trigger=" + s15.Trigger + " rows=" + s15.Rows);
        var s7 = SnapOf(snaps, GSC7);
        R.Ok(s7 != null && s7.Name == "Neophyte Hybrid" && s7.CardType == 0 && s7.Trigger == 670 && s7.Keyword == KAmbush && s7.Rows == 1
            && AllEq(s7.PlayersAffected, 20) && AllEq(s7.IsForEnemy, 1) && AllEq(s7.FurtherMultiplier, 0) && SeqEq(s7.TemplateIds, GscIds), "DATA.snapshot.GSC7.unit.trigger670.ambush.1row.pa20.enemy1.fm0.4idsorder", s7 == null ? "null" : "trigger=" + s7.Trigger + " rows=" + s7.Rows);
        var s27 = SnapOf(snaps, GSC27);
        R.Ok(s27 != null && s27.Name == "Achilles Ridgerunner" && s27.CardType == 0 && s27.Trigger == 580 && s27.Keyword == KStrike && s27.Rows == 1
            && AllEq(s27.PlayersAffected, 20) && AllEq(s27.IsForEnemy, 1) && AllEq(s27.FurtherMultiplier, 0) && SeqEq(s27.TemplateIds, GscIds), "DATA.snapshot.GSC27.unit.trigger580.strike.1row.pa20.enemy1.fm0.4idsorder", s27 == null ? "null" : "trigger=" + s27.Trigger + " rows=" + s27.Rows);
        var s70 = SnapOf(snaps, GSC70);
        R.Ok(s70 != null && s70.Name == "Jackal Specialist" && s70.CardType == 0 && s70.Trigger == 680 && s70.Keyword == KUprising && s70.Rows == 1
            && AllEq(s70.PlayersAffected, 20) && AllEq(s70.IsForEnemy, 1) && AllEq(s70.FurtherMultiplier, 0) && SeqEq(s70.TemplateIds, GscIds), "DATA.snapshot.GSC70.unit.trigger680.uprising.1row.pa20.enemy1.fm0.4idsorder", s70 == null ? "null" : "trigger=" + s70.Trigger + " rows=" + s70.Rows);

        // 运行期投影：trigger 行 / summon 行逐行对齐 truth
        var idx52 = ec52.TriggerAbilityIndices;
        R.Ok(idx52 != null && idx52.Length == 3 && idx52[0].Ab == 0 && idx52[0].Lg == 0 && idx52[1].Lg == 1 && idx52[2].Lg == 2
            && idx52[0].Trigger == 0 && idx52[1].Trigger == 0 && idx52[2].Trigger == 0 && idx52[0].Ca == 100 && idx52[1].Ca == 100 && idx52[2].Ca == 100
            && idx52[0].Pa == 10 && idx52[1].Pa == 10 && idx52[2].Pa == 10, "DATA.runtime.EC52.3rows.ca100.pa10.trigger0");
        R.Ok(ec52.AbilitySummons != null && ec52.AbilitySummons.Length == 3 && SeqEq(ec52.AbilitySummonAt(0, 0).UnitsToSummon, EcIds) && SeqEq(ec52.AbilitySummonAt(0, 1).UnitsToSummon, EcIds) && SeqEq(ec52.AbilitySummonAt(0, 2).UnitsToSummon, EcIds)
            && ec52.AbilitySummonAt(0, 0).IsForEnemy == 0 && ec52.AbilitySummonAt(0, 1).IsForEnemy == 0 && ec52.AbilitySummonAt(0, 2).IsForEnemy == 0
            && ec52.AbilitySummonAt(0, 0).SummonAllTargets == 0 && ec52.AbilitySummonAt(0, 1).SummonAllTargets == 0 && ec52.AbilitySummonAt(0, 2).SummonAllTargets == 0, "DATA.runtime.EC52.summon3rows.6idsEach.enemy0.all0");
        var i15 = g15.TriggerAbilityIndices; var i7 = g7.TriggerAbilityIndices; var i27 = g27.TriggerAbilityIndices; var i70 = g70.TriggerAbilityIndices;
        R.Ok(i15 != null && i15.Length == 1 && i15[0].Trigger == 670 && i15[0].Ca == 100 && i15[0].Pa == 20
            && g15.AbilitySummonAt(0, 0) != null && g15.AbilitySummonAt(0, 0).IsForEnemy == 1 && SeqEq(g15.AbilitySummonAt(0, 0).UnitsToSummon, GscIds), "DATA.runtime.GSC15.trigger670.ca100.pa20.summon.enemy1.4ids");
        R.Ok(i7 != null && i7.Length == 1 && i7[0].Trigger == 670 && i7[0].Ca == 100 && i7[0].Pa == 20
            && g7.AbilitySummonAt(0, 0) != null && g7.AbilitySummonAt(0, 0).IsForEnemy == 1 && SeqEq(g7.AbilitySummonAt(0, 0).UnitsToSummon, GscIds), "DATA.runtime.GSC7.trigger670.ca100.pa20.summon.enemy1.4ids");
        R.Ok(i27 != null && i27.Length == 1 && i27[0].Trigger == 580 && i27[0].Ca == 100 && i27[0].Pa == 20
            && g27.AbilitySummonAt(0, 0) != null && g27.AbilitySummonAt(0, 0).IsForEnemy == 1 && SeqEq(g27.AbilitySummonAt(0, 0).UnitsToSummon, GscIds), "DATA.runtime.GSC27.trigger580.ca100.pa20.summon.enemy1.4ids");
        R.Ok(i70 != null && i70.Length == 1 && i70[0].Trigger == 680 && i70[0].Ca == 100 && i70[0].Pa == 20
            && g70.AbilitySummonAt(0, 0) != null && g70.AbilitySummonAt(0, 0).IsForEnemy == 1 && SeqEq(g70.AbilitySummonAt(0, 0).UnitsToSummon, GscIds), "DATA.runtime.GSC70.trigger680.ca100.pa20.summon.enemy1.4ids");

        // 所有权：5 正例 + 关键词映射 + 全池精确认领面
        bool ownAll = RuleCore.StructuredChoiceCa100OwnsCardForTest(ec52) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g15) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g7) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g27) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g70);
        R.Ok(ownAll, "DATA.owns.fiveCardsTrue");
        R.Ok(RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g15, KAmbush) && RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g7, KAmbush) && RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g7, "AMBUSH") && RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g27, KStrike) && RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g27, "Strike") && RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g70, KUprising) && RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g70, "UPRISING"),
            "DATA.keyword.owned.perCardTrigger(caseInsensitive)");
        R.Ok(!RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g15, KStrike) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g15, KUprising) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g15, "rally") && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g7, KStrike) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g27, KAmbush) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g27, KUprising) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g70, KAmbush) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g70, KStrike),
            "DATA.keyword.wrongKeywordRejected");
        bool tacticKwAny = false; foreach (var kw in new[] { KAmbush, KStrike, KUprising, "AMBUSH", "rally", "", null }) if (RuleCore.StructuredChoiceCa100OwnsKeywordForTest(ec52, kw)) tacticKwAny = true;
        R.Ok(!tacticKwAny, "DATA.keyword.tacticEC52NotOwnedByAnyKeyword");
        R.Ok(!RuleCore.StructuredChoiceCa100OwnsCardForTest(null) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(null, KAmbush) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g15, null) && !RuleCore.StructuredChoiceCa100OwnsKeywordForTest(g15, ""), "DATA.nullEmptyRejected");

        int total = 0; var claimed = new List<string>();
        for (int i = 0; i < _pool.Count; i++) { var x = _pool[i]; if (x == null) continue; if (RuleCore.StructuredChoiceCa100OwnsCardForTest(x)) { total++; claimed.Add(x.Id); } }
        claimed.Sort(StringComparer.Ordinal);
        R.Ok(total == 5 && string.Join(",", claimed.ToArray()) == "EC52,GSC15,GSC27,GSC7,GSC70", "DATA.pool.exactClaimSet.5cards", "total=" + total + " ids=" + string.Join(",", claimed.ToArray()));
        int kwTotal = 0; var kwClaimed = new List<string>();
        foreach (var pair in new[] { new[] { KAmbush, "GSC15:ambush" }, new[] { KStrike, "GSC27:strike" }, new[] { KUprising, "GSC70:uprising" } })
            for (int i = 0; i < _pool.Count; i++)
            {
                var x = _pool[i]; if (x == null) continue;
                if (RuleCore.StructuredChoiceCa100OwnsKeywordForTest(x, pair[0])) { kwTotal++; if (!kwClaimed.Contains(x.Id + ":" + pair[0])) kwClaimed.Add(x.Id + ":" + pair[0]); }
            }
        kwClaimed.Sort(StringComparer.Ordinal);
        R.Ok(kwTotal == 4 && string.Join(",", kwClaimed.ToArray()) == "GSC15:ambush,GSC27:strike,GSC70:uprising,GSC7:ambush", "DATA.pool.keywordClaimSet.exactly4unitRows", "n=" + kwTotal + " ids=" + string.Join(",", kwClaimed.ToArray()));

        // 邻形 / 部分卡 / 旧 owner 卡 / 模板 token：整卡拒认、零计数、零 Drift
        string[] neighbours = { "EC17", "EC44", "EC45", "GSC16", "GSC40", b9665eadId, "BL23", "BL36", "GSC45", "AM1", "SAU1", "AM10", "TAU67", "TL40", "TL53", "ASH44", "DA36", "GSC29", "GOF61", "GSC9", "GSC5", "GSC37", "GSC25", "GSC20", "GSC11" };
        string bad = "";
        int nbChecked = 0;
        for (int i = 0; i < neighbours.Length; i++)
        {
            var c = Get(neighbours[i]); if (c == null) { bad += neighbours[i] + "(missing) "; continue; }
            nbChecked++;
            if (RuleCore.StructuredChoiceCa100OwnsCardForTest(c)) bad += neighbours[i] + "(claimed) ";
            foreach (var kw in new[] { KAmbush, KStrike, KUprising }) if (RuleCore.StructuredChoiceCa100OwnsKeywordForTest(c, kw)) bad += neighbours[i] + ":" + kw + "(claimedKw) ";
        }
        for (int i = 0; i < EcIds.Length; i++) { var t = Get(EcIds[i]); if (t == null) { bad += "EcToken" + i + "(missing) "; continue; } nbChecked++; if (RuleCore.StructuredChoiceCa100OwnsCardForTest(t)) bad += "EcToken" + i + "(claimed) "; }
        for (int i = 0; i < GscIds.Length; i++) { var t = Get(GscIds[i]); if (t == null) { bad += "GscToken" + i + "(missing) "; continue; } nbChecked++; if (RuleCore.StructuredChoiceCa100OwnsCardForTest(t)) bad += "GscToken" + i + "(claimed) "; }
        R.Ok(bad == "" && nbChecked == neighbours.Length + EcIds.Length + GscIds.Length, "DATA.negative.neighboursPartialOldOwnerCardsAndTokens.allRejected", "checked=" + nbChecked + " bad=" + bad);
        R.Ok(Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0 && Drift == 0, "DATA.readonlyClaimsCountersZeroDriftZero", Counters());

        // 旧 owner 未被抢占
        R.Ok(RuleCore.StructuredTalentGrantOwnsForTest(Get("BL23")) && RuleCore.StructuredTalentGrantOwnsForTest(Get("BL36")) && RuleCore.StructuredGsc45OwnsTacticForTest(Get("GSC45")) && RuleCore.StructuredAtomOwnsSummonFixedForTest(Get("GOF61"), KStrike) && RuleCore.StructuredPilotOwnsKeywordForTest(Get("SAU1"), "artifice"),
            "DATA.boundary.oldOwnersStillOwn.BL23/BL36(TalentGrant).GSC45.gof61strike(atom v17).SAU1artifice(pilot)");
        R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(g15, KAmbush) && RuleCore.StructuredAtomKeywordForCardForTest(g15) == null && !RuleCore.StructuredAtomOwnsTacticBodyForTest(ec52) && RuleCore.StructuredAtomCountersForTest.Contains("executions=0"), "DATA.boundary.oldAtomGenericPredicatesUnchangedForNewCards", RuleCore.StructuredAtomCountersForTest + " / " + Counters());
        ResetMine();
        R.Ok(Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0 && Drift == 0, "DATA.resetClearsCounters", Counters());
    }
    const string b9665eadId = "b9665eadf1207ff49bcf0a730b0b7f9d";

    // ==================================================================================================
    //  TRUTH：live truth 逐叶突变（OwnerDriftMatrix 自动全叶）+ 手工数组/行数/卡级/翻转 负例
    // ==================================================================================================
    static void SectionTruthDrift(OwnerAssertReporter R)
    {
        string[] ids = { EC52, GSC15, GSC7, GSC27, GSC70 };
        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i]; var card = Get(id);
            ResetMine();
            bool baseOwns = RuleCore.StructuredChoiceCa100OwnsCardForTest(card);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredChoiceCa100OwnsCardForTest(card); }, delegate(string path) { ResetMine(); });
            R.Ok(baseOwns && BadCount(bad) == 0, "TRUTH.matrix." + id + ".everyNumericStringLeafMutatedRejected", "baseOwns=" + baseOwns + " bad=" + OwnerDriftMatrix.Join(bad));
            ResetMine();
            R.Ok(RuleCore.StructuredChoiceCa100OwnsCardForTest(card), "TRUTH.matrix." + id + ".restoredStillOwned");
        }
        ResetMine();

        // 手工负例：数组元素/长度（OwnerDriftMatrix 不展开数组）+ 行数 + 卡级 + 语义翻转
        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i]; var card = Get(id); var tc = CardAbilitiesTruth.Find(id); var ab = tc.abilities[0]; var lg = ab.logic[0]; var sm = lg.summon;
            var origIds = sm.unitsToSummon;
            Mut(R, id, "unitsToSummon.len1", delegate { sm.unitsToSummon = new[] { origIds[0] }; }, delegate { sm.unitsToSummon = origIds; });
            Mut(R, id, "unitsToSummon.empty", delegate { sm.unitsToSummon = new string[0]; }, delegate { sm.unitsToSummon = origIds; });
            Mut(R, id, "unitsToSummon.null", delegate { sm.unitsToSummon = null; }, delegate { sm.unitsToSummon = origIds; });
            Mut(R, id, "unitsToSummon.nullElement", delegate { var c = (string[])origIds.Clone(); c[0] = null; sm.unitsToSummon = c; }, delegate { sm.unitsToSummon = origIds; });
            Mut(R, id, "unitsToSummon.emptyStringElement", delegate { var c = (string[])origIds.Clone(); c[0] = ""; sm.unitsToSummon = c; }, delegate { sm.unitsToSummon = origIds; });
            Mut(R, id, "unitsToSummon.swappedOrder", delegate { var c = (string[])origIds.Clone(); var t = c[0]; c[0] = c[1]; c[1] = t; sm.unitsToSummon = c; }, delegate { sm.unitsToSummon = origIds; });
            Mut(R, id, "unitsToSummon.addedDuplicate", delegate { var c = new List<string>(origIds); c.Add(origIds[0]); sm.unitsToSummon = c.ToArray(); }, delegate { sm.unitsToSummon = origIds; });

            int origEnemy = sm.isForEnemy;
            Mut(R, id, "summon.isForEnemy.flipped", delegate { sm.isForEnemy = origEnemy == 0 ? 1 : 0; }, delegate { sm.isForEnemy = origEnemy; });
            int origPa = lg.playersAffected;
            Mut(R, id, "playersAffected.flipped10to20", delegate { lg.playersAffected = origPa == 10 ? 20 : 10; }, delegate { lg.playersAffected = origPa; });
            int origCa = lg.chosenAbility;
            Mut(R, id, "chosenAbility.knownOther70", delegate { lg.chosenAbility = 70; }, delegate { lg.chosenAbility = origCa; });
            Mut(R, id, "chosenAbility.zero", delegate { lg.chosenAbility = 0; }, delegate { lg.chosenAbility = origCa; });
            int origFm = lg.furtherMultiplier;
            Mut(R, id, "furtherMultiplier.8", delegate { lg.furtherMultiplier = 8; }, delegate { lg.furtherMultiplier = origFm; });

            // 行数：EC52 砍一行/加一行；单行卡复制一行 ⇒ runtime 行数不符（Drift 路径）拒认
            var origLogic = ab.logic;
            if (origLogic.Length > 1) Mut(R, id, "logic.dropLastRow", delegate { var l = new List<CardAbilitiesTruth.LogicDto>(origLogic); l.RemoveAt(l.Count - 1); ab.logic = l.ToArray(); }, delegate { ab.logic = origLogic; });
            Mut(R, id, "logic.duplicateExtraRow", delegate { var l = new List<CardAbilitiesTruth.LogicDto>(origLogic); l.Add(origLogic[0]); ab.logic = l.ToArray(); }, delegate { ab.logic = origLogic; });

            // 目标 select / 数组条件的非空（CriteriaDto 数组叶不在 OwnerDriftMatrix 自动面里）
            var origCrit = lg.targetCriteria;
            bool origCritWasNull = origCrit == null;
            int origCritSelect = origCrit != null ? origCrit.selectFromChooseResolution : 0;
            CriteriaDtoMut(R, id, "targetCriteria.selectFromChooseResolution1", delegate { var c = origCrit ?? new CardAbilitiesTruth.CriteriaDto(); c.selectFromChooseResolution = 1; lg.targetCriteria = c; }, delegate { if (origCrit != null) origCrit.selectFromChooseResolution = origCritSelect; lg.targetCriteria = origCritWasNull ? null : origCrit; });
            if (origCrit != null && (origCrit.spellType == 230 || origCrit.spellType == 260))
            {
                int origSpell = origCrit.spellType;
                Mut(R, id, "targetCriteria.spellTypeCrossAllowedShape(" + origSpell + ")→other", delegate { origCrit.spellType = origSpell == 260 ? 230 : 260; }, delegate { origCrit.spellType = origSpell; });
            }
            CriteriaDtoMut(R, id, "targetCriteria.filterSpecificCardsNonEmpty", delegate { var c = origCrit ?? new CardAbilitiesTruth.CriteriaDto(); c.filterSpecificCards = new[] { "x" }; lg.targetCriteria = c; }, delegate { if (origCrit != null) origCrit.filterSpecificCards = null; lg.targetCriteria = origCrit; });
            var origMult = lg.multiplier;
            bool origMultWasNull = origMult == null;
            Mut(R, id, "multiplier.targetsAffected150", delegate { var c = origMult ?? new CardAbilitiesTruth.CriteriaDto(); c.targetsAffected = 150; lg.multiplier = c; }, delegate { if (origMult != null) origMult.targetsAffected = 0; lg.multiplier = origMult; });
            CriteriaDtoMut(R, id, "multiplier.filterSpecificCardsNonEmpty", delegate { var c = origMult ?? new CardAbilitiesTruth.CriteriaDto(); c.filterSpecificCards = new[] { "x" }; lg.multiplier = c; }, delegate { if (origMult != null) origMult.filterSpecificCards = null; lg.multiplier = origMult; });

            // 卡级 truth 叶
            string origName = tc.name; Mut(R, id, "card.nameMutated", delegate { tc.name = origName + "X"; }, delegate { tc.name = origName; });
            string origId = tc.id; Mut(R, id, "card.idMutated", delegate { tc.id = origId + "X"; }, delegate { tc.id = origId; });
            int origType = tc.cardType; Mut(R, id, "card.cardTypeFlipped", delegate { tc.cardType = origType == 0 ? 20 : 0; }, delegate { tc.cardType = origType; });
            Mut(R, id, "card.hasActiveAbility1", delegate { tc.hasActiveAbility = 1; }, delegate { tc.hasActiveAbility = 0; });
            Mut(R, id, "card.hasAlternativeAbility1", delegate { tc.hasAlternativeAbility = 1; }, delegate { tc.hasAlternativeAbility = 0; });
            Mut(R, id, "card.targeted1", delegate { tc.targeted = 1; }, delegate { tc.targeted = 0; });
            var origAbs = tc.abilities;
            Mut(R, id, "abilities.null", delegate { tc.abilities = null; }, delegate { tc.abilities = origAbs; });
        }
        ResetMine();
        bool allBack = true; string whyBack = "";
        foreach (var id in ids)
        {
            string why = RuleCore.StructuredChoiceCa100WhyForTest(Get(id));
            if (why != "owned") { allBack = false; whyBack += id + "=" + why + "; "; }
        }
        R.Ok(allBack && Drift == 0, "TRUTH.afterAllManualRestores.allFiveOwnedAgainNoDrift", Counters() + " " + whyBack);
    }
    static int BadCount(List<string> bad) { return bad == null ? -1 : bad.Count; }
    static void Mut(OwnerAssertReporter R, string id, string label, Action mutate, Action restore)
    {
        ResetMine();
        bool owns = true; string detail = "";
        mutate();
        try { owns = RuleCore.StructuredChoiceCa100OwnsCardForTest(Get(id)); detail = Counters(); }
        finally { restore(); }
        R.Ok(!owns && Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0, "TRUTH.neg." + id + "." + label + ".rejectedZeroExec", detail);
        ResetMine();
    }
    static void CriteriaDtoMut(OwnerAssertReporter R, string id, string label, Action mutate, Action restore)
    {
        // 同 Mut；单独命名只为读日志清楚
        Mut(R, id, label, mutate, restore);
    }

    // ==================================================================================================
    //  NEG：truth 篡改后走生产入口 ⇒ 本 owner 拒认、零计数、零状态、零 RNG（整卡回落旧路，不半执行）
    // ==================================================================================================
    static void SectionNegativeBehavior(OwnerAssertReporter R)
    {
        var ec = Get(EC52); var tc = CardAbilitiesTruth.Find(EC52); var ab = tc.abilities[0]; var lg = ab.logic[0]; var sm = lg.summon;
        string[] labels = { "unitsToSummon.len1", "all1", "fm1", "multiplier150", "targetSelect1", "chosenAbility70", "unknownSiblingCa30Row", "duplicateRowRuntimeDrift" };
        for (int k = 0; k < labels.Length; k++)
        {
            ResetAllCounters();
            var ctx = Ready(528000 + k); ClearHandsDiscards(ctx); ctx.Players[0].Energy = 20; ctx.Players[0].MaxEnergy = 20;
            int ri0 = ctx.RandomNumbersIndex; int h0 = ctx.Players[0].Hand.Count, h1 = ctx.Players[1].Hand.Count, d0 = ctx.Players[0].Discard.Count, d1 = ctx.Players[1].Discard.Count, deck0 = ctx.Players[0].Deck.Count, deck1 = ctx.Players[1].Deck.Count;
            FillRandom(ctx, 0);
            var origIds = sm.unitsToSummon; var origAll = sm.summonAllTargets; int origFm = lg.furtherMultiplier; var origMult = lg.multiplier; var origCrit = lg.targetCriteria; int origCa = lg.chosenAbility; var origLogic = ab.logic;
            Action restore = delegate { sm.unitsToSummon = origIds; sm.summonAllTargets = origAll; lg.furtherMultiplier = origFm; lg.multiplier = origMult; lg.targetCriteria = origCrit; lg.chosenAbility = origCa; ab.logic = origLogic; };
            if (k == 0) sm.unitsToSummon = new[] { origIds[0] };
            else if (k == 1) sm.summonAllTargets = 1;
            else if (k == 2) lg.furtherMultiplier = 1;
            else if (k == 3) lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150 };
            else if (k == 4) { var c = origCrit ?? new CardAbilitiesTruth.CriteriaDto(); c.selectFromChooseResolution = 1; lg.targetCriteria = c; }
            else if (k == 5) lg.chosenAbility = 70;
            else if (k == 6) ab.logic = new[] { origLogic[0], new CardAbilitiesTruth.LogicDto { chosenAbility = 30 } };
            else if (k == 7) ab.logic = new[] { origLogic[0], origLogic[1], origLogic[2], origLogic[2] };
            int fired = -9; bool claimed = true;
            try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, ec, null, out fired); }
            finally { if (origCrit != null) origCrit.selectFromChooseResolution = 0; restore(); }
            R.Ok(!claimed && fired == 0 && Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0
                && ctx.RandomNumbersIndex == ri0 && ctx.Players[0].Hand.Count == h0 && ctx.Players[1].Hand.Count == h1
                && ctx.Players[0].Discard.Count == d0 && ctx.Players[1].Discard.Count == d1 && ctx.Players[0].Deck.Count == deck0 && ctx.Players[1].Deck.Count == deck1
                && CountSpellType(ctx.Players[0].Hand, TraceElixir) == 0 && CountSpellType(ctx.Players[1].Hand, TraceSabotage) == 0,
                "NEG.tactic.EC52." + labels[k] + ".declinedZeroCountersZeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " h0=" + ctx.Players[0].Hand.Count + "/" + h0 + " d0=" + ctx.Players[0].Discard.Count + "/" + d0 + " " + Counters());
        }

        // 部队关键词路：GSC70/uprising truth 篡改（unitsToSummon 单模板 / all=1 / fm=1 / multiplier）⇒ 拒认零状态零 RNG
        var g70 = Get(GSC70); var t70 = CardAbilitiesTruth.Find(GSC70); var a70 = t70.abilities[0]; var l70 = a70.logic[0]; var s70 = l70.summon;
        string[] kLabels = { "unitsToSummon.len1", "all1", "fm1", "multiplier150" };
        for (int k = 0; k < kLabels.Length; k++)
        {
            ResetAllCounters();
            var ctx = Ready(528100 + k); var u = Place(ctx, 0, 3, g70); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
            p0.Energy = 20; int ri0 = ctx.RandomNumbersIndex; int h0 = p0.Hand.Count, h1 = p1.Hand.Count, d1 = p1.Discard.Count; int hp = u.Health; int sab0 = ctx.Tally.SabotageOf(0);
            var oi = s70.unitsToSummon; int oa = s70.summonAllTargets; int ofm = l70.furtherMultiplier; var om = l70.multiplier;
            Action restore = delegate { s70.unitsToSummon = oi; s70.summonAllTargets = oa; l70.furtherMultiplier = ofm; l70.multiplier = om; };
            if (k == 0) s70.unitsToSummon = new[] { oi[0] };
            else if (k == 1) s70.summonAllTargets = 1;
            else if (k == 2) l70.furtherMultiplier = 1;
            else if (k == 3) l70.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 150 };
            int fired = -9; bool claimed = true;
            try { claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, KUprising, null, out fired); }
            finally { restore(); }
            R.Ok(!claimed && fired == 0 && Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0 && ctx.RandomNumbersIndex == ri0 && p0.Hand.Count == h0 && p1.Hand.Count == h1 && p1.Discard.Count == d1 && ctx.Tally.SabotageOf(0) == sab0 && u.Health == hp && u.Attack == 3 && u.RangedAttack == 5,
                "NEG.keyword.GSC70.uprising." + kLabels[k] + ".declinedZeroCountersZeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " p1hand=" + p1.Hand.Count + "/" + h1 + " " + Counters());
        }
        ResetMine();
    }

    // ==================================================================================================
    //  DRIFT（运行期投影）：truth 通过但 runtime 行/载荷/准则漂移 ⇒ kit.Drift + 拒认；恢复后仍认领
    // ==================================================================================================
    static void DriftMut(OwnerAssertReporter R, string label, CardDef card, Action mutate, Action restore)
    {
        ResetMine();
        bool owns = true; string detail = "";
        mutate();
        try { owns = RuleCore.StructuredChoiceCa100OwnsCardForTest(card); detail = Counters(); }
        finally { restore(); }
        R.Ok(!owns && Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0 && Drift >= 1, "DRIFT.runtime." + label + ".rejectedWithDriftCounter", detail);
        ResetMine();
        R.Ok(RuleCore.StructuredChoiceCa100OwnsCardForTest(card) && Drift == 0, "DRIFT.runtime." + label + ".restoredOwnsAgain");
        ResetMine();
    }
    static void SectionRuntimeDrift(OwnerAssertReporter R)
    {
        var ec = Get(EC52); var g15 = Get(GSC15); var g7 = Get(GSC7); var g27 = Get(GSC27); var g70 = Get(GSC70);

        int c0 = ec.TriggerAbilityIndices[0].Ca; DriftMut(R, "EC52.triggerRows[0].Ca100to70", ec, delegate { ec.TriggerAbilityIndices[0].Ca = 70; }, delegate { ec.TriggerAbilityIndices[0].Ca = c0; });
        int p0 = ec.TriggerAbilityIndices[0].Pa; DriftMut(R, "EC52.triggerRows[0].Pa10to99", ec, delegate { ec.TriggerAbilityIndices[0].Pa = 99; }, delegate { ec.TriggerAbilityIndices[0].Pa = p0; });
        int t0 = ec.TriggerAbilityIndices[1].Trigger; DriftMut(R, "EC52.triggerRows[1].Trigger0to1", ec, delegate { ec.TriggerAbilityIndices[1].Trigger = 1; }, delegate { ec.TriggerAbilityIndices[1].Trigger = t0; });
        int t15 = g15.TriggerAbilityIndices[0].Trigger; DriftMut(R, "GSC15.triggerRows[0].Trigger670to580", g15, delegate { g15.TriggerAbilityIndices[0].Trigger = 580; }, delegate { g15.TriggerAbilityIndices[0].Trigger = t15; });
        int l27 = g27.TriggerAbilityIndices[0].Lg; DriftMut(R, "GSC27.triggerRows[0].Lg0to1", g27, delegate { g27.TriggerAbilityIndices[0].Lg = 1; }, delegate { g27.TriggerAbilityIndices[0].Lg = l27; });
        int l70 = g70.TriggerAbilityIndices[0].Lg; DriftMut(R, "GSC70.triggerRows[0].Lg0to1", g70, delegate { g70.TriggerAbilityIndices[0].Lg = 1; }, delegate { g70.TriggerAbilityIndices[0].Lg = l70; });

        int e52 = ec.AbilitySummons[0].IsForEnemy; DriftMut(R, "EC52.summon[0].IsForEnemy0to1", ec, delegate { ec.AbilitySummons[0].IsForEnemy = 1; }, delegate { ec.AbilitySummons[0].IsForEnemy = e52; });
        int e15 = g15.AbilitySummons[0].IsForEnemy; DriftMut(R, "GSC15.summon[0].IsForEnemy1to0", g15, delegate { g15.AbilitySummons[0].IsForEnemy = 0; }, delegate { g15.AbilitySummons[0].IsForEnemy = e15; });
        int a52 = ec.AbilitySummons[0].SummonAllTargets; DriftMut(R, "EC52.summon[0].all0to1", ec, delegate { ec.AbilitySummons[0].SummonAllTargets = 1; }, delegate { ec.AbilitySummons[0].SummonAllTargets = a52; });
        int cap15 = g15.AbilitySummons[0].CreateAtPos; DriftMut(R, "GSC15.summon[0].createAtPos0to1", g15, delegate { g15.AbilitySummons[0].CreateAtPos = 1; }, delegate { g15.AbilitySummons[0].CreateAtPos = cap15; });
        string id0 = g7.AbilitySummons[0].UnitsToSummon[0]; DriftMut(R, "GSC7.summon[0].ids[0]replaced", g7, delegate { g7.AbilitySummons[0].UnitsToSummon[0] = g7.AbilitySummons[0].UnitsToSummon[1]; }, delegate { g7.AbilitySummons[0].UnitsToSummon[0] = id0; });
        string ecId2 = ec.AbilitySummons[2].UnitsToSummon[5]; DriftMut(R, "EC52.summon[2].ids[5]replaced", ec, delegate { ec.AbilitySummons[2].UnitsToSummon[5] = ec.AbilitySummons[2].UnitsToSummon[4]; }, delegate { ec.AbilitySummons[2].UnitsToSummon[5] = ecId2; });

        var crit52 = ec.AbilityTargetCriteriaAt(0, 0); DriftMut(R, "EC52.targetCriteria(0,0).selectFromChooseResolution0to1", ec, delegate { crit52.SelectFromChooseResolution = 1; }, delegate { crit52.SelectFromChooseResolution = 0; });
        int sp52 = crit52.SpellType; DriftMut(R, "EC52.targetCriteria(0,0).SpellType260to230", ec, delegate { crit52.SpellType = 230; }, delegate { crit52.SpellType = sp52; });
        int fr52 = crit52.FriendlyUnits; DriftMut(R, "EC52.targetCriteria(0,0).FriendlyUnits1to0", ec, delegate { crit52.FriendlyUnits = 0; }, delegate { crit52.FriendlyUnits = fr52; });
        var crit7 = g7.AbilityTargetCriteriaAt(0, 0); DriftMut(R, "GSC7.targetCriteria(0,0).selectFromChooseResolution0to1", g7, delegate { crit7.SelectFromChooseResolution = 1; }, delegate { crit7.SelectFromChooseResolution = 0; });
        var crit70 = g70.AbilityTargetCriteriaAt(0, 0); DriftMut(R, "GSC70.targetCriteria(0,0).selectFromChooseResolution0to1", g70, delegate { crit70.SelectFromChooseResolution = 1; }, delegate { crit70.SelectFromChooseResolution = 0; });

        // 合成漂移卡：同 id/名/费用但没有任何运行期载荷（手写夹具形态）⇒ 运行期投影拒认 + Drift
        ResetMine();
        var fake = new CardDef("EC52", "Mercurial Host", "tactic", "", "common", "EmperorsChildren", 4, 0, 0, 0);
        bool fakeOwns = RuleCore.StructuredChoiceCa100OwnsCardForTest(fake);
        R.Ok(!fakeOwns && Drift >= 1 && Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0, "DRIFT.runtime.fakeCardDefNoPayload.rejectedWithDrift", "owns=" + fakeOwns + " " + Counters());
        ResetMine();
        var fakeWrongName = new CardDef("EC52", "Mercurial Host X", "tactic", "", "common", "EmperorsChildren", 4, 0, 0, 0);
        R.Ok(!RuleCore.StructuredChoiceCa100OwnsCardForTest(fakeWrongName) && Drift >= 1, "DRIFT.runtime.fakeCardDefWrongName.rejectedWithDrift", Counters());
        ResetMine();
        R.Ok(ec != null && g15 != null && g7 != null && g27 != null && g70 != null && RuleCore.StructuredChoiceCa100OwnsCardForTest(ec) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g15) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g7) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g27) && RuleCore.StructuredChoiceCa100OwnsCardForTest(g70) && Drift == 0 && Exec == 0, "DRIFT.afterAllRestores.fiveOwnedAgainZeroDrift", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS_EC52：自然 PlayTactic；3 行 × 每轮一次 GetRandomInt(0,6)；6 模板全可达；重复出牌；多种子
    // ==================================================================================================
    static bool TokensMatch(List<CardInstance> createdList, int[] expectedIdx, string[] ids, string[] names, int spellType, int expectedCount, out string detail)
    {
        detail = "n=" + (createdList == null ? -1 : createdList.Count) + "/" + expectedCount;
        if (createdList == null || createdList.Count != expectedCount) return false;
        for (int i = 0; i < expectedCount; i++)
        {
            var m = createdList[i]; if (m == null || m.Card == null) { detail += " null@" + i; return false; }
            if (m.Card.Id != ids[expectedIdx[i]] || m.Card.Name != names[expectedIdx[i]] || m.Card.SpellType != spellType) { detail += " [" + i + "]=" + m.Card.Id + "/" + m.Card.Name + "/" + m.Card.SpellType; return false; }
        }
        return true;
    }
    static List<CardInstance> Tail(BattleContext ctx, int seat, bool hand, int from)
    {
        var list = hand ? ctx.Players[seat].Hand : ctx.Players[seat].Discard;
        var outp = new List<CardInstance>(); for (int i = from; i < list.Count; i++) outp.Add(list[i]); return outp;
    }

    static void SectionPositiveEc52(OwnerAssertReporter R)
    {
        // (1) 标准正例 + 重复再打一次（同一 ctx，六次随机格取 0..5 ⇒ 六种 Elixir 各出现一次；两轮共 6 张全新实例）
        ResetAllCounters();
        var ctx = Ready(528201); ClearHandsDiscards(ctx); var ps = ctx.Players[0]; var foe = ctx.Players[1]; ps.Energy = 20; ps.MaxEnergy = 20;
        var ec = Get(EC52);
        int p1Hand0 = foe.Hand.Count, p1Disc0 = foe.Discard.Count, p1Deck0 = foe.Deck.Count, p0Deck0 = ps.Deck.Count, p0Disc0 = ps.Discard.Count;
        int ri0 = ctx.RandomNumbersIndex; OldKit ok0 = OldNow(); ctx.ClearSignals();
        int sabTally0 = ctx.Tally.SabotageOf(0), sabTally1 = ctx.Tally.SabotageOf(1);
        FillRandom(ctx, 0); SetRolls(ctx, ri0, 0, 1, 2, 3, 4, 5);

        int inst1, eb1, ea1; int code1 = PlayTacticFromHand(ctx, 0, ec, out inst1, out eb1, out ea1);
        R.Ok(code1 == RuleCodes.OK && eb1 == 20 && ea1 == 16, "POS.EC52.play1.ok.cost4.energy20to16", "code=" + code1 + " energy " + eb1 + "→" + ea1);
        R.Ok(ctx.RandomNumbersIndex - ri0 == 3, "POS.EC52.play1.rngDelta3(oneGetRandomInt(0,6)perRow)", "delta=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(Exec == 1 && Rows == 3 && Created == 3 && Overflow == 0 && Drift == 0, "POS.EC52.play1.counters.exec1.rows3.created3.overflow0.drift0", Counters());
        var handAfter1 = new List<CardInstance>(ps.Hand);
        string det; int[] expA = { 0, 1, 2 };
        R.Ok(TokensMatch(handAfter1, expA, EcIds, EcNames, TraceElixir, 3, out det), "POS.EC52.play1.hand=[AntrakSilk@rng0,Heliotrophos@rng1,Quail@rng2].spellType260.cost0", det);
        bool instOk = true; var seenIds = new HashSet<int>(); if (inst1 > 0) seenIds.Add(inst1);
        for (int i = 0; i < handAfter1.Count; i++) { var m = handAfter1[i]; if (m == null || m.Id <= 0 || !seenIds.Add(m.Id)) instOk = false; else if (m.Card.Cost != 0) instOk = false; }
        R.Ok(instOk, "POS.EC52.play1.threeFreshDistinctInstances(cost0)", det);

        // 第二次出牌：再取 RNG 格 3,4,5；新三张追加在手牌末尾
        int handBefore2 = ps.Hand.Count; int ri1 = ctx.RandomNumbersIndex;
        int inst2, eb2, ea2; int code2 = PlayTacticFromHand(ctx, 0, ec, out inst2, out eb2, out ea2);
        R.Ok(code2 == RuleCodes.OK && eb2 == 16 && ea2 == 12 && ctx.RandomNumbersIndex - ri1 == 3, "POS.EC52.play2.ok.cost4.energy16to12.rngDelta3", "code=" + code2 + " energy " + eb2 + "→" + ea2 + " rngΔ=" + (ctx.RandomNumbersIndex - ri1));
        var handAfter2 = new List<CardInstance>(ps.Hand); var second = handAfter2.GetRange(handBefore2, handAfter2.Count - handBefore2);
        int[] expB = { 3, 4, 5 };
        R.Ok(TokensMatch(second, expB, EcIds, EcNames, TraceElixir, 3, out det), "POS.EC52.play2.appended=[Shivversplint@rng3,Skorflense@rng4,Xylocil@rng5]", det);
        R.Ok(handAfter2.Count == 6 && inst2 > 0 && inst2 != inst1, "POS.EC52.play2.totalHand6.playedInstancesDistinct", "hand=" + handAfter2.Count + " inst1=" + inst1 + " inst2=" + inst2);
        R.Ok(Exec == 2 && Rows == 6 && Created == 6 && Overflow == 0 && Drift == 0 && ctx.RandomNumbersIndex - ri0 == 6, "POS.EC52.twoPlays.counters.exec2.rows6.created6.drift0.rng6", Counters() + " rngΔ=" + (ctx.RandomNumbersIndex - ri0));

        // 每张新实例：全新（>0 且唯一）、createdBy=EC52、模板属于池
        bool freshAll = true, byAll = true; var uniq = new HashSet<int>(); uniq.Add(inst1); uniq.Add(inst2);
        for (int i = 0; i < handAfter2.Count; i++)
        {
            var m = handAfter2[i]; if (m == null || m.Card == null || m.Id <= 0 || !uniq.Add(m.Id)) freshAll = false;
            if (m == null || !ReferenceEquals(ctx.CreatedByOf(m), ec)) byAll = false;
        }
        R.Ok(freshAll, "POS.EC52.sixElixirsAllFreshDistinctInstanceIds(notTemplates/notPlayedCards)", "uniq=" + uniq.Count);
        R.Ok(byAll, "POS.EC52.createdBy.each=EC52CardDef", "all=" + byAll);

        // 原卡离手/进弃牌；敌手/双方牌库/敌弃牌不变；能量只扣卡费；无任何破坏计数/信号（Elixir≠Sabotage）
        R.Ok(ps.Discard.Count == 2 && Tail(ctx, 0, false, 0)[0].Id == inst1 && Tail(ctx, 0, false, 0)[1].Id == inst2 && CountSpellType(ps.Discard, TraceElixir) == 0, "POS.EC52.casterDiscard=[playedEC52#1,playedEC52#2].only", "discard=" + ps.Discard.Count);
        R.Ok(foe.Hand.Count == p1Hand0 && foe.Discard.Count == p1Disc0 && foe.Deck.Count == p1Deck0 && ps.Deck.Count == p0Deck0 && ps.Discard.Count == p0Disc0 + 2, "POS.EC52.enemyHand/Discard/DeckAndCasterDeckUntouched", "foe hand " + foe.Hand.Count + "/" + p1Hand0 + " disc " + foe.Discard.Count + "/" + p1Disc0 + " deck " + foe.Deck.Count + "/" + p1Deck0 + " p0deck " + ps.Deck.Count + "/" + p0Deck0);
        R.Ok(CountSpellType(foe.Hand, TraceSabotage) == 0 && CountSpellType(ps.Hand, TraceSabotage) == 0 && ctx.Tally.SabotageOf(0) == sabTally0 && ctx.Tally.SabotageOf(1) == sabTally1 && CountSignals(ctx, EvtKind.SabotageCreated) == 0, "POS.EC52.noSabotageTallyOrSignal(elixirSpellType260Not230)", "tally=" + ctx.Tally.SabotageOf(0) + "/" + ctx.Tally.SabotageOf(1) + " sig=" + CountSignals(ctx, EvtKind.SabotageCreated));
        OldKit ok1 = OldNow();
        R.Ok(OldSame(ok0, ok1), "POS.EC52.oldCountersZeroDelta(atom/rowComposer/gsc45/talent)", OldText(ok1));

        // 日志：每轮一条 B115 行日志 + 本 owner 总结；旧正文「造不出牌」不再出现（旧路不跑、不双加）
        ctx.Log("__done__");
        R.Ok(LogContains(ctx, 0, "B528·ca100多模板·EC52·row0") == 2 && LogContains(ctx, 0, "B528·ca100多模板·EC52·row1") == 2 && LogContains(ctx, 0, "B528·ca100多模板·EC52·row2") == 2
            && LogContains(ctx, 0, "B528·ca100多模板·EC52：整卡结构化 ca100 多模板随机池 · 3 行") == 2 && LogContains(ctx, 0, "Mercurial Host」造不出牌") == 0 && LogContains(ctx, 0, "有 1 条效果本版没结算") == 0,
            "POS.EC52.logs.twoRunsEachRow0..2+summary.oldTextNotRun", "row0=" + LogContains(ctx, 0, "B528·ca100多模板·EC52·row0") + " oldCreateFail=" + LogContains(ctx, 0, "Mercurial Host」造不出牌"));
        ResetAllCounters();

        // (2) 边界 raw 值（999 % 6 = 3）与大值取模：首张必落到下标 3 Shivversplint，其余按 raw%6
        ResetAllCounters();
        var ctxb = Ready(528202); ClearHandsDiscards(ctxb); ctxb.Players[0].Energy = 20; ctxb.Players[0].MaxEnergy = 20;
        int rib = ctxb.RandomNumbersIndex; FillRandom(ctxb, 0); SetRolls(ctxb, rib, 999, 1003, 1004);   // %6: 3, 1, 2? 1003%6=1, 1004%6=2
        int ib, ebb, eab; int codeb = PlayTacticFromHand(ctxb, 0, ec, out ib, out ebb, out eab);
        int[] expb = { 3, 1, 2 }; string detb = "";
        R.Ok(codeb == RuleCodes.OK && TokensMatch(new List<CardInstance>(ctxb.Players[0].Hand), expb, EcIds, EcNames, TraceElixir, 3, out detb) && ctxb.RandomNumbersIndex - rib == 3 && Exec == 1 && Rows == 3 && Created == 3,
            "POS.EC52.moduloBoundary.raw[999,1003,1004]%6=[3,1,2]→[Shivversplint,Heliotrophos,Quail]", detb + " rngΔ=" + (ctxb.RandomNumbersIndex - rib));
        ResetAllCounters();

        // (3) 多种子自然随机（不填表）：每次出牌恰 3 张、全部来自 6 模板池、实例全新且互异、跨种子覆盖多种模板（非固定某模板）
        var allDistinct = new HashSet<string>(); bool multiOk = true; string multiDetail = "";
        int[] seeds = { 528301, 528302, 528303, 528304, 528305, 528306, 528307, 528308, 528309, 528310, 528311, 528312 };
        for (int s = 0; s < seeds.Length; s++)
        {
            var cx = Ready(seeds[s]); ClearHandsDiscards(cx); cx.Players[0].Energy = 20; cx.Players[0].MaxEnergy = 20;
            int ri = cx.RandomNumbersIndex; int ix, ebx, eax; int codex = PlayTacticFromHand(cx, 0, ec, out ix, out ebx, out eax);
            var h = cx.Players[0].Hand; bool ok = codex == RuleCodes.OK && h.Count == 3 && cx.RandomNumbersIndex - ri == 3 && ebx == 20 && eax == 16 && cx.Players[1].Hand.Count == 0 && cx.Players[0].Discard.Count == 1;
            var ids = new HashSet<int>(); ids.Add(ix);
            for (int i = 0; i < h.Count && ok; i++)
            {
                var m = h[i]; if (m == null || m.Card == null) { ok = false; break; }
                bool known = false; for (int k = 0; k < EcIds.Length; k++) if (m.Card.Id == EcIds[k]) known = true;
                if (!known || m.Card.SpellType != TraceElixir || !ids.Add(m.Id) || !ReferenceEquals(cx.CreatedByOf(m), ec)) { ok = false; break; }
                allDistinct.Add(m.Card.Id);
            }
            if (!ok || Exec != s + 1 || Rows != (s + 1) * 3 || Created != (s + 1) * 3 || Overflow != 0) { multiOk = false; multiDetail += " seed" + seeds[s] + "=FAIL(exec " + Exec + " rows " + Rows + " created " + Created + " hand " + h.Count + ")"; }
        }
        R.Ok(multiOk, "POS.EC52.multiSeed12.everyNaturalPlay3freshPoolTokensFromGetRandomInt", multiDetail);
        R.Ok(allDistinct.Count >= 2 && allDistinct.Count <= 6, "POS.EC52.multiSeed12.templateDiversity(notFixedOneTemplate)", "distinct=" + allDistinct.Count + "/6");
        ResetAllCounters();
    }

    // ==================================================================================================
    //  POS_GSC：自然 PlayCard 部署 → 真实触发（Ambush 翻开 / Strike 攻击 / Uprising 后续部署）→ 敌手得 1 张随机 Sabotage
    // ==================================================================================================
    sealed class GscPos { public string Id, Name, Kw; public int Kind; }   // Kind: 0 Ambush(670) 1 Strike(580) 2 Uprising(680)

    static void PositiveAmbush(OwnerAssertReporter R, string id, int rollRaw, int expIdx, int seed)
    {
        ResetAllCounters();
        var card = Get(id); var tmplIds = GscIds;
        var ctx = Ready(seed); ClearHandsDiscards(ctx); var ps = ctx.Players[0]; var foe = ctx.Players[1]; ps.Energy = 20; ps.MaxEnergy = 20;
        int rngBeforePlay = ctx.RandomNumbersIndex;
        int placed; int code = PlayUnitFromHand(ctx, 0, card, 3, out placed);
        var u = placed >= 0 ? ps.Board[placed] : null;
        bool ambushStat = id == GSC7 ? (u.Attack == 1 && u.RangedAttack == 3 && u.Health == 3) : (u.Attack == 2 && u.RangedAttack == 5 && u.Health == 5);
        R.Ok(code == RuleCodes.OK && placed == 3 && u != null && u.Card.Id == id && ps.Energy == 20 - card.Cost && u.FaceDown && u.Has(KAmbush) && ambushStat, "POS." + id + ".naturalPlayCard.landsFaceDownAmbush.printedStats.cost" + card.Cost, "code=" + code + " placed=" + placed + " energy=" + ps.Energy + (u == null ? "" : " atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health + " fd=" + u.FaceDown));
        R.Ok(Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0 && ctx.RandomNumbersIndex == rngBeforePlay && foe.Hand.Count == 0 && ctx.Tally.SabotageOf(0) == 0 && CountSignals(ctx, EvtKind.SabotageCreated) == 0,
            "POS." + id + ".deployAlone.noTriggerNoTokenNoRngNoCounters", Counters() + " foeHand=" + foe.Hand.Count + " rngCursor=" + ctx.RandomNumbersIndex);
        if (u == null) return;
        OldKit ok0 = OldNow();
        FullRound(ctx); u = ps.Board[placed];
        int foeHandBefore = foe.Hand.Count, foeDiscBefore = foe.Discard.Count, p0HandBefore = ps.Hand.Count, p0DiscBefore = ps.Discard.Count, foeDeckBefore = foe.Deck.Count, p0DeckBefore = ps.Deck.Count;
        R.Ok(u != null && u.FaceDown && u.Has(KAmbush) && Exec == 0 && foeHandBefore >= 0 && CountSpellType(foe.Hand, TraceSabotage) == 0 && ctx.Tally.SabotageOf(0) == 0, "POS." + id + ".nextOwnTurnStillFaceDownNoTriggerNoTokenYet", "foeHand=" + foeHandBefore + " " + Counters());
        int ri0 = ctx.RandomNumbersIndex; int hpBefore = foe.Warlord.Health; int atkPrinted = u.Attack;
        FillRandom(ctx, 999); SetRolls(ctx, ri0, rollRaw);
        ctx.ClearSignals();
        int ac = RuleCore.DeclareAttack(ctx, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctx);
        u = ps.Board[placed];
        R.Ok(ac == RuleCodes.OK && u != null && u.IsAlive && !u.FaceDown && !u.Has(KAmbush), "POS." + id + ".realDeclareAttack.revealsConsumesAmbush", "rc=" + ac + (u == null ? "" : " fd=" + u.FaceDown + " ambush=" + u.Has(KAmbush)));
        R.Ok(u != null && u.Attack == atkPrinted && u.Attack == (id == GSC7 ? 1 : 2) && u.RangedAttack == (id == GSC7 ? 3 : 5) && u.Health == (id == GSC7 ? 3 : 5), "POS." + id + ".residueBuffNotApplied(statsStillPrinted.atk/rng)", u == null ? "null" : "atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health);
        R.Ok(foe.Warlord.Health == hpBefore - atkPrinted, "POS." + id + ".continuationAttackDealsPrintedAttack" + atkPrinted, "hero1 " + hpBefore + "→" + foe.Warlord.Health);
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1, "POS." + id + ".exactlyOneGetRandomInt(0,4).delta1", "delta=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(foe.Hand.Count == foeHandBefore + 1 && foe.Discard.Count == foeDiscBefore && ps.Hand.Count == p0HandBefore && ps.Discard.Count == p0DiscBefore && foe.Deck.Count == foeDeckBefore && ps.Deck.Count == p0DeckBefore,
            "POS." + id + ".enemyHand+1.othersHandDiscardDeckUnchanged", "foeHand " + foeHandBefore + "→" + foe.Hand.Count + " p0hand=" + ps.Hand.Count + "/" + p0HandBefore + " p0disc=" + ps.Discard.Count + "/" + p0DiscBefore);
        var made = foe.Hand.Count > foeHandBefore ? foe.Hand[foe.Hand.Count - 1] : null;
        bool tokenOk = made != null && made.Card != null && made.Card.Id == tmplIds[expIdx] && made.Card.Name == GscNames[expIdx] && made.Card.SpellType == TraceSabotage && made.Card.Subtype == "Sabotage" && made.Id > 0 && made.Id != u.InstanceId;
        R.Ok(tokenOk, "POS." + id + ".roll" + rollRaw + "→idx" + expIdx + "=" + GscNames[expIdx] + ".newInstance.inEnemyHand", made == null ? "none" : "id=" + made.Card.Id + " name=" + made.Card.Name + " inst=" + made.Id);
        R.Ok(made != null && ReferenceEquals(ctx.CreatedByOf(made), card), "POS." + id + ".createdBy=carrierCardDef(" + id + ")", made == null ? "none" : (ctx.CreatedByOf(made) == null ? "null" : ctx.CreatedByOf(made).Id));
        R.Ok(CountSpellType(ps.Hand, TraceSabotage) == 0 && ps.Hand.Count == p0HandBefore && ctx.Tally.SabotageOf(0) == 1 && ctx.Tally.SabotageOf(1) == 0, "POS." + id + ".casterHandNoSabotage.tally.makerSeat0+1.seat1=0", "p0sab=" + CountSpellType(ps.Hand, TraceSabotage) + " tally=" + ctx.Tally.SabotageOf(0) + "/" + ctx.Tally.SabotageOf(1));
        var ev = FirstSignal(ctx, EvtKind.SabotageCreated);
        R.Ok(CountSignals(ctx, EvtKind.SabotageCreated) == 1 && ev != null && ev.CardId == GscNames[expIdx] && ev.Player == 0 && ev.Slot == -1 && ev.TargetPlayer == 1 && ev.TargetCardId == GscNames[expIdx], "POS." + id + ".signal.SabotageCreated.exactly1.maker0.receiver1.cardName", ev == null ? "none" : "n=" + CountSignals(ctx, EvtKind.SabotageCreated) + " player=" + ev.Player + " target=" + ev.TargetPlayer + " card=" + ev.CardId);
        R.Ok(Exec == 1 && Rows == 1 && Created == 1 && Overflow == 0 && Drift == 0, "POS." + id + ".counters.exec1.rows1.created1.overflow0.drift0", Counters());
        OldKit ok1 = OldNow();
        R.Ok(OldSame(ok0, ok1), "POS." + id + ".oldCountersZeroDelta", OldText(ok1));
        int evStart = Math.Max(0, ctx.Events.Count - 12);
        R.Ok(LogContains(ctx, evStart, "B528·ca100多模板·" + id + "：整卡结构化") >= 1 && LogContains(ctx, 0, "造不出牌 —— 按兵种「sabotage」") == 0, "POS." + id + ".newOwnerLogPresent.oldSabotageTextFailureGone", "tail=" + LogContains(ctx, evStart, "B528·ca100多模板·" + id + "：整卡结构化") + " oldFail=" + LogContains(ctx, 0, "造不出牌 —— 按兵种「sabotage」"));
    }
    static int CountRng(BattleContext ctx) { return ctx.RandomNumbersIndex; }

    static void PositiveStrike(OwnerAssertReporter R, int rollRaw, int expIdx, int seed)
    {
        ResetAllCounters();
        string id = GSC27; var card = Get(id);
        var ctx = Ready(seed); ClearHandsDiscards(ctx); var ps = ctx.Players[0]; var foe = ctx.Players[1]; ps.Energy = 20; ps.MaxEnergy = 20;
        int rngBeforePlay = ctx.RandomNumbersIndex;
        int placed; int code = PlayUnitFromHand(ctx, 0, card, 3, out placed);
        var u = placed >= 0 ? ps.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed == 3 && u != null && u.Card.Id == id && ps.Energy == 14 && !u.FaceDown && u.Has(KStrike) && u.Attack == 3 && u.RangedAttack == 5 && u.Health == 6 && u.MaxHealth == 6 && u.Armor == 0, "POS.GSC27.naturalPlayCard.landsPrinted3/5/6.cost6.strike.notFaceDown", "code=" + code + " energy=" + ps.Energy + (u == null ? "" : " atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health));
        R.Ok(Exec == 0 && foe.Hand.Count == 0 && ctx.Tally.SabotageOf(0) == 0 && CountSignals(ctx, EvtKind.SabotageCreated) == 0 && ctx.RandomNumbersIndex == rngBeforePlay, "POS.GSC27.deployAlone.noTokenNoCounters", Counters() + " rngUnused=" + (ctx.RandomNumbersIndex == rngBeforePlay));
        if (u == null) return;
        OldKit ok0 = OldNow();
        FullRound(ctx); u = ps.Board[placed];
        int foeHandBefore = foe.Hand.Count, foeDiscBefore = foe.Discard.Count, p0HandBefore = ps.Hand.Count, p0DiscBefore = ps.Discard.Count, foeDeckBefore = foe.Deck.Count, p0DeckBefore = ps.Deck.Count;
        R.Ok(u != null && !u.Exhausted && u.Has(KStrike) && Exec == 0 && CountSpellType(foe.Hand, TraceSabotage) == 0 && ctx.Tally.SabotageOf(0) == 0, "POS.GSC27.nextOwnTurnReadyNoTriggerYet", "foeHand=" + foeHandBefore + " " + Counters());
        int ri0 = ctx.RandomNumbersIndex; int hpBefore = foe.Warlord.Health;
        FillRandom(ctx, 999); SetRolls(ctx, ri0, rollRaw); ctx.ClearSignals();
        int ac = RuleCore.DeclareAttack(ctx, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctx);
        u = ps.Board[placed];
        R.Ok(ac == RuleCodes.OK && u != null && u.IsAlive && u.Attack == 3 && u.RangedAttack == 5 && u.Health == 6 && u.MaxHealth == 6 && foe.Warlord.Health == hpBefore - 3, "POS.GSC27.realDeclareAttack.deals3.residueBuff+2/+2NotApplied(atk3/rng5/hp6)", "rc=" + ac + (u == null ? "" : " atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health) + " hero1 " + hpBefore + "→" + foe.Warlord.Health);
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1, "POS.GSC27.exactlyOneGetRandomInt(0,4).delta1", "delta=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(foe.Hand.Count == foeHandBefore + 1 && foe.Discard.Count == foeDiscBefore && ps.Hand.Count == p0HandBefore && ps.Discard.Count == p0DiscBefore && foe.Deck.Count == foeDeckBefore && ps.Deck.Count == p0DeckBefore,
            "POS.GSC27.enemyHand+1.othersHandDiscardDeckUnchanged", "foeHand " + foeHandBefore + "→" + foe.Hand.Count + " p0hand=" + ps.Hand.Count + "/" + p0HandBefore);
        var made = foe.Hand.Count > foeHandBefore ? foe.Hand[foe.Hand.Count - 1] : null;
        R.Ok(made != null && made.Card != null && made.Card.Id == GscIds[expIdx] && made.Card.Name == GscNames[expIdx] && made.Card.SpellType == TraceSabotage && made.Card.Subtype == "Sabotage" && made.Id > 0 && made.Id != u.InstanceId,
            "POS.GSC27.roll" + rollRaw + "→idx" + expIdx + "=" + GscNames[expIdx] + ".newInstance.enemyHand", made == null ? "none" : "id=" + made.Card.Id + " name=" + made.Card.Name + " inst=" + made.Id);
        R.Ok(made != null && ReferenceEquals(ctx.CreatedByOf(made), card), "POS.GSC27.createdBy=GSC27CardDef", made == null ? "none" : (ctx.CreatedByOf(made) == null ? "null" : ctx.CreatedByOf(made).Id));
        R.Ok(CountSpellType(ps.Hand, TraceSabotage) == 0 && ps.Hand.Count == p0HandBefore && ctx.Tally.SabotageOf(0) == 1 && ctx.Tally.SabotageOf(1) == 0, "POS.GSC27.casterHandNoSabotage.tally0=1.tally1=0", "p0sab=" + CountSpellType(ps.Hand, TraceSabotage) + " tally=" + ctx.Tally.SabotageOf(0) + "/" + ctx.Tally.SabotageOf(1));
        var ev = FirstSignal(ctx, EvtKind.SabotageCreated);
        R.Ok(CountSignals(ctx, EvtKind.SabotageCreated) == 1 && ev != null && ev.CardId == GscNames[expIdx] && ev.Player == 0 && ev.Slot == -1 && ev.TargetPlayer == 1 && ev.TargetCardId == GscNames[expIdx], "POS.GSC27.signal.SabotageCreated.exactly1.maker0.receiver1", ev == null ? "none" : "n=" + CountSignals(ctx, EvtKind.SabotageCreated) + " player=" + ev.Player + " target=" + ev.TargetPlayer + " card=" + ev.CardId);
        R.Ok(Exec == 1 && Rows == 1 && Created == 1 && Overflow == 0 && Drift == 0, "POS.GSC27.counters.exec1.rows1.created1.overflow0.drift0", Counters());
        OldKit ok1 = OldNow();
        R.Ok(OldSame(ok0, ok1), "POS.GSC27.oldCountersZeroDelta", OldText(ok1));
        R.Ok(LogContains(ctx, 0, "B528·ca100多模板·GSC27：整卡结构化") == 1 && LogContains(ctx, 0, "造不出牌 —— 按兵种「sabotage」") == 0, "POS.GSC27.newOwnerLogPresent.oldTextNotRun", "B528=" + LogContains(ctx, 0, "B528·ca100多模板·GSC27：整卡结构化") + " oldFail=" + LogContains(ctx, 0, "造不出牌 —— 按兵种「sabotage」"));
    }

    static void PositiveUprising(OwnerAssertReporter R, int rollRaw, int expIdx, int seed)
    {
        ResetAllCounters();
        string id = GSC70; var card = Get(id);
        var ctx = Ready(seed); ClearHandsDiscards(ctx); var ps = ctx.Players[0]; var foe = ctx.Players[1]; ps.Energy = 20; ps.MaxEnergy = 20;
        int rngBeforePlay = ctx.RandomNumbersIndex;
        int placed; int code = PlayUnitFromHand(ctx, 0, card, 3, out placed);
        var u = placed >= 0 ? ps.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed == 3 && u != null && u.Card.Id == id && ps.Energy == 15 && !u.FaceDown && u.Has(KUprising) && u.Attack == 3 && u.RangedAttack == 5 && u.Health == 5 && u.MaxHealth == 5, "POS.GSC70.naturalPlayCard.landsPrinted3/5/5.cost5.uprising.notFaceDown", "code=" + code + " energy=" + ps.Energy + (u == null ? "" : " atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health));
        R.Ok(Exec == 0 && Rows == 0 && Created == 0 && foe.Hand.Count == 0 && ps.Hand.Count == 0 && ctx.Tally.SabotageOf(0) == 0 && CountSignals(ctx, EvtKind.SabotageCreated) == 0 && ctx.RandomNumbersIndex == rngBeforePlay,
            "POS.GSC70.deployAloneExcludedFromOwnUprising.noTokenNoRngNoCounters", Counters() + " foeHand=" + foe.Hand.Count + " rngUnused=" + (ctx.RandomNumbersIndex == rngBeforePlay));
        if (u == null) return;
        OldKit ok0 = OldNow();
        int foeHandBefore = foe.Hand.Count, foeDiscBefore = foe.Discard.Count, p0DiscBefore = ps.Discard.Count, foeDeckBefore = foe.Deck.Count, p0DeckBefore = ps.Deck.Count;
        int ri0 = ctx.RandomNumbersIndex; FillRandom(ctx, 999); SetRolls(ctx, ri0, rollRaw); ctx.ClearSignals();
        // 同一回合再部署一个己方部队（GSC7，2 费）⇒ 原版 ResolveUnitSummoned：本回合上场的 GSC70 收到 Uprising(680)
        int placed2; int code2 = PlayUnitFromHand(ctx, 0, Get(GSC7), 0, out placed2);
        var second = placed2 >= 0 ? ps.Board[placed2] : null;
        R.Ok(code2 == RuleCodes.OK && second != null && second.Card.Id == GSC7 && ps.Energy == 13 && ReferenceEquals(ps.Board[placed], u) && u.IsAlive, "POS.GSC70.secondDeploySameTurn.ok.energy15to13.GSC70StaysAtSlot3", "code2=" + code2 + " placed2=" + placed2 + " energy=" + ps.Energy);
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1, "POS.GSC70.uprisingTriggeredOnce.exactlyOneGetRandomInt(0,4).delta1", "delta=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(foe.Hand.Count == foeHandBefore + 1 && foe.Discard.Count == foeDiscBefore && ps.Discard.Count == p0DiscBefore && foe.Deck.Count == foeDeckBefore && ps.Deck.Count == p0DeckBefore && ps.Hand.Count == 0,
            "POS.GSC70.enemyHand+1.casterHandEmpty.discards/decksUnchanged", "foeHand " + foeHandBefore + "→" + foe.Hand.Count + " p0hand=" + ps.Hand.Count + " p0disc=" + ps.Discard.Count + "/" + p0DiscBefore);
        var made = foe.Hand.Count > foeHandBefore ? foe.Hand[foe.Hand.Count - 1] : null;
        R.Ok(made != null && made.Card != null && made.Card.Id == GscIds[expIdx] && made.Card.Name == GscNames[expIdx] && made.Card.SpellType == TraceSabotage && made.Card.Subtype == "Sabotage" && made.Id > 0 && made.Id != u.InstanceId && made.Id != second.InstanceId,
            "POS.GSC70.roll" + rollRaw + "→idx" + expIdx + "=" + GscNames[expIdx] + ".newInstance.enemyHand", made == null ? "none" : "id=" + made.Card.Id + " name=" + made.Card.Name + " inst=" + made.Id);
        R.Ok(made != null && ReferenceEquals(ctx.CreatedByOf(made), card), "POS.GSC70.createdBy=GSC70CardDef(carrier)", made == null ? "none" : (ctx.CreatedByOf(made) == null ? "null" : ctx.CreatedByOf(made).Id));
        R.Ok(CountSpellType(ps.Hand, TraceSabotage) == 0 && ctx.Tally.SabotageOf(0) == 1 && ctx.Tally.SabotageOf(1) == 0, "POS.GSC70.casterHandNoSabotage.tally0=1.tally1=0", "p0sab=" + CountSpellType(ps.Hand, TraceSabotage) + " tally=" + ctx.Tally.SabotageOf(0) + "/" + ctx.Tally.SabotageOf(1));
        var ev = FirstSignal(ctx, EvtKind.SabotageCreated);
        R.Ok(CountSignals(ctx, EvtKind.SabotageCreated) == 1 && ev != null && ev.CardId == GscNames[expIdx] && ev.Player == 0 && ev.Slot == -1 && ev.TargetPlayer == 1 && ev.TargetCardId == GscNames[expIdx], "POS.GSC70.signal.SabotageCreated.exactly1.maker0.receiver1", ev == null ? "none" : "n=" + CountSignals(ctx, EvtKind.SabotageCreated) + " player=" + ev.Player + " target=" + ev.TargetPlayer + " card=" + ev.CardId);
        R.Ok(u.Attack == 3 && u.RangedAttack == 5 && u.Health == 5 && u.MaxHealth == 5 && second.FaceDown && second.Has(KAmbush) && second.Attack == 1, "POS.GSC70.statsUntouched.GSC7LandsFaceDownNoAmbushYet", "g70 " + u.Attack + "/" + u.RangedAttack + "/" + u.Health + " g7 fd=" + second.FaceDown);
        R.Ok(Exec == 1 && Rows == 1 && Created == 1 && Overflow == 0 && Drift == 0, "POS.GSC70.counters.exec1.rows1.created1.overflow0.drift0(onlyGSC70)", Counters());
        OldKit ok1 = OldNow();
        R.Ok(OldSame(ok0, ok1), "POS.GSC70.oldCountersZeroDelta", OldText(ok1));
        R.Ok(LogContains(ctx, 0, "B528·ca100多模板·GSC70：整卡结构化") == 1 && LogContains(ctx, 0, "造不出牌 —— 按兵种「sabotage」") == 0 && LogContains(ctx, 0, "B528·ca100多模板·GSC7·row0") == 0 && LogContains(ctx, 0, "B528·ca100多模板·GSC7：整卡结构化") == 0,
            "POS.GSC70.newOwnerLogOnlyForGSC70.oldTextNotRun", "B528G70=" + LogContains(ctx, 0, "B528·ca100多模板·GSC70：整卡结构化") + " B528G7=" + LogContains(ctx, 0, "B528·ca100多模板·GSC7：整卡结构化") + " oldFail=" + LogContains(ctx, 0, "造不出牌 —— 按兵种「sabotage」"));
    }

    static void SectionPositiveGsc(OwnerAssertReporter R)
    {
        // Ambush：GSC7 四种下标全覆盖（raw 0,1,2,999%4=3）；GSC15 取 raw 2 → idx2
        PositiveAmbush(R, GSC7, 0, 0, 528401);
        PositiveAmbush(R, GSC7, 1, 1, 528402);
        PositiveAmbush(R, GSC7, 2, 2, 528403);
        PositiveAmbush(R, GSC7, 999, 3, 528404);
        PositiveAmbush(R, GSC15, 2, 2, 528405);
        // Strike：GSC27 raw 999%4=3 → Poisoned Supplies；再取 raw 0 → Cult Propaganda
        PositiveStrike(R, 999, 3, 528411);
        PositiveStrike(R, 0, 0, 528412);
        // Uprising：GSC70 raw 1 → Improvised Barricade；再取 raw 1002%4=2 → Jammed Communications
        PositiveUprising(R, 1, 1, 528421);
        PositiveUprising(R, 1002, 2, 528422);
        ResetAllCounters();
    }

    // ==================================================================================================
    //  LIMIT：满手/超上限（非 ephemeral 模板 ⇒ 刚造的进收牌方弃牌堆；手牌一张不动；仍耗一次 RNG；仍记破坏）
    // ==================================================================================================
    static void SectionHandLimit(OwnerAssertReporter R)
    {
        // (1) EC52 自然 PlayTactic：手牌先填到上限（含刚打出的 EC52，离手后上限-1）⇒ row0 进手到上限，row1/row2 溢出进自己弃牌堆
        ResetAllCounters();
        var ctx = Ready(528501); ClearHandsDiscards(ctx); var ps = ctx.Players[0]; var foe = ctx.Players[1]; ps.Energy = 20; ps.MaxEnergy = 20;
        int limit = ctx.Vars.handLimit;
        var fills = new List<CardInstance>();
        for (int i = 0; i < limit - 1; i++) { var f = PlainTactic("B528_FILL_" + i); var fi = ctx.NewInstance(f); ps.Hand.Add(fi); fills.Add(fi); }
        int ri0 = ctx.RandomNumbersIndex; FillRandom(ctx, 0); SetRolls(ctx, ri0, 0, 1, 2);
        OldKit ok0 = OldNow(); int foeH = foe.Hand.Count, foeD = foe.Discard.Count, foeDeck = foe.Deck.Count, p0Deck = ps.Deck.Count;
        int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(EC52), out inst, out eb, out ea);
        R.Ok(limit > 1 && code == RuleCodes.OK && eb == 20 && ea == 16 && ps.Hand.Count == limit && ps.Discard.Count == 3, "LIMIT.EC52.mixed.hand=limit(" + limit + ").discard3(playedEC52+2overflow)", "code=" + code + " hand=" + ps.Hand.Count + " discard=" + ps.Discard.Count + " limit=" + limit);
        bool fillsOk = true; for (int i = 0; i < fills.Count; i++) if (i >= ps.Hand.Count || !ReferenceEquals(ps.Hand[i], fills[i])) fillsOk = false;
        R.Ok(fillsOk, "LIMIT.EC52.mixed.preexistingHandCardsUntouchedAtSamePositions", "fills=" + fills.Count + " hand=" + ps.Hand.Count);
        var lastHand = ps.Hand.Count > 0 ? ps.Hand[ps.Hand.Count - 1] : null;
        R.Ok(lastHand != null && lastHand.Card.Id == EcIds[0] && lastHand.Card.Name == EcNames[0] && CountSpellType(ps.Hand, TraceElixir) == 1 && ReferenceEquals(ctx.CreatedByOf(lastHand), Get(EC52)),
            "LIMIT.EC52.mixed.row0(raw0=AntrakSilk)landsAsLastHandCard.createdByEC52", lastHand == null ? "none" : "id=" + lastHand.Card.Id + " name=" + lastHand.Card.Name);
        // 顺序：溢出发生在结算中（先落弃牌堆），原卡 PlayTactic 在正文结束后才进弃牌堆尾（实测 discard=[Heliotrophos,Quail,EC52]）
        R.Ok(ps.Discard.Count == 3 && ps.Discard[0] != null && ps.Discard[0].Card.Id == EcIds[1] && ps.Discard[1] != null && ps.Discard[1].Card.Id == EcIds[2] && ps.Discard[2] != null && ps.Discard[2].Id == inst && CountSpellType(ps.Discard, TraceElixir) == 2,
            "LIMIT.EC52.mixed.overflow=[Heliotrophos,Quail]intoOwnDiscard(notEphemeral→cemetery).playedEC52last(afterResolution)", "discard=" + (ps.Discard.Count > 2 && ps.Discard[0] != null && ps.Discard[1] != null ? ps.Discard[0].Card.Name + "," + ps.Discard[1].Card.Name + "," + ps.Discard[2].Card.Name : "?"));
        bool spillFresh = ps.Discard.Count == 3 && ps.Discard[0] != null && ps.Discard[1] != null && ps.Discard[0].Id != inst && ps.Discard[1].Id != inst && ps.Discard[0].Id != ps.Discard[1].Id && ps.Discard[0].Id != (lastHand == null ? -1 : lastHand.Id) && ReferenceEquals(ctx.CreatedByOf(ps.Discard[0]), Get(EC52)) && ReferenceEquals(ctx.CreatedByOf(ps.Discard[1]), Get(EC52));
        R.Ok(spillFresh, "LIMIT.EC52.mixed.overflowInstancesFreshDistinct.createdByEC52", "discard=" + ps.Discard.Count);
        R.Ok(ctx.RandomNumbersIndex - ri0 == 3, "LIMIT.EC52.mixed.rngStillDelta3(templateDrawnBeforeLandingPerRow)", "delta=" + (ctx.RandomNumbersIndex - ri0));
        R.Ok(Exec == 1 && Rows == 3 && Created == 1 && Overflow == 2 && Drift == 0, "LIMIT.EC52.mixed.counters.exec1.rows3.created1.overflow2", Counters());
        R.Ok(foe.Hand.Count == foeH && foe.Discard.Count == foeD && foe.Deck.Count == foeDeck && ps.Deck.Count == p0Deck, "LIMIT.EC52.mixed.enemyUntouched.decksUntouched", "foe hand=" + foe.Hand.Count + "/" + foeH);
        OldKit ok1 = OldNow(); R.Ok(OldSame(ok0, ok1), "LIMIT.EC52.mixed.oldCountersZeroDelta", OldText(ok1));
        ResetAllCounters();

        // (2) EC52 全溢出（ForTest 直调；手牌已在上限）：3 行全进自己弃牌堆，手牌不动，created0 overflow3
        ResetAllCounters();
        var ctxf = Ready(528502); ClearHandsDiscards(ctxf); var pf = ctxf.Players[0]; int limf = ctxf.Vars.handLimit; var fullFill = new List<CardInstance>();
        for (int i = 0; i < limf; i++) { var fi = ctxf.NewInstance(PlainTactic("B528_FULL_" + i)); pf.Hand.Add(fi); fullFill.Add(fi); }
        FillRandom(ctxf, 5);   // 999? use raw 5 → idx5 Xylocil each row; all 3 overflow
        int rif = ctxf.RandomNumbersIndex; int fired = -7;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctxf, 0, Get(EC52), null, out fired);
        bool handSame = pf.Hand.Count == limf; for (int i = 0; i < fullFill.Count && handSame; i++) if (!ReferenceEquals(pf.Hand[i], fullFill[i])) handSame = false;
        R.Ok(claimed && fired == 0 && handSame && pf.Discard.Count == 3 && CountSpellType(pf.Discard, TraceElixir) == 3 && CountSpellType(pf.Hand, TraceElixir) == 0 && ctxf.RandomNumbersIndex - rif == 3,
            "LIMIT.EC52.allOverflow.directClaimed.fired0.handUntouched.discard3elixirs.rngDelta3", "claimed=" + claimed + " fired=" + fired + " hand=" + pf.Hand.Count + " discard=" + pf.Discard.Count + " rngΔ=" + (ctxf.RandomNumbersIndex - rif));
        bool allXylo = pf.Discard.Count == 3; for (int i = 0; i < pf.Discard.Count && allXylo; i++) if (pf.Discard[i] == null || pf.Discard[i].Card.Id != EcIds[5]) allXylo = false;
        R.Ok(allXylo && Exec == 1 && Rows == 3 && Created == 0 && Overflow == 3 && Drift == 0, "LIMIT.EC52.allOverflow.templatesXylocil(fromRaw5%6).counters.created0.overflow3", Counters());
        ResetAllCounters();

        // (3) GSC7 Ambush → 敌方手牌已满：Sabotage 进敌方弃牌堆（不是施放方）；敌方手牌一张不动；仍记成就/信号/RNG
        ResetAllCounters();
        var ctxg = Ready(528503); ClearHandsDiscards(ctxg); var pg = ctxg.Players[0]; var eg = ctxg.Players[1]; pg.Energy = 20; pg.MaxEnergy = 20;
        int placed; int codeg = PlayUnitFromHand(ctxg, 0, Get(GSC7), 3, out placed); var ug = placed >= 0 ? pg.Board[placed] : null;
        R.Ok(codeg == RuleCodes.OK && ug != null, "LIMIT.GSC7.setupLandOK", "code=" + codeg + " placed=" + placed);
        if (ug == null) return;
        FullRound(ctxg); ug = pg.Board[placed];
        int limg = ctxg.Vars.handLimit; var enemyFill = new List<CardInstance>();
        for (int i = eg.Hand.Count; i < limg; i++) { var fi = ctxg.NewInstance(PlainTactic("B528_EFILL_" + i)); eg.Hand.Add(fi); enemyFill.Add(fi); }
        R.Ok(eg.Hand.Count == limg && eg.Discard.Count == 0, "LIMIT.GSC7.enemyHandFilledToLimit(" + limg + ")", "enemyHand=" + eg.Hand.Count);
        int rig = ctxg.RandomNumbersIndex; FillRandom(ctxg, 999); SetRolls(ctxg, rig, 2); ctxg.ClearSignals();
        OldKit okg0 = OldNow(); int p0handG = pg.Hand.Count, p0discG = pg.Discard.Count; int tallyB = ctxg.Tally.SabotageOf(0);
        int acg = RuleCore.DeclareAttack(ctxg, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctxg);
        bool enemyHandSame = eg.Hand.Count == limg; for (int i = 0; i < eg.Hand.Count && enemyHandSame; i++) if (eg.Hand[i] == null || eg.Hand[i].Card == null || eg.Hand[i].Card.SpellType == TraceSabotage) enemyHandSame = false;
        R.Ok(acg == RuleCodes.OK && ug.IsAlive && enemyHandSame, "LIMIT.GSC7.enemyHandStillFull(" + limg + ").noSabotageInserted", "rc=" + acg + " enemyHand=" + eg.Hand.Count + " same=" + enemyHandSame);
        R.Ok(eg.Discard.Count == 1 && eg.Discard[0] != null && eg.Discard[0].Card != null && eg.Discard[0].Card.Id == GscIds[2] && eg.Discard[0].Card.Name == GscNames[2] && eg.Discard[0].Card.SpellType == TraceSabotage && eg.Discard[0].Id != ug.InstanceId,
            "LIMIT.GSC7.roll2→JammedCommunications.overflowIntoEnemyDiscard(freshInstance)", eg.Discard.Count == 1 && eg.Discard[0] != null ? eg.Discard[0].Card.Name : "discard=" + eg.Discard.Count);
        R.Ok(eg.Discard.Count == 1 && ReferenceEquals(ctxg.CreatedByOf(eg.Discard[0]), Get(GSC7)), "LIMIT.GSC7.overflowInstance.createdBy=GSC7CardDef", "by=" + (eg.Discard.Count == 1 && ctxg.CreatedByOf(eg.Discard[0]) != null ? ctxg.CreatedByOf(eg.Discard[0]).Id : "null"));
        R.Ok(CountSpellType(pg.Hand, TraceSabotage) == 0 && pg.Hand.Count == p0handG && pg.Discard.Count == p0discG && ctxg.RandomNumbersIndex - rig == 1, "LIMIT.GSC7.casterUnaffected.rngStillDelta1", "p0hand=" + pg.Hand.Count + "/" + p0handG + " p0disc=" + pg.Discard.Count + "/" + p0discG + " rngΔ=" + (ctxg.RandomNumbersIndex - rig));
        R.Ok(ctxg.Tally.SabotageOf(0) == tallyB + 1 && CountSignals(ctxg, EvtKind.SabotageCreated) == 1 && FirstSignal(ctxg, EvtKind.SabotageCreated) != null && FirstSignal(ctxg, EvtKind.SabotageCreated).TargetPlayer == 1 && FirstSignal(ctxg, EvtKind.SabotageCreated).CardId == GscNames[2],
            "LIMIT.GSC7.sabotageStillCreatedBroadcastBeforeHandAdd.tally+1.signal1(receiver1)", "tally=" + ctxg.Tally.SabotageOf(0) + " sig=" + CountSignals(ctxg, EvtKind.SabotageCreated));
        R.Ok(Exec == 1 && Rows == 1 && Created == 0 && Overflow == 1 && Drift == 0, "LIMIT.GSC7.counters.exec1.rows1.created0.overflow1", Counters());
        OldKit okg1 = OldNow(); R.Ok(OldSame(okg0, okg1), "LIMIT.GSC7.oldCountersZeroDelta", OldText(okg1));
        ResetAllCounters();
    }

    // ==================================================================================================
    //  EDGE：座位对称（owner=1）/ 错关键词 / 死亡载体 / 直调 ForTest 门 / 空入参
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R)
    {
        // (1) 敌方座位(1) 的 GSC27 Strike 载体：isForEnemy=1 相对载体 ⇒ 进座位0 手牌；maker tally seat1；createdBy=载体卡
        ResetAllCounters();
        var ctx = Ready(528601); ClearHandsDiscards(ctx); var s0 = ctx.Players[0]; var s1 = ctx.Players[1]; s1.Energy = 20; s1.MaxEnergy = 20;
        var u = Place(ctx, 1, 3, Get(GSC27)); int ri0 = ctx.RandomNumbersIndex; FillRandom(ctx, 999); SetRolls(ctx, ri0, 1); ctx.ClearSignals();
        int fired = -7; bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, KStrike, null, out fired);
        R.Ok(claimed && fired == 1 && Exec == 1 && Rows == 1 && Created == 1 && Overflow == 0, "EDGE.seat1.GSC27.strike.directClaimed.fired1.counters", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        R.Ok(ctx.RandomNumbersIndex - ri0 == 1 && s0.Hand.Count == 1 && s1.Hand.Count == 0 && s0.Hand[0] != null && s0.Hand[0].Card.Id == GscIds[1] && s0.Hand[0].Card.Name == GscNames[1], "EDGE.seat1.isForEnemy1→receiverSeat0.hand=[ImprovisedBarricade]", s0.Hand.Count == 1 && s0.Hand[0] != null ? s0.Hand[0].Card.Name : "s0hand=" + s0.Hand.Count + " s1hand=" + s1.Hand.Count);
        R.Ok(s0.Hand.Count == 1 && ReferenceEquals(ctx.CreatedByOf(s0.Hand[0]), u.Card), "EDGE.seat1.createdBy=carrierCardDef", s0.Hand.Count == 1 && ctx.CreatedByOf(s0.Hand[0]) != null ? ctx.CreatedByOf(s0.Hand[0]).Id : "null");
        var ev = FirstSignal(ctx, EvtKind.SabotageCreated);
        R.Ok(ctx.Tally.SabotageOf(1) == 1 && ctx.Tally.SabotageOf(0) == 0 && ev != null && ev.Player == 1 && ev.TargetPlayer == 0 && ev.CardId == GscNames[1], "EDGE.seat1.tally.maker1=1.maker0=0.signal.maker1.receiver0", ev == null ? "none" : "player=" + ev.Player + " target=" + ev.TargetPlayer + " card=" + ev.CardId);
        ResetAllCounters();

        // (2) 敌方座位(1) 的 GSC70 Uprising：进座位0 手牌；tally seat1=1
        ResetAllCounters();
        var ctx2 = Ready(528602); ClearHandsDiscards(ctx2); var p0b = ctx2.Players[0]; var p1b = ctx2.Players[1];
        var u70 = Place(ctx2, 1, 3, Get(GSC70)); int ri2 = ctx2.RandomNumbersIndex; FillRandom(ctx2, 999); SetRolls(ctx2, ri2, 3); ctx2.ClearSignals();
        int fired2 = -7; bool claimed2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx2, u70, KUprising, null, out fired2);
        R.Ok(claimed2 && fired2 == 1 && ctx2.RandomNumbersIndex - ri2 == 1 && p0b.Hand.Count == 1 && p1b.Hand.Count == 0 && p0b.Hand[0].Card.Id == GscIds[3] && p0b.Hand[0].Card.Name == GscNames[3] && ReferenceEquals(ctx2.CreatedByOf(p0b.Hand[0]), u70.Card) && ctx2.Tally.SabotageOf(1) == 1 && ctx2.Tally.SabotageOf(0) == 0 && FirstSignal(ctx2, EvtKind.SabotageCreated) != null && FirstSignal(ctx2, EvtKind.SabotageCreated).Player == 1 && FirstSignal(ctx2, EvtKind.SabotageCreated).TargetPlayer == 0,
            "EDGE.seat1.GSC70.uprising→receiverSeat0.PoisonedSupplies.maker1", "claimed=" + claimed2 + " fired=" + fired2 + " p0hand=" + p0b.Hand.Count);
        ResetAllCounters();

        // (3) 错关键词/空入参：有效卡也拒认零状态零 RNG
        var ctx3 = Ready(528603); ClearHandsDiscards(ctx3); var ux = Place(ctx3, 0, 3, Get(GSC27)); int rix = ctx3.RandomNumbersIndex;
        bool cA = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, ux, KAmbush, null, out int fx); bool cB = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, ux, KUprising, null, out int fx2); bool cC = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, ux, "rally", null, out int fx3); bool cD = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, ux, "", null, out int fx4); bool cE = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, ux, null, null, out int fx5);
        R.Ok(!cA && !cB && !cC && !cD && !cE && fx == 0 && fx2 == 0 && fx3 == 0 && fx4 == 0 && fx5 == 0 && ctx3.RandomNumbersIndex == rix && ctx3.Players[0].Hand.Count == 0 && ctx3.Players[1].Hand.Count == 0 && Exec == 0 && Rows == 0 && Created == 0 && Drift == 0 && ux.Attack == 3 && ux.RangedAttack == 5,
            "EDGE.wrongOrEmptyKeyword.validGSC27.notClaimedZeroStateZeroRng", Counters());
        bool cNullCtx = RuleCore.StructuredAtomTryExecuteKeywordForTest(null, ux, KStrike, null, out int fn1); bool cNullCarrier = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx3, null, KStrike, null, out int fn2);
        bool tNil = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx3, 0, null, null, out int fn3); bool tBadOwner = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx3, 2, Get(EC52), null, out int fn4);
        R.Ok(!cNullCtx && !cNullCarrier && !tNil && !tBadOwner && fn1 == 0 && fn2 == 0 && fn3 == 0 && fn4 == 0 && Exec == 0 && ctx3.Players[0].Hand.Count == 0, "EDGE.nullCtx/nullCarrier/nullCard/owner2.allFalseZeroCounters", Counters());
        ResetAllCounters();

        // (4) 死亡载体：关键词路拒认零状态（原版阵亡单位不再触发）
        ResetAllCounters();
        var ctx4 = Ready(528604); ClearHandsDiscards(ctx4); var ud = Place(ctx4, 0, 3, Get(GSC7)); ud.Health = 0; int ri4 = ctx4.RandomNumbersIndex;
        bool cDead = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx4, ud, KAmbush, null, out int fd);
        R.Ok(!cDead && fd == 0 && ctx4.RandomNumbersIndex == ri4 && ctx4.Players[1].Hand.Count == 0 && ctx4.Tally.SabotageOf(0) == 0 && Exec == 0 && Rows == 0 && Created == 0 && Drift == 0, "EDGE.deadCarrier.GSC7.ambush.notClaimedZeroStateZeroRng", "claimed=" + cDead + " fired=" + fd + " " + Counters());
        ResetAllCounters();

        // (5) 直调 ForTest 门（EC52 满手清零后空手）：claimed true fired3，计数 exec1 rows3 created3
        ResetAllCounters();
        var ctx5 = Ready(528605); ClearHandsDiscards(ctx5); ctx5.Players[0].Energy = 20; int ri5 = ctx5.RandomNumbersIndex; FillRandom(ctx5, 0); SetRolls(ctx5, ri5, 5, 4, 3);
        int f5 = -7; bool c5 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx5, 0, Get(EC52), null, out f5);
        var h5 = ctx5.Players[0].Hand; int[] exp5 = { 5, 4, 3 };
        R.Ok(c5 && f5 == 3 && h5.Count == 3 && ctx5.RandomNumbersIndex - ri5 == 3 && Exec == 1 && Rows == 3 && Created == 3 && Overflow == 0 && Drift == 0, "EDGE.directTacticGate.EC52.claimed.fired3.created3.rngDelta3", "claimed=" + c5 + " fired=" + f5 + " hand=" + h5.Count + " " + Counters());
        string det5; R.Ok(TokensMatch(new List<CardInstance>(h5), exp5, EcIds, EcNames, TraceElixir, 3, out det5), "EDGE.directTacticGate.EC52.raw[5,4,3]→[Xylocil,Skorflense,Shivversplint]", det5);
        // 战术 ForTest 用座位1 owner：产物进 P1 手牌，createdBy=EC52
        ResetAllCounters();
        var ctx6 = Ready(528606); ClearHandsDiscards(ctx6); ctx6.Players[1].Energy = 20; int ri6 = ctx6.RandomNumbersIndex; FillRandom(ctx6, 0); SetRolls(ctx6, ri6, 1, 1, 1);
        int f6 = -7; bool c6 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx6, 1, Get(EC52), null, out f6);
        var h6 = ctx6.Players[1].Hand;
        R.Ok(c6 && f6 == 3 && h6.Count == 3 && ctx6.Players[0].Hand.Count == 0 && ctx6.RandomNumbersIndex - ri6 == 3 && h6[0].Card.Id == EcIds[1] && h6[1].Card.Id == EcIds[1] && h6[2].Card.Id == EcIds[1] && h6[0].Id != h6[1].Id && h6[1].Id != h6[2].Id && ReferenceEquals(ctx6.CreatedByOf(h6[0]), Get(EC52)) && ReferenceEquals(ctx6.CreatedByOf(h6[2]), Get(EC52)) && Exec == 1 && Rows == 3 && Created == 3,
            "EDGE.directTacticGate.owner1.EC52→threeCopiesHeliotrophosInSeat1Hand.distinctInstances.createdByEC52", "claimed=" + c6 + " fired=" + f6 + " p1hand=" + h6.Count + " p0hand=" + ctx6.Players[0].Hand.Count);
        ResetAllCounters();
    }

    // ==================================================================================================
    //  OLD：旧 ca100 owner 回归边界（TalentGrant 触发46 / GSC45 整卡 / atom v17 等仍归旧 owner；本 owner 零计数）
    // ==================================================================================================
    static void SectionOldOwners(OwnerAssertReporter R)
    {
        ResetAllCounters();
        var bl23 = Get("BL23"); var bl36 = Get("BL36"); var gsc45 = Get("GSC45"); var gof61 = Get("GOF61"); var sau28 = Get("SAU28"); var am26 = Get("AM26");
        R.Ok(RuleCore.StructuredTalentGrantOwnsForTest(bl23) && RuleCore.StructuredTalentGrantOwnsForTest(bl36) && RuleCore.StructuredTalentGrantOwnsTriggerForTest(bl23, 46) && !RuleCore.StructuredChoiceCa100OwnsCardForTest(bl23) && !RuleCore.StructuredChoiceCa100OwnsCardForTest(bl36), "OLD.ca100multi.BL23/BL36.stillTalentGrant.notNewOwner");
        R.Ok(RuleCore.StructuredGsc45OwnsTacticForTest(gsc45) && !RuleCore.StructuredChoiceCa100OwnsCardForTest(gsc45), "OLD.ca100multi.GSC45.stillGsc45Owner.notNewOwner");
        R.Ok(RuleCore.StructuredAtomOwnsSummonFixedForTest(gof61, KStrike) && RuleCore.StructuredAtomOwnsSummonFixedForTest(sau28, "artifice") && !RuleCore.StructuredChoiceCa100OwnsCardForTest(gof61) && !RuleCore.StructuredChoiceCa100OwnsCardForTest(sau28), "OLD.ca70.GOF61/SAU28.stillAtomV17.notNewOwner");
        R.Ok(RuleCore.StructuredAtomOwnsHealFixedForTest(Get("GOF18")) && !RuleCore.StructuredChoiceCa100OwnsCardForTest(am26) && !RuleCore.StructuredChoiceCa100OwnsCardForTest(Get("GOF18")) && Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0 && Drift == 0, "OLD.v15.GOF18.stillHealFixed.AM26/GOF18.notNewOwner.newOwnerZero", Counters());
        // 旧 TalentGrant 真实行为回归（SpawnTalents 生产口；BL23 一类 3 模板随机仍由旧 owner 出牌，本 owner 零计数）
        RuleCore.ResetStructuredTalentGrantForTest(); ResetMine();
        var ctx = Ready(528701); ClearHandsDiscards(ctx);
        // 直接调旧 ca100 owner 的生产执行入口：SpawnTalentsForTest 需要在场带 talent 的卡；用 BL23 本体放场驱动收窄回归（不依赖完整回合）
        var carrier = Place(ctx, 0, 3, bl23);
        int before = ctx.Players[0].Hand.Count;
        bool oldSpawnOk = false;
        try { RuleCore.SpawnTalentsForTest(ctx, 0); oldSpawnOk = true; } catch (Exception) { oldSpawnOk = false; }
        R.Ok(oldSpawnOk && Exec == 0 && Rows == 0 && Created == 0 && Overflow == 0 && ctx.Players[0].Hand.Count >= before, "OLD.TalentGrant.SpawnTalentsForTest.runsWithoutNewOwnerCounters", "spawnOk=" + oldSpawnOk + " hand " + before + "→" + ctx.Players[0].Hand.Count + " new=" + Counters());
        ResetAllCounters();
    }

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
            R.Section("POS_EC52", delegate { SectionPositiveEc52(R); });
            R.Section("POS_GSC", delegate { SectionPositiveGsc(R); });
            R.Section("LIMIT", delegate { SectionHandLimit(R); });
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
