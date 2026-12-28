// B465_EnvEventRows_Assert.cs — 会话465 · B465「环境卡附魔模板 EarnedSkull(640) 非 ca60 行派发」Editor 断言
//
// 目标（只读真实运行时数据 + 真实事件入口）：
//   环境卡开局把自己的附魔模板（enchantment_templates.json · spellType200）挂到督军身上；当某方跨过骷髅阈值时，
//   RuleCore.BroadcastEarnedSkull(ctx, who, damaged) → BroadcastWhenCore 的同一物理行钩子：
//       · 既有 RuleCore.RunWhenEventActiveEnvManaRows(ctx, kind, who) —— 只负责 ca60（Star Orbit / Thunderstorm / Daemonic Feast）；
//       · 新增 RuleCore.RunWhenSkullActiveEnvAbilityRows(ctx, who) —— 只负责 EarnedSkull、trigger640 的非 ca60 行（本文件验它）。
//
// 被测的 10 张真实模板（trigger640 · 非 ca60）：
//   BL59 Hellfire Outburst · GSC62 Toxic Fumes · EC63 Stimm-Vents Leak · UM49 Aerial Clash · GSC60 Mining Tremors ·
//   TAU61 Radiation Storm · TAU59 Solar Eclipse · SAU62 Earthquake · SOR63 Shrine Bombardment · AM63 Dawn Attack。
//
// 关键事实（DATA 组钉住）：
//   `CardDatabase.LoadEnchantmentTemplates()` 造出的运行时模板 CardDef 的 `AbilityActingCriteriaVersioned == false`
//   （enchantment_templates.json 没有 acting 列）。因此新派的 acting 闸对模板读原版只读旁表 `CardAbilitiesTruth`（cards_truth.json 的
//   cardAbilities[].actingCardCriteria），再交同一个 TargetCriteriaEval.Matches。若直接信 AbilityCriteriaAllowsAt 的「无列=放行」，
//   Stimm-Vents / Aerial Clash / Mining Tremors 的敌我两条 ability 会同时跑（下面各方向用例都会红）。
//   🔴 r1 Unity 实跑补充：Unity JsonUtility 把 truth JSON 里**缺席的子对象键**物化成**非 null 的全 0 CriteriaDto** ——
//      Helfire/Toxic/Radiation/Solar/Shrine 的 truth JSON 没有 actingCardCriteria 键，运行时 `a.actingCardCriteria != null` 但逐格 0；
//      所有模板都没有 targetCriteria/boardCriteria/multiCountCriteria 键，运行时三者同样非 null 全 0。
//      ⇒「有没有这一格条件」一律按语义为空判（RuleCore.TruthCriteriaAbsentForTest：全部数值格为 0 且两引用数组 null/空），⛔ 不写 ==null / !=null。
//      下面 DATA.gatedTemplatesShape 额外钉 gated 模板的 target/board/multi 语义为空；DATA.ungatedTemplatesHaveNoActingGate 钉五个无闸模板语义为空。
//
// 入口：正例全部走真实环境卡入口 RuleCore.RunAbilityOfAnotherCard(env卡,"ThisCardPlayed",seat,…) 挂模板（与 B463 PIN 同形），
//       再走真实广播 RuleCore.BroadcastEarnedSkull；不直接调新派发方法（唯一的例外 = NEG 组里额外补一枪 ForTest 门，证「直接调也 0 行」）。
// 断言读数：单位 Health / IsStunned / Has("blind") / RuleCore.VulnerableRaw / RuleCore.CostOf(手牌实例) / 手牌·牌库张数 /
//           MaxEnergy·Energy（负例 ca60 仍由旧口照常加） / 诊断计数 RuleCore.EnvSkullEventInvocationsForTest·EnvSkullEventRowsForTest。
//
// 预期（未实跑，只过 Roslyn 编译；以 Unity 批处理日志为准）：TOTAL pass=39 fail=0 gap=0。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B465_EnvEventRows_Assert.Run -quit -logFile <日志>
// 不启动场景/Player/服务端；不写盘；不碰真实存档。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B465_EnvEventRows_Assert
{
    const string Tag = "[B465ENV]";

    // 模板 id（enchantment_templates.json）
    const string HelfireId = "0fbe7282202537b4aad103e73cc20223";
    const string ToxicId = "202fb454856a2b04d904c4ff7bc2410f";
    const string StimmId = "32ed2b1e771ee494fa072c24c959a5a0";
    const string AerialId = "364bf7f669176924eab7fbb1a477e3a4";
    const string MiningId = "7552fe029df141946b0f813e28bfac98";
    const string RadiationId = "45974e4f54c6c44419704741e6b76aa9";
    const string SolarId = "28a3c2e48250bd247b793ae1c80daa92";
    const string QuakeId = "03b4f1012b03fbe4193b68c99d9a7129";
    const string ShrineId = "4fb657397011daf47829ed4e135f8eab";
    const string DawnId = "b3dd8a39126b31342b38756e72e8660b";
    const string StarOrbitId = "13fc6dfbba030b643a1e8893a611c88e";
    const string ThunderId = "d722e8df0e8bbb944b5d6d1fc80e2cb5";
    const string FeastId = "ba33eab5a0587d34d8809cfae2f14058";
    const string WagesId = "41642ef512a2dbf42889c51fff3a8aaa";   // 非环境模板（spellType 0 · trigger90 · ca60 quest）

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + " | " + detail); }
    }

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
    //  夹具（与 B463 Ctx 同形；只造内存对局）
    // ==================================================================
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B465_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B465_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        if (ctx.Turn == 0) RuleCore.BeginTurn(ctx);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
        }
        return ctx;
    }

    static int EnchCount(PlayerState ps)
    {
        return ps != null && ps.Warlord != null && ps.Warlord.Instance != null ? ps.Warlord.Instance.ActiveEnchantments.Count : -1;
    }

    static ActiveEnchantment EnchOf(BattleContext ctx, int seat, string tplId)
    {
        if (ctx == null || ctx.Players[seat] == null || ctx.Players[seat].Warlord == null || ctx.Players[seat].Warlord.Instance == null) return null;
        foreach (var e in ctx.Players[seat].Warlord.Instance.ActiveEnchantments) if (e != null && e.Card != null && e.Card.Id == tplId) return e;
        return null;
    }

    /// <summary>真实环境入口：开局 ApplyEnvEffect 那一跳（BattleDriver / B463 ApplyEnv 同形）。</summary>
    static bool ApplyEnv(BattleContext ctx, List<CardDef> env, string envId, int seat)
    {
        var card = Get(env, envId);
        if (ctx == null || card == null) return false;
        var hero = ctx.Players[seat] != null ? ctx.Players[seat].Warlord : null;
        bool ran = RuleCore.RunAbilityOfAnotherCard(ctx, card, "ThisCardPlayed", seat, null,
                                                    actingCard: hero, targetCard: null, by: "B465ENV");
        RuleCore.PumpActionQueues(ctx);
        return ran;
    }

    /// <summary>环境卡入口挂上模板并确认模板确实在 carrierSeat 督军的 ActiveEnchantments 里。</summary>
    static bool Arm(BattleContext ctx, List<CardDef> env, string envId, string tplId, int carrierSeat)
    {
        bool ran = ApplyEnv(ctx, env, envId, carrierSeat);
        return ran && EnchOf(ctx, carrierSeat, tplId) != null;
    }

    static int Inv() { return RuleCore.EnvSkullEventInvocationsForTest; }
    static int Rows() { return RuleCore.EnvSkullEventRowsForTest; }

    /// <summary>真实 EarnedSkull 广播入口（与 B463 EVT 同一个：who = 得骷髅方；damaged = 对面督军）。</summary>
    static void FireSkull(BattleContext ctx, int earner)
    {
        var damaged = ctx.Players[1 - earner] != null ? ctx.Players[1 - earner].Warlord : null;
        RuleCore.BroadcastEarnedSkull(ctx, earner, damaged);
        RuleCore.PumpActionQueues(ctx);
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

    static void StockDeck(BattleContext ctx, List<CardDef> pool, int side, int n)
    {
        var um6 = Get(pool, "UM6");
        if (um6 == null) return;
        for (int i = 0; i < n; i++) ctx.Players[side].Deck.Add(ctx.NewInstance(um6));
    }

    static List<UnitState> SideUnits(BattleContext ctx, int side)
    {
        var list = new List<UnitState>();
        var b = ctx != null && ctx.Players != null && ctx.Players[side] != null ? ctx.Players[side].Board : null;
        if (b == null) return list;
        for (int s = 0; s < b.Length; s++) if (b[s] != null) list.Add(b[s]);
        return list;
    }

    static int[] SnapshotHealth(List<UnitState> us)
    {
        var a = new int[us.Count];
        for (int i = 0; i < us.Count; i++) a[i] = us[i].Health;
        return a;
    }

    static int Loss(List<UnitState> us, int[] before)
    {
        int sum = 0;
        for (int i = 0; i < us.Count; i++) sum += before[i] - us[i].Health;
        return sum;
    }

    static int ChangedCount(List<UnitState> us, int[] before)
    {
        int n = 0;
        for (int i = 0; i < us.Count; i++) if (before[i] != us[i].Health) n++;
        return n;
    }

    static int CountStunned(BattleContext ctx, int side)
    {
        int n = 0;
        foreach (var u in SideUnits(ctx, side)) if (u.IsStunned) n++;
        return n;
    }

    static int CountBlind(BattleContext ctx, int side)
    {
        int n = 0;
        foreach (var u in SideUnits(ctx, side)) if (u.Has("blind")) n++;
        return n;
    }

    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        var pool = CardDatabase.Load();
        var env = CardDatabase.OffensiveEnvCards;
        Ok(pool != null && pool.Count > 1000, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(env != null && env.Count == 39, "DATA.env.count39", "envCards=" + (env == null ? -1 : env.Count));
        Try(delegate { SectionData(pool); }, "DATA");
        Try(delegate { SectionToxic(pool, env); }, "TOXIC");
        Try(delegate { SectionHelfire(pool, env); }, "HELFIRE");
        Try(delegate { SectionStimmVents(pool, env); }, "STIMM");
        Try(delegate { SectionAerialClash(pool, env); }, "AERIAL");
        Try(delegate { SectionMiningTremors(pool, env); }, "MINING");
        Try(delegate { SectionRadiationStorm(pool, env); }, "RADIATION");
        Try(delegate { SectionSolarEclipse(pool, env); }, "SOLAR");
        Try(delegate { SectionEarthquake(pool, env); }, "QUAKE");
        Try(delegate { SectionShrineBombardment(pool, env); }, "SHRINE");
        Try(delegate { SectionDawnAttack(pool, env); }, "DAWN");
        Try(delegate { SectionNegativeControls(pool, env); }, "NEG");
        Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
    }

    // ==================================================================
    //  DATA · 真表读数（运行时模板 / truth acting 闸）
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

    static CardAbilitiesTruth.AbilityDto TruthAbility(string id, int ab)
    {
        var c = CardAbilitiesTruth.Find(id);
        if (c == null || c.abilities == null || ab < 0 || ab >= c.abilities.Length) return null;
        return c.abilities[ab];
    }

    static void SectionData(List<CardDef> pool)
    {
        var ctx = Ctx(pool, 46501);
        var h = ctx.FindEnchantmentTemplate(HelfireId);
        var toxic = ctx.FindEnchantmentTemplate(ToxicId);
        var stimm = ctx.FindEnchantmentTemplate(StimmId);
        var aerial = ctx.FindEnchantmentTemplate(AerialId);
        var mining = ctx.FindEnchantmentTemplate(MiningId);
        var rad = ctx.FindEnchantmentTemplate(RadiationId);
        var solar = ctx.FindEnchantmentTemplate(SolarId);
        var quake = ctx.FindEnchantmentTemplate(QuakeId);
        var shrine = ctx.FindEnchantmentTemplate(ShrineId);
        var dawn = ctx.FindEnchantmentTemplate(DawnId);
        var orbit = ctx.FindEnchantmentTemplate(StarOrbitId);
        var thunder = ctx.FindEnchantmentTemplate(ThunderId);

        string sig =
            RowsSig(h, 640) + "|" + RowsSig(toxic, 640) + "|" + RowsSig(stimm, 640) + "|" + RowsSig(aerial, 640) + "|" + RowsSig(mining, 640) + "|" +
            RowsSig(rad, 640) + "|" + RowsSig(solar, 640) + "|" + RowsSig(quake, 640) + "|" + RowsSig(shrine, 640) + "|" + RowsSig(dawn, 640) + "|" +
            RowsSig(orbit, 640) + "|" + RowsSig(thunder, 640);
        string expect =
            "0.0:10,0.1:10|0.0:10|0.0:10,1.0:10|0.0:0,0.1:0,1.0:0,1.1:0|0.0:0,1.0:0|" +
            "0.0:30|0.0:30,0.1:30|0.0:130,0.1:130|0.0:130,0.1:130|0.0:30,0.1:30|" +
            "0.0:60,1.0:60|0.0:60,1.0:60";
        bool all200 = h != null && h.SpellType == 200 && toxic != null && toxic.SpellType == 200 && stimm != null && stimm.SpellType == 200
                   && aerial != null && aerial.SpellType == 200 && mining != null && mining.SpellType == 200 && rad != null && rad.SpellType == 200
                   && solar != null && solar.SpellType == 200 && quake != null && quake.SpellType == 200 && shrine != null && shrine.SpellType == 200
                   && dawn != null && dawn.SpellType == 200 && orbit != null && orbit.SpellType == 200 && thunder != null && thunder.SpellType == 200;
        Ok(all200 && sig == expect, "DATA.12EnvTemplates.spellType200.trigger640.rows",
           "allSpellType200=" + all200 + " sig=" + sig);

        bool noneVersioned = h != null && !h.AbilityActingCriteriaVersioned && toxic != null && !toxic.AbilityActingCriteriaVersioned
                          && stimm != null && !stimm.AbilityActingCriteriaVersioned && aerial != null && !aerial.AbilityActingCriteriaVersioned
                          && mining != null && !mining.AbilityActingCriteriaVersioned && rad != null && !rad.AbilityActingCriteriaVersioned
                          && solar != null && !solar.AbilityActingCriteriaVersioned && quake != null && !quake.AbilityActingCriteriaVersioned
                          && shrine != null && !shrine.AbilityActingCriteriaVersioned && dawn != null && !dawn.AbilityActingCriteriaVersioned;
        Ok(noneVersioned, "DATA.runtimeTemplates.AbilityActingCriteriaVersioned.isFalse.truthFallbackRequired",
           "运行时模板 CardDef 由 LoadEnchantmentTemplates 直造、不带 acting 列 ⇒ 新派发口必须读 CardAbilitiesTruth 的 actingCardCriteria（否则 Stimm/Aerial/Mining 的敌我两条 ability 会被当作都放行）");

        var s0 = TruthAbility(StimmId, 0); var s1 = TruthAbility(StimmId, 1);
        var a0 = TruthAbility(AerialId, 0); var a1 = TruthAbility(AerialId, 1);
        var m0 = TruthAbility(MiningId, 0); var m1 = TruthAbility(MiningId, 1);
        var q0 = TruthAbility(QuakeId, 0);
        var d0 = TruthAbility(DawnId, 0);
        Func<CardAbilitiesTruth.CriteriaDto, bool> friendlyGate = c => c != null && c.targetsAffected == 10 && c.friendlyUnits == 1 && c.enemyUnits == 0 && c.includeHero == 1 && c.includeSelf == 1;
        Func<CardAbilitiesTruth.CriteriaDto, bool> enemyGate = c => c != null && c.targetsAffected == 10 && c.friendlyUnits == 0 && c.enemyUnits == 1 && c.includeHero == 1 && c.includeSelf == 0;
        Func<CardAbilitiesTruth.CriteriaDto, bool> bothGate = c => c != null && c.targetsAffected == 10 && c.friendlyUnits == 1 && c.enemyUnits == 1 && c.includeHero == 1 && c.includeSelf == 1;
        // JsonUtility 缺键 → 非 null 全 0 DTO：gated 模板的 target/board/multiCount 必须**语义为空**（不是 ==null），才不会被其它闸挡下。
        Func<CardAbilitiesTruth.AbilityDto, bool> noOtherGates = ab => ab != null
                       && RuleCore.TruthCriteriaAbsentForTest(ab.targetCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab.multiCountCriteria);
        bool gatedTruth = CardAbilitiesTruth.IsLoaded
                       && friendlyGate(s0 != null ? s0.actingCardCriteria : null) && enemyGate(s1 != null ? s1.actingCardCriteria : null)
                       && friendlyGate(a0 != null ? a0.actingCardCriteria : null) && enemyGate(a1 != null ? a1.actingCardCriteria : null)
                       && friendlyGate(m0 != null ? m0.actingCardCriteria : null) && enemyGate(m1 != null ? m1.actingCardCriteria : null)
                       && bothGate(q0 != null ? q0.actingCardCriteria : null)
                       && bothGate(d0 != null ? d0.actingCardCriteria : null)
                       && noOtherGates(s0) && noOtherGates(s1) && noOtherGates(a0) && noOtherGates(a1) && noOtherGates(m0) && noOtherGates(m1) && noOtherGates(q0) && noOtherGates(d0);
        Ok(gatedTruth, "DATA.cards_truth.actingCardCriteria.gatedTemplatesShape",
           "truthLoaded=" + CardAbilitiesTruth.IsLoaded + " truthCount=" + CardAbilitiesTruth.Count
           + " | Stimm/Aerial/Mining: ab0=friendlyHero+includeSelf · ab1=enemyHero · Earthquake/Dawn ab0=both heroes+includeSelf · target/board/multiCount 语义为空（运行时可能非 null 全 0）");

        bool ungatedTruth = true;
        var pairs = new[] { new KeyValuePair<string, int>(HelfireId, 0), new KeyValuePair<string, int>(ToxicId, 0),
                            new KeyValuePair<string, int>(RadiationId, 0), new KeyValuePair<string, int>(SolarId, 0),
                            new KeyValuePair<string, int>(ShrineId, 0) };
        string ungatedSummary = "";
        foreach (var kv in pairs)
        {
            var ab = TruthAbility(kv.Key, kv.Value);
            // r1 Unity 实跑：truth JSON 无 actingCardCriteria 键，但 JsonUtility 给出非 null 全 0 DTO ⇒ 只看**语义为空**，并记录 DTO 是否非 null 便于日志对照。
            bool okAb = ab != null && ab.trigger == 640 && RuleCore.TruthCriteriaAbsentForTest(ab.actingCardCriteria) && noOtherGates(ab);
            if (!okAb) ungatedTruth = false;
            ungatedSummary += kv.Key.Substring(0, 8) + ":" + (ab == null ? "missing"
                           : (RuleCore.TruthCriteriaAbsentForTest(ab.actingCardCriteria) ? ("noActingGate(runtimeDTO=" + (ab.actingCardCriteria != null ? "nonNullEmpty" : "null") + ")") : "HAS_ACTING")) + " ";
        }
        Ok(ungatedTruth, "DATA.cards_truth.actingCardCriteria.ungatedTemplatesHaveNoActingGate.semanticallyEmpty", ungatedSummary);
    }

    // ==================================================================
    //  TOXIC FUMES（GSC62）：无 acting 闸 ⇒ 任一方得骷髅，双方所有部队各 -1，英雄不动
    // ==================================================================
    static void ToxicCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "GSC62", ToxicId, 0);
        int s0, s1, s2, s3;
        var a0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var a1 = Spawn(ctx, pool, "UM6", 0, out s1);
        var b0 = Spawn(ctx, pool, "UM6", 1, out s2);
        var b1 = Spawn(ctx, pool, "UM6", 1, out s3);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = a0 != null && a1 != null && b0 != null && b1 != null;
        string before = "before hp P0[" + (h0 != null ? h0.Health : -1) + "," + (a0 != null ? a0.Health : -1) + "," + (a1 != null ? a1.Health : -1) + "] P1["
                      + (h1 != null ? h1.Health : -1) + "," + (b0 != null ? b0.Health : -1) + "," + (b1 != null ? b1.Health : -1) + "]";
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        string after = "after hp P0[" + (h0 != null ? h0.Health : -1) + "," + (a0 != null ? a0.Health : -1) + "," + (a1 != null ? a1.Health : -1) + "] P1["
                     + (h1 != null ? h1.Health : -1) + "," + (b0 != null ? b0.Health : -1) + "," + (b1 != null ? b1.Health : -1) + "]";
        bool ok = armed && deployed && a0.Health == 2 && a1.Health == 2 && b0.Health == 2 && b1.Health == 2
               && h0 != null && h1 != null && h0.Health == 30 && h1.Health == 30 && dInv == 1 && dRows == 4;
        Ok(ok, "ENV.ToxicFumes.carrierP0.earnerP" + who + ".allFourTroopsLose1.heroesUntouched",
           "armed=" + armed + " | " + before + " | " + after + " (expect minions 3->2 both sides, heroes 30->30) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,4)");
    }

    static void SectionToxic(List<CardDef> pool, List<CardDef> env)
    {
        ToxicCase(pool, env, 46511, 0);
        ToxicCase(pool, env, 46512, 1);
    }

    // ==================================================================
    //  HELFIRE OUTBURST（BL59）：无 acting 闸 ⇒ 任一方得骷髅，两侧各随机 1 个单位受 4（英雄/部队都在池内）
    // ==================================================================
    static void HelfireCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "BL59", HelfireId, 0);
        int s0, s1;
        var m0 = Spawn(ctx, pool, "UM10", 0, out s0);   // 5 血 0 甲：挨 4 仍活（1 血），英雄挨 4 则 30→26（都不过骷髅阈值）
        var m1 = Spawn(ctx, pool, "UM10", 1, out s1);
        bool deployed = m0 != null && m1 != null;
        var u0 = SideUnits(ctx, 0); var u1 = SideUnits(ctx, 1);
        var b0 = SnapshotHealth(u0); var b1 = SnapshotHealth(u1);
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int loss0 = Loss(u0, b0), loss1 = Loss(u1, b1);
        int ch0 = ChangedCount(u0, b0), ch1 = ChangedCount(u1, b1);
        bool ok = armed && deployed && loss0 == 4 && loss1 == 4 && ch0 == 1 && ch1 == 1 && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.HelfireOutburst.carrierP0.earnerP" + who + ".exactlyOneUnitEachSideTakes4",
           "armed=" + armed + " deployed=" + deployed + " | P0 units=" + u0.Count + " loss=" + loss0 + " changed=" + ch0
           + " | P1 units=" + u1.Count + " loss=" + loss1 + " changed=" + ch1 + " (expect each side loss4 changed1) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void SectionHelfire(List<CardDef> pool, List<CardDef> env)
    {
        HelfireCase(pool, env, 46521, 0);
        HelfireCase(pool, env, 46522, 1);
    }

    // ==================================================================
    //  STIMM-VENTS LEAK（EC63）：acting 闸 → 只跑与得骷髅方匹配的那一条 ability ⇒ 只有得骷髅者自己那一侧随机 1 个单位 -1
    // ==================================================================
    static void StimmVentsCase(List<CardDef> pool, List<CardDef> env, int seed, int carrierSeat, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "EC63", StimmId, carrierSeat);
        int s0, s1;
        var m0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var m1 = Spawn(ctx, pool, "UM6", 1, out s1);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = m0 != null && m1 != null;
        int hb0 = h0.Health, mb0 = m0.Health, hb1 = h1.Health, mb1 = m1.Health;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int loss0 = (hb0 - h0.Health) + (mb0 - m0.Health);
        int loss1 = (hb1 - h1.Health) + (mb1 - m1.Health);
        int expLoss0 = who == 0 ? 1 : 0, expLoss1 = who == 1 ? 1 : 0;
        bool ok = armed && deployed && loss0 == expLoss0 && loss1 == expLoss1 && dInv == 1 && dRows == 1;
        Ok(ok, "ENV.StimmVentsLeak.carrierP" + carrierSeat + ".earnerP" + who + ".onlyEarnersOwnSideLoses1ExactlyOnce",
           "armed=" + armed + " | P0(hero+UM6) loss=" + loss0 + " (expect " + expLoss0 + ") P1(hero+UM6) loss=" + loss1 + " (expect " + expLoss1 + ")"
           + " | P0 hp " + hb0 + "/" + mb0 + " -> " + h0.Health + "/" + m0.Health + " P1 hp " + hb1 + "/" + mb1 + " -> " + h1.Health + "/" + m1.Health
           + " | dInv=" + dInv + " dRows=" + dRows + " (expect 1,1: 另一条 ability 被 acting 闸跳过、没有两侧都掉血)");
    }

    static void SectionStimmVents(List<CardDef> pool, List<CardDef> env)
    {
        StimmVentsCase(pool, env, 46531, 0, 0);   // 载体 P0 · P0 得骷髅（己方）
        StimmVentsCase(pool, env, 46532, 0, 1);   // 载体 P0 · P1 得骷髅（敌方）
        StimmVentsCase(pool, env, 46533, 1, 0);   // 载体 P1 · P0 得骷髅（相对载体 = 敌方）
        StimmVentsCase(pool, env, 46534, 1, 1);   // 载体 P1 · P1 得骷髅（相对载体 = 己方）
    }

    // ==================================================================
    //  AERIAL CLASH（UM49）：acting 闸 + 每条 ability 两行抽牌（pa10 己方 / pa20 敌方）⇒ 只跑匹配的一条 = 双方各抽 1（不是各抽 2）
    // ==================================================================
    static void AerialClashCase(List<CardDef> pool, List<CardDef> env, int seed, int carrierSeat, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "UM49", AerialId, carrierSeat);
        StockDeck(ctx, pool, 0, 4); StockDeck(ctx, pool, 1, 4);
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int h0 = ctx.Players[0].Hand.Count, h1 = ctx.Players[1].Hand.Count;
        int dk0 = ctx.Players[0].Deck.Count, dk1 = ctx.Players[1].Deck.Count;
        bool ok = armed && h0 == 1 && h1 == 1 && dk0 == 3 && dk1 == 3 && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.AerialClash.carrierP" + carrierSeat + ".earnerP" + who + ".bothPlayersDrawExactly1.not2",
           "armed=" + armed + " | hands P0=" + h0 + " P1=" + h1 + " (expect 1/1) decks P0=" + dk0 + " P1=" + dk1 + " (expect 3/3) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2 = 一条 ability 的两行；若两条 ability 都跑会变手牌 2/2、dRows=4)");
    }

    static void AerialClashTwoSkullsCase(List<CardDef> pool, List<CardDef> env, int seed)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "UM49", AerialId, 0);
        StockDeck(ctx, pool, 0, 5); StockDeck(ctx, pool, 1, 5);
        int rows0 = Rows();
        FireSkull(ctx, 0);
        int h0a = ctx.Players[0].Hand.Count, h1a = ctx.Players[1].Hand.Count;
        int rowsA = Rows() - rows0;
        FireSkull(ctx, 1);
        int h0b = ctx.Players[0].Hand.Count, h1b = ctx.Players[1].Hand.Count;
        int rowsB = Rows() - rows0;
        bool ok = armed && h0a == 1 && h1a == 1 && rowsA == 2 && h0b == 2 && h1b == 2 && rowsB == 4 && ctx.Players[0].Deck.Count == 3 && ctx.Players[1].Deck.Count == 3;
        Ok(ok, "ENV.AerialClash.carrierP0.twoSequentialSkullEvents.eachEventDrawsEachPlayerExactlyOnce",
           "armed=" + armed + " | after P0 skull: hands " + h0a + "/" + h1a + " rows+" + rowsA + " | after P1 skull: hands " + h0b + "/" + h1b + " rows+" + rowsB
           + " decks " + ctx.Players[0].Deck.Count + "/" + ctx.Players[1].Deck.Count + " (expect 1/1 then 2/2, rows+2 then +4, decks 3/3)");
    }

    static void SectionAerialClash(List<CardDef> pool, List<CardDef> env)
    {
        AerialClashCase(pool, env, 46541, 0, 0);
        AerialClashCase(pool, env, 46542, 0, 1);
        AerialClashCase(pool, env, 46543, 1, 0);
        AerialClashTwoSkullsCase(pool, env, 46544);
    }

    // ==================================================================
    //  MINING TREMORS（GSC60）：acting 闸 → 只跑匹配的一条 ⇒ 只有得骷髅者的对手抽 1（另一张手牌/牌库不动）
    // ==================================================================
    static void MiningTremorsCase(List<CardDef> pool, List<CardDef> env, int seed, int carrierSeat, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "GSC60", MiningId, carrierSeat);
        StockDeck(ctx, pool, 0, 4); StockDeck(ctx, pool, 1, 4);
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int opp = 1 - who;
        int h0 = ctx.Players[0].Hand.Count, h1 = ctx.Players[1].Hand.Count;
        int dk0 = ctx.Players[0].Deck.Count, dk1 = ctx.Players[1].Deck.Count;
        int hWho = who == 0 ? h0 : h1, hOpp = opp == 0 ? h0 : h1;
        int dkWho = who == 0 ? dk0 : dk1, dkOpp = opp == 0 ? dk0 : dk1;
        bool ok = armed && hWho == 0 && hOpp == 1 && dkWho == 4 && dkOpp == 3 && dInv == 1 && dRows == 1;
        Ok(ok, "ENV.MiningTremors.carrierP" + carrierSeat + ".earnerP" + who + ".onlyEarnersOpponentDraws1",
           "armed=" + armed + " | earner P" + who + " hand=" + hWho + " deck=" + dkWho + " (expect 0/4 untouched) | opponent P" + opp + " hand=" + hOpp + " deck=" + dkOpp
           + " (expect 1/3) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,1；若两条 ability 都跑则双方手牌都 1、dRows=2)");
    }

    static void SectionMiningTremors(List<CardDef> pool, List<CardDef> env)
    {
        MiningTremorsCase(pool, env, 46551, 0, 0);
        MiningTremorsCase(pool, env, 46552, 0, 1);
        MiningTremorsCase(pool, env, 46553, 1, 0);
    }

    // ==================================================================
    //  RADIATION STORM（TAU61）：无 acting 闸 → 双方所有部队（仅 includeMinions）获得 vulnerable +2；英雄不在内
    // ==================================================================
    static void RadiationStormCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "TAU61", RadiationId, 0);
        int s0, s1, s2, s3;
        var a0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var a1 = Spawn(ctx, pool, "UM10", 0, out s1);
        var b0 = Spawn(ctx, pool, "UM6", 1, out s2);
        var b1 = Spawn(ctx, pool, "UM10", 1, out s3);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = a0 != null && a1 != null && b0 != null && b1 != null;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        string v = "vuln P0[hero=" + RuleCore.VulnerableRaw(h0) + ",a0=" + (a0 != null ? RuleCore.VulnerableRaw(a0) : -1) + ",a1=" + (a1 != null ? RuleCore.VulnerableRaw(a1) : -1)
                 + "] P1[hero=" + RuleCore.VulnerableRaw(h1) + ",b0=" + (b0 != null ? RuleCore.VulnerableRaw(b0) : -1) + ",b1=" + (b1 != null ? RuleCore.VulnerableRaw(b1) : -1) + "]";
        bool ok = armed && deployed
               && a0 != null && a0.Has("vulnerable") && RuleCore.VulnerableRaw(a0) == 2
               && a1 != null && a1.Has("vulnerable") && RuleCore.VulnerableRaw(a1) == 2
               && b0 != null && b0.Has("vulnerable") && RuleCore.VulnerableRaw(b0) == 2
               && b1 != null && b1.Has("vulnerable") && RuleCore.VulnerableRaw(b1) == 2
               && h0 != null && !h0.Has("vulnerable") && RuleCore.VulnerableRaw(h0) == 0
               && h1 != null && !h1.Has("vulnerable") && RuleCore.VulnerableRaw(h1) == 0
               && a0.Health == 3 && a1.Health == 5 && b0.Health == 3 && b1.Health == 5
               && dInv == 1 && dRows == 4;
        Ok(ok, "ENV.RadiationStorm.carrierP0.earnerP" + who + ".allFourTroopsGainVulnerable2.heroesExcluded",
           "armed=" + armed + " deployed=" + deployed + " | " + v + " (expect troops 2, heroes 0) | hp " + (a0 != null ? a0.Health : -1) + "/" + (a1 != null ? a1.Health : -1) + "/" + (b0 != null ? b0.Health : -1) + "/" + (b1 != null ? b1.Health : -1)
           + " (expect 3/5/3/5 untouched) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,4)");
    }

    static void SectionRadiationStorm(List<CardDef> pool, List<CardDef> env)
    {
        RadiationStormCase(pool, env, 46561, 0);
        RadiationStormCase(pool, env, 46562, 1);
    }

    // ==================================================================
    //  SOLAR ECLIPSE（TAU59）：无 acting 闸 → lg0 己方手牌 1 张法术 / lg1 敌方手牌 1 张法术 费用 -1（ta50 · buffType2 costChange -1）
    // ==================================================================
    static void SolarEclipseCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "TAU59", SolarId, 0);
        var um34 = Get(pool, "UM34");   // Point-Blank Shot：战术(Stratagem) 2 费
        var um6 = Get(pool, "UM6");     // 部队 2 费（不应被减费）
        CardInstance t0 = um34 != null ? ctx.NewInstance(um34) : null;
        CardInstance t1 = um34 != null ? ctx.NewInstance(um34) : null;
        CardInstance u0 = um6 != null ? ctx.NewInstance(um6) : null;
        CardInstance u1 = um6 != null ? ctx.NewInstance(um6) : null;
        bool made = t0 != null && t1 != null && u0 != null && u1 != null;
        if (made)
        {
            ctx.Players[0].Hand.Add(t0); ctx.Players[0].Hand.Add(u0);
            ctx.Players[1].Hand.Add(t1); ctx.Players[1].Hand.Add(u1);
        }
        int tp0 = made ? RuleCore.CostOf(ctx, 0, t0) : -1, tp1 = made ? RuleCore.CostOf(ctx, 1, t1) : -1;
        int un0 = made ? RuleCore.CostOf(ctx, 0, u0) : -1, un1 = made ? RuleCore.CostOf(ctx, 1, u1) : -1;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int tp0a = made ? RuleCore.CostOf(ctx, 0, t0) : -1, tp1a = made ? RuleCore.CostOf(ctx, 1, t1) : -1;
        int un0a = made ? RuleCore.CostOf(ctx, 0, u0) : -1, un1a = made ? RuleCore.CostOf(ctx, 1, u1) : -1;
        bool ok = armed && made && tp0 == 2 && tp1 == 2 && un0 == 2 && un1 == 2
               && tp0a == 1 && tp1a == 1 && un0a == 2 && un1a == 2 && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.SolarEclipse.carrierP0.earnerP" + who + ".oneStratagemInEachHandCosts1Less.otherHandCardsUntouched",
           "armed=" + armed + " made=" + made + " | P0 hand: UM34(tactic) cost " + tp0 + "->" + tp0a + " (expect 2->1) · UM6(unit) " + un0 + "->" + un0a + " (expect 2->2)"
           + " | P1 hand: UM34(tactic) cost " + tp1 + "->" + tp1a + " (expect 2->1) · UM6(unit) " + un1 + "->" + un1a + " (expect 2->2) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void SolarEclipseTwoTacticsCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "TAU59", SolarId, 0);
        var um34 = Get(pool, "UM34");   // 2 费
        var um32 = Get(pool, "UM32");   // Tactical Insight：1 费
        CardInstance a = um34 != null ? ctx.NewInstance(um34) : null;
        CardInstance b = um32 != null ? ctx.NewInstance(um32) : null;
        CardInstance c = um34 != null ? ctx.NewInstance(um34) : null;
        bool made = a != null && b != null && c != null;
        if (made) { ctx.Players[0].Hand.Add(a); ctx.Players[0].Hand.Add(b); ctx.Players[1].Hand.Add(c); }
        int ca = made ? RuleCore.CostOf(ctx, 0, a) : -1, cb = made ? RuleCore.CostOf(ctx, 0, b) : -1, cc = made ? RuleCore.CostOf(ctx, 1, c) : -1;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int ca2 = made ? RuleCore.CostOf(ctx, 0, a) : -1, cb2 = made ? RuleCore.CostOf(ctx, 0, b) : -1, cc2 = made ? RuleCore.CostOf(ctx, 1, c) : -1;
        int dropA = ca - ca2, dropB = cb - cb2, dropC = cc - cc2;
        bool oneOfTwo = (dropA == 1 && dropB == 0) || (dropA == 0 && dropB == 1);
        bool ok = armed && made && ca == 2 && cb == 1 && cc == 2 && oneOfTwo && dropC == 1 && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.SolarEclipse.earnerP" + who + ".twoTacticsInOneHand.onlyOneCosts1Less",
           "armed=" + armed + " | P0 hand [UM34 c" + ca + "->" + ca2 + ", UM32 c" + cb + "->" + cb2 + "] drops=" + dropA + "/" + dropB + " (expect exactly one -1, the other 0)"
           + " | P1 hand [UM34 c" + cc + "->" + cc2 + "] drop=" + dropC + " (expect -1) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2 · maxTargets=1)");
    }

    static void SectionSolarEclipse(List<CardDef> pool, List<CardDef> env)
    {
        SolarEclipseCase(pool, env, 46571, 0);
        SolarEclipseTwoTacticsCase(pool, env, 46572, 1);
    }

    // ==================================================================
    //  EARTHQUAKE（SAU62）：acting=双方英雄(含自己) ⇒ 任一方得骷髅两侧各随机晕 1 个「未晕」部队；英雄不在内
    // ==================================================================
    static void EarthquakeSingleCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "SAU62", QuakeId, 0);
        int s0, s1;
        var m0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var m1 = Spawn(ctx, pool, "UM6", 1, out s1);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = m0 != null && m1 != null;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        bool ok = armed && deployed && m0.IsStunned && m1.IsStunned && !h0.IsStunned && !h1.IsStunned && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.Earthquake.carrierP0.earnerP" + who + ".oneTroopEachSideStunned.heroesUntouched",
           "armed=" + armed + " deployed=" + deployed + " | stunned P0[minion=" + (m0 != null && m0.IsStunned) + ", hero=" + h0.IsStunned + "] P1[minion=" + (m1 != null && m1.IsStunned) + ", hero=" + h1.IsStunned + "] | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void EarthquakeTwoPerSideCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "SAU62", QuakeId, 0);
        int s0, s1, s2, s3;
        var a0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var a1 = Spawn(ctx, pool, "UM6", 0, out s1);
        var b0 = Spawn(ctx, pool, "UM6", 1, out s2);
        var b1 = Spawn(ctx, pool, "UM6", 1, out s3);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = a0 != null && a1 != null && b0 != null && b1 != null;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int st0 = CountStunned(ctx, 0), st1 = CountStunned(ctx, 1);
        bool ok = armed && deployed && st0 == 1 && st1 == 1 && !h0.IsStunned && !h1.IsStunned && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.Earthquake.carrierP0.earnerP" + who + ".twoEligiblePerSide.exactlyOneStunnedPerSide",
           "armed=" + armed + " deployed=" + deployed + " | stunned counts P0=" + st0 + " P1=" + st1 + " (expect 1/1 of 2 clean each; maxTargets=1) heroes " + h0.IsStunned + "/" + h1.IsStunned + " | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void SectionEarthquake(List<CardDef> pool, List<CardDef> env)
    {
        EarthquakeSingleCase(pool, env, 46581, 0);
        EarthquakeSingleCase(pool, env, 46582, 1);
        EarthquakeTwoPerSideCase(pool, env, 46583, 0);
    }

    // ==================================================================
    //  SHRINE BOMBARDMENT（SOR63）：无 acting 闸 → 两侧各随机晕 1 个「未晕」部队（traitsFilter100 excludeTrait1 · maxTargets1）
    // ==================================================================
    static void ShrineSingleCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "SOR63", ShrineId, 0);
        int s0, s1;
        var m0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var m1 = Spawn(ctx, pool, "UM6", 1, out s1);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = m0 != null && m1 != null;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        bool ok = armed && deployed && m0.IsStunned && m1.IsStunned && !h0.IsStunned && !h1.IsStunned && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.ShrineBombardment.carrierP0.earnerP" + who + ".oneTroopEachSideStunned.heroesUntouched",
           "armed=" + armed + " deployed=" + deployed + " | stunned P0[minion=" + (m0 != null && m0.IsStunned) + ", hero=" + h0.IsStunned + "] P1[minion=" + (m1 != null && m1.IsStunned) + ", hero=" + h1.IsStunned + "] | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void ShrineTwoPerSideCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "SOR63", ShrineId, 0);
        int s0, s1, s2, s3;
        var a0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var a1 = Spawn(ctx, pool, "UM6", 0, out s1);
        var b0 = Spawn(ctx, pool, "UM6", 1, out s2);
        var b1 = Spawn(ctx, pool, "UM6", 1, out s3);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = a0 != null && a1 != null && b0 != null && b1 != null;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int st0 = CountStunned(ctx, 0), st1 = CountStunned(ctx, 1);
        bool ok = armed && deployed && st0 == 1 && st1 == 1 && !h0.IsStunned && !h1.IsStunned && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.ShrineBombardment.carrierP0.earnerP" + who + ".twoEligiblePerSide.exactlyOneStunnedPerSide",
           "armed=" + armed + " deployed=" + deployed + " | stunned counts P0=" + st0 + " P1=" + st1 + " (expect 1/1 of 2 clean each; maxTargets=1) heroes " + h0.IsStunned + "/" + h1.IsStunned + " | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void SectionShrineBombardment(List<CardDef> pool, List<CardDef> env)
    {
        ShrineSingleCase(pool, env, 46591, 0);
        ShrineTwoPerSideCase(pool, env, 46592, 1);
    }

    // ==================================================================
    //  DAWN ATTACK（AM63）：acting=双方英雄(含自己) → 两侧各随机 1 个「未盲」部队获得 blind（buffType3 addTrait trait975 traitValue0）
    // ==================================================================
    static void DawnSingleCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "AM63", DawnId, 0);
        int s0, s1;
        var m0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var m1 = Spawn(ctx, pool, "UM6", 1, out s1);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = m0 != null && m1 != null;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        bool ok = armed && deployed && m0.Has("blind") && m1.Has("blind") && !h0.Has("blind") && !h1.Has("blind")
               && m0.Health == 3 && m1.Health == 3 && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.DawnAttack.carrierP0.earnerP" + who + ".oneTroopEachSideGainsBlind.heroesUntouched",
           "armed=" + armed + " deployed=" + deployed + " | blind P0[minion=" + (m0 != null && m0.Has("blind")) + ", hero=" + h0.Has("blind") + "] P1[minion=" + (m1 != null && m1.Has("blind")) + ", hero=" + h1.Has("blind")
           + "] | hp " + (m0 != null ? m0.Health : -1) + "/" + (m1 != null ? m1.Health : -1) + " (expect 3/3 untouched) | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void DawnTwoPerSideCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "AM63", DawnId, 0);
        int s0, s1, s2, s3;
        var a0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var a1 = Spawn(ctx, pool, "UM6", 0, out s1);
        var b0 = Spawn(ctx, pool, "UM6", 1, out s2);
        var b1 = Spawn(ctx, pool, "UM6", 1, out s3);
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = a0 != null && a1 != null && b0 != null && b1 != null;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int bl0 = CountBlind(ctx, 0), bl1 = CountBlind(ctx, 1);
        bool ok = armed && deployed && bl0 == 1 && bl1 == 1 && !h0.Has("blind") && !h1.Has("blind") && dInv == 1 && dRows == 2;
        Ok(ok, "ENV.DawnAttack.carrierP0.earnerP" + who + ".twoEligiblePerSide.exactlyOneBlindedPerSide",
           "armed=" + armed + " deployed=" + deployed + " | blind counts P0=" + bl0 + " P1=" + bl1 + " (expect 1/1 of 2 clean each; maxTargets=1) heroes " + h0.Has("blind") + "/" + h1.Has("blind") + " | dInv=" + dInv + " dRows=" + dRows + " (expect 1,2)");
    }

    static void SectionDawnAttack(List<CardDef> pool, List<CardDef> env)
    {
        DawnSingleCase(pool, env, 46601, 0);
        DawnSingleCase(pool, env, 46602, 1);
        DawnTwoPerSideCase(pool, env, 46603, 0);
    }

    // ==================================================================
    //  NEG · 负例（全部 Ok 硬判）
    // ==================================================================
    /// <summary>ca60-only 模板（Star Orbit / Thunderstorm）走真实 EarnedSkull：旧口照常给非得骷髅方 MaxEnergy +1；
    /// 新口被事件钩子调到（dInv=+1）但结算 0 行（dRows=0），能量不再多涨；再直调 ForTest 门也回 0 且不改能量。</summary>
    static void Ca60OnlyTemplateUntouchedCase(List<CardDef> pool, List<CardDef> env, int seed, string envId, string tplId, string label, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, envId, tplId, 0);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int expMax0 = who == 0 ? 10 : 11, expMax1 = who == 0 ? 11 : 10;   // 旧口：createMana 只抬「非得骷髅方」MaxEnergy +1
        bool afterEvent = ps.MaxEnergy == expMax0 && os.MaxEnergy == expMax1 && ps.Energy == 10 && os.Energy == 10;
        int again = RuleCore.RunWhenSkullActiveEnvAbilityRowsForTest(ctx, who);
        RuleCore.PumpActionQueues(ctx);
        bool ok = armed && dInv == 1 && dRows == 0 && afterEvent
               && again == 0 && ps.MaxEnergy == expMax0 && os.MaxEnergy == expMax1 && ps.Energy == 10 && os.Energy == 10;
        Ok(ok, "NEG." + label + ".ca60Only.earnerP" + who + ".newNonEnergyPathZeroRows.oldEnergyPathIntact",
           "armed=" + armed + " | real EarnedSkull: dInv=" + dInv + " (expect +1) dRows=" + dRows + " (expect 0) | MaxEnergy P0=" + ps.MaxEnergy + "(expect " + expMax0 + ") P1=" + os.MaxEnergy + "(expect " + expMax1 + ") current Energy " + ps.Energy + "/" + os.Energy + " (expect 10/10)"
           + " | direct ForTest again=" + again + " (expect 0) MaxEnergy after " + ps.MaxEnergy + "/" + os.MaxEnergy + " | 旧口 ca60 createMana 正常、新口不重复结算");
    }

    /// <summary>非环境模板（spellType0）Wages of Retribution（trigger90 ca60 quest）手动挂 P0 督军：真实 EarnedSkull 时新口跳过（0 行），能量/任务点全不动。</summary>
    static void NonEnvTemplateIgnoredCase(List<CardDef> pool, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var wages = ctx.FindEnchantmentTemplate(WagesId);
        bool attached = false;
        if (wages != null && ps.Warlord != null && ps.Warlord.Instance != null)
        {
            var eff = Enchantments.Attach(ctx, ps.Warlord.Instance, wages, Enchantments.BuffTypeEnchantment, source: "B465ENV.NONENV");
            attached = eff != null && wages.SpellType == 0;
        }
        int s0, s1;
        var m0 = Spawn(ctx, pool, "UM6", 0, out s0);
        var m1 = Spawn(ctx, pool, "UM6", 1, out s1);
        ps.MaxEnergy = 5; os.MaxEnergy = 5; ps.Energy = 2; os.Energy = 1;
        ps.QuestPoints = 0; ps.QuestMilestone = 0; os.QuestPoints = 0; os.QuestMilestone = 0;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int again = RuleCore.RunWhenSkullActiveEnvAbilityRowsForTest(ctx, who);
        RuleCore.PumpActionQueues(ctx);
        bool ok = wages != null && attached && m0 != null && m1 != null && m0.Health == 3 && m1.Health == 3
               && dInv == 1 && dRows == 0 && again == 0
               && ps.MaxEnergy == 5 && os.MaxEnergy == 5 && ps.Energy == 2 && os.Energy == 1
               && ps.QuestPoints == 0 && ps.QuestMilestone == 0 && os.QuestPoints == 0 && os.QuestMilestone == 0;
        Ok(ok, "NEG.WagesOfRetribution.spellType0.earnerP" + who + ".notDispatchedBySkullHook",
           "wages=" + (wages != null) + " spellType=" + (wages != null ? wages.SpellType : -999) + " attached=" + attached + " | dInv=" + dInv + " (expect +1：钩子扫过) dRows=" + dRows + " (expect 0) direct again=" + again
           + " | MaxEnergy " + ps.MaxEnergy + "/" + os.MaxEnergy + " current Energy " + ps.Energy + "/" + os.Energy + " QuestPoints " + ps.QuestPoints + "/" + os.QuestPoints + " minion hp " + (m0 != null ? m0.Health : -1) + "/" + (m1 != null ? m1.Health : -1) + " (expect 5/5, 2/1, 0/0, 3/3 全不动)");
    }

    /// <summary>环境模板但只有 trigger90 ca60（BL60 Daemonic Feast）：遇 EarnedSkull 不跑任何行（旧口只认 trigger640 ca60、新口只认 trigger640 非 ca60）。</summary>
    static void FeastTrigger90IgnoresSkullCase(List<CardDef> pool, List<CardDef> env, int seed, int who)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, "BL60", FeastId, 0);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.MaxEnergy = 5; os.MaxEnergy = 5; ps.Energy = 2; os.Energy = 1;
        int inv0 = Inv(), rows0 = Rows();
        FireSkull(ctx, who);
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        bool ok = armed && dInv == 1 && dRows == 0 && ps.MaxEnergy == 5 && os.MaxEnergy == 5 && ps.Energy == 2 && os.Energy == 1;
        Ok(ok, "NEG.DaemonicFeast.trigger90EnvTemplate.earnerP" + who + ".ignoresEarnedSkull.zeroRows",
           "armed=" + armed + " | dInv=" + dInv + " (expect +1) dRows=" + dRows + " (expect 0) | MaxEnergy " + ps.MaxEnergy + "/" + os.MaxEnergy + " current Energy " + ps.Energy + "/" + os.Energy + " (expect 5/5, 2/1 untouched)");
    }

    /// <summary>错事件：真部队阵亡走 Die(90) —— 新口不被调用（dInv=0、dRows=0），挂着的 Toxic Fumes / Aerial Clash 的 trigger640 行一行都不跑。</summary>
    static void DieDoesNotInvokeNonEnergyEnvRowsCase(List<CardDef> pool, List<CardDef> env, int seed, string envId, string tplId, string label)
    {
        var ctx = Ctx(pool, seed);
        bool armed = Arm(ctx, env, envId, tplId, 0);
        StockDeck(ctx, pool, 0, 4); StockDeck(ctx, pool, 1, 4);
        int s0, s1, s2;
        var a = Spawn(ctx, pool, "UM6", 0, out s0);   // 将被 99 真伤害击杀
        var b = Spawn(ctx, pool, "UM6", 0, out s1);   // P0 幸存部队：若 trigger640 行被 Die 误跑，Toxic 会把它打到 2
        var c = Spawn(ctx, pool, "UM6", 1, out s2);   // P1 部队：同上
        var h0 = ctx.Players[0].Warlord; var h1 = ctx.Players[1].Warlord;
        bool deployed = a != null && b != null && c != null;
        int hb0 = ctx.Players[0].Hand.Count, hb1 = ctx.Players[1].Hand.Count;
        int inv0 = Inv(), rows0 = Rows();
        int dealt = a != null ? RuleCore.HurtForTest(ctx, a, 99, "B465ENV.DIE") : 0;
        RuleCore.PumpActionQueues(ctx);
        bool died = a != null && (!a.IsAlive || !ReferenceEquals(ctx.Players[0].Board[s0], a));
        int dInv = Inv() - inv0, dRows = Rows() - rows0;
        int hP0 = ctx.Players[0].Hand.Count, hP1 = ctx.Players[1].Hand.Count;
        bool ok = armed && deployed && dealt > 0 && died && b.Health == 3 && c.Health == 3 && h0.Health == 30 && h1.Health == 30
               && hP0 == hb0 && hP1 == hb1 && hb0 == 0 && hb1 == 0 && dInv == 0 && dRows == 0;
        Ok(ok, "NEG." + label + ".DieEventDoesNotInvokeNonEnergyEnvRows",
           "armed=" + armed + " deployed=" + deployed + " died=" + died + " dealt=" + dealt + " | dInv=" + dInv + " (expect 0) dRows=" + dRows + " (expect 0) survivors hp P0=" + (b != null ? b.Health : -1) + " P1=" + (c != null ? c.Health : -1) + " (expect 3/3 untouched)"
           + " | hands " + hb0 + "/" + hb1 + " -> " + hP0 + "/" + hP1 + " (expect 0/0 -> 0/0：Aerial 不在 Die 抽牌；Toxic 不在 Die 扣血)");
    }

    static void SectionNegativeControls(List<CardDef> pool, List<CardDef> env)
    {
        Ca60OnlyTemplateUntouchedCase(pool, env, 46611, "DA64", StarOrbitId, "StarOrbit", 0);
        Ca60OnlyTemplateUntouchedCase(pool, env, 46612, "UM51", ThunderId, "Thunderstorm", 1);
        NonEnvTemplateIgnoredCase(pool, 46613, 0);
        FeastTrigger90IgnoresSkullCase(pool, env, 46614, 0);
        DieDoesNotInvokeNonEnergyEnvRowsCase(pool, env, 46615, "GSC62", ToxicId, "ToxicFumes");
        DieDoesNotInvokeNonEnergyEnvRowsCase(pool, env, 46616, "UM49", AerialId, "AerialClash");
    }
}
