// B482_Rally97_Assert.cs — 会话 482 · B482-B「GOF97 Gargantuan Squiggoth · abilities[1] trigger0 ThisCardPlayed(Rally) → ca130 stun ×2」Editor 行为断言（TAG [B482RALLY97]）
//
// 覆盖 Core/StructuredAbility_Rally97.cs：自有白名单 1 卡 / 1 ability（abilities[1]）/ 2 行 truth（GOF97|normal|1|0 ta30 target · GOF97|normal|1|1 ta110 adjacentToTargetIfMeetsCriteria enemyUnits=1 includeHero=1 includeMinions=1 includeRemnants=1）。
// 真实入口（正例/负例/边界/生命周期全走真 RuleCore.PlayCard(ctx,p,handIdx,slot,out landed,chosen) → 已在场 GOF97 → FireTriggerOnBoard(unit,"rally",chosen) → FireTriggerAt → structuredPilotOwned 判 StructuredRally97OwnsKeyword → PumpActionQueues → FireTriggerDeferred → ExecuteStructuredPilotKeyword → TryExecuteStructuredRally97Keyword → RunStructuredRally97 → CtlStunOne(唯一 stun 原语)；不直调 Execute 探针冒充全链）。
// 原版语义见 owner 文件头注（Ghidra 本轮实读）：打出时 thisCard=actingCard=GOF97 · targetCard=点定者；ca130 逐目标 AddStun(0x11)；
//   row0 ta30 原样取 targetCard（不筛）；row1 ta110 池 = GetAdjacentUnits(bm,targetCard)（督导军：[左0,右0]；随从：外侧 i+1 后内侧 i-1/督军；不含自己；只同翼）再经 36 格 enemyUnits+hero+minions+remnants 筛，无裁剪无随机。
// 断言只看可观察状态：UnitState.IsStunned / Keywords["stun"] 原始层数 / StunnedAtStartOfTurn / 血量攻防不变 / ctx.RandomNumbersIndex / 本 owner 诊断计数（仅证「谁认领」，不用日志串自证行为）/ 既有 owner 计数。
// 口径：本代理只做 Roslyn typecheck 与静态自检；**未运行 Unity / Editor / Player / 原版**，PASS/FAIL 以主对话 Unity batchmode 实跑为准。
// 独立运行：Unity -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B482_Rally97_Assert.Run -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B482_Rally97_Assert
{
    const string Tag = "[B482RALLY97]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);
    static readonly string[] OwnedIds = { "GOF97" };

    const string CanonR0 = "chosenAbility=130;targetCriteria=targetsAffected=30";
    const string CanonR1 = "chosenAbility=130;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=110";
    const string CanonMobAb = "trigger=300";
    const string CanonMobLg = "chosenAbility=10;damage=maxDamage=1;minDamage=1;targetCriteria=enemyUnits=1;includeHero=1;includeMinions=1;includeRemnants=1;targetsAffected=10";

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
    //  夹具（同 B477/B480 已实跑夹具）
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
        var d0 = new List<CardDef> { new CardDef("B482R97_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B482R97_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
            for (int i = 0; i < 24; i++)
                ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B482R97_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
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
    static int FreePlaySlot(PlayerState ps)
    {
        int[] order = { 5, 6, 7, 8, 3, 2, 1, 0 };
        for (int i = 0; i < order.Length; i++) if (ps.Board[order[i]] == null) return order[i];
        return -1;
    }
    /// <summary>真实从手牌打出：入合法空槽 → RuleCore.PlayCard(..., chosen) → PumpActionQueues；返回棋盘上落地的 UnitState（同一实例）。</summary>
    static UnitState PlayRally(BattleContext ctx, int p, CardDef card, UnitState chosen, out int code, out int landed)
    {
        code = -99; landed = -1;
        if (ctx == null || card == null) return null;
        var ps = ctx.Players[p];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        int slot = FreePlaySlot(ps);
        code = RuleCore.PlayCard(ctx, p, ps.Hand.Count - 1, slot, out landed, chosen);
        RuleCore.PumpActionQueues(ctx);
        if (landed >= 0 && BoardSpec.IsValid(landed) && ps.Board[landed] != null && ReferenceEquals(ps.Board[landed].Instance, inst)) return ps.Board[landed];
        return null;
    }
    static int KwRaw(UnitState u, string kw)
    {
        if (u == null) return -1; int v;
        return u.Keywords.TryGetValue(kw, out v) ? v : 0;
    }
    static bool Stunned(UnitState u) { return u != null && u.IsStunned && u.Has(KeywordTable.Stun) && KwRaw(u, "stun") == 1 && u.StunnedAtStartOfTurn == false && u.IsAlive; }
    static bool Clean(UnitState u) { return u != null && !u.IsStunned && !u.Has(KeywordTable.Stun) && KwRaw(u, "stun") == 0 && u.StunnedAtStartOfTurn == false; }
    static bool StatsEq(UnitState u, int atk, int rng, int hp, int armour = 0)
    {
        return u != null && u.Attack == atk && u.RangedAttack == rng && u.Health == hp && u.Armor == armour && u.IsAlive;
    }
    static string Stats(UnitState u)
    {
        return u == null ? "null" : (u.Name + "{" + u.Attack + "/" + u.RangedAttack + "/" + u.Armor + "/" + u.Health + "/" + u.MaxHealth + " alive=" + u.IsAlive + " remnant=" + u.IsRemnant + " stun=" + u.IsStunned + " raw=" + KwRaw(u, "stun") + " flag=" + u.StunnedAtStartOfTurn + "}");
    }
    struct StatSnap { public int Atk, Rng, Arm, Hp, MaxHp; }
    static StatSnap Snap(UnitState u) { return new StatSnap { Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, MaxHp = u.MaxHealth }; }
    static bool Same(UnitState u, StatSnap s) { return u != null && u.IsAlive && u.Attack == s.Atk && u.RangedAttack == s.Rng && u.Armor == s.Arm && u.Health == s.Hp && u.MaxHealth == s.MaxHp; }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    // ---- 计数器 ----
    static void ResetCounters()
    {
        RuleCore.ResetStructuredRally97ForTest();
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
        RuleCore.ResetStructuredMob97ForTest();
    }
    static int RE { get { return RuleCore.StructuredRally97ExecutionsForTest; } }
    static int RNull { get { return RuleCore.StructuredRally97NullTargetExecutionsForTest; } }
    static int R0 { get { return RuleCore.StructuredRally97Row0AppliedForTest; } }
    static int R1Pool { get { return RuleCore.StructuredRally97Row1PooledForTest; } }
    static int R1Elig { get { return RuleCore.StructuredRally97Row1EligibleForTest; } }
    static int R1 { get { return RuleCore.StructuredRally97Row1AppliedForTest; } }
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
    static int TickExec { get { return RuleCore.StructuredTriggerEffectInCardExecutionsForTest; } }
    static int Mob97Exec { get { return RuleCore.StructuredMob97ExecutionsForTest; } }
    static int Mob97Applied { get { return RuleCore.StructuredMob97AppliedTargetsForTest; } }
    static bool OthersZero()
    {
        return PilotExec == 0 && DhExec == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && TgExec == 0 && TraitExec == 0 && VfxExec == 0
            && ActiveExec == 0 && MhbExec == 0 && CtrlExec == 0 && GtExec == 0 && R2Exec == 0 && Gcr3Exec == 0 && Uar3bExec == 0
            && M300Exec == 0 && CodexExec == 0 && TickExec == 0 && Mob97Exec == 0;
    }
    static bool OnlyRally(int exec, int nullExec, int row0, int pooled, int eligible, int row1)
    {
        return RE == exec && RNull == nullExec && R0 == row0 && R1Pool == pooled && R1Elig == eligible && R1 == row1 && OthersZero();
    }
    static string Counters()
    {
        return "rally97[exec=" + RE + " null=" + RNull + " r0=" + R0 + " pool=" + R1Pool + " elig=" + R1Elig + " r1=" + R1 + "] othersZero=" + OthersZero()
            + " ctrl=" + CtrlExec + " mob97=" + Mob97Exec + "/" + Mob97Applied + " pilot=" + PilotExec + " scb=" + ScbExec + " trait=" + TraitExec + " gcr3=" + Gcr3Exec + " m300=" + M300Exec;
    }

    // ==================================================================
    //  DATA：白名单 / truth 快照 / 实卡形状 / 互斥与回归归属
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        Ok(pool != null && pool.Count >= 1142, "DATA.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
        Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "DATA.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var ids = RuleCore.StructuredRally97IdsForTest();
        Ok(RuleCore.StructuredRally97CountForTest == 1 && ids != null && ids.Length == 1 && ids[0] == "GOF97", "DATA.whitelist.exactlyOneRow.GOF97", "ids=" + (ids == null ? "null" : string.Join(",", ids)));
        var snaps = RuleCore.StructuredRally97SnapshotsForTest();
        var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
        Ok(s != null && s.CardId == "GOF97" && s.Name == "Gargantuan Squiggoth" && s.Cost == 10 && s.CardType == 0
           && s.RallyAbilityIndex == 1 && s.TriggerNumber == 0 && s.Ca == 130 && s.LogicCount == 2
           && s.RallyLogic0Canon == CanonR0 && s.RallyLogic1Canon == CanonR1 && s.MobAbilityCanon == CanonMobAb && s.MobLogicCanon == CanonMobLg
           && s.R0TargetsAffected == 30 && s.R1TargetsAffected == 110 && s.R1EnemyUnits == 1 && s.R1IncludeHero == 1 && s.R1IncludeMinions == 1 && s.R1IncludeRemnants == 1,
           "DATA.snapshot.GOF97.ab1.rallyTwoRows.auditValues", s == null ? "null" : (s.CardId + " ab" + s.RallyAbilityIndex + " trig" + s.TriggerNumber + " ca" + s.Ca + " lg" + s.LogicCount + " R1=" + s.R1TargetsAffected + "/" + s.R1EnemyUnits + "/" + s.R1IncludeHero + "/" + s.R1IncludeMinions + "/" + s.R1IncludeRemnants));
        var tc = CardAbilitiesTruth.Find("GOF97");
        bool truthOk = tc != null && tc.abilities != null && tc.abilities.Length == 3 && tc.cardType == 0;
        if (truthOk)
        {
            var a0 = tc.abilities[0]; var a1 = tc.abilities[1]; var a2 = tc.abilities[2];
            truthOk = a0 != null && a0.trigger == 0 && (a0.logic == null || a0.logic.Length == 0)
                && a1 != null && a1.trigger == 0 && a1.logic != null && a1.logic.Length == 2 && a1.logic[0] != null && a1.logic[1] != null
                && a1.logic[0].chosenAbility == 130 && a1.logic[0].targetCriteria != null && a1.logic[0].targetCriteria.targetsAffected == 30 && a1.logic[0].targetCriteria.enemyUnits == 0 && a1.logic[0].targetCriteria.includeHero == 0 && a1.logic[0].targetCriteria.includeMinions == 0 && a1.logic[0].targetCriteria.includeRemnants == 0
                && a1.logic[1].chosenAbility == 130 && a1.logic[1].targetCriteria != null && a1.logic[1].targetCriteria.targetsAffected == 110 && a1.logic[1].targetCriteria.enemyUnits == 1 && a1.logic[1].targetCriteria.includeHero == 1 && a1.logic[1].targetCriteria.includeMinions == 1 && a1.logic[1].targetCriteria.includeRemnants == 1 && a1.logic[1].targetCriteria.friendlyUnits == 0
                && a2 != null && a2.trigger == 300 && a2.logic != null && a2.logic.Length == 1 && a2.logic[0] != null && a2.logic[0].chosenAbility == 10;
        }
        Ok(truthOk, "DATA.truth.GOF97.ab0empty.ab1trigger0.twoCa130.ab2mob300", "");
        var card = Get(pool, "GOF97");
        Ok(card != null && card.CardType == 0 && card.IsUnit && card.Cost == 10 && card.Name == "Gargantuan Squiggoth" && card.Health == 13 && card.Attack == 10 && card.RangedAttack == 7,
           "DATA.runtimeCard.GOF97.unit.cost10.stats10_7_13", card == null ? "null" : ("cost=" + card.Cost + " atk=" + card.Attack + " rng=" + card.RangedAttack + " hp=" + card.Health));
        Ok(card != null && RuleCore.StructuredRally97OwnsKeywordForTest(card, "rally"), "DATA.owns.GOF97.rally.true");
        bool kwNeg = card != null && !RuleCore.StructuredRally97OwnsKeywordForTest(card, "mob") && !RuleCore.StructuredRally97OwnsKeywordForTest(card, "stomp") && !RuleCore.StructuredRally97OwnsKeywordForTest(card, "stompb")
            && !RuleCore.StructuredRally97OwnsKeywordForTest(card, "codex") && !RuleCore.StructuredRally97OwnsKeywordForTest(card, "rallyx") && !RuleCore.StructuredRally97OwnsKeywordForTest(card, "") && !RuleCore.StructuredRally97OwnsKeywordForTest(card, null)
            && !RuleCore.StructuredRally97OwnsKeywordForTest(null, "rally");
        Ok(kwNeg, "DATA.owns.GOF97.nonRallyKeywordsAndNullRejected");
        // 旧 owner 行不被抢：GOF97 mob 仍归 Mob97；GOF97 不在 Control 表；其它 rally(ta30 stun / 各种 rally) 卡不进本表
        Ok(card != null && RuleCore.StructuredMob97OwnsKeywordForTest(card, "mob") && !RuleCore.StructuredMob97OwnsKeywordForTest(card, "rally") && !RuleCore.StructuredControlOwnsKeywordForTest(card, "rally"),
           "DATA.oldOwners.GOF97.mobStillMob97.rallyNotMob97.notControl");
        string[] oldRally = { "ASH15", "DA35", "AM10", "SW13", "TAU67", "AM19", "ASH70", "GOF7", "GOF60", "SW30", "SW12", "TAU35", "UM2", "EC32", "DA4", "TAU71" };
        bool notStolen = true; string bad = "";
        for (int i = 0; i < oldRally.Length; i++)
        {
            var c = Get(pool, oldRally[i]);
            if (c != null && RuleCore.StructuredRally97OwnsKeywordForTest(c, "rally")) { notStolen = false; bad += " " + oldRally[i]; }
        }
        Ok(notStolen, "DATA.negative.otherRallyCardsNotOwned." + oldRally.Length, bad);
        Ok(RuleCore.StructuredControlOwnsKeywordForTest(Get(pool, "ASH15"), "rally") && RuleCore.StructuredControlOwnsKeywordForTest(Get(pool, "DA35"), "rally") && !RuleCore.StructuredRally97OwnsKeywordForTest(Get(pool, "ASH15"), "rally") && !RuleCore.StructuredRally97OwnsKeywordForTest(Get(pool, "DA35"), "rally"),
           "DATA.control.ASH15/DA35.rallyOwnersUnchanged");
        // 合成伪卡：id/name/cost 像 GOF97 但没有运行期 triggerAbilityIndices 投影 ⇒ 形状闸拒（不认领）
        var fake = new CardDef("GOF97", "Gargantuan Squiggoth", "unit", "", "epic", "Goff", 10, 10, 13, 7);
        Ok(!RuleCore.StructuredRally97OwnsKeywordForTest(fake, "rally"), "DATA.negative.fakeGOF97WithoutRuntimeProjection.rejected");
        Ok(RE == 0 && RNull == 0 && R0 == 0 && R1Pool == 0 && R1Elig == 0 && R1 == 0 && OthersZero(), "DATA.ownershipQueriesReadOnly.noCounters", Counters());
    }

    // ==================================================================
    //  正例：真 PlayCard GOF97（P0）逐目标类别
    // ==================================================================
    static void PosInnerMinionTarget(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48201); var os = ctx.Players[1]; var W0 = ctx.Players[0].Warlord;
        var A = PlaceReady(ctx, 1, 3, Body("R97_A", 4, 0, 20));          // 左翼 idx0（贴督军）= 被点定目标
        var B = PlaceReady(ctx, 1, 2, Body("R97_B", 3, 0, 18));          // 左翼 idx1（外侧一格）= 相邻
        var C = PlaceReady(ctx, 1, 1, Body("R97_C", 5, 0, 17));          // 左翼 idx2（隔一格）= 不相邻
        var D = PlaceReady(ctx, 1, 5, Body("R97_D", 2, 0, 16));          // 右翼 idx0 = 不相邻
        var E = PlaceReady(ctx, 1, 6, Body("R97_E", 6, 0, 15));          // 右翼 idx1 = 不相邻
        var W1 = os.Warlord;
        if (card == null || A == null || B == null || C == null || D == null || E == null || W1 == null || W0 == null) { Ok(false, "POS.innerMinion.fixture", "null"); return; }
        var sW1 = Snap(W1);
        int rng0 = ctx.RandomNumbersIndex;
        int code; int landed; var played = PlayRally(ctx, 0, card, A, out code, out landed);
        bool ok = card != null && code == RuleCodes.OK && played != null && landed >= 0 && ReferenceEquals(ctx.Players[0].Board[landed], played) && played.Card != null && played.Card.Id == "GOF97" && ctx.Players[0].Energy == 10 && ctx.Players[0].Hand.Count == 0;
        bool st = Stunned(A) && Stunned(B) && Stunned(W1) && Clean(C) && Clean(D) && Clean(E) && Clean(W0) && Clean(played);
        bool stats = StatsEq(A, 4, 0, 20) && StatsEq(B, 3, 0, 18) && StatsEq(C, 5, 0, 17) && StatsEq(D, 2, 0, 16) && StatsEq(E, 6, 0, 15) && Same(W1, sW1);
        bool counters = OnlyRally(1, 0, 1, 2, 2, 2);
        bool rng = ctx.RandomNumbersIndex - rng0 == 0;
        Ok(ok && st && stats && counters && rng, "POS.innerMinionTarget.row0ChosenA.row1OuterB+enemyHeroW1.othersClean.statsUnchanged.rngDelta0",
           "code=" + code + " landed=" + landed + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " A" + Stats(A) + " B" + Stats(B) + " C" + Stats(C) + " D" + Stats(D) + " E" + Stats(E) + " W1" + Stats(W1) + " played" + Stats(played) + " | " + Counters());
        if (ok && st && counters) Covered.Add("GOF97");
    }

    static void PosMiddleMinionTarget(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48202); var os = ctx.Players[1];
        var D0 = PlaceReady(ctx, 1, 3, Body("R97_MID_IN", 3, 0, 20));      // 左翼 idx0（内侧邻格）
        var A = PlaceReady(ctx, 1, 2, Body("R97_MID_T", 4, 0, 20));       // 左翼 idx1 = 目标（中间）
        var B = PlaceReady(ctx, 1, 1, Body("R97_MID_OUT", 5, 0, 20));     // 左翼 idx2（外侧邻格）
        var R = PlaceReady(ctx, 1, 5, Body("R97_MID_OTHER", 2, 0, 20));   // 右翼（另一翼）
        var W1 = os.Warlord;
        if (card == null || D0 == null || A == null || B == null || R == null || W1 == null) { Ok(false, "POS.middle.fixture", "null"); return; }
        var sW1 = Snap(W1);
        int code; int landed; var played = PlayRally(ctx, 0, card, A, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && RNull == 0;
        bool st = Stunned(A) && Stunned(D0) && Stunned(B) && Clean(W1) && Clean(R) && Clean(played) && Clean(ctx.Players[0].Warlord);
        bool stats = StatsEq(A, 4, 0, 20) && StatsEq(D0, 3, 0, 20) && StatsEq(B, 5, 0, 20) && Same(W1, sW1);
        Ok(ok && st && stats && OnlyRally(1, 0, 1, 2, 2, 2), "POS.middleMinionTarget.row0A.row1BothSameWingNeighbours(D0+B).heroNotIncluded.otherWingNotIncluded",
           "code=" + code + " A" + Stats(A) + " D0" + Stats(D0) + " B" + Stats(B) + " W1" + Stats(W1) + " R" + Stats(R) + " | " + Counters());
    }

    static void PosOuterMinionTarget(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48203); var os = ctx.Players[1];
        var X = PlaceReady(ctx, 1, 5, Body("R97_OUT_IN", 2, 0, 20));       // 右翼 idx0
        var Y = PlaceReady(ctx, 1, 6, Body("R97_OUT_MID", 3, 0, 20));      // 右翼 idx1（内侧邻格）
        var Z = PlaceReady(ctx, 1, 7, Body("R97_OUT_T", 4, 0, 20));        // 右翼 idx2 = 目标（最外侧）
        var L0 = PlaceReady(ctx, 1, 3, Body("R97_OUT_L0", 5, 0, 20));      // 左翼（另一翼最内格，不相邻）
        var L1 = PlaceReady(ctx, 1, 2, Body("R97_OUT_L1", 6, 0, 20));      // 左翼 idx1
        var W1 = os.Warlord;
        if (card == null || X == null || Y == null || Z == null || L0 == null || L1 == null || W1 == null) { Ok(false, "POS.outer.fixture", "null"); return; }
        var sW1 = Snap(W1);
        int code; int landed; var played = PlayRally(ctx, 0, card, Z, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && RNull == 0;
        bool st = Stunned(Z) && Stunned(Y) && Clean(X) && Clean(W1) && Clean(L0) && Clean(L1) && Clean(played) && Clean(ctx.Players[0].Warlord);
        bool stats = StatsEq(Z, 4, 0, 20) && StatsEq(Y, 3, 0, 20) && StatsEq(X, 2, 0, 20) && Same(W1, sW1) && StatsEq(L0, 5, 0, 20) && StatsEq(L1, 6, 0, 20);
        Ok(ok && st && stats && OnlyRally(1, 0, 1, 1, 1, 1), "POS.outermostMinionTarget.rightWingIdx2.row1OnlyInnerSameWingNeighbourY.noOuterHero.crossWingNotAdjacent",
           "code=" + code + " Z" + Stats(Z) + " Y" + Stats(Y) + " X" + Stats(X) + " W1" + Stats(W1) + " L0" + Stats(L0) + " L1" + Stats(L1) + " | " + Counters());
    }

    static void PosHeroTarget(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48204); var os = ctx.Players[1];
        var L0 = PlaceReady(ctx, 1, 3, Body("R97_HERO_L0", 3, 0, 20));     // 左翼 idx0 = 贴敌方督军
        var L1 = PlaceReady(ctx, 1, 2, Body("R97_HERO_L1", 4, 0, 20));     // 左翼 idx1（不与督军相邻）
        var R0 = PlaceReady(ctx, 1, 5, Body("R97_HERO_R0", 5, 0, 20));     // 右翼 idx0 = 贴敌方督军
        var R1 = PlaceReady(ctx, 1, 6, Body("R97_HERO_R1", 6, 0, 20));     // 右翼 idx1
        var W1 = os.Warlord;
        if (card == null || L0 == null || L1 == null || R0 == null || R1 == null || W1 == null) { Ok(false, "POS.hero.fixture", "null"); return; }
        var sW1 = Snap(W1);
        int code; int landed; var played = PlayRally(ctx, 0, card, W1, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && RNull == 0;
        bool st = Stunned(W1) && Stunned(L0) && Stunned(R0) && Clean(L1) && Clean(R1) && Clean(played) && Clean(ctx.Players[0].Warlord);
        bool stats = Same(W1, sW1) && StatsEq(L0, 3, 0, 20) && StatsEq(R0, 5, 0, 20) && StatsEq(L1, 4, 0, 20) && StatsEq(R1, 6, 0, 20);
        Ok(ok && st && stats && OnlyRally(1, 0, 1, 2, 2, 2), "POS.enemyHeroTarget.row0Warlord.row1LeftInnerL0+RightInnerR0.orderLeftThenRight.twoAwayNotStunned",
           "code=" + code + " W1" + Stats(W1) + " L0" + Stats(L0) + " R0" + Stats(R0) + " L1" + Stats(L1) + " R1" + Stats(R1) + " | " + Counters());
    }

    static void PosRemnantAdjacent(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48205); var os = ctx.Players[1];
        var A = PlaceReady(ctx, 1, 3, Body("R97_REM_T", 4, 0, 20));        // 左翼 idx0 = 目标
        var M = PlaceReady(ctx, 1, 2, Body("R97_REM_M", 0, 0, 3));         // 左翼 idx1 = 残骸（外侧邻格）
        var W1 = os.Warlord;
        if (card == null || A == null || M == null || W1 == null) { Ok(false, "POS.remnant.fixture", "null"); return; }
        var sW1 = Snap(W1);
        M.IsRemnant = true;
        int code; int landed; var played = PlayRally(ctx, 0, card, A, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && RNull == 0;
        bool st = Stunned(A) && Stunned(M) && Stunned(W1) && Clean(played) && Clean(ctx.Players[0].Warlord);
        bool stats = StatsEq(A, 4, 0, 20) && M.IsRemnant && M.Health == 3 && M.MaxHealth == 3 && M.IsAlive && Same(W1, sW1);
        Ok(ok && st && stats && OnlyRally(1, 0, 1, 2, 2, 2), "POS.adjacentRemnantIncluded(includeRemnants1).remnantGetsStun.remnantFlagAndStatsStay",
           "code=" + code + " A" + Stats(A) + " M" + Stats(M) + " W1" + Stats(W1) + " | " + Counters());
    }

    static void PosSeat1Symmetric(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48207); ctx.Active = 1;
        var A = PlaceReady(ctx, 0, 3, Body("R97_S1_A", 4, 0, 20));         // P0 左翼 idx0 = 目标
        var B = PlaceReady(ctx, 0, 2, Body("R97_S1_B", 3, 0, 18));         // P0 左翼 idx1 = 相邻外侧
        var R = PlaceReady(ctx, 0, 5, Body("R97_S1_R", 5, 0, 17));         // P0 右翼 idx0 = 不相邻
        var W0 = ctx.Players[0].Warlord; var W1 = ctx.Players[1].Warlord;
        if (card == null || A == null || B == null || R == null || W0 == null || W1 == null) { Ok(false, "POS.seat1.fixture", "null"); return; }
        var sW0 = Snap(W0);
        int code; int landed; var played = PlayRally(ctx, 1, card, A, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && landed >= 0 && ReferenceEquals(ctx.Players[1].Board[landed], played) && ctx.Players[1].Energy == 10;
        bool st = Stunned(A) && Stunned(B) && Stunned(W0) && Clean(R) && Clean(W1) && Clean(played);
        bool stats = StatsEq(A, 4, 0, 20) && StatsEq(B, 3, 0, 18) && StatsEq(R, 5, 0, 17) && Same(W0, sW0);
        Ok(ok && st && stats && OnlyRally(1, 0, 1, 2, 2, 2), "POS.seat1.symmetric.enemyIsP0.ownerFromCarrierSeat.ta110RelativeToCaster",
           "code=" + code + " landed=" + landed + " A" + Stats(A) + " B" + Stats(B) + " W0" + Stats(W0) + " R" + Stats(R) + " W1" + Stats(W1) + " played" + Stats(played) + " | " + Counters());
    }

    // ==================================================================
    //  负例 / 边界：目标为空、非法阵营、不可晕、已晕、目标已离场
    // ==================================================================
    static void NegNullChosen(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48211); var os = ctx.Players[1];
        var A = PlaceReady(ctx, 1, 3, Body("R97_NULL_A", 4, 0, 20));
        var B = PlaceReady(ctx, 1, 2, Body("R97_NULL_B", 3, 0, 18));
        var W1 = os.Warlord;
        if (card == null || A == null || B == null || W1 == null) { Ok(false, "NEG.null.fixture", "null"); return; }
        var sW1 = Snap(W1);
        int rng0 = ctx.RandomNumbersIndex;
        int code; int landed; var played = PlayRally(ctx, 0, card, null, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && Clean(A) && Clean(B) && Clean(W1) && Clean(played) && Clean(ctx.Players[0].Warlord)
            && StatsEq(A, 4, 0, 20) && StatsEq(B, 3, 0, 18) && Same(W1, sW1)
            && ctx.RandomNumbersIndex - rng0 == 0 && OnlyRally(1, 1, 0, 0, 0, 0);
        Ok(ok, "NEG.nullChosen.targetedCardWithoutTarget:originalNoThisCardPlayed.ta30+ta110Empty.ownerClaimsZeroEffect.legacyNotRun.rng0",
           "code=" + code + " rngDelta=" + (ctx.RandomNumbersIndex - rng0) + " A" + Stats(A) + " B" + Stats(B) + " W1" + Stats(W1) + " | " + Counters());
    }

    static void NegFriendlyChosen(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48212); var ps = ctx.Players[0]; var W0 = ps.Warlord;
        var F = PlaceReady(ctx, 0, 3, Body("R97_FRIEND_F", 3, 0, 10));      // 己方左翼 idx0 = 被点定（非 UI 合法目标）
        if (card == null || F == null || W0 == null) { Ok(false, "NEG.friendly.fixture", "null"); return; }
        var sW0 = Snap(W0);
        int code; int landed; var played = PlayRally(ctx, 0, card, F, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null;
        // row0 ta30 原样返回点定者不筛侧 ⇒ 友方 F 被晕；row1 相邻池=[己方督军 W0]，enemyUnits=1 相对施放方 ⇒ 淘汰，W0 不晕
        bool st = Stunned(F) && Clean(W0) && Clean(played) && StatsEq(F, 3, 0, 10) && Same(W0, sW0);
        Ok(ok && st && OnlyRally(1, 0, 1, 1, 0, 0), "NEG.friendlyChosen.ta30Row0Unfiltered.stunsPointedFriendOnly.row1EnemyUnitsGateRejectsAllOwnSideAdjacent.eligible0",
           "code=" + code + " F" + Stats(F) + " W0" + Stats(W0) + " played" + Stats(played) + " | " + Counters());
    }

    static void NegUnstunnableChosen(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48213); var os = ctx.Players[1];
        var A = PlaceReady(ctx, 1, 3, Body("R97_UNSTUN_A", 4, 0, 20));
        var B = PlaceReady(ctx, 1, 2, Body("R97_UNSTUN_B", 3, 0, 18));
        var W1 = os.Warlord;
        if (card == null || A == null || B == null || W1 == null) { Ok(false, "NEG.unstunnable.fixture", "null"); return; }
        var sW1 = Snap(W1);
        A.AddKeyword("unstunnable", 1);
        int code; int landed; var played = PlayRally(ctx, 0, card, A, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null;
        bool gate = KwRaw(A, "unstunnable") == 1 && Clean(A) && KwRaw(A, "stun") == 0 && StatsEq(A, 4, 0, 20);
        bool adjStill = Stunned(B) && Stunned(W1) && StatsEq(B, 3, 0, 18) && Same(W1, sW1);
        Ok(ok && gate && adjStill && Clean(played) && OnlyRally(1, 0, 0, 2, 2, 2), "NEG.unstunnableChosen.row0StunGateRejectsOnlyA.adjacentB+heroStillStunnedByRow1(noTrait/condFilter).statsUnchanged",
           "code=" + code + " A" + Stats(A) + " B" + Stats(B) + " W1" + Stats(W1) + " | " + Counters());
    }

    static void NegAlreadyStunnedTarget(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48214); var os = ctx.Players[1];
        var A = PlaceReady(ctx, 1, 3, Body("R97_ALREADY_A", 4, 0, 20));
        var B = PlaceReady(ctx, 1, 2, Body("R97_ALREADY_B", 3, 0, 18));
        var W1 = os.Warlord;
        if (card == null || A == null || B == null || W1 == null) { Ok(false, "EDGE.already.fixture", "null"); return; }
        var sW1 = Snap(W1);
        A.AddKeyword(KeywordTable.Stun, 1);
        int code; int landed; var played = PlayRally(ctx, 0, card, A, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null;
        bool noStack = Stunned(A) && KwRaw(A, "stun") == 1 && A.IsStunned && StatsEq(A, 4, 0, 20);
        bool others = Stunned(B) && Stunned(W1) && Clean(played);
        Ok(ok && noStack && others && OnlyRally(1, 0, 1, 2, 2, 2), "EDGE.alreadyStunnedTarget.reapplyReturnsTrueButRawStaysOneLayer.adjacentStillGetFirstLayer",
           "code=" + code + " A" + Stats(A) + " B" + Stats(B) + " W1" + Stats(W1) + " | " + Counters());
    }

    static void NegDeadChosen(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48215); var os = ctx.Players[1];
        var A = PlaceReady(ctx, 1, 3, Body("R97_DEAD_A", 4, 0, 20));
        var B = PlaceReady(ctx, 1, 2, Body("R97_DEAD_B", 3, 0, 18));
        var W1 = os.Warlord;
        if (card == null || A == null || B == null || W1 == null) { Ok(false, "EDGE.dead.fixture", "null"); return; }
        var sW1 = Snap(W1);
        ctx.Players[1].Board[3] = null;      // 目标已不在棋盘（非法 / 已离场）
        int code; int landed; var played = PlayRally(ctx, 0, card, A, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && Clean(A) && Clean(B) && Clean(W1) && Clean(played)
            && StatsEq(A, 4, 0, 20) && StatsEq(B, 3, 0, 18) && Same(W1, sW1) && OnlyRally(1, 0, 0, 0, 0, 0);
        Ok(ok, "EDGE.offBoardTarget.row0CtlStunOneIsUnitInPlayFalse.adjacentTableEmpty.noStun.rngNone.ownerClaims",
           "code=" + code + " A" + Stats(A) + " B" + Stats(B) + " W1" + Stats(W1) + " | " + Counters());
    }

    // ==================================================================
    //  边界：时限（受害者自己下一回合末摘）/ 重复不叠层
    // ==================================================================
    static void EdgeLifecycle(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48221); var os = ctx.Players[1];
        var A = PlaceReady(ctx, 1, 3, Body("R97_LIFE_A", 4, 0, 20));
        var B = PlaceReady(ctx, 1, 2, Body("R97_LIFE_B", 3, 0, 18));
        var R = PlaceReady(ctx, 1, 5, Body("R97_LIFE_R", 5, 0, 17));
        var W1 = os.Warlord;
        if (card == null || A == null || B == null || R == null || W1 == null) { Ok(false, "EDGE.life.fixture", "null"); return; }
        var sW1 = Snap(W1);
        int code; int landed; var played = PlayRally(ctx, 0, card, A, out code, out landed);
        bool a0 = code == RuleCodes.OK && played != null && Stunned(A) && Stunned(B) && Stunned(W1) && Clean(R) && Clean(played) && ctx.Active == 0 && OnlyRally(1, 0, 1, 2, 2, 2);
        EndAndPump(ctx);
        bool a1 = ctx.Active == 1 && A.IsStunned && B.IsStunned && W1.IsStunned && KwRaw(A, "stun") == 1 && KwRaw(B, "stun") == 1 && KwRaw(W1, "stun") == 1 && !A.StunnedAtStartOfTurn && !B.StunnedAtStartOfTurn && !W1.StunnedAtStartOfTurn && Clean(R);
        BeginAndPump(ctx);
        bool a2 = ctx.Active == 1 && A.IsStunned && B.IsStunned && W1.IsStunned && A.StunnedAtStartOfTurn && B.StunnedAtStartOfTurn && W1.StunnedAtStartOfTurn && KwRaw(A, "stun") == 1 && KwRaw(B, "stun") == 1 && KwRaw(W1, "stun") == 1 && Clean(R);
        EndAndPump(ctx);
        bool a3 = ctx.Active == 0 && Clean(A) && Clean(B) && Clean(W1) && Clean(R) && Clean(played) && StatsEq(A, 4, 0, 20) && StatsEq(B, 3, 0, 18) && Same(W1, sW1) && StatsEq(R, 5, 0, 17);
        Ok(a0 && a1 && a2 && a3, "EDGE.lifecycle.stunSurvivesCasterTurnEnd.flagAtVictimsOwnTurnStart.removedAtVictimsOwnTurnEnd.restoresCleanState",
           "applied=" + a0 + " afterP0End=" + a1 + " afterP1Start=" + a2 + " afterP1End=" + a3 + " active=" + ctx.Active + " A" + Stats(A) + " B" + Stats(B) + " W1" + Stats(W1) + " | " + Counters());
    }

    static void EdgeRepeatPlay(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97"); var ctx = Ctx(pool, 48222); var os = ctx.Players[1];
        var A = PlaceReady(ctx, 1, 3, Body("R97_REP_A", 4, 0, 20));
        var B = PlaceReady(ctx, 1, 2, Body("R97_REP_B", 3, 0, 18));
        var W1 = os.Warlord;
        if (card == null || A == null || B == null || W1 == null) { Ok(false, "EDGE.repeat.fixture", "null"); return; }
        var sW1 = Snap(W1);
        int c1; int l1; var p1 = PlayRally(ctx, 0, card, A, out c1, out l1);
        bool f1 = c1 == RuleCodes.OK && p1 != null && Stunned(A) && Stunned(B) && Stunned(W1) && KwRaw(A, "stun") == 1 && KwRaw(B, "stun") == 1 && KwRaw(W1, "stun") == 1 && OnlyRally(1, 0, 1, 2, 2, 2);
        int c2; int l2; var p2 = PlayRally(ctx, 0, card, A, out c2, out l2);
        bool f2 = c2 == RuleCodes.OK && p2 != null && !ReferenceEquals(p1, p2) && Stunned(A) && Stunned(B) && Stunned(W1) && KwRaw(A, "stun") == 1 && KwRaw(B, "stun") == 1 && KwRaw(W1, "stun") == 1
            && StatsEq(A, 4, 0, 20) && StatsEq(B, 3, 0, 18) && Same(W1, sW1) && OnlyRally(2, 0, 2, 4, 4, 4);
        Ok(f1 && f2, "EDGE.repeatPlaySecondGOF97.sameTargetsAlreadyStunned:AddTraitSilentlySameIdNoStack.rawStays1.bothPlaysExecute(stuns reapplied counted)",
           "first=" + f1 + " second=" + f2 + " A" + Stats(A) + " B" + Stats(B) + " W1" + Stats(W1) + " | " + Counters());
    }

    // ==================================================================
    //  回归：旧 owner 行不被抢 / 不被截断
    // ==================================================================
    static void RegressionAsh15(List<CardDef> pool)
    {
        ResetCounters();
        var ash = Get(pool, "ASH15"); var ctx = Ctx(pool, 48231);
        var foe = PlaceReady(ctx, 1, 3, Body("R97_REG_ASH_FOE", 4, 0, 20));
        if (ash == null || foe == null) { Ok(false, "REG.ASH15.fixture", "null"); return; }
        int code; int landed; var played = PlayRally(ctx, 0, ash, foe, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && Stunned(foe) && KwRaw(foe, "stun") == 1 && StatsEq(foe, 4, 0, 20)
            && RE == 0 && RNull == 0 && R0 == 0 && R1Pool == 0 && R1Elig == 0 && R1 == 0 && CtrlExec == 1 && PilotExec == 0 && Mob97Exec == 0;
        Ok(ok, "REG.realPlayCardASH15.ta30RallyStunStillOwnedByControl(rally97Zero.ctrlExec1)",
           "code=" + code + " foe" + Stats(foe) + " | " + Counters());
    }

    static void RegressionMob97(List<CardDef> pool)
    {
        ResetCounters();
        var gof = Get(pool, "GOF97"); var ctx = Ctx(pool, 48232); var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 8, Body("R97_REG_ATK", 2, 0, 20));
        var carrier = PlaceReady(ctx, 0, 3, gof);
        var foe = PlaceReady(ctx, 1, 2, Body("R97_REG_FOE", 0, 0, 6));
        var W1 = os.Warlord;
        if (gof == null || attacker == null || carrier == null || foe == null || W1 == null) { Ok(false, "REG.MOB97.fixture", "null"); return; }
        int w1hp = W1.Health; int foehp = foe.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK && Mob97Exec >= 1 && Mob97Applied >= 1 && W1.Health < w1hp && foe.Health < foehp
            && RE == 0 && RNull == 0 && R0 == 0 && R1Pool == 0 && R1Elig == 0 && R1 == 0 && CtrlExec == 0 && !carrier.IsStunned && KwRaw(W1, "stun") == 0 && KwRaw(foe, "stun") == 0;
        Ok(ok, "REG.realMeleeAttackWithGOF97OnBoard.mobStillOwnedByMob97(rally97Zero).enemyHeroAndTargetDamaged.notStunned",
           "rc=" + rc + " enemyW=" + W1.Health + " foe=" + foe.Health + " | " + Counters());
    }

    // ==================================================================
    //  DRIFT：内存改 live truth DTO（finally InstallFromJson(original) 还原）⇒ 本 owner 不认领；真实 PlayCard GOF97 后本 owner 计数全 0、旧路接手不抛
    // ==================================================================
    static void DriftPlay(List<CardDef> pool, string original, string what, Action<CardAbilitiesTruth.CardDto> mutate, int seed)
    {
        bool mutated = false; bool owns = true; bool clean = true; int rc = -99; bool zero = false;
        try
        {
            var tc = CardAbilitiesTruth.Find("GOF97");
            if (tc == null || tc.abilities == null || tc.abilities.Length != 3 || tc.abilities[1] == null || tc.abilities[1].logic == null || tc.abilities[1].logic.Length != 2 || tc.abilities[1].logic[0] == null || tc.abilities[1].logic[1] == null)
            { Ok(false, "DRIFT.GOF97.mutate[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc); mutated = true;
            ResetCounters();
            var card = Get(pool, "GOF97");
            var ctx = Ctx(pool, seed);
            var a = PlaceReady(ctx, 1, 3, Body("R97_DRIFT_A", 4, 0, 20));
            var b = PlaceReady(ctx, 1, 2, Body("R97_DRIFT_B", 3, 0, 18));
            owns = RuleCore.StructuredRally97OwnsKeywordForTest(card, "rally");
            try
            {
                if (a != null)
                {
                    var ps = ctx.Players[0]; var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
                    rc = RuleCore.PlayCard(ctx, 0, ps.Hand.Count - 1, 5, a); RuleCore.PumpActionQueues(ctx);
                }
            }
            catch (Exception e) { clean = false; what += " [entry threw " + e.GetType().Name + ": " + e.Message + "]"; }
            zero = RE == 0 && RNull == 0 && R0 == 0 && R1Pool == 0 && R1Elig == 0 && R1 == 0 && OthersZero();
            Ok(mutated && !owns && zero && clean, "DRIFT.GOF97.mutate[" + what + "].notOwned.rally97Counters0.legacyFallbackNoThrow",
               "owns=" + owns + " playRc=" + rc + " clean=" + clean + " | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT.GOF97.mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void DriftRestored(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF97");
        bool back = RuleCore.StructuredRally97OwnsKeywordForTest(card, "rally");
        Ok(back && RE == 0 && RNull == 0 && R0 == 0 && R1Pool == 0 && R1Elig == 0 && R1 == 0 && OthersZero(), "DRIFT.restored.GOF97.ownedAgain.noCountersYet", "back=" + back + " | " + Counters());
        var ctx = Ctx(pool, 5299); var os = ctx.Players[1];
        var a = PlaceReady(ctx, 1, 3, Body("R97_REST_A", 4, 0, 20));
        var b = PlaceReady(ctx, 1, 2, Body("R97_REST_B", 3, 0, 18));
        if (card == null || a == null || b == null || os.Warlord == null) { Ok(false, "DRIFT.restored.fixture", "null"); return; }
        int code; int landed; var played = PlayRally(ctx, 0, card, a, out code, out landed);
        bool ok = code == RuleCodes.OK && played != null && Stunned(a) && Stunned(b) && Stunned(os.Warlord) && OnlyRally(1, 0, 1, 2, 2, 2);
        Ok(ok, "DRIFT.restored.realPlayCardGOF97.rally97FiresAgainOnce.ta30+adjacentOuter+heroStunned",
           "code=" + code + " a" + Stats(a) + " b" + Stats(b) + " w1" + Stats(os.Warlord) + " | " + Counters());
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
            Try(delegate { PosInnerMinionTarget(pool); }, "POS_INNER");
            Try(delegate { PosMiddleMinionTarget(pool); }, "POS_MIDDLE");
            Try(delegate { PosOuterMinionTarget(pool); }, "POS_OUTER");
            Try(delegate { PosHeroTarget(pool); }, "POS_HERO");
            Try(delegate { PosRemnantAdjacent(pool); }, "POS_REMNANT");
            Try(delegate { PosSeat1Symmetric(pool); }, "POS_SEAT1");
            Try(delegate { NegNullChosen(pool); }, "NEG_NULL");
            Try(delegate { NegFriendlyChosen(pool); }, "NEG_FRIENDLY");
            Try(delegate { NegUnstunnableChosen(pool); }, "NEG_UNSTUNNABLE");
            Try(delegate { NegAlreadyStunnedTarget(pool); }, "EDGE_ALREADY");
            Try(delegate { NegDeadChosen(pool); }, "EDGE_DEAD");
            Try(delegate { EdgeLifecycle(pool); }, "EDGE_LIFECYCLE");
            Try(delegate { EdgeRepeatPlay(pool); }, "EDGE_REPEAT");
            Try(delegate { RegressionAsh15(pool); }, "REG_ASH15");
            Try(delegate { RegressionMob97(pool); }, "REG_MOB97");

            // ── 漂移逐项（每条 1 个断言；合计 expectedDrift）────────────────────────────────────────
            int ds = 5200;
            // abilities[1] 头字段 / ability 级闸
            DriftPlay(pool, originalTruth, "ab1.trigger 0->10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].trigger = 10; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.triggerValue 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].triggerValue = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.priority 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].priority = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.abilityContext 0->40", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].abilityContext = 40; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.randomAbilityChoice 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].randomAbilityChoice = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.actingCardCriteria added ta20", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.targetCriteria added ta10 friendly", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.boardCriteria added ta10 friendly", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.multiCountCriteria added ta10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; }, ++ds);
            // abilities[1].logic 列表形状
            DriftPlay(pool, originalTruth, "ab1.logic count 2->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic = new[] { t.abilities[1].logic[0] }; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.logic count 2->3 (dup tail)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic = new[] { t.abilities[1].logic[0], t.abilities[1].logic[1], t.abilities[1].logic[0] }; }, ++ds);
            DriftPlay(pool, originalTruth, "ab1.logic[1]=null", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1] = null; }, ++ds);
            // logic[0]（ta30）
            DriftPlay(pool, originalTruth, "lg0.chosenAbility 130->110", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].chosenAbility = 110; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.playersAffected 0->10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].playersAffected = 10; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.furtherMultiplier 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].furtherMultiplier = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.chanceOfHappening 0->50", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].chanceOfHappening = 50; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.checkIfCasterInPlay 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].checkIfCasterInPlay = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.multiplier added ta10 enemy", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.targetsAffected 30->110", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.targetsAffected = 110; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.targetsAffected 30->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.targetsAffected = 0; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.enemyUnits 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.enemyUnits = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.friendlyUnits 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.friendlyUnits = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.includeHero 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.includeHero = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.includeMinions 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.includeMinions = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.includeRemnants 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.includeRemnants = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.includeSelf 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.includeSelf = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.maxTargets 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.maxTargets = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.targetSelectMethod 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.targetSelectMethod = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.conditionsFilter 0->220", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.conditionsFilter = 220; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.keywordFilter 0->35", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.keywordFilter = 35; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.excludeTrait 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.excludeTrait = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.selectFromChooseResolution 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.selectFromChooseResolution = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.targetCriteria.filterSpecificCards=[GOF1]", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].targetCriteria.filterSpecificCards = new[] { "GOF1" }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.damage sibling {1,1}", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.heal sibling {1,1}", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].heal = new CardAbilitiesTruth.HealDto { minValue = 1, maxValue = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.buff sibling buffType3 trait460", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 460 }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.handBuff sibling cardEffect", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].handBuff = new CardAbilitiesTruth.HandBuffDto { cardEffect = new CardAbilitiesTruth.BuffDto { buffType = 1, healthChange = 1 } }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.manaBuff sibling manaAmount1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].manaBuff = new CardAbilitiesTruth.ManaBuffDto { manaAmount = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg0.summon sibling unitsToSummon[GOF1]", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[0].summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF1" } }; }, ++ds);
            // logic[1]（ta110 相邻）
            DriftPlay(pool, originalTruth, "lg1.chosenAbility 130->110", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].chosenAbility = 110; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.chosenAbility 130->10", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].chosenAbility = 10; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.furtherMultiplier 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].furtherMultiplier = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.chanceOfHappening 0->50", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].chanceOfHappening = 50; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.multiplier added ta10 enemy", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeMinions = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.targetsAffected 110->100", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.targetsAffected = 100; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.targetsAffected 110->30", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.targetsAffected = 30; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.enemyUnits 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.enemyUnits = 0; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.friendlyUnits 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.friendlyUnits = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.includeHero 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.includeHero = 0; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.includeMinions 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.includeMinions = 0; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.includeRemnants 1->0", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.includeRemnants = 0; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.includeSelf 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.includeSelf = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.excludeNotSelf 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.excludeNotSelf = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.maxTargets 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.maxTargets = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.targetSelectMethod 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.targetSelectMethod = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.traitsFilter 0->100", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.traitsFilter = 100; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.targetCriteria.conditionsFilter 0->220", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].targetCriteria.conditionsFilter = 220; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.damage sibling {1,1}", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 }; }, ++ds);
            DriftPlay(pool, originalTruth, "lg1.buff sibling buffType3 trait100", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[1].logic[1].buff = new CardAbilitiesTruth.BuffDto { buffType = 3, trait = 100 }; }, ++ds);
            // 同卡其它 ability（整卡快照）：ab0 占位 / ab2 Mob
            DriftPlay(pool, originalTruth, "ab0 placeholder gains logic(ca10)", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].logic = new[] { new CardAbilitiesTruth.LogicDto { chosenAbility = 10 } }; }, ++ds);
            DriftPlay(pool, originalTruth, "ab0 placeholder priority 0->1", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[0].priority = 1; }, ++ds);
            DriftPlay(pool, originalTruth, "ab2.trigger 300->301", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].trigger = 301; }, ++ds);
            DriftPlay(pool, originalTruth, "ab2.logic[0].damage.minDamage 1->2", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].damage.minDamage = 2; }, ++ds);
            DriftPlay(pool, originalTruth, "ab2.logic count 1->2", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic = new[] { t.abilities[2].logic[0], t.abilities[2].logic[0] }; }, ++ds);
            DriftPlay(pool, originalTruth, "ab2.logic[0].chosenAbility 10->13", delegate (CardAbilitiesTruth.CardDto t) { t.abilities[2].logic[0].chosenAbility = 13; }, ++ds);
            DriftPlay(pool, originalTruth, "swap abilities[1]<->abilities[2]", delegate (CardAbilitiesTruth.CardDto t) { var tmp = t.abilities[1]; t.abilities[1] = t.abilities[2]; t.abilities[2] = tmp; }, ++ds);
            DriftPlay(pool, originalTruth, "truth.cardType 0->10", delegate (CardAbilitiesTruth.CardDto t) { t.cardType = 10; }, ++ds);
            DriftPlay(pool, originalTruth, "truth.abilities count 3->4 (append trigger10)", delegate (CardAbilitiesTruth.CardDto t) { var a = new CardAbilitiesTruth.AbilityDto[4]; Array.Copy(t.abilities, a, 3); a[3] = new CardAbilitiesTruth.AbilityDto { trigger = 10, logic = new CardAbilitiesTruth.LogicDto[0] }; t.abilities = a; }, ++ds);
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
            for (int i = 0; i < OwnedIds.Length; i++) if (!Covered.Contains(OwnedIds[i])) { missing++; Debug.LogError(Tag + " GAP " + OwnedIds[i] + " | 真实 PlayCard 正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap + " (expectedDrift=" + expectedDrift + ")");
        }
    }
}
