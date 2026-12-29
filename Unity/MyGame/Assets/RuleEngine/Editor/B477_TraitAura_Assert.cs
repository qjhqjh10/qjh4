// B477_TraitAura_Assert.cs — 会话 477 · B04 W2 同 owner 续波 W7「WhileInPlay(20)/WhileInPlayVariable(240) 常驻纯 trait 光环 7 行」Editor 断言
//
// 覆盖 Core/StructuredAbility_TraitBuff.cs `_structuredTraitAuraRows` **7 行 / 7 卡**：
//   BL18 Bringer of Decay(240 enemy all incl hero · Vulnerable 1) · DA27 Ravenwing Talonmaster(240 friendly Vehicles incl self · Flank) ·
//   SW25 Wolf Guard Battle Leader(240 adjacent friendly incl hero · Pack, SO doNotStack=1) · UM106 Ferren Areios(240 friendly minions incl self · oathTripleActivation) ·
//   SAU67 Damaged Plasmacyte(240 adjacent friendly incl hero · Regeneration 2) · UM107 Whirlwind(240 other friendly incl hero · Sentry 2) ·
//   UM93 Vico Therbeus(20 friendly minions incl self · oathInAllTurns)
// 真实入口：每行把真池 CardDef 经 `ctx.NewInstance → Hand.Add → RuleCore.PlayCard(ctx,0,idx,slot) → PumpActionQueues` 正常打出（扣费/落格/Auras.Recompose/ActionScope.Refresh 全是生产路径）；
//   后续棋盘变化走真实 `PlayCard`（新友军/新载具插入）/ `Auras.RefreshInPlayNumericAndKeywords`（= ActionScope.Dispose 的动作边界重挂口）/ `Auras.Recompose` /
//   `RuleCore.HurtForTest`（真实伤害→CleanupDeaths→离场）/ `BoardSlots.RemoveAt`（真实离场补位口）/ `UnitState.ApplyJam + Refresh`（= ResolveJamUnit ⑥ 的窄口；来源被沉默）。
// 读点/投影：Keywords（Has/KwValue 唯一数值账）· TraitEffects（记录：Extrinsic/StructuredAuraKey/BuffType/TraitValue/TimingBits/Source）· OathActivationCap/OathAllTurns 真读点 ·
//   EffectsToShow.Of（效果投影；三 oath 词按原版 GetCardEffectsToShow 排除）· DamageAfterReduction（Vulnerable 1 真加伤）· FieldAttack（Pack 真读取）· 旧 Oath*Granted 布尔必须为 false（旧 Aura 誓约层未双跑）· 旧 AuraKeywords 必须为空（旧正文光环层未双跑）。
// 本代理只跑 Roslyn typecheck（运行时 0 / 编辑器 0）与 Python 静态自检；**未运行 Unity / Editor / Player / 原版**。首跑 pass 数为静态推算，以主对话 Unity batchmode 日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B477_TraitAura_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using System.Linq;
using RuleEngine;
using UnityEngine;

public static class B477_TraitAura_Assert
{
    const string Tag = "[B477TRA]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Mat
    {
        public string Id, Name, Key;
        public int Trig, Ca, TraitNum, TVal, Ta, Friendly, Enemy, Hero, Minions, Self, KwFilter, Ext, ExtVar, Dns;
        public int Add { get { return RuleCore.StructuredTraitBuffInternalValueForTest(TVal); } }
    }

