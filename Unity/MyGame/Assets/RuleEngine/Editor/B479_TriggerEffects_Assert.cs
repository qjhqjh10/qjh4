// B479_TriggerEffects_Assert.cs — 会话479 · T9 · B13 triggerEffectInCard(ca260) 模板触发首批（ASH43 / ASH46 / GOF41）行为级断言
//
// 口径：全部走真实生产入口 `RuleCore.PlayTactic(ctx, 0, handIdx, -1)`（真卡池 `CardDatabase.Load()` + 真 `NewBattle`/`BeginTurn`），
//   不直调执行器；读数只读真实 UnitState（KwValue / Health / 能量 / 手牌）与本 owner 自有诊断计数。
//   旧文本路对本表三张具名卡有各自的特判，本 owner 命中后旧 `ResolveOps` 不再跑 ⇒ 这里钉的是 truth 结构化形状的真正行为：
//     · ASH43 Sudden Assault：对**每个**己方单位（含己方督军，truth includeHero=1；不含敌方单位）以其自身 Shuriken 值各对随机敌人造成伤害；
//       Shuriken=0 的单位不贡献伤害（仍走一遍模板 ca10，Hurt 0）。
//     · ASH46 Aerial Dominion：lg0 先对随机敌人造成 3；lg1 对**每个己方 Vehicle（keywordFilter10）**再触发一次同模板（各 3）；
//       非 Vehicle 己方单位 / 敌方 Vehicle 都不触发重复。
//     · GOF41 Unbridled Carnage：lg0 先对随机敌人造成 1-2（type5/opt90 逐目标掷）；lg1 对每个己方部队（minions only；督军不参与）追加一次模板伤害 1-2。
//
// 预计调用：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B479_TriggerEffects_Assert.Run -logFile <日志>
// TAG `[B479TEIC]`。本代理只做 Roslyn 类型检查 + 静态自检；**未运行 Unity/Editor/Player/游戏**，pass 数为静态推算。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_TriggerEffects_Assert
{
    const string Tag = "[B479TEIC]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }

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
    static int Exec { get { return RuleCore.StructuredTriggerEffectInCardExecutionsForTest; } }
    static int TmplTrig { get { return RuleCore.StructuredTriggerEffectInCardTemplateTriggersForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredTriggerEffectInCardForTest(); }

    static CardDef Pad(int p, int i)
    {
        return new CardDef("B479TEIC_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0);
    }

    /// <summary>合成双方督军（无关键词自然无 Shuriken / 非 Vehicle）+ 真卡池；清空起手/牌库；各垫 24 张白板防疲劳。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B479TEIC_HERO0", "Hero0", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B479TEIC_HERO1", "Hero1", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 24; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }

    /// <summary>真开始 P0 回合（BeginTurn 的全部生产口），再把 P0 能量抬到 20。</summary>
    static BattleContext Ready(List<CardDef> pool, int seed)
    {
        var ctx = NewCtx(pool, seed);
        RuleCore.BeginTurn(ctx);
        RuleCore.PumpActionQueues(ctx);
        var ps = ctx.Players[0];
        ps.Energy = 20; ps.MaxEnergy = 20;
        return ctx;
    }

    /// <summary>把一张真卡作为已在场单位放上棋盘（不经过 PlayCard ⇒ 不触发部署/Rally 等其它正文；词条由 UnitState 构造器按真卡建立）。</summary>
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static int PlayRealTactic(BattleContext ctx, List<CardDef> pool, string id, out int energyBefore, out int energyAfter, out string err)
    {
        energyBefore = energyAfter = -1; err = "";
        var card = Get(pool, id);
        if (ctx == null || card == null) { err = "card/ctx null id=" + id; return -999; }
        var ps = ctx.Players[0];
        var inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1;
        energyBefore = ps.Energy;
        int code = RuleCore.PlayTactic(ctx, 0, idx, -1);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        if (code != RuleCodes.OK) err = "code=" + code;
        return code;
    }

    static int EnemyWarlordHp(BattleContext ctx)
    {
        var w = ctx.Players[1].Warlord;
        return w != null ? w.Health : -999;
    }
    static int EnemyTotalHp(BattleContext ctx)
    {
        int n = 0;
        var w = ctx.Players[1].Warlord; if (w != null) n += Math.Max(0, w.Health);
        var b = ctx.Players[1].Board;
        for (int s = 0; s < b.Length; s++) { if (s == BoardSpec.WarlordSlot) continue; if (b[s] != null) n += Math.Max(0, b[s].Health); }
        return n;
    }

    static string Explain(int code, Exception e) { return "code=" + code + (e == null ? "" : " ex=" + e.Message); }

    // ================================================================== DATA：真卡 / truth canon / 模板本体 / 负例
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var snaps = RuleCore.StructuredTriggerEffectInCardSnapshotsForTest();
        Ok(snaps != null && snaps.Length == 3 && snaps[0].CardId == "ASH43" && snaps[1].CardId == "ASH46" && snaps[2].CardId == "GOF41",
           "DATA.whitelist.exactly3", "n=" + (snaps == null ? -1 : snaps.Length));
        string[] ids = { "ASH43", "ASH46", "GOF41" };
        string[] names = { "Sudden Assault", "Aerial Dominion", "Unbridled Carnage" };
        int[] costs = { 3, 4, 4 };
        string[] tokens = { "74d2e50e16f323548a7c329ff80b788b", "2ece07942d1524d2e8856cfa94d21db1", "fae4ef61e87b2ee44b8e52fc705c2030" };
        long[] pids = { 5286042081437557910L, 5836081716097262346L, 2643992678453108964L };
        string[] cas = { "260", "10,260", "10,260" };
        var ctx = Ready(pool, 4001);
        for (int i = 0; i < 3; i++)
        {
            string id = ids[i];
            var card = Get(pool, id);
            Ok(card != null && card.Name == names[i] && card.Cost == costs[i] && card.CardType == 20 && !card.IsUnit,
               "DATA.card." + id + "." + names[i] + ".cost" + costs[i], card == null ? "missing" : "name=" + card.Name + " cost=" + card.Cost + " cardType=" + card.CardType);
            Ok(RuleCore.StructuredTriggerEffectInCardTemplateIdForTest(id) == tokens[i], "DATA.token." + id, "expect=" + tokens[i]);
            Ok(snaps != null && snaps.Length == 3 && snaps[i].TemplatePathId == pids[i] && snaps[i].TemplateId == tokens[i] && snaps[i].Cost == costs[i] && string.Join(",", snaps[i].Cas) == cas[i],
               "DATA.snapshot." + id + ".pathid/token/cost/cas", snaps == null || snaps.Length != 3 ? "no snapshot" : "pid=" + snaps[i].TemplatePathId + " cas=" + string.Join(",", snaps[i].Cas));
            Ok(RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(card), "DATA.ownsTactic." + id, card == null ? "missing card" : "id=" + card.Id);
            Ok(RuleCore.StructuredTriggerEffectInCardTemplateReadyForTest(ctx, card), "DATA.templateReady." + id + ".token" + tokens[i], "runtime template + truth canon + damage payload");
            var tcard = CardAbilitiesTruth.Find(id);
            bool truthOk = tcard != null && tcard.abilities != null && tcard.abilities.Length == 1 && tcard.abilities[0].trigger == 0 && tcard.abilities[0].logic != null && tcard.abilities[0].logic.Length == (i == 0 ? 1 : 2);
            Ok(truthOk, "DATA.truthShape." + id + ".trigger0.logic" + (i == 0 ? 1 : 2), truthOk ? "" : "truth ability/logic shape drift");
            if (truthOk && snaps != null && snaps.Length == 3)
            {
                var ab = tcard.abilities[0];
                Ok(RuleCore.StructuredGatedTraitGateCanonForTest(ab) == snaps[i].AbilityCanon, "DATA.canon.ability." + id, "expect=[" + (snaps[i].AbilityCanon ?? "null") + "]");
                bool allLogic = true; string got = "";
                for (int k = 0; k < ab.logic.Length; k++)
                {
                    string c = RuleCore.StructuredGatedTraitLogicCanonForTest(ab.logic[k]); got += "[" + (c ?? "null") + "]";
                    if (c != snaps[i].LogicCanons[k]) allLogic = false;
                }
                Ok(allLogic, "DATA.canon.logic." + id + ".x" + ab.logic.Length, allLogic ? "" : "live=" + got);
                var tt = CardAbilitiesTruth.Find(tokens[i]);
                bool tmplCanon = tt != null && tt.abilities != null && tt.abilities.Length == 1 && tt.abilities[0].logic != null && tt.abilities[0].logic.Length == 1
                    && RuleCore.StructuredGatedTraitGateCanonForTest(tt.abilities[0]) == snaps[i].TemplateAbilityCanon
                    && RuleCore.StructuredGatedTraitLogicCanonForTest(tt.abilities[0].logic[0]) == snaps[i].TemplateLogicCanon;
                Ok(tmplCanon, "DATA.templateTruthCanon." + id, tmplCanon ? "" : "live template truth canon differs");
            }
        }
        ResetMine();
        // ---- 负例：非白名单 / 运行时漂移 ⇒ 不认领（整条回落旧路）
        var bl49 = Get(pool, "BL49");
        Ok(bl49 != null && !RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(bl49), "DATA.negative.nonWhitelist.BL49.ca260.notClaimed");
        var g31 = Get(pool, "GOF31");
        Ok(g31 != null && !RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(g31), "DATA.negative.nonWhitelist.GOF31.followUp410.notClaimed");
        var fakeCost = new CardDef("ASH43", "Sudden Assault", "tactic", "", "common", "Test", 99, 0, 0, 0);
        Ok(!RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(fakeCost), "DATA.negative.drift.cost99.notClaimed");
        var fakeName = new CardDef("ASH43", "Not Sudden Assault", "tactic", "", "common", "Test", 3, 0, 0, 0);
        Ok(!RuleCore.StructuredTriggerEffectInCardOwnsTacticForTest(fakeName), "DATA.negative.drift.wrongName.notClaimed");
        Ok(!RuleCore.StructuredTriggerEffectInCardTemplateReadyForTest(ctx, fakeCost), "DATA.negative.drift.templateReadyFalse");
        Ok(Exec == 0 && TmplTrig == 0, "DATA.readonlyChecks.noCounter", "exec=" + Exec + " tmplTrig=" + TmplTrig);
    }

    // ================================================================== ASH43 Sudden Assault
    static void SectionAsh43(List<CardDef> pool)
    {
        // 正例：己方单位 ASH62(Shuriken 2) + ASH63(Shuriken 3) + ASH6(无 Shuriken=0) + 合成督军(0)；敌方只有合成督军。
        // truth：对每个己方单位（含督军 includeHero=1）各触发一次模板，伤害 = 该单位自己的 Shuriken。
        ResetMine();
        var ctx = Ready(pool, 1001);
        var u62 = PlaceReady(ctx, 0, 1, Get(pool, "ASH62"));   // Dire Avenger · Shuriken 2 · 真卡
        var u63 = PlaceReady(ctx, 0, 2, Get(pool, "ASH63"));   // Dire Avenger Exarch · Shuriken 3 · 真卡
        var u6 = PlaceReady(ctx, 0, 3, Get(pool, "ASH6"));     // Ranger · 无 Shuriken · 真卡
        bool pre = u62 != null && u63 != null && u6 != null && u62.KwValue("shuriken") == 2 && u63.KwValue("shuriken") == 3 && u6.KwValue("shuriken") == 0
                   && ctx.Players[0].Warlord != null && ctx.Players[0].Warlord.KwValue("shuriken") == 0;
        Ok(pre, "ASH43.pre.realCards.kw.2+3+0.hero0",
           "ASH62=" + (u62 == null ? "null" : u62.KwValue("shuriken").ToString()) + " ASH63=" + (u63 == null ? "null" : u63.KwValue("shuriken").ToString())
           + " ASH6=" + (u6 == null ? "null" : u6.KwValue("shuriken").ToString()) + " hero=" + (ctx.Players[0].Warlord == null ? -1 : ctx.Players[0].Warlord.KwValue("shuriken")));
        int before = EnemyWarlordHp(ctx); int eb, ea; string err;
        int code = PlayRealTactic(ctx, pool, "ASH43", out eb, out ea, out err);
        int loss = before - EnemyWarlordHp(ctx);
        Ok(code == RuleCodes.OK, "ASH43.play.ok", err);
        Ok(code == RuleCodes.OK && eb - ea == 3, "ASH43.play.cost3", "energy " + eb + "->" + ea);
        Ok(loss == 5, "ASH43.damage.total==2+3==5", "loss=" + loss);
        Ok(Exec == 1, "ASH43.counter.ownerExecutions==1", "exec=" + Exec);
        Ok(TmplTrig == 4, "ASH43.counter.templateTriggers==4.hero+3minions", "tmplTrig=" + TmplTrig + "（含督军 1 + 三只部队；不含敌人）");

        // 反例①：己方只有 Shuriken=0 的单位（ASH6） ⇒ 不给敌方督军掉血（按自己值 0 结算）。
        ResetMine();
        var ctx2 = Ready(pool, 1002);
        var z = PlaceReady(ctx2, 0, 1, Get(pool, "ASH6"));
        Ok(z != null && z.KwValue("shuriken") == 0, "ASH43.zero.pre.kw0", z == null ? "null" : z.KwValue("shuriken").ToString());
        int before2 = EnemyWarlordHp(ctx2); int eb2, ea2; string err2;
        int code2 = PlayRealTactic(ctx2, pool, "ASH43", out eb2, out ea2, out err2);
        Ok(code2 == RuleCodes.OK, "ASH43.zero.play.ok", err2);
        Ok(before2 - EnemyWarlordHp(ctx2) == 0, "ASH43.zero.noDamage", "loss=" + (before2 - EnemyWarlordHp(ctx2)));
        Ok(Exec == 1 && TmplTrig == 2, "ASH43.zero.templateTriggers==2.hero+oneZeroUnit", "exec=" + Exec + " tmplTrig=" + TmplTrig);

        // 反例②：敌方场上有一只有 Shuriken 3 的单位 ASH63（且是随机敌方目标之一）⇒ 它绝不能当「己方单位」开火。
        // 己方只有 ASH62(Shuriken 2) + 督军(0) ⇒ 敌方全场总生命只该掉 2（随机命中敌方督军或 ASH63 都算在这 2 点里）。
        ResetMine();
        var ctx3 = Ready(pool, 1003);
        var own = PlaceReady(ctx3, 0, 1, Get(pool, "ASH62"));
        var enemyShu = PlaceReady(ctx3, 1, 1, Get(pool, "ASH63"));
        bool pre3 = own != null && enemyShu != null && own.KwValue("shuriken") == 2 && enemyShu.KwValue("shuriken") == 3 && EnemyTotalHp(ctx3) >= 8;
        Ok(pre3, "ASH43.enemyShu.pre", "own=" + (own == null ? -1 : own.KwValue("shuriken")) + " enemy=" + (enemyShu == null ? -1 : enemyShu.KwValue("shuriken")) + " enemyTotalHp=" + EnemyTotalHp(ctx3));
        int before3 = EnemyTotalHp(ctx3); int eb3, ea3; string err3;
        int code3 = PlayRealTactic(ctx3, pool, "ASH43", out eb3, out ea3, out err3);
        int loss3 = before3 - EnemyTotalHp(ctx3);
        Ok(code3 == RuleCodes.OK, "ASH43.enemyShu.play.ok", err3);
        Ok(loss3 == 2, "ASH43.enemyShu.totalLoss==2.ownOnly", "loss=" + loss3);
        Ok(Exec == 1 && TmplTrig == 2, "ASH43.enemyShu.templateTriggers==2.ownHero+ownUnit", "exec=" + Exec + " tmplTrig=" + TmplTrig);
    }

    // ================================================================== ASH46 Aerial Dominion
    static void SectionAsh46(List<CardDef> pool)
    {
        // 正例：己方 2 只 Vehicle（GOF10 Grot Tank keyword10 + AM26 Taurox keyword10）+ 1 只非 Vehicle（ASH62 keyword5）。
        // 期望：lg0 基础 3 + lg1 两个 Vehicle 各触发模板 3 ⇒ 9；非 Vehicle 不触发。
        ResetMine();
        var ctx = Ready(pool, 2001);
        var v1 = PlaceReady(ctx, 0, 1, Get(pool, "GOF10"));
        var v2 = PlaceReady(ctx, 0, 2, Get(pool, "AM26"));
        var nv = PlaceReady(ctx, 0, 3, Get(pool, "ASH62"));
        bool pre = v1 != null && v2 != null && nv != null && v1.Card.KeywordId == 10 && v2.Card.KeywordId == 10 && nv.Card.KeywordId != 10;
        Ok(pre, "ASH46.twoVehicles.pre.keyword10.10.non10",
           "GOF10=" + (v1 == null ? -1 : v1.Card.KeywordId) + " AM26=" + (v2 == null ? -1 : v2.Card.KeywordId) + " ASH62=" + (nv == null ? -1 : nv.Card.KeywordId));
        int before = EnemyWarlordHp(ctx); int eb, ea; string err;
        int code = PlayRealTactic(ctx, pool, "ASH46", out eb, out ea, out err);
        int loss = before - EnemyWarlordHp(ctx);
        Ok(code == RuleCodes.OK, "ASH46.play.ok", err);
        Ok(code == RuleCodes.OK && eb - ea == 4, "ASH46.play.cost4", "energy " + eb + "->" + ea);
        Ok(loss == 9, "ASH46.damage.total==3.base+2*3.vehicles==9", "loss=" + loss);
        Ok(Exec == 1, "ASH46.counter.ownerExecutions==1", "exec=" + Exec);
        Ok(TmplTrig == 2, "ASH46.counter.templateTriggers==2.vehiclesOnly", "tmplTrig=" + TmplTrig);

        // 反例①：己方没有 Vehicle（只有非 Vehicle 真卡 ASH62） ⇒ 只有 lg0 基础 3，ca260 0 次触发。
        ResetMine();
        var ctx2 = Ready(pool, 2002);
        var nv2 = PlaceReady(ctx2, 0, 1, Get(pool, "ASH62"));
        Ok(nv2 != null && nv2.Card.KeywordId != 10, "ASH46.noVehicle.pre", nv2 == null ? "null" : "kw=" + nv2.Card.KeywordId);
        int before2 = EnemyWarlordHp(ctx2); int eb2, ea2; string err2;
        int code2 = PlayRealTactic(ctx2, pool, "ASH46", out eb2, out ea2, out err2);
        int loss2 = before2 - EnemyWarlordHp(ctx2);
        Ok(code2 == RuleCodes.OK, "ASH46.noVehicle.play.ok", err2);
        Ok(loss2 == 3, "ASH46.noVehicle.baseOnly==3", "loss=" + loss2);
        Ok(Exec == 1 && TmplTrig == 0, "ASH46.noVehicle.templateTriggers==0", "exec=" + Exec + " tmplTrig=" + TmplTrig);

        // 反例②：敌方场上有 Vehicle（AM26 keyword10）、己方没有 ⇒ 敌方 Vehicle 不是「friendly Vehicle」，不得追加重复；
        // 敌方共 2 个目标（督军 + AM26，AM26 无甲），基础 3 随机落到谁身上，敌方总生命都只掉 3。
        ResetMine();
        var ctx3 = Ready(pool, 2003);
        var enemyVeh = PlaceReady(ctx3, 1, 1, Get(pool, "AM26"));
        Ok(enemyVeh != null && enemyVeh.Card.KeywordId == 10, "ASH46.enemyVehicle.pre", enemyVeh == null ? "null" : "kw=" + enemyVeh.Card.KeywordId);
        int before3 = EnemyTotalHp(ctx3); int eb3, ea3; string err3;
        int code3 = PlayRealTactic(ctx3, pool, "ASH46", out eb3, out ea3, out err3);
        int loss3 = before3 - EnemyTotalHp(ctx3);
        Ok(code3 == RuleCodes.OK, "ASH46.enemyVehicle.play.ok", err3);
        Ok(loss3 == 3, "ASH46.enemyVehicle.baseOnly==3.enemyVehicleNotCounted", "loss=" + loss3);
        Ok(Exec == 1 && TmplTrig == 0, "ASH46.enemyVehicle.templateTriggers==0", "exec=" + Exec + " tmplTrig=" + TmplTrig);
    }

    // ================================================================== GOF41 Unbridled Carnage
    static void SectionGof41(List<CardDef> pool)
    {
        // 正例：己方 3 只部队（ASH62 / ASH63 / ASH6，均 minion）+ 合成督军。
        // 期望：lg0 基础掷 1 次 + lg1 对 3 只部队各触发模板 1 次 ⇒ 共 4 次独立掷 [1,2] ⇒ 总伤害 ∈ [4,8]；督军不计入重复池。
        ResetMine();
        var ctx = Ready(pool, 3001);
        var a = PlaceReady(ctx, 0, 1, Get(pool, "ASH62"));
        var b = PlaceReady(ctx, 0, 2, Get(pool, "ASH63"));
        var c = PlaceReady(ctx, 0, 3, Get(pool, "ASH6"));
        Ok(a != null && b != null && c != null && ctx.Players[0].Warlord != null, "GOF41.threeTroops.pre", "");
        int before = EnemyWarlordHp(ctx); int eb, ea; string err;
        int code = PlayRealTactic(ctx, pool, "GOF41", out eb, out ea, out err);
        int loss = before - EnemyWarlordHp(ctx);
        Ok(code == RuleCodes.OK, "GOF41.play.ok", err);
        Ok(code == RuleCodes.OK && eb - ea == 4, "GOF41.play.cost4", "energy " + eb + "->" + ea);
        Ok(loss >= 4 && loss <= 8, "GOF41.damage.total.in[4,8].4rolls1-2", "loss=" + loss);
        Ok(Exec == 1, "GOF41.counter.ownerExecutions==1", "exec=" + Exec);
        Ok(TmplTrig == 3, "GOF41.counter.templateTriggers==3.troopsOnlyExcludesHero", "tmplTrig=" + TmplTrig);

        // 反例：己方没有任何部队（只有督军，truth friendlyUnits+includeMinions 不含督军）⇒ 只有 lg0 基础一次掷 [1,2]；ca260 0 次触发。
        ResetMine();
        var ctx2 = Ready(pool, 3002);
        int before2 = EnemyWarlordHp(ctx2); int eb2, ea2; string err2;
        int code2 = PlayRealTactic(ctx2, pool, "GOF41", out eb2, out ea2, out err2);
        int loss2 = before2 - EnemyWarlordHp(ctx2);
        Ok(code2 == RuleCodes.OK, "GOF41.noTroops.play.ok", err2);
        Ok(loss2 >= 1 && loss2 <= 2, "GOF41.noTroops.baseOnly.in[1,2]", "loss=" + loss2);
        Ok(Exec == 1 && TmplTrig == 0, "GOF41.noTroops.templateTriggers==0", "exec=" + Exec + " tmplTrig=" + TmplTrig);
    }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { Ok(false, "host.pool.missing", "pool=" + (pool == null ? -1 : pool.Count)); return; }
            if (!CardAbilitiesTruth.IsLoaded) { Ok(false, "host.truth.missing", "truth loaded=" + CardAbilitiesTruth.IsLoaded); return; }
            ResetMine();
            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { SectionAsh43(pool); }, "ASH43");
            Try(delegate { SectionAsh46(pool); }, "ASH46");
            Try(delegate { SectionGof41(pool); }, "GOF41");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetMine();
            Gap = 0;
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }
}
