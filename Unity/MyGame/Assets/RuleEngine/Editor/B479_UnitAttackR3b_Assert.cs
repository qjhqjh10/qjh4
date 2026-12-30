// B479_UnitAttackR3b_Assert.cs — 会话 479 · W8-R3b「trigger50 UnitAttack 带闸控场」Editor 断言（TAG [B479UAR3B]）
//
// 覆盖 Core/StructuredAbility_UnitAttackR3b.cs 自有白名单 4 行 / 4 卡：
//   · GOF65 Stikkbomb Boy  trigger50 abilityContext40 ca130 stun：真 RuleCore.DeclareAttack → 攻击协程 → ResolveUnitAttacked 族块(RuleCore.cs trigger50) →
//       TruthAbilityGate(acting ta20 self 候选=攻击者载体；无 AB target 闸) → R3b 队列体 → W6 RunCtlStun/CtlStunOne ⇒ 被攻击者(随从或督军)眩晕。
//       边界：unstunnable 目标不施加(Applied0)；哨戒(Sentry 5)反杀攻击者后攻击者待死/被移除，R3b 仍按原版 BroadcastUnitAttacked :29 照常眩晕目标。
//   · GOF78 Snakebite Grot   trigger50 abilityContext40 ca130 stun：真 DeclareAttack；AB target ta10 enemyUnits1 includeMinions1 候选=被攻击者 ⇒
//       仅敌方非残骸随从被晕；敌方督军(hero)/敌方残骸/己方单位均被目标闸拒(Reject 认领：0 效果、旧 ops 不跑)。
//   · TL11 Venomthrope       trigger50 abilityContext40 ca110 destroy：真 DeclareAttack；AB target ta10 enemyUnits1 includeMinions1 includeRemnants1
//       traitsFilter310 excludeTrait1 ⇒ 被攻击者=敌方非无敌随从(或残骸)才过闸；chosen=被攻击者；死因按原版战斗支 CombatDefender(15)(攻击者在当前回合方)。
//       边界：残骸允许(includeRemnants1)；带 invulnerable(310) 的敌方随从被 gate Reject(excludeTrait1=排除带该 trait 者)，旧 ops 不跑；督军/己方同拒。
//   · EC2 Blastmaster Noise Marine trigger50 abilityContext40 ca110 destroy（🆕 会话479 T8 补入）：真 DeclareAttack；AB 无 targetCriteria ⇒ 闸只看 acting ta20 self；
//       logic ta90 targetIfMeetsCriteria 单例池（R3b 内 helper Gur3bResolveTa90SingletonPool）：targetCard（被攻击者）先入池 → 共享 TargetCriteriaEval.Matches 常规格
//       （enemyUnits=1 + includeMinions=1 + includeHero=0 + includeRemnants=0 + conditionsFilter=244 hasArmour `UnitState.Armor>0`）。
//       正例：被攻击者=敌方非残骸随从且 Armor>0 ⇒ 池=[被攻击者] ⇒ W6 CtlDestroyDeathType + CtlDestroyOne 摧毁它（死因战斗支 15；攻击者非当前回合方支 10），
//       只毁被攻击者、不波及场上其它带甲敌方/己方单位；主攻击照常（攻方配额/Exhausted/LastAttackType/AttacksDeclared + attacked 事件）。
//       反例：Armor=0 / 残骸 / 督军(hero) / 非随从 / 己方 ⇒ 池空 ⇒ 不毁，仍落正常主攻击伤害；闸仍 Pass、属 **Pass-empty**（Executions=1、Rejected=0、Applied=0、LastDeath=-1）。
//       非攻击者接收：普通卡接收 not owned；另一张真 EC2 副本当接收者被 acting ta20 self 拒 ⇒ Reject 认领（Executions=1、Rejected=1、Applied=0）。
//   NEG 非攻击者接收(被打者/己方队友当接收者)被 acting ta20 self 拒；手牌同名卡经真实攻击的 BroadcastUnitAttackedHandHops 路径被 Hand(10) 区域闸拒；
//       孤儿载体(不在场且无 OwnerSeat) ⇒ Unsupported 不认领；缺 ActingCard/TargetCard ⇒ Unsupported 不认领；不在白名单的既有 owner 卡仍不被认领。
//   DRIFT 内存改 live truth DTO（finally InstallFromJson 还原）：任一行闸/载荷/头字段漂移 ⇒ 本 owner 不再认领；还原后四行重新 owned，TL11/EC2 真攻击再通。
// 口径：本代理只做 Roslyn 类型检查；**未运行 Unity / Editor / Player / 原版**。是否通过以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B479_UnitAttackR3b_Assert.Run -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_UnitAttackR3b_Assert
{
    const string Tag = "[B479UAR3B]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);
    static readonly string[] R3bIds = { "GOF65", "GOF78", "TL11", "EC2" };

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

    // ==================================================================
    //  夹具（照 B477_GatedTrait / B477_Control / B479_GatedControlR3 已实跑的同一套）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Body(string id, int atk, int rng, int hp, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng, armour: armour);
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B479UAR3B_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B479UAR3B_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++)
                ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B479UAR3B_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
        }
        ctx.Active = 0;
        return ctx;
    }
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static bool BoardHas(BattleContext ctx, int p, UnitState u)
    {
        if (ctx == null || u == null) return false;
        for (int s = 0; s < ctx.Players[p].Board.Length; s++) if (ReferenceEquals(ctx.Players[p].Board[s], u)) return true;
        return false;
    }
    static bool HasInst(List<CardInstance> list, CardInstance inst)
    {
        if (list == null || inst == null) return false;
        for (int i = 0; i < list.Count; i++) if (ReferenceEquals(list[i], inst)) return true;
        return false;
    }
    static int KwRaw(UnitState u, string kw)
    {
        if (u == null) return -1; int v;
        return u.Keywords.TryGetValue(kw, out v) ? v : 0;
    }
    static string Stats(UnitState u)
    {
        return u == null ? "null" : (u.Attack + "/" + u.RangedAttack + "/" + u.Armor + "/" + u.Health + "/" + u.MaxHealth + " alive=" + u.IsAlive
            + " stun=" + u.IsStunned + " rawStun=" + KwRaw(u, "stun") + " flag=" + u.StunnedAtStartOfTurn + " invuln=" + KwRaw(u, "invulnerable"));
    }
    static int CountAttackedTriggers(BattleContext ctx, UnitState attacker)
    {
        if (ctx == null || attacker == null || ctx.Signals == null) return 0;
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.Trigger && string.Equals(e.Keyword, "attacked", StringComparison.Ordinal) && e.InstanceId == attacker.InstanceId) n++;
        }
        return n;
    }
    static bool LogsContain(BattleContext ctx, string part)
    {
        if (ctx == null || ctx.Events == null) return false;
        for (int i = 0; i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(part, StringComparison.Ordinal) >= 0) return true;
        return false;
    }

    // ---- 计数器 ----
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
        RuleCore.ResetStructuredDoOnlyVfxForTest();
        RuleCore.ResetStructuredActiveDamageForTest();
        RuleCore.ResetStructuredManaHandBuffForTest();
        RuleCore.ResetStructuredControlForTest();
        RuleCore.ResetStructuredGatedTraitForTest();
        RuleCore.ResetStructuredGatedTraitR2ForTest();
        RuleCore.ResetStructuredGatedControlR3ForTest();
        RuleCore.ResetStructuredUnitAttackR3bForTest();
        RuleCore.ResetHandAbilityCountersForTest();
    }
    static int UExec { get { return RuleCore.StructuredUnitAttackR3bExecutionsForTest; } }
    static int URej { get { return RuleCore.StructuredUnitAttackR3bRejectedForTest; } }
    static int UUnsup { get { return RuleCore.StructuredUnitAttackR3bUnsupportedForTest; } }
    static int UApplied { get { return RuleCore.StructuredUnitAttackR3bAppliedTargetsForTest; } }
    static int ULastDeath { get { return RuleCore.StructuredUnitAttackR3bLastDestroyDeathTypeForTest; } }
    static int CtrlExec { get { return RuleCore.StructuredControlExecutionsForTest; } }
    static int GtExec { get { return RuleCore.StructuredGatedTraitExecutionsForTest; } }
    static int R2Exec { get { return RuleCore.StructuredGatedTraitR2ExecutionsForTest; } }
    static int Gcr3Exec { get { return RuleCore.StructuredGatedControlR3ExecutionsForTest; } }
    static int Gcr3Rej { get { return RuleCore.StructuredGatedControlR3RejectedForTest; } }
    static int Gcr3Applied { get { return RuleCore.StructuredGatedControlR3AppliedTargetsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int VfxExec { get { return RuleCore.StructuredDoOnlyVfxExecutionsForTest; } }
    static int ActiveExec { get { return RuleCore.StructuredActiveDamageExecutionsForTest; } }
    static int MhbExec { get { return RuleCore.StructuredManaHandBuffExecutionsForTest; } }
    static bool OthersZero()
    {
        return CtrlExec == 0 && GtExec == 0 && R2Exec == 0 && PilotExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && DrawExec == 0
            && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && TgExec == 0 && TraitExec == 0 && VfxExec == 0 && ActiveExec == 0 && MhbExec == 0
            && Gcr3Exec == 0 && Gcr3Rej == 0 && Gcr3Applied == 0;
    }
    static bool CountersExact(int exec, int rej, int unsup, int applied, int lastDeath)
    {
        return UExec == exec && URej == rej && UUnsup == unsup && UApplied == applied && ULastDeath == lastDeath && OthersZero();
    }
    static string Counters()
    {
        return "r3b=" + UExec + "/rej" + URej + "/unsup" + UUnsup + "/applied" + UApplied + "/lastDT" + ULastDeath
            + " | ctl=" + CtrlExec + " gtR1=" + GtExec + " gtR2=" + R2Exec + " gcr3=" + Gcr3Exec + "/" + Gcr3Rej + "/" + Gcr3Applied
            + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec + " draw=" + DrawExec + " scb=" + ScbExec + " timed=" + TimedExec
            + " cost=" + CostExec + " tg=" + TgExec + " trait=" + TraitExec + " vfx=" + VfxExec + " active=" + ActiveExec + " mhb=" + MhbExec
            + " handAttempts=" + RuleCore.HandAbilityTriggerAttemptsForTest + " handQueued=" + RuleCore.HandAbilityTriggerQueuedForTest;
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear();
        string originalTruth = null;
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            Ok(!string.IsNullOrEmpty(originalTruth), "data.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth)) return;
            ResetCounters();

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { PosGof65RealAttackStunsEnemyMinion(pool); }, "POS_GOF65_MINION");
            Try(delegate { PosGof65RealAttackStunsEnemyWarlord(pool); }, "POS_GOF65_WARLORD");
            Try(delegate { EdgeGof65UnstunnableTarget(pool); }, "EDGE_GOF65_UNSTUNNABLE");
            Try(delegate { EdgeGof65SentryKillsAttackerStillStuns(pool); }, "EDGE_GOF65_SENTRY_PENDING_DEATH");
            Try(delegate { NegGof65NonAttackerReceivers(pool); }, "NEG_GOF65_RECEIVER_NOT_OWNED");
            Try(delegate { NegGof65Ta20SelfRejectForOtherCarrier(pool); }, "NEG_GOF65_RECEIVER_TA20_REJECT");
            Try(delegate { NegGof65HandCopyNotTriggered(pool); }, "NEG_GOF65_HAND_COPY");
            Try(delegate { PosGof78RealAttackStunsEnemyMinion(pool); }, "POS_GOF78_MINION");
            Try(delegate { NegGof78WarlordRejected(pool); }, "NEG_GOF78_WARLORD");
            Try(delegate { NegGof78RemnantRejected(pool); }, "NEG_GOF78_REMNANT");
            Try(delegate { NegGof78FriendlyRejected(pool); }, "NEG_GOF78_FRIENDLY");
            Try(delegate { PosTl11RealAttackDestroysEnemyMinion(pool); }, "POS_TL11_MINION");
            Try(delegate { PosTl11RemnantAllowedProbe(pool); }, "POS_TL11_REMNANT");
            Try(delegate { NegTl11InvulnerableTargetRejected(pool); }, "NEG_TL11_INVULNERABLE");
            Try(delegate { NegTl11WarlordRejected(pool); }, "NEG_TL11_WARLORD");
            Try(delegate { NegTl11FriendlyRejected(pool); }, "NEG_TL11_FRIENDLY");
            // 🆕 T8 · EC2 Blastmaster Noise Marine（logic ta90 targetIfMeetsCriteria 单例池）
            Try(delegate { PosEc2RealAttackDestroysArmouredEnemyMinion(pool); }, "POS_EC2_ARMOURED_MINION");
            Try(delegate { EdgeEc2InvulnerableArmouredTargetSurvivesPayload(pool); }, "EDGE_EC2_INVULNERABLE_PAYLOAD");
            Try(delegate { PosEc2DeathTypeCombatAttackerWhenAttackerNotActive(pool); }, "POS_EC2_DEATH_TYPE_10");
            Try(delegate { NegEc2ArmourZeroTargetPoolEmpty(pool); }, "NEG_EC2_ARMOUR_ZERO");
            Try(delegate { NegEc2RemnantArmouredNotDestroyed(pool); }, "NEG_EC2_REMNANT");
            Try(delegate { NegEc2WarlordHeroNotDestroyed(pool); }, "NEG_EC2_WARLORD");
            Try(delegate { NegEc2FriendlyArmouredNotDestroyed(pool); }, "NEG_EC2_FRIENDLY");
            Try(delegate { NegEc2NonMinionNotDestroyed(pool); }, "NEG_EC2_NON_MINION");
            Try(delegate { NegEc2NonAttackerReceiverNotOwnedOrTa20Reject(pool); }, "NEG_EC2_RECEIVER_NOT_OWNED_TA20");
            Try(delegate { NegOrphanUnsupported(pool); }, "NEG_ORPHAN_UNSUPPORTED");
            Try(delegate { NegMissingInputsUnsupported(pool); }, "NEG_MISSING_INPUTS");
            Try(delegate { NegNonOwnedOldPath(pool); }, "NEG_NON_OWNED");

            // 漂移：逐条改内存 DTO，finally 还原
            Try(delegate
            {
                DriftAttack(pool, originalTruth, "GOF65", "ability.trigger 50->60", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.trigger = 60; }, 4960);
                DriftAttack(pool, originalTruth, "GOF65", "ability.abilityContext 40->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.abilityContext = 0; }, 4961);
                DriftAttack(pool, originalTruth, "GOF65", "ability.actingCardCriteria.targetsAffected 20->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.actingCardCriteria.targetsAffected = 0; }, 4962);
                DriftAttack(pool, originalTruth, "GOF65", "logic.chosenAbility 130->110", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 110; }, 4963);
                DriftAttack(pool, originalTruth, "GOF65", "logic.targetCriteria.targetsAffected 30->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.targetsAffected = 10; }, 4964);
                DriftAttack(pool, originalTruth, "GOF65", "logic.playersAffected 0->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.playersAffected = 10; }, 4965);
            }, "DRIFT_GOF65");
            Try(delegate
            {
                DriftAttack(pool, originalTruth, "GOF78", "ability.targetCriteria.enemyUnits 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.enemyUnits = 0; }, 4970);
                DriftAttack(pool, originalTruth, "GOF78", "ability.targetCriteria.includeMinions 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.includeMinions = 0; }, 4971);
                DriftAttack(pool, originalTruth, "GOF78", "ability.targetCriteria.includeHero 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.includeHero = 1; }, 4972);
                DriftAttack(pool, originalTruth, "GOF78", "logic.chosenAbility 130->110", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 110; }, 4973);
                DriftAttack(pool, originalTruth, "GOF78", "ability.triggerValue 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.triggerValue = 1; }, 4974);
            }, "DRIFT_GOF78");
            Try(delegate
            {
                DriftAttack(pool, originalTruth, "TL11", "ability.targetCriteria.traitsFilter 310->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.traitsFilter = 0; }, 4980);
                DriftAttack(pool, originalTruth, "TL11", "ability.targetCriteria.excludeTrait 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.excludeTrait = 0; }, 4981);
                DriftAttack(pool, originalTruth, "TL11", "ability.targetCriteria.includeRemnants 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.includeRemnants = 0; }, 4982);
                DriftAttack(pool, originalTruth, "TL11", "ability.targetCriteria.enemyUnits 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.enemyUnits = 0; }, 4983);
                DriftAttack(pool, originalTruth, "TL11", "logic.chosenAbility 110->130", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 130; }, 4984);
                DriftAttack(pool, originalTruth, "TL11", "ability.abilityContext 40->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.abilityContext = 0; }, 4985);
            }, "DRIFT_TL11");
            Try(delegate
            {
                DriftAttack(pool, originalTruth, "EC2", "ability.trigger 50->60", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.trigger = 60; }, 5000);
                DriftAttack(pool, originalTruth, "EC2", "ability.abilityContext 40->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.abilityContext = 0; }, 5001);
                DriftAttack(pool, originalTruth, "EC2", "ability.actingCardCriteria.targetsAffected 20->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.actingCardCriteria.targetsAffected = 0; }, 5002);
                DriftAttack(pool, originalTruth, "EC2", "logic.chosenAbility 110->130", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 130; }, 5003);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.targetsAffected 90->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.targetsAffected = 10; }, 5004);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.conditionsFilter 244->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.conditionsFilter = 0; }, 5005);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.conditionsFilter 244->40", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.conditionsFilter = 40; }, 5006);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.enemyUnits 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.enemyUnits = 0; }, 5007);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.includeMinions 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.includeMinions = 0; }, 5008);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.includeHero 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.includeHero = 1; }, 5009);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.includeRemnants 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.includeRemnants = 1; }, 5010);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.maxTargets 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.maxTargets = 1; }, 5011);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.excludeCondition 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.excludeCondition = 1; }, 5012);
                DriftAttack(pool, originalTruth, "EC2", "logic.targetCriteria.friendlyUnits 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.friendlyUnits = 1; }, 5013);
            }, "DRIFT_EC2");
            Try(delegate { DriftRestored(pool, originalTruth); }, "DRIFT_RESTORED");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            for (int i = 0; i < R3bIds.Length; i++) if (!Covered.Contains(R3bIds[i])) { missing++; Debug.LogError(Tag + " GAP " + R3bIds[i] + " | 真实攻击正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        ResetCounters();
        var snaps = RuleCore.StructuredUnitAttackR3bSnapshotsForTest();
        var ids = RuleCore.StructuredUnitAttackR3bIdsForTest();
        bool idsOk = RuleCore.StructuredUnitAttackR3bCountForTest == 4 && ids.Length == 4 && snaps.Length == 4;
        for (int i = 0; i < R3bIds.Length && i < ids.Length; i++) idsOk &= ids[i] == R3bIds[i];
        Ok(idsOk, "DATA.whitelist.count4.ids.GOF65_GOF78_TL11_EC2", "count=" + RuleCore.StructuredUnitAttackR3bCountForTest + " ids=" + string.Join(",", ids));

        // 旧表长度不变（不把 R3b 塞进 W6 / R1 / R2 / R3a）
        Ok(RuleCore.StructuredControlWhitelistCountForTest == 7 && RuleCore.StructuredGatedTraitCountForTest == 10
            && RuleCore.StructuredGatedTraitR2CountForTest == 15 && RuleCore.StructuredGatedControlR3CountForTest == 3,
           "DATA.earlierOwnerTables.sizes.unchanged.7_10_15_3",
           "W6=" + RuleCore.StructuredControlWhitelistCountForTest + " R1=" + RuleCore.StructuredGatedTraitCountForTest + " R2=" + RuleCore.StructuredGatedTraitR2CountForTest + " R3a=" + RuleCore.StructuredGatedControlR3CountForTest);

        for (int i = 0; i < snaps.Length; i++)
        {
            var s = snaps[i];
            bool fieldsOk = false;
            switch (s.CardId)
            {
                case "GOF65":
                    fieldsOk = s.Name == "Stikkbomb Boy" && s.CardType == 0 && s.TriggerNumber == 50 && s.AbilityContext == 40 && s.Ca == 130 && s.Pa == 0
                        && s.LogicTa == 30 && s.ActingTa == 20 && s.GateTargetTa == 0 && s.GateEnemyUnits == 0 && s.GateIncludeMinions == 0
                        && s.GateIncludeRemnants == 0 && s.GateTraitsFilter == 0 && s.GateExcludeTrait == 0
                        && s.LogicEnemyUnits == 0 && s.LogicIncludeMinions == 0 && s.LogicConditionsFilter == 0
                        && s.GateCanon == "abilityContext=40;actingCardCriteria=targetsAffected=20;trigger=50"
                        && s.LogicCanon == "chosenAbility=130;targetCriteria=targetsAffected=30";
                    break;
                case "GOF78":
                    fieldsOk = s.Name == "Snakebite Grot" && s.CardType == 0 && s.TriggerNumber == 50 && s.AbilityContext == 40 && s.Ca == 130 && s.Pa == 0
                        && s.LogicTa == 30 && s.ActingTa == 20 && s.GateTargetTa == 10 && s.GateEnemyUnits == 1 && s.GateIncludeMinions == 1
                        && s.GateIncludeRemnants == 0 && s.GateTraitsFilter == 0 && s.GateExcludeTrait == 0
                        && s.LogicEnemyUnits == 0 && s.LogicIncludeMinions == 0 && s.LogicConditionsFilter == 0
                        && s.GateCanon == "abilityContext=40;actingCardCriteria=targetsAffected=20;targetCriteria=enemyUnits=1;includeMinions=1;targetsAffected=10;trigger=50"
                        && s.LogicCanon == "chosenAbility=130;targetCriteria=targetsAffected=30";
                    break;
                case "TL11":
                    fieldsOk = s.Name == "Venomthrope" && s.CardType == 0 && s.TriggerNumber == 50 && s.AbilityContext == 40 && s.Ca == 110 && s.Pa == 0
                        && s.LogicTa == 30 && s.ActingTa == 20 && s.GateTargetTa == 10 && s.GateEnemyUnits == 1 && s.GateIncludeMinions == 1
                        && s.GateIncludeRemnants == 1 && s.GateTraitsFilter == 310 && s.GateExcludeTrait == 1
                        && s.LogicEnemyUnits == 0 && s.LogicIncludeMinions == 0 && s.LogicConditionsFilter == 0
                        && s.GateCanon == "abilityContext=40;actingCardCriteria=targetsAffected=20;targetCriteria=enemyUnits=1;excludeTrait=1;includeMinions=1;includeRemnants=1;targetsAffected=10;traitsFilter=310;trigger=50"
                        && s.LogicCanon == "chosenAbility=110;targetCriteria=targetsAffected=30";
                    break;
                case "EC2":
                    // truth: logic ta90 targetIfMeetsCriteria + enemyUnits1 + includeMinions1 + conditionsFilter244(hasArmour)；无 AB targetCriteria / maxTargets / chosen。
                    fieldsOk = s.Name == "Blastmaster Noise Marine" && s.CardType == 0 && s.TriggerNumber == 50 && s.AbilityContext == 40 && s.Ca == 110 && s.Pa == 0
                        && s.LogicTa == 90 && s.ActingTa == 20 && s.GateTargetTa == 0 && s.GateEnemyUnits == 0 && s.GateIncludeMinions == 0
                        && s.GateIncludeRemnants == 0 && s.GateTraitsFilter == 0 && s.GateExcludeTrait == 0
                        && s.LogicEnemyUnits == 1 && s.LogicIncludeMinions == 1 && s.LogicConditionsFilter == 244
                        && s.GateCanon == "abilityContext=40;actingCardCriteria=targetsAffected=20;trigger=50"
                        && s.LogicCanon == "chosenAbility=110;targetCriteria=conditionsFilter=244;enemyUnits=1;includeMinions=1;targetsAffected=90";
                    break;
            }
            var tc = CardAbilitiesTruth.Find(s.CardId);
            string gateLive = null, logicLive = null;
            if (tc != null && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0] != null)
            {
                gateLive = RuleCore.StructuredGatedTraitGateCanonForTest(tc.abilities[0]);
                logicLive = tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 1 ? RuleCore.StructuredGatedTraitLogicCanonForTest(tc.abilities[0].logic[0]) : null;
            }
            Ok(fieldsOk && gateLive == s.GateCanon && logicLive == s.LogicCanon, "DATA." + s.CardId + ".snapshot.equalsLiveTruthCanon",
               "fields=" + fieldsOk + " gate=" + gateLive + " logic=" + logicLive);
        }

        var g65 = Get(pool, "GOF65"); var g78 = Get(pool, "GOF78"); var tl11 = Get(pool, "TL11"); var ec2 = Get(pool, "EC2");
        Ok(g65 != null && g78 != null && tl11 != null && ec2 != null, "DATA.pool.realCards.found", "GOF65=" + (g65 != null) + " GOF78=" + (g78 != null) + " TL11=" + (tl11 != null) + " EC2=" + (ec2 != null));
        if (g65 == null || g78 == null || tl11 == null || ec2 == null) return;
        Ok(RuleCore.StructuredUnitAttackR3bOwnsCardForTest(g65) && RuleCore.StructuredUnitAttackR3bOwnsCardForTest(g78) && RuleCore.StructuredUnitAttackR3bOwnsCardForTest(tl11)
            && RuleCore.StructuredUnitAttackR3bOwnsCardForTest(ec2),
           "DATA.realPoolCards.ownedByR3b.GOF65_GOF78_TL11_EC2", "");
        Ok(!RuleCore.StructuredControlOwnsCardForTest(g65) && !RuleCore.StructuredControlOwnsCardForTest(g78) && !RuleCore.StructuredControlOwnsCardForTest(tl11)
            && !RuleCore.StructuredControlOwnsCardForTest(ec2)
            && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(g65, "attacked") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(g78, "attacked")
            && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(tl11, "attacked") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(ec2, "attacked")
            && !RuleCore.StructuredGatedTraitOwnsChannelForTest(g65, "attacked"),
           "DATA.disjointEarlierOwners.notOwnedByW6_R3a_R1", "");
        Ok(CountersExact(0, 0, 0, 0, -1), "DATA.pureQueries.zeroCounters", Counters());
    }

    // ==================================================================
    //  GOF65 Stikkbomb Boy（trigger50 ca130 stun；acting ta20 self；无 AB target 闸）
    // ==================================================================
    static void PosGof65RealAttackStunsEnemyMinion(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF65");
        var ctx = Ctx(pool, 4910); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF65_ENEMY_MINION", 0, 0, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("T2_R3B_GOF65_ALLY", 0, 0, 20));
        if (card == null || attacker == null || target == null || ally == null) { Ok(false, "POS.GOF65.minion.fixture", "null card/unit"); return; }
        int hp0 = target.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool stunned = target.IsStunned && KwRaw(target, "stun") == 1 && target.StunnedAtStartOfTurn == false;
        bool mainDamage = target.IsAlive && target.Health == hp0 - 2 && BoardHas(ctx, 1, target);
        bool attackerSafe = BoardHas(ctx, 0, attacker) && attacker.IsAlive && attacker.Health == 4;
        bool allySafe = BoardHas(ctx, 0, ally) && ally.IsAlive && ally.Health == 20 && !ally.IsStunned && KwRaw(ally, "stun") == 0
            && BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && !os.Warlord.IsStunned && BoardHas(ctx, 0, ps.Warlord) && ps.Warlord.IsAlive;
        bool trig = CountAttackedTriggers(ctx, attacker) == 1;
        bool ok = rc == RuleCodes.OK && stunned && mainDamage && attackerSafe && allySafe && trig && CountersExact(1, 0, 0, 1, -1);
        if (ok) Covered.Add("GOF65");
        Ok(ok, "POS.GOF65.StikkbombBoy.realDeclareAttack.trigger50.attackerReceiverPasses.ta20self.enemyMinionStunned.mainAttackContinues.triggerEventOnce",
           "rc=" + rc + " target{" + Stats(target) + "} attacker{" + Stats(attacker) + "} ally{" + Stats(ally) + "} trigEvents=" + CountAttackedTriggers(ctx, attacker) + " | " + Counters());
    }

    static void PosGof65RealAttackStunsEnemyWarlord(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF65");
        var ctx = Ctx(pool, 4911); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        if (card == null || attacker == null) { Ok(false, "POS.GOF65.warlord.fixture", "null"); return; }
        int heroHp0 = os.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, BoardSpec.WarlordSlot, false); RuleCore.PumpActionQueues(ctx);
        bool heroStunned = os.Warlord.IsStunned && KwRaw(os.Warlord, "stun") == 1 && os.Warlord.StunnedAtStartOfTurn == false;
        bool heroAliveDamaged = BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && os.Warlord.Health < heroHp0;
        bool trig = CountAttackedTriggers(ctx, attacker) == 1;
        bool ok = rc == RuleCodes.OK && heroStunned && heroAliveDamaged && trig && CountersExact(1, 0, 0, 1, -1);
        Ok(ok, "EDGE.GOF65.noAbilityTargetGate.warlordHeroAttackedAlsoStunned.ca130AcceptsHero",
           "rc=" + rc + " heroHp=" + heroHp0 + "->" + os.Warlord.Health + " hero{" + Stats(os.Warlord) + "} attacker{" + Stats(attacker) + "} | " + Counters());
    }

    static void EdgeGof65UnstunnableTarget(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF65");
        var ctx = Ctx(pool, 4912);
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF65_UNSTUNNABLE_ENEMY", 0, 0, 20));
        if (card == null || attacker == null || target == null) { Ok(false, "EDGE.GOF65.unstunnable.fixture", "null"); return; }
        target.AddKeyword(RuleCore.Unstunnable, 1);
        int hp0 = target.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        // 闸通过(Exec1/Applied0)：原版 ca130 CardScript.Stun 的 unstunnable(250) 免疫 —— 不加 trait、不广播、返回 false；主攻击照常落血。
        bool ok = rc == RuleCodes.OK && KwRaw(target, "stun") == 0 && !target.IsStunned && target.Health == hp0 - 2
            && attacker.IsAlive && CountersExact(1, 0, 0, 0, -1);
        Ok(ok, "EDGE.GOF65.unstunnableTarget.gatePasses.payloadCtlStunOneImmunity.applied0.mainDamageStillLands",
           "rc=" + rc + " target{" + Stats(target) + "} attacker{" + Stats(attacker) + "} | " + Counters());
    }

    static void EdgeGof65SentryKillsAttackerStillStuns(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF65");
        var ctx = Ctx(pool, 4913);
        var attacker = PlaceReady(ctx, 0, 2, card);
        var sentry = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF65_SENTRY_ENEMY", 0, 0, 20));
        if (card == null || attacker == null || sentry == null) { Ok(false, "EDGE.GOF65.sentry.fixture", "null"); return; }
        sentry.AddKeyword("sentry", 5);                               // 哨戒 5 > Stikkbomb Boy 4 血 ⇒ 反杀攻击者
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool attackerDead = !BoardHas(ctx, 0, attacker) && !attacker.IsAlive;
        bool noMainDamage = BoardHas(ctx, 1, sentry) && sentry.IsAlive && sentry.Health == 20;      // +0x13a ⇒ 主伤害/反击/相邻传播全跳过
        bool stillStunned = sentry.IsStunned && KwRaw(sentry, "stun") == 1 && sentry.StunnedAtStartOfTurn == false;
        // 原版 BroadcastUnitAttacked :29 无条件预调攻击者 → ResolveUnitAttacked.c:27-30 OnTrigger(UnitAttack) 在查待死之前；abilityContext40 含 dying。
        // 旧 AttackedOps 路径同样在泵点照跑；R3b 保持：入队闸放行(攻击者待死仍在棋盘)，出队体不被取消(非变残骸)。
        bool ok = rc == RuleCodes.OK && attackerDead && noMainDamage && stillStunned && CountersExact(1, 0, 0, 1, -1);
        Ok(ok, "EDGE.GOF65.sentryKillsAttacker(+0x13a).noMainDamage.attackerDyingStillFiresUnitAttack.stunAppliedAtPump",
           "rc=" + rc + " attacker{" + Stats(attacker) + "} onBoard=" + BoardHas(ctx, 0, attacker) + " sentry{" + Stats(sentry) + "} | " + Counters());
    }

    static void NegGof65NonAttackerReceivers(List<CardDef> pool)
    {
        // 原版 BroadcastUnitAttacked 先把被打者、其余在场者当接收者调用 ResolveUnitAttacked(thisCard=接收者, actingCard=攻击者, targetCard=被攻击者)。
        // 本 owner 白名单/形状按 receiver.Card（thisCard 的卡）判：普通 Body 接收者本来就不是 GOF65 载体 ⇒ not owned（Evaluate null、不认领、零计数）。
        // 「形状成立但 ta20 self 不过」的真 Reject 证据另见 NegGof65Ta20SelfRejectForOtherCarrier（真 GOF65 接收者 + 另一名 GOF65 攻击者）。
        ResetCounters();
        var card = Get(pool, "GOF65");
        var ctx = Ctx(pool, 4914);
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF65_TARGET_FOR_RECEIVER_PROBE", 0, 0, 20));
        var mate = PlaceReady(ctx, 0, 3, Body("T2_R3B_GOF65_FRIENDLY_MATE_RECEIVER", 0, 0, 20));
        if (card == null || attacker == null || target == null || mate == null) { Ok(false, "NEG.GOF65.receiver.fixture", "null"); return; }
        var gDef = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, target, attacker, target);       // 被打者（普通 Body，非 GOF65 载体）当接收者 ⇒ not owned
        int fired = -1;
        bool claimedDef = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, target, attacker, target, out fired);
        bool okDef = gDef == null && !claimedDef && fired == 0 && !target.IsStunned && KwRaw(target, "stun") == 0
            && target.IsAlive && target.Health == 20 && CountersExact(0, 0, 0, 0, -1);
        Ok(okDef, "NEG.GOF65.nonCarrierReceiver.defenderBodyAsReceiver.notOwned.notClaimed.zeroEffect.zeroCounters",
           "verdict=" + (gDef != null ? gDef.Verdict.ToString() : "null") + " claimed=" + claimedDef + " fired=" + fired + " target{" + Stats(target) + "} | " + Counters());

        ResetCounters();
        var gMate = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, mate, attacker, target);         // 己方队友（普通 Body，非 GOF65 载体）当接收者 ⇒ not owned
        fired = -1;
        bool claimedMate = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, mate, attacker, target, out fired);
        bool okMate = gMate == null && !claimedMate && fired == 0 && !mate.IsStunned && KwRaw(mate, "stun") == 0
            && !target.IsStunned && KwRaw(target, "stun") == 0 && target.Health == 20 && mate.Health == 20 && CountersExact(0, 0, 0, 0, -1);
        Ok(okMate, "NEG.GOF65.nonCarrierReceiver.friendlyMateBodyAsReceiver.notOwned.notClaimed.zeroEffect.zeroCounters",
           "verdict=" + (gMate != null ? gMate.Verdict.ToString() : "null") + " claimed=" + claimedMate + " fired=" + fired + " mate{" + Stats(mate) + "} target{" + Stats(target) + "} | " + Counters());
    }

    static void NegGof65Ta20SelfRejectForOtherCarrier(List<CardDef> pool)
    {
        // 真正可判定（形状成立、闸拿到完整入参）的 ta20 self 负例，对应原版 BroadcastUnitAttacked 的「其余棋盘接收者」那一跳：
        //   receiver(thisCard) = 另一张真 GOF65 单位（与攻击者同卡不同 UnitState 引用）；actingCard = 本次真 GOF65 攻击者（非该接收者）；targetCard = 攻击者的合法被攻击者（敌方随从）。
        //   owner/slot = 接收者所在格；abilityContext40 InPlayOrDying 过；actingCardCriteria ta20 self 比 ReferenceEquals(candidate=actingCard, thisCard=receiver)：
        //   同一卡 id 的另一份 UnitState 引用不同 ⇒ 不过闸 ⇒ Verdict=Reject；Reject 亦认领：旧 AttackedOps 不跑、0 效果、计数 Exec1/Rej1/Applied0。
        ResetCounters();
        var card = Get(pool, "GOF65");
        var ctx = Ctx(pool, 4916);
        var actingAttacker = PlaceReady(ctx, 0, 2, card);
        var receiverCopy = PlaceReady(ctx, 0, 3, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF65_TRUE_REJECT_TA20_TARGET", 0, 0, 20));
        if (card == null || actingAttacker == null || receiverCopy == null || target == null) { Ok(false, "NEG.GOF65.trueTa20Reject.fixture", "null"); return; }
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, receiverCopy, actingAttacker, target);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, receiverCopy, actingAttacker, target, out fired);
        bool ta20 = g != null && g.Verdict == GateVerdict.Reject && g.Reason != null && g.Reason.IndexOf("actingCardCriteria", StringComparison.Ordinal) >= 0;
        bool noEffect = target.IsAlive && target.Health == 20 && !target.IsStunned && KwRaw(target, "stun") == 0
            && receiverCopy.IsAlive && receiverCopy.Health == 4 && !receiverCopy.IsStunned && KwRaw(receiverCopy, "stun") == 0
            && actingAttacker.IsAlive && actingAttacker.Health == 4 && !actingAttacker.IsStunned && KwRaw(actingAttacker, "stun") == 0;
        bool rejectLogged = LogsContain(ctx, "结构化W8R3b·GOF65·attacked") && LogsContain(ctx, "闸拒绝");
        bool oldNotRun = !LogsContain(ctx, "被这套打过的单位");
        bool ok = ta20 && claimed && fired == 0 && noEffect && rejectLogged && oldNotRun && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.GOF65.receiverAnotherRealGOF65Copy.actingCardOtherGOF65Attacker.actingTa20SelfReject.claimed.zeroEffect.oldOpsNotRun",
           "verdict=" + (g != null ? g.Verdict.ToString() : "null") + " reason=" + (g != null ? g.Reason : "") + " claimed=" + claimed + " fired=" + fired
           + " receiver{" + Stats(receiverCopy) + "} acting{" + Stats(actingAttacker) + "} target{" + Stats(target) + "} rejectLog=" + rejectLogged + " oldLog=" + !oldNotRun + " | " + Counters());
    }

    static void NegGof65HandCopyNotTriggered(List<CardDef> pool)
    {
        // 手牌同卡：原版 BroadcastUnitAttacked 的 ④⑤ 手牌两跳在本引擎 = BroadcastWhen(Attack)→BroadcastUnitAttackedHandHops→HandHops("UnitAttack")。
        // 手牌里的 GOF65 truth abilityContext=40，而 FireHandAbilityTrigger 的区域闸只放 Hand(10) ⇒ 被拒、不入队；R3b owner 亦不被调。
        ResetCounters();
        var card = Get(pool, "GOF65");
        var ctx = Ctx(pool, 4915); var ps = ctx.Players[0];
        var plain = PlaceReady(ctx, 0, 3, Body("T2_R3B_PLAIN_ATTACKER", 2, 0, 10));
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF65_HAND_TEST_ENEMY", 0, 0, 20));
        if (card == null || plain == null || target == null) { Ok(false, "NEG.GOF65.hand.fixture", "null"); return; }
        var handInst = ctx.NewInstance(card); ps.Hand.Add(handInst);
        int rc = RuleCore.DeclareAttack(ctx, 0, 3, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool handRejected = RuleCore.HandAbilityTriggerAttemptsForTest >= 1 && RuleCore.HandAbilityTriggerQueuedForTest == 0;
        bool untouched = target.IsAlive && target.Health == 18 && !target.IsStunned && KwRaw(target, "stun") == 0 && BoardHas(ctx, 1, target);
        bool handStill = HasInst(ps.Hand, handInst);
        bool ok = rc == RuleCodes.OK && handRejected && untouched && handStill && CountsZero();
        Ok(ok, "NEG.GOF65.sameCardCopyInHand.realAttack.handHopsAttemptButContext40Rejects.queued0.R3bCountersZero.targetNotStunned",
           "rc=" + rc + " handAttempts=" + RuleCore.HandAbilityTriggerAttemptsForTest + " handQueued=" + RuleCore.HandAbilityTriggerQueuedForTest + " target{" + Stats(target) + "} | " + Counters());
    }
    static bool CountsZero() { return CountersExact(0, 0, 0, 0, -1); }

    // ==================================================================
    //  GOF78 Snakebite Grot（trigger50 ca130 stun；AB target ta10 敌方随从）
    // ==================================================================
    static void PosGof78RealAttackStunsEnemyMinion(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF78");
        var ctx = Ctx(pool, 4920); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF78_ENEMY_MINION", 0, 0, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("T2_R3B_GOF78_ALLY_MINION", 0, 0, 20));
        if (card == null || attacker == null || target == null || ally == null) { Ok(false, "POS.GOF78.minion.fixture", "null card/unit"); return; }
        int hp0 = target.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool stunned = target.IsStunned && KwRaw(target, "stun") == 1 && target.StunnedAtStartOfTurn == false;
        bool mainDamage = target.IsAlive && target.Health == hp0 - 1 && BoardHas(ctx, 1, target);
        bool attackerSafe = BoardHas(ctx, 0, attacker) && attacker.IsAlive && attacker.Health == 2;
        bool othersSafe = BoardHas(ctx, 0, ally) && ally.IsAlive && ally.Health == 20 && !ally.IsStunned && KwRaw(ally, "stun") == 0
            && BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && !os.Warlord.IsStunned && KwRaw(os.Warlord, "stun") == 0
            && BoardHas(ctx, 0, ps.Warlord) && ps.Warlord.IsAlive;
        bool trig = CountAttackedTriggers(ctx, attacker) == 1;
        bool ok = rc == RuleCodes.OK && stunned && mainDamage && attackerSafe && othersSafe && trig && CountersExact(1, 0, 0, 1, -1);
        if (ok) Covered.Add("GOF78");
        Ok(ok, "POS.GOF78.SnakebiteGrot.realDeclareAttack.trigger50.attackerReceiverPasses.actingTa20+ABtargetTa10EnemyMinion.stunned.onlyTargetStunned",
           "rc=" + rc + " target{" + Stats(target) + "} attacker{" + Stats(attacker) + "} ally{" + Stats(ally) + "} hero{" + Stats(os.Warlord) + "} | " + Counters());
    }

    static void NegGof78WarlordRejected(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF78");
        var ctx = Ctx(pool, 4921); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        if (card == null || attacker == null) { Ok(false, "NEG.GOF78.warlord.fixture", "null"); return; }
        attacker.Health = 20;                                          // 抬高血量：只验「目标闸 Reject」，不让督军反击致死干扰本负例（攻击者待死仍结算另有 Sentry 边界）
        int heroHp0 = os.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, BoardSpec.WarlordSlot, false); RuleCore.PumpActionQueues(ctx);
        bool heroOk = BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && !os.Warlord.IsStunned && KwRaw(os.Warlord, "stun") == 0;
        bool damageLanded = os.Warlord.Health < heroHp0;              // 攻击本身照常进行；只是 UnitAttack 能力被目标闸拒
        bool trig = CountAttackedTriggers(ctx, attacker) == 1;        // trigger50 的派发事件仍在同一时刻发
        bool ok = rc == RuleCodes.OK && heroOk && damageLanded && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.GOF78.attackEnemyWarlord.heroNotInABtarget(includeHero0).Reject.claimed.noStun.oldOpsNotRun.mainAttackStillLands",
           "rc=" + rc + " heroHp=" + heroHp0 + "->" + os.Warlord.Health + " hero{" + Stats(os.Warlord) + "} trigEvents=" + CountAttackedTriggers(ctx, attacker) + " | " + Counters());
    }

    static void NegGof78RemnantRejected(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF78");
        var ctx = Ctx(pool, 4922);
        var attacker = PlaceReady(ctx, 0, 2, card);
        var rem = PlaceReady(ctx, 1, 2, Body("T2_R3B_GOF78_ENEMY_REMNANT", 0, 0, 1));
        if (card == null || attacker == null || rem == null) { Ok(false, "NEG.GOF78.remnant.fixture", "null"); return; }
        rem.IsRemnant = true;
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, rem);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, rem, out fired);
        bool ok = g != null && g.Verdict == GateVerdict.Reject && claimed && fired == 0 && BoardHas(ctx, 1, rem) && rem.IsRemnant
            && !rem.IsStunned && KwRaw(rem, "stun") == 0 && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.GOF78.targetEnemyRemnant.ABtargetIncludeRemnants0.Reject.claimed.noStun.notDestroyed",
           "verdict=" + (g != null ? g.Verdict.ToString() : "null") + " reason=" + (g != null ? g.Reason : "") + " claimed=" + claimed + " fired=" + fired + " rem{" + Stats(rem) + "} | " + Counters());
    }

    static void NegGof78FriendlyRejected(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF78");
        var ctx = Ctx(pool, 4923);
        var attacker = PlaceReady(ctx, 0, 2, card);
        var mate = PlaceReady(ctx, 0, 3, Body("T2_R3B_GOF78_FRIENDLY_TARGET", 0, 0, 20));
        if (card == null || attacker == null || mate == null) { Ok(false, "NEG.GOF78.friendly.fixture", "null"); return; }
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, mate);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, mate, out fired);
        bool ok = g != null && g.Verdict == GateVerdict.Reject && claimed && fired == 0 && BoardHas(ctx, 0, mate) && mate.IsAlive && mate.Health == 20
            && !mate.IsStunned && KwRaw(mate, "stun") == 0 && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.GOF78.targetFriendlyUnit.ABtargetEnemyUnits1FriendlyUnits0.Reject.claimed.noStun",
           "verdict=" + (g != null ? g.Verdict.ToString() : "null") + " reason=" + (g != null ? g.Reason : "") + " claimed=" + claimed + " fired=" + fired + " mate{" + Stats(mate) + "} | " + Counters());
    }

    // ==================================================================
    //  TL11 Venomthrope（trigger50 ca110 destroy；AB target ta10 敌方随从/残骸、非 invulnerable；死因战斗支）
    // ==================================================================
    static void PosTl11RealAttackDestroysEnemyMinion(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL11");
        var ctx = Ctx(pool, 4930); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_TL11_ENEMY_MINION", 0, 0, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("T2_R3B_TL11_ALLY", 0, 0, 20));
        if (card == null || attacker == null || target == null || ally == null) { Ok(false, "POS.TL11.minion.fixture", "null card/unit"); return; }
        var targetInst = target.Instance;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool destroyed = !BoardHas(ctx, 1, target) && !target.IsAlive && target.Health == 0 && HasInst(os.Discard, targetInst);
        bool attackerSafe = BoardHas(ctx, 0, attacker) && attacker.IsAlive && attacker.Health == 6;
        bool safe = BoardHas(ctx, 0, ally) && ally.IsAlive && ally.Health == 20
            && BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && BoardHas(ctx, 0, ps.Warlord) && ps.Warlord.IsAlive;
        bool trig = CountAttackedTriggers(ctx, attacker) == 1;
        // 原版 AbilityLogic.PlayAbility ca110：actingCard=攻击者(TL11, unit) 且 trigger=50 ⇒ actingCard.isPlayer == IsPlayerTurn() ? 15 CombatDefender : 10。
        // 夹具 ctx.Active=0 且攻击方 p=0 ⇒ CombatDefender(15)。⛔ 不是 Ability(20)/Tactic(30)/Unknown(0)。
        bool ok = rc == RuleCodes.OK && destroyed && attackerSafe && safe && trig && CountersExact(1, 0, 0, 1, UnitDeathType.CombatDefender);
        if (ok) Covered.Add("TL11");
        Ok(ok, "POS.TL11.Venomthrope.realDeclareAttack.trigger50.attackerReceiverPasses.ta20+ABtargetTa10enemyMinionNonInvuln.destroyedViaCtlDestroy.chosen=target.deathTypeCombatDefender15",
           "rc=" + rc + " target{" + Stats(target) + "} inDiscard=" + HasInst(os.Discard, targetInst) + " attacker{" + Stats(attacker) + "} | " + Counters());
    }

    static void PosTl11RemnantAllowedProbe(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL11");
        var ctx = Ctx(pool, 4931); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var rem = PlaceReady(ctx, 1, 2, Body("T2_R3B_TL11_ENEMY_REMNANT", 0, 0, 1));
        if (card == null || attacker == null || rem == null) { Ok(false, "POS.TL11.remnant.fixture", "null"); return; }
        rem.IsRemnant = true;
        var remInst = rem.Instance;
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, rem);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, rem, out fired);
        // includeRemnants=1 ⇒ 敌方残骸过 AB target 闸；ca110 的 CtlDestroyOne → CleanupDeaths 残骸被摧毁支：离场 + 那张卡进弃牌堆（非 ephemeral）。
        bool gone = !BoardHas(ctx, 1, rem) && !rem.IsAlive && HasInst(os.Discard, remInst);
        bool ok = g != null && g.Verdict == GateVerdict.Pass && claimed && fired == 1 && gone && BoardHas(ctx, 0, attacker) && attacker.IsAlive
            && CountersExact(1, 0, 0, 1, UnitDeathType.CombatDefender);
        Ok(ok, "EDGE.TL11.ABtargetIncludeRemnants1.enemyRemnantPasses.realPayloadViaProbe.destroyedToCemetery.R3bCombatDeathType15",
           "verdict=" + (g != null ? g.Verdict.ToString() : "null") + " reason=" + (g != null ? g.Reason : "") + " claimed=" + claimed + " fired=" + fired + " rem{" + Stats(rem) + "} | " + Counters());
    }

    static void NegTl11InvulnerableTargetRejected(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL11");
        var ctx = Ctx(pool, 4932); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_TL11_INVULNERABLE_ENEMY_MINION", 0, 0, 20));
        if (card == null || attacker == null || target == null) { Ok(false, "NEG.TL11.invulnerable.fixture", "null"); return; }
        target.AddKeyword(ConditionEval.Invulnerable, 1);
        var inst = target.Instance;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        // 原版 MeetsTraitCriteria(traitsFilter=310, excludeTrait=1)：带 invulnerable 的候选淘汰 ⇒ AB target 闸拒 ⇒ 整条不执行（ca110 循环里的无敌跳过都到不了）。
        bool alive = BoardHas(ctx, 1, target) && target.IsAlive && target.Has(ConditionEval.Invulnerable) && KwRaw(target, "invulnerable") == 1 && !HasInst(os.Discard, inst);
        bool ok = rc == RuleCodes.OK && alive && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.TL11.attackInvulnerableEnemyMinion.traitsFilter310ExcludeTrait1Rejects.targetSurvives.claimedReject.oldOpsNotRun",
           "rc=" + rc + " target{" + Stats(target) + "} onBoard=" + BoardHas(ctx, 1, target) + " inDiscard=" + HasInst(os.Discard, inst) + " | " + Counters());
    }

    static void NegTl11WarlordRejected(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL11");
        var ctx = Ctx(pool, 4933); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        if (card == null || attacker == null) { Ok(false, "NEG.TL11.warlord.fixture", "null"); return; }
        attacker.Health = 20;                                          // 抬高血量：只验「目标闸 Reject」，不让督军反击致死干扰本负例
        int heroHp0 = os.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, BoardSpec.WarlordSlot, false); RuleCore.PumpActionQueues(ctx);
        bool heroAlive = BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive;
        bool damaged = os.Warlord.Health < heroHp0;
        bool ok = rc == RuleCodes.OK && heroAlive && damaged && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.TL11.attackEnemyWarlord.ABtargetIncludeMinions1IncludeHero0Rejects.heroAliveNotDestroyed.claimedReject.mainDamageLands",
           "rc=" + rc + " heroHp=" + heroHp0 + "->" + os.Warlord.Health + " hero{" + Stats(os.Warlord) + "} | " + Counters());
    }

    static void NegTl11FriendlyRejected(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL11");
        var ctx = Ctx(pool, 4934); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var mate = PlaceReady(ctx, 0, 3, Body("T2_R3B_TL11_FRIENDLY_TARGET", 0, 0, 20));
        if (card == null || attacker == null || mate == null) { Ok(false, "NEG.TL11.friendly.fixture", "null"); return; }
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, mate);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, mate, out fired);
        bool ok = g != null && g.Verdict == GateVerdict.Reject && claimed && fired == 0 && BoardHas(ctx, 0, mate) && mate.IsAlive && mate.Health == 20
            && !HasInst(os.Discard, mate.Instance) && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.TL11.friendlyUnitAsTarget.ABtargetEnemyUnits1FriendlyUnits0Rejects.notDestroyed.claimedReject",
           "verdict=" + (g != null ? g.Verdict.ToString() : "null") + " reason=" + (g != null ? g.Reason : "") + " claimed=" + claimed + " fired=" + fired + " mate{" + Stats(mate) + "} | " + Counters());
    }

    // ==================================================================
    //  🆕 T8 · EC2 Blastmaster Noise Marine（trigger50 abilityContext40 ca110 destroy；acting ta20 self；
    //       logic ta90 targetIfMeetsCriteria 单例池：targetCard 先入池 → 常规格 enemyUnits1 / includeMinions1 / includeHero0 / includeRemnants0 / conditionsFilter244 hasArmour）
    // ==================================================================
    static void PosEc2RealAttackDestroysArmouredEnemyMinion(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4970); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_EC2_ARMOURED_ENEMY_MINION", 0, 0, 20, armour: 2));
        var otherArmoured = PlaceReady(ctx, 1, 3, Body("T2_R3B_EC2_OTHER_ARMOURED_ENEMY", 0, 0, 20, armour: 3));
        var allyArmoured = PlaceReady(ctx, 0, 3, Body("T2_R3B_EC2_ARMOURED_ALLY", 0, 0, 20, armour: 4));
        if (card == null || attacker == null || target == null || otherArmoured == null || allyArmoured == null) { Ok(false, "POS.EC2.armouredMinion.fixture", "null card/unit"); return; }
        var targetInst = target.Instance;
        int targetArmor = target.Armor, atkHp0 = attacker.Health;
        // 只读直读：ta90 单例池 = [被攻击者] 一个（场上另有带甲敌方/己方各一，均不入池）；闸 = TruthAbilityGate Pass（acting ta20 self；AB 无 targetCriteria）。
        string whyPool;
        var poolDirect = RuleCore.StructuredUnitAttackR3bTa90PoolForTest(ctx, 0, attacker, target, out whyPool);
        var gDirect = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, target);
        bool direct = targetArmor == 2 && atkHp0 == 5 && poolDirect != null && poolDirect.Length == 1 && ReferenceEquals(poolDirect[0], target)
            && gDirect != null && gDirect.Verdict == GateVerdict.Pass && CountsZero();
        Ok(direct, "POS.EC2.directRead.ta90SingletonPool.equalsAttackedTargetOnly.gatePass.actingTa20self.poolDoesNotContainOtherArmouredUnits.zeroCounters",
           "targetArmor=" + targetArmor + " atkHp=" + atkHp0 + " pool=" + (poolDirect == null ? "null" : poolDirect.Length + "/" + (poolDirect.Length > 0 ? poolDirect[0].Name : "")) + " why=" + whyPool
           + " gate=" + (gDirect != null ? gDirect.Verdict.ToString() : "null") + " reason=" + (gDirect != null ? gDirect.Reason : "") + " | " + Counters());
        if (!direct) return;

        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool destroyed = !BoardHas(ctx, 1, target) && !target.IsAlive && target.Health == 0 && HasInst(os.Discard, targetInst);
        bool onlyTargetDestroyed = BoardHas(ctx, 1, otherArmoured) && otherArmoured.IsAlive && otherArmoured.Health == 20 && otherArmoured.Armor == 3
            && !HasInst(os.Discard, otherArmoured.Instance)
            && BoardHas(ctx, 0, allyArmoured) && allyArmoured.IsAlive && allyArmoured.Health == 20 && allyArmoured.Armor == 4
            && !HasInst(ps.Discard, allyArmoured.Instance);
        bool heroesSafe = BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && BoardHas(ctx, 0, ps.Warlord) && ps.Warlord.IsAlive;
        bool attackerState = BoardHas(ctx, 0, attacker) && attacker.IsAlive && attacker.Health == atkHp0
            && attacker.AttacksThisTurn == 1 && attacker.Exhausted && attacker.LastAttackType == 1;
        bool attackPipeline = ctx.AttacksDeclared[0] == 1 && ctx.RangedAttacksDeclared[0] == 0 && CountAttackedTriggers(ctx, attacker) == 1;
        bool logged = LogsContain(ctx, "结构化W8R3b·EC2·attacked") && LogsContain(ctx, "单例池 1/1");
        bool ok = rc == RuleCodes.OK && destroyed && onlyTargetDestroyed && heroesSafe && attackerState && attackPipeline && logged
            && CountersExact(1, 0, 0, 1, UnitDeathType.CombatDefender);
        if (ok) Covered.Add("EC2");
        Ok(ok, "POS.EC2.Blastmaster.realDeclareAttack.trigger50.attackerReceiverPasses.ta20self.ta90SingletonPool.isAttackedEnemyArmouredMinion.destroyedViaCtlDestroyOne.deathType15.onlyTargetDestroyed.otherArmouredUnitsIntact.mainAttackAndAttackerStateNormal",
           "rc=" + rc + " target{" + Stats(target) + "} inDiscard=" + HasInst(os.Discard, targetInst) + " otherArmoured{" + Stats(otherArmoured) + "} allyArmoured{" + Stats(allyArmoured) + "}"
           + " attacker{" + Stats(attacker) + "} exhausted=" + attacker.Exhausted + " atkThisTurn=" + attacker.AttacksThisTurn + " lastAtkType=" + attacker.LastAttackType
           + " attacksDeclared=" + ctx.AttacksDeclared[0] + " trigEvents=" + CountAttackedTriggers(ctx, attacker) + " logged=" + logged + " | " + Counters());
    }

    static void EdgeEc2InvulnerableArmouredTargetSurvivesPayload(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4971); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_EC2_INVULNERABLE_ARMOURED_ENEMY", 0, 0, 20, armour: 2));
        if (card == null || attacker == null || target == null) { Ok(false, "EDGE.EC2.invulnerableArmoured.fixture", "null"); return; }
        target.AddKeyword(ConditionEval.Invulnerable, 1);
        string whyPool;
        var poolArr = RuleCore.StructuredUnitAttackR3bTa90PoolForTest(ctx, 0, attacker, target, out whyPool);
        bool poolHit = poolArr != null && poolArr.Length == 1 && ReferenceEquals(poolArr[0], target);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, target, out fired);
        // EC2 的 ta90 常规格只有 hasArmour(244)：invulnerable 不在筛格里 ⇒ 入池 1/1；但 ca110 载荷 W6 CtlDestroyOne 同原版循环内 HasCurrentTrait(invulnerable) 跳过 ⇒ Applied0。
        bool alive = BoardHas(ctx, 1, target) && target.IsAlive && target.Health == 20 && target.Armor == 2 && target.Has(ConditionEval.Invulnerable)
            && !HasInst(os.Discard, target.Instance);
        bool ok = poolHit && claimed && fired == 0 && alive && CountersExact(1, 0, 0, 0, UnitDeathType.CombatDefender);
        Ok(ok, "EDGE.EC2.armouredInvulnerableEnemyMinion.ta90PoolHits1/1.payloadCtlDestroyOneSkipsInvulnerable.applied0.deathTypeRecorded15.targetSurvives",
           "why=" + whyPool + " pool=" + (poolArr == null ? "null" : poolArr.Length.ToString()) + " claimed=" + claimed + " fired=" + fired + " target{" + Stats(target) + "} | " + Counters());
    }

    static void PosEc2DeathTypeCombatAttackerWhenAttackerNotActive(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4972); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_EC2_DT10_ENEMY_MINION", 0, 0, 20, armour: 2));
        if (card == null || attacker == null || target == null) { Ok(false, "POS.EC2.deathType10.fixture", "null"); return; }
        if (ctx.Active == 0) ctx.Active = 1;                           // 攻击者(座位0)不在当前回合方 ⇒ 原版 actingCard.isPlayer == IsPlayerTurn() ? 15 : 10 的后一支 CombatAttacker=10
        var inst = target.Instance;
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, target);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, target, out fired);
        // 主对话 479 Unity 首跑定位：直接探针 = 同步载荷，不经 DeclareAttack 的 BeginAction 出口泵点。
        // 载荷 CtlDestroyOne → CleanupDeaths 已当场摘棋盘/置 Health0（IsAlive=false），但正常非残骸死亡的「进弃牌堆 + 阵亡登记」
        // 是 CleanupDeaths 排在队列里的生产动作 `minionDeath:<name>`（RuleCore.MinionDeathBookkeepingDeferred，原版 GoToCemetery 在死亡协程最后一跳）；
        // 真实 DeclareAttack 由 ActionScope.Dispose→PumpActionQueues 排空（POS.EC2 真攻击 inDiscard=True 已实跑过）。探针要断言死亡落地进弃牌，须照生产补同一次泵点。
        bool prePumpPayloadDone = !BoardHas(ctx, 1, target) && !target.IsAlive && target.Health == 0 && !HasInst(os.Discard, inst);
        RuleCore.PumpActionQueues(ctx);                                 // 排空 CleanupDeaths 入队的 minionDeath 记账（生产泵点；⛔ 不改产品）
        bool queuedDeathDrained = HasInst(os.Discard, inst) && ctx.PendingDeathCount == 0 && ctx.ActionQueue.Count == 0;
        bool gone = !BoardHas(ctx, 1, target) && !target.IsAlive && target.Health == 0 && HasInst(os.Discard, inst);
        bool ok = g != null && g.Verdict == GateVerdict.Pass && claimed && fired == 1 && prePumpPayloadDone && queuedDeathDrained && gone
            && BoardHas(ctx, 0, attacker) && attacker.IsAlive && CountersExact(1, 0, 0, 1, UnitDeathType.CombatAttacker);
        Ok(ok, "POS.EC2.sameTa90Pool.attackerOwnerSeat0.notActivePlayer(Active=1).chosenAbility110.destroyed.deathTypeCombatAttacker10Recorded.probeThenProductionPumpDeathBookkeepingLandsInDiscard",
           "active=" + ctx.Active + " verdict=" + (g != null ? g.Verdict.ToString() : "null") + " claimed=" + claimed + " fired=" + fired
           + " prePumpPayloadDone=" + prePumpPayloadDone + " queuedDeathDrained=" + queuedDeathDrained + " pending=" + ctx.PendingDeathCount + " queue=" + ctx.ActionQueue.Count
           + " target{" + Stats(target) + "} onBoard=" + BoardHas(ctx, 1, target) + " inDiscard=" + HasInst(os.Discard, inst) + " | " + Counters());
    }

    static void NegEc2ArmourZeroTargetPoolEmpty(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4973); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_EC2_ARMOUR0_ENEMY_MINION", 0, 0, 20));
        if (card == null || attacker == null || target == null) { Ok(false, "NEG.EC2.armourZero.fixture", "null"); return; }
        var inst = target.Instance;
        int hp0 = target.Health;
        string whyPool;
        var poolArr = RuleCore.StructuredUnitAttackR3bTa90PoolForTest(ctx, 0, attacker, target, out whyPool);
        bool poolEmpty = target.Armor == 0 && poolArr != null && poolArr.Length == 0 && CountsZero();
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool survived = BoardHas(ctx, 1, target) && target.IsAlive && target.Armor == 0 && target.Health == hp0 - 2 && !HasInst(os.Discard, inst);
        bool attackerState = BoardHas(ctx, 0, attacker) && attacker.IsAlive && attacker.Health == 5 && attacker.AttacksThisTurn == 1 && attacker.Exhausted && attacker.LastAttackType == 1;
        bool logged = LogsContain(ctx, "结构化W8R3b·EC2·attacked") && LogsContain(ctx, "单例池空 0/0");
        // Armor=0 ⇒ conditionsFilter244 hasArmour 不满足 ⇒ 池空。闸仍 Pass（ability 级只有 ta20 self，过）⇒ Pass-empty：Executions1 / Rejected0 / Applied0 / LastDeath-1；非 Reject。
        bool ok = rc == RuleCodes.OK && poolEmpty && survived && attackerState && logged && CountersExact(1, 0, 0, 0, -1);
        Ok(ok, "NEG.EC2.attackEnemyMinionArmour0.ta90PoolEmpty.passEmpty.Exec1.Rej0.Applied0.LastDeath-1.notDestroyed.mainAttackDamage2StillLands.attackerNormal",
           "rc=" + rc + " why=" + whyPool + " pool=" + (poolArr == null ? "null" : poolArr.Length.ToString()) + " hp=" + hp0 + "->" + target.Health + " target{" + Stats(target) + "} inDiscard=" + HasInst(os.Discard, inst)
           + " attacker{" + Stats(attacker) + "} logged=" + logged + " | " + Counters());
    }

    static void NegEc2RemnantArmouredNotDestroyed(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4974); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var rem = PlaceReady(ctx, 1, 2, Body("T2_R3B_EC2_ARMOURED_ENEMY_REMNANT", 0, 0, 1, armour: 2));
        if (card == null || attacker == null || rem == null) { Ok(false, "NEG.EC2.remnant.fixture", "null"); return; }
        rem.IsRemnant = true;
        var inst = rem.Instance;
        string whyPool;
        var poolArr = RuleCore.StructuredUnitAttackR3bTa90PoolForTest(ctx, 0, attacker, rem, out whyPool);
        bool poolEmpty = poolArr != null && poolArr.Length == 0;
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, rem);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, rem, out fired);
        bool alive = BoardHas(ctx, 1, rem) && rem.IsAlive && rem.IsRemnant && rem.Health == 1 && rem.Armor == 2 && !HasInst(os.Discard, inst);
        // 残骸 Armor 仍>0，但 includeRemnants=0（常规格⑤）先淘汰 ⇒ 池空 Pass-empty；能力闸无 AB targetCriteria 故仍 Pass（非 Reject）。
        bool ok = g != null && g.Verdict == GateVerdict.Pass && poolEmpty && claimed && fired == 0 && alive && CountersExact(1, 0, 0, 0, -1);
        Ok(ok, "NEG.EC2.armouredEnemyRemnant.ta90IncludeRemnants0PoolEmpty.passEmpty.notDestroyed.Exec1.Rej0.Applied0.LastDeath-1",
           "why=" + whyPool + " pool=" + (poolArr == null ? "null" : poolArr.Length.ToString()) + " verdict=" + (g != null ? g.Verdict.ToString() : "null") + " claimed=" + claimed + " fired=" + fired + " rem{" + Stats(rem) + "} inDiscard=" + HasInst(os.Discard, inst) + " | " + Counters());
    }

    static void NegEc2WarlordHeroNotDestroyed(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4975); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        if (card == null || attacker == null) { Ok(false, "NEG.EC2.warlord.fixture", "null"); return; }
        attacker.Health = 20;                                          // 抬高血量：只验 ta90 对督军池空，不让督军反击致死干扰本负例（与 GOF78/TL11 督军负例同口径）
        os.Warlord.Armor = 2;                                          // 督军也带 Armor>0：仍被卡种白名单 includeHero=0 淘汰 ⇒ 池空，不是因为有甲被毁
        int heroHp0 = os.Warlord.Health;
        string whyPool;
        var poolArr = RuleCore.StructuredUnitAttackR3bTa90PoolForTest(ctx, 0, attacker, os.Warlord, out whyPool);
        bool poolEmpty = poolArr != null && poolArr.Length == 0;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, BoardSpec.WarlordSlot, false); RuleCore.PumpActionQueues(ctx);
        bool heroOk = BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && os.Warlord.Armor == 2 && !HasInst(os.Discard, os.Warlord.Instance);
        bool damageLanded = os.Warlord.Health < heroHp0;               // 主攻击照常（2 攻 vs 甲 2 ⇒ 至少 1 点）
        bool trig = CountAttackedTriggers(ctx, attacker) == 1;
        bool logged = LogsContain(ctx, "结构化W8R3b·EC2·attacked");
        // 真 DeclareAttack：闸 Pass（acting ta20 self 过；AB 无 targetCriteria）；logic ta90 单例池对督军：卡种白名单 includeHero=0 ⇒ 空 ⇒ Pass-empty，不毁、不改死因。
        bool ok = rc == RuleCodes.OK && poolEmpty && heroOk && damageLanded && trig && logged && attacker.IsAlive && CountersExact(1, 0, 0, 0, -1);
        Ok(ok, "NEG.EC2.attackEnemyWarlordEvenWithArmour2.ta90IncludeHero0PoolEmpty.passEmpty.Exec1.Rej0.Applied0.LastDeath-1.heroSurvives.mainAttackStillLands",
           "rc=" + rc + " why=" + whyPool + " pool=" + (poolArr == null ? "null" : poolArr.Length.ToString()) + " heroHp=" + heroHp0 + "->" + os.Warlord.Health + " hero{" + Stats(os.Warlord) + "} attacker{" + Stats(attacker)
           + " trigEvents=" + CountAttackedTriggers(ctx, attacker) + " logged=" + logged + " | " + Counters());
    }

    static void NegEc2FriendlyArmouredNotDestroyed(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4976); var ps = ctx.Players[0];
        var attacker = PlaceReady(ctx, 0, 2, card);
        var mate = PlaceReady(ctx, 0, 3, Body("T2_R3B_EC2_ARMOURED_FRIENDLY_TARGET", 0, 0, 20, armour: 3));
        if (card == null || attacker == null || mate == null) { Ok(false, "NEG.EC2.friendly.fixture", "null"); return; }
        string whyPool;
        var poolArr = RuleCore.StructuredUnitAttackR3bTa90PoolForTest(ctx, 0, attacker, mate, out whyPool);
        bool poolEmpty = poolArr != null && poolArr.Length == 0;
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, mate);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, mate, out fired);
        bool safe = BoardHas(ctx, 0, mate) && mate.IsAlive && mate.Health == 20 && mate.Armor == 3 && !HasInst(ps.Discard, mate.Instance);
        // 己方带甲随从：阵营格 friendlyUnits=0（EC2 truth 只有 enemyUnits=1）⇒ 池空；闸仍 Pass 且本 owner 已认领（旧 AttackedOps 不跑）⇒ Pass-empty、不毁。
        bool ok = g != null && g.Verdict == GateVerdict.Pass && poolEmpty && claimed && fired == 0 && safe && CountersExact(1, 0, 0, 0, -1);
        Ok(ok, "NEG.EC2.friendlyArmouredMinionAsTarget.ta90FriendlyUnits0(enemyUnits1)PoolEmpty.passEmpty.notDestroyed.Exec1.Rej0.Applied0.LastDeath-1",
           "why=" + whyPool + " pool=" + (poolArr == null ? "null" : poolArr.Length.ToString()) + " verdict=" + (g != null ? g.Verdict.ToString() : "null") + " claimed=" + claimed + " fired=" + fired + " mate{" + Stats(mate) + "} | " + Counters());
    }

    static void NegEc2NonMinionNotDestroyed(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4977); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, card);
        // 非随从：敌方场上一张 tactic 类卡（cardType=20=Tactic），且 Armor 人为置 2（hasArmour 过）⇒ 只被卡种白名单 includeMinions=1 / includeSpells=0 淘汰。
        var odd = new CardDef("T2_R3B_EC2_ENEMY_NON_MINION", "NonMinionTactic", "tactic", "", "common", "Test", 1, 0, 20, 0, armour: 2);
        var nonMinion = PlaceReady(ctx, 1, 2, odd);
        if (card == null || attacker == null || nonMinion == null) { Ok(false, "NEG.EC2.nonMinion.fixture", "null"); return; }
        nonMinion.Armor = 2;
        string whyPool;
        var poolArr = RuleCore.StructuredUnitAttackR3bTa90PoolForTest(ctx, 0, attacker, nonMinion, out whyPool);
        bool poolEmpty = nonMinion.Armor == 2 && poolArr != null && poolArr.Length == 0;
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, attacker, attacker, nonMinion);
        int fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, attacker, attacker, nonMinion, out fired);
        bool intact = BoardHas(ctx, 1, nonMinion) && nonMinion.IsAlive && nonMinion.Health == 20 && nonMinion.Armor == 2 && !HasInst(os.Discard, nonMinion.Instance);
        bool ok = g != null && g.Verdict == GateVerdict.Pass && poolEmpty && claimed && fired == 0 && intact && CountersExact(1, 0, 0, 0, -1);
        Ok(ok, "NEG.EC2.enemyNonMinion(tactic,cardType20)WithArmour2.NotIncludedByIncludeMinions1/IncludeHero0.ta90PoolEmpty.passEmpty.notDestroyed.Exec1.Rej0.Applied0.LastDeath-1",
           "why=" + whyPool + " pool=" + (poolArr == null ? "null" : poolArr.Length.ToString()) + " verdict=" + (g != null ? g.Verdict.ToString() : "null") + " claimed=" + claimed + " fired=" + fired + " odd{" + Stats(nonMinion) + "} type=" + nonMinion.Card.Type + " | " + Counters());
    }

    static void NegEc2NonAttackerReceiverNotOwnedOrTa20Reject(List<CardDef> pool)
    {
        // ① 非载体接收者：普通随从当接收者 ⇒ 白名单外 not owned（Evaluate null、probe 不认领、零计数）。
        ResetCounters();
        var card = Get(pool, "EC2");
        var ctx = Ctx(pool, 4978); var os = ctx.Players[1];
        var actingAttacker = PlaceReady(ctx, 0, 2, card);
        var plainReceiver = PlaceReady(ctx, 0, 3, Body("T2_R3B_EC2_PLAIN_RECEIVER", 0, 0, 20));
        var target = PlaceReady(ctx, 1, 2, Body("T2_R3B_EC2_RECEIVER_TEST_ARMOURED_ENEMY", 0, 0, 20, armour: 2));
        if (card == null || actingAttacker == null || plainReceiver == null || target == null) { Ok(false, "NEG.EC2.receiver.fixture", "null"); return; }
        var gPlain = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, plainReceiver, actingAttacker, target);
        bool handlesPlain = RuleCore.StructuredUnitAttackR3bHandlesForTest(ctx, plainReceiver, actingAttacker, target);
        int fired = -1;
        bool claimedPlain = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, plainReceiver, actingAttacker, target, out fired);
        bool plainUntouched = BoardHas(ctx, 1, target) && target.IsAlive && target.Health == 20 && target.Armor == 2 && BoardHas(ctx, 0, plainReceiver) && plainReceiver.IsAlive && CountsZero();
        Ok(gPlain == null && !handlesPlain && !claimedPlain && fired == 0 && plainUntouched,
           "NEG.EC2.receiverPlainBody.notOwned(EvaluateNull,handlesFalse).notClaimed.fired0.zeroCounters.targetArmouredMinionNotDestroyed",
           "verdict=" + (gPlain != null ? gPlain.Verdict.ToString() : "null") + " handles=" + handlesPlain + " claimed=" + claimedPlain + " fired=" + fired + " target{" + Stats(target) + "} | " + Counters());

        // ② 真 Reject：接收者(thisCard)=另一张真 EC2 副本、actingCard=本次 EC2 攻击者（不同 UnitState 引用）。
        //    ability 级 actingCardCriteria ta20 self 比 ReferenceEquals(actingCard, thisCard) 不等 ⇒ Reject 认领：Executions1 / Rejected1 / Applied0 / LastDeath-1；旧 AttackedOps 不跑、池与载荷都不进。
        ResetCounters();
        var ctx2 = Ctx(pool, 4979); var os2 = ctx2.Players[1];
        var attacker2 = PlaceReady(ctx2, 0, 2, card);
        var receiverCopy = PlaceReady(ctx2, 0, 3, card);
        var victim = PlaceReady(ctx2, 1, 2, Body("T2_R3B_EC2_TA20_REJECT_ARMOURED_ENEMY", 0, 0, 20, armour: 2));
        if (card == null || attacker2 == null || receiverCopy == null || victim == null) { Ok(false, "NEG.EC2.ta20Reject.fixture", "null"); return; }
        var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx2, receiverCopy, attacker2, victim);
        fired = -1;
        bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx2, receiverCopy, attacker2, victim, out fired);
        bool ta20 = g != null && g.Verdict == GateVerdict.Reject && g.Reason != null && g.Reason.IndexOf("actingCardCriteria", StringComparison.Ordinal) >= 0;
        bool noEffect = BoardHas(ctx2, 1, victim) && victim.IsAlive && victim.Health == 20 && victim.Armor == 2 && !HasInst(os2.Discard, victim.Instance)
            && BoardHas(ctx2, 0, attacker2) && attacker2.IsAlive && attacker2.Health == 5 && BoardHas(ctx2, 0, receiverCopy) && receiverCopy.IsAlive && receiverCopy.Health == 5;
        bool rejectLogged = LogsContain(ctx2, "结构化W8R3b·EC2·attacked") && LogsContain(ctx2, "闸拒绝");
        bool noTa90Log = !LogsContain(ctx2, "单例池");
        bool ok = ta20 && claimed && fired == 0 && noEffect && rejectLogged && noTa90Log && CountersExact(1, 1, 0, 0, -1);
        Ok(ok, "NEG.EC2.receiverAnotherRealEC2Copy.actingCardOtherEC2Attacker.actingTa20SelfReject.claimed.zeroEffect.oldOpsNotRun.noTa90PoolEntered.Exec1.Rej1.Applied0.LastDeath-1",
           "verdict=" + (g != null ? g.Verdict.ToString() : "null") + " reason=" + (g != null ? g.Reason : "") + " claimed=" + claimed + " fired=" + fired
           + " receiverCopy{" + Stats(receiverCopy) + "} acting{" + Stats(attacker2) + "} victim{" + Stats(victim) + "} rejectLog=" + rejectLogged + " noTa90Log=" + noTa90Log + " | " + Counters());
    }

    // ==================================================================
    //  NEG：孤儿载体 / 缺入参 / 非本表旧路
    // ==================================================================
    static void NegOrphanUnsupported(List<CardDef> pool)
    {
        for (int i = 0; i < R3bIds.Length; i++)
        {
            string id = R3bIds[i];
            ResetCounters();
            var card = Get(pool, id);
            var ctx = Ctx(pool, 4940 + i);
            var acting = PlaceReady(ctx, 0, 3, Body("T2_R3B_ORPHAN_ACTING_" + id, 0, 0, 10));
            var foe = PlaceReady(ctx, 1, 2, Body("T2_R3B_ORPHAN_TARGET_" + id, 0, 0, 20));
            if (card == null || acting == null || foe == null) { Ok(false, "NEG.orphan." + id + ".fixture", "null"); continue; }
            var orphan = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };   // 不在棋盘；无 OwnerSeat ⇒ 闸缺 owner 判不了
            var g = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, orphan, acting, foe);
            bool handles = RuleCore.StructuredUnitAttackR3bHandlesForTest(ctx, orphan, acting, foe);
            int fired = -1;
            bool claimed = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, orphan, acting, foe, out fired);
            bool untouched = BoardHas(ctx, 1, foe) && foe.IsAlive && foe.Health == 20 && !foe.IsStunned && KwRaw(foe, "stun") == 0;
            Ok(g != null && g.Verdict == GateVerdict.Unsupported && !handles && !claimed && fired == 0 && untouched && CountersExact(0, 0, 1, 0, -1),
               "NEG." + id + ".orphanReceiverNotOnBoardNoOwnerSeat.gateUnsupported.notClaimed.oldPath",
               "ownerSeat=" + orphan.OwnerSeat + " verdict=" + (g != null ? g.Verdict.ToString() : "null") + " reason=" + (g != null ? g.Reason : "") + " handles=" + handles + " claimed=" + claimed + " fired=" + fired + " | " + Counters());
        }
    }

    static void NegMissingInputsUnsupported(List<CardDef> pool)
    {
        for (int i = 0; i < R3bIds.Length; i++)
        {
            string id = R3bIds[i];
            // 缺 TargetCard（被攻击者）：即使 GOF65 的 ability 闸不需要 targetCard，logic ta30 chosen 也无从取 ⇒ Unsupported、不认领。
            ResetCounters();
            var card = Get(pool, id);
            var ctx = Ctx(pool, 4950 + i * 2);
            var receiver = PlaceReady(ctx, 0, 2, card);
            var foe = PlaceReady(ctx, 1, 2, Body("T2_R3B_MISSING_TARGET_" + id, 0, 0, 20));
            if (card == null || receiver == null || foe == null) { Ok(false, "NEG.missingTarget." + id + ".fixture", "null"); continue; }
            var gNoTarget = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx, receiver, receiver, null);
            bool hNoTarget = RuleCore.StructuredUnitAttackR3bHandlesForTest(ctx, receiver, receiver, null);
            int fired = -1;
            bool claimedNoTarget = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx, receiver, receiver, null, out fired);
            Ok(gNoTarget != null && gNoTarget.Verdict == GateVerdict.Unsupported && !hNoTarget && !claimedNoTarget && fired == 0
                && BoardHas(ctx, 1, foe) && foe.IsAlive && foe.Health == 20 && CountersExact(0, 0, 1, 0, -1),
               "NEG." + id + ".missingTargetCard.nullDefender.gateUnsupported.notClaimed.oldPath",
               "verdict=" + (gNoTarget != null ? gNoTarget.Verdict.ToString() : "null") + " reason=" + (gNoTarget != null ? gNoTarget.Reason : "") + " claimed=" + claimedNoTarget + " fired=" + fired + " | " + Counters());

            // 缺 ActingCard（攻击者载体）：actingCardCriteria ta20 无从比 ⇒ Unsupported、不认领。
            ResetCounters();
            var ctx2 = Ctx(pool, 4951 + i * 2);
            var receiver2 = PlaceReady(ctx2, 0, 2, card);
            var foe2 = PlaceReady(ctx2, 1, 2, Body("T2_R3B_MISSING_ACTING_" + id, 0, 0, 20));
            if (card == null || receiver2 == null || foe2 == null) { Ok(false, "NEG.missingActing." + id + ".fixture", "null"); continue; }
            var gNoActing = RuleCore.StructuredUnitAttackR3bEvaluateForTest(ctx2, receiver2, null, foe2);
            bool hNoActing = RuleCore.StructuredUnitAttackR3bHandlesForTest(ctx2, receiver2, null, foe2);
            fired = -1;
            bool claimedNoActing = RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctx2, receiver2, null, foe2, out fired);
            Ok(gNoActing != null && gNoActing.Verdict == GateVerdict.Unsupported && !hNoActing && !claimedNoActing && fired == 0
                && BoardHas(ctx2, 1, foe2) && foe2.IsAlive && foe2.Health == 20 && CountersExact(0, 0, 1, 0, -1),
               "NEG." + id + ".missingActingCard.nullAttacker.gateUnsupported.notClaimed.oldPath",
               "verdict=" + (gNoActing != null ? gNoActing.Verdict.ToString() : "null") + " reason=" + (gNoActing != null ? gNoActing.Reason : "") + " claimed=" + claimedNoActing + " fired=" + fired + " | " + Counters());
        }
    }

    static void NegNonOwnedOldPath(List<CardDef> pool)
    {
        ResetCounters();
        // EC2 已由 T8 补入本表（见 POS.EC2.* / NEG.EC2.*），不再是「非本表」样例。
        string[] notOurs = { "GSC25", "TL17", "BL50", "GOF40", "ASH15", "DA35", "DA67", "UM21", "GSC20", "SW22", "AM46" };
        bool anyOwned = false; int probed = 0;
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            if (c == null) { anyOwned = true; continue; }
            probed++;
            if (RuleCore.StructuredUnitAttackR3bOwnsCardForTest(c)) anyOwned = true;
        }
        Ok(!anyOwned && probed == notOurs.Length, "NEG.nonR3bCards.neverOwnedByUnitAttackR3b", "probed=" + probed + "/" + notOurs.Length);

        // 直接探针：非本表单位卡（GSC25）当接收者 ⇒ 不被本 owner 认领、零计数、旧路不动目标。
        ResetCounters();
        var ctxP2 = Ctx(pool, 4961);
        var gscP = PlaceReady(ctxP2, 0, 2, Get(pool, "GSC25"));
        var foeP2 = PlaceReady(ctxP2, 1, 2, Body("T2_R3B_PROBE_NON_OWNED_FOE2", 0, 0, 20));
        int fired = -1;
        bool claimedGsc = gscP != null && RuleCore.StructuredUnitAttackR3bExecuteProbeForTest(ctxP2, gscP, gscP, foeP2, out fired);
        Ok(!claimedGsc && fired == 0 && BoardHas(ctxP2, 1, foeP2) && foeP2.IsAlive && foeP2.Health == 20 && CountsZero(),
           "NEG.probe.receiverGSC25.notClaimed.fired0.zeroCounters", "GSC25=" + claimedGsc + "/" + fired + " | " + Counters());
    }

    // ==================================================================
    //  DRIFT：内存改活 truth DTO（finally 还原原文）
    // ==================================================================
    static void DriftAttack(List<CardDef> pool, string original, string id, string what, Action<CardAbilitiesTruth.AbilityDto, CardAbilitiesTruth.LogicDto> mutate, int seed)
    {
        bool owns = true; bool handles = false; bool mutated = false; int rc = -99;
        try
        {
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1)
            { Ok(false, "DRIFT." + id + ".mutate[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc.abilities[0], tc.abilities[0].logic[0]); mutated = true;
            ResetCounters();
            var card = Get(pool, id);
            owns = RuleCore.StructuredUnitAttackR3bOwnsCardForTest(card);
            var ctx = Ctx(pool, seed);
            var attacker = PlaceReady(ctx, 0, 2, card);
            var foe = PlaceReady(ctx, 1, 2, Body("T2_R3B_DRIFT_" + id + "_FOE", 0, 0, 20));
            handles = attacker != null && foe != null && RuleCore.StructuredUnitAttackR3bHandlesForTest(ctx, attacker, attacker, foe);
            try { if (attacker != null && foe != null) { rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx); } }
            catch (Exception e) { what += " [entry threw " + e.GetType().Name + "]"; }
            bool countersOk = CountsZero();
            Ok(!owns && !handles && countersOk, "DRIFT." + id + ".mutate[" + what + "].notOwned.notHandled.R3bExec0.oldPath",
               "mutated=" + mutated + " owns=" + owns + " handles=" + handles + " attackRc=" + rc + " | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT." + id + ".mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void DriftRestored(List<CardDef> pool, string original)
    {
        ResetCounters();
        var g65 = Get(pool, "GOF65"); var g78 = Get(pool, "GOF78"); var tl11 = Get(pool, "TL11"); var ec2 = Get(pool, "EC2");
        bool back = RuleCore.StructuredUnitAttackR3bOwnsCardForTest(g65) && RuleCore.StructuredUnitAttackR3bOwnsCardForTest(g78)
            && RuleCore.StructuredUnitAttackR3bOwnsCardForTest(tl11) && RuleCore.StructuredUnitAttackR3bOwnsCardForTest(ec2);
        Ok(back && CountsZero(), "DRIFT.restored.all4Rows.ownedAgain.includingEC2", "back=" + back + " | " + Counters());

        // 还原后经真实攻击再走一次 TL11（trigger50 → R3b → ca110 摧毁被攻击者，死因 15）
        ResetCounters();
        var ctx = Ctx(pool, 4999); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, tl11);
        var foe = PlaceReady(ctx, 1, 2, Body("T2_R3B_DRIFT_RESTORED_TL11_FOE", 0, 0, 20));
        if (tl11 == null || attacker == null || foe == null) { Ok(false, "DRIFT.restored.TL11.fixture", "null"); return; }
        var foeInst = foe.Instance;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool gone = !BoardHas(ctx, 1, foe) && !foe.IsAlive && HasInst(os.Discard, foeInst);
        Ok(rc == RuleCodes.OK && gone && attacker.IsAlive && CountersExact(1, 0, 0, 1, UnitDeathType.CombatDefender),
           "DRIFT.restored.TL11.realAttack.handledAgainByR3b.destroyed.deathType15",
           "rc=" + rc + " foe{" + Stats(foe) + "} attacker{" + Stats(attacker) + "} | " + Counters());

        // 🆕 还原后 EC2 也经真实攻击再走一次（trigger50 → R3b → ta90 单例池=[被攻击者] → ca110 摧毁，死因 15）
        ResetCounters();
        var ctxE = Ctx(pool, 5020); var osE = ctxE.Players[1];
        var attackerE = PlaceReady(ctxE, 0, 2, ec2);
        var foeE = PlaceReady(ctxE, 1, 2, Body("T2_R3B_DRIFT_RESTORED_EC2_ARMOURED_FOE", 0, 0, 20, armour: 2));
        if (ec2 == null || attackerE == null || foeE == null) { Ok(false, "DRIFT.restored.EC2.fixture", "null"); return; }
        var foeEInst = foeE.Instance;
        int rcE = RuleCore.DeclareAttack(ctxE, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctxE);
        bool goneE = !BoardHas(ctxE, 1, foeE) && !foeE.IsAlive && foeE.Health == 0 && HasInst(osE.Discard, foeEInst);
        Ok(rcE == RuleCodes.OK && goneE && attackerE.IsAlive && CountersExact(1, 0, 0, 1, UnitDeathType.CombatDefender),
           "DRIFT.restored.EC2.realAttack.handledAgainByR3b.ta90SingletonPool.destroyed.deathType15",
           "rc=" + rcE + " foe{" + Stats(foeE) + "} inDiscard=" + HasInst(osE.Discard, foeEInst) + " attacker{" + Stats(attackerE) + "} | " + Counters());
    }
}
