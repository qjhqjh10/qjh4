// B473_StatCostBuff_Wave1_Assert.cs — 会话 474 · B03「属性/费用数值增益族」波 1 Editor 断言
//
// 覆盖 Core/StructuredAbility_StatCostBuff.cs 的 `_structuredStatCostBuffRows` **30 行 / 30 卡**（全部 ca30/ca40 · buffType1 addStats · 固定值 · 永久 · 无 extrinsic）：
//   A/B 战术正文路 13 行（ta30 点定：BL54 GSC42 GSC43 SW55 TAU49 TL31 UM41 5b54…Hive Commander a58e…Synaptic Imperative；
//                         ta10 己方：ASH40 TAU46 TL73 UM43）
//   C   ca40 buffSelf 兵种关键词路 6 行（EC8 Cruelty · GSC23 Uprising · GOF14 Mob · SW27 Slay · UM25 Codex · UM67 Codex）
//   D   ca30 buffOthers 兵种关键词路 11 行（ASH69 Strike · DA30 Teleport · EC13 Stimulation · GSC18 Uprising · UM22 Codex ·
//        DA26 Slay→Vehicles · EC35 Cruelty→Daemons · UM13 Codex→Infantry · SW28 Rally→Pack +1Health · SW37 Rally→Pack +2Melee · EC32 Rally→点定敌方 troop −1/−1）
//
// 真实入口：
//   · 战术 13 行：真 RuleCore.PlayCard（手牌 → 扣费 → 弃牌 → 战术正文队列体 → 本波 owner）；
//   · 兵种 17 行：真 pool CardDef 放上场 + RuleCore.FireTriggerAtForTest（转 FireTriggerAt → 关键词派发/队列体 → 旧 pilot 未命中 → 本波 owner）+ PumpActionQueues。
//     ⚠️ 兵种触发事件本身（攻击命中/部署/受伤等）由既有战斗循环产生；本断言只驱动关键词派发入口，不冒充整局实战。
// 每行正例断言：结算成功、扣费/弃牌（战术）、ScbExec==1 且旧 pilot/DH/W3/DrawDeck 计数 0、每个目标 Attack/RangedAttack/Armor/Health/MaxHealth 的**精确增量**、
//   未命中对象（旁观友军/督军/敌军/不满足筛选者）逐格 0 变化、永久性（对目标调 RevertBuffs 四个到期档返回 0 且数值不变、TempBuffs 为 0）。
// 边界：EC32 负值 + 攻击/远程投影夹 0；BL54 重复施加两次累加到 +8；GSC18 载体离场后队友身上的永久 buff 仍在；BL54 目标带 Synapse ⇒ 整条让回旧路（ScbExec==0）；
//   cards_truth 内存副本形状漂移（值变/0 值/带 untilEndOfTurn/夹 damage/换 ca/buffType/换 trigger/pa/加 extrinsic）⇒ owner false，漂移态真实 PlayCard ScbExec==0 且仍能出牌。
// 负例：未接管近邻（Oath 卡 UM96、复合目标类 d19e…/507f…、限时、valueOptions、倍率、while-in-play、费用/手牌、随机/条件）+ 旧 pilot/DH/W3/DrawDeck 仍归旧主。
// 本代理只跑 Roslyn typecheck（运行时 0 / 编辑器 0），**未运行 Unity/Editor/Player/原版**；以下读数为预期，以主对话 batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B473_StatCostBuff_Wave1_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B473_StatCostBuff_Wave1_Assert
{
    const string Tag = "[B473SCB1]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Mat
    {
        public string Id, Lane, Keyword;
        public int Trig, Ca, Pa, M, R, A, H, Ta;
    }

    // id, lane, keyword, trigger, ca, pa, ΔMelee, ΔRanged, ΔArmour, ΔHealth, ta
    static readonly string[][] RawMatrix =
    {
        new[] { "BL54",  "tactic", "",            "0",   "30", "0",  "4", "0", "0", "0", "30" },
        new[] { "GSC42", "tactic", "",            "0",   "30", "0",  "3", "0", "0", "0", "30" },
        new[] { "GSC43", "tactic", "",            "0",   "30", "0",  "0", "0", "1", "2", "30" },
        new[] { "SW55",  "tactic", "",            "0",   "30", "0",  "4", "4", "0", "4", "30" },
        new[] { "TAU49", "tactic", "",            "0",   "30", "0",  "0", "2", "0", "2", "30" },
        new[] { "TL31",  "tactic", "",            "0",   "30", "0",  "0", "0", "0", "3", "30" },
        new[] { "UM41",  "tactic", "",            "0",   "30", "0",  "0", "2", "0", "0", "30" },
        new[] { "5b5425f6e2848b449807bd1643d0d936", "tactic", "", "0", "30", "0", "2", "2", "0", "1", "30" },
        new[] { "a58e05916eb5e994daa0349cbe237001", "tactic", "", "0", "30", "0", "2", "2", "0", "2", "30" },
        new[] { "ASH40", "tactic", "",            "0",   "30", "0",  "0", "1", "0", "2", "10" },
        new[] { "TAU46", "tactic", "",            "0",   "30", "0",  "0", "0", "1", "0", "10" },
        new[] { "TL73",  "tactic", "",            "0",   "30", "10", "4", "0", "0", "0", "10" },
        new[] { "UM43",  "tactic", "",            "0",   "30", "0",  "1", "1", "0", "1", "10" },
        new[] { "EC8",   "kw", "cruelty",         "720", "40", "10", "1", "1", "0", "0", "20" },
        new[] { "GSC23", "kw", "uprising",        "680", "40", "0",  "0", "2", "0", "1", "20" },
        new[] { "GOF14", "kw", "mob",             "300", "40", "0",  "1", "0", "0", "0", "20" },
        new[] { "SW27",  "kw", "slay",            "120", "40", "0",  "1", "1", "0", "1", "20" },
        new[] { "UM25",  "kw", "codex",           "145", "40", "0",  "0", "0", "1", "0", "20" },
        new[] { "UM67",  "kw", "codex",           "145", "40", "10", "1", "1", "0", "0", "20" },
        new[] { "ASH69", "kw", "strike",          "580", "30", "0",  "1", "0", "0", "0", "10" },
        new[] { "DA30",  "kw", "teleport",        "690", "30", "0",  "1", "1", "0", "1", "10" },
        new[] { "EC13",  "kw", "stimulation",     "710", "30", "0",  "1", "1", "0", "0", "10" },
        new[] { "GSC18", "kw", "uprising",        "680", "30", "0",  "1", "1", "0", "0", "10" },
        new[] { "UM22",  "kw", "codex",           "145", "30", "0",  "0", "1", "0", "0", "10" },
        new[] { "DA26",  "kw", "slay",            "120", "30", "0",  "1", "1", "0", "0", "10" },
        new[] { "EC35",  "kw", "cruelty",         "720", "30", "0",  "1", "0", "0", "0", "10" },
        new[] { "UM13",  "kw", "codex",           "145", "30", "0",  "1", "1", "0", "0", "10" },
        new[] { "SW28",  "kw", "rally",           "0",   "30", "0",  "0", "0", "0", "1", "10" },
        new[] { "SW37",  "kw", "rally",           "0",   "30", "0",  "2", "0", "0", "0", "10" },
        new[] { "EC32",  "kw", "rally",           "0",   "30", "0",  "-1", "-1", "0", "0", "30" },
    };
    static Mat[] _rows;
    static Mat[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            var list = new List<Mat>();
            foreach (var r in RawMatrix)
                list.Add(new Mat { Id = r[0], Lane = r[1], Keyword = r[2], Trig = int.Parse(r[3]), Ca = int.Parse(r[4]), Pa = int.Parse(r[5]), M = int.Parse(r[6]), R = int.Parse(r[7]), A = int.Parse(r[8]), H = int.Parse(r[9]), Ta = int.Parse(r[10]) });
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

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B473SCB_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B473SCB_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();      // 一并复位旧 DH 与 Wave3
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
    }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static bool OnlyScbOnce() { return ScbExec == 1 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0; }
    static string Counters() { return "scb=" + ScbExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " draw=" + DrawExec; }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static CardDef PreyCard(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0); }
    static CardDef FoeCardR(string id, int atk, int hp, int rng) { return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng); }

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
    /// <summary>四档到期全扫一遍（模拟回合末/回合开始），永久 addStats 不应被撤：返回撤掉条数之和，调用后重新取值核增量。</summary>
    static int SweepAllExpiries(UnitState u)
    {
        if (u == null) return -1;
        return u.RevertBuffs(true, 0) + u.RevertBuffs(true, 1) + u.RevertBuffs(false, 0) + u.RevertBuffs(false, 1);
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
                    else if (rr.Ca == 40) UnitSelfPositive(pool, rr);
                    else if (rr.Id == "EC32") UnitOthersEc32(pool, rr);
                    else UnitOthersPositive(pool, rr);
                }, "POS_" + rr.Id);
            }
            Try(delegate { BoundaryEc32Floor(pool); }, "EDGE_EC32_FLOOR");
            Try(delegate { BoundaryRepeatPositive(pool); }, "EDGE_REPEAT_POSITIVE");
            Try(delegate { BoundaryCarrierLeavesPlay(pool); }, "EDGE_CARRIER_LEAVES");
            Try(delegate { BoundarySynapseFallback(pool); }, "EDGE_SYNAPSE_FALLBACK");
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
    static bool ScbOwnsAny(CardDef c)
    {
        if (c == null) return false;
        bool owned = RuleCore.StructuredStatCostBuffOwnsTacticForTest(c);
        foreach (var k in AllKeywords) owned |= RuleCore.StructuredStatCostBuffOwnsKeywordForTest(c, k);
        foreach (var n in AllTriggers) owned |= RuleCore.StructuredStatCostBuffOwnsTriggerForTest(c, n);
        return owned;
    }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(RuleCore.StructuredStatCostBuffCountForTest == Rows.Length && Rows.Length == 30, "data.count.30", "runtime=" + RuleCore.StructuredStatCostBuffCountForTest + " matrix=" + Rows.Length);
        var ids = RuleCore.StructuredStatCostBuffIdsForTest();
        bool same = ids != null && ids.Length == Rows.Length && ids.Distinct().Count() == ids.Length;
        if (same) foreach (var r in Rows) same &= ids.Contains(r.Id);
        Ok(same, "data.idsMatchMatrix.unique", "n=" + (ids == null ? -1 : ids.Length));
        Ok(originalTruth.Contains("\"id\":\"BL54\"") && originalTruth.Contains("\"id\":\"EC32\""), "data.rawTruth.containsWhitelistIds");

        int tacticN = Rows.Count(r => r.Lane == "tactic"), selfN = Rows.Count(r => r.Lane == "kw" && r.Ca == 40), othersN = Rows.Count(r => r.Lane == "kw" && r.Ca == 30);
        Ok(tacticN == 13 && selfN == 6 && othersN == 11, "data.familyCounts.tactic13.self6.others11", "tactic=" + tacticN + " self=" + selfN + " others=" + othersN);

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
                    truthOk = a.trigger == r.Trig && lg.chosenAbility == r.Ca && lg.playersAffected == r.Pa && lg.furtherMultiplier == 0
                              && b.buffType == 1 && b.meleeAttackChange == r.M && b.rangeAttackChange == r.R && b.armourChange == r.A && b.healthChange == r.H
                              && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.extrinsic == 0 && b.extrinsicVariable == 0 && b.doNotStack == 0
                              && tc.targetsAffected == r.Ta;
                    got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " type=" + b.buffType + " m/r/a/h=" + b.meleeAttackChange + "/" + b.rangeAttackChange + "/" + b.armourChange + "/" + b.healthChange + " ta=" + tc.targetsAffected;
                }
            }
            Ok(card != null && truthOk, "data.truth." + r.Id, got);

            bool okKw = true, okTr = true;
            if (card != null)
            {
                foreach (var k in AllKeywords) okKw &= RuleCore.StructuredStatCostBuffOwnsKeywordForTest(card, k) == (r.Lane == "kw" && string.Equals(k, r.Keyword, StringComparison.Ordinal));
                foreach (var n in AllTriggers) okTr &= RuleCore.StructuredStatCostBuffOwnsTriggerForTest(card, n) == (r.Lane == "kw" && n == r.Trig);
            }
            bool tacOwned = card != null && RuleCore.StructuredStatCostBuffOwnsTacticForTest(card);
            Ok(card != null && okKw && okTr && tacOwned == (r.Lane == "tactic"), "data.owner." + r.Id + "." + r.Lane + "." + r.Trig, "keywordOnly=" + okKw + " triggerOnly=" + okTr + " tactic=" + tacOwned);
            if (r.Lane == "tactic")
            {
                var probe = PlaceReady(Ctx(pool, 1), 0, 2, PreyCard("SCB_BODYPROBE", 10));
                bool bodyPlain = RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(card, null) && RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(card, probe);
                Ok(bodyPlain, "data.owner.tacticBody." + r.Id, "ownsBodyNullAndPlainTarget=" + bodyPlain);
            }

            bool oldOwned = false;
            if (card != null)
            {
                foreach (var k in AllKeywords)
                {
                    oldOwned |= RuleCore.StructuredPilotOwnsKeywordForTest(card, k);
                    oldOwned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(card, k);
                }
                foreach (var n in AllTriggers)
                {
                    oldOwned |= RuleCore.StructuredPilotOwnsTriggerForTest(card, n);
                    oldOwned |= RuleCore.StructuredDamageHealOwnsTriggerForTest(card, n);
                }
                oldOwned |= RuleCore.StructuredDamageHealOwnsTacticForTest(card) || RuleCore.StructuredDrawDeckOwnsTacticForTest(card);
            }
            Ok(card != null && !oldOwned, "data.oldOwners.disjoint." + r.Id, "oldOwned=" + oldOwned);
        }
        Ok(ScbExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0, "data.ownershipChecks.didNotExecute", Counters());
    }

    // ==================================================================
    //  A/B · 战术正文路 13 行：真 PlayCard（有标点定目标则 chosen=目标；ta10 无标）
    // ==================================================================
    static void TacticPositive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, seed: 101); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_FOE_" + r.Id, 20));
        Snap foeB = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        ps.Hand.Add(ctx.NewInstance(card));
        int code; bool statsOk; bool perm; string detail;
        if (r.Ta == 30)
        {
            var tgt = PlaceReady(ctx, 0, 2, PreyCard("SCB_TGT_" + r.Id, 20));
            var buddy = PlaceReady(ctx, 0, 3, PreyCard("SCB_BUDDY_" + r.Id, 20));
            Snap tb = Snap.Of(tgt), bb = Snap.Of(buddy);
            code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt);
            RuleCore.PumpActionQueues(ctx);
            statsOk = Delta(tgt, tb, r.M, r.R, r.A, r.H) && Delta(buddy, bb, 0, 0, 0, 0) && Delta(foe, foeB, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
            int rev = SweepAllExpiries(tgt);
            perm = rev == 0 && Delta(tgt, tb, r.M, r.R, r.A, r.H) && tgt.TempBuffs.Count == 0;
            detail = "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters()
                     + " | chosen " + Ds(tgt, tb) + " expect=(" + r.M + "," + r.R + "," + r.A + "," + r.H + "," + r.H + ") buddy " + Ds(buddy, bb) + " foe " + Ds(foe, foeB) + " ownW " + Ds(ps.Warlord, ownWB) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + tgt.TempBuffs.Count;
        }
        else
        {
            // ta10 己方：ASH40 只对己方 Vehicles(kw10)；其余三张对己方全部随从（不含督军），两个友方随从都命中。
            UnitState a, b; Snap ab, bb; bool aExpect = true, bExpect = true;
            if (r.Id == "ASH40")
            {
                a = PlaceReady(ctx, 0, 2, Get(pool, "ASH32"));         // Wraithlord：真卡池 Vehicle(kw10)
                b = PlaceReady(ctx, 0, 3, PreyCard("SCB_ASH40_NONVEHICLE", 20));
                aExpect = true; bExpect = false;
            }
            else
            {
                a = PlaceReady(ctx, 0, 2, PreyCard("SCB_FRIEND_A_" + r.Id, 20));
                b = PlaceReady(ctx, 0, 3, PreyCard("SCB_FRIEND_B_" + r.Id, 20));
            }
            ab = Snap.Of(a); bb = Snap.Of(b);
            code = RuleCore.PlayCard(ctx, 0, 0, -1, null);
            RuleCore.PumpActionQueues(ctx);
            bool da = aExpect ? Delta(a, ab, r.M, r.R, r.A, r.H) : Delta(a, ab, 0, 0, 0, 0);
            bool db = bExpect ? Delta(b, bb, r.M, r.R, r.A, r.H) : Delta(b, bb, 0, 0, 0, 0);
            statsOk = da && db && Delta(foe, foeB, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
            int rev = SweepAllExpiries(a);
            perm = rev == 0 && (aExpect ? Delta(a, ab, r.M, r.R, r.A, r.H) : Delta(a, ab, 0, 0, 0, 0)) && a.TempBuffs.Count == 0;
            detail = "code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters()
                     + " | friendlyA(" + (a == null ? "null" : a.Card.Id) + ") " + Ds(a, ab) + " expectHit=" + aExpect + " friendlyB " + Ds(b, bb) + " expectHit=" + bExpect + " foe " + Ds(foe, foeB) + " ownW " + Ds(ps.Warlord, ownWB) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + a.TempBuffs.Count;
        }
        bool ok = card != null && code == RuleCodes.OK && ps.Energy == 10 - card.Cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == r.Id
                  && OnlyScbOnce() && statsOk && perm;
        Ok(ok, r.Id + ".tactic.realPlay.deltas.exact.permanent.singleOwnerOnce", "name=" + card.Name + " " + detail);
        Covered.Add(r.Id);
    }

    // ==================================================================
    //  C · ca40 buffSelf 6 行（兵种关键词派发入口，只加载体自己）
    // ==================================================================
    static void UnitSelfPositive(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var card = Get(pool, r.Id);
        var ctx = Ctx(pool, seed: 202); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_ALLY_" + r.Id, 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_FOE_" + r.Id, 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2);
        RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(ally, ab, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(carrier);
        bool perm = rev == 0 && Delta(carrier, cb, r.M, r.R, r.A, r.H) && carrier.TempBuffs.Count == 0;
        Ok(card != null && carrier != null && fired && OnlyScbOnce() && statsOk && perm,
           r.Id + ".self." + r.Keyword + ".onlyCarrier.exact.permanent.singleOwnerOnce",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " expect=(" + r.M + "," + r.R + "," + r.A + "," + r.H + "," + r.H + ") ally " + Ds(ally, ab) + " foe " + Ds(foe, fb) + " ownW " + Ds(ps.Warlord, ownWB) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + carrier.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // ==================================================================
    //  D · ca30 buffOthers 11 行（兵种关键词派发入口）
    // ==================================================================
    static void UnitOthersPositive(List<CardDef> pool, Mat r)
    {
        switch (r.Id)
        {
            case "ASH69": OthersAsh69(pool, r); break;
            case "DA30": OthersDa30(pool, r); break;
            case "EC13": OthersEc13(pool, r); break;
            case "GSC18": OthersGsc18(pool, r); break;
            case "UM22": OthersUm22(pool, r); break;
            case "DA26": OthersDa26(pool, r); break;
            case "EC35": OthersEc35(pool, r); break;
            case "UM13": OthersUm13(pool, r); break;
            case "SW28": OthersSw28(pool, r); break;
            case "SW37": OthersSw37(pool, r); break;
            default: Ok(false, "others." + r.Id + ".noFixture", "missing fixture branch"); break;
        }
    }

    // ASH69 Strike：your units = 己方随从(含自己) + 督军；敌方不动。
    static void OthersAsh69(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 301); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_ASH69_ALLY", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_ASH69_FOE", 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(ally, ab, r.M, r.R, r.A, r.H) && Delta(ps.Warlord, ownWB, r.M, r.R, r.A, r.H) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(ally);
        bool perm = rev == 0 && Delta(ally, ab, r.M, r.R, r.A, r.H) && ally.TempBuffs.Count == 0;
        Ok(fired && OnlyScbOnce() && statsOk && perm, "ASH69.strike.friendlyMinionsInclSelf.plusOwnWarlord.enemyUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + ally.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // DA30 Teleport：all friendly troops（含自己；不含督军） +1/+1/+1。
    static void OthersDa30(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 302); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_DA30_ALLY", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_DA30_FOE", 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(ally, ab, r.M, r.R, r.A, r.H) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(ally);
        bool perm = rev == 0 && Delta(ally, ab, r.M, r.R, r.A, r.H) && ally.TempBuffs.Count == 0;
        Ok(fired && OnlyScbOnce() && statsOk && perm, "DA30.teleport.friendlyTroopsInclSelf.plusHealthMax.warlordUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + ally.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // EC13 Stimulation：all friendly troops（含自己；不含督军）+1/+1。
    static void OthersEc13(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 303); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_EC13_ALLY", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_EC13_FOE", 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(ally, ab, r.M, r.R, r.A, r.H) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(ally);
        bool perm = rev == 0 && Delta(ally, ab, r.M, r.R, r.A, r.H) && ally.TempBuffs.Count == 0;
        Ok(fired && OnlyScbOnce() && statsOk && perm, "EC13.stimulation.friendlyTroopsInclSelf.warlordUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + ally.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // GSC18 Uprising：all friendly troops（含自己；不含督军）+1/+1。
    static void OthersGsc18(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 304); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_GSC18_ALLY", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_GSC18_FOE", 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(ally, ab, r.M, r.R, r.A, r.H) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(ally);
        bool perm = rev == 0 && Delta(ally, ab, r.M, r.R, r.A, r.H) && ally.TempBuffs.Count == 0;
        Ok(fired && OnlyScbOnce() && statsOk && perm, "GSC18.uprising.friendlyTroopsInclSelf.warlordUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " | carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + ally.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // UM22 Codex：Give +1 Ranged to your **other** troops ⇒ includeSelf=0：载体自己不吃，其他友方随从吃。
    static void OthersUm22(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 305); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_UM22_ALLY", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_UM22_FOE", 20));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, 0, 0, 0, 0) && Delta(ally, ab, r.M, r.R, r.A, r.H) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(ally);
        bool perm = rev == 0 && Delta(ally, ab, r.M, r.R, r.A, r.H) && ally.TempBuffs.Count == 0 && Delta(carrier, cb, 0, 0, 0, 0);
        Ok(fired && OnlyScbOnce() && statsOk && perm, "UM22.codex.otherFriendlyTroopsOnly.carrierSelfExcluded.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " | carrier(self,excluded) " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + ally.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // DA26 Slay：all friendly Vehicles（keywordFilter=10；含自己——载体本身 kw10 Vehicle）；非载具友军/督军/敌军不动。
    static void OthersDa26(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 306); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var veh = PlaceReady(ctx, 0, 3, Get(pool, "ASH32"));       // Wraithlord：真卡池 Vehicle(kw10)
        var non = PlaceReady(ctx, 0, 1, PreyCard("SCB_DA26_NONVEHICLE", 20));   // 槽4=BoardSpec.WarlordSlot(4)=督军占位，不能用；改放空的随从槽1
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_DA26_FOE", 20));
        Snap cb = Snap.Of(carrier), vb = Snap.Of(veh), nb = Snap.Of(non), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(veh, vb, r.M, r.R, r.A, r.H) && Delta(non, nb, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(veh);
        bool perm = rev == 0 && Delta(veh, vb, r.M, r.R, r.A, r.H) && veh.TempBuffs.Count == 0;
        Ok(carrier != null && veh != null && carrier.Card.KeywordId == 10 && veh.Card.KeywordId == 10 && fired && OnlyScbOnce() && statsOk && perm,
           "DA26.slay.friendlyVehiclesInclSelf.kw10.nonVehicleUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " carrierKw=" + (carrier == null ? -1 : carrier.Card.KeywordId) + " vehKw=" + (veh == null ? -1 : veh.Card.KeywordId) + " | carrier " + Ds(carrier, cb) + " veh(ASH32) " + Ds(veh, vb) + " nonVehicle " + Ds(non, nb) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + veh.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // EC35 Cruelty：all friendly Daemons（keywordFilter=40；含自己）；非恶魔友军/督军/敌军不动；只加近战。
    static void OthersEc35(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 307); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var daemon = PlaceReady(ctx, 0, 1, Get(pool, "EC33"));     // Alluress：真卡池 Daemon(kw40)
        var non = PlaceReady(ctx, 0, 3, PreyCard("SCB_EC35_NONDAEMON", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_EC35_FOE", 20));
        Snap cb = Snap.Of(carrier), db = Snap.Of(daemon), nb = Snap.Of(non), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(daemon, db, r.M, r.R, r.A, r.H) && Delta(non, nb, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(daemon);
        bool perm = rev == 0 && Delta(daemon, db, r.M, r.R, r.A, r.H) && daemon.TempBuffs.Count == 0;
        Ok(carrier != null && daemon != null && carrier.Card.KeywordId == 40 && daemon.Card.KeywordId == 40 && fired && OnlyScbOnce() && statsOk && perm,
           "EC35.cruelty.friendlyDaemonsInclSelf.kw40.nonDaemonUntouched.meleeOnly.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " carrierKw=" + (carrier == null ? -1 : carrier.Card.KeywordId) + " daemonKw=" + (daemon == null ? -1 : daemon.Card.KeywordId) + " | carrier " + Ds(carrier, cb) + " daemon(EC33) " + Ds(daemon, db) + " nonDaemon " + Ds(non, nb) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + daemon.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // UM13 Codex：your Infantry troops（keywordFilter=5；含自己）；非步兵友军/督军/敌军不动。
    static void OthersUm13(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 308); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var inf = PlaceReady(ctx, 0, 1, Get(pool, "ASH83"));       // Autarch：真卡池 Infantry(kw5)
        var non = PlaceReady(ctx, 0, 3, Get(pool, "ASH32"));       // Wraithlord：Vehicle(kw10)
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_UM13_FOE", 20));
        Snap cb = Snap.Of(carrier), ib = Snap.Of(inf), nb = Snap.Of(non), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(inf, ib, r.M, r.R, r.A, r.H) && Delta(non, nb, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(inf);
        bool perm = rev == 0 && Delta(inf, ib, r.M, r.R, r.A, r.H) && inf.TempBuffs.Count == 0;
        Ok(carrier != null && inf != null && non != null && carrier.Card.KeywordId == 5 && inf.Card.KeywordId == 5 && non.Card.KeywordId == 10 && fired && OnlyScbOnce() && statsOk && perm,
           "UM13.codex.friendlyInfantryInclSelf.kw5.vehicleAndHeroUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " carrierKw=" + (carrier == null ? -1 : carrier.Card.KeywordId) + " infKw=" + (inf == null ? -1 : inf.Card.KeywordId) + " nonKw=" + (non == null ? -1 : non.Card.KeywordId) + " | carrier " + Ds(carrier, cb) + " infantry(ASH83) " + Ds(inf, ib) + " vehicle(ASH32) " + Ds(non, nb) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + inf.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // SW28 Rally：all friendly units with Pack（traitsFilter=610；含自己）；不带 Pack 的友军/督军/敌军不动；只加生命（当前+上限各+1）。
    static void OthersSw28(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 309); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var pack = PlaceReady(ctx, 0, 1, Get(pool, "SW37"));       // Wulfen Dreadnought：真卡池带 Pack
        var non = PlaceReady(ctx, 0, 3, PreyCard("SCB_SW28_NOPACK", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_SW28_FOE", 20));
        Snap cb = Snap.Of(carrier), pb = Snap.Of(pack), nb = Snap.Of(non), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(pack, pb, r.M, r.R, r.A, r.H) && Delta(non, nb, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(pack);
        bool perm = rev == 0 && Delta(pack, pb, r.M, r.R, r.A, r.H) && pack.TempBuffs.Count == 0;
        Ok(carrier != null && pack != null && carrier.Has("pack") && pack.Has("pack") && fired && OnlyScbOnce() && statsOk && perm,
           "SW28.rally.friendlyPackInclSelf.packTrait610.packTargetsGotHealthCurrentAndMax.nonPackUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " carrierPack=" + (carrier != null && carrier.Has("pack")) + " allyPack=" + (pack != null && pack.Has("pack")) + " | carrier " + Ds(carrier, cb) + " packAlly(SW37) " + Ds(pack, pb) + " nonPack " + Ds(non, nb) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + pack.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // SW37 Rally：all friendly units with Pack（含自己）+2 近战（只加近战）。
    static void OthersSw37(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 310); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var pack = PlaceReady(ctx, 0, 1, Get(pool, "SW28"));       // Blackmane Aggressor：真卡池带 Pack
        var non = PlaceReady(ctx, 0, 3, PreyCard("SCB_SW37_NOPACK", 20));
        var foe = PlaceReady(ctx, 1, 2, PreyCard("SCB_SW37_FOE", 20));
        Snap cb = Snap.Of(carrier), pb = Snap.Of(pack), nb = Snap.Of(non), fb = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(carrier, cb, r.M, r.R, r.A, r.H) && Delta(pack, pb, r.M, r.R, r.A, r.H) && Delta(non, nb, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(foe, fb, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(pack);
        bool perm = rev == 0 && Delta(pack, pb, r.M, r.R, r.A, r.H) && pack.TempBuffs.Count == 0;
        Ok(carrier != null && pack != null && carrier.Has("pack") && pack.Has("pack") && fired && OnlyScbOnce() && statsOk && perm,
           "SW37.rally.friendlyPackInclSelf.meleePlus2Only.nonPackUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " carrierPack=" + (carrier != null && carrier.Has("pack")) + " allyPack=" + (pack != null && pack.Has("pack")) + " | carrier " + Ds(carrier, cb) + " packAlly(SW28) " + Ds(pack, pb) + " nonPack " + Ds(non, nb) + " ownW " + Ds(ps.Warlord, ownWB) + " foe " + Ds(foe, fb) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + pack.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // EC32 Daemonette Rally：Give −1/−1 to **an enemy troop**（ta30 点定 chosen）；只有 chosen 敌人掉，自己/友军/其他敌人/双方督军不动。
    static void UnitOthersEc32(List<CardDef> pool, Mat r)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 320); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, r.Id));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_EC32_ALLY", 20));
        var foe = PlaceReady(ctx, 1, 2, FoeCardR("SCB_EC32_TARGET", 3, 10, 3));
        var foeOther = PlaceReady(ctx, 1, 1, FoeCardR("SCB_EC32_OTHER", 3, 10, 3));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), fb = Snap.Of(foe), ob = Snap.Of(foeOther), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, r.Keyword, 0, 2, foe); RuleCore.PumpActionQueues(ctx);
        bool statsOk = Delta(foe, fb, r.M, r.R, r.A, r.H) && Delta(foeOther, ob, 0, 0, 0, 0) && Delta(carrier, cb, 0, 0, 0, 0) && Delta(ally, ab, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        int rev = SweepAllExpiries(foe);
        bool perm = rev == 0 && Delta(foe, fb, r.M, r.R, r.A, r.H) && foe.TempBuffs.Count == 0;
        Ok(carrier != null && foe != null && fired && OnlyScbOnce() && statsOk && perm,
           "EC32.rally.chosenEnemyTroopOnly.minus1MeleeMinus1Ranged.selfAlliesOtherEnemyWarlordsUntouched.onlyOnce.permanent",
           "fired=" + fired + " " + Counters() + " | target(atk3,rng3) " + Ds(foe, fb) + " expect=(-1,-1,0,0,0) otherEnemy " + Ds(foeOther, ob) + " carrier " + Ds(carrier, cb) + " ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, ownWB) + " foeW " + Ds(os.Warlord, foeWB) + " sweepRemoved=" + rev + " tempBuffs=" + foe.TempBuffs.Count);
        Covered.Add(r.Id);
    }

    // ==================================================================
    //  边界
    // ==================================================================
    // EC32 负值投影夹 0：atk1/rng1 第一次 −1 ⇒ 0/0；第二次再 −1 ⇒ 仍 0/0（不出现负攻）；总量两条修饰。
    static void BoundaryEc32Floor(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 401); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "EC32"));
        var weak = PlaceReady(ctx, 1, 2, FoeCardR("SCB_EC32_WEAK", 1, 10, 1));
        Snap wb = Snap.Of(weak);
        bool f1 = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 2, weak); RuleCore.PumpActionQueues(ctx);
        bool firstOk = Delta(weak, wb, -1, -1, 0, 0) && weak.Attack == 0 && weak.RangedAttack == 0;
        Snap w1 = Snap.Of(weak);
        bool f2 = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 2, weak); RuleCore.PumpActionQueues(ctx);
        bool secondOk = Delta(weak, w1, 0, 0, 0, 0) && weak.Attack == 0 && weak.RangedAttack == 0 && weak.Health == wb.Hp && weak.MaxHealth == wb.Max;
        Ok(f1 && f2 && firstOk && secondOk && ScbExec == 2 && DhExec == 0 && W3Exec == 0 && PilotExec == 0,
           "EDGE.EC32.negative.floorClampZero.rangedZeroStaysZero.secondStackNoNegative",
           "fired=" + f1 + "/" + f2 + " " + Counters() + " | base(atk1,rng1) after1=" + Ds(weak, wb) + " after2=" + (weak.Attack) + "/" + (weak.RangedAttack) + " appliedStatMods=" + weak.StatMods.Count);
    }

    // 重复施加（正） ：BL54 Drach'nyen 同一目标吃两次 ⇒ 近战 +4 再 +4 = +8（永久叠加）；其他属性不动；两张都扣费进弃牌。
    static void BoundaryRepeatPositive(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "BL54");
        var ctx = Ctx(pool, seed: 402); var ps = ctx.Players[0];
        ps.Energy = 20; ps.MaxEnergy = 20;
        var tgt = PlaceReady(ctx, 0, 2, PreyCard("SCB_BL54_STACK", 20));
        Snap tb = Snap.Of(tgt);
        ps.Hand.Add(ctx.NewInstance(card)); ps.Hand.Add(ctx.NewInstance(card));
        int c1 = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        bool after1 = Delta(tgt, tb, 4, 0, 0, 0) && ScbExec == 1 && tgt.Attack == tb.Atk + 4;
        int c2 = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        bool after2 = Delta(tgt, tb, 8, 0, 0, 0) && ScbExec == 2 && tgt.Attack == tb.Atk + 8;
        Ok(card != null && c1 == RuleCodes.OK && c2 == RuleCodes.OK && after1 && after2 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && ps.Energy == 8 && ps.Discard.Count == 2,
           "EDGE.repeat.BL54.castTwiceSameTarget.meleePlus4ThenPlus8.permanentStack",
           "codes=" + c1 + "/" + c2 + " energy=" + ps.Energy + " discard=" + ps.Discard.Count + " " + Counters() + " | after1 " + "atk=" + (tb.Atk + 4) + " after2 " + Ds(tgt, tb) + " statMods=" + tgt.StatMods.Count);
    }

    // 离场：GSC18 的 Rally 是 immediate/intrinsic（非 while-in-play）；给出去后来源离开棋盘，队友身上的 +1/+1 仍在。
    static void BoundaryCarrierLeavesPlay(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = Ctx(pool, seed: 403); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "GSC18"));
        var ally = PlaceReady(ctx, 0, 3, PreyCard("SCB_GSC18_STAYS", 20));
        Snap ab = Snap.Of(ally);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "uprising", 0, 2); RuleCore.PumpActionQueues(ctx);   // GSC18 truth trigger680=Uprising（矩阵/OthersGsc18 的 r.Keyword）
        bool before = Delta(ally, ab, 1, 1, 0, 0) && ScbExec == 1;
        ps.Board[2] = null; carrier.Health = 0;          // 夹具模拟来源离场（不触发死亡链，只移出棋盘）
        RuleCore.PumpActionQueues(ctx);
        bool after = ps.Board[2] == null && Delta(ally, ab, 1, 1, 0, 0) && !ally.Has("whileinplay") && ally.TempBuffs.Count == 0;
        Ok(carrier != null && ally != null && fired && before && after && OnlyScbOnce(),
           "EDGE.leavePlay.GSC18.carrierRemoved.allyBuffRemainsIntrinsicPermanent",
           "fired=" + fired + " " + Counters() + " | ally afterBuff+afterCarrierGone " + Ds(ally, ab) + " carrierOnBoard=" + (ps.Board[2] != null));
    }

    // Synapse 让路：BL54 点定一个带 Synapse 的友方目标 ⇒ 正文 body owner=false，整条交回旧路（本波计数 0），避免只有首发结构化、邻格走旧路的半 owner。
    static void BoundarySynapseFallback(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "BL54");
        var ctx = Ctx(pool, seed: 404); var ps = ctx.Players[0];
        var tgt = PlaceReady(ctx, 0, 2, PreyCard("SCB_BL54_SYNAPSE", 20));
        bool plainOwned = RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(card, null) && RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(card, tgt);
        tgt.AddKeyword(KeywordTable.Synapse, 1);
        bool synOne = RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(card, tgt);
        bool stillCardOwner = RuleCore.StructuredStatCostBuffOwnsTacticForTest(card);
        ps.Hand.Add(ctx.NewInstance(card));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
        Ok(card != null && plainOwned && !synOne && stillCardOwner && tgt.Has("synapse") && code == RuleCodes.OK && ScbExec == 0 && PilotExec == 0,
           "EDGE.synapseFallback.BL54.onSynapseTarget.bodyOwnerFalse.realPlayFallsBackOldPath.scbExecZero",
           "plainBodyOwned=" + plainOwned + " synapseBodyOwned=" + synOne + " cardOwner=" + stillCardOwner + " code=" + code + " energy=" + ps.Energy + " " + Counters());
    }

    // ==================================================================
    //  负例：未接管近邻不误抢；旧主仍归旧主
    // ==================================================================
    static void SectionNegatives(List<CardDef> pool)
    {
        string[][] excluded =
        {
            new[] { "UM96", "Oath2 付费组" }, new[] { "d19e8b68aaa9a884781d06697ad237a6", "复合目标类 Infantry or Beast（旧 PlayCard 选靶待单独取证）" }, new[] { "507f79fa60945d04e93fe806aca912b7", "复合目标类 Battlesuit or Vehicle（同上）" },
            new[] { "4d4b9170663891f488c0e96ee8e55ba1", "untilEndOfTurn" }, new[] { "BL20", "untilEndOfTurn" }, new[] { "DA53", "untilPlayerTurnStart" }, new[] { "BL41", "valueOptions" },
            new[] { "BL40", "multiplier" }, new[] { "GOF4", "multiplier" }, new[] { "AM38", "whileInPlayVariable/extrinsicVariable" }, new[] { "UM18", "whileInPlayVariable" },
            new[] { "TAU20", "whileInPlay + 手牌 costChange" }, new[] { "AM4", "手牌选牌 costChange" }, new[] { "GSC67", "敌方手牌选牌 costChange" }, new[] { "UM74", "手牌选牌 costChange" },
            new[] { "EC23", "随机取1 maxTargets" }, new[] { "EC3", "conditionsFilter+随机" }, new[] { "GOF67", "触发300 Mob ta100相邻" },
        };
        bool all = true; string bad = "";
        foreach (var e in excluded)
        {
            var c = Get(pool, e[0]);
            bool owned = ScbOwnsAny(c);
            if (c == null || owned) { all = false; bad += " " + e[0] + "(present=" + (c != null) + ",owned=" + owned + ")"; }
        }
        Ok(all, "negative.gate.rejects.excludedNeighbours." + excluded.Length, "rejectedAll=" + all + bad);
        foreach (var e in excluded)
        {
            var c = Get(pool, e[0]);
            Ok(c != null && !ScbOwnsAny(c), "negative.gate." + e[0] + ".staysLegacy", e[1]);
        }
        // 旧主不受影响（静态）
        var am10 = Get(pool, "AM10");
        Ok(am10 != null && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally") && !RuleCore.StructuredStatCostBuffOwnsKeywordForTest(am10, "rally"), "negative.oldPilot15.AM10.stillOldPilot.notScb");
        var da24 = Get(pool, "DA24");
        Ok(da24 != null && !RuleCore.StructuredStatCostBuffOwnsKeywordForTest(da24, "slay") && !RuleCore.StructuredStatCostBuffOwnsTriggerForTest(da24, 120), "negative.B02w3.DA24.notScbOwned");
        var bl42 = Get(pool, "BL42");
        Ok(bl42 != null && !RuleCore.StructuredStatCostBuffOwnsTacticForTest(bl42) && !RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(bl42, null), "negative.B02w3.BL42.notScbOwned");
        var um36 = Get(pool, "UM36");
        Ok(um36 != null && RuleCore.StructuredDrawDeckOwnsTacticForTest(um36) && !RuleCore.StructuredStatCostBuffOwnsTacticForTest(um36), "negative.B06.UM36.stillDrawDeck.notScb");
    }

    // 旧主真实入口回归：本波新增的转接不得截断旧路（ScbExec==0，旧计数照常）。
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        ResetCounters();
        var bl42 = Get(pool, "BL42");
        var ctx = Ctx(pool, seed: 505); var ps = ctx.Players[0];
        ps.Hand.Add(ctx.NewInstance(bl42));
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        Ok(bl42 != null && code == RuleCodes.OK && ScbExec == 0 && W3Exec == 1 && DhExec == 0 && PilotExec == 0 && DrawExec == 0,
           "REG.tacticWrapper.fallsThroughToDrawDeckThenB02.BL42.w3Once.scbZero", "code=" + code + " " + Counters());

        ResetCounters();
        var da24 = Get(pool, "DA24");
        var ctx2 = Ctx(pool, seed: 506); var own = ctx2.Players[0];
        var carrier = PlaceReady(ctx2, 0, 2, da24);
        bool fired = RuleCore.FireTriggerAtForTest(ctx2, carrier, "slay", 0, 2); RuleCore.PumpActionQueues(ctx2);
        Ok(da24 != null && carrier != null && fired && ScbExec == 0 && W3Exec == 1 && PilotExec == 0 && DhExec == 0 && DrawExec == 0,
           "REG.keywordPath.fallsThroughToB02.regW3.DA24.slay.w3Once.scbZero", "fired=" + fired + " " + Counters());
    }

    // ==================================================================
    //  形状漂移：只改 cards_truth 的内存副本；owner 必须 false；漂移态真实 PlayCard 计数 0 且仍能出牌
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
            bool owned = ScbOwnsAny(card);
            bool body = card != null && RuleCore.StructuredStatCostBuffOwnsTacticBodyForTest(card, null);
            detail = "installed=" + installed + " ownedAny=" + owned + " ownsBody=" + body + " label=" + label;
            return installed && card != null && !owned && !body;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        string detail;
        Ok(DriftRejected(pool, original, "BL54", "\"meleeAttackChange\":4", "\"meleeAttackChange\":5", "value 4->5", out detail), "DRIFT.BL54.value4to5.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL54", "\"meleeAttackChange\":4", "\"meleeAttackChange\":0", "value 4->0 (zero payload)", out detail), "DRIFT.BL54.value4to0.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL54", "\"meleeAttackChange\":4}}", "\"meleeAttackChange\":4,\"untilEndOfTurn\":1}}", "add untilEndOfTurn", out detail), "DRIFT.BL54.timed.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL54", "\"buff\":{\"buffType\":1,\"meleeAttackChange\":4}}", "\"buff\":{\"buffType\":1,\"meleeAttackChange\":4},\"damage\":{\"minDamage\":1,\"maxDamage\":1}}", "add sibling damage", out detail), "DRIFT.BL54.siblingDamage.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL54", "\"chosenAbility\":30", "\"chosenAbility\":31", "ca 30->31", out detail), "DRIFT.BL54.ca30to31.notOwned", detail);
        Ok(DriftRejected(pool, original, "BL54", "\"buffType\":1", "\"buffType\":2", "buffType 1->2", out detail), "DRIFT.BL54.buffType1to2.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC8", "\"playersAffected\":10", "\"playersAffected\":20", "pa 10->20", out detail), "DRIFT.EC8.pa10to20.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC8", "\"trigger\":720", "\"trigger\":721", "trigger 720->721", out detail), "DRIFT.EC8.trigger.notOwned", detail);
        Ok(DriftRejected(pool, original, "EC8", "\"rangeAttackChange\":1}}", "\"rangeAttackChange\":1,\"extrinsic\":1}}", "add extrinsic", out detail), "DRIFT.EC8.extrinsic.notOwned", detail);
        Ok(DriftRejected(pool, original, "GSC43", "\"armourChange\":1", "\"armourValueOptions\":201", "armour value -> valueOptions 201", out detail), "DRIFT.GSC43.valueOptions.notOwned", detail);

        bool restored = true;
        foreach (var r in Rows) { var c = Get(pool, r.Id); restored &= c != null && ScbOwnsAny(c); }
        Ok(restored, "DRIFT.restored.allRowsOwnedAgain", "restored=" + restored);

        // 漂移态真实入口：BL54 melee 4→5 ⇒ 本波不接管（ScbExec==0），真 PlayCard 由旧正文路照常完成扣费/弃牌。
        string mutated = ReplaceInCard(original, "BL54", "\"meleeAttackChange\":4", "\"meleeAttackChange\":5");
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT.BL54.fallback.fixtureMutation", "not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, "BL54");
            ResetCounters();
            var ctx = Ctx(pool, seed: 606); var ps = ctx.Players[0];
            var tgt = PlaceReady(ctx, 0, 2, PreyCard("SCB_DRIFT_TGT", 20));
            ps.Hand.Add(ctx.NewInstance(card));
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, tgt); RuleCore.PumpActionQueues(ctx);
            Ok(installed && card != null && code == RuleCodes.OK && ScbExec == 0 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == "BL54" && ps.Energy == 10 - card.Cost && PilotExec == 0 && DrawExec == 0,
               "DRIFT.BL54.fallback.realPlay.oldPath.scbZero",
               "installed=" + installed + " code=" + code + " energy=" + ps.Energy + "/" + (10 - card.Cost) + " discard=" + ps.Discard.Count + " " + Counters() + " targetAtk=" + tgt.Attack + " (old text path result not judged by B03)");
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }
}
