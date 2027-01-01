// B540_AtomGateBoardCriteria_Assert.cs — 会话511 · Wave3 · 闸 II「actingCardCriteria / boardCriteria / countCriteria」只读合同断言
//
// 被测 = Core/StructuredAbility_AtomComposer_GateBoardCriteria.cs（AtomGateBoardCriteria / AtomGateBCInput / AtomGateBCResult）
//        —— 只读合同：零生产调用、不改行为、自然认领 Δ0。
// 原版依据（第一权威 Ghidra d:/2/tools/decomp_full/；本会话逐句实读，详见产品文件头与报告）：
//   · CardAbility__CanTriggerAbility.c:131-141  acting → target → board 的短路 &&（本闸只第 1、3 条）
//   · FilterMethods__CheckIfMeetsCriteria.c:52-59 / :60-75 / :158-166 / :203-408   acting 位：null/false、any 直接真、self 只比身份、常规 15 步
//   · BoardAnalysis__MeetsCriteria.c:33-52 / :53-93 / :95-118 / :119-146 / :148  board：null/countCriteria、playerTurn、RandomChance、GetTargets(checkMaxTargets=1)、加权、比较档、LogError 后恒真
//   · BoardCriteria__.ctor.c:4 triggerIf 初值 1，但 raw 序列化真值大量为 0（truth 原值权威）
// 夹具类别：A) live truth 全 1351 张只读分布（行/卡、池内/池外、休眠残键 K04 分类）；
//          B) 真 truth DTO + 真 CardDef/棋盘快照的 acting / board / countCriteria 正例/负例/边界；
//          C) 合成 DTO 的闭集外/哨兵/RNG 裁剪/maxTargets 边界；
//          D) 每次调用前后 BattleContext 深快照 + 全 DTO 计数器零变化；穷举 live 形状均 Decided 或如实 Indeterminate、零异常零 RNG。
// 仅 Editor/ownerprobe L1 合同自测；不是原版动态对拍/批验收。⛔ 不改 truth/台账/旧断言/旧 lane/既有组件。
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using RuleEngine;
using UnityEngine;

