// B478_SpecialBuffR2_Assert.cs — 会话478 · W5-R2「通用非环境附魔模板事件派发」Editor 断言（TAG [B478SB]）
//
// 被测产品：
//   · Core/EnchantmentExecutor_B478.cs — 通用非环境模板（spellType0）派发：trigger31 TurnStartPlayer（BeginTurn 的 turn_start 段）
//     + trigger190 OtherUnitSummoned（BroadcastWhenCore 的 Deploy 跳）；只派发 W5 白名单已放回行指向的模板。
//   · Core/StructuredAbility_SpecialBuff.cs — 白名单放回 AM51、BL75（会话478 W5-R2）+ TAU42（会话479 T4 裁定）三行。
// 断言全部走**真实整局路径**（RuleCore.NewBattle / BeginTurn / PlayCard / EndTurn / DeployFree / PumpActionQueues），不直调模板执行器冒充：
//   AM51（trigger31 → ca70 summon AM5）：打出后挂到己方督军；敌方回合开始不召；下一个己方回合开始 +1 个 Shock Trooper（AM5）；再下一个己方回合 +1（永久模板）。
//     反例：没打 AM51 的对照局跨 3 个回合 0 个；把同一模板手动挂到**敌方**督军 ⇒ 我方回合开始不召；该督军自己的回合开始才为其召 1 个。
//   BL75（trigger190 → ca30 ta80 addTrait vulnerable 1）：打出后挂到己方督军；敌方部署 1 个单位 ⇒ 该单位获得 vulnerable 1；
//     反例：之后己方部署单位不得（actingCardCriteria 只认敌方 minion）；没打 BL75 的对照局部署敌方单位不得。
//   TAU42（trigger190 → ca30 ta80 addTrait shield trait80 值0）：会话479 T4 按主对话裁定放回（旧 RuleEngineTest TAU42 段以 PersistentEffects/旧日志串判定属实现耦合，已改行为级）。
//     正例：真 PlayCard TAU42 → W5 单挂模板到己方督军（旧 PersistentEffects 0）；真部署己方 Drone ⇒ 该 Drone HasShield/Has("shield") 且 KwValue==0、模板行恰结算 1 次。
//     反例：随后真部署己方非 Drone（keywordFilter30 不满足）不得；真部署敌方 Drone（friendlyUnits 不满足）不得；两次反例后 GenRows 仍为 1（拒收不消耗模板、无双发）。
//     ⚠️ 更细的正反例（先部署再打不追溯、可重复给第二只、无战术对照）→ 会话479 T4 `Editor/B479_TAU42_Assert.cs`（旧测 TAU42 段已改调它并计入 RuleEngineTest.Run）。
// ⚠️ 本代理只跑 Roslyn 类型检查 + Python 静态自检，**未运行 Unity/Editor**；以下条数/结果均为静态推算，以主对话实跑日志为准。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B478_SpecialBuffR2_Assert
{
    const string Tag = "[B478SB]";
    const string Am51Token = "44761bc257d1f1243ac5f6058459ede6";
    const string Bl75Token = "b15f2dbd58f65b5468f4e0e483cf500a";
    const string Tau42Token = "bfd9797b5365aa0429914f12ec4d6df2";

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
    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDamageHealWave3ForTest();
        RuleCore.ResetStructuredDamageHealWave4ForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
        RuleCore.ResetStructuredActiveDamageForTest();
        RuleCore.ResetStructuredManaHandBuffForTest();
        RuleCore.ResetStructuredSpecialBuffForTest();
        RuleCore.ResetGenericTemplateDispatchForTest();
    }
    static int SbExec { get { return RuleCore.StructuredSpecialBuffExecutionsForTest; } }
    static int GenRows { get { return RuleCore.GenericTemplateRowsExecutedForTest; } }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static bool OldStructuredZero() { return TraitExec == 0 && TimedExec == 0 && ScbExec == 0 && CostExec == 0 && DhExec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }
    static string Cnt() { return "w5sb=" + SbExec + " b478rows=" + GenRows + " trait=" + TraitExec + " timed=" + TimedExec + " scb=" + ScbExec + " cost=" + CostExec + " dh=" + DhExec + " pilot=" + PilotExec + " draw=" + DrawExec + " tg=" + TgExec; }

    static readonly string[] PadNames = new string[6];
    static CardDef Pad(int p, int i)
    {
        return new CardDef("B478_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0);
    }
    static CardDef Troop(string id, string name, string faction)
    {
        return new CardDef(id, name, "unit", "", "common", faction, 1, 1, 1, 0);
    }
    /// <summary>合成督军（atk3/rng3/hp30/arm3）+ 真卡池；双方牌库各垫 6 张白板防疲劳；Energy=10/10。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        // 与 RuleEngineTest.HeroOf 同形：subtype 必须给 "Warlord"（否则督军会掉进「未给兵种」的保留类；B477 的 PlayCard-only 夹具不需要，这里要跑真回合）。
        var d0 = new List<CardDef> { new CardDef("B478_HERO0", "Hero0", "hero", "", null, "AstraMilitarum", 0, 3, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B478_HERO1", "Hero1", "hero", "", null, "Goff", 0, 3, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        }
        ctx.Active = 0;
        return ctx;
    }
    static int CountOnBoard(BattleContext ctx, int owner, string name)
    {
        int n = 0;
        var b = ctx.Players[owner].Board;
        for (int s = 0; s < b.Length; s++) if (b[s] != null && b[s].Name == name) n++;
        return n;
    }
    static UnitState FirstOnBoard(BattleContext ctx, int owner, string name)
    {
        var b = ctx.Players[owner].Board;
        for (int s = 0; s < b.Length; s++) if (b[s] != null && b[s].Name == name) return b[s];
        return null;
    }
    static int EnchCount(UnitState u, string token)
    {
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEnchantments == null) return 0;
        int n = 0;
        for (int i = 0; i < inst.ActiveEnchantments.Count; i++)
        {
            var e = inst.ActiveEnchantments[i];
            if (e != null && e.Card != null && e.Card.Id == token) n++;
        }
        return n;
    }
    static int EffCount(UnitState u, string token, int buffType)
    {
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEffects == null) return 0;
        int n = 0;
        for (int i = 0; i < inst.ActiveEffects.Count; i++)
        {
            var e = inst.ActiveEffects[i];
            if (e != null && e.EnchantmentCard != null && e.EnchantmentCard.Id == token && e.BuffType == buffType) n++;
        }
        return n;
    }
    static bool UntilFlag(UnitState u, string token, int buffType)
    {
        var inst = u != null ? u.Instance : null;
        if (inst == null || inst.ActiveEffects == null) return false;
        for (int i = 0; i < inst.ActiveEffects.Count; i++)
        {
            var e = inst.ActiveEffects[i];
            if (e != null && e.EnchantmentCard != null && e.EnchantmentCard.Id == token && e.BuffType == buffType) return e.UntilEndOfTurn;
        }
        return false;
    }
    static int PersistentCount(BattleContext ctx, int owner, string triggerOrNull)
    {
        int n = 0;
        if (ctx == null || ctx.PersistentEffects == null) return 0;
        foreach (var pe in ctx.PersistentEffects)
        {
            if (pe == null || pe.Owner != owner) continue;
            if (triggerOrNull != null && pe.Trigger != triggerOrNull) continue;
            n++;
        }
        return n;
    }
    /// <summary>把真模板手动挂到某个督军实例（Enchantments.Attach 是唯一挂载口；只为「敌方载体 / 未放回模板」两类反例造态）。</summary>
    static bool AttachTemplate(BattleContext ctx, int side, string token, out string why)
    {
        why = "";
        var hero = ctx.Players[side].Warlord; var tmpl = ctx.FindEnchantmentTemplate(token);
        if (hero == null || hero.Instance == null) { why = "no hero"; return false; }
        if (tmpl == null) { why = "template not found: " + token; return false; }
        var eff = Enchantments.Attach(ctx, hero.Instance, tmpl, buffType: Enchantments.BuffTypeEnchantment, source: "B478", acting: null, trait: "");
        if (eff == null) { why = "Attach returned null"; return false; }
        return true;
    }
    /// <summary>真实免费部署一个单位（走 DeployFree → BroadcastWhen(Deploy) → 撞 B478 的 trigger190 口）。返回落点 Board[slot] 的 UnitState。</summary>
    static UnitState DeployTroop(BattleContext ctx, int side, string id, string name, out bool placed, out int slot)
    {
        var inst = ctx.NewInstance(Troop(id, name, side == 0 ? "Test" : "TestEnemy"));
        placed = RuleCore.DeployFree(ctx, side, inst, out slot);
        RuleCore.PumpActionQueues(ctx);
        if (!placed || slot < 0 || slot >= ctx.Players[side].Board.Length) return null;
        return ctx.Players[side].Board[slot];
    }

    // ------------------------------------------------------------------ DATA / 边界
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var probe = NewCtx(pool, 47800);
        var am = probe.FindEnchantmentTemplate(Am51Token); var bl = probe.FindEnchantmentTemplate(Bl75Token); var tau = probe.FindEnchantmentTemplate(Tau42Token);
        bool enAm = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(am);
        bool enBl = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(bl);
        bool enTau = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(tau);
        bool enNull = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(null);
        var poolCard = Get(pool, "AM51");
        bool enPool = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(poolCard);
        Ok(am != null && bl != null && tau != null && enAm && enBl && enTau && !enNull && !enPool, "GATE.dispatchEnabled.releasedTemplates.AM51.BL75.TAU42.notNull.notPoolCard",
           "am=" + (am != null) + " enabled=" + enAm + " bl=" + (bl != null) + " enabled=" + enBl + " tau=" + (tau != null) + " enabled=" + enTau + " null=" + enNull + " poolCard=" + enPool);
    }

    // ------------------------------------------------------------------ AM51
    static void SectionAm51Positive(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = NewCtx(pool, 47801);
        var card = Get(pool, "AM51");
        RuleCore.BeginTurn(ctx);                               // Turn 1 / P0
        var ps0 = ctx.Players[0];
        if (card == null) { Ok(false, "AM51.play.w5Owned.attachedToOwnWarlord", "AM51 missing"); return; }
        var inst = ctx.NewInstance(card); ps0.Hand.Add(inst); ps0.Energy = 40; ps0.MaxEnergy = 40;
        int idx = ps0.Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, null); RuleCore.PumpActionQueues(ctx);
        var hero0 = ps0.Warlord;
        bool paid = code == RuleCodes.OK && ps0.Energy == 40 - card.Cost && !ps0.Hand.Contains(inst);
        bool attached = EnchCount(hero0, Am51Token) == 1 && EffCount(hero0, Am51Token, 12) == 1 && !UntilFlag(hero0, Am51Token, 12);
        bool legacy0 = PersistentCount(ctx, 0, null) == 0;
        Ok(paid && SbExec == 1 && OldStructuredZero() && attached && legacy0, "AM51.play.w5Owned.attachedToOwnWarlord.notLegacy",
           "code=" + code + " paid=" + paid + " enc=" + EnchCount(hero0, Am51Token) + " eff12=" + EffCount(hero0, Am51Token, 12) + " until=" + UntilFlag(hero0, Am51Token, 12) + " oldPersistent0=" + legacy0 + " " + Cnt());
        Ok(CountOnBoard(ctx, 0, "Shock Trooper") == 0 && CountOnBoard(ctx, 1, "Shock Trooper") == 0 && GenRows == 0, "AM51.onPlay.noImmediateSummon",
           "p0=" + CountOnBoard(ctx, 0, "Shock Trooper") + " p1=" + CountOnBoard(ctx, 1, "Shock Trooper") + " " + Cnt());

        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);        // P1 的回合开始
        Ok(CountOnBoard(ctx, 0, "Shock Trooper") == 0 && CountOnBoard(ctx, 1, "Shock Trooper") == 0 && GenRows == 0 && EnchCount(ps0.Warlord, Am51Token) == 1,
           "AM51.enemyTurnStart.noSummonForOwner",
           "p0=" + CountOnBoard(ctx, 0, "Shock Trooper") + " p1=" + CountOnBoard(ctx, 1, "Shock Trooper") + " enc=" + EnchCount(ps0.Warlord, Am51Token) + " " + Cnt());

        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);        // P0 的回合开始：应部署 1 个 Shock Trooper
        var st = FirstOnBoard(ctx, 0, "Shock Trooper");
        Ok(CountOnBoard(ctx, 0, "Shock Trooper") == 1 && CountOnBoard(ctx, 1, "Shock Trooper") == 0 && GenRows == 1 && EnchCount(ps0.Warlord, Am51Token) == 1,
           "AM51.nextOwnTurnStart.deploysOneShockTrooper",
           "p0=" + CountOnBoard(ctx, 0, "Shock Trooper") + " p1=" + CountOnBoard(ctx, 1, "Shock Trooper") + " enc=" + EnchCount(ps0.Warlord, Am51Token) + " " + Cnt());
        Ok(st != null && st.Card != null && st.Card.Id == "AM5" && st.IsAlive && !st.IsRemnant, "AM51.summonedTrooper.isRealAM5ShockTrooper.aliveOnP0Board",
           st == null ? "none" : "id=" + st.Card.Id + " name=" + st.Name + " hp=" + st.Health + " atk=" + st.Attack);

        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);        // P1 第二次回合开始：不再多
        Ok(CountOnBoard(ctx, 0, "Shock Trooper") == 1 && CountOnBoard(ctx, 1, "Shock Trooper") == 0 && GenRows == 1, "AM51.secondEnemyTurnStart.noExtraSummon",
           "p0=" + CountOnBoard(ctx, 0, "Shock Trooper") + " p1=" + CountOnBoard(ctx, 1, "Shock Trooper") + " " + Cnt());

        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);        // P0 第二次回合开始：永久模板 → 再 +1
        Ok(CountOnBoard(ctx, 0, "Shock Trooper") == 2 && CountOnBoard(ctx, 1, "Shock Trooper") == 0 && GenRows == 2 && EnchCount(ps0.Warlord, Am51Token) == 1 && EffCount(ps0.Warlord, Am51Token, 12) == 1,
           "AM51.secondOwnTurnStart.deploysAgain.templatePermanent",
           "p0=" + CountOnBoard(ctx, 0, "Shock Trooper") + " p1=" + CountOnBoard(ctx, 1, "Shock Trooper") + " enc=" + EnchCount(ps0.Warlord, Am51Token) + " eff12=" + EffCount(ps0.Warlord, Am51Token, 12) + " " + Cnt());
    }

    static void SectionAm51Negative(List<CardDef> pool)
    {
        // 对照：没打 AM51 ⇒ 跨 3 个回合双方都 0 个 Shock Trooper，派发口 0 行。
        ResetCounters();
        {
            var ctx = NewCtx(pool, 47802);
            RuleCore.BeginTurn(ctx);
            RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);
            RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);
            RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);
            int a = CountOnBoard(ctx, 0, "Shock Trooper"), b = CountOnBoard(ctx, 1, "Shock Trooper");
            Ok(a == 0 && b == 0 && GenRows == 0 && SbExec == 0, "AM51.control.noTemplate.noSummonAcrossTurns", "p0=" + a + " p1=" + b + " " + Cnt());
        }
        // 反例：模板挂在**敌方**督军 ⇒ 我方回合开始不派发（trigger31 只认当前行动方自己的卡）。
        ResetCounters();
        {
            var ctx = NewCtx(pool, 47803);
            string why;
            bool att = AttachTemplate(ctx, 1, Am51Token, out why);
            RuleCore.BeginTurn(ctx);                           // P0 回合开始
            bool mineTurnNo = CountOnBoard(ctx, 0, "Shock Trooper") == 0 && CountOnBoard(ctx, 1, "Shock Trooper") == 0 && GenRows == 0;
            Ok(att && mineTurnNo && EnchCount(ctx.Players[1].Warlord, Am51Token) == 1, "AM51.opponentWarlordCarrier.notFiredOnMyTurnStart",
               "attached=" + att + " why=" + why + " p0=" + CountOnBoard(ctx, 0, "Shock Trooper") + " p1=" + CountOnBoard(ctx, 1, "Shock Trooper") + " " + Cnt());
            RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);    // P1 自己的回合开始：应为 P1 召 1 个
            Ok(CountOnBoard(ctx, 1, "Shock Trooper") == 1 && CountOnBoard(ctx, 0, "Shock Trooper") == 0 && GenRows == 1, "AM51.manualEnemyCarrier.firedOnItsOwnTurnStart.forP1",
               "p0=" + CountOnBoard(ctx, 0, "Shock Trooper") + " p1=" + CountOnBoard(ctx, 1, "Shock Trooper") + " " + Cnt());
        }
    }

    // ------------------------------------------------------------------ BL75
    static void SectionBl75(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = NewCtx(pool, 47810);
        var card = Get(pool, "BL75");
        RuleCore.BeginTurn(ctx);                               // Turn 1 / P0
        var ps0 = ctx.Players[0];
        if (card == null) { Ok(false, "BL75.play.w5Owned.attachedToOwnWarlord", "BL75 missing"); return; }
        var inst = ctx.NewInstance(card); ps0.Hand.Add(inst);
        // 首跑 478 实证：夹具漏垫能量，PlayCard 返 code=2（付不起费）⇒ W5 根本没走到。补齐与 paid 期望同源的 10 点能量。
        ps0.Energy = 10; ps0.MaxEnergy = Mathf.Max(ps0.MaxEnergy, 10);
        int idx = ps0.Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, null); RuleCore.PumpActionQueues(ctx);
        var hero0 = ps0.Warlord;
        bool paid = code == RuleCodes.OK && ps0.Energy == 10 - card.Cost && !ps0.Hand.Contains(inst);
        bool attached = EnchCount(hero0, Bl75Token) == 1 && EffCount(hero0, Bl75Token, 12) == 1 && !UntilFlag(hero0, Bl75Token, 12);
        bool legacy0 = PersistentCount(ctx, 0, null) == 0;
        Ok(paid && SbExec == 1 && OldStructuredZero() && attached && legacy0, "BL75.play.w5Owned.attachedToOwnWarlord.notLegacy",
           "code=" + code + " paid=" + paid + " enc=" + EnchCount(hero0, Bl75Token) + " eff12=" + EffCount(hero0, Bl75Token, 12) + " oldPersistent0=" + legacy0 + " " + Cnt());

        bool placed; int slot;
        var enemy = DeployTroop(ctx, 1, "B478_ENEMY_TROOP", "Enemy Troop", out placed, out slot);
        bool vuln = enemy != null && enemy.Has("vulnerable");
        int kv = enemy != null ? enemy.KwValue("vulnerable") : -1;
        Ok(placed && enemy != null && vuln && kv == 1 && GenRows == 1 && !hero0.Has("vulnerable"), "BL75.enemyTroopDeployed.gainsVulnerable1",
           "placed=" + placed + " slot=" + slot + " vuln=" + vuln + " kw=" + kv + " heroVuln=" + (hero0 != null && hero0.Has("vulnerable")) + " " + Cnt());

        bool placed2; int slot2;
        var own = DeployTroop(ctx, 0, "B478_OWN_TROOP", "Own Troop", out placed2, out slot2);
        Ok(placed2 && own != null && !own.Has("vulnerable") && GenRows == 1 && enemy != null && enemy.Has("vulnerable"), "BL75.friendlyTroopDeployed.noVulnerable.gateActingEnemyOnly",
           "placed=" + placed2 + " ownVuln=" + (own != null && own.Has("vulnerable")) + " enemyStillVuln=" + (enemy != null && enemy.Has("vulnerable")) + " " + Cnt());

        // 对照：没打 BL75 ⇒ 部署敌方部队不得 Vulnerable，派发口 0 行。
        ResetCounters();
        {
            var c2 = NewCtx(pool, 47811);
            RuleCore.BeginTurn(c2);
            bool pl; int sl;
            var en2 = DeployTroop(c2, 1, "B478_ENEMY_TROOP", "Enemy Troop", out pl, out sl);
            bool v2 = en2 != null && en2.Has("vulnerable");
            Ok(pl && en2 != null && !v2 && GenRows == 0 && SbExec == 0, "BL75.control.noTemplate.enemyDeploy.noVulnerable", "placed=" + pl + " vuln=" + v2 + " " + Cnt());
        }
    }

    // ------------------------------------------------------------------ TAU42（会话479 T4 放回：行为级正反例，不再要求旧 PersistentEffects/旧日志）
    static void SectionTau42(List<CardDef> pool)
    {
        ResetCounters();
        var ctx = NewCtx(pool, 47820);
        RuleCore.BeginTurn(ctx);
        var ps0 = ctx.Players[0];
        var card = Get(pool, "TAU42");
        if (card == null) { Ok(false, "TAU42.realPlay.realDroneShielded.gateFriendlyDroneOnly", "TAU42 missing in pool"); return; }
        var inst = ctx.NewInstance(card); ps0.Hand.Add(inst);
        ps0.Energy = 10; ps0.MaxEnergy = Mathf.Max(ps0.MaxEnergy, 10);
        int idx = ps0.Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, -1, null); RuleCore.PumpActionQueues(ctx);
        var hero0 = ps0.Warlord;
        bool paid = code == RuleCodes.OK && ps0.Energy == 10 - card.Cost && !ps0.Hand.Contains(inst);
        bool attached = EnchCount(hero0, Tau42Token) == 1 && EffCount(hero0, Tau42Token, 12) == 1 && !UntilFlag(hero0, Tau42Token, 12);
        int legacyReg = PersistentCount(ctx, 0, null);
        int w5 = SbExec;

        // 正例：真部署己方 Drone（TAU6 Gun Drone，engine keyword=30）→ trigger190 过闸 → ca30 ta80 addTrait shield 发给这只新 Drone。
        var droneDef = Get(pool, "TAU6");
        bool placedD = false; int slotD = -1;
        if (droneDef != null) placedD = RuleCore.DeployFree(ctx, 0, ctx.NewInstance(droneDef), out slotD);
        RuleCore.PumpActionQueues(ctx);
        var ownDrone = placedD && slotD >= 0 && slotD < ps0.Board.Length ? ps0.Board[slotD] : null;
        bool ownOk = ownDrone != null && ownDrone.Card != null && ownDrone.Card.Id == "TAU6";
        bool ownShield = ownOk && ownDrone.HasShield && ownDrone.Has("shield") && ownDrone.KwValue("shield") == 0;
        int rowsAfterPos = GenRows;

        // 反例①：己方非 Drone（TAU5 Fire Warrior，keyword=5 Infantry）→ acting keywordFilter30 不满足 → 不得。
        var nonDef = Get(pool, "TAU5");
        bool placedN = false; int slotN = -1;
        if (nonDef != null) placedN = RuleCore.DeployFree(ctx, 0, ctx.NewInstance(nonDef), out slotN);
        RuleCore.PumpActionQueues(ctx);
        var nonDrone = placedN && slotN >= 0 && slotN < ps0.Board.Length ? ps0.Board[slotN] : null;
        bool nonOk = placedN && nonDrone != null && nonDrone.Card != null && nonDrone.Card.Id == "TAU5" && !nonDrone.HasShield && !nonDrone.Has("shield");
        int rowsAfterNon = GenRows;

        // 反例②：敌方 Drone（TAU8 Missile Drone，keyword=30，但属 P1）→ acting friendlyUnits 不满足 → 不得。
        var enDef = Get(pool, "TAU8");
        bool placedE = false; int slotE = -1;
        if (enDef != null) placedE = RuleCore.DeployFree(ctx, 1, ctx.NewInstance(enDef), out slotE);
        RuleCore.PumpActionQueues(ctx);
        var enDrone = placedE && slotE >= 0 && slotE < ctx.Players[1].Board.Length ? ctx.Players[1].Board[slotE] : null;
        bool enOk = placedE && enDrone != null && enDrone.Card != null && enDrone.Card.Id == "TAU8" && !enDrone.HasShield && !enDrone.Has("shield");
        int rowsAfterEn = GenRows;

        bool ok = paid && attached && legacyReg == 0 && w5 == 1 && ownOk && ownShield && rowsAfterPos == 1
               && nonOk && rowsAfterNon == 1 && enOk && rowsAfterEn == 1 && hero0 != null && !hero0.HasShield;
        Ok(ok, "TAU42.realPlay.realDroneShielded.existsValue0.nonDroneAndEnemyDroneNot",
           "code=" + code + " paid=" + paid + " attached=" + attached + " enc=" + EnchCount(hero0, Tau42Token) + " legacyPersistent=" + legacyReg
           + " | ownDrone(id=" + (ownDrone != null && ownDrone.Card != null ? ownDrone.Card.Id : "null") + ",hasShield=" + (ownDrone != null && ownDrone.HasShield)
           + ",has=" + (ownDrone != null && ownDrone.Has("shield")) + ",kw=" + (ownDrone != null ? ownDrone.KwValue("shield") : -1) + ") rows=" + rowsAfterPos
           + " | ownNonDrone(ok=" + nonOk + ",has=" + (nonDrone != null && nonDrone.Has("shield")) + ") rows=" + rowsAfterNon
           + " | enemyDrone(ok=" + enOk + ",has=" + (enDrone != null && enDrone.Has("shield")) + ") rows=" + rowsAfterEn
           + " | heroShield=" + (hero0 != null && hero0.HasShield) + " " + Cnt());
    }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            if (pool == null || pool.Count == 0) { Ok(false, "host.pool.missing"); return; }
            ResetCounters();
            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { SectionAm51Positive(pool); }, "AM51_POS");
            Try(delegate { SectionAm51Negative(pool); }, "AM51_NEG");
            Try(delegate { SectionBl75(pool); }, "BL75");
            Try(delegate { SectionTau42(pool); }, "TAU42");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetCounters();
            Gap = 0;
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }
}
