// B479_GatedControlR3_Assert.cs — 会话 479 · W8-R3a「B05 带闸控场」Editor 断言（TAG [B479GCR3]）
//
// 覆盖 Core/StructuredAbility_GatedControlR3.cs 自有白名单 3 行 / 3 卡（R3b trigger50 四行未接，不在本断言内）：
//   · BL50 Execution   tactic trigger0 ca110 destroy：真 RuleCore.PlayCard(ctx,0,0,-1,chosen) → PlayTacticCore → CanPlayTactic（卡级
//                      cardTargetCriteria + cond40 damaged 点选闸）→ PlayTacticBodyDeferred → R2 wrapper 未命中 → R3 → RunCtlDestroy；
//                      死因 Tactic(30)。负例：未受伤敌方随从点不了（ErrNoTargetAvailable，R3 Exec0，仍由原版点选闸拦下）；
//                      chosen=null 闸 Unsupported 不认领。
//   · GSC25 Sanctus    ambush(670) abilityContext40 ca110 destroy：真 RuleCore.FireTriggerAtForTest → FireTriggerAt → Pilot 关键词链 → R3；
//                      仅敌方随从、不在将死态、不带 invulnerable 才毁；死因 Unknown(0)；随机恰 1 个；敌方督军/残骸/己方/将死不入池。
//   · TL17 Deathleaper strike(580) abilityContext40 ca130 stun：同一关键词入口；敌方督军或随从、当前不带 stun(100)、不在将死态、随机 1 个；
//                      已带 stun 者不被重选（StunnedAtStartOfTurn 标记保持）；cond220 将死者不入池。
//   NEG    非本表/错关键词/错车道不被认领；abilityContext 不满足 ⇒ 真入口 0 效果；owner 隔离探针证本 owner Reject 认领且不落旧路；缺 owner ⇒ Unsupported 不认领。
//   REG    既有 R1 ambush GSC20 / R1 strike SW22 / W6 tactic GOF40 仍归原 owner，R3 计数 0。
//   DRIFT  内存改 live truth DTO（finally InstallFromJson 还原）：任一行闸/条件/载荷/车道字段漂移 ⇒ 本 owner 不再认领；还原后三行重新 owned。
// 口径：本代理只做 Roslyn 类型检查 + Python 静态自检；**未运行 Unity / Editor / Player / 原版**。是否通过以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B479_GatedControlR3_Assert.Run -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_GatedControlR3_Assert
{
    const string Tag = "[B479GCR3]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);
    static readonly string[] R3Ids = { "BL50", "GSC25", "TL17" };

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
    //  夹具（照 B477_GatedTrait / B477_Control 已实跑绿的同一套）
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
        var d0 = new List<CardDef> { new CardDef("B479GCR3_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B479GCR3_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++)
                ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B479GCR3_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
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
            + " stun=" + u.IsStunned + " rawStun=" + KwRaw(u, "stun") + " flag=" + u.StunnedAtStartOfTurn + " onBoard=" + (u.Instance != null && u.IsAlive));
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
    }
    static int R3Exec { get { return RuleCore.StructuredGatedControlR3ExecutionsForTest; } }
    static int R3Rej { get { return RuleCore.StructuredGatedControlR3RejectedForTest; } }
    static int R3Unsup { get { return RuleCore.StructuredGatedControlR3UnsupportedForTest; } }
    static int R3Applied { get { return RuleCore.StructuredGatedControlR3AppliedTargetsForTest; } }
    static int R3LastDeath { get { return RuleCore.StructuredGatedControlR3LastDestroyDeathTypeForTest; } }
    static int CtrlExec { get { return RuleCore.StructuredControlExecutionsForTest; } }
    static int GtExec { get { return RuleCore.StructuredGatedTraitExecutionsForTest; } }
    static int R2Exec { get { return RuleCore.StructuredGatedTraitR2ExecutionsForTest; } }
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
            && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && TgExec == 0 && TraitExec == 0 && VfxExec == 0 && ActiveExec == 0 && MhbExec == 0;
    }
    static bool OnlyR3(int exec, int applied, int lastDeath)
    {
        return R3Exec == exec && R3Rej == 0 && R3Unsup == 0 && R3Applied == applied && R3LastDeath == lastDeath && OthersZero();
    }
    static string Counters()
    {
        return "r3=" + R3Exec + "/rej" + R3Rej + "/unsup" + R3Unsup + "/applied" + R3Applied + "/lastDT" + R3LastDeath
            + " | ctl=" + CtrlExec + " gtR1=" + GtExec + " gtR2=" + R2Exec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec
            + " draw=" + DrawExec + " scb=" + ScbExec + " timed=" + TimedExec + " cost=" + CostExec + " tg=" + TgExec + " trait=" + TraitExec
            + " vfx=" + VfxExec + " active=" + ActiveExec + " mhb=" + MhbExec;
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
            Try(delegate { PosBl50(pool); }, "POS_BL50");
            Try(delegate { NegBl50Undamaged(pool); }, "NEG_BL50_UNDAMAGED");
            Try(delegate { EdgeBl50NullChosen(pool); }, "EDGE_BL50_NULL_CHOSEN");
            Try(delegate { PosGsc25SingleEligible(pool); }, "POS_GSC25");
            Try(delegate { EdgeGsc25TwoEligibleRandomOne(pool); }, "EDGE_GSC25_RANDOM");
            Try(delegate { EdgeGsc25OnlyWarlord(pool); }, "EDGE_GSC25_ONLY_WARLORD");
            Try(delegate { EdgeGsc25PendingExcluded(pool); }, "EDGE_GSC25_PENDING");
            Try(delegate { PosTl17SoleEligibleHero(pool); }, "POS_TL17_HERO");
            Try(delegate { PosTl17SoleEligibleMinion(pool); }, "POS_TL17_MINION");
            Try(delegate { EdgeTl17RandomOneOfThree(pool); }, "EDGE_TL17_RANDOM");
            Try(delegate { EdgeTl17AllStunnedEmpty(pool); }, "EDGE_TL17_ALL_STUNNED");
            Try(delegate { EdgeTl17PendingExcluded(pool); }, "EDGE_TL17_PENDING");
            Try(delegate { NegAbilityContext(pool, "GSC25", "ambush", 4820); }, "NEG_CONTEXT_GSC25");
            Try(delegate { NegAbilityContext(pool, "TL17", "strike", 4821); }, "NEG_CONTEXT_TL17");
            Try(delegate { NegOrphanUnsupported(pool); }, "NEG_ORPHAN_UNSUPPORTED");
            Try(delegate { NegNonR3(pool); }, "NEG_NON_R3");
            Try(delegate { RegressionEarlierOwners(pool); }, "REG");

            // 漂移：逐条改内存 DTO，finally 还原
            Try(delegate
            {
                DriftTactic(pool, originalTruth, "BL50", "ability.trigger 0->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.trigger = 10; }, 4830);
                DriftTactic(pool, originalTruth, "BL50", "ability.targetCriteria.targetsAffected 30->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.targetCriteria.targetsAffected = 10; }, 4831);
                DriftTactic(pool, originalTruth, "BL50", "logic.chosenAbility 110->130", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 130; }, 4832);
                DriftTactic(pool, originalTruth, "BL50", "logic.targetCriteria.conditionsFilter 40->220", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.conditionsFilter = 220; }, 4833);
                DriftTactic(pool, originalTruth, "BL50", "logic.playersAffected 0->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.playersAffected = 10; }, 4834);
            }, "DRIFT_BL50");
            Try(delegate
            {
                DriftKeyword(pool, originalTruth, "GSC25", "ambush", "abilityContext 40->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.abilityContext = 0; }, 4840);
                DriftKeyword(pool, originalTruth, "GSC25", "ambush", "trigger 670->580", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.trigger = 580; }, 4841);
                DriftKeyword(pool, originalTruth, "GSC25", "ambush", "logic.chosenAbility 110->130", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 130; }, 4842);
                DriftKeyword(pool, originalTruth, "GSC25", "ambush", "logic.targetCriteria.excludeCondition 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.excludeCondition = 0; }, 4843);
                DriftKeyword(pool, originalTruth, "GSC25", "ambush", "logic.targetCriteria.includeMinions 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.includeMinions = 0; }, 4844);
                DriftKeyword(pool, originalTruth, "GSC25", "ambush", "logic.targetCriteria.conditionsFilter 220->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.conditionsFilter = 0; }, 4845);
            }, "DRIFT_GSC25");
            Try(delegate
            {
                DriftKeyword(pool, originalTruth, "TL17", "strike", "abilityContext 40->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.abilityContext = 0; }, 4850);
                DriftKeyword(pool, originalTruth, "TL17", "strike", "logic.chosenAbility 130->110", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 110; }, 4851);
                DriftKeyword(pool, originalTruth, "TL17", "strike", "logic.targetCriteria.traitsFilter 100->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.traitsFilter = 0; }, 4852);
                DriftKeyword(pool, originalTruth, "TL17", "strike", "logic.targetCriteria.excludeTrait 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.excludeTrait = 0; }, 4853);
                DriftKeyword(pool, originalTruth, "TL17", "strike", "logic.targetCriteria.enemyUnits 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.enemyUnits = 0; }, 4854);
                DriftKeyword(pool, originalTruth, "TL17", "strike", "logic.targetCriteria.excludeCondition 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.excludeCondition = 0; }, 4855);
            }, "DRIFT_TL17");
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
            for (int i = 0; i < R3Ids.Length; i++) if (!Covered.Contains(R3Ids[i])) { missing++; Debug.LogError(Tag + " GAP " + R3Ids[i] + " | 真实入口正例未走到"); }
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
        var snaps = RuleCore.StructuredGatedControlR3SnapshotsForTest();
        var ids = RuleCore.StructuredGatedControlR3IdsForTest();
        bool idsOk = RuleCore.StructuredGatedControlR3CountForTest == 3 && ids.Length == 3 && snaps.Length == 3;
        for (int i = 0; i < R3Ids.Length && i < ids.Length; i++) idsOk &= ids[i] == R3Ids[i];
        Ok(idsOk, "DATA.whitelist.count3.ids.BL50_GSC25_TL17", "count=" + RuleCore.StructuredGatedControlR3CountForTest + " ids=" + string.Join(",", ids));

        // 旧表长度不变（不把 R3 塞进 W6/R1/R2）
        Ok(RuleCore.StructuredControlWhitelistCountForTest == 7 && RuleCore.StructuredGatedTraitCountForTest == 10 && RuleCore.StructuredGatedTraitR2CountForTest == 15,
           "DATA.earlierOwnerTables.sizes.unchanged.7_10_15",
           "W6=" + RuleCore.StructuredControlWhitelistCountForTest + " R1=" + RuleCore.StructuredGatedTraitCountForTest + " R2=" + RuleCore.StructuredGatedTraitR2CountForTest);

        // 逐行快照 + live truth 规范串（直接用生产 GtCanonAbility/GtCanonLogic）
        for (int i = 0; i < snaps.Length; i++)
        {
            var s = snaps[i];
            bool fieldsOk = false;
            switch (s.CardId)
            {
                case "BL50":
                    fieldsOk = s.Name == "Execution" && s.Lane == "tactic" && s.Keyword == null && s.KeywordTrait == 0 && s.CardType == 20
                        && s.TriggerNumber == 0 && s.AbilityContext == 0 && s.Ca == 110 && s.Pa == 0 && s.LogicTa == 30
                        && s.FriendlyUnits == 0 && s.EnemyUnits == 0 && s.IncludeHero == 0 && s.IncludeMinions == 0 && s.IncludeRemnants == 0
                        && s.TraitsFilter == 0 && s.ConditionsFilter == 40 && s.ExcludeTrait == 0 && s.ExcludeCondition == 0 && s.MaxTargets == 0 && s.TargetSelectMethod == 0
                        && s.GateCanon == "targetCriteria=targetsAffected=30"
                        && s.LogicCanon == "chosenAbility=110;targetCriteria=conditionsFilter=40;targetsAffected=30";
                    break;
                case "GSC25":
                    fieldsOk = s.Name == "Sanctus" && s.Lane == "kw" && s.Keyword == "ambush" && s.KeywordTrait == 1200 && s.CardType == 0
                        && s.TriggerNumber == 670 && s.AbilityContext == 40 && s.Ca == 110 && s.Pa == 0 && s.LogicTa == 10
                        && s.FriendlyUnits == 0 && s.EnemyUnits == 1 && s.IncludeHero == 0 && s.IncludeMinions == 1 && s.IncludeRemnants == 0
                        && s.TraitsFilter == 0 && s.ConditionsFilter == 220 && s.ExcludeTrait == 0 && s.ExcludeCondition == 1 && s.MaxTargets == 1 && s.TargetSelectMethod == 0
                        && s.GateCanon == "abilityContext=40;trigger=670"
                        && s.LogicCanon == "chosenAbility=110;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;includeMinions=1;maxTargets=1;targetsAffected=10";
                    break;
                case "TL17":
                    fieldsOk = s.Name == "Deathleaper" && s.Lane == "kw" && s.Keyword == "strike" && s.KeywordTrait == 1110 && s.CardType == 0
                        && s.TriggerNumber == 580 && s.AbilityContext == 40 && s.Ca == 130 && s.Pa == 0 && s.LogicTa == 10
                        && s.FriendlyUnits == 0 && s.EnemyUnits == 1 && s.IncludeHero == 1 && s.IncludeMinions == 1 && s.IncludeRemnants == 0
                        && s.TraitsFilter == 100 && s.ConditionsFilter == 220 && s.ExcludeTrait == 1 && s.ExcludeCondition == 1 && s.MaxTargets == 1 && s.TargetSelectMethod == 0
                        && s.GateCanon == "abilityContext=40;trigger=580"
                        && s.LogicCanon == "chosenAbility=130;targetCriteria=conditionsFilter=220;enemyUnits=1;excludeCondition=1;excludeTrait=1;includeHero=1;includeMinions=1;maxTargets=1;targetsAffected=10;traitsFilter=100";
                    break;
            }
            var tc = CardAbilitiesTruth.Find(s.CardId);
            string gateLive = null, logicLive = null;
            if (tc != null && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0] != null)
            {
                gateLive = RuleCore.StructuredGatedTraitGateCanonForTest(tc.abilities[0]);
                logicLive = tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 1 ? RuleCore.StructuredGatedTraitLogicCanonForTest(tc.abilities[0].logic[0]) : null;
            }
            Ok(fieldsOk && gateLive == s.GateCanon && logicLive == s.LogicCanon, "DATA." + s.CardId + ".snapshot.equalsLiveTruthCanon", "fields=" + fieldsOk + " gate=" + gateLive + " logic=" + logicLive);
        }

        var bl50 = Get(pool, "BL50"); var gsc25 = Get(pool, "GSC25"); var tl17 = Get(pool, "TL17");
        Ok(bl50 != null && gsc25 != null && tl17 != null, "DATA.pool.realCards.found", "BL50=" + (bl50 != null) + " GSC25=" + (gsc25 != null) + " TL17=" + (tl17 != null));
        if (bl50 == null || gsc25 == null || tl17 == null) return;
        Ok(RuleCore.StructuredGatedControlR3OwnsTacticForTest(bl50) && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(bl50, "ambush") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(bl50, "strike"),
           "DATA.BL50.ownedByTacticOnly.notKeyword", "");
        Ok(!RuleCore.StructuredGatedControlR3OwnsTacticForTest(gsc25) && RuleCore.StructuredGatedControlR3OwnsKeywordForTest(gsc25, "ambush") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(gsc25, "strike") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(gsc25, "AMbush_NOPE"),
           "DATA.GSC25.ownedByAmbushOnly", "");
        Ok(!RuleCore.StructuredGatedControlR3OwnsTacticForTest(tl17) && RuleCore.StructuredGatedControlR3OwnsKeywordForTest(tl17, "strike") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(tl17, "ambush") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(tl17, "STRK"),
           "DATA.TL17.ownedByStrikeOnly", "");

        // 与既有 owner 互斥：W6 不认这三张；R1 不认 GSC25 ambush / TL17 strike；R1/R2 计数仍 0。
        bool disjoint = !RuleCore.StructuredControlOwnsCardForTest(bl50) && !RuleCore.StructuredControlOwnsCardForTest(gsc25) && !RuleCore.StructuredControlOwnsCardForTest(tl17)
            && !RuleCore.StructuredGatedTraitOwnsChannelForTest(gsc25, "ambush") && !RuleCore.StructuredGatedTraitOwnsChannelForTest(tl17, "strike");
        Ok(disjoint && R3Exec == 0 && GtExec == 0 && R2Exec == 0 && CtrlExec == 0, "DATA.disjointEarlierOwners.notOwned.pureQueriesZeroExec", Counters());
    }

    // ==================================================================
    //  BL50 Execution（tactic）
    // ==================================================================
    static void PosBl50(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "BL50");
        var ctx = Ctx(pool, 4791); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 2, Body("T2_BL50_ALLY", 4, 3, 20));
        var chosen = PlaceReady(ctx, 1, 2, Body("T2_BL50_DAMAGED_ENEMY_MINION", 3, 3, 8, 2));
        var other = PlaceReady(ctx, 1, 3, Body("T2_BL50_UNDAMAGED_OTHER_ENEMY", 4, 4, 10));
        if (card == null || ally == null || chosen == null || other == null) { Ok(false, "POS.BL50.fixture", "null card/unit"); return; }
        chosen.Health = chosen.MaxHealth - 1;                       // damaged: Health < MaxHealth 且无在途治疗
        var chosenInst = chosen.Instance;
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, chosen); RuleCore.PumpActionQueues(ctx);
        bool paid = code == RuleCodes.OK && ps.Energy == 10 - card.Cost && !ps.Hand.Contains(inst);
        bool gone = !BoardHas(ctx, 1, chosen) && !chosen.IsAlive && chosen.Health == 0 && HasInst(os.Discard, chosenInst);
        bool safe = BoardHas(ctx, 0, ally) && ally.IsAlive && ally.Health == 20
            && BoardHas(ctx, 1, other) && other.IsAlive && other.Health == other.MaxHealth
            && BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && BoardHas(ctx, 0, ps.Warlord) && ps.Warlord.IsAlive;
        bool ok = paid && gone && safe && OnlyR3(1, 1, UnitDeathType.Tactic) && ctx.Players[0].Energy == 10 - card.Cost;
        if (ok) Covered.Add("BL50");
        Ok(ok, "POS.BL50.tactic.realPlay.damagedEnemyMinion.chosen.destroyed.deathTypeTactic30.once",
           "code=" + code + " energy=" + ps.Energy + " cost=" + card.Cost + " paid=" + paid + " gone=" + gone + " safe=" + safe + " | " + Counters());
    }

    static void NegBl50Undamaged(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "BL50");
        var ctx = Ctx(pool, 4792); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var undamaged = PlaceReady(ctx, 1, 2, Body("T2_BL50_FULL_HEALTH_ENEMY", 3, 3, 8, 2));
        if (card == null || undamaged == null) { Ok(false, "NEG.BL50.fixture", "null"); return; }
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx, 0, 0, -1, undamaged); RuleCore.PumpActionQueues(ctx);
        // 原版卡级点选闸（RawCardScript.IsValidTarget → cardTargetCriteria + cond40 damaged）拦在 PlayTacticCore→CanPlayTactic；
        // R3 正文体根本不到达（Exec0），牌不扣费不留手牌外流，目标完整。
        bool ok = code == RuleCodes.ErrNoTargetAvailable && ps.Energy == 10 && ps.Hand.Contains(inst)
            && BoardHas(ctx, 1, undamaged) && undamaged.IsAlive && undamaged.Health == undamaged.MaxHealth
            && OnlyR3(0, 0, -1);
        Ok(ok, "NEG.BL50.undamagedEnemyMinion.cond40TargetingGate.rejectsBeforeOwner.ErrNoTargetAvailable.R3Exec0",
           "code=" + code + " want=" + RuleCodes.ErrNoTargetAvailable + " energy=" + ps.Energy + " hp=" + (undamaged != null ? undamaged.Health + "/" + undamaged.MaxHealth : "null") + " | " + Counters());
    }

    static void EdgeBl50NullChosen(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "BL50");
        var ctx = Ctx(pool, 4793);
        var damaged = PlaceReady(ctx, 1, 2, Body("T2_BL50_NULL_CHOSEN_DAMAGED", 3, 3, 8));
        if (card == null || damaged == null) { Ok(false, "EDGE.BL50.null.cixture", "null"); return; }
        damaged.Health = damaged.MaxHealth - 1;
        int fired = -1;
        bool claimed = RuleCore.StructuredGatedControlR3TacticBodyProbeForTest(ctx, 0, card, null, out fired);
        bool ok = !claimed && fired == 0 && R3Exec == 0 && R3Rej == 0 && R3Unsup == 1 && R3Applied == 0 && R3LastDeath == -1 && OthersZero()
            && BoardHas(ctx, 1, damaged) && damaged.IsAlive && damaged.Health == damaged.MaxHealth - 1;
        Ok(ok, "EDGE.BL50.tactic.chosenNull.abilityTargetGate.ta30.needsTargetCard.Unsupported.notClaimed.oldChain",
           "claimed=" + claimed + " fired=" + fired + " | " + Counters());
    }

    // ==================================================================
    //  GSC25 Sanctus（ambush 670 → ca110 destroy，deathType Unknown0）
    // ==================================================================
    static void PosGsc25SingleEligible(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC25");
        var ctx = Ctx(pool, 4794); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("T2_GSC25_ALLY", 4, 3, 20));
        var good = PlaceReady(ctx, 1, 2, Body("T2_GSC25_ELIGIBLE_ENEMY_MINION", 3, 3, 20));
        var rem = PlaceReady(ctx, 1, 3, Body("T2_GSC25_ENEMY_REMNANT", 1, 0, 1)); if (rem != null) rem.IsRemnant = true;
        if (card == null || carrier == null || ally == null || good == null || rem == null) { Ok(false, "POS.GSC25.fixture", "null"); return; }
        var goodInst = good.Instance;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "ambush", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        bool gone = !BoardHas(ctx, 1, good) && !good.IsAlive && HasInst(os.Discard, goodInst);
        bool safe = BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && BoardHas(ctx, 0, ps.Warlord) && ps.Warlord.IsAlive
            && BoardHas(ctx, 0, ally) && ally.IsAlive && ally.Health == 20
            && BoardHas(ctx, 1, rem) && rem.IsRemnant && KwRaw(rem, "invulnerable") == 0
            && BoardHas(ctx, 0, carrier) && carrier.IsAlive;
        bool ok = fired && gone && safe && OnlyR3(1, 1, UnitDeathType.Unknown);
        if (ok) Covered.Add("GSC25");
        Ok(ok, "POS.GSC25.Sanctus.ambush670.keywordDispatch.ctx40.destroyRandomEnemyMinion.cond220exclude.exclRemnantHero.friendly.deathTypeUnknown0",
           "fired=" + fired + " gone=" + gone + " safe=" + safe + " hero{" + Stats(os.Warlord) + "} rem{" + Stats(rem) + "} | " + Counters());
    }

    static void EdgeGsc25TwoEligibleRandomOne(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC25");
        var ctx = Ctx(pool, 4795); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var e1 = PlaceReady(ctx, 1, 2, Body("T2_GSC25_RAND_A", 3, 3, 20));
        var e2 = PlaceReady(ctx, 1, 3, Body("T2_GSC25_RAND_B", 4, 4, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("T2_GSC25_RAND_ALLY", 4, 4, 20));
        if (card == null || carrier == null || e1 == null || e2 == null || ally == null) { Ok(false, "EDGE.GSC25.random.fixture", "null"); return; }
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "ambush", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        int dead = (!BoardHas(ctx, 1, e1) ? 1 : 0) + (!BoardHas(ctx, 1, e2) ? 1 : 0);
        bool safe = BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && BoardHas(ctx, 0, ally) && ally.IsAlive && ally.Health == 20 && BoardHas(ctx, 0, carrier) && carrier.IsAlive;
        bool ok = fired && dead == 1 && safe && OnlyR3(1, 1, UnitDeathType.Unknown);
        Ok(ok, "EDGE.GSC25.twoEligibleEnemyMinions.maxTargets1.randomExactlyOne.destroyed.friendlyHeroUntouched",
           "fired=" + fired + " deadAmong2=" + dead + " safe=" + safe + " | " + Counters());
    }

    static void EdgeGsc25OnlyWarlord(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC25");
        var ctx = Ctx(pool, 4796); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        if (card == null || carrier == null) { Ok(false, "EDGE.GSC25.onlyWarlord.fixture", "null"); return; }
        // 督军夹具基线不是"满血=MaxHealth"（实跑读数 Health=30 / MaxHealth=40）；断言改为「触发前后相对基线不变」。
        int heroHp0 = os.Warlord.Health, heroMax0 = os.Warlord.MaxHealth;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "ambush", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        bool heroUnchanged = os.Warlord.Health == heroHp0 && os.Warlord.MaxHealth == heroMax0;
        bool ok = fired && BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && heroUnchanged && BoardHas(ctx, 0, carrier) && carrier.IsAlive
            && R3Exec == 1 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && OthersZero() && ctx.Players[0].Discard.Count == 0 && ctx.Players[1].Discard.Count == 0;
        Ok(ok, "EDGE.GSC25.enemyHasOnlyWarlord.includeHero0.includeMinions1.emptyPool.executed0Targets.warlordUntouched",
           "fired=" + fired + " heroHp=" + heroHp0 + "/" + heroMax0 + "->" + os.Warlord.Health + "/" + os.Warlord.MaxHealth + " hero{" + Stats(os.Warlord) + "} | " + Counters());
    }

    static void EdgeGsc25PendingExcluded(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GSC25");
        var ctx = Ctx(pool, 4797); var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var pending = PlaceReady(ctx, 1, 2, Body("T2_GSC25_PENDING_DEATH_ENEMY", 3, 3, 10));
        if (card == null || carrier == null || pending == null) { Ok(false, "EDGE.GSC25.pending.fixture", "null"); return; }
        ctx.AddPendingDeath(1, 2, 0);                                // 仍在棋盘且 Health>0，但 IsPendingDeath=true ⇒ cond220 命中
        int fired = -1;
        bool claimed = RuleCore.StructuredGatedControlR3ExecuteKeywordProbeForTest(ctx, carrier, "ambush", null, out fired);
        bool ok = claimed && fired == 0 && ctx.IsPendingDeath(pending) && BoardHas(ctx, 1, pending) && pending.IsAlive && pending.Health == 10
            && R3Exec == 1 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && OthersZero();
        Ok(ok, "EDGE.GSC25.cond220excludeCondition1.pendingDeathEnemyExcluded.emptyPool.noDestroy",
           "claimed=" + claimed + " fired=" + fired + " pendingStill=" + ctx.IsPendingDeath(pending) + " | " + Counters());
    }

    // ==================================================================
    //  TL17 Deathleaper（strike 580 → ca130 stun）
    // ==================================================================
    static void PosTl17SoleEligibleHero(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL17");
        var ctx = Ctx(pool, 4800); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var pre = PlaceReady(ctx, 1, 2, Body("T2_TL17_PRE_STUNNED_MINION", 3, 3, 10));
        var ally = PlaceReady(ctx, 0, 3, Body("T2_TL17_ALLY", 4, 4, 20));
        if (card == null || carrier == null || pre == null || ally == null) { Ok(false, "POS.TL17.hero.fixture", "null"); return; }
        pre.AddKeyword(KeywordTable.Stun, 1); pre.StunnedAtStartOfTurn = true;            // 敌方唯一随从已晕 ⇒ 只剩敌方督军合格（includeHero=1）
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        bool heroStunned = os.Warlord.IsStunned && KwRaw(os.Warlord, "stun") == 1 && os.Warlord.StunnedAtStartOfTurn == false;
        bool preUntouched = KwRaw(pre, "stun") == 1 && pre.StunnedAtStartOfTurn == true;  // 未被重选：重施加会清这个标记
        bool safe = BoardHas(ctx, 0, ally) && ally.IsAlive && ally.Health == 20 && !ally.IsStunned && KwRaw(ally, "stun") == 0 && BoardHas(ctx, 0, carrier) && carrier.IsAlive;
        bool ok = fired && heroStunned && preUntouched && safe && R3Exec == 1 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 1 && R3LastDeath == -1 && OthersZero();
        if (ok) Covered.Add("TL17");
        Ok(ok, "POS.TL17.Deathleaper.strike580.keywordDispatch.ctx40.traitsFilter100excludeTrait1.onlyNonStunnedEnemyWarlord.includeHero1.stunned",
           "fired=" + fired + " hero{" + Stats(os.Warlord) + "} pre{" + Stats(pre) + "} ally{" + Stats(ally) + "} | " + Counters());
    }

    static void PosTl17SoleEligibleMinion(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL17");
        var ctx = Ctx(pool, 4801); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var good = PlaceReady(ctx, 1, 2, Body("T2_TL17_NON_STUNNED_MINION", 3, 3, 10));
        var pre = PlaceReady(ctx, 1, 3, Body("T2_TL17_PRE_STUNNED_OTHER", 4, 4, 10));
        var ally = PlaceReady(ctx, 0, 3, Body("T2_TL17_NON_STUNNED_ALLY", 4, 4, 20));
        if (card == null || carrier == null || good == null || pre == null || ally == null) { Ok(false, "POS.TL17.minion.fixture", "null"); return; }
        pre.AddKeyword(KeywordTable.Stun, 1); pre.StunnedAtStartOfTurn = true;
        os.Warlord.AddKeyword(KeywordTable.Stun, 1); os.Warlord.StunnedAtStartOfTurn = true;   // 敌方督军也已晕 ⇒ 唯一合格 = good 随从
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        bool goodStunned = good.IsStunned && KwRaw(good, "stun") == 1 && good.StunnedAtStartOfTurn == false && good.Health == 10;
        bool othersUntouched = KwRaw(pre, "stun") == 1 && pre.StunnedAtStartOfTurn == true
            && KwRaw(os.Warlord, "stun") == 1 && os.Warlord.StunnedAtStartOfTurn == true
            && KwRaw(ally, "stun") == 0 && !ally.IsStunned && ally.Health == 20;
        bool ok = fired && goodStunned && othersUntouched && R3Exec == 1 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 1 && R3LastDeath == -1 && OthersZero();
        Ok(ok, "POS.TL17.strike.soleNonStunnedEnemyMinion.stunned.heroAndOtherStunnedExcluded.friendlyNotStunned",
           "fired=" + fired + " good{" + Stats(good) + "} pre{" + Stats(pre) + "} hero{" + Stats(os.Warlord) + "} ally{" + Stats(ally) + "} | " + Counters());
    }

    static void EdgeTl17RandomOneOfThree(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL17");
        var ctx = Ctx(pool, 4802); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var e1 = PlaceReady(ctx, 1, 2, Body("T2_TL17_RAND_A", 3, 3, 10));
        var e2 = PlaceReady(ctx, 1, 3, Body("T2_TL17_RAND_B", 4, 4, 10));
        var ally = PlaceReady(ctx, 0, 3, Body("T2_TL17_RAND_ALLY", 4, 4, 20));
        var rem = PlaceReady(ctx, 1, 5, Body("T2_TL17_RAND_REMNANT", 1, 0, 1)); if (rem != null) rem.IsRemnant = true;
        if (card == null || carrier == null || e1 == null || e2 == null || ally == null || rem == null) { Ok(false, "EDGE.TL17.random.fixture", "null"); return; }
        // 督军夹具基线 Health=30 / MaxHealth=40：记录触发前基线，断言眩晕不应改其生命/上限（不是"满血"比较）。
        int heroHp0 = os.Warlord.Health, heroMax0 = os.Warlord.MaxHealth;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        int hits = (e1.IsStunned ? 1 : 0) + (e2.IsStunned ? 1 : 0) + (os.Warlord.IsStunned ? 1 : 0);
        bool noStack = KwRaw(e1, "stun") <= 1 && KwRaw(e2, "stun") <= 1 && KwRaw(os.Warlord, "stun") <= 1;
        bool heroUnchanged = os.Warlord.Health == heroHp0 && os.Warlord.MaxHealth == heroMax0;
        bool safe = KwRaw(ally, "stun") == 0 && !ally.IsStunned && ally.Health == 20 && KwRaw(rem, "stun") == 0 && !rem.IsStunned
            && BoardHas(ctx, 1, os.Warlord) && os.Warlord.IsAlive && heroUnchanged && BoardHas(ctx, 0, carrier) && carrier.IsAlive;
        bool ok = fired && hits == 1 && noStack && safe && R3Exec == 1 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 1 && OthersZero()
            && (e1.IsStunned ? 1 : 0) + (e2.IsStunned ? 1 : 0) + (KwRaw(os.Warlord, "stun") > 0 ? 1 : 0) >= 1;
        Ok(ok, "EDGE.TL17.threeEligibleEnemies(minion,minion,hero).maxTargets1.randomPicksExactlyOne.stunOnlyNoDamage.friendlyRemnantExcluded",
           "fired=" + fired + " hits=" + hits + " heroHp=" + heroHp0 + "/" + heroMax0 + "->" + os.Warlord.Health + "/" + os.Warlord.MaxHealth
           + " e1{" + Stats(e1) + "} e2{" + Stats(e2) + "} hero{" + Stats(os.Warlord) + "} ally{" + Stats(ally) + "} rem{" + Stats(rem) + "} | " + Counters());
    }

    static void EdgeTl17AllStunnedEmpty(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL17");
        var ctx = Ctx(pool, 4803); var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var s1 = PlaceReady(ctx, 1, 2, Body("T2_TL17_ALL_STUN_A", 3, 3, 10));
        var s2 = PlaceReady(ctx, 1, 3, Body("T2_TL17_ALL_STUN_B", 4, 4, 10));
        if (card == null || carrier == null || s1 == null || s2 == null) { Ok(false, "EDGE.TL17.allStunned.fixture", "null"); return; }
        s1.AddKeyword(KeywordTable.Stun, 1); s1.StunnedAtStartOfTurn = true;
        s2.AddKeyword(KeywordTable.Stun, 1); s2.StunnedAtStartOfTurn = true;
        os.Warlord.AddKeyword(KeywordTable.Stun, 1); os.Warlord.StunnedAtStartOfTurn = true;
        int heroHp0 = os.Warlord.Health, heroMax0 = os.Warlord.MaxHealth;   // 督军夹具基线 30/40；断言重选空池前后相对基线不变
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        bool heroUnchanged = os.Warlord.Health == heroHp0 && os.Warlord.MaxHealth == heroMax0;
        bool untouched = KwRaw(s1, "stun") == 1 && s1.StunnedAtStartOfTurn == true && KwRaw(s2, "stun") == 1 && s2.StunnedAtStartOfTurn == true
            && KwRaw(os.Warlord, "stun") == 1 && os.Warlord.StunnedAtStartOfTurn == true && s1.Health == 10 && s2.Health == 10 && heroUnchanged;
        bool ok = fired && untouched && R3Exec == 1 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && OthersZero();
        Ok(ok, "EDGE.TL17.excludeTraitStun.allEnemiesAlreadyStunned.emptyPool.executed0Targets.noReapply",
           "fired=" + fired + " heroHp=" + heroHp0 + "/" + heroMax0 + "->" + os.Warlord.Health + "/" + os.Warlord.MaxHealth
           + " s1{" + Stats(s1) + "} s2{" + Stats(s2) + "} hero{" + Stats(os.Warlord) + "} | " + Counters());
    }

    static void EdgeTl17PendingExcluded(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "TL17");
        var ctx = Ctx(pool, 4804); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var pending = PlaceReady(ctx, 1, 2, Body("T2_TL17_PENDING_DEATH_ENEMY", 3, 3, 10));
        if (card == null || carrier == null || pending == null) { Ok(false, "EDGE.TL17.pending.fixture", "null"); return; }
        os.Warlord.AddKeyword(KeywordTable.Stun, 1); os.Warlord.StunnedAtStartOfTurn = true;   // 督军已晕，唯一可能合格者 = pending
        ctx.AddPendingDeath(1, 2, 0);
        int fired = -1;
        bool claimed = RuleCore.StructuredGatedControlR3ExecuteKeywordProbeForTest(ctx, carrier, "strike", null, out fired);
        bool ok = claimed && fired == 0 && ctx.IsPendingDeath(pending) && BoardHas(ctx, 1, pending) && pending.Health == 10
            && KwRaw(pending, "stun") == 0 && !pending.IsStunned && pending.StunnedAtStartOfTurn == false
            && KwRaw(os.Warlord, "stun") == 1 && os.Warlord.StunnedAtStartOfTurn == true
            && R3Exec == 1 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && OthersZero();
        Ok(ok, "EDGE.TL17.cond220excludeCondition1.pendingDeathEnemyExcluded.emptyPool.notStunned",
           "claimed=" + claimed + " fired=" + fired + " pending{" + Stats(pending) + "} hero{" + Stats(os.Warlord) + "} | " + Counters());
    }

    // ==================================================================
    //  NEG：闸不满足 / owner 隔离 / Unsupported / 非 R3
    // ==================================================================
    static void NegAbilityContext(List<CardDef> pool, string id, string kw, int seed)
    {
        ResetCounters();
        var card = Get(pool, id);
        var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var foe = PlaceReady(ctx, 1, 2, Body("T2_NEG_CTX_" + id + "_FOE", 3, 3, 20));
        if (card == null || carrier == null || foe == null) { Ok(false, "NEG." + id + ".ctx.fixture", "null"); return; }
        ctx.Players[0].Board[2] = null;                              // 载体不在场且不在 DyingThisAction ⇒ abilityContext40 不成立
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, kw, 0, -1, null); RuleCore.PumpActionQueues(ctx);
        bool untouched = BoardHas(ctx, 1, foe) && foe.IsAlive && foe.Health == 20 && KwRaw(foe, "stun") == 0 && !foe.IsStunned
            && KwRaw(os.Warlord, "stun") == 0 && !os.Warlord.IsStunned && R3Applied == 0 && OthersZero();
        // 真入口可能被 EnqueueAbility 既有引擎预闸先挡下（fired=false,Exec0），也可能入队后由本 owner Reject（fired=true,Exec1,Rej1）；两者都必须 0 效果。
        bool entryOk = ((!fired && R3Exec == 0) || (fired && R3Exec == 1 && R3Rej == 1)) && untouched;
        Ok(entryOk, id + ".realEntry." + kw + ".abilityContext40.carrierNotInPlayOrDying.notApplied.oldOwnersZero",
           "fired=" + fired + " foe{" + Stats(foe) + "} hero{" + Stats(os.Warlord) + "} | " + Counters());

        // owner 隔离探针：同一夹具直接调本 owner 的生产判据（绕开 EnqueueAbility 既有预闸）⇒ 必须认领并 Reject，0 效果。
        ResetCounters();
        int probeFired = -1;
        bool claimed = RuleCore.StructuredGatedControlR3ExecuteKeywordProbeForTest(ctx, carrier, kw, null, out probeFired);
        bool stillUntouched = BoardHas(ctx, 1, foe) && foe.IsAlive && foe.Health == 20 && KwRaw(foe, "stun") == 0 && KwRaw(os.Warlord, "stun") == 0 && R3Applied == 0;
        Ok(claimed && probeFired == 0 && R3Exec == 1 && R3Rej == 1 && R3Unsup == 0 && stillUntouched && OthersZero(),
           id + ".ownerProbe." + kw + ".ctx40Reject.claimed.zeroEffect.oldPathNotRun",
           "claimed=" + claimed + " probeFired=" + probeFired + " | " + Counters());
    }

    static void NegOrphanUnsupported(List<CardDef> pool)
    {
        string[] ids = { "GSC25", "TL17" }; string[] kws = { "ambush", "strike" };
        for (int i = 0; i < ids.Length; i++)
        {
            ResetCounters();
            var card = Get(pool, ids[i]);
            var ctx = Ctx(pool, 4825 + i);
            if (card == null) { Ok(false, "NEG.orphan." + ids[i] + ".fixture", "card null"); continue; }
            var orphan = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };   // 不在棋盘；不给 OwnerSeat ⇒ 闸缺 owner 判不了
            bool handles = RuleCore.StructuredGatedControlR3HandlesKeywordForTest(ctx, orphan, kws[i], null);
            int fired = -1;
            bool claimed = RuleCore.StructuredGatedControlR3ExecuteKeywordProbeForTest(ctx, orphan, kws[i], null, out fired);
            Ok(!handles && !claimed && fired == 0 && R3Exec == 0 && R3Rej == 0 && R3Unsup == 1 && R3Applied == 0 && OthersZero(),
               "NEG." + ids[i] + ".orphanCarrierNoOwner.noOwnerSeat.gateUnsupported.notClaimed.oldPath",
               "ownerSeat=" + orphan.OwnerSeat + " handles=" + handles + " claimed=" + claimed + " fired=" + fired + " | " + Counters());
        }
    }

    static void NegNonR3(List<CardDef> pool)
    {
        ResetCounters();
        string[] kwPool = { "ambush", "strike", "rally", "teleport", "codex" };
        string[] others = { "AM5", "ASH15", "DA35", "DA67", "UM21", "GOF40", "GSC20", "SW22", "AM46" };
        bool ownsAny = false;
        for (int i = 0; i < others.Length; i++)
        {
            var c = Get(pool, others[i]);
            if (c == null) { ownsAny = true; continue; }             // 池里缺卡也算失败信号
            if (RuleCore.StructuredGatedControlR3OwnsTacticForTest(c)) ownsAny = true;
            for (int k = 0; k < kwPool.Length; k++) if (RuleCore.StructuredGatedControlR3OwnsKeywordForTest(c, kwPool[k])) ownsAny = true;
        }
        Ok(!ownsAny, "NEG.nonR3Cards.neverOwnedByR3", "probed=" + others.Length);

        // 错车道/错关键词的具体组合
        var bl50 = Get(pool, "BL50"); var gsc25 = Get(pool, "GSC25"); var tl17 = Get(pool, "TL17");
        Ok(bl50 != null && gsc25 != null && tl17 != null && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(bl50, "ambush")
            && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(gsc25, "strike") && !RuleCore.StructuredGatedControlR3OwnsKeywordForTest(tl17, "ambush")
            && !RuleCore.StructuredGatedControlR3OwnsTacticForTest(gsc25) && !RuleCore.StructuredGatedControlR3OwnsTacticForTest(tl17),
           "NEG.R3rows.wrongChannelOrLane.notOwned", "");

        // 直接探针：非 R3 战术卡（W6 GOF40 / W4 AM46）不被本 owner 认领；R3 关键词卡也不走战术入口。
        var ctx = Ctx(pool, 4828);
        int fired = -1;
        var gof40 = Get(pool, "GOF40"); var am46 = Get(pool, "AM46");
        bool c1 = gof40 != null && RuleCore.StructuredGatedControlR3TacticBodyProbeForTest(ctx, 0, gof40, null, out fired);
        int f1 = fired; fired = -1;
        bool c2 = am46 != null && RuleCore.StructuredGatedControlR3TacticBodyProbeForTest(ctx, 0, am46, null, out fired);
        int f2 = fired; fired = -1;
        bool c3 = gsc25 != null && RuleCore.StructuredGatedControlR3TacticBodyProbeForTest(ctx, 0, gsc25, null, out fired);
        Ok(!c1 && f1 == 0 && !c2 && f2 == 0 && !c3 && fired == 0 && R3Exec == 0 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && OthersZero(),
           "NEG.nonR3TacticCards.GOF40_AM46_and_keywordCard_GSC25.tacticProbe.notClaimed.zeroCounters",
           "GOF40=" + c1 + "/" + f1 + " AM46=" + c2 + "/" + f2 + " GSC25=" + c3 + "/" + fired + " | " + Counters());

        // 直接探针：R1 的 GSC20（同为 ambush）不被 R3 认领；R1 的 SW22（同为 strike）不被 R3 认领。
        ResetCounters();
        var ctx2 = Ctx(pool, 4829);
        var gsc20 = Get(pool, "GSC20"); var sw22 = Get(pool, "SW22");
        var cA = PlaceReady(ctx2, 0, 2, gsc20); var cB = PlaceReady(ctx2, 0, 3, sw22);
        fired = -1;
        bool r1a = gsc20 != null && cA != null && RuleCore.StructuredGatedControlR3ExecuteKeywordProbeForTest(ctx2, cA, "ambush", null, out fired);
        int fa = fired; fired = -1;
        bool r1b = sw22 != null && cB != null && RuleCore.StructuredGatedControlR3ExecuteKeywordProbeForTest(ctx2, cB, "strike", null, out fired);
        Ok(!r1a && fa == 0 && !r1b && fired == 0 && R3Exec == 0 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && GtExec == 0 && OthersZero(),
           "NEG.R1Rows.GSC20_ambush_SW22_strike.notClaimedByR3.probeZero.zeroCounters",
           "GSC20=" + r1a + "/" + fa + " SW22=" + r1b + "/" + fired + " | " + Counters());
    }

    // ==================================================================
    //  REG：既有 owner 优先/仍工作
    // ==================================================================
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        // R1 ambush GSC20（abilityContext40 addTrait vanguard）仍由 R1 认领
        ResetCounters();
        var gsc20 = Get(pool, "GSC20");
        var ctx = Ctx(pool, 4860);
        var carrier = PlaceReady(ctx, 0, 2, gsc20);
        if (gsc20 == null || carrier == null) { Ok(false, "REG.GSC20.fixture", "null"); return; }
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "ambush", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        Ok(fired && GtExec == 1 && RuleCore.StructuredGatedTraitAppliedTargetsForTest == 1 && carrier.Has("vanguard") && R3Exec == 0 && R3Applied == 0 && CtrlExec == 0,
           "REG.GSC20.ambush670.stillOwnedByR1.vanguardApplied.R3zero", "fired=" + fired + " gtR1=" + GtExec + " vanguard=" + carrier.Has("vanguard") + " | " + Counters());

        // R1 strike SW22（abilityContext40 ta30 chosen huntMark+1）仍由 R1 认领
        ResetCounters();
        var sw22 = Get(pool, "SW22");
        var ctx2 = Ctx(pool, 4861);
        var carrier2 = PlaceReady(ctx2, 0, 2, sw22);
        var tgt = PlaceReady(ctx2, 1, 2, Body("T2_REG_SW22_ENEMY_TARGET", 2, 5, 20));
        if (sw22 == null || carrier2 == null || tgt == null) { Ok(false, "REG.SW22.fixture", "null"); return; }
        bool fired2 = RuleCore.FireTriggerAtForTest(ctx2, carrier2, "strike", 0, 2, tgt); RuleCore.PumpActionQueues(ctx2);
        Ok(fired2 && GtExec == 1 && RuleCore.StructuredGatedTraitAppliedTargetsForTest == 1 && KwRaw(tgt, "huntmark") == 1 && R3Exec == 0 && R3Applied == 0 && CtrlExec == 0,
           "REG.SW22.strike580.stillOwnedByR1.huntMark1.R3zero", "fired=" + fired2 + " gtR1=" + GtExec + " tgt{" + Stats(tgt) + "} | " + Counters());

        // W6 战术 GOF40 仍由 W6 认领（R2 wrapper 未命中 → R3 不认领 → SpecialBuff…→ W6）
        ResetCounters();
        var gof40 = Get(pool, "GOF40");
        var ctx3 = Ctx(pool, 4862); var ps3 = ctx3.Players[0];
        var fo = PlaceReady(ctx3, 1, 2, Body("T2_REG_GOF40_ENEMY", 3, 3, 6, 2));
        if (gof40 == null || fo == null) { Ok(false, "REG.GOF40.fixture", "null"); return; }
        var inst = ctx3.NewInstance(gof40); ps3.Hand.Add(inst);
        int code = RuleCore.PlayCard(ctx3, 0, 0, -1, null); RuleCore.PumpActionQueues(ctx3);
        Ok(code == RuleCodes.OK && CtrlExec == 1 && R3Exec == 0 && R3Unsup == 0 && R3Applied == 0 && GtExec == 0 && R2Exec == 0 && !BoardHas(ctx3, 1, fo) && !fo.IsAlive,
           "REG.GOF40.tactic.stillOwnedByW6.ctrlExec1.R3zero", "code=" + code + " ctl=" + CtrlExec + " foAlive=" + fo.IsAlive + " | " + Counters());
    }

    // ==================================================================
    //  DRIFT：内存改活 truth DTO（finally 还原原文）
    // ==================================================================
    static void DriftTactic(List<CardDef> pool, string original, string id, string what, Action<CardAbilitiesTruth.AbilityDto, CardAbilitiesTruth.LogicDto> mutate, int seed)
    {
        bool owns = true; bool claimed = false; int fired = -1; bool mutated = false;
        try
        {
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1)
            { Ok(false, "DRIFT." + id + ".mutate[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc.abilities[0], tc.abilities[0].logic[0]); mutated = true;
            ResetCounters();
            var card = Get(pool, id);
            owns = RuleCore.StructuredGatedControlR3OwnsTacticForTest(card);
            // 真实入口：形状不符 ⇒ wrapper 不认领（TryExecute 返 false）⇒ 落回既有正文链；R3 计数必须 0。
            var ctx = Ctx(pool, seed); var ps = ctx.Players[0];
            var chosen = PlaceReady(ctx, 1, 2, Body("T2_DRIFT_" + id + "_TARGET", 3, 3, 8));
            if (chosen != null) { chosen.Health = chosen.MaxHealth - 1; ps.Hand.Add(ctx.NewInstance(card)); }
            int code = chosen != null ? RuleCore.PlayCard(ctx, 0, 0, -1, chosen) : -99;
            RuleCore.PumpActionQueues(ctx);
            bool countersOk = R3Exec == 0 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && R3LastDeath == -1 && OthersZero();
            Ok(!owns && countersOk, "DRIFT." + id + ".mutate[" + what + "].notOwned.R3notExecuted.oldChain",
               "mutated=" + mutated + " owns=" + owns + " playCode=" + code + " | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT." + id + ".mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void DriftKeyword(List<CardDef> pool, string original, string id, string kw, string what, Action<CardAbilitiesTruth.AbilityDto, CardAbilitiesTruth.LogicDto> mutate, int seed)
    {
        bool owns = true; bool handles = false; bool fired = false; bool mutated = false;
        try
        {
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1)
            { Ok(false, "DRIFT." + id + ".mutate[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc.abilities[0], tc.abilities[0].logic[0]); mutated = true;
            ResetCounters();
            var card = Get(pool, id);
            owns = RuleCore.StructuredGatedControlR3OwnsKeywordForTest(card, kw);
            var ctx = Ctx(pool, seed);
            var carrier = PlaceReady(ctx, 0, 2, card);
            var foe = PlaceReady(ctx, 1, 2, Body("T2_DRIFT_" + id + "_FOE", 3, 3, 20));
            handles = carrier != null && RuleCore.StructuredGatedControlR3HandlesKeywordForTest(ctx, carrier, kw, null);
            try { fired = carrier != null && RuleCore.FireTriggerAtForTest(ctx, carrier, kw, 0, 2, null); RuleCore.PumpActionQueues(ctx); }
            catch (Exception e) { what += " [entry threw " + e.GetType().Name + "]"; }
            bool countersOk = R3Exec == 0 && R3Rej == 0 && R3Unsup == 0 && R3Applied == 0 && R3LastDeath == -1 && OthersZero();
            Ok(!owns && !handles && countersOk, "DRIFT." + id + ".mutate[" + what + "].notOwned.notHandled.R3Exec0.oldPath",
               "mutated=" + mutated + " owns=" + owns + " handles=" + handles + " fired=" + fired + " foe{" + Stats(foe) + "} | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT." + id + ".mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void DriftRestored(List<CardDef> pool, string original)
    {
        ResetCounters();
        var bl50 = Get(pool, "BL50"); var gsc25 = Get(pool, "GSC25"); var tl17 = Get(pool, "TL17");
        bool back = RuleCore.StructuredGatedControlR3OwnsTacticForTest(bl50)
            && RuleCore.StructuredGatedControlR3OwnsKeywordForTest(gsc25, "ambush") && RuleCore.StructuredGatedControlR3OwnsKeywordForTest(tl17, "strike");
        Ok(back && R3Exec == 0, "DRIFT.restored.all3Rows.ownedAgain", "back=" + back + " | " + Counters());

        // 还原后经真实入口再走一次 TL17（strike → 唯一未晕敌方随从被晕）
        var ctx = Ctx(pool, 4899); var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, tl17);
        var good = PlaceReady(ctx, 1, 2, Body("T2_DRIFT_RESTORED_TL17_MINION", 3, 3, 10));
        if (tl17 == null || carrier == null || good == null) { Ok(false, "DRIFT.restored.TL17.fixture", "null"); return; }
        os.Warlord.AddKeyword(KeywordTable.Stun, 1); os.Warlord.StunnedAtStartOfTurn = true;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, null); RuleCore.PumpActionQueues(ctx);
        Ok(fired && good.IsStunned && KwRaw(good, "stun") == 1 && OnlyR3(1, 1, -1),
           "DRIFT.restored.TL17.realEntry.handledAgainByR3.stunApplied", "fired=" + fired + " good{" + Stats(good) + "} | " + Counters());
    }
}
