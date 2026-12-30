// B479_Mob300_Assert.cs — 会话 479 · T10「trigger300 Mob 统一快照/邻接池 + 永久 addStats 两行」Editor 行为断言（TAG [B479MOB300]）
//
// 覆盖：
//   · Core/StructuredMobEvent300.cs：MobEvent300Snapshot / TruthAbilityGate 入参装配 / 原版 GetAdjacentUnits 序目标池。
//   · Core/StructuredAbility_Mob300.cs：自有白名单 2 行 / 2 卡（均非既有 GOF81/GOF9/GOF14 owner）：
//       GOF70 Krumpaklaw  truth abilities[0] trigger300 ca40 buffSelf ta20：永久 +2 近战 +1 护甲（固定值 buffType1）。
//       GOF67 Boss Nob    truth abilities[0] trigger300 ca30 buffOthers ta100 相邻（friendly+hero+minions）：永久 +1 生命（含上限与当前）。
// 真实入口：RuleCore.DeclareAttack（自然近战/远程攻击宣言 → 攻击协程 → BroadcastWhen(Attack) → EffectResolver.FireMobOrRegimentOnSameSide →
//   MobEvent300Rules.CaptureUnitAttacked → FireTriggerAt(keyword "mob", mobEvent:) → structuredPilotOwned 判 HandlesKeyword → 入队 → PumpActionQueues →
//   FireTriggerDeferred → ExecuteStructuredPilotKeyword(keyword,mobEvent) → TryExecuteStructuredMob300Keyword → TruthAbilityGate.Evaluate → ScbApplyAddStats）。
// 正例：GOF70 真实近战 → 友方旁观载体 +2 近战/+1 护甲，攻击者/其他友军/敌方不变，快照字段逐一核对（含触发刻目标血量=攻击前）；两回合往返后永久仍在。
//       GOF67 左翼贴督军格(idx0) → 外侧随从与己方督军各 +1 生命/上限，隔格/另一翼/攻击者/敌方/自己不吃；左翼中间格(idx1) → 内外两邻吃、督军不吃、相邻表序=[外,内]；
//       右翼贴督军格(idx5) → 外侧随从+督军吃（左右翼对称）；残骸相邻 → 原版相邻表含它但 includeRemnants=0 目标闸剔除，仅督军吃；GOF70+GOF67 同一次攻击同时触发（多接收者）。
// 边界：GOF70 自带额外 Mob 触发额度（ExtraTriggers["mob"]=1，模拟 645「再触发一次」后的无上下文重入）→ 第二次 DirectReentry 快照仍走同一闸/载荷，+2/+1 再叠一份。
// 负例：GOF70 自己攻击（原版攻击者分支 return，不发自己 Mob）→ 0；GOF70 被友军远程攻击旁观（只走 301）→ 0；GOF67 自己攻击 → 0；GOF67 旁观远程 → 0；
//       非白名单 Mob 卡（GOF97/84/87/96/59/19/21/12/24/22/17）不被认领；孤儿载体/缺 owner 时 Handles=false/Evaluate Unsupported 交回旧路。
// 回归：GOF14(W1 Scb)/GOF81(W2 Trait)/GOF9(Wave2B Dh) 作同侧旁观者被真实近战触发：三者既有结构化计数各命中、效果照旧，本 owner 计数全 0（无双发/抢行）。
// 漂移：内存改 live truth DTO（finally InstallFromJson(original) 还原）：GOF70 15 项 + GOF67 21 项任一字段漂移 ⇒ owns=false/Handles=false/真实攻击后本 owner 计数全 0 且无本 owner 日志；还原后两行重新 owned 且真实混战触发再通。
// 口径：本代理只做 Roslyn 类型检查 + 静态自检；**未运行 Unity / Editor / Player / 原版**。是否通过以主对话 Unity batchmode 实际日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B479_Mob300_Assert.Run -logFile <日志>
// 全绿预期（静态估算，未实跑）：[B479MOB300] TOTAL pass=81 fail=0 gap=0 (expectedDrift=36)
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_Mob300_Assert
{
    const string Tag = "[B479MOB300]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);
    static readonly string[] OwnedIds = { "GOF70", "GOF67" };
    static readonly string[] LegacyMobIds = { "GOF97", "GOF84", "GOF87", "GOF96", "GOF59", "GOF19", "GOF21", "GOF12", "GOF24", "GOF22", "GOF17" };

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
    //  夹具（照 B479_UnitAttackR3b_Assert / B479_GatedStatBuff_Assert 已实跑的同一套）
    // ==================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Body(string id, int atk, int rng, int hp)
    {
        return new CardDef(id, id, "unit", "", "common", "Test", 1, atk, hp, rng);
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B479MOB_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0) };
        var d1 = new List<CardDef> { new CardDef("B479MOB_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0) };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
            for (int i = 0; i < 24; i++)
                ctx.Players[p].Deck.Add(ctx.NewInstance(new CardDef("B479MOB_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0)));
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
    static bool BoardHas(BattleContext ctx, int p, UnitState u)
    {
        if (ctx == null || u == null) return false;
        for (int s = 0; s < ctx.Players[p].Board.Length; s++) if (ReferenceEquals(ctx.Players[p].Board[s], u)) return true;
        return false;
    }
    static int KwRaw(UnitState u, string kw)
    {
        if (u == null) return -1; int v;
        return u.Keywords.TryGetValue(kw, out v) ? v : 0;
    }
    static string Stats(UnitState u)
    {
        return u == null ? "null" : (u.Name + "[" + u.Attack + "/" + u.RangedAttack + "/" + u.Armor + "/" + u.Health + "/" + u.MaxHealth + " alive=" + u.IsAlive
            + " armourKw=" + KwRaw(u, "armour") + " temp=" + u.TempBuffs.Count + "]");
    }
    static bool LogsContain(BattleContext ctx, string part)
    {
        if (ctx == null || ctx.Events == null) return false;
        for (int i = 0; i < ctx.Events.Count; i++) if (ctx.Events[i] != null && ctx.Events[i].IndexOf(part, StringComparison.Ordinal) >= 0) return true;
        return false;
    }
    static int CountTriggerEvents(BattleContext ctx, UnitState receiver, string keyword)
    {
        if (ctx == null || receiver == null || ctx.Signals == null) return 0;
        int n = 0;
        for (int i = 0; i < ctx.Signals.Count; i++)
        {
            var e = ctx.Signals[i];
            if (e != null && e.Kind == EvtKind.Trigger && string.Equals(e.Keyword, keyword, StringComparison.OrdinalIgnoreCase) && e.InstanceId == receiver.InstanceId) n++;
        }
        return n;
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }

    // ---- 计数器 ----
    static void ResetCounters()
    {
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
        RuleCore.ResetHandAbilityCountersForTest();
    }
    static int MExec { get { return RuleCore.StructuredMob300ExecutionsForTest; } }
    static int MRej { get { return RuleCore.StructuredMob300RejectedForTest; } }
    static int MUnsup { get { return RuleCore.StructuredMob300UnsupportedForTest; } }
    static int MApplied { get { return RuleCore.StructuredMob300AppliedTargetsForTest; } }
    static MobEvent300Snapshot LastEv { get { return RuleCore.StructuredMob300LastEventForTest; } }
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
    static bool OthersZero()
    {
        return PilotExec == 0 && DhExec == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && TgExec == 0 && TraitExec == 0 && VfxExec == 0
            && ActiveExec == 0 && MhbExec == 0 && CtrlExec == 0 && GtExec == 0 && R2Exec == 0 && Gcr3Exec == 0 && Uar3bExec == 0;
    }
    static bool CountersExact(int exec, int rej, int unsup, int applied)
    {
        return MExec == exec && MRej == rej && MUnsup == unsup && MApplied == applied && OthersZero();
    }
    static string Counters()
    {
        return "mob300=" + MExec + "/" + MRej + "/" + MUnsup + "/" + MApplied + " othersZero=" + OthersZero()
            + " scb=" + ScbExec + " trait=" + TraitExec + " dh=" + DhExec + " pilot=" + PilotExec + " timed=" + TimedExec + " cost=" + CostExec
            + " uar3b=" + Uar3bExec + " vfx=" + VfxExec + " gcr3=" + Gcr3Exec;
    }

    // ==================================================================
    //  DATA / INFRA
    // ==================================================================
    static void SectionData(List<CardDef> pool)
    {
        var g70 = Get(pool, "GOF70"); var g67 = Get(pool, "GOF67");
        Ok(g70 != null && g67 != null && g70.Type == "unit" && g67.Type == "unit", "DATA.pool.GOF70_GOF67.unit",
           "g70=" + (g70 != null ? g70.Name : "null") + " g67=" + (g67 != null ? g67.Name : "null"));
        var ids = RuleCore.StructuredMob300IdsForTest();
        Ok(RuleCore.StructuredMob300CountForTest == 2 && ids.Length == 2 && ids[0] == "GOF70" && ids[1] == "GOF67", "DATA.whitelist.exactly2.GOF70_GOF67", "count=" + RuleCore.StructuredMob300CountForTest);
        bool owns = RuleCore.StructuredMob300OwnsKeywordForTest(g70, "mob") && RuleCore.StructuredMob300OwnsKeywordForTest(g67, "mob");
        Ok(owns, "DATA.owns.keywordMob.bothRows");
        bool wrongKw = !RuleCore.StructuredMob300OwnsKeywordForTest(g70, "unstable") && !RuleCore.StructuredMob300OwnsKeywordForTest(g70, "rally")
            && !RuleCore.StructuredMob300OwnsKeywordForTest(g67, "mobx") && !RuleCore.StructuredMob300OwnsTriggerForTest(g67, 301) && !RuleCore.StructuredMob300OwnsTriggerForTest(g70, 81);
        Ok(wrongKw, "DATA.owns.wrongKeywordOrTriggerNumber.rejected");
        bool trig300 = RuleCore.StructuredMob300OwnsTriggerForTest(g70, 300) && RuleCore.StructuredMob300OwnsTriggerForTest(g67, 300);
        Ok(trig300, "DATA.owns.triggerNumber300.bothRows");
        var g14 = Get(pool, "GOF14"); var g81 = Get(pool, "GOF81"); var g9 = Get(pool, "GOF9");
        bool existingMob = g14 != null && g81 != null && g9 != null
            && !RuleCore.StructuredMob300OwnsKeywordForTest(g14, "mob") && !RuleCore.StructuredMob300OwnsKeywordForTest(g81, "mob") && !RuleCore.StructuredMob300OwnsKeywordForTest(g9, "mob")
            && RuleCore.StructuredStatCostBuffOwnsKeywordForTest(g14, "mob") && RuleCore.StructuredTraitBuffOwnsKeywordForTest(g81, "mob") && RuleCore.StructuredDamageHealOwnsKeywordForTest(g9, "mob");
        Ok(existingMob, "DATA.existingOwners.GOF14_W1.GOF81_W2.GOF9_B02.notStolen",
           "g14scb=" + (g14 != null && RuleCore.StructuredStatCostBuffOwnsKeywordForTest(g14, "mob")) + " g81trait=" + (g81 != null && RuleCore.StructuredTraitBuffOwnsKeywordForTest(g81, "mob")) + " g9dh=" + (g9 != null && RuleCore.StructuredDamageHealOwnsKeywordForTest(g9, "mob")));
        bool legacyNone = true; string hit = "";
        for (int i = 0; i < LegacyMobIds.Length; i++)
        {
            var c = Get(pool, LegacyMobIds[i]);
            if (c == null || RuleCore.StructuredMob300OwnsKeywordForTest(c, "mob") || RuleCore.StructuredMob300OwnsTriggerForTest(c, 300)) { legacyNone = false; hit += LegacyMobIds[i] + ","; }
        }
        Ok(legacyNone, "DATA.remainingMobRows.notClaimed." + LegacyMobIds.Length + "cards", "hit=" + hit);
        Ok(g70 != null && g67 != null && MobEvent300Rules.HasOtherCardMobBroadcastGate(PlaceOnly(g70)) && MobEvent300Rules.HasOtherCardMobBroadcastGate(PlaceOnly(g67)), "DATA.infra.mobBroadcastGate.trait920.presentOnBoth");
        Ok(MobEvent300Snapshot.TriggerNumber == 300 && MobEvent300Snapshot.TriggerName == "Mob" && MobEvent300Rules.Keyword == "mob", "DATA.infra.constants.trigger300");
    }
    static UnitState PlaceOnly(CardDef card)
    {
        // 轻量只读夹具：不建战斗，只验 HasCurrentTrait("mob") 读卡面 cardTraits/keywords。
        if (card == null) return null;
        var u = new UnitState(new CardInstance(card, 1), false);
        u.SetOwnerSeat(0);
        return u;
    }

    static void InfraAdjacencyAndTruthContext(List<CardDef> pool)
    {
        var g67 = Get(pool, "GOF67");
        // 左翼 idx0 载体：相邻表 = [外侧 idx1 随从, 己方督军]
        var ctx = Ctx(pool, 4901); var ps = ctx.Players[0];
        var c0 = PlaceReady(ctx, 0, 3, g67);
        var outer = PlaceReady(ctx, 0, 2, Body("INFRA_L_OUTER", 1, 1, 10));
        var far = PlaceReady(ctx, 0, 1, Body("INFRA_L_FAR", 1, 1, 10));
        var r0 = PlaceReady(ctx, 0, 5, Body("INFRA_R_INNER", 1, 1, 10));
        var raw0 = MobEvent300Rules.AdjacentUnits(ctx, c0);
        Ok(c0 != null && outer != null && far != null && r0 != null && raw0.Count == 2 && ReferenceEquals(raw0[0], outer) && ReferenceEquals(raw0[1], ps.Warlord),
           "INFRA.adjacency.leftIdx0.order[outerIdx1,hero].excludesFarOtherWingSelf",
           "raw=" + Names(raw0));
        // 左翼 idx1 载体：相邻表 = [外侧 idx2,内侧 idx0]（不跨过内侧单位认督军）
        var ctx2 = Ctx(pool, 4902); var ps2 = ctx2.Players[0];
        var inner = PlaceReady(ctx2, 0, 3, Body("INFRA2_INNER", 1, 1, 10));
        var mid = PlaceReady(ctx2, 0, 2, g67);
        var outer2 = PlaceReady(ctx2, 0, 1, Body("INFRA2_OUTER", 1, 1, 10));
        var far2 = PlaceReady(ctx2, 0, 0, Body("INFRA2_FAR", 1, 1, 10));
        var raw1 = MobEvent300Rules.AdjacentUnits(ctx2, mid);
        Ok(mid != null && raw1.Count == 2 && ReferenceEquals(raw1[0], outer2) && ReferenceEquals(raw1[1], inner) && !raw1.Contains(ps2.Warlord) && !raw1.Contains(far2) && !raw1.Contains(mid),
           "INFRA.adjacency.leftIdx1.order[outerIdx2,innerIdx0].heroExcluded", "raw=" + Names(raw1));
        // 右翼 idx0 载体：[外侧 idx1,督军]
        var ctx3 = Ctx(pool, 4903);
        var rc = PlaceReady(ctx3, 0, 5, g67);
        var rOuter = PlaceReady(ctx3, 0, 6, Body("INFRA3_ROUTER", 1, 1, 10));
        var rawR = MobEvent300Rules.AdjacentUnits(ctx3, rc);
        Ok(rc != null && rawR.Count == 2 && ReferenceEquals(rawR[0], rOuter) && ReferenceEquals(rawR[1], ctx3.Players[0].Warlord), "INFRA.adjacency.rightIdx0.order[outerIdx1,hero]", "raw=" + Names(rawR));
        // 督军载体：[左翼[0],右翼[0]]
        var heroCarrier = ctx3.Players[0].Warlord;
        var lInner = PlaceReady(ctx3, 0, 3, Body("INFRA3_LINNER", 1, 1, 10));
        var rawH = MobEvent300Rules.AdjacentUnits(ctx3, heroCarrier);
        Ok(lInner != null && rawH.Count == 2 && ReferenceEquals(rawH[0], lInner) && ReferenceEquals(rawH[1], rc), "INFRA.adjacency.heroCarrier.order[leftInnermost,rightInnermost]", "raw=" + Names(rawH));
        // TruthAbilityGate 入参装配：acting/target/两侧快照/origin/attackType/receiver 原样进 TruthAbilityTriggerContext
        var ctx4 = Ctx(pool, 4904);
        var atk = PlaceReady(ctx4, 0, 8, Body("INFRA4_ATK", 3, 0, 20));
        var rec = PlaceReady(ctx4, 0, 3, g67);
        var tgt = PlaceReady(ctx4, 1, 2, Body("INFRA4_TGT", 0, 0, 30));
        var snap = MobEvent300Rules.CaptureUnitAttacked(ctx4, rec, 0, 3, atk, tgt, 1);
        var trig = snap.ToTruthTriggerContext(0, 3);
        bool map = trig.TriggerNumber == 300 && trig.Keyword == "mob" && trig.OwnerSeat == 0 && trig.Slot == 3
            && ReferenceEquals(trig.ActingCard, atk) && ReferenceEquals(trig.TargetCard, tgt) && trig.ActingSide == 0 && trig.TargetSide == 1
            && !trig.CurrentSpiritStone.HasValue && !trig.CurrentFaith.HasValue
            && snap.Origin == MobEvent300Origin.UnitAttackedBroadcast && snap.AttackType == 1 && snap.IsNaturalMeleeBroadcast
            && ReferenceEquals(snap.Receiver, rec) && snap.ReceiverSeat == 0 && snap.ReceiverSlot == 3
            && snap.AttackerHealthAtTrigger == atk.Health && snap.TargetHealthAtTrigger == 30 && snap.ReceiverHealthAtTrigger == rec.Health
            && snap.ActivePlayer == 0 && snap.ExtraTriggerDepth == 0 && !snap.ReceiverIsAttacker && snap.IsSameSideAsAttacker;
        Ok(map, "INFRA.snapshot.toTruthTriggerContext.fields", snap.ToString());
        bool eligible = MobEvent300Rules.IsEligibleNaturalMeleeReceiver(ctx4, rec, 0, atk, 1)
            && !MobEvent300Rules.IsEligibleNaturalMeleeReceiver(ctx4, atk, 0, atk, 1)
            && !MobEvent300Rules.IsEligibleNaturalMeleeReceiver(ctx4, rec, 0, atk, 2)
            && !MobEvent300Rules.IsEligibleNaturalMeleeReceiver(ctx4, tgt, 1, atk, 1);
        Ok(eligible, "INFRA.receiverGate.sameSideOther.onlyMelee.notAttackerNotEnemy");
    }
    static string Names(List<UnitState> l)
    {
        if (l == null) return "null";
        string s = "";
        for (int i = 0; i < l.Count; i++) s += (i > 0 ? "," : "") + (l[i] != null ? l[i].Name : "null");
        return "[" + s + "]";
    }

    static void InfraNumericTriggerEntryDirect(List<CardDef> pool)
    {
        // 数值触发口（FireTriggerByNumberWithSink trigger=300 → ExecuteStructuredPilotTrigger → TryExecuteStructuredMob300Trigger）的 owner 直调探针：
        // 生产代码目前无 FireTriggerByNumber(300) 调用点，这里直接走同一执行入口验证 TriggerNumberEntry 快照/闸/载荷与 301 不认领。
        ResetCounters();
        var card = Get(pool, "GOF70");
        var ctx = Ctx(pool, 4905);
        var carrier = PlaceReady(ctx, 0, 2, card);
        var acting = PlaceReady(ctx, 1, 2, Body("INFRA_NUM_ACTING", 0, 0, 20));
        var target = PlaceReady(ctx, 1, 3, Body("INFRA_NUM_TARGET", 0, 0, 20));
        if (card == null || carrier == null || acting == null || target == null) { Ok(false, "INFRA.numericTrigger.fixture", "null"); return; }
        int a0 = carrier.Attack, ar0 = carrier.Armor, r0 = carrier.RangedAttack, h0 = carrier.Health, m0 = carrier.MaxHealth;
        int fired = -1;
        bool claimed = RuleCore.StructuredMob300TryExecuteTriggerForTest(ctx, carrier, 300, acting, target, out fired);
        var ev = LastEv;
        bool ok = claimed && fired == 1 && carrier.Attack == a0 + 2 && carrier.Armor == ar0 + 1 && carrier.RangedAttack == r0 && carrier.Health == h0 && carrier.MaxHealth == m0
            && CountersExact(1, 0, 0, 1) && ev != null && ev.Origin == MobEvent300Origin.TriggerNumberEntry && ev.AttackType == 0
            && ReferenceEquals(ev.Receiver, carrier) && ev.ReceiverSeat == 0 && ev.ReceiverSlot == 2
            && ReferenceEquals(ev.ActingCard, acting) && ev.ActingSide == 1 && ReferenceEquals(ev.TargetCard, target) && ev.TargetSide == 1
            && LogsContain(ctx, "结构化Mob300·GOF70·trigger300");
        Ok(ok, "INFRA.numericTrigger300.capturesActingTarget.snapshotTriggerNumberEntry.sameTruthGate.ca40SelfBuff+2melee+1armour.fired1",
           "claimed=" + claimed + " fired=" + fired + " carrier{" + Stats(carrier) + "} lastEv=" + (ev == null ? "null" : ev.ToString()) + " | " + Counters());
        int fired2 = -2;
        bool claimed301 = RuleCore.StructuredMob300TryExecuteTriggerForTest(ctx, carrier, 301, acting, target, out fired2);
        Ok(!claimed301 && fired2 == 0 && CountersExact(1, 0, 0, 1), "INFRA.numericTrigger301.notClaimed.byMob300Owner.countersUnchanged", "claimed=" + claimed301 + " fired=" + fired2 + " | " + Counters());
    }

    // ==================================================================
    //  GOF70 Krumpaklaw（trigger300 ca40 buffSelf · 永久 +2 近战 +1 护甲）
    // ==================================================================
    static void PosGof70RealMelee(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF70");
        var ctx = Ctx(pool, 4910); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var attacker = PlaceReady(ctx, 0, 2, Body("GOF70_ATK", 3, 0, 20));
        var carrier = PlaceReady(ctx, 0, 3, card);
        var ally = PlaceReady(ctx, 0, 5, Body("GOF70_ALLY", 1, 1, 10));
        var target = PlaceReady(ctx, 1, 2, Body("GOF70_ENEMY", 0, 0, 20));
        if (card == null || attacker == null || carrier == null || ally == null || target == null) { Ok(false, "POS.GOF70.fixture", "null card/unit"); return; }
        int a0 = carrier.Attack, r0 = carrier.RangedAttack, ar0 = carrier.Armor, h0 = carrier.Health, m0 = carrier.MaxHealth;
        int atkA0 = attacker.Attack, allyA0 = ally.Attack, alH0 = ally.Health, alM0 = ally.MaxHealth, heroH0 = ps.Warlord.Health, osHeroH0 = os.Warlord.Health;
        int hpT0 = target.Health, mt0 = target.MaxHealth;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool stats = rc == RuleCodes.OK && target.IsAlive && target.Health == hpT0 - 3 && target.MaxHealth == mt0
            && carrier.Attack == a0 + 2 && carrier.RangedAttack == r0 && carrier.Armor == ar0 + 1 && carrier.Health == h0 && carrier.MaxHealth == m0
            && carrier.TempBuffs.Count == 0 && BoardHas(ctx, 0, carrier) && carrier.IsAlive
            && attacker.Attack == atkA0 && attacker.Health == 20 && ally.Attack == allyA0 && ally.Health == alH0 && ally.MaxHealth == alM0
            && ps.Warlord.Health == heroH0 && os.Warlord.Health == osHeroH0 && BoardHas(ctx, 0, ps.Warlord) && BoardHas(ctx, 1, os.Warlord);
        bool count = CountersExact(1, 0, 0, 1) && CountTriggerEvents(ctx, carrier, "mob") == 1 && LogsContain(ctx, "结构化Mob300·GOF70");
        if (stats && count) Covered.Add("GOF70");
        Ok(stats && count, "POS.GOF70.Krumpaklaw.realDeclareAttack.bystanderTriggers.buffSelf+2melee+1armour.permanent.othersUntouched",
           "rc=" + rc + " carrier{" + Stats(carrier) + "} base=" + a0 + "/" + r0 + "/" + ar0 + "/" + h0 + "/" + m0 + " target=" + hpT0 + "->" + target.Health + " | " + Counters());
        var ev = LastEv;
        bool snap = ev != null && ev.Origin == MobEvent300Origin.UnitAttackedBroadcast && ev.AttackType == 1 && ev.IsNaturalMeleeBroadcast
            && ReferenceEquals(ev.Receiver, carrier) && ev.ReceiverSeat == 0 && ev.ReceiverSlot == 3
            && ReferenceEquals(ev.ActingCard, attacker) && ev.ActingSide == 0 && !ev.ReceiverIsAttacker && ev.IsSameSideAsAttacker
            && ReferenceEquals(ev.TargetCard, target) && ev.TargetSide == 1
            && ev.TargetHealthAtTrigger == hpT0 && ev.AttackerHealthAtTrigger == 20 && ev.ReceiverHealthAtTrigger == h0 && ev.ExtraTriggerDepth == 0 && ev.ActivePlayer == 0;
        Ok(snap, "POS.GOF70.snapshot.unitAttackedBroadcast.acting=attacker.target=declaredTarget.targetHpAtTrigger=beforeDamage",
           "ev=" + (ev == null ? "null" : ev.ToString()) + " liveTargetHp=" + target.Health);
        // 永久：经一整轮双方回合（End+Begin）后仍在，且不产生 TempBuff / 不重复计数
        EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
        bool perm = carrier.Attack == a0 + 2 && carrier.Armor == ar0 + 1 && carrier.RangedAttack == r0 && carrier.Health == h0 && carrier.MaxHealth == m0
            && carrier.TempBuffs.Count == 0 && CountersExact(1, 0, 0, 1);
        Ok(perm, "PERM.GOF70.fullTurnRoundTrip.buffRemains.noTempBuff.noRecount", "carrier{" + Stats(carrier) + "} | " + Counters());
    }

    static void NegGof70SelfAttacks(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF70");
        var ctx = Ctx(pool, 4911);
        var carrier = PlaceReady(ctx, 0, 2, card);
        var ally = PlaceReady(ctx, 0, 3, Body("GOF70_SELF_ALLY", 1, 1, 10));
        var target = PlaceReady(ctx, 1, 2, Body("GOF70_SELF_ENEMY", 0, 0, 30));
        if (card == null || carrier == null || ally == null || target == null) { Ok(false, "NEG.GOF70.self.fixture", "null"); return; }
        int a0 = carrier.Attack, ar0 = carrier.Armor, r0 = carrier.RangedAttack, alA0 = ally.Attack, alAr0 = ally.Armor, alH0 = ally.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK && target.IsAlive && target.Health == 30 - a0
            && carrier.Attack == a0 && carrier.Armor == ar0 && carrier.RangedAttack == r0 && carrier.TempBuffs.Count == 0
            && ally.Attack == alA0 && ally.Armor == alAr0 && ally.Health == alH0
            && MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0 && LastEv == null && OthersZero() && !LogsContain(ctx, "结构化Mob300·");
        Ok(ok, "NEG.GOF70.attackerIsSelf.notTriggeredOwnMob.originalResolveUnitAttackedAttackerBranchReturns",
           "rc=" + rc + " carrier{" + Stats(carrier) + "} targetHp=" + target.Health + " | " + Counters());
    }

    static void NegGof70RangedAttack(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF70");
        var ctx = Ctx(pool, 4912);
        var attacker = PlaceReady(ctx, 0, 2, Body("GOF70_RANGED_ATK", 1, 5, 20));
        var carrier = PlaceReady(ctx, 0, 3, card);
        var target = PlaceReady(ctx, 1, 2, Body("GOF70_RANGED_ENEMY", 0, 0, 30));
        if (card == null || attacker == null || carrier == null || target == null) { Ok(false, "NEG.GOF70.ranged.fixture", "null"); return; }
        int a0 = carrier.Attack, r0 = carrier.RangedAttack, ar0 = carrier.Armor, h0 = carrier.Health, m0 = carrier.MaxHealth;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, true); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK && target.IsAlive && target.Health == 30 - 5
            && carrier.Attack == a0 && carrier.RangedAttack == r0 && carrier.Armor == ar0 && carrier.Health == h0 && carrier.MaxHealth == m0
            && MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0 && LastEv == null && OthersZero() && !LogsContain(ctx, "结构化Mob300·");
        Ok(ok, "NEG.GOF70.rangedAttack.bystanderMobNotTriggered.originalRegiment301Only",
           "rc=" + rc + " targetHp=" + target.Health + " carrier{" + Stats(carrier) + "} | " + Counters());
    }

    static void EdgeGof70ExtraTriggerReentry(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF70");
        var ctx = Ctx(pool, 4913);
        var attacker = PlaceReady(ctx, 0, 2, Body("GOF70_EXTRA_ATK", 3, 0, 20));
        var carrier = PlaceReady(ctx, 0, 3, card);
        var target = PlaceReady(ctx, 1, 2, Body("GOF70_EXTRA_ENEMY", 0, 0, 30));
        if (card == null || attacker == null || carrier == null || target == null) { Ok(false, "EDGE.GOF70.extra.fixture", "null"); return; }
        int a0 = carrier.Attack, ar0 = carrier.Armor, r0 = carrier.RangedAttack, h0 = carrier.Health, m0 = carrier.MaxHealth;
        carrier.ExtraTriggers[KeywordTable.Mob] = 1;   // 夹具：等价于 645 监听者在本次触发后挂上的「再触发一次」额度
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        var ev = LastEv;
        bool ok = rc == RuleCodes.OK && carrier.Attack == a0 + 4 && carrier.Armor == ar0 + 2 && carrier.RangedAttack == r0 && carrier.Health == h0 && carrier.MaxHealth == m0
            && carrier.TempBuffs.Count == 0 && carrier.ExtraTriggers.Count == 0
            && CountersExact(2, 0, 0, 2) && CountTriggerEvents(ctx, carrier, "mob") == 2
            && ev != null && ev.Origin == MobEvent300Origin.DirectReentry && ev.AttackType == 0 && ev.ActingCard == null && ev.TargetCard == null
            && ReferenceEquals(ev.Receiver, carrier) && ev.ReceiverSeat == 0 && ev.ReceiverSlot == 3;
        Ok(ok, "EDGE.GOF70.extraMobTriggerQuota.reentryWithoutActingTarget.snapshotDirectReentry.truthGateStillPasses.buffTwice",
           "rc=" + rc + " carrier{" + Stats(carrier) + "} base=" + a0 + "/" + ar0 + " lastEv=" + (ev == null ? "null" : ev.ToString()) + " | " + Counters());
    }

    // ==================================================================
    //  GOF67 Boss Nob（trigger300 ca30 buffOthers ta100 相邻 · 永久 +1 生命）
    // ==================================================================
    static void PosGof67LeftInnermostGluesHeroAndOuter(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF67");
        var ctx = Ctx(pool, 4920); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var carrier = PlaceReady(ctx, 0, 3, card);                              // 左翼 idx0（贴督军）
        var outer = PlaceReady(ctx, 0, 2, Body("GOF67_L_OUTER", 1, 1, 10));     // 左翼 idx1：外侧邻
        var far = PlaceReady(ctx, 0, 1, Body("GOF67_L_FAR", 1, 1, 10));         // 左翼 idx2：隔一格
        var right = PlaceReady(ctx, 0, 5, Body("GOF67_R_INNER", 1, 1, 10));     // 另一翼
        var attacker = PlaceReady(ctx, 0, 8, Body("GOF67_ATK_R", 3, 0, 20));    // 右翼最外
        var target = PlaceReady(ctx, 1, 2, Body("GOF67_ENEMY", 0, 0, 30));
        if (card == null || carrier == null || outer == null || far == null || right == null || attacker == null || target == null) { Ok(false, "POS.GOF67.leftInnermost.fixture", "null"); return; }
        int cH0 = carrier.Health, cM0 = carrier.MaxHealth, oH0 = outer.Health, oM0 = outer.MaxHealth, hero = ps.Warlord.Health, heroM = ps.Warlord.MaxHealth;
        int fH0 = far.Health, fM0 = far.MaxHealth, rH0 = right.Health, rM0 = right.MaxHealth, aH0 = attacker.Health, aM0 = attacker.MaxHealth;
        int osHeroH0 = os.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool buffed = outer.Health == oH0 + 1 && outer.MaxHealth == oM0 + 1 && outer.TempBuffs.Count == 0
            && ps.Warlord.Health == hero + 1 && ps.Warlord.MaxHealth == heroM + 1 && ps.Warlord.TempBuffs.Count == 0;
        bool untouched = carrier.Health == cH0 && carrier.MaxHealth == cM0 && far.Health == fH0 && far.MaxHealth == fM0
            && right.Health == rH0 && right.MaxHealth == rM0 && attacker.Health == aH0 && attacker.MaxHealth == aM0 && os.Warlord.Health == osHeroH0
            && target.IsAlive && target.Health == 30 - 3 && target.MaxHealth == 30;
        bool count = CountersExact(1, 0, 0, 2) && CountTriggerEvents(ctx, carrier, "mob") == 1 && LogsContain(ctx, "结构化Mob300·GOF67");
        if (buffed && untouched && count) Covered.Add("GOF67");
        Ok(buffed && untouched && count, "POS.GOF67.BossNob.leftInnermost.adjacentOuterTroop+ownWarlordEach+1health+1max.othersUntouched",
           "rc=" + rc + " carrier{" + Stats(carrier) + "} outer{" + Stats(outer) + "} hero{" + Stats(ps.Warlord) + "} far{" + Stats(far) + "} right{" + Stats(right) + "} atk{" + Stats(attacker) + "} | " + Counters());
        var ev = LastEv;
        bool snap = ev != null && ev.Origin == MobEvent300Origin.UnitAttackedBroadcast && ev.AttackType == 1
            && ReferenceEquals(ev.Receiver, carrier) && ev.ReceiverSeat == 0 && ev.ReceiverSlot == 3
            && ReferenceEquals(ev.ActingCard, attacker) && ev.ActingSide == 0 && ReferenceEquals(ev.TargetCard, target) && ev.TargetSide == 1
            && ev.TargetHealthAtTrigger == 30 && ev.ReceiverHealthAtTrigger == cH0 && ev.ReceiverIsAttacker == false && ev.IsSameSideAsAttacker;
        Ok(snap, "POS.GOF67.snapshot.receiverSlot3.actingAttacker.targetDeclared.targetHpAtTrigger30", "ev=" + (ev == null ? "null" : ev.ToString()));
        EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
        bool perm = outer.Health == oH0 + 1 && outer.MaxHealth == oM0 + 1 && ps.Warlord.Health == hero + 1 && ps.Warlord.MaxHealth == heroM + 1
            && outer.TempBuffs.Count == 0 && ps.Warlord.TempBuffs.Count == 0 && CountersExact(1, 0, 0, 2);
        Ok(perm, "PERM.GOF67.fullTurnRoundTrip.healthBuffsRemain.noTempBuff.noRecount", "outer{" + Stats(outer) + "} hero{" + Stats(ps.Warlord) + "} | " + Counters());
    }

    static void PosGof67LeftMidInnerAndOuterNotHero(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF67");
        var ctx = Ctx(pool, 4921); var ps = ctx.Players[0];
        var inner = PlaceReady(ctx, 0, 3, Body("GOF67_M_INNER", 1, 1, 10));
        var carrier = PlaceReady(ctx, 0, 2, card);                               // 左翼 idx1
        var outer = PlaceReady(ctx, 0, 1, Body("GOF67_M_OUTER", 1, 1, 10));      // 左翼 idx2：外侧邻
        var far = PlaceReady(ctx, 0, 0, Body("GOF67_M_FAR", 1, 1, 10));
        var attacker = PlaceReady(ctx, 0, 8, Body("GOF67_M_ATK", 3, 0, 20));
        var target = PlaceReady(ctx, 1, 2, Body("GOF67_M_ENEMY", 0, 0, 30));
        if (card == null || inner == null || carrier == null || outer == null || far == null || attacker == null || target == null) { Ok(false, "POS.GOF67.leftMid.fixture", "null"); return; }
        var raw = MobEvent300Rules.AdjacentUnits(ctx, carrier);
        Ok(raw.Count == 2 && ReferenceEquals(raw[0], outer) && ReferenceEquals(raw[1], inner), "INFRA.adjacency.leftIdx1.realBoard.order[outerIdx2,innerIdx0]", "raw=" + Names(raw));
        int iH0 = inner.Health, iM0 = inner.MaxHealth, oH0 = outer.Health, oM0 = outer.MaxHealth, hero = ps.Warlord.Health, heroM = ps.Warlord.MaxHealth;
        int cH0 = carrier.Health, cM0 = carrier.MaxHealth, fH0 = far.Health, fM0 = far.MaxHealth;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK
            && inner.Health == iH0 + 1 && inner.MaxHealth == iM0 + 1 && outer.Health == oH0 + 1 && outer.MaxHealth == oM0 + 1
            && ps.Warlord.Health == hero && ps.Warlord.MaxHealth == heroM
            && carrier.Health == cH0 && carrier.MaxHealth == cM0 && far.Health == fH0 && far.MaxHealth == fM0
            && CountersExact(1, 0, 0, 2);
        Ok(ok, "POS.GOF67.leftIdx1.adjacentInner+OuterEach+1health+1max.warlordNotAdjacentExcluded.selfFarUntouched",
           "rc=" + rc + " inner{" + Stats(inner) + "} carrier{" + Stats(carrier) + "} outer{" + Stats(outer) + "} hero{" + Stats(ps.Warlord) + "} far{" + Stats(far) + "} | " + Counters());
        var ev = LastEv;
        Ok(ev != null && ev.ReceiverSlot == 2 && ReferenceEquals(ev.Receiver, carrier), "POS.GOF67.leftIdx1.snapshot.receiverSlot2", "ev=" + (ev == null ? "null" : ev.ToString()));
    }

    static void PosGof67RightInnermostSymmetric(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF67");
        var ctx = Ctx(pool, 4922); var ps = ctx.Players[0];
        var left = PlaceReady(ctx, 0, 3, Body("GOF67_R_LEFTWING", 1, 1, 10));
        var carrier = PlaceReady(ctx, 0, 5, card);                               // 右翼 idx0
        var outer = PlaceReady(ctx, 0, 6, Body("GOF67_R_OUTER", 1, 1, 10));      // 右翼 idx1：外侧邻
        var far = PlaceReady(ctx, 0, 7, Body("GOF67_R_FAR", 1, 1, 10));
        var attacker = PlaceReady(ctx, 0, 8, Body("GOF67_R_ATK", 3, 0, 20));
        var target = PlaceReady(ctx, 1, 2, Body("GOF67_R_ENEMY", 0, 0, 30));
        if (card == null || left == null || carrier == null || outer == null || far == null || attacker == null || target == null) { Ok(false, "POS.GOF67.right.fixture", "null"); return; }
        var raw = MobEvent300Rules.AdjacentUnits(ctx, carrier);
        int oH0 = outer.Health, oM0 = outer.MaxHealth, hero = ps.Warlord.Health, heroM = ps.Warlord.MaxHealth;
        int cH0 = carrier.Health, cM0 = carrier.MaxHealth, fH0 = far.Health, fM0 = far.MaxHealth, lH0 = left.Health, lM0 = left.MaxHealth, aH0 = attacker.Health, aM0 = attacker.MaxHealth;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool order = raw.Count == 2 && ReferenceEquals(raw[0], outer) && ReferenceEquals(raw[1], ps.Warlord);
        bool ok = rc == RuleCodes.OK && order
            && outer.Health == oH0 + 1 && outer.MaxHealth == oM0 + 1 && ps.Warlord.Health == hero + 1 && ps.Warlord.MaxHealth == heroM + 1
            && carrier.Health == cH0 && carrier.MaxHealth == cM0 && far.Health == fH0 && far.MaxHealth == fM0
            && left.Health == lH0 && left.MaxHealth == lM0 && attacker.Health == aH0 && attacker.MaxHealth == aM0
            && CountersExact(1, 0, 0, 2);
        Ok(ok, "POS.GOF67.rightInnermost.outerIdx1+ownWarlordEach+1health+1max.otherWingFarSelfAttackerUntouched",
           "rc=" + rc + " raw=" + Names(raw) + " carrier{" + Stats(carrier) + "} outer{" + Stats(outer) + "} hero{" + Stats(ps.Warlord) + "} far{" + Stats(far) + "} left{" + Stats(left) + "} | " + Counters());
        var ev = LastEv;
        Ok(ev != null && ev.ReceiverSlot == 5 && ReferenceEquals(ev.Receiver, carrier), "POS.GOF67.rightInnermost.snapshot.receiverSlot5", "ev=" + (ev == null ? "null" : ev.ToString()));
    }

    static void EdgeGof67AdjacentRemnantExcluded(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF67");
        var ctx = Ctx(pool, 4923); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 3, card);
        var remnant = PlaceReady(ctx, 0, 2, Body("GOF67_REMNANT", 0, 0, 1));
        var attacker = PlaceReady(ctx, 0, 8, Body("GOF67_RM_ATK", 3, 0, 20));
        var target = PlaceReady(ctx, 1, 2, Body("GOF67_RM_ENEMY", 0, 0, 30));
        if (card == null || carrier == null || remnant == null || attacker == null || target == null) { Ok(false, "EDGE.GOF67.remnant.fixture", "null"); return; }
        remnant.IsRemnant = true;
        var raw = MobEvent300Rules.AdjacentUnits(ctx, carrier);
        int hero = ps.Warlord.Health, heroM = ps.Warlord.MaxHealth;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool rawHas = raw.Count == 2 && ReferenceEquals(raw[0], remnant) && ReferenceEquals(raw[1], ps.Warlord);
        bool ok = rc == RuleCodes.OK && rawHas && remnant.IsRemnant && remnant.Health == 1 && remnant.MaxHealth == 1
            && ps.Warlord.Health == hero + 1 && ps.Warlord.MaxHealth == heroM + 1
            && CountersExact(1, 0, 0, 1);
        Ok(ok, "EDGE.GOF67.adjacentRemnant.rawPoolIncludesRemnant.targetGateExcludeRemnants0DropsIt.onlyWarlordBuffed.applied1",
           "rc=" + rc + " raw=" + Names(raw) + " remnant{" + Stats(remnant) + "} hero{" + Stats(ps.Warlord) + "} | " + Counters());
    }

    static void NegGof67SelfAndRanged(List<CardDef> pool)
    {
        // 自己攻击：攻击者分支 return，不触发自己的 Mob
        ResetCounters();
        var card = Get(pool, "GOF67");
        var ctx = Ctx(pool, 4924); var ps = ctx.Players[0];
        var carrier = PlaceReady(ctx, 0, 2, card);
        var outer = PlaceReady(ctx, 0, 3, Body("GOF67_SELF_ALLY", 1, 1, 10));
        var target = PlaceReady(ctx, 1, 2, Body("GOF67_SELF_ENEMY", 0, 0, 30));
        if (card == null || carrier == null || outer == null || target == null) { Ok(false, "NEG.GOF67.self.fixture", "null"); return; }
        int oH0 = outer.Health, oM0 = outer.MaxHealth, hero = ps.Warlord.Health, heroM = ps.Warlord.MaxHealth, cH0 = carrier.Health, cM0 = carrier.MaxHealth, a0 = carrier.Attack;
        int rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK && target.IsAlive && target.Health == 30 - a0
            && outer.Health == oH0 && outer.MaxHealth == oM0 && ps.Warlord.Health == hero && ps.Warlord.MaxHealth == heroM && carrier.Health == cH0 && carrier.MaxHealth == cM0
            && MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0 && LastEv == null && OthersZero() && !LogsContain(ctx, "结构化Mob300·");
        Ok(ok, "NEG.GOF67.selfAttacks.notTriggeredOwnMob.adjacentAllUntouched",
           "rc=" + rc + " targetHp=" + target.Health + " carrier{" + Stats(carrier) + "} outer{" + Stats(outer) + "} hero{" + Stats(ps.Warlord) + "} | " + Counters());
        // 旁观的远程攻击：只走 Regiment 301，不触发 Mob
        ResetCounters();
        var ctx2 = Ctx(pool, 4925); var ps2 = ctx2.Players[0];
        var carrier2 = PlaceReady(ctx2, 0, 3, card);
        var outer2 = PlaceReady(ctx2, 0, 2, Body("GOF67_RNG_ALLY", 1, 1, 10));
        var atk2 = PlaceReady(ctx2, 0, 8, Body("GOF67_RNG_ATK", 1, 5, 20));
        var target2 = PlaceReady(ctx2, 1, 2, Body("GOF67_RNG_ENEMY", 0, 0, 30));
        if (card == null || carrier2 == null || outer2 == null || atk2 == null || target2 == null) { Ok(false, "NEG.GOF67.ranged.fixture", "null"); return; }
        int oH2 = outer2.Health, oM2 = outer2.MaxHealth, hero2 = ps2.Warlord.Health, heroM2 = ps2.Warlord.MaxHealth, cH2 = carrier2.Health, cM2 = carrier2.MaxHealth;
        int rc2 = RuleCore.DeclareAttack(ctx2, 0, 8, 1, 2, true); RuleCore.PumpActionQueues(ctx2);
        bool ok2 = rc2 == RuleCodes.OK && target2.IsAlive && target2.Health == 30 - 5
            && outer2.Health == oH2 && outer2.MaxHealth == oM2 && ps2.Warlord.Health == hero2 && ps2.Warlord.MaxHealth == heroM2 && carrier2.Health == cH2 && carrier2.MaxHealth == cM2
            && MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0 && LastEv == null && OthersZero() && !LogsContain(ctx2, "结构化Mob300·");
        Ok(ok2, "NEG.GOF67.rangedAttack.bystanderMobNotTriggered.originalRegiment301Only",
           "rc=" + rc2 + " targetHp=" + target2.Health + " carrier{" + Stats(carrier2) + "} outer{" + Stats(outer2) + "} hero{" + Stats(ps2.Warlord) + "} | " + Counters());
    }

    // ==================================================================
    //  多接收者：GOF70 + GOF67 同一次自然近战同时触发（各自快照/载荷互不串）
    // ==================================================================
    static void PosMultiReceiverGof70AndGof67(List<CardDef> pool)
    {
        ResetCounters();
        var c70 = Get(pool, "GOF70"); var c67 = Get(pool, "GOF67");
        var ctx = Ctx(pool, 4930); var ps = ctx.Players[0]; var os = ctx.Players[1];
        var atk = PlaceReady(ctx, 0, 8, Body("MULTI_ATK", 3, 0, 20));
        var g67 = PlaceReady(ctx, 0, 3, c67);       // 左翼 idx0：相邻 = [外侧 idx1=GOF70, 己方督军]
        var g70 = PlaceReady(ctx, 0, 2, c70);       // 左翼 idx1
        var target = PlaceReady(ctx, 1, 2, Body("MULTI_ENEMY", 0, 0, 40));
        if (c70 == null || c67 == null || atk == null || g67 == null || g70 == null || target == null) { Ok(false, "POS.MULTI.fixture", "null"); return; }
        int a70 = g70.Attack, r70 = g70.RangedAttack, ar70 = g70.Armor, h70 = g70.Health, m70 = g70.MaxHealth;
        int a67 = g67.Attack, r67 = g67.RangedAttack, ar67 = g67.Armor, h67 = g67.Health, m67 = g67.MaxHealth;
        int hero = ps.Warlord.Health, heroM = ps.Warlord.MaxHealth, osHero = os.Warlord.Health, atkH = atk.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool g70ok = g70.Attack == a70 + 2 && g70.RangedAttack == r70 && g70.Armor == ar70 + 1 && g70.Health == h70 + 1 && g70.MaxHealth == m70 + 1 && g70.TempBuffs.Count == 0;
        bool g67ok = g67.Attack == a67 && g67.RangedAttack == r67 && g67.Armor == ar67 && g67.Health == h67 && g67.MaxHealth == m67;
        bool rest = ps.Warlord.Health == hero + 1 && ps.Warlord.MaxHealth == heroM + 1 && os.Warlord.Health == osHero && atk.Health == atkH
            && target.IsAlive && target.Health == 40 - 3;
        bool count = CountersExact(2, 0, 0, 3) && CountTriggerEvents(ctx, g70, "mob") == 1 && CountTriggerEvents(ctx, g67, "mob") == 1
            && LogsContain(ctx, "结构化Mob300·GOF70") && LogsContain(ctx, "结构化Mob300·GOF67") && LastEv != null;
        Ok(rc == RuleCodes.OK && g70ok && g67ok && rest && count, "POS.MULTI.sameMeleeAttack.twoFriendlyReceivers.GOF70selfBuff+GOF67adjacentBuffs.gOF70AlsoGets+1health",
           "rc=" + rc + " g70{" + Stats(g70) + "} base=" + a70 + "/" + r70 + "/" + ar70 + "/" + h70 + "/" + m70 + " g67{" + Stats(g67) + "} hero{" + Stats(ps.Warlord) + "} | " + Counters() + " lastEv=" + (LastEv == null ? "null" : LastEv.ToString()));
    }

    // ==================================================================
    //  孤儿 / 缺输入：闸 Unsupported ⇒ Handles=false、TryExecute=false 不认领（交回旧路）
    // ==================================================================
    static void NegOrphanAndMissingInputs(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "GOF70");
        var orphan = PlaceOnly(card);   // 不在棋盘、OwnerSeat=0 ⇒ slot=-1，abilityContext Play(0) 判不了? / 若 IsRightContext false 则 Reject 认领0效果。两种都不得施加
        var g = RuleCore.StructuredMob300EvaluateKeywordForTest(null, orphan, "mob", null);
        Ok(g == null, "NEG.orphan.nullCtx.evaluateReturnsNull.notOwned", "g=" + (g == null ? "null" : g.ToString()));
        var ctx = Ctx(pool, 4940);
        var orphan2 = new UnitState(ctx.NewInstance(card), false);   // 无 OwnerSeat、不在棋盘
        bool handles = RuleCore.StructuredMob300HandlesKeywordForTest(ctx, orphan2, "mob", null);
        bool owns = RuleCore.StructuredMob300OwnsKeywordForTest(card, "mob");
        Ok(!handles && owns && MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0,
           "NEG.orphan.ownerless.offBoard.handlesFalse.oldPathFallback.shapeStillOwned",
           "handles=" + handles + " owns=" + owns + " | " + Counters());
        bool badArgs = !RuleCore.StructuredMob300HandlesKeywordForTest(ctx, null, "mob", null)
            && !RuleCore.StructuredMob300HandlesKeywordForTest(ctx, PlaceReady(ctx, 0, 2, card), "rally", null)
            && !RuleCore.StructuredMob300HandlesTriggerForTest(ctx, null, 300, null, null);
        Ok(badArgs, "NEG.handles.nullCarrier/wrongKeyword/notOurs => false", "counters=" + Counters());
        // 纯形状数值入口：handles trigger300 on in-play carrier true；其它 trigger false
        var ctx2 = Ctx(pool, 4941);
        var inPlay = PlaceReady(ctx2, 0, 2, card);
        bool trigOk = RuleCore.StructuredMob300HandlesTriggerForTest(ctx2, inPlay, 300, null, null) && !RuleCore.StructuredMob300HandlesTriggerForTest(ctx2, inPlay, 301, null, null) && MExec == 0;
        Ok(trigOk, "NEG.handlesTrigger.numeric300.onInPlayCarrier.decidable.otherNumberFalse.noCounters", "counters=" + Counters());
    }

    // ==================================================================
    //  回归：已实现 GOF14 / GOF81 / GOF9 仍由各自既有 owner 认领且效果照旧，本 owner 不抢行
    // ==================================================================
    static void RegressExistingThreeMobOwners(List<CardDef> pool)
    {
        ResetCounters();
        var g14 = Get(pool, "GOF14"); var g81 = Get(pool, "GOF81"); var g9 = Get(pool, "GOF9");
        var ctx = Ctx(pool, 4950); var os = ctx.Players[1];
        var atk = PlaceReady(ctx, 0, 8, Body("REGRESS_ATK", 1, 0, 20));
        var u14 = PlaceReady(ctx, 0, 5, g14);
        var u81 = PlaceReady(ctx, 0, 6, g81);
        var u9 = PlaceReady(ctx, 0, 7, g9);
        var target = PlaceReady(ctx, 1, 2, Body("REGRESS_ENEMY", 0, 0, 30));
        if (g14 == null || g81 == null || g9 == null || atk == null || u14 == null || u81 == null || u9 == null || target == null) { Ok(false, "REGRESS.fixture", "null"); return; }
        int a14 = u14.Attack, a81 = u81.Attack, h14 = u14.Health, h81 = u81.Health, h9 = u9.Health, osHero0 = os.Warlord.Health, tgt0 = target.Health;
        int beforeEnemyTotal = target.Health + os.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        int afterEnemyTotal = (target.IsAlive ? target.Health : 0) + (os.Warlord.IsAlive ? os.Warlord.Health : 0);
        bool ok = rc == RuleCodes.OK
            && u14.Attack == a14 + 1 && u14.Health == h14                       // GOF14 W1: +1 melee permanent
            && u81.Attack == a81 && u81.Health == h81 && KwRaw(u81, "blast") >= 1   // GOF81 W2: Blast 1 until end of turn
            && u9.Health == h9                                                  // GOF9 itself unharmed
            && beforeEnemyTotal - afterEnemyTotal >= 1 + 1                      // atk 1 + GOF9 random 1..2
            && MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0 && LastEv == null && !LogsContain(ctx, "结构化Mob300·")
            && ScbExec == 1 && TraitExec == 1 && DhExec == 1;
        Ok(ok, "REGRESS.existing.GOF14_W1.GOF81_W2.GOF9_B02.stillOwnedAndFiredOnce.mob300Zero.noDoubleDispatch",
           "rc=" + rc + " u14{" + Stats(u14) + "} baseAtk=" + a14 + " u81{" + Stats(u81) + "} blast=" + KwRaw(u81, "blast") + " u9{" + Stats(u9) + "} enemyTotal=" + beforeEnemyTotal + "->" + afterEnemyTotal + " | " + Counters());
    }

    // ==================================================================
    //  DRIFT：内存改活 truth DTO（finally 还原原文）⇒ 本 owner 不再认领；真实攻击后本 owner 计数全 0
    // ==================================================================
    static void DriftAttack(List<CardDef> pool, string original, string id, string what, Action<CardAbilitiesTruth.AbilityDto, CardAbilitiesTruth.LogicDto> mutate, int seed)
    {
        bool owns = true; bool handles = false; bool mutated = false; bool clean = true; int rc = -99; bool zero = false; bool noLog = false;
        try
        {
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null || tc.abilities == null || tc.abilities.Length < 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1)
            { Ok(false, "DRIFT." + id + ".mutate[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc.abilities[0], tc.abilities[0].logic[0]); mutated = true;
            ResetCounters();
            var card = Get(pool, id);
            owns = RuleCore.StructuredMob300OwnsKeywordForTest(card, "mob") || RuleCore.StructuredMob300OwnsTriggerForTest(card, 300);
            var ctx = Ctx(pool, seed);
            var attacker = PlaceReady(ctx, 0, 2, Body("DRIFT_ATK", 3, 0, 20));
            var carrier = PlaceReady(ctx, 0, 3, card);
            var foe = PlaceReady(ctx, 1, 2, Body("DRIFT_FOE", 0, 0, 30));
            var probe = attacker != null && carrier != null && foe != null
                ? MobEvent300Rules.CaptureUnitAttacked(ctx, carrier, 0, 3, attacker, foe, 1) : null;
            handles = carrier != null && RuleCore.StructuredMob300HandlesKeywordForTest(ctx, carrier, "mob", probe);
            try { if (attacker != null && carrier != null && foe != null) { rc = RuleCore.DeclareAttack(ctx, 0, 2, 1, 2, false); RuleCore.PumpActionQueues(ctx); } }
            catch (Exception e) { clean = false; what += " [entry threw " + e.GetType().Name + "]"; }
            zero = MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0 && LastEv == null;
            noLog = !LogsContain(ctx, "结构化Mob300·");
            Ok(mutated && !owns && !handles && zero && noLog && clean, "DRIFT." + id + ".mutate[" + what + "].notOwned.notHandled.mobCounters0.noMobLog.oldPath",
               "owns=" + owns + " handles=" + handles + " attackRc=" + rc + " clean=" + clean + " | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT." + id + ".mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void DriftGof70(List<CardDef> pool, string original)
    {
        DriftAttack(pool, original, "GOF70", "ability.trigger 300->301", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.trigger = 301; }, 4960);
        DriftAttack(pool, original, "GOF70", "ability.abilityContext 0->40", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.abilityContext = 40; }, 4961);
        DriftAttack(pool, original, "GOF70", "ability.randomAbilityChoice 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.randomAbilityChoice = 1; }, 4962);
        DriftAttack(pool, original, "GOF70", "ability.actingCardCriteria added ta20", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20 }; }, 4963);
        DriftAttack(pool, original, "GOF70", "logic.chosenAbility 40->30", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 30; }, 4964);
        DriftAttack(pool, original, "GOF70", "logic.playersAffected 0->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.playersAffected = 10; }, 4965);
        DriftAttack(pool, original, "GOF70", "logic.targetCriteria.targetsAffected 20->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.targetsAffected = 10; }, 4966);
        DriftAttack(pool, original, "GOF70", "logic.buff.buffType 1->2", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.buffType = 2; }, 4967);
        DriftAttack(pool, original, "GOF70", "logic.buff.meleeAttackChange 2->3", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.meleeAttackChange = 3; }, 4968);
        DriftAttack(pool, original, "GOF70", "logic.buff.armourChange 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.armourChange = 0; }, 4969);
        DriftAttack(pool, original, "GOF70", "logic.buff.untilEndOfTurn 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.untilEndOfTurn = 1; }, 4970);
        DriftAttack(pool, original, "GOF70", "logic.buff.doNotStack 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.doNotStack = 1; }, 4971);
        DriftAttack(pool, original, "GOF70", "logic.buff.extrinsic 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.extrinsic = 1; }, 4972);
        DriftAttack(pool, original, "GOF70", "logic.furtherMultiplier 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.furtherMultiplier = 1; }, 4973);
        DriftAttack(pool, original, "GOF70", "logic.damage sibling min1/max1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.damage = new CardAbilitiesTruth.DamageDto { minDamage = 1, maxDamage = 1 }; }, 4974);
    }

    static void DriftGof67(List<CardDef> pool, string original)
    {
        DriftAttack(pool, original, "GOF67", "ability.trigger 300->301", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.trigger = 301; }, 4990);
        DriftAttack(pool, original, "GOF67", "ability.abilityContext 0->40", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.abilityContext = 40; }, 4991);
        DriftAttack(pool, original, "GOF67", "ability.randomAbilityChoice 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.randomAbilityChoice = 1; }, 4992);
        DriftAttack(pool, original, "GOF67", "ability.boardCriteria added ta10 friendly", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; }, 4993);
        DriftAttack(pool, original, "GOF67", "logic.chosenAbility 30->40", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.chosenAbility = 40; }, 4994);
        DriftAttack(pool, original, "GOF67", "logic.playersAffected 0->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.playersAffected = 10; }, 4995);
        DriftAttack(pool, original, "GOF67", "logic.targetCriteria.targetsAffected 100->10", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.targetsAffected = 10; }, 4996);
        DriftAttack(pool, original, "GOF67", "logic.targetCriteria.friendlyUnits 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.friendlyUnits = 0; }, 4997);
        DriftAttack(pool, original, "GOF67", "logic.targetCriteria.includeHero 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.includeHero = 0; }, 4998);
        DriftAttack(pool, original, "GOF67", "logic.targetCriteria.includeMinions 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.includeMinions = 0; }, 4999);
        DriftAttack(pool, original, "GOF67", "logic.targetCriteria.conditionsFilter 0->220", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.conditionsFilter = 220; }, 5000);
        DriftAttack(pool, original, "GOF67", "logic.targetCriteria.maxTargets 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.targetCriteria.maxTargets = 1; }, 5001);
        DriftAttack(pool, original, "GOF67", "logic.buff.buffType 1->3", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.buffType = 3; }, 5002);
        DriftAttack(pool, original, "GOF67", "logic.buff.healthChange 1->2", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.healthChange = 2; }, 5003);
        DriftAttack(pool, original, "GOF67", "logic.buff.healthChange 1->0", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.healthChange = 0; }, 5004);
        DriftAttack(pool, original, "GOF67", "logic.buff.armourChange 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.armourChange = 1; }, 5005);
        DriftAttack(pool, original, "GOF67", "logic.buff.trait 0->350", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.trait = 350; }, 5006);
        DriftAttack(pool, original, "GOF67", "logic.buff.untilPlayerTurnStart 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.untilPlayerTurnStart = 1; }, 5007);
        DriftAttack(pool, original, "GOF67", "logic.buff.doNotStack 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.buff.doNotStack = 1; }, 5008);
        DriftAttack(pool, original, "GOF67", "logic.furtherMultiplier 0->1", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.furtherMultiplier = 1; }, 5009);
        DriftAttack(pool, original, "GOF67", "logic.summon sibling unitsToSummon[GOF4]", delegate (CardAbilitiesTruth.AbilityDto ab, CardAbilitiesTruth.LogicDto lg) { lg.summon = new CardAbilitiesTruth.SummonDto { unitsToSummon = new[] { "GOF4" } }; }, 5010);
    }

    static void DriftRestored(List<CardDef> pool)
    {
        ResetCounters();
        var g70 = Get(pool, "GOF70"); var g67 = Get(pool, "GOF67");
        bool back = RuleCore.StructuredMob300OwnsKeywordForTest(g70, "mob") && RuleCore.StructuredMob300OwnsKeywordForTest(g67, "mob")
            && RuleCore.StructuredMob300OwnsTriggerForTest(g70, 300) && RuleCore.StructuredMob300OwnsTriggerForTest(g67, 300);
        Ok(back && MExec == 0 && MRej == 0 && MUnsup == 0 && MApplied == 0, "DRIFT.restored.bothRows.ownedAgain.noCountersYet", "back=" + back + " | " + Counters());
        var ctx = Ctx(pool, 5011); var ps = ctx.Players[0];
        var atk = PlaceReady(ctx, 0, 8, Body("DRIFT_REST_ATK", 3, 0, 20));
        var g67u = PlaceReady(ctx, 0, 3, g67);
        var g70u = PlaceReady(ctx, 0, 2, g70);
        var foe = PlaceReady(ctx, 1, 2, Body("DRIFT_REST_FOE", 0, 0, 40));
        if (atk == null || g67u == null || g70u == null || foe == null) { Ok(false, "DRIFT.restored.fixture", "null"); return; }
        int a70 = g70u.Attack, ar70 = g70u.Armor, h70 = g70u.Health, m70 = g70u.MaxHealth, hero = ps.Warlord.Health;
        int rc = RuleCore.DeclareAttack(ctx, 0, 8, 1, 2, false); RuleCore.PumpActionQueues(ctx);
        bool ok = rc == RuleCodes.OK && g70u.Attack == a70 + 2 && g70u.Armor == ar70 + 1 && g70u.Health == h70 + 1 && g70u.MaxHealth == m70 + 1
            && ps.Warlord.Health == hero + 1 && CountersExact(2, 0, 0, 3) && LogsContain(ctx, "结构化Mob300·GOF70") && LogsContain(ctx, "结构化Mob300·GOF67");
        Ok(ok, "DRIFT.restored.realMeleeAttack.bothRowsFiredAgain.GOF70+2/+1health/armour.GOF67buffsAdjacentG70andHero",
           "rc=" + rc + " g70{" + Stats(g70u) + "} base=" + a70 + "/" + ar70 + "/" + h70 + "/" + m70 + " hero{" + Stats(ps.Warlord) + "} | " + Counters());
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
            Ok(pool != null && pool.Count >= 1142, "data.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            CardAbilitiesTruth.WarmUp();
            Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "data.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            var raw = Resources.Load<TextAsset>("cards_truth");
            originalTruth = raw != null ? raw.text : null;
            Ok(!string.IsNullOrEmpty(originalTruth), "data.truth.rawText.loaded", "len=" + (originalTruth == null ? -1 : originalTruth.Length));
            if (pool == null || pool.Count == 0 || string.IsNullOrEmpty(originalTruth)) return;
            ResetCounters();

            Try(delegate { SectionData(pool); }, "DATA");
            Try(delegate { InfraAdjacencyAndTruthContext(pool); }, "INFRA");
            Try(delegate { InfraNumericTriggerEntryDirect(pool); }, "INFRA_NUMERIC_TRIGGER");
            Try(delegate { PosGof70RealMelee(pool); }, "POS_GOF70");
            Try(delegate { NegGof70SelfAttacks(pool); }, "NEG_GOF70_SELF");
            Try(delegate { NegGof70RangedAttack(pool); }, "NEG_GOF70_RANGED");
            Try(delegate { EdgeGof70ExtraTriggerReentry(pool); }, "EDGE_GOF70_EXTRA");
            Try(delegate { PosGof67LeftInnermostGluesHeroAndOuter(pool); }, "POS_GOF67_LEFT_INNERMOST");
            Try(delegate { PosGof67LeftMidInnerAndOuterNotHero(pool); }, "POS_GOF67_LEFT_MID");
            Try(delegate { PosGof67RightInnermostSymmetric(pool); }, "POS_GOF67_RIGHT_INNERMOST");
            Try(delegate { EdgeGof67AdjacentRemnantExcluded(pool); }, "EDGE_GOF67_REMNANT");
            Try(delegate { NegGof67SelfAndRanged(pool); }, "NEG_GOF67_SELF_RANGED");
            Try(delegate { PosMultiReceiverGof70AndGof67(pool); }, "POS_MULTI");
            Try(delegate { NegOrphanAndMissingInputs(pool); }, "NEG_ORPHAN_INPUTS");
            Try(delegate { RegressExistingThreeMobOwners(pool); }, "REGRESS_EXISTING");
            Try(delegate { DriftGof70(pool, originalTruth); }, "DRIFT_GOF70");
            Try(delegate { DriftGof67(pool, originalTruth); }, "DRIFT_GOF67");
            expectedDrift = 15 + 21;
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
            for (int i = 0; i < OwnedIds.Length; i++) if (!Covered.Contains(OwnedIds[i])) { missing++; Debug.LogError(Tag + " GAP " + OwnedIds[i] + " | 真实攻击正例未走到"); }
            Gap = missing;
            ResetCounters();
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap + " (expectedDrift=" + expectedDrift + ")");
        }
    }
}
