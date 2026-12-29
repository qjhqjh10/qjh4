// B469_DamageHeal_Wave2_Assert.cs — 会话 469 · B02「伤害与治疗族」波 2a Editor 断言
//
// 覆盖：Core/StructuredAbility_DamageHeal.cs 的 `_structuredDamageHealWave2Rows` **17 行 / 17 卡**：
//   固定等值伤害/治疗（min==max、vo0、ca10 type0）但目标表需要：
//     · 原版 `GetTargets.c` 的 conditionsFilter 筛选（220 exclude=1「排除将死/已死」· 40「已受伤」）；
//     · 候选数 > maxTargets 时按 `GetTargets.c:1249-1273` 的 default 随机支取 N 个（`GetRandomInt(0,Count)` + RemoveAt）；
//     · ca20 多目标治疗（SAU42：已受伤的己方单位，含己方督军/随从）；
//     · ta=30 带额外 criteria（UM1/UM11/UM30）：原版 `GetTargets.c:192-207` 直接取调用方点定目标，其余 criteria 不筛不裁。
//   全部走真实生产入口：PlayTactic（手牌真 PlayCard）→ PlayTacticBodyDeferred；PlayCard 单位 → Rally / Artifice / Codex / Uprising；
//   DA17 Teleport 用真实触发函数 `RuleCore.FireTriggerAtForTest(..., "teleport", …)`（非自然事件，只证明结构化触发体与目标）。
// 随机断言：固定 seed 下不假设具体命中谁，只断言**总量与分布形状**（恰好 min(maxTargets, 候选数) 个目标各吃 ±amount、其余 0、总额 = amount×命中数）；
//   若旧路也跑一次 → 总量/命中数翻倍 ⇒ 红；若未裁剪 → 命中数 > maxTargets ⇒ 红；若条件没生效 → 不该被打的（满血友方 / 无甲目标）掉血或总数超 ⇒ 红。
// 本代理只跑 Roslyn typecheck（运行时 0 / 编辑器 0），未运行 Unity/Player；以主对话 batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B469_DamageHeal_Wave2_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B469_DamageHeal_Wave2_Assert
{
    const string Tag = "[B469DH2]";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }

    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    // id, lane, keyword, trigger, ca, amount
    static readonly string[][] Matrix =
    {
        new[] { "SAU25", "kw", "artifice", "560", "10", "1"  },
        new[] { "GSC38", "kw", "uprising", "680", "10", "5"  },
        new[] { "GSC6",  "kw", "uprising", "680", "10", "1"  },
        new[] { "SAU26", "kw", "artifice", "560", "10", "3"  },
        new[] { "SAU6",  "kw", "artifice", "560", "10", "1"  },
        new[] { "UM55",  "kw", "codex",    "145", "10", "2"  },
        new[] { "DA17",  "kw", "teleport", "690", "10", "2"  },
        new[] { "UM56",  "kw", "codex",    "145", "10", "1"  },
        new[] { "UM59",  "kw", "codex",    "145", "10", "3"  },
        new[] { "DA60",  "tactic", "",     "0",   "10", "2"  },
        new[] { "7a01882fe4610244292d16b15f4b873e", "tactic", "", "0", "10", "1" },
        new[] { "DA54",  "tactic", "",     "0",   "10", "3"  },
        new[] { "AM61",  "tactic", "",     "0",   "10", "1"  },
        new[] { "SAU42", "tactic", "",     "0",   "20", "3"  },
        new[] { "UM1",   "kw", "rally",    "0",   "10", "1"  },
        new[] { "UM11",  "kw", "rally",    "0",   "10", "2"  },
        new[] { "UM30",  "kw", "rally",    "0",   "10", "8"  },
    };
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "artifice", "backlash", "regiment", "mob", "teleport", "uprising" };
    static readonly int[] AllTriggers = { 0, 80, 120, 145, 301, 560, 580, 680, 690 };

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

    static BattleContext Ctx(List<CardDef> pool, int seed = 0)
    {
        var d0 = new List<CardDef> { new CardDef("B469W2_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B469W2_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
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
        RuleCore.ResetStructuredDamageHealForTest();
    }

    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }

    static UnitState OnBoardAt(PlayerState ps, int slot)
    {
        return ps != null && BoardSpec.IsValid(slot) ? ps.Board[slot] : null;
    }

    static int WarlordHp(BattleContext ctx, int p)
    {
        return ctx != null && ctx.Players[p] != null && ctx.Players[p].Warlord != null ? ctx.Players[p].Warlord.Health : -999;
    }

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

    static CardDef PreyCard(string id, int hp) { return new CardDef(id, id, "unit", "", "common", "Test", 1, 0, hp, 0); }

    static List<UnitState> EnemyMinions(BattleContext ctx, string tag, int count, int hp)
    {
        int[] order = { 3, 2, 1, 0, 5, 6, 7, 8 };
        var list = new List<UnitState>(count);
        for (int i = 0; i < count && i < order.Length; i++)
        {
            var u = PlaceReady(ctx, 1, order[i], PreyCard("B469W2_E_" + tag + "_" + i, hp));
            if (u != null) list.Add(u);
        }
        return list;
    }

    static int MinionLoss(List<UnitState> minions, int hp0)
    {
        int s = 0;
        if (minions != null) foreach (var u in minions) if (u != null) s += hp0 - u.Health;
        return s;
    }

    static int PlayTacticReal(BattleContext ctx, int p, int handIdx, UnitState chosen)
    {
        int code = RuleCore.PlayCard(ctx, p, handIdx, -1, chosen);
        RuleCore.PumpActionQueues(ctx);
        return code;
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
            Try(delegate { SectionTacticRandom(pool); }, "TACTIC_RANDOM");
            Try(delegate { TacticHealSAU42(pool); }, "SAU42");
            Try(delegate { SectionArtificeRandom(pool); }, "ARTIFICE_RANDOM");
            Try(delegate { SectionCodexRandom(pool); }, "CODEX_RANDOM");
            Try(delegate { SectionUprising(pool); }, "UPRISING");
            Try(delegate { TeleportDA17(pool); }, "DA17");
            Try(delegate { SectionRallyTa30(pool); }, "RALLY_TA30");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            int missing = 0;
            foreach (var r in Matrix)
            {
                if (Covered.Contains(r[0])) continue;
                missing++;
                Debug.LogError(Tag + " GAP " + r[0] + " | 真实入口正例未走到");
            }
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
        Ok(RuleCore.StructuredDamageHealWave2CountForTest == Matrix.Length, "data.wave2.count", "runtime=" + RuleCore.StructuredDamageHealWave2CountForTest + " matrix=" + Matrix.Length);
        Ok(RuleCore.StructuredDamageHealAllCountForTest == 38 && RuleCore.StructuredDamageHealWhitelistCountForTest == 21, "data.all.count.38", "all=" + RuleCore.StructuredDamageHealAllCountForTest + " wave1=" + RuleCore.StructuredDamageHealWhitelistCountForTest);
        var ids = RuleCore.StructuredDamageHealWave2IdsForTest();
        bool same = ids != null && ids.Length == Matrix.Length;
        if (same) foreach (var r in Matrix) same &= ids.Contains(r[0]);
        Ok(same, "data.wave2.idsMatchMatrix", "n=" + (ids == null ? -1 : ids.Length));

        foreach (var r in Matrix)
        {
            string id = r[0], lane = r[1], kw = r[2]; int trig = int.Parse(r[3]), ca = int.Parse(r[4]), amt = int.Parse(r[5]);
            var card = Get(pool, id);
            var t = CardAbilitiesTruth.Find(id);
            bool truthOk = false; string got = "missing";
            if (t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0];
                truthOk = a.trigger == trig && lg.chosenAbility == ca && lg.playersAffected == 0 && lg.furtherMultiplier == 0;
                if (ca == 10) truthOk &= lg.damage != null && lg.damage.minDamage == amt && lg.damage.maxDamage == amt && lg.damage.valueOptions == 0 && lg.damage.damageType == 0 && lg.targetCriteria.maxTargets > 0;
                else truthOk &= lg.heal != null && lg.heal.minValue == amt && lg.heal.maxValue == amt && lg.heal.valueOptions == 0 && lg.targetCriteria.conditionsFilter == 40;
                got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " amt=" + (ca == 10 ? (lg.damage != null ? lg.damage.minDamage : -1) : (lg.heal != null ? lg.heal.minValue : -1))
                    + " maxTargets=" + lg.targetCriteria.maxTargets + " cond=" + lg.targetCriteria.conditionsFilter + " ex=" + lg.targetCriteria.excludeCondition;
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

        // 形状闸负例：仍未接管的近邻形状（不得因本波放宽而误纳；BL15/GOF9 已在后续波2b 入表，其正例见 B469_DamageHeal_Wave2B_Assert）
        //   UM79：conditionsFilter=244（有护甲）未入表；AM53：type5 vo90 但带 sibling/多段；SW30：traitsFilter=1260；SOR14：vo204；
        //   SAU73：ta240 最低血；BL31：vo202；GOF60：keywordFilter；DA24/UM72：targetSelectMethod≠0。
        foreach (var id in new[] { "UM79", "AM53", "SW30", "SOR14", "SAU73", "BL31", "GOF60", "DA24", "UM72" })
        {
            var c = Get(pool, id);
            bool owned = false;
            if (c != null)
            {
                foreach (var k in AllKeywords) owned |= RuleCore.StructuredDamageHealOwnsKeywordForTest(c, k);
                foreach (var n in new[] { 0, 40, 120, 145, 300, 560, 580, 680, 690 }) owned |= RuleCore.StructuredDamageHealOwnsTriggerForTest(c, n);
                owned |= RuleCore.StructuredDamageHealOwnsTacticForTest(c);
            }
            Ok(c != null && !owned, "gate.rejects." + id, "present=" + (c != null) + " owned=" + owned);
        }
        // 波 1 不受本波影响：抽两例仍归结构化（UM71 codex / BL68 rally），且旧 pilot 15 例仍不归 B02。
        var bl68 = Get(pool, "BL68"); var um71 = Get(pool, "UM71"); var am10 = Get(pool, "AM10");
        Ok(bl68 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(bl68, "rally") && um71 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(um71, "codex")
           && am10 != null && !RuleCore.StructuredDamageHealOwnsKeywordForTest(am10, "rally") && RuleCore.StructuredPilotOwnsKeywordForTest(am10, "rally"),
           "data.wave1.untouched.oldPilot.untouched");
    }

    // ==================================================================
    //  ① 战术随机取 N（全体敌人）：Living Lightning / DA54 / AM61
    // ==================================================================
    static void SectionTacticRandom(List<CardDef> pool)
    {
        Try(delegate { TacticRandomAllEnemies(pool, "7a01882fe4610244292d16b15f4b873e", 0, 1, 3); }, "LivingLightning");
        Try(delegate { TacticRandomAllEnemies(pool, "DA54", 4, 3, 3); }, "DA54");
        Try(delegate { TacticRandomAllEnemies(pool, "AM61", 0, 1, 3); }, "AM61");
        Try(delegate { TacticMinionOnlyDA60(pool); }, "DA60");
    }

    static void TacticRandomAllEnemies(List<CardDef> pool, string id, int cost, int amount, int maxT)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: 1234); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2_ALLY_" + id, 10));
        const int HP = 30;
        var minions = EnemyMinions(ctx, id, 4, HP);     // + 敌方督军 = 5 个合格候选（> maxT=3）
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == id,
           id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " want=" + (10 - cost) + " discard=" + ps.Discard.Count);
        Ok(DhExec == 1 && PilotExec == 0, id + ".tactic.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        int heroLoss = w1 - WarlordHp(ctx, 1);
        int minionLoss = MinionLoss(minions, HP);
        int total = heroLoss + minionLoss;
        int wantHits = Math.Min(maxT, 1 + minions.Count);
        int hits = (heroLoss == amount ? 1 : 0);
        bool shapeOk = heroLoss == 0 || heroLoss == amount;
        foreach (var m in minions) { int d = HP - m.Health; if (d != 0 && d != amount) shapeOk = false; if (d == amount) hits++; }
        Ok(total == amount * wantHits, id + ".random.totalDamage", "total=" + total + " want=" + (amount * wantHits) + " (heroLoss=" + heroLoss + " minionLoss=" + minionLoss + ")");
        Ok(shapeOk && hits == wantHits, id + ".random.exactHitsEachAmount", "hits=" + hits + " want=" + wantHits + " amount=" + amount + " shapeOk=" + shapeOk + " heroLoss=" + heroLoss + " minionLoss=" + minionLoss);
        Ok(ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0, id + ".random.ownSide.untouched", "ownAlly=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0);
    }

    static void TacticMinionOnlyDA60(List<CardDef> pool)
    {
        var id = "DA60"; var card = Get(pool, id); int amount = 2, maxT = 1, cost = 0;
        ResetCounters();
        var ctx = Ctx(pool, seed: 77); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2_ALLY_DA60", 10));
        const int HP = 20;
        var minions = EnemyMinions(ctx, id, 3, HP);     // 3 个敌方随从合格；督军因 includeHero=0 不合格
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 10 - cost && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == id,
           id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " discard=" + ps.Discard.Count);
        Ok(DhExec == 1 && PilotExec == 0, id + ".tactic.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        int heroLoss = w1 - WarlordHp(ctx, 1);
        int total = MinionLoss(minions, HP);
        int hits = 0; bool shapeOk = true;
        foreach (var m in minions) { int d = HP - m.Health; if (d != 0 && d != amount) shapeOk = false; if (d == amount) hits++; }
        Ok(heroLoss == 0 && total == amount * maxT && shapeOk && hits == maxT, id + ".random.minionOnly.oneHit.heroExcluded",
           "heroLoss=" + heroLoss + " minionLoss=" + total + " hits=" + hits + " want=" + amount + "/1 shapeOk=" + shapeOk);
        Ok(ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0, id + ".random.ownSide.untouched", "ownAlly=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0);
    }

    // ==================================================================
    //  ② SAU42 Relentless Advance：Heal 3 to your damaged units（多目标 · condition40）
    // ==================================================================
    static void TacticHealSAU42(List<CardDef> pool)
    {
        var id = "SAU42"; var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: 0); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownW = ps.Warlord;
        // r1 实测：本轮开局 Health=34 但 MaxHealth=35（Health 初始不等于 MaxHealth；HealUnit 的封顶读的是 MaxHealth）。
        // ⇒ 夹具改为按真实 MaxHealth 扣 2，治3 后应封顶回 MaxHealth（不写死等于初始 Health）。
        int wMax = ownW.MaxHealth;
        int wBefore = wMax - 2;
        ownW.Health = wBefore;                           // 己方督军已受伤（缺2，相对真实上限）
        var dmgA = PlaceReady(ctx, 0, 3, PreyCard("B469W2_DA", 10)); dmgA.Health = 7;    // 缺3
        var fullB = PlaceReady(ctx, 0, 2, PreyCard("B469W2_FB", 10));                    // 满血：condition40 不合格
        var dmgC = PlaceReady(ctx, 0, 1, PreyCard("B469W2_DC", 10)); dmgC.Health = 5;    // 缺5，治3→8
        var enemy = PlaceReady(ctx, 1, 3, PreyCard("B469W2_EN", 10)); enemy.Health = 4;  // 敌方受伤也不得被治
        ps.Hand.Add(ctx.NewInstance(card));
        int code = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && ps.Energy == 8 && ps.Discard.Count == 1 && ps.Discard[0].Card != null && ps.Discard[0].Card.Id == id,
           id + ".tactic.real.PlayCard.OK", "code=" + code + " energy=" + ps.Energy + " discard=" + ps.Discard.Count);
        Ok(DhExec == 1 && PilotExec == 0, id + ".tactic.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(ownW.Health == wMax && wBefore < wMax, id + ".heal.damagedOwnWarlord.healed3.capped",
           "ownW=" + ownW.Health + "/max" + wMax + " (was " + wBefore + " = max-2; +3 capped; initialHealth=" + w0 + ")");
        Ok(dmgA.Health == 10 && dmgC.Health == 8 && fullB.Health == 10, id + ".heal.damagedMinions.healed3.capped.fullUntouched",
           "dmgA=" + dmgA.Health + "(7+3 cap10) dmgC=" + dmgC.Health + "(5+3) fullB=" + fullB.Health);
        Ok(enemy.Health == 4 && WarlordHp(ctx, 1) == w1, id + ".heal.enemyDamaged.untouched", "enemyMinion=" + enemy.Health + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }

    // ==================================================================
    //  ③ Artifice(560) 随机取 N：SAU25(max4,1) / SAU26(max1,3) / SAU6(max1,1)
    // ==================================================================
    static void SectionArtificeRandom(List<CardDef> pool)
    {
        Try(delegate { ArtificeRandom(pool, "SAU25", 6, 1, 4); }, "SAU25");
        Try(delegate { ArtificeRandom(pool, "SAU26", 6, 3, 1); }, "SAU26");
        Try(delegate { ArtificeRandom(pool, "SAU6", 2, 1, 1); }, "SAU6");
    }

    static void ArtificeRandom(List<CardDef> pool, string id, int cost, int amount, int maxT)
    {
        var card = Get(pool, id);
        var tactic = Get(pool, "UM32");
        ResetCounters();
        var ctx = Ctx(pool, seed: 4242); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2_ALLY_" + id, 10));
        const int HP = 20;
        var minions = EnemyMinions(ctx, id, 4, HP);     // 5 个合格候选（含敌方督军）> maxT
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        int energyAfterCarrier = ps.Energy;              // 必须在打 UM32 之前采样（r1 误在战术之后读，已含 -1+2）
        int dhBeforeTactic = DhExec;
        ps.Hand.Add(ctx.NewInstance(tactic));            // handIdx 0 after carrier consumed
        int code2 = PlayTacticReal(ctx, 0, 0, null);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id && energyAfterCarrier == 10 - cost && dhBeforeTactic == 0,
           id + ".artifice.carrierPlayed.noTriggerYet", "code=" + code + " landed=" + landed + " energyAfterCarrier=" + energyAfterCarrier + " want=" + (10 - cost) + " energyAfterUM32=" + ps.Energy + " dh=" + dhBeforeTactic);
        Ok(code2 == RuleCodes.OK && DhExec == 1 && PilotExec == 0, id + ".artifice.structured.once", "code2=" + code2 + " dh=" + DhExec + " pilot=" + PilotExec);
        int heroLoss = w1 - WarlordHp(ctx, 1);
        int minionLoss = MinionLoss(minions, HP);
        int total = heroLoss + minionLoss;
        int wantHits = Math.Min(maxT, 1 + minions.Count);
        int hits = (heroLoss == amount ? 1 : 0);
        bool shapeOk = heroLoss == 0 || heroLoss == amount;
        foreach (var m in minions) { int d = HP - m.Health; if (d != 0 && d != amount) shapeOk = false; if (d == amount) hits++; }
        Ok(total == amount * wantHits, id + ".random.totalDamage", "total=" + total + " want=" + (amount * wantHits) + " (heroLoss=" + heroLoss + " minionLoss=" + minionLoss + ")");
        Ok(shapeOk && hits == wantHits, id + ".random.exactHitsEachAmount", "hits=" + hits + " want=" + wantHits + " amount=" + amount + " shapeOk=" + shapeOk + " heroLoss=" + heroLoss + " minionLoss=" + minionLoss);
        Ok(ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && carrier.IsAlive && carrier.OwnerSeat == 0, id + ".random.ownSide.untouched",
           "ownAlly=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " carrierAlive=" + carrier.IsAlive);
    }

    // ==================================================================
    //  ④ Codex(145) 随机取 N：UM55(敌全体 max1 2伤) / UM56(仅随从 max1 1伤) / UM59(仅随从 max1 3伤)
    // ==================================================================
    static void SectionCodexRandom(List<CardDef> pool)
    {
        Try(delegate { CodexRandom(pool, "UM55", 3, 2, false); }, "UM55");
        Try(delegate { CodexRandom(pool, "UM56", 3, 1, true); }, "UM56");
        Try(delegate { CodexRandom(pool, "UM59", 7, 3, true); }, "UM59");
    }

    static void CodexRandom(List<CardDef> pool, string id, int cost, int amount, bool minionsOnly)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: 909); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2_ALLY_" + id, 10));
        const int HP = 30;
        var minions = EnemyMinions(ctx, id, 3, HP);     // 敌方督军 + 3 随从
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
        Covered.Add(id);
        Ok(code == RuleCodes.OK && holder != null && holder.Card != null && holder.Card.Id == id && dhAfterHolder == 0,
           id + ".codex.holderPlayed.noTriggerYet", "code=" + code + " slot=" + holderSlot + " dh=" + dhAfterHolder);
        Ok(code2 == RuleCodes.OK && ps.Energy == 0 && OnBoardAt(ps, blSlot) != null && OnBoardAt(ps, blSlot).Card.Id == "BL1", id + ".codex.real.BL1Played.energyZero",
           "code2=" + code2 + " energy=" + ps.Energy + " bl1Slot=" + blSlot);
        Ok(DhExec == 1 && PilotExec == 0, id + ".codex.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        int heroLoss = w1 - WarlordHp(ctx, 1);
        int minionLoss = MinionLoss(minions, HP);
        int hits = 0; bool shapeOk = true;
        if (minionsOnly)
        {
            foreach (var m in minions) { int d = HP - m.Health; if (d != 0 && d != amount) shapeOk = false; if (d == amount) hits++; }
            Ok(heroLoss == 0 && minionLoss == amount && shapeOk && hits == 1, id + ".random.minionOnly.oneHit.heroExcluded",
               "heroLoss=" + heroLoss + " minionLoss=" + minionLoss + " hits=" + hits + " want=" + amount + "/1 shapeOk=" + shapeOk);
        }
        else
        {
            shapeOk = heroLoss == 0 || heroLoss == amount;
            if (heroLoss == amount) hits++;
            foreach (var m in minions) { int d = HP - m.Health; if (d != 0 && d != amount) shapeOk = false; if (d == amount) hits++; }
            Ok(heroLoss + minionLoss == amount && shapeOk && hits == 1, id + ".random.allEnemies.oneHit.eachAmount",
               "total=" + (heroLoss + minionLoss) + " want=" + amount + " hits=" + hits + " heroLoss=" + heroLoss + " minionLoss=" + minionLoss + " shapeOk=" + shapeOk);
        }
        Ok(ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && holder != null && holder.IsAlive && holder.Health == holder.MaxHealth, id + ".random.ownSide.untouched",
           "ownAlly=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " holder=" + (holder == null ? -99 : holder.Health));
    }

    // ==================================================================
    //  ⑤ Uprising(680) 真实事件：先 PlayCard GSC 监听者 → 再 PlayCard 另一友方单位 BL1 → FireTriggerOnSide(Uprising)
    // ==================================================================
    static void SectionUprising(List<CardDef> pool)
    {
        Try(delegate { UprisingRandom(pool, "GSC6", 1, 1); }, "GSC6");
        Try(delegate { UprisingRandom(pool, "GSC38", 10, 5); }, "GSC38");
    }

    static void UprisingRandom(List<CardDef> pool, string id, int cost, int amount)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: 5150); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2_ALLY_" + id, 10));
        const int HP = 30;
        var minions = EnemyMinions(ctx, id, 4, HP);     // 5 个合格候选（含敌方督军）> max1
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        int dhAfterCarrier = DhExec;
        if (ps.Energy < 1) ps.Energy = 10;               // GSC38 10 费打空；仅补够再打一张 1 费 BL1（不改任何规则状态）
        ps.Hand.Add(ctx.NewInstance(Get(pool, "BL1")));
        int blSlot = -1;
        int code2 = RuleCore.PlayCard(ctx, 0, 0, 1, out blSlot);
        RuleCore.PumpActionQueues(ctx);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id && carrier.IsAlive && dhAfterCarrier == 0,
           id + ".uprising.carrierDeployed.noSelfTrigger", "code=" + code + " landed=" + landed + " dh=" + dhAfterCarrier);
        Ok(code2 == RuleCodes.OK && OnBoardAt(ps, blSlot) != null && OnBoardAt(ps, blSlot).Card.Id == "BL1", id + ".uprising.real.secondFriendlyPlayed", "code2=" + code2 + " slot=" + blSlot);
        Ok(DhExec == 1 && PilotExec == 0, id + ".uprising.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        int heroLoss = w1 - WarlordHp(ctx, 1);
        int minionLoss = MinionLoss(minions, HP);
        int total = heroLoss + minionLoss;
        int hits = (heroLoss == amount ? 1 : 0);
        bool shapeOk = heroLoss == 0 || heroLoss == amount;
        foreach (var m in minions) { int d = HP - m.Health; if (d != 0 && d != amount) shapeOk = false; if (d == amount) hits++; }
        Ok(total == amount && shapeOk && hits == 1, id + ".random.oneHit.eachAmount",
           "total=" + total + " want=" + amount + " hits=" + hits + " heroLoss=" + heroLoss + " minionLoss=" + minionLoss + " shapeOk=" + shapeOk);
        Ok(ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0, id + ".random.ownSide.untouched", "ownAlly=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0);
    }

    // ==================================================================
    //  ⑥ DA17 Deathwing Terminator · Teleport(690)：Deal 2 to three random enemies（真实 FireTriggerAt 入口）
    // ==================================================================
    static void TeleportDA17(List<CardDef> pool)
    {
        var id = "DA17"; var card = Get(pool, id); int amount = 2, maxT = 3;
        ResetCounters();
        var ctx = Ctx(pool, seed: 31337); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2_ALLY_DA17", 10));
        const int HP = 30;
        var minions = EnemyMinions(ctx, id, 4, HP);
        var carrier = PlaceReady(ctx, 0, 0, card);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, KeywordTable.Teleport, 0, 0);
        RuleCore.PumpActionQueues(ctx);
        Covered.Add(id);
        Ok(carrier != null && carrier.Card != null && carrier.Card.Id == id && fired && DhExec == 1 && PilotExec == 0,
           id + ".teleport.triggerEntry.structured.once", "fired=" + fired + " dh=" + DhExec + " pilot=" + PilotExec);
        int heroLoss = w1 - WarlordHp(ctx, 1);
        int minionLoss = MinionLoss(minions, HP);
        int total = heroLoss + minionLoss;
        int wantHits = Math.Min(maxT, 1 + minions.Count);
        int hits = (heroLoss == amount ? 1 : 0);
        bool shapeOk = heroLoss == 0 || heroLoss == amount;
        foreach (var m in minions) { int d = HP - m.Health; if (d != 0 && d != amount) shapeOk = false; if (d == amount) hits++; }
        Ok(total == amount * wantHits && shapeOk && hits == wantHits, id + ".random.exactHitsEachAmount",
           "total=" + total + " want=" + (amount * wantHits) + " hits=" + hits + " wantHits=" + wantHits + " heroLoss=" + heroLoss + " minionLoss=" + minionLoss);
        Ok(ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && carrier.IsAlive, id + ".random.ownSide.untouched", "ownAlly=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0);
    }

    // ==================================================================
    //  ⑦ Rally(0) ta=30 带额外 criteria：UM1 / UM11 / UM30 —— 原版直接取点定目标
    // ==================================================================
    static void SectionRallyTa30(List<CardDef> pool)
    {
        Try(delegate { RallyTa30(pool, "UM1", 1, 1, "B469W2_PREY_UM1"); }, "UM1");
        Try(delegate { RallyTa30(pool, "UM11", 3, 2, "B469W2_PREY_UM11"); }, "UM11");
        Try(delegate { RallyTa30(pool, "UM30", 10, 8, "B469W2_PREY_UM30"); }, "UM30");
    }

    static void RallyTa30(List<CardDef> pool, string id, int cost, int amount, string preyId)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, seed: 0); var ps = ctx.Players[0]; var os = ctx.Players[1];
        int w0 = WarlordHp(ctx, 0), w1 = WarlordHp(ctx, 1);
        var ownAlly = PlaceReady(ctx, 0, 2, PreyCard("B469W2_ALLY_" + id, 10));
        var prey = PlaceReady(ctx, 1, 3, PreyCard(preyId, 30));
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed, prey);
        RuleCore.PumpActionQueues(ctx);
        var carrier = OnBoardAt(ps, landed);
        Covered.Add(id);
        Ok(code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id && ps.Energy == 10 - cost,
           id + ".rally.real.PlayCard.OK", "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " want=" + (10 - cost));
        Ok(DhExec == 1 && PilotExec == 0, id + ".rally.structured.once", "dh=" + DhExec + " pilot=" + PilotExec);
        Ok(prey != null && prey.IsAlive && prey.Health == 30 - amount, id + ".rally.chosenEnemy.took." + amount,
           "preyHealth=" + (prey == null ? -99 : prey.Health) + " want=" + (30 - amount));
        Ok(ownAlly.Health == 10 && WarlordHp(ctx, 0) == w0 && WarlordHp(ctx, 1) == w1, id + ".rally.bystanders.untouched",
           "ally=" + ownAlly.Health + " ownW=" + WarlordHp(ctx, 0) + "/base" + w0 + " oppW=" + WarlordHp(ctx, 1) + "/base" + w1);
    }
}
