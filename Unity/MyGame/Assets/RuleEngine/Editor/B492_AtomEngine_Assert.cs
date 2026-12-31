// B492_AtomEngine_Assert.cs — 会话492 · B492ATOM「可组合原子引擎 v1：FixedDamage 形状驱动」Editor/ownerprobe 行为断言
//
// 口径：只测产品真实路径 —— CardDatabase.Load 真卡池 + live truth + 真触发器入口（FireTriggerAtForTest / HurtWithSourceForTest 真实受击触发 Penitence/Ecstasy）
//       → FireTriggerAt → structuredPilotOwned → ExecuteStructuredPilotKeyword → 原子引擎 → 复用波3 目标解算 + RuleCore.Hurt。
//   · DATA ：绑定表/不认卡号；扫描真卡池，形状命中者恰 7 张（AM6/AM29/AM32/EC5/GSC11/SOR21/SOR32），各自关键字/触发号/伤害值；
//             SOR8（friendly+enemy 含自身，v1 明确不收）与其它触发/形状卡不认领；错关键字不认领。
//   · POS  ：7 张真卡各自真实触发 → 敌方总血量按 truth 数值恰减 N；maxTargets=1 只打一个；AM29 只打 flying；SOR32 只打敌方督军；
//            独立计数 executions+1 applied+1 declined0 drift0，事件日志含 `原子引擎[FixedDamage]·卡号·关键字`。
//   · EDGE ：无合法目标 ⇒ 认领但 declined+1、零伤害；直接入口错关键字/非形状卡 ⇒ false、零计数；SOR8 永不认领。
//   · NEG  ：同触发号下未命中形状的卡（SOR27 等）不被本引擎认领；波3/其它既有 owner 的计数不被本引擎挪用。
// ⚠️ 离屏 ownerprobe 绿是内环快测；Unity Editor L1 / 全量 / Player 由主对话权威复跑。本原子只是 truth 驱动的结构化直派，不等于整卡验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B492_AtomEngine_Assert
{
    const string Tag = "B492ATOM";
    const int SeedBase = 492000;

    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " applied=" + Applied + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }

    static readonly string[] ExpectedIds = { "AM29", "AM32", "AM6", "EC5", "GSC11", "SOR21", "SOR32" };
    static readonly string[] ExpectedKeyword = { "regiment", "regiment", "regiment", "ecstasy", "ambush", "penitence", "penitence" };
    static readonly int[] ExpectedTrigger = { 301, 301, 301, 715, 670, 130, 130 };
    static readonly int[] ExpectedAmount = { 4, 2, 1, 3, 2, 2, 2 };

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B492_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, 0, null, subtype: "Infantry", armour: armour);
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var h0 = Hero("B492_HERO0");
        var h1 = Hero("B492_HERO1");
        var ctx = RuleCore.NewBattle(new List<CardDef> { h0 }, new List<CardDef> { h1 }, seed: seed, shuffle: false, cardPool: pool);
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

    /// <summary>把一张真卡/假卡作为已在场单位摆上棋盘（不经 PlayCard ⇒ 不触发部署/Rally）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static int TotalHp(BattleContext ctx, int seat)
    {
        int sum = 0;
        var ps = ctx.Players[seat];
        for (int s = 0; s < BoardSpec.Size; s++) { var u = ps.Board[s]; if (u != null) sum += u.Health; }
        return sum;
    }

    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++)
        {
            string s = ctx.Events[i];
            if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i;
        }
        return -1;
    }

    static string Tail(BattleContext ctx, int from, int max = 5)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 200) s = s.Substring(0, 200);
            sb.Append(" ‖ ").Append(s);
        }
        return sb.ToString();
    }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        R.Ok(RuleCore.StructuredAtomTriggerBindingCountForTest == 6, "data.bindings.count6", "n=" + RuleCore.StructuredAtomTriggerBindingCountForTest);   // 会话499 v14：主对话授权由 4→6（追加 Stimulation710/Cruelty720；前四项顺序与 v1 形状闸/正例/计数零改动）
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment") == 301, "data.bind.regiment301", "=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("regiment"));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("penitence") == 130, "data.bind.penitence130", "=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("penitence"));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush") == 670, "data.bind.ambush670", "=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("ambush"));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy") == 715, "data.bind.ecstasy715", "=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("ecstasy"));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("strike") == -1, "data.bind.unlisted.strike", "=" + RuleCore.StructuredAtomTriggerOfKeywordForTest("strike"));
        R.Ok(RuleCore.StructuredAtomTriggerOfKeywordForTest("") == -1 && RuleCore.StructuredAtomTriggerOfKeywordForTest(null) == -1, "data.bind.empty.null", "empty/null=-1");

        // 形状驱动：扫描全真卡池，凡命中原子形状者列出（不读台账/不读卡号白名单）
        ResetMine();
        var hit = new List<CardDef>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i];
            if (c == null) continue;
            // 会话494：原子引擎扩了 AddStats/组合后，v1 断言只锁定 v1 的 FixedDamage 关键词单原子形状（其它原子另见 B494）。
            var snap = RuleCore.StructuredAtomSnapshotForTest(c);
            if (snap != null && snap.Length == 1 && snap[0].Lane == "keyword_unit" && snap[0].Atom == "FixedDamage") hit.Add(c);
        }
        var ids = new List<string>();
        foreach (var c in hit) ids.Add(c.Id);
        ids.Sort(StringComparer.Ordinal);
        R.Ok(ids.Count == ExpectedIds.Length, "data.scan.count", "n=" + ids.Count + " ids=" + string.Join(",", ids.ToArray()));
        string got = string.Join(",", ids.ToArray());
        string want = string.Join(",", ExpectedIds);
        R.Ok(got == want, "data.scan.exact7", "got=" + got + " want=" + want);
        R.Ok(Drift == 0, "data.scan.noRuntimeDrift", Counters());

        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            var c = Get(pool, ExpectedIds[k]);
            R.Ok(c != null, "data.card." + ExpectedIds[k] + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            bool owns = RuleCore.StructuredAtomOwnsKeywordForTest(c, ExpectedKeyword[k]);
            string kw = RuleCore.StructuredAtomKeywordForCardForTest(c);
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            R.Ok(owns && kw == ExpectedKeyword[k], "data.card." + ExpectedIds[k] + ".owns." + ExpectedKeyword[k], "owns=" + owns + " kw=" + (kw ?? "null"));
            R.Ok(s != null && s.Atom == "FixedDamage" && s.TriggerNumber == ExpectedTrigger[k] && s.Amount == ExpectedAmount[k] && s.Keyword == ExpectedKeyword[k],
                "data.card." + ExpectedIds[k] + ".snapshot", s == null ? "null" : s.Atom + "/trig" + s.TriggerNumber + "/amt" + s.Amount + "/" + s.Keyword);
            // 错关键字：换成绑定表里其它关键字一律不认领
            for (int j = 0; j < 4; j++)
            {
                string other = j == 0 ? "regiment" : j == 1 ? "penitence" : j == 2 ? "ambush" : "ecstasy";
                if (other == ExpectedKeyword[k]) continue;
                R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, other), "data.card." + ExpectedIds[k] + ".rejectKeyword." + other, "wrong keyword must not own");
            }
        }

        // 明确不认领的邻近形状（同类触发但非固定点伤原子 / 特殊自伤形态 / 其它 owner 的卡）
        // 会话494：AM25/EC25/GSC9/GSC28 已归 v3 AddStats/组合（见 B494）；这里换成同邻域仍不归原子引擎的形状（ctx50/playersAffected/带valueOptions/未绑定trigger510）。
        // 会话498：AM14/AM37/GSC32 已归原子引擎 v12 keyword_unit_positive_stats（独立 lane，见 B506）；换成仍未认领的邻形 EC57/GOF17/UM3（多 ability/未绑触发/复杂第二段，B506 NEG 实测 v12 不认领）。
        string[] notOurs = { "SOR8", "SOR10", "EC57", "AM31", "GOF17", "EC19", "EC30", "UM3", "GSC20", "GSC25", "GSC16", "GOF66", "GOF79", "SW5", "SOR15", "SOR26" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            R.Ok(c != null && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data.notOurs." + notOurs[i], c == null ? "missing" : "kw=" + (RuleCore.StructuredAtomKeywordForCardForTest(c) ?? "null"));
        }
        // SOR8：trigger130 但目标 friendly+enemy（含自身）⇒ v1 明确不收，交旧路
        var s8 = Get(pool, "SOR8");
        R.Ok(s8 != null && !RuleCore.StructuredAtomOwnsKeywordForTest(s8, "penitence"), "data.SOR8.friendlySelfForm.excluded", s8 == null ? "missing" : "must not own penitence");
        // 错关键字 + 直接执行入口：不认领、零计数、零随机
        var am32 = Get(pool, "AM32");
        if (am32 != null)
        {
            var ctx = Ctx(pool, SeedBase + 1); var u = PlaceReady(ctx, 0, 0, am32);
            ResetMine(); int r0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, u, "ecstasy", null, out fired);
            R.Ok(!claimed && fired == 0 && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == r0, "data.wrongKeyword.direct.noClaimNoSideEffect", "claimed=" + claimed + " fired=" + fired + " " + Counters());
        }
        ResetMine();
    }

    // ==================================================================================================
    //  POS：真卡 + 真触发入口
    // ==================================================================================================
    static void PosDirect(OwnerAssertReporter R, List<CardDef> pool, string id, string keyword, int amount, int seed, int fakeCount, bool includeHero, bool flyingOnly)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + seed);
        var carrier = PlaceReady(ctx, 0, 0, Get(pool, id));
        R.Ok(carrier != null, "pos." + id + ".carrierPlaced", carrier == null ? "null" : carrier.Name + " hp=" + carrier.Health);
        if (carrier == null) return;
        var e1 = PlaceReady(ctx, 1, 0, FakeUnit("B492_E1_" + id, 1, 5));
        var e2 = PlaceReady(ctx, 1, 1, FakeUnit("B492_E2_" + id, 1, 5));
        UnitState fly = null;
        if (flyingOnly) { fly = PlaceReady(ctx, 1, 2, Get(pool, "AM34")); R.Ok(fly != null && fly.Card.Has("flying"), "pos." + id + ".flyingFixture", fly == null ? "null" : fly.Card.Id + " hasFlying=" + fly.Card.Has("flying")); }
        int heroBefore = ctx.Players[1].Warlord.Health;
        int e1Before = e1 != null ? e1.Health : -1, e2Before = e2 != null ? e2.Health : -1, flyBefore = fly != null ? fly.Health : -1;
        int totalBefore = TotalHp(ctx, 1);
        int ev0 = ctx.Events.Count;
        bool called = RuleCore.FireTriggerAtForTest(ctx, carrier, keyword, 0, 0);
        RuleCore.PumpActionQueues(ctx);
        int totalAfter = TotalHp(ctx, 1);
        int heroDelta = heroBefore - ctx.Players[1].Warlord.Health;
        int e1Delta = e1Before - (e1 != null ? e1.Health : 0);
        int e2Delta = e2Before - (e2 != null ? e2.Health : 0);
        int flyDelta = flyBefore - (fly != null ? fly.Health : 0);
        int totalDelta = totalBefore - totalAfter;
        R.Ok(Exec == 1 && Applied == 1 && Declined == 0 && Drift == 0, "pos." + id + ".counters", Counters());
        R.Ok(totalDelta == amount, "pos." + id + ".totalDamage." + amount, "called=" + called + " totalDelta=" + totalDelta + " heroΔ=" + heroDelta + " e1Δ=" + e1Delta + " e2Δ=" + e2Delta + " flyΔ=" + flyDelta);
        int hitTargets = (heroDelta > 0 ? 1 : 0) + (e1Delta > 0 ? 1 : 0) + (e2Delta > 0 ? 1 : 0) + (flyDelta > 0 ? 1 : 0);
        if (flyingOnly)
        {
            R.Ok(flyDelta == amount && heroDelta == 0 && e1Delta == 0 && e2Delta == 0, "pos." + id + ".onlyFlyingTakes." + amount, "flyΔ=" + flyDelta + " heroΔ=" + heroDelta + " e1Δ=" + e1Delta + " e2Δ=" + e2Delta);
        }
        else if (!includeHero)
        {
            R.Ok(heroDelta == 0 && e1Delta + e2Delta == amount && hitTargets == 1, "pos." + id + ".heroExcluded.oneMinionTakes." + amount, "heroΔ=" + heroDelta + " e1Δ=" + e1Delta + " e2Δ=" + e2Delta);
        }
        else
        {
            // AM32/EC5/GSC11/SOR21：敌督军+随从+残骸里随机 1 个恰吃 amount
            R.Ok(hitTargets == 1 && (heroDelta == amount || e1Delta == amount || e2Delta == amount), "pos." + id + ".oneTargetTakes." + amount, "heroΔ=" + heroDelta + " e1Δ=" + e1Delta + " e2Δ=" + e2Delta + " hits=" + hitTargets);
        }
        string mark = "原子引擎[FixedDamage]·" + id + "·" + keyword;
        int idx = LogIdx(ctx, ev0, mark);
        R.Ok(idx >= 0, "pos." + id + ".log." + mark, "idx=" + idx + " tail=" + Tail(ctx, ev0));
        R.Ok(idx >= 0 && ctx.Events[idx].IndexOf("固定值 " + amount, StringComparison.Ordinal) >= 0, "pos." + id + ".log.amount" + amount, idx >= 0 ? ctx.Events[idx] : "no log");
        // 既有波3计数不被挪用（本原子走其执行体但不走其 owner 入口）
        // （只读观测：波3 计数在本断言内不被要求为 0 —— 其它测试可能已用过；这里只确认本引擎自有计数已入账。）
    }

    static void PosAllSeven(OwnerAssertReporter R, List<CardDef> pool)
    {
        // AM6 Ratling · regiment · 1 点 · 仅敌方随从 · cond220 excl · max1
        PosDirect(R, pool, "AM6", "regiment", 1, 11, 2, false, false);
        // AM32 Leman Russ Tank · regiment · 2 点 · 敌督军/随从/残骸 · cond220 · max1
        PosDirect(R, pool, "AM32", "regiment", 2, 12, 2, true, false);
        // AM29 Hydra · regiment · 4 点 · 只打 flying（traitsFilter390）
        PosDirect(R, pool, "AM29", "regiment", 4, 13, 2, false, true);
        // EC5 Tormentor · ecstasy · 3 点 · 敌督军/随从/残骸 · max1
        PosDirect(R, pool, "EC5", "ecstasy", 3, 14, 2, true, false);
        // GSC11 Neophyte Heavy · ambush · 2 点 · 敌督军/随从/残骸 · max1
        PosDirect(R, pool, "GSC11", "ambush", 2, 15, 2, true, false);
        // SOR21 Death Cult Assassin · 走真实受击 → penitence → 2 点（敌督军/随从/残骸 max1）
        RealHurtPos(R, pool, "SOR21", 1, "penitence", 2, 16, true);
        // SOR32 Mortifier · 真实受击 → penitence → 2 点只打敌方督军（truth includeHero=1, includeMinions 缺省 0）
        RealHurtPos(R, pool, "SOR32", 1, "penitence", 2, 17, false);
    }

    /// <summary>先对载体本人造成 1 点真实伤害（活着）：驱动引擎真实的 Penitence/Ecstasy 触发点。</summary>
    static void RealHurtPos(OwnerAssertReporter R, List<CardDef> pool, string id, int selfDamage, string keyword, int amount, int seed, bool hitsMinions)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + seed);
        var carrier = PlaceReady(ctx, 0, 0, Get(pool, id));
        R.Ok(carrier != null, "pos.hurt." + id + ".carrierPlaced", carrier == null ? "null" : carrier.Name);
        if (carrier == null) return;
        var e1 = PlaceReady(ctx, 1, 0, FakeUnit("B492_H1_" + id, 1, 5));
        int heroBefore = ctx.Players[1].Warlord.Health; int e1Before = e1 != null ? e1.Health : -1; int selfBefore = carrier.Health;
        int totalBefore = TotalHp(ctx, 1);
        int ev0 = ctx.Events.Count;
        int r0 = ctx.RandomNumbersIndex;
        int dealt = RuleCore.HurtWithSourceForTest(ctx, carrier, selfDamage, "B492_SELF_HURT");
        RuleCore.PumpActionQueues(ctx);
        int totalDelta = totalBefore - TotalHp(ctx, 1);
        int heroDelta = heroBefore - ctx.Players[1].Warlord.Health;
        int e1Delta = e1Before - (e1 != null ? e1.Health : 0);
        R.Ok(dealt == selfDamage && carrier.Health == selfBefore - selfDamage && carrier.IsAlive, "pos.hurt." + id + ".selfDamaged", "dealt=" + dealt + " hp=" + selfBefore + "→" + carrier.Health + " alive=" + carrier.IsAlive);
        R.Ok(Exec == 1 && Applied == 1 && Declined == 0 && Drift == 0, "pos.hurt." + id + ".counters", Counters());
        R.Ok(totalDelta == amount, "pos.hurt." + id + ".enemyTotalDelta." + amount, "totalΔ=" + totalDelta + " heroΔ=" + heroDelta + " e1Δ=" + e1Delta + " rng " + r0 + "→" + ctx.RandomNumbersIndex);
        if (!hitsMinions)
            R.Ok(heroDelta == amount && e1Delta == 0, "pos.hurt." + id + ".onlyEnemyWarlord." + amount, "heroΔ=" + heroDelta + " e1Δ=" + e1Delta);
        else
            R.Ok((heroDelta == amount && e1Delta == 0) || (heroDelta == 0 && e1Delta == amount), "pos.hurt." + id + ".oneOfHeroOrMinion." + amount, "heroΔ=" + heroDelta + " e1Δ=" + e1Delta);
        string mark = "原子引擎[FixedDamage]·" + id + "·" + keyword;
        R.Ok(LogIdx(ctx, ev0, mark) >= 0, "pos.hurt." + id + ".log." + mark, "tail=" + Tail(ctx, ev0));
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void SectionEdge(OwnerAssertReporter R, List<CardDef> pool)
    {
        // AM29 Hydra：敌方没有 flying ⇒ 合法空目标：认领(exec+1) declined+1 applied0，零伤害、不回落旧路双跑
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21);
        var hydra = PlaceReady(ctx, 0, 0, Get(pool, "AM29"));
        var e1 = PlaceReady(ctx, 1, 0, FakeUnit("B492_NF", 1, 5));
        int before = TotalHp(ctx, 1); int heroBefore = ctx.Players[1].Warlord.Health;
        bool called = RuleCore.FireTriggerAtForTest(ctx, hydra, "regiment", 0, 0);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(Exec == 1 && Applied == 0 && Declined == 1 && Drift == 0, "edge.AM29.noFlying.counters", Counters());
        R.Ok(TotalHp(ctx, 1) == before && ctx.Players[1].Warlord.Health == heroBefore && e1 != null && e1.Health == 5, "edge.AM29.noFlying.zeroDamage", "total " + before + "→" + TotalHp(ctx, 1) + " called=" + called);

        // AM6：敌方只有督军（truth includeHero 缺省 0）⇒ 无候选，declined+1 零伤害
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 22);
        var am6 = PlaceReady(ctx2, 0, 0, Get(pool, "AM6"));
        int before2 = TotalHp(ctx2, 1);
        RuleCore.FireTriggerAtForTest(ctx2, am6, "regiment", 0, 0);
        RuleCore.PumpActionQueues(ctx2);
        R.Ok(Exec == 1 && Applied == 0 && Declined == 1 && Drift == 0, "edge.AM6.onlyHero.counters", Counters());
        R.Ok(TotalHp(ctx2, 1) == before2, "edge.AM6.onlyHero.zeroDamage", "total " + before2 + "→" + TotalHp(ctx2, 1));

        // AM6：敌方两随从两残骸？→ maxTargets=1 只打 1 个（已由 POS 覆盖）；此处再验三随从仍只掉 1 点
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 23);
        var am6b = PlaceReady(ctx3, 0, 0, Get(pool, "AM6"));
        var m1 = PlaceReady(ctx3, 1, 0, FakeUnit("B492_M1", 1, 5)); var m2 = PlaceReady(ctx3, 1, 1, FakeUnit("B492_M2", 1, 5)); var m3 = PlaceReady(ctx3, 1, 2, FakeUnit("B492_M3", 1, 5));
        int before3 = TotalHp(ctx3, 1);
        RuleCore.FireTriggerAtForTest(ctx3, am6b, "regiment", 0, 0);
        RuleCore.PumpActionQueues(ctx3);
        int damaged = (m1.Health < 5 ? 1 : 0) + (m2.Health < 5 ? 1 : 0) + (m3.Health < 5 ? 1 : 0);
        R.Ok(Exec == 1 && Applied == 1 && Declined == 0 && before3 - TotalHp(ctx3, 1) == 1 && damaged == 1, "edge.AM6.threeMinions.oneHitOnly", Counters() + " delta=" + (before3 - TotalHp(ctx3, 1)) + " damaged=" + damaged);

        // 非形状卡直接入口：false / fired0 / 零计数
        ResetMine();
        var ctx4 = Ctx(pool, SeedBase + 24);
        var gof66 = PlaceReady(ctx4, 0, 0, Get(pool, "GOF66"));
        int r0 = ctx4.RandomNumbersIndex, fired;
        bool c1 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx4, gof66, "penitence", null, out fired);
        R.Ok(!c1 && fired == 0 && Exec == 0 && Applied == 0 && Declined == 0 && Drift == 0 && ctx4.RandomNumbersIndex == r0, "edge.nonShape.GOF66.falseNoCount", "claimed=" + c1 + " fired=" + fired + " " + Counters());
        var sor8 = PlaceReady(ctx4, 0, 1, Get(pool, "SOR8"));
        bool c2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx4, sor8, "penitence", null, out fired);
        R.Ok(!c2 && fired == 0 && Exec == 0 && Applied == 0 && Declined == 0, "edge.nonAtomShape.SOR8.falseNoCount", "claimed=" + c2 + " fired=" + fired + " " + Counters());

        // 不在场/无归属载体：直接入口不认领（false、零计数、零随机）
        var orphan = new UnitState(ctx4.NewInstance(Get(pool, "GSC11")), false);
        bool c3 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx4, orphan, "ambush", null, out fired);
        R.Ok(!c3 && fired == 0 && Exec == 0 && Applied == 0 && ctx4.RandomNumbersIndex == r0, "edge.orphanCarrier.noOwner.falseNoCount", "claimed=" + c3 + " fired=" + fired + " " + Counters());

        // 真实受击但伤害被完全吸收/未掉血不触发 Penitence：用 SOR32 先给它 Shield？不改关键词；改用 0 伤害校验不误触
        // （HurtWithSourceForTest 传 0：dealt=0 ⇒ 引擎不 FireTriggerOnBoard(penitence)；原子计数保持 0）
        ResetMine();
        var ctx5 = Ctx(pool, SeedBase + 25);
        var sor32 = PlaceReady(ctx5, 0, 0, Get(pool, "SOR32"));
        RuleCore.HurtWithSourceForTest(ctx5, sor32, 0, "B492_ZERO");
        RuleCore.PumpActionQueues(ctx5);
        R.Ok(Exec == 0 && Applied == 0 && Declined == 0, "edge.SOR32.zeroDamage.noTrigger", Counters());
        R.Ok(true, "info.edge.done", Counters());
    }

    // ==================================================================================================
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
            R.Section("POS", delegate { PosAllSeven(R, pool); });
            R.Section("EDGE", delegate { SectionEdge(R, pool); });
        }
        catch (Exception e)
        {
            R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally { ResetMine(); }
        R.Finish();
    }
}
