// B511_AtomEc21_Assert.cs — 会话500 · 原子引擎 v16：EC21 多 ability 关键词路 lane `keyword_unit_ec_multi_ability`
//   EC21 Malgarash the Adamant（可见 EmperorsChildren 部队 · 5费 攻3/远5/血5/甲1 · 印 ecstasy=2、stimulation）
//     ab0 trigger715 Ecstasy ctx40：单行 ca20 doHeal ta20 self heal{2,2,vo0}，无 buff ⇒ 真受伤越线（任意方回合）→ RuleCore.HealUnit(ctx,carrier,2,false) 自疗2。
//     ab1 trigger710 Stimulation ctx0：单行 ca40 buffSelf ta20 永久 bt1 ranged+1；truth.heal{2,2} 是 ca40 不读休眠残键 ⇒ ScbApplyAddStats 只加远程1，⛔不治疗。
// 口径：真池 CardDatabase.Load + live truth；POS①真 HurtWithSourceForTest 令真 EC21 掉血越线（Active=0/Active=1/敌方侧各一）；POS②真手牌零费战术 ASH56 Inspiring Legacy 真 PlayTacticCore→Stimulation710 点选己方 EC21。
// 计数：_atomKit 旧字段语义不变：executions 每触发1 · steps 单行1 · buffed 仅成功 Scb（715 Heal 恒0）· applied/stunned 恒0 · declined 仅 fired==0 · drift 仅运行期投影不符。
//       v16 专属 StructuredAtomEcMultiHealCallsForTest/ActualForTest（ResetStructuredAtomEcMultiForTest）；⛔ 不读写 v14 EC/ v15 HealFixed 诊断，每段断言旧计数恒0。
//       fired = healHits + buffHits（Heal 路 healHits=实际回血>0?1:0；AddStats 路 buffHits=Scb成功?1:0）。0 RNG / 0 新存储 / 不改旧 v1–v15 断言。
// 仅 Editor L1 实现级自测；ownerprobe 绿只是内环快测，Unity 权威由主对话复跑。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B511_AtomEc21_Assert
{
    const string Tag = "B511ATOMEC21";
    const int SeedBase = 511000;
    const string Lane = "keyword_unit_ec_multi_ability";
    const string Id = "EC21";
    const string Name = "Malgarash the Adamant";
    const string Ecs = "ecstasy";
    const string Stim = "stimulation";
    const string Tact = "ASH56";

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static int Calls { get { return RuleCore.StructuredAtomEcMultiHealCallsForTest; } }
    static int Actual { get { return RuleCore.StructuredAtomEcMultiHealActualForTest; } }
    static int ECalls { get { return RuleCore.StructuredAtomEcHealCallsForTest; } }
    static int EActual { get { return RuleCore.StructuredAtomEcHealActualForTest; } }
    static int HCalls { get { return RuleCore.StructuredAtomHealFixedCallsForTest; } }
    static int HActual { get { return RuleCore.StructuredAtomHealFixedActualForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift + " mCalls=" + Calls + " mActual=" + Actual + " ecCalls=" + ECalls + " ecActual=" + EActual + " hfCalls=" + HCalls + " hfActual=" + HActual; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomEcMultiForTest(); RuleCore.ResetStructuredAtomEcForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); }
    static bool ZeroAll() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0 && Calls == 0 && Actual == 0 && ECalls == 0 && EActual == 0 && HCalls == 0 && HActual == 0; }
    sealed class Kit { public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift, Calls, Actual, ECalls, EActual, HCalls, HActual; }
    static Kit Now() { return new Kit { Exec = Exec, Applied = Applied, Stunned = Stunned, Buffed = Buffed, Steps = Steps, Declined = Declined, Drift = Drift, Calls = Calls, Actual = Actual, ECalls = ECalls, EActual = EActual, HCalls = HCalls, HActual = HActual }; }
    static bool SameKit(Kit a, Kit b) { return a.Exec == b.Exec && a.Applied == b.Applied && a.Stunned == b.Stunned && a.Buffed == b.Buffed && a.Steps == b.Steps && a.Declined == b.Declined && a.Drift == b.Drift && a.Calls == b.Calls && a.Actual == b.Actual && a.ECalls == b.ECalls && a.EActual == b.EActual && a.HCalls == b.HCalls && a.HActual == b.HActual; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "exec" + Signed(a.Exec - b.Exec) + " steps" + Signed(a.Steps - b.Steps) + " buffed" + Signed(a.Buffed - b.Buffed) + " applied" + Signed(a.Applied - b.Applied) + " stunned" + Signed(a.Stunned - b.Stunned) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift) + " mCalls" + Signed(a.Calls - b.Calls) + " mActual" + Signed(a.Actual - b.Actual) + " ecCalls" + Signed(a.ECalls - b.ECalls) + " ecActual" + Signed(a.EActual - b.EActual) + " hfCalls" + Signed(a.HCalls - b.HCalls) + " hfActual" + Signed(a.HActual - b.HActual); }
    /// <summary>本 lane 一次执行的计数增量：旧 kit buffed 仅 AddStats 成功为1；applied/stunned/drift 与 v14/v15 计数恒不增。</summary>
    static bool Delta(Kit b, Kit a, int ex, int st, int bu, int dec, int calls, int actual)
    {
        return a.Exec - b.Exec == ex && a.Steps - b.Steps == st && a.Buffed - b.Buffed == bu && a.Declined - b.Declined == dec && a.Calls - b.Calls == calls && a.Actual - b.Actual == actual
            && a.Applied - b.Applied == 0 && a.Stunned - b.Stunned == 0 && a.Drift - b.Drift == 0 && a.ECalls - b.ECalls == 0 && a.EActual - b.EActual == 0 && a.HCalls - b.HCalls == 0 && a.HActual - b.HActual == 0;
    }

    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B511_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Prey(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 1, hp, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B511_HERO0") }, new List<CardDef> { Hero("B511_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
        if (card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card)); int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, out _, chosen); RuleCore.PumpActionQueues(ctx); return code;
    }
    static bool DirectKeyword(BattleContext ctx, UnitState carrier, string keyword, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, keyword, chosen, out fired); }
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void FullRound(BattleContext ctx) { EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx); }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(TempCount(u)).Append(" kw[");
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
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string Tail(BattleContext ctx, int from, int max = 10) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 320) s = s.Substring(0, 320); sb.Append(" || E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    // ==================================================================================================
    //  DATA：新 lane 恰认领 EC21 两行/1卡；旧 v1–v15 快照/谓词对 EC21 不抢；v14/v15 认领面冻结；绑定仍6
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var c = Get(pool, Id);
        R.Ok(c != null && c.Cost == 5 && c.Attack == 3 && c.RangedAttack == 5 && c.Health == 5 && c.KwValue("armour") == 1 && c.CardType == 0 && c.Targeted == 0 && c.Has(KeywordTable.Ecstasy) && c.EcstasyX == 2 && c.Has(KeywordTable.Stimulation),
            "data.EC21.baseCardStatsPrintedKeywords", c == null ? "null" : Stats(new UnitState(c, false)));
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest(Ecs) == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest(Stim) == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("penitence") == 130 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670 && RuleCore.StructuredAtomTriggerOfKeywordForTest("cruelty") == 720 && RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1,
            "data.bindings.oldSixUnchanged", "ecstasy=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(Ecs) + " stimulation=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(Stim));
        bool ownsE = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, Ecs), ownsS = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, Stim);
        R.Ok(ownsE && ownsS, "data.EC21.ownedByV16ForBothKeywords", "ecstasy=" + ownsE + " stimulation=" + ownsS);
        R.Ok(RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "ECSTASY") && RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "Stimulation"), "data.EC21.caseInsensitiveCanonical", "ok");
        var se = RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, Ecs); var ss = RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, Stim);
        R.Ok(se != null && se.Length == 1 && ss != null && ss.Length == 1, "data.EC21.snapshot1PerKeyword", "e=" + (se == null ? -1 : se.Length) + " s=" + (ss == null ? -1 : ss.Length));
        if (se != null && se.Length == 1)
        {
            var s = se[0];
            R.Ok(s.CardId == Id && s.Name == Name && s.Lane == Lane && s.Atom == "Heal" && s.Keyword == Ecs && s.TriggerNumber == 715 && s.Amount == 2, "data.EC21.ecstasy.snapshotHeader", "id=" + s.CardId + " name=" + s.Name + " lane=" + s.Lane + " atom=" + s.Atom + " kw=" + s.Keyword + " trig=" + s.TriggerNumber + " amt=" + s.Amount);
            R.Ok(ArrS(s.StepKinds) == "Heal" && Arr(s.StepAmounts) == "2" && ArrS(s.StepTargetShapes) == "ta20_self_heal_fixed" && Arr(s.StepMelee) == "0" && Arr(s.StepRanged) == "0" && Arr(s.StepArmour) == "0" && Arr(s.StepHealth) == "0" && Arr(s.StepTraits) == "0" && Arr(s.StepDormantMelee) == "0" && Arr(s.StepExpiry) == "0",
                "data.EC21.ecstasy.snapshot.stepsOnlyHeal2", "kinds=" + ArrS(s.StepKinds) + " amt=" + Arr(s.StepAmounts) + " shape=" + ArrS(s.StepTargetShapes) + " rng=" + Arr(s.StepRanged));
        }
        if (ss != null && ss.Length == 1)
        {
            var s = ss[0];
            R.Ok(s.CardId == Id && s.Name == Name && s.Lane == Lane && s.Atom == "AddStats" && s.Keyword == Stim && s.TriggerNumber == 710 && s.Amount == 0, "data.EC21.stimulation.snapshotHeader", "id=" + s.CardId + " lane=" + s.Lane + " atom=" + s.Atom + " kw=" + s.Keyword + " trig=" + s.TriggerNumber + " amt=" + s.Amount);
            R.Ok(ArrS(s.StepKinds) == "AddStats" && Arr(s.StepAmounts) == "0" && ArrS(s.StepTargetShapes) == "ta20_self_addstats_range1_perm_dormant_heal2" && Arr(s.StepMelee) == "0" && Arr(s.StepRanged) == "1" && Arr(s.StepArmour) == "0" && Arr(s.StepHealth) == "0" && Arr(s.StepTraits) == "0" && Arr(s.StepDormantMelee) == "0" && Arr(s.StepExpiry) == "0",
                "data.EC21.stimulation.snapshot.singleAddStatsRange1NoTrait", "kinds=" + ArrS(s.StepKinds) + " amt=" + Arr(s.StepAmounts) + " shape=" + ArrS(s.StepTargetShapes) + " rng=" + Arr(s.StepRanged) + " tr=" + Arr(s.StepTraits));
        }
        R.Ok(Empty(RuleCore.StructuredAtomSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlySnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)) && Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c)),
            "data.EC21.oldLaneSpecificSnapshotsAllEmpty", "generic/v6/v7/v8/v12/v13/v14/v15 all not claim EC21");
        R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, Ecs) && !RuleCore.StructuredAtomOwnsKeywordForTest(c, Stim) && !RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) && !RuleCore.StructuredAtomOwnsHealFixedForTest(c) && !RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) && !RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) && !RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && RuleCore.StructuredAtomKeywordForCardForTest(c) == null,
            "data.EC21.oldV1toV15PredicatesAllReject", "old lanes must not claim v16 card " + Counters());
        R.Ok(!RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(null, Ecs) && Empty(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(null, Ecs)) && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "cruelty") && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "rally") && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "") && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, null),
            "data.v16.nullCardWrongWordsRejectedSilently", Counters());
        R.Ok(!RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(Get(pool, "EC18"), Stim) && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(Get(pool, "EC24"), Ecs) && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(Get(pool, "SW5"), Ecs) && !RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(Get(pool, "SW5"), Stim), "data.v16.otherCardsNotClaimedNoDrift", Counters());
        int total = 0; var ids = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var x = pool[i]; if (x == null) continue;
            bool e = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(x, Ecs), s = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(x, Stim);
            if (e) total++; if (s) total++;
            if (e || s) ids.Add(x.Id + ":" + (e ? "e" : "") + (s ? "s" : ""));
        }
        R.Ok(total == 2 && ids.Count == 1 && ids[0] == Id + ":es", "data.pool.exactClaimSet.twoRowsOneCardOnlyEC21", "total=" + total + " ids=" + string.Join(",", ids.ToArray()));
        int v14n = 0; var v14ids = new List<string>(); int v15n = 0; bool v15HasEc21 = false;
        for (int i = 0; i < pool.Count; i++)
        {
            var x = pool[i]; if (x == null) continue;
            if (RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(x)) { v14n++; v14ids.Add(x.Id); }
            if (RuleCore.StructuredAtomOwnsHealFixedForTest(x)) { v15n++; if (x.Id == Id) v15HasEc21 = true; }
        }
        v14ids.Sort(StringComparer.Ordinal);
        R.Ok(v14n == 2 && string.Join(",", v14ids.ToArray()) == "EC18,EC24", "data.old.v14ClaimSetStillExactEC18_EC24", "n=" + v14n + " ids=" + string.Join(",", v14ids.ToArray()));
        R.Ok(v15n == 2 && !v15HasEc21, "data.old.v15ClaimSetStill2ExcludesEC21", "n=" + v15n + " hasEC21=" + v15HasEc21);
        R.Ok(ZeroAll(), "data.scan.noCountersNoDriftNoHealNoOldCounters", Counters());
    }

    // ==================================================================================================
    //  POS①：真 Hurt 令真 EC21 越线 → 自疗2（Active=0 己方 / Active=1 非行动方 / Active=0 敌方侧 各一）
    // ==================================================================================================
    static void EcstasyHurtCase(OwnerAssertReporter R, List<CardDef> pool, string name, bool toActiveOne, int carrierSide, int startHp, int dmgAmount, int seed)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var card = Get(pool, Id);
        if (toActiveOne) EndAndPump(ctx);
        var u = Place(ctx, carrierSide, BoardSlots.Right, 0, card);
        if (card == null || u == null) { R.Ok(false, "pos.ecstasyHurt." + name + ".setup", "card=" + (card != null) + " u=" + (u != null)); return; }
        int wantActive = toActiveOne ? 1 : 0;
        u.Health = startHp;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
        int expectedActual = Math.Max(1, dmgAmount - u.Armor); int low = startHp - expectedActual; int expectedHealed = Math.Min(2, u.MaxHealth - low); int finalHp = low + expectedHealed;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, u, dmgAmount, "B511_ECSTASY_DMG"); RuleCore.PumpActionQueues(ctx);
        R.Ok(ctx.Active == wantActive && u.OwnerSeat == carrierSide && startHp > 2 && low <= 2 && low > 0 && expectedHealed == 2, "pos.ecstasyHurt." + name + ".premiseCrossDownActiveSideOwner", "active=" + ctx.Active + " ownerSeat=" + u.OwnerSeat + " start=" + startHp + " dmg=" + dmgAmount + " armour=" + u.Armor + " actual=" + expectedActual + " low=" + low);
        R.Ok(dealt == expectedActual && u.IsAlive && u.Health == finalHp && finalHp == low + 2 && u.Attack == 3 && u.RangedAttack == 5 && u.Armor == 1 && u.MaxHealth == 5 && TempCount(u) == 0, "pos.ecstasyHurt." + name + ".realHurtCrossHeals2Only.statsUnchanged", "dealt=" + dealt + " low=" + low + " final=" + finalHp + " " + Stats(u));
        R.Ok(Delta(k0, Now(), 1, 1, 0, 0, 1, 2), "pos.ecstasyHurt." + name + ".counters.exec1_steps1_buffed0_mCalls1_mActual2.oldZero", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.ecstasyHurt." + name + ".zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        int iStep = LogIdx(ctx, ev0, "原子引擎[Heal]·EC21·ecstasy·step0"); int iSum = LogIdx(ctx, ev0, "原子引擎[Heal]·EC21·ecstasy：v16");
        R.Ok(iStep >= 0 && iSum > iStep && CountLog(ctx, ev0, "原子引擎[") == 2, "pos.ecstasyHurt." + name + ".logs.stepThenSummary2", Tail(ctx, ev0, 5));
        string L = iStep >= 0 ? ctx.Events[iStep] : "";
        R.Ok(L.IndexOf("trigger 715", StringComparison.Ordinal) >= 0 && L.IndexOf("ca20 doHeal 固定自疗 2", StringComparison.Ordinal) >= 0 && L.IndexOf("ta20 self", StringComparison.Ordinal) >= 0 && L.IndexOf("Health " + low + "/" + u.MaxHealth + "→" + finalHp + "/" + u.MaxHealth, StringComparison.Ordinal) >= 0 && L.IndexOf("实际治疗=2", StringComparison.Ordinal) >= 0 && L.IndexOf("healCalls=1 healed=2", StringComparison.Ordinal) >= 0,
            "pos.ecstasyHurt." + name + ".stepLog.trigger715Heal2Actual2", L);
        R.Ok(HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 2, "pos.ecstasyHurt." + name + ".healEventOnceAmount2", "n=" + HealEventCount(ctx, al0) + " amt=" + HealEventAmount(ctx, al0));
        ResetMine();
    }

    static void PosEcstasyNaturalHurt(OwnerAssertReporter R, List<CardDef> pool)
    {
        EcstasyHurtCase(R, pool, "active0Owner0_5to2heal4", false, 0, 5, 4, SeedBase + 10);      // armour1: 4→3实伤, 5→2 越线, Heal2 → 4
        EcstasyHurtCase(R, pool, "active1NonActiveOwner0_3to1heal3", true, 0, 3, 3, SeedBase + 11); // Active=1 但载体属非行动方0: 3→1 越线, Heal2 → 3（原版无回合闸）
        EcstasyHurtCase(R, pool, "active0EnemyOwner1_5to1heal3", false, 1, 5, 5, SeedBase + 12);  // 玩家0回合打敌方印刷 EC21: 5→1 越线, Heal2 → 3
    }

    // ==================================================================================================
    //  POS②：真手牌零费战术 ASH56 Inspiring Legacy → PlayTacticCore → Stimulation710 → 永久远程+1；重复叠到7并过回合保留
    // ==================================================================================================
    static void PosStimulationRealTacticStack(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20); var card = Get(pool, Id); var tactic = Get(pool, Tact); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || tactic == null || u == null) { R.Ok(false, "pos.stim.realTactic.setup", "card/tactic/target missing"); return; }
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, energy0 = ctx.Players[0].Energy; Kit k0 = Now();
        int code = PlayTacticHand(ctx, tactic, u);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == energy0 && ctx.Players[0].Hand.Count == 0, "pos.stim.realTactic.ASH56PlayedOnOwnEC21.cost0", "code=" + code + " energy=" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " tail=" + Tail(ctx, ev0, 6));
        R.Ok(u.IsAlive && u.Attack == 3 && u.RangedAttack == 6 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5, "pos.stim.realTactic.ranged5to6Only.attackArmourHealthMaxUnchanged", Stats(u));
        R.Ok(Delta(k0, Now(), 1, 1, 1, 0, 0, 0), "pos.stim.realTactic.counters.exec1_steps1_buffed1_healCalls0.healFixedZero", KitDelta(k0, Now()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0, "pos.stim.realTactic.zeroRngNoHealEventDormantHealNotCast", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " heals=" + HealEventCount(ctx, al0));
        int iStep = LogIdx(ctx, ev0, "原子引擎[AddStats]·EC21·stimulation·step0"); int iSum = LogIdx(ctx, ev0, "原子引擎[AddStats]·EC21·stimulation：v16");
        R.Ok(iStep >= 0 && iSum > iStep && CountLog(ctx, ev0, "原子引擎[") == 2, "pos.stim.realTactic.logs.stepThenSummary2", Tail(ctx, ev0, 6));
        string L = iStep >= 0 ? ctx.Events[iStep] : "";
        R.Ok(L.IndexOf("trigger 710", StringComparison.Ordinal) >= 0 && L.IndexOf("melee+0 ranged+1 armour+0 health+0", StringComparison.Ordinal) >= 0 && L.IndexOf("RangedAttack 5→6", StringComparison.Ordinal) >= 0 && L.IndexOf("heal{2,2}", StringComparison.Ordinal) >= 0 && L.IndexOf("⛔不治疗", StringComparison.Ordinal) >= 0 && L.IndexOf("healCalls=0", StringComparison.Ordinal) >= 0,
            "pos.stim.realTactic.stepLog.trigger710Range1DormantHealIgnored", L);
        // 第二次真点选：永久再叠远程+1 → 7
        Kit k1 = Now(); int ev1 = ctx.Events.Count, ri1 = ctx.RandomNumbersIndex;
        int code2 = PlayTacticHand(ctx, tactic, u);
        R.Ok(code2 == RuleCodes.OK && u.IsAlive && u.Attack == 3 && u.RangedAttack == 7 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5, "pos.stim.realTactic.secondPlayStacksPermanentRanged7", Stats(u));
        R.Ok(Delta(k1, Now(), 1, 1, 1, 0, 0, 0) && ctx.RandomNumbersIndex == ri1 && HealEventCount(ctx, al0) == 0, "pos.stim.realTactic.secondPlay.countersCumulativeExec2Buff2.noHealEver", KitDelta(k1, Now()));
        int iStep2 = LogIdx(ctx, ev1, "原子引擎[AddStats]·EC21·stimulation·step0"); string L2 = iStep2 >= 0 ? ctx.Events[iStep2] : "";
        R.Ok(iStep2 >= 0 && L2.IndexOf("RangedAttack 6→7", StringComparison.Ordinal) >= 0 && CountLog(ctx, ev1, "原子引擎[") == 2, "pos.stim.realTactic.secondPlay.logRanged6to7", L2);
        // 跨整轮（己方→敌方→己方）仍保留；无任何额外触发/计数/日志
        Kit kb = Now(); int evb = ctx.Events.Count, alb = ctx.ActionLog.Count;
        FullRound(ctx);
        R.Ok(ctx.Active == 0 && u.IsAlive && u.Attack == 3 && u.RangedAttack == 7 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5 && SameKit(kb, Now()) && CountLog(ctx, evb, "原子引擎[") == 0 && HealEventCount(ctx, alb) == 0,
            "pos.stim.realTactic.permanentAcrossFullRound.noExtraCountsNoHeal", Stats(u) + " | " + KitDelta(kb, Now()));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：双 ability 独立/不串；自疗恒载体自己（非 chosen）；敌方侧载体 Stim 仍只强化自己；满血直调 Heal fired0/declined1
    // ==================================================================================================
    static void EdgeIndependentAndOwnerSides(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 同一张 EC21 先真 Hurt 走 ab0 Heal，再真战术走 ab1 AddStats：两路计数互不污染
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 30); var card = Get(pool, Id); var tactic = Get(pool, Tact); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || tactic == null || u == null) { R.Ok(false, "edge.independent.setup", "missing"); return; }
          Kit k0 = Now(); int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 4, "B511_EDGE_HEAL717"); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
          R.Ok(dealt == 3 && u.Health == 4 && u.RangedAttack == 5 && Delta(k0, k1, 1, 1, 0, 0, 1, 2), "edge.independent.healFirst.rangedStays5", Stats(u) + " | " + KitDelta(k0, k1));
          int code = PlayTacticHand(ctx, tactic, u); Kit k2 = Now();
          R.Ok(code == RuleCodes.OK && u.Health == 4 && u.Attack == 3 && u.RangedAttack == 6 && u.Armor == 1 && u.MaxHealth == 5 && Delta(k1, k2, 1, 1, 1, 0, 0, 0), "edge.independent.stimAfterHeal.addsRangedOnly.cumulativeHealCallsStill1", Stats(u) + " | " + KitDelta(k1, k2));
          // 再一次 ecstasy 直调：EC21 的 ab0 只自疗（4→5 实回1 溢疗封顶），绝不再动远程；证明按 keyword 选 ability、非任意施放全部 logic
          Kit k3 = Now(); int fired = -1; bool claimed = DirectKeyword(ctx, u, Ecs, null, out fired); Kit k4 = Now();
          R.Ok(claimed && fired == 1 && u.Health == 5 && u.RangedAttack == 6 && u.Attack == 3 && Delta(k3, k4, 1, 1, 0, 0, 1, 1), "edge.independent.ecstasyAgainOnlyHealsCappedActual1.rangedUnchanged6", Stats(u) + " | " + KitDelta(k3, k4));
        }
        // ② 自疗恒 carrier 自己：即使直调传了别的 chosen（友方受伤单位），EC21 回自己血、chosen 不动（原版 Ecstasy OnTrigger target=this）
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 31); var card = Get(pool, Id); var carrier = Place(ctx, 0, BoardSlots.Right, 0, card); var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B511_ALLY", 5));
          if (card == null || carrier == null || ally == null) { R.Ok(false, "edge.selfTarget.setup", "missing"); return; }
          carrier.Health = 2; ally.Health = 2; string allyB = Stats(ally); int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1;
          bool claimed = DirectKeyword(ctx, carrier, Ecs, ally, out fired);
          R.Ok(claimed && fired == 1 && carrier.Health == 4 && attackerStatsOk(carrier, 3, 5, 1, 5) && Stats(ally) == allyB && ally.Health == 2 && Delta(k0, Now(), 1, 1, 0, 0, 1, 2) && ctx.RandomNumbersIndex == ri0,
              "edge.selfTarget.healsCarrierNotChosenAlly.fired1Calls1Actual2.zeroRng", "carrier=" + Stats(carrier) + " ally=" + Stats(ally) + " fired=" + fired + " " + KitDelta(k0, Now()));
          R.Ok(LogIdx(ctx, 0, "原子引擎[Heal]·EC21·ecstasy·step0") >= 0 && CountLog(ctx, 0, "原子引擎[") == 2, "edge.selfTarget.logIsEcstasyHealOnly", "atomLogs=" + CountLog(ctx, 0, "原子引擎["));
        }
        // ③ 敌方（OwnerSeat=1）非行动方载体被 Stimulation710 直调：只给该载体永久远程+1；不因 owner!=Active 拒认/误加近战或治疗
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 32); var card = Get(pool, Id); var foe = Place(ctx, 1, BoardSlots.Right, 0, card);
          if (card == null || foe == null) { R.Ok(false, "edge.enemyCarrierStim.setup", "missing"); return; }
          int ri0 = ctx.RandomNumbersIndex; Kit k0 = Now(); int fired = -1; bool claimed = DirectKeyword(ctx, foe, Stim, null, out fired);
          R.Ok(claimed && fired == 1 && ctx.Active == 0 && foe.OwnerSeat == 1 && foe.Attack == 3 && foe.RangedAttack == 6 && foe.Armor == 1 && foe.Health == 5 && foe.MaxHealth == 5 && Delta(k0, Now(), 1, 1, 1, 0, 0, 0) && ctx.RandomNumbersIndex == ri0,
              "edge.enemyCarrierStim.active0Owner1.stillBuffsOwnRangedOnly.noHealRng", Stats(foe) + " fired=" + fired + " " + KitDelta(k0, Now()));
          R.Ok(LogIdx(ctx, 0, "原子引擎[AddStats]·EC21·stimulation·step0") >= 0 && LogIdx(ctx, 0, "原子引擎[Heal]·EC21") < 0, "edge.enemyCarrierStim.onlyAddStatsLogNoHeal", Tail(ctx, 0, 5));
        }
        // ④ 满血直调 ecstasy：认领并真调 HealUnit，实际0 → fired0/executed1/steps1/declined1，mCalls1/mActual0，五维不变（declined 仅 fired==0）
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 33); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "edge.fullHealthDirectHeal.setup", "missing"); return; }
          string before = Stats(u); int ri0 = ctx.RandomNumbersIndex, evh = ctx.Events.Count; Kit k0 = Now(); int fired = -1; bool claimed = DirectKeyword(ctx, u, Ecs, null, out fired);
          R.Ok(claimed && fired == 0 && Stats(u) == before && Delta(k0, Now(), 1, 1, 0, 1, 1, 0) && ctx.RandomNumbersIndex == ri0, "edge.fullHealthDirectHeal.claimedHealUnitActual0.declined1NoChange", "claimed=" + claimed + " fired=" + fired + " " + KitDelta(k0, Now()));
          string L = Tail(ctx, evh, 3);
          R.Ok(L.IndexOf("Health 5/5→5/5", StringComparison.Ordinal) >= 0 && L.IndexOf("实际治疗=0", StringComparison.Ordinal) >= 0 && L.IndexOf("healHits=0", StringComparison.Ordinal) >= 0 && CountLog(ctx, evh, "原子引擎[") == 2, "edge.fullHealthDirectHeal.logActual0HealHits0", L);
        }
        ResetMine();
    }
    static bool attackerStatsOk(UnitState u, int atk, int rng, int arm, int maxHp) { return u != null && u.Attack == atk && u.RangedAttack == rng && u.Armor == arm && u.MaxHealth == maxHp; }

    // ==================================================================================================
    //  NEG：不触发的真实输入（未越线/阈值上再降/致死/仅授予词）；错入口/错词/空；运行期&truth漂移
    // ==================================================================================================
    static void NegEmissionGuards(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 满血打到 5→4（未降至阈值2以下）：不触发
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 40); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "neg.notCross.full.setup", "missing"); return; }
          int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 1, "B511_NOT_CROSS"); RuleCore.PumpActionQueues(ctx);
            R.Ok(dealt == 1 && u.IsAlive && u.Health == 4 && u.Attack == 3 && u.RangedAttack == 5 && u.Armor == 1 && u.MaxHealth == 5 && SameKit(k0, Now()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
              "neg.notCross.fullHealth5take1to4.noTriggerZeroAll", "dealt=" + dealt + " " + Stats(u) + " " + Counters());
        }
        // ② 已在阈值上（Health=2==X）再掉 2→1：hpBefore不>X 非新跨越，不触发
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 41); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "neg.atThreshold.setup", "missing"); return; }
          u.Health = 2; int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 1, "B511_AT_THRESHOLD"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 1 && u.IsAlive && u.Health == 1 && u.Attack == 3 && u.RangedAttack == 5 && u.Armor == 1 && u.MaxHealth == 5 && SameKit(k0, Now()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
              "neg.atThreshold.health2to1.hpBeforeNotGreater.noTriggerZeroAll", "dealt=" + dealt + " " + Stats(u) + " " + Counters());
        }
        // ③ 致死：真伤穿过0 → EnoughPendingDamageToDie ⇒ 不发 Ecstasy/不自疗
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 42); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "neg.lethal.setup", "missing"); return; }
          int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 8, "B511_LETHAL"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 7 && u.Health <= 0 && !u.IsAlive && SameKit(k0, Now()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
              "neg.lethal.pendingDie.noEcstasyNoHealZeroAll", "dealt=" + dealt + " hp=" + u.Health + " alive=" + u.IsAlive + " " + Counters());
        }
        // ④ 仅运行时授予 ecstasy（印刷 CardDef 不含）：Even though u.Has true and crossing, HasDefaultTrait等价口 u.Card.Has false ⇒ 不触发
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 43); var plain = Prey("B511_GRANTED_ECSTASY", 5); var u = Place(ctx, 0, BoardSlots.Right, 0, plain);
          if (u == null) { R.Ok(false, "neg.grantedWord.setup", "missing"); return; }
          u.AddKeyword(KeywordTable.Ecstasy, 2);
          R.Ok(u.Has(KeywordTable.Ecstasy) && !u.Card.Has(KeywordTable.Ecstasy), "neg.grantedWord.premiseHasCurrentButNotPrinted", "hasCurrent=" + u.Has(KeywordTable.Ecstasy));
          int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Kit k0 = Now();
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 3, "B511_GRANTED_HURT"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 3 && u.IsAlive && u.Health == 2 && u.Attack == 1 && u.RangedAttack == 0 && SameKit(k0, Now()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
              "neg.grantedWord.crosses2ButOnlyGranted.noTriggerZeroAll", "dealt=" + dealt + " " + Stats(u) + " " + Counters());
        }
        ResetMine();
    }

    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 50); var card = Get(pool, Id); var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B511_NEG_ALLY", 5)); var u = Place(ctx, 0, BoardSlots.Right, 0, card); var dummy = Place(ctx, 0, BoardSlots.Right, 2, Get(pool, "SW5"));
        if (card == null || u == null || ally == null || dummy == null) { R.Ok(false, "neg.entrances.setup", "missing"); return; }
        string b = Stats(u) + " || " + Stats(ally) + " || " + Stats(dummy); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        string[] wrong = { "cruelty", "rally", "regiment", "penitence", "ambush", "strike", "codex", "ecstasy ", "stimulationx", "" }; bool any = false; int fired;
        for (int i = 0; i < wrong.Length; i++) { fired = -1; if (DirectKeyword(ctx, u, wrong[i], ally, out fired)) any = true; R.Ok(!any && fired == 0 || !any && fired == -1, "neg.EC21.wrongKeyword." + (wrong[i] == "" ? "empty" : wrong[i].Trim()) + ".notClaimedNoFired", "kw=[" + wrong[i] + "] fired=" + fired); }
        fired = -1; if (DirectKeyword(ctx, u, null, ally, out fired)) any = true; R.Ok(!any && (fired == 0 || fired == -1), "neg.EC21.nullKeyword.notClaimed", "fired=" + fired);
        string[] wrongOnDummy = { Ecs, Stim, "regiment", "ambush" }; bool anyDummy = false;
        for (int i = 0; i < wrongOnDummy.Length; i++) { fired = -1; if (DirectKeyword(ctx, dummy, wrongOnDummy[i], ally, out fired)) anyDummy = true; R.Ok(!anyDummy && (fired == 0 || fired == -1), "neg.dummyCarrier.V16Claim." + wrongOnDummy[i], "fired=" + fired); }
        fired = -1; bool kNull = DirectKeyword(ctx, null, Ecs, ally, out fired); R.Ok(!kNull && fired == 0, "neg.keywordNullCarrier.rejected", "claimed=" + kNull + " fired=" + fired);
        fired = -1; bool tOnUnit = DirectTactic(ctx, 0, card, ally, out fired); R.Ok(!tOnUnit && fired == 0, "neg.tacticEntryRejectsUnitEC21", "claimed=" + tOnUnit + " fired=" + fired);
        R.Ok(!any && !anyDummy && ZeroAll() && Stats(u) + " || " + Stats(ally) + " || " + Stats(dummy) == b && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
            "neg.wrongEntrances.all.zeroStateZeroCountsZeroRngZeroLogsZeroHeal", "anyWrong=" + any + " anyDummy=" + anyDummy + " " + Counters());
        // sanity：错入口全拒后正确 ecstasy 仍可认领，受伤载体自疗2
        u.Health = 2; Kit k0 = Now(); fired = -1; bool ok = DirectKeyword(ctx, u, Ecs, null, out fired);
        R.Ok(ok && fired == 1 && u.Health == 4 && Delta(k0, Now(), 1, 1, 0, 0, 1, 2), "neg.sanity.afterNegativesCorrectEcstasyStillHeals2", "claimed=" + ok + " fired=" + fired + " " + Stats(u) + " " + KitDelta(k0, Now()));
        ResetMine();
    }

    // ---- 运行期投影反射突变（真 CardDef/CardDatabase；还原→恢复认领）----------------------------------------------
    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo DamagesField = typeof(CardDef).GetField("_abilityDamage", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_Index(int i, string field, int v) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_SwapIndex() { return c => { var arr = c.TriggerAbilityIndices; var a = arr[0]; var b = arr[1]; arr[0] = b; arr[1] = a; return () => { arr[0] = a; arr[1] = b; }; }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); if (fi == null) throw new InvalidOperationException("criteria field missing " + field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); if (fi == null) throw new InvalidOperationException("damage field missing " + field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_DmgReplace(CardDef.AbilityDamageSpec[] rows) { return c => { var old = (CardDef.AbilityDamageSpec[])DamagesField.GetValue(c); DamagesField.SetValue(c, rows); return () => DamagesField.SetValue(c, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondInject() { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (list.Count > 0) throw new InvalidOperationException("conditions fixture expected empty"); list.Add(new CardDef.ConditionSpec { Ability = 1, Logic = 0, Role = "target", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static CardDatabase.AbilityBuffSpec ValidBuff() { return new CardDatabase.AbilityBuffSpec { Ab = 1, Lg = 0, BuffType = 1, RangeAttackChange = 1 }; }
    static RuntimeMut RM_BuffField(string field, int v) { return c => { var b = ValidBuff(); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); fi.SetValue(b, v); return RM_BuffMapReplace(new[] { b })(c); }; }
    static RuntimeMut RM_BuffHand() { return c => { var b = ValidBuff(); b.IsHandBuff = true; return RM_BuffMapReplace(new[] { b })(c); }; }
    static RuntimeMut RM_BuffEnchantString() { return c => { var b = ValidBuff(); b.EnchantmentId = "X"; return RM_BuffMapReplace(new[] { b })(c); }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_SummonFlag(int idx, string field, int v) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); if (fi == null) throw new InvalidOperationException("summon field missing " + field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], v); return () => fi.SetValue(arr[idx], old); }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string keyword, string name, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, Id); var carrier = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || carrier == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing"); return; }
        string before = Stats(carrier); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectKeyword(ctx, carrier, keyword, null, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = Stats(carrier);
        R.Ok(err == null && !claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Calls == 0 && Actual == 0 && ECalls == 0 && EActual == 0 && HCalls == 0 && HActual == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
            "neg.runtimeDrift." + name, "kw=" + keyword + " err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " stateSame=" + (after == before) + (after == before ? "" : " before=" + before + " after=" + after));
        bool restored = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(card, keyword);
        R.Ok(restored && Drift == 1 && Exec == 0 && Steps == 0 && Declined == 0 && Calls == 0 && Actual == 0 && after == before, "neg.runtimeDrift." + name + ".restoredClaimsAgain.zeroRunCounters", "kw=" + keyword + " " + Counters() + " restored=" + restored);
        ResetMine();
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); int s = 0;
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "targeted0to1", RM_Targeted(1));
        // TriggerAbilityIndices：两 ability 行每个 int 字段逐个突变 + 顺序交换（整卡顺序任一行错整卡拒认）
        for (int i = 0; i < 2; i++)
        {
            string[] f = { "Ab", "Lg", "Trigger", "TriggerValue", "Ca", "Pa" }; int[] v0 = { 1, 1, 716, 1, 21, 1 }; int[] v1 = { 0, 1, 711, 1, 41, 1 };
            for (int k = 0; k < f.Length; k++) RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), (k % 2 == 0 ? Ecs : Stim), "indices.row" + i + "." + f[k] + "Mut", RM_Index(i, f[k], i == 0 ? v0[k] : v1[k]));
        }
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "indices.rowsSwappedOrder", RM_SwapIndex());
        // 36 格：两行都查（ab0 行用 stimulation 请求证兄弟漂移也拦 AddStats；ab1 行用 ecstasy 请求证兄弟漂移也拦 Heal）
        string[] cf = { "TargetsAffected", "FriendlyUnits", "EnemyUnits", "IncludeHero", "IncludeMinions", "IncludeSelf", "MaxTargets", "PlayerTurn", "IncludeRemnants" }; int[] cv = { 10, 1, 1, 1, 1, 1, 1, 1, 1 };
        for (int k = 0; k < cf.Length; k++) RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "crit.ab0lg0." + cf[k] + "Mut", RM_Crit(0, 0, cf[k], cv[k]));
        for (int k = 0; k < cf.Length; k++) RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "crit.ab1lg0." + cf[k] + "Mut", RM_Crit(1, 0, cf[k], cv[k]));
        // abilityHeal：只为 ab0/lg0 固定{2,2,vo0}；ab1 废键 heal{2,2} 运行期不得投影。全部用 stimulation 请求（另一 ability）证兄弟漂移整卡拒
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "heal.row0.min2to1", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "heal.row0.max2to3", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 3, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "heal.row0.valueOptions0to90", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 2, ValueOptions = 90 } }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "heal.row0.missing", RM_HealReplace(new CardDef.AbilityHealSpec[0]));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "heal.wrongRow.ab1lg0", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 1, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "heal.extraDormantProjectedAt.ab1lg0", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 1, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "heal.extraOutsideTruth.ab0lg1", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 2, Max = 2, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 } }));
        // abilityDamage：truth 两行 zeros；ab0 行用 stimulation 请求，ab1 行用 ecstasy 请求
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "dmg.ab0.Min0to1", RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "dmg.ab0.Max0to1", RM_Dmg(0, 0, "Max", 1));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "dmg.ab0.Type0to3", RM_Dmg(0, 0, "Type", 3));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "dmg.ab0.ValueOptions0to90", RM_Dmg(0, 0, "ValueOptions", 90));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "dmg.ab1.Min0to1", RM_Dmg(1, 0, "Min", 1));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "dmg.ab1.Max0to1", RM_Dmg(1, 0, "Max", 1));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "dmg.ab1.Type0to3", RM_Dmg(1, 0, "Type", 3));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "dmg.row0.missing", RM_DmgReplace(new[] { new CardDef.AbilityDamageSpec { Ab = 1, Lg = 0, Min = 0, Max = 0, Type = 0, ValueOptions = 0 } }));
        // abilityBuffs：唯一行必须 Ab1 Lg0 !hand BuffType1 Ranged+1 其余0；全部用 ecstasy 请求（另一 ability Heal）证整卡拒
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "buff.mapMissing", RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "buff.mapEmptyRows", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[0]));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "buff.extraRow.ab0lg0", RM_BuffMapReplace(new[] { ValidBuff(), new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, RangeAttackChange = 1 } }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "buff.wrongRow.ab0lg0Only", RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 0, Lg = 0, BuffType = 1, RangeAttackChange = 1 } }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "buff.isHandBuffTrue", RM_BuffHand());
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "buff.enchantmentIdX", RM_BuffEnchantString());
        string[] bf = { "Ab", "Lg", "BuffType", "MeleeAttackChange", "RangeAttackChange", "ArmourChange", "HealthChange", "RangeAttackValueOptions", "MeleeAttackValueOptions", "CostChange", "CostValueOptions", "RandomValueChange", "Trait", "TraitValue", "NewRace", "PermanentBuff", "DoNotStack", "MarkOfChaosType", "DaemonHostType", "MutationType", "Extrinsic", "ExtrinsicVariable", "UntilEndOfTurn", "UntilPlayerTurnStart", "UntilEnemyTurnStart", "UntilFollowingPlayerTurnStart", "UntilNextAttack" };
        int[] bv = { 0, 1, 3, 1, 2, 1, 1, 90, 90, 1, 1, 1, 460, 1, 5, 1, 1, 30, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
        for (int k = 0; k < bf.Length; k++) RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "buff.row0." + bf[k] + "Mut", RM_BuffField(bf[k], bv[k]));
        // 其它载荷列：mana/conditions/summon 必空/零，truth 无这些能力
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "mana.injectAt0,0", RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "mana.injectAt1,0", RM_ManaInject(1, 0));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "conditions.inject", RM_CondInject());
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "summon.ab0lg0.idsNonEmpty", RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Stim, "summon.ab0lg0.createAtPos0to1", RM_SummonFlag(0, "CreateAtPos", 1));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "summon.ab1lg0.idsNonEmpty", RM_SummonIds(1, new[] { "Y" }));
        RuntimeDriftCase(R, pool, SeedBase + 100 + (s++), Ecs, "summon.ab1lg0.isForEnemy0to1", RM_SummonFlag(1, "IsForEnemy", 1));
        ResetMine();
    }

    /// <summary>自然发射链的运行期漂移：真 Hurt→CheckEcstasyCrossing→FireTriggerOnBoard 与 真战术→PlayTacticCore→Stimulation710，整卡拒认只记一次 Drift，无 Atom 计数/日志/治疗/属性变化。</summary>
    static void NegRuntimeDriftNaturalHurtAndStim(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① ecstasy 715：ab1(兄弟) buff ranged+1→+2 漂移 ⇒ 真 Hurt 越线也不得自疗/计数；Drift==1（完整自然链只编译一次）
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 300); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "neg.naturalDrift.ecstasy.setup", "missing"); return; }
          int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Action undo = RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 1, Lg = 0, BuffType = 1, RangeAttackChange = 2 } })(card);
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 4, "B511_NATURAL_DRIFT_ECSTASY"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 3 && u.Health == 4 && u.Attack == 3 && u.RangedAttack == 5 && u.Armor == 1 && u.MaxHealth == 5 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Calls == 0 && Actual == 0 && ECalls == 0 && EActual == 0 && HCalls == 0 && HActual == 0 && Drift == 1 && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 2,
              "neg.naturalDrift.ecstasy.fullRealHurt.atomWholeCardRejectedDrift1LegacyTextHeal2Fallback", "dealt=" + dealt + " " + Stats(u) + " " + Counters() + " legacyHeals=" + HealEventCount(ctx, al0) + " tail=" + Tail(ctx, ev0, 8));
          undo();
          bool restored = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(card, Ecs);
          R.Ok(restored && u.Health == 4 && Drift == 1, "neg.naturalDrift.ecstasy.restoredClaimsAgain", "restored=" + restored + " " + Counters());
        }
        // ② stimulation 710：ab0(兄弟) heal min2→1 漂移 ⇒ 真战术点选 EC21 不得走 Atom AddStats（远程仍5）；Drift==1
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 301); var card = Get(pool, Id); var tactic = Get(pool, Tact); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || tactic == null || u == null) { R.Ok(false, "neg.naturalDrift.stim.setup", "missing"); return; }
          int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; Action undo = RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 2, ValueOptions = 0 } })(card);
          int code = PlayTacticHand(ctx, tactic, u);
          R.Ok(code == RuleCodes.OK && u.IsAlive && u.Attack == 3 && u.RangedAttack == 6 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Calls == 0 && Actual == 0 && ECalls == 0 && EActual == 0 && HCalls == 0 && HActual == 0 && Drift == 1 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
              "neg.naturalDrift.stim.fullRealTactic.atomWholeCardRejectedDrift1LegacyTextRange1FallbackNoHeal", "code=" + code + " ri " + ri0 + "->" + ctx.RandomNumbersIndex + " " + Stats(u) + " " + Counters() + " tail=" + Tail(ctx, ev0, 8));
          undo();
          bool restored = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(card, Stim);
          R.Ok(restored && u.RangedAttack == 6 && Drift == 1, "neg.naturalDrift.stim.restoredClaimsAgain", "restored=" + restored + " " + Counters());
        }
        ResetMine();
    }

    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string keyword, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, Id); var tc = CardAbilitiesTruth.Find(Id);
        bool before = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(card, keyword);
        Action undo = null; bool claimed = false; bool snapEmpty = false; string err = null;
        try { undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(card, keyword); snapEmpty = Empty(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(card, keyword)); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        bool restored = RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(card, keyword); var snap = RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(card, keyword);
        R.Ok(err == null && before && !claimed && snapEmpty && restored && snap != null && snap.Length == 1 && ZeroAll(), "neg.truthDrift." + name + ".silentRejectZeroCountersZeroDrift.restoredClaimsAgain", "kw=" + keyword + " err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed + " restored=" + restored + " " + Counters());
        ResetMine();
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, Id);
        string[] kws = { Ecs, Stim };
        for (int k = 0; k < kws.Length; k++)
        {
            string kw = kws[k]; ResetMine();
            var bad = OwnerDriftMatrix.Run(Id, delegate { return RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(card, kw); }, delegate(string path) { ResetMine(); });
            R.Ok(bad.Count == 0 && ZeroAll(), "neg.truthMatrix." + kw + ".allAbilityTreeLeavesRejectedSilently", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
        }
        ResetMine();
        TruthDriftCase(R, pool, "EC21.targeted0to1", Ecs, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 1; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "EC21.cardType0to10", Stim, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "EC21.hasActiveAbility0to1", Ecs, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "EC21.hasAlternativeAbility0to1", Stim, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
        TruthDriftCase(R, pool, "EC21.abilitiesOrderSwapped", Ecs, delegate(CardAbilitiesTruth.CardDto tc) { var a = tc.abilities[0]; tc.abilities[0] = tc.abilities[1]; tc.abilities[1] = a; return delegate { var b = tc.abilities[0]; tc.abilities[0] = tc.abilities[1]; tc.abilities[1] = b; }; });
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
            R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null && DamagesField != null, "host.reflection.mutators.ready", "buff=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null) + " dmg=" + (DamagesField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosEcstasyNaturalHurt(R, pool); PosStimulationRealTacticStack(R, pool); });
            R.Section("EDGE", delegate { EdgeIndependentAndOwnerSides(R, pool); });
            R.Section("NEG", delegate { NegEmissionGuards(R, pool); NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegRuntimeDriftNaturalHurtAndStim(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
