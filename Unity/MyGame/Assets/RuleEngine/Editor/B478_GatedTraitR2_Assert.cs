// B478_GatedTraitR2_Assert.cs — 会话 478 · W8-R2「TruthAbilityGate 扩到 spirit600 / WhenEvents / at-turn / 战术正文」Editor 断言
//
// 覆盖 StructuredAbility_GatedTrait.cs 的 R2 白名单 15 行 / 15 卡（R1 的 10 行 / 3 关键词通道完全不动）：
//   · spirit  (5) ASH33 / ASH35 / ASH65 / ASH67 / ASH77 —— 真 RuleCore.PlayCard（手牌→扣能量→落场→ResolveSpiritAbility→SpiritAbilityDeferred）
//   · listener(7) AM7 / ASH66 / SAU2 / DA69 / SAU3 / TAU15 / UM81 —— 真事件广播：PlayCard→Deploy(190)、HurtForTest→CleanupDeaths→Die(90)、
//                 真 Reanimate 战术→Reanimated(570)、BroadcastWhen(GetsMarkerlight) 真广播(515)、PlayCard→Play(10 OtherCardPlayed)
//   · atturn  (2) TAU7(30 TurnStart) / TAU10(40 TurnEnd) —— 真 RuleCore.EndTurn/BeginTurn → ResolveAtTurn → AtTurnUnitJob → 出队执行体
//   · tactic  (1) Heliotrophos 70199… —— 真 RuleCore.PlayTactic → PlayTacticBodyDeferred → 本族外层分叉
// 每行另有反例：灵石不足 / 非载具·非毁灭者·敌方死亡·他人被再造·友方获标记光·非 UM8 被打出 / 非自己回合 / 无效目标。
// 未宣称行守卫：UM99 + GOF20/GOF5/GOF57/SW15 + R1 10 行 不归 R2 任何入口；DRIFT 改 live truth DTO（内存）⇒ 不认领，finally InstallFromJson 还原。
// 口径：本代理只跑 Roslyn（运行时/编辑器 0 error）+ Python 静态自检；**未运行 Unity/Editor/Player/原版**；通过与否以主对话 batchmode 实跑为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B478_GatedTraitR2_Assert.Run -quit -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B478_GatedTraitR2_Assert
{
    const string Tag = "[B478GTR2]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    static readonly string[] R2Spirit = { "ASH33", "ASH35", "ASH65", "ASH67", "ASH77" };
    static readonly string[] R2Listener = { "AM7", "ASH66", "SAU2", "DA69", "SAU3", "TAU15", "UM81" };
    static readonly string[] R2AtTurn = { "TAU7", "TAU10" };
    const string R2TacticId = "70199b6f183ec364082ca16e62f3d0cb";
    static readonly string[] R1Ids = { "AM19", "ASH70", "DA21", "GOF7", "GOF89", "GSC20", "SAU15", "SW22", "TAU18", "TAU72" };
    static readonly string[] GuardIds = { "GOF20", "GOF5", "GOF57", "SW15", "UM99" };
    static readonly string[] AllKinds = { WhenEventKind.Deploy, WhenEventKind.Play, WhenEventKind.Die, WhenEventKind.Reanimated, WhenEventKind.GetsMarkerlight };
    static readonly string[] AllPhases = { "turn_start", "turn_end" };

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

    static CardDef Tactic(string id, string desc, int cost)
    {
        var c = new CardDef(id, id, "tactic", desc, "common", "Test", cost, 0, 0, 0, null);
        c.AttachCardType(CardDef.CardTypeTactic);
        return c;
    }

    /// <summary>真实 NewBattle 夹具（同 B473 波4 / B477GT）：测试督军 + 指定阵营；清空起手后垫 24 张白板牌防空牌库疲劳。</summary>
    static BattleContext Ctx(List<CardDef> pool, int seed, string faction0 = "Test", string faction1 = "Test", int blanks = 24)
    {
        var d0 = new List<CardDef> { new CardDef("B478_HERO0", "Hero0", "hero", "", null, faction0, 0, 2, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B478_HERO1", "Hero1", "hero", "", null, faction1, 0, 2, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        if (blanks > 0)
        {
            var blank = new CardDef("B478_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
            for (int p = 0; p < 2; p++) for (int i = 0; i < blanks; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(blank));
        }
        return ctx;
    }

    static void EnterFirstTurn(BattleContext ctx)
    {
        int guard = 0;
        while ((ctx.Turn != 1 || ctx.Active != 0) && guard++ < 8)
        {
            if (ctx.Turn == 0) RuleCore.BeginTurn(ctx);
            else { RuleCore.EndTurn(ctx); RuleCore.BeginTurn(ctx); }
        }
    }

    static UnitState PlaceReady(BattleContext ctx, int p, int slot, CardDef card)
    {
        if (ctx == null || card == null || !BoardSpec.IsValid(slot) || slot == BoardSpec.WarlordSlot || ctx.Players[p].Board[slot] != null) return null;
        var u = new UnitState(ctx.NewInstance(card), false) { Exhausted = false };
        u.DeployedTurn = ctx.Turn; u.PlayOrder = ctx.TakePlayOrder(); u.SetOwnerSeat(p);
        ctx.Players[p].Board[slot] = u;
        return u;
    }

    static int PlayFromHand(BattleContext ctx, int p, CardDef card, int slot, out int landed, out UnitState unit)
    {
        landed = -1; unit = null;
        if (ctx == null || card == null) return -999;
        var ps = ctx.Players[p];
        // 会话478 首跑实证：EnterFirstTurn 的 BeginTurn 把能量重置回小额，listener 夹（AM7/ASH66/UM81…）直接调本助手 ⇒
        // PlayCard 返 code=2（ErrCost 能量不足），结构化闸根本没被触发。这里按卡价垫足（Spirit 正/反例不走本助手，仍自设 20 并断言扣费）。
        if (ps.Energy < card.Cost + 10) { ps.Energy = card.Cost + 20; ps.MaxEnergy = Mathf.Max(ps.MaxEnergy, ps.Energy); }
        ps.Hand.Add(ctx.NewInstance(card));
        int hi = ps.Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, p, hi, slot, out landed);
        RuleCore.PumpActionQueues(ctx);
        unit = landed >= 0 && landed < BoardSpec.Size ? ps.Board[landed] : null;
        return code;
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

    static void ResetCounters()
    {
        RuleCore.ResetStructuredPilotForTest();
        RuleCore.ResetStructuredDamageHealForTest();
        RuleCore.ResetStructuredDamageHealWave4ForTest();
        RuleCore.ResetStructuredDrawDeckForTest();
        RuleCore.ResetStructuredStatCostBuffForTest();
        RuleCore.ResetStructuredTimedStatBuffForTest();
        RuleCore.ResetStructuredCostBuffForTest();
        RuleCore.ResetStructuredTalentGrantForTest();
        RuleCore.ResetStructuredTraitBuffForTest();
        RuleCore.ResetStructuredGatedTraitForTest();
        RuleCore.ResetStructuredGatedTraitR2ForTest();
    }

    static int R1Exec { get { return RuleCore.StructuredGatedTraitExecutionsForTest; } }
    static int R2Exec { get { return RuleCore.StructuredGatedTraitR2ExecutionsForTest; } }
    static int R2Rej { get { return RuleCore.StructuredGatedTraitR2RejectedForTest; } }
    static int R2Unsup { get { return RuleCore.StructuredGatedTraitR2UnsupportedForTest; } }
    static int R2Applied { get { return RuleCore.StructuredGatedTraitR2AppliedTargetsForTest; } }
    static int W2Trait { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }

    static bool OtherOwnersZero()
    {
        return R1Exec == 0 && W2Trait == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0;
    }
    static string Counters()
    {
        return "r2Exec=" + R2Exec + " r2Rej=" + R2Rej + " r2Unsup=" + R2Unsup + " r2Applied=" + R2Applied + " r1Exec=" + R1Exec + " w2=" + W2Trait + " timed=" + TimedExec + " scb=" + ScbExec + " cost=" + CostExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec + " draw=" + DrawExec + " tg=" + TgExec;
    }
    static bool R2Exactly(int exec, int rej, int applied, int unsup = 0)
    {
        return R2Exec == exec && R2Rej == rej && R2Applied == applied && R2Unsup == unsup && OtherOwnersZero();
    }

    static int RawOf(UnitState u, string kw) { int v; return u != null && u.Keywords != null && u.Keywords.TryGetValue(kw, out v) ? v : 0; }
    static int RecCount(UnitState u, string kw)
    {
        if (u == null || u.TraitEffects == null) return 0; int n = 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == kw) n++; }
        return n;
    }
    static int R2Buffs(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return 0; int n = 0;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B477|", StringComparison.Ordinal)) n++; }
        return n;
    }
    static UnitState.TempBuff FirstR2Buff(UnitState u)
    {
        if (u == null || u.TempBuffs == null) return null;
        for (int i = 0; i < u.TempBuffs.Count; i++) { var b = u.TempBuffs[i]; if (b != null && !string.IsNullOrEmpty(b.Src) && b.Src.StartsWith("B477|", StringComparison.Ordinal)) return b; }
        return null;
    }
    static int TriggerSignals(BattleContext ctx, string cardName, string keyword)
    {
        if (ctx == null || ctx.Signals == null) return 0; int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++) { var e = ctx.Signals[i]; if (e != null && e.Kind == EvtKind.Trigger && e.CardId == cardName && e.Keyword == keyword) n++; }
        return n;
    }
    static string KwStr(UnitState u)
    {
        if (u == null || u.Keywords == null) return "null";
        var parts = new List<string>();
        foreach (var kv in u.Keywords) parts.Add(kv.Key + "=" + kv.Value);
        parts.Sort(StringComparer.Ordinal);
        return "[" + string.Join(",", parts.ToArray()) + "]";
    }

    // ==================================================================
    //  DATA
    // ==================================================================
    static bool AnyR2Owns(CardDef card)
    {
        if (RuleCore.StructuredGatedTraitR2OwnsSpiritForTest(card)) return true;
        if (RuleCore.StructuredGatedTraitR2OwnsTacticForTest(card)) return true;
        for (int i = 0; i < AllKinds.Length; i++) if (RuleCore.StructuredGatedTraitR2OwnsListenerForTest(card, AllKinds[i])) return true;
        for (int i = 0; i < AllPhases.Length; i++) if (RuleCore.StructuredGatedTraitR2OwnsAtTurnForTest(card, AllPhases[i])) return true;
        return false;
    }

    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        var snaps = RuleCore.StructuredGatedTraitR2SnapshotsForTest();
        Ok(RuleCore.StructuredGatedTraitR2CountForTest == 15 && snaps != null && snaps.Length == 15, "DATA.r2.count15", "count=" + RuleCore.StructuredGatedTraitR2CountForTest);
        Ok(RuleCore.StructuredGatedTraitCountForTest == 10 && RuleCore.StructuredGatedTraitSnapshotsForTest().Length == 10, "DATA.r1.countStill10.untouched", "r1Count=" + RuleCore.StructuredGatedTraitCountForTest);
        int nSpirit = 0, nListener = 0, nAt = 0, nTactic = 0, nRaw = 0, nCanon = 0, nOwn = 0, nDisjoint = 0, nTrait = 0;
        var r2ids = new HashSet<string>(RuleCore.StructuredGatedTraitR2IdsForTest(), StringComparer.Ordinal);
        var r1ids = new HashSet<string>(RuleCore.StructuredGatedTraitIdsForTest(), StringComparer.Ordinal);
        var sb = new System.Text.StringBuilder();
        foreach (var s in snaps)
        {
            if (s.Channel == "spirit") nSpirit++; else if (s.Channel == "listener") nListener++; else if (s.Channel == "atturn") nAt++; else if (s.Channel == "tactic") nTactic++;
            if (originalTruth != null && originalTruth.Contains("\"id\":\"" + s.CardId + "\"")) nRaw++;
            var card = Get(pool, s.CardId);
            var tc = CardAbilitiesTruth.Find(s.CardId);
            string gc = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? RuleCore.StructuredGatedTraitGateCanonForTest(tc.abilities[0]) : null;
            string lc = tc != null && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 1 ? RuleCore.StructuredGatedTraitLogicCanonForTest(tc.abilities[0].logic[0]) : null;
            bool canon = gc == s.GateCanon && lc == s.LogicCanon;
            if (canon) nCanon++; else sb.Append(" [" + s.CardId + " gate=" + gc + " logic=" + lc + "]");
            bool own = card != null && s.Channel == "spirit" ? RuleCore.StructuredGatedTraitR2OwnsSpiritForTest(card)
                     : s.Channel == "listener" ? RuleCore.StructuredGatedTraitR2OwnsListenerForTest(card, s.EventKind)
                     : s.Channel == "atturn" ? RuleCore.StructuredGatedTraitR2OwnsAtTurnForTest(card, s.Phase)
                     : s.Channel == "tactic" && RuleCore.StructuredGatedTraitR2OwnsTacticForTest(card);
            if (own) nOwn++;
            if (!r1ids.Contains(s.CardId) && card != null && s.TraitKey != null && CardDef.DefinedTraitName(s.TraitNumber) == ExpectedEnumName(s.TraitKey)) nTrait++;
            if (!r1ids.Contains(s.CardId)) nDisjoint++;
        }
        Ok(r2ids.Count == 15 && r1ids.Count == 10 && nDisjoint == 15, "DATA.r2.ids.disjointFromR1");
        Ok(nSpirit == 5 && nListener == 7 && nAt == 2 && nTactic == 1, "DATA.r2.channelCounts", "spirit=" + nSpirit + " listener=" + nListener + " atturn=" + nAt + " tactic=" + nTactic);
        Ok(nRaw == 15, "DATA.rawTruth.containsAll15Ids", "n=" + nRaw);
        Ok(nCanon == 15, "DATA.r2.liveTruthDtoCanonicalEqualsSnapshot.all15", "n=" + nCanon + sb.ToString());
        Ok(nOwn == 15, "DATA.r2.ownsOnlyDeclaredEntry.all15", "n=" + nOwn);
        Ok(nTrait == 15, "DATA.r2.traitKeyMatchesDefinedTraitName.all15", "n=" + nTrait);

        // 会话478 首跑实证：覆盖核对必须在所有用例跑完之后做（旧码在 SectionData 里当场 Coverage ⇒ Covered 必为空 ⇒ 15 行全假 GAP）。
    }

    static string ExpectedEnumName(string traitKey)
    {
        switch (traitKey)
        {
            case "bloodthirst": return "bloodThirst";
            case "huntmark": return "huntMark";
            default: return traitKey;
        }
    }

    static readonly string[] R2AllIds =
    {
        "ASH33", "ASH35", "ASH65", "ASH67", "ASH77",
        "AM7", "ASH66", "SAU2", "DA69", "SAU3", "TAU15", "UM81",
        "TAU7", "TAU10", R2TacticId,
    };
    static void CheckCoverage()
    {
        foreach (var id in R2AllIds) if (!Covered.Contains(id)) { Gap++; Debug.LogError(Tag + " GAP " + id + " 未覆盖"); }
    }

    // ==================================================================
    //  POS_SPIRIT：真 RuleCore.PlayCard（deploy 时的 UseSpiritStone 600）
    // ==================================================================
    static void SpiritCase(List<CardDef> pool, string id, string traitKey, int traitValue, int expiry)
    {
        Covered.Add(id);
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, 4100 + id.GetHashCode() % 1000);
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0];
        int tv = id == "ASH33" || id == "ASH35" || id == "ASH67" ? 3 : 1;
        int stones0 = tv + 2;
        ps.SpiritStones = stones0;
        ps.Energy = 20; ps.MaxEnergy = 20;
        int landed; UnitState carrier;
        int code = PlayFromHand(ctx, 0, card, 5, out landed, out carrier);
        int expectInternal = traitValue > 0 ? traitValue : 1;
        int raw = RawOf(carrier, traitKey);
        int recVal = carrier != null ? carrier.TraitEffectValue(traitKey) : -999;
        int recs = RecCount(carrier, traitKey);
        int buffs = R2Buffs(carrier);
        bool timingOk = true; string buffDetail = "none";
        if (expiry != 0 && carrier != null)
        {
            var b = FirstR2Buff(carrier);
            timingOk = b != null && b.IsKeyword && b.Name == traitKey && b.Value == expectInternal && b.Owner == 0 && b.TargetOwner == 0
                       && b.UntilMyNextTurn == (expiry == 2) && b.UntilOpponentNextTurn == false && b.Src == "B477|" + id;
            buffDetail = b == null ? "null" : ("name=" + b.Name + " val=" + b.Value + " owner=" + b.Owner + "/" + b.TargetOwner + " myNext=" + b.UntilMyNextTurn + " oppNext=" + b.UntilOpponentNextTurn + " src=" + b.Src);
        }
        bool ok = card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id
                  && raw == expectInternal && recVal == expectInternal && recs == 1 && buffs == (expiry != 0 ? 1 : 0) && timingOk
                  && ps.SpiritStones == 2 && ps.Energy == 20 - card.Cost && carrier.IsAlive
                  && R2Exactly(1, 0, 1);
        Ok(ok, "POS.spirit." + id + ".playCard.deployTrigger600.payTriggerValue.apply." + traitKey + "+" + expectInternal + "." + (expiry == 0 ? "perm" : expiry == 1 ? "untilEnd" : "untilStart") + ".singleOwnerOnce",
           "code=" + code + " landed=" + landed + " stones=" + ps.SpiritStones + "/" + stones0 + " energy=" + ps.Energy + "/" + (card == null ? -1 : card.Cost) + " raw(" + traitKey + ")=" + raw + " recVal=" + recVal + " recs=" + recs + " r2Buffs=" + buffs + " buff=" + buffDetail + " " + Counters());
        if (expiry == 1)
        {
            // untilEndOfTurn：本回合结束由既有 TempBuff 到期扫描撤；记录/关键词回基线（ASH65 印刷无 shuriken ⇒ 0）
            EndAndPump(ctx);
            bool exp = carrier != null && RawOf(carrier, traitKey) == 0 && carrier.TraitEffectValue(traitKey) == 0 && RecCount(carrier, traitKey) == 0 && R2Buffs(carrier) == 0;
            Ok(exp, "POS.spirit." + id + ".untilEndOfTurn.expiresAtOwnTurnEnd.backToBaseline", "afterEnd raw=" + RawOf(carrier, traitKey) + " recs=" + RecCount(carrier, traitKey) + " buffs=" + R2Buffs(carrier));
        }
        else if (expiry == 2)
        {
            // untilPlayerTurnStart：穿过 P1 整回合，到主人下个回合开始才撤
            Func<bool> active = () => RawOf(carrier, traitKey) == 1 && RecCount(carrier, traitKey) == 1 && R2Buffs(carrier) == 1;
            Func<bool> expired = () => RawOf(carrier, traitKey) == 0 && RecCount(carrier, traitKey) == 0 && R2Buffs(carrier) == 0 && carrier.TraitEffectValue(traitKey) == 0;
            bool exp = SurvivesUntilOwnerNextTurnStart(ctx, 0, active, expired);
            Ok(exp, "POS.spirit." + id + ".untilPlayerTurnStart.survivesOpponentTurn.expiresAtOwnNextTurnStart", "finalActive=" + ctx.Active + " raw=" + RawOf(carrier, traitKey) + " recs=" + RecCount(carrier, traitKey) + " buffs=" + R2Buffs(carrier));
        }
    }

    static void NegSpirit(List<CardDef> pool, string id, string traitKey)
    {
        var card = Get(pool, id);
        ResetCounters();
        var ctx = Ctx(pool, 4300 + id.GetHashCode() % 1000);
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0];
        int tv = id == "ASH33" || id == "ASH35" || id == "ASH67" ? 3 : 1;
        int stones0 = tv - 1;                      // 不足：3→2 / 1→0
        ps.SpiritStones = stones0;
        ps.Energy = 20; ps.MaxEnergy = 20;
        int landed; UnitState carrier;
        int code = PlayFromHand(ctx, 0, card, 5, out landed, out carrier);
        bool ok = card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == id
                  && RawOf(carrier, traitKey) == 0 && carrier.TraitEffectValue(traitKey) == 0 && RecCount(carrier, traitKey) == 0 && R2Buffs(carrier) == 0
                  && ps.SpiritStones == stones0 && ps.Energy == 20 - card.Cost
                  && R2Exactly(1, 1, 0, 0);
        Ok(ok, "NEG.spirit." + id + ".stonesBelowTriggerValue" + tv + ".gateReject.noCharge.noTrait.claimedOnce",
           "code=" + code + " stones=" + ps.SpiritStones + "/" + stones0 + " energy=" + ps.Energy + " raw(" + traitKey + ")=" + (carrier == null ? -9 : RawOf(carrier, traitKey)) + " recs=" + (carrier == null ? -9 : RecCount(carrier, traitKey)) + " buffs=" + (carrier == null ? -9 : R2Buffs(carrier)) + " " + Counters());
    }

    // ==================================================================
    //  POS/NEG_LISTENER：真事件广播
    // ==================================================================
    static void ListenerAm7Ash66(List<CardDef> pool)
    {
        Covered.Add("AM7"); Covered.Add("ASH66");
        // AM7 正例：真打出载具 GOF10（keyword 10 Vehicle）→ PlayCard 内 BroadcastWhen(Deploy)=OtherUnitSummoned(190)
        foreach (var row in new[] { new[] { "AM7", "flank", "0" }, new[] { "ASH66", "shuriken", "1" } })
        {
            string id = row[0], traitKey = row[1]; int tv = row[2] == "0" ? 0 : 1; int add = tv > 0 ? tv : 1;
            var card = Get(pool, id); var veh = Get(pool, "GOF10");
            ResetCounters();
            var ctx = Ctx(pool, 4500 + id.GetHashCode() % 500); EnterFirstTurn(ctx);
            var ps = ctx.Players[0];
            var carrier = PlaceReady(ctx, 0, 2, card);
            string carrierKw0 = KwStr(carrier);
            int landed; UnitState summoned;
            int code = PlayFromHand(ctx, 0, veh, 5, out landed, out summoned);
            int raw = RawOf(summoned, traitKey);
            bool ok = card != null && veh != null && carrier != null && code == RuleCodes.OK && summoned != null && summoned.Card.Id == "GOF10"
                      && raw == add && summoned.TraitEffectValue(traitKey) == add && RecCount(summoned, traitKey) == 1 && R2Buffs(summoned) == 0
                      && KwStr(carrier) == carrierKw0 && R2Exactly(1, 0, 1);
            Ok(ok, "POS.listener." + id + ".friendlyVehicleDeployed(OtherUnitSummoned190).actingGatePass.applyToActing." + traitKey + "+" + add,
               "code=" + code + " landed=" + landed + " raw(" + traitKey + ")=" + raw + " recVal=" + (summoned == null ? -99 : summoned.TraitEffectValue(traitKey)) + " recs=" + (summoned == null ? -99 : RecCount(summoned, traitKey)) + " buffs=" + (summoned == null ? -99 : R2Buffs(summoned)) + " carrierKwSame=" + (KwStr(carrier) == carrierKw0) + " " + Counters());

            // 反例：真打出非载具 UM8（Infantry）→ actingCardCriteria keywordFilter=10 不满足 ⇒ Reject，0 效果
            ResetCounters();
            var ctxN = Ctx(pool, 4600 + id.GetHashCode() % 500); EnterFirstTurn(ctxN);
            var carrierN = PlaceReady(ctxN, 0, 2, card);
            int landedN; UnitState nonVeh;
            int codeN = PlayFromHand(ctxN, 0, Get(pool, "UM8"), 5, out landedN, out nonVeh);
            bool neg = carrierN != null && codeN == RuleCodes.OK && nonVeh != null && nonVeh.Card.Id == "UM8"
                       && RawOf(nonVeh, traitKey) == 0 && nonVeh.TraitEffectValue(traitKey) == 0 && RecCount(nonVeh, traitKey) == 0 && R2Buffs(nonVeh) == 0
                       && R2Exactly(1, 1, 0, 0);
            Ok(neg, "NEG.listener." + id + ".friendlyNonVehicleDeployed(UM8).actingGateReject.noTrait.claimedOnce",
               "code=" + codeN + " raw(" + traitKey + ")=" + (nonVeh == null ? -9 : RawOf(nonVeh, traitKey)) + " recs=" + (nonVeh == null ? -9 : RecCount(nonVeh, traitKey)) + " " + Counters());
        }
    }

    static void ListenerSau2(List<CardDef> pool)
    {
        Covered.Add("SAU2");
        var card = Get(pool, "SAU2"); var des = Get(pool, "SAU3");
        // 正例：真打出带 Destroyer(frenzied 680) 的 SAU3 Flayed One → acting/target 两道 traitsFilter=680 通过 → Regeneration 1
        ResetCounters();
        var ctx = Ctx(pool, 4701); EnterFirstTurn(ctx);
        var carrier = PlaceReady(ctx, 0, 2, card);
        string carrierKw0 = KwStr(carrier);
        int landed; UnitState summoned;
        int code = PlayFromHand(ctx, 0, des, 5, out landed, out summoned);
        bool ok = card != null && des != null && carrier != null && code == RuleCodes.OK && summoned != null && summoned.Card.Id == "SAU3"
                  && RawOf(summoned, "regeneration") == 1 && summoned.TraitEffectValue("regeneration") == 1 && RecCount(summoned, "regeneration") == 1 && R2Buffs(summoned) == 0
                  && KwStr(carrier) == carrierKw0 && R2Exactly(1, 0, 1);
        Ok(ok, "POS.listener.SAU2.friendlyDestroyerDeployed(190).actingAndTargetTraits680Pass.applyRegeneration1ToActing",
           "code=" + code + " landed=" + landed + " raw(regeneration)=" + (summoned == null ? -9 : RawOf(summoned, "regeneration")) + " recVal=" + (summoned == null ? -99 : summoned.TraitEffectValue("regeneration")) + " recs=" + (summoned == null ? -99 : RecCount(summoned, "regeneration")) + " buffs=" + (summoned == null ? -99 : R2Buffs(summoned)) + " " + Counters());

        // 反例：真打出非 Destroyer 的 UM8 → traitsFilter=680 不满足 ⇒ Reject
        ResetCounters();
        var ctxN = Ctx(pool, 4702); EnterFirstTurn(ctxN);
        var carrierN = PlaceReady(ctxN, 0, 2, card);
        int landedN; UnitState nonDes;
        int codeN = PlayFromHand(ctxN, 0, Get(pool, "UM8"), 5, out landedN, out nonDes);
        bool neg = carrierN != null && codeN == RuleCodes.OK && nonDes != null && nonDes.Card.Id == "UM8"
                   && RawOf(nonDes, "regeneration") == 0 && nonDes.TraitEffectValue("regeneration") == 0 && RecCount(nonDes, "regeneration") == 0 && R2Buffs(nonDes) == 0
                   && R2Exactly(1, 1, 0, 0);
        Ok(neg, "NEG.listener.SAU2.friendlyNonDestroyerDeployed(UM8).traits680GateReject.noRegeneration.claimedOnce",
           "code=" + codeN + " raw(regeneration)=" + (nonDes == null ? -9 : RawOf(nonDes, "regeneration")) + " " + Counters());
    }

    static void ListenerDa69(List<CardDef> pool)
    {
        Covered.Add("DA69");
        var card = Get(pool, "DA69");
        // 正例：友方军队真死（HurtForTest→CleanupDeaths→BroadcastWhen(Die)=OtherUnitDeath90；targetCard=死者 subject）→ DA69 buffSelf Blast +2
        ResetCounters();
        var ctx = Ctx(pool, 4711); EnterFirstTurn(ctx);
        var carrier = PlaceReady(ctx, 0, 2, card);
        var victim = PlaceReady(ctx, 0, 5, Body("B478_DA69_ALLY_VICTIM", 1, 1, 1));
        int blast0 = RawOf(carrier, "blast");
        RuleCore.HurtForTest(ctx, victim, 99, "B478.DA69.POS"); RuleCore.PumpActionQueues(ctx);
        int raw = RawOf(carrier, "blast");
        // 注：DA69 印刷 Blast 1；血量不写死（只要求存活且未受伤）
        bool ok = card != null && carrier != null && victim != null && victim.Health <= 0 && blast0 == 1 && raw == blast0 + 2 && carrier.TraitEffectValue("blast") == 2 && RecCount(carrier, "blast") == 1 && R2Buffs(carrier) == 0 && carrier.IsAlive && carrier.Health == carrier.MaxHealth
             && R2Exactly(1, 0, 1);
        Ok(ok, "POS.listener.DA69.friendlyMinionReallyDies(OtherUnitDeath90).targetCriteriaFriendlyPass.buffSelfBlast+2",
           "blast0=" + blast0 + " raw=" + raw + " recVal=" + (carrier == null ? -99 : carrier.TraitEffectValue("blast")) + " recs=" + (carrier == null ? -99 : RecCount(carrier, "blast")) + " victimHp=" + (victim == null ? -9 : victim.Health) + " " + Counters());

        // 反例：敌方军队真死 → targetCriteria friendlyUnits=1 不满足（side 由死者卡对象归属快照带入，已摘棋盘仍判得出）⇒ Reject，DA69 不加
        ResetCounters();
        var ctxN = Ctx(pool, 4712); EnterFirstTurn(ctxN);
        var carrierN = PlaceReady(ctxN, 0, 2, card);
        var foe = PlaceReady(ctxN, 1, 5, Body("B478_DA69_ENEMY_VICTIM", 1, 1, 1));
        int blastN0 = RawOf(carrierN, "blast");
        RuleCore.HurtForTest(ctxN, foe, 99, "B478.DA69.NEG"); RuleCore.PumpActionQueues(ctxN);
        bool neg = carrierN != null && foe != null && foe.Health <= 0 && RawOf(carrierN, "blast") == blastN0 && carrierN.TraitEffectValue("blast") == 0 && RecCount(carrierN, "blast") == 0
                   && R2Exactly(1, 1, 0, 0);
        Ok(neg, "NEG.listener.DA69.enemyMinionDies.targetCriteriaFriendlyReject(deadSideFromCard).noBlast.claimedOnce",
           "blast=" + RawOf(carrierN, "blast") + "/" + blastN0 + " recs=" + (carrierN == null ? -99 : RecCount(carrierN, "blast")) + " foeHp=" + (foe == null ? -9 : foe.Health) + " " + Counters());
    }

    static UnitState FindOnBoard(BattleContext ctx, int p, CardDef card, bool livingOnly)
    {
        for (int s = 0; s < BoardSpec.Size; s++)
        {
            var u = ctx.Players[p].Board[s];
            if (u != null && ReferenceEquals(u.Card, card) && (!livingOnly || (u.IsAlive && !u.IsRemnant))) return u;
        }
        return null;
    }

    static void ListenerSau3(List<CardDef> pool)
    {
        Covered.Add("SAU3");
        var card = Get(pool, "SAU3");
        // 正例：SAU3 真死→翻面残骸（Remnant）→ 真打「Reanimate a friendly Remnant」→ BroadcastWhen(Reanimated570) 自指 → Fast 永久
        ResetCounters();
        var ctx = Ctx(pool, 4721, "Sautekh", "Sautekh"); EnterFirstTurn(ctx);
        var ps = ctx.Players[0];
        var placed = PlaceReady(ctx, 0, 5, card);
        RuleCore.HurtForTest(ctx, placed, 99, "B478.SAU3.KILL"); RuleCore.PumpActionQueues(ctx);
        var rem = ctx.Players[0].Board[5];
        bool remOk = rem != null && ReferenceEquals(rem.Card, card) && rem.IsRemnant;
        int r2Before = R2Exec;
        var raise = Tactic("B478_RAISE_A", "Reanimate a friendly Remnant", 0);
        ps.Hand.Add(ctx.NewInstance(raise)); int hi = ps.Hand.Count - 1;
        ctx.ClearSignals();
        int code = RuleCore.PlayTactic(ctx, 0, hi, -1); RuleCore.PumpActionQueues(ctx);
        UnitState back = FindOnBoard(ctx, 0, card, true);
        int raw = RawOf(back, "fast");
        int sig = TriggerSignals(ctx, card != null ? card.Name : "?", "Reanimated");
        bool ok = card != null && remOk && code == RuleCodes.OK && back != null && back.IsAlive && !back.IsRemnant
                  && raw == 1 && back.TraitEffectValue("fast") == 1 && RecCount(back, "fast") == 1 && R2Buffs(back) == 0 && sig == 1
                  && R2Exactly(1, 0, 1);
        Ok(ok, "POS.listener.SAU3.reallyReanimated(570 self).targetCriteriaTa20SelfPass.buffSelfFastPermanent.triggerEventOnce",
           "killSignalR2Before=" + r2Before + " remOk=" + remOk + " code=" + code + " back=" + (back != null) + " raw(fast)=" + raw + " recVal=" + (back == null ? -99 : back.TraitEffectValue("fast")) + " recs=" + (back == null ? -99 : RecCount(back, "fast")) + " ReanimatedSig=" + sig + " " + Counters());

        // 反例：另一个 Remnant（SAU12）被真再造；SAU3 只是旁观者 → truth targetCriteria ta20 self 不满足 ⇒ Reject，SAU3 不得 Fast
        ResetCounters();
        var ctxN = Ctx(pool, 4722, "Sautekh", "Sautekh"); EnterFirstTurn(ctxN);
        var psN = ctxN.Players[0];
        var watcher = PlaceReady(ctxN, 0, 6, card);
        int fast0 = RawOf(watcher, "fast");
        var otherDef = Get(pool, "SAU12");
        var other = PlaceReady(ctxN, 0, 5, otherDef);
        RuleCore.HurtForTest(ctxN, other, 99, "B478.SAU3.OTHER_KILL"); RuleCore.PumpActionQueues(ctxN);
        var otherRem = ctxN.Players[0].Board[5];
        bool otherRemOk = otherRem != null && otherRem.IsRemnant;
        var raiseN = Tactic("B478_RAISE_B", "Reanimate a friendly Remnant", 0);
        psN.Hand.Add(ctxN.NewInstance(raiseN)); int hiN = psN.Hand.Count - 1;
        ctxN.ClearSignals();
        int codeN = RuleCore.PlayTactic(ctxN, 0, hiN, -1); RuleCore.PumpActionQueues(ctxN);
        UnitState otherBack = FindOnBoard(ctxN, 0, otherDef, true);
        bool neg = card != null && otherDef != null && watcher != null && otherRemOk && otherBack != null && codeN == RuleCodes.OK
                   && RawOf(watcher, "fast") == fast0 && watcher.TraitEffectValue("fast") == 0 && RecCount(watcher, "fast") == 0 && R2Buffs(watcher) == 0
                   && R2Exactly(1, 1, 0, 0);
        Ok(neg, "NEG.listener.SAU3.otherUnitReanimated.targetTa20SelfReject.watcherGetsNoFast.claimedOnce",
           "otherRemOk=" + otherRemOk + " otherBack=" + (otherBack != null) + " code=" + codeN + " watcherFast=" + RawOf(watcher, "fast") + "/" + fast0 + " recs=" + (watcher == null ? -99 : RecCount(watcher, "fast")) + " " + Counters());
    }

    static void ListenerTau15(List<CardDef> pool)
    {
        Covered.Add("TAU15");
        var card = Get(pool, "TAU15");
        // 正例：敌方单位真获 Markerlight（真广播 BroadcastWhen(GetsMarkerlight)=UnitReceivesMarkerlight515，subject=获得者）→ TAU15 buffSelf Long Range +1
        ResetCounters();
        var ctx = Ctx(pool, 4731); EnterFirstTurn(ctx);
        var carrier = PlaceReady(ctx, 0, 2, card);
        var foe = PlaceReady(ctx, 1, 5, Body("B478_TAU15_ENEMY", 1, 1, 6));
        int lr0 = RawOf(carrier, "longrange");
        ctx.ClearSignals();
        RuleCore.BroadcastWhen(ctx, WhenEventKind.GetsMarkerlight, 1, foe.Card, subject: foe);
        RuleCore.PumpActionQueues(ctx);
        int raw = RawOf(carrier, "longrange");
        int sig = TriggerSignals(ctx, card != null ? card.Name : "?", "UnitReceivesMarkerlight");
        bool ok = card != null && carrier != null && foe != null && lr0 >= 1 && raw == lr0 + 1 && carrier.TraitEffectValue("longrange") == 1 && RecCount(carrier, "longrange") == 1 && R2Buffs(carrier) == 0
                  && RawOf(foe, "markerlight") == 0 && sig == 1 && R2Exactly(1, 0, 1);
        Ok(ok, "POS.listener.TAU15.enemyGainsMarkerlight(515).targetCriteriaEnemyPass.buffSelfLongRange+1.triggerEventOnce",
           "lr0=" + lr0 + " raw(longrange)=" + raw + " recVal=" + (carrier == null ? -99 : carrier.TraitEffectValue("longrange")) + " recs=" + (carrier == null ? -99 : RecCount(carrier, "longrange")) + " sig=" + sig + " " + Counters());

        // 反例：友方单位获 Markerlight → targetCriteria enemyUnits=1 不满足 ⇒ Reject，不加 Long Range，不发 UnitReceivesMarkerlight 触发事件
        ResetCounters();
        var ctxN = Ctx(pool, 4732); EnterFirstTurn(ctxN);
        var carrierN = PlaceReady(ctxN, 0, 2, card);
        var ally = PlaceReady(ctxN, 0, 5, Body("B478_TAU15_ALLY", 1, 1, 6));
        int lrN0 = RawOf(carrierN, "longrange");
        ctxN.ClearSignals();
        RuleCore.BroadcastWhen(ctxN, WhenEventKind.GetsMarkerlight, 0, ally.Card, subject: ally);
        RuleCore.PumpActionQueues(ctxN);
        int sigN = TriggerSignals(ctxN, card != null ? card.Name : "?", "UnitReceivesMarkerlight");
        bool neg = carrierN != null && ally != null && RawOf(carrierN, "longrange") == lrN0 && carrierN.TraitEffectValue("longrange") == 0 && RecCount(carrierN, "longrange") == 0 && sigN == 0
                   && R2Exactly(1, 1, 0, 0);
        Ok(neg, "NEG.listener.TAU15.friendlyGainsMarkerlight.targetCriteriaEnemyReject.noLongRange.noTriggerEvent.claimedOnce",
           "longrange=" + RawOf(carrierN, "longrange") + "/" + lrN0 + " recs=" + (carrierN == null ? -99 : RecCount(carrierN, "longrange")) + " sig=" + sigN + " " + Counters());
    }

    static void ListenerUm81(List<CardDef> pool)
    {
        Covered.Add("UM81");
        var card = Get(pool, "UM81"); var um8 = Get(pool, "UM8");
        // 正例：UM81 在场，真打出 UM8 Eliminator → PlayCard 内 BroadcastWhen(Play)=OtherCardPlayed(10)，acting=被打出的 UM8 → Stealth +1
        ResetCounters();
        var ctx = Ctx(pool, 4741); EnterFirstTurn(ctx);
        var carrier = PlaceReady(ctx, 0, 2, card);
        string carrierKw0 = KwStr(carrier);
        ctx.ClearSignals();
        int landed; UnitState played;
        int code = PlayFromHand(ctx, 0, um8, 5, out landed, out played);
        int raw = RawOf(played, "stealth");
        int sigPlay = TriggerSignals(ctx, card != null ? card.Name : "?", "OtherCardPlayed");
        bool ok = card != null && um8 != null && carrier != null && code == RuleCodes.OK && played != null && played.Card.Id == "UM8"
                  && raw == 1 && played.TraitEffectValue("stealth") == 1 && RecCount(played, "stealth") == 1 && R2Buffs(played) == 0 && KwStr(carrier) == carrierKw0
                  && sigPlay == 1 && R2Exactly(1, 0, 1);
        Ok(ok, "POS.listener.UM81.realPlayUM8(OtherCardPlayed10).actingFilterUM8Pass.applyStealthToPlayedOnce.legacyDeployAliasSuppressed",
           "code=" + code + " landed=" + landed + " raw(stealth)=" + raw + " recVal=" + (played == null ? -99 : played.TraitEffectValue("stealth")) + " recs=" + (played == null ? -99 : RecCount(played, "stealth")) + " OtherCardPlayedSig=" + sigPlay + " " + Counters());

        // 反例：真打出别的友方随从 GOF10 → actingCardCriteria filterSpecificCards=["UM8"] 不满足 ⇒ Reject，不加 Stealth；Deploy 别名同样让路
        ResetCounters();
        var ctxN = Ctx(pool, 4742); EnterFirstTurn(ctxN);
        var carrierN = PlaceReady(ctxN, 0, 2, card);
        int landedN; UnitState other;
        int codeN = PlayFromHand(ctxN, 0, Get(pool, "GOF10"), 5, out landedN, out other);
        bool neg = carrierN != null && codeN == RuleCodes.OK && other != null && other.Card.Id == "GOF10"
                   && RawOf(other, "stealth") == 0 && other.TraitEffectValue("stealth") == 0 && RecCount(other, "stealth") == 0 && R2Buffs(other) == 0
                   && R2Exactly(1, 1, 0, 0);
        Ok(neg, "NEG.listener.UM81.realPlayNonUM8(GOF10).actingFilterReject.noStealth.claimedOnce",
           "code=" + codeN + " raw(stealth)=" + (other == null ? -9 : RawOf(other, "stealth")) + " recs=" + (other == null ? -99 : RecCount(other, "stealth")) + " " + Counters());
    }

    // ==================================================================
    //  POS/NEG_ATTURN
    // ==================================================================
    static void Tau7Cases(List<CardDef> pool)
    {
        Covered.Add("TAU7");
        var card = Get(pool, "TAU7");
        // 正例 + 对手回合反例：P0 拥有 TAU7。P1 回合开始 → boardCriteria playerTurn=Self Reject、不触发；P0 下回合开始 → Pass、只对敌方督军 Markerlight +1。
        ResetCounters();
        var ctx = Ctx(pool, 4801); EnterFirstTurn(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 2, card);
        int foeHp0 = os.Warlord.Health; int mlFoe0 = RawOf(os.Warlord, "markerlight"); int mlOwn0 = RawOf(carrier, "markerlight");
        ctx.ClearSignals();
        EndAndPump(ctx);                              // P0 turn_end：不是 TAU7 的 TurnStart
        bool noEnd = R2Exec == 0 && RawOf(os.Warlord, "markerlight") == mlFoe0;
        BeginAndPump(ctx);                            // P1 turn_start：不是主人回合 ⇒ 闸 Reject
        bool activeP1 = ctx.Active == 1;
        int execAtP1 = R2Exec, rejAtP1 = R2Rej, appliedAtP1 = R2Applied;
        bool noP1 = RawOf(os.Warlord, "markerlight") == mlFoe0 && RawOf(carrier, "markerlight") == mlOwn0 && execAtP1 == 1 && rejAtP1 == 1 && appliedAtP1 == 0
                    && TriggerSignals(ctx, card != null ? card.Name : "?", "TurnStart") == 0;
        EndAndPump(ctx);                              // P1 turn_end
        BeginAndPump(ctx);                            // P0 turn_start：Pass → 入作业 → 出队执行
        int rawFoe = RawOf(os.Warlord, "markerlight");
        bool pass = activeP1 && rawFoe == mlFoe0 + 1 && os.Warlord.TraitEffectValue("markerlight") == 1 && RecCount(os.Warlord, "markerlight") == 1 && R2Buffs(os.Warlord) == 0
                    && RawOf(carrier, "markerlight") == mlOwn0 && carrier.TraitEffectValue("markerlight") == 0 && os.Warlord.Health == foeHp0
                    && TriggerSignals(ctx, card != null ? card.Name : "?", "TurnStart") == 1
                    && R2Exactly(2, 1, 1);
        Ok(card != null && carrier != null && noEnd && noP1 && pass,
           "POS+NEG.atturn.TAU7.turnStart30.boardPlayerTurnSelf.enemyTurnReject.ownTurnPass.giveMarkerlight1ToOnlyEnemyHero.turnStartEventOnce",
           "noEnd=" + noEnd + " activeP1=" + activeP1 + " atP1(exec,rej,applied)=" + execAtP1 + "/" + rejAtP1 + "/" + appliedAtP1 + " foeMl=" + rawFoe + "/" + mlFoe0 + " foeRecVal=" + (os.Warlord == null ? -99 : os.Warlord.TraitEffectValue("markerlight")) + " ownMl=" + RawOf(carrier, "markerlight") + "/" + mlOwn0 + " sig=" + TriggerSignals(ctx, card != null ? card.Name : "?", "TurnStart") + " " + Counters());
    }

    static void Tau7Random(List<CardDef> pool)
    {
        var card = Get(pool, "TAU7");
        bool allOk = true; int bad = 0; var picks = new List<string>();
        for (int seed = 0; seed < 16; seed++)
        {
            ResetCounters();
            var ctx = Ctx(pool, 4810 + seed); EnterFirstTurn(ctx);
            var ps = ctx.Players[0]; var os = ctx.Players[1];
            var carrier = PlaceReady(ctx, 0, 2, card);
            var m1 = PlaceReady(ctx, 1, 1, Body("B478_TAU7_E1_" + seed, 1, 1, 5));
            var m2 = PlaceReady(ctx, 1, 2, Body("B478_TAU7_E2_" + seed, 1, 1, 5));
            var m3 = PlaceReady(ctx, 1, 6, Body("B478_TAU7_E3_" + seed, 1, 1, 5));
            if (carrier == null || m1 == null || m2 == null || m3 == null) { allOk = false; bad++; continue; }
            int[] before = { RawOf(os.Warlord, "markerlight"), RawOf(m1, "markerlight"), RawOf(m2, "markerlight"), RawOf(m3, "markerlight") };
            EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
            int[] after = { RawOf(os.Warlord, "markerlight"), RawOf(m1, "markerlight"), RawOf(m2, "markerlight"), RawOf(m3, "markerlight") };
            int hits = 0; string who = "";
            for (int i = 0; i < 4; i++) { int d = after[i] - before[i]; if (d == 1) { hits++; who = i == 0 ? "HERO" : ("M" + i); } else if (d != 0) { hits = -99; } }
            bool ok = hits == 1 && RawOf(carrier, "markerlight") == 0 && R2Exec == 2 && R2Rej == 1 && R2Applied == 1 && OtherOwnersZero();
            if (!ok) { allOk = false; bad++; }
            if (hits == 1) picks.Add(who + "@" + seed);
        }
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in picks) distinct.Add(p.Substring(0, p.IndexOf('@')));
        Ok(allOk, "POS.atturn.TAU7.random.enemyHeroOrMinions.cond220Excluded.maxTargets1.exactlyOnePerOwnTurnStart.16seeds", "picks=" + string.Join(",", picks.ToArray()) + " bad=" + bad);
        Ok(distinct.Count >= 2, "POS.atturn.TAU7.random.variedAcrossSeeds.usesContextRng", "distinct=[" + string.Join(",", new List<string>(distinct).ToArray()) + "] picks=" + picks.Count);
    }

    /// <summary>只读诊断：把 ctx.Events 里 W8R2 的结构化日志尾几条拼出来（断言红时定位是目标解算空还是落状态失败）。</summary>
    static string CtxW8Tail(BattleContext ctx, int max)
    {
        if (ctx == null || ctx.Events == null) return "<noctx>";
        var hits = new List<string>();
        for (int i = 0; i < ctx.Events.Count; i++) { var s = ctx.Events[i] as string; if (s != null && (s.Contains("W8R2") || s.Contains("W8-R2") || s.Contains("AtTurn"))) hits.Add(s); }
        int from = Math.Max(0, hits.Count - max);
        return string.Join(" || ", hits.GetRange(from, hits.Count - from).ToArray());
    }
    static void Tau10Cases(List<CardDef> pool)
    {
        Covered.Add("TAU10");
        var card = Get(pool, "TAU10");
        // 正例（单合格目标）：TAU10 在 P0 slot2；相邻 slot1 只有一个友方随从 → 自己回合末必给它 Stealth +1
        ResetCounters();
        var ctx = Ctx(pool, 4821); EnterFirstTurn(ctx);
        var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 1, Body("B478_TAU10_ALLY1", 1, 1, 5));
        int carrierStealth0 = RawOf(carrier, "stealth"); int heroStealth0 = RawOf(ps.Warlord, "stealth");
        ctx.ClearSignals();
        EndAndPump(ctx);
        int raw = RawOf(ally, "stealth");
        int sig = TriggerSignals(ctx, card != null ? card.Name : "?", "TurnEnd");
        bool ok = card != null && carrier != null && ally != null && raw == 1 && ally.TraitEffectValue("stealth") == 1 && RecCount(ally, "stealth") == 1 && R2Buffs(ally) == 0
                  && RawOf(carrier, "stealth") == carrierStealth0 && RawOf(ps.Warlord, "stealth") == heroStealth0 && sig == 1 && R2Exactly(1, 0, 1);
        Ok(ok, "POS.atturn.TAU10.turnEnd40.boardPlayerTurnSelf.adjacentFriendlyMinionNoStealth.giveStealth1.turnEndEventOnce",
           "raw(stealth)=" + raw + " recVal=" + (ally == null ? -99 : ally.TraitEffectValue("stealth")) + " recs=" + (ally == null ? -99 : RecCount(ally, "stealth")) + " carrierStealth=" + RawOf(carrier, "stealth") + "/" + carrierStealth0 + " sig=" + sig + " " + Counters() + " | ctxW8=" + CtxW8Tail(ctx, 6));

        // 反例：排除已有 Stealth 的相邻友军（traitsFilter=70 excludeTrait=1）：slot1 是已带 Stealth 的友军，slot3 是无 Stealth 友军 ⇒ 只能给 slot3
        ResetCounters();
        var ctxE = Ctx(pool, 4822); EnterFirstTurn(ctxE);
        var carrierE = PlaceReady(ctxE, 0, 2, card);
        var hasStealth = PlaceReady(ctxE, 0, 1, Body("B478_TAU10_ALREADY_STEALTH", 1, 1, 5));
        hasStealth.AddKeyword(KeywordTable.Stealth, 1);
        var plain = PlaceReady(ctxE, 0, 3, Body("B478_TAU10_PLAIN", 1, 1, 5));
        int hs0 = RawOf(hasStealth, "stealth");
        EndAndPump(ctxE);
        bool exOk = carrierE != null && hasStealth != null && plain != null && hs0 == 1 && RawOf(hasStealth, "stealth") == hs0 && hasStealth.TraitEffectValue("stealth") == 0 && RecCount(hasStealth, "stealth") == 0
                    && RawOf(plain, "stealth") == 1 && plain.TraitEffectValue("stealth") == 1 && RecCount(plain, "stealth") == 1 && R2Exactly(1, 0, 1);
        Ok(exOk, "POS.atturn.TAU10.excludeTrait70.alreadyStealthedAdjacentAllyNotRetargeted.plainAdjacentAllyGetsStealth1",
           "alreadyStealth=" + RawOf(hasStealth, "stealth") + "/" + hs0 + " plain=" + RawOf(plain, "stealth") + " recs=" + (plain == null ? -99 : RecCount(plain, "stealth")) + " " + Counters());

        // 反例：对手回合末（P1 EndTurn，TAU10 属于 P0）→ boardCriteria playerTurn=Self Reject，新放的无 Stealth 相邻友军不得 Stealth
        ResetCounters();
        var ctxN = Ctx(pool, 4823); EnterFirstTurn(ctxN);
        var carrierN = PlaceReady(ctxN, 0, 2, card);
        EndAndPump(ctxN);                 // P0 回合末：无合格目标（相邻无随从）⇒ 认领 Pass、0 命中
        int exec1 = R2Exec, applied1 = R2Applied;
        BeginAndPump(ctxN);               // 轮到 P1
        var lateAlly = PlaceReady(ctxN, 0, 1, Body("B478_TAU10_LATE_ALLY", 1, 1, 5));
        EndAndPump(ctxN);                 // P1 回合末：闸 Reject
        bool neg = carrierN != null && lateAlly != null && ctxN.Active == 0 && exec1 == 1 && applied1 == 0   // 会话478首跑订正：P1 EndTurn 走完后 Active 已交回 P0(=0)；旧夹具误写 ==1（Reject 发生在 P1 回合末那一拍，r2Rej=1 已证）
                   && RawOf(lateAlly, "stealth") == 0 && lateAlly.TraitEffectValue("stealth") == 0 && RecCount(lateAlly, "stealth") == 0
                   && R2Exactly(2, 1, 0);
        Ok(neg, "NEG.atturn.TAU10.opponentTurnEnd.boardPlayerTurnSelfReject.noTrait.claimedOnce",
           "afterOwnEnd(exec,applied)=" + exec1 + "/" + applied1 + " active=" + ctxN.Active + " lateAllyStealth=" + RawOf(lateAlly, "stealth") + " " + Counters());
    }

    static void Tau10Random(List<CardDef> pool)
    {
        var card = Get(pool, "TAU10");
        bool allOk = true; int bad = 0; var picks = new List<string>();
        for (int seed = 0; seed < 16; seed++)
        {
            ResetCounters();
            var ctx = Ctx(pool, 4840 + seed); EnterFirstTurn(ctx);
            var carrier = PlaceReady(ctx, 0, 2, card);
            var a = PlaceReady(ctx, 0, 1, Body("B478_TAU10_R1_" + seed, 1, 1, 5));   // dense idx2（外邻）
            var b = PlaceReady(ctx, 0, 3, Body("B478_TAU10_R3_" + seed, 1, 1, 5));   // dense idx0（外邻）
            if (carrier == null || a == null || b == null) { allOk = false; bad++; continue; }
            EndAndPump(ctx);
            int ra = RawOf(a, "stealth"), rb = RawOf(b, "stealth");
            bool ok = (ra == 1 && rb == 0) || (ra == 0 && rb == 1);
            ok = ok && R2Exec == 1 && R2Rej == 0 && R2Applied == 1 && OtherOwnersZero();
            if (!ok) { allOk = false; bad++; }
            if (ra + rb == 1) picks.Add((ra == 1 ? "slot1" : "slot3") + "@" + seed);
        }
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in picks) distinct.Add(p.Substring(0, p.IndexOf('@')));
        Ok(allOk, "POS.atturn.TAU10.random.twoAdjacentEligibleAllies.maxTargets1.exactlyOneGetsStealth1.16seeds", "picks=" + string.Join(",", picks.ToArray()) + " bad=" + bad);
        Ok(distinct.Count >= 2, "POS.atturn.TAU10.random.variedAcrossSeeds.usesContextRng", "distinct=[" + string.Join(",", new List<string>(distinct).ToArray()) + "] picks=" + picks.Count);
    }

    // ==================================================================
    //  POS/NEG_TACTIC：Heliotrophos
    // ==================================================================
    static void TacticCases(List<CardDef> pool)
    {
        Covered.Add(R2TacticId);
        var card = Get(pool, R2TacticId);
        ResetCounters();
        var ctx = Ctx(pool, 4901); EnterFirstTurn(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        var target = PlaceReady(ctx, 0, 2, Get(pool, "AM7"));
        var bystander = PlaceReady(ctx, 0, 1, Body("B478_HELIO_BYSTANDER", 1, 1, 5));
        var enemy = PlaceReady(ctx, 1, 5, Body("B478_HELIO_ENEMY", 1, 1, 5));
        int blastT0 = RawOf(target, "blast"), blastB0 = RawOf(bystander, "blast"), blastE0 = RawOf(enemy, "blast");
        ps.Energy = 20; ps.MaxEnergy = 20;
        ps.Hand.Add(ctx.NewInstance(card)); int hi = ps.Hand.Count - 1;
        int code = RuleCore.PlayTactic(ctx, 0, hi, 2); RuleCore.PumpActionQueues(ctx);
        int blastT = RawOf(target, "blast"), blastB = RawOf(bystander, "blast"), blastE = RawOf(enemy, "blast");
        var buff = FirstR2Buff(target);
        bool timing = buff != null && buff.IsKeyword && buff.Name == "blast" && buff.Value == 1 && buff.Owner == 0 && buff.TargetOwner == 0 && !buff.UntilMyNextTurn && !buff.UntilOpponentNextTurn && buff.Src == "B477|" + R2TacticId;
        bool ok = card != null && target != null && bystander != null && enemy != null && code == RuleCodes.OK
                  && blastT0 == 0 && blastT == 1 && target.TraitEffectValue("blast") == 1 && RecCount(target, "blast") == 1 && R2Buffs(target) == 1 && timing
                  && blastB == blastB0 && bystander.TraitEffectValue("blast") == 0 && RecCount(bystander, "blast") == 0 && R2Buffs(bystander) == 0
                  && blastE == blastE0 && enemy.TraitEffectValue("blast") == 0 && RecCount(enemy, "blast") == 0 && R2Buffs(enemy) == 0
                  && R2Exactly(1, 0, 1);
        Ok(ok, "POS.tactic.Heliotrophos.realPlayTactic.trigger0SkipContext50.ca30Ta30Chosen.abilityContextNonGate.untilEndOfTurnBlast+1.onlyChosen",
           "code=" + code + " targetBlast=" + blastT + "/" + blastT0 + " recVal=" + (target == null ? -99 : target.TraitEffectValue("blast")) + " recs=" + (target == null ? -99 : RecCount(target, "blast")) + " r2Buffs=" + (target == null ? -99 : R2Buffs(target)) + " timing=" + timing + " bystander=" + blastB + "/" + blastB0 + " enemy=" + blastE + "/" + blastE0 + " " + Counters());
        // 到期：untilEndOfTurn 回合末由既有 TempBuff 扫描撤 → 回基线（AM7 印刷无 blast ⇒ 0）
        EndAndPump(ctx);
        bool expired = target != null && RawOf(target, "blast") == 0 && target.TraitEffectValue("blast") == 0 && RecCount(target, "blast") == 0 && R2Buffs(target) == 0;
        Ok(expired, "POS.tactic.Heliotrophos.untilEndOfTurn.expiresAtTurnEnd.backToBaseline", "afterEnd blast=" + (target == null ? -9 : RawOf(target, "blast")) + " recs=" + (target == null ? -99 : RecCount(target, "blast")) + " buffs=" + (target == null ? -99 : R2Buffs(target)));

        // 反例：无效目标（null / 残骸 / 阵亡）经同一战术执行体 ⇒ 认领但不施加（闸恒 Pass；GtApplyTraitCore 拒收）
        ResetCounters();
        var ctxN = Ctx(pool, 4902); EnterFirstTurn(ctxN);
        var psN = ctxN.Players[0];
        var dead = PlaceReady(ctxN, 0, 2, Body("B478_HELIO_DEAD", 1, 1, 1)); dead.Health = 0;
        var rem = PlaceReady(ctxN, 0, 3, Body("B478_HELIO_REMNANT", 1, 1, 5)); rem.IsRemnant = true;
        bool claimedNull = RuleCore.StructuredGatedTraitR2TacticBodyProbeForTest(ctxN, 0, card, null);
        bool claimedDead = RuleCore.StructuredGatedTraitR2TacticBodyProbeForTest(ctxN, 0, card, dead);
        bool claimedRem = RuleCore.StructuredGatedTraitR2TacticBodyProbeForTest(ctxN, 0, card, rem);
        bool neg = card != null && claimedNull && claimedDead && claimedRem
                   && RawOf(dead, "blast") == 0 && RecCount(dead, "blast") == 0 && R2Buffs(dead) == 0
                   && RawOf(rem, "blast") == 0 && RecCount(rem, "blast") == 0 && R2Buffs(rem) == 0
                   && R2Exactly(3, 0, 0, 0);
        Ok(neg, "NEG.tactic.Heliotrophos.invalidTargets(null/dead/remnant).claimedButNoTraitApplied.3probes",
           "claimed(null,dead,remnant)=" + claimedNull + "/" + claimedDead + "/" + claimedRem + " deadBlast=" + RawOf(dead, "blast") + " remBlast=" + RawOf(rem, "blast") + " remRecs=" + (rem == null ? -99 : RecCount(rem, "blast")) + " " + Counters());
    }

    // ==================================================================
    //  GUARD：未宣称行仍不归 R2 任何入口；R1 原样
    // ==================================================================
    static void Guards(List<CardDef> pool)
    {
        int guardOk = 0; var bad = new System.Text.StringBuilder();
        foreach (var id in GuardIds)
        {
            var c = Get(pool, id);
            bool any = c != null && AnyR2Owns(c);
            if (c != null && !any) guardOk++; else bad.Append(" " + id + (c == null ? "(missing)" : "(owned)"));
        }
        Ok(guardOk == GuardIds.Length, "GUARD.notClaimed.GOF20_GOF5_GOF57_SW15_UM99.notOwnedByAnyR2Entry", "ok=" + guardOk + "/" + GuardIds.Length + bad.ToString());
        int r1Ok = 0; var badR1 = new System.Text.StringBuilder();
        foreach (var id in R1Ids)
        {
            var c = Get(pool, id);
            string r1ch = id == "SW22" || id == "TAU18" ? "strike" : (id == "GSC20" ? "ambush" : "rally");
            bool r1own = RuleCore.StructuredGatedTraitOwnsChannelForTest(c, r1ch);
            bool anyR2 = c != null && AnyR2Owns(c);
            if (c != null && r1own && !anyR2) r1Ok++; else badR1.Append(" " + id + "(r1=" + r1own + ",r2=" + anyR2 + ")");
        }
        Ok(r1Ok == R1Ids.Length, "GUARD.R1.tenRowsStillOwnedByR1Only.notOwnedByR2", "ok=" + r1Ok + "/" + R1Ids.Length + badR1.ToString());
        // GOF57 与 UM81 truth 同为 trigger10，但 GOF57 extrinsicVariable 光环不在 R2 表
        var gof57 = Get(pool, "GOF57");
        Ok(gof57 != null && !RuleCore.StructuredGatedTraitR2OwnsListenerForTest(gof57, WhenEventKind.Play) && !RuleCore.StructuredGatedTraitR2OwnsListenerForTest(gof57, WhenEventKind.Deploy),
           "GUARD.GOF57.sameTrigger10ButExtrinsicAura.notOwnedAsListener");
        // TAU7/TAU10 旧文本 at-turn 辅助逻辑本身不动（仅生产派发由 R2 owner 接管）
        Ok(RuleCore.StructuredGatedTraitR2OwnsListenerForTest(Get(pool, "TAU7"), WhenEventKind.Deploy) == false && RuleCore.StructuredGatedTraitR2OwnsTacticForTest(Get(pool, "TAU7")) == false,
           "GUARD.TAU7.notListenerNorTactic");
    }

    // ==================================================================
    //  DRIFT：只改内存 truth DTO ⇒ R2 全部入口不认领；InstallFromJson 还原后 15 行重新全部可认领
    // ==================================================================
    static void SectionDrift(List<CardDef> pool, string original)
    {
        var snaps = RuleCore.StructuredGatedTraitR2SnapshotsForTest();
        int k = 0, ok = 0; var bad = new System.Text.StringBuilder();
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
                    case "ASH33": ab.triggerValue = 1; what = "triggerValue 3->1"; break;
                    case "ASH35": if (lg != null && lg.buff != null) lg.buff.untilPlayerTurnStart = 0; what = "buff.untilPlayerTurnStart 1->0"; break;
                    case "ASH65": if (lg != null && lg.buff != null) lg.buff.traitValue = 3; what = "buff.traitValue 2->3"; break;
                    case "ASH67": ab.trigger = 601; what = "ability.trigger 600->601"; break;
                    case "ASH77": if (lg != null) lg.chosenAbility = 30; what = "logic.chosenAbility 40->30"; break;
                    case "AM7": ab.actingCardCriteria.keywordFilter = 0; what = "actingCardCriteria.keywordFilter 10->0"; break;
                    case "ASH66": if (lg != null && lg.buff != null) lg.buff.traitValue = 2; what = "buff.traitValue 1->2"; break;
                    case "SAU2": ab.targetCriteria.traitsFilter = 0; what = "targetCriteria.traitsFilter 680->0"; break;
                    case "DA69": if (lg != null && lg.buff != null) lg.buff.traitValue = 1; what = "buff.traitValue 2->1"; break;
                    case "SAU3": ab.targetCriteria.targetsAffected = 10; what = "targetCriteria.targetsAffected 20->10"; break;
                    case "TAU15": ab.targetCriteria.enemyUnits = 0; what = "targetCriteria.enemyUnits 1->0"; break;
                    case "UM81": ab.actingCardCriteria.filterSpecificCards = new[] { "AM7" }; what = "actingCardCriteria.filterSpecificCards [UM8]->[AM7]"; break;
                    case "TAU7": ab.boardCriteria.playerTurn = 20; what = "boardCriteria.playerTurn 10->20"; break;
                    case "TAU10": if (lg != null) lg.targetCriteria.maxTargets = 2; what = "logic.targetCriteria.maxTargets 1->2"; break;
                    case "70199b6f183ec364082ca16e62f3d0cb": ab.abilityContext = 0; what = "abilityContext 50->0"; break;
                }
            }
            ResetCounters();
            var card = Get(pool, s.CardId);
            bool owns = card != null && AnyR2Owns(card);
            if (!owns && what != "") ok++; else bad.Append(" " + s.CardId + "[" + what + "]owns=" + owns + ";");
            CardAbilitiesTruth.InstallFromJson(original);
        }
        Ok(ok == 15, "DRIFT.all15.mutatedLiveDto.notOwnedByAnyR2Entry", "ok=" + ok + "/15" + bad.ToString());
        bool allBack = true; var detail = new System.Text.StringBuilder();
        foreach (var s in snaps) { var c = Get(pool, s.CardId); bool o = c != null && AnyR2Owns(c); allBack &= o; if (!o) detail.Append(s.CardId + " "); }
        Ok(allBack, "DRIFT.restored.all15RowsOwnedAgain", detail.ToString());
        // 还原后真入口再走一次（TAU10 单合格目标），证明 InstallFromJson 后 R2 真执行而非只 owns=true
        ResetCounters();
        var ctx = Ctx(pool, 4999); EnterFirstTurn(ctx);
        var carrier = PlaceReady(ctx, 0, 2, Get(pool, "TAU10"));
        var ally = PlaceReady(ctx, 0, 1, Body("B478_DRIFT_RESTORED_ALLY", 1, 1, 5));
        EndAndPump(ctx);
        bool again = carrier != null && ally != null && RawOf(ally, "stealth") == 1 && RecCount(ally, "stealth") == 1 && R2Exactly(1, 0, 1);
        Ok(again, "DRIFT.restored.TAU10.realEntry.executesAgain", "allyStealth=" + (ally == null ? -9 : RawOf(ally, "stealth")) + " " + Counters());
    }

    // ==================================================================
    //  入口
    // ==================================================================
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

            Try(delegate { SectionData(pool, originalTruth); }, "DATA");
            Try(delegate { SpiritCase(pool, "ASH33", "blast", 5, 0); }, "POS_SPIRIT.ASH33");
            Try(delegate { SpiritCase(pool, "ASH35", "invulnerable", 0, 2); }, "POS_SPIRIT.ASH35");
            Try(delegate { SpiritCase(pool, "ASH65", "shuriken", 2, 1); }, "POS_SPIRIT.ASH65");
            Try(delegate { SpiritCase(pool, "ASH67", "fast", 0, 0); }, "POS_SPIRIT.ASH67");
            Try(delegate { SpiritCase(pool, "ASH77", "flank", 0, 0); }, "POS_SPIRIT.ASH77");
            Try(delegate { NegSpirit(pool, "ASH33", "blast"); }, "NEG_SPIRIT.ASH33");
            Try(delegate { NegSpirit(pool, "ASH35", "invulnerable"); }, "NEG_SPIRIT.ASH35");
            Try(delegate { NegSpirit(pool, "ASH65", "shuriken"); }, "NEG_SPIRIT.ASH65");
            Try(delegate { NegSpirit(pool, "ASH67", "fast"); }, "NEG_SPIRIT.ASH67");
            Try(delegate { NegSpirit(pool, "ASH77", "flank"); }, "NEG_SPIRIT.ASH77");
            Try(delegate { ListenerAm7Ash66(pool); }, "POS_NEG_LISTENER.AM7_ASH66");
            Try(delegate { ListenerSau2(pool); }, "POS_NEG_LISTENER.SAU2");
            Try(delegate { ListenerDa69(pool); }, "POS_NEG_LISTENER.DA69");
            Try(delegate { ListenerSau3(pool); }, "POS_NEG_LISTENER.SAU3");
            Try(delegate { ListenerTau15(pool); }, "POS_NEG_LISTENER.TAU15");
            Try(delegate { ListenerUm81(pool); }, "POS_NEG_LISTENER.UM81");
            Try(delegate { Tau7Cases(pool); }, "ATTURN.TAU7");
            Try(delegate { Tau7Random(pool); }, "ATTURN.TAU7_RANDOM");
            Try(delegate { Tau10Cases(pool); }, "ATTURN.TAU10");
            Try(delegate { Tau10Random(pool); }, "ATTURN.TAU10_RANDOM");
            Try(delegate { TacticCases(pool); }, "TACTIC.Heliotrophos");
            Try(delegate { Guards(pool); }, "GUARD");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
            CheckCoverage();
        }
        catch (Exception e)
        {
            Ok(false, "RUN.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
        }
        Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
    }
}
