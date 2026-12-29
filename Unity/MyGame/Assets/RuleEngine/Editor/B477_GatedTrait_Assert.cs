// B477_GatedTrait_Assert.cs — 会话 477 · W8「通用 ability 级闸门评估层」+ B04 带闸纯 addTrait 竖切 Editor 断言
//
// 覆盖 TruthAbilityGate.cs（三态只读评估器）与 StructuredAbility_GatedTrait.cs（白名单 10 行 / 10 卡）。
// 结构：
//   DATA     顶层 + 逐行：truth DTO 规范串 == 白名单快照（ability 头全部闸字段 + 整条 logic）；只认声明关键词通道；与 W2/旧 pilot 不相交。
//   GATE     纯静态三态单测（合成 AbilityDto + 真实 BattleContext 夹具）：abilityContext（含 skip 表/默认 Play）/ triggerValue（600/605 门槛、非 600 非闸）/
//            actingCardCriteria / targetCriteria（含 conditionsFilter=220 取反、ta30 身份）/ boardCriteria（playerTurn-only 缺省 countCriteria、count 比较、AND）/
//            priority / randomAbilityChoice / multiCountCriteria / 缺判定输入 ⇒ Unsupported / trigger 不符 Reject。
//   POS_x    10 行逐行真入口正例：真池 CardDef 放上场 + RuleCore.FireTriggerAtForTest(声明关键词) → FireTriggerAt → ExecuteStructuredPilotKeyword → 本 owner → Pump。
//            真调 EndTurn/BeginTurn 验限时；逐格 Obs 核对命中者/旁观者/督军/统计/记录/TempBuff/旧 owner 计数。
//   PLAYCARD 六行 rally 兵种再用真 RuleCore.PlayCard（手牌→扣费→落场→rally）复核同一 owner 生效。
//   NEG_x    9 行真入口反例（多一个友军/目标为英雄/目标将死/载体不在场） + 同夹具直接调同一 owner 的隔离探针（绕开 EnqueueAbility 既有引擎预闸，证本 owner Reject 认领并 0 效果、旧路不跑）；
//            ASH70 的 ta30 身份闸在真入口无法构造可判定拒绝（候选恒==targetCard）⇒ 负例只验缺 targetCard 时 Unsupported→不认领 Exec0；Reject 身份之外由 GATE 覆盖。
//   EDGE     同目标重复施加 TAU18 Markerlight 2+2 合并同一 TraitEffectRecord；失败拒绝不污染后成功通过。
//   REG      旧 W2 永久 TAU9 / 限时 SOR33 仍由 W2 认领（本 owner 计数 0）；旧 B03 波1 BL54 / 波2 限时 TAU71 计数照旧；既有表长不变。
//   DRIFT    10 行各改一处置信字段（内存 DTO；finally InstallFromJson 还原）⇒ 本 owner 不再认领/不执行（Exec0）；还原后 10 行重新全部可认领。
// 口径：本代理只做 Roslyn（运行时/编辑器 0 error）+ Python 静态自检；**未运行 Unity/Editor/Player/原版**；通过与否以主对话 batchmode 实跑为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B477_GatedTrait_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B477_GatedTrait_Assert
{
    const string Tag = "[B477GT]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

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
    //  夹具 / 读数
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

    static CardDef KeywordBody(string id, int keywordId, int atk, int rng, int hp)
    {
        var c = Body(id, atk, rng, hp);
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B477GT_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B477GT_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B477GT_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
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
        RuleCore.ResetStructuredGatedTraitForTest();
    }

    static int GtExec { get { return RuleCore.StructuredGatedTraitExecutionsForTest; } }
    static int GtRej { get { return RuleCore.StructuredGatedTraitRejectedForTest; } }
    static int GtUnsup { get { return RuleCore.StructuredGatedTraitUnsupportedForTest; } }
    static int GtApplied { get { return RuleCore.StructuredGatedTraitAppliedTargetsForTest; } }
    static int W2Trait { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static bool OthersZero() { return W2Trait == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }
    static bool OnlyGt(int n) { return GtExec == n && GtRej == 0 && OthersZero(); }
    static string Counters() { return "gt=" + GtExec + " gtRej=" + GtRej + " gtUnsup=" + GtUnsup + " gtApplied=" + GtApplied + " w2Trait=" + W2Trait + " timed=" + TimedExec + " scbW1=" + ScbExec + " cost=" + CostExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " draw=" + DrawExec + " tg=" + TgExec; }

    static int RawOf(UnitState u, string kw) { int v; return u != null && u.Keywords.TryGetValue(kw, out v) ? v : 0; }
    static Dictionary<string, int> KwMap(UnitState u)
    {
        var d = new Dictionary<string, int>(StringComparer.Ordinal);
        if (u != null) foreach (var kv in u.Keywords) d[kv.Key] = kv.Value;
        return d;
    }
    static bool KwEq(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        foreach (var kv in a) { int v; if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
        return true;
    }
    static int RecCount(UnitState u, string kw)
    {
        if (u == null) return 0; int n = 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == kw) n++; }
        return n;
    }
    static int RecValueOfSingle(UnitState u, string kw)
    {
        if (u == null) return -999;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == kw) return r.TraitValue; }
        return -999;
    }
    static int OwnedGtBuffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B477|", StringComparison.Ordinal)) n++; }
        return n;
    }
    static int OwnedW2Buffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B476|", StringComparison.Ordinal)) n++; }
        return n;
    }

    sealed class Obs
    {
        public string Role; public UnitState U; public bool Hit; public int Add;
        public int Atk, Rng, Arm, Hp, Max; public Dictionary<string, int> Kw; public int RecVal;
    }
    static Obs ObserveN(string role, UnitState u, bool hit, int add, string traitKey)
    {
        if (u == null) return null;
        return new Obs { Role = role, U = u, Hit = hit, Add = hit ? add : 0, Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth, Kw = KwMap(u), RecVal = u.TraitEffectValue(traitKey) };
    }
    static Obs[] ObsN(string traitKey, int add, params object[] roleUnitHitTriples)
    {
        var list = new List<Obs>();
        for (int i = 0; i + 2 < roleUnitHitTriples.Length; i += 3)
            list.Add(ObserveN((string)roleUnitHitTriples[i], (UnitState)roleUnitHitTriples[i + 1], (bool)roleUnitHitTriples[i + 2], add, traitKey));
        return list.ToArray();
    }
    static bool StatsSame(Obs o)
    {
        var u = o.U;
        return u != null && u.Attack == o.Atk && u.RangedAttack == o.Rng && u.Armor == o.Arm && u.Health == o.Hp && u.MaxHealth == o.Max;
    }
    static bool CheckObs(Obs o, string keyword, string expiry)
    {
        if (o == null || o.U == null) return false;
        if (!StatsSame(o)) return false;
        var exp = new Dictionary<string, int>(o.Kw, StringComparer.Ordinal);
        if (o.Hit) { int cur; exp.TryGetValue(keyword, out cur); exp[keyword] = cur + o.Add; }
        if (!KwEq(exp, KwMap(o.U))) return false;
        if (o.U.TraitEffectValue(keyword) != o.RecVal + (o.Hit ? o.Add : 0)) return false;
        int nb = OwnedGtBuffs(o.U);
        if (o.Hit && expiry != "perm") { if (nb != 1) return false; }
        else if (nb != 0) return false;
        return true;
    }
    static bool CheckExpired(Obs o, string keyword)
    {
        if (o == null || o.U == null) return false;
        return StatsSame(o) && KwEq(o.Kw, KwMap(o.U)) && o.U.TraitEffectValue(keyword) == o.RecVal && OwnedGtBuffs(o.U) == 0 && RecCount(o.U, keyword) == 0;
    }
    static bool AllObs(Obs[] obs, string keyword, string expiry)
    {
        if (obs == null || obs.Length == 0) return false;
        for (int i = 0; i < obs.Length; i++) if (!CheckObs(obs[i], keyword, expiry)) return false;
        return true;
    }
    static string ObsDetail(Obs[] obs, string keyword, string expiry)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("expiry=" + expiry + " kw=" + keyword);
        foreach (var o in obs)
        {
            if (o == null || o.U == null) { sb.Append(" [null]"); continue; }
            bool ok = CheckObs(o, keyword, expiry);
            sb.Append(" | " + o.Role + (o.Hit ? "*" : "") + " ok=" + ok + " raw(" + keyword + ")=" + RawOf(o.U, keyword) + "/base" + (o.Kw.ContainsKey(keyword) ? o.Kw[keyword].ToString() : "0") + "+" + (o.Hit ? o.Add.ToString() : "0")
              + " recCount=" + RecCount(o.U, keyword) + " recVal=" + o.U.TraitEffectValue(keyword) + " buffs=" + OwnedGtBuffs(o.U) + " stats=" + o.U.Attack + "/" + o.U.RangedAttack + "/" + o.U.Armor + "/" + o.U.Health + "/" + o.U.MaxHealth + " kwN=" + o.U.Keywords.Count);
        }
        return sb.ToString();
    }

    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static bool SurvivesUntilOwnerNextTurnStart(BattleContext ctx, int owner, Func<bool> stillActive, Func<bool> expired)
    {
        EndAndPump(ctx);
        bool a = stillActive() && ctx.Active == 1 - owner;
        BeginAndPump(ctx);
        bool b = stillActive();
        EndAndPump(ctx);
        bool c = stillActive() && ctx.Active == owner;
        BeginAndPump(ctx);
        bool d = expired();
        return a && b && c && d;
    }
    static int AddOf(RuleCore.GatedTraitSnapshot s) { return s.TraitValue > 0 ? s.TraitValue : 1; }
    static RuleCore.GatedTraitSnapshot Snap(string id)
    {
        var all = RuleCore.StructuredGatedTraitSnapshotsForTest();
        for (int i = 0; i < all.Length; i++) if (all[i].CardId == id) return all[i];
        return null;
    }

    // ==================================================================
    //  入口
    // ==================================================================
    static readonly string[] Channels = { "rally", "strike", "ambush" };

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

            Try(delegate { SectionData(pool, originalTruth); }, "DATA");
            Try(delegate { SectionGateStatic(pool); }, "GATE");
            var snaps = RuleCore.StructuredGatedTraitSnapshotsForTest();
            foreach (var s in snaps)
            {
                var ss = s;
                Try(delegate { Positive(pool, ss); }, "POS_" + s.CardId);
            }
            foreach (var s in snaps)
            {
                if (s.Ca != 40 || s.KeywordChannel != "rally") continue;
                var ss = s;
                Try(delegate { PosRealPlayCard(pool, ss); }, "PLAYCARD_" + s.CardId);
            }
            foreach (var s in snaps)
            {
                var ss = s;
                Try(delegate { NegativeRow(pool, ss); }, "NEG_" + s.CardId);
            }
            Try(delegate { EdgeStackAndFailureIsolation(pool); }, "EDGE");
            Try(delegate { RegressionEarlierOwners(pool); }, "REG");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
        }
        catch (Exception e)
        {
            Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            int missing = 0;
            var ids = RuleCore.StructuredGatedTraitIdsForTest();
            for (int i = 0; i < ids.Length; i++) if (!Covered.Contains(ids[i])) { missing++; Debug.LogError(Tag + " GAP " + ids[i] + " | 真实入口正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA
    // ==================================================================
    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        var snaps = RuleCore.StructuredGatedTraitSnapshotsForTest();
        Ok(RuleCore.StructuredGatedTraitCountForTest == 10 && snaps.Length == 10, "data.count.10", "runtime=" + RuleCore.StructuredGatedTraitCountForTest + " snaps=" + snaps.Length);
        var ids = RuleCore.StructuredGatedTraitIdsForTest();
        var wantIds = new[] { "AM19", "ASH70", "DA21", "GOF7", "GOF89", "GSC20", "SAU15", "SW22", "TAU18", "TAU72" };
        Ok(ids != null && ids.Length == 10 && ids.Distinct().Count() == 10 && ids.All(x => wantIds.Contains(x)), "data.ids.10.unique.match", string.Join(",", ids ?? new string[0]));
        Ok(wantIds.All(id => originalTruth.Contains("\"id\":\"" + id + "\"")), "data.rawTruth.containsAllTenIds");
        int rallyN = snaps.Count(s => s.KeywordChannel == "rally"), strikeN = snaps.Count(s => s.KeywordChannel == "strike"), ambushN = snaps.Count(s => s.KeywordChannel == "ambush");
        Ok(rallyN == 7 && strikeN == 2 && ambushN == 1, "data.channels.rally7.strike2.ambush1", "rally=" + rallyN + " strike=" + strikeN + " ambush=" + ambushN);
        int permN = snaps.Count(s => s.Expiry == 0), endN = snaps.Count(s => s.Expiry == 1), startN = snaps.Count(s => s.Expiry == 2);
        Ok(permN == 8 && endN == 1 && startN == 1, "data.expiry.perm8.end1.start1", "perm=" + permN + " end=" + endN + " start=" + startN);
        int presenceN = snaps.Count(s => s.TraitValue == 0), valuedN = snaps.Count(s => s.TraitValue > 0);
        Ok(presenceN == 8 && valuedN == 2 && snaps.Select(s => s.TraitKey).Distinct().Count() == 7, "data.traits.presence8.valued2.distinct7", "presence=" + presenceN + " valued=" + valuedN + " distinct=" + snaps.Select(s => s.TraitKey).Distinct().Count());
        int ca30N = snaps.Count(s => s.Ca == 30), ca40N = snaps.Count(s => s.Ca == 40);
        Ok(ca30N == 3 && ca40N == 7, "data.ca.ca30_3.ca40_7", "ca30=" + ca30N + " ca40=" + ca40N);
        int boardN = snaps.Count(s => s.GateCanon.Contains("boardCriteria=")), targetN = snaps.Count(s => s.GateCanon.Contains("targetCriteria=")), ctxN = snaps.Count(s => s.GateCanon.Contains("abilityContext="));
        int playerTurnN = snaps.Count(s => s.GateCanon.Contains("playerTurn=10")), cond220N = snaps.Count(s => s.GateCanon.Contains("conditionsFilter=220"));
        Ok(boardN == 6 && targetN == 3 && ctxN == 2 && playerTurnN == 2 && cond220N == 2, "data.gateShape.board6.target3.context2.playerTurn2.cond220_2", "board=" + boardN + " target=" + targetN + " ctx=" + ctxN + " playerTurn=" + playerTurnN + " cond220=" + cond220N);
        Ok(RuleCore.StructuredStatCostBuffCountForTest == 30 && RuleCore.StructuredTimedStatBuffCountForTest == 16 && RuleCore.StructuredCostBuffCountForTest == 4 && RuleCore.StructuredTalentGrantCountForTest == 96 && RuleCore.StructuredTraitBuffCountForTest == 41,
           "data.earlierOwnerTablesUnchanged.30.16.4.96.w2_41", "w1=" + RuleCore.StructuredStatCostBuffCountForTest + " timed=" + RuleCore.StructuredTimedStatBuffCountForTest + " cost=" + RuleCore.StructuredCostBuffCountForTest + " talent=" + RuleCore.StructuredTalentGrantCountForTest + " w2=" + RuleCore.StructuredTraitBuffCountForTest);

        foreach (var s in snaps)
        {
            var card = Get(pool, s.CardId);
            var t = CardAbilitiesTruth.Find(s.CardId);
            bool canonOk = false; string live = "missing";
            if (t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0] != null && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                string gc = RuleCore.StructuredGatedTraitGateCanonForTest(t.abilities[0]);
                string lc = RuleCore.StructuredGatedTraitLogicCanonForTest(t.abilities[0].logic[0]);
                canonOk = gc == s.GateCanon && lc == s.LogicCanon;
                live = "gate=[" + gc + "] logic=[" + lc + "]";
            }
            Ok(canonOk, "DATA." + s.CardId + ".liveTruthDtoCanonicalEqualsSnapshot", live);
            bool ownOnly = card != null;
            foreach (var kw in Channels) ownOnly &= RuleCore.StructuredGatedTraitOwnsChannelForTest(card, kw) == (kw == s.KeywordChannel);
            Ok(ownOnly, "DATA." + s.CardId + ".ownsOnlyDeclaredChannel." + s.KeywordChannel, "card=" + (card != null));
            bool disjoint = card != null && !RuleCore.StructuredTraitBuffOwnsKeywordForTest(card, s.KeywordChannel) && !RuleCore.StructuredPilotOwnsKeywordForTest(card, s.KeywordChannel);
            foreach (var kw in Channels) disjoint &= !RuleCore.StructuredTraitBuffOwnsKeywordForTest(card, kw);
            Ok(disjoint, "DATA." + s.CardId + ".disjointFromW2TraitAndOldPilot", "channel=" + s.KeywordChannel);
        }
    }

    // ==================================================================
    //  GATE 静态三态单测（合成 AbilityDto；ctx 只读）
    // ==================================================================
    static CardAbilitiesTruth.AbilityDto Synth(int trigger, int context = 0, int triggerValue = 0, int priority = 0, int randomAbilityChoice = 0, int logicCount = 0)
    {
        var ab = new CardAbilitiesTruth.AbilityDto { trigger = trigger, abilityContext = context, triggerValue = triggerValue, priority = priority, randomAbilityChoice = randomAbilityChoice };
        if (logicCount > 0)
        {
            ab.logic = new CardAbilitiesTruth.LogicDto[logicCount];
            for (int i = 0; i < logicCount; i++) ab.logic[i] = new CardAbilitiesTruth.LogicDto();
        }
        return ab;
    }
    static bool HasField(GateResult g, string name) { return g != null && g.FieldsRead != null && g.FieldsRead.Contains(name); }
    static bool NonGateHas(GateResult g, string prefix) { return g != null && g.NonGateFields != null && g.NonGateFields.Any(x => x != null && x.StartsWith(prefix, StringComparison.Ordinal)); }

    static void SectionGateStatic(List<CardDef> pool)
    {
        // ---- abilityContext 40 InPlayOrDying（GSC20 真 truth）----
        {
            var ctx = Ctx(pool, 4771); var carrier = PlaceReady(ctx, 0, 2, Get(pool, "GSC20"));
            var ab = CardAbilitiesTruth.Find("GSC20").abilities[0];
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 670, Keyword = "ambush", OwnerSeat = 0, Slot = 2 });
            Ok(g.Verdict == GateVerdict.Pass && g.Passed == true && g.Decidable && HasField(g, "abilityContext") && g.FieldsRead.Length == 1, "GATE.context40.onBoard.pass.readsAbilityContextOnly", g.ToString());
            ctx.Players[0].Board[2] = null;   // 离场：不再在场/待死
            var g2 = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 670, Keyword = "ambush", OwnerSeat = 0, Slot = -1 });
            Ok(g2.Verdict == GateVerdict.Reject && g2.Passed == false && g2.Decidable && g2.Reason != null && g2.Reason.Contains("abilityContext"), "GATE.context40.offBoard.reject", g2.ToString());
        }
        // ---- skip 表：trigger0 ThisCardPlayed 整段跳过 abilityContext（即使 abilityContext=50）----
        {
            var ctx = Ctx(pool, 4772); var carrier = PlaceReady(ctx, 0, 2, Get(pool, "AM19"));
            var ab = Synth(0, context: 50);
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 0, Keyword = "rally", OwnerSeat = 0, Slot = 2 });
            Ok(g.Verdict == GateVerdict.Pass && !HasField(g, "abilityContext") && NonGateHas(g, "abilityContext="), "GATE.context.skipByTrigger0.nonGateEvenIf50", g.ToString());
        }
        // ---- 默认 abilityContext=0(Play) 是活闸：TAU18 trigger580 在场通过 / 离场拒绝 ----
        {
            var ctx = Ctx(pool, 4773); var carrier = PlaceReady(ctx, 0, 2, Get(pool, "TAU18")); var tgt = PlaceReady(ctx, 1, 2, Body("B477_GATE_TAU18_TGT", 3, 3, 20));
            var ab = CardAbilitiesTruth.Find("TAU18").abilities[0];
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 580, Keyword = "strike", OwnerSeat = 0, Slot = 2, TargetCard = tgt });
            Ok(g.Verdict == GateVerdict.Pass && HasField(g, "abilityContext") && HasField(g, "targetCriteria"), "GATE.context.defaultPlay.aliveOnBoard.pass.withTargetCriteria", g.ToString());
            ctx.Players[0].Board[2] = null;
            var g2 = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 580, Keyword = "strike", OwnerSeat = 0, Slot = -1, TargetCard = tgt });
            Ok(g2.Verdict == GateVerdict.Reject && g2.Reason.Contains("abilityContext") && !HasField(g2, "targetCriteria"), "GATE.context.defaultPlay.offBoard.reject.shortCircuitBeforeTargetCriteria", g2.ToString());
        }
        // ---- triggerValue 600/605：只在 thisCard==actingCard 时是门槛 ----
        {
            var ctx = Ctx(pool, 4774); var carrier = PlaceReady(ctx, 0, 2, Body("B477_GATE_SPIRIT", 2, 2, 5));
            var ab = Synth(600, triggerValue: 3);
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 600, Keyword = "spiritstone", OwnerSeat = 0, Slot = 2, ActingCard = carrier, CurrentSpiritStone = 3 });
            Ok(g.Verdict == GateVerdict.Pass && HasField(g, "triggerValue") && HasField(g, "abilityContext"), "GATE.triggerValue600.equal3.pass", g.ToString());
            var gLow = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 600, Keyword = "spiritstone", OwnerSeat = 0, Slot = 2, ActingCard = carrier, CurrentSpiritStone = 2 });
            Ok(gLow.Verdict == GateVerdict.Reject && gLow.Reason != null && gLow.Reason.Contains("triggerValue"), "GATE.triggerValue600.have2.lt3.reject", gLow.ToString());
            var gNull = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 600, Keyword = "spiritstone", OwnerSeat = 0, Slot = 2, ActingCard = carrier });
            Ok(gNull.Verdict == GateVerdict.Unsupported && gNull.Passed == null && !gNull.Decidable, "GATE.triggerValue600.noResource.unsupported", gNull.ToString());
            var other = PlaceReady(ctx, 0, 5, Body("B477_GATE_OTHER", 1, 1, 1));
            var gOther = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 600, Keyword = "spiritstone", OwnerSeat = 0, Slot = 2, ActingCard = other });
            Ok(gOther.Verdict == GateVerdict.Pass, "GATE.triggerValue600.actingCard!=thisCard.thresholdNotApplied.pass", gOther.ToString());
            var abF = Synth(605, triggerValue: 3);
            var gFp = TruthAbilityGate.Evaluate(ctx, carrier, abF, new TruthAbilityTriggerContext { TriggerNumber = 605, OwnerSeat = 0, Slot = 2, ActingCard = carrier, CurrentFaith = 4 });
            var gFr = TruthAbilityGate.Evaluate(ctx, carrier, abF, new TruthAbilityTriggerContext { TriggerNumber = 605, OwnerSeat = 0, Slot = 2, ActingCard = carrier, CurrentFaith = 2 });
            Ok(gFp.Verdict == GateVerdict.Pass && gFr.Verdict == GateVerdict.Reject && gFr.Reason.Contains("triggerValue"), "GATE.triggerValue605.faith4ge3.pass.faith2.reject", gFp + " || " + gFr);
            var abOther = Synth(580, context: 40, triggerValue: 2);
            var gOtherT = TruthAbilityGate.Evaluate(ctx, carrier, abOther, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2 });
            Ok(gOtherT.Verdict == GateVerdict.Pass && !HasField(gOtherT, "triggerValue") && NonGateHas(gOtherT, "triggerValue("), "GATE.triggerValue.onNon600Trigger.isNonGateParameter", gOtherT.ToString());
        }
        // ---- priority / randomAbilityChoice / multiCountCriteria ----
        {
            var ctx = Ctx(pool, 4775); var carrier = PlaceReady(ctx, 0, 2, Body("B477_GATE_MISC", 2, 2, 5));
            var gP = TruthAbilityGate.Evaluate(ctx, carrier, Synth(0, priority: 2), new TruthAbilityTriggerContext { TriggerNumber = 0, OwnerSeat = 0, Slot = 2 });
            Ok(gP.Verdict == GateVerdict.Pass && NonGateHas(gP, "priority(") && gP.FieldsRead.Length == 0, "GATE.priority.isLaneOrderingNonGate", gP.ToString());
            var gR1 = TruthAbilityGate.Evaluate(ctx, carrier, Synth(0, randomAbilityChoice: 1, logicCount: 1), new TruthAbilityTriggerContext { TriggerNumber = 0, OwnerSeat = 0, Slot = 2 });
            Ok(gR1.Verdict == GateVerdict.Pass && NonGateHas(gR1, "randomAbilityChoice("), "GATE.randomAbilityChoice.singleLogic.nonGate", gR1.ToString());
            var gR2 = TruthAbilityGate.Evaluate(ctx, carrier, Synth(0, randomAbilityChoice: 1, logicCount: 2), new TruthAbilityTriggerContext { TriggerNumber = 0, OwnerSeat = 0, Slot = 2 });
            Ok(gR2.Verdict == GateVerdict.Unsupported && gR2.Reason != null && gR2.Reason.Contains("randomAbilityChoice"), "GATE.randomAbilityChoice.twoLogic.unsupported", gR2.ToString());
            var abM = Synth(0); abM.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 };
            var gM = TruthAbilityGate.Evaluate(ctx, carrier, abM, new TruthAbilityTriggerContext { TriggerNumber = 0, OwnerSeat = 0, Slot = 2 });
            Ok(gM.Verdict == GateVerdict.Unsupported && gM.Reason != null && gM.Reason.Contains("multiCountCriteria"), "GATE.multiCountCriteria.repeatAmplifier.unsupported", gM.ToString());
            var gNull = TruthAbilityGate.Evaluate(ctx, carrier, null, new TruthAbilityTriggerContext { TriggerNumber = 0 });
            Ok(gNull.Verdict == GateVerdict.Unsupported && gNull.Passed == null, "GATE.nullAbility.unsupported", gNull.ToString());
            var gMis = TruthAbilityGate.Evaluate(ctx, carrier, CardAbilitiesTruth.Find("TAU18").abilities[0], new TruthAbilityTriggerContext { TriggerNumber = 0, OwnerSeat = 0, Slot = 2 });
            Ok(gMis.Verdict == GateVerdict.Reject && gMis.Reason != null && gMis.Reason.Contains("trigger"), "GATE.triggerMismatch.reject", gMis.ToString());
        }
        // ---- actingCardCriteria（AM7 真 truth：ta10 friendly includeMinions keywordFilter=10）----
        {
            var ctx = Ctx(pool, 4776); var carrier = PlaceReady(ctx, 0, 2, Body("B477_GATE_ACT_CARRIER", 2, 2, 5));
            var ab = CardAbilitiesTruth.Find("AM7").abilities[0];
            var veh = PlaceReady(ctx, 0, 3, KeywordBody("B477_GATE_ACT_VEHICLE10", 10, 2, 2, 20));
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 190, OwnerSeat = 0, Slot = 2, ActingCard = veh });
            Ok(g.Verdict == GateVerdict.Pass && HasField(g, "actingCardCriteria"), "GATE.actingCriteria.friendlyVehicleKeyword10.pass", g.ToString());
            var inf = PlaceReady(ctx, 0, 5, KeywordBody("B477_GATE_ACT_INFANTRY5", 5, 2, 2, 20));
            var gBad = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 190, OwnerSeat = 0, Slot = 2, ActingCard = inf });
            Ok(gBad.Verdict == GateVerdict.Reject && gBad.Reason.Contains("actingCardCriteria"), "GATE.actingCriteria.friendlyInfantryKeyword5.reject", gBad.ToString());
            var foeVeh = PlaceReady(ctx, 1, 3, KeywordBody("B477_GATE_ACT_ENEMY_VEHICLE10", 10, 2, 2, 20));
            var gFoe = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 190, OwnerSeat = 0, Slot = 2, ActingCard = foeVeh });
            Ok(gFoe.Verdict == GateVerdict.Reject && gFoe.Reason.Contains("actingCardCriteria"), "GATE.actingCriteria.enemyVehicle.friendlyUnitsFails.reject", gFoe.ToString());
            var gNull = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 190, OwnerSeat = 0, Slot = 2, ActingCard = null });
            Ok(gNull.Verdict == GateVerdict.Unsupported && gNull.Reason.Contains("actingCard"), "GATE.actingCriteria.missingActingCard.unsupported", gNull.ToString());
        }
        // ---- targetCriteria（SW22 / TAU18 真 truth：ta10 + cond220 exclude）----
        {
            var ctx = Ctx(pool, 4777); var carrier = PlaceReady(ctx, 0, 2, Get(pool, "SW22"));
            var ab = CardAbilitiesTruth.Find("SW22").abilities[0];
            var em = PlaceReady(ctx, 1, 2, Body("B477_GATE_SW22_ENEMY_MINION_ALIVE", 2, 2, 20));
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = em });
            Ok(g.Verdict == GateVerdict.Pass && HasField(g, "abilityContext") && HasField(g, "targetCriteria"), "GATE.target.SW22.enemyMinionAlive.pass.readsContextAndTarget", g.ToString());
            var ctx2 = Ctx(pool, 4778); var carrier2 = PlaceReady(ctx2, 0, 2, Get(pool, "SW22"));
            var gHero = TruthAbilityGate.Evaluate(ctx2, carrier2, ab, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = ctx2.Players[1].Warlord });
            Ok(gHero.Verdict == GateVerdict.Reject && gHero.Reason.Contains("targetCriteria"), "GATE.target.SW22.enemyHeroExcludedByIncludeMinionsOnly.reject", gHero.ToString());
            var ctx3 = Ctx(pool, 4779); var carrier3 = PlaceReady(ctx3, 0, 2, Get(pool, "SW22")); var em3 = PlaceReady(ctx3, 1, 2, Body("B477_GATE_SW22_DOOMED", 2, 2, 20));
            em3.Health = 0;
            var gDoom = TruthAbilityGate.Evaluate(ctx3, carrier3, ab, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = em3 });
            Ok(gDoom.Verdict == GateVerdict.Reject && gDoom.Reason.Contains("targetCriteria"), "GATE.target.SW22.enemyMinionDoomed.cond220Excluded.reject", gDoom.ToString());
            var gMiss = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = null });
            Ok(gMiss.Verdict == GateVerdict.Unsupported && gMiss.Reason.Contains("targetCard"), "GATE.target.SW22.missingTargetCard.unsupported", gMiss.ToString());
            var ctx4 = Ctx(pool, 4780); var carrier4 = PlaceReady(ctx4, 0, 2, Get(pool, "TAU18")); var ab4 = CardAbilitiesTruth.Find("TAU18").abilities[0];
            var gHeroOk = TruthAbilityGate.Evaluate(ctx4, carrier4, ab4, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = ctx4.Players[1].Warlord });
            Ok(gHeroOk.Verdict == GateVerdict.Pass, "GATE.target.TAU18.enemyHeroAlive.included.pass", gHeroOk.ToString());
            var ally = PlaceReady(ctx4, 0, 3, Body("B477_GATE_TAU18_FRIENDLY", 2, 2, 20));
            var gAlly = TruthAbilityGate.Evaluate(ctx4, carrier4, ab4, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = ally });
            Ok(gAlly.Verdict == GateVerdict.Reject && gAlly.Reason.Contains("targetCriteria"), "GATE.target.TAU18.friendlyMinion.reject", gAlly.ToString());
            var em4 = PlaceReady(ctx4, 1, 2, Body("B477_GATE_TAU18_DOOMED", 2, 2, 20)); em4.Health = 0;
            var gDoom2 = TruthAbilityGate.Evaluate(ctx4, carrier4, ab4, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = em4 });
            Ok(gDoom2.Verdict == GateVerdict.Reject && gDoom2.Reason.Contains("targetCriteria"), "GATE.target.TAU18.doomedMinion.cond220Excluded.reject", gDoom2.ToString());
            var gMiss2 = TruthAbilityGate.Evaluate(ctx4, carrier4, ab4, new TruthAbilityTriggerContext { TriggerNumber = 580, OwnerSeat = 0, Slot = 2, TargetCard = null });
            Ok(gMiss2.Verdict == GateVerdict.Unsupported, "GATE.target.TAU18.missingTargetCard.unsupported", gMiss2.ToString());
        }
        // ---- boardCriteria：playerTurn-only（truth 缺 countCriteria 键，按全 0 对象 + playerTurn）----
        {
            var ctx = Ctx(pool, 4781); var carrier = PlaceReady(ctx, 0, 2, Get(pool, "TAU7")); var ab = CardAbilitiesTruth.Find("TAU7").abilities[0];
            ctx.Active = 0;
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 30, Keyword = "turnstart", OwnerSeat = 0, Slot = 2 });
            Ok(g.Verdict == GateVerdict.Pass && HasField(g, "boardCriteria"), "GATE.board.playerTurnOnly.TAU7.ownerTurn.pass", g.ToString() + " liveBoard=[playerTurn=" + ab.boardCriteria.playerTurn + ",countCriteria=" + (ab.boardCriteria.countCriteria != null) + "]=");
            ctx.Active = 1;
            var gBad = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 30, Keyword = "turnstart", OwnerSeat = 0, Slot = 2 });
            Ok(gBad.Verdict == GateVerdict.Reject && gBad.Reason.Contains("boardCriteria"), "GATE.board.playerTurnOnly.TAU7.enemyTurn.reject", gBad.ToString());
        }
        // ---- boardCriteria：count 比较（AM19 全 0 友方随从；DA21 playerTurn AND count）----
        {
            var ctx = Ctx(pool, 4782); var carrier = PlaceReady(ctx, 0, 2, Get(pool, "AM19")); var ab = CardAbilitiesTruth.Find("AM19").abilities[0];
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 0, Keyword = "rally", OwnerSeat = 0, Slot = 2 });
            Ok(g.Verdict == GateVerdict.Pass && HasField(g, "boardCriteria"), "GATE.board.count.AM19.noOtherFriendlyMinion.pass", g.ToString());
            var ally = PlaceReady(ctx, 0, 3, Body("B477_GATE_AM19_EXTRA_ALLY", 2, 2, 20));
            var gBad = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 0, Keyword = "rally", OwnerSeat = 0, Slot = 2 });
            Ok(gBad.Verdict == GateVerdict.Reject && gBad.Reason.Contains("boardCriteria"), "GATE.board.count.AM19.oneOtherFriendlyMinion.ne0.reject", gBad.ToString() + " ally=" + (ally != null));

            var ctx2 = Ctx(pool, 4783); var carrier2 = PlaceReady(ctx2, 0, 2, Get(pool, "DA21")); var ab2 = CardAbilitiesTruth.Find("DA21").abilities[0];
            ctx2.Active = 0;
            var g2 = TruthAbilityGate.Evaluate(ctx2, carrier2, ab2, new TruthAbilityTriggerContext { TriggerNumber = 0, Keyword = "rally", OwnerSeat = 0, Slot = 2 });
            Ok(g2.Verdict == GateVerdict.Pass, "GATE.board.playerTurnAndCount.DA21.ownTurnAlone.pass", g2.ToString());
            PlaceReady(ctx2, 0, 3, Body("B477_GATE_DA21_EXTRA_ALLY", 2, 2, 20));
            var g2Count = TruthAbilityGate.Evaluate(ctx2, carrier2, ab2, new TruthAbilityTriggerContext { TriggerNumber = 0, Keyword = "rally", OwnerSeat = 0, Slot = 2 });
            Ok(g2Count.Verdict == GateVerdict.Reject && g2Count.Reason.Contains("boardCriteria"), "GATE.board.playerTurnAndCount.DA21.extraAlly.reject", g2Count.ToString());
            var ctx3 = Ctx(pool, 4784); var carrier3 = PlaceReady(ctx3, 0, 2, Get(pool, "DA21")); ctx3.Active = 1;
            var g3Turn = TruthAbilityGate.Evaluate(ctx3, carrier3, ab2, new TruthAbilityTriggerContext { TriggerNumber = 0, Keyword = "rally", OwnerSeat = 0, Slot = 2 });
            Ok(g3Turn.Verdict == GateVerdict.Reject && g3Turn.Reason.Contains("boardCriteria"), "GATE.board.playerTurnAndCount.DA21.enemyTurnEvenAlone.reject", g3Turn.ToString());
        }
        // ---- boardCriteria：CountEval 不收 excludeCondition ⇒ Unsupported（⛔不静默当未取反）----
        {
            var ctx = Ctx(pool, 4785); var carrier = PlaceReady(ctx, 0, 2, Body("B477_GATE_BOARD_UNSUP", 2, 2, 5));
            var ab = Synth(0);
            ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { triggerIf = 1, referenceValue = 0, countCriteria = new CardAbilitiesTruth.CountCriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1, conditionsFilter = 220, excludeCondition = 1 } };
            var g = TruthAbilityGate.Evaluate(ctx, carrier, ab, new TruthAbilityTriggerContext { TriggerNumber = 0, OwnerSeat = 0, Slot = 2 });
            Ok(g.Verdict == GateVerdict.Unsupported && g.Reason != null && g.Reason.Contains("excludeCondition"), "GATE.board.countCriteria.excludeCondition.unsupported", g.ToString());
        }
    }

    // ==================================================================
    //  POSITIVE：逐行真实关键词入口
    // ==================================================================
    static void Positive(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        if (s.Ca == 40 && s.KeywordChannel == "rally") PosRallySelf(pool, s);
        else if (s.CardId == "ASH70") PosAsh70TimedTargeted(pool, s);
        else if (s.CardId == "GSC20") PosGsc20Ambush(pool, s);
        else if (s.CardId == "SW22" || s.CardId == "TAU18") PosStrikeEnemyTarget(pool, s);
        else Ok(false, "positive." + s.CardId + ".noFixture", "missing fixture branch");
    }

    // ca40 rally 自加：AM19(血渴 untilEnd) · DA21(flank) · GOF7(fast) · GOF89(flank) · SAU15(stealth) · TAU72(flank)
    static void PosRallySelf(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        ResetCounters();
        var card = Get(pool, s.CardId); var ctx = Ctx(pool, 4800 + s.CardId.GetHashCode() % 100); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var foe = PlaceReady(ctx, 1, 2, Body("B477_" + s.CardId + "_FOE", 5, 5, 20));
        if (carrier == null) { Ok(false, "positive." + s.CardId + ".fixture", "carrier null"); return; }
        int add = AddOf(s);
        var obs = ObsN(s.TraitKey, add, "carrier", carrier, true, "foe", foe, false, "ownWarlord(hero not counted)", ps.Warlord, false, "foeWarlord", os.Warlord, false);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, s.KeywordChannel, 0, 2, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && fired && OnlyGt(1) && GtApplied == 1 && AllObs(obs, s.TraitKey, s.Expiry == 1 ? "end" : "perm");
        bool done = applied;
        string after = "";
        if (s.Expiry == 1)
        {
            EndAndPump(ctx);
            done = applied && ctx.Active == 1 && CheckExpired(obs[0], s.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3] }, s.TraitKey, "perm") && RecCount(obs[0].U, s.TraitKey) == 0;
            after = " afterEnd active=" + ctx.Active;
        }
        Ok(done, s.CardId + "." + s.Name.Replace(" ", "") + ".rally0.keywordDispatch.ca40.selfOnly." + s.TraitKey + "+" + add + (s.Expiry == 1 ? ".untilEndOfTurn.expiresAtTurnEnd" : ".permanent"),
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, s.TraitKey, s.Expiry == 1 ? "end" : "perm") + after);
        Covered.Add(s.CardId);
    }

    // ASH70 Swooping Hawk Exarch：rally0 → ability targetCriteria ta30（身份闸）→ ca30 ta30 chosen ally 得 vanguard untilPlayerTurnStart（施放者下个回合开始撤）
    static void PosAsh70TimedTargeted(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        ResetCounters();
        var card = Get(pool, s.CardId); var ctx = Ctx(pool, 4840); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B477_ASH70_CHOSEN_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477_ASH70_FOE", 5, 5, 20));
        if (carrier == null || ally == null) { Ok(false, "positive.ASH70.fixture", "null unit"); return; }
        int add = AddOf(s);
        var obs = ObsN(s.TraitKey, add, "chosenAlly", ally, true, "carrier(self)", carrier, false, "enemyFoe", foe, false, "ownWarlord", ps.Warlord, false, "foeWarlord", os.Warlord, false);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, s.KeywordChannel, 0, 2, ally); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && fired && OnlyGt(1) && GtApplied == 1 && AllObs(obs, s.TraitKey, "start");
        bool done = applied && SurvivesUntilOwnerNextTurnStart(ctx, 0, () => AllObs(obs, s.TraitKey, "start"), () => CheckExpired(obs[0], s.TraitKey) && AllObs(new[] { obs[1], obs[2], obs[3], obs[4] }, s.TraitKey, "perm"));
        Ok(done, "ASH70.SwoopingHawkExarch.rally0.keywordDispatch.ca30.ta30.chosenAlly.vanguard+1.untilPlayerTurnStart.expiresAtCasterNextTurnStart",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, s.TraitKey, "start") + " active=" + ctx.Active);
        Covered.Add(s.CardId);
    }

    // GSC20 Aberrant：ambush670 → abilityContext40 → ca40 self 得 vanguard 永久
    static void PosGsc20Ambush(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        ResetCounters();
        var card = Get(pool, s.CardId); var ctx = Ctx(pool, 4850); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B477_GSC20_ALLY", 4, 4, 20));
        var foe = PlaceReady(ctx, 1, 2, Body("B477_GSC20_FOE", 5, 5, 20));
        if (carrier == null) { Ok(false, "positive.GSC20.fixture", "carrier null"); return; }
        int add = AddOf(s);
        var obs = ObsN(s.TraitKey, add, "carrier", carrier, true, "ally", ally, false, "foe", foe, false, "ownWarlord", ps.Warlord, false, "foeWarlord", os.Warlord, false);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, s.KeywordChannel, 0, 2, null); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && fired && OnlyGt(1) && GtApplied == 1 && AllObs(obs, s.TraitKey, "perm") && carrier.Has("vanguard");
        Ok(applied, "GSC20.Aberrant.ambush670.keywordDispatch.abilityContext40.pass.ca40.self.vanguard+1.permanent",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, s.TraitKey, "perm"));
        Covered.Add(s.CardId);
    }

    // SW22(huntMark1) / TAU18(markerlight2)：strike580 → targetCriteria ta10 敌方存活（非将死）→ ca30 ta30 chosen 目标永久
    static void PosStrikeEnemyTarget(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        ResetCounters();
        var card = Get(pool, s.CardId); var ctx = Ctx(pool, s.CardId == "SW22" ? 4860 : 4861); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("B477_" + s.CardId + "_ENEMY_MINION_ALIVE", 2, 5, 20));
        var otherEnemy = PlaceReady(ctx, 1, 3, Body("B477_" + s.CardId + "_OTHER_ENEMY", 4, 4, 20));
        var ally = PlaceReady(ctx, 0, 3, Body("B477_" + s.CardId + "_ALLY", 4, 4, 20));
        if (carrier == null || target == null) { Ok(false, "positive." + s.CardId + ".fixture", "null unit"); return; }
        int add = AddOf(s);
        var obs = ObsN(s.TraitKey, add, "chosenEnemyTarget", target, true, "otherEnemy", otherEnemy, false, "ally", ally, false, "carrier(self not target)", carrier, false, "ownWarlord", ps.Warlord, false, "foeWarlord(hero not target)", os.Warlord, false);
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, s.KeywordChannel, 0, 2, target); RuleCore.PumpActionQueues(ctx);
        bool applied = card != null && fired && OnlyGt(1) && GtApplied == 1 && AllObs(obs, s.TraitKey, "perm") && target.KwValue(s.TraitKey) == add && RecCount(target, s.TraitKey) == 1 && RecValueOfSingle(target, s.TraitKey) == add;
        Ok(applied, s.CardId + "." + s.Name.Replace(" ", "") + ".strike580.keywordDispatch." + (s.CardId == "SW22" ? "abilityContext40." : "defaultPlay.") + "targetCriteria.enemyAliveMinion.pass.ca30.ta30.chosen." + s.TraitKey + "+" + add + ".permanent",
           "fired=" + fired + " " + Counters() + " || " + ObsDetail(obs, s.TraitKey, "perm"));
        Covered.Add(s.CardId);
    }

    // ==================================================================
    //  PLAYCARD：六行 ca40 rally 兵种真 PlayCard 复核
    // ==================================================================
    static void PosRealPlayCard(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        ResetCounters();
        var card = Get(pool, s.CardId); var ctx = Ctx(pool, 4900 + s.CardId.GetHashCode() % 50); var ps = ctx.Players[0];
        if (card == null) { Ok(false, "playcard." + s.CardId + ".fixture", "card null"); return; }
        ps.Hand.Add(ctx.NewInstance(card));
        int landed = -1;
        int code = RuleCore.PlayCard(ctx, 0, 0, 0, out landed); RuleCore.PumpActionQueues(ctx);
        UnitState carrier = landed >= 0 && landed < BoardSpec.Size ? ps.Board[landed] : null;
        int add = AddOf(s);
        bool ok = code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == s.CardId && carrier.OwnerSeat == 0
            && RuleCore.StructuredGatedTraitExecutionsForTest == 1 && RuleCore.StructuredGatedTraitRejectedForTest == 0 && RuleCore.StructuredGatedTraitAppliedTargetsForTest == 1 && OthersZero()
            && RawOf(carrier, s.TraitKey) == add && RecCount(carrier, s.TraitKey) == 1 && RecValueOfSingle(carrier, s.TraitKey) == add
            && OwnedGtBuffs(carrier) == (s.Expiry == 0 ? 0 : 1) && ps.Energy == 10 - card.Cost;
        Ok(ok, s.CardId + ".realPlayCard.fromHand.deploy.thenRally0.ownerOnce." + s.TraitKey + "+" + add + (s.Expiry == 0 ? ".permanent.noTempBuff" : ".untilEnd.oneTempBuff"),
           "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " want=" + (10 - card.Cost) + " " + Counters()
           + (carrier == null ? " carrier=null" : " raw=" + RawOf(carrier, s.TraitKey) + " recCount=" + RecCount(carrier, s.TraitKey) + " recVal=" + RecValueOfSingle(carrier, s.TraitKey) + " buffs=" + OwnedGtBuffs(carrier)));
    }

    // ==================================================================
    //  NEGATIVE：每行真入口反例 + owner 隔离探针
    // ==================================================================
    static void NegOutcome(string id, string tag, bool fired, bool traitSeen, bool countersValid, string detail)
    {
        // 真入口可能被 EnqueueAbility 既有引擎预闸先挡下（fired=false,GtExec=0），也可能先放行再由本 owner Reject（fired=true,GtExec=1,GtRej=1）；
        // 两种都必须：无 trait / 无 TempBuff / 无任何旧结构化 owner 计数。隔离探针另证本 owner 自己在同一夹具上必为 Reject+认领。
        bool entryOk = ((!fired && GtExec == 0) || (fired && GtExec == 1 && GtRej == 1 && GtApplied == 0)) && OthersZero();
        Ok(entryOk && !traitSeen && countersValid, id + ".realEntry." + tag + ".notApplied.oldOwnersZero", detail);
    }

    static void NegativeRow(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        if (s.CardId == "ASH70") { NegAsh70Unsupported(pool, s); return; }
        ResetCounters();
        var card = Get(pool, s.CardId); var ctx = Ctx(pool, 5000 + s.CardId.GetHashCode() % 200); var ps = ctx.Players[0]; var os = ctx.Players[1];
        UnitState carrier = null, chosen = null, extra = null, foe = null;
        string tag; string kw = s.KeywordChannel; int slot = 2;
        int add = AddOf(s);
        if (s.GateCanon.Contains("boardCriteria="))
        {
            // 棋盘计数闸：多放一名友方随从 ⇒ count=1 ≠ 0
            carrier = PlaceReady(ctx, 0, 2, card);
            extra = PlaceReady(ctx, 0, 3, Body("B477_NEG_" + s.CardId + "_EXTRA_FRIENDLY", 2, 2, 20));
            foe = PlaceReady(ctx, 1, 2, Body("B477_NEG_" + s.CardId + "_FOE", 2, 2, 20));
            tag = "boardCount.extraFriendlyMinion.ne0";
        }
        else if (s.CardId == "SW22")
        {
            // 目标闸：ta10 enemy includeMinions only（includeHero=0）⇒ 敌方督军（英雄）不过
            carrier = PlaceReady(ctx, 0, 2, card);
            chosen = os.Warlord;
            tag = "targetCriteria.enemyHeroNotIncludedByHero0";
        }
        else if (s.CardId == "TAU18")
        {
            // 目标闸：cond220 excludeCondition=1 ⇒ 将死（Health<=0）敌方随从不过
            carrier = PlaceReady(ctx, 0, 2, card);
            chosen = PlaceReady(ctx, 1, 2, Body("B477_NEG_TAU18_DOOMED_ENEMY", 2, 5, 20));
            chosen.Health = 0;
            tag = "targetCriteria.doomedMinionExcludedByCond220";
        }
        else if (s.CardId == "GSC20")
        {
            // abilityContext40：载体离场且不在 DyingThisAction ⇒ 不过（真入口可能被 EnqueueAbility 既有 context 闸先挡）
            carrier = PlaceReady(ctx, 0, 2, card);
            ctx.Players[0].Board[2] = null;
            slot = -1;
            tag = "abilityContext40.carrierNotInPlayOrDying";
        }
        else { Ok(false, "neg." + s.CardId + ".noFixture", "missing"); return; }
        if (carrier == null) { Ok(false, "neg." + s.CardId + ".fixture", "carrier null"); return; }
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, kw, 0, slot, chosen); RuleCore.PumpActionQueues(ctx);
        bool traitSeen = RawOf(carrier, s.TraitKey) != 0 || RecCount(carrier, s.TraitKey) != 0 || OwnedGtBuffs(carrier) != 0;
        if (chosen != null) traitSeen |= RawOf(chosen, s.TraitKey) != 0 || RecCount(chosen, s.TraitKey) != 0 || OwnedGtBuffs(chosen) != 0;
        if (extra != null) traitSeen |= RawOf(extra, s.TraitKey) != 0 || RecCount(extra, s.TraitKey) != 0;
        if (foe != null) traitSeen |= RawOf(foe, s.TraitKey) != 0 || RecCount(foe, s.TraitKey) != 0;
        bool countersValid = GtApplied == 0;
        int firedExec = GtExec, firedRej = GtRej;
        string detail = "fired=" + fired + " " + Counters() + " carrierRaw=" + RawOf(carrier, s.TraitKey) + " rec=" + RecCount(carrier, s.TraitKey) + " buffs=" + OwnedGtBuffs(carrier);
        NegOutcome(s.CardId, tag, fired, traitSeen, countersValid, detail);

        // ---- owner 隔离探针：同一夹具直接调本 owner（不强制放行/不改 gate）⇒ 必须认领并 Reject，0 效果、0 TempBuff、旧 owner 仍 0 ----
        ResetCounters();
        int probeFired = -1;
        bool claimed = RuleCore.StructuredGatedTraitExecuteKeywordProbeForTest(ctx, carrier, kw, chosen, out probeFired);
        bool traitAfter = RawOf(carrier, s.TraitKey) != 0 || RecCount(carrier, s.TraitKey) != 0 || OwnedGtBuffs(carrier) != 0;
        if (chosen != null) traitAfter |= RawOf(chosen, s.TraitKey) != 0 || RecCount(chosen, s.TraitKey) != 0 || OwnedGtBuffs(chosen) != 0;
        if (extra != null) traitAfter |= RawOf(extra, s.TraitKey) != 0 || RecCount(extra, s.TraitKey) != 0;
        Ok(claimed && probeFired == 0 && GtExec == 1 && GtRej == 1 && GtApplied == 0 && OthersZero() && !traitAfter, s.CardId + ".ownerProbe." + tag + ".claimedReject.zeroEffect.oldPathNotRun",
           "claimed=" + claimed + " probeFired=" + probeFired + " entryFiredExec=" + firedExec + "/rej=" + firedRej + " | afterProbe " + Counters());
    }

    // ASH70：唯一带闸行的闸是 ta30 身份（候选==targetCard）⇒ 有 targetCard 时恒过；无 targetCard ⇒ Unsupported（缺判定输入）⇒ 不认领、Exec0、交回旧路。
    static void NegAsh70Unsupported(List<CardDef> pool, RuleCore.GatedTraitSnapshot s)
    {
        ResetCounters();
        var card = Get(pool, s.CardId); var ctx = Ctx(pool, 5090); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("B477_ASH70_UNSUP_ALLY", 4, 4, 20));
        var g = RuleCore.StructuredGatedTraitEvaluateForTest(ctx, carrier, s.KeywordChannel, null);
        bool handles = RuleCore.StructuredGatedTraitHandlesKeywordForTest(ctx, carrier, s.KeywordChannel, null);
        int probeFired = -1;
        bool claimed = RuleCore.StructuredGatedTraitExecuteKeywordProbeForTest(ctx, carrier, s.KeywordChannel, null, out probeFired);
        bool clean = RawOf(carrier, s.TraitKey) == 0 && RecCount(carrier, s.TraitKey) == 0 && OwnedGtBuffs(carrier) == 0 && RawOf(ally, s.TraitKey) == 0 && RecCount(ally, s.TraitKey) == 0 && OwnedGtBuffs(ally) == 0;
        Ok(g != null && g.Verdict == GateVerdict.Unsupported && !g.Decidable && g.Reason != null && g.Reason.Contains("targetCard") && !handles && !claimed && probeFired == 0 && GtExec == 0 && GtRej == 0 && GtApplied == 0 && OthersZero() && clean,
           "ASH70.missingTargetCard.ta30.unsupported.notClaimed.exec0.fallsBackToOldPath", "verdict=" + (g == null ? "null" : g.Verdict.ToString()) + " reason=" + (g == null ? "" : g.Reason) + " handles=" + handles + " claimed=" + claimed + " " + Counters());
    }

    // ==================================================================
    //  EDGE：重复施加合并同一 TraitEffectRecord；先拒绝后通过互不污染
    // ==================================================================
    static void EdgeStackAndFailureIsolation(List<CardDef> pool)
    {
        // TAU18 markerlight 2 同目标两次（Strike 自同一 TAU18）⇒ 同一 TraitEffectRecord 值4，关键词 raw4，仍只有1条记录、无 TempBuff
        ResetCounters();
        var card = Get(pool, "TAU18"); var ctx = Ctx(pool, 5501); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var target = PlaceReady(ctx, 1, 2, Body("B477_EDGE_TAU18_TARGET", 2, 5, 20));
        bool f1 = RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, target); RuleCore.PumpActionQueues(ctx);
        int raw1 = RawOf(target, "markerlight"), rec1 = RecCount(target, "markerlight"), val1 = target.TraitEffectValue("markerlight");
        bool f2 = RuleCore.FireTriggerAtForTest(ctx, carrier, "strike", 0, 2, target); RuleCore.PumpActionQueues(ctx);
        int raw2 = RawOf(target, "markerlight"), rec2 = RecCount(target, "markerlight"), val2 = target.TraitEffectValue("markerlight");
        Ok(f1 && f2 && raw1 == 2 && rec1 == 1 && val1 == 2 && raw2 == 4 && rec2 == 1 && val2 == 4 && GtExec == 2 && GtRej == 0 && GtApplied == 2 && OwnedGtBuffs(target) == 0 && OthersZero(),
           "EDGE.TAU18.markerlight2.twice.sameTarget.mergesSingleRecord.value4.raw4.Exec2", "raw " + raw1 + "->" + raw2 + " recCount " + rec1 + "->" + rec2 + " recVal " + val1 + "->" + val2 + " " + Counters());

        // 先以敌方英雄触发 SW22 被拒（0效果）→ 再以合法敌方存活随从触发通过：恰好1条 HuntMark1，拒绝那次不留痕
        ResetCounters();
        var card2 = Get(pool, "SW22"); var ctx2 = Ctx(pool, 5502); var os = ctx2.Players[1];
        var carrier2 = PlaceReady(ctx2, 0, 2, card2);
        var em = PlaceReady(ctx2, 1, 2, Body("B477_EDGE_SW22_ENEMY_MINION", 2, 5, 20));
        bool badFired = RuleCore.FireTriggerAtForTest(ctx2, carrier2, "strike", 0, 2, os.Warlord); RuleCore.PumpActionQueues(ctx2);
        bool heroHas = RawOf(os.Warlord, "huntmark") != 0 || RecCount(os.Warlord, "huntmark") != 0;
        int execAfterBad = GtExec, rejAfterBad = GtRej;
        bool okFired = RuleCore.FireTriggerAtForTest(ctx2, carrier2, "strike", 0, 2, em); RuleCore.PumpActionQueues(ctx2);
        bool pass = okFired && RawOf(em, "huntmark") == 1 && RecCount(em, "huntmark") == 1 && em.TraitEffectValue("huntmark") == 1 && RawOf(carrier2, "huntmark") == 0 && RawOf(os.Warlord, "huntmark") == 0 && RecCount(os.Warlord, "huntmark") == 0 && GtApplied == 1 && OthersZero();
        Ok(!heroHas && pass && ((!badFired && execAfterBad == 0) || (badFired && execAfterBad == 1 && rejAfterBad == 1)), "EDGE.SW22.rejectOnEnemyHeroThenLegalMinion.appliesOnceNoResidue",
           "badFired=" + badFired + " execAfterBad=" + execAfterBad + " rejAfterBad=" + rejAfterBad + " okFired=" + okFired + " emRaw=" + RawOf(em, "huntmark") + " emRec=" + RecCount(em, "huntmark") + " " + Counters());
    }

    // ==================================================================
    //  REG：旧 W2 永久/限时 + 旧 B03 仍归原 owner；本 owner 不抢
    // ==================================================================
    static void RegressionEarlierOwners(List<CardDef> pool)
    {
        // W2 永久：TAU9 rally → chosen enemy Markerlight+2，由 StructuredTraitBuff（W2）执行，本 owner 0
        ResetCounters();
        var tau9 = Get(pool, "TAU9"); var ctx = Ctx(pool, 5601); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, tau9);
        var tgt = PlaceReady(ctx, 1, 2, Body("B477_REG_TAU9_ENEMY", 4, 4, 20));
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, "rally", 0, 2, tgt); RuleCore.PumpActionQueues(ctx);
        Ok(tau9 != null && carrier != null && tgt != null && fired && W2Trait == 1 && GtExec == 0 && GtRej == 0 && RawOf(tgt, "markerlight") == 2 && RecCount(tgt, "markerlight") == 1 && TargetAndPilotRestZeroExceptW2(),
           "REG.W2.permanent.TAU9.rally.stillOwnedByW2Trait.ourExecZero.markerlightPlus2", "fired=" + fired + " " + Counters() + " tgtRaw=" + (tgt == null ? -1 : RawOf(tgt, "markerlight")));

        // W2 限时：SOR33 rally → self Invulnerable untilPlayerTurnStart，由 W2 执行并建 B476| TempBuff，本 owner 0
        ResetCounters();
        var sor33 = Get(pool, "SOR33"); var ctx2 = Ctx(pool, 5602);
        var carrier2 = PlaceReady(ctx2, 0, 2, sor33);
        bool fired2 = RuleCore.FireTriggerAtForTest(ctx2, carrier2, "rally", 0, 2, null); RuleCore.PumpActionQueues(ctx2);
        Ok(sor33 != null && carrier2 != null && fired2 && W2Trait == 1 && GtExec == 0 && GtRej == 0 && RawOf(carrier2, "invulnerable") == 1 && OwnedW2Buffs(carrier2) == 1 && OwnedGtBuffs(carrier2) == 0 && TargetAndPilotRestZeroExceptW2(),
           "REG.W2.timed.SOR33.rally.untilStart.stillOwnedByW2Trait.ourExecZero.w2TempBuff1", "fired=" + fired2 + " " + Counters() + " raw=" + (carrier2 == null ? -1 : RawOf(carrier2, "invulnerable")) + " w2Buffs=" + (carrier2 == null ? -1 : OwnedW2Buffs(carrier2)));

        // 旧 B03 波2 限时：TAU71 rally → carrier Attack+3，由 StructuredTimedStatBuff 执行，本 owner/W2 均 0
        ResetCounters();
        var tau71 = Get(pool, "TAU71"); var ctx3 = Ctx(pool, 5603);
        var carrier3 = PlaceReady(ctx3, 0, 2, tau71);
        int atk0 = carrier3 == null ? -999 : carrier3.Attack;
        bool fired3 = RuleCore.FireTriggerAtForTest(ctx3, carrier3, "rally", 0, 2, null); RuleCore.PumpActionQueues(ctx3);
        Ok(tau71 != null && carrier3 != null && fired3 && TimedExec == 1 && GtExec == 0 && W2Trait == 0 && carrier3.Attack == atk0 + 3 && OldOwnedTimedBuffs(carrier3) == 1,
           "REG.B03W2.TAU71.rally.timedOwnerOnce.ourExecZero.attackPlus3", "fired=" + fired3 + " " + Counters() + " attack " + atk0 + "->" + (carrier3 == null ? -999 : carrier3.Attack) + " oldTimedBuffs=" + (carrier3 == null ? -1 : OldOwnedTimedBuffs(carrier3)));
        Ok(RuleCore.StructuredTalentGrantCountForTest == 96 && RuleCore.StructuredTalentGrantExecutionsForTest == 0 && RuleCore.StructuredStatCostBuffCountForTest == 30 && RuleCore.StructuredTimedStatBuffCountForTest == 16,
           "REG.earlierOwnerTablesAndCountersUnchanged.B10_96.B03W1_30.B03W2Timed_16", Counters());
    }
    static bool TargetAndPilotRestZeroExceptW2() { return ScbExec == 0 && TimedExec == 0 && CostExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }
    static int OldOwnedTimedBuffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return 0;
        int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B03W2|", StringComparison.Ordinal)) n++; }
        return n;
    }

    // ==================================================================
    //  DRIFT：只改内存 truth DTO；owner 必须拒收；真实关键词入口 GtExec==0；还原后重新全部可认领
    // ==================================================================
    static bool DriftFireOnce(List<CardDef> pool, RuleCore.GatedTraitSnapshot s, int seed)
    {
        var ctx = Ctx(pool, seed); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, s.CardId));
        UnitState chosen = null;
        if (s.CardId == "ASH70") chosen = PlaceReady(ctx, 0, 3, Body("B477_DRIFT_ASH70_ALLY", 4, 4, 20));
        else if (s.CardId == "SW22" || s.CardId == "TAU18") chosen = PlaceReady(ctx, 1, 2, Body("B477_DRIFT_STRIKE_ENEMY", 2, 5, 20));
        if (carrier == null) return false;
        bool fired = RuleCore.FireTriggerAtForTest(ctx, carrier, s.KeywordChannel, 0, 2, chosen); RuleCore.PumpActionQueues(ctx);
        return fired;
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        var snaps = RuleCore.StructuredGatedTraitSnapshotsForTest();
        int k = 0;
        foreach (var s in snaps)
        {
            k++;
            var tc = CardAbilitiesTruth.Find(s.CardId);
            string what = "";
            if (tc != null && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0] != null)
            {
                var ab = tc.abilities[0]; var lg = ab.logic != null && ab.logic.Length == 1 ? ab.logic[0] : null;
                switch (s.CardId)
                {
                    case "AM19": ab.boardCriteria.triggerIf = 2; what = "boardCriteria.triggerIf 1->2"; break;                       // 闸字段（board）
                    case "ASH70": ab.targetCriteria.maxTargets = 2; what = "targetCriteria.maxTargets 1->2"; break;                  // 闸字段（target）
                    case "DA21": ab.boardCriteria.playerTurn = 20; what = "boardCriteria.playerTurn 10->20"; break;                  // 闸字段（board playerTurn）
                    case "GOF7": if (lg != null && lg.buff != null) lg.buff.trait = 460; what = "buff.trait 40->460"; break;          // 载荷
                    case "GOF89": if (lg != null) lg.playersAffected = 0; what = "logic.playersAffected 10->0"; break;                // 载荷/语义
                    case "GSC20": ab.abilityContext = 0; what = "abilityContext 40->0"; break;                                       // 闸字段（context）
                    case "SAU15": ab.trigger = 10; what = "ability.trigger 0->10"; break;                                             // 通道
                    case "SW22": ab.targetCriteria.excludeCondition = 0; what = "targetCriteria.excludeCondition 1->0"; break;       // 闸字段（cond取反）
                    case "TAU18": ab.targetCriteria.conditionsFilter = 0; what = "targetCriteria.conditionsFilter 220->0"; break;     // 闸字段（cond）
                    case "TAU72": if (lg != null && lg.buff != null) lg.buff.untilEndOfTurn = 1; what = "buff.untilEndOfTurn 0->1"; break; // 时长
                }
            }
            ResetCounters();
            var card = Get(pool, s.CardId);
            bool owns = RuleCore.StructuredGatedTraitOwnsChannelForTest(card, s.KeywordChannel);
            bool handles = false; bool fired = false;
            try
            {
                var ctx = Ctx(pool, 5700 + k); var carrier = PlaceReady(ctx, 0, 2, card);
                UnitState chosen = null;
                if (s.CardId == "ASH70") chosen = PlaceReady(ctx, 0, 3, Body("B477_DRIFT_ASH70_ALLY", 4, 4, 20));
                else if (s.CardId == "SW22" || s.CardId == "TAU18") chosen = PlaceReady(ctx, 1, 2, Body("B477_DRIFT_STRIKE_ENEMY", 2, 5, 20));
                handles = carrier != null && RuleCore.StructuredGatedTraitHandlesKeywordForTest(ctx, carrier, s.KeywordChannel, chosen);
                fired = carrier != null && RuleCore.FireTriggerAtForTest(ctx, carrier, s.KeywordChannel, 0, 2, chosen); RuleCore.PumpActionQueues(ctx);
            }
            catch (Exception e) { what += " [entry threw " + e.GetType().Name + "]"; }
            Ok(!owns && !handles && GtExec == 0, "DRIFT." + s.CardId + ".mutate[" + what + "].notOwned.notHandled.GtExec0.oldPath", "owns=" + owns + " handles=" + handles + " fired=" + fired + " " + Counters());
            CardAbilitiesTruth.InstallFromJson(original);
        }
        bool allBack = true; var detail = new System.Text.StringBuilder();
        foreach (var s in snaps) { var c = Get(pool, s.CardId); bool o = RuleCore.StructuredGatedTraitOwnsChannelForTest(c, s.KeywordChannel); allBack &= o; if (!o) detail.Append(s.CardId + " "); }
        Ok(allBack, "DRIFT.restored.all10RowsOwnedAgain", detail.ToString());
        // 还原后真实入口重新走到本 owner（TAU18 正例）
        ResetCounters();
        var s18 = Snap("TAU18"); bool firedBack = DriftFireOnce(pool, s18, 5799);
        Ok(firedBack && GtExec == 1 && GtRej == 0 && GtApplied == 1 && OthersZero(), "DRIFT.restored.TAU18.realEntry.handledAgain", "fired=" + firedBack + " " + Counters());
    }
}
