// B478_AdjacentUnits_Assert.cs — 会话 478 · 遗留小修 A：全局 ta=100 相邻判定含督军（原版 MinionManager.GetAdjacentUnits）+ W2/W7 回归
//
// 判据（只读原件）：
//   · d:/2/tools/decomp_full/MinionManager__GetAdjacentUnits.c:25-126（Ghidra）与 cpp2il/out_il2csharp/Assembly-CSharp/MinionManager.cs:1283-1331（清洁版）同句：
//       hero = GetHero(refMinion.isPlayer)
//       refMinion==hero      ⇒ 相邻表 = leftMinions[0]（若有）+ rightMinions[0]（若有）
//       refMinion 在某翼下标 i ⇒ 加 list[i+1]（外侧，若 i+1<Count）；再加 (i>0 ? list[i-1] : hero)
//     ⇒ 随从只在 i==0（贴督军那一格）与己方督军相邻；督军不与自身相邻；左内与右内隔着督军、互不相邻；两翼下标都不越界。
//     ⇒ 原版不滤死活/残骸：只看两条 list（残骸/待死仍占下标，直到 RemoveMinion）。引擎 Board[SlotOf(side,0..3)] 非空稠密序即两条 list。
//   · d:/2/tools/decomp_full/FilterMethods__CheckIfMeetsCriteria.c:407-425：ta=100 尾部 GetAdjacentUnits(thisCard) 后 List.Find(x==候选)；
//     其余常规格（friendlyUnits/enemyUnits/includeHero/includeMinions/includeRemnants/includeSelf/keywordFilter…）照旧全判。
//   · 交接477 §三 3.3 / 报告477 §四：W7 绕行 TwAdjacentUnitsOriginal 的由来；B478 起全局修好，W2/W7 共用 TbResolveAdjacentTargetsByCriteria + 全局 Matches(ta=100 原样)。
//
// 本代理只跑 Roslyn 类型检查 + 静态核对；**未运行 Unity / Editor / Player / 原版**。TOTAL pass 为静态推算，以主对话 Unity batchmode 实跑为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B478_AdjacentUnits_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B478_AdjacentUnits_Assert
{
    const string Tag = "[B478ADJ]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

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
    static CardDef Body(string id, int atk, int rng, int hp, int armour = 0)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng, armour: armour);
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B478_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B478_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B478_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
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
    static UnitState PlayReal(BattleContext ctx, int p, CardDef card, int slot, out int code, out int landed)
    {
        code = -99; landed = -1;
        if (ctx == null || card == null) return null;
        var ps = ctx.Players[p];
        var inst = ctx.NewInstance(card); ps.Hand.Add(inst);
        code = RuleCore.PlayCard(ctx, p, ps.Hand.Count - 1, slot, out landed);
        RuleCore.PumpActionQueues(ctx);
        if (landed >= 0 && BoardSpec.IsValid(landed) && ps.Board[landed] != null && ReferenceEquals(ps.Board[landed].Instance, inst)) return ps.Board[landed];
        return null;
    }

    // ta=100 判据夹具：其余 36 格全部显式给 0（同 RuleEngineTest_EngineX1.X1T4Ta100RunsRegularFilters 的完整形状，不留 Unknown）。
    static CardDef.CountSetSpec Crit(bool friendly, bool enemy, bool hero, bool minions, bool remnants, bool self)
    {
        return new CardDef.CountSetSpec
        {
            PlayerTurn = 0,
            TargetsAffected = 100,
            ChosenArmy = 0, ArmyFilter = 0,
            KeywordFilter = 0,
            TraitsFilter = 0,
            MaxTargets = 1,
            TargetSelectMethod = 0,
            AttackFilter = 0, AttackFilterOption = 0,
            CurrentHealthFilter = 0, CurrentHealthFilterOption = 0,
            ManaCostFilter = 0, ManaCostFilterOption = 0,
            RarityFilter = 0, RarityFilterOption = 0,
            SpellType = 0,
            FriendlyUnits = friendly ? 1 : 0,
            EnemyUnits = enemy ? 1 : 0,
            IncludeHero = hero ? 1 : 0, IncludeMinions = minions ? 1 : 0,
            IncludeSpells = 0, IncludeWhispers = 0, IncludeWeapons = 0,
            IncludeRemnants = remnants ? 1 : 0, IncludeHeroParts = 0,
            IncludeSelf = self ? 1 : 0, ExcludeNotSelf = 0, ExcludeSimilarCards = 0, ExcludeTargetted = 0,
            ExcludeFriendlyHero = 0, ExcludeEnemyHero = 0,
            ExcludeRace = 0, ExcludeTrait = 0,
            SelectFromChooseResolution = 0,
        };
    }
    static string Eval(BattleContext ctx, int owner, CardDef.CountSetSpec set, UnitState candidate, UnitState carrier)
    {
        string gap;
        bool? v = TargetCriteriaEval.Matches(ctx, owner, set, candidate, null, carrier, null, out gap);
        return v.HasValue ? (v.Value ? "true" : "false") : "null(" + (gap ?? "?") + ")";
    }
    static void Expect(string want, BattleContext ctx, int owner, CardDef.CountSetSpec set, UnitState candidate, UnitState carrier, string name, string detail = "")
    {
        string got = Eval(ctx, owner, set, candidate, carrier);
        Ok(got == want && (want == "null" || !got.StartsWith("null(", StringComparison.Ordinal)), name,
           "got=" + got + " want=" + want + " carrier=" + (carrier == null ? "null" : carrier.Name + "@" + SlotText(ctx, 0, carrier))
           + " candidate=" + (candidate == null ? "null" : candidate.Name + "@" + SlotText(ctx, owner, candidate)) + (detail == "" ? "" : " | " + detail));
    }
    static string SlotText(BattleContext ctx, int p, UnitState u)
    {
        if (ctx == null || u == null || p < 0 || p > 1) return "?";
        var b = ctx.Players[p].Board;
        for (int i = 0; i < b.Length; i++) if (ReferenceEquals(b[i], u)) return i.ToString();
        return "offboard";
    }

    // ---- 计数（W2/W7 owner 回归用；只读计数器）----
    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
    }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static bool OthersZero()
    {
        return RuleCore.StructuredStatCostBuffExecutionsForTest == 0 && RuleCore.StructuredTimedStatBuffExecutionsForTest == 0
            && RuleCore.StructuredCostBuffExecutionsForTest == 0 && RuleCore.StructuredDamageHealExecutionsForTest == 0
            && RuleCore.StructuredDamageHealWave3ExecutionsForTest == 0 && RuleCore.StructuredPilotExecutionsForTest == 0
            && RuleCore.StructuredDrawDeckExecutionsForTest == 0 && RuleCore.StructuredTalentGrantExecutionsForTest == 0;
    }
    static bool OnlyTrait(int n) { return TraitExec == n && OthersZero(); }
    static int Raw(UnitState u, string kw) { int v; return u != null && u.Keywords.TryGetValue(kw, out v) ? v : 0; }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0;
        try
        {
            var pool = CardDatabase.Load();
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            Ok(RuleCore.StructuredTraitBuffCountForTest == 41 && RuleCore.StructuredTraitAuraCountForTest == 7, "data.ownerTables.w2_41.w7_7",
               "w2=" + RuleCore.StructuredTraitBuffCountForTest + " w7=" + RuleCore.StructuredTraitAuraCountForTest);
            if (pool == null || pool.Count == 0) return;

            Try(delegate { GlobalTests(pool); }, "GLOBAL");
            Try(delegate { W2Ash16Regression(pool); }, "W2_ASH16");
            Try(delegate { W7Sw25Regression(pool); }, "W7_SW25");
            Try(delegate { W7Sau67Regression(pool); }, "W7_SAU67");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail);
        }
    }

    // ==================================================================
    //  GLOBAL：直接量全局 TargetCriteriaEval.Matches(ta=100)（唯一尾判 CandidateAdjacentTo）
    // ==================================================================
    static void GlobalTests(List<CardDef> pool)
    {
        // G1 载体=左翼贴督军格（左 index0，slot3）；左外侧 index1(slot2)、index2(slot1)；右翼 index0(slot5)。
        {
            var ctx = Ctx(pool, 47801); var ps = ctx.Players[0]; var os = ctx.Players[1];
            var carrier = PlaceReady(ctx, 0, 3, Body("B478_G1_CARRIER", 2, 2, 20));
            var outer = PlaceReady(ctx, 0, 2, Body("B478_G1_OUTER_IDX1", 2, 2, 20));
            var far = PlaceReady(ctx, 0, 1, Body("B478_G1_FAR_IDX2", 2, 2, 20));
            var rightInner = PlaceReady(ctx, 0, 5, Body("B478_G1_RIGHT_INNER", 2, 2, 20));
            var set = Crit(true, true, true, true, true, false);
            var setSelf = Crit(true, true, true, true, true, true);
            Ok(carrier != null && outer != null && far != null && rightInner != null && ps.Warlord != null && os.Warlord != null, "G1.fixture",
               "carrier=" + SlotText(ctx, 0, carrier) + " outer=" + SlotText(ctx, 0, outer) + " far=" + SlotText(ctx, 0, far) + " rightInner=" + SlotText(ctx, 0, rightInner));
            Expect("true", ctx, 0, set, ps.Warlord, carrier, "G1.minionIdx0.ownWarlord.adjacent.true",
                   "原版 i==0 ⇒ cardScript2 = GetHero(己方)；修前 DenseIndexOf(督军)<0 提前 false（本行即回归锚）");
            Expect("true", ctx, 0, set, outer, carrier, "G1.minionIdx0.outerIdx1.adjacent.true", "原版 list[i+1]");
            Expect("false", ctx, 0, set, far, carrier, "G1.minionIdx0.sameWingIdx2.far.false", "距离 2 格不相邻");
            Expect("false", ctx, 0, set, rightInner, carrier, "G1.minionIdx0.otherWingInner.false", "左内与右内隔着督军互不相邻");
            Expect("false", ctx, 0, setSelf, carrier, carrier, "G1.minionIdx0.self.notAdjacentEvenIncludeSelfOn", "GetAdjacentUnits 从不把自己放进表");
            Expect("false", ctx, 0, set, os.Warlord, carrier, "G1.minionIdx0.enemyWarlord.false", "相邻只在同一方 manager 两条列表里 Find");
        }
        // G2 载体=左 index1（slot2）：内侧 index0(slot3)、外侧 index2(slot1)。只有 index0 才邻督军。
        {
            var ctx = Ctx(pool, 47802); var ps = ctx.Players[0];
            var inner = PlaceReady(ctx, 0, 3, Body("B478_G2_INNER_IDX0", 2, 2, 20));
            var carrier = PlaceReady(ctx, 0, 2, Body("B478_G2_CARRIER_IDX1", 2, 2, 20));
            var outer = PlaceReady(ctx, 0, 1, Body("B478_G2_OUTER_IDX2", 2, 2, 20));
            var set = Crit(true, true, true, true, true, true);
            Ok(inner != null && carrier != null && outer != null, "G2.fixture", "inner=" + SlotText(ctx, 0, inner) + " carrier=" + SlotText(ctx, 0, carrier) + " outer=" + SlotText(ctx, 0, outer));
            Expect("false", ctx, 0, set, ps.Warlord, carrier, "G2.minionIdx1.ownWarlord.notAdjacent.false", "i>0 ⇒ 内侧邻居是 list[i-1]，不是督军");
            Expect("true", ctx, 0, set, inner, carrier, "G2.minionIdx1.innerIdx0.adjacent.true", "原版 list[i-1]");
            Expect("true", ctx, 0, set, outer, carrier, "G2.minionIdx1.outerIdx2.adjacent.true", "原版 list[i+1]");
            Expect("false", ctx, 0, set, carrier, carrier, "G2.minionIdx1.self.false");
        }
        // G3 外侧边界：左翼满 4 个，载体在最外 index3（slot0），无 i+1。
        {
            var ctx = Ctx(pool, 47803); var ps = ctx.Players[0];
            var a = PlaceReady(ctx, 0, 3, Body("B478_G3_A_IDX0", 2, 2, 20));
            var b = PlaceReady(ctx, 0, 2, Body("B478_G3_B_IDX1", 2, 2, 20));
            var c = PlaceReady(ctx, 0, 1, Body("B478_G3_C_IDX2", 2, 2, 20));
            var carrier = PlaceReady(ctx, 0, 0, Body("B478_G3_CARRIER_IDX3", 2, 2, 20));
            var rightR = PlaceReady(ctx, 0, 5, Body("B478_G3_RIGHT_R0", 2, 2, 20));
            var set = Crit(true, true, true, true, true, true);
            Ok(a != null && b != null && c != null && carrier != null && rightR != null, "G3.fixture", "left满4: carrier=" + SlotText(ctx, 0, carrier));
            Expect("true", ctx, 0, set, c, carrier, "G3.outerBoundaryIdx3.innerIdx2.adjacent.true", "原版 list[i-1]");
            Expect("false", ctx, 0, set, b, carrier, "G3.outerBoundaryIdx3.idx1.distance2.false");
            Expect("false", ctx, 0, set, ps.Warlord, carrier, "G3.outerBoundaryIdx3.hero.false", "最外格离督军三格");
            Expect("false", ctx, 0, set, rightR, carrier, "G3.outerBoundaryIdx3.otherWing.false");
        }
        // G4 载体=督军，仅左翼有 1 人：相邻=该翼[0]；右翼空；督军不与自己相邻。
        {
            var ctx = Ctx(pool, 47804); var ps = ctx.Players[0]; var os = ctx.Players[1];
            var l0 = PlaceReady(ctx, 0, 3, Body("B478_G4_LEFT_L0", 2, 2, 20));
            var set = Crit(true, true, true, true, true, true);
            Ok(l0 != null && ps.Warlord != null && os.Warlord != null, "G4.fixture", "l0=" + SlotText(ctx, 0, l0));
            Expect("true", ctx, 0, set, l0, ps.Warlord, "G4.heroCarrier.leftOnly.leftInnermost.adjacent.true", "原版 refMinion==hero ⇒ leftMinions[0]");
            Expect("false", ctx, 0, set, ps.Warlord, ps.Warlord, "G4.heroCarrier.self.notAdjacent.false");
            Expect("false", ctx, 0, set, os.Warlord, ps.Warlord, "G4.heroCarrier.enemyWarlord.false", "enemy 在另一方 manager");
        }
        // G4b 载体=督军，两翼皆空：无相邻者、不越界。
        {
            var ctx = Ctx(pool, 47805); var ps = ctx.Players[0]; var os = ctx.Players[1];
            var set = Crit(true, true, true, true, true, true);
            Ok(ps.Warlord != null && os.Warlord != null, "G4b.fixture.emptyBothWings");
            Expect("false", ctx, 0, set, ps.Warlord, ps.Warlord, "G4b.heroCarrier.emptyBoard.self.false");
            Expect("false", ctx, 0, set, os.Warlord, ps.Warlord, "G4b.heroCarrier.emptyBoard.enemyWarlord.false");
        }
        // G5 载体=督军，两翼各 2 人：相邻=左[0]+右[0]；两翼 index1 都不相邻；敌方随从不因 friendly+enemy 都开而混进来。
        {
            var ctx = Ctx(pool, 47806); var ps = ctx.Players[0]; var os = ctx.Players[1];
            var l0 = PlaceReady(ctx, 0, 3, Body("B478_G5_LEFT_L0", 2, 2, 20));
            var l1 = PlaceReady(ctx, 0, 2, Body("B478_G5_LEFT_L1", 2, 2, 20));
            var r0 = PlaceReady(ctx, 0, 5, Body("B478_G5_RIGHT_R0", 2, 2, 20));
            var r1 = PlaceReady(ctx, 0, 6, Body("B478_G5_RIGHT_R1", 2, 2, 20));
            var foe = PlaceReady(ctx, 1, 3, Body("B478_G5_FOE", 2, 2, 20));
            var set = Crit(true, true, true, true, true, true);
            Ok(l0 != null && l1 != null && r0 != null && r1 != null && foe != null, "G5.fixture", "L=" + SlotText(ctx, 0, l0) + "," + SlotText(ctx, 0, l1) + " R=" + SlotText(ctx, 0, r0) + "," + SlotText(ctx, 0, r1));
            Expect("true", ctx, 0, set, l0, ps.Warlord, "G5.heroCarrier.bothWings.leftInnermost.adjacent.true");
            Expect("true", ctx, 0, set, r0, ps.Warlord, "G5.heroCarrier.bothWings.rightInnermost.adjacent.true");
            Expect("false", ctx, 0, set, l1, ps.Warlord, "G5.heroCarrier.leftOuterIdx1.false");
            Expect("false", ctx, 0, set, r1, ps.Warlord, "G5.heroCarrier.rightOuterIdx1.false");
            Expect("false", ctx, 0, set, foe, ps.Warlord, "G5.heroCarrier.enemyMinion.false");
        }
        // G6 ASH16 形（W2 旧行）：friendlyMinions only / includeHero=0 ⇒ 即便几何相邻，督军也不入（不被本次全局修复放宽）。
        {
            var ctx = Ctx(pool, 47807); var ps = ctx.Players[0];
            var carrier = PlaceReady(ctx, 0, 3, Body("B478_G6_CARRIER", 2, 2, 20));
            var outer = PlaceReady(ctx, 0, 2, Body("B478_G6_OUTER", 2, 2, 20));
            var set = Crit(true, false, false, true, false, false);
            Ok(carrier != null && outer != null && ps.Warlord != null, "G6.fixture");
            Expect("false", ctx, 0, set, ps.Warlord, carrier, "G6.ash16Shape.adjacentHeroStillExcludedByIncludeHero0.false", "督军走到卡种白名单就被 includeHero=0 淘汰");
            Expect("true", ctx, 0, set, outer, carrier, "G6.ash16Shape.adjacentFriendlyMinion.true");
            Expect("false", ctx, 0, set, carrier, carrier, "G6.ash16Shape.self.false");
            Expect("false", ctx, 0, set, ctx.Players[1].Warlord, carrier, "G6.ash16Shape.enemyWarlord.false");
        }
        // G7 残骸占列表下标：左 index0 是残骸、载体在 index1 ⇒ 载体不邻督军、邻残骸（includeRemnants=1 时）；残骸被移出补位后载体变 index0 ⇒ 邻督军。
        {
            var ctx = Ctx(pool, 47808); var ps = ctx.Players[0];
            var rem = PlaceReady(ctx, 0, 3, Body("B478_G7_REMNANT", 2, 2, 20)); if (rem != null) rem.IsRemnant = true;
            var carrier = PlaceReady(ctx, 0, 2, Body("B478_G7_CARRIER", 2, 2, 20));
            var withRem = Crit(true, false, true, true, true, false);
            var noRem = Crit(true, false, true, true, false, false);
            Ok(rem != null && rem.IsRemnant && carrier != null && ReferenceEquals(ps.Board[3], rem) && ReferenceEquals(ps.Board[2], carrier), "G7.fixture.remnantAtInnerCarrierIdx1",
               "rem@3=" + SlotText(ctx, 0, rem) + " carrier@2=" + SlotText(ctx, 0, carrier));
            Expect("false", ctx, 0, withRem, ps.Warlord, carrier, "G7.remnantInner.carrierIdx1.notAdjacentToHero.false", "原版列表不滤残骸 ⇒ 残骸占 i==0，载体是 i==1");
            Expect("true", ctx, 0, withRem, rem, carrier, "G7.remnantInner.remnantIsInnerNeighbor.adjacent.true.includeRemnants1", "原版 list[i-1]=残骸；includeRemnants=1 放行");
            Expect("false", ctx, 0, noRem, rem, carrier, "G7.remnantInner.includeRemnants0.excludesRemnant.false", "常规格 ⑤ 先淘汰残骸");
            var removed = BoardSlots.RemoveAt(ps, 3);
            bool moved = ReferenceEquals(removed, rem) && ReferenceEquals(ps.Board[3], carrier) && ps.Board[2] == null;
            Ok(moved, "G7.afterBoardSlotsRemoveAt.remnantGone.carrierShiftedToInnerIdx0", "removed=" + (removed == null ? "null" : removed.Name) + " carrier=" + SlotText(ctx, 0, carrier) + " board2=" + (ps.Board[2] == null ? "null" : ps.Board[2].Name));
            Expect("true", ctx, 0, withRem, ps.Warlord, carrier, "G7.afterRemoval.carrierNowIdx0.adjacentToHero.true", "原版 RemoveMinion 把死者移出列表，后继者补位成 [0]");
        }
    }

    // ==================================================================
    //  W2 回归：ASH16 Nuadhu 'Fireheart' strike580 ta100 friendlyMinions(includeHero=0) → 相邻己方随从 Invulnerable untilEndOfTurn
    //  （沿用 B476_TraitBuff_Assert.PosUnitAsh16Adjacent 的真实入口/夹具；只换断言外壳，不改期望）
    // ==================================================================
    static void W2Ash16Regression(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "ASH16"); var ctx = Ctx(pool, 1327); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);                         // 左 index1 (slot2)
        var innerAdj = PlaceReady(ctx, 0, 3, Body("B478_ASH16_INNER_ADJACENT", 4, 4, 20));
        var outerAdj = PlaceReady(ctx, 0, 1, Body("B478_ASH16_OUTER_ADJACENT", 4, 4, 20));
        var far = PlaceReady(ctx, 0, 0, Body("B478_ASH16_FAR_NONADJACENT", 4, 4, 20));
        var rightSide = PlaceReady(ctx, 0, 5, Body("B478_ASH16_OTHER_WING", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B478_ASH16_ENEMY", 4, 4, 20));
        bool fx = card != null && carrier != null && innerAdj != null && outerAdj != null && far != null && rightSide != null && foe != null && ps.Warlord != null && os.Warlord != null;
        Ok(fx, "W2.ASH16.fixture.realPoolCard", "card=" + (card == null ? "null" : card.Name) + " carrier=" + (carrier == null ? "null" : carrier.Name));
        bool fired = fx && RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, null);
        RuleCore.PumpActionQueues(ctx);
        Ok(fired && OnlyTrait(1), "W2.ASH16.strike580.keywordDispatch.singleTraitOwner", "fired=" + fired + " trait=" + TraitExec + " othersZero=" + OthersZero());
        Ok(innerAdj != null && outerAdj != null && innerAdj.Has("invulnerable") && outerAdj.Has("invulnerable"), "W2.ASH16.adjacentFriendlyMinions.innerAndOuter.gainInvulnerable",
           "inner=" + Raw(innerAdj, "invulnerable") + " outer=" + Raw(outerAdj, "invulnerable"));
        Ok(far != null && rightSide != null && !far.Has("invulnerable") && !rightSide.Has("invulnerable"), "W2.ASH16.nonAdjacent.farAndOtherWing.unaffected",
           "far=" + Raw(far, "invulnerable") + " rightWing=" + Raw(rightSide, "invulnerable"));
        Ok(ps.Warlord != null && !ps.Warlord.Has("invulnerable") && carrier != null && !carrier.Has("invulnerable"), "W2.ASH16.ownWarlordAndSelf.stillExcludedAfterGlobalFix",
           "ownWarlord hasInvulnerable=" + (ps.Warlord != null && ps.Warlord.Has("invulnerable")) + " self=" + (carrier != null && carrier.Has("invulnerable")));
        Ok(foe != null && os.Warlord != null && !foe.Has("invulnerable") && !os.Warlord.Has("invulnerable"), "W2.ASH16.enemyUnits.unaffected",
           "foe=" + Raw(foe, "invulnerable") + " enemyWarlord=" + Raw(os.Warlord, "invulnerable"));
    }

    // ==================================================================
    //  W7 回归①：SW25 Wolf Guard Battle Leader · trigger240 ta100 friendly includeHero → Pack（真实 PlayCard + 插推重算）
    //  （沿用 B477_TraitAura_Assert.PosSW25 的真实入口/期望；B478 起不再走 TwAdjacentUnitsOriginal，全由全局 Matches 尾判）
    // ==================================================================
    static void W7Sw25Regression(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "SW25"); var ctx = Ctx(pool, 1503); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var mate = PlaceReady(ctx, 0, 3, Body("B478_SW25_MATE", 3, 4, 20));
        var other = PlaceReady(ctx, 0, 5, Body("B478_SW25_OTHER_RIGHT_INNER", 2, 2, 20));
        bool fx = card != null && mate != null && other != null && ps.Warlord != null && os.Warlord != null;
        Ok(fx, "W7.SW25.fixture.realPoolCard", "card=" + (card == null ? "null" : card.Name));
        int code = -99, landed = -1; var src = fx ? PlayReal(ctx, 0, card, 3, out code, out landed) : null;
        bool placed = fx && src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 5 && ReferenceEquals(mate, ps.Board[2]);
        Ok(placed && OnlyTrait(2), "W7.SW25.realPlay.trigger240.reconcile.singleOwner.count2", "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " trait=" + TraitExec + " othersZero=" + OthersZero());
        Ok(placed && Raw(mate, "pack") == 1, "W7.SW25.adjacentMate.gainsPack1", "mate@" + SlotText(ctx, 0, mate) + " pack=" + Raw(mate, "pack"));
        Ok(placed && Raw(ps.Warlord, "pack") == 1, "W7.SW25.adjacentOwnWarlord.gainsPack1.viaGlobalEvaluator", "ownWarlord pack=" + Raw(ps.Warlord, "pack") + "（旧 TwAdjacentUnitsOriginal 绕行已删；全局 CandidateAdjacentTo 必须给 true）");
        Ok(placed && Raw(other, "pack") == 0 && Raw(src, "pack") == 0 && Raw(os.Warlord, "pack") == 0, "W7.SW25.nonTargets.otherWing.self.enemyWarlord.clean",
           "otherRightInner=" + Raw(other, "pack") + " srcSelf=" + Raw(src, "pack") + " enemyWarlord=" + Raw(os.Warlord, "pack"));
        int codeN = -99, landN = -1; var nw = placed ? PlayReal(ctx, 0, Body("B478_SW25_NEW", 4, 2, 20), 2, out codeN, out landN) : null;
        bool shifted = placed && nw != null && codeN == RuleCodes.OK && landN == 2 && ReferenceEquals(mate, ps.Board[1]) && ReferenceEquals(src, ps.Board[3]);
        Ok(shifted && OnlyTrait(3), "W7.SW25.insertAtInner.oldMateShiftedToIdx2.newAtIdx1.singleOwner.count3", "code=" + codeN + " land=" + landN + " mate@" + SlotText(ctx, 0, mate) + " trait=" + TraitExec);
        Ok(shifted && Raw(nw, "pack") == 1, "W7.SW25.newInnerNeighbor.gainsPack1", "nw@" + SlotText(ctx, 0, nw) + " pack=" + Raw(nw, "pack"));
        Ok(shifted && Raw(mate, "pack") == 0, "W7.SW25.shiftedOuterMate.losesPack", "oldMate@" + SlotText(ctx, 0, mate) + " pack=" + Raw(mate, "pack"));
        Ok(shifted && Raw(ps.Warlord, "pack") == 1 && Raw(src, "pack") == 0 && Raw(other, "pack") == 0, "W7.SW25.ownWarlord.keepsPack.selfAndOtherStayClean",
           "ownWarlord pack=" + Raw(ps.Warlord, "pack") + " srcSelf=" + Raw(src, "pack") + " other=" + Raw(other, "pack"));
    }

    // ==================================================================
    //  W7 回归②：SAU67 Damaged Plasmacyte · trigger240 ta100 friendly includeHero → Regeneration 2（真实 PlayCard + 插推重算）
    //  （沿用 B477_TraitAura_Assert.PosSAU67 的真实入口/期望；全局修复后仍含相邻督军、不含自身/右翼/敌方）
    // ==================================================================
    static void W7Sau67Regression(List<CardDef> pool)
    {
        ResetCounters();
        const string kw = "regeneration";
        var card = Get(pool, "SAU67"); var ctx = Ctx(pool, 1505); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var synA = PlaceReady(ctx, 0, 3, Body("B478_SAU67_A", 2, 2, 20));
        var synB = PlaceReady(ctx, 0, 5, Body("B478_SAU67_B", 2, 3, 20));
        var enemy = PlaceReady(ctx, 1, 3, Body("B478_SAU67_ENEMY", 2, 2, 20));
        bool fx = card != null && synA != null && synB != null && enemy != null && ps.Warlord != null && os.Warlord != null;
        Ok(fx, "W7.SAU67.fixture.realPoolCard", "card=" + (card == null ? "null" : card.Name));
        int code = -99, landed = -1; var src = fx ? PlayReal(ctx, 0, card, 3, out code, out landed) : null;
        bool placed = fx && src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 8 && ReferenceEquals(synA, ps.Board[2]);
        Ok(placed && OnlyTrait(2), "W7.SAU67.realPlay.trigger240.reconcile.singleOwner.count2", "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " trait=" + TraitExec + " othersZero=" + OthersZero());
        Ok(placed && Raw(synA, kw) == 2, "W7.SAU67.adjacentMinion.gainsRegeneration2", "synA@" + SlotText(ctx, 0, synA) + " regen=" + Raw(synA, kw));
        Ok(placed && Raw(ps.Warlord, kw) == 2, "W7.SAU67.adjacentOwnWarlord.gainsRegeneration2.viaGlobalEvaluator", "ownWarlord regen=" + Raw(ps.Warlord, kw) + "（全局 CandidateAdjacentTo 必修回 true）");
        Ok(placed && Raw(synB, kw) == 0 && Raw(src, kw) == 0 && Raw(enemy, kw) == 0 && Raw(os.Warlord, kw) == 0, "W7.SAU67.nonTargets.rightInner.self.enemyMinion.enemyWarlord.clean",
           "rightInner=" + Raw(synB, kw) + " srcSelf=" + Raw(src, kw) + " enemyMinion=" + Raw(enemy, kw) + " enemyWarlord=" + Raw(os.Warlord, kw));
        int codeN = -99, landN = -1; var nw = placed ? PlayReal(ctx, 0, Body("B478_SAU67_NEW", 3, 3, 20), 2, out codeN, out landN) : null;
        bool shifted = placed && nw != null && codeN == RuleCodes.OK && landN == 2 && ReferenceEquals(synA, ps.Board[1]) && ReferenceEquals(src, ps.Board[3]);
        Ok(shifted && OnlyTrait(3), "W7.SAU67.insertAtInner.oldSynAShifted.newAtIdx1.singleOwner.count3", "code=" + codeN + " land=" + landN + " synA@" + SlotText(ctx, 0, synA) + " trait=" + TraitExec);
        Ok(shifted && Raw(nw, kw) == 2, "W7.SAU67.newInnerNeighbor.gainsRegeneration2", "nw@" + SlotText(ctx, 0, nw) + " regen=" + Raw(nw, kw));
        Ok(shifted && Raw(synA, kw) == 0, "W7.SAU67.shiftedOuterSynA.losesRegeneration2", "oldSynA@" + SlotText(ctx, 0, synA) + " regen=" + Raw(synA, kw));
        Ok(shifted && Raw(ps.Warlord, kw) == 2 && Raw(src, kw) == 0 && Raw(synB, kw) == 0, "W7.SAU67.ownWarlord.keepsRegeneration2.selfAndRightInnerStayClean",
           "ownWarlord regen=" + Raw(ps.Warlord, kw) + " srcSelf=" + Raw(src, kw) + " rightInner=" + Raw(synB, kw));
    }
}