    // id, name, trigger, ca, traitNum, traitValue, ta, friendly, enemy, hero, minions, self, keywordFilter, SO.extrinsic, SO.extrinsicVariable, SO.doNotStack, canonical key
    static readonly string[][] RawMatrix =
    {
        new[] { "BL18",  "Bringer of Decay",          "240", "30", "480",  "1", "10",  "0", "1", "1", "1", "0", "0",  "1", "0", "0", "vulnerable" },
        new[] { "DA27",  "Ravenwing Talonmaster",     "240", "30", "460",  "0", "10",  "1", "0", "0", "1", "1", "10", "0", "1", "0", "flank" },
        new[] { "SW25",  "Wolf Guard Battle Leader",  "240", "30", "610",  "0", "100", "1", "0", "1", "1", "0", "0",  "0", "1", "1", "pack" },
        new[] { "UM106", "Ferren Areios",             "240", "30", "1278", "0", "10",  "1", "0", "0", "1", "1", "0",  "0", "1", "0", "oathtripleactivation" },
        new[] { "SAU67", "Damaged Plasmacyte",        "240", "30", "1030", "2", "100", "1", "0", "1", "1", "0", "0",  "0", "0", "0", "regeneration" },
        new[] { "UM107", "Whirlwind",                 "240", "30", "1280", "2", "10",  "1", "0", "1", "1", "0", "0",  "0", "0", "0", "sentry" },
        new[] { "UM93",  "Vico Therbeus",             "20",  "30", "1276", "0", "10",  "1", "0", "0", "1", "1", "0",  "0", "0", "0", "oathinallturns" },
    };
    static Mat[] _rows;
    static Mat[] Rows
    {
        get
        {
            if (_rows != null) return _rows;
            var list = new List<Mat>();
            foreach (var r in RawMatrix)
                list.Add(new Mat
                {
                    Id = r[0], Name = r[1], Trig = int.Parse(r[2]), Ca = int.Parse(r[3]), TraitNum = int.Parse(r[4]), TVal = int.Parse(r[5]), Ta = int.Parse(r[6]),
                    Friendly = int.Parse(r[7]), Enemy = int.Parse(r[8]), Hero = int.Parse(r[9]), Minions = int.Parse(r[10]), Self = int.Parse(r[11]),
                    KwFilter = int.Parse(r[12]), Ext = int.Parse(r[13]), ExtVar = int.Parse(r[14]), Dns = int.Parse(r[15]), Key = r[16],
                });
            _rows = list.ToArray();
            return _rows;
        }
    }
    static readonly string[] AllKeywords = { "rally", "strike", "slay", "codex", "cruelty", "stimulation", "uprising", "mob", "teleport", "artifice", "regiment", "backlash", "whileinplay", "whileinplayvariable", "duty", "ambush", "companion", "vanguard", "pack" };
    static readonly int[] AllTriggers = { 0, 20, 40, 60, 80, 120, 145, 190, 195, 240, 300, 301, 410, 500, 560, 580, 600, 605, 680, 690, 710, 720 };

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
    static CardDef KeywordBody(string id, int keywordId, int atk, int rng, int hp)
    {
        var c = Body(id, atk, rng, hp);
        c.AttachKeywordId(keywordId);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B477TA_HERO0", "Hero0", "hero", "", null, "Test", 0, 3, 30, 3) };
        var d1 = new List<CardDef> { new CardDef("B477TA_HERO1", "Hero1", "hero", "", null, "Test", 0, 3, 30, 3) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 10; ctx.Players[p].MaxEnergy = 10;
            for (int i = 0; i < 6; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B477TA_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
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
    /// <summary>真出手：实例进手 → RuleCore.PlayCard（内部 BeginAction: 扣费/落格/Auras.Recompose/Dispose Refresh）→ PumpActionQueues。返回落格单位引用。</summary>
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
    static bool OnBoard(PlayerState ps, UnitState u)
    {
        if (ps == null || u == null) return false;
        for (int s = 0; s < BoardSpec.Size; s++) if (ReferenceEquals(ps.Board[s], u)) return true;
        return false;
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
    }
    static int TraitExec { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }
    static bool OthersZero() { return ScbExec == 0 && TimedExec == 0 && CostExec == 0 && DhExec == 0 && W3Exec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0; }
    static bool OnlyTrait(int n) { return TraitExec == n && OthersZero(); }
    static string Counters() { return "trait=" + TraitExec + " timed=" + TimedExec + " scbW1=" + ScbExec + " cost=" + CostExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " draw=" + DrawExec + " tg=" + TgExec; }

    static int Raw(UnitState u, string kw) { int v; return u != null && u.Keywords.TryGetValue(kw, out v) ? v : 0; }
    static Dictionary<string, int> KwMap(UnitState u)
    {
        var d = new Dictionary<string, int>(StringComparer.Ordinal);
        if (u == null) return d;
        foreach (var kv in u.Keywords) d[kv.Key] = kv.Value;
        return d;
    }
    static bool KwEq(Dictionary<string, int> a, Dictionary<string, int> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        foreach (var kv in a) { int v; if (!b.TryGetValue(kv.Key, out v) || v != kv.Value) return false; }
        return true;
    }
    static int W7RecN(UnitState u, string kw)
    {
        if (u == null) return 0;
        int n = 0; var recs = u.TraitEffects;
        for (int i = 0; i < recs.Count; i++) { var r = recs[i]; if (r != null && r.Trait == kw && !string.IsNullOrEmpty(r.StructuredAuraKey)) n++; }
        return n;
    }
    static UnitState.TraitEffectRecord W7Rec(UnitState u, string kw)
    {
        if (u == null) return null; var recs = u.TraitEffects;
        for (int i = recs.Count - 1; i >= 0; i--) { var r = recs[i]; if (r != null && r.Trait == kw && !string.IsNullOrEmpty(r.StructuredAuraKey)) return r; }
        return null;
    }
    static bool RecShape(UnitState.TraitEffectRecord r, string cardId, string kw, int val, string srcName)
    {
        return r != null && r.Trait == kw && r.TraitValue == val && r.BuffType == UnitState.BuffTypeAddTrait && r.Extrinsic && r.TimingBits == 0 && !r.Permanent
            && r.StructuredW2 && r.Source == srcName && !string.IsNullOrEmpty(r.StructuredAuraKey) && r.StructuredAuraKey.StartsWith("B477|" + cardId + "|", StringComparison.Ordinal)
            && r.StructuredAuraKey.EndsWith("|" + kw + "|" + val, StringComparison.Ordinal);
    }
    static bool IsW7Record(UnitState u, string kw, int val, string cardId, string srcName)
    {
        return u != null && W7RecN(u, kw) == 1 && RecShape(W7Rec(u, kw), cardId, kw, val, srcName) && u.TraitEffectValue(kw) == val;
    }
    static string RecDetail(UnitState u, string kw)
    {
        if (u == null) return "[null]";
        var r = W7Rec(u, kw);
        return "raw=" + Raw(u, kw) + " w7recN=" + W7RecN(u, kw) + " traitEffectValue=" + u.TraitEffectValue(kw)
            + (r == null ? " rec=null" : " rec{tv=" + r.TraitValue + " ext=" + r.Extrinsic + " bits=" + r.TimingBits + " bt=" + r.BuffType + " perm=" + r.Permanent + " sw2=" + r.StructuredW2 + " src=" + r.Source + " key=" + r.StructuredAuraKey + "}");
    }
    static int ProjCount(UnitState u, string kw, int val, BattleContext ctx)
    {
        if (u == null) return -1;
        var rows = EffectsToShow.Of(u, true, ctx);
        int n = 0;
        for (int i = 0; i < rows.Count; i++) { var r = rows[i]; if (r.Family == ShownFamily.Trait && r.Trait == kw && r.TraitValue == val && !r.Timed) n++; }
        return n;
    }

    sealed class Snap
    {
        public string Role; public UnitState U; public int Atk, Rng, Arm, Hp, Max, Rec; public Dictionary<string, int> Kw;
    }
    static Snap Take(string role, UnitState u, string kw)
    {
        if (u == null) return null;
        return new Snap { Role = role, U = u, Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth, Kw = KwMap(u), Rec = u.TraitEffectValue(kw) };
    }
    static bool StatsSame(Snap s, UnitState u)
    {
        return s != null && u != null && u.Attack == s.Atk && u.RangedAttack == s.Rng && u.Armor == s.Arm && u.Health == s.Hp && u.MaxHealth == s.Max;
    }
    /// <summary>命中期望：stats 全等；Keywords 只有 kw 比基线多 add（允许卡面已有基底）；TraitEffectValue(kw) 基线 + add。</summary>
    static bool SameAfter(Snap s, UnitState u, string kw, int add)
    {
        if (s == null || u == null || !ReferenceEquals(s.U, u) || !StatsSame(s, u)) return false;
        var exp = new Dictionary<string, int>(s.Kw, StringComparer.Ordinal);
        int cur; exp.TryGetValue(kw, out cur); exp[kw] = cur + add;
        return KwEq(exp, KwMap(u)) && u.TraitEffectValue(kw) == s.Rec + add;
    }
    /// <summary>未命中/已撤销期望：stats、Keywords 全字典、TraitEffectValue 回基线，且没有 W7 记录。</summary>
    static bool BaselineRestored(Snap s, UnitState u, string kw)
    {
        if (s == null || u == null || !ReferenceEquals(s.U, u) || !StatsSame(s, u)) return false;
        return KwEq(s.Kw, KwMap(u)) && u.TraitEffectValue(kw) == s.Rec && W7RecN(u, kw) == 0;
    }
    static bool FreshGain(UnitState u, int atk, int rng, int hp, string kw, int add)
    {
        return u != null && u.Attack == atk && u.RangedAttack == rng && u.Armor == 0 && u.Health == hp && u.MaxHealth == hp && Raw(u, kw) == add && u.TraitEffectValue(kw) == add && W7RecN(u, kw) == 1;
    }
    static bool FreshClean(UnitState u, int atk, int rng, int hp, string kw)
    {
        return u != null && u.Attack == atk && u.RangedAttack == rng && u.Armor == 0 && u.Health == hp && u.MaxHealth == hp && Raw(u, kw) == 0 && u.TraitEffectValue(kw) == 0 && W7RecN(u, kw) == 0;
    }
    static string SnapDetail(Snap s, UnitState u, string kw)
    {
        if (u == null) return (s != null ? s.Role : "?") + "=[null]";
        return (s != null ? s.Role : "?") + ": stats=" + u.Attack + "/" + u.RangedAttack + "/" + u.Armor + "/" + u.Health + "/" + u.MaxHealth
            + (s != null ? "(base " + s.Atk + "/" + s.Rng + "/" + s.Arm + "/" + s.Hp + "/" + s.Max + " rec" + s.Rec + ")" : "") + " " + RecDetail(u, kw);
    }

    // ==================================================================
    //  入口
    // ==================================================================
    public static void Run()
    {
        Pass = 0; Fail = 0; Gap = 0; Covered.Clear(); _rows = null;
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

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { PosBL18(pool); }, "POS_BL18");
            Try(delegate { PosDA27(pool); }, "POS_DA27");
            Try(delegate { PosSW25(pool); }, "POS_SW25");
            Try(delegate { PosUM106(pool); }, "POS_UM106");
            Try(delegate { PosSAU67(pool); }, "POS_SAU67");
            Try(delegate { PosUM107(pool); }, "POS_UM107");
            Try(delegate { PosUM93(pool); }, "POS_UM93");
            Try(delegate { BoundaryMultiSourceVulnerable(pool); }, "EDGE_MULTI_VULN");
            Try(delegate { BoundarySw25DoNotStackTwoSourcesAndJam(pool); }, "EDGE_SW25_DNS_JAM");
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
            foreach (var r in Rows) if (!Covered.Contains(r.Id)) { missing++; Debug.LogError(Tag + " GAP " + r.Id + " | 真实入口正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }

    // ==================================================================
    //  DATA：表长/ids/truth/owner 单通道/旧主不相交（只查不执行）
    // ==================================================================
    static bool W2OwnsAny(CardDef c)
    {
        if (c == null) return false;
        bool owned = RuleCore.StructuredTraitBuffOwnsTacticForTest(c);
        foreach (var k in AllKeywords) owned |= RuleCore.StructuredTraitBuffOwnsKeywordForTest(c, k);
        foreach (var n in AllTriggers) owned |= RuleCore.StructuredTraitBuffOwnsTriggerForTest(c, n);
        return owned;
    }
    static bool W7Owns(CardDef c) { return c != null && RuleCore.StructuredTraitBuffOwnsAuraForTest(c); }

    static void SectionData(List<CardDef> pool)
    {
        Ok(RuleCore.StructuredTraitBuffCountForTest == 41, "data.w2CountUnchanged.41", "runtime=" + RuleCore.StructuredTraitBuffCountForTest);
        var ids = RuleCore.StructuredTraitAuraIdsForTest();
        bool same = RuleCore.StructuredTraitAuraCountForTest == 7 && ids != null && ids.Length == 7 && ids.Distinct().Count() == 7;
        if (same) foreach (var r in Rows) same &= ids.Contains(r.Id);
        Ok(same, "data.w7.count7.idsMatchMatrix.unique", "runtimeCount=" + RuleCore.StructuredTraitAuraCountForTest + " ids=" + (ids == null ? "null" : string.Join(",", ids)));
        var w2ids = RuleCore.StructuredTraitBuffIdsForTest();
        bool disj = w2ids != null && w2ids.Length == 41;
        if (disj) foreach (var id in w2ids) { var c = Get(pool, id); if (c == null || W7Owns(c)) disj = false; }
        if (disj) foreach (var id in ids) disj &= !w2ids.Contains(id);
        Ok(disj, "data.w2Ids.notOwnedByW7.disjoint", "checkedW2=" + (w2ids == null ? -1 : w2ids.Length));

        foreach (var r in Rows)
        {
            var card = Get(pool, r.Id);
            var t = CardAbilitiesTruth.Find(r.Id);
            bool truthOk = false; string got = "missing";
            if (card != null && t != null && t.abilities != null && t.abilities.Length == 1 && t.abilities[0] != null && t.abilities[0].logic != null && t.abilities[0].logic.Length == 1)
            {
                var a = t.abilities[0]; var lg = a.logic[0]; var b = lg != null ? lg.buff : null; var tc = lg != null ? lg.targetCriteria : null;
                if (b != null && tc != null)
                {
                    truthOk = a.trigger == r.Trig && a.triggerValue == 0 && a.priority == 0 && a.abilityContext == 0 && a.randomAbilityChoice == 0
                              && lg.chosenAbility == r.Ca && lg.playersAffected == 0 && lg.furtherMultiplier == 0 && lg.chanceOfHappening == 0 && lg.checkIfCasterInPlay == 0
                              && b.buffType == 3 && b.trait == r.TraitNum && b.traitValue == r.TVal
                              && b.untilEndOfTurn == 0 && b.untilPlayerTurnStart == 0 && b.untilEnemyTurnStart == 0 && b.untilFollowingPlayerTurnStart == 0 && b.untilNextAttack == 0
                              && b.extrinsic == r.Ext && b.extrinsicVariable == r.ExtVar && b.doNotStack == r.Dns
                              && b.markOfChaosType == 0 && b.daemonHostType == 0 && b.mutationType == 0 && b.newRace == 0 && b.permanentBuff == 0 && b.triggerEnchantAnim == 0
                              && b.meleeAttackChange == 0 && b.rangeAttackChange == 0 && b.armourChange == 0 && b.healthChange == 0 && b.costChange == 0 && b.randomValueChange == 0
                              && b.meleeAttackValueOptions == 0 && b.rangeAttackValueOptions == 0 && b.armourValueOptions == 0 && b.healthValueOptions == 0 && b.costValueOptions == 0
                              && string.IsNullOrEmpty(b.effectName) && string.IsNullOrEmpty(b.effectText) && (b.enchantment == null || (b.enchantment.m_FileID == 0 && b.enchantment.m_PathID == 0))
                              && tc.targetsAffected == r.Ta && tc.friendlyUnits == r.Friendly && tc.enemyUnits == r.Enemy && tc.includeHero == r.Hero && tc.includeMinions == r.Minions
                              && tc.includeSelf == r.Self && tc.keywordFilter == r.KwFilter && tc.traitsFilter == 0 && tc.excludeTrait == 0 && tc.conditionsFilter == 0 && tc.excludeCondition == 0
                              && tc.maxTargets == 0 && tc.targetSelectMethod == 0
                              && (tc.filterSpecificCards == null || tc.filterSpecificCards.Length == 0) && (tc.excludeEnchantments == null || tc.excludeEnchantments.Length == 0);
                    got = "trig=" + a.trigger + " ca=" + lg.chosenAbility + " pa=" + lg.playersAffected + " fm=" + lg.furtherMultiplier + " type=" + b.buffType + " trait/tv=" + b.trait + "/" + b.traitValue
                          + " soExt=" + b.extrinsic + "/" + b.extrinsicVariable + "/" + b.doNotStack + " ta=" + tc.targetsAffected + " fr/en/hero/min/self/kw/tr/exT/maxT=" + tc.friendlyUnits + "/" + tc.enemyUnits + "/" + tc.includeHero + "/" + tc.includeMinions + "/" + tc.includeSelf + "/" + tc.keywordFilter + "/" + tc.traitsFilter + "/" + tc.excludeTrait + "/" + tc.maxTargets;
                }
            }
            Ok(card != null && truthOk && RuleCore.StructuredTraitAuraKeyForTest(r.TraitNum) == r.Key && r.Add >= 1, "data.truth." + r.Id + ".key." + r.Key, got + " key=" + RuleCore.StructuredTraitAuraKeyForTest(r.TraitNum) + " add=" + r.Add);
            Ok(W7Owns(card) && !W2OwnsAny(card), "data.owner." + r.Id + ".w7Only.notW2", "w7=" + W7Owns(card) + " w2Any=" + W2OwnsAny(card));
        }
        Ok(OnlyTrait(0), "data.ownershipChecks.didNotExecute", Counters());
    }

    // ==================================================================
    //  ① BL18 Bringer of Decay：trigger240 extrinsic · 敌方全体含督军 · Vulnerable 1（数值词）
    // ==================================================================
    static void PosBL18(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "BL18"); var ctx = Ctx(pool, 1501); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var ally = PlaceReady(ctx, 0, 5, Body("B477_BL18_ALLY", 3, 2, 20));
        var ea = PlaceReady(ctx, 1, 3, Body("B477_BL18_EA", 2, 5, 20));
        var eb = PlaceReady(ctx, 1, 5, Body("B477_BL18_EB", 4, 3, 20));
        if (card == null || ally == null || ea == null || eb == null) { Ok(false, "BL18.fixture", "missing card/body"); Covered.Add("BL18"); return; }
        var sAlly = Take("ownAlly", ally, "vulnerable"); var sEa = Take("enemyA", ea, "vulnerable"); var sEb = Take("enemyB", eb, "vulnerable");
        var sW0 = Take("ownWarlord", ps.Warlord, "vulnerable"); var sW1 = Take("enemyWarlord", os.Warlord, "vulnerable");
        int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
        bool placed = src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 5 && !ps.Hand.Any(x => x != null && x.Card != null && x.Card.Id == "BL18");
        string sn = src != null ? src.Name : "?";
        bool recOk = IsW7Record(ea, "vulnerable", 1, "BL18", sn) && IsW7Record(eb, "vulnerable", 1, "BL18", sn) && IsW7Record(os.Warlord, "vulnerable", 1, "BL18", sn);
        bool obsOk = SameAfter(sEa, ea, "vulnerable", 1) && SameAfter(sEb, eb, "vulnerable", 1) && SameAfter(sW1, os.Warlord, "vulnerable", 1);
        bool nonOk = BaselineRestored(sAlly, ally, "vulnerable") && BaselineRestored(sW0, ps.Warlord, "vulnerable") && src != null && Raw(src, "vulnerable") == 0 && W7RecN(src, "vulnerable") == 0;
        Ok(placed && OnlyTrait(3) && recOk && obsOk && nonOk, "BL18.realPlay.trigger240.enemiesAllInclHero.vulnerable1.extrinsic.singleOwner",
            "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || " + SnapDetail(sEa, ea, "vulnerable") + " | " + SnapDetail(sEb, eb, "vulnerable") + " | " + SnapDetail(sW1, os.Warlord, "vulnerable") + " | ally " + RecDetail(ally, "vulnerable") + " | ownW " + RecDetail(ps.Warlord, "vulnerable"));
        Ok(ProjCount(ea, "vulnerable", 1, ctx) == 1 && RuleCore.DamageAfterReduction(ea, 3) == 4, "BL18.projection.vulnerable1.shownAndIncreasesDamage3to4",
            "proj=" + ProjCount(ea, "vulnerable", 1, ctx) + " dmg3->" + RuleCore.DamageAfterReduction(ea, 3) + " " + RecDetail(ea, "vulnerable"));
        Covered.Add("BL18");

        // WhileInPlayVariable：新进场的敌人被重算纳入（动作边界窄口 Refresh 两次 + 全量 Recompose 幂等，不重复计数/加值）
        var ec = PlaceReady(ctx, 1, 6, Body("B477_BL18_EC", 3, 3, 20));
        var sEc = ec != null ? Take("enemyNewC", ec, "vulnerable") : null;
        Auras.RefreshInPlayNumericAndKeywords(ctx);
        bool newHit = ec != null && SameAfter(sEc, ec, "vulnerable", 1) && IsW7Record(ec, "vulnerable", 1, "BL18", sn);
        bool stable = Raw(ea, "vulnerable") == 1 && Raw(eb, "vulnerable") == 1 && Raw(os.Warlord, "vulnerable") == 1 && W7RecN(ea, "vulnerable") == 1 && W7RecN(ec, "vulnerable") == 1;
        int c1 = TraitExec;
        Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.Recompose(ctx); int c2 = TraitExec;
        Ok(newHit && stable && c1 == 4 && c2 == 4 && OnlyTrait(4), "BL18.whileInPlayVariable.newEnemyAcquired.refreshTwiceRecomposeIdempotent",
            "newHit=" + newHit + " c1=" + c1 + " c2=" + c2 + " " + Counters() + " || " + SnapDetail(sEc, ec, "vulnerable"));

        // 来源离场（真实伤害→CleanupDeaths→Auras.Recompose）：全部敌方撤销，旁观友军/己方督军不受影响，计数不增
        RuleCore.HurtForTest(ctx, src, 99, "B477.BL18.LEAVE"); RuleCore.PumpActionQueues(ctx);
        bool gone = !OnBoard(ps, src);
        bool revoked = BaselineRestored(sEa, ea, "vulnerable") && BaselineRestored(sEb, eb, "vulnerable") && BaselineRestored(sW1, os.Warlord, "vulnerable") && BaselineRestored(sEc, ec, "vulnerable");
        bool others = BaselineRestored(sAlly, ally, "vulnerable") && BaselineRestored(sW0, ps.Warlord, "vulnerable");
        Ok(gone && revoked && others && TraitExec == 4 && ProjCount(ea, "vulnerable", 1, ctx) == 0, "BL18.sourceDeath.allEnemiesRevoked.bystandersUntouched",
            "gone=" + gone + " revoked=" + revoked + " others=" + others + " " + Counters() + " || " + SnapDetail(sEa, ea, "vulnerable") + " | " + SnapDetail(sW1, os.Warlord, "vulnerable") + " | " + SnapDetail(sEc, ec, "vulnerable"));
    }

    // ==================================================================
    //  ② DA27 Ravenwing Talonmaster：trigger240 extrinsicVariable · 己方随从+自身中 Vehicle(keywordFilter=10) · Flank
    // ==================================================================
    static void PosDA27(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "DA27"); var ctx = Ctx(pool, 1502); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var vehA = PlaceReady(ctx, 0, 3, KeywordBody("B477_DA27_VEHA", 10, 2, 2, 20));
        var vehB = PlaceReady(ctx, 0, 2, KeywordBody("B477_DA27_VEHB", 10, 3, 1, 20));
        var infA = PlaceReady(ctx, 0, 1, Body("B477_DA27_INFA", 3, 3, 20));
        var enemyVeh = PlaceReady(ctx, 1, 3, KeywordBody("B477_DA27_EVEH", 10, 2, 2, 20));
        var enemyInf = PlaceReady(ctx, 1, 5, Body("B477_DA27_EINF", 2, 2, 20));
        if (card == null || vehA == null || vehB == null || infA == null || enemyVeh == null || enemyInf == null) { Ok(false, "DA27.fixture", "missing card/body"); Covered.Add("DA27"); return; }
        var sVehA = Take("vehA", vehA, "flank"); var sVehB = Take("vehB", vehB, "flank"); var sInf = Take("infA", infA, "flank"); var sW0 = Take("ownWarlord", ps.Warlord, "flank");
        var sEVeh = Take("enemyVeh", enemyVeh, "flank"); var sEInf = Take("enemyInf", enemyInf, "flank"); var sW1 = Take("enemyWarlord", os.Warlord, "flank");
        int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
        bool placed = src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 5 && ReferenceEquals(vehA, ps.Board[2]) && ReferenceEquals(vehB, ps.Board[1]);
        string sn = src != null ? src.Name : "?";
        bool recOk = IsW7Record(vehA, "flank", 1, "DA27", sn) && IsW7Record(vehB, "flank", 1, "DA27", sn) && IsW7Record(src, "flank", 1, "DA27", sn);
        bool obsOk = SameAfter(sVehA, vehA, "flank", 1) && SameAfter(sVehB, vehB, "flank", 1);
        bool selfOk = src != null && src.Attack == 3 && src.RangedAttack == 5 && src.Armor == 0 && src.Health == 5 && src.MaxHealth == 5 && Raw(src, "flank") == 1 && src.HasCurrentTrait("flank");
        bool nonOk = BaselineRestored(sInf, infA, "flank") && BaselineRestored(sW0, ps.Warlord, "flank") && BaselineRestored(sEVeh, enemyVeh, "flank") && BaselineRestored(sEInf, enemyInf, "flank") && BaselineRestored(sW1, os.Warlord, "flank");
        Ok(placed && OnlyTrait(3) && recOk && obsOk && selfOk && nonOk, "DA27.realPlay.trigger240.friendlyVehiclesInclSelf.flank.extrinsicVariable.singleOwner",
            "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || mate2=" + SnapDetail(sVehA, vehA, "flank") + " | src " + RecDetail(src, "flank") + " | infA " + RecDetail(infA, "flank") + " | ownW " + RecDetail(ps.Warlord, "flank") + " | eVeh " + RecDetail(enemyVeh, "flank"));
        Ok(ProjCount(vehA, "flank", 1, ctx) == 1 && ProjCount(src, "flank", 1, ctx) == 1, "DA27.projection.flank.shownOnVehicleTargets",
            "vehA proj=" + ProjCount(vehA, "flank", 1, ctx) + " src proj=" + ProjCount(src, "flank", 1, ctx));
        Covered.Add("DA27");   // 真实入口正例已走完（PlayReal 真扣费/落格/Auras.Recompose）；GAP 账本只认这里，不能只在上方夹具失败早退支登记

        // WhileInPlayVariable：后打出的友方 Vehicle 被真 PlayCard 纳入；随后打出的非 Vehicle 不纳入；重复重挂幂等
        var vehCDef = KeywordBody("B477_DA27_VEHC", 10, 2, 2, 20);
        int codeC, landC; var vehC = PlayReal(ctx, 0, vehCDef, 5, out codeC, out landC);
        bool vehCHit = codeC == RuleCodes.OK && landC == 5 && IsW7Record(vehC, "flank", 1, "DA27", sn) && FreshGain(vehC, 2, 2, 20, "flank", 1);
        var infNewDef = Body("B477_DA27_INFNEW", 4, 4, 20);
        int codeI, landI; var infNew = PlayReal(ctx, 0, infNewDef, 6, out codeI, out landI);
        bool infNotHit = codeI == RuleCodes.OK && landI == 6 && FreshClean(infNew, 4, 4, 20, "flank");
        int dynCount = TraitExec;
        Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.Recompose(ctx); int dynCount2 = TraitExec;
        bool stable = Raw(vehA, "flank") == 1 && W7RecN(vehA, "flank") == 1 && Raw(vehB, "flank") == 1 && Raw(src, "flank") == 1 && Raw(vehC, "flank") == 1;
        Ok(vehCHit && infNotHit && dynCount == 4 && dynCount2 == 4 && stable && OnlyTrait(4), "DA27.whileInPlayVariable.newFriendlyVehicleAcquired.nonVehicleIgnored.repeatIdempotent",
            "vehC(code=" + codeC + " land=" + landC + ") " + RecDetail(vehC, "flank") + " | infNew(code=" + codeI + " land=" + landI + ") " + RecDetail(infNew, "flank") + " dyn=" + dynCount + "/" + dynCount2 + " " + Counters());

        // 来源离场：自身+两辆友方载具+后进载具的 Flank 全撤；非载具/督军/敌方自始不受影响
        RuleCore.HurtForTest(ctx, src, 99, "B477.DA27.LEAVE"); RuleCore.PumpActionQueues(ctx);
        bool gone = !OnBoard(ps, src);
        bool revoked = BaselineRestored(sVehA, vehA, "flank") && BaselineRestored(sVehB, vehB, "flank") && FreshClean(vehC, 2, 2, 20, "flank");
        bool untouched = BaselineRestored(sInf, infA, "flank") && BaselineRestored(sW0, ps.Warlord, "flank") && FreshClean(infNew, 4, 4, 20, "flank")
                         && BaselineRestored(sEVeh, enemyVeh, "flank") && BaselineRestored(sEInf, enemyInf, "flank") && BaselineRestored(sW1, os.Warlord, "flank");
        Ok(gone && revoked && untouched && TraitExec == 4, "DA27.sourceDeath.allVehiclesLoseFlank.ownerCountUnchanged",
            "gone=" + gone + " revoked=" + revoked + " untouched=" + untouched + " " + Counters() + " || " + SnapDetail(sVehA, vehA, "flank") + " | vehC " + RecDetail(vehC, "flank"));
    }

    // ==================================================================
    //  ③ SW25 Wolf Guard Battle Leader：trigger240 extrinsicVariable + SO doNotStack=1 · ta100 相邻的己方含督军 · Pack
    // ==================================================================
    static void PosSW25(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "SW25"); var ctx = Ctx(pool, 1503); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var mate = PlaceReady(ctx, 0, 3, Body("B477_SW25_MATE", 3, 4, 20));
        var other = PlaceReady(ctx, 0, 5, Body("B477_SW25_OTHER", 2, 2, 20));
        if (card == null || mate == null || other == null) { Ok(false, "SW25.fixture", "missing card/body"); Covered.Add("SW25"); return; }
        var sMate = Take("mateAdjAfterInsert", mate, "pack"); var sOther = Take("otherRightInner", other, "pack"); var sW0 = Take("ownWarlord", ps.Warlord, "pack"); var sW1 = Take("enemyWarlord", os.Warlord, "pack");
        int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
        bool placed = src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 5 && ReferenceEquals(mate, ps.Board[2]);
        string sn = src != null ? src.Name : "?";
        bool recOk = IsW7Record(mate, "pack", 1, "SW25", sn) && IsW7Record(ps.Warlord, "pack", 1, "SW25", sn);
        bool obsOk = SameAfter(sMate, mate, "pack", 1) && SameAfter(sW0, ps.Warlord, "pack", 1);
        bool nonOk = BaselineRestored(sOther, other, "pack") && BaselineRestored(sW1, os.Warlord, "pack") && src != null && Raw(src, "pack") == 0 && W7RecN(src, "pack") == 0;
        Ok(placed && OnlyTrait(2) && recOk && obsOk && nonOk, "SW25.realPlay.trigger240.adjacentFriendlyInclHeroOnly.pack.extrinsicVariable.singleOwner",
            "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || " + SnapDetail(sMate, mate, "pack") + " | hero " + SnapDetail(sW0, ps.Warlord, "pack") + " | otherRight " + RecDetail(other, "pack") + " | src " + RecDetail(src, "pack"));
        Covered.Add("SW25");   // 真实入口正例已走完（PlayReal 真扣费/落格/Auras.Recompose）；GAP 账本只认这里，不能只在上方夹具失败早退支登记
        // Pack 真读点：RuleCore.FieldAttack 对带 Pack 的友方部队加「同方非督军单位数−自己」；其它单位不沾
        int faMate = RuleCore.FieldAttack(ctx, 0, mate, false); int frMate = RuleCore.FieldAttack(ctx, 0, mate, true); int faOther = RuleCore.FieldAttack(ctx, 0, other, false);
        Ok(ProjCount(mate, "pack", 1, ctx) == 1 && mate.Attack == 3 && faMate == 5 && frMate == 6 && faOther == other.Attack,
            "SW25.projection.pack.shownAndFieldAttackReadsPack",
            "proj=" + ProjCount(mate, "pack", 1, ctx) + " mateAtk=" + mate.Attack + " FieldAttack mate(melee/rng)=" + faMate + "/" + frMate + " other=" + faOther + "/" + other.Attack);

        // WhileInPlayVariable + 相邻（ta100）动态：真 PlayCard 把新单位插到贴督军位 → 新单位成为相邻（得 Pack），原 mate 被挤到外侧 1 号格不再相邻（失去 Pack），督军仍相邻保持 Pack
        var newDef = Body("B477_SW25_NEW", 4, 2, 20);
        int codeN, landN; var nw = PlayReal(ctx, 0, newDef, 2, out codeN, out landN);
        bool shifted = nw != null && codeN == RuleCodes.OK && landN == 2 && ReferenceEquals(mate, ps.Board[1]) && ReferenceEquals(src, ps.Board[3]);
        bool newHit = shifted && IsW7Record(nw, "pack", 1, "SW25", sn) && FreshGain(nw, 4, 2, 20, "pack", 1);
        bool mateLost = BaselineRestored(sMate, mate, "pack");
        bool heroKept = Raw(ps.Warlord, "pack") == 1 && W7RecN(ps.Warlord, "pack") == 1 && Raw(other, "pack") == 0 && Raw(src, "pack") == 0;
        int c1 = TraitExec;
        Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.Recompose(ctx); int c2 = TraitExec;
        Ok(newHit && mateLost && heroKept && c1 == 3 && c2 == 3 && OnlyTrait(3), "SW25.adjacencyShift.newNeighborGains.oldNeighborLoses.heroKeeps.repeatIdempotent",
            "nw(code=" + codeN + " land=" + landN + ") " + RecDetail(nw, "pack") + " | mate@1 " + RecDetail(mate, "pack") + " | hero " + RecDetail(ps.Warlord, "pack") + " c=" + c1 + "/" + c2 + " " + Counters());

        // 来源离场：新相邻者与督军失去 Pack；已不相邻的 mate/other 不受影响
        RuleCore.HurtForTest(ctx, src, 99, "B477.SW25.LEAVE"); RuleCore.PumpActionQueues(ctx);
        bool gone = !OnBoard(ps, src);
        bool revoked = nw != null && FreshClean(nw, 4, 2, 20, "pack") && BaselineRestored(sW0, ps.Warlord, "pack");
        bool stillClean = BaselineRestored(sMate, mate, "pack") && BaselineRestored(sOther, other, "pack") && BaselineRestored(sW1, os.Warlord, "pack");
        Ok(gone && revoked && stillClean && TraitExec == 3, "SW25.sourceDeath.remainingAdjacentLosePack.noExtraOwnerCount",
            "gone=" + gone + " revoked=" + revoked + " stillClean=" + stillClean + " " + Counters() + " | nw " + RecDetail(nw, "pack") + " | hero " + RecDetail(ps.Warlord, "pack"));
    }

    // ==================================================================
    //  ④ UM106 Ferren Areios：trigger240 extrinsicVariable · 己方随从含自身（不含督军）· oathTripleActivation
    // ==================================================================
    static void PosUM106(List<CardDef> pool)
    {
        ResetCounters();
        const string kw = "oathtripleactivation";
        var card = Get(pool, "UM106"); var ctx = Ctx(pool, 1504); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var allyA = PlaceReady(ctx, 0, 3, Body("B477_UM106_ALLYA", 2, 3, 20));
        var allyB = PlaceReady(ctx, 0, 5, Body("B477_UM106_ALLYB", 3, 2, 20));
        var enemy = PlaceReady(ctx, 1, 5, Body("B477_UM106_ENEMY", 2, 2, 20));
        if (card == null || allyA == null || allyB == null || enemy == null) { Ok(false, "UM106.fixture", "missing card/body"); Covered.Add("UM106"); return; }
        var sA = Take("allyA(minion)", allyA, kw); var sB = Take("allyB(minion)", allyB, kw); var sW0 = Take("ownWarlord(hero excluded)", ps.Warlord, kw); var sW1 = Take("enemyWarlord", os.Warlord, kw); var sE = Take("enemyMinion", enemy, kw);
        int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
        bool placed = src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 2 && ReferenceEquals(allyA, ps.Board[2]);
        string sn = src != null ? src.Name : "?";
        bool recOk = IsW7Record(allyA, kw, 1, "UM106", sn) && IsW7Record(allyB, kw, 1, "UM106", sn) && IsW7Record(src, kw, 1, "UM106", sn);
        bool obsOk = SameAfter(sA, allyA, kw, 1) && SameAfter(sB, allyB, kw, 1);
        bool selfOk = src != null && Raw(src, kw) == 1 && src.TraitEffectValue(kw) == 1 && src.HasCurrentTrait(kw) && RecShape(W7Rec(src, kw), "UM106", kw, 1, sn);
        bool nonOk = BaselineRestored(sW0, ps.Warlord, kw) && BaselineRestored(sW1, os.Warlord, kw) && BaselineRestored(sE, enemy, kw);
        Ok(placed && OnlyTrait(3) && recOk && obsOk && selfOk && nonOk, "UM106.realPlay.trigger240.friendlyMinionsInclSelfNotHero.oathTripleActivation.extrinsicVariable.singleOwner",
            "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || allyA(slot2) " + SnapDetail(sA, allyA, kw) + " | allyB(slot5) " + RecDetail(allyB, kw) + " | self " + RecDetail(src, kw) + " | ownWarlord " + RecDetail(ps.Warlord, kw) + " | enemyMinion " + RecDetail(enemy, kw));
        bool caps = RuleCore.OathActivationCap(ctx, 0, 2) == 3 && RuleCore.OathActivationCap(ctx, 0, 5) == 3 && RuleCore.OathActivationCap(ctx, 0, 3) == 3
                    && RuleCore.OathActivationCap(ctx, 0, 4) == 1 && RuleCore.OathActivationCap(ctx, 1, 4) == 1 && RuleCore.OathActivationCap(ctx, 1, 5) == 1;
        bool legacyOff = allyA != null && !allyA.OathTripleGranted && !allyB.OathTripleGranted && src != null && !src.OathTripleGranted && !ps.Warlord.OathTripleGranted && allyA.AuraKwValue(kw) == 0 && allyB.AuraKwValue(kw) == 0;
        Ok(caps && legacyOff && ProjCount(allyA, kw, 1, ctx) == 0, "UM106.readPoint.oathActivationCap3ForRecipients1ForHeroes.legacyOathBoolAndAuraKwOff.projectionExcluded",
            "caps allyA/allyB/self/warlord/enemyW/enemyMinion=" + RuleCore.OathActivationCap(ctx, 0, 2) + "/" + RuleCore.OathActivationCap(ctx, 0, 5) + "/" + RuleCore.OathActivationCap(ctx, 0, 3) + "/" + RuleCore.OathActivationCap(ctx, 0, 4) + "/" + RuleCore.OathActivationCap(ctx, 1, 4) + "/" + RuleCore.OathActivationCap(ctx, 1, 5)
            + " legacyBools=" + allyA.OathTripleGranted + "/" + allyB.OathTripleGranted + "/" + src.OathTripleGranted + " auraKw=" + allyA.AuraKwValue(kw) + "/" + allyB.AuraKwValue(kw) + " proj=" + ProjCount(allyA, kw, 1, ctx));
        Covered.Add("UM106");

        // WhileInPlayVariable：后打出的友方随从被纳入；重复重挂/全量重算幂等；旧布尔仍恒 false
        var newDef = Body("B477_UM106_ALLYC", 4, 1, 20);
        int codeC, landC; var allyC = PlayReal(ctx, 0, newDef, 6, out codeC, out landC);
        bool newHit = codeC == RuleCodes.OK && landC == 6 && IsW7Record(allyC, kw, 1, "UM106", sn) && FreshGain(allyC, 4, 1, 20, kw, 1) && RuleCore.OathActivationCap(ctx, 0, 6) == 3 && allyC != null && !allyC.OathTripleGranted;
        int c1 = TraitExec; Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.Recompose(ctx); int c2 = TraitExec;
        bool stable = Raw(allyA, kw) == 1 && Raw(allyB, kw) == 1 && Raw(src, kw) == 1 && Raw(allyC, kw) == 1 && !allyA.OathTripleGranted && !allyC.OathTripleGranted && OnlyTrait(4);
        Ok(newHit && c1 == 4 && c2 == 4 && stable, "UM106.whileInPlayVariable.newFriendlyMinionAcquired.repeatIdempotent.noLegacyBoolDoubleWrite",
            "allyC(code=" + codeC + " land=" + landC + ") " + RecDetail(allyC, kw) + " cap=" + RuleCore.OathActivationCap(ctx, 0, 6) + " c=" + c1 + "/" + c2 + " " + Counters());

        // 来源离场：全部授予撤销，读点回默认 1
        RuleCore.HurtForTest(ctx, src, 99, "B477.UM106.LEAVE"); RuleCore.PumpActionQueues(ctx);
        bool gone = !OnBoard(ps, src);
        bool revoked = BaselineRestored(sA, allyA, kw) && BaselineRestored(sB, allyB, kw) && allyC != null && FreshClean(allyC, 4, 1, 20, kw)
                       && BaselineRestored(sW0, ps.Warlord, kw) && BaselineRestored(sE, enemy, kw);
        bool capsBack = RuleCore.OathActivationCap(ctx, 0, 3) == 1 && RuleCore.OathActivationCap(ctx, 0, 5) == 1 && RuleCore.OathActivationCap(ctx, 0, 6) == 1 && RuleCore.OathActivationCap(ctx, 0, 4) == 1 && ReferenceEquals(allyA, ps.Board[3]);   // 源离场后 allyA 由 2 号补位到 3 号；读点回默认 1
        Ok(gone && revoked && capsBack && TraitExec == 4, "UM106.sourceDeath.allGrantsRevoked.oathActivationCapBackTo1",
            "gone=" + gone + " revoked=" + revoked + " capsBack=" + capsBack + " " + Counters() + " || " + SnapDetail(sA, allyA, kw) + " | allyC " + RecDetail(allyC, kw));
    }

    // ==================================================================
    //  ⑤ SAU67 Damaged Plasmacyte：trigger240（SO extrinsic 两列=0，运行期按 trigger 置 extrinsic）· ta100 相邻的己方含督军 · Regeneration 2（数值词）
    // ==================================================================
    static void PosSAU67(List<CardDef> pool)
    {
        ResetCounters();
        const string kw = "regeneration";
        var card = Get(pool, "SAU67"); var ctx = Ctx(pool, 1505); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var synA = PlaceReady(ctx, 0, 3, Body("B477_SAU67_A", 2, 2, 20));
        var synB = PlaceReady(ctx, 0, 5, Body("B477_SAU67_B", 2, 3, 20));
        var enemy = PlaceReady(ctx, 1, 3, Body("B477_SAU67_ENEMY", 2, 2, 20));
        if (card == null || synA == null || synB == null || enemy == null) { Ok(false, "SAU67.fixture", "missing card/body"); Covered.Add("SAU67"); return; }
        var sA = Take("adjAfterInsert", synA, kw); var sB = Take("rightInnerNotAdj", synB, kw); var sW0 = Take("ownWarlord(adjacentHero)", ps.Warlord, kw); var sW1 = Take("enemyWarlord", os.Warlord, kw); var sE = Take("enemyMinion", enemy, kw);
        int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
        bool placed = src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 8 && ReferenceEquals(synA, ps.Board[2]);
        string sn = src != null ? src.Name : "?";
        bool recOk = IsW7Record(synA, kw, 2, "SAU67", sn) && IsW7Record(ps.Warlord, kw, 2, "SAU67", sn);
        bool obsOk = SameAfter(sA, synA, kw, 2) && SameAfter(sW0, ps.Warlord, kw, 2);
        bool nonOk = BaselineRestored(sB, synB, kw) && BaselineRestored(sW1, os.Warlord, kw) && BaselineRestored(sE, enemy, kw) && src != null && Raw(src, kw) == 0 && W7RecN(src, kw) == 0;
        Ok(placed && OnlyTrait(2) && recOk && obsOk && nonOk, "SAU67.realPlay.trigger240.adjacentFriendlyInclHeroNotSelf.regeneration2.runtimeExtrinsic.singleOwner",
            "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || " + SnapDetail(sA, synA, kw) + " | hero " + SnapDetail(sW0, ps.Warlord, kw) + " | rightInner " + RecDetail(synB, kw) + " | src(self) " + RecDetail(src, kw));
        Ok(ProjCount(synA, kw, 2, ctx) == 1 && RuleCore.StructuredTraitBuffOwnsAuraForTest(card) && card != null && card.AuraSpecs != null && card.AuraSpecs.Count > 0,
            "SAU67.projection.regeneration2.shown.truthOwnerWhileLegacySpecStillParsed",
            "proj=" + ProjCount(synA, kw, 2, ctx) + " auraSpecs=" + (card == null || card.AuraSpecs == null ? -1 : card.AuraSpecs.Count));

        // WhileInPlayVariable + 相邻动态：真 PlayCard 插入贴督军位 → 新单位成为相邻（得 Regeneration 2），原 synA 被挤到外侧 1 号格不再相邻（撤销），督军仍相邻
        var newDef = Body("B477_SAU67_NEW", 3, 3, 20);
        int codeN, landN; var nw = PlayReal(ctx, 0, newDef, 2, out codeN, out landN);
        bool shifted = nw != null && codeN == RuleCodes.OK && landN == 2 && ReferenceEquals(synA, ps.Board[1]) && ReferenceEquals(src, ps.Board[3]);
        bool newHit = shifted && IsW7Record(nw, kw, 2, "SAU67", sn) && FreshGain(nw, 3, 3, 20, kw, 2);
        bool oldLost = BaselineRestored(sA, synA, kw);
        bool heroKept = Raw(ps.Warlord, kw) == 2 && W7RecN(ps.Warlord, kw) == 1 && Raw(src, kw) == 0 && Raw(synB, kw) == 0;
        int c1 = TraitExec; Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.Recompose(ctx); int c2 = TraitExec;
        Ok(newHit && oldLost && heroKept && c1 == 3 && c2 == 3 && OnlyTrait(3), "SAU67.adjacencyShift.newNeighborGainsRegen2.oldNeighborLoses.heroKeeps.repeatIdempotent",
            "nw(code=" + codeN + " land=" + landN + ") " + RecDetail(nw, kw) + " | oldA@1 " + RecDetail(synA, kw) + " | hero " + RecDetail(ps.Warlord, kw) + " c=" + c1 + "/" + c2 + " " + Counters());

        // 来源被移出棋盘（走真实 BoardSlots.RemoveAt 离场补位口 + Recompose；SAU67 是 Remnant 卡，不用致死以免变残骸留场）：新相邻者与督军失去 Regeneration 2
        BoardSlots.RemoveAt(ps, 3); Auras.Recompose(ctx); RuleCore.PumpActionQueues(ctx);
        bool gone = !OnBoard(ps, src);
        bool revoked = nw != null && FreshClean(nw, 3, 3, 20, kw) && BaselineRestored(sW0, ps.Warlord, kw);
        bool stillClean = BaselineRestored(sA, synA, kw) && BaselineRestored(sB, synB, kw) && BaselineRestored(sE, enemy, kw) && BaselineRestored(sW1, os.Warlord, kw);
        Ok(gone && revoked && stillClean && TraitExec == 3, "SAU67.sourceRemovedByBoardSlotsRemoveAt.allRecipientsLoseRegeneration.ownerCountUnchanged",
            "gone=" + gone + " revoked=" + revoked + " stillClean=" + stillClean + " " + Counters() + " | nw " + RecDetail(nw, kw) + " | hero " + RecDetail(ps.Warlord, kw));
        Covered.Add("SAU67");
    }

    // ==================================================================
    //  ⑥ UM107 Whirlwind：trigger240（SO extrinsic 两列=0 → 运行期 extrinsic）· 其他己方含督军（不含自身）· Sentry 2（数值词）；自身 Sentry 4 是印刷词
    // ==================================================================
    static void PosUM107(List<CardDef> pool)
    {
        ResetCounters();
        const string kw = "sentry";
        var card = Get(pool, "UM107"); var ctx = Ctx(pool, 1506); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var allyA = PlaceReady(ctx, 0, 3, Body("B477_UM107_ALLYA", 2, 3, 20));
        var allyB = PlaceReady(ctx, 0, 5, Body("B477_UM107_ALLYB", 3, 2, 20));
        var enemy = PlaceReady(ctx, 1, 5, Body("B477_UM107_ENEMY", 2, 2, 20));
        if (card == null || allyA == null || allyB == null || enemy == null) { Ok(false, "UM107.fixture", "missing card/body"); Covered.Add("UM107"); return; }
        var sA = Take("allyA", allyA, kw); var sB = Take("allyB", allyB, kw); var sW0 = Take("ownWarlord", ps.Warlord, kw); var sW1 = Take("enemyWarlord", os.Warlord, kw); var sE = Take("enemyMinion", enemy, kw);
        int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
        bool placed = src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 2 && ReferenceEquals(allyA, ps.Board[2]);
        string sn = src != null ? src.Name : "?";
        bool recOk = IsW7Record(allyA, kw, 2, "UM107", sn) && IsW7Record(allyB, kw, 2, "UM107", sn) && IsW7Record(ps.Warlord, kw, 2, "UM107", sn);
        bool obsOk = SameAfter(sA, allyA, kw, 2) && SameAfter(sB, allyB, kw, 2) && SameAfter(sW0, ps.Warlord, kw, 2);
        bool selfOk = src != null && Raw(src, kw) == 4 && W7RecN(src, kw) == 0 && src.TraitEffectValue(kw) == 0;   // 印刷 Sentry 4 基底原样，自身不吃“其他友方”光环、无外来记录
        bool nonOk = BaselineRestored(sW1, os.Warlord, kw) && BaselineRestored(sE, enemy, kw);
        Ok(placed && OnlyTrait(3) && recOk && obsOk && selfOk && nonOk, "UM107.realPlay.trigger240.otherFriendlyInclHeroNotSelf.sentry2.runtimeExtrinsic.singleOwner",
            "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || " + SnapDetail(sA, allyA, kw) + " | allyB " + RecDetail(allyB, kw) + " | hero " + SnapDetail(sW0, ps.Warlord, kw) + " | self " + RecDetail(src, kw));
        Ok(ProjCount(allyA, kw, 2, ctx) == 1 && ProjCount(allyB, kw, 2, ctx) == 1 && ProjCount(ps.Warlord, kw, 2, ctx) == 1, "UM107.projection.sentry2.shownOnOtherFriendlies",
            "proj allyA/allyB/hero=" + ProjCount(allyA, kw, 2, ctx) + "/" + ProjCount(allyB, kw, 2, ctx) + "/" + ProjCount(ps.Warlord, kw, 2, ctx));
        Covered.Add("UM107");

        // WhileInPlayVariable：后打出的友方单位被纳入 Sentry 2；重复重挂幂等；自身仍是 Sentry 4 单份
        var newDef = Body("B477_UM107_ALLYC", 4, 1, 20);
        int codeC, landC; var allyC = PlayReal(ctx, 0, newDef, 6, out codeC, out landC);
        bool newHit = codeC == RuleCodes.OK && landC == 6 && IsW7Record(allyC, kw, 2, "UM107", sn) && FreshGain(allyC, 4, 1, 20, kw, 2);
        int c1 = TraitExec; Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.Recompose(ctx); int c2 = TraitExec;
        bool stable = Raw(allyA, kw) == 2 && Raw(allyB, kw) == 2 && Raw(ps.Warlord, kw) == 2 && Raw(allyC, kw) == 2 && Raw(src, kw) == 4 && W7RecN(src, kw) == 0 && OnlyTrait(4);
        Ok(newHit && c1 == 4 && c2 == 4 && stable, "UM107.whileInPlayVariable.newFriendlyAcquired.repeatIdempotent.selfStillPrintedSentry4Only",
            "allyC(code=" + codeC + " land=" + landC + ") " + RecDetail(allyC, kw) + " c=" + c1 + "/" + c2 + " self " + RecDetail(src, kw) + " " + Counters());

        // 来源离场（真实伤害→CleanupDeaths→Recompose）：其他友方全部失去 Sentry 2，基底/旁观恢复
        RuleCore.HurtForTest(ctx, src, 99, "B477.UM107.LEAVE"); RuleCore.PumpActionQueues(ctx);
        bool gone = !OnBoard(ps, src);
        bool revoked = BaselineRestored(sA, allyA, kw) && BaselineRestored(sB, allyB, kw) && BaselineRestored(sW0, ps.Warlord, kw) && allyC != null && FreshClean(allyC, 4, 1, 20, kw);
        bool others = BaselineRestored(sW1, os.Warlord, kw) && BaselineRestored(sE, enemy, kw);
        Ok(gone && revoked && others && TraitExec == 4, "UM107.sourceDeath.allOtherFriendliesLoseSentry2.ownerCountUnchanged",
            "gone=" + gone + " revoked=" + revoked + " others=" + others + " " + Counters() + " || " + SnapDetail(sA, allyA, kw) + " | allyC " + RecDetail(allyC, kw));
    }

    // ==================================================================
    //  ⑦ UM93 Vico Therbeus：trigger20 WhileInPlay（SO extrinsic=0 → 运行期 extrinsic、extrinsicVariable=false）· 己方随从含自身（不含督军）· oathInAllTurns
    // ==================================================================
    static void PosUM93(List<CardDef> pool)
    {
        ResetCounters();
        const string kw = "oathinallturns";
        var card = Get(pool, "UM93"); var ctx = Ctx(pool, 1507); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var allyA = PlaceReady(ctx, 0, 3, Body("B477_UM93_ALLYA", 2, 3, 20));
        var allyB = PlaceReady(ctx, 0, 5, Body("B477_UM93_ALLYB", 3, 2, 20));
        var enemy = PlaceReady(ctx, 1, 5, Body("B477_UM93_ENEMY", 2, 2, 20));
        if (card == null || allyA == null || allyB == null || enemy == null) { Ok(false, "UM93.fixture", "missing card/body"); Covered.Add("UM93"); return; }
        var sA = Take("allyA(minion)", allyA, kw); var sB = Take("allyB(minion)", allyB, kw); var sW0 = Take("ownWarlord(hero excluded)", ps.Warlord, kw); var sW1 = Take("enemyWarlord", os.Warlord, kw); var sE = Take("enemyMinion", enemy, kw);
        int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
        bool placed = src != null && code == RuleCodes.OK && landed == 3 && ps.Energy == 7 && ReferenceEquals(allyA, ps.Board[2]);
        string sn = src != null ? src.Name : "?";
        bool recOk = IsW7Record(allyA, kw, 1, "UM93", sn) && IsW7Record(allyB, kw, 1, "UM93", sn) && IsW7Record(src, kw, 1, "UM93", sn);
        bool obsOk = SameAfter(sA, allyA, kw, 1) && SameAfter(sB, allyB, kw, 1);
        bool selfOk = src != null && Raw(src, kw) == 1 && src.TraitEffectValue(kw) == 1 && src.HasCurrentTrait(kw) && RecShape(W7Rec(src, kw), "UM93", kw, 1, sn);
        bool nonOk = BaselineRestored(sW0, ps.Warlord, kw) && BaselineRestored(sW1, os.Warlord, kw) && BaselineRestored(sE, enemy, kw);
        Ok(placed && OnlyTrait(3) && recOk && obsOk && selfOk && nonOk, "UM93.realPlay.trigger20.friendlyMinionsInclSelfNotHero.oathInAllTurns.extrinsic.singleOwner",
            "code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || allyA(slot2) " + SnapDetail(sA, allyA, kw) + " | allyB(slot5) " + RecDetail(allyB, kw) + " | self " + RecDetail(src, kw) + " | ownWarlord " + RecDetail(ps.Warlord, kw) + " | enemyMinion " + RecDetail(enemy, kw));
        bool reads = RuleCore.OathAllTurns(ctx, 0, 2) && RuleCore.OathAllTurns(ctx, 0, 5) && RuleCore.OathAllTurns(ctx, 0, 3) && !RuleCore.OathAllTurns(ctx, 0, 4) && !RuleCore.OathAllTurns(ctx, 1, 5) && !RuleCore.OathAllTurns(ctx, 1, 4);
        bool legacyOff = allyA != null && !allyA.OathAllTurnsGranted && !allyB.OathAllTurnsGranted && src != null && !src.OathAllTurnsGranted && !ps.Warlord.OathAllTurnsGranted && allyA.AuraKwValue(kw) == 0 && allyB.AuraKwValue(kw) == 0;
        bool capDefault = RuleCore.OathActivationCap(ctx, 0, 2) == 1 && RuleCore.OathActivationCap(ctx, 0, 3) == 1;   // 本行只授跨回合，不授三次
        Ok(reads && legacyOff && capDefault && ProjCount(allyA, kw, 1, ctx) == 0, "UM93.readPoint.oathAllTurnsTrueForRecipientsFalseForHeroes.legacyOathBoolAndAuraKwOff.projectionExcluded",
            "OathAllTurns allyA/allyB/self/warlord/enemyMinion/enemyW=" + RuleCore.OathAllTurns(ctx, 0, 2) + "/" + RuleCore.OathAllTurns(ctx, 0, 5) + "/" + RuleCore.OathAllTurns(ctx, 0, 3) + "/" + RuleCore.OathAllTurns(ctx, 0, 4) + "/" + RuleCore.OathAllTurns(ctx, 1, 5) + "/" + RuleCore.OathAllTurns(ctx, 1, 4)
            + " legacyBools=" + allyA.OathAllTurnsGranted + "/" + allyB.OathAllTurnsGranted + "/" + src.OathAllTurnsGranted + " auraKw=" + allyA.AuraKwValue(kw) + "/" + allyB.AuraKwValue(kw) + " proj=" + ProjCount(allyA, kw, 1, ctx) + " cap=" + RuleCore.OathActivationCap(ctx, 0, 2));
        Covered.Add("UM93");

        // trigger20：新进场合资格者下次重算补加；重复 Refresh/Recompose 幂等（不因重触发而多记一层）
        var newDef = Body("B477_UM93_ALLYC", 4, 1, 20);
        int codeC, landC; var allyC = PlayReal(ctx, 0, newDef, 6, out codeC, out landC);
        bool newHit = codeC == RuleCodes.OK && landC == 6 && IsW7Record(allyC, kw, 1, "UM93", sn) && FreshGain(allyC, 4, 1, 20, kw, 1) && RuleCore.OathAllTurns(ctx, 0, 6) && allyC != null && !allyC.OathAllTurnsGranted;
        int c1 = TraitExec; Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.RefreshInPlayNumericAndKeywords(ctx); Auras.Recompose(ctx); int c2 = TraitExec;
        bool stable = Raw(allyA, kw) == 1 && Raw(allyB, kw) == 1 && Raw(src, kw) == 1 && Raw(allyC, kw) == 1 && W7RecN(allyC, kw) == 1 && !allyC.OathAllTurnsGranted && OnlyTrait(4);
        Ok(newHit && c1 == 4 && c2 == 4 && stable, "UM93.trigger20.newFriendlyMinionAcquired.repeatedRefreshRecomposeIdempotent",
            "allyC(code=" + codeC + " land=" + landC + ") " + RecDetail(allyC, kw) + " allTurns=" + RuleCore.OathAllTurns(ctx, 0, 6) + " c=" + c1 + "/" + c2 + " " + Counters());

        // 来源被沉默：UnitState.ApplyJam()（公开状态原语，同 ResolveJamUnit ② 的自支）+ Auras.RefreshInPlayNumericAndKeywords（同 ResolveJamUnit ⑥）⇒ 授予撤销、读点回 false；旧布尔路径不会把它留下
        bool jamAlive = src != null && !src.ApplyJam(); Auras.RefreshInPlayNumericAndKeywords(ctx); RuleCore.PumpActionQueues(ctx);   // ApplyJam 返回 Health<=0（是否致死）；本方源 4 血 ⇒ !返回值 = 活着挂上 jam
        bool jammed = src != null && src.HasCurrentTrait(KeywordTable.Jam) && OnBoard(ps, src);
        bool revokedByJam = BaselineRestored(sA, allyA, kw) && BaselineRestored(sB, allyB, kw) && allyC != null && FreshClean(allyC, 4, 1, 20, kw) && BaselineRestored(sW0, ps.Warlord, kw) && BaselineRestored(sE, enemy, kw);
        bool readsFalse = !RuleCore.OathAllTurns(ctx, 0, 2) && !RuleCore.OathAllTurns(ctx, 0, 5) && !RuleCore.OathAllTurns(ctx, 0, 6) && !RuleCore.OathAllTurns(ctx, 0, 3) && !allyA.OathAllTurnsGranted && !allyB.OathAllTurnsGranted && !allyC.OathAllTurnsGranted;
        Ok(jamAlive && jammed && revokedByJam && readsFalse && TraitExec == 4, "UM93.sourceJammed.allGrantsRevoked.oathAllTurnsFalse.legacyBoolPathWouldHaveLeaked",
            "jammed=" + jammed + " revoked=" + revokedByJam + " readsFalse=" + readsFalse + " " + Counters() + " || " + SnapDetail(sA, allyA, kw) + " | allyC " + RecDetail(allyC, kw));

        // 被沉默来源再被移出棋盘（真实 BoardSlots.RemoveAt + Recompose）：不产生新账、不残留
        BoardSlots.RemoveAt(ps, 3); Auras.Recompose(ctx); RuleCore.PumpActionQueues(ctx);
        bool gone = !OnBoard(ps, src);
        bool clean = BaselineRestored(sA, allyA, kw) && BaselineRestored(sB, allyB, kw) && allyC != null && FreshClean(allyC, 4, 1, 20, kw) && BaselineRestored(sW0, ps.Warlord, kw) && TraitExec == 4;
        Ok(gone && clean, "UM93.jammedSourceRemoved.recipientsStayClean.noNewOwnerCount",
            "gone=" + gone + " clean=" + clean + " " + Counters() + " | allyA " + RecDetail(allyA, kw));
    }
    // ==================================================================
    //  边界 A：多来源同 trait 叠加（两份真 BL18 → 敌方 Vulnerable 1+1=2；摘一份剩 1，全摘回 0；同名双胞胎按实例区分）
    // ==================================================================
    static void BoundaryMultiSourceVulnerable(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "BL18"); var ctx = Ctx(pool, 1601); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var e = PlaceReady(ctx, 1, 3, Body("B477_MULTI_E", 2, 2, 20));
        if (card == null || e == null) { Ok(false, "EDGE_MULTI.fixture", "missing"); return; }
        var sE = Take("enemy", e, "vulnerable"); var sW1 = Take("enemyWarlord", os.Warlord, "vulnerable");
        ps.Energy = 20;
        int c1, l1; var a = PlayReal(ctx, 0, card, 3, out c1, out l1);
        int c2, l2; var b = PlayReal(ctx, 0, card, 3, out c2, out l2);
        bool placed = a != null && b != null && c1 == RuleCodes.OK && c2 == RuleCodes.OK && l1 == 3 && l2 == 3 && !ReferenceEquals(a, b) && ReferenceEquals(a, ps.Board[2]) && ReferenceEquals(b, ps.Board[3]) && ps.Energy == 10;
        bool stacked = e != null && Raw(e, "vulnerable") == 2 && W7RecN(e, "vulnerable") == 2 && e.TraitEffectValue("vulnerable") == 2 && Raw(os.Warlord, "vulnerable") == 2 && W7RecN(os.Warlord, "vulnerable") == 2;
        var r1 = W7Rec(e, "vulnerable");
        bool shapes = r1 != null && RecShape(r1, "BL18", "vulnerable", 1, "Bringer of Decay") && r1.StructuredAuraKey != null;
        // 两条记录键不同（来源 InstanceId 不同），且都 extrinsic/不合并
        bool twoKeys = false;
        if (e != null) { var ks = new HashSet<string>(StringComparer.Ordinal); foreach (var r in e.TraitEffects) if (r != null && r.Trait == "vulnerable" && !string.IsNullOrEmpty(r.StructuredAuraKey)) ks.Add(r.StructuredAuraKey); twoKeys = ks.Count == 2; }
        Ok(placed && stacked && shapes && twoKeys && TraitExec == 4 && ProjCount(e, "vulnerable", 1, ctx) == 2 && RuleCore.DamageAfterReduction(e, 3) == 5,
            "EDGE.multiSource.differentInstancesSameTrait.stackAdditively.twoExtrinsicRecords.projectionTwoRows.damage3plus2",
            "placed=" + placed + " energy=" + ps.Energy + " " + Counters() + " || enemy " + RecDetail(e, "vulnerable") + " twoKeys=" + twoKeys + " dmg3->" + RuleCore.DamageAfterReduction(e, 3));
        // 摘掉第一份（真实伤害）：其授予撤销，第二份仍在 ⇒ Vulnerable 剩 1；再摘第二份 ⇒ 回基线 0
        RuleCore.HurtForTest(ctx, a, 99, "B477.MULTI.DROP_A"); RuleCore.PumpActionQueues(ctx);
        bool afterOne = !OnBoard(ps, a) && OnBoard(ps, b) && e != null && Raw(e, "vulnerable") == 1 && W7RecN(e, "vulnerable") == 1 && e.TraitEffectValue("vulnerable") == 1 && W7RecN(os.Warlord, "vulnerable") == 1 && Raw(os.Warlord, "vulnerable") == 1
                        && RecShape(W7Rec(e, "vulnerable"), "BL18", "vulnerable", 1, "Bringer of Decay");
        RuleCore.HurtForTest(ctx, b, 99, "B477.MULTI.DROP_B"); RuleCore.PumpActionQueues(ctx);
        bool afterBoth = !OnBoard(ps, b) && BaselineRestored(sE, e, "vulnerable") && BaselineRestored(sW1, os.Warlord, "vulnerable") && OnlyTrait(TraitExec) && ProjCount(e, "vulnerable", 1, ctx) == 0;
        Ok(afterOne && afterBoth, "EDGE.multiSource.removeOneLeavesOneRecordAndValue1.removeBothBackToBaseline",
            "afterOne=" + afterOne + " afterBoth=" + afterBoth + " " + Counters() + " || enemy " + RecDetail(e, "vulnerable") + " | warlord " + RecDetail(os.Warlord, "vulnerable"));
    }

    // ==================================================================
    //  边界 B：SW25 doNotStack=1（原版 buffType3 case3 不读 +0x75；同源 AlreadyContainsEffect 去重，异源各一条 extrinsic 记录、不累加消费值）+ 来源 jam 撤销
    // ==================================================================
    static void BoundarySw25DoNotStackTwoSourcesAndJam(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "SW25"); var ctx = Ctx(pool, 1602); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var srcA = PlaceReady(ctx, 0, 3, card);
        var mate = PlaceReady(ctx, 0, 2, Body("B477_DNS_MATE", 3, 4, 20));
        var srcB = PlaceReady(ctx, 0, 1, card);
        if (card == null || srcA == null || mate == null || srcB == null) { Ok(false, "EDGE_SW25_DNS.fixture", "missing"); return; }
        var sMate = Take("mateBetweenTwoSources", mate, "pack"); var sW0 = Take("warlord(adjacentOnlyToSrcA)", ps.Warlord, "pack");
        Auras.Recompose(ctx);
        bool applied = Raw(mate, "pack") == 2 && W7RecN(mate, "pack") == 2 && mate.TraitEffectValue("pack") == 2 && Raw(ps.Warlord, "pack") == 1 && W7RecN(ps.Warlord, "pack") == 1 && Raw(srcA, "pack") == 0 && Raw(srcB, "pack") == 0;
        bool sameSrcOnce = true;
        if (mate != null) { bool sawA = false, sawB = false; var keys = new HashSet<string>(StringComparer.Ordinal); foreach (var r in mate.TraitEffects) if (r != null && r.Trait == "pack" && !string.IsNullOrEmpty(r.StructuredAuraKey)) { keys.Add(r.StructuredAuraKey); sawA |= r.StructuredAuraKey.Contains("|" + srcA.InstanceId + "|"); sawB |= r.StructuredAuraKey.Contains("|" + srcB.InstanceId + "|"); } sameSrcOnce = sawA && sawB && keys.Count == 2; }
        int c1 = TraitExec;
        Auras.Recompose(ctx); Auras.RefreshInPlayNumericAndKeywords(ctx); int c2 = TraitExec;
        // 同源重复触发不新增记录（AlreadyContainsEffect）：两次对账后仍各一条；且 Pack 的消费读点是 Has 一次，FielAttack 同只带一份 Pack 的结果
        bool idem = c1 == 3 && c2 == 3 && Raw(mate, "pack") == 2 && W7RecN(mate, "pack") == 2 && OnlyTrait(3);
        int fa = RuleCore.FieldAttack(ctx, 0, mate, false);
        Ok(applied && sameSrcOnce && idem && mate.Attack == 3 && fa == 5, "EDGE.sw25.doNotStack.auditedSoIgnoredInCase3:twoSourcesTwoExtrinsicRecords.presenceConsumedOnce.sameSourceIdempotent",
            "applied=" + applied + " sameSrcOnce=" + sameSrcOnce + " c=" + c1 + "/" + c2 + " FieldAttack mate=" + fa + "/base" + (mate == null ? -1 : mate.Attack) + " " + Counters() + " || mate " + RecDetail(mate, "pack") + " | hero " + RecDetail(ps.Warlord, "pack"));
        // 来源 A 被沉默（ApplyJam + Refresh，= ResolveJamUnit ⑥）：只撤 A 给的份：mate 2→1（B 仍在）、督军 1→0（只有 A 相邻）；sourceB 仍在但自身不吃 Pack
        bool alive = srcA != null && !srcA.ApplyJam(); Auras.RefreshInPlayNumericAndKeywords(ctx); RuleCore.PumpActionQueues(ctx);   // ApplyJam 返回 Health<=0；本方源 6 血 ⇒ !返回值 = 活着挂上 jam
        bool jammed = srcA != null && srcA.HasCurrentTrait(KeywordTable.Jam) && OnBoard(ps, srcA) && OnBoard(ps, srcB);
        bool revokedA = Raw(mate, "pack") == 1 && W7RecN(mate, "pack") == 1 && mate.TraitEffectValue("pack") == 1 && RecShape(W7Rec(mate, "pack"), "SW25", "pack", 1, "Wolf Guard Battle Leader")
                         && Raw(ps.Warlord, "pack") == 0 && W7RecN(ps.Warlord, "pack") == 0 && BaselineRestored(sW0, ps.Warlord, "pack") && Raw(srcB, "pack") == 0;
        Ok(alive && jammed && revokedA && TraitExec == 3, "EDGE.sw25.sourceAJammed.onlyItsGrantRemoved.mateKeepsPack1FromB.heroLosesPack.legacyBoolNotLeaked",
            "alive=" + alive + " jammed=" + jammed + " revokedA=" + revokedA + " " + Counters() + " || mate " + RecDetail(mate, "pack") + " | hero " + RecDetail(ps.Warlord, "pack"));
    }

