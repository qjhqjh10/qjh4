// B536_TargetResolverParity_Assert.cs — 会话510 · 共享目标合同 ResolveUnitTargets 原版对拍（actingCard 回落作用域 + ta110 死亡锚点）
//
//   被测 = Core/RuleCore.TargetContracts.cs 的 RuleCore.ResolveUnitTargets(in UnitTargetRequest)（+ 只读作用域声明
//          RuleCore.TargetContractsActingCardFallbackApplies(int)）与其 RowComposer 适配器 / 真实原子 lane。
//   口径（原版第一权威 d:/2/tools/decomp_full/AbilityLogic__GetTargets.c；clean d:/2/tools/cpp2il/out_il2csharp/Assembly-CSharp/AbilityLogic.cs）：
//     ① actingCard 回落只在 ta180 choiceResolution 分支内（Ghidra :89 的 if(iVar6==0xb4) 块内 :156-158 `op_Equality(param_5,0) ⇒ param_5=param_4`；
//        clean 该块 `targetCard == null ? actingCard : targetCard`，仅用于 traitsFilter==mutation 的 HasSingleUseMutation）。
//        ta30/ta220/ta90/ta110 读到 targetCard==null 都不追加/不取邻/不回落；ta20/ta10/ta240 与 targetCard 无关；ta120 只用 actingCard.isPlayer。
//        ⇒ 本断言钉死：ta90/ta110 在 chosen=null 时即便 ActingCard 给了活单位也仍是 Empty（不得被改成 actingCard 兜底）。
//     ② ta110 分支只判 targetCard!=null（Ghidra :1046-1059；clean `if (targetCard != null) pooled = GetAdjacentUnits(targetCard)`），无 IsAlive 判断；
//        MinionManager__GetAdjacentUnits.c:18-118 在己方部队 List 里按引用定位锚点取邻位，不读死活 ⇒ 已死但仍是棋盘列表成员 ⇒ 原版照常取邻。
//        锚点不在列表/已离场 ⇒ AdjacentUnits 定位不到 ⇒ 空；chosen=null ⇒ Empty。
//   分组：SCOPE 作用域/载体类型 · TA90_NULL · TA110_DEAD（顺序/过滤/残骸/边界/督军/离场/裁剪/RNG）· CONTROLS（ta30/220/20/120/10/240/180）
//        · ADAPTERS（LineB ta90/ta110 适配器反射真调 BuildRequest→Resolve）· REAL_AM74（真卡真 v4 原子 lane）· SYN_TL43（合成 truth RowComposer 端到端）。
//   ⚠️ 仅 ownerprobe/Unity Editor L1 内环；不改旧断言、truth 落盘、台账、Resources、旧 lane 行为。合成 truth 只改内存 DTO+运行期 CountSetSpec，finally 还原。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B536_TargetResolverParity_Assert
{
    const string Tag = "B536PARITY";
    const int SeedBase = 536000;

    // ── 原子计数（只读 ForTest）────────────────────────────────────────────────────────────────────────
    static int RC_Runs { get { return RuleCore.StructuredAtomRowComposerRunsForTest; } }
    static int RC_Steps { get { return RuleCore.StructuredAtomRowComposerStepsForTest; } }
    static int RC_Stat { get { return RuleCore.StructuredAtomRowComposerStatHitsForTest; } }
    static int RC_HealActual { get { return RuleCore.StructuredAtomRowComposerHealActualForTest; } }
    static int RC_Drift { get { return RuleCore.StructuredAtomRowComposerDriftForTest; } }
    static void ResetMine()
    {
        RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomHealFixedForTest(); RuleCore.ResetStructuredAtomEcForTest();
        RuleCore.ResetStructuredAtomHealBuffForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
    }
    static string V4Counters()
    {
        return "exec=" + RuleCore.StructuredAtomExecutionsForTest + " steps=" + RuleCore.StructuredAtomStepsForTest + " applied=" + RuleCore.StructuredAtomAppliedForTest
            + " stunned=" + RuleCore.StructuredAtomStunnedForTest + " buffed=" + RuleCore.StructuredAtomBuffedForTest + " declined=" + RuleCore.StructuredAtomDeclinedForTest
            + " drift=" + RuleCore.StructuredAtomDriftRejectsForTest;
    }

    // ── 夹具（真卡池 + 合成确定性单位；id 全带 B536_ 前缀）──────────────────────────────────────────────
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B536_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range, int keyword = 5)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        c.AttachKeywordId(keyword);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B536_HERO0") }, new List<CardDef> { Hero("B536_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++) { ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear(); ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20; }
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

    /// <summary>连续满棋盘（两侧槽 0..3,5..8 全满 + 4 督军）。己方关键词：0 Inf·1 Veh·2 Beast·3 Inf·4 Hero·5 Veh·6 Beast·7 Inf·8 Veh。
    /// 故死锚 Own[6](Beast) 的原序邻居 = [外侧 Own[7](Inf), 内侧 Own[5](Veh)] —— 一个步兵一个载具，便于验证过滤保序不换位。</summary>
    sealed class Adj { public BattleContext Ctx; public UnitState[] Own = new UnitState[9]; public UnitState[] Foe = new UnitState[9]; }
    static Adj BuildAdj(List<CardDef> pool, int seed)
    {
        var a = new Adj(); a.Ctx = Ctx(pool, seed);
        int[] ownKw = { 5, 10, 35, 5, 0, 10, 35, 5, 10 };
        int[] foeKw = { 5, 10, 35, 5, 0, 10, 35, 5, 10 };
        for (int s = 0; s < 9; s++)
        {
            if (s == 4) { a.Own[4] = a.Ctx.Players[0].Warlord; a.Foe[4] = a.Ctx.Players[1].Warlord; continue; }
            a.Own[s] = Place(a.Ctx, 0, s, Troop("B536_O" + s, s + 1, 4 + s, s % 2, ownKw[s]));
            a.Foe[s] = Place(a.Ctx, 1, s, Troop("B536_F" + s, s + 1, 4 + s, s % 2, foeKw[s]));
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
    static bool HasRef(IReadOnlyList<UnitState> xs, UnitState u)
    {
        if (xs == null) return false;
        for (int i = 0; i < xs.Count; i++) if (ReferenceEquals(xs[i], u)) return true;
        return false;
    }
    static string Code(UnitTargetResolution r)
    {
        if (r == null) return "result=null";
        return "status=" + r.Status + " error=" + (r.Error ?? "null") + " detail=" + (r.Detail ?? "null") + " draws=" + r.RandomDraws
            + " n=" + (r.Ordered == null ? -1 : r.Ordered.Count) + " ordered=" + Names(r.Ordered)
            + " pre=" + (r.PreCutCandidates == null ? "null" : Names(r.PreCutCandidates));
    }
    static CardAbilitiesTruth.CriteriaDto Crit(int ta)
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta };
    }
    /// <summary>ta110 friendly 小兵（不含督军/残骸）基准形状。</summary>
    static CardAbilitiesTruth.CriteriaDto Crit110FriendlyMinions()
    {
        return new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0 };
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
        for (int s = start; s < start + 80; s++)
        {
            var c = Ctx(pool, s);
            int v = c.RandomNumbers[c.RandomNumbersIndex % c.RandomNumbers.Length] % 2;
            if (v == want) return s;
        }
        return -1;
    }

    // ════════════════════════════════════════════════════════════════════════════════════════════════
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        List<CardDef> pool = null;
        try { pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp(); } catch (Exception) { pool = null; }
        if (pool == null) pool = new List<CardDef>();
        R.Ok(pool.Count >= 1142 && CardAbilitiesTruth.IsLoaded, "host.poolAndTruth.loaded", "pool=" + pool.Count + " truth=" + CardAbilitiesTruth.IsLoaded + " count=" + CardAbilitiesTruth.Count);
        R.Section("SCOPE", delegate { Scope(R); });
        R.Section("TA90_NULL", delegate { Ta90Null(R, pool); });
        R.Section("TA110_DEAD", delegate { Ta110Dead(R, pool); });
        R.Section("CONTROLS", delegate { Controls(R, pool); });
        R.Section("ADAPTERS", delegate { Adapters(R, pool); });
        R.Section("REAL_AM74", delegate { RealAm74(R, pool); });
        R.Section("SYN_TL43", delegate { SynTl43(R, pool); });
        R.Finish();
    }

    // ── SCOPE：actingCard 回落作用域 + 载体类型边界 ────────────────────────────────────────────────
    static void Scope(OwnerAssertReporter R)
    {
        R.Ok(RuleCore.TargetContractsActingCardFallbackApplies(180), "scope.fallbackApplies.ta180.choiceResolution.only", "Ghidra :89 block :156-158 / clean targetCard==null?actingCard:targetCard");
        int[] noFb = { 0, 10, 20, 30, 40, 50, 70, 80, 90, 100, 105, 106, 110, 113, 115, 120, 130, 140, 150, 160, 161, 162, 170, 190, 200, 201, 210, 220, 230, 235, 240, 245 };
        var bad = new List<string>();
        for (int i = 0; i < noFb.Length; i++) if (RuleCore.TargetContractsActingCardFallbackApplies(noFb[i])) bad.Add(noFb[i].ToString());
        R.Ok(bad.Count == 0, "scope.fallbackScope.excludes30_10_90_110_120_20_220_240_andAllOthers", "wrong=" + (bad.Count == 0 ? "(none)" : string.Join(",", bad.ToArray())));
        var fActing = typeof(UnitTargetRequest).GetField("ActingCard");
        var fThis = typeof(UnitTargetRequest).GetField("ThisCard");
        var fChosen = typeof(UnitTargetRequest).GetField("Chosen");
        R.Ok(fActing != null && fActing.FieldType == typeof(UnitState) && fThis != null && fThis.FieldType == typeof(UnitState) && fChosen != null && fChosen.FieldType == typeof(UnitState),
            "scope.carrier.AllThreeRequestUnitSlotsAreUnitStateOnly", "ActingCard=" + (fActing == null ? "missing" : fActing.FieldType.Name) + " ThisCard=" + (fThis == null ? "missing" : fThis.FieldType.Name) + " Chosen=" + (fChosen == null ? "missing" : fChosen.FieldType.Name));
        var nonUnit = new List<string>();
        var fs = typeof(UnitTargetRequest).GetFields(BindingFlags.Public | BindingFlags.Instance);
        for (int i = 0; i < fs.Length; i++)
        {
            Type ft = fs[i].FieldType;
            if (ft == typeof(CardDef)) nonUnit.Add(fs[i].Name + ":CardDef");
            if (ft == typeof(CardInstance)) nonUnit.Add(fs[i].Name + ":CardInstance");
        }
        R.Ok(nonUnit.Count == 0, "scope.carrier.NoSlotCanHoldJustPlayedTacticCardScript.typeGapExplained", "nonUnitSlots=" + (nonUnit.Count == 0 ? "(none)" : string.Join(",", nonUnit.ToArray())));
        R.Ok(!typeof(RuleCore).GetMethod("ResolveUnitTargets", BindingFlags.Public | BindingFlags.Static).ReturnType.Equals(typeof(void)), "scope.api.ResolveUnitTargetsReadOnlyEntryPresent", "");
    }

    // ── ① ta90 chosen=null：原版不回落 actingCard（ActingCard 活/死/敌我/督军皆然）───────────────────
    static void Ta90Null(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdj(pool, SeedBase + 1);
        R.Ok(AdjReady(a), "ta90.fixture.boardReady", "own6=" + (a.Own[6] == null ? "null" : a.Own[6].Name));
        if (!AdjReady(a)) return;
        var crit = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0 };
        int ri0 = a.Ctx.RandomNumbersIndex;
        UnitState own6 = a.Own[6], own7 = a.Own[7], own5 = a.Own[5], hero0 = a.Own[4], foe6 = a.Foe[6];
        R.Ok(ownerAlive(own6) && !own6.IsRemnant, "ta90.fixture.own6AliveFriendlyBeast", stats(own6));
        var r0 = RunResolve(a.Ctx, 0, crit, null, null, null, true);
        R.Ok(r0.Status == TargetStatus.Empty && r0.Error == null && r0.Ordered != null && r0.Ordered.Count == 0 && r0.PreCutCandidates == null && r0.RandomDraws == 0, "ta90.chosenNull.actingNull.empty", Code(r0));
        var r1 = RunResolve(a.Ctx, 0, crit, null, own6, null, true);
        R.Ok(r1.Status == TargetStatus.Empty && r1.Error == null && r1.Ordered.Count == 0, "ta90.chosenNull.actingLiveFriendlyMinion.stillEmptyNoFallback", Code(r1));
        var r2 = RunResolve(a.Ctx, 0, crit, null, hero0, null, true);
        R.Ok(r2.Status == TargetStatus.Empty && r2.Error == null && r2.Ordered.Count == 0, "ta90.chosenNull.actingFriendlyWarlord.stillEmptyNoFallback", Code(r2));
        var r3 = RunResolve(a.Ctx, 0, crit, null, foe6, null, true);
        R.Ok(r3.Status == TargetStatus.Empty && r3.Error == null && r3.Ordered.Count == 0, "ta90.chosenNull.actingEnemyMinion.stillEmptyNoFallback", Code(r3));
        var r4 = RunResolve(a.Ctx, 0, crit, null, null, own6, true);
        R.Ok(r4.Status == TargetStatus.Empty && r4.Error == null && r4.Ordered.Count == 0, "ta90.chosenNull.thisCardGiven.actingNull.stillEmpty", Code(r4));
        var r5 = RunResolve(a.Ctx, 0, crit, null, a.Own[7], own6, true);
        R.Ok(r5.Status == TargetStatus.Empty && r5.Error == null && r5.Ordered.Count == 0, "ta90.chosenNull.actingOtherAlly.thisCardAlly.stillEmpty", Code(r5));
        R.Ok(a.Ctx.RandomNumbersIndex == ri0, "ta90.nullFamily.zeroRng", "ri " + ri0 + "->" + a.Ctx.RandomNumbersIndex);

        // 正控：显式 chosen ⇒ 正常身份+常规筛；ActingCard 给谁都不影响（本档不消费 ActingCard 回落）
        var p0 = RunResolve(a.Ctx, 0, crit, own6, null, null, true);
        R.Ok(p0.Status == TargetStatus.Ok && Same(p0.Ordered, own6) && p0.Error == null, "ta90.chosenOwn6.actingNull.okSingletonChosen", Code(p0));
        var p1 = RunResolve(a.Ctx, 0, crit, own6, foe6, null, true);
        R.Ok(p1.Status == TargetStatus.Ok && Same(p1.Ordered, own6), "ta90.chosenOwn6.actingEnemy.ignoredStillChosen", Code(p1));
        var p2 = RunResolve(a.Ctx, 0, crit, own6, own7, null, true);
        R.Ok(p2.Status == TargetStatus.Ok && Same(p2.Ordered, own6), "ta90.chosenOwn6.actingOtherAlly.ignoredStillChosen", Code(p2));
        // 选中的候选不符筛选（要求载具，chosen 是兽）⇒ Empty；即便 ActingCard 是载具也不替换候选
        var critVeh = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, keywordFilter = 10 };
        var f0 = RunResolve(a.Ctx, 0, critVeh, own6, null, null, true);
        var f1 = RunResolve(a.Ctx, 0, critVeh, own6, own5, null, true);
        R.Ok(f0.Status == TargetStatus.Empty && f1.Status == TargetStatus.Empty, "ta90.chosenFilterFail.emptyEvenWhenActingCardMatchesFilter", Code(f0) + " | " + Code(f1));
        // 身份+筛选相符：chosen 换成载具 Own[5]，ActingCard 给别的 ⇒ Ok[Own[5]]
        var f2 = RunResolve(a.Ctx, 0, critVeh, own5, own6, null, true);
        R.Ok(f2.Status == TargetStatus.Ok && Same(f2.Ordered, own5), "ta90.chosenVehicleFilterMatch.okChosenEvenActingCardMismatches", Code(f2));
        // chosen 已死但仍在棋盘列表：原版 ta90 只判 targetCard!=null → 先入池 → 公共 Matches 无死活位（仅残骸位）⇒ 非残骸仍过 ⇒ Ok[dead]
        own6.Health = 0;
        R.Ok(!own6.IsAlive && ReferenceEquals(a.Ctx.Players[0].Board[6], own6) && !own6.IsRemnant, "ta90.fixture.own6DeadStillListedNonRemnant", stats(own6));
        var d0 = RunResolve(a.Ctx, 0, crit, own6, null, null, true);
        R.Ok(d0.Status == TargetStatus.Ok && Same(d0.Ordered, own6), "ta90.chosenDeadStillListed.okChosenSameAsOriginalNoAliveGate", Code(d0));
        var d1 = RunResolve(a.Ctx, 0, crit, null, own6, null, true);
        R.Ok(d1.Status == TargetStatus.Empty && d1.Ordered.Count == 0, "ta90.chosenNull.actingDeadAlly.stillEmptyNoFallback", Code(d1));
        R.Ok(a.Ctx.RandomNumbersIndex == ri0, "ta90.wholeSection.zeroRng", "ri " + ri0 + "->" + a.Ctx.RandomNumbersIndex);
    }
    static bool ownerAlive(UnitState u) { return u != null && u.IsAlive; }
    static string stats(UnitState u)
    {
        if (u == null) return "null";
        return u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0) + " seat=" + u.OwnerSeat;
    }

    // ── ② ta110 死亡锚点：仍在棋盘列表 ⇒ 原版照常取邻（顺序/过滤/残骸/边界/督军/裁剪/RNG 合同不变）──────────
    static void Ta110Dead(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdj(pool, SeedBase + 10);
        R.Ok(AdjReady(a), "ta110.fixture.boardReady", "");
        if (!AdjReady(a)) return;
        var crit = Crit110FriendlyMinions();
        UnitState anchor = a.Own[6], outer = a.Own[7], inner = a.Own[5];
        anchor.Health = 0;
        int ri0 = a.Ctx.RandomNumbersIndex;
        bool fixtureOk = !anchor.IsAlive && !anchor.IsRemnant && ReferenceEquals(a.Ctx.Players[0].Board[6], anchor) && outer.IsAlive && inner.IsAlive && outer.PlayOrder != inner.PlayOrder;
        R.Ok(fixtureOk, "ta110.fixture.deadAnchorStillInOwnBoardList.neighborsAlive.outerInf_innerVeh", "anchor{" + stats(anchor) + "} outer{" + stats(outer) + "} inner{" + stats(inner) + "}");

        // ★ 正例：死锚（IsAlive=false，仍在 board[6]）⇒ 原序 [外侧 Own[7], 内侧 Own[5]]
        var rDead = RunResolve(a.Ctx, 0, crit, anchor, null, null, true);
        R.Ok(rDead.Status == TargetStatus.Ok && rDead.Error == null && Same(rDead.Ordered, outer, inner) && rDead.RandomDraws == 0 && rDead.PreCutCandidates == null,
            "ta110.deadAnchorStillListed.okRawOrderOuter7ThenInner5.anchorExcluded", Code(rDead));
        R.Ok(a.Ctx.RandomNumbersIndex == ri0, "ta110.deadAnchorNoTrim.zeroRng", "ri " + ri0 + "->" + a.Ctx.RandomNumbersIndex);

        // 对照：同一局面锚点活着 ⇒ 同序同结果（死亡不改变邻接表）
        var b = BuildAdj(pool, SeedBase + 11);
        if (AdjReady(b))
        {
            int rb0 = b.Ctx.RandomNumbersIndex;
            var rAlive = RunResolve(b.Ctx, 0, crit, b.Own[6], null, null, true);
            R.Ok(rAlive.Status == TargetStatus.Ok && Same(rAlive.Ordered, b.Own[7], b.Own[5]) && b.Ctx.RandomNumbersIndex == rb0, "ta110.aliveAnchorControl.okSameOrderOuter7Inner5.asDeadAnchor", Code(rAlive));
        }
        else R.Ok(false, "ta110.aliveControl.fixture", "not ready");

        // 过滤保序：keywordFilter 步兵只留外侧 Own[7]；载具只留内侧 Own[5]（顺序不因淘汰前项而换位）；兽 ⇒ 空
        var critInf = Crit110FriendlyMinions(); critInf.keywordFilter = 5;
        var critVeh = Crit110FriendlyMinions(); critVeh.keywordFilter = 10;
        var critBeast = Crit110FriendlyMinions(); critBeast.keywordFilter = 35;
        var rInf = RunResolve(a.Ctx, 0, critInf, anchor, null, null, true);
        R.Ok(rInf.Status == TargetStatus.Ok && Same(rInf.Ordered, outer), "ta110.deadAnchor.keywordInfantry.keepsOuterSlot7Only", Code(rInf));
        var rVeh = RunResolve(a.Ctx, 0, critVeh, anchor, null, null, true);
        R.Ok(rVeh.Status == TargetStatus.Ok && Same(rVeh.Ordered, inner), "ta110.deadAnchor.keywordVehicle.keepsInnerSlot5Only", Code(rVeh));
        var rBeast = RunResolve(a.Ctx, 0, critBeast, anchor, null, null, true);
        R.Ok(rBeast.Status == TargetStatus.Empty && rBeast.Ordered.Count == 0 && rBeast.Error == null, "ta110.deadAnchor.keywordBeast.noneMatches.empty", Code(rBeast));
        R.Ok(a.Ctx.RandomNumbersIndex == ri0, "ta110.deadAnchorFiltered.zeroRng", "ri " + ri0 + "->" + a.Ctx.RandomNumbersIndex);

        // 残骸旗只管候选邻居：把内侧 Own[5] 标残骸 ⇒ includeRemnants=0 只剩 [Own[7]]；=1 两员原序 [Own[7], Own[5]]
        inner.IsRemnant = true;
        var rNoRem = RunResolve(a.Ctx, 0, Crit110FriendlyMinions(), anchor, null, null, true);
        R.Ok(rNoRem.Status == TargetStatus.Ok && Same(rNoRem.Ordered, outer), "ta110.deadAnchor.remnantNeighborExcludedWhenIncludeRemnants0", Code(rNoRem));
        var critRem = Crit110FriendlyMinions(); critRem.includeRemnants = 1;
        var rRem = RunResolve(a.Ctx, 0, critRem, anchor, null, null, true);
        R.Ok(rRem.Status == TargetStatus.Ok && Same(rRem.Ordered, outer, inner), "ta110.deadAnchor.remnantNeighborIncludedWhenIncludeRemnants1.rawOrderKept", Code(rRem));
        inner.IsRemnant = false;

        // 边界 · 内侧贴督军格 slot3 死锚：原序 [外侧 Own[2], 己方督军 Own[4]]；includeHero=0 ⇒ 只 [Own[2]]
        var c2 = BuildAdj(pool, SeedBase + 12);
        if (AdjReady(c2))
        {
            c2.Own[3].Health = 0;
            var critHero = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0 };
            var rHero = RunResolve(c2.Ctx, 0, critHero, c2.Own[3], null, null, true);
            R.Ok(rHero.Status == TargetStatus.Ok && Same(rHero.Ordered, c2.Own[2], c2.Own[4]) && !c2.Own[3].IsAlive, "ta110.deadAnchor.innerSlot3.withIncludeHero1.outerSlot2ThenWarlordSlot4", Code(rHero));
            var rNoHero = RunResolve(c2.Ctx, 0, Crit110FriendlyMinions(), c2.Own[3], null, null, true);
            R.Ok(rNoHero.Status == TargetStatus.Ok && Same(rNoHero.Ordered, c2.Own[2]), "ta110.deadAnchor.innerSlot3.includeHero0.dropsWarlordKeepsOuterSlot2", Code(rNoHero));
        }
        else R.Ok(false, "ta110.innerSlot3.fixture", "not ready");

        // 边界 · 最外侧 slot0 死锚：仅内侧 Own[1] 一个邻居（越界外侧无候选）
        var c3 = BuildAdj(pool, SeedBase + 13);
        if (AdjReady(c3))
        {
            c3.Own[0].Health = 0;
            var critHero = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0 };
            var rOnly = RunResolve(c3.Ctx, 0, critHero, c3.Own[0], null, null, true);
            R.Ok(rOnly.Status == TargetStatus.Ok && Same(rOnly.Ordered, c3.Own[1]), "ta110.deadAnchor.outermostSlot0.onlyInnerSlot1Neighbor", Code(rOnly));
        }
        else R.Ok(false, "ta110.outerSlot0.fixture", "not ready");

        // 边界 · 已死督军作锚（仍在 board[4]）：MinionManager 按 GetHero(side) 相等 ⇒ 左右两翼贴督军位 [Own[3], Own[5]]
        var c4 = BuildAdj(pool, SeedBase + 14);
        if (AdjReady(c4))
        {
            c4.Own[4].Health = 0;
            var rWl = RunResolve(c4.Ctx, 0, Crit110FriendlyMinions(), c4.Own[4], null, null, true);
            R.Ok(!c4.Own[4].IsAlive && rWl.Status == TargetStatus.Ok && Same(rWl.Ordered, c4.Own[3], c4.Own[5]), "ta110.deadWarlordAnchorStillOnBoard.leftInnerSlot3ThenRightInnerSlot5", Code(rWl) + " hero{" + stats(c4.Own[4]) + "}");
        }
        else R.Ok(false, "ta110.warlord.fixture", "not ready");

        // 负例 · 锚点已从棋盘列表移除（离场/进墓地后）：即便对象仍在、OwnerSeat 可回落，AdjacentUnits 按引用定位不到 ⇒ Empty
        var c5 = BuildAdj(pool, SeedBase + 15);
        if (AdjReady(c5))
        {
            var gone = c5.Own[6]; gone.Health = 0; c5.Ctx.Players[0].Board[6] = null;
            int ri5 = c5.Ctx.RandomNumbersIndex;
            var rGone = RunResolve(c5.Ctx, 0, Crit110FriendlyMinions(), gone, null, null, true);
            R.Ok(rGone.Status == TargetStatus.Empty && rGone.Error == null && rGone.Ordered.Count == 0 && rGone.RandomDraws == 0 && c5.Ctx.RandomNumbersIndex == ri5,
                "ta110.anchorRemovedFromBoardList.empty", Code(rGone) + " seat=" + gone.OwnerSeat);
            // 同一局里还活着的邻居不受影响：改以 Own[5] 为锚（alive）→ 它仍取邻 [Own[6]?已移出 ⇒ 无外侧, 内侧 Own[4] 督军? includeHero0 过滤] ⇒ Empty 但要证明定位来自列表而非缓存
            var rOther = RunResolve(c5.Ctx, 0, Crit110FriendlyMinions(), c5.Own[3], null, null, true);
            R.Ok(rOther.Status == TargetStatus.Ok && Same(rOther.Ordered, c5.Own[2]), "ta110.anchorRemoved.otherAnchorSlot3StillResolvesOuterSlot2Only", Code(rOther));
            // 从未上棋盘的离场对象（OwnerSeat=-1）与带 OwnerSeat 但不在列表的对象 ⇒ 都 Empty
            var offA = new UnitState(c5.Ctx.NewInstance(Troop("B536_OFF_NOBODY", 2, 3, 1)), false);
            var offB = new UnitState(c5.Ctx.NewInstance(Troop("B536_OFF_SEAT0", 2, 3, 1)), false); offB.SetOwnerSeat(0);
            var rOffA = RunResolve(c5.Ctx, 0, Crit110FriendlyMinions(), offA, null, null, true);
            var rOffB = RunResolve(c5.Ctx, 0, Crit110FriendlyMinions(), offB, null, null, true);
            R.Ok(rOffA.Status == TargetStatus.Empty && rOffB.Status == TargetStatus.Empty && rOffA.Ordered.Count == 0 && rOffB.Ordered.Count == 0 && c5.Ctx.RandomNumbersIndex == ri5,
                "ta110.anchorNeverOnBoard.emptyEvenWithOwnerSeatFallback", Code(rOffA) + " | " + Code(rOffB) + " seatA=" + offA.OwnerSeat + " seatB=" + offB.OwnerSeat);
        }
        else R.Ok(false, "ta110.removed.fixture", "not ready");

        // 负例 · chosen=null：即便 ActingCard=活锚/ThisCard=活锚/CommitRandom=true 带 cap ⇒ Empty 零 RNG（不回落 actingCard，也不进随机裁剪）
        var c6 = BuildAdj(pool, SeedBase + 16);
        if (AdjReady(c6))
        {
            int ri6 = c6.Ctx.RandomNumbersIndex;
            var critCap = Crit110FriendlyMinions(); critCap.maxTargets = 1; critCap.targetSelectMethod = 0;
            var n0 = RunResolve(c6.Ctx, 0, crit, null, null, null, true);
            var n1 = RunResolve(c6.Ctx, 0, crit, null, c6.Own[6], null, true);
            var n2 = RunResolve(c6.Ctx, 0, critCap, null, c6.Own[6], null, true);
            var n3 = RunResolve(c6.Ctx, 0, critCap, null, null, c6.Own[6], true);
            var n4 = RunResolve(c6.Ctx, 0, critCap, null, c6.Own[6], c6.Own[6], false);
            R.Ok(n0.Status == TargetStatus.Empty && n1.Status == TargetStatus.Empty && n4.Status == TargetStatus.Empty, "ta110.chosenNull.actingLiveAnchor.stillEmpty.notNeedsRandomCommit", Code(n1) + " | " + Code(n4));
            R.Ok(n2.Status == TargetStatus.Empty && n2.RandomDraws == 0 && n2.PreCutCandidates == null && n3.Status == TargetStatus.Empty, "ta110.chosenNull.withCap1CommitRandom.actingOrThisGiven.emptyZeroDrawsNoPreCut", Code(n2) + " | " + Code(n3));
            R.Ok(c6.Ctx.RandomNumbersIndex == ri6, "ta110.chosenNullFamily.zeroRng", "ri " + ri6 + "->" + c6.Ctx.RandomNumbersIndex);
        }
        else R.Ok(false, "ta110.null.fixture", "not ready");

        // ── 随机裁剪（method 0/4 无放回 k）在死锚上照常工作：Cursor/PreCut/RandomDraws 合同与活锚相同 ──
        int seed0 = FindSeedParity(pool, 0, SeedBase + 20), seed1 = FindSeedParity(pool, 1, SeedBase + 30);
        R.Ok(seed0 >= 0 && seed1 >= 0, "ta110.random.fixtureParitySeeds", "seed0=" + seed0 + " seed1=" + seed1);
        if (seed0 >= 0)
        {
            var d0 = BuildAdj(pool, seed0); d0.Own[6].Health = 0;
            int ri = d0.Ctx.RandomNumbersIndex; UnitState picked = d0.Ctx.RandomNumbers[ri % d0.Ctx.RandomNumbers.Length] % 2 == 0 ? d0.Own[7] : d0.Own[5];
            var critCap = Crit110FriendlyMinions(); critCap.maxTargets = 1; critCap.targetSelectMethod = 0;
            var pv = RunResolve(d0.Ctx, 0, critCap, d0.Own[6], null, null, false);
            R.Ok(pv.Status == TargetStatus.NeedsRandomCommit && pv.Error == null && pv.RandomDraws == 0 && pv.Ordered != null && pv.Ordered.Count == 0 && Same(pv.PreCutCandidates, d0.Own[7], d0.Own[5]) && d0.Ctx.RandomNumbersIndex == ri,
                "ta110.deadAnchor.random.m0.preview.needsCommitPreCutRawOrderZeroRng", Code(pv));
            var cm = RunResolve(d0.Ctx, 0, critCap, d0.Own[6], null, null, true);
            R.Ok(cm.Status == TargetStatus.Ok && cm.Error == null && cm.RandomDraws == 1 && Same(cm.Ordered, picked) && d0.Ctx.RandomNumbersIndex == ri + 1 && !HasRef(cm.Ordered, d0.Own[6]),
                "ta110.deadAnchor.random.m0.commit.drawsPrewarmedIdx" + (seed0 >= 0 ? (ReferenceEquals(picked, d0.Own[7]) ? "0_outer7" : "1_inner5") : "") + ".cursorPlus1.anchorNeverInPool", Code(cm) + " picked=" + picked.Name + " ri " + ri + "->" + d0.Ctx.RandomNumbersIndex);
        }
        if (seed1 >= 0)
        {
            var d1 = BuildAdj(pool, seed1); d1.Own[6].Health = 0;
            int ri = d1.Ctx.RandomNumbersIndex; int parity = d1.Ctx.RandomNumbers[ri % d1.Ctx.RandomNumbers.Length] % 2; UnitState picked = parity == 0 ? d1.Own[7] : d1.Own[5];
            var critCap = Crit110FriendlyMinions(); critCap.maxTargets = 1; critCap.targetSelectMethod = 4;
            var cm = RunResolve(d1.Ctx, 0, critCap, d1.Own[6], null, null, true);
            R.Ok(cm.Status == TargetStatus.Ok && Same(cm.Ordered, picked) && cm.RandomDraws == 1 && d1.Ctx.RandomNumbersIndex == ri + 1 && !HasRef(cm.Ordered, d1.Own[6]),
                "ta110.deadAnchor.random.m4.commit.otherParityDrawsPrewarmedIdx" + parity + ".cursorPlus1", Code(cm) + " picked=" + picked.Name + " ri " + ri + "->" + d1.Ctx.RandomNumbersIndex);
        }
        // cap == pool.Count（2）不触发裁剪：零 RNG、原序两员、draws=0
        {
            var d2 = BuildAdj(pool, SeedBase + 40); d2.Own[6].Health = 0;
            int ri = d2.Ctx.RandomNumbersIndex;
            var critCap2 = Crit110FriendlyMinions(); critCap2.maxTargets = 2; critCap2.targetSelectMethod = 0;
            var r2 = RunResolve(d2.Ctx, 0, critCap2, d2.Own[6], null, null, true);
            R.Ok(r2.Status == TargetStatus.Ok && Same(r2.Ordered, d2.Own[7], d2.Own[5]) && r2.RandomDraws == 0 && d2.Ctx.RandomNumbersIndex == ri, "ta110.deadAnchor.capEqualsPool2.noTrimZeroRng.rawOrderKept", Code(r2));
        }
        // ── 确定性裁剪 method 1/6/7：稳定排序/取表头零 RNG，死锚照常 ──
        {
            var d3 = BuildAdj(pool, SeedBase + 41); d3.Own[6].Health = 0;
            int ri = d3.Ctx.RandomNumbersIndex;
            var c7 = Crit110FriendlyMinions(); c7.maxTargets = 1; c7.targetSelectMethod = 7;
            var r7 = RunResolve(d3.Ctx, 0, c7, d3.Own[6], null, null, true);
            R.Ok(r7.Status == TargetStatus.Ok && Same(r7.Ordered, d3.Own[7]) && r7.RandomDraws == 0, "ta110.deadAnchor.trim.method7.firstAdded.keepsOuterSlot7FirstListed", Code(r7));
            var c6m = Crit110FriendlyMinions(); c6m.maxTargets = 1; c6m.targetSelectMethod = 6;
            var r6 = RunResolve(d3.Ctx, 0, c6m, d3.Own[6], null, null, true);
            R.Ok(r6.Status == TargetStatus.Ok && Same(r6.Ordered, d3.Own[5]) && r6.RandomDraws == 0 && d3.Own[5].CurrentIntrinsicHealth < d3.Own[7].CurrentIntrinsicHealth,
                "ta110.deadAnchor.trim.method6.lowestHealth.keepsInnerSlot5_hp9BelowOuterSlot7_hp11", Code(r6) + " hp5=" + d3.Own[5].CurrentIntrinsicHealth + " hp7=" + d3.Own[7].CurrentIntrinsicHealth);
            var c1m = Crit110FriendlyMinions(); c1m.maxTargets = 1; c1m.targetSelectMethod = 1;
            var r1m = RunResolve(d3.Ctx, 0, c1m, d3.Own[6], null, null, true);
            R.Ok(r1m.Status == TargetStatus.Ok && Same(r1m.Ordered, d3.Own[7]) && r1m.RandomDraws == 0, "ta110.deadAnchor.trim.method1.highestAttack.keepsOuterSlot7_atk8OverInnerSlot5_atk6", Code(r1m) + " atk7=" + d3.Own[7].CurrentMeleeAttack + " atk5=" + d3.Own[5].CurrentMeleeAttack);
            R.Ok(d3.Ctx.RandomNumbersIndex == ri, "ta110.deadAnchor.deterministicTrims.zeroRng", "ri " + ri + "->" + d3.Ctx.RandomNumbersIndex);
        }
    }

    // ── 其它 ta 对照：都不因 ActingCard/Chosen 的互填而改变语义 ───────────────────────────────────────
    static void Controls(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdj(pool, SeedBase + 50);
        R.Ok(AdjReady(a), "controls.fixture", "");
        if (!AdjReady(a)) return;
        var ctx = a.Ctx; UnitState own6 = a.Own[6], own7 = a.Own[7], foe6 = a.Foe[6], hero0 = a.Own[4], hero1 = a.Foe[4]; int ri0 = ctx.RandomNumbersIndex;

        // ta30 / ta220：chosen null ⇒ Empty（即便 ActingCard/ThisCard 给了活单位）；chosen 非空 ⇒ 直返 [chosen] 不看 ActingCard
        var c30 = Crit(30);
        var t30n = RunResolve(ctx, 0, c30, null, own6, own6, true);
        R.Ok(t30n.Status == TargetStatus.Empty && t30n.Ordered.Count == 0 && t30n.Error == null, "ctrl.ta30.chosenNull.actingAndThisLive.stillEmpty", Code(t30n));
        var t30ok = RunResolve(ctx, 0, c30, own6, foe6, null, true);
        R.Ok(t30ok.Status == TargetStatus.Ok && Same(t30ok.Ordered, own6) && t30ok.RandomDraws == 0, "ctrl.ta30.chosenOwn6.actingEnemy.directSingletonChosen", Code(t30ok));
        var c220 = Crit(220);
        var t220n = RunResolve(ctx, 0, c220, null, own6, own6, true);
        R.Ok(t220n.Status == TargetStatus.Empty && t220n.Ordered.Count == 0, "ctrl.ta220.chosenNull.actingAndThisLive.stillEmpty", Code(t220n));
        var t220ok = RunResolve(ctx, 0, c220, own7, foe6, null, true);
        R.Ok(t220ok.Status == TargetStatus.Ok && Same(t220ok.Ordered, own7) && t220ok.RandomDraws == 0, "ctrl.ta220.chosenOwn7.actingEnemy.directSingletonChosen", Code(t220ok));

        // ta20：只看 ThisCard；不给 ThisCard 不给 Chosen/Acting 兜底
        var c20 = Crit(20);
        var t20ok = RunResolve(ctx, 0, c20, null, foe6, own6, true);
        R.Ok(t20ok.Status == TargetStatus.Ok && Same(t20ok.Ordered, own6), "ctrl.ta20.thisCardOwn6.chosenNull.actingEnemy.returnsThisCard", Code(t20ok));
        var t20bad = RunResolve(ctx, 0, c20, own6, own6, null, true);
        R.Ok(t20bad.Status == TargetStatus.InvalidRequest && t20bad.Error == "ta20_requires_this_card", "ctrl.ta20.thisCardNull.chosenAndActingLive.invalidRequestNoFallback", Code(t20bad));

        // ta120：只认 ActingCard 的座位（死活/Chosen/ThisCard 都不影响）；不给 ActingCard 不拿 Chosen/ThisCard 顶
        var c120 = Crit(120);
        var t120a = RunResolve(ctx, 0, c120, null, own6, null, true);
        R.Ok(t120a.Status == TargetStatus.Ok && Same(t120a.Ordered, hero0) && t120a.RandomDraws == 0, "ctrl.ta120.actingOwn6.chosenNull.ownWarlordSingleton", Code(t120a));
        var t120b = RunResolve(ctx, 0, c120, own6, foe6, own6, true);
        R.Ok(t120b.Status == TargetStatus.Ok && Same(t120b.Ordered, hero1), "ctrl.ta120.actingEnemy6.chosenOwn.thisOwn.enemyWarlordSingletonActingSideWins", Code(t120b));
        var t120c = RunResolve(ctx, 0, c120, own6, null, own6, true);
        R.Ok(t120c.Status == TargetStatus.InvalidRequest && t120c.Error == "ta120_requires_acting_card", "ctrl.ta120.actingNull.chosenAndThisLive.invalidRequestNoFallback", Code(t120c));
        foe6.Health = 0;
        var t120d = RunResolve(ctx, 0, c120, own6, foe6, null, true);
        R.Ok(t120d.Status == TargetStatus.Ok && Same(t120d.Ordered, hero1), "ctrl.ta120.actingEnemy6DeadStillListed.stillEnemyWarlordSeatOnly", Code(t120d) + " acting{" + stats(foe6) + "}");

        // ta10：自动全池与 ActingCard/Chosen 无关；池只收存活（死 Own[6] 不入池 —— 此时 foe6 已死、再把己方 Own[6] 也置死）
        own6.Health = 0;
        var c10 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, enemyUnits = 0, includeHero = 0, includeMinions = 1, includeRemnants = 0 };
        var t10 = RunResolve(ctx, 0, c10, null, foe6, own6, true);
        UnitState[] ownAlive = { a.Own[0], a.Own[1], a.Own[2], a.Own[3], a.Own[5], a.Own[7], a.Own[8] }; // Own[6] 已死；不含督军；PlayOrder 升序
        R.Ok(t10.Status == TargetStatus.Ok && Same(t10.Ordered, ownAlive) && !HasRef(t10.Ordered, own6) && !HasRef(t10.Ordered, a.Own[4]),
            "ctrl.ta10.friendlyAliveMinionsOnly.actingEnemyAndChosenIgnored.deadOwn6NotInPool", Code(t10));
        var t10b = RunResolve(ctx, 0, c10, own7, null, null, true);
        R.Ok(t10b.Status == TargetStatus.Ok && Same(t10b.Ordered, ownAlive), "ctrl.ta10.chosenGiven.actingNull.samePoolAsNullChosen", Code(t10b));

        // ta240：最低生命单例与 ActingCard/Chosen 无关（两请求同引用）
        var c240 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 240, friendlyUnits = 1, enemyUnits = 0 };
        var t240a = RunResolve(ctx, 0, c240, null, null, null, true);
        var t240b = RunResolve(ctx, 0, c240, own6, foe6, own6, true);
        R.Ok(t240a.Status == TargetStatus.Ok && t240a.Ordered.Count == 1 && t240b.Status == TargetStatus.Ok && t240b.Ordered.Count == 1 && ReferenceEquals(t240a.Ordered[0], t240b.Ordered[0]),
            "ctrl.ta240.lowestHealth.actingAndChosenGiven.sameSingleton", Code(t240a) + " vs " + Code(t240b));

        // ta180：原版唯一回落档，但本合同仍未开放（RawCard 池非 UnitState 收件人）⇒ 给不给 ActingCard/Chosen 都保持旧 Unsupported 码，不偷偷实现半成品
        var c180 = Crit(180);
        var t180a = RunResolve(ctx, 0, c180, null, own6, null, true);
        var t180b = RunResolve(ctx, 0, c180, own6, own6, own6, true);
        R.Ok(t180a.Status == TargetStatus.Unsupported && t180a.Error == "ta_not_opened_p0:180" && t180b.Status == TargetStatus.Unsupported && t180b.Error == "ta_not_opened_p0:180",
            "ctrl.ta180.choiceResolutionFallbackScopeNotOpened.actingGivenOrNull.sameUnsupportedCode", Code(t180a) + " | " + Code(t180b));
        R.Ok(ctx.RandomNumbersIndex == ri0, "controls.wholeSection.zeroRng", "ri " + ri0 + "->" + ctx.RandomNumbersIndex);
    }

    // ── 适配器：RowComposer LineB ta90/ta110 默认 BuildRequest→Resolve 真调（反射内部类型）──────────────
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
    sealed class ARes { public TargetStatus Status; public List<UnitState> Targets; public string Error, Detail; public int RandomDraws; public UnitTargetRequest Request; }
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
        var req = (UnitTargetRequest)bm.Invoke(adapter, new object[] { rc });
        object o = rm.Invoke(adapter, new object[] { rc });
        var res = new ARes { Request = req };
        res.Status = (TargetStatus)FieldGet(o, "Status");
        res.Targets = (List<UnitState>)FieldGet(o, "Targets");
        res.Error = (string)FieldGet(o, "Error");
        res.Detail = (string)FieldGet(o, "Detail");
        res.RandomDraws = (int)FieldGet(o, "RandomDraws");
        return res;
    }
    static string ACode(ARes r)
    {
        if (r == null) return "null";
        return "status=" + r.Status + " error=" + (r.Error ?? "null") + " draws=" + r.RandomDraws + " n=" + (r.Targets == null ? -1 : r.Targets.Count) + " targets=" + Names(r.Targets);
    }
    static void Adapters(OwnerAssertReporter R, List<CardDef> pool)
    {
        const string Ta90A = "LineBTa90TargetIfMeetsCriteriaAdapter";
        const string Ta110A = "LineBTa110AdjacentToChosenAdapter";
        R.Ok(Nested(Ta90A) != null && Nested(Ta110A) != null && Nested("AtomRowTargetResolveContext") != null && Nested("AtomRowComposerRowPlan") != null && Nested("AtomUnitTargetAdapterBase") != null,
            "adapter.reflectionTypes.present", "");
        var rcType = Nested("AtomRowTargetResolveContext");
        R.Ok(rcType != null && rcType.GetField("ActingCard", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) == null && rcType.GetField("ThisCard", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) == null,
            "adapter.runtimeContext.hasNoActingOrThisInput.onlyChosen", "RowComposer Row context = Ctx/Owner/Card/Plan/Step/Chosen/Binding/Role/CommitRandom/Resolved");

        // ── ta90 适配器 ──
        var a = BuildAdj(pool, SeedBase + 60);
        if (AdjReady(a))
        {
            var crit90 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0 };
            var rNull = CallAdapter(Ta90A, a.Ctx, 0, null, crit90, true);
            R.Ok(rNull.Request != null && rNull.Request.ActingCard == null && rNull.Request.ThisCard == null && ReferenceEquals(rNull.Request.Chosen, null) && rNull.Request.CommitRandom == true, "adapter.ta90.buildRequest.defaultSlots.actingNull_thisNull_chosenNull_commitTrue", "");
            R.Ok(rNull.Status == TargetStatus.Empty && rNull.Targets != null && rNull.Targets.Count == 0 && rNull.Error == null, "adapter.ta90.chosenNull.empty.noActingFallbackInAdapterEither", ACode(rNull));
            var rAlive = CallAdapter(Ta90A, a.Ctx, 0, a.Own[6], crit90, true);
            R.Ok(rAlive.Status == TargetStatus.Ok && Same(rAlive.Targets, a.Own[6]) && rAlive.RandomDraws == 0, "adapter.ta90.chosenOwn6Alive.okSingletonChosen", ACode(rAlive));
            a.Own[6].Health = 0;
            var rDead = CallAdapter(Ta90A, a.Ctx, 0, a.Own[6], crit90, true);
            R.Ok(rDead.Status == TargetStatus.Ok && Same(rDead.Targets, a.Own[6]), "adapter.ta90.chosenOwn6DeadStillListed.okSingletonChosenUnchanged", ACode(rDead));
            var rDeadNull = CallAdapter(Ta90A, a.Ctx, 0, null, crit90, true);
            R.Ok(rDeadNull.Status == TargetStatus.Empty && rDeadNull.Targets.Count == 0, "adapter.ta90.chosenNullEvenWithDeadAllyOnBoard.empty", ACode(rDeadNull));
        }
        else R.Ok(false, "adapter.ta90.fixture", "not ready");

        // ── ta110 适配器 ──
        var b = BuildAdj(pool, SeedBase + 61);
        if (AdjReady(b))
        {
            var crit = Crit110FriendlyMinions();
            int ri0 = b.Ctx.RandomNumbersIndex;
            var rNull = CallAdapter(Ta110A, b.Ctx, 0, null, crit, true);
            R.Ok(rNull.Request != null && rNull.Request.ActingCard == null && rNull.Request.ThisCard == null && rNull.Request.Chosen == null && rNull.Request.CommitRandom == true, "adapter.ta110.buildRequest.defaultSlots.actingNull_thisNull_chosenNull_commitTrue", "");
            R.Ok(rNull.Status == TargetStatus.Empty && rNull.Targets.Count == 0 && rNull.Error == null, "adapter.ta110.chosenNull.empty", ACode(rNull));
            b.Own[6].Health = 0;
            var rDead = CallAdapter(Ta110A, b.Ctx, 0, b.Own[6], crit, true);
            R.Ok(rDead.Status == TargetStatus.Ok && Same(rDead.Targets, b.Own[7], b.Own[5]) && rDead.RandomDraws == 0 && rDead.Error == null, "adapter.ta110.chosenDeadStillListed.okRawOrderOuter7Inner5", ACode(rDead));
            var critInf = Crit110FriendlyMinions(); critInf.keywordFilter = 5;
            var rInf = CallAdapter(Ta110A, b.Ctx, 0, b.Own[6], critInf, true);
            R.Ok(rInf.Status == TargetStatus.Ok && Same(rInf.Targets, b.Own[7]) && rInf.RandomDraws == 0, "adapter.ta110.deadAnchor.keywordInfantry.keepsOuterSlot7Only", ACode(rInf));
            R.Ok(b.Ctx.RandomNumbersIndex == ri0, "adapter.ta110.filteredCases.zeroRng", "ri " + ri0 + "->" + b.Ctx.RandomNumbersIndex);

            // 随机裁剪经适配器：CommitRandom=false ⇒ NeedsRandomCommit（零 RNG，Targets 空，Accepts 默认拒收）；true ⇒ Ok 抽 1、游标 +1
            var c = BuildAdj(pool, SeedBase + 62); c.Own[6].Health = 0;
            int ri = c.Ctx.RandomNumbersIndex; UnitState picked = c.Ctx.RandomNumbers[ri % c.Ctx.RandomNumbers.Length] % 2 == 0 ? c.Own[7] : c.Own[5];
            var critCap = Crit110FriendlyMinions(); critCap.maxTargets = 1; critCap.targetSelectMethod = 0;
            var pv = CallAdapter(Ta110A, c.Ctx, 0, c.Own[6], critCap, false);
            R.Ok(pv.Status == TargetStatus.NeedsRandomCommit && pv.Targets.Count == 0 && pv.RandomDraws == 0 && c.Ctx.RandomNumbersIndex == ri && pv.Request.CommitRandom == false, "adapter.ta110.deadAnchor.random.previewCommitFalse.needsCommitZeroRngTargetsEmpty", ACode(pv));
            var cm = CallAdapter(Ta110A, c.Ctx, 0, c.Own[6], critCap, true);
            R.Ok(cm.Status == TargetStatus.Ok && Same(cm.Targets, picked) && cm.RandomDraws == 1 && c.Ctx.RandomNumbersIndex == ri + 1 && cm.Request.CommitRandom == true, "adapter.ta110.deadAnchor.random.commitTrue.okPrewarmedPick1.cursorPlus1", ACode(cm) + " picked=" + picked.Name);
        }
        else R.Ok(false, "adapter.ta110.fixture", "not ready");
    }

    // ── 真卡真 lane：AM74（v4 原子 lane ca30 buffOthers）ta110 行遇已死锚点 ⇒ 原版照取邻 ⇒ 两邻各 +2 远程 ──
    static void RealAm74(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var am74 = Get(pool, "AM74");
        R.Ok(am74 != null, "real.AM74.cardInPool", "");
        if (am74 == null) return;
        var ctx = Ctx(pool, SeedBase + 70);
        var farAlly = Place(ctx, 0, 0, Troop("B536_AM_FAR", 2, 4, 1)); var adjInner = Place(ctx, 0, 5, Troop("B536_AM_ADJ_INNER", 3, 5, 1));
        var dead = Place(ctx, 0, 6, Troop("B536_AM_DEAD_CHOSEN", 4, 4, 2)); var adjOuter = Place(ctx, 0, 7, Troop("B536_AM_ADJ_OUTER", 1, 3, 0));
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord; var enemy = Place(ctx, 1, 0, Troop("B536_AM_ENEMY", 2, 4, 1));
        if (farAlly == null || adjInner == null || dead == null || adjOuter == null || hero0 == null || hero1 == null || enemy == null) { R.Ok(false, "real.AM74.fixture", "place failed"); return; }
        dead.Health = 0;
        R.Ok(!dead.IsAlive && ReferenceEquals(ctx.Players[0].Board[6], dead), "real.AM74.fixture.deadAnchorStillListed", stats(dead));
        string sDead = stats(dead), sFar = stats(farAlly), sEnemy = stats(enemy), sH0 = stats(hero0), sH1 = stats(hero1);
        int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        int fired = -1;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, am74, dead, out fired);
        R.Ok(claimed && fired == 2, "real.AM74.deadAnchor.claimed.fired2(twoAdjacentBuffs).notFired0", "claimed=" + claimed + " fired=" + fired + " " + V4Counters());
        R.Ok(adjOuter.RangedAttack == 2 && adjInner.RangedAttack == 3 && adjInner.Attack == 3 && adjOuter.Attack == 1,
            "real.AM74.deadAnchor.adjacentOuterSlot7_Ranged0to2_and_innerSlot5_Ranged1to3", "outer.rng=" + adjOuter.RangedAttack + " inner.rng=" + adjInner.RangedAttack + " outer{" + stats(adjOuter) + "} inner{" + stats(adjInner) + "}");
        R.Ok(stats(dead) == sDead && dead.RangedAttack == 2 && dead.Health == 0 && stats(farAlly) == sFar && stats(enemy) == sEnemy && stats(hero0) == sH0 && stats(hero1) == sH1,
            "real.AM74.deadAnchor.anchorDeadUntouched.farAllyEnemyHeroesUntouched", "dead{" + stats(dead) + "} far{" + stats(farAlly) + "}");
        R.Ok(RuleCore.StructuredAtomExecutionsForTest == 1 && RuleCore.StructuredAtomStepsForTest == 2 && RuleCore.StructuredAtomBuffedForTest == 2 && RuleCore.StructuredAtomDeclinedForTest == 0 && RuleCore.StructuredAtomAppliedForTest == 0 && RuleCore.StructuredAtomStunnedForTest == 0 && RuleCore.StructuredAtomDriftRejectsForTest == 0,
            "real.AM74.deadAnchor.counters.exec1.steps2.buffed2.declined0.drift0.sameAsOriginalV4BeforeContractNarrowing", V4Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "real.AM74.deadAnchor.zeroRng", "ri " + ri0 + "->" + ctx.RandomNumbersIndex);
        // 日志顺序 = 邻表原序：先外侧 slot7 后内侧 slot5；行日志写「生效 2/2 个目标」，锚点不在 ta110 目标里
        int i1 = -1; for (int i = ev0; i < ctx.Events.Count; i++) { string l = ctx.Events[i] ?? ""; if (l.IndexOf("AM74·step1", StringComparison.Ordinal) >= 0) { i1 = i; break; } }
        string L1 = i1 >= 0 ? ctx.Events[i1] : "";
        int iOuter = L1.IndexOf("B536_AM_ADJ_OUTER(slot=7)", StringComparison.Ordinal), iInner = L1.IndexOf("B536_AM_ADJ_INNER(slot=5)", StringComparison.Ordinal);
        R.Ok(i1 >= 0 && iOuter >= 0 && iInner > iOuter && L1.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B536_AM_DEAD_CHOSEN", StringComparison.Ordinal) < 0 && L1.IndexOf("B536_AM_FAR", StringComparison.Ordinal) < 0,
            "real.AM74.deadAnchor.log.step1.listsOuter7ThenInner5.target2of2.anchorAndFarAbsent", i1 >= 0 ? L1 : "(no step1 log)");
        ResetMine();
    }

    // ── 合成 truth（只改内存 DTO + 运行期 CountSetSpec，finally 还原）：TL43 改 row0 ta90 Heal3 / row1 ta110 AddStats melee+2 EOT ──
    static CardAbilitiesTruth.CardDto _tl43Tc;
    static CardAbilitiesTruth.CriteriaDto _tl43C0, _tl43C1;
    static CardDef.CountSetSpec _tl43R0, _tl43R1;
    static bool _tl43Captured;
    static void CaptureTl43(List<CardDef> pool)
    {
        if (_tl43Captured) return;
        var card = Get(pool, "TL43"); _tl43Tc = CardAbilitiesTruth.Find("TL43");
        if (card == null || _tl43Tc == null || _tl43Tc.abilities == null || _tl43Tc.abilities[0].logic == null || _tl43Tc.abilities[0].logic.Length < 2) return;
        _tl43C0 = _tl43Tc.abilities[0].logic[0].targetCriteria; _tl43C1 = _tl43Tc.abilities[0].logic[1].targetCriteria;
        _tl43R0 = card.AbilityTargetCriteriaAt(0, 0); _tl43R1 = card.AbilityTargetCriteriaAt(0, 1);
        _tl43Captured = _tl43C0 != null && _tl43C1 != null && _tl43R0 != null && _tl43R1 != null;
    }
    static void SetTl43(bool enabled, int maxTargets, int method, int keywordFilter, int includeHero)
    {
        if (!_tl43Captured) return;
        int ta0 = enabled ? 90 : 30, ta1 = enabled ? 110 : 30, f1 = enabled ? 1 : 0, m1 = enabled ? 1 : 0, h1 = enabled ? includeHero : 0, kw1 = enabled ? keywordFilter : 0, mt1 = enabled ? maxTargets : 0, me1 = enabled ? method : 0;
        _tl43C0.targetsAffected = ta0; _tl43C0.friendlyUnits = enabled ? 1 : 0; _tl43C0.enemyUnits = 0; _tl43C0.includeMinions = enabled ? 1 : 0; _tl43C0.includeHero = 0; _tl43C0.includeRemnants = 0; _tl43C0.keywordFilter = 0; _tl43C0.maxTargets = 0; _tl43C0.targetSelectMethod = 0;
        _tl43R0.TargetsAffected = ta0; _tl43R0.FriendlyUnits = enabled ? 1 : 0; _tl43R0.EnemyUnits = 0; _tl43R0.IncludeMinions = enabled ? 1 : 0; _tl43R0.IncludeHero = 0; _tl43R0.IncludeRemnants = 0; _tl43R0.KeywordFilter = 0; _tl43R0.MaxTargets = 0; _tl43R0.TargetSelectMethod = 0;
        _tl43C1.targetsAffected = ta1; _tl43C1.friendlyUnits = f1; _tl43C1.enemyUnits = 0; _tl43C1.includeMinions = m1; _tl43C1.includeHero = h1; _tl43C1.includeRemnants = 0; _tl43C1.keywordFilter = kw1; _tl43C1.maxTargets = mt1; _tl43C1.targetSelectMethod = me1;
        _tl43R1.TargetsAffected = ta1; _tl43R1.FriendlyUnits = f1; _tl43R1.EnemyUnits = 0; _tl43R1.IncludeMinions = m1; _tl43R1.IncludeHero = h1; _tl43R1.IncludeRemnants = 0; _tl43R1.KeywordFilter = kw1; _tl43R1.MaxTargets = mt1; _tl43R1.TargetSelectMethod = me1;
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    static int TraitCount(UnitState u) { return u != null && u.TraitEffects != null ? u.TraitEffects.Count : -1; }
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i]; if (b == null) continue;
            if (b.IsKeyword == isKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && (b.TraitRec != null) == wantTraitRec) return true;
        }
        return false;
    }
    static string Stats(UnitState u)
    {
        if (u == null) return "null";
        return (u.Name ?? "?") + " atk=" + u.Attack + " rng=" + u.RangedAttack + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + (u.IsAlive ? 1 : 0) + " tmp=" + TempCount(u) + " tr=" + TraitCount(u);
    }
    static void SynTl43(OwnerAssertReporter R, List<CardDef> pool)
    {
        const string P = "syn.TL43.deadAnchor.";
        try
        {
            CaptureTl43(pool);
            if (!_tl43Captured) { R.Ok(false, P + "capture", "truth/runtime criteria not available"); return; }
            SetTl43(true, 0, 0, 0, 1);
            var tl43 = Get(pool, "TL43");
            bool gate = tl43 != null && RuleCore.StructuredAtomOwnsRowComposerTacticForTest(tl43);
            R.Ok(gate, P + "gateClaims.syntheticTa90Ta110", "gate=" + gate);
            if (!gate) return;
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 80); var p0 = ctx.Players[0];
            var a = Place(ctx, 0, 3, Troop("B536T_A_INNER", 2, 5, 1)); var chosen = Place(ctx, 0, 2, Troop("B536T_CH_DEAD", 2, 5, 1));
            var c = Place(ctx, 0, 1, Troop("B536T_C_OUTER", 3, 5, 1)); var d = Place(ctx, 0, 0, Troop("B536T_D_FAR", 4, 5, 1));
            var enemySlot = Place(ctx, 1, 5, Troop("B536T_FOE", 2, 4, 1));
            if (a == null || chosen == null || c == null || d == null || enemySlot == null) { R.Ok(false, P + "places", "missing"); return; }
            chosen.Health = 0;
            R.Ok(!chosen.IsAlive && ReferenceEquals(p0.Board[2], chosen) && chosen.IsRemnant == false, P + "fixture.chosenDeadStillListedNonRemnant", Stats(chosen));
            string sCh = Stats(chosen), sD = Stats(d), sFoe = Stats(enemySlot), sH0 = Stats(p0.Warlord), sH1 = Stats(ctx.Players[1].Warlord);
            int ri0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
            int fired = -1;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, tl43, chosen, out fired);
            R.Ok(claimed, P + "claimedByRowComposer.evenThoughChosenDead", "claimed=" + claimed + " fired=" + fired);
            // row1 ta110（friendly minions friendly anchor dead）：原序 [外侧 C slot1, 内侧 A slot3] ⇒ 两员各 +2 近战 EOT；死锚自己不吃 stats（也不在邻表）
            R.Ok(c.Attack == 5 && TempCount(c) == 1 && HasTemp(c, false, "attack", 2, 0, false, false) && a.Attack == 4 && TempCount(a) == 1 && HasTemp(a, false, "attack", 2, 0, false, false) && TraitCount(a) == 0 && TraitCount(c) == 0,
                P + "adjacentOuterC_and_innerA.bothMeleePlus2EOT.anchorExcludedFromOwnPool", "C{" + Stats(c) + "} A{" + Stats(a) + "}");
            R.Ok(Stats(chosen) == sCh && chosen.Health == 0 && chosen.Attack == 2 && TempCount(chosen) == 0 && TraitCount(chosen) == 0, P + "deadAnchorUnchanged.noStatsNoHealRevive", "CH{" + Stats(chosen) + "}");
            R.Ok(Stats(d) == sD && Stats(enemySlot) == sFoe && Stats(p0.Warlord) == sH0 && Stats(ctx.Players[1].Warlord) == sH1, P + "nonAdjacentD_foe_heroes_untouched", "D{" + Stats(d) + "} F{" + Stats(enemySlot) + "}");
            R.Ok(RC_Runs == 1 && RC_Steps == 2 && RC_Stat == 2 && RC_HealActual == 0 && RC_Drift == 0 && ctx.RandomNumbersIndex == ri0,
                P + "counters.runs1_steps2_statHits2_healActual0_onDeadAnchor.drift0.zeroRng", "runs=" + RC_Runs + " steps=" + RC_Steps + " stat=" + RC_Stat + " healActual=" + RC_HealActual + " drift=" + RC_Drift + " fired=" + fired + " ri " + ri0 + "->" + ctx.RandomNumbersIndex);
            // 日志：row1 先外侧 C 后内侧 A（AdjacentUnits 原序）；死锚不是 row1 目标
            int iC = -1, iA = -1, iRow1 = -1, iRow0 = -1, iSum = -1;
            for (int i = ev0; i < ctx.Events.Count; i++)
            {
                string l = ctx.Events[i] ?? "";
                if (l.IndexOf("RowComposer]·TL43·step1", StringComparison.Ordinal) >= 0) iRow1 = i;
                if (l.IndexOf("RowComposer]·TL43·step0", StringComparison.Ordinal) >= 0) iRow0 = i;
                if (l.IndexOf("RowComposer]·TL43·tactic：", StringComparison.Ordinal) >= 0) iSum = i;
                if (l.IndexOf("B536T_C_OUTER", StringComparison.Ordinal) >= 0 && l.IndexOf("AddStats", StringComparison.Ordinal) >= 0) iC = i;
                if (l.IndexOf("B536T_A_INNER", StringComparison.Ordinal) >= 0 && l.IndexOf("AddStats", StringComparison.Ordinal) >= 0) iA = i;
            }
            string row1 = iRow1 >= 0 ? ctx.Events[iRow1] : "";
            string sum = iSum >= 0 ? ctx.Events[iSum] : "";
            R.Ok(iRow1 >= 0 && row1.IndexOf("目标 2 个", StringComparison.Ordinal) >= 0 && row1.IndexOf("B536T_CH_DEAD", StringComparison.Ordinal) < 0 && iRow0 >= 0 && iRow0 < iRow1 && iSum > iRow1,
                P + "logs.row1Target2_deadAnchorNotListed.row0BeforeRow1.summaryAfter", "row0@" + iRow0 + " row1@" + iRow1 + " sum@" + iSum + " row1=[" + row1 + "]");
            // 施加顺序：step0 行（对死锚治疗不生效）→ 外侧 C 的 AddStats 日志 → 内侧 A 的 AddStats 日志 → step1 汇总行 → 整卡汇总行（实测事件下标 9<10<11<12<13）
            R.Ok(iRow0 >= 0 && iC > iRow0 && iA > iC && iRow1 > iA && iSum > iRow1 && CountLogAt(ctx, ev0, "B536T_C_OUTER") >= 1 && CountLogAt(ctx, ev0, "B536T_A_INNER") >= 1,
                P + "logs.applyOrder.row0ThenOuterC_then_innerA_thenStep1Summary_thenCardSummary", "row0@" + iRow0 + " C@" + iC + " A@" + iA + " row1@" + iRow1 + " sum@" + iSum);
        }
        finally
        {
            try { SetTl43(false, 0, 0, 0, 0); } catch (Exception) { }
            ResetMine();
        }
        // 还原后：TL43 回归原始 truth，旧 RowComposer 认领面不受影响（gate 仍按原值；仅作还原自检，不断言归属）
        var after = Get(pool, "TL43"); var tc = CardAbilitiesTruth.Find("TL43");
        R.Ok(after != null && tc != null && tc.abilities[0].logic[0].targetCriteria.targetsAffected == _tl43C0.targetsAffected && _tl43C0.targetsAffected == 30 && _tl43C1.targetsAffected == 30 && _tl43R0.TargetsAffected == 30 && _tl43R1.TargetsAffected == 30,
            P + "finally.truthDtoAndRuntimeSpecRestoredToOriginalTa30", "c0.ta=" + _tl43C0.targetsAffected + " c1.ta=" + _tl43C1.targetsAffected + " r0.ta=" + _tl43R0.TargetsAffected + " r1.ta=" + _tl43R1.TargetsAffected);
    }
    static int CountLogAt(BattleContext ctx, int from, string needle)
    {
        if (ctx == null || ctx.Events == null || needle == null) return 0;
        int n = 0; for (int i = from < 0 ? 0 : from; i < ctx.Events.Count; i++) { string l = ctx.Events[i] ?? ""; if (l.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
}
