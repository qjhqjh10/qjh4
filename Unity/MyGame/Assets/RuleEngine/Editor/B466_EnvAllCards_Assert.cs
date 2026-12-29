// B466_EnvAllCards_Assert.cs — 会话466 · B466「环境卡附魔模板其余 26 张的事件派发」Editor 断言
//
// 目标（只读真实运行时数据 + 真实事件入口；不跑场景/Player/服务端、不写盘）：
//   沿用 B465 的夹具形状：`CardDatabase.Load()` 真池 + `CardDatabase.OffensiveEnvCards` 39 张；
//   环境卡经真实入口 `RuleCore.RunAbilityOfAnotherCard(ctx, envCard, "ThisCardPlayed", seat, null, actingCard: hero, targetCard: null, by:"B466ENV")`
//   把模板挂到督军 ActiveEnchantments（SW62 First Light 会同时挂到双方督军，buffType15 单次；其余挂本方督军 buffType12）。
//   之后**只用真实生产入口**驱动：
//     · 回合开始 `RuleCore.BeginTurn(ctx)`（内部 `ResolveAtTurn("turn_start"); RunEnvB466TurnStartPass(ctx)`）
//     · 回合结束 `RuleCore.EndTurn(ctx)`（内部 `ResolveAtTurn("turn_end"); … RunEnvB466TurnEndPass(ctx)`）
//     · 部署 `RuleCore.DeployFree(ctx, side, inst, out slot)`（→ `BroadcastWhenCore(Deploy)` → trigger 190）
//     · 出牌 `RuleCore.PlayTactic(ctx, p, handIdx, -1)`（→ `BroadcastWhenCore(Play)` → trigger 10；第三张 → `FirePlayedThirdCardInTurn` → trigger 15）
//     · 花光法力 `RuleCore.SpendNormalMana(ctx, p, Energy, "B466ENV")` → `FireSpentAllMana` → `FireTriggerAt(w,"spentallmana")` → 关键词尾块（trigger 641）
//   不直接调用 `RunEnvB466*` 派发方法本身。
//
// 断言读数：单位 Health / MaxHealth / Attack / RangedAttack、手牌 `RuleCore.CostOf`、手牌·牌库张数、督军 ActiveEnchantments、
//   诊断计数 `RuleCore.EnvB466RowsForTest` / `EnvB466ChanceSkipsForTest` / `EnvB466TimedExpiredForTest` / `EnvB466GateGapsForTest`。
//
// 明确 GAP（详见 `_tmp_view/s466_agents/env_owner_notes.md`；本文件 GAPS 组只记录、不计 pass/fail）：
//   trigger 20 WhileInPlay（SW64 Everstorm）· trigger 240 WhileInPlayVariable（TL57 Acid Rain）· trigger 280 AboutToAttack（GOF50 Dust Storm）·
//   trigger 190 Cacophonic Surge（EC62，ability 级 targetCriteria 对事件 targetCard 求值 + 限时 buff）· SOR62→2ef404c4 Raging Storm 链（原版 acting 闸下不可达）。
//   trigger 30 ef43a236（SOR62）在真实督军载体上按原版 acting 闸（仅部队）判 false —— 作 NEG 固定。
//
// 预期（只过 Roslyn 编译；以 Unity 批处理日志为准）：TOTAL pass 全绿、fail=0、gap=GAP 组条数。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B466_EnvAllCards_Assert
{
    const string Tag = "[B466ENV]";

    // ---- 模板 id（enchantment_templates.json；与 cards_truth.json / cards_raw.json 的 uniqueId 一致）----
    const string WarpStormId = "1c7892a2816a53d4388d6dc5272853b6";
    const string SporeCloudId = "1dd9a2768507ae6429409c4eec54b422";
    const string WebwayRiftId = "25875bfb8bb08564aa03a3c9bfef25c3";
    const string FirstLightId = "29ee7b2dcd0d13e43a7065d3194a59b4";
    const string RagingStormGrantedId = "2ef404c4fa412f840b8b6fa5ea6469a2";
    const string PlanetaryId = "2f00dde3a303fe34b99399c8bf987140";
    const string BlackoutId = "3852c4775eacc5b4da2e6099e2bffff7";
    const string EmpyricRiftId = "430c733f7e6de72489e2f0586ccc8d3d";
    const string SweepingId = "4889d3ae002db2d4785cb2286a84e48e";
    const string ElectroId = "4cc68a0d541c4364e937d77d0838fb0d";
    const string AcidRainId = "5a790d31393197845a833476a455c598";
    const string FactoriesId = "6e2399fed068fd3409bd2c1cf4b5bbd0";
    const string ImmortalId = "76d59d92d5d2d4ec89b2e441b1d18548";
    const string NightId = "77af39fae01dff044ac948424e5479c1";
    const string EverstormId = "7c06b8117fe86e74dbc454139da8653b";
    const string SumpId = "898b7eb633e8336419642d3e96664ccc";
    const string VoidCombatId = "b12d246ee426d0f48861a5842b7b0ba5";
    const string BlazingId = "b380adbe398519740958b1cc7e0736cb";
    const string OrbitalId = "b432e12e60e66a94fa032cd62011d2e1";
    const string SolarStormId = "c8d33688d555809488ea506274e5927b";
    const string CacophonicId = "cd155c09a88e15c428b29ef000bd8954";
    const string DisruptedId = "cea9ccf7dae74b240a4c514608f256a1";
    const string AsteroidId = "db34f054e134c094aaf92e7a6ae124c0";
    const string DustStormId = "ef42ad6c970ec5f49804b1f9f9ad5685";
    const string RagingStormOwnId = "ef43a2362ee779f429aad3d0a5097964";
    const string FullMoonId = "f240bc73f2297494c9baf3784cc23a5e";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + " | " + detail); }
    }

    static void GapNote(string name, string detail) { Gap++; Debug.Log(Tag + " GAP " + name + " | " + detail); }

    static void Obs(string name, string detail) { Debug.Log(Tag + " OBS " + name + " | " + detail); }

    static void Try(Action a, string section)
    {
        try { a(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }

    static CardDef Get(List<CardDef> list, string id)
    {
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].Id == id) return list[i];
        return null;
    }

    // ==================================================================
    //  夹具（与 B465 Ctx 同形；只造内存对局）
    // ==================================================================
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B466_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B466_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool, firstSeat: 0);
        if (ctx.Turn == 0) RuleCore.BeginTurn(ctx);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static ActiveEnchantment EnchOf(BattleContext ctx, int seat, string tplId)
    {
        if (ctx == null || ctx.Players[seat] == null || ctx.Players[seat].Warlord == null || ctx.Players[seat].Warlord.Instance == null) return null;
        foreach (var e in ctx.Players[seat].Warlord.Instance.ActiveEnchantments) if (e != null && e.Card != null && e.Card.Id == tplId) return e;
        return null;
    }

    /// <summary>真实环境入口：开局 ApplyEnvEffect 那一跳（同 B463/B465）。</summary>
    static bool ApplyEnv(BattleContext ctx, List<CardDef> env, string envId, int seat)
    {
        var card = Get(env, envId);
        if (ctx == null || card == null) return false;
        var hero = ctx.Players[seat] != null ? ctx.Players[seat].Warlord : null;
        bool ran = RuleCore.RunAbilityOfAnotherCard(ctx, card, "ThisCardPlayed", seat, null,
                                                    actingCard: hero, targetCard: null, by: "B466ENV");
        RuleCore.PumpActionQueues(ctx);
        return ran;
    }

    static bool Arm(BattleContext ctx, List<CardDef> env, string envId, string tplId, int carrierSeat)
    {
        bool ran = ApplyEnv(ctx, env, envId, carrierSeat);
        return ran && EnchOf(ctx, carrierSeat, tplId) != null;
    }

    static UnitState Spawn(BattleContext ctx, List<CardDef> pool, string cardId, int side, out int slot)
    {
        slot = -1;
        var def = Get(pool, cardId);
        if (def == null) return null;
        bool ok = RuleCore.DeployFree(ctx, side, ctx.NewInstance(def), out slot);
        RuleCore.PumpActionQueues(ctx);
        if (!ok || slot < 0 || slot >= ctx.Players[side].Board.Length) return null;
        return ctx.Players[side].Board[slot];
    }

    static void StockDeck(BattleContext ctx, List<CardDef> pool, int side, int n, string cardId = "UM6")
    {
        var def = Get(pool, cardId);
        if (def == null) return;
        for (int i = 0; i < n; i++) ctx.Players[side].Deck.Add(ctx.NewInstance(def));
    }

    static CardInstance AddHand(BattleContext ctx, List<CardDef> pool, int side, string cardId)
    {
        var def = Get(pool, cardId);
        if (def == null) return null;
        var inst = ctx.NewInstance(def);
        ctx.Players[side].Hand.Add(inst);
        return inst;
    }

    static int HandCost(BattleContext ctx, int side, string cardId)
    {
        var h = ctx.Players[side].Hand;
        for (int i = 0; i < h.Count; i++) if (h[i] != null && h[i].Card != null && h[i].Card.Id == cardId) return RuleCore.CostOf(ctx, side, h[i]);
        return -999;
    }

    static int Rows() { return RuleCore.EnvB466RowsForTest; }
    static int Skips() { return RuleCore.EnvB466ChanceSkipsForTest; }
    static int Expired() { return RuleCore.EnvB466TimedExpiredForTest; }
    static int Gaps() { return RuleCore.EnvB466GateGapsForTest; }

    static int HealthOf(UnitState u) { return u != null ? u.Health : -1; }
    static int AttackOf(UnitState u) { return u != null ? u.Attack : -1; }
    static int RangedOf(UnitState u) { return u != null ? u.RangedAttack : -1; }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        var pool = CardDatabase.Load();
        var env = CardDatabase.OffensiveEnvCards;
        Ok(pool != null && pool.Count > 1000, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(env != null && env.Count == 39, "DATA.env.count39", "envCards=" + (env == null ? -1 : env.Count));
        Ok(Get(pool, "UM32") != null && Get(pool, "UM34") != null && Get(pool, "UM6") != null && Get(pool, "UM10") != null, "DATA.fixtureCards.UM32.UM34.UM6.UM10",
           "UM32=" + (Get(pool, "UM32") != null) + " UM34=" + (Get(pool, "UM34") != null) + " UM6=" + (Get(pool, "UM6") != null) + " UM10=" + (Get(pool, "UM10") != null));
        Try(delegate { SectionData(pool); }, "DATA");
        Try(delegate { SectionWarpStorm(pool, env); }, "WARP");
        Try(delegate { SectionBlackout(pool, env); }, "BLACKOUT");
        Try(delegate { SectionSump(pool, env); }, "SUMP");
        Try(delegate { SectionPlanetary(pool, env); }, "PLANETARY");
        Try(delegate { SectionOrbitalAndFullMoon(pool, env); }, "ORBITAL");
        Try(delegate { SectionSporeCloud(pool, env); }, "SPORE");
        Try(delegate { SectionWebway(pool, env); }, "WEBWAY");
        Try(delegate { SectionSolarStorm(pool, env); }, "SOLARSTORM");
        Try(delegate { SectionDisrupted(pool, env); }, "DISRUPTED");
        Try(delegate { SectionImmortalBeams(pool, env); }, "IMMORTAL");
        Try(delegate { SectionSweeping(pool, env); }, "SWEEPING");
        Try(delegate { SectionFirstLight(pool, env); }, "FIRSTLIGHT");
        Try(delegate { SectionNightAttack(pool, env); }, "NIGHT");
        Try(delegate { SectionElectroStatic(pool, env); }, "ELECTRO");
        Try(delegate { SectionVoidCombat(pool, env); }, "VOIDCOMBAT");
        Try(delegate { SectionBlazingBiomass(pool, env); }, "BLAZING");
        Try(delegate { SectionFactoriesOverdrive(pool, env); }, "FACTORIES");
        Try(delegate { SectionAsteroidZone(pool, env); }, "ASTEROID");
        Try(delegate { SectionEmpyricRift(pool, env); }, "EMPYRIC");
        Try(delegate { SectionCacophonicSurge(pool, env); }, "CACOPHONIC");
        Try(delegate { SectionEverstorm(pool, env); }, "EVERSTORM");
        Try(delegate { SectionAcidRain(pool, env); }, "ACIDRAIN");
        Try(delegate { SectionDustStorm(pool, env); }, "DUSTSTORM");
        Try(delegate { SectionRagingStormRaw(pool, env); }, "SOR62");
        Try(delegate { SectionNegativeControls(pool, env); }, "NEG");
        Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
    }

    // ==================================================================
    //  DATA · 26 张模板的运行时行签名（钉住本断言针对的就是这 26 张）
    // ==================================================================
    static string RowsSig(CardDef t, int trig)
    {
        if (t == null) return "<null>";
        var rows = t.TriggerAbilityRowsOf(trig);
        if (rows == null) return "<null-rows>";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            if (r == null) { sb.Append("<null>"); continue; }
            if (i > 0) sb.Append(',');
            sb.Append(r.Ab).Append('.').Append(r.Lg).Append(':').Append(r.Ca);
        }
        return sb.ToString();
    }

    static void SectionData(List<CardDef> pool)
    {
        var ctx = Ctx(pool, 46601);
        Func<string, int, string> sig = delegate(string id, int trig) { return RowsSig(ctx.FindEnchantmentTemplate(id), trig); };
        // trigger 30（7 张）
        string s30 = sig(WarpStormId, 30) + "|" + sig(PlanetaryId, 30) + "|" + sig(BlackoutId, 30) + "|" + sig(SumpId, 30) + "|" + sig(OrbitalId, 30) + "|" + sig(RagingStormOwnId, 30) + "|" + sig(FullMoonId, 30);
        string e30 = "0.0:50,1.0:50|0.0:10,1.0:10|0.0:50,1.0:50|0.0:50,1.0:50|0.0:10|0.0:30,1.0:30|0.0:10";
        Ok(s30 == e30, "DATA.trigger30.sevenTemplates.rows", "sig=" + s30 + " (expect " + e30 + ")");
        // trigger 40（7 张）
        string s40 = sig(SporeCloudId, 40) + "|" + sig(WebwayRiftId, 40) + "|" + sig(SweepingId, 40) + "|" + sig(ImmortalId, 40) + "|" + sig(SolarStormId, 40) + "|" + sig(DisruptedId, 40) + "|" + sig(RagingStormGrantedId, 40);
        string e40 = "0.0:30,1.0:30|0.0:0,1.0:0|0.0:10|0.0:20,1.0:20|0.0:10,1.0:10|0.0:10,1.0:10|1.0:340";
        Ok(s40 == e40, "DATA.trigger40.sevenTemplates.rows", "sig=" + s40 + " (expect " + e40 + ")");
        // trigger 190（4 张：First Light / Raging Storm(2ef404c4) / Night / Cacophonic）
        string s190 = sig(FirstLightId, 190) + "|" + sig(RagingStormGrantedId, 190) + "|" + sig(NightId, 190) + "|" + sig(CacophonicId, 190);
        string e190 = "0.0:30,0.1:340|0.0:30,0.1:340|0.0:30,1.0:30|0.0:30,1.0:30";
        Ok(s190 == e190, "DATA.trigger190.fourTemplates.rows", "sig=" + s190 + " (expect " + e190 + ")");
        // trigger 10（3 张）· 20（1）· 240（1）· 641（1）· 280（1）· 15（2）
        string s10 = sig(ElectroId, 10) + "|" + sig(VoidCombatId, 10) + "|" + sig(BlazingId, 10);
        Ok(s10 == "0.0:50,1.0:50|0.0:10,1.0:10|0.0:30,1.0:30", "DATA.trigger10.threeTemplates.rows", "sig=" + s10);
        string sm = sig(EverstormId, 20) + "|" + sig(AcidRainId, 240) + "|" + sig(FactoriesId, 641) + "|" + sig(DustStormId, 280) + "|" + sig(AsteroidId, 15) + "|" + sig(EmpyricRiftId, 15);
        string em = "0.0:30|0.0:30|0.0:10,1.0:10|0.0:236,1.0:236|0.0:10|0.0:10,0.1:0,1.0:10,1.1:0";
        Ok(sm == em, "DATA.trigger20_240_641_280_15.templates.rows", "sig=" + sm + " (expect " + em + ")");
        var all = new List<string> { WarpStormId, SporeCloudId, WebwayRiftId, FirstLightId, RagingStormGrantedId, PlanetaryId, BlackoutId, EmpyricRiftId, SweepingId, ElectroId, AcidRainId, FactoriesId, ImmortalId, NightId, EverstormId, SumpId, VoidCombatId, BlazingId, OrbitalId, SolarStormId, CacophonicId, DisruptedId, AsteroidId, DustStormId, RagingStormOwnId, FullMoonId };
        bool all200 = true;
        for (int i = 0; i < all.Count; i++) { var t = ctx.FindEnchantmentTemplate(all[i]); if (t == null || t.SpellType != 200) all200 = false; }
        Ok(all200 && all.Count == 26, "DATA.26Templates.allSpellType200.loaded", "count=" + all.Count + " all200=" + all200);
        Obs("DATA.b464B465.evidence", "B465 core (EnchantmentExecutor_B115.cs) untouched except keyword-path interception; trigger640/90 rows not in any B466 trigger.");
    }

    // ==================================================================
    //  trigger 30 TurnStart
    // ==================================================================

    // BL61 Warp Storm：The first Stratagem each turn costs 1 less（ca50 handBuff costChange -1，untilEndOfTurn，limitedUses 1，
    //   目标 criteria 50 friendlyUnits includeSpells；ab0 playerTurn Self / pa10，ab1 playerTurn Enemy / pa20）
    static void SectionWarpStorm(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46611);
        bool armed = Arm(ctx, env, "BL61", WarpStormId, 0);
        AddHand(ctx, pool, 0, "UM34"); AddHand(ctx, pool, 0, "UM34");
        AddHand(ctx, pool, 1, "UM34"); AddHand(ctx, pool, 1, "UM34");
        int base0 = HandCost(ctx, 0, "UM34"), base1 = HandCost(ctx, 1, "UM34");
        int rows0 = Rows();
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);   // P0 的回合开始（ctx.Active 仍 0）
        int c0a = HandCost(ctx, 0, "UM34"), c1a = HandCost(ctx, 1, "UM34");
        Ok(armed && base0 == 2 && base1 == 2 && c0a == 1 && c1a == 2 && Rows() - rows0 == 2,
           "ENV.WarpStorm.P0turnStart.ownFirstStratagemCosts1Less.otherHandUntouched",
           "armed=" + armed + " base P0/P1=" + base0 + "/" + base1 + " after P0 BeginTurn P0/P1=" + c0a + "/" + c1a + " (expect 1/2) dRows=" + (Rows() - rows0) + " (expect 2 = RunHandBuffRow 返回命中并贴上的手牌张数：P0 手上两张 UM34 各 -1；ab1 playerTurn Enemy 已跳过、P1 手牌未动)");
        int rows1 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);    // P1 的回合开始（BeginTurn 前 Active 已被 EndTurn 切到 1）
        int c0b = HandCost(ctx, 0, "UM34"), c1b = HandCost(ctx, 1, "UM34");
        Ok(c1b == 1 && Rows() - rows1 == 2,
           "ENV.WarpStorm.P1turnStart.enemyAbilityGivesP1HandDiscount",
           "after P1 BeginTurn P0/P1 cost=" + c0b + "/" + c1b + " (expect P1=1) dRows=" + (Rows() - rows1) + " (expect 2 = P1 手上两张 UM34 各被 ab1 贴 -1)");
        Ok(c0b == 2 && ctx.Players[0].Hand.Count == 2 && ctx.Players[1].Hand.Count == 2,
           "ENV.WarpStorm.P0discount.expiresAfterOwnTurn",
           "P0 UM34 cost=" + c0b + " (expect 2 — untilEndOfTurn 已过期) hands=" + ctx.Players[0].Hand.Count + "/" + ctx.Players[1].Hand.Count);
    }

    // ASH58 Blackout / GSC61 Sump Overspill：ca50 handBuff 目标 criteria 50 friendly/enemy units includeMinions（部队牌），±1 费 untilEndOfTurn
    static void SectionBlackout(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46612);
        bool armed = Arm(ctx, env, "ASH58", BlackoutId, 0);
        AddHand(ctx, pool, 0, "UM6"); AddHand(ctx, pool, 0, "UM32");
        AddHand(ctx, pool, 1, "UM6"); AddHand(ctx, pool, 1, "UM32");
        int b0u = HandCost(ctx, 0, "UM6"), b0t = HandCost(ctx, 0, "UM32");
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int a0u = HandCost(ctx, 0, "UM6"), a0t = HandCost(ctx, 0, "UM32"), a1u = HandCost(ctx, 1, "UM6"), a1t = HandCost(ctx, 1, "UM32");
        Ok(armed && b0u == 2 && a0u == 1 && a0t == b0t && a1u == 2 && a1t == a0t,
           "ENV.Blackout.P0turnStart.ownTroopInHandCosts1Less.spellUntouched.enemyUntouched",
           "armed=" + armed + " P0 UM6 " + b0u + "->" + a0u + " (expect 2->1) P0 UM32(tactic) stays " + b0t + "->" + a0t + " P1 UM6 stays " + a1u + " P1 UM32 stays " + a1t);
        int rows1 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int c1u = HandCost(ctx, 1, "UM6"), c1t = HandCost(ctx, 1, "UM32"), c0u = HandCost(ctx, 0, "UM6");
        Ok(c1u == 1 && c1t == a1t && c0u == 2 && Rows() - rows1 == 1,
           "ENV.Blackout.P1turnStart.enemyCarrierGivesP1TroopInHandDiscount.P0DiscountExpired",
           "after P1 BeginTurn P1 UM6=" + c1u + " (expect 1) P1 UM32=" + c1t + " (expect " + a1t + ") P0 UM6=" + c0u + " (expect 2) dRows=" + (Rows() - rows1));
    }

    static void SectionSump(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46613);
        bool armed = Arm(ctx, env, "GSC61", SumpId, 0);
        AddHand(ctx, pool, 0, "UM6"); AddHand(ctx, pool, 0, "UM32");
        AddHand(ctx, pool, 1, "UM6");
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int a0u = HandCost(ctx, 0, "UM6"), a0t = HandCost(ctx, 0, "UM32"), a1u = HandCost(ctx, 1, "UM6");
        Ok(armed && a0u == 3 && a0t == 1 && a1u == 2,
           "ENV.SumpOverspill.P0turnStart.ownTroopInHandCosts1More.spellAndEnemyUntouched",
           "armed=" + armed + " P0 UM6=" + a0u + " (expect 3) P0 UM32(tactic)=" + a0t + " (expect 1) P1 UM6=" + a1u + " (expect 2)");
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int c1u = HandCost(ctx, 1, "UM6"), c0u = HandCost(ctx, 0, "UM6");
        Ok(c1u == 3 && c0u == 2,
           "ENV.SumpOverspill.P1turnStart.enemyCarrierGivesP1TroopInHandCostIncrease",
           "after P1 BeginTurn P1 UM6=" + c1u + " (expect 3) P0 UM6=" + c0u + " (expect 2 expired)");
    }

    // AM64 Planetary Invasion：At the start of each player's turn, deal 1 damage to a random troop they control
    static void SectionPlanetary(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46614);
        bool armed = Arm(ctx, env, "AM64", PlanetaryId, 0);
        int sA, sB, sC, sD;
        var a0 = Spawn(ctx, pool, "UM6", 0, out sA);
        var a1 = Spawn(ctx, pool, "UM6", 0, out sB);
        var b0 = Spawn(ctx, pool, "UM6", 1, out sC);
        var b1 = Spawn(ctx, pool, "UM6", 1, out sD);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        StockDeck(ctx, pool, 0, 1); StockDeck(ctx, pool, 1, 1);    // 供两次真实 BeginTurn 的回合开始抽牌，避免空牌库疲劳伤害污染英雄血量读数
        int rows0 = Rows();
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);    // P0 回合开始
        int lossP0 = 6 - (HealthOf(a0) + HealthOf(a1)), lossP1 = 6 - (HealthOf(b0) + HealthOf(b1));
        Ok(armed && a0 != null && a1 != null && b0 != null && b1 != null && lossP0 == 1 && lossP1 == 0 && HealthOf(h0) == 30 && HealthOf(h1) == 30 && Rows() - rows0 == 1,
           "ENV.PlanetaryInvasion.P0turnStart.oneOwnTroopTakes1.nothingElse",
           "armed=" + armed + " P0 troops hp " + HealthOf(a0) + "/" + HealthOf(a1) + " loss=" + lossP0 + " (expect 1) P1 troops " + HealthOf(b0) + "/" + HealthOf(b1) + " loss=" + lossP1 + " (expect 0) heroes " + HealthOf(h0) + "/" + HealthOf(h1) + " dRows=" + (Rows() - rows0));
        int rows1 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);    // P1 回合开始
        int lossP0b = 6 - (HealthOf(a0) + HealthOf(a1)), lossP1b = 6 - (HealthOf(b0) + HealthOf(b1));
        Ok(lossP0b == 1 && lossP1b == 1 && HealthOf(h0) == 30 && HealthOf(h1) == 30 && Rows() - rows1 == 1,
           "ENV.PlanetaryInvasion.P1turnStart.oneActivePlayerTroopTakes1.ownSideUntouched",
           "after P1 BeginTurn P0 troops loss=" + lossP0b + " (expect still 1) P1 troops loss=" + lossP1b + " (expect 1) heroes " + HealthOf(h0) + "/" + HealthOf(h1) + " dRows=" + (Rows() - rows1));
    }

    // UM50 Orbital Bombardment（真实环境入口）· SW63 Full Moon 模板 f240bc73（owners 空、无环境卡授予 ⇒ 直接 Enchantments.Attach）
    static void OrbitalTrial(List<CardDef> pool, List<CardDef> env, int seed, bool viaEnv, out bool hit, out bool clean, out bool armed)
    {
        hit = false; clean = false; armed = false;
        var ctx = Ctx(pool, seed);
        if (viaEnv) armed = Arm(ctx, env, "UM50", OrbitalId, 0);
        else
        {
            var tmpl = ctx.FindEnchantmentTemplate(FullMoonId);
            var hero = ctx.Players[0].Warlord;
            var eff = tmpl != null && hero != null && hero.Instance != null ? Enchantments.Attach(ctx, hero.Instance, tmpl, Enchantments.BuffTypeEnchantment, Enchantments.SpellTypeOffensiveCard, "B466ENV-direct") : null;
            armed = eff != null && EnchOf(ctx, 0, FullMoonId) != null;
        }
        int s0, s1;
        var a = Spawn(ctx, pool, "UM10", 0, out s0);
        var b = Spawn(ctx, pool, "UM10", 1, out s1);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        StockDeck(ctx, pool, 0, 1);   // 供真实 BeginTurn 的回合开始抽牌，避免空牌库疲劳伤害（5 点）污染 30->27 读数
        int rows0 = Rows();
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int dRows = Rows() - rows0;
        int before = 30 + 30 + 5 + 5;
        int after = HealthOf(h0) + HealthOf(h1) + HealthOf(a) + HealthOf(b);
        hit = before - after == 12 && HealthOf(h0) == 27 && HealthOf(h1) == 27 && HealthOf(a) == 2 && HealthOf(b) == 2 && dRows == 4;
        clean = before == after && HealthOf(h0) == 30 && HealthOf(h1) == 30 && HealthOf(a) == 5 && HealthOf(b) == 5 && dRows == 0;
    }

    static void SectionOrbitalAndFullMoon(List<CardDef> pool, List<CardDef> env)
    {
        const int N = 100;
        int hitO = 0, missO = 0, badO = 0, unarmedO = 0, hitF = 0, missF = 0, badF = 0, unarmedF = 0;
        int skipsBefore = Skips();
        for (int i = 0; i < N; i++)
        {
            bool hit, clean, armed; OrbitalTrial(pool, env, 46620 + i, true, out hit, out clean, out armed);
            if (!armed) unarmedO++; else if (hit) hitO++; else if (clean) missO++; else badO++;
        }
        int usedSkipsO = Skips() - skipsBefore;
        for (int i = 0; i < N; i++)
        {
            bool hit, clean, armed; OrbitalTrial(pool, env, 46720 + i, false, out hit, out clean, out armed);
            if (!armed) unarmedF++; else if (hit) hitF++; else if (clean) missF++; else badF++;
        }
        int usedSkipsF = Skips() - skipsBefore - usedSkipsO;
        Ok(unarmedO == 0 && badO == 0 && hitO >= 1 && missO >= 1 && usedSkipsO == missO && hitO + missO == N,
           "ENV.OrbitalBombardment.turnStart.chance10pct.allUnitsTake3OnlyOnHit.elseNothing",
           "viaEnv UM50 (b432e12e) trials=" + N + " hit(all 4 units -3, dRows=+4)=" + hitO + " miss(no change,dRows=0,skip counter+1)=" + missO + " bad=" + badO + " unarmed=" + unarmedO + " chanceSkipsDelta=" + usedSkipsO);
        Ok(unarmedF == 0 && badF == 0 && hitF >= 1 && missF >= 1 && usedSkipsF == missF && hitF + missF == N,
           "ENV.FullMoon.orphanTemplate.directAttach.sameRowsAsOrbital.chance10pct",
           "direct Enchantments.Attach(f240bc73) trials=" + N + " hit=" + hitF + " miss=" + missF + " bad=" + badF + " unarmed=" + unarmedF + " chanceSkipsDelta=" + usedSkipsF + " (SW63 env card只授 ca60 行；f240bc73 owners=[] ⇒ 无环境入口，仅直接挂载验证模板行)");
        Obs("ENV.OrbitalBombardment.rate", "hitO=" + hitO + "/" + N + " hitF=" + hitF + "/" + N + "（固定种子确定性抽样；期望 ≈10%）");
    }

    // ==================================================================
    //  trigger 40 TurnEnd
    // ==================================================================

    // GOF54 Spore Cloud：At the end of each player's turn, their damaged troops gain +1 Melee and +1 Ranged
    static void SectionSporeCloud(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46631);
        bool armed = Arm(ctx, env, "GOF54", SporeCloudId, 0);
        int sA, sB, sC, sD;
        var a = Spawn(ctx, pool, "UM10", 0, out sA);
        var b = Spawn(ctx, pool, "UM10", 0, out sB);
        var c = Spawn(ctx, pool, "UM10", 1, out sC);
        var d = Spawn(ctx, pool, "UM10", 1, out sD);
        if (a != null) a.Health = a.Health - 2;     // 受伤
        if (c != null) c.Health = c.Health - 2;     // 受伤（敌方）
        int aAtk0 = AttackOf(a), aRng0 = RangedOf(a), bAtk0 = AttackOf(b), bRng0 = RangedOf(b), cAtk0 = AttackOf(c), cRng0 = RangedOf(c), dAtk0 = AttackOf(d);
        int rows0 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // P0 回合结束（Active=0）
        bool buffA = AttackOf(a) == aAtk0 + 1 && RangedOf(a) == aRng0 + 1;
        bool untouchedB = AttackOf(b) == bAtk0 && RangedOf(b) == bRng0;
        bool untouchedC = AttackOf(c) == cAtk0 && RangedOf(c) == cRng0;
        Ok(armed && a != null && b != null && c != null && d != null && buffA && untouchedB && untouchedC && HealthOf(a) == 3 && Rows() - rows0 == 1,
           "ENV.SporeCloud.P0turnEnd.onlyOwnDamagedTroopGets+1Melee+1Ranged.healthUnchanged",
           "armed=" + armed + " damaged P0 a Atk/Rng " + aAtk0 + "/" + aRng0 + " -> " + AttackOf(a) + "/" + RangedOf(a) + " (expect +1/+1) a.hp=" + HealthOf(a) + " (expect 3: heal payload 不执行) full P0 b " + bAtk0 + "/" + bRng0 + " -> " + AttackOf(b) + "/" + RangedOf(b) + " damaged P1 c " + cAtk0 + "/" + cRng0 + " -> " + AttackOf(c) + "/" + RangedOf(c) + " d Atk=" + dAtk0 + "->" + AttackOf(d) + " dRows=" + (Rows() - rows0));
        int aAtk1 = AttackOf(a), bAtk1 = AttackOf(b), cAtk1 = AttackOf(c), cRng1 = RangedOf(c), dAtk1 = AttackOf(d), dRng1 = RangedOf(d);
        int rows1 = Rows();
        if (d != null) d.Health = d.Health - 2;     // 再伤一个 P1 部队
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // Active 已切到 1：P1 的回合结束
        bool buffC = AttackOf(c) == cAtk1 + 1 && RangedOf(c) == cRng1 + 1;
        bool buffD = AttackOf(d) == dAtk1 + 1 && RangedOf(d) == dRng1 + 1;
        Ok(buffC && buffD && AttackOf(a) == aAtk1 && AttackOf(b) == bAtk1 && Rows() - rows1 == 2,
           "ENV.SporeCloud.P1turnEnd.onlyP1DamagedTroopsBuffed.P0SideUntouched",
           "after P1 EndTurn: P0 a Atk=" + AttackOf(a) + " (was " + aAtk1 + ") P0 b=" + AttackOf(b) + " (was " + bAtk1 + ") P1 c " + cAtk1 + "/" + cRng1 + " -> " + AttackOf(c) + "/" + RangedOf(c) + " P1 d " + dAtk1 + "/" + dRng1 + " -> " + AttackOf(d) + "/" + RangedOf(d) + " dRows=" + (Rows() - rows1) + " (expect 2 = ab1 给 P1 两个受伤部队 c/d 各 +1/+1；executor 返回命中目标数)");
    }

    // ASH60 Webway Rift：At the end of each player's turn, if they have unspent energy, they draw a card
    static void SectionWebway(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46632);
        bool armed = Arm(ctx, env, "ASH60", WebwayRiftId, 0);
        StockDeck(ctx, pool, 0, 4); StockDeck(ctx, pool, 1, 4);
        ctx.Players[0].Energy = 1; ctx.Players[1].Energy = 3;
        int rows0 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int h0 = ctx.Players[0].Hand.Count, h1 = ctx.Players[1].Hand.Count, d0 = ctx.Players[0].Deck.Count, d1 = ctx.Players[1].Deck.Count;
        Ok(armed && h0 == 1 && h1 == 0 && d0 == 3 && d1 == 4 && Rows() - rows0 == 1,
           "ENV.WebwayRift.P0turnEnd.hasUnspentEnergy.P0draws1.opponentUntouched",
           "armed=" + armed + " P0 Energy before end=1 → hands P0/P1=" + h0 + "/" + h1 + " (expect 1/0) decks=" + d0 + "/" + d1 + " (expect 3/4) dRows=" + (Rows() - rows0));
        ctx.Players[1].Energy = 2;
        int rows1 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // Active 现在 =1：P1 的回合结束
        int h0b = ctx.Players[0].Hand.Count, h1b = ctx.Players[1].Hand.Count, d0b = ctx.Players[0].Deck.Count, d1b = ctx.Players[1].Deck.Count;
        Ok(h0b == 1 && h1b == 1 && d0b == 3 && d1b == 3 && Rows() - rows1 == 1,
           "ENV.WebwayRift.P1turnEnd.enemyAbilityDrawsForP1.ownerUntouched",
           "after P1 EndTurn: hands P0/P1=" + h0b + "/" + h1b + " (expect 1/1) decks=" + d0b + "/" + d1b + " (expect 3/3) dRows=" + (Rows() - rows1));
        var ctx2 = Ctx(pool, 46633);
        bool armed2 = Arm(ctx2, env, "ASH60", WebwayRiftId, 0);
        StockDeck(ctx2, pool, 0, 4); StockDeck(ctx2, pool, 1, 4);
        ctx2.Players[0].Energy = 0; ctx2.Players[1].Energy = 4;
        int rows2 = Rows();
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);
        Ok(armed2 && ctx2.Players[0].Hand.Count == 0 && ctx2.Players[0].Deck.Count == 4 && ctx2.Players[1].Hand.Count == 0 && Rows() - rows2 == 0,
           "ENV.WebwayRift.P0turnEnd.noUnspentEnergy.noDraw",
           "armed=" + armed2 + " P0 Energy=0 → hands " + ctx2.Players[0].Hand.Count + "/" + ctx2.Players[1].Hand.Count + " decks " + ctx2.Players[0].Deck.Count + "/" + ctx2.Players[1].Deck.Count + " dRows=" + (Rows() - rows2) + " (expect 0/0, 4/4, 0)");
    }

    // SAU64 Solar Storm：At the end of each player's turn, if they have unspent energy, deal 1 damage to a random enemy (of that player)
    static void SectionSolarStorm(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46634);
        bool armed = Arm(ctx, env, "SAU64", SolarStormId, 0);
        int sA, sB, sC, sD;
        var a = Spawn(ctx, pool, "UM10", 0, out sA);
        var b = Spawn(ctx, pool, "UM10", 0, out sB);
        var c = Spawn(ctx, pool, "UM10", 1, out sC);
        var d = Spawn(ctx, pool, "UM10", 1, out sD);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        ctx.Players[0].Energy = 1; ctx.Players[1].Energy = 2;
        int sum0 = HealthOf(h0) + HealthOf(a) + HealthOf(b), sum1 = HealthOf(h1) + HealthOf(c) + HealthOf(d);
        int rows0 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // P0 回合末：有未用能量 → 随机打 P1 侧一个（P1 hero 或 P1 两个部队）
        int nsum0 = HealthOf(h0) + HealthOf(a) + HealthOf(b), nsum1 = HealthOf(h1) + HealthOf(c) + HealthOf(d);
        Ok(armed && sum0 - nsum0 == 0 && sum1 - nsum1 == 1 && Rows() - rows0 == 1,
           "ENV.SolarStorm.P0turnEnd.hasEnergy.oneRandomEnemyTakes1.ownSideUntouched",
           "armed=" + armed + " P0 side hp " + sum0 + "->" + nsum0 + " (expect unchanged) P1 side hp " + sum1 + "->" + nsum1 + " (expect -1) hero/units=" + HealthOf(h1) + "/" + HealthOf(c) + "/" + HealthOf(d) + " dRows=" + (Rows() - rows0));
        int p0sum = HealthOf(h0) + HealthOf(a) + HealthOf(b), p1sum = HealthOf(h1) + HealthOf(c) + HealthOf(d);
        int rows1 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // Active=1：P1 回合末，P1 Energy=2>0
        int q0sum = HealthOf(h0) + HealthOf(a) + HealthOf(b), q1sum = HealthOf(h1) + HealthOf(c) + HealthOf(d);
        Ok(p0sum - q0sum == 1 && p1sum == q1sum && Rows() - rows1 == 1,
           "ENV.SolarStorm.P1turnEnd.hasEnergy.oneRandomEnemyOfActive(P0side)Takes1.P1SideUntouched",
           "after P1 EndTurn: P0 side hp " + p0sum + "->" + q0sum + " (expect -1) P1 side hp " + p1sum + "->" + q1sum + " (expect unchanged) P0 hero/units=" + HealthOf(h0) + "/" + HealthOf(a) + "/" + HealthOf(b) + " dRows=" + (Rows() - rows1));
        var ctx2 = Ctx(pool, 46635);
        bool armed2 = Arm(ctx2, env, "SAU64", SolarStormId, 0);
        int t0;
        var x = Spawn(ctx2, pool, "UM10", 1, out t0);
        ctx2.Players[0].Energy = 0; ctx2.Players[1].Energy = 5;
        int before = HealthOf(ctx2.Players[1].Warlord) + HealthOf(x);
        int rows2 = Rows();
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);
        int after = HealthOf(ctx2.Players[1].Warlord) + HealthOf(x);
        Ok(armed2 && before == after && Rows() - rows2 == 0,
           "ENV.SolarStorm.P0turnEnd.noEnergy.noDamage",
           "armed=" + armed2 + " P0 Energy=0 → P1 side hp " + before + "->" + after + " (expect unchanged) dRows=" + (Rows() - rows2) + " (expect 0)");
    }

    // SOR64 Disrupted Ceremony：At the end of each player's turn, if they have no Energy left, deal 1 damage to one of their units at random
    static void SectionDisrupted(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46636);
        bool armed = Arm(ctx, env, "SOR64", DisruptedId, 0);
        int sA, sB, sC;
        var a = Spawn(ctx, pool, "UM10", 0, out sA);
        var b = Spawn(ctx, pool, "UM10", 0, out sB);
        var c = Spawn(ctx, pool, "UM10", 1, out sC);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        ctx.Players[0].Energy = 0; ctx.Players[1].Energy = 5;
        int sum0 = HealthOf(h0) + HealthOf(a) + HealthOf(b), sum1 = HealthOf(h1) + HealthOf(c);
        int rows0 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int nsum0 = HealthOf(h0) + HealthOf(a) + HealthOf(b), nsum1 = HealthOf(h1) + HealthOf(c);
        int changed0 = (HealthOf(h0) != 30 ? 1 : 0) + (HealthOf(a) != 5 ? 1 : 0) + (HealthOf(b) != 5 ? 1 : 0);
        Ok(armed && sum0 - nsum0 == 1 && changed0 == 1 && sum1 == nsum1 && Rows() - rows0 == 1,
           "ENV.DisruptedCeremony.P0turnEnd.noEnergy.oneRandomOwnUnitOrWarlordTakes1.enemyUntouched",
           "armed=" + armed + " P0 side hp " + sum0 + "->" + nsum0 + " changed=" + changed0 + " (expect loss1 by exactly one of hero/a/b: " + HealthOf(h0) + "/" + HealthOf(a) + "/" + HealthOf(b) + ") P1 side hp " + sum1 + "->" + nsum1 + " (expect unchanged) dRows=" + (Rows() - rows0));
        ctx.Players[1].Energy = 2;
        int p1sum = HealthOf(h1) + HealthOf(c); int rows1 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // Active=1：P1 有 2 能量 → 不满足 no Energy left
        Ok(HealthOf(h1) + HealthOf(c) == p1sum && Rows() - rows1 == 0,
           "ENV.DisruptedCeremony.P1turnEnd.withEnergyLeft.noDamage",
           "P1 Energy=2 → P1 side hp " + p1sum + "->" + (HealthOf(h1) + HealthOf(c)) + " dRows=" + (Rows() - rows1) + " (expect 0)");
        var ctx2 = Ctx(pool, 46637);
        bool armed2 = Arm(ctx2, env, "SOR64", DisruptedId, 0);
        int t0, t1;
        var c2 = Spawn(ctx2, pool, "UM10", 1, out t0);
        var a2 = Spawn(ctx2, pool, "UM10", 0, out t1);
        var h12 = ctx2.Players[1].Warlord; var h02 = ctx2.Players[0].Warlord;
        ctx2.Players[0].Energy = 5; ctx2.Players[1].Energy = 5;
        int rowsA = Rows();
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);   // P0 有能量：不触发；Active→1
        bool p0clean = HealthOf(h02) == 30 && HealthOf(a2) == 5 && HealthOf(h12) == 30 && HealthOf(c2) == 5 && Rows() - rowsA == 0;
        ctx2.Players[1].Energy = 0;
        int rows2 = Rows();
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);   // P1 回合末 0 能量 → ab1
        int p1loss = (30 - HealthOf(h12)) + (5 - HealthOf(c2));
        int changed1 = (HealthOf(h12) != 30 ? 1 : 0) + (HealthOf(c2) != 5 ? 1 : 0);
        Ok(armed2 && p0clean && p1loss == 1 && changed1 == 1 && HealthOf(h02) == 30 && HealthOf(a2) == 5 && Rows() - rows2 == 1,
           "ENV.DisruptedCeremony.P1turnEnd.noEnergy.oneRandomP1UnitOrWarlordTakes1.P0Untouched",
           "armed=" + armed2 + " P0(with energy) clean=" + p0clean + " | P1 Energy=0 → P1 hero/c2=" + HealthOf(h12) + "/" + HealthOf(c2) + " loss=" + p1loss + " changed=" + changed1 + " (expect 1 by exactly one) P0 hero/a2=" + HealthOf(h02) + "/" + HealthOf(a2) + " dRows=" + (Rows() - rows2));
    }

    // SAU63 Immortal Beams（SAU63 Ethereal Energy）：At the end of each player's turn, heal 1 to a random damaged unit they control
    static void SectionImmortalBeams(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46638);
        bool armed = Arm(ctx, env, "SAU63", ImmortalId, 0);
        int sA, sB, sC;
        var a = Spawn(ctx, pool, "UM10", 0, out sA);   // damaged
        var b = Spawn(ctx, pool, "UM10", 0, out sB);   // full
        var c = Spawn(ctx, pool, "UM10", 1, out sC);   // damaged
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        h0.Health = 25; a.Health = 2; c.Health = 2; h1.Health = 28;
        int rows0 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // P0 回合末：自己一侧受伤的 hero/a 随机一个 +1
        int gain0 = (HealthOf(h0) - 25) + (HealthOf(a) - 2) + (HealthOf(b) - 5);
        int changed0 = (HealthOf(h0) != 25 ? 1 : 0) + (HealthOf(a) != 2 ? 1 : 0) + (HealthOf(b) != 5 ? 1 : 0);
        Ok(armed && gain0 == 1 && changed0 == 1 && HealthOf(b) == 5 && HealthOf(h1) == 28 && HealthOf(c) == 2 && Rows() - rows0 == 1,
           "ENV.ImmortalBeams.P0turnEnd.heals1ToExactlyOneRandomDamagedOwnUnit.fullHealthUntouched",
           "armed=" + armed + " P0 hero/a/b " + HealthOf(h0) + "/" + HealthOf(a) + "/" + HealthOf(b) + " (expect one of hero/a +1; b stays 5; total gain1=" + gain0 + " changed=" + changed0 + ") P1 hero/c " + HealthOf(h1) + "/" + HealthOf(c) + " (expect 28/2 unchanged) dRows=" + (Rows() - rows0));
        int h1b = HealthOf(h1), cb = HealthOf(c), h0b = HealthOf(h0), ab2 = HealthOf(a);
        int rows1 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);   // Active=1：P1 回合末 → ab1
        int gain1 = (HealthOf(h1) - h1b) + (HealthOf(c) - cb);
        int changed1 = (HealthOf(h1) != h1b ? 1 : 0) + (HealthOf(c) != cb ? 1 : 0);
        Ok(gain1 == 1 && changed1 == 1 && HealthOf(h0) == h0b && HealthOf(a) == ab2 && Rows() - rows1 == 1,
           "ENV.ImmortalBeams.P1turnEnd.heals1ToExactlyOneRandomDamagedP1Unit.P0Untouched",
           "after P1 EndTurn P1 hero/c " + HealthOf(h1) + "/" + HealthOf(c) + " (from " + h1b + "/" + cb + ", gain=" + gain1 + " changed=" + changed1 + ") P0 hero/a " + HealthOf(h0) + "/" + HealthOf(a) + " (expect unchanged " + h0b + "/" + ab2 + ") dRows=" + (Rows() - rows1));
    }

    // TL58 Sweeping Infestation：At end of each turn, deal 1 damage to the Warlord with highest Health
    static void SectionSweeping(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46639);
        bool armed = Arm(ctx, env, "TL58", SweepingId, 0);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        h0.Health = 28; h1.Health = 29;
        int rows0 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        Ok(armed && HealthOf(h1) == 28 && HealthOf(h0) == 28 && Rows() - rows0 == 1,
           "ENV.SweepingInfestation.turnEnd.damage1ToHighestHealthWarlord(P1 29->28).otherWarlordUntouched",
           "armed=" + armed + " before P0/P1=28/29 after=" + HealthOf(h0) + "/" + HealthOf(h1) + " (expect 28/28) dRows=" + (Rows() - rows0));
        var ctx2 = Ctx(pool, 46640);
        bool armed2 = Arm(ctx2, env, "TL58", SweepingId, 1);
        var g0 = ctx2.Players[0].Warlord; var g1 = ctx2.Players[1].Warlord;
        int rows2 = Rows();
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);
        Ok(armed2 && HealthOf(g1) == 29 && HealthOf(g0) == 30 && Rows() - rows2 == 1,
           "ENV.SweepingInfestation.turnEnd.tieGoesToSeat1.higherOrTieRule",
           "armedOnP1=" + armed2 + " tie 30/30 after P0/P1=" + HealthOf(g0) + "/" + HealthOf(g1) + " (expect 30/29; tie → seat 1) dRows=" + (Rows() - rows2));
    }

    // ==================================================================
    //  trigger 190 OtherUnitSummoned
    // ==================================================================

    // SW62 First Light：The first troop deployed by each player gains +2 Health
    static void SectionFirstLight(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46641);
        bool armed = Arm(ctx, env, "SW62", FirstLightId, 0);
        bool both = EnchOf(ctx, 0, FirstLightId) != null && EnchOf(ctx, 1, FirstLightId) != null;
        int rows0 = Rows();
        int s1; var p0first = Spawn(ctx, pool, "UM6", 0, out s1);
        int hP0 = HealthOf(p0first), mP0 = p0first != null ? p0first.MaxHealth : -1;
        bool removedP0 = EnchOf(ctx, 0, FirstLightId) == null, keptP1 = EnchOf(ctx, 1, FirstLightId) != null;
        Ok(armed && both && p0first != null && hP0 == 5 && mP0 == 5 && removedP0 && keptP1 && Rows() - rows0 == 2,
           "ENV.FirstLight.firstP0TroopGets+2Health.ownCopyConsumed.otherPlayerCopyKept",
           "armed=" + armed + " templateOnBothHeroes=" + both + " | P0 first UM6 hp/max=" + hP0 + "/" + mP0 + " (expect 5/5 from 3/3) ownCopyRemoved=" + removedP0 + " P1HeroCopyStillThere=" + keptP1 + " dRows=" + (Rows() - rows0) + " (expect 2: ca30 + ca340)");
        int s2; var p0second = Spawn(ctx, pool, "UM6", 0, out s2);
        Ok(p0second != null && HealthOf(p0second) == 3 && p0second.MaxHealth == 3,
           "ENV.FirstLight.secondP0TroopUnaffected(singleUseConsumed)",
           "P0 second UM6 hp/max=" + HealthOf(p0second) + "/" + (p0second != null ? p0second.MaxHealth : -1) + " (expect 3/3)");
        int rows1 = Rows();
        int s3; var p1first = Spawn(ctx, pool, "UM6", 1, out s3);
        bool removedP1 = EnchOf(ctx, 1, FirstLightId) == null;
        Ok(p1first != null && HealthOf(p1first) == 5 && p1first.MaxHealth == 5 && removedP1 && Rows() - rows1 == 2,
           "ENV.FirstLight.firstP1TroopGets+2Health.p1CopyConsumed",
           "P1 first UM6 hp/max=" + HealthOf(p1first) + "/" + (p1first != null ? p1first.MaxHealth : -1) + " (expect 5/5) p1CopyRemoved=" + removedP1 + " dRows=" + (Rows() - rows1));
    }

    // GOF51 Night Attack：When a troop is deployed, it gets -1 Ranged until its next turn
    static void SectionNightAttack(List<CardDef> pool, List<CardDef> env)
    {
        CardDef shooter = null;
        for (int i = 0; i < pool.Count && shooter == null; i++)
        {
            var c = pool[i];
            if (c != null && c.Type == "unit" && c.RangedAttack >= 2 && c.Health >= 2) shooter = c;
        }
        Ok(shooter != null, "DATA.pickRangedTroopForNight", "shooter=" + (shooter != null ? shooter.Id + "(" + shooter.Name + ")" : "<none>"));
        if (shooter == null) return;
        var ctx = Ctx(pool, 46642);
        bool armed = Arm(ctx, env, "GOF51", NightId, 0);
        int sF, sE;
        int pending0 = RuleCore.EnvB466TimedPendingForTest;
        var own = Spawn(ctx, pool, shooter.Id, 0, out sF);
        int ownBase = own != null ? own.RangedAttackBase : 0, ownAtk0 = AttackOf(own);   // ⚠️ RangedAttack 投影此刻已被 -1；基础值读 RangedAttackBase
        Ok(armed && own != null && ownBase >= 2 && RangedOf(own) == ownBase - 1 && AttackOf(own) == ownAtk0 && RuleCore.EnvB466TimedPendingForTest == pending0 + 1,
           "ENV.NightAttack.friendlyTroopDeployedGets-1Ranged(until own next turn).meleeUntouched",
           "armed=" + armed + " shooter=" + shooter.Id + " base Ranged=" + ownBase + " after deploy=" + RangedOf(own) + " (expect " + (ownBase - 1) + ") melee " + ownAtk0 + "->" + AttackOf(own) + " timed pending +" + (RuleCore.EnvB466TimedPendingForTest - pending0));
        int rowsE = Rows();
        var foe = Spawn(ctx, pool, shooter.Id, 1, out sE);
        int foeBase = foe != null ? foe.RangedAttackBase : -1;
        Ok(foe != null && RangedOf(foe) == foeBase - 1 && RangedOf(own) == ownBase - 1 && RuleCore.EnvB466TimedPendingForTest == pending0 + 2 && Rows() - rowsE == 1,
           "ENV.NightAttack.enemyTroopDeployedGets-1Ranged.viaEnemyAbility.ownTroopStillDebuffed",
           "enemy shooter base Ranged=" + foeBase + " after deploy=" + RangedOf(foe) + " (expect " + (foeBase - 1) + ") own still=" + RangedOf(own) + " (expect " + (ownBase - 1) + ") dRows=" + (Rows() - rowsE) + " timed pending=" + RuleCore.EnvB466TimedPendingForTest);
        int exp0 = Expired();
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);   // Active 仍 0 → P0 next turn start
        Ok(RangedOf(own) == ownBase && RangedOf(foe) == foeBase - 1 && Expired() - exp0 == 1 && RuleCore.EnvB466TimedPendingForTest == pending0 + 1,
           "ENV.NightAttack.atP0NextTurnStart.ownTroopDebuffExpires.enemyTroopStillDebuffed",
           "after P0 BeginTurn own Ranged=" + RangedOf(own) + " (expect base " + ownBase + ") enemy Ranged=" + RangedOf(foe) + " (expect still " + (foeBase - 1) + ") expiredDelta=" + (Expired() - exp0) + " pending=" + RuleCore.EnvB466TimedPendingForTest);
        int exp1 = Expired();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);     // P0 EndTurn → Active=1
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);   // P1 next turn start → 摘 Side=1
        Ok(RangedOf(foe) == foeBase && Expired() - exp1 == 1 && RuleCore.EnvB466TimedPendingForTest == pending0,
           "ENV.NightAttack.atP1NextTurnStart.enemyTroopDebuffExpires.allPendingCleared",
           "after P1 BeginTurn enemy Ranged=" + RangedOf(foe) + " (expect base " + foeBase + ") expiredDelta=" + (Expired() - exp1) + " pending=" + RuleCore.EnvB466TimedPendingForTest + " (expect " + pending0 + ")");
        int rowsAfter = Rows();
        int sN; var later = Spawn(ctx, pool, shooter.Id, 0, out sN);
        Ok(later != null && RangedOf(later) == ownBase - 1 && EnchOf(ctx, 0, NightId) != null && Rows() - rowsAfter == 1,
           "ENV.NightAttack.persistentTemplate.debuffsLaterDeploymentsAgain",
           "later P0 deploy Ranged=" + RangedOf(later) + " (expect " + (ownBase - 1) + "; template 仍挂在 P0 督军，非 singleUse) dRows=" + (Rows() - rowsAfter));
    }

    // ==================================================================
    //  trigger 10 OtherCardPlayed
    // ==================================================================

    // TAU60 Electro-Static Interference：After a player plays a Stratagem, all other Stratagems cost 1 more this turn
    static void SectionElectroStatic(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46651);
        bool armed = Arm(ctx, env, "TAU60", ElectroId, 0);
        var play1 = AddHand(ctx, pool, 0, "UM32");
        var watchSpell0 = AddHand(ctx, pool, 0, "UM32");
        var watchUnit0 = AddHand(ctx, pool, 0, "UM6");
        AddHand(ctx, pool, 1, "UM32"); AddHand(ctx, pool, 1, "UM6");
        ctx.Players[0].Energy = 10; ctx.Players[1].Energy = 10;
        int rows0 = Rows();
        int rc = RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        int c0s = HandCost(ctx, 0, "UM32"), c0u = HandCost(ctx, 0, "UM6"), c1s = HandCost(ctx, 1, "UM32"), c1u = HandCost(ctx, 1, "UM6");
        Ok(armed && rc == RuleCodes.OK && c0s == 2 && c0u == 2 && c1s == 1 && c1u == 2 && Rows() - rows0 == 1,
           "ENV.ElectroStatic.P0playsStratagem.otherP0StratagemsCost+1thisTurn.troopsAndEnemyUntouched",
           "armed=" + armed + " PlayTactic(UM32 by P0) rc=" + rc + " | P0 remaining UM32(tactic) cost=" + c0s + " (expect 1+1=2) P0 UM6(unit) cost=" + c0u + " (expect 2) P1 UM32=" + c1s + " (expect 1) P1 UM6=" + c1u + " (expect 2) dRows=" + (Rows() - rows0));
        var ctx2 = Ctx(pool, 46652);
        bool armed2 = Arm(ctx2, env, "TAU60", ElectroId, 0);
        AddHand(ctx2, pool, 0, "UM32"); AddHand(ctx2, pool, 0, "UM6");
        AddHand(ctx2, pool, 1, "UM32"); AddHand(ctx2, pool, 1, "UM6");
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);   // Active 0→1
        AddHand(ctx2, pool, 1, "UM32");
        ctx2.Players[1].Energy = 10;
        int playIdx = ctx2.Players[1].Hand.Count - 1;
        int rows2 = Rows();
        int rc2 = RuleCore.PlayTactic(ctx2, 1, playIdx, -1); RuleCore.PumpActionQueues(ctx2);
        int c1s2 = HandCost(ctx2, 1, "UM32"), c1u2 = HandCost(ctx2, 1, "UM6"), c0s2 = HandCost(ctx2, 0, "UM32"), c0u2 = HandCost(ctx2, 0, "UM6");
        Ok(armed2 && rc2 == RuleCodes.OK && c1s2 == 2 && c1u2 == 2 && c0s2 == 1 && c0u2 == 2 && Rows() - rows2 == 1,
           "ENV.ElectroStatic.P1playsStratagem.enemyAbilityGivesP1OtherStratagemsCost+1.ownerUntouched",
           "armed=" + armed2 + " PlayTactic(UM32 by P1) rc=" + rc2 + " | P1 remaining UM32 cost=" + c1s2 + " (expect 2) P1 UM6=" + c1u2 + " (expect 2) P0 UM32=" + c0s2 + " (expect 1) P0 UM6=" + c0u2 + " (expect 2) dRows=" + (Rows() - rows2));
        var ctx3 = Ctx(pool, 46653);
        bool armed3 = Arm(ctx3, env, "TAU60", ElectroId, 0);
        AddHand(ctx3, pool, 0, "UM32"); AddHand(ctx3, pool, 1, "UM32");
        int rows3 = Rows();
        RuleCore.EndTurn(ctx3); RuleCore.PumpActionQueues(ctx3);
        Ok(armed3 && Rows() - rows3 == 0 && HandCost(ctx3, 0, "UM32") == 1 && HandCost(ctx3, 1, "UM32") == 1,
           "ENV.ElectroStatic.noCardPlayed.noCostChange",
           "armed=" + armed3 + " after EndTurn only: dRows=" + (Rows() - rows3) + " costs P0/P1 UM32=" + HandCost(ctx3, 0, "UM32") + "/" + HandCost(ctx3, 1, "UM32") + " (expect 1/1, 0 rows)");
    }

    // DA63 Void Combat：When a player plays a Stratagem, deal 1 damage to a random enemy (of that player)
    static void SectionVoidCombat(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46654);
        bool armed = Arm(ctx, env, "DA63", VoidCombatId, 0);
        int sA, sB;
        var a = Spawn(ctx, pool, "UM10", 0, out sA);
        var b = Spawn(ctx, pool, "UM10", 1, out sB);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        AddHand(ctx, pool, 0, "UM32"); AddHand(ctx, pool, 0, "UM32");
        ctx.Players[0].Energy = 10;
        int p0sum = HealthOf(h0) + HealthOf(a), p1sum = HealthOf(h1) + HealthOf(b);
        int rows0 = Rows();
        int rc = RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        int np0 = HealthOf(h0) + HealthOf(a), np1 = HealthOf(h1) + HealthOf(b);
        Ok(armed && rc == RuleCodes.OK && p0sum == np0 && p1sum - np1 == 1 && Rows() - rows0 == 1,
           "ENV.VoidCombat.P0playsStratagem.oneRandomP1UnitOrHeroTakes1.P0SideUntouched",
           "armed=" + armed + " rc=" + rc + " P0 hero/a hp " + p0sum + "->" + np0 + " (expect unchanged) P1 hero/b hp " + p1sum + "->" + np1 + " (expect -1; after hero=" + HealthOf(h1) + " b=" + HealthOf(b) + ") dRows=" + (Rows() - rows0));
        var ctx2 = Ctx(pool, 46655);
        bool armed2 = Arm(ctx2, env, "DA63", VoidCombatId, 0);
        int tA, tB;
        var a2 = Spawn(ctx2, pool, "UM10", 0, out tA);
        var b2 = Spawn(ctx2, pool, "UM10", 1, out tB);
        var g0 = ctx2.Players[0].Warlord; var g1 = ctx2.Players[1].Warlord;
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);   // Active→1
        AddHand(ctx2, pool, 1, "UM32");
        ctx2.Players[1].Energy = 10;
        int p0sum2 = HealthOf(g0) + HealthOf(a2), p1sum2 = HealthOf(g1) + HealthOf(b2);
        int rows2 = Rows();
        int rc2 = RuleCore.PlayTactic(ctx2, 1, 0, -1); RuleCore.PumpActionQueues(ctx2);
        int np0b = HealthOf(g0) + HealthOf(a2), np1b = HealthOf(g1) + HealthOf(b2);
        Ok(armed2 && rc2 == RuleCodes.OK && p0sum2 - np0b == 1 && p1sum2 == np1b && Rows() - rows2 == 1,
           "ENV.VoidCombat.P1playsStratagem.oneRandomP0UnitOrHeroTakes1.P1SideUntouched",
           "armed=" + armed2 + " rc=" + rc2 + " P0 hero/a hp " + p0sum2 + "->" + np0b + " (expect -1; after hero=" + HealthOf(g0) + " a=" + HealthOf(a2) + ") P1 hero/b hp " + p1sum2 + "->" + np1b + " (expect unchanged) dRows=" + (Rows() - rows2));
    }

    // TL59 Blazing Biomass：Whenever a player plays a Stratagem, a friendly random troop gains +1 Health
    static void SectionBlazingBiomass(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46656);
        bool armed = Arm(ctx, env, "TL59", BlazingId, 0);
        int sA, sB, sC, sD;
        var a = Spawn(ctx, pool, "UM10", 0, out sA);
        var b = Spawn(ctx, pool, "UM10", 0, out sB);
        var c = Spawn(ctx, pool, "UM10", 1, out sC);
        var d = Spawn(ctx, pool, "UM10", 1, out sD);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        AddHand(ctx, pool, 0, "UM32"); ctx.Players[0].Energy = 10;
        int rows0 = Rows();
        int rc = RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        int gain0 = (HealthOf(a) - 5) + (HealthOf(b) - 5) + (HealthOf(h0) - 30);
        int changed0 = (HealthOf(a) != 5 ? 1 : 0) + (HealthOf(b) != 5 ? 1 : 0);
        bool maxOk = (HealthOf(a) == 6 ? a.MaxHealth == 6 : true) && (HealthOf(b) == 6 ? b.MaxHealth == 6 : true);
        Ok(armed && rc == RuleCodes.OK && gain0 == 1 && changed0 == 1 && maxOk && HealthOf(h0) == 30 && HealthOf(c) == 5 && HealthOf(d) == 5 && HealthOf(h1) == 30 && Rows() - rows0 == 1,
           "ENV.BlazingBiomass.P0playsStratagem.oneRandomOwnTroopGets+1Health(current&max).heroAndEnemyUntouched",
           "armed=" + armed + " rc=" + rc + " P0 a=" + HealthOf(a) + "/" + (a != null ? a.MaxHealth : -1) + " b=" + HealthOf(b) + "/" + (b != null ? b.MaxHealth : -1) + " (expect one of a/b 6/6, other 5/5; gain=" + gain0 + " changed=" + changed0 + ") hero=" + HealthOf(h0) + " P1 c/d/hero=" + HealthOf(c) + "/" + HealthOf(d) + "/" + HealthOf(h1) + " dRows=" + (Rows() - rows0));
        var ctx2 = Ctx(pool, 46657);
        bool armed2 = Arm(ctx2, env, "TL59", BlazingId, 0);
        int tA, tB, tC, tD;
        var a2 = Spawn(ctx2, pool, "UM10", 0, out tA);
        var b2 = Spawn(ctx2, pool, "UM10", 0, out tB);
        var c2 = Spawn(ctx2, pool, "UM10", 1, out tC);
        var d2 = Spawn(ctx2, pool, "UM10", 1, out tD);
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);   // Active→1
        AddHand(ctx2, pool, 1, "UM32"); ctx2.Players[1].Energy = 10;
        int rows2 = Rows();
        int rc2 = RuleCore.PlayTactic(ctx2, 1, 0, -1); RuleCore.PumpActionQueues(ctx2);
        int gain1 = (HealthOf(c2) - 5) + (HealthOf(d2) - 5) + (HealthOf(ctx2.Players[1].Warlord) - 30);
        int changed1 = (HealthOf(c2) != 5 ? 1 : 0) + (HealthOf(d2) != 5 ? 1 : 0);
        Ok(armed2 && rc2 == RuleCodes.OK && gain1 == 1 && changed1 == 1 && HealthOf(a2) == 5 && HealthOf(b2) == 5 && HealthOf(ctx2.Players[0].Warlord) == 30 && Rows() - rows2 == 1,
           "ENV.BlazingBiomass.P1playsStratagem.oneRandomP1TroopGets+1Health.P0SideUntouched",
           "armed=" + armed2 + " rc=" + rc2 + " P1 c=" + HealthOf(c2) + "/" + (c2 != null ? c2.MaxHealth : -1) + " d=" + HealthOf(d2) + "/" + (d2 != null ? d2.MaxHealth : -1) + " (gain=" + gain1 + " changed=" + changed1 + "; expect one 6/6) P0 a/b/hero=" + HealthOf(a2) + "/" + HealthOf(b2) + "/" + HealthOf(ctx2.Players[0].Warlord) + " dRows=" + (Rows() - rows2));
    }

    // ==================================================================
    //  trigger 641 SpentAllMana
    // ==================================================================

    // AM65 Manufactorum Overdrive：Spending all Energy during a turn deals 2 damage to your Warlord
    static void SectionFactoriesOverdrive(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46661);
        bool armed = Arm(ctx, env, "AM65", FactoriesId, 0);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        int e0 = ctx.Players[0].Energy;
        int rows0 = Rows();
        int paid = RuleCore.SpendNormalMana(ctx, 0, e0, "B466ENV"); RuleCore.PumpActionQueues(ctx);
        Ok(armed && paid == e0 && ctx.Players[0].Energy == 0 && HealthOf(h0) == 28 && HealthOf(h1) == 30 && Rows() - rows0 == 1,
           "ENV.FactoriesOverdrive.P0spendsAllMana.ownWarlordTakes2ExactlyOnce.opponentUntouched",
           "armed=" + armed + " P0 Energy " + e0 + "->" + ctx.Players[0].Energy + " paid=" + paid + " | heroes P0/P1 30/30 -> " + HealthOf(h0) + "/" + HealthOf(h1) + " (expect 28/30) dRows=" + (Rows() - rows0) + " (expect 1 = only acting-matched ability ab0; 旧关键词路会把 ab0+ab1 都跑 ⇒ 两位督军各 -2 且 dRows=2)");
        var ctx2 = Ctx(pool, 46662);
        bool armed2 = Arm(ctx2, env, "AM65", FactoriesId, 0);
        var g0 = ctx2.Players[0].Warlord; var g1 = ctx2.Players[1].Warlord;
        int e1 = ctx2.Players[1].Energy;
        int rows2 = Rows();
        int paid2 = RuleCore.SpendNormalMana(ctx2, 1, e1, "B466ENV"); RuleCore.PumpActionQueues(ctx2);
        Ok(armed2 && paid2 == e1 && ctx2.Players[1].Energy == 0 && HealthOf(g0) == 30 && HealthOf(g1) == 28 && Rows() - rows2 == 1,
           "ENV.FactoriesOverdrive.P1spendsAllMana.enemyActingAbilityHitsP1WarlordOnly.P0Untouched",
           "armed=" + armed2 + " P1 Energy " + e1 + "->" + ctx2.Players[1].Energy + " | heroes P0/P1 30/30 -> " + HealthOf(g0) + "/" + HealthOf(g1) + " (expect 30/28) dRows=" + (Rows() - rows2));
        var ctx3 = Ctx(pool, 46663);
        bool armed3 = Arm(ctx3, env, "AM65", FactoriesId, 0);
        var k0 = ctx3.Players[0].Warlord; var k1 = ctx3.Players[1].Warlord;
        int e3 = ctx3.Players[0].Energy;
        int rows3 = Rows();
        int paid3 = RuleCore.SpendNormalMana(ctx3, 0, e3 > 1 ? e3 - 1 : 1, "B466ENV"); RuleCore.PumpActionQueues(ctx3);
        Ok(armed3 && ctx3.Players[0].Energy >= 1 && HealthOf(k0) == 30 && HealthOf(k1) == 30 && Rows() - rows3 == 0,
           "ENV.FactoriesOverdrive.spendLeavingEnergy.noTrigger",
           "armed=" + armed3 + " Energy before=" + e3 + " paid=" + paid3 + " left=" + ctx3.Players[0].Energy + " heroes=" + HealthOf(k0) + "/" + HealthOf(k1) + " (expect 30/30) dRows=" + (Rows() - rows3) + " (expect 0)");
    }

    // ==================================================================
    //  trigger 15 PlayedThirdCardInTurn
    // ==================================================================

    // DA62 Asteroid Zone：When a player plays a third card in a single turn, deal 1-3 damage to a random unit
    static void SectionAsteroidZone(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46671);
        bool armed = Arm(ctx, env, "DA62", AsteroidId, 0);
        int sA, sB;
        var a = Spawn(ctx, pool, "UM10", 0, out sA);
        var b = Spawn(ctx, pool, "UM10", 1, out sB);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        for (int i = 0; i < 4; i++) AddHand(ctx, pool, 0, "UM32");
        ctx.Players[0].Energy = 10; ctx.Players[1].Energy = 10;
        Func<int> sum = delegate { return HealthOf(h0) + HealthOf(h1) + HealthOf(a) + HealthOf(b); };
        int start = sum(); int rows0 = Rows();
        int rc1 = RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        int rc2 = RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        int afterTwo = sum(); int rowsTwo = Rows();
        Ok(armed && rc1 == RuleCodes.OK && rc2 == RuleCodes.OK && afterTwo == start && rowsTwo == rows0,
           "ENV.AsteroidZone.afterTwoCards.noTrigger.noDamage",
           "armed=" + armed + " rc=" + rc1 + "/" + rc2 + " total hp " + start + "->" + afterTwo + " (expect unchanged) dRows=" + (rowsTwo - rows0));
        int rc3 = RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        int loss3 = start - sum();
        int changed3 = (HealthOf(h0) != 30 ? 1 : 0) + (HealthOf(h1) != 30 ? 1 : 0) + (HealthOf(a) != 5 ? 1 : 0) + (HealthOf(b) != 5 ? 1 : 0);
        Ok(rc3 == RuleCodes.OK && loss3 >= 1 && loss3 <= 3 && changed3 == 1 && Rows() - rowsTwo == 1,
           "ENV.AsteroidZone.thirdCard.oneRandomUnitTakes1to3ExactlyOnce",
           "rc3=" + rc3 + " total hp loss=" + loss3 + " (expect 1..3) changedUnits=" + changed3 + " (expect exactly 1; after hero P0/P1=" + HealthOf(h0) + "/" + HealthOf(h1) + " minions P0/P1=" + HealthOf(a) + "/" + HealthOf(b) + ") dRows=" + (Rows() - rowsTwo) + " (expect 1)");
        int before4 = sum(); int rows3 = Rows();
        int rc4 = RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        Ok(rc4 == RuleCodes.OK && sum() == before4 && Rows() == rows3,
           "ENV.AsteroidZone.fourthCard.noTrigger(original gate CardsPlayedInTurn==3 not >=3)",
           "rc4=" + rc4 + " total hp " + before4 + "->" + sum() + " (expect unchanged) dRows=" + (Rows() - rows3) + " (expect 0)");
    }

    // EC64 Empyric Rift：When a player plays a third card in a single turn, their warlord takes 1 damage and their opponent draws a card
    static void SectionEmpyricRift(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46672);
        bool armed = Arm(ctx, env, "EC64", EmpyricRiftId, 0);
        StockDeck(ctx, pool, 1, 4);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        for (int i = 0; i < 3; i++) AddHand(ctx, pool, 0, "UM32");
        ctx.Players[0].Energy = 10;
        int rows0 = Rows();
        RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        bool firstTwoClean = HealthOf(h0) == 30 && HealthOf(h1) == 30 && ctx.Players[1].Hand.Count == 0 && Rows() == rows0;
        int rowsTwo = Rows();
        RuleCore.PlayTactic(ctx, 0, 0, -1); RuleCore.PumpActionQueues(ctx);
        Ok(armed && firstTwoClean && HealthOf(h0) == 29 && HealthOf(h1) == 30 && ctx.Players[1].Hand.Count == 1 && ctx.Players[1].Deck.Count == 3 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Deck.Count == 0 && Rows() - rowsTwo == 2,
           "ENV.EmpyricRift.P0playsThirdCard.ownWarlordTakes1.opponentDraws1.otherAbilityNotRun",
           "armed=" + armed + " firstTwoClean=" + firstTwoClean + " | after 3rd P0 card: heroes P0/P1 30/30 -> " + HealthOf(h0) + "/" + HealthOf(h1) + " (expect 29/30) P1 hand/deck=" + ctx.Players[1].Hand.Count + "/" + ctx.Players[1].Deck.Count + " (expect 1/3) P0 hand/deck=" + ctx.Players[0].Hand.Count + "/" + ctx.Players[0].Deck.Count + " (expect 0/0) dRows=" + (Rows() - rowsTwo) + " (expect 2 = ab0.lg0 ca10 + ab0.lg1 ca0；旧路 4 行全跑 ⇒ 两位督军各 -1、双方各抽 1)");
        var ctx2 = Ctx(pool, 46673);
        bool armed2 = Arm(ctx2, env, "EC64", EmpyricRiftId, 0);
        StockDeck(ctx2, pool, 0, 4);
        var g0 = ctx2.Players[0].Warlord; var g1 = ctx2.Players[1].Warlord;
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);   // Active 0→1
        for (int i = 0; i < 3; i++) AddHand(ctx2, pool, 1, "UM32");
        ctx2.Players[1].Energy = 10;
        int rows2 = Rows();
        RuleCore.PlayTactic(ctx2, 1, 0, -1); RuleCore.PumpActionQueues(ctx2);
        RuleCore.PlayTactic(ctx2, 1, 0, -1); RuleCore.PumpActionQueues(ctx2);
        bool firstTwoClean2 = HealthOf(g0) == 30 && HealthOf(g1) == 30 && ctx2.Players[0].Hand.Count == 0 && Rows() == rows2;
        int rowsTwo2 = Rows();
        RuleCore.PlayTactic(ctx2, 1, 0, -1); RuleCore.PumpActionQueues(ctx2);
        Ok(armed2 && firstTwoClean2 && HealthOf(g0) == 30 && HealthOf(g1) == 29 && ctx2.Players[0].Hand.Count == 1 && ctx2.Players[0].Deck.Count == 3 && ctx2.Players[1].Hand.Count == 0 && Rows() - rowsTwo2 == 2,
           "ENV.EmpyricRift.P1playsThirdCardOnOwnTurn.enemyAbility.p1WarlordTakes1.p0Draws1",
           "armed=" + armed2 + " firstTwoClean=" + firstTwoClean2 + " | after 3rd P1 card: heroes P0/P1 30/30 -> " + HealthOf(g0) + "/" + HealthOf(g1) + " (expect 30/29) P0 hand/deck=" + ctx2.Players[0].Hand.Count + "/" + ctx2.Players[0].Deck.Count + " (expect 1/3) P1 hand=" + ctx2.Players[1].Hand.Count + " (expect 0) dRows=" + (Rows() - rowsTwo2) + " (expect 2 = ab1.lg0 + ab1.lg1)");
    }

    // ==================================================================
    //  Round2 · trigger 190 Cacophonic Surge（EC62）· trigger 20 Everstorm（SW64）· trigger 240 Acid Rain（TL57）· trigger 280 Dust Storm（GOF50）
    // ==================================================================

    // EC62 Cacophonic Surge：When a troop is deployed, it gets Melee attack -1 until its next turn
    //   truth ability 级 targetCriteria={friendlyUnits:1,includeMinions:1} 未设 targetsAffected ⇒ 0=any ⇒ 原版 FilterMethods.CheckIfMeetsCriteria 头两句直接 return 1（不看其余格）；
    //   ab0 acting friendlyUnits+includeMinions · buffEffect untilPlayerTurnStart（melee -1）；ab1 acting enemyUnits+includeMinions · untilEnemyTurnStart。
    static void SectionCacophonicSurge(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46688);
        bool armed = Arm(ctx, env, "EC62", CacophonicId, 0);
        int pending0 = RuleCore.EnvB466TimedPendingForTest;
        int s1; var own = Spawn(ctx, pool, "UM6", 0, out s1);
        int ownBase = own != null ? own.AttackBase : 0;   // Attack 投影此时已被 -1，基础近战读 AttackBase
        int ownRng = RangedOf(own);
        int rowsA = Rows();
        Ok(armed && own != null && ownBase == 2 && AttackOf(own) == ownBase - 1 && RangedOf(own) == ownRng && RangedOf(own) == 2 && RuleCore.EnvB466TimedPendingForTest == pending0 + 1,
           "ENV.CacophonicSurge.friendlyTroopDeployedGets-1Melee(untilOwnNextTurn).rangedUntouched.abilityTargetTa0AnyPasses",
           "armed=" + armed + " UM6 base melee=" + ownBase + " after deploy=" + AttackOf(own) + " (expect 1) ranged stays " + ownRng + "->" + RangedOf(own) + " (expect 2) timed pending +" + (RuleCore.EnvB466TimedPendingForTest - pending0));
        int rowsE = Rows();
        int s2; var foe = Spawn(ctx, pool, "UM6", 1, out s2);
        int foeBase = foe != null ? foe.AttackBase : 0;
        Ok(foe != null && AttackOf(foe) == foeBase - 1 && AttackOf(own) == ownBase - 1 && RangedOf(foe) == 2 && RuleCore.EnvB466TimedPendingForTest == pending0 + 2 && Rows() - rowsE == 1,
           "ENV.CacophonicSurge.enemyTroopDeployedGets-1Melee.viaEnemyAbility.ownTroopStillDebuffed",
           "enemy UM6 base melee=" + foeBase + " after deploy=" + AttackOf(foe) + " (expect 1) own still=" + AttackOf(own) + " (expect 1) enemy ranged=" + RangedOf(foe) + " (expect 2) dRows=" + (Rows() - rowsE) + " timed pending=" + RuleCore.EnvB466TimedPendingForTest);
        StockDeck(ctx, pool, 0, 1); StockDeck(ctx, pool, 1, 1);
        int exp0 = Expired();
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);   // Active 仍 0 → P0 next turn start
        Ok(AttackOf(own) == ownBase && AttackOf(foe) == foeBase - 1 && Expired() - exp0 == 1 && RuleCore.EnvB466TimedPendingForTest == pending0 + 1,
           "ENV.CacophonicSurge.atP0NextTurnStart.ownMeleeRestored.enemyStillDebuffed",
           "after P0 BeginTurn own Attack=" + AttackOf(own) + " (expect base " + ownBase + ") enemy Attack=" + AttackOf(foe) + " (expect still " + (foeBase - 1) + ") expiredDelta=" + (Expired() - exp0) + " pending=" + RuleCore.EnvB466TimedPendingForTest);
        int exp1 = Expired();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);   // P1 next turn start
        Ok(AttackOf(foe) == foeBase && Expired() - exp1 == 1 && RuleCore.EnvB466TimedPendingForTest == pending0,
           "ENV.CacophonicSurge.atP1NextTurnStart.enemyMeleeRestored.allPendingCleared",
           "after P1 BeginTurn enemy Attack=" + AttackOf(foe) + " (expect base " + foeBase + ") expiredDelta=" + (Expired() - exp1) + " pending=" + RuleCore.EnvB466TimedPendingForTest + " (expect " + pending0 + ")");
        int rowsAfter = Rows();
        int sN; var later = Spawn(ctx, pool, "UM6", 0, out sN);
        Ok(later != null && AttackOf(later) == later.AttackBase - 1 && EnchOf(ctx, 0, CacophonicId) != null && Rows() - rowsAfter == 1 && rowsA >= 0,
           "ENV.CacophonicSurge.persistentTemplate.debuffsLaterDeploymentsAgain",
           "later P0 deploy UM6 base melee=" + (later != null ? later.AttackBase : -1) + " after deploy=" + AttackOf(later) + " (expect base-1=1) template still attached=" + (EnchOf(ctx, 0, CacophonicId) != null) + " dRows=" + (Rows() - rowsAfter));
    }

    // SW64 Everstorm：All units have Ranged attack -1, down to a minimum of 1（WhileInPlay(20) 常驻属性层；Auras.RecomposeCore 每动作边界先清后重挂）
    static void SectionEverstorm(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46686);
        bool armed = Arm(ctx, env, "SW64", EverstormId, 0);
        int s1, s2, s3;
        var u6 = Spawn(ctx, pool, "UM6", 0, out s1);        // atk2 / ranged2 / hp3 → ranged 2→1
        var ash = Spawn(ctx, pool, "ASH83", 1, out s2);      // atk5 / ranged6 / hp6 → ranged 6→5
        var am67 = Spawn(ctx, pool, "AM67", 1, out s3);      // atk0 / ranged1 / hp3 → 下限：仍 1
        bool first = armed && u6 != null && ash != null && am67 != null
                  && RangedOf(u6) == 1 && AttackOf(u6) == 2
                  && RangedOf(ash) == 5 && AttackOf(ash) == 5
                  && RangedOf(am67) == 1 && AttackOf(am67) == 0;
        Ok(first, "ENV.Everstorm.whileInPlay.allUnitsRanged-1(minimum1).meleeUntouched",
           "armed=" + armed + " UM6 atk/rng=" + AttackOf(u6) + "/" + RangedOf(u6) + " (expect 2/1 from 2/2) ASH83 atk/rng=" + AttackOf(ash) + "/" + RangedOf(ash) + " (expect 5/5 from 5/6) AM67 atk/rng=" + AttackOf(am67) + "/" + RangedOf(am67) + " (expect 0/1 floor stays 1)");
        // 再一个动作边界（再部署一个单位 → 多个 Recompose/Refresh 边界）：修饰被清后重挂一份，不叠加成 -2；新单位也被罩住
        int s4; var u6b = Spawn(ctx, pool, "UM6", 1, out s4);
        Ok(first && u6b != null && RangedOf(u6) == 1 && RangedOf(ash) == 5 && RangedOf(u6b) == 1 && RangedOf(am67) == 1 && AttackOf(u6b) == 2,
           "ENV.Everstorm.everyActionBoundaryRemovesOldExtrinsicAndReaddsOnce.noStacking.newUnitCovered",
           "after another Deploy boundary: UM6(P0) rng=" + RangedOf(u6) + " (expect still 1, not 0) ASH83 rng=" + RangedOf(ash) + " (expect 5) new UM6(P1) atk/rng=" + AttackOf(u6b) + "/" + RangedOf(u6b) + " (expect 2/1) AM67 rng=" + RangedOf(am67) + " (expect 1)");
        // 摘掉载体上的 Everstorm 模板 → 下一次边界整份收回，全部恢复基础值；之后新部署也不再被减
        var tmpl = ctx.FindEnchantmentTemplate(EverstormId);
        int removed = tmpl != null && ctx.Players[0].Warlord != null && ctx.Players[0].Warlord.Instance != null ? Enchantments.RemoveByCard(ctx, ctx.Players[0].Warlord.Instance, tmpl) : 0;
        int s5; var fresh = Spawn(ctx, pool, "UM6", 1, out s5);
        Ok(removed == 1 && EnchOf(ctx, 0, EverstormId) == null && RangedOf(u6) == 2 && RangedOf(ash) == 6 && RangedOf(u6b) == 2 && RangedOf(am67) == 1 && fresh != null && RangedOf(fresh) == 2 && AttackOf(u6) == 2 && AttackOf(ash) == 5,
           "ENV.Everstorm.templateRemoved.grantsWithdrawnOnNextBoundary.allRangedRestored",
           "removed=" + removed + " | after removal+next deploy boundary: UM6(P0) rng=" + RangedOf(u6) + " (expect 2) ASH83 rng=" + RangedOf(ash) + " (expect 6) UM6b rng=" + RangedOf(u6b) + " (expect 2) AM67 rng=" + RangedOf(am67) + " (expect 1) fresh UM6 rng=" + RangedOf(fresh) + " (expect 2) melee UM6/ASH83=" + AttackOf(u6) + "/" + AttackOf(ash) + " (expect 2/5 unchanged)");
    }

    // TL57 Acid Rain：All troops have vulnerable 1（WhileInPlayVariable(240) 常驻关键词层；双方部队、不含督军/残骸）
    static void SectionAcidRain(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46687);
        bool armed = Arm(ctx, env, "TL57", AcidRainId, 0);
        int s1, s2;
        var u6 = Spawn(ctx, pool, "UM6", 0, out s1);       // 3 hp
        var u10 = Spawn(ctx, pool, "UM10", 1, out s2);     // 5 hp
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool aura = armed && u6 != null && u10 != null && RuleCore.VulnerableRaw(u6) == 1 && RuleCore.VulnerableRaw(u10) == 1 && u6.Has("vulnerable") && u10.Has("vulnerable")
                 && RuleCore.VulnerableRaw(h0) == 0 && RuleCore.VulnerableRaw(h1) == 0 && !h0.Has("vulnerable") && !h1.Has("vulnerable");
        Ok(aura, "ENV.AcidRain.whileInPlay.allTroopsBothSidesGetVulnerable1.heroesExcluded",
           "armed=" + armed + " P0 UM6 VulnerableRaw=" + RuleCore.VulnerableRaw(u6) + " (expect 1) P1 UM10 raw=" + RuleCore.VulnerableRaw(u10) + " (expect 1) heroes raw P0/P1=" + RuleCore.VulnerableRaw(h0) + "/" + RuleCore.VulnerableRaw(h1) + " (expect 0/0) hero.Has=" + h0.Has("vulnerable") + "/" + h1.Has("vulnerable"));
        // 易伤真生效：对 3 血 UM6 只造成 1 点基础伤害 → 易伤 1 追加 1 ⇒ 实际掉 2（3→1）
        int hp0 = HealthOf(u6);
        RuleCore.ApplyDamage(ctx, u6, 1, "B466ENV"); RuleCore.PumpActionQueues(ctx);
        int loss = hp0 - HealthOf(u6);
        Ok(aura && loss == 2 && HealthOf(u6) == 1 && RuleCore.VulnerableRaw(u6) == 1,
           "ENV.AcidRain.vulnerable1.oneBaseDamageTo3hpTroopDeals2Total",
           "UM6 hp 3 -> " + HealthOf(u6) + " (base damage 1 + vulnerable raw " + RuleCore.VulnerableRaw(u6) + " ⇒ loss=" + loss + ", expect 2 / hp 1)");
        var tmpl = ctx.FindEnchantmentTemplate(AcidRainId);
        int removed = tmpl != null && h0.Instance != null ? Enchantments.RemoveByCard(ctx, h0.Instance, tmpl) : 0;
        int s3; var fresh = Spawn(ctx, pool, "UM6", 1, out s3);
        Ok(removed == 1 && EnchOf(ctx, 0, AcidRainId) == null && RuleCore.VulnerableRaw(u6) == 0 && RuleCore.VulnerableRaw(u10) == 0 && RuleCore.VulnerableRaw(fresh) == 0 && !u10.Has("vulnerable") && !u6.Has("vulnerable") && RuleCore.VulnerableRaw(h1) == 0,
           "ENV.AcidRain.templateRemoved.grantsWithdrawnOnNextBoundary.allTroopsRestored",
           "removed=" + removed + " | after removal+next deploy boundary: raw u6/u10/fresh=" + RuleCore.VulnerableRaw(u6) + "/" + RuleCore.VulnerableRaw(u10) + "/" + RuleCore.VulnerableRaw(fresh) + " (expect 0/0/0) u10.Has=" + u10.Has("vulnerable") + " u6 hp stays " + HealthOf(u6));
    }

    // GOF50 Dust Storm：When a troop attacks, it has a 25% chance of attacking a random enemy
    //   真实 DeclareAttack：gate 每 attack 掷一次 GetRandomInt(0,100)<25（CheckUnitsCancellingAttack）；过闸 → 取消原攻击 + 既有 ca236→DeclareAttackCore(forced:true) 重定向到载体视角随机敌人；未过闸 → 原攻击照常打选定目标。
    static void DustStormTrial(List<CardDef> pool, List<CardDef> env, int seed, bool attachEnv, out bool visibleRedirect, out bool bad, out bool armed, out int rc, out string detail)
    {
        visibleRedirect = false; bad = false; armed = false; rc = -999; detail = "";
        var ctx = Ctx(pool, seed);
        armed = attachEnv ? Arm(ctx, env, "GOF50", DustStormId, 0) : true;   // attachEnv=false = 同夹具无环境对照
        int sA, sB, sC;
        var atk = Spawn(ctx, pool, "UM6", 0, out sA);     // atk2 / rng2 / hp3
        var b = Spawn(ctx, pool, "UM6", 1, out sB);       // chosen target
        var c = Spawn(ctx, pool, "UM6", 1, out sC);       // alternate random enemy
        if (!armed || atk == null || b == null || c == null) { bad = true; detail = "setup armed=" + armed; return; }
        // 新部署单位默认带召唤病：`RefreshForNewTurn/RecomputeActAndAttack` 会置 `CannotAttackThisTurn = displaySummonSickness`（RuleCore.cs:3653/3723），
        // `CanAttackNow` 末尾 `if (u.CannotAttackThisTurn) return ErrNoAttack(7)`。夹具把攻击者标成「本回合可行动」（等价于已越过召唤病的新回合状态）。
        atk.SummonSickness = false; atk.Exhausted = false; atk.AttacksThisTurn = 0; atk.CannotAttackThisTurn = false;
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        int dmg = AttackOf(atk);
        int h0a = HealthOf(h0), h1a = HealthOf(h1), aa = HealthOf(atk), ba = HealthOf(b), ca = HealthOf(c);
        rc = RuleCore.DeclareAttack(ctx, 0, sA, 1, sB, false);
        RuleCore.PumpActionQueues(ctx);
        int dH0 = h0a - HealthOf(h0), dH1 = h1a - HealthOf(h1), dA = aa - HealthOf(atk), dB = ba - HealthOf(b), dC = ca - HealthOf(c);
        int hits = (dH1 == dmg ? 1 : 0) + (dB == dmg ? 1 : 0) + (dC == dmg ? 1 : 0);
        bool valid = dmg == 2 && dH1 >= 0 && dB >= 0 && dC >= 0 && dH1 + dB + dC == dmg && hits == 1 && HealthOf(h0) == h0a;
        bad = rc != RuleCodes.OK || !valid;
        visibleRedirect = valid && dB == 0 && (dH1 == dmg || dC == dmg);   // 没打选定目标而打了另一名随机敌人 ⇒ 必然经过重定向
        detail = "rc=" + rc + " atk dmg=" + dmg + " P1 losses hero/B/C=" + dH1 + "/" + dB + "/" + dC + " attackerLoss=" + dA;
    }

    static void SectionDustStorm(List<CardDef> pool, List<CardDef> env)
    {
        const int N = 150;
        int visible = 0, bad = 0, unarmed = 0;
        string firstBad = "";
        int rows0 = Rows();
        for (int i = 0; i < N; i++)
        {
            bool vis, isBad, armed; int rc; string detail;
            DustStormTrial(pool, env, 46900 + i, true, out vis, out isBad, out armed, out rc, out detail);
            if (!armed) unarmed++;
            if (isBad) { bad++; if (firstBad == "") firstBad = "seed=" + (46900 + i) + " " + detail; }
            if (vis) visible++;
        }
        int rowsDelta = Rows() - rows0;
        // 同夹具无环境对照：不 Arm DustStorm，同一 DeclareAttack 必 OK 且正常命中选定目标 B（损失恰2；攻方吃 B 的 2 点反击）
        bool ctlVis, ctlBad, ctlArmed; int ctlRc; string ctlDetail;
        DustStormTrial(pool, env, 46900, false, out ctlVis, out ctlBad, out ctlArmed, out ctlRc, out ctlDetail);
        bool ctlOk = ctlArmed && ctlRc == RuleCodes.OK && !ctlBad && !ctlVis;
        Ok(ctlOk, "CONTROL.DustStorm.noEnvAttached.sameFixture.DeclareAttackOK.normalHitChosenTargetOnly",
           "no-env control seed46900: rc=" + ctlRc + " (expect 0=OK) invariantBad=" + ctlBad + " visibleRedirect=" + ctlVis + " (expect false → chosen target B lost2) " + ctlDetail);
        Ok(unarmed == 0 && bad == 0 && visible >= 1 && visible < N,
           "ENV.DustStorm.attackDeclared.ca236Redirect.WorksOnSomeSeedsInvariantsHoldOnAll(false-positive0)",
           "N=" + N + " fixed seeds 46900..47049: visibleRedirect(chosen target untouched, another random enemy of carrier took exactly attacker dmg2)=" + visible + " (expect >=1, ≈N*25%*2/3=25) bad=" + bad + " unarmed=" + unarmed + " dRows=" + rowsDelta + " (redirects*rows; expect >= visible) " + (firstBad == "" ? "" : "firstBad: " + firstBad));
        Obs("ENV.DustStorm.attackDeclared.detail", "visible redirect trials=" + visible + "/" + N + "；其余局要么 25% 未过闸走原攻击命中选定目标 B（3→1），要么过闸后 ca236 随机恰好仍选中 B（与普通攻击同读数）。所有局 P1 侧恰一名（hero/B/C）损失 2 点、P0 督军不动。τ=25% 单次掷；ResolveCancelAttack ignoreRandomTrigger=1 不重掷。dRows 增量=" + rowsDelta);
    }

    // ==================================================================
    //  Round3 · SOR62 Raging Storm raw 环境卡自身 `trigger0 → chosenAbility 0 drawCard`（原版动态 oracle 已证）
    // ==================================================================
    //  真实入口 ApplyEnv → RunAbilityOfAnotherCard(ops 空) → RunGrantedEnvAbility → 新增 RunOwnDrawCardEnvRowsOfCard → 既有 RunDrawCardRowOfEnchantment（pa Both ⇒ 双方各 Draw1）。
    //  原版动态真值：env.apply SOR62 后 P0 手+1/牌库-1、P1 同（Both）；activeEnchantments P0/P1 皆空（不挂 ef43a236，也不挂 2ef404c4）。
    static void SectionRagingStormRaw(List<CardDef> pool, List<CardDef> env)
    {
        // A) P0 应用：双方各抽 1；不挂任何附魔；dRows=2
        var ctx = Ctx(pool, 46910);
        StockDeck(ctx, pool, 0, 4); StockDeck(ctx, pool, 1, 4);
        int rows0 = Rows();
        bool ran = ApplyEnv(ctx, env, "SOR62", 0);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        int ae0 = h0.Instance != null ? h0.Instance.ActiveEnchantments.Count : -1;
        int ae1 = h1.Instance != null ? h1.Instance.ActiveEnchantments.Count : -1;
        bool okA = ran && ctx.Players[0].Hand.Count == 1 && ctx.Players[0].Deck.Count == 3 && ctx.Players[1].Hand.Count == 1 && ctx.Players[1].Deck.Count == 3
                && ae0 == 0 && ae1 == 0 && EnchOf(ctx, 0, RagingStormOwnId) == null && EnchOf(ctx, 1, RagingStormOwnId) == null
                && EnchOf(ctx, 0, RagingStormGrantedId) == null && EnchOf(ctx, 1, RagingStormGrantedId) == null && Rows() - rows0 == 2;
        Ok(okA, "ENV.SOR62RagingStorm.applyByP0.bothPlayersDrawExactly1.noEnchantmentAttached",
           "ran=" + ran + " | hands P0/P1=" + ctx.Players[0].Hand.Count + "/" + ctx.Players[1].Hand.Count + " (expect 1/1) decks=" + ctx.Players[0].Deck.Count + "/" + ctx.Players[1].Deck.Count + " (expect 3/3 from 4/4) ActiveEnchantments counts=" + ae0 + "/" + ae1 + " (expect 0/0; ef43a236 & 2ef404c4 absent both heroes) dRows=" + (Rows() - rows0) + " (expect 2 = 双方各实际抽到1张)");
        // B) 再走一个真实动作边界（DeployFree）：仍无任何附魔被挂上（不是延迟挂载）
        int sA; var spawned = Spawn(ctx, pool, "UM6", 0, out sA);
        int ae0b = h0.Instance != null ? h0.Instance.ActiveEnchantments.Count : -1;
        int ae1b = h1.Instance != null ? h1.Instance.ActiveEnchantments.Count : -1;
        Ok(okA && spawned != null && ae0b == 0 && ae1b == 0 && ctx.Players[0].Hand.Count == 1 && Rows() - rows0 == 2,
           "ENV.RagingStorm.ef43a236And2ef404c4.neverAttachedAfterRawApplyAndActionBoundary",
           "after DeployFree boundary: ActiveEnchantments counts P0/P1=" + ae0b + "/" + ae1b + " (expect still 0/0 — raw SOR62 的 ca0 不产生 AddEffect，ef43a236 模板行只是死数据；2ef404c4 仅由该 ca30 生成) hands P0=" + ctx.Players[0].Hand.Count + " dRows stays " + (Rows() - rows0));
        // C) 由 P1 应用（acting/owner=1）：pa Both 与 owner 无关，仍双方各抽1、无附魔
        var ctx2 = Ctx(pool, 46911);
        StockDeck(ctx2, pool, 0, 4); StockDeck(ctx2, pool, 1, 4);
        int rows2 = Rows();
        bool ran2 = ApplyEnv(ctx2, env, "SOR62", 1);
        int be0 = ctx2.Players[0].Warlord.Instance.ActiveEnchantments.Count, be1 = ctx2.Players[1].Warlord.Instance.ActiveEnchantments.Count;
        Ok(ran2 && ctx2.Players[0].Hand.Count == 1 && ctx2.Players[0].Deck.Count == 3 && ctx2.Players[1].Hand.Count == 1 && ctx2.Players[1].Deck.Count == 3 && be0 == 0 && be1 == 0 && Rows() - rows2 == 2,
           "ENV.SOR62RagingStorm.applyByP1.sameBothPlayersDraw1.ownerIndependentNoEnchant",
           "ran=" + ran2 + " hands P0/P1=" + ctx2.Players[0].Hand.Count + "/" + ctx2.Players[1].Hand.Count + " (expect 1/1) decks=" + ctx2.Players[0].Deck.Count + "/" + ctx2.Players[1].Deck.Count + " (expect 3/3) enchCounts=" + be0 + "/" + be1 + " dRows=" + (Rows() - rows2));
        // D) 负例/边界：P1 牌库为空 → 仍走既有 Draw 规则：P1 不進手牌、疲劳1对督军1点伤害（30→29）；P0 正常抽1
        var ctx3 = Ctx(pool, 46912);
        StockDeck(ctx3, pool, 0, 2);   // P1 Deck empty; hands cleared by Ctx
        int rows3 = Rows();
        var g0 = ctx3.Players[0].Warlord; var g1 = ctx3.Players[1].Warlord;
        int hp0Before = HealthOf(g0), hp1Before = HealthOf(g1), fat1Before = ctx3.Players[1].Fatigue;
        bool ran3 = ApplyEnv(ctx3, env, "SOR62", 0);
        // 既有 RuleCore.Draw 空牌库：ps.Fatigue++ 后 ApplyFatigueDamage(warlord, ps.Fatigue)；合成督军无甲无易伤 ⇒ 期望损失 = fat1Before+1（不假定初始疲劳值，按前后值算）
        int expLossP1 = fat1Before + 1;
        Ok(ran3 && ctx3.Players[0].Hand.Count == 1 && ctx3.Players[0].Deck.Count == 1 && HealthOf(g0) == hp0Before && ctx3.Players[1].Hand.Count == 0 && ctx3.Players[1].Deck.Count == 0 && HealthOf(g1) == hp1Before - expLossP1 && Rows() - rows3 == 2,
           "ENV.SOR62RagingStorm.emptyDeckP1.existingDrawRules.fatigueDamageNoCard.P0NormalDraw",
           "ran=" + ran3 + " P0 hand/deck/hp=" + ctx3.Players[0].Hand.Count + "/" + ctx3.Players[0].Deck.Count + "/" + HealthOf(g0) + " (expect 1/1, hp stays " + hp0Before + ") P1 hand/deck/hp=" + ctx3.Players[1].Hand.Count + "/" + ctx3.Players[1].Deck.Count + "/" + HealthOf(g1) + " (expect 0/0, hp " + hp1Before + " - (Fatigue " + fat1Before + "+1) = " + (hp1Before - expLossP1) + " = 既有 Draw 空牌库疲劳规则) dRows=" + (Rows() - rows3) + " (2 draw attempts performed; drawn count = calls incl fatigue side per RunDrawCardRow)");
        // E) 不误伤其它环境卡：TAU60 仍只挂自己的模板、不抽牌（无 ca0 行 ⇒ RunOwnDrawCardEnvRowsOfCard 返回0）
        var ctx4 = Ctx(pool, 46913);
        StockDeck(ctx4, pool, 0, 2); StockDeck(ctx4, pool, 1, 2);
        int rows4 = Rows();
        bool ran4 = ApplyEnv(ctx4, env, "TAU60", 0);
        Ok(ran4 && ctx4.Players[0].Hand.Count == 0 && ctx4.Players[0].Deck.Count == 2 && ctx4.Players[1].Hand.Count == 0 && ctx4.Players[1].Deck.Count == 2 && EnchOf(ctx4, 0, ElectroId) != null && ctx4.Players[0].Warlord.Instance.ActiveEnchantments.Count == 1 && Rows() == rows4,
           "ENV.SOR62RawDraw.onlySOR62.notAppliedToOtherEnvCards.TAU60StillAttachesOnly.doesNotDraw",
           "ran=" + ran4 + " TAU60: hands P0/P1=" + ctx4.Players[0].Hand.Count + "/" + ctx4.Players[1].Hand.Count + " (expect 0/0) decks=" + ctx4.Players[0].Deck.Count + "/" + ctx4.Players[1].Deck.Count + " (expect 2/2 untouched) enchant counts P0=" + ctx4.Players[0].Warlord.Instance.ActiveEnchantments.Count + " (expect 1 = Electro-Static only) dRows=" + (Rows() - rows4) + " (expect 0)");
    }

    // ==================================================================
    //  GAPS（明确不派发 / 不可达，只记录不计 pass/fail）
    // ==================================================================
    static void SectionGaps(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46681);
        bool armed = Arm(ctx, env, "SOR62", RagingStormOwnId, 0);
        int rows0 = Rows();
        RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx);
        int n30 = Rows() - rows0;
        Ok(n30 == 0 && EnchOf(ctx, 1, RagingStormOwnId) == null, "NEG.RagingStormOwn.ef43a236.attachedAtMostToP0HeroBehavesAsNoOpAtTurnStart",
           "armedOnP0Hero=" + armed + "（本仓 EnsureOffensiveEnvGrantsMerged 只收 chosenAbility 30/40；SOR62 授予行 ca=0 ⇒ 实际不会挂上）dRows=" + n30 + "（原版 actingCardCriteria 仅 friendlyUnits+includeMinions、不含 includeHero ⇒ 即便挂上督军也过不了闸）");
        GapNote("GAP.SOR62.RagingStorm.ef43a236", "trigger30 actingCardCriteria 仅 friendlyUnits+includeMinions（无 includeHero）⇒ 原版 CanTriggerAbility 对督军载体恒 false；且 offensive_env_cards SOR62 授予行 chosenAbility=0 被 grants 过滤 ⇒ 不可达。不实现其 ca30 buffType15→2ef404c4 的未验证链路。");
        GapNote("GAP.2ef404c4.RagingStormGranted", "单次附魔模板（buffEffect 15 enchantment 2ef404c4）：仅由上一张的 ca30 生成；trigger190 ca30 ta80(actingCard) healthChange-1 + summon GOF1×2(junk) → ca340；trigger40 ab1 acting 要求 minions 但 hero 载体过不了。整条链不可达、语义未获动态证据 ⇒ 不猜。");
    }

    // ==================================================================
    //  NEG · 负向 / 回归
    // ==================================================================
    static void SectionNegativeControls(List<CardDef> pool, List<CardDef> env)
    {
        var ctx = Ctx(pool, 46691);
        bool armed = Arm(ctx, env, "BL61", WarpStormId, 0);
        AddHand(ctx, pool, 0, "UM34"); AddHand(ctx, pool, 1, "UM34");
        int rows0 = Rows();
        RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx);
        Ok(armed && Rows() == rows0 && HandCost(ctx, 0, "UM34") == 2 && HandCost(ctx, 1, "UM34") == 2,
           "NEG.WarpStorm.trigger30.attached.turnEndDoesNotFire",
           "armed=" + armed + " after EndTurn dRows=" + (Rows() - rows0) + " P0/P1 UM34 cost=" + HandCost(ctx, 0, "UM34") + "/" + HandCost(ctx, 1, "UM34") + " (expect 2/2, 0 rows)");
        var ctx2 = Ctx(pool, 46692);
        int rows2 = Rows();
        RuleCore.BeginTurn(ctx2); RuleCore.PumpActionQueues(ctx2);
        int s2; Spawn(ctx2, pool, "UM6", 0, out s2);
        AddHand(ctx2, pool, 0, "UM32"); ctx2.Players[0].Energy = 10;
        RuleCore.PlayTactic(ctx2, 0, 0, -1); RuleCore.PumpActionQueues(ctx2);
        RuleCore.EndTurn(ctx2); RuleCore.PumpActionQueues(ctx2);
        Ok(Rows() == rows2 && ctx2.Players[0].Warlord.Instance.ActiveEnchantments.Count == 0,
           "NEG.noEnvAttached.allEventHooksAreNoops.zeroRows",
           "pool-only battle (no env attached): dRows=" + (Rows() - rows2) + " (expect 0) warlord ench=" + ctx2.Players[0].Warlord.Instance.ActiveEnchantments.Count);
        var ctx3 = Ctx(pool, 46693);
        bool armed3 = Arm(ctx3, env, "GSC62", "202fb454856a2b04d904c4ff7bc2410f", 0);
        var k0 = ctx3.Players[0].Warlord; var k1 = ctx3.Players[1].Warlord;
        int e3 = ctx3.Players[0].Energy; int rows3 = Rows();
        RuleCore.SpendNormalMana(ctx3, 0, e3, "B466ENV"); RuleCore.PumpActionQueues(ctx3);
        Ok(armed3 && HealthOf(k0) == 30 && HealthOf(k1) == 30 && Rows() == rows3,
           "NEG.ToxicFumes(trigger640).spendAllMana.doesNotFire641Rows",
           "armed=" + armed3 + " heroes=" + HealthOf(k0) + "/" + HealthOf(k1) + " dRows=" + (Rows() - rows3) + " (expect 0)");
        var ctx4 = Ctx(pool, 46694);
        bool armed4 = Arm(ctx4, env, "GSC62", "202fb454856a2b04d904c4ff7bc2410f", 0);
        int s4; var m4 = Spawn(ctx4, pool, "UM6", 0, out s4);
        int rows4 = Rows();
        RuleCore.BeginTurn(ctx4); RuleCore.PumpActionQueues(ctx4);
        RuleCore.EndTurn(ctx4); RuleCore.PumpActionQueues(ctx4);
        Ok(armed4 && Rows() == rows4 && m4 != null && HealthOf(m4) == 3,
           "NEG.ToxicFumes(trigger640).beginEndTurnDeploy.noB466Rows.noDamage",
           "armed=" + armed4 + " dRows=" + (Rows() - rows4) + " (expect 0) UM6 hp=" + HealthOf(m4) + " (expect 3)");
        Obs("NEG.summary", "Rows=" + Rows() + " GateGaps=" + Gaps() + " ChanceSkips=" + Skips() + " TimedExpired=" + Expired() + " TimedPending=" + RuleCore.EnvB466TimedPendingForTest);
    }
}