    // ==================================================================
    //  漂移：只改内存 truth 副本（InstallFromJson，finally 还原原文）→ W7 owner 拒收；还原后 7 行重新全部 owned；漂移态真 PlayCard 回落旧 Aura 路且不双跑，还原后自动交回 W7
    // ==================================================================
    static string ReplaceInCard(string json, string id, string find, string replace)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(find)) return null;
        string key = "\"id\":\"" + id + "\"";
        int start = json.IndexOf(key, StringComparison.Ordinal);
        if (start < 0) return null;
        int end = json.IndexOf("{\"id\":\"", start + key.Length, StringComparison.Ordinal);
        if (end < 0) end = json.Length;
        int k = json.IndexOf(find, start, end - start, StringComparison.Ordinal);
        if (k < 0 || k + find.Length > end) return null;
        return json.Substring(0, k) + replace + json.Substring(k + find.Length);
    }
    static bool DriftRejected(List<CardDef> pool, string original, string id, string find, string replace, string label, out string detail)
    {
        detail = "";
        string mutated = ReplaceInCard(original, id, find, replace);
        if (string.IsNullOrEmpty(mutated) || mutated == original) { detail = "fixture mutation not found: " + find; return false; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, id);
            bool owned = W7Owns(card);
            detail = "installed=" + installed + " owned=" + owned + " label=" + label;
            return installed && card != null && !owned;
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }
    static void SectionDrift(List<CardDef> pool, string original)
    {
        string d;
        Ok(DriftRejected(pool, original, "BL18", "\"trait\":480,\"traitValue\":1}", "\"trait\":480,\"traitValue\":2}", "valued traitValue 1->2", out d), "DRIFT.BL18.traitValue1to2.notOwned", d);
        Ok(DriftRejected(pool, original, "BL18", "\"trait\":480,\"traitValue\":1}", "\"trait\":460,\"traitValue\":1}", "trait number 480->460", out d), "DRIFT.BL18.traitNumber.notOwned", d);
        Ok(DriftRejected(pool, original, "BL18", "\"targetsAffected\":10,\"enemyUnits\":1,\"includeHero\":1", "\"targetsAffected\":10,\"includeHero\":1", "criteria drop enemyUnits", out d), "DRIFT.BL18.criteriaDropEnemy.notOwned", d);
        Ok(DriftRejected(pool, original, "BL18", "\"buff\":{\"extrinsic\":1,\"buffType\":3", "\"buff\":{\"extrinsic\":0,\"buffType\":3", "SO extrinsic 1->0", out d), "DRIFT.BL18.soExtrinsicChanged.notOwned", d);
        Ok(DriftRejected(pool, original, "DA27", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":460}", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":460,\"traitValue\":1}", "presence traitValue 0->1", out d), "DRIFT.DA27.traitValue0to1.notOwned", d);
        Ok(DriftRejected(pool, original, "DA27", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":460}", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":480}", "trait 460->480", out d), "DRIFT.DA27.traitNumber.notOwned", d);
        Ok(DriftRejected(pool, original, "DA27", "\"keywordFilter\":10},\"buff\"", "\"keywordFilter\":5},\"buff\"", "criteria keywordFilter 10->5", out d), "DRIFT.DA27.keywordFilter.notOwned", d);
        Ok(DriftRejected(pool, original, "DA27", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":460}", "\"buff\":{\"buffType\":3,\"trait\":460}", "SO extrinsicVariable dropped", out d), "DRIFT.DA27.soExtVarChanged.notOwned", d);
        Ok(DriftRejected(pool, original, "SW25", "\"trait\":610,\"doNotStack\":1}}", "\"trait\":610}}", "SO doNotStack 1 dropped", out d), "DRIFT.SW25.doNotStackDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "SW25", "\"trait\":610,\"doNotStack\":1}}", "\"trait\":610,\"traitValue\":1,\"doNotStack\":1}}", "presence traitValue 0->1", out d), "DRIFT.SW25.traitValue.notOwned", d);
        Ok(DriftRejected(pool, original, "SW25", "\"targetsAffected\":100,\"friendlyUnits\":1,\"includeHero\":1", "\"targetsAffected\":10,\"friendlyUnits\":1,\"includeHero\":1", "ta100->10 (adjacency lost)", out d), "DRIFT.SW25.ta100to10.notOwned", d);
        Ok(DriftRejected(pool, original, "SW25", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":610", "\"buff\":{\"buffType\":3,\"trait\":610", "SO extrinsicVariable dropped", out d), "DRIFT.SW25.soExtVarChanged.notOwned", d);
        Ok(DriftRejected(pool, original, "UM106", "\"trait\":1278}}", "\"trait\":1276}}", "trait 1278->1276", out d), "DRIFT.UM106.traitNumber.notOwned", d);
        Ok(DriftRejected(pool, original, "UM106", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":1278}}", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":1278,\"traitValue\":1}}", "presence traitValue 0->1", out d), "DRIFT.UM106.traitValue.notOwned", d);
        Ok(DriftRejected(pool, original, "UM106", "\"includeMinions\":1,\"includeSelf\":1},\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":1278", "\"includeMinions\":1},\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":1278", "criteria drop includeSelf", out d), "DRIFT.UM106.criteriaDropSelf.notOwned", d);
        Ok(DriftRejected(pool, original, "UM106", "\"abilities\":[{\"trigger\":240,\"logic\":[{\"chosenAbility\":30,\"targetCriteria\":{\"targetsAffected\":10,\"friendlyUnits\":1,\"includeMinions\":1,\"includeSelf\":1},\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":1278", "\"abilities\":[{\"trigger\":20,\"logic\":[{\"chosenAbility\":30,\"targetCriteria\":{\"targetsAffected\":10,\"friendlyUnits\":1,\"includeMinions\":1,\"includeSelf\":1},\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":1278", "trigger 240->20", out d), "DRIFT.UM106.trigger240to20.notOwned", d);
        Ok(DriftRejected(pool, original, "UM106", "\"buff\":{\"extrinsicVariable\":1,\"buffType\":3,\"trait\":1278}}", "\"buff\":{\"buffType\":3,\"trait\":1278}}", "SO extrinsicVariable dropped", out d), "DRIFT.UM106.soExtVarDropped.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU67", "\"trait\":1030,\"traitValue\":2}", "\"trait\":1030,\"traitValue\":1}", "valued traitValue 2->1", out d), "DRIFT.SAU67.traitValue2to1.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU67", "\"trait\":1030,\"traitValue\":2}", "\"trait\":1030,\"traitValue\":0}", "valued traitValue 2->0", out d), "DRIFT.SAU67.traitValue2to0.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU67", "\"trait\":1030,\"traitValue\":2}", "\"trait\":1280,\"traitValue\":2}", "trait 1030->1280", out d), "DRIFT.SAU67.traitNumber.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU67", "\"targetsAffected\":100,\"friendlyUnits\":1,\"includeHero\":1", "\"targetsAffected\":10,\"friendlyUnits\":1,\"includeHero\":1", "ta100->10", out d), "DRIFT.SAU67.ta100to10.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU67", "\"buff\":{\"buffType\":3,\"trait\":1030", "\"buff\":{\"extrinsic\":1,\"buffType\":3,\"trait\":1030", "SO extrinsic 0->1", out d), "DRIFT.SAU67.soExtrinsicAdded.notOwned", d);
        Ok(DriftRejected(pool, original, "SAU67", "\"trait\":1030,\"traitValue\":2}", "\"trait\":1030}", "valued drop traitValue", out d), "DRIFT.SAU67.dropTraitValue.notOwned", d);
        Ok(DriftRejected(pool, original, "UM107", "\"trait\":1280,\"traitValue\":2}", "\"trait\":1280,\"traitValue\":3}", "valued traitValue 2->3", out d), "DRIFT.UM107.traitValue2to3.notOwned", d);
        Ok(DriftRejected(pool, original, "UM107", "\"trait\":1280,\"traitValue\":2}", "\"trait\":1280,\"traitValue\":0}", "valued traitValue 2->0", out d), "DRIFT.UM107.traitValue2to0.notOwned", d);
        Ok(DriftRejected(pool, original, "UM107", "\"trait\":1280,\"traitValue\":2}", "\"trait\":1030,\"traitValue\":2}", "trait 1280->1030", out d), "DRIFT.UM107.traitNumber.notOwned", d);
        Ok(DriftRejected(pool, original, "UM107", "\"friendlyUnits\":1,\"includeHero\":1,\"includeMinions\":1},\"buff\":{\"buffType\":3,\"trait\":1280", "\"friendlyUnits\":1,\"includeMinions\":1},\"buff\":{\"buffType\":3,\"trait\":1280", "criteria drop includeHero", out d), "DRIFT.UM107.criteriaDropHero.notOwned", d);
        Ok(DriftRejected(pool, original, "UM107", "\"buff\":{\"buffType\":3,\"trait\":1280", "\"buff\":{\"doNotStack\":1,\"buffType\":3,\"trait\":1280", "SO doNotStack added", out d), "DRIFT.UM107.doNotStackAdded.notOwned", d);
        Ok(DriftRejected(pool, original, "UM93", "\"abilities\":[{\"trigger\":20,\"logic\"", "\"abilities\":[{\"trigger\":240,\"logic\"", "trigger 20->240", out d), "DRIFT.UM93.trigger20to240.notOwned", d);
        Ok(DriftRejected(pool, original, "UM93", "\"buff\":{\"buffType\":3,\"trait\":1276}", "\"buff\":{\"buffType\":3,\"trait\":1277}", "trait 1276->1277", out d), "DRIFT.UM93.traitNumber.notOwned", d);
        Ok(DriftRejected(pool, original, "UM93", "\"buff\":{\"buffType\":3,\"trait\":1276}", "\"buff\":{\"buffType\":3,\"trait\":1276,\"traitValue\":1}", "presence traitValue 0->1", out d), "DRIFT.UM93.traitValue.notOwned", d);
        Ok(DriftRejected(pool, original, "UM93", "\"includeMinions\":1,\"includeSelf\":1},\"buff\":{\"buffType\":3,\"trait\":1276", "\"includeMinions\":1},\"buff\":{\"buffType\":3,\"trait\":1276", "criteria drop includeSelf", out d), "DRIFT.UM93.criteriaDropSelf.notOwned", d);
        Ok(DriftRejected(pool, original, "UM93", "\"buff\":{\"buffType\":3,\"trait\":1276}", "\"buff\":{\"extrinsic\":1,\"buffType\":3,\"trait\":1276}", "SO extrinsic 0->1 added", out d), "DRIFT.UM93.soExtrinsicAdded.notOwned", d);

        bool restored = true; string bad = "";
        foreach (var cid in RuleCore.StructuredTraitAuraIdsForTest()) { var c = Get(pool, cid); if (c == null || !W7Owns(c)) { restored = false; bad += " " + cid; } }
        Ok(restored, "DRIFT.restored.all7RowsOwnedAgain", "restored=" + restored + bad);

        // 漂移态真实入口回退旧路：BL18 truth trait 480→460（W7 形状闸拒收 → owner=false → Aura.RecomposeCore 不再跳过旧 AuraSpecs）。
        // 旧正文光环「Enemies have Vulnerable 1」照常生效：_auraKw 记账=1、关键字=1、无 W7 记录、共享 TraitExec=0。
        // 还原 truth 后同局再 Recompose：旧 _auraKw 让路清回 0，W7 账本交回（W7 记录=1、TraitEffectValue=1、TraitExec=1）。
        string mutated = ReplaceInCard(original, "BL18", "\"trait\":480,\"traitValue\":1}", "\"trait\":460,\"traitValue\":1}");
        if (string.IsNullOrEmpty(mutated) || mutated == original) { Ok(false, "DRIFT.BL18.fallback.fixtureMutation", "not found"); return; }
        try
        {
            bool installed = CardAbilitiesTruth.InstallFromJson(mutated);
            var card = Get(pool, "BL18");
            ResetCounters();
            var ctx = Ctx(pool, 1611); var ps = ctx.Players[0]; var os = ctx.Players[1];
            var e = PlaceReady(ctx, 1, 3, Body("B477_DRIFT_BL18_ENEMY", 2, 2, 20));
            var sE = e != null ? Take("enemy", e, "vulnerable") : null;
            int code, landed; var src = PlayReal(ctx, 0, card, 3, out code, out landed);
            bool ownerFalse = card != null && !W7Owns(card);
            bool legacyApplied = installed && code == RuleCodes.OK && landed == 3 && ps.Energy == 5 && e != null && Raw(e, "vulnerable") == 1 && W7RecN(e, "vulnerable") == 0 && e.TraitEffectValue("vulnerable") == 0
                                 && e.AuraKwValue("vulnerable") == 1 && TraitExec == 0 && OnlyTrait(0) && src != null && OnBoard(ps, src);
            Ok(ownerFalse && legacyApplied, "DRIFT.BL18.fallback.realPlay.oldAuraPathApplies.exclusiveOwner.traitExecZero",
                "installed=" + installed + " owner=" + W7Owns(card) + " code=" + code + " landed=" + landed + " energy=" + ps.Energy + " " + Counters() + " || enemy " + RecDetail(e, "vulnerable") + " auraKw(vulnerable)=" + (e == null ? -1 : e.AuraKwValue("vulnerable")));
            // 还原真值（finally 之前显式装回，便于同局第二拍）→ 真 Recompose → 旧层清(_auraKw=0)、W7 唯一接管
            CardAbilitiesTruth.InstallFromJson(original);
            bool ownedAgain = W7Owns(card);
            Auras.Recompose(ctx); RuleCore.PumpActionQueues(ctx);
            bool handoff = ownedAgain && e != null && IsW7Record(e, "vulnerable", 1, "BL18", src != null ? src.Name : "?") && e.AuraKwValue("vulnerable") == 0 && SameAfter(sE, e, "vulnerable", 1) && TraitExec == 2 && OnlyTrait(2) && ProjCount(e, "vulnerable", 1, ctx) == 1 && Raw(os.Warlord, "vulnerable") == 1 && W7RecN(os.Warlord, "vulnerable") == 1 && os.Warlord.AuraKwValue("vulnerable") == 0;
            Ok(handoff, "DRIFT.BL18.restoredTruth.sameBattleRecompose.handsBackToW7.oldAuraKwZero",
                "ownedAgain=" + ownedAgain + " " + Counters() + " || enemy " + RecDetail(e, "vulnerable") + " auraKw(vulnerable)=" + (e == null ? -1 : e.AuraKwValue("vulnerable")) + " proj=" + ProjCount(e, "vulnerable", 1, ctx));
        }
        finally { CardAbilitiesTruth.InstallFromJson(original); }
    }
}
