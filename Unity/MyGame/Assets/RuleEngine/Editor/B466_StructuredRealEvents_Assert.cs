// B466_StructuredRealEvents_Assert.cs — 会话466 · SHELL-RULE-ABIL-001 余项：
//   结构化白名单 15 行 × **真实生产事件链**（Editor 宿主内存对局；不启动场景/Player/服务端；不写盘）
//
// 背景：B463 多数行是 FireTriggerAtForTest / FireTriggerByNumberForTest 直发关键词/数值验执行体。
// 本文件对 15 行逐行走「真正的发起点」，并断言结构化结果**恰发生一次**（RuleCore.StructuredPilotExecutionsForTest）、
// 费用真实扣除、产物落在正确的棋盘/手牌/牌库，以及每族至少一条反例。所有用例里的卡都是 CardDatabase.Load() 的真卡。
//
//   rally(0)       AM10 / SW13 / TAU67   RuleCore.PlayCard(单位，从手牌)  → 真扣费/入场 → FireTriggerOnBoard(Rally)
//                  AM10→AM5(1/3/2) · SW13→手牌 SW5(cost1,2/2/0,新实例) · TAU67→同名再 1 张(3/3/0)
//                  反例：RuleCore.DeployFree（效果召唤，不是从手牌打出）不触发 Rally，结构化计数 0。
//   artifice(560)  SAU1 / SAU13 / SAU69 / TL14 / GSC31
//                  RuleCore.PlayCard(载体，从手牌，真扣费入场) → RuleCore.PlayCard(真池战术 UM32，从手牌，真扣费+Refill2)
//                  → PlayTacticBodyDeferred → FireTriggerOnSide(p, Artifice) → 各载体一次
//                  SAU1→SAU1(1/1/0) · SAU13→SAU1(1/1/0) · SAU69→SAU3(4/2/0) · TL14→TL37(2/2/0) · GSC31→GSC5(5/1/0)
//                  反例：只打单位不打战术→0；场上无巧技单位只打战术→0；巧技单位在对手侧、己方打战术→0。
//   backlash(80)   GOF83 / BL62 / SAU72  载体从手牌 PlayCard 入场 → 对手 P1 的一个 20 攻白板用 RuleCore.DeclareAttack 近战砍死
//                  → 战斗伤害 → 死亡 → CleanupDeaths → FireTriggerAt(Backlash, deferSignal:true)
//                  GOF83→己方召唤 GOF3(2/2/0) · BL62→手牌 BL37(cost1,tactic) · SAU72→先翻面成残骸(Remnant)，再手牌 SAU49(cost3,tactic)
//                  反例：GOF83 非致命伤害(1 点，2→1)不触发；三个载体刚入场都不触发。
//   slay(120)      EC34 / DA8  从手牌 PlayCard（扣费/入场）→ 就绪化 → RuleCore.DeclareAttack 近战击杀真实的敌方单位
//                  → FlushDeaths → slay-credit → TryCreditKill → FireTriggerAt(Slay)
//                  EC34→手牌 EC36(cost1,tactic) · DA8→己方抽 1(牌库 3→2，手牌 SW5)
//                  反例：同一攻击打不死(存活)时不触发、手牌/牌库不动。
//   regiment(301)  AM26  从手牌 PlayCard 入场 → 另一个友方单位用 RuleCore.DeclareAttack(..., ranged:true) 真远程攻击
//                  → BroadcastWhen(Attack, attackType:2) → FireMobOrRegimentOnSameSide → AM26 自己的 regiment(abilityContext=40)
//                  → 手牌 AM5(cost2,unit)，不上场
//                  反例：友方近战攻击不触发(attackType:1 → Mob)；敌方远程攻击不触发我方 AM26。
//   strike(580)    UM69  从手牌 PlayCard 入场 → 就绪化 → RuleCore.DeclareAttack 近战攻击(未死)
//                  → ResolveUnitAttacked 内的 Strike → 己方抽 1(牌库 3→2，手牌 SW5)
//                  反例：UM69 只是在场、由另一个友方单位攻击时不触发、不抽牌。
//
// 夹具边界（如实）：为让刚打出的单位能攻击，DA8/UM69 打出后把 Exhausted/CannotAttackThisTurn/SummonSickness 三格
//   清成就绪（它们是攻方 0 费夹具对手的陪练，不是被测触发信号）；EC34(Flank)同样做一次就绪化但不依赖其是否已就绪。
//   反例/陪练单位（B466_BRUTE / B466_PREY / B466_GUNNER / B466_ALLYS / B466_RAIDER）是手写 CardDef 白板，
//   只有它们作为「攻击者/靶子」参与；被验的触发者与产物全部是真池真卡、真事件。
//
// 预期（本代理只跑 Roslyn 类型检查，未运行 Unity/Player；以 Unity 实跑日志为准）：
//   [B466STRUCT] TOTAL pass=165 fail=0 gap=0
//   计数：DATA 17（pool/truth/15 行 owner） + rally 23（AM10/TAU67 各 6 + SW13 5 + 3 条 DeployFree 反例×2）
//         + artifice 55（5 张×10 + 2 条反例 2/3） + backlash 25（GOF83 11 + BL62/SAU72 各 7）
//         + slay 21（EC34 8 + 反例 2 + DA8 9 + 反例 2） + regiment 13（AM26 8 + 反例 2/3） + strike 11（UM69 9 + 反例 2）。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B466_StructuredRealEvents_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B466_StructuredRealEvents_Assert
{
    const string Tag = "[B466STRUCT]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    /// <summary>白名单 15 行里没有走到本文件「真实事件正例入口」的行数（正常应为 0）。</summary>
    public static int Gap { get; private set; }

    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, 唯一关键词, truth 触发号
    static readonly string[][] Whitelist =
    {
        new[] { "AM10",  "rally",    "0"   },
        new[] { "SW13",  "rally",    "0"   },
        new[] { "TAU67", "rally",    "0"   },
        new[] { "SAU1",  "artifice", "560" },
        new[] { "SAU13", "artifice", "560" },
        new[] { "SAU69", "artifice", "560" },
        new[] { "TL14",  "artifice", "560" },
        new[] { "GSC31", "artifice", "560" },
        new[] { "GOF83", "backlash", "80"  },
        new[] { "BL62",  "backlash", "80"  },
        new[] { "SAU72", "backlash", "80"  },
        new[] { "EC34",  "slay",     "120" },
        new[] { "DA8",   "slay",     "120" },
        new[] { "AM26",  "regiment", "301" },
        new[] { "UM69",  "strike",   "580" },
    };
    static readonly string[] AllKeywords = { "rally", "artifice", "backlash", "slay", "regiment", "strike" };
    static readonly int[] AllTriggers = { 0, 80, 120, 301, 560, 580 };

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

    // ==================================================================
    //  夹具（Ctx 与 B463 同形；只造内存对局）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed = 0)
    {
        var d0 = new List<CardDef> { new CardDef("B466_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B466_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static int BoardCount(PlayerState ps, string id)
    {
        return ps.Board.Count(u => u != null && u.Card != null && u.Card.Id == id);
    }

    static int HandCount(PlayerState ps, string id)
    {
        return ps.Hand.Count(c => c != null && c.Card != null && c.Card.Id == id);
    }

    static bool OnBoardRef(PlayerState ps, UnitState u)
    {
        return u != null && ps.Board.Any(x => ReferenceEquals(x, u));
    }

    static UnitState OnBoardAt(PlayerState ps, int slot)
    {
        return ps != null && BoardSpec.IsValid(slot) ? ps.Board[slot] : null;
    }

    static bool AllStats(PlayerState ps, string id, int atk, int hp, int ranged)
    {
        bool any = false;
        foreach (var u in ps.Board)
        {
            if (u == null || u.Card == null || u.Card.Id != id) continue;
            any = true;
            if (u.Attack != atk || u.Health != hp || u.MaxHealth != hp || u.RangedAttack != ranged || u.OwnerSeat != 0) return false;
        }
        return any;
    }

    /// <summary>从手牌真打出（RuleCore.PlayCard）再泵队；返回 RuleCodes。</summary>
    static int PlayFromHand(BattleContext ctx, int p, int handIdx, int slot, out int landed)
    {
        int code = RuleCore.PlayCard(ctx, p, handIdx, slot, out landed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    /// <summary>B116W39 同形的「已就绪的陪练单位」：真对局号段发实例，直接摆在空格上（不走部署流程，不付费用）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn;
        u.PlayOrder = ctx.TakePlayOrder();
        u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static int FirstFreeSlot(PlayerState ps)
    {
        int[] order = { 3, 2, 1, 0, 5, 6, 7, 8 };
        for (int i = 0; i < order.Length; i++)
            if (BoardSpec.IsDeployable(order[i]) && ps.Board[order[i]] == null) return order[i];
        return -1;
    }

    /// <summary>把刚打出的单位置为可攻击（只清三个就绪位；不碰攻击力/次数）。</summary>
    static void MakeReady(UnitState u)
    {
        if (u == null) return;
        u.Exhausted = false;
        u.CannotAttackThisTurn = false;
        u.SummonSickness = false;
    }

    // 陪练白板（只当攻击者/靶子；被验的卡全部来自真池）
    static CardDef BruteCard() { return new CardDef("B466_BRUTE", "B466 Brute", "unit", "", "common", "Test", 2, 20, 20, 0); }
    static CardDef PreyCard(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0); }
    static CardDef GunnerCard() { return new CardDef("B466_GUNNER", "B466 Gunner", "unit", "", "common", "Test", 2, 1, 10, 6); }
    static CardDef AllyCard() { return new CardDef("B466_ALLY", "B466 Ally", "unit", "", "common", "Test", 2, 3, 10, 0); }
    static CardDef RaiderCard() { return new CardDef("B466_RAIDER", "B466 Raider", "unit", "", "common", "Test", 2, 0, 10, 2); }

    // ==================================================================
    //  入口
    // ==================================================================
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

            // ---- DATA：白名单 15 行在真池里逐张存在，且只对自己那条关键词/触发号归结构化所有 ----
            foreach (var r in Whitelist)
            {
                string id = r[0], kw = r[1]; int trig = int.Parse(r[2]);
                var card = Get(pool, id);
                var t = CardAbilitiesTruth.Find(id);
                bool okKw = true, okTr = true;
                if (card != null)
                {
                    foreach (var k in AllKeywords) okKw &= RuleCore.StructuredPilotOwnsKeywordForTest(card, k) == string.Equals(k, kw, StringComparison.Ordinal);
                    foreach (var n in AllTriggers) okTr &= RuleCore.StructuredPilotOwnsTriggerForTest(card, n) == (n == trig);
                }
                Ok(card != null && t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0].trigger == trig && okKw && okTr,
                   "data.owner." + id + "." + kw + "." + trig, "present=" + (card != null) + " truth=" + (t != null) + " keywordOnly=" + okKw + " triggerOnly=" + okTr);
            }

            Try(delegate { SectionRally(pool); }, "RALLY");
            Try(delegate { SectionArtifice(pool); }, "ARTIFICE");
            Try(delegate { SectionBacklash(pool); }, "BACKLASH");
            Try(delegate { SectionSlay(pool); }, "SLAY");
            Try(delegate { SectionRegiment(pool); }, "REGIMENT");
            Try(delegate { SectionStrike(pool); }, "STRIKE");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            int missing = 0;
            foreach (var r in Whitelist)
            {
                if (Covered.Contains(r[0])) continue;
                missing++;
                Debug.LogError(Tag + " GAP " + r[0] + " | 真实事件正例入口未走到");
            }
            Gap = missing;
            RuleCore.ResetStructuredPilotForTest();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  ① rally(0) —— RuleCore.PlayCard 单位（从手牌）→ FireTriggerOnBoard(Rally)
    // ==================================================================
    static void SectionRally(List<CardDef> pool)
    {
        Try(delegate { RallySummonFromHand(pool, "AM10", 4, "AM5", 1, 3, 2, 1); }, "AM10");
        Try(delegate { RallyCreateInHand(pool, "SW13", 3, "SW5"); }, "SW13");
        Try(delegate { RallySummonFromHand(pool, "TAU67", 3, "TAU67", 3, 3, 0, 2); }, "TAU67");

        // 负例：效果召唤（DeployFree，fromHand=false）不是「从手牌打出」——不触发 Rally、结构化计数 0
        Try(delegate { RallyNegativeEffectSummon(pool, "AM10", "AM5", 0); }, "NEG.AM10");
        Try(delegate { RallyNegativeEffectSummon(pool, "SW13", "SW5", 0); }, "NEG.SW13");
        Try(delegate { RallyNegativeEffectSummon(pool, "TAU67", "TAU67", 1); }, "NEG.TAU67");
    }

    static void RallySummonFromHand(List<CardDef> pool, string id, int cost, string target, int tatk, int thp, int tranged, int wantTargetCount)
    {
        var card = Get(pool, id);
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        var carrier = OnBoardAt(ps, landed);
        bool carrierOk = carrier != null && carrier.Card != null && carrier.Card.Id == id && carrier.Instance == inst;
        Covered.Add(id);
        Ok(code == RuleCodes.OK && carrierOk, id + ".rally.real.PlayCard.OK", "code=" + code + " landed=" + landed + " carrierOk=" + carrierOk);
        Ok(exec == 1, id + ".rally.real.structured.once", "exec=" + exec);
        Ok(BoardCount(ps, target) == wantTargetCount && BoardCount(os, target) == 0, id + ".rally.real.target.count." + target,
           "own" + target + "=" + BoardCount(ps, target) + " want=" + wantTargetCount + " opp" + target + "=" + BoardCount(os, target));
        Ok(AllStats(ps, target, tatk, thp, tranged), id + ".rally.real.target.stats." + tatk + "." + thp + "." + tranged,
           "own" + target + "=" + BoardCount(ps, target) + " owner0");
        Ok(ps.Hand.Count == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0 && os.Discard.Count == 0,
           id + ".rally.real.zones", "hand=" + ps.Hand.Count + "/" + os.Hand.Count + " deck=" + ps.Deck.Count + "/" + os.Deck.Count + " discard=" + ps.Discard.Count + "/" + os.Discard.Count);
        Ok(ps.Energy == 10 - cost && ps.MaxEnergy == 10 && os.Energy == 10 && os.MaxEnergy == 10, id + ".rally.real.energy.costPaid",
           "P0 energy=" + ps.Energy + " (10-" + cost + "=" + (10 - cost) + ") P1 energy=" + os.Energy);
    }

    static void RallyCreateInHand(List<CardDef> pool, string id, int cost, string target)
    {
        var card = Get(pool, id);
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        var carrier = OnBoardAt(ps, landed);
        bool carrierOk = carrier != null && carrier.Card != null && carrier.Card.Id == id && carrier.Instance == inst;
        Covered.Add(id);
        Ok(code == RuleCodes.OK && carrierOk, id + ".rally.real.PlayCard.OK", "code=" + code + " landed=" + landed + " carrierOk=" + carrierOk);
        Ok(exec == 1, id + ".rally.real.structured.once", "exec=" + exec);
        var made = ps.Hand.Count == 1 ? ps.Hand[0] : null;
        bool madeOk = made != null && made.Card != null && made.Card.Id == target && made.Card.Cost == 1
                      && made.Card.Attack == 2 && made.Card.Health == 2 && made.Card.RangedAttack == 0 && made.Id != inst.Id;
        Ok(madeOk, id + ".rally.real.hand." + target + ".newInstance",
           made == null ? "hand=" + ps.Hand.Count : "hand=" + ps.Hand.Count + " card=" + made.Card.Id + " cost=" + made.Card.Cost + " stats=" + made.Card.Attack + "/" + made.Card.Health + "/" + made.Card.RangedAttack + " newInst=" + (made.Id != inst.Id));
        Ok(BoardCount(ps, target) == 0 && BoardCount(os, target) == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0,
           id + ".rally.real.zones", "ownHand=" + HandCount(ps, target) + " boardTarget=" + BoardCount(ps, target) + "/" + BoardCount(os, target) + " oppHand=" + os.Hand.Count + " deck=" + ps.Deck.Count + "/" + os.Deck.Count + " discard=" + ps.Discard.Count);
        Ok(ps.Energy == 10 - cost && ps.MaxEnergy == 10 && os.Energy == 10, id + ".rally.real.energy.costPaid", "P0 energy=" + ps.Energy + " (10-" + cost + "=" + (10 - cost) + ") P1 energy=" + os.Energy);
    }

    static void RallyNegativeEffectSummon(List<CardDef> pool, string id, string target, int wantTargetCount)
    {
        var card = Get(pool, id);
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0];
        int slot = -1;
        bool placed = RuleCore.DeployFree(ctx, 0, card, out slot);
        RuleCore.PumpActionQueues(ctx);
        Ok(placed && BoardCount(ps, id) == 1, "negative.rally." + id + ".DeployFree.placed", "placed=" + placed + " slot=" + slot + " own" + id + "=" + BoardCount(ps, id));
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && BoardCount(ps, target) == wantTargetCount && ps.Hand.Count == 0 && ps.Discard.Count == 0,
           "negative.rally." + id + ".effectSummon.noRally",
           "exec=" + RuleCore.StructuredPilotExecutionsForTest + " own" + target + "=" + BoardCount(ps, target) + " hand=" + ps.Hand.Count + " discard=" + ps.Discard.Count);
    }

    // ==================================================================
    //  ② artifice(560) —— 先 PlayCard 真池战术 UM32 → PlayTacticBodyDeferred → FireTriggerOnSide(Artifice)
    // ==================================================================
    static void SectionArtifice(List<CardDef> pool)
    {
        // id, target, cost, atk, hp, ranged
        Try(delegate { ArtificeFromTactic(pool, "SAU1",  "SAU1",  1, 1, 1, 0); }, "SAU1");
        Try(delegate { ArtificeFromTactic(pool, "SAU13", "SAU1",  4, 1, 1, 0); }, "SAU13");
        Try(delegate { ArtificeFromTactic(pool, "SAU69", "SAU3",  3, 4, 2, 0); }, "SAU69");
        Try(delegate { ArtificeFromTactic(pool, "TL14",  "TL37",  4, 2, 2, 0); }, "TL14");
        Try(delegate { ArtificeFromTactic(pool, "GSC31", "GSC5",  6, 5, 1, 0); }, "GSC31");
        Try(delegate { ArtificeNegativeNoCarrier(pool); }, "NEG.none");
        Try(delegate { ArtificeNegativeEnemyCarrier(pool); }, "NEG.enemy");
    }

    static void ArtificeFromTactic(List<CardDef> pool, string id, string target, int cost, int tatk, int thp, int tranged)
    {
        var card = Get(pool, id);
        var tactic = Get(pool, "UM32");   // 真池战术「Tactical Insight」1 费 Refill 2 Energy（无目标）
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        ps.Hand.Add(ctx.NewInstance(tactic));
        RuleCore.ResetStructuredPilotForTest();
        int landed1 = -1;
        int code1 = PlayFromHand(ctx, 0, 0, 0, out landed1);
        var carrier = OnBoardAt(ps, landed1);
        int execAfterUnit = RuleCore.StructuredPilotExecutionsForTest;
        int energyAfterUnit = ps.Energy;
        bool handOk1 = ps.Hand.Count == 1 && ps.Hand[0].Card != null && ps.Hand[0].Card.Id == "UM32";
        bool carrierOk = carrier != null && carrier.Card != null && carrier.Card.Id == id;
        Ok(code1 == RuleCodes.OK && carrierOk && handOk1, id + ".artifice.real.carrierPlayedFromHand",
           "code=" + code1 + " landed=" + landed1 + " carrierOk=" + carrierOk + " hand=[UM32]=" + handOk1);

        // 反例（内嵌）：只把单位打上场、没有打战术 ⇒ 巧技不触发
        Ok(execAfterUnit == 0 && energyAfterUnit == 10 - cost, id + ".artifice.unitPlayAlone.noTrigger",
           "exec=" + execAfterUnit + " energy=" + energyAfterUnit + " want=" + (10 - cost));

        int landed2 = 0;   // -1 expected for tactic; just placeholder overwritten by out
        int code2 = PlayFromHand(ctx, 0, 0, -1, out landed2);
        int exec = RuleCore.StructuredPilotExecutionsForTest;

        int wantCarrierIdCount = id == target ? 2 : 1;
        int expectedEnergy = Math.Min(10, 10 - cost - 1 + 2);   // PlayCard(carrier) -cost → UM32 -1 → Refill 2（夹到 MaxEnergy 10）
        var copy = ps.Board.FirstOrDefault(u => u != null && u.Card != null && u.Card.Id == target && !ReferenceEquals(u, carrier));
        bool discardOk = ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "UM32";
        Covered.Add(id);

        Ok(code2 == RuleCodes.OK, id + ".artifice.real.tactic.UM32.PlayCard.OK", "code=" + code2 + " landedSlot=" + landed2 + " energy=" + ps.Energy);
        Ok(exec == 1, id + ".artifice.real.structured.once", "exec=" + exec);
        Ok(OnBoardRef(ps, carrier) && BoardCount(ps, id) == wantCarrierIdCount && BoardCount(os, id) == 0, id + ".artifice.carrier.alive.ownCount",
           "carrierAlive=" + OnBoardRef(ps, carrier) + " own" + id + "=" + BoardCount(ps, id) + " want=" + wantCarrierIdCount + " opp" + id + "=" + BoardCount(os, id));
        // 每一行本体都只召 1 个新实例；当目标卡与载体同 id（SAU1→SAU1）时棋盘上合法地同时有「原载体 + 新召唤」共 2 张。
        // 不能对同 id 情形硬写 1（主对话 Unity 实跑正是这条旧期望红：ownSAU1=2，而 carrierInst=3 / copyInst=5 已是两个不同实例）。
        int wantTargetBoard = target == id ? 2 : 1;
        Ok(BoardCount(ps, target) == wantTargetBoard && BoardCount(os, target) == 0, id + ".artifice.real.summon.count." + target,
           "own" + target + "=" + BoardCount(ps, target) + " want=" + wantTargetBoard + " opp" + target + "=" + BoardCount(os, target));
        Ok(copy != null && copy.InstanceId != carrier.InstanceId && copy.OwnerSeat == 0, id + ".artifice.real.summon.newInstance.owner0",
           copy == null ? "copy=missing" : "copyInst=" + copy.InstanceId + " carrierInst=" + carrier.InstanceId + " owner=" + copy.OwnerSeat);
        Ok(AllStats(ps, target, tatk, thp, tranged), id + ".artifice.real.target.stats." + tatk + "." + thp + "." + tranged,
           "own" + target + "=" + BoardCount(ps, target) + " want " + tatk + "/" + thp + "/" + tranged);
        Ok(ps.Energy == expectedEnergy && ps.MaxEnergy == 10 && os.Energy == 10 && os.MaxEnergy == 10, id + ".artifice.real.energy",
           "P0 energy=" + ps.Energy + " want=" + expectedEnergy + " (10-" + cost + "-1+2) Max=" + ps.MaxEnergy + " P1 energy=" + os.Energy);
        Ok(ps.Hand.Count == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && os.Discard.Count == 0 && discardOk, id + ".artifice.real.zones",
           "hand=" + ps.Hand.Count + "/" + os.Hand.Count + " deck=" + ps.Deck.Count + "/" + os.Deck.Count + " discard=" + ps.Discard.Count + "/" + os.Discard.Count + " discard0IsUM32=" + discardOk);
    }

    static void ArtificeNegativeNoCarrier(List<CardDef> pool)
    {
        var tactic = Get(pool, "UM32");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(tactic));
        RuleCore.ResetStructuredPilotForTest();
        int landed = 0;
        int code = PlayFromHand(ctx, 0, 0, -1, out landed);
        Ok(code == RuleCodes.OK, "negative.artifice.noCarrier.tacticStillResolves", "code=" + code + " energy=" + ps.Energy);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Board.All(u => u == null || u.Card == null || u.Card.Type != "unit"),
           "negative.artifice.noCarrier.noStructured", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " energy=" + ps.Energy);
    }

    static void ArtificeNegativeEnemyCarrier(List<CardDef> pool)
    {
        var sau1 = Get(pool, "SAU1");
        var tactic = Get(pool, "UM32");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int osSlot = -1;
        bool placed = RuleCore.DeployFree(ctx, 1, sau1, out osSlot);
        RuleCore.PumpActionQueues(ctx);
        ps.Hand.Add(ctx.NewInstance(tactic));
        RuleCore.ResetStructuredPilotForTest();
        int landed = 0;
        int code = PlayFromHand(ctx, 0, 0, -1, out landed);
        Ok(placed && BoardCount(os, "SAU1") == 1, "negative.artifice.enemyCarrier.precondition", "placed=" + placed + " oppSAU1=" + BoardCount(os, "SAU1"));
        Ok(code == RuleCodes.OK, "negative.artifice.enemyCarrier.tacticStillResolves", "code=" + code);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && BoardCount(os, "SAU1") == 1 && BoardCount(ps, "SAU1") == 0 && ps.Hand.Count == 0,
           "negative.artifice.enemyCarrier.ownTacticDoesNotTriggerOpponent",
           "exec=" + RuleCore.StructuredPilotExecutionsForTest + " oppSAU1=" + BoardCount(os, "SAU1") + " ownSAU1=" + BoardCount(ps, "SAU1"));
    }

    // ==================================================================
    //  ③ backlash(80) —— 从手牌入场 → 敌方真攻击砍死 → CleanupDeaths → FireTriggerAt(Backlash)
    // ==================================================================
    static void SectionBacklash(List<CardDef> pool)
    {
        Try(delegate { BacklashSummonGOF83(pool); }, "GOF83");
        Try(delegate { BacklashHandCase(pool, "BL62", 1, "BL37", 1, false); }, "BL62");
        Try(delegate { BacklashHandCase(pool, "SAU72", 6, "SAU49", 3, true); }, "SAU72");
    }

    static void BacklashSummonGOF83(List<CardDef> pool)
    {
        var card = Get(pool, "GOF83");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        int energyAfterPlay = ps.Energy;
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "GOF83" && BoardCount(ps, "GOF83") == 1,
           "GOF83.backlash.real.PlayCard.OK", "code=" + code + " landed=" + landed + " ownGOF83=" + BoardCount(ps, "GOF83") + " energy=" + energyAfterPlay);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && BoardCount(ps, "GOF3") == 0 && energyAfterPlay == 7,
           "GOF83.backlash.aliveOnPlay.noTrigger", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " ownGOF3=" + BoardCount(ps, "GOF3") + " energy=" + energyAfterPlay);

        // 负例（内嵌）：真伤害但非致命 ⇒ 不触发 Backlash
        int dealt = carrier != null ? RuleCore.ApplyDamage(ctx, carrier, 1, "B466 nonlethal probe") : -1;
        RuleCore.PumpActionQueues(ctx);
        Ok(carrier != null && carrier.IsAlive && carrier.Health == 1 && OnBoardRef(ps, carrier), "GOF83.backlash.nonlethal.damageAppliedStillAlive",
           "dealt=" + dealt + " health=" + (carrier == null ? -1 : carrier.Health) + " alive=" + (carrier != null && carrier.IsAlive));
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && BoardCount(ps, "GOF3") == 0,
           "GOF83.backlash.nonlethal.noTrigger", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " ownGOF3=" + BoardCount(ps, "GOF3"));

        // 正例：对手 P1 的 20 攻白板真近战攻击 → 死亡
        var brute = PlaceReady(ctx, 1, 3, BruteCard());
        ctx.Active = 1;
        int rc = RuleCore.DeclareAttack(ctx, 1, 3, 0, landed);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        Covered.Add("GOF83");
        Ok(rc == RuleCodes.OK && brute != null && brute.IsAlive && OnBoardRef(os, brute), "GOF83.backlash.real.enemyAttack.OK", "rc=" + rc + " bruteAlive=" + (brute != null && brute.IsAlive));
        Ok(carrier != null && !carrier.IsAlive && !OnBoardRef(ps, carrier) && BoardCount(ps, "GOF83") == 0, "GOF83.backlash.real.carrierDied",
           "alive=" + (carrier != null && carrier.IsAlive) + " onBoard=" + OnBoardRef(ps, carrier) + " ownGOF83=" + BoardCount(ps, "GOF83"));
        Ok(exec == 1, "GOF83.backlash.real.structured.once", "exec=" + exec);
        Ok(BoardCount(ps, "GOF3") == 1 && BoardCount(os, "GOF3") == 0, "GOF83.backlash.real.summon.count.GOF3", "ownGOF3=" + BoardCount(ps, "GOF3") + " oppGOF3=" + BoardCount(os, "GOF3"));
        Ok(AllStats(ps, "GOF3", 2, 2, 0), "GOF3.summoned.stats.owner0", "ownGOF3=" + BoardCount(ps, "GOF3") + " want 2/2/0 owner0");
        Ok(ps.Hand.Count == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0, "GOF83.backlash.real.zones.handsDecksUntouched",
           "hand=" + ps.Hand.Count + "/" + os.Hand.Count + " deck=" + ps.Deck.Count + "/" + os.Deck.Count);
        Ok(ps.Energy == 7 && os.Energy == 10 && ps.MaxEnergy == 10 && os.MaxEnergy == 10, "GOF83.backlash.real.energy", "P0 energy=" + ps.Energy + " P1 energy=" + os.Energy);
    }

    static void BacklashHandCase(List<CardDef> pool, string id, int cost, string target, int targetCost, bool expectRemnant)
    {
        var card = Get(pool, id);
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        int energyAfterPlay = ps.Energy;
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id && BoardCount(ps, id) == 1,
           id + ".backlash.real.PlayCard.OK", "code=" + code + " landed=" + landed + " own" + id + "=" + BoardCount(ps, id));
        Ok(energyAfterPlay == 10 - cost && RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0,
           id + ".backlash.aliveOnPlay.noTrigger", "energy=" + energyAfterPlay + " want=" + (10 - cost) + " exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count);

        var brute = PlaceReady(ctx, 1, 3, BruteCard());
        ctx.Active = 1;
        int rc = RuleCore.DeclareAttack(ctx, 1, 3, 0, landed);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        Covered.Add(id);
        Ok(rc == RuleCodes.OK && brute != null && brute.IsAlive && OnBoardRef(os, brute), id + ".backlash.real.enemyAttack.OK", "rc=" + rc + " bruteAlive=" + (brute != null && brute.IsAlive));
        if (!expectRemnant)
        {
            Ok(carrier != null && !carrier.IsAlive && !OnBoardRef(ps, carrier) && BoardCount(ps, id) == 0, id + ".backlash.real.carrierDied.leftBoard",
               "alive=" + (carrier != null && carrier.IsAlive) + " onBoard=" + OnBoardRef(ps, carrier) + " own" + id + "=" + BoardCount(ps, id));
        }
        else
        {
            int remCount = ps.Board.Count(u => u != null && u.IsRemnant && u.Card != null && u.Card.Id == id);
            int liveCount = ps.Board.Count(u => u != null && !u.IsRemnant && u.Card != null && u.Card.Id == id);
            Ok(carrier != null && !carrier.IsAlive && remCount == 1 && liveCount == 0, id + ".backlash.real.carrierDied.becameRemnant",
               "alive=" + (carrier != null && carrier.IsAlive) + " remnants=" + remCount + " live=" + liveCount + " boardCount=" + BoardCount(ps, id));
        }
        Ok(exec == 1, id + ".backlash.real.structured.once", "exec=" + exec);
        var made = ps.Hand.Count == 1 ? ps.Hand[0] : null;
        bool madeOk = made != null && made.Card != null && made.Card.Id == target && made.Card.Cost == targetCost && made.Card.Type == "tactic" && HandCount(ps, target) == 1;
        Ok(madeOk, id + ".backlash.real.hand." + target + ".cost" + targetCost,
           made == null ? "hand=" + ps.Hand.Count : "hand=" + ps.Hand.Count + " card=" + made.Card.Id + " cost=" + made.Card.Cost + " type=" + made.Card.Type);
        Ok(BoardCount(ps, target) == 0 && BoardCount(os, target) == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0
           && ps.Energy == 10 - cost && os.Energy == 10 && ps.MaxEnergy == 10 && os.MaxEnergy == 10,
           id + ".backlash.real.zones.energy",
           "board" + target + "=" + BoardCount(ps, target) + "/" + BoardCount(os, target) + " oppHand=" + os.Hand.Count + " deck=" + ps.Deck.Count + "/" + os.Deck.Count + " energy=" + ps.Energy + " want=" + (10 - cost) + " oppEnergy=" + os.Energy);
    }

    // ==================================================================
    //  ④ slay(120) —— 从手牌入场 → DeclareAttack 近战击杀 → TryCreditKill → FireTriggerAt(Slay)
    // ==================================================================
    static void SectionSlay(List<CardDef> pool)
    {
        Try(delegate { SlayHandEC34(pool); }, "EC34");
        Try(delegate { SlayNegativeEC34(pool); }, "NEG.EC34");
        Try(delegate { SlayDrawDA8(pool); }, "DA8");
        Try(delegate { SlayNegativeDA8(pool); }, "NEG.DA8");
    }

    static void SlayHandEC34(List<CardDef> pool)
    {
        var card = Get(pool, "EC34");
        var filler = Get(pool, "SW5");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "EC34" && ps.Energy == 6,
           "EC34.slay.real.PlayCard.OK", "code=" + code + " landed=" + landed + " energy=" + ps.Energy);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0, "EC34.slay.played.noTriggerYet",
           "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count);

        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_EC34", 3));
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        Covered.Add("EC34");
        Ok(rc == RuleCodes.OK, "EC34.slay.real.DeclareAttack.OK", "rc=" + rc + " fromSlot=" + landed + " preySlot=3");
        Ok(prey != null && !prey.IsAlive && !OnBoardRef(os, prey) && BoardCount(os, "B466_PREY_EC34") == 0, "EC34.slay.real.kill.happened",
           "preyAlive=" + (prey != null && prey.IsAlive) + " onBoard=" + OnBoardRef(os, prey) + " health=" + (prey == null ? -99 : prey.Health));
        Ok(carrier != null && carrier.IsAlive && OnBoardRef(ps, carrier), "EC34.slay.killer.survivesInPlay", "alive=" + (carrier != null && carrier.IsAlive) + " onBoard=" + OnBoardRef(ps, carrier) + " health=" + (carrier == null ? -99 : carrier.Health));
        Ok(exec == 1, "EC34.slay.real.structured.once", "exec=" + exec);
        var made = ps.Hand.Count == 1 ? ps.Hand[0] : null;
        bool madeOk = made != null && made.Card != null && made.Card.Id == "EC36" && made.Card.Cost == 1 && made.Card.Type == "tactic" && HandCount(ps, "EC36") == 1;
        Ok(madeOk, "EC34.slay.real.hand.EC36.cost1", made == null ? "hand=" + ps.Hand.Count : "hand=" + ps.Hand.Count + " card=" + made.Card.Id + " cost=" + made.Card.Cost + " type=" + made.Card.Type);
        Ok(BoardCount(ps, "EC36") == 0 && BoardCount(os, "EC36") == 0 && os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0
           && ps.Energy == 6 && os.Energy == 10 && ps.MaxEnergy == 10 && os.MaxEnergy == 10,
           "EC34.slay.real.zones.energy",
           "boardEC36=" + BoardCount(ps, "EC36") + " oppHand=" + os.Hand.Count + " deck=" + ps.Deck.Count + "/" + os.Deck.Count + " ownDiscard=" + ps.Discard.Count + " P0 energy=" + ps.Energy + " P1 energy=" + os.Energy);
        GC.KeepAlive(filler);
    }

    static void SlayNegativeEC34(List<CardDef> pool)
    {
        var card = Get(pool, "EC34");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_EC34N", 8));
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && rc == RuleCodes.OK && prey != null && prey.IsAlive && prey.Health == 3 && OnBoardRef(os, prey),
           "negative.EC34.slay.nonlethalAttack.preySurvives", "code=" + code + " rc=" + rc + " preyHealth=" + (prey == null ? -99 : prey.Health) + " alive=" + (prey != null && prey.IsAlive));
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && HandCount(ps, "EC36") == 0 && carrier != null && carrier.IsAlive,
           "negative.EC34.slay.nonlethal.noSlay.noEC36", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " ownEC36=" + HandCount(ps, "EC36"));
    }

    static void SlayDrawDA8(List<CardDef> pool)
    {
        var card = Get(pool, "DA8");
        var filler = Get(pool, "SW5");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "DA8" && ps.Energy == 8,
           "DA8.slay.real.PlayCard.OK", "code=" + code + " landed=" + landed + " energy=" + ps.Energy);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 0, "DA8.slay.played.noTriggerYet",
           "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count);
        for (int i = 0; i < 3; i++) ps.Deck.Add(ctx.NewInstance(filler));
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_DA8", 2));
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        Covered.Add("DA8");
        Ok(rc == RuleCodes.OK, "DA8.slay.real.DeclareAttack.OK", "rc=" + rc + " fromSlot=" + landed + " preySlot=3");
        Ok(prey != null && !prey.IsAlive && !OnBoardRef(os, prey) && BoardCount(os, "B466_PREY_DA8") == 0, "DA8.slay.real.kill.happened",
           "preyAlive=" + (prey != null && prey.IsAlive) + " onBoard=" + OnBoardRef(os, prey) + " health=" + (prey == null ? -99 : prey.Health));
        Ok(carrier != null && carrier.IsAlive && OnBoardRef(ps, carrier), "DA8.slay.killer.survivesInPlay", "alive=" + (carrier != null && carrier.IsAlive) + " onBoard=" + OnBoardRef(ps, carrier) + " health=" + (carrier == null ? -99 : carrier.Health));
        Ok(exec == 1, "DA8.slay.real.structured.once", "exec=" + exec);
        var made = ps.Hand.Count == 1 ? ps.Hand[0] : null;
        Ok(made != null && made.Card != null && made.Card.Id == "SW5" && HandCount(ps, "SW5") == 1, "DA8.slay.real.ownHand.drew1",
           made == null ? "hand=" + ps.Hand.Count : "hand=" + ps.Hand.Count + " card=" + made.Card.Id);
        Ok(ps.Deck.Count == 2, "DA8.slay.real.ownDeck.minus1", "deck=" + ps.Deck.Count + " (3-1)");
        Ok(os.Hand.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0 && ps.Energy == 8 && os.Energy == 10 && ps.MaxEnergy == 10,
           "DA8.slay.real.zones.energy", "oppHand=" + os.Hand.Count + " oppDeck=" + os.Deck.Count + " ownDiscard=" + ps.Discard.Count + " P0 energy=" + ps.Energy + " P1 energy=" + os.Energy);
    }

    static void SlayNegativeDA8(List<CardDef> pool)
    {
        var card = Get(pool, "DA8");
        var filler = Get(pool, "SW5");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        for (int i = 0; i < 3; i++) ps.Deck.Add(ctx.NewInstance(filler));
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_DA8N", 6));
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && rc == RuleCodes.OK && prey != null && prey.IsAlive && prey.Health == 3 && OnBoardRef(os, prey),
           "negative.DA8.slay.nonlethalAttack.preySurvives", "code=" + code + " rc=" + rc + " preyHealth=" + (prey == null ? -99 : prey.Health) + " alive=" + (prey != null && prey.IsAlive));
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 3 && carrier != null && carrier.IsAlive && OnBoardRef(ps, carrier),
           "negative.DA8.slay.nonlethal.noSlay.noDraw", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count + " killerAlive=" + (carrier != null && carrier.IsAlive));
    }

    // ==================================================================
    //  ⑤ regiment(301) —— 友方【另一张】单位真远程攻击 → BroadcastWhen(Attack,2) → FireMobOrRegimentOnSameSide → AM26
    // ==================================================================
    static void SectionRegiment(List<CardDef> pool)
    {
        Try(delegate { RegimentRangedAlly(pool); }, "AM26");
        Try(delegate { RegimentNegativeFriendlyMelee(pool); }, "NEG.melee");
        Try(delegate { RegimentNegativeEnemyRanged(pool); }, "NEG.enemy");
    }

    static void RegimentRangedAlly(List<CardDef> pool)
    {
        var card = Get(pool, "AM26");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "AM26" && BoardCount(ps, "AM26") == 1,
           "AM26.regiment.real.PlayCard.OK", "code=" + code + " landed=" + landed + " ownAM26=" + BoardCount(ps, "AM26"));
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && ps.Energy == 5, "AM26.regiment.played.noTriggerYet",
           "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " energy=" + ps.Energy);

        int gslot = FirstFreeSlot(ps);
        var gunner = PlaceReady(ctx, 0, gslot, GunnerCard());
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_AM26", 30));
        int rc = RuleCore.DeclareAttack(ctx, 0, gslot, 1, 3, ranged: true);
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        Covered.Add("AM26");
        Ok(gunner != null && rc == RuleCodes.OK, "AM26.regiment.real.allyRangedAttack.OK", "rc=" + rc + " gunnerSlot=" + gslot + " am26Slot=" + landed);
        Ok(exec == 1, "AM26.regiment.real.structured.once", "exec=" + exec);
        var made = ps.Hand.Count == 1 ? ps.Hand[0] : null;
        bool madeOk = made != null && made.Card != null && made.Card.Id == "AM5" && made.Card.Cost == 2 && made.Card.Type == "unit" && HandCount(ps, "AM5") == 1;
        Ok(madeOk, "AM26.regiment.real.hand.AM5.cost2", made == null ? "hand=" + ps.Hand.Count : "hand=" + ps.Hand.Count + " card=" + made.Card.Id + " cost=" + made.Card.Cost + " type=" + made.Card.Type);
        Ok(BoardCount(ps, "AM5") == 0 && BoardCount(os, "AM5") == 0 && OnBoardRef(ps, carrier) && carrier.IsAlive, "AM26.regiment.real.AM5.notOnBoard.carrierAlive",
           "boardAM5=" + BoardCount(ps, "AM5") + "/" + BoardCount(os, "AM5") + " carrierAlive=" + OnBoardRef(ps, carrier) + " carrierHealth=" + (carrier == null ? -99 : carrier.Health));
        Ok(prey != null && prey.IsAlive && prey.Health == 24, "AM26.regiment.real.attackDamageApplied.prey24", "preyHealth=" + (prey == null ? -99 : prey.Health) + " (30-6) alive=" + (prey != null && prey.IsAlive));
        Ok(os.Hand.Count == 0 && ps.Deck.Count == 0 && os.Deck.Count == 0 && ps.Energy == 5 && os.Energy == 10 && ps.MaxEnergy == 10 && os.MaxEnergy == 10,
           "AM26.regiment.real.zones.energy", "oppHand=" + os.Hand.Count + " deck=" + ps.Deck.Count + "/" + os.Deck.Count + " P0 energy=" + ps.Energy + " P1 energy=" + os.Energy);
    }

    static void RegimentNegativeFriendlyMelee(List<CardDef> pool)
    {
        var card = Get(pool, "AM26");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        int aslot = FirstFreeSlot(ps);
        var ally = PlaceReady(ctx, 0, aslot, AllyCard());
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_AM26M", 30));
        int rc = RuleCore.DeclareAttack(ctx, 0, aslot, 1, 3);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && ally != null && rc == RuleCodes.OK && prey != null && prey.IsAlive && prey.Health == 27,
           "negative.regiment.friendlyMelee.attackLanded", "code=" + code + " rc=" + rc + " preyHealth=" + (prey == null ? -99 : prey.Health) + " (30-3) allySlot=" + aslot);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && HandCount(ps, "AM5") == 0 && carrier != null && carrier.IsAlive,
           "negative.regiment.friendlyMelee.noRegiment.noAM5", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " ownAM5InHand=" + HandCount(ps, "AM5"));
    }

    static void RegimentNegativeEnemyRanged(List<CardDef> pool)
    {
        var card = Get(pool, "AM26");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        var raider = PlaceReady(ctx, 1, 3, RaiderCard());
        ctx.Active = 1;
        int rc = RuleCore.DeclareAttack(ctx, 1, 3, 0, landed, ranged: true);
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && raider != null && rc == RuleCodes.OK, "negative.regiment.enemyRanged.attackLanded", "code=" + code + " rc=" + rc + " raiderSlot=3 targetSlot=" + landed);
        Ok(carrier != null && carrier.IsAlive && OnBoardRef(ps, carrier) && carrier.Health == 3, "negative.regiment.enemyRanged.ownAM26DamagedSurvives",
           "alive=" + (carrier != null && carrier.IsAlive) + " health=" + (carrier == null ? -99 : carrier.Health) + " (5-2)");
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && HandCount(ps, "AM5") == 0,
           "negative.regiment.enemyRanged.noRegimentOnOwnAM26", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " ownAM5InHand=" + HandCount(ps, "AM5"));
    }

    // ==================================================================
    //  ⑥ strike(580) —— UM69 自己真攻击 → ResolveUnitAttacked → FireTriggerAt(Strike) → 己方抽 1
    // ==================================================================
    static void SectionStrike(List<CardDef> pool)
    {
        Try(delegate { StrikeDrawUM69(pool); }, "UM69");
        Try(delegate { StrikeNegativeBystander(pool); }, "NEG.UM69");
    }

    static void StrikeDrawUM69(List<CardDef> pool)
    {
        var card = Get(pool, "UM69");
        var filler = Get(pool, "SW5");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        MakeReady(carrier);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "UM69" && ps.Energy == 6,
           "UM69.strike.real.PlayCard.OK", "code=" + code + " landed=" + landed + " energy=" + ps.Energy);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 0, "UM69.strike.played.noTriggerYet",
           "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count);
        for (int i = 0; i < 3; i++) ps.Deck.Add(ctx.NewInstance(filler));
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_UM69", 10));
        int rc = RuleCore.DeclareAttack(ctx, 0, landed, 1, 3);   // UM69 近战 3（ranged 4 不用；Strike 对两种攻击都发）
        RuleCore.PumpActionQueues(ctx);
        int exec = RuleCore.StructuredPilotExecutionsForTest;
        Covered.Add("UM69");
        Ok(rc == RuleCodes.OK, "UM69.strike.real.DeclareAttack.OK", "rc=" + rc + " fromSlot=" + landed + " preySlot=3");
        Ok(exec == 1, "UM69.strike.real.structured.once", "exec=" + exec);
        var made = ps.Hand.Count == 1 ? ps.Hand[0] : null;
        Ok(made != null && made.Card != null && made.Card.Id == "SW5" && HandCount(ps, "SW5") == 1, "UM69.strike.real.ownHand.drew1",
           made == null ? "hand=" + ps.Hand.Count : "hand=" + ps.Hand.Count + " card=" + made.Card.Id);
        Ok(ps.Deck.Count == 2, "UM69.strike.real.ownDeck.minus1", "deck=" + ps.Deck.Count + " (3-1)");
        Ok(prey != null && prey.IsAlive && prey.Health == 7, "UM69.strike.real.attackDamageApplied.prey7", "preyHealth=" + (prey == null ? -99 : prey.Health) + " (10-3) alive=" + (prey != null && prey.IsAlive));
        Ok(carrier != null && carrier.IsAlive && OnBoardRef(ps, carrier), "UM69.strike.attackerAliveInPlay", "alive=" + (carrier != null && carrier.IsAlive) + " onBoard=" + OnBoardRef(ps, carrier) + " health=" + (carrier == null ? -99 : carrier.Health));
        Ok(os.Hand.Count == 0 && os.Deck.Count == 0 && ps.Discard.Count == 0 && ps.Energy == 6 && os.Energy == 10 && ps.MaxEnergy == 10 && os.MaxEnergy == 10,
           "UM69.strike.real.zones.energy", "oppHand=" + os.Hand.Count + " oppDeck=" + os.Deck.Count + " ownDiscard=" + ps.Discard.Count + " P0 energy=" + ps.Energy + " P1 energy=" + os.Energy);
    }

    static void StrikeNegativeBystander(List<CardDef> pool)
    {
        var card = Get(pool, "UM69");
        var filler = Get(pool, "SW5");
        RuleCore.ResetStructuredPilotForTest();
        var ctx = Ctx(pool); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Hand.Add(ctx.NewInstance(card));
        RuleCore.ResetStructuredPilotForTest();
        int landed = -1;
        int code = PlayFromHand(ctx, 0, 0, 0, out landed);
        var carrier = OnBoardAt(ps, landed);
        for (int i = 0; i < 3; i++) ps.Deck.Add(ctx.NewInstance(filler));
        int aslot = FirstFreeSlot(ps);
        var ally = PlaceReady(ctx, 0, aslot, AllyCard());
        var prey = PlaceReady(ctx, 1, 3, PreyCard("B466_PREY_UM69N", 10));
        int rc = RuleCore.DeclareAttack(ctx, 0, aslot, 1, 3);   // 友方 3 攻近战，不是 UM69 出手
        RuleCore.PumpActionQueues(ctx);
        Ok(code == RuleCodes.OK && ally != null && rc == RuleCodes.OK && prey != null && prey.IsAlive && prey.Health == 7,
           "negative.strike.allyAttack.attackLanded", "code=" + code + " rc=" + rc + " preyHealth=" + (prey == null ? -99 : prey.Health) + " (10-3) allySlot=" + aslot);
        Ok(RuleCore.StructuredPilotExecutionsForTest == 0 && ps.Hand.Count == 0 && ps.Deck.Count == 3 && carrier != null && carrier.IsAlive && OnBoardRef(ps, carrier),
           "negative.strike.allyAttack.bystandingUM69NoStrike.noDraw", "exec=" + RuleCore.StructuredPilotExecutionsForTest + " hand=" + ps.Hand.Count + " deck=" + ps.Deck.Count + " um69Alive=" + (carrier != null && carrier.IsAlive));
    }
}
