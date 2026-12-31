// B519_AtomEc19_Assert.cs — 会话503 · 原子引擎 v22：EC19 Threnodic Noise Marine 整卡两行独立 lane `keyword_unit_ec19_noise_marine`
//   EC19（可见 EmperorsChildren 部队 · 3费 攻1/远4/血4/甲0 · 印 ecstasy=2）唯一 ability ab0 trigger715 Ecstasy ctx40：
//     lg0 ca40 buffSelf ta20 self：truth buff{buffType=3 addTrait, trait=220 bloodThirst, traitValue=0}（无 until*/旗标）⇒ TbApplyTrait 给载体自身永久+可叠层 bloodthirst（内部层数1）
//     lg1 ca20 doHeal ta20 self：truth heal{min1,max1,vo0} 固定治1 ⇒ RuleCore.HealUnit(ctx,carrier,1,false)；同行残留 buff{bt3,trait220} 是 ca20 不读的休眠残键，只入闸/投影、⛔不二次施加。
//   真行为路径：真 HurtWithSourceForTest 令带印刷 ecstasy 的 EC19 承伤从 >2 降到 ≤2 且未将死 → RuleCore.CheckEcstasyCrossing（无回合闸）→ 真触发链。
//   计数全独立：StructuredAtomEc19Runs/Steps/TraitApplied/HealCalls/HealActual/Declined/DriftRejects ＋ ResetStructuredAtomEc19ForTest；旧 `_atomKit`/v14–v20 计数每段断言 delta0。
//   口径：truth 漂移静默拒认（零 Drift、零计数；与 v16/v19 同族）；运行期投影漂移 Drift+1 整卡回落旧路（自然链旧正文 generic 仍会执行，另记）。0 RNG。
// 仅 Editor L1 实现级自测；ownerprobe 绿只是内环快测，Unity 权威由主对话复跑。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B519_AtomEc19_Assert
{
    const string Tag = "B519ATOMEC19";
    const int SeedBase = 519000;
    const string Lane = "keyword_unit_ec19_noise_marine";
    const string Owner = "atom_ec19_threnodic";
    const string Atom = "Ec19";
    const string Id = "EC19";
    const string Name = "Threnodic Noise Marine";
    const string Ecs = "ecstasy";
    const string BT = "bloodthirst";
    const string Tact = "ASH56";
    const string LogRoot = "原子引擎[Ec19]·EC19·ecstasy";

    static int Runs { get { return RuleCore.StructuredAtomEc19RunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomEc19StepsForTest; } }
    static int TraitApplied { get { return RuleCore.StructuredAtomEc19TraitAppliedForTest; } }
    static int HealCalls { get { return RuleCore.StructuredAtomEc19HealCallsForTest; } }
    static int HealActual { get { return RuleCore.StructuredAtomEc19HealActualForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomEc19DeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomEc19DriftRejectsForTest; } }
    static string Counters() { return RuleCore.StructuredAtomEc19CountersForTest; }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomEc19ForTest();
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomEcForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcMultiForTest();
        RuleCore.ResetStructuredAtomSummonFixedForTest(); RuleCore.ResetStructuredAtomCostReduceForTest(); RuleCore.ResetStructuredAtomControlStunForTest(); RuleCore.ResetStructuredAtomCodex145ForTest();
    }
    static bool OursRunZero() { return Runs == 0 && Steps == 0 && TraitApplied == 0 && HealCalls == 0 && HealActual == 0 && Declined == 0; }
    static bool OursZero() { return OursRunZero() && Drift == 0; }
    sealed class Kit { public int Runs, Steps, TraitApplied, HealCalls, HealActual, Declined, Drift; }
    static Kit Now() { return new Kit { Runs = Runs, Steps = Steps, TraitApplied = TraitApplied, HealCalls = HealCalls, HealActual = HealActual, Declined = Declined, Drift = Drift }; }
    static bool SameKit(Kit a, Kit b) { return a.Runs == b.Runs && a.Steps == b.Steps && a.TraitApplied == b.TraitApplied && a.HealCalls == b.HealCalls && a.HealActual == b.HealActual && a.Declined == b.Declined && a.Drift == b.Drift; }
    static string Signed(int d) { return (d >= 0 ? "+" : "") + d; }
    static string KitDelta(Kit b, Kit a) { return "runs" + Signed(a.Runs - b.Runs) + " steps" + Signed(a.Steps - b.Steps) + " traitApplied" + Signed(a.TraitApplied - b.TraitApplied) + " healCalls" + Signed(a.HealCalls - b.HealCalls) + " healActual" + Signed(a.HealActual - b.HealActual) + " declined" + Signed(a.Declined - b.Declined) + " drift" + Signed(a.Drift - b.Drift); }
    /// <summary>本 lane 一次正常越线执行的精确增量：runs+1 steps+2 traitApplied+1 healCalls+1 healActual+1 declined+0 drift+0。</summary>
    static bool Delta(Kit b, Kit a, int runs, int steps, int traitApplied, int healCalls, int healActual, int declined)
    {
        return a.Runs - b.Runs == runs && a.Steps - b.Steps == steps && a.TraitApplied - b.TraitApplied == traitApplied && a.HealCalls - b.HealCalls == healCalls
            && a.HealActual - b.HealActual == healActual && a.Declined - b.Declined == declined && a.Drift - b.Drift == 0;
    }

    // 旧 owner 计数（v1–v20 + v14/v15/v16 专属；本 lane 每段正例/边界/漂移都断言 delta0）
    struct OldKit
    {
        public int Exec, Steps, Applied, Stunned, Buffed, Declined, Drift, EcCalls, EcActual, HfCalls, HfActual, EmCalls, EmActual, SfRuns, SfSummoned, CrCasts, CrPinned,
            CtlRuns, CtlCalls, CtlApplied, CtlDeclined, CtlDrift, CxRuns, CxSteps, CxHits, CxDeclined, CxDrift, CxHealCalls, CxHealActual, CxStatHits, CxTraitHits, CxDrawCalls;
    }
    static OldKit NowOld()
    {
        return new OldKit
        {
            Exec = RuleCore.StructuredAtomExecutionsForTest, Steps = RuleCore.StructuredAtomStepsForTest, Applied = RuleCore.StructuredAtomAppliedForTest, Stunned = RuleCore.StructuredAtomStunnedForTest,
            Buffed = RuleCore.StructuredAtomBuffedForTest, Declined = RuleCore.StructuredAtomDeclinedForTest, Drift = RuleCore.StructuredAtomDriftRejectsForTest,
            EcCalls = RuleCore.StructuredAtomEcHealCallsForTest, EcActual = RuleCore.StructuredAtomEcHealActualForTest, HfCalls = RuleCore.StructuredAtomHealFixedCallsForTest, HfActual = RuleCore.StructuredAtomHealFixedActualForTest,
            EmCalls = RuleCore.StructuredAtomEcMultiHealCallsForTest, EmActual = RuleCore.StructuredAtomEcMultiHealActualForTest,
            SfRuns = RuleCore.StructuredAtomSummonFixedRunsForTest, SfSummoned = RuleCore.StructuredAtomSummonFixedSummonedForTest, CrCasts = RuleCore.StructuredAtomCostReduceCastsForTest, CrPinned = RuleCore.StructuredAtomCostReducePinnedForTest,
            CtlRuns = RuleCore.StructuredAtomControlStunRunsForTest, CtlCalls = RuleCore.StructuredAtomControlStunCallsForTest, CtlApplied = RuleCore.StructuredAtomControlStunAppliedForTest, CtlDeclined = RuleCore.StructuredAtomControlStunDeclinedForTest, CtlDrift = RuleCore.StructuredAtomControlStunDriftRejectsForTest,
            CxRuns = RuleCore.StructuredAtomCodex145RunsForTest, CxSteps = RuleCore.StructuredAtomCodex145StepsForTest, CxHits = RuleCore.StructuredAtomCodex145HitsForTest, CxDeclined = RuleCore.StructuredAtomCodex145DeclinedForTest, CxDrift = RuleCore.StructuredAtomCodex145DriftRejectsForTest,
            CxHealCalls = RuleCore.StructuredAtomCodex145HealCallsForTest, CxHealActual = RuleCore.StructuredAtomCodex145HealActualForTest, CxStatHits = RuleCore.StructuredAtomCodex145StatHitsForTest, CxTraitHits = RuleCore.StructuredAtomCodex145TraitHitsForTest, CxDrawCalls = RuleCore.StructuredAtomCodex145DrawCallsForTest,
        };
    }
    static bool OldZero(OldKit o)
    {
        return o.Exec == 0 && o.Steps == 0 && o.Applied == 0 && o.Stunned == 0 && o.Buffed == 0 && o.Declined == 0 && o.Drift == 0 && o.EcCalls == 0 && o.EcActual == 0 && o.HfCalls == 0 && o.HfActual == 0 && o.EmCalls == 0 && o.EmActual == 0
            && o.SfRuns == 0 && o.SfSummoned == 0 && o.CrCasts == 0 && o.CrPinned == 0 && o.CtlRuns == 0 && o.CtlCalls == 0 && o.CtlApplied == 0 && o.CtlDeclined == 0 && o.CtlDrift == 0
            && o.CxRuns == 0 && o.CxSteps == 0 && o.CxHits == 0 && o.CxDeclined == 0 && o.CxDrift == 0 && o.CxHealCalls == 0 && o.CxHealActual == 0 && o.CxStatHits == 0 && o.CxTraitHits == 0 && o.CxDrawCalls == 0;
    }
    static bool SameOld(OldKit a, OldKit b)
    {
        return a.Exec == b.Exec && a.Steps == b.Steps && a.Applied == b.Applied && a.Stunned == b.Stunned && a.Buffed == b.Buffed && a.Declined == b.Declined && a.Drift == b.Drift && a.EcCalls == b.EcCalls && a.EcActual == b.EcActual && a.HfCalls == b.HfCalls && a.HfActual == b.HfActual
            && a.EmCalls == b.EmCalls && a.EmActual == b.EmActual && a.SfRuns == b.SfRuns && a.SfSummoned == b.SfSummoned && a.CrCasts == b.CrCasts && a.CrPinned == b.CrPinned && a.CtlRuns == b.CtlRuns && a.CtlCalls == b.CtlCalls && a.CtlApplied == b.CtlApplied && a.CtlDeclined == b.CtlDeclined && a.CtlDrift == b.CtlDrift
            && a.CxRuns == b.CxRuns && a.CxSteps == b.CxSteps && a.CxHits == b.CxHits && a.CxDeclined == b.CxDeclined && a.CxDrift == b.CxDrift && a.CxHealCalls == b.CxHealCalls && a.CxHealActual == b.CxHealActual && a.CxStatHits == b.CxStatHits && a.CxTraitHits == b.CxTraitHits && a.CxDrawCalls == b.CxDrawCalls;
    }
    static string OldSig(OldKit o)
    {
        return "atomExec=" + o.Exec + " atomSteps=" + o.Steps + " applied=" + o.Applied + " stunned=" + o.Stunned + " buffed=" + o.Buffed + " atomDeclined=" + o.Declined + " atomDrift=" + o.Drift + " ecCalls=" + o.EcCalls + " ecActual=" + o.EcActual + " hfCalls=" + o.HfCalls + " hfActual=" + o.HfActual
            + " emCalls=" + o.EmCalls + " emActual=" + o.EmActual + " sfRuns=" + o.SfRuns + " sfSummoned=" + o.SfSummoned + " crCasts=" + o.CrCasts + " crPinned=" + o.CrPinned + " ctlRuns=" + o.CtlRuns + " ctlCalls=" + o.CtlCalls + " ctlApplied=" + o.CtlApplied + " ctlDeclined=" + o.CtlDeclined + " ctlDrift=" + o.CtlDrift
            + " cxRuns=" + o.CxRuns + " cxSteps=" + o.CxSteps + " cxHits=" + o.CxHits + " cxDeclined=" + o.CxDeclined + " cxDrift=" + o.CxDrift + " cxHealCalls=" + o.CxHealCalls + " cxHealActual=" + o.CxHealActual + " cxStatHits=" + o.CxStatHits + " cxTraitHits=" + o.CxTraitHits + " cxDrawCalls=" + o.CxDrawCalls;
    }

    // ---- 公共夹具（与 B509/B511 同形；只读真池/真 truth）-----------------------------------------------
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B519_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Prey(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 1, hp, 0); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B519_HERO0") }, new List<CardDef> { Hero("B519_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static bool DirectTactic(BattleContext ctx, int owner, CardDef card, UnitState chosen, out int fired) { return RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, owner, card, chosen, out fired); }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void FullRound(BattleContext ctx) { EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx); }
    static bool Empty(RuleCore.AtomEngineSnapshot[] a) { return a == null || a.Length == 0; }
    static bool EmptyT(RuleCore.AtomEc19Snapshot[] a) { return a == null || a.Length == 0; }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }
    static string Tail(BattleContext ctx, int from, int max = 12) { var sb = new StringBuilder(); for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++) { string s = ctx.Events[i] ?? ""; if (s.Length > 520) s = s.Substring(0, 520); sb.Append(" | E").Append(i).Append(' ').Append(s); } return sb.ToString(); }
    static int LogIdx(BattleContext ctx, int from, string needle) { for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; } return -1; }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static string LogAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count ? (ctx.Events[idx] ?? "") : ""; }
    static int HealEventCount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n++; } return n; }
    static int HealEventAmount(BattleContext ctx, int from) { int n = 0; for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) n += e.Amount; } return n; }
    static int HealEventOwner(BattleContext ctx, int from) { for (int i = Math.Max(0, from); i < ctx.ActionLog.Count; i++) { var e = ctx.ActionLog[i]; if (e != null && e.Kind == EvtKind.Heal) return e.Player; } return -9; }
    static string KwSig(UnitState u) { var sb = new StringBuilder(); foreach (var kv in u.Keywords) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(','); return sb.ToString(); }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        sb.Append(u.Name ?? "?").Append(" atk=").Append(u.Attack).Append(" rng=").Append(u.RangedAttack).Append(" arm=").Append(u.Armor).Append(" hp=").Append(u.Health).Append('/').Append(u.MaxHealth)
          .Append(" alive=").Append(u.IsAlive ? 1 : 0).Append(" rem=").Append(u.IsRemnant ? 1 : 0).Append(" tmp=").Append(u.TempBuffs != null ? u.TempBuffs.Count : -1).Append(" tr=").Append(u.TraitEffects != null ? u.TraitEffects.Count : -1)
          .Append(" quota=").Append(RuleCore.ActionQuota(u)).Append(" kw[").Append(KwSig(u)).Append("] rec[");
        if (u.TraitEffects != null) for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r == null) continue; sb.Append(r.Trait).Append("/bt").Append(r.BuffType).Append("/tv").Append(r.TraitValue).Append("/stack").Append(r.StackType).Append("/ext").Append(r.Extrinsic ? 1 : 0).Append("/timing").Append(r.TimingBits).Append("/perm").Append(r.Permanent ? 1 : 0).Append("/w2").Append(r.StructuredW2 ? 1 : 0).Append("/src").Append(r.Source ?? "null").Append(';'); }
        sb.Append(']'); return sb.ToString();
    }

    // ==================================================================================================
    //  DATA：新 lane 恰认领 EC19 一张两行；旧 lane/旧绑定不动；truth/runtime 只读快照
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest(Ecs) == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ECSTASY") == 715 && RuleCore.StructuredAtomTriggerOfKeywordForTest("stimulation") == 710 && RuleCore.StructuredAtomTriggerOfKeywordForTest("cruelty") == 720, "data.bindings.ecstasy715_stim710_cruelty720", "ecs=" + RuleCore.StructuredAtomTriggerOfKeywordForTest(Ecs));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("codex") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("") == -1, "data.bindings.rallyCodexNotAdded", "rally/codex=-1");
        var c = Get(pool, Id);
        R.Ok(c != null && c.Cost == 3 && c.Attack == 1 && c.RangedAttack == 4 && c.Health == 4 && c.KwValue("armour") == 0 && c.CardType == 0 && c.IsUnit && c.Targeted == 0, "data.EC19.runtimePrintedStats3_1_4_4_0_unitTargeted0", c == null ? "null" : ("cost=" + c.Cost + " atk=" + c.Attack + " rng=" + c.RangedAttack + " hp=" + c.Health + " arm=" + c.KwValue("armour") + " type=" + c.CardType));
        R.Ok(c != null && c.Has(KeywordTable.Ecstasy) && c.EcstasyX == 2 && !c.Has(KeywordTable.BloodThirst) && !c.Has(KeywordTable.Stimulation) && c.Keywords != null && c.Keywords.Count == 1, "data.EC19.printedKeywordsOnlyEcstasyX2_noBloodThirstInitially", c == null ? "null" : ("kw=[" + KwSig(new UnitState(c, false)) + "] X=" + c.EcstasyX));
        R.Ok(RuleCore.StructuredTraitBuffTraitKeyForTest(220) == BT && KeywordTable.BloodThirst == BT && KeywordTable.Ecstasy == Ecs, "data.TbTraitKey220.bloodthirst_existingMappingUnchanged", "key220=" + RuleCore.StructuredTraitBuffTraitKeyForTest(220));
        R.Ok(RuleCore.StructuredAtomOwnsEc19ForTest(c) && RuleCore.StructuredAtomEc19OwnsKeywordForTest(c, Ecs) && RuleCore.StructuredAtomEc19OwnsKeywordForTest(c, "ECSTASY") && RuleCore.StructuredAtomEc19OwnsKeywordForTest(c, "Ecstasy"), "data.EC19.ownedByV22.caseInsensitiveCanonical", Counters());
        R.Ok(!RuleCore.StructuredAtomOwnsEc19ForTest(null) && EmptyT(RuleCore.StructuredAtomEc19SnapshotForTest(null)) && !RuleCore.StructuredAtomEc19OwnsKeywordForTest(null, Ecs), "data.v22.nullCardRejected", Counters());
        string[] wrong = { "cruelty", "rally", "regiment", "penitence", "ambush", "strike", "codex", "artifice", "stimulation", " ", "ecstasy ", " ecstasy", "ecstasy2", "ECSTASY!" };
        int wrongAccepted = 0;
        for (int i = 0; i < wrong.Length; i++) if (RuleCore.StructuredAtomEc19OwnsKeywordForTest(c, wrong[i]) || RuleCore.StructuredAtomEc19OwnsKeywordForTest(Get(pool, "EC21"), wrong[i])) wrongAccepted++;
        R.Ok(wrongAccepted == 0 && !RuleCore.StructuredAtomEc19OwnsKeywordForTest(c, "") && !RuleCore.StructuredAtomEc19OwnsKeywordForTest(c, null) && !RuleCore.StructuredAtomEc19OwnsKeywordForTest(Get(pool, "EC21"), Ecs) && !RuleCore.StructuredAtomEc19OwnsKeywordForTest(Get(pool, "EC18"), Ecs) && !RuleCore.StructuredAtomEc19OwnsKeywordForTest(Get(pool, "EC24"), Ecs) && !RuleCore.StructuredAtomEc19OwnsKeywordForTest(Get(pool, "EC25"), Ecs), "data.v22.wrongKeywordsAndOtherCardsRejectedSilently", "accepted=" + wrongAccepted + " " + Counters());
        var snap = c == null ? null : RuleCore.StructuredAtomEc19SnapshotForTest(c);
        R.Ok(snap != null && snap.Length == 1, "data.EC19.snapshotExactly1", snap == null ? "null" : ("n=" + snap.Length));
        if (snap != null && snap.Length == 1)
        {
            var s = snap[0];
            R.Ok(s.Owner == Owner && s.CardId == Id && s.Name == Name && s.Lane == Lane && s.Atom == Atom && s.Keyword == Ecs && s.TriggerNumber == 715 && s.AbilityIndex == 0 && s.AbilityContext == 40 && s.CardType == 0 && s.LogicCount == 2, "data.v22.snapshot.header", "owner=" + s.Owner + " id=" + s.CardId + " name=" + s.Name + " lane=" + s.Lane + " atom=" + s.Atom + " kw=" + s.Keyword + " trig=" + s.TriggerNumber + " ab=" + s.AbilityIndex + " ctx=" + s.AbilityContext + " ct=" + s.CardType + " n=" + s.LogicCount);
            R.Ok(s.AbilityCanons != null && s.AbilityCanons.Length == 1 && s.AbilityCanons[0] == "abilityContext=40;trigger=715" && s.LogicCanons != null && s.LogicCanons.Length == 1 && s.LogicCanons[0] != null && s.LogicCanons[0].Length == 2
                && s.LogicCanons[0][0] == "buff=buffType=3;trait=220;chosenAbility=40;targetCriteria=targetsAffected=20" && s.LogicCanons[0][1] == "buff=buffType=3;trait=220;chosenAbility=20;heal=maxValue=1;minValue=1;targetCriteria=targetsAffected=20", "data.v22.snapshot.canonExactWholeAbility2Rows", "ab=[" + (s.AbilityCanons == null ? "null" : string.Join("|", s.AbilityCanons)) + "] logic=[" + (s.LogicCanons == null || s.LogicCanons.Length == 0 ? "null" : string.Join(" || ", s.LogicCanons[0])) + "]");
            R.Ok(ArrS(s.StepKinds) == "AddTrait/Heal" && Arr(s.StepCa) == "40/20" && Arr(s.StepTa) == "20/20" && Arr(s.StepTraitNumber) == "220/0" && Arr(s.StepTraitValue) == "0/0" && Arr(s.StepExpiry) == "0/0" && Arr(s.StepHealAmount) == "0/1", "data.v22.snapshot.stepsOrderTrait220PermanentThenHeal1", "kinds=" + ArrS(s.StepKinds) + " ca=" + Arr(s.StepCa) + " ta=" + Arr(s.StepTa) + " trait=" + Arr(s.StepTraitNumber) + "/" + Arr(s.StepTraitValue) + " exp=" + Arr(s.StepExpiry) + " heal=" + Arr(s.StepHealAmount));
            R.Ok(s.TraitKeyNumber == 220 && s.TraitKey == BT && s.TraitKeyInternalValue == 1 && s.HealTargetShape == "ta20_self" && s.HealMin == 1 && s.HealMax == 1 && s.HealValueOptions == 0 && s.HealRows == 1 && s.DormantBuffType == 3 && s.DormantTrait == 220 && s.DormantTraitValue == 0, "data.v22.snapshot.traitKeyBloodthirstLayer1_dormantBuffRegisteredOnly", "key=" + s.TraitKey + "#" + s.TraitKeyInternalValue + " heal=" + s.HealMin + ".." + s.HealMax + "/vo" + s.HealValueOptions + " rows=" + s.HealRows + " dormant=" + s.DormantBuffType + "/" + s.DormantTrait + "/" + s.DormantTraitValue);
            R.Ok(s.CardCost == 3 && s.CardMelee == 1 && s.CardRange == 4 && s.CardHealth == 4 && s.CardArmour == 0 && s.CardEcstasyX == 2 && s.CardType == 0, "data.v22.snapshot.cardFacts", "card=" + s.CardCost + "/" + s.CardMelee + "/" + s.CardRange + "/" + s.CardHealth + "/" + s.CardArmour + " X=" + s.CardEcstasyX);
        }
        // 旧 v1–v20 对 EC19 的既有认领面逐项仍为 false / 快照空（新 lane 不写进任何旧快照面）
        bool oldClaims = RuleCore.StructuredAtomOwnsKeywordForTest(c, Ecs) || RuleCore.StructuredAtomKeywordForCardForTest(c) != null || !Empty(RuleCore.StructuredAtomSnapshotForTest(c))
            || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || !Empty(RuleCore.StructuredAtomKeywordUnitEcActionsSnapshotForTest(c)) || RuleCore.StructuredAtomOwnsHealFixedForTest(c) || !Empty(RuleCore.StructuredAtomHealFixedSnapshotForTest(c))
            || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, Ecs) || !Empty(RuleCore.StructuredAtomEcMultiAbilitySnapshotForTest(c, Ecs)) || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || !Empty(RuleCore.StructuredAtomUnitAddTraitSnapshotForTest(c))
            || RuleCore.StructuredAtomOwnsBodySingleAddTraitForTest(c) || !Empty(RuleCore.StructuredAtomBodySingleAddTraitSnapshotForTest(c)) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) || !Empty(RuleCore.StructuredAtomKeywordUnitPositiveStatsSnapshotForTest(c))
            || RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) || RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c) || RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) || RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) || RuleCore.StructuredAtomOwnsCostReduceTacticForTest(c) || RuleCore.StructuredAtomOwnsControlStunForTest(c) || RuleCore.StructuredAtomOwnsCodex145ForTest(c);
        R.Ok(!oldClaims, "data.EC19.oldV1toV20PredicatesAndSnapshotsAllReject", "oldClaims=" + oldClaims);
        int total = 0; var ids = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var x = pool[i]; if (x == null) continue;
            bool ownE = RuleCore.StructuredAtomOwnsEc19ForTest(x), ownK = RuleCore.StructuredAtomEc19OwnsKeywordForTest(x, Ecs);
            if (ownE || ownK) { total++; ids.Add(x.Id + ":" + (ownE ? "card" : "") + (ownK ? "kw" : "")); }
            if (x.Id != Id && (RuleCore.StructuredAtomEc19OwnsKeywordForTest(x, Ecs) || !EmptyT(RuleCore.StructuredAtomEc19SnapshotForTest(x)))) ids.Add("LEAK:" + x.Id);
        }
        R.Ok(total == 1 && ids.Count == 1 && ids[0] == Id + ":cardkw", "data.pool.exactClaimSet.onlyEC19", "total=" + total + " ids=" + string.Join(",", ids.ToArray()));
        R.Ok(OursZero() && OldZero(NowOld()), "data.scan.noCountersNoDriftNoOldCounters", Counters() + " | " + OldSig(NowOld()));
        ResetMine();
    }

    // ==================================================================================================
    //  POS①：真 Hurt 令真 EC19 承伤越线 → 先永久 bloodthirst(1) 再治愈 1（Active0 己方 / Active1 非行动方 / 敌方侧各一 + 低血份）
    // ==================================================================================================
    static void EcstasyHurtCase(OwnerAssertReporter R, List<CardDef> pool, string name, bool toActiveOne, int carrierSide, int startHp, int dmgAmount, int seed)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var card = Get(pool, Id);
        if (card == null) { R.Ok(false, "pos.hurt." + name + ".setup", "card missing"); return; }
        if (toActiveOne) EndAndPump(ctx);
        var u = Place(ctx, carrierSide, BoardSlots.Right, 0, card);
        if (u == null) { R.Ok(false, "pos.hurt." + name + ".setup", "place failed"); return; }
        int wantActive = toActiveOne ? 1 : 0;
        u.Health = startHp;
        string s0 = Stats(u); OldKit old0 = NowOld(); Kit k0 = Now();
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(carrierSide);
        int expectedActual = Math.Max(1, dmgAmount - u.Armor); int low = startHp - expectedActual; int expectedHealed = Math.Min(1, u.MaxHealth - low); int finalHp = low + expectedHealed;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, u, dmgAmount, "B519_ECSTASY_DMG"); RuleCore.PumpActionQueues(ctx);
        R.Ok(ctx.Active == wantActive && u.OwnerSeat == carrierSide && startHp > 2 && low <= 2 && low > 0 && expectedHealed == 1 && dealt == expectedActual, "pos.hurt." + name + ".premiseCrossesDownFromAbove2_aliveActiveSideOwner", "active=" + ctx.Active + " ownerSeat=" + u.OwnerSeat + " start=" + startHp + " dmg=" + dmgAmount + " dealt=" + dealt + " low=" + low + " wantActive=" + wantActive);
        R.Ok(u.IsAlive && u.Health == finalHp && finalHp == low + 1 && u.Attack == 1 && u.RangedAttack == 4 && u.Armor == 0 && u.MaxHealth == 4 && u.TempBuffs != null && u.TempBuffs.Count == 0, "pos.hurt." + name + ".realHurtCrossTraitThenHeal1Only.statsAndMaxUnchangedNoTempBuff", "dealt=" + dealt + " low=" + low + " final=" + finalHp + " before=[" + s0 + "] after=[" + Stats(u) + "]");
        R.Ok(u.TraitEffects != null && u.TraitEffects.Count == 1 && u.TraitEffects[0] != null, "pos.hurt." + name + ".exactlyOneTraitRecord", "after=[" + Stats(u) + "]");
        if (u.TraitEffects != null && u.TraitEffects.Count == 1 && u.TraitEffects[0] != null)
        {
            var rec = u.TraitEffects[0];
            R.Ok(rec.Trait == BT && rec.BuffType == 3 && rec.TraitValue == 1 && rec.StackType == UnitState.TraitStackAdd && !rec.Extrinsic && rec.TimingBits == 0 && !rec.Permanent && rec.StructuredW2 && rec.Source == u.Name, "pos.hurt." + name + ".traitRecord.bloodthirst_bt3_tv1_add_stack_permanentDuration_structuredW2", "rec=" + rec.Trait + "/bt" + rec.BuffType + "/tv" + rec.TraitValue + "/stack" + rec.StackType + "/timing" + rec.TimingBits + "/w2" + rec.StructuredW2 + "/src" + rec.Source);
        }
        R.Ok(u.Has(KeywordTable.BloodThirst) && u.KwValue(BT) == 1 && u.Has(KeywordTable.Ecstasy) && u.KwValue(Ecs) == 2 && u.Keywords.Count == 2 && RuleCore.ActionQuota(u) == 2, "pos.hurt." + name + ".trait220MappedToBloodthirst_layer1_actionQuota1to2_onlyEcstasyPlusBloodThirst", "kw=[" + KwSig(u) + "] quota=" + RuleCore.ActionQuota(u));
        R.Ok(Delta(k0, Now(), 1, 2, 1, 1, 1, 0) && OldZero(NowOld()) && SameOld(old0, NowOld()), "pos.hurt." + name + ".counters.runs1_steps2_traitApplied1_healCalls1_healActual1_declined0_drift0.oldDelta0", KitDelta(k0, Now()) + " | old " + OldSig(NowOld()));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.hurt." + name + ".zeroRng", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(ctx.Tally.HealDoneOf(carrierSide) == hd0 + 1 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 1 && HealEventOwner(ctx, al0) == carrierSide, "pos.hurt." + name + ".healEventOnceAmount1OwnerCarrierSide", "n=" + HealEventCount(ctx, al0) + " amt=" + HealEventAmount(ctx, al0) + " owner=" + HealEventOwner(ctx, al0) + " tallyΔ=" + (ctx.Tally.HealDoneOf(carrierSide) - hd0));
        int i0 = LogIdx(ctx, ev0, LogRoot + "·step0"), i1 = LogIdx(ctx, ev0, LogRoot + "·step1"), i2 = LogIdx(ctx, ev0, LogRoot + "：v22 EC19 整卡结算完成 2 步");
        R.Ok(i0 >= 0 && i1 > i0 && i2 > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.hurt." + name + ".atomLogs.step0ThenStep1ThenSummary3_onlyThisLane", Tail(ctx, ev0, 10));
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), L2 = LogAt(ctx, i2);
        R.Ok(L0.IndexOf("trigger 715", StringComparison.Ordinal) >= 0 && L0.IndexOf("ca40 buffSelf", StringComparison.Ordinal) >= 0 && L0.IndexOf("trait=220（bloodthirst）", StringComparison.Ordinal) >= 0 && L0.IndexOf("到期=永久", StringComparison.Ordinal) >= 0 && L0.IndexOf("TbApplyTrait 返回真", StringComparison.Ordinal) >= 0
            && L0.IndexOf("已施加到载体自身", StringComparison.Ordinal) >= 0 && L0.IndexOf("嗜血层数 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("ActionQuota 现 2", StringComparison.Ordinal) >= 0 && L0.IndexOf("runs=1 steps=1 traitApplied=1 healCalls=0 healActual=0", StringComparison.Ordinal) >= 0,
            "pos.hurt." + name + ".step0Log.ca40First_trait220PermanentViaTbApplyTrait_counterBeforeHeal", L0);
        R.Ok(L1.IndexOf("trigger 715", StringComparison.Ordinal) >= 0 && L1.IndexOf("ca20 doHeal 固定 1", StringComparison.Ordinal) >= 0 && L1.IndexOf("休眠残键", StringComparison.Ordinal) >= 0 && L1.IndexOf("⛔不二次施加", StringComparison.Ordinal) >= 0 && L1.IndexOf("RuleCore.HealUnit 声明 1 实际回血 1", StringComparison.Ordinal) >= 0
            && L1.IndexOf("Health " + low + "/4→" + finalHp + "/4", StringComparison.Ordinal) >= 0 && L1.IndexOf("runs=1 steps=2 traitApplied=1 healCalls=1 healActual=1", StringComparison.Ordinal) >= 0,
            "pos.hurt." + name + ".step1Log.ca20Heal1Actual1Self_dormantBuffNotCast_traitAlreadyApplied", L1);
        R.Ok(L2.IndexOf("fired=2", StringComparison.Ordinal) >= 0 && L2.IndexOf("traitHits=1 healHits=1 healDeclared=1 healActual=1", StringComparison.Ordinal) >= 0 && L2.IndexOf("runs=1 steps=2 traitApplied=1 healCalls=1 healActual=1 declined=0 drift=0", StringComparison.Ordinal) >= 0, "pos.hurt." + name + ".summaryLog.fired2_traitHits1_healHits1_actual1", L2);
        R.Ok(CountLog(ctx, ev0, "卡表 `healCriteria`") == 0 && CountLog(ctx, ev0, "给了 1 个目标") == 0, "pos.hurt." + name + ".legacyTextOpsDidNotRun_oldGenericQuiet", Tail(ctx, ev0, 10));
        ResetMine();
    }

    static void PosEcstasyNaturalHurt(OwnerAssertReporter R, List<CardDef> pool)
    {
        EcstasyHurtCase(R, pool, "active0Owner0_full4take2to2heal1to3", false, 0, 4, 2, SeedBase + 10);
        EcstasyHurtCase(R, pool, "active1NonActiveOwner0_full4take2to2heal1to3", true, 0, 4, 2, SeedBase + 11);
        EcstasyHurtCase(R, pool, "active0EnemyOwner1_full4take2to2heal1to3", false, 1, 4, 2, SeedBase + 12);
        EcstasyHurtCase(R, pool, "active0Owner0_full4take3to1heal1to2", false, 0, 4, 3, SeedBase + 13);
    }

    // ==================================================================================================
    //  POS②：回血后再越线 → 原版无一次性标记：再发一次；bloodthirst 同刻同组可叠（层数 1→2、单条记录 TraitValue=2）；满血治0；过整轮保留
    // ==================================================================================================
    static void PosRepeatedCrossingStackAndPermanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || u == null) { R.Ok(false, "pos.repeat.setup", "missing"); return; }
        OldKit old0 = NowOld(); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        R.Ok(u.Health == 4 && u.MaxHealth == 4 && !u.Has(KeywordTable.BloodThirst) && u.TraitEffects.Count == 0 && RuleCore.ActionQuota(u) == 1, "pos.repeat.before.full4_noTraitQuota1", Stats(u));
        int dealt1 = RuleCore.HurtWithSourceForTest(ctx, u, 2, "B519_REPEAT_1"); RuleCore.PumpActionQueues(ctx); Kit k1 = Now();
        R.Ok(dealt1 == 2 && u.IsAlive && u.Health == 3 && u.KwValue(BT) == 1 && u.TraitEffects.Count == 1 && u.TraitEffects[0].TraitValue == 1 && u.TempBuffs.Count == 0 && RuleCore.ActionQuota(u) == 2 && Delta(k0, k1, 1, 2, 1, 1, 1, 0), "pos.repeat.firstCross.4to2healTo3.bloodthirstLayer1_singleRecord1", Stats(u) + " | " + KitDelta(k0, k1));
        int ev1 = ctx.Events.Count, al1 = ctx.ActionLog.Count;
        int dealt2 = RuleCore.HurtWithSourceForTest(ctx, u, 2, "B519_REPEAT_2"); RuleCore.PumpActionQueues(ctx); Kit k2 = Now();
        R.Ok(dealt2 == 2 && u.IsAlive && u.Health == 2 && u.KwValue(BT) == 2 && u.KwValue(Ecs) == 2 && u.Keywords.Count == 2 && u.TraitEffects.Count == 1 && u.TraitEffects[0].TraitValue == 2 && u.TraitEffects[0].StackType == UnitState.TraitStackAdd && u.TempBuffs.Count == 0 && RuleCore.ActionQuota(u) == 2,
            "pos.repeat.secondCrossAfterHeal.3to1healTo2.samePermanentRecordTraitValue2_kwLayer2_quotaStill2", Stats(u));
        R.Ok(Delta(k1, k2, 1, 2, 1, 1, 1, 0) && Delta(k0, k2, 2, 4, 2, 2, 2, 0) && OldZero(NowOld()) && SameOld(old0, NowOld()), "pos.repeat.counters.cumulativeRuns2Steps4Trait2HealCalls2Actual2Declined0.oldDelta0", KitDelta(k0, k2) + " | old " + OldSig(NowOld()));
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.repeat.zeroRngAcrossBothCrossings", "ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(HealEventCount(ctx, al0) == 2 && HealEventAmount(ctx, al0) == 2, "pos.repeat.twoHealEventsEachAmount1", "n=" + HealEventCount(ctx, al0) + " amt=" + HealEventAmount(ctx, al0));
        int s0a = LogIdx(ctx, ev0, LogRoot + "·step0"), s1a = LogIdx(ctx, ev0, LogRoot + "·step1"), s0b = LogIdx(ctx, ev1, LogRoot + "·step0"), s1b = LogIdx(ctx, ev1, LogRoot + "·step1");
        R.Ok(s0a >= 0 && s1a > s0a && s0b > s1a && s1b > s0b && CountLog(ctx, ev0, "原子引擎[") == 6 && CountLog(ctx, ev1, "原子引擎[") == 3 && CountLog(ctx, ev0, LogRoot + "：v22 EC19 整卡结算完成 2 步") == 2, "pos.repeat.atomLogs.threeEachCrossing(step0,step1,summary)x2", Tail(ctx, ev1, 8));
        string La = LogAt(ctx, s0a), Lb = LogAt(ctx, s0b), Lhb = LogAt(ctx, s1b);
        R.Ok(La.IndexOf("嗜血层数 0→1", StringComparison.Ordinal) >= 0 && La.IndexOf("TraitEffects 0→1", StringComparison.Ordinal) >= 0 && Lb.IndexOf("嗜血层数 1→2", StringComparison.Ordinal) >= 0 && Lb.IndexOf("TraitEffects 1→1", StringComparison.Ordinal) >= 0 && Lhb.IndexOf("Health 1/4→2/4", StringComparison.Ordinal) >= 0 && Lhb.IndexOf("healCalls=2 healActual=2", StringComparison.Ordinal) >= 0,
            "pos.repeat.logs.secondHitLayers1to2_traitRecordsStay1_heal1to2", La + " || " + Lb + " || " + Lhb);
        // 已在阈值上（Health=2==X）再掉 1：hpBefore 不 > X，不是新跨越 ⇒ 不触发
        Kit k3 = Now(); int ev3 = ctx.Events.Count, al3 = ctx.ActionLog.Count;
        int dealt3 = RuleCore.HurtWithSourceForTest(ctx, u, 1, "B519_REPEAT_AT_THRESHOLD"); RuleCore.PumpActionQueues(ctx);
        R.Ok(dealt3 == 1 && u.IsAlive && u.Health == 1 && u.KwValue(BT) == 2 && u.TraitEffects[0].TraitValue == 2 && SameKit(k3, Now()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev3, "原子引擎[") == 0 && HealEventCount(ctx, al3) == 0 && OldZero(NowOld()), "pos.repeat.atThreshold2take1to1.noNewCrossing.noExtraTraitHealCounts", Stats(u) + " | " + KitDelta(k3, Now()));
        // 永久（无 until 旗标）：过完整一轮（己方→敌方→己方）血嗜层数/单条记录/TempBuffs0/属性全保留；无额外触发计数/日志/治疗
        Kit kb = Now(); int evb = ctx.Events.Count, alb = ctx.ActionLog.Count, rib = ctx.RandomNumbersIndex;
        FullRound(ctx);
        R.Ok(ctx.Active == 0 && u.IsAlive && u.Health == 1 && u.MaxHealth == 4 && u.Attack == 1 && u.RangedAttack == 4 && u.Armor == 0 && u.KwValue(BT) == 2 && u.KwValue(Ecs) == 2 && u.Has(KeywordTable.BloodThirst) && u.Keywords.Count == 2 && u.TraitEffects.Count == 1 && u.TraitEffects[0].TraitValue == 2 && u.TraitEffects[0].TimingBits == 0 && u.TempBuffs.Count == 0 && RuleCore.ActionQuota(u) == 2,
            "pos.repeat.permanentAcrossFullRound.layers2_record2_timing0_temp0_quota2_statsAlive", Stats(u) + " active=" + ctx.Active);
        R.Ok(SameKit(kb, Now()) && ctx.RandomNumbersIndex == rib && CountLog(ctx, evb, "原子引擎[") == 0 && HealEventCount(ctx, alb) == 0 && OldZero(NowOld()), "pos.repeat.fullRound.noExtraCountsNoAtomLogsNoHeal.NoOldCounters", KitDelta(kb, Now()) + " | " + Tail(ctx, evb, 6));
        ResetMine();
    }

    // ==================================================================================================
    //  EDGE：满血直调（声明1实际0、自己为目标忽略chosen、仍先上血嗜）；corrupt 由 HealUnit 拒收；残骸/已死防御边界
    // ==================================================================================================
    static void EdgeFullHealthAndSelfTarget(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40); var card = Get(pool, Id); var carrier = Place(ctx, 0, BoardSlots.Right, 0, card); var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B519_ALLY", 5));
        if (card == null || carrier == null || ally == null) { R.Ok(false, "edge.full.setup", "missing"); return; }
        ally.Health = 2; string allyB = Stats(ally), cB = Stats(carrier); OldKit old0 = NowOld(); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0), hdA = ctx.Tally.HealDoneOf(1);
        int fired = -1; bool claimed = DirectKeyword(ctx, carrier, Ecs, ally, out fired);
        R.Ok(claimed && fired == 1 && carrier.IsAlive && carrier.Health == 4 && carrier.Health == carrier.MaxHealth && carrier.Attack == 1 && carrier.RangedAttack == 4 && carrier.Armor == 0 && carrier.MaxHealth == 4 && carrier.TempBuffs.Count == 0, "edge.fullHealthDirect.claimed.fired1OnlyTrait.noOverhealHpStays4", "claimed=" + claimed + " fired=" + fired + " carrier=[" + Stats(carrier) + "] before=[" + cB + "]");
        R.Ok(carrier.Has(KeywordTable.BloodThirst) && carrier.KwValue(BT) == 1 && carrier.TraitEffects.Count == 1 && carrier.TraitEffects[0].TraitValue == 1 && RuleCore.ActionQuota(carrier) == 2, "edge.fullHealthDirect.ca40StillAppliedFirst.bloodthirst1_quota2", Stats(carrier));
        R.Ok(Stats(ally) == allyB && ally.Health == 2 && ally.KwValue(BT) == 0 && ally.TraitEffects.Count == 0 && !ally.Has(KeywordTable.BloodThirst), "edge.fullHealthDirect.ta20SelfIgnoresChosenAlly_allyUntouched", "ally=[" + Stats(ally) + "]");
        R.Ok(Delta(k0, Now(), 1, 2, 1, 1, 0, 0) && OldZero(NowOld()) && SameOld(old0, NowOld()), "edge.fullHealthDirect.counters.runs1_steps2_traitApplied1_healCalls1_healActual0_declined0", KitDelta(k0, Now()) + " | old " + OldSig(NowOld()));
        R.Ok(ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0 && ctx.Tally.HealDoneOf(0) == hd0 && ctx.Tally.HealDoneOf(1) == hdA, "edge.fullHealthDirect.zeroRngNoHealEventNoHealDone", "ri=" + ctx.RandomNumbersIndex + " healEvents=" + HealEventCount(ctx, al0));
        int i0 = LogIdx(ctx, ev0, LogRoot + "·step0"), i1 = LogIdx(ctx, ev0, LogRoot + "·step1"), i2 = LogIdx(ctx, ev0, LogRoot + "：v22 EC19 整卡结算完成 2 步");
        string L1 = LogAt(ctx, i1), L2 = LogAt(ctx, i2);
        R.Ok(i0 >= 0 && i1 > i0 && i2 > i1 && CountLog(ctx, ev0, "原子引擎[") == 3 && L1.IndexOf("HealUnit 声明 1 实际回血 0", StringComparison.Ordinal) >= 0 && L1.IndexOf("Health 4/4→4/4", StringComparison.Ordinal) >= 0 && L2.IndexOf("fired=1 traitHits=1 healHits=0 healDeclared=1 healActual=0", StringComparison.Ordinal) >= 0 && L2.IndexOf("healCalls=1 healActual=0 declined=0", StringComparison.Ordinal) >= 0,
            "edge.fullHealthDirect.logs.declared1Actual0_healHits0_fired1TraitHits1_declined0", L1 + " || " + L2);
        ResetMine();

        // corrupt：HealUnit 第二道闸拒收 → 声明1实际0/无Heal事件/HP不动；ca40 先已施加（证明两行各自独立按原语闸走）
        var ctx2 = Ctx(pool, SeedBase + 41); var card2 = Get(pool, Id); var u2 = Place(ctx2, 0, BoardSlots.Right, 0, card2);
        if (card2 == null || u2 == null) { R.Ok(false, "edge.corrupt.setup", "missing"); return; }
        u2.Health = 2; u2.AddKeyword("corrupt", 1); int ri2 = ctx2.RandomNumbersIndex, ev2 = ctx2.Events.Count, al2 = ctx2.ActionLog.Count; Kit kk0 = Now(); int f2 = -1;
        bool c2 = DirectKeyword(ctx2, u2, Ecs, null, out f2);
        R.Ok(c2 && f2 == 1 && u2.IsAlive && u2.Health == 2 && u2.MaxHealth == 4 && u2.Has("corrupt") && u2.KwValue("corrupt") == 1 && u2.KwValue(BT) == 1 && u2.TraitEffects.Count == 1 && u2.TraitEffects[0].TraitValue == 1 && RuleCore.ActionQuota(u2) == 2, "edge.corruptDirect.traitAppliedFirst_healRefusedByHealUnit_hpStays2_fired1", Stats(u2));
        R.Ok(Delta(kk0, Now(), 1, 2, 1, 1, 0, 0) && ctx2.RandomNumbersIndex == ri2 && HealEventCount(ctx2, al2) == 0 && CountLog(ctx2, ev2, "Tried to heal corrupt unit") == 1 && LogAt(ctx2, LogIdx(ctx2, ev2, LogRoot + "·step1")).IndexOf("声明 1 实际回血 0（Health 2/4→2/4）", StringComparison.Ordinal) >= 0 && OldZero(NowOld()), "edge.corruptDirect.counters_actual0_declined0_noHealEvent_healUnitGuardLog", KitDelta(kk0, Now()) + " | " + Tail(ctx2, ev2, 8));
        ResetMine();
    }

    static void EdgeRemnantAndDeadDirect(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 残骸（直调边界；自然越线因 EnoughPendingDamageToDie 不会走到）：TbApplyTrait bt3 对残骸整条不生效；HealUnit 满血 actual0；fired0 declined1
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 45); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "edge.remnant.setup", "missing"); return; }
          u.IsRemnant = true; string before = Stats(u); OldKit old0 = NowOld(); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; int fired = -1;
          bool claimed = DirectKeyword(ctx, u, Ecs, null, out fired);
          R.Ok(claimed && fired == 0 && u.IsAlive && u.IsRemnant && u.Health == 4 && u.MaxHealth == 4 && !u.Has(KeywordTable.BloodThirst) && u.KwValue(BT) == 0 && u.TraitEffects.Count == 0 && u.TempBuffs.Count == 0 && RuleCore.ActionQuota(u) == 1 && Stats(u) == before,
              "edge.remnantDirect.claimedFired0.tbApplyTraitRefusesAddTrait3OnRemnant_healFullActual0_stateUnchanged", "claimed=" + claimed + " fired=" + fired + " before=[" + before + "] after=[" + Stats(u) + "]");
          R.Ok(Delta(k0, Now(), 1, 2, 0, 1, 0, 1) && OldZero(NowOld()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0, "edge.remnantDirect.counters.runs1_steps2_trait0_healCalls1_actual0_declined1.zeroRngNoHeal", KitDelta(k0, Now()) + " | old " + OldSig(NowOld()));
          int iRem = LogIdx(ctx, ev0, "是残骸"), i0 = LogIdx(ctx, ev0 + Math.Max(0, iRem - ev0) + 1, LogRoot + "·step0"), i1 = LogIdx(ctx, ev0, LogRoot + "·step1"), i2 = LogIdx(ctx, ev0, LogRoot + "：v22 EC19 整卡结算完成 2 步");
          string LRem = LogAt(ctx, iRem), L0 = LogAt(ctx, i0), L2 = LogAt(ctx, i2);
          R.Ok(iRem >= 0 && i0 > iRem && i1 > i0 && i2 > i1 && CountLog(ctx, ev0, "原子引擎[") == 4 && CountLog(ctx, ev0, LogRoot + "·step0") == 2 && LRem.IndexOf(LogRoot + "·step0", StringComparison.Ordinal) >= 0 && LRem.IndexOf("addTrait(3) 整条不生效", StringComparison.Ordinal) >= 0 && L0.IndexOf("TbApplyTrait 返回假", StringComparison.Ordinal) >= 0 && L0.IndexOf("嗜血层数 0→0", StringComparison.Ordinal) >= 0 && L0.IndexOf("traitApplied=0", StringComparison.Ordinal) >= 0 && L2.IndexOf("fired=0 traitHits=0 healHits=0 healDeclared=1 healActual=0", StringComparison.Ordinal) >= 0 && L2.IndexOf("declined=1", StringComparison.Ordinal) >= 0,
              "edge.remnantDirect.logs.tbPrimitiveRefusal(byStep0)ThenStep0FalseThenStep1Actual0ThenSummaryDeclined1", Tail(ctx, ev0, 8));
        }
        ResetMine();
        // 已死（Health=0, !IsAlive；直调防御边界）：两原语都拒；claimed true fired0 Runs1 Steps2 Declined1；状态不变零 RNG
        { var ctx = Ctx(pool, SeedBase + 46); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "edge.dead.setup", "missing"); return; }
          u.Health = 0; string before = Stats(u); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; int fired = -1;
          bool claimed = DirectKeyword(ctx, u, Ecs, null, out fired);
          R.Ok(!u.IsAlive && claimed && fired == 0 && Stats(u) == before && u.Health == 0 && !u.Has(KeywordTable.BloodThirst) && u.TraitEffects.Count == 0 && RuleCore.ActionQuota(u) == 1, "edge.deadDirect.claimedFired0.bothPrimitivesRefuse_deadStateUnchanged", "claimed=" + claimed + " fired=" + fired + " [" + Stats(u) + "]");
          R.Ok(Delta(k0, Now(), 1, 2, 0, 1, 0, 1) && OldZero(NowOld()) && ctx.RandomNumbersIndex == ri0 && HealEventCount(ctx, al0) == 0, "edge.deadDirect.counters.runs1_steps2_trait0_healCalls1_actual0_declined1.zeroRngNoHeal", KitDelta(k0, Now()));
          int i0 = LogIdx(ctx, ev0, LogRoot + "·step0"), i1 = LogIdx(ctx, ev0, LogRoot + "·step1"), i2 = LogIdx(ctx, ev0, LogRoot + "：v22 EC19 整卡结算完成 2 步");
          string L1 = LogAt(ctx, i1), L2 = LogAt(ctx, i2);
          R.Ok(i0 >= 0 && i1 > i0 && i2 > i1 && CountLog(ctx, ev0, "原子引擎[") == 3 && LogAt(ctx, i0).IndexOf("TbApplyTrait 返回假", StringComparison.Ordinal) >= 0 && L1.IndexOf("RuleCore.HealUnit 声明 1 实际回血 0（Health 0/4→0/4）", StringComparison.Ordinal) >= 0 && L2.IndexOf("fired=0 traitHits=0 healHits=0", StringComparison.Ordinal) >= 0 && L2.IndexOf("declined=1", StringComparison.Ordinal) >= 0,
              "edge.deadDirect.logs.step0False_step1Actual0_summaryDeclined1", Tail(ctx, ev0, 8));
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG：不触发（未越线/阈值上/致死/仅授予词）＋错入口/错词
    // ==================================================================================================
    static void NegEmissionGuards(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ① 满血 4 挨 1 → 3：尚未降到阈值 2 以下 ⇒ 不触发
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 50); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "neg.notCross.setup", "missing"); return; }
          string b = Stats(u); OldKit old0 = NowOld(); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 1, "B519_NOT_CROSS"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 1 && u.IsAlive && u.Health == 3 && u.Attack == 1 && u.RangedAttack == 4 && u.Armor == 0 && u.MaxHealth == 4 && !u.Has(KeywordTable.BloodThirst) && u.TraitEffects.Count == 0 && u.TempBuffs.Count == 0 && RuleCore.ActionQuota(u) == 1 && KwSig(u) == "ecstasy=2,",
              "neg.notCross.full4take1to3NoTrigger.statsTraitQuotaKeywordsUnchanged", "dealt=" + dealt + " [" + Stats(u) + "]");
          R.Ok(SameKit(k0, Now()) && OldZero(NowOld()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0, "neg.notCross.zeroCountersZeroOldCountersZeroRngNoAtomLogNoHeal", KitDelta(k0, Now()) + " | old " + OldSig(NowOld()));
        }
        // ② 已在阈值上 Health=2==X 再掉 1：hpBefore 不 > X，不是新跨越 ⇒ 不触发
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 51); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "neg.atThreshold.setup", "missing"); return; }
          u.Health = 2; OldKit old0 = NowOld(); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 1, "B519_AT_THRESHOLD"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 1 && u.IsAlive && u.Health == 1 && !u.Has(KeywordTable.BloodThirst) && u.TraitEffects.Count == 0 && RuleCore.ActionQuota(u) == 1 && SameKit(k0, Now()) && OldZero(NowOld()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
              "neg.atThreshold.health2to1.hpBeforeNotGreater.noTriggerZeroAll", "dealt=" + dealt + " [" + Stats(u) + "] " + KitDelta(k0, Now()));
        }
        // ③ 致死：4 血挨 8（甲0）→ Health -4 待死 EnoughPendingDamageToDie ⇒ CheckEcstasyCrossing 不发；无血嗜/无自疗/无计数
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 52); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "neg.lethal.setup", "missing"); return; }
          OldKit old0 = NowOld(); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 8, "B519_LETHAL"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 8 && u.Health <= 0 && !u.IsAlive && !u.IsRemnant && !u.Has(KeywordTable.BloodThirst) && u.KwValue(BT) == 0 && u.TraitEffects.Count == 0 && u.TempBuffs.Count == 0 && RuleCore.ActionQuota(u) == 1 && KwSig(u) == "ecstasy=2,",
              "neg.lethal.pendingDie.noEcstasyTrigger.noTraitNoHealStatsDead", "dealt=" + dealt + " [" + Stats(u) + "]");
          R.Ok(SameKit(k0, Now()) && OldZero(NowOld()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0, "neg.lethal.zeroCountersZeroOldCountersZeroRngNoAtomLogNoHeal", KitDelta(k0, Now()) + " | " + Tail(ctx, ev0, 6));
        }
        // ④ 仅运行时授予 ecstasy（印刷 CardDef 不含）：u.Has 为真且越线，但 u.Card.Has 假 ⇒ CheckEcstasyCrossing 不发
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 53); var plain = Prey("B519_GRANTED_ECSTASY", 5); var u = Place(ctx, 0, BoardSlots.Right, 0, plain);
          if (u == null) { R.Ok(false, "neg.grantedWord.setup", "missing"); return; }
          u.AddKeyword(KeywordTable.Ecstasy, 2);
          R.Ok(u.Has(KeywordTable.Ecstasy) && !u.Card.Has(KeywordTable.Ecstasy), "neg.grantedWord.premiseHasCurrentButNotPrinted", "hasCurrent=" + u.Has(KeywordTable.Ecstasy));
          OldKit old0 = NowOld(); Kit k0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 3, "B519_GRANTED_HURT"); RuleCore.PumpActionQueues(ctx);
          R.Ok(dealt == 3 && u.IsAlive && u.Health == 2 && u.Attack == 1 && u.RangedAttack == 0 && !u.Has(KeywordTable.BloodThirst) && u.TraitEffects.Count == 0 && RuleCore.ActionQuota(u) == 1 && SameKit(k0, Now()) && OldZero(NowOld()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
              "neg.grantedWord.crosses2ButOnlyGranted.noTriggerZeroAll", "dealt=" + dealt + " [" + Stats(u) + "] " + KitDelta(k0, Now()));
        }
        ResetMine();
    }

    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 60); var card = Get(pool, Id); var ally = Place(ctx, 0, BoardSlots.Right, 1, Prey("B519_NEG_ALLY", 5)); var u = Place(ctx, 0, BoardSlots.Right, 0, card); var dummy = Place(ctx, 0, BoardSlots.Right, 2, Get(pool, "SW5"));
        if (card == null || u == null || ally == null || dummy == null) { R.Ok(false, "neg.entrances.setup", "missing"); return; }
        string b = Stats(u) + " || " + Stats(ally) + " || " + Stats(dummy); OldKit old0 = NowOld(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count;
        string[] wrong = { "cruelty", "rally", "regiment", "penitence", "ambush", "strike", "codex", "artifice", "stimulation", "mob", "slay", " ", "ecstasy ", " ecstasy", "ecstasy2", "ECSTASY!", "" };
        bool any = false; int fired;
        for (int i = 0; i < wrong.Length; i++) { fired = -1; if (DirectKeyword(ctx, u, wrong[i], ally, out fired)) any = true; R.Ok(!any && fired == 0, "neg.EC19.wrongKeyword." + (wrong[i].Trim() == "" ? "blank" : wrong[i].Trim()) + ".notClaimedNoFired", "kw=[" + wrong[i] + "] fired=" + fired); }
        fired = -1; if (DirectKeyword(ctx, u, null, ally, out fired)) any = true; R.Ok(!any && fired == 0, "neg.EC19.nullKeyword.notClaimed", "fired=" + fired);
        fired = -1; bool nullCarrier = DirectKeyword(ctx, null, Ecs, ally, out fired); R.Ok(!nullCarrier && fired == 0, "neg.keywordNullCarrier.rejected", "claimed=" + nullCarrier + " fired=" + fired);
        fired = -1; bool nullCtx = DirectKeyword(null, u, Ecs, ally, out fired); R.Ok(!nullCtx && fired == 0, "neg.keywordNullCtx.rejected", "claimed=" + nullCtx + " fired=" + fired);
        fired = -1; bool dummyClaimed = DirectKeyword(ctx, dummy, Ecs, ally, out fired); R.Ok(!dummyClaimed && fired == 0, "neg.dummyCarrierSW5.ecstasy.notClaimedByV22", "fired=" + fired);
        fired = -1; bool tOnUnit = DirectTactic(ctx, 0, card, ally, out fired); R.Ok(!tOnUnit && fired == 0, "neg.tacticEntryRejectsUnitEC19", "claimed=" + tOnUnit + " fired=" + fired);
        R.Ok(!any && OursZero() && OldZero(NowOld()) && SameOld(old0, NowOld()) && Stats(u) + " || " + Stats(ally) + " || " + Stats(dummy) == b && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0,
            "neg.wrongEntrances.all.zeroStateZeroOursCountersZeroOldCountersZeroRngZeroLogsZeroHeal", "anyWrong=" + any + " " + Counters() + " | " + OldSig(NowOld()));
        // sanity：错入口全拒后，大写 "ECSTASY" 仍规范化认领；受伤 3/4 自疗 1 → 4/4；先加血嗜1
        u.Health = 3; Kit k0 = Now(); int ev1 = ctx.Events.Count; fired = -1; bool ok = DirectKeyword(ctx, u, "ECSTASY", null, out fired);
        R.Ok(ok && fired == 2 && u.IsAlive && u.Health == 4 && u.KwValue(BT) == 1 && u.TraitEffects.Count == 1 && RuleCore.ActionQuota(u) == 2 && Delta(k0, Now(), 1, 2, 1, 1, 1, 0) && ctx.RandomNumbersIndex == ri0 && OldZero(NowOld()),
            "neg.sanity.afterNegativesUppercaseEcstasyStillClaims.buffsBloodthirstHeal1Actual1ToFull4", "claimed=" + ok + " fired=" + fired + " [" + Stats(u) + "] " + KitDelta(k0, Now()));
        R.Ok(CountLog(ctx, ev1, "原子引擎[") == 3 && LogIdx(ctx, ev1, LogRoot + "·step0") >= 0 && LogIdx(ctx, ev1, LogRoot + "·step1") >= 0, "neg.sanity.uppercaseRequestLogsCanonicalKeywordEcstasy3", Tail(ctx, ev1, 6));
        ResetMine();
    }

    // ==================================================================================================
    //  运行期投影反射突变（真 CardDef/CardDatabase；还原→恢复认领）—— 仿 B511 写法
    // ==================================================================================================
    delegate Action RuntimeMut(CardDef c);
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo DamagesField = typeof(CardDef).GetField("_abilityDamage", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo KeywordsField = typeof(CardDef).GetField("_keywords", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo EcstasyXField = typeof(CardDef).GetField("_ecstasyX", BindingFlags.NonPublic | BindingFlags.Instance);

    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_Index(int i, string field, int v) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); if (fi == null) throw new InvalidOperationException("trigger index field missing " + field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_SwapIndex() { return c => { var arr = c.TriggerAbilityIndices; var a = arr[0]; var b = arr[1]; arr[0] = b; arr[1] = a; return () => { arr[0] = a; arr[1] = b; }; }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); if (fi == null) throw new InvalidOperationException("criteria field missing " + field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); if (fi == null) throw new InvalidOperationException("damage field missing " + field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_DmgReplace(CardDef.AbilityDamageSpec[] rows) { return c => { if (DamagesField == null) throw new InvalidOperationException("_abilityDamage not found"); var old = (CardDef.AbilityDamageSpec[])DamagesField.GetValue(c); DamagesField.SetValue(c, rows); return () => DamagesField.SetValue(c, old); }; }
    static RuntimeMut RM_HealReplace(CardDef.AbilityHealSpec[] rows) { return c => { if (HealsField == null) throw new InvalidOperationException("_abilityHeals not found"); var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); HealsField.SetValue(c, rows); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { if (ManasField == null) throw new InvalidOperationException("_abilityManaBuffs not found"); var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondInject(int ab, int lg) { return c => { if (ConditionsField == null) throw new InvalidOperationException("_conditions not found"); var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (list.Count > 0) throw new InvalidOperationException("conditions fixture expected empty"); list.Add(new CardDef.ConditionSpec { Ability = ab, Logic = lg, Role = "target", Condition = 276, Name = "isBattlesuitOrVehicle", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 }); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static CardDatabase.AbilityBuffSpec NewAddTrait(int ab, int lg) { return new CardDatabase.AbilityBuffSpec { Ab = ab, Lg = lg, BuffType = 3, Trait = 220, TraitValue = 0 }; }
    static CardDatabase.AbilityBuffSpec[] ValidBuffs() { return new[] { NewAddTrait(0, 0), NewAddTrait(0, 1) }; }
    static RuntimeMut RM_BuffRow(int idx, string field, int v) { return c => { var rows = ValidBuffs(); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); fi.SetValue(rows[idx], v); return RM_BuffMapReplace(rows)(c); }; }
    static RuntimeMut RM_BuffHand(int idx) { return c => { var rows = ValidBuffs(); rows[idx].IsHandBuff = true; return RM_BuffMapReplace(rows)(c); }; }
    static RuntimeMut RM_BuffEnchantStr(int idx) { return c => { var rows = ValidBuffs(); rows[idx].EnchantmentId = "X"; return RM_BuffMapReplace(rows)(c); }; }
    static RuntimeMut RM_BuffAb(int idx, int v) { return c => { var rows = ValidBuffs(); rows[idx].Ab = v; return RM_BuffMapReplace(rows)(c); }; }
    static RuntimeMut RM_BuffLg(int idx, int v) { return c => { var rows = ValidBuffs(); rows[idx].Lg = v; return RM_BuffMapReplace(rows)(c); }; }
    static RuntimeMut RM_SummonIds(int idx, string[] ids) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var old = arr[idx].UnitsToSummon; arr[idx].UnitsToSummon = ids; return () => arr[idx].UnitsToSummon = old; }; }
    static RuntimeMut RM_SummonFlag(int idx, string field, int v) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); if (fi == null) throw new InvalidOperationException("summon field missing " + field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], v); return () => fi.SetValue(arr[idx], old); }; }
    static RuntimeMut RM_RemoveKeyword(string kw) { return c => { if (KeywordsField == null) throw new InvalidOperationException("_keywords not found"); var d = (Dictionary<string, int>)KeywordsField.GetValue(c); int old; bool had = d.TryGetValue(kw, out old); if (!had) throw new InvalidOperationException("keyword not printed " + kw); d.Remove(kw); return () => d[kw] = old; }; }
    static RuntimeMut RM_AddKeyword(string kw, int v) { return c => { if (KeywordsField == null) throw new InvalidOperationException("_keywords not found"); var d = (Dictionary<string, int>)KeywordsField.GetValue(c); int old; bool had = d.TryGetValue(kw, out old); d[kw] = v; return () => { if (had) d[kw] = old; else d.Remove(kw); }; }; }
    static RuntimeMut RM_EcstasyX(int v) { return c => { if (EcstasyXField == null) throw new InvalidOperationException("_ecstasyX not found"); int cur = c.EcstasyX; int old = (int)EcstasyXField.GetValue(c); if (old <= 0) old = cur; EcstasyXField.SetValue(c, v); return () => EcstasyXField.SetValue(c, old); }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, RuntimeMut mutate)
    {
        ResetMine(); var ctx = Ctx(pool, seed); var card = Get(pool, Id); var carrier = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || carrier == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing"); return; }
        string before = Stats(carrier); OldKit old0 = NowOld(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count, hd0 = ctx.Tally.HealDoneOf(0);
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = DirectKeyword(ctx, carrier, Ecs, null, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = Stats(carrier);
        R.Ok(err == null && !claimed && fired == 0 && OursRunZero() && Drift == 1 && OldZero(NowOld()) && SameOld(old0, NowOld()) && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 0 && ctx.Tally.HealDoneOf(0) == hd0,
            "neg.runtimeDrift." + name, "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " " + Counters() + " stateSame=" + (after == before) + " old=" + OldSig(NowOld()) + (err != null ? " tail=" + Tail(ctx, ev0, 4) : ""));
        bool restored = err == null && RuleCore.StructuredAtomOwnsEc19ForTest(card);
        R.Ok(restored && Drift == 1 && OursRunZero() && OldZero(NowOld()) && after == before, "neg.runtimeDrift." + name + ".restoredClaimsAgain.onlyDrift1NoRunCounters", "kw=" + Ecs + " " + Counters() + " restored=" + restored);
        ResetMine();
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine(); int s = 0; int sb = SeedBase + 100;
        // ① 卡级运行期事实：Targeted / 印刷关键词集 / 印刷 EcstasyX
        RuntimeDriftCase(R, pool, sb + (s++), "targeted0to1", RM_Targeted(1));
        RuntimeDriftCase(R, pool, sb + (s++), "printed.keywords.removeEcstasy", RM_RemoveKeyword(Ecs));
        RuntimeDriftCase(R, pool, sb + (s++), "printed.keywords.addBloodThirst", RM_AddKeyword(BT, 1));
        RuntimeDriftCase(R, pool, sb + (s++), "printed.keywords.addStimulation", RM_AddKeyword("stimulation", 1));
        RuntimeDriftCase(R, pool, sb + (s++), "printed.ecstasyX.2to3", RM_EcstasyX(3));
        RuntimeDriftCase(R, pool, sb + (s++), "printed.ecstasyX.2to1", RM_EcstasyX(1));
        // ② TriggerAbilityIndices 两行每个 int 字段逐个突变 + 行序交换
        string[] f = { "Ab", "Lg", "Trigger", "TriggerValue", "Ca", "Pa" };
        int[] v0 = { 1, 1, 716, 1, 41, 1 }; int[] v1 = { 1, 0, 716, 1, 21, 1 };
        for (int k = 0; k < f.Length; k++) RuntimeDriftCase(R, pool, sb + (s++), "indices.row0." + f[k] + "Mut", RM_Index(0, f[k], v0[k]));
        for (int k = 0; k < f.Length; k++) RuntimeDriftCase(R, pool, sb + (s++), "indices.row1." + f[k] + "Mut", RM_Index(1, f[k], v1[k]));
        RuntimeDriftCase(R, pool, sb + (s++), "indices.rowsSwappedOrder", RM_SwapIndex());
        // ③ 36 格：两行都查
        string[] cf = { "TargetsAffected", "FriendlyUnits", "EnemyUnits", "IncludeHero", "IncludeMinions", "IncludeSpells", "IncludeWhispers", "IncludeWeapons", "IncludeRemnants", "IncludeHeroParts", "IncludeSelf", "ExcludeNotSelf", "ExcludeSimilarCards", "ExcludeTargetted", "ExcludeFriendlyHero", "ExcludeEnemyHero", "ChosenArmy", "ArmyFilter", "KeywordFilter", "ExcludeRace", "TraitsFilter", "ExcludeTrait", "MaxTargets", "TargetSelectMethod", "AttackFilter", "CurrentHealthFilter", "ManaCostFilter", "RarityFilter", "SpellType", "SelectFromChooseResolution", "PlayerTurn" };
        int[] cv = { 10, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 10, 1, 5, 1, 80, 1, 1, 1, 1, 1, 1, 1, 90, 1, 1 };
        for (int k = 0; k < cf.Length; k++) RuntimeDriftCase(R, pool, sb + (s++), "crit.ab0lg0." + cf[k] + "Mut", RM_Crit(0, 0, cf[k], cv[k]));
        for (int k = 0; k < cf.Length; k++) RuntimeDriftCase(R, pool, sb + (s++), "crit.ab0lg1." + cf[k] + "Mut", RM_Crit(0, 1, cf[k], cv[k]));
        // ④ abilityBuffs：恰两行 {ab0 lg0} / {ab0 lg1} bt3 trait220 tv0
        RuntimeDriftCase(R, pool, sb + (s++), "buff.mapMissing", RM_BuffMapRemove());
        RuntimeDriftCase(R, pool, sb + (s++), "buff.mapEmptyRows", RM_BuffMapReplace(new CardDatabase.AbilityBuffSpec[0]));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.onlyRowLg0", RM_BuffMapReplace(new[] { NewAddTrait(0, 0) }));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.onlyRowLg1", RM_BuffMapReplace(new[] { NewAddTrait(0, 1) }));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.threeRowsExtraDuplicateLg0", RM_BuffMapReplace(new[] { NewAddTrait(0, 0), NewAddTrait(0, 1), NewAddTrait(0, 0) }));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.threeRowsExtraAb1", RM_BuffMapReplace(new[] { NewAddTrait(0, 0), NewAddTrait(0, 1), NewAddTrait(1, 0) }));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row0.Ab0to1", RM_BuffAb(0, 1));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row1.Ab0to1", RM_BuffAb(1, 1));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row0.Lg0to1", RM_BuffLg(0, 1));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row1.Lg1to2", RM_BuffLg(1, 2));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row0.isHandBuff", RM_BuffHand(0));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row1.isHandBuff", RM_BuffHand(1));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row0.enchantmentIdX", RM_BuffEnchantStr(0));
        RuntimeDriftCase(R, pool, sb + (s++), "buff.row1.enchantmentIdX", RM_BuffEnchantStr(1));
        string[] bf = { "BuffType", "Trait", "TraitValue", "NewRace", "MeleeAttackChange", "MeleeAttackValueOptions", "RangeAttackChange", "RangeAttackValueOptions", "ArmourChange", "ArmourValueOptions", "HealthChange", "HealthValueOptions", "CostChange", "CostValueOptions", "RandomValueChange", "PermanentBuff", "DoNotStack", "MarkOfChaosType", "DaemonHostType", "MutationType", "Extrinsic", "ExtrinsicVariable", "UntilEndOfTurn", "UntilPlayerTurnStart", "UntilEnemyTurnStart", "UntilFollowingPlayerTurnStart", "UntilNextAttack", "EnchantmentPathId" };
        int[] bv = { 1, 221, 1, 5, 1, 90, 1, 90, 1, 90, 1, 90, 1, 90, 1, 1, 1, 30, 1, 1, 1, 1, 1, 1, 1, 1, 1, 123 };
        for (int k = 0; k < bf.Length; k++) RuntimeDriftCase(R, pool, sb + (s++), "buff.row0." + bf[k] + "Mut", RM_BuffRow(0, bf[k], bv[k]));
        // 休眠行（lg1）代表性逐项：整卡任一格漂移都拒认（即便 step0 活动行未动）
        string[] bf1 = { "BuffType", "Trait", "TraitValue", "NewRace", "RangeAttackChange", "HealthChange", "PermanentBuff", "DoNotStack", "Extrinsic", "UntilEndOfTurn", "UntilPlayerTurnStart", "UntilNextAttack", "MarkOfChaosType", "EnchantmentPathId" };
        int[] bv1 = { 1, 221, 1, 5, 1, 1, 1, 1, 1, 1, 1, 1, 30, 123 };
        for (int k = 0; k < bf1.Length; k++) RuntimeDriftCase(R, pool, sb + (s++), "buff.dormantRow1." + bf1[k] + "Mut", RM_BuffRow(1, bf1[k], bv1[k]));
        // ⑤ abilityHeal：全卡唯一行 {Ab0,Lg1,Min1,Max1,VO0}
        RuntimeDriftCase(R, pool, sb + (s++), "heal.missing", RM_HealReplace(new CardDef.AbilityHealSpec[0]));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.min1to0", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 0, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.min1to2", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 2, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.max1to2", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 2, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.valueOptions0to90", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 90 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.wrongRow.ab0lg0Only", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.wrongAb.ab1lg1Only", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 1, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.extraAtAb0lg0ValidPlusTruthRow", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.duplicateTruthRowTwice", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "heal.extraOutsideTruth.ab1lg0", RM_HealReplace(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 1, Min = 1, Max = 1, ValueOptions = 0 }, new CardDef.AbilityHealSpec { Ab = 1, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }));
        // ⑥ abilityDamage：truth 两行全零，运行期两行逐项 + 缺行 + 行外
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row0.Min0to1", RM_Dmg(0, 0, "Min", 1));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row0.Max0to1", RM_Dmg(0, 0, "Max", 1));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row0.Type0to3", RM_Dmg(0, 0, "Type", 3));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row0.ValueOptions0to90", RM_Dmg(0, 0, "ValueOptions", 90));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row1.Min0to1", RM_Dmg(0, 1, "Min", 1));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row1.Max0to1", RM_Dmg(0, 1, "Max", 1));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row1.Type0to3", RM_Dmg(0, 1, "Type", 3));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row1.ValueOptions0to90", RM_Dmg(0, 1, "ValueOptions", 90));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.row0Missing", RM_DmgReplace(new[] { new CardDef.AbilityDamageSpec { Ab = 0, Lg = 1, Min = 0, Max = 0, Type = 0, ValueOptions = 0 } }));
        RuntimeDriftCase(R, pool, sb + (s++), "dmg.extraOutsideTruth.ab1lg0", RM_DmgReplace(new[] { new CardDef.AbilityDamageSpec { Ab = 0, Lg = 0, Min = 0, Max = 0, Type = 0, ValueOptions = 0 }, new CardDef.AbilityDamageSpec { Ab = 0, Lg = 1, Min = 0, Max = 0, Type = 0, ValueOptions = 0 }, new CardDef.AbilityDamageSpec { Ab = 1, Lg = 0, Min = 0, Max = 0, Type = 0, ValueOptions = 0 } }));
        // ⑦ abilityMana 必空
        RuntimeDriftCase(R, pool, sb + (s++), "mana.injectAtAb0lg0", RM_ManaInject(0, 0));
        RuntimeDriftCase(R, pool, sb + (s++), "mana.injectAtAb0lg1", RM_ManaInject(0, 1));
        RuntimeDriftCase(R, pool, sb + (s++), "mana.injectAtAb1lg0", RM_ManaInject(1, 0));
        // ⑧ unitConditions 必空
        RuntimeDriftCase(R, pool, sb + (s++), "conditions.injectAtAb0lg0", RM_CondInject(0, 0));
        RuntimeDriftCase(R, pool, sb + (s++), "conditions.injectAtAb0lg1", RM_CondInject(0, 1));
        // ⑨ abilitySummon 两行中性占位
        RuntimeDriftCase(R, pool, sb + (s++), "summon.row0.idsNonEmpty", RM_SummonIds(0, new[] { "X" }));
        RuntimeDriftCase(R, pool, sb + (s++), "summon.row0.createAtPos0to1", RM_SummonFlag(0, "CreateAtPos", 1));
        RuntimeDriftCase(R, pool, sb + (s++), "summon.row1.idsNonEmpty", RM_SummonIds(1, new[] { "Y" }));
        RuntimeDriftCase(R, pool, sb + (s++), "summon.row1.isForEnemy0to1", RM_SummonFlag(1, "IsForEnemy", 1));
        ResetMine();
    }

    /// <summary>自然发射链的运行期漂移：真 Hurt→CheckEcstasyCrossing→FireTriggerOnBoard。Atom 整卡拒认只记 Drift1、零本 lane 计数/日志；旧正文 generic 仍接管（既有设计，非缺陷）。</summary>
    static void NegRuntimeDriftNaturalHurt(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 300); var card = Get(pool, Id); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
        if (card == null || u == null) { R.Ok(false, "neg.naturalDrift.setup", "missing"); return; }
        OldKit old0 = NowOld(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count, al0 = ctx.ActionLog.Count; string before = Stats(u);
        Action undo = RM_BuffRow(1, "Trait", 221)(card);   // 只动 step1 休眠残行 trait220→221：整卡运行期投影漂移
        int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 2, "B519_NATURAL_DRIFT"); RuleCore.PumpActionQueues(ctx);
        R.Ok(dealt == 2 && u.IsAlive && u.Health == 3 && u.Health == u.MaxHealth - 1 && u.Attack == 1 && u.RangedAttack == 4 && u.Armor == 0 && u.MaxHealth == 4 && u.Has(KeywordTable.BloodThirst) && u.KwValue(BT) == 1 && u.KwValue(Ecs) == 2 && RuleCore.ActionQuota(u) == 2,
            "neg.naturalDrift.fullRealHurt.atomRejected_v22CountersZero_drift1_legacyTextStillAppliesBloodThirstAndHeal1", "dealt=" + dealt + " before=[" + before + "] after=[" + Stats(u) + "] " + Counters() + " | old " + OldSig(NowOld()));
        R.Ok(Runs == 0 && Steps == 0 && TraitApplied == 0 && HealCalls == 0 && HealActual == 0 && Declined == 0 && Drift == 1 && OldZero(NowOld()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0 && HealEventCount(ctx, al0) == 1 && HealEventAmount(ctx, al0) == 1 && CountLog(ctx, ev0, "卡表 `healCriteria`") == 1,
            "neg.naturalDrift.atomZeroRunsZeroOldCountersZeroRngNoAtomLog_drift1.legacyGenericHealEventOnce", KitDelta(new Kit(), Now()) + " | old " + OldSig(NowOld()) + " | " + Tail(ctx, ev0, 10));
        undo();
        bool restored = RuleCore.StructuredAtomOwnsEc19ForTest(card);
        R.Ok(restored && Drift == 1 && Runs == 0 && TraitApplied == 0 && u.Health == 3 && u.KwValue(BT) == 1, "neg.naturalDrift.restoredClaimsAgain_noExtraDriftNoRunCounters", "restored=" + restored + " " + Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  truth 漂移：整 ability 树自动矩阵 + 卡级/关键手工叶。口径=v16/v19：truth 不符静默 false、零 Drift、零计数、零状态；还原再认领
    // ==================================================================================================
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, TruthMut mutate)
    {
        ResetMine(); var card = Get(pool, Id); var tc = CardAbilitiesTruth.Find(Id);
        bool before = RuleCore.StructuredAtomOwnsEc19ForTest(card); Action undo = null; bool claimed = false; bool snapEmpty = false; string err = null;
        try { undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo"); claimed = RuleCore.StructuredAtomOwnsEc19ForTest(card); snapEmpty = EmptyT(RuleCore.StructuredAtomEc19SnapshotForTest(card)); }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        bool restored = RuleCore.StructuredAtomOwnsEc19ForTest(card); var snap = RuleCore.StructuredAtomEc19SnapshotForTest(card);
        R.Ok(err == null && before && !claimed && snapEmpty && restored && snap != null && snap.Length == 1 && OursZero() && OldZero(NowOld()), "neg.truthDrift." + name + ".silentRejectZeroCountersZeroDrift.restoredClaimsAgain", "err=" + (err ?? "-") + " before=" + before + " claimed=" + claimed + " restored=" + restored + " " + Counters() + " | old " + OldSig(NowOld()));
        ResetMine();
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var card = Get(pool, Id);
        var bad = OwnerDriftMatrix.Run(Id, delegate { return RuleCore.StructuredAtomOwnsEc19ForTest(card); }, delegate(string path) { ResetMine(); });
        R.Ok(bad.Count == 0 && OursZero() && OldZero(NowOld()), "neg.truthMatrix.allAbilityTreeLeavesRejectedSilentlyZeroDriftZeroCounters", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " " + Counters());
        ResetMine();
        // 卡级事实（CardDto 实载列；OwnerDriftMatrix 只走 abilities）
        TruthDriftCase(R, pool, "card.targeted0to1", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = 1; return delegate { tc.targeted = old; }; });
        TruthDriftCase(R, pool, "card.cardType0to10", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = 10; return delegate { tc.cardType = old; }; });
        TruthDriftCase(R, pool, "card.keyword5to0", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.keyword; tc.keyword = 0; return delegate { tc.keyword = old; }; });
        TruthDriftCase(R, pool, "card.maxTargets0to1", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.maxTargets; tc.maxTargets = 1; return delegate { tc.maxTargets = old; }; });
        TruthDriftCase(R, pool, "card.hasActiveAbility0to1", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = 1; return delegate { tc.hasActiveAbility = old; }; });
        TruthDriftCase(R, pool, "card.hasAlternativeAbility0to1", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = 1; return delegate { tc.hasAlternativeAbility = old; }; });
        TruthDriftCase(R, pool, "card.nameDrift", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.name; tc.name = (old ?? "") + "X"; return delegate { tc.name = old; }; });
        TruthDriftCase(R, pool, "card.traits._trait1250to1249", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardTraits[0]._trait; tc.cardTraits[0]._trait = 1249; return delegate { tc.cardTraits[0]._trait = old; }; });
        TruthDriftCase(R, pool, "card.traits._traitValue2to3", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardTraits[0]._traitValue; tc.cardTraits[0]._traitValue = 3; return delegate { tc.cardTraits[0]._traitValue = old; }; });
        TruthDriftCase(R, pool, "card.traits.nameDrift", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardTraits[0].name; tc.cardTraits[0].name = "notEcstasy"; return delegate { tc.cardTraits[0].name = old; }; });
        TruthDriftCase(R, pool, "card.traits.removed", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardTraits; tc.cardTraits = new CardAbilitiesTruth.CardTraitDto[0]; return delegate { tc.cardTraits = old; }; });
        // 手工点名关键叶（矩阵已自动覆盖，这里把任务点名的几格单独钉住便于审计/报告）
        TruthDriftCase(R, pool, "lg0.buff.trait220to221", delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.trait; b.trait = 221; return delegate { b.trait = old; }; });
        TruthDriftCase(R, pool, "lg0.buff.traitValue0to1", delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.traitValue; b.traitValue = 1; return delegate { b.traitValue = old; }; });
        TruthDriftCase(R, pool, "lg0.buff.buffType3to1", delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.buffType; b.buffType = 1; return delegate { b.buffType = old; }; });
        TruthDriftCase(R, pool, "lg0.buff.untilEndOfTurn0to1", delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[0].buff; var old = b.untilEndOfTurn; b.untilEndOfTurn = 1; return delegate { b.untilEndOfTurn = old; }; });
        TruthDriftCase(R, pool, "lg1.heal.min1to2", delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var old = h.minValue; h.minValue = 2; return delegate { h.minValue = old; }; });
        TruthDriftCase(R, pool, "lg1.heal.max1to2", delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var old = h.maxValue; h.maxValue = 2; return delegate { h.maxValue = old; }; });
        TruthDriftCase(R, pool, "lg1.heal.valueOptions0to90", delegate(CardAbilitiesTruth.CardDto tc) { var h = tc.abilities[0].logic[1].heal; var old = h.valueOptions; h.valueOptions = 90; return delegate { h.valueOptions = old; }; });
        TruthDriftCase(R, pool, "lg1.dormantBuff.removed", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.abilities[0].logic[1].buff; tc.abilities[0].logic[1].buff = null; return delegate { tc.abilities[0].logic[1].buff = old; }; });
        TruthDriftCase(R, pool, "lg1.dormantBuff.trait220to221", delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.trait; b.trait = 221; return delegate { b.trait = old; }; });
        TruthDriftCase(R, pool, "ab0.trigger715to716", delegate(CardAbilitiesTruth.CardDto tc) { var ab = tc.abilities[0]; var old = ab.trigger; ab.trigger = 716; return delegate { ab.trigger = old; }; });
        TruthDriftCase(R, pool, "ab0.abilityContext40to0", delegate(CardAbilitiesTruth.CardDto tc) { var ab = tc.abilities[0]; var old = ab.abilityContext; ab.abilityContext = 0; return delegate { ab.abilityContext = old; }; });
        TruthDriftCase(R, pool, "ab0.logic.swapped", delegate(CardAbilitiesTruth.CardDto tc) { var l = tc.abilities[0].logic; var a = l[0]; var b = l[1]; l[0] = b; l[1] = a; return delegate { var c = l[0]; l[0] = l[1]; l[1] = c; }; });
        TruthDriftCase(R, pool, "ab0.logic.droppedSecond", delegate(CardAbilitiesTruth.CardDto tc) { var l = tc.abilities[0].logic; var old = l; tc.abilities[0].logic = new[] { old[0] }; return delegate { tc.abilities[0].logic = old; }; });
        ResetMine();
    }

    // ==================================================================================================
    //  旧 lane 不抢：EC18/EC21/EC24 真路径仍走旧 Atom lane，旧计数 delta 正确；本 lane 七计数全 0；绑定表仍 6
    // ==================================================================================================
    static void OldLanesStillRouteRealPaths(OwnerAssertReporter R, List<CardDef> pool)
    {
        // EC21（v16）：真 Hurt 越线 → 自疗2。old _atomKit exec+1 steps+1 + EcMulti calls+1 actual+2；本 lane 全 0。
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 400); var card = Get(pool, "EC21"); var u = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || u == null) { R.Ok(false, "old.EC21.setup", "missing"); return; }
          OldKit k0 = NowOld(); Kit v0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
          int dealt = RuleCore.HurtWithSourceForTest(ctx, u, 4, "B519_OLD_EC21"); RuleCore.PumpActionQueues(ctx);
          OldKit k1 = NowOld();
          R.Ok(dealt == 3 && u.IsAlive && u.Health == 4 && u.MaxHealth == 5 && u.Attack == 3 && u.RangedAttack == 5 && u.Armor == 1 && u.Has(KeywordTable.Stimulation) && !u.Has(KeywordTable.BloodThirst) && u.TraitEffects.Count == 0, "old.EC21.realHurtCross.v16Heal2_5to2to4.statsUnchangedNoBloodThirst", "dealt=" + dealt + " [" + Stats(u) + "]");
          R.Ok(k1.Exec - k0.Exec == 1 && k1.Steps - k0.Steps == 1 && k1.EmCalls - k0.EmCalls == 1 && k1.EmActual - k0.EmActual == 2 && k1.Applied - k0.Applied == 0 && k1.Stunned - k0.Stunned == 0 && k1.Buffed - k0.Buffed == 0 && k1.Declined - k0.Declined == 0 && k1.Drift - k0.Drift == 0 && k1.EcCalls - k0.EcCalls == 0 && k1.HfCalls - k0.HfCalls == 0,
              "old.EC21.v16Counters.exec1_steps1_ecMultiCalls1_actual2.others0", OldSig(k1));
          R.Ok(SameKit(v0, Now()) && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "原子引擎[Heal]·EC21·ecstasy·step0") >= 0 && CountLog(ctx, ev0, "原子引擎[Ec19]") == 0, "old.EC21.stillV16Lane.v22CountersZero_noEc19Log_zeroRng", "v22=" + KitDelta(v0, Now()) + " " + Counters());
        }
        // EC18（v14）：真手牌零费 ASH56 点选己方 EC18 → 永久近战/远程+1 + 自疗；旧计数 exec+1 steps+2 buffed+1 EcCalls+1 EcActual0（满血）；本 lane 全0
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 401); var card = Get(pool, "EC18"); var tactic = Get(pool, Tact); var target = Place(ctx, 0, BoardSlots.Right, 0, card);
          if (card == null || tactic == null || target == null) { R.Ok(false, "old.EC18.setup", "missing"); return; }
          OldKit k0 = NowOld(); Kit v0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
          int code = PlayTacticHand(ctx, tactic, target); OldKit k1 = NowOld();
          R.Ok(code == RuleCodes.OK && target.IsAlive && target.Attack == 3 && target.RangedAttack == 3 && target.Health == 3 && target.MaxHealth == 3 && target.Has(KeywordTable.Stimulation) && !target.Has(KeywordTable.BloodThirst), "old.EC18.realTacticASH56.v14AddStats+Heal_fullHealthActual0.stats", "code=" + code + " after=[" + Stats(target) + "]");
          R.Ok(k1.Exec - k0.Exec == 1 && k1.Steps - k0.Steps == 2 && k1.Buffed - k0.Buffed == 1 && k1.EcCalls - k0.EcCalls == 1 && k1.EcActual - k0.EcActual == 0 && k1.EmCalls - k0.EmCalls == 0 && k1.Drift - k0.Drift == 0 && k1.Applied - k0.Applied == 0 && k1.Stunned - k0.Stunned == 0 && k1.Declined - k0.Declined == 0,
              "old.EC18.v14Counters.exec1_steps2_buffed1_ecCalls1_actual0.others0", OldSig(k1));
          R.Ok(SameKit(v0, Now()) && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "原子引擎[AddStats]·EC18·stimulation·step0") >= 0 && LogIdx(ctx, ev0, "原子引擎[Heal]·EC18·stimulation·step1") >= 0 && CountLog(ctx, ev0, "原子引擎[Ec19]") == 0, "old.EC18.stillV14Lane.v22CountersZero_noEc19Log_zeroRng", "v22=" + KitDelta(v0, Now()) + " " + Counters());
        }
        // EC24（v14）：真部署→过整轮到己方回合→真 DeclareAttack 打敌方督军 → 永久近战+1 + flank 永久；旧计数 exec+1 steps+2 buffed+2；本 lane 全0
        ResetMine();
        { var ctx = Ctx(pool, SeedBase + 402); var p0 = ctx.Players[0]; var card = Get(pool, "EC24"); var h1 = p0 != null && ctx.Players.Length > 1 ? ctx.Players[1].Warlord : null;
          if (card == null || h1 == null) { R.Ok(false, "old.EC24.setup", "missing"); return; }
          int energy0 = p0.Energy; int placed; int code = DeployHand(ctx, card, out placed);
          var u = placed >= 0 && placed < BoardSpec.Size ? p0.Board[placed] : null;
          R.Ok(code == RuleCodes.OK && u != null && u.Card != null && u.Card.Id == "EC24" && placed != BoardSpec.WarlordSlot && p0.Energy == energy0 - 3 && u.Attack == 3 && u.RangedAttack == 0 && u.Health == 2 && u.MaxHealth == 2 && u.KwValue("flank") == 0, "old.EC24.naturalDeploy.cost3.base3_0_2_noFlankYet", "code=" + code + " placed=" + placed + " energy=" + energy0 + "->" + p0.Energy);
          FullRound(ctx);
          OldKit k0 = NowOld(); Kit v0 = Now(); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; int hp1 = h1.Health;
          int rc = RuleCore.DeclareAttack(ctx, 0, placed, 1, BoardSpec.WarlordSlot, ranged: false); RuleCore.PumpActionQueues(ctx); OldKit k1 = NowOld();
          R.Ok(u.IsAlive && ctx.Active == 0 && rc == RuleCodes.OK && h1.Health == hp1 - 3 && u.Attack == 4 && u.RangedAttack == 0 && u.Health == 2 && u.MaxHealth == 2 && u.KwValue("flank") == 1 && u.TempBuffs.Count == 0 && !u.Has(KeywordTable.BloodThirst) && u.TraitEffects.Count == 1 && u.TraitEffects[0].Trait == "flank" && u.TraitEffects[0].TraitValue == 1,
              "old.EC24.realAttackAfterFullRound.v14AddStatsAttack4+FlankPermanent", "rc=" + rc + " [" + Stats(u) + "] hero1=" + hp1 + "->" + h1.Health);
          R.Ok(k1.Exec - k0.Exec == 1 && k1.Steps - k0.Steps == 2 && k1.Buffed - k0.Buffed == 2 && k1.EmCalls - k0.EmCalls == 0 && k1.EcCalls - k0.EcCalls == 0 && k1.HfCalls - k0.HfCalls == 0 && k1.Declined - k0.Declined == 0 && k1.Drift - k0.Drift == 0 && k1.Applied - k0.Applied == 0 && k1.Stunned - k0.Stunned == 0,
              "old.EC24.v14Counters.exec1_steps2_buffed2.noHeal.others0", OldSig(k1));
          R.Ok(SameKit(v0, Now()) && ctx.RandomNumbersIndex == ri0 && LogIdx(ctx, ev0, "原子引擎[AddStats]·EC24·cruelty·step0") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·EC24·cruelty·step1") >= 0 && CountLog(ctx, ev0, "原子引擎[Ec19]") == 0, "old.EC24.stillV14Lane.v22CountersZero_noEc19Log_zeroRng", "v22=" + KitDelta(v0, Now()) + " " + Counters());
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
            R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null && DamagesField != null && KeywordsField != null && EcstasyXField != null, "host.reflection.mutators.ready", "buff=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null) + " dmg=" + (DamagesField != null) + " kw=" + (KeywordsField != null) + " X=" + (EcstasyXField != null));
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosEcstasyNaturalHurt(R, pool); PosRepeatedCrossingStackAndPermanent(R, pool); });
            R.Section("EDGE", delegate { EdgeFullHealthAndSelfTarget(R, pool); EdgeRemnantAndDeadDirect(R, pool); });
            R.Section("NEG", delegate { NegEmissionGuards(R, pool); NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegRuntimeDriftNaturalHurt(R, pool); NegTruthDrift(R, pool); });
            R.Section("OLD", delegate { OldLanesStillRouteRealPaths(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
