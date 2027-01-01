// B494_AtomAddStats_Assert.cs — 会话494 · 原子引擎 v3：第三原子 AddStats（ca40 buffSelf 永久 addStats）+ 组合形状2 [AddStats, Stun ta10 随机1] · AM25/EC25/GSC9 单原子 + GSC28 组合
//
// 口径：真卡池 CardDatabase.Load + live truth；真触发入口 RuleCore.FireTriggerAtForTest（与 -wfdrive/真实触发点同一 FireTriggerAt 关键词队列体）。
//   · DATA：全真卡池扫描，含 AddStats 的关键词部队计划恰 4 张 AM25/EC25/GSC28/GSC9；快照 Lane/Atom/StepKinds/Keyword/Trigger。
//   · POS ：AM25 regiment：远程 5→6、近战不变；EC25 ecstasy：近战 5→7、远程 0 不变；GSC9 ambush：近战 4→6、远程 1→3；
//            GSC28 ambush 组合：先 AddStats 自己近战 7→9，再 Stun 敌方（督军/随从随机1且仅1个被晕），敌方血量不变；计数 exec/steps/buffed(/stunned)。
//   · EDGE：GSC28 敌方唯一目标已被眩晕（traitsFilter=100 excludeTrait=1 排除）⇒ Stun 0 目标，AddStats 仍生效（buffed1 stunned0，不整体 declined）。
//   · NEG ：AM31/GSC15/EC30(valueOptions40)/GSC16(多 ability)/EC7(ca30 buffOthers)/BL12(未绑定trigger510) 不认领 v3；错关键字直接入口 false 零计数零变化。（会话498：AM14/GSC32 已归独立 lane v12 keyword_unit_positive_stats，从 v3 负向名单移出；v3 形状闸不变。）
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅实现级，不是验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B494_AtomAddStats_Assert
{
    const string Tag = "B494ATOMSTATS";
    const int SeedBase = 494000;

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }

    static readonly string[] ExpectedIds = { "AM25", "EC25", "GSC28", "GSC9" };
    static readonly string[] ExpectedAtom = { "AddStats", "AddStats", "AddStats+Stun", "AddStats" };
    static readonly string[] ExpectedKw = { "regiment", "ecstasy", "ambush", "ambush" };
    static readonly int[] ExpectedTrigger = { 301, 715, 670, 670 };

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B494_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health) { return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 0, null, subtype: "Infantry"); }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B494_HERO0") }, new List<CardDef> { Hero("B494_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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

    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var hit = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            if (snaps != null && snaps.Length == 1 && snaps[0].Lane == "keyword_unit" && snaps[0].Atom != null && snaps[0].Atom.IndexOf("AddStats", StringComparison.Ordinal) >= 0) hit.Add(c.Id);
        }
        hit.Sort(StringComparer.Ordinal);
        string got = string.Join(",", hit.ToArray()); string want = string.Join(",", ExpectedIds);
        R.Ok(hit.Count == 4 && got == want, "data.scanAddStats.exact4", "got=" + got + " want=" + want);
        R.Ok(Drift == 0, "data.scan.noDrift", Counters());
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool ok = s != null && s.Lane == "keyword_unit" && s.Atom == ExpectedAtom[k] && s.Keyword == ExpectedKw[k] && s.TriggerNumber == ExpectedTrigger[k];
            R.Ok(ok, "data." + id + ".snapshot", s == null ? "null" : s.Lane + "/" + s.Atom + "/" + s.Keyword + "/trig" + s.TriggerNumber);
            if (id == "GSC28")
                R.Ok(s != null && s.StepKinds != null && s.StepKinds.Length == 2 && s.StepKinds[0] == "AddStats" && s.StepKinds[1] == "Stun" && s.StepAmounts[0] == 0 && s.StepAmounts[1] == 0, "data.GSC28.twoStepsOrdered", s == null ? "null" : string.Join("+", s.StepKinds ?? new string[0]));
            else
                R.Ok(s != null && s.StepKinds != null && s.StepKinds.Length == 1 && s.StepKinds[0] == "AddStats", "data." + id + ".singleAddStatsStep", s == null ? "null" : string.Join("+", s.StepKinds ?? new string[0]));
            R.Ok(RuleCore.StructuredAtomOwnsKeywordForTest(c, ExpectedKw[k]), "data." + id + ".owns." + ExpectedKw[k], "owns expected keyword");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(c), "data." + id + ".notTacticLane", "unit plan must not be tactic plan");
        }
        // 邻近但不在 v3 封闭形状内的卡：全部不认领（会话498：AM14/GSC32 已归独立 lane v12 keyword_unit_positive_stats；本列表换成同触发仍未认领的 AM31/GSC15——v3 口径不变）
        string[] notOurs = { "AM31", "GSC15", "EC30", "GSC16", "EC28", "EC19", "GSC20", "SOR8", "SOR23", "BL12", "BL21", "DA70", "SAU4", "SW5", "GOF66", "SOR15" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            string kw = c == null ? "missing" : RuleCore.StructuredAtomKeywordForCardForTest(c);
            R.Ok(c != null && kw == null, "data.notOurs." + notOurs[i], "kw=" + (kw ?? "null"));
        }
        ResetMine();
    }

    // ==================================================================================================
    static void PosSingle(OwnerAssertReporter R, List<CardDef> pool, string id, string keyword, int meleeDelta, int rangedDelta, int seed)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + seed);
        var u = PlaceReady(ctx, 0, 0, Get(pool, id));
        R.Ok(u != null, "pos." + id + ".placed", u == null ? "null" : u.Name + " " + u.Attack + "/" + u.RangedAttack + " hp=" + u.Health + "/" + u.MaxHealth);
        if (u == null) return;
        int atk0 = u.Attack, rng0 = u.RangedAttack, arm0 = u.Armor, hp0 = u.Health, mhp0 = u.MaxHealth;
        int ev0 = ctx.Events.Count; int rIdx0 = ctx.RandomNumbersIndex;
        RuleCore.FireTriggerAtForTest(ctx, u, keyword, 0, 0);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(u.Attack == atk0 + meleeDelta && u.RangedAttack == rng0 + rangedDelta, "pos." + id + ".stats." + meleeDelta + "/" + rangedDelta,
            "atk " + atk0 + "→" + u.Attack + " rng " + rng0 + "→" + u.RangedAttack);
        R.Ok(u.Armor == arm0 && u.Health == hp0 && u.MaxHealth == mhp0 && u.IsAlive, "pos." + id + ".otherStatsUntouched", "armor " + arm0 + "→" + u.Armor + " hp " + hp0 + "/" + mhp0 + "→" + u.Health + "/" + u.MaxHealth);
        R.Ok(Exec == 1 && Steps == 1 && Buffed == 1 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos." + id + ".counters", Counters());
        R.Ok(ctx.RandomNumbersIndex == rIdx0, "pos." + id + ".noRngConsumed", "rng " + rIdx0 + "→" + ctx.RandomNumbersIndex);
        string mark = "原子引擎[AddStats]·" + id + "·" + keyword;
        int idx = LogIdx(ctx, ev0, mark);
        R.Ok(idx >= 0, "pos." + id + ".log.mark", "tail=" + Tail(ctx, ev0));
        R.Ok(idx >= 0 && ctx.Events[idx].IndexOf("melee+" + meleeDelta, StringComparison.Ordinal) >= 0 && ctx.Events[idx].IndexOf("ranged+" + rangedDelta, StringComparison.Ordinal) >= 0, "pos." + id + ".log.deltas", idx >= 0 ? ctx.Events[idx] : "none");
        R.Ok(idx >= 0 && ctx.Events[idx].IndexOf("已施加到", StringComparison.Ordinal) >= 0, "pos." + id + ".log.applied", idx >= 0 ? ctx.Events[idx] : "none");
    }

    static void PosGsc28(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 20);
        var u = PlaceReady(ctx, 0, 0, Get(pool, "GSC28"));
        var m = PlaceReady(ctx, 1, 0, FakeUnit("B494_M5", 1, 5));
        var hero = ctx.Players[1].Warlord;
        R.Ok(u != null && m != null && hero != null, "pos.GSC28.setup", u == null || m == null ? "null" : u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth);
        if (u == null || m == null || hero == null) return;
        int atk0 = u.Attack, rng0 = u.RangedAttack, arm0 = u.Armor, hp0 = u.Health, mhp0 = u.MaxHealth;
        int mhp = m.Health, hhp = hero.Health; int ev0 = ctx.Events.Count;
        RuleCore.FireTriggerAtForTest(ctx, u, "ambush", 0, 0);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(u.Attack == atk0 + 2 && u.RangedAttack == rng0, "pos.GSC28.step0.addStats.melee+2", "atk " + atk0 + "→" + u.Attack + " rng " + rng0 + "→" + u.RangedAttack);
        R.Ok(u.Armor == arm0 && u.Health == hp0 && u.MaxHealth == mhp0, "pos.GSC28.armorHealthUntouched", "arm " + arm0 + "→" + u.Armor + " hp " + hp0 + "/" + mhp0 + "→" + u.Health + "/" + u.MaxHealth);
        int heroStun = hero.Has(KeywordTable.Stun) ? 1 : 0; int minionStun = m.Has(KeywordTable.Stun) ? 1 : 0;
        R.Ok(heroStun + minionStun == 1, "pos.GSC28.step1.exactlyOneEnemyStunned", "heroStun=" + heroStun + " minionStun=" + minionStun);
        R.Ok((heroStun == 1 && hero.IsStunned) || (minionStun == 1 && m.IsStunned), "pos.GSC28.stunnedFlagConsistent", "heroIsStunned=" + hero.IsStunned + " minionIsStunned=" + m.IsStunned);
        R.Ok(m.Health == mhp && hero.Health == hhp, "pos.GSC28.noDamageToEnemies", "minion hp " + mhp + "→" + m.Health + " hero hp " + hhp + "→" + hero.Health);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Stunned == 1 && Applied == 0 && Declined == 0 && Drift == 0, "pos.GSC28.counters", Counters());
        int iA = LogIdx(ctx, ev0, "原子引擎[AddStats]·GSC28·ambush·step0");
        int iS = LogIdx(ctx, ev0, "原子引擎[Stun]·GSC28·ambush·step1");
        int iE = LogIdx(ctx, ev0, "原子引擎[AddStats+Stun]·GSC28·ambush");
        R.Ok(iA >= 0 && iS > iA && iE > iS, "pos.GSC28.logs.stepOrder", "iA=" + iA + " iS=" + iS + " iE=" + iE + " " + Tail(ctx, ev0));
        R.Ok(iA >= 0 && ctx.Events[iA].IndexOf("melee+2", StringComparison.Ordinal) >= 0, "pos.GSC28.log.step0.delta", iA >= 0 ? ctx.Events[iA] : "none");
        int iSum = -1; for (int i = Math.Max(0, iS); iS >= 0 && i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf("1/1 个目标结算", StringComparison.Ordinal) >= 0) { iSum = i; break; }
        R.Ok(iS >= 0 && iSum > iS, "pos.GSC28.log.step1.oneTarget", "iS=" + iS + " iSum=" + iSum + " " + Tail(ctx, ev0));
        R.Ok(iE >= 0 && ctx.Events[iE].IndexOf("damageHits=0 buffHits=1 stunHits=1", StringComparison.Ordinal) >= 0, "pos.GSC28.log.summary", iE >= 0 ? ctx.Events[iE] : "none");
    }

    static void EdgeGsc28NoEligibleStun(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 30);
        var u = PlaceReady(ctx, 0, 0, Get(pool, "GSC28"));
        var hero = ctx.Players[1].Warlord;
        hero.AddKeyword(KeywordTable.Stun, 1);          // 敌方唯一候选已带 stun(100) ⇒ traitsFilter=100 excludeTrait=1 排除
        int atk0 = u.Attack; int ev0 = ctx.Events.Count;
        bool hadStun = hero.Has(KeywordTable.Stun);
        RuleCore.FireTriggerAtForTest(ctx, u, "ambush", 0, 0);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(hadStun && u.Attack == atk0 + 2, "edge.GSC28.noEligibleStun.buffStillApplies", "atk " + atk0 + "→" + u.Attack);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Stunned == 0 && Applied == 0 && Declined == 0 && Drift == 0, "edge.GSC28.noEligibleStun.counters", Counters());
        int iS = LogIdx(ctx, ev0, "原子引擎[Stun]·GSC28·ambush·step1");
        R.Ok(iS >= 0 && ctx.Events[iS].IndexOf("0/0 个目标结算", StringComparison.Ordinal) >= 0, "edge.GSC28.noEligibleStun.zeroTargets", iS >= 0 ? ctx.Events[iS] : Tail(ctx, ev0));
        R.Ok(hero.Has(KeywordTable.Stun), "edge.GSC28.preStunnedHeroUnchanged", "hero still stunned");
    }

    static void NegDirect(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 40);
        var gsc28 = PlaceReady(ctx, 0, 0, Get(pool, "GSC28"));
        int atk0 = gsc28.Attack, r0 = ctx.RandomNumbersIndex, fired;
        bool c = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, gsc28, "regiment", null, out fired);
        R.Ok(!c && fired == 0 && gsc28.Attack == atk0 && Exec == 0 && Steps == 0 && Buffed == 0 && Stunned == 0 && Declined == 0 && ctx.RandomNumbersIndex == r0, "neg.GSC28.wrongKeyword.falseNoEffect", "claimed=" + c + " fired=" + fired + " " + Counters());

        // 会话498：AM14/regiment、GSC32/ambush 已归独立 v12 lane（正确 keyword 应被 v12 认领，不再是 v3「不认领」负例）；同位置换成同触发仍未认领的 AM31/regiment、GSC15/ambush。
        // 会话503：EC19 已归 v22 atom_ec19_threnodic；原位换成仍未认领的 ecstasy 邻形 EC9（trigger715 未开工），条数/期望不变。
        // 会话507（W3-D2a）：GSC15/ambush 已归新 owner ca100 多模板随机池（StructuredChoice_Ca100MultiTemplate.cs）⇒ 原位换成同触发仍未认领的 GSC5/ambush，条数/期望不变。
        string[] ids = { "AM31", "GSC5", "EC30", "GSC16", "EC9", "SOR8", "BL12" };
        string[] kws = { "regiment", "ambush", "ecstasy", "ambush", "ecstasy", "penitence", "penitence" };
        for (int i = 0; i < ids.Length; i++)
        {
            ResetMine();
            var c2 = Ctx(pool, SeedBase + 41 + i);
            var u = PlaceReady(c2, 0, 0, Get(pool, ids[i]));
            int a0 = u.Attack, rr0 = u.RangedAttack, ar0 = u.Armor, h0 = u.Health; int ri0 = c2.RandomNumbersIndex;
            bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(c2, u, kws[i], null, out fired);
            R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Buffed == 0 && Stunned == 0 && Declined == 0 && Drift == 0
                && u.Attack == a0 && u.RangedAttack == rr0 && u.Armor == ar0 && u.Health == h0 && c2.RandomNumbersIndex == ri0, "neg." + ids[i] + ".notClaimed.noStateChange", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        }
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
            R.Section("POS_SINGLE_ADDSTATS", delegate { PosSingle(R, pool, "AM25", "regiment", 0, 1, 1); PosSingle(R, pool, "EC25", "ecstasy", 2, 0, 2); PosSingle(R, pool, "GSC9", "ambush", 2, 2, 3); });
            R.Section("POS_COMPOSE_GSC28", delegate { PosGsc28(R, pool); });
            R.Section("EDGE", delegate { EdgeGsc28NoEligibleStun(R, pool); });
            R.Section("NEG", delegate { NegDirect(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
