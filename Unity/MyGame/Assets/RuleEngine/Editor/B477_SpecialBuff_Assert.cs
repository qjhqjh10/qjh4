// B477_SpecialBuff_Assert.cs — 会话477 · B04 W5「buffType 12 enchantment 附魔挂接」Editor 断言（追补2：全量回归回滚隔离版）
//
// 首提 ab130014 曾白名单10行并断言挂接状态；全量 RuleEngineTest 17345/17349（4红）证明 W5 只 Attach 模板会截断旧文本常驻效果：
//   · TAU42 Experimental Drones：旧路登记 deploy 常驻、部署 Drone 时触发筛 Drone（registered/fired/granted 三断言）；
//   · AM51 Cadia Stands：旧路登记回合开始常驻，每自己回合开始部署 1 个 Shock Trooper。
// 追补2 把 `_structuredSpecialBuffRows` 清空（执行体休眠，恢复全部旧路）。本断言改为**回滚守卫**：
//   DATA：白名单0；原审计10行逐行不再被 W5 owns / autoAll / body 认领、模板查询返回 null、W5计数0。
//   RELEASE：AM51 / TAU42 真 RuleCore.PlayCard 走回旧文本常驻路径（PersistentEffects 非空且归属打牌方），W5计数仍0。
// 本代理只跑 Roslyn（运行时/编辑器0 error）与 Python 自检，**未自行 Unity 实跑**；预期 `[B477SB] TOTAL pass=17 fail=0 gap=0`。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B477_SpecialBuff_Assert
{
    const string Tag = "[B477SB]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }

    // ab130014 原审计表（仅作回滚守卫名单，不再放进 owner 白名单）。
    static readonly string[] RolledBack10 = { "AM51", "BL75", "DA55", "EC51", "EC38", "GOF106", "GOF71", "TAU42", "UM44", "UM113" };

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
        var d0 = new List<CardDef> { new CardDef("B477SB_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B477SB_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B477SB_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
        }
        ctx.Active = 0;
        return ctx;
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
    }
    static int SbExec { get { return RuleCore.StructuredSpecialBuffExecutionsForTest; } }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static bool W5SilentAndOldStructuredZero() { return SbExec == 0 && TraitExec == 0 && TimedExec == 0 && ScbExec == 0 && CostExec == 0 && DhExec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        Ok(!string.IsNullOrEmpty(originalTruth), "DATA.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
        int n = RuleCore.StructuredSpecialBuffCountForTest; var ids = RuleCore.StructuredSpecialBuffIdsForTest();
        Ok(n == 0 && ids != null && ids.Length == 0, "DATA.whitelist.quarantined.empty", "count=" + n + " idsLen=" + (ids == null ? -1 : ids.Length));
        Ok(RolledBack10.Length == 10 && SbExec == 0, "DATA.rolledBack.list10.and.w5counterZero", "n=" + RolledBack10.Length + " w5sb=" + SbExec);
        foreach (var id in RolledBack10)
        {
            var card = Get(pool, id);
            bool owned = card != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(card);
            bool auto = card != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(card, null);
            bool body = card != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(card, null);
            string token = RuleCore.StructuredSpecialBuffTemplateIdForTest(id);
            bool ok = card != null && !owned && !auto && !body && token == null && SbExec == 0;
            Ok(ok, "DATA." + id + ".notOwnedAfterRollback", "card=" + (card != null) + " owned=" + owned + " autoAll=" + auto + " body=" + body + " templateLookup=" + (token ?? "null"));
        }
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

    static void ReleaseLegacy(List<CardDef> pool)
    {
        // AM51 Cadia Stands：旧文本常驻登记（For the rest of this battle, at the start of your turn, deploy a Shock Trooper），不是 W5 模板。
        ResetCounters();
        {
            var ctx = Ctx(pool, 1701); var ps = ctx.Players[0]; var card = Get(pool, "AM51");
            var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
            bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
            int reg = PersistentCount(ctx, 0, null);
            bool ok = paid && reg > 0 && W5SilentAndOldStructuredZero();
            Ok(ok, "RELEASE.AM51.realPlay.oldTextPersistentRegistered.w5Zero", "code=" + code + " paid=" + paid + " persistent[owner0]=" + reg + " w5sb=" + SbExec + " trait=" + TraitExec + " timed=" + TimedExec + " scb=" + ScbExec + " cost=" + CostExec + " dh=" + DhExec + " pilot=" + PilotExec + " draw=" + DrawExec + " tg=" + TgExec);
        }
        // TAU42 Experimental Drones：旧文本常驻登记（deploy 触发，部署 Drone 时筛 Drone 给 Shield），不是 W5 模板。
        ResetCounters();
        {
            var ctx = Ctx(pool, 1702); var ps = ctx.Players[0]; var card = Get(pool, "TAU42");
            var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
            bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
            int reg = PersistentCount(ctx, 0, "deploy");
            bool ok = paid && reg > 0 && W5SilentAndOldStructuredZero();
            Ok(ok, "RELEASE.TAU42.realPlay.oldTextDeployPersistentRegistered.w5Zero", "code=" + code + " paid=" + paid + " persistent[owner0,deploy]=" + reg + " w5sb=" + SbExec + " trait=" + TraitExec + " timed=" + TimedExec + " scb=" + ScbExec + " cost=" + CostExec + " dh=" + DhExec + " pilot=" + PilotExec + " draw=" + DrawExec + " tg=" + TgExec);
        }
    }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        string originalTruth = null;
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth))
            {
                Ok(false, "host.data.missing", "pool=" + (pool == null ? -1 : pool.Count) + " truthLen=" + (originalTruth == null ? -1 : originalTruth.Length));
                return;
            }
            ResetCounters();
            Try(delegate { SectionData(pool, originalTruth); }, "DATA");
            Try(delegate { ReleaseLegacy(pool); }, "RELEASE");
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
