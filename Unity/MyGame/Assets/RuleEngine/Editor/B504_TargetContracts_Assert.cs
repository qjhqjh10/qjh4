// B504_TargetContracts_Assert.cs — 会话498 · 目标合同 P0（只读投影 + 纯查询）的 Editor 断言
//   被测 = 新文件 Core/RuleCore.TargetContracts.cs（唯一调用者就是本断言；产品/旧 owner 运行期零调用点）。
//   分组：DATA（真卡池 + live truth 读数：手牌门/主动门覆盖、条件合并、ca 分诊）
//         GOLD（GOF72 新 truth gate ↔ 旧原子选靶投影/PlayTargetPool 黄金回归；旧 API 引用原样）
//         POS （手牌 ta10 正例 · 主动 ta10/ta20/cond · targeted=0 休眠 · asIfOnBoard · 纯查询前后指纹）
//         NEG （null/缺数据/未知 ca/未支持形状的稳定失败码；条件拆掉/三值 null 负对照；零随机零写）
//   ⚠️ 本文件只是 ownerprobe/Unity Editor 内环断言，不是真 Player/渲染验收；不改 truth/engine/旧断言/旧 owner。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;

public static class B504_TargetContracts_Assert
{
    const string Tag = "B504CONTRACT";
    const int SeedBase = 504000;
    const int KwInf = 5, KwVeh = 10, KwBeast = 35;

    // DATA 期望（会话498 运行期实测：主池 cards_engine v50 1,142 + hidden_card_variants.json 27 张）
    static readonly string[] HandMissingIds =
    {
        "0d2874f3b124db2408e2c52ae47e5e0e", "6b18f49379aca9742894111f7ed409c7", "74480125107476f498ab284871b20401", "7710974b1e108d243a399ed127674ad4",
        "7ae784e51720db24985842a91f91ad6d", "b2f3624dc0fdad84d9eacd4a3a3ff8ea", "e09280c7545371941b57dc0cc813012f", "fbdc291f3a847a846905c46fe98de618",
    };
    static readonly string[] HandHiddenIds = { "2c2866efa62a21a49bbd4691eff428ec", "SAU48", "f70efd9867a9cf3458b722aeaf2982bc" };
    static readonly string[] ActiveMissingIds =
    {
        "b5ee585c2678220478c4aed4893f4cc4", "d1a037ffd7c538c4aae209e1708aef13", "ec0d25faeb266ea4eaec41ae72b8d8ad",
    };
    static readonly string[] ActiveHiddenIds =   // ordinal 排序（断言里 Sort(Ordinal) 后逐字比）
    {
        "66486b3f61682ab42ba2ce0fa921002f", "b3a0be3e80b938144ba9364714823062", "b5eedae31b83f564baba23db311c9112", "bd6baa4e586791244a25861a52dfab02", "edb0fd16ad0760e47b4b37737f3e60bd",
    };
    const string HiddenPlainId = "bf538271ab431244399a01e3ba3a103f";

    // ── 原子引擎 kit 计数（与 B503 同一组只读 ForTest 口）──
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
    //  夹具（全部 id 带 B504_ 前缀；棋盘格位避开 WarlordSlot=4）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B504_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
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
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B504_HERO0") }, new List<CardDef> { Hero("B504_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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

