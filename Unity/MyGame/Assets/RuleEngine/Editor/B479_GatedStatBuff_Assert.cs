// B479_GatedStatBuff_Assert.cs — 会话 479 · W8-R3「B03-spirit600 带 ability 级闸门的永久 addStats」Editor 断言（TAG [B479GSB]）
//
// 覆盖 Core/StructuredAbility_GatedStatBuff.cs 自有白名单 5 行 / 5 卡（全部经真实 spirit600 gated 入口，与 R2 同一 wrapper）：
//   ASH83 Autarch      1 石 · ca30 ta10 己方随从含自己 · +1 近战 +1 远程 +1 生命（永久）
//   ASH8  Warlock      1 石 · ca30 ta10 己方随从含自己 · +1 远程 +1 生命（永久）
//   ASH14 Wraithblade  1 石 · ca40 ta20 self · 护甲 +2（永久）
//   ASH20 Wraithguard  1 石 · ca40 ta20 self · +2 远程 +2 生命（永久）
//   ASH32 Wraithlord   3 石 · ca40 ta20 self · +4 近战 +4 远程 +2 生命（永久）
//
// 真实入口（非测试直调内部）：RuleCore.PlayCard（手牌 → 扣能量 → 落场 → ResolveSpiritAbility → 队列 → SpiritAbilityDeferred →
//   ResolveSpiritGroupWithGatedTraitR2 → R2 未命中 → TryExecuteStructuredGatedStatBuffSpirit）+ PumpActionQueues（B478/R2 同款 PlayFromHand 夹具）。
// 正例（每行）：精确扣 triggerValue 颗灵魂石（初始 tv+2 → 余 2）、扣能量 = 卡价、载体/命中友军四项增量精确（Attack/RangedAttack/Armor/Health/MaxHealth）、
//   未命中对象（督军/督军/敌方/残骸/不该中的友军）逐格 0、无 TempBuff、四档 RevertBuffs 撤 0 条且数值不变、完整回合往返（两拍 End+Begin）后永久仍在；
//   本 owner 计数恰一次且 Applied=命中数，R1/R2/W1/其余结构化 owner 计数全 0。
// 边界：石恰等于 triggerValue（1→0 / 3→0）⇒ Pass；ResolveSpiritAbilityForced（Cosmic Serpent 免付档、acting≠this）石 0 亦 Pass 且不扣石（ASH32）。
// 负例：石不足（tv-1：0 或 2）⇒ 闸 Reject、不扣石、四项增量全 0、载体照常以原数值落场、旧 ResolveOps 不跑；其余 1137 张池卡无一被认领（错卡型不认领 + 全池扫描）；
//   R2 五张 spirit 仍归 R2（ASH33 真打出 R2 计数命中、本 owner 0）；旧文本灵魂石卡 ASH34 Avatar of Khaine 真打出仍走旧路（付 2 → 0、本 owner/R2/R1/W1 计数 0）。
// DRIFT：只改内存 live truth DTO（finally InstallFromJson(original) 还原）—— trigger/triggerValue/priority/abilityContext/randomAbilityChoice/
//   actingCardCriteria/boardCriteria/multiCountCriteria/logic ca/pa/fm/multiplier/兄弟 damage/buff buffType/值/0 值/时长/extrinsic/valueOptions/
//   permanentBuff/costChange/目标 criteria 任一漂移 ⇒ 不认领；真实漂移态（ASH14 armourChange 2→3）真 PlayCard：本 owner 计数 0、旧正文照常付出 1 石并给护甲 2。
// 口径：本代理只做 Roslyn 类型检查 + Python 静态自检；**未运行 Unity / Editor / Player / 原版**。是否通过以主对话 Unity batchmode 实跑日志为准。
// 独立运行：Unity -batchmode -projectPath d:/4/Unity/MyGame -executeMethod B479_GatedStatBuff_Assert.Run -logFile <日志>
using System;
using System.Collections.Generic;
using RuleEngine;
using UnityEngine;

