// B507_TargetResolver_Assert.cs — 会话498续 · P1 TargetResolver v1（只读库；W2 底座）断言
//   被测 = Core/RuleCore.TargetContracts.cs 的 RuleCore.ResolveUnitTargets(in UnitTargetRequest)。产品运行期零调用点（仅 Editor 断言）。
//   P1 开放：ta20/ta30/ta220 直接档（P0 保持）· ta120/ta240 自动单例 · ta10 自动筛选池 · ta90 chosen 过全套筛选 ·
//            ta110 相邻原序筛选 · 公共 maxTargets 裁剪（随机 0/4 按 CommitRandom 分离；确定性 1/6/7 稳定排序零 RNG）。
//   分组：DATA 真 truth 形状实测/路由读数 · POS 成员与顺序 · RANDOM 预览零 RNG/commit k 次/不超限/排序 · NEG 失败码/三值 null/兼容 · PURITY 指纹。
//   ⚠️ 仅 ownerprobe/Unity Editor L1 内环；不跑 Player、不是原版动态对拍；未改 B504、truth、台账、旧 owner/旧断言。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B507_TargetResolver_Assert
{
    const string Tag = "B507RESOLVER";
    const int SeedBase = 507000;
    const int KwInf = 5, KwVeh = 10, KwBeast = 35;

    // ── 原子引擎 kit 计数（只读 ForTest；TargetResolver 不应触碰任何 atom lane）──
    static int Exec { get { return RuleCore.StructuredAtomExecutionsForTest; } }
    static int Applied { get { return RuleCore.StructuredAtomAppliedForTest; } }
    static int Stunned { get { return RuleCore.StructuredAtomStunnedForTest; } }
    static int Buffed { get { return RuleCore.StructuredAtomBuffedForTest; } }
    static int Steps { get { return RuleCore.StructuredAtomStepsForTest; } }
    static int Declined { get { return RuleCore.StructuredAtomDeclinedForTest; } }
    static int Drift { get { return RuleCore.StructuredAtomDriftRejectsForTest; } }
    static string Counters() { return "exec=" + Exec + " steps=" + Steps + " applied=" + Applied + " stunned=" + Stunned + " buffed=" + Buffed + " declined=" + Declined + " drift=" + Drift; }
    static void ResetMine() { RuleCore.ResetStructuredAtomForTest(); }
    static bool ZeroCounts() { return Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 0; }

    // ==================================================================================================
    //  夹具（全部 id 带 B507_ 前缀；与 B504 同口径：真卡池 + 合成确定性单位）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B507_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        string sub = keywordId == KwInf ? "Infantry" : keywordId == KwVeh ? "Vehicle" : keywordId == KwBeast ? "Beast" : "Other";
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: sub);
        c.AttachKeywordId(keywordId);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B507_HERO0") }, new List<CardDef> { Hero("B507_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        for (int p = 0; p < 2; p++) for (int i = 0; i < 26; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(Pad(p, i)));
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
    static CardAbilitiesTruth.CriteriaDto Row(int ta) { return new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta }; }

    /// <summary>空槽棋盘（同 B504）：己方 0=Veh·1=Inf·3=Remnant·5=Beast·6=Inf2；敌方 0=Inf·1=Beast·2=Veh·3=Remnant；各带督军。</summary>
    sealed class Arena
    {
        public BattleContext Ctx;
        public UnitState Veh, Inf, Rem, Beast, InfB, Hero0;
        public UnitState EInf, EBeast, EVeh, ERem, Hero1;
    }
    static Arena BuildArena(List<CardDef> pool, int seed)
    {
        var a = new Arena();
        a.Ctx = Ctx(pool, seed);
        a.Veh = PlaceReady(a.Ctx, 0, 0, FakeUnit("B507_OWN_VEH", 3, 6, 1, KwVeh));
        a.Inf = PlaceReady(a.Ctx, 0, 1, FakeUnit("B507_OWN_INF", 2, 4, 1, KwInf));
        a.Rem = PlaceReady(a.Ctx, 0, 3, FakeUnit("B507_OWN_REMNANT", 2, 2, 0, KwInf));
        a.Beast = PlaceReady(a.Ctx, 0, 5, FakeUnit("B507_OWN_BEAST", 1, 3, 0, KwBeast));
        a.InfB = PlaceReady(a.Ctx, 0, 6, FakeUnit("B507_OWN_INF2", 1, 4, 0, KwInf));
        a.EInf = PlaceReady(a.Ctx, 1, 0, FakeUnit("B507_FOE_INF", 2, 4, 1, KwInf));
        a.EBeast = PlaceReady(a.Ctx, 1, 1, FakeUnit("B507_FOE_BEAST", 2, 3, 0, KwBeast));
        a.EVeh = PlaceReady(a.Ctx, 1, 2, FakeUnit("B507_FOE_VEH", 3, 5, 1, KwVeh));
        a.ERem = PlaceReady(a.Ctx, 1, 3, FakeUnit("B507_FOE_REMNANT", 2, 2, 0, KwInf));
        a.Hero0 = a.Ctx.Players[0].Warlord;
        a.Hero1 = a.Ctx.Players[1].Warlord;
        if (a.Rem != null) { a.Rem.IsRemnant = true; a.Rem.PlayOrder = 4; }
        if (a.ERem != null) { a.ERem.IsRemnant = true; a.ERem.PlayOrder = 10; }
        // 显式钉死 PlayOrder（夹具独立于 TakePlayOrder 起始值）：hero0=0 hero1=1；own Veh2 Inf3 Rem4 Beast5 InfB6；foe EInf7 EBeast8 EVeh9 ERem10。
        a.Hero0.PlayOrder = 0; a.Hero1.PlayOrder = 1;
        a.Veh.PlayOrder = 2; a.Inf.PlayOrder = 3; a.Beast.PlayOrder = 5; a.InfB.PlayOrder = 6;
        a.EInf.PlayOrder = 7; a.EBeast.PlayOrder = 8; a.EVeh.PlayOrder = 9;
        return a;
    }
    static bool ArenaReady(Arena a)
    {
        return a != null && a.Ctx != null && a.Veh != null && a.Inf != null && a.Rem != null && a.Beast != null && a.InfB != null
            && a.EInf != null && a.EBeast != null && a.EVeh != null && a.ERem != null && a.Hero0 != null && a.Hero1 != null
            && a.Rem.IsRemnant && a.Rem.IsAlive && a.ERem.IsRemnant && a.ERem.IsAlive && a.Veh.IsAlive && a.Inf.IsAlive && a.Beast.IsAlive && a.InfB.IsAlive
            && a.Hero0.IsAlive && a.Hero1.IsAlive && a.EInf.IsAlive && a.EBeast.IsAlive && a.EVeh.IsAlive;
    }

    /// <summary>连续满棋盘（两侧槽 0..3,5..8 全满 + 4 督军）：专测 ta110 AdjacentUnits 原序与邻居类型。</summary>
    sealed class Adjacency
    {
        public BattleContext Ctx;
        public UnitState[] Own = new UnitState[9];
        public UnitState[] Foe = new UnitState[9];
    }
    static Adjacency BuildAdjacency(List<CardDef> pool, int seed)
    {
        var a = new Adjacency();
        a.Ctx = Ctx(pool, seed);
        int[] ownKw = { KwInf, KwVeh, KwInf, KwBeast, 0, KwInf, KwVeh, KwInf, KwBeast };
        int[] foeKw = { KwInf, KwVeh, KwInf, KwBeast, 0, KwInf, KwVeh, KwInf, KwBeast };
        for (int s = 0; s < 9; s++)
        {
            if (s == 4) { a.Own[4] = a.Ctx.Players[0].Warlord; a.Foe[4] = a.Ctx.Players[1].Warlord; continue; }
            a.Own[s] = PlaceReady(a.Ctx, 0, s, FakeUnit("B507_O" + s, s + 1, 4 + s, s % 2, ownKw[s]));
            a.Foe[s] = PlaceReady(a.Ctx, 1, s, FakeUnit("B507_F" + s, s + 1, 4 + s, s % 2, foeKw[s]));
        }
        return a;
    }
    static bool AdjacencyReady(Adjacency a)
    {
        if (a == null || a.Ctx == null) return false;
        for (int s = 0; s < 9; s++) if (a.Own[s] == null || a.Foe[s] == null) return false;
        return a.Own[4] == a.Ctx.Players[0].Warlord && a.Foe[4] == a.Ctx.Players[1].Warlord;
    }

    static UnitState[] Arr(params UnitState[] xs) { return xs; }
    static bool HasRef(IReadOnlyList<UnitState> xs, UnitState u)
    {
        if (xs == null) return false;
        for (int i = 0; i < xs.Count; i++) if (ReferenceEquals(xs[i], u)) return true;
        return false;
    }
    static bool SameRefs(IReadOnlyList<UnitState> a, IReadOnlyList<UnitState> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (!ReferenceEquals(a[i], b[i])) return false;
        return true;
    }
    static string Names(IReadOnlyList<UnitState> xs)
    {
        if (xs == null) return "null";
        var sb = new StringBuilder();
        for (int i = 0; i < xs.Count; i++) { if (i > 0) sb.Append('/'); sb.Append(xs[i] == null ? "<null>" : xs[i].Name); }
        return sb.ToString();
    }
    static string Code(UnitTargetResolution r)
    {
        if (r == null) return "result=null";
        return "status=" + r.Status + " error=" + (r.Error ?? "null") + " detail=" + (r.Detail ?? "null") + " draws=" + r.RandomDraws
            + " n=" + (r.Ordered == null ? -1 : r.Ordered.Count) + " ordered=" + Names(r.Ordered)
            + " pre=" + (r.PreCutCandidates == null ? "null" : Names(r.PreCutCandidates));
    }

    static string UnitSig(UnitState u)
    {
        if (u == null) return "-";
        return u.Name + " hp=" + u.Health + "/" + u.MaxHealth + " atk=" + u.Attack + " curMelee=" + u.CurrentMeleeAttack + " curRange=" + u.CurrentRangeAttack
            + " arm=" + u.Armor + " kw=" + (u.Keywords != null ? u.Keywords.Count : -1) + " tb=" + (u.TempBuffs != null ? u.TempBuffs.Count : -1)
            + " te=" + (u.TraitEffects != null ? u.TraitEffects.Count : -1) + " ex=" + (u.Exhausted ? 1 : 0) + " po=" + u.PlayOrder
            + " own=" + u.OwnerSeat + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0);
    }
    static string BoardSig(BattleContext ctx, bool includeRng)
    {
        var sb = new StringBuilder();
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            sb.Append("P").Append(p).Append(" E=").Append(ps.Energy).Append(" M=").Append(ps.MaxEnergy)
              .Append(" H=").Append(ps.Hand.Count).Append(" D=").Append(ps.Deck.Count).Append(" G=").Append(ps.Discard.Count).Append('|');
            for (int s = 0; s < BoardSpec.Size; s++) sb.Append(s).Append(':').Append(UnitSig(ps.Board[s])).Append(';');
            sb.Append('|');
        }
        sb.Append("ev=").Append(ctx.Events.Count);
        if (includeRng) sb.Append(" rng=").Append(ctx.RandomNumbersIndex);
        sb.Append(" active=").Append(ctx.Active).Append(" turn=").Append(ctx.Turn);
        return sb.ToString();
    }
    static Type FindHostCounterType()
    {
        try
        {
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++) { var t = asms[i].GetType("OwnerProbeHost.Host", false); if (t != null) return t; }
        }
        catch (Exception) { }
        return null;
    }
    static int HostInt(Type t, string field)
    {
        if (t == null) return -1;
        try
        {
            var fi = t.GetField(field, BindingFlags.Public | BindingFlags.Static);
            if (fi == null) return -1;
            object v = fi.GetValue(null);
            return v is int ? (int)v : -1;
        }
        catch (Exception) { return -1; }
    }

    // ==================================================================================================
    //  DATA — truth 普通 abilities[].logic[] 形状实测（只读统计；非动态对拍）
    // ==================================================================================================
    static string TruthShapeWhy(CardAbilitiesTruth.CriteriaDto tc, int ta)
    {
        if (tc.selectFromChooseResolution != 0) return "select_from_choose_resolution_not_supported";
        if (tc.excludeEnchantments != null && tc.excludeEnchantments.Length > 0) return "exclude_enchantments_not_mapped";
        int m = tc.targetSelectMethod;
        if (m != 0 && m != 1 && m != 4 && m != 6 && m != 7) return "target_select_method_unsupported:" + m;
        if (ta == 10)
        {
            if (tc.friendlyUnits == 0 && tc.enemyUnits == 0) return "ta_not_opened_p0:10";
            if (tc.friendlyUnits < 0 || tc.friendlyUnits > 1 || tc.enemyUnits < 0 || tc.enemyUnits > 1) return "ta10_side_flags_invalid";
        }
        if (ta == 240 && tc.friendlyUnits == 0 && tc.enemyUnits == 0) return "ta_not_opened_p0:240";
        return "ok";
    }

    static void SectionData(OwnerAssertReporter R, CardAbilitiesTruth.CardDto[] truthCards)
    {
        int cards = 0, rows = 0, withTc = 0;
        int ta10Total = 0, ta10Ok = 0, ta10Select = 0, ta10Flags00 = 0, ta10BadMethod = 0, ta10BadFlags = 0, ta10ExclEnch = 0;
        int ta10OkCapPos = 0, ta10OkCapMethod0 = 0, ta10OkCapMethod4 = 0, ta10OkCapMethod1 = 0, ta10OkCapMethod6 = 0, ta10OkCapMethod7 = 0;
        int ta10OkTraits = 0, ta10OkKeyword = 0, ta10OkCond = 0, ta10OkSelf = 0, ta10OkRemnants = 0;
        int ta90Total = 0, ta90Ok = 0, ta90CapPos = 0, ta90Traits = 0;
        int ta110Total = 0, ta110Ok = 0, ta110CapPos = 0, ta110CapMax = 0, ta110Traits = 0;
        int ta120Total = 0, ta240Total = 0, ta240Ok = 0;
        int otherOpen = 0, unsupportedOther = 0;
        for (int ci = 0; ci < truthCards.Length; ci++)
        {
            var c = truthCards[ci]; if (c == null) continue;
            cards++;
            var abs = c.abilities; if (abs == null) continue;
            for (int ai = 0; ai < abs.Length; ai++)
            {
                var ab = abs[ai]; if (ab == null || ab.logic == null) continue;
                for (int li = 0; li < ab.logic.Length; li++)
                {
                    var lg = ab.logic[li]; if (lg == null) continue;
                    rows++;
                    var tc = lg.targetCriteria; if (tc == null) continue;
                    withTc++;
                    int ta = tc.targetsAffected;
                    if (ta == 10)
                    {
                        ta10Total++;
                        string why = TruthShapeWhy(tc, 10);
                        if (why == "ok")
                        {
                            ta10Ok++;
                            if (tc.traitsFilter != 0) ta10OkTraits++;
                            if (tc.keywordFilter != 0) ta10OkKeyword++;
                            if (tc.conditionsFilter != 0 || tc.excludeCondition != 0) ta10OkCond++;
                            if (tc.includeSelf != 0) ta10OkSelf++;
                            if (tc.includeRemnants != 0) ta10OkRemnants++;
                            if (tc.maxTargets > 0)
                            {
                                ta10OkCapPos++;
                                if (tc.targetSelectMethod == 0) ta10OkCapMethod0++;
                                else if (tc.targetSelectMethod == 4) ta10OkCapMethod4++;
                                else if (tc.targetSelectMethod == 1) ta10OkCapMethod1++;
                                else if (tc.targetSelectMethod == 6) ta10OkCapMethod6++;
                                else if (tc.targetSelectMethod == 7) ta10OkCapMethod7++;
                            }
                        }
                        else if (why == "ta_not_opened_p0:10") ta10Flags00++;
                        else if (why == "select_from_choose_resolution_not_supported") ta10Select++;
                        else if (why == "ta10_side_flags_invalid") ta10BadFlags++;
                        else if (why == "exclude_enchantments_not_mapped") ta10ExclEnch++;
                        else if (why.StartsWith("target_select_method_unsupported", StringComparison.Ordinal)) ta10BadMethod++;
                    }
                    else if (ta == 90)
                    {
                        ta90Total++;
                        if (TruthShapeWhy(tc, 90) == "ok") { ta90Ok++; if (tc.maxTargets > 0) ta90CapPos++; if (tc.traitsFilter != 0) ta90Traits++; }
                    }
                    else if (ta == 110)
                    {
                        ta110Total++;
                        if (TruthShapeWhy(tc, 110) == "ok") { ta110Ok++; if (tc.maxTargets > 0) { ta110CapPos++; if (tc.maxTargets > ta110CapMax) ta110CapMax = tc.maxTargets; } if (tc.traitsFilter != 0) ta110Traits++; }
                    }
                    else if (ta == 120) ta120Total++;                 // 直接档：所有附带字段休眠，形状全可处理（需调用方给 ActingCard）
                    else if (ta == 240) { ta240Total++; if (tc.friendlyUnits != 0 || tc.enemyUnits != 0) ta240Ok++; }
                    else if (ta == 20 || ta == 30 || ta == 220) otherOpen++;
                    else unsupportedOther++;
                }
            }
        }
        // Unity JsonUtility 把缺席的嵌套 [Serializable] targetCriteria 物化成非 null 全零对象（手册坑16）⇒ DTO 层 1873/1873 非 null；
        // 原 JSON 实测「显式带 targetCriteria 的行=1592」见 REPORT（只读 python）；非零 ta 的计数不受物化零影响。
        R.Ok(cards == 1351 && rows == 1873 && withTc == 1873, "data.truth.normalLogicRows.dtoMaterializedAll1873", "cards=" + cards + " logicRows=" + rows + " withNonNullDtoCriteria=" + withTc);
        R.Ok(ta10Total == 468 && ta10Ok == 466 && ta10Select == 1 && ta10Flags00 == 1 && ta10BadMethod == 0 && ta10BadFlags == 0 && ta10ExclEnch == 0,
            "data.truth.ta10.route468.ok466.select1.flags00_1", "total=" + ta10Total + " ok=" + ta10Ok + " select=" + ta10Select + " flags00=" + ta10Flags00 + " badMethod=" + ta10BadMethod + " badFlags=" + ta10BadFlags + " exclEnch=" + ta10ExclEnch);
        R.Ok(ta10OkCapPos == 216 && ta10OkCapMethod0 == 210 && ta10OkCapMethod4 == 0 && ta10OkCapMethod1 == 5 && ta10OkCapMethod6 == 1 && ta10OkCapMethod7 == 0,
            "data.truth.ta10.okCapPositive216.randomM0_210.method1_5.method6_1", "capPos=" + ta10OkCapPos + " m0=" + ta10OkCapMethod0 + " m4=" + ta10OkCapMethod4 + " m1=" + ta10OkCapMethod1 + " m6=" + ta10OkCapMethod6 + " m7=" + ta10OkCapMethod7);
        R.Ok(ta10OkTraits == 46 && ta10OkKeyword == 50 && ta10OkCond == 126 && ta10OkSelf > 0 && ta10OkRemnants == 147,
            "data.truth.ta10.okFilters.measured", "traits=" + ta10OkTraits + " keyword=" + ta10OkKeyword + " cond=" + ta10OkCond + " includeSelf=" + ta10OkSelf + " includeRemnants=" + ta10OkRemnants);
        R.Ok(ta90Total == 42 && ta90Ok == 42 && ta90CapPos == 10 && ta90Traits == 9, "data.truth.ta90.route42.ok42.capPos10.traits9", "total=" + ta90Total + " ok=" + ta90Ok + " capPos=" + ta90CapPos + " traits=" + ta90Traits);
        R.Ok(ta110Total == 15 && ta110Ok == 15 && ta110CapPos == 1 && ta110CapMax == 2 && ta110Traits == 0, "data.truth.ta110.route15.ok15.capPos1.cap2.traits0", "total=" + ta110Total + " ok=" + ta110Ok + " capPos=" + ta110CapPos + " capMax=" + ta110CapMax + " traits=" + ta110Traits);
        R.Ok(ta120Total == 103 && ta240Total == 2 && ta240Ok == 2, "data.truth.direct.ta120_103.ta240_2", "ta120=" + ta120Total + " ta240=" + ta240Total + " ta240ShapeOk=" + ta240Ok);
        R.Ok(otherOpen == 625 && unsupportedOther == 618, "data.truth.otherTasMeasuredNotClaimed", "p0Direct20_30_220=" + otherOpen + " otherUnsupportedOrMaterializedZeroRows=" + unsupportedOther);
    }

    // ==================================================================================================
    //  POS — ta10 / ta90 / ta110 / ta120 / ta240 成员与顺序
    // ==================================================================================================
    static void PosTa10(OwnerAssertReporter R, List<CardDef> pool)
    {
        int rngSeed = SeedBase + 101;
        var a = BuildArena(pool, rngSeed);
        if (!ArenaReady(a)) { R.Ok(false, "pos.ta10.arena", "fixture"); return; }
        int[] useq = { 0, 2, 3, 4, 5, 6 };
        UnitState[] ownAllRem = Arr(a.Hero0, a.Veh, a.Inf, a.Rem, a.Beast, a.InfB);
        UnitState[] ownNoRem = Arr(a.Hero0, a.Veh, a.Inf, a.Beast, a.InfB);
        UnitState[] foeNoRem = Arr(a.Hero1, a.EInf, a.EBeast, a.EVeh);
        UnitState[] foeWithRem = Arr(a.Hero1, a.EInf, a.EBeast, a.EVeh, a.ERem);
        UnitState[] all = Arr(a.Hero0, a.Hero1, a.Veh, a.Inf, a.Rem, a.Beast, a.InfB, a.EInf, a.EBeast, a.EVeh, a.ERem);
        int rng0 = a.Ctx.RandomNumbersIndex;

        // 仅敌 H/M/R（含督军/部队/残骸；includeRemnants 1/0 对照）
        var tc = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 };
        var r = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = tc });
        R.Ok(r.Status == TargetStatus.Ok && SameRefs(r.Ordered, foeWithRem) && r.RandomDraws == 0 && r.Error == null, "pos.ta10.enemyHmrInclRemnant.playOrder", Code(r) + " want=" + Names(foeWithRem));
        var tc2 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0 };
        var r2 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = tc2 });
        R.Ok(r2.Status == TargetStatus.Ok && SameRefs(r2.Ordered, foeNoRem), "pos.ta10.enemyHmNoRemnant", Code(r2) + " want=" + Names(foeNoRem));

        // 己方督军+部队：includeSelf=1 含自己；includeSelf=0 且 ThisCard=Inf 排除自己
        var tc3 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeSelf = 1, includeRemnants = 0 };
        var r3 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, ThisCard = a.Inf, CriteriaRow = tc3 });
        R.Ok(r3.Status == TargetStatus.Ok && SameRefs(r3.Ordered, ownNoRem) && HasRef(r3.Ordered, a.Inf), "pos.ta10.friendlyHmIncludeSelf", Code(r3) + " want=" + Names(ownNoRem));
        var tc4 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeSelf = 0, includeRemnants = 0 };
        var r4 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, ThisCard = a.Inf, CriteriaRow = tc4 });
        var selfExcluded = Arr(a.Hero0, a.Veh, a.Beast, a.InfB);
        R.Ok(r4.Status == TargetStatus.Ok && SameRefs(r4.Ordered, selfExcluded) && !HasRef(r4.Ordered, a.Inf), "pos.ta10.friendlyHmExcludeSelfWhenThisCardOnBoard", Code(r4) + " want=" + Names(selfExcluded));

        // 己方仅督军
        var tc5 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 0, includeRemnants = 0 };
        var r5 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = tc5 });
        R.Ok(r5.Status == TargetStatus.Ok && SameRefs(r5.Ordered, Arr(a.Hero0)), "pos.ta10.friendlyOnlyHero", Code(r5));

        // 己方仅部队 keywordFilter=5：不含残骸 → [Inf,InfB]；含残骸 → [Inf,Rem,InfB]；excludeRace=1 → 非 Infantry [Veh,Beast]
        var tc6 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, includeHero = 0, includeRemnants = 0, keywordFilter = KwInf };
        var r6 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = tc6 });
        R.Ok(r6.Status == TargetStatus.Ok && SameRefs(r6.Ordered, Arr(a.Inf, a.InfB)), "pos.ta10.friendlyMinionsKeywordInfantry", Code(r6));
        var tc7 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, includeHero = 1, includeRemnants = 0, traitsFilter = 80, excludeTrait = 1 };
        a.Beast.AddKeyword("shield", 1, true);                 // 运行时授予：仅 Beast 带 shield(80)
        var r7 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = tc7 });
        var noShield = Arr(a.Hero0, a.Veh, a.Inf, a.InfB);
        R.Ok(r7.Status == TargetStatus.Ok && SameRefs(r7.Ordered, noShield) && !HasRef(r7.Ordered, a.Beast), "pos.ta10.traitsExcludeShield", Code(r7) + " want=" + Names(noShield));
        var tc7b = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, includeHero = 0, includeRemnants = 0, traitsFilter = 80, excludeTrait = 0 };
        var r7b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = tc7b });
        R.Ok(r7b.Status == TargetStatus.Ok && SameRefs(r7b.Ordered, Arr(a.Beast)), "pos.ta10.traitsOnlyShieldTrait", Code(r7b));
        var tc7c = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, includeHero = 0, includeRemnants = 0, keywordFilter = KwInf, excludeRace = 1 };
        var r7c = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = tc7c });
        R.Ok(r7c.Status == TargetStatus.Ok && SameRefs(r7c.Ordered, Arr(a.Veh, a.Beast)), "pos.ta10.excludeRaceInvertsKeywordFilter", Code(r7c));

        // conditionsFilter=40 已受伤（经 truth CriteriaDto 的条件格 → ConditionSpec → Matches 第⑧步）：仅 InfB 受伤
        var a2 = BuildArena(pool, rngSeed + 1);
        if (ArenaReady(a2))
        {
            a2.Hero0.Health = a2.Hero0.MaxHealth; a2.InfB.Health = a2.InfB.MaxHealth - 1;
            var tc8 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, conditionsFilter = 40, excludeCondition = 0 };
            var r8 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a2.Ctx, CasterSeat = 0, CriteriaRow = tc8 });
            R.Ok(r8.Status == TargetStatus.Ok && SameRefs(r8.Ordered, Arr(a2.InfB)), "pos.ta10.conditionsFilter40DamagedOnly", Code(r8));
            var tc8b = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, conditionsFilter = 40, excludeCondition = 1 };
            var r8b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a2.Ctx, CasterSeat = 0, CriteriaRow = tc8b });
            var undamaged = Arr(a2.Hero0, a2.Veh, a2.Inf, a2.Beast);
            R.Ok(r8b.Status == TargetStatus.Ok && SameRefs(r8b.Ordered, undamaged), "pos.ta10.conditionsExcludeDamaged", Code(r8b) + " want=" + Names(undamaged));
        }
        else R.Ok(false, "pos.ta10.arena2", "fixture");

        // 含残骸（includeRemnants=1）与 keyword 同时生效；两侧全类
        var a3 = BuildArena(pool, rngSeed + 2);
        if (ArenaReady(a3))
        {
            var tc9 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 1, keywordFilter = KwInf };
            var r9 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a3.Ctx, CasterSeat = 0, CriteriaRow = tc9 });
            R.Ok(r9.Status == TargetStatus.Ok && SameRefs(r9.Ordered, Arr(a3.Inf, a3.Rem, a3.InfB)), "pos.ta10.friendlyMinionsKeywordInfantryIncludeRemnant", Code(r9));
            var tc10 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 };
            var r10 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a3.Ctx, CasterSeat = 0, CriteriaRow = tc10 });
            UnitState[] all3 = Arr(a3.Hero0, a3.Hero1, a3.Veh, a3.Inf, a3.Rem, a3.Beast, a3.InfB, a3.EInf, a3.EBeast, a3.EVeh, a3.ERem);
            R.Ok(r10.Status == TargetStatus.Ok && SameRefs(r10.Ordered, all3), "pos.ta10.bothSidesAllHeroMinionsRemnants", Code(r10));
            // CasterSeat=1：friendlyUnits=1 取座位1（敌方棋盘相对座位0）
            var tcFriendly = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0 };
            var r11 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a3.Ctx, CasterSeat = 1, CriteriaRow = tcFriendly });
            UnitState[] foeNoRemA3 = Arr(a3.Hero1, a3.EInf, a3.EBeast, a3.EVeh);
            R.Ok(r11.Status == TargetStatus.Ok && SameRefs(r11.Ordered, foeNoRemA3), "pos.ta10.casterSeat1FriendlyIsSide1", Code(r11) + " want=" + Names(foeNoRemA3));
            // 无人合格 ⇒ Empty（不是 Ok 空表/Unsupported；池空也不触发随机裁剪）
            var tcNone = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, keywordFilter = 25, maxTargets = 1, targetSelectMethod = 0 };
            var rNone = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a3.Ctx, CasterSeat = 0, CriteriaRow = tcNone, CommitRandom = false });
            R.Ok(rNone.Status == TargetStatus.Empty && rNone.Error == null && rNone.Ordered != null && rNone.Ordered.Count == 0 && rNone.PreCutCandidates == null && rNone.RandomDraws == 0, "pos.ta10.noQualifyingCandidate.emptyNoNeedCommit", Code(rNone));
        }
        else R.Ok(false, "pos.ta10.arena3", "fixture");
        R.Ok(a.Ctx.RandomNumbersIndex == rng0, "pos.ta10.noRngForAnyPool", "rng=" + rng0 + "->" + a.Ctx.RandomNumbersIndex);
    }

    static void PosTa90(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildArena(pool, SeedBase + 111);
        if (!ArenaReady(a)) { R.Ok(false, "pos.ta90.arena", "fixture"); return; }
        int rng0 = a.Ctx.RandomNumbersIndex;
        // GOF98 形：ta90 friendlyUnits=1 includeMinions=1 keywordFilter=35 Beast；ThisCard=null（战术无载体）
        var beastTc = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, keywordFilter = KwBeast };
        var okBeast = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Beast, CriteriaRow = beastTc });
        R.Ok(okBeast.Status == TargetStatus.Ok && SameRefs(okBeast.Ordered, Arr(a.Beast)), "pos.ta90.friendlyBeastChosenPasses", Code(okBeast));
        var noInf = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Inf, CriteriaRow = beastTc });
        R.Ok(noInf.Status == TargetStatus.Empty && noInf.Ordered != null && noInf.Ordered.Count == 0 && noInf.Error == null, "pos.ta90.chosenNotBeastFilteredOut.empty", Code(noInf));
        var noVeh = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Veh, CriteriaRow = beastTc });
        R.Ok(noVeh.Status == TargetStatus.Empty, "pos.ta90.chosenVehicleNotBeast.empty", Code(noVeh));
        var foeBeast = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.EBeast, CriteriaRow = beastTc });
        R.Ok(foeBeast.Status == TargetStatus.Empty, "pos.ta90.enemyBeastFailsFriendlyFlag.empty", Code(foeBeast));
        var nullChosen = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = null, CriteriaRow = beastTc });
        R.Ok(nullChosen.Status == TargetStatus.Empty && nullChosen.Ordered.Count == 0 && nullChosen.Error == null, "pos.ta90.chosenNull.empty", Code(nullChosen));
        // maxTargets=1 method0：单例池不大于上限 ⇒ 不裁不掷骰（即使 CommitRandom=true）
        var capped = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, keywordFilter = KwBeast, maxTargets = 1, targetSelectMethod = 0 };
        var okCap = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Beast, CriteriaRow = capped, CommitRandom = true });
        R.Ok(okCap.Status == TargetStatus.Ok && SameRefs(okCap.Ordered, Arr(a.Beast)) && okCap.RandomDraws == 0 && a.Ctx.RandomNumbersIndex == rng0, "pos.ta90.maxTargets1SinglePool.noTrimNoRng", Code(okCap));

        // traitsFilter/excludeTrait：Beast 运行时带 shield(80)；Inf 无
        a.Beast.AddKeyword("shield", 1, true);
        var trEx = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, traitsFilter = 80, excludeTrait = 1 };
        var rExInf = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Inf, CriteriaRow = trEx });
        R.Ok(rExInf.Status == TargetStatus.Ok && SameRefs(rExInf.Ordered, Arr(a.Inf)), "pos.ta90.traitsExcludeShield.infWithoutShieldPasses", Code(rExInf));
        var rExBeast = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Beast, CriteriaRow = trEx });
        R.Ok(rExBeast.Status == TargetStatus.Empty, "pos.ta90.traitsExcludeShield.shieldedBeastEmpty", Code(rExBeast));
        var trIn = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, traitsFilter = 80, excludeTrait = 0 };
        var rInBeast = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Beast, CriteriaRow = trIn });
        R.Ok(rInBeast.Status == TargetStatus.Ok && SameRefs(rInBeast.Ordered, Arr(a.Beast)), "pos.ta90.traitsRequireShield.shieldedBeastPasses", Code(rInBeast));
        var rInInf = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Inf, CriteriaRow = trIn });
        R.Ok(rInInf.Status == TargetStatus.Empty, "pos.ta90.traitsRequireShield.infWithoutShieldEmpty", Code(rInInf));

        // conditionsFilter=40 damaged：仅 InfB 受伤
        a.InfB.Health = a.InfB.MaxHealth - 1;
        var dmgTc = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, includeRemnants = 0, conditionsFilter = 40 };
        var rDmgYes = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.InfB, CriteriaRow = dmgTc });
        R.Ok(rDmgYes.Status == TargetStatus.Ok && SameRefs(rDmgYes.Ordered, Arr(a.InfB)), "pos.ta90.conditionsDamagedChosenPasses", Code(rDmgYes));
        var rDmgNo = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Inf, CriteriaRow = dmgTc });
        R.Ok(rDmgNo.Status == TargetStatus.Empty, "pos.ta90.conditionsDamagedHealthyChosenEmpty", Code(rDmgNo));

        // includeSelf：ThisCard=Beast 时 includeSelf=0 排除自己；=1 放行自己
        var self0 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, includeSelf = 0 };
        var rSelf0 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, ThisCard = a.Beast, Chosen = a.Beast, CriteriaRow = self0 });
        R.Ok(rSelf0.Status == TargetStatus.Empty, "pos.ta90.includeSelf0ThisCardEqualsChosen.empty", Code(rSelf0));
        var self1 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, includeSelf = 1 };
        var rSelf1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, ThisCard = a.Beast, Chosen = a.Beast, CriteriaRow = self1 });
        R.Ok(rSelf1.Status == TargetStatus.Ok && SameRefs(rSelf1.Ordered, Arr(a.Beast)), "pos.ta90.includeSelf1ThisCardEqualsChosen.passes", Code(rSelf1));
        var rOther1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, ThisCard = a.Veh, Chosen = a.Beast, CriteriaRow = self1 });
        R.Ok(rOther1.Status == TargetStatus.Ok && SameRefs(rOther1.Ordered, Arr(a.Beast)), "pos.ta90.includeSelf1OtherChosenStillPasses", Code(rOther1));
        R.Ok(a.Ctx.RandomNumbersIndex == rng0, "pos.ta90.noRng", "rng=" + rng0 + "->" + a.Ctx.RandomNumbersIndex);
    }

    static void PosTa110(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdjacency(pool, SeedBase + 121);
        if (!AdjacencyReady(a)) { R.Ok(false, "pos.ta110.adjacency", "fixture"); return; }
        int rng0 = a.Ctx.RandomNumbersIndex;
        // 右侧锚点 slot6：AdjacentUnits 原序 = [外侧 slot7, 内侧 slot5]（倒于格号升序）
        var fTc = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0 };
        var r = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[6], CriteriaRow = fTc });
        R.Ok(r.Status == TargetStatus.Ok && SameRefs(r.Ordered, Arr(a.Own[7], a.Own[5])), "pos.ta110.rightAnchor6.rawOrderOuterThenInner_7_5", Code(r) + " want=" + Names(Arr(a.Own[7], a.Own[5])));
        // 左翼锚点 slot2：原序 = [外侧 slot1, 内侧 slot3]
        var rL = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[2], CriteriaRow = fTc });
        R.Ok(rL.Status == TargetStatus.Ok && SameRefs(rL.Ordered, Arr(a.Own[1], a.Own[3])), "pos.ta110.leftAnchor2.rawOrderOuterThenInner_1_3", Code(rL));
        // 督军锚点 slot4：左翼最内 slot3 在前、右翼最内 slot5 在后，不含督军自己
        var rH = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[4], CriteriaRow = fTc });
        R.Ok(rH.Status == TargetStatus.Ok && SameRefs(rH.Ordered, Arr(a.Own[3], a.Own[5])), "pos.ta110.warlordAnchor4.leftInnerThenRightInner_3_5", Code(rH));
        // keywordFilter 只留 Vehicle（slot1 为 Vehicle；slot3 为 Beast）
        var kwVeh = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, keywordFilter = KwVeh };
        var rKw = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[2], CriteriaRow = kwVeh });
        R.Ok(rKw.Status == TargetStatus.Ok && SameRefs(rKw.Ordered, Arr(a.Own[1])), "pos.ta110.keywordVehicleKeepsOnlyOuterNeighbor", Code(rKw));
        // traits/excludeTrait：给 slot3(Beast) 加 shield；排除 shield → 只 slot1；只 shield → 只 slot3
        a.Own[3].AddKeyword("shield", 1, true);
        var exShield = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, traitsFilter = 80, excludeTrait = 1 };
        var rEx = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[2], CriteriaRow = exShield });
        R.Ok(rEx.Status == TargetStatus.Ok && SameRefs(rEx.Ordered, Arr(a.Own[1])), "pos.ta110.traitsExcludeShieldKeepsSlot1", Code(rEx));
        var inShield = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, traitsFilter = 80, excludeTrait = 0 };
        var rIn = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[2], CriteriaRow = inShield });
        R.Ok(rIn.Status == TargetStatus.Ok && SameRefs(rIn.Ordered, Arr(a.Own[3])), "pos.ta110.traitsOnlyShieldKeepsSlot3", Code(rIn));

        // 最内左 slot3：原序 [外 slot2, 内=督军 hero0]；includeHero 1/0 对照
        var withHero = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0 };
        var rWithHero = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[3], CriteriaRow = withHero });
        R.Ok(rWithHero.Status == TargetStatus.Ok && SameRefs(rWithHero.Ordered, Arr(a.Own[2], a.Own[4])), "pos.ta110.innerAnchor3.neighborHeroIncludedInOrder", Code(rWithHero));
        var rNoHero = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Own[3], CriteriaRow = fTc });
        R.Ok(rNoHero.Status == TargetStatus.Ok && SameRefs(rNoHero.Ordered, Arr(a.Own[2])), "pos.ta110.includeHero0DropsHeroNeighbor", Code(rNoHero));

        // 邻接表不预滤死活：slot2 已死仍占邻位，Matches 通过则留在表（执行体另行跳死，非本库职责）
        var d = BuildAdjacency(pool, SeedBase + 122);
        if (AdjacencyReady(d))
        {
            d.Own[2].Health = 0;
            var rDeadNbr = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = d.Ctx, CasterSeat = 0, Chosen = d.Own[3], CriteriaRow = withHero });
            R.Ok(rDeadNbr.Status == TargetStatus.Ok && SameRefs(rDeadNbr.Ordered, Arr(d.Own[2], d.Own[4])), "pos.ta110.deadNeighborStillListedIfMatches_v9Same", Code(rDeadNbr));
        }
        else R.Ok(false, "pos.ta110.deadFixture", "fixture");

        // 残骸邻居：includeRemnants 1/0 对照（slot1 残骸）
        var e = BuildAdjacency(pool, SeedBase + 123);
        if (AdjacencyReady(e))
        {
            e.Own[1].IsRemnant = true;
            var rem0 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0 };
            var rem1 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 1 };
            var rRem0 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = e.Ctx, CasterSeat = 0, Chosen = e.Own[2], CriteriaRow = rem0 });
            R.Ok(rRem0.Status == TargetStatus.Ok && SameRefs(rRem0.Ordered, Arr(e.Own[3])), "pos.ta110.remnantNeighborExcludedWhenFlag0", Code(rRem0));
            var rRem1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = e.Ctx, CasterSeat = 0, Chosen = e.Own[2], CriteriaRow = rem1 });
            R.Ok(rRem1.Status == TargetStatus.Ok && SameRefs(rRem1.Ordered, Arr(e.Own[1], e.Own[3])), "pos.ta110.remnantNeighborIncludedWhenFlag1", Code(rRem1));
        }
        else R.Ok(false, "pos.ta110.remFixture", "fixture");

        // 敌方锚点（座位1右 slot6）：CasterSeat=0 enemyUnits=1 ⇒ 原序 [foe7, foe5]
        var et = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, enemyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0 };
        var rFoe = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, Chosen = a.Foe[6], CriteriaRow = et });
        R.Ok(rFoe.Status == TargetStatus.Ok && SameRefs(rFoe.Ordered, Arr(a.Foe[7], a.Foe[5])), "pos.ta110.enemyAnchor6.enemyFilterRawOrder_7_5", Code(rFoe));
        R.Ok(a.Ctx.RandomNumbersIndex == rng0, "pos.ta110.noRng", "rng=" + rng0 + "->" + a.Ctx.RandomNumbersIndex);
    }

    static void PosTa120_240(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildAdjacency(pool, SeedBase + 131);
        if (!AdjacencyReady(a)) { R.Ok(false, "pos.ta120.adjacency", "fixture"); return; }
        int rng0 = a.Ctx.RandomNumbersIndex;
        // ta120：取 actingCard 侧督军；即使附带 maxTargets/method5/select 等休眠字段也不看不裁不掷骰。
        var tcOwn = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 5, selectFromChooseResolution = 1 };
        var rOwn = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 1, ThisCard = a.Own[3], ActingCard = a.Own[6], Chosen = a.Foe[0], CriteriaRow = tcOwn, CommitRandom = true });
        R.Ok(rOwn.Status == TargetStatus.Ok && SameRefs(rOwn.Ordered, Arr(a.Ctx.Players[0].Warlord)) && rOwn.RandomDraws == 0 && rOwn.Error == null,
            "pos.ta120.actingCardSide0ReturnsHero0.ignoresDormantFields", Code(rOwn));
        var tcFoe = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120, friendlyUnits = 0, enemyUnits = 1, maxTargets = 3, targetSelectMethod = 2 };
        var rFoe = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, ThisCard = a.Own[2], ActingCard = a.Foe[6], Chosen = a.Own[0], CriteriaRow = tcFoe, CommitRandom = true });
        R.Ok(rFoe.Status == TargetStatus.Ok && SameRefs(rFoe.Ordered, Arr(a.Ctx.Players[1].Warlord)) && rFoe.RandomDraws == 0,
            "pos.ta120.actingCardSide1ReturnsHero1.notThisCardOrCasterSeat", Code(rFoe));
        if (AdjacencyReady(a)) R.Ok(a.Ctx.RandomNumbersIndex == rng0, "pos.ta120.noRngEvenCommitTrue", "rng=" + rng0 + "->" + a.Ctx.RandomNumbersIndex);

        // ta240：受控生命夹具（CasterSeat0 friendly0 enemy1 ⇒ Wave3 口径 flag2=false ⇒ 座位1 敌侧）
        var ctx = Ctx(pool, SeedBase + 132);
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        hero0.Health = 20; hero1.Health = 10;
        var ownLow = PlaceReady(ctx, 0, 0, FakeUnit("B507_240_OWN_LOW", 1, 1, 0, KwInf));
        var eA = PlaceReady(ctx, 1, 0, FakeUnit("B507_240_A12", 1, 12, 0, KwInf));
        var eB = PlaceReady(ctx, 1, 1, FakeUnit("B507_240_B5", 1, 5, 0, KwInf));
        var eC = PlaceReady(ctx, 1, 2, FakeUnit("B507_240_C5", 1, 5, 0, KwInf));
        var eRem = PlaceReady(ctx, 1, 3, FakeUnit("B507_240_REM1", 1, 1, 0, KwInf));
        var eDead = PlaceReady(ctx, 1, 5, FakeUnit("B507_240_DEAD0", 1, 4, 0, KwInf));
        if (ownLow == null || eA == null || eB == null || eC == null || eRem == null || eDead == null) { R.Ok(false, "pos.ta240.fixture", "place failed"); return; }
        eRem.IsRemnant = true; eDead.Health = 0;
        int r240 = ctx.RandomNumbersIndex;
        var c240 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 240, friendlyUnits = 0, enemyUnits = 1, includeHero = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 2 };
        var r240a = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = c240, CommitRandom = true });
        R.Ok(r240a.Status == TargetStatus.Ok && SameRefs(r240a.Ordered, Arr(eB)) && r240a.RandomDraws == 0 && ctx.RandomNumbersIndex == r240,
            "pos.ta240.enemySideLowestAliveNonRemnant_eB5.beatsHero10_skipsRem1Dead0_tieKeepsEarlier", Code(r240a) + " heroes=" + hero0.Name + "/" + hero1.Name + " hp=" + hero0.Health + "/" + hero1.Health);
        // 并列：督军预置为 best，随从只有严格更小才替换 ⇒ hero1=5 时与 eB/eC 同血，督军胜
        hero1.Health = 5;
        var r240b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = c240 });
        R.Ok(r240b.Status == TargetStatus.Ok && SameRefs(r240b.Ordered, Arr(hero1)), "pos.ta240.tieKeepsInitialWarlord", Code(r240b));
        // 己方旗：CasterSeat0 friendly1 ⇒ 座位0 己侧；ownLow=1 胜 hero0=20（敌侧 eB=5 更小也无关）
        var c240f = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 240, friendlyUnits = 1, enemyUnits = 0 };
        var r240c = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = c240f });
        R.Ok(r240c.Status == TargetStatus.Ok && SameRefs(r240c.Ordered, Arr(ownLow)), "pos.ta240.friendlyFlagSeat0.",
            Code(r240c) + " target=ownLow expected");
        // CasterSeat1 friendly1（isPlayerCard=false ⇒ flag2=enemyUnits!=0=false ⇒ sideIdx1=施放者自己那侧）；hero1=5 vs eB/eC5 平手督军仍胜
        var r240d = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 1, CriteriaRow = c240f });
        R.Ok(r240d.Status == TargetStatus.Ok && SameRefs(r240d.Ordered, Arr(hero1)), "pos.ta240.casterSeat1FriendlyFlagSelectsSide1Wave3Rule", Code(r240d));
        // CasterSeat1 enemyUnits1（flag2=true ⇒ sideIdx0 对手侧）：对手侧 ownLow=1 最低
        var r240e = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 1, CriteriaRow = c240 });
        R.Ok(r240e.Status == TargetStatus.Ok && SameRefs(r240e.Ordered, Arr(ownLow)), "pos.ta240.casterSeat1EnemyFlagSelectsSide0Wave3Rule", Code(r240e));
        R.Ok(ctx.RandomNumbersIndex == r240, "pos.ta240.noRng", "rng=" + r240 + "->" + ctx.RandomNumbersIndex);
    }

    // ==================================================================================================
    //  RANDOM — maxTargets 裁剪：预览零 RNG / commit 无放回 k 次 / 池≤cap 不掷 / 1·6·7 确定性
    // ==================================================================================================
    static void SectionRandom(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ── method0 随机：预览零消耗 → commit 2 次无放回 ──
        var a = BuildArena(pool, SeedBase + 501);
        if (!ArenaReady(a)) { R.Ok(false, "random.method0.arena", "fixture"); return; }
        UnitState[] full = Arr(a.Hero0, a.Veh, a.Inf, a.Beast, a.InfB);
        var cap2 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 2, targetSelectMethod = 0 };
        int r0 = a.Ctx.RandomNumbersIndex, ev0 = a.Ctx.Events.Count; string world0 = BoardSig(a.Ctx, false); string fullSig0 = BoardSig(a.Ctx, true);
        var pre = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = cap2, CommitRandom = false });
        R.Ok(pre.Status == TargetStatus.NeedsRandomCommit && pre.Error == null && pre.RandomDraws == 0 && pre.Ordered != null && pre.Ordered.Count == 0
              && pre.PreCutCandidates != null && SameRefs(pre.PreCutCandidates, full), "random.method0.previewNeedsCommitPreCutFullPool", Code(pre));
        var pre2 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = cap2, CommitRandom = false });
        R.Ok(pre2.Status == TargetStatus.NeedsRandomCommit && SameRefs(pre2.PreCutCandidates, full) && a.Ctx.RandomNumbersIndex == r0 && a.Ctx.Events.Count == ev0 && BoardSig(a.Ctx, true) == fullSig0 && String.Equals(BoardSig(a.Ctx, false), world0),
            "random.method0.previewZeroRngZeroStateRepeatable", "rng=" + r0 + "->" + a.Ctx.RandomNumbersIndex + " events=" + ev0 + "->" + a.Ctx.Events.Count + " sameWorld=" + String.Equals(BoardSig(a.Ctx, false), world0) + " sameSig=" + (BoardSig(a.Ctx, true) == fullSig0));
        // 期望值按 ctx 预烧表逐格模拟：idx = RandomNumbers[cursor%100] % copy.Count，每次移除
        var copy = new List<UnitState>(full); var exp = new List<UnitState>(); int cursor = r0;
        for (int i = 0; i < 2; i++)
        {
            int idx = a.Ctx.RandomNumbers[cursor % a.Ctx.RandomNumbers.Length] % copy.Count; cursor++;
            exp.Add(copy[idx]); copy.RemoveAt(idx);
        }
        var got = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a.Ctx, CasterSeat = 0, CriteriaRow = cap2, CommitRandom = true });
        int unique = 0; foreach (var x in exp) if (HasRef(full, x)) unique++;
        R.Ok(got.Status == TargetStatus.Ok && got.Error == null && got.PreCutCandidates == null && SameRefs(got.Ordered, exp) && got.RandomDraws == 2,
            "random.method0.commitDraws2NoReplacementMatchesCtxTable", Code(got) + " exp=" + Names(exp));
        R.Ok(unique == 2 && !ReferenceEquals(exp[0], exp[1]) && a.Ctx.RandomNumbersIndex == r0 + 2 && BoardSig(a.Ctx, false) == world0,
            "random.method0.commitExactly2CursorAdvancesOnlyWorldStateUnchanged", "rng=" + r0 + "->" + a.Ctx.RandomNumbersIndex + " unique=" + unique + " sameWorld=" + (BoardSig(a.Ctx, false) == world0));

        // ── method4（cardTarget，原版落 default 随机）同样按 CommitRandom 分离 ──
        var a4 = BuildArena(pool, SeedBase + 502);
        if (ArenaReady(a4))
        {
            var tc4 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 2, targetSelectMethod = 4 };
            UnitState[] full4 = Arr(a4.Hero0, a4.Veh, a4.Inf, a4.Beast, a4.InfB);
            int r4 = a4.Ctx.RandomNumbersIndex; string sig4 = BoardSig(a4.Ctx, true);
            var p4 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a4.Ctx, CasterSeat = 0, CriteriaRow = tc4, CommitRandom = false });
            R.Ok(p4.Status == TargetStatus.NeedsRandomCommit && SameRefs(p4.PreCutCandidates, full4) && p4.RandomDraws == 0 && a4.Ctx.RandomNumbersIndex == r4 && BoardSig(a4.Ctx, true) == sig4,
                "random.method4.previewNeedsCommitZeroRng", Code(p4));
            var cp = new List<UnitState>(full4); var ex4 = new List<UnitState>(); int cur4 = r4;
            for (int i = 0; i < 2; i++) { int idx = a4.Ctx.RandomNumbers[cur4 % a4.Ctx.RandomNumbers.Length] % cp.Count; cur4++; ex4.Add(cp[idx]); cp.RemoveAt(idx); }
            var g4 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a4.Ctx, CasterSeat = 0, CriteriaRow = tc4, CommitRandom = true });
            R.Ok(g4.Status == TargetStatus.Ok && SameRefs(g4.Ordered, ex4) && g4.RandomDraws == 2 && a4.Ctx.RandomNumbersIndex == r4 + 2, "random.method4.commitSameAsDefaultRandom", Code(g4) + " exp=" + Names(ex4));
        }
        else R.Ok(false, "random.method4.arena", "fixture");

        // ── 池≤cap 不掷骰（method0 预览也不要求 commit）；cap0/负 不裁 ──
        var aE = BuildArena(pool, SeedBase + 503);
        if (ArenaReady(aE))
        {
            UnitState[] fullE = Arr(aE.Hero0, aE.Veh, aE.Inf, aE.Beast, aE.InfB);
            int rE = aE.Ctx.RandomNumbersIndex; string sigE = BoardSig(aE.Ctx, true);
            var eq5 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 5, targetSelectMethod = 0 };
            var re5 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = aE.Ctx, CasterSeat = 0, CriteriaRow = eq5, CommitRandom = false });
            R.Ok(re5.Status == TargetStatus.Ok && SameRefs(re5.Ordered, fullE) && re5.PreCutCandidates == null && re5.RandomDraws == 0 && aE.Ctx.RandomNumbersIndex == rE,
                "random.pool5Cap5.noTrimNoCommitNeededNoRng", Code(re5));
            var gt9 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 9, targetSelectMethod = 0 };
            var rgt9 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = aE.Ctx, CasterSeat = 0, CriteriaRow = gt9, CommitRandom = true });
            R.Ok(rgt9.Status == TargetStatus.Ok && SameRefs(rgt9.Ordered, fullE) && rgt9.RandomDraws == 0 && aE.Ctx.RandomNumbersIndex == rE, "random.pool5Cap9.commitTrueStillNoRng", Code(rgt9));
            var cap0 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 0, targetSelectMethod = 0 };
            var rc0 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = aE.Ctx, CasterSeat = 0, CriteriaRow = cap0, CommitRandom = false });
            R.Ok(rc0.Status == TargetStatus.Ok && SameRefs(rc0.Ordered, fullE) && rc0.RandomDraws == 0 && aE.Ctx.RandomNumbersIndex == rE, "random.cap0.notrim", Code(rc0));
            R.Ok(BoardSig(aE.Ctx, true) == sigE, "random.poolNotOverCap.zeroStateRng", "sameSig=" + (BoardSig(aE.Ctx, true) == sigE));
        }
        else R.Ok(false, "random.noTrim.arena", "fixture");

        // ── method1 highestAttack：非残骸在前 → 最高攻降序（稳定）→ Take N；零 RNG ──
        var a1 = BuildArena(pool, SeedBase + 504);
        if (ArenaReady(a1))
        {
            var m1c3 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = 3, targetSelectMethod = 1 };
            int r1 = a1.Ctx.RandomNumbersIndex; string sig1 = BoardSig(a1.Ctx, true);
            var rm1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a1.Ctx, CasterSeat = 0, CriteriaRow = m1c3, CommitRandom = false });
            UnitState[] want1 = Arr(a1.Veh, a1.Inf, a1.Beast);
            R.Ok(rm1.Status == TargetStatus.Ok && SameRefs(rm1.Ordered, want1) && rm1.RandomDraws == 0 && rm1.PreCutCandidates == null,
                "random.method1.highestAttackCap3_Veh3_Inf2_Beast1_stableTie", Code(rm1) + " want=" + Names(want1) + " attacks=Veh:" + a1.Veh.CurrentMeleeAttack + "/" + a1.Veh.CurrentRangeAttack + " Inf:" + a1.Inf.CurrentMeleeAttack + " Beast:" + a1.Beast.CurrentMeleeAttack + " InfB:" + a1.InfB.CurrentMeleeAttack + " Rem:" + a1.Rem.CurrentMeleeAttack);
            var m1c5 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = 5, targetSelectMethod = 1 };
            var rm1b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a1.Ctx, CasterSeat = 0, CriteriaRow = m1c5, CommitRandom = true });
            UnitState[] want1b = Arr(a1.Veh, a1.Inf, a1.Beast, a1.InfB, a1.Hero0);
            R.Ok(rm1b.Status == TargetStatus.Ok && SameRefs(rm1b.Ordered, want1b) && rm1b.RandomDraws == 0 && !HasRef(rm1b.Ordered, a1.Rem),
                "random.method1.remnantAtk2ForcedLast_hero0Atk0BeforeIt_cap5", Code(rm1b) + " want=" + Names(want1b));
            R.Ok(a1.Ctx.RandomNumbersIndex == r1 && BoardSig(a1.Ctx, true) == sig1, "random.method1.deterministicNeverNeedsCommitNoRng", "rng=" + r1 + "->" + a1.Ctx.RandomNumbersIndex + " sameSig=" + (BoardSig(a1.Ctx, true) == sig1));
        }
        else R.Ok(false, "random.method1.arena", "fixture");

        // ── method6 lowestHealth：CurrentIntrinsicHealth 升序（稳定）→ Take N；零 RNG ──
        var a6 = BuildArena(pool, SeedBase + 505);
        if (ArenaReady(a6))
        {
            a6.Hero0.Health = 10; a6.Veh.Health = 5; a6.Inf.Health = 5; a6.Beast.Health = 2; a6.InfB.Health = 7;
            var m6c3 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 3, targetSelectMethod = 6 };
            int r6 = a6.Ctx.RandomNumbersIndex; string sig6 = BoardSig(a6.Ctx, true);
            var rm6 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a6.Ctx, CasterSeat = 0, CriteriaRow = m6c3, CommitRandom = false });
            UnitState[] want6 = Arr(a6.Beast, a6.Veh, a6.Inf);
            R.Ok(rm6.Status == TargetStatus.Ok && SameRefs(rm6.Ordered, want6) && rm6.RandomDraws == 0 && rm6.PreCutCandidates == null,
                "random.method6.lowestCurrentIntrinsicHealthCap3_Beast2_Veh5_Inf5Stable", Code(rm6) + " want=" + Names(want6) + " hp=" + a6.Hero0.Health + "/" + a6.Veh.Health + "/" + a6.Inf.Health + "/" + a6.Beast.Health + "/" + a6.InfB.Health);
            var m6c4 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 4, targetSelectMethod = 6 };
            var rm6b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a6.Ctx, CasterSeat = 0, CriteriaRow = m6c4, CommitRandom = true });
            UnitState[] want6b = Arr(a6.Beast, a6.Veh, a6.Inf, a6.InfB);
            R.Ok(rm6b.Status == TargetStatus.Ok && SameRefs(rm6b.Ordered, want6b) && rm6b.RandomDraws == 0, "random.method6.cap4ascending_dropsHighestHealthHero10", Code(rm6b) + " want=" + Names(want6b));
            R.Ok(a6.Ctx.RandomNumbersIndex == r6 && BoardSig(a6.Ctx, true) == sig6, "random.method6.deterministicNoRng", "rng=" + r6 + "->" + a6.Ctx.RandomNumbersIndex + " sameSig=" + (BoardSig(a6.Ctx, true) == sig6));
        }
        else R.Ok(false, "random.method6.arena", "fixture");

        // ── method7 firstAdded：表头 N 原序；零 RNG ──
        var a7 = BuildArena(pool, SeedBase + 506);
        if (ArenaReady(a7))
        {
            var m7c2 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 2, targetSelectMethod = 7 };
            int r7 = a7.Ctx.RandomNumbersIndex; string sig7 = BoardSig(a7.Ctx, true);
            var rm7 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a7.Ctx, CasterSeat = 0, CriteriaRow = m7c2, CommitRandom = false });
            UnitState[] want7 = Arr(a7.Hero0, a7.Veh);
            R.Ok(rm7.Status == TargetStatus.Ok && SameRefs(rm7.Ordered, want7) && rm7.RandomDraws == 0 && rm7.PreCutCandidates == null, "random.method7.firstAddedCap2_firstTwoInPoolOrder", Code(rm7) + " want=" + Names(want7));
            var rm7b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = a7.Ctx, CasterSeat = 0, CriteriaRow = m7c2, CommitRandom = true });
            R.Ok(rm7b.Status == TargetStatus.Ok && SameRefs(rm7b.Ordered, want7) && rm7b.RandomDraws == 0 && a7.Ctx.RandomNumbersIndex == r7 && BoardSig(a7.Ctx, true) == sig7, "random.method7.commitTrueStillDeterministicNoRng", Code(rm7b));
        }
        else R.Ok(false, "random.method7.arena", "fixture");

        // ── ta110 也走同一公共裁剪：两邻居中随机取 1（预览零消耗；commit 1 次无放回，只推进游标）──
        var ad = BuildAdjacency(pool, SeedBase + 507);
        if (AdjacencyReady(ad))
        {
            var ta110cap1 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, maxTargets = 1, targetSelectMethod = 0 };
            int rd = ad.Ctx.RandomNumbersIndex, evd = ad.Ctx.Events.Count; string sigd = BoardSig(ad.Ctx, true), worldD = BoardSig(ad.Ctx, false);
            var pd = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ad.Ctx, CasterSeat = 0, Chosen = ad.Own[6], CriteriaRow = ta110cap1, CommitRandom = false });
            R.Ok(pd.Status == TargetStatus.NeedsRandomCommit && SameRefs(pd.PreCutCandidates, Arr(ad.Own[7], ad.Own[5])) && pd.RandomDraws == 0 && ad.Ctx.RandomNumbersIndex == rd && BoardSig(ad.Ctx, true) == sigd,
                "random.ta110.previewNeedsCommitRawAdjacentOrderZeroRng", Code(pd));
            int pick = ad.Ctx.RandomNumbers[rd % ad.Ctx.RandomNumbers.Length] % 2;
            UnitState expD = pick == 0 ? ad.Own[7] : ad.Own[5];
            var gd = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ad.Ctx, CasterSeat = 0, Chosen = ad.Own[6], CriteriaRow = ta110cap1, CommitRandom = true });
            R.Ok(gd.Status == TargetStatus.Ok && gd.Ordered.Count == 1 && ReferenceEquals(gd.Ordered[0], expD) && gd.RandomDraws == 1 && ad.Ctx.RandomNumbersIndex == rd + 1 && ad.Ctx.Events.Count == evd && BoardSig(ad.Ctx, false) == worldD,
                "random.ta110.commitOneDrawTableMod2OnlyCursorAdvances", Code(gd) + " exp=" + expD.Name + " rng=" + rd + "->" + ad.Ctx.RandomNumbersIndex);
        }
        else R.Ok(false, "random.ta110.adjacency", "fixture");
    }

    // ==================================================================================================
    //  PURITY — 只读查询（含预览 NeedsRandomCommit 与确定性裁剪）前后指纹
    // ==================================================================================================
    static void SectionPurity(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var a = BuildAdjacency(pool, SeedBase + 701);
        if (!AdjacencyReady(a)) { R.Ok(false, "purity.adjacency", "fixture"); return; }
        var ctx = a.Ctx;
        ResetMine();
        string before = BoardSig(ctx, true); string beforeNoRng = BoardSig(ctx, false);
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        Type ht = FindHostCounterType();
        int w0 = HostInt(ht, "WarnCount"), e0 = HostInt(ht, "ErrorCount");
        bool countersAvailable = ht != null && w0 >= 0 && e0 >= 0;

        // 纯查询体：随机档只预览（false），确定性档 false/true，直接档，筛选档，失败/Indeterminate 档 —— 全都不得消耗 RNG/改状态。
        var cRand = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 3, targetSelectMethod = 0 };
        var rPre = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = cRand, CommitRandom = false });
        var cDet1 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 3, targetSelectMethod = 1 };
        var rDet1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = cDet1, CommitRandom = true });
        var cDet6 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 3, targetSelectMethod = 6 };
        var rDet6 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = cDet6, CommitRandom = true });
        var cDet7 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 2, targetSelectMethod = 7 };
        var rDet7 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = cDet7, CommitRandom = false });
        var r30 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = Row(30), Chosen = a.Foe[2], CommitRandom = true });
        var r220 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = Row(220), Chosen = a.Own[1], CommitRandom = true });
        var r20 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = a.Own[2], Chosen = a.Own[3], CriteriaRow = Row(20), CommitRandom = true });
        var c120 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 120, maxTargets = 1, targetSelectMethod = 5 };
        var r120 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ActingCard = a.Own[6], CriteriaRow = c120, CommitRandom = true });
        var c240 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 240, enemyUnits = 1 };
        var r240 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = c240, CommitRandom = true });
        var c90 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, keywordFilter = KwVeh };
        var r90 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, Chosen = a.Own[6], CriteriaRow = c90 });
        var r90empty = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, Chosen = a.Own[0], CriteriaRow = c90 });
        var c110 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 };
        var r110 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, Chosen = a.Own[6], CriteriaRow = c110 });
        var r110none = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, Chosen = null, CriteriaRow = c110 });
        var rUnsup = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = Row(0), CommitRandom = true });
        var rBadMethod = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, maxTargets = 2, targetSelectMethod = 3 }, CommitRandom = true });
        var rIndet = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, traitsFilter = 999 }, CommitRandom = true });
        // 对照：确实走到了预览/确定性/直接/筛选（不是空跑）
        R.Ok(rPre.Status == TargetStatus.NeedsRandomCommit && rPre.PreCutCandidates != null && rPre.PreCutCandidates.Count == 9 && rDet1.Status == TargetStatus.Ok && rDet1.RandomDraws == 0
              && rDet6.Status == TargetStatus.Ok && rDet7.Status == TargetStatus.Ok && r30.Status == TargetStatus.Ok && r220.Status == TargetStatus.Ok && r20.Status == TargetStatus.Ok
              && r120.Status == TargetStatus.Ok && r240.Status == TargetStatus.Ok && r90.Status == TargetStatus.Ok && r90empty.Status == TargetStatus.Empty && r110.Status == TargetStatus.Ok && r110none.Status == TargetStatus.Empty
              && rUnsup.Status == TargetStatus.Unsupported && rBadMethod.Status == TargetStatus.Unsupported && rIndet.Status == TargetStatus.Indeterminate,
            "purity.batteryReachedEveryStatus", "preStatus=" + rPre.Status + " preN=" + (rPre.PreCutCandidates == null ? -1 : rPre.PreCutCandidates.Count) + " det1=" + rDet1.Status + "/" + rDet1.Ordered.Count + " det6=" + rDet6.Status + "/" + rDet6.Ordered.Count + " det7=" + rDet7.Status + "/" + rDet7.Ordered.Count + " r30=" + r30.Status + " r220=" + r220.Status + " r20=" + r20.Status + " r120=" + r120.Status + " r240=" + r240.Status + " r90=" + r90.Status + "/" + r90empty.Status + " r110=" + r110.Status + "/" + r110none.Status + " unsup=" + rUnsup.Status + "/" + rBadMethod.Status + " indet=" + rIndet.Status);

        string after = BoardSig(ctx, true); string afterNoRng = BoardSig(ctx, false);
        int w1 = HostInt(ht, "WarnCount"), e1 = HostInt(ht, "ErrorCount");
        R.Ok(before == after && beforeNoRng == afterNoRng && ctx.RandomNumbersIndex == rng0 && ctx.Events.Count == ev0, "purity.boardEventsRngUnchanged", "sigLen=" + before.Length + " events=" + ev0 + "->" + ctx.Events.Count + " rng=" + rng0 + "->" + ctx.RandomNumbersIndex + " sameSig=" + (before == after));
        R.Ok(ZeroCounts(), "purity.atomKitCountersAllZeroNoDrift", Counters());
        if (countersAvailable) R.Ok(w1 == w0 && e1 == e0, "purity.hostLogCountersZeroNewWarningsErrors", "warn=" + w0 + "->" + w1 + " err=" + e0 + "->" + e1);
        else R.Ok(ctx.Events.Count == ev0 && before == after, "purity.unityHostLogCounterUnavailable.fallbackCtxEvents", "ownerprobeHostCounters=unavailable(Editor); ctxEvents=" + ev0 + "->" + ctx.Events.Count + "; new Core has no Debug/ctx.Log (static scan in REPORT)");
        ResetMine();
    }

    // ==================================================================================================
    //  NEG — 稳定失败码 / 三值 null Indeterminate / 未开放 ta·method·flag / P0 兼容码 / 直返不受裁剪
    // ==================================================================================================
    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var a = BuildArena(pool, SeedBase + 601);
        if (!ArenaReady(a)) { R.Ok(false, "neg.arena", "fixture"); return; }
        var ctx = a.Ctx;
        int rng0 = ctx.RandomNumbersIndex; string sig0 = BoardSig(ctx, true);
        UnitTargetRequest rnull = null;
        var n0 = RuleCore.ResolveUnitTargets(rnull);
        R.Ok(n0 != null && n0.Status == TargetStatus.InvalidRequest && n0.Error == "request_null" && n0.Ordered != null && n0.Ordered.Count == 0 && n0.RandomDraws == 0, "neg.requestNull.invalidRequest", Code(n0));
        var n1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = null, CasterSeat = 0, CriteriaRow = Row(30), Chosen = a.Veh });
        R.Ok(n1.Status == TargetStatus.InvalidRequest && n1.Error == "ctx_null", "neg.ctxNull.invalidRequest", Code(n1));
        var n2 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 2, CriteriaRow = Row(30), Chosen = a.Veh });
        R.Ok(n2.Status == TargetStatus.InvalidRequest && n2.Error == "caster_seat_invalid", "neg.casterSeat2.invalidRequest", Code(n2));
        var n3 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = null, Chosen = a.Veh });
        R.Ok(n3.Status == TargetStatus.Unsupported && n3.Error == "criteria_row_missing", "neg.criteriaRowNull.unsupported", Code(n3));

        // 未开放 ta（含 ta10/ta240 的 P0 B504 兼容退化零侧旗码）
        int[] badTas = { 0, 130, 140, 150, 180, 230, 999, -1 };
        string[] badCodes = { "ta0_any_not_opened_p0", "ta_not_opened_p0:130", "ta_not_opened_p0:140", "ta_not_opened_p0:150", "ta_not_opened_p0:180", "ta_not_opened_p0:230", "ta_not_opened_p0:999", "ta_unknown" };
        for (int i = 0; i < badTas.Length; i++)
        {
            var rr = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = a.Inf, Chosen = a.Veh, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = badTas[i], friendlyUnits = 1, enemyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1, maxTargets = 1, targetSelectMethod = 0 }, CommitRandom = true });
            R.Ok(rr.Status == TargetStatus.Unsupported && rr.Error == badCodes[i] && rr.Ordered != null && rr.Ordered.Count == 0 && rr.PreCutCandidates == null && rr.RandomDraws == 0, "neg.unsupported.ta" + badTas[i], Code(rr));
        }
        var compat10 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, includeHero = 1 }, CommitRandom = true });
        R.Ok(compat10.Status == TargetStatus.Unsupported && compat10.Error == "ta_not_opened_p0:10" && compat10.RandomDraws == 0, "neg.compat.ta10ZeroSideFlagsKeepP0Code", Code(compat10) + " (P0 B504 old negative shape)");
        var compat240 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = Row(240), CommitRandom = true });
        R.Ok(compat240.Status == TargetStatus.Unsupported && compat240.Error == "ta_not_opened_p0:240" && compat240.RandomDraws == 0, "neg.compat.ta240ZeroSideFlagsKeepP0Code", Code(compat240) + " (P0 B504 old negative shape)");

        // 未证 targetSelectMethod 2/3/5/8/-1 ⇒ Unsupported（即使 maxTargets 不需要实际截断也先按形状拒）
        int[] badMethods = { 2, 3, 5, 8, -1 };
        for (int i = 0; i < badMethods.Length; i++)
        {
            int m = badMethods[i];
            var rr = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 2, targetSelectMethod = m }, CommitRandom = true });
            R.Ok(rr.Status == TargetStatus.Unsupported && rr.Error == "target_select_method_unsupported:" + m && rr.Ordered.Count == 0 && rr.PreCutCandidates == null && rr.RandomDraws == 0, "neg.methodUnsupported." + m, Code(rr));
        }
        var m2dormant = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 10, targetSelectMethod = 2 }, CommitRandom = false });
        R.Ok(m2dormant.Status == TargetStatus.Unsupported && m2dormant.Error == "target_select_method_unsupported:2", "neg.method2.poolBelowCapStillUnsupportedShape", Code(m2dormant));
        var m5ta90 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, Chosen = a.Beast, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, keywordFilter = KwBeast, maxTargets = 1, targetSelectMethod = 5 }, CommitRandom = true });
        R.Ok(m5ta90.Status == TargetStatus.Unsupported && m5ta90.Error == "target_select_method_unsupported:5", "neg.method5.onTa90Unsupported", Code(m5ta90));
        var sel = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, maxTargets = 2, selectFromChooseResolution = 1 }, CommitRandom = true });
        R.Ok(sel.Status == TargetStatus.Unsupported && sel.Error == "select_from_choose_resolution_not_supported", "neg.selectFromChooseResolution.unsupported", Code(sel));
        var excl = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, excludeEnchantments = new int[] { 12345 } } });
        R.Ok(excl.Status == TargetStatus.Unsupported && excl.Error == "exclude_enchantments_not_mapped", "neg.excludeEnchantmentsNonEmpty.unsupported", Code(excl));
        var badFlags = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 2, includeHero = 1 } });
        R.Ok(badFlags.Status == TargetStatus.Unsupported && badFlags.Error == "ta10_side_flags_invalid", "neg.ta10.badSideFlag2.unsupported", Code(badFlags));

        // ta120：必须显式 ActingCard；不在棋盘且无 OwnerSeat ⇒ InvalidRequest
        var t120a = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = a.Inf, ActingCard = null, CriteriaRow = Row(120) });
        R.Ok(t120a.Status == TargetStatus.InvalidRequest && t120a.Error == "ta120_requires_acting_card", "neg.ta120.missingActingCard.notThisCardFallback", Code(t120a));
        var offActor = new UnitState(ctx.NewInstance(FakeUnit("B507_OFF_ACTOR", 1, 1, 0, KwInf)), false);
        var t120b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = a.Inf, ActingCard = offActor, CriteriaRow = Row(120) });
        R.Ok(t120b.Status == TargetStatus.InvalidRequest && t120b.Error == "ta120_acting_card_not_located", "neg.ta120.actingCardOffBoardNoOwnerSeat.invalidRequest", Code(t120b));

        // 三值谓词 null ⇒ Indeterminate（不部分保留、不当作 false/空/O
        var i10 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 0, traitsFilter = 999 }, CommitRandom = true });
        R.Ok(i10.Status == TargetStatus.Indeterminate && i10.Error == "criteria_indeterminate" && !string.IsNullOrEmpty(i10.Detail) && i10.Ordered != null && i10.Ordered.Count == 0 && i10.PreCutCandidates == null && i10.RandomDraws == 0, "neg.indeterminate.ta10.traitsFilterUnknown", Code(i10));
        var i90 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, Chosen = a.Inf, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, traitsFilter = 999 } });
        R.Ok(i90.Status == TargetStatus.Indeterminate && i90.Error == "criteria_indeterminate" && i90.Ordered.Count == 0 && !string.IsNullOrEmpty(i90.Detail), "neg.indeterminate.ta90.traitsFilterUnknown", Code(i90));
        var offChosen = new UnitState(ctx.NewInstance(FakeUnit("B507_OFF_CHOSEN", 1, 3, 0, KwBeast)), false);
        var i90b = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, Chosen = offChosen, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 90, friendlyUnits = 1, includeMinions = 1, keywordFilter = KwBeast } });
        R.Ok(i90b.Status == TargetStatus.Indeterminate && i90b.Error == "criteria_indeterminate" && i90b.Ordered.Count == 0, "neg.indeterminate.ta90.chosenNotOnAnyBoardSideUnknown", Code(i90b));
        var adj = BuildAdjacency(pool, SeedBase + 602);
        if (AdjacencyReady(adj))
        {
            var i110 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = adj.Ctx, CasterSeat = 0, Chosen = adj.Own[6], CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, traitsFilter = 999 } });
            R.Ok(i110.Status == TargetStatus.Indeterminate && i110.Error == "criteria_indeterminate" && i110.Ordered.Count == 0 && !string.IsNullOrEmpty(i110.Detail), "neg.indeterminate.ta110.traitsFilterUnknownNoPartial", Code(i110));
            var dNull = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = adj.Ctx, CasterSeat = 0, Chosen = null, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 } });
            R.Ok(dNull.Status == TargetStatus.Empty && dNull.Ordered.Count == 0 && dNull.Error == null, "neg.ta110.nullAnchor.empty", Code(dNull));
            // 会话510 原版口径：ta110 不再以 !Chosen.IsAlive 前置判空——锚点已死但仍在棋盘列表 ⇒ 照原版取相邻友方（右翼锚6：先外 slot7 后内 slot5），零 RNG、不筛死活。
            adj.Own[6].Health = 0;
            var deadAnchorCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 110, friendlyUnits = 1, includeHero = 1, includeMinions = 1, includeRemnants = 1 };
            var dDead = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = adj.Ctx, CasterSeat = 0, Chosen = adj.Own[6], CriteriaRow = deadAnchorCriteria });
            // 真正 Empty 负例：把锚点从棋盘数组移除（不在列表）后才无相邻可解，仍 Ok/Empty 语义：Empty、空表、零 RNG、无错误。
            adj.Ctx.Players[0].Board[6] = null;
            var dRemoved = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = adj.Ctx, CasterSeat = 0, Chosen = adj.Own[6], CriteriaRow = deadAnchorCriteria });
            R.Ok(dDead.Status == TargetStatus.Ok && dDead.Error == null && dDead.Ordered != null && dDead.Ordered.Count == 2 && SameRefs(dDead.Ordered, Arr(adj.Own[7], adj.Own[5])) && dDead.RandomDraws == 0 && dDead.PreCutCandidates == null
                && dRemoved.Status == TargetStatus.Empty && dRemoved.Error == null && dRemoved.Ordered != null && dRemoved.Ordered.Count == 0 && dRemoved.RandomDraws == 0,
                "orig.ta110.deadAnchorStillInBoardList.okOuterThenInner.removedFromBoard.empty", "dead=" + Code(dDead) + " | removed=" + Code(dRemoved));
        }
        else R.Ok(false, "neg.adjacency", "fixture");

        // 直返档不受 maxTargets / method / select / 筛选影响（I4）：ta30/ta220 仍单元素同引用
        var direct = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, friendlyUnits = 1, includeHero = 0, includeMinions = 1, includeRemnants = 0, includeSelf = 1, keywordFilter = KwBeast, traitsFilter = 999, maxTargets = 1, targetSelectMethod = 5, selectFromChooseResolution = 1 };
        var r30 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = a.Inf, CriteriaRow = direct, Chosen = a.EVeh, CommitRandom = true });
        R.Ok(r30.Status == TargetStatus.Ok && r30.Error == null && r30.Ordered.Count == 1 && ReferenceEquals(r30.Ordered[0], a.EVeh) && r30.RandomDraws == 0 && r30.PreCutCandidates == null, "neg.direct.ta30.enemyVehicleChosenStillDirectDespiteAllFiltersCapMethod5", Code(r30));
        var direct220 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 220, friendlyUnits = 1, includeMinions = 1, maxTargets = 2, targetSelectMethod = 2, selectFromChooseResolution = 1 };
        var r220 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = direct220, Chosen = a.Rem, CommitRandom = true });
        R.Ok(r220.Status == TargetStatus.Ok && r220.Ordered.Count == 1 && ReferenceEquals(r220.Ordered[0], a.Rem) && r220.RandomDraws == 0, "neg.direct.ta220.directEvenMax2Method2", Code(r220));
        var r220n = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = a.Veh, CriteriaRow = direct220, Chosen = null });
        R.Ok(r220n.Status == TargetStatus.Empty && r220n.Ordered.Count == 0, "neg.direct.ta220.chosenNull.empty", Code(r220n));

        R.Ok(ctx.RandomNumbersIndex == rng0 && BoardSig(ctx, true) == sig0 && ctx.Events.Count == 8, "neg.allFailuresZeroRngZeroState", "rng=" + rng0 + "->" + ctx.RandomNumbersIndex + " sameSig=" + (BoardSig(ctx, true) == sig0) + " events=" + ctx.Events.Count);
        R.Ok(ZeroCounts(), "neg.zeroAtomCounters", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  Run
    // ==================================================================================================
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            var truthAsset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(CardAbilitiesTruth.ResourcePath);
            CardAbilitiesTruth.FileDto truthFile = truthAsset != null ? UnityEngine.JsonUtility.FromJson<CardAbilitiesTruth.FileDto>(truthAsset.text) : null;
            R.Ok(pool != null && pool.Count == 1142, "data.host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count == 1351 && truthFile != null && truthFile.cards != null && truthFile.cards.Length == 1351, "data.host.truth.loaded", "count=" + CardAbilitiesTruth.Count + " fileCards=" + (truthFile == null || truthFile.cards == null ? -1 : truthFile.cards.Length));
            if (pool == null || pool.Count == 0 || truthFile == null || truthFile.cards == null) { R.Finish(); return; }
            var truthCards = truthFile.cards;
            R.Section("DATA", delegate { SectionData(R, truthCards); });
            R.Section("POS", delegate { PosTa10(R, pool); PosTa90(R, pool); PosTa110(R, pool); PosTa120_240(R, pool); });
            R.Section("RANDOM", delegate { SectionRandom(R, pool); });
            R.Section("NEG", delegate { SectionNeg(R, pool); });
            R.Section("PURITY", delegate { SectionPurity(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
