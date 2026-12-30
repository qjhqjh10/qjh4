// B479_SpecialBuffR3_Assert.cs — 会话479 · T6 · W5 trigger10 OtherCardPlayed 两行行为级断言（GOF71 / UM44）
//
// 被测产品（只读，不改 truth/卡表/台账/旧断言）：
//   · Core/StructuredAbility_SpecialBuff.cs — 会话479 T6 白名单追加 GOF71 Krump da Gitz、UM44 Armoured Support；会话479 T7 再追加 DA55（现行 6 行：AM51/BL75/TAU42/GOF71/UM44/DA55）。
//   · Core/EnchantmentExecutor_B478.cs — 通用非环境附魔模板派发口新增 Play 分支 trigger10 OtherCardPlayed（既有 trigger31/190 行为不变；T7 另加 trigger90 Die）。
//   · Editor/B477_SpecialBuff_Assert.cs — 仅守卫同步：会话479 T6 时 Released 5 / StillLegacy 5；T7 后为 Released 6 / StillLegacy 4，GOF71 外层 untilEndOfTurn 期望仍 true。
//
// 原版/truth 判据（只读 d:/2/tools/decomp_full 与 cards_truth.json / enchantment_templates.json / cards_engine.json，本波实读）：
//   · trigger10 派发：`BattleManagerSupport__BroadcastCardPlayed.c` 对 allCardsInPlay(+0x470) 每张卡（不排除自己，由下一跳判）
//     → `CardScript__ResolveCardPlayed.c` → `RawCardScript__OnCardPlayedWithTarget.c:102-107`：只有 `param_3 != param_4`（不是刚打出的那张）
//     才 `TriggerAbilities(10, …)`；`RawCardScript__TriggerAbilities.c` 附魔尾块逐件 activeEnchantments(+0x110) →
//     `CardAbility__CanTriggerAbility.c`（acting/target/board 三闸）→ `AbilityLogic__PlayAbility.c`。
//   · GOF71 truth（外层卡 GOF71）：trigger0 · logic[0] chosenAbility30 / ta120 / buff{buffType12 enchantment m_PathID 1721673706669784449,
//     effectText "EffectKrump", untilEndOfTurn=1}。engine GOF71.enchantment = {at buffEffect,ab0,lg0,buffType12,trigger0,ta120,token 91fed153a7ef8734b89b7892c67201ef}。
//     模板 91fed153…（spellType0）：ability[0] trigger10 · actingCardCriteria{ta10,friendlyUnits1,includeMinions1}（己方部队，不限兵种/不限载具）
//     · logic[0] ca30 / ta80 / targetCriteria{ta80 only} · buff{buffType3 addTrait, trait460(front-defines "flank"), traitValue缺省0, until*五位全0}。
//     ⇒ 外层附魔因 untilEndOfTurn=1 在本回合结束被摘（原版 ClearEndOfTurnEffects 扫 activeEffects 的 +0x32）；在场期间每张己方真打出的部队本人
//       获得 flank（ta80 = 原版 GetTargets 的 actingCard 本人）。内层 buff 行没有 untilEndOfTurn：原版 PlayAbility ca30 由模板 buffEffect 克隆并
//       AddEffect 到目标单位的 activeEffects，+0x32=0、AddTraitSilently 落在该单位身上；回合末只摘督军身上外层，不波及其他单位。
//   · UM44 truth（外层卡 UM44）：trigger0 · logic[0] chosenAbility30 / targetCriteria{ta120,friendlyUnits1,includeMinions1,chosenArmy10,armyFilter1,
//     keywordFilter10,selectFromChooseResolution1} · buff{buffType12 enchantment m_PathID 396766327380317720, effectText "EffectArmouredSupport",
//     meleeAttackChange2(外层 buffType12 不消费), until*五位全0}。engine UM44.enchantment token 3d012092ba60a2f49acbf766ab556600。
//     模板 3d012092…（spellType0）：ability[0] trigger10 · actingCardCriteria{ta10,friendlyUnits1,includeMinions1,keywordFilter10(Vehicle)}
//     · logic[0] ca30 / ta80 / targetCriteria{ta80,friendlyUnits1,includeMinions1,chosenArmy10,armyFilter1,keywordFilter10,selectFromChooseResolution1}
//     · buff{buffType1 addStats, armourChange1, until*五位全0}。原版 ta80 建池即返回 actingCard（不进 36 格筛选），所以 targetCriteria 里的
//       chosenArmy/armyFilter/select 对 ta80 目标不生效；真正的闸在 acting：己方部队且 truth keyword=10 = Vehicle。只给刚打出的那张载具本人 Armour +1，永久。
//   · 时长对照：两张模板的内层行 untilEndOfTurn/untilPlayerTurnStart/untilEnemyTurnStart/untilFollowingPlayerTurnStart/untilNextAttack 全 0
//     （enchantment_templates.json abilityBuffs 实读）；GOF71 只有外层 buff.untilEndOfTurn=1。旧文本路 UM44 是自设计 deploy 常驻（还会惠及 DeployFree），
//     GOF71 也靠 PersistentEffects；白名单放回后 W5 单 owner 不再登记旧常驻（本断言读 ctx.PersistentEffects 真实为 0，⛔ 不在产品里伪造）。
//
// 真实入口（全部从生产口驱动，不直调 B478/B466/B115 执行器）：
//   PlayCard(GOF71/UM44 战术) → BroadcastWhen(Play) → PlayTacticBodyDeferred → … → W5 单挂外层模板到己方督军；
//   再 PlayCard(真实部队) → RuleCore.PlayCardCore 落位 → BroadcastWhen(Play) → BroadcastWhenCore:10255 → B478.RunGenericB478OnPlayOrDeploy(Play)
//   → RunGenericB478OtherCardPlayed → 过 EnvB466AbilityGate(acting truth) → RunEnvB466RunAbility → RunEnchantmentLogicRows ca30
//   → ResolveBuffOthersTargets ta80 → ApplyAbilityBuff（case3 addTrait / case1 addStats）。
//   测试用真实池卡：UM6 Primaris Intercessor（Infantry·truth keyword5·无正文白板）、BL2 Black Legionary（Infantry·keyword5·无正文白板）、
//   ASH61 Weapons Platform（Vehicle·truth keyword10·无正文白板）；AM51 Cadia Stands 只作「打出另一张战术牌」的负例（已放回 W5，不产生 trigger10 行）。
//
// 入口：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B479_SpecialBuffR3_Assert.Run -logFile <日志>
//   TAG `[B479SBR3]`。本文件不注册进 RuleEngineTest.Run（由主对话另行调度）；不替代 B477/B478/B479_TAU42/全量 RuleEngineTest 回归。
// 本代理只跑 Roslyn 类型检查 + Python 静态自检，**未运行 Unity/Editor/Player/游戏/原版客户端**；下文 pass 数为静态推算，以主对话实跑为准。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_SpecialBuffR3_Assert
{
    const string Tag = "[B479SBR3]";
    const string Gof71Token = "91fed153a7ef8734b89b7892c67201ef";
    const string Um44Token = "3d012092ba60a2f49acbf766ab556600";
    const string Am51Token = "44761bc257d1f1243ac5f6058459ede6";

    // 真实池白板单位（cards_truth.json keyword 实读：Infantry=5 / Vehicle=10；engine desc 空、keywords 空）。
    const string InfantryId = "UM6";      // Primaris Intercessor · Ultramarines · unit · cost2 atk2 hp3 armour0 · keyword5
    const string InfantryBId = "BL2";     // Black Legionary · BlackLegion · unit · cost2 atk3 hp2 armour0 · keyword5
    const string VehicleId = "ASH61";     // Weapons Platform · SaimHann · unit · cost2 atk0 hp3 armour0 · keyword10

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
    static int SbExec { get { return RuleCore.StructuredSpecialBuffExecutionsForTest; } }
    static int GenRows { get { return RuleCore.GenericTemplateRowsExecutedForTest; } }
    /// <summary>只重置本文件读取/干扰的两只诊断计数器（W5 战术正文次数 / B478 通用模板实际结算行数）；不碰其它 owner 的账。</summary>
    static void ResetMine()
    {
        RuleCore.ResetStructuredSpecialBuffForTest();
        RuleCore.ResetGenericTemplateDispatchForTest();
    }

    static CardDef Pad(int p, int i)
    {
        return new CardDef("B479R3_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0);
    }
    /// <summary>合成督军（与 B479_TAU42_Assert.NewCtx 同形：subtype "Warlord"）+ 真卡池；双方牌库各 6 张白板垫牌；Active=0。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B479R3_HERO0", "Hero0", "hero", "", null, "Ultramarines", 0, 3, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B479R3_HERO1", "Hero1", "hero", "", null, "Goff", 0, 3, 30, 0, null, subtype: "Warlord") };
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
    /// <summary>真开始 P0 回合（BeginTurn 全走生产口），再把双方能量抬够连打多张真卡（费用/扣能量仍由 PlayCard 真扣）。</summary>
    static BattleContext Ready(List<CardDef> pool, int seed, int energy)
    {
        var ctx = NewCtx(pool, seed);
        RuleCore.BeginTurn(ctx);
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            ps.Energy = energy; ps.MaxEnergy = energy;
        }
        return ctx;
    }
    static void Refill(BattleContext ctx, int energy)
    {
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            ps.Energy = energy; ps.MaxEnergy = energy;
        }
    }
    static int FirstFreeSlot(BattleContext ctx, int side)
    {
        var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++)
        {
            if (s == 4) continue;                 // 4 = 督军格（BoardSpec.WarlordSlot）
            if (b[s] == null) return s;
        }
        return -1;
    }
    static UnitState FindOnBoardByInstance(BattleContext ctx, int side, CardInstance inst)
    {
        var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++)
            if (b[s] != null && ReferenceEquals(b[s].Instance, inst)) return b[s];
        return null;
    }
    /// <summary>棋盘（含督军格）上当前带某关键词的单位数。</summary>
    static int CountTraitOnBoard(BattleContext ctx, int side, string kw)
    {
        int n = 0; var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++) if (b[s] != null && b[s].Has(kw)) n++;
        return n;
    }
    /// <summary>棋盘（含督军格）上当前 Armor&gt;0 或 Has("armour") 的单位数。</summary>
    static int CountArmouredOnBoard(BattleContext ctx, int side)
    {
        int n = 0; var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++) if (b[s] != null && (b[s].Armor > 0 || b[s].Has("armour"))) n++;
        return n;
    }

    /// <summary>真打出一张手牌单位（RuleCore.PlayCard 扣费 → 落位 → Play/Deploy 广播 → Pump）。返回按实例引用找的场上 UnitState。</summary>
    static UnitState PlayUnitFromHand(BattleContext ctx, int side, CardDef card, int slot, out bool paid, out int code)
    {
        paid = false; code = RuleCodes.ErrBadHand;
        if (ctx == null || card == null) return null;
        var ps = ctx.Players[side];
        var inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1;
        int beforeE = ps.Energy;
        code = RuleCore.PlayCard(ctx, side, idx, slot);
        RuleCore.PumpActionQueues(ctx);
        paid = code == RuleCodes.OK && ps.Energy == beforeE - card.Cost && !ps.Hand.Contains(inst);
        return FindOnBoardByInstance(ctx, side, inst);
    }
    /// <summary>真打出一张手牌战术（RuleCore.PlayCard 5 参 → PlayTactic；B477/B478 同入口）。返回 RuleCodes；读数用 out。</summary>
    static int PlayTacticCard(BattleContext ctx, int side, CardDef card, out CardInstance inst, out int energyBefore, out int energyAfter)
    {
        inst = null; energyBefore = -1; energyAfter = -1;
        if (ctx == null || card == null) return RuleCodes.ErrBadHand;
        var ps = ctx.Players[side];
        inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1;
        energyBefore = ps.Energy;
        int code = RuleCore.PlayCard(ctx, side, idx, -1, null);
        RuleCore.PumpActionQueues(ctx);
        energyAfter = ps.Energy;
        return code;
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
    /// <summary>把真模板手动挂到某个督军实例（只为负例「模板在敌方督军 / 无主棋子」造态；Enchantments.Attach 是唯一挂载口）。</summary>
    static bool AttachTemplate(BattleContext ctx, int side, string token, out string why)
    {
        why = "";
        var hero = ctx.Players[side].Warlord; var tmpl = ctx.FindEnchantmentTemplate(token);
        if (hero == null || hero.Instance == null) { why = "no hero"; return false; }
        if (tmpl == null) { why = "template not found: " + token; return false; }
        var eff = Enchantments.Attach(ctx, hero.Instance, tmpl, buffType: Enchantments.BuffTypeEnchantment, source: "B479R3", acting: null, trait: "");
        if (eff == null) { why = "Attach returned null"; return false; }
        return true;
    }
    static string UnitStateOf(string label, UnitState u)
    {
        if (u == null) return label + "=null";
        return label + "{id=" + (u.Card != null ? u.Card.Id : "?") + ",flank=" + u.Has("flank") + ",flankKw=" + u.KwValue("flank")
             + ",armour=" + u.Has("armour") + ",armourKw=" + u.KwValue("armour") + ",Armor=" + u.Armor + ",hp=" + u.Health + "}";
    }
    static string Cnt()
    {
        return "w5sb=" + SbExec + " b478rows=" + GenRows;
    }

    // ================================================================== DATA：真卡/真值/白名单/模板装载
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var gof = Get(pool, "GOF71"); var um = Get(pool, "UM44");
        Ok(gof != null && gof.Name == "Krump da Gitz" && gof.Cost == 2 && gof.SpellType == 0, "DATA.realPool.GOF71.KrumpDaGitz.cost2",
           gof == null ? "missing" : "name=" + gof.Name + " cost=" + gof.Cost + " spellType=" + gof.SpellType);
        Ok(um != null && um.Name == "Armoured Support" && um.Cost == 4 && um.SpellType == 0, "DATA.realPool.UM44.ArmouredSupport.cost4",
           um == null ? "missing" : "name=" + um.Name + " cost=" + um.Cost + " spellType=" + um.SpellType);
        var inf = Get(pool, InfantryId); var infB = Get(pool, InfantryBId); var veh = Get(pool, VehicleId);
        Ok(inf != null && inf.Name == "Primaris Intercessor" && inf.Cost == 2 && inf.IsUnit && inf.KeywordId == 5, "DATA.realPool.UM6.infantry.keyword5.cost2",
           inf == null ? "missing" : "name=" + inf.Name + " cost=" + inf.Cost + " keywordId=" + inf.KeywordId);
        Ok(infB != null && infB.Name == "Black Legionary" && infB.Cost == 2 && infB.IsUnit && infB.KeywordId == 5, "DATA.realPool.BL2.infantry.keyword5.cost2",
           infB == null ? "missing" : "name=" + infB.Name + " cost=" + infB.Cost + " keywordId=" + infB.KeywordId);
        Ok(veh != null && veh.Name == "Weapons Platform" && veh.Cost == 2 && veh.IsUnit && veh.KeywordId == 10, "DATA.realPool.ASH61.vehicle.keyword10.cost2",
           veh == null ? "missing" : "name=" + veh.Name + " cost=" + veh.Cost + " keywordId=" + veh.KeywordId);
        Ok(RuleCore.StructuredSpecialBuffCountForTest == 6, "DATA.whitelist.size6", "count=" + RuleCore.StructuredSpecialBuffCountForTest);
        string tg = RuleCore.StructuredSpecialBuffTemplateIdForTest("GOF71");
        string tu = RuleCore.StructuredSpecialBuffTemplateIdForTest("UM44");
        Ok(tg == Gof71Token && tu == Um44Token, "DATA.whitelist.GOF71.UM44.templateTokens", "GOF71=" + (tg ?? "null") + " UM44=" + (tu ?? "null"));
        bool og = gof != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(gof);
        bool ag = gof != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(gof, null);
        bool bg = gof != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(gof, null);
        Ok(gof != null && og && ag && bg, "DATA.whitelist.GOF71.w5Owned.autoAll.body", "owned=" + og + " autoAll=" + ag + " body=" + bg);
        bool ou = um != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(um);
        bool au = um != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(um, null);
        bool bu = um != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(um, null);
        Ok(um != null && ou && au && bu, "DATA.whitelist.UM44.w5Owned.autoAll.body", "owned=" + ou + " autoAll=" + au + " body=" + bu);
        var probe = NewCtx(pool, 47960);
        var tgm = probe.FindEnchantmentTemplate(Gof71Token); var tum = probe.FindEnchantmentTemplate(Um44Token);
        bool eg = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(tgm);
        bool eu = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(tum);
        Ok(tgm != null && tum != null && eg && eu && tgm.SpellType == 0 && tum.SpellType == 0, "DATA.dispatchEnabled.GOF71Template.UM44Template.nonEnv",
           "gofTmpl=" + (tgm != null) + " enabled=" + eg + " spell=" + (tgm != null ? tgm.SpellType : -99) + " umTmpl=" + (tum != null) + " enabled=" + eu + " spell=" + (tum != null ? tum.SpellType : -99));
        var rg = tgm != null ? tgm.TriggerAbilityRowsOf(10) : null;
        var ru = tum != null ? tum.TriggerAbilityRowsOf(10) : null;
        bool rgOk = rg != null && rg.Length == 1 && rg[0] != null && rg[0].Ab == 0 && rg[0].Ca == 30 && rg[0].Ta == 80 && rg[0].Trigger == 10;
        bool ruOk = ru != null && ru.Length == 1 && ru[0] != null && ru[0].Ab == 0 && ru[0].Ca == 30 && ru[0].Ta == 80 && ru[0].Trigger == 10;
        Ok(rgOk && ruOk, "DATA.runtimeTemplateRows.trigger10.ca30.ta80.ab0",
           "gofRows=" + (rg == null ? -1 : rg.Length) + " umRows=" + (ru == null ? -1 : ru.Length));
        Ok(!RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(null) && !RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(gof), "DATA.dispatchEnabled.rejects.null.and.poolCard", "");
    }

    // ================================================================== GOF71 · 正例 + 到期（全部真入口）
    static void SectionGof71RealPlay(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47961, 40);
        var ps0 = ctx.Players[0];
        var card = Get(pool, "GOF71"); var inf = Get(pool, InfantryId); var infB = Get(pool, InfantryBId); var veh = Get(pool, VehicleId);
        if (card == null || inf == null || infB == null || veh == null) { Ok(false, "GOF71.fixture.realCardsPresent", "missing real card"); return; }
        var hero0 = ps0.Warlord; var hero1 = ctx.Players[1].Warlord;

        // 先真打一张己方部队（早期单位，之后打载体也不得追溯给 Flank）。
        bool pEarly; int cEarly;
        var early = PlayUnitFromHand(ctx, 0, inf, FirstFreeSlot(ctx, 0), out pEarly, out cEarly);
        Ok(pEarly && early != null && early.Card != null && early.Card.Id == InfantryId && !early.Has("flank") && GenRows == 0 && SbExec == 0,
           "GOF71.earlyTroopBeforeCarrier.noFlank.noDispatch",
           "paid=" + pEarly + " code=" + cEarly + " slot=" + FirstFreeSlot(ctx, 0) + " " + UnitStateOf("early", early) + " " + Cnt());

        // 真打出载体 GOF71：W5 单 owner 挂外层模板到己方督军，untilEndOfTurn=true。
        CardInstance inst; int eb, ea;
        int code = PlayTacticCard(ctx, 0, card, out inst, out eb, out ea);
        bool paid = code == RuleCodes.OK && ea == eb - card.Cost && inst != null && !ps0.Hand.Contains(inst);
        Ok(paid && SbExec == 1 && GenRows == 0, "GOF71.realPlay.w5OwnsOnce.noImmediateTemplateRow",
           "code=" + code + " energy=" + eb + "->" + ea + " cost=" + card.Cost + " paid=" + paid + " " + Cnt());
        bool attached = EnchCount(hero0, Gof71Token) == 1 && EffCount(hero0, Gof71Token, 12) == 1 && UntilFlag(hero0, Gof71Token, 12) && EnchCount(hero1, Gof71Token) == 0;
        Ok(attached, "GOF71.realPlay.outerEnchantAttachedToOwnWarlord.untilEndOfTurnTrue",
           "enc0=" + EnchCount(hero0, Gof71Token) + " eff12=" + EffCount(hero0, Gof71Token, 12) + " until=" + UntilFlag(hero0, Gof71Token, 12) + " enc1=" + EnchCount(hero1, Gof71Token));
        int pe0 = PersistentCount(ctx, 0, null), pe1 = PersistentCount(ctx, 1, null);
        Ok(pe0 == 0 && pe1 == 0, "GOF71.realPlay.singleOwner.noLegacyPersistent", "persistent[owner0]=" + pe0 + " persistent[owner1]=" + pe1);
        Ok(early != null && !early.Has("flank") && CountTraitOnBoard(ctx, 0, "flank") == 0 && !hero0.Has("flank") && GenRows == 0,
           "GOF71.onPlay.noImmediateFlank.notRetroactive.notOnHero",
           UnitStateOf("early", early) + " flankOnP0Board=" + CountTraitOnBoard(ctx, 0, "flank") + " hero0Flank=" + (hero0 != null && hero0.Has("flank")) + " " + Cnt());

        // 下一张：己方真打出的部队 UM6 → 本人得 Flank（值0，存在词）；早期单位/督军不得；恰结算 1 行。
        bool p1; int c1; int s1 = FirstFreeSlot(ctx, 0);
        var u1 = PlayUnitFromHand(ctx, 0, inf, s1, out p1, out c1);
        bool f1 = u1 != null && u1.Has("flank") && u1.KwValue("flank") == 0;
        Ok(p1 && u1 != null && u1.Card != null && u1.Card.Id == InfantryId && f1 && early != null && !early.Has("flank") && hero0 != null && !hero0.Has("flank")
           && CountTraitOnBoard(ctx, 0, "flank") == 1 && GenRows == 1,
           "GOF71.ownTroopPlayed.afterCarrier.gainsFlank.existsValue0.onlyThatTroop",
           "paid=" + p1 + " code=" + c1 + " slot=" + s1 + " " + UnitStateOf("newTroop", u1) + " " + UnitStateOf("early", early) + " " + Cnt());

        // 再下一张：己方载具部队（ASH61 Vehicle）同样算 troops ⇒ 也得 Flank（GOF71 acting 不限兵种）；可重复、各只响 1 行。
        bool p2; int c2; int s2 = FirstFreeSlot(ctx, 0);
        var u2 = PlayUnitFromHand(ctx, 0, veh, s2, out p2, out c2);
        bool f2 = u2 != null && u2.Has("flank") && u2.KwValue("flank") == 0;
        Ok(p2 && u2 != null && u2.Card != null && u2.Card.Id == VehicleId && f2 && f1 && early != null && !early.Has("flank") && hero0 != null && !hero0.Has("flank")
           && CountTraitOnBoard(ctx, 0, "flank") == 2 && GenRows == 2,
           "GOF71.secondOwnTroopPlayed.vehicleTroopAlsoGainsFlank.repeatable.notAura",
           "paid=" + p2 + " code=" + c2 + " slot=" + s2 + " " + UnitStateOf("newVehicleTroop", u2) + " " + UnitStateOf("firstNew", u1) + " " + UnitStateOf("early", early) + " " + Cnt());

        // 回合末：外层 untilEndOfTurn 记录被既有 action61 摘掉；内层加在单位身上的 Flank 记录 until 位全 0 ⇒ 仍在单位身上。
        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);          // → P1 回合
        bool outerGone = EnchCount(hero0, Gof71Token) == 0 && EffCount(hero0, Gof71Token, 12) == 0 && UntilFlag(hero0, Gof71Token, 12) == false;
        Ok(outerGone, "GOF71.endOfTurn.outerUntilEndOfTurnEnchantRemovedFromOwnWarlord",
           "enc0=" + EnchCount(hero0, Gof71Token) + " eff12=" + EffCount(hero0, Gof71Token, 12) + " until=" + UntilFlag(hero0, Gof71Token, 12) + " " + Cnt());
        Ok(u1 != null && u1.Has("flank") && u2 != null && u2.Has("flank") && early != null && !early.Has("flank") && GenRows == 2,
           "GOF71.endOfTurn.innerTraitHasNoUntilFlag.unitKeepsFlank.notRemovedWithOuter",
           UnitStateOf("firstNew", u1) + " " + UnitStateOf("secondNew", u2) + " " + UnitStateOf("early", early) + " " + Cnt());

        // 下个己方回合（外层已不在）：再真打一张己方部队 → 不再得 Flank；旧两张仍在；派发 0 新行。
        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);          // → P0 回合
        Refill(ctx, 40);
        bool p3; int c3; int s3 = FirstFreeSlot(ctx, 0);
        var u3 = PlayUnitFromHand(ctx, 0, infB, s3, out p3, out c3);
        Ok(p3 && u3 != null && u3.Card != null && u3.Card.Id == InfantryBId && !u3.Has("flank") && u1 != null && u1.Has("flank") && u2 != null && u2.Has("flank")
           && early != null && !early.Has("flank") && EnchCount(hero0, Gof71Token) == 0 && GenRows == 2,
           "GOF71.nextOwnTurnAfterExpiry.newTroopNoFlank.oldKeep.noDispatch",
           "code=" + c3 + " slot=" + s3 + " active=" + ctx.Active + " " + UnitStateOf("nextTurnTroop", u3) + " " + UnitStateOf("firstNew", u1) + " " + UnitStateOf("secondNew", u2) + " " + Cnt());
    }

    // ================================================================== GOF71 · 反例
    static void SectionGof71Negatives(List<CardDef> pool)
    {
        // ① 没先打载体：真打己方部队 → 无 Flank、无派发、无旧常驻。
        ResetMine();
        {
            var ctx = Ready(pool, 47962, 40);
            bool paid; int code; int slot = FirstFreeSlot(ctx, 0);
            var u = PlayUnitFromHand(ctx, 0, Get(pool, InfantryId), slot, out paid, out code);
            Ok(paid && u != null && u.Card != null && u.Card.Id == InfantryId && !u.Has("flank") && GenRows == 0 && SbExec == 0
               && EnchCount(ctx.Players[0].Warlord, Gof71Token) == 0 && PersistentCount(ctx, 0, null) == 0,
               "GOF71.control.noCarrier.ownTroopNoFlank.noDispatch.noLegacy",
               "paid=" + paid + " code=" + code + " " + UnitStateOf("troop", u) + " " + Cnt() + " oldPersistent=" + PersistentCount(ctx, 0, null));
        }
        // ② acting 闸 friendlyUnits：模板挂在敌方督军（手动造态）→ 我方回合真打己方部队，它不是「载体方」的部队 ⇒ 不得、0 行。
        ResetMine();
        {
            var ctx = Ready(pool, 47963, 40);
            string why; bool att = AttachTemplate(ctx, 1, Gof71Token, out why);
            bool paid; int code; int slot = FirstFreeSlot(ctx, 0);
            var u = PlayUnitFromHand(ctx, 0, Get(pool, InfantryId), slot, out paid, out code);
            Ok(att && paid && u != null && u.Card != null && u.Card.Id == InfantryId && !u.Has("flank") && GenRows == 0 && SbExec == 0
               && EnchCount(ctx.Players[1].Warlord, Gof71Token) == 1 && CountTraitOnBoard(ctx, 0, "flank") == 0,
               "GOF71.carrierOnEnemyWarlord.myTroopPlayed.noFlank.gateFriendlyUnits",
               "att=" + att + " why=" + why + " paid=" + paid + " code=" + code + " " + UnitStateOf("myTroop", u) + " " + Cnt());
        }
        // ③ 条件不满足（非部队牌）：载体在场时真打另一张战术 AM51（不是 troop）⇒ 不进 trigger10、不给任何东西 Flank、0 行。
        ResetMine();
        {
            var ctx = Ready(pool, 47964, 40);
            var gof = Get(pool, "GOF71"); var am = Get(pool, "AM51");
            if (gof == null || am == null) { Ok(false, "GOF71.friendlyTacticAfterCarrier.fixture", "missing GOF71/AM51"); return; }
            CardInstance i1, i2; int eb1, ea1, eb2, ea2;
            int c1 = PlayTacticCard(ctx, 0, gof, out i1, out eb1, out ea1);
            int c2 = PlayTacticCard(ctx, 0, am, out i2, out eb2, out ea2);
            bool paid2 = c2 == RuleCodes.OK && ea2 == eb2 - am.Cost && i2 != null && !ctx.Players[0].Hand.Contains(i2);
            var hero0 = ctx.Players[0].Warlord;
            Ok(c1 == RuleCodes.OK && paid2 && EnchCount(hero0, Gof71Token) == 1 && EnchCount(hero0, Am51Token) == 1
               && GenRows == 0 && !hero0.Has("flank") && CountTraitOnBoard(ctx, 0, "flank") == 0,
               "GOF71.friendlyTacticPlayedAfterCarrier.notATroop.noTrigger.noFlank",
               "gofCode=" + c1 + " amCode=" + c2 + " amPaid=" + paid2 + " gofEnc=" + EnchCount(hero0, Gof71Token) + " amEnc=" + EnchCount(hero0, Am51Token)
               + " hero0Flank=" + (hero0 != null && hero0.Has("flank")) + " flankOnBoard=" + CountTraitOnBoard(ctx, 0, "flank") + " " + Cnt());
        }
    }

    // ================================================================== UM44 · 正例 + 跨回合永久 + 敌方载具反例（全部真入口）
    static void SectionUm44RealPlay(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47971, 40);
        var ps0 = ctx.Players[0];
        var card = Get(pool, "UM44"); var inf = Get(pool, InfantryId); var veh = Get(pool, VehicleId);
        if (card == null || inf == null || veh == null) { Ok(false, "UM44.fixture.realCardsPresent", "missing real card"); return; }
        var hero0 = ps0.Warlord; var hero1 = ctx.Players[1].Warlord;

        // 早期载具：先真打一张己方 Vehicle（ASH61）。之后才打 UM44 ⇒ 不追溯；它也不是「下一张被打出的牌」。
        bool pEarly; int cEarly; int se = FirstFreeSlot(ctx, 0);
        var early = PlayUnitFromHand(ctx, 0, veh, se, out pEarly, out cEarly);
        bool earlyClean = early != null && early.Card != null && early.Card.Id == VehicleId && early.Armor == 0 && !early.Has("armour") && early.KwValue("armour") == 0;
        Ok(pEarly && earlyClean && GenRows == 0 && SbExec == 0, "UM44.earlyVehicleBeforeCarrier.noArmour.noDispatch",
           "paid=" + pEarly + " code=" + cEarly + " slot=" + se + " " + UnitStateOf("earlyVehicle", early) + " " + Cnt());

        // 真打出载体 UM44：W5 单 owner 挂永久外层模板到己方督军（untilEndOfTurn=false）。
        CardInstance inst; int eb, ea;
        int code = PlayTacticCard(ctx, 0, card, out inst, out eb, out ea);
        bool paid = code == RuleCodes.OK && ea == eb - card.Cost && inst != null && !ps0.Hand.Contains(inst);
        Ok(paid && SbExec == 1 && GenRows == 0, "UM44.realPlay.w5OwnsOnce.noImmediateTemplateRow",
           "code=" + code + " energy=" + eb + "->" + ea + " cost=" + card.Cost + " paid=" + paid + " " + Cnt());
        bool attached = EnchCount(hero0, Um44Token) == 1 && EffCount(hero0, Um44Token, 12) == 1 && !UntilFlag(hero0, Um44Token, 12) && EnchCount(hero1, Um44Token) == 0;
        Ok(attached, "UM44.realPlay.outerEnchantAttachedToOwnWarlord.permanentUntilFlagFalse",
           "enc0=" + EnchCount(hero0, Um44Token) + " eff12=" + EffCount(hero0, Um44Token, 12) + " until=" + UntilFlag(hero0, Um44Token, 12) + " enc1=" + EnchCount(hero1, Um44Token));
        int pe0 = PersistentCount(ctx, 0, null), pe1 = PersistentCount(ctx, 1, null);
        Ok(pe0 == 0 && pe1 == 0, "UM44.realPlay.singleOwner.noLegacyDeployPersistent", "persistent[owner0]=" + pe0 + " persistent[owner1]=" + pe1);
        Ok(earlyClean && early != null && early.Armor == 0 && !early.Has("armour") && CountArmouredOnBoard(ctx, 0) == 0 && hero0 != null && hero0.Armor == 0 && !hero0.Has("armour") && GenRows == 0,
           "UM44.onPlay.noImmediateArmour.notRetroactive.notHero",
           UnitStateOf("earlyVehicle", early) + " armouredOnP0Board=" + CountArmouredOnBoard(ctx, 0) + " hero0Armor=" + (hero0 != null ? hero0.Armor : -99) + " " + Cnt());

        // 下一张真牌 = 己方 Vehicle → 本人 Armour +1（Armor 字段与关键词同步=1，持久属性）；早期载具/督军不动。
        bool pv1; int cv1; int sv1 = FirstFreeSlot(ctx, 0);
        var v1 = PlayUnitFromHand(ctx, 0, veh, sv1, out pv1, out cv1);
        bool arm1 = v1 != null && v1.Armor == 1 && v1.KwValue("armour") == 1 && v1.Has("armour");
        Ok(pv1 && v1 != null && v1.Card != null && v1.Card.Id == VehicleId && arm1 && early != null && early.Armor == 0 && !early.Has("armour")
           && hero0 != null && hero0.Armor == 0 && !hero0.Has("armour") && CountArmouredOnBoard(ctx, 0) == 1 && GenRows == 1,
           "UM44.ownVehiclePlayed.afterCarrier.gainsArmour1.onlyThatVehicle.notEarly",
           "paid=" + pv1 + " code=" + cv1 + " slot=" + sv1 + " " + UnitStateOf("newVehicle", v1) + " " + UnitStateOf("earlyVehicle", early) + " " + Cnt());

        // 反例：己方非载具部队（UM6 Infantry keyword5）→ acting keywordFilter10 不满足 ⇒ 不得 Armour；载具的 +1 不受影响；0 新行。
        bool pi; int ci; int si = FirstFreeSlot(ctx, 0);
        var n1 = PlayUnitFromHand(ctx, 0, inf, si, out pi, out ci);
        bool infClean = n1 != null && n1.Armor == 0 && !n1.Has("armour") && n1.KwValue("armour") == 0;
        Ok(pi && n1 != null && n1.Card != null && n1.Card.Id == InfantryId && infClean && arm1 && v1 != null && v1.Armor == 1 && early != null && early.Armor == 0 && GenRows == 1,
           "UM44.ownNonVehicle.noArmour.gateKeywordFilter10",
           "paid=" + pi + " code=" + ci + " slot=" + si + " " + UnitStateOf("newInfantry", n1) + " " + UnitStateOf("ownVehicle", v1) + " " + Cnt());

        // 可重复：再真打一张己方 Vehicle（同卡第二份实例）→ 也只给它本人 +1，前一张保持 1、非载具仍 0；再 +1 行。
        bool pv2; int cv2; int sv2 = FirstFreeSlot(ctx, 0);
        var v2 = PlayUnitFromHand(ctx, 0, veh, sv2, out pv2, out cv2);
        bool arm2 = v2 != null && v2.Armor == 1 && v2.KwValue("armour") == 1 && v2.Has("armour");
        Ok(pv2 && v2 != null && !ReferenceEquals(v2, v1) && arm2 && arm1 && v1 != null && v1.Armor == 1 && v1.KwValue("armour") == 1
           && infClean && early != null && early.Armor == 0 && CountArmouredOnBoard(ctx, 0) == 2 && GenRows == 2,
           "UM44.secondOwnVehiclePlayed.gainsArmour1.repeatable.eachVehicleExactlyPlusOne",
           "paid=" + pv2 + " code=" + cv2 + " slot=" + sv2 + " " + UnitStateOf("secondVehicle", v2) + " " + UnitStateOf("firstVehicle", v1) + " " + UnitStateOf("nonVehicle", n1) + " " + Cnt());

        // 跨回合：UM44 外层无 until 位 ⇒ 回合末不被摘；已给载具的 +1 仍在（armouredOnBoard=2，各 1 不是 0/2）。
        RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx);          // → P1 回合
        var hero0After = ctx.Players[0].Warlord;
        Ok(EnchCount(hero0After, Um44Token) == 1 && EffCount(hero0After, Um44Token, 12) == 1 && !UntilFlag(hero0After, Um44Token, 12)
           && v1 != null && v1.Armor == 1 && v2 != null && v2.Armor == 1 && n1 != null && n1.Armor == 0 && early != null && early.Armor == 0
           && CountArmouredOnBoard(ctx, 0) == 2 && CountArmouredOnBoard(ctx, 1) == 0 && GenRows == 2,
           "UM44.endOfTurn.outerTemplatePermanent.vehiclesKeepArmour1AcrossTurn",
           "enc0=" + EnchCount(hero0After, Um44Token) + " until=" + UntilFlag(hero0After, Um44Token, 12) + " " + UnitStateOf("v1", v1) + " " + UnitStateOf("v2", v2) + " " + UnitStateOf("inf", n1) + " " + UnitStateOf("early", early) + " " + Cnt());

        // acting 闸 friendlyUnits：P1 回合真打出敌方 Vehicle → 模板仍在 P0 督军，但 acting 不是载体方部队 ⇒ 不得 Armour、0 新行。
        Refill(ctx, 40);
        bool pve; int cve; int sve = FirstFreeSlot(ctx, 1);
        var enemyVeh = PlayUnitFromHand(ctx, 1, veh, sve, out pve, out cve);
        bool enemyClean = enemyVeh != null && enemyVeh.Card != null && enemyVeh.Card.Id == VehicleId && enemyVeh.Armor == 0 && !enemyVeh.Has("armour") && enemyVeh.KwValue("armour") == 0;
        Ok(pve && enemyClean && EnchCount(hero0After, Um44Token) == 1 && GenRows == 2 && CountArmouredOnBoard(ctx, 1) == 0
           && v1 != null && v1.Armor == 1 && v2 != null && v2.Armor == 1 && n1 != null && n1.Armor == 0,
           "UM44.enemyVehiclePlayedWhileCarrierActive.noArmour.gateFriendlyUnits",
           "active=" + ctx.Active + " paid=" + pve + " code=" + cve + " slot=" + sve + " " + UnitStateOf("enemyVehicle", enemyVeh) + " ownArmoured=" + CountArmouredOnBoard(ctx, 0) + " " + Cnt());
    }

    // ================================================================== UM44 · 反例（无载体 / 非部队牌）
    static void SectionUm44Negatives(List<CardDef> pool)
    {
        // ① 没先打载体：真打己方 Vehicle → 无 Armour、无派发、无旧 deploy 常驻。
        ResetMine();
        {
            var ctx = Ready(pool, 47972, 40);
            bool paid; int code; int slot = FirstFreeSlot(ctx, 0);
            var v = PlayUnitFromHand(ctx, 0, Get(pool, VehicleId), slot, out paid, out code);
            bool clean = v != null && v.Card != null && v.Card.Id == VehicleId && v.Armor == 0 && !v.Has("armour") && v.KwValue("armour") == 0;
            Ok(paid && clean && GenRows == 0 && SbExec == 0 && EnchCount(ctx.Players[0].Warlord, Um44Token) == 0 && PersistentCount(ctx, 0, null) == 0 && CountArmouredOnBoard(ctx, 0) == 0,
               "UM44.control.noCarrier.ownVehicleNoArmour.noDispatch.noLegacy",
               "paid=" + paid + " code=" + code + " " + UnitStateOf("vehicle", v) + " " + Cnt() + " oldPersistent=" + PersistentCount(ctx, 0, null));
        }
        // ② 条件不满足（非部队牌）：载体在场时真打另一张战术 AM51 ⇒ 不进 trigger10、无任何单位/督军得 Armour、0 行。
        ResetMine();
        {
            var ctx = Ready(pool, 47973, 40);
            var um = Get(pool, "UM44"); var am = Get(pool, "AM51");
            if (um == null || am == null) { Ok(false, "UM44.friendlyTacticAfterCarrier.fixture", "missing UM44/AM51"); return; }
            CardInstance i1, i2; int eb1, ea1, eb2, ea2;
            int c1 = PlayTacticCard(ctx, 0, um, out i1, out eb1, out ea1);
            int c2 = PlayTacticCard(ctx, 0, am, out i2, out eb2, out ea2);
            bool paid2 = c2 == RuleCodes.OK && ea2 == eb2 - am.Cost && i2 != null && !ctx.Players[0].Hand.Contains(i2);
            var hero0 = ctx.Players[0].Warlord;
            Ok(c1 == RuleCodes.OK && paid2 && EnchCount(hero0, Um44Token) == 1 && EnchCount(hero0, Am51Token) == 1
               && GenRows == 0 && hero0.Armor == 0 && !hero0.Has("armour") && CountArmouredOnBoard(ctx, 0) == 0,
               "UM44.friendlyTacticPlayedAfterCarrier.notATroop.noTrigger.noArmour",
               "umCode=" + c1 + " amCode=" + c2 + " amPaid=" + paid2 + " umEnc=" + EnchCount(hero0, Um44Token) + " amEnc=" + EnchCount(hero0, Am51Token)
               + " hero0Armor=" + (hero0 != null ? hero0.Armor : -99) + " armouredOnBoard=" + CountArmouredOnBoard(ctx, 0) + " " + Cnt());
        }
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
            Try(delegate { SectionGof71RealPlay(pool); }, "GOF71_REAL");
            Try(delegate { SectionGof71Negatives(pool); }, "GOF71_NEG");
            Try(delegate { SectionUm44RealPlay(pool); }, "UM44_REAL");
            Try(delegate { SectionUm44Negatives(pool); }, "UM44_NEG");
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