public static class B479_GatedStatBuff_Assert
{
    const string Tag = "[B479GSB]";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }
    public static int Gap { get; private set; }
    static readonly HashSet<string> Covered = new HashSet<string>(StringComparer.Ordinal);

    sealed class Spec
    {
        public string Id, Name;
        public int Tv, Ca, Ta, Dm, Dr, Da, Dh;
    }

    /// <summary>truth 逐行审计值（cards_truth.json 本轮现读）：id / 名 / triggerValue / ca / ta / ΔMelee / ΔRanged / ΔArmour / ΔHealth。</summary>
    static readonly Spec[] Specs =
    {
        new Spec { Id = "ASH83", Name = "Autarch",     Tv = 1, Ca = 30, Ta = 10, Dm = 1, Dr = 1, Da = 0, Dh = 1 },
        new Spec { Id = "ASH8",  Name = "Warlock",     Tv = 1, Ca = 30, Ta = 10, Dm = 0, Dr = 1, Da = 0, Dh = 1 },
        new Spec { Id = "ASH14", Name = "Wraithblade", Tv = 1, Ca = 40, Ta = 20, Dm = 0, Dr = 0, Da = 2, Dh = 0 },
        new Spec { Id = "ASH20", Name = "Wraithguard", Tv = 1, Ca = 40, Ta = 20, Dm = 0, Dr = 2, Da = 0, Dh = 2 },
        new Spec { Id = "ASH32", Name = "Wraithlord",  Tv = 3, Ca = 40, Ta = 20, Dm = 4, Dr = 4, Da = 0, Dh = 2 },
    };

    static Spec SpecOf(string id)
    {
        for (int i = 0; i < Specs.Length; i++) if (Specs[i].Id == id) return Specs[i];
        return null;
    }

    static void Ok(bool cond, string name, string detail = "")
    {
        if (cond) { Pass++; Debug.Log(Tag + " PASS " + name + (detail == "" ? "" : " | " + detail)); }
        else { Fail++; Debug.LogError(Tag + " FAIL " + name + (detail == "" ? "" : " | " + detail)); }
    }

    static void Try(Action a, string section)
    {
        try { a(); }
        catch (Exception e) { Ok(false, section + ".exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
    }

    // ==================================================================
    //  夹具 / 读数（照 B478_GatedTraitR2_Assert 已实跑绿的同一套）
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

    /// <summary>真实 NewBattle 夹具（同 B478 R2）：测试督军 + 清空起手 + 各垫 24 张白板防疲劳。</summary>
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var d0 = new List<CardDef> { new CardDef("B479GSB_HERO0", "Hero0", "hero", "", null, "Test", 0, 2, 30, 0, null, subtype: "Warlord") };
        var d1 = new List<CardDef> { new CardDef("B479GSB_HERO1", "Hero1", "hero", "", null, "Test", 0, 2, 30, 0, null, subtype: "Warlord") };
        var ctx = RuleCore.NewBattle(d0, d1, seed: seed, shuffle: false, cardPool: pool);
        RuleCore.PumpActionQueues(ctx);
        for (int p = 0; p < 2; p++)
        {
            ctx.Players[p].Hand.Clear(); ctx.Players[p].Deck.Clear(); ctx.Players[p].Discard.Clear();
            ctx.Players[p].Energy = 20; ctx.Players[p].MaxEnergy = 20;
        }
        var blank = new CardDef("B479GSB_BLANK_DECK", "BlankDeckCard", "unit", "", "common", "Test", 1, 0, 1, 0);
        for (int p = 0; p < 2; p++) for (int i = 0; i < 24; i++) ctx.Players[p].Deck.Add(ctx.NewInstance(blank));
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
        RuleCore.ResetStructuredGatedStatBuffForTest();
    }

    static int GsbExec { get { return RuleCore.StructuredGatedStatBuffExecutionsForTest; } }
    static int GsbRej { get { return RuleCore.StructuredGatedStatBuffRejectedForTest; } }
    static int GsbUnsup { get { return RuleCore.StructuredGatedStatBuffUnsupportedForTest; } }
    static int GsbApplied { get { return RuleCore.StructuredGatedStatBuffAppliedTargetsForTest; } }
    static int R2Exec { get { return RuleCore.StructuredGatedTraitR2ExecutionsForTest; } }
    static int R2Rej { get { return RuleCore.StructuredGatedTraitR2RejectedForTest; } }
    static int R2Unsup { get { return RuleCore.StructuredGatedTraitR2UnsupportedForTest; } }
    static int R2Applied { get { return RuleCore.StructuredGatedTraitR2AppliedTargetsForTest; } }
    static int R1Exec { get { return RuleCore.StructuredGatedTraitExecutionsForTest; } }
    static int W2Trait { get { return RuleCore.StructuredTraitBuffExecutionsForTest; } }
    static int ScbExec { get { return RuleCore.StructuredStatCostBuffExecutionsForTest; } }
    static int TimedExec { get { return RuleCore.StructuredTimedStatBuffExecutionsForTest; } }
    static int CostExec { get { return RuleCore.StructuredCostBuffExecutionsForTest; } }
    static int DhExec { get { return RuleCore.StructuredDamageHealExecutionsForTest; } }
    static int W3Exec { get { return RuleCore.StructuredDamageHealWave3ExecutionsForTest; } }
    static int W4Exec { get { return RuleCore.StructuredDamageHealWave4ExecutionsForTest; } }
    static int PilotExec { get { return RuleCore.StructuredPilotExecutionsForTest; } }
    static int DrawExec { get { return RuleCore.StructuredDrawDeckExecutionsForTest; } }
    static int TgExec { get { return RuleCore.StructuredTalentGrantExecutionsForTest; } }

    /// <summary>其它所有结构化 owner 计数必须为 0（本行只由 W8-R3 GSB 认领一次；R2/R1/W1/B02… 都不许动）。</summary>
    static bool OthersZero()
    {
        return R2Exec == 0 && R2Rej == 0 && R2Unsup == 0 && R2Applied == 0 && R1Exec == 0 && W2Trait == 0 && ScbExec == 0 && TimedExec == 0
            && CostExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && PilotExec == 0 && DrawExec == 0 && TgExec == 0;
    }
    static string Counters()
    {
        return "gsb(exec,rej,unsup,applied)=" + GsbExec + "/" + GsbRej + "/" + GsbUnsup + "/" + GsbApplied
            + " r2=" + R2Exec + "/" + R2Rej + "/" + R2Unsup + "/" + R2Applied + " r1=" + R1Exec + " w2=" + W2Trait + " scb=" + ScbExec + " timed=" + TimedExec
            + " cost=" + CostExec + " pilot=" + PilotExec + " dh=" + DhExec + " w3=" + W3Exec + " w4=" + W4Exec + " draw=" + DrawExec + " tg=" + TgExec;
    }
    static bool GsbExactly(int exec, int rej, int applied, int unsup = 0)
    {
        return GsbExec == exec && GsbRej == rej && GsbApplied == applied && GsbUnsup == unsup && OthersZero();
    }

    sealed class Snap
    {
        public int Atk, Rng, Arm, Hp, Max, Temp;
        public static Snap Of(UnitState u)
        {
            if (u == null) return new Snap { Atk = -999, Rng = -999, Arm = -999, Hp = -999, Max = -999, Temp = -999 };
            return new Snap { Atk = u.Attack, Rng = u.RangedAttack, Arm = u.Armor, Hp = u.Health, Max = u.MaxHealth, Temp = u.TempBuffs == null ? 0 : u.TempBuffs.Count };
        }
    }

    /// <summary>精确增量：四项投影 + MaxHealth 同生命增量。</summary>
    static bool Delta(UnitState u, Snap b, int dm, int dr, int da, int dh)
    {
        if (u == null || b == null) return false;
        return u.Attack - b.Atk == dm && u.RangedAttack - b.Rng == dr && u.Armor - b.Arm == da && u.Health - b.Hp == dh && u.MaxHealth - b.Max == dh;
    }
    static string Ds(UnitState u, Snap b)
    {
        if (u == null || b == null) return "null";
        return "Δ(atk,rng,arm,hp,max)=(" + (u.Attack - b.Atk) + "," + (u.RangedAttack - b.Rng) + "," + (u.Armor - b.Arm) + "," + (u.Health - b.Hp) + "," + (u.MaxHealth - b.Max) + ")";
    }

    /// <summary>四档到期全扫（同 B473 W1）：永久 addStats 不应被撤；返回撤掉条数之和。</summary>
    static int SweepAllExpiries(UnitState u)
    {
        if (u == null) return -1;
        return u.RevertBuffs(true, 0) + u.RevertBuffs(true, 1) + u.RevertBuffs(false, 0) + u.RevertBuffs(false, 1);
    }

    /// <summary>未上场的同卡新实例读数 = 「只部署、未吃 buff」的基线（Attack/Ranged/Armor/Health/MaxHealth 的打印真值）。</summary>
    static Snap Baseline(BattleContext ctx, CardDef card)
    {
        if (ctx == null || card == null) return new Snap { Atk = -999, Rng = -999, Arm = -999, Hp = -999, Max = -999, Temp = -999 };
        return Snap.Of(new UnitState(ctx.NewInstance(card), false));
    }

    // ==================================================================
    //  DATA
    // ==================================================================
    static void SectionData(List<CardDef> pool, string originalTruth)
    {
        var snaps = RuleCore.StructuredGatedStatBuffSnapshotsForTest();
        Ok(RuleCore.StructuredGatedStatBuffCountForTest == 5 && snaps != null && snaps.Length == 5, "DATA.gsb.count5", "count=" + RuleCore.StructuredGatedStatBuffCountForTest);
        Ok(RuleCore.StructuredGatedTraitR2CountForTest == 15 && RuleCore.StructuredGatedTraitCountForTest == 10 && RuleCore.StructuredStatCostBuffCountForTest == 30,
           "DATA.otherTables.untouched.r2_15.r1_10.w1_30", "r2=" + RuleCore.StructuredGatedTraitR2CountForTest + " r1=" + RuleCore.StructuredGatedTraitCountForTest + " w1=" + RuleCore.StructuredStatCostBuffCountForTest);

        int nRaw = 0, nCanon = 0, nOwn = 0, nSpec = 0, nTypeUnit = 0, nR2Disjoint = 0;
        var sb = new System.Text.StringBuilder();
        foreach (var s in snaps)
        {
            var sp = SpecOf(s.CardId);
            var card = Get(pool, s.CardId);
            if (originalTruth != null && originalTruth.Contains("\"id\":\"" + s.CardId + "\"")) nRaw++;
            var tc = CardAbilitiesTruth.Find(s.CardId);
            string gc = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? RuleCore.StructuredGatedStatBuffGateCanonForTest(tc.abilities[0]) : null;
            string lc = tc != null && tc.abilities != null && tc.abilities.Length == 1 && tc.abilities[0].logic != null && tc.abilities[0].logic.Length == 1 ? RuleCore.StructuredGatedStatBuffLogicCanonForTest(tc.abilities[0].logic[0]) : null;
            bool canon = gc == s.GateCanon && lc == s.LogicCanon;
            if (canon) nCanon++; else sb.Append(" [" + s.CardId + " gate=" + gc + " logic=" + lc + "]");
            bool own = card != null && RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(card);
            if (own) nOwn++;
            bool spec = sp != null && s.Name == sp.Name && s.TriggerNumber == 600 && s.AbilityContext == 0 && s.TriggerValue == sp.Tv && s.Ca == sp.Ca && s.Ta == sp.Ta
                        && s.Melee == sp.Dm && s.Ranged == sp.Dr && s.Armour == sp.Da && s.Health == sp.Dh && s.Pa == 0 && s.Expiry == 0
                        && (sp.Ca == 40 ? (s.FriendlyUnits == 0 && s.IncludeMinions == 0 && s.IncludeSelf == 0) : (s.FriendlyUnits == 1 && s.IncludeMinions == 1 && s.IncludeSelf == 1));
            if (spec) nSpec++; else sb.Append(" [specMismatch " + s.CardId + "]");
            if (card != null && string.Equals(card.Type, "unit", StringComparison.OrdinalIgnoreCase)) nTypeUnit++;
            if (card != null && !RuleCore.StructuredGatedTraitR2OwnsSpiritForTest(card) && !RuleCore.StructuredStatCostBuffOwnsKeywordForTest(card, "rally")) nR2Disjoint++;
        }
        Ok(nRaw == 5, "DATA.rawTruth.containsAll5Ids", "n=" + nRaw);
        Ok(nCanon == 5, "DATA.liveTruthDtoCanonicalEqualsSnapshot.all5", "n=" + nCanon + sb.ToString());
        Ok(nOwn == 5, "DATA.ownership.ownsOnlyDeclared5", "n=" + nOwn);
        Ok(nSpec == 5 && nTypeUnit == 5, "DATA.snapshots.equalTruthAuditSpec.all5.unit", "spec=" + nSpec + " unit=" + nTypeUnit);
        Ok(nR2Disjoint == 5, "DATA.disjointFromR2SpiritAndW1Keyword", "n=" + nR2Disjoint);

        // 全池扫描：本 owner 只认这 5 张（其余 1137 张池卡——含 R2 五张 spirit 与旧文本 spirit 卡——一张不碰）
        var owned = new List<string>();
        int poolN = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i];
            if (c == null) continue;
            poolN++;
            if (RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(c)) owned.Add(c.Id ?? "?");
        }
        owned.Sort(StringComparer.Ordinal);
        var want = new List<string>(); foreach (var s in snaps) want.Add(s.CardId); want.Sort(StringComparer.Ordinal);
        Ok(owned.Count == 5 && string.Join(",", owned.ToArray()) == string.Join(",", want.ToArray()) && poolN >= 1142,
           "DATA.fullPoolScan.only5Owned.noOtherCard", "pool=" + poolN + " owned=[" + string.Join(",", owned.ToArray()) + "]");
    }

    // ==================================================================
    //  POS：真 RuleCore.PlayCard → ResolveSpiritAbility(600) → 本 owner
    // ==================================================================
    static void Positive(List<CardDef> pool, Spec s, int seed)
    {
        Covered.Add(s.Id);
        ResetCounters();
        var card = Get(pool, s.Id);
        var ctx = Ctx(pool, seed);
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.SpiritStones = s.Tv + 2;                    // 多垫 2 颗：证明只扣 triggerValue，不扣光
        ps.Energy = 20; ps.MaxEnergy = 20;

        // 旁观/目标池：己方两个普通随从固定在 slot2/3；敌方随从 slot2；ca30 另放一个己方残骸（truth includeRemnants 缺席=0 ⇒ 不该中）
        var allyA = PlaceReady(ctx, 0, 2, Body("T3_ALLY_A_" + s.Id, 2, 1, 10));
        var allyB = PlaceReady(ctx, 0, 3, Body("T3_ALLY_B_" + s.Id, 1, 3, 8));
        var foe = PlaceReady(ctx, 1, 2, Body("T3_FOE_" + s.Id, 2, 2, 12));
        UnitState rem = null;
        if (s.Ca == 30)
        {
            rem = PlaceReady(ctx, 0, 1, Body("T3_ALLY_REMNANT_" + s.Id, 1, 1, 4));
            if (rem != null) rem.IsRemnant = true;
        }
        Snap aB = Snap.Of(allyA), bB = Snap.Of(allyB), fB = Snap.Of(foe), rB = Snap.Of(rem), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        Snap carrierBase = Baseline(ctx, card);        // 未上场新实例：打印攻/远/甲/血/上限

        int landed; UnitState carrier;
        int code = PlayFromHand(ctx, 0, card, 5, out landed, out carrier);

        bool carrierOk = card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == s.Id;
        bool carrierBoost = Delta(carrier, carrierBase, s.Dm, s.Dr, s.Da, s.Dh);
        bool expectsAllies = s.Ca == 30;
        int am = expectsAllies ? s.Dm : 0, ar = expectsAllies ? s.Dr : 0, aa = expectsAllies ? s.Da : 0, ah = expectsAllies ? s.Dh : 0;
        bool alliesOk = Delta(allyA, aB, am, ar, aa, ah) && Delta(allyB, bB, am, ar, aa, ah);
        bool othersUntouched = Delta(foe, fB, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0) && (rem == null || Delta(rem, rB, 0, 0, 0, 0));
        int expectApplied = expectsAllies ? 3 : 1;      // ca30：载体 + allyA + allyB（残骸/督军/敌方不入池）；ca40：仅载体
        bool stonesOk = ps.SpiritStones == 2;           // (tv+2) - tv = 2
        bool energyOk = card != null && ps.Energy == 20 - card.Cost;
        bool countersOk = GsbExactly(1, 0, expectApplied, 0);

        // 永久：无 TempBuff；四档到期扫描撤 0 条且数值不变
        int revC = SweepAllExpiries(carrier);
        int revA = SweepAllExpiries(allyA);
        bool perm = revC == 0 && revA == 0 && carrierBoost && Delta(carrier, carrierBase, s.Dm, s.Dr, s.Da, s.Dh)
                    && Delta(allyA, aB, am, ar, aa, ah) && Delta(allyB, bB, am, ar, aa, ah)
                    && carrier != null && carrier.TempBuffs.Count == carrierBase.Temp && allyA != null && allyA.TempBuffs.Count == aB.Temp && allyB != null && allyB.TempBuffs.Count == bB.Temp;

        // 真实回合往返（P0 回合末 → P1 回合 → P0 回合开始）：永久 addStats 仍在，临时账仍 0
        EndAndPump(ctx); BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
        bool turnOk = ctx.Active == 0 && carrier != null && Delta(carrier, carrierBase, s.Dm, s.Dr, s.Da, s.Dh)
                      && Delta(allyA, aB, am, ar, aa, ah) && Delta(allyB, bB, am, ar, aa, ah)
                      && Delta(foe, fB, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0)
                      && carrier.TempBuffs.Count == carrierBase.Temp && allyA.TempBuffs.Count == aB.Temp;

        bool ok = carrierOk && carrierBoost && alliesOk && othersUntouched && stonesOk && energyOk && countersOk && perm && turnOk;
        Ok(ok, "POS.spirit." + s.Id + ".realPlayCard.deployTrigger600.payTriggerValue" + s.Tv + "." + (s.Ca == 30 ? "ca30Ta10FriendlyMinionsInclSelf" : "ca40Ta20Self") + ".permanent.addStats.exact.singleOwnerOnce",
           "code=" + code + " landed=" + landed + " stones=" + ps.SpiritStones + "/" + (s.Tv + 2) + " energy=" + ps.Energy + "/" + (card == null ? -1 : 20 - card.Cost)
           + " | carrier " + Ds(carrier, carrierBase) + " expect=(" + s.Dm + "," + s.Dr + "," + s.Da + "," + s.Dh + "," + s.Dh + ")"
           + " allyA " + Ds(allyA, aB) + " expect=(" + am + "," + ar + "," + aa + "," + ah + "," + ah + ")"
           + " allyB " + Ds(allyB, bB) + " foe " + Ds(foe, fB) + " ownW " + Ds(ps.Warlord, ownWB) + " foeW " + Ds(os.Warlord, foeWB)
           + " rem " + (rem == null ? "n/a" : Ds(rem, rB))
           + " | sweepRemoved=" + revC + "/" + revA + " tempBuffs(carrier,allyA,allyB)=" + (carrier == null ? -9 : carrier.TempBuffs.Count) + "/" + (allyA == null ? -9 : allyA.TempBuffs.Count) + "/" + (allyB == null ? -9 : allyB.TempBuffs.Count)
           + " turnOk=" + turnOk + " active=" + ctx.Active + " afterTurn carrier " + Ds(carrier, carrierBase) + " allyA " + Ds(allyA, aB) + " | " + Counters());
    }

    // ==================================================================
    //  边界：石恰等于 triggerValue（1→0 / 3→0）⇒ Pass；只放载体（ca30 目标池仅自己）
    // ==================================================================
    static void BoundaryExactThreshold(List<CardDef> pool, Spec s, int seed)
    {
        ResetCounters();
        var card = Get(pool, s.Id);
        var ctx = Ctx(pool, seed);
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0];
        ps.SpiritStones = s.Tv;
        ps.Energy = 20; ps.MaxEnergy = 20;
        Snap carrierBase = Baseline(ctx, card);
        int landed; UnitState carrier;
        int code = PlayFromHand(ctx, 0, card, 5, out landed, out carrier);
        bool ok = card != null && code == RuleCodes.OK && carrier != null && carrier.Card.Id == s.Id
                  && Delta(carrier, carrierBase, s.Dm, s.Dr, s.Da, s.Dh) && ps.SpiritStones == 0 && ps.Energy == 20 - card.Cost
                  && carrier.TempBuffs.Count == carrierBase.Temp && GsbExactly(1, 0, 1, 0);
        Ok(ok, "BOUNDARY.spirit." + s.Id + ".stonesExactlyTriggerValue(" + s.Tv + ").gatePass.payAll.applyOnce",
           "code=" + code + " stones=0/" + s.Tv + " energy=" + ps.Energy + "/" + (card == null ? -1 : 20 - card.Cost) + " carrier " + Ds(carrier, carrierBase) + " | " + Counters());
    }

    /// <summary>边界：ResolveSpiritAbilityForced（ASH52 Cosmic Serpent 免付触发档）—— 石 0 仍 Pass、不扣石；acting≠this ⇒ 门槛不读；buff 照落。</summary>
    static void BoundaryForcedWaiver(List<CardDef> pool)
    {
        ResetCounters();
        var card = Get(pool, "ASH32");
        var ctx = Ctx(pool, 5391);
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0];
        ps.SpiritStones = 0; ps.Energy = 20; ps.MaxEnergy = 20;
        var carrier = PlaceReady(ctx, 0, 2, card);       // 直接在场（不经 PlayCard 的主动付石触发）
        var ally = PlaceReady(ctx, 0, 3, Body("T3_FORCED_ALLY_ASH32", 2, 1, 10));
        Snap cb = Snap.Of(carrier), ab = Snap.Of(ally), ownWB = Snap.Of(ps.Warlord);
        if (card != null && carrier != null)
        {
            RuleCore.ResolveSpiritAbilityForced(ctx, 0, carrier);
            RuleCore.PumpActionQueues(ctx);
        }
        bool ok = card != null && carrier != null && ally != null
                  && Delta(carrier, cb, 4, 4, 0, 2) && Delta(ally, ab, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0)
                  && ps.SpiritStones == 0 && ps.Energy == 20 && carrier.TempBuffs.Count == cb.Temp && GsbExactly(1, 0, 1, 0);
        Ok(ok, "BOUNDARY.forced.ASH32.stonesZero.waivedNoCharge.actingNotThis.thresholdSkipped.ca40SelfOnly.addStatsApplied",
           "stones=" + ps.SpiritStones + " energy=" + ps.Energy + " carrier " + Ds(carrier, cb) + " expect=(4,4,0,2,2) ally " + Ds(ally, ab) + " ownW " + Ds(ps.Warlord, ownWB) + " temp=" + (carrier == null ? -9 : carrier.TempBuffs.Count) + " | " + Counters());
    }

    // ==================================================================
    //  NEG：石不足（tv-1）⇒ 闸 Reject，认领但 0 效果、不扣石、旧路不跑
    // ==================================================================
    static void NegativeStones(List<CardDef> pool, Spec s, int seed)
    {
        ResetCounters();
        var card = Get(pool, s.Id);
        var ctx = Ctx(pool, seed);
        EnterFirstTurn(ctx);
        var ps = ctx.Players[0]; var os = ctx.Players[1];
        ps.SpiritStones = s.Tv - 1;                     // 1 费→0 颗；3 费→2 颗
        ps.Energy = 20; ps.MaxEnergy = 20;
        var allyA = PlaceReady(ctx, 0, 2, Body("T3_NEG_ALLY_A_" + s.Id, 2, 1, 10));
        var allyB = PlaceReady(ctx, 0, 3, Body("T3_NEG_ALLY_B_" + s.Id, 1, 3, 8));
        var foe = PlaceReady(ctx, 1, 2, Body("T3_NEG_FOE_" + s.Id, 2, 2, 12));
        Snap aB = Snap.Of(allyA), bB = Snap.Of(allyB), fB = Snap.Of(foe), ownWB = Snap.Of(ps.Warlord), foeWB = Snap.Of(os.Warlord);
        Snap carrierBase = Baseline(ctx, card);

        int landed; UnitState carrier;
        int code = PlayFromHand(ctx, 0, card, 5, out landed, out carrier);

        // Reject：载体照常部署（仍占原打印数值），任何友方/敌方/督军零增量；残骸无；石块原封不动
        bool statsZero = Delta(carrier, carrierBase, 0, 0, 0, 0) && Delta(allyA, aB, 0, 0, 0, 0) && Delta(allyB, bB, 0, 0, 0, 0)
                         && Delta(foe, fB, 0, 0, 0, 0) && Delta(ps.Warlord, ownWB, 0, 0, 0, 0) && Delta(os.Warlord, foeWB, 0, 0, 0, 0);
        bool ok = card != null && code == RuleCodes.OK && carrier != null && carrier.Card != null && carrier.Card.Id == s.Id
                  && statsZero && ps.SpiritStones == s.Tv - 1 && ps.Energy == 20 - card.Cost && carrier.TempBuffs.Count == carrierBase.Temp
                  && GsbExactly(1, 1, 0, 0);
        Ok(ok, "NEG.spirit." + s.Id + ".stonesBelowTriggerValue" + s.Tv + "(have" + (s.Tv - 1) + ").gateReject.claimedOnce.noCharge.noStat.oldPathNotRun",
           "code=" + code + " landed=" + landed + " stones=" + ps.SpiritStones + "/" + (s.Tv - 1) + " energy=" + ps.Energy + "/" + (card == null ? -1 : 20 - card.Cost)
           + " carrier " + Ds(carrier, carrierBase) + " allyA " + Ds(allyA, aB) + " allyB " + Ds(allyB, bB) + " foe " + Ds(foe, fB) + " ownW " + Ds(ps.Warlord, ownWB) + " | " + Counters());
    }

    // ==================================================================
    //  NEG + REG：非本表/错卡型不认领；R2 五张仍归 R2；旧文本灵魂石卡仍走旧路
    // ==================================================================
    static void RegressionAndGuards(List<CardDef> pool)
    {
        // ① 静态：错卡型不认领（同 id 的合成战术/英雄）
        var tacticSameId = new CardDef("ASH14", "Fake_Tactic_SameId", "tactic", "1 [Spirit Stone]: Gain Armour 2", "common", "Test", 1, 0, 0, 0, null);
        tacticSameId.AttachCardType(CardDef.CardTypeTactic);
        var heroSameId = new CardDef("ASH83", "Fake_Hero_SameId", "hero", "", "common", "Test", 1, 2, 30, 0, null, subtype: "Warlord");
        bool tacticNo = !RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(tacticSameId);
        bool heroNo = !RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(heroSameId);
        Ok(tacticNo && heroNo, "NEG.shape.wrongCardType.sameIdTacticOrHero.notOwned", "tacticNo=" + tacticNo + " heroNo=" + heroNo);

        // ② 静态：R2 的 5 张 spirit 行仍归 R2，绝不归本表
        string[] r2Spirit = { "ASH33", "ASH35", "ASH65", "ASH67", "ASH77" };
        int r2Ok = 0; var badR2 = new System.Text.StringBuilder();
        foreach (var id in r2Spirit)
        {
            var c = Get(pool, id);
            bool r2 = c != null && RuleCore.StructuredGatedTraitR2OwnsSpiritForTest(c);
            bool ours = c != null && RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(c);
            if (c != null && r2 && !ours) r2Ok++; else badR2.Append(" " + id + "(r2=" + r2 + ",ours=" + ours + ")");
        }
        Ok(r2Ok == 5, "REG.static.R2spirit5.stillOwnedByR2Only.notByGsb", "ok=" + r2Ok + "/5" + badR2.ToString());

        // ③ 真实入口：R2 卡 ASH33 Hemlock Wraithfighter（3 石）仍由 R2 认领并执行（Blast +5），本 owner 计数 0
        ResetCounters();
        var ash33 = Get(pool, "ASH33");
        var ctxR2 = Ctx(pool, 5301); EnterFirstTurn(ctxR2);
        var psR2 = ctxR2.Players[0];
        psR2.SpiritStones = 5; psR2.Energy = 20; psR2.MaxEnergy = 20;
        int l33; UnitState c33;
        int code33 = PlayFromHand(ctxR2, 0, ash33, 5, out l33, out c33);
        int rawBlast = 0; if (c33 != null && c33.Keywords != null) c33.Keywords.TryGetValue("blast", out rawBlast);
        bool okR2 = ash33 != null && code33 == RuleCodes.OK && c33 != null && c33.Card.Id == "ASH33" && rawBlast >= 5 && c33.TraitEffectValue("blast") == 5
                    && psR2.SpiritStones == 2
                    && R2Exec == 1 && R2Rej == 0 && R2Unsup == 0 && R2Applied == 1 && GsbExec == 0 && GsbRej == 0 && GsbUnsup == 0 && GsbApplied == 0
                    && R1Exec == 0 && W2Trait == 0 && ScbExec == 0 && TimedExec == 0 && CostExec == 0 && PilotExec == 0 && DhExec == 0 && W3Exec == 0 && W4Exec == 0 && DrawExec == 0 && TgExec == 0;
        Ok(okR2, "REG.r2Spirit.ASH33.realPlay.R2claimsAndExecutesOnce.blast+5.stones5to2.GsbCountersZero",
           "code=" + code33 + " stones=" + psR2.SpiritStones + " rawBlast=" + rawBlast + " recVal=" + (c33 == null ? -99 : c33.TraitEffectValue("blast")) + " | " + Counters());

        // ④ 真实入口：旧文本灵魂石卡 ASH34 Avatar of Khaine（2 石，不在任何 W8 表）仍走旧 ResolveOps：付 2 → 0，本 owner/R2/R1/W1 计数 0
        ResetCounters();
        var ash34 = Get(pool, "ASH34");
        var ctxOld = Ctx(pool, 5302); EnterFirstTurn(ctxOld);
        var psOld = ctxOld.Players[0];
        psOld.SpiritStones = 2; psOld.Energy = 20; psOld.MaxEnergy = 20;
        int l34; UnitState c34;
        int code34 = PlayFromHand(ctxOld, 0, ash34, 5, out l34, out c34);
        bool noTalentInHand = true;
        for (int i = 0; i < psOld.Hand.Count; i++) { var h = psOld.Hand[i]; if (h != null && h.Card != null && h.Card.Name == "Wrath of Khaine") noTalentInHand = false; }
        bool okOld = ash34 != null && code34 == RuleCodes.OK && c34 != null && c34.Card.Id == "ASH34" && l34 == 5 && psOld.SpiritStones == 0 && noTalentInHand
                     && GsbExec == 0 && GsbRej == 0 && GsbUnsup == 0 && GsbApplied == 0 && R2Exec == 0 && R2Rej == 0 && R1Exec == 0 && W2Trait == 0 && ScbExec == 0;
        Ok(okOld, "REG.legacySpirit.ASH34.realPlay.oldPathPays2To0.noGsbClaim.noR2R1W1Counters",
           "code=" + code34 + " landed=" + l34 + " stones=" + psOld.SpiritStones + " noTalentInHand=" + noTalentInHand + " | " + Counters());
    }

    // ==================================================================
    //  DRIFT：只改内存 live truth DTO ⇒ 不认领；finally InstallFromJson(original) 还原
    // ==================================================================
    static void DriftCase(List<CardDef> pool, string original, string id, string what, Action<CardAbilitiesTruth.AbilityDto, CardAbilitiesTruth.LogicDto> mutate)
    {
        bool owns = true; bool countersOk = false;
        try
        {
            var tc = CardAbilitiesTruth.Find(id);
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1)
            { Ok(false, "DRIFT." + id + ".mutate[" + what + "].fixture", "truth shape missing"); return; }
            mutate(tc.abilities[0], tc.abilities[0].logic[0]);
            ResetCounters();
            var card = Get(pool, id);
            owns = card != null && RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(card);
            countersOk = GsbExec == 0 && GsbRej == 0 && GsbUnsup == 0 && GsbApplied == 0;
            Ok(card != null && !owns && countersOk, "DRIFT." + id + ".mutate[" + what + "].notOwned.noCounters",
               "owned=" + owns + " countersOk=" + countersOk + " | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT." + id + ".mutate[" + what + "].exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void SectionDrift(List<CardDef> pool, string original)
    {
        // ASH83（ca30 ta10 · +1/+1/+0/+1）
        DriftCase(pool, original, "ASH83", "ability.triggerValue 1->2", (ab, lg) => { ab.triggerValue = 2; });
        DriftCase(pool, original, "ASH83", "buff.healthChange 1->2", (ab, lg) => { lg.buff.healthChange = 2; });
        DriftCase(pool, original, "ASH83", "add buff.untilEndOfTurn=1", (ab, lg) => { lg.buff.untilEndOfTurn = 1; });
        DriftCase(pool, original, "ASH83", "buff.buffType 1->2", (ab, lg) => { lg.buff.buffType = 2; });
        DriftCase(pool, original, "ASH83", "add sibling damage", (ab, lg) => { lg.damage = new CardAbilitiesTruth.DamageDto { valueOptions = 0, minDamage = 1, maxDamage = 1, damageType = 0 }; });
        DriftCase(pool, original, "ASH83", "logic.chosenAbility 30->40", (ab, lg) => { lg.chosenAbility = 40; });
        DriftCase(pool, original, "ASH83", "targetCriteria.includeSelf 1->0", (ab, lg) => { lg.targetCriteria.includeSelf = 0; });
        DriftCase(pool, original, "ASH83", "ability.abilityContext 0->40", (ab, lg) => { ab.abilityContext = 40; });
        DriftCase(pool, original, "ASH83", "ability.randomAbilityChoice 0->1", (ab, lg) => { ab.randomAbilityChoice = 1; });
        // ASH8（ca30 ta10 · 0/+1/+0/+1）
        DriftCase(pool, original, "ASH8", "buff.rangeAttackChange 1->2", (ab, lg) => { lg.buff.rangeAttackChange = 2; });
        DriftCase(pool, original, "ASH8", "add buff.extrinsic=1", (ab, lg) => { lg.buff.extrinsic = 1; });
        DriftCase(pool, original, "ASH8", "logic.playersAffected 0->10", (ab, lg) => { lg.playersAffected = 10; });
        DriftCase(pool, original, "ASH8", "targetCriteria.friendlyUnits 1->0", (ab, lg) => { lg.targetCriteria.friendlyUnits = 0; });
        // ASH14（ca40 ta20 · 甲+2）
        DriftCase(pool, original, "ASH14", "buff.armourChange 2->3", (ab, lg) => { lg.buff.armourChange = 3; });
        DriftCase(pool, original, "ASH14", "buff.armourChange 2->0 (zero payload)", (ab, lg) => { lg.buff.armourChange = 0; });
        DriftCase(pool, original, "ASH14", "targetCriteria.targetsAffected 20->10", (ab, lg) => { lg.targetCriteria.targetsAffected = 10; });
        DriftCase(pool, original, "ASH14", "ability.trigger 600->601", (ab, lg) => { ab.trigger = 601; });
        DriftCase(pool, original, "ASH14", "ability.priority 0->1", (ab, lg) => { ab.priority = 1; });
        // ASH20（ca40 ta20 · 0/+2/+0/+2）
        DriftCase(pool, original, "ASH20", "buff.healthChange 2->3", (ab, lg) => { lg.buff.healthChange = 3; });
        DriftCase(pool, original, "ASH20", "buff.healthValueOptions 0->201", (ab, lg) => { lg.buff.healthValueOptions = 201; });
        DriftCase(pool, original, "ASH20", "buff.permanentBuff 0->1", (ab, lg) => { lg.buff.permanentBuff = 1; });
        DriftCase(pool, original, "ASH20", "targetCriteria add enemyUnits=1", (ab, lg) => { lg.targetCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 20, enemyUnits = 1 }; });
        // ASH32（ca40 ta20 · +4/+4/+0/+2 · tv3）
        DriftCase(pool, original, "ASH32", "ability.triggerValue 3->1", (ab, lg) => { ab.triggerValue = 1; });
        DriftCase(pool, original, "ASH32", "buff.meleeAttackChange 4->5", (ab, lg) => { lg.buff.meleeAttackChange = 5; });
        DriftCase(pool, original, "ASH32", "logic.chosenAbility 40->30", (ab, lg) => { lg.chosenAbility = 30; });
        DriftCase(pool, original, "ASH32", "add buff.costChange=1", (ab, lg) => { lg.buff.costChange = 1; });
        DriftCase(pool, original, "ASH32", "logic.furtherMultiplier 0->2", (ab, lg) => { lg.furtherMultiplier = 2; });
        DriftCase(pool, original, "ASH32", "logic.multiplier nonEmpty", (ab, lg) => { lg.multiplier = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; });
        DriftCase(pool, original, "ASH32", "ability.actingCardCriteria nonEmpty", (ab, lg) => { ab.actingCardCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10, friendlyUnits = 1, includeMinions = 1 }; });
        DriftCase(pool, original, "ASH32", "ability.boardCriteria nonEmpty(playerTurn=10)", (ab, lg) => { ab.boardCriteria = new CardAbilitiesTruth.CriteriaDto { playerTurn = 10 }; });
        DriftCase(pool, original, "ASH32", "ability.multiCountCriteria nonEmpty", (ab, lg) => { ab.multiCountCriteria = new CardAbilitiesTruth.CriteriaDto { targetsAffected = 10 }; });
        DriftCase(pool, original, "ASH32", "add sibling heal", (ab, lg) => { lg.heal = new CardAbilitiesTruth.HealDto { valueOptions = 0, minValue = 1, maxValue = 1 }; });
        DriftCase(pool, original, "ASH32", "add buff.effectText", (ab, lg) => { lg.buff.effectText = "drift"; });

        // 还原：5 行全部重新 owned
        ResetCounters();
        int back = 0; var bad = new System.Text.StringBuilder();
        foreach (var s in Specs)
        {
            var c = Get(pool, s.Id);
            bool o = c != null && RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(c);
            if (o) back++; else bad.Append(" " + s.Id);
        }
        Ok(back == 5 && GsbExec == 0, "DRIFT.restored.all5RowsOwnedAgain", "back=" + back + "/5" + bad.ToString() + " | " + Counters());
    }

    /// <summary>漂移态真实入口：ASH14 truth armourChange 2→3（本 owner 不认领）⇒ 旧正文路照常出牌：付 1 石、按 Desc 给 Armour 2；本 owner/他 owner 计数 0。</summary>
    static void DriftFallbackReal(List<CardDef> pool, string original)
    {
        bool owns = true;
        try
        {
            var tc = CardAbilitiesTruth.Find("ASH14");
            if (tc == null || tc.abilities == null || tc.abilities.Length != 1 || tc.abilities[0] == null || tc.abilities[0].logic == null || tc.abilities[0].logic.Length != 1 || tc.abilities[0].logic[0].buff == null)
            { Ok(false, "DRIFT.ASH14.fallback.fixture", "truth shape missing"); return; }
            tc.abilities[0].logic[0].buff.armourChange = 3;
            ResetCounters();
            var card = Get(pool, "ASH14");
            var ctx = Ctx(pool, 5399); EnterFirstTurn(ctx);
            var ps = ctx.Players[0];
            ps.SpiritStones = 3; ps.Energy = 20; ps.MaxEnergy = 20;
            Snap baseSnap = Baseline(ctx, card);
            int landed; UnitState carrier;
            int code = PlayFromHand(ctx, 0, card, 5, out landed, out carrier);
            owns = card != null && RuleCore.StructuredGatedStatBuffOwnsSpiritForTest(card);
            bool oldPath = card != null && code == RuleCodes.OK && carrier != null && carrier.Card.Id == "ASH14"
                           && ps.SpiritStones == 2 && ps.Energy == 20 - card.Cost && Delta(carrier, baseSnap, 0, 0, 2, 0)
                           && GsbExec == 0 && GsbRej == 0 && GsbUnsup == 0 && GsbApplied == 0 && R2Exec == 0 && R2Rej == 0 && R1Exec == 0 && ScbExec == 0 && W2Trait == 0 && PilotExec == 0;
            Ok(!owns && oldPath, "DRIFT.ASH14.mutatedArmour3.notOwned.realPlay.fallsToLegacy.pays1.stones3to2.armour2FromDesc.gsbCountersZero",
               "owned=" + owns + " code=" + code + " landed=" + landed + " stones=" + ps.SpiritStones + "/3 energy=" + ps.Energy + "/" + (card == null ? -1 : 20 - card.Cost) + " carrier " + Ds(carrier, baseSnap) + " expectLegacy=(0,0,2,0,0) | " + Counters());
        }
        catch (Exception e) { Ok(false, "DRIFT.ASH14.fallback.exception", e.GetType().Name + ": " + e.Message); }
        finally { if (!string.IsNullOrEmpty(original)) CardAbilitiesTruth.InstallFromJson(original); }
    }

    static void CheckCoverage()
    {
        foreach (var s in Specs) if (!Covered.Contains(s.Id)) { Gap++; Debug.LogError(Tag + " GAP " + s.Id + " 未覆盖"); }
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

            ResetCounters();
            Try(delegate { SectionData(pool, originalTruth); }, "DATA");
            for (int i = 0; i < Specs.Length; i++)
            {
                var s = Specs[i];
                int posSeed = 5100 + i * 7;
                int thrSeed = 5150 + i * 7;
                int negSeed = 5200 + i * 7;
                Try(delegate { Positive(pool, s, posSeed); }, "POS_" + s.Id);
                Try(delegate { BoundaryExactThreshold(pool, s, thrSeed); }, "BOUNDARY_EXACT_" + s.Id);
                Try(delegate { NegativeStones(pool, s, negSeed); }, "NEG_STONES_" + s.Id);
            }
            Try(delegate { BoundaryForcedWaiver(pool); }, "BOUNDARY_FORCED");
            Try(delegate { RegressionAndGuards(pool); }, "REG_GUARD");
            Try(delegate { SectionDrift(pool, originalTruth); }, "DRIFT");
            Try(delegate { DriftFallbackReal(pool, originalTruth); }, "DRIFT_FALLBACK_REAL");
            CheckCoverage();
        }
        catch (Exception e)
        {
            Ok(false, "RUN.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalTruth)) { try { CardAbilitiesTruth.InstallFromJson(originalTruth); } catch { } }
            Debug.Log(Tag + " TOTAL pass=" + Pass + " fail=" + Fail + " gap=" + Gap);
        }
    }
}
