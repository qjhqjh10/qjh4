// B550_D2bParityFix_Assert.cs — 会话511 · Wave4 · 线 d2bfix · D2b 原版对拍两处订正的行为断言（Editor L1 / ownerprobe）
//
// 被测产品（本线只改这两处口径）：
//   ① Core/EnchantmentExecutor_B115.cs `RunSummonUnitRowOfEnchantment`（ca70 唯一行原语）：
//      原版 `AbilityLogic__PlayAbility.c:733-875` 固定跑 local_178=repeats 轮，每轮先 `GetCardToSummon`（候选 N≥2 耗 1 枚游标，
//      `MatchData__GetRandomInt.c:18-25`）；`AddSummonUnit` 只入队，出队满场才失败（`_ResolveSummonUnit_d__510__MoveNext.c:64,256`）。
//      ⇒ `boardFull` 只闩住后续 `DeployFree`，不再当循环条件：满场/半满仍掷满 repeats 轮，落地数仍只有真实空格那么多。
//   ② 溢出广播：原版 `_ResolveCreateHandCard_d__512__MoveNext.c` state1（SpellType==230 破坏预广播，进手前）→ state2 AddCardNotDrawnToHand
//      （满手 `PlayerHand…d__39` SendToCemetery）→ state3 `:117 BroadcastCardCreated(manager, card)` **无条件**（溢出已进墓地/弃牌堆也发）。
//      ⇒ D2b `DypAfterCreatedInstance` / D2a `Chd2aAfterCreatedInstance` / Gsc45 `TryExecuteStructuredGsc45Tactic` 真进手与溢出都发
//      `BroadcastCardCreatedHandHops` + `BroadcastCardCreatedBoardHop` 两跳；计数 created/overflow 语义不变。基准 = s510 `LineA.CreateFixed`。
//
// 口径：正例走真实生产链 `RuleCore.PlayTactic`（真卡池 CardDatabase.Load + live truth）；满手直调边界与 LineA 基准走既有 ForTest 门（同一执行体）。
//   观测器（仅本断言自建的合成卡，不进卡池/truth）：
//     · 手牌监听器 `B550_HAND_LISTENER_210`：ability `CardCreatedInHand(210)` · context=Hand(10) · 行 ca160 ta20 self。
//       `BroadcastCardCreatedHandHops` 扫到即入队并立刻发 `EvtKind.Trigger(keyword=CardCreatedInHand)`（原生观测口，不读产品日志自证）。
//     · 在场监听器 `B550_BOARD_LISTENER_210`：ability `CardCreatedInHand(210)` · 行 ca480 ta20 self（原版只演出：发一条 bloodthirst 高亮信号，不改棋盘/手牌/费用）。
//       放在施放方（= ctx.Active）场上，带 bloodthirst 且 AttacksThisTurn=1 ⇒ `FireTriggerByNumber(210)` 逐次命中并返回 true，
//       `BroadcastCardCreatedBoardHop` 的「n 个在场监听器入队」日志与 `EvtKind.Trigger(keyword=bloodthirst)` 信号随之计数。
//   ⇒ 每个被造的实例若真发两跳：手牌监听器恰好入队/发信号 1 次 + 棋盘监听器恰好触发 1 次。
// TAG `[B550D2BFIX]`。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B550_D2bParityFix_Assert
{
    const string Tag = "B550D2BFIX";
    const string EC48 = "EC48", GOF48 = "GOF48", GSC52 = "GSC52", SAU50 = "SAU50", TL53 = "TL53", TL72 = "TL72", GSC45 = "GSC45", GSC76 = "GSC76", EC52 = "EC52";
    const string HandListenerId = "B550_HAND_LISTENER_210";
    const string BoardListenerId = "B550_BOARD_LISTENER_210";
    const string KwHandHop = "CardCreatedInHand";
    const string KwBloodThirst = "bloodthirst";
    const string LogHandHop = "个手牌监听器入队";
    const string LogBoardHop = "个在场监听器入队";
    const string LogScan = "扫收藏取候选";
    const string FailLog = "这一轮余下的也放不下";   // B115 ca70 落不下那一行独有（DeployFreeCore 另有一行也提「场上没空格了」，不能拿来数失败次数）

    static readonly int[] AllSlots = { 0, 1, 2, 3, 5, 6, 7, 8 };
    static readonly string[] Gof48Cands =
    {
        "GOF79", "GOF80", "GOF83", "GOF84", "GOF78", "GOF81", "GOF87", "GOF82", "GOF85", "GOF86",
        "GOF11", "GOF3", "GOF15", "GOF13", "GOF1", "GOF8", "GOF2", "GOF55", "GOF57", "GOF12",
        "GOF66", "GOF9", "GOF14", "GOF4", "GOF65", "GOF6", "GOF5", "GOF56", "GOF10", "GOF7",
    };
    static List<CardDef> _pool;

    // ── 读数口（只读真实运行时状态 / 各 owner 独立 kit）──
    static int D2bExec { get { return RuleCore.StructuredChoiceDynExecutionsForTest; } }
    static int D2bRows { get { return RuleCore.StructuredChoiceDynRowsForTest; } }
    static int D2bSummoned { get { return RuleCore.StructuredChoiceDynSummonedForTest; } }
    static int D2bCreated { get { return RuleCore.StructuredChoiceDynCreatedForTest; } }
    static int D2bOverflow { get { return RuleCore.StructuredChoiceDynOverflowForTest; } }
    static int D2aExec { get { return RuleCore.StructuredChoiceCa100ExecutionsForTest; } }
    static int D2aRows { get { return RuleCore.StructuredChoiceCa100RowsForTest; } }
    static int D2aCreated { get { return RuleCore.StructuredChoiceCa100CreatedForTest; } }
    static int D2aOverflow { get { return RuleCore.StructuredChoiceCa100OverflowForTest; } }
    static int G45Exec { get { return RuleCore.StructuredGsc45ExecutionsForTest; } }
    static int G45Ca100Runs { get { return RuleCore.StructuredGsc45Ca100RunsForTest; } }
    static int G45HandBuffRuns { get { return RuleCore.StructuredGsc45HandBuffRunsForTest; } }
    static int G45Created { get { return RuleCore.StructuredGsc45CreatedForTest; } }
    static int G45Hits { get { return RuleCore.StructuredGsc45HandBuffHitsForTest; } }
    static int LnRows { get { return RuleCore.StructuredAtomRowComposerCreateRowsForTest; } }
    static int LnRounds { get { return RuleCore.StructuredAtomRowComposerCreateRoundsForTest; } }
    static int LnLanded { get { return RuleCore.StructuredAtomRowComposerCreateLandedForTest; } }
    static int LnOverflow { get { return RuleCore.StructuredAtomRowComposerCreateOverflowForTest; } }
    static int LnBroadcasts { get { return RuleCore.StructuredAtomRowComposerCreateBroadcastsForTest; } }
    static int LnSabotage { get { return RuleCore.StructuredAtomRowComposerCreateSabotageForTest; } }
    static string D2bText() { return "d2b[exec=" + D2bExec + ",rows=" + D2bRows + ",summoned=" + D2bSummoned + ",created=" + D2bCreated + ",overflow=" + D2bOverflow + "]"; }
    static string D2aText() { return "d2a[exec=" + D2aExec + ",rows=" + D2aRows + ",created=" + D2aCreated + ",overflow=" + D2aOverflow + "]"; }
    static string G45Text() { return "gsc45[exec=" + G45Exec + ",ca100=" + G45Ca100Runs + ",ca50=" + G45HandBuffRuns + ",created=" + G45Created + ",hits=" + G45Hits + "]"; }
    static string LnText() { return "lineA[rows=" + LnRows + ",rounds=" + LnRounds + ",landed=" + LnLanded + ",overflow=" + LnOverflow + ",broadcasts=" + LnBroadcasts + ",sabotage=" + LnSabotage + "]"; }
    static void ResetAll()
    {
        RuleCore.ResetStructuredChoiceDynForTest();
        RuleCore.ResetStructuredChoiceCa100ForTest();
        RuleCore.ResetStructuredGsc45ForTest();
        RuleCore.ResetStructuredAtomRowComposerCreateFixedForTest();
    }

    // ── 夹具（真卡池；PAD/HERO/监听器为自建合成卡）──
    static CardDef Get(string id)
    {
        if (_pool == null || id == null) return null;
        for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B550_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef PlainTactic(string id)
    {
        var c = new CardDef(id, id, "tactic", "", "common", "Test", 1, 0, 0, 0);
        c.AttachCardTraits(new string[0]);
        return c;
    }
    /// <summary>手牌监听器：真有 `CardCreatedInHand(210)` 这条 ability 且 abilityContext=Hand(10)，行 = 手牌唯一有执行器的 ca160(弃自己) ta20 self。</summary>
    static CardDef HandListener()
    {
        var c = new CardDef(HandListenerId, "B550 Hand Listener", "unit", "", "common", "Test", 1, 1, 20, 0, null, subtype: "Infantry",
                            abilityContext: new[] { new CardDef.AbilityContextSpec { Trigger = 210, Name = KwHandHop, Context = CardDef.AbilityContextHand } },
                            abilityContextsVersioned: true,
                            abilityTriggers: new[] { 210 }, abilityTriggersVersioned: true,
                            abilityTargets: new[] { new CardDef.AbilityTargetSpec { Trigger = 210, TargetsAffected = new[] { 20 } } });
        c.AttachTriggerAbilityIndices(new[] { new CardDef.TriggerAbilityIndexSpec { Ab = 0, Lg = 0, Trigger = 210, TriggerValue = 0, Ca = 160, Ta = 20, Pa = 0, Fm = 0, Mult = 0 } });
        return c;
    }
    /// <summary>在场监听器：真有 `CardCreatedInHand(210)` 这条 ability，行 = ca480 ta20 self（只发 bloodthirst 高亮信号，不改数值）。</summary>
    static CardDef BoardListener()
    {
        var c = new CardDef(BoardListenerId, "B550 Board Listener", "unit", "", "common", "Test", 1, 1, 20, 0,
                            keywords: new[] { KwBloodThirst }, subtype: "Infantry",
                            abilityTriggers: new[] { 210 }, abilityTriggersVersioned: true,
                            abilityTargets: new[] { new CardDef.AbilityTargetSpec { Trigger = 210, TargetsAffected = new[] { 20 } } });
        c.AttachTriggerAbilityIndices(new[] { new CardDef.TriggerAbilityIndexSpec { Ab = 0, Lg = 0, Trigger = 210, TriggerValue = 0, Ca = 480, Ta = 20, Pa = 0, Fm = 0, Mult = 0 } });
        return c;
    }
    static BattleContext Ready(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B550_HERO0") }, new List<CardDef> { Hero("B550_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    /// <summary>挂观测器：seatHost 的手牌放手牌监听器；施放方（seatCaster = ctx.Active）slot3 放已「第一次行动」的 bloodthirst 在场监听器。</summary>
    static void AttachCanaries(BattleContext ctx, int seatCaster, int seatHandHost)
    {
        ctx.Players[seatHandHost].Hand.Add(ctx.NewInstance(HandListener()));
        var b = Place(ctx, seatCaster, 3, BoardListener());
        if (b != null) b.AttacksThisTurn = 1;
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
    static int CountTriggerKeyword(BattleContext ctx, string keyword)
    {
        int n = 0; for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Trigger && string.Equals(e.Keyword, keyword, StringComparison.OrdinalIgnoreCase)) n++; }
        return n;
    }
    static int FirstSignalIndex(BattleContext ctx, EvtKind kind, string triggerKeyword = null)
    {
        for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e == null || e.Kind != kind) continue; if (triggerKeyword != null && !string.Equals(e.Keyword, triggerKeyword, StringComparison.OrdinalIgnoreCase)) continue; return i; }
        return -1;
    }
    static int LogCount(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static int NonWarlordUnits(BattleContext ctx, int seat)
    {
        int n = 0; var brd = ctx.Players[seat].Board;
        for (int s = 0; s < brd.Length; s++) { var u = brd[s]; if (u != null && !u.IsWarlord) n++; }
        return n;
    }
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
        list.Sort(delegate (UnitState a, UnitState b) { return a.Instance.Id.CompareTo(b.Instance.Id); });
        return list;
    }
    static List<CardInstance> CreatedIn(List<CardInstance> zone, BattleContext ctx, CardDef caster)
    {
        var list = new List<CardInstance>();
        if (zone == null) return list;
        for (int i = 0; i < zone.Count; i++) { var m = zone[i]; if (m != null && m.Card != null && ReferenceEquals(ctx.CreatedByOf(m), caster)) list.Add(m); }
        return list;
    }
    static string JoinIds(List<CardInstance> zone) { var l = new List<string>(); if (zone != null) foreach (var m in zone) if (m != null && m.Card != null) l.Add(m.Card.Id); return string.Join(",", l.ToArray()); }
    static string IdsOf(List<UnitState> us) { var l = new List<string>(); foreach (var u in us) l.Add(u.Card.Id); return string.Join(",", l.ToArray()); }
    static bool SeqEq(string[] a, string[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        return true;
    }

    // ==================================================================================================
    //  A · GOF48（单行 ca70 fm=8）：原版固定 8 轮逐轮掷骰；boardFull 只闩住后续落场
    // ==================================================================================================
    static void SectionGof48Rounds(OwnerAssertReporter R)
    {
        // (A1) 正常空场 8 格：8 轮全落地；rolls[1..8] 逐轮对应候选下标 1..8 ⇒ 证明每轮各取 1 枚、顺序逐轮。
        ResetAll();
        {
            var card = Get(GOF48); var ctx = Ready(550001); FillRandom(ctx, 0);
            int ri0 = ctx.RandomNumbersIndex; int ic0 = ctx.InstanceCount;
            SetRolls(ctx, ri0, 1, 2, 3, 4, 5, 6, 7, 8);
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card);
            string[] expIds = { "GOF80", "GOF83", "GOF84", "GOF78", "GOF81", "GOF87", "GOF82", "GOF85" };
            bool fresh = us.Count == 8; var seen = new HashSet<int>(); seen.Add(inst);
            for (int i = 0; i < us.Count && fresh; i++) if (us[i].Instance == null || !seen.Add(us[i].Instance.Id) || !ReferenceEquals(ctx.CreatedByOf(us[i].Instance), card) || !ReferenceEquals(us[i].Card, Get(us[i].Card.Id))) fresh = false;
            R.Ok(code == RuleCodes.OK && eb == 20 && ea == 10 && ctx.RandomNumbersIndex - ri0 == 8 && D2bExec == 1 && D2bRows == 1 && D2bSummoned == 8 && D2bCreated == 0 && D2bOverflow == 0,
                "A1.GOF48.normal.free8.8rounds.rngDelta8.summoned8", "code=" + code + " energy=" + eb + "->" + ea + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2bText());
            R.Ok(SeqEq(IdsOf(us).Split(','), expIds) && fresh && NonWarlordUnits(ctx, 0) == 8 && NonWarlordUnits(ctx, 1) == 0,
                "A1.GOF48.normal.landedInRoundOrder=roll1..8(GOF80,GOF83,GOF84,GOF78,GOF81,GOF87,GOF82,GOF85).freshDistinct.createdByGOF48", "got=" + IdsOf(us));
            R.Ok(LogCount(ctx, 0, LogScan) == 8 && ctx.InstanceCount - ic0 == 9 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && ctx.Players[0].Discard[0].Id == inst,
                "A1.GOF48.normal.8GetCardToSummonScans.instances=played1+summoned8.onlyPlayedInDiscard", "scans=" + LogCount(ctx, 0, LogScan) + " instΔ=" + (ctx.InstanceCount - ic0) + " hand=" + ctx.Players[0].Hand.Count + " disc=" + ctx.Players[0].Discard.Count);
            ResetAll();
        }
        // (A2) 半满/满场：先占 fill 个 ⇒ 只剩 8-fill 格。每场都写 8 个互异 raw 值(1..8)：前 free 轮落地（下标 1..free），
        //      之后照常逐轮消耗 raw[free..7] 但不再落场 ⇒ rngΔ 恒 8；落地数 2/1/0；落地卡 = GOF80,GOF83 / GOF80 / 无。
        int[] fills = { 6, 7, 8 }; int[] expSummoned = { 2, 1, 0 }; string[] expLanded = { "GOF80,GOF83", "GOF80", "" };
        for (int fi = 0; fi < fills.Length; fi++)
        {
            ResetAll();
            int fill = fills[fi], free = 8 - fill; string tag = "A2.GOF48.boardFull.free" + free + "(fill" + fill + ")";
            var card = Get(GOF48); var ctx = Ready(550010 + fill); FillRandom(ctx, 0);
            for (int k = 0; k < fill; k++) Place(ctx, 0, AllSlots[k], Pad(0, k));
            int ri0 = ctx.RandomNumbersIndex, ic0 = ctx.InstanceCount;
            SetRolls(ctx, ri0, 1, 2, 3, 4, 5, 6, 7, 8);
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card);
            R.Ok(code == RuleCodes.OK && ea == 10 && ctx.RandomNumbersIndex - ri0 == 8 && D2bExec == 1 && D2bRows == 1 && D2bSummoned == expSummoned[fi] && D2bCreated == 0 && D2bOverflow == 0,
                tag + ".B115FixedRounds.rngDelta8.summoned" + expSummoned[fi] + "(boardFullLatchesDeployOnly)", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2bText());
            R.Ok(IdsOf(us) == expLanded[fi] && us.Count == expSummoned[fi] && NonWarlordUnits(ctx, 0) == fill + expSummoned[fi] && NonWarlordUnits(ctx, 1) == 0,
                tag + ".landsOnlyInRealFreeSlotsFirstRounds=[" + expLanded[fi] + "].noDeployFromLateRolls", "landed=" + IdsOf(us) + " own=" + NonWarlordUnits(ctx, 0) + " foe=" + NonWarlordUnits(ctx, 1));
            R.Ok(LogCount(ctx, 0, LogScan) == 8 && ctx.InstanceCount - ic0 == 1 + expSummoned[fi] + 1 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1 && ctx.Players[0].Discard[0].Id == inst,
                tag + ".8GetCardToSummonScans(onePerRound).instances=played1+landed" + expSummoned[fi] + "+firstFailedAttempt1.noGhostInstances.lateRoundsNeverDeployOrNewInstance", "scans=" + LogCount(ctx, 0, LogScan) + " instΔ=" + (ctx.InstanceCount - ic0) + " hand=" + ctx.Players[0].Hand.Count + " disc=" + ctx.Players[0].Discard.Count);
            bool firstFailLogged = LogCount(ctx, 0, FailLog) == 1;
            R.Ok(firstFailLogged, tag + ".firstFailureLoggedExactlyOnce.lateLatchedRoundsSilentNoDeployAttempt", "failLogs=" + LogCount(ctx, 0, FailLog));
            ResetAll();
        }
        // (A3) 半满 free2 对照：若后续轮次不掷骰 ⇒ raw 游标不会走到 ri0+8；若满场仍落场/造实例 ⇒ 落地数或 instΔ 会超。第二条独立读数：raw 值全 0 ⇒ 前两轮都取下标0(两 GOF79)，仍 rngΔ8。
        ResetAll();
        {
            var card = Get(GOF48); var ctx = Ready(550020); FillRandom(ctx, 0);
            for (int k = 0; k < 6; k++) Place(ctx, 0, AllSlots[k], Pad(0, k));
            int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card);
            R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 8 && IdsOf(us) == "GOF79,GOF79" && D2bSummoned == 2,
                "A3.GOF48.boardFull.free2.rawAllZero.LandsFirstTwoRolls(2xGOF79).stillRngDelta8", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + IdsOf(us) + " " + D2bText());
            ResetAll();
        }
    }

    // ==================================================================================================
    //  B · 其余代表卡不回归（fm≤1 每行 1 轮 ⇒ 与订正前逐字同；多行半满仍逐行各掷）
    // ==================================================================================================
    static void CheckNormalCa70(OwnerAssertReporter R, string id, int seed, int[] rolls, string[] expectedIds, int expectCost)
    {
        ResetAll();
        var card = Get(id); var ctx = Ready(seed); FillRandom(ctx, 0);
        int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, rolls);
        int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
        var us = SummonedInOrder(ctx, 0, card);
        R.Ok(code == RuleCodes.OK && eb == 20 && ea == 20 - expectCost && ctx.RandomNumbersIndex - ri0 == rolls.Length && D2bExec == 1 && D2bRows == rolls.Length && D2bSummoned == expectedIds.Length && D2bCreated == 0 && D2bOverflow == 0,
            "B1." + id + ".normal.rolls[" + string.Join(",", Array.ConvertAll(rolls, x => x.ToString())) + "].rngDelta" + rolls.Length + ".summoned" + expectedIds.Length, "code=" + code + " energy=" + eb + "->" + ea + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2bText());
        R.Ok(SeqEq(IdsOf(us).Split(','), expectedIds) && NonWarlordUnits(ctx, 0) == expectedIds.Length && NonWarlordUnits(ctx, 1) == 0,
            "B1." + id + ".normal.boardSummonsInRoundOrder=" + string.Join(">", expectedIds), "got=" + IdsOf(us));
        ResetAll();
    }
    static void SectionRepresentatives(OwnerAssertReporter R)
    {
        // GSC52 ca70 fm0 2行候选5：rolls[3,4]→GSC8,GSC68；SAU50 ca70 fm0 3行候选6：rolls[5,4,3]→SAU6,SAU5,SAU4
        CheckNormalCa70(R, GSC52, 550101, new[] { 3, 4 }, new[] { "GSC8", "GSC68" }, 3);
        CheckNormalCa70(R, SAU50, 550102, new[] { 5, 4, 3 }, new[] { "SAU6", "SAU5", "SAU4" }, 5);

        // (B2) TL72 ca70 fm0 4行，先占6格只剩2格：每行 repeats=1（各自一次 GetCardsToSummon，失败只停本行）⇒ 照旧 rngΔ4、前两行落地TL2×2、后两行落不下。
        ResetAll();
        {
            var card = Get(TL72); var ctx = Ready(550103); FillRandom(ctx, 0);
            for (int k = 0; k < 6; k++) Place(ctx, 0, AllSlots[k], Pad(0, k));
            int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card);
            R.Ok(code == RuleCodes.OK && ea == 14 && ctx.RandomNumbersIndex - ri0 == 4 && D2bExec == 1 && D2bRows == 4 && D2bSummoned == 2 && IdsOf(us) == "TL2,TL2" && us[0].Instance.Id != us[1].Instance.Id && NonWarlordUnits(ctx, 0) == 8,
                "B2.TL72.free2of8.4rowsEachOnce.rngDelta4.summoned2(TL2x2).unchanged", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + IdsOf(us) + " " + D2bText());
            R.Ok(LogCount(ctx, 0, LogScan) == 4 && LogCount(ctx, 0, FailLog) == 2, "B2.TL72.4scans(onePerRow).2rowsFailDeploy.latentRoundsNotApplicablePerRowRepeats1", "scans=" + LogCount(ctx, 0, LogScan) + " failLogs=" + LogCount(ctx, 0, FailLog));
            ResetAll();
        }
        // (B3) EC48 ca70 fm0 3行，先占7格只剩1格：每行仍各掷一次（候选5）⇒ rngΔ3；仅 row0 EC33 落地；row1/row2 各记一次落不下。
        ResetAll();
        {
            var card = Get(EC48); var ctx = Ready(550104); FillRandom(ctx, 0);
            for (int k = 0; k < 7; k++) Place(ctx, 0, AllSlots[k], Pad(0, k));
            int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card);
            R.Ok(code == RuleCodes.OK && ea == 13 && ctx.RandomNumbersIndex - ri0 == 3 && D2bExec == 1 && D2bRows == 3 && D2bSummoned == 1 && IdsOf(us) == "EC33" && NonWarlordUnits(ctx, 0) == 8 && NonWarlordUnits(ctx, 1) == 0,
                "B3.EC48.free1of8.3rowsStillEachRoll.rngDelta3.summoned1(EC33).unchanged", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + IdsOf(us) + " " + D2bText());
            R.Ok(LogCount(ctx, 0, LogScan) == 3 && LogCount(ctx, 0, FailLog) == 2, "B3.EC48.3scans.2rowsFail.perRowRepeats1Unchanged", "scans=" + LogCount(ctx, 0, LogScan) + " failLogs=" + LogCount(ctx, 0, FailLog));
            ResetAll();
        }
        // (B4) GOF48 half-full free2 + roll 较大值取模：raw[29,30,31,59,60,61,89,90]%30=[29,0,1,29,0,1,29,0]；
        //      只有前两轮落地 ⇒ GOF7,GOF79；后 6 个 raw 照耗（若不耗则 rngΔ=2 而非 8）。summoned 计数 2。
        ResetAll();
        {
            var card = Get(GOF48); var ctx = Ready(550105); FillRandom(ctx, 0);
            for (int k = 0; k < 6; k++) Place(ctx, 0, AllSlots[k], Pad(0, k));
            int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 29, 30, 31, 59, 60, 61, 89, 90);
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var us = SummonedInOrder(ctx, 0, card);
            R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 8 && IdsOf(us) == "GOF7,GOF79" && D2bSummoned == 2 && D2bRows == 1 && NonWarlordUnits(ctx, 0) == 8,
                "B4.GOF48.boardFull.free2.moduloRolls[29,30,31,59,60,61,89,90].landsRound0,1=GOF7,GOF79.consumesAll8", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + IdsOf(us) + " " + D2bText());
            ResetAll();
        }
        // (B5) TL53 ca100 fm1 3行正常空手：照旧 3 枚 rolls[0,1,2]→TL67,TL7,TL8 进手；created3 overflow0；rngΔ3。
        ResetAll();
        {
            var card = Get(TL53); var ctx = Ready(550106); FillRandom(ctx, 0); int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2);
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var made = CreatedIn(ctx.Players[0].Hand, ctx, card);
            R.Ok(code == RuleCodes.OK && ea == 16 && ctx.RandomNumbersIndex - ri0 == 3 && D2bExec == 1 && D2bRows == 3 && D2bSummoned == 0 && D2bCreated == 3 && D2bOverflow == 0 && JoinIds(made) == "TL67,TL7,TL8" && ctx.Players[0].Hand.Count == 3 && ctx.Players[0].Discard.Count == 1,
                "B5.TL53.normal.3rows.rngDelta3.created3(TL67,TL7,TL8).overflow0.unchanged", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " made=" + JoinIds(made) + " " + D2bText());
            R.Ok(D2aExec == 0 && G45Exec == 0 && LnRows == 0, "B5.TL53.normal.otherOwnersZero(d2a/gsc45/lineA)", D2aText() + " " + G45Text() + " " + LnText());
            ResetAll();
        }
    }

    // ==================================================================================================
    //  C · 零 RNG 路径不受影响（候选 N≤1：GetRandomInt 不耗游标；合成小池临时替换 RawCardPoolProvider，finally 还原）
    // ==================================================================================================
    static void SectionZeroRng(OwnerAssertReporter R)
    {
        ResetAll();
        var orig = CardDef.RawCardPoolProvider;
        try
        {
            // (C1) GOF48 合成池 [GOF79] ⇒ 候选 N=1。正常空场：8 轮各取唯一候选（不耗游标）→ 8 张 GOF79、rngΔ0、扫池 8 次。
            ResetAll(); CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("GOF79") }; };
            {
                var ctx = Ready(550201); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GOF48), out inst, out eb, out ea);
                var us = SummonedInOrder(ctx, 0, Get(GOF48));
                R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && D2bSummoned == 8 && us.Count == 8 && IdsOf(us) == "GOF79,GOF79,GOF79,GOF79,GOF79,GOF79,GOF79,GOF79" && LogCount(ctx, 0, LogScan) == 8,
                    "C1.SYN.N1.GOF48.pool[GOF79].normal.8rounds.8summons.rngDelta0(N<=1不耗游标)", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + IdsOf(us) + " scans=" + LogCount(ctx, 0, LogScan) + " " + D2bText());
                bool fresh = us.Count == 8; var ids = new HashSet<int>(); ids.Add(inst); for (int i = 0; i < us.Count && fresh; i++) if (!ids.Add(us[i].Instance.Id)) fresh = false;
                R.Ok(fresh, "C1.SYN.N1.GOF48.eightFreshDistinctInstances");
            }
            // (C2) 同上 N=1、半满 free2：零 RNG，但轮数仍固定 8（扫池 8 次；旧 B115 只会 3 次），前两轮落地 GOF79×2，后 6 轮不落场。
            ResetAll(); CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("GOF79") }; };
            {
                var ctx = Ready(550202); FillRandom(ctx, 7); for (int k = 0; k < 6; k++) Place(ctx, 0, AllSlots[k], Pad(0, k));
                int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GOF48), out inst, out eb, out ea);
                var us = SummonedInOrder(ctx, 0, Get(GOF48));
                R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && D2bSummoned == 2 && IdsOf(us) == "GOF79,GOF79" && NonWarlordUnits(ctx, 0) == 8 && LogCount(ctx, 0, LogScan) == 8 && LogCount(ctx, 0, FailLog) == 1,
                    "C2.SYN.N1.GOF48.pool[GOF79].boardFull.free2.still8GetCardToSummonRounds.rngDelta0.summoned2.late6RoundsRollButNeverDeploy", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + IdsOf(us) + " scans=" + LogCount(ctx, 0, LogScan) + " failLogs=" + LogCount(ctx, 0, FailLog) + " " + D2bText());
            }
            // (C3) 同上 N=1、满场 free0：仍扫池 8 次、rngΔ0、落地 0、不造多余实例（play1 + firstFailAttempt1）。
            ResetAll(); CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("GOF79") }; };
            {
                var ctx = Ready(550203); FillRandom(ctx, 7); for (int k = 0; k < 8; k++) Place(ctx, 0, AllSlots[k], Pad(0, k));
                int ri0 = ctx.RandomNumbersIndex, ic0 = ctx.InstanceCount; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GOF48), out inst, out eb, out ea);
                var us = SummonedInOrder(ctx, 0, Get(GOF48));
                R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && D2bSummoned == 0 && us.Count == 0 && NonWarlordUnits(ctx, 0) == 8 && LogCount(ctx, 0, LogScan) == 8 && ctx.InstanceCount - ic0 == 2,
                    "C3.SYN.N1.GOF48.pool[GOF79].boardFull.free0.8roundsScanned.rngDelta0.summoned0.noDeploy.noGhostInstances", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + us.Count + " scans=" + LogCount(ctx, 0, LogScan) + " instΔ=" + (ctx.InstanceCount - ic0) + " " + D2bText());
            }
            // (C4) GOF48 合成池 [EC48] ⇒ Goff 过滤后候选 N=0：8 轮全空转、rngΔ0、summoned0、扫池 8 次。
            ResetAll(); CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get(EC48) }; };
            {
                var ctx = Ready(550204); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GOF48), out inst, out eb, out ea);
                R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && D2bSummoned == 0 && NonWarlordUnits(ctx, 0) == 0 && LogCount(ctx, 0, LogScan) == 8,
                    "C4.SYN.N0.GOF48.pool[EC48].emptyCandidates.8rounds.0summons.rngDelta0", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " scans=" + LogCount(ctx, 0, LogScan) + " " + D2bText());
            }
            // (C5) GSC52 ca70 fm0 2行 合成池 [GSC7] N=1：2 行各取 GSC7、不耗游标、rngΔ0、两张全新实例。
            ResetAll(); CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("GSC7") }; };
            {
                var ctx = Ready(550205); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(GSC52), out inst, out eb, out ea);
                var us = SummonedInOrder(ctx, 0, Get(GSC52));
                R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && D2bRows == 2 && D2bSummoned == 2 && IdsOf(us) == "GSC7,GSC7" && us[0].Instance.Id != us[1].Instance.Id && us[0].Instance.Id != inst && us[1].Instance.Id != inst,
                    "C5.SYN.N1.GSC52.pool[GSC7].2summons.rngDelta0.freshDistinct", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " landed=" + IdsOf(us) + " " + D2bText());
            }
            // (C6) TL53 ca100 合成池 [TL67] N=1：3 行各取 TL67、rngΔ0、created3；随后满手直调：3 行全溢出，rngΔ0、created0/overflow3，且 3 张溢出仍各发两跳。
            ResetAll(); CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get("TL67") }; };
            {
                var ctx = Ready(550206); FillRandom(ctx, 7); int ri0 = ctx.RandomNumbersIndex; int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(TL53), out inst, out eb, out ea);
                var made = CreatedIn(ctx.Players[0].Hand, ctx, Get(TL53)); bool fresh = made.Count == 3 && made[0].Id != made[1].Id && made[1].Id != made[2].Id;
                R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && D2bRows == 3 && D2bCreated == 3 && D2bOverflow == 0 && JoinIds(made) == "TL67,TL67,TL67" && fresh && LogCount(ctx, 0, LogScan) == 3,
                    "C6.SYN.N1.TL53.pool[TL67].normal.3freshCopies.rngDelta0.created3", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " made=" + JoinIds(made) + " " + D2bText());
                ResetAll();
                var ctx2 = Ready(550207); FillRandom(ctx2, 7); int ri2 = ctx2.RandomNumbersIndex;
                for (int k = 0; k < ctx2.Vars.handLimit; k++) ctx2.Players[0].Hand.Add(ctx2.NewInstance(Pad(0, k)));
                AttachCanaries(ctx2, 0, 1); ctx2.ClearSignals(); int ev = ctx2.Events.Count;
                int fired = -9; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx2, 0, Get(TL53), null, out fired);
                int handSig = CountTriggerKeyword(ctx2, KwHandHop), boardSig = CountTriggerKeyword(ctx2, KwBloodThirst);
                R.Ok(claimed && fired == 0 && ctx2.RandomNumbersIndex == ri2 && D2bExec == 1 && D2bRows == 3 && D2bCreated == 0 && D2bOverflow == 3 && LogCount(ctx2, 0, LogScan) == 3,
                    "C6.SYN.N1.TL53.pool[TL67].handFull.direct.3freshCopiesOverflow.rngDelta0.created0.overflow3", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx2.RandomNumbersIndex - ri2) + " " + D2bText());
                // 直调门不泵行动队列：同一张手牌监听器连续 3 次广播只有第 1 次真正入队（pending 去重）⇒ 外部手牌读数封顶 1（旧代码溢出 0 次广播 ⇒ 这里会是 0）；
                // 棋盘监听器是同步即发，逐次可数 ⇒ boardSig/boardLog=3 证明三个溢出实例各发了一次棋盘跳。LineA 基准走同一 ForTest 门，读法相同。
                R.Ok(handSig == 1 && LogCount(ctx2, ev, LogHandHop) == 1 && boardSig == 3 && LogCount(ctx2, ev, LogBoardHop) == 3,
                    "C6.SYN.N1.TL53.pool[TL67].handFull.overflow3stillBroadcastsCardCreatedBothHops.rngDelta0(handHopFirstQueued=1.pendingDedupeNoPump.boardHopSync=3)", "handSig=" + handSig + " handLog=" + LogCount(ctx2, ev, LogHandHop) + " boardSig=" + boardSig + " boardLog=" + LogCount(ctx2, ev, LogBoardHop));
                ResetAll();
            }
            // (C7) TL53 合成池 [EC48] ⇒ N=0：3 行空转 rngΔ0、created0 overflow0、无广播。
            ResetAll(); CardDef.RawCardPoolProvider = delegate { return new List<CardDef> { Get(EC48) }; };
            {
                var ctx = Ready(550208); FillRandom(ctx, 7); AttachCanaries(ctx, 0, 1); ctx.ClearSignals(); int ev = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
                int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, Get(TL53), out inst, out eb, out ea);
                R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex == ri0 && D2bRows == 3 && D2bCreated == 0 && D2bOverflow == 0 && ctx.Players[0].Hand.Count == 0 && CountTriggerKeyword(ctx, KwHandHop) == 0 && LogCount(ctx, ev, LogHandHop) == 0 && LogCount(ctx, ev, LogBoardHop) == 0,
                    "C7.SYN.N0.TL53.pool[EC48].emptyCandidates.3rows.rngDelta0.created0.overflow0.noBroadcast", "rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " handSig=" + CountTriggerKeyword(ctx, KwHandHop) + " " + D2bText());
            }
        }
        finally { CardDef.RawCardPoolProvider = orig; ResetAll(); }
        R.Ok(CardDef.RawCardPool != null && CardDef.RawCardPool.Count == _pool.Count && Get("GOF48") != null && Get(TL53) != null, "C8.providerRestored.realPoolBack.unchanged", "pool=" + (CardDef.RawCardPool == null ? -1 : CardDef.RawCardPool.Count));
    }

    // ==================================================================================================
    //  D · 溢出广播两跳：D2b / D2a / GSC45 与 s510 LineA.CreateFixed 基准同口径；计数不变；未溢出照旧；230 预广播顺序不变
    // ==================================================================================================
    static void SectionD2bBroadcast(OwnerAssertReporter R)
    {
        // (D1) TL53 自然出牌 9 白板 + TL53（打出离手→9）：row0 TL67 进手到10、row1 TL7 / row2 TL8 溢出进弃牌堆。3 个实例都造出来 ⇒ 各发手牌+棋盘两跳 = 3/3。
        ResetAll();
        {
            var card = Get(TL53); var ctx = Ready(550301); FillRandom(ctx, 0); AttachCanaries(ctx, 0, 1);
            for (int k = 0; k < 9; k++) ctx.Players[0].Hand.Add(ctx.NewInstance(Pad(0, k)));
            int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2); ctx.ClearSignals(); int ev = ctx.Events.Count;
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var ps = ctx.Players[0]; var madeHand = CreatedIn(ps.Hand, ctx, card); var madeDisc = CreatedIn(ps.Discard, ctx, card);
            int handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int handLog = LogCount(ctx, ev, LogHandHop), boardLog = LogCount(ctx, ev, LogBoardHop);
            R.Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - ri0 == 3 && D2bExec == 1 && D2bRows == 3 && D2bSummoned == 0 && D2bCreated == 1 && D2bOverflow == 2,
                "D1.D2b.TL53.hand9.mixed.countersUnchanged.exec1.rows3.created1.overflow2.rngDelta3", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2bText());
            R.Ok(ps.Hand.Count == 10 && JoinIds(madeHand) == "TL67" && ps.Hand[9].Id == madeHand[0].Id && JoinIds(madeDisc) == "TL7,TL8" && ps.Discard.Count == 3 && ps.Discard[2].Id == inst && ea == 16,
                "D1.D2b.TL53.hand9.landed=[TL67]as10th.overflow=[TL7,TL8]inDiscardThenPlayed", "hand=" + ps.Hand.Count + " landed=" + JoinIds(madeHand) + " spill=" + JoinIds(madeDisc) + " discard=" + ps.Discard.Count);
            R.Ok(handSig == 3 && handLog == 3 && boardSig == 3 && boardLog == 3,
                "D1.D2b.TL53.hand9.CardCreatedBothHopsForAll3Instances(1landed+2overflow).handSig3.log3.boardSig3.log3", "handSig=" + handSig + " handLog=" + handLog + " boardSig=" + boardSig + " boardLog=" + boardLog);
            string n67 = "「" + Get("TL67").Name + "」被造出来", n7 = "「" + Get("TL7").Name + "」被造出来", n8 = "「" + Get("TL8").Name + "」被造出来";
            R.Ok(LogCount(ctx, ev, n67 + " ⇒ 1 个手牌监听器入队") == 1 && LogCount(ctx, ev, n7 + " ⇒ 1 个手牌监听器入队") == 1 && LogCount(ctx, ev, n8 + " ⇒ 1 个手牌监听器入队") == 1
                && LogCount(ctx, ev, n67 + " ⇒ 1 个在场监听器入队") == 1 && LogCount(ctx, ev, n7 + " ⇒ 1 个在场监听器入队") == 1 && LogCount(ctx, ev, n8 + " ⇒ 1 个在场监听器入队") == 1,
                "D1.D2b.TL53.hand9.bothHopsLogEachCreatedInstanceByItsOwnName(TL67/Barbgaunt landed,TL7/Gargoyle+TL8/Genestealer overflow)", "nameLogs hand(" + Get("TL67").Name + "/" + Get("TL7").Name + "/" + Get("TL8").Name + ")=" + LogCount(ctx, ev, n67 + " ⇒ 1 个手牌监听器入队") + "/" + LogCount(ctx, ev, n7 + " ⇒ 1 个手牌监听器入队") + "/" + LogCount(ctx, ev, n8 + " ⇒ 1 个手牌监听器入队"));
            R.Ok(ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Discard.Count == 1 && ReferenceEquals(ctx.CreatedByOf(ctx.Players[1].Discard[0]), null), "D1.D2b.TL53.foeHandUntouched.handHopListenerQueued3TimesThenSelfDiscardedOnceByPump", "foeHand=" + ctx.Players[1].Hand.Count + " foeDisc=" + ctx.Players[1].Discard.Count);
            ResetAll();
        }
        // (D2) TL53 手牌已满10，ForTest 直调生产入口：3 行全溢出 → created0 overflow3、rngΔ3；3 张溢出实例仍各发两跳 = 手牌信号3/日志3 + 棋盘信号3/日志3。
        ResetAll();
        {
            var card = Get(TL53); var ctx = Ready(550302); FillRandom(ctx, 0); AttachCanaries(ctx, 0, 1);
            for (int k = 0; k < 10; k++) ctx.Players[0].Hand.Add(ctx.NewInstance(Pad(0, k)));
            int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2); ctx.ClearSignals(); int ev = ctx.Events.Count;
            int fired = -9; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired);
            var ps = ctx.Players[0]; var spill = CreatedIn(ps.Discard, ctx, card);
            int handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int handLog = LogCount(ctx, ev, LogHandHop), boardLog = LogCount(ctx, ev, LogBoardHop);
            R.Ok(claimed && fired == 0 && ctx.RandomNumbersIndex - ri0 == 3 && D2bExec == 1 && D2bRows == 3 && D2bCreated == 0 && D2bOverflow == 3 && D2bSummoned == 0,
                "D2.D2b.TL53.handFull10.direct.countersUnchanged.created0.overflow3.fired0.rngDelta3", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2bText());
            R.Ok(JoinIds(spill) == "TL67,TL7,TL8" && ps.Discard.Count == 3 && ps.Hand.Count == 10 && spill.Count == 3 && spill[0].Id != spill[1].Id && spill[1].Id != spill[2].Id && spill[2].Id != spill[0].Id && ReferenceEquals(ctx.CreatedByOf(spill[0]), card) && ReferenceEquals(ctx.CreatedByOf(spill[1]), card) && ReferenceEquals(ctx.CreatedByOf(spill[2]), card),
                "D2.D2b.TL53.handFull10.all3OverflowInDiscardOrder=[TL67,TL7,TL8].freshDistinct.createdByTL53.handUntouched", "spill=" + JoinIds(spill) + " n=" + spill.Count + " ids=" + (spill.Count == 3 ? spill[0].Id + "/" + spill[1].Id + "/" + spill[2].Id : "?") + " by=" + (spill.Count > 0 && ctx.CreatedByOf(spill[0]) != null ? ctx.CreatedByOf(spill[0]).Id : "null") + " hand=" + ps.Hand.Count + " disc=" + ps.Discard.Count + " foeHand=" + ctx.Players[1].Hand.Count + " foe0=" + (ctx.Players[1].Hand.Count > 0 ? ctx.Players[1].Hand[0].Card.Id : "-"));
            // 直调门不泵队列：同一手牌监听器只第 1 次真正入队（pending 去重）⇒ handSig/handLog=1；全溢出无 landed ⇒ 旧代码只会 0。棋盘监听器同步逐次可数 = 3。
            R.Ok(handSig == 1 && handLog == 1 && boardSig == 3 && boardLog == 3,
                "D2.D2b.TL53.handFull10.overflow3stillBroadcastsCardCreatedBothHops(handHopQueued1.pendingDedupeNoPump;boardHopSync3;oldCodeOverflow0/0)", "handSig=" + handSig + " handLog=" + handLog + " boardSig=" + boardSig + " boardLog=" + boardLog);
            R.Ok(ctx.Players[1].Hand.Count == 0 && ctx.Players[1].Discard.Count == 1 && ctx.Players[1].Discard[0].Card.Id == HandListenerId && CountSignals(ctx, EvtKind.SabotageCreated) == 0 && boardSig == 3 && handSig == 1, "D2.D2b.TL53.nonSabotageCards.noSabotageSignal.onlyCardCreatedHops.foeHandHopListenerQueuedAndSelfDiscardedByItsTrigger", "sab=" + CountSignals(ctx, EvtKind.SabotageCreated) + " handSig=" + handSig + " boardSig=" + boardSig + " foeHand=" + ctx.Players[1].Hand.Count + " foeDisc=" + ctx.Players[1].Discard.Count + " foeDisc0=" + (ctx.Players[1].Discard.Count > 0 ? ctx.Players[1].Discard[0].Card.Id : "-"));
            ResetAll();
        }
    }

    static void SectionD2aBroadcast(OwnerAssertReporter R)
    {
        // (D3) EC52 自然出牌空手：3 行各造 1 张 Combat Elixir 进手（未溢出）⇒ CardCreated 两跳照旧 3/3；D2a 计数 created3 overflow0。
        ResetAll();
        {
            var card = Get(EC52); var ctx = Ready(550311); FillRandom(ctx, 0); AttachCanaries(ctx, 0, 1);
            int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2); ctx.ClearSignals(); int ev = ctx.Events.Count;
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var ps = ctx.Players[0]; var made = CreatedIn(ps.Hand, ctx, card);
            int handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int handLog = LogCount(ctx, ev, LogHandHop), boardLog = LogCount(ctx, ev, LogBoardHop);
            R.Ok(code == RuleCodes.OK && ea == 16 && ctx.RandomNumbersIndex - ri0 == 3 && D2aExec == 1 && D2aRows == 3 && D2aCreated == 3 && D2aOverflow == 0 && D2bExec == 0 && G45Exec == 0,
                "D3.D2a.EC52.normal.emptyHand.countersUnchanged.exec1.rows3.created3.overflow0.rngDelta3", "code=" + code + " energy=" + eb + "->" + ea + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2aText() + " " + D2bText());
            R.Ok(made.Count == 3 && ps.Hand.Count == 3 && JoinIds(made) == "5a8a11b2a89796f48b34fbec8db6f452,70199b6f183ec364082ca16e62f3d0cb,6e6d14006d8e9514b83a6c99e572081c" && CountSignals(ctx, EvtKind.SabotageCreated) == 0,
                "D3.D2a.EC52.normal.landed3ElixirsInHandOrder(AntrakSilk,Heliotrophos,Quail).noSabotageSignal", "hand=" + JoinIds(made));
            R.Ok(handSig == 3 && handLog == 3 && boardSig == 3 && boardLog == 3,
                "D3.D2a.EC52.normal.unoverflowedPathStillBroadcastsBothHops.handSig3.log3.boardSig3.log3", "handSig=" + handSig + " handLog=" + handLog + " boardSig=" + boardSig + " boardLog=" + boardLog);
            ResetAll();
        }
        // (D4) EC52 自然出牌手牌先到上限-1：row0 Antrak Silk 进手到上限、row1 Heliotrophos / row2 Quail 溢出进弃牌堆。
        //      ⇒ 计数不变 created1 overflow2、rngΔ3；3 个实例都发两跳 = 3/3（旧 D2a 只对 landed 发 ⇒ 只会 1/1）。
        ResetAll();
        {
            var card = Get(EC52); var ctx = Ready(550312); FillRandom(ctx, 0); AttachCanaries(ctx, 0, 1);
            var ps = ctx.Players[0]; int limit = ctx.Vars.handLimit;
            for (int i = 0; i < limit - 1; i++) ps.Hand.Add(ctx.NewInstance(PlainTactic("B550_FILL_" + i)));
            int ri0 = ctx.RandomNumbersIndex; SetRolls(ctx, ri0, 0, 1, 2); ctx.ClearSignals(); int ev = ctx.Events.Count;
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var madeHand = CreatedIn(ps.Hand, ctx, card); var spill = CreatedIn(ps.Discard, ctx, card);
            int handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int handLog = LogCount(ctx, ev, LogHandHop), boardLog = LogCount(ctx, ev, LogBoardHop);
            R.Ok(code == RuleCodes.OK && ea == 16 && ctx.RandomNumbersIndex - ri0 == 3 && D2aExec == 1 && D2aRows == 3 && D2aCreated == 1 && D2aOverflow == 2 && D2bExec == 0,
                "D4.D2a.EC52.handLimit-1.mixed.countersUnchanged.exec1.rows3.created1.overflow2.rngDelta3", "code=" + code + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2aText());
            R.Ok(ps.Hand.Count == limit && JoinIds(madeHand) == "5a8a11b2a89796f48b34fbec8db6f452" && JoinIds(spill) == "70199b6f183ec364082ca16e62f3d0cb,6e6d14006d8e9514b83a6c99e572081c" && ps.Discard.Count == 3 && ps.Discard[2].Id == inst,
                "D4.D2a.EC52.mixed.landed=[AntrakSilk]overflow=[Heliotrophos,Quail]thenPlayedEC52", "hand=" + ps.Hand.Count + "/" + limit + " landed=" + JoinIds(madeHand) + " spill=" + JoinIds(spill) + " disc=" + ps.Discard.Count);
            R.Ok(handSig == 3 && handLog == 3 && boardSig == 3 && boardLog == 3,
                "D4.D2a.EC52.overflowPathBroadcastsBothHopsForAll3Instances(1landed+2overflow).handSig3.log3.boardSig3.log3", "handSig=" + handSig + " handLog=" + handLog + " boardSig=" + boardSig + " boardLog=" + boardLog);
            R.Ok(LogCount(ctx, ev, "「Heliotrophos」被造出来 ⇒ 1 个手牌监听器入队") == 1 && LogCount(ctx, ev, "「Quail」被造出来 ⇒ 1 个手牌监听器入队") == 1 && LogCount(ctx, ev, "「Heliotrophos」被造出来 ⇒ 1 个在场监听器入队") == 1 && LogCount(ctx, ev, "「Quail」被造出来 ⇒ 1 个在场监听器入队") == 1,
                "D4.D2a.EC52.overflowInstancesNamedInBothHopsHeliotrophos+Quail", "HelioLog=" + LogCount(ctx, ev, "「Heliotrophos」被造出来") + " QuailLog=" + LogCount(ctx, ev, "「Quail」被造出来"));
            ResetAll();
        }
        // (D5) EC52 手牌已满10，ForTest 直调：3 行全溢出（raw 5 → Xylocil×3）⇒ created0 overflow3、rngΔ3；0 落地仍 3 次两跳。
        ResetAll();
        {
            var card = Get(EC52); var ctx = Ready(550313); FillRandom(ctx, 5); AttachCanaries(ctx, 0, 1);
            var ps = ctx.Players[0]; int limit = ctx.Vars.handLimit;
            for (int i = 0; i < limit; i++) ps.Hand.Add(ctx.NewInstance(PlainTactic("B550_FULL_" + i)));
            ctx.ClearSignals(); int ev = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int fired = -7; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired);
            var spill = CreatedIn(ps.Discard, ctx, card);
            int handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int handLog = LogCount(ctx, ev, LogHandHop), boardLog = LogCount(ctx, ev, LogBoardHop);
            R.Ok(claimed && fired == 0 && ctx.RandomNumbersIndex - ri0 == 3 && D2aExec == 1 && D2aRows == 3 && D2aCreated == 0 && D2aOverflow == 3 && ps.Hand.Count == limit && ps.Discard.Count == 3,
                "D5.D2a.EC52.handFull10.direct.allOverflow.countersUnchanged.created0.overflow3.fired0.rngDelta3", "claimed=" + claimed + " fired=" + fired + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + D2aText());
            bool allXylo = spill.Count == 3; for (int i = 0; i < spill.Count && allXylo; i++) if (spill[i].Card.Id != "aa45079b714e3ff498549e533c5954a1") allXylo = false;
            R.Ok(allXylo && spill[0].Id != spill[1].Id && spill[1].Id != spill[2].Id && ReferenceEquals(ctx.CreatedByOf(spill[0]), card), "D5.D2a.EC52.allOverflow.templatesXylocilX3.freshDistinct.createdByEC52", "spill=" + JoinIds(spill));
            // 直调门不泵队列：手牌监听器 pending 去重 ⇒ 第 1 次即入队（全溢出无 landed，旧代码为 0）；棋盘监听器同步逐次 = 3。
            R.Ok(handSig == 1 && handLog == 1 && boardSig == 3 && boardLog == 3,
                "D5.D2a.EC52.allOverflow3stillBroadcastsBothHops(handHopQueued1.pendingDedupeNoPump;boardHopSync3;oldCodeOverflow0/0)", "handSig=" + handSig + " handLog=" + handLog + " boardSig=" + boardSig + " boardLog=" + boardLog);
            R.Ok(LogCount(ctx, ev, "「Xylocil」被造出来 ⇒ 1 个手牌监听器入队") == 1 && LogCount(ctx, ev, "「Xylocil」被造出来 ⇒ 1 个在场监听器入队") == 3, "D5.D2a.EC52.allOverflow.XylocilNamedInFirstHandHopAndAll3BoardHops");
            ResetAll();
        }
    }

    static void SectionGsc45Broadcast(OwnerAssertReporter R)
    {
        // (D6) GSC45 自然出牌、敌方手空（未溢出）：1 张 Improvised Barricade(230) 进敌方手；破坏预广播仍先发；CardCreated 两跳照旧 1/1；计数 created1/hits1。
        ResetAll();
        {
            var card = Get(GSC45); var ctx = Ready(550321); FillRandom(ctx, 1); AttachCanaries(ctx, 0, 0);
            int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); int ev = ctx.Events.Count; int tally0 = ctx.Tally.SabotageOf(0);
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var foe = ctx.Players[1]; var made = foe.Hand.Count == 1 ? foe.Hand[0] : null;
            int sabSig = CountSignals(ctx, EvtKind.SabotageCreated), handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int iSab = FirstSignalIndex(ctx, EvtKind.SabotageCreated), iHop = FirstSignalIndex(ctx, EvtKind.Trigger, KwHandHop);
            R.Ok(code == RuleCodes.OK && eb == 20 && ea == 15 && ctx.RandomNumbersIndex - ri0 == 1 && G45Exec == 1 && G45Ca100Runs == 1 && G45HandBuffRuns == 1 && G45Created == 1 && G45Hits == 1 && D2aExec == 0 && D2bExec == 0,
                "D6.GSC45.normal.enemyHandEmpty.countersUnchanged.exec1.ca100run1.ca50run1.created1.hits1.rngDelta1", "code=" + code + " energy=" + eb + "->" + ea + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + G45Text());
            R.Ok(made != null && made.Card != null && made.Card.Name == "Improvised Barricade" && made.Card.SpellType == 230 && foe.Hand.Count == 1 && foe.Discard.Count == 0 && ctx.Tally.SabotageOf(0) == tally0 + 1 && sabSig == 1,
                "D6.GSC45.normal.tokenLandedImprovisedBarricade230.tally+1.sabotageSignal1", "made=" + (made != null && made.Card != null ? made.Card.Name : "none") + " tallyΔ=" + (ctx.Tally.SabotageOf(0) - tally0) + " sabSig=" + sabSig);
            R.Ok(handSig == 1 && LogCount(ctx, ev, LogHandHop) == 1 && boardSig == 1 && LogCount(ctx, ev, LogBoardHop) == 1 && iSab >= 0 && iHop > iSab,
                "D6.GSC45.normal.unoverflowedPathStillBroadcastsBothHops.handSig1.boardSig1.sabotagePreBroadcastStillBeforeCardCreated(iSab<iHop)", "handSig=" + handSig + " handLog=" + LogCount(ctx, ev, LogHandHop) + " boardSig=" + boardSig + " boardLog=" + LogCount(ctx, ev, LogBoardHop) + " iSab=" + iSab + " iHop=" + iHop);
            ResetAll();
        }
        // (D7) GSC45 敌方手牌已满10（溢出）：新 token 进敌方弃牌堆；计数不变 Created0/hits0；破坏预广播 tally+1/SabotageCreated1 仍在（state1 进手前）；
        //      🆕 溢出实例也发 CardCreated 两跳 = 手牌信号1/日志1 + 棋盘信号1/日志1（旧代码 0/0），且 SabotageCreated 信号先于 CardCreatedInHand 信号（state1→state3）。
        ResetAll();
        {
            var card = Get(GSC45); var ctx = Ready(550322); FillRandom(ctx, 1); AttachCanaries(ctx, 0, 0);
            var ps = ctx.Players[0]; var foe = ctx.Players[1]; int limit = ctx.Vars.handLimit;
            for (int i = 0; i < limit; i++) foe.Hand.Add(ctx.NewInstance(Pad(1, i)));
            int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); int ev = ctx.Events.Count; int tally0 = ctx.Tally.SabotageOf(0); int modsBefore = ctx.CostMods.Count; int recsBefore = foe.HandEffectRecords.Count;
            int inst, eb, ea; int code = PlayTacticFromHand(ctx, 0, card, out inst, out eb, out ea);
            var dropped = foe.Discard.Count == 1 ? foe.Discard[0] : null;
            int sabSig = CountSignals(ctx, EvtKind.SabotageCreated), handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int iSab = FirstSignalIndex(ctx, EvtKind.SabotageCreated), iHop = FirstSignalIndex(ctx, EvtKind.Trigger, KwHandHop);
            R.Ok(code == RuleCodes.OK && eb == 20 && ea == 15 && ctx.RandomNumbersIndex - ri0 == 1 && G45Exec == 1 && G45Ca100Runs == 1 && G45HandBuffRuns == 1 && G45Created == 0 && G45Hits == 0,
                "D7.GSC45.overflow.enemyHandFull10.countersUnchanged.exec1.ca100run1.ca50run1.created0.hits0.rngDelta1", "code=" + code + " energy=" + eb + "->" + ea + " rngΔ=" + (ctx.RandomNumbersIndex - ri0) + " " + G45Text());
            R.Ok(dropped != null && dropped.Card.Name == "Improvised Barricade" && dropped.Card.SpellType == 230 && foe.Hand.Count == limit && foe.Discard.Count == 1 && ctx.Tally.SabotageOf(0) == tally0 + 1 && sabSig == 1 && ctx.CostMods.Count == modsBefore && foe.HandEffectRecords.Count - recsBefore == 1,
                "D7.GSC45.overflow.tokenToEnemyDiscard.notInHand.handUntouched.tally+1.sabotageSignal1.stillRegisteredRecord.noCostModOnDroppedToken", "dropped=" + (dropped != null && dropped.Card != null ? dropped.Card.Name : "none") + " hand=" + foe.Hand.Count + "/" + limit + " disc=" + foe.Discard.Count + " tallyΔ=" + (ctx.Tally.SabotageOf(0) - tally0) + " sabSig=" + sabSig + " hits=" + G45Hits);
            R.Ok(handSig == 1 && LogCount(ctx, ev, LogHandHop) == 1 && boardSig == 1 && LogCount(ctx, ev, LogBoardHop) == 1 && iSab >= 0 && iHop > iSab,
                "D7.GSC45.overflow.stillBroadcastsCardCreatedBothHopsForOverflowInstance.handSig1.log1.boardSig1.log1.sabotageSignalBeforeHandHop(iSab<iHop)", "handSig=" + handSig + " handLog=" + LogCount(ctx, ev, LogHandHop) + " boardSig=" + boardSig + " boardLog=" + LogCount(ctx, ev, LogBoardHop) + " iSab=" + iSab + " iHop=" + iHop);
            R.Ok(LogCount(ctx, ev, "「Improvised Barricade」被造出来 ⇒ 1 个手牌监听器入队") == 1 && LogCount(ctx, ev, "「Improvised Barricade」被造出来 ⇒ 1 个在场监听器入队") == 1,
                "D7.GSC45.overflow.bothHopsLogOverflowInstanceNamedImprovisedBarricade");
            ResetAll();
        }
    }

    static void SectionLineABaseline(OwnerAssertReporter R)
    {
        // (D8) 基准 s510 LineA.CreateFixed（真卡 GSC76 · 单模板 Improvised Barricade(230) fm=2 · isForEnemy=1）：与 GSC45 同一套观测器。
        //      未溢出：2 张进敌方手；两跳 2/2；LineA 计数 broadcasts2 sabotage2；破坏信号先于 CardCreated。
        ResetAll();
        {
            var card = Get(GSC76); var ctx = Ready(550331); AttachCanaries(ctx, 0, 0);
            int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); int ev = ctx.Events.Count; int tally0 = ctx.Tally.SabotageOf(0); string why = null;
            int fired = RuleCore.StructuredAtomRowComposerCreateFixedExecuteTruthRowForTest(ctx, 0, card, 0, 0, out why);
            var foe = ctx.Players[1];
            int sabSig = CountSignals(ctx, EvtKind.SabotageCreated), handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int iSab = FirstSignalIndex(ctx, EvtKind.SabotageCreated), iHop = FirstSignalIndex(ctx, EvtKind.Trigger, KwHandHop);
            R.Ok(fired == 2 && why == null && foe.Hand.Count == 2 && foe.Discard.Count == 0 && ctx.RandomNumbersIndex == ri0 && ctx.Tally.SabotageOf(0) == tally0 + 2 && sabSig == 2 && LnRows == 1 && LnRounds == 2 && LnLanded == 2 && LnOverflow == 0 && LnBroadcasts == 2 && LnSabotage == 2,
                "D8.LineA.GSC76.normal.fired2.enemyHand2.broadcasts2.sabotage2.zeroRng", "fired=" + fired + " why=" + why + " " + LnText() + " foeH=" + foe.Hand.Count);
            R.Ok(handSig == 1 && LogCount(ctx, ev, LogHandHop) == 1 && boardSig == 2 && LogCount(ctx, ev, LogBoardHop) == 2 && iSab >= 0 && iHop > iSab,
                "D8.LineA.GSC76.normal.baselineBothHops(boardHopSync2/2;handHopQueued1.pendingDedupeNoPump).sabotageSignalBeforeHandHop", "handSig=" + handSig + " handLog=" + LogCount(ctx, ev, LogHandHop) + " boardSig=" + boardSig + " boardLog=" + LogCount(ctx, ev, LogBoardHop) + " iSab=" + iSab + " iHop=" + iHop);
            ResetAll();
        }
        //      满手溢出：敌方手满10 ⇒ 2 张新实例进敌方弃牌堆；计数 broadcasts2 sabotage2 overflow2 created0；两跳仍 2/2（基准口径）。
        ResetAll();
        {
            var card = Get(GSC76); var ctx = Ready(550332); AttachCanaries(ctx, 0, 0);
            var ps = ctx.Players[0]; var foe = ctx.Players[1]; int limit = ctx.Vars.handLimit;
            for (int i = 0; i < limit; i++) foe.Hand.Add(ctx.NewInstance(Pad(1, i)));
            int ri0 = ctx.RandomNumbersIndex; ctx.ClearSignals(); int ev = ctx.Events.Count; int tally0 = ctx.Tally.SabotageOf(0); string why = null;
            int fired = RuleCore.StructuredAtomRowComposerCreateFixedExecuteTruthRowForTest(ctx, 0, card, 0, 0, out why);
            int sabSig = CountSignals(ctx, EvtKind.SabotageCreated), handSig = CountTriggerKeyword(ctx, KwHandHop), boardSig = CountTriggerKeyword(ctx, KwBloodThirst);
            int iSab = FirstSignalIndex(ctx, EvtKind.SabotageCreated), iHop = FirstSignalIndex(ctx, EvtKind.Trigger, KwHandHop);
            R.Ok(fired == 0 && why == null && foe.Hand.Count == limit && foe.Discard.Count == 2 && ctx.RandomNumbersIndex == ri0 && ctx.Tally.SabotageOf(0) == tally0 + 2 && sabSig == 2 && LnRows == 1 && LnRounds == 2 && LnLanded == 0 && LnOverflow == 2 && LnBroadcasts == 2 && LnSabotage == 2,
                "D8.LineA.GSC76.overflow.handFull10.fired0.overflow2.broadcasts2.sabotage2.zeroRng.baseline", "fired=" + fired + " why=" + why + " " + LnText() + " foeH=" + foe.Hand.Count + " foeD=" + foe.Discard.Count);
            R.Ok(handSig == 1 && LogCount(ctx, ev, LogHandHop) == 1 && boardSig == 2 && LogCount(ctx, ev, LogBoardHop) == 2 && iSab >= 0 && iHop > iSab,
                "D8.LineA.GSC76.overflow.baselineOverflowStillBroadcastsBothHops(boardHopSync2/2;handHopQueued1.pendingDedupeNoPump).sabotageSignalBeforeHandHop", "handSig=" + handSig + " handLog=" + LogCount(ctx, ev, LogHandHop) + " boardSig=" + boardSig + " boardLog=" + LogCount(ctx, ev, LogBoardHop) + " iSab=" + iSab + " iHop=" + iHop);
            R.Ok(LogCount(ctx, ev, "满手溢出实例「Improvised Barricade」") == 2 && LogCount(ctx, ev, "原版 state3 仍 BroadcastCardCreated") == 2, "D8.LineA.GSC76.overflow.baselineOverflowNoteLogTwice");
            ResetAll();
        }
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
            ResetAll();
            R.Section("A_GOF48_ROUNDS", delegate { SectionGof48Rounds(R); });
            R.Section("B_REPRESENTATIVES", delegate { SectionRepresentatives(R); });
            R.Section("C_ZERO_RNG", delegate { SectionZeroRng(R); });
            R.Section("D_D2B_BROADCAST", delegate { SectionD2bBroadcast(R); });
            R.Section("D_D2A_BROADCAST", delegate { SectionD2aBroadcast(R); });
            R.Section("D_GSC45_BROADCAST", delegate { SectionGsc45Broadcast(R); });
            R.Section("D_LINEA_BASELINE", delegate { SectionLineABaseline(R); });
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetAll();
            R.Finish();
        }
    }
}
