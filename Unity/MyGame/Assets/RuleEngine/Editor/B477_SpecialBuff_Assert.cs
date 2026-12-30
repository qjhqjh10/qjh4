// B477_SpecialBuff_Assert.cs — 会话477 · B04 W5「buffType 12 enchantment 附魔挂接」Editor 断言
//   （会话478 · W5-R2 订正：由「全回滚守卫」改为「已接管行 + 未接管行」混合守卫）
//
// 历史：首提 ab130014 白名单10行；全量 17345/17349（4红）→ 追补2 d15d8b67 清空白名单（10行全回退旧路，本文件当时是纯回滚守卫 17/0）。
// 现行（会话478 W5-R2 + 会话479 T4 裁定 + 会话479 T6 + 会话479 T7）：`StructuredAbility_SpecialBuff._structuredSpecialBuffRows` 放回 **AM51、BL75、TAU42、GOF71、UM44、DA55** 6 行，由 `Core/EnchantmentExecutor_B478.cs`（含同族 `EnchantmentExecutor_B478R4.cs`）的通用非环境附魔模板事件派发口（trigger31 TurnStartPlayer / trigger190 OtherUnitSummoned / trigger10 OtherCardPlayed / trigger90 OtherUnitDeath）
//   喂模板行；其余 4 行（EC51/EC38/GOF106/UM113）仍不在白名单、走旧文本路。
//   ⚠️ 会话479 T4：主对话裁定旧 TAU42 断言以 PersistentEffects/旧日志串判定属实现耦合 ⇒ TAU42 从 StillLegacy 移入 Released；
//      本文件不再要求「TAU42 真打仍登记旧 deploy 常驻」，改为与 AM51/BL75 同一把「W5 单挂模板、旧常驻 0」守卫；行为正反例 → `Editor/B479_TAU42_Assert.cs`（并见 B478 的 TAU42 段）。
//   🆕 会话479 T6：GOF71 / UM44 移入 Released（trigger10 由 B478 Play 口派发；行为正反例 → `Editor/B479_SpecialBuffR3_Assert.cs`）。
//   🆕 会话479 T7：DA55 移入 Released（trigger90 由 B478R4 Die 口派发；外层永久 until 期望 false；行为正反例 → `Editor/B479_SpecialBuffR4_Assert.cs`）。
//      原 AM51/BL75/TAU42 的 RELEASE 循环体与断言逐字保留（上界=前 3 行）；GOF71/UM44/DA55 另起同一段守卫：外层 truth untilEndOfTurn 逐行期望（GOF71 true；UM44/DA55 false）。
// 本文件只做「所有权 + 单挂 + 旧路仍在」守卫；AM51/BL75 的整局行为正反例 → `Editor/B478_SpecialBuffR2_Assert.cs`。
//   DATA：白名单恰为 Released 顺序；Released 6 行 owned/autoAll/body 全 true 且模板 token 对；StillLegacy 4 行全 false、查不到模板行；W5 计数 0。
//   RELEASE：AM51 / BL75 / TAU42 / GOF71 / UM44 / DA55 真 PlayCard → W5 恰执行 1 次、模板挂到己方督军恰 1 条（TAU42 为 bfd9797b… Experimental Drones；GOF71 为 91fed153… Krump da Gitz；UM44 为 3d012092… Armoured Support；DA55 为 41642ef5… Wages of Retribution）、旧 PersistentEffects 0 条（证明单 owner、未双挂、未回落）。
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

    // 会话479 · T7 现行白名单（产品 `_structuredSpecialBuffRows` 必须恰为这六行、同顺序）：AM51、BL75（会话478）+ TAU42（会话479 T4 裁定放回）+ GOF71、UM44（会话479 T6）+ DA55（会话479 T7）。
    static readonly string[] Released = { "AM51", "BL75", "TAU42", "GOF71", "UM44", "DA55" };
    static readonly string[] ReleasedTemplates = { "44761bc257d1f1243ac5f6058459ede6", "b15f2dbd58f65b5468f4e0e483cf500a", "bfd9797b5365aa0429914f12ec4d6df2", "91fed153a7ef8734b89b7892c67201ef", "3d012092ba60a2f49acbf766ab556600", "41642ef512a2dbf42889c51fff3a8aaa" };
    // 外层 buff.untilEndOfTurn 的期望位（与 Released 同序）：仅 GOF71 truth untilEndOfTurn=1（SpUntilEndOfTurn）；其余五行无时长位（永久外层附魔；DA55 truth buff.until* 五位全 0）。
    static readonly bool[] ReleasedUntilEnd = { false, false, false, true, false, false };
    // 仍未放回 4 行（保持旧文本路；TAU42 已按会话479 T4 移入 Released，GOF71/UM44 已按会话479 T6 移入 Released，DA55 已按会话479 T7 移入 Released）。
    static readonly string[] StillLegacy = { "EC51", "EC38", "GOF106", "UM113" };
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
        Ok(Released.Length == 6 && StillLegacy.Length == 4 && Released.Length + StillLegacy.Length == OriginalTen, "DATA.partition.6released.4legacy.equals10", "released=" + Released.Length + " legacy=" + StillLegacy.Length);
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

    static void ReleaseOwned(List<CardDef> pool)
    {
        // AM51 / BL75 / TAU42：已放回 ⇒ W5 独自结算正文（挂模板到己方督军 1 条），旧文本常驻不再登记（不双挂、不半接管）。
        // 会话479 T4：TAU42 按主对话裁定移到本循环；其「部署己方 Drone → 只给该 Drone shield 存在词值0 / 反例不给」的行为级断言在 B479_TAU42_Assert（旧测 TAU42 段已改调它）。
        // 会话479 · T6：原三行的循环体与断言逐字保留（循环上界 = 前 3 行）；GOF71 / UM44 在下面另起一段守卫。
        const int LegacyReleaseGuardCount = 3;
        for (int k = 0; k < LegacyReleaseGuardCount; k++)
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
        // 会话479 · T6 新放回两行 + T7 新放回一行：真 PlayCard → W5 恰执行 1 次、外层模板挂己方督军恰 1 条、旧文本常驻 0；
        // 与旧三行不同的期望 = 外层 buff.untilEndOfTurn 位按 truth 逐行取值（GOF71 truth untilEndOfTurn=1 → true；UM44 无该位 → false；DA55 truth until* 五位全 0 → false）。
        // 行为正反例（再真打下一张部队牌 / 真敌人死亡的真实结算）→ `Editor/B479_SpecialBuffR3_Assert.cs`（GOF71/UM44）· `Editor/B479_SpecialBuffR4_Assert.cs`（DA55）。
        for (int k = LegacyReleaseGuardCount; k < Released.Length; k++)
        {
            string id = Released[k]; string token = ReleasedTemplates[k];
            ResetCounters();
            var ctx = Ctx(pool, 1720 + k); var ps = ctx.Players[0]; var card = Get(pool, id);
            if (card == null) { Ok(false, "RELEASE." + id + ".realPlay.w5Owned.singleAttach.oldPersistentZero", "card missing in pool"); continue; }
            var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
            int code = RuleCore.PlayCard(ctx, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx);
            bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
            var hero = ps.Warlord;
            var hi = hero != null ? hero.Instance : null;
            int enc = hi != null && hi.ActiveEnchantments != null ? hi.ActiveEnchantments.Count : -1;
            int eff = hi != null && hi.ActiveEffects != null ? hi.ActiveEffects.Count : -1;
            bool tmpl = enc == 1 && hi.ActiveEnchantments[0] != null && hi.ActiveEnchantments[0].Card != null && hi.ActiveEnchantments[0].Card.Id == token;
            bool untilOk = eff == 1 && hi.ActiveEffects[0] != null && hi.ActiveEffects[0].BuffType == 12 && hi.ActiveEffects[0].UntilEndOfTurn == ReleasedUntilEnd[k];
            int legacyReg = PersistentCount(ctx, 0, null);
            bool ok = paid && SbExec == 1 && OldStructuredZero() && tmpl && untilOk && legacyReg == 0;
            Ok(ok, "RELEASE." + id + ".realPlay.w5Owned.singleAttach.oldPersistentZero", "code=" + code + " paid=" + paid + " enc=" + enc + " eff=" + eff + " tmpl=" + tmpl + " untilOk=" + untilOk + " expectUntilEnd=" + ReleasedUntilEnd[k] + " oldPersistent[owner0]=" + legacyReg + " used=" + ctx.EnchantmentsUsed + " " + Counters());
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
