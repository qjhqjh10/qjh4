// B477_SpecialBuff_Assert.cs — 会话477 · B04 W5「buffType 12 enchantment 附魔挂接」Editor 断言
//   （会话478 · W5-R2 订正：由「全回滚守卫」改为「已接管行 + 未接管行」混合守卫）
//
// 历史：首提 ab130014 白名单10行；全量 17345/17349（4红）→ 追补2 d15d8b67 清空白名单（10行全回退旧路，本文件当时是纯回滚守卫 17/0）。
// 现行（会话478）：`StructuredAbility_SpecialBuff._structuredSpecialBuffRows` 放回 **AM51、BL75** 2 行，由新文件
//   `Core/EnchantmentExecutor_B478.cs` 的通用非环境模板事件派发口（trigger31 TurnStartPlayer / trigger190 OtherUnitSummoned）
//   喂模板行；其余 8 行（含 TAU42）仍不在白名单、走旧文本路。
// 本文件只做「所有权 + 单挂 + 旧路仍在」守卫；AM51/BL75 的整局行为正反例 → `Editor/B478_SpecialBuffR2_Assert.cs`。
//   DATA：白名单恰为 Released 顺序；Released 2 行 owned/autoAll/body 全 true 且模板 token 对；StillLegacy 8 行全 false、查不到模板行；W5 计数 0。
//   RELEASE：TAU42 真 PlayCard 仍旧文本 deploy 常驻（W5/旧结构化计数全 0）；AM51 / BL75 真 PlayCard → W5 恰执行 1 次、模板挂到己方督军恰 1 条、旧 PersistentEffects 0 条（证明单 owner、未双挂、未回落）。
// 本代理只跑 Roslyn（运行时/编辑器 0 error）与 Python 自检，**未自行 Unity 实跑**；静态预期见文件末 TOTAL 行。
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

    // 会话478 · W5-R2 现行白名单（产品 `_structuredSpecialBuffRows` 必须恰为这两行、同顺序）。
    static readonly string[] Released = { "AM51", "BL75" };
    static readonly string[] ReleasedTemplates = { "44761bc257d1f1243ac5f6058459ede6", "b15f2dbd58f65b5468f4e0e483cf500a" };
    // 仍未放回 8 行（保持旧文本路；⛔ 别把 TAU42 加进来 —— 旧 RuleEngineTest 三条断言抓旧常驻登记/日志，纯模板路必红，见 notes §TAU42）。
    static readonly string[] StillLegacy = { "TAU42", "DA55", "EC51", "EC38", "GOF106", "GOF71", "UM44", "UM113" };
    const int OriginalTen = 10;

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
        RuleCore.ResetGenericTemplateDispatchForTest();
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
    static bool OldStructuredZero() { return TraitExec == 0 && TimedExec == 0 && ScbExec == 0 && CostExec == 0 && DhExec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }
    static bool W5SilentAndOldStructuredZero() { return SbExec == 0 && OldStructuredZero(); }
    static string Counters() { return "w5sb=" + SbExec + " trait=" + TraitExec + " timed=" + TimedExec + " scb=" + ScbExec + " cost=" + CostExec + " dh=" + DhExec + " pilot=" + PilotExec + " draw=" + DrawExec + " tg=" + TgExec; }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        Ok(!string.IsNullOrEmpty(originalTruth), "DATA.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
        int n = RuleCore.StructuredSpecialBuffCountForTest; var ids = RuleCore.StructuredSpecialBuffIdsForTest();
        bool same = ids != null && n == Released.Length && ids.Length == Released.Length;
        if (same) for (int i = 0; i < Released.Length; i++) if (ids[i] != Released[i]) same = false;
        Ok(same, "DATA.whitelist.exactlyReleasedRows", "count=" + n + " ids=" + (ids == null ? "null" : string.Join(",", ids)));
        Ok(Released.Length == 2 && StillLegacy.Length == 8 && Released.Length + StillLegacy.Length == OriginalTen, "DATA.partition.2released.8legacy.equals10", "released=" + Released.Length + " legacy=" + StillLegacy.Length);
        for (int i = 0; i < Released.Length; i++)
        {
            string id = Released[i]; var card = Get(pool, id);
            bool owned = card != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(card);
            bool auto = card != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(card, null);
            bool body = card != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(card, null);
            string token = RuleCore.StructuredSpecialBuffTemplateIdForTest(id);
            bool ok = card != null && owned && auto && body && token == ReleasedTemplates[i] && SbExec == 0;
            Ok(ok, "DATA." + id + ".released.owned.autoAll.body.template", "card=" + (card != null) + " owned=" + owned + " autoAll=" + auto + " body=" + body + " templateLookup=" + (token ?? "null"));
        }
        foreach (var id in StillLegacy)
        {
            var card = Get(pool, id);
            bool owned = card != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(card);
            bool auto = card != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(card, null);
            bool body = card != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(card, null);
            string token = RuleCore.StructuredSpecialBuffTemplateIdForTest(id);
            bool ok = card != null && !owned && !auto && !body && token == null && SbExec == 0;
            Ok(ok, "DATA." + id + ".notOwnedStillLegacy", "card=" + (card != null) + " owned=" + owned + " autoAll=" + auto + " body=" + body + " templateLookup=" + (token ?? "null"));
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
        // TAU42 Experimental Drones：仍未放回 ⇒ 旧文本常驻登记（deploy 触发，部署 Drone 时筛 Drone 给 Shield），不是 W5 模板。
        ResetCounters();
        {
            var ctx = Ctx(pool, 1702); var ps = ctx.Players[0]; var card = Get(pool, "TAU42");
            var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
            bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
            int reg = PersistentCount(ctx, 0, "deploy");
            bool ok = paid && reg > 0 && W5SilentAndOldStructuredZero();
            Ok(ok, "RELEASE.TAU42.realPlay.oldTextDeployPersistentRegistered.w5Zero", "code=" + code + " paid=" + paid + " persistent[owner0,deploy]=" + reg + " " + Counters());
        }
    }

    static void ReleaseOwned(List<CardDef> pool)
    {
        // AM51 / BL75：已放回 ⇒ W5 独自结算正文（挂模板到己方督军 1 条），旧文本常驻不再登记（不双挂、不半接管）。
        for (int k = 0; k < Released.Length; k++)
        {
            string id = Released[k]; string token = ReleasedTemplates[k];
            ResetCounters();
            var ctx = Ctx(pool, 1710 + k); var ps = ctx.Players[0]; var card = Get(pool, id);
            if (card == null) { Ok(false, "RELEASE." + id + ".realPlay.w5Owned.singleAttach.oldPersistentZero", "card missing in pool"); continue; }
            var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
            bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
            var hero = ps.Warlord;
            var hi = hero != null ? hero.Instance : null;
            int enc = hi != null && hi.ActiveEnchantments != null ? hi.ActiveEnchantments.Count : -1;
            int eff = hi != null && hi.ActiveEffects != null ? hi.ActiveEffects.Count : -1;
            bool tmpl = enc == 1 && hi.ActiveEnchantments[0] != null && hi.ActiveEnchantments[0].Card != null && hi.ActiveEnchantments[0].Card.Id == token;
            bool untilFlagFalse = eff == 1 && hi.ActiveEffects[0] != null && !hi.ActiveEffects[0].UntilEndOfTurn && hi.ActiveEffects[0].BuffType == 12;
            int legacyReg = PersistentCount(ctx, 0, null);
            bool ok = paid && SbExec == 1 && OldStructuredZero() && tmpl && untilFlagFalse && legacyReg == 0;
            Ok(ok, "RELEASE." + id + ".realPlay.w5Owned.singleAttach.oldPersistentZero", "code=" + code + " paid=" + paid + " enc=" + enc + " eff=" + eff + " tmpl=" + tmpl + " untilFalse=" + untilFlagFalse + " oldPersistent[owner0]=" + legacyReg + " used=" + ctx.EnchantmentsUsed + " " + Counters());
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
            Try(delegate { ReleaseLegacy(pool); }, "RELEASE_LEGACY");
            Try(delegate { ReleaseOwned(pool); }, "RELEASE_OWNED");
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
