// B493_AtomCompose_Assert.cs — 会话493 · 原子引擎 v2 首个多原子组合试点：「FixedDamage → Stun」两行战术（ASH45 / AM42）Editor/ownerprobe 断言
//
// 口径：真卡池 CardDatabase.Load + live truth；真入口 = RuleCore.PlayCard(ctx,0,idx,targetSlot,out landed)（手牌→扣费→离手→PlayTacticCore→PlayTacticBodyDeferred→…→原子引擎战术入口）。
//   · DATA：全真卡池扫描，战术正文原子形状命中恰 2 张 ASH45 / AM42；步骤来自 truth logic 行序 [FixedDamage, Stun]；BL73/GOF30/GOF52 等邻形不认领。
//   · POS ：ASH45 对 5 血敌方随从 → 5→2（3 伤）且 stun 挂上；AM42 对敌方督军 30→28（2 伤）且督军 stun；
//           计数 executions=1 steps=2 applied=1 stunned=1 declined=0 drift=0；日志两步骤按序 + 汇总行。
//   · EDGE：ASH45 对 3 血随从（致命）→ 先伤害致死、后 Stun 因目标已不在场不施加（applied=1 stunned=0）；chosen=null 直接入口 → fired0 declined+1 零变化。
//   · NEG ：非我方形状的战术 BL73（stun 行 ta90）/GOF30/GOF52（带 buff/summon）/BL50/BL42/AM53 不认领；部队关键词计划不走战术入口、战术卡不走关键词入口。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。本断言只到实现级，不是验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B493_AtomCompose_Assert
{
    const string Tag = "B493ATOMCOMPOSE";
    const int SeedBase = 493000;

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }

    static readonly string[] ExpectedTacticIds = { "AM42", "ASH45" };
    static readonly int[] ExpectedAmount = { 2, 3 };

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B493_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health) { return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 0, null, subtype: "Infantry"); }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B493_HERO0") }, new List<CardDef> { Hero("B493_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; }
        return -1;
    }

    static string Tail(BattleContext ctx, int from, int max = 12)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 230) s = s.Substring(0, 230);
            sb.Append(" ‖ E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }

    /// <summary>真从手牌打出真战术卡到 targetSlot；返回 RuleCore.PlayCard 码。</summary>
    static int PlayTacticFromHand(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out int placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var hit = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i];
            if (c != null && RuleCore.StructuredAtomOwnsTacticBodyForTest(c)) hit.Add(c.Id);
        }
        hit.Sort(StringComparer.Ordinal);
        string got = string.Join(",", hit.ToArray()); string want = string.Join(",", ExpectedTacticIds);
        R.Ok(hit.Count == 2 && got == want, "data.tacticScan.exact2", "got=" + got + " want=" + want);
        R.Ok(Drift == 0, "data.tacticScan.noDrift", Counters());

        for (int k = 0; k < ExpectedTacticIds.Length; k++)
        {
            string id = ExpectedTacticIds[k];
            var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool shape = s != null && s.Lane == "tactic_body" && s.Atom == "FixedDamage+Stun" && s.TriggerNumber == 0 && s.Amount == ExpectedAmount[k] && s.Keyword == null
                && s.StepKinds != null && s.StepKinds.Length == 2 && s.StepKinds[0] == "FixedDamage" && s.StepKinds[1] == "Stun"
                && s.StepAmounts != null && s.StepAmounts.Length == 2 && s.StepAmounts[0] == ExpectedAmount[k] && s.StepAmounts[1] == 0;
            R.Ok(shape, "data." + id + ".plan.twoStepsOrdered", s == null ? "null" : s.Lane + "/" + s.Atom + "/" + string.Join("+", s.StepKinds ?? new string[0]) + "/amounts " + string.Join(",", s.StepAmounts ?? new int[0]));
            // 战术卡不走关键词入口；部队卡不走战术入口
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "strike"), "data." + id + ".notKeywordLane", "keyword lanes must reject tactic");
        }
        var am32 = Get(pool, "AM32");
        R.Ok(am32 != null && !RuleCore.StructuredAtomOwnsTacticBodyForTest(am32), "data.AM32.notTacticLane", "unit keyword plan must not be tactic plan");
    }

    // ==================================================================================================
    //  POS / EDGE / NEG
    // ==================================================================================================
    static void PosAsh45Minion(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var m = PlaceReady(ctx, 1, 0, FakeUnit("B493_M5", 1, 5));
        int ev0 = ctx.Events.Count; int eBefore = ctx.Players[0].Energy;
        int code = PlayTacticFromHand(ctx, Get(pool, "ASH45"), 0);
        R.Ok(code == RuleCodes.OK, "pos.ASH45.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(m != null && m.Health == 2 && m.IsAlive, "pos.ASH45.damage3.hp5to2", m == null ? "null" : "hp=" + m.Health);
        R.Ok(m != null && m.Has(KeywordTable.Stun) && m.IsStunned, "pos.ASH45.stunApplied", m == null ? "null" : "hasStun=" + m.Has(KeywordTable.Stun) + " isStunned=" + m.IsStunned);
        R.Ok(ctx.Players[0].Energy == eBefore - 3, "pos.ASH45.energyPaid3", "energy " + eBefore + "→" + ctx.Players[0].Energy);
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 1 && Declined == 0 && Drift == 0, "pos.ASH45.counters", Counters());
        int iD = LogIdx(ctx, ev0, "原子引擎[FixedDamage]·ASH45·step0");
        int iS = LogIdx(ctx, ev0, "原子引擎[Stun]·ASH45·step1");
        int iEnd = LogIdx(ctx, ev0, "原子引擎[FixedDamage+Stun]·ASH45·tactic");
        R.Ok(iD >= 0 && iS > iD && iEnd > iS, "pos.ASH45.logs.stepOrder", "iD=" + iD + " iS=" + iS + " iEnd=" + iEnd + " " + Tail(ctx, ev0));
        R.Ok(iD >= 0 && ctx.Events[iD].IndexOf("固定值 3", StringComparison.Ordinal) >= 0, "pos.ASH45.log.damage3", iD >= 0 ? ctx.Events[iD] : "none");
        R.Ok(iS >= 0 && (ctx.Events[iS].IndexOf("获得 trait stun(100)", StringComparison.Ordinal) >= 0 || ctx.Events[iS].IndexOf("已经眩晕", StringComparison.Ordinal) >= 0), "pos.ASH45.log.stunned", iS >= 0 ? ctx.Events[iS] : "none");
    }

    static void PosAm42Hero(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var hero = ctx.Players[1].Warlord; int hp0 = hero.Health; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM42"), BoardSpec.WarlordSlot);
        R.Ok(code == RuleCodes.OK, "pos.AM42.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(hero.Health == hp0 - 2 && hero.IsAlive, "pos.AM42.damage2.heroHp", "hp " + hp0 + "→" + hero.Health);
        R.Ok(hero.Has(KeywordTable.Stun) && hero.IsStunned, "pos.AM42.stunHero", "hasStun=" + hero.Has(KeywordTable.Stun));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 1 && Declined == 0 && Drift == 0, "pos.AM42.counters", Counters());
        R.Ok(LogIdx(ctx, ev0, "原子引擎[FixedDamage]·AM42·step0") >= 0 && LogIdx(ctx, ev0, "原子引擎[Stun]·AM42·step1") >= 0 && LogIdx(ctx, ev0, "原子引擎[FixedDamage+Stun]·AM42·tactic") >= 0, "pos.AM42.logs", Tail(ctx, ev0));
    }

    static void EdgeLethalSkipsStun(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3);
        var m = PlaceReady(ctx, 1, 0, FakeUnit("B493_M3", 1, 3));
        int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "ASH45"), 0);
        R.Ok(code == RuleCodes.OK, "edge.ASH45.lethal.playCode.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(m != null && m.Health <= 0 && !m.IsAlive, "edge.ASH45.lethal.targetDead", m == null ? "null" : "hp=" + m.Health + " alive=" + m.IsAlive);
        R.Ok(m != null && !m.Has(KeywordTable.Stun), "edge.ASH45.lethal.noStunOnDead", m == null ? "null" : "hasStun=" + m.Has(KeywordTable.Stun));
        R.Ok(Exec == 1 && Steps == 2 && Applied == 1 && Stunned == 0 && Declined == 0 && Drift == 0, "edge.ASH45.lethal.counters", Counters());
        R.Ok(LogIdx(ctx, ev0, "原子引擎[Stun]·ASH45·step1") >= 0, "edge.ASH45.lethal.stunStepAttempted", Tail(ctx, ev0));
    }

    static void EdgeNullChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 4);
        var m = PlaceReady(ctx, 1, 0, FakeUnit("B493_N", 1, 5));
        int hp0 = m.Health; int r0 = ctx.RandomNumbersIndex; int e0 = ctx.Players[0].Hand.Count;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "ASH45"), null, out fired);
        R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Applied == 0 && Stunned == 0 && Declined == 1 && Drift == 0, "edge.nullChosen.claimedNoEffect", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        R.Ok(m.Health == hp0 && !m.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == r0, "edge.nullChosen.zeroStateChange", "hp=" + m.Health + " rng " + r0 + "→" + ctx.RandomNumbersIndex);
    }

    static void NegOtherTactics(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        string[] notOurs = { "ASH39", "GOF30", "GOF52", "BL50", "BL42", "AM53", "GOF60", "DA24", "AM67", "UM72" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "neg.notOurs." + notOurs[i], c == null ? "missing" : "must not be tactic atom plan");
        }
        // 直接入口：非原子战术 false / 零计数 / 零随机
        var ctx = Ctx(pool, SeedBase + 5);
        var m = PlaceReady(ctx, 1, 0, FakeUnit("B493_NEG", 1, 5));
        int hp0 = m.Health; int r0 = ctx.RandomNumbersIndex; int fired;
        // 会话509 最小原位适配：ASH39 现由 v23（LineA.Stun ta10_enemy_random_crop + AddTrait）正当认领，旧 v2/v3 直调探针换仍未认领邻卡 SW43；上方旧 v2 predicate 名单保留 ASH39（旧 predicate 仍 false）。
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "SW43"), m, out fired);
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && m.Health == hp0 && !m.Has(KeywordTable.Stun) && ctx.RandomNumbersIndex == r0,
            "neg.SW43.direct.falseNoEffect", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        // 会话516 最小原位适配：GOF30(Attack Squig) 现由 damage_next 新帧 trigger0_tactic_damage_next 正当整卡认领（kinds=TacticDamageBulk.Damage/TacticDamageNext.StunDormant，正例见 B569），不再能作本旧 v2/v3 直调负例；原位换仍未收编真卡 GOF43（实测 gate=false 零计数零状态）。
        bool claimed2 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF43"), m, out fired);
        R.Ok(!claimed2 && fired == 0 && Exec == 0 && Steps == 0 && m.Health == hp0, "neg.GOF43.direct.falseNoEffect", "claimed=" + claimed2 + " " + Counters());
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate { PosAsh45Minion(R, pool); PosAm42Hero(R, pool); });
            R.Section("EDGE", delegate { EdgeLethalSkipsStun(R, pool); EdgeNullChosen(R, pool); });
            R.Section("NEG", delegate { NegOtherTactics(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
