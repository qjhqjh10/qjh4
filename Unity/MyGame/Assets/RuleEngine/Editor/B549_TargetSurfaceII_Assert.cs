// B549_TargetSurfaceII_Assert.cs — 会话511 · Wave4 · 目标面 II：督军相邻族 ta113 / ta115 适配器 + 共享 Resolver 相邻族（ta113/115/100/106）+ 自然认领 SOR60
//
//   被测产品（镜像）：
//     · Core/RuleCore.TargetContracts.cs `ResolveUnitTargets` 新增「相邻族」块：ta113（本方督军两翼首员）、ta115（对方督军两翼首员）、ta100（显式 ThisCard 载体）、ta106（显式 ActingCard）。
//     · Core/StructuredAbility_AtomComposer_LineB_TargetsII.cs：LineBTa113AdjacentToFriendlyWarlordAdapter / LineBTa115AdjacentToEnemyWarlordAdapter（继承 AtomUnitTargetAdapterBase，默认 BuildRequest→ResolveUnitTargets）。
//     · Core/StructuredAbility_AtomComposer_LineB_Ta90Ta110.cs：`LineBTargetIfMeetsCriteriaClosedWhy(c, allowCardWhitelist=false)` 可选参；旧 ta90/ta110 调用不带 ⇒ 旧闸不变。
//     · Core/StructuredAbility_AtomEngine_V24_LineB.cs：追加注册两个新 Shape（在 ta110 之后）。
//   口径（第一权威 d:/2/tools/decomp_full/AbilityLogic__GetTargets.c）：
//     ta113 `:1061-1070`（0x71）`GetHero(thisCard.isPlayer)` → `GetAdjacentUnits(hero)`；ta115 `:1071-1080`（0x73）`GetHero(thisCard.isPlayer==0)` → 同；
//     ta100 `:1001-1009` `GetAdjacentUnits(thisCard)`；ta106 `:1037-1044` `GetAdjacentUnits(actingCard)`；四支都落 `:1086-1098` 公共 Matches 与 `:1164-1371` 裁剪。
//     MinionManager__GetAdjacentUnits.c 督军锚点 ⇒ 左翼列表首员、右翼列表首员（`MobEvent300Rules.AdjacentUnits` 原序＝左首、右首）；不读死活/残骸。
//   ⚠️ 仅 ownerprobe/Unity Editor L1 实现级自测（不是原版动态对拍/批验收）；不改 truth/Resources/旧 lane/旧断言。合成单位 id 全带 B549_ 前缀。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B549_TargetSurfaceII_Assert
{
    const string Tag = "B549TGTSURF2";
    const int SeedBase = 549000;

    // ── 计数（只读 ForTest）────────────────────────────────────────────────────────────────────────────
    static int Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int StatHits { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomRowComposerDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest(); RuleCore.ResetStructuredAtomRowComposerManaForTest();
    }

    // ── 反射：形状纯函数 + 适配器 ────────────────────────────────────────────────────────────────────────
    static readonly MethodInfo Why113Mi = typeof(RuleCore).GetMethod("LineBTa113AdjacentToFriendlyWarlordWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo Why115Mi = typeof(RuleCore).GetMethod("LineBTa115AdjacentToEnemyWarlordWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo Why90Mi = typeof(RuleCore).GetMethod("LineBTa90TargetIfMeetsCriteriaWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static readonly MethodInfo Why110Mi = typeof(RuleCore).GetMethod("LineBTa110AdjacentToChosenWhy", BindingFlags.NonPublic | BindingFlags.Static);
    static string WhyOf(MethodInfo mi, CardAbilitiesTruth.CriteriaDto c)
    {
        if (mi == null) return "<missing method>";
        try { return (string)mi.Invoke(null, new object[] { c }); }
        catch (TargetInvocationException e) { return "<invoke-ex> " + (e.InnerException != null ? e.InnerException.GetType().Name + ": " + e.InnerException.Message : e.Message); }
        catch (Exception e) { return "<invoke-ex> " + e.GetType().Name + ": " + e.Message; }
    }

    // ── 夹具（同 B536 口径）───────────────────────────────────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id) { if (pool == null) return null; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i]; return null; }
    static CardDef Pad(int p, int i) { return new CardDef("B549_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range, int keyword = 5)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(keyword);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B549_HERO0") }, new List<CardDef> { Hero("B549_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; ctx.Players[p].Faith = 0; }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
        ctx.Active = 0;
        return ctx;
    }
    static UnitState Place(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    sealed class Adj { public BattleContext Ctx; public UnitState[] Own = new UnitState[9]; public UnitState[] Foe = new UnitState[9]; }
    /// <summary>连续满棋盘：两侧 0..3,5..8 全满 + 4 督军。近战攻击=s+1，生命=4+s，射程=s%2。
    /// 关键词：Own/Foe 槽 3=10 vehicle、槽 5=35 monster（其余混合）。督军锚点相邻池 = [左翼首员 slot3, 右翼首员 slot5]。</summary>
    static Adj BuildAdj(List<CardDef> pool, int seed)
    {
        var a = new Adj(); a.Ctx = Ctx(pool, seed);
        int[] kw = { 5, 10, 35, 10, 0, 35, 5, 10, 35 };
        for (int s = 0; s < 9; s++)
        {
            if (s == 4) { a.Own[4] = a.Ctx.Players[0].Warlord; a.Foe[4] = a.Ctx.Players[1].Warlord; continue; }
            a.Own[s] = Place(a.Ctx, 0, s, Troop("B549_O" + s, s + 1, 4 + s, s % 2, kw[s]));
            a.Foe[s] = Place(a.Ctx, 1, s, Troop("B549_F" + s, s + 1, 4 + s, s % 2, kw[s]));
        }
        return a;
    }
    static bool AdjReady(Adj a)
    {
        if (a == null || a.Ctx == null) return false;
        for (int s = 0; s < 9; s++) if (a.Own[s] == null || a.Foe[s] == null) return false;
        return ReferenceEquals(a.Own[4], a.Ctx.Players[0].Warlord) && ReferenceEquals(a.Foe[4], a.Ctx.Players[1].Warlord);
    }
    static string Names(IReadOnlyList<UnitState> xs)
    {
        if (xs == null) return "null";
        var sb = new StringBuilder();
        for (int i = 0; i < xs.Count; i++) { if (i > 0) sb.Append('/'); sb.Append(xs[i] == null ? "<null>" : xs[i].Name); }
        return sb.ToString();
    }
    static bool Same(IReadOnlyList<UnitState> xs, params UnitState[] want)
    {
        if (xs == null || want == null || xs.Count != want.Length) return false;
        for (int i = 0; i < want.Length; i++) if (!ReferenceEquals(xs[i], want[i])) return false;
        return true;
    }
    static bool HasRef(IReadOnlyList<UnitState> xs, UnitState u) { if (xs == null) return false; for (int i = 0; i < xs.Count; i++) if (ReferenceEquals(xs[i], u)) return true; return false; }
    static string Code(UnitTargetResolution r)
    {
        if (r == null) return "result=null";
        return "status=" + r.Status + " error=" + (r.Error ?? "null") + " detail=" + (r.Detail ?? "null") + " draws=" + r.RandomDraws
            + " n=" + (r.Ordered == null ? -1 : r.Ordered.Count) + " ordered=" + Names(r.Ordered)
            + " pre=" + (r.PreCutCandidates == null ? "null" : Names(r.PreCutCandidates));
    }
    static bool EmptyOk(UnitTargetResolution r)
    {
        return r != null && r.Status == TargetStatus.Empty && r.Error == null && r.Ordered != null && r.Ordered.Count == 0 && r.PreCutCandidates == null && r.RandomDraws == 0;
    }
    static UnitTargetResolution RunResolve(BattleContext ctx, int seat, CardAbilitiesTruth.CriteriaDto crit, UnitState chosen, UnitState acting, UnitState thisCard, bool commit)
    {
        return RuleCore.ResolveUnitTargets(new UnitTargetRequest
        {
            Ctx = ctx, CasterSeat = seat, ThisCard = thisCard, ActingCard = acting, Chosen = chosen, CriteriaRow = crit, Role = TargetPayloadRole.Buff, CommitRandom = commit,
        });
    }
    static int FindSeedParity(List<CardDef> pool, int want, int start)
    {
        for (int s = start; s < start + 80; s++) { var c = Ctx(pool, s); int v = c.RandomNumbers[c.RandomNumbersIndex % c.RandomNumbers.Length] % 2; if (v == want) return s; }
        return -1;
    }

    // ── 标准 criteria ──────────────────────────────────────────────────────────────────────────────────
    static CardAbilitiesTruth.CriteriaDto Crit113() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 113, friendlyUnits = 1, includeMinions = 1 }; }
    static CardAbilitiesTruth.CriteriaDto Crit115() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 115, enemyUnits = 1, includeMinions = 1 }; }
    static CardAbilitiesTruth.CriteriaDto Crit100() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 100, friendlyUnits = 1, includeMinions = 1 }; }
    static CardAbilitiesTruth.CriteriaDto Crit106() { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 106, friendlyUnits = 1, includeMinions = 1 }; }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        List<CardDef> pool = null;
        try { pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp(); } catch (Exception) { pool = null; }
        if (pool == null) pool = new List<CardDef>();
        R.Ok(pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded, "host.poolAndTruth.loaded", "pool=" + pool.Count + " truth=" + CardAbilitiesTruth.IsLoaded + " count=" + CardAbilitiesTruth.Count);
        R.Section("GATE", delegate { Gate(R); });
        R.Section("RES_TA113", delegate { ResTa113(R, pool); });
        R.Section("RES_TA115", delegate { ResTa115(R, pool); });
        R.Section("RES_CARRIERS", delegate { ResCarriers(R, pool); });
        R.Section("TRIM", delegate { Trim(R, pool); });
        R.Section("ADAPTERS", delegate { Adapters(R, pool); });
        R.Section("REAL_SOR60", delegate { RealSor60(R, pool); });
        R.Section("CENSUS", delegate { Census(R, pool); });
        R.Section("REGRESSION", delegate { Regression(R, pool); });
        R.Finish();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  GATE：形状闸（反射纯函数）—— 新族正/负/边界 + 白名单只开新族 + 旧 ta90/ta110 闸逐字不变
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static void Gate(OwnerAssertReporter R)
    {
        R.Ok(Why113Mi != null && Why115Mi != null && Why90Mi != null && Why110Mi != null, "gate.reflection.methodsPresent", "113=" + (Why113Mi != null) + " 115=" + (Why115Mi != null) + " 90=" + (Why90Mi != null) + " 110=" + (Why110Mi != null));
        if (Why113Mi == null || Why115Mi == null) return;
        R.Ok(WhyOf(Why113Mi, Crit113()) == null, "gate.ta113.truthShape.friendlyMinions.accepted", "why=" + WhyOf(Why113Mi, Crit113()));
        R.Ok(WhyOf(Why115Mi, Crit115()) == null, "gate.ta115.symmetric.enemyMinions.accepted", "why=" + WhyOf(Why115Mi, Crit115()));
        R.Ok(WhyOf(Why113Mi, Crit113()) == null && WhyOf(Why115Mi, Crit113()) != null && WhyOf(Why113Mi, Crit115()) != null, "gate.crossTa.rejected.113methodOnlyAccepts113", "115as113=" + WhyOf(Why115Mi, Crit113()) + " | 113as115=" + WhyOf(Why113Mi, Crit115()));
        R.Ok(WhyOf(Why113Mi, null) != null && WhyOf(Why115Mi, null) != null, "gate.nullCriteria.rejected", "");

        // 负例矩阵（两种子闸都测：ta113 与 ta115 各来一遍，仅主开关不同）
        for (int pass = 0; pass < 2; pass++)
        {
            MethodInfo mi = pass == 0 ? Why113Mi : Why115Mi; string p = pass == 0 ? "gate.ta113." : "gate.ta115.";
            Func<CardAbilitiesTruth.CriteriaDto> mk = pass == 0 ? (Func<CardAbilitiesTruth.CriteriaDto>)Crit113 : Crit115;
            Action<string, Action<CardAbilitiesTruth.CriteriaDto>> neg = delegate(string name, Action<CardAbilitiesTruth.CriteriaDto> mut) { var c = mk(); mut(c); string w = WhyOf(mi, c); R.Ok(w != null, p + "neg." + name, "why=" + (w ?? "null(accepted!)")); };
            neg("bothSidesZero", c => { c.friendlyUnits = 0; c.enemyUnits = 0; });
            neg("friendlyUnits2", c => { c.friendlyUnits = 2; });
            neg("enemyUnitsMinus1", c => { c.enemyUnits = -1; });
            neg("includeHero2", c => { c.includeHero = 2; });
            neg("includeMinionsMinus1", c => { c.includeMinions = -1; });
            neg("includeSpells2", c => { c.includeSpells = 2; });
            neg("includeWhispers2", c => { c.includeWhispers = 2; });
            neg("includeRemnants2", c => { c.includeRemnants = 2; });
            neg("includeWeapons1", c => { c.includeWeapons = 1; });
            neg("includeHeroParts1", c => { c.includeHeroParts = 1; });
            neg("includeSelf1", c => { c.includeSelf = 1; });
            neg("excludeNotSelf1", c => { c.excludeNotSelf = 1; });
            neg("excludeSimilarCards1", c => { c.excludeSimilarCards = 1; });
            neg("excludeTargetted1", c => { c.excludeTargetted = 1; });
            neg("excludeFriendlyHero2", c => { c.excludeFriendlyHero = 2; });
            neg("excludeEnemyHero2", c => { c.excludeEnemyHero = 2; });
            neg("keywordFilter99unmapped", c => { c.keywordFilter = 99; });
            neg("excludeRace1withoutKeyword", c => { c.excludeRace = 1; });
            neg("traitsFilter985unmapped", c => { c.traitsFilter = 985; });
            neg("excludeTrait1withoutTrait", c => { c.excludeTrait = 1; });
            neg("conditionsFilter310originalUnhandled", c => { c.conditionsFilter = 310; });
            neg("conditionsFilter300originalUnhandled", c => { c.conditionsFilter = 300; });
            neg("conditionsFilter290originalUnhandled", c => { c.conditionsFilter = 290; });
            neg("conditionsFilter999unknown", c => { c.conditionsFilter = 999; });
            neg("excludeCondition1withoutCondition", c => { c.excludeCondition = 1; });
            neg("excludeCondition2withCondition", c => { c.conditionsFilter = 40; c.excludeCondition = 2; });
            neg("chosenArmy15unmapped", c => { c.chosenArmy = 15; c.armyFilter = 1; });
            neg("chosenArmyMinus1", c => { c.chosenArmy = -1; });
            neg("armyFilter4unmapped", c => { c.chosenArmy = 10; c.armyFilter = 4; });
            neg("attackOption4needsCarrier", c => { c.attackFilter = 2; c.attackFilterOption = 4; });
            neg("attackOption5needsCarrier", c => { c.attackFilter = 2; c.attackFilterOption = 5; });
            neg("attackOption7needsCarrier", c => { c.attackFilter = 2; c.attackFilterOption = 7; });
            neg("attackFilterMinus1", c => { c.attackFilter = -1; c.attackFilterOption = 1; });
            neg("attackOption12unmapped", c => { c.attackFilter = 2; c.attackFilterOption = 12; });
            neg("healthFilterMinus1", c => { c.currentHealthFilter = -1; c.currentHealthFilterOption = 2; });
            neg("manaCostOptionMinus1", c => { c.manaCostFilter = 2; c.manaCostFilterOption = -1; });
            neg("rarityFilterMinus1", c => { c.rarityFilter = -1; c.rarityFilterOption = 3; });
            neg("spellType1unmapped", c => { c.spellType = 1; });
            neg("spellTypeMinus1", c => { c.spellType = -1; });
            neg("selectFromChooseResolution1", c => { c.selectFromChooseResolution = 1; });
            neg("excludeEnchantmentsNonEmpty", c => { c.excludeEnchantments = new[] { 12345 }; });
            neg("playerTurn1boardScalar", c => { c.playerTurn = 1; });
            neg("countOptions2boardScalar", c => { c.countOptions = 2; });
            neg("triggerIf1boardScalar", c => { c.triggerIf = 1; });
            neg("referenceValue3boardScalar", c => { c.referenceValue = 3; });
            neg("maxTargetsMinus1", c => { c.maxTargets = -1; });
            neg("method2highestValueInPlayUnopened", c => { c.maxTargets = 1; c.targetSelectMethod = 2; });
            neg("method3lowestValueInPlayUnopened", c => { c.maxTargets = 1; c.targetSelectMethod = 3; });
            neg("method5lastAddedUnopened", c => { c.maxTargets = 1; c.targetSelectMethod = 5; });
            neg("method8unmapped", c => { c.maxTargets = 1; c.targetSelectMethod = 8; });
            // 正例：s510 已开放的筛选维度在本族同样放行（继承同一唯一实现）
            Action<string, Action<CardAbilitiesTruth.CriteriaDto>> pos = delegate(string name, Action<CardAbilitiesTruth.CriteriaDto> mut) { var c = mk(); mut(c); string w = WhyOf(mi, c); R.Ok(w == null, p + "pos." + name, "why=" + (w ?? "null")); };
            pos("conditionsFilter40damaged", c => { c.conditionsFilter = 40; });
            pos("conditionsFilter220exclude", c => { c.conditionsFilter = 220; c.excludeCondition = 1; });
            pos("keywordFilterVehicle10", c => { c.keywordFilter = 10; });
            pos("keywordFilterMonster35excludeRace", c => { c.keywordFilter = 35; c.excludeRace = 1; });
            pos("traitsFilter975exclude", c => { c.traitsFilter = 975; c.excludeTrait = 1; });
            pos("armyOnlyChosen10", c => { c.chosenArmy = 10; c.armyFilter = 1; });
            pos("armyExcludeOrNeutral3", c => { c.chosenArmy = 40; c.armyFilter = 3; });
            pos("attackGe6option2", c => { c.attackFilter = 6; c.attackFilterOption = 2; });
            pos("healthOption6bastion", c => { c.currentHealthFilter = 9; c.currentHealthFilterOption = 6; });
            pos("costOption8randomChanceDefaultTrue", c => { c.manaCostFilter = 3; c.manaCostFilterOption = 8; });
            pos("rarityOption9alt", c => { c.rarityFilter = 0; c.rarityFilterOption = 9; });
            pos("option10alt", c => { c.attackFilter = 3; c.attackFilterOption = 10; });
            pos("option11alt", c => { c.currentHealthFilter = 5; c.currentHealthFilterOption = 11; });
            pos("option0ignoresDormantFilter", c => { c.attackFilter = 7; c.attackFilterOption = 0; });
            pos("spellType260mapped", c => { c.spellType = 260; });
            pos("statOptionAltWithMinus0", c => { c.manaCostFilter = 0; c.manaCostFilterOption = 1; });
            pos("trimMethod0", c => { c.maxTargets = 1; c.targetSelectMethod = 0; });
            pos("trimMethod4", c => { c.maxTargets = 2; c.targetSelectMethod = 4; });
            pos("trimMethod1", c => { c.maxTargets = 1; c.targetSelectMethod = 1; });
            pos("trimMethod6", c => { c.maxTargets = 1; c.targetSelectMethod = 6; });
            pos("trimMethod7", c => { c.maxTargets = 3; c.targetSelectMethod = 7; });
            // 🆕 白名单 filterSpecificCards 仅新族放开
            pos("whitelistNonEmpty", c => { c.filterSpecificCards = new[] { "SOME_CARD" }; });
            pos("whitelistAndFiltersCombo", c => { c.filterSpecificCards = new[] { "A", "B" }; c.keywordFilter = 10; c.attackFilter = 3; c.attackFilterOption = 2; c.maxTargets = 1; c.targetSelectMethod = 1; });
            // 边界：未知但已映射的休眠值被原版忽略的组合
            pos("unusedIncludeSpellsForUnitsAccepted", c => { c.includeSpells = 1; c.includeWhispers = 1; });
        }

        // 旧 ta90/ta110 闸：白名单仍按旧口径拒（缺省 allowCardWhitelist=false），无白名单正例仍放行
        var oldWithWl = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, filterSpecificCards = new[] { "TL43" } };
        var old90wl = WhyOf(Why90Mi, oldWithWl); oldWithWl.targetsAffected = 110; var old110wl = WhyOf(Why110Mi, oldWithWl);
        R.Ok(old90wl != null && old90wl.IndexOf("filterSpecificCards", StringComparison.Ordinal) >= 0 && old110wl != null && old110wl.IndexOf("filterSpecificCards", StringComparison.Ordinal) >= 0,
            "gate.legacy.ta90ta110.whitelistStillRejectedByDefault", "90=" + old90wl + " | 110=" + old110wl);
        R.Ok(WhyOf(Why90Mi, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1 }) == null && WhyOf(Why110Mi, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeMinions = 1 }) == null,
            "gate.legacy.ta90ta110.positiveShapeStillAcceptedUnchanged", "");
        var wlNew = Crit113(); wlNew.filterSpecificCards = new[] { "X" };
        var wlNew115 = Crit115(); wlNew115.filterSpecificCards = new[] { "X" };
        R.Ok(WhyOf(Why113Mi, wlNew) == null && WhyOf(Why115Mi, wlNew115) == null, "gate.newShapes.whitelistAllowed.onlyViaTrueSwitch", "113=" + WhyOf(Why113Mi, wlNew) + " 115=" + WhyOf(Why115Mi, wlNew115));
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  RES_TA113：共享 Resolver —— 本方督军两翼首员原序 → Matches → 裁剪
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static void ResTa113(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdj(pool, SeedBase + 1);
        R.Ok(AdjReady(a), "ta113.fixture.fullBoard9x2", "");
        if (!AdjReady(a)) return;
        var ctx = a.Ctx; int ri0 = ctx.RandomNumbersIndex;
        var c113 = Crit113();
        var r0 = RunResolve(ctx, 0, c113, null, null, null, true);
        R.Ok(r0.Status == TargetStatus.Ok && r0.Error == null && Same(r0.Ordered, a.Own[3], a.Own[5]) && r0.RandomDraws == 0 && r0.PreCutCandidates == null,
            "ta113.seat0.fullBoard.leftFlankFirst_Own3_then_rightFlankFirst_Own5.inMinionDenseOrder", Code(r0));
        R.Ok(!HasRef(r0.Ordered, a.Own[4]) && !HasRef(r0.Ordered, a.Own[0]) && !HasRef(r0.Ordered, a.Foe[3]) && !HasRef(r0.Ordered, a.Foe[5]),
            "ta113.poolExcludesWarlordItself_nonAdjacentSameSide_andEnemyFlanks", Code(r0));
        // CasterSeat=1：本方=座位1 → 对方两翼槽位的两首员（同名槽 3/5）
        var r1 = RunResolve(ctx, 1, c113, null, null, null, true);
        R.Ok(r1.Status == TargetStatus.Ok && Same(r1.Ordered, a.Foe[3], a.Foe[5]) && r1.RandomDraws == 0, "ta113.seat1.sameCriteria.anchorsOnSeat1Warlord_returnsFoe3_then_Foe5", Code(r1));
        // Chosen/ActingCard/ThisCard 不是锚点：给什么都仍是本方督军相邻
        var rIg = RunResolve(ctx, 0, c113, a.Foe[7], a.Foe[6], a.Foe[2], true);
        R.Ok(rIg.Status == TargetStatus.Ok && Same(rIg.Ordered, a.Own[3], a.Own[5]), "ta113.chosen_acting_thisGivenBogus.ignoredStillOwnWarlordAdjacent", Code(rIg));
        R.Ok(ctx.RandomNumbersIndex == ri0, "ta113.baseFamily.zeroRng", "ri " + ri0 + "->" + ctx.RandomNumbersIndex);

        // 稀疏/稠密表序：左翼只有 slot1 与 slot0 时首员=slot0；右翼只有 slot6、slot8 时首员=slot6
        {
            var s = Ctx(pool, SeedBase + 2);
            var l1 = Place(s, 0, 1, Troop("B549_S_L1", 2, 5, 1)); var l0 = Place(s, 0, 0, Troop("B549_S_L0", 2, 5, 1));
            var r6 = Place(s, 0, 6, Troop("B549_S_R6", 2, 5, 1)); var r8 = Place(s, 0, 8, Troop("B549_S_R8", 2, 5, 1));
            var foe = Place(s, 1, 3, Troop("B549_S_FOE3", 2, 5, 1));
            if (l1 == null || l0 == null || r6 == null || r8 == null || foe == null) { R.Ok(false, "ta113.sparse.fixture", "place failed"); }
            else
            {
                int ri = s.RandomNumbersIndex;
                var rs = RunResolve(s, 0, c113, null, null, null, true);
                // 左翼稠密序 [slot3(空),slot2(空),slot1→l1,slot0→l0] ⇒ 首员 l1；右翼 [slot5(空),slot6→r6,slot7(空),slot8→r8] ⇒ 首员 r6（不是 slot8/slot0）
                R.Ok(rs.Status == TargetStatus.Ok && Same(rs.Ordered, l1, r6) && s.RandomNumbersIndex == ri, "ta113.sparse.leftDenseFirstIsSlot1_rightDenseFirstIsSlot6_skipsEmptySlotsAndDeeperUnits", Code(rs));
            }
        }
        // 空池：无任何随从 / 仅对方有随从 ⇒ Empty（error null）零 RNG；不泄漏到对方翼
        {
            var e = Ctx(pool, SeedBase + 3); var foe3 = Place(e, 1, 3, Troop("B549_E_F3", 2, 5, 1)); var foe5 = Place(e, 1, 5, Troop("B549_E_F5", 2, 5, 1));
            if (foe3 == null || foe5 == null) { R.Ok(false, "ta113.empty.fixture", "place failed"); }
            else
            {
                int ri = e.RandomNumbersIndex;
                var re = RunResolve(e, 0, c113, null, null, null, true);
                R.Ok(EmptyOk(re), "ta113.ownFlanksEmpty.enemyHasMinions.emptyZeroRngNoLeak", Code(re));
                var re1 = RunResolve(e, 1, c113, null, null, null, true);
                R.Ok(re1.Status == TargetStatus.Ok && Same(re1.Ordered, foe3, foe5), "ta113.ownFlanksEmpty.enemyCast.anchorsOnFoeWarlord_returnsFoe3Foe5", Code(re1));
                R.Ok(e.RandomNumbersIndex == ri, "ta113.emptyFamily.zeroRng", "ri " + ri + "->" + e.RandomNumbersIndex);
            }
        }
        // 过筛：关键词/特性/条件/数值/白名单/阵营旗 —— 全部由唯一 Matches 执行，保序
        {
            var b = BuildAdj(pool, SeedBase + 4); var c = b.Ctx; int ri = c.RandomNumbersIndex;
            var cv = Crit113(); cv.keywordFilter = 10;
            var rv = RunResolve(c, 0, cv, null, null, null, true);
            R.Ok(rv.Status == TargetStatus.Ok && Same(rv.Ordered, b.Own[3]), "ta113.filter.keywordVehicle10.keepsOwn3VehicleOnly", Code(rv));
            var cm = Crit113(); cm.keywordFilter = 35;
            var rm = RunResolve(c, 0, cm, null, null, null, true);
            R.Ok(rm.Status == TargetStatus.Ok && Same(rm.Ordered, b.Own[5]), "ta113.filter.keywordMonster35.keepsOwn5MonsterOnly", Code(rm));
            var ck = Crit113(); ck.keywordFilter = 5;
            var rk = RunResolve(c, 0, ck, null, null, null, true);
            R.Ok(EmptyOk(rk), "ta113.filter.keywordInfantry5.neitherAdjacentIsInfantry.empty", Code(rk));
            var ca = Crit113(); ca.attackFilter = 6; ca.attackFilterOption = 2;
            var ra = RunResolve(c, 0, ca, null, null, null, true);
            R.Ok(ra.Status == TargetStatus.Ok && Same(ra.Ordered, b.Own[5]) && b.Own[5].Attack == 6 && b.Own[3].Attack == 4, "ta113.filter.attackGe6option2.keepsOwn5Atk6_dropsOwn3Atk4", Code(ra));
            var ch = Crit113(); ch.currentHealthFilter = 8; ch.currentHealthFilterOption = 3;
            var rh = RunResolve(c, 0, ch, null, null, null, true);
            R.Ok(rh.Status == TargetStatus.Ok && Same(rh.Ordered, b.Own[3]) && b.Own[3].Health == 7 && b.Own[5].Health == 9, "ta113.filter.healthLe8option3.keepsOwn3Hp7_dropsOwn5Hp9", Code(rh));
            b.Own[3].Health = b.Own[3].MaxHealth - 1;
            var cd = Crit113(); cd.conditionsFilter = 40;
            var rd = RunResolve(c, 0, cd, null, null, null, true);
            R.Ok(rd.Status == TargetStatus.Ok && Same(rd.Ordered, b.Own[3]), "ta113.filter.condition40damaged.keepsDamagedOwn3Only", Code(rd));
            var cd2 = Crit113(); cd2.conditionsFilter = 40; cd2.excludeCondition = 1;
            var rd2 = RunResolve(c, 0, cd2, null, null, null, true);
            R.Ok(rd2.Status == TargetStatus.Ok && Same(rd2.Ordered, b.Own[5]), "ta113.filter.condition40excluded.keepsUndamagedOwn5Only", Code(rd2));
            var cw = Crit113(); cw.filterSpecificCards = new[] { "B549_O5" };
            var rw = RunResolve(c, 0, cw, null, null, null, true);
            R.Ok(rw.Status == TargetStatus.Ok && Same(rw.Ordered, b.Own[5]), "ta113.filter.whitelistIdB549_O5.keepsOwn5Only", Code(rw));
            var cw2 = Crit113(); cw2.filterSpecificCards = new[] { "B549_O3", "B549_O5" };
            var rw2 = RunResolve(c, 0, cw2, null, null, null, true);
            R.Ok(rw2.Status == TargetStatus.Ok && Same(rw2.Ordered, b.Own[3], b.Own[5]), "ta113.filter.whitelistBothIds.keepsBothInPoolOrder", Code(rw2));
            var cw3 = Crit113(); cw3.filterSpecificCards = new[] { "NO_SUCH_CARD" };
            R.Ok(EmptyOk(RunResolve(c, 0, cw3, null, null, null, true)), "ta113.filter.whitelistNoMatch.empty", "");
            // 敌方旗与池不符：池只含己方翼 ⇒ friendlyUnits=0 enemyUnits=1 对己方候选全淘汰 ⇒ Empty（证明不会错取对方相邻）
            var ce = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 113, friendlyUnits = 0, enemyUnits = 1, includeMinions = 1 };
            var re = RunResolve(c, 0, ce, null, null, null, true);
            R.Ok(EmptyOk(re), "ta113.filter.enemyOnlyFlagsOnOwnWarlordPool.eliminatesAllDoesNotUseEnemyFlanks", Code(re));
            // 双侧旗均开：池仍只有己方翼首员（不是双方相邻）
            var cb = Crit113(); cb.enemyUnits = 1;
            var rb = RunResolve(c, 0, cb, null, null, null, true);
            R.Ok(rb.Status == TargetStatus.Ok && Same(rb.Ordered, b.Own[3], b.Own[5]), "ta113.filter.bothSidesFlagged.poolStillOwnWarlordFlanksOnly", Code(rb));
            R.Ok(c.RandomNumbersIndex == ri, "ta113.filterFamily.zeroRng", "ri " + ri + "->" + c.RandomNumbersIndex);
        }
        // 残骸/死亡：池按棋盘列表不预滤死活；includeRemnants 默认 0 ⇒ 残骸被 Matches 淘汰；显式 includeRemnants=1 ⇒ 保留
        {
            var b = BuildAdj(pool, SeedBase + 5); var c = b.Ctx; int ri = c.RandomNumbersIndex;
            b.Own[3].IsRemnant = true;
            R.Ok(b.Own[3].IsRemnant && b.Own[3].IsAlive, "ta113.remnant.fixtureOwn3Remnant", "");
            var r0r = RunResolve(c, 0, Crit113(), null, null, null, true);
            R.Ok(r0r.Status == TargetStatus.Ok && Same(r0r.Ordered, b.Own[5]), "ta113.remnant.includeRemnants0.remnantOwn3EliminatedKeepsOwn5", Code(r0r));
            var ci = Crit113(); ci.includeRemnants = 1;
            var r1r = RunResolve(c, 0, ci, null, null, null, true);
            R.Ok(r1r.Status == TargetStatus.Ok && Same(r1r.Ordered, b.Own[3], b.Own[5]), "ta113.remnant.includeRemnants1.keepsRemnantOwn3InPoolOrder", Code(r1r));
            R.Ok(c.RandomNumbersIndex == ri, "ta113.remnant.zeroRng", "ri " + ri + "->" + c.RandomNumbersIndex);
        }
        {
            var b = BuildAdj(pool, SeedBase + 6); var c = b.Ctx; int ri = c.RandomNumbersIndex;
            b.Own[3].Health = 0; // 已死但仍在棋盘数组（未清场）非残骸
            var rd = RunResolve(c, 0, Crit113(), null, null, null, true);
            R.Ok(rd.Status == TargetStatus.Ok && Same(rd.Ordered, b.Own[3], b.Own[5]) && !b.Own[3].IsAlive && !b.Own[3].IsRemnant,
                "ta113.deadButStillListedNonRemnant.rawNeighborKeptAndMatchesHasNoAliveGate.sameOriginalListRetention", Code(rd));
            R.Ok(c.RandomNumbersIndex == ri, "ta113.deadNeighbor.zeroRng", "");
        }
        // 督军缺失：保守 Unsupported（原版 GetHero/GetAdjacentUnits 对 null 直接抛）——不拿别处督军冒充
        {
            var b = BuildAdj(pool, SeedBase + 7); var c = b.Ctx;
            c.Players[0].Warlord = null; c.Players[0].Board[BoardSpec.WarlordSlot] = null;
            var rm = RunResolve(c, 0, Crit113(), null, null, null, true);
            R.Ok(rm.Status == TargetStatus.Unsupported && rm.Error == "ta113_warlord_missing" && rm.Ordered != null && rm.Ordered.Count == 0 && rm.RandomDraws == 0, "ta113.warlordMissing.unsupportedConservative.notEmptyClaim", Code(rm));
        }
        // 三值：已映射 spellType=10 但合成单位 CardDef.SpellType=-1（未知）⇒ Indeterminate，不部分保留
        {
            var b = BuildAdj(pool, SeedBase + 8); var c = b.Ctx; int ri = c.RandomNumbersIndex;
            var cs = Crit113(); cs.spellType = 10;
            var rs = RunResolve(c, 0, cs, null, null, null, true);
            R.Ok(rs.Status == TargetStatus.Indeterminate && rs.Error == "criteria_indeterminate" && rs.Ordered != null && rs.Ordered.Count == 0 && rs.PreCutCandidates == null && rs.RandomDraws == 0 && c.RandomNumbersIndex == ri,
                "ta113.indeterminate.spellType10onUnknownCandidateSpellType.returnsIndeterminateNoPartialZeroRng", Code(rs));
        }
        // 形状拒绝：不支持的选法/排除附魔表/选择集 ⇒ Unsupported（在筛候选之前，零 RNG）
        {
            var b = BuildAdj(pool, SeedBase + 9); var c = b.Ctx; int ri = c.RandomNumbersIndex;
            var m5 = Crit113(); m5.maxTargets = 1; m5.targetSelectMethod = 5;
            var um5 = RunResolve(c, 0, m5, null, null, null, true);
            R.Ok(um5.Status == TargetStatus.Unsupported && um5.Error == "target_select_method_unsupported:5", "ta113.unsupported.method5LastAdded.resolverRejects", Code(um5));
            var m2 = Crit113(); m2.maxTargets = 1; m2.targetSelectMethod = 2;
            var um2 = RunResolve(c, 0, m2, null, null, null, true);
            R.Ok(um2.Status == TargetStatus.Unsupported && um2.Error == "target_select_method_unsupported:2", "ta113.unsupported.method2HighestValueInPlay.resolverRejects", Code(um2));
            var m3 = Crit113(); m3.maxTargets = 1; m3.targetSelectMethod = 3;
            var um3 = RunResolve(c, 0, m3, null, null, null, true);
            R.Ok(um3.Status == TargetStatus.Unsupported && um3.Error == "target_select_method_unsupported:3", "ta113.unsupported.method3LowestValueInPlay.resolverRejects", Code(um3));
            var ce2 = Crit113(); ce2.excludeEnchantments = new[] { 1 };
            var ue = RunResolve(c, 0, ce2, null, null, null, true);
            R.Ok(ue.Status == TargetStatus.Unsupported && ue.Error == "exclude_enchantments_not_mapped", "ta113.unsupported.excludeEnchantmentsNonEmpty.resolverRejects", Code(ue));
            var cc = Crit113(); cc.selectFromChooseResolution = 1;
            var uc = RunResolve(c, 0, cc, null, null, null, true);
            R.Ok(uc.Status == TargetStatus.Unsupported && uc.Error == "select_from_choose_resolution_not_supported", "ta113.unsupported.selectFromChooseResolution1.resolverRejects", Code(uc));
            R.Ok(c.RandomNumbersIndex == ri, "ta113.unsupportedFamily.zeroRng", "ri " + ri + "->" + c.RandomNumbersIndex);
        }
        // 只读：整段不改棋盘/血量/攻击/临时效果/事件；重复查询同结果
        {
            var b = BuildAdj(pool, SeedBase + 10); var c = b.Ctx;
            string sig = BoardSig(b); int ev0 = c.Events.Count;
            var q1 = RunResolve(c, 0, Crit113(), null, null, null, false);
            var q2 = RunResolve(c, 0, Crit113(), null, null, null, false);
            R.Ok(q1.Status == TargetStatus.Ok && q1.Ordered.Count == 2 && Same(q2.Ordered, q1.Ordered[0], q1.Ordered[1]) && !ReferenceEquals(q1.Ordered, q2.Ordered),
                "ta113.queryTwice.sameOrder.freshLists", Code(q1));
            R.Ok(BoardSig(b) == sig && c.Events.Count == ev0, "ta113.query.readOnly.boardStatsEventsUnchanged", "");
        }
    }
    static string BoardSig(Adj a)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var arr = p == 0 ? a.Own : a.Foe;
            for (int s = 0; s < 9; s++)
            {
                var u = arr[s]; if (u == null) { sb.Append("-;"); continue; }
                sb.Append(u.Name).Append(':').Append(u.Attack).Append(',').Append(u.RangedAttack).Append(',').Append(u.Health).Append(',').Append(u.MaxHealth).Append(',').Append(u.IsAlive ? 1 : 0).Append(',').Append(u.IsRemnant ? 1 : 0).Append(',').Append(u.OwnerSeat).Append(',').Append(u.TempBuffs != null ? u.TempBuffs.Count : -1).Append(';');
            }
        }
        return sb.ToString();
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  RES_TA115：对方督军两翼首员（0x73）—— 与 ta113 镜像
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static void ResTa115(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdj(pool, SeedBase + 20);
        R.Ok(AdjReady(a), "ta115.fixture.fullBoard9x2", "");
        if (!AdjReady(a)) return;
        var ctx = a.Ctx; int ri0 = ctx.RandomNumbersIndex;
        var r0 = RunResolve(ctx, 0, Crit115(), null, null, null, true);
        R.Ok(r0.Status == TargetStatus.Ok && r0.Error == null && Same(r0.Ordered, a.Foe[3], a.Foe[5]) && r0.RandomDraws == 0, "ta115.seat0.enemyWarlordFlanks_returnsFoe3_then_Foe5", Code(r0));
        var r1 = RunResolve(ctx, 1, Crit115(), null, null, null, true);
        R.Ok(r1.Status == TargetStatus.Ok && Same(r1.Ordered, a.Own[3], a.Own[5]) && r1.RandomDraws == 0, "ta115.seat1.enemyOfSeat1IsSeat0.returnsOwn3_then_Own5", Code(r1));
        var rIg = RunResolve(ctx, 0, Crit115(), a.Own[3], a.Own[6], a.Own[0], true);
        R.Ok(rIg.Status == TargetStatus.Ok && Same(rIg.Ordered, a.Foe[3], a.Foe[5]), "ta115.chosen_acting_thisBogus.ignoredStillEnemyWarlordFlanks", Code(rIg));
        // 旗不符：敌方池 + friendlyUnits=1 only ⇒ 对座位1？用 CasterSeat=1 时敌池=己方 Own；friendlyUnits=1 对 owner1 的 Own 属敌方侧 ⇒ 全淘汰 Empty
        var cF = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 115, friendlyUnits = 1, includeMinions = 1 };
        var rF0 = RunResolve(ctx, 1, cF, null, null, null, true);
        R.Ok(EmptyOk(rF0), "ta115.filter.friendlyOnlyOnEnemyPool.eliminatesAllEmpty", Code(rF0));
        // 过滤关键词：座位0 敌池 [Foe3 vehicle, Foe5 monster] ⇒ vehicle10 → Foe3
        var cV = Crit115(); cV.keywordFilter = 10;
        var rV = RunResolve(ctx, 0, cV, null, null, null, true);
        R.Ok(rV.Status == TargetStatus.Ok && Same(rV.Ordered, a.Foe[3]), "ta115.filter.keywordVehicle10.keepsFoe3Only", Code(rV));
        // 白名单
        var cW = Crit115(); cW.filterSpecificCards = new[] { "B549_F5" };
        var rW = RunResolve(ctx, 0, cW, null, null, null, true);
        R.Ok(rW.Status == TargetStatus.Ok && Same(rW.Ordered, a.Foe[5]), "ta115.filter.whitelistB549_F5.keepsFoe5Only", Code(rW));
        // 死亡邻居（非残骸）照常保留
        a.Foe[5].Health = 0;
        var rD = RunResolve(ctx, 0, Crit115(), null, null, null, true);
        R.Ok(rD.Status == TargetStatus.Ok && Same(rD.Ordered, a.Foe[3], a.Foe[5]) && !a.Foe[5].IsAlive, "ta115.deadNeighborStillListed.keptNoAliveGate", Code(rD));
        // 无任何敌方随从（清空座位1两翼）⇒ Empty；己方随从再多也不补位
        {
            var e = Ctx(pool, SeedBase + 21); var o3 = Place(e, 0, 3, Troop("B549_115_O3", 2, 5, 1)); var o5 = Place(e, 0, 5, Troop("B549_115_O5", 2, 5, 1));
            if (o3 == null || o5 == null) { R.Ok(false, "ta115.empty.fixture", "place failed"); }
            else
            {
                int ri = e.RandomNumbersIndex;
                R.Ok(EmptyOk(RunResolve(e, 0, Crit115(), null, null, null, true)), "ta115.enemyFlanksEmpty.friendlyHasMinions.emptyNoFallback", "");
                R.Ok(e.RandomNumbersIndex == ri, "ta115.empty.zeroRng", "");
            }
        }
        // 督军缺失（对方）⇒ Unsupported
        {
            var b = BuildAdj(pool, SeedBase + 22); var c = b.Ctx;
            c.Players[1].Warlord = null; c.Players[1].Board[BoardSpec.WarlordSlot] = null;
            var rm = RunResolve(c, 0, Crit115(), null, null, null, true);
            R.Ok(rm.Status == TargetStatus.Unsupported && rm.Error == "ta115_warlord_missing" && rm.Ordered.Count == 0, "ta115.enemyWarlordMissing.unsupportedConservative", Code(rm));
        }
        R.Ok(ctx.RandomNumbersIndex == ri0, "ta115.nonTrimFamily.zeroRng", "ri " + ri0 + "->" + ctx.RandomNumbersIndex);
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  RES_CARRIERS：ta100（显式 ThisCard 载体）/ ta106（显式 ActingCard）· Resolver-only（RowComposer 战术正文无 UnitState 载体）
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static void ResCarriers(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdj(pool, SeedBase + 30); R.Ok(AdjReady(a), "carrier.fixture", "");
        if (!AdjReady(a)) return;
        var ctx = a.Ctx; int ri0 = ctx.RandomNumbersIndex;
        // ta100：ThisCard=Own[6] ⇒ 原序 [外侧 Own7, 内侧 Own5]，不含锚点；Matches 的 ta100 尾判 adjacent 也须通过
        var r100 = RunResolve(ctx, 0, Crit100(), null, null, a.Own[6], true);
        R.Ok(r100.Status == TargetStatus.Ok && r100.Error == null && Same(r100.Ordered, a.Own[7], a.Own[5]) && r100.RandomDraws == 0, "ta100.thisCardOwn6AdjacentMinion.returnsOuterOwn7_then_innerOwn5", Code(r100));
        // ta100 载体=督军 Own[4]：两翼首员
        var r100h = RunResolve(ctx, 0, Crit100(), null, null, a.Own[4], true);
        R.Ok(r100h.Status == TargetStatus.Ok && Same(r100h.Ordered, a.Own[3], a.Own[5]), "ta100.thisCardOwnWarlord.returnsOwn3_then_Own5", Code(r100h));
        // ta100 ThisCard null ⇒ InvalidRequest（原版 thisCard 缺失直接抛；不拿 Chosen/ActingCard 冒充）
        var r100n = RunResolve(ctx, 0, Crit100(), a.Own[6], a.Own[6], null, true);
        R.Ok(r100n.Status == TargetStatus.InvalidRequest && r100n.Error == "ta100_requires_this_card" && r100n.Ordered != null && r100n.Ordered.Count == 0 && r100n.RandomDraws == 0, "ta100.thisCardNull.evenChosenActingGiven.invalidRequestNoFallback", Code(r100n));
        // ta100 载体不在棋盘列表 ⇒ Empty
        var off = new UnitState(ctx.NewInstance(Troop("B549_100_OFF", 2, 3, 1)), false);
        var r100o = RunResolve(ctx, 0, Crit100(), null, null, off, true);
        R.Ok(EmptyOk(r100o), "ta100.thisCardNeverOnBoard.empty", Code(r100o));
        // ta100 带筛选关键词：Own6 邻 [Own7 kw10 vehicle, Own5 kw35 monster] ⇒ vehicle → Own7 only
        var c100v = Crit100(); c100v.keywordFilter = 10;
        var r100v = RunResolve(ctx, 0, c100v, null, null, a.Own[6], true);
        R.Ok(r100v.Status == TargetStatus.Ok && Same(r100v.Ordered, a.Own[7]), "ta100.filter.keywordVehicle10.keepsOuterOwn7Only", Code(r100v));
        // ta106：ActingCard=Own[6] ⇒ 同邻序；ThisCard 给谁都只是筛选载体（不改变锚点）
        var r106 = RunResolve(ctx, 0, Crit106(), null, a.Own[6], a.Foe[0], true);
        R.Ok(r106.Status == TargetStatus.Ok && r106.Error == null && Same(r106.Ordered, a.Own[7], a.Own[5]) && r106.RandomDraws == 0, "ta106.actingCardOwn6.returnsOuterOwn7_then_innerOwn5.thisCardDoesNotMoveAnchor", Code(r106));
        // ta106 敌方 acting：Foe6 邻 [Foe7, Foe5]，criteria enemyUnits=1 includeMinions=1
        var c106e = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 106, enemyUnits = 1, includeMinions = 1 };
        var r106e = RunResolve(ctx, 0, c106e, null, a.Foe[6], null, true);
        R.Ok(r106e.Status == TargetStatus.Ok && Same(r106e.Ordered, a.Foe[7], a.Foe[5]), "ta106.actingCardFoe6.enemyCriteria.returnsFoe7_then_Foe5", Code(r106e));
        // ta106 ActingCard null ⇒ InvalidRequest（原版 GetAdjacentUnits(bm,null) 直接抛）
        var r106n = RunResolve(ctx, 0, Crit106(), a.Own[6], null, a.Own[6], true);
        R.Ok(r106n.Status == TargetStatus.InvalidRequest && r106n.Error == "ta106_requires_acting_card" && r106n.Ordered != null && r106n.Ordered.Count == 0, "ta106.actingCardNull.evenChosenThisGiven.invalidRequest", Code(r106n));
        // ta100 随机裁剪经同一尾段：预览零 RNG、提交恰一次
        var cCap = Crit100(); cCap.maxTargets = 1; cCap.targetSelectMethod = 0;
        var pv = RunResolve(ctx, 0, cCap, null, null, a.Own[6], false);
        R.Ok(pv.Status == TargetStatus.NeedsRandomCommit && Same(pv.PreCutCandidates, a.Own[7], a.Own[5]) && pv.RandomDraws == 0 && pv.Ordered != null && pv.Ordered.Count == 0 && ctx.RandomNumbersIndex == ri0,
            "ta100.randomCap1.preview.needsCommitPreCutOwn7Own5.zeroRng", Code(pv));
        UnitState picked = ctx.RandomNumbers[ri0 % ctx.RandomNumbers.Length] % 2 == 0 ? a.Own[7] : a.Own[5];
        var cm = RunResolve(ctx, 0, cCap, null, null, a.Own[6], true);
        R.Ok(cm.Status == TargetStatus.Ok && Same(cm.Ordered, picked) && cm.RandomDraws == 1 && ctx.RandomNumbersIndex == ri0 + 1 && !HasRef(cm.Ordered, a.Own[6]), "ta100.randomCap1.commit.drawsPrewarmedIdx.cursorPlus1.anchorNeverInPool", Code(cm) + " picked=" + picked.Name);
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  TRIM：随机裁剪 / 确定性裁剪 / 预览零 RNG / 不足上限不裁（ta113 两员池；并验 ta115 同尾段）
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static void Trim(OwnerAssertReporter R, List<CardDef> pool)
    {
        int seed0 = FindSeedParity(pool, 0, SeedBase + 40), seed1 = FindSeedParity(pool, 1, SeedBase + 50);
        R.Ok(seed0 >= 0 && seed1 >= 0, "ta113.random.fixtureParitySeeds", "seed0=" + seed0 + " seed1=" + seed1);
        for (int k = 0; k < 2; k++)
        {
            int seed = k == 0 ? seed0 : seed1; if (seed < 0) continue;
            int method = k == 0 ? 0 : 4; string p = "ta113.random.m" + method + ".";
            var a = BuildAdj(pool, seed); var ctx = a.Ctx; int ri = ctx.RandomNumbersIndex;
            int parity = ctx.RandomNumbers[ri % ctx.RandomNumbers.Length] % 2; UnitState picked = parity == 0 ? a.Own[3] : a.Own[5];
            var cap = Crit113(); cap.maxTargets = 1; cap.targetSelectMethod = method;
            var pv = RunResolve(ctx, 0, cap, null, null, null, false);
            R.Ok(pv.Status == TargetStatus.NeedsRandomCommit && pv.Error == null && pv.RandomDraws == 0 && pv.Ordered != null && pv.Ordered.Count == 0 && Same(pv.PreCutCandidates, a.Own[3], a.Own[5]) && ctx.RandomNumbersIndex == ri,
                p + "preview.needsCommitPreCutOwn3Own5.zeroRng", Code(pv));
            string sig = BoardSig(a);
            var cm = RunResolve(ctx, 0, cap, null, null, null, true);
            R.Ok(cm.Status == TargetStatus.Ok && cm.Error == null && cm.RandomDraws == 1 && Same(cm.Ordered, picked) && ctx.RandomNumbersIndex == ri + 1 && !HasRef(cm.Ordered, a.Own[4]) && BoardSig(a) == sig,
                p + "commit.drawsPrewarmedIdx" + parity + ".picks" + (parity == 0 ? "Own3" : "Own5") + ".cursorPlus1.boardUnchanged", Code(cm) + " picked=" + picked.Name + " ri " + ri + "->" + ctx.RandomNumbersIndex);
        }
        // 确定性档 + 不裁边界（cap==pool.Count / cap>pool.Count / cap=0）
        {
            var a = BuildAdj(pool, SeedBase + 60); var ctx = a.Ctx; int ri = ctx.RandomNumbersIndex;
            var m7 = Crit113(); m7.maxTargets = 1; m7.targetSelectMethod = 7;
            var r7 = RunResolve(ctx, 0, m7, null, null, null, true);
            R.Ok(r7.Status == TargetStatus.Ok && Same(r7.Ordered, a.Own[3]) && r7.RandomDraws == 0, "ta113.trim.method7.firstAdded.keepsLeftFlankOwn3Only", Code(r7));
            var m1 = Crit113(); m1.maxTargets = 1; m1.targetSelectMethod = 1;
            var r1 = RunResolve(ctx, 0, m1, null, null, null, true);
            R.Ok(r1.Status == TargetStatus.Ok && Same(r1.Ordered, a.Own[5]) && r1.RandomDraws == 0 && a.Own[5].Attack == 6 && a.Own[3].Attack == 4, "ta113.trim.method1.highestAttack.keepsOwn5Atk6OverOwn3Atk4", Code(r1));
            var m6 = Crit113(); m6.maxTargets = 1; m6.targetSelectMethod = 6;
            var r6 = RunResolve(ctx, 0, m6, null, null, null, true);
            R.Ok(r6.Status == TargetStatus.Ok && Same(r6.Ordered, a.Own[3]) && r6.RandomDraws == 0 && a.Own[3].CurrentIntrinsicHealth == 7 && a.Own[5].CurrentIntrinsicHealth == 9, "ta113.trim.method6.lowestHealth.keepsOwn3Hp7OverOwn5Hp9", Code(r6) + " hp3=" + a.Own[3].CurrentIntrinsicHealth + " hp5=" + a.Own[5].CurrentIntrinsicHealth);
            var cap2 = Crit113(); cap2.maxTargets = 2; cap2.targetSelectMethod = 0;
            var r2 = RunResolve(ctx, 0, cap2, null, null, null, true);
            R.Ok(r2.Status == TargetStatus.Ok && Same(r2.Ordered, a.Own[3], a.Own[5]) && r2.RandomDraws == 0, "ta113.trim.capEqualsPool2.noTrim.rawOrder.draws0", Code(r2));
            var cap3 = Crit113(); cap3.maxTargets = 3; cap3.targetSelectMethod = 0;
            var r3 = RunResolve(ctx, 0, cap3, null, null, null, true);
            R.Ok(r3.Status == TargetStatus.Ok && Same(r3.Ordered, a.Own[3], a.Own[5]) && r3.RandomDraws == 0, "ta113.trim.cap3AbovePool2.noTrim.rawOrder.draws0", Code(r3));
            var cap0 = Crit113(); cap0.maxTargets = 0; cap0.targetSelectMethod = 0;
            var r0 = RunResolve(ctx, 0, cap0, null, null, null, true);
            R.Ok(r0.Status == TargetStatus.Ok && Same(r0.Ordered, a.Own[3], a.Own[5]) && r0.RandomDraws == 0, "ta113.trim.cap0.meansNoTrim.rawOrder.draws0", Code(r0));
            // cap=1 method1 但池筛后只剩 1 个 ⇒ 不触发随机/排序，仍 Ok
            var cFilter = Crit113(); cFilter.keywordFilter = 35; cFilter.maxTargets = 1; cFilter.targetSelectMethod = 0;
            var rf = RunResolve(ctx, 0, cFilter, null, null, null, true);
            R.Ok(rf.Status == TargetStatus.Ok && Same(rf.Ordered, a.Own[5]) && rf.RandomDraws == 0, "ta113.trim.filteredPoolSize1WithRandomCap1.notTrimmed.noCommitNoRng", Code(rf));
            R.Ok(ctx.RandomNumbersIndex == ri, "ta113.deterministicAndNoTrim.zeroRng", "ri " + ri + "->" + ctx.RandomNumbersIndex);
        }
        // 预览档（CommitRandom=false）在确定性裁剪/无需裁剪时照常 Ok（随机不是必需）
        {
            var a = BuildAdj(pool, SeedBase + 61); var ctx = a.Ctx; int ri = ctx.RandomNumbersIndex;
            var m1 = Crit113(); m1.maxTargets = 1; m1.targetSelectMethod = 1;
            var r1 = RunResolve(ctx, 0, m1, null, null, null, false);
            R.Ok(r1.Status == TargetStatus.Ok && Same(r1.Ordered, a.Own[5]) && r1.RandomDraws == 0, "ta113.previewCommitFalse.method1HighestAttack.stillOkDeterministic", Code(r1));
            var cap2 = Crit113(); cap2.maxTargets = 2; cap2.targetSelectMethod = 0;
            var r2 = RunResolve(ctx, 0, cap2, null, null, null, false);
            R.Ok(r2.Status == TargetStatus.Ok && Same(r2.Ordered, a.Own[3], a.Own[5]) && r2.RandomDraws == 0, "ta113.previewCommitFalse.cap2NoTrimNeeded.stillOk", Code(r2));
            R.Ok(ctx.RandomNumbersIndex == ri, "ta113.previewDeterministic.zeroRng", "");
        }
        // ta115 随机裁剪同合同（commit → 敌翼两首员中按预热索引抽一）
        if (seed1 >= 0)
        {
            var a = BuildAdj(pool, seed1); var ctx = a.Ctx; int ri = ctx.RandomNumbersIndex;
            int parity = ctx.RandomNumbers[ri % ctx.RandomNumbers.Length] % 2; UnitState picked = parity == 0 ? a.Foe[3] : a.Foe[5];
            var cap = Crit115(); cap.maxTargets = 1; cap.targetSelectMethod = 0;
            var pv = RunResolve(ctx, 0, cap, null, null, null, false);
            R.Ok(pv.Status == TargetStatus.NeedsRandomCommit && Same(pv.PreCutCandidates, a.Foe[3], a.Foe[5]) && pv.RandomDraws == 0 && ctx.RandomNumbersIndex == ri, "ta115.random.m0.preview.needsCommitPreCutFoe3Foe5.zeroRng", Code(pv));
            var cm = RunResolve(ctx, 0, cap, null, null, null, true);
            R.Ok(cm.Status == TargetStatus.Ok && Same(cm.Ordered, picked) && cm.RandomDraws == 1 && ctx.RandomNumbersIndex == ri + 1, "ta115.random.m0.commit.drawsPrewarmedIdx" + parity + ".picks" + (parity == 0 ? "Foe3" : "Foe5") + ".cursorPlus1", Code(cm));
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  ADAPTERS：RowComposer 适配器真调（反射内部类型；与 B536 同法）
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static Type Nested(string name) { return typeof(RuleCore).Assembly.GetType("RuleEngine.RuleCore+" + name); }
    static object FieldGet(object o, string name)
    {
        var f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null) throw new MissingFieldException(o.GetType().FullName, name);
        return f.GetValue(o);
    }
    static void FieldSet(object o, string name, object v)
    {
        var f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null) throw new MissingFieldException(o.GetType().FullName, name);
        f.SetValue(o, v);
    }
    static object Adapter(string name)
    {
        var t = Nested(name);
        if (t == null) throw new TypeLoadException("RuleEngine.RuleCore+" + name);
        var f = t.GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null) throw new MissingFieldException(t.FullName, "Instance");
        return f.GetValue(null);
    }
    sealed class ARes { public TargetStatus Status; public List<UnitState> Targets; public string Error, Detail; public int RandomDraws; public UnitTargetRequest Request; public bool Accepts; public string Shape; }
    static ARes CallAdapter(string adapterName, BattleContext ctx, int owner, UnitState chosen, CardAbilitiesTruth.CriteriaDto crit, bool commit)
    {
        object adapter = Adapter(adapterName);
        Type rcType = Nested("AtomRowTargetResolveContext");
        Type stepType = Nested("AtomRowComposerRowPlan");
        Type baseType = Nested("AtomUnitTargetAdapterBase");
        if (rcType == null || stepType == null || baseType == null) throw new TypeLoadException("RowComposer internal context types missing");
        object rc = Activator.CreateInstance(rcType, true);
        FieldSet(rc, "Ctx", ctx); FieldSet(rc, "Owner", owner); FieldSet(rc, "Chosen", chosen); FieldSet(rc, "CommitRandom", commit);
        var roleField = rcType.GetField("Role", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (roleField != null) roleField.SetValue(rc, Enum.Parse(roleField.FieldType, "Buff"));
        object step = Activator.CreateInstance(stepType, true);
        var logic = new CardAbilitiesTruth.LogicDto { targetCriteria = crit };
        FieldSet(step, "Logic", logic);
        FieldSet(rc, "Step", step);
        var bm = baseType.GetMethod("BuildRequest", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var rm = baseType.GetMethod("Resolve", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var am = baseType.GetMethod("AcceptsTargetStatus", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var sm = adapter.GetType().GetProperty("Shape", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        var req = (UnitTargetRequest)bm.Invoke(adapter, new object[] { rc });
        object o = rm.Invoke(adapter, new object[] { rc });
        var res = new ARes { Request = req, Shape = sm != null ? (string)sm.GetValue(adapter, null) : null };
        res.Status = (TargetStatus)FieldGet(o, "Status");
        res.Targets = (List<UnitState>)FieldGet(o, "Targets");
        res.Error = (string)FieldGet(o, "Error");
        res.Detail = (string)FieldGet(o, "Detail");
        res.RandomDraws = (int)FieldGet(o, "RandomDraws");
        res.Accepts = (bool)am.Invoke(adapter, new object[] { res.Status });
        return res;
    }
    static string ACode(ARes r)
    {
        if (r == null) return "null";
        return "status=" + r.Status + " error=" + (r.Error ?? "null") + " draws=" + r.RandomDraws + " n=" + (r.Targets == null ? -1 : r.Targets.Count) + " targets=" + Names(r.Targets) + " accepts=" + r.Accepts;
    }
    static void Adapters(OwnerAssertReporter R, List<CardDef> pool)
    {
        const string A113 = "LineBTa113AdjacentToFriendlyWarlordAdapter";
        const string A115 = "LineBTa115AdjacentToEnemyWarlordAdapter";
        R.Ok(Nested(A113) != null && Nested(A115) != null && Nested("AtomRowTargetResolveContext") != null && Nested("AtomRowComposerRowPlan") != null && Nested("AtomUnitTargetAdapterBase") != null, "adapter.reflectionTypes.present", "");
        if (Nested(A113) == null || Nested(A115) == null) return;
        var a = BuildAdj(pool, SeedBase + 70); R.Ok(AdjReady(a), "adapter.fixture", "");
        if (!AdjReady(a)) return;
        int ri = a.Ctx.RandomNumbersIndex;
        // ta113 适配器：owner0 → Own3/Own5；默认请求槽位 acting/this/chosen null, commit 透传
        var critA = Crit113();
        var r0 = CallAdapter(A113, a.Ctx, 0, null, critA, true);
        R.Ok(r0.Shape == "ta113_adjacent_to_friendly_warlord", "adapter.ta113.shapeKey", "shape=" + r0.Shape);
        R.Ok(r0.Request != null && r0.Request.CasterSeat == 0 && r0.Request.ActingCard == null && r0.Request.ThisCard == null && r0.Request.Chosen == null && r0.Request.CommitRandom == true && ReferenceEquals(r0.Request.CriteriaRow, critA) && r0.Request.Role == TargetPayloadRole.Buff,
            "adapter.ta113.buildRequest.defaultSlots.casterOwner0_actingNull_thisNull_chosenNull_commitTrue_roleBuff", "");
        R.Ok(r0.Status == TargetStatus.Ok && Same(r0.Targets, a.Own[3], a.Own[5]) && r0.RandomDraws == 0 && r0.Error == null && r0.Accepts, "adapter.ta113.owner0.okOwn3Own5.accepts", ACode(r0));
        var r1 = CallAdapter(A113, a.Ctx, 1, a.Own[3], Crit113(), true);
        R.Ok(r1.Request.CasterSeat == 1 && ReferenceEquals(r1.Request.Chosen, a.Own[3]) && r1.Status == TargetStatus.Ok && Same(r1.Targets, a.Foe[3], a.Foe[5]), "adapter.ta113.owner1.chosenGivenButIgnored.okFoe3Foe5", ACode(r1));
        // 空池 → Empty 可接受（整卡该行 0 目标照常继续）
        {
            var e = Ctx(pool, SeedBase + 71);
            var re = CallAdapter(A113, e, 0, null, Crit113(), true);
            R.Ok(re.Status == TargetStatus.Empty && re.Targets != null && re.Targets.Count == 0 && re.Error == null && re.Accepts, "adapter.ta113.emptyPool.emptyStatusAccepted", ACode(re));
        }
        // ta115 适配器：owner0 → Foe3/Foe5；owner1 → Own3/Own5
        var s0 = CallAdapter(A115, a.Ctx, 0, null, Crit115(), true);
        R.Ok(s0.Shape == "ta115_adjacent_to_enemy_warlord", "adapter.ta115.shapeKey", "shape=" + s0.Shape);
        R.Ok(s0.Request != null && s0.Request.CasterSeat == 0 && s0.Request.ActingCard == null && s0.Request.ThisCard == null && s0.Request.Chosen == null && s0.Request.CommitRandom == true, "adapter.ta115.buildRequest.defaultSlots.sameAsTa113", "");
        R.Ok(s0.Status == TargetStatus.Ok && Same(s0.Targets, a.Foe[3], a.Foe[5]) && s0.Error == null && s0.Accepts, "adapter.ta115.owner0.okFoe3Foe5.accepts", ACode(s0));
        var s1 = CallAdapter(A115, a.Ctx, 1, null, Crit115(), true);
        R.Ok(s1.Status == TargetStatus.Ok && Same(s1.Targets, a.Own[3], a.Own[5]), "adapter.ta115.owner1.okOwn3Own5", ACode(s1));
        R.Ok(a.Ctx.RandomNumbersIndex == ri, "adapter.nonTrimCalls.zeroRng", "ri " + ri + "->" + a.Ctx.RandomNumbersIndex);

        // 随机裁剪经适配器：CommitRandom=false ⇒ NeedsRandomCommit Targets 空、零 RNG、Accepts=false；true ⇒ Ok 抽1、游标+1
        var b = BuildAdj(pool, SeedBase + 72); var c = b.Ctx; int rib = c.RandomNumbersIndex;
        int parity = c.RandomNumbers[rib % c.RandomNumbers.Length] % 2; UnitState picked = parity == 0 ? b.Own[3] : b.Own[5];
        var cap = Crit113(); cap.maxTargets = 1; cap.targetSelectMethod = 0;
        var pv = CallAdapter(A113, c, 0, null, cap, false);
        R.Ok(pv.Request.CommitRandom == false && pv.Status == TargetStatus.NeedsRandomCommit && pv.Targets.Count == 0 && pv.RandomDraws == 0 && !pv.Accepts && c.RandomNumbersIndex == rib, "adapter.ta113.random.previewCommitFalse.needsCommitZeroRng.targetsEmpty.acceptsFalse", ACode(pv));
        var cm = CallAdapter(A113, c, 0, null, cap, true);
        R.Ok(cm.Request.CommitRandom == true && cm.Status == TargetStatus.Ok && Same(cm.Targets, picked) && cm.RandomDraws == 1 && c.RandomNumbersIndex == rib + 1 && cm.Accepts, "adapter.ta113.random.commitTrue.okPrewarmedPick1.cursorPlus1.accepts", ACode(cm) + " picked=" + picked.Name);
        // 白名单经适配器：criteria 带 filterSpecificCards，新闸放行且 Matches 执行
        var cw = Crit113(); cw.filterSpecificCards = new[] { "B549_O5" };
        var rw = CallAdapter(A113, b.Ctx, 0, null, cw, true);
        R.Ok(rw.Status == TargetStatus.Ok && Same(rw.Targets, b.Own[5]) && rw.Accepts, "adapter.ta113.whitelistB549_O5.okOwn5Only", ACode(rw));
        // 形状闸真值经适配器 TryClassify：真 ta113 criteria 认领；把 targetsAffected 改 110 ⇒ 不归本适配器
        {
            var t113 = Nested(A113); var inst = Adapter(A113);
            var m = t113.GetMethod("TryClassify", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var cGood = Crit113(); var cBad = Crit113(); cBad.targetsAffected = 110;
            var argsGood = new object[] { null, 0, 1, new CardAbilitiesTruth.LogicDto { targetCriteria = cGood }, null, null };
            bool okGood = (bool)m.Invoke(inst, argsGood);
            var argsBad = new object[] { null, 0, 1, new CardAbilitiesTruth.LogicDto { targetCriteria = cBad }, null, null };
            bool okBad = (bool)m.Invoke(inst, argsBad);
            object specGood = argsGood[4]; string shapeGood = specGood != null ? (string)FieldGet(specGood, "Shape") : null; int taGood = specGood != null ? (int)FieldGet(specGood, "Ta") : -1;
            R.Ok(okGood && shapeGood == "ta113_adjacent_to_friendly_warlord" && taGood == 113 && !okBad, "adapter.ta113.tryClassify.realShapeAccepted.ta110RejectedForThisAdapter", "good=" + okGood + " shape=" + shapeGood + " ta=" + taGood + " bad=" + okBad);
        }
        {
            var t115 = Nested(A115); var inst = Adapter(A115);
            var m = t115.GetMethod("TryClassify", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var cGood = Crit115(); var cBad = Crit115(); cBad.targetsAffected = 113;
            var argsGood = new object[] { null, 0, 1, new CardAbilitiesTruth.LogicDto { targetCriteria = cGood }, null, null };
            bool okGood = (bool)m.Invoke(inst, argsGood);
            var argsBad = new object[] { null, 0, 1, new CardAbilitiesTruth.LogicDto { targetCriteria = cBad }, null, null };
            bool okBad = (bool)m.Invoke(inst, argsBad);
            object specGood = argsGood[4]; string shapeGood = specGood != null ? (string)FieldGet(specGood, "Shape") : null; int taGood = specGood != null ? (int)FieldGet(specGood, "Ta") : -1;
            R.Ok(okGood && shapeGood == "ta115_adjacent_to_enemy_warlord" && taGood == 115 && !okBad, "adapter.ta115.tryClassify.realShapeAccepted.ta113RejectedForThisAdapter", "good=" + okGood + " shape=" + shapeGood + " ta=" + taGood + " bad=" + okBad);
            // 白名单形状经 TryClassify 也接受；非法 Option 经 TryClassify 拒
            var cWl = Crit115(); cWl.filterSpecificCards = new[] { "X" };
            var aWl = new object[] { null, 0, 1, new CardAbilitiesTruth.LogicDto { targetCriteria = cWl }, null, null };
            bool okWl = (bool)m.Invoke(inst, aWl);
            var cNg = Crit115(); cNg.targetSelectMethod = 5; cNg.maxTargets = 1;
            var aNg = new object[] { null, 0, 1, new CardAbilitiesTruth.LogicDto { targetCriteria = cNg }, null, null };
            bool okNg = (bool)m.Invoke(inst, aNg);
            R.Ok(okWl && !okNg, "adapter.ta115.tryClassify.whitelistAccepted.method5Rejected", "wl=" + okWl + " method5=" + okNg);
        }
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  REAL_SOR60：真卡真 truth 自然认领 → 真 PlayCard 行为（SOR60 Holy Fire：ta10 督军 + ta113 督军相邻随从 + ca60 信仰）
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static void RealSor60(OwnerAssertReporter R, List<CardDef> pool)
    {
        var sor60 = Get(pool, "SOR60");
        R.Ok(sor60 != null, "real.SOR60.cardInPool", "");
        if (sor60 == null) return;
        ResetMine();
        var a = BuildAdj(pool, SeedBase + 900); var ctx = a.Ctx; var p0 = ctx.Players[0];
        R.Ok(AdjReady(a), "real.SOR60.fixture.fullBoard", "");
        if (!AdjReady(a)) return;
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int h0Atk = a.Own[4].Attack, h0Hp = a.Own[4].Health, o3Atk = a.Own[3].Attack, o5Atk = a.Own[5].Attack;
        var before = new int[9]; var beforeHp = new int[9]; for (int s = 0; s < 9; s++) { before[s] = a.Own[s].Attack; beforeHp[s] = a.Own[s].Health; }
        var fbefore = new int[9]; for (int s = 0; s < 9; s++) fbefore[s] = a.Foe[s].Attack;
        p0.Faith = 0; int faith0 = p0.GetCurrentFaith();
        R.Ok(p0.Hand.Count == 0 && p0.Energy == 20, "real.SOR60.fixture.hand0.energy20", "hand=" + p0.Hand.Count + " energy=" + p0.Energy);
        p0.Hand.Add(ctx.NewInstance(sor60)); int idx = p0.Hand.Count - 1; int placed;
        int code = RuleCore.PlayCard(ctx, 0, idx, 2, out placed);
        RuleCore.PumpActionQueues(ctx);
        R.Ok(code == RuleCodes.OK && p0.Hand.Count == 0 && p0.Discard.Count == 1, "real.SOR60.playCard.OK.cost0.hand0.discard1", "code=" + code + " hand=" + p0.Hand.Count + " discard=" + p0.Discard.Count + " energy=" + p0.Energy);
        R.Ok(a.Own[4].Attack == h0Atk + 2 && TempCount(a.Own[4]) == 1 && a.Own[4].Health == h0Hp, "real.SOR60.row0.ca30ta10.heroOnly.meleePlus2EOT.heroHpUnchanged.dormantDamageNotApplied", "hero atk " + h0Atk + "->" + a.Own[4].Attack + " hp=" + a.Own[4].Health + " tmp=" + TempCount(a.Own[4]));
        R.Ok(a.Own[3].Attack == o3Atk + 1 && TempCount(a.Own[3]) == 1 && a.Own[5].Attack == o5Atk + 1 && TempCount(a.Own[5]) == 1, "real.SOR60.row1.ca30ta113.warlordAdjacentOwn3AndOwn5Only.meleePlus1EOT", "Own3 atk " + o3Atk + "->" + a.Own[3].Attack + " tmp=" + TempCount(a.Own[3]) + "; Own5 atk " + o5Atk + "->" + a.Own[5].Attack + " tmp=" + TempCount(a.Own[5]));
        var badOwn = new List<string>();
        for (int s = 0; s < 9; s++) { if (s == 3 || s == 4 || s == 5) continue; if (a.Own[s].Attack != before[s] || TempCount(a.Own[s]) != 0) badOwn.Add("Own" + s + ":atk" + before[s] + "->" + a.Own[s].Attack + ",tmp" + TempCount(a.Own[s])); }
        R.Ok(badOwn.Count == 0, "real.SOR60.nonAdjacentOwnMinions_0_1_2_6_7_8.untouched", "bad=" + string.Join(";", badOwn.ToArray()));
        var badHp = new List<string>(); for (int s = 0; s < 9; s++) if (a.Own[s].Health != beforeHp[s]) badHp.Add("Own" + s + ":" + beforeHp[s] + "->" + a.Own[s].Health);
        R.Ok(badHp.Count == 0, "real.SOR60.allOwnHealthUnchanged.dormantDamage1OnRow0AndRow1NotApplied", "bad=" + string.Join(";", badHp.ToArray()));
        var badFoe = new List<string>(); for (int s = 0; s < 9; s++) if (a.Foe[s].Attack != fbefore[s]) badFoe.Add("Foe" + s);
        R.Ok(badFoe.Count == 0, "real.SOR60.enemyUnitsUntouched", "bad=" + string.Join(",", badFoe.ToArray()));
        R.Ok(p0.GetCurrentFaith() == faith0 + 1, "real.SOR60.row2.ca60.buffManaFaith.createMana1Faith1.faithPlus1", "faith " + faith0 + "->" + p0.GetCurrentFaith());
        R.Ok(Runs == 1 && Steps == 3 && StatHits == 3 && Declined == 0 && Drift == 0, "real.SOR60.counters.runs1.steps3.statHits3(hero+Own3+Own5).declined0.drift0", "runs=" + Runs + " steps=" + Steps + " stat=" + StatHits + " declined=" + Declined + " drift=" + Drift);
        R.Ok(RuleCore.StructuredAtomRowComposerManaRowsForTest == 1 && RuleCore.StructuredAtomRowComposerManaAppliedForTest == 1 && RuleCore.StructuredAtomRowComposerManaFaithSidesForTest == 1 && RuleCore.StructuredAtomExecutionsForTest == 0 && RuleCore.StructuredAtomDriftRejectsForTest == 0,
            "real.SOR60.manaCounters.rows1.applied1.faithSides1.legacyV4CountersZero", "manaRows=" + RuleCore.StructuredAtomRowComposerManaRowsForTest + " applied=" + RuleCore.StructuredAtomRowComposerManaAppliedForTest + " faithSides=" + RuleCore.StructuredAtomRowComposerManaFaithSidesForTest + " oldExec=" + RuleCore.StructuredAtomExecutionsForTest + " oldDrift=" + RuleCore.StructuredAtomDriftRejectsForTest);
        R.Ok(ctx.RandomNumbersIndex == ri0, "real.SOR60.zeroRng", "ri " + ri0 + "->" + ctx.RandomNumbersIndex);
        R.Ok(ctx.Events.Count > ev0 && CountLog(ctx, ev0, "RowComposer]·SOR60·") > 0, "real.SOR60.logs.viaRowComposer", "events=" + (ctx.Events.Count - ev0) + " rowComposerLines=" + CountLog(ctx, ev0, "RowComposer]·SOR60·"));
    }
    static int CountLog(BattleContext ctx, int from, string needle)
    {
        int n = 0; for (int i = from < 0 ? 0 : from; i < ctx.Events.Count; i++) { string l = ctx.Events[i] ?? ""; if (l.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  CENSUS：全 truth ta 形状 + 自然认领影响面（live pool；只读快照）
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static void Census(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        // ① live truth 全量 ta 计数（含 TA113 三行 三卡）与三行真实 criteria 过闸
        var taCounts = new Dictionary<int, int>();
        int ta113Rows = 0; var ta113Cards = new List<string>(); var ja = new List<string>();
        var byId = typeof(CardAbilitiesTruth).GetField("_byId", BindingFlags.NonPublic | BindingFlags.Static);
        var map = byId != null ? byId.GetValue(null) as System.Collections.IDictionary : null;
        if (map != null)
        {
            foreach (System.Collections.DictionaryEntry en in map)
            {
                var tc = en.Value as CardAbilitiesTruth.CardDto; if (tc == null || tc.abilities == null) continue;
                for (int ai = 0; ai < tc.abilities.Length; ai++)
                {
                    var ab = tc.abilities[ai]; if (ab == null || ab.logic == null) continue;
                    for (int li = 0; li < ab.logic.Length; li++)
                    {
                        var lg = ab.logic[li]; var c = lg != null ? lg.targetCriteria : null; int ta = c != null ? c.targetsAffected : 0;
                        int n; taCounts.TryGetValue(ta, out n); taCounts[ta] = n + 1;
                        if (ta == 113) { ta113Rows++; ta113Cards.Add(tc.id); string w = WhyOf(Why113Mi, c); ja.Add(tc.id + "[ab" + ai + ",lg" + li + ",ca" + lg.chosenAbility + "]=" + (w ?? "accepted")); R.Ok(w == null, "census.ta113.liveRowAccepted." + tc.id + ".ab" + ai + "lg" + li, "why=" + (w ?? "null")); }
                    }
                }
                // 主动/替代能力行也计入全 truth 行普查（与只读脚本 census_ta.py 同口径：abilities + activeAbility + alternativeAbility 的 logic[]）
                for (int kind = 0; kind < 2; kind++)
                {
                    var act = kind == 0 ? tc.activeAbility : tc.alternativeAbility;
                    if (act == null || act.logic == null) continue;
                    for (int li = 0; li < act.logic.Length; li++)
                    {
                        var lg = act.logic[li]; var c = lg != null ? lg.targetCriteria : null; int ta = c != null ? c.targetsAffected : 0;
                        int n; taCounts.TryGetValue(ta, out n); taCounts[ta] = n + 1;
                        if (ta == 113) { ta113Rows++; ta113Cards.Add(tc.id); string w = WhyOf(Why113Mi, c); ja.Add(tc.id + "[" + (kind == 0 ? "active" : "alt") + ",lg" + li + ",ca" + lg.chosenAbility + "]=" + (w ?? "accepted")); R.Ok(w == null, "census.ta113.liveRowAccepted." + tc.id + ".k" + kind + "lg" + li, "why=" + (w ?? "null")); }
                    }
                }
            }
        }
        R.Ok(ta113Rows >= 3 && ta113Cards.Count >= 3, "census.ta113.liveRowsAtLeast3", "rows=" + ta113Rows + " rowsDetail=" + string.Join(" | ", ja.ToArray()));
        int cnt115 = 0, cnt100 = 0, cnt106 = 0; taCounts.TryGetValue(115, out cnt115); taCounts.TryGetValue(100, out cnt100); taCounts.TryGetValue(106, out cnt106);
        R.Ok(cnt115 == 0 && cnt100 == 18 && cnt106 == 1, "census.otherAdjacentTas.liveCounts.ta115_0.ta100_18.ta106_1", "115=" + cnt115 + " 100=" + cnt100 + " 106=" + cnt106);
        int n113, n0, n10, n110, n90; taCounts.TryGetValue(113, out n113); taCounts.TryGetValue(0, out n0); taCounts.TryGetValue(10, out n10); taCounts.TryGetValue(110, out n110); taCounts.TryGetValue(90, out n90);
        int totalRows = 0; foreach (KeyValuePair<int, int> kv in taCounts) totalRows += kv.Value;
        int n30, n20; taCounts.TryGetValue(30, out n30); taCounts.TryGetValue(20, out n20);
        // 注：此处为 C# 运行期 truth 投影（CardAbilitiesTruth._byId，2024 行）；脚本直读 cards_truth.json 为 2078 行（含更多主动/替代 logic 槽，见报告附件）。两口径的 ta113 都是 3 行。
        R.Ok(totalRows == 2024 && n10 == 495 && n90 == 44 && n110 == 16 && n113 == 3 && n0 == 346 && n30 == 404 && n20 == 323, "census.runtimeTruthProjection.allLogicRows2024.ta10_495.ta30_404.ta20_323.ta90_44.ta110_16.ta113_3", "total=" + totalRows + " 10=" + n10 + " 30=" + n30 + " 20=" + n20 + " 90=" + n90 + " 110=" + n110 + " 113=" + n113 + " 0=" + n0);

        // ② 自然认领集合（快照＝gate 编译口径）：会话511 Wave4 合并世界实测 20 卡 = s509 的 16 + 本线新闭合 SOR60（圣火：ta113 督军相邻适配器，AddStats/AddStats/LineA.BuffMana 3 步）
        //    + 同会话 reanimate 线新闭合 3 张：隐藏 27a4b748…[LineA.Reanimate]、SAU41[LineA.Reanimate]、SAU49[LineA.Reanimate]（本线入线时点读数 17 已被合并世界推进）；SAU55（ca50 无 handler）与隐藏 f826（ca100 行不闭合）仍不认领。
        var owned = new List<string>(); var kinds = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(c);
            if (snap == null || snap.Length == 0) continue;
            owned.Add(c.Id);
            string ks = snap.Length == 1 && snap[0] != null && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?";
            kinds.Add(c.Id + "[" + ks + "]");
        }
        owned.Sort(StringComparer.Ordinal); kinds.Sort(StringComparer.Ordinal);
        // 会话512 最小原位适配（Wave4 summonbuff 合并实测）：自然认领 20→23 卡：+9c3562ff…[LineA.SummonFixed]（隐藏 Path of Command）、+SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly]（Spyder Nest）、+e59ac9e4…[LineA.SummonFixed/LineA.SummonFixed]（隐藏 Skyborne Deployment，两 ability）；原 20 卡 kinds 逐字不变；SAU55/f826 仍不认领。
        // 会话513 最小原位适配（s512 三线合并实测）：自然认领 23→50 卡（新增见 B520 注释）；原 23 卡 kinds 逐字不变；SAU55 仍不认领；f826 Ethereal Supreme 现由 buffothers2 正当认领（见下方 census.EtherealSupreme 正向期望）。
        // 会话514 最小原位适配（最终合并实测，damage2b 卡闸只收单 ability 整卡后）：自然认领 50→55 卡（+SAU56[LineA.Destroy/TacticDamageBulk.Damage]、GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait]（damage2b trigger0_tactic_atom_mix）；ASH36[LineA.Recall/TacticCostChange.BuffEffectCost]、隐藏 7c45a641…[LineA.Recall/TacticCostChange.BuffEffectCost]、UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded]（costchange trigger0_tactic_costchange_bulk））；kinds 按 55 卡实测重算（原 50 卡逐字不变；8901e35c… 多 ability 让路旧路不在集内）；SAU55 仍不认领、f826 仍由 buffothers2 认领（下方两项不动）。
        string expIds = "24fcaf45556573549b922c06cad3aa2c,27a4b748a7bf358499f038aa09895ead,3e99603a7b7b2c54c8f1ad40250ee2ae,453b0e8f88e094a17866a6979f389ef5,461354d98aa5e3142afa4eb4922e5456,468db99b4b10d0745bab346df37d3fb2,508002f5d7ee54f4686aefa2e6adce41,55b8e3d2040f86d4190ffb1a91abb5ed,708c0306e73fd494eb0f718ddaeea48a,760bd3afde513774d96d6492f995fd37,7c45a641ec845994097d185af58715f6,8425b809e9e64e24f9035f709f5aaee4,9c3562ffa183ede41b1626d9c9dc1e2f,9e0eecf8cb9a8df49bf18cc5d9051109,9f4e1b7ea9f00da458c6a859a4e958c8,9f75a6fe11922eb409ffbad4ecdeb405,AM39,AM47,ASH36,ASH39,ASH49,ASH50,ASH53,BL44,BL52,DA41,DA58,DA59,EC37,EC40,GOF30,GOF32,GOF35,GOF36,GOF44,GOF53,GOF99,GSC40,GSC59,SAU41,SAU43,SAU46,SAU49,SAU56,SAU58,SOR46,SOR52,SOR58,SOR60,SOR61,SOR75,TAU45,TL43,TL45,TL46,UM34,UM37,UM39,UM42,UM54,UM62,a84a5b49f0ca9144585058db6987c2a0,b14d1db2b0730d649b3bec35af100363,b3dce3f10cc118541910156ec8da1d9b,c4ff279078605aa42942c8dd16b77147,cbc9d98e39cc7fb4fa6f94c7e69bda18,cc11838649ff68a40b7d5d2b9fccd2bc,d3e99cb18b8cbba4081486f57f510f75,dcbd28525888ce54aaa93a47ba4de1e6,e3b5735d801fcbd49aa8d3975a5b0c31,e3d67d86f73f7564eb0bf886ec848af6,e59ac9e46f4ea804784e954c3b820e77,e874c2bd84895e64694daa44bd5fd5c2,ef596edae1828bd46bfc4348535a3acc,f45dd53721b645b4ab45d334edb986af,f8260229254a09746af6d9ff7a9b0b54";
        string expKinds = "24fcaf45556573549b922c06cad3aa2c[LineA.Destroy/LineA.Stun] 27a4b748a7bf358499f038aa09895ead[LineA.Reanimate] 3e99603a7b7b2c54c8f1ad40250ee2ae[LineA.DrawExpanded/TacticCostChange.PrevFilteredCost] 453b0e8f88e094a17866a6979f389ef5[TacticDamageBulk.Damage] 461354d98aa5e3142afa4eb4922e5456[BuffOthers3.AddStats/BuffOthers3.AddStats] 468db99b4b10d0745bab346df37d3fb2[TacticDamageBulk.Damage] 508002f5d7ee54f4686aefa2e6adce41[BuffOthers3.AddStats/BuffOthers3.AddTrait] 55b8e3d2040f86d4190ffb1a91abb5ed[BuffOthers3.AddTrait/BuffOthers3.AddStats] 708c0306e73fd494eb0f718ddaeea48a[TacticDamageBulk.Damage] 760bd3afde513774d96d6492f995fd37[LineA.FixedDamage/BuffOthers2.AddStats] 7c45a641ec845994097d185af58715f6[LineA.Recall/TacticCostChange.BuffEffectCost] 8425b809e9e64e24f9035f709f5aaee4[BuffOthers3.AddStats/BuffOthers3.AddTrait/BuffOthers3.AddStats] 9c3562ffa183ede41b1626d9c9dc1e2f[LineA.SummonFixed] 9e0eecf8cb9a8df49bf18cc5d9051109[BuffOthers2.AddStats/BuffOthers2.AddStats] 9f4e1b7ea9f00da458c6a859a4e958c8[BuffOthers3.AddStats/BuffOthers3.AddTrait] 9f75a6fe11922eb409ffbad4ecdeb405[BuffOthers2.AddStats/BuffOthers2.AddTrait] AM39[TacticDamageBulk.Damage] AM47[TacticUtility.ResetDuty/LineA.DrawExpanded] ASH36[LineA.Recall/TacticCostChange.BuffEffectCost] ASH39[AddTrait/LineA.Stun] ASH49[TacticDamageBulk.Damage] ASH50[Heal/AddTrait] ASH53[LineA.DrawExpanded] BL44[AddTrait/AddTrait] BL52[TacticDamageBulk.Damage] DA41[Heal/LineA.BuffMana] DA58[LineA.Destroy/LineA.BuffMana/LineA.BuffMana] DA59[LineA.BuffMana/LineA.BuffMana] EC37[LineA.FixedDamage/LineA.Draw] EC40[LineA.FixedDamage/EventCtx.FollowUpSchedule] GOF30[TacticDamageBulk.Damage/TacticDamageNext.StunDormant] GOF32[TacticDamageBulk.Damage] GOF35[BuffOthers2.AddTrait/BuffOthers2.AddStats] GOF36[BuffOthers3.AddTrait/BuffOthers3.AddTrait] GOF44[TacticDamageBulk.Damage] GOF53[TacticUtility.HandBuffCost] GOF99[TacticDamageBulk.Damage/LineA.RemoveTrait] GSC40[TacticDamageBulk.Damage] GSC59[TacticDamageNext.HandScaledDamage] SAU41[LineA.Reanimate] SAU43[AddTrait/LineA.RemoveTrait/LineA.RemoveTrait] SAU46[LineA.SummonFixed/LineA.SummonFixed/LineA.VfxOnly] SAU49[LineA.Reanimate] SAU56[LineA.Destroy/TacticDamageBulk.Damage] SAU58[TacticCostChange.BuffEffectCost/LineA.DrawExpanded] SOR46[AddTrait/AddTrait] SOR52[TacticDamageBulk.Damage] SOR58[LineA.DrawExpanded] SOR60[AddStats/AddStats/LineA.BuffMana] SOR61[TacticUtility.HandBuffCost] SOR75[AddTrait/Heal] TAU45[LineA.Stun/AddTrait] TL43[Heal/AddStats] TL45[AddTrait/AddStats] TL46[TacticDamageBulk.Damage] UM34[TacticDamageBulk.Damage] UM37[TacticDamageBulk.Damage] UM39[EventCtx.FollowUpSchedule] UM42[AddTrait/AddStats] UM54[AddStats/AddTrait] UM62[TacticCostChange.BuffEffectCost/LineA.DrawExpanded] a84a5b49f0ca9144585058db6987c2a0[TacticDamageBulk.Damage] b14d1db2b0730d649b3bec35af100363[BuffOthers3.AddTrait] b3dce3f10cc118541910156ec8da1d9b[LineA.DrawExpanded/TacticCostChange.BuffEffectCost] c4ff279078605aa42942c8dd16b77147[LineA.DrawExpanded] cbc9d98e39cc7fb4fa6f94c7e69bda18[LineA.CreateFixed/TacticCostChange.HandBuffCost] cc11838649ff68a40b7d5d2b9fccd2bc[BuffOthers2.AddStats/TacticUtility.ResetDuty] d3e99cb18b8cbba4081486f57f510f75[TacticDamageBulk.Damage] dcbd28525888ce54aaa93a47ba4de1e6[LineA.DrawExpanded] e3b5735d801fcbd49aa8d3975a5b0c31[LineA.FixedDamage/BuffOthers2.AddTrait] e3d67d86f73f7564eb0bf886ec848af6[LineA.FixedDamage/BuffOthers2.AddStats] e59ac9e46f4ea804784e954c3b820e77[LineA.SummonFixed/LineA.SummonFixed] e874c2bd84895e64694daa44bd5fd5c2[BuffOthers3.AddStats] ef596edae1828bd46bfc4348535a3acc[BuffOthers3.AddTrait/BuffOthers3.AddStats] f45dd53721b645b4ab45d334edb986af[TacticDamageBulk.Damage] f8260229254a09746af6d9ff7a9b0b54[BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed]";
        string gotIds = string.Join(",", owned.ToArray()); string gotKinds = string.Join(" ", kinds.ToArray());
        R.Ok(gotIds == expIds && owned.Count == 76, "census.naturalClaimSet.s515merge58.withS515BuffOthers3Line", "count=" + owned.Count + " ids=" + gotIds);
        R.Ok(gotKinds == expKinds, "census.naturalClaimKinds.exact58OrderAndAtoms.s515MergedWorld", gotKinds);
        R.Ok(Drift == 2 && Runs == 0 && Steps == 0, "census.snapshot.gateCompileOnly.zeroRunsZeroStepsOnlyKnownBoundaryDrift2", "runs=" + Runs + " steps=" + Steps + " drift=" + Drift);
        var sau55 = Get(pool, "SAU55"); var ethereal = Get(pool, "f8260229254a09746af6d9ff7a9b0b54");
        if (sau55 != null) R.Ok(Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(sau55)), "census.SAU55.notClaimed.ca50RowHasNoHandler", "");
        // 会话513 最小原位适配：隐藏 f826 Ethereal Supreme 现由 buffothers2 扩面帧正当整卡认领（kinds=BuffOthers2.AddStats/BuffOthers2.AddStats/LineA.CreateFixed，属实测 50 集）；旧「ca100 行在此不闭合 ⇒ 未认领空快照」负向期望过时，改钉新事实。
        if (ethereal != null) R.Ok(!Empty(RuleCore.StructuredAtomRowComposerSnapshotForTest(ethereal)), "census.EtherealSupreme.nowClaimedByS513BuffOthers2.kindBuffOthers2AddStatsAddStatsCreateFixed", ethereal.Id);
        ResetMine();
    }
    static bool Empty(RuleCore.AtomRowComposerSnapshot[] a) { return a == null || a.Length == 0; }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    //  REGRESSION：旧 ta 口径不变（ta90/ta110 null→Empty、ta110 死锚、旧未开放码、两口径并存只读）
    // ════════════════════════════════════════════════════════════════════════════════════════════════
    static void Regression(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdj(pool, SeedBase + 100); R.Ok(AdjReady(a), "regression.fixture", "");
        if (!AdjReady(a)) return;
        var ctx = a.Ctx; int ri0 = ctx.RandomNumbersIndex;
        // ta90/ta110 chosen=null 原版空池（不回落 actingCard）——旧口径不变
        var c90 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1 };
        var c110 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeMinions = 1 };
        var n90 = RunResolve(ctx, 0, c90, null, a.Own[6], a.Own[6], true);
        var n110 = RunResolve(ctx, 0, c110, null, a.Own[6], a.Own[6], true);
        R.Ok(EmptyOk(n90) && EmptyOk(n110), "regression.ta90ta110.chosenNull.actingAndThisLive.stillEmpty", Code(n90) + " | " + Code(n110));
        // ta110 死锚仍照常取邻 [外侧 Own7, 内侧 Own5]
        a.Own[6].Health = 0;
        var d110 = RunResolve(ctx, 0, c110, a.Own[6], null, null, true);
        R.Ok(d110.Status == TargetStatus.Ok && Same(d110.Ordered, a.Own[7], a.Own[5]) && !a.Own[6].IsAlive, "regression.ta110.deadAnchorStillListed.stillOkOuterOwn7_innerOwn5", Code(d110));
        // 旧未开放码保持（B507 钉住的 ta130/ta140/ta150/ta180/ta230；以及 ta105/ta80/ta50 等仍未开）
        int[] stillClosed = { 130, 140, 150, 180, 230, 105, 80, 70, 40, 50, 60, 65, 180, 245, 235, 160, 170 };
        var wrong = new List<string>();
        for (int i = 0; i < stillClosed.Length; i++)
        {
            var rr = RunResolve(ctx, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = stillClosed[i], friendlyUnits = 1, enemyUnits = 1, includeHero = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 0, conditionsFilter = 0 }, a.Own[6], a.Own[7], a.Own[5], true);
            if (!(rr.Status == TargetStatus.Unsupported && rr.Error == "ta_not_opened_p0:" + stillClosed[i])) wrong.Add(stillClosed[i] + ":" + rr.Status + "/" + rr.Error);
        }
        R.Ok(wrong.Count == 0, "regression.ta_not_opened.ta130_140_150_180_230_105_80_70_40_50_60_65_245_235_160_170.unchanged", "wrong=" + (wrong.Count == 0 ? "(none)" : string.Join(",", wrong.ToArray())));
        R.Ok(RuleCore.TargetContractsActingCardFallbackApplies(180) && !RuleCore.TargetContractsActingCardFallbackApplies(113) && !RuleCore.TargetContractsActingCardFallbackApplies(115) && !RuleCore.TargetContractsActingCardFallbackApplies(100) && !RuleCore.TargetContractsActingCardFallbackApplies(106),
            "regression.actingFallbackScope.only180.newAdjacentTasFalse", "");
        // 旧 ta30/ta20/ta120/ta240 正控
        R.Ok(RunResolve(ctx, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, a.Own[0], null, null, true).Ordered.Count == 1, "regression.ta30.chosen.directSingletonUnchanged", "");
        var t20 = RunResolve(ctx, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, null, null, a.Own[0], true);
        R.Ok(t20.Status == TargetStatus.Ok && Same(t20.Ordered, a.Own[0]), "regression.ta20.thisCard.unchanged", Code(t20));
        var t120 = RunResolve(ctx, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120 }, null, a.Own[5], null, true);
        R.Ok(t120.Status == TargetStatus.Ok && Same(t120.Ordered, a.Own[4]), "regression.ta120.actingOwn5.ownWarlordUnchanged", Code(t120));
        var t240 = RunResolve(ctx, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 240, friendlyUnits = 1, enemyUnits = 0 }, null, null, null, true);
        R.Ok(t240.Status == TargetStatus.Ok && t240.Ordered.Count == 1, "regression.ta240.lowestHealth.singletonUnchanged", Code(t240));
        // ta10 自动池不含死 Own6（上面置死）；仍 7 员按 PlayOrder
        var t10 = RunResolve(ctx, 0, new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }, null, null, null, true);
        R.Ok(t10.Status == TargetStatus.Ok && t10.Ordered.Count == 7 && !HasRef(t10.Ordered, a.Own[6]), "regression.ta10.aliveFriendlyMinionsOnly.deadOwn6Excluded.still7", Code(t10));
        R.Ok(ctx.RandomNumbersIndex == ri0, "regression.wholeSection.zeroRng", "ri " + ri0 + "->" + ctx.RandomNumbersIndex);

        // 两口径并存：旧 ta110 合同 (Chosen 锚) 与新 ta113 (督军锚) 同一 Cast 同一局互不干扰；仅只读查询
        var b = BuildAdj(pool, SeedBase + 101); var c = b.Ctx;
        var oldAdj = RunResolve(c, 0, c110, b.Own[6], null, null, true);
        var newAdj = RunResolve(c, 0, Crit113(), b.Own[6], null, null, true);
        R.Ok(oldAdj.Status == TargetStatus.Ok && Same(oldAdj.Ordered, b.Own[7], b.Own[5]) && newAdj.Status == TargetStatus.Ok && Same(newAdj.Ordered, b.Own[3], b.Own[5]),
            "regression.twoCalibers.sameChosenOwn6.ta110usesChosenNeighbors_ta113usesWarlordFlanks", "old=" + Code(oldAdj) + " new=" + Code(newAdj));
        // 适配器注册序（内置 ta30 → 线 A 已注册 → 线 B 旧四 → 新 ta113/ta115 → LineC）：经快照编译确认 SOR60 的行形状由新适配器提供
        var sor60 = Get(pool, "SOR60");
        if (sor60 != null)
        {
            var snap = RuleCore.StructuredAtomRowComposerSnapshotForTest(sor60);
            // AtomRowComposerSnapshot 是否带 RowShape 未知；以 kinds 与自然认领为证，不反射私有字段
            R.Ok(snap != null && snap.Length == 1 && snap[0].StepKinds != null && string.Join("/", snap[0].StepKinds) == "AddStats/AddStats/LineA.BuffMana", "regression.SOR60.snapshotKinds.twoAddStatsThenBuffMana", "kinds=" + (snap != null && snap.Length == 1 && snap[0].StepKinds != null ? string.Join("/", snap[0].StepKinds) : "?"));
        }
    }
}
