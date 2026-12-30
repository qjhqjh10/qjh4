// B479_TAU42_Assert.cs — 会话479 · T4 · TAU42 Experimental Drones（W5 通用附魔模板 · trigger190 OtherUnitSummoned）行为级断言
//
// 裁定（会话479 主对话）：TAU42 走 EnchantmentExecutor_B478 的通用非环境附魔模板派发口是合法真实现（与 BL75 同机制）。
//   旧 RuleEngineTest.cs TestDeployBuffAndCostMore ③ 以 `ctx.PersistentEffects` 是否登记 deploy / 旧 ResolveDeploy 日志串
//   （「登记了**常驻效果**」「部署触发段：」「盯上」）判定，并把「有没有旧常驻记录」当作夹具是否部署 Drone 的开关 ——
//   那是旧文本实现耦合。现改为行为级：真实打出 TAU42 → 模板挂到己方督军 → 真召唤己方 Drone 时只给该 Drone 发 shield（存在词，值 0）。
//   ⛔ 产品不伪造 PersistentEffects / 旧日志串；本文件只读真实状态与真实诊断计数（不把旧串当判据）。
//
// 原版依据（只读 d:/2/tools/decomp_full/，本波现读）：
//   · BattleManagerSupport__BroadcastUnitSummoned.c：新单位先 ResolveUnitSummoned(self,self)，再对全场其余在场卡逐一 ResolveUnitSummoned(observer, summoned)。
//   · CardScript__ResolveUnitSummoned.c：param_2 != this ⇒ RawCardScript__OnTrigger(raw, 0xbe=190 OtherUnitSummoned, bm, thisCard=观察者, actingCard=新单位, target, 0)。
//   · RawCardScript__TriggerAbilities.c 附魔尾块：观察者 activeEnchantments(+0x110) 逐件（未花）读附魔卡自己的 abilities，经 CardAbility__CanTriggerAbility(…, thisCard=载体, actingCard=新单位, target) 过闸。
//   · CardAbility__CanTriggerAbility.c：trigger 相等 + IsRightContext + CheckIfMeetsCriteria(thisCard, actingCard, target, ability+0x28 actingCardCriteria)；
//     本模板 actingCardCriteria = friendlyUnits:1 + includeMinions:1 + keywordFilter:30(drone) ⇒ 只有「己方 Drone」中的新召唤者 acting 命中；敌方 Drone / 己方非 Drone 被闸拒。
//   · AbilityLogic__GetTargets.c ta80 actingCard（Engine 唯一实现 ResolveEnchantmentRowTargets case80）⇒ 目标就是被召唤的那只 Drone（不是载体、不是场上旧 Drone）。
//   · truth 模板 bfd9797b5365aa0429914f12ec4d6df2：trigger190，logic[0] chosenAbility30 / ta80 / buff{buffType3 addTrait, trait80 shield, traitValue 缺省0=空给}；
//     外层 TAU42 truth：trigger0 / ca30 / ta120 / selectFromChooseResolution1 / buffType12 enchantment m_PathID -6317540647689107148 / effectText ExperimentalDronesEffect；
//     engine TAU42.enchantment 授予行 token/trigger0/buffType12/ta120/ab0/lg0 与模板一致。trait 80 → DefinedTraitName="shield"；traitValue<=0 → AddKeyword("shield",0)（存在判 Has，数值钳0）。
//
// 真实生产路径（断言全部走真入口，不直调执行器）：
//   PlayTactic/PlayCard(TAU42) → StructuredAbility_SpecialBuff.RunTacticBodyOpsWithSpecialBuffOwner（W5 单 owner 挂模板到己方督军；旧正文/DoPersist 不跑）
//   → 真实 PlayCard(Drone)/DeployFree(Drone) → BroadcastWhenCore(Deploy) → EnchantmentExecutor_B478.RunGenericB478OnPlayOrDeploy(trigger190)
//   → EnvB466AbilityGate(friendlyUnits+includeMinions+keywordFilter30) → RunEnvB466RunAbility → RunEnchantmentLogicRows ca30 ta80 → ApplyAbilityBuff case3 addTrait。
//
// 入口：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B479_TAU42_Assert.Run -logFile <日志>
//   ⚠️ 本文件同时被 RuleEngineTest.cs 的 TAU42 段（TestDeployBuffAndCostMore ③）调用，结果计入 RuleEngineTest.Run 聚合；
//   ⛔ 不要再在 RuleEngineTest.Run 顶层重复注册，否则同一轮会计两次。TAG `[B479TAU42]`（与主对话其它 B479_* 断言不重名）。
// 本代理只跑 Roslyn 类型检查 + Python 静态自检，**未运行 Unity/Editor/Player/游戏/原版客户端**；下文 pass 数为静态推算，以主对话实跑日志为准。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_TAU42_Assert
{
    const string Tag = "[B479TAU42]";
    const string Tau42Token = "bfd9797b5365aa0429914f12ec4d6df2";
    const string DroneEarlyId = "TAU6";   // Gun Drone · keyword 30(Drone) · cost 2
    const string DroneBId = "TAU8";       // Missile Drone · keyword 30 · cost 2
    const string DroneCId = "TAU7";       // Marker Drone · keyword 30 · cost 2
    const string NonDroneId = "TAU5";     // Fire Warrior · keyword 5(Infantry) · cost 2 · 非 Drone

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
    /// <summary>只重置本文件读取的两只诊断计数器（W5 战术正文次数 / B478 通用模板实际结算行数）；不碰其它 owner 的账。</summary>
    static void ResetMine()
    {
        RuleCore.ResetStructuredSpecialBuffForTest();
        RuleCore.ResetGenericTemplateDispatchForTest();
    }

    static CardDef Pad(int p, int i)
    {
        return new CardDef("B479_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0);
    }
    /// <summary>合成督军（与 B478_SpecialBuffR2_Assert.NewCtx 同形：subtype "Warlord"）+ 真卡池；双方牌库各 6 张白板垫牌；Energy=10/10；Active=0。</summary>
    static BattleContext NewCtx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B479_HERO0", "Hero0", "hero", "", null, "AstraMilitarum", 0, 3, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B479_HERO1", "Hero1", "hero", "", null, "Goff", 0, 3, 30, 0, null, subtype: "Warlord") };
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
    /// <summary>真开始 P0 回合（BeginTurn：清回合态/抽牌/回能全部走生产口），再把 P0 能量抬到足够打多张真卡。</summary>
    static BattleContext Ready(List<CardDef> pool, int seed, int energy)
    {
        var ctx = NewCtx(pool, seed);
        RuleCore.BeginTurn(ctx);
        var ps = ctx.Players[0];
        ps.Energy = energy; ps.MaxEnergy = energy;
        return ctx;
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
    static int CountShieldOnBoard(BattleContext ctx, int side)
    {
        int n = 0; var b = ctx.Players[side].Board;
        for (int s = 0; s < b.Length; s++) if (b[s] != null && b[s].Has("shield")) n++;
        return n;
    }

    /// <summary>真打出一张手牌单位（PlayCard 扣费 → 落位 → Deploy 广播 → Pump）。返回落位后的 UnitState（按实例引用找）。</summary>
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
    /// <summary>真打出 TAU42（PlayTactic；与旧 RuleEngineTest TAU42 段同入口）。返回 RuleCodes；读数用 out。</summary>
    static int PlayTau42(BattleContext ctx, int side, CardDef tau42, out CardInstance inst, out int energyBefore, out int energyAfter)
    {
        inst = null; energyBefore = -1; energyAfter = -1;
        if (ctx == null || tau42 == null) return RuleCodes.ErrBadHand;
        var ps = ctx.Players[side];
        inst = ctx.NewInstance(tau42);
        ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1;
        energyBefore = ps.Energy;
        int code = RuleCore.PlayTactic(ctx, side, idx, -1);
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
    static string DroneState(string label, UnitState u)
    {
        if (u == null) return label + "=null";
        return label + "{id=" + (u.Card != null ? u.Card.Id : "?") + ",shield=" + u.Has("shield") + ",hasShield=" + u.HasShield
             + ",kw=" + u.KwValue("shield") + ",hp=" + u.Health + "}";
    }

    // ------------------------------------------------------------------ DATA：真卡/真值/白名单登记
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var tau = Get(pool, "TAU42");
        Ok(tau != null && tau.Name == "Experimental Drones" && tau.Cost == 4, "DATA.realPool.TAU42.ExperimentalDrones.cost4",
           tau == null ? "missing" : "name=" + tau.Name + " cost=" + tau.Cost);
        var dEarly = Get(pool, DroneEarlyId);
        Ok(dEarly != null && dEarly.Name == "Gun Drone" && dEarly.Cost == 2, "DATA.realPool." + DroneEarlyId + ".GunDrone.cost2",
           dEarly == null ? "missing" : "name=" + dEarly.Name + " cost=" + dEarly.Cost);
        var dB = Get(pool, DroneBId);
        Ok(dB != null && dB.Name == "Missile Drone" && dB.Cost == 2, "DATA.realPool." + DroneBId + ".MissileDrone.cost2",
           dB == null ? "missing" : "name=" + dB.Name + " cost=" + dB.Cost);
        var dC = Get(pool, DroneCId);
        Ok(dC != null && dC.Name == "Marker Drone" && dC.Cost == 2, "DATA.realPool." + DroneCId + ".MarkerDrone.cost2",
           dC == null ? "missing" : "name=" + dC.Name + " cost=" + dC.Cost);
        var nd = Get(pool, NonDroneId);
        Ok(nd != null && nd.Name == "Fire Warrior" && nd.Cost == 2, "DATA.realPool." + NonDroneId + ".FireWarrior.nonDrone.cost2",
           nd == null ? "missing" : "name=" + nd.Name + " cost=" + nd.Cost);
        string tok = RuleCore.StructuredSpecialBuffTemplateIdForTest("TAU42");
        Ok(tok == Tau42Token, "DATA.whitelist.TAU42.templateId", "token=" + (tok ?? "null"));
        bool owned = tau != null && RuleCore.StructuredSpecialBuffOwnsTacticForTest(tau);
        bool auto = tau != null && RuleCore.StructuredSpecialBuffTacticIsAutoAllForTest(tau, null);
        bool body = tau != null && RuleCore.StructuredSpecialBuffOwnsTacticBodyForTest(tau, null);
        Ok(tau != null && owned && auto && body, "DATA.whitelist.TAU42.w5Owned.autoAll.body",
           "card=" + (tau != null) + " owned=" + owned + " autoAll=" + auto + " body=" + body);
        var probe = NewCtx(pool, 47900);
        var tmpl = probe.FindEnchantmentTemplate(Tau42Token);
        bool enabled = RuleCore.StructuredSpecialBuffTemplateDispatchEnabledForTest(tmpl);
        Ok(tmpl != null && enabled, "DATA.dispatchEnabled.TAU42Template.true", "tmpl=" + (tmpl != null) + " enabled=" + enabled);
    }

    // ------------------------------------------------------------------ POS：真打出 TAU42 → W5 单 owner 挂模板
    static void SectionPlayAttach(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47901, 40);
        var ps = ctx.Players[0]; var tau = Get(pool, "TAU42");
        CardInstance inst; int eb, ea;
        int code = PlayTau42(ctx, 0, tau, out inst, out eb, out ea);
        bool paid = tau != null && code == RuleCodes.OK && ea == eb - tau.Cost && inst != null && !ps.Hand.Contains(inst);
        Ok(paid, "TAU42.play.realTactic.paid.leavesHand", "code=" + code + " energy=" + eb + "->" + ea + " cost=" + (tau != null ? tau.Cost : -1) + " inHand=" + (inst != null && ps.Hand.Contains(inst)));
        var hero0 = ps.Warlord; var hero1 = ctx.Players[1].Warlord;
        bool attached = SbExec == 1 && EnchCount(hero0, Tau42Token) == 1 && EffCount(hero0, Tau42Token, 12) == 1 && !UntilFlag(hero0, Tau42Token, 12) && EnchCount(hero1, Tau42Token) == 0;
        Ok(attached, "TAU42.play.w5OwnsOnce.templateAttachedToOwnWarlord",
           "w5sb=" + SbExec + " enc0=" + EnchCount(hero0, Tau42Token) + " eff12=" + EffCount(hero0, Tau42Token, 12) + " until=" + UntilFlag(hero0, Tau42Token, 12) + " enc1=" + EnchCount(hero1, Tau42Token));
        int pe0 = PersistentCount(ctx, 0, null), pe1 = PersistentCount(ctx, 1, null);
        Ok(pe0 == 0 && pe1 == 0, "TAU42.play.singleOwner.noLegacyDeployPersistent", "persistent[owner0]=" + pe0 + " persistent[owner1]=" + pe1);
        Ok(GenRows == 0 && !hero0.Has("shield") && CountShieldOnBoard(ctx, 0) == 0, "TAU42.play.noImmediateShieldDispatch", "b478rows=" + GenRows + " shieldOnP0Board=" + CountShieldOnBoard(ctx, 0) + " " + DroneState("hero0", hero0));
    }

    // ------------------------------------------------------------------ POS：真有召唤己方 Drone → shield 只发给新召唤者、可重复
    static void SectionFriendlyDroneGetsShield(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47902, 40);
        var ps = ctx.Players[0]; var tau = Get(pool, "TAU42");
        bool paidE; int codeE;
        int slotE = FirstFreeSlot(ctx, 0);
        var early = PlayUnitFromHand(ctx, 0, Get(pool, DroneEarlyId), slotE, out paidE, out codeE);
        Ok(paidE && early != null && early.Card != null && early.Card.Id == DroneEarlyId && !early.HasShield && !early.Has("shield") && GenRows == 0 && SbExec == 0,
           "TAU42.earlierDrone.beforePlay.notShielded.noDispatch",
           "paid=" + paidE + " code=" + codeE + " " + DroneState("early", early) + " b478rows=" + GenRows + " w5sb=" + SbExec);

        CardInstance inst; int eb, ea;
        int tcode = PlayTau42(ctx, 0, tau, out inst, out eb, out ea);
        bool tac = tau != null && tcode == RuleCodes.OK && ea == eb - tau.Cost;
        var hero0 = ps.Warlord;
        Ok(tac && EnchCount(hero0, Tau42Token) == 1 && early != null && !early.HasShield && GenRows == 0,
           "TAU42.playedAfterEarlierDrone.earlierStillUnshielded.noDispatch",
           "code=" + tcode + " energy=" + eb + "->" + ea + " enc0=" + EnchCount(hero0, Tau42Token) + " " + DroneState("early", early) + " b478rows=" + GenRows);

        bool paidB; int codeB;
        int slotB = FirstFreeSlot(ctx, 0);
        var b = PlayUnitFromHand(ctx, 0, Get(pool, DroneBId), slotB, out paidB, out codeB);
        bool bShield = b != null && b.HasShield && b.Has("shield") && b.KwValue("shield") == 0;
        Ok(paidB && b != null && b.Card != null && b.Card.Id == DroneBId && bShield, "TAU42.friendlyDroneDeployed.receivesShield.existsValue0",
           "paid=" + paidB + " code=" + codeB + " slot=" + slotB + " " + DroneState("newB", b) + " b478rows=" + GenRows);
        Ok(bShield && early != null && !early.HasShield && !early.Has("shield") && hero0 != null && !hero0.Has("shield"), "TAU42.friendlyDroneDeployed.onlyNewSummonedTargeted",
           DroneState("newB", b) + " " + DroneState("early", early) + " " + DroneState("carrierHero", hero0));
        Ok(GenRows == 1 && SbExec == 1, "TAU42.oneDroneSummon.exactlyOneTemplateRow", "b478rows=" + GenRows + " w5sb=" + SbExec);

        bool paidC; int codeC;
        int slotC = FirstFreeSlot(ctx, 0);
        var c = PlayUnitFromHand(ctx, 0, Get(pool, DroneCId), slotC, out paidC, out codeC);
        bool cShield = c != null && c.HasShield && c.Has("shield") && c.KwValue("shield") == 0;
        Ok(paidC && c != null && c.Card != null && c.Card.Id == DroneCId && cShield && bShield && early != null && !early.HasShield && GenRows == 2,
           "TAU42.secondFriendlyDrone.receivesShield.repeatable",
           "paid=" + paidC + " code=" + codeC + " slot=" + slotC + " " + DroneState("newC", c) + " " + DroneState("newB", b) + " " + DroneState("early", early) + " b478rows=" + GenRows);
    }

    // ------------------------------------------------------------------ NEG：己方非 Drone（keywordFilter30 闸拒）
    static void SectionNonDroneNotShielded(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47903, 40);
        var ps = ctx.Players[0]; var tau = Get(pool, "TAU42");
        CardInstance inst; int eb, ea;
        int tcode = PlayTau42(ctx, 0, tau, out inst, out eb, out ea);
        bool tac = tau != null && tcode == RuleCodes.OK && ea == eb - tau.Cost;
        var hero0 = ps.Warlord;
        bool paidN; int codeN;
        int slotN = FirstFreeSlot(ctx, 0);
        var nd = PlayUnitFromHand(ctx, 0, Get(pool, NonDroneId), slotN, out paidN, out codeN);
        bool baseOk = tac && EnchCount(hero0, Tau42Token) == 1 && paidN && nd != null && nd.Card != null && nd.Card.Id == NonDroneId;
        Ok(baseOk && !nd.HasShield && !nd.Has("shield") && GenRows == 0 && hero0 != null && !hero0.Has("shield"),
           "TAU42.friendlyNonDrone.notShielded.gateKeywordFilter30",
           "tactic=" + tcode + " paid=" + paidN + " code=" + codeN + " " + DroneState("nonDrone", nd) + " b478rows=" + GenRows + " " + DroneState("hero0", hero0));

        bool paidD; int codeD;
        int slotD = FirstFreeSlot(ctx, 0);
        var d = PlayUnitFromHand(ctx, 0, Get(pool, DroneEarlyId), slotD, out paidD, out codeD);
        bool dShield = d != null && d.HasShield && d.KwValue("shield") == 0;
        Ok(paidD && d != null && dShield && nd != null && !nd.HasShield && GenRows == 1,
           "TAU42.afterNonDroneRejected.droneStillGetsShield",
           "paid=" + paidD + " code=" + codeD + " " + DroneState("droneAfter", d) + " " + DroneState("nonDrone", nd) + " b478rows=" + GenRows);
    }

    // ------------------------------------------------------------------ NEG：敌方 Drone（friendlyUnits 闸拒）
    static void SectionEnemyDroneNotShielded(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47904, 40);
        var ps = ctx.Players[0]; var tau = Get(pool, "TAU42");
        CardInstance inst; int eb, ea;
        int tcode = PlayTau42(ctx, 0, tau, out inst, out eb, out ea);
        bool tac = tau != null && tcode == RuleCodes.OK && ea == eb - tau.Cost;
        var hero0 = ps.Warlord; var hero1 = ctx.Players[1].Warlord;

        var enemyCard = Get(pool, DroneEarlyId);
        bool placedE = false; int slotE = -1;
        if (enemyCard != null) placedE = RuleCore.DeployFree(ctx, 1, ctx.NewInstance(enemyCard), out slotE);
        RuleCore.PumpActionQueues(ctx);
        var enemy = placedE && slotE >= 0 && slotE < ctx.Players[1].Board.Length ? ctx.Players[1].Board[slotE] : null;
        bool enemyOk = enemy != null && enemy.Card != null && enemy.Card.Id == DroneEarlyId && enemy.IsAlive;
        Ok(tac && placedE && enemyOk && !enemy.HasShield && !enemy.Has("shield") && GenRows == 0 && hero1 != null && !hero1.Has("shield"),
           "TAU42.enemyDroneDeployed.notShielded.gateFriendlyUnits",
           "tactic=" + tcode + " placed=" + placedE + " slot=" + slotE + " " + DroneState("enemyDrone", enemy) + " " + DroneState("enemyHero", hero1) + " b478rows=" + GenRows);

        bool paidB; int codeB;
        int slotB = FirstFreeSlot(ctx, 0);
        var ownB = PlayUnitFromHand(ctx, 0, Get(pool, DroneBId), slotB, out paidB, out codeB);
        bool ownShield = ownB != null && ownB.HasShield && ownB.KwValue("shield") == 0;
        Ok(paidB && ownB != null && ownShield && enemy != null && !enemy.HasShield && GenRows == 1,
           "TAU42.afterEnemyDroneRejected.ownDroneStillGetsShield",
           "paid=" + paidB + " code=" + codeB + " " + DroneState("ownDrone", ownB) + " " + DroneState("enemyDrone", enemy) + " b478rows=" + GenRows);
    }

    // ------------------------------------------------------------------ CONTROL：没打 TAU42 不给；先部署后打 TAU42 不追溯、只惠及之后的召唤
    static void SectionControlAndLateTactic(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 47905, 40);
        var ps = ctx.Players[0]; var tau = Get(pool, "TAU42");
        var hero0 = ps.Warlord;
        bool paidCtrl; int codeCtrl;
        int slotCtrl = FirstFreeSlot(ctx, 0);
        var ctrl = PlayUnitFromHand(ctx, 0, Get(pool, DroneEarlyId), slotCtrl, out paidCtrl, out codeCtrl);
        Ok(paidCtrl && ctrl != null && ctrl.Card != null && ctrl.Card.Id == DroneEarlyId && !ctrl.HasShield && !ctrl.Has("shield") && GenRows == 0 && SbExec == 0 && EnchCount(hero0, Tau42Token) == 0 && PersistentCount(ctx, 0, null) == 0,
           "TAU42.control.noTactic.friendlyDroneNotShielded.noDispatch",
           "paid=" + paidCtrl + " code=" + codeCtrl + " " + DroneState("drone", ctrl) + " b478rows=" + GenRows + " w5sb=" + SbExec + " enc0=" + EnchCount(hero0, Tau42Token) + " oldPersistent=" + PersistentCount(ctx, 0, null));

        CardInstance inst; int eb, ea;
        int tcode = PlayTau42(ctx, 0, tau, out inst, out eb, out ea);
        bool tac = tau != null && tcode == RuleCodes.OK && ea == eb - tau.Cost;
        Ok(tac && EnchCount(hero0, Tau42Token) == 1 && ctrl != null && !ctrl.HasShield && !ctrl.Has("shield") && GenRows == 0,
           "TAU42.playedAfterDrone.earlierDroneNotRetroactivelyShielded",
           "code=" + tcode + " energy=" + eb + "->" + ea + " enc0=" + EnchCount(hero0, Tau42Token) + " " + DroneState("earlier", ctrl) + " b478rows=" + GenRows);

        bool paidL; int codeL;
        int slotL = FirstFreeSlot(ctx, 0);
        var late = PlayUnitFromHand(ctx, 0, Get(pool, DroneBId), slotL, out paidL, out codeL);
        bool lateShield = late != null && late.HasShield && late.Has("shield") && late.KwValue("shield") == 0;
        Ok(paidL && late != null && late.Card != null && late.Card.Id == DroneBId && lateShield && ctrl != null && !ctrl.HasShield && GenRows == 1,
           "TAU42.playedAfterDrone.nextDroneShielded.previousStillNot",
           "paid=" + paidL + " code=" + codeL + " " + DroneState("lateDrone", late) + " " + DroneState("earlier", ctrl) + " b478rows=" + GenRows);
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
            Try(delegate { SectionPlayAttach(pool); }, "PLAY_ATTACH");
            Try(delegate { SectionFriendlyDroneGetsShield(pool); }, "FRIENDLY_DRONE");
            Try(delegate { SectionNonDroneNotShielded(pool); }, "NON_DRONE");
            Try(delegate { SectionEnemyDroneNotShielded(pool); }, "ENEMY_DRONE");
            Try(delegate { SectionControlAndLateTactic(pool); }, "CONTROL");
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
