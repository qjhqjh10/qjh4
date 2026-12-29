// B469_DamageHeal_Wave2B_Assert.cs — 会话 469 · B02「伤害与治疗族」波 2b Editor 断言
//
// 覆盖：Core/StructuredAbility_DamageHeal.cs 的 `_structuredDamageHealWave2BRows` **5 行 / 5 卡**：
//   **随机区间伤害** `damageType=5, valueOptions=90, min<max`。原版依据：
//     · `AbilityLogic__GetValueFromCriteria.c` opt90 返回 min；`AbilityLogic__PlayAbility.c:1461-1508` 建一个 DamageInfo → DealMultiDamage；
//     · `CardScript__GetAdjustedDamage.c:23-30`：damageType(+0x1c) ∈ 掩码 `0x1420`（bit 5/10/12）⇒ 每次 `BattleManager.GetRandomInt(min(+0x18), max(+0x20)+1)`
//       ⇒ **每个目标独立掷一次 [min,max] 双闭区间**（不是整表共享一个值）；type5 在 adjusted 里归一成 0。
//   全部真实生产入口：BL15 真 PlayCard→MakeReady→DeclareAttack（Strike）；SAU51/BL53 真 PlayCard 战术；UM28 PlayCard Codex 单位→能量调到1 真打 BL1 归零→CheckCodex；
//   GOF9 真 PlayCard 单位后调真实触发函数 `RuleCore.FireTriggerAtForTest(..., KeywordTable.Mob, …)`（非自然 Mob 事件，只证触发体/目标/掷骰）。
// 随机断言（固定 seed × 8 个独立对局）：不假设具体命中谁/具体点数；逐目标断言各自落在 [min,max]、多目标未裁剪时每个合格目标都被掷一次、
//   跨样本点值集合 ≥2 个不同值（证明是「掷」不是常数）；若整表共享一个值/没掷/旧路双发，点值或总量断言红。
// 本代理只跑 Roslyn typecheck（运行时 0 / 编辑器 0），未运行 Unity/Player；以主对话 batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B469_DamageHeal_Wave2B_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B469_DamageHeal_Wave2B_Assert
{
    const string Tag = "[B469DH2B]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, lane("kw"/"tactic"), keyword, trigger, ca, min, max
    static readonly string[][] Matrix =
    {
        new[] { "BL15",  "kw",     "strike", "580", "10", "3", "5" },
        new[] { "SAU51", "tactic", "",       "0",   "10", "2", "3" },
        new[] { "UM28",  "kw",     "codex",  "145", "10", "1", "2" },
        new[] { "BL53",  "tactic", "",       "0",   "10", "3", "6" },
        new[] { "GOF9",  "kw",     "mob",    "300", "10", "1", "2" },
    };
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "artifice", "backlash", "regiment", "mob", "teleport", "uprising" };
    static readonly int[] AllTriggers = { 0, 80, 120, 145, 300, 301, 560, 580, 680, 690 };
    static readonly int[] Seeds = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + " | " + detail); }
    }

    static void Try(Action a, string section)
    {
        try { a(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }

    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B469W2B_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B469W2B_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static void ResetCounters() { RuleCore.ResetStructuredPilotForTest(); RuleCore.ResetStructuredDamageHealForTest(); }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }

    static UnitState OnBoardAt(PlayerState ps, int slot) { return ps != null && BoardSpec.IsValid(slot) ? ps.Board[slot] : null; }
    static int WarlordHp(BattleContext ctx, int p) { return ctx != null && ctx.Players[p] != null && ctx.Players[p].Warlord != null ? ctx.Players[p].Warlord.Health : -999; }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static void MakeReady(UnitState u) { if (u == null) return; u.Exhausted = false; u.CannotAttackThisTurn = false; u.SummonSickness = false; }
    static CardDef PreyCard(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0); }

    static List<UnitState> EnemyMinions(BattleContext ctx, string tag, int count, int hp)
    {
        int[] order = { 3, 2, 1, 0 };
        var list = new List<UnitState>(count);
        for (int i = 0; i < count && i < order.Length; i++)
        {
            var u = PlaceReady(ctx, 1, order[i], PreyCard("B469W2B_E_" + tag + "_" + i, hp));
            if (u != null) list.Add(u);
        }
        return list;
    }

    static int PlayTacticReal(BattleContext ctx, int p, int handIdx, UnitState chosen)
    {
        int code = RuleCore.PlayCard(ctx, p, handIdx, -1, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    static string JoinInts(List<int> xs) { return "[" + string.Join(",", xs.Select(x => x.ToString()).ToArray()) + "]"; }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear();
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) return;

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { Bl15Strike(pool); }, "BL15");
            Try(delegate { Sau51AllEnemies(pool); }, "SAU51");
            Try(delegate { Um28CodexAllEnemies(pool); }, "UM28");
            Try(delegate { Bl53RandomThree(pool); }, "BL53");
            Try(delegate { Gof9MobRandomOne(pool); }, "GOF9");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            int missing = 0;
            foreach (var r in Matrix) if (!Covered.Contains(r[0])) { missing++; Debug.LogError(Tag + " GAP " + r[0] + " | 真实入口正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        Ok(RuleCore.StructuredDamageHealWave2BCountForTest == Matrix.Length, "data.wave2b.count", "runtime=" + RuleCore.StructuredDamageHealWave2BCountForTest + " matrix=" + Matrix.Length);
        Ok(RuleCore.StructuredDamageHealTotalCountForTest == 43 && RuleCore.StructuredDamageHealAllCountForTest == 38 && RuleCore.StructuredDamageHealWhitelistCountForTest == 21,
           "data.total.count.43", "total=" + RuleCore.StructuredDamageHealTotalCountForTest + " wave1+2a=" + RuleCore.StructuredDamageHealAllCountForTest + " wave1=" + RuleCore.StructuredDamageHealWhitelistCountForTest);
        var ids = RuleCore.StructuredDamageHealWave2BIdsForTest();
        bool same = ids != null && ids.Length == Matrix.Length;
        if (same) foreach (var r in Matrix) same &= ids.Contains(r[0]);
        Ok(same, "data.wave2b.idsMatchMatrix", "n=" + (ids == null ? -1 : ids.Length));

        foreach (var r in Matrix)
        {
            string id = r[0], lane = r[1], kw = r[2]; int trig = int.Parse(r[3]), ca = int.Parse(r[4]), lo = int.Parse(r[5]), hi = int.Parse(r[6]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool truthOk = false; string got = "missing";
            if (t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0]; var d = lg.damage;
                truthOk = a.trigger == trig && lg.chosenAbility == ca && lg.playersAffected == 0 && lg.furtherMultiplier == 0
                          && d != null && d.valueOptions == 90 && d.damageType == 5 && d.minDamage == lo && d.maxDamage == hi && lo < hi;
                got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " dmg=" + (d == null ? "null" : (d.minDamage + "-" + d.maxDamage + " type" + d.damageType + " vo" + d.valueOptions));
            }
            Ok(card != null && t != null && truthOk, "data.truth." + id, got);

            bool okKw = true, okTr = true, okTac = true, oldPilot = false;
            if (card != null)
            {
                foreach (var k in AllKeywords)
                {
                    okKw &= RuleCore.StructuredDamageHealOwnsKeywordForTest(card, k) == (lane == "kw" && string.Equals(k, kw, StringComparison.Ordinal));
                    oldPilot |= RuleCore.StructuredPilotOwnsKeywordForTest(card, k);
                }
                foreach (var n in AllTriggers) okTr &= RuleCore.StructuredDamageHealOwnsTriggerForTest(card, n) == (lane == "kw" && n == trig);
                okTac = RuleCore.StructuredDamageHealOwnsTacticForTest(card) == (lane == "tactic");
            }
            Ok(okKw && okTr && okTac, "data.owner." + id + "." + lane + "." + trig, "keywordOnly=" + okKw + " triggerOnly=" + okTr + " tacticOnly=" + okTac);
            Ok(!oldPilot && !RuleCore.StructuredPilotOwnsTriggerForTest(card, trig), "data.oldPilot.disjoint." + id, "oldPilotKeyword=" + oldPilot);
        }

        // 仍未接管的近邻（不得因本波放宽而误纳）
        //   SW30：type5/vo90 但 traitsFilter=1260 hunt mark（未入表）；BL31 vo202；SOR14 vo204；GOF60 keywordFilter；
        //   BL28/BL3/BL63/BL69 等 type5 行带 sibling(buff)/ability 闸；AM53 type5 vo90 但 maxTargets=2 + cond220 且带 sibling?（不在表）。
        foreach (var id in new[] { "SW30", "BL31", "SOR14", "GOF60", "UM79", "AM53" })
        {
            var c = Get(pool, id);
            bool owned = false;
            if (c != null)
            {
                foreach (var k in AllKeywords) owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
                foreach (var n in new[] { 0, 40, 80, 120, 145, 300, 560, 580, 680, 690 }) owned |= RuleCore.StructuredDamageHealOwnsTriggerForTest(c, n);
                owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(c);
            }
            Ok(c != null && !owned, "gate.rejects." + id, "present=" + (c != null) + " owned=" + owned);
        }
        // 前两波不受影响：抽样 BL15 同族的 BL14(strike heal)、SAU25(artifice)、BL68(rally) 仍归各自表；旧 pilot AM10 不归 B02。
        var bl14 = Get(pool, "BL14"); var sau25 = Get(pool, "SAU25"); var bl68 = Get(pool, "BL68"); var am10 = Get(pool, "AM10");
        Ok(bl14 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(bl14, "strike") && sau25 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(sau25, "artifice")
           && bl68 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(bl68, "rally") && am10 != null && !RuleCore.StructuredDamageHealOwnsKeywordForTest(am10, "rally") && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally"),
           "data.earlierWaves.untouched.oldPilot.untouched");
    }

    // ==================================================================
    //  ① BL15 Master of Executions · Strike：对敌方督军掷 3-5（真 PlayCard + 真 DeclareAttack）
    // ==================================================================
    static void Bl15Strike(List<CardDef> pool)
    {
        var card = Get(pool, "BL15");
        var deltas = new List<int>(); bool allOk = true; string bad = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            ps.Hand.Add(ctx.NewInstance(card));
            int landed = -1;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
            RuleCore.PumpActionQueues(ctx);
            var carrier = OnBoardAt(ps, landed);
            MakeReady(carrier);
            int dhAfterPlay = DhExec;
            var prey = PlaceReady(ctx, 1, 3, PreyCard("B469W2B_PREY_BL15_" + seed, 20));
            int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
            RuleCore.PumpActionQueues(ctx);
            int delta = w1 - WarlordHp(ctx, 1);
            bool ok = code == RuleCodes.OK && rc == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "BL15" && carrier.IsAlive
                      && ps.Energy == 6 && dhAfterPlay == 0 && prey != null && prey.IsAlive && prey.Health == 15
                      && DhExec == 1 && PilotExec == 0 && WarlordHp(ctx, 0) == w0 && delta >= 3 && delta <= 5;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + " rc=" + rc + " dh=" + DhExec + " pilot=" + PilotExec + " prey=" + (prey == null ? -99 : prey.Health) + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1 + " delta=" + delta + ";"; }
            deltas.Add(delta);
        }
        Covered.Add("BL15");
        Ok(allOk && deltas.Count == Seeds.Length, "BL15.strike.type5vo90.everySample.inRange3to5.singleOwner", "deltas=" + JoinInts(deltas) + bad);
        Ok(deltas.Distinct().Count() >= 2, "BL15.strike.type5vo90.rolled.notConstant", "distinct=" + JoinInts(deltas.Distinct().ToList()));
    }

    // ==================================================================
    //  ② SAU51 Scythe Assault（战术）：Deal 2-3 to all enemies —— 每个敌人独立掷
    // ==================================================================
    static void Sau51AllEnemies(List<CardDef> pool)
    {
        var card = Get(pool, "SAU51");
        var observed = new List<int>(); bool allOk = true; string bad = ""; string sampleDetail = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2B_ALLY_SAU51", 10));
            const int HP = 30;
            var minions = EnemyMinions(ctx, "SAU51", 4, HP);     // 5 个目标（敌方督军 + 4 随从）
            ps.Hand.Add(ctx.NewInstance(card));
            int code = PlayTacticReal(ctx, 0, 0, null);
            int dh = DhExec, pilot = PilotExec;
            var deltas = new List<int>(); deltas.Add(w1 - WarlordHp(ctx, 1));
            foreach (var m in minions) deltas.Add(HP - m.Health);
            bool each = deltas.Count == 5;
            foreach (int d in deltas) { if (d < 2 || d > 3) each = false; observed.Add(d); }
            bool ok = code == RuleCodes.OK && ps.Energy == 5 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "SAU51"
                      && dh == 1 && pilot == 0 && ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && each;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + " energy=" + ps.Energy + " dh=" + dh + " pilot=" + pilot + " deltas=" + JoinInts(deltas) + ";"; }
            if (seed == 0) sampleDetail = "seed0 deltas(hero,minions)=" + JoinInts(deltas);
        }
        Covered.Add("SAU51");
        Ok(allOk, "SAU51.tactic.allEnemies.eachTargetRolledIn2to3.singleOnce", sampleDetail + bad);
        observed.Sort();
        Ok(observed.Contains(2) && observed.Contains(3), "SAU51.tactic.rangeObserved.both2and3", "observedDistinct=" + JoinInts(observed.Distinct().ToList()) + " draws=" + observed.Count);
    }

    // ==================================================================
    //  ③ UM28 Redemptor Dreadnought · Codex：Deal 1-2 to all enemies —— 每个敌人独立掷
    // ==================================================================
    static void Um28CodexAllEnemies(List<CardDef> pool)
    {
        var card = Get(pool, "UM28");
        var observed = new List<int>(); bool allOk = true; string bad = ""; string sampleDetail = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2B_ALLY_UM28", 10));
            const int HP = 30;
            var minions = EnemyMinions(ctx, "UM28", 3, HP);     // 4 个目标（敌方督军 + 3 随从）
            ps.Hand.Add(ctx.NewInstance(card));
            int holderSlot = -1;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out holderSlot);
            RuleCore.PumpActionQueues(ctx);
            var holder = OnBoardAt(ps, holderSlot);
            int dhAfterHolder = DhExec;
            ps.Energy = 1;
            ps.Hand.Add(ctx.NewInstance(Get(pool, "BL1")));
            int blSlot = -1;
            int code2 = RuleCore.PlayCard(ctx, 0, 0, 1, out blSlot);
            RuleCore.PumpActionQueues(ctx);
            int dh = DhExec, pilot = PilotExec;
            var deltas = new List<int>(); deltas.Add(w1 - WarlordHp(ctx, 1));
            foreach (var m in minions) deltas.Add(HP - m.Health);
            bool each = deltas.Count == 4;
            foreach (int d in deltas) { if (d < 1 || d > 2) each = false; observed.Add(d); }
            bool ok = code == RuleCodes.OK && code2 == RuleCodes.OK && holder != null && holder.Card != null && holder.Card.Id == "UM28" && holder.IsAlive && ps.Energy == 0
                      && dhAfterHolder == 0 && dh == 1 && pilot == 0 && ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && each;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + "/" + code2 + " energy=" + ps.Energy + " dhAfterHolder=" + dhAfterHolder + " dh=" + dh + " pilot=" + pilot + " deltas=" + JoinInts(deltas) + ";"; }
            if (seed == 0) sampleDetail = "seed0 deltas(hero,minions)=" + JoinInts(deltas);
        }
        Covered.Add("UM28");
        Ok(allOk, "UM28.codex.allEnemies.eachTargetRolledIn1to2.singleOnce", sampleDetail + bad);
        observed.Sort();
        Ok(observed.Contains(1) && observed.Contains(2), "UM28.rangeObserved.both1and2", "observedDistinct=" + JoinInts(observed.Distinct().ToList()) + " draws=" + observed.Count);
    }

    // ==================================================================
    //  ④ BL53 Heldrake Strike（战术）：3-6 to three random enemies —— 选 3 个合格目标，各自独立掷 3-6
    // ==================================================================
    static void Bl53RandomThree(List<CardDef> pool)
    {
        var card = Get(pool, "BL53");
        var observed = new List<int>(); bool allOk = true; string bad = ""; string sampleDetail = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2B_ALLY_BL53", 10));
            const int HP = 30;
            var minions = EnemyMinions(ctx, "BL53", 4, HP);     // 5 候选随机取3
            ps.Hand.Add(ctx.NewInstance(card));
            int code = PlayTacticReal(ctx, 0, 0, null);
            int dh = DhExec, pilot = PilotExec;
            var deltas = new List<int>(); deltas.Add(w1 - WarlordHp(ctx, 1));
            foreach (var m in minions) deltas.Add(HP - m.Health);
            int hits = 0; bool each = true;
            foreach (int d in deltas) { if (d != 0) { hits++; if (d < 3 || d > 6) each = false; observed.Add(d); } }
            bool ok = code == RuleCodes.OK && ps.Energy == 4 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "BL53"
                      && dh == 1 && pilot == 0 && ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && each && hits == 3;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + " energy=" + ps.Energy + " dh=" + dh + " pilot=" + pilot + " hits=" + hits + " deltas=" + JoinInts(deltas) + ";"; }
            if (seed == 0) sampleDetail = "seed0 deltas(hero,minions)=" + JoinInts(deltas);
        }
        Covered.Add("BL53");
        Ok(allOk, "BL53.tactic.randomThree.eachHitRolledIn3to6.exact3hits.singleOnce", sampleDetail + bad);
        observed.Sort();
        Ok(observed.Distinct().Count() >= 2, "BL53.rangeObserved.varied.notConstant", "observedDistinct=" + JoinInts(observed.Distinct().ToList()) + " draws=" + observed.Count);
    }

    // ==================================================================
    //  ⑤ GOF9 Shoota Boy · Mob：1-2 to a random enemy（真 PlayCard 单位后走真实 FireTriggerAt "mob" 入口）
    // ==================================================================
    static void Gof9MobRandomOne(List<CardDef> pool)
    {
        var card = Get(pool, "GOF9");
        var observed = new List<int>(); bool allOk = true; string bad = ""; string sampleDetail = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2B_ALLY_GOF9", 10));
            const int HP = 30;
            var minions = EnemyMinions(ctx, "GOF9", 4, HP);     // 5 候选（cond220 排除将死都合格）随机取1
            ps.Hand.Add(ctx.NewInstance(card));
            int landed = -1;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
            RuleCore.PumpActionQueues(ctx);
            var carrier = OnBoardAt(ps, landed);
            int dhAfterPlay = DhExec;
            bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, KeywordTable.Mob, 0, landed);
            RuleCore.PumpActionQueues(ctx);
            int dh = DhExec, pilot = PilotExec;
            var deltas = new List<int>(); deltas.Add(w1 - WarlordHp(ctx, 1));
            foreach (var m in minions) deltas.Add(HP - m.Health);
            int hits = 0; bool each = true; int total = 0;
            foreach (int d in deltas) { total += d; if (d != 0) { hits++; if (d < 1 || d > 2) each = false; observed.Add(d); } }
            bool ok = code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "GOF9" && carrier.IsAlive && ps.Energy == 7
                      && dhAfterPlay == 0 && fired && dh == 1 && pilot == 0 && ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && each && hits == 1 && (total == 1 || total == 2);
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + " fired=" + fired + " energy=" + ps.Energy + " dhAfterPlay=" + dhAfterPlay + " dh=" + dh + " pilot=" + pilot + " hits=" + hits + " total=" + total + " deltas=" + JoinInts(deltas) + ";"; }
            if (seed == 0) sampleDetail = "seed0 deltas(hero,minions)=" + JoinInts(deltas);
        }
        Covered.Add("GOF9");
        Ok(allOk, "GOF9.mob.randomOne.oneHitRolledIn1to2.singleOnce", sampleDetail + bad);
        Ok(observed.Contains(1) && observed.Contains(2), "GOF9.rangeObserved.both1and2", "observedDistinct=" + JoinInts(observed.Distinct().ToList()) + " draws=" + observed.Count);
    }
}
