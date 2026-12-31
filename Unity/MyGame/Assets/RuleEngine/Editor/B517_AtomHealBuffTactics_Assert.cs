// B517_AtomHealBuffTactics_Assert.cs — 会话503 · 原子引擎 v21：独立 lane `tactic_body_heal_and_buff`（owner `atom_heal_buff_tactics`）
//   SOR41 Conviction of Faith（可见 Sororitas 战术 3费 · trigger0 两行：ca20 ta10 友方H/M 固定治2 → ca30 同表 bt1 Armour+2 untilPlayerTurnStart）
//   SAU54 Conquering Tyrant（可见 Sautekh 战术 6费 · trigger0 两行：ca20 ta120 施放方督军固定治5 → ca30 ta120 bt1 melee+2 永久；lg1 休眠 heal{4,4} 不施放）
//   GOF42 Da Irongob（可见 Goff 战术 4费 · trigger0 两行：ca30 ta120 bt3 trait930 concussive untilPlayerTurnStart → ca20 ta120 固定治5；lg1 休眠 buff{bt1 trait930 armour+5} 不施加）
//   7831725387c8a774dbdf5b6492d928e0 Nexus of Devotion（隐藏 Genestealers 战术 2费 · 静态 ephemeral(5) · 引擎 cards_engine.json 真 CardDef 行；trigger0 两行：ca20 ta10 固定治1 → ca30 同表 bt1 melee+1/ranged+1 untilEndOfTurn）
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard 自然打出（非点定战术 chosen=null；EDGE 的 dead/empty/Synapse 用既有 ForTest 入口直调同一原子分派）。
// 计数：全部独立于旧 `_atomKit`/v6/v7/v15/旧 owner；每段同时断言旧计数 delta 恒 0。fired=hits=实际回血>0 目标数 + Stat 成功目标数 + Trait 成功目标数。
// 仅 Editor/ownerprobe L1 实现级自测；不是原版动态对拍、不是批验收。0 RNG / 0 新存储 / 不改旧 v1–v20 断言。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B517_AtomHealBuffTactics_Assert
{
    const string Tag = "B517ATOMHBT";
    const int SeedBase = 517000;
    const string Lane = "tactic_body_heal_and_buff";
    const string IdS = "SOR41";
    const string IdA = "SAU54";
    const string IdG = "GOF42";
    const string IdN = "7831725387c8a774dbdf5b6492d928e0";
    static readonly string[] Ids = { IdS, IdA, IdG, IdN };

    // ── 计数访问器 ────────────────────────────────────────────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomHealBuffRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomHealBuffStepsForTest; } }
    static int Hits { get { return RuleCore.StructuredAtomHealBuffHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomHealBuffDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomHealBuffDriftForTest; } }
    static int Heals { get { return RuleCore.StructuredAtomHealBuffHealsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomHealBuffHealActualForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomHealBuffStatHitsForTest; } }
    static int TraitHits { get { return RuleCore.StructuredAtomHealBuffTraitHitsForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest(); RuleCore.ResetStructuredAtomHealBuffForTest(); }

    sealed class Kit { public int Runs, Steps, Hits, Declined, Drift, Heals, HealActual, StatHits, TraitHits, OE, OA, OS, OB, OStep, OD, ODr, V15c, V15a, Ecc, Eca; }
    static Kit Now()
    {
        return new Kit
        {
            Runs = Runs, Steps = Steps, Hits = Hits, Declined = Declined, Drift = Drift, Heals = Heals, HealActual = HealActual, StatHits = StatHits, TraitHits = TraitHits,
            OE = RuleCore.StructuredAtomExecutionsForTest, OA = RuleCore.StructuredAtomAppliedForTest, OS = RuleCore.StructuredAtomStunnedForTest, OB = RuleCore.StructuredAtomBuffedForTest,
            OStep = RuleCore.StructuredAtomStepsForTest, OD = RuleCore.StructuredAtomDeclinedForTest, ODr = RuleCore.StructuredAtomDriftRejectsForTest,
            V15c = RuleCore.StructuredAtomHealFixedCallsForTest, V15a = RuleCore.StructuredAtomHealFixedActualForTest, Ecc = RuleCore.StructuredAtomEcHealCallsForTest, Eca = RuleCore.StructuredAtomEcHealActualForTest,
        };
    }
    static bool OldSame(Kit a, Kit b) { return a.OE == b.OE && a.OA == b.OA && a.OS == b.OS && a.OB == b.OB && a.OStep == b.OStep && a.OD == b.OD && a.ODr == b.ODr && a.V15c == b.V15c && a.V15a == b.V15a && a.Ecc == b.Ecc && a.Eca == b.Eca; }
    static bool OldZero(Kit a) { return a.OE == 0 && a.OA == 0 && a.OS == 0 && a.OB == 0 && a.OStep == 0 && a.OD == 0 && a.ODr == 0 && a.V15c == 0 && a.V15a == 0 && a.Ecc == 0 && a.Eca == 0; }
    static bool MineZero(Kit a) { return a.Runs == 0 && a.Steps == 0 && a.Hits == 0 && a.Declined == 0 && a.Drift == 0 && a.Heals == 0 && a.HealActual == 0 && a.StatHits == 0 && a.TraitHits == 0; }
    static bool AllZero(Kit a) { return MineZero(a) && OldZero(a); }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " hits" + Signed(a.Hits - b.Hits) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " heals" + Signed(a.Heals - b.Heals) + " actual" + Signed(a.HealActual - b.HealActual) + " statHits" + Signed(a.StatHits - b.StatHits) + " traitHits" + Signed(a.TraitHits - b.TraitHits); }
    static string OldDelta(Kit b, Kit a) { return "old[exec" + Signed(a.OE - b.OE) + " applied" + Signed(a.OA - b.OA) + " stunned" + Signed(a.OS - b.OS) + " buffed" + Signed(a.OB - b.OB) + " steps" + Signed(a.OStep - b.OStep) + " declined" + Signed(a.OD - b.OD) + " drift" + Signed(a.ODr - b.ODr) + " v15calls" + Signed(a.V15c - b.V15c) + " v15actual" + Signed(a.V15a - b.V15a) + " ecCalls" + Signed(a.Ecc - b.Ecc) + " ecActual" + Signed(a.Eca - b.Eca) + "]"; }
    static string KD(Kit b, Kit a) { return KitDelta(b, a) + " " + OldDelta(b, a); }
    /// <summary>本 lane 一次/多次执行相对基线的完整计数增量：本 lane 逐项 == 期望，旧 kit/v15/EC 逐项 delta 0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int hits, int declined, int heals, int actual, int stat, int trait)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.Hits - b.Hits == hits && a.Declined - b.Declined == declined && a.Heals - b.Heals == heals && a.HealActual - b.HealActual == actual
            && a.StatHits - b.StatHits == stat && a.TraitHits - b.TraitHits == trait && a.Drift - b.Drift == 0 && OldSame(a, b);
    }
    static bool DriftOnly(Kit b, Kit a) { return a.Drift - b.Drift == 1 && a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b); }

    // ── 夹具 ────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B517_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Prey(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 1, hp, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B517_HERO0") }, new List<CardDef> { Hero("B517_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0; return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int side, int idx, CardDef card)
    {
        if (ctx == null || card == null) return null;
        int slot = BoardSlots.SlotOf(side, idx);
        if (!BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    /// <summary>真手牌自然打出战术（targeted=0 ⇒ 不点定；chosen 透传 null；扣能量/进弃牌/泵队列全走 RuleCore.PlayCard 生产链）。</summary>
    static int PlayTacticHand(BattleContext ctx, CardDef card, UnitState chosen = null)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out _, chosen); RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" tr=").Append(TraitCount(u)).Append(" kw[");
        foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(',');
        sb.Append(']'); return sb.ToString();
    }
    static string World(BattleContext ctx, UnitState h0, UnitState a, UnitState e)
    {
        return Stats(h0) + " || " + Stats(a) + " || " + Stats(e) + " || " + Stats(ctx.Players[1].Warlord) + " || p0[hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count + " energy=" + ctx.Players[0].Energy + "] p1[hand=" + ctx.Players[1].Hand.Count + " energy=" + ctx.Players[1].Energy + "]";
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static int RecCountT(UnitState u, string key, int timingBits)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) n++; }
        return n;
    }
    static UnitState.TraitEffectRecord RecT(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.TimingBits == timingBits && r.BuffType == UnitState.BuffTypeAddTrait) return r; }
        return null;
    }
    static bool RecOkT(UnitState u, string key, int value, int timingBits)
    {
        var r = RecT(u, key, timingBits);
        return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == timingBits && r.StructuredW2 && !r.Extrinsic && !r.Permanent && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
    }
    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder(); var list = u.TraitEffects;
        if (list != null) for (int i = 0; i < list.Count; i++) { var r = list[i]; if (r == null) continue; sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append('@').Append(r.TimingBits).Append(r.Extrinsic ? "X" : "").Append(r.StructuredW2 ? "W" : "").Append(';'); }
        var tb = new StringBuilder();
        if (u.TempBuffs != null) for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b == null) continue; tb.Append(b.IsKeyword ? "K:" : "N:").Append(b.Name).Append('=').Append(b.Value).Append("@o").Append(b.Owner).Append("/t").Append(b.TargetOwner).Append(b.UntilMyNextTurn ? "/mynext" : "").Append(b.UntilOpponentNextTurn ? "/oppnext" : "").Append(b.TraitRec != null ? "/rec" : "").Append(';'); }
        return "recs[" + sb + "] temp" + TempCount(u) + "[" + tb + "]";
    }
    /// <summary>TempBuff 逐格：IsKeyword / Name / Value / Owner=TargetOwner=owner / UntilMyNextTurn / UntilOpponentNextTurn=false / 非 Permanent / TraitRec 有无。</summary>
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword == isKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && (b.TraitRec != null) == wantTraitRec) return true;
        }
        return false;
    }
    static int HealEventCount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n++; } return n; }
    static int HealEventAmount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n += e.Amount; } return n; }
    static string HealEventsText(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) sb.Append("[p").Append(e.Player).Append(" slot").Append(e.Slot).Append(" inst=").Append(e.InstanceId).Append(" card=").Append(e.CardId).Append(" amt=").Append(e.Amount).Append("]"); }
        return sb.ToString();
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int i) { return i >= 0 && i < ctx.Events.Count ? (ctx.Events[i] ?? "") : ""; }
    static string Tail(BattleContext ctx, int from, int max = 14) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 300) s = s.Substring(0, 300); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool Empty(RuleCore.AtomHealBuffSnapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // ==================================================================================================
    //  DATA：全池精确认领面、旧 v1–v20 快照/谓词不被抢、邻形未收、绑定表不扩、审计快照逐格
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy") == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest("stimulation") == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("cruelty") == 720,
            "data.bindings.rallyStillUnboundOldSixUnchanged", "rally=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("rally"));
        foreach (var id in Ids)
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsHealBuffTacticForTest(c);
            var snap = RuleCore.StructuredAtomHealBuffSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data." + id + ".ownedByV21Only.snapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " " + KD(Now(), Now()));
            R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)), "data." + id + ".genericV1toV5SnapshotFrozenEmpty", "generic=" + RuleCore.StructuredAtomSnapshotForTest(c).Length);
            R.Ok(Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)),
                "data." + id + ".oldLaneSpecificSnapshotsEmpty", "v6/v7/v8/v12/v13/v14/v15 empty");
            bool anyOld = RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)
                || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsTacticBodyForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
                || RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) || RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) || RuleCore.StructuredAtomOwnsHealFixedForTest(c)
                || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ecstasy") || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "stimulation") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "artifice") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "strike") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "codex")
                || RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) || RuleCore.StructuredAtomOwnsControlStunForTest(c) || RuleCore.StructuredAtomOwnsCodex145ForTest(c);
            R.Ok(!anyOld, "data." + id + ".oldV1toV20PredicatesAllReject", "old lane predicate claimed v21 card " + KD(Now(), Now()));
            R.Ok(RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".keywordChannelNull", "kw=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
        }
        // 全池精确认领集合（只认事实表四卡，不认卡号前缀）
        int laneCount = 0; var laneIds = new List<string>();
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(pool[i])) { laneCount++; laneIds.Add(pool[i].Id); }
        laneIds.Sort(StringComparer.Ordinal); var expIds = new List<string>(Ids); expIds.Sort(StringComparer.Ordinal);
        R.Ok(laneCount == 4 && string.Join(",", laneIds.ToArray()) == string.Join(",", expIds.ToArray()), "data.pool.exactClaimSet.onlySOR41_SAU54_GOF42_Nexus", "n=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()));
        R.Ok(AllZero(Now()), "data.scan.noCountersNoDrift", KD(Now(), Now()));
        // 邻形 / 其它卡：不是本 lane（未开工 other heal/buff 兄弟档、v15/v20 旧卡、旧 owner 卡）
        string[] neighbors = { "AM48", "EC19", "TL43", "TL40", "DA41", "ASH50", "UM63", "UM29", "UM68", "SW60", "DA5", "GOF80", "GOF18", "6e6d14006d8e9514b83a6c99e572081c", "UM3", "UM26", "UM29", "UM96", "GOF31", "ASH73", "SAU52", "TAU43", "DA50", "AM70", "EC21", "EC18", "AM14", "TAU12", "TL27", "SAU47" };
        int stolen = 0; var stolenIds = new List<string>();
        for (int i = 0; i < neighbors.Length; i++) { var c = Get(pool, neighbors[i]); if (c != null && (RuleCore.StructuredAtomOwnsHealBuffTacticForTest(c) || !Empty(RuleCore.StructuredAtomHealBuffSnapshotForTest(c)))) { stolen++; stolenIds.Add(neighbors[i]); } }
        R.Ok(stolen == 0, "data.neighborsAndOtherCards.notClaimedByV21", "stolen=" + string.Join(",", stolenIds.ToArray()));
        R.Ok(!RuleCore.StructuredAtomOwnsHealBuffTacticForTest(null) && Empty(RuleCore.StructuredAtomHealBuffSnapshotForTest(null)), "data.nullCard.rejected", "ok");
        R.Ok(AllZero(Now()), "data.neighbors.noCountersNoDrift", KD(Now(), Now()));
        // 旧 owner 抽查仍在原位（本 lane 不改旧 owner）
        var am70 = Get(pool, "AM70"); var tau12 = Get(pool, "TAU12"); var tl27 = Get(pool, "TL27"); var ec18 = Get(pool, "EC18"); var ec24 = Get(pool, "EC24"); var sau47 = Get(pool, "SAU47"); var am14 = Get(pool, "AM14"); var gof18 = Get(pool, "GOF18"); var um3 = Get(pool, "UM3");
        R.Ok(am70 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(am70, "rally") && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(am70), "data.old.AM70.stillOldDamageHeal.notV21", "AM70");
        R.Ok(tau12 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(tau12) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(tau12) && tl27 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(tl27) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(tl27), "data.old.TAU12_TL27.v13StillOwns.notV21", "TAU12/TL27");
        R.Ok(sau47 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(sau47) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(sau47), "data.old.SAU47.v13StillOwns.notV21", "SAU47");
        R.Ok(ec18 != null && RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(ec18) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(ec18) && ec24 != null && RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(ec24) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(ec24), "data.old.EC18_EC24.v14StillOwns.notV21", "EC18/EC24");
        R.Ok(am14 != null && RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(am14) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(am14), "data.old.AM14.v12StillOwns.notV21", "AM14");
        R.Ok(gof18 != null && RuleCore.StructuredAtomOwnsHealFixedForTest(gof18) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(gof18), "data.old.GOF18.v15StillOwns.notV21", "GOF18");
        R.Ok(um3 != null && RuleCore.StructuredAtomOwnsCodex145ForTest(um3) && !RuleCore.StructuredAtomOwnsHealBuffTacticForTest(um3), "data.old.UM3.v20StillOwns.notV21", "UM3");
        // 审计快照逐卡逐格
        var sS = RuleCore.StructuredAtomHealBuffSnapshotForTest(Get(pool, IdS))[0];
        R.Ok(sS.CardId == IdS && sS.Name == "Conviction of Faith" && sS.Lane == Lane && sS.CardType == 20 && sS.Targeted == 0 && sS.MaxTargets == 0 && sS.HasActiveAbility == 0 && sS.HasAlternativeAbility == 0 && sS.TraitsCanon == "" && sS.Keyword == 0,
            "data.SOR41.snapshot.header", "id=" + sS.CardId + " lane=" + sS.Lane + " traits=[" + sS.TraitsCanon + "]");
        R.Ok(ArrS(sS.StepKinds) == "Heal/AddStats" && ArrS(sS.StepTargetShapes) == "ta10_friendly_hero_minions/ta10_friendly_hero_minions" && Arr(sS.StepCa) == "20/30" && Arr(sS.StepAmount) == "2/0"
            && Arr(sS.StepMelee) == "0/0" && Arr(sS.StepRanged) == "0/0" && Arr(sS.StepArmour) == "0/2" && Arr(sS.StepHealth) == "0/0" && Arr(sS.StepTraits) == "0/0" && Arr(sS.StepTraitValues) == "0/0" && Arr(sS.StepExpiry) == "0/2"
            && Arr(sS.StepDormantHeal) == "0/0" && Arr(sS.StepDormantBuffArmour) == "0/0" && Arr(sS.StepDormantBuffTrait) == "0/0",
            "data.SOR41.snapshot.heal2ta10_then_armour2PTS_ta10", "kinds=" + ArrS(sS.StepKinds) + " shapes=" + ArrS(sS.StepTargetShapes) + " ca=" + Arr(sS.StepCa) + " amt=" + Arr(sS.StepAmount) + " arm=" + Arr(sS.StepArmour) + " exp=" + Arr(sS.StepExpiry));
        var sA = RuleCore.StructuredAtomHealBuffSnapshotForTest(Get(pool, IdA))[0];
        R.Ok(sA.CardId == IdA && sA.Name == "Conquering Tyrant" && sA.Lane == Lane && sA.CardType == 20 && sA.Targeted == 0 && sA.HasActiveAbility == 0 && sA.HasAlternativeAbility == 0 && sA.TraitsCanon == "" && sA.Keyword == 0,
            "data.SAU54.snapshot.header", "id=" + sA.CardId + " lane=" + sA.Lane + " traits=[" + sA.TraitsCanon + "]");
        R.Ok(ArrS(sA.StepKinds) == "Heal/AddStats" && ArrS(sA.StepTargetShapes) == "ta120_caster_hero/ta120_caster_hero" && Arr(sA.StepCa) == "20/30" && Arr(sA.StepAmount) == "5/0"
            && Arr(sA.StepMelee) == "0/2" && Arr(sA.StepRanged) == "0/0" && Arr(sA.StepArmour) == "0/0" && Arr(sA.StepHealth) == "0/0" && Arr(sA.StepTraits) == "0/0" && Arr(sA.StepTraitValues) == "0/0" && Arr(sA.StepExpiry) == "0/0"
            && Arr(sA.StepDormantHeal) == "0/4" && Arr(sA.StepDormantBuffArmour) == "0/0" && Arr(sA.StepDormantBuffTrait) == "0/0",
            "data.SAU54.snapshot.heal5ta120_then_melee2Permanent_ta120.dormantHeal4Pinned", "kinds=" + ArrS(sA.StepKinds) + " shapes=" + ArrS(sA.StepTargetShapes) + " ca=" + Arr(sA.StepCa) + " amt=" + Arr(sA.StepAmount) + " melee=" + Arr(sA.StepMelee) + " exp=" + Arr(sA.StepExpiry) + " dormantHeal=" + Arr(sA.StepDormantHeal));
        var sG = RuleCore.StructuredAtomHealBuffSnapshotForTest(Get(pool, IdG))[0];
        R.Ok(sG.CardId == IdG && sG.Name == "Da Irongob" && sG.Lane == Lane && sG.CardType == 20 && sG.Targeted == 0 && sG.HasActiveAbility == 0 && sG.HasAlternativeAbility == 0 && sG.TraitsCanon == "" && sG.Keyword == 0,
            "data.GOF42.snapshot.header", "id=" + sG.CardId + " lane=" + sG.Lane + " traits=[" + sG.TraitsCanon + "]");
        R.Ok(ArrS(sG.StepKinds) == "AddTrait/Heal" && ArrS(sG.StepTargetShapes) == "ta120_caster_hero/ta120_caster_hero" && Arr(sG.StepCa) == "30/20" && Arr(sG.StepAmount) == "0/5"
            && Arr(sG.StepMelee) == "0/0" && Arr(sG.StepRanged) == "0/0" && Arr(sG.StepArmour) == "0/0" && Arr(sG.StepHealth) == "0/0" && Arr(sG.StepTraits) == "930/0" && Arr(sG.StepTraitValues) == "0/0" && Arr(sG.StepExpiry) == "2/0"
            && Arr(sG.StepDormantHeal) == "0/0" && Arr(sG.StepDormantBuffArmour) == "0/5" && Arr(sG.StepDormantBuffTrait) == "0/930",
            "data.GOF42.snapshot.concussive930PTS_ta120_then_heal5ta120.dormantBuffArmour5Trait930Pinned", "kinds=" + ArrS(sG.StepKinds) + " shapes=" + ArrS(sG.StepTargetShapes) + " ca=" + Arr(sG.StepCa) + " trait=" + Arr(sG.StepTraits) + " exp=" + Arr(sG.StepExpiry) + " dBuff=" + Arr(sG.StepDormantBuffArmour) + "/" + Arr(sG.StepDormantBuffTrait));
        var sN = RuleCore.StructuredAtomHealBuffSnapshotForTest(Get(pool, IdN))[0];
        R.Ok(sN.CardId == IdN && sN.Name == "Nexus of Devotion" && sN.Lane == Lane && sN.CardType == 20 && sN.Targeted == 0 && sN.HasActiveAbility == 0 && sN.HasAlternativeAbility == 0 && sN.TraitsCanon == "ephemeral:5:0" && sN.Keyword == 0,
            "data.Nexus.snapshot.header.hiddenEngineCardWithEphemeralTrait", "id=" + sN.CardId + " lane=" + sN.Lane + " traits=[" + sN.TraitsCanon + "]");
        R.Ok(ArrS(sN.StepKinds) == "Heal/AddStats" && ArrS(sN.StepTargetShapes) == "ta10_friendly_hero_minions/ta10_friendly_hero_minions" && Arr(sN.StepCa) == "20/30" && Arr(sN.StepAmount) == "1/0"
            && Arr(sN.StepMelee) == "0/1" && Arr(sN.StepRanged) == "0/1" && Arr(sN.StepArmour) == "0/0" && Arr(sN.StepHealth) == "0/0" && Arr(sN.StepTraits) == "0/0" && Arr(sN.StepTraitValues) == "0/0" && Arr(sN.StepExpiry) == "0/1"
            && Arr(sN.StepDormantHeal) == "0/0" && Arr(sN.StepDormantBuffArmour) == "0/0" && Arr(sN.StepDormantBuffTrait) == "0/0",
            "data.Nexus.snapshot.heal1ta10_then_melee1ranged1EOT_ta10", "kinds=" + ArrS(sN.StepKinds) + " shapes=" + ArrS(sN.StepTargetShapes) + " ca=" + Arr(sN.StepCa) + " amt=" + Arr(sN.StepAmount) + " melee=" + Arr(sN.StepMelee) + " rged=" + Arr(sN.StepRanged) + " exp=" + Arr(sN.StepExpiry));
        // 整卡 canon 串 = 规则卡机读产出（事实表逐字；含兄弟行/休眠键）
        R.Ok(sS.AbilityCanons.Length == 1 && sS.AbilityCanons[0] == null && sS.LogicCanons.Length == 1 && sS.LogicCanons[0].Length == 2
            && sS.LogicCanons[0][0] == "chosenAbility=20;heal=maxValue=2;minValue=2;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10"
            && sS.LogicCanons[0][1] == "buff=armourChange=2;buffType=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10", "data.SOR41.canon.wholeCard2Rows", ArrS(sS.LogicCanons[0]));
        R.Ok(sA.LogicCanons.Length == 1 && sA.LogicCanons[0].Length == 2
            && sA.LogicCanons[0][0] == "chosenAbility=20;heal=maxValue=5;minValue=5;targetCriteria=targetsAffected=120"
            && sA.LogicCanons[0][1] == "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;heal=maxValue=4;minValue=4;targetCriteria=targetsAffected=120", "data.SAU54.canon.wholeCard2RowsInclDormantHeal4", ArrS(sA.LogicCanons[0]));
        R.Ok(sG.LogicCanons.Length == 1 && sG.LogicCanons[0].Length == 2
            && sG.LogicCanons[0][0] == "buff=buffType=3;trait=930;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=120"
            && sG.LogicCanons[0][1] == "buff=armourChange=5;buffType=1;trait=930;chosenAbility=20;heal=maxValue=5;minValue=5;targetCriteria=targetsAffected=120", "data.GOF42.canon.wholeCard2RowsInclDormantBuff", ArrS(sG.LogicCanons[0]));
        R.Ok(sN.LogicCanons.Length == 1 && sN.LogicCanons[0].Length == 2
            && sN.LogicCanons[0][0] == "chosenAbility=20;heal=maxValue=1;minValue=1;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10"
            && sN.LogicCanons[0][1] == "buff=buffType=1;meleeAttackChange=1;rangeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10", "data.Nexus.canon.wholeCard2Rows", ArrS(sN.LogicCanons[0]));
        // 运行期投影正向栅：ableHeal 只落 ca20 行（SAU54 休眠 heal 运行期不落行）；buff 行数 GOF42=2（含休眠）其余=1
        R.Ok(Get(pool, IdS).AbilityHealAt(0, 0) != null && Get(pool, IdS).AbilityHealAt(0, 1) == null, "data.runtimeHeal.SOR41.onlyLg0", "runtime heal rows as expected");
        R.Ok(Get(pool, IdA).AbilityHealAt(0, 0) != null && Get(pool, IdA).AbilityHealAt(0, 1) == null, "data.runtimeHeal.SAU54.onlyLg0.dormantHealOnCa30NotProjected", "runtime heal rows as expected");
        R.Ok(Get(pool, IdG).AbilityHealAt(0, 0) == null && Get(pool, IdG).AbilityHealAt(0, 1) != null, "data.runtimeHeal.GOF42.onlyLg1", "runtime heal rows as expected");
        R.Ok(Get(pool, IdN).AbilityHealAt(0, 0) != null && Get(pool, IdN).AbilityHealAt(0, 1) == null, "data.runtimeHeal.Nexus.onlyLg0", "runtime heal rows as expected");
        var bS = CardDatabase.AbilityBuffsOf(Get(pool, IdS)); var bA = CardDatabase.AbilityBuffsOf(Get(pool, IdA)); var bG = CardDatabase.AbilityBuffsOf(Get(pool, IdG)); var bN = CardDatabase.AbilityBuffsOf(Get(pool, IdN));
        R.Ok(bS != null && bS.Count == 1 && bG != null && bG.Count == 2 && bA != null && bA.Count == 1 && bN != null && bN.Count == 1, "data.runtimeBuffs.counts.SOR41=1_SAU54=1_GOF42=2_Nexus=1", "S=" + (bS == null ? -1 : bS.Count) + " A=" + (bA == null ? -1 : bA.Count) + " G=" + (bG == null ? -1 : bG.Count) + " N=" + (bN == null ? -1 : bN.Count));
        R.Ok(bG != null && bG.Count == 2 && bG[1].Ab == 0 && bG[1].Lg == 1 && bG[1].BuffType == 1 && bG[1].ArmourChange == 5 && bG[1].Trait == 930 && bG[1].IsHandBuff == false, "data.runtimeBuffs.GOF42.lg1dormantRowPinnedArmour5Trait930", bG == null || bG.Count < 2 ? "missing" : ("row1 ab=" + bG[1].Ab + " lg=" + bG[1].Lg + " bt=" + bG[1].BuffType + " arm=" + bG[1].ArmourChange + " trait=" + bG[1].Trait));
        R.Ok(AllZero(Now()), "data.snapshotScans.noCountersNoDrift", KD(Now(), Now()));
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard（四卡全链）
    // ==================================================================================================
    static void PosSor41NaturalMultiTarget(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var card = Get(pool, IdS);
        var allyA = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_S_ALLY_A", 5)); var allyB = Place(ctx, 0, BoardSlots.Right, 2, Prey("B517_S_ALLY_B", 5)); var rem = Place(ctx, 0, BoardSlots.Right, 3, Prey("B517_S_REM", 5));
        var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_S_ENEMY", 4));
        if (card == null || allyA == null || allyB == null || rem == null || enemy == null) { R.Ok(false, "pos.SOR41multi.setup", "missing"); return; }
        h0.Health = 10; allyA.Health = 1; rem.IsRemnant = true; int h0m = h0.MaxHealth, a0 = allyA.Attack, r0 = allyA.RangedAttack, ea0 = enemy.Armor, eh0 = enemy.Health;
        int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1), ev0 = ctx.Events.Count, energy0 = p0.Energy, disc0 = p0.Discard.Count, dh0 = RuleCore.StructuredDamageHealExecutionsForTest;
        string enemy0 = Stats(enemy), h10 = Stats(h1), rem0 = Stats(rem); Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 - 3 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0, "pos.SOR41multi.naturalPlayCard.ok.cost3Paid.landsNoSlot.discard1", "code=" + code + " energy=" + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        R.Ok(h0.Health == 12 && h0.MaxHealth == h0m && h0.Armor == 2 && h0.Attack == 0 && h0.RangedAttack == 0 && TempCount(h0) == 1 && HasTemp(h0, false, "armour", 2, 0, true, false) && TraitCount(h0) == 0 && h0.KwValue("armour") == 2,
            "pos.SOR41multi.hero.heal2_10to12.armour0to2PTS.tempArmour2", Stats(h0) + " " + TraitDump(h0));
        R.Ok(allyA.Health == 3 && allyA.MaxHealth == 5 && allyA.Armor == 2 && allyA.Attack == a0 && allyA.RangedAttack == r0 && TempCount(allyA) == 1 && HasTemp(allyA, false, "armour", 2, 0, true, false) && TraitCount(allyA) == 0 && allyA.KwValue("armour") == 2,
            "pos.SOR41multi.allyA.heal2_1to3.armour0to2PTS.tempArmour2", Stats(allyA) + " " + TraitDump(allyA));
        R.Ok(allyB.Health == 5 && allyB.MaxHealth == 5 && allyB.Armor == 2 && TempCount(allyB) == 1 && HasTemp(allyB, false, "armour", 2, 0, true, false) && TraitCount(allyB) == 0,
            "pos.SOR41multi.allyB.fullHealthActual0StillArmour0to2PTS", Stats(allyB) + " " + TraitDump(allyB));
        R.Ok(Stats(rem) == rem0 && rem.IsRemnant && rem.Armor == 0 && TempCount(rem) == 0 && TraitCount(rem) == 0, "pos.SOR41multi.friendlyRemnantExcludedByTa10IncludeRemnants0", Stats(rem));
        R.Ok(Stats(enemy) == enemy0 && enemy.Health == eh0 && enemy.Armor == ea0 && TempCount(enemy) == 0 && enemy.KwValue("armour") == 0 && Stats(h1) == h10 && h1.Armor == 0 && TempCount(h1) == 0, "pos.SOR41multi.enemyUnitAndEnemyWarlordUntouched", Stats(enemy) + " || " + Stats(h1));
        R.Ok(Delta(k0, Now(), 1, 2, 5, 0, 3, 4, 3, 0), "pos.SOR41multi.counters.runs1_steps2_hits5_declined0_heals3_actual4_statHits3_traitHits0.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0, "pos.SOR41multi.zeroRngNoDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " drift=" + Drift);
        int hc = HealEventCount(ctx, al0), ha = HealEventAmount(ctx, al0);
        R.Ok(hc == 2 && ha == 4 && ctx.Tally.HealDoneOf(0) - hd0 == 4 && ctx.Tally.HealDoneOf(1) == hd1 && HealEventsText(ctx, al0).Contains("inst=" + h0.InstanceId) && HealEventsText(ctx, al0).Contains("inst=" + allyA.InstanceId) && !HealEventsText(ctx, al0).Contains("inst=" + allyB.InstanceId),
            "pos.SOR41multi.twoHealEventsOnlyWounded.actual2plus2.tally4.allyBFullNoEvent", "events=" + hc + " sum=" + ha + " tally=" + (ctx.Tally.HealDoneOf(0) - hd0) + " " + HealEventsText(ctx, al0));
        R.Ok(RuleCore.StructuredDamageHealExecutionsForTest == dh0, "pos.SOR41multi.oldDamageHealOwnerNotRun.singleOwner", "delta=" + (RuleCore.StructuredDamageHealExecutionsForTest - dh0));
        // 日志：truth 行序 step0 Heal（逐目标+汇总）→ step1 AddStats（逐目标+汇总）→ 总结；无旧正文日志
        int iHeal = LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic·step0：ca20 doHeal 固定治疗 2");
        int iStat = LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic·step1：ca30 buffOthers untilPlayerTurnStart");
        int iSum = LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic：v21 治疗+增益整卡结算完成 2 步（fired=5");
        string Lh = LogAt(ctx, iHeal), Ls = LogAt(ctx, iStat), Lf = LogAt(ctx, iSum);
        R.Ok(iHeal >= 0 && iStat > iHeal && iSum > iStat && CountLog(ctx, ev0, "原子引擎[HealBuff]") == 9 && CountLog(ctx, ev0, "原子引擎[") == 9 && CountLog(ctx, ev0, "战术卡：「") == 0, "pos.SOR41multi.logs.truthOrderHealThenStats.9linesOnlyOurs.noLegacyText", "heal@" + iHeal + " stat@" + iStat + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[HealBuff]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「"));
        R.Ok(Lh.Contains("目标 3 个") && Lh.Contains("成功回血 2") && Lh.Contains("声明总量 6") && Lh.Contains("实际治疗=4") && Lh.Contains("healCalls=3 healActual=4"), "pos.SOR41multi.log.healSummary.declared6actual4calls3hits2", Lh);
        R.Ok(Ls.Contains("untilPlayerTurnStart") && Ls.Contains("addStats（ta10_friendly_hero_minions") && Ls.Contains("目标 3 个") && Ls.Contains("成功 3") && Ls.Contains("statHits=3 traitHits=0") && CountLog(ctx, ev0, "src=atomv21:SOR41#1") == 3 && CountLog(ctx, ev0, "armour+2") == 3, "pos.SOR41multi.log.statSummary.armour2PTS.3targets.srcTokenOnEachTarget", Ls);
        R.Ok(Lf.Contains("fired=5 runs=1 steps=2 hits=5 declined=0 drift=0 healCalls=3 healActual=4 statHits=3 traitHits=0"), "pos.SOR41multi.log.finalCounters", Lf);
        // ── untilPlayerTurnStart：己方回合末 / 敌方回合开始 / 敌方回合末都仍在；施放者下回合 Begin 才撤；治疗永久保留 ──
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && h0.Armor == 2 && allyA.Armor == 2 && allyB.Armor == 2 && TempCount(h0) == 1 && TempCount(allyA) == 1 && TempCount(allyB) == 1 && h0.Health == 12 && allyA.Health == 3 && SameKitCounters(kAfter, Now()), "pos.SOR41multi.ownEndTurn.notYetExpired.all3KeepArmour2AndHealth", "active=" + ctx.Active + " " + Stats(h0) + " | " + Stats(allyA) + " | " + Stats(allyB));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ctx.Turn >= 1 && h0.Armor == 2 && allyA.Armor == 2 && allyB.Armor == 2 && TempCount(h0) == 1 && TempCount(allyA) == 1 && TempCount(allyB) == 1 && HasTemp(h0, false, "armour", 2, 0, true, false) && SameKitCounters(kAfter, Now()), "pos.SOR41multi.opponentTurnStart.stillActive", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Stats(h0));
        EndAndPump(ctx);
        R.Ok(h0.Armor == 2 && allyA.Armor == 2 && allyB.Armor == 2 && TempCount(h0) == 1 && TempCount(allyA) == 1 && TempCount(allyB) == 1, "pos.SOR41multi.opponentEndTurn.stillActive", Stats(h0) + " | " + Stats(allyA));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && h0.Armor == 0 && allyA.Armor == 0 && allyB.Armor == 0 && TempCount(h0) == 0 && TempCount(allyA) == 0 && TempCount(allyB) == 0 && h0.KwValue("armour") == 0 && allyA.KwValue("armour") == 0 && allyB.KwValue("armour") == 0 && h0.Health == 12 && allyA.Health == 3 && allyB.Health == 5 && h0.MaxHealth == h0m && h0.Attack == 0 && allyA.Attack == a0 && allyA.RangedAttack == r0 && TraitCount(h0) == 0 && TraitCount(allyA) == 0 && TraitCount(allyB) == 0,
            "pos.SOR41multi.casterNextTurnStart.expired.armourBack0.temp0.healPermanentStays", "active=" + ctx.Active + " " + Stats(h0) + " | " + Stats(allyA) + " | " + Stats(allyB) + " " + TraitDump(h0));
        R.Ok(Stats(enemy) == enemy0 && Stats(h1) == h10 && SameKitCounters(kAfter, Now()), "pos.SOR41multi.expiryDoesNotTouchEnemyNorCounters", KD(kAfter, Now()));
        ResetMine();
    }
    static bool SameKitCounters(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.Hits == b.Hits && a.Declined == b.Declined && a.Drift == b.Drift && a.Heals == b.Heals && a.HealActual == b.HealActual && a.StatHits == b.StatHits && a.TraitHits == b.TraitHits && OldSame(a, b); }

    static void PosSor41NaturalFullHealth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdS);
        var a = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_S_FULL_A", 4)); var b = Place(ctx, 0, BoardSlots.Right, 2, Prey("B517_S_FULL_B", 4));
        if (card == null || a == null || b == null) { R.Ok(false, "pos.SOR41full.setup", "missing"); return; }
        h0.Health = h0.MaxHealth; string h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        R.Ok(code == RuleCodes.OK && p0.Energy == 17 && h0.Health == h0.MaxHealth && a.Health == 4 && b.Health == 4 && h0.Armor == 2 && a.Armor == 2 && b.Armor == 2 && TempCount(h0) == 1 && TempCount(a) == 1 && TempCount(b) == 1,
            "pos.SOR41full.allAtMaxHealth.healActual0.buffStillArmour2OnAll3", "code=" + code + " " + Stats(h0) + " | " + Stats(a) + " | " + Stats(b));
        R.Ok(Delta(k0, Now(), 1, 2, 3, 0, 3, 0, 3, 0), "pos.SOR41full.counters.runs1_steps2_hits3(statOnly)_declined0_heals3_actual0_statHits3", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && ctx.Tally.HealDoneOf(0) == hd0 && Stats(h1) == h10 && ctx.Events[ev0 >= 0 && LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic·step0：ca20") >= 0 ? LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic·step0：ca20") : 0].Contains("成功回血 0") && ctx.Events[LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic·step0：ca20")].Contains("实际治疗=0"),
            "pos.SOR41full.zeroRng.noHealEvent.noTally.healRowStepsCountedWithActual0", HealEventsText(ctx, al0) + " " + LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic·step0：ca20")));
        ResetMine();
    }

    static void PosSau54Natural(OwnerAssertReporter R, List<CardDef> pool, int seed, string tag, int hpMode)
    {
        // hpMode: 0 = 受伤足额(10/40→15) · 1 = 满血溢疗 0 · 2 = 差 2 点满(上限夹取实际 2)
        ResetMine();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdA);
        var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_A_ALLY", 5)); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_A_ENEMY", 4));
        if (card == null || ally == null || enemy == null) { R.Ok(false, "pos.SAU54." + tag + ".setup", "missing"); return; }
        int max0 = h0.MaxHealth; ally.Health = 1;
        if (hpMode == 0) h0.Health = 10; else if (hpMode == 1) h0.Health = max0; else h0.Health = max0 - 2;
        int hpBefore = h0.Health, atk0 = h0.Attack, rng0 = h0.RangedAttack, arm0 = h0.Armor, h1atk = h1.Attack;
        int expectActual = hpMode == 0 ? 5 : (hpMode == 1 ? 0 : 2); int expectHp = hpMode == 0 ? 15 : (hpMode == 1 ? max0 : max0);
        int expectHealHits = expectActual > 0 ? 1 : 0; int expectHits = expectHealHits + 1;
        string ally0 = Stats(ally), enemy0 = Stats(enemy), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1), ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        R.Ok(code == RuleCodes.OK && p0.Energy == 14 && p0.Hand.Count == 0 && p0.Discard.Count == 1, "pos.SAU54." + tag + ".naturalPlayCard.ok.cost6Paid.discard1", "code=" + code + " energy=" + p0.Energy + " discard=" + p0.Discard.Count);
        R.Ok(h0.IsAlive && h0.Health == expectHp && h0.MaxHealth == max0 && h0.Health == Math.Min(max0, hpBefore + 5), "pos.SAU54." + tag + ".casterWarlord.healed.declared5Actual" + expectActual + ".hp" + hpBefore + "to" + expectHp, Stats(h0));
        R.Ok(h0.Attack == atk0 + 2 && h0.RangedAttack == rng0 && h0.Armor == arm0 && h0.MaxHealth == max0 && TempCount(h0) == 0 && TraitCount(h0) == 0 && h0.KwValue("concussive") == 0 && h0.KwValue("armour") == 0,
            "pos.SAU54." + tag + ".casterWarlord.attackPlus2PermanentNoTemp.buffType1Only.noConcussive.noDormantArmour", Stats(h0) + " " + TraitDump(h0));
        R.Ok(Stats(ally) == ally0 && ally.Health == 1 && ally.Attack == 1 && ally.Armor == 0 && TempCount(ally) == 0 && Stats(enemy) == enemy0 && Stats(h1) == h10 && h1.Attack == h1atk && TempCount(h1) == 0 && h1.KwValue("concussive") == 0,
            "pos.SAU54." + tag + ".ta120OnlyCasterWarlord.allyEnemyEnemyWarlordUntouched", Stats(ally) + " || " + Stats(enemy) + " || " + Stats(h1));
        R.Ok(Delta(k0, Now(), 1, 2, expectHits, 0, 1, expectActual, 1, 0), "pos.SAU54." + tag + ".counters.runs1_steps2_hits" + expectHits + "_declined0_heals1_actual" + expectActual + "_statHits1_traitHits0.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == expectHealHits && HealEventAmount(ctx, al0) == expectActual && ctx.Tally.HealDoneOf(0) - hd0 == expectActual && ctx.Tally.HealDoneOf(1) == hd1,
            "pos.SAU54." + tag + ".zeroRngNoDrift.healEventsOnlyActual" + expectActual + ".DormantHeal4NotCast", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " events=" + HealEventCount(ctx, al0) + " amt=" + HealEventAmount(ctx, al0) + " " + HealEventsText(ctx, al0));
        int iHeal = LogIdx(ctx, ev0, "原子引擎[HealBuff]·SAU54·tactic·step0：ca20 doHeal 固定治疗 5");
        int iStat = LogIdx(ctx, ev0, "原子引擎[HealBuff]·SAU54·tactic·step1：ca30 buffOthers 永久 addStats");
        int iSum = LogIdx(ctx, ev0, "原子引擎[HealBuff]·SAU54·tactic：v21 治疗+增益整卡结算完成 2 步（fired=" + expectHits);
        string Lh = LogAt(ctx, iHeal), Ls = LogAt(ctx, iStat), Lf = LogAt(ctx, iSum);
        string LsTgt = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[HealBuff]·SAU54·tactic·step1：「"));
        R.Ok(iHeal >= 0 && iStat > iHeal && iSum > iStat && CountLog(ctx, ev0, "原子引擎[HealBuff]") == 5 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0, "pos.SAU54." + tag + ".logs.truthOrderHeal5ThenPermanentMelee2.5linesOnlyOurs", "heal@" + iHeal + " stat@" + iStat + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[HealBuff]"));
        R.Ok(Lh.Contains("目标 1 个") && Lh.Contains("声明总量 5") && Lh.Contains("实际治疗=" + expectActual) && Lh.Contains("healCalls=1 healActual=" + expectActual) && LsTgt.Contains("永久 addStats melee+2 ranged+0 armour+0 health+0 ⇒ 已施加") && LsTgt.Contains("永久无 TempBuff") && LsTgt.Contains("唯一原语 ScbApplyAddStats") && Ls.Contains("永久 addStats（ta120_caster_hero") && Ls.Contains("目标 1 个") && Ls.Contains("成功 1") && Ls.Contains("statHits=1") && !Ls.Contains("armour+5") && !LsTgt.Contains("armour+5"),
            "pos.SAU54." + tag + ".logs.healActual" + expectActual + ".statPermanentMelee2Only.noSecondHealByDormant4", Lh + " || " + LsTgt + " || " + Ls);
        R.Ok(Lf.Contains("fired=" + expectHits + " runs=1 steps=2 hits=" + expectHits + " declined=0 drift=0 healCalls=1 healActual=" + expectActual + " statHits=1 traitHits=0"), "pos.SAU54." + tag + ".log.finalCounters", Lf);
        // 永久：整轮（己方末→敌回合→己方下回合开始）后 Attack 仍 +2，无任何 TempBuff/特性记录；治疗保留
        Kit kAfter = Now();
        EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && h0.Attack == atk0 + 2 && h0.RangedAttack == rng0 && h0.Armor == arm0 && h0.MaxHealth == max0 && h0.Health == expectHp && TempCount(h0) == 0 && TraitCount(h0) == 0 && h0.KwValue("concussive") == 0 && Stats(ally) == ally0 && Stats(enemy) == enemy0 && Stats(h1) == h10 && SameKitCounters(kAfter, Now()),
            "pos.SAU54." + tag + ".afterFullRound.permanentAttackPlus2Survives.noTempBuffs.noRecords.noDormantArmour.othersUntouched", "active=" + ctx.Active + " " + Stats(h0) + " " + TraitDump(h0) + " | " + KD(kAfter, Now()));
        ResetMine();
    }

    static void PosGof42Natural(OwnerAssertReporter R, List<CardDef> pool, int seed, string tag, int hpMode)
    {
        // hpMode: 0 = 受伤足额(10/40→15) · 1 = 满血溢疗 0 · 2 = 差 2 点满(上限夹取实际 2)
        ResetMine();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdG);
        var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_G_ALLY", 5)); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_G_ENEMY", 4));
        if (card == null || ally == null || enemy == null) { R.Ok(false, "pos.GOF42." + tag + ".setup", "missing"); return; }
        int max0 = h0.MaxHealth; ally.Health = 1;
        if (hpMode == 0) h0.Health = 10; else if (hpMode == 1) h0.Health = max0; else h0.Health = max0 - 2;
        int hpBefore = h0.Health, atk0 = h0.Attack, rng0 = h0.RangedAttack, arm0 = h0.Armor;
        int expectActual = hpMode == 0 ? 5 : (hpMode == 1 ? 0 : 2); int expectHp = hpMode == 0 ? 15 : max0; int expectHealHits = expectActual > 0 ? 1 : 0; int expectHits = expectHealHits + 1;
        string ally0 = Stats(ally), enemy0 = Stats(enemy), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1), ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        R.Ok(code == RuleCodes.OK && p0.Energy == 16 && p0.Hand.Count == 0 && p0.Discard.Count == 1, "pos.GOF42." + tag + ".naturalPlayCard.ok.cost4Paid.discard1", "code=" + code + " energy=" + p0.Energy + " discard=" + p0.Discard.Count);
        R.Ok(h0.IsAlive && h0.Health == expectHp && h0.MaxHealth == max0 && h0.Health == Math.Min(max0, hpBefore + 5), "pos.GOF42." + tag + ".casterWarlord.healed.declared5Actual" + expectActual + ".hp" + hpBefore + "to" + expectHp, Stats(h0));
        R.Ok(h0.Has("concussive") && h0.KwValue("concussive") == 1 && RecOkT(h0, "concussive", 1, 2) && RecCountT(h0, "concussive", 2) == 1 && RecCountT(h0, "concussive", 0) == 0 && TraitCount(h0) == 1 && TempCount(h0) == 1 && HasTemp(h0, true, "concussive", 1, 0, true, true),
            "pos.GOF42." + tag + ".casterWarlord.concussiveCanonicalKey1.timedRecordT2.tempKeywordPTS.owner0", TraitDump(h0) + " " + Stats(h0));
        R.Ok(h0.Attack == atk0 && h0.RangedAttack == rng0 && h0.Armor == arm0 && h0.MaxHealth == max0 && h0.KwValue("armour") == 0 && !HasTemp(h0, false, "armour", 5, 0, false, false) && !HasTemp(h0, false, "armour", 5, 0, true, false),
            "pos.GOF42." + tag + ".dormantBuffArmour5NotApplied.armourStays" + arm0 + ".maxHealthUnchanged.noArmourTemp", Stats(h0) + " " + TraitDump(h0));
        R.Ok(Stats(ally) == ally0 && ally.Health == 1 && ally.Armor == 0 && TempCount(ally) == 0 && TraitCount(ally) == 0 && Stats(enemy) == enemy0 && Stats(h1) == h10 && h1.KwValue("concussive") == 0 && TempCount(h1) == 0, "pos.GOF42." + tag + ".ta120OnlyCasterWarlord.allyEnemyEnemyWarlordUntouched", Stats(ally) + " || " + Stats(enemy) + " || " + Stats(h1));
        R.Ok(Delta(k0, Now(), 1, 2, expectHits, 0, 1, expectActual, 0, 1), "pos.GOF42." + tag + ".counters.runs1_steps2_hits" + expectHits + "_declined0_heals1_actual" + expectActual + "_statHits0_traitHits1.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == expectHealHits && HealEventAmount(ctx, al0) == expectActual && ctx.Tally.HealDoneOf(0) - hd0 == expectActual && ctx.Tally.HealDoneOf(1) == hd1,
            "pos.GOF42." + tag + ".zeroRngNoDrift.healEventsOnlyActual" + expectActual + ".statHits0", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " events=" + HealEventCount(ctx, al0) + " amt=" + HealEventAmount(ctx, al0) + " " + HealEventsText(ctx, al0));
        // truth 行序：先 lg0 特性、后 lg1 治疗（与 SOR41/SAU54/Nexus 相反）
        int iTrait = LogIdx(ctx, ev0, "原子引擎[HealBuff]·GOF42·tactic·step0：ca30 buffOthers untilPlayerTurnStart");
        int iHeal = LogIdx(ctx, ev0, "原子引擎[HealBuff]·GOF42·tactic·step1：ca20 doHeal 固定治疗 5");
        int iSum = LogIdx(ctx, ev0, "原子引擎[HealBuff]·GOF42·tactic：v21 治疗+增益整卡结算完成 2 步（fired=" + expectHits);
        string Lt = LogAt(ctx, iTrait), Lh = LogAt(ctx, iHeal), Lf = LogAt(ctx, iSum);
        string LtTgt = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[HealBuff]·GOF42·tactic·step0：「"));
        R.Ok(iTrait >= 0 && iHeal > iTrait && iSum > iHeal && CountLog(ctx, ev0, "原子引擎[HealBuff]") == 5 && CountLog(ctx, ev0, "原子引擎[") == 5 && CountLog(ctx, ev0, "战术卡：「") == 0, "pos.GOF42." + tag + ".logs.truthOrderConcussiveThenHeal5.5linesOnlyOurs", "trait@" + iTrait + " heal@" + iHeal + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[HealBuff]"));
        R.Ok(LtTgt.Contains("addTrait(3) concussive(930) traitValue=0（写入层数 1）untilPlayerTurnStart") && LtTgt.Contains("KwValue 0→1 限时TempBuff 0→1 timingBits=2") && LtTgt.Contains("唯一原语 TbApplyTrait") && Lt.Contains("addTrait(3) concussive(930) traitValue=0") && Lt.Contains("写入层数 1") && Lt.Contains("untilPlayerTurnStart") && Lt.Contains("目标 1 个") && Lt.Contains("成功 1") && Lt.Contains("traitHits=1") && !Lt.Contains("armour+5") && !LtTgt.Contains("armour+5"),
            "pos.GOF42." + tag + ".logs.step0.addTraitConcussive930PTS.noArmour5", LtTgt + " || " + Lt);
        R.Ok(Lh.Contains("目标 1 个") && Lh.Contains("声明总量 5") && Lh.Contains("实际治疗=" + expectActual) && Lh.Contains("healCalls=1 healActual=" + expectActual) && Lh.Contains("statHits=0 traitHits=1"), "pos.GOF42." + tag + ".logs.step1.heal5Actual" + expectActual, Lh);
        R.Ok(Lf.Contains("fired=" + expectHits + " runs=1 steps=2 hits=" + expectHits + " declined=0 drift=0 healCalls=1 healActual=" + expectActual + " statHits=0 traitHits=1"), "pos.GOF42." + tag + ".log.finalCounters", Lf);
        // ── untilPlayerTurnStart：己方回合末 / 敌方回合开始 / 敌方回合末仍 concussive；施放者下回合 Begin 撤；治疗保留；护甲始终未加 ──
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && h0.KwValue("concussive") == 1 && RecOkT(h0, "concussive", 1, 2) && TempCount(h0) == 1 && HasTemp(h0, true, "concussive", 1, 0, true, true) && h0.Health == expectHp && h0.Armor == arm0 && SameKitCounters(kAfter, Now()), "pos.GOF42." + tag + ".ownEndTurn.notYetExpired", "active=" + ctx.Active + " " + TraitDump(h0) + " " + Stats(h0));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ctx.Turn >= 1 && h0.KwValue("concussive") == 1 && RecCountT(h0, "concussive", 2) == 1 && TempCount(h0) == 1 && HasTemp(h0, true, "concussive", 1, 0, true, true) && SameKitCounters(kAfter, Now()), "pos.GOF42." + tag + ".opponentTurnStart.stillActive", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + TraitDump(h0));
        EndAndPump(ctx);
        R.Ok(h0.KwValue("concussive") == 1 && RecCountT(h0, "concussive", 2) == 1 && TempCount(h0) == 1, "pos.GOF42." + tag + ".opponentEndTurn.stillActive", TraitDump(h0));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && h0.KwValue("concussive") == 0 && !h0.Has("concussive") && !h0.Has("concussion") && RecCountT(h0, "concussive", 2) == 0 && TraitCount(h0) == 0 && TempCount(h0) == 0 && h0.Health == expectHp && h0.MaxHealth == max0 && h0.Attack == atk0 && h0.RangedAttack == rng0 && h0.Armor == arm0 && Stats(ally) == ally0 && Stats(enemy) == enemy0 && Stats(h1) == h10 && SameKitCounters(kAfter, Now()),
            "pos.GOF42." + tag + ".casterNextTurnStart.expired.concussiveRemoved.recordGone.temp0.healPermanentStays.armourNeverChanged", "active=" + ctx.Active + " " + TraitDump(h0) + " " + Stats(h0));
        ResetMine();
    }

    static void PosNexusNatural(OwnerAssertReporter R, List<CardDef> pool, int seed, string tag, bool fullHealth)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdN);
        var allyA = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_N_ALLY_A", 5)); var allyB = Place(ctx, 0, BoardSlots.Right, 2, Prey("B517_N_ALLY_B", 5)); var rem = Place(ctx, 0, BoardSlots.Right, 3, Prey("B517_N_REM", 5));
        var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_N_ENEMY", 4));
        if (card == null || allyA == null || allyB == null || rem == null || enemy == null) { R.Ok(false, "pos.Nexus." + tag + ".setup", "missing"); return; }
        int max0 = h0.MaxHealth, ha0 = h0.Attack, hr0 = h0.RangedAttack, aa0 = allyA.Attack, ar0 = allyA.RangedAttack, ba0 = allyB.Attack, br0 = allyB.RangedAttack, eaatk = enemy.Attack, erng = enemy.RangedAttack, h1a = h1.Attack;
        if (fullHealth) { h0.Health = max0; allyA.Health = 5; allyB.Health = 5; }
        else { h0.Health = 10; allyA.Health = 1; }
        int hp0b = h0.Health, ah0b = allyA.Health; rem.IsRemnant = true;
        int expectHealA = fullHealth ? 0 : 1; int expectHealB = fullHealth ? 0 : 1; // h0 + allyA wounded, allyB full
        int expectActual = expectHealA + expectHealB; int expectHealHits = (fullHealth ? 0 : 2); int expectHits = expectHealHits + 3;
        int expectHp0 = hp0b + expectHealA, expectAh = ah0b + expectHealA;
        string enemy0 = Stats(enemy), h10 = Stats(h1), rem0 = Stats(rem);
        int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1), ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card);
        R.Ok(code == RuleCodes.OK && p0.Energy == 18 && p0.Hand.Count == 0 && p0.Discard.Count == 1 && p0.Board[BoardSpec.WarlordSlot] == h0, "pos.Nexus." + tag + ".naturalPlayCard.hiddenEngineCard.ok.cost2Paid.discard1", "code=" + code + " energy=" + p0.Energy + " discard=" + p0.Discard.Count);
        R.Ok(h0.Health == expectHp0 && h0.MaxHealth == max0 && h0.Attack == ha0 + 1 && h0.RangedAttack == hr0 + 1 && h0.Armor == 0 && TempCount(h0) == 2 && HasTemp(h0, false, "attack", 1, 0, false, false) && HasTemp(h0, false, "ranged", 1, 0, false, false) && TraitCount(h0) == 0,
            "pos.Nexus." + tag + ".hero.heal1Actual" + expectHealA + ".attackRangedPlus1EOT.temp2UntilEndOfTurn", Stats(h0) + " " + TraitDump(h0));
        R.Ok(allyA.Health == expectAh && allyA.MaxHealth == 5 && allyA.Attack == aa0 + 1 && allyA.RangedAttack == ar0 + 1 && allyA.Armor == 0 && TempCount(allyA) == 2 && HasTemp(allyA, false, "attack", 1, 0, false, false) && HasTemp(allyA, false, "ranged", 1, 0, false, false) && TraitCount(allyA) == 0,
            "pos.Nexus." + tag + ".allyA.heal1Actual" + expectHealA + ".attackRangedPlus1EOT.temp2", Stats(allyA) + " " + TraitDump(allyA));
        R.Ok(allyB.Health == 5 && allyB.MaxHealth == 5 && allyB.Attack == ba0 + 1 && allyB.RangedAttack == br0 + 1 && allyB.Armor == 0 && TempCount(allyB) == 2 && HasTemp(allyB, false, "attack", 1, 0, false, false) && HasTemp(allyB, false, "ranged", 1, 0, false, false) && TraitCount(allyB) == 0,
            "pos.Nexus." + tag + ".allyB.fullHealthActual0StillAttackRangedPlus1EOT", Stats(allyB) + " " + TraitDump(allyB));
        R.Ok(Stats(rem) == rem0 && rem.IsRemnant && rem.Attack == 1 && rem.RangedAttack == rem.RangedAttack && TempCount(rem) == 0 && TraitCount(rem) == 0, "pos.Nexus." + tag + ".friendlyRemnantExcluded", Stats(rem));
        R.Ok(Stats(enemy) == enemy0 && enemy.Attack == eaatk && enemy.RangedAttack == erng && TempCount(enemy) == 0 && Stats(h1) == h10 && h1.Attack == h1a && TempCount(h1) == 0, "pos.Nexus." + tag + ".enemyUnitAndEnemyWarlordUntouched", Stats(enemy) + " || " + Stats(h1));
        R.Ok(Delta(k0, Now(), 1, 2, expectHits, 0, 3, expectActual, 3, 0), "pos.Nexus." + tag + ".counters.runs1_steps2_hits" + expectHits + "_declined0_heals3_actual" + expectActual + "_statHits3_traitHits0.oldZero", KD(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && Drift == 0 && HealEventCount(ctx, al0) == expectHealHits && HealEventAmount(ctx, al0) == expectActual && ctx.Tally.HealDoneOf(0) - hd0 == expectActual && ctx.Tally.HealDoneOf(1) == hd1,
            "pos.Nexus." + tag + ".zeroRngNoDrift.healEventsOnlyWounded" + expectHealHits + ".actual" + expectActual, "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " events=" + HealEventCount(ctx, al0) + " amt=" + HealEventAmount(ctx, al0) + " " + HealEventsText(ctx, al0));
        int iHeal = LogIdx(ctx, ev0, "原子引擎[HealBuff]·" + IdN + "·tactic·step0：ca20 doHeal 固定治疗 1");
        int iStat = LogIdx(ctx, ev0, "原子引擎[HealBuff]·" + IdN + "·tactic·step1：ca30 buffOthers untilEndOfTurn");
        int iSum = LogIdx(ctx, ev0, "原子引擎[HealBuff]·" + IdN + "·tactic：v21 治疗+增益整卡结算完成 2 步（fired=" + expectHits);
        string Lh = LogAt(ctx, iHeal), Ls = LogAt(ctx, iStat), Lf = LogAt(ctx, iSum);
        string LsTgt = LogAt(ctx, LogIdx(ctx, ev0, "原子引擎[HealBuff]·" + IdN + "·tactic·step1：「"));
        R.Ok(iHeal >= 0 && iStat > iHeal && iSum > iStat && CountLog(ctx, ev0, "原子引擎[HealBuff]") == 9 && CountLog(ctx, ev0, "原子引擎[") == 9 && CountLog(ctx, ev0, "战术卡：「") == 0, "pos.Nexus." + tag + ".logs.truthOrderHeal1ThenMelee1Ranged1EOT.9linesOnlyOurs", "heal@" + iHeal + " stat@" + iStat + " sum@" + iSum + " ours=" + CountLog(ctx, ev0, "原子引擎[HealBuff]"));
        R.Ok(Lh.Contains("目标 3 个") && Lh.Contains("成功回血 " + expectHealHits) && Lh.Contains("声明总量 3") && Lh.Contains("实际治疗=" + expectActual) && Lh.Contains("healCalls=3 healActual=" + expectActual), "pos.Nexus." + tag + ".log.healSummary.calls3.declared3.actual" + expectActual, Lh);
        R.Ok(LsTgt.Contains("untilEndOfTurn(本回合末撤) addStats melee+1 ranged+1 armour+0 health+0 ⇒ 已施加") && LsTgt.Contains("TempBuffs 0→2") && LsTgt.Contains("src=atomv21:" + IdN + "#1") && LsTgt.Contains("唯一原语 TsbApplyAddStats") && Ls.Contains("untilEndOfTurn") && Ls.Contains("addStats（ta10_friendly_hero_minions") && Ls.Contains("目标 3 个") && Ls.Contains("成功 3") && Ls.Contains("statHits=3 traitHits=0") && CountLog(ctx, ev0, "src=atomv21:" + IdN + "#1") == 3, "pos.Nexus." + tag + ".log.statSummary.melee1ranged1EOT.3targets", LsTgt + " || " + Ls);
        R.Ok(Lf.Contains("fired=" + expectHits + " runs=1 steps=2 hits=" + expectHits + " declined=0 drift=0 healCalls=3 healActual=" + expectActual + " statHits=3 traitHits=0"), "pos.Nexus." + tag + ".log.finalCounters", Lf);
        // ── untilEndOfTurn：本回合结束即撤（攻/远回基线、TempBuff 0）；治疗保留；敌方不变；计数器不再动 ──
        Kit kAfter = Now();
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && h0.Attack == ha0 && h0.RangedAttack == hr0 && allyA.Attack == aa0 && allyA.RangedAttack == ar0 && allyB.Attack == ba0 && allyB.RangedAttack == br0 && TempCount(h0) == 0 && TempCount(allyA) == 0 && TempCount(allyB) == 0 && TraitCount(h0) == 0 && TraitCount(allyA) == 0 && TraitCount(allyB) == 0,
            "pos.Nexus." + tag + ".ownEndTurn.expired.attackRangedBackToBase.temp0.records0", "active=" + ctx.Active + " " + Stats(h0) + " | " + Stats(allyA) + " | " + Stats(allyB));
        R.Ok(h0.Health == expectHp0 && h0.MaxHealth == max0 && allyA.Health == expectAh && allyB.Health == 5 && allyA.Attack == aa0 && allyA.RangedAttack == ar0 && allyB.Attack == ba0 && allyB.RangedAttack == br0 && Stats(rem) == rem0 && Stats(enemy) == enemy0 && Stats(h1) == h10 && SameKitCounters(kAfter, Now()),
            "pos.Nexus." + tag + ".endTurn.healPermanentStays.othersUntouched.countersFrozen", "active=" + ctx.Active + " " + Stats(h0) + " | " + Stats(allyA) + " " + KD(kAfter, Now()));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && h0.Attack == ha0 && h0.RangedAttack == hr0 && allyA.Attack == aa0 && allyA.RangedAttack == ar0 && TempCount(h0) == 0 && TempCount(allyA) == 0 && h0.Health == expectHp0 && SameKitCounters(kAfter, Now()), "pos.Nexus." + tag + ".opponentTurnStart.stillExpiredNoResurrection", "active=" + ctx.Active + " " + Stats(h0) + " | " + Stats(allyA));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：满血/溢疗/残骸/敌方/已死督军/空池/Synapse 让路（直接走同一原子分派入口）
    // ==================================================================================================
    static void EdgeDeadHeroAndEmptyPool(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) SOR41 空池：施放方督军已死且无存活己方部队 ⇒ ta10 两行 Empty；runs1 steps2 hits0 declined1；零 Heal 调用零属性零状态
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 60); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdS); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_E_ENEMY", 4));
            if (card == null || enemy == null) { R.Ok(false, "edge.SOR41empty.setup", "missing"); return; }
            h0.Health = 0; string before = World(ctx, h0, enemy, enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 0 && Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0) && World(ctx, h0, enemy, enemy) == before && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0,
                "edge.SOR41.emptyPool.deadHeroNoFriendlyMinions.claimedFired0.runs1_steps2_hits0_declined1_heals0_stat0.zeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()));
            R.Ok(LogIdx(ctx, ev0, "原子引擎[HealBuff]·SOR41·tactic：v21 治疗+增益整卡结算完成 2 步（fired=0") >= 0 && CountLog(ctx, ev0, "原子引擎[HealBuff]") == 3 && CountLog(ctx, ev0, "目标 0 个") == 2, "edge.SOR41.emptyPool.logs.twoEmptyRowSummariesPlusFinal", Tail(ctx, ev0, 8));
            ResetMine();
        }
        // (b) Nexus 空池：同上（隐藏卡同 ta10 形状）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 61); var h0 = ctx.Players[0].Warlord; var card = Get(pool, IdN); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_E_ENEMY2", 4));
            if (card == null || enemy == null) { R.Ok(false, "edge.NexusEmpty.setup", "missing"); return; }
            h0.Health = 0; string before = World(ctx, h0, enemy, enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 0 && Delta(k0, Now(), 1, 2, 0, 1, 0, 0, 0, 0) && World(ctx, h0, enemy, enemy) == before && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "fired=0 runs=1 steps=2 hits=0 declined=1") >= 0 && CountLog(ctx, ev0, "目标 0 个") == 2,
                "edge.Nexus.emptyPool.deadHeroNoFriendlyMinions.claimedFired0.runs1_steps2_hits0_declined1_heals0_stat0.zeroStateZeroRng", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()));
            ResetMine();
        }
        // (c) SOR41 督军已死但有存活受伤己方部队：ta10 池=存活督军+存活非残骸部队 ⇒ 只治/只加甲给对方存活部队；死督军/残骸/敌方不动
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 62); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdS);
            var a = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_E_ALIVE", 5)); var rem = Place(ctx, 0, BoardSlots.Right, 2, Prey("B517_E_REM2", 5)); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_E_ENEMY3", 4));
            if (card == null || a == null || rem == null || enemy == null) { R.Ok(false, "edge.SOR41deadHeroAliveAlly.setup", "missing"); return; }
            h0.Health = 0; a.Health = 1; rem.IsRemnant = true; string h00 = Stats(h0), rem0 = Stats(rem), e0 = Stats(enemy), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 2 && a.Health == 3 && a.Armor == 2 && TempCount(a) == 1 && HasTemp(a, false, "armour", 2, 0, true, false) && Stats(h0) == h00 && !h0.IsAlive && h0.Armor == 0 && h0.Health == 0 && Stats(rem) == rem0 && Stats(enemy) == e0 && Stats(h1) == h10,
                "edge.SOR41.deadHeroAliveAlly.onlyAliveFriendlyMinionHealed1to3AndArmour2.deadHeroRemnantEnemyUntouched", "claimed=" + claimed + " fired=" + fired + " " + Stats(a) + " | " + Stats(h0) + " | " + Stats(rem));
            R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 1, 2, 1, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 2 && LogIdx(ctx, ev0, "目标 1 个 · 成功回血 1 · 声明总量 2 · 实际治疗=2") >= 0,
                "edge.SOR41.deadHeroAliveAlly.counters.runs1_steps2_hits2_heals1_actual2_statHits1.zeroRng", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " " + HealEventsText(ctx, al0));
            ResetMine();
        }
        // (d) SAU54 施放方督军已死：ta120 仍取该督军单例（GetHero(施放方)）；HealUnit !IsAlive 返 0、Scb !IsAlive 返 false ⇒ runs1 steps2 hits0 declined1 heals1 actual0 statHits0；活着的己方部队不被波及
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 63); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdA); var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_A_DEADALLY", 5));
            if (card == null || ally == null) { R.Ok(false, "edge.SAU54deadHero.setup", "missing"); return; }
            h0.Health = 0; ally.Health = 1; string h00 = Stats(h0), al0s = Stats(ally), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 0 && Delta(k0, Now(), 1, 2, 0, 1, 1, 0, 0, 0) && Stats(h0) == h00 && !h0.IsAlive && h0.Health == 0 && h0.Attack == 0 && TempCount(h0) == 0 && Stats(ally) == al0s && ally.Health == 1 && Stats(h1) == h10 && ctx.RandomNumbersIndex == ri0,
                "edge.SAU54.deadCasterWarlord.ta120ResolvesDeadHero.healUnitDeclinesScbDeclines.runs1_steps2_hits0_declined1_heals1_actual0_statHits0.allyUntouched", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " h0[" + Stats(h0) + "]");
            R.Ok(LogIdx(ctx, ev0, "已死/残骸") >= 0 || LogIdx(ctx, ev0, "未施加（已死") >= 0 || CountLog(ctx, ev0, "实际治疗=0") >= 1, "edge.SAU54.deadCasterWarlord.logs.actual0", Tail(ctx, ev0, 8));
            ResetMine();
        }
        // (e) GOF42 施放方督军已死：TbApplyTrait !IsAlive false、HealUnit 0 ⇒ runs1 steps2 hits0 declined1 heals1 actual0 traitHits0；无特性/无 TempBuff/无护甲
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 64); var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, IdG); var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_G_DEADALLY", 5));
            if (card == null || ally == null) { R.Ok(false, "edge.GOF42deadHero.setup", "missing"); return; }
            h0.Health = 0; ally.Health = 1; string h00 = Stats(h0), al0s = Stats(ally), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, null, out fired);
            R.Ok(claimed && fired == 0 && Delta(k0, Now(), 1, 2, 0, 1, 1, 0, 0, 0) && Stats(h0) == h00 && !h0.IsAlive && h0.KwValue("concussive") == 0 && TraitCount(h0) == 0 && TempCount(h0) == 0 && h0.Armor == 0 && Stats(ally) == al0s && ally.Health == 1 && Stats(h1) == h10 && ctx.RandomNumbersIndex == ri0,
                "edge.GOF42.deadCasterWarlord.traitAndHealBothDecline.runs1_steps2_hits0_declined1_heals1_actual0_traitHits0.noConcussiveNoArmour.allyUntouched", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " h0[" + Stats(h0) + "]");
            R.Ok(LogIdx(ctx, ev0, "未施加（已死/残骸/拒收等）") >= 0 && LogIdx(ctx, ev0, "实际治疗=0") >= 0, "edge.GOF42.deadCasterWarlord.logs.traitNotApplied.actual0", Tail(ctx, ev0, 8));
            ResetMine();
        }
        // (f) Synapse 守卫：chosen 带突触 ⇒ 整卡不认领、让回旧复读路（false / fired0 / 零计数零状态零 RNG / 仅一条让路日志）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 65); var card = Get(pool, IdS); var syn = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_SYN", 5));
            if (card == null || syn == null) { R.Ok(false, "edge.Synapse.setup", "missing"); return; }
            syn.Health = 1; syn.AddKeyword(KeywordTable.Synapse, 1); string before = Stats(syn); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -7;
            bool claimed = DirectTactic(ctx, 0, card, syn, out fired);
            R.Ok(!claimed && fired == 0 && AllZero(Now()) && Stats(syn) == before && syn.Health == 1 && syn.Armor == 0 && TempCount(syn) == 0 && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && CountLog(ctx, ev0, "原子引擎[HealBuff]") == 1 && CountLog(ctx, ev0, "chosen 带突触（Synapse）") == 1 && CountLog(ctx, ev0, "结算完成") == 0,
                "edge.Synapse.chosenSynapseYieldsOldRepeatRoute.zeroCountsZeroStateZeroHealZeroRng.oneYieldLog", "claimed=" + claimed + " fired=" + fired + " " + KD(k0, Now()) + " " + Tail(ctx, ev0, 4));
            ResetMine();
        }
        // (g) Synapse 守卫只认 chosen：自然出牌（chosen=null）时友方单位即便带 Synapse 仍照常被治/加甲（ta10 自动全体，与突触无关）
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 66); var card = Get(pool, IdS); var syn = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_SYN_NAT", 5));
            if (card == null || syn == null) { R.Ok(false, "edge.SynapseNatural.setup", "missing"); return; }
            ctx.Players[0].Warlord.Health = ctx.Players[0].Warlord.MaxHealth;   // 督军满血：只让带突触的友方部队受伤，隔离断言
            syn.Health = 1; syn.AddKeyword(KeywordTable.Synapse, 1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count; Kit k0 = Now();
            int code = PlayTacticHand(ctx, card);
            R.Ok(code == RuleCodes.OK && syn.Health == 3 && syn.Armor == 2 && TempCount(syn) == 1 && Delta(k0, Now(), 1, 2, 3, 0, 2, 2, 2, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 2,
                "edge.SynapseNaturalNonTargeted.chosenNullSynapseFriendlyStillHealedAndBuffed", "code=" + code + " " + Stats(syn) + " " + KD(k0, Now()));
            ResetMine();
        }
    }

    // ==================================================================================================
    //  NEG：truth 漂移矩阵/手工关键叶、运行期投影漂移逐例、自然 PlayCard 漂移回落旧路
    // ==================================================================================================
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card);
        string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card);              // 第一次：拒认并 Drift+1
            bool second = RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card);          // 第二次同因：仍拒认，Drift 不再累加
            snapLen = RuleCore.StructuredAtomHealBuffSnapshotForTest(card).Length;
            if (second || snapLen != 0) claimed = true;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = Now();
        R.Ok(err == null && before && !claimed && snapLen == 0 && restored && k.Drift == 1 && k.Runs == 0 && k.Steps == 0 && k.Hits == 0 && k.Declined == 0 && k.Heals == 0 && k.HealActual == 0 && k.StatHits == 0 && k.TraitHits == 0 && OldZero(k),
            "neg.truthDrift." + name + ".rejected.driftOnceNotTwice.zeroRunsZeroPrimitives.restoredClaimsAgain", "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " restored=" + restored + " " + KD(Now(), k));
        ResetMine();
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        foreach (var id in Ids)
        {
            ResetMine(); var card = Get(pool, id);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card); }, delegate(string path) { ResetMine(); });
            R.Ok(bad.Count == 0, "neg.truthMatrix." + id + ".allAbilityTreeLeavesRejectedWithDrift", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + KD(Now(), Now()));
            ResetMine();
            R.Ok(RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card) && AllZero(Now()), "neg.truthMatrix." + id + ".restoredReclaims.zeroCounters", KD(Now(), Now()));
        }
        foreach (var id in Ids)
        {
            TruthDriftCase(R, pool, id + ".targeted0to1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 1; return delegate { tc.targeted = old; }; });
            TruthDriftCase(R, pool, id + ".cardType20to0", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 0; return delegate { tc.cardType = old; }; });
            TruthDriftCase(R, pool, id + ".keyword0to1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.keyword; tc.keyword = 1; return delegate { tc.keyword = old; }; });
            TruthDriftCase(R, pool, id + ".maxTargets0to1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.maxTargets; tc.maxTargets = 1; return delegate { tc.maxTargets = old; }; });
            TruthDriftCase(R, pool, id + ".hasActiveAbility0to1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
            TruthDriftCase(R, pool, id + ".hasAlternativeAbility0to1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
            TruthDriftCase(R, pool, id + ".trigger0to1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].trigger; tc.abilities[0].trigger = 1; return delegate { tc.abilities[0].trigger = old; }; });
            TruthDriftCase(R, pool, id + ".logicRowRemoved", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].logic; tc.abilities[0].logic = new[] { old[0] }; return delegate { tc.abilities[0].logic = old; }; });
            TruthDriftCase(R, pool, id + ".logicOrderSwapped", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].logic; tc.abilities[0].logic = new[] { old[1], old[0] }; return delegate { tc.abilities[0].logic = old; }; });
            TruthDriftCase(R, pool, id + ".multiplierInjected.chance", id, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.chanceOfHappening; lg.chanceOfHappening = 50; return delegate { lg.chanceOfHappening = old; }; });
            TruthDriftCase(R, pool, id + ".furtherMultiplierInjected", id, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.furtherMultiplier; lg.furtherMultiplier = 2; return delegate { lg.furtherMultiplier = old; }; });
            TruthDriftCase(R, pool, id + ".playersAffectedInjected", id, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var old = lg.playersAffected; lg.playersAffected = 10; return delegate { lg.playersAffected = old; }; });
            TruthDriftCase(R, pool, id + ".dormantDamageInjected", id, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[0]; var old = lg.damage; lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1, damageType = 0, valueOptions = 0 }; return delegate { lg.damage = old; }; });
            TruthDriftCase(R, pool, id + ".dormantSummonInjected", id, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var old = lg.summon; lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "X" } }; return delegate { lg.summon = old; }; });
        }
        // 逐卡关键叶（含休眠残键；数组元素/引用数组等矩阵不覆盖处）
        TruthDriftCase(R, pool, "SOR41.heal.lg0.min2to3", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var old = h.minValue; h.minValue = 3; return delegate { h.minValue = old; }; });
        TruthDriftCase(R, pool, "SOR41.heal.lg0.valueOptions0to90", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var old = h.valueOptions; h.valueOptions = 90; return delegate { h.valueOptions = old; }; });
        TruthDriftCase(R, pool, "SOR41.buff.lg1.armourChange2to3", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.armourChange; b.armourChange = 3; return delegate { b.armourChange = old; }; });
        TruthDriftCase(R, pool, "SOR41.buff.lg1.untilPlayerTurnStart1to0_becomesPermanent", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 0; return delegate { b.untilPlayerTurnStart = old; }; });
        TruthDriftCase(R, pool, "SOR41.buff.lg1.untilEndOfTurnInjected", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.untilEndOfTurn; b.untilEndOfTurn = 1; return delegate { b.untilEndOfTurn = old; }; });
        TruthDriftCase(R, pool, "SOR41.crit.lg0.friendlyUnits1to0", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.friendlyUnits; c.friendlyUnits = 0; return delegate { c.friendlyUnits = old; }; });
        TruthDriftCase(R, pool, "SOR41.crit.lg1.includeRemnants0to1", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var old = c.includeRemnants; c.includeRemnants = 1; return delegate { c.includeRemnants = old; }; });
        TruthDriftCase(R, pool, "SOR41.crit.lg0.filterSpecificCardsInjected", IdS, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.filterSpecificCards; c.filterSpecificCards = new[] { "B517_DRIFT" }; return delegate { c.filterSpecificCards = old; }; });
        TruthDriftCase(R, pool, "SAU54.heal.lg0.min5to4", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var old = h.minValue; h.minValue = 4; return delegate { h.minValue = old; }; });
        TruthDriftCase(R, pool, "SAU54.dormantHeal.lg1.min4to5", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var old = h.minValue; h.minValue = 5; return delegate { h.minValue = old; }; });
        TruthDriftCase(R, pool, "SAU54.dormantHeal.lg1.max4to3", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var old = h.maxValue; h.maxValue = 3; return delegate { h.maxValue = old; }; });
        TruthDriftCase(R, pool, "SAU54.dormantHeal.lg1.valueOptions0to90", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var old = h.valueOptions; h.valueOptions = 90; return delegate { h.valueOptions = old; }; });
        TruthDriftCase(R, pool, "SAU54.buff.lg1.melee2to1", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.meleeAttackChange; b.meleeAttackChange = 1; return delegate { b.meleeAttackChange = old; }; });
        TruthDriftCase(R, pool, "SAU54.buff.lg1.untilPlayerTurnStartInjected", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 1; return delegate { b.untilPlayerTurnStart = old; }; });
        TruthDriftCase(R, pool, "SAU54.buff.lg1.buffType1to3", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.buffType; b.buffType = 3; return delegate { b.buffType = old; }; });
        TruthDriftCase(R, pool, "SAU54.crit.lg0.ta120to10", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.targetsAffected; c.targetsAffected = 10; return delegate { c.targetsAffected = old; }; });
        TruthDriftCase(R, pool, "SAU54.crit.lg1.maxTargets0to1", IdA, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var old = c.maxTargets; c.maxTargets = 1; return delegate { c.maxTargets = old; }; });
        TruthDriftCase(R, pool, "GOF42.buff.lg0.traitValue0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.traitValue; b.traitValue = 1; return delegate { b.traitValue = old; }; });
        TruthDriftCase(R, pool, "GOF42.buff.lg0.trait930to931", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.trait; b.trait = 931; return delegate { b.trait = old; }; });
        TruthDriftCase(R, pool, "GOF42.buff.lg0.untilPlayerTurnStart1to0_becomesPermanent", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 0; return delegate { b.untilPlayerTurnStart = old; }; });
        TruthDriftCase(R, pool, "GOF42.buff.lg0.armourChangeInjected5", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.armourChange; b.armourChange = 5; return delegate { b.armourChange = old; }; });
        TruthDriftCase(R, pool, "GOF42.dormantBuff.lg1.armourChange5to6", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.armourChange; b.armourChange = 6; return delegate { b.armourChange = old; }; });
        TruthDriftCase(R, pool, "GOF42.dormantBuff.lg1.trait930to931", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.trait; b.trait = 931; return delegate { b.trait = old; }; });
        TruthDriftCase(R, pool, "GOF42.dormantBuff.lg1.buffType1to2", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.buffType; b.buffType = 2; return delegate { b.buffType = old; }; });
        TruthDriftCase(R, pool, "GOF42.dormantBuff.lg1.untilEndOfTurnInjected", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.untilEndOfTurn; b.untilEndOfTurn = 1; return delegate { b.untilEndOfTurn = old; }; });
        TruthDriftCase(R, pool, "GOF42.heal.lg1.min5to6", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var old = h.minValue; h.minValue = 6; return delegate { h.minValue = old; }; });
        TruthDriftCase(R, pool, "GOF42.buff.lg1.removed_dormantKeyMissing", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[0].logic[1]; var old = lg.buff; lg.buff = null; return delegate { lg.buff = old; }; });
        TruthDriftCase(R, pool, "Nexus.trait.ephemeralValue0to1", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var tr = tc.cardTraits[0]; var old = tr._traitValue; tr._traitValue = 1; return delegate { tr._traitValue = old; }; });
        TruthDriftCase(R, pool, "Nexus.trait.ephemeralNameChanged", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var tr = tc.cardTraits[0]; var old = tr.name; tr.name = "notEphemeral"; return delegate { tr.name = old; }; });
        TruthDriftCase(R, pool, "Nexus.trait.ephemeralId5to6", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var tr = tc.cardTraits[0]; var old = tr._trait; tr._trait = 6; return delegate { tr._trait = old; }; });
        TruthDriftCase(R, pool, "Nexus.traitsCleared", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardTraits; tc.cardTraits = new CardAbilitiesTruth.CardTraitDto[0]; return delegate { tc.cardTraits = old; }; });
        TruthDriftCase(R, pool, "Nexus.buff.lg1.melee1to2", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.meleeAttackChange; b.meleeAttackChange = 2; return delegate { b.meleeAttackChange = old; }; });
        TruthDriftCase(R, pool, "Nexus.buff.lg1.range1to0", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.rangeAttackChange; b.rangeAttackChange = 0; return delegate { b.rangeAttackChange = old; }; });
        TruthDriftCase(R, pool, "Nexus.buff.lg1.untilEndOfTurn1to0_becomesPermanent", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.untilEndOfTurn; b.untilEndOfTurn = 0; return delegate { b.untilEndOfTurn = old; }; });
        TruthDriftCase(R, pool, "Nexus.buff.lg1.untilPlayerTurnStartInjected", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.untilPlayerTurnStart; b.untilPlayerTurnStart = 1; return delegate { b.untilPlayerTurnStart = old; }; });
        TruthDriftCase(R, pool, "Nexus.heal.lg0.min1to2", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[0].heal; var old = h.minValue; h.minValue = 2; return delegate { h.minValue = old; }; });
        TruthDriftCase(R, pool, "Nexus.crit.lg1.excludeEnchantmentsInjected", IdN, delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[1].targetCriteria; var old = c.excludeEnchantments; c.excludeEnchantments = new[] { 1 }; return delegate { c.excludeEnchantments = old; }; });
        ResetMine();
    }

    // ── 运行期投影漂移（反射改真 CardDef/CardDatabase 运行期对象，逐例整卡还原）──────────────────────────────────
    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo CardTraitsField = typeof(CardDef).GetField("_cardTraits", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_IndexPlus(int i, string field) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, old + 1); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_CritPlus(int ab, int lg, string field) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, old + 1); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_CritSet(int ab, int lg, string field, object v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); object old = fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_DmgPlus(int ab, int lg, string field) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, old + 1); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_HealFieldPlus(int ab, int lg, string field) { return c => { var h = c.AbilityHealAt(ab, lg); if (h == null) throw new InvalidOperationException("heal row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityHealSpec).GetField(field); int old = (int)fi.GetValue(h); fi.SetValue(h, old + 1); return () => fi.SetValue(h, old); }; }
    static RuntimeMut RM_HealInject(int ab, int lg) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); var arr = old == null ? new CardDef.AbilityHealSpec[0] : old; var list = new List<CardDef.AbilityHealSpec>(arr); list.Add(new CardDef.AbilityHealSpec { Ab = ab, Lg = lg, Min = 9, Max = 9, ValueOptions = 0 }); HealsField.SetValue(c, list.ToArray()); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondInject() { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static RuntimeMut RM_BuffMapAppend(CardDatabase.AbilityBuffSpec extra) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); var list = new List<CardDatabase.AbilityBuffSpec>(old ?? new CardDatabase.AbilityBuffSpec[0]); list.Add(extra); map[c.Id] = list.ToArray(); return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffFieldPlus(int idx, string field) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); if (fi.FieldType == typeof(int)) fi.SetValue(boxed, (int)old + 1); else if (fi.FieldType == typeof(long)) fi.SetValue(boxed, (long)old + 1L); else throw new InvalidOperationException("buff field not int/long: " + field); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_BuffFieldSet(int idx, string field, object v) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); fi.SetValue(boxed, v); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_BuffFlagFlip(int idx) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField("IsHandBuff"); object boxed = list[idx]; bool old = (bool)fi.GetValue(boxed); fi.SetValue(boxed, !old); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_SummonFieldPlus(int idx, string field) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); if (fi == null) throw new InvalidOperationException("summon field missing " + field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], old + 1); return () => fi.SetValue(arr[idx], old); }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_CardTraitAdd() { return c => { if (CardTraitsField == null) throw new InvalidOperationException("_cardTraits not found"); var list = (List<CardDef.CardTraitEntry>)CardTraitsField.GetValue(c); if (list == null) throw new InvalidOperationException("_cardTraits null"); list.Add(new CardDef.CardTraitEntry { Name = "ephemeral", Raw = "Ephemeral", Value = 0 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_CardTraitValuePlus(int idx) { return c => { var list = c.CardTraits; if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("cardTraits idx missing"); int old = list[idx].Value; list[idx].Value = old + 1; return () => list[idx].Value = old; }; }
    static RuntimeMut RM_CardTraitName(int idx, string v) { return c => { var list = c.CardTraits; if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("cardTraits idx missing"); string old = list[idx].Name; list[idx].Name = v; return () => list[idx].Name = old; }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
        var h0 = ctx.Players[0].Warlord; var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B517_DRIFT_ALLY", 5)); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Prey("B517_DRIFT_ENEMY", 4));
        if (card == null || ally == null || enemy == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        h0.Health = 10; ally.Health = 1;
        string before = World(ctx, h0, ally, enemy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectTactic(ctx, 0, card, null, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = World(ctx, h0, ally, enemy); var k = Now();
        R.Ok(err == null && !claimed && fired == 0 && DriftOnly(k0, k) && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[HealBuff]") == 0,
            "neg.runtimeDrift." + name + ".rejected.driftOnce.zeroRunsZeroPrimitives.zeroStateZeroRngZeroLog", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + KD(k0, k) + " stateSame=" + (after == before));
        bool restored = RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card);
        R.Ok(err == null && restored && DriftOnly(k, Now()) == false && Now().Drift == k.Drift && Now().Runs == 0 && Now().Heals == 0 && Now().StatHits == 0 && Now().TraitHits == 0 && World(ctx, h0, ally, enemy) == before,
            "neg.runtimeDrift." + name + ".restoredClaimsAgain.noExtraDriftNoExec", "err=" + (err ?? "-") + " restored=" + restored + " " + KD(k, Now()));
        ResetMine();
    }

    static readonly string[] BuffSweepSkip = { "PlayersAffected", "LimitedUses", "NumberOfUses", "Criteria" };

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null && CardTraitsField != null, "neg.runtimeDrift.host.reflection.ready", "buffs=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null) + " traits=" + (CardTraitsField != null));
        if (AbilityBuffsField == null || ConditionsField == null || HealsField == null || ManasField == null || CardTraitsField == null) return;
        int seed = SeedBase + 100; int cases = 0;
        foreach (var id in Ids)
        {
            var c = Get(pool, id);
            int idxCount = c.TriggerAbilityIndices != null ? c.TriggerAbilityIndices.Length : 0;
            R.Ok(idxCount == 2, "neg.runtimeDrift." + id + ".pre.indexRows2", "n=" + idxCount);
            for (int i = 0; i < idxCount; i++) { foreach (var f in new[] { "Ab", "Lg", "Trigger", "TriggerValue", "Ca", "Pa" }) { RuntimeDriftCase(R, pool, seed++, id + ".index[" + i + "]." + f + "Plus1", id, RM_IndexPlus(i, f)); cases++; } }
            for (int lg = 0; lg < 2; lg++)
            {
                var cs = c.AbilityTargetCriteriaAt(0, lg);
                if (cs == null) { R.Ok(false, "neg.runtimeDrift." + id + ".pre.crit(0," + lg + ")", "criteria row missing"); continue; }
                foreach (var fi in typeof(CardDef.CountSetSpec).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (fi.FieldType != typeof(int) || fi.Name == "PlayerTurn") continue;   // PlayerTurn：truth 0 时运行期哨兵 -1/0 均容许（v20 同口径）
                    RuntimeDriftCase(R, pool, seed++, id + ".crit(0," + lg + ")." + fi.Name + "Plus1", id, RM_CritPlus(0, lg, fi.Name)); cases++;
                }
                RuntimeDriftCase(R, pool, seed++, id + ".crit(0," + lg + ").FilterSpecificCardIdsInjected", id, RM_CritSet(0, lg, "FilterSpecificCardIds", new[] { "B517_DRIFT" })); cases++;
                RuntimeDriftCase(R, pool, seed++, id + ".crit(0," + lg + ").ExcludeEnchantmentIdsInjected", id, RM_CritSet(0, lg, "ExcludeEnchantmentIds", new[] { "B517_DRIFT" })); cases++;
            }
            for (int lg = 0; lg < 2; lg++)
            {
                var d = c.AbilityDamageAt(0, lg);
                if (d == null) { R.Ok(false, "neg.runtimeDrift." + id + ".pre.dmg(0," + lg + ")", "damage row missing"); continue; }
                foreach (var fi in typeof(CardDef.AbilityDamageSpec).GetFields(BindingFlags.Public | BindingFlags.Instance)) { if (fi.FieldType != typeof(int)) continue; RuntimeDriftCase(R, pool, seed++, id + ".dmg(0," + lg + ")." + fi.Name + "Plus1", id, RM_DmgPlus(0, lg, fi.Name)); cases++; }
            }
            for (int lg = 0; lg < 2; lg++)
            {
                bool expected = (id == IdG) ? (lg == 1) : (lg == 0);
                var rh = c.AbilityHealAt(0, lg);
                R.Ok((rh != null) == expected, "neg.runtimeDrift." + id + ".pre.healRow(0," + lg + ").present=" + expected, rh == null ? "null" : ("min=" + rh.Min + " max=" + rh.Max));
                if (!expected) continue;
                foreach (var f in new[] { "Ab", "Lg", "Min", "Max", "ValueOptions" }) { RuntimeDriftCase(R, pool, seed++, id + ".heal(0," + lg + ")." + f + "Plus1", id, RM_HealFieldPlus(0, lg, f)); cases++; }
            }
            RuntimeDriftCase(R, pool, seed++, id + ".heal.removedAll", id, RM_HealReplace(new CardDef.AbilityHealSpec[0])); cases++;
            int wrongLg = (id == IdG) ? 0 : 1;
            RuntimeDriftCase(R, pool, seed++, id + ".heal.injectExtraAt(0," + wrongLg + ")", id, RM_HealInject(0, wrongLg)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".mana.injectAt(0,0)", id, RM_ManaInject(0, 0)); cases++;
            var srows = c.AbilitySummons;
            int sc = srows != null ? srows.Length : 0;
            R.Ok(sc == 2, "neg.runtimeDrift." + id + ".pre.summonRows2", "n=" + sc);
            for (int i = 0; i < sc; i++)
            {
                foreach (var fi in typeof(CardDef.AbilitySummonSpec).GetFields(BindingFlags.Public | BindingFlags.Instance)) { if (fi.FieldType != typeof(int)) continue; RuntimeDriftCase(R, pool, seed++, id + ".summon[" + i + "]." + fi.Name + "Plus1", id, RM_SummonFieldPlus(i, fi.Name)); cases++; }
                RuntimeDriftCase(R, pool, seed++, id + ".summon[" + i + "].UnitsToSummonInjected", id, RM_SummonIds(i, new[] { "B517_DRIFT" })); cases++;
            }
            var brows = CardDatabase.AbilityBuffsOf(c);
            int bc = brows != null ? brows.Count : 0;
            R.Ok(bc == (id == IdG ? 2 : 1), "neg.runtimeDrift." + id + ".pre.buffRows", "n=" + bc);
            for (int bi = 0; bi < bc; bi++)
            {
                foreach (var fi in typeof(CardDatabase.AbilityBuffSpec).GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (Array.IndexOf(BuffSweepSkip, fi.Name) >= 0) continue;
                    if (fi.FieldType == typeof(int) || fi.FieldType == typeof(long)) { RuntimeDriftCase(R, pool, seed++, id + ".buff[" + bi + "]." + fi.Name + "Plus1", id, RM_BuffFieldPlus(bi, fi.Name)); cases++; }
                    else if (fi.FieldType == typeof(bool)) { RuntimeDriftCase(R, pool, seed++, id + ".buff[" + bi + "]." + fi.Name + "Flipped", id, RM_BuffFlagFlip(bi)); cases++; }
                    else if (fi.FieldType == typeof(string)) { RuntimeDriftCase(R, pool, seed++, id + ".buff[" + bi + "]." + fi.Name + "SetDrift", id, RM_BuffFieldSet(bi, fi.Name, "B517_DRIFT")); cases++; }
                }
            }
            RuntimeDriftCase(R, pool, seed++, id + ".buffs.mapMissing", id, RM_BuffMapRemove()); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".buffs.mapPlusExtraRow", id, RM_BuffMapAppend(new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1 })); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".conditions.injectTargetRow", id, RM_CondInject()); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".targeted0to1", id, RM_Targeted(1)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".cardTraits.extraTraitAdded", id, RM_CardTraitAdd()); cases++;
            if (id == IdN)
            {
                RuntimeDriftCase(R, pool, seed++, id + ".cardTraits[0].ValuePlus1", id, RM_CardTraitValuePlus(0)); cases++;
                RuntimeDriftCase(R, pool, seed++, id + ".cardTraits[0].NameChanged", id, RM_CardTraitName(0, "B517_DRIFT")); cases++;
            }
            ResetMine();
        }
        R.Ok(cases > 400, "neg.runtimeDrift.cases.executed", "cases=" + cases);
        ResetMine();
    }

    static void NegNaturalDriftFallback(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 自然 PlayCard：运行期投影漂移（SOR41 runtime abilityBuffs[0].ArmourChange 2→3）⇒ v21 记 Drift 一次、零本 lane 计数、零状态/RNG；旧正文路接手并确实结算（旧近似）。
        ResetMine();
        var card = Get(pool, IdS); var buffs = CardDatabase.AbilityBuffsOf(card);
        if (card == null || buffs == null || buffs.Count != 1) { R.Ok(false, "neg.naturalDrift.setup", "missing SOR41/buffs"); return; }
        int orig = buffs[0].ArmourChange;
        var ctx = Ctx(pool, SeedBase + 900); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var ally = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "AM12")); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (ally == null || enemy == null) { R.Ok(false, "neg.naturalDrift.setup2", "missing units"); return; }
        h0.Health = 10; ally.Health = 1; string enemy0 = Stats(enemy), h10 = Stats(h1);
        int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, ev0 = ctx.Events.Count, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1); Kit k0 = Now();
        int code = -999; string ex = null;
        buffs[0].ArmourChange = orig + 1;
        try { code = PlayTacticHand(ctx, card); } catch (Exception e) { ex = e.GetType().Name + ": " + e.Message; } finally { buffs[0].ArmourChange = orig; }
        var k1 = Now();
        R.Ok(ex == null && code == RuleCodes.OK && p0.Energy == 17 && p0.Hand.Count == 0 && p0.Discard.Count == 1 && DriftOnly(k0, k1), "neg.naturalDrift.v21RejectedOnce.zeroOwnCountersZeroOldCounters.stillPlayedCost3", "ex=" + (ex ?? "-") + " code=" + code + " energy=" + p0.Energy + " " + KD(k0, k1));
        R.Ok(h0.Health == 12 && ally.Health == 3 && h0.Armor == 2 && ally.Armor == 2 && TempCount(h0) == 1 && TempCount(ally) == 1 && ctx.Tally.HealDoneOf(0) - hd0 == 4 && ctx.Tally.HealDoneOf(1) == hd1 && HealEventCount(ctx, al0) == 2 && HealEventAmount(ctx, al0) == 4 && Stats(enemy) == enemy0 && Stats(h1) == h10,
            "neg.naturalDrift.oldLegacyTextPathTookOver.healed10to12_1to3_armour2_healDone4", Stats(h0) + " | " + Stats(ally) + " " + HealEventsText(ctx, al0));
        R.Ok(CountLog(ctx, ev0, "原子引擎[HealBuff]") == 0 && CountLog(ctx, ev0, "战术卡：「") >= 1 && ctx.RandomNumbersIndex == ri0, "neg.naturalDrift.noV21Log.legacyLogsPresent.zeroRng", "ours=" + CountLog(ctx, ev0, "原子引擎[HealBuff]") + " legacy=" + CountLog(ctx, ev0, "战术卡：「") + " ri=" + ctx.RandomNumbersIndex);
        // 还原后新局自然出牌：v21 重新认领并整卡执行（不残留 Drift 抑制）
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 901); var h0b = ctx2.Players[0].Warlord; var ally2 = Place(ctx2, 0, BoardSlots.Right, 1, Get(pool, "AM12")); if (ally2 == null) { R.Ok(false, "neg.naturalDrift.restored.setup", "missing"); return; }
        h0b.Health = 10; ally2.Health = 1; int ri02 = ctx2.RandomNumbersIndex, ev02 = ctx2.Events.Count; Kit k2 = Now();
        int code2 = PlayTacticHand(ctx2, card);
        R.Ok(code2 == RuleCodes.OK && Delta(k2, Now(), 1, 2, 4, 0, 2, 4, 2, 0) && h0b.Health == 12 && ally2.Health == 3 && h0b.Armor == 2 && ally2.Armor == 2 && TempCount(h0b) == 1 && TempCount(ally2) == 1 && ctx2.RandomNumbersIndex == ri02 && CountLog(ctx2, ev02, "原子引擎[HealBuff]·SOR41·tactic：v21 治疗+增益整卡结算完成 2 步（fired=4") == 1 && CountLog(ctx2, ev02, "战术卡：「") == 0,
            "neg.naturalDrift.restored.claimsAgainViaV21.fullCard.healActual4_statHits2.runs1_steps2_hits4.noLegacy", "code=" + code2 + " " + KD(k2, Now()) + " " + Stats(h0b) + " | " + Stats(ally2));
        R.Ok(buffs[0].ArmourChange == orig && RuleCore.StructuredAtomOwnsHealBuffTacticForTest(card), "neg.naturalDrift.fixtureRestored", "armourChange=" + buffs[0].ArmourChange);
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
            var nS = Get(pool, IdS); var nA = Get(pool, IdA); var nG = Get(pool, IdG); var nN = Get(pool, IdN);
            R.Ok(nS != null && nA != null && nG != null && nN != null, "host.fourCardsPresentInEnginePool.inclHiddenNexusCardDefRow", "S=" + (nS != null) + " A=" + (nA != null) + " G=" + (nG != null) + " N=" + (nN != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate
            {
                PosSor41NaturalMultiTarget(R, pool); PosSor41NaturalFullHealth(R, pool);
                PosSau54Natural(R, pool, SeedBase + 20, "wounded", 0); PosSau54Natural(R, pool, SeedBase + 21, "fullHealth", 1); PosSau54Natural(R, pool, SeedBase + 22, "overflowNearMax", 2);
                PosGof42Natural(R, pool, SeedBase + 30, "wounded", 0); PosGof42Natural(R, pool, SeedBase + 31, "fullHealth", 1); PosGof42Natural(R, pool, SeedBase + 32, "overflowNearMax", 2);
                PosNexusNatural(R, pool, SeedBase + 40, "wounded", false); PosNexusNatural(R, pool, SeedBase + 41, "fullHealth", true);
            });
            R.Section("EDGE", delegate { EdgeDeadHeroAndEmptyPool(R, pool); });
            R.Section("NEG", delegate { NegTruthDrift(R, pool); NegRuntimeDrift(R, pool); NegNaturalDriftFallback(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
