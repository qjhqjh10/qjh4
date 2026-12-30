// B483_Ash73_Assert.cs — 会话483 · ASH73 Whirling Death 整卡 3 行（ca10 点定伤害 → ca325 条件跟进 → trigger410 ca10 相邻续伤）结构化 owner 行为级断言（B483_ASH73）
//
// 口径：正例/负例/边界全部走真实生产入口 `RuleCore.PlayTactic(ctx, 0, handIdx, targetSlot, pickedByPlayer)`（真卡池 CardDatabase.Load() + 真 NewBattle/BeginTurn/PumpActionQueues）；
//   不直调 owner 执行体冒充全链；读数只读真实 UnitState（Health/IsAlive/IsRemnant/所在棋盘格）+ ctx.RandomNumbersIndex 游标增量 + ctx.Signals 事件 + 本 owner 自有诊断计数（只认「谁认领」，不以日志串自证行为）。
//   仅两处用既有公开探针口作隔离边界：PROBE.CTX50（同一 tactic/follow 执行体，inst 不在墓地 ⇒ 410 ctx50 拒）与 PROBE.HERO（原版 MinionManager.GetAdjacentUnits 督军分支：ta110 以阵亡敌督军为参考 → 两翼最内格各挨 2；自然 PlayTactic 在击杀督军后 ctx.IsOver 会停泵）。
// 原版语义（详见 Core/StructuredAbility_Ash73.cs 头注）：
//   · logic[0] ca10：点定者 T 固定 5 点 type3 Ability（opt0 min==max 不掷）；DealMultiDamage 先入队 ActionType9 并同步 RecordPendingDamage(T, value5) → previousAbilityTargets=[T]。
//   · logic[1] ca325：此刻按自身 criteria ta10 双方hero+minions cond220(exclude0=正条件「将死」) 过滤池；ref=T ∈ 池 ⇔ T 的 pending[5] 经原版预览算式 WouldKillByEntries(T,[5]) 判死（且 T 非残骸/仍在场）。
//     ⇒ 是「初伤入队前的将死预测」，不是「Hurt 后实际已死」；ca325 自身不掷伤害。
//   · ActionType58 出队：ASH73 须在墓地(ctx50) → 410 → ca10 固定 2 点 type0 Normal（不掷）→ ta110 GetAdjacentUnits(原 T)：
//     随从=先外侧 i+1 再内侧 i-1（i==0 为督军）；督军=左翼[0]再右翼[0]；只扫所在翼、不含 T 自己、不滤死活/残骸；随后按 friendly=1 enemy=1 hero=1 minions=1 remnants=1 过滤 ⇒ 相邻表全员合格；
//     maxTargets=2 结构上永不触发（相邻表 ≤2）⇒ 全程 RNG 0 次。
//   · 两段伤害来源卡都是 Tactic ASH73 ⇒ 原版 GetDeathType 先判 IsSpellType ⇒ 死因 Tactic30（不是 Ability20），不派 180。
// 预计调用：Unity -batchmode -quit -projectPath <工作树>/Unity/MyGame -executeMethod B483_Ash73_Assert.Run -logFile <日志>
// TAG `[B483ASH73]`。本文件由执行子代理按主仓当前源码与 truth 编写，**未运行 Unity/Editor/Player/游戏**；PASS/FAIL/GAP 由主对话实跑裁决。
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B483_Ash73_Assert
{
    const string Tag = "[B483ASH73]";
    const string CanonAb0 = null;
    const string CanonLg00 = "chosenAbility=10;damage=damageType=3;maxDamage=5;minDamage=5;targetCriteria=targetsAffected=30";
    const string CanonLg01 = "chosenAbility=325;damage=damageType=3;maxDamage=5;minDamage=5;targetCriteria=conditionsFilter=220;enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10";
    const string CanonAb1 = "abilityContext=50;actingCardCriteria=targetsAffected=20;trigger=410";
    const string CanonLg10 = "chosenAbility=10;damage=maxDamage=2;minDamage=2;targetCriteria=enemyUnits=1;friendlyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;maxTargets=2;targetsAffected=110";
    const string RealDesc = "Deal 5 damage to a troop. If the target dies, deal 2 damage to adjacent units";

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

    // ── 本 owner 自有计数（只作认领/流程读数）──
    static int Exec { get { return RuleCore.StructuredAsh73ExecutionsForTest; } }
    static int InitInvoked { get { return RuleCore.StructuredAsh73InitialInvokedForTest; } }
    static int InitDealt { get { return RuleCore.StructuredAsh73InitialDealtForTest; } }
    static int Predicted { get { return RuleCore.StructuredAsh73PredictedKillsForTest; } }
    static int RefOk { get { return RuleCore.StructuredAsh73RefAcceptedForTest; } }
    static int FollowClaims { get { return RuleCore.StructuredAsh73FollowClaimsForTest; } }
    static int NotArmed { get { return RuleCore.StructuredAsh73FollowNotArmedForTest; } }
    static int Runs { get { return RuleCore.StructuredAsh73FollowRunsForTest; } }
    static int Rejects { get { return RuleCore.StructuredAsh73Ctx50RejectsForTest; } }
    static int Pooled { get { return RuleCore.StructuredAsh73AdjacentPooledForTest; } }
    static int Targets { get { return RuleCore.StructuredAsh73AdjacentTargetsForTest; } }
    static int Hits { get { return RuleCore.StructuredAsh73FollowHitsForTest; } }
    static int FollowDealt { get { return RuleCore.StructuredAsh73FollowDealtForTest; } }
    static void ResetMine() { RuleCore.ResetStructuredAsh73ForTest(); }
    static string Counters() { return "exec=" + Exec + " initInv=" + InitInvoked + " initDealt=" + InitDealt + " predicted=" + Predicted + " refOk=" + RefOk + " claims=" + FollowClaims + " notArmed=" + NotArmed + " runs=" + Runs + " rejects=" + Rejects + " pooled=" + Pooled + " targets=" + Targets + " hits=" + Hits + " followDealt=" + FollowDealt; }
    static bool AllZero() { return Exec == 0 && InitInvoked == 0 && InitDealt == 0 && Predicted == 0 && RefOk == 0 && FollowClaims == 0 && NotArmed == 0 && Runs == 0 && Rejects == 0 && Pooled == 0 && Targets == 0 && Hits == 0 && FollowDealt == 0; }

    // ── 夹具 ──
    static CardDef Pad(int p, int i) { return new CardDef("B483ASH_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Body(string id, int atk, int rng, int hp, int armour = 0, IEnumerable<string> keywords = null)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng, keywords: keywords, armour: armour);
    }

    static BattleContext NewCtx(List<CardDef> cardPool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B483ASH_HERO0", "Hero0", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B483ASH_HERO1", "Hero1", "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: cardPool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }

    static BattleContext Ready(List<CardDef> pool, int seed)
    {
        var ctx = NewCtx(pool, seed);
        RuleCore.BeginTurn(ctx);
        RuleCore.PumpActionQueues(ctx);
        var ps = ctx.Players[0]; ps.Energy = 20; ps.MaxEnergy = 20;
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

    /// <summary>真实生产入口打出真 ASH73：显式传玩家点定的那个 UnitState（同 UI pickedByPlayer；HUD 自由选靶，可敌方/己方/督军/残骸）。返回 PlayTactic 码。</summary>
    static int PlayAsh73(BattleContext ctx, CardDef card, UnitState target, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        var ps = ctx.Players[0];
        var inst = ctx.NewInstance(card);
        ps.Hand.Add(inst);
        int idx = ps.Hand.Count - 1;
        int code = RuleCore.PlayTactic(ctx, 0, idx, targetSlot, target);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }

    static int CountFollowUp(BattleContext ctx)
    {
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.Trigger && e.Keyword == "FollowUpResolution") n++;
        }
        return n;
    }
    static int Hp(UnitState u) { return u == null ? -999 : u.Health; }
    static string Ds(UnitState u) { return u == null ? "null" : (u.Card != null ? u.Card.Id : "?") + "[hp=" + u.Health + "/" + u.MaxHealth + " alive=" + u.IsAlive + " remnant=" + u.IsRemnant + " arm=" + u.Armor + "]"; }

    // ================================================================== DATA：真卡 / truth canon / 运行时行与 36 格 / 非白名单负例 / 漂移假卡
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var snaps = RuleCore.StructuredAsh73SnapshotsForTest();
        Ok(snaps != null && snaps.Length == 1 && snaps[0].CardId == "ASH73" && snaps[0].Name == "Whirling Death", "DATA.whitelist.exactly1.ASH73", "n=" + (snaps == null ? -1 : snaps.Length));
        if (snaps == null || snaps.Length != 1) return;
        var s = snaps[0];
        var card = Get(pool, "ASH73");
        Ok(s.Cost == 5 && s.CardType == 20 && s.Targeted == 1 && s.MaxTargets == 2 && s.Ability0Canon == CanonAb0 && s.Logic00Canon == CanonLg00 && s.Logic01Canon == CanonLg01 && s.Ability1Canon == CanonAb1 && s.Logic10Canon == CanonLg10,
           "DATA.snapshot.ASH73.cost5.tactic20.targeted1.maxTargets2.fiveCanonStrings", "inlined snapshot mismatch");
        Ok(card != null && card.Name == "Whirling Death" && card.Cost == 5 && card.CardType == 20 && !card.IsUnit && card.KeywordId == 0, "DATA.card.ASH73.name.cost5.cardType20.tactic.nonUnit", card == null ? "missing" : "name=" + card.Name + " cost=" + card.Cost + " cardType=" + card.CardType + " isUnit=" + card.IsUnit);
        Ok(card != null && RuleCore.StructuredAsh73OwnsForTest(card), "DATA.owns.ASH73.realPoolCard");

        var tc = CardAbilitiesTruth.Find("ASH73");
        bool truthOk = tc != null && tc.abilities != null && tc.abilities.Length == 2
                       && tc.abilities[0] != null && tc.abilities[0].trigger == 0 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 2
                       && tc.abilities[1] != null && tc.abilities[1].trigger == 410 && tc.abilities[1].abilityContext == 50 && tc.abilities[1].logic != null && tc.abilities[1].logic.Length == 1;
        Ok(truthOk, "DATA.truthShape.ASH73.ab0.trigger0.2logic(10,325).ab1.trigger410.ctx50.1logic(10)", truthOk ? "" : "truth shape drift");
        if (truthOk)
        {
            var a0 = tc.abilities[0]; var a1 = tc.abilities[1];
            bool canonOk = RuleCore.StructuredGatedTraitGateCanonForTest(a0) == CanonAb0 && RuleCore.StructuredGatedTraitLogicCanonForTest(a0.logic[0]) == CanonLg00 && RuleCore.StructuredGatedTraitLogicCanonForTest(a0.logic[1]) == CanonLg01
                && RuleCore.StructuredGatedTraitGateCanonForTest(a1) == CanonAb1 && RuleCore.StructuredGatedTraitLogicCanonForTest(a1.logic[0]) == CanonLg10;
            Ok(canonOk, "DATA.canon.live.ASH73.all5", "live truth canon differs");
            bool critOk = a0.logic[0].targetCriteria != null && a0.logic[0].targetCriteria.targetsAffected == 30
                && a0.logic[1].targetCriteria != null && a0.logic[1].targetCriteria.targetsAffected == 10 && a0.logic[1].targetCriteria.friendlyUnits == 1 && a0.logic[1].targetCriteria.enemyUnits == 1 && a0.logic[1].targetCriteria.includeHero == 1 && a0.logic[1].targetCriteria.includeMinions == 1 && a0.logic[1].targetCriteria.conditionsFilter == 220 && a0.logic[1].targetCriteria.excludeCondition == 0 && a0.logic[1].targetCriteria.includeRemnants == 0 && a0.logic[1].targetCriteria.maxTargets == 0
                && a1.actingCardCriteria != null && a1.actingCardCriteria.targetsAffected == 20
                && a1.logic[0].targetCriteria != null && a1.logic[0].targetCriteria.targetsAffected == 110 && a1.logic[0].targetCriteria.friendlyUnits == 1 && a1.logic[0].targetCriteria.enemyUnits == 1 && a1.logic[0].targetCriteria.includeHero == 1 && a1.logic[0].targetCriteria.includeMinions == 1 && a1.logic[0].targetCriteria.includeRemnants == 1 && a1.logic[0].targetCriteria.maxTargets == 2 && a1.logic[0].targetCriteria.conditionsFilter == 0;
            Ok(critOk, "DATA.truthCriteria.ca325.cond220positive.noRemnants.refPool;410.actingSelf;ta110.includeHeroMinionsRemnants.max2", "truth criteria drift");
            bool dmgOk = a0.logic[0].damage != null && a0.logic[0].damage.minDamage == 5 && a0.logic[0].damage.maxDamage == 5 && a0.logic[0].damage.damageType == 3 && a0.logic[0].damage.valueOptions == 0
                && a0.logic[1].damage != null && a0.logic[1].damage.minDamage == 5 && a0.logic[1].damage.maxDamage == 5 && a0.logic[1].damage.damageType == 3 && a0.logic[1].damage.valueOptions == 0
                && a1.logic[0].damage != null && a1.logic[0].damage.minDamage == 2 && a1.logic[0].damage.maxDamage == 2 && a1.logic[0].damage.damageType == 0 && a1.logic[0].damage.valueOptions == 0;
            Ok(dmgOk, "DATA.truthDamage.ca10(5,5,type3,opt0);ca325residual(5,5,type3);followCa10(2,2,type0,opt0)", "truth damage drift");
        }

        // 运行时普通卡行（v50 triggerAbilityIndices；Ta/Fm/Mult 对普通卡恒 -1，不当 truth 读）
        var rows0 = card != null ? card.TriggerAbilityRowsOf(0) : null;
        var rows410 = card != null ? card.TriggerAbilityRowsOf(410) : null;
        Ok(rows0 != null && rows0.Length == 2 && rows0[0].Ab == 0 && rows0[0].Lg == 0 && rows0[0].Trigger == 0 && rows0[0].TriggerValue == 0 && rows0[0].Ca == 10 && rows0[0].Pa == 0
           && rows0[1].Ab == 0 && rows0[1].Lg == 1 && rows0[1].Trigger == 0 && rows0[1].TriggerValue == 0 && rows0[1].Ca == 325 && rows0[1].Pa == 0
           && rows410 != null && rows410.Length == 1 && rows410[0].Ab == 1 && rows410[0].Lg == 0 && rows410[0].Trigger == 410 && rows410[0].TriggerValue == 0 && rows410[0].Ca == 10 && rows410[0].Pa == 0,
           "DATA.runtimeRows.trigger0[(0,0,ca10),(0,1,ca325)].trigger410[(1,0,ca10)]", "r0=" + (rows0 == null ? -1 : rows0.Length) + " r410=" + (rows410 == null ? -1 : rows410.Length));
        var sp00 = card != null ? card.AbilityTargetCriteriaAt(0, 0) : null; var sp01 = card != null ? card.AbilityTargetCriteriaAt(0, 1) : null; var sp10 = card != null ? card.AbilityTargetCriteriaAt(1, 0) : null; var act1 = card != null ? card.AbilityActingCriteriaAt(1) : null;
        // 主对话订正夹具（会话483 run1 DATA 红）：普通卡运行期条件存于 unitConditions ⇒ card.Conditions/TryGetCondition(ab,lg,"target")；
        // AbilityTargetConditionAt 只读附魔模板另存的字典（普通卡恒 null）。这里按普通卡真实取值口读 c01，并确认其它行无条件。
        var c00 = card != null ? card.AbilityTargetConditionAt(0, 0) : null; var c10 = card != null ? card.AbilityTargetConditionAt(1, 0) : null;
        CardDef.ConditionSpec c01 = null; bool hasC01 = card != null && card.TryGetCondition(0, 1, "target", out c01);
        bool noOtherCond = card != null && !card.TryGetCondition(0, 0, "target", out _) && !card.TryGetCondition(1, 0, "target", out _);
        Ok(sp00 != null && sp00.TargetsAffected == 30 && sp00.FriendlyUnits == 0 && sp00.EnemyUnits == 0 && sp00.IncludeHero == 0 && sp00.IncludeMinions == 0 && sp00.IncludeRemnants == 0 && sp00.MaxTargets == 0
           && (c00 == null || (c00.Condition == 0 && !c00.Exclude)),
           "DATA.runtimeSpec(0,0).ta30.only.noCondition", sp00 == null ? "null" : "ta=" + sp00.TargetsAffected + " f/e=" + sp00.FriendlyUnits + "/" + sp00.EnemyUnits + " cond=" + (c00 == null ? "null" : c00.Condition.ToString()));
        Ok(sp01 != null && sp01.TargetsAffected == 10 && sp01.FriendlyUnits == 1 && sp01.EnemyUnits == 1 && sp01.IncludeHero == 1 && sp01.IncludeMinions == 1 && sp01.IncludeRemnants == 0 && sp01.MaxTargets == 0 && sp01.TargetSelectMethod == 0
           && hasC01 && c01 != null && c01.Condition == 220 && !c01.Exclude && c01.Ability == 0 && c01.Logic == 1 && c01.Role == "target" && noOtherCond,
           "DATA.runtimeSpec(0,1).ta10.both.hero+minions.cond220.exclude0.maxTargets0", sp01 == null ? "null" : "ta=" + sp01.TargetsAffected + " f/e=" + sp01.FriendlyUnits + "/" + sp01.EnemyUnits + " cond=" + (hasC01 && c01 != null ? c01.Condition + "/ex" + c01.Exclude + "/" + c01.Ability + "." + c01.Logic + "/" + c01.Role : "null") + " noOther=" + noOtherCond);
        Ok(sp10 != null && sp10.TargetsAffected == 110 && sp10.FriendlyUnits == 1 && sp10.EnemyUnits == 1 && sp10.IncludeHero == 1 && sp10.IncludeMinions == 1 && sp10.IncludeRemnants == 1 && sp10.MaxTargets == 2 && sp10.TargetSelectMethod == 0
           && (c10 == null || (c10.Condition == 0 && !c10.Exclude)),
           "DATA.runtimeSpec(1,0).ta110.both.hero+minions+remnants.maxTargets2.noCondition", sp10 == null ? "null" : "ta=" + sp10.TargetsAffected + " h/m/r=" + sp10.IncludeHero + "/" + sp10.IncludeMinions + "/" + sp10.IncludeRemnants + " max=" + sp10.MaxTargets);
        Ok(act1 != null && act1.TargetsAffected == 20 && act1.FriendlyUnits == 0 && act1.EnemyUnits == 0 && act1.IncludeHero == 0 && act1.IncludeMinions == 0 && act1.MaxTargets == 0, "DATA.runtimeActingCriteria[1].ta20.self", act1 == null ? "null" : "ta=" + act1.TargetsAffected);
        var d00 = card != null ? card.AbilityDamageAt(0, 0) : null; var d01 = card != null ? card.AbilityDamageAt(0, 1) : null; var d10 = card != null ? card.AbilityDamageAt(1, 0) : null;
        Ok(d00 != null && d00.Min == 5 && d00.Max == 5 && d00.ValueOptions == 0 && d00.Type == 3 && d01 != null && d01.Min == 5 && d01.Max == 5 && d01.ValueOptions == 0 && d01.Type == 3 && d10 != null && d10.Min == 2 && d10.Max == 2 && d10.ValueOptions == 0 && d10.Type == 0,
           "DATA.runtimeDamage[(0,0)5/5/0/3,(0,1)5/5/0/3,(1,0)2/2/0/0]", "runtime damage drift");

        // 负例：非白名单卡（含其它 ca325) / 假漂移卡 ⇒ 不认领
        string[] otherIds = { "GOF31", "SW56", "AM54", "AM58", "DA14", "DA29", "ASH43", "ASH46", "GOF41", "UM82", "SAU52", "GOF97", "GOF70", "TL51", "TL33" };
        bool noneClaimed = true; string bad = "";
        for (int i = 0; i < otherIds.Length; i++) { var c = Get(pool, otherIds[i]); if (c != null && RuleCore.StructuredAsh73OwnsForTest(c)) { noneClaimed = false; bad += otherIds[i] + " "; } }
        Ok(Get(pool, "GOF31") != null && Get(pool, "DA14") != null && Get(pool, "DA29") != null && noneClaimed, "DATA.negative.notClaimed.other15Cards.inclGOF31/SW56/DA14/DA29", bad);
        var fakeCost = new CardDef("ASH73", "Whirling Death", "tactic", RealDesc, "rare", "SaimHann", 99, 0, 0, 0);
        var fakeName = new CardDef("ASH73", "Not Whirling Death", "tactic", RealDesc, "rare", "SaimHann", 5, 0, 0, 0);
        var fakeUnit = new CardDef("ASH73", "Whirling Death", "unit", RealDesc, "rare", "SaimHann", 5, 1, 1, 0);
        Ok(!RuleCore.StructuredAsh73OwnsForTest(fakeCost) && !RuleCore.StructuredAsh73OwnsForTest(fakeName) && !RuleCore.StructuredAsh73OwnsForTest(fakeUnit), "DATA.negative.fakeDriftCards.cost99/wrongName/unit.notClaimed");
        Ok(card != null && !RuleCore.AbilityLayerOwns320Row(card), "DATA.regression.B116.AbilityLayerOwns320Row(ASH73) stays false");
        Ok(AllZero(), "DATA.readonlyChecks.noCounter", Counters());
    }

    // ================================================================== 正例①：敌方左翼最内格点定者死亡 → 外侧邻居 + 敌方督军各 -2；隔格/己方不动；事件恰1拍；RNG0
    static void PosInnerEnemyTarget(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48301);
        var ps = ctx.Players[0]; var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var ally = PlaceReady(ctx, 0, 3, Body("B483_P1_ALLY", 1, 0, 4));
        var target = PlaceReady(ctx, 1, 3, Body("B483_P1_T", 1, 0, 5));
        var outer = PlaceReady(ctx, 1, 2, Body("B483_P1_OUTER", 1, 0, 4));
        var far = PlaceReady(ctx, 1, 1, Body("B483_P1_FAR", 1, 0, 4));
        if (ally == null || target == null || outer == null || far == null || card == null) { Ok(false, "POS1.fixture"); return; }
        int allyHp = ally.Health, psHp = ps.Warlord.Health, farHp = far.Health;
        int rng0 = ctx.RandomNumbersIndex, ev0 = CountFollowUp(ctx);
        int code = PlayAsh73(ctx, card, target, 3);
        Ok(code == RuleCodes.OK && ps.Energy == 15 && ps.Energy == ps.MaxEnergy - 5, "POS1.realPlayTactic.ok.paid5", "code=" + code + " energy=" + ps.Energy);
        Ok(ctx.RandomNumbersIndex - rng0 == 0 && CountFollowUp(ctx) - ev0 == 1, "POS1.rngDelta0.followUpEventExactly1", "rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " evDelta=" + (CountFollowUp(ctx) - ev0));
        Ok(Exec == 1 && InitInvoked == 1 && Predicted == 1 && RefOk == 1 && FollowClaims == 1 && NotArmed == 0 && Runs == 1 && Rejects == 0 && Pooled == 2 && Targets == 2 && Hits == 2, "POS1.ownerClaimedWholeCard.ca10Hurt5.thenCa325predicted.ca10Adjacent2", Counters() + " initDealt=" + InitDealt + " followDealt=" + FollowDealt);
        Ok(!target.IsAlive && target.Health <= 0 && !ReferenceEquals(os.Board[3], target), "POS1.targetDeadRemovedFromSlot3", Ds(target) + " board3=" + Ds(os.Board[3]));
        Ok(Hp(outer) == 2 && outer.IsAlive && Hp(os.Warlord) == 28 && os.Warlord.IsAlive, "POS1.adjacentOuter(slot2)4->2.andEnemyWarlord30->28.eachTook2Normal", "outer=" + Ds(outer) + " hero=" + Ds(os.Warlord));
        Ok(Hp(far) == farHp && farHp == 4 && Hp(ally) == allyHp && Hp(ps.Warlord) == psHp, "POS1.farSlot1.ownAlly.ownWarlord.untouched", "far=" + Ds(far) + " ally=" + Ds(ally) + " ownHero=" + Ds(ps.Warlord));
    }

    // ================================================================== 正例②：右翼中间随从死亡 → 外侧 slot7 与内侧 slot5 各 -2（内侧存在则不含督军）；更外 slot8 不动
    static void PosMiddleEnemyRightWing(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48302);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var target = PlaceReady(ctx, 1, 6, Body("B483_P2_T", 1, 0, 3));
        var inner = PlaceReady(ctx, 1, 5, Body("B483_P2_INNER", 1, 0, 4));
        var outer = PlaceReady(ctx, 1, 7, Body("B483_P2_OUTER", 1, 0, 4));
        var far = PlaceReady(ctx, 1, 8, Body("B483_P2_FAR", 1, 0, 4));
        if (target == null || inner == null || outer == null || far == null || card == null) { Ok(false, "POS2.fixture"); return; }
        int rng0 = ctx.RandomNumbersIndex, ev0 = CountFollowUp(ctx);
        int code = PlayAsh73(ctx, card, target, 6);
        Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - rng0 == 0 && CountFollowUp(ctx) - ev0 == 1, "POS2.play.ok.rng0.event1", "code=" + code + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " evDelta=" + (CountFollowUp(ctx) - ev0));
        Ok(Exec == 1 && Runs == 1 && Pooled == 2 && Targets == 2 && Hits == 2 && FollowDealt == 4, "POS2.innerMinion.rightWing.ca10Adjacent2.bothNeighborsOnly", Counters());
        Ok(!target.IsAlive && Hp(inner) == 2 && Hp(outer) == 2 && Hp(far) == 4 && Hp(os.Warlord) == 30, "POS2.targetDead(slot6).slot5&slot7 4->2.warlordNotIncluded.farSlot8Untouched", "t=" + Ds(target) + " inner=" + Ds(inner) + " outer=" + Ds(outer) + " far=" + Ds(far) + " hero=" + Ds(os.Warlord));
    }

    // ================================================================== 正例③：最外格 slot0 随从死亡 → 只有内侧 slot1 -2；slot2/3/督军不动
    static void PosOuterEnemyLeftWing(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48303);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var target = PlaceReady(ctx, 1, 0, Body("B483_P3_T", 1, 0, 5));
        var inner = PlaceReady(ctx, 1, 1, Body("B483_P3_INNER", 1, 0, 4));
        var n2 = PlaceReady(ctx, 1, 2, Body("B483_P3_N2", 1, 0, 4));
        var n3 = PlaceReady(ctx, 1, 3, Body("B483_P3_N3", 1, 0, 6));
        if (target == null || inner == null || n2 == null || n3 == null || card == null) { Ok(false, "POS3.fixture"); return; }
        int code = PlayAsh73(ctx, card, target, 0);
        Ok(code == RuleCodes.OK && Exec == 1 && Runs == 1 && Pooled == 1 && Targets == 1 && Hits == 1 && FollowDealt == 2, "POS3.outermostMinion.onlyInnerNeighborInAdjacent(maxTargets2 never binds).rng0", Counters() + " code=" + code);
        Ok(!target.IsAlive && Hp(inner) == 2 && Hp(n2) == 4 && Hp(n3) == 6 && Hp(os.Warlord) == 30, "POS3.innerSlot1 4->2.slot2/3/warlordUntouched", "t=" + Ds(target) + " inner=" + Ds(inner) + " n2=" + Ds(n2) + " n3=" + Ds(n3) + " hero=" + Ds(os.Warlord));
    }

    // ================================================================== 正例④：己方部队也可被点定与跟进（ca325 friendlyUnits=1）；只打己方目标原来的相邻（外slot2+己方督军）
    static void PosFriendlyTarget(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48304);
        var ps = ctx.Players[0]; var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var target = PlaceReady(ctx, 0, 3, Body("B483_P4_T_OWN", 1, 0, 5));
        var outer = PlaceReady(ctx, 0, 2, Body("B483_P4_OUTER_OWN", 1, 0, 4));
        var farOwn = PlaceReady(ctx, 0, 1, Body("B483_P4_FAR_OWN", 1, 0, 4));
        var enemy = PlaceReady(ctx, 1, 3, Body("B483_P4_ENEMY", 1, 0, 4));
        if (target == null || outer == null || farOwn == null || enemy == null || card == null) { Ok(false, "POS4.fixture"); return; }
        int ev0 = CountFollowUp(ctx), rng0 = ctx.RandomNumbersIndex;
        int ownHeroBefore = Hp(ps.Warlord);   // 主对话订正夹具：先手督军入场自带加成，实际基线 34/40 不是 30；按出牌前读数断言 −2
        int code = PlayAsh73(ctx, card, target, 3);
        Ok(code == RuleCodes.OK && CountFollowUp(ctx) - ev0 == 1 && ctx.RandomNumbersIndex - rng0 == 0 && Exec == 1 && Runs == 1 && Pooled == 2 && Targets == 2 && Hits == 2, "POS4.friendlyTarget.friendlyUnits1&enemyUnits1.bothSidesEligible.followAroundOwnTarget", Counters() + " code=" + code);
        Ok(!target.IsAlive && Hp(outer) == 2 && ownHeroBefore == 34 && Hp(ps.Warlord) == ownHeroBefore - 2 && Hp(farOwn) == 4 && Hp(enemy) == 4 && Hp(os.Warlord) == 30 && outer.IsAlive && ps.Warlord.IsAlive, "POS4.ownTargetDead.ownOuterSlot2 4->2.ownWarlord34->32(+2).otherOwnFar.andAllEnemiesUntouched", "t=" + Ds(target) + " outer=" + Ds(outer) + " ownHero=" + Ds(ps.Warlord) + " farOwn=" + Ds(farOwn) + " enemy=" + Ds(enemy) + " foeHero=" + Ds(os.Warlord));
    }

    // ================================================================== 负例①：目标6血挨5伤存活 → ca325 预测不将死 ⇒ 不排 follow：无事件无伤害；旧尾部无条件拍被压制
    static void NegTargetSurvives(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48305);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var target = PlaceReady(ctx, 1, 3, Body("B483_N1_T", 1, 0, 6));
        var outer = PlaceReady(ctx, 1, 2, Body("B483_N1_OUTER", 1, 0, 4));
        if (target == null || outer == null || card == null) { Ok(false, "NEG1.fixture"); return; }
        int rng0 = ctx.RandomNumbersIndex, ev0 = CountFollowUp(ctx);
        int code = PlayAsh73(ctx, card, target, 3);
        Ok(code == RuleCodes.OK && target.IsAlive && target.Health == 1 && ReferenceEquals(os.Board[3], target), "NEG1.6hpTargetTakes5.survivesAt1.staysSlot3", Ds(target) + " code=" + code);
        Ok(Exec == 1 && InitInvoked == 1 && Predicted == 0 && RefOk == 0 && FollowClaims == 1 && NotArmed == 1 && Runs == 0 && Rejects == 0 && Pooled == 0 && Targets == 0 && Hits == 0 && FollowDealt == 0, "NEG1.ca325notArmed.noFollowRun.noNeighborTargets", Counters() + " initDealt=" + InitDealt);
        Ok(CountFollowUp(ctx) - ev0 == 0 && ctx.RandomNumbersIndex - rng0 == 0, "NEG1.no410Event(legacyUnconditionalTailSuppressed).rngDelta0", "evDelta=" + (CountFollowUp(ctx) - ev0) + " rngDelta=" + (ctx.RandomNumbersIndex - rng0));
        Ok(Hp(outer) == 4 && Hp(os.Warlord) == 30 && outer.IsAlive, "NEG1.adjacentOuter4.hero30.untouched", "outer=" + Ds(outer) + " hero=" + Ds(os.Warlord));
    }

    // ================================================================== 边界①：护甲同时进入原版将死预测与真实承伤
    static void EdgeArmour(List<CardDef> pool)
    {
        // (a) 5血护甲1：预览 5-1=4 <5 ⇒ 不将死；实际 5→扣4→剩1 存活。两侧一致 ⇒ 无 follow
        ResetMine();
        var ctx = Ready(pool, 48306);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var t = PlaceReady(ctx, 1, 3, Body("B483_A1_T", 1, 0, 5, armour: 1));
        var nb = PlaceReady(ctx, 1, 2, Body("B483_A1_NB", 1, 0, 4));
        if (t == null || nb == null || card == null) { Ok(false, "EDGE.armour1.fixture"); return; }
        int ev0 = CountFollowUp(ctx);
        int code = PlayAsh73(ctx, card, t, 3);
        Ok(code == RuleCodes.OK && t.IsAlive && t.Health == 1 && t.Armor == 1 && Hp(nb) == 4 && Hp(os.Warlord) == 30 && Predicted == 0 && NotArmed == 1 && Runs == 0 && Hits == 0 && CountFollowUp(ctx) - ev0 == 0 && InitDealt == 4,
           "EDGE.armour1.hp5:previewWouldKillFalse(5-1=4<5).actual5->4.hp1alive.noFollow.noEvent", "t=" + Ds(t) + " nb=" + Ds(nb) + " hero=" + Ds(os.Warlord) + " | " + Counters() + " evDelta=" + (CountFollowUp(ctx) - ev0));

        // (b) 4血护甲1：预览 max(1,5-1)=4 ≥4 ⇒ 将死；实际 4→扣4→0 死亡 ⇒ follow 打外邻+督军各2
        ResetMine();
        var ctx2 = Ready(pool, 48307);
        var os2 = ctx2.Players[1]; var card2 = Get(pool, "ASH73");
        var t2 = PlaceReady(ctx2, 1, 3, Body("B483_A2_T", 1, 0, 4, armour: 1));
        var nb2 = PlaceReady(ctx2, 1, 2, Body("B483_A2_NB", 1, 0, 4));
        if (t2 == null || nb2 == null || card2 == null) { Ok(false, "EDGE.armour2.fixture"); return; }
        int ev2 = CountFollowUp(ctx2);
        int code2 = PlayAsh73(ctx2, card2, t2, 3);
        Ok(code2 == RuleCodes.OK && !t2.IsAlive && t2.Health <= 0 && nb2.IsAlive && nb2.Health == 2 && os2.Warlord.IsAlive && os2.Warlord.Health == 28 && Predicted == 1 && RefOk == 1 && Runs == 1 && Hits == 2 && CountFollowUp(ctx2) - ev2 == 1 && InitDealt == 4,
           "EDGE.armour1.hp4:previewWouldKillTrue(5-1=4>=4).actual4->0dead.followHitsOuter&Warlord2each", "t=" + Ds(t2) + " nb=" + Ds(nb2) + " hero=" + Ds(os2.Warlord) + " | " + Counters() + " evDelta=" + (CountFollowUp(ctx2) - ev2));
    }

    // ================================================================== 边界②：相邻表含残骸（includeRemnants=1）→ 残骸占格照算且被 2 点续伤摧毁；隔一格不波及
    static void EdgeRemnantNeighbour(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48308);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var target = PlaceReady(ctx, 1, 2, Body("B483_RN_T", 1, 0, 5));
        var normal = PlaceReady(ctx, 1, 1, Body("B483_RN_NORMAL", 1, 0, 4));
        var far = PlaceReady(ctx, 1, 0, Body("B483_RN_FAR", 1, 0, 4));
        var rem = PlaceReady(ctx, 1, 3, Body("B483_RN_REMNANT", 0, 0, 2));
        if (target == null || normal == null || far == null || rem == null || card == null) { Ok(false, "EDGE.remnantNb.fixture"); return; }
        rem.IsRemnant = true;
        int rng0 = ctx.RandomNumbersIndex, ev0 = CountFollowUp(ctx);
        int code = PlayAsh73(ctx, card, target, 2);
        Ok(code == RuleCodes.OK && ctx.RandomNumbersIndex - rng0 == 0 && CountFollowUp(ctx) - ev0 == 1 && Exec == 1 && Runs == 1 && Pooled == 2 && Targets == 2 && Hits == 2, "EDGE.remnantNeighbour.rawAdjacent[slot1Outer,slot3InnerRemnant].bothEligible.includeRemnants1", Counters() + " code=" + code);
        Ok(!target.IsAlive && normal.IsAlive && normal.Health == 2 && far.IsAlive && far.Health == 4 && os.Warlord.Health == 30 && !rem.IsAlive && !ReferenceEquals(os.Board[3], rem), "EDGE.remnantNeighbourTakes2AndIsDestroyed.normalNeighbour 4->2.farSlot0 4.warlord30Alive", "t=" + Ds(target) + " normal=" + Ds(normal) + " rem=" + Ds(rem) + " board3=" + Ds(os.Board[3]) + " far=" + Ds(far) + " hero=" + Ds(os.Warlord));
    }

    // ================================================================== 边界③：目标带 remnant 关键词，被初伤打死后引擎当场翻面（旧对象作废、格位换新残骸）⇒ follow 仍按初伤前定格的邻居打 2
    static void EdgeRemnantTransformTarget(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48309);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var target = PlaceReady(ctx, 1, 3, Body("B483_RT_T", 1, 0, 5));
        var outer = PlaceReady(ctx, 1, 2, Body("B483_RT_OUTER", 1, 0, 4));
        if (target == null || outer == null || card == null) { Ok(false, "EDGE.remnantTransform.fixture"); return; }
        target.AddKeyword(KeywordTable.Remnant, 1);
        int ev0 = CountFollowUp(ctx), rng0 = ctx.RandomNumbersIndex;
        int code = PlayAsh73(ctx, card, target, 3);
        var occ = os.Board[3];
        bool transformed = occ != null && !ReferenceEquals(occ, target) && occ.IsRemnant && occ.IsAlive;
        Ok(code == RuleCodes.OK && transformed && Predicted == 1 && RefOk == 1 && Runs == 1 && Pooled == 2 && Hits == 2 && FollowDealt == 4 && CountFollowUp(ctx) - ev0 == 1 && ctx.RandomNumbersIndex - rng0 == 0,
           "EDGE.remnantCapableTargetDies->turnsIntoTombstoneObject.snapshotNeighbours[slot2Outer,Warlord]StillGet2.each", "occ=" + Ds(occ) + " old=" + Ds(target) + " | " + Counters() + " evDelta=" + (CountFollowUp(ctx) - ev0));
        Ok(outer.IsAlive && outer.Health == 2 && os.Warlord.IsAlive && os.Warlord.Health == 28, "EDGE.afterTransform.outer 4->2.enemyWarlord30->28", "outer=" + Ds(outer) + " hero=" + Ds(os.Warlord) + " occ=" + Ds(occ));
    }

    // ================================================================== 边界④：同一局同回合连打两张 ASH73 → 每次各认领各出队一次，无状态串/无双发
    static void EdgeTwoCopiesSameTurn(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48310);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var t1 = PlaceReady(ctx, 1, 3, Body("B483_C2_T1", 1, 0, 5));
        var n1 = PlaceReady(ctx, 1, 2, Body("B483_C2_N1", 1, 0, 6));
        var t2 = PlaceReady(ctx, 1, 7, Body("B483_C2_T2", 1, 0, 2));
        var n2 = PlaceReady(ctx, 1, 6, Body("B483_C2_N2", 1, 0, 5));
        if (t1 == null || n1 == null || t2 == null || n2 == null || card == null) { Ok(false, "EDGE.twoCopies.fixture"); return; }
        int rng0 = ctx.RandomNumbersIndex, ev0 = CountFollowUp(ctx);
        int c1 = PlayAsh73(ctx, card, t1, 3);
        int c2 = PlayAsh73(ctx, card, t2, 7);
        Ok(c1 == RuleCodes.OK && c2 == RuleCodes.OK && ctx.Players[0].Energy == 10 && Exec == 2 && InitInvoked == 2 && Predicted == 2 && RefOk == 2 && FollowClaims == 2 && NotArmed == 0 && Runs == 2 && Rejects == 0 && Pooled == 3 && Targets == 3 && Hits == 3 && FollowDealt == 6 && CountFollowUp(ctx) - ev0 == 2 && ctx.RandomNumbersIndex - rng0 == 0,
           "EDGE.twoCopiesSameTurn.eachClaimedAndFollowedOnce.energy20->10.twoEvents.rng0", Counters() + " c1=" + c1 + " c2=" + c2 + " energy=" + ctx.Players[0].Energy + " evDelta=" + (CountFollowUp(ctx) - ev0));
        // 第一张：t1死；n1 6→4；敌督军30→28。第二张：t2(2血)死；其右翼：slot8外侧不存在→只打内侧 slot6 n2 5→3；督军不再挨打。
        Ok(!t1.IsAlive && n1.IsAlive && n1.Health == 4 && !t2.IsAlive && n2.IsAlive && n2.Health == 3 && os.Warlord.IsAlive && os.Warlord.Health == 28,
           "EDGE.twoCopies.first:n1 6->4,warlord30->28,t1dead;second:t2dead,n2 5->3(inner),warlordAlreadyDrainedNotHitAgain?28", "t1=" + Ds(t1) + " n1=" + Ds(n1) + " t2=" + Ds(t2) + " n2=" + Ds(n2) + " hero=" + Ds(os.Warlord));
    }

    // ================================================================== 负例②：无点定目标 / 未在场对象 ⇒ 认领但零伤害零事件；旧正文不跑
    static void NegNoTargetAndGhost(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48311);
        var card = Get(pool, "ASH73");
        if (card == null) { Ok(false, "NEG2.fixture"); return; }
        int rng0 = ctx.RandomNumbersIndex, ev0 = CountFollowUp(ctx);
        int code = PlayAsh73(ctx, card, null, -1);
        Ok(code == RuleCodes.OK && Exec == 1 && InitInvoked == 0 && Predicted == 0 && RefOk == 0 && FollowClaims == 1 && NotArmed == 1 && Runs == 0 && Hits == 0 && CountFollowUp(ctx) - ev0 == 0 && ctx.RandomNumbersIndex - rng0 == 0 && ctx.Players[0].Energy == 15,
           "NEG2.noChosenTarget:claimedWithNoDamage.noFollow.noEvent.rng0", Counters() + " code=" + code + " evDelta=" + (CountFollowUp(ctx) - ev0));

        ResetMine();
        var ctx2 = Ready(pool, 48312);
        var ghost = new UnitState(ctx2.NewInstance(Body("B483_GHOST", 1, 0, 3)), false) { Exhausted = false };
        int ev2 = CountFollowUp(ctx2);
        int code2 = PlayAsh73(ctx2, card, ghost, 3);
        Ok(code2 == RuleCodes.OK && ghost.IsAlive && ghost.Health == 3 && Exec == 1 && InitInvoked == 0 && FollowClaims == 1 && NotArmed == 1 && Runs == 0 && Hits == 0 && CountFollowUp(ctx2) - ev2 == 0,
           "NEG2.ghostChosenNotOnBoard:ta30notInPlay=>noDamage.noFollow.ghostUntouched", "ghost=" + Ds(ghost) + " | " + Counters() + " code=" + code2);
    }

    // ================================================================== 回归：B116W27 F2 那种「不经战术正文、直接派发」仍由旧 B116 处理：0 拍、本 owner 不触计数
    static void RegressionB116Direct(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48313);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var tgt = PlaceReady(ctx, 1, 3, Body("B483_REG_T", 1, 0, 5));
        if (tgt == null || card == null) { Ok(false, "REG.B116.fixture"); return; }
        var inst = ctx.NewInstance(card);
        ctx.Players[0].Hand.Add(inst);
        int ev0 = CountFollowUp(ctx), rng0 = ctx.RandomNumbersIndex;
        int fired = RuleCore.DispatchCardAbilityRowsForTest(ctx, card, inst, 0, 0, 3, actingCard: tgt, targetCard: tgt, tacticPath: true, tacticSide: "");
        RuleCore.PumpActionQueues(ctx);
        Ok(fired == 0 && AllZero() && CountFollowUp(ctx) - ev0 == 0 && ctx.RandomNumbersIndex - rng0 == 0 && tgt.IsAlive && tgt.Health == 5 && os.Warlord.Health == 30,
           "REG.directDispatchCardAbilityRows(ASH73,freshCtx,noTacticBody).legacyB116ZeroBeats.ownerCountersAll0.noDamage", "fired=" + fired + " " + Counters() + " tgt=" + Ds(tgt));
    }

    // ================================================================== PROBE 边界：ctx50 运行期闸（inst 不在墓地 ⇒ 410 不触发、无事件、不续伤；邻居/督军保持原样）
    static void ProbeCtx50Reject(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48314);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var target = PlaceReady(ctx, 1, 3, Body("B483_CTX_T", 1, 0, 5));
        var outer = PlaceReady(ctx, 1, 2, Body("B483_CTX_OUTER", 1, 0, 4));
        if (target == null || outer == null || card == null) { Ok(false, "PROBE.ctx50.fixture"); return; }
        var inst = ctx.NewInstance(card); ctx.Players[0].Hand.Add(inst);   // 仍在手牌：不在墓地、不在场
        // 主对话订正夹具（run1 PROBE 红）：B116 钩子拿到的是 trigger0 循环里的 ca325 行 (ab0,lg1,trigger0,ca325)；原先误传 trigger410 的 ca10 行被 owner 前闸拒。
        var rowCa325 = card.TriggerAbilityRowsOf(0)[1];
        bool body = RuleCore.StructuredAsh73TacticBodyProbeForTest(ctx, 0, card, inst, target);
        RuleCore.PumpActionQueues(ctx);
        int ev0 = CountFollowUp(ctx);
        bool claims = RuleCore.StructuredAsh73FollowProbeForTest(ctx, card, inst, rowCa325, 0, 3, target);
        RuleCore.PumpActionQueues(ctx);
        Ok(body && claims && Exec == 1 && Predicted == 1 && RefOk == 1 && FollowClaims == 1 && Rejects == 1 && Runs == 0 && Pooled == 0 && Targets == 0 && Hits == 0 && CountFollowUp(ctx) - ev0 == 0,
           "PROBE.ctx50.instNotInCemetery:ownerClaimsCa325But410Rejected.noEvent.noFollowRun.noAdjacentDamage", Counters() + " body=" + body + " follow=" + claims + " evDelta=" + (CountFollowUp(ctx) - ev0));
        Ok(!target.IsAlive && outer.IsAlive && outer.Health == 4 && os.Warlord.Health == 30, "PROBE.ctx50.afterInitial5TargetDead.outer4.warlord30.untouched", "t=" + Ds(target) + " outer=" + Ds(outer) + " hero=" + Ds(os.Warlord));
    }

    // ================================================================== PROBE 边界：原版 GetAdjacentUnits 的「参考卡=督军」分支 —— ta110 以阵亡敌督军为参考 → 左翼最内[0]与右翼最内[0]各 -2，非最内翼位不动
    static void ProbeHeroReference(List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ready(pool, 48315);
        var os = ctx.Players[1]; var card = Get(pool, "ASH73");
        var lFront = PlaceReady(ctx, 1, 3, Body("B483_HERO_L0", 1, 0, 4));
        var lNext = PlaceReady(ctx, 1, 2, Body("B483_HERO_L1", 1, 0, 4));
        var rFront = PlaceReady(ctx, 1, 5, Body("B483_HERO_R0", 1, 0, 4));
        var rNext = PlaceReady(ctx, 1, 6, Body("B483_HERO_R1", 1, 0, 4));
        if (lFront == null || lNext == null || rFront == null || rNext == null || card == null) { Ok(false, "PROBE.hero.fixture"); return; }
        var hero = os.Warlord; hero.Health = 5;
        var inst = ctx.NewInstance(card);
        int rng0 = ctx.RandomNumbersIndex;
        bool body = RuleCore.StructuredAsh73TacticBodyProbeForTest(ctx, 0, card, inst, hero);
        ctx.Winner = 0;                     // 探针隔离：Hurt 击杀敌督军会让 CheckWinner 置 IsOver；清掉以免泵队早停影响后续隔离边界（自然 PlayTactic 遇督军阵亡停泵，故本分支只走探针）
        ctx.Players[0].Discard.Add(inst);   // 模拟战术结算完进弃牌堆（ctx50 = 在墓地）
        int ev0 = CountFollowUp(ctx);
        // 主对话订正夹具：同 ProbeCtx50，follow 探针的 row 应是 trigger0 的 ca325 行，不是 trigger410 行。
        bool claims = RuleCore.StructuredAsh73FollowProbeForTest(ctx, card, inst, card.TriggerAbilityRowsOf(0)[1], 0, BoardSpec.WarlordSlot, hero);
        RuleCore.PumpActionQueues(ctx);
        Ok(body && claims && Exec == 1 && Predicted == 1 && RefOk == 1 && FollowClaims == 1 && Rejects == 0 && Runs == 1 && Pooled == 2 && Targets == 2 && Hits == 2 && CountFollowUp(ctx) - ev0 == 1 && ctx.RandomNumbersIndex - rng0 == 0,
           "PROBE.heroReference.dyingEnemyWarlord:adjacent=leftWing[0]+rightWing[0].twoHits.event1.rng0", Counters() + " body=" + body + " follow=" + claims + " evDelta=" + (CountFollowUp(ctx) - ev0));
        Ok(hero.Health <= 0 && lFront.IsAlive && lFront.Health == 2 && rFront.IsAlive && rFront.Health == 2 && lNext.IsAlive && lNext.Health == 4 && rNext.IsAlive && rNext.Health == 4,
           "PROBE.heroReference.warlordDead(5-5).leftFrontSlot3 4->2.rightFrontSlot5 4->2.slot2&slot6 untouched", "hero=" + Ds(hero) + " L0=" + Ds(lFront) + " L1=" + Ds(lNext) + " R0=" + Ds(rFront) + " R1=" + Ds(rNext));
    }

    // ================================================================== 漂移回落：live truth DTO 临时改一格（finally InstallFromJson 还原）⇒ 本 owner 不认领、零计数零半执行、旧正文接手不抛
    static void DriftTruth(List<CardDef> pool, string originalTruth, string what, Action<CardAbilitiesTruth.CardDto> mutate, int seed)
    {
        bool mutated = false, owns = true, clean = true; int rc = -99;
        try
        {
            var tc = CardAbilitiesTruth.Find("ASH73");
            if (tc == null || tc.abilities == null || tc.abilities.Length != 2 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 2 || tc.abilities[1] == null || tc.abilities[1].logic == null || tc.abilities[1].logic.Length != 1)
            { Ok(false, "DRIFT.truth[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc); mutated = true;
            ResetMine();
            var card = Get(pool, "ASH73");
            var ctx = Ready(pool, seed);
            var target = PlaceReady(ctx, 1, 3, Body("B483_DR_T", 1, 0, 5));
            var outer = PlaceReady(ctx, 1, 2, Body("B483_DR_OUTER", 1, 0, 4));
            if (target == null || outer == null || card == null) { Ok(false, "DRIFT.truth[" + what + "].poolFixture", "null"); return; }
            owns = RuleCore.StructuredAsh73OwnsForTest(card);
            try { rc = PlayAsh73(ctx, card, target, 3); }
            catch (Exception e) { clean = false; what += " [legacy threw " + e.GetType().Name + ": " + e.Message + "]"; }
            bool fallbackDidSomething = !target.IsAlive || target.Health < 5;
            Ok(mutated && !owns && clean && rc == RuleCodes.OK && AllZero(),
               "DRIFT.truth.mutate[" + what + "].notOwned.ownerCountersAll0.legacyFallbackNoThrow", "owns=" + owns + " rc=" + rc + " clean=" + clean + " legacyTarget=" + Ds(target) + " legacyTouched=" + fallbackDidSomething + " | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT.truth.mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(originalTruth)) CardAbilitiesTruth.InstallFromJson(originalTruth); }
    }

    static void DriftRuntimeAndRestored(List<CardDef> pool, string originalTruth)
    {
        // 运行时卡面漂移：同 id/名/正文，但 cost99 ≠ truth 5 ⇒ 整卡回旧正文，本 owner 全 0；旧路照常扣 99 并结算
        ResetMine();
        var ctx = Ready(pool, 48330);
        var ps = ctx.Players[0]; ps.Energy = 500; ps.MaxEnergy = 500;
        var target = PlaceReady(ctx, 1, 3, Body("B483_DR_RT_T", 1, 0, 5));
        var outer = PlaceReady(ctx, 1, 2, Body("B483_DR_RT_OUTER", 1, 0, 4));
        var fakeCost = new CardDef("ASH73", "Whirling Death", "tactic", RealDesc, "rare", "SaimHann", 99, 0, 0, 0);
        if (target == null || outer == null) { Ok(false, "DRIFT.runtime.fixture"); return; }
        int ev0 = CountFollowUp(ctx);
        int rc = PlayAsh73(ctx, fakeCost, target, 3);
        Ok(rc == RuleCodes.OK && ps.Energy == 401 && AllZero(), "DRIFT.runtime.cost99.notOwned.ownerCountersAll0.legacyPaid99AndHandled", "rc=" + rc + " energy=" + ps.Energy + " " + Counters());
        int legacyEv = CountFollowUp(ctx) - ev0;
        bool legacyTouched = !target.IsAlive || target.Health < 5;
        Debug.Log(Tag + " INFO DRIFT.runtime.cost99 legacy diagnostic: target=" + Ds(target) + " outer=" + Ds(outer) + " followEvents=" + legacyEv);
        Ok(legacyTouched, "DRIFT.runtime.cost99.oldTextPathStillDamagesTarget(notClaimedByNewOwner)", "target=" + Ds(target) + " legacyEv=" + legacyEv);

        // truth 还原后：重新认领，真 PlayTactic 正常跑完整 owner
        ResetMine();
        var card = Get(pool, "ASH73");
        Ok(card != null && RuleCore.StructuredAsh73OwnsForTest(card), "DRIFT.restored.ASH73.ownedAgain");
        var ctx2 = Ready(pool, 48331);
        var os2 = ctx2.Players[1];
        var t2 = PlaceReady(ctx2, 1, 3, Body("B483_REST_T", 1, 0, 5));
        var nb2 = PlaceReady(ctx2, 1, 2, Body("B483_REST_OUTER", 1, 0, 4));
        if (card == null || t2 == null || nb2 == null) { Ok(false, "DRIFT.restored.fixture"); return; }
        int ev2 = CountFollowUp(ctx2);
        int rc2 = PlayAsh73(ctx2, card, t2, 3);
        Ok(rc2 == RuleCodes.OK && Exec == 1 && Runs == 1 && Hits == 2 && !t2.IsAlive && nb2.Health == 2 && os2.Warlord.Health == 28 && CountFollowUp(ctx2) - ev2 == 1 && originalTruth != null,
           "DRIFT.restored.realPlayTactic.ownerFiresAgainOnce.targetDead.outer4->2.warlord30->28.event1", "rc=" + rc2 + " " + Counters() + " nb=" + Ds(nb2) + " hero=" + Ds(os2.Warlord));
    }

    // ================================================================== 入口
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0;
        string originalTruth = null;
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
            ResetMine();

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { PosInnerEnemyTarget(pool); }, "POS1");
            Try(delegate { PosMiddleEnemyRightWing(pool); }, "POS2");
            Try(delegate { PosOuterEnemyLeftWing(pool); }, "POS3");
            Try(delegate { PosFriendlyTarget(pool); }, "POS4");
            Try(delegate { NegTargetSurvives(pool); }, "NEG1");
            Try(delegate { EdgeArmour(pool); }, "EDGE_ARMOUR");
            Try(delegate { EdgeRemnantNeighbour(pool); }, "EDGE_REMNANT_NB");
            Try(delegate { EdgeRemnantTransformTarget(pool); }, "EDGE_REMNANT_TRANSFORM");
            Try(delegate { EdgeTwoCopiesSameTurn(pool); }, "EDGE_TWO_COPIES");
            Try(delegate { NegNoTargetAndGhost(pool); }, "NEG2");
            Try(delegate { RegressionB116Direct(pool); }, "REG_B116");
            Try(delegate { ProbeCtx50Reject(pool); }, "PROBE_CTX50");
            Try(delegate { ProbeHeroReference(pool); }, "PROBE_HERO");

            int ds = 48340;
            DriftTruth(pool, originalTruth, "logic[0][0].damage.maxDamage 5->6", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].damage.maxDamage = 6; }, ++ds);
            DriftTruth(pool, originalTruth, "logic[0][0].targetCriteria.targetsAffected 30->10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[0].targetCriteria.targetsAffected = 10; }, ++ds);
            DriftTruth(pool, originalTruth, "logic[0][1].targetCriteria.conditionsFilter 220->40", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[1].targetCriteria.conditionsFilter = 40; }, ++ds);
            DriftTruth(pool, originalTruth, "logic[0][1].targetCriteria.excludeCondition 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic[1].targetCriteria.excludeCondition = 1; }, ++ds);
            DriftTruth(pool, originalTruth, "ability[1].actingCardCriteria.targetsAffected 20->30", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].actingCardCriteria.targetsAffected = 30; }, ++ds);
            DriftTruth(pool, originalTruth, "logic[1][0].targetCriteria.maxTargets 2->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.maxTargets = 1; }, ++ds);
            DriftTruth(pool, originalTruth, "logic[1][0].targetCriteria.includeRemnants 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.includeRemnants = 0; }, ++ds);
            DriftTruth(pool, originalTruth, "logic[1][0].damage.minDamage 2->3", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].damage.minDamage = 3; }, ++ds);
            Try(delegate { DriftRuntimeAndRestored(pool, originalTruth); }, "DRIFT_RUNTIME");
            CardAbilitiesTruth.InstallFromJson(originalTruth);
        }
        catch (Exception e) { Ok(false, "RUN.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { try { if (!string.IsNullOrEmpty(originalTruth)) CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
        Debug.Log(Tag + " PASS=" + Pass + " FAIL=" + Fail + " GAP=" + Gap + " TOTAL=" + (Pass + Fail + Gap));
    }
}
