// B473_DamageHeal_Wave3_Assert.cs — 会话 473 · B02「伤害与治疗族」波 3 Editor 断言
//
// 覆盖：Core/StructuredAbility_DamageHealWave3.cs 的 `_structuredDamageHealWave3Rows` **10 行 / 10 卡**：
//   BL42(战术·ta0 any) · AM53(战术·type5/vo90 逐目标掷 + 随机取2 + cond220 排除将死) · DA24(Slay·最高攻取1) · GOF60(Rally·keywordFilter=10 Vehicle 随机取1)
//   · SAU73(Artifice·ta240 最低血 GetLowestHealthUnit) · UM72(Codex·最高攻取1 含残骸但残骸排后) · UM79(Codex·cond244 有护甲 随机取1)
//   · SW30(Rally·traitsFilter=1260 Hunt Mark 全部，type5/vo90 逐目标掷) · BL31(Strike·vo202 Σ己方非残骸随从 markOfChaos) · SOR14(Rally·ta30 点定，vo204 施放方 Faith)
// 未纳：AM67（truth trigger=40 TurnEnd，走 at-turn 文本 job 旧路，不在本波三个结构化入口 → 只做负向 owner 断言）。
//
// 真实入口：BL42/AM53 真 PlayCard 战术；DA24 真 PlayCard→DeclareAttack 击杀→Slay；GOF60/SW30/SOR14 真 PlayCard 单位→Rally(ThisCardPlayed)；
//   SAU73 真 PlayCard 单位后真打 Artifice 战术 UM32；UM72/UM79 真 PlayCard 单位后能量调 1 真打 BL1 归零→Codex；BL31 真 PlayCard→MakeReady→真 DeclareAttack→Strike。
// 随机断言（固定 seed × 16 个独立对局）：不假设具体命中谁/点数；逐样本断言落在区间、命中个数、侧别/筛选、点值集合 ≥2 个不同值（证明真掷/真随机）。
// 本代理只跑 Roslyn typecheck（worktree 覆盖源 · 运行时 0 / 编辑器 0），未运行 Unity/Player；以主对话 batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B473_DamageHeal_Wave3_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B473_DamageHeal_Wave3_Assert
{
    const string Tag = "[B473DH3]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, lane("kw"/"tactic"), keyword, trigger, ca, shape
    static readonly string[][] Matrix =
    {
        new[] { "BL42",  "tactic", "",          "0",   "10", "fixed2_allUnits_taAny" },
        new[] { "AM53",  "tactic", "",          "0",   "10", "roll3-5_twoRandomEnemies" },
        new[] { "DA24",  "kw",     "slay",      "120", "10", "fixed3_highestAttack" },
        new[] { "GOF60", "kw",     "rally",     "0",   "10", "fixed4_randomVehicle" },
        new[] { "SAU73", "kw",     "artifice",  "560", "10", "fixed3_lowestHealth" },
        new[] { "UM72",  "kw",     "codex",     "145", "10", "fixed3_highestAttack_remnantLast" },
        new[] { "UM79",  "kw",     "codex",     "145", "10", "fixed4_randomArmoured" },
        new[] { "SW30",  "kw",     "rally",     "0",   "10", "roll2-3_allHuntMark" },
        new[] { "BL31",  "kw",     "strike",    "580", "10", "vo202_ownMarkOfChaosSum" },
        new[] { "SOR14", "kw",     "rally",     "0",   "10", "vo204_faith" },
    };
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "artifice", "backlash", "regiment", "mob", "teleport", "uprising" };
    static readonly int[] AllTriggers = { 0, 40, 80, 120, 145, 300, 301, 560, 580, 680, 690 };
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
        var d0 = new List<CardDef> { new CardDef("B473W3_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B473W3_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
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
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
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
    static CardDef FoeCard(string id, int atk, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, 0); }

    static int PlayTacticReal(BattleContext ctx, int p, int handIdx, UnitState chosen)
    {
        int code = RuleCore.PlayCard(ctx, p, handIdx, -1, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    static int Loss(UnitState u, int hp0) { return u == null ? -999 : hp0 - u.Health; }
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
            Try(delegate { Bl42AllUnits(pool); }, "BL42");
            Try(delegate { Am53RandomTwo(pool); }, "AM53");
            Try(delegate { Da24SlayHighestAttack(pool); }, "DA24");
            Try(delegate { Gof60RandomVehicle(pool); }, "GOF60");
            Try(delegate { Sau73LowestHealth(pool); }, "SAU73");
            Try(delegate { Um72CodexHighestAttack(pool); }, "UM72");
            Try(delegate { Um79CodexRandomArmoured(pool); }, "UM79");
            Try(delegate { Sw30HuntMarkAll(pool); }, "SW30");
            Try(delegate { Bl31StrikeMarks(pool); }, "BL31");
            Try(delegate { Sor14Faith(pool); }, "SOR14");
            Try(delegate { GateNegatives(pool); }, "NEG");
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
    //  DATA：表长/ids/truth/owner 单通道/旧波次不受影响
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        Ok(RuleCore.StructuredDamageHealWave3CountForTest == Matrix.Length, "data.wave3.count", "runtime=" + RuleCore.StructuredDamageHealWave3CountForTest + " matrix=" + Matrix.Length);
        Ok(RuleCore.StructuredDamageHealOverallCountForTest == 53 && RuleCore.StructuredDamageHealTotalCountForTest == 43 && RuleCore.StructuredDamageHealAllCountForTest == 38 && RuleCore.StructuredDamageHealWhitelistCountForTest == 21,
           "data.total.count.53.old43.old38.old21", "overall=" + RuleCore.StructuredDamageHealOverallCountForTest + " oldTotal=" + RuleCore.StructuredDamageHealTotalCountForTest + " oldWave1+2a=" + RuleCore.StructuredDamageHealAllCountForTest + " oldWave1=" + RuleCore.StructuredDamageHealWhitelistCountForTest);
        var ids = RuleCore.StructuredDamageHealWave3IdsForTest();
        bool same = ids != null && ids.Length == Matrix.Length && ids.Distinct().Count() == ids.Length;
        if (same) foreach (var r in Matrix) same &= ids.Contains(r[0]);
        Ok(same, "data.wave3.idsMatchMatrix.unique", "n=" + (ids == null ? -1 : ids.Length));

        foreach (var r in Matrix)
        {
            string id = r[0], lane = r[1], kw = r[2]; int trig = int.Parse(r[3]), ca = int.Parse(r[4]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool truthOk = false; string got = "missing";
            if (t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0]; var d = lg.damage;
                truthOk = a.trigger == trig && lg.chosenAbility == ca && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && d != null;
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

        // 旧波次不受影响：波1/2a/2b 抽样仍归旧三表（不是波3）
        ResetCounters();
        foreach (var id in new[] { "BL15", "SAU25", "BL68", "UM23", "AM57", "SAU42" })
        {
            var c = Get(pool, id);
            bool owned = false;
            if (c != null)
            {
                foreach (var k in AllKeywords) owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
                owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(c);
            }
            Ok(c != null && owned, "data.earlierWaves.stillOwned." + id, "owned=" + owned);
        }
        var am10 = Get(pool, "AM10");
        Ok(am10 != null && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally") && !RuleCore.StructuredDamageHealOwnsKeywordForTest(am10, "rally"), "data.oldPilot15.untouched.AM10", "oldPilotOwns=" + (am10 != null && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally")));
        Ok(W3Exec == 0 && DhExec == 0, "data.ownershipChecks.didNotExecute", "w3=" + W3Exec + " dh=" + DhExec);
    }

    // ==================================================================
    //  ① BL42 Traitors' Hate（战术）：Deal 2 damage to all units —— truth ta=any(0) → 双方全部单位（含督军/残骸）
    // ==================================================================
    static void Bl42AllUnits(List<CardDef> pool)
    {
        var card = Get(pool, "BL42");
        ResetCounters();
        var ctx = Ctx(pool, seed: 11); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var own1 = PlaceReady(ctx, 0, 2, PreyCard("B473_BL42_OWN", 10));
        var ownRem = PlaceReady(ctx, 0, 1, PreyCard("B473_BL42_OWNREM", 10)); ownRem.IsRemnant = true;
        var foe1 = PlaceReady(ctx, 1, 3, PreyCard("B473_BL42_FOE1", 10));
        var foeRem = PlaceReady(ctx, 1, 2, PreyCard("B473_BL42_FOEREM", 10)); foeRem.IsRemnant = true;
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add("BL42");
        bool ok = card != null && code == RuleCodes.OK && ps.Energy == 8 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "BL42"
                  && W3Exec == 1 && DhExec == 0 && PilotExec == 0;
        Ok(ok, "BL42.tactic.real.PlayCard.OK.singleOwnerOnce", "code=" + code + " energy=" + ps.Energy + " discard=" + ps.Discard.Count + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec);
        Ok(WarlordHp(ctx, 0) == w0 - 2 && WarlordHp(ctx, 1) == w1 - 2
           && Loss(own1, 10) == 2 && Loss(ownRem, 10) == 2 && Loss(foe1, 10) == 2 && Loss(foeRem, 10) == 2,
           "BL42.taAny.allUnitsBothSides.inclHeroesAndRemnants.took2",
           "ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/" + w1 + " own1=" + Loss(own1, 10) + " ownRem=" + Loss(ownRem, 10) + " foe1=" + Loss(foe1, 10) + " foeRem=" + Loss(foeRem, 10));
    }

    // ==================================================================
    //  ② AM53 Artillery Strike（战术）：Deal 3-5 damage to two random enemies —— 选 2 个，各自独立掷 [3,5]
    // ==================================================================
    static void Am53RandomTwo(List<CardDef> pool)
    {
        var card = Get(pool, "AM53");
        var observed = new List<int>(); bool allOk = true; string bad = ""; string sampleDetail = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B473_AM53_ALLY", 10));
            const int HP = 30, REMHP = 12;
            var minions = new List<UnitState>();
            int[] slots = { 3, 2, 1, 0 };
            for (int i = 0; i < 4; i++) { var m = PlaceReady(ctx, 1, slots[i], PreyCard("B473_AM53_E" + i, HP)); if (m != null) minions.Add(m); }
            var rem = PlaceReady(ctx, 1, 5, PreyCard("B473_AM53_REM", REMHP)); if (rem != null) rem.IsRemnant = true;
            ps.Hand.Add(ctx.NewInstance(card));
            int code = PlayTacticReal(ctx, 0, 0, null);
            var deltas = new List<int>(); deltas.Add(Loss(ctx.Players[1].Warlord, w1));
            foreach (var m in minions) deltas.Add(Loss(m, HP));
            if (rem != null) deltas.Add(Loss(rem, REMHP));
            int hits = 0; bool each = true; int total = 0;
            foreach (int d in deltas)
            {
                if (d != 0) { hits++; total += d; if (d < 3 || d > 5) each = false; observed.Add(d); }
            }
            bool ok = card != null && code == RuleCodes.OK && ps.Energy == 6 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "AM53"
                      && W3Exec == 1 && DhExec == 0 && PilotExec == 0 && ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && each && hits == 2 && total >= 6 && total <= 10;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + " energy=" + ps.Energy + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec + " hits=" + hits + " total=" + total + " deltas=" + JoinInts(deltas) + ";"; }
            if (seed == 0) sampleDetail = "seed0 deltas(hero,minions,rem)=" + JoinInts(deltas);
        }
        Covered.Add("AM53");
        Ok(allOk, "AM53.tactic.randomTwo.eachHitRolledIn3to5.exact2hits.singleOwnerOnce", sampleDetail + bad);
        observed.Sort();
        Ok(observed.Distinct().Count() >= 2, "AM53.rangeObserved.varied.notConstant", "observedDistinct=" + JoinInts(observed.Distinct().ToList()) + " draws=" + observed.Count);
    }

    // ==================================================================
    //  ③ DA24 Company Champion · Slay：Deal 3 damage to the enemy with highest Attack —— 真近战击杀触发；并列取先进场（PlayOrder）
    // ==================================================================
    static void Da24SlayHighestAttack(List<CardDef> pool)
    {
        var card = Get(pool, "DA24");
        ResetCounters();
        var ctx = Ctx(pool, seed: 123); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        // A 先进场（PlayOrder 小）但格号大；B 后进场（PlayOrder 大）但格号小。同为 7 攻 ⇒ 原版稳定排序取池序在前的 A。
        var a = PlaceReady(ctx, 1, 3, FoeCard("B473_DA24_A", 7, 10));
        var b = PlaceReady(ctx, 1, 1, FoeCard("B473_DA24_B", 7, 10));
        var c = PlaceReady(ctx, 1, 2, FoeCard("B473_DA24_C", 5, 10));
        var prey = PlaceReady(ctx, 1, 0, PreyCard("B473_DA24_PREY", 3));       // DA24 攻 5：真打 3 血靶子 → 击杀 → Slay
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        int w3AfterPlay = W3Exec;
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 0);
        RuleCore.PumpActionQueues(ctx);
        Covered.Add("DA24");
        Ok(card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "DA24" && carrier.IsAlive && ps.Energy == 5 && w3AfterPlay == 0,
           "DA24.slay.real.PlayCard.OK.noTriggerYet", "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " w3AfterPlay=" + w3AfterPlay);
        Ok(rc == RuleCodes.OK && prey != null && !prey.IsAlive && !ReferenceEquals(OnBoardAt(os, 0), prey),
           "DA24.slay.real.DeclareAttack.kill.happened", "rc=" + rc + " preyAlive=" + (prey != null && prey.IsAlive) + " preyHealth=" + (prey == null ? -99 : prey.Health));
        Ok(W3Exec == 1 && DhExec == 0 && PilotExec == 0, "DA24.slay.structured.once", "w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec);
        Ok(Loss(a, 10) == 3 && Loss(b, 10) == 0 && Loss(c, 10) == 0 && WarlordHp(ctx, 1) == w1,
           "DA24.slay.highestAttack.winnerA.tieBrokenByPlayOrder.notBySlot",
           "A(slot3,earlier,atk7)=" + Loss(a, 10) + " B(slot1,later,atk7)=" + Loss(b, 10) + " C(atk5)=" + Loss(c, 10) + " oppW=" + WarlordHp(ctx, 1) + "/" + w1);
        Ok(WarlordHp(ctx, 0) == w0 && carrier != null && carrier.IsAlive && carrier.Health == carrier.MaxHealth,
           "DA24.slay.ownSide.untouched", "ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " carrier=" + (carrier == null ? -99 : carrier.Health) + "/" + (carrier == null ? -99 : carrier.MaxHealth));
    }

    // ==================================================================
    //  ④ GOF60 Tankbusta · Rally：Deal 4 damage to a random enemy Vehicle —— keywordFilter=10 Vehicle；非载具/督军不得中
    // ==================================================================
    static void Gof60RandomVehicle(List<CardDef> pool)
    {
        var card = Get(pool, "GOF60");
        var vehIds = new[] { "ASH32", "BL72", "AM26" };       // 真卡池载具（KeywordId=10）；直接 PlaceReady，不经打出触发
        var nonIds = new[] { "BL26", "BL2" };                 // 真卡池非载具
        bool defsOk = true; string defsDetail = "";
        foreach (var id in vehIds) { var d = Get(pool, id); if (d == null || d.KeywordId != 10) { defsOk = false; defsDetail += " veh:" + id + "=" + (d == null ? "null" : d.KeywordId.ToString()); } }
        foreach (var id in nonIds) { var d = Get(pool, id); if (d == null || d.KeywordId == 10) { defsOk = false; defsDetail += " non:" + id + "=" + (d == null ? "null" : d.KeywordId.ToString()); } }
        Ok(defsOk, "GOF60.fixture.realPoolVehicleKeywordId10", defsDetail);

        var chosenIds = new HashSet<string>(StringComparer.Ordinal); bool allOk = true; string bad = ""; string sample = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var veh = new List<UnitState>(); var vehHp = new List<int>();
            int[] vslots = { 3, 2, 1 };
            for (int i = 0; i < vehIds.Length; i++)
            {
                var d = Get(pool, vehIds[i]); if (d == null || ps.Board == null) continue;
                var u = PlaceReady(ctx, 1, vslots[i], d); if (u != null) { veh.Add(u); vehHp.Add(u.Health); }
            }
            var non = new List<UnitState>(); var nonHp = new List<int>(); int[] nslots = { 0, 5 };
            for (int i = 0; i < nonIds.Length; i++)
            {
                var d = Get(pool, nonIds[i]); if (d == null) continue;
                var u = PlaceReady(ctx, 1, nslots[i], d); if (u != null) { non.Add(u); nonHp.Add(u.Health); }
            }
            int ownHp0 = WarlordHp(ctx, 0);
            ps.Hand.Add(ctx.NewInstance(card));
            int landed = -1;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
            RuleCore.PumpActionQueues(ctx);
            var carrier = OnBoardAt(ps, landed);
            int hits = 0; bool shapeOk = true; string pick = "none";
            for (int i = 0; i < veh.Count; i++)
            {
                int d = Loss(veh[i], vehHp[i]);
                if (d != 0 && d != 4) shapeOk = false;
                if (d == 4) { hits++; pick = veh[i].Card != null ? veh[i].Card.Id : "?"; chosenIds.Add(pick); }
            }
            int nonLoss = 0; for (int i = 0; i < non.Count; i++) nonLoss += Loss(non[i], nonHp[i]);
            bool ok = card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "GOF60" && carrier.IsAlive && ps.Energy == 4
                      && W3Exec == 1 && DhExec == 0 && PilotExec == 0 && shapeOk && hits == 1 && nonLoss == 0 && WarlordHp(ctx, 1) == w1 && WarlordHp(ctx, 0) == ownHp0 && veh.Count == vehIds.Length && non.Count == nonIds.Length;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + " energy=" + ps.Energy + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec + " hits=" + hits + " nonLoss=" + nonLoss + " oppW=" + WarlordHp(ctx, 1) + "/" + w1 + " shapeOk=" + shapeOk + " veh=" + veh.Count + " non=" + non.Count + ";"; }
            if (seed == 0) sample = "seed0 pick=" + pick + " hits=" + hits;
        }
        Covered.Add("GOF60");
        Ok(allOk, "GOF60.rally.randomVehicle.onlyVehicleTook4.exact1hit.heroAndNonVehicleUntouched.singleOwnerOnce", sample + bad);
        Ok(chosenIds.Count >= 2, "GOF60.random.variedAcrossSeeds", "distinctChosen=" + string.Join(",", chosenIds.ToArray()));

        // 负例：敌方场上没有 Vehicle（只有非载具 + 督军）⇒ Rally 走结构化但 0 命中、无伤害
        ResetCounters();
        var c2 = Ctx(pool, seed: 3); var p2 = c2.Players[0]; var o2 = c2.Players[1];
        int w1b = WarlordHp(c2, 1);
        var n1 = PlaceReady(c2, 1, 3, Get(pool, "BL26")); var n2 = PlaceReady(c2, 1, 2, Get(pool, "BL2"));
        p2.Hand.Add(c2.NewInstance(card));
        int landed2 = -1; int code2 = RuleCore.PlayCard(c2, 0, 0, 0, out landed2); RuleCore.PumpActionQueues(c2);
        Ok(code2 == RuleCodes.OK && n1 != null && n2 != null && n1.Health == n1.MaxHealth && n2.Health == n2.MaxHealth && WarlordHp(c2, 1) == w1b && W3Exec == 1,
           "GOF60.rally.noVehicleInPlay.zeroTargets.noDamage", "code=" + code2 + " n1=" + (n1 == null ? -99 : n1.Health) + "/" + (n1 == null ? -99 : n1.MaxHealth) + " n2=" + (n2 == null ? -99 : n2.Health) + " w3=" + W3Exec);
    }

    // ==================================================================
    //  ⑤ SAU73 Annihilation Barge · Artifice：Deal 3 damage to the enemy with lowest Health —— ta240 GetLowestHealthUnit
    // ==================================================================
    static void Sau73LowestHealth(List<CardDef> pool)
    {
        var card = Get(pool, "SAU73");
        var tactic = Get(pool, "UM32");
        // 主场景：残骸 hp1 更低但被排除；两个 10 血随从并列 → 先进场（PlayOrder 小）者中，即使它格号更大；20 血不中；督军 30 不中。
        ResetCounters();
        var ctx = Ctx(pool, seed: 5); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B473_SAU73_ALLY", 10));
        var rem = PlaceReady(ctx, 1, 0, PreyCard("B473_SAU73_REM", 1)); rem.IsRemnant = true;          // hp1 但残骸 ⇒ 不作候选
        var lowFirst = PlaceReady(ctx, 1, 3, PreyCard("B473_SAU73_LOW1", 10));                        // 先取 PlayOrder，格号 3
        var lowSecond = PlaceReady(ctx, 1, 1, PreyCard("B473_SAU73_LOW2", 10));                      // 后取 PlayOrder，格号 1
        var mid = PlaceReady(ctx, 1, 2, PreyCard("B473_SAU73_MID", 20));
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        int energyAfterCarrier = ps.Energy, w3BeforeTactic = W3Exec;
        ps.Hand.Add(ctx.NewInstance(tactic));
        int code2 = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add("SAU73");
        Ok(card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "SAU73" && energyAfterCarrier == 2 && w3BeforeTactic == 0,
           "SAU73.artifice.carrierPlayed.noTriggerYet", "code=" + code + " landed=" + landed + " energyAfterCarrier=" + energyAfterCarrier + " w3Before=" + w3BeforeTactic);
        Ok(code2 == RuleCodes.OK && W3Exec == 1 && DhExec == 0 && PilotExec == 0, "SAU73.artifice.structured.once", "code2=" + code2 + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec);
        Ok(Loss(lowFirst, 10) == 3 && Loss(lowSecond, 10) == 0 && Loss(mid, 20) == 0 && Loss(rem, 1) == 0 && WarlordHp(ctx, 1) == w1,
           "SAU73.lowestHealth.enemySide.lowFirstWinsTieByPlayOrder.remnantExcluded.higherHpUntouched",
           "lowFirst(slot3,earlier)=" + Loss(lowFirst, 10) + " lowSecond(slot1,later)=" + Loss(lowSecond, 10) + " mid20=" + Loss(mid, 20) + " rem1=" + Loss(rem, 1) + " oppW=" + WarlordHp(ctx, 1) + "/" + w1);
        Ok(WarlordHp(ctx, 0) == w0 && Loss(ownAlly, 10) == 0 && carrier != null && carrier.IsAlive, "SAU73.ownSide.untouched", "ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " ally=" + Loss(ownAlly, 10) + " carrierAlive=" + (carrier != null && carrier.IsAlive));

        // 次场景：敌方随从血量 ≥ 督军（并列 30 / 更高 35）⇒ 初始 best=督军按严格小于不被替换 ⇒ 打敌方督军
        ResetCounters();
        var c2 = Ctx(pool, seed: 6); var p2 = c2.Players[0];
        int w1b = WarlordHp(c2, 1);
        var tie = PlaceReady(c2, 1, 3, PreyCard("B473_SAU73_TIE30", 30));
        var high = PlaceReady(c2, 1, 2, PreyCard("B473_SAU73_HIGH35", 35));
        p2.Hand.Add(c2.NewInstance(card));
        int landedB = -1; int codeB = RuleCore.PlayCard(c2, 0, 0, 0, out landedB); RuleCore.PumpActionQueues(c2);
        p2.Hand.Add(c2.NewInstance(tactic)); int codeB2 = PlayTacticReal(c2, 0, 0, null);
        Ok(codeB == RuleCodes.OK && codeB2 == RuleCodes.OK && W3Exec == 1 && WarlordHp(c2, 1) == w1b - 3 && Loss(tie, 30) == 0 && Loss(high, 35) == 0,
           "SAU73.lowestHealth.heroIsBaseline.tieKeepsWarlord.minionHigherThanHeroNeverChosen",
           "code=" + codeB + "/" + codeB2 + " oppW=" + WarlordHp(c2, 1) + "/" + w1b + " tie30=" + Loss(tie, 30) + " high35=" + Loss(high, 35) + " w3=" + W3Exec);
    }

    // ==================================================================
    //  ⑥ UM72 Predator Annihilator · Codex：Deal 3 damage to the enemy with highest Attack —— 含残骸候选但残骸排最后；并列取先进场
    // ==================================================================
    static void Um72CodexHighestAttack(List<CardDef> pool)
    {
        var card = Get(pool, "UM72");
        var bl1 = Get(pool, "BL1");
        ResetCounters();
        var ctx = Ctx(pool, seed: 7); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var n1 = PlaceReady(ctx, 1, 3, FoeCard("B473_UM72_N1", 5, 10));                 // 非残骸 5 攻；先进场，格号 3
        var rem = PlaceReady(ctx, 1, 0, FoeCard("B473_UM72_REM", 9, 10)); rem.IsRemnant = true;   // 残骸 9 攻（最高）但 OrderBy(isRemnant) 使其排在所有非残骸之后
        var n2 = PlaceReady(ctx, 1, 1, FoeCard("B473_UM72_N2", 5, 10));                 // 非残骸 5 攻；后进场，格号 1
        ps.Hand.Add(ctx.NewInstance(card));
        int holderSlot = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out holderSlot);
        RuleCore.PumpActionQueues(ctx);
        var holder = OnBoardAt(ps, holderSlot);
        int w3AfterHolder = W3Exec;
        ps.Energy = 1;
        ps.Hand.Add(ctx.NewInstance(bl1));
        int blSlot = -1;
        int code2 = RuleCore.PlayCard(ctx, 0, 0, 1, out blSlot);
        RuleCore.PumpActionQueues(ctx);
        Covered.Add("UM72");
        Ok(card != null && code == RuleCodes.OK && holder != null && holder.Card != null && holder.Card.Id == "UM72" && holder.IsAlive && ps.Energy == 0 && w3AfterHolder == 0,
           "UM72.codex.holderPlayed.noTriggerYet.energyZeroByBL1", "code=" + code + " holderSlot=" + holderSlot + " code2=" + code2 + " energy=" + ps.Energy + " w3AfterHolder=" + w3AfterHolder);
        Ok(W3Exec == 1 && DhExec == 0 && PilotExec == 0, "UM72.codex.structured.once", "w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec);
        Ok(Loss(n1, 10) == 3 && Loss(n2, 10) == 0 && Loss(rem, 10) == 0 && WarlordHp(ctx, 1) == w1,
           "UM72.highestAttack.nonRemnantBeatsHigherAttackRemnant.tieNonRemnantByPlayOrder",
           "N1(slot3,earlier,atk5,nonRemnant)=" + Loss(n1, 10) + " N2(slot1,later,atk5,nonRemnant)=" + Loss(n2, 10) + " REM(atk9,isRemnant)=" + Loss(rem, 10) + " oppW=" + WarlordHp(ctx, 1) + "/" + w1);
        Ok(WarlordHp(ctx, 0) == w0 && holder != null && holder.Health == holder.MaxHealth, "UM72.ownSide.untouched", "ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " holder=" + (holder == null ? -99 : holder.Health) + "/" + (holder == null ? -99 : holder.MaxHealth));
    }

    // ==================================================================
    //  ⑦ UM79 Primaris Eradicator · Codex：Deal 4 damage to a random enemy with Armour —— conditionsFilter=244 hasArmour；无甲/督军不得中
    // ==================================================================
    static void Um79CodexRandomArmoured(List<CardDef> pool)
    {
        var card = Get(pool, "UM79");
        var bl1 = Get(pool, "BL1");
        var chosen = new HashSet<string>(StringComparer.Ordinal); bool allOk = true; string bad = ""; string sample = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var m1 = PlaceReady(ctx, 1, 3, PreyCard("B473_UM79_ARM1", 20)); m1.AddKeyword(KeywordTable.Armour, 1);
            var m2 = PlaceReady(ctx, 1, 2, PreyCard("B473_UM79_NOARM", 20));
            var m3 = PlaceReady(ctx, 1, 1, PreyCard("B473_UM79_ARM2", 20)); m3.AddKeyword(KeywordTable.Armour, 1);
            ps.Hand.Add(ctx.NewInstance(card));
            int holderSlot = -1;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out holderSlot);
            RuleCore.PumpActionQueues(ctx);
            var holder = OnBoardAt(ps, holderSlot);
            int w3AfterHolder = W3Exec;
            ps.Energy = 1;
            ps.Hand.Add(ctx.NewInstance(bl1));
            int blSlot = -1;
            int code2 = RuleCore.PlayCard(ctx, 0, 0, 1, out blSlot);
            RuleCore.PumpActionQueues(ctx);
            // ⚠️ 读数口径 = **血量净损失**（Hurt 经护甲吸收后的结果），不是原始伤害：truth dmg=4，ARM1/ARM2 各挂 `Armour 1` ⇒ 原版/引擎护甲 absorbs 1 ⇒ 净掉 3（主树实跑口径：raw4→net3）。
            int d1 = Loss(m1, 20), d2 = Loss(m2, 20), d3 = Loss(m3, 20);
            int hits = (d1 == 3 ? 1 : 0) + (d3 == 3 ? 1 : 0);
            bool eachOk = (d1 == 3 || d1 == 0) && (d3 == 3 || d3 == 0) && d2 == 0;
            string pick = d1 == 3 ? "ARM1" : (d3 == 3 ? "ARM2" : "none");
            if (d1 == 3) chosen.Add("ARM1"); if (d3 == 3) chosen.Add("ARM2");
            bool ok = card != null && code == RuleCodes.OK && code2 == RuleCodes.OK && holder != null && holder.Card != null && holder.Card.Id == "UM79" && holder.IsAlive && ps.Energy == 0
                      && w3AfterHolder == 0 && W3Exec == 1 && DhExec == 0 && PilotExec == 0 && eachOk && hits == 1 && WarlordHp(ctx, 1) == w1 && WarlordHp(ctx, 0) == w0;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + "/" + code2 + " energy=" + ps.Energy + " w3=" + W3Exec + " dh=" + DhExec + " netHpLoss=(" + d1 + "," + d2 + "," + d3 + ") hits=" + hits + " oppW=" + WarlordHp(ctx, 1) + "/" + w1 + ";"; }
            if (seed == 0) sample = "seed0 pick=" + pick + " netHpLoss(ARM1,NOARM,ARM2)=[" + d1 + "," + d2 + "," + d3 + "] (raw dmg4, Armour1 absorbs1 => net3) armours=" + m1.Armor + "/" + m2.Armor + "/" + m3.Armor;
        }
        Covered.Add("UM79");
        Ok(allOk, "UM79.codex.randomArmoured.onlyArmouredTookNet3FromRaw4.exact1hit.unarmouredHeroUntouched.singleOwnerOnce", sample + bad);
        Ok(chosen.Count >= 2, "UM79.random.variedAcrossSeeds", "distinctChosen=" + string.Join(",", chosen.ToArray()));
    }

    // ==================================================================
    //  ⑧ SW30 Terminator Rune Priest · Rally：Deal 2-3 damage to all enemies with Hunt Mark —— traitsFilter=1260；每个有标记者独立掷 [2,3]
    // ==================================================================
    static void Sw30HuntMarkAll(List<CardDef> pool)
    {
        var card = Get(pool, "SW30");
        var observed = new List<int>(); bool allOk = true; string bad = ""; string sample = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B473_SW30_ALLYMARK", 20)); ownAlly.AddKeyword("huntmark", 1);
            ctx.Players[0].Warlord.AddKeyword("huntmark", 1);
            ctx.Players[1].Warlord.AddKeyword("huntmark", 1);                              // 敌方督军带猎杀标记 → 应中
            const int HP = 20;
            var m1 = PlaceReady(ctx, 1, 3, PreyCard("B473_SW30_MARK1", HP)); m1.AddKeyword("huntmark", 1);
            var m2 = PlaceReady(ctx, 1, 2, PreyCard("B473_SW30_NOMARK", HP));
            var m3 = PlaceReady(ctx, 1, 1, PreyCard("B473_SW30_MARK2", HP)); m3.AddKeyword("huntmark", 1);
            var rem = PlaceReady(ctx, 1, 5, PreyCard("B473_SW30_REMMARK", HP)); rem.AddKeyword("huntmark", 1); rem.IsRemnant = true;
            ps.Hand.Add(ctx.NewInstance(card));
            int landed = -1;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
            RuleCore.PumpActionQueues(ctx);
            var carrier = OnBoardAt(ps, landed);
            int dHero = Loss(ctx.Players[1].Warlord, w1);
            int d1 = Loss(m1, HP), d2 = Loss(m2, HP), d3 = Loss(m3, HP), dRem = Loss(rem, HP);
            bool ok = card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "SW30" && carrier.IsAlive && ps.Energy == 4
                      && W3Exec == 1 && DhExec == 0 && PilotExec == 0
                      && dHero >= 2 && dHero <= 3 && d1 >= 2 && d1 <= 3 && d3 >= 2 && d3 <= 3 && d2 == 0 && dRem == 0
                      && Loss(ownAlly, HP) == 0 && WarlordHp(ctx, 0) == w0;
            if (dHero >= 2 && dHero <= 3) observed.Add(dHero);
            if (d1 >= 2 && d1 <= 3) observed.Add(d1);
            if (d3 >= 2 && d3 <= 3) observed.Add(d3);
            if (!ok) { allOk = false; bad += " seed=" + seed + ":code=" + code + " energy=" + ps.Energy + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec + " d(hero,m1,m2,m3,rem,ownAlly)=(" + dHero + "," + d1 + "," + d2 + "," + d3 + "," + dRem + "," + Loss(ownAlly, HP) + ");"; }
            if (seed == 0) sample = "seed0 deltas(hero,m1,m2,m3,rem,ownAlly)=[" + dHero + "," + d1 + "," + d2 + "," + d3 + "," + dRem + "," + Loss(ownAlly, HP) + "]";
        }
        Covered.Add("SW30");
        Ok(allOk, "SW30.rally.allHuntMarkedEnemies.eachRolledIn2to3.unmarkedOwnRemnantUntouched.singleOwnerOnce", sample + bad);
        observed.Sort();
        Ok(observed.Contains(2) && observed.Contains(3), "SW30.rangeObserved.both2and3", "observedDistinct=" + JoinInts(observed.Distinct().ToList()) + " draws=" + observed.Count);
    }

    // ==================================================================
    //  ⑨ BL31 Maulerfiend · Strike：Deal 1 damage to all enemies for each Dark Pact on your troops —— vo202
    //     = min(0) + Σ己方在场、非残骸随从的当前 markOfChaos × max(1)；督军/残骸/敌方身上的印记不计。
    // ==================================================================
    static void Bl31StrikeMarks(List<CardDef> pool)
    {
        var card = Get(pool, "BL31");
        Bl31Scenario(pool, card, "B473_BL31_S3", 2, 1, 4, 3, 2, 3);      // 己方随从 2+1=3 份；残骸 4、己方督军 3、敌方 2 份均不计
        Bl31Scenario(pool, card, "B473_BL31_S0", 0, 0, 0, 0, 0, 0);      // 0 份 → 0 伤害
        Bl31Scenario(pool, card, "B473_BL31_S5", 3, 2, 1, 1, 1, 5);      // 3+2=5 份 → 线性 5
        Covered.Add("BL31");
    }

    static void Bl31Scenario(List<CardDef> pool, CardDef card, string tag, int markA, int markB, int markRem, int markHero, int markEnemy, int expect)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 21); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var allyA = PlaceReady(ctx, 0, 0, PreyCard(tag + "_A", 20)); for (int i = 0; i < markA; i++) allyA.AddKeyword(KeywordTable.MarkOfChaos, 1);
        var allyB = PlaceReady(ctx, 0, 1, PreyCard(tag + "_B", 20)); for (int i = 0; i < markB; i++) allyB.AddKeyword(KeywordTable.MarkOfChaos, 1);
        var allyRem = PlaceReady(ctx, 0, 2, PreyCard(tag + "_REM", 20)); allyRem.IsRemnant = true; for (int i = 0; i < markRem; i++) allyRem.AddKeyword(KeywordTable.MarkOfChaos, 1);
        for (int i = 0; i < markHero; i++) ctx.Players[0].Warlord.AddKeyword(KeywordTable.MarkOfChaos, 1);
        var foe1 = PlaceReady(ctx, 1, 3, PreyCard(tag + "_F1", 10)); for (int i = 0; i < markEnemy; i++) foe1.AddKeyword(KeywordTable.MarkOfChaos, 1);
        var foe2 = PlaceReady(ctx, 1, 2, PreyCard(tag + "_F2", 10));
        var foeRem = PlaceReady(ctx, 1, 1, PreyCard(tag + "_FREM", 10)); foeRem.IsRemnant = true;
        var prey = PlaceReady(ctx, 1, 0, PreyCard(tag + "_PREY", 3));     // BL31 攻 9：真打 3 血靶子 → 击杀；Strike 照常触发（攻击即触发，不需要击杀）
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        int w3AfterPlay = W3Exec;
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 0);
        RuleCore.PumpActionQueues(ctx);
        bool ok = card != null && code == RuleCodes.OK && rc == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "BL31" && carrier.IsAlive && ps.Energy == 2
                  && w3AfterPlay == 0 && W3Exec == 1 && DhExec == 0 && PilotExec == 0 && prey != null && !prey.IsAlive;
        Ok(ok, tag + ".strike.real.DeclareAttack.OK.singleOwnerOnce", "expect=" + expect + " code=" + code + " rc=" + rc + " energy=" + ps.Energy + " w3AfterPlay=" + w3AfterPlay + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec + " carrierAlive=" + (carrier != null && carrier.IsAlive));
        Ok(WarlordHp(ctx, 1) == w1 - expect && Loss(foe1, 10) == expect && Loss(foe2, 10) == expect && Loss(foeRem, 10) == expect,
           tag + ".strike.allEnemiesTook." + expect + ".heroMinionsRemnant",
           "oppW=" + WarlordHp(ctx, 1) + "/" + w1 + " foe1=" + Loss(foe1, 10) + " foe2=" + Loss(foe2, 10) + " foeRem=" + Loss(foeRem, 10) + " want=" + expect);
        Ok(Loss(allyA, 20) == 0 && Loss(allyB, 20) == 0 && Loss(allyRem, 20) == 0 && WarlordHp(ctx, 0) == w0 && carrier != null && carrier.Health == carrier.MaxHealth,
           tag + ".strike.ownSide.untouched", "ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " allyA=" + Loss(allyA, 20) + " allyB=" + Loss(allyB, 20) + " allyRem=" + Loss(allyRem, 20) + " carrier=" + (carrier == null ? -99 : carrier.Health) + "/" + (carrier == null ? -99 : carrier.MaxHealth));
    }

    // ==================================================================
    //  ⑩ SOR14 Amalia Novena · Rally：Deal damage to an enemy troop equal to your Faith —— vo204 = 施放方当前 Faith；只打点定目标
    // ==================================================================
    static void Sor14Faith(List<CardDef> pool)
    {
        var card = Get(pool, "SOR14");
        bool allOk = true; string bad = ""; string detail = "";
        foreach (int faith in new[] { 0, 1, 3, 5 })
        {
            ResetCounters();
            var ctx = Ctx(pool, seed: 31 + faith); var ps = ctx.Players[0]; var os = ctx.Players[1];
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            const int HP = 20;
            var prey = PlaceReady(ctx, 1, 3, PreyCard("B473_SOR14_PREY_" + faith, HP));
            var decoy = PlaceReady(ctx, 1, 2, PreyCard("B473_SOR14_DECOY_" + faith, HP));
            ps.AddFaithMana(faith);
            ps.Hand.Add(ctx.NewInstance(card));
            int landed = -1;
            int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed, prey);
            RuleCore.PumpActionQueues(ctx);
            var carrier = OnBoardAt(ps, landed);
            bool ok = card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "SOR14" && carrier.IsAlive && ps.Energy == 7
                      && ps.GetCurrentFaith() == faith && W3Exec == 1 && DhExec == 0 && PilotExec == 0
                      && Loss(prey, HP) == faith && Loss(decoy, HP) == 0 && WarlordHp(ctx, 1) == w1 && WarlordHp(ctx, 0) == w0;
            if (!ok) { allOk = false; bad += " faith=" + faith + ":code=" + code + " energy=" + ps.Energy + " faithNow=" + ps.GetCurrentFaith() + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec + " preyLoss=" + Loss(prey, HP) + " decoyLoss=" + Loss(decoy, HP) + " oppW=" + WarlordHp(ctx, 1) + "/" + w1 + ";"; }
            if (faith == 3) detail = "faith3 preyLoss=" + Loss(prey, HP) + " decoyLoss=" + Loss(decoy, HP) + " oppW=" + WarlordHp(ctx, 1) + "/" + w1;
        }
        Covered.Add("SOR14");
        Ok(allOk, "SOR14.rally.chosenEnemyTroopTookFaith.0-1-3-5.onlyChosenTarget.singleOwnerOnce", detail + bad);
    }

    // ==================================================================
    //  负向：仍未接管者（含 AM67 的 TurnEnd(40) 通道不在本波入口）不得被波3抢走；近邻架构阻断卡仍归旧路
    // ==================================================================
    static void GateNegatives(List<CardDef> pool)
    {
        foreach (var id in new[] { "BL28", "BL3", "BL63", "BL69" })
        {
            var c = Get(pool, id);
            bool owned = false;
            if (c != null)
            {
                foreach (var k in AllKeywords) owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
                foreach (var n in AllTriggers) owned |= RuleCore.StructuredDamageHealOwnsTriggerForTest(c, n);
                owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(c);
            }
            Ok(c != null && !owned, "negative.gate.rejects." + id, "present=" + (c != null) + " owned=" + owned);
        }
        var am67 = Get(pool, "AM67");
        bool am67Owned = false;
        if (am67 != null)
        {
            foreach (var k in AllKeywords) am67Owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(am67, k);
            foreach (var n in AllTriggers) am67Owned |= RuleCore.StructuredDamageHealOwnsTriggerForTest(am67, n);
            am67Owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(am67);
        }
        Ok(am67 != null && !am67Owned, "negative.gate.AM67.turnEndAtTurnTextChannel.notTakenOverByWave3", "present=" + (am67 != null) + " owned=" + am67Owned);
        var um32 = Get(pool, "UM32");
        bool um32Owned = false;
        if (um32 != null)
        {
            foreach (var k in AllKeywords) um32Owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(um32, k);
            um32Owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(um32);
        }
        Ok(um32 != null && !um32Owned, "negative.gate.UM32.oldTacticNotHijacked", "owned=" + um32Owned);
        // 波3卡对「别的关键词/别的触发号」不认：逐张在 owner 矩阵里已断言；此处补一个显式跨通道负例
        var bl31 = Get(pool, "BL31");
        Ok(bl31 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(bl31, "rally") == false && RuleCore.StructuredDamageHealOwnsTriggerForTest(bl31, 0) == false && RuleCore.StructuredDamageHealOwnsTriggerForTest(bl31, 40) == false,
           "negative.gate.BL31.strikeOnly.notRallyNotTrigger0Not40");
        var bl42 = Get(pool, "BL42");
        Ok(bl42 != null && RuleCore.StructuredDamageHealOwnsTacticForTest(bl42) && !RuleCore.StructuredDamageHealOwnsKeywordForTest(bl42, "rally") && !RuleCore.StructuredDamageHealOwnsTriggerForTest(bl42, 0),
           "negative.gate.BL42.tacticLaneOnly.notKeywordNotTriggerNumber");
    }
}
