// B473_DamageHeal_Wave4_Assert.cs — 会话 474 · B02「伤害与治疗族」波 4 Editor 断言（at-turn 第四通道 · AM67）
//
// 覆盖：Core/StructuredAbility_DamageHealWave4.cs 的 `_structuredDamageHealWave4Rows` **1 行 / 1 卡**：
//   AM67 Aquilon Servo-Sentry（unit · truth trigger=40 TurnEnd · ca10 doDamage · dmg1 固定 · ta10 敌/督军/随从/残骸
//        · cond220 excludeCondition=1 · maxTargets=1 · targetSelectMethod=0 random）。
// 真实入口：`RuleCore.NewBattle → BeginTurn(P0 第一回合) → PlayCard(真卡 AM67) → EndTurn`（真 ResolveAtTurn("turn_end")
//   → 发 EvtKind.Trigger → EnqueueAbility → 泵点 AtTurnUnitJobDeferred → ExecuteStructuredDamageHealWave4AtTurnUnit）。
// 随机断言（固定 seed × 16 局）：不假设具体命中谁；逐局断言恰好 1 个合法敌人掉 1（含督军/随从/残骸/带甲候选都在池里），
//   且 16 局里至少出现 2 种不同命中者（证明 selectMethod0 真随机、maxTargets1 只取 1 个）。
// 本代理只跑 Roslyn typecheck（worktree 覆盖源 · 运行时 0 / 编辑器 0），未运行 Unity/Player；以主对话 batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B473_DamageHeal_Wave4_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B473_DamageHeal_Wave4_Assert
{
    const string Tag = "[B473DH4]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, lane, phase, triggerName, triggerNumber, ca, shape
    static readonly string[][] Matrix =
    {
        new[] { "AM67", "at-turn", "turn_end", "TurnEnd", "40", "10", "fixed1_randomEnemy_exclDoomed_max1" },
    };
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "artifice", "backlash", "regiment", "mob", "teleport", "uprising", "usefaith" };
    static readonly int[] AllTriggers = { 0, 30, 40, 41, 50, 60, 80, 90, 120, 130, 145, 185, 187, 190, 300, 301, 410, 560, 580, 605, 610, 630, 660, 670, 680, 690, 695, 700, 701, 710, 715 };
    static readonly int[] Seeds = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
    // 现读卡池里除 AM67 以外的棋盘 at-turn 单位（旧文本路）；本波必须一个都不认领。
    static readonly string[] OtherAtTurnUnits = { "AM18", "BL67", "EC17", "GSC5", "SAU20", "GOF80", "GOF90", "GOF82", "GOF86", "SOR66", "SOR70", "TAU6", "TAU7", "TAU10", "TAU13", "TL6", "TL8", "TL37" };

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
        var d0 = new List<CardDef> { new CardDef("B473W4_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B473W4_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    /// <summary>多回合夹具（会话474 主对话首跑两条红的修正）：`Ctx` 把双方牌库清空 ⇒ 后续 BeginTurn 从空牌库抽牌会吃既有疲劳伤害
    /// （主树实跑读数：每次空抽扣 5 血），污染督军 HP 断言。这里在进回合前给**双方牌库垫白板牌**（无正文/无触发/不参与任何判定），
    /// 只隔离「抽牌疲劳」这一项混杂；AM67/TAU6 的 1 点/2 点伤害语义与断言阈值一律不放宽。</summary>
    static BattleContext CtxWithBlankDecks(List<CardDef> pool, int seed, int each = 24)
    {
        var ctx = Ctx(pool, seed);
        var blank = new CardDef("B473W4_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
        for (int p = 0; p < 2; p++)
            for (int i = 0; i < each; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(blank));
        return ctx;
    }

    /// <summary>推进到 P0 的第一个回合（Turn=1 ∧ Active=0），与 RuleEngineTest.ToP1Turn(ctx,1) 同一口径。</summary>
    static void EnterFirstTurn(BattleContext ctx)
    {
        int guard = 0;
        while ((ctx.Turn != 1 || ctx.Active != 0) && guard++ < 8)
        {
            if (ctx.Turn == 0) RuleCore.BeginTurn(ctx);
            else { RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx); }
        }
    }

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDamageHealWave4ForTest();
    }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }

    static UnitState OnBoardAt(PlayerState ps, int slot) { return ps != null && BoardSpec.IsValid(slot) ? ps.Board[slot] : null; }
    static int WarlordHp(BattleContext ctx, int p) { return ctx != null && ctx.Players[p] != null && ctx.Players[p].Warlord != null ? ctx.Players[p].Warlord.Health : -999; }

    /// <summary>直接摆一枚合成单位（同波3 夹具）：不进手牌/不花能量，只为给出可区分的命中读数（Loss）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static CardDef PreyCard(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0); }
    static int Loss(UnitState u, int hp0) { return u == null ? -999 : hp0 - u.Health; }
    static string JoinInts(List<int> xs) { return "[" + string.Join(",", xs.Select(x => x.ToString()).ToArray()) + "]"; }

    static int PlayAm67(BattleContext ctx, CardDef card, PlayerState ps, out UnitState carrier)
    {
        carrier = null;
        if (ctx == null || card == null || ps == null) return -999;
        ps.Hand.Add(ctx.NewInstance(card));
        int handIndex = ps.Hand.Count - 1;       // 垫牌夹具会让手牌里已有抽到的白板牌 ⇒ 打出刚追加的 AM67，不写死下标 0
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, handIndex, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        carrier = landed >= 0 ? OnBoardAt(ps, landed) : null;
        return code;
    }

    /// <summary>广播那一拍发的 TurnEnd 触发事件是否被 NoteTriggerTargetSink 事后填进了敌方落点（只读 Signals）。</summary>
    static bool HasTurnEndEventWithEnemyTarget(BattleContext ctx, CardDef card)
    {
        if (ctx == null || ctx.Signals == null || card == null) return false;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e == null) continue;
            if (e.Kind == EvtKind.Trigger && e.Keyword == "TurnEnd" && e.Effect == "turn_end" && e.CardId == card.Name
                && e.TargetPlayer == 1 && e.TargetSlot >= 0 && e.TargetSlot < BoardSpec.Size && !string.IsNullOrEmpty(e.TargetCardId))
                return true;
        }
        return false;
    }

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
            Try(delegate { Am67RandomOneEnemyPerTurnEnd(pool); }, "AM67_RANDOM");
            Try(delegate { Am67ArmouredEnemiesStillNetOne(pool); }, "AM67_ARMOUR");
            Try(delegate { Am67EachTurnBothOwners(pool); }, "AM67_EACH_TURN");
            Try(delegate { Am67Cond220ExcludesDoomed(pool); }, "AM67_COND220");
            Try(delegate { Am67ContextRemnantDoesNotFire(pool); }, "AM67_CONTEXT");
            Try(delegate { Tau6OldAtTurnUnaffected(pool); }, "TAU6_OLD");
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
        Ok(RuleCore.StructuredDamageHealWave4CountForTest == Matrix.Length, "data.wave4.count", "runtime=" + RuleCore.StructuredDamageHealWave4CountForTest + " matrix=" + Matrix.Length);
        Ok(RuleCore.StructuredDamageHealWithWave4CountForTest == 54 && RuleCore.StructuredDamageHealOverallCountForTest == 53 && RuleCore.StructuredDamageHealTotalCountForTest == 43
           && RuleCore.StructuredDamageHealAllCountForTest == 38 && RuleCore.StructuredDamageHealWhitelistCountForTest == 21 && RuleCore.StructuredDamageHealWave3CountForTest == 10,
           "data.count.withWave4_54.oldWaves37Kept",
           "withW4=" + RuleCore.StructuredDamageHealWithWave4CountForTest + " overall(noW4)=" + RuleCore.StructuredDamageHealOverallCountForTest + " oldTotal=" + RuleCore.StructuredDamageHealTotalCountForTest
           + " oldWave1+2a=" + RuleCore.StructuredDamageHealAllCountForTest + " oldWave1=" + RuleCore.StructuredDamageHealWhitelistCountForTest + " w3=" + RuleCore.StructuredDamageHealWave3CountForTest);
        var ids = RuleCore.StructuredDamageHealWave4IdsForTest();
        bool same = ids != null && ids.Length == Matrix.Length && ids.Distinct().Count() == ids.Length;
        if (same) foreach (var r in Matrix) same &= ids.Contains(r[0]);
        Ok(same, "data.wave4.idsMatchMatrix.unique", "n=" + (ids == null ? -1 : ids.Length) + " ids=" + (ids == null ? "null" : string.Join(",", ids)));

        foreach (var r in Matrix)
        {
            string id = r[0], phase = r[2], tname = r[3]; int trig = int.Parse(r[4]), ca = int.Parse(r[5]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool truthOk = false; string got = "missing";
            if (t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0]; var d = lg.damage; var tc = lg.targetCriteria; var h = lg.heal;
                bool headOk = a.trigger == trig && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == 0 && a.randomAbilityChoice == 0;
                bool tcOk = tc != null && tc.targetsAffected == 10 && tc.friendlyUnits == 0 && tc.enemyUnits == 1 && tc.includeHero == 1 && tc.includeMinions == 1 && tc.includeRemnants == 1
                            && tc.conditionsFilter == 220 && tc.excludeCondition == 1 && tc.maxTargets == 1 && tc.targetSelectMethod == 0 && tc.keywordFilter == 0 && tc.traitsFilter == 0;
                bool dmgOk = d != null && d.minDamage == 1 && d.maxDamage == 1 && d.damageType == 0 && d.valueOptions == 0;
                bool lgOk = lg.chosenAbility == ca && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                            && (h == null || (h.minValue == 0 && h.maxValue == 0 && h.valueOptions == 0));
                truthOk = headOk && tcOk && dmgOk && lgOk;
                got = "trig=" + a.trigger + " tv=" + a.triggerValue + " ctx=" + a.abilityContext + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier
                    + " tc(ta=" + (tc == null ? -1 : tc.targetsAffected) + ",en=" + (tc == null ? -1 : tc.enemyUnits) + ",h/m/r=" + (tc == null ? -1 : tc.includeHero) + "/" + (tc == null ? -1 : tc.includeMinions) + "/" + (tc == null ? -1 : tc.includeRemnants)
                    + ",cond=" + (tc == null ? -1 : tc.conditionsFilter) + ",ex=" + (tc == null ? -1 : tc.excludeCondition) + ",max=" + (tc == null ? -1 : tc.maxTargets) + ",sel=" + (tc == null ? -1 : tc.targetSelectMethod) + ")"
                    + " dmg=" + (d == null ? "null" : (d.minDamage + "-" + d.maxDamage + " t" + d.damageType + " vo" + d.valueOptions)) + " truthOk=" + truthOk;
            }
            Ok(card != null && t != null && truthOk, "data.truth." + id, got);

            bool okAtTurn = false, oldGeneric = false, oldPilot = false, okTac = false;
            if (card != null)
            {
                okAtTurn = RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(card, phase);
                foreach (var k in AllKeywords)
                {
                    oldGeneric |= RuleCore.StructuredDamageHealOwnsKeywordForTest(card, k);
                    oldPilot |= RuleCore.StructuredPilotOwnsKeywordForTest(card, k);
                }
                foreach (var n in AllTriggers)
                {
                    oldGeneric |= RuleCore.StructuredDamageHealOwnsTriggerForTest(card, n);
                    oldPilot |= RuleCore.StructuredPilotOwnsTriggerForTest(card, n);
                }
                okTac = RuleCore.StructuredDamageHealOwnsTacticForTest(card);
            }
            Ok(okAtTurn, "data.owner." + id + ".atTurnOnly." + phase + "." + tname + ".40", "ownsAtTurn=" + okAtTurn);
            Ok(!oldGeneric && !oldPilot && !okTac, "data.owner." + id + ".notOwnedByOldKeywordTriggerTacticOrPilot", "oldGeneric=" + oldGeneric + " oldPilot=" + oldPilot + " tactic=" + okTac);
            Ok(card != null && !RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(card, "turn_start"), "data.owner." + id + ".wrongPhase.turn_start.false", "atTurnOwnerTurnStart=" + (card != null && RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(card, "turn_start")));
        }

        // 旧波次不受影响：波1/2a/2b/3 抽样仍归原表（W4 一个都不认领，也不执行）
        ResetCounters();
        foreach (var id in new[] { "BL15", "SAU25", "BL68", "UM23", "AM57", "SAU42", "DA24", "BL42", "SOR14" })
        {
            var c = Get(pool, id);
            bool owned = false, w4 = false;
            if (c != null)
            {
                foreach (var k in AllKeywords) owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
                owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(c);
                w4 = RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_end") || RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_start");
            }
            Ok(c != null && owned && !w4, "data.earlierWaves.stillOwned.notWave4." + id, "owned=" + owned + " w4=" + w4);
        }
        var am10 = Get(pool, "AM10");
        Ok(am10 != null && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally") && !RuleCore.StructuredDamageHealOwnsKeywordForTest(am10, "rally") && !RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(am10, "turn_end"),
           "data.oldPilot15.untouched.AM10", "oldPilotOwnsRally=" + (am10 != null && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally")));
        Ok(W4Exec == 0 && W3Exec == 0 && DhExec == 0 && PilotExec == 0, "data.ownershipChecks.didNotExecute", "w4=" + W4Exec + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec);
    }

    // ==================================================================
    //  ① AM67 · 真实 PlayCard → P0 回合结束：每回合恰随机打 1 个敌人 1 点（候选人 = 敌督军/随从/带甲随从/残骸；己方不中）
    // ==================================================================
    static void Am67RandomOneEnemyPerTurnEnd(List<CardDef> pool)
    {
        var card = Get(pool, "AM67");
        var chosenIds = new List<string>();
        bool allOk = true; string bad = ""; string sample = "";
        bool allEventTargets = true;
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed);
            EnterFirstTurn(ctx);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            ps.Energy = 10; ps.MaxEnergy = 10;
            bool turnOk = ctx.Turn == 1 && ctx.Active == 0;
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            var ownAlly = PlaceReady(ctx, 0, 1, PreyCard("B473W4_AM67_OWNALLY", 12));
            const int HP = 20;
            var m1 = PlaceReady(ctx, 1, 3, PreyCard("B473W4_AM67_M1", HP));                 // 普通随从（先取 PlayOrder）
            var m2 = PlaceReady(ctx, 1, 1, PreyCard("B473W4_AM67_M2", HP));                 // 普通随从（后取 PlayOrder）
            var arm = PlaceReady(ctx, 1, 2, PreyCard("B473W4_AM67_ARM", HP)); arm.AddKeyword(KeywordTable.Armour, 3);   // 带甲随从
            var rem = PlaceReady(ctx, 1, 5, PreyCard("B473W4_AM67_REM", HP)); rem.IsRemnant = true;                     // 残骸（includeRemnants=1）
            UnitState carrier;
            int code = PlayAm67(ctx, card, ps, out carrier);
            bool preOk = card != null && turnOk && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "AM67"
                         && carrier.IsAlive && ps.Energy == 9 && W4Exec == 0 && W3Exec == 0 && DhExec == 0 && PilotExec == 0
                         && ownAlly != null && m1 != null && m2 != null && arm != null && rem != null && arm.Armor == 3 && rem.IsRemnant;

            RuleCore.EndTurn(ctx);      // P0 的回合结束 ⇒ 真 ResolveAtTurn("turn_end") ⇒ AM67 的 TurnEnd(40) 结构化作业
            int dHero = Loss(os.Warlord, w1), d1 = Loss(m1, HP), d2 = Loss(m2, HP), dArm = Loss(arm, HP), dRem = Loss(rem, HP), dOwnAlly = Loss(ownAlly, 12);
            var deltas = new List<int> { dHero, d1, d2, dArm, dRem };
            int hits = 0; bool each = true;
            foreach (int d in deltas) { if (d != 0) { hits++; if (d != 1) each = false; } }
            string pick = dHero == 1 ? "HERO" : d1 == 1 ? "M1" : d2 == 1 ? "M2" : dArm == 1 ? "ARM" : dRem == 1 ? "REM" : "none";
            if (dHero == 1) chosenIds.Add("HERO"); if (d1 == 1) chosenIds.Add("M1"); if (d2 == 1) chosenIds.Add("M2"); if (dArm == 1) chosenIds.Add("ARM"); if (dRem == 1) chosenIds.Add("REM");
            bool evtOk = HasTurnEndEventWithEnemyTarget(ctx, card); allEventTargets &= evtOk;
            bool ok = preOk && W4Exec == 1 && W3Exec == 0 && DhExec == 0 && PilotExec == 0 && each && hits == 1
                      && dOwnAlly == 0 && WarlordHp(ctx, 0) == w0 && carrier.IsAlive && carrier.Health == carrier.MaxHealth && evtOk;
            if (!ok)
            {
                allOk = false;
                bad += " seed=" + seed + ":turn=" + ctx.Turn + "/" + ctx.Active + " code=" + code + " energy=" + ps.Energy + " w4=" + W4Exec + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec
                     + " deltas(hero,m1,m2,arm,rem)=" + JoinInts(deltas) + " ownAlly=" + dOwnAlly + " ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " preOk=" + preOk + " evtOk=" + evtOk + ";";
            }
            if (seed == 0) sample = "seed0 pick=" + pick + " deltas(hero,m1,m2,arm,rem)=[" + dHero + "," + d1 + "," + d2 + "," + dArm + "," + dRem + "] ownAlly=0 ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " carrier=" + (carrier == null ? -99 : carrier.Health) + "/" + (carrier == null ? -99 : carrier.MaxHealth);
        }
        Covered.Add("AM67");
        Ok(allOk, "AM67.turnEnd.eachTurn.randomEnemy.inclHeroMinionsRemnantsArmoured.maxTargets1.exactOneTookNet1.noOldTextDoubleRun.singleOwnerOnce.noOwnDamage", sample + bad);
        Ok(allEventTargets, "AM67.turnEnd.broadcastTriggerEvent.targetFilledByStructuredPath", "all16Seeds=" + allEventTargets);
        var distinct = chosenIds.Distinct().ToList();
        Ok(distinct.Count >= 2, "AM67.randomSelection.variedAcrossSeeds.notAlwaysSameTarget", "distinctChosen=[" + string.Join(",", distinct.ToArray()) + "] picks=" + chosenIds.Count);
    }

    // ==================================================================
    //  ② AM67 · 护甲：raw=1 经唯一 Hurt；所有敌人都有护甲时仍恰中 1 个且净掉 1（floor max(1,1−Armour)=1）
    // ==================================================================
    static void Am67ArmouredEnemiesStillNetOne(List<CardDef> pool)
    {
        var card = Get(pool, "AM67");
        ResetCounters();
        var ctx = Ctx(pool, seed: 7);
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Energy = 10;
        os.Warlord.AddKeyword(KeywordTable.Armour, 3);
        var a1 = PlaceReady(ctx, 1, 3, PreyCard("B473W4_AM67_ARMH", 20)); a1.AddKeyword(KeywordTable.Armour, 3);
        var a2 = PlaceReady(ctx, 1, 2, PreyCard("B473W4_AM67_ARML", 20)); a2.AddKeyword(KeywordTable.Armour, 1);
        UnitState carrier;
        int code = PlayAm67(ctx, card, ps, out carrier);
        int w1 = WarlordHp(ctx, 1);
        int armorHero = os.Warlord.Armor, armor1 = a1.Armor, armor2 = a2.Armor;
        RuleCore.EndTurn(ctx);
        int dHero = WarlordHp(ctx, 1) - w1, d1 = 20 - a1.Health, d2 = 20 - a2.Health;
        int hits = (dHero == 1 ? 1 : 0) + (d1 == 1 ? 1 : 0) + (d2 == 1 ? 1 : 0);
        bool each = (dHero == 0 || dHero == 1) && (d1 == 0 || d1 == 1) && (d2 == 0 || d2 == 1);
        Ok(card != null && code == RuleCodes.OK && armorHero >= 1 && armor1 >= 1 && armor2 >= 1 && carrier != null && carrier.IsAlive
           && W4Exec == 1 && W3Exec == 0 && DhExec == 0 && PilotExec == 0 && each && hits == 1 && dHero + d1 + d2 == 1,
           "AM67.armour.raw1StillNetsExactly1ToSingleTarget.armouredHeroAndMinions.allCandidatesArmoured",
           "armours(hero,a1,a2)=" + armorHero + "/" + armor1 + "/" + armor2 + " rawDmg=1 => netLoss(hero,a1,a2)=[" + dHero + "," + d1 + "," + d2 + "] hits=" + hits + " w4=" + W4Exec + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec + " code=" + code);
    }

    // ==================================================================
    //  ③ AM67 · `each turn`：自己回合结束与对手回合结束都触发；对手场上的 AM67 在 P0 回合末也触发
    // ==================================================================
    static void Am67EachTurnBothOwners(List<CardDef> pool)
    {
        var card = Get(pool, "AM67");

        // ---- A：P0 拥有 AM67；P1 场上只有督军（唯一合法目标 ⇒ 每次必打敌方督军 1）----
        ResetCounters();
        var ctx = CtxWithBlankDecks(pool, seed: 41);   // 垫白板牌：P1 的 BeginTurn 不再吃空牌库疲劳伤害（AM67 两次各 1 点仍逐次核对）
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.Energy = 10;
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        UnitState carrier;
        int code = PlayAm67(ctx, card, ps, out carrier);
        int energyAfterPlay = ps.Energy;            // EndTurn 会把能量清零 ⇒ 出牌后立刻取读数（改前在两次回合循环后才读，恒 0）
        int w4AfterPlay = W4Exec;
        RuleCore.EndTurn(ctx);                      // P0 自己的回合结束
        int w4OwnTurnEnd = W4Exec, w1a = WarlordHp(ctx, 1);
        RuleCore.BeginTurn(ctx);                    // 轮到 P1
        int w4AfterBegin = W4Exec;
        int activeAtP1Start = ctx.Active;           // 立刻取读数（改前在 P1 EndTurn 换边后才打印，显示的是 P0 的 0）
        bool activeIsP1 = activeAtP1Start == 1;
        RuleCore.EndTurn(ctx);                      // P1 的回合结束（不是 AM67 主人的回合）
        int w4OppTurnEnd = W4Exec, w1b = WarlordHp(ctx, 1);
        Ok(card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == "AM67" && energyAfterPlay == 9 && w4AfterPlay == 0
           && w4OwnTurnEnd == 1 && w1a == w1 - 1 && w4AfterBegin == 1 && activeIsP1 && w4OppTurnEnd == 2 && w1b == w1 - 2
           && WarlordHp(ctx, 0) == w0 && W3Exec == 0 && DhExec == 0 && PilotExec == 0,
           "AM67.eachTurn.ownerP0.firesAtOwnTurnEndAndOpponentTurnEnd.onceEach.exactly1PerTrigger",
           "code=" + code + " energyAfterPlay=" + energyAfterPlay + " (finalEnergy=" + ps.Energy + ") w4(play,ownEnd,afterBegin,oppEnd)=" + w4AfterPlay + "/" + w4OwnTurnEnd + "/" + w4AfterBegin + "/" + w4OppTurnEnd
           + " oppW=" + w1a + "/" + w1b + "/" + w1 + " activeAtP1Start=" + activeAtP1Start + " ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " carrier=" + (carrier == null ? -99 : carrier.Health) + "/" + (carrier == null ? -99 : carrier.MaxHealth));

        // ---- B：P1 拥有 AM67（直接摆上场）；P0 回合结束时它照样触发，打 P0 侧（P0 场上只有督军 ⇒ 必中 P0 督军）----
        ResetCounters();
        var c2 = CtxWithBlankDecks(pool, seed: 42);
        EnterFirstTurn(c2);
        var p2 = c2.Players[0]; var o2 = c2.Players[1];
        int w0b = WarlordHp(c2, 0), w1b2 = WarlordHp(c2, 1);
        var enemyOwned = PlaceReady(c2, 1, 1, card);
        bool placed = enemyOwned != null && enemyOwned.Card != null && enemyOwned.Card.Id == "AM67";
        RuleCore.EndTurn(c2);                       // P0（非主人）的回合结束
        Ok(placed && W4Exec == 1 && WarlordHp(c2, 0) == w0b - 1 && WarlordHp(c2, 1) == w1b2 && enemyOwned.IsAlive && enemyOwned.Health == enemyOwned.MaxHealth && W3Exec == 0 && DhExec == 0 && PilotExec == 0,
           "AM67.eachTurn.enemyOwned.firesAtP0TurnEnd.damagesP0Side.notItsOwner",
           "placed=" + placed + " w4=" + W4Exec + " p0W=" + WarlordHp(c2, 0) + "/" + w0b + " p1W=" + WarlordHp(c2, 1) + "/" + w1b2 + " am67Hp=" + (enemyOwned == null ? -99 : enemyOwned.Health) + "/" + (enemyOwned == null ? -99 : enemyOwned.MaxHealth));
    }

    // ==================================================================
    //  ④ AM67 · cond220 excludeCondition=1：将死候选（已进将死队列、血仍>0 ⇒ 仍过 IsAlive 预筛）被排除；绝不打它们
    // ==================================================================
    static void Am67Cond220ExcludesDoomed(List<CardDef> pool)
    {
        var card = Get(pool, "AM67");
        bool allOk = true; string bad = ""; string sample = "";
        foreach (int seed in Seeds)
        {
            ResetCounters();
            var ctx = Ctx(pool, seed);
            EnterFirstTurn(ctx);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            ps.Energy = 10;
            int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
            const int HP = 20;
            var d1 = PlaceReady(ctx, 1, 3, PreyCard("B473W4_AM67_DOOMED1", HP));
            var d2 = PlaceReady(ctx, 1, 2, PreyCard("B473W4_AM67_DOOMED2", HP));
            // 让两枚随从在**仍 IsAlive（血 20）**时进入将死队列：ConditionEval case220 命中（waitingToDie），exclude=1 ⇒ 必须被筛掉。
            ctx.AddPendingDeath(1, 3, -1);
            ctx.AddPendingDeath(1, 2, -1);
            bool prePending = ctx.IsPendingDeath(d1) && ctx.IsPendingDeath(d2) && d1.IsAlive && d2.IsAlive && d1.Health == HP && d2.Health == HP;
            UnitState carrier;
            int code = PlayAm67(ctx, card, ps, out carrier);
            RuleCore.EndTurn(ctx);
            int dHero = Loss(os.Warlord, w1), l1 = Loss(d1, HP), l2 = Loss(d2, HP);
            bool ok = card != null && code == RuleCodes.OK && prePending && carrier != null && carrier.IsAlive
                      && W4Exec == 1 && W3Exec == 0 && DhExec == 0 && PilotExec == 0
                      && dHero == 1 && l1 == 0 && l2 == 0 && d1.Health == HP && d2.Health == HP && WarlordHp(ctx, 0) == w0;
            if (!ok) { allOk = false; bad += " seed=" + seed + ":prePending=" + prePending + " code=" + code + " w4=" + W4Exec + " w3=" + W3Exec + " dh=" + DhExec + " heroLoss=" + dHero + " doomedLoss=" + l1 + "/" + l2 + " doomedHp=" + (d1 == null ? -99 : d1.Health) + "/" + (d2 == null ? -99 : d2.Health) + ";"; }
            if (seed == 0) sample = "seed0 pendingDoomedAlive=" + prePending + " heroLoss=" + dHero + " doomedLoss=[" + l1 + "," + l2 + "] (2 doomed enemies excluded; only hero eligible)";
        }
        Ok(allOk, "AM67.cond220.excludeCondition1.doomedEnemiesStillAliveExcluded.across16Seeds.onlyHeroEverHit", sample + bad);
    }

    // ==================================================================
    //  ⑤ AM67 · 原版 abilityContext=Play(0) 上下文闸：残骸形态（IsRemnant ∧ IsAlive ∧ 在场）不触发本 ability，旧正文也不跑
    // ==================================================================
    static void Am67ContextRemnantDoesNotFire(List<CardDef> pool)
    {
        var card = Get(pool, "AM67");
        ResetCounters();
        var ctx = Ctx(pool, seed: 51);
        EnterFirstTurn(ctx);
        var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var rem = PlaceReady(ctx, 0, 2, card);
        bool placed = rem != null && rem.Card != null && rem.Card.Id == "AM67";
        if (rem != null) rem.IsRemnant = true;
        bool pre = placed && rem.IsAlive && rem.IsRemnant && !ctx.IsPendingDeath(rem);
        bool canFire = rem != null && RuleCore.StructuredDamageHealWave4CanFireAtTurnForTest(ctx, rem, false);
        RuleCore.EndTurn(ctx);
        Ok(pre && !canFire && W4Exec == 0 && W3Exec == 0 && DhExec == 0 && PilotExec == 0 && WarlordHp(ctx, 1) == w1 && WarlordHp(ctx, 0) == w0,
           "AM67.context.playExcludesRemnant.noStructuredJob.oldTextNotRun.noDamage",
           "pre=" + pre + " canFire=" + canFire + " w4=" + W4Exec + " w3=" + W3Exec + " dh=" + DhExec + " oppW=" + WarlordHp(ctx, 1) + "/" + w1 + " ownW=" + WarlordHp(ctx, 0) + "/" + w0);
        // 对照（灭自证：同一局把 IsRemnant 翻回 false，同样的 EndTurn 会触发结构化作一次）
        ResetCounters();
        var c2 = Ctx(pool, seed: 52);
        EnterFirstTurn(c2);
        var rem2 = PlaceReady(c2, 0, 2, card);
        int w1b = WarlordHp(c2, 1);
        bool canFire2 = rem2 != null && RuleCore.StructuredDamageHealWave4CanFireAtTurnForTest(c2, rem2, false);
        RuleCore.EndTurn(c2);
        Ok(rem2 != null && !rem2.IsRemnant && canFire2 && W4Exec == 1 && WarlordHp(c2, 1) == w1b - 1,
           "AM67.context.control.sameSetupNonRemnantFiresOnce",
           "canFire=" + canFire2 + " w4=" + W4Exec + " oppW=" + WarlordHp(c2, 1) + "/" + w1b);
    }

    // ==================================================================
    //  ⑥ 旧路对照：非 AM67 的 at-turn 卡（TAU6 Gun Drone · turn_start · your turn）照旧走旧文本通道，不被 Wave4 抢
    // ==================================================================
    static void Tau6OldAtTurnUnaffected(List<CardDef> pool)
    {
        var drone = Get(pool, "TAU6");
        ResetCounters();
        var ctx = CtxWithBlankDecks(pool, seed: 77);   // 垫白板牌：P1/P0 的 BeginTurn 不再吃空牌库疲劳（主树首跑：旧路2点+疲劳5=7、己方督军空抽掉5）
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var carrier = PlaceReady(ctx, 0, 3, drone);
        const int HP = 6;
        var a = PlaceReady(ctx, 1, 1, PreyCard("B473W4_TAU6_A", HP), exhausted: true);
        var b = PlaceReady(ctx, 1, 5, PreyCard("B473W4_TAU6_B", HP), exhausted: true);
        RuleCore.EndTurn(ctx);          // P0 结束
        RuleCore.BeginTurn(ctx);        // P1 开始（不是 TAU6 主人 ⇒ `your turn` 不发）
        int lossAfterP1Start = Loss(a, HP) + Loss(b, HP);
        RuleCore.EndTurn(ctx);          // P1 结束
        RuleCore.BeginTurn(ctx);        // P0 第 2 回合开始 ⇒ TAU6 旧路触发
        int lostA = Loss(a, HP), lostB = Loss(b, HP), lostHero = w1 - WarlordHp(ctx, 1);
        // 旧路（文本 op + criteria）的合法池可能含敌督军；只钉「旧路照旧跑了 2 点、落在恰好一个敌人身上、Wave4 零参与」。
        bool oneEnemyTook2 = (lostHero == 2 ? 1 : 0) + (lostA == 2 ? 1 : 0) + (lostB == 2 ? 1 : 0) == 1 && lostHero + lostA + lostB == 2 && (lostHero == 0 || lostA == 0) && (lostHero == 0 || lostB == 0) && (lostA == 0 || lostB == 0);
        bool ownedByW4 = drone != null && (RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(drone, "turn_start") || RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(drone, "turn_end"));
        Ok(drone != null && !ownedByW4 && carrier != null && a != null && b != null && lossAfterP1Start == 0 && W4Exec == 0 && W3Exec == 0 && DhExec == 0 && PilotExec == 0
           && oneEnemyTook2 && WarlordHp(ctx, 0) == w0,
           "TAU6.startOfOwnTurn.oldTextPathStillRuns.damage2ToExactlyOneEnemy.wave4NotInvolved",
           "ownedByW4=" + ownedByW4 + " lossAfterP1Start=" + lossAfterP1Start + " loss(hero,A,B)=" + lostHero + "/" + lostA + "/" + lostB + " w4=" + W4Exec + " w3=" + W3Exec + " dh=" + DhExec + " pilot=" + PilotExec + " ownW=" + WarlordHp(ctx, 0) + "/" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/" + w1);
    }

    // 夹具：TAU6 场景需要把合成敌人置为已行动，避免任何意外（本文件只作形状一致；不参与 at-turn 触发判定）。
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card, bool exhausted)
    {
        var u = PlaceReady(ctx, p, slot, card);
        if (u != null) u.Exhausted = exhausted;
        return u;
    }

    // ==================================================================
    //  负向：其它 at-turn 卡 / 架构阻断邻卡 / ca12 四行均不得被 Wave4 认领
    // ==================================================================
    static void GateNegatives(List<CardDef> pool)
    {
        int otherOwned = 0;
        foreach (var id in OtherAtTurnUnits)
        {
            var c = Get(pool, id);
            bool owned = c != null && (RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_end") || RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_start"));
            if (owned) otherOwned++;
            Ok(c != null && !owned, "negative.gate.otherAtTurnUnit.staysLegacy." + id, "present=" + (c != null) + " ownedByWave4=" + owned);
        }
        // 全池扫描：除 AM67 外，任何卡的 at-turn owner 都必须是 false（含所有非棋盘 at-turn 文本卡）
        int sweepOwned = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i];
            if (c == null || c.Id == "AM67") continue;
            if (RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_end") || RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_start")) sweepOwned++;
        }
        Ok(otherOwned == 0 && sweepOwned == 0, "negative.gate.wholePool.exceptAM67.zeroOwnedByWave4", "hardcodedOwned=" + otherOwned + " poolSweepOwned=" + sweepOwned + " pool=" + pool.Count);
        // 同名正文不同 id 的合成卡：不因措辞像 AM67 就被认领（只认表内卡）
        var fake = new CardDef("B473W4_FAKE_AM67", "Not Aquilon", "unit", "At the end of each turn, deal 1 damage to a random enemy", null, "Test", 1, 0, 3, 1);
        Ok(!RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(fake, "turn_end"), "negative.gate.syntheticSameTextDifferentId.notOwned", "owned=" + RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(fake, "turn_end"));
        // 架构阻断邻卡 / ca12 四行：本波明确未接管，照旧路（old generic 也不认领它们）
        foreach (var id in new[] { "AM18", "TAU6", "GOF90", "BL28", "BL3", "BL63", "BL69", "AM44", "GSC34", "GSC75", "UM77" })
        {
            var c = Get(pool, id);
            bool w4 = c != null && (RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_end") || RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(c, "turn_start"));
            bool oldDh = false;
            if (c != null)
            {
                foreach (var k in AllKeywords) oldDh |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
                foreach (var n in AllTriggers) oldDh |= RuleCore.StructuredDamageHealOwnsTriggerForTest(c, n);
                oldDh |= RuleCore.StructuredDamageHealOwnsTacticForTest(c);
            }
            Ok(c != null && !w4 && !oldDh, "negative.gate.archBlockedOrCa12.stillLegacy." + id, "present=" + (c != null) + " wave4=" + w4 + " oldStructuredDamageHeal=" + oldDh);
        }
        // AM67 自身：键/触发号/战术旧入口全不认；atTurn owner 只认 turn_end；运行态闸对 remnant/notInPlayBranch 为 false
        var am67 = Get(pool, "AM67");
        bool am67Old = false;
        if (am67 != null)
        {
            foreach (var k in AllKeywords) am67Old |= RuleCore.StructuredDamageHealOwnsKeywordForTest(am67, k) || RuleCore.StructuredPilotOwnsKeywordForTest(am67, k);
            foreach (var n in AllTriggers) am67Old |= RuleCore.StructuredDamageHealOwnsTriggerForTest(am67, n) || RuleCore.StructuredPilotOwnsTriggerForTest(am67, n);
            am67Old |= RuleCore.StructuredDamageHealOwnsTacticForTest(am67);
        }
        bool canNotInPlay = false, canRemnant = false;
        var cross = Ctx(pool, seed: 5);
        var fakeUnit = PlaceReady(cross, 0, 2, am67);
        if (fakeUnit != null)
        {
            canNotInPlay = RuleCore.StructuredDamageHealWave4CanFireAtTurnForTest(cross, fakeUnit, true);
            fakeUnit.IsRemnant = true;
            canRemnant = RuleCore.StructuredDamageHealWave4CanFireAtTurnForTest(cross, fakeUnit, false);
        }
        Ok(am67 != null && !am67Old && RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(am67, "turn_end") && !RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(am67, "turn_start") && fakeUnit != null && !canNotInPlay && !canRemnant,
           "negative.gate.AM67.onlyAtTurnEndShapeOwner.notOldKeywordTriggerTactic.contextGates",
           "oldChannelsOwned=" + am67Old + " atTurnEnd=" + (am67 != null && RuleCore.StructuredDamageHealWave4OwnsAtTurnForTest(am67, "turn_end")) + " canNotInPlay=" + canNotInPlay + " canRemnant=" + canRemnant);
    }
}
