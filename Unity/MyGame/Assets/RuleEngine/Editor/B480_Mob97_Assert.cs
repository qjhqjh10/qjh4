// B480_Mob97_Assert.cs — 会话 480 · B02「GOF97 Gargantuan Squiggoth · trigger300 Mob → ca10 固定 1 点全体敌方伤害」行为级断言（TAG [B480MOB97]）
//
// 覆盖：
//   · Core/StructuredAbility_Mob97.cs：自有白名单 1 行（仅 GOF97|normal|2|0 / abilities[2] trigger300 ca10 doDamage）：
//       整卡 canonical 快照（ab0 空占位 / ab1 Rally 两行 ca130 / ab2 Mob）+ 运行期 mob 行、36 格、abilityDamage 同时钉死。
//   真实入口：RuleCore.DeclareAttack（自然近战攻击宣言 → 攻击协程 → BroadcastWhen(Attack) → EffectResolver.FireMobOrRegimentOnSameSide →
//     MobEvent300Rules.CaptureUnitAttacked → FireTriggerAt(keyword "mob", mobEvent:) → structuredPilotOwned 判 HandlesKeyword → 入队 → PumpActionQueues →
//     FireTriggerDeferred → ExecuteStructuredPilotKeyword(keyword,mobEvent) → TryExecuteStructuredMob97Keyword → TruthAbilityGate.Evaluate →
//     ResolveMob97Targets（TargetCriteriaEval.Matches）→ Hurt(actingCard=carrier, deathType=UnitDeathType.Unknown, kind=Spell)）。
//   · 原版语义（详见 Core/StructuredAbility_Mob97.cs 头注；Editor 断言只钉本引擎可观察结果，**不是原版动态对拍**）：
//       trigger300 Mob = 同侧其他单位执行近战攻击后的旁观触发；thisCard=接收者 GOF97，actingCard=攻击者，targetCard=被宣告目标；
//       ca10 min=max=1 type0 vo0：整表一次固定值 1、不掷骰；目标 = GOF97 对面的在场督军 + 部队 + 残骸（includeRemnants=1），不含己方/待死；
//       逐目标 1 点，来源卡=GOF97 自己，死因 Unknown(0)。
// 正例：P0 盟友近战 → GOF97 旁观：敌方督军 30→29；敌方 5 个部队（含一个残骸 hp3→2、一个被攻击目标同时吃普攻 2+Mob 1）各恰掉 1；hp1 的敌方部队被 Mob 打死离场；
//       攻击者/GOF97/己方盟军/己方督军均不受伤。快照字段逐一核对（Receiver=GOF97、Acting=攻击者、Target=被宣告目标、触发刻血量=攻击前）。
//       P1 的 GOF97 由 P1 盟友（Active=1）近战触发 → 同样打 P0 全体敌方（含 P0 督军/残骸），验证按 carrier 所在方选敌。
// 边界：GOF97 自带额外 Mob 触发额度（ExtraTriggers["mob"]=1，等价 GOF68/645 的「再触发一次」）→ 第二次 DirectReentry 快照（Acting/Target=null）仍过同一闸，敌方每个再吃 1 点（共 2 次执行）。
//       残骸载体（Play(0) 要求非残骸）自然攻击不触发、闸判 Reject；直接走执行口时认领 Reject 并 0 效果。
// 负例：GOF97 自己攻击（原版攻击者分支 return，不发自己 Mob）→ 0；盟友远程攻击（只走 Regiment301）→ 0；
//       非白名单 Mob 卡（GOF9/GOF67/GOF70 及池内其它 Mob 卡）不被本 owner 认领，既有 owner 仍认领；fake 卡面字段漂移不认领；孤儿/缺输入 Handles=false。
// 回归：本 owner 计数全 0 之外，既有 B02 / Mob300 / Codex145 / T9 等结构化计数在正例中也不动（OthersZero）。
// 漂移：内存改 live truth DTO（每条 finally InstallFromJson(original) 还原）：30+ 项任一字段漂移 ⇒ owns=false/Handles=false/真实攻击后本 owner 计数全 0 且无本 owner 日志；还原后重新 owned 且真实近战再通。
// 口径：本代理只做文本/结构自检；**未运行 Unity / Editor / Player / 原版**。是否通过以主对话 Unity batchmode 实际日志为准。
// 独立运行：Unity -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B480_Mob97_Assert.Run -logFile <日志>
// 全绿预期（静态估算，未实跑）：[B480MOB97] TOTAL pass=107 fail=0 gap=0 (expectedDrift=46)
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B480_Mob97_Assert
{
    const string Tag = "[B480MOB97]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);
    static readonly string[] OwnedIds = { "GOF97" };

    const string CanonAb2 = "trigger=300";
    const string CanonLg2 = "chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10";
    const string CanonR0 = "chosenAbility=130;targetCriteria=targetsAffected=30";
    const string CanonR1 = "chosenAbility=130;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110";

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
    //  夹具（同 B479_Mob300_Assert / B480_Codex145_Assert 已实跑夹具）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Body(string id, int atk, int rng, int hp)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng);
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B480MOB_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B480MOB_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
            for (int i = 0; i < 24; i++)
                ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B480MOB_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
        }
        ctx.Active = 0;
        return ctx;
    }
    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }
    static UnitState PlaceOnly(CardDef card)
    {
        if (card == null) return null;
        var u = new UnitState(new CardInstance(card, 1), false);
        u.SetOwnerSeat(0);
        return u;
    }
    static int Hp(UnitState u) { return u == null ? -999 : u.Health; }
    static string Stats(UnitState u)
    {
        return u == null ? "null" : (u.Name + "[hp=" + u.Health + "/" + u.MaxHealth + " atk=" + u.Attack + " alive=" + u.IsAlive + " remnant=" + u.IsRemnant + " temp=" + u.TempBuffs.Count + "]");
    }
    static bool LogsContain(BattleContext ctx, string part)
    {
        if (ctx == null || ctx.Events == null) return false;
        for (int i = 0; i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(part, StringComparison.Ordinal) >= 0) return true;
        return false;
    }
    static int CountTriggerEvents(BattleContext ctx, UnitState receiver, string keyword)
    {
        if (ctx == null || receiver == null || ctx.Signals == null) return 0;
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.Trigger && string.Equals(e.Keyword, keyword, StringComparison.OrdinalIgnoreCase) && e.InstanceId == receiver.InstanceId) n++;
        }
        return n;
    }

    // ---- 计数器 ----
    static void ResetCounters()
    {
        RuleCore.ResetStructuredMob97ForTest();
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
        RuleCore.ResetStructuredMob300ForTest();
        RuleCore.ResetStructuredCodex145ForTest();
        RuleCore.ResetStructuredTriggerEffectInCardForTest();
        RuleCore.ResetHandAbilityCountersForTest();
    }
    static int XExec { get { return RuleCore.StructuredMob97ExecutionsForTest; } }
    static int XRej { get { return RuleCore.StructuredMob97RejectedForTest; } }
    static int XUnsup { get { return RuleCore.StructuredMob97UnsupportedForTest; } }
    static int XApplied { get { return RuleCore.StructuredMob97AppliedTargetsForTest; } }
    static MobEvent300Snapshot LastEv { get { return RuleCore.StructuredMob97LastEventForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static int VfxExec { get { return RuleCore.StructuredDoOnlyVfxExecutionsForTest; } }
    static int ActiveExec { get { return RuleCore.StructuredActiveDamageExecutionsForTest; } }
    static int MhbExec { get { return RuleCore.StructuredManaHandBuffExecutionsForTest; } }
    static int CtrlExec { get { return RuleCore.StructuredControlExecutionsForTest; } }
    static int GtExec { get { return RuleCore.StructuredGatedTraitExecutionsForTest; } }
    static int R2Exec { get { return RuleCore.StructuredGatedTraitR2ExecutionsForTest; } }
    static int Gcr3Exec { get { return RuleCore.StructuredGatedControlR3ExecutionsForTest; } }
    static int Uar3bExec { get { return RuleCore.StructuredUnitAttackR3bExecutionsForTest; } }
    static int M300Exec { get { return RuleCore.StructuredMob300ExecutionsForTest; } }
    static int CodexExec { get { return RuleCore.StructuredCodex145ExecutionsForTest; } }
    static int CodexTmpl { get { return RuleCore.StructuredCodex145TemplateTriggersForTest; } }
    static int TickExec { get { return RuleCore.StructuredTriggerEffectInCardExecutionsForTest; } }
    static int TickTmpl { get { return RuleCore.StructuredTriggerEffectInCardTemplateTriggersForTest; } }
    static bool OthersZero()
    {
        return PilotExec == 0 && DhExec == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && TgExec == 0 && TraitExec == 0 && VfxExec == 0
            && ActiveExec == 0 && MhbExec == 0 && CtrlExec == 0 && GtExec == 0 && R2Exec == 0 && Gcr3Exec == 0 && Uar3bExec == 0
            && M300Exec == 0 && CodexExec == 0 && CodexTmpl == 0 && TickExec == 0 && TickTmpl == 0;
    }
    static bool CountersExact(int exec, int rej, int unsup, int applied)
    {
        return XExec == exec && XRej == rej && XUnsup == unsup && XApplied == applied && OthersZero();
    }
    static string Counters()
    {
        return "mob97=" + XExec + "/" + XRej + "/" + XUnsup + "/" + XApplied + " othersZero=" + OthersZero()
            + " mob300=" + M300Exec + " codex145=" + CodexExec + "/" + CodexTmpl + " tick=" + TickExec + "/" + TickTmpl
            + " scb=" + ScbExec + " trait=" + TraitExec + " dh=" + DhExec + " pilot=" + PilotExec + " uar3b=" + Uar3bExec + " gcr3=" + Gcr3Exec;
    }

    // ==================================================================
    //  DATA：白名单 / 真卡 / truth canon / 运行期行·36 格·伤害列 / 非白名单负例
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var card = Get(pool, "GOF97");
        Ok(card != null && card.Name == "Gargantuan Squiggoth" && card.Cost == 10 && card.CardType == 0 && card.IsUnit,
           "DATA.card.GOF97.name.cost10.cardType0.unit", card == null ? "missing" : "name=" + card.Name + " cost=" + card.Cost + " cardType=" + card.CardType + " isUnit=" + card.IsUnit);
        var ids = RuleCore.StructuredMob97IdsForTest();
        Ok(RuleCore.StructuredMob97CountForTest == 1 && ids != null && ids.Length == 1 && ids[0] == "GOF97", "DATA.whitelist.exactly1.GOF97", "count=" + RuleCore.StructuredMob97CountForTest);
        var snaps = RuleCore.StructuredMob97SnapshotsForTest();
        Ok(snaps != null && snaps.Length == 1 && snaps[0] != null && snaps[0].CardId == "GOF97" && snaps[0].Name == "Gargantuan Squiggoth", "DATA.snapshot.one.GOF97", "n=" + (snaps == null ? -1 : snaps.Length));
        if (snaps == null || snaps.Length != 1 || snaps[0] == null) return;
        var s = snaps[0];
        Ok(s.Cost == 10 && s.CardType == 0 && s.MobAbilityIndex == 2 && s.MobLogicIndex == 0 && s.TriggerNumber == 300 && s.Ca == 10,
           "DATA.snapshot.GOF97.cost10.cardType0.ab2.lg0.trigger300.ca10", "ab=" + s.MobAbilityIndex + " lg=" + s.MobLogicIndex + " trig=" + s.TriggerNumber + " ca=" + s.Ca);
        Ok(s.MinDamage == 1 && s.MaxDamage == 1 && s.DamageType == 0 && s.ValueOptions == 0 && s.TargetsAffected == 10 && s.EnemyUnits == 1
           && s.IncludeHero == 1 && s.IncludeMinions == 1 && s.IncludeRemnants == 1,
           "DATA.snapshot.GOF97.mobShape.dmg1/1/type0/vo0.ta10.enemy.hero+minions+remnants", "dmg=" + s.MinDamage + "/" + s.MaxDamage + "/" + s.DamageType + "/" + s.ValueOptions + " ta=" + s.TargetsAffected);
        Ok(s.MobAbilityCanon == CanonAb2 && s.MobLogicCanon == CanonLg2 && s.RallyLogic0Canon == CanonR0 && s.RallyLogic1Canon == CanonR1,
           "DATA.snapshot.GOF97.canonStrings", "ab2=" + s.MobAbilityCanon + " lg2=" + s.MobLogicCanon);

        // ---- truth 三段 canonical + 字段复核
        var tc = CardAbilitiesTruth.Find("GOF97");
        bool truthOk = tc != null && tc.abilities != null && tc.abilities.Length == 3 && tc.cardType == 0;
        Ok(truthOk, "DATA.truth.GOF97.cardType0.abilities3", truthOk ? "" : "truth shape drift");
        if (truthOk)
        {
            var ab0 = tc.abilities[0];
            bool ab0ok = ab0 != null && ab0.trigger == 0 && ab0.triggerValue == 0 && ab0.priority == 0 && ab0.abilityContext == 0 && ab0.randomAbilityChoice == 0
                && (ab0.logic == null || ab0.logic.Length == 0)
                && RuleCore.TruthCriteriaAbsentForTest(ab0.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab0.targetCriteria)
                && RuleCore.TruthCriteriaAbsentForTest(ab0.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab0.multiCountCriteria);
            Ok(ab0ok, "DATA.truth.abilities[0].emptyPlaceholder.trigger0.priority0.noLogic.noCriteria");

            var ab1 = tc.abilities[1];
            bool ab1ok = ab1 != null && ab1.trigger == 0 && ab1.triggerValue == 0 && ab1.priority == 0 && ab1.abilityContext == 0 && ab1.randomAbilityChoice == 0
                && ab1.logic != null && ab1.logic.Length == 2 && ab1.logic[0] != null && ab1.logic[1] != null
                && ab1.logic[0].chosenAbility == 130 && ab1.logic[1].chosenAbility == 130
                && RuleCore.TruthCriteriaAbsentForTest(ab1.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab1.targetCriteria)
                && RuleCore.TruthCriteriaAbsentForTest(ab1.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab1.multiCountCriteria);
            Ok(ab1ok, "DATA.truth.abilities[1].rally.trigger0.twoLogic.ca130each", ab1ok ? "" : "rally shape drift");
            if (ab1ok)
            {
                string r0 = RuleCore.StructuredGatedTraitLogicCanonForTest(ab1.logic[0]), r1 = RuleCore.StructuredGatedTraitLogicCanonForTest(ab1.logic[1]);
                Ok(r0 == CanonR0, "DATA.canon.abilities[1].logic[0].ca130.ta30", "live=[" + (r0 ?? "null") + "]");
                Ok(r1 == CanonR1, "DATA.canon.abilities[1].logic[1].ca130.ta110.enemy.hero+minions+remnants", "live=[" + (r1 ?? "null") + "]");
            }
            var ab2 = tc.abilities[2];
            bool ab2ok = ab2 != null && ab2.trigger == 300 && ab2.triggerValue == 0 && ab2.priority == 0 && ab2.abilityContext == 0 && ab2.randomAbilityChoice == 0
                && ab2.logic != null && ab2.logic.Length == 1 && ab2.logic[0] != null && ab2.logic[0].chosenAbility == 10
                && RuleCore.TruthCriteriaAbsentForTest(ab2.actingCardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab2.targetCriteria)
                && RuleCore.TruthCriteriaAbsentForTest(ab2.boardCriteria) && RuleCore.TruthCriteriaAbsentForTest(ab2.multiCountCriteria);
            Ok(ab2ok, "DATA.truth.abilities[2].mob.trigger300.singleLogic.ca10.noAbilityLevelCriteria", ab2ok ? "" : "mob shape drift");
            if (ab2ok)
            {
                string g2 = RuleCore.StructuredGatedTraitGateCanonForTest(ab2), l2 = RuleCore.StructuredGatedTraitLogicCanonForTest(ab2.logic[0]);
                Ok(g2 == CanonAb2, "DATA.canon.abilities[2].ability", "live=[" + (g2 ?? "null") + "]");
                Ok(l2 == CanonLg2, "DATA.canon.abilities[2].logic[0]", "live=[" + (l2 ?? "null") + "]");
                var lg = ab2.logic[0]; var d = lg.damage; var cr = lg.targetCriteria;
                Ok(d != null && d.minDamage == 1 && d.maxDamage == 1 && d.damageType == 0 && d.valueOptions == 0, "DATA.truth.mob.damage.fixed1Normal.valueOptions0",
                   d == null ? "null" : "min=" + d.minDamage + " max=" + d.maxDamage + " type=" + d.damageType + " vo=" + d.valueOptions);
                Ok(cr != null && cr.targetsAffected == 10 && cr.enemyUnits == 1 && cr.friendlyUnits == 0 && cr.includeHero == 1 && cr.includeMinions == 1 && cr.includeRemnants == 1
                   && cr.maxTargets == 0 && cr.conditionsFilter == 0 && cr.excludeCondition == 0 && cr.selectFromChooseResolution == 0 && cr.includeSelf == 0,
                   "DATA.truth.mob.targetCriteria.ta10.enemyUnits.hero+minions+remnants.max0.cond0",
                   cr == null ? "null" : "ta=" + cr.targetsAffected + " en=" + cr.enemyUnits + " fr=" + cr.friendlyUnits + " h/m/r=" + cr.includeHero + "/" + cr.includeMinions + "/" + cr.includeRemnants + " max=" + cr.maxTargets);
            }
        }

        // ---- 运行期卡表（cards_engine 投影）与 truth 一致
        var rows = card != null ? card.TriggerAbilityRowsOf(300) : null;
        Ok(rows != null && rows.Length == 1 && rows[0] != null && rows[0].Ab == 2 && rows[0].Lg == 0 && rows[0].Trigger == 300 && rows[0].TriggerValue == 0 && rows[0].Ca == 10,
           "DATA.runtime.trigger300.row.ab2.lg0.ca10", rows == null ? "null" : "n=" + rows.Length);
        var rows0 = card != null ? card.TriggerAbilityRowsOf(0) : null;
        int rallyRows = 0, emptyRows = 0;
        if (rows0 != null) for (int i = 0; i < rows0.Length; i++) { if (rows0[i] == null) continue; if (rows0[i].Ca == 130) rallyRows++; if (rows0[i].Ca == -1) emptyRows++; }
        Ok(rows0 != null && rallyRows == 2, "DATA.runtime.trigger0.rallyTwoCa130RowsStillOnOldPath", "rows0=" + (rows0 == null ? "null" : rows0.Length.ToString()) + " ca130=" + rallyRows + " ca-1=" + emptyRows);
        var set = card != null ? card.AbilityTargetCriteriaAt(2, 0) : null;
        bool setOk = set != null && set.TargetsAffected == 10 && set.EnemyUnits == 1 && set.FriendlyUnits == 0 && set.IncludeHero == 1 && set.IncludeMinions == 1 && set.IncludeRemnants == 1
            && set.IncludeSelf == 0 && set.IncludeSpells == 0 && set.IncludeWhispers == 0 && set.IncludeWeapons == 0 && set.IncludeHeroParts == 0
            && set.ExcludeNotSelf == 0 && set.ExcludeSimilarCards == 0 && set.ExcludeTargetted == 0 && set.ExcludeFriendlyHero == 0 && set.ExcludeEnemyHero == 0
            && set.MaxTargets == 0 && set.TargetSelectMethod == 0 && set.SelectFromChooseResolution == 0
            && set.ChosenArmy == 0 && set.ArmyFilter == 0 && set.KeywordFilter == 0 && set.TraitsFilter == 0 && set.ExcludeRace == 0 && set.ExcludeTrait == 0 && set.SpellType == 0
            && set.AttackFilter == 0 && set.AttackFilterOption == 0 && set.CurrentHealthFilter == 0 && set.CurrentHealthFilterOption == 0
            && set.ManaCostFilter == 0 && set.ManaCostFilterOption == 0 && set.RarityFilter == 0 && set.RarityFilterOption == 0;
        Ok(setOk, "DATA.runtime.abilityTargetCriteria(2,0).ta10.enemy.hero+minions+remnants.restZero",
           set == null ? "null" : "ta=" + set.TargetsAffected + " en=" + set.EnemyUnits + " fr=" + set.FriendlyUnits + " h/m/r=" + set.IncludeHero + "/" + set.IncludeMinions + "/" + set.IncludeRemnants + " max=" + set.MaxTargets + " pick=" + set.TargetSelectMethod);
        var cond = card != null ? card.AbilityTargetConditionAt(2, 0) : null;
        Ok(cond == null || (cond.Condition == 0 && !cond.Exclude), "DATA.runtime.abilityTargetCondition(2,0).none", cond == null ? "null" : "cond=" + cond.Condition + " ex=" + cond.Exclude);
        var rd = card != null ? card.AbilityDamageAt(2, 0) : null;
        Ok(rd != null && rd.Min == 1 && rd.Max == 1 && rd.Type == 0 && rd.ValueOptions == 0, "DATA.runtime.abilityDamage(2,0).min1.max1.type0.vo0", rd == null ? "null" : rd.Min + "/" + rd.Max + "/" + rd.Type + "/" + rd.ValueOptions);

        // ---- 所有权：只 GOF97 × mob
        Ok(card != null && RuleCore.StructuredMob97OwnsKeywordForTest(card, "mob"), "DATA.owns.GOF97.mob");
        Ok(card != null && !RuleCore.StructuredMob97OwnsKeywordForTest(card, "rally") && !RuleCore.StructuredMob97OwnsKeywordForTest(card, "stomp") && !RuleCore.StructuredMob97OwnsKeywordForTest(card, "mobx") && !RuleCore.StructuredMob97OwnsKeywordForTest(card, "regiment") && !RuleCore.StructuredMob97OwnsKeywordForTest(card, "codex"),
           "DATA.owns.GOF97.otherKeywordsRejected.rallyStompRemainOldPath");
        var g9 = Get(pool, "GOF9"); var g67 = Get(pool, "GOF67"); var g70 = Get(pool, "GOF70"); var um82 = Get(pool, "UM82");
        Ok(g9 != null && !RuleCore.StructuredMob97OwnsKeywordForTest(g9, "mob") && RuleCore.StructuredDamageHealOwnsKeywordForTest(g9, "mob"), "DATA.existing.GOF9.stillB02.notStolen");
        Ok(g67 != null && !RuleCore.StructuredMob97OwnsKeywordForTest(g67, "mob") && RuleCore.StructuredMob300OwnsKeywordForTest(g67, "mob"), "DATA.existing.GOF67.stillMob300.notStolen");
        Ok(g70 != null && !RuleCore.StructuredMob97OwnsKeywordForTest(g70, "mob") && RuleCore.StructuredMob300OwnsKeywordForTest(g70, "mob"), "DATA.existing.GOF70.stillMob300.notStolen");
        Ok(um82 != null && !RuleCore.StructuredMob97OwnsKeywordForTest(um82, "codex") && RuleCore.StructuredCodex145OwnsKeywordForTest(um82, "codex"), "DATA.existing.UM82.stillCodex145.notStolen");
        int claimedByUs = 0; string hit = "";
        foreach (var c in pool)
        {
            if (c == null || c.Id == "GOF97") continue;
            if (RuleCore.StructuredMob97OwnsKeywordForTest(c, "mob")) { claimedByUs++; hit += c.Id + ","; }
        }
        Ok(claimedByUs == 0, "DATA.negative.nonWhitelist.noOtherPoolCardOwnedByMob97", "hit=" + hit);

        // ---- fake 运行期卡面漂移 ⇒ 不认领
        var fakeCost = new CardDef("GOF97", "Gargantuan Squiggoth", "unit", "", "epic", "Goff", 99, 10, 13, 7);
        Ok(!RuleCore.StructuredMob97OwnsKeywordForTest(fakeCost, "mob"), "DATA.negative.drift.cost99.notClaimed");
        var fakeName = new CardDef("GOF97", "Not Gargantuan Squiggoth", "unit", "", "epic", "Goff", 10, 10, 13, 7);
        Ok(!RuleCore.StructuredMob97OwnsKeywordForTest(fakeName, "mob"), "DATA.negative.drift.wrongName.notClaimed");
        var fakeType = new CardDef("GOF97", "Gargantuan Squiggoth", "tactic", "", "epic", "Goff", 10, 10, 13, 7);
        Ok(!RuleCore.StructuredMob97OwnsKeywordForTest(fakeType, "mob"), "DATA.negative.drift.notUnit.notClaimed");
        var fakeHero = new CardDef("GOF97", "Gargantuan Squiggoth", "hero", "", "epic", "Goff", 10, 10, 13, 7);
        Ok(!RuleCore.StructuredMob97OwnsKeywordForTest(fakeHero, "mob"), "DATA.negative.drift.hero.notClaimed");
        Ok(XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0 && LastEv == null, "DATA.readonlyChecks.noCounter.noEvent", Counters());
    }

    // ==================================================================
    //  POS（主）：P0 盟友近战 → GOF97 旁观 → 全体敌方（督军/部队/残骸）各恰 1 点，己方 0 受伤
    // ==================================================================
    static void PosMainP0AllyMelee(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        var ctx = Ctx(pool, 5101); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 3, card);
        var attacker = PlaceReady(ctx, 0, 8, Body("MOB97_ATK", 2, 0, 20));
        var ownAlly = PlaceReady(ctx, 0, 5, Body("MOB97_OWN_ALLY", 1, 1, 6));
        var eB = PlaceReady(ctx, 1, 1, Body("MOB97_E_LETHAL", 0, 0, 1));
        var eA = PlaceReady(ctx, 1, 2, Body("MOB97_E_A", 0, 0, 4));
        var eRem = PlaceReady(ctx, 1, 5, Body("MOB97_E_REMNANT", 0, 0, 3));
        var eC = PlaceReady(ctx, 1, 6, Body("MOB97_E_TARGET", 0, 0, 10));
        var eD = PlaceReady(ctx, 1, 7, Body("MOB97_E_D", 0, 0, 2));
        if (card == null || carrier == null || attacker == null || ownAlly == null || eB == null || eA == null || eRem == null || eC == null || eD == null)
        { Ok(false, "POS.main.fixture", "null card/unit"); return; }
        eRem.IsRemnant = true;
        int a0 = eA.Health, b0 = eB.Health, rem0 = eRem.Health, c0 = eC.Health, d0 = eD.Health;
        int w0 = ps.Warlord.Health, w1 = os.Warlord.Health, ownA0 = ownAlly.Health, atk0 = attacker.Health, car0 = carrier.Health;

        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 6, false); RuleCore.PumpActionQueues(ctx);

        bool targetOk = rc == RuleCodes.OK && eC.IsAlive && eC.Health == c0 - 2 - 1;
        Ok(targetOk, "POS.main.realDeclareAttack.ok.targetMinionTakesMelee2+PureMob1=3", "rc=" + rc + " target{" + Stats(eC) + "} base=" + c0 + " attackerAtk=" + attacker.Attack);
        bool others = eA.IsAlive && eA.Health == a0 - 1 && eD.IsAlive && eD.Health == d0 - 1 && eRem.IsAlive && eRem.IsRemnant && eRem.Health == rem0 - 1;
        Ok(others, "POS.main.allOtherEnemyMinionsTakeExactly1.remnantIncluded(includeRemnants1)",
           "eA " + a0 + "->" + eA.Health + " eD " + d0 + "->" + eD.Health + " rem " + rem0 + "->" + eRem.Health + " remnant=" + eRem.IsRemnant);
        bool lethal = !eB.IsAlive && eB.Health <= 0 && ctx.Players[1].Board[1] != eB;
        Ok(lethal, "POS.main.enemyMinionHp1KilledByMob.removedFromBoard", "eB{" + Stats(eB) + "} slotNow=" + (ctx.Players[1].Board[1] == null ? "null" : ctx.Players[1].Board[1].Name));
        bool heroAndOwn = os.Warlord.Health == w1 - 1 && os.Warlord.IsAlive && ps.Warlord.Health == w0 && ownAlly.Health == ownA0 && attacker.Health == atk0 && carrier.Health == car0 && carrier.IsAlive;
        Ok(heroAndOwn, "POS.main.enemyWarlordIncluded(-1).ownWarlord/attacker/carrier/allyUntouched",
           "enemyW=" + w1 + "->" + os.Warlord.Health + " ownW=" + ps.Warlord.Health + "/base" + w0 + " ally=" + ownAlly.Health + " atk=" + attacker.Health + " carrier=" + carrier.Health);
        bool count = CountersExact(1, 0, 0, 6) && CountTriggerEvents(ctx, carrier, "mob") == 1 && LogsContain(ctx, "结构化Mob97·GOF97·mob");
        Ok(count, "POS.main.singleOwner.executions1.applied6.mobTriggerSignal1.otherOwnersZero.noDoubleRun", Counters());
        var ev = LastEv;
        bool snap = ev != null && ev.Origin == MobEvent300Origin.UnitAttackedBroadcast && ev.AttackType == 1 && ev.IsNaturalMeleeBroadcast
            && ReferenceEquals(ev.Receiver, carrier) && ev.ReceiverSeat == 0 && ev.ReceiverSlot == 3 && ev.ReceiverHealthAtTrigger == car0
            && ReferenceEquals(ev.ActingCard, attacker) && ev.ActingSide == 0 && ReferenceEquals(ev.TargetCard, eC) && ev.TargetSide == 1 && ev.TargetHealthAtTrigger == c0
            && ev.AttackerHealthAtTrigger == 20 && ev.ExtraTriggerDepth == 0 && ev.ActivePlayer == 0 && !ev.ReceiverIsAttacker && ev.IsSameSideAsAttacker;
        Ok(snap, "POS.main.snapshot.unitAttackedBroadcast.receiver=GOF97.slot3.acting=attacker.target=declaredTarget.targetHpAtTrigger=beforeDamage", "ev=" + (ev == null ? "null" : ev.ToString()));
        if (targetOk && others && lethal && heroAndOwn && count && snap) Covered.Add("GOF97");
    }

    // ==================================================================
    //  POS（对称）：P1 的 GOF97 被 P1 盟友近战触发 → 打的是 P0 全体敌方（按 carrier 所在方选敌）
    // ==================================================================
    static void PosSeat1Symmetric(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        var ctx = Ctx(pool, 5110); var ps = ctx.Players[0]; var os = ctx.Players[1];
        ctx.Active = 1;
        var attacker = PlaceReady(ctx, 1, 8, Body("MOB97_S1_ATK", 2, 0, 20));
        var carrier = PlaceReady(ctx, 1, 3, card);
        var ownAlly = PlaceReady(ctx, 1, 5, Body("MOB97_S1_OWNALLY", 1, 1, 6));
        var eA = PlaceReady(ctx, 0, 1, Body("MOB97_S1_A", 0, 0, 4));
        var eRem = PlaceReady(ctx, 0, 2, Body("MOB97_S1_REM", 0, 0, 3));
        var eC = PlaceReady(ctx, 0, 6, Body("MOB97_S1_TARGET", 0, 0, 10));
        if (card == null || attacker == null || carrier == null || ownAlly == null || eA == null || eRem == null || eC == null)
        { Ok(false, "POS.seat1.fixture", "null card/unit"); return; }
        eRem.IsRemnant = true;
        int a0 = eA.Health, rem0 = eRem.Health, c0 = eC.Health, w0 = ps.Warlord.Health, w1 = os.Warlord.Health, ownA0 = ownAlly.Health, car0 = carrier.Health, atk0 = attacker.Health;
        int rc = RuleCore.DeclareAttack(ctx, 1, 8, 0, 6, false); RuleCore.PumpActionQueues(ctx);
        bool dmg = rc == RuleCodes.OK && eC.IsAlive && eC.Health == c0 - 2 - 1 && eA.IsAlive && eA.Health == a0 - 1 && eRem.IsAlive && eRem.IsRemnant && eRem.Health == rem0 - 1
            && ps.Warlord.Health == w0 - 1 && ps.Warlord.IsAlive;
        Ok(dmg, "POS.seat1.P1carrierTargetsP0.allEnemiesMinus1inclP0Warlord+remnant.attackedTargetMinus3",
           "rc=" + rc + " eC=" + eC.Health + "/base" + c0 + " eA=" + eA.Health + "/base" + a0 + " rem=" + eRem.Health + "/base" + rem0 + " P0W=" + ps.Warlord.Health + "/base" + w0);
        bool own = os.Warlord.Health == w1 && ownAlly.Health == ownA0 && carrier.Health == car0 && attacker.Health == atk0;
        bool count = CountersExact(1, 0, 0, 4) && CountTriggerEvents(ctx, carrier, "mob") == 1 && LogsContain(ctx, "结构化Mob97·GOF97·mob");
        Ok(own && count, "POS.seat1.ownSideUntouched.counters.exec1.applied4(P0minions3+warlord).othersZero", "own{" + Stats(ownAlly) + "} carrier{" + Stats(carrier) + "} | " + Counters());
        var ev = LastEv;
        bool snap = ev != null && ev.Origin == MobEvent300Origin.UnitAttackedBroadcast && ev.AttackType == 1 && ReferenceEquals(ev.Receiver, carrier) && ev.ReceiverSeat == 1 && ev.ReceiverSlot == 3
            && ReferenceEquals(ev.ActingCard, attacker) && ev.ActingSide == 1 && ReferenceEquals(ev.TargetCard, eC) && ev.TargetSide == 0 && ev.ActivePlayer == 1 && ev.TargetHealthAtTrigger == c0;
        Ok(snap, "POS.seat1.snapshot.receiverSeat1.actingSide1.targetSide0.activePlayer1", "ev=" + (ev == null ? "null" : ev.ToString()));
    }

    // ==================================================================
    //  EDGE：额外 Mob 触发额度（GOF68/645「再触发一次」）→ DirectReentry 无上下文重入，仍走同一闸/载荷
    // ==================================================================
    static void EdgeExtraMobTriggerReentry(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        var ctx = Ctx(pool, 5120); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 8, Body("MOB97_EXTRA_ATK", 3, 0, 20));
        var carrier = PlaceReady(ctx, 0, 3, card);
        var eA = PlaceReady(ctx, 1, 1, Body("MOB97_EXTRA_A", 0, 0, 6));
        var eC = PlaceReady(ctx, 1, 6, Body("MOB97_EXTRA_TARGET", 0, 0, 10));
        if (card == null || attacker == null || carrier == null || eA == null || eC == null) { Ok(false, "EDGE.extra.fixture", "null"); return; }
        int a0 = eA.Health, c0 = eC.Health, w1 = os.Warlord.Health, ownW = ps.Warlord.Health, car0 = carrier.Health, atk0 = attacker.Health;
        carrier.ExtraTriggers[KeywordTable.Mob] = 1;   // 夹具：等价 GOF68 监听者在本拍挂上的「Mob 再触发一次」额度（同 B479 EdgeGof70）
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 6, false); RuleCore.PumpActionQueues(ctx);
        var ev = LastEv;
        bool dmg = rc == RuleCodes.OK && eA.IsAlive && eA.Health == a0 - 2 && eC.IsAlive && eC.Health == c0 - 3 - 2 && os.Warlord.Health == w1 - 2;
        bool own = ownW == ps.Warlord.Health && attacker.Health == atk0 && carrier.Health == car0;
        bool count = CountersExact(2, 0, 0, 6) && CountTriggerEvents(ctx, carrier, "mob") == 2 && carrier.ExtraTriggers.Count == 0 && LogsContain(ctx, "结构化Mob97·GOF97·mob");
        Ok(dmg && own && count, "EDGE.extraMobQuota.naturalBroadcastThenDirectReentry.enemyEachTakes2(hero+minions).exec2.applied6.quotaConsumed",
           "rc=" + rc + " eA " + a0 + "->" + eA.Health + " eC " + c0 + "->" + eC.Health + " enemyW " + w1 + "->" + os.Warlord.Health + " | " + Counters());
        bool snap = ev != null && ev.Origin == MobEvent300Origin.DirectReentry && ev.AttackType == 0 && ev.ActingCard == null && ev.TargetCard == null
            && ReferenceEquals(ev.Receiver, carrier) && ev.ReceiverSeat == 0 && ev.ReceiverSlot == 3 && ev.AttackerHealthAtTrigger == -1 && ev.TargetHealthAtTrigger == -1;
        Ok(snap, "EDGE.extraMobQuota.lastSnapshot.directReentry.actingNull.targetNull.receiverGOF97", "ev=" + (ev == null ? "null" : ev.ToString()));
    }

    // ==================================================================
    //  EDGE：残骸载体 —— 原版 Play(0) 要求非残骸；自然攻击不触发（入队闸/语义闸同向），直接走执行口时认领 Reject 并 0 效果
    // ==================================================================
    static void EdgeRemnantCarrierGateReject(List<CardDef> pool)
    {
        // ① 自然攻击：GOF97 被标为残骸(T+0x65!=0) ⇒ 即使有 mob 关键词也不触发（原版 CanTriggerAbility→IsRightContext Play0 假）
        ResetCounters();
        var card = Get(pool, "GOF97");
        var ctx = Ctx(pool, 5130); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 8, Body("MOB97_REM_ATK", 2, 0, 20));
        var carrier = PlaceReady(ctx, 0, 3, card);
        var eA = PlaceReady(ctx, 1, 1, Body("MOB97_REM_A", 0, 0, 5));
        var eC = PlaceReady(ctx, 1, 6, Body("MOB97_REM_TARGET", 0, 0, 10));
        if (card == null || attacker == null || carrier == null || eA == null || eC == null) { Ok(false, "EDGE.remnant.fixture", "null"); return; }
        carrier.IsRemnant = true;
        int a0 = eA.Health, c0 = eC.Health, w1 = os.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 6, false); RuleCore.PumpActionQueues(ctx);
        bool untouched = eA.IsAlive && eA.Health == a0 && os.Warlord.Health == w1 && eC.IsAlive && eC.Health == c0 - 2;
        bool zero = rc == RuleCodes.OK && XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0 && LastEv == null && OthersZero() && !LogsContain(ctx, "结构化Mob97·");
        Ok(untouched && zero, "EDGE.remnantCarrier.naturalAttack.noMobDamage.otherEnemiesUntouched.ownerCounters0", "rc=" + rc + " eA=" + eA.Health + " eC=" + eC.Health + "/base" + c0 + " enemyW=" + os.Warlord.Health + " | " + Counters());

        // ② 直接走本 owner 闸/执行口（不经入队闸）：三态必须 = Reject 且可判定 ⇒ Handles=true、执行口认领并 0 效果、旧路不补跑
        ResetCounters();
        var ctx2 = Ctx(pool, 5131);
        var carrier2 = PlaceReady(ctx2, 0, 3, card);
        if (carrier2 == null) { Ok(false, "EDGE.remnant.gate.fixture", "null"); return; }
        carrier2.IsRemnant = true;
        var g = RuleCore.StructuredMob97EvaluateKeywordForTest(ctx2, carrier2, "mob", null);
        Ok(g != null && g.Decidable && g.Verdict == GateVerdict.Reject, "EDGE.remnantCarrier.gate.truthAbilityGate.reject.decidable(context0.remnantFalse)", g == null ? "null" : g.ToString());
        bool handles = RuleCore.StructuredMob97HandlesKeywordForTest(ctx2, carrier2, "mob", null);
        Ok(handles, "EDGE.remnantCarrier.handlesTrue.decidableRejectOwnedSoOldPathMustNotRun", "handles=" + handles);
        int fired = -1;
        bool claimed = RuleCore.StructuredMob97TryExecuteKeywordForTest(ctx2, carrier2, "mob", null, out fired);
        bool claimedOk = claimed && fired == 0 && CountersExact(1, 1, 0, 0) && LastEv != null && LogsContain(ctx2, "结构化Mob97·GOF97·mob：ability 闸拒绝");
        Ok(claimedOk, "EDGE.remnantCarrier.directExecute.claimedReject.fired0.exec1.rej1.applied0.noDamage", "claimed=" + claimed + " fired=" + fired + " | " + Counters());
    }

    // ==================================================================
    //  NEG：GOF97 自己近战攻击 → 原版接收者==攻击者那一支 return，不触发自己的 Mob
    // ==================================================================
    static void NegGof97SelfAttacks(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        var ctx = Ctx(pool, 5140); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ownAlly = PlaceReady(ctx, 0, 3, Body("MOB97_SELF_ALLY", 1, 1, 6));
        var target = PlaceReady(ctx, 1, 2, Body("MOB97_SELF_ENEMY", 0, 0, 30));
        var far = PlaceReady(ctx, 1, 7, Body("MOB97_SELF_FAR", 0, 0, 5));
        if (card == null || carrier == null || ownAlly == null || target == null || far == null) { Ok(false, "NEG.self.fixture", "null"); return; }
        int hpT0 = target.Health, far0 = far.Health, w0 = ps.Warlord.Health, w1 = os.Warlord.Health, cA0 = carrier.Attack, farW = far.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        // target 只吃 GOF97 的近战 10（若 Mob 也响，远在 7 号格的 far 或敌方督军会掉血）
        bool ok = rc == RuleCodes.OK && target.IsAlive && target.Health == hpT0 - cA0 && far.IsAlive && far.Health == farW && os.Warlord.Health == w1 && ps.Warlord.Health == w0
            && XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0 && LastEv == null && OthersZero() && !LogsContain(ctx, "结构化Mob97·");
        Ok(ok, "NEG.GOF97.selfIsAttacker.ownMobNeverTriggered.farEnemyAndEnemyWarlordUntouched.ownerCounters0",
           "rc=" + rc + " target=" + hpT0 + "->" + target.Health + " (atk=" + cA0 + ") far=" + far.Health + " enemyW=" + os.Warlord.Health + " ownW=" + ps.Warlord.Health + " | " + Counters());
    }

    // ==================================================================
    //  NEG：盟友远程攻击（ranged=true）→ 旁观者只进 301 Regiment；GOF97 的 Mob 不响
    // ==================================================================
    static void NegAllyRangedAttack(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        var ctx = Ctx(pool, 5141); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 8, Body("MOB97_RNG_ATK", 1, 5, 20));
        var carrier = PlaceReady(ctx, 0, 3, card);
        var target = PlaceReady(ctx, 1, 6, Body("MOB97_RNG_TARGET", 0, 0, 30));
        var bystander = PlaceReady(ctx, 1, 1, Body("MOB97_RNG_BYST", 0, 0, 5));
        if (card == null || attacker == null || carrier == null || target == null || bystander == null) { Ok(false, "NEG.ranged.fixture", "null"); return; }
        int hpT0 = target.Health, by0 = bystander.Health, w1 = os.Warlord.Health, car0 = carrier.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 6, true); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK && target.IsAlive && target.Health == hpT0 - 5 && bystander.IsAlive && bystander.Health == by0 && os.Warlord.Health == w1 && carrier.Health == car0
            && XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0 && LastEv == null && OthersZero() && !LogsContain(ctx, "结构化Mob97·");
        Ok(ok, "NEG.allyRangedAttack.bystanderGOF97.mobNotTriggered(onlyRegiment301).targetTakes5Only.ownerCounters0",
           "rc=" + rc + " target=" + hpT0 + "->" + target.Health + " bystander=" + bystander.Health + " enemyW=" + os.Warlord.Health + " | " + Counters());
    }

    // ==================================================================
    //  NEG：孤儿 / 缺输入 / 错卡关键词 → 不认领（交回旧路），不触计数
    // ==================================================================
    static void NegOrphanAndMissingInputs(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        var orphan = PlaceOnly(card);   // 不在棋盘、OwnerSeat=0 ⇒ slot=-1
        var gNull = RuleCore.StructuredMob97EvaluateKeywordForTest(null, orphan, "mob", null);
        Ok(gNull == null, "NEG.orphan.nullCtx.evaluateReturnsNull.notOwned", "g=" + (gNull == null ? "null" : gNull.ToString()));
        var ctx = Ctx(pool, 5150);
        var orphan2 = new UnitState(ctx.NewInstance(card), false);   // 无 OwnerSeat、不在棋盘
        bool handles2 = RuleCore.StructuredMob97HandlesKeywordForTest(ctx, orphan2, "mob", null);
        bool owns = card != null && RuleCore.StructuredMob97OwnsKeywordForTest(card, "mob");
        Ok(!handles2 && owns && XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0, "NEG.orphan.ownerless.offBoard.handlesFalse.oldPathFallback.shapeStillOwned", "handles=" + handles2 + " owns=" + owns + " | " + Counters());
        var ctx2 = Ctx(pool, 5151);
        var inPlay = PlaceReady(ctx2, 0, 2, card);
        if (inPlay == null) { Ok(false, "NEG.orphan.inPlay.fixture", "null"); return; }
        bool badArgs = !RuleCore.StructuredMob97HandlesKeywordForTest(ctx2, null, "mob", null)
            && !RuleCore.StructuredMob97HandlesKeywordForTest(ctx2, inPlay, "rally", null)
            && !RuleCore.StructuredMob97HandlesKeywordForTest(ctx2, inPlay, "stomp", null)
            && !RuleCore.StructuredMob97HandlesKeywordForTest(ctx2, inPlay, "mobx", null)
            && RuleCore.StructuredMob97EvaluateKeywordForTest(ctx2, inPlay, "rally", null) == null;
        Ok(badArgs && XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0, "NEG.handles.nullCarrier/wrongKeyword => false.zeroCounters", "badArgs=" + badArgs + " | " + Counters());
        var gPass = RuleCore.StructuredMob97EvaluateKeywordForTest(ctx2, inPlay, "mob", null);   // 无快照 ⇒ DirectReentry，仅评估不执行
        var gWrongSnap = RuleCore.StructuredMob97EvaluateKeywordForTest(ctx2, inPlay, "mob", MobEvent300Rules.CaptureDirectReentry(ctx2, inPlay, 0, 2));
        Ok(gPass != null && gPass.Decidable && gPass.Verdict == GateVerdict.Pass && gWrongSnap != null && gWrongSnap.Verdict == GateVerdict.Pass
           && XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0 && LastEv == null,
           "NEG.evaluateOnLiveCarrier.pass.readonly(noExec.noCounters)", gPass == null ? "null" : gPass.ToString());
    }

    // ==================================================================
    //  DRIFT：内存改 live truth DTO（finally InstallFromJson(original) 还原）⇒ 本 owner 不认领；真实攻击后本 owner 计数全 0、无本 owner 日志、不抛异常
    // ==================================================================
    static void DriftAttack(List<CardDef> pool, string original, string what, Action<CardAbilitiesTruth.CardDto> mutate, int seed)
    {
        bool owns = true; bool handles = false; bool mutated = false; bool clean = true; int rc = -99; bool zero = false; bool noLog = false;
        try
        {
            var tc = CardAbilitiesTruth.Find("GOF97");
            if (tc == null || tc.abilities == null || tc.abilities.Length != 3 || tc.abilities[2] == null || tc.abilities[2].logic == null || tc.abilities[2].logic.Length != 1 || tc.abilities[2].logic[0] == null)
            { Ok(false, "DRIFT.GOF97.mutate[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc); mutated = true;
            ResetCounters();
            var card = Get(pool, "GOF97");
            owns = RuleCore.StructuredMob97OwnsKeywordForTest(card, "mob");
            var ctx = Ctx(pool, seed);
            var attacker = PlaceReady(ctx, 0, 8, Body("MOB97_DRIFT_ATK", 3, 0, 20));
            var carrier = PlaceReady(ctx, 0, 3, card);
            var foeA = PlaceReady(ctx, 1, 2, Body("MOB97_DRIFT_FOE_A", 0, 0, 6));
            var foeB = PlaceReady(ctx, 1, 6, Body("MOB97_DRIFT_FOE_B", 0, 0, 30));
            var probe = attacker != null && carrier != null && foeB != null
                ? MobEvent300Rules.CaptureUnitAttacked(ctx, carrier, 0, 3, attacker, foeB, 1) : null;
            handles = carrier != null && RuleCore.StructuredMob97HandlesKeywordForTest(ctx, carrier, "mob", probe);
            try { if (attacker != null && carrier != null && foeB != null) { rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 6, false); RuleCore.PumpActionQueues(ctx); } }
            catch (Exception e) { clean = false; what += " [entry threw " + e.GetType().Name + "]"; }
            zero = XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0 && LastEv == null && OthersZero();
            noLog = !LogsContain(ctx, "结构化Mob97·");
            Ok(mutated && !owns && !handles && zero && noLog && clean, "DRIFT.GOF97.mutate[" + what + "].notOwned.notHandled.mob97Counters0.noMob97Log.fallsBackToOldPath",
               "owns=" + owns + " handles=" + handles + " attackRc=" + rc + " clean=" + clean + " | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT.GOF97.mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void DriftRestored(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        bool back = RuleCore.StructuredMob97OwnsKeywordForTest(card, "mob");
        Ok(back && XExec == 0 && XRej == 0 && XUnsup == 0 && XApplied == 0 && LastEv == null, "DRIFT.restored.GOF97.ownedAgain.noCountersYet", "back=" + back + " | " + Counters());
        var ctx = Ctx(pool, 5199); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 8, Body("MOB97_REST_ATK", 2, 0, 20));
        var carrier = PlaceReady(ctx, 0, 3, card);
        var eA = PlaceReady(ctx, 1, 2, Body("MOB97_REST_A", 0, 0, 4));
        var eRem = PlaceReady(ctx, 1, 5, Body("MOB97_REST_REM", 0, 0, 3));
        if (attacker == null || carrier == null || eA == null || eRem == null) { Ok(false, "DRIFT.restored.fixture", "null"); return; }
        eRem.IsRemnant = true;
        int a0 = eA.Health, rem0 = eRem.Health, w1 = os.Warlord.Health, ownW = ps.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK && eA.IsAlive && eA.Health == a0 - 3 /* 主对话订正(480 run2)：eA 是被宣告攻击目标，吃攻击者 atk2 主伤害 + Mob1 = -3；残骸/敌督军各 -1；旧期望 a0-1 漏算主伤害，产品 mob97=1/applied3/eA4->1 正确 */ && eRem.IsAlive && eRem.Health == rem0 - 1 && os.Warlord.Health == w1 - 1 && ps.Warlord.Health == ownW
            && CountersExact(1, 0, 0, 3) && LogsContain(ctx, "结构化Mob97·GOF97·mob");
        Ok(ok, "DRIFT.restored.realMeleeAttack.ownerFiresOnce.attackedTargetMain2+Mob1=3.otherRemnant+warlordEach-1", "rc=" + rc + " eA=" + a0 + "->" + eA.Health + " rem=" + rem0 + "->" + eRem.Health + " enemyW=" + w1 + "->" + os.Warlord.Health + " | " + Counters());
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear();
        string originalTruth = null;
        int expectedDrift = 0;
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            Ok(!string.IsNullOrEmpty(originalTruth), "host.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth)) return;
            ResetCounters();

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { PosMainP0AllyMelee(pool); }, "POS_MAIN");
            Try(delegate { PosSeat1Symmetric(pool); }, "POS_SEAT1");
            Try(delegate { EdgeExtraMobTriggerReentry(pool); }, "EDGE_EXTRA");
            Try(delegate { EdgeRemnantCarrierGateReject(pool); }, "EDGE_REMNANT_CARRIER");
            Try(delegate { NegGof97SelfAttacks(pool); }, "NEG_SELF");
            Try(delegate { NegAllyRangedAttack(pool); }, "NEG_RANGED");
            Try(delegate { NegOrphanAndMissingInputs(pool); }, "NEG_ORPHAN_INPUTS");

            // ── 整卡 / mob ability 形状漂移逐项（每条 1 个断言；合计 expectedDrift）──────────────────────────────
            int ds = 5200;
            DriftAttack(pool, originalTruth, "abilities[2].trigger 300->301", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].trigger = 301; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].triggerValue 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].triggerValue = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].priority 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].priority = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].abilityContext 0->40", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].abilityContext = 40; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].randomAbilityChoice 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].randomAbilityChoice = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].actingCardCriteria added ta20", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].targetCriteria added ta10 friendly minions", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].boardCriteria added ta10 friendly minions", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].multiCountCriteria added ta10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic count 1->2", delegate (CardAbilitiesTruth.CardDto t) { var lg0 = t.abilities[2].logic[0]; t.abilities[2].logic = new[] { lg0, new CardAbilitiesTruth.LogicDto { chosenAbility = 10, damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 } } }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].chosenAbility 10->13", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].chosenAbility = 13; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].playersAffected 0->10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].playersAffected = 10; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].furtherMultiplier 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].furtherMultiplier = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].chanceOfHappening 0->50", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].chanceOfHappening = 50; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].checkIfCasterInPlay 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].checkIfCasterInPlay = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].multiplier added ta10 enemy", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].damage.minDamage 1->2", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].damage.minDamage = 2; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].damage.maxDamage 1->2", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].damage.maxDamage = 2; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].damage.damageType 0->5", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].damage.damageType = 5; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].damage.valueOptions 0->90", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].damage.valueOptions = 90; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].damage removed(null)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].damage = null; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.targetsAffected 10->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.targetsAffected = 0; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.enemyUnits 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.enemyUnits = 0; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.friendlyUnits 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.friendlyUnits = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.includeHero 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.includeHero = 0; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.includeMinions 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.includeMinions = 0; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.includeRemnants 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.includeRemnants = 0; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.includeSelf 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.includeSelf = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.maxTargets 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.maxTargets = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.targetSelectMethod 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.targetSelectMethod = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.conditionsFilter 0->220", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.conditionsFilter = 220; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.excludeCondition 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.excludeCondition = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.keywordFilter 0->35", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.keywordFilter = 35; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].targetCriteria.selectFromChooseResolution 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].targetCriteria.selectFromChooseResolution = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].heal sibling {1,1}", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].buff sibling buffType1 +1 melee", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].buff = new CardAbilitiesTruth.BuffDto { buffType = 1, meleeAttackChange = 1 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].handBuff sibling cardEffect", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].handBuff = new CardAbilitiesTruth.HandBuffDto { cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 1 } }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].manaBuff sibling manaAmount1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[2].logic[0].summon sibling unitsToSummon[GOF4]", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF4" } }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[1](Rally).logic[0].chosenAbility 130->110", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].chosenAbility = 110; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[1](Rally).logic[1].targetCriteria.includeRemnants 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.includeRemnants = 0; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[1](Rally).logic count 2->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic = new[] { t.abilities[1].logic[0] }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[0] placeholder gains logic(ca10)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 10 } }; }, ++ds);
            DriftAttack(pool, originalTruth, "abilities[0] placeholder priority 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].priority = 1; }, ++ds);
            DriftAttack(pool, originalTruth, "truth.cardType 0->10", delegate (CardAbilitiesTruth.CardDto t) { t.cardType = 10; }, ++ds);
            DriftAttack(pool, originalTruth, "truth.abilities count 3->4 (append trigger10)", delegate (CardAbilitiesTruth.CardDto t) { var a = new CardAbilitiesTruth.AbilityDto[4]; Array.Copy(t.abilities, a, 3); a[3] = new CardAbilitiesTruth.AbilityDto { trigger = 10, logic = new CardAbilitiesTruth.LogicDto[0] }; t.abilities = a; }, ++ds);
            expectedDrift = ds - 5200;
            Try(delegate { DriftRestored(pool); }, "DRIFT_RESTORED");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            for (int i = 0; i < OwnedIds.Length; i++) if (!Covered.Contains(OwnedIds[i])) { missing++; Debug.LogError(Tag + " GAP " + OwnedIds[i] + " | 真实近战正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap + " (expectedDrift=" + expectedDrift + ")");
        }
    }
}