    /// <summary>标准对局棋盘（与 B500 同形）：己方 0=Vehicle·1=Infantry·2空·3=残骸·4=督军·5=Beast·6=Infantry2；敌方 0=Infantry·1=Beast·2=Vehicle·3=残骸·4=督军。</summary>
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
        a.Veh = PlaceReady(a.Ctx, 0, 0, FakeUnit("B504_OWN_VEH", 3, 6, 1, KwVeh));
        a.Inf = PlaceReady(a.Ctx, 0, 1, FakeUnit("B504_OWN_INF", 2, 4, 1, KwInf));
        a.Rem = PlaceReady(a.Ctx, 0, 3, FakeUnit("B504_OWN_REMNANT", 2, 2, 0, KwInf));
        a.Beast = PlaceReady(a.Ctx, 0, 5, FakeUnit("B504_OWN_BEAST", 1, 3, 0, KwBeast));
        a.InfB = PlaceReady(a.Ctx, 0, 6, FakeUnit("B504_OWN_INF2", 1, 4, 0, KwInf));
        a.EInf = PlaceReady(a.Ctx, 1, 0, FakeUnit("B504_FOE_INF", 2, 4, 1, KwInf));
        a.EBeast = PlaceReady(a.Ctx, 1, 1, FakeUnit("B504_FOE_BEAST", 2, 3, 0, KwBeast));
        a.EVeh = PlaceReady(a.Ctx, 1, 2, FakeUnit("B504_FOE_VEH", 3, 5, 1, KwVeh));
        a.ERem = PlaceReady(a.Ctx, 1, 3, FakeUnit("B504_FOE_REMNANT", 2, 2, 0, KwInf));
        a.Hero0 = a.Ctx.Players[0].Warlord;
        a.Hero1 = a.Ctx.Players[1].Warlord;
        if (a.Rem != null) a.Rem.IsRemnant = true;
        if (a.ERem != null) a.ERem.IsRemnant = true;
        return a;
    }
    static bool ArenaReady(Arena a)
    {
        return a != null && a.Ctx != null && a.Veh != null && a.Inf != null && a.Rem != null && a.Beast != null && a.InfB != null
            && a.EInf != null && a.EBeast != null && a.EVeh != null && a.ERem != null && a.Hero0 != null && a.Hero1 != null
            && a.Rem.IsRemnant && a.Rem.IsAlive && a.ERem.IsRemnant && a.ERem.IsAlive && a.Veh.IsAlive && a.Inf.IsAlive && a.Beast.IsAlive && a.InfB.IsAlive;
    }

    static PickGateSpec CopyGate(PickGateSpec g)
    {
        if (g == null) return null;
        return new PickGateSpec
        {
            Channel = g.Channel, Authority = g.Authority, TargetedFlag = g.TargetedFlag, HasCriteria = g.HasCriteria, Criteria = g.Criteria,
            GateCond = g.GateCond, ConditionColumnUnknown = g.ConditionColumnUnknown, AbilityObject = g.AbilityObject, CasterIsTacticLike = g.CasterIsTacticLike,
            SourceCardId = g.SourceCardId, Provenance = g.Provenance, RawMarker = g.RawMarker,
        };
    }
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
    static bool SameMembers(IReadOnlyList<UnitState> a, IReadOnlyList<UnitState> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++) if (!HasRef(b, a[i])) return false;
        for (int i = 0; i < b.Count; i++) if (!HasRef(a, b[i])) return false;
        return true;
    }
    static string Names(IReadOnlyList<UnitState> xs)
    {
        if (xs == null) return "null";
        var sb = new StringBuilder();
        for (int i = 0; i < xs.Count; i++) { if (i > 0) sb.Append('/'); sb.Append(xs[i] == null ? "<null>" : xs[i].Name); }
        return sb.ToString();
    }
    static string Code(PickGateResult r)
    {
        if (r == null) return "result=null";
        return "decision=" + r.Decision + " error=" + (r.Error ?? "null") + " n=" + (r.Candidates == null ? -1 : r.Candidates.Count) + " cands=" + Names(r.Candidates);
    }
    static string TargetCode(UnitTargetResolution r)
    {
        if (r == null) return "result=null";
        return "status=" + r.Status + " error=" + (r.Error ?? "null") + " n=" + (r.Ordered == null ? -1 : r.Ordered.Count) + " draws=" + r.RandomDraws + " ordered=" + Names(r.Ordered);
    }
    static string CaCode(CaScopeResult r)
    {
        if (r == null) return "result=null";
        return "status=" + r.Status + " error=" + (r.Error ?? "null") + " cards=" + (r.Cards == null ? -1 : r.Cards.Count) + " draws=" + r.RandomDraws + " choice=" + r.ProducesChoiceSet;
    }

    // ── 纯查询指纹：棋盘/手牌/能量/事件/RNG 游标 ──
    static string UnitSig(UnitState u)
    {
        if (u == null) return "-";
        return u.Name + " hp=" + u.Health + "/" + u.MaxHealth + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor
            + " kw=" + (u.Keywords != null ? u.Keywords.Count : -1) + " tb=" + (u.TempBuffs != null ? u.TempBuffs.Count : -1)
            + " te=" + (u.TraitEffects != null ? u.TraitEffects.Count : -1) + " ex=" + (u.Exhausted ? 1 : 0)
            + " po=" + u.PlayOrder + " own=" + u.OwnerSeat + " alive=" + (u.IsAlive ? 1 : 0) + " rem=" + (u.IsRemnant ? 1 : 0);
    }
    static string BoardSig(BattleContext ctx)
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
        sb.Append("ev=").Append(ctx.Events.Count).Append(" rng=").Append(ctx.RandomNumbersIndex).Append(" active=").Append(ctx.Active).Append(" turn=").Append(ctx.Turn);
        return sb.ToString();
    }
    // ownerprobe 宿主日志计数（只读、可选反射；Unity Editor 无此类型 ⇒ -1）。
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
    //  DATA — 全池实测读数 + ca 分诊表
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool, CardAbilitiesTruth.CardDto[] truthCards, List<CardDef> hidden)
    {
        ResetMine();
        var truthById = new Dictionary<string, CardAbilitiesTruth.CardDto>(StringComparer.Ordinal);
        for (int i = 0; i < truthCards.Length; i++)
        {
            var tc = truthCards[i];
            if (tc == null || string.IsNullOrEmpty(tc.id)) continue;
            if (!truthById.ContainsKey(tc.id)) truthById.Add(tc.id, tc);
        }
        var mainById = new Dictionary<string, CardDef>(StringComparer.Ordinal);
        for (int i = 0; i < pool.Count; i++) { var c = pool[i]; if (c != null && !string.IsNullOrEmpty(c.Id) && !mainById.ContainsKey(c.Id)) mainById.Add(c.Id, c); }
        var hiddenById = new Dictionary<string, CardDef>(StringComparer.Ordinal);
        for (int i = 0; i < hidden.Count; i++) { var c = hidden[i]; if (c != null && !string.IsNullOrEmpty(c.Id) && !hiddenById.ContainsKey(c.Id)) hiddenById.Add(c.Id, c); }
        R.Ok(mainById.Count == 1142 && hidden.Count == 27, "data.host.idMaps", "main=" + mainById.Count + " hidden=" + hidden.Count);

        // ---------------- 手牌卡级门：truth targeted=1 全量 vs 运行期投影 ----------------
        int truthT1 = 0;
        for (int i = 0; i < truthCards.Length; i++) if (truthCards[i] != null && truthCards[i].targeted == 1) truthT1++;
        R.Ok(truthT1 == 257 && truthCards.Length == 1351, "data.hand.truthTargeted1", "truthCards=" + truthCards.Length + " targeted1=" + truthT1);

        int mainTrueAll = 0, mainExp = 0, mainGot = 0, mainBad = 0, mainCond = 0, mainKw = 0, mainTrait = 0, mainMax = 0, mainSelf = 0, mainTa10 = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            PickGateSpec g; bool ok = RuleCore.TryGetCardPickGate(c, out g);
            if (ok) mainTrueAll++;
            CardAbilitiesTruth.CardDto tc;
            bool exp = !string.IsNullOrEmpty(c.Id) && truthById.TryGetValue(c.Id, out tc) && tc.targeted == 1;
            if (exp)
            {
                mainExp++;
                if (!ok || g == null) { mainBad++; continue; }
                mainGot++;
                if (g.Channel != PickChannel.HandCardPlay || g.Authority != PickAuthority.TruthCardGate || g.TargetedFlag != 1 || !g.HasCriteria || g.Criteria == null) { mainBad++; continue; }
                if (g.Criteria.TargetsAffected == 10) mainTa10++;
                if (g.GateCond != null) mainCond++;
                if (g.Criteria.KeywordFilter > 0) mainKw++;
                if (g.Criteria.TraitsFilter > 0) mainTrait++;
                if (g.Criteria.MaxTargets > 0) mainMax++;
                if (g.Criteria.IncludeSelf > 0) mainSelf++;
            }
            else
            {
                if (ok && (g == null || g.TargetedFlag != 0)) mainBad++;     // 非 truth targeted 的卡不得被投影成要点选
            }
        }
        R.Ok(mainExp == 246 && mainGot == 246 && mainBad == 0, "data.hand.mainPool.targeted1Projected246", "expected=" + mainExp + " got=" + mainGot + " bad=" + mainBad);
        R.Ok(mainTrueAll == 1142, "data.hand.mainPool.gateTruthTrueForAll1142", "true=" + mainTrueAll + " pool=" + pool.Count);
        R.Ok(mainTa10 == 246, "data.hand.mainPool.allTa10", "ta10=" + mainTa10);
        R.Ok(mainCond == 10 && mainKw == 9 && mainTrait == 6 && mainMax == 2 && mainSelf == 1, "data.hand.mainPool.criteriaFieldsKept",
            "cond=" + mainCond + " keywordFilter>0=" + mainKw + " traitsFilter>0=" + mainTrait + " maxTargets>0=" + mainMax + " includeSelf>0=" + mainSelf);

        // 隐藏变体：27 张里带 engineRow 的 14 张由主 Parse 挂载；手牌 targeted=1 恰 3 张。
        int hiddenGateTrue = 0, hiddenT1 = 0, hiddenBad = 0, hiddenCond = 0, hiddenKw = 0, hiddenTrait = 0, hiddenMax = 0, hiddenSelf = 0;
        var hiddenT1Ids = new List<string>();
        for (int i = 0; i < hidden.Count; i++)
        {
            var c = hidden[i]; if (c == null) continue;
            PickGateSpec g; bool ok = RuleCore.TryGetCardPickGate(c, out g);
            if (!ok) continue;
            hiddenGateTrue++;
            if (g == null || g.TargetedFlag != 1) continue;
            hiddenT1++; hiddenT1Ids.Add(c.Id ?? "");
            if (g.Channel != PickChannel.HandCardPlay || g.Authority != PickAuthority.TruthCardGate || !g.HasCriteria || g.Criteria == null || g.Criteria.TargetsAffected != 10) { hiddenBad++; continue; }
            if (g.GateCond != null) hiddenCond++;
            if (g.Criteria.KeywordFilter > 0) hiddenKw++;
            if (g.Criteria.TraitsFilter > 0) hiddenTrait++;
            if (g.Criteria.MaxTargets > 0) hiddenMax++;
            if (g.Criteria.IncludeSelf > 0) hiddenSelf++;
        }
        hiddenT1Ids.Sort(StringComparer.Ordinal);
        string gotHidden = string.Join(",", hiddenT1Ids.ToArray());
        string wantHidden = string.Join(",", HandHiddenIds);
        // 27 张 hidden CardDef 的 TryGetCardPickGate 全 true：14 张带 engineRow（结构化，其中 3 张 targeted=1）+ 13 张空槽基础壳（raw targeted=0 ⇒ NoPickNeeded）。
        R.Ok(hiddenGateTrue == 27 && hiddenT1 == 3 && hiddenBad == 0 && gotHidden == wantHidden, "data.hand.hiddenVariants.targeted1Projected3",
            "gateTrue=" + hiddenGateTrue + "(14structured+13basicTargeted0) targeted1=" + hiddenT1 + " bad=" + hiddenBad + " ids=" + gotHidden);
        R.Ok(hiddenCond == 0 && hiddenKw == 0 && hiddenTrait == 0 && hiddenMax == 0 && hiddenSelf == 0, "data.hand.hiddenVariants.dormantFieldsMeasured",
            "cond=" + hiddenCond + " kw=" + hiddenKw + " trait=" + hiddenTrait + " max=" + hiddenMax + " self=" + hiddenSelf);

        // 缺失清单：truth targeted=1 但在主池与 hidden(engineRow) 都拿不到门 ⇒ 必须逐条 false + Unsupported。
        var handMissing = new List<string>(); int missingAllFalse = 0, missingUnsupported = 0;
        for (int i = 0; i < truthCards.Length; i++)
        {
            var tc = truthCards[i]; if (tc == null || tc.targeted != 1 || string.IsNullOrEmpty(tc.id)) continue;
            PickGateSpec g = null; bool got = false;
            CardDef mc;
            if (mainById.TryGetValue(tc.id, out mc)) got = RuleCore.TryGetCardPickGate(mc, out g);
            if (!got)
            {
                CardDef hc;
                if (hiddenById.TryGetValue(tc.id, out hc)) got = RuleCore.TryGetCardPickGate(hc, out g);
            }
            if (got) continue;
            handMissing.Add(tc.id);
            bool f1 = !RuleCore.TryGetCardPickGate(null, out g) && g == null;
            var e1 = RuleCore.EvaluatePickGate(null, null, 0, null);
            if (f1) missingAllFalse++;
            if (e1 != null && e1.Decision == PickDecision.Unsupported && e1.Error == "gate_null") missingUnsupported++;
        }
        handMissing.Sort(StringComparer.Ordinal);
        string gotMiss = string.Join(",", handMissing.ToArray());
        string wantMiss = string.Join(",", HandMissingIds);
        R.Ok(handMissing.Count == 8 && gotMiss == wantMiss, "data.hand.missing.exact8Ids", "missing=" + handMissing.Count + " ids=" + gotMiss);
        R.Ok(missingAllFalse == handMissing.Count && missingUnsupported == handMissing.Count, "data.hand.missing.allFalseNeverNoPickNeeded",
            "false=" + missingAllFalse + " unsupported=" + missingUnsupported + "/" + handMissing.Count);
        R.Ok(mainGot + hiddenT1 == 249 && mainGot + hiddenT1 + handMissing.Count == 257, "data.hand.coverage.249of257", "main=" + mainGot + " hidden=" + hiddenT1 + " missing=" + handMissing.Count);
        R.Ok(mainCond + hiddenCond == 10 && mainKw + hiddenKw == 9 && mainTrait + hiddenTrait == 6 && mainMax + hiddenMax == 2 && mainSelf + hiddenSelf == 1,
            "data.hand.coverage.combinedFieldTotals", "cond=" + (mainCond + hiddenCond) + " kw=" + (mainKw + hiddenKw) + " trait=" + (mainTrait + hiddenTrait) + " max=" + (mainMax + hiddenMax) + " self=" + (mainSelf + hiddenSelf));

        // ---------------- 主动门：truth activeAbility.targeted=1 vs 运行期 activeAbilityTargeted / pickCriteria[-1] ----------------
        int truthAct = 0;
        for (int i = 0; i < truthCards.Length; i++)
        {
            var tc = truthCards[i]; if (tc == null || tc.activeAbility == null) continue;
            if (tc.activeAbility.targeted == 1) truthAct++;
        }
        R.Ok(truthAct == 113 && truthCards.Length == 1351, "data.active.truthTargeted1", "activeTargeted1=" + truthAct);

        int mainActAll = 0, mainActExp = 0, mainActGot = 0, mainActTa10 = 0, mainActTa20 = 0, mainActCond = 0, mainActBad = 0, mainActDormantCrit = 0;
        var mainActDormantIds = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            PickGateSpec g; bool ok = RuleCore.TryGetActiveAbilityPickGate(c, CardDef.ActiveAbilityObject, false, out g);
            if (ok) mainActAll++;
            CardAbilitiesTruth.CardDto tc;
            bool exp = !string.IsNullOrEmpty(c.Id) && truthById.TryGetValue(c.Id, out tc) && tc.activeAbility != null && tc.activeAbility.targeted == 1;
            if (exp)
            {
                mainActExp++;
                if (!ok || g == null) { mainActBad++; continue; }
                mainActGot++;
                if (g.Channel != PickChannel.ActiveAbility || g.Authority != PickAuthority.TruthActiveGate || g.TargetedFlag != 1 || !g.HasCriteria || g.Criteria == null || g.AbilityObject != CardDef.ActiveAbilityObject) { mainActBad++; continue; }
                int ta = g.Criteria.TargetsAffected;
                if (ta == 10) mainActTa10++; else if (ta == 20) mainActTa20++;
                if (g.GateCond != null) mainActCond++;
            }
            else
            {
                if (ok && (g == null || g.TargetedFlag != 0)) mainActBad++;   // 非 truth active targeted 不得被投影成要点选
                if (ok && g != null && g.TargetedFlag == 0 && g.Criteria != null) { mainActDormantCrit++; mainActDormantIds.Add(c.Id ?? ""); }
            }
        }
        mainActDormantIds.Sort(StringComparer.Ordinal);
        string dormantIds = string.Join(",", mainActDormantIds.ToArray());
        R.Ok(mainActExp == 105 && mainActGot == 105 && mainActBad == 0, "data.active.mainPool.targeted1Projected105", "expected=" + mainActExp + " got=" + mainActGot + " bad=" + mainActBad);
        R.Ok(mainActAll == 1142, "data.active.mainPool.gateTruthTrueForAll1142", "true=" + mainActAll + " pool=" + pool.Count);
        R.Ok(mainActTa10 == 71 && mainActTa20 == 34, "data.active.mainPool.taSplit71ta10_34ta20", "ta10=" + mainActTa10 + " ta20=" + mainActTa20);
        R.Ok(mainActCond == 1 && dormantIds == "AM2,SOR36" && mainActDormantCrit == 2, "data.active.mainPool.cond1_dormantCriteria2", "cond=" + mainActCond + " dorm=" + dormantIds);

        int hiddenActAll = 0, hiddenActT1 = 0, hiddenActTa10 = 0, hiddenActTa20 = 0, hiddenActCond = 0, hiddenActBad = 0;
        var hiddenActIds = new List<string>();
        for (int i = 0; i < hidden.Count; i++)
        {
            var c = hidden[i]; if (c == null) continue;
            PickGateSpec g; bool ok = RuleCore.TryGetActiveAbilityPickGate(c, CardDef.ActiveAbilityObject, false, out g);
            if (!ok) continue;
            hiddenActAll++;
            if (g == null || g.TargetedFlag != 1) continue;
            hiddenActT1++; hiddenActIds.Add(c.Id ?? "");
            if (g.Channel != PickChannel.ActiveAbility || g.Authority != PickAuthority.TruthActiveGate || !g.HasCriteria || g.Criteria == null) { hiddenActBad++; continue; }
            int ta = g.Criteria.TargetsAffected; if (ta == 10) hiddenActTa10++; else if (ta == 20) hiddenActTa20++;
            if (g.GateCond != null) hiddenActCond++;
        }
        hiddenActIds.Sort(StringComparer.Ordinal);
        string gotHAct = string.Join(",", hiddenActIds.ToArray());
        string wantHAct = string.Join(",", ActiveHiddenIds);
        R.Ok(hiddenActAll == 14 && hiddenActT1 == 5 && hiddenActBad == 0 && hiddenActTa10 == 5 && hiddenActTa20 == 0 && gotHAct == wantHAct, "data.active.hiddenVariants.targeted1Projected5",
            "structuredGates=" + hiddenActAll + " targeted1=" + hiddenActT1 + " ta10=" + hiddenActTa10 + " bad=" + hiddenActBad + " ids=" + gotHAct);

        var actMissing = new List<string>(); int actMissingFalse = 0;
        for (int i = 0; i < truthCards.Length; i++)
        {
            var tc = truthCards[i];
            if (tc == null || tc.activeAbility == null || tc.activeAbility.targeted != 1 || string.IsNullOrEmpty(tc.id)) continue;
            bool got = false; PickGateSpec g = null; CardDef c;
            if (mainById.TryGetValue(tc.id, out c)) got = RuleCore.TryGetActiveAbilityPickGate(c, CardDef.ActiveAbilityObject, false, out g) && g != null && g.TargetedFlag == 1;
            if (!got && hiddenById.TryGetValue(tc.id, out c)) got = RuleCore.TryGetActiveAbilityPickGate(c, CardDef.ActiveAbilityObject, false, out g) && g != null && g.TargetedFlag == 1;
            if (got) continue;
            actMissing.Add(tc.id);
            if (!RuleCore.TryGetActiveAbilityPickGate(null, CardDef.ActiveAbilityObject, false, out g) && g == null) actMissingFalse++;
        }
        actMissing.Sort(StringComparer.Ordinal);
        string gotAMiss = string.Join(",", actMissing.ToArray());
        string wantAMiss = string.Join(",", ActiveMissingIds);
        R.Ok(actMissing.Count == 3 && gotAMiss == wantAMiss && actMissingFalse == 3, "data.active.missing.exact3TutorialIds", "missing=" + actMissing.Count + " false=" + actMissingFalse + " ids=" + gotAMiss);
        R.Ok(mainActGot + hiddenActT1 == 110 && mainActGot + hiddenActT1 + actMissing.Count == 113, "data.active.coverage.110of113", "main=" + mainActGot + " hidden=" + hiddenActT1 + " missing=" + actMissing.Count);
        R.Ok(mainActTa10 + hiddenActTa10 == 76 && mainActTa20 + hiddenActTa20 == 34 && mainActCond + hiddenActCond == 1, "data.active.coverage.combined.ta10_76_ta20_34_cond1",
            "ta10=" + (mainActTa10 + hiddenActTa10) + " ta20=" + (mainActTa20 + hiddenActTa20) + " cond=" + (mainActCond + hiddenActCond));

        // 替代能力 / 非 -1 对象键：全池 0 个可投影（运行期没有替代 targeted/pickCriteria 投影）。
        int altTrue = 0, otherObjTrue = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            PickGateSpec g;
            if (RuleCore.TryGetActiveAbilityPickGate(c, CardDef.AlternativeAbilityObject, true, out g)) altTrue++;
            if (RuleCore.TryGetActiveAbilityPickGate(c, CardDef.ActiveAbilityObject, true, out g)) altTrue++;
            if (RuleCore.TryGetActiveAbilityPickGate(c, CardDef.AlternativeAbilityObject, false, out g)) otherObjTrue++;
            if (RuleCore.TryGetActiveAbilityPickGate(c, 0, false, out g)) otherObjTrue++;
        }
        R.Ok(altTrue == 0 && otherObjTrue == 0, "data.active.alternativeAndOtherObjects.notProjected", "altTrue=" + altTrue + " otherObjTrue=" + otherObjTrue + " scanned=" + pool.Count);
        R.Ok(ZeroCounts(), "data.scan.zeroAtomCountersNoDrift", Counters());

        // ---------------- ClassifyCaScope 关键表（报告 §六） ----------------
        Action<int, string, CaScopeKind, string> chk = delegate(int ca, string role, CaScopeKind want, string nm)
        {
            CaScopeKind got = RuleCore.ClassifyCaScope(ca, role);
            R.Ok(got == want, "data.caScope." + nm, "ca=" + ca + " role=" + (role ?? "null") + " got=" + got + " want=" + want);
        };
        chk(0, null, CaScopeKind.CardPool, "ca0.drawCard");
        chk(0, "draw", CaScopeKind.CardPool, "ca0.roleIgnored");
        chk(100, null, CaScopeKind.CardPool, "ca100.createCardInHand");
        chk(101, null, CaScopeKind.CardPool, "ca101.createCardInHandPlus1");
        chk(270, null, CaScopeKind.CardPool, "ca270.createCardInDeck");
        chk(420, null, CaScopeKind.CardPool, "ca420.setCardDeckToTop");
        chk(250, null, CaScopeKind.CardPool, "ca250.autoPlayFromHand");
        chk(470, null, CaScopeKind.CardPool, "ca470.showCardsWindow.deferred");
        chk(70, null, CaScopeKind.CardPool, "ca70.summonUnit");
        chk(75, null, CaScopeKind.CardPool, "ca75.summonBuff");
        chk(77, null, CaScopeKind.CardPool, "ca77.transform");
        chk(90, null, CaScopeKind.CardPool, "ca90.revive");
        chk(430, null, CaScopeKind.CardPool, "ca430.graveyardFamily");
        chk(360, null, CaScopeKind.ChoiceConsumer, "ca360.playChosenCardAbility");
        chk(50, null, CaScopeKind.HandEffect, "ca50.buffHand");
        chk(50, "handBuff", CaScopeKind.HandEffect, "ca50.buffHand.roleNested");
        chk(60, null, CaScopeKind.PlayerResource, "ca60.buffMana");
        chk(60, "manaBuff", CaScopeKind.PlayerResource, "ca60.buffMana.role");
        chk(325, null, CaScopeKind.PredicateOnly, "ca325.predicateOnly");
        chk(320, null, CaScopeKind.NoTargetRead, "ca320.noTargetRead");
        chk(260, null, CaScopeKind.TemplateForward, "ca260.templateForward");
        chk(260, "enchantment", CaScopeKind.TemplateForward, "ca260.roleIgnored");
        int[] boardCas = { 10, 12, 13, 15, 20, 31, 40, 110, 130, 140, 150, 180, 300, 301 };
        for (int i = 0; i < boardCas.Length; i++) chk(boardCas[i], null, CaScopeKind.UnitBoard, "ca" + boardCas[i] + ".unitBoard");
        string[] ca30BoardRoles = { null, "", "unit", "board", "target", "buffOthers", "logic", "main", "default", "ta10", "ta20", "ta30", "ta80", "ta90", "ta100", "ta110", "ta113", "ta120", "ta130" };
        for (int i = 0; i < ca30BoardRoles.Length; i++) chk(30, ca30BoardRoles[i], CaScopeKind.UnitBoard, "ca30.unitBoard.role" + i + "_" + (ca30BoardRoles[i] ?? "null"));
        string[] ca30PoolRoles = { "ta50", "ta51", "ta52", "ta65", "inHandFiltered", "inHandAndDeckFiltered", "inHandAndPlayFiltered", "inDeckFiltered", "hand", "deck", "TA50", "InHandFiltered" };
        for (int i = 0; i < ca30PoolRoles.Length; i++) chk(30, ca30PoolRoles[i], CaScopeKind.CardPool, "ca30.handOrDeckToCardPool.role" + i + "_" + ca30PoolRoles[i]);
        string[] ca30UnresolvedRoles = { "ta150", "ta140", "ta200", "ta235", "ta60", "summonCriteria", "xyz" };
        for (int i = 0; i < ca30UnresolvedRoles.Length; i++) chk(30, ca30UnresolvedRoles[i], CaScopeKind.Unsupported, "ca30.unresolvedRole" + i + "_" + ca30UnresolvedRoles[i]);
        int[] unknownCas = { -1, 83, 9999 };
        for (int i = 0; i < unknownCas.Length; i++) chk(unknownCas[i], null, CaScopeKind.Unsupported, "unknownCa" + i + "_" + unknownCas[i]);
    }

    // ==================================================================================================
    //  GOLD — GOF72 新 truth gate ↔ 旧合成规格 / PlayTargetPool
    // ==================================================================================================
    static void SectionGold(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        RuleCore.ResetAtomTruthPickCacheForTest();
        var gof = Get(pool, "GOF72");
        PickGateSpec gate = null;
        bool gotNew = RuleCore.TryGetCardPickGate(gof, out gate);
        R.Ok(gof != null && gof.Targeted == 1 && gotNew && gate != null, "gold.GOF72.newGateProjected", "targeted=" + (gof == null ? -99 : gof.Targeted) + " got=" + gotNew);
        if (gof == null || !gotNew || gate == null) { RuleCore.ResetAtomTruthPickCacheForTest(); return; }
        R.Ok(gate.Channel == PickChannel.HandCardPlay && gate.Authority == PickAuthority.TruthCardGate && gate.TargetedFlag == 1 && gate.HasCriteria && gate.Criteria != null
              && gate.Criteria.TargetsAffected == 10 && gate.Criteria.FriendlyUnits == 1 && gate.Criteria.EnemyUnits == 0 && gate.Criteria.IncludeMinions == 1
              && gate.Criteria.IncludeHero == 0 && gate.Criteria.IncludeRemnants == 0 && gate.Criteria.KeywordFilter == 0 && gate.Criteria.TraitsFilter == 0 && gate.GateCond == null,
            "gold.GOF72.cardGateIsUnionNotRowFilter", "ta=" + (gate.Criteria == null ? -99 : gate.Criteria.TargetsAffected) + " fr=" + gate.Criteria.FriendlyUnits + " inclMin=" + gate.Criteria.IncludeMinions
            + " kw=" + gate.Criteria.KeywordFilter + " traits=" + gate.Criteria.TraitsFilter + " rem=" + gate.Criteria.IncludeRemnants + " hero=" + gate.Criteria.IncludeHero);
        R.Ok(ZeroCounts(), "gold.GOF72.newProjectionNoAtomCompileNoCounters", Counters());

        var a = BuildArena(pool, SeedBase + 101);
        R.Ok(ArenaReady(a), "gold.arena.ready", "veh=" + UnitSig(a.Veh) + " | hero0=" + UnitSig(a.Hero0));
        var res = RuleCore.EvaluatePickGate(a.Ctx, gate, 0, null);
        var want = new UnitState[] { a.Veh, a.Inf, a.Beast, a.InfB };
        R.Ok(res != null && res.Decision == PickDecision.PlayerMustPick && res.Error == null && res.OperatorSeat == 0 && res.CasterSeat == 0 && SameRefs(res.Candidates, want),
            "gold.GOF72.newTruthGate.candidatesOwnAliveNonRemnantTroops", Code(res) + " want=" + Names(want));
        R.Ok(HasRef(res.Candidates, a.Veh) && HasRef(res.Candidates, a.Inf) && HasRef(res.Candidates, a.Beast) && HasRef(res.Candidates, a.InfB), "gold.GOF72.includesVehicleAndNonVehicle", Names(res.Candidates));
        R.Ok(!HasRef(res.Candidates, a.Rem) && !HasRef(res.Candidates, a.Hero0) && !HasRef(res.Candidates, a.EInf) && !HasRef(res.Candidates, a.EVeh) && !HasRef(res.Candidates, a.Hero1), "gold.GOF72.excludesRemnantHeroEnemy", Names(res.Candidates));
        R.Ok(RuleCore.IsLegalPickCandidate(res, a.Veh) && RuleCore.IsLegalPickCandidate(res, a.Inf) && !RuleCore.IsLegalPickCandidate(res, a.Rem) && !RuleCore.IsLegalPickCandidate(res, a.Hero0) && !RuleCore.IsLegalPickCandidate(res, a.EInf),
            "gold.GOF72.isLegalPickCandidate", "veh=" + RuleCore.IsLegalPickCandidate(res, a.Veh) + " inf=" + RuleCore.IsLegalPickCandidate(res, a.Inf) + " rem=" + RuleCore.IsLegalPickCandidate(res, a.Rem) + " hero=" + RuleCore.IsLegalPickCandidate(res, a.Hero0) + " foe=" + RuleCore.IsLegalPickCandidate(res, a.EInf));
        R.Ok(ZeroCounts(), "gold.GOF72.newEvaluateZeroAtomCounters", Counters());

        // 旧 API：引用/字段/池逐项原样（B500/B499 期望不动，本断言不改旧文件）。
        EffectTargetSpec proj; bool oldGot = RuleCore.TryGetAtomTacticTruthPick(gof, out proj);
        R.Ok(oldGot && proj != null, "gold.old.TryGetAtomTacticTruthPick.true", "got=" + oldGot + " raw=" + (proj == null ? "null" : proj.Raw));
        var ops = EffectText.Parse(gof.Desc, out _, out _, card: gof);
        EffectTargetSpec oldT = EffectText.PickTarget(ops); string oldS = EffectText.PickSide(ops);
        EffectTargetSpec effT = RuleCore.TacticPickTarget(gof, ops); string effS = RuleCore.TacticPickSide(gof, ops);
        EffectTargetSpec effT2 = RuleCore.TacticPickTarget(gof, ops); EffectTargetSpec proj2; bool oldGot2 = RuleCore.TryGetAtomTacticTruthPick(gof, out proj2);
        R.Ok(oldT == null && oldS == "", "gold.old.textParserStillNull", "oldT=" + (oldT == null ? "null" : oldT.Side + "/" + oldT.Kind) + " oldS=" + (oldS ?? "null"));
        R.Ok(proj != null && proj.Side == "own" && proj.Kind == "troop" && proj.Count == 1 && !proj.Random && !proj.Auto && ReferenceEquals(effT, proj) && effS == "own" && ReferenceEquals(proj2, proj) && ReferenceEquals(effT2, proj),
            "gold.old.projectionSpecAndReceiversUnchanged", "side=" + (proj == null ? "null" : proj.Side) + " kind=" + (proj == null ? "null" : proj.Kind) + " count=" + (proj == null ? -9 : proj.Count) + " effReceivers=" + effS + " sameRef=" + ReferenceEquals(effT, proj));
        List<UnitState> oldPool = RuleCore.PlayTargetPool(a.Ctx, 0, gof);
        R.Ok(oldPool != null && SameRefs(oldPool, want), "gold.old.playTargetPool.unchanged4", "old=" + Names(oldPool) + " want=" + Names(want));
        R.Ok(SameMembers(res.Candidates, oldPool), "gold.GOF72.newEqualsOld.members", "new=" + Names(res.Candidates) + " old=" + Names(oldPool) + " count=" + (oldPool == null ? -1 : oldPool.Count));
        R.Ok(SameRefs(res.Candidates, oldPool), "gold.GOF72.newEqualsOld.order", "new=" + Names(res.Candidates) + " old=" + Names(oldPool));
        R.Ok(ZeroCounts(), "gold.old.cachedProjectionZeroAtomCounters", Counters());
        RuleCore.ResetAtomTruthPickCacheForTest();
        ResetMine();
    }

    // ==================================================================================================
    //  POS — 正例 + 纯查询
    // ==================================================================================================
    static void PosBl64(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildArena(pool, SeedBase + 201);
        if (!ArenaReady(a)) { R.Ok(false, "pos.hand.BL64.arena", "fixture"); return; }
        a.Hero0.Health = a.Hero0.MaxHealth;      // 夹具督军初始 Health30 / MaxHealth40（B479 已知口径）：显式拉满，只留 Veh/InfB 两个已受伤友方
        a.Veh.Health = a.Veh.MaxHealth - 2;
        a.InfB.Health = a.InfB.MaxHealth - 1;
        var c = Get(pool, "BL64");
        PickGateSpec g; bool ok = RuleCore.TryGetCardPickGate(c, out g);
        R.Ok(ok && g != null && g.TargetedFlag == 1 && g.GateCond != null && g.GateCond.Condition == 40 && !g.GateCond.Exclude && g.Criteria != null
              && g.Criteria.FriendlyUnits == 1 && g.Criteria.EnemyUnits == 0 && g.Criteria.IncludeHero == 1 && g.Criteria.IncludeMinions == 1 && g.Criteria.IncludeRemnants == 0,
            "pos.hand.BL64.gateCarriesDamagedCond40", "ok=" + ok + " cond=" + (g == null || g.GateCond == null ? -1 : g.GateCond.Condition) + " ex=" + (g != null && g.GateCond != null && g.GateCond.Exclude) + " condColUnknown=" + (g != null && g.ConditionColumnUnknown));
        if (!ok) return;
        var res = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null);
        var want = new UnitState[] { a.Veh, a.InfB };
        R.Ok(res.Decision == PickDecision.PlayerMustPick && SameRefs(res.Candidates, want), "pos.hand.BL64.onlyDamagedFriendlyHeroMinions", Code(res) + " want=" + Names(want));
        R.Ok(RuleCore.IsLegalPickCandidate(res, a.Veh) && RuleCore.IsLegalPickCandidate(res, a.InfB) && !RuleCore.IsLegalPickCandidate(res, a.Inf) && !RuleCore.IsLegalPickCandidate(res, a.Hero0) && !RuleCore.IsLegalPickCandidate(res, a.EInf),
            "pos.hand.BL64.legalOnlyDamaged", "veh=" + RuleCore.IsLegalPickCandidate(res, a.Veh) + " infB=" + RuleCore.IsLegalPickCandidate(res, a.InfB) + " fullInf=" + RuleCore.IsLegalPickCandidate(res, a.Inf) + " fullHero=" + RuleCore.IsLegalPickCandidate(res, a.Hero0) + " foe=" + RuleCore.IsLegalPickCandidate(res, a.EInf));
        var r2 = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null);
        R.Ok(!ReferenceEquals(res, r2) && SameRefs(res.Candidates, r2.Candidates), "pos.hand.BL64.repeatStable", Code(r2));
        // 负对照：若把条件行拆掉（GateCond=null），满血的 Inf/Beast/InfB? 都进来 —— 实际门与拆门后的集合必不同。
        var wideGate = CopyGate(g); wideGate.GateCond = null;
        var wide = RuleCore.EvaluatePickGate(a.Ctx, wideGate, 0, null);
        R.Ok(wide.Decision == PickDecision.PlayerMustPick && wide.Candidates.Count == 5 && SameMembers(wide.Candidates, new UnitState[] { a.Hero0, a.Veh, a.Inf, a.Beast, a.InfB }),
            "neg.cond.BL64.droppingGateCondWidensToAllFriendlyHeroMinions", Code(wide));
        R.Ok(HasRef(wide.Candidates, a.Inf) && HasRef(wide.Candidates, a.Hero0) && HasRef(wide.Candidates, a.Beast) && !HasRef(res.Candidates, a.Inf) && !HasRef(res.Candidates, a.Hero0) && !HasRef(res.Candidates, a.Beast),
            "neg.cond.BL64.fullHealthWouldEnterIfCondDropped", "actual=" + Names(res.Candidates) + " dropped=" + Names(wide.Candidates));
    }

    static void PosGsc4Keyword(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildArena(pool, SeedBase + 202);
        if (!ArenaReady(a)) { R.Ok(false, "pos.hand.GSC4.arena", "fixture"); return; }
        var c = Get(pool, "GSC4");
        PickGateSpec g; bool ok = RuleCore.TryGetCardPickGate(c, out g);
        R.Ok(ok && g != null && g.Criteria != null && g.Criteria.KeywordFilter == 5 && g.Criteria.ExcludeRace == 0 && g.Criteria.FriendlyUnits == 1 && g.Criteria.IncludeMinions == 1
              && g.Criteria.IncludeHero == 0 && g.Criteria.IncludeRemnants == 0 && g.GateCond == null && !g.ConditionColumnUnknown,
            "pos.hand.GSC4.gateKeywordFilter5Infantry", "ok=" + ok + " kw=" + (g == null || g.Criteria == null ? -1 : g.Criteria.KeywordFilter) + " exRace=" + (g == null || g.Criteria == null ? -1 : g.Criteria.ExcludeRace));
        if (!ok) return;
        var res = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null);
        R.Ok(res.Decision == PickDecision.PlayerMustPick && SameRefs(res.Candidates, new UnitState[] { a.Inf, a.InfB }), "pos.hand.GSC4.onlyFriendlyInfantryMinions", Code(res));
        R.Ok(!HasRef(res.Candidates, a.Veh) && !HasRef(res.Candidates, a.Beast) && !HasRef(res.Candidates, a.Rem) && !HasRef(res.Candidates, a.Hero0) && !HasRef(res.Candidates, a.EInf), "pos.hand.GSC4.excludesVehicleBeastRemnantHeroFoe", Names(res.Candidates));
        // 负对照：临时把 keywordFilter 置 0（= 不筛），候选集必须变大并包含 Vehicle/Beast；finally 还原。
        int old = -999; PickGateResult wide = null; bool mutated = false;
        try { old = c.CardTargetCriteria.KeywordFilter; c.CardTargetCriteria.KeywordFilter = 0; mutated = true; wide = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null); }
        finally { if (mutated) c.CardTargetCriteria.KeywordFilter = old; }
        R.Ok(old == 5 && c.CardTargetCriteria.KeywordFilter == 5, "pos.hand.GSC4.keywordFilterRestored", "old=" + old + " now=" + c.CardTargetCriteria.KeywordFilter);
        R.Ok(wide != null && wide.Decision == PickDecision.PlayerMustPick && wide.Candidates.Count == 4 && SameMembers(wide.Candidates, new UnitState[] { a.Veh, a.Inf, a.Beast, a.InfB }),
            "neg.keyword.GSC4.droppingKeywordFilterWidens", wide == null ? "null" : Code(wide));
        R.Ok(wide != null && HasRef(wide.Candidates, a.Veh) && HasRef(wide.Candidates, a.Beast) && !HasRef(res.Candidates, a.Veh) && !HasRef(res.Candidates, a.Beast), "neg.keyword.GSC4.vehicleBeastWouldEnterIfFilterDropped", wide == null ? "null" : Names(wide.Candidates));
        var again = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null);
        R.Ok(again.Decision == PickDecision.PlayerMustPick && SameRefs(again.Candidates, new UnitState[] { a.Inf, a.InfB }), "pos.hand.GSC4.afterRestore.originalCandidates", Code(again));
    }

    static void PosTau41Trait(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildArena(pool, SeedBase + 203);
        if (!ArenaReady(a)) { R.Ok(false, "pos.hand.TAU41.arena", "fixture"); return; }
        a.Veh.AddKeyword("shield", 1, true);
        R.Ok(a.Veh.Has("shield") && !a.Inf.Has("shield") && !a.Hero0.Has("shield"), "pos.hand.TAU41.fixtureShieldOnVehicleOnly", "veh=" + a.Veh.Has("shield") + " inf=" + a.Inf.Has("shield") + " hero=" + a.Hero0.Has("shield"));
        var c = Get(pool, "TAU41");
        PickGateSpec g; bool ok = RuleCore.TryGetCardPickGate(c, out g);
        R.Ok(ok && g != null && g.Criteria != null && g.Criteria.TraitsFilter == 80 && g.Criteria.ExcludeTrait == 1 && g.Criteria.FriendlyUnits == 1 && g.Criteria.IncludeHero == 1 && g.Criteria.IncludeMinions == 1,
            "pos.hand.TAU41.gateTraitsFilter80Exclude", "ok=" + ok + " traits=" + (g == null || g.Criteria == null ? -1 : g.Criteria.TraitsFilter) + " exTrait=" + (g == null || g.Criteria == null ? -1 : g.Criteria.ExcludeTrait));
        if (!ok) return;
        var res = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null);
        R.Ok(res.Decision == PickDecision.PlayerMustPick && res.Candidates.Count == 4 && SameMembers(res.Candidates, new UnitState[] { a.Hero0, a.Inf, a.Beast, a.InfB }),
            "pos.hand.TAU41.friendlyHeroMinionsWithoutShieldTrait", Code(res));
        R.Ok(!HasRef(res.Candidates, a.Veh) && !HasRef(res.Candidates, a.Rem) && !HasRef(res.Candidates, a.EInf) && !HasRef(res.Candidates, a.EVeh), "pos.hand.TAU41.excludesShieldedVehRemnantEnemy", Names(res.Candidates));
        int old = -999; PickGateResult wide = null; bool mutated = false;
        try { old = c.CardTargetCriteria.TraitsFilter; c.CardTargetCriteria.TraitsFilter = 0; mutated = true; wide = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null); }
        finally { if (mutated) c.CardTargetCriteria.TraitsFilter = old; }
        R.Ok(old == 80 && c.CardTargetCriteria.TraitsFilter == 80, "pos.hand.TAU41.traitsFilterRestored", "old=" + old + " now=" + c.CardTargetCriteria.TraitsFilter);
        R.Ok(wide != null && wide.Decision == PickDecision.PlayerMustPick && wide.Candidates.Count == 5 && HasRef(wide.Candidates, a.Veh), "neg.trait.TAU41.droppingTraitFilterWidens", wide == null ? "null" : Code(wide));
        R.Ok(!HasRef(res.Candidates, a.Veh), "neg.trait.TAU41.shieldedVehicleWouldEnterIfFilterDropped", "actual=" + Names(res.Candidates) + " dropped=" + (wide == null ? "null" : Names(wide.Candidates)));
        var again = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null);
        R.Ok(again.Decision == PickDecision.PlayerMustPick && SameMembers(again.Candidates, new UnitState[] { a.Hero0, a.Inf, a.Beast, a.InfB }), "pos.hand.TAU41.afterRestore.originalCandidates", Code(again));
    }

    static void PosMaxTargetsAndDormant(OwnerAssertReporter R, List<CardDef> pool)
    {
        // ASH70 卡级 maxTargets=1：PickGate 必须给全部通过整条门的候选，不裁剪、不随机（I2/I4）。
        var a = BuildArena(pool, SeedBase + 204);
        if (!ArenaReady(a)) { R.Ok(false, "pos.hand.ASH70.arena", "fixture"); return; }
        var ash = Get(pool, "ASH70");
        PickGateSpec g; bool ok = RuleCore.TryGetCardPickGate(ash, out g);
        R.Ok(ok && g != null && g.Criteria != null && g.Criteria.MaxTargets == 1 && g.Criteria.TraitsFilter == 980 && g.Criteria.ExcludeTrait == 1 && g.Criteria.FriendlyUnits == 1 && g.Criteria.EnemyUnits == 1,
            "pos.hand.ASH70.gateHasCardLevelMaxTargets1ExcludeVanguard", "ok=" + ok + " max=" + (g == null || g.Criteria == null ? -1 : g.Criteria.MaxTargets) + " traits=" + (g == null || g.Criteria == null ? -1 : g.Criteria.TraitsFilter));
        if (ok)
        {
            int rng0 = a.Ctx.RandomNumbersIndex;
            var res = RuleCore.EvaluatePickGate(a.Ctx, g, 0, null);
            R.Ok(res.Decision == PickDecision.PlayerMustPick && res.Candidates.Count == 9 && g.Criteria.MaxTargets == 1,
                "pos.hand.ASH70.allNineCandidatesNotTrimmedToMaxTargets1", Code(res) + " maxTargets=" + g.Criteria.MaxTargets);
            R.Ok(HasRef(res.Candidates, a.Veh) && HasRef(res.Candidates, a.Inf) && HasRef(res.Candidates, a.Hero0) && HasRef(res.Candidates, a.EInf) && HasRef(res.Candidates, a.EVeh) && HasRef(res.Candidates, a.Hero1)
                  && !HasRef(res.Candidates, a.Rem) && !HasRef(res.Candidates, a.ERem), "pos.hand.ASH70.bothSidesHeroesMinionsNoRemnants", Names(res.Candidates));
            R.Ok(a.Ctx.RandomNumbersIndex == rng0, "pos.hand.ASH70.noRngConsumed", "rng=" + rng0 + "->" + a.Ctx.RandomNumbersIndex);
        }
        var da60 = Get(pool, "DA60");
        PickGateSpec dg; bool dok = RuleCore.TryGetCardPickGate(da60, out dg);
        R.Ok(dok && dg != null && dg.TargetedFlag == 0 && dg.HasCriteria && dg.Criteria != null && dg.Criteria.KeywordFilter == 10 && dg.Criteria.FriendlyUnits == 1 && dg.Criteria.IncludeMinions == 1,
            "pos.hand.DA60.targeted0DormantCriteriaKeptForAudit", "ok=" + dok + " targeted=" + (dg == null ? -99 : dg.TargetedFlag) + " kw=" + (dg == null || dg.Criteria == null ? -1 : dg.Criteria.KeywordFilter));
        if (dok)
        {
            var dr = RuleCore.EvaluatePickGate(a.Ctx, dg, 0, null);
            R.Ok(dr.Decision == PickDecision.NoPickNeeded && dr.Error == null && dr.Candidates != null && dr.Candidates.Count == 0, "pos.hand.DA60.targeted0NeverAsksPick", Code(dr));
        }
    }

    static void PosHandNoCandidateAndPreview(OwnerAssertReporter R, List<CardDef> pool)
    {
        // GSC4 在「己方没有步兵」的盘面：声明要点选但无合法候选 ⇒ IllegalNoCandidate（不是 NoPickNeeded/Unsupported）。
        var ctx = Ctx(pool, SeedBase + 205);
        var veh = PlaceReady(ctx, 0, 0, FakeUnit("B504_NC_VEH", 3, 6, 1, KwVeh));
        var beast = PlaceReady(ctx, 0, 2, FakeUnit("B504_NC_BEAST", 1, 3, 0, KwBeast));
        var foeInf = PlaceReady(ctx, 1, 0, FakeUnit("B504_NC_FOE_INF", 2, 4, 1, KwInf));
        var gsc = Get(pool, "GSC4");
        PickGateSpec g; bool ok = RuleCore.TryGetCardPickGate(gsc, out g);
        var none = ok ? RuleCore.EvaluatePickGate(ctx, g, 0, null) : null;
        R.Ok(veh != null && beast != null && foeInf != null && none != null && none.Decision == PickDecision.IllegalNoCandidate && none.Error == "no_legal_candidate" && none.Candidates != null && none.Candidates.Count == 0,
            "pos.hand.noCandidate.illegalNoCandidate", none == null ? "null" : Code(none));

        // SOR66 单位卡（friendly hero+minions+includeSelf）：asIfOnBoard 预览单位视作刚落位，排在末尾且自己可被点；
        // 传入已在棋盘的单位作 asIfOnBoard 不重复追加。
        var a = BuildArena(pool, SeedBase + 206);
        if (!ArenaReady(a)) { R.Ok(false, "pos.hand.SOR66.arena", "fixture"); return; }
        var sor66 = Get(pool, "SOR66");
        PickGateSpec sg; bool sok = RuleCore.TryGetCardPickGate(sor66, out sg);
        R.Ok(sok && sg != null && sg.TargetedFlag == 1 && sg.Criteria != null && sg.Criteria.IncludeSelf == 1 && sg.Criteria.FriendlyUnits == 1 && sg.Criteria.IncludeHero == 1 && sg.Criteria.IncludeMinions == 1,
            "pos.hand.SOR66.gateIncludeSelf", "ok=" + sok + " self=" + (sg == null || sg.Criteria == null ? -1 : sg.Criteria.IncludeSelf));
        if (!sok) return;
        var baseRes = RuleCore.EvaluatePickGate(a.Ctx, sg, 0, null);
        R.Ok(baseRes.Decision == PickDecision.PlayerMustPick && baseRes.Candidates.Count == 5 && SameMembers(baseRes.Candidates, new UnitState[] { a.Hero0, a.Veh, a.Inf, a.Beast, a.InfB }), "pos.hand.SOR66.onBoardBaseline5", Code(baseRes));
        var pvCard = FakeUnit("B504_PREVIEW_UNIT", 2, 3, 1, KwInf);
        var pv = new UnitState(a.Ctx.NewInstance(pvCard), false) { Exhausted = false };
        var withPv = RuleCore.EvaluatePickGate(a.Ctx, sg, 0, null, pv);
        R.Ok(withPv.Decision == PickDecision.PlayerMustPick && withPv.Candidates.Count == 6 && ReferenceEquals(withPv.Candidates[5], pv) && HasRef(withPv.Candidates, a.Hero0) && HasRef(withPv.Candidates, a.Inf)
              && RuleCore.IsLegalPickCandidate(withPv, pv), "pos.hand.asIfOnBoard.previewSelfIncludedAtTail", Code(withPv));
        var withExisting = RuleCore.EvaluatePickGate(a.Ctx, sg, 0, null, a.Inf);
        R.Ok(withExisting.Decision == PickDecision.PlayerMustPick && withExisting.Candidates.Count == 5 && CountRef(withExisting.Candidates, a.Inf) == 1, "pos.hand.asIfOnBoard.alreadyOnBoardNotDuplicated", Code(withExisting));
        R.Ok(a.Ctx.Players[0].Board[0] == a.Veh && a.Ctx.Players[0].Board[1] == a.Inf && !HasRef(a.Ctx.Players[0].Board, pv), "pos.hand.asIfOnBoard.previewNotWrittenToBoard", "board0=" + (a.Ctx.Players[0].Board[0] == null ? "null" : a.Ctx.Players[0].Board[0].Name));
    }
    static int CountRef(IReadOnlyList<UnitState> xs, UnitState u)
    {
        if (xs == null) return 0;
        int n = 0; for (int i = 0; i < xs.Count; i++) if (ReferenceEquals(xs[i], u)) n++;
        return n;
    }
    static bool HasRef(UnitState[] board, UnitState u)
    {
        if (board == null) return false;
        for (int i = 0; i < board.Length; i++) if (ReferenceEquals(board[i], u)) return true;
        return false;
    }

    static void PosActiveAm69(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 211);
        var am69 = Get(pool, "AM69");
        var caster = PlaceReady(ctx, 0, 0, am69);
        var allyInf = PlaceReady(ctx, 0, 1, FakeUnit("B504_A69_ALLY_INF", 2, 4, 1, KwInf));
        var allyVeh = PlaceReady(ctx, 0, 2, FakeUnit("B504_A69_ALLY_VEH", 3, 6, 1, KwVeh));
        var allyBeast = PlaceReady(ctx, 0, 3, FakeUnit("B504_A69_ALLY_BEAST", 1, 3, 0, KwBeast));
        var allyInf2 = PlaceReady(ctx, 0, 6, FakeUnit("B504_A69_ALLY_INF2", 1, 4, 0, KwInf));
        var foeInf = PlaceReady(ctx, 1, 0, FakeUnit("B504_A69_FOE_INF", 2, 4, 1, KwInf));
        var foeVeh = PlaceReady(ctx, 1, 1, FakeUnit("B504_A69_FOE_VEH", 3, 5, 1, KwVeh));
        var hero0 = ctx.Players[0].Warlord;
        if (caster == null || allyInf == null || allyVeh == null || allyBeast == null || allyInf2 == null || foeInf == null || foeVeh == null) { R.Ok(false, "pos.active.AM69.fixture", "place failed"); return; }
        PickGateSpec g; bool ok = RuleCore.TryGetActiveAbilityPickGate(am69, CardDef.ActiveAbilityObject, false, out g);
        R.Ok(ok && g != null && caster.Card != null && caster.Card.KeywordId == 5 && g.Channel == PickChannel.ActiveAbility && g.Authority == PickAuthority.TruthActiveGate && g.TargetedFlag == 1
              && g.HasCriteria && g.Criteria != null && g.Criteria.TargetsAffected == 10 && g.Criteria.KeywordFilter == 5 && g.Criteria.FriendlyUnits == 1 && g.Criteria.IncludeMinions == 1 && g.Criteria.IncludeSelf == 1 && g.Criteria.IncludeHero == 0 && g.GateCond == null,
            "pos.active.AM69.gateTa10Keyword5FriendlyIncludeSelf", "ok=" + ok + " casterKw=" + (caster.Card == null ? -99 : caster.Card.KeywordId) + " ta=" + (g == null || g.Criteria == null ? -99 : g.Criteria.TargetsAffected) + " kw=" + (g == null || g.Criteria == null ? -99 : g.Criteria.KeywordFilter) + " self=" + (g == null || g.Criteria == null ? -99 : g.Criteria.IncludeSelf));
        if (!ok) return;
        var res = RuleCore.EvaluatePickGate(ctx, g, 0, caster);
        var want = new UnitState[] { caster, allyInf, allyInf2 };
        R.Ok(res.Decision == PickDecision.PlayerMustPick && res.Error == null && res.OperatorSeat == 0 && res.CasterSeat == 0 && SameRefs(res.Candidates, want),
            "pos.active.AM69.playerMustPick.selfAndFriendlyInfantryMinions", Code(res) + " want=" + Names(want));
        R.Ok(RuleCore.IsLegalPickCandidate(res, caster) && RuleCore.IsLegalPickCandidate(res, allyInf) && RuleCore.IsLegalPickCandidate(res, allyInf2), "pos.active.AM69.legalSelfAndAllies", Names(res.Candidates));
        R.Ok(!RuleCore.IsLegalPickCandidate(res, allyVeh) && !RuleCore.IsLegalPickCandidate(res, allyBeast) && !RuleCore.IsLegalPickCandidate(res, foeInf) && !RuleCore.IsLegalPickCandidate(res, foeVeh) && !RuleCore.IsLegalPickCandidate(res, hero0) && !RuleCore.IsLegalPickCandidate(res, null),
            "pos.active.AM69.excludesVehicleBeastEnemyHeroNull", Names(res.Candidates));
    }

    static void PosActiveTa20AndDormant(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 212);
        var sor5 = Get(pool, "SOR5");
        var caster = PlaceReady(ctx, 0, 0, sor5);
        var ally = PlaceReady(ctx, 0, 1, FakeUnit("B504_S5_ALLY", 2, 4, 1, KwInf));
        var foe = PlaceReady(ctx, 1, 0, FakeUnit("B504_S5_FOE", 2, 4, 1, KwInf));
        if (caster == null || ally == null || foe == null) { R.Ok(false, "pos.active.SOR5.fixture", "place failed"); return; }
        PickGateSpec g; bool ok = RuleCore.TryGetActiveAbilityPickGate(sor5, CardDef.ActiveAbilityObject, false, out g);
        R.Ok(ok && g != null && g.Channel == PickChannel.ActiveAbility && g.Authority == PickAuthority.TruthActiveGate && g.TargetedFlag == 1 && g.HasCriteria && g.Criteria != null && g.Criteria.TargetsAffected == 20,
            "pos.active.SOR5.gateTargeted1Ta20Self", "ok=" + ok + " ta=" + (g == null || g.Criteria == null ? -99 : g.Criteria.TargetsAffected) + " targeted=" + (g == null ? -99 : g.TargetedFlag));
        if (!ok) return;
        var res = RuleCore.EvaluatePickGate(ctx, g, 0, caster);
        R.Ok(res.Decision == PickDecision.AutoSelf && res.Error == null && res.Candidates != null && res.Candidates.Count == 0 && res.OperatorSeat == 0 && res.CasterSeat == 0,
            "pos.active.SOR5.autoSelfNotPlayerMustPick", Code(res));
        R.Ok(!RuleCore.IsLegalPickCandidate(res, caster) && !RuleCore.IsLegalPickCandidate(res, ally), "pos.active.SOR5.autoSelfHasNoPickCandidates", "caster=" + RuleCore.IsLegalPickCandidate(res, caster) + " ally=" + RuleCore.IsLegalPickCandidate(res, ally));
        var res1 = RuleCore.EvaluatePickGate(ctx, g, 1, caster);
        R.Ok(res1.Decision == PickDecision.AutoSelf, "pos.active.SOR5.autoSelfIndependentOfSeatArg", Code(res1));

        // targeted=0 带休眠 pickCriteria（AM2/SOR36）：不弹点选。
        string[] ids = { "AM2", "SOR36" };
        for (int i = 0; i < ids.Length; i++)
        {
            var c = Get(pool, ids[i]);
            PickGateSpec dg; bool dok = RuleCore.TryGetActiveAbilityPickGate(c, CardDef.ActiveAbilityObject, false, out dg);
            R.Ok(dok && dg != null && dg.TargetedFlag == 0 && dg.Authority == PickAuthority.TruthActiveGate && dg.Channel == PickChannel.ActiveAbility && dg.HasCriteria && dg.Criteria != null,
                "pos.active." + ids[i] + ".targeted0DormantPickCriteriaKept", "ok=" + dok + " targeted=" + (dg == null ? -99 : dg.TargetedFlag) + " hasCrit=" + (dg != null && dg.HasCriteria) + " ta=" + (dg == null || dg.Criteria == null ? -99 : dg.Criteria.TargetsAffected));
            if (!dok) continue;
            var dr = RuleCore.EvaluatePickGate(ctx, dg, 0, null);
            R.Ok(dr.Decision == PickDecision.NoPickNeeded && dr.Error == null && dr.Candidates != null && dr.Candidates.Count == 0, "pos.active." + ids[i] + ".targeted0NeverAsksPick", Code(dr));
        }
    }

    static void PosActiveSw9Condition(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildArena(pool, SeedBase + 213);
        if (!ArenaReady(a)) { R.Ok(false, "pos.active.SW9.arena", "fixture"); return; }
        var sw9 = Get(pool, "SW9");
        var caster = PlaceReady(a.Ctx, 0, 7, sw9);
        if (caster == null) { R.Ok(false, "pos.active.SW9.caster", "slot7 busy"); return; }
        a.EVeh.AddKeyword("flying", 1, true);
        PickGateSpec g; bool ok = RuleCore.TryGetActiveAbilityPickGate(sw9, CardDef.ActiveAbilityObject, false, out g);
        R.Ok(ok && g != null && g.TargetedFlag == 1 && g.HasCriteria && g.Criteria != null && g.Criteria.TargetsAffected == 10 && g.Criteria.EnemyUnits == 1 && g.Criteria.FriendlyUnits == 0
              && g.Criteria.IncludeMinions == 1 && g.Criteria.IncludeHero == 0 && g.Criteria.IncludeRemnants == 0 && g.GateCond != null && g.GateCond.Condition == 50 && g.GateCond.Exclude && a.EVeh.Has(KeywordTable.Flying),
            "pos.active.SW9.gateCarriesCond50ExcludeFlying", "ok=" + ok + " cond=" + (g == null || g.GateCond == null ? -1 : g.GateCond.Condition) + " ex=" + (g != null && g.GateCond != null && g.GateCond.Exclude) + " evEhFlying=" + a.EVeh.Has(KeywordTable.Flying));
        if (!ok) return;
        var res = RuleCore.EvaluatePickGate(a.Ctx, g, 0, caster);
        R.Ok(res.Decision == PickDecision.PlayerMustPick && SameRefs(res.Candidates, new UnitState[] { a.EInf, a.EBeast }) && !HasRef(res.Candidates, a.EVeh) && !HasRef(res.Candidates, a.ERem) && !HasRef(res.Candidates, a.Hero1) && !HasRef(res.Candidates, a.Inf),
            "pos.active.SW9.onlyEnemyNonFlyingNonRemnantMinions", Code(res));
        R.Ok(RuleCore.IsLegalPickCandidate(res, a.EInf) && RuleCore.IsLegalPickCandidate(res, a.EBeast) && !RuleCore.IsLegalPickCandidate(res, a.EVeh) && !RuleCore.IsLegalPickCandidate(res, a.Hero1) && !RuleCore.IsLegalPickCandidate(res, a.Inf),
            "pos.active.SW9.legalMembers", Names(res.Candidates));
        var again = RuleCore.EvaluatePickGate(a.Ctx, g, 0, caster);
        R.Ok(again.Decision == PickDecision.PlayerMustPick && SameRefs(again.Candidates, new UnitState[] { a.EInf, a.EBeast }), "pos.active.SW9.repeatStableEnemyOrder", Code(again));
        // 负对照：同一门去掉运行期条件行（GateCond=null）⇒ 会飞的 EVeh 进入候选。
        var wideGate = CopyGate(g); wideGate.GateCond = null;
        var w = RuleCore.EvaluatePickGate(a.Ctx, wideGate, 0, caster);
        R.Ok(w.Decision == PickDecision.PlayerMustPick && w.Candidates.Count == 3 && HasRef(w.Candidates, a.EVeh) && SameMembers(w.Candidates, new UnitState[] { a.EInf, a.EBeast, a.EVeh }),
            "neg.cond.SW9.droppingActiveTargetCondWidensToFlyingVehicle", Code(w));
        R.Ok(!HasRef(res.Candidates, a.EVeh) && HasRef(w.Candidates, a.EVeh), "neg.cond.SW9.flyingWouldEnterIfCondDropped", "actual=" + Names(res.Candidates) + " dropped=" + Names(w.Candidates));

        // 敌方全员飞行 ⇒ 无可点候选 ⇒ IllegalNoCandidate。
        var a2 = BuildArena(pool, SeedBase + 214);
        if (!ArenaReady(a2)) { R.Ok(false, "pos.active.SW9.allFlying.arena", "fixture"); return; }
        var caster2 = PlaceReady(a2.Ctx, 0, 7, sw9);
        a2.EInf.AddKeyword("flying", 1, true); a2.EBeast.AddKeyword("flying", 1, true); a2.EVeh.AddKeyword("flying", 1, true);
        var none = caster2 != null ? RuleCore.EvaluatePickGate(a2.Ctx, g, 0, caster2) : null;
        R.Ok(none != null && none.Decision == PickDecision.IllegalNoCandidate && none.Error == "no_legal_candidate" && none.Candidates != null && none.Candidates.Count == 0,
            "pos.active.SW9.allEnemyFlyers.illegalNoCandidate", none == null ? "null" : Code(none));
    }

    // 手牌路结构闸 [V1][V2]：异侧 stealth / warded 一律挡；camouflage 只挡「来源非单位（战术/防御）」；同侧带这些关键字的友军照常可点。
    static void PosHandHideGates(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildArena(pool, SeedBase + 221);
        if (!ArenaReady(a)) { R.Ok(false, "pos.hand.hideGates.arena", "fixture"); return; }
        var eInf2 = PlaceReady(a.Ctx, 1, 5, FakeUnit("B504_HIDE_FOE_INF2", 1, 2, 0, KwInf));
        if (eInf2 == null) { R.Ok(false, "pos.hand.hideGates.eInf2", "slot busy"); return; }
        a.EInf.AddKeyword("stealth", 1, true);
        a.EBeast.AddKeyword("ward", 1, true);
        a.EVeh.AddKeyword("camouflage", 1, true);
        a.Inf.AddKeyword("stealth", 1, true);       // 己方带潜行/护盾/伪装：异侧门不挡同侧友军、己方门照常可点
        a.Beast.AddKeyword("wardwb", 1, true);
        a.Veh.AddKeyword("camouflage", 1, true);
        R.Ok(a.EInf.Has(KeywordTable.Stealth) && a.EBeast.Has(ConditionEval.Ward) && a.EVeh.Has(ConditionEval.Camouflage) && a.Inf.Has(KeywordTable.Stealth) && a.Beast.Has(ConditionEval.WardWb) && a.Veh.Has(ConditionEval.Camouflage),
            "pos.hand.hideGates.fixtureKeywordsOnUnits", "foe=" + a.EInf.Has("stealth") + "/" + a.EBeast.Has("ward") + "/" + a.EVeh.Has("camouflage") + " own=" + a.Inf.Has("stealth") + "/" + a.Beast.Has("wardwb") + "/" + a.Veh.Has("camouflage"));

        // ASH85 Fate Inescapable：战术（非单位），enemy minions、无英雄/残骸/条件。
        var ash85 = Get(pool, "ASH85");
        PickGateSpec tg; bool tok = RuleCore.TryGetCardPickGate(ash85, out tg);
        R.Ok(tok && tg != null && tg.CasterIsTacticLike && tg.Criteria != null && tg.Criteria.EnemyUnits == 1 && tg.Criteria.FriendlyUnits == 0 && tg.Criteria.IncludeMinions == 1 && tg.Criteria.IncludeHero == 0 && tg.Criteria.IncludeRemnants == 0,
            "pos.hand.ASH85.tacticGateEnemyMinions", "ok=" + tok + " tacticLike=" + (tg != null && tg.CasterIsTacticLike) + " enemy=" + (tg == null || tg.Criteria == null ? -9 : tg.Criteria.EnemyUnits));
        if (tok)
        {
            var tr = RuleCore.EvaluatePickGate(a.Ctx, tg, 0, null);
            R.Ok(tr.Decision == PickDecision.PlayerMustPick && tr.Candidates.Count == 1 && SameRefs(tr.Candidates, new UnitState[] { eInf2 }), "pos.hand.ASH85.tacticSkipsEnemyStealthWardCamouflaged", Code(tr));
            R.Ok(!HasRef(tr.Candidates, a.EInf) && !HasRef(tr.Candidates, a.EBeast) && !HasRef(tr.Candidates, a.EVeh) && HasRef(tr.Candidates, eInf2), "pos.hand.ASH85.hiddenEnemyMinionsExcluded", Names(tr.Candidates));
        }

        // ASH21 Crimson Hunter：单位卡打出的门（非战术）⇒ camouflage 不挡；stealth / ward 仍挡。
        var ash21 = Get(pool, "ASH21");
        PickGateSpec ug; bool uok = RuleCore.TryGetCardPickGate(ash21, out ug);
        R.Ok(uok && ug != null && !ug.CasterIsTacticLike && ug.Criteria != null && ug.Criteria.EnemyUnits == 1 && ug.Criteria.IncludeRemnants == 1 && ug.Criteria.IncludeHero == 1,
            "pos.hand.ASH21.unitGateEnemyHeroMinionsRemnants", "ok=" + uok + " tacticLike=" + (ug != null && ug.CasterIsTacticLike) + " rem=" + (ug == null || ug.Criteria == null ? -9 : ug.Criteria.IncludeRemnants));
        if (uok)
        {
            var ur = RuleCore.EvaluatePickGate(a.Ctx, ug, 0, null);
            R.Ok(ur.Decision == PickDecision.PlayerMustPick && HasRef(ur.Candidates, a.EVeh) && HasRef(ur.Candidates, eInf2) && !HasRef(ur.Candidates, a.EInf) && !HasRef(ur.Candidates, a.EBeast),
                "pos.hand.ASH21.unitSourceCamouflagedEnemyStillLegal_stealthWardStillBlocked", Code(ur));
        }

        // 己方门（GOF72）：同侧带 stealth / wardWb / camouflage 的友军不被结构闸剔除。
        PickGateSpec gg; bool gok = RuleCore.TryGetCardPickGate(Get(pool, "GOF72"), out gg);
        if (gok)
        {
            var gr = RuleCore.EvaluatePickGate(a.Ctx, gg, 0, null);
            R.Ok(gr.Decision == PickDecision.PlayerMustPick && SameRefs(gr.Candidates, new UnitState[] { a.Veh, a.Inf, a.Beast, a.InfB }), "pos.hand.hideGates.friendlySideHideNeverBlocksOwn", Code(gr));
        }
    }

    static void PosPurity(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 777);
        var am69State = PlaceReady(ctx, 0, 0, Get(pool, "AM69"));
        var sor5State = PlaceReady(ctx, 0, 1, Get(pool, "SOR5"));
        var sw9State = PlaceReady(ctx, 0, 2, Get(pool, "SW9"));
        var veh = PlaceReady(ctx, 0, 3, FakeUnit("B504_P_VEH", 3, 6, 1, KwVeh));
        var inf = PlaceReady(ctx, 0, 5, FakeUnit("B504_P_INF", 2, 4, 1, KwInf));
        var infB = PlaceReady(ctx, 0, 6, FakeUnit("B504_P_INF2", 1, 4, 0, KwInf));
        var beast = PlaceReady(ctx, 0, 7, FakeUnit("B504_P_BEAST", 1, 3, 0, KwBeast));
        var eInf = PlaceReady(ctx, 1, 0, FakeUnit("B504_P_EINF", 2, 4, 1, KwInf));
        var eBeast = PlaceReady(ctx, 1, 1, FakeUnit("B504_P_EBEAST", 2, 3, 0, KwBeast));
        var eVeh = PlaceReady(ctx, 1, 2, FakeUnit("B504_P_EVEH", 3, 5, 1, KwVeh));
        var eFly = PlaceReady(ctx, 1, 3, FakeUnit("B504_P_EFLY", 1, 2, 0, KwInf));
        if (am69State == null || sor5State == null || sw9State == null || veh == null || inf == null || infB == null || beast == null || eInf == null || eBeast == null || eVeh == null || eFly == null) { R.Ok(false, "pos.purity.fixture", "place failed"); return; }
        veh.Health = veh.MaxHealth - 2; infB.Health = infB.MaxHealth - 1;
        beast.AddKeyword("shield", 1, true); eFly.AddKeyword("flying", 1, true);
        ResetMine();

        string before = BoardSig(ctx);
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        Type ht = FindHostCounterType();
        int w0 = HostInt(ht, "WarnCount"), e0 = HostInt(ht, "ErrorCount");
        bool countersAvailable = ht != null && w0 >= 0 && e0 >= 0;

        // ── 读数体：四类合同入口全部调一遍（TryGet / Evaluate / IsLegal / ResolveUnitTargets / Classify / ResolveCaCardPool / 失败形状）──
        PickGateSpec g; PickGateResult r; UnitTargetResolution ur; CaScopeResult cr;
        RuleCore.TryGetCardPickGate(null, out g);
        string[] handIds = { "BL64", "GSC4", "TAU41", "ASH70", "DA60", "GOF72", "SOR66" };
        for (int i = 0; i < handIds.Length; i++)
        {
            var c = Get(pool, handIds[i]);
            if (RuleCore.TryGetCardPickGate(c, out g)) { r = RuleCore.EvaluatePickGate(ctx, g, 0, null); r = RuleCore.EvaluatePickGate(ctx, g, 0, null); RuleCore.IsLegalPickCandidate(r, veh); RuleCore.IsLegalPickCandidate(r, inf); }
        }
        if (RuleCore.TryGetCardPickGate(Get(pool, "GOF72"), out g)) { var gg = CopyGate(g); gg.Criteria = new CardDef.CountSetSpec { TargetsAffected = -1 }; RuleCore.EvaluatePickGate(ctx, gg, 0, null); }
        if (RuleCore.TryGetActiveAbilityPickGate(Get(pool, "AM69"), CardDef.ActiveAbilityObject, false, out g)) { r = RuleCore.EvaluatePickGate(ctx, g, 0, am69State); RuleCore.IsLegalPickCandidate(r, am69State); RuleCore.IsLegalPickCandidate(r, sor5State); }
        if (RuleCore.TryGetActiveAbilityPickGate(Get(pool, "SOR5"), CardDef.ActiveAbilityObject, false, out g)) { r = RuleCore.EvaluatePickGate(ctx, g, 0, sor5State); RuleCore.IsLegalPickCandidate(r, sor5State); }
        if (RuleCore.TryGetActiveAbilityPickGate(Get(pool, "SW9"), CardDef.ActiveAbilityObject, false, out g)) { r = RuleCore.EvaluatePickGate(ctx, g, 0, sw9State); RuleCore.EvaluatePickGate(ctx, g, 0, null); }
        if (RuleCore.TryGetActiveAbilityPickGate(Get(pool, "AM2"), CardDef.ActiveAbilityObject, false, out g)) RuleCore.EvaluatePickGate(ctx, g, 0, null);
        if (RuleCore.TryGetActiveAbilityPickGate(Get(pool, "SOR36"), CardDef.ActiveAbilityObject, false, out g)) RuleCore.EvaluatePickGate(ctx, g, 0, null);
        RuleCore.TryGetActiveAbilityPickGate(Get(pool, "SW21"), CardDef.AlternativeAbilityObject, true, out g);
        RuleCore.TryGetActiveAbilityPickGate(Get(pool, "SW9"), CardDef.AlternativeAbilityObject, true, out g);

        ur = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, Chosen = eVeh, CommitRandom = true });
        ur = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, Chosen = null, CommitRandom = true });
        ur = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = am69State, Chosen = eVeh, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }, CommitRandom = true });
        ur = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 220 }, Chosen = null });
        ur = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }, CommitRandom = true });
        ur = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 0 }, CommitRandom = true });

        int[] caList = { 0, 100, 270, 420, 50, 60, 325, 320, 260, 360, 70, 75, 30, 110, 9999 };
        for (int i = 0; i < caList.Length; i++) RuleCore.ClassifyCaScope(caList[i], caList[i] == 30 ? "ta50" : null);
        cr = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ctx = ctx, Ca = 100, ReadBlockRole = "createCardInHand", CommitRandom = true });
        cr = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ca = 30, ReadBlockRole = "ta50", CommitRandom = true });
        cr = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ca = 320 });

        string after = BoardSig(ctx);
        int rng1 = ctx.RandomNumbersIndex, ev1 = ctx.Events.Count;
        int w1 = HostInt(ht, "WarnCount"), e1 = HostInt(ht, "ErrorCount");
        R.Ok(before == after && ev1 == ev0 && rng1 == rng0, "pos.purity.boardEventsRngUnchanged", "sigLen=" + before.Length + " events=" + ev0 + "->" + ev1 + " rng=" + rng0 + "->" + rng1 + " sameSig=" + (before == after));
        R.Ok(ZeroCounts(), "pos.purity.atomKitCountersAllZeroNoDrift", Counters());
        if (countersAvailable)
            R.Ok(w1 == w0 && e1 == e0, "pos.purity.hostLogCountersZeroNewWarningsErrors", "warn=" + w0 + "->" + w1 + " err=" + e0 + "->" + e1);
        else
            R.Ok(ev1 == ev0 && before == after, "pos.purity.unityHostLogCounterUnavailable.fallbackCtxEvents", "ownerprobeHostCounters=unavailable(Editor); ctxEvents=" + ev0 + "->" + ev1 + "; new Core file has no Debug.Log* (static scan in REPORT)");
        ResetMine();
    }

    static void SectionPos(OwnerAssertReporter R, List<CardDef> pool)
    {
        PosBl64(R, pool);
        PosGsc4Keyword(R, pool);
        PosTau41Trait(R, pool);
        PosMaxTargetsAndDormant(R, pool);
        PosHandNoCandidateAndPreview(R, pool);
        PosActiveAm69(R, pool);
        PosActiveTa20AndDormant(R, pool);
        PosActiveSw9Condition(R, pool);
        PosHandHideGates(R, pool);
        PosPurity(R, pool);
    }

    // ==================================================================================================
    //  NEG — 稳定失败码 / 未支持形状 / 引用语义 / 零随机
    // ==================================================================================================
    static void NegGates(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 901);
        ResetMine();
        PickGateSpec gate = null; bool gotNull = RuleCore.TryGetCardPickGate(null, out gate);
        R.Ok(!gotNull && gate == null, "neg.tryGet.cardNull.false", "got=" + gotNull + " gate=" + (gate == null ? "null" : "notnull"));
        var plain = Get(CardDatabase.LoadHiddenCardVariants(), HiddenPlainId);
        PickGateSpec hg = null; bool hok1 = RuleCore.TryGetCardPickGate(plain, out hg);
        PickGateSpec ag = null; bool hok2 = RuleCore.TryGetActiveAbilityPickGate(plain, CardDef.ActiveAbilityObject, false, out ag);
        var hp = hok1 ? RuleCore.EvaluatePickGate(ctx, hg, 0, null) : null;
        // 隐藏空槽 Normal Conditions(GSC)：无 engineRow/无 v35+ 主动四格；手牌 targeted=0 仍可判「无需点选」，绝不成为要点选。
        R.Ok(plain != null && hok1 && hg != null && hg.TargetedFlag == 0 && !hg.HasCriteria && hp != null && hp.Decision == PickDecision.NoPickNeeded && !hok2 && ag == null,
            "neg.tryGet.hiddenBasicNoEngineRow.handTargeted0NoPickNeeded_activeMissingFalse", "plain=" + (plain == null ? "null" : plain.Name) + " hand=" + hok1 + " handTargeted=" + (hg == null ? -99 : hg.TargetedFlag) + " handHasCrit=" + (hg != null && hg.HasCriteria) + " active=" + hok2 + " decision=" + (hp == null ? "null" : hp.Decision.ToString()));

        var bl64 = Get(pool, "BL64"); PickGateSpec good = null; RuleCore.TryGetCardPickGate(bl64, out good);
        if (good == null) { R.Ok(false, "neg.fixture.BL64gate", "missing"); return; }

        var r1 = RuleCore.EvaluatePickGate(ctx, null, 0, null);
        R.Ok(r1.Decision == PickDecision.Unsupported && r1.Error == "gate_null" && r1.Candidates != null && r1.Candidates.Count == 0, "neg.gate.null", Code(r1));
        var r2 = RuleCore.EvaluatePickGate(null, good, 0, null);
        R.Ok(r2.Decision == PickDecision.Unsupported && r2.Error == "ctx_null" && r2.Candidates != null && r2.Candidates.Count == 0, "neg.gate.ctxNull", Code(r2));
        var r3 = RuleCore.EvaluatePickGate(ctx, good, -1, null);
        R.Ok(r3.Decision == PickDecision.Unsupported && r3.Error == "operator_seat_invalid", "neg.gate.operatorSeatMinus1", Code(r3));
        var r4 = RuleCore.EvaluatePickGate(ctx, good, 2, null);
        R.Ok(r4.Decision == PickDecision.Unsupported && r4.Error == "operator_seat_invalid", "neg.gate.operatorSeat2", Code(r4));
        var r5 = RuleCore.EvaluatePickGate(ctx, good, 0, null);
        // 新对局督军 Health30/MaxHealth40 ⇒ BL64 的「已受伤」对它是真的：合法候选 [B504_HERO0]（不是崩溃/不是空）。
        R.Ok(r5.Decision == PickDecision.PlayerMustPick && r5.Error == null && r5.Candidates != null && r5.Candidates.Count == 1 && ReferenceEquals(r5.Candidates[0], ctx.Players[0].Warlord), "neg.gate.freshCtxSanity.damagedWarlordEligibleForBL64", Code(r5));

        var g1 = CopyGate(good); g1.Channel = (PickChannel)99;
        var c1 = RuleCore.EvaluatePickGate(ctx, g1, 0, null);
        R.Ok(c1.Decision == PickDecision.Unsupported && c1.Error == "channel_unknown", "neg.gate.channelUnknown", Code(c1));
        var g2 = CopyGate(good); g2.Authority = PickAuthority.LegacyTextGate;
        var c2 = RuleCore.EvaluatePickGate(ctx, g2, 0, null);
        R.Ok(c2.Decision == PickDecision.Unsupported && c2.Error == "authority_channel_mismatch", "neg.gate.legacyAuthorityNotServedByP0", Code(c2));
        var g3 = CopyGate(good); g3.Authority = PickAuthority.Unsupported;
        var c3 = RuleCore.EvaluatePickGate(ctx, g3, 0, null);
        R.Ok(c3.Decision == PickDecision.Unsupported && c3.Error == "authority_unsupported", "neg.gate.authorityUnsupported", Code(c3));
        var g4 = CopyGate(good); g4.Channel = PickChannel.AlternativeAbility;
        var c4 = RuleCore.EvaluatePickGate(ctx, g4, 0, null);
        R.Ok(c4.Decision == PickDecision.Unsupported && c4.Error == "channel_alternative_not_supported", "neg.gate.alternativeChannelUnsupported", Code(c4));
        var g5 = CopyGate(good); g5.Authority = PickAuthority.TruthActiveGate;
        var c5 = RuleCore.EvaluatePickGate(ctx, g5, 0, null);
        R.Ok(c5.Decision == PickDecision.Unsupported && c5.Error == "authority_channel_mismatch", "neg.gate.crossChannelAuthorityMismatch", Code(c5));
        var g6 = CopyGate(good); g6.TargetedFlag = -1;
        var c6 = RuleCore.EvaluatePickGate(ctx, g6, 0, null);
        R.Ok(c6.Decision == PickDecision.Unsupported && c6.Error == "targeted_flag_not_0_or_1", "neg.gate.targetedUnknownMinus1", Code(c6));
        var g6b = CopyGate(good); g6b.TargetedFlag = 2;
        var c6b = RuleCore.EvaluatePickGate(ctx, g6b, 0, null);
        R.Ok(c6b.Decision == PickDecision.Unsupported && c6b.Error == "targeted_flag_not_0_or_1", "neg.gate.targetedUnknown2", Code(c6b));
        var g7 = CopyGate(good); g7.HasCriteria = false; g7.Criteria = null;
        var c7 = RuleCore.EvaluatePickGate(ctx, g7, 0, null);
        R.Ok(c7.Decision == PickDecision.Unsupported && c7.Error == "criteria_missing", "neg.gate.criteriaMissingTargeted1NotNoPickNeeded", Code(c7));
        var g8 = CopyGate(good); g8.Criteria = new CardDef.CountSetSpec();
        var c8 = RuleCore.EvaluatePickGate(ctx, g8, 0, null);
        R.Ok(c8.Decision == PickDecision.Unsupported && c8.Error == "criteria_ta_unknown", "neg.gate.criteriaTaUnknown", Code(c8));
        var g9 = CopyGate(good); g9.Criteria = new CardDef.CountSetSpec { TargetsAffected = 30 };
        var c9 = RuleCore.EvaluatePickGate(ctx, g9, 0, null);
        R.Ok(c9.Decision == PickDecision.Unsupported && c9.Error == "hand_ta_unsupported:30", "neg.gate.handTa30NotOpened", Code(c9));
        var g10 = CopyGate(good); g10.ConditionColumnUnknown = true;
        var c10 = RuleCore.EvaluatePickGate(ctx, g10, 0, null);
        R.Ok(c10.Decision == PickDecision.Unsupported && c10.Error == "cond_column_unknown", "neg.gate.conditionColumnUnknown", Code(c10));

        // 主动：缺载体 / 载体错卡 / 无 criteria / 未开放 ta。
        var sor5 = Get(pool, "SOR5"); PickGateSpec s5 = null; bool s5ok = RuleCore.TryGetActiveAbilityPickGate(sor5, CardDef.ActiveAbilityObject, false, out s5);
        var a1 = s5ok ? RuleCore.EvaluatePickGate(ctx, s5, 0, null) : null;
        R.Ok(s5ok && a1 != null && a1.Decision == PickDecision.Unsupported && a1.Error == "active_caster_null", "neg.active.casterNullNotAutoSelf", a1 == null ? "null" : Code(a1));
        var wrong = new UnitState(ctx.NewInstance(FakeUnit("B504_WRONG_CASTER", 1, 1, 0, KwInf)), false);
        var a2 = s5ok ? RuleCore.EvaluatePickGate(ctx, s5, 0, wrong) : null;
        R.Ok(s5ok && a2 != null && a2.Decision == PickDecision.Unsupported && a2.Error == "active_caster_mismatch", "neg.active.casterCardMismatch", a2 == null ? "null" : Code(a2));
        var ag0 = new PickGateSpec { Channel = PickChannel.ActiveAbility, Authority = PickAuthority.TruthActiveGate, TargetedFlag = 1, HasCriteria = false, Criteria = null, SourceCardId = null };
        var a3 = RuleCore.EvaluatePickGate(ctx, ag0, 0, wrong);
        R.Ok(a3.Decision == PickDecision.Unsupported && a3.Error == "active_criteria_absent", "neg.active.criteriaAbsentNotAnyNotNoPickNeeded", Code(a3));
        var ag1 = new PickGateSpec { Channel = PickChannel.ActiveAbility, Authority = PickAuthority.TruthActiveGate, TargetedFlag = 1, HasCriteria = true, Criteria = new CardDef.CountSetSpec { TargetsAffected = 30 }, SourceCardId = null };
        var a4 = RuleCore.EvaluatePickGate(ctx, ag1, 0, wrong);
        R.Ok(a4.Decision == PickDecision.Unsupported && a4.Error == "active_ta_unsupported:30", "neg.active.ta30NotOpened", Code(a4));
        var agNullCard = new PickGateSpec { Channel = PickChannel.ActiveAbility, Authority = PickAuthority.TruthActiveGate, TargetedFlag = 1, HasCriteria = true, Criteria = new CardDef.CountSetSpec { TargetsAffected = 20 }, SourceCardId = null };
        var a5 = RuleCore.EvaluatePickGate(ctx, agNullCard, 0, wrong);
        R.Ok(a5.Decision == PickDecision.AutoSelf, "neg.active.selfNoCardCheckAfterCasterPresent", Code(a5));

        // 三值谓词 null ⇒ 整条 Unsupported（不部分保留、不猜）。临时把 GSC4 keywordFilter 置 Unknown(-1)。
        var a = BuildArena(pool, SeedBase + 902);
        if (ArenaReady(a))
        {
            var gsc4 = Get(pool, "GSC4"); PickGateSpec gs = null; bool gsok = RuleCore.TryGetCardPickGate(gsc4, out gs);
            int old = -999; PickGateResult ind = null; bool mutated = false;
            try { old = gsc4.CardTargetCriteria.KeywordFilter; gsc4.CardTargetCriteria.KeywordFilter = CardDef.CountSetSpec.Unknown; mutated = true; ind = RuleCore.EvaluatePickGate(a.Ctx, gs, 0, null); }
            finally { if (mutated) gsc4.CardTargetCriteria.KeywordFilter = old; }
            R.Ok(gsok && old == 5 && gsc4.CardTargetCriteria.KeywordFilter == 5, "neg.indeterminate.keywordFilterRestored", "old=" + old + " now=" + gsc4.CardTargetCriteria.KeywordFilter);
            R.Ok(ind != null && ind.Decision == PickDecision.Unsupported && ind.Error == "criteria_indeterminate" && ind.Candidates != null && ind.Candidates.Count == 0 && ind.Detail != null,
                "neg.indeterminate.matchesNullMakesWholeGateUnsupported", ind == null ? "null" : Code(ind) + " detail=" + ind.Detail);
            var back = RuleCore.EvaluatePickGate(a.Ctx, gs, 0, null);
            R.Ok(back.Decision == PickDecision.PlayerMustPick && SameRefs(back.Candidates, new UnitState[] { a.Inf, a.InfB }), "neg.indeterminate.afterRestore.original", Code(back));
        }
        R.Ok(ZeroCounts(), "neg.gates.zeroAtomCounters", Counters());
        ResetMine();
    }

    static void NegResolveUnitTargets(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var a = BuildArena(pool, SeedBase + 911);
        if (!ArenaReady(a)) { R.Ok(false, "neg.targets.arena", "fixture"); return; }
        var ctx = a.Ctx;
        var sor5 = Get(pool, "SOR5"); var caster = PlaceReady(ctx, 0, 7, sor5);
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        string sig0 = BoardSig(ctx);

        UnitTargetRequest rnull = null;
        var n0 = RuleCore.ResolveUnitTargets(rnull);
        R.Ok(n0 != null && n0.Status == TargetStatus.InvalidRequest && n0.Error == "request_null" && n0.Ordered != null && n0.Ordered.Count == 0 && n0.RandomDraws == 0, "neg.targets.requestNull.invalidRequest", TargetCode(n0));
        var n1 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = null, CasterSeat = 0, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, Chosen = a.Veh });
        R.Ok(n1.Status == TargetStatus.InvalidRequest && n1.Error == "ctx_null", "neg.targets.ctxNull.invalidRequest", TargetCode(n1));
        var n2 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = null, Chosen = a.Veh });
        R.Ok(n2.Status == TargetStatus.Unsupported && n2.Error == "criteria_row_missing", "neg.targets.criteriaRowNull.unsupportedNotAutoAll", TargetCode(n2));
        var n3 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 2, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30 }, Chosen = a.Veh });
        R.Ok(n3.Status == TargetStatus.InvalidRequest && n3.Error == "caster_seat_invalid", "neg.targets.casterSeatInvalid.invalidRequest", TargetCode(n3));

        // ta30：chosen 非空 ⇒ 单元素直接返回（不筛不裁；即使 criteria 的阵营/卡种/残骸筛选会把 chosen 排除，即使 CommitRandom=true）。
        var t30 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 30, friendlyUnits = 1, enemyUnits = 0, includeHero = 0, includeMinions = 1, includeRemnants = 0, keywordFilter = 5 };
        var chosenSamples = new UnitState[] { a.EVeh, a.Hero0, a.Rem, a.ERem };
        int ok30 = 0;
        for (int i = 0; i < chosenSamples.Length; i++)
        {
            var rr = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = t30, Chosen = chosenSamples[i], CommitRandom = true });
            if (rr.Status == TargetStatus.Ok && rr.Error == null && rr.Ordered != null && rr.Ordered.Count == 1 && ReferenceEquals(rr.Ordered[0], chosenSamples[i]) && rr.RandomDraws == 0 && rr.PreCutCandidates == null) ok30++;
        }
        R.Ok(ok30 == chosenSamples.Length, "neg.targets.ta30.chosenReturnedDirectlyUnfilteredUnclamped", "ok=" + ok30 + "/" + chosenSamples.Length + " samples=enemyVeh/ownHero/ownRemnant/enemyRemnant");
        var t30null = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = a.Veh, CriteriaRow = t30, Chosen = null, CommitRandom = true });
        R.Ok(t30null.Status == TargetStatus.Empty && t30null.Error == null && t30null.Ordered != null && t30null.Ordered.Count == 0 && t30null.RandomDraws == 0, "neg.targets.ta30.chosenNull.emptyNotFallbackToAll", TargetCode(t30null));
        // ta220 与 ta30 同一原版分支（GetTargets.c:193）。
        var t220 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 220, friendlyUnits = 1, includeMinions = 1 };
        var r220 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = t220, Chosen = a.Hero1, CommitRandom = true });
        R.Ok(r220.Status == TargetStatus.Ok && r220.Ordered != null && r220.Ordered.Count == 1 && ReferenceEquals(r220.Ordered[0], a.Hero1) && r220.RandomDraws == 0, "neg.targets.ta220.sameDirectBranchAsTa30", TargetCode(r220));
        var r220n = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, CriteriaRow = t220, Chosen = null });
        R.Ok(r220n.Status == TargetStatus.Empty && r220n.Ordered.Count == 0, "neg.targets.ta220.chosenNull.empty", TargetCode(r220n));

        // ta20 self：ThisCard 直接返回；缺载体 InvalidRequest；忽略 Chosen。
        var t20 = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 };
        var r20 = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = caster, CriteriaRow = t20, Chosen = a.Veh, CommitRandom = true });
        R.Ok(caster != null && r20.Status == TargetStatus.Ok && r20.Error == null && r20.Ordered != null && r20.Ordered.Count == 1 && ReferenceEquals(r20.Ordered[0], caster) && r20.RandomDraws == 0, "neg.targets.ta20.returnsThisCardNotChosen", TargetCode(r20));
        var r20n = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = null, CriteriaRow = t20, Chosen = a.Veh });
        R.Ok(r20n.Status == TargetStatus.InvalidRequest && r20n.Error == "ta20_requires_this_card", "neg.targets.ta20.thisCardNull.invalidRequest", TargetCode(r20n));

        // 未开放形状：ta0/ta10/ta240/未知 ⇒ Unsupported；CommitRandom true 也零随机。
        int[] badTas = { 0, 10, 240, 150, 999, -1 };
        string[] badCodes = { "ta0_any_not_opened_p0", "ta_not_opened_p0:10", "ta_not_opened_p0:240", "ta_not_opened_p0:150", "ta_not_opened_p0:999", "ta_unknown" };
        for (int i = 0; i < badTas.Length; i++)
        {
            var rr = RuleCore.ResolveUnitTargets(new UnitTargetRequest { Ctx = ctx, CasterSeat = 0, ThisCard = caster, Chosen = a.Veh, CriteriaRow = new CardAbilitiesTruth.CriteriaDto { targetsAffected = badTas[i] }, CommitRandom = true });
            R.Ok(rr.Status == TargetStatus.Unsupported && rr.Error == badCodes[i] && rr.Ordered != null && rr.Ordered.Count == 0 && rr.RandomDraws == 0 && rr.PreCutCandidates == null && rr.PreviousSnapshotTag == null,
                "neg.targets.unsupported.ta" + badTas[i], TargetCode(rr));
        }
        R.Ok(ctx.RandomNumbersIndex == rng0 && ctx.Events.Count == ev0 && BoardSig(ctx) == sig0, "neg.targets.zeroRngZeroStateEvenCommitRandomTrue", "rng=" + rng0 + "->" + ctx.RandomNumbersIndex + " events=" + ev0 + "->" + ctx.Events.Count + " sameSig=" + (BoardSig(ctx) == sig0));
        R.Ok(ZeroCounts(), "neg.targets.zeroAtomCounters", Counters());
        ResetMine();
    }

    static void NegCaScope(OwnerAssertReporter R, List<CardDef> pool)
    {
        var ctx = Ctx(pool, SeedBase + 921);
        int rng0 = ctx.RandomNumbersIndex, ev0 = ctx.Events.Count;
        var r0 = RuleCore.ResolveCaCardPool((CaScopeRequest)null);
        R.Ok(r0 != null && r0.Status == TargetStatus.Unsupported && r0.Error == "request_null" && r0.Cards != null && r0.Cards.Count == 0 && r0.RandomDraws == 0 && !r0.ProducesChoiceSet, "neg.caScope.requestNull", CaCode(r0));
        int[] cas = { 100, 0, 270, 420, 250, 470, 70, 75, 77, 90, 430, 360, 50, 60, 325, 320, 260 };
        for (int i = 0; i < cas.Length; i++)
        {
            var rr = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ctx = ctx, Ca = cas[i], ReadBlockRole = cas[i] == 50 ? "handBuff" : null, CommitRandom = true });
            string want = "ca_scope_p3_not_implemented:ca=" + cas[i] + ":kind=" + RuleCore.ClassifyCaScope(cas[i], cas[i] == 50 ? "handBuff" : null);
            R.Ok(rr.Status == TargetStatus.Unsupported && rr.Error == want && rr.Cards != null && rr.Cards.Count == 0 && rr.RandomDraws == 0 && !rr.ProducesChoiceSet, "neg.caScope.p3Unsupported.ca" + cas[i], CaCode(rr));
        }
        var u1 = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ctx = ctx, Ca = 30, ReadBlockRole = null, CommitRandom = true });
        R.Ok(u1.Status == TargetStatus.Unsupported && u1.Error == "ca_scope_not_cascope:unit_board:ca=30" && u1.RandomDraws == 0 && u1.Cards.Count == 0, "neg.caScope.ca30.boardIsNotCaScope", CaCode(u1));
        var u2 = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ctx = ctx, Ca = 30, ReadBlockRole = "ta50", CommitRandom = true });
        R.Ok(u2.Status == TargetStatus.Unsupported && u2.Error == "ca_scope_p3_not_implemented:ca=30:kind=CardPool" && u2.RandomDraws == 0 && u2.Cards.Count == 0, "neg.caScope.ca30.ta50IsCardPoolP3", CaCode(u2));
        var u3 = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ctx = ctx, Ca = 9999, ReadBlockRole = null, CommitRandom = true });
        R.Ok(u3.Status == TargetStatus.Unsupported && u3.Error == "ca_scope_unclassified:ca=9999" && u3.RandomDraws == 0 && u3.Cards.Count == 0, "neg.caScope.unknownCaUnclassified", CaCode(u3));
        var u4 = RuleCore.ResolveCaCardPool(new CaScopeRequest { Ctx = ctx, Ca = 30, ReadBlockRole = "ta150", CommitRandom = true });
        R.Ok(u4.Status == TargetStatus.Unsupported && u4.Error == "ca_scope_unclassified:ca=30" && u4.RandomDraws == 0 && u4.Cards.Count == 0, "neg.caScope.ca30.ta150UnresolvedNotCardPoolNotUnit", CaCode(u4));
        R.Ok(ctx.RandomNumbersIndex == rng0 && ctx.Events.Count == ev0, "neg.caScope.zeroRngZeroEvents", "rng=" + rng0 + "->" + ctx.RandomNumbersIndex + " events=" + ev0 + "->" + ctx.Events.Count);
        R.Ok(RuleCore.ClassifyCaScope(9999, null) == CaScopeKind.Unsupported && RuleCore.ClassifyCaScope(30, "unknownRole") == CaScopeKind.Unsupported, "neg.caScope.classifyUnknownNeverGuesses", "ca9999=" + RuleCore.ClassifyCaScope(9999, null) + " ca30unknownRole=" + RuleCore.ClassifyCaScope(30, "unknownRole"));
    }

    static void NegIsLegal(OwnerAssertReporter R, List<CardDef> pool)
    {
        var a = BuildArena(pool, SeedBase + 931);
        if (!ArenaReady(a)) { R.Ok(false, "neg.isLegal.arena", "fixture"); return; }
        PickGateSpec gsc = null, da = null, s5 = null;
        RuleCore.TryGetCardPickGate(Get(pool, "GSC4"), out gsc);
        RuleCore.TryGetCardPickGate(Get(pool, "DA60"), out da);
        RuleCore.TryGetActiveAbilityPickGate(Get(pool, "SOR5"), CardDef.ActiveAbilityObject, false, out s5);
        var pick = gsc != null ? RuleCore.EvaluatePickGate(a.Ctx, gsc, 0, null) : null;
        var clone = new UnitState(a.Ctx.NewInstance(FakeUnit("B504_CLONE_INF", 2, 4, 1, KwInf)), false);
        R.Ok(pick != null && pick.Decision == PickDecision.PlayerMustPick && RuleCore.IsLegalPickCandidate(pick, a.Inf) && RuleCore.IsLegalPickCandidate(pick, a.InfB)
              && !RuleCore.IsLegalPickCandidate(pick, a.Veh) && !RuleCore.IsLegalPickCandidate(pick, clone) && !RuleCore.IsLegalPickCandidate(pick, null) && !RuleCore.IsLegalPickCandidate(null, a.Inf) && !RuleCore.IsLegalPickCandidate(null, null),
            "neg.isLegal.referenceMembershipAndNullSafe", pick == null ? "null" : Code(pick) + " inf=" + RuleCore.IsLegalPickCandidate(pick, a.Inf) + " cloneSameCardFalse=" + !RuleCore.IsLegalPickCandidate(pick, clone) + " veh=" + RuleCore.IsLegalPickCandidate(pick, a.Veh));
        var noPick = da != null ? RuleCore.EvaluatePickGate(a.Ctx, da, 0, null) : null;
        R.Ok(noPick != null && noPick.Decision == PickDecision.NoPickNeeded && !RuleCore.IsLegalPickCandidate(noPick, a.Veh) && !RuleCore.IsLegalPickCandidate(noPick, a.Inf), "neg.isLegal.noPickNeededFalseForAny", noPick == null ? "null" : Code(noPick));
        var caster = PlaceReady(a.Ctx, 0, 7, Get(pool, "SOR5"));
        var auto = s5 != null && caster != null ? RuleCore.EvaluatePickGate(a.Ctx, s5, 0, caster) : null;
        R.Ok(auto != null && auto.Decision == PickDecision.AutoSelf && !RuleCore.IsLegalPickCandidate(auto, caster) && !RuleCore.IsLegalPickCandidate(auto, a.Inf), "neg.isLegal.autoSelfFalseForAny", auto == null ? "null" : Code(auto));
    }

    static void SectionNeg(OwnerAssertReporter R, List<CardDef> pool, List<CardDef> hidden)
    {
        NegGates(R, pool);
        NegResolveUnitTargets(R, pool);
        NegCaScope(R, pool);
        NegIsLegal(R, pool);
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
            var hidden = CardDatabase.LoadHiddenCardVariants();
            R.Ok(pool != null && pool.Count == 1142, "data.host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count == 1351 && truthFile != null && truthFile.cards != null && truthFile.cards.Length == 1351,
                "data.host.truth.loaded", "count=" + CardAbilitiesTruth.Count + " fileCards=" + (truthFile == null || truthFile.cards == null ? -1 : truthFile.cards.Length));
            R.Ok(hidden != null && hidden.Count == 27, "data.host.hiddenVariants.loaded", "count=" + (hidden == null ? -1 : hidden.Count));
            if (pool == null || pool.Count == 0 || truthFile == null || truthFile.cards == null) { R.Finish(); return; }
            var truthCards = truthFile.cards;
            var hiddenList = hidden ?? new List<CardDef>();
            R.Section("DATA", delegate { SectionData(R, pool, truthCards, hiddenList); });
            R.Section("GOLD", delegate { SectionGold(R, pool); });
            R.Section("POS", delegate { SectionPos(R, pool); });
            R.Section("NEG", delegate { SectionNeg(R, pool, hiddenList); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); RuleCore.ResetAtomTruthPickCacheForTest(); }
        R.Finish();
    }
}