public static class B540_AtomGateBoardCriteria_Assert
{
    const string Tag = "B540GATEBC";
    const int Seed = 540000;
    static List<CardDef> _pool;
    static HashSet<string> _poolIds;

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  夹具（同 B530/B536/B538：CardDatabase.Load 真池 + 合成确定性督军/PAD/部队；不跑 Unity/游戏）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static CardAbilitiesTruth.CardDto Tr(string id) { return CardAbilitiesTruth.Find(id); }
    static CardAbilitiesTruth.AbilityDto Ab(string id, int ai)
    {
        var t = Tr(id);
        return t != null && t.abilities != null && ai >= 0 && ai < t.abilities.Length ? t.abilities[ai] : null;
    }
    static CardAbilitiesTruth.CriteriaDto Act(string id, int ai) { var a = Ab(id, ai); return a != null ? a.actingCardCriteria : null; }
    static CardAbilitiesTruth.CriteriaDto Bd(string id, int ai) { var a = Ab(id, ai); return a != null ? a.boardCriteria : null; }
    static CardDef Get(string id)
    {
        if (_pool == null || id == null) return null;
        for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id == id) return _pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B540_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef Troop(string id, int attack, int health, int range, int keyword = -1)
    {
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: "Infantry");
        if (keyword >= 0) c.AttachKeywordId(keyword);
        return c;
    }
    static BattleContext Ctx(int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B540_HERO0") }, new List<CardDef> { Hero("B540_HERO1") }, seed: seed, shuffle: false, cardPool: _pool);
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
        ctx.Players[p].Board[slot] = u; return u;
    }
    static int CountOnBoard(BattleContext ctx, int p) { int n = 0; for (int s = 0; s < 9; s++) if (ctx.Players[p].Board[s] != null) n++; return n; }
    /// <summary>不上棋盘的单位快照（thisCard/actingCard 载体，只读身份/卡面；计数只看棋盘，不把它算进去）。</summary>
    static UnitState Ghost(BattleContext ctx, string id, int attack, int health, int range, int keyword = -1) { var u = new UnitState(ctx.NewInstance(Troop(id, attack, health, range, keyword)), false) { Exhausted = false }; u.SetOwnerSeat(0); return u; }

    static AtomGateBCInput In(BattleContext ctx, int owner, UnitState thisCard, UnitState acting = null, UnitState target = null)
    {
        return new AtomGateBCInput { Ctx = ctx, Owner = owner, ThisCard = thisCard, ActingCard = acting, TargetCard = target };
    }
    static AtomGateBCInput Roll(AtomGateBCInput x, int roll) { x.PrecomputedRandomRoll = roll; return x; }
    static bool Has(string[] arr, string s) { if (arr == null) return false; for (int i = 0; i < arr.Length; i++) if (arr[i] == s) return true; return false; }
    static string J(string[] arr) { return arr == null ? "[]" : "[" + string.Join(",", arr) + "]"; }

    // ── 零写 / 零 RNG 观测：BattleContext 深快照 + 全 DTO ForTest 计数（只读）────────────────────────────────
    static string Sig(BattleContext ctx)
    {
        if (ctx == null) return "ctx=null";
        var sb = new StringBuilder();
        sb.Append("ri=").Append(ctx.RandomNumbersIndex).Append(";ev=").Append(ctx.Events.Count).Append(";sig=").Append(ctx.Signals.Count).Append(";act=").Append(ctx.Active).Append(";turn=").Append(ctx.Turn).Append(";dead=").Append(ctx.DeadUnits.Count);
        for (int p = 0; p < 2; p++)
        {
            var ps = ctx.Players[p];
            sb.Append("|P").Append(p).Append(":E=").Append(ps.Energy).Append("/").Append(ps.MaxEnergy).Append(";H=").Append(ps.Hand.Count).Append(";D=").Append(ps.Deck.Count).Append(";X=").Append(ps.Discard.Count).Append(";B=");
            for (int s = 0; s < 9; s++)
            {
                var u = ps.Board[s];
                if (u == null) { sb.Append("-,"); continue; }
                sb.Append(u.GetHashCode()).Append(":").Append(u.Health).Append("/").Append(u.MaxHealth).Append(":").Append(u.CurrentMeleeAttack).Append("/").Append(u.CurrentRangeAttack).Append(u.Exhausted ? "x" : "o").Append(u.IsRemnant ? "r" : "n").Append(u.IsAlive ? "a" : "d").Append(",");
            }
        }
        return sb.ToString();
    }
    static string Counters()
    {
        return RuleCore.StructuredAtomExecutionsForTest + "," + RuleCore.StructuredAtomStepsForTest + "," + RuleCore.StructuredAtomAppliedForTest + "," + RuleCore.StructuredAtomStunnedForTest + "," + RuleCore.StructuredAtomBuffedForTest + "," + RuleCore.StructuredAtomDeclinedForTest + "," + RuleCore.StructuredAtomDriftRejectsForTest + ","
            + RuleCore.StructuredAtomRowComposerRunsForTest + "," + RuleCore.StructuredAtomRowComposerStepsForTest + "," + RuleCore.StructuredAtomRowComposerHitsForTest + "," + RuleCore.StructuredAtomRowComposerDeclinedForTest + "," + RuleCore.StructuredAtomRowComposerDriftForTest + ","
            + RuleCore.StructuredAtomRowComposerHealsForTest + "," + RuleCore.StructuredAtomRowComposerHealActualForTest + "," + RuleCore.StructuredAtomRowComposerStatHitsForTest + "," + RuleCore.StructuredAtomRowComposerTraitHitsForTest + ","
            + RuleCore.StructuredAtomRowComposerCreateRowsForTest + "," + RuleCore.StructuredAtomRowComposerCreateRoundsForTest + "," + RuleCore.StructuredAtomRowComposerCreateLandedForTest + "," + RuleCore.StructuredAtomRowComposerCreateOverflowForTest + "," + RuleCore.StructuredAtomRowComposerCreateBroadcastsForTest + "," + RuleCore.StructuredAtomRowComposerCreateSabotageForTest + ","
            + RuleCore.StructuredGsc45ExecutionsForTest + "," + RuleCore.StructuredTalentGrantExecutionsForTest + ","
            + RuleCore.StructuredChoiceCa100ExecutionsForTest + "," + RuleCore.StructuredChoiceCa100RowsForTest + "," + RuleCore.StructuredChoiceCa100CreatedForTest + "," + RuleCore.StructuredChoiceCa100OverflowForTest + "," + RuleCore.StructuredChoiceCa100DriftRejectsForTest + ","
            + RuleCore.StructuredChoiceDynExecutionsForTest + "," + RuleCore.StructuredChoiceDynRowsForTest + "," + RuleCore.StructuredChoiceDynSummonedForTest + "," + RuleCore.StructuredChoiceDynCreatedForTest + "," + RuleCore.StructuredChoiceDynOverflowForTest + "," + RuleCore.StructuredChoiceDynDriftRejectsForTest;
    }
    static AtomGateBCResult Pure(BattleContext ctx, Func<AtomGateBCResult> f, out bool pure)
    {
        string s0 = Sig(ctx), k0 = Counters();
        AtomGateBCResult r = f();
        pure = Sig(ctx) == s0 && Counters() == k0;
        return r;
    }
    /// <summary>调用合同 + 断言：三态、形状/原因关键词、可选标志、纯只读零 RNG 零计数。</summary>
    static AtomGateBCResult Check(OwnerAssertReporter R, BattleContext ctx, string name, Func<AtomGateBCResult> f, AtomGateBCVerdict v,
        string shapeNeedle = null, string reasonNeedle = null, bool? vacuous = null, bool? needsRandom = null, bool? countDelegated = null, bool? countDormant = null)
    {
        bool pure;
        AtomGateBCResult r = Pure(ctx, f, out pure);
        bool ok = pure && r != null && r.Verdict == v;
        if (ok && shapeNeedle != null) ok = r.Shape != null && r.Shape.IndexOf(shapeNeedle, StringComparison.Ordinal) >= 0;
        if (ok && reasonNeedle != null) ok = r.Reason != null && r.Reason.IndexOf(reasonNeedle, StringComparison.Ordinal) >= 0;
        if (ok && vacuous.HasValue) ok = r.Vacuous == vacuous.Value;
        if (ok && needsRandom.HasValue) ok = r.NeedsRandom == needsRandom.Value;
        if (ok && countDelegated.HasValue) ok = r.CountLayerDelegated == countDelegated.Value;
        if (ok && countDormant.HasValue) ok = r.CountDormant == countDormant.Value;
        R.Ok(ok, name, (r == null ? "null" : r.ToString()) + (pure ? "" : " [IMPURE: ctx/counters changed]") + (ok ? "" : " | expect " + v + (shapeNeedle != null ? " shape~" + shapeNeedle : "") + (reasonNeedle != null ? " reason~" + reasonNeedle : "")));
        return r;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  S0 宿主/API
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionHost(OwnerAssertReporter R)
    {
        R.Ok(_pool != null && _pool.Count >= 1142, "host.pool.loaded", "pool=" + (_pool == null ? -1 : _pool.Count));
        R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count == 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
        var ty = typeof(AtomGateBoardCriteria);
        R.Ok(ty.IsAbstract && ty.IsSealed && ty.IsPublic, "api.staticClass", ty.FullName);
        FieldInfo[] allF = ty.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        int storageFields = 0; for (int i = 0; i < allF.Length; i++) if (!allF[i].IsLiteral) storageFields++;
        R.Ok(storageFields == 0, "api.zeroStaticFields.noNewStorage", "nonLiteralFields=" + storageFields + " (const literals=" + (allF.Length - storageFields) + " 不占存储)");
        // 公开表面：只读合同三入口 + 两谓词
        R.Ok(ty.GetMethod("EvaluateActingCardCriteria", BindingFlags.Public | BindingFlags.Static) != null && ty.GetMethod("EvaluateBoardCriteria", BindingFlags.Public | BindingFlags.Static) != null
            && ty.GetMethod("EvaluateAbilityCriteria", BindingFlags.Public | BindingFlags.Static) != null, "api.entrypoints.present", "acting/board/ability");
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  S1 live truth 全 1351 张只读分布（行 / 卡 · 池内 / 池外 · 休眠残键 K04）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionData(OwnerAssertReporter R)
    {
        var asset = Resources.Load<TextAsset>(CardAbilitiesTruth.ResourcePath);
        var doc = asset != null ? JsonUtility.FromJson<CardAbilitiesTruth.FileDto>(asset.text) : null;
        if (doc == null || doc.cards == null) { R.Ok(false, "data.truthtext.reload", "Resources cards_truth 文本缺失"); return; }
        R.Ok(doc.cards.Length == 1351, "data.truthtext.count", "cards=" + doc.cards.Length);

        int aRows = 0, aIn = 0, aTa0 = 0, aTa10 = 0, aTa20 = 0, aTaOther = 0, aInTa0 = 0, aInTa10 = 0, aInTa20 = 0;
        var aCards = new HashSet<string>(); var aInCards = new HashSet<string>(); var aTa0Cards = new HashSet<string>(); var aInTa0Cards = new HashSet<string>();
        int bRows = 0, bIn = 0; var bCards = new HashSet<string>(); var bInCards = new HashSet<string>();
        int bPt0 = 0, bPt10 = 0, bPt20 = 0, bPtOther = 0, bCo0 = 0, bCo10 = 0, bCoOther = 0;
        int bTi0 = 0, bTi1 = 0, bTi2 = 0, bTi3 = 0, bTi8 = 0, bTiOther = 0, bInTi0 = 0;
        int bCcAbsent = 0, bCcActive = 0, bInCcAbsent = 0, bInCcActive = 0;
        int bCcTa0 = 0, bCcTa10 = 0, bCcTa50 = 0, bCcTa60 = 0, bCcTa160 = 0, bCcTa162 = 0, bInCcTa0 = 0, bInCcTa10 = 0, bInCcTa50 = 0, bInCcTa60 = 0, bInCcTa160 = 0, bInCcTa162 = 0;
        int bPtLive = 0, bPtLiveIn = 0, bCountDormant = 0, bCountDormantIn = 0, bWhollyVac = 0, bWhollyVacIn = 0, bRandom = 0, bRandomIn = 0, bCompared = 0, bComparedIn = 0, bCountAbsentTi123 = 0;
        int mRows = 0, mIn = 0; var mCards = new HashSet<string>();
        foreach (var c in doc.cards)
        {
            if (c == null || c.abilities == null) continue;
            bool pin = _poolIds.Contains(c.id);
            foreach (var ab in c.abilities)
            {
                if (ab == null) continue;
                var act = ab.actingCardCriteria;
                if (!AtomGateBoardCriteria.CriteriaSemanticallyAbsent(act))
                {
                    aRows++; aCards.Add(c.id); if (pin) { aIn++; aInCards.Add(c.id); }
                    int ta = act.targetsAffected;
                    if (ta == 0) { aTa0++; aTa0Cards.Add(c.id); if (pin) { aInTa0++; aInTa0Cards.Add(c.id); } }
                    else if (ta == 10) { aTa10++; if (pin) aInTa10++; }
                    else if (ta == 20) { aTa20++; if (pin) aInTa20++; }
                    else aTaOther++;
                }
                var bc = ab.boardCriteria;
                if (!AtomGateBoardCriteria.BoardCriteriaStrictNeutral(bc))
                {
                    bRows++; bCards.Add(c.id); if (pin) { bIn++; bInCards.Add(c.id); }
                    int pt = bc.playerTurn, co = bc.countOptions, ti = bc.triggerIf, rv = bc.referenceValue;
                    if (pt == 0) bPt0++; else if (pt == 10) bPt10++; else if (pt == 20) bPt20++; else bPtOther++;
                    if (co == 0) bCo0++; else if (co == 10) bCo10++; else bCoOther++;
                    if (ti == 0) { bTi0++; if (pin) bInTi0++; } else if (ti == 1) bTi1++; else if (ti == 2) bTi2++; else if (ti == 3) bTi3++; else if (ti == 8) bTi8++; else bTiOther++;
                    bool ccActive = bc.countCriteria != null && !AtomGateBoardCriteria.CriteriaSemanticallyAbsent(bc.countCriteria.ToCriteriaDto());
                    int ccTa = ccActive ? bc.countCriteria.targetsAffected : -1;
                    if (ccActive)
                    {
                        bCcActive++; if (pin) bInCcActive++;
                        if (ccTa == 0) { bCcTa0++; if (pin) bInCcTa0++; }
                        else if (ccTa == 10) { bCcTa10++; if (pin) bInCcTa10++; }
                        else if (ccTa == 50) { bCcTa50++; if (pin) bInCcTa50++; }
                        else if (ccTa == 60) { bCcTa60++; if (pin) bInCcTa60++; }
                        else if (ccTa == 160) { bCcTa160++; if (pin) bInCcTa160++; }
                        else if (ccTa == 162) { bCcTa162++; if (pin) bInCcTa162++; }
                    }
                    else { bCcAbsent++; if (pin) bInCcAbsent++; }
                    bool ptLive = pt == 10 || pt == 20;
                    bool compared = (ti == 1 || ti == 2 || ti == 3) && ccActive && ccTa != 0;
                    if (ptLive) { bPtLive++; if (pin) bPtLiveIn++; }
                    if (ccActive && !compared) { bCountDormant++; if (pin) bCountDormantIn++; }
                    if (pt == 0 && ti == 0) { bWhollyVac++; if (pin) bWhollyVacIn++; }
                    if (ti == 8 && rv > 0) { bRandom++; if (pin) bRandomIn++; }
                    if (compared) { bCompared++; if (pin) bComparedIn++; }
                    if ((ti == 1 || ti == 2 || ti == 3) && !ccActive) bCountAbsentTi123++;
                }
                var mc = ab.multiCountCriteria;
                if (!AtomGateBoardCriteria.CriteriaSemanticallyAbsent(mc)) { mRows++; mCards.Add(c.id); if (pin) mIn++; }
            }
        }
        // —— actingCardCriteria 分布（全 truth 132 行/110 卡；engine 主池 93 行/86 卡）——
        R.Ok(aRows == 132 && aCards.Count == 110 && aIn == 93 && aInCards.Count == 86, "data.acting.active.rowsCards.inPool", "all=" + aRows + "行/" + aCards.Count + "卡 inPool=" + aIn + "行/" + aInCards.Count + "卡");
        R.Ok(aTa0 == 13 && aTa10 == 89 && aTa20 == 30 && aTaOther == 0, "data.acting.closedSet.only_0_10_20", "ta0=" + aTa0 + " ta10=" + aTa10 + " ta20=" + aTa20 + " other=" + aTaOther);
        R.Ok(aInTa0 == 10 && aInTa10 == 53 && aInTa20 == 30, "data.acting.inPool.byTa", "inPool ta0=" + aInTa0 + " ta10=" + aInTa10 + " ta20=" + aInTa20);
        R.Ok(aTa0 == 13 && aTa0Cards.Count == 11 && aInTa0 == 10 && aInTa0Cards.Count == 9, "data.acting.ta0any.dormantResidue", "ta=0(any) 但带非零筛选格：全truth " + aTa0 + "行/" + aTa0Cards.Count + "卡 池内 " + aInTa0 + "行/" + aInTa0Cards.Count + "卡 ⇒ 休眠残键（只入闸不施加）");
        R.Ok(!_poolIds.Contains("ef42ad6c970ec5f49804b1f9f9ad5685") && !_poolIds.Contains("a3f0dda16acf35140add842152477c94") && !_poolIds.Contains("1c7892a2816a53d4388d6dc5272853b6"), "data.pool.excludes.duststorm/selfdestructTemplate/warpstorm", "三者均属 truth 池外 224 件（模板/非主池）");

        // —— boardCriteria 分布（全 truth 130 行/91 卡；engine 主池 102 行/75 卡）——
        R.Ok(bRows == 130 && bCards.Count == 91 && bIn == 102 && bInCards.Count == 75, "data.board.active.rowsCards.inPool", "all=" + bRows + "行/" + bCards.Count + "卡 inPool=" + bIn + "行/" + bInCards.Count + "卡");
        R.Ok(bPt0 == 70 && bPt10 == 49 && bPt20 == 11 && bPtOther == 0, "data.board.playerTurn", "0=" + bPt0 + " 10=" + bPt10 + " 20=" + bPt20 + " other=" + bPtOther);
        R.Ok(bCo0 == 130 && bCo10 == 0 && bCoOther == 0, "data.board.countOptions.only0live", "countOptions=0:" + bCo0 + " 10:" + bCo10 + " other:" + bCoOther + " ⇒ 加权档 live 0 行（合同仍收 10，合成断言）");
        R.Ok(bTi0 == 53 && bTi1 == 17 && bTi2 == 41 && bTi3 == 17 && bTi8 == 2 && bTiOther == 0 && bInTi0 == 35, "data.board.triggerIf", "0=" + bTi0 + "(inPool " + bInTi0 + ") 1=" + bTi1 + " 2=" + bTi2 + " 3=" + bTi3 + " 8=" + bTi8 + " other=" + bTiOther);
        R.Ok(bCcActive == 88 && bCcAbsent == 42 && bInCcActive == 77 && bInCcAbsent == 25, "data.board.countCriteria.active/absent", "active=" + bCcActive + " absent=" + bCcAbsent + " inPool active=" + bInCcActive + " absent=" + bInCcAbsent);
        R.Ok(bCcTa0 == 3 && bCcTa10 == 39 && bCcTa50 == 2 && bCcTa60 == 10 && bCcTa160 == 30 && bCcTa162 == 4, "data.countCriteria.ta.total", "0:" + bCcTa0 + " 10:" + bCcTa10 + " 50:" + bCcTa50 + " 60:" + bCcTa60 + " 160:" + bCcTa160 + " 162:" + bCcTa162);
        R.Ok(bInCcTa0 == 3 && bInCcTa10 == 37 && bInCcTa50 == 2 && bInCcTa60 == 10 && bInCcTa160 == 21 && bInCcTa162 == 4, "data.countCriteria.ta.inPool", "0:" + bInCcTa0 + " 10:" + bInCcTa10 + " 50:" + bInCcTa50 + " 60:" + bInCcTa60 + " 160:" + bInCcTa160 + " 162:" + bInCcTa162);
        // —— K04 休眠残键分类 ——
        R.Ok(bWhollyVac == 11 && bWhollyVacIn == 10, "K04.board.whollyVacuous(pt=0&ti=0)", "全truth " + bWhollyVac + "行 / 池内 " + bWhollyVacIn + "行：无 playerTurn 且 triggerIf=0 ⇒ 整条恒真（countCriteria/referenceValue 皆不参与）");
        R.Ok(bCountDormant == 13 && bCountDormantIn == 10, "K04.board.countCriteriaDormant", "countCriteria 非零但原版不比/整段跳过：" + bCountDormant + "行（池内 " + bCountDormantIn + "行）");
        R.Ok(bPtLive == 60 && bPtLiveIn == 37, "K04.board.playerTurnLive", "playerTurn∈{10,20} 真闸：" + bPtLive + "行/" + "池内 " + bPtLiveIn + "行；其中 ti=0 时仅 playerTurn 为活闸、计数/参考值休眠");
        R.Ok(bRandom == 2 && bRandomIn == 0, "K04.board.randomChance.truthOnly", "triggerIf=8&ref>0：" + bRandom + "行（Dust Storm ×2）全在池外；池内 0 行 ⇒ 生产池今日无主动随机闸");
        R.Ok(bCompared == 75 && bComparedIn == 67, "data.board.countCompared.rows", "triggerIf∈{1,2,3}∧countCriteria非零∧ta!=0：" + bCompared + "行（池内 " + bComparedIn + "行）为真正计BN比较档");
        R.Ok(bCountAbsentTi123 == 0, "data.board.ti123.countAbsent.zeroLive", "ti∈{1,2,3} 但 countCriteria 全 0 的 live 行=" + bCountAbsentTi123 + "（0 ⇒ 该分支仅合成边界）");
        R.Ok(mRows == 18 && mCards.Count == 15 && mIn == 16, "data.multiCountCriteria.outOfScope.info", "放大器 multiCountCriteria 非零 " + mRows + "行/" + mCards.Count + "卡（池内 " + mIn + "行）—— 不属本闸、未评、未改");
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  S2 actingCardCriteria —— 真 truth + 真 CardDef / 合成确定性部队
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionActing(OwnerAssertReporter R)
    {
        // —— A0：缺席/全 0 ——
        Check(R, null, "acting.null.absentPass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(null, null); }, AtomGateBCVerdict.Pass, "absent", null, true);
        Check(R, null, "acting.zeroDto.absentPass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(null, new CardAbilitiesTruth.CriteriaDto()); }, AtomGateBCVerdict.Pass, "absent", null, true);
        R.Ok(AtomGateBoardCriteria.CriteriaSemanticallyAbsent(new CardAbilitiesTruth.CriteriaDto()) && !AtomGateBoardCriteria.CriteriaSemanticallyAbsent(new CardAbilitiesTruth.CriteriaDto { friendlyUnits = 1 }), "acting.absentPredicate", "all-zero absent; friendlyUnits=1 active");

        // —— A1：真 truth AM7 Vox Operator ab0：ta10 · friendlyUnits=1 · includeMinions=1 · keywordFilter=10 ——
        var ctx = Ctx(Seed + 11);
        var am7 = Act("AM7", 0);
        R.Ok(am7 != null && am7.targetsAffected == 10 && am7.friendlyUnits == 1 && am7.includeMinions == 1 && am7.keywordFilter == 10 && am7.enemyUnits == 0 && am7.includeHero == 0, "acting.AM7.truthShape", "ta=" + (am7 == null ? -99 : am7.targetsAffected));
        var carrier = Place(ctx, 0, 0, Get("AM7"));
        var veh = Place(ctx, 0, 1, Troop("B540_OWN_VEH_AM7", 2, 3, 1, 10));
        var inf = Place(ctx, 0, 2, Troop("B540_OWN_INF_AM7", 2, 3, 1, 5));
        var foeVeh = Place(ctx, 1, 1, Troop("B540_FOE_VEH_AM7", 2, 3, 1, 10));
        var ownHero = ctx.Players[0].Warlord;
        R.Ok(carrier != null && veh != null && inf != null && foeVeh != null && ownHero != null && ReferenceEquals(Get("AM7"), carrier.Card), "acting.AM7.fixture.realCardDef", "carrier=" + (carrier == null ? "null" : carrier.Name));
        Check(R, ctx, "acting.AM7.friendlyVehicleKw10.pass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, veh), am7); }, AtomGateBCVerdict.Pass, "allFiltered(ta=10)", "TargetCriteriaEval.Matches", false);
        Check(R, ctx, "acting.AM7.friendlyInfantryKw5.reject", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, inf), am7); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", null, false);
        Check(R, ctx, "acting.AM7.enemyVehicle.rejectByFriendlyUnits", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, foeVeh), am7); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", null, false);
        Check(R, ctx, "acting.AM7.friendlyHero.rejectByIncludeMinions", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, ownHero), am7); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", null, false);
        Check(R, ctx, "acting.AM7.actingNull.reject", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, null), am7); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", "evaluatedCard=null");
        Check(R, ctx, "acting.AM7.noOwner.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, -1, carrier, veh), am7); }, AtomGateBCVerdict.Indeterminate, "allFiltered(ta=10)", "owner");
        Check(R, ctx, "acting.AM7.noThisCard.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, null, veh), am7); }, AtomGateBCVerdict.Indeterminate, "allFiltered(ta=10)", "thisCard");
        // 离场候选：无 ActingSide ⇒ Indeterminate；带侧别快照（原版读候选 isPlayer +0x40）⇒ 仍按原语义 Pass
        ctx.Players[0].Board[1] = null;
        Check(R, ctx, "acting.AM7.offBoardNoSide.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, veh), am7); }, AtomGateBCVerdict.Indeterminate, "allFiltered(ta=10)", null);
        Check(R, ctx, "acting.AM7.offBoardWithActingSide0.pass", delegate { var x = In(ctx, 0, carrier, veh); x.ActingSide = 0; return AtomGateBoardCriteria.EvaluateActingCardCriteria(x, am7); }, AtomGateBCVerdict.Pass, "allFiltered(ta=10)", "TargetCriteriaEval.Matches");
        Check(R, ctx, "acting.AM7.offBoardWithActingSide1.reject", delegate { var x = In(ctx, 0, carrier, veh); x.ActingSide = 1; return AtomGateBoardCriteria.EvaluateActingCardCriteria(x, am7); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", null);

        // —— A2：真 truth EC1 Sonic Blaster Noise Marine ab0：ta=20 self（只比 thisCard 与 actingCard 身份）——
        var c2 = Ctx(Seed + 12);
        var ec1 = Place(c2, 0, 0, Get("EC1"));
        var other = Place(c2, 0, 1, Troop("B540_OTHER_EC1", 1, 2, 1));
        var actEc1 = Act("EC1", 0);
        R.Ok(ec1 != null && other != null && actEc1 != null && actEc1.targetsAffected == 20, "acting.EC1.truthShape.self", "ta=" + (actEc1 == null ? -99 : actEc1.targetsAffected));
        Check(R, c2, "acting.EC1.selfSameObject.pass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c2, 0, ec1, ec1), actEc1); }, AtomGateBCVerdict.Pass, "self(ta=20)", "==", false);
        Check(R, c2, "acting.EC1.selfOtherObject.reject", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c2, 0, ec1, other), actEc1); }, AtomGateBCVerdict.Reject, "self(ta=20)", null, false);
        Check(R, c2, "acting.EC1.selfNullCandidate.reject", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c2, 0, ec1, null), actEc1); }, AtomGateBCVerdict.Reject, "self(ta=20)", "evaluatedCard=null");
        Check(R, c2, "acting.EC1.selfNullThisCard.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c2, 0, null, ec1), actEc1); }, AtomGateBCVerdict.Indeterminate, "self(ta=20)", "thisCard");
        // self 档下“其它筛选格非零”也不读（合成：ta=20 + 一堆不匹配筛格仍只看身份）
        var synthSelf = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20, friendlyUnits = 1, includeMinions = 1, keywordFilter = 10, conditionsFilter = 220, excludeCondition = 1 };
        var rSelf = Check(R, c2, "acting.synth.selfIgnoresAllOtherFields", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c2, 0, ec1, other), synthSelf); }, AtomGateBCVerdict.Reject, "self(ta=20)", null);
        R.Ok(rSelf.DormantFields.Length == 5 && Has(rSelf.DormantFields, "friendlyUnits") && Has(rSelf.DormantFields, "conditionsFilter") && Has(rSelf.DormantFields, "excludeCondition") && !Has(rSelf.DormantFields, "targetsAffected"), "acting.synth.selfDormantFieldsListed", "dormant=" + J(rSelf.DormantFields));
        var rSelfSame = Check(R, c2, "acting.synth.selfIgnoresFilters.sameStillPass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c2, 0, ec1, ec1), synthSelf); }, AtomGateBCVerdict.Pass, "self(ta=20)", null);

        // —— A3：真 truth AM56 Vengeance for Cadia ab0：raw 带 friendlyUnits/includeMinions/keywordFilter 但 ta 缺席=0(any) ⇒ 休眠残键 ——
        var am56 = Act("AM56", 0);
        R.Ok(am56 != null && am56.targetsAffected == 0 && am56.friendlyUnits == 1 && am56.includeMinions == 1 && am56.keywordFilter == 10, "acting.AM56.ab0.truthShape.anyWithFilters", "ta=" + (am56 == null ? -99 : am56.targetsAffected) + " friendlyUnits=" + (am56 == null ? -99 : am56.friendlyUnits));
        var rAny0 = Check(R, null, "acting.AM56.ab0.any.vacuousPassNoInput", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(null, am56); }, AtomGateBCVerdict.Pass, "any(ta=0)", null, true);
        R.Ok(Has(rAny0.DormantFields, "friendlyUnits") && Has(rAny0.DormantFields, "includeMinions") && Has(rAny0.DormantFields, "keywordFilter") && !Has(rAny0.DormantFields, "targetsAffected"), "acting.AM56.ab0.dormantFields", "dormant=" + J(rAny0.DormantFields));
        // 即使候选是敌方载具（若 ta=10 早已淘汰）仍恒真 — any disregards all other filters
        Check(R, ctx, "acting.AM56.ab0.any.enemyVehicleStillPass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, foeVeh), am56); }, AtomGateBCVerdict.Pass, "any(ta=0)", null, true);
        // 真 truth 池内 ta=0 第二个样本：ASH78 ab0（friendlyUnits/includeMinions/includeSpells）
        var ash78 = Act("ASH78", 0);
        var rAny1 = Check(R, ctx, "acting.ASH78.ab0.any.vacuousPass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(ctx, 0, carrier, foeVeh), ash78); }, AtomGateBCVerdict.Pass, "any(ta=0)", null, true);
        R.Ok(Has(rAny1.DormantFields, "includeSpells") && Has(rAny1.DormantFields, "friendlyUnits"), "acting.ASH78.ab0.dormantFields", "dormant=" + J(rAny1.DormantFields));

        // —— A4：ta=10 常规档里原版从不读的死格（合成）：不改变判定，只登记休眠 ——
        var synthDead = new CardAbilitiesTruth.CriteriaDto
        {
            targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, keywordFilter = 10,
            maxTargets = 2, targetSelectMethod = 3, selectFromChooseResolution = 1, includeWeapons = 1, includeHeroParts = 1, excludeTargetted = 1
        };
        var c4 = Ctx(Seed + 14);
        var am7b = Place(c4, 0, 0, Get("AM7"));
        var veh2 = Place(c4, 0, 1, Troop("B540_OWN_VEH_DEAD", 2, 3, 1, 10));
        var rDead = Check(R, c4, "acting.synth.ta10.deadFieldsDoNotChangeVerdict", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c4, 0, am7b, veh2), synthDead); }, AtomGateBCVerdict.Pass, "allFiltered(ta=10)", null, false);
        R.Ok(Has(rDead.DormantFields, "maxTargets") && Has(rDead.DormantFields, "targetSelectMethod") && Has(rDead.DormantFields, "selectFromChooseResolution") && Has(rDead.DormantFields, "includeWeapons") && Has(rDead.DormantFields, "includeHeroParts") && Has(rDead.DormantFields, "excludeTargetted"), "acting.synth.ta10.deadFieldsListed", "dormant=" + J(rDead.DormantFields));

        // —— A5：闭集外 ta 一律 Indeterminate（不借 Matches 建池侧口径猜）——
        int[] badTas = { 30, 40, 70, 80, 90, 100, 110, 180, 200, -1 };
        for (int i = 0; i < badTas.Length; i++)
        {
            int ta = badTas[i];
            var syn = new CardAbilitiesTruth.CriteriaDto { targetsAffected = ta, friendlyUnits = 1, includeMinions = 1 };
            Check(R, c4, "acting.synth.ta" + ta + ".indeterminate", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c4, 0, am7b, veh2), syn); }, AtomGateBCVerdict.Indeterminate, "ta=" + ta, "不在已证闭集");
        }
        var synEx = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, excludeEnchantments = new int[] { 12345 } };
        Check(R, c4, "acting.synth.excludeEnchantmentsUnresolved.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c4, 0, am7b, veh2), synEx); }, AtomGateBCVerdict.Indeterminate, "allFiltered(ta=10)", "excludeEnchantments");

        // —— A6：filterSpecificCards 白名单（真 truth GOF20 Veteran Stormboy ab0 + 真 CardDef GOF6 Stormboy）——
        var c6 = Ctx(Seed + 15);
        var gof20 = Place(c6, 0, 0, Get("GOF20"));
        var gof6 = Place(c6, 0, 1, Get("GOF6"));
        var otherInf = Place(c6, 0, 2, Troop("B540_OTHER_GOF20", 1, 2, 1));
        var actGof20 = Act("GOF20", 0);
        R.Ok(gof20 != null && gof6 != null && otherInf != null && actGof20 != null && actGof20.filterSpecificCards != null && actGof20.filterSpecificCards.Length == 1 && actGof20.filterSpecificCards[0] == "GOF6" && actGof20.targetsAffected == 10, "acting.GOF20.truthShape.whitelistGOF6", "ta=" + (actGof20 == null ? -99 : actGof20.targetsAffected));
        Check(R, c6, "acting.GOF20.whitelistHitGOF6.pass", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c6, 0, gof20, gof6), actGof20); }, AtomGateBCVerdict.Pass, "allFiltered(ta=10)", null, false);
        Check(R, c6, "acting.GOF20.whitelistMissOtherMinion.reject", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c6, 0, gof20, otherInf), actGof20); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", null, false);

        // —— A7：conditionsFilter/excludeCondition → ConditionEval（真 truth DA22 Techmarine ab1：cond220 exclude + keyword10）——
        var c7 = Ctx(Seed + 16);
        var da22 = Place(c7, 0, 0, Get("DA22"));
        var healthyVeh = Place(c7, 0, 1, Troop("B540_VEH_DA22", 2, 3, 1, 10));
        var actDa22 = Act("DA22", 1);
        R.Ok(da22 != null && healthyVeh != null && actDa22 != null && actDa22.conditionsFilter == 220 && actDa22.excludeCondition == 1 && actDa22.keywordFilter == 10 && actDa22.targetsAffected == 10, "acting.DA22.ab1.truthShape.cond220exclude", "cond=" + (actDa22 == null ? -99 : actDa22.conditionsFilter) + " ex=" + (actDa22 == null ? -99 : actDa22.excludeCondition));
        Check(R, c7, "acting.DA22.ab1.healthyVehicleNotDying.passViaConditionEval", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c7, 0, da22, healthyVeh), actDa22); }, AtomGateBCVerdict.Pass, "allFiltered(ta=10)", "cond=220 ex=1", false);
        var badKwVeh = Place(c7, 0, 2, Troop("B540_INF_DA22", 2, 3, 1, 5));
        Check(R, c7, "acting.DA22.ab1.keywordMismatch.reject", delegate { return AtomGateBoardCriteria.EvaluateActingCardCriteria(In(c7, 0, da22, badKwVeh), actDa22); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", null, false);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  S3 boardCriteria —— playerTurn / 休眠档 / RandomChance / 比较档（含 countCriteria 计数层）
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionBoard(OwnerAssertReporter R)
    {
        // —— B0：缺席/严格中性 ——
        Check(R, null, "board.null.absentPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(null, null); }, AtomGateBCVerdict.Pass, "absent/neutral", null, true);
        var zero = new CardAbilitiesTruth.CriteriaDto();
        Check(R, null, "board.zeroDto.strictNeutralPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(null, zero); }, AtomGateBCVerdict.Pass, "absent/neutral", null, true);
        R.Ok(AtomGateBoardCriteria.BoardCriteriaStrictNeutral(zero) && !AtomGateBoardCriteria.BoardCriteriaStrictNeutral(new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 })
            && !AtomGateBoardCriteria.BoardCriteriaStrictNeutral(new CardAbilitiesTruth.CriteriaDto { countCriteria = new CardAbilitiesTruth.CountCriteriaDto { friendlyUnits = 1 } }), "board.strictNeutralPredicate", "all-zero neutral; playerTurn-only / cc-only non-neutral");

        // —— B1：真 truth TAU7 Marker Drone ab0 {playerTurn:10}（真 CardDef 真棋盘；无 countCriteria）——
        var bcTau7 = Bd("TAU7", 0);
        R.Ok(bcTau7 != null && bcTau7.playerTurn == 10 && bcTau7.triggerIf == 0 && bcTau7.countOptions == 0 && bcTau7.referenceValue == 0, "board.TAU7.truthShape.playerTurnSelfOnly", "pt=" + (bcTau7 == null ? -99 : bcTau7.playerTurn));
        var c1 = Ctx(Seed + 21);
        var tau7 = Place(c1, 0, 0, Get("TAU7"));
        R.Ok(tau7 != null && ReferenceEquals(Get("TAU7"), tau7.Card), "board.TAU7.fixture.realCardDef", "carrier=" + (tau7 == null ? "null" : tau7.Name));
        Check(R, c1, "board.TAU7.ptSelf.ownerTurn.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c1, 0, tau7), bcTau7); }, AtomGateBCVerdict.Pass, "playerTurn=10", "playerTurn", false);
        c1.Active = 1;
        Check(R, c1, "board.TAU7.ptSelf.enemyTurn.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c1, 0, tau7), bcTau7); }, AtomGateBCVerdict.Reject, "playerTurn=10", "≠ thisCard.isPlayer", false);
        c1.Active = 0;
        Check(R, c1, "board.TAU7.ptSelf.owner1WhenActive0.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c1, 1, tau7), bcTau7); }, AtomGateBCVerdict.Reject, "playerTurn=10", null, false);
        Check(R, c1, "board.TAU7.noCtx.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(null, 0, tau7), bcTau7); }, AtomGateBCVerdict.Indeterminate, "playerTurn=10", "ctx", null);
        Check(R, c1, "board.TAU7.noOwner.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c1, -1, tau7), bcTau7); }, AtomGateBCVerdict.Indeterminate, "playerTurn=10", "owner", null);

        // —— B2：真 truth 池外 Warp Storm ab1 {playerTurn:20}（Enemy 档；treated as truth data，inPool=false）——
        var bcWarp = Bd("1c7892a2816a53d4388d6dc5272853b6", 1);
        R.Ok(bcWarp != null && bcWarp.playerTurn == 20, "board.WarpStorm.ab1.truthShape.playerTurnEnemy", "pt=" + (bcWarp == null ? -99 : bcWarp.playerTurn));
        var c2 = Ctx(Seed + 22); var dummy2 = Place(c2, 0, 0, Troop("B540_DUMMY2", 1, 5, 1, -1));
        Check(R, c2, "board.WarpStorm.ptEnemy.activeOwnTurn.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c2, 0, dummy2), bcWarp); }, AtomGateBCVerdict.Reject, "playerTurn=20", "== thisCard.isPlayer", false);
        c2.Active = 1;
        Check(R, c2, "board.WarpStorm.ptEnemy.activeEnemyTurn.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c2, 0, dummy2), bcWarp); }, AtomGateBCVerdict.Pass, "playerTurn=20", "playerTurn", false);
        c2.Active = 0;
        Check(R, c2, "board.WarpStorm.ptEnemy.owner1Active0.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c2, 1, dummy2), bcWarp); }, AtomGateBCVerdict.Pass, "playerTurn=20", null, false);

        // —— B3：真 truth 池外 Dust Storm ab0 {triggerIf:8 RandomChance, referenceValue:25}：零 RNG，预掷纯函数 ——
        const string IdDust = "ef42ad6c970ec5f49804b1f9f9ad5685";
        var bcDust = Bd(IdDust, 0);
        R.Ok(bcDust != null && bcDust.triggerIf == 8 && bcDust.referenceValue == 25 && bcDust.playerTurn == 0 && bcDust.countOptions == 0, "board.DustStorm.truthShape.randomChance25", "ti=" + (bcDust == null ? -99 : bcDust.triggerIf) + " ref=" + (bcDust == null ? -99 : bcDust.referenceValue));
        var c3 = Ctx(Seed + 23); var dummy3 = Place(c3, 0, 0, Troop("B540_DUMMY3", 1, 5, 1, -1));
        int ri0 = c3.RandomNumbersIndex;
        Check(R, c3, "board.DustStorm.noRoll.indeterminateNeedsRandom", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c3, 0, dummy3), bcDust); }, AtomGateBCVerdict.Indeterminate, "randomChance(triggerIf=8,ref=25)", "PrecomputedRandomRoll", null, true, false);
        Check(R, c3, "board.DustStorm.roll24.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), 24), bcDust); }, AtomGateBCVerdict.Pass, "randomChance", "roll=24 < ref=25", false, false);
        Check(R, c3, "board.DustStorm.roll25.rejectStrictLess", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), 25), bcDust); }, AtomGateBCVerdict.Reject, "randomChance", "roll=25 >= ref=25", false, false);
        Check(R, c3, "board.DustStorm.roll0.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), 0), bcDust); }, AtomGateBCVerdict.Pass, "randomChance", null, false, false);
        Check(R, c3, "board.DustStorm.roll99.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), 99), bcDust); }, AtomGateBCVerdict.Reject, "randomChance", null, false, false);
        Check(R, c3, "board.DustStorm.roll100.invalidDomain.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), 100), bcDust); }, AtomGateBCVerdict.Indeterminate, "randomChance", "合法域", null, true, false);
        Check(R, c3, "board.DustStorm.rollNeg1.invalidDomain.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), -1), bcDust); }, AtomGateBCVerdict.Indeterminate, "randomChance", "合法域", null, true, false);
        Check(R, c3, "board.DustStorm.ignoreRandomTrigger.passNoRoll", delegate { var x = In(c3, 0, dummy3); x.IgnoreRandomTrigger = true; return AtomGateBoardCriteria.EvaluateBoardCriteria(x, bcDust); }, AtomGateBCVerdict.Pass, "randomChance-ignored", null, true, false);
        R.Ok(c3.RandomNumbersIndex == ri0, "board.DustStorm.contractNeverDraws.riUnchanged", "ri " + ri0 + "→" + c3.RandomNumbersIndex);
        // 合成边界：triggerIf=8 但 ref<=0 ⇒ 不进随机支；ignoreRandom 优先
        var synR0 = new CardAbilitiesTruth.CriteriaDto { triggerIf = 8, referenceValue = 0 };
        Check(R, null, "board.synth.ti8.ref0.skipRandom.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(null, synR0); }, AtomGateBCVerdict.Pass, "randomChance-skipped", null, true);
        var synRNeg = new CardAbilitiesTruth.CriteriaDto { triggerIf = 8, referenceValue = -7 };
        Check(R, null, "board.synth.ti8.refNeg.skipRandom.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(null, synRNeg); }, AtomGateBCVerdict.Pass, "randomChance-skipped", null, true);
        var synRIgn = new CardAbilitiesTruth.CriteriaDto { triggerIf = 8, referenceValue = 42 };
        Check(R, null, "board.synth.ti8.refPos.noInput.indeterminateNeedsRandom", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(null, synRIgn); }, AtomGateBCVerdict.Indeterminate, "randomChance", null, null, true);
        // 随机支不读 countCriteria：即使带活跃 cc，roll 仍单独决定
        var synRCc = new CardAbilitiesTruth.CriteriaDto { triggerIf = 8, referenceValue = 10, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 } };
        Check(R, c3, "board.synth.ti8.activeCc.rollBelow.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), 9), synRCc); }, AtomGateBCVerdict.Pass, "randomChance", null, false, false);
        Check(R, c3, "board.synth.ti8.activeCc.rollEqual.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(Roll(In(c3, 0, dummy3), 10), synRCc); }, AtomGateBCVerdict.Reject, "randomChance", null, false, false);

        // —— B4：真 truth triggerIf=0（live 53 行）：数完不比，原版 LogError 后恒真 ⇒ 比较档休眠 ——
        var bcGof12 = Bd("GOF12", 0);
        R.Ok(bcGof12 != null && bcGof12.triggerIf == 0 && bcGof12.playerTurn == 0 && bcGof12.countCriteria != null && !AtomGateBoardCriteria.CriteriaSemanticallyAbsent(bcGof12.countCriteria.ToCriteriaDto()), "board.GOF12.ab0.truthShape.ti0WithCount", "ti=" + (bcGof12 == null ? -99 : bcGof12.triggerIf));
        var c4 = Ctx(Seed + 24); var dummy4 = Place(c4, 0, 0, Troop("B540_DUMMY4", 1, 5, 1, -1));
        var rTi0 = Check(R, c4, "board.GOF12.ti0.vacuousPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4, 0, dummy4), bcGof12); }, AtomGateBCVerdict.Pass, "triggerIf=0(noCompare)", null, true, false, false, true);
        R.Ok(Has(rTi0.DormantFields, "countCriteria") && Has(rTi0.DormantFields, "countCriteria.friendlyUnits") && Has(rTi0.DormantFields, "countCriteria.includeMinions"), "board.GOF12.ti0.countCriteriaDormantListed", "dormant=" + J(rTi0.DormantFields));
        // 有/无大量单位都恒真；加满 8 个己方单位仍 Pass 且不委托计数层
        for (int s = 0; s < 9; s++) if (s != 4 && c4.Players[0].Board[s] == null) Place(c4, 0, s, Troop("B540_GOF12_EXTRA_" + s, 1, 3, 1, 5));
        Check(R, c4, "board.GOF12.ti0.fullBoard.stillVacuousPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4, 0, dummy4), bcGof12); }, AtomGateBCVerdict.Pass, "triggerIf=0(noCompare)", null, true, false, false, true);
        // 合成：ti=0 休眠计数若带「maxTargets>=1 + 随机抽取方法」⇒ 结论仍恒真 Pass，但标注原版在此仍可能掷骰（NeedsRandom=true）；合同零 RNG 不委托。确定性 method7 不标。
        var synTi0Rng = new CardAbilitiesTruth.CriteriaDto { triggerIf = 0, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 0 } };
        Check(R, c4, "board.synth.ti0.dormantCountRandomCrop.passVacuouslyButFlagsOriginalRng", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4, 0, dummy4), synTi0Rng); }, AtomGateBCVerdict.Pass, "triggerIf=0(noCompare)", "恒真", true, true, false, true);
        synTi0Rng.countCriteria.targetSelectMethod = 7;
        Check(R, c4, "board.synth.ti0.dormantCountDeterministicCrop.passNoRngFlag", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4, 0, dummy4), synTi0Rng); }, AtomGateBCVerdict.Pass, "triggerIf=0(noCompare)", null, true, false, false, true);
        var synTi8Rng = new CardAbilitiesTruth.CriteriaDto { triggerIf = 8, referenceValue = 25, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 0 } };
        Check(R, c4, "board.synth.ti8.ignoreRandom.dormantCountRandomCrop.passButFlagsOriginalRng", delegate { var x = In(c4, 0, dummy4); x.IgnoreRandomTrigger = true; return AtomGateBoardCriteria.EvaluateBoardCriteria(x, synTi8Rng); }, AtomGateBCVerdict.Pass, "randomChance-ignored", null, true, true, false, true);
        // 真 truth Greatest Warboss ab1：ti=0 但 referenceValue=1 ⇒ 参考值亦休眠
        const string IdGw = "3ebb159036778d14ebd1c48451aa6ca0";
        var bcGw1 = Bd(IdGw, 1);
        R.Ok(bcGw1 != null && bcGw1.triggerIf == 0 && bcGw1.referenceValue == 1, "board.GreatestWarboss.ab1.truthShape.ti0Ref1", "ti=" + (bcGw1 == null ? -99 : bcGw1.triggerIf) + " rv=" + (bcGw1 == null ? -99 : bcGw1.referenceValue));
        var rGw = Check(R, c4, "board.GreatestWarboss.ab1.ti0.refDormant.vacuousPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4, 0, dummy4), bcGw1); }, AtomGateBCVerdict.Pass, "triggerIf=0(noCompare)", null, true, false, false, true);
        R.Ok(Has(rGw.DormantFields, "referenceValue") && Has(rGw.DormantFields, "countCriteria"), "board.GreatestWarboss.ab1.dormantIncludesRefAndCount", "dormant=" + J(rGw.DormantFields));
        // pt=10 + ti=0：playerTurn 仍是活闸（Reject on wrong turn；right turn Pass 但非 Vacuous）
        var bcAsh25 = Bd("ASH25", 0);
        R.Ok(bcAsh25 != null && bcAsh25.playerTurn == 10 && bcAsh25.triggerIf == 0, "board.ASH25.ab0.truthShape.pt10ti0", "pt=" + (bcAsh25 == null ? -99 : bcAsh25.playerTurn));
        var c4b = Ctx(Seed + 25); var dummy4b = Place(c4b, 0, 0, Troop("B540_DUMMY4B", 1, 5, 1, -1));
        Check(R, c4b, "board.ASH25.pt10ti0.ownTurn.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4b, 0, dummy4b), bcAsh25); }, AtomGateBCVerdict.Pass, "playerTurn=10;triggerIf=0", null, false, false, false);
        c4b.Active = 1;
        Check(R, c4b, "board.ASH25.pt10ti0.enemyTurn.rejectByPlayerTurn", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4b, 0, dummy4b), bcAsh25); }, AtomGateBCVerdict.Reject, "playerTurn=10", null, false);

        // —— B5：countCriteria.targetsAffected==0(any)（ti∈{1,2,3} 无 live 行；三行 live 的 ta=0 都在 ti=0 已被 B4 形状覆盖）→ 合成 ——
        var synAny = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { friendlyUnits = 1, includeMinions = 1, includeSpells = 1, keywordFilter = 10 } };
        var rCcAny = Check(R, c4b, "board.synth.ti2.countCriteriaTa0any.vacuousPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c4b, 0, dummy4b), synAny); }, AtomGateBCVerdict.Pass, "countAny(ta=0)", null, true, false, false, true);
        R.Ok(Has(rCcAny.DormantFields, "countCriteria.friendlyUnits") && Has(rCcAny.DormantFields, "countCriteria.includeSpells") && Has(rCcAny.DormantFields, "countCriteria.keywordFilter"), "board.synth.countAny.dormantFieldsListed", "dormant=" + J(rCcAny.DormantFields));

        // —— B6：比较档 ti=2 EqualOrHigher + playerTurn=10（真 truth GOF79 Beast Snagga Boy ab0：friendly minions keyword35 ≥1）——
        var bcGof79 = Bd("GOF79", 0);
        var cc79 = bcGof79 == null ? null : bcGof79.countCriteria;
        R.Ok(bcGof79 != null && bcGof79.playerTurn == 10 && bcGof79.triggerIf == 2 && bcGof79.referenceValue == 1 && cc79 != null && cc79.targetsAffected == 10 && cc79.friendlyUnits == 1 && cc79.includeMinions == 1 && cc79.keywordFilter == 35, "board.GOF79.ab0.truthShape.pt10ti2ref1kw35", "ti=" + (bcGof79 == null ? -99 : bcGof79.triggerIf));
        var c5 = Ctx(Seed + 26);
        var carrier79 = Place(c5, 0, 0, Troop("B540_GOF79_BEAST", 2, 3, 1, 35));
        // 原版 CheckIfMeetsCriteria :232-235：includeSelf==0 且候选==thisCard ⇒ 淘汰 ⇒ 载体自己（GOF79 本兽）不算数；要先有别的友方兽
        Check(R, c5, "board.GOF79.onlyCarrierItself.selfExcludedByIncludeSelf0.count0.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c5, 0, carrier79), bcGof79); }, AtomGateBCVerdict.Reject, "count:ta=10", "⇒ Reject", false, false, true);
        Place(c5, 0, 1, Troop("B540_GOF79_BEAST2", 2, 3, 1, 35));
        Check(R, c5, "board.GOF79.match.oneOtherFriendlyBeast.count1ge1.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c5, 0, carrier79), bcGof79); }, AtomGateBCVerdict.Pass, "count:ta=10", "CountEval.MeetsBoardCriteria", false, false, true);
        Place(c5, 0, 2, Troop("B540_GOF79_BEAST3", 2, 3, 1, 35));
        Check(R, c5, "board.GOF79.match.twoOtherFriendlyBeasts.count2ge1.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c5, 0, carrier79), bcGof79); }, AtomGateBCVerdict.Pass, "count:ta=10", null, false, false, true);
        // 只有敌方 kw35 / 只有己方非 kw35 ⇒ 计数 0 ⇒ Reject
        var c5b = Ctx(Seed + 27);
        var carrier79b = Ghost(c5b, "B540_GOF79_BEAST_B", 2, 3, 1, 35);
        Place(c5b, 0, 0, Troop("B540_GOF79_INF", 2, 3, 1, 5));
        Place(c5b, 1, 0, Troop("B540_GOF79_FOE_BEAST", 2, 3, 1, 35));
        Check(R, c5b, "board.GOF79.count0.noFriendlyBeast.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c5b, 0, carrier79b), bcGof79); }, AtomGateBCVerdict.Reject, "count:ta=10", "⇒ Reject", false, false, true);
        c5b.Active = 1;
        Check(R, c5b, "board.GOF79.wrongTurn.rejectBeforeCount", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c5b, 0, carrier79b), bcGof79); }, AtomGateBCVerdict.Reject, "playerTurn=10", "≠ thisCard.isPlayer", false, false, false);
        c5b.Active = 0;

        // —— B7：ti=1 EqualTo（真 truth EC54 Dark Apparitions ab1：pt10 · ref0 · friendly minions keyword40 == 0）——
        var bcEc54 = Bd("EC54", 1);
        R.Ok(bcEc54 != null && bcEc54.playerTurn == 10 && bcEc54.triggerIf == 1 && bcEc54.referenceValue == 0 && bcEc54.countCriteria != null && bcEc54.countCriteria.keywordFilter == 40, "board.EC54.ab1.truthShape.pt10ti1ref0kw40", "ti=" + (bcEc54 == null ? -99 : bcEc54.triggerIf));
        var c6 = Ctx(Seed + 28);
        var def54 = Troop("B540_EC54_CARRIER", 2, 3, 1, 40); var carrier54 = Ghost(c6, "B540_EC54_CARRIER", 2, 3, 1, 40);
        Check(R, c6, "board.EC54.equalZero.count0.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c6, 0, carrier54), bcEc54); }, AtomGateBCVerdict.Pass, "count:ta=10", "⇒ Pass", false, false, true);
        Place(c6, 0, 0, def54);
        Check(R, c6, "board.EC54.equalZero.count1.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c6, 0, carrier54), bcEc54); }, AtomGateBCVerdict.Reject, "count:ta=10", "⇒ Reject", false, false, true);
        // 真 truth AM19 Attilan Rough Rider ab0：ti=1 ref0 无 keyword（任意己方小兵）
        var bcAm19 = Bd("AM19", 0);
        R.Ok(bcAm19 != null && bcAm19.triggerIf == 1 && bcAm19.referenceValue == 0 && bcAm19.countCriteria.targetsAffected == 10 && bcAm19.countCriteria.friendlyUnits == 1 && bcAm19.countCriteria.includeMinions == 1, "board.AM19.ab0.truthShape.ti1eq0minions", "ti=" + (bcAm19 == null ? -99 : bcAm19.triggerIf));
        var c6b = Ctx(Seed + 29); var carrier19 = Ghost(c6b, "B540_AM19_CARRIER", 2, 3, 1, -1);
        Check(R, c6b, "board.AM19.eqZero.emptyOwnBoard.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c6b, 0, carrier19), bcAm19); }, AtomGateBCVerdict.Pass, "count:ta=10", null, false, false, true);
        Place(c6b, 0, 8, Troop("B540_AM19_ONE", 2, 3, 1, -1));
        Check(R, c6b, "board.AM19.eqZero.oneMinion.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c6b, 0, carrier19), bcAm19); }, AtomGateBCVerdict.Reject, "count:ta=10", null, false, false, true);

        // —— B8：ti=1 ref=1 精确等值上下界（真 truth SW41 Pack of One ab1：friendly minions == 1）——
        var bcSw41 = Bd("SW41", 1);
        R.Ok(bcSw41 != null && bcSw41.triggerIf == 1 && bcSw41.referenceValue == 1 && bcSw41.countCriteria.targetsAffected == 10 && bcSw41.countCriteria.friendlyUnits == 1 && bcSw41.countCriteria.includeMinions == 1, "board.SW41.ab1.truthShape.eq1minions", "ref=" + (bcSw41 == null ? -99 : bcSw41.referenceValue));
        var c7 = Ctx(Seed + 30); var carrier41 = Ghost(c7, "B540_SW41_CARRIER", 2, 3, 1, -1);
        Check(R, c7, "board.SW41.eq1.count0.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c7, 0, carrier41), bcSw41); }, AtomGateBCVerdict.Reject, "count:ta=10", null, false, false, true);
        Place(c7, 0, 0, Troop("B540_SW41_A", 2, 3, 1, -1));
        Check(R, c7, "board.SW41.eq1.count1.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c7, 0, carrier41), bcSw41); }, AtomGateBCVerdict.Pass, "count:ta=10", null, false, false, true);
        Place(c7, 0, 1, Troop("B540_SW41_B", 2, 3, 1, -1));
        Check(R, c7, "board.SW41.eq1.count2.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c7, 0, carrier41), bcSw41); }, AtomGateBCVerdict.Reject, "count:ta=10", null, false, false, true);

        // —— B9：ti=3 EqualOrLower（真 truth GSC49 Telepathic Domination ab0：friendly minions inclRemnants ≤ 7）——
        var bcGsc49 = Bd("GSC49", 0);
        R.Ok(bcGsc49 != null && bcGsc49.triggerIf == 3 && bcGsc49.referenceValue == 7 && bcGsc49.countCriteria.targetsAffected == 10 && bcGsc49.countCriteria.includeRemnants == 1, "board.GSC49.ab0.truthShape.ti3le7remnants", "ti=" + (bcGsc49 == null ? -99 : bcGsc49.triggerIf));
        var c8 = Ctx(Seed + 31); var carrier49 = Ghost(c8, "B540_GSC49_CARRIER", 2, 3, 1, -1);
        Check(R, c8, "board.GSC49.le7.count0.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c8, 0, carrier49), bcGsc49); }, AtomGateBCVerdict.Pass, "count:ta=10", null, false, false, true);
        int[] ownSlots = { 0, 1, 2, 3, 5, 6, 7, 8 };
        for (int i = 0; i < 7; i++) Place(c8, 0, ownSlots[i], Troop("B540_GSC49_M" + i, 1, 2, 1, -1));
        Check(R, c8, "board.GSC49.le7.count7.passBoundary", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c8, 0, carrier49), bcGsc49); }, AtomGateBCVerdict.Pass, "count:ta=10", null, false, false, true);
        var rem = Place(c8, 0, ownSlots[7], Troop("B540_GSC49_M7", 1, 2, 1, -1)); rem.IsRemnant = true; rem.Health = 0;
        Check(R, c8, "board.GSC49.le7.count8WithRemnantIncluded.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c8, 0, carrier49), bcGsc49); }, AtomGateBCVerdict.Reject, "count:ta=10", null, false, false, true);

        // —— B10：countCriteria 内的 36 格筛选（真 truth GOF105 Monster Hunters ab1：enemy minions currentHealth ≥5）——
        var bc105 = Bd("GOF105", 1);
        R.Ok(bc105 != null && bc105.triggerIf == 2 && bc105.referenceValue == 1 && bc105.countCriteria.targetsAffected == 10 && bc105.countCriteria.enemyUnits == 1 && bc105.countCriteria.currentHealthFilter == 5 && bc105.countCriteria.currentHealthFilterOption == 2, "board.GOF105.ab1.truthShape.enemyCurrentHealthGe5", "hpF=" + (bc105 == null ? -99 : bc105.countCriteria.currentHealthFilter));
        var c9 = Ctx(Seed + 32); var carrier105 = Ghost(c9, "B540_GOF105_CARRIER", 2, 3, 1, -1);
        Place(c9, 1, 0, Troop("B540_FOE_HP4", 2, 4, 1, -1));
        Check(R, c9, "board.GOF105.enemyHp4.rejectFilterBelow5", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c9, 0, carrier105), bc105); }, AtomGateBCVerdict.Reject, "count:ta=10", "⇒ Reject", false, false, true);
        c9.Players[1].Board[0] = null; Place(c9, 1, 0, Troop("B540_FOE_HP5", 2, 5, 1, -1));
        Check(R, c9, "board.GOF105.enemyHp5.passBoundary", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c9, 0, carrier105), bc105); }, AtomGateBCVerdict.Pass, "count:ta=10", "⇒ Pass", false, false, true);
        c9.Players[1].Board[0] = null; Place(c9, 1, 0, Troop("B540_FOE_HP9", 2, 9, 1, -1));
        Check(R, c9, "board.GOF105.enemyHp9.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c9, 0, carrier105), bc105); }, AtomGateBCVerdict.Pass, "count:ta=10", null, false, false, true);

        // —— B11：countCriteria.filterSpecificCards 白名单（真 truth GOF15 Burna Boy ab0：friendly minions ∈ {GOF12,GOF21} ≥1；真 CardDef GOF12/GOF21）——
        var bcGof15 = Bd("GOF15", 0);
        R.Ok(bcGof15 != null && bcGof15.triggerIf == 2 && bcGof15.referenceValue == 1 && bcGof15.countCriteria.filterSpecificCards != null && bcGof15.countCriteria.filterSpecificCards.Length == 2 && bcGof15.countCriteria.filterSpecificCards[0] == "GOF12" && bcGof15.countCriteria.filterSpecificCards[1] == "GOF21", "board.GOF15.ab0.truthShape.whitelistGOF12/21", "cc filter len=" + (bcGof15 == null || bcGof15.countCriteria.filterSpecificCards == null ? -1 : bcGof15.countCriteria.filterSpecificCards.Length));
        var c10 = Ctx(Seed + 33); var carrier15 = Place(c10, 0, 0, Get("GOF15"));
        R.Ok(carrier15 != null && ReferenceEquals(Get("GOF15"), carrier15.Card) && Get("GOF12") != null && Get("GOF21") != null, "board.GOF15.fixture.realCardDefs", "carrier=" + (carrier15 == null ? "null" : carrier15.Name));
        Check(R, c10, "board.GOF15.onlySelfNotWhitelisted.count0.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c10, 0, carrier15), bcGof15); }, AtomGateBCVerdict.Reject, "count:ta=10", "⇒ Reject", false, false, true);
        var real12 = Place(c10, 0, 1, Get("GOF12"));
        R.Ok(real12 != null && ReferenceEquals(Get("GOF12"), real12.Card), "board.GOF15.fixture.GOF12placedReal", "GOF12=" + (real12 == null ? "null" : real12.Name));
        Check(R, c10, "board.GOF15.withRealGOF12.count1.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c10, 0, carrier15), bcGof15); }, AtomGateBCVerdict.Pass, "count:ta=10", "⇒ Pass", false, false, true);
        c10.Players[0].Board[1] = null; var real21 = Place(c10, 0, 1, Get("GOF21"));
        R.Ok(real21 != null && ReferenceEquals(Get("GOF21"), real21.Card), "board.GOF15.fixture.GOF21placedReal", "GOF21=" + (real21 == null ? "null" : real21.Name));
        Check(R, c10, "board.GOF15.withRealGOF21.count1.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c10, 0, carrier15), bcGof15); }, AtomGateBCVerdict.Pass, "count:ta=10", null, false, false, true);
        c10.Players[0].Board[1] = null; Place(c10, 0, 1, Troop("B540_NOT_WHITELIST", 2, 3, 1, -1));
        Check(R, c10, "board.GOF15.nonWhitelistedMinion.count0.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c10, 0, carrier15), bcGof15); }, AtomGateBCVerdict.Reject, "count:ta=10", null, false, false, true);

        // —— B12：合成 countOptions=10 EnemiesMinusAllies 加权（live 0 行，枚举另一档）：同方 −1 / 异方 +1，截断前不加权 ——
        var ccW = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, enemyUnits = 1, includeMinions = 1, includeSelf = 1 };
        var bcW = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countOptions = 10, countCriteria = ccW };
        var c11 = Ctx(Seed + 34); var carrierW = Place(c11, 0, 0, Troop("B540_W_OWN", 1, 3, 1, -1));
        Place(c11, 1, 0, Troop("B540_W_FOE1", 1, 3, 1, -1));
        // 己1 敌1 ⇒ −1+1=0 < 1 Reject；同一棋盘 countOptions=0 数出 2 ≥1 Pass ⇒ 权重确实生效
        Check(R, c11, "board.synth.co10.own1foe1.weighted0.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c11, 0, carrierW), bcW); }, AtomGateBCVerdict.Reject, "count:ta=10,ti=2,co=10", "⇒ Reject", false, false, true);
        var bcW0 = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countOptions = 0, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, enemyUnits = 1, includeMinions = 1, includeSelf = 1 } };
        Check(R, c11, "board.synth.co0.sameBoard.count2.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c11, 0, carrierW), bcW0); }, AtomGateBCVerdict.Pass, "count:ta=10,ti=2,co=0", "⇒ Pass", false, false, true);
        Place(c11, 1, 1, Troop("B540_W_FOE2", 1, 3, 1, -1));
        // 己1 敌2 ⇒ −1+1+1=+1 ≥1 Pass
        Check(R, c11, "board.synth.co10.own1foe2.weightedPlus1.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c11, 0, carrierW), bcW); }, AtomGateBCVerdict.Pass, "count:ta=10,ti=2,co=10", "⇒ Pass", false, false, true);
        // 同方两、异方二 ⇒ 0；异方三 ⇒ +1 边界
        Place(c11, 0, 1, Troop("B540_W_OWN2", 1, 3, 1, -1));
        Check(R, c11, "board.synth.co10.own2foe2.weighted0.reject", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c11, 0, carrierW), bcW); }, AtomGateBCVerdict.Reject, "count:ta=10,ti=2,co=10", "⇒ Reject", false, false, true);
        Place(c11, 1, 2, Troop("B540_W_FOE3", 1, 3, 1, -1));
        Check(R, c11, "board.synth.co10.own2foe3.weightedPlus1.pass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c11, 0, carrierW), bcW); }, AtomGateBCVerdict.Pass, "count:ta=10,ti=2,co=10", "⇒ Pass", false, false, true);

        // —— B13：真 truth ta=50/60 支持面探测（CountEval 现有实现边界；结果如实记录在报告）——
        var bcGof93 = Bd("GOF93", 0);
        R.Ok(bcGof93 != null && bcGof93.triggerIf == 2 && bcGof93.referenceValue == 1 && bcGof93.countCriteria.targetsAffected == 50 && bcGof93.countCriteria.enemyUnits == 1 && bcGof93.countCriteria.includeMinions == 1, "board.GOF93.ab0.truthShape.ta50enemyHandMinions", "ta=" + (bcGof93 == null ? -99 : bcGof93.countCriteria.targetsAffected));
        var c12 = Ctx(Seed + 35); var carrier93 = Ghost(c12, "B540_GOF93_CARRIER", 2, 3, 1, -1);
        var rGof93Empty = Pure(c12, delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c12, 0, carrier93), bcGof93); }, out bool pure93a);
        R.Ok(pure93a && rGof93Empty.Verdict != AtomGateBCVerdict.Pass, "board.GOF93.ta50.emptyEnemyHand.notPass", "empty→" + rGof93Empty.ToString());
        // 把一张真实部队卡实例塞进敌方手牌（ta50=敌方手牌池；includeMinions 只数部队）
        var instMin = c12.NewInstance(Get("TAU66")); c12.Players[1].Hand.Add(instMin);
        var rGof93Hand = Pure(c12, delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c12, 0, carrier93), bcGof93); }, out bool pure93b);
        R.Ok(pure93b && rGof93Hand.Kind == "CountCriteria" && rGof93Hand.CountLayerDelegated, "board.GOF93.ta50.enemyHandMinion.delegatedVerdict", "hand+TAU66→" + rGof93Hand.ToString());
        Debug.Log("[" + Tag + "] PROBE ta50.GOF93 empty=" + rGof93Empty.Verdict + " withMinion=" + rGof93Hand.Verdict + " | " + rGof93Hand.Reason);
        // ta=60 墓地（真 truth SAU57 Tomb World ab0：friendly dead minions keyword5 ≥1）
        var bcSau57 = Bd("SAU57", 0);
        R.Ok(bcSau57 != null && bcSau57.triggerIf == 2 && bcSau57.referenceValue == 1 && bcSau57.countCriteria.targetsAffected == 60 && bcSau57.countCriteria.keywordFilter == 5 && bcSau57.countCriteria.friendlyUnits == 1 && bcSau57.countCriteria.includeMinions == 1, "board.SAU57.ab0.truthShape.ta60keyword5", "ta=" + (bcSau57 == null ? -99 : bcSau57.countCriteria.targetsAffected));
        var c13 = Ctx(Seed + 36); var carrier57 = Ghost(c13, "B540_SAU57_CARRIER", 2, 3, 1, -1);
        var rSauEmpty = Pure(c13, delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c13, 0, carrier57), bcSau57); }, out bool pure57a);
        R.Ok(pure57a && rSauEmpty.Verdict == AtomGateBCVerdict.Reject && rSauEmpty.CountLayerDelegated, "board.SAU57.ta60.emptyCemetery.count0.reject", rSauEmpty.ToString());
        // 真 CardDef（池内 AM7 Vox Operator：truth keyword=5 Infantry，CardTraits 已由 CardDatabase 挂到 CardDef）作为阵亡实例
        var deadReal = Get("AM7");
        R.Ok(deadReal != null && ReferenceEquals(deadReal, Get("AM7")), "board.SAU57.fixture.realDeadCardDefAM7", "keyword=" + (deadReal == null ? -99 : deadReal.KeywordId));
        c13.DeadUnits.Add(new DeadUnit { Card = deadReal, Instance = c13.NewInstance(deadReal), Owner = 0, DeathTurn = c13.Turn });
        var rSauDead = Pure(c13, delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c13, 0, carrier57), bcSau57); }, out bool pure57b);
        R.Ok(pure57b && rSauDead.Verdict == AtomGateBCVerdict.Pass && rSauDead.CountLayerDelegated, "board.SAU57.ta60.oneDeadOwnInfantry.count1ge1.pass", rSauDead.ToString());
        Debug.Log("[" + Tag + "] PROBE ta60.SAU57 empty=" + rSauEmpty.Verdict + " withDeadOwnKw5=" + rSauDead.Verdict + " | " + rSauDead.Reason);
        var c13b = Ctx(Seed + 37);
        c13b.DeadUnits.Add(new DeadUnit { Card = deadReal, Instance = c13b.NewInstance(deadReal), Owner = 1, DeathTurn = c13b.Turn });
        var rSauDeadFoe = Pure(c13b, delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c13b, 0, carrier57), bcSau57); }, out bool pure57c);
        R.Ok(pure57c && rSauDeadFoe.Verdict == AtomGateBCVerdict.Reject, "board.SAU57.ta60.deadEnemyOnly.count0.reject", rSauDeadFoe.ToString());
        Debug.Log("[" + Tag + "] PROBE ta60.SAU57 deadFoe=" + rSauDeadFoe.Verdict);

        // —— B14：未支持/未证边界 → Indeterminate（零半执行、零 RNG）——
        // (a) 真 truth ta=160 currentMana（池内 UM109 Adaptive Strategy ab1：ti2 ref1 friendlyUnits ta160）
        var bcUm109 = Bd("UM109", 1);
        R.Ok(bcUm109 != null && bcUm109.triggerIf == 2 && bcUm109.referenceValue == 1 && bcUm109.countCriteria.targetsAffected == 160 && bcUm109.countCriteria.friendlyUnits == 1, "board.UM109.ab1.truthShape.ta160currentMana", "ta=" + (bcUm109 == null ? -99 : bcUm109.countCriteria.targetsAffected));
        var c14 = Ctx(Seed + 38); var dummy14 = Place(c14, 0, 0, Troop("B540_DUMMY14", 1, 5, 1, -1));
        Check(R, c14, "board.UM109.ta160.countEvalGap.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), bcUm109); }, AtomGateBCVerdict.Indeterminate, "count:ta=160", "CountEval", null, false, true);
        // (b) 真 truth ta=162 currentFaith（池内 SOR71 Adelaide the Serene ab0：pt10 ti3 ref5 ta162）
        var bcSor71 = Bd("SOR71", 0);
        R.Ok(bcSor71 != null && bcSor71.playerTurn == 10 && bcSor71.triggerIf == 3 && bcSor71.referenceValue == 5 && bcSor71.countCriteria.targetsAffected == 162, "board.SOR71.ab0.truthShape.pt10ti3ta162faith", "ta=" + (bcSor71 == null ? -99 : bcSor71.countCriteria.targetsAffected));
        Check(R, c14, "board.SOR71.ta162.countEvalGap.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), bcSor71); }, AtomGateBCVerdict.Indeterminate, "count:ta=162", "CountEval", null, false, true);
        c14.Active = 1;
        Check(R, c14, "board.SOR71.wrongTurn.stillRejectBeforeUnsupportedCount", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), bcSor71); }, AtomGateBCVerdict.Reject, "playerTurn=10", "≠ thisCard.isPlayer", false, false, false);
        c14.Active = 0;
        // (c) 真 truth ta=50 + selectFromChooseResolution=1（池内 ASH82 Farseer Skyrunner ab0）→ CountEval gap
        var bcAsh82 = Bd("ASH82", 0);
        R.Ok(bcAsh82 != null && bcAsh82.countCriteria.targetsAffected == 50 && bcAsh82.countCriteria.selectFromChooseResolution == 1, "board.ASH82.ab0.truthShape.ta50chooseResolution", "ta=" + (bcAsh82 == null ? -99 : bcAsh82.countCriteria.targetsAffected));
        Check(R, c14, "board.ASH82.ta50selectFromChooseResolution.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), bcAsh82); }, AtomGateBCVerdict.Indeterminate, "count:ta=50", "CountEval", null, false, true);
        // (d) 真 truth 池外模板 Self-Destruction（a3f0…）：excludeCondition=1（+maxTargets=1）→ 闸前拒绝委托
        const string IdSd = "a3f0dda16acf35140add842152477c94";
        var bcSd = Bd(IdSd, 0);
        R.Ok(bcSd != null && bcSd.triggerIf == 2 && bcSd.referenceValue == 1 && bcSd.countCriteria.excludeCondition == 1 && bcSd.countCriteria.conditionsFilter == 220 && bcSd.countCriteria.maxTargets == 1, "board.SelfDestructionTemplate.truthShape.excludeCondMax1", "ex=" + (bcSd == null ? -99 : bcSd.countCriteria.excludeCondition) + " max=" + (bcSd == null ? -99 : bcSd.countCriteria.maxTargets));
        Check(R, c14, "board.SelfDestructionTemplate.excludeCondition.indeterminateNoDelegate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), bcSd); }, AtomGateBCVerdict.Indeterminate, "count:ta=10", "excludeCondition", null, null, false);
        // (e) countCriteria.excludeEnchantments 未解引用（合成）
        var synExch = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, excludeEnchantments = new int[] { 777 } } };
        Check(R, c14, "board.synth.cc.excludeEnchantments.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), synExch); }, AtomGateBCVerdict.Indeterminate, "count:ta=10", "excludeEnchantments", null, null, false);

        // —— B15：标量闭集外/缺输入 → Indeterminate（不静默归一）——
        int[] badPt = { 5, 30, -1 }; foreach (int v in badPt) { int vv = v; var s = new CardAbilitiesTruth.CriteriaDto { playerTurn = vv }; Check(R, c14, "board.synth.playerTurn" + vv + ".indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), s); }, AtomGateBCVerdict.Indeterminate, "playerTurn=" + vv, "不在 PlayersAffected"); }
        int[] badCo = { 1, 5, 20, -1 }; foreach (int v in badCo) { int vv = v; var s = new CardAbilitiesTruth.CriteriaDto { countOptions = vv, triggerIf = 2, referenceValue = 0, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 } }; Check(R, c14, "board.synth.countOptions" + vv + ".indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), s); }, AtomGateBCVerdict.Indeterminate, "countOptions=" + vv, "不在 {0 AllTargets,10"); }
        int[] badTi = { 4, 5, 6, 7, 9, 10, 11, 99, -1 }; foreach (int v in badTi) { int vv = v; var s = new CardAbilitiesTruth.CriteriaDto { triggerIf = vv, referenceValue = 1 }; Check(R, c14, "board.synth.triggerIf" + vv + ".indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), s); }, AtomGateBCVerdict.Indeterminate, "triggerIf=" + vv, "不在已证闭集"); }
        var synRefNeg = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = -1, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 } };
        Check(R, c14, "board.synth.refNeg1.ti2.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), synRefNeg); }, AtomGateBCVerdict.Indeterminate, "triggerIf=2", "referenceValue=-1<0", null, null, false);
        // 缺 ctx / owner / thisCard
        var synOk = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 } };
        Check(R, null, "board.synth.count.needsCtx.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(null, 0, dummy14), synOk); }, AtomGateBCVerdict.Indeterminate, "count:ta=10", "ctx=null", null, null, false);
        Check(R, c14, "board.synth.count.needsOwner.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, -1, dummy14), synOk); }, AtomGateBCVerdict.Indeterminate, "count:ta=10", "owner", null, null, false);
        Check(R, c14, "board.synth.count.needsThisCard.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, null), synOk); }, AtomGateBCVerdict.Indeterminate, "count:ta=10", "thisCard", null, null, false);
        // targetsAffected 未知(-1) → CountEval gap ⇒ Indeterminate
        var synTaUnk = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = -1, friendlyUnits = 1, includeMinions = 1 } };
        Check(R, c14, "board.synth.cc.taUnknown.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c14, 0, dummy14), synTaUnk); }, AtomGateBCVerdict.Indeterminate, "count:ta=-1", "CountEval", null, null, true);

        // —— B16：maxTargets 随机裁剪 vs 确定性裁剪（合成；live 仅池外模板带 maxTargets=1 已由 B14d 挡）——
        var ccMax = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 0 };
        var bcMaxRand = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countOptions = 0, countCriteria = ccMax };
        var c15 = Ctx(Seed + 39); var carrier15b = Place(c15, 0, 0, Troop("B540_MAX_A", 1, 3, 1, -1)); Place(c15, 0, 1, Troop("B540_MAX_B", 1, 3, 1, -1));
        int ri15 = c15.RandomNumbersIndex;
        Check(R, c15, "board.synth.max1.randomMethod0.indeterminateNeedsRandom", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c15, 0, carrier15b), bcMaxRand); }, AtomGateBCVerdict.Indeterminate, "maxTargets=1,method=0", "RNG", null, true, false);
        ccMax.targetSelectMethod = 4;
        Check(R, c15, "board.synth.max1.cardTargetMethod4.indeterminateNeedsRandom", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c15, 0, carrier15b), bcMaxRand); }, AtomGateBCVerdict.Indeterminate, "maxTargets=1,method=4", "GetRandomInt", null, true, false);
        ccMax.targetSelectMethod = 7;   // firstAdded：确定性取池前 max 个
        Check(R, c15, "board.synth.max1.method7firstAdded.deterministicPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c15, 0, carrier15b), bcMaxRand); }, AtomGateBCVerdict.Pass, "count:ta=10", "CountEval", false, false, true);
        ccMax.targetSelectMethod = 1;   // highestAttack 确定性排序（纯计数只需 min(count,max)）
        Check(R, c15, "board.synth.max1.method1highestAttack.deterministicPass", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c15, 0, carrier15b), bcMaxRand); }, AtomGateBCVerdict.Pass, "count:ta=10", "CountEval", false, false, true);
        R.Ok(c15.RandomNumbersIndex == ri15, "board.synth.maxTargets.contractNeverDraws.riUnchanged", "ri " + ri15 + "→" + c15.RandomNumbersIndex);
        // 加权 + 随机裁剪：count>max 时 CountEval gap 且 NeedsRandom=true；确定性 method7 可算
        var ccMaxW = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, enemyUnits = 1, includeMinions = 1, maxTargets = 1, targetSelectMethod = 0 };
        var bcMaxW = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countOptions = 10, countCriteria = ccMaxW };
        // 🔴 既有 CountEval 潜在偏差（本会话实读发现，不改旧组件）：countOptions=10 且 maxTargets>=1 时收集档在 count<=maxTargets 直接 return 未加权命中数；
        //    合同封闭拒收整形状（不委托）⇒ Indeterminate；随机方法另标 NeedsRandom（原版截断时还会掷骰）。
        Check(R, c15, "board.synth.co10.max1.randomMethod.indeterminateNotDelegated", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c15, 0, carrier15b), bcMaxW); }, AtomGateBCVerdict.Indeterminate, "maxTargets=1,method=0", "未加权", null, true, false);
        ccMaxW.targetSelectMethod = 7;
        Check(R, c15, "board.synth.co10.max1.method7.indeterminateWeightedMaxUnproven", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c15, 0, carrier15b), bcMaxW); }, AtomGateBCVerdict.Indeterminate, "maxTargets=1,method=7", "未加权", null, false, false);
        // 对照：countOptions=10 且 maxTargets=0（live 唯一档）走未收集加权路线，正常委托 CountEval 并得加权值（见 B12 己1敌1=0 Reject / 己2敌2=0 Reject）
        var ccMaxNeg = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, maxTargets = -1 };
        var bcMaxNeg = new CardAbilitiesTruth.CriteriaDto { triggerIf = 2, referenceValue = 1, countCriteria = ccMaxNeg };
        Check(R, c15, "board.synth.maxTargetsNeg1.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateBoardCriteria(In(c15, 0, carrier15b), bcMaxNeg); }, AtomGateBCVerdict.Indeterminate, "count:ta=10", "为负", null, null, false);
        R.Ok(c15.RandomNumbersIndex == ri15, "board.synth.weightedMax.contractNeverDraws.riUnchanged", "ri " + ri15 + "→" + c15.RandomNumbersIndex);

        // —— B17：组合入口 EvaluateAbilityCriteria（acting → board 短路；不碰 targetCriteria）——
        var c16 = Ctx(Seed + 40);
        var aAct = new CardAbilitiesTruth.AbilityDto { trigger = 50, actingCardCriteria = Act("AM7", 0), boardCriteria = Bd("TAU7", 0) };
        var p16 = Place(c16, 0, 0, Get("AM7")); var cand16 = Place(c16, 0, 1, Troop("B540_CAND16", 2, 3, 1, 10));
        var rBoth = Check(R, c16, "ability.AM7actingPass_Tau7BoardOwnTurn.passBoth", delegate { return AtomGateBoardCriteria.EvaluateAbilityCriteria(In(c16, 0, p16, cand16), aAct); }, AtomGateBCVerdict.Pass, "acting[allFiltered(ta=10)]+board[playerTurn=10", null, false);
        var candBad = Place(c16, 0, 2, Troop("B540_CAND16_BAD", 2, 3, 1, 5));
        var rActRej = Check(R, c16, "ability.actingReject.shortCircuitsBeforeBoard", delegate { return AtomGateBoardCriteria.EvaluateAbilityCriteria(In(c16, 0, p16, candBad), aAct); }, AtomGateBCVerdict.Reject, "allFiltered(ta=10)", "actingCardCriteria", false);
        R.Ok(rActRej.Kind == "ActingCardCriteria", "ability.actingReject.kindActing", "kind=" + rActRej.Kind);
        c16.Active = 1;
        var rBoardRej = Check(R, c16, "ability.actingPass_boardRejectByTurn", delegate { return AtomGateBoardCriteria.EvaluateAbilityCriteria(In(c16, 0, p16, cand16), aAct); }, AtomGateBCVerdict.Reject, "playerTurn=10", null, false);
        R.Ok(rBoardRej.Kind == "BoardCriteria", "ability.boardReject.kindBoard", "kind=" + rBoardRej.Kind);
        // 真 truth ability 对象：TAU7 ab0（acting 缺席 + 仅 playerTurn）直接可作组合入口
        var abTau7 = Ab("TAU7", 0);
        c16.Active = 0;
        var rAbReal = Check(R, c16, "ability.TAU7ab0.realTruth.pass", delegate { return AtomGateBoardCriteria.EvaluateAbilityCriteria(In(c16, 0, p16), abTau7); }, AtomGateBCVerdict.Pass, "acting[absent]+board[playerTurn=10", null, false);
        // 一路恒真的组合（acting ta0 + board ti0 全休）才整体 Vacuous
        var aVac = new CardAbilitiesTruth.AbilityDto { trigger = 0, actingCardCriteria = Act("AM56", 0), boardCriteria = Bd("GOF12", 0) };
        Check(R, c16, "ability.bothVacuous.overallVacuousPass", delegate { return AtomGateBoardCriteria.EvaluateAbilityCriteria(In(c16, 0, p16, candBad), aVac); }, AtomGateBCVerdict.Pass, "acting[any(ta=0)]+board[triggerIf=0", null, true);
        Check(R, c16, "ability.null.indeterminate", delegate { return AtomGateBoardCriteria.EvaluateAbilityCriteria(In(c16, 0, p16), null); }, AtomGateBCVerdict.Indeterminate, "null", null, null);
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  S4 穷举 live truth：每条带闸 ability 调合同 → 无异常、三态如实、上下文/计数零变化；统计读数
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    static void SectionLiveSweep(OwnerAssertReporter R)
    {
        var asset = Resources.Load<TextAsset>(CardAbilitiesTruth.ResourcePath);
        var doc = asset != null ? JsonUtility.FromJson<CardAbilitiesTruth.FileDto>(asset.text) : null;
        if (doc == null || doc.cards == null) { R.Ok(false, "sweep.truthtext", "missing"); return; }
        var g = Ctx(Seed + 90);
        var carrier = Place(g, 0, 0, Troop("B540_SWEEP_CARRIER", 3, 5, 2, 10));
        // 给棋盘一些多样性候选：己方 kw10/kw35/kw40/infantry，敌方若干
        Place(g, 0, 1, Troop("B540_SWEEP_OWN_KW35", 2, 4, 1, 35));
        Place(g, 0, 2, Troop("B540_SWEEP_OWN_KW40", 2, 4, 1, 40));
        Place(g, 0, 3, Troop("B540_SWEEP_OWN_SPELL", 2, 4, 1, 5));
        Place(g, 1, 0, Troop("B540_SWEEP_FOE_KW35", 2, 4, 1, 35));
        Place(g, 1, 1, Troop("B540_SWEEP_FOE_KW10", 2, 4, 1, 10));
        Place(g, 1, 2, Troop("B540_SWEEP_FOE_PLAIN", 2, 6, 1, -1));
        g.Active = 0;
        string s0 = Sig(g), k0 = Counters();
        int aN = 0, aPass = 0, aRej = 0, aInd = 0, aVac = 0, bN = 0, bPass = 0, bRej = 0, bInd = 0, bVac = 0, bDelegated = 0, bNeedsRandom = 0;
        var indReasons = new Dictionary<string, int>();
        var bKinds = new Dictionary<string, int>();
        foreach (var c in doc.cards)
        {
            if (c == null || c.abilities == null) continue;
            foreach (var ab in c.abilities)
            {
                if (ab == null) continue;
                bool hasA = !AtomGateBoardCriteria.CriteriaSemanticallyAbsent(ab.actingCardCriteria);
                bool hasB = !AtomGateBoardCriteria.BoardCriteriaStrictNeutral(ab.boardCriteria);
                if (!hasA && !hasB) continue;
                var inp = new AtomGateBCInput { Ctx = g, Owner = 0, ThisCard = carrier, ActingCard = carrier, TargetCard = carrier };
                if (hasA)
                {
                    var ra = AtomGateBoardCriteria.EvaluateActingCardCriteria(inp, ab.actingCardCriteria);
                    aN++;
                    if (ra.Verdict == AtomGateBCVerdict.Pass) { aPass++; if (ra.Vacuous) aVac++; }
                    else if (ra.Verdict == AtomGateBCVerdict.Reject) aRej++;
                    else { aInd++; string key = "A:" + Short(ra.Reason); indReasons[key] = (indReasons.ContainsKey(key) ? indReasons[key] : 0) + 1; }
                }
                if (hasB)
                {
                    var rb = AtomGateBoardCriteria.EvaluateBoardCriteria(inp, ab.boardCriteria);
                    bN++;
                    bKinds[rb.Kind] = (bKinds.ContainsKey(rb.Kind) ? bKinds[rb.Kind] : 0) + 1;
                    if (rb.CountLayerDelegated) bDelegated++;
                    if (rb.NeedsRandom) bNeedsRandom++;
                    if (rb.Verdict == AtomGateBCVerdict.Pass) { bPass++; if (rb.Vacuous) bVac++; }
                    else if (rb.Verdict == AtomGateBCVerdict.Reject) bRej++;
                    else { bInd++; string key = "B:" + Short(rb.Reason); indReasons[key] = (indReasons.ContainsKey(key) ? indReasons[key] : 0) + 1; }
                }
            }
        }
        bool pureAll = Sig(g) == s0 && Counters() == k0 && g.RandomNumbersIndex == 0;
        R.Ok(pureAll, "sweep.zeroWriteZeroRng.ctxDeepSnapshotAndCountersUnchanged", "ri=" + g.RandomNumbersIndex + " events=" + g.Events.Count + " countersSame=" + (Counters() == k0));
        R.Ok(aN == 132 && aPass + aRej + aInd == aN, "sweep.acting.all132EvaluatedNoThrow", "n=" + aN + " pass=" + aPass + "(vacuous " + aVac + ") reject=" + aRej + " indeterminate=" + aInd);
        R.Ok(bN == 130 && bPass + bRej + bInd == bN, "sweep.board.all130EvaluatedNoThrow", "n=" + bN + " pass=" + bPass + "(vacuous " + bVac + ") reject=" + bRej + " indeterminate=" + bInd + " delegatedToCountEval=" + bDelegated + " needsRandom=" + bNeedsRandom);
        R.Ok(aInd == 0, "sweep.acting.allDecidedAgainstGenericBoard", "acting indeterminate=" + aInd);
        R.Ok(aPass == 56 && aVac == 13 && aRej == 76, "sweep.acting.distributionPinned", "pass=" + aPass + "(含 vacuous ta0 13) reject=" + aRej + " indet=" + aInd + "（夹具：carrier 合成 kw10 友方小兵；确定性）");
        R.Ok(bPass == 57 && bVac == 11 && bRej == 42 && bInd == 31 && bDelegated == 71 && bNeedsRandom == 2, "sweep.board.distributionPinned", "pass=" + bPass + "(vacuous " + bVac + ") reject=" + bRej + " indet=" + bInd + " delegated=" + bDelegated + " needsRandom=" + bNeedsRandom);
        int rn160 = 0, rn162 = 0, rnSel = 0, rnExc = 0, rnRng = 0;
        foreach (var kv in indReasons) { if (kv.Key.IndexOf("targetsAffected=160", StringComparison.Ordinal) >= 0) rn160 += kv.Value; else if (kv.Key.IndexOf("targetsAffected=162", StringComparison.Ordinal) >= 0) rn162 += kv.Value; else if (kv.Key.IndexOf("selectFromChooseRe", StringComparison.Ordinal) >= 0) rnSel += kv.Value; else if (kv.Key.IndexOf("excludeCondition", StringComparison.Ordinal) >= 0) rnExc += kv.Value; else if (kv.Key.IndexOf("RandomChance", StringComparison.Ordinal) >= 0) rnRng += kv.Value; }
        R.Ok(rn160 == 23 && rn162 == 4 && rnSel == 1 && rnExc == 1 && rnRng == 2 && rn160 + rn162 + rnSel + rnExc + rnRng == bInd, "sweep.board.indeterminateBreakdown", "ta160=" + rn160 + " ta162=" + rn162 + " selectFromChooseResolution=" + rnSel + " excludeCondition=" + rnExc + " randomChance=" + rnRng + " total=" + bInd);
        int kBoard = bKinds.ContainsKey("BoardCriteria") ? bKinds["BoardCriteria"] : 0, kCount = bKinds.ContainsKey("CountCriteria") ? bKinds["CountCriteria"] : 0;
        R.Ok(kBoard == 58 && kCount == 72 && kBoard + kCount == bN, "sweep.board.verdictLayerKinds", "BoardCriteria=" + kBoard + " CountCriteria=" + kCount);
        var sb = new StringBuilder();
        foreach (var kv in indReasons) sb.Append("{" + kv.Value + "× " + kv.Key + "} ");
        Debug.Log("[" + Tag + "] SWEEP acting n=" + aN + " pass=" + aPass + " (vacuous " + aVac + ") reject=" + aRej + " indet=" + aInd + " || board n=" + bN + " pass=" + bPass + " (vacuous " + bVac + ") reject=" + bRej + " indet=" + bInd + " delegated=" + bDelegated + " needsRandom=" + bNeedsRandom + " | indet: " + sb.ToString());
        var kb = new StringBuilder(); foreach (var kv in bKinds) kb.Append(kv.Key + "=" + kv.Value + " "); Debug.Log("[" + Tag + "] SWEEP board verdictKinds " + kb.ToString());
    }
    static string Short(string s)
    {
        if (string.IsNullOrEmpty(s)) return "(none)";
        int k = s.IndexOf("targetsAffected=", StringComparison.Ordinal);
        if (k >= 0) return s.Substring(k, Math.Min(60, s.Length - k));
        k = s.IndexOf("未实现", StringComparison.Ordinal);
        if (k >= 0) return s.Substring(Math.Max(0, k - 22), Math.Min(60, s.Length - Math.Max(0, k - 22)));
        return s.Length > 140 ? s.Substring(0, 140) : s;
    }

    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    //  Run
    // ══════════════════════════════════════════════════════════════════════════════════════════════════════
    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            _pool = CardDatabase.Load(); CardAbilitiesTruth.WarmUp();
            _poolIds = new HashSet<string>();
            if (_pool != null) for (int i = 0; i < _pool.Count; i++) if (_pool[i] != null && _pool[i].Id != null) _poolIds.Add(_pool[i].Id);
            if (_pool == null || _pool.Count == 0 || !CardAbilitiesTruth.IsLoaded) { R.Ok(false, "host.load", "pool/truth missing"); R.Finish(); return; }
            RuleCore.ResetStructuredAtomForTest(); RuleCore.ResetStructuredAtomRowComposerForTest();
            R.Section("HOST", delegate { SectionHost(R); });
            R.Section("DATA", delegate { SectionData(R); });
            R.Section("ACTING", delegate { SectionActing(R); });
            R.Section("BOARD", delegate { SectionBoard(R); });
            R.Section("SWEEP", delegate { SectionLiveSweep(R); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        R.Finish();
    }
}
