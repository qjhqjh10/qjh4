// B516_AtomCodex145_Assert.cs — 会话502 · 原子引擎 v20 独立 lane `codex145_unit_atoms`（trigger145 Codex 单位整卡首波 · 6 卡 9 行）
//   认领：UM3|normal|0|0 · UM26|normal|0|0 · UM26|normal|0|1 · UM29|normal|1|0 · UM29|normal|1|1 · UM68|normal|0|0 · UM68|normal|0|1 · UM87|normal|1|0 · UM96|normal|0|0
// 口径：真池 CardDatabase.Load + live truth；POS 全部走真手牌 RuleCore.PlayCard（真部署/付费 → 真 CheckCodex → FireTriggerAt("codex") → ExecuteStructuredPilotKeyword → Atom v20），
//   不直调内部执行体冒充全链。读数只读真 UnitState（Attack/RangedAttack/Armor/Health/MaxHealth/Keywords/TempBuffs/TraitEffects/手牌/牌库）+ 本 lane 独立计数。
//   v20 独立诊断：Runs/Steps/Hits/Declined/DriftRejects/HealCalls/HealActual/StatHits/TraitHits/DrawCalls + ResetStructuredAtomCodex145ForTest；
//   ⛔ 不读写旧 `_atomKit` 与 v14–v19/旧 Codex145/Heal/Trait/Summon/Control/Cost 计数（每段以 OldSnap 逐项断言 delta=0）。
//   Drift：整卡拒认同卡同因只记一次（重复调用不累加），runs/steps/hits/原语计数全 0、状态/RNG 不变；恢复后重新认领。自然出牌遇运行期漂移时旧正文 generic 路可能照常生效（既有设计，单独标注）。
// Tag `[B516ATOMCODEX]`。仅 Editor L1 实现级自测；ownerprobe 绿只是内环快测，Unity/Player 权威由主对话复跑，不是原版动态对拍、不是验收。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B516_AtomCodex145_Assert
{
    const string Tag = "B516ATOMCODEX";
    const int SeedBase = 516000;
    const string Lane = "codex145_unit_atoms";
    static readonly string[] Ids = { "UM3", "UM26", "UM29", "UM68", "UM87", "UM96" };

    static OwnerAssertReporter R;

    // ── 本 lane 计数 ───────────────────────────────────────────────────────────────────────────────
    sealed class CK { public int Runs, Steps, Hits, Declined, Drift, HealCalls, HealActual, StatHits, TraitHits, DrawCalls; }
    static CK NowCK()
    {
        return new CK
        {
            Runs = RuleCore.StructuredAtomCodex145RunsForTest, Steps = RuleCore.StructuredAtomCodex145StepsForTest, Hits = RuleCore.StructuredAtomCodex145HitsForTest,
            Declined = RuleCore.StructuredAtomCodex145DeclinedForTest, Drift = RuleCore.StructuredAtomCodex145DriftRejectsForTest,
            HealCalls = RuleCore.StructuredAtomCodex145HealCallsForTest, HealActual = RuleCore.StructuredAtomCodex145HealActualForTest,
            StatHits = RuleCore.StructuredAtomCodex145StatHitsForTest, TraitHits = RuleCore.StructuredAtomCodex145TraitHitsForTest, DrawCalls = RuleCore.StructuredAtomCodex145DrawCallsForTest,
        };
    }
    static string CKStr(CK k) { return "runs=" + k.Runs + " steps=" + k.Steps + " hits=" + k.Hits + " declined=" + k.Declined + " drift=" + k.Drift + " healCalls=" + k.HealCalls + " healActual=" + k.HealActual + " statHits=" + k.StatHits + " traitHits=" + k.TraitHits + " drawCalls=" + k.DrawCalls; }
    static bool CKeq(CK k, int runs, int steps, int hits, int declined, int drift, int hc, int ha, int sh, int th, int dc)
    {
        return k.Runs == runs && k.Steps == steps && k.Hits == hits && k.Declined == declined && k.Drift == drift && k.HealCalls == hc && k.HealActual == ha && k.StatHits == sh && k.TraitHits == th && k.DrawCalls == dc;
    }
    static bool CKZero(CK k) { return CKeq(k, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0); }

    // ── 旧 owner 计数快照（只读；每段应 delta=0，独立于本 lane）──────────────────────────────────────────
    sealed class OldK
    {
        public int Exec, Applied, Stunned, Buffed, Steps, Declined, Drift;
        public int HealCalls, HealActual, EcCalls, EcActual, EcMultiCalls, EcMultiActual, SummonRuns, Summoned, CodexExec, CodexTmpl, CtlRuns, CtlCalls, CtlApplied, CtlDeclined, CtlDrift, CostCasts, CostPinned;
    }
    static OldK NowOld()
    {
        return new OldK
        {
            Exec = RuleCore.StructuredAtomExecutionsForTest, Applied = RuleCore.StructuredAtomAppliedForTest, Stunned = RuleCore.StructuredAtomStunnedForTest, Buffed = RuleCore.StructuredAtomBuffedForTest,
            Steps = RuleCore.StructuredAtomStepsForTest, Declined = RuleCore.StructuredAtomDeclinedForTest, Drift = RuleCore.StructuredAtomDriftRejectsForTest,
            HealCalls = RuleCore.StructuredAtomHealFixedCallsForTest, HealActual = RuleCore.StructuredAtomHealFixedActualForTest,
            EcCalls = RuleCore.StructuredAtomEcHealCallsForTest, EcActual = RuleCore.StructuredAtomEcHealActualForTest,
            EcMultiCalls = RuleCore.StructuredAtomEcMultiHealCallsForTest, EcMultiActual = RuleCore.StructuredAtomEcMultiHealActualForTest,
            SummonRuns = RuleCore.StructuredAtomSummonFixedRunsForTest, Summoned = RuleCore.StructuredAtomSummonFixedSummonedForTest,
            CodexExec = RuleCore.StructuredCodex145ExecutionsForTest, CodexTmpl = RuleCore.StructuredCodex145TemplateTriggersForTest,
            CtlRuns = RuleCore.StructuredAtomControlStunRunsForTest, CtlCalls = RuleCore.StructuredAtomControlStunCallsForTest, CtlApplied = RuleCore.StructuredAtomControlStunAppliedForTest, CtlDeclined = RuleCore.StructuredAtomControlStunDeclinedForTest, CtlDrift = RuleCore.StructuredAtomControlStunDriftRejectsForTest,
            CostCasts = RuleCore.StructuredAtomCostReduceCastsForTest, CostPinned = RuleCore.StructuredAtomCostReducePinnedForTest,
        };
    }
    static bool SameOld(OldK a, OldK b)
    {
        return a.Exec == b.Exec && a.Applied == b.Applied && a.Stunned == b.Stunned && a.Buffed == b.Buffed && a.Steps == b.Steps && a.Declined == b.Declined && a.Drift == b.Drift
            && a.HealCalls == b.HealCalls && a.HealActual == b.HealActual && a.EcCalls == b.EcCalls && a.EcActual == b.EcActual && a.EcMultiCalls == b.EcMultiCalls && a.EcMultiActual == b.EcMultiActual
            && a.SummonRuns == b.SummonRuns && a.Summoned == b.Summoned && a.CodexExec == b.CodexExec && a.CodexTmpl == b.CodexTmpl
            && a.CtlRuns == b.CtlRuns && a.CtlCalls == b.CtlCalls && a.CtlApplied == b.CtlApplied && a.CtlDeclined == b.CtlDeclined && a.CtlDrift == b.CtlDrift
            && a.CostCasts == b.CostCasts && a.CostPinned == b.CostPinned;
    }
    static string OldStr(OldK o) { return "atom[exec=" + o.Exec + " applied=" + o.Applied + " stunned=" + o.Stunned + " buffed=" + o.Buffed + " steps=" + o.Steps + " declined=" + o.Declined + " drift=" + o.Drift + "] healFixed=" + o.HealCalls + "/" + o.HealActual + " ec=" + o.EcCalls + "/" + o.EcActual + " ecMulti=" + o.EcMultiCalls + "/" + o.EcMultiActual + " summonFixed=" + o.SummonRuns + "/" + o.Summoned + " codex145=" + o.CodexExec + "/" + o.CodexTmpl + " ctl=" + o.CtlRuns + "/" + o.CtlCalls + "/" + o.CtlApplied + "/" + o.CtlDeclined + "/" + o.CtlDrift + " cost=" + o.CostCasts + "/" + o.CostPinned; }

    static void ResetAll()
    {
        RuleCore.ResetStructuredAtomCodex145ForTest();
        RuleCore.ResetStructuredAtomForTest();
        RuleCore.ResetStructuredAtomHealFixedForTest();
        RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomEcMultiForTest();
        RuleCore.ResetStructuredAtomSummonFixedForTest();
        RuleCore.ResetStructuredCodex145ForTest();
        RuleCore.ResetStructuredAtomControlStunForTest();
        RuleCore.ResetStructuredAtomCostReduceForTest();
    }

    // ── 夹具（真池 + 真 NewBattle/BeginTurn/PumpActionQueues）────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(string id) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef ZeroCost() { return new CardDef("B516_ZERO", "B516 Zero", "unit", "", "common", "Test", 0, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B516_HERO0") }, new List<CardDef> { Hero("B516_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad("B516_PAD_" + p + "_" + i)));
        ctx.Active = 0; return ctx;
    }
    static int FirstFreeSlot(PlayerState ps) { for (int s = 0; s < ps.Board.Length; s++) { if (s == BoardSpec.WarlordSlot) continue; if (ps.Board[s] == null) return s; } return -1; }
    /// <summary>合成/真卡直接在场（不经 PlayCard ⇒ 不触发部署/Rally/Codex；陪练或待被 UM68 选中的友方载具）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p); ctx.Players[p].Board[slot] = u; return u;
    }
    /// <summary>真手牌自然打出一张卡：先把 P0 能量设成给定值，加到真手牌，RuleCore.PlayCard(真费用支付 → CheckCodex)。</summary>
    static int PlayUnit(BattleContext ctx, CardDef card, int energy, out int placed)
    {
        placed = -1; if (ctx == null || card == null) return -999;
        var p = ctx.Players[0]; p.Energy = energy; if (p.MaxEnergy < energy) p.MaxEnergy = energy;
        p.Hand.Add(ctx.NewInstance(card)); int idx = p.Hand.Count - 1; int slot = FirstFreeSlot(p); if (slot < 0) return -998;
        int code = RuleCore.PlayCard(ctx, 0, idx, slot, out placed); RuleCore.PumpActionQueues(ctx); return code;
    }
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
    static string World(BattleContext ctx)
    {
        if (ctx == null) return "null";
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            sb.Append("|P").Append(p).Append(" E=").Append(ps.Energy).Append('/').Append(ps.MaxEnergy).Append(" H=").Append(ps.Hand.Count).Append(" D=").Append(ps.Deck.Count).Append(" X=").Append(ps.Discard.Count);
            sb.Append(" W=").Append(Stats(ps.Warlord));
            if (ps.Board != null) for (int s = 0; s < ps.Board.Length; s++) { var u = ps.Board[s]; if (u != null && u != ps.Warlord) sb.Append(" s").Append(s).Append('=').Append(Stats(u)).Append('#').Append(u.InstanceId); }
        }
        return sb.ToString();
    }
    static int CountLog(BattleContext ctx, int from, string needle) { int n = 0; for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; } return n; }
    static int BoardCount(BattleContext ctx, int p) { int n = 0; var b = ctx.Players[p].Board; for (int s = 0; s < b.Length; s++) if (b[s] != null && b[s] != ctx.Players[p].Warlord) n++; return n; }
    static bool BoardHasName(BattleContext ctx, string name) { for (int p = 0; p < 2; p++) { var b = ctx.Players[p].Board; for (int s = 0; s < b.Length; s++) if (b[s] != null && b[s].Name == name) return true; } return false; }

    // ==================================================================================================
    //  DATA：真卡/真 truth/快照/全池精确认领面/旧 lane 不被抢
    // ==================================================================================================
    static void SnapEquals(OwnerAssertReporter R, string id, string kinds, string shapes, string ca, string amount, string melee, string ranged, string armour, string health, string traits, string traitValues, string expiry)
    {
        var snap = RuleCore.StructuredAtomCodex145SnapshotForTest(Get(CardDatabase.Load(), id)); // 重新取池也会走真 CardDef；下面用快照断言
    }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }
    static string ArrS(string[] a) { return a == null ? "null" : string.Join("/", a); }

    static void CheckSnap(OwnerAssertReporter R, List<CardDef> pool, string id, int ab, int lgStart, int lgCount, string kinds, string shapes, string ca, string amount, string melee, string ranged, string armour, string health, string traits, string traitValues, string expiry)
    {
        var c = Get(pool, id); var snap = RuleCore.StructuredAtomCodex145SnapshotForTest(c);
        if (!R.Ok(snap != null && snap.Length == 1, "data." + id + ".snapshot.one", "n=" + (snap == null ? -1 : snap.Length))) return;
        var s = snap[0];
        R.Ok(s.CardId == id && s.Lane == Lane && s.Keyword == "codex" && s.TriggerNumber == 145 && s.OwnedAbilityIndex == ab && s.OwnedLogicStart == lgStart && s.OwnedLogicCount == lgCount,
            "data." + id + ".snapshot.header", "card=" + s.CardId + " lane=" + s.Lane + " kw=" + s.Keyword + " trig=" + s.TriggerNumber + " owned=" + s.OwnedAbilityIndex + "/" + s.OwnedLogicStart + "+" + s.OwnedLogicCount + " name=" + s.Name);
        R.Ok(ArrS(s.StepKinds) == kinds && ArrS(s.StepTargetShapes) == shapes && Arr(s.StepCa) == ca && Arr(s.StepAmount) == amount,
            "data." + id + ".snapshot.steps.kindsShapesCaAmount", "kinds=" + ArrS(s.StepKinds) + " shapes=" + ArrS(s.StepTargetShapes) + " ca=" + Arr(s.StepCa) + " amt=" + Arr(s.StepAmount));
        R.Ok(Arr(s.StepMelee) == melee && Arr(s.StepRanged) == ranged && Arr(s.StepArmour) == armour && Arr(s.StepHealth) == health,
            "data." + id + ".snapshot.steps.stats", "m=" + Arr(s.StepMelee) + " r=" + Arr(s.StepRanged) + " a=" + Arr(s.StepArmour) + " h=" + Arr(s.StepHealth));
        R.Ok(Arr(s.StepTraits) == traits && Arr(s.StepTraitValues) == traitValues && Arr(s.StepExpiry) == expiry,
            "data." + id + ".snapshot.steps.traitExpiry", "traits=" + Arr(s.StepTraits) + " tv=" + Arr(s.StepTraitValues) + " exp=" + Arr(s.StepExpiry));
        R.Ok(s.AbilityCanons != null && s.LogicCanons != null && s.AbilityCanons.Length == s.LogicCanons.Length && s.AbilityCanons.Length >= 1 && !string.IsNullOrEmpty(s.AbilityCanons[s.AbilityCanons.Length - 1]),
            "data." + id + ".snapshot.integerCanon.arrays", "abil=" + (s.AbilityCanons == null ? -1 : s.AbilityCanons.Length) + " logicGroups=" + (s.LogicCanons == null ? -1 : s.LogicCanons.Length));
    }

    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6.frozen", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("codex") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("rally") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301 && RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670,
            "data.bindings.codexStillUnboundOldSixUnchanged", "codex=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("codex") + " rally=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("rally"));

        CheckSnap(R, pool, "UM3", 0, 0, 1, "AddStats", "ta20_self_buffSelf", "40", "0", "1", "1", "0", "1", "0", "0", "0");
        CheckSnap(R, pool, "UM26", 0, 0, 2, "Draw/AddTrait", "draw_self_pa10/ta120_friendly_hero", "0/30", "1/0", "0/0", "0/0", "0/0", "0/0", "0/80", "0/0", "0/0");
        CheckSnap(R, pool, "UM29", 1, 0, 2, "Heal/AddTrait", "ta20_self/ta20_self_buffSelf", "20/40", "5/0", "0/0", "0/0", "0/0", "0/0", "0/980", "0/0", "0/2");
        CheckSnap(R, pool, "UM68", 0, 0, 2, "AddStats/Heal", "ta10_friendly_vehicle_minions/ta10_friendly_vehicle_minions", "30/20", "0/2", "0/0", "0/0", "1/0", "0/0", "0/0", "0/0", "0/0");
        CheckSnap(R, pool, "UM87", 1, 0, 1, "Heal", "ta20_self", "20", "1", "0", "0", "0", "0", "0", "0", "0");
        CheckSnap(R, pool, "UM96", 0, 0, 1, "AddStats", "ta20_self_buffSelf", "40", "0", "2", "0", "0", "0", "0", "0", "0");

        foreach (var id in Ids)
        {
            var c = Get(pool, id);
            bool owns = RuleCore.StructuredAtomOwnsCodex145ForTest(c);
            bool kwOk = RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "codex") && RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "CODEX") && RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "Codex");
            bool wrong = RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "rally") || RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "strike") || RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "ambush") || RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "stimulation") || RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "cruelty") || RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "codex145") || RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "codex2") || RuleCore.StructuredAtomCodex145OwnsKeywordForTest(c, "");
            R.Ok(c != null && owns && kwOk && !wrong, "data." + id + ".ownedOnlyByCodexKeyword.caseInsensitive", "owns=" + owns + " kwOk=" + kwOk + " wrongClaimed=" + wrong);
            bool oldGeneric = RuleCore.StructuredAtomOwnsKeywordForTest(c, "codex") || RuleCore.StructuredAtomOwnsHealFixedForTest(c) || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "codex") || RuleCore.StructuredAtomOwnsSummonFixedForTest(c, "rally") || RuleCore.StructuredAtomOwnsUnitAddTraitKeywordForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitPositiveStatsForTest(c) || RuleCore.StructuredAtomOwnsKeywordUnitEcActionsForTest(c) || RuleCore.StructuredAtomOwnsEcMultiAbilityForTest(c, "codex");
            R.Ok(!oldGeneric && RuleCore.StructuredAtomSnapshotForTest(c).Length == 0, "data." + id + ".oldGenericAndLanePredicatesDoNotClaim", "oldGeneric=" + oldGeneric);
        }
        R.Ok(!RuleCore.StructuredAtomOwnsCodex145ForTest(null) && RuleCore.StructuredAtomCodex145SnapshotForTest(null).Length == 0 && !RuleCore.StructuredAtomCodex145OwnsKeywordForTest(null, "codex"), "data.nullCard.rejectedSilently", "ok");

        int laneCount = 0, stolen = 0; var laneIds = new List<string>(); var stolenIds = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            bool own = RuleCore.StructuredAtomOwnsCodex145ForTest(c);
            if (!own) continue;
            bool expected = false; for (int k = 0; k < Ids.Length; k++) if (Ids[k] == c.Id) expected = true;
            if (expected) { laneCount++; laneIds.Add(c.Id); } else { stolen++; stolenIds.Add(c.Id); }
        }
        laneIds.Sort(StringComparer.Ordinal);
        R.Ok(laneCount == 6 && stolen == 0 && string.Join(",", laneIds.ToArray()) == "UM26,UM29,UM3,UM68,UM87,UM96", "data.pool.exactClaimSet.sixCardsNoOtherStolen", "n=" + laneCount + " stolen=" + stolen + "[" + string.Join(",", stolenIds.ToArray()) + "] ids=" + string.Join(",", laneIds.ToArray()));

        var um82 = Get(pool, "UM82"); var um17 = Get(pool, "UM17");
        R.Ok(um82 != null && RuleCore.StructuredCodex145OwnsKeywordForTest(um82, "codex") && !RuleCore.StructuredAtomOwnsCodex145ForTest(um82) && RuleCore.StructuredAtomCodex145SnapshotForTest(um82).Length == 0, "data.oldOwner.UM82.staysStructuredCodex145.notV20", "old=structured_codex145");
        R.Ok(um17 != null && RuleCore.StructuredAtomOwnsSummonFixedForTest(um17, "codex") && !RuleCore.StructuredAtomOwnsCodex145ForTest(um17) && RuleCore.StructuredAtomCodex145SnapshotForTest(um17).Length == 0, "data.oldLane.UM17.staysV17SummonFixed.notV20", "old=atom_summon_fixed");
        string[] neighbors = { "UM15", "UM20", "UM64", "UM37", "dcbd28525888ce54aaa93a47ba4de1e6", "UM86", "UM84", "UM85", "UM13", "UM16", "UM21", "UM22", "UM23", "UM24", "UM25", "UM28", "UM55", "UM56", "UM57", "UM59", "UM67", "UM71", "UM72", "UM78", "UM79", "UM9" };
        int nbStolen = 0; var nb = new List<string>();
        for (int i = 0; i < neighbors.Length; i++) { var c = Get(pool, neighbors[i]); if (c != null && RuleCore.StructuredAtomOwnsCodex145ForTest(c)) { nbStolen++; nb.Add(neighbors[i]); } }
        R.Ok(nbStolen == 0, "data.neighborsAndImplementedAllRejected", "stolen=" + string.Join(",", nb.ToArray()));
        R.Ok(CKZero(NowCK()) && SameOld(new OldK(), NowOld()), "data.scans.noCountersNoDriftNoOldPollution", CKStr(NowCK()) + " || " + OldStr(NowOld()));
    }

    // ==================================================================================================
    //  POS：真手牌自然 PlayCard（真付费 → 真 CheckCodex → 真 pilot → v20）
    // ==================================================================================================
    static void PosUm3(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 1); var card = Get(pool, "UM3");
        var foeUnit = PlaceReady(ctx, 1, FirstFreeSlot(ctx.Players[1]), Get(pool, "AM12"));
        int foeHp0 = foeUnit.Health, foeHeroHp0 = ctx.Players[1].Warlord.Health;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, card, 2, out placed);
        var u = placed >= 0 ? ctx.Players[0].Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card != null && u.Card.Id == "UM3" && ctx.Players[0].Energy == 0, "pos.UM3.naturalPlayCard.paid2toZero.triggers", "code=" + code + " placed=" + placed + " energy=" + ctx.Players[0].Energy + " " + Stats(u));
        R.Ok(u != null && u.Attack == 2 && u.RangedAttack == 3 && u.Armor == 0 && u.Health == 3 && u.MaxHealth == 3 && TempCount(u) == 0 && TraitCount(u) == 0, "pos.UM3.stats.melee1_ranged3_health3of3_permanentBuff", Stats(u));
        R.Ok(u != null && u.Has("codex") && TempCount(u) == 0 && TraitCount(u) == 0, "pos.UM3.codexStaticKeptNoTempTraitRecords", Stats(u));
        R.Ok(foeUnit.Health == foeHp0 && foeUnit.MaxHealth == 3 && ctx.Players[1].Warlord.Health == foeHeroHp0, "pos.UM3.dormantDamage1_notDealt.enemyUntouched", "foeUnit=" + Stats(foeUnit) + " foeHeroHp=" + ctx.Players[1].Warlord.Health);
        R.Ok(CKeq(NowCK(), 1, 1, 1, 0, 0, 0, 0, 1, 0, 0), "pos.UM3.counters.runs1_steps1_hits1_stat1.others0", CKStr(NowCK()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM3.oldCountersDelta0_rng0", OldStr(NowOld()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "原子引擎[Codex145]·UM3·codex") >= 2, "pos.UM3.v20LogPrefixPresent", "log=" + CountLog(ctx, ev0, "原子引擎[Codex145]·UM3·codex"));
        var ck1 = NowCK(); var old1 = NowOld();
        FullRound(ctx);
        R.Ok(u != null && u.Attack == 2 && u.RangedAttack == 3 && u.MaxHealth == 3 && u.Health == 3 && CKeq(NowCK(), ck1.Runs, ck1.Steps, ck1.Hits, ck1.Declined, ck1.Drift, ck1.HealCalls, ck1.HealActual, ck1.StatHits, ck1.TraitHits, ck1.DrawCalls) && SameOld(old1, NowOld()) && ctx.RandomNumbersIndex == ri0,
            "pos.UM3.afterFullRound.permanentStatsStay.countersFrozen.rng0", Stats(u) + " ctr[" + CKStr(NowCK()) + "] ri=" + ctx.RandomNumbersIndex);
    }

    static void PosUm96(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 2); var card = Get(pool, "UM96");
        var foeUnit = PlaceReady(ctx, 1, FirstFreeSlot(ctx.Players[1]), Get(pool, "AM12")); int foeHp0 = foeUnit.Health; int foeHeroHp0 = ctx.Players[1].Warlord.Health;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, card, 4, out placed);
        var u = placed >= 0 ? ctx.Players[0].Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card != null && u.Card.Id == "UM96" && ctx.Players[0].Energy == 0, "pos.UM96.naturalPlayCard.paid4toZero.triggers", "code=" + code + " placed=" + placed + " energy=" + ctx.Players[0].Energy + " " + Stats(u));
        R.Ok(u != null && u.Attack == 5 && u.RangedAttack == 2 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5 && TempCount(u) == 0 && TraitCount(u) == 0, "pos.UM96.stats.melee3to5_armour1Kept.activeNotRun", Stats(u));
        R.Ok(foeUnit.Health == foeHp0 && foeUnit.MaxHealth == 3 && ctx.Players[1].Warlord.Health == foeHeroHp0, "pos.UM96.enemiesUntouched.noDormantOrActiveSideEffect", "foeUnit=" + Stats(foeUnit) + " foeHeroHp=" + ctx.Players[1].Warlord.Health);
        R.Ok(CKeq(NowCK(), 1, 1, 1, 0, 0, 0, 0, 1, 0, 0), "pos.UM96.counters.runs1_steps1_hits1_stat1.others0", CKStr(NowCK()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM96.oldCountersDelta0_rng0", OldStr(NowOld()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "原子引擎[Codex145]·UM96·codex") >= 2, "pos.UM96.v20LogPrefixPresent", "log=" + CountLog(ctx, ev0, "原子引擎[Codex145]·UM96·codex"));
        var ck1 = NowCK(); var old1 = NowOld();
        // 同一在场 UM96：用一张真实非 Codex 的 1 费合成单位花掉最后 1 点能量 → CheckCodex 扫到己方在场带 codex 的 UM96 再触发一次（永久叠加）。
        int placed2; int code2 = PlayUnit(ctx, Pad("B516_SPEND"), 1, out placed2);
        R.Ok(code2 == RuleCodes.OK && placed2 >= 0 && ctx.Players[0].Energy == 0 && u != null && u.Attack == 7 && u.Armor == 1 && u.Health == 5 && u.MaxHealth == 5, "pos.UM96.secondCodexFromSpendingLastMana.stacksTo7", "code=" + code2 + " placedSpender=" + placed2 + " " + Stats(u));
        R.Ok(CKeq(NowCK(), 2, 2, 2, 0, 0, 0, 0, 2, 0, 0), "pos.UM96.secondTrigger.counters.runs2_steps2_hits2_stat2", CKStr(NowCK()));
        R.Ok(SameOld(old1, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM96.secondTrigger.oldCountersDelta0_rng0", OldStr(NowOld()) + " ri=" + ctx.RandomNumbersIndex);
        var ck2 = NowCK(); var old2 = NowOld();
        FullRound(ctx);
        R.Ok(u != null && u.Attack == 7 && u.Armor == 1 && CKeq(NowCK(), ck2.Runs, ck2.Steps, ck2.Hits, ck2.Declined, ck2.Drift, ck2.HealCalls, ck2.HealActual, ck2.StatHits, ck2.TraitHits, ck2.DrawCalls) && SameOld(old2, NowOld()) && ctx.RandomNumbersIndex == ri0,
            "pos.UM96.afterFullRound.attack7Stays.permanent.countersFrozen.rng0", Stats(u) + " ctr[" + CKStr(NowCK()) + "] ri=" + ctx.RandomNumbersIndex);
    }

    static string Old22(OldK o) { return OldStr(o); }

    static void PosUm29(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 3); var card = Get(pool, "UM29"); var p0 = ctx.Players[0];
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, card, 9, out placed);
        var u = placed >= 0 ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card != null && u.Card.Id == "UM29" && p0.Energy == 0, "pos.UM29.naturalPlayCard.paid9toZero.triggers", "code=" + code + " placed=" + placed + " energy=" + p0.Energy + " " + Stats(u));
        R.Ok(u != null && u.Has("vanguard") && u.KwValue("vanguard") == 1 && u.Attack == 10 && u.RangedAttack == 7 && u.Armor == 0 && u.Health == 10 && u.MaxHealth == 10 && TempCount(u) == 1 && TraitCount(u) == 1,
            "pos.UM29.stats.selfVanguardUntilPlayerTurnStart.layer1_temp1_trait1.otherStatsBase", Stats(u));
        R.Ok(BoardCount(ctx, 0) == 1 && !BoardHasName(ctx, "Greatest Deeds"), "pos.UM29.noSummonFromDormantResidue", "ownBoard=" + BoardCount(ctx, 0));
        R.Ok(CKeq(NowCK(), 1, 2, 1, 0, 0, 1, 0, 0, 1, 0), "pos.UM29.counters.runs1_steps2_hits1_trait1.healCall1Actual0FullHp", CKStr(NowCK()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM29.oldCountersDelta0_rng0", OldStr(NowOld()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "原子引擎[Codex145]·UM29·codex") >= 3, "pos.UM29.v20LogPrefixPresent.perStepAndSummary", "log=" + CountLog(ctx, ev0, "原子引擎[Codex145]·UM29·codex"));
        var ck1 = NowCK(); var old1 = NowOld();
        // 受伤后再花光最后 1 点能量：UM29 的 ca20 自身治 5（真实回血），随后 ca40 再续 vanguard；休眠 summon 仍不召。
        u.Health = 4; int ev1 = ctx.Events.Count; int ri1 = ctx.RandomNumbersIndex;
        int placed2; int code2 = PlayUnit(ctx, Pad("B516_SPEND"), 1, out placed2);
        R.Ok(code2 == RuleCodes.OK && placed2 >= 0 && p0.Energy == 0 && u.Health == 9 && u.MaxHealth == 10 && u.IsAlive, "pos.UM29.damagedSecondTrigger.selfHeal5_4to9of10", "code=" + code2 + " " + Stats(u));
        R.Ok(CKeq(NowCK(), 2, 4, 3, 0, 0, 2, 5, 0, 2, 0), "pos.UM29.damagedSecondTrigger.counters.runs2_steps4_hits3_healCalls2_actual5_trait2", CKStr(NowCK()));
        R.Ok(SameOld(old1, NowOld()) && ctx.RandomNumbersIndex == ri1 && BoardCount(ctx, 0) == 2 && !BoardHasName(ctx, "Greatest Deeds"), "pos.UM29.secondTrigger.oldDelta0_rng0_noDormantSummon", OldStr(NowOld()) + " board=" + BoardCount(ctx, 0) + " ri=" + ctx.RandomNumbersIndex);
        R.Ok(u.Has("vanguard") && CountLog(ctx, ev1, "ca20 doHeal 固定 5") >= 1, "pos.UM29.secondTrigger.vanguardStillOn.healLog", Stats(u));
        var ck2 = NowCK(); var old2 = NowOld(); int ri2 = ctx.RandomNumbersIndex;
        EndAndPump(ctx); // P0 回合结束 → 仍在
        R.Ok(u.Has("vanguard") && TempCount(u) > 0, "edge.UM29.afterOwnTurnEnd.vanguardStillOn", "active=" + ctx.Active + " " + Stats(u));
        BeginAndPump(ctx); // 对手回合开始 → 仍在
        R.Ok(u.Has("vanguard") && TempCount(u) > 0, "edge.UM29.opponentTurnBegin.vanguardStillOn", "active=" + ctx.Active + " " + Stats(u));
        EndAndPump(ctx);
        R.Ok(u.Has("vanguard") && TempCount(u) > 0, "edge.UM29.opponentTurnEnd.vanguardStillOn", "active=" + ctx.Active + " " + Stats(u));
        BeginAndPump(ctx); // 施放者自己的下一个回合开始 → 既有 TempBuff 到期链摘除
        R.Ok(!u.Has("vanguard") && u.KwValue("vanguard") == 0 && TempCount(u) == 0 && TraitCount(u) == 0 && u.Attack == 10 && u.RangedAttack == 7 && u.Armor == 0 && u.MaxHealth == 10 && u.Health == 9,
            "edge.UM29.nextOwnTurnBegin.vanguardExpired.otherStatsUnchanged", "active=" + ctx.Active + " " + Stats(u));
        R.Ok(CKeq(NowCK(), ck2.Runs, ck2.Steps, ck2.Hits, ck2.Declined, ck2.Drift, ck2.HealCalls, ck2.HealActual, ck2.StatHits, ck2.TraitHits, ck2.DrawCalls) && SameOld(old2, NowOld()) && ctx.RandomNumbersIndex == ri2,
            "edge.UM29.roundTrip.countersFrozen.oldDelta0_rng0", CKStr(NowCK()) + " ri=" + ctx.RandomNumbersIndex);
    }

    static void PosUm26(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 4); var card = Get(pool, "UM26"); var p0 = ctx.Players[0];
        var h0 = p0.Warlord; var h1 = ctx.Players[1].Warlord; string h1Before = Stats(h1); int h0Tr0 = TraitCount(h0), h1Tr0 = TraitCount(h1);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, card, 7, out placed);
        var u = placed >= 0 ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card != null && u.Card.Id == "UM26" && p0.Energy == 0, "pos.UM26.naturalPlayCard.paid7toZero.triggers", "code=" + code + " placed=" + placed + " energy=" + p0.Energy + " " + Stats(u));
        R.Ok(p0.Hand.Count == 1 && p0.Deck.Count == 25 && p0.Hand[0] != null && p0.Hand[0].Card != null && p0.Hand[0].Card.Id.StartsWith("B516_PAD_", StringComparison.Ordinal), "pos.UM26.row0.drawSelf1.hand0to1.deck26to25.topCard", "hand=" + p0.Hand.Count + " deck=" + p0.Deck.Count + " top=" + (p0.Hand.Count > 0 && p0.Hand[0].Card != null ? p0.Hand[0].Card.Id : "?"));
        R.Ok(h0.Has("shield") && h0.KwValue("shield") == 1 && TraitCount(h0) == h0Tr0 + 1 && !h1.Has("shield") && TraitCount(h1) == h1Tr0 && Stats(h1) == h1Before, "pos.UM26.row1.shieldOnOwnWarlordOnly.enemyUntouched", "h0=" + Stats(h0) + " || h1=" + Stats(h1));
        R.Ok(CKeq(NowCK(), 1, 2, 2, 0, 0, 0, 0, 0, 1, 1), "pos.UM26.counters.runs1_steps2_hits2_trait1_draw1.others0", CKStr(NowCK()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM26.oldCountersDelta0_rng0", OldStr(NowOld()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "原子引擎[Codex145]·UM26·codex") >= 3, "pos.UM26.v20LogPrefixPresent.perStepAndSummary", "log=" + CountLog(ctx, ev0, "原子引擎[Codex145]·UM26·codex"));
        var ck1 = NowCK(); var old1 = NowOld();
        int placed2; int code2 = PlayUnit(ctx, Pad("B516_SPEND"), 1, out placed2);
        R.Ok(code2 == RuleCodes.OK && placed2 >= 0 && p0.Energy == 0 && p0.Hand.Count == 2 && p0.Deck.Count == 24 && p0.Hand[1] != null && p0.Hand[1].Card != null && p0.Hand[1].Card.Id.StartsWith("B516_PAD_", StringComparison.Ordinal) && h0.Has("shield") && !h1.Has("shield"),
            "pos.UM26.secondTrigger.drawsAnother1.shieldAgainOnOwnHeroOnly", "hand=" + p0.Hand.Count + " deck=" + p0.Deck.Count + " h0=" + Stats(h0));
        R.Ok(CKeq(NowCK(), 2, 4, 4, 0, 0, 0, 0, 0, 2, 2), "pos.UM26.secondTrigger.counters.runs2_steps4_hits4_trait2_draw2", CKStr(NowCK()));
        R.Ok(SameOld(old1, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM26.secondTrigger.oldDelta0_rng0", OldStr(NowOld()) + " ri=" + ctx.RandomNumbersIndex);
        var ck2 = NowCK(); var old2 = NowOld();
        FullRound(ctx);
        R.Ok(h0.Has("shield") && !h1.Has("shield") && CKeq(NowCK(), ck2.Runs, ck2.Steps, ck2.Hits, ck2.Declined, ck2.Drift, ck2.HealCalls, ck2.HealActual, ck2.StatHits, ck2.TraitHits, ck2.DrawCalls) && SameOld(old2, NowOld()) && ctx.RandomNumbersIndex == ri0,
            "pos.UM26.afterFullRound.shieldPermanentStays.countersFrozen.oldDelta0.rng0", "h0=" + Stats(h0) + " ctr[" + CKStr(NowCK()) + "]");
    }

    static void PosUm68(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 5); var card = Get(pool, "UM68"); var p0 = ctx.Players[0];
        var v1 = PlaceReady(ctx, 0, FirstFreeSlot(p0), Get(pool, "AM67"));  // Aquilon Servo-Sentry：Vehicle、Armour0、3血
        var v2 = PlaceReady(ctx, 0, FirstFreeSlot(p0), Get(pool, "AM25"));  // Armoured Sentinel：Vehicle、Armour1、4血
        var inf = PlaceReady(ctx, 0, FirstFreeSlot(p0), Get(pool, "AM12")); // Infantry 非 Vehicle，受伤 2/3
        var inf2 = PlaceReady(ctx, 0, FirstFreeSlot(p0), Get(pool, "ASH62")); // Infantry，满血
        var ev = PlaceReady(ctx, 1, FirstFreeSlot(ctx.Players[1]), Get(pool, "AM67")); // 敌方 Vehicle 受伤 1/3
        v1.Health = 1; v2.Health = 1; inf.Health = 2; ev.Health = 1;
        string infBefore = Stats(inf), inf2Before = Stats(inf2), evBefore = Stats(ev), h0Before = Stats(p0.Warlord), h1Before = Stats(ctx.Players[1].Warlord);
        R.Ok(v1.Armor == 0 && v1.Health == 1 && v1.MaxHealth == 3 && v2.Armor == 1 && v2.Health == 1 && v2.MaxHealth == 4 && inf.Health == 2 && ev.Health == 1, "pos.UM68.fixture.baseline", Stats(v1) + " || " + Stats(v2));
        int ri0 = ctx.RandomNumbersIndex, evt0 = ctx.Events.Count; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, card, 3, out placed);
        var u = placed >= 0 ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card != null && u.Card.Id == "UM68" && p0.Energy == 0, "pos.UM68.naturalPlayCard.paid3toZero.triggers", "code=" + code + " placed=" + placed + " energy=" + p0.Energy + " " + Stats(u));
        R.Ok(v1.Armor == 1 && v1.KwValue("armour") == 1 && v1.Health == 3 && v1.MaxHealth == 3, "pos.UM68.ownVehicle1.armour0to1.heal1to3of3", Stats(v1));
        R.Ok(v2.Armor == 2 && v2.KwValue("armour") == 2 && v2.Health == 3 && v2.MaxHealth == 4, "pos.UM68.ownVehicle2.armour1to2.stacksOnPrinted.heal1to3of4", Stats(v2));
        R.Ok(Stats(inf) == infBefore && Stats(inf2) == inf2Before && Stats(ev) == evBefore && Stats(p0.Warlord) == h0Before && Stats(ctx.Players[1].Warlord) == h1Before, "pos.UM68.nonVehicleInfantryDamagedNotHealed.notArmoured.enemyAndHeroesUntouched", "inf=" + Stats(inf) + " ev=" + Stats(ev));
        R.Ok(u != null && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && TempCount(v1) == 0 && TempCount(v2) == 0, "pos.UM68.carrierInfantryNotTargeted.ownArmourStays0.noTemp", Stats(u));
        R.Ok(CKeq(NowCK(), 1, 2, 4, 0, 0, 2, 4, 2, 0, 0), "pos.UM68.counters.runs1_steps2_hits4_healCalls2_actual4_stat2.others0", CKStr(NowCK()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM68.oldCountersDelta0_rng0", OldStr(NowOld()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, evt0, "原子引擎[Codex145]·UM68·codex") >= 3, "pos.UM68.v20LogPrefixPresent.perStepAndSummary", "log=" + CountLog(ctx, evt0, "原子引擎[Codex145]·UM68·codex"));
        var ck1 = NowCK(); var old1 = NowOld();
        FullRound(ctx);
        R.Ok(v1.Armor == 1 && v2.Armor == 2 && v1.Health == 3 && v2.Health == 3 && CKeq(NowCK(), ck1.Runs, ck1.Steps, ck1.Hits, ck1.Declined, ck1.Drift, ck1.HealCalls, ck1.HealActual, ck1.StatHits, ck1.TraitHits, ck1.DrawCalls) && SameOld(old1, NowOld()),
            "pos.UM68.afterFullRound.armourPermanentStays.healInstant.countersFrozen.rngNotAssertedOtherTurnMachineryMayRoll", Stats(v1) + " || " + Stats(v2) + " ctr[" + CKStr(NowCK()) + "] sameOld=" + SameOld(old1, NowOld()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex + "（v20 零 RNG 已由首次触发即时 ri 断言；回合轮转中 ri 的变化来自其它既有机制，计数冻结可证非本 lane）");
    }

    static void PosUm87(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        var ctx = RuleCore.NewBattle(new List<CardDef> { Get(pool, "UM87") }, new List<CardDef> { Hero("B516_HERO1") }, seed: SeedBase + 6, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad("B516_PAD_" + p + "_" + i)));
        ctx.Active = 0;
        var p0 = ctx.Players[0]; var w = p0.Warlord; var h1 = ctx.Players[1].Warlord;
        R.Ok(w != null && w.Card != null && w.Card.Id == "UM87" && w.Has("codex") && p0.Board[BoardSpec.WarlordSlot] == w, "pos.UM87.realCardAsOwnWarlord.inBoardWithCodex", Stats(w));
        string wShape0 = "atk=" + w.Attack + " rng=" + w.RangedAttack + " arm=" + w.Armor + " max=" + w.MaxHealth; string h1Before = Stats(h1);
        int maxHp = w.MaxHealth; w.Health = maxHp - 9; int hpBefore = w.Health;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, Pad("B516_SPEND"), 1, out placed);
        R.Ok(code == RuleCodes.OK && placed >= 0 && p0.Energy == 0 && w.Health == hpBefore + 1 && w.MaxHealth == maxHp && w.IsAlive, "pos.UM87.woundedWarlord.naturalSpendLastMana.triggersHeal1", "code=" + code + " placed=" + placed + " hp " + hpBefore + "→" + w.Health + "/" + maxHp);
        R.Ok(("atk=" + w.Attack + " rng=" + w.RangedAttack + " arm=" + w.Armor + " max=" + w.MaxHealth) == wShape0 && Stats(h1) == h1Before && TempCount(w) == 0 && TraitCount(w) == 0, "pos.UM87.statsOtherThanHealUnchanged.enemyUntouched.noTempNoTrait", Stats(w) + " || " + Stats(h1));
        R.Ok(!BoardHasName(ctx, "Author of the Codex") && BoardCount(ctx, 0) == 1, "pos.UM87.noSummonFromDormantResidue", "ownBoard=" + BoardCount(ctx, 0));
        R.Ok(CKeq(NowCK(), 1, 1, 1, 0, 0, 1, 1, 0, 0, 0), "pos.UM87.counters.runs1_steps1_hits1_healCall1_actual1.others0", CKStr(NowCK()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "pos.UM87.oldCountersDelta0_rng0", OldStr(NowOld()) + " ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CountLog(ctx, ev0, "原子引擎[Codex145]·UM87·codex") >= 2, "pos.UM87.v20LogPrefixPresent", "log=" + CountLog(ctx, ev0, "原子引擎[Codex145]·UM87·codex"));
        // 满血边界：仍认领并调 HealUnit，但实际回血 0 ⇒ hits 不增、declined+1、状态不变。
        w.Health = w.MaxHealth; string full0 = Stats(w); int ri1 = ctx.RandomNumbersIndex; var old1 = NowOld();
        int placed2; int code2 = PlayUnit(ctx, Pad("B516_SPEND"), 1, out placed2);
        R.Ok(code2 == RuleCodes.OK && placed2 >= 0 && p0.Energy == 0 && Stats(w) == full0, "pos.UM87.fullHealth.actualHeal0.stateUnchanged", "code=" + code2 + " " + Stats(w));
        R.Ok(CKeq(NowCK(), 2, 2, 1, 1, 0, 2, 1, 0, 0, 0), "pos.UM87.fullHealth.counters.runs2_steps2_hits1_declined1_healCalls2_actual1", CKStr(NowCK()));
        R.Ok(SameOld(old1, NowOld()) && ctx.RandomNumbersIndex == ri1, "pos.UM87.fullHealth.oldDelta0_rng0", OldStr(NowOld()) + " ri=" + ctx.RandomNumbersIndex);
    }

    // ==================================================================================================
    //  EDGE：闸（未归零/0费）、空目标、null chosen 直调边界、永久/限时
    // ==================================================================================================
    static void EdgeManaGateAndZeroCost(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 11); var card = Get(pool, "UM96"); var p0 = ctx.Players[0];
        int ri0 = ctx.RandomNumbersIndex; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, card, 20, out placed);
        var u = placed >= 0 ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card.Id == "UM96" && p0.Energy == 16 && u.Attack == 3 && u.Armor == 1, "edge.UM96.paid20to16.notZero.noCodexYet.statsBase", "energy=" + p0.Energy + " " + Stats(u));
        R.Ok(CKZero(NowCK()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "edge.UM96.notZero.zeroCounters.oldDelta0.rng0", CKStr(NowCK()) + " || " + OldStr(NowOld()));
        // 0 费牌在能量为 0 时打出：CheckIfCodexTriggered shouldCheckCost=true ∧ 刚出牌 CurrentCost<1 ⇒ 不触发
        p0.Energy = 0; int ev0 = ctx.Events.Count;
        int placedZ; int codeZ = PlayUnit(ctx, ZeroCost(), 0, out placedZ);
        R.Ok(codeZ == RuleCodes.OK && placedZ >= 0 && p0.Energy == 0 && u != null && u.Attack == 3 && CKZero(NowCK()) && ctx.RandomNumbersIndex == ri0, "edge.zeroCostCardAtZeroMana.noCodexTrigger.statsStayBase.zeroCounters", "code=" + codeZ + " energy=" + p0.Energy + " " + Stats(u) + " ctr[" + CKStr(NowCK()) + "]");
        R.Ok(CountLog(ctx, ev0, "原子引擎[Codex145]") == 0, "edge.zeroCostCard.noV20Log", "log=" + CountLog(ctx, ev0, "原子引擎[Codex145]"));
        // 花掉最后 1 点真能量（非 0 费合成牌）→ 己方在场带 codex 的 UM96 响应（不是刚打出的那张）
        int placedS; int codeS = PlayUnit(ctx, Pad("B516_SPEND"), 1, out placedS);
        R.Ok(codeS == RuleCodes.OK && placedS >= 0 && p0.Energy == 0 && u != null && u.Attack == 5 && u.Armor == 1 && CKeq(NowCK(), 1, 1, 1, 0, 0, 0, 0, 1, 0, 0), "edge.inPlayCodexUnitRespondsToAnotherCardSpendingLastMana.atk3to5", "code=" + codeS + " placedSpender=" + placedS + " " + Stats(u) + " ctr[" + CKStr(NowCK()) + "]");
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "edge.afterGateSpend.oldDelta0_rng0", OldStr(NowOld()) + " ri=" + ctx.RandomNumbersIndex);
    }

    static void EdgeUm68NoVehicles(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 12); var card = Get(pool, "UM68"); var p0 = ctx.Players[0];
        var inf = PlaceReady(ctx, 0, FirstFreeSlot(p0), Get(pool, "AM12")); inf.Health = 2; string infBefore = Stats(inf); string h0Before = Stats(p0.Warlord);
        int ri0 = ctx.RandomNumbersIndex; var old0 = NowOld(); int placed;
        int code = PlayUnit(ctx, card, 3, out placed);
        var u = placed >= 0 ? p0.Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card.Id == "UM68" && p0.Energy == 0 && u.Armor == 0 && u.Health == 4 && u.MaxHealth == 4 && Stats(inf) == infBefore && Stats(p0.Warlord) == h0Before,
            "edge.UM68.noFriendlyVehicle.legalZeroTargets.onlyInfantryTauntedUntouched", "energy=" + p0.Energy + " " + Stats(u) + " inf=" + Stats(inf));
        R.Ok(CKeq(NowCK(), 1, 2, 0, 1, 0, 0, 0, 0, 0, 0), "edge.UM68.noVehicle.counters.runs1_steps2_hits0_declined1.zeroPrimitives", CKStr(NowCK()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "edge.UM68.noVehicle.oldDelta0_rng0", OldStr(NowOld()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
    }

    static void EdgeDirectCorrectKeywordNullChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 仅作边界：公开诊断入口带大写关键词 + chosen=null（原版 TriggerCodex target 缺省自身）；主链路正例仍全部走上面真 PlayCard。
        ResetAll(); var ctx = Ctx(pool, SeedBase + 13); var carrier = PlaceReady(ctx, 0, FirstFreeSlot(ctx.Players[0]), Get(pool, "UM3"));
        string b0 = Stats(carrier); int ri0 = ctx.RandomNumbersIndex; var old0 = NowOld(); int fired = -1;
        bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, "CODEX", null, out fired);
        R.Ok(claimed && fired == 1 && carrier.Attack == 2 && carrier.RangedAttack == 3 && carrier.Health == 3 && carrier.MaxHealth == 3 && CKeq(NowCK(), 1, 1, 1, 0, 0, 0, 0, 1, 0, 0), "edge.directKeyword.uppercaseCaseInsensitive.chosenNullStillSelfBuff.exeOnce", "claimed=" + claimed + " fired=" + fired + " before=" + b0 + " after=" + Stats(carrier) + " ctr[" + CKStr(NowCK()) + "]");
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "edge.directKeyword.oldDelta0_rng0", OldStr(NowOld()) + " ri=" + ri0 + "→" + ctx.RandomNumbersIndex);
    }

    // ==================================================================================================
    //  NEG：错误关键词/错入口直调、旧 owner 自然出牌、truth 漂移矩阵+手工、运行期投影漂移矩阵
    // ==================================================================================================
    static void NegWrongEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll(); var ctx = Ctx(pool, SeedBase + 21); var p0 = ctx.Players[0];
        var carriers = new List<UnitState>();
        foreach (var id in Ids) carriers.Add(PlaceReady(ctx, 0, FirstFreeSlot(p0), Get(pool, id)));
        string before = World(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; var old0 = NowOld();
        string[] wrong = { "rally", "strike", "ambush", "ecstasy", "stimulation", "cruelty", "penitence", "regiment", "codex2", "codex145", "" };
        int badReturned = 0, badFired = 0, badOwns = 0, cases = 0;
        for (int c = 0; c < carriers.Count; c++)
        {
            for (int k = 0; k < wrong.Length; k++)
            {
                cases++;
                if (RuleCore.StructuredAtomCodex145OwnsKeywordForTest(carriers[c].Card, wrong[k])) badOwns++;
                int fired = -1;
                bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carriers[c], wrong[k], null, out fired);
                if (claimed) badReturned++;
                if (fired != 0) badFired++;
            }
        }
        R.Ok(cases == 6 * 11 && badOwns == 0 && badReturned == 0 && badFired == 0, "neg.wrongKeywords.allRejectedByV20.zeroClaimedZeroFired", "cases=" + cases + " badOwns=" + badOwns + " badReturned=" + badReturned + " badFired=" + badFired);
        R.Ok(World(ctx) == before && CKZero(NowCK()) && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[Codex145]") == 0, "neg.wrongKeywords.zeroCountersZeroDriftZeroStateZeroRngZeroLog", CKStr(NowCK()) + " ri=" + ctx.RandomNumbersIndex);
        // 非事实卡的正确答案词不归本 lane（不编译不计数不 Drift）；事实卡在非 codex 词下也不记 Drift
        int firedN = -1;
        var um82 = PlaceReady(ctx, 1, FirstFreeSlot(ctx.Players[1]), Get(pool, "UM82"));
        bool claimed82 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, um82, "codex", um82, out firedN);
        R.Ok(!claimed82 && firedN == 0 && CKZero(NowCK()) && CountLog(ctx, ev0, "原子引擎[Codex145]") == 0, "neg.nonFactCodexCard.UM82.notClaimedByV20.zeroCountersZeroDriftZeroLog", "claimed=" + claimed82 + " fired=" + firedN + " ctr[" + CKStr(NowCK()) + "]");
        // 事实卡用非 codex 词直调：静默 false、不记 Drift（与运行期漂移不同）
        ResetAll(); var ctx2 = Ctx(pool, SeedBase + 22); var car = PlaceReady(ctx2, 0, FirstFreeSlot(ctx2.Players[0]), Get(pool, "UM29")); string b2 = World(ctx2); int f2 = -1;
        bool cl2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx2, car, "rally", null, out f2);
        R.Ok(!cl2 && f2 == 0 && World(ctx2) == b2 && CKZero(NowCK()) && !RuleCore.StructuredAtomOwnsCodex145ForTest(Get(pool, "UM15")), "neg.factCardWrongKeyword.silentFalse.zeroCountersZeroDriftZeroState", "claimed=" + cl2 + " ctr[" + CKStr(NowCK()) + "]");
    }

    static void NegOldOwnersStillRoute(OwnerAssertReporter R, List<CardDef> pool)
    {
        // UM82 真手牌自然出牌：旧 structured_codex145 owner 仍拥有（exec=1、RNG 由旧路消耗），v20 全计数 0。
        ResetAll(); var ctx = Ctx(pool, SeedBase + 23); var old0 = NowOld(); int ri0 = ctx.RandomNumbersIndex; int placed;
        int code = PlayUnit(ctx, Get(pool, "UM82"), 7, out placed);
        var u = placed >= 0 ? ctx.Players[0].Board[placed] : null;
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card.Id == "UM82" && RuleCore.StructuredCodex145ExecutionsForTest == 1 && RuleCore.StructuredCodex145TemplateTriggersForTest >= 1 && CKZero(NowCK()), "neg.oldOwner.UM82.naturalPlayCard.oldCodex145Exec1.notV20", "old=" + OldStr(NowOld()) + " ctr[" + CKStr(NowCK()) + "]");
        R.Ok(ctx.RandomNumbersIndex != ri0 && CKZero(NowCK()) && RuleCore.StructuredAtomExecutionsForTest == 0, "neg.oldOwner.UM82.oldRouteAliveWithOwnRng.v20StillZero", "ri " + ri0 + "→" + ctx.RandomNumbersIndex + " ctr[" + CKStr(NowCK()) + "]");

        // UM17 真手牌自然出牌：v17 atom_summon_fixed 仍拥有（runs=1 summoned>=1），v20 全计数 0。
        ResetAll(); var ctx2 = Ctx(pool, SeedBase + 24); int placed2;
        int code2 = PlayUnit(ctx2, Get(pool, "UM17"), 5, out placed2);
        var u2 = placed2 >= 0 ? ctx2.Players[0].Board[placed2] : null;
        R.Ok(code2 == RuleCodes.OK && placed2 >= 0 && u2 != null && u2.Card.Id == "UM17" && RuleCore.StructuredAtomSummonFixedRunsForTest == 1 && RuleCore.StructuredAtomSummonFixedSummonedForTest >= 1 && CKZero(NowCK()),
            "neg.oldLane.UM17.naturalPlayCard.v17StillOwns.notV20", "oldSummon=" + RuleCore.StructuredAtomSummonFixedRunsForTest + "/" + RuleCore.StructuredAtomSummonFixedSummonedForTest + " ctr[" + CKStr(NowCK()) + "]");
    }

    // ── truth 漂移：自动矩阵 + 手工（数组元素/卡级字段/静态 trait）────────────────────────────────────────
    delegate Action TruthMut(CardAbilitiesTruth.CardDto tc);
    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, string name, string id, TruthMut mutate)
    {
        ResetAll(); var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        bool before = card != null && tc != null && RuleCore.StructuredAtomOwnsCodex145ForTest(card);
        string err = null; bool claimed = true; int snapLen = -1; Action undo = null; bool restored = false;
        try
        {
            undo = mutate(tc); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomOwnsCodex145ForTest(card);              // 第一次：拒认并 Drift+1
            bool second = RuleCore.StructuredAtomOwnsCodex145ForTest(card);          // 第二次同因：仍拒认，Drift 不再累加
            snapLen = RuleCore.StructuredAtomCodex145SnapshotForTest(card).Length;
            if (second || snapLen != 0) claimed = true;
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        try { restored = RuleCore.StructuredAtomOwnsCodex145ForTest(card); } catch (Exception e3) { err = (err ?? "") + " recheck:" + e3.Message; }
        var k = NowCK();
        R.Ok(err == null && before && !claimed && snapLen == 0 && restored && CKeq(k, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0) && RuleCore.StructuredAtomCodex145OwnsKeywordForTest(card, "codex"),
            "neg.truthDrift." + name + ".rejected.driftOnceNotTwice.zeroRunsZeroPrimitives.restoredClaimsAgain", "err=" + (err ?? "-") + " before=" + before + " mutatedClaimed=" + claimed + " restored=" + restored + " ctr[" + CKStr(k) + "]");
        ResetAll();
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        foreach (var id in Ids)
        {
            ResetAll(); var card = Get(pool, id);
            var bad = OwnerDriftMatrix.Run(id, delegate { return RuleCore.StructuredAtomOwnsCodex145ForTest(card); }, delegate(string path) { ResetAll(); });
            R.Ok(bad.Count == 0, "neg.truthMatrix." + id + ".allAbilityTreeLeavesRejected", "bad=" + OwnerDriftMatrix.Join(bad, 8) + " ctr[" + CKStr(NowCK()) + "]");
            ResetAll();
            R.Ok(RuleCore.StructuredAtomOwnsCodex145ForTest(card) && CKZero(NowCK()), "neg.truthMatrix." + id + ".restoredReclaims.zeroCounters", CKStr(NowCK()));
        }
        foreach (var id in Ids)
        {
            TruthDriftCase(R, pool, id + ".targetedFlipped", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.targeted; tc.targeted = old == 0 ? 1 : 0; return delegate { tc.targeted = old; }; });
            TruthDriftCase(R, pool, id + ".cardTypeFlipped", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardType; tc.cardType = old == 0 ? 20 : 0; return delegate { tc.cardType = old; }; });
            TruthDriftCase(R, pool, id + ".keywordPlus1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.keyword; tc.keyword = old + 1; return delegate { tc.keyword = old; }; });
            TruthDriftCase(R, pool, id + ".maxTargetsPlus1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.maxTargets; tc.maxTargets = old + 1; return delegate { tc.maxTargets = old; }; });
            TruthDriftCase(R, pool, id + ".hasActiveAbilityFlipped", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasActiveAbility; tc.hasActiveAbility = old == 0 ? 1 : 0; return delegate { tc.hasActiveAbility = old; }; });
            TruthDriftCase(R, pool, id + ".hasAlternativeAbility1", id, delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.hasAlternativeAbility; tc.hasAlternativeAbility = old == 0 ? 1 : 0; return delegate { tc.hasAlternativeAbility = old; }; });
            TruthDriftCase(R, pool, id + ".traits0_traitChanged", id, delegate(CardAbilitiesTruth.CardDto tc) { var tr = tc.cardTraits[0]; var old = tr._trait; tr._trait = old + 1; return delegate { tr._trait = old; }; });
            TruthDriftCase(R, pool, id + ".traits0_nameChanged", id, delegate(CardAbilitiesTruth.CardDto tc) { var tr = tc.cardTraits[0]; var old = tr.name; tr.name = (old ?? "") + "X"; return delegate { tr.name = old; }; });
        }
        TruthDriftCase(R, pool, "UM29.summonAb0.unitsToSummon0Changed", "UM29", delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[0].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "UM29.summonAb1Lg0Dormant.unitsToSummon0Changed", "UM29", delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[1].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "UM29.summonAb1Lg1Dormant.unitsToSummonEmptied", "UM29", delegate(CardAbilitiesTruth.CardDto tc) { var lg = tc.abilities[1].logic[1]; var old = lg.summon.unitsToSummon; lg.summon.unitsToSummon = new string[0]; return delegate { lg.summon.unitsToSummon = old; }; });
        TruthDriftCase(R, pool, "UM87.summonAb1Dormant.unitsToSummon0Changed", "UM87", delegate(CardAbilitiesTruth.CardDto tc) { var arr = tc.abilities[1].logic[0].summon.unitsToSummon; var old = arr[0]; arr[0] = "X"; return delegate { arr[0] = old; }; });
        TruthDriftCase(R, pool, "UM96.oathTraitValue2to3", "UM96", delegate(CardAbilitiesTruth.CardDto tc) { var tr = tc.cardTraits[1]; var old = tr._traitValue; tr._traitValue = old + 1; return delegate { tr._traitValue = old; }; });
        TruthDriftCase(R, pool, "UM96.cardTraitsCleared", "UM96", delegate(CardAbilitiesTruth.CardDto tc) { var old = tc.cardTraits; tc.cardTraits = new CardAbilitiesTruth.CardTraitDto[0]; return delegate { tc.cardTraits = old; }; });
        TruthDriftCase(R, pool, "UM3.dormantDamage.maxDamage1to2", "UM3", delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var old = d.maxDamage; d.maxDamage = 2; return delegate { d.maxDamage = old; }; });
        TruthDriftCase(R, pool, "UM3.dormantDamage.type0to3", "UM3", delegate(CardAbilitiesTruth.CardDto tc) { var d = tc.abilities[0].logic[0].damage; var old = d.damageType; d.damageType = 3; return delegate { d.damageType = old; }; });
        TruthDriftCase(R, pool, "UM3.crit.conditionsFilter220to0", "UM3", delegate(CardAbilitiesTruth.CardDto tc) { var c = tc.abilities[0].logic[0].targetCriteria; var old = c.conditionsFilter; c.conditionsFilter = 0; return delegate { c.conditionsFilter = old; }; });
        TruthDriftCase(R, pool, "UM68.dormantBuffRow1.armourChange1to2", "UM68", delegate(CardAbilitiesTruth.CardDto tc) { var b = tc.abilities[0].logic[1].buff; var old = b.armourChange; b.armourChange = 2; return delegate { b.armourChange = old; }; });
        ResetAll();
    }

    // ── 运行期投影漂移（反射改真 CardDef/CardDatabase 运行期对象，逐例还原）──────────────────────────────────
    delegate Action RuntimeMut(CardDef c);
    static readonly FieldInfo AbilityBuffsField = typeof(CardDatabase).GetField("_abilityBuffsById", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly FieldInfo ConditionsField = typeof(CardDef).GetField("_conditions", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo HealsField = typeof(CardDef).GetField("_abilityHeals", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly FieldInfo ManasField = typeof(CardDef).GetField("_abilityManaBuffs", BindingFlags.NonPublic | BindingFlags.Instance);
    static RuntimeMut RM_Targeted(int v) { return c => { var pi = typeof(CardDef).GetProperty("Targeted"); var set = pi.GetSetMethod(true); int old = c.Targeted; set.Invoke(c, new object[] { v }); return () => set.Invoke(c, new object[] { old }); }; }
    static RuntimeMut RM_IndexAbs(int i, string field, int v) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, v); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_IndexPlus(int i, string field) { return c => { var r = c.TriggerAbilityIndices[i]; var fi = typeof(CardDef.TriggerAbilityIndexSpec).GetField(field); int old = (int)fi.GetValue(r); fi.SetValue(r, old + 1); return () => fi.SetValue(r, old); }; }
    static RuntimeMut RM_Crit(int ab, int lg, string field, int v) { return c => { var s = c.AbilityTargetCriteriaAt(ab, lg); if (s == null) throw new InvalidOperationException("criteria row missing " + ab + "/" + lg); var fi = typeof(CardDef.CountSetSpec).GetField(field); int old = (int)fi.GetValue(s); fi.SetValue(s, v); return () => fi.SetValue(s, old); }; }
    static RuntimeMut RM_Dmg(int ab, int lg, string field, int v) { return c => { var d = c.AbilityDamageAt(ab, lg); if (d == null) throw new InvalidOperationException("damage row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityDamageSpec).GetField(field); int old = (int)fi.GetValue(d); fi.SetValue(d, v); return () => fi.SetValue(d, old); }; }
    static RuntimeMut RM_HealInject(int ab, int lg) { return c => { var old = (CardDef.AbilityHealSpec[])HealsField.GetValue(c); var arr = old == null ? new CardDef.AbilityHealSpec[0] : old; var list = new List<CardDef.AbilityHealSpec>(arr); list.Add(new CardDef.AbilityHealSpec { Ab = ab, Lg = lg, Min = 9, Max = 9, ValueOptions = 0 }); HealsField.SetValue(c, list.ToArray()); return () => HealsField.SetValue(c, old); }; }
    static RuntimeMut RM_ManaInject(int ab, int lg) { return c => { var old = (CardDef.AbilityManaBuffSpec[])ManasField.GetValue(c); ManasField.SetValue(c, new[] { new CardDef.AbilityManaBuffSpec { Ab = ab, Lg = lg, ManaAmount = 1, FriendlyPlayer = 1 } }); return () => ManasField.SetValue(c, old); }; }
    static RuntimeMut RM_CondAdd(CardDef.ConditionSpec row) { return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); list.Add(row); return () => list.RemoveAt(list.Count - 1); }; }
    static RuntimeMut RM_CondClear() { return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (list.Count == 0) throw new InvalidOperationException("conditions fixture expected non-empty"); var old = list.ToArray(); list.Clear(); return () => { list.Clear(); list.AddRange(old); }; }; }
    static RuntimeMut RM_CondField(int idx, string field, object v) { return c => { var list = (List<CardDef.ConditionSpec>)ConditionsField.GetValue(c); if (idx < 0 || idx >= list.Count) throw new InvalidOperationException("cond idx missing"); var fi = typeof(CardDef.ConditionSpec).GetField(field); object old = fi.GetValue(list[idx]); fi.SetValue(list[idx], v); return () => fi.SetValue(list[idx], old); }; }
    static RuntimeMut RM_BuffMapRemove() { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map.Remove(c.Id); return () => { if (had) map[c.Id] = old; }; }; }
    static RuntimeMut RM_BuffTypeFlip(int idx) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField("BuffType"); object boxed = list[idx]; int old = (int)fi.GetValue(boxed); fi.SetValue(boxed, old == 2 ? 3 : 2); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_BuffField(int idx, string field, object v) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); if (fi == null) throw new InvalidOperationException("buff field missing " + field); object boxed = list[idx]; object old = fi.GetValue(boxed); fi.SetValue(boxed, v); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_HealField(int ab, int lg, string field, int delta) { return c => { var h = c.AbilityHealAt(ab, lg); if (h == null) throw new InvalidOperationException("heal row missing " + ab + "/" + lg); var fi = typeof(CardDef.AbilityHealSpec).GetField(field); int old = (int)fi.GetValue(h); fi.SetValue(h, old + delta); return () => fi.SetValue(h, old); }; }
    static RuntimeMut RM_BuffFieldPlus(int idx, string field) { return c => { var list = CardDatabase.AbilityBuffsOf(c); if (list == null || idx < 0 || idx >= list.Count) throw new InvalidOperationException("buff idx missing"); var fi = typeof(CardDatabase.AbilityBuffSpec).GetField(field); object boxed = list[idx]; int old = (int)fi.GetValue(boxed); fi.SetValue(boxed, old + 1); return () => fi.SetValue(boxed, old); }; }
    static RuntimeMut RM_BuffMapReplace(CardDatabase.AbilityBuffSpec[] rows) { return c => { if (AbilityBuffsField == null) throw new InvalidOperationException("_abilityBuffsById not found"); var map = (Dictionary<string, CardDatabase.AbilityBuffSpec[]>)AbilityBuffsField.GetValue(null); CardDatabase.AbilityBuffSpec[] old; bool had = map.TryGetValue(c.Id, out old); map[c.Id] = rows; return () => { if (had) map[c.Id] = old; else map.Remove(c.Id); }; }; }
    static RuntimeMut RM_SummonFlag(int idx, string field, int v) { return c => { var arr = c.AbilitySummons; if (arr == null || idx < 0 || idx >= arr.Length) throw new InvalidOperationException("summon row missing idx=" + idx); var fi = typeof(CardDef.AbilitySummonSpec).GetField(field); int old = (int)fi.GetValue(arr[idx]); fi.SetValue(arr[idx], v); return () => fi.SetValue(arr[idx], old); }; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMut mutate)
    {
        ResetAll(); var ctx = Ctx(pool, seed); var card = Get(pool, id);
        var carrier = card != null ? PlaceReady(ctx, 0, FirstFreeSlot(ctx.Players[0]), card) : null;
        if (card == null || carrier == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "missing " + id); return; }
        string before = World(ctx); int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count; var old0 = NowOld();
        bool claimed = false; int fired = -7; string err = null; Action undo = null;
        try
        {
            undo = mutate(card); if (undo == null) throw new InvalidOperationException("mutate returned null undo");
            claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, carrier, "codex", carrier, out fired);
        }
        catch (Exception e) { err = e.GetType().Name + ": " + e.Message; }
        finally { if (undo != null) try { undo(); } catch (Exception e2) { err = (err ?? "") + " restore:" + e2.Message; } }
        string after = World(ctx); var k = NowCK();
        R.Ok(err == null && !claimed && fired == 0 && CKeq(k, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0) && SameOld(old0, NowOld()) && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0,
            "neg.runtimeDrift." + name + ".rejected.driftOnce.zeroRunsZeroPrimitives.zeroStateZeroRngZeroLog", "err=" + (err ?? "-") + " claimed=" + claimed + " fired=" + fired + " ctr[" + CKStr(k) + "] stateSame=" + (after == before) + " ri=" + ctx.RandomNumbersIndex);
        bool restored = RuleCore.StructuredAtomOwnsCodex145ForTest(card);
        R.Ok(restored && CKeq(NowCK(), 0, 0, 0, 0, 1, 0, 0, 0, 0, 0) && World(ctx) == before && SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0,
            "neg.runtimeDrift." + name + ".restoredClaimsAgain.driftStays1.notReexecuted", "restored=" + restored + " ctr[" + CKStr(NowCK()) + "]");
        ResetAll();
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetAll();
        R.Ok(AbilityBuffsField != null && ConditionsField != null && HealsField != null && ManasField != null, "neg.runtimeDrift.host.reflection.ready", "buffs=" + (AbilityBuffsField != null) + " cond=" + (ConditionsField != null) + " heal=" + (HealsField != null) + " mana=" + (ManasField != null));
        if (AbilityBuffsField == null || ConditionsField == null || HealsField == null || ManasField == null) return;
        int seed = SeedBase + 100; int cases = 0;
        foreach (var id in Ids)
        {
            var c = Get(pool, id);
            int idxCount = c.TriggerAbilityIndices != null ? c.TriggerAbilityIndices.Length : 0;
            if (idxCount <= 0) { R.Ok(false, "neg.runtimeDrift." + id + ".indexRowsPresent", "n=" + idxCount); continue; }
            int ab = 0, lg = 0, ta = 0, maxT = 0;
            if (id == "UM29") { ab = 1; lg = 0; ta = 20; maxT = 0; }
            else if (id == "UM68") { ab = 0; lg = 0; ta = 10; maxT = 0; }
            else if (id == "UM96") { ab = 0; lg = 0; ta = 20; maxT = 0; }
            else if (id == "UM26") { ab = 0; lg = 0; ta = 0; maxT = 0; }
            else if (id == "UM87") { ab = 1; lg = 0; ta = 20; maxT = 0; }
            else { ab = 0; lg = 0; ta = 20; maxT = 1; } // UM3 ta20 maxTargets1
            RuntimeDriftCase(R, pool, seed++, id + ".targeted0to1", id, RM_Targeted(1)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".index0.TriggerPlus1", id, RM_IndexPlus(0, "Trigger")); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".index0.CaPlus1", id, RM_IndexPlus(0, "Ca")); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".indexLast.PaPlus1", id, RM_IndexPlus(idxCount - 1, "Pa")); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".index0.AbPlus1", id, RM_IndexPlus(0, "Ab")); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".crit(" + ab + "," + lg + ").TargetsAffectedChanged", id, RM_Crit(ab, lg, "TargetsAffected", ta == 20 ? 10 : (ta == 10 ? 90 : 10))); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".crit(" + ab + "," + lg + ").MaxTargetsChanged", id, RM_Crit(ab, lg, "MaxTargets", maxT + 1)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".dmg(0,0).MinChanged", id, RM_Dmg(0, 0, "Min", id == "UM3" ? 2 : 1)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".heal.injectExtraAt(0,0)", id, RM_HealInject(0, 0)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".mana.injectAt(0,0)", id, RM_ManaInject(0, 0)); cases++;
            RuntimeDriftCase(R, pool, seed++, id + ".summon0.IsForEnemy0to1", id, RM_SummonFlag(0, "IsForEnemy", 1)); cases++;
            if (id == "UM87")
            {
                // UM87 truth 无 buff（abilityBuffs 空表）：注入一行 fabricate ⇒ 行数不符；另钉活行 heal.Min 1→2。
                RuntimeDriftCase(R, pool, seed++, id + ".buffMapExtraRowInjected", id, RM_BuffMapReplace(new[] { new CardDatabase.AbilityBuffSpec { Ab = 1, Lg = 0, BuffType = 3, Trait = 980, TraitValue = 0 } })); cases++;
                RuntimeDriftCase(R, pool, seed++, id + ".heal(1,0).Min1to2", id, RM_HealField(1, 0, "Min", 1)); cases++;
            }
            else
            {
                RuntimeDriftCase(R, pool, seed++, id + ".buff0.BuffTypeChanged", id, RM_BuffTypeFlip(0)); cases++;
                RuntimeDriftCase(R, pool, seed++, id + ".buff0.MeleeAttackChangePlus1", id, RM_BuffFieldPlus(0, "MeleeAttackChange")); cases++;
            }
            RuntimeDriftCase(R, pool, seed++, id + ".buffMapRemoved", id, RM_BuffMapRemove()); cases++;
        }
        // 条件行/更多字段显式例
        RuntimeDriftCase(R, pool, seed++, "UM3.conditions.cleared", "UM3", RM_CondClear()); cases++;
        RuntimeDriftCase(R, pool, seed++, "UM3.conditions.ExcludeFlipped", "UM3", RM_CondField(0, "Exclude", false)); cases++;
        RuntimeDriftCase(R, pool, seed++, "UM68.conditions.injectExtraTargetRow", "UM68", RM_CondAdd(new CardDef.ConditionSpec { Ability = 0, Logic = 0, Role = "target", Condition = 40, Name = "damaged", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 })); cases++;
        RuntimeDriftCase(R, pool, seed++, "UM29.conditions.injectExtraTargetRow", "UM29", RM_CondAdd(new CardDef.ConditionSpec { Ability = 1, Logic = 0, Role = "target", Condition = 40, Name = "damaged", Exclude = false, CountOption = -1, StatOption = -1, ReferenceValue = -1 })); cases++;
        R.Ok(cases == Ids.Length * 14 + 4, "neg.runtimeDrift.matrixCaseCount", "cases=" + cases);
        ResetAll();
    }

    static void NegNaturalRuntimeDriftFallsBackToLegacy(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 自然出牌遇运行期投影漂移：本 lane 整卡拒认（runs/steps/hits/原语计数全 0、Drift=1），FireTriggerAt 的 structuredPilotOwned 为假 ⇒ 旧正文 generic 路照常接管（实测旧路仍给 +2 Attack：这是旧路行为，非本 lane 状态）。
        ResetAll(); var ctx = Ctx(pool, SeedBase + 300); var card = Get(pool, "UM96"); int ri0 = ctx.RandomNumbersIndex; var old0 = NowOld();
        Action undo = RM_BuffTypeFlip(0)(card); int placed = -1; int code; var u = (UnitState)null;
        try { code = PlayUnit(ctx, card, 4, out placed); u = placed >= 0 ? ctx.Players[0].Board[placed] : null; }
        finally { if (undo != null) undo(); }
        R.Ok(code == RuleCodes.OK && placed >= 0 && u != null && u.Card.Id == "UM96" && u.Attack == 5 && u.Armor == 1 && CKeq(NowCK(), 0, 0, 0, 0, 1, 0, 0, 0, 0, 0),
            "neg.naturalRuntimeDrift.UM96.v20RefusesZeroCounters.legacyGenericStillRuns", "code=" + code + " " + Stats(u) + " ctr[" + CKStr(NowCK()) + "] oldDelta=" + OldStr(NowOld()));
        R.Ok(SameOld(old0, NowOld()) && ctx.RandomNumbersIndex == ri0, "neg.naturalRuntimeDrift.UM96.v20ZeroPrimitives.oldStructuredCountersDelta0_rngByLegacy0", "ctr[" + CKStr(NowCK()) + "] ri " + ri0 + "→" + ctx.RandomNumbersIndex);
        R.Ok(CardDatabase.AbilityBuffsOf(card) != null && CardDatabase.AbilityBuffsOf(card)[0].BuffType == 1 && RuleCore.StructuredAtomOwnsCodex145ForTest(card), "neg.naturalRuntimeDrift.UM96.restored.claimsAgain", "buffType=" + CardDatabase.AbilityBuffsOf(card)[0].BuffType);
        ResetAll();
    }

    // ==================================================================================================
    //  Run
    // ==================================================================================================
    public static void Run()
    {
        R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosUm3(R, pool); PosUm96(R, pool); PosUm29(R, pool); PosUm26(R, pool); PosUm68(R, pool); PosUm87(R, pool); });
            R.Section("EDGE", delegate { EdgeManaGateAndZeroCost(R, pool); EdgeUm68NoVehicles(R, pool); EdgeDirectCorrectKeywordNullChosen(R, pool); });
            R.Section("NEG", delegate { NegWrongEntrances(R, pool); NegOldOwnersStillRoute(R, pool); NegTruthDrift(R, pool); NegRuntimeDrift(R, pool); NegNaturalRuntimeDriftFallsBackToLegacy(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetAll(); }
        R.Finish();
    }
}
