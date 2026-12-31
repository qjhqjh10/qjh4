// B510_AtomHealFixed_Assert.cs — 会话500 · 原子引擎 v15：普通卡固定治疗参数化 lane `heal_fixed`
//   GOF18 Painboy Sniklaw（可见 Goff 部队 · Rally trigger0 · ta30 点定 · ca20 doHeal 固定 3；同行休眠 summon=[Sawbonez] 只入闸/投影不召唤；ab1 Talent 归既有 TalentGrant）
//   6e6d14006d8e9514b83a6c99e572081c Quail（隐藏 EmperorsChildren 战术 CombatElixir ctx50 · 单行 ta30 点定 · ca20 doHeal 固定 2）
// 口径：真池 CardDatabase.Load + live truth；POS = 真手牌 RuleCore.PlayCard 自然打出（GOF18 真部署并点定友方；Quail 真战术点定友方）。
// 计数：_atomKit 旧字段语义不变：executions 每卡每次 1 · steps 每行 1 · buffed/applied/stunned 恒 0 · declined 仅整卡 0 次实际回血 · drift 仅运行期投影不符。
//       v15 独立诊断 StructuredAtomHealFixedCallsForTest=HealUnit 调用次数；StructuredAtomHealFixedActualForTest=实际回血点数之和（满血/溢疗/corrupt/残骸 0）。
//       fired=healHits（实际回血>0 的行数，0/1）；⛔ 不读写 v14 专属 StructuredAtomEcHealCallsForTest/Actual（本文件每段都断言其恒 0）。
// 仅 Editor L1 实现级自测；ownerprobe 绿只是内环快测，Unity 权威由主对话复跑。0 RNG / 0 新存储 / 不改旧 v1–v14 断言。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B510_AtomHealFixed_Assert
{
    const string Tag = "B510ATOMHEAL";
    const int SeedBase = 510000;
    const string Lane = "heal_fixed";
    const string IdG = "GOF18";
    const string IdQ = "6e6d14006d8e9514b83a6c99e572081c";
    const string Sawbonez = "b4d6d186eb95a3f468013c5be649ee3b";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static int HCalls { get { return RuleCore.StructuredAtomHealFixedCallsForTest; } }
    static int HActual { get { return RuleCore.StructuredAtomHealFixedActualForTest; } }
    static int ECalls { get { return RuleCore.StructuredAtomEcHealCallsForTest; } }
    static int EActual { get { return RuleCore.StructuredAtomEcHealActualForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift + " calls=" + HCalls + " actual=" + HActual + " ecCalls=" + ECalls + " ecHealed=" + EActual; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest(); }
    static bool ZeroAll() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && HCalls == 0 && HActual == 0 && ECalls == 0 && EActual == 0; }
    sealed class Kit { public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, Calls, Actual, ECalls, EActual; }
    static Kit Now() { return new Kit { Exec = Exec, Applied = Applied, Stunned = Stunned, Buffed = Buffed, Steps = Steps, Declined = Declined, Drift = Drift, Calls = HCalls, Actual = HActual, ECalls = ECalls, EActual = EActual }; }
    static bool SameKit(Kit a, Kit b) { return a.Exec == b.Exec && a.Applied == b.Applied && a.Stunned == b.Stunned && a.Buffed == b.Buffed && a.Steps == b.Steps && a.Declined == b.Declined && a.Drift == b.Drift && a.Calls == b.Calls && a.Actual == b.Actual && a.ECalls == b.ECalls && a.EActual == b.EActual; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "exec" + Signed(a.Exec - b.Exec) + " steps" + Signed(a.Steps - b.Steps) + " buffed" + Signed(a.Buffed - b.Buffed) + " applied" + Signed(a.Applied - b.Applied) + " stunned" + Signed(a.Stunned - b.Stunned) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " calls" + Signed(a.Calls - b.Calls) + " actual" + Signed(a.Actual - b.Actual) + " ecCalls" + Signed(a.ECalls - b.ECalls) + " ecHealed" + Signed(a.EActual - b.EActual); }
    /// <summary>本 lane 一次执行的计数增量：旧 kit 的 buffed/applied/stunned/drift 与 v14 EC 计数恒 0。</summary>
    static bool Delta(Kit b, Kit a, int ex, int st, int dec, int calls, int actual)
    {
        return a.Exec - b.Exec == ex && a.Steps - b.Steps == st && a.Declined - b.Declined == dec && a.Calls - b.Calls == calls && a.Actual - b.Actual == actual
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Buffed - b.Buffed == 0 && a.Drift - b.Drift == 0 && a.ECalls - b.ECalls == 0 && a.EActual - b.EActual == 0;
    }

    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B510_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Prey(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 1, hp, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B510_HERO0") }, new List<CardDef> { Hero("B510_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static int FirstFreeSlot(PlayerState p) { for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; if (p.Board[s] == null) return s; } return -1; }
    /// <summary>真手牌自然打出点定单位（GOF18）：先部署再在 RuleCore.PlayCardCore 里对单位自身发 Rally(chosen)。</summary>
    static int PlayTargetedUnit(BattleContext ctx, CardDef card, UnitState chosen, out int placed)
    {
        placed = -1; if (ctx == null || card == null) return -999;
        int slot = FirstFreeSlot(ctx.Players[0]); if (slot < 0) return -998;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, slot, out placed, chosen); RuleCore.PumpActionQueues(ctx); return code;
    }
    /// <summary>真手牌自然打出点定战术（Quail）：chosen=玩家点定；成本 0。</summary>
    static int PlayTacticHand(BattleContext ctx, CardDef card, UnitState chosen)
    {
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out _, chosen); RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, keyword, chosen, out fired); }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void FullRound(BattleContext ctx) { EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" tr=").Append(TraitCount(u)).Append(" kw[");
        foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(',');
        sb.Append(']'); return sb.ToString();
    }
    static int HealEventCount(BattleContext ctx, int from)
    {
        int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n++; } return n;
    }
    static int HealEventAmount(BattleContext ctx, int from)
    {
        int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n += e.Amount; } return n;
    }
    static string HealEventsText(BattleContext ctx, int from)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) sb.Append("[p").Append(e.Player).Append(" slot").Append(e.Slot).Append(" inst=").Append(e.InstanceId).Append(" card=").Append(e.CardId).Append(" amt=").Append(e.Amount).Append("]"); }
        return sb.ToString();
    }
    static int BoardCount(BattleContext ctx, int p) { int n = 0; foreach (var u in ctx.Players[p].Board) if (u != null) n++; return n; }
    static bool BoardHasCardId(BattleContext ctx, string cardId)
    {
        for (int p = 0; p < 2; p++) foreach (var u in ctx.Players[p].Board) if (u != null && u.Card != null && u.Card.Id == cardId) return true;
        return false;
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 10) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 320) s = s.Substring(0, 320); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // ==================================================================================================
    //  DATA：全池精确认领面、旧 v1–v14 快照/谓词不被抢、邻形未收、绑定表不扩
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy") == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest("stimulation") == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("cruelty") == 720,
            "data.bindings.rallyStillUnboundOldSixUnchanged", "rally=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("rally"));
        foreach (var id in new[] { IdG, IdQ })
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsHealFixedForTest(c);
            var snap = RuleCore.StructuredAtomHealFixedSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data." + id + ".ownedByV15OnlySnapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length) + " " + Counters());
            R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)), "data." + id + ".genericV1toV5SnapshotFrozenEmpty", "generic=" + RuleCore.StructuredAtomSnapshotForTest(c).Length);
            R.Ok(Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)),
                "data." + id + ".oldLaneSpecificSnapshotsEmpty", "v6/v7/v8/v12/v13/v14 empty");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "rally") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ecstasy") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "stimulation") && !RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c)
                && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) && !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && !RuleCore.StructuredAtomOwnsTacticDamageRowsForTest(c)
                && !RuleCore.StructuredAtomOwnsPositiveStatsTacticForTest(c) && !RuleCore.StructuredAtomOwnsFixedDamageBodyForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c),
                "data." + id + ".oldV1toV14PredicatesAllReject", "old lanes must not claim v15 card " + Counters());
        }
        var sg = RuleCore.StructuredAtomHealFixedSnapshotForTest(Get(pool, IdG))[0];
        R.Ok(!string.IsNullOrEmpty(sg.CardId) && sg.CardId == IdG && sg.Name == "Painboy Sniklaw" && sg.Lane == Lane && sg.Atom == "Heal" && sg.Keyword == "rally" && sg.TriggerNumber == 0 && sg.Amount == 3,
            "data.GOF18.snapshot.header", "id=" + sg.CardId + " name=" + sg.Name + " lane=" + sg.Lane + " atom=" + sg.Atom + " kw=" + (sg.Keyword ?? "null") + " trig=" + sg.TriggerNumber + " amount=" + sg.Amount);
        R.Ok(ArrS(sg.StepKinds) == "Heal" && Arr(sg.StepAmounts) == "3" && ArrS(sg.StepTargetShapes) == "ta30_chosen" && Arr(sg.StepMelee) == "0" && Arr(sg.StepRanged) == "0" && Arr(sg.StepArmour) == "0" && Arr(sg.StepHealth) == "0" && Arr(sg.StepTraits) == "0" && Arr(sg.StepTraitValues) == "0" && Arr(sg.StepDormantMelee) == "0" && Arr(sg.StepDormantRanged) == "0" && Arr(sg.StepExpiry) == "0",
            "data.GOF18.snapshot.stepsOnlyHeal3NoTraitStatsExpiry", "kinds=" + ArrS(sg.StepKinds) + " amt=" + Arr(sg.StepAmounts) + " shape=" + ArrS(sg.StepTargetShapes) + " tr=" + Arr(sg.StepTraits) + " exp=" + Arr(sg.StepExpiry));
        var sq = RuleCore.StructuredAtomHealFixedSnapshotForTest(Get(pool, IdQ))[0];
        R.Ok(!string.IsNullOrEmpty(sq.CardId) && sq.CardId == IdQ && sq.Name == "Quail" && sq.Lane == Lane && sq.Atom == "Heal" && sq.Keyword == null && sq.TriggerNumber == 0 && sq.Amount == 2,
            "data.Quail.snapshot.header", "id=" + sq.CardId + " name=" + sq.Name + " lane=" + sq.Lane + " atom=" + sq.Atom + " kw=" + (sq.Keyword ?? "null") + " trig=" + sq.TriggerNumber + " amount=" + sq.Amount);
        R.Ok(ArrS(sq.StepKinds) == "Heal" && Arr(sq.StepAmounts) == "2" && ArrS(sq.StepTargetShapes) == "ta30_chosen" && Arr(sq.StepMelee) == "0" && Arr(sq.StepTraits) == "0" && Arr(sq.StepExpiry) == "0",
            "data.Quail.snapshot.stepsOnlyHeal2", "kinds=" + ArrS(sq.StepKinds) + " amt=" + Arr(sq.StepAmounts) + " shape=" + ArrS(sq.StepTargetShapes));
        R.Ok(RuleCore.StructuredAtomKeywordForCardForTest(Get(pool, IdG)) == "rally" && RuleCore.StructuredAtomKeywordForCardForTest(Get(pool, IdQ)) == null,
            "data.keywordForCard.GOF18rally.QuailNull", "G=" + (RuleCore.StructuredAtomKeywordForCardForTest(Get(pool, IdG)) ?? "null") + " Q=" + (RuleCore.StructuredAtomKeywordForCardForTest(Get(pool, IdQ)) ?? "null"));
        R.Ok(!RuleCore.StructuredAtomOwnsHealFixedForTest(null) && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(null)), "data.nullCard.rejected", "ok");
        // 全池精确认领集合（不认卡号只认形状，但事实表只登记两张已核卡）
        int laneCount = 0; var laneIds = new List<string>();
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && RuleCore.StructuredAtomOwnsHealFixedForTest(pool[i])) { laneCount++; laneIds.Add(pool[i].Id); }
        laneIds.Sort(StringComparer.Ordinal);
        R.Ok(laneCount == 2 && string.Join(",", laneIds.ToArray()) == IdQ + "," + IdG, "data.pool.exactClaimSet.onlyQuailAndGOF18", "n=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()));
        // 旧 owner 仍在原位（抽查）：AM70 = B02 旧 DH；TAU12/TL27 = v13；EC18/EC24 = v14；SAU47 = v13 战术；AM14 = v12
        var am70 = Get(pool, "AM70"); var tau12 = Get(pool, "TAU12"); var tl27 = Get(pool, "TL27"); var ec18 = Get(pool, "EC18"); var ec24 = Get(pool, "EC24"); var sau47 = Get(pool, "SAU47"); var am14 = Get(pool, "AM14");
        R.Ok(am70 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(am70, "rally") && !RuleCore.StructuredAtomOwnsHealFixedForTest(am70), "data.old.AM70.oldDamageHealRallyStillOwns.notV15", "AM70 old DH rally owner unchanged");
        R.Ok(tau12 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(tau12) && !RuleCore.StructuredAtomOwnsHealFixedForTest(tau12) && tl27 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(tl27) && !RuleCore.StructuredAtomOwnsHealFixedForTest(tl27), "data.old.TAU12_TL27.v13RallyAddTraitStillOwns.notV15", "v13 rally untouched");
        R.Ok(sau47 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(sau47) && !RuleCore.StructuredAtomOwnsHealFixedForTest(sau47), "data.old.SAU47.v13TacticStillOwns.notV15", "v13 tactic untouched");
        R.Ok(ec18 != null && RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(ec18) && !RuleCore.StructuredAtomOwnsHealFixedForTest(ec18) && ec24 != null && RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(ec24) && !RuleCore.StructuredAtomOwnsHealFixedForTest(ec24), "data.old.EC18_EC24.v14EcHealStillOwns.notV15", "v14 EC heal untouched");
        R.Ok(am14 != null && RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(am14) && !RuleCore.StructuredAtomOwnsHealFixedForTest(am14), "data.old.AM14.v12StillOwns.notV15", "v12 untouched");
        // 邻形 / 其它 clean-param Heal 行：不是本 lane（多行同 ability / 兄弟行未闭合 / 触发不同 / 目标形状不同 / EC715 禁收）
        string[] neighbors = { "ASH50", "BL49", "DA41", "TL43", "TL40", "UM86", "DA5", "GOF80", "AM70", "EC19", "EC21", "SW14", "TL9", "DA12", "AM48", "SOR41", "SAU54", "SW60", "EC42", Sawbonez, "6e4f9040e8cc59641a32f29e33ea4cbc", "AM21", "AM8", "DA22", "GSC2", "DA65", "SOR30", "SOR20", "SOR2", "SAU37", "TAU65", "TL74", "UM29", "UM65", "UM87", "8f35df0536e4f7e4d86f3885e2597404", "f104d4c21abe84546abc9365d9eda8dd", "30007162b68992e41a422f2061705b65", "7831725387c8a774dbdf5b6492d928e0" };
        int stolen = 0; var stolenIds = new List<string>();
        for (int i = 0; i < neighbors.Length; i++) { var c = Get(pool, neighbors[i]); if (c != null && (RuleCore.StructuredAtomOwnsHealFixedForTest(c) || !Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)))) { stolen++; stolenIds.Add(neighbors[i]); } }
        R.Ok(stolen == 0, "data.neighborsAndCleanRows.notClaimedByV15", "stolen=" + string.Join(",", stolenIds.ToArray()));
        R.Ok(ZeroAll(), "data.scan.noCountersNoDriftNoHealNoEc", Counters());
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard
    // ==================================================================================================
    static void PosGof18NaturalWoundedCapped(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var card = Get(pool, IdG); var allyCard = Get(pool, "AM12");
        var ally = Place(ctx, 0, BoardSlots.Right, 1, allyCard); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (card == null || allyCard == null || ally == null || enemy == null) { R.Ok(false, "pos.GOF18wounded.setup", "missing pool/card/unit"); return; }
        ally.Health = 1;
        string enemy0 = Stats(enemy), h00 = Stats(h0), h10 = Stats(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hd00 = ctx.Tally.HealDoneOf(0), hd10 = ctx.Tally.HealDoneOf(1), dh0 = RuleCore.StructuredDamageHealExecutionsForTest, board0 = BoardCount(ctx, 0); Kit k0 = Now();
        R.Ok(ally.Health == 1 && ally.MaxHealth == 3 && ally.IsAlive && TempCount(ally) == 0 && TraitCount(ally) == 0 && k0.Exec == 0, "pos.GOF18wounded.baseline.all1of3AliveNoTempTrait", Stats(ally));
        int placed; int code = PlayTargetedUnit(ctx, card, ally, out placed);
        var carrier = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && placed != BoardSpec.WarlordSlot && carrier != null && carrier.Card != null && carrier.Card.Id == IdG && p0.Energy == energy0 - 5 && p0.Hand.Count == 0 && p0.Discard.Count == 0,
            "pos.GOF18wounded.naturalPlayCard.deploysCost5.chosenFriendlyUnit", "code=" + code + " placed=" + placed + " energy=" + energy0 + "→" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        if (carrier == null) { R.Ok(false, "pos.GOF18wounded.carrierMissing", "placed=" + placed); return; }
        R.Ok(carrier.IsAlive && !carrier.IsRemnant && carrier.Attack == 6 && carrier.RangedAttack == 3 && carrier.Armor == 0 && carrier.Health == 6 && carrier.MaxHealth == 6 && TempCount(carrier) == 0 && TraitCount(carrier) == 0 && carrier.Has("rally"),
            "pos.GOF18wounded.carrier.base6_3_0_6_staticRallyNoBuff", Stats(carrier));
        R.Ok(ally.IsAlive && ally.Health == 3 && ally.MaxHealth == 3 && ally.Attack == 2 && ally.RangedAttack == 3 && ally.Armor == 0 && TempCount(ally) == 0 && TraitCount(ally) == 0,
            "pos.GOF18wounded.chosenFriendlyHealed1to3_actual2capped.declared3", Stats(ally));
        R.Ok(Stats(enemy) == enemy0 && Stats(h0) == h00 && Stats(h1) == h10 && Stats(ally) == "Flamer Trooper atk=2 rng=3 arm=0 hp=3/3 alive=1 rem=0 tmp=0 tr=0 kw[blast=1,duty=1,]", "pos.GOF18wounded.bystandersEnemyWarlordsUntouched.allyOnlyHealthChanged", Stats(ally) + " || " + Stats(enemy));
        R.Ok(BoardCount(ctx, 0) == board0 + 1 && !BoardHasCardId(ctx, Sawbonez) && p0.Hand.Count == 0 && p1.Hand.Count == 0, "pos.GOF18wounded.dormantSummonSawbonezNotCast.noExtraUnit", "p0Board=" + BoardCount(ctx, 0) + " sawbonezOnBoard=" + BoardHasCardId(ctx, Sawbonez) + " p0Hand=" + p0.Hand.Count);
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 2), "pos.GOF18wounded.counters.exec1_steps1_declined0_calls1_actual2.buffedAppliedStunnedEcZero", KitDelta(k0, Now()));
        R.Ok(k0.Drift == 0 && Drift == 0, "pos.GOF18wounded.noDrift", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.GOF18wounded.zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        int hc = HealEventCount(ctx, al0), ha = HealEventAmount(ctx, al0);
        R.Ok(hc == 1 && ha == 2 && ctx.Tally.HealDoneOf(0) - hd00 == 2 && ctx.Tally.HealDoneOf(1) == hd10 && HealEventsText(ctx, al0).Contains("inst=" + ally.InstanceId + " card=Flamer Trooper amt=2") && HealEventsText(ctx, al0).Contains("p0 "),
            "pos.GOF18wounded.oneHealEventViaHealUnit.amount2.tallyHealDone2", "events=" + hc + " sum=" + ha + " tally=" + (ctx.Tally.HealDoneOf(0) - hd00) + " " + HealEventsText(ctx, al0));
        R.Ok(RuleCore.StructuredDamageHealExecutionsForTest == dh0, "pos.GOF18wounded.oldDamageHealOwnerNotRun.singleOwner", "oldDhDelta=" + (RuleCore.StructuredDamageHealExecutionsForTest - dh0));
        int i0 = LogIdx(ctx, ev0, "原子引擎[Heal]·GOF18·rally·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[Heal]·GOF18·rally：v15 固定治疗结算完成 1 步（healHits=1，实际治疗=2）");
        string L0 = i0 >= 0 && i0 < ctx.Events.Count ? ctx.Events[i0] : "";
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("ca20 doHeal 固定治疗 3 · ta30_chosen 点定 Flamer Trooper") && L0.Contains("Health 1/3→3/3 实际治疗=2") && L0.Contains("本lane累计 healCalls=1 healed=2") && L0.Contains("休眠 summon 仅入闸/投影、⛔不召唤"), "pos.GOF18wounded.atomLogs.step0ThenSummaryOnly", Tail(ctx, ev0, 8));
        ResetMine();
    }
    static void PosGof18NaturalFullAmount(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, IdG); var ally = Place(ctx, 0, BoardSlots.Right, 2, Prey("B510_ALLY6", 6));
        if (card == null || ally == null) { R.Ok(false, "pos.GOF18fullAmount.setup", "missing"); return; }
        ally.Health = 2; string h00 = Stats(h0), h10 = Stats(h1);
        int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0); Kit k0 = Now();
        int placed; int code = PlayTargetedUnit(ctx, card, ally, out placed);
        R.Ok(code == RuleCodes.OK && placed >= 0 && ally.IsAlive && ally.Health == 5 && ally.MaxHealth == 6 && ally.Health - 2 == 3 && TempCount(ally) == 0 && TraitCount(ally) == 0 && Stats(h0) == h00 && Stats(h1) == h10,
            "pos.GOF18fullAmount.natural.wounded2of6Healed3to5of6.fullDeclared3NotOverMax", "code=" + code + " placed=" + placed + " " + Stats(ally));
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 3), "pos.GOF18fullAmount.counters.exec1_steps1_calls1_actual3", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 3 && ctx.Tally.HealDoneOf(0) - hd0 == 3, "pos.GOF18fullAmount.rngSame.oneHealEvent3.tally3", HealEventsText(ctx, al0));
        ResetMine();
    }
    static void PosGof18NaturalFullHealth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, IdG); var ally = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "AM12"));
        if (card == null || ally == null) { R.Ok(false, "pos.GOF18fullHealth.setup", "missing"); return; }
        R.Ok(ally.Health == ally.MaxHealth && ally.Health == 3, "pos.GOF18fullHealth.baselineAtMax", Stats(ally));
        string ally0 = Stats(ally), h00 = Stats(h0), h10 = Stats(h1), enemy0 = ""; var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5")); if (enemy != null) enemy0 = Stats(enemy);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), energy0 = p0.Energy; Kit k0 = Now();
        int placed; int code = PlayTargetedUnit(ctx, card, ally, out placed);
        R.Ok(code == RuleCodes.OK && placed >= 0 && p0.Energy == energy0 - 5 && Stats(ally) == ally0 && ally.Health == 3 && ally.MaxHealth == 3, "pos.GOF18fullHealth.naturalPlayedClaimed.targetStays3of3", "code=" + code + " placed=" + placed + " " + Stats(ally));
        R.Ok(Delta(k0, Now(), 1, 1, 1, 1, 0), "pos.GOF18fullHealth.counters.exec1_steps1_declined1_calls1_actual0.fullButStepsCounted", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && ctx.Tally.HealDoneOf(0) == hd0 && Stats(h0) == h00 && Stats(h1) == h10 && (enemy == null || Stats(enemy) == enemy0), "pos.GOF18fullHealth.zeroRng.noHealEvent.noTally.othersUntouched", HealEventsText(ctx, al0));
        int i0 = LogIdx(ctx, ev0, "原子引擎[Heal]·GOF18·rally·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[Heal]·GOF18·rally：v15 固定治疗结算完成 1 步（healHits=0，实际治疗=0）");
        string L0 = i0 >= 0 && i0 < ctx.Events.Count ? ctx.Events[i0] : "";
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("Health 3/3→3/3 实际治疗=0") && L0.Contains("healed=0") && L0.Contains("healCalls=1 healed=0"), "pos.GOF18fullHealth.atomLogs.actual0declined1", L0);
        ResetMine();
    }
    static void PosGof18NaturalFriendlyWarlord(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 13); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, IdG);
        if (card == null) { R.Ok(false, "pos.GOF18warlord.setup", "missing"); return; }
        int max0 = h0.MaxHealth; h0.Health = max0 - 4; string h10 = Stats(h1);
        int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1); Kit k0 = Now();
        int placed; int code = PlayTargetedUnit(ctx, card, h0, out placed);
        R.Ok(code == RuleCodes.OK && placed >= 0 && h0.IsAlive && h0.Health == max0 - 1 && h0.MaxHealth == max0 && Stats(h1) == h10, "pos.GOF18warlord.natural.chosenFriendlyWarlordHealed3", "code=" + code + " placed=" + placed + " hero0=" + h0.Health + "/" + h0.MaxHealth + " (was " + (max0 - 4) + ")");
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 3), "pos.GOF18warlord.counters.exec1_steps1_calls1_actual3", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 3 && ctx.Tally.HealDoneOf(0) - hd0 == 3 && ctx.Tally.HealDoneOf(1) == hd1 && HealEventsText(ctx, al0).Contains("p0 slot" + BoardSpec.WarlordSlot), "pos.GOF18warlord.oneHealEventHeroSlot.tallyToOwner0", HealEventsText(ctx, al0));
        ResetMine();
    }
    static void PosQuailNaturalWounded(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var p1 = ctx.Players[1]; var h0 = p0.Warlord; var h1 = p1.Warlord;
        var card = Get(pool, IdQ); var allyCard = Get(pool, "AM12");
        var ally = Place(ctx, 0, BoardSlots.Right, 1, allyCard); var enemy = Place(ctx, 1, BoardSlots.Right, 1, Get(pool, "SW5"));
        if (card == null || allyCard == null || ally == null || enemy == null) { R.Ok(false, "pos.QuailWounded.setup", "missing"); return; }
        ally.Health = 1; string enemy0 = Stats(enemy), h00 = Stats(h0), h10 = Stats(h1);
        int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), disc0 = p0.Discard.Count, dh0 = RuleCore.StructuredDamageHealExecutionsForTest; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card, ally);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && p0.Board[BoardSpec.WarlordSlot] == h0, "pos.QuailWounded.naturalTacticPlayed.cost0.landsNoSlot.discard1", "code=" + code + " energy=" + p0.Energy + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count);
        R.Ok(ally.IsAlive && ally.Health == 3 && ally.MaxHealth == 3 && ally.Attack == 2 && ally.RangedAttack == 3 && ally.Armor == 0 && TempCount(ally) == 0 && TraitCount(ally) == 0,
            "pos.QuailWounded.chosenFriendlyHealed1to3_actual2", Stats(ally));
        R.Ok(Stats(enemy) == enemy0 && Stats(h0) == h00 && Stats(h1) == h10 && Stats(ally) == "Flamer Trooper atk=2 rng=3 arm=0 hp=3/3 alive=1 rem=0 tmp=0 tr=0 kw[blast=1,duty=1,]", "pos.QuailWounded.bystandersEnemyWarlordsUntouched", Stats(ally) + " || " + Stats(enemy));
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 2), "pos.QuailWounded.counters.exec1_steps1_declined0_calls1_actual2.buffedAppliedStunnedEcZero", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && k0.Drift == 0 && Drift == 0, "pos.QuailWounded.zeroRngNoDrift", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " " + Counters());
        R.Ok(HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 2 && ctx.Tally.HealDoneOf(0) - hd0 == 2 && HealEventsText(ctx, al0).Contains("inst=" + ally.InstanceId + " card=Flamer Trooper amt=2"), "pos.QuailWounded.oneHealEventViaHealUnit.amount2.tally2", HealEventsText(ctx, al0));
        R.Ok(RuleCore.StructuredDamageHealExecutionsForTest == dh0, "pos.QuailWounded.oldDamageHealOwnerNotRun.singleOwner", "oldDhDelta=" + (RuleCore.StructuredDamageHealExecutionsForTest - dh0));
        int i0 = LogIdx(ctx, ev0, "原子引擎[Heal]·" + IdQ + "·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[Heal]·" + IdQ + "·tactic：v15 固定治疗结算完成 1 步（healHits=1，实际治疗=2）");
        string L0 = i0 >= 0 && i0 < ctx.Events.Count ? ctx.Events[i0] : "";
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("ca20 doHeal 固定治疗 2 · ta30_chosen 点定 Flamer Trooper") && L0.Contains("Health 1/3→3/3 实际治疗=2") && L0.Contains("healCalls=1 healed=2"), "pos.QuailWounded.atomLogs.step0ThenSummaryOnly", L0 + " || " + Tail(ctx, ev0, 8));
        ResetMine();
    }
    static void PosQuailNaturalFullHealth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, IdQ); var ally = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, "AM12"));
        if (card == null || ally == null) { R.Ok(false, "pos.QuailFullHealth.setup", "missing"); return; }
        string ally0 = Stats(ally), h00 = Stats(h0), h10 = Stats(h1);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), energy0 = p0.Energy, disc0 = p0.Discard.Count; Kit k0 = Now();
        int code = PlayTacticHand(ctx, card, ally);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 && p0.Hand.Count == 0 && p0.Discard.Count == disc0 + 1 && ally.Health == 3 && ally.MaxHealth == 3 && Stats(ally) == ally0, "pos.QuailFullHealth.naturalPlayedClaimed.targetStays3of3", "code=" + code + " " + Stats(ally));
        R.Ok(Delta(k0, Now(), 1, 1, 1, 1, 0), "pos.QuailFullHealth.counters.exec1_steps1_declined1_calls1_actual0.fullButStepsCounted", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && ctx.Tally.HealDoneOf(0) == hd0 && Stats(h0) == h00 && Stats(h1) == h10, "pos.QuailFullHealth.zeroRng.noHealEvent.noTally.othersUntouched", HealEventsText(ctx, al0));
        int i0 = LogIdx(ctx, ev0, "原子引擎[Heal]·" + IdQ + "·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[Heal]·" + IdQ + "·tactic：v15 固定治疗结算完成 1 步（healHits=0，实际治疗=0）");
        string L0 = i0 >= 0 && i0 < ctx.Events.Count ? ctx.Events[i0] : "";
        R.Ok(i0 >= 0 && i1 > i0 && CountLog(ctx, ev0, "原子引擎[") == 2 && L0.Contains("Health 3/3→3/3 实际治疗=0") && L0.Contains("healed=0") && L0.Contains("healCalls=1 healed=0"), "pos.QuailFullHealth.atomLogs.actual0declined1", L0);
        ResetMine();
    }
    static void PosQuailNaturalFriendlyWarlord(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 22); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, IdQ);
        if (card == null) { R.Ok(false, "pos.QuailWarlord.setup", "missing"); return; }
        int max0 = h0.MaxHealth; h0.Health = max0 - 3; string h10 = Stats(h1);
        int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), hd1 = ctx.Tally.HealDoneOf(1); Kit k0 = Now();
        int code = PlayTacticHand(ctx, card, h0);
        R.Ok(code == RuleCodes.OK && h0.IsAlive && h0.Health == max0 - 1 && h0.MaxHealth == max0 && Stats(h1) == h10, "pos.QuailWarlord.natural.chosenFriendlyWarlordHealed2", "code=" + code + " hero0=" + h0.Health + "/" + h0.MaxHealth + " (was " + (max0 - 3) + ")");
        R.Ok(Delta(k0, Now(), 1, 1, 0, 1, 2), "pos.QuailWarlord.counters.exec1_steps1_calls1_actual2", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 2 && ctx.Tally.HealDoneOf(0) - hd0 == 2 && ctx.Tally.HealDoneOf(1) == hd1 && HealEventsText(ctx, al0).Contains("p0 slot" + BoardSpec.WarlordSlot), "pos.QuailWarlord.oneHealEventHeroSlot.tallyToOwner0", HealEventsText(ctx, al0));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：重复打出 / 上限 / 永久无残留 / 自疗 / 督军残骸空死 corrupt / Synapse
    // ==================================================================================================
    static void EdgeGof18RepeatOverflowAndPermanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, IdG); var ally = Place(ctx, 0, BoardSlots.Right, 3, Prey("B510_ALLY6R", 6)); var other = Place(ctx, 0, BoardSlots.Right, 2, Prey("B510_OTHER", 5));
        if (card == null || ally == null || other == null) { R.Ok(false, "edge.GOF18repeat.setup", "missing"); return; }
        ally.Health = 1; other.Health = 2; string other0 = Stats(other), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), energy0 = p0.Energy, units0 = BoardCount(ctx, 0); int placed1, placed2, placed3;
        Kit k0 = Now();
        int c1 = PlayTargetedUnit(ctx, card, ally, out placed1); Kit k1 = Now();
        R.Ok(c1 == RuleCodes.OK && placed1 >= 0 && ally.Health == 4 && ally.MaxHealth == 6 && Delta(k0, k1, 1, 1, 0, 1, 3) && p0.Energy == energy0 - 5, "edge.GOF18repeat.firstPlay.heal3_1to4of6.cost5", Stats(ally) + " | " + KitDelta(k0, k1));
        int c2 = PlayTargetedUnit(ctx, card, ally, out placed2); Kit k2 = Now();
        R.Ok(c2 == RuleCodes.OK && placed2 >= 0 && placed2 != placed1 && ally.Health == 6 && ally.MaxHealth == 6 && Delta(k1, k2, 1, 1, 0, 1, 2) && p0.Energy == energy0 - 10, "edge.GOF18repeat.secondPlay.overflowDeclared3Actual2_capped6of6", Stats(ally) + " | " + KitDelta(k1, k2));
        int c3 = PlayTargetedUnit(ctx, card, ally, out placed3); Kit k3 = Now();
        R.Ok(c3 == RuleCodes.OK && placed3 >= 0 && placed3 != placed1 && placed3 != placed2 && ally.Health == 6 && ally.MaxHealth == 6 && Delta(k2, k3, 1, 1, 1, 1, 0) && p0.Energy == energy0 - 15, "edge.GOF18repeat.thirdPlayAtFull.actual0declined1_stillExecStepCall", Stats(ally) + " | " + KitDelta(k2, k3));
        R.Ok(Delta(k0, k3, 3, 3, 1, 3, 5) && Exec == 3 && Steps == 3 && HCalls == 3 && HActual == 5 && Declined == 1, "edge.GOF18repeat.cumulative.exec3_steps3_calls3_actual5_declined1", KitDelta(k0, k3));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 2 && HealEventAmount(ctx, al0) == 5 && ctx.Tally.HealDoneOf(0) - hd0 == 5 && HealEventsText(ctx, al0).Contains("amt=3") && HealEventsText(ctx, al0).Contains("amt=2"), "edge.GOF18repeat.rngSame.twoHealEvents3then2NoneAtFull.tally5", HealEventsText(ctx, al0));
        R.Ok(Stats(other) == other0 && Stats(h1) == h10 && other.Health == 2, "edge.GOF18repeat.otherFriendlyNeverChosenUntouched", Stats(other));
        R.Ok(BoardCount(ctx, 0) == units0 + 3 && !BoardHasCardId(ctx, Sawbonez) && p0.Hand.Count == 0 && TempCount(ally) == 0, "edge.GOF18repeat.threeCarriersOnly.dormantSummonNeverCastNoTempBuff", "units " + units0 + "→" + BoardCount(ctx, 0) + " sawbonez=" + BoardHasCardId(ctx, Sawbonez));
        string healedState = Stats(ally); Kit kFull = Now(); int evAfter = ctx.Events.Count;
        FullRound(ctx);
        R.Ok(ctx.Active == 0 && ally.IsAlive && ally.Health == 6 && ally.MaxHealth == 6 && Stats(ally) == healedState && SameKit(kFull, Now()) && CountLog(ctx, evAfter, "原子引擎[") == 0 && other.Health == 2,
            "edge.GOF18repeat.afterFullRound.healIsPermanentCurrentHealthOnly.noExtraCountsNoTemp", Stats(ally) + " | " + KitDelta(kFull, Now()));
        ResetMine();
    }
    static void EdgeQuailRepeatOverflowAndPermanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 41); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, IdQ); var ally = Place(ctx, 0, BoardSlots.Right, 3, Prey("B510_QALLY5", 5)); var other = Place(ctx, 0, BoardSlots.Right, 2, Prey("B510_QOTHER", 5));
        if (card == null || ally == null || other == null) { R.Ok(false, "edge.QuailRepeat.setup", "missing"); return; }
        ally.Health = 1; other.Health = 2; string other0 = Stats(other), h00 = Stats(h0), h10 = Stats(h1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), energy0 = p0.Energy, disc0 = p0.Discard.Count; Kit k0 = Now();
        int c1 = PlayTacticHand(ctx, card, ally); Kit k1 = Now();
        R.Ok(c1 == RuleCodes.OK && ally.Health == 3 && ally.MaxHealth == 5 && Delta(k0, k1, 1, 1, 0, 1, 2) && p0.Energy == energy0, "edge.QuailRepeat.firstPlay.heal2_1to3of5.cost0", Stats(ally) + " | " + KitDelta(k0, k1));
        int c2 = PlayTacticHand(ctx, card, ally); Kit k2 = Now();
        R.Ok(c2 == RuleCodes.OK && ally.Health == 5 && ally.MaxHealth == 5 && Delta(k1, k2, 1, 1, 0, 1, 2) && p0.Energy == energy0, "edge.QuailRepeat.secondPlay.capped5of5_actual2", Stats(ally) + " | " + KitDelta(k1, k2));
        int c3 = PlayTacticHand(ctx, card, ally); Kit k3 = Now();
        R.Ok(c3 == RuleCodes.OK && ally.Health == 5 && ally.MaxHealth == 5 && Delta(k2, k3, 1, 1, 1, 1, 0) && p0.Discard.Count == disc0 + 3 && p0.Energy == energy0, "edge.QuailRepeat.thirdPlayAtFull.actual0declined1.discard3.cost0", Stats(ally) + " | " + KitDelta(k2, k3) + " discard=" + p0.Discard.Count);
        R.Ok(Delta(k0, k3, 3, 3, 1, 3, 4) && Exec == 3 && Steps == 3 && HCalls == 3 && HActual == 4 && Declined == 1, "edge.QuailRepeat.cumulative.exec3_steps3_calls3_actual4_declined1", KitDelta(k0, k3));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 2 && HealEventAmount(ctx, al0) == 4 && ctx.Tally.HealDoneOf(0) - hd0 == 4 && Stats(other) == other0 && Stats(h0) == h00 && Stats(h1) == h10, "edge.QuailRepeat.rngSame.twoHealEvents2plus2.tally4.othersUntouched", HealEventsText(ctx, al0));
        string healedState = Stats(ally); Kit kFull = Now(); int evAfter = ctx.Events.Count;
        FullRound(ctx);
        R.Ok(ctx.Active == 0 && ally.IsAlive && ally.Health == 5 && ally.MaxHealth == 5 && Stats(ally) == healedState && SameKit(kFull, Now()) && CountLog(ctx, evAfter, "原子引擎[") == 0 && other.Health == 2,
            "edge.QuailRepeat.afterFullRound.healIsPermanentCurrentHealthOnly.noExtraCountsNoTemp", Stats(ally) + " | " + KitDelta(kFull, Now()));
        ResetMine();
    }
    static void EdgeDirectSelfHealAndSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) GOF18 直接关键词入口 chosen==carrier 自疗：ta30 不排除自己；载体带 Synapse 也不让路（部队 Rally 口径同 v8/v12/v13）
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 50); var carrier = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, IdG)); if (carrier == null) { R.Ok(false, "edge.GOF18self.setup", "missing"); return; }
          carrier.Health = 2; carrier.AddKeyword(KeywordTable.Synapse, 1); int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectKeyword(ctx, carrier, "rally", carrier, out fired);
          R.Ok(claimed && fired == 1 && carrier.Health == 5 && carrier.MaxHealth == 6 && Delta(k0, Now(), 1, 1, 0, 1, 3) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 3 && HealEventsText(ctx, al0).Contains("inst=" + carrier.InstanceId),
              "edge.GOF18directSelf.wounded2to5.synapseCarrierStillHealedUnitRallyNoGuard", "claimed=" + claimed + " fired=" + fired + " " + Stats(carrier) + " " + KitDelta(k0, Now())); }
        // (b) Quail 战术正文 chosen 带 Synapse ⇒ 计数前让回旧复读路（false / fired0 / 零计数零状态零 RNG / 仅一条让路日志）
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 51); var card = Get(pool, IdQ); var target = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_SYN", 5)); if (card == null || target == null) { R.Ok(false, "edge.QuailSynapse.setup", "missing"); return; }
          target.Health = 1; target.AddKeyword(KeywordTable.Synapse, 1); string before = Stats(target); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; int fired = -1;
          bool claimed = DirectTactic(ctx, 0, card, target, out fired);
          R.Ok(!claimed && fired == 0 && ZeroAll() && Stats(target) == before && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && CountLog(ctx, ev0, "原子引擎[") == 1 && CountLog(ctx, ev0, "chosen 带突触（Synapse）") == 1 && CountLog(ctx, ev0, "v15 固定治疗结算完成") == 0,
              "edge.QuailSynapse.chosenSynapseYieldsOldRepeatRoute.zeroCountsZeroStateZeroHeal", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Tail(ctx, ev0, 4)); }
        // (c) 同一 Quail 目标去掉 Synapse（新局同类单位）⇒ 正常认领并治疗 2
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 52); var card = Get(pool, IdQ); var target = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_NOSYN", 5)); if (card == null || target == null) { R.Ok(false, "edge.QuailNoSynapse.setup", "missing"); return; }
          target.Health = 1; int ri0 = ctx.RandomNumbersIndex, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectTactic(ctx, 0, card, target, out fired);
          R.Ok(claimed && fired == 1 && target.Health == 3 && target.MaxHealth == 5 && Delta(k0, Now(), 1, 1, 0, 1, 2) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 2,
              "edge.QuailDirectNoSynapse.claimedFired1.healed1to3Actual2", "claimed=" + claimed + " fired=" + fired + " " + Stats(target) + " " + KitDelta(k0, Now())); }
        ResetMine();
    }
    static void EdgeNullDeadRemnantCorrupt(OwnerAssertReporter R, List<CardDef> pool)
    {
        // (a) GOF18 chosen=null（autoPlay 等不带目标的入口）：合法空表，进执行/步骤，不调 HealUnit
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 60); var carrier = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, IdG)); if (carrier == null) { R.Ok(false, "edge.GOF18null.setup", "missing"); return; }
          string before = Stats(carrier); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectKeyword(ctx, carrier, "rally", null, out fired);
          R.Ok(claimed && fired == 0 && Stats(carrier) == before && Delta(k0, Now(), 1, 1, 1, 0, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "ta30_chosen 空表（chosen=null）") >= 0 && CountLog(ctx, ev0, "原子引擎[") == 2,
              "edge.GOF18nullChosen.claimedFired0.exec1_steps1_declined1_noHealCallNoEvent", "claimed=" + claimed + " fired=" + fired + " " + KitDelta(k0, Now()) + " " + Tail(ctx, ev0, 3)); }
        // (b) Quail chosen=null：同上
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 61); var card = Get(pool, IdQ); if (card == null) { R.Ok(false, "edge.Quailnull.setup", "missing"); return; }
          int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectTactic(ctx, 0, card, null, out fired);
          R.Ok(claimed && fired == 0 && Delta(k0, Now(), 1, 1, 1, 0, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "ta30_chosen 空表（chosen=null）") >= 0 && CountLog(ctx, ev0, "原子引擎[") == 2,
              "edge.QuailNullChosen.claimedFired0.exec1_steps1_declined1_noHealCallNoEvent", "claimed=" + claimed + " fired=" + fired + " " + KitDelta(k0, Now()) + " " + Tail(ctx, ev0, 3)); }
        // (c) 已死目标（IsAlive=false，不在场）：不调 HealUnit、不治、declined1；GOF18 与 Quail 各一
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 62); var carrier = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, IdG)); var dead = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_DEADG", 5)); if (carrier == null || dead == null) { R.Ok(false, "edge.GOF18dead.setup", "missing"); return; }
          dead.Health = 0; string before = Stats(dead); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectKeyword(ctx, carrier, "rally", dead, out fired);
          R.Ok(claimed && fired == 0 && Stats(dead) == before && !dead.IsAlive && Delta(k0, Now(), 1, 1, 1, 0, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "已不在场（IsAlive=false）") >= 0,
              "edge.GOF18deadChosen.notHealed.calls0_actual0_declined1.stateUntouched", "claimed=" + claimed + " fired=" + fired + " " + Stats(dead) + " " + KitDelta(k0, Now())); }
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 63); var card = Get(pool, IdQ); var dead = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_DEADQ", 5)); if (card == null || dead == null) { R.Ok(false, "edge.Quaildead.setup", "missing"); return; }
          dead.Health = 0; string before = Stats(dead); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectTactic(ctx, 0, card, dead, out fired);
          R.Ok(claimed && fired == 0 && Stats(dead) == before && !dead.IsAlive && Delta(k0, Now(), 1, 1, 1, 0, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "已不在场（IsAlive=false）") >= 0,
              "edge.QuailDeadChosen.notHealed.calls0_actual0_declined1.stateUntouched", "claimed=" + claimed + " fired=" + fired + " " + Stats(dead) + " " + KitDelta(k0, Now())); }
        // (d) 残骸（仍在场 inPlay、1/1 满血）：ta30 不排除残骸，照进 HealUnit，但已满血 ⇒ actual0 / 残骸仍1/1 / 无 Heal 事件；declined1
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 64); var carrier = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, IdG)); var rem = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_REM", 1)); if (carrier == null || rem == null) { R.Ok(false, "edge.GOF18remnant.setup", "missing"); return; }
          rem.IsRemnant = true; string before = Stats(rem); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectKeyword(ctx, carrier, "rally", rem, out fired);
          R.Ok(claimed && fired == 0 && rem.IsRemnant && rem.Health == 1 && rem.MaxHealth == 1 && Stats(rem) == before && Delta(k0, Now(), 1, 1, 1, 1, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "（残骸）") >= 0 && LogIdx(ctx, ev0, "实际治疗=0") >= 0,
              "edge.GOF18remnantChosen.inPlayFull1of1_noActualHeal_calls1_actual0_declined1_remUnchanged", "claimed=" + claimed + " fired=" + fired + " " + Stats(rem) + " " + KitDelta(k0, Now())); }
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 65); var card = Get(pool, IdQ); var rem = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_REMQ", 1)); if (card == null || rem == null) { R.Ok(false, "edge.Quailremnant.setup", "missing"); return; }
          rem.IsRemnant = true; string before = Stats(rem); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectTactic(ctx, 0, card, rem, out fired);
          R.Ok(claimed && fired == 0 && rem.IsRemnant && rem.Health == 1 && rem.MaxHealth == 1 && Stats(rem) == before && Delta(k0, Now(), 1, 1, 1, 1, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "（残骸）") >= 0 && LogIdx(ctx, ev0, "实际治疗=0") >= 0,
              "edge.QuailRemnantChosen.inPlayFull1of1_noActualHeal_calls1_actual0_declined1_remUnchanged", "claimed=" + claimed + " fired=" + fired + " " + Stats(rem) + " " + KitDelta(k0, Now())); }
        // (e) corrupt：HealUnit 第二道闸拒收，扣血前返回0；调用计入 calls，实际0，无事件，declined1
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 66); var carrier = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, IdG)); var t = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_CORRUPT", 6)); if (carrier == null || t == null) { R.Ok(false, "edge.GOF18corrupt.setup", "missing"); return; }
          t.Health = 1; t.AddKeyword("corrupt", 1); string before = Stats(t); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectKeyword(ctx, carrier, "rally", t, out fired);
          R.Ok(claimed && fired == 0 && Stats(t) == before && t.Health == 1 && Delta(k0, Now(), 1, 1, 1, 1, 0) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && LogIdx(ctx, ev0, "Tried to heal corrupt unit") >= 0 && LogIdx(ctx, ev0, "实际治疗=0") >= 0,
              "edge.GOF18corruptChosen.healUnitRefuses.calls1_actual0_declined1_healthStays1", "claimed=" + claimed + " fired=" + fired + " " + Stats(t) + " " + KitDelta(k0, Now())); }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：错入口/错词、真值漂移矩阵、运行期投影漂移矩阵、还原后重新认领
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 90); var gof = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, IdG)); var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_NEGALLY", 5)); var dummy = Place(ctx, 0, BoardSlots.Right, 2, Get(pool, "SW5"));
        var qcard = Get(pool, IdQ);
        if (gof == null || ally == null || dummy == null || qcard == null) { R.Ok(false, "neg.entrances.setup", "missing"); return; }
        ally.Health = 1; string b = Stats(gof) + " || " + Stats(ally) + " || " + Stats(dummy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        string[] wrongG = { "ecstasy", "stimulation", "cruelty", "regiment", "penitence", "ambush", "strike", "codex", "" }; bool any = false; int fired;
        for (int i = 0; i < wrongG.Length; i++) { fired = -1; if (DirectKeyword(ctx, gof, wrongG[i], ally, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.GOF18.wrongKeyword." + (wrongG[i] == "" ? "empty" : wrongG[i]) + ".notClaimedNoFired", "kw=" + wrongG[i] + " fired=" + fired); }
        fired = -1; if (DirectKeyword(ctx, gof, null, ally, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.GOF18.nullKeyword.notClaimed", "fired=" + fired);
        string[] wrongOnDummy = { "rally", "RALLY", "ecstasy", "regiment", "strike" }; bool anyDummy = false;
        for (int i = 0; i < wrongOnDummy.Length; i++) { fired = -1; if (DirectKeyword(ctx, dummy, wrongOnDummy[i], ally, out fired)) anyDummy = true; R.Ok(fired == 0 || fired == -1, "neg.dummyCarrier.keyword." + wrongOnDummy[i] + ".notClaimedByV15", "kw=" + wrongOnDummy[i] + " fired=" + fired); }
        fired = -1; bool kOnTactic = DirectKeyword(ctx, dummy, "rally", ally, out fired); R.Ok(!kOnTactic && fired == 0, "neg.keywordRallyOnNonHealCarrier.notClaimed", "claimed=" + kOnTactic + " fired=" + fired);
        fired = -1; bool tOnUnit = DirectTactic(ctx, 0, Get(pool, IdG), gof, out fired); R.Ok(!tOnUnit && fired == 0, "neg.tacticEntryRejectsUnitGOF18", "claimed=" + tOnUnit + " fired=" + fired);
        fired = -1; bool tNull = DirectTactic(ctx, 0, null, ally, out fired); R.Ok(!tNull && fired == 0, "neg.tacticEntryNullCardRejected", "claimed=" + tNull + " fired=" + fired);
        fired = -1; bool kNullCarrier = DirectKeyword(ctx, null, "rally", ally, out fired); R.Ok(!kNullCarrier && fired == 0, "neg.keywordEntryNullCarrierRejected", "claimed=" + kNullCarrier + " fired=" + fired);
        R.Ok(!any && !anyDummy && ZeroAll() && Stats(gof) + " || " + Stats(ally) + " || " + Stats(dummy) == b && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
            "neg.wrongEntrances.all.zeroStateZeroCountsZeroRngZeroLogsZeroHeal", "anyWrong=" + any + " anyDummy=" + anyDummy + " " + Counters());
        fired = -1; bool ok = DirectKeyword(ctx, gof, "rally", ally, out fired);
        R.Ok(ok && fired == 1 && Exec == 1 && Steps == 1 && HCalls == 1 && HActual == 3 && ECalls == 0 && EActual == 0 && ally.Health == 4 && gof.Health == 6, "neg.sanity.afterNegativesDirectCorrectKeywordOnlyGOF18HealsNoEcPollution", "claimed=" + ok + " fired=" + fired + " " + Counters() + " ally=" + ally.Health);
        ResetMine();
    }

    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int ab, int lg) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Ab == ab && bs[i].Lg == lg && !bs[i].IsHandBuff) return bs[i]; return null; }
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_Index(int i, string field, int v) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondInject() { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (list.Count > 0) throw new InvalidOperationException("conditions fixture expected empty"); list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_SummonFlag(int idx, string field, int v) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], v); return () => fi.SetValue(arr[idx], old); }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
        bool isG = id == IdG; string keyword = "rally";
        var carrier = isG ? Place(ctx, 0, BoardSlots.Right, 0, card) : null;
        var target = Place(ctx, 0, BoardSlots.Right, 1, Prey("B510_DRIFT_TGT", 6));
        if (card == null || target == null || (isG && carrier == null)) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        target.Health = 1; string before = Stats(target) + " || " + (carrier != null ? Stats(carrier) : "-"); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            if (isG) claimed = DirectKeyword(ctx, carrier, keyword, target, out fired); else claimed = DirectTactic(ctx, 0, card, target, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = Stats(target) + " || " + (carrier != null ? Stats(carrier) : "-");
        R.Ok(err == null && !claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && HCalls == 0 && HActual == 0 && ECalls == 0 && EActual == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
            "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " stateSame=" + (after == before) + (after == before ? "" : " before=" + before + " after=" + after));
        bool restored = RuleCore.StructuredAtomOwnsHealFixedForTest(card);
        R.Ok(restored && Drift == 1 && Exec == 0 && Steps == 0 && Declined == 0 && HCalls == 0 && HActual == 0 && after == before, "neg.runtimeDrift." + name + ".restoredClaimsAgain.zeroRunCounters", Counters() + " restored=" + restored);
        ResetMine();
    }
    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 100;
        // ── GOF18（Rally 部队入口）──
        RuntimeDriftCase(R, pool, s++, "GOF18.targeted1to0", IdG, RM_Targeted(0));
        RuntimeDriftCase(R, pool, s++, "GOF18.index.row0.Ca20to21", IdG, RM_Index(0, "Ca", 21));
        RuntimeDriftCase(R, pool, s++, "GOF18.index.row0.Trigger0to1", IdG, RM_Index(0, "Trigger", 1));
        RuntimeDriftCase(R, pool, s++, "GOF18.index.row0.Pa0to1", IdG, RM_Index(0, "Pa", 1));
        RuntimeDriftCase(R, pool, s++, "GOF18.index.row1(talent).Ca100to101", IdG, RM_Index(1, "Ca", 101));
        RuntimeDriftCase(R, pool, s++, "GOF18.index.row1(talent).Trigger46to47", IdG, RM_Index(1, "Trigger", 47));
        RuntimeDriftCase(R, pool, s++, "GOF18.crit.row0.TargetsAffected30to10", IdG, RM_Crit(0, 0, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, s++, "GOF18.crit.row0.FriendlyUnits0to1", IdG, RM_Crit(0, 0, "FriendlyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "GOF18.crit.row0.MaxTargets0to1", IdG, RM_Crit(0, 0, "MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "GOF18.crit.row0.PlayerTurn-1to1", IdG, RM_Crit(0, 0, "PlayerTurn", 1));
        RuntimeDriftCase(R, pool, s++, "GOF18.heal.min3to4", IdG, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 4, Max = 3, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "GOF18.heal.max3to4", IdG, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 3, Max = 4, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "GOF18.heal.valueOptions0to90", IdG, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 3, Max = 3, ValueOptions = 90 } }));
        RuntimeDriftCase(R, pool, s++, "GOF18.heal.missing", IdG, RM_HealReplace(new CardDef.AbilityHealSpec[0]));
        RuntimeDriftCase(R, pool, s++, "GOF18.heal.extraAtSiblingTruthRow.ab1lg0", IdG, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 3, Max = 3, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 1, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "GOF18.heal.extraOutsideTruth.ab1lg1", IdG, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 3, Max = 3, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 1, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "GOF18.dmg.row0.Min0to1", IdG, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "GOF18.dmg.row1(talent).Max0to1", IdG, RM_Dmg(1, 0, "Max", 1));
        RuntimeDriftCase(R, pool, s++, "GOF18.mana.injectAt0,0", IdG, RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, s++, "GOF18.conditions.inject", IdG, RM_CondInject());
        RuntimeDriftCase(R, pool, s++, "GOF18.buffs.extraRow", IdG, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1 } }));
        RuntimeDriftCase(R, pool, s++, "GOF18.buffs.mapMissing", IdG, RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, s++, "GOF18.summon.row0.idsChanged", IdG, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "GOF18.summon.row1(talent).idsEmptied", IdG, RM_SummonIds(1, new string[0]));
        RuntimeDriftCase(R, pool, s++, "GOF18.summon.row0.isForEnemy0to1", IdG, RM_SummonFlag(0, "IsForEnemy", 1));
        // ── Quail（战术正文入口）──
        RuntimeDriftCase(R, pool, s++, "Quail.targeted1to0", IdQ, RM_Targeted(0));
        RuntimeDriftCase(R, pool, s++, "Quail.index.row0.Ca20to21", IdQ, RM_Index(0, "Ca", 21));
        RuntimeDriftCase(R, pool, s++, "Quail.index.row0.Trigger0to1", IdQ, RM_Index(0, "Trigger", 1));
        RuntimeDriftCase(R, pool, s++, "Quail.index.row0.Pa0to1", IdQ, RM_Index(0, "Pa", 1));
        RuntimeDriftCase(R, pool, s++, "Quail.crit.row0.TargetsAffected30to20", IdQ, RM_Crit(0, 0, "TargetsAffected", 20));
        RuntimeDriftCase(R, pool, s++, "Quail.crit.row0.EnemyUnits0to1", IdQ, RM_Crit(0, 0, "EnemyUnits", 1));
        RuntimeDriftCase(R, pool, s++, "Quail.crit.row0.IncludeHero0to1", IdQ, RM_Crit(0, 0, "IncludeHero", 1));
        RuntimeDriftCase(R, pool, s++, "Quail.crit.row0.MaxTargets0to1", IdQ, RM_Crit(0, 0, "MaxTargets", 1));
        RuntimeDriftCase(R, pool, s++, "Quail.heal.min2to1", IdQ, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "Quail.heal.max2to3", IdQ, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 3, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "Quail.heal.valueOptions0to90", IdQ, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 2, ValueOptions = 90 } }));
        RuntimeDriftCase(R, pool, s++, "Quail.heal.missing", IdQ, RM_HealReplace(new CardDef.AbilityHealSpec[0]));
        RuntimeDriftCase(R, pool, s++, "Quail.heal.wrongRow.ab1lg0", IdQ, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 1, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "Quail.heal.extraOutsideTruth.ab0lg1", IdQ, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, s++, "Quail.dmg.row0.Min0to1", IdQ, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, s++, "Quail.dmg.row0.Type0to3", IdQ, RM_Dmg(0, 0, "Type", 3));
        RuntimeDriftCase(R, pool, s++, "Quail.mana.injectAt0,0", IdQ, RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, s++, "Quail.conditions.inject", IdQ, RM_CondInject());
        RuntimeDriftCase(R, pool, s++, "Quail.buffs.extraRow", IdQ, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, HealthChange = 3 } }));
        RuntimeDriftCase(R, pool, s++, "Quail.buffs.mapMissing", IdQ, RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, s++, "Quail.summon.neutral.idsEmptiedToX", IdQ, RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, s++, "Quail.summon.neutral.createAtPos0to1", IdQ, RM_SummonFlag(0, "CreateAtPos", 1));
        ResetMine();
    }

    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = RuleCore.StructuredAtomOwnsHealFixedForTest(card);
        Action undo = null; bool claimed = false; string err = null;
        try { undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = RuleCore.StructuredAtomOwnsHealFixedForTest(card); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        bool restored = RuleCore.StructuredAtomOwnsHealFixedForTest(card);
        R.Ok(err == null && before && !claimed && restored && ZeroAll() && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(card)) == false, "neg.truthDrift." + name + ".silentRejectZeroCountersZeroDrift.restoredClaimsAgain",
            "err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed + " restored=" + restored + " " + Counters());
        ResetMine();
    }
    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        foreach (var id in new[] { IdG, IdQ })
        {
            var card = Get(pool, id);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsHealFixedForTest(card); }, delegate(string path) { ResetMine(); });
            R.Ok(bad.Count == 0 && ZeroAll(), "neg.truthMatrix." + id + ".allAbilityTreeLeavesRejectedSilently", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
        }
        ResetMine();
        // 矩阵不覆盖的数组元素与卡级字段：手工逐例（突变→静默 false→还原→再认领）
        TruthDriftCase(R, pool, "GOF18.summon.unitsToSummon0Changed", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[0].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "GOF18.targeted1to0", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 0; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "GOF18.cardType0to10", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "GOF18.hasActiveAbility0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "GOF18.hasAlternativeAbility0to1", IdG, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
        TruthDriftCase(R, pool, "Quail.targeted1to0", IdQ, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 0; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "Quail.cardType20to0", IdQ, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 0; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "Quail.hasActiveAbility0to1", IdQ, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "Quail.hasAlternativeAbility0to1", IdQ, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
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
            R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null, "host.reflection.mutators.ready", "buff=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosGof18NaturalWoundedCapped(R, pool); PosGof18NaturalFullAmount(R, pool); PosGof18NaturalFullHealth(R, pool); PosGof18NaturalFriendlyWarlord(R, pool); PosQuailNaturalWounded(R, pool); PosQuailNaturalFullHealth(R, pool); PosQuailNaturalFriendlyWarlord(R, pool); });
            R.Section("EDGE", delegate { EdgeGof18RepeatOverflowAndPermanent(R, pool); EdgeQuailRepeatOverflowAndPermanent(R, pool); EdgeDirectSelfHealAndSynapse(R, pool); EdgeNullDeadRemnantCorrupt(R, pool); });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
