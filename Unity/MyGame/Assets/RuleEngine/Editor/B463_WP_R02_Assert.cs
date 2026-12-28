// B463_WP_R02_Assert.cs — 会话463 追加 · WP-R02「对手 / 双方 / 阵亡者 加能量」路由与双侧执行断言
//
// 背景：只读审计 R-02 唯一待证项 —— 正文路 ApplyManaBuff 不支持 enemyPlayer 能量，模板路 B115 看似支持双侧，
//       但未证实进攻卡（环境卡）附魔触发是否端到端走到 B115。本文件把「静态取证」变成可复跑的 Editor 读数。
//
// 判据来源：cards_truth.json / enchantment_templates.json / offensive_env_cards.json（只读）。
//   · UM51 Thunderstorm / DA64 Star Orbit（对手 +1 Energy）：offensive card ca30 ta120 → 附魔模板 trigger 640，含两行 ca60：
//       row enemyPlayer=1 createMana=1（给 1-owner）、row friendlyPlayer=1 createMana=1（给 owner）。
//   · BL60 Daemonic Feast（阵亡者=其 owner refill 1）：offensive card ca30 ta120 → 模板 trigger 90，含两行 ca60：
//       row friendlyPlayer=1 refillMana=1、row enemyPlayer=1 refillMana=1。
//   · ASH59 / AM65 / SW63（双方各 +1 Energy，开局）：manaBuff 在**环境卡自己的** trigger0 ca60 行上（friendly=1 且 enemy=1）。
//
// 三组读数（前缀 [B463R02]）：
//   PIN  —— 真实入口 RuleCore.RunAbilityOfAnotherCard(envCard,"ThisCardPlayed",seat,…) 真的挂了哪张模板到谁的督军。
//   EXEC —— 公开模板执行器闸 RuleCore.RunEnchantmentLogicRowsForTest（B115.RunEnchantmentLogicRows）在内存对局里逐行跑出的能量差。
//           只证明「B115 的双侧管道本身能跑、各加 1 不重复」；⚠️ 它绕开了事件派发闸与行级 playersAffected，不是端到端。
//   GAP  —— 期望取自**卡面文本**、入口取真实事件/真实环境入口的端到端读数。静态取证预测它们当前**不达标**：
//             (a) 模板即使挂上，When 事件（earnedskull=640 / die=90）只走 BroadcastWhen → FireBoardWhenListener 的正文 op 路，
//                 不调用 FireEnchantmentAbilitiesByNumber / RunEnchantmentLogicRows；数值路生产调用点只有 60/185/187/210/410。
//             (b) ASH59 / SW63（及 AM65 的 ca60 行）在 CardDatabase.EnsureOffensiveEnvGrantsMerged 里被 ca!=30/40 剔出反查表，
//                 RunAbilityOfAnotherCard 只挂 ca30/40 的附魔、不执行环境卡自己的 ca60 行。
//           GAP 计入单独的 Gap 计数（不是 Fail：它们是尚未接线的真实缺口读数；若哪天真接上，该条自动变成 PASS）。
//
// 预期（静态预测；首版只读基线实跑为 pass=21 fail=0 gap=8）：WP-R02 第一步落地后 ASH59 / AM65 / SW63 三条 GAP 转为 PASS，
//   [B463R02] TOTAL pass=24 fail=0 gap=5（剩余 5 条为 UM51×2 / DA64 / BL60×2 的 When 事件派发缺口）。
// 第二步落地后预期 pass=29 fail=0 gap=0。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B463_WP_R02_Assert.Run -quit -logFile <日志>
// 不启动场景/Player/服务端；不写盘；不碰真实存档。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B463_WP_R02_Assert
{
    const string Tag = "[B463R02]";
    const string ThunderstormId = "d722e8df0e8bbb944b5d6d1fc80e2cb5";
    const string StarOrbitId = "13fc6dfbba030b643a1e8893a611c88e";
    const string DaemonicFeastId = "ba33eab5a0587d34d8809cfae2f14058";
    const string FactoriesOverdriveId = "6e2399fed068fd3409bd2c1cf4b5bbd0";

    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + " | " + detail); }
    }

    static void GapExpect(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + " | " + detail); }
        else { Gap++; Debug.LogError(Tag + " GAP " + name + " | " + detail); }
    }

    static void Obs(string name, string detail) { Debug.Log(Tag + " OBS " + name + " | " + detail); }

    static CardDef Get(List<CardDef> list, string id)
    {
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].Id == id) return list[i];
        return null;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B463R02_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B463R02_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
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

    static string EnchIds(PlayerState ps)
    {
        if (ps == null || ps.Warlord == null || ps.Warlord.Instance == null) return "<no-instance>";
        var ids = new List<string>();
        foreach (var e in ps.Warlord.Instance.ActiveEnchantments) ids.Add(e != null && e.Card != null ? e.Card.Id : "<null>");
        return string.Join(",", ids.ToArray());
    }

    static bool HasEnch(PlayerState ps, string tplId)
    {
        if (ps == null || ps.Warlord == null || ps.Warlord.Instance == null) return false;
        foreach (var e in ps.Warlord.Instance.ActiveEnchantments) if (e != null && e.Card != null && e.Card.Id == tplId) return true;
        return false;
    }

    static ActiveEnchantment EnchOf(BattleContext ctx, int seat, string tplId)
    {
        if (ctx == null || ctx.Players[seat] == null || ctx.Players[seat].Warlord == null || ctx.Players[seat].Warlord.Instance == null) return null;
        foreach (var e in ctx.Players[seat].Warlord.Instance.ActiveEnchantments) if (e != null && e.Card != null && e.Card.Id == tplId) return e;
        return null;
    }

    static int SlotOf(PlayerState ps, UnitState u)
    {
        for (int i = 0; i < ps.Board.Length; i++) if (ReferenceEquals(ps.Board[i], u)) return i;
        return -1;
    }

    /// <summary>真实引擎入口：开局 ApplyEnvEffect 那一跳（BattleDriver.ApplyEnvWarlordAbilityOnce 同形）。</summary>
    static bool ApplyEnv(BattleContext ctx, CardDef envCard, int seat)
    {
        if (ctx == null || envCard == null) return false;
        var hero = ctx.Players[seat] != null ? ctx.Players[seat].Warlord : null;
        bool ran = RuleCore.RunAbilityOfAnotherCard(ctx, envCard, "ThisCardPlayed", seat, null,
                                                    actingCard: hero, targetCard: null, by: "B463R02");
        RuleCore.PumpActionQueues(ctx);
        return ran;
    }

    /// <summary>本件唯一入口（Unity -executeMethod 可直接调）。</summary>
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        var pool = CardDatabase.Load();
        var env = CardDatabase.OffensiveEnvCards;
        Ok(pool != null && pool.Count > 1000, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(env != null && env.Count == 39, "DATA.env.count39", "envCards=" + (env == null ? -1 : env.Count));
        Try(delegate { SectionData(pool); }, "DATA");
        Try(delegate { SectionAttach(pool, env); }, "PIN");
        Try(delegate { SectionExecutor(pool, env); }, "EXEC");
        Try(delegate { SectionBaseline(pool); }, "BASE");
        Try(delegate { SectionGaps(pool, env); }, "GAP");
        Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
    }

    static void Try(Action a, string section)
    {
        try { a(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }

    // ==================================================================
    //  DATA · 真表读数（前提；不成立则后面全是空转）
    // ==================================================================
    static void Tally(CardDef t, int trigger, out int total, out int ca60, out int enemyCreate, out int friendlyCreate,
                      out int enemyRefill, out int friendlyRefill, out int amountOne)
    {
        total = ca60 = enemyCreate = friendlyCreate = enemyRefill = friendlyRefill = amountOne = 0;
        var rows = t != null ? t.TriggerAbilityRowsOf(trigger) : null;
        if (rows == null) return;
        total = rows.Length;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            if (r == null || r.Ca != 60) continue;
            var mb = t.AbilityManaBuffAt(r.Ab, r.Lg);
            if (mb == null) continue;
            ca60++;
            if (mb.ManaAmount == 1) amountOne++;
            bool en = mb.EnemyPlayer > 0, fr = mb.FriendlyPlayer > 0;
            if (en && !fr && mb.CreateMana > 0 && mb.RefillMana <= 0) enemyCreate++;
            if (fr && !en && mb.CreateMana > 0 && mb.RefillMana <= 0) friendlyCreate++;
            if (en && !fr && mb.RefillMana > 0 && mb.CreateMana <= 0) enemyRefill++;
            if (fr && !en && mb.RefillMana > 0 && mb.CreateMana <= 0) friendlyRefill++;
        }
    }

    static void SectionData(List<CardDef> pool)
    {
        var ctx = Ctx(pool, 100);
        int total, ca60, ec, fc, er, fr, a1;
        var storm = ctx.FindEnchantmentTemplate(ThunderstormId);
        Tally(storm, 640, out total, out ca60, out ec, out fc, out er, out fr, out a1);
        Ok(storm != null && total == 2 && ca60 == 2 && ec == 1 && fc == 1 && er == 0 && fr == 0 && a1 == 2,
           "DATA.UM51.Thunderstorm.trigger640.rows",
           "tpl=" + (storm != null) + " rows=" + total + " ca60=" + ca60 + " enemyCreate=" + ec + " friendlyCreate=" + fc + " amount1=" + a1);

        var orbit = ctx.FindEnchantmentTemplate(StarOrbitId);
        Tally(orbit, 640, out total, out ca60, out ec, out fc, out er, out fr, out a1);
        Ok(orbit != null && total == 2 && ca60 == 2 && ec == 1 && fc == 1 && er == 0 && fr == 0 && a1 == 2,
           "DATA.DA64.StarOrbit.trigger640.rows",
           "tpl=" + (orbit != null) + " rows=" + total + " ca60=" + ca60 + " enemyCreate=" + ec + " friendlyCreate=" + fc + " amount1=" + a1);

        var feast = ctx.FindEnchantmentTemplate(DaemonicFeastId);
        Tally(feast, 90, out total, out ca60, out ec, out fc, out er, out fr, out a1);
        Ok(feast != null && total == 2 && ca60 == 2 && ec == 0 && fc == 0 && er == 1 && fr == 1 && a1 == 2,
           "DATA.BL60.DaemonicFeast.trigger90.rows",
           "tpl=" + (feast != null) + " rows=" + total + " ca60=" + ca60 + " enemyRefill=" + er + " friendlyRefill=" + fr + " amount1=" + a1);
    }

    // ==================================================================
    //  PIN · 真实环境入口挂载映射
    // ==================================================================
    static void AttachCase(List<CardDef> pool, List<CardDef> env, int seed, string envId, string expectTpl)
    {
        var ctx = Ctx(pool, seed);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        int b0 = EnchCount(ps), b1 = EnchCount(os);
        var card = Get(env, envId);
        bool ran = ApplyEnv(ctx, card, 0);
        int a0 = EnchCount(ps), a1 = EnchCount(os);
        string detail = "envCard=" + (card != null ? card.Id : "<null>") + " ran=" + ran
                      + " owner(P0) ench " + b0 + "->" + a0 + " [" + EnchIds(ps) + "]"
                      + " opp(P1) ench " + b1 + "->" + a1 + " [" + EnchIds(os) + "]";
        if (string.IsNullOrEmpty(expectTpl))
            Ok(card != null && ran && a0 == b0 && a1 == b1, "PIN.attach." + envId + ".noEnchantmentAttached", detail + " (ran=True 来自该卡自己的开局 ca60 能量行；仍不挂任何附魔)");
        else
            Ok(card != null && ran && a0 - b0 == 1 && a1 - b1 == 0 && HasEnch(ps, expectTpl),
               "PIN.attach." + envId + ".toOwnerWarlord." + ShortName(expectTpl), detail + " expectTpl=" + ShortName(expectTpl));
    }

    static string ShortName(string tplId)
    {
        if (tplId == ThunderstormId) return "Thunderstorm";
        if (tplId == StarOrbitId) return "StarOrbit";
        if (tplId == DaemonicFeastId) return "DaemonicFeast";
        if (tplId == FactoriesOverdriveId) return "FactoriesOverdrive";
        return tplId;
    }

    static void SectionAttach(List<CardDef> pool, List<CardDef> env)
    {
        AttachCase(pool, env, 2001, "UM51", ThunderstormId);
        AttachCase(pool, env, 2002, "DA64", StarOrbitId);
        AttachCase(pool, env, 2003, "BL60", DaemonicFeastId);
        AttachCase(pool, env, 2004, "AM65", FactoriesOverdriveId);
        AttachCase(pool, env, 2005, "ASH59", null);
        AttachCase(pool, env, 2006, "SW63", null);
    }

    // ==================================================================
    //  EXEC · B115 模板执行器：逐行双侧加能量（公开自检门，等价于真附魔趟里 eops 为空那一跳）
    // ==================================================================
    static void SectionExecutor(List<CardDef> pool, List<CardDef> env)
    {
        // ---- UM51 Thunderstorm：trigger640，两行 ca60（enemy → 1-owner，friendly → owner）----
        {
            var ctx = Ctx(pool, 3001);
            bool attached = ApplyEnv(ctx, Get(env, "UM51"), 0);
            var w0 = ctx.Players[0].Warlord; int slot0 = SlotOf(ctx.Players[0], w0);
            var e = EnchOf(ctx, 0, ThunderstormId);
            int m0 = ctx.Players[0].MaxEnergy, m1 = ctx.Players[1].MaxEnergy, en0 = ctx.Players[0].Energy, en1 = ctx.Players[1].Energy;
            int n = e != null ? RuleCore.RunEnchantmentLogicRowsForTest(ctx, e, w0, 0, slot0, 640, "EarnedSkull", w0, null) : -1;
            int dm0 = ctx.Players[0].MaxEnergy - m0, dm1 = ctx.Players[1].MaxEnergy - m1;
            int de0 = ctx.Players[0].Energy - en0, de1 = ctx.Players[1].Energy - en1;
            Obs("UM51.executor.trigger640.deltas", "rowsApplied=" + n + " P0(owner) MaxEnergy " + dm0 + " Energy " + de0 + " | P1(opponent) MaxEnergy " + dm1 + " Energy " + de1);
            Ok(attached && e != null && n == 2 && dm1 == 1, "EXEC.UM51.enemyRow.opponentMaxEnergyPlus1",
               "attached=" + attached + " rowsApplied=" + n + " P1 MaxEnergy delta=" + dm1 + " (row enemyPlayer=1, createMana=1)");
            Ok(attached && e != null && dm0 == 1, "EXEC.UM51.friendlyRow.ownerMaxEnergyPlus1",
               "P0 MaxEnergy delta=" + dm0 + " (row friendlyPlayer=1, createMana=1 — 机械读数；是否该随该 trigger 一起跑见 GAP/报告)");
            Ok(de0 == 0 && de1 == 0, "EXEC.UM51.createMana.leavesCurrentEnergyUntouched", "Energy deltas P0=" + de0 + " P1=" + de1);
        }

        // ---- DA64 Star Orbit：同形（对手确实 +1 MaxEnergy）----
        {
            var ctx = Ctx(pool, 3002);
            bool attached = ApplyEnv(ctx, Get(env, "DA64"), 0);
            var w0 = ctx.Players[0].Warlord; int slot0 = SlotOf(ctx.Players[0], w0);
            var e = EnchOf(ctx, 0, StarOrbitId);
            int m0 = ctx.Players[0].MaxEnergy, m1 = ctx.Players[1].MaxEnergy;
            int n = e != null ? RuleCore.RunEnchantmentLogicRowsForTest(ctx, e, w0, 0, slot0, 640, "EarnedSkull", w0, null) : -1;
            int dm0 = ctx.Players[0].MaxEnergy - m0, dm1 = ctx.Players[1].MaxEnergy - m1;
            Obs("DA64.executor.trigger640.deltas", "rowsApplied=" + n + " P0(owner) MaxEnergy " + dm0 + " | P1(opponent) MaxEnergy " + dm1);
            Ok(attached && e != null && n == 2 && dm1 == 1, "EXEC.DA64.enemyRow.opponentMaxEnergyPlus1",
               "attached=" + attached + " rowsApplied=" + n + " P1 MaxEnergy delta=" + dm1);
            Ok(attached && e != null && dm0 == 1, "EXEC.DA64.friendlyRow.ownerMaxEnergyPlus1",
               "P0 MaxEnergy delta=" + dm0 + " (机械读数；语义见报告)");
        }

        // ---- BL60 Daemonic Feast：trigger90，两行 ca60（friendly refill → owner，enemy refill → 1-owner）----
        {
            var ctx = Ctx(pool, 3003);
            bool attached = ApplyEnv(ctx, Get(env, "BL60"), 0);
            var w0 = ctx.Players[0].Warlord; int slot0 = SlotOf(ctx.Players[0], w0);
            var e = EnchOf(ctx, 0, DaemonicFeastId);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            ps.MaxEnergy = 10; os.MaxEnergy = 10; ps.Energy = 5; os.Energy = 5;
            int n = e != null ? RuleCore.RunEnchantmentLogicRowsForTest(ctx, e, w0, 0, slot0, 90, "OtherUnitDeath", w0, null) : -1;
            Obs("BL60.executor.trigger90.bothBelowMax", "rowsApplied=" + n + " P0(owner) Energy " + ps.Energy + "/" + ps.MaxEnergy + " | P1(opponent) Energy " + os.Energy + "/" + os.MaxEnergy);
            Ok(attached && e != null && n == 2 && ps.Energy == 6 && ps.MaxEnergy == 10, "EXEC.BL60.friendlyRow.ownerRefillsPlus1",
               "rowsApplied=" + n + " P0 Energy=5->" + ps.Energy + " Max=" + ps.MaxEnergy);
            Ok(attached && e != null && os.Energy == 6 && os.MaxEnergy == 10, "EXEC.BL60.enemyRow.opponentRefillsPlus1",
               "P1 Energy=5->" + os.Energy + " Max=" + os.MaxEnergy);
        }

        // ---- BL60 负例：对手已满能量 ⇒ 对手那条 refill 被上限夹住；owner 仍只 +1（不重复加、不串池）----
        {
            var ctx = Ctx(pool, 3004);
            bool attached = ApplyEnv(ctx, Get(env, "BL60"), 0);
            var w0 = ctx.Players[0].Warlord; int slot0 = SlotOf(ctx.Players[0], w0);
            var e = EnchOf(ctx, 0, DaemonicFeastId);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            ps.MaxEnergy = 10; ps.Energy = 5; os.MaxEnergy = 10; os.Energy = 10;
            int n = e != null ? RuleCore.RunEnchantmentLogicRowsForTest(ctx, e, w0, 0, slot0, 90, "OtherUnitDeath", w0, null) : -1;
            Ok(attached && e != null && ps.Energy == 6 && os.Energy == 10 && ps.MaxEnergy == 10 && os.MaxEnergy == 10,
               "EXEC.BL60.opponentAtCap.ownerStillExactlyPlus1", "rowsApplied=" + n + " P0 Energy=5->" + ps.Energy + " P1 Energy=10->" + os.Energy);
        }
    }

    // ==================================================================
    //  BASE · 负例：主池 friendly-only 能量文本仍走正文路，只给己方、只给一次
    // ==================================================================
    static void SectionBaseline(List<CardDef> pool)
    {
        var ctx = Ctx(pool, 4001);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var um32 = Get(pool, "UM32");   // Tactical Insight · 1 费战术 · 「Refill 2 Energy」· abilityMana{amount2,friendly1,refill1}
        bool pilotOwned = um32 != null && RuleCore.StructuredPilotOwnsTriggerForTest(um32, 0);
        Ok(um32 != null && !pilotOwned, "BASE.UM32.precondition.textLaneOwner", "card=" + (um32 != null) + " pilotOwned(trigger0)=" + pilotOwned);
        ps.MaxEnergy = 10; ps.Energy = 3; os.MaxEnergy = 10; os.Energy = 5;
        ps.Hand.Clear(); os.Hand.Clear();
        // 🔴 夹具必须把真卡的**实例**放进手牌：PlayCard 只从 ctx.Players[p].Hand[handIdx] 取牌；
        //    手牌为空时第一句索引闸就返回 ErrBadHand(1)（0 费也不扣），根本到不了解析/结算 —— 首跑 CASE 失败即此。
        var inst = um32 != null ? ctx.NewInstance(um32) : null;
        if (inst != null) ps.Hand.Add(inst);
        int handBefore = ps.Hand.Count;
        int landed = -1;
        int code = um32 != null ? RuleCore.PlayCard(ctx, 0, 0, 0, out landed) : -1;
        RuleCore.PumpActionQueues(ctx);
        Ok(um32 != null && inst != null && code == RuleCodes.OK && ps.MaxEnergy == 10 && ps.Energy == 4 && os.MaxEnergy == 10 && os.Energy == 5,
           "BASE.UM32.refill2.ownerOnlyExactlyOnce",
           "handBefore=" + handBefore + " landed=" + landed + " PlayCard code=" + code + " P0 Energy 3->cost1->refill2 = " + ps.Energy + "/" + ps.MaxEnergy + " (expect 4) | P1 Energy=" + os.Energy + "/" + os.MaxEnergy + " (expect untouched 5)");
    }

    // ==================================================================
    //  GAP · 端到端（卡面文本期望 vs 真实入口实际读数）
    // ==================================================================
    static void SkullGap(List<CardDef> pool, List<CardDef> env, int seed, string envId, string tplId, int earner)
    {
        var ctx = Ctx(pool, seed);
        bool applied = ApplyEnv(ctx, Get(env, envId), 0);            // 环境卡由先手 P0 选
        bool attached = tplId != null && HasEnch(ctx.Players[0], tplId);
        int m0 = ctx.Players[0].MaxEnergy, m1 = ctx.Players[1].MaxEnergy;
        var damaged = ctx.Players[1 - earner].Warlord;               // 谁掉血跨过骷髅阈值，对面得骷髅
        RuleCore.BroadcastEarnedSkull(ctx, earner, damaged);        // 真实 640 广播入口（NoteWarlordHealthForSkulls 的唯一下游）
        RuleCore.PumpActionQueues(ctx);
        int dm0 = ctx.Players[0].MaxEnergy - m0, dm1 = ctx.Players[1].MaxEnergy - m1;
        int expGainer = 1 - earner, expOwnerDelta = expGainer == 0 ? 1 : 0, expOppDelta = expGainer == 1 ? 1 : 0;
        GapExpect(applied && dm0 == expOwnerDelta && dm1 == expOppDelta,
                  "GAP." + envId + ".earnerP" + earner + ".opponentGains1Energy",
                  "envApplied=" + applied + " tplAttachedToP0=" + attached + " BroadcastEarnedSkull(who=P" + earner + ") -> MaxEnergy delta P0=" + dm0 + " P1=" + dm1
                  + " | card text expects earner P" + earner + " opponent P" + expGainer + " +1 only");
    }

    static void BothGainGap(List<CardDef> pool, List<CardDef> env, int seed, string envId)
    {
        var ctx = Ctx(pool, seed);
        int m0 = ctx.Players[0].MaxEnergy, m1 = ctx.Players[1].MaxEnergy;
        bool applied = ApplyEnv(ctx, Get(env, envId), 0);
        int dm0 = ctx.Players[0].MaxEnergy - m0, dm1 = ctx.Players[1].MaxEnergy - m1;
        int ce0 = ctx.Players[0].Energy, ce1 = ctx.Players[1].Energy;
        GapExpect(dm0 == 1 && dm1 == 1 && ce0 == 10 && ce1 == 10 && applied, "GAP." + envId + ".matchStart.bothPlayersGain1Energy",
                  "RunAbilityOfAnotherCard(ThisCardPlayed, seat=P0) returned=" + applied + " -> MaxEnergy delta P0=" + dm0 + " P1=" + dm1
                  + " current Energy P0=" + ce0 + " P1=" + ce1 + " (createMana：只抬上限+permanent bonus，当前能量应不动) | card text expects both +1");
    }

    static void FeastGap(List<CardDef> pool, List<CardDef> env, int seed, int dyingSide)
    {
        var ctx = Ctx(pool, seed);
        bool applied = ApplyEnv(ctx, Get(env, "BL60"), 0);
        bool attached = HasEnch(ctx.Players[0], DaemonicFeastId);
        var um6 = Get(pool, "UM6");                                 // Primaris Intercessor：无正文普通部队
        int slot = -1;
        bool deployed = um6 != null && RuleCore.DeployFree(ctx, dyingSide, ctx.NewInstance(um6), out slot);
        RuleCore.PumpActionQueues(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.MaxEnergy = 10; os.MaxEnergy = 10; ps.Energy = 5; os.Energy = 5;
        var troop = deployed && slot >= 0 && slot < ctx.Players[dyingSide].Board.Length ? ctx.Players[dyingSide].Board[slot] : null;
        int hpBefore = troop != null ? troop.Health : -1;
        int dealt = troop != null ? RuleCore.HurtForTest(ctx, troop, 99, "B463R02") : 0;   // 真伤害入口 → CleanupDeaths → BroadcastWhen(die)
        RuleCore.PumpActionQueues(ctx);
        bool died = troop != null && (!troop.IsAlive || !ReferenceEquals(ctx.Players[dyingSide].Board[slot], troop));
        int d0 = ps.Energy - 5, d1 = os.Energy - 5;
        int exp0 = dyingSide == 0 ? 1 : 0, exp1 = dyingSide == 1 ? 1 : 0;
        GapExpect(applied && deployed && died && d0 == exp0 && d1 == exp1 && ps.MaxEnergy == 10 && os.MaxEnergy == 10,
                  "GAP.BL60.troopOfP" + dyingSide + "Dies.itsOwnerRefills1Energy",
                  "envApplied=" + applied + " tplAttachedToP0=" + attached + " deployed=" + deployed + " hpBefore=" + hpBefore + " dealt=" + dealt + " died=" + died
                  + " -> Energy delta P0=" + d0 + " P1=" + d1 + " MaxEnergy P0=" + ps.MaxEnergy + " P1=" + os.MaxEnergy
                  + " | card text expects dying troop owner P" + dyingSide + " refill +1 only");
    }

    static void SectionGaps(List<CardDef> pool, List<CardDef> env)
    {
        SkullGap(pool, env, 5001, "UM51", ThunderstormId, 0);
        SkullGap(pool, env, 5002, "UM51", ThunderstormId, 1);
        SkullGap(pool, env, 5003, "DA64", StarOrbitId, 0);
        BothGainGap(pool, env, 5004, "ASH59");
        BothGainGap(pool, env, 5005, "AM65");
        BothGainGap(pool, env, 5006, "SW63");
        FeastGap(pool, env, 5007, 0);
        FeastGap(pool, env, 5008, 1);
    }
}
