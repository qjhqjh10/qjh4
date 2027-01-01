// B513_AtomCostReduce_Assert.cs — 会话501 · 原子引擎 v18：普通战术正文 ca50 buffHand 固定减费 lane `cost_change_reduce`
//   GOF37 Da Green Horde（可见 Goff 战术 · 印费3 · targeted=0）：ca50 buffHand bt2 changeCost −1 untilEndOfTurn=1 · HandEffect.playersAffected=0(Both)
//        · handBuff.targetCriteria ta50 friendlyUnits=1 includeMinions=1 keywordFilter=0 ⇒ 自己手牌全部部队卡（任意关键词）本回合 −1 费。
//        同行休眠残键 buff{bt1 range+2 untilPlayerTurnStart=1} / furtherMultiplier=1 / logic.targetCriteria{friendly1,minions1} 只入闸/投影，⛔不施放。
//   TL41 Overwhelming Swarm（可见 Leviathan 战术 · 印费3 · targeted=0）：同形，但 HandEffect.playersAffected=10(Self) + handBuff criteria keywordFilter=5(Infantry)
//        ⇒ 只自己手牌里的 Infantry 部队卡本回合 −1 费；休眠 buff{bt1 health+3} 只入闸/投影。
// 口径：真池 CardDatabase.Load + live truth；POS 全部走真手牌 RuleCore.PlayCard 自然打出 + 真 CostOf / 真 ctx.CostMods / 真 HandEffectRecords / 真后进手 AddCardToHandWithinLimit / 真 EndTurn/BeginTurn 到期；
//      直接 Atom 入口只用于负例/漂移（不冒充全链）。断言读可观察费用/记录/费用修正行/计数/对手不变等行为，不靠单一日志串。
// 计数：_atomKit 旧 kit 语义不变：executions 每卡每次 1 · steps 每行 1 · applied/stunned/buffed 恒 0 · declined 仅 fired==0 · drift 仅运行期投影不符。
//      v18 独立诊断 StructuredAtomCostReduceCastsForTest（进入执行体次数）· StructuredAtomCostReducePinnedForTest（各次施放当场钉上手牌数之和）；⛔ 不读写 B07/v14–v17 计数（另断言 B07 Mhb 计数恒 0 增量）。
// 仅 Editor L1 实现级自测；ownerprobe 绿只是内环快测，Unity 权威由主对话复跑。0 RNG / 0 新存储 / 不改旧断言。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B513_AtomCostReduce_Assert
{
    const string Tag = "B513ATOMCOST";
    const int SeedBase = 513000;
    const string Lane = "cost_change_reduce";
    const string AtomName = "ChangeCost";
    const string IdG = "GOF37";
    const string IdT = "TL41";
    const string ShapeTroops = "ta50_friendly_minions_eot";
    const string ShapeInfantry = "ta50_friendly_infantry_eot";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static int Casts { get { return RuleCore.StructuredAtomCostReduceCastsForTest; } }
    static int Pinned { get { return RuleCore.StructuredAtomCostReducePinnedForTest; } }
    static int Mhb { get { return RuleCore.StructuredManaHandBuffExecutionsForTest; } }
    static int Scb { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostOld { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int Timed { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int Dh { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int Talent { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static int Pilot { get { return RuleCore.StructuredPilotExecutionsForTest; } }

    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift + " casts=" + Casts + " pinned=" + Pinned; }
    static string OldCounters() { return "mhb=" + Mhb + " scb=" + Scb + " cost=" + CostOld + " timed=" + Timed + " dh=" + Dh + " talent=" + Talent + " pilot=" + Pilot; }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomCostReduceForTest();
        RuleCore.ResetStructuredManaHandBuffForTest(); RuleCore.ResetStructuredCostBuffForTest(); RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest(); RuleCore.ResetStructuredDamageHealForTest(); RuleCore.ResetStructuredTalentGrantForTest(); RuleCore.ResetStructuredPilotForTest();
    }
    static bool ZeroAll() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && Casts == 0 && Pinned == 0; }
    sealed class Kit { public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, Casts, Pinned, Mhb, Scb, CostOld, Timed, Dh, Talent, Pilot; }
    static Kit Now() { return new Kit { Exec = Exec, Applied = Applied, Stunned = Stunned, Buffed = Buffed, Steps = Steps, Declined = Declined, Drift = Drift, Casts = Casts, Pinned = Pinned, Mhb = Mhb, Scb = Scb, CostOld = CostOld, Timed = Timed, Dh = Dh, Talent = Talent, Pilot = Pilot }; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a)
    {
        return "exec" + Signed(a.Exec - b.Exec) + " steps" + Signed(a.Steps - b.Steps) + " buffed" + Signed(a.Buffed - b.Buffed) + " applied" + Signed(a.Applied - b.Applied) + " stunned" + Signed(a.Stunned - b.Stunned) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " casts" + Signed(a.Casts - b.Casts) + " pinned" + Signed(a.Pinned - b.Pinned)
            + " old[mhb" + Signed(a.Mhb - b.Mhb) + " scb" + Signed(a.Scb - b.Scb) + " cost" + Signed(a.CostOld - b.CostOld) + " timed" + Signed(a.Timed - b.Timed) + " dh" + Signed(a.Dh - b.Dh) + " talent" + Signed(a.Talent - b.Talent) + " pilot" + Signed(a.Pilot - b.Pilot) + "]";
    }
    /// <summary>本 lane 一次施放的完整增量：旧 kit 的 buffed/applied/stunned/drift 恒 0；B07 与其它老 owner 计数全部不动；v18 诊断 casts+1 pinned+=hits。</summary>
    static bool Delta(Kit b, Kit a, int ex, int st, int dec, int pinned)
    {
        return a.Exec - b.Exec == ex && a.Steps - b.Steps == st && a.Declined - b.Declined == dec && a.Casts - b.Casts == ex && a.Pinned - b.Pinned == pinned
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Buffed - b.Buffed == 0 && a.Drift - b.Drift == 0
            && a.Mhb - b.Mhb == 0 && a.Scb - b.Scb == 0 && a.CostOld - b.CostOld == 0 && a.Timed - b.Timed == 0 && a.Dh - b.Dh == 0 && a.Talent - b.Talent == 0 && a.Pilot - b.Pilot == 0;
    }
    static bool AtomOnlyDelta(Kit b, Kit a, int ex, int st, int dec, int casts, int pinned)
    {
        return a.Exec - b.Exec == ex && a.Steps - b.Steps == st && a.Declined - b.Declined == dec && a.Casts - b.Casts == casts && a.Pinned - b.Pinned == pinned
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Buffed - b.Buffed == 0 && a.Drift - b.Drift == 0 && a.Mhb - b.Mhb == 0;
    }

    // ── 夹具 ───────────────────────────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    // 合成白板只用于牌库垫牌（BeginTurn 抽牌防疲劳；不吃本 lane 任何效果：始终在 Deck，且到期后才可能进手）。
    static CardDef SynthUnit(string id, int cost, int atk = 0, int hp = 1) { var c = new CardDef(id, id, "unit", "", "common", "Test", cost, atk, hp, 0); c.AttachCardTraits(new string[0]); return c; }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B513_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B513_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 8; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(SynthUnit("B513_PAD_" + p + "_" + i, 1)));
        ctx.Active = 0; return ctx;
    }
    static int HandIndex(BattleContext ctx, int p, CardInstance inst) { var h = ctx.Players[p].Hand; for (int i = 0; i < h.Count; i++) if (ReferenceEquals(h[i], inst)) return i; return -1; }
    static bool HasInHand(BattleContext ctx, int p, CardInstance inst) { return HandIndex(ctx, p, inst) >= 0; }
    static int FreeSlot(BattleContext ctx, int p) { for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; if (ctx.Players[p].Board[s] == null) return s; } return -1; }
    static int SlotOfInstance(BattleContext ctx, int p, CardInstance inst) { var b = ctx.Players[p].Board; for (int s = 0; s < BoardSpec.Size; s++) if (b[s] != null && ReferenceEquals(b[s].Instance, inst)) return s; return -1; }
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    static int C(BattleContext ctx, int owner, CardInstance inst) { return RuleCore.CostOf(ctx, owner, inst); }
    static int C(BattleContext ctx, int owner, CardDef card) { return RuleCore.CostOf(ctx, owner, card); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " tmp=" + (u.TempBuffs != null ? u.TempBuffs.Count : -1) + " tr=" + (u.TraitEffects != null ? u.TraitEffects.Count : -1);
    }
    static string CList(BattleContext ctx, int owner, params CardInstance[] xs)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < xs.Length; i++) { if (i > 0) sb.Append("; "); sb.Append(xs[i].Card.Id).Append('#').Append(xs[i].Id).Append(" cost=").Append(C(ctx, owner, xs[i])).Append(" ent=").Append(EntriesOf(xs[i])).Append(" mods=").Append(CountTaggedModsFor(ctx, xs[i])); }
        return sb.ToString();
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 6) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 260) s = s.Substring(0, 260); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool Empty(RuleCore.AtomCostReduceSnapshot[] a) { return a == null || a.Length == 0; }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // ── 手牌效果账 / 带 Tag 费用修正读数（既有 B07 账本协议：Source 前缀 B07MH| / Tag 前缀 B07手牌增益#）──
    static bool IsOursRec(CardInstance.HandEffect e) { return e != null && e.Source != null && e.Source.StartsWith(RuleCore.StructuredManaHandBuffSourcePrefix, StringComparison.Ordinal); }
    static bool IsOurTag(string tag) { return tag != null && tag.StartsWith(RuleCore.StructuredManaHandBuffTagPrefix, StringComparison.Ordinal); }
    static int CountTaggedMods(BattleContext ctx) { int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && IsOurTag(m.Tag)) n++; } return n; }
    static int CountTaggedModsFor(BattleContext ctx, CardInstance inst) { int n = 0; for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && IsOurTag(m.Tag) && m.HandInstanceId == inst.Id) n++; } return n; }
    static int CountOursRecords(BattleContext ctx, int owner) { int n = 0; var r = ctx.Players[owner].HandEffectRecords; for (int i = 0; i < r.Count; i++) if (IsOursRec(r[i])) n++; return n; }
    static int EntriesOf(CardInstance inst) { if (inst == null) return 0; int n = 0; for (int i = 0; i < inst.HandEffects.Count; i++) if (IsOursRec(inst.HandEffects[i])) n++; return n; }
    static CardInstance.HandEffect FirstRec(BattleContext ctx, int owner) { var r = ctx.Players[owner].HandEffectRecords; for (int i = 0; i < r.Count; i++) if (IsOursRec(r[i])) return r[i]; return null; }
    static List<CostMod> TaggedModsFor(BattleContext ctx, CardInstance inst) { var l = new List<CostMod>(); for (int i = 0; i < ctx.CostMods.Count; i++) { var m = ctx.CostMods[i]; if (m != null && IsOurTag(m.Tag) && m.HandInstanceId == inst.Id) l.Add(m); } return l; }
    static bool ModOk(CostMod m, int owner, CardInstance inst, int delta, int expireTurn) { return m != null && m.Player == owner && m.HandOf == owner && m.Key == "*" && m.HandInstanceId == inst.Id && m.Delta == delta && m.ExpireTurn == expireTurn && !m.Once && m.SetTo < 0; }

    // ==================================================================================================
    //  DATA：全池精确认领面、快照逐字段、旧 lane/旧 owner 不被抢、绑定表仍 6、邻形未收
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy") == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest("stimulation") == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("cruelty") == 720,
            "data.bindings.v18KeywordlessOldSixUnchanged", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredManaHandBuffCountForTest == 15 && Array.IndexOf(RuleCore.StructuredManaHandBuffIdsForTest(), IdG) < 0 && Array.IndexOf(RuleCore.StructuredManaHandBuffIdsForTest(), IdT) < 0, "data.b07WhitelistStill15NeitherNewCard", "count=" + RuleCore.StructuredManaHandBuffCountForTest);

        foreach (var id in new[] { IdG, IdT })
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c);
            var snap = RuleCore.StructuredAtomCostReduceSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data." + id + ".ownedByV18OnlySnapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " " + Counters());
            R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)), "data." + id + ".genericV1toV5SnapshotFrozenEmpty", "generic=" + (RuleCore.StructuredAtomSnapshotForTest(c) == null ? -1 : RuleCore.StructuredAtomSnapshotForTest(c).Length));
            R.Ok(Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, "ecstasy")) && Empty(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, "stimulation")),
                "data." + id + ".oldV6toV16LaneSnapshotsEmpty", "v6/v7/v8/v12/v13/v14/v15/v16 empty");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "cruelty")
                && !RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) && !RuleCore.StructuredAtomOwnsHealFixedForTest(c) && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy")
                && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) && !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
                && !RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) && !RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) && !RuleCore.StructuredManaHandBuffOwnsTacticForTest(c) && !RuleCore.StructuredManaHandBuffOwnsTacticBodyForTest(c, null),
                "data." + id + ".oldAtomV1toV17AndB07PredicatesAllReject", "old lanes/B07 must not claim v18 card " + Counters());
            R.Ok(RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".keywordForCardNull", "kw=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
        }
        var sg = RuleCore.StructuredAtomCostReduceSnapshotForTest(Get(pool, IdG)); var st = RuleCore.StructuredAtomCostReduceSnapshotForTest(Get(pool, IdT));
        if (sg == null || sg.Length != 1 || st == null || st.Length != 1) { R.Ok(false, "data.snapshots.length", "G=" + (sg == null ? -1 : sg.Length) + " T=" + (st == null ? -1 : st.Length)); return; }
        var g = sg[0]; var t = st[0];
        R.Ok(g.CardId == IdG && g.Name == "Da Green Horde" && g.Atom == AtomName && g.Lane == Lane && g.Shape == ShapeTroops && g.TriggerNumber == 0 && g.CardType == 20 && g.CostChange == -1 && g.UntilEndOfTurn == 1 && g.HandPlayersAffected == 0 && g.HandTargetsAffected == 50 && g.HandFriendlyUnits == 1 && g.HandIncludeMinions == 1 && g.HandKeywordFilter == 0,
            "data.GOF37.snapshot.activeShape", "id=" + g.CardId + " name=" + g.Name + " atom=" + g.Atom + " lane=" + g.Lane + " shape=" + g.Shape + " cost=" + g.CostChange + " eot=" + g.UntilEndOfTurn + " hbPa=" + g.HandPlayersAffected + " ta=" + g.HandTargetsAffected + " kw=" + g.HandKeywordFilter);
        R.Ok(g.DormantFurtherMultiplier == 1 && g.DormantLogicCriteriaKind == 1 && g.DormantBuffType == 1 && g.DormantBuffRangeChange == 2 && g.DormantBuffHealthChange == 0 && g.DormantBuffUntilPlayerTurnStart == 1 && g.DormantBuffUntilEndOfTurn == 0,
            "data.GOF37.snapshot.dormantResidualsRecordedNotActive", "fm=" + g.DormantFurtherMultiplier + " lcKind=" + g.DormantLogicCriteriaKind + " bt=" + g.DormantBuffType + " range=" + g.DormantBuffRangeChange + " health=" + g.DormantBuffHealthChange + " pts=" + g.DormantBuffUntilPlayerTurnStart + " eot=" + g.DormantBuffUntilEndOfTurn);
        R.Ok(t.CardId == IdT && t.Name == "Overwhelming Swarm" && t.Atom == AtomName && t.Lane == Lane && t.Shape == ShapeInfantry && t.TriggerNumber == 0 && t.CardType == 20 && t.CostChange == -1 && t.UntilEndOfTurn == 1 && t.HandPlayersAffected == 10 && t.HandTargetsAffected == 50 && t.HandFriendlyUnits == 1 && t.HandIncludeMinions == 1 && t.HandKeywordFilter == 5,
            "data.TL41.snapshot.activeShape", "id=" + t.CardId + " name=" + t.Name + " atom=" + t.Atom + " lane=" + t.Lane + " shape=" + t.Shape + " cost=" + t.CostChange + " eot=" + t.UntilEndOfTurn + " hbPa=" + t.HandPlayersAffected + " ta=" + t.HandTargetsAffected + " kw=" + t.HandKeywordFilter);
        R.Ok(t.DormantFurtherMultiplier == 0 && t.DormantLogicCriteriaKind == 0 && t.DormantBuffType == 1 && t.DormantBuffRangeChange == 0 && t.DormantBuffHealthChange == 3 && t.DormantBuffUntilPlayerTurnStart == 0 && t.DormantBuffUntilEndOfTurn == 0,
            "data.TL41.snapshot.dormantResidualsRecordedNotActive", "fm=" + t.DormantFurtherMultiplier + " lcKind=" + t.DormantLogicCriteriaKind + " bt=" + t.DormantBuffType + " range=" + t.DormantBuffRangeChange + " health=" + t.DormantBuffHealthChange + " pts=" + t.DormantBuffUntilPlayerTurnStart + " eot=" + t.DormantBuffUntilEndOfTurn);
        // 全池精确认领集合：不认卡号通配，但事实表只登记两张已核卡
        int laneCount = 0; var laneIds = new List<string>();
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && RuleCore.StructuredAtomOwnsCostReduceTacticForTest(pool[i])) { laneCount++; laneIds.Add(pool[i].Id); }
        laneIds.Sort(StringComparer.Ordinal);
        R.Ok(laneCount == 2 && string.Join(",", laneIds.ToArray()) == IdG + "," + IdT, "data.pool.exactClaimSet.onlyGOF37AndTL41", "n=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()));
        R.Ok(!RuleCore.StructuredAtomOwnsCostReduceTacticForTest(null) && Empty(RuleCore.StructuredAtomCostReduceSnapshotForTest(null)), "data.nullCard.rejected", "ok");
        // 旧 owner 仍在原位（抽查）：B07 五行仍由 B07 拥有（不属于 v18）；v15 隐藏 Quail / v16 EC21 / v17 单位仍归旧 lane
        foreach (var b07 in new[] { "AM40", "GSC54", "SAU60", "TL54", "UM53" })
        {
            var c = Get(pool, b07);
            R.Ok(c != null && RuleCore.StructuredManaHandBuffOwnsTacticForTest(c) && !RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) && Empty(RuleCore.StructuredAtomCostReduceSnapshotForTest(c)), "data.old.B07." + b07 + ".stillOwnedByB07.notV18", "b07=" + (c != null && RuleCore.StructuredManaHandBuffOwnsTacticForTest(c)) + " v18=" + RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c));
        }
        var sau47 = Get(pool, "SAU47"); var ec21 = Get(pool, "EC21"); var sau28 = Get(pool, "SAU28"); var am14 = Get(pool, "AM14"); var ash62 = Get(pool, "ASH62");
        R.Ok(sau47 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(sau47) && !RuleCore.StructuredAtomOwnsCostReduceTacticForTest(sau47), "data.old.SAU47.v13StillOwns.notV18", "ok");
        R.Ok(ec21 != null && RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(ec21, "ecstasy") && !RuleCore.StructuredAtomOwnsCostReduceTacticForTest(ec21), "data.old.EC21.v16StillOwns.notV18", "ok");
        R.Ok(sau28 != null && RuleCore.StructuredAtomOwnsSummonFixedForTest(sau28, "artifice") && !RuleCore.StructuredAtomOwnsCostReduceTacticForTest(sau28), "data.old.SAU28.v17StillOwns.notV18", "ok");
        R.Ok(am14 != null && RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(am14) && !RuleCore.StructuredAtomOwnsCostReduceTacticForTest(am14), "data.old.AM14.v12StillOwns.notV18", "ok");
        R.Ok(ash62 != null && !RuleCore.StructuredAtomOwnsCostReduceTacticForTest(ash62) && Empty(RuleCore.StructuredAtomCostReduceSnapshotForTest(ash62)), "data.unitASH62.notV18", "ok");
        // 邻形 / 其它 costChange 行（clean row-only / gated / dirty / subsystem / B07 limitedUses 等）：不是本 lane
        string[] neighbors = { "AM40", "GSC54", "SAU60", "TL54", "UM53", "ASH36", "DA56", "TL47", "TL16", "GSC29", "GSC75", "SAU58", "cbc9d98e39cc7fb4fa6f94c7e69bda18", "AM31", "DA28", "GOF21", "GOF24", "SW2", "TL29", "TL70", "UM20", "GSC45", "BL27", "SW18", "GSC37", "SW58", "BL52", "GOF2", "ASH45", "ASH81", "AM12" };
        int stolen = 0; var stolenIds = new List<string>();
        for (int i = 0; i < neighbors.Length; i++) { var c = Get(pool, neighbors[i]); if (c != null && (RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) || !Empty(RuleCore.StructuredAtomCostReduceSnapshotForTest(c)))) { stolen++; stolenIds.Add(neighbors[i]); } }
        R.Ok(stolen == 0, "data.neighborsAndOtherCostRows.notClaimedByV18", "stolen=" + string.Join(",", stolenIds.ToArray()));
        R.Ok(ZeroAll(), "data.scan.noCountersNoDrift", Counters());
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard（GOF37 全部队 · TL41 只 Infantry · 后进手 · 实付折后价 · 不限次 · 连打叠加 · 回合末到期）
    // ==================================================================================================
    static void PosGof37Natural(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var card = Get(pool, IdG);
        var inf = ctx.NewInstance(Get(pool, "ASH62")); var inf1 = ctx.NewInstance(Get(pool, "AM4")); var veh = ctx.NewInstance(Get(pool, "ASH81")); var veh2 = ctx.NewInstance(Get(pool, "DA10")); var beast = ctx.NewInstance(Get(pool, "SW5")); var heavy = ctx.NewInstance(Get(pool, "TL14")); var monst = ctx.NewInstance(Get(pool, "TAU11"));
        var tac = ctx.NewInstance(Get(pool, "ASH45")); var def = ctx.NewInstance(Get(pool, "ASH55")); var hero = ctx.NewInstance(Get(pool, "ASH1"));
        var foeInf = ctx.NewInstance(Get(pool, "AM12")); var foeVeh = ctx.NewInstance(Get(pool, "ASH81"));
        var inst = ctx.NewInstance(card);
        var hand = new[] { inf, inf1, veh, veh2, beast, heavy, monst, tac, def, hero };
        foreach (var x in hand) p0.Hand.Add(x);
        p0.Hand.Add(inst);
        p1.Hand.Add(foeInf); p1.Hand.Add(foeVeh);
        if (card == null || inst == null || inf.Card == null || inf1.Card == null || veh.Card == null || veh2.Card == null || beast.Card == null || heavy.Card == null || monst.Card == null || tac.Card == null || def.Card == null || hero.Card == null || foeInf.Card == null || foeVeh.Card == null)
        { R.Ok(false, "pos.GOF37.setup", "missing pool card"); return; }
        var allyBoard = PlaceReady(ctx, 0, BoardSlots.SlotOf(BoardSlots.Right, 1), Get(pool, "AM12")); var enemyBoard = PlaceReady(ctx, 1, BoardSlots.SlotOf(BoardSlots.Right, 1), Get(pool, "SW5"));
        string ally0 = Stats(allyBoard), enemy0 = Stats(enemyBoard);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, energy0 = p0.Energy; Kit k0 = Now();
        string beforeText = CList(ctx, 0, inf, inf1, veh, veh2, beast, heavy, monst, tac, def, hero);
        bool pre = C(ctx, 0, inf) == 4 && C(ctx, 0, inf1) == 1 && C(ctx, 0, veh) == 4 && C(ctx, 0, veh2) == 3 && C(ctx, 0, beast) == 1 && C(ctx, 0, heavy) == 4 && C(ctx, 0, monst) == 3 && C(ctx, 0, tac) == 3 && C(ctx, 0, def) == 1 && C(ctx, 0, hero) == 2 && C(ctx, 1, foeInf) == 3 && C(ctx, 1, foeVeh) == 4 && C(ctx, 0, Get(pool, "ASH62")) == 4;
        R.Ok(pre && allyBoard != null && enemyBoard != null, "pos.GOF37.baseline.printedCostsByRealPool", beforeText);
        int idx = HandIndex(ctx, 0, inst);
        int code = idx < 0 ? -99 : RuleCore.PlayCard(ctx, 0, idx, -1, null); RuleCore.PumpActionQueues(ctx);
        Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 3 && p0.MaxEnergy == 20 && ctx.Vars.ManaBonus(0) == 0 && !HasInHand(ctx, 0, inst) && p0.Discard.Count == 1 && ReferenceEquals(p0.Discard[0], inst) && p0.Hand.Count == 10 && p1.Hand.Count == 2,
            "pos.GOF37.naturalPlayCard.pays3.discard1.notInHand", "code=" + code + " energy=" + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        R.Ok(C(ctx, 0, inf) == 3 && C(ctx, 0, inf1) == 0 && C(ctx, 0, veh) == 3 && C(ctx, 0, veh2) == 2 && C(ctx, 0, beast) == 0 && C(ctx, 0, heavy) == 3 && C(ctx, 0, monst) == 2,
            "pos.GOF37.allOwnTroopsMinus1.infantryVehicleBeastHeavyMonster.clampAtZero", CList(ctx, 0, inf, inf1, veh, veh2, beast, heavy, monst));
        R.Ok(C(ctx, 0, tac) == 3 && C(ctx, 0, def) == 1 && C(ctx, 0, hero) == 2 && C(ctx, 1, foeInf) == 3 && C(ctx, 1, foeVeh) == 4, "pos.GOF37.tacticsDefencesHeroesAndEnemyHandUntouched", CList(ctx, 0, tac, def, hero) + " || enemy: " + CList(ctx, 1, foeInf, foeVeh));
        R.Ok(C(ctx, 0, Get(pool, "ASH62")) == 4 && C(ctx, 0, Get(pool, "ASH81")) == 4 && C(ctx, 1, Get(pool, "AM12")) == 3, "pos.GOF37.CostOfCardDefOverloadStaysPrinted", "defs ASH62=" + C(ctx, 0, Get(pool, "ASH62")) + " ASH81=" + C(ctx, 0, Get(pool, "ASH81")) + " enemy AM12=" + C(ctx, 1, Get(pool, "AM12")));
        // 记录 + 带 Tag 费用修正：只钉在合格的手牌实例上；无任何其它费用修正（旧 lowercost 路没有跑）
        var rec = FirstRec(ctx, 0);
        R.Ok(CountOursRecords(ctx, 0) == 1 && CountOursRecords(ctx, 1) == 0 && rec != null && rec.RecordId > 0 && rec.Op == null && rec.Spec != null && rec.Spec.IsHandBuff && rec.Spec.BuffType == 2 && rec.Spec.CostChange == -1 && rec.Spec.UntilEndOfTurn == 1 && rec.Spec.PlayersAffected == 0 && rec.Uses == null && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + IdG && !rec.Extrinsic && !rec.Permanent,
            "pos.GOF37.record.handEffectRecordsOwnOnly.oneUnlimitedEotRecordSpecFromRuntime", rec == null ? "null" : ("rid=" + rec.RecordId + " src=" + rec.Source + " expireTurn=" + rec.ExpireTurn + " specBt=" + rec.Spec.BuffType + " cost=" + rec.Spec.CostChange + " eot=" + rec.Spec.UntilEndOfTurn + " pa=" + rec.Spec.PlayersAffected + " uses=" + (rec.Uses == null ? "null" : "box")));
        // 7 张部队命中；3 张非部队不中
        var hitsArr = new[] { inf, inf1, veh, veh2, beast, heavy, monst }; var missArr = new[] { tac, def, hero };
        bool entOk = true; for (int i = 0; i < hitsArr.Length; i++) { var x = hitsArr[i]; if (!x.HandEffects.Contains(rec) || EntriesOf(x) != 1 || CountTaggedModsFor(ctx, x) != 1) entOk = false; }
        bool missOk = true; for (int i = 0; i < missArr.Length; i++) { if (EntriesOf(missArr[i]) != 0 || CountTaggedModsFor(ctx, missArr[i]) != 0) missOk = false; }
        R.Ok(entOk && missOk, "pos.GOF37.entriesAndTaggedMods.only7UnitHandCards", CList(ctx, 0, hitsArr) + " || misses: " + CList(ctx, 0, missArr));
        var mg = TaggedModsFor(ctx, inf);
        R.Ok(CountTaggedMods(ctx) == 7 && ctx.CostMods.Count == 7 && mg.Count == 1 && ModOk(mg[0], 0, inf, -1, ctx.Turn) && mg[0].Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId, "pos.GOF37.taggedCostModShape.deltaMinus1.pinnedToInstance.expireThisTurn.onlyLedgerRowsTotal7EqualsTagged", "totalMods=" + ctx.CostMods.Count + " tagged=" + CountTaggedMods(ctx) + " tag=" + (mg.Count > 0 ? mg[0].Tag : "null") + " rid=" + rec.RecordId);
        bool allModOk = true; for (int i = 0; i < hitsArr.Length; i++) { var ms = TaggedModsFor(ctx, hitsArr[i]); if (ms.Count != 1 || !ModOk(ms[0], 0, hitsArr[i], -1, ctx.Turn) || ms[0].Tag != mg[0].Tag) allModOk = false; }
        R.Ok(allModOk, "pos.GOF37.everyHitSameRecordSameDeltaSameExpire", "all7SameTag=" + allModOk);
        R.Ok(CountLog(ctx, ev0, "里的 手牌与牌库") == 0 && CountLog(ctx, ev0, "登记 11 张") == 0 && C(ctx, 0, p0.Deck[0]) == 1 && EntriesOf(p0.Deck[0]) == 0 && CountTaggedModsFor(ctx, p0.Deck[0]) == 0, "pos.GOF37.legacyNameLowercostNotRun.deckCardsUntouched", "legacyLogs=" + (CountLog(ctx, ev0, "里的 手牌与牌库") + CountLog(ctx, ev0, "登记 11 张")) + " deck0cost=" + C(ctx, 0, p0.Deck[0]));
        R.Ok(Stats(allyBoard) == ally0 && Stats(enemyBoard) == enemy0 && allyBoard.RangedAttack == 3 && allyBoard.TempBuffs.Count == 0 && allyBoard.TraitEffects.Count == 0, "pos.GOF37.dormantRangePlus2PtsBuffNotApplied.boardUnitsUntouched", "ally=" + Stats(allyBoard) + " (was " + ally0 + ") || enemy=" + Stats(enemyBoard));
        R.Ok(Delta(k0, k1, 1, 1, 0, 7) && k1.Declined == 0 && k1.Drift == 0 && k1.Mhb == 0, "pos.GOF37.counters.exec1_steps1_declined0_drift0_casts1_pinned7.oldKitAndB07Zero", KitDelta(k0, k1));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.GOF37.zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[ChangeCost]·GOF37·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[ChangeCost]·GOF37·tactic：v18 手牌减费结算完成 1 步（pinned=7");
        R.Ok(i0 >= 0 && i1 > i0 && i0 < i1 && CountLog(ctx, ev0, "原子引擎[") > 0, "pos.GOF37.atomDiagnosticLogs.stepThenSummaryPresent", "i0=" + i0 + " i1=" + i1 + " " + Tail(ctx, ev0, 3));
        ResetMine();
    }

    static void PosTl41Natural(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var card = Get(pool, IdT);
        var inf1 = ctx.NewInstance(Get(pool, "ASH62")); var inf2 = ctx.NewInstance(Get(pool, "AM4")); var inf3 = ctx.NewInstance(Get(pool, "AM12"));
        var veh = ctx.NewInstance(Get(pool, "ASH81")); var beast = ctx.NewInstance(Get(pool, "SW5")); var heavy = ctx.NewInstance(Get(pool, "TL14"));
        var tac = ctx.NewInstance(Get(pool, "ASH45")); var def = ctx.NewInstance(Get(pool, "ASH55")); var hero = ctx.NewInstance(Get(pool, "ASH1"));
        var foeInf = ctx.NewInstance(Get(pool, "AM12")); var foeVeh = ctx.NewInstance(Get(pool, "ASH81"));
        var inst = ctx.NewInstance(card);
        var hand = new[] { inf1, inf2, inf3, veh, beast, heavy, tac, def, hero };
        foreach (var x in hand) p0.Hand.Add(x);
        p0.Hand.Add(inst);
        p1.Hand.Add(foeInf); p1.Hand.Add(foeVeh);
        if (card == null || inst == null || inf1.Card == null || inf2.Card == null || inf3.Card == null || veh.Card == null || beast.Card == null || heavy.Card == null || tac.Card == null || def.Card == null || hero.Card == null || foeInf.Card == null || foeVeh.Card == null)
        { R.Ok(false, "pos.TL41.setup", "missing pool card"); return; }
        var allyBoard = PlaceReady(ctx, 0, BoardSlots.SlotOf(BoardSlots.Right, 1), Get(pool, "AM12")); var enemyBoard = PlaceReady(ctx, 1, BoardSlots.SlotOf(BoardSlots.Right, 1), Get(pool, "SW5"));
        string ally0 = Stats(allyBoard), enemy0 = Stats(enemyBoard);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, energy0 = p0.Energy; Kit k0 = Now();
        bool pre = C(ctx, 0, inf1) == 4 && C(ctx, 0, inf2) == 1 && C(ctx, 0, inf3) == 3 && C(ctx, 0, veh) == 4 && C(ctx, 0, beast) == 1 && C(ctx, 0, heavy) == 4 && C(ctx, 0, tac) == 3 && C(ctx, 0, def) == 1 && C(ctx, 0, hero) == 2 && C(ctx, 1, foeInf) == 3 && C(ctx, 1, foeVeh) == 4;
        R.Ok(pre && allyBoard != null && enemyBoard != null, "pos.TL41.baseline.printedCostsByRealPool", CList(ctx, 0, inf1, inf2, inf3, veh, beast, heavy, tac, def, hero));
        int idx = HandIndex(ctx, 0, inst);
        int code = idx < 0 ? -99 : RuleCore.PlayCard(ctx, 0, idx, -1, null); RuleCore.PumpActionQueues(ctx);
        Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 3 && p0.MaxEnergy == 20 && ctx.Vars.ManaBonus(0) == 0 && !HasInHand(ctx, 0, inst) && p0.Discard.Count == 1 && ReferenceEquals(p0.Discard[0], inst) && p0.Hand.Count == 9 && p1.Hand.Count == 2,
            "pos.TL41.naturalPlayCard.pays3.discard1.notInHand", "code=" + code + " energy=" + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        R.Ok(C(ctx, 0, inf1) == 3 && C(ctx, 0, inf2) == 0 && C(ctx, 0, inf3) == 2, "pos.TL41.ownInfantryOnlyMinus1.threeInfantry.clampAtZero", CList(ctx, 0, inf1, inf2, inf3));
        R.Ok(C(ctx, 0, veh) == 4 && C(ctx, 0, beast) == 1 && C(ctx, 0, heavy) == 4, "pos.TL41.nonInfantryUnitsVehicleBeastHeavyUntouched", CList(ctx, 0, veh, beast, heavy));
        R.Ok(C(ctx, 0, tac) == 3 && C(ctx, 0, def) == 1 && C(ctx, 0, hero) == 2 && C(ctx, 1, foeInf) == 3 && C(ctx, 1, foeVeh) == 4, "pos.TL41.tacticsDefencesHeroesEnemyInfantryUntouched", CList(ctx, 0, tac, def, hero) + " || enemy: " + CList(ctx, 1, foeInf, foeVeh));
        R.Ok(C(ctx, 0, Get(pool, "ASH62")) == 4 && C(ctx, 0, Get(pool, "ASH81")) == 4 && C(ctx, 1, Get(pool, "AM12")) == 3, "pos.TL41.CostOfCardDefOverloadStaysPrinted", "defs ASH62=" + C(ctx, 0, Get(pool, "ASH62")) + " ASH81=" + C(ctx, 0, Get(pool, "ASH81")));
        var rec = FirstRec(ctx, 0);
        R.Ok(CountOursRecords(ctx, 0) == 1 && CountOursRecords(ctx, 1) == 0 && rec != null && rec.RecordId > 0 && rec.Op == null && rec.Spec != null && rec.Spec.IsHandBuff && rec.Spec.BuffType == 2 && rec.Spec.CostChange == -1 && rec.Spec.UntilEndOfTurn == 1 && rec.Spec.PlayersAffected == 10 && rec.Uses == null && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + IdT && !rec.Extrinsic && !rec.Permanent,
            "pos.TL41.record.selfOnly.oneUnlimitedEotRecord.specPa10", rec == null ? "null" : ("rid=" + rec.RecordId + " src=" + rec.Source + " expireTurn=" + rec.ExpireTurn + " specPa=" + rec.Spec.PlayersAffected + " cost=" + rec.Spec.CostChange));
        var hitsArr = new[] { inf1, inf2, inf3 }; var missArr = new[] { veh, beast, heavy, tac, def, hero };
        bool entOk = true; for (int i = 0; i < hitsArr.Length; i++) { var x = hitsArr[i]; if (!x.HandEffects.Contains(rec) || EntriesOf(x) != 1 || CountTaggedModsFor(ctx, x) != 1) entOk = false; }
        bool missOk = true; for (int i = 0; i < missArr.Length; i++) { if (EntriesOf(missArr[i]) != 0 || CountTaggedModsFor(ctx, missArr[i]) != 0) missOk = false; }
        R.Ok(entOk && missOk, "pos.TL41.entriesAndTaggedMods.only3InfantryHandCards", CList(ctx, 0, hitsArr) + " || misses: " + CList(ctx, 0, missArr));
        var mt = TaggedModsFor(ctx, inf1);
        bool allModOk = mt.Count == 1 && ModOk(mt[0], 0, inf1, -1, ctx.Turn) && mt[0].Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId;
        for (int i = 1; i < hitsArr.Length && allModOk; i++) { var ms = TaggedModsFor(ctx, hitsArr[i]); if (ms.Count != 1 || !ModOk(ms[0], 0, hitsArr[i], -1, ctx.Turn) || ms[0].Tag != mt[0].Tag) allModOk = false; }
        R.Ok(CountTaggedMods(ctx) == 3 && ctx.CostMods.Count == 3 && allModOk, "pos.TL41.taggedCostModShape.only3Rows.deltaMinus1.expireThisTurn", "totalMods=" + ctx.CostMods.Count + " tagged=" + CountTaggedMods(ctx) + " ok=" + allModOk);
        R.Ok(CountLog(ctx, ev0, "里的 手牌与牌库") == 0 && CountLog(ctx, ev0, "登记 11 张") == 0 && C(ctx, 0, p0.Deck[1]) == 1 && EntriesOf(p0.Deck[1]) == 0, "pos.TL41.legacyNameLowercostNotRun.sameTypeKeywordNoDeckLowering", "legacyLogs=" + (CountLog(ctx, ev0, "里的 手牌与牌库") + CountLog(ctx, ev0, "登记 11 张")) + " deck1cost=" + C(ctx, 0, p0.Deck[1]));
        R.Ok(Stats(allyBoard) == ally0 && Stats(enemyBoard) == enemy0 && allyBoard.RangedAttack == 3 && allyBoard.TempBuffs.Count == 0 && allyBoard.TraitEffects.Count == 0, "pos.TL41.dormantHealthPlus3BuffNotApplied.boardUnitsUntouched", "ally=" + Stats(allyBoard) + " || enemy=" + Stats(enemyBoard));
        R.Ok(Delta(k0, k1, 1, 1, 0, 3) && k1.Declined == 0 && k1.Drift == 0 && k1.Mhb == 0, "pos.TL41.counters.exec1_steps1_declined0_drift0_casts1_pinned3.oldKitAndB07Zero", KitDelta(k0, k1));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.TL41.zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        ResetMine();
    }

    static void PosGof37DrawPayExpire(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var card = Get(pool, IdG);
        var ash = ctx.NewInstance(Get(pool, "ASH62")); var wolf = ctx.NewInstance(Get(pool, "SW5")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var tac = ctx.NewInstance(Get(pool, "ASH45"));
        var inst = ctx.NewInstance(card);
        if (card == null || ash.Card == null || wolf.Card == null || lance.Card == null || tac.Card == null) { R.Ok(false, "pos.GOF37draw.setup", "missing"); return; }
        foreach (var x in new[] { ash, wolf, lance, tac, inst }) p0.Hand.Add(x);
        int ri0 = ctx.RandomNumbersIndex, energy0 = p0.Energy; Kit k0 = Now();
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 3 && C(ctx, 0, ash) == 3 && C(ctx, 0, wolf) == 0 && C(ctx, 0, lance) == 3 && C(ctx, 0, tac) == 3 && Delta(k0, k1, 1, 1, 0, 3), "pos.GOF37draw.cast.pays3.unitsMinus1.tacticNot.counters", KitDelta(k0, k1) + " | " + CList(ctx, 0, ash, wolf, lance, tac));
        var rec = FirstRec(ctx, 0);
        // 真·后进手：本回合新进手牌的合格部队即时吃 −1；敌方新进手不吃；非部队不吃
        var freshInf = ctx.NewInstance(Get(pool, "AM12")); var freshTac = ctx.NewInstance(Get(pool, "ASH46")); var foeFresh = ctx.NewInstance(Get(pool, "AM12"));
        bool l1 = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshInf); bool l2 = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshTac); bool l3 = RuleCore.AddCardToHandWithinLimit(ctx, 1, foeFresh);
        R.Ok(l1 && C(ctx, 0, freshInf) == 2 && freshInf.HandEffects.Contains(rec) && EntriesOf(freshInf) == 1 && CountTaggedModsFor(ctx, freshInf) == 1 && ModOk(TaggedModsFor(ctx, freshInf)[0], 0, freshInf, -1, ctx.Turn) && TaggedModsFor(ctx, freshInf)[0].Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId,
            "pos.GOF37draw.newOwnInfantryGetsMinus1.sharesRecord.pinnedExpireThisTurn", "landed=" + l1 + " cost=" + C(ctx, 0, freshInf) + " ent=" + EntriesOf(freshInf) + " modsFor=" + CountTaggedModsFor(ctx, freshInf));
        R.Ok(l2 && C(ctx, 0, freshTac) == 4 && EntriesOf(freshTac) == 0 && CountTaggedModsFor(ctx, freshTac) == 0 && l3 && C(ctx, 1, foeFresh) == 3 && EntriesOf(foeFresh) == 0 && CountTaggedModsFor(ctx, foeFresh) == 0 && CountOursRecords(ctx, 1) == 0,
            "pos.GOF37draw.newOwnTacticAndNewEnemyInfantryNotDiscounted", "ownTac landed=" + l2 + " cost=" + C(ctx, 0, freshTac) + " ent=" + EntriesOf(freshTac) + " | enemy landed=" + l3 + " cost=" + C(ctx, 1, foeFresh) + " ent=" + EntriesOf(foeFresh));
        R.Ok(CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 4 && ctx.CostMods.Count == 4 && Casts == 1 && Pinned == 3 && Drift == 0, "pos.GOF37draw.laterAttachUsesExistingHook.notCountedAsNewCast.records1mods4", "records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count + " " + Counters());
        // 打出被减费的 ASH62（4→3）：实付 3；只摘这一份条目与费用行；记录仍在、其余手牌与新进手继续 −1
        int eBefore = p0.Energy; int slot = FreeSlot(ctx, 0); int idxAsh = HandIndex(ctx, 0, ash); Kit k2 = Now(); int landedAsh = -1;
        int code2 = idxAsh < 0 ? -98 : RuleCore.PlayCard(ctx, 0, idxAsh, slot, out landedAsh, null); RuleCore.PumpActionQueues(ctx);
        Kit k3 = Now();
        R.Ok(code2 == RuleCodes.OK && landedAsh >= 0 && landedAsh < BoardSpec.Size && ctx.Players[0].Board[landedAsh] != null && ReferenceEquals(ctx.Players[0].Board[landedAsh].Instance, ash) && p0.Energy == eBefore - 3 && p0.Energy == 14 && EntriesOf(ash) == 0 && CountTaggedModsFor(ctx, ash) == 0 && CountOursRecords(ctx, 0) == 1 && ReferenceEquals(FirstRec(ctx, 0), rec) && rec.Uses == null && AtomOnlyDelta(k2, k3, 0, 0, 0, 0, 0),
            "pos.GOF37draw.playDiscountedASH62.pays3.onlyThatCopyCleared.recordStaysUnlimited.zeroNewCastCounts", "code=" + code2 + " reqSlot=" + slot + " landed=" + landedAsh + " paid=" + (eBefore - p0.Energy) + " energy=" + p0.Energy + " ashEnt=" + EntriesOf(ash) + " ashMods=" + CountTaggedModsFor(ctx, ash) + " records=" + CountOursRecords(ctx, 0) + " " + KitDelta(k2, k3));
        R.Ok(C(ctx, 0, wolf) == 0 && C(ctx, 0, lance) == 3 && C(ctx, 0, freshInf) == 2 && EntriesOf(wolf) == 1 && EntriesOf(lance) == 1 && EntriesOf(freshInf) == 1 && CountTaggedMods(ctx) == 3 && ctx.CostMods.Count == 3 && EntriesOf(tac) == 0 && EntriesOf(freshTac) == 0,
            "pos.GOF37draw.afterPlay.other3StillDiscounted.mods3", CList(ctx, 0, wolf, lance, freshInf, tac, freshTac) + " totalMods=" + ctx.CostMods.Count);
        var ashPlaced = landedAsh >= 0 && landedAsh < BoardSpec.Size ? ctx.Players[0].Board[landedAsh] : null;
        R.Ok(ashPlaced != null && ashPlaced.TempBuffs.Count == 0 && ashPlaced.Card.Id == "ASH62" && ashPlaced.IsAlive, "pos.GOF37draw.playedASH62LandedNoTempBuffFromDormant", Stats(ashPlaced));
        // 回合末到期：记录表与手牌条目全摘、Tagged CostMod 当场移除、剩余手牌回印价
        int evEnd = ctx.Events.Count;
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && ctx.CostMods.Count == 0 && C(ctx, 0, wolf) == 1 && C(ctx, 0, lance) == 4 && C(ctx, 0, freshInf) == 3 && C(ctx, 0, tac) == 3 && C(ctx, 0, freshTac) == 4 && EntriesOf(wolf) == 0 && EntriesOf(lance) == 0 && EntriesOf(freshInf) == 0 && HasInHand(ctx, 0, freshInf),
            "pos.GOF37draw.endTurn.untilEndOfTurnExpiresAll:records0mods0remainingHandRevertsToPrinted", CList(ctx, 0, wolf, lance, freshInf, tac, freshTac) + " records=" + CountOursRecords(ctx, 0) + " totalMods=" + ctx.CostMods.Count + " active=" + ctx.Active);
        // 对手回合里给 P0 手牌加一张新部队：已过期，不吃；P0 下回合开始后仍不吃、无残留
        var late = ctx.NewInstance(Get(pool, "AM12")); bool lateLanded = RuleCore.AddCardToHandWithinLimit(ctx, 0, late);
        R.Ok(lateLanded && C(ctx, 0, late) == 3 && EntriesOf(late) == 0 && CountTaggedModsFor(ctx, late) == 0 && CountTaggedMods(ctx) == 0, "pos.GOF37draw.duringEnemyTurn.newHandCardNotDiscounted.expired", "landed=" + lateLanded + " cost=" + C(ctx, 0, late) + " ent=" + EntriesOf(late));
        var ashOnBoard = ctx.Players[0].Board[landedAsh];
        string ashStat = Stats(ashOnBoard);
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && CountOursRecords(ctx, 0) == 0 && C(ctx, 0, late) == 3 && EntriesOf(late) == 0, "pos.GOF37draw.enemyTurnBegins.noDiscountForLateCard.recordAlreadyExpired", "active=" + ctx.Active + " turn=" + ctx.Turn + " late=" + C(ctx, 0, late) + "/ent" + EntriesOf(late));
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && C(ctx, 0, wolf) == 1 && C(ctx, 0, freshInf) == 3 && C(ctx, 0, late) == 3 && Stats(ashOnBoard) == ashStat && ashOnBoard.TempBuffs.Count == 0, "pos.GOF37draw.nextOwnTurnStart.noDiscountPersists.noDelayedDormantBuff", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + CList(ctx, 0, wolf, freshInf, late) + " board=" + Stats(ashOnBoard) + " (was " + ashStat + ")");
        R.Ok(Casts == 1 && Pinned == 3 && Exec == 1 && Steps == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.GOF37draw.finalDiagnostics.casts1pinned3.drift0.rngSame", Counters() + " ri=" + ctx.RandomNumbersIndex + " (was " + ri0 + ")");
        ResetMine();
    }

    static void PosTl41DrawPayNonTargetExpire(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var card = Get(pool, IdT);
        var ash = ctx.NewInstance(Get(pool, "ASH62")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var tac = ctx.NewInstance(Get(pool, "ASH45")); var inst = ctx.NewInstance(card);
        if (card == null || ash.Card == null || lance.Card == null || tac.Card == null) { R.Ok(false, "pos.TL41draw.setup", "missing"); return; }
        foreach (var x in new[] { ash, lance, tac, inst }) p0.Hand.Add(x);
        int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        Kit k1 = Now();
        R.Ok(code == RuleCodes.OK && p0.Energy == 17 && C(ctx, 0, ash) == 3 && C(ctx, 0, lance) == 4 && C(ctx, 0, tac) == 3 && Delta(k0, k1, 1, 1, 0, 1) && Declined == 0, "pos.TL41draw.cast.pays3.infantryASH62Minus1.vehicleTacticFull.counters", KitDelta(k0, k1) + " | " + CList(ctx, 0, ash, lance, tac));
        var rec = FirstRec(ctx, 0);
        var freshInf = ctx.NewInstance(Get(pool, "AM12")); var freshVeh = ctx.NewInstance(Get(pool, "DA10")); var freshTac = ctx.NewInstance(Get(pool, "ASH46")); var foeFresh = ctx.NewInstance(Get(pool, "AM12")); var freshBeast = ctx.NewInstance(Get(pool, "SW5"));
        bool lI = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshInf); bool lV = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshVeh); bool lT = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshTac); bool lB = RuleCore.AddCardToHandWithinLimit(ctx, 0, freshBeast); bool lE = RuleCore.AddCardToHandWithinLimit(ctx, 1, foeFresh);
        R.Ok(lI && C(ctx, 0, freshInf) == 2 && freshInf.HandEffects.Contains(rec) && EntriesOf(freshInf) == 1 && CountTaggedModsFor(ctx, freshInf) == 1 && ModOk(TaggedModsFor(ctx, freshInf)[0], 0, freshInf, -1, ctx.Turn),
            "pos.TL41draw.newOwnInfantryGetsMinus1.sharesRecord", "landed=" + lI + " AM12 cost=" + C(ctx, 0, freshInf) + " ent=" + EntriesOf(freshInf));
        R.Ok(lV && C(ctx, 0, freshVeh) == 3 && EntriesOf(freshVeh) == 0 && CountTaggedModsFor(ctx, freshVeh) == 0 && lB && C(ctx, 0, freshBeast) == 1 && EntriesOf(freshBeast) == 0 && lT && C(ctx, 0, freshTac) == 4 && EntriesOf(freshTac) == 0 && lE && C(ctx, 1, foeFresh) == 3 && EntriesOf(foeFresh) == 0 && CountOursRecords(ctx, 1) == 0,
            "pos.TL41draw.newOwnVehicleBeastTacticAndEnemyInfantryNotDiscounted", "veh=" + lV + "/" + C(ctx, 0, freshVeh) + " beast=" + lB + "/" + C(ctx, 0, freshBeast) + " tac=" + lT + "/" + C(ctx, 0, freshTac) + " enemy=" + lE + "/" + C(ctx, 1, foeFresh) + " ent=" + EntriesOf(freshVeh) + "/" + EntriesOf(freshBeast) + "/" + EntriesOf(freshTac) + "/" + EntriesOf(foeFresh));
        R.Ok(CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 2 && ctx.CostMods.Count == 2 && Casts == 1 && Pinned == 1 && Drift == 0, "pos.TL41draw.laterAttachHook.mods2.castsStill1pinned1", "records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count + " " + Counters());
        // 打出被减费的 Infantry ASH62：实付 3（17→14）；只清该份
        int e1 = p0.Energy; int slot1 = FreeSlot(ctx, 0); Kit k2 = Now(); int landed1 = -1;
        int c2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, ash), slot1, out landed1, null); RuleCore.PumpActionQueues(ctx);
        Kit k3 = Now();
        R.Ok(c2 == RuleCodes.OK && landed1 >= 0 && landed1 < BoardSpec.Size && ctx.Players[0].Board[landed1] != null && ReferenceEquals(ctx.Players[0].Board[landed1].Instance, ash) && p0.Energy == e1 - 3 && p0.Energy == 14 && EntriesOf(ash) == 0 && CountTaggedModsFor(ctx, ash) == 0 && CountOursRecords(ctx, 0) == 1 && CountTaggedModsFor(ctx, freshInf) == 1 && EntriesOf(freshInf) == 1 && AtomOnlyDelta(k2, k3, 0, 0, 0, 0, 0), "pos.TL41draw.playDiscountedASH62.pays3.onlyThatCopyCleared.recordStays", "code=" + c2 + " reqSlot=" + slot1 + " landed=" + landed1 + " paid=" + (e1 - p0.Energy) + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count + " freshInfCost=" + C(ctx, 0, freshInf));
        // 打出非目标真卡 DA10（Vehicle，曾为后进手但没吃到减费）：付全价 3（14→11）；不消耗记录，Infantry 折扣仍在
        int e2 = p0.Energy; int slot2 = FreeSlot(ctx, 0); Kit k4 = Now(); int landed2 = -1;
        int c3 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, freshVeh), slot2, out landed2, null); RuleCore.PumpActionQueues(ctx);
        Kit k5 = Now();
        R.Ok(c3 == RuleCodes.OK && landed2 >= 0 && landed2 < BoardSpec.Size && ctx.Players[0].Board[landed2] != null && ReferenceEquals(ctx.Players[0].Board[landed2].Instance, freshVeh) && p0.Energy == e2 - 3 && p0.Energy == 11 && C(ctx, 0, freshInf) == 2 && EntriesOf(freshInf) == 1 && CountTaggedModsFor(ctx, freshInf) == 1 && CountTaggedModsFor(ctx, freshVeh) == 0 && CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 1 && AtomOnlyDelta(k4, k5, 0, 0, 0, 0, 0),
            "pos.TL41draw.playNonTargetVehiclePaysFull3.doesNotConsumeRecord.infantryStillMinus1", "code=" + c3 + " reqSlot=" + slot2 + " landed=" + landed2 + " paid=" + (e2 - p0.Energy) + " energy=" + p0.Energy + " freshInf=" + C(ctx, 0, freshInf) + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count);
        R.Ok(C(ctx, 0, lance) == 4 && C(ctx, 0, tac) == 3 && C(ctx, 0, freshBeast) == 1 && C(ctx, 0, freshTac) == 4, "pos.TL41draw.nonTargetsKeepPrintedCosts", CList(ctx, 0, lance, tac, freshBeast, freshTac));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && ctx.CostMods.Count == 0 && C(ctx, 0, freshInf) == 3 && C(ctx, 0, lance) == 4 && C(ctx, 0, tac) == 3 && C(ctx, 0, freshBeast) == 1 && C(ctx, 0, freshTac) == 4 && EntriesOf(freshInf) == 0 && C(ctx, 0, Get(pool, "ASH62")) == 4,
            "pos.TL41draw.endTurn.expiresAll:records0mods0.handRevertsToPrinted", CList(ctx, 0, freshInf, lance, tac, freshBeast, freshTac) + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count);
        var late = ctx.NewInstance(Get(pool, "AM12")); bool lateLanded = RuleCore.AddCardToHandWithinLimit(ctx, 0, late);
        R.Ok(lateLanded && C(ctx, 0, late) == 3 && EntriesOf(late) == 0 && CountTaggedMods(ctx) == 0, "pos.TL41draw.opponentTurnNewInfantry.notDiscounted", "landed=" + lateLanded + " cost=" + C(ctx, 0, late));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && C(ctx, 0, late) == 3 && EntriesOf(late) == 0 && C(ctx, 0, freshInf) == 3, "pos.TL41draw.enemyTurnBegins.noDiscountForLateCard.recordAlreadyExpired", "active=" + ctx.Active + " turn=" + ctx.Turn + " late=" + C(ctx, 0, late) + "/ent" + EntriesOf(late));
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && C(ctx, 0, freshInf) == 3 && C(ctx, 0, late) == 3 && EntriesOf(freshInf) == 0 && EntriesOf(late) == 0, "pos.TL41draw.nextOwnTurn.noPersistence", CList(ctx, 0, freshInf, late) + " active=" + ctx.Active + " turn=" + ctx.Turn);
        R.Ok(Casts == 1 && Pinned == 1 && Exec == 1 && Steps == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0 && Mhb == 0, "pos.TL41draw.finalDiagnostics.casts1pinned1.drift0.rngSame.b07zero", Counters() + " " + OldCounters() + " ri=" + ctx.RandomNumbersIndex + " (was " + ri0 + ")");
        ResetMine();
    }

    static void PosGof37StacksTwiceUnlimited(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0];
        var g1 = ctx.NewInstance(Get(pool, IdG)); var g2 = ctx.NewInstance(Get(pool, IdG));
        var ash = ctx.NewInstance(Get(pool, "ASH62")); var wolf = ctx.NewInstance(Get(pool, "SW5")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var tac = ctx.NewInstance(Get(pool, "ASH45"));
        if (g1.Card == null || g2.Card == null || ash.Card == null || wolf.Card == null || lance.Card == null || tac.Card == null) { R.Ok(false, "pos.GOF37stack.setup", "missing"); return; }
        foreach (var x in new[] { ash, wolf, lance, tac, g1, g2 }) p0.Hand.Add(x);
        int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int c1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, g1), -1, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
        var r1 = FirstRec(ctx, 0);
        R.Ok(c1 == RuleCodes.OK && p0.Energy == 17 && C(ctx, 0, ash) == 3 && C(ctx, 0, wolf) == 0 && C(ctx, 0, lance) == 3 && C(ctx, 0, tac) == 3 && C(ctx, 0, g2) == 3 && CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 3 && Delta(k0, k1, 1, 1, 0, 3),
            "pos.GOF37stack.cast1.pays3.unitsMinus1.tacticCopiesNotDiscounted", KitDelta(k0, k1) + " | " + CList(ctx, 0, ash, wolf, lance, tac, g2));
        int c2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, g2), -1, null); RuleCore.PumpActionQueues(ctx); Kit k2 = Now();
        var recs = p0.HandEffectRecords;
        R.Ok(c2 == RuleCodes.OK && p0.Energy == 14 && p0.Discard.Count == 2 && CountOursRecords(ctx, 0) == 2 && recs[0].RecordId != recs[1].RecordId && recs[0].Source == RuleCore.StructuredManaHandBuffSourcePrefix + IdG && recs[1].Source == RuleCore.StructuredManaHandBuffSourcePrefix + IdG && AtomOnlyDelta(k1, k2, 1, 1, 0, 1, 3), "pos.GOF37stack.cast2.pays3Again.twoIndependentRecords.diagCumulative.exec2steps2pinned6", KitDelta(k1, k2) + " rids=" + (recs.Count >= 2 ? recs[0].RecordId + "/" + recs[1].RecordId : "?"));
        R.Ok(C(ctx, 0, ash) == 2 && C(ctx, 0, wolf) == 0 && C(ctx, 0, lance) == 2 && C(ctx, 0, tac) == 3 && EntriesOf(ash) == 2 && EntriesOf(wolf) == 2 && EntriesOf(lance) == 2 && EntriesOf(tac) == 0 && CountTaggedModsFor(ctx, ash) == 2 && CountTaggedModsFor(ctx, lance) == 2 && CountTaggedMods(ctx) == 6 && ctx.CostMods.Count == 6,
            "pos.GOF37stack.after2Casts.twoLinearMinus1OnEachMatchingUnit.clamped.clampZero.twoEntriesTwoModsEach", CList(ctx, 0, ash, wolf, lance, tac) + " totalMods=" + ctx.CostMods.Count);
        var ashMods = TaggedModsFor(ctx, ash);
        R.Ok(ashMods.Count == 2 && ModOk(ashMods[0], 0, ash, -1, ctx.Turn) && ModOk(ashMods[1], 0, ash, -1, ctx.Turn) && ashMods[0].Tag != ashMods[1].Tag && ashMods[0].Tag == RuleCore.StructuredManaHandBuffTagPrefix + recs[0].RecordId && ashMods[1].Tag == RuleCore.StructuredManaHandBuffTagPrefix + recs[1].RecordId, "pos.GOF37stack.eachCastOwnTaggedModTwoDistinctRows", "tags=" + (ashMods.Count == 2 ? ashMods[0].Tag + "," + ashMods[1].Tag : "?"));
        // 打出被两层减费的 ASH62：付 4−2=2（14→12）；该份两项费用行清空；其余两层折扣保留
        int e1 = p0.Energy; int slot = FreeSlot(ctx, 0); Kit k3 = Now(); int landedStack = -1;
        int c3 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, ash), slot, out landedStack, null); RuleCore.PumpActionQueues(ctx); Kit k4 = Now();
        R.Ok(c3 == RuleCodes.OK && landedStack >= 0 && landedStack < BoardSpec.Size && ctx.Players[0].Board[landedStack] != null && ReferenceEquals(ctx.Players[0].Board[landedStack].Instance, ash) && p0.Energy == e1 - 2 && p0.Energy == 12 && EntriesOf(ash) == 0 && CountTaggedModsFor(ctx, ash) == 0 && CountOursRecords(ctx, 0) == 2 && EntriesOf(wolf) == 2 && EntriesOf(lance) == 2 && CountTaggedMods(ctx) == 4 && ctx.CostMods.Count == 4 && C(ctx, 0, wolf) == 0 && C(ctx, 0, lance) == 2 && Casts == 2 && Pinned == 6 && AtomOnlyDelta(k3, k4, 0, 0, 0, 0, 0),
            "pos.GOF37stack.playASH62.paysDiscounted2.clearsOnlyItsTwoMods.othersKeepTwoLayers", "code=" + c3 + " paid=" + (e1 - p0.Energy) + " records=" + CountOursRecords(ctx, 0) + " totalMods=" + ctx.CostMods.Count + " " + CList(ctx, 0, wolf, lance));
        // 后进手：本回合新进手 Infantry 同时吃两条记录（两层）−2；Casts/Pinned 不因后进手补挂变化
        var late = ctx.NewInstance(Get(pool, "AM12")); bool landed = RuleCore.AddCardToHandWithinLimit(ctx, 0, late);
        var lateMods = TaggedModsFor(ctx, late);
        R.Ok(landed && C(ctx, 0, late) == 1 && late.HandEffects.Count == 2 && EntriesOf(late) == 2 && lateMods.Count == 2 && ModOk(lateMods[0], 0, late, -1, ctx.Turn) && ModOk(lateMods[1], 0, late, -1, ctx.Turn) && lateMods[0].Tag != lateMods[1].Tag && CountTaggedMods(ctx) == 6 && Casts == 2 && Pinned == 6,
            "pos.GOF37stack.newInfantryAttachHookGetsBothLayersMinus2.mods6.castsPinnedUnchanged", "landed=" + landed + " AM12 cost=" + C(ctx, 0, late) + " ent=" + late.HandEffects.Count + " modsFor=" + lateMods.Count + " totalMods=" + CountTaggedMods(ctx));
        EndAndPump(ctx);
        R.Ok(CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && ctx.CostMods.Count == 0 && C(ctx, 0, wolf) == 1 && C(ctx, 0, lance) == 4 && C(ctx, 0, late) == 3 && C(ctx, 0, tac) == 3 && EntriesOf(wolf) == 0 && EntriesOf(lance) == 0 && EntriesOf(late) == 0 && ctx.RandomNumbersIndex == ri0,
            "pos.GOF37stack.endTurn.bothRecordsExpireAllModsCleared.revertsToPrinted.zeroRng", CList(ctx, 0, wolf, lance, late, tac) + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count);
        R.Ok(Exec == 2 && Steps == 2 && Declined == 0 && Drift == 0 && Casts == 2 && Pinned == 6 && Applied == 0 && Stunned == 0 && Buffed == 0, "pos.GOF37stack.finalDiag.exec2steps2declined0drift0casts2pinned6", Counters());
        ResetMine();
    }

    static void PosTl41StacksTwice(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 31); var p0 = ctx.Players[0];
        var t1 = ctx.NewInstance(Get(pool, IdT)); var t2 = ctx.NewInstance(Get(pool, IdT)); var ash = ctx.NewInstance(Get(pool, "ASH62")); var inf1 = ctx.NewInstance(Get(pool, "AM4")); var veh = ctx.NewInstance(Get(pool, "ASH81"));
        if (t1.Card == null || t2.Card == null || ash.Card == null || inf1.Card == null || veh.Card == null) { R.Ok(false, "pos.TL41stack.setup", "missing"); return; }
        foreach (var x in new[] { ash, inf1, veh, t1, t2 }) p0.Hand.Add(x);
        Kit k0 = Now();
        int c1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, t1), -1, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
        R.Ok(c1 == RuleCodes.OK && p0.Energy == 17 && C(ctx, 0, ash) == 3 && C(ctx, 0, inf1) == 0 && C(ctx, 0, veh) == 4 && C(ctx, 0, t2) == 3 && CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 2 && Delta(k0, k1, 1, 1, 0, 2), "pos.TL41stack.cast1.pays3.infantryMinus1.vehicleUntouched", KitDelta(k0, k1) + " | " + CList(ctx, 0, ash, inf1, veh, t2));
        int c2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, t2), -1, null); RuleCore.PumpActionQueues(ctx); Kit k2 = Now();
        R.Ok(c2 == RuleCodes.OK && p0.Energy == 14 && CountOursRecords(ctx, 0) == 2 && AtomOnlyDelta(k1, k2, 1, 1, 0, 1, 2) && C(ctx, 0, ash) == 2 && C(ctx, 0, inf1) == 0 && C(ctx, 0, veh) == 4 && EntriesOf(ash) == 2 && EntriesOf(inf1) == 2 && EntriesOf(veh) == 0 && CountTaggedModsFor(ctx, ash) == 2 && CountTaggedModsFor(ctx, veh) == 0 && CountTaggedMods(ctx) == 4 && ctx.CostMods.Count == 4,
            "pos.TL41stack.cast2.pays3Again.onlyInfantryTwoLayers.vehicleStillFull.clampZero", KitDelta(k1, k2) + " | " + CList(ctx, 0, ash, inf1, veh));
        EndAndPump(ctx);
        R.Ok(CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && ctx.CostMods.Count == 0 && C(ctx, 0, ash) == 4 && C(ctx, 0, inf1) == 1 && C(ctx, 0, veh) == 4 && EntriesOf(ash) == 0 && EntriesOf(inf1) == 0 && Exec == 2 && Steps == 2 && Declined == 0 && Drift == 0 && Casts == 2 && Pinned == 4 && Mhb == 0,
            "pos.TL41stack.endTurn.expiresBoth.reverts.zeroOldCounts", CList(ctx, 0, ash, inf1, veh) + " " + Counters() + " " + OldCounters());
        ResetMine();
    }

    static void PosGof37ZeroEligibleRecordStillRegisters(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var p1 = ctx.Players[1];
        var card = Get(pool, IdG);
        var tac1 = ctx.NewInstance(Get(pool, "ASH45")); var tac2 = ctx.NewInstance(Get(pool, "ASH46")); var def = ctx.NewInstance(Get(pool, "ASH55")); var hero = ctx.NewInstance(Get(pool, "ASH1")); var inst = ctx.NewInstance(card);
        if (card == null || tac1.Card == null || tac2.Card == null || def.Card == null || hero.Card == null) { R.Ok(false, "pos.GOF37zero.setup", "missing"); return; }
        foreach (var x in new[] { tac1, tac2, def, hero, inst }) p0.Hand.Add(x);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
        var rec = FirstRec(ctx, 0);
        R.Ok(code == RuleCodes.OK && p0.Energy == 17 && p0.Discard.Count == 1 && !HasInHand(ctx, 0, inst) && p0.Hand.Count == 4 && C(ctx, 0, tac1) == 3 && C(ctx, 0, tac2) == 4 && C(ctx, 0, def) == 1 && C(ctx, 0, hero) == 2 && ctx.CostMods.Count == 0 && CountTaggedMods(ctx) == 0,
            "pos.GOF37zero.noEligibleCardsInHand.castPays3.noDiscounts.noMods", "code=" + code + " energy=" + p0.Energy + " " + CList(ctx, 0, tac1, tac2, def, hero) + " mods=" + ctx.CostMods.Count);
        R.Ok(CountOursRecords(ctx, 0) == 1 && rec != null && rec.RecordId > 0 && rec.Source == RuleCore.StructuredManaHandBuffSourcePrefix + IdG && rec.Uses == null && rec.Expire == CardInstance.HandBuffExpiry.EndOfTurn && rec.ExpireTurn == ctx.Turn && EntriesOf(tac1) == 0 && EntriesOf(tac2) == 0 && EntriesOf(def) == 0 && EntriesOf(hero) == 0,
            "pos.GOF37zero.recordRegisteredUnconditionallyEvenWithZeroHits.noEntriesOnNonUnits", rec == null ? "null" : ("rid=" + rec.RecordId + " expireTurn=" + rec.ExpireTurn + " src=" + rec.Source));
        R.Ok(Delta(k0, k1, 1, 1, 1, 0) && Exec == 1 && Steps == 1 && Declined == 1 && Casts == 1 && Pinned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.GOF37zero.counters.exec1_steps1_declined1_casts1_pinned0.drift0.rngSame", KitDelta(k0, k1));
        // 本回合后来进手的合格部队照样吃 −1（记录还在）
        var am12 = ctx.NewInstance(Get(pool, "AM12")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var lateTac = ctx.NewInstance(Get(pool, "ASH46")); var foe = ctx.NewInstance(Get(pool, "AM12"));
        bool l1 = RuleCore.AddCardToHandWithinLimit(ctx, 0, am12); bool l2 = RuleCore.AddCardToHandWithinLimit(ctx, 0, lance); bool l3 = RuleCore.AddCardToHandWithinLimit(ctx, 0, lateTac); bool l4 = RuleCore.AddCardToHandWithinLimit(ctx, 1, foe);
        R.Ok(l1 && l2 && l3 && l4 && C(ctx, 0, am12) == 2 && C(ctx, 0, lance) == 3 && C(ctx, 0, lateTac) == 4 && C(ctx, 1, foe) == 3 && am12.HandEffects.Contains(rec) && lance.HandEffects.Contains(rec) && EntriesOf(am12) == 1 && EntriesOf(lance) == 1 && CountTaggedModsFor(ctx, am12) == 1 && CountTaggedModsFor(ctx, lance) == 1 && EntriesOf(lateTac) == 0 && EntriesOf(foe) == 0 && CountTaggedMods(ctx) == 2 && CountTaggedModsFor(ctx, foe) == 0 && EntriesOf(def) == 0 && EntriesOf(hero) == 0 && EntriesOf(tac1) == 0 && EntriesOf(tac2) == 0 && ModOk(TaggedModsFor(ctx, am12)[0], 0, am12, -1, ctx.Turn) && TaggedModsFor(ctx, am12)[0].Tag == RuleCore.StructuredManaHandBuffTagPrefix + rec.RecordId,
            "pos.GOF37zero.laterDrawnUnitsGetDiscountFromZeroHitRecord.tacticHeroDefenceNot", "landed=" + l1 + "/" + l2 + "/" + l3 + "/" + l4 + " " + CList(ctx, 0, am12, lance, lateTac, def, hero) + " enemy=" + C(ctx, 1, foe) + "/ent" + EntriesOf(foe));
        R.Ok(Exec == 1 && Steps == 1 && Declined == 1 && Casts == 1 && Pinned == 0 && Drift == 0, "pos.GOF37zero.laterAttachNoNewV18Counts", Counters());
        EndAndPump(ctx);
        R.Ok(CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && ctx.CostMods.Count == 0 && C(ctx, 0, am12) == 3 && C(ctx, 0, lance) == 4 && C(ctx, 0, lateTac) == 4 && C(ctx, 0, tac1) == 3 && EntriesOf(am12) == 0 && EntriesOf(lance) == 0, "pos.GOF37zero.endTurn.expiresZeroHitRecord.attachedDiscountsRevert", CList(ctx, 0, am12, lance, lateTac, tac1) + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count);
        ResetMine();
    }

    static void PosGof37NonMatchingPlayDoesNotConsume(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 45); var p0 = ctx.Players[0];
        var card = Get(pool, IdG); var inst = ctx.NewInstance(card); var ash = ctx.NewInstance(Get(pool, "ASH62")); var tac = ctx.NewInstance(Get(pool, "ASH46")); var def = ctx.NewInstance(Get(pool, "SOR59"));
        if (card == null || ash.Card == null || tac.Card == null || def.Card == null) { R.Ok(false, "pos.GOF37nonmatch.setup", "missing"); return; }
        foreach (var x in new[] { ash, tac, def, inst }) p0.Hand.Add(x);
        int c1 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        var rec = FirstRec(ctx, 0);
        R.Ok(c1 == RuleCodes.OK && p0.Energy == 17 && C(ctx, 0, ash) == 3 && C(ctx, 0, tac) == 4 && C(ctx, 0, def) == 1 && CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 1 && EntriesOf(ash) == 1 && EntriesOf(tac) == 0 && EntriesOf(def) == 0, "pos.GOF37nonmatch.cast.unitsOnlyState", KitDelta(Now(), Now()) + " " + CList(ctx, 0, ash, tac, def));
        // 打出一张没被减费的战术 ASH46（印费4）：实付全价 4（17→13）；记录/费用行原样；ASH62 仍 −1
        int e0 = p0.Energy; Kit k0 = Now();
        int c2 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, tac), -1, null); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
        R.Ok(c2 == RuleCodes.OK && p0.Energy == e0 - 4 && p0.Energy == 13 && p0.Discard.Count == 2 && CountOursRecords(ctx, 0) == 1 && ReferenceEquals(FirstRec(ctx, 0), rec) && CountTaggedMods(ctx) == 1 && TaggedModsFor(ctx, ash).Count == 1 && EntriesOf(ash) == 1 && C(ctx, 0, ash) == 3 && EntriesOf(def) == 0 && C(ctx, 0, def) == 1 && AtomOnlyDelta(k0, k1, 0, 0, 0, 0, 0),
            "pos.GOF37nonmatch.playUnDiscountedTactic.paysFull4.recordUntouched.unitStillMinus1", "code=" + c2 + " energy=" + p0.Energy + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count + " " + CList(ctx, 0, ash, def));
        // 最后打被减费的 ASH62：付 3；记录仍留到回合末（不限次）
        int e2 = p0.Energy; int slot = FreeSlot(ctx, 0); Kit k4 = Now(); int landedNm = -1;
        int c4 = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, ash), slot, out landedNm, null); RuleCore.PumpActionQueues(ctx); Kit k5 = Now();
        R.Ok(c4 == RuleCodes.OK && p0.Energy == e2 - 3 && p0.Energy == 10 && landedNm >= 0 && landedNm < BoardSpec.Size && ctx.Players[0].Board[landedNm] != null && ReferenceEquals(ctx.Players[0].Board[landedNm].Instance, ash) && CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 0 && EntriesOf(ash) == 0 && AtomOnlyDelta(k4, k5, 0, 0, 0, 0, 0) && Casts == 1 && Pinned == 1 && Exec == 1 && Steps == 1 && Declined == 0 && Drift == 0,
            "pos.GOF37nonmatch.finalDiscountedUnitPays3.recordStaysUntilEndTurn.casts1pinned1", "code=" + c4 + " reqSlot=" + slot + " landed=" + landedNm + " paid=" + (e2 - p0.Energy) + " energy=" + p0.Energy + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count + " " + Counters());
        EndAndPump(ctx);
        R.Ok(CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && ctx.CostMods.Count == 0, "pos.GOF37nonmatch.endTurn.recordExpires", "records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count);
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：Synapse 让路 / 直接入口合法形状 / 错入口零计数
    // ==================================================================================================
    static void EdgeSynapseAndDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        foreach (var id in new[] { IdG, IdT })
        {
            // (a) chosen 带 Synapse ⇒ 战术正文口径计数前让回旧路（false/fired0/零计数零状态零RNG；只一条让路日志）
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 50 + (id == IdT ? 1 : 0)); var card = Get(pool, id);
            var syn = PlaceReady(ctx, 0, BoardSlots.SlotOf(BoardSlots.Right, 1), Get(pool, "AM12")); var unit = ctx.NewInstance(Get(pool, "ASH62")); ctx.Players[0].Hand.Add(unit);
            var normalAlly = PlaceReady(ctx, 0, BoardSlots.SlotOf(BoardSlots.Right, 2), Get(pool, "ASH81"));
            if (card == null || syn == null || normalAlly == null || unit.Card == null) { R.Ok(false, "edge." + id + ".synapseSetup", "missing"); continue; }
            syn.AddKeyword(KeywordTable.Synapse, 1); string before = Stats(syn); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, fired = -7;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, syn, out fired);
            R.Ok(!claimed && fired == 0 && ZeroAll() && Stats(syn) == before && C(ctx, 0, unit) == 4 && EntriesOf(unit) == 0 && CountOursRecords(ctx, 0) == 0 && ctx.CostMods.Count == 0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "chosen 带突触（Synapse）") == 1 && CountLog(ctx, ev0, "v18 手牌减费结算完成") == 0,
                "edge." + id + ".chosenSynapseYieldsOldRepeatRoute.zeroCountsZeroStateZeroRecordZeroRng", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " unitCost=" + C(ctx, 0, unit) + " " + Tail(ctx, ev0, 3));
            // (b) 同局去掉 Synapse 影响：改用普通 chosen（非 Synapse，本两卡 targeted=0 ⇒ chosen 被忽略）直接 Atom 入口 → 认领并给手牌 ASH62 −1
            ResetMine();
            fired = -7; Kit k0 = Now(); int ev1 = ctx.Events.Count;
            claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired); Kit k1 = Now();
            R.Ok(claimed && fired == 1 && Delta(k0, k1, 1, 1, 0, 1) && C(ctx, 0, unit) == 3 && EntriesOf(unit) == 1 && CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 1 && CountLog(ctx, ev1, "chosen 带突触（Synapse）") == 0,
                "edge." + id + ".directAtomEntryNullChosen.claims.fired1.pinsOneUnitMinus1", "claimed=" + claimed + " fired=" + fired + " " + KitDelta(k0, k1) + " unit=" + CList(ctx, 0, unit));
            // (c) 直接入口带普通非 Synapse chosen：chosen 不参与（targeted=0）→ 仍认领，手牌 ASH62 再 −1（叠加第二层）
            ResetMine();
            fired = -7; k0 = Now();
            claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, normalAlly, out fired); k1 = Now();
            R.Ok(claimed && fired == 1 && Delta(k0, k1, 1, 1, 0, 1) && C(ctx, 0, unit) == 2 && EntriesOf(unit) == 2 && CountOursRecords(ctx, 0) == 2 && CountTaggedMods(ctx) == 2,
                "edge." + id + ".directAtomEntryNormalChosenIgnored.claimsSecondLayerMinus1.stack", "claimed=" + claimed + " fired=" + fired + " " + KitDelta(k0, k1) + " unit=" + CList(ctx, 0, unit));
            ResetMine();
        }
        // 错入口 / null / 非法 owner / 非事实卡：一律不归 v18、零计数零状态
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 60); var gof = Get(pool, IdG); var tl = Get(pool, IdT); var unit = ctx.NewInstance(Get(pool, "ASH62")); ctx.Players[0].Hand.Add(unit);
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int fired = -7;
            bool a = !RuleCore.StructuredAtomTryExecuteTacticForTest(null, 0, gof, null, out fired) && fired == 0;
            bool b = fired == 0 && RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, -1, gof, null, out fired) == false && fired == 0;
            bool c = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 2, tl, null, out fired) == false && fired == 0;
            bool d = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, null, null, out fired) == false && fired == 0;
            var ashDef = Get(pool, "ASH62"); var am40 = Get(pool, "AM40"); var gsc54 = Get(pool, "GSC54"); var sau60 = Get(pool, "SAU60"); var tl54 = Get(pool, "TL54"); var um53 = Get(pool, "UM53"); var ash45 = Get(pool, "ASH45"); var asmG = Get(pool, "GOF43");   // 会话516 最小原位适配：SAU58 现由 costchange2 新帧正当认领（kinds=TacticCostChange.BuffEffectCost/LineA.DrawExpanded，正例见 B567），原位换仍未收编真卡 GOF43（实测未认领零计数零状态）。   // 会话514 最小原位适配：原代表 ASH36 现由 costchange 新帧 trigger0_tactic_costchange_bulk 正当认领真结算（kinds=LineA.Recall/TacticCostChange.BuffEffectCost，正例见 B561），不再能作顶入口"零认领"负例；原位换仍未被任何 owner 认领的真卡 SAU58（B561 阻断清单：ta65 行带休眠 buff bt2 被既有 DrawExpanded 收窄闸拒），断言 h/条数不变
            bool e = !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, ashDef, null, out fired) && fired == 0;
            var ash46 = Get(pool, "ASH46");
            bool f = ash46 != null && !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, ash46, null, out fired) && fired == 0;
            bool g = !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, am40, null, out fired) && fired == 0 && !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, gsc54, null, out fired) && fired == 0 && !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, sau60, null, out fired) && fired == 0 && !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl54, null, out fired) && fired == 0 && !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, um53, null, out fired) && fired == 0;
            bool h = asmG != null && !RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, asmG, null, out fired) && fired == 0;
            R.Ok(a && b && c && d && e && f && g && h && ZeroAll() && C(ctx, 0, unit) == 4 && EntriesOf(unit) == 0 && ctx.CostMods.Count == 0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
                "edge.wrongEntrances.nullctx.badOwner.nullCard.unit.oldTactics.B07AndOtherCostRows.notClaimedByV18.zeroCountsZeroStateZeroRng", "a=" + a + " b=" + b + " c=" + c + " d=" + d + " e=" + e + " f=" + f + " g=" + g + " h=" + h + " " + Counters() + " old[" + OldCounters() + "]");
            // 关键词入口与本 lane 无关：拿 GOF37/TL41 卡当 carrier 的 keyword 调用不认；v18 计数不动
            var fakeCarrier = PlaceReady(ctx, 0, BoardSlots.SlotOf(BoardSlots.Right, 2), Get(pool, "ASH62"));
            bool kwAny = false; foreach (var kw in new[] { "rally", "regiment", "ambush", "ecstasy", "stimulation", "cruelty", "strike", "codex", "artifice", "" }) { int f2 = -1; if (RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, kw, null, out f2)) kwAny = true; R.Ok(f2 == 0 || f2 == -1, "edge.keywordEntryOnPlainUnit." + (kw == "" ? "empty" : kw) + ".notV18", "fired=" + f2); }
            R.Ok(!kwAny && ZeroAll(), "edge.keywordEntrances.neverTouchV18", Counters());
        }
        ResetMine();
    }

    static void EdgeReuseExistingCleanupPrimitives(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 复用证据：v18 的记录/费用行写进既有 B07 手牌增益同一本账 ⇒ 引擎既有的销毁式离手 RemoveCostEffects 与回手/变身 Reset 钩子自动接管（零改 ManaHandBuff/RuleCore）。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 65); var p0 = ctx.Players[0]; var card = Get(pool, IdG); var inst = ctx.NewInstance(card);
        var x = ctx.NewInstance(Get(pool, "ASH62")); var y = ctx.NewInstance(Get(pool, "ASH81")); var z = ctx.NewInstance(Get(pool, "AM12"));
        if (card == null || x.Card == null || y.Card == null || z.Card == null) { R.Ok(false, "edge.reuse.setup", "missing"); return; }
        foreach (var t in new[] { x, y, z, inst }) p0.Hand.Add(t);
        int code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx);
        var rec = FirstRec(ctx, 0);
        R.Ok(code == RuleCodes.OK && C(ctx, 0, x) == 3 && C(ctx, 0, y) == 3 && C(ctx, 0, z) == 2 && CountOursRecords(ctx, 0) == 1 && CountTaggedMods(ctx) == 3 && EntriesOf(x) == 1 && EntriesOf(y) == 1 && EntriesOf(z) == 1 && Casts == 1 && Pinned == 3 && Exec == 1, "edge.reuse.cast.baseline3Discounted", CList(ctx, 0, x, y, z) + " " + Counters());
        int removed = RuleCore.RemoveCostEffects(ctx, x);
        R.Ok(removed == 1 && C(ctx, 0, x) == 4 && EntriesOf(x) == 0 && CountTaggedModsFor(ctx, x) == 0 && C(ctx, 0, y) == 3 && EntriesOf(y) == 1 && CountTaggedModsFor(ctx, y) == 1 && C(ctx, 0, z) == 2 && EntriesOf(z) == 1 && CountOursRecords(ctx, 0) == 1 && ReferenceEquals(FirstRec(ctx, 0), rec) && CountTaggedMods(ctx) == 2 && Casts == 1 && Pinned == 3 && Exec == 1 && Drift == 0,
            "edge.reuse.RemoveCostEffects.dropsOnlyThatCopiesEntryAndTaggedMod.restoresPrinted.recordAndOtherCardsRemain", "removed=" + removed + " " + CList(ctx, 0, x, y, z) + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountTaggedMods(ctx));
        RuleCore.StructuredManaHandBuffResetForInstance(ctx, y);
        R.Ok(C(ctx, 0, y) == 4 && EntriesOf(y) == 0 && CountTaggedModsFor(ctx, y) == 0 && C(ctx, 0, x) == 4 && C(ctx, 0, z) == 2 && EntriesOf(z) == 1 && CountTaggedModsFor(ctx, z) == 1 && CountOursRecords(ctx, 0) == 1 && ReferenceEquals(FirstRec(ctx, 0), rec) && rec.Uses == null && CountTaggedMods(ctx) == 1 && Casts == 1 && Pinned == 3 && Exec == 1 && Drift == 0,
            "edge.reuse.ResetForInstance.dropsOnlyThatCopiesEntryAndTaggedMod.recordAndThirdCardStayDiscounted", CList(ctx, 0, x, y, z) + " records=" + CountOursRecords(ctx, 0) + " mods=" + CountTaggedMods(ctx));
        EndAndPump(ctx);
        R.Ok(CountOursRecords(ctx, 0) == 0 && CountTaggedMods(ctx) == 0 && ctx.CostMods.Count == 0 && C(ctx, 0, z) == 3 && EntriesOf(z) == 0 && C(ctx, 0, y) == 4 && Casts == 1 && Pinned == 3 && Exec == 1 && Steps == 1 && Declined == 0 && Drift == 0 && Mhb == 0,
            "edge.reuse.endTurn.remainingRecordExpiresRevertsAll.cleanupPathsDidNotChangeV18CountsOrB07", CList(ctx, 0, x, y, z) + " records=" + CountOursRecords(ctx, 0) + " mods=" + ctx.CostMods.Count + " " + Counters() + " " + OldCounters());
        ResetMine();
    }

    static void EdgeGof37OwnerOperatorLite(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 补充：直接入口 used in drift已覆盖；此处仅验证 snapshot/owns 被调用不计数、且 B07 真实五行仍走 B07 自己的执行体（不被 v18 窃取）
        ResetMine();
        foreach (var id in new[] { "AM40", "GSC54", "TL54", "UM53" })
        {
            var ctx = Ctx(pool, SeedBase + 70 + id.Length); var card = Get(pool, id); var ash = ctx.NewInstance(Get(pool, "ASH62"));
            if (card == null || ash.Card == null) { R.Ok(false, "edge.oldB07." + id + ".setup", "missing"); continue; }
            ctx.Players[0].Hand.Add(ash); ctx.Players[0].Hand.Add(ctx.NewInstance(card));
            int idx = HandIndex(ctx, 0, ctx.Players[0].Hand[1]); int code = RuleCore.PlayCard(ctx, 0, idx, -1, null); RuleCore.PumpActionQueues(ctx);
            R.Ok(code == RuleCodes.OK && Mhb == 1 && Casts == 0 && Pinned == 0 && Exec == 0 && Steps == 0 && CountOursRecords(ctx, 0) == 1, "edge.oldB07." + id + ".realPlayStillExecutedByB07Only.v18Zero", "code=" + code + " mhb=" + Mhb + " " + Counters() + " ash62cost=" + C(ctx, 0, ash));
            ResetMine();
        }
    }

    // ==================================================================================================
    //  NEG：truth 整卡 canon 漂移矩阵 + 手工关键叶；运行期投影漂移矩阵；自然 PlayCard 漂移回落旧路
    // ==================================================================================================
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
        Action undo = null; bool claimed = false; string err = null;
        try { undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        bool restored = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
        R.Ok(err == null && before && !claimed && restored && ZeroAll() && Empty(RuleCore.StructuredAtomCostReduceSnapshotForTest(card)) == false, "neg.truthDrift." + name + ".silentRejectZeroCountersZeroDrift.restoredClaimsAgain",
            "err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed + " restored=" + restored + " " + Counters());
        ResetMine();
    }
    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        foreach (var id in new[] { IdG, IdT })
        {
            var card = Get(pool, id);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card); }, delegate(string path) { ResetMine(); });
            R.Ok(bad.Count == 0 && ZeroAll(), "neg.truthMatrix." + id + ".allAbilityTreeLeavesRejectedSilently", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
        }
        ResetMine();
        // GOF37 手工关键语义叶（含 1→0 等矩阵不产生的值）
        TruthDriftCase(R, pool, "GOF37.fm1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].logic[0].furtherMultiplier; tc.abilities[0].logic[0].furtherMultiplier = 0; return delegate { tc.abilities[0].logic[0].furtherMultiplier = old; }; });
        TruthDriftCase(R, pool, "GOF37.fm1to2", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].logic[0].furtherMultiplier; tc.abilities[0].logic[0].furtherMultiplier = 2; return delegate { tc.abilities[0].logic[0].furtherMultiplier = old; }; });
        TruthDriftCase(R, pool, "GOF37.handEffect.costChangeMinus1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.costChange; tc.abilities[0].logic[0].handBuff.cardEffect.costChange = 0; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.costChange = o; }; });
        TruthDriftCase(R, pool, "GOF37.handEffect.costChangeMinus1toMinus2", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.costChange; tc.abilities[0].logic[0].handBuff.cardEffect.costChange = -2; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.costChange = o; }; });
        TruthDriftCase(R, pool, "GOF37.handEffect.untilEndOfTurn1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.untilEndOfTurn; tc.abilities[0].logic[0].handBuff.cardEffect.untilEndOfTurn = 0; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "GOF37.handEffect.buffType2to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.buffType; tc.abilities[0].logic[0].handBuff.cardEffect.buffType = 1; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.buffType = o; }; });
        TruthDriftCase(R, pool, "GOF37.handEffect.extrinsic0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.extrinsic; tc.abilities[0].logic[0].handBuff.cardEffect.extrinsic = 1; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.extrinsic = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.playersAffected0to10", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.playersAffected; tc.abilities[0].logic[0].handBuff.playersAffected = 10; return delegate { tc.abilities[0].logic[0].handBuff.playersAffected = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.limitedUses0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.limitedUses; tc.abilities[0].logic[0].handBuff.limitedUses = 1; return delegate { tc.abilities[0].logic[0].handBuff.limitedUses = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.criteria.includeMinions1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.includeMinions; tc.abilities[0].logic[0].handBuff.targetCriteria.includeMinions = 0; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.includeMinions = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.criteria.includeSpells0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.includeSpells; tc.abilities[0].logic[0].handBuff.targetCriteria.includeSpells = 1; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.includeSpells = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.criteria.friendlyUnits1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.friendlyUnits; tc.abilities[0].logic[0].handBuff.targetCriteria.friendlyUnits = 0; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.friendlyUnits = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.criteria.keywordFilter0to5", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter; tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = 5; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.criteria.targetsAffected50to10", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.targetsAffected; tc.abilities[0].logic[0].handBuff.targetCriteria.targetsAffected = 10; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.targetsAffected = o; }; });
        TruthDriftCase(R, pool, "GOF37.handBuff.criteria.filterSpecificCardsInject", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var hc = tc.abilities[0].logic[0].handBuff.targetCriteria; var o = hc.filterSpecificCards; hc.filterSpecificCards = new[] { "ASH62" }; return delegate { hc.filterSpecificCards = o; }; });
        TruthDriftCase(R, pool, "GOF37.dormantBuff.range2to3", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].buff.rangeAttackChange; tc.abilities[0].logic[0].buff.rangeAttackChange = 3; return delegate { tc.abilities[0].logic[0].buff.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "GOF37.dormantBuff.range2to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].buff.rangeAttackChange; tc.abilities[0].logic[0].buff.rangeAttackChange = 0; return delegate { tc.abilities[0].logic[0].buff.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "GOF37.dormantBuff.untilPlayerTurnStart1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].buff.untilPlayerTurnStart; tc.abilities[0].logic[0].buff.untilPlayerTurnStart = 0; return delegate { tc.abilities[0].logic[0].buff.untilPlayerTurnStart = o; }; });
        TruthDriftCase(R, pool, "GOF37.dormantLogicCriteria.friendlyUnits1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].targetCriteria.friendlyUnits; tc.abilities[0].logic[0].targetCriteria.friendlyUnits = 0; return delegate { tc.abilities[0].logic[0].targetCriteria.friendlyUnits = o; }; });
        TruthDriftCase(R, pool, "GOF37.dormantLogicCriteria.includeMinions1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].targetCriteria.includeMinions; tc.abilities[0].logic[0].targetCriteria.includeMinions = 0; return delegate { tc.abilities[0].logic[0].targetCriteria.includeMinions = o; }; });
        TruthDriftCase(R, pool, "GOF37.logic.playersAffected0to10", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].playersAffected; tc.abilities[0].logic[0].playersAffected = 10; return delegate { tc.abilities[0].logic[0].playersAffected = o; }; });
        TruthDriftCase(R, pool, "GOF37.ability.trigger0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].trigger; tc.abilities[0].trigger = 1; return delegate { tc.abilities[0].trigger = o; }; });
        TruthDriftCase(R, pool, "GOF37.logic.chosenAbility50to51", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].chosenAbility; tc.abilities[0].logic[0].chosenAbility = 51; return delegate { tc.abilities[0].logic[0].chosenAbility = o; }; });
        // TL41 手工关键语义叶
        TruthDriftCase(R, pool, "TL41.handBuff.playersAffected10to0", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.playersAffected; tc.abilities[0].logic[0].handBuff.playersAffected = 0; return delegate { tc.abilities[0].logic[0].handBuff.playersAffected = o; }; });
        TruthDriftCase(R, pool, "TL41.handBuff.playersAffected10to20", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.playersAffected; tc.abilities[0].logic[0].handBuff.playersAffected = 20; return delegate { tc.abilities[0].logic[0].handBuff.playersAffected = o; }; });
        TruthDriftCase(R, pool, "TL41.handBuff.criteria.keywordFilter5to0", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter; tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = 0; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "TL41.handBuff.criteria.keywordFilter5to10", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter; tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = 10; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "TL41.handBuff.criteria.keywordFilter5to7", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter; tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = 7; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.keywordFilter = o; }; });
        TruthDriftCase(R, pool, "TL41.handBuff.criteria.includeMinions1to0", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.targetCriteria.includeMinions; tc.abilities[0].logic[0].handBuff.targetCriteria.includeMinions = 0; return delegate { tc.abilities[0].logic[0].handBuff.targetCriteria.includeMinions = o; }; });
        TruthDriftCase(R, pool, "TL41.handEff.costChangeMinus1to0", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.costChange; tc.abilities[0].logic[0].handBuff.cardEffect.costChange = 0; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.costChange = o; }; });
        TruthDriftCase(R, pool, "TL41.handEff.costChangeMinus1toMinus2", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.costChange; tc.abilities[0].logic[0].handBuff.cardEffect.costChange = -2; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.costChange = o; }; });
        TruthDriftCase(R, pool, "TL41.handEff.untilEndOfTurn1to0", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.cardEffect.untilEndOfTurn; tc.abilities[0].logic[0].handBuff.cardEffect.untilEndOfTurn = 0; return delegate { tc.abilities[0].logic[0].handBuff.cardEffect.untilEndOfTurn = o; }; });
        TruthDriftCase(R, pool, "TL41.handBuff.limitedUses0to1", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].handBuff.limitedUses; tc.abilities[0].logic[0].handBuff.limitedUses = 1; return delegate { tc.abilities[0].logic[0].handBuff.limitedUses = o; }; });
        TruthDriftCase(R, pool, "TL41.dormantBuff.health3to4", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].buff.healthChange; tc.abilities[0].logic[0].buff.healthChange = 4; return delegate { tc.abilities[0].logic[0].buff.healthChange = o; }; });
        TruthDriftCase(R, pool, "TL41.dormantBuff.health3to0", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].buff.healthChange; tc.abilities[0].logic[0].buff.healthChange = 0; return delegate { tc.abilities[0].logic[0].buff.healthChange = o; }; });
        TruthDriftCase(R, pool, "TL41.dormantBuff.range0to2", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].logic[0].buff.rangeAttackChange; tc.abilities[0].logic[0].buff.rangeAttackChange = 2; return delegate { tc.abilities[0].logic[0].buff.rangeAttackChange = o; }; });
        TruthDriftCase(R, pool, "TL41.dormantLogicCriteria.injectFriendlyUnits1", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var o = c == null ? 0 : c.friendlyUnits; if (c == null) throw new InvalidOperationException("logic targetCriteria expected materialized zero object"); c.friendlyUnits = 1; return delegate { c.friendlyUnits = o; }; });
        TruthDriftCase(R, pool, "TL41.ability.trigger0to1", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.abilities[0].trigger; tc.abilities[0].trigger = 1; return delegate { tc.abilities[0].trigger = o; }; });
        TruthDriftCase(R, pool, "TL41.card.hasActiveAbility0to1", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = o; }; });
        TruthDriftCase(R, pool, "GOF37.card.hasAlternativeAbility0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = o; }; });
        TruthDriftCase(R, pool, "GOF37.card.cardType20to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.cardType; tc.cardType = 0; return delegate { tc.cardType = o; }; });
        TruthDriftCase(R, pool, "TL41.card.targeted0to1", IdT, delegate(CardAbilitiesTruth.CardDto tc) { var o = tc.targeted; tc.targeted = 1; return delegate { tc.targeted = o; }; });
        ResetMine();
    }

    // ── 运行期投影漂移：truth 不动（仍 owned）；CardDef/_abilityBuffsById 等运行期对象突变 → Drift 恰 1 → 直接入口 false 零计数零状态；还原后重新认领 ──
    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); var old = (int)pi.GetValue(c, null); set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_Index(int i, string field, int v) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); var old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); var old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); var old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondInject() { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (list.Count > 0) throw new InvalidOperationException("conditions fixture expected empty"); list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static int BuffIdx(CardDef c, bool isHand) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs == null) throw new InvalidOperationException("buffs null"); for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].IsHandBuff == isHand) return i; throw new InvalidOperationException("buff row not found isHand=" + isHand); }
    static RuntimeMut RM_BuffField(bool isHand, string field, int v) { return c => { var bs = CardDatabase.AbilityBuffsOf(c); int idx = BuffIdx(c, isHand); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("AbilityBuffSpec field missing " + field); var old = (int)fi.GetValue(bs[idx]); fi.SetValue(bs[idx], v); return () => fi.SetValue(bs[idx], old); }; }
    static RuntimeMut RM_BuffCrit(bool isHand, string field, int v) { return c => { var bs = CardDatabase.AbilityBuffsOf(c); int idx = BuffIdx(c, isHand); var s = bs[idx].Criteria; if (s == null) throw new InvalidOperationException("buff criteria null"); var fi = typeof(CardDef.CountSetSpec).GetField(field); if (fi == null) throw new InvalidOperationException("CountSetSpec field missing " + field); var old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_BuffAppend(CardDatabase.AbilityBuffSpec extra) { return c => { var bs = CardDatabase.AbilityBuffsOf(c); if (bs == null) throw new InvalidOperationException("buffs null"); var old = new List<CardDatabase.AbilityBuffSpec>(bs).ToArray(); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); map[c.Id] = new List<CardDatabase.AbilityBuffSpec>(old) { extra }.ToArray(); return () => { map[c.Id] = old; }; }; }
    static RuntimeMut RM_BuffDropDormantKeepHand() { return c => { var bs = CardDatabase.AbilityBuffsOf(c); var hand = bs[BuffIdx(c, true)]; return RM_BuffMapReplace(new[] { hand })(c); }; }
    static RuntimeMut RM_BuffSwapRows() { return c => { var bs = CardDatabase.AbilityBuffsOf(c); var a = bs[0]; var b = bs[1]; return RM_BuffMapReplace(new[] { b, a })(c); }; }
    static RuntimeMut RM_AtArr(int idx, string field, int arrIdx, int v) { return c => { var ats = c.AbilityTargets; if (ats == null || idx < 0 || idx >= ats.Count) throw new InvalidOperationException("abilityTargets missing idx=" + idx); var arr = (int[])typeof(CardDef.AbilityTargetSpec).GetField(field).GetValue(ats[idx]); if (arr == null || arrIdx < 0 || arrIdx >= arr.Length) throw new InvalidOperationException("abilityTargets arr missing " + field); var old = arr[arrIdx]; arr[arrIdx] = v; return () => arr[arrIdx] = old; }; }
    static RuntimeMut RM_AtTrigger(int idx, int v) { return c => { var ats = c.AbilityTargets; if (ats == null || idx < 0 || idx >= ats.Count) throw new InvalidOperationException("abilityTargets missing idx=" + idx); var fi = typeof(CardDef.AbilityTargetSpec).GetField("Trigger"); var old = (int)fi.GetValue(ats[idx]); fi.SetValue(ats[idx], v); return () => fi.SetValue(ats[idx], old); }; }
    static RuntimeMut RM_ChosenAb(int idx, int v) { return c => { var arr = c.ChosenAbilities; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("chosenAbilities missing idx=" + idx); var old = arr[idx]; arr[idx] = v; return () => arr[idx] = old; }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_SummonFlag(int idx, string field, int v) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); if (fi == null) throw new InvalidOperationException("AbilitySummonSpec field missing " + field); var old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], v); return () => fi.SetValue(arr[idx], old); }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, bool expectStillOwns, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
        var a = ctx.NewInstance(Get(pool, "ASH62")); var b = ctx.NewInstance(Get(pool, "ASH81")); ctx.Players[0].Hand.Add(a); ctx.Players[0].Hand.Add(b);
        string before = C(ctx, 0, a) + "/" + C(ctx, 0, b); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            if (expectStillOwns) claimed = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
            else claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, null, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = C(ctx, 0, a) + "/" + C(ctx, 0, b);
        if (expectStillOwns)
        {
            R.Ok(err == null && claimed && ZeroAll() && ctx.RandomNumbersIndex == ri0, "neg.runtimeDrift." + name + ".stillOwnedAfterHarmlessProjectionDiff", "err=" + (err ?? "-") + " claimed=" + claimed + " " + Counters());
            ResetMine(); return;
        }
        R.Ok(err == null && !claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Casts == 0 && Pinned == 0 && Mhb == 0 && Drift == 1 && after == before && CountOursRecords(ctx, 0) == 0 && CountOursRecords(ctx, 1) == 0 && ctx.CostMods.Count == 0 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " costs " + before + "→" + after + " mods=" + ctx.CostMods.Count);
        bool restored = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
        R.Ok(restored && Drift == 1 && Exec == 0 && Steps == 0 && Declined == 0 && Casts == 0 && Pinned == 0 && after == before, "neg.runtimeDrift." + name + ".restoredClaimsAgain.zeroRunCounters", Counters() + " restored=" + restored);
        ResetMine();
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 100;
        // ── GOF37 ──
        RuntimeDriftCase(R, pool, s++, "GOF37.targeted0to1", IdG, false, RM_Targeted(1));
        RuntimeDriftCase(R, pool, s++, "GOF37.abilityTargets.ta0to50", IdG, false, RM_AtArr(0, "TargetsAffected", 0, 50));
        RuntimeDriftCase(R, pool, s++, "GOF37.abilityMultipliers.fm1to2", IdG, false, RM_AtArr(0, "FurtherMultiplier", 0, 2));
        RuntimeDriftCase(R, pool, s++, "GOF37.abilityMultipliers.fm1to0", IdG, false, RM_AtArr(0, "FurtherMultiplier", 0, 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.abilityTargets.trigger0to1", IdG, false, RM_AtTrigger(0, 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.chosenAbility50to51", IdG, false, RM_ChosenAb(0, 51));
        RuntimeDriftCase(R, pool, s++, "GOF37.index.Ca50to51", IdG, false, RM_Index(0, "Ca", 51));
        RuntimeDriftCase(R, pool, s++, "GOF37.index.Ca50to49", IdG, false, RM_Index(0, "Ca", 49));
        RuntimeDriftCase(R, pool, s++, "GOF37.index.Trigger0to1", IdG, false, RM_Index(0, "Trigger", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.index.TriggerValue0to1", IdG, false, RM_Index(0, "TriggerValue", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.index.Pa0to1", IdG, false, RM_Index(0, "Pa", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.index.Ab0to1", IdG, false, RM_Index(0, "Ab", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.index.Lg0to1", IdG, false, RM_Index(0, "Lg", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.TargetsAffected0to50", IdG, false, RM_Crit(0, 0, "TargetsAffected", 50));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.FriendlyUnits1to0", IdG, false, RM_Crit(0, 0, "FriendlyUnits", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.IncludeMinions1to0", IdG, false, RM_Crit(0, 0, "IncludeMinions", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.KeywordFilter0to5", IdG, false, RM_Crit(0, 0, "KeywordFilter", 5));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.MaxTargets0to1", IdG, false, RM_Crit(0, 0, "MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.PlayerTurn-1to1", IdG, false, RM_Crit(0, 0, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.IncludeSpells0to1", IdG, false, RM_Crit(0, 0, "IncludeSpells", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.EnemyUnits0to1", IdG, false, RM_Crit(0, 0, "EnemyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.IncludeHero0to1", IdG, false, RM_Crit(0, 0, "IncludeHero", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.ExcludeRace0to1", IdG, false, RM_Crit(0, 0, "ExcludeRace", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.crit.ChosenArmy0to10", IdG, false, RM_Crit(0, 0, "ChosenArmy", 10));
        // 运行期 handBuff 行（idx by IsHandBuff）逐格
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.CostChangeMinus1toMinus2", IdG, false, RM_BuffField(true, "CostChange", -2));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.CostChangeMinus1to0", IdG, false, RM_BuffField(true, "CostChange", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.UntilEndOfTurn1to0", IdG, false, RM_BuffField(true, "UntilEndOfTurn", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.BuffType2to1", IdG, false, RM_BuffField(true, "BuffType", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.PlayersAffected0to10", IdG, false, RM_BuffField(true, "PlayersAffected", 10));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.PlayersAffected0to20", IdG, false, RM_BuffField(true, "PlayersAffected", 20));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.LimitedUses0to1", IdG, false, RM_BuffField(true, "LimitedUses", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.NumberOfUses0to1", IdG, false, RM_BuffField(true, "NumberOfUses", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Extrinsic0to1", IdG, false, RM_BuffField(true, "Extrinsic", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.ExtrinsicVariable0to1", IdG, false, RM_BuffField(true, "ExtrinsicVariable", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.DoNotStack0to1", IdG, false, RM_BuffField(true, "DoNotStack", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.PermanentBuff0to1", IdG, false, RM_BuffField(true, "PermanentBuff", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.CostValueOptions0to1", IdG, false, RM_BuffField(true, "CostValueOptions", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.RandomValueChange0to1", IdG, false, RM_BuffField(true, "RandomValueChange", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Trait0to350", IdG, false, RM_BuffField(true, "Trait", 350));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.RangeAttackChange0to1", IdG, false, RM_BuffField(true, "RangeAttackChange", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.MeleeAttackChange0to1", IdG, false, RM_BuffField(true, "MeleeAttackChange", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.TargetsAffected50to10", IdG, false, RM_BuffCrit(true, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.FriendlyUnits1to0", IdG, false, RM_BuffCrit(true, "FriendlyUnits", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.IncludeMinions1to0", IdG, false, RM_BuffCrit(true, "IncludeMinions", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.IncludeHero0to1", IdG, false, RM_BuffCrit(true, "IncludeHero", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.IncludeSpells0to1", IdG, false, RM_BuffCrit(true, "IncludeSpells", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.EnemyUnits0to1", IdG, false, RM_BuffCrit(true, "EnemyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.IncludeSelf0to1", IdG, false, RM_BuffCrit(true, "IncludeSelf", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.KeywordFilter0to5", IdG, false, RM_BuffCrit(true, "KeywordFilter", 5));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeRace0to1", IdG, false, RM_BuffCrit(true, "ExcludeRace", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.TraitsFilter0to1", IdG, false, RM_BuffCrit(true, "TraitsFilter", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.MaxTargets0to1", IdG, false, RM_BuffCrit(true, "MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.TargetSelectMethod0to1", IdG, false, RM_BuffCrit(true, "TargetSelectMethod", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeTrait0to1", IdG, false, RM_BuffCrit(true, "ExcludeTrait", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeNotSelf0to1", IdG, false, RM_BuffCrit(true, "ExcludeNotSelf", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeSimilarCards0to1", IdG, false, RM_BuffCrit(true, "ExcludeSimilarCards", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeTargetted0to1", IdG, false, RM_BuffCrit(true, "ExcludeTargetted", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeFriendlyHero0to1", IdG, false, RM_BuffCrit(true, "ExcludeFriendlyHero", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeEnemyHero0to1", IdG, false, RM_BuffCrit(true, "ExcludeEnemyHero", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.PlayerTurn-1to1", IdG, false, RM_BuffCrit(true, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.AttackFilter0to1", IdG, false, RM_BuffCrit(true, "AttackFilter", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.AttackFilterOption0to1", IdG, false, RM_BuffCrit(true, "AttackFilterOption", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.CurrentHealthFilter0to1", IdG, false, RM_BuffCrit(true, "CurrentHealthFilter", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.CurrentHealthFilterOption0to1", IdG, false, RM_BuffCrit(true, "CurrentHealthFilterOption", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ManaCostFilter0to1", IdG, false, RM_BuffCrit(true, "ManaCostFilter", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ManaCostFilterOption0to1", IdG, false, RM_BuffCrit(true, "ManaCostFilterOption", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.RarityFilter0to1", IdG, false, RM_BuffCrit(true, "RarityFilter", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.RarityFilterOption0to1", IdG, false, RM_BuffCrit(true, "RarityFilterOption", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.SelectFromChooseResolution0to1", IdG, false, RM_BuffCrit(true, "SelectFromChooseResolution", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ExcludeEnchantmentsInject", IdG, false, c => { var bs = CardDatabase.AbilityBuffsOf(c); var s2 = bs[BuffIdx(c, true)].Criteria; var o = s2.ExcludeEnchantmentIds; s2.ExcludeEnchantmentIds = new[] { "x" }; return () => s2.ExcludeEnchantmentIds = o; });
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.ChosenArmy0to10", IdG, false, RM_BuffCrit(true, "ChosenArmy", 10));
        RuntimeDriftCase(R, pool, s++, "GOF37.hand.Criteria.FilterSpecificCardsInject", IdG, false, c => { var bs = CardDatabase.AbilityBuffsOf(c); var s2 = bs[BuffIdx(c, true)].Criteria; var o = s2.FilterSpecificCardIds; s2.FilterSpecificCardIds = new[] { "ASH62" }; return () => s2.FilterSpecificCardIds = o; });
        // 运行期 休眠 buffEffect 行（idx by !IsHandBuff）：整行受闸，但⛔从不施加
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.BuffType1to2", IdG, false, RM_BuffField(false, "BuffType", 2));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.RangeAttackChange2to3", IdG, false, RM_BuffField(false, "RangeAttackChange", 3));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.RangeAttackChange2to0", IdG, false, RM_BuffField(false, "RangeAttackChange", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.HealthChange0to3", IdG, false, RM_BuffField(false, "HealthChange", 3));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.UntilPlayerTurnStart1to0", IdG, false, RM_BuffField(false, "UntilPlayerTurnStart", 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.UntilEndOfTurn0to1", IdG, false, RM_BuffField(false, "UntilEndOfTurn", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.CostChange0toMinus1", IdG, false, RM_BuffField(false, "CostChange", -1));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.MeleeAttackChange0to1", IdG, false, RM_BuffField(false, "MeleeAttackChange", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.Trait0to350", IdG, false, RM_BuffField(false, "Trait", 350));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.Extrinsic0to1", IdG, false, RM_BuffField(false, "Extrinsic", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.dormant.DoNotStack0to1", IdG, false, RM_BuffField(false, "DoNotStack", 1));
        // 运行期 buffs 表结构
        RuntimeDriftCase(R, pool, s++, "GOF37.buffs.extraRow", IdG, false, RM_BuffAppend(new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1 }));
        RuntimeDriftCase(R, pool, s++, "GOF37.buffs.mapMissing", IdG, false, RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, s++, "GOF37.buffs.onlyHandRowDropsDormant", IdG, false, RM_BuffDropDormantKeepHand());
        // 其它运行期载荷列
        RuntimeDriftCase(R, pool, s++, "GOF37.damage.Min0to1", IdG, false, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.damage.Max0to1", IdG, false, RM_Dmg(0, 0, "Max", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.damage.Type0to3", IdG, false, RM_Dmg(0, 0, "Type", 3));
        RuntimeDriftCase(R, pool, s++, "GOF37.damage.ValueOptions0to90", IdG, false, RM_Dmg(0, 0, "ValueOptions", 90));
        RuntimeDriftCase(R, pool, s++, "GOF37.heal.inject", IdG, false, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "GOF37.mana.inject", IdG, false, RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, s++, "GOF37.conditions.inject", IdG, false, RM_CondInject());
        RuntimeDriftCase(R, pool, s++, "GOF37.summon.idsInjected", IdG, false, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "GOF37.summon.isForEnemy0to1", IdG, false, RM_SummonFlag(0, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.summon.chooseCardInPlay0to1", IdG, false, RM_SummonFlag(0, "ChooseCardInPlay", 1));
        RuntimeDriftCase(R, pool, s++, "GOF37.summon.shouldRemoveFromCemetery0to1", IdG, false, RM_SummonFlag(0, "ShouldRemoveFromCemetery", 1));
        // ── TL41 ──
        RuntimeDriftCase(R, pool, s++, "TL41.targeted0to1", IdT, false, RM_Targeted(1));
        RuntimeDriftCase(R, pool, s++, "TL41.abilityTargets.ta0to50", IdT, false, RM_AtArr(0, "TargetsAffected", 0, 50));
        RuntimeDriftCase(R, pool, s++, "TL41.abilityMultipliers.fm0to1", IdT, false, RM_AtArr(0, "FurtherMultiplier", 0, 1));
        RuntimeDriftCase(R, pool, s++, "TL41.abilityTargets.trigger0to1", IdT, false, RM_AtTrigger(0, 1));
        RuntimeDriftCase(R, pool, s++, "TL41.chosenAbility50to51", IdT, false, RM_ChosenAb(0, 51));
        RuntimeDriftCase(R, pool, s++, "TL41.index.Ca50to51", IdT, false, RM_Index(0, "Ca", 51));
        RuntimeDriftCase(R, pool, s++, "TL41.index.Trigger0to1", IdT, false, RM_Index(0, "Trigger", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.index.Pa0to1", IdT, false, RM_Index(0, "Pa", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.index.Ab0to1", IdT, false, RM_Index(0, "Ab", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.FriendlyUnits0to1", IdT, false, RM_Crit(0, 0, "FriendlyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.IncludeMinions0to1", IdT, false, RM_Crit(0, 0, "IncludeMinions", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.TargetsAffected0to50", IdT, false, RM_Crit(0, 0, "TargetsAffected", 50));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.KeywordFilter0to5", IdT, false, RM_Crit(0, 0, "KeywordFilter", 5));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.MaxTargets0to1", IdT, false, RM_Crit(0, 0, "MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.PlayerTurn-1to1", IdT, false, RM_Crit(0, 0, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.IncludeSpells0to1", IdT, false, RM_Crit(0, 0, "IncludeSpells", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.IncludeHero0to1", IdT, false, RM_Crit(0, 0, "IncludeHero", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.EnemyUnits0to1", IdT, false, RM_Crit(0, 0, "EnemyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.ChosenArmy0to10", IdT, false, RM_Crit(0, 0, "ChosenArmy", 10));
        RuntimeDriftCase(R, pool, s++, "TL41.crit.TraitsFilter0to1", IdT, false, RM_Crit(0, 0, "TraitsFilter", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.CostChangeMinus1toMinus2", IdT, false, RM_BuffField(true, "CostChange", -2));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.CostChangeMinus1toMinus3", IdT, false, RM_BuffField(true, "CostChange", -3));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.UntilEndOfTurn1to0", IdT, false, RM_BuffField(true, "UntilEndOfTurn", 0));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.BuffType2to1", IdT, false, RM_BuffField(true, "BuffType", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.PlayersAffected10to0", IdT, false, RM_BuffField(true, "PlayersAffected", 0));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.PlayersAffected10to20", IdT, false, RM_BuffField(true, "PlayersAffected", 20));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.LimitedUses0to1", IdT, false, RM_BuffField(true, "LimitedUses", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.NumberOfUses0to1", IdT, false, RM_BuffField(true, "NumberOfUses", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Extrinsic0to1", IdT, false, RM_BuffField(true, "Extrinsic", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.DoNotStack0to1", IdT, false, RM_BuffField(true, "DoNotStack", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.PermanentBuff0to1", IdT, false, RM_BuffField(true, "PermanentBuff", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.HealthChange0to3", IdT, false, RM_BuffField(true, "HealthChange", 3));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.RangeAttackChange0to1", IdT, false, RM_BuffField(true, "RangeAttackChange", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.TargetsAffected50to10", IdT, false, RM_BuffCrit(true, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.FriendlyUnits1to0", IdT, false, RM_BuffCrit(true, "FriendlyUnits", 0));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.IncludeMinions1to0", IdT, false, RM_BuffCrit(true, "IncludeMinions", 0));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.IncludeHero0to1", IdT, false, RM_BuffCrit(true, "IncludeHero", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.IncludeSpells0to1", IdT, false, RM_BuffCrit(true, "IncludeSpells", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.KeywordFilter5to0", IdT, false, RM_BuffCrit(true, "KeywordFilter", 0));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.KeywordFilter5to10", IdT, false, RM_BuffCrit(true, "KeywordFilter", 10));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.EnemyUnits0to1", IdT, false, RM_BuffCrit(true, "EnemyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.ExcludeRace0to1", IdT, false, RM_BuffCrit(true, "ExcludeRace", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.MaxTargets0to1", IdT, false, RM_BuffCrit(true, "MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.TraitsFilter0to1", IdT, false, RM_BuffCrit(true, "TraitsFilter", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.TargetSelectMethod0to1", IdT, false, RM_BuffCrit(true, "TargetSelectMethod", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.ExcludeTrait0to1", IdT, false, RM_BuffCrit(true, "ExcludeTrait", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.PlayerTurn-1to1", IdT, false, RM_BuffCrit(true, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.AttackFilter0to1", IdT, false, RM_BuffCrit(true, "AttackFilter", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.hand.Criteria.RarityFilter0to1", IdT, false, RM_BuffCrit(true, "RarityFilter", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.BuffType1to2", IdT, false, RM_BuffField(false, "BuffType", 2));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.HealthChange3to4", IdT, false, RM_BuffField(false, "HealthChange", 4));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.HealthChange3to0", IdT, false, RM_BuffField(false, "HealthChange", 0));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.RangeAttackChange0to2", IdT, false, RM_BuffField(false, "RangeAttackChange", 2));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.UntilPlayerTurnStart0to1", IdT, false, RM_BuffField(false, "UntilPlayerTurnStart", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.UntilEndOfTurn0to1", IdT, false, RM_BuffField(false, "UntilEndOfTurn", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.CostChange0toMinus1", IdT, false, RM_BuffField(false, "CostChange", -1));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.Trait0to350", IdT, false, RM_BuffField(false, "Trait", 350));
        RuntimeDriftCase(R, pool, s++, "TL41.dormant.Extrinsic0to1", IdT, false, RM_BuffField(false, "Extrinsic", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.buffs.extraRow", IdT, false, RM_BuffAppend(new CardDatabase.AbilityBuffSpec { Ab = 1, Lg = 0, BuffType = 1, MeleeAttackChange = 1 }));
        RuntimeDriftCase(R, pool, s++, "TL41.buffs.mapMissing", IdT, false, RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, s++, "TL41.buffs.onlyHandRowDropsDormant", IdT, false, RM_BuffDropDormantKeepHand());
        RuntimeDriftCase(R, pool, s++, "TL41.damage.Min0to1", IdT, false, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.damage.Max0to1", IdT, false, RM_Dmg(0, 0, "Max", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.damage.Type0to3", IdT, false, RM_Dmg(0, 0, "Type", 3));
        RuntimeDriftCase(R, pool, s++, "TL41.damage.ValueOptions0to90", IdT, false, RM_Dmg(0, 0, "ValueOptions", 90));
        RuntimeDriftCase(R, pool, s++, "TL41.heal.inject", IdT, false, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "TL41.mana.inject", IdT, false, RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, s++, "TL41.conditions.inject", IdT, false, RM_CondInject());
        RuntimeDriftCase(R, pool, s++, "TL41.summon.idsInjected", IdT, false, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "TL41.summon.isForEnemy0to1", IdT, false, RM_SummonFlag(0, "IsForEnemy", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.summon.createAtPos0to1", IdT, false, RM_SummonFlag(0, "CreateAtPos", 1));
        RuntimeDriftCase(R, pool, s++, "TL41.summon.keepEffects0to1", IdT, false, RM_SummonFlag(0, "KeepEffects", 1));
        // 正向对照：两行顺序互换仍是同一投影（闸按 (IsHandBuff, 全字段) 匹配，不靠数组下标）
        RuntimeDriftCase(R, pool, s++, "GOF37.buffs.rowOrderSwapped.stillOwned", IdG, true, RM_BuffSwapRows());
        RuntimeDriftCase(R, pool, s++, "TL41.buffs.rowOrderSwapped.stillOwned", IdT, true, RM_BuffSwapRows());
        ResetMine();
    }

    // 自然 PlayCard 在运行期/真值漂移时：v18 拒认（运行期记一次 Drift；truth 静默）→ Atom 零计数零记录零 Tagged 修正 → 旧正文路照常把牌打出去并产生旧费用修正
    static void NegNaturalFallback(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (1) GOF37 运行期 handBuff.CostChange −1→−2（truth 未动）→ Drift=1；旧路仍旧 lowercost
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 200); var card = Get(pool, IdG); var inst = ctx.NewInstance(card); var ash = ctx.NewInstance(Get(pool, "ASH62")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var tac = ctx.NewInstance(Get(pool, "ASH45"));
          foreach (var x in new[] { ash, lance, tac, inst }) ctx.Players[0].Hand.Add(x);
          int ri0 = ctx.RandomNumbersIndex; bool ok = false; string err = null; int code = -99;
          Action undo = null;
          try { undo = RM_BuffField(true, "CostChange", -2)(card); code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx); }
          catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
          finally { if (undo != null) undo(); }
          bool ownsBack = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
          int atomLogs = CountLog(ctx, 0, "原子引擎["); int tagged = CountTaggedMods(ctx); int legacyMods = 0; for (int i = 0; i < ctx.CostMods.Count; i++) if (ctx.CostMods[i] != null && !IsOurTag(ctx.CostMods[i].Tag)) legacyMods++;
          R.Ok(err == null && code == RuleCodes.OK && ctx.Players[0].Energy == 17 && ctx.Players[0].Discard.Count == 1 && ReferenceEquals(ctx.Players[0].Discard[0], inst) && Drift == 1 && Exec == 0 && Steps == 0 && Declined == 0 && Casts == 0 && Pinned == 0 && CountOursRecords(ctx, 0) == 0 && tagged == 0 && legacyMods > 0 && atomLogs == 0 && ctx.RandomNumbersIndex == ri0 && ownsBack && Mhb == 0,
              "neg.runtimeFallback.GOF37.costRowMutated.naturalPlayCard.drift1.atomZeroLegacyRunsPlaysCard", "err=" + (err ?? "-") + " code=" + code + " energy=" + ctx.Players[0].Energy + " discard=" + ctx.Players[0].Discard.Count + " drift=" + Drift + " " + Counters() + " taggedMods=" + tagged + " legacyMods=" + legacyMods + " atomLogs=" + atomLogs + " restored=" + ownsBack + " " + Tail(ctx, 0, 4)); }
        ResetMine();
        // (2) TL41 运行期 handBuff.criteria.keywordFilter 5→10 → Drift=1；旧路 lowercost
        { var ctx = Ctx(pool, SeedBase + 201); var card = Get(pool, IdT); var inst = ctx.NewInstance(card); var ash = ctx.NewInstance(Get(pool, "ASH62")); var inf1 = ctx.NewInstance(Get(pool, "AM4")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var tac = ctx.NewInstance(Get(pool, "ASH45"));
          foreach (var x in new[] { ash, inf1, lance, tac, inst }) ctx.Players[0].Hand.Add(x);
          int ri0 = ctx.RandomNumbersIndex; string err = null; int code = -99; Action undo = null;
          try { undo = RM_BuffCrit(true, "KeywordFilter", 10)(card); code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx); }
          catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
          finally { if (undo != null) undo(); }
          bool ownsBack = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
          int atomLogs = CountLog(ctx, 0, "原子引擎["); int tagged = CountTaggedMods(ctx); int legacyMods = 0; for (int i = 0; i < ctx.CostMods.Count; i++) if (ctx.CostMods[i] != null && !IsOurTag(ctx.CostMods[i].Tag)) legacyMods++;
          R.Ok(err == null && code == RuleCodes.OK && ctx.Players[0].Energy == 17 && ctx.Players[0].Discard.Count == 1 && ReferenceEquals(ctx.Players[0].Discard[0], inst) && Drift == 1 && Exec == 0 && Steps == 0 && Declined == 0 && Casts == 0 && Pinned == 0 && CountOursRecords(ctx, 0) == 0 && tagged == 0 && legacyMods > 0 && atomLogs == 0 && ctx.RandomNumbersIndex == ri0 && ownsBack && Mhb == 0,
              "neg.runtimeFallback.TL41.handCriteriaMutated.naturalPlayCard.drift1.atomZeroLegacyRunsPlaysCard", "err=" + (err ?? "-") + " code=" + code + " energy=" + ctx.Players[0].Energy + " discard=" + ctx.Players[0].Discard.Count + " drift=" + Drift + " " + Counters() + " taggedMods=" + tagged + " legacyMods=" + legacyMods + " atomLogs=" + atomLogs + " restored=" + ownsBack); }
        ResetMine();
        // (3) GOF37 truth costChange −1→−2（整卡 canon 漂移，静默零 Drift）→ 旧路照常打出
        { var ctx = Ctx(pool, SeedBase + 202); var card = Get(pool, IdG); var inst = ctx.NewInstance(card); var ash = ctx.NewInstance(Get(pool, "ASH62")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var tac = ctx.NewInstance(Get(pool, "ASH45")); var tc = CardAbilitiesTruth.Find(IdG);
          foreach (var x in new[] { ash, lance, tac, inst }) ctx.Players[0].Hand.Add(x);
          int ri0 = ctx.RandomNumbersIndex; string err = null; int code = -99; Action undo = null;
          try { var o = tc.abilities[0].logic[0].handBuff.cardEffect.costChange; tc.abilities[0].logic[0].handBuff.cardEffect.costChange = -2; undo = delegate { tc.abilities[0].logic[0].handBuff.cardEffect.costChange = o; }; code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx); }
          catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
          finally { if (undo != null) undo(); }
          bool ownsBack = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
          int atomLogs = CountLog(ctx, 0, "原子引擎["); int tagged = CountTaggedMods(ctx); int legacyMods = 0; for (int i = 0; i < ctx.CostMods.Count; i++) if (ctx.CostMods[i] != null && !IsOurTag(ctx.CostMods[i].Tag)) legacyMods++;
          R.Ok(err == null && code == RuleCodes.OK && ctx.Players[0].Energy == 17 && ctx.Players[0].Discard.Count == 1 && ReferenceEquals(ctx.Players[0].Discard[0], inst) && Drift == 0 && Exec == 0 && Steps == 0 && Declined == 0 && Casts == 0 && Pinned == 0 && CountOursRecords(ctx, 0) == 0 && tagged == 0 && legacyMods > 0 && atomLogs == 0 && ctx.RandomNumbersIndex == ri0 && ownsBack && Mhb == 0,
              "neg.truthFallback.GOF37.costChangeMutated.naturalPlayCard.silentZeroDrift.atomZeroLegacyRunsPlaysCard", "err=" + (err ?? "-") + " code=" + code + " energy=" + ctx.Players[0].Energy + " discard=" + ctx.Players[0].Discard.Count + " drift=" + Drift + " " + Counters() + " taggedMods=" + tagged + " legacyMods=" + legacyMods + " atomLogs=" + atomLogs + " restored=" + ownsBack); }
        ResetMine();
        // (4) TL41 truth handBuff.playersAffected 10→0（canon 漂移，静默零 Drift）→ 旧路照常打出
        { var ctx = Ctx(pool, SeedBase + 203); var card = Get(pool, IdT); var inst = ctx.NewInstance(card); var ash = ctx.NewInstance(Get(pool, "ASH62")); var inf1 = ctx.NewInstance(Get(pool, "AM4")); var lance = ctx.NewInstance(Get(pool, "ASH81")); var tac = ctx.NewInstance(Get(pool, "ASH45")); var tc = CardAbilitiesTruth.Find(IdT);
          foreach (var x in new[] { ash, inf1, lance, tac, inst }) ctx.Players[0].Hand.Add(x);
          int ri0 = ctx.RandomNumbersIndex; string err = null; int code = -99; Action undo = null;
          try { var o = tc.abilities[0].logic[0].handBuff.playersAffected; tc.abilities[0].logic[0].handBuff.playersAffected = 0; undo = delegate { tc.abilities[0].logic[0].handBuff.playersAffected = o; }; code = RuleCore.PlayCard(ctx, 0, HandIndex(ctx, 0, inst), -1, null); RuleCore.PumpActionQueues(ctx); }
          catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
          finally { if (undo != null) undo(); }
          bool ownsBack = RuleCore.StructuredAtomOwnsCostReduceTacticForTest(card);
          int atomLogs = CountLog(ctx, 0, "原子引擎["); int tagged = CountTaggedMods(ctx); int legacyMods = 0; for (int i = 0; i < ctx.CostMods.Count; i++) if (ctx.CostMods[i] != null && !IsOurTag(ctx.CostMods[i].Tag)) legacyMods++;
          R.Ok(err == null && code == RuleCodes.OK && ctx.Players[0].Energy == 17 && ctx.Players[0].Discard.Count == 1 && ReferenceEquals(ctx.Players[0].Discard[0], inst) && Drift == 0 && Exec == 0 && Steps == 0 && Declined == 0 && Casts == 0 && Pinned == 0 && CountOursRecords(ctx, 0) == 0 && tagged == 0 && legacyMods > 0 && atomLogs == 0 && ctx.RandomNumbersIndex == ri0 && ownsBack && Mhb == 0,
              "neg.truthFallback.TL41.handPaMutated.naturalPlayCard.silentZeroDrift.atomZeroLegacyRunsPlaysCard", "err=" + (err ?? "-") + " code=" + code + " energy=" + ctx.Players[0].Energy + " discard=" + ctx.Players[0].Discard.Count + " drift=" + Drift + " " + Counters() + " taggedMods=" + tagged + " legacyMods=" + legacyMods + " atomLogs=" + atomLogs + " restored=" + ownsBack); }
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null, "host.reflection.mutators.ready", "buffs=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate
            {
                PosGof37Natural(R, pool); PosTl41Natural(R, pool); PosGof37DrawPayExpire(R, pool); PosTl41DrawPayNonTargetExpire(R, pool);
                PosGof37StacksTwiceUnlimited(R, pool); PosTl41StacksTwice(R, pool); PosGof37ZeroEligibleRecordStillRegisters(R, pool); PosGof37NonMatchingPlayDoesNotConsume(R, pool);
            });
            R.Section("EDGE", delegate { EdgeSynapseAndDirectEntrances(R, pool); EdgeReuseExistingCleanupPrimitives(R, pool); EdgeGof37OwnerOperatorLite(R, pool); });
            R.Section("NEG", delegate { NegTruthDrift(R, pool); NegRuntimeDrift(R, pool); NegNaturalFallback(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
