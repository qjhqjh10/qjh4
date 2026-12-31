// B509_AtomEcUnits_Assert.cs — 会话499 · 原子引擎 v14：W3-EC 第一刀 lane `keyword_unit_ec_actions`
//   EC18 Glittering Myriad Infractor · Stimulation710：ca40 +1近战/+1远程永久 → ca20 固定自疗1（首个 Heal 原子，唯一口 RuleCore.HealUnit；truth row1 buff残键不读）
//   EC24 Slaanesh's Spawn · Cruelty720：ca40 +1近战永久 → ca40 AddTrait460 flank tv0 永久（TbApplyTrait TbPerm；truth row1 休眠 melee+1 只入闸/投影，绝不施加第二次攻）
// 口径：真池 CardDatabase.Load + live truth；POS=真手牌 RuleCore.PlayCard（ASH56 Inspiring Legacy 真战术点选己方 EC18 激发 Stimulation710）与真部署 EC24 + 真 DeclareAttack 打伤敌方督军（HurtCore→FireTriggerOnSide(cruelty)→HasFx||Atom→FireTriggerAt→Pilot→Atom）。
// 计数：_atomKit 旧字段语义不变：executions 每卡每次1 · steps 每行1 · buffed=成功 Scb/Tb 次数 · applied/stunned恒0 · declined仅fired==0 · drift仅运行期投影不符。
//       Heal 独立诊断：StructuredAtomEcHealCallsForTest=HealUnit调用次数；StructuredAtomEcHealActualForTest=实际回血点数之和（满血/溢疗0）。fired=buffHits+实际回血>0的行数。
// 仅 Editor L1 实现级自测；ownerprobe 绿只是内环快测，Unity 权威由主对话复跑。0 RNG/0 新存储/不改旧断言。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B509_AtomEcUnits_Assert
{
    const string Tag = "B509ATOMEC";
    const int SeedBase = 509000;
    const string Lane = "keyword_unit_ec_actions";
    const string Id18 = "EC18", Id24 = "EC24", Stim = "stimulation", Cruel = "cruelty", Tact = "ASH56";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static int ECalls { get { return RuleCore.StructuredAtomEcHealCallsForTest; } }
    static int EHealed { get { return RuleCore.StructuredAtomEcHealActualForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift + " healCalls=" + ECalls + " healed=" + EHealed; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomEcForTest(); }
    static bool ZeroAll() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && ECalls == 0 && EHealed == 0; }
    sealed class Kit { public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, Calls, Healed; }
    static Kit Now() { return new Kit { Exec = Exec, Applied = Applied, Stunned = Stunned, Buffed = Buffed, Steps = Steps, Declined = Declined, Drift = Drift, Calls = ECalls, Healed = EHealed }; }
    static bool SameKit(Kit a, Kit b) { return a.Exec == b.Exec && a.Applied == b.Applied && a.Stunned == b.Stunned && a.Buffed == b.Buffed && a.Steps == b.Steps && a.Declined == b.Declined && a.Drift == b.Drift && a.Calls == b.Calls && a.Healed == b.Healed; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "exec" + Signed(a.Exec - b.Exec) + " steps" + Signed(a.Steps - b.Steps) + " buffed" + Signed(a.Buffed - b.Buffed) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " healCalls" + Signed(a.Calls - b.Calls) + " healed" + Signed(a.Healed - b.Healed); }
    static bool Delta(Kit b, Kit a, int ex, int st, int bu, int dec, int calls, int healed)
    {
        return a.Exec - b.Exec == ex && a.Steps - b.Steps == st && a.Buffed - b.Buffed == bu && a.Declined - b.Declined == dec && a.Calls - b.Calls == calls && a.Healed - b.Healed == healed
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Drift - b.Drift == 0;
    }

    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B509_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B509_HERO0") }, new List<CardDef> { Hero("B509_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static int PlayTacticHand(BattleContext ctx, CardDef card, UnitState chosen)
    {
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out _, chosen); RuleCore.PumpActionQueues(ctx); return code;
    }
    static int DeployHand(BattleContext ctx, CardDef card, out int placed)
    {
        placed = -1; int slot = -1;
        for (int s = 0; s < BoardSpec.Size; s++) { if (s == BoardSpec.WarlordSlot) continue; if (ctx.Players[0].Board[s] == null) { slot = s; break; } }
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, slot, out placed); RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, keyword, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void FullRound(BattleContext ctx) { EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" kw[");
        foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(',');
        sb.Append("] te[");
        if (u.TraitEffects != null) for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r == null) continue; sb.Append(r.Trait).Append('/').Append(r.TraitValue).Append("/tb").Append(r.TimingBits).Append("/ext").Append(r.Extrinsic ? 1 : 0).Append("/w2").Append(r.StructuredW2 ? 1 : 0).Append(';'); }
        sb.Append(']'); return sb.ToString();
    }
    static string SnapshotState(BattleContext ctx, UnitState carrier) { return Stats(carrier) + " || " + Stats(ctx.Players[0].Warlord) + " || " + Stats(ctx.Players[1].Warlord); }
    static int RecCount(UnitState u, string key, int timingBits)
    {
        int n = 0; if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic && r.StructuredW2) n++; }
        return n;
    }
    static UnitState.TraitEffectRecord LastRec(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = u.TraitEffects.Count - 1; i >= 0; i--) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic && r.StructuredW2) return r; }
        return null;
    }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 10) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 260) s = s.Substring(0, 260); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("penitence") == 130 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy") == 715, "data.bindings.firstFourUnchanged", "regiment/penitence/ambush/ecstasy");
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest(Stim) == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("Stimulation") == 710, "data.bind.stimulation710", "=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(Stim));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest(Cruel) == 720 && RuleCore.StructuredAtomTriggerOfKeywordForTest("Cruelty") == 720, "data.bind.cruelty720", "=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(Cruel));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("strike") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("") == -1, "data.bind.notAddedRallyStrike", "rally/strike/empty=-1");
        foreach (var id in new[] { Id18, Id24 })
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c);
            var snap = RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c);
            R.Ok(c != null && owns && snap != null && snap.Length == 1, "data." + id + ".ownedByV14OnlySnapshot1", "owns=" + owns + " snap=" + (snap == null ? -1 : snap.Length));
            R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)), "data." + id + ".genericV1toV5SnapshotFrozenEmpty", "generic=" + RuleCore.StructuredAtomSnapshotForTest(c).Length);
            R.Ok(Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)), "data." + id + ".oldLaneSpecificSnapshotsEmpty", "v6/v7/v8/v12/v13 empty");
            R.Ok(RuleCore.StructuredAtomKeywordForCardForTest(c) == (id == Id18 ? Stim : Cruel), "data." + id + ".genericKeywordForCard", "kw=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
        }
        string[] ids = { Id18, Id24 }; string[] atoms = { "AddStats+Heal", "AddStats+AddTrait" }; string[] kws = { Stim, Cruel }; int[] trigs = { 710, 720 }; int[][] amts = { new[] { 0, 1 }, new[] { 0, 0 } }; int[][] mel = { new[] { 1, 0 }, new[] { 1, 0 } }; int[][] rng = { new[] { 1, 0 }, new[] { 0, 0 } }; int[][] trn = { new[] { 0, 0 }, new[] { 0, 460 } }; int[][] dm = { new[] { 0, 0 }, new[] { 0, 1 } };
        for (int k = 0; k < 2; k++)
        {
            var s = RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(Get(pool, ids[k]))[0];
            R.Ok(s.CardId == ids[k] && s.Lane == Lane && s.Atom == atoms[k] && s.Keyword == kws[k] && s.TriggerNumber == trigs[k] && s.Amount == 0, "data." + ids[k] + ".snapshot.header", "lane=" + s.Lane + " atom=" + s.Atom + " kw=" + s.Keyword + " trig=" + s.TriggerNumber);
            R.Ok(ArrS(s.StepKinds) == (k == 0 ? "AddStats/Heal" : "AddStats/AddTrait") && Arr(s.StepAmounts) == Arr(amts[k]) && Arr(s.StepMelee) == Arr(mel[k]) && Arr(s.StepRanged) == Arr(rng[k]) && Arr(s.StepTraits) == Arr(trn[k]) && Arr(s.StepDormantMelee) == Arr(dm[k]) && Arr(s.StepExpiry) == "0/0", "data." + ids[k] + ".snapshot.stepsPayloadsDormant",
                "kinds=" + ArrS(s.StepKinds) + " amt=" + Arr(s.StepAmounts) + " mel=" + Arr(s.StepMelee) + " rng=" + Arr(s.StepRanged) + " tr=" + Arr(s.StepTraits) + " dm=" + Arr(s.StepDormantMelee) + " exp=" + Arr(s.StepExpiry));
        }
        int laneCount = 0; var laneIds = new List<string>();
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(pool[i])) { laneCount++; laneIds.Add(pool[i].Id); }
        laneIds.Sort(StringComparer.Ordinal);
        R.Ok(laneCount == 2 && string.Join(",", laneIds.ToArray()) == "EC18,EC24", "data.pool.exactClaimSet.EC18_EC24", "n=" + laneCount + " ids=" + string.Join(",", laneIds.ToArray()));
        // 旧 lane 认领面冻结（抽查）：EC25/EC5/EC7 仍归 v1–v5；v12 AM14；v13 SAU47；均不被 v14 抢
        var ec25 = Get(pool, "EC25"); var ec5 = Get(pool, "EC5"); var ec7 = Get(pool, "EC7"); var am14 = Get(pool, "AM14"); var sau47 = Get(pool, "SAU47");
        R.Ok(ec25 != null && RuleCore.StructuredAtomOwnsKeywordForTest(ec25, "ecstasy") && RuleCore.StructuredAtomSnapshotForTest(ec25).Length == 1 && RuleCore.StructuredAtomSnapshotForTest(ec25)[0].Lane == "keyword_unit" && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(ec25), "data.old.EC25.v3StillOwns.notV14", "ec25");
        R.Ok(ec5 != null && RuleCore.StructuredAtomOwnsKeywordForTest(ec5, "ecstasy") && RuleCore.StructuredAtomSnapshotForTest(ec5).Length == 1 && RuleCore.StructuredAtomSnapshotForTest(ec5)[0].Atom == "FixedDamage" && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(ec5), "data.old.EC5.v1StillOwns.notV14", "ec5");
        R.Ok(ec7 != null && RuleCore.StructuredAtomOwnsKeywordForTest(ec7, "ecstasy") && RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(ec7) && RuleCore.StructuredAtomSnapshotForTest(ec7)[0].Lane == "keyword_unit_addstats_friendly" && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(ec7), "data.old.EC7.v5StillOwns.notV14", "ec7");
        R.Ok(am14 != null && RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(am14) && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(am14), "data.old.AM14.v12Untouched", "am14");
        R.Ok(sau47 != null && RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(sau47) && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(sau47), "data.old.SAU47.v13Untouched", "sau47");
        string[] notOurs = { "EC13", "EC14", "EC6", "EC8", "EC35", "EC15", "EC21", "EC19", "EC10", "EC22", "EC26", "EC5", "EC7", "EC25", "EC3", "EC23", "EC55", "EC56", "EC57", "EC30", "EC12", "EC28", "EC31", "EC20" };
        int stolen = 0; var stolenIds = new List<string>();
        for (int i = 0; i < notOurs.Length; i++) { var c = Get(pool, notOurs[i]); if (c != null && (RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || !Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)))) { stolen++; stolenIds.Add(notOurs[i]); } }
        R.Ok(stolen == 0, "data.neighborsAndOldOwners.notClaimedByV14", "stolen=" + string.Join(",", stolenIds.ToArray()));
        R.Ok(ZeroAll(), "data.scan.noCounters", Counters());
    }

    // ==================================================================================================
    //  POS：真发射链。EC18 = 真手牌零费战术 ASH56 Inspiring Legacy 点选己方 EC18；EC24 = 真部署 + 真 DeclareAttack 打伤敌方督军
    // ==================================================================================================
    static void PosEc18FullHealth(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 10); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        var card = Get(pool, Id18); var tactic = Get(pool, Tact);
        var target = Place(ctx, 0, BoardSlots.Right, 0, card); var foe = Place(ctx, 1, BoardSlots.Right, 0, Get(pool, "SW5"));
        if (card == null || tactic == null || target == null || foe == null) { R.Ok(false, "pos.EC18full.setup", "missing pool/card/unit"); return; }
        string foeB = Stats(foe), h0B = Stats(h0), h1B = Stats(h1); int energy0 = p0.Energy, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        R.Ok(target.Attack == 2 && target.RangedAttack == 2 && target.Armor == 0 && target.Health == 3 && target.MaxHealth == 3 && target.Has(Stim) && TempCount(target) == 0 && k0.Exec == 0, "pos.EC18full.baseStatsAndKeyword", Stats(target));
        int code = PlayTacticHand(ctx, tactic, target);
        R.Ok(code == RuleCodes.OK && p0.Energy == energy0 && p0.Hand.Count == 0, "pos.EC18full.realTacticPlayedTargetingOwnEC18.cost0", "code=" + code + " energy=" + p0.Energy + " hand=" + p0.Hand.Count);
        R.Ok(target.IsAlive && target.Attack == 3 && target.RangedAttack == 3 && target.Armor == 0 && target.Health == 3 && target.MaxHealth == 3, "pos.EC18full.row0AddStatsApplied.row1HealAtFullActual0.maxHealthUnchanged", Stats(target));
        R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 1, 0), "pos.EC18full.counters.exec1_steps2_buffed1_healCalls1_healed0", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.EC18full.zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(Stats(foe) == foeB && Stats(h0) == h0B && Stats(h1) == h1B, "pos.EC18full.bystandersEnemyWarlordsUntouched", Stats(foe) + " | " + Stats(h0) + " | " + Stats(h1));
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·EC18·stimulation·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[Heal]·EC18·stimulation·step1"), i2 = LogIdx(ctx, ev0, "原子引擎[AddStats+Heal]·EC18·stimulation：v14 EC 两步");
        R.Ok(i0 >= 0 && i1 > i0 && i2 > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.EC18full.atomLogs.step0ThenHealStep1ThenSummary3", Tail(ctx, ev0, 8));
        string L0 = i0 >= 0 ? ctx.Events[i0] : "", L1 = i1 >= 0 ? ctx.Events[i1] : "";
        R.Ok(L0.Contains("melee+1 ranged+1 armour+0 health+0") && L0.Contains("Attack 2→3 RangedAttack 2→3") && L1.Contains("实际治疗=0") && L1.Contains("Health 3/3→3/3"), "pos.EC18full.logText.readable", L0 + " || " + L1);
        R.Ok(ctx.Events[i1 >= 0 ? i1 : 0].IndexOf("原子引擎[Heal]", StringComparison.Ordinal) >= 0 && ctx.Events[i1 >= 0 ? i1 : 0].IndexOf("原子引擎[", 5, StringComparison.Ordinal) == -1, "pos.EC18full.healLogNotDoublePrefixedStepName", L1);
        ResetMine();
    }
    static void PosEc18WoundedHeal(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var p0 = ctx.Players[0]; var card = Get(pool, Id18); var tactic = Get(pool, Tact);
        var target = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || tactic == null || target == null) { R.Ok(false, "pos.EC18wounded.setup", "missing"); return; }
        target.Health = 2;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        int code = PlayTacticHand(ctx, tactic, target);
        R.Ok(code == RuleCodes.OK && target.IsAlive && target.Attack == 3 && target.RangedAttack == 3 && target.Armor == 0 && target.Health == 3 && target.MaxHealth == 3, "pos.EC18wounded.realTactic.healActual1CappedAtMax3.maxStays3", "code=" + code + " " + Stats(target));
        R.Ok(Delta(k0, Now(), 1, 2, 1, 0, 1, 1), "pos.EC18wounded.counters.exec1_steps2_buffed1_healCalls1_healed1.fired2", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.EC18wounded.zeroRng", "ri=" + ctx.RandomNumbersIndex);
        int i1 = LogIdx(ctx, ev0, "原子引擎[Heal]·EC18·stimulation·step1");
        R.Ok(i1 >= 0 && ctx.Events[i1].Contains("实际治疗=1") && ctx.Events[i1].Contains("Health 2/3→3/3") && ctx.Events[i1].Contains("healCalls=1 healed=1"), "pos.EC18wounded.healLogActual1", i1 >= 0 ? ctx.Events[i1] : Tail(ctx, ev0));
        ResetMine();
    }
    static void PosEc18StackPermanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30); var p0 = ctx.Players[0]; var card = Get(pool, Id18); var tactic = Get(pool, Tact);
        var target = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || tactic == null || target == null) { R.Ok(false, "pos.EC18stack.setup", "missing"); return; }
        target.Health = 2; int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now();
        int c1 = PlayTacticHand(ctx, tactic, target); Kit k1 = Now();
        R.Ok(c1 == RuleCodes.OK && target.Attack == 3 && target.RangedAttack == 3 && target.Health == 3 && target.MaxHealth == 3 && Delta(k0, k1, 1, 2, 1, 0, 1, 1), "pos.EC18stack.firstPlay.gains+1/+1.heal1", Stats(target) + " | " + KitDelta(k0, k1));
        int c2 = PlayTacticHand(ctx, tactic, target); Kit k2 = Now();
        R.Ok(c2 == RuleCodes.OK && target.Attack == 4 && target.RangedAttack == 4 && target.Armor == 0 && target.Health == 3 && target.MaxHealth == 3, "pos.EC18stack.secondPlay.stacksPermanentAddStats.healAtFull0", Stats(target));
        R.Ok(Delta(k1, k2, 1, 2, 1, 0, 1, 0) && Delta(k0, k2, 2, 4, 2, 0, 2, 1), "pos.EC18stack.counters.secondHealCalls1_actual0.cumulativeExec2_steps4_buffed2", KitDelta(k0, k2));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.EC18stack.zeroRng", "ri=" + ctx.RandomNumbersIndex);
        Kit kb = Now(); int evb = ctx.Events.Count;
        FullRound(ctx);
        R.Ok(target.IsAlive && target.Attack == 4 && target.RangedAttack == 4 && target.Armor == 0 && target.Health == 3 && target.MaxHealth == 3 && SameKit(kb, Now()) && CountLog(ctx, evb, "原子引擎[") == 0, "pos.EC18stack.permanentAcrossFullRound.noExtraCounts", Stats(target) + " | " + KitDelta(kb, Now()));
        ResetMine();
    }
    static void PosEc24Natural(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var p0 = ctx.Players[0]; var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord; var card = Get(pool, Id24);
        if (card == null) { R.Ok(false, "pos.EC24.setupPool", "missing"); return; }
        int energy0 = p0.Energy; int placed; Kit kDep0 = Now();
        int code = DeployHand(ctx, card, out placed);
        var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == Id24 && placed != BoardSpec.WarlordSlot && p0.Energy == energy0 - 3, "pos.EC24.naturalPlayCard.deploys.cost3", "code=" + code + " placed=" + placed + " energy=" + p0.Energy);
        if (u == null) return;
        R.Ok(u.Attack == 3 && u.RangedAttack == 0 && u.Armor == 0 && u.Health == 2 && u.MaxHealth == 2 && u.Has(Cruel) && u.KwValue("flank") == 0 && TempCount(u) == 0 && RecCount(u, "flank", 0) == 0, "pos.EC24.afterDeploy.base3_0_2_0_noFlankYet", Stats(u));
        R.Ok(SameKit(kDep0, Now()) && p0.Energy == energy0 - 3, "pos.EC24.deployOnly.noTriggerNoCounters", KitDelta(kDep0, Now()));
        FullRound(ctx); // 自然过一整轮回到己方回合：新部署单位解除 Exhausted；Cruelty尚未造成任何伤害 ⇒ 仍零计数
        R.Ok(u.IsAlive && u.Attack == 3 && u.RangedAttack == 0 && u.Armor == 0 && u.Health == 2 && u.MaxHealth == 2 && u.KwValue("flank") == 0 && TempCount(u) == 0 && SameKit(kDep0, Now()) && ctx.Active == 0, "pos.EC24.readyNextOwnTurn.stillBaseZeroCounters", Stats(u) + " | active=" + ctx.Active + " " + KitDelta(kDep0, Now()));
        int hp1 = h1.Health, hp0 = h0.Health, ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; Kit k0 = Now();
        int rc = RuleCore.DeclareAttack(ctx, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctx);
        R.Ok(rc == RuleCodes.OK && h1.Health == hp1 - 3 && h1.IsAlive, "pos.EC24.realDeclareAttack.deals3ToEnemyWarlordNotLethal", "rc=" + rc + " hero1 " + hp1 + "→" + h1.Health);
        R.Ok(u.IsAlive && u.Attack == 4 && u.RangedAttack == 0 && u.Armor == 0 && u.Health == 2 && u.MaxHealth == 2 && u.KwValue("flank") == 1 && TempCount(u) == 0, "pos.EC24.crueltyAtom.row0AddStats+1AttackOnlyOnce.row1Trait460FlankPermanent.noTemp", Stats(u));
        R.Ok(RecCount(u, "flank", 0) == 1 && LastRec(u, "flank", 0).TraitValue == 1 && RecCount(u, "flank", 1) == 0, "pos.EC24.traitRecord.flank1_tb0_permanentOnly", Stats(u));
        R.Ok(Delta(k0, Now(), 1, 2, 2, 0, 0, 0), "pos.EC24.counters.exec1_steps2_buffed2.noHeal.dormantMeleeNotCounted", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && h0.IsAlive && h0.Health == hp0, "pos.EC24.zeroRngOwnWarlordUntouchedAlive", "ri=" + ri0 + "→" + ctx.RandomNumbersIndex + " hero0=" + h0.Health + "/" + hp0);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·EC24·cruelty·step0"), i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·EC24·cruelty·step1"), i2 = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·EC24·cruelty：v14 EC 两步");
        R.Ok(i0 >= 0 && i1 > i0 && i2 > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.EC24.atomLogs.step0ThenTraitStep1ThenSummary", Tail(ctx, ev0, 8));
        string L0 = i0 >= 0 ? ctx.Events[i0] : "", L1 = i1 >= 0 ? ctx.Events[i1] : "";
        R.Ok(L0.Contains("Attack 3→4 RangedAttack 0→0") && L1.Contains("trait=460(flank) tv=0") && L1.Contains("休眠 melee+1") && L1.Contains("Attack 4→4 RangedAttack 0→0") && L1.Contains("Has(flank)=True"), "pos.EC24.logText.dormantMeleeNotAppliedAgain", L0 + " || " + L1);
        // 永久 + 下一己方回合真实第二次攻击叠层
        Kit kb = Now(); int evb = ctx.Events.Count;
        FullRound(ctx);
        R.Ok(u.IsAlive && u.Attack == 4 && u.KwValue("flank") == 1 && TempCount(u) == 0 && RecCount(u, "flank", 0) == 1 && SameKit(kb, Now()) && CountLog(ctx, evb, "原子引擎[") == 0, "pos.EC24.permanentAcrossFullRound.noExtraCounts", Stats(u) + " | " + KitDelta(kb, Now()));
        if (!u.IsAlive) { R.Ok(false, "pos.EC24.stopDeadAfterRound", Stats(u)); return; }
        int hp1b = h1.Health; Kit k1 = Now(); int ev1 = ctx.Events.Count;
        int rc2 = RuleCore.DeclareAttack(ctx, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctx);
        R.Ok(rc2 == RuleCodes.OK && h1.Health == hp1b - 4, "pos.EC24.secondNaturalAttack.deals4AfterFirstCruelty", "rc=" + rc2 + " hero1 " + hp1b + "→" + h1.Health);
        var rec2 = LastRec(u, "flank", 0);
        R.Ok(u.IsAlive && u.Attack == 5 && u.KwValue("flank") == 2 && TempCount(u) == 0 && RecCount(u, "flank", 0) == 1 && rec2 != null && rec2.TraitValue == 2 && Delta(k1, Now(), 1, 2, 2, 0, 0, 0), "pos.EC24.secondAttack.stacksAttack5_flank2_singleRecordValue2.exec2_steps4_buffed4_total", Stats(u) + " | " + KitDelta(k1, Now()));
        R.Ok(CountLog(ctx, ev1, "原子引擎[") == 3, "pos.EC24.secondAttack.threeAtomLogs", Tail(ctx, ev1, 6));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeEc18Health1AndHealNoOverMax(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 50); var card = Get(pool, Id18); var tactic = Get(pool, Tact);
        var target = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || tactic == null || target == null) { R.Ok(false, "edge.EC18health1.setup", "missing"); return; }
        target.Health = 1; Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticHand(ctx, tactic, target);
        R.Ok(code == RuleCodes.OK && target.Health == 2 && target.MaxHealth == 3 && target.Attack == 3 && target.RangedAttack == 3 && Delta(k0, Now(), 1, 2, 1, 0, 1, 1) && ctx.RandomNumbersIndex == ri0, "edge.EC18health1.healsExactly1Actual1.max3", Stats(target) + " | " + KitDelta(k0, Now()));
        ResetMine();
    }
    static void EdgeEc24TwoCarriersAndNonTriggerCases(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, Id24);
        if (card == null) { R.Ok(false, "edge.EC24multi.setup", "missing"); return; }
        // 两载体：一次真实攻击各触发一次
        { var ctx = Ctx(pool, SeedBase + 60); var p0 = ctx.Players[0]; var h1 = ctx.Players[1].Warlord; int pa, pb; int ca = DeployHand(ctx, card, out pa); int cb = DeployHand(ctx, card, out pb);
          var a = pa >= 0 ? p0.Board[pa] : null; var b = pb >= 0 ? p0.Board[pb] : null; if (a == null || b == null) { R.Ok(false, "edge.EC24two.setupDeploy", "ca=" + ca + " cb=" + cb); return; }
          FullRound(ctx); Kit k0 = Now(); int hp = h1.Health; int rc = RuleCore.DeclareAttack(ctx, 0, pa, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctx);
          R.Ok(rc == RuleCodes.OK && h1.Health == hp - 3 && a.Attack == 4 && b.Attack == 4 && a.KwValue("flank") == 1 && b.KwValue("flank") == 1 && Delta(k0, Now(), 2, 4, 4, 0, 0, 0), "edge.EC24twoCarriers.oneDamageTriggersBothEachOnce", Stats(a) + " | " + Stats(b) + " | " + KitDelta(k0, Now())); }
        // 敌方回合（Active=1）打伤非行动方 EC24：不触发
        { var ctx = Ctx(pool, SeedBase + 70); var p0 = ctx.Players[0]; int placed; int code = DeployHand(ctx, card, out placed); var u = placed >= 0 ? p0.Board[placed] : null; if (u == null) { R.Ok(false, "edge.EC24enemyTurn.setup", "code=" + code); return; }
          EndAndPump(ctx); Kit k0 = Now(); int ev0 = ctx.Events.Count; int hp = u.Health;
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 1, "B509 offturn"); RuleCore.PumpActionQueues(ctx);
          R.Ok(ctx.Active == 1 && dealt == 1 && u.Health == hp - 1 && u.Attack == 3 && u.KwValue("flank") == 0 && SameKit(k0, Now()) && CountLog(ctx, ev0, "原子引擎[") == 0, "edge.EC24offTurnDamage.noCrueltyTrigger.statsCountsFrozen", "active=" + ctx.Active + " dealt=" + dealt + " " + Stats(u) + " | " + KitDelta(k0, Now())); }
        // 致死那一下：受伤敌方单位死亡不满足“未死亡/未将死”→ 不触发
        { var ctx = Ctx(pool, SeedBase + 80); var p0 = ctx.Players[0]; int placed; int code = DeployHand(ctx, card, out placed); var u = placed >= 0 ? p0.Board[placed] : null;
          var weak = new CardDef("B509_WEAK", "B509 Weak", "unit", "", "common", "Test", 0, 0, 1, 0); var victim = Place(ctx, 1, BoardSlots.Right, 0, weak);
          if (u == null || victim == null) { R.Ok(false, "edge.EC24lethal.setup", "u=" + (u != null) + " victim=" + (victim != null)); return; }
          victim.Health = 1; Kit k0 = Now(); int ev0 = ctx.Events.Count;
          int dealt = RuleCore.HurtWithSourceForTest(ctx, victim, 1, "B509 lethal"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 1 && !victim.IsAlive && u.Attack == 3 && u.KwValue("flank") == 0 && SameKit(k0, Now()) && CountLog(ctx, ev0, "原子引擎[") == 0, "edge.EC24lethalDamageToEnemy.doesNotTriggerCruelty", "dealt=" + dealt + " victimAlive=" + victim.IsAlive + " " + Stats(u) + " | " + KitDelta(k0, Now())); }
        ResetMine();
    }
    // ==================================================================================================
    //  NEG：错入口/错词/旧卡/漂移
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 90); var ec18 = Place(ctx, 0, BoardSlots.Right, 0, Get(pool, Id18)); var ec24 = Place(ctx, 0, BoardSlots.Right, 1, Get(pool, Id24));
        if (ec18 == null || ec24 == null) { R.Ok(false, "neg.entrances.setup", "missing"); return; }
        string b = SnapshotState(ctx, ec18) + " || " + SnapshotState(ctx, ec24); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        string[] wrong18 = { Cruel, "rally", "penitence", "regiment", "ambush", "strike", "" }; string[] wrong24 = { Stim, "rally", "ecstasy", "penitence", "regiment", "ambush", "" };
        bool any = false; int fired;
        for (int i = 0; i < wrong18.Length; i++) { fired = -1; if (DirectKeyword(ctx, ec18, wrong18[i], null, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.EC18.wrongKeyword." + (wrong18[i] == "" ? "empty" : wrong18[i]) + ".notClaimedNoFired", "kw=" + wrong18[i] + " fired=" + fired); }
        for (int i = 0; i < wrong24.Length; i++) { fired = -1; if (DirectKeyword(ctx, ec24, wrong24[i], null, out fired)) any = true; R.Ok(fired == 0 || fired == -1, "neg.EC24.wrongKeyword." + (wrong24[i] == "" ? "empty" : wrong24[i]) + ".notClaimedNoFired", "kw=" + wrong24[i] + " fired=" + fired); }
        // 正确关键字但直接执行入口：旧路入口 AtomKeywordForTest 是合法直调面，这里只验证错词不动状态；再验证战术入口拒收部队、孤儿/null 载体拒收
        bool t18 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, Id18), ec18, out fired); R.Ok(!t18 && fired == 0, "neg.EC18.tacticEntryRejectsUnitNoCounts", "claimed=" + t18 + " fired=" + fired + " " + Counters());
        bool t24 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, Id24), ec24, out fired); R.Ok(!t24 && fired == 0, "neg.EC24.tacticEntryRejectsUnitNoCounts", "claimed=" + t24 + " fired=" + fired + " " + Counters());
        bool cleanWrong = !any && ZeroAll() && SnapshotState(ctx, ec18) + " || " + SnapshotState(ctx, ec24) == b && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0;
        R.Ok(cleanWrong, "neg.wrongKeywordsZeroStateZeroCountsNoLogs", "anyWrong=" + any + " " + Counters());
        fired = -1; bool orphan = DirectKeyword(ctx, ec18, Stim, null, out fired);
        R.Ok(orphan && fired == 1 && Exec == 1 && Steps == 2 && Buffed == 1 && ECalls == 1 && EHealed == 0 && ec18.Attack == 3 && ec18.RangedAttack == 3 && ec24.Attack == 3, "neg.directCorrectKeyword.sanityOnlyEC18AppliedEC24Untouched", "claimed=" + orphan + " fired=" + fired + " " + Counters());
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
    static RuntimeMut RM_BuffInt(int ab, int lg, string field, int v) { return c => { var b = BuffOf(c, ab, lg); if (b == null) throw new InvalidOperationException("buff row missing " + ab + "/" + lg); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); int old = (int)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); }; }
    static RuntimeMut RM_BuffStr(int ab, int lg, string field, string v) { return c => { var b = BuffOf(c, ab, lg); if (b == null) throw new InvalidOperationException("buff row missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); string old = (string)fi.GetValue(b); fi.SetValue(b, v); return () => fi.SetValue(b, old); }; }
    static RuntimeMut RM_BuffClose(int ab, int lg) { return c => { var b = BuffOf(c, ab, lg); if (b == null) throw new InvalidOperationException("buff row missing"); long old = b.EnchantmentPathId; b.EnchantmentPathId = 12345; return () => b.EnchantmentPathId = old; }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing"); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing"); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondChange() { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (list.Count > 0) { var old = list[0]; list[0] = new CardDef.ConditionSpec { Ability = old.Ability, Logic = old.Logic, Role = old.Role, Condition = old.Condition + 1, Name = old.Name, Exclude = old.Exclude, CountOption = old.CountOption, StatOption = old.StatOption, ReferenceValue = old.ReferenceValue }; return () => list[0] = old; } list.Add(new CardDef.ConditionSpec { Ability = -3, Logic = -1, Role = "cardtarget", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
        bool is18 = id == Id18; string keyword = is18 ? Stim : Cruel;
        var carrier = is18 ? Place(ctx, 0, BoardSlots.Right, 0, card) : Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || carrier == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        string before = SnapshotState(ctx, carrier); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; bool claimed = false; int fired = 0; string err = null; Action undo = null;
        try { undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = DirectKeyword(ctx, carrier, keyword, null, out fired); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        var ctx2 = Ctx(pool, seed); var c2 = Place(ctx2, 0, BoardSlots.Right, 0, Get(pool, id)); string after = SnapshotState(ctx2, c2);
        R.Ok(err == null && !claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Applied == 0 && Stunned == 0 && ECalls == 0 && EHealed == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " stateSame=" + (after == before) + (after == before ? "" : " after=" + after));
        bool restored = RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(card);
        R.Ok(restored && Drift == 1 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && ECalls == 0 && EHealed == 0 && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }
    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        RuntimeDriftCase(R, pool, SeedBase + 100, "EC18.targeted1", Id18, RM_Targeted(1));
        RuntimeDriftCase(R, pool, SeedBase + 101, "EC18.index.row0.Ca41", Id18, RM_Index(0, "Ca", 41));
        RuntimeDriftCase(R, pool, SeedBase + 102, "EC18.index.row1.Pa0", Id18, RM_Index(1, "Pa", 0));
        RuntimeDriftCase(R, pool, SeedBase + 103, "EC18.index.row0.Trigger720", Id18, RM_Index(0, "Trigger", 720));
        RuntimeDriftCase(R, pool, SeedBase + 104, "EC18.buff.row0.Melee1to2", Id18, RM_BuffInt(0, 0, "MeleeAttackChange", 2));
        RuntimeDriftCase(R, pool, SeedBase + 105, "EC18.buff.row1.Range0", Id18, RM_BuffInt(0, 1, "RangeAttackChange", 0));
        RuntimeDriftCase(R, pool, SeedBase + 106, "EC18.buff.row1.Health0", Id18, RM_BuffInt(0, 1, "HealthChange", 0));
        RuntimeDriftCase(R, pool, SeedBase + 107, "EC18.buff.row1.UntilEOT", Id18, RM_BuffInt(0, 1, "UntilEndOfTurn", 1));
        RuntimeDriftCase(R, pool, SeedBase + 108, "EC18.crit.row1.TargetsAffected10", Id18, RM_Crit(0, 1, "TargetsAffected", 10));
        RuntimeDriftCase(R, pool, SeedBase + 109, "EC18.dmg.row0.Min1", Id18, RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, SeedBase + 110, "EC18.heal.row1.Min2", Id18, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 2, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, SeedBase + 111, "EC18.heal.missing", Id18, RM_HealReplace(new CardDef.AbilityHealSpec[0]));
        RuntimeDriftCase(R, pool, SeedBase + 112, "EC18.heal.row0.injected", Id18, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, SeedBase + 113, "EC18.mana.inject", Id18, RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, SeedBase + 114, "EC18.conditions.inject", Id18, RM_CondChange());
        RuntimeDriftCase(R, pool, SeedBase + 115, "EC18.buffMap.extraThirdRow", Id18, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1, RangeAttackChange = 1 }, new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 1, BuffType = 1, MeleeAttackChange = 1, RangeAttackChange = 1, HealthChange = 1 }, new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 1, BuffType = 1, MeleeAttackChange = 1, RangeAttackChange = 1, HealthChange = 1, UntilEndOfTurn = 1 } }));
        RuntimeDriftCase(R, pool, SeedBase + 120, "EC24.targeted1", Id24, RM_Targeted(1));
        RuntimeDriftCase(R, pool, SeedBase + 121, "EC24.index.row1.Trigger710", Id24, RM_Index(1, "Trigger", 710));
        RuntimeDriftCase(R, pool, SeedBase + 122, "EC24.buff.row0.Melee0", Id24, RM_BuffInt(0, 0, "MeleeAttackChange", 0));
        RuntimeDriftCase(R, pool, SeedBase + 123, "EC24.buff.row1.Trait350", Id24, RM_BuffInt(0, 1, "Trait", 350));
        RuntimeDriftCase(R, pool, SeedBase + 124, "EC24.buff.row1.TraitValue1", Id24, RM_BuffInt(0, 1, "TraitValue", 1));
        RuntimeDriftCase(R, pool, SeedBase + 125, "EC24.buff.row1.DormantMelee0", Id24, RM_BuffInt(0, 1, "MeleeAttackChange", 0));
        RuntimeDriftCase(R, pool, SeedBase + 126, "EC24.buff.row1.DormantMelee2", Id24, RM_BuffInt(0, 1, "MeleeAttackChange", 2));
        RuntimeDriftCase(R, pool, SeedBase + 127, "EC24.buff.row1.Range1", Id24, RM_BuffInt(0, 1, "RangeAttackChange", 1));
        RuntimeDriftCase(R, pool, SeedBase + 128, "EC24.buff.row1.BuffType1", Id24, RM_BuffInt(0, 1, "BuffType", 1));
        RuntimeDriftCase(R, pool, SeedBase + 129, "EC24.buff.row1.UntilPTS", Id24, RM_BuffInt(0, 1, "UntilPlayerTurnStart", 1));
        RuntimeDriftCase(R, pool, SeedBase + 130, "EC24.buff.row1.DoNotStack", Id24, RM_BuffInt(0, 1, "DoNotStack", 1));
        RuntimeDriftCase(R, pool, SeedBase + 131, "EC24.buff.row1.EnchantInject", Id24, RM_BuffClose(0, 1));
        RuntimeDriftCase(R, pool, SeedBase + 132, "EC24.crit.row0.TargetsAffected30", Id24, RM_Crit(0, 0, "TargetsAffected", 30));
        RuntimeDriftCase(R, pool, SeedBase + 133, "EC24.dmg.row1.Max1", Id24, RM_Dmg(0, 1, "Max", 1));
        RuntimeDriftCase(R, pool, SeedBase + 134, "EC24.heal.row0.injected", Id24, RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, SeedBase + 135, "EC24.mana.inject", Id24, RM_ManaInject(0, 1));
        RuntimeDriftCase(R, pool, SeedBase + 136, "EC24.conditions.inject", Id24, RM_CondChange());
        RuntimeDriftCase(R, pool, SeedBase + 137, "EC24.buffMap.missing", Id24, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, MeleeAttackChange = 1 } }));
        ResetMine();
    }
    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        foreach (var id in new[] { Id18, Id24 })
        {
            var card = Get(pool, id);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(card); }, delegate(string path) { ResetMine(); });
            R.Ok(bad.Count == 0 && ZeroAll(), "neg.truthMatrix." + id + ".allAbilityTreeLeavesRejectedSilently", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
        }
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
            R.Section("POS", delegate { PosEc18FullHealth(R, pool); PosEc18WoundedHeal(R, pool); PosEc18StackPermanent(R, pool); PosEc24Natural(R, pool); });
            R.Section("EDGE", delegate { EdgeEc18Health1AndHealNoOverMax(R, pool); EdgeEc24TwoCarriersAndNonTriggerCases(R, pool); });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
