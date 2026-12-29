// B475_StatCostBuff_Wave2_Assert.cs — 会话 475 · B03「属性/费用数值增益族」波 2：限时 addStats buff Editor 断言
//
// 覆盖 Core/StructuredAbility_TimedStatBuff.cs 的 `_structuredTimedStatBuffRows` **16 行 / 16 卡**：
//   A 战术正文路 8：4d4b… Murderous Hurricane · TL33 Adrenal Surge · TAU52 Storm of Fire · DA53 Steadfast Warriors ·
//                  GSC58 Gestalt Energy · b551… Tempest's Wrath · SW45 Unbridled Fury · c064… Lord Commander
//   B 兵种关键词路 7：EC16 Screamer Kakophonist(Rally) · TAU71 Krootox Rampager(Rally) · UM78 Heavy Intercessor(Codex) ·
//                  UM9 Primaris Inceptor(Codex) · UM57 Primaris Invader(Codex→己方 Vehicles) · EC14 Varius(Stimulation→敌方全体) · GSC24 Nexos(Artifice→己方全体)
//   C 兵种数值触发路 1：BL20 Child of Torment（trigger 60 UnitDamaged，无关键词映射）
//
// 真实入口：
//   · 战术 8 行：真 RuleCore.PlayCard（手牌→扣费→弃牌→正文队列体→本波 owner）+ PumpActionQueues；
//   · 兵种关键词 7 行：真池 CardDef 放上场 + RuleCore.FireTriggerAtForTest(关键词) → FireTriggerAt → ExecuteStructuredPilotKeyword → 本波 owner + Pump；
//   · BL20：RuleCore.FireTriggerByNumberForTest(trigger 60) → FireTriggerByNumber → ExecuteStructuredPilotTrigger → 本波 owner + Pump；
//     ⚠️ 以上是派发入口级断言，不冒充整局实战里的自然攻击/受伤/法典时机。
//   · 到期：不用手工 Sweep；每条正例都真调 RuleCore.EndTurn / RuleCore.BeginTurn + PumpActionQueues 走生产 TempBuff 到期路径（EndTurn 的 action61 → DelayedInstant 摘除；BeginTurn 的 Instant 逐条摘除）。
// 每行正例：结算成功/扣费/弃牌（战术）、TimedExec==1 且波1/旧 pilot/B02/B03/B06 计数全 0、每个命中目标攻击/远程/护甲/生命/生命上限精确增量、旁观友军/敌军/督军逐格 0 变化、
//   仅命中者持有本波 TempBuff、到期后数值精确回基准且本波 TempBuff 清空（直到下个施放者回合开始的 7 行额外验：己方回合末保留→敌方回合开始仍保留→敌方回合末仍保留→施放者下个回合开始才撤）。
// 边界：负值投影夹 0 并可恢复；同源同回合重复（BL20 两次）叠加到期清；不同时长同目标并存（EC16 untilEnd + b551 untilStart）各自到期；
//   敌方回合里获得的 untilEndOfTurn 也在该回合末到期；载体离场后队友限时 buff 仍留到施放者下个回合开始才撤；残骸拒收；
//   护甲同实体实例回手重放复现原版“合并漏 armorChange”bug；不同实体副本各自叠加到期清干净；helper 探针覆盖正/负生命上限与当前生命夹、护甲被消耗后到期归零。
// 负例：未接管近邻（波1 的 30 行、while-in-play、valueOptions、复合目标、费用/手牌、随机等）不被本波认领；波1/旧 W3 真实入口回归仍归原主；
//   内存 truth 漂移（值变/归零/计时位关掉/换计时/加 untilEnemyTurnStart/untilFollowingPlayerTurnStart/doNotStack/extrinsic/valueOptions/buffType/护甲值/ca/trigger/pa/判据/夹兄弟 damage）⇒ 整行 owner=false；还原后 16 行重新全部 owned；漂移态真 PlayCard 回落旧路（TimedExec==0）。
// 本代理只跑 Roslyn typecheck（运行时 0 / 编辑器 0）与 Python 静态自检，**未运行 Unity / Editor / Player / 原版**；通过与否以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B475_StatCostBuff_Wave2_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B475_StatCostBuff_Wave2_Assert
{
    const string Tag = "[B475SCB2]";
    const string EndKind = "end";
    const string StartKind = "start";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Mat
    {
        public string Id, Name, Lane, Keyword, Expiry;
        public int Trig, Ca, Pa, M, R, A, H, Ta, Friendly, Enemy, Hero, Minions, Self, KwFilter, TraitsFilter;
    }

    // id, name, lane(tactic|kw|num), keyword, trigger, ca, pa, ΔMelee, ΔRanged, ΔArmour, ΔHealth, expiry(end|start), ta, friendly, enemy, hero, minions, self, keywordFilter, traitsFilter
    static readonly string[][] RawMatrix =
    {
        new[] { "BL20", "Child of Torment", "num", "", "60", "40", "0", "0", "1", "0", "0", EndKind, "20", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "EC16", "Screamer Kakophonist", "kw", "rally", "0", "30", "0", "-4", "-4", "0", "0", EndKind, "30", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "4d4b9170663891f488c0e96ee8e55ba1", "Murderous Hurricane", "tactic", "", "0", "30", "0", "2", "0", "0", "0", EndKind, "30", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TAU71", "Krootox Rampager", "kw", "rally", "0", "40", "0", "3", "0", "0", "0", EndKind, "20", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "TAU52", "Storm of Fire", "tactic", "", "0", "30", "0", "0", "2", "0", "0", EndKind, "10", "1", "0", "1", "1", "0", "0", "0" },
        new[] { "TL33", "Adrenal Surge", "tactic", "", "0", "30", "0", "2", "2", "0", "0", EndKind, "30", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "UM78", "Heavy Intercessor", "kw", "codex", "145", "40", "0", "0", "1", "0", "0", EndKind, "20", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "UM9", "Primaris Inceptor", "kw", "codex", "145", "40", "0", "0", "1", "0", "0", EndKind, "20", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "UM57", "Primaris Invader", "kw", "codex", "145", "30", "0", "0", "1", "0", "0", EndKind, "10", "1", "0", "0", "1", "1", "10", "0" },
        new[] { "DA53", "Steadfast Warriors", "tactic", "", "0", "30", "0", "0", "0", "2", "0", StartKind, "10", "1", "0", "1", "1", "0", "0", "0" },
        new[] { "EC14", "Varius, Lord Kakophonist", "kw", "stimulation", "710", "30", "0", "-1", "-1", "0", "0", StartKind, "10", "0", "1", "1", "1", "0", "0", "0" },
        new[] { "GSC24", "Nexos", "kw", "artifice", "560", "30", "0", "1", "0", "0", "0", StartKind, "10", "1", "0", "1", "1", "1", "0", "0" },
        new[] { "GSC58", "Gestalt Energy", "tactic", "", "0", "30", "0", "2", "0", "0", "0", StartKind, "10", "1", "0", "1", "1", "0", "0", "0" },
        new[] { "b551c8351ebe5784faf9912b573eaf93", "Tempest's Wrath", "tactic", "", "0", "30", "0", "0", "-2", "0", "0", StartKind, "30", "0", "0", "0", "0", "0", "0", "0" },
        new[] { "SW45", "Unbridled Fury", "tactic", "", "0", "30", "0", "2", "-2", "0", "0", StartKind, "10", "1", "0", "0", "1", "0", "5", "0" },
        new[] { "c06453b330af61745beb5fa567ba863e", "Lord Commander", "tactic", "", "0", "30", "0", "1", "1", "0", "0", StartKind, "10", "1", "0", "1", "1", "0", "0", "0" },
    };
    static Mat[] _rows;
    static Mat[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            var list = new List<Mat>();
            foreach (var r in RawMatrix)
                list.Add(new Mat
                {
                    Id = r[0], Name = r[1], Lane = r[2], Keyword = r[3], Trig = int.Parse(r[4]), Ca = int.Parse(r[5]), Pa = int.Parse(r[6]),
                    M = int.Parse(r[7]), R = int.Parse(r[8]), A = int.Parse(r[9]), H = int.Parse(r[10]), Expiry = r[11], Ta = int.Parse(r[12]),
                    Friendly = int.Parse(r[13]), Enemy = int.Parse(r[14]), Hero = int.Parse(r[15]), Minions = int.Parse(r[16]), Self = int.Parse(r[17]),
                    KwFilter = int.Parse(r[18]), TraitsFilter = int.Parse(r[19]),
                });
            _rows = list.ToArray();
            return _rows;
        }
    }
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "cruelty", "stimulation", "uprising", "mob", "teleport", "artifice", "regiment", "backlash", "whileinplay", "whileinplayvariable", "duty", "ambush" };
    static readonly int[] AllTriggers = { 0, 20, 40, 60, 80, 120, 145, 190, 240, 300, 301, 410, 500, 560, 580, 600, 605, 680, 690, 710, 720 };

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

    static CardDef Body(string id, int atk, int rng, int hp, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng, armour: armour);
    }
    static CardDef KeywordBody(string id, int keywordId, int atk, int rng, int hp)
    {
        var c = Body(id, atk, rng, hp);
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B475SCB_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B475SCB_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            // 垫牌：避免回合推进 BeginTurn 抽牌时撞空牌库疲劳（波1首跑教训）。每侧至多抽 3 次，6 张足够。
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B475SCB_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
        }
        ctx.Active = 0;     // 合成夹具固定从 0 号位开始；之后全部走真 RuleCore.EndTurn / BeginTurn 推导 Active
        return ctx;
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();      // 一并复位旧 DH 与 Wave3
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
    }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static bool OnlyTimed(int n) { return TimedExec == n && ScbExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0; }
    static string Counters() { return "timed=" + TimedExec + " scbW1=" + ScbExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " draw=" + DrawExec; }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    sealed class Snap
    {
        public int Atk, Rng, Arm, Hp, Max;
        public static Snap Of(UnitState u)
        {
            if (u == null) return new Snap { Atk = -999, Rng = -999, Arm = -999, Hp = -999, Max = -999 };
            return new Snap { Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth };
        }
    }
    static bool Delta(UnitState u, Snap b, int dm, int dr, int da, int dh)
    {
        if (u == null || b == null) return false;
        return u.Attack - b.Atk == dm && u.RangedAttack - b.Rng == dr && u.Armor - b.Arm == da && u.Health - b.Hp == dh && u.MaxHealth - b.Max == dh;
    }
    static string Ds(UnitState u, Snap b)
    {
        if (u == null || b == null) return "null";
        return "Δ(atk,rng,arm,hp,max)=(" + (u.Attack - b.Atk) + "," + (u.RangedAttack - b.Rng) + "," + (u.Armor - b.Arm) + "," + (u.Health - b.Hp) + "," + (u.MaxHealth - b.Max) + ")";
    }
    static bool Same(UnitState u, Snap b)
    {
        if (u == null || b == null) return false;
        return u.Attack == b.Atk && u.RangedAttack == b.Rng && u.Armor == b.Arm && u.Health == b.Hp && u.MaxHealth == b.Max;
    }
    /// <summary>本波执行体登记的限时 TempBuff 条数（Src 标签 B03W2|…）；不混入旧正文/别的 owner。</summary>
    static int OwnedBuffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B03W2|", StringComparison.Ordinal)) n++;
        }
        return n;
    }
    static int PerHitEntries(Mat r)
    {
        return (r.M != 0 ? 1 : 0) + (r.R != 0 ? 1 : 0) + (r.A != 0 ? 1 : 0) + (r.H != 0 ? 1 : 0);
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    /// <summary>从施放者自己的回合出发：回合末 → 对方回合开始 → 对方回合末 → 施放者下个回合开始；返回过期前是否一直保留。</summary>
    static bool SurvivesUntilOwnerNextTurnStart(BattleContext ctx, int owner, Func<bool> stillActive, Func<bool> expired)
    {
        EndAndPump(ctx);
        bool a = stillActive() && ctx.Active == 1 - owner;
        BeginAndPump(ctx);
        bool b = stillActive();
        EndAndPump(ctx);
        bool c = stillActive() && ctx.Active == owner;
        BeginAndPump(ctx);
        bool d = expired();
        return a && b && c && d;
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear(); _rows = null;
        string originalTruth = null;
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            Ok(!string.IsNullOrEmpty(originalTruth), "data.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth)) return;
            ResetCounters();

            Try(delegate { SectionData(pool, originalTruth); }, "DATA");
            foreach (var r in Rows)
            {
                var rr = r;
                Try(delegate
                {
                    if (rr.Lane == "tactic") TacticPositive(pool, rr);
                    else if (rr.Lane == "num") UnitBl20NumericPositive(pool, rr);
                    else if (rr.Ca == 40) UnitSelfKeywordPositive(pool, rr);
                    else if (rr.Id == "EC16") UnitEc16Positive(pool, rr);
                    else if (rr.Id == "UM57") UnitUm57Positive(pool, rr);
                    else if (rr.Id == "EC14") UnitEc14Positive(pool, rr);
                    else if (rr.Id == "GSC24") UnitGsc24Positive(pool, rr);
                    else Ok(false, "positive." + rr.Id + ".noFixture", "missing fixture branch");
                }, "POS_" + rr.Id);
            }
            Try(delegate { BoundaryNegativeFloorAndRecover(pool); }, "EDGE_NEG_FLOOR");
            Try(delegate { BoundaryRepeatBl20SameTurn(pool); }, "EDGE_REPEAT_BL20");
            Try(delegate { BoundaryOverlapDifferentTiming(pool); }, "EDGE_OVERLAP");
            Try(delegate { BoundaryUntilEndObtainedInEnemyTurn(pool); }, "EDGE_ENEMY_TURN_END");
            Try(delegate { BoundaryCarrierLeavesGsc24(pool); }, "EDGE_CARRIER_LEAVES");
            Try(delegate { BoundaryArmourSameInstanceBug(pool); }, "EDGE_ARMOUR_ORIGBUG");
            Try(delegate { BoundaryArmourDistinctCopies(pool); }, "EDGE_ARMOUR_DISTINCT");
            Try(delegate { BoundarySynapseFallback(pool); }, "EDGE_SYNAPSE");
            Try(delegate { ProbeHealthClamp(pool); }, "PROBE_HEALTH");
            Try(delegate { ProbeArmourConsumed(pool); }, "PROBE_ARMOUR");
            Try(delegate { ProbeRemnantReject(pool); }, "PROBE_REMNANT");
            Try(delegate { SectionNegatives(pool); }, "NEG");
            Try(delegate { RegressionEarlierOwners(pool); }, "REG");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            foreach (var r in Rows) if (!Covered.Contains(r.Id)) { missing++; Debug.LogError(Tag + " GAP " + r.Id + " | 真实入口正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：表长/ids/truth/owner 单通道/旧主不相交（只查不执行）
    // ==================================================================
    static bool W2OwnsAny(CardDef c)
    {
        if (c == null) return false;
        bool owned = RuleCore.StructuredTimedStatBuffOwnsTacticForTest(c);
        foreach (var k in AllKeywords) owned |= RuleCore.StructuredTimedStatBuffOwnsKeywordForTest(c, k);
        foreach (var n in AllTriggers) owned |= RuleCore.StructuredTimedStatBuffOwnsTriggerForTest(c, n);
        return owned;
    }
    static bool OldOwnersAny(CardDef c)
    {
        if (c == null) return false;
        bool old = RuleCore.StructuredStatCostBuffOwnsTacticForTest(c);
        foreach (var k in AllKeywords)
        {
            old |= RuleCore.StructuredPilotOwnsKeywordForTest(c, k);
            old |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
            old |= RuleCore.StructuredStatCostBuffOwnsKeywordForTest(c, k);
        }
        foreach (var n in AllTriggers)
        {
            old |= RuleCore.StructuredPilotOwnsTriggerForTest(c, n);
            old |= RuleCore.StructuredDamageHealOwnsTriggerForTest(c, n);
            old |= RuleCore.StructuredStatCostBuffOwnsTriggerForTest(c, n);
        }
        old |= RuleCore.StructuredDamageHealOwnsTacticForTest(c) || RuleCore.StructuredDrawDeckOwnsTacticForTest(c);
        return old;
    }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(RuleCore.StructuredTimedStatBuffCountForTest == Rows.Length && Rows.Length == 16, "data.count.16", "runtime=" + RuleCore.StructuredTimedStatBuffCountForTest + " matrix=" + Rows.Length);
        var ids = RuleCore.StructuredTimedStatBuffIdsForTest();
        bool same = ids != null && ids.Length == Rows.Length && ids.Distinct().Count() == ids.Length;
        if (same) foreach (var r in Rows) same &= ids.Contains(r.Id);
        Ok(same, "data.idsMatchMatrix.unique", "n=" + (ids == null ? -1 : ids.Length));
        bool rawIds = originalTruth.Contains("\"id\":\"BL20\"") && originalTruth.Contains("\"id\":\"EC14\"") && originalTruth.Contains("\"id\":\"c06453b330af61745beb5fa567ba863e\"");
        Ok(rawIds, "data.rawTruth.containsWhitelistIds");

        int tacticN = Rows.Count(r => r.Lane == "tactic"), kwN = Rows.Count(r => r.Lane == "kw"), numN = Rows.Count(r => r.Lane == "num");
        int endN = Rows.Count(r => r.Expiry == EndKind), startN = Rows.Count(r => r.Expiry == StartKind);
        int negN = Rows.Count(r => r.M < 0 || r.R < 0 || r.A < 0 || r.H < 0), armN = Rows.Count(r => r.A != 0), hpN = Rows.Count(r => r.H != 0);
        Ok(tacticN == 8 && kwN == 7 && numN == 1, "data.familyCounts.tactic8.keyword7.numeric1", "tactic=" + tacticN + " kw=" + kwN + " num=" + numN);
        Ok(endN == 9 && startN == 7, "data.expiryCounts.untilEndOfTurn9.untilPlayerTurnStart7", "end=" + endN + " start=" + startN);
        Ok(negN == 4 && armN == 1 && hpN == 0, "data.deltaShape.negativeRows4.armourRow1.healthRows0", "neg=" + negN + " armour=" + armN + " health=" + hpN);
        Ok(RuleCore.StructuredStatCostBuffCountForTest == 30, "data.wave1CountUnchanged.30", "w1=" + RuleCore.StructuredStatCostBuffCountForTest);

        foreach (var r in Rows)
        {
            var card = Get(pool, r.Id);
            var t = CardAbilitiesTruth.Find(r.Id);
            bool truthOk = false; string got = "missing";
            if (card != null && t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0] != null && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0]; var b = lg != null ? lg.buff : null; var tc = lg != null ? lg.targetCriteria : null;
                if (b != null && tc != null)
                {
                    int wantEnd = r.Expiry == EndKind ? 1 : 0, wantStart = r.Expiry == StartKind ? 1 : 0;
                    truthOk = a.trigger == r.Trig && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == 0 && a.randomAbilityChoice == 0
                              && lg.chosenAbility == r.Ca && lg.playersAffected == r.Pa && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                              && b.buffType == 1 && b.meleeAttackChange == r.M && b.rangeAttackChange == r.R && b.armourChange == r.A && b.healthChange == r.H
                              && b.untilEndOfTurn == wantEnd && b.untilPlayerTurnStart == wantStart && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                              && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.doNotStack == 0 && b.markOfChaosType == 0 && b.costChange == 0
                              && b.meleeAttackValueOptions == 0 && b.rangeAttackValueOptions == 0 && b.armourValueOptions == 0 && b.healthValueOptions == 0 && b.costValueOptions == 0 && b.randomValueChange == 0
                              && tc.targetsAffected == r.Ta && tc.friendlyUnits == r.Friendly && tc.enemyUnits == r.Enemy && tc.includeHero == r.Hero && tc.includeMinions == r.Minions
                              && tc.includeSelf == r.Self && tc.keywordFilter == r.KwFilter && tc.traitsFilter == r.TraitsFilter && tc.conditionsFilter == 0 && tc.maxTargets == 0;
                    got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " type=" + b.buffType + " m/r/a/h=" + b.meleeAttackChange + "/" + b.rangeAttackChange + "/" + b.armourChange + "/" + b.healthChange
                          + " until(end/playerStart/enemyStart/following/nextAtk)=" + b.untilEndOfTurn + "/" + b.untilPlayerTurnStart + "/" + b.untilEnemyTurnStart + "/" + b.untilFollowingPlayerTurnStart + "/" + b.untilNextAttack
                          + " ta=" + tc.targetsAffected + " fr/en/hero/min/self/kw/tr=" + tc.friendlyUnits + "/" + tc.enemyUnits + "/" + tc.includeHero + "/" + tc.includeMinions + "/" + tc.includeSelf + "/" + tc.keywordFilter + "/" + tc.traitsFilter;
                }
            }
            Ok(card != null && truthOk, "data.truth." + r.Id, got);

            bool okKw = true, okTr = true;
            if (card != null)
            {
                foreach (var k in AllKeywords) okKw &= RuleCore.StructuredTimedStatBuffOwnsKeywordForTest(card, k) == (r.Lane == "kw" && string.Equals(k, r.Keyword, StringComparison.Ordinal));
                foreach (var n in AllTriggers) okTr &= RuleCore.StructuredTimedStatBuffOwnsTriggerForTest(card, n) == (r.Lane != "tactic" && n == r.Trig);
            }
            bool tacOwned = card != null && RuleCore.StructuredTimedStatBuffOwnsTacticForTest(card);
            bool laneOk = okKw && okTr && tacOwned == (r.Lane == "tactic");
            if (r.Lane == "tactic")
            {
                var probe = PlaceReady(Ctx(pool, 11), 0, 2, Body("B03W2_BODYPROBE", 3, 3, 10));
                bool bodyPlain = card != null && RuleCore.StructuredTimedStatBuffOwnsTacticBodyForTest(card, null) && RuleCore.StructuredTimedStatBuffOwnsTacticBodyForTest(card, probe);
                bool autoExpect = r.Ta == 10;
                bool autoOk = card != null && RuleCore.StructuredTimedStatBuffTacticIsAutoAllForTest(card, null) == autoExpect && RuleCore.StructuredTimedStatBuffTacticIsAutoAllForTest(card, probe) == autoExpect;
                laneOk &= bodyPlain && autoOk;
            }
            Ok(card != null && laneOk, "data.owner." + r.Id + "." + r.Lane + "." + r.Trig, "keywordOnly=" + okKw + " triggerOnly=" + okTr + " tactic=" + tacOwned);
            Ok(card != null && !OldOwnersAny(card) && !RuleCore.StructuredStatCostBuffOwnsTacticForTest(card), "data.oldOwners.disjoint." + r.Id, "oldOrW1OwnsAny=" + OldOwnersAny(card));
        }
        bool w1Disjoint = true; string bad = "";
        foreach (var id in RuleCore.StructuredStatCostBuffIdsForTest())
        {
            var c = Get(pool, id);
            if (c == null || W2OwnsAny(c)) { w1Disjoint = false; bad += " " + id; }
        }
        Ok(w1Disjoint, "data.wave1.30ids.notOwnedByWave2", bad);
        Ok(TimedExec == 0 && ScbExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0, "data.ownershipChecks.didNotExecute", Counters());
    }

    // ==================================================================
    //  A · 战术正文路 8 行：真 PlayCard + 真 EndTurn/BeginTurn
    // ==================================================================
    static void TacticPositive(List<CardDef> pool, Mat r)
    {
        switch (r.Id)
        {
            case "4d4b9170663891f488c0e96ee8e55ba1": Tactic4d4b(pool, r); break;
            case "TL33": TacticTl33(pool, r); break;
            case "TAU52": TacticTau52(pool, r); break;
            case "DA53": TacticDa53(pool, r); break;
            case "GSC58": TacticGsc58(pool, r); break;
            case "b551c8351ebe5784faf9912b573eaf93": TacticB551(pool, r); break;
            case "SW45": TacticSw45(pool, r); break;
            case "c06453b330af61745beb5fa567ba863e": TacticC064(pool, r); break;
            default: Ok(false, "tactic." + r.Id + ".noFixture", "missing"); break;
        }
    }

    // 4d4b Murderous Hurricane：ca30 ta30 点定友方单位 近战+2 this turn。
    static void Tactic4d4b(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1201); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var tgt = PlaceReady(ctx, 0, 2, Body("B475_4D4B_TGT", 3, 3, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("B475_4D4B_ALLY", 3, 3, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_4D4B_FOE", 3, 3, 20));
        Snap tb = Snap.Of(tgt), ab = Snap.Of(ally), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(tgt, tb, 2, 0, 0, 0) && OwnedBuffs(tgt) == 1 && Delta(ally, ab, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0)
                       && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(ally) == 0 && OwnedBuffs(foe) == 0;
        EndAndPump(ctx);
        bool expired = Same(tgt, tb) && OwnedBuffs(tgt) == 0;
        Ok(card != null && applied && expired, "4d4b.MurderousHurricane.tactic.realPlay.ta30.friendlyUnit.meleePlus2.untilEndOfTurn.expiresAtTurnEnd",
           "name=" + (card == null ? "null" : card.Name) + " code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | chosen " + Ds(tgt, tb) + " expect=(+2,0,0,0,0) ally " + Ds(ally, ab) + " foe " + Ds(foe, fb) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " afterEnd active=" + ctx.Active + " back=" + Same(tgt, tb) + " owned=" + OwnedBuffs(tgt));
        Covered.Add(r.Id);
    }

    // TL33 Adrenal Surge：ca30 ta30 点定友方单位 近战+2 远程+2 this turn（一条记录两属性 → 本引擎两条 TempBuff）。
    static void TacticTl33(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1202); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var tgt = PlaceReady(ctx, 0, 2, Body("B475_TL33_TGT", 3, 3, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("B475_TL33_ALLY", 5, 1, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_TL33_FOE", 3, 3, 20));
        Snap tb = Snap.Of(tgt), ab = Snap.Of(ally), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(tgt, tb, 2, 2, 0, 0) && OwnedBuffs(tgt) == 2 && Delta(ally, ab, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0)
                       && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(ally) == 0 && OwnedBuffs(foe) == 0;
        EndAndPump(ctx);
        bool expired = Same(tgt, tb) && OwnedBuffs(tgt) == 0;
        Ok(card != null && applied && expired, "TL33.AdrenalSurge.tactic.realPlay.ta30.friendlyUnit.meleePlus2.rangedPlus2.untilEndOfTurn.expiresAtTurnEnd",
           "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | chosen " + Ds(tgt, tb) + " expect=(+2,+2,0,0,0) ownedEntries=" + OwnedBuffs(tgt) + "/2 ally " + Ds(ally, ab) + " foe " + Ds(foe, fb) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " afterEnd back=" + Same(tgt, tb) + " owned=" + OwnedBuffs(tgt));
        Covered.Add(r.Id);
    }

    // TAU52 Storm of Fire：ca30 ta10 己方 units（含 hero + 随从，不含敌）远程+2 this turn。chosen=null（truth 自动全体）。
    static void TacticTau52(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1203); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = PlaceReady(ctx, 0, 2, Body("B475_TAU52_A", 3, 3, 20));
        var b = PlaceReady(ctx, 0, 3, Body("B475_TAU52_B", 4, 1, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_TAU52_FOE", 3, 3, 20));
        Snap ab = Snap.Of(a), bb = Snap.Of(b), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(a, ab, 0, 2, 0, 0) && Delta(b, bb, 0, 2, 0, 0) && Delta(ps.Warlord, w0, 0, 2, 0, 0)
                       && OwnedBuffs(a) == 1 && OwnedBuffs(b) == 1 && OwnedBuffs(ps.Warlord) == 1
                       && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(foe) == 0 && OwnedBuffs(os.Warlord) == 0;
        EndAndPump(ctx);
        bool expired = Same(a, ab) && Same(b, bb) && Same(ps.Warlord, w0) && OwnedBuffs(a) == 0 && OwnedBuffs(b) == 0 && OwnedBuffs(ps.Warlord) == 0 && Same(foe, fb);
        Ok(card != null && applied && expired, "TAU52.StormOfFire.tactic.realPlay.ta10.friendlyUnitsInclHero.rangedPlus2.untilEndOfTurn.expiresAtTurnEnd",
           "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | A " + Ds(a, ab) + " B " + Ds(b, bb) + " ownW " + Ds(ps.Warlord, w0) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, w1) + " owned=" + OwnedBuffs(a) + "/" + OwnedBuffs(b) + "/" + OwnedBuffs(ps.Warlord) + " afterEnd back=" + Same(a, ab) + "/" + Same(b, bb) + "/" + Same(ps.Warlord, w0));
        Covered.Add(r.Id);
    }

    // DA53 Steadfast Warriors：ca30 ta10 己方 hero+随从 护甲+2 untilPlayerTurnStart。打印护甲 base1 的 A 回 1、base0 的 B/督军回 0；并钉原版“同实体回手重放合并漏 armorChange”边界另测。
    static void TacticDa53(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1204); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = PlaceReady(ctx, 0, 2, Body("B475_DA53_A_ARM1", 3, 3, 20, armour: 1));
        var b = PlaceReady(ctx, 0, 3, Body("B475_DA53_B_ARM0", 4, 1, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_DA53_FOE", 3, 3, 20));
        Snap ab = Snap.Of(a), bb = Snap.Of(b), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(a, ab, 0, 0, 2, 0) && a.Armor == ab.Arm + 2 && a.KwValue("armour") == ab.Arm + 2
                       && Delta(b, bb, 0, 0, 2, 0) && b.Armor == 2 && b.KwValue("armour") == 2
                       && Delta(ps.Warlord, w0, 0, 0, 2, 0) && ps.Warlord.Armor == w0.Arm + 2
                       && OwnedBuffs(a) == 1 && OwnedBuffs(b) == 1 && OwnedBuffs(ps.Warlord) == 1
                       && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(foe) == 0 && OwnedBuffs(os.Warlord) == 0;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(a, ab, 0, 0, 2, 0) && Delta(b, bb, 0, 0, 2, 0) && Delta(ps.Warlord, w0, 0, 0, 2, 0) && OwnedBuffs(a) == 1 && OwnedBuffs(b) == 1,
            () => Same(a, ab) && Same(b, bb) && Same(ps.Warlord, w0) && a.Armor == ab.Arm && a.KwValue("armour") == ab.Arm && b.Armor == 0 && b.KwValue("armour") == 0 && OwnedBuffs(a) == 0 && OwnedBuffs(b) == 0 && OwnedBuffs(ps.Warlord) == 0);
        Ok(card != null && applied && held, "DA53.SteadfastWarriors.tactic.realPlay.ta10.friendlyUnitsInclHero.armourPlus2.untilCasterNextTurnStart.heldThroughEnemyTurn.exactRevertKeepsBaseArmour",
           "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | A(arm1) " + Ds(a, ab) + " A.Armor=" + a.Armor + " kw=" + a.KwValue("armour") + " B " + Ds(b, bb) + " ownW " + Ds(ps.Warlord, w0) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, w1) + " heldThroughEnemyTurnUntilCasterStart=" + held);
        Covered.Add(r.Id);
    }

    // GSC58 Gestalt Energy：ca30 ta10 己方 hero+随从 近战+2 untilPlayerTurnStart。
    static void TacticGsc58(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1205); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = PlaceReady(ctx, 0, 2, Body("B475_GSC58_A", 3, 3, 20));
        var b = PlaceReady(ctx, 0, 3, Body("B475_GSC58_B", 4, 1, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_GSC58_FOE", 3, 3, 20));
        Snap ab = Snap.Of(a), bb = Snap.Of(b), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(a, ab, 2, 0, 0, 0) && Delta(b, bb, 2, 0, 0, 0) && Delta(ps.Warlord, w0, 2, 0, 0, 0)
                       && OwnedBuffs(a) == 1 && OwnedBuffs(b) == 1 && OwnedBuffs(ps.Warlord) == 1
                       && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(foe) == 0 && OwnedBuffs(os.Warlord) == 0;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(a, ab, 2, 0, 0, 0) && Delta(b, bb, 2, 0, 0, 0) && Delta(ps.Warlord, w0, 2, 0, 0, 0) && OwnedBuffs(a) == 1 && OwnedBuffs(ps.Warlord) == 1,
            () => Same(a, ab) && Same(b, bb) && Same(ps.Warlord, w0) && OwnedBuffs(a) == 0 && OwnedBuffs(b) == 0 && OwnedBuffs(ps.Warlord) == 0);
        Ok(card != null && applied && held, "GSC58.GestaltEnergy.tactic.realPlay.ta10.friendlyUnitsInclHero.meleePlus2.untilCasterNextTurnStart.notRemovedAtEnemyTurnStart",
           "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | A " + Ds(a, ab) + " B " + Ds(b, bb) + " ownW " + Ds(ps.Warlord, w0) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, w1) + " owned=" + OwnedBuffs(a) + "/" + OwnedBuffs(b) + "/" + OwnedBuffs(ps.Warlord) + " heldThroughEnemyTurnUntilCasterStart=" + held);
        Covered.Add(r.Id);
    }

    // b551 Tempest's Wrath：ca30 ta30 点定敌方 troop 远程-2 untilPlayerTurnStart（施放者=P0；目标=P1 的兵 → 敌方回合开始不撤，P0 下个回合开始才撤）。
    static void TacticB551(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1206); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var tgt = PlaceReady(ctx, 1, 2, Body("B475_B551_ENEMY_TGT", 5, 5, 20));
        var other = PlaceReady(ctx, 1, 3, Body("B475_B551_ENEMY_OTHER", 4, 4, 20));
        var ally = PlaceReady(ctx, 0, 2, Body("B475_B551_ALLY", 4, 4, 20));
        Snap tb = Snap.Of(tgt), ob = Snap.Of(other), ab = Snap.Of(ally), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(tgt, tb, 0, -2, 0, 0) && tgt.RangedAttack == tb.Rng - 2 && OwnedBuffs(tgt) == 1
                       && Delta(other, ob, 0, 0, 0, 0) && Delta(ally, ab, 0, 0, 0, 0) && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(other) == 0 && OwnedBuffs(ally) == 0 && OwnedBuffs(os.Warlord) == 0;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(tgt, tb, 0, -2, 0, 0) && OwnedBuffs(tgt) == 1,
            () => Same(tgt, tb) && OwnedBuffs(tgt) == 0);
        Ok(card != null && applied && held, "b551.TempestsWrath.tactic.realPlay.ta30.enemyTroop.rangedMinus2.untilCasterNextTurnStart.targetIsEnemyStillExpiresAtCasterTurnStart",
           "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | enemy target(base5/5) " + Ds(tgt, tb) + " otherEnemy " + Ds(other, ob) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " owned=" + OwnedBuffs(tgt) + " heldThroughEnemyTurnUntilCasterStart=" + held);
        Covered.Add(r.Id);
    }

    // SW45 Unbridled Fury：ca30 ta10 己方 Infantry(keywordFilter5；不含督军/非步兵) +2近战 −2远程 untilPlayerTurnStart。合成兵带 AttachKeywordId(5)，不走 subtype 兜底。
    static void TacticSw45(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1207); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var infA = PlaceReady(ctx, 0, 2, KeywordBody("B475_SW45_INF_A", 5, 5, 6, 6));      // base atk5 rng6 → +2/−2 ⇒ 7/4
        var infB = PlaceReady(ctx, 0, 3, KeywordBody("B475_SW45_INF_B", 5, 4, 3, 4));      // base atk4 rng3 → 6/1
        var veh = PlaceReady(ctx, 0, 1, KeywordBody("B475_SW45_VEHICLE", 10, 8, 8, 8));    // 非 Infantry：Vehicle 不动
        var foe = PlaceReady(ctx, 1, 2, KeywordBody("B475_SW45_ENEMY_INF", 5, 3, 3, 20));  // 敌方 Infantry 不动
        Snap ib = Snap.Of(infA), jb = Snap.Of(infB), vb = Snap.Of(veh), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(infA, ib, 2, -2, 0, 0) && Delta(infB, jb, 2, -2, 0, 0) && infA.Attack == 7 && infA.RangedAttack == 4 && infB.Attack == 6 && infB.RangedAttack == 1
                       && OwnedBuffs(infA) == 2 && OwnedBuffs(infB) == 2
                       && Delta(veh, vb, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(veh) == 0 && OwnedBuffs(foe) == 0 && OwnedBuffs(ps.Warlord) == 0;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(infA, ib, 2, -2, 0, 0) && Delta(infB, jb, 2, -2, 0, 0) && OwnedBuffs(infA) == 2 && OwnedBuffs(infB) == 2 && Delta(veh, vb, 0, 0, 0, 0),
            () => Same(infA, ib) && Same(infB, jb) && Same(veh, vb) && OwnedBuffs(infA) == 0 && OwnedBuffs(infB) == 0);
        Ok(card != null && applied && held, "SW45.UnbridledFury.tactic.realPlay.ta10.friendlyInfantryOnly.meleePlus2.rangedMinus2.untilCasterNextTurnStart.exactRevert",
           "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | infA(kw5,5/6) " + Ds(infA, ib) + " infB(kw5,4/3) " + Ds(infB, jb) + " veh(kw10) " + Ds(veh, vb) + " enemyInf " + Ds(foe, fb) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " owned=" + OwnedBuffs(infA) + "/" + OwnedBuffs(infB) + " heldThroughEnemyTurnUntilCasterStart=" + held);
        Covered.Add(r.Id);
    }

    // c064 Lord Commander：ca30 ta10 己方 hero+随从 近战+1 远程+1 untilPlayerTurnStart（truth Ephemeral 只是卡自身关键词，与本行数值无关）。
    static void TacticC064(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1208); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var a = PlaceReady(ctx, 0, 2, Body("B475_C064_A", 3, 3, 20));
        var b = PlaceReady(ctx, 0, 3, Body("B475_C064_B", 4, 1, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_C064_FOE", 3, 3, 20));
        Snap ab = Snap.Of(a), bb = Snap.Of(b), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool applied = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                       && OnlyTimed(1) && Delta(a, ab, 1, 1, 0, 0) && Delta(b, bb, 1, 1, 0, 0) && Delta(ps.Warlord, w0, 1, 1, 0, 0)
                       && OwnedBuffs(a) == 2 && OwnedBuffs(b) == 2 && OwnedBuffs(ps.Warlord) == 2
                       && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(foe) == 0 && OwnedBuffs(os.Warlord) == 0;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(a, ab, 1, 1, 0, 0) && Delta(b, bb, 1, 1, 0, 0) && Delta(ps.Warlord, w0, 1, 1, 0, 0) && OwnedBuffs(a) == 2 && OwnedBuffs(ps.Warlord) == 2,
            () => Same(a, ab) && Same(b, bb) && Same(ps.Warlord, w0) && OwnedBuffs(a) == 0 && OwnedBuffs(b) == 0 && OwnedBuffs(ps.Warlord) == 0);
        Ok(card != null && applied && held, "c064.LordCommander.tactic.realPlay.ta10.friendlyUnitsInclHero.meleePlus1.rangedPlus1.untilCasterNextTurnStart.exactRevert",
           "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " | A " + Ds(a, ab) + " B " + Ds(b, bb) + " ownW " + Ds(ps.Warlord, w0) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, w1) + " owned=" + OwnedBuffs(a) + "/" + OwnedBuffs(b) + "/" + OwnedBuffs(ps.Warlord) + " heldThroughEnemyTurnUntilCasterStart=" + held);
        Covered.Add(r.Id);
    }

    // ==================================================================
    //  B/C · 兵种路：真实派发入口
    // ==================================================================
    // BL20 Child of Torment：trigger 60 UnitDamaged（无关键词映射）→ FireTriggerByNumberForTest → 本波数值触发 owner。ca40 self 远程+1 this turn。
    static void UnitBl20NumericPositive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1301); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B475_BL20_ALLY", 3, 3, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_BL20_FOE", 5, 5, 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerByNumberForTest(ctx, carrier, 60, 0, 2, actingCard: foe, targetCard: carrier); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && carrier != null && fired && OnlyTimed(1) && Delta(carrier, cb, 0, 1, 0, 0) && carrier.RangedAttack == cb.Rng + 1 && carrier.Attack == cb.Atk && OwnedBuffs(carrier) == 1
                       && Delta(ally, ab, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(ally) == 0 && OwnedBuffs(foe) == 0;
        EndAndPump(ctx);
        bool expired = Same(carrier, cb) && OwnedBuffs(carrier) == 0;
        Ok(applied && expired, "BL20.ChildOfTorment.trigger60.UnitDamaged.numericDispatch.self.rangedPlus1.untilEndOfTurn.expiresAtTurnEnd",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " expect=(0,+1,0,0,0) owned=" + OwnedBuffs(carrier) + "/1 ally " + Ds(ally, ab) + " foe " + Ds(foe, fb) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " afterEnd back=" + Same(carrier, cb) + " owned=" + OwnedBuffs(carrier));
        Covered.Add(r.Id);
    }

    // TAU71(rally)/UM78(codex)/UM9(codex)：ca40 buffSelf，只给载体自己；Keyword 真实映射 FireTriggerAtForTest → ExecuteStructuredPilotKeyword。
    static void UnitSelfKeywordPositive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1302); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B475_" + r.Id + "_ALLY", 3, 3, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_" + r.Id + "_FOE", 5, 5, 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && carrier != null && fired && OnlyTimed(1) && Delta(carrier, cb, r.M, r.R, r.A, r.H) && OwnedBuffs(carrier) == PerHitEntries(r)
                       && Delta(ally, ab, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(ally) == 0 && OwnedBuffs(foe) == 0;
        EndAndPump(ctx);
        bool expired = Same(carrier, cb) && OwnedBuffs(carrier) == 0;
        Ok(applied && expired, r.Id + ".self." + r.Keyword + ".keywordDispatch.ca40.onlyCarrier.exactDelta.untilEndOfTurn.expiresAtTurnEnd",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " expect=(" + r.M + "," + r.R + "," + r.A + "," + r.H + ") owned=" + OwnedBuffs(carrier) + "/" + PerHitEntries(r) + " ally " + Ds(ally, ab) + " foe " + Ds(foe, fb) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " afterEnd back=" + Same(carrier, cb) + " owned=" + OwnedBuffs(carrier));
        Covered.Add(r.Id);
    }

    // EC16 Screamer Kakophonist：Rally → chosen 敌方单位 近战−4 远程−4 this turn。只打点定敌人；己方/其他敌人/督军不动；EndTurn(P0) 即撤。
    static void UnitEc16Positive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1303); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B475_EC16_ALLY", 4, 4, 20));
        var target = PlaceReady(ctx, 1, 2, Body("B475_EC16_TARGET", 5, 5, 20));
        var otherEnemy = PlaceReady(ctx, 1, 3, Body("B475_EC16_OTHER", 4, 4, 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), tb = Snap.Of(target), ob = Snap.Of(otherEnemy), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2, target); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && carrier != null && target != null && fired && OnlyTimed(1) && Delta(target, tb, -4, -4, 0, 0) && target.Attack == 1 && target.RangedAttack == 1 && OwnedBuffs(target) == 2
                       && Delta(carrier, cb, 0, 0, 0, 0) && Delta(ally, ab, 0, 0, 0, 0) && Delta(otherEnemy, ob, 0, 0, 0, 0) && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(carrier) == 0 && OwnedBuffs(ally) == 0 && OwnedBuffs(otherEnemy) == 0 && OwnedBuffs(os.Warlord) == 0;
        EndAndPump(ctx);
        bool expired = Same(target, tb) && OwnedBuffs(target) == 0;
        Ok(applied && expired, "EC16.ScreamerKakophonist.rally.keywordDispatch.ta30.chosenEnemy.minus4Melee.minus4Ranged.untilEndOfTurn.expiresAtCastersTurnEnd",
           "fired=" + fired + " " + Counters() + " | target(base5/5) " + Ds(target, tb) + " expect=(-4,-4,0,0,0) owned=" + OwnedBuffs(target) + "/2 carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " otherEnemy " + Ds(otherEnemy, ob) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " afterEnd active=" + ctx.Active + " back=" + Same(target, tb) + " owned=" + OwnedBuffs(target));
        Covered.Add(r.Id);
    }

    // UM57 Primaris Invader：Codex → 己方 Vehicles（keywordFilter10，含 self 若自己是载具）远程+1 this turn。合成友方 Vehicle/非载具 AttachKeywordId 精确区分。
    static void UnitUm57Positive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1304); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);                                         // 真池 UM57：KeywordId=10 Vehicle
        var vehAlly = PlaceReady(ctx, 0, 3, KeywordBody("B475_UM57_ALLY_VEHICLE", 10, 8, 8, 8));
        var infAlly = PlaceReady(ctx, 0, 1, KeywordBody("B475_UM57_ALLY_INFANTRY", 5, 5, 6, 6));
        var foeVeh = PlaceReady(ctx, 1, 2, KeywordBody("B475_UM57_ENEMY_VEHICLE", 10, 7, 7, 20)); // 敌方载具不命中
        Snap cb = Snap.Of(carrier), vb = Snap.Of(vehAlly), ib = Snap.Of(infAlly), fb = Snap.Of(foeVeh), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && carrier != null && fired && OnlyTimed(1) && Delta(carrier, cb, 0, 1, 0, 0) && Delta(vehAlly, vb, 0, 1, 0, 0) && OwnedBuffs(carrier) == 1 && OwnedBuffs(vehAlly) == 1
                       && Delta(infAlly, ib, 0, 0, 0, 0) && Delta(foeVeh, fb, 0, 0, 0, 0) && Delta(ps.Warlord, w0, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(infAlly) == 0 && OwnedBuffs(foeVeh) == 0 && OwnedBuffs(ps.Warlord) == 0;
        EndAndPump(ctx);
        bool expired = Same(carrier, cb) && Same(vehAlly, vb) && OwnedBuffs(carrier) == 0 && OwnedBuffs(vehAlly) == 0;
        Ok(applied && expired, "UM57.PrimarisInvader.codex.keywordDispatch.ca30.ta10.friendlyVehiclesInclSelf.rangedPlus1.untilEndOfTurn.expiresAtTurnEnd",
           "fired=" + fired + " " + Counters() + " | carrier(kw" + (card == null ? "?" : card.KeywordId.ToString()) + ") " + Ds(carrier, cb) + " allyVehicle(kw10) " + Ds(vehAlly, vb) + " allyInfantry(kw5) " + Ds(infAlly, ib) + " enemyVehicle " + Ds(foeVeh, fb) + " ownW " + Ds(ps.Warlord, w0) + " foeW " + Ds(os.Warlord, w1) + " owned=" + OwnedBuffs(carrier) + "/" + OwnedBuffs(vehAlly) + " afterEnd back=" + Same(carrier, cb) + "/" + Same(vehAlly, vb) + " owned=" + OwnedBuffs(carrier) + "/" + OwnedBuffs(vehAlly));
        Covered.Add(r.Id);
    }

    // EC14 Varius：Stimulation(710) → ca30 ta10 敌方全体 hero+随从 近战−1 远程−1 untilPlayerTurnStart。归属关键：施放者=P0；挂在敌方(P1)单位与敌方督军上，P1 回合开始不撤，P0 下个回合开始才撤。
    static void UnitEc14Positive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1305); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B475_EC14_ALLY", 4, 4, 20));
        var foeA = PlaceReady(ctx, 1, 2, Body("B475_EC14_FOE_A", 3, 3, 20));
        var foeB = PlaceReady(ctx, 1, 3, Body("B475_EC14_FOE_B", 5, 4, 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fa = Snap.Of(foeA), fb = Snap.Of(foeB), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && carrier != null && fired && OnlyTimed(1)
                       && Delta(foeA, fa, -1, -1, 0, 0) && Delta(foeB, fb, -1, -1, 0, 0) && Delta(os.Warlord, w1, -1, -1, 0, 0)
                       && OwnedBuffs(foeA) == 2 && OwnedBuffs(foeB) == 2 && OwnedBuffs(os.Warlord) == 2
                       && Delta(carrier, cb, 0, 0, 0, 0) && Delta(ally, ab, 0, 0, 0, 0) && Delta(ps.Warlord, w0, 0, 0, 0, 0) && OwnedBuffs(carrier) == 0 && OwnedBuffs(ally) == 0 && OwnedBuffs(ps.Warlord) == 0;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(foeA, fa, -1, -1, 0, 0) && Delta(foeB, fb, -1, -1, 0, 0) && Delta(os.Warlord, w1, -1, -1, 0, 0) && OwnedBuffs(foeA) == 2 && OwnedBuffs(os.Warlord) == 2 && Delta(carrier, cb, 0, 0, 0, 0),
            () => Same(foeA, fa) && Same(foeB, fb) && Same(os.Warlord, w1) && OwnedBuffs(foeA) == 0 && OwnedBuffs(foeB) == 0 && OwnedBuffs(os.Warlord) == 0);
        Ok(card != null && applied && held, "EC14.Varius.stimulation710.keywordDispatch.ca30.ta10.enemyUnitsInclEnemyWarlord.minus1Minus1.untilPlayerTurnStart.expiresAtCastersNextTurnStartNotEnemyStart",
           "fired=" + fired + " " + Counters() + " | enemyA " + Ds(foeA, fa) + " enemyB " + Ds(foeB, fb) + " enemyW " + Ds(os.Warlord, w1) + " expect=(-1,-1,0,0,0) owned=" + OwnedBuffs(foeA) + "/" + OwnedBuffs(foeB) + "/" + OwnedBuffs(os.Warlord) + " carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, w0) + " heldThroughEnemyTurnUntilCasterStart=" + held);
        Covered.Add(r.Id);
    }

    // GSC24 Nexos：Artifice(560) → ca30 ta10 己方 hero+随从+self 近战+1 untilPlayerTurnStart。敌方/敌方督军不动；P1 回合开始不撤、P0 下个回合开始才撤（含督军）。
    static void UnitGsc24Positive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, 1306); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B475_GSC24_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_GSC24_FOE", 4, 4, 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), w0 = Snap.Of(ps.Warlord), w1 = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && carrier != null && fired && OnlyTimed(1)
                       && Delta(carrier, cb, 1, 0, 0, 0) && Delta(ally, ab, 1, 0, 0, 0) && Delta(ps.Warlord, w0, 1, 0, 0, 0)
                       && OwnedBuffs(carrier) == 1 && OwnedBuffs(ally) == 1 && OwnedBuffs(ps.Warlord) == 1
                       && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, w1, 0, 0, 0, 0) && OwnedBuffs(foe) == 0 && OwnedBuffs(os.Warlord) == 0;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(carrier, cb, 1, 0, 0, 0) && Delta(ally, ab, 1, 0, 0, 0) && Delta(ps.Warlord, w0, 1, 0, 0, 0) && OwnedBuffs(carrier) == 1 && OwnedBuffs(ally) == 1 && OwnedBuffs(ps.Warlord) == 1,
            () => Same(carrier, cb) && Same(ally, ab) && Same(ps.Warlord, w0) && OwnedBuffs(carrier) == 0 && OwnedBuffs(ally) == 0 && OwnedBuffs(ps.Warlord) == 0);
        Ok(card != null && applied && held, "GSC24.Nexos.artifice560.keywordDispatch.ca30.ta10.friendlyUnitsInclHeroAndSelf.meleePlus1.untilPlayerTurnStart.expiresAtCastersNextTurnStart",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, w0) + " expect=(+1,0,0,0,0) owned=" + OwnedBuffs(carrier) + "/" + OwnedBuffs(ally) + "/" + OwnedBuffs(ps.Warlord) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, w1) + " heldThroughEnemyTurnUntilCasterStart=" + held);
        Covered.Add(r.Id);
    }

    // ==================================================================
    //  边界
    // ==================================================================
    // 负值投影夹 0 且到期恢复：EC16 (−4/−4) 打在 base atk3/rng3 上 ⇒ 0/0；结束后精确回 3/3。
    static void BoundaryNegativeFloorAndRecover(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1401); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "EC16"));
        var weak = PlaceReady(ctx, 1, 2, Body("B475_EC16_WEAK_3_3", 3, 3, 20));
        Snap wb = Snap.Of(weak);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 2, weak); RuleCore.PumpActionQueues(ctx);
        bool floored = fired && OnlyTimed(1) && weak.Attack == 0 && weak.RangedAttack == 0 && weak.Health == wb.Hp && weak.MaxHealth == wb.Max && weak.Armor == wb.Arm && OwnedBuffs(weak) == 2;
        EndAndPump(ctx);
        bool recovered = Same(weak, wb) && OwnedBuffs(weak) == 0;
        Ok(floored && recovered, "EDGE.EC16.negative.minus4on3_3.clampsAtZeroWhileActive.recoversToBaseExactlyOnExpiry",
           "fired=" + fired + " " + Counters() + " | base(3,3,hp" + wb.Hp + ") active=" + weak.Attack + "/" + weak.RangedAttack + " recovered=" + Ds(weak, wb) + " owned=" + OwnedBuffs(weak));
    }

    // 同源同回合重复：BL20 一回合内 UnitDamaged 两次 ⇒ 远程 +1 再 +1（原版并进同一记录 range+=2；本引擎两条 TempBuff 求和）；回合末一次扫清回 base。
    static void BoundaryRepeatBl20SameTurn(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1402); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "BL20"));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_BL20_REPEAT_FOE", 5, 5, 20));
        Snap cb = Snap.Of(carrier);
        bool f1 = RuleCore.FireTriggerByNumberForTest(ctx, carrier, 60, 0, 2, actingCard: foe, targetCard: carrier); RuleCore.PumpActionQueues(ctx);
        bool after1 = f1 && carrier.RangedAttack == cb.Rng + 1 && OwnedBuffs(carrier) == 1 && TimedExec == 1;
        Snap c1 = Snap.Of(carrier);
        bool f2 = RuleCore.FireTriggerByNumberForTest(ctx, carrier, 60, 0, 2, actingCard: foe, targetCard: carrier); RuleCore.PumpActionQueues(ctx);
        bool after2 = f2 && Delta(carrier, cb, 0, 2, 0, 0) && Delta(carrier, c1, 0, 1, 0, 0) && carrier.RangedAttack == cb.Rng + 2 && OwnedBuffs(carrier) == 2 && OnlyTimed(2) && carrier.Attack == cb.Atk;
        EndAndPump(ctx);
        bool expired = Same(carrier, cb) && OwnedBuffs(carrier) == 0;
        Ok(after1 && after2 && expired, "EDGE.repeat.BL20.sameSourceTwiceSameTurn.rangedPlus1ThenPlus2.stacksWhileActive.singleTurnEndClearsAll",
           "fired=" + f1 + "/" + f2 + " " + Counters() + " | base rng=" + cb.Rng + " after1 " + Ds(carrier, c1) + " owned=" + OwnedBuffs(carrier) + " after2 " + Ds(carrier, cb) + " expected(+2) owned=" + OwnedBuffs(carrier) + " afterEnd=" + Ds(carrier, cb) + " owned=" + OwnedBuffs(carrier));
    }

    // 不同时长同目标并存：b551 (−2 远程 untilPlayerTurnStart) 先挂在敌方目标，再 EC16 (−4/−4 untilEndOfTurn) 同目标。
    // P0 回合内：近战 5−4=1，远程 5−4−2=−1→投影夹 0；P0 回合末只撤 EC16 ⇒ 近战回 5、远程 5−2=3（b551 仍在）；整个 P1 回合保持 3；P0 下个回合开始 b551 才撤 ⇒ 5/5。
    static void BoundaryOverlapDifferentTiming(List<CardDef> pool)
    {
        ResetCounters();
        var cardB = Get(pool, "b551c8351ebe5784faf9912b573eaf93");
        var ctx = Ctx(pool, 1403); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "EC16"));
        var target = PlaceReady(ctx, 1, 2, Body("B475_OVERLAP_TGT", 5, 5, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("B475_OVERLAP_ALLY", 4, 4, 20));
        Snap tb = Snap.Of(target), ab = Snap.Of(ally);
        ps.Hand.Add(ctx.NewInstance(cardB));
        int codeB = RuleCore.PlayCard(ctx, 0, 0, -1, target); RuleCore.PumpActionQueues(ctx);
        bool onlyB = codeB == RuleCodes.OK && TimedExec == 1 && Delta(target, tb, 0, -2, 0, 0) && target.RangedAttack == 3 && OwnedBuffs(target) == 1;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 2, target); RuleCore.PumpActionQueues(ctx);
        bool both = fired && OnlyTimed(2) && target.Attack == tb.Atk - 4 && target.RangedAttack == 0 && target.Health == tb.Hp && target.MaxHealth == tb.Max && target.Armor == tb.Arm && OwnedBuffs(target) == 3 && Delta(ally, ab, 0, 0, 0, 0);
        EndAndPump(ctx);   // P0 回合末：只撤 EC16 的 untilEndOfTurn 两条
        bool afterCasterEnd = ctx.Active == 1 && Delta(target, tb, 0, -2, 0, 0) && target.Attack == 5 && target.RangedAttack == 3 && OwnedBuffs(target) == 1 && OwnedBuffs(ally) == 0 && Delta(ally, ab, 0, 0, 0, 0);
        BeginAndPump(ctx); // P1（目标所属方/敌方）回合开始：b551 是 untilPlayerTurnStart(施放者P0) ⇒ 不撤
        bool atEnemyStart = Delta(target, tb, 0, -2, 0, 0) && target.RangedAttack == 3 && OwnedBuffs(target) == 1;
        EndAndPump(ctx);   // P1 回合末：untilMyNext 仍不撤
        bool afterEnemyEnd = ctx.Active == 0 && Delta(target, tb, 0, -2, 0, 0) && OwnedBuffs(target) == 1;
        BeginAndPump(ctx); // P0 下个回合开始：b551 到期
        bool final = Same(target, tb) && target.Attack == 5 && target.RangedAttack == 5 && OwnedBuffs(target) == 0 && TimedExec == 2;
        Ok(onlyB && both && afterCasterEnd && atEnemyStart && afterEnemyEnd && final, "EDGE.overlap.b551RangedMinus2UntilCasterStart.plus.EC16Minus4Minus4UntilEnd.sameTarget.coexist.expireIndependently",
           "codeB=" + codeB + " firedEC16=" + fired + " " + Counters() + " | base(5/5) afterB " + Ds(target, tb) + " bothActive atk/rng=" + target.Attack + "/" + target.RangedAttack + " owned=" + OwnedBuffs(target) + " afterCasterEnd " + Ds(target, tb) + " owned=" + OwnedBuffs(target) + " atEnemyStart rng=" + target.RangedAttack + " afterEnemyEnd rng=" + target.RangedAttack + " final " + Ds(target, tb) + " owned=" + OwnedBuffs(target));
    }

    // 回合结束到期不看施放者：BL20(P0) 在 P1 的回合里因受伤触发 “this turn +1 远程” ⇒ 仍在 P1 这个回合末被清，不会活到 P0 的下个回合。
    static void BoundaryUntilEndObtainedInEnemyTurn(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1404); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "BL20"));
        var foe = PlaceReady(ctx, 1, 2, Body("B475_BL20_ENEMYTURN_FOE", 5, 5, 20));
        Snap cb = Snap.Of(carrier);
        EndAndPump(ctx);          // P0 回合结束（此时 BL20 尚无 buff）
        BeginAndPump(ctx);        // P1 回合开始（Turn 前进、Active=1）
        bool p1Active = ctx.Active == 1 && Same(carrier, cb) && OwnedBuffs(carrier) == 0;
        bool fired = RuleCore.FireTriggerByNumberForTest(ctx, carrier, 60, 0, 2, actingCard: foe, targetCard: carrier); RuleCore.PumpActionQueues(ctx);
        bool duringEnemyTurn = fired && OnlyTimed(1) && ctx.Active == 1 && Delta(carrier, cb, 0, 1, 0, 0) && OwnedBuffs(carrier) == 1;
        EndAndPump(ctx);          // P1（敌方）的回合末：两方场上 untilEndOfTurn 全撤
        bool expiredAtEnemyTurnEnd = ctx.Active == 0 && Same(carrier, cb) && OwnedBuffs(carrier) == 0;
        Ok(p1Active && duringEnemyTurn && expiredAtEnemyTurnEnd, "EDGE.untilEndOfTurn.BL20.obtainedDuringEnemyTurn.expiresAtThatEnemyTurnEnd.notCasterOwned",
           "p1Active=" + p1Active + " fired=" + fired + " " + Counters() + " | duringP1Turn " + Ds(carrier, cb) + " owned=" + OwnedBuffs(carrier) + " afterP1End active=" + ctx.Active + " back=" + Same(carrier, cb) + " owned=" + OwnedBuffs(carrier));
    }

    // 载体离场：GSC24 Artifice 给己方 hero+随从+self +1 近战 untilPlayerTurnStart；施放后载体移出棋盘并置血 0（不跑死亡链）。
    // 原版 extrinsic=false ⇒ 来源离场不撤；队友与督军身上的 +1 留到施放者(P0)下个回合开始才到期；移除的载体对象本身不在棋盘，不会被到期扫描碰到（死对象不可达）。
    static void BoundaryCarrierLeavesGsc24(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1405); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "GSC24"));
        var ally = PlaceReady(ctx, 0, 3, Body("B475_GSC24_STAYS", 4, 4, 20));
        Snap ab = Snap.Of(ally), w0 = Snap.Of(ps.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "artifice", 0, 2); RuleCore.PumpActionQueues(ctx);
        bool buffed = fired && OnlyTimed(1) && Delta(ally, ab, 1, 0, 0, 0) && Delta(ps.Warlord, w0, 1, 0, 0, 0) && OwnedBuffs(ally) == 1 && OwnedBuffs(ps.Warlord) == 1;
        ps.Board[2] = null; carrier.Health = 0; RuleCore.PumpActionQueues(ctx);   // 夹具模拟来源离场（同波1 GSC18 边界）
        bool sourceGoneBuffStays = ps.Board[2] == null && Delta(ally, ab, 1, 0, 0, 0) && Delta(ps.Warlord, w0, 1, 0, 0, 0) && OwnedBuffs(ally) == 1 && OwnedBuffs(ps.Warlord) == 1;
        EndAndPump(ctx);
        bool afterCasterEnd = Delta(ally, ab, 1, 0, 0, 0) && OwnedBuffs(ally) == 1;
        BeginAndPump(ctx);
        bool atEnemyStart = Delta(ally, ab, 1, 0, 0, 0) && Delta(ps.Warlord, w0, 1, 0, 0, 0) && OwnedBuffs(ally) == 1;
        EndAndPump(ctx);
        BeginAndPump(ctx);        // P0 下个回合开始到期
        bool expired = Same(ally, ab) && Same(ps.Warlord, w0) && OwnedBuffs(ally) == 0 && OwnedBuffs(ps.Warlord) == 0;
        Ok(buffed && sourceGoneBuffStays && afterCasterEnd && atEnemyStart && expired, "EDGE.carrierLeaves.GSC24.intrinsicTimedBuffOnAlliesSurvivesSourceRemoval.untilCasterNextTurnStartThenExpires",
           "fired=" + fired + " " + Counters() + " | ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, w0) + " sourceRemoved=" + (ps.Board[2] == null) + " allyHeldThroughEnemyTurn=" + (afterCasterEnd && atEnemyStart) + " expiredBack=" + Same(ally, ab) + "/" + Same(ps.Warlord, w0) + " owned=" + OwnedBuffs(ally) + "/" + OwnedBuffs(ps.Warlord) + " removedCarrierDeadObjectOwnedEntries=" + OwnedBuffs(carrier));
    }

    // 🔴 原版 bug 照抄：DA53 同一张实体牌（同一 CardInstance）回手后在第一条记录到期前再打一次。
    // 原版 AddEffect 合并只累加 melee/range/health/cost，不累加 armourChange；第二次的 +2 加了当前护甲却没进记录的到期撤销额 ⇒ 到期只减第一次那份 +2，续上的 +2 永久留下。
    static void BoundaryArmourSameInstanceBug(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "DA53");
        var ctx = Ctx(pool, 1410); var ps = ctx.Players[0];
        ps.Energy = 20; ps.MaxEnergy = 20;
        var tgt = PlaceReady(ctx, 0, 2, Body("B475_DA53_REPLAY_TGT", 3, 3, 20));
        Snap tb = Snap.Of(tgt), wb = Snap.Of(ps.Warlord);
        var inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        int c1 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool after1 = c1 == RuleCodes.OK && ps.Discard.Count == 1 && Delta(tgt, tb, 0, 0, 2, 0) && OwnedBuffs(tgt) == 1 && OwnedBuffs(ps.Warlord) == 1 && TimedExec == 1 && ps.Energy == 16;
        // 同一张实体牌从弃牌堆回到手牌（CardInstance 引用不变 = 原版 CardScript.enchantingCard 指针不变）
        var same = ps.Discard[0]; ps.Discard.Clear(); ps.Hand.Add(same);
        int c2 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool after2 = c2 == RuleCodes.OK && ReferenceEquals(same, inst) && Delta(tgt, tb, 0, 0, 4, 0) && tgt.Armor == tb.Arm + 4 && OwnedBuffs(tgt) == 1
                      && ps.Warlord.Armor == wb.Arm + 4 && OwnedBuffs(ps.Warlord) == 1 && OnlyTimed(2) && ps.Energy == 12 && ps.Discard.Count == 1;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(tgt, tb, 0, 0, 4, 0) && OwnedBuffs(tgt) == 1 && OwnedBuffs(ps.Warlord) == 1,
            () => tgt.Armor == tb.Arm + 2 && tgt.KwValue("armour") == tb.Arm + 2 && ps.Warlord.Armor == wb.Arm + 2 && OwnedBuffs(tgt) == 0 && OwnedBuffs(ps.Warlord) == 0 && same != null);
        Ok(card != null && after1 && after2 && held, "ORIGBUG.armourMerge.DA53.samePhysicalCardReplayedBeforeExpiry.extraArmourNotAddedToRecord.expiryLeavesResidualPlus2",
           "codes=" + c1 + "/" + c2 + " energy=" + ps.Energy + "/12 " + Counters() + " | base(arm" + tb.Arm + ") after1 arm=" + (tb.Arm + 2) + " owned=" + 1 + " after2 arm=" + (tb.Arm + 4) + " ownedEntriesOnTarget=" + OwnedBuffs(tgt) + " (原版合并成一条、armourChange 仍=2) afterExpiry arm=" + tgt.Armor + " expected base+2=" + (tb.Arm + 2) + " warlordArm=" + ps.Warlord.Armor + " expected=" + (wb.Arm + 2) + " owned=" + OwnedBuffs(tgt));
    }

    // 对照：DA53 两张不同实体副本（两个 CardInstance / 两个原版 enchantingCard 指针）同回合各打一次 ⇒ 各自 List.Add 一条记录，护甲 +2+2=+4；到期两条都撤 ⇒ 精确回 base，无残留。
    static void BoundaryArmourDistinctCopies(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "DA53");
        var ctx = Ctx(pool, 1411); var ps = ctx.Players[0];
        ps.Energy = 20; ps.MaxEnergy = 20;
        var tgt = PlaceReady(ctx, 0, 2, Body("B475_DA53_TWOCOPIES_TGT", 3, 3, 20));
        Snap tb = Snap.Of(tgt), wb = Snap.Of(ps.Warlord);
        ps.Hand.Add(ctx.NewInstance(card)); ps.Hand.Add(ctx.NewInstance(card));
        int c1 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        int c2 = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool stacked = c1 == RuleCodes.OK && c2 == RuleCodes.OK && Delta(tgt, tb, 0, 0, 4, 0) && tgt.Armor == tb.Arm + 4 && OwnedBuffs(tgt) == 2 && ps.Warlord.Armor == wb.Arm + 4 && OwnedBuffs(ps.Warlord) == 2 && OnlyTimed(2) && ps.Energy == 12 && ps.Discard.Count == 2;
        bool held = SurvivesUntilOwnerNextTurnStart(ctx, 0,
            () => Delta(tgt, tb, 0, 0, 4, 0) && OwnedBuffs(tgt) == 2,
            () => Same(tgt, tb) && Same(ps.Warlord, wb) && OwnedBuffs(tgt) == 0 && OwnedBuffs(ps.Warlord) == 0);
        Ok(card != null && stacked && held, "EDGE.repeatArmour.DA53.twoDistinctPhysicalCopies.sameTurn.stackToPlus4.expireBackToBaseClean",
           "codes=" + c1 + "/" + c2 + " energy=" + ps.Energy + "/12 discard=" + ps.Discard.Count + " " + Counters() + " | after2 " + Ds(tgt, tb) + " ownedEntries=" + OwnedBuffs(tgt) + " afterExpiry " + Ds(tgt, tb) + " owned=" + OwnedBuffs(tgt) + " warlordBack=" + Same(ps.Warlord, wb));
    }

    // Synapse 让路（与波1同口径）：4d4b 点定一个带 Synapse 的友方目标 ⇒ body owner=false，整条让回旧路；普通目标 body owner=true；TimedExec==0。
    static void BoundarySynapseFallback(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "4d4b9170663891f488c0e96ee8e55ba1");
        var ctx = Ctx(pool, 1406); var ps = ctx.Players[0];
        var plain = PlaceReady(ctx, 0, 2, Body("B475_SYNAPSE_PLAIN", 3, 3, 20));
        var syn = PlaceReady(ctx, 0, 3, Body("B475_SYNAPSE_TGT", 3, 3, 20));
        bool plainOwned = RuleCore.StructuredTimedStatBuffOwnsTacticBodyForTest(card, null) && RuleCore.StructuredTimedStatBuffOwnsTacticBodyForTest(card, plain);
        syn.AddKeyword(KeywordTable.Synapse, 1);
        bool synOne = RuleCore.StructuredTimedStatBuffOwnsTacticBodyForTest(card, syn);
        bool stillCardOwner = RuleCore.StructuredTimedStatBuffOwnsTacticForTest(card);
        Snap sb = Snap.Of(syn), pb = Snap.Of(plain);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, syn); RuleCore.PumpActionQueues(ctx);
        Ok(card != null && plainOwned && !synOne && stillCardOwner && syn.Has("synapse") && code == RuleCodes.OK && TimedExec == 0 && ScbExec == 0 && OwnedBuffs(syn) == 0 && OwnedBuffs(plain) == 0,
           "EDGE.synapseFallback.4d4b.onSynapseTarget.bodyOwnerFalse.realPlayFallsBackOldPath.timedExecZero",
           "plainBodyOwned=" + plainOwned + " synapseBodyOwned=" + synOne + " cardOwner=" + stillCardOwner + " code=" + code + " energy=" + ps.Energy + " " + Counters() + " plainUnchangedByWave2=" + Delta(plain, pb, 0, 0, 0, 0) + " synDeltaByOldPath(notJudged)=" + Ds(syn, sb));
    }

    // helper 探针（同一 TsbApplyAddStats + 真实 TempBuff 到期，不是卡行入口、不计生产计数）：生命上限/当前生命口径。
    static void ProbeHealthClamp(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1420); var ps = ctx.Players[0];
        var up = PlaceReady(ctx, 0, 2, Body("B475_PROBE_HP_UP", 3, 3, 5));
        var dn = PlaceReady(ctx, 0, 3, Body("B475_PROBE_HP_DN", 3, 3, 5));
        bool a1 = RuleCore.StructuredTimedStatBuffApplyProbeForTest(ctx, up, 0, 0, 0, 0, 3, false, "hpUp");
        bool upApplied = a1 && up.Health == 8 && up.MaxHealth == 8 && OwnedBuffs(up) == 1;
        bool a2 = RuleCore.StructuredTimedStatBuffApplyProbeForTest(ctx, dn, 0, 0, 0, 0, -2, true, "hpDown");
        bool dnApplied = a2 && dn.Health == 3 && dn.MaxHealth == 3 && dn.Health == dn.MaxHealth && OwnedBuffs(dn) == 1;
        up.Health = 6;      // 挂 buff 期间受伤 2（8→6）：到期应当 min(6, 回退后的上限5)=5，而不是 6−3=3、也不是回满 8。
        EndAndPump(ctx);    // P0 回合末：+3 untilEndOfTurn 到期；−2 untilPlayerTurnStart 保留
        bool upExpired = up.Health == 5 && up.MaxHealth == 5 && OwnedBuffs(up) == 0;
        bool dnAfterCasterEnd = dn.Health == 3 && dn.MaxHealth == 3 && OwnedBuffs(dn) == 1;
        BeginAndPump(ctx);  // P1 回合开始：−2 是施放者 P0 的下个回合才开始，保留
        bool dnAtEnemyStart = dn.Health == 3 && dn.MaxHealth == 3 && OwnedBuffs(dn) == 1;
        EndAndPump(ctx);
        BeginAndPump(ctx);  // P0 下个回合开始：−2 到期 ⇒ 上限 3→5；当前生命保持 3（只夹不回血）
        bool dnExpired = dn.Health == 3 && dn.MaxHealth == 5 && OwnedBuffs(dn) == 0;
        Ok(upApplied && dnApplied && upExpired && dnAfterCasterEnd && dnAtEnemyStart && dnExpired && TimedExec == 0 && ScbExec == 0 && PilotExec == 0 && DrawExec == 0,
           "PROBE.health.positiveUntilEnd.currentHealthClampedDownToNewMaxOnExpiry.negativeUntilStart.noHealBackWhenMaxRestored",
           "upApplied=" + upApplied + " (hp8/max8) -> damagedTo6 -> expiry hp=" + up.Health + " max=" + up.MaxHealth + " expect(5/5) owned=" + OwnedBuffs(up) + " | dnApplied=" + dnApplied + " hp/max=" + dn.Health + "/" + dn.MaxHealth + " expect(3/3) persistsP0End=" + dnAfterCasterEnd + " persistsP1Start=" + dnAtEnemyStart + " afterCasterNextStart hp/max=" + dn.Health + "/" + dn.MaxHealth + " expect(3/5) owned=" + OwnedBuffs(dn) + " " + Counters());
    }

    // helper 探针：护甲 +2 untilEndOfTurn，挂上后被打掉 1 点（RemoveKeyword(Armour,1)：2→1）；到期按名义值撤 2 ⇒ max(0,1−2)=0；且 AddTempBuff 建的同值 StatMod(attr=armour) 一并摘净（UnitState.ApplyTempBuffRemoval armour 支窄修）。
    static void ProbeArmourConsumed(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1421); var ps = ctx.Players[0];
        var t = PlaceReady(ctx, 0, 2, Body("B475_PROBE_ARMOUR", 3, 3, 10));
        bool a = RuleCore.StructuredTimedStatBuffApplyProbeForTest(ctx, t, 0, 0, 0, 2, 0, false, "armourUp");
        bool applied = a && t.Armor == 2 && t.KwValue("armour") == 2 && OwnedBuffs(t) == 1;
        t.RemoveKeyword(KeywordTable.Armour, 1);   // 模拟 buff 期间护甲被消耗 1
        bool consumed = t.Armor == 1 && t.KwValue("armour") == 1 && OwnedBuffs(t) == 1;
        EndAndPump(ctx);
        bool armourModGone = true;
        for (int i = 0; i < t.StatMods.Count; i++) if (t.StatMods[i] != null && t.StatMods[i].Attr == "armour") armourModGone = false;
        bool expired = t.Armor == 0 && t.KwValue("armour") == 0 && OwnedBuffs(t) == 0 && armourModGone;
        Ok(applied && consumed && expired && TimedExec == 0 && ScbExec == 0 && PilotExec == 0,
           "PROBE.armour.plus2UntilEnd.partiallyConsumedByDamage1.expirySubtractsNominal2ClampsZero.armourStatModRemoved",
           "applied=" + applied + " arm2→consumed1=" + consumed + " afterExpiry Armor=" + t.Armor + " kw=" + t.KwValue("armour") + " owned=" + OwnedBuffs(t) + " strayArmourStatModGone=" + armourModGone + " " + Counters());
    }

    // 残骸闸：原版 AddEffect.c:159-170 残骸只收带 healthChange 的 addStats；本波 16 行 h=0，探针对残骸挂 ranged+1（h0）必须整条拒绝、零修改。
    static void ProbeRemnantReject(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, 1422);
        var t = PlaceReady(ctx, 0, 2, Body("B475_PROBE_REMNANT", 3, 3, 10));
        Snap tb = Snap.Of(t);
        t.IsRemnant = true;
        bool accepted = RuleCore.StructuredTimedStatBuffApplyProbeForTest(ctx, t, 0, 0, 1, 0, 0, false, "remnantNoHealth");
        bool rejected = !accepted && Delta(t, tb, 0, 0, 0, 0) && t.RangedAttack == tb.Rng && OwnedBuffs(t) == 0 && TimedExec == 0 && ScbExec == 0;
        Ok(rejected, "EDGE.remnant.addStatsWithoutHealthChange.rangedPlus1.rejectedWholeRow.noStatMod.noTempBuff",
           "accepted=" + accepted + " remnant=" + t.IsRemnant + " delta " + Ds(t, tb) + " owned=" + OwnedBuffs(t) + " " + Counters());
    }

    // ==================================================================
    //  负例：未接管近邻不误抢；旧主仍归旧主
    // ==================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        string[][] excluded =
        {
            new[] { "ASH31", "while-in-play 光环 trigger240" }, new[] { "AM38", "extrinsicVariable while-in-play" }, new[] { "BL41", "valueOptions 动态值" },
            new[] { "UM96", "Oath2 付费组非单行" }, new[] { "d19e8b68aaa9a884781d06697ad237a6", "复合目标 Infantry or Beast" }, new[] { "507f79fa60945d04e93fe806aca912b7", "复合目标 Battlesuit or Vehicle" },
            new[] { "EC23", "随机取1 maxTargets" }, new[] { "GOF67", "相邻 ta100" }, new[] { "AM4", "手牌选牌 costChange buffType2" }, new[] { "UM74", "手牌选牌 costChange buffType2" },
            new[] { "BL54", "波1已接管永久" }, new[] { "UM36", "B06 DrawDeck" }, new[] { "BL42", "B02 Wave3" },
        };
        bool all = true; string bad = "";
        foreach (var e in excluded)
        {
            var c = Get(pool, e[0]);
            bool owned = W2OwnsAny(c);
            if (c == null || owned) { all = false; bad += " " + e[0] + "(present=" + (c != null) + ",owned=" + owned + ")"; }
        }
        Ok(all, "negative.gate.rejects.excludedNeighbours." + excluded.Length, "rejectedAll=" + all + bad);
        var bl20 = Get(pool, "BL20");
        Ok(bl20 != null && !RuleCore.StructuredTimedStatBuffOwnsKeywordForTest(bl20, "rally") && !RuleCore.StructuredTimedStatBuffOwnsKeywordForTest(bl20, "unitdamaged") && RuleCore.StructuredTimedStatBuffOwnsTriggerForTest(bl20, 60) && !RuleCore.StructuredTimedStatBuffOwnsTriggerForTest(bl20, 187),
           "negative.BL20.numericOnly.trigger60Owned.keywordPathNotOwned.otherTriggersNotOwned");
    }

    // 旧主真实入口回归：本波插在最前面的 owner 查询/包装不得截断波1 或更早 owner。
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        ResetCounters();
        var bl54 = Get(pool, "BL54");
        var ctx = Ctx(pool, 1501); var ps = ctx.Players[0];
        var tgt = PlaceReady(ctx, 0, 2, Body("B475_REG_BL54_TGT", 3, 3, 20));
        ps.Hand.Add(ctx.NewInstance(bl54));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        Ok(bl54 != null && code == RuleCodes.OK && ScbExec == 1 && TimedExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0 && OwnedBuffs(tgt) == 0,
           "REG.tacticWrapper.fallsThroughWave2ToWave1.BL54.realPlay.scbW1Once.timedZero", "code=" + code + " " + Counters() + " tgtAtkRng=" + tgt.Attack + "/" + tgt.RangedAttack);

        ResetCounters();
        var ec8 = Get(pool, "EC8");
        var ctx2 = Ctx(pool, 1502);
        var carrier = PlaceReady(ctx2, 0, 2, ec8);
        bool fired = RuleCore.FireTriggerAtForTest(ctx2, carrier, "cruelty", 0, 2); RuleCore.PumpActionQueues(ctx2);
        Ok(ec8 != null && carrier != null && fired && ScbExec == 1 && TimedExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0 && OwnedBuffs(carrier) == 0,
           "REG.keywordPath.fallsThroughWave2ToWave1.EC8.cruelty.scbW1Once.timedZero", "fired=" + fired + " " + Counters());

        ResetCounters();
        var bl42 = Get(pool, "BL42");
        var ctx3 = Ctx(pool, 1503); var ps3 = ctx3.Players[0];
        ps3.Hand.Add(ctx3.NewInstance(bl42));
        int code3 = RuleCore.PlayCard(ctx3, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx3);
        Ok(bl42 != null && code3 == RuleCodes.OK && W3Exec == 1 && TimedExec == 0 && ScbExec == 0 && DhExec == 0 && PilotExec == 0 && DrawExec == 0,
           "REG.tacticWrapper.oldOwnerBL42.stillW3Once.timedZero", "code=" + code3 + " " + Counters());
    }

    // ==================================================================
    //  形状漂移：只改 cards_truth 的内存副本；owner 必须 false；还原后 16 行重新全部 owned；漂移态真实 PlayCard 回落旧路
    // ==================================================================
    static string ReplaceInCard(string json, string id, string find, string replace)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(find)) return null;
        string key = "\"id\":\"" + id + "\"";
        int start = json.IndexOf(key, StringComparison.Ordinal);
        if (start < 0) return null;
        int end = json.IndexOf("{\"id\":\"", start + key.Length, StringComparison.Ordinal);
        if (end < 0) end = json.Length;
        int k = json.IndexOf(find, start, end - start, StringComparison.Ordinal);
        if (k < 0 || k + find.Length > end) return null;
        return json.Substring(0, k) + replace + json.Substring(k + find.Length);
    }

    static bool DriftRejected(List<CardDef> pool, string original, string id, string find, string replace, string label, out string detail)
    {
        detail = "";
        string mutated = ReplaceInCard(original, id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not found: " + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            bool owned = W2OwnsAny(card);
            bool body = card != null && RuleCore.StructuredTimedStatBuffOwnsTacticBodyForTest(card, null);
            bool w1 = card != null && RuleCore.StructuredStatCostBuffOwnsTacticForTest(card);
            detail = "installed=" + installed + " ownedAny=" + owned + " ownsBody=" + body + " w1Tactic=" + w1 + " label=" + label;
            return installed && card != null && !owned && !body && !w1;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string detail;
        Ok(DriftRejected(pool, original, "BL20", "\"rangeAttackChange\":1", "\"rangeAttackChange\":2", "value 1->2", out detail), "DRIFT.BL20.value1to2.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"rangeAttackChange\":1", "\"rangeAttackChange\":0", "value 1->0 (zero payload)", out detail), "DRIFT.BL20.value1to0.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"untilEndOfTurn\":1", "\"untilEndOfTurn\":0", "drop untilEndOfTurn", out detail), "DRIFT.BL20.untilEndDropped.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"untilEndOfTurn\":1", "\"untilPlayerTurnStart\":1", "swap end->playerStart timing", out detail), "DRIFT.BL20.timingSwapped.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"untilEndOfTurn\":1", "\"untilEndOfTurn\":1,\"untilEnemyTurnStart\":1", "add untilEnemyTurnStart", out detail), "DRIFT.BL20.extraUntilEnemyTurnStart.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"untilEndOfTurn\":1", "\"untilEndOfTurn\":1,\"untilFollowingPlayerTurnStart\":1", "add untilFollowingPlayerTurnStart", out detail), "DRIFT.BL20.extraUntilFollowing.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"untilEndOfTurn\":1", "\"untilEndOfTurn\":1,\"doNotStack\":1", "add doNotStack", out detail), "DRIFT.BL20.doNotStack.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"untilEndOfTurn\":1", "\"untilEndOfTurn\":1,\"extrinsic\":1", "add extrinsic", out detail), "DRIFT.BL20.extrinsic.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"buffType\":1", "\"buffType\":2", "buffType 1->2", out detail), "DRIFT.BL20.buffType1to2.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL20", "\"rangeAttackChange\":1", "\"rangeAttackChange\":1,\"rangeAttackValueOptions\":201", "add range valueOptions 201", out detail), "DRIFT.BL20.rangeValueOptions.notOwned", detail);
        Ok(DriftRejected(pool, original, "TL33", "\"rangeAttackChange\":2}}]}", "\"rangeAttackChange\":2},\"damage\":{\"minDamage\":1,\"maxDamage\":1}}]}", "add sibling damage", out detail), "DRIFT.TL33.siblingDamage.notOwned", detail);
        Ok(DriftRejected(pool, original, "TL33", "\"chosenAbility\":30", "\"chosenAbility\":31", "ca 30->31", out detail), "DRIFT.TL33.ca30to31.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC14", "\"enemyUnits\":1", "\"friendlyUnits\":1", "enemyUnits -> friendlyUnits criteria drift", out detail), "DRIFT.EC14.criteriaDrift.notOwned", detail);
        Ok(DriftRejected(pool, original, "GSC24", "\"trigger\":560", "\"trigger\":561", "trigger 560->561", out detail), "DRIFT.GSC24.trigger560to561.notOwned", detail);
        Ok(DriftRejected(pool, original, "GSC58", "\"chosenAbility\":30,\"targetCriteria\"", "\"chosenAbility\":30,\"playersAffected\":10,\"targetCriteria\"", "playersAffected 0->10", out detail), "DRIFT.GSC58.pa0to10.notOwned", detail);
        Ok(DriftRejected(pool, original, "DA53", "\"armourChange\":2", "\"armourChange\":3", "armour 2->3", out detail), "DRIFT.DA53.armour2to3.notOwned", detail);

        bool restored = true;
        foreach (var r in Rows) { var c = Get(pool, r.Id); restored &= c != null && W2OwnsAny(c); }
        Ok(restored, "DRIFT.restored.allRowsOwnedAgain", "restored=" + restored);

        // 漂移态真实入口：4d4b melee 2→3 ⇒ 本波不接管（TimedExec==0），真 PlayCard 由旧正文路照常完成扣费/弃牌（不判旧路数值）。
        string mutated = ReplaceInCard(original, "4d4b9170663891f488c0e96ee8e55ba1", "\"meleeAttackChange\":2", "\"meleeAttackChange\":3");
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT.4d4b.fallback.fixtureMutation", "not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, "4d4b9170663891f488c0e96ee8e55ba1");
            ResetCounters();
            var ctx = Ctx(pool, 1601); var ps = ctx.Players[0];
            var tgt = PlaceReady(ctx, 0, 2, Body("B475_DRIFT_TGT", 3, 3, 20));
            ps.Hand.Add(ctx.NewInstance(card));
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
            Ok(installed && card != null && code == RuleCodes.OK && TimedExec == 0 && ScbExec == 0 && PilotExec == 0 && DrawExec == 0 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "4d4b9170663891f488c0e96ee8e55ba1" && ps.Energy == 10 - card.Cost,
               "DRIFT.4d4b.fallback.realPlay.oldPath.timedZero",
               "installed=" + installed + " code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " targetAfterOldPath(atk/rng)=" + tgt.Attack + "/" + tgt.RangedAttack + " oldPathLegacyTempBuffs=" + tgt.TempBuffs.Count + " (旧路结果不归B03判)");
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }
}
