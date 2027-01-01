// B498_AtomBuffOnlyTimed_Assert.cs — 会话495 · 原子引擎 v7：纯增益战术正文 lane `tactic_body_buffonly_timed`（限时/混合到期 AddStats/AddTrait 两行组合 · 6 卡 12 行）
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = RuleCore.PlayCard(ctx,0,handIdx,targetSlot,out placed)（手牌→扣费→离手→PlayTacticCore→…→原子入口）；
//   直接 ForTest 入口只作边界/负例辅助。产物/落状态全部复用既有唯一原语：限时 AddStats → TsbApplyAddStats（既有 TempBuff）；AddTrait → TbApplyTrait；永久 AddStats → ScbApplyAddStats。
//   · DATA：全池扫描 v7 lane 恰六卡 DA50/GOF101/SAU44/TAU43/TAU74/e01…；快照 Lane/Atom/Steps/形状/到期编码/增量/trait 号与原值/休眠增量/truth canon；
//           v6 永久 lane 仍恰旧六卡 12 步；通用 StructuredAtomSnapshotForTest 仍只报旧 18 卡 25 步；v7 专走 StructuredAtomBuffOnlyTimedSnapshotForTest。
//   · POS ：DA50 → 己方督军+全部友方部队（Infantry/Vehicle/Beast）近战+1 且 blast=1，TempBuff/记录限 untilEndOfTurn；EndTurn 即回滚（真实卡 AM12 已有 blast1 → 2 → 回 1）。
//           TAU43 → chosen vanguard(TraitValue=0→写入1, timingBits2) + Armour+3 untilPlayerTurnStart；过己方回合末/敌方整回合仍生效，施放者下回合 BeginTurn 撤（真实 AM13 静态 vanguard1 → 2 → 回 1）。
//           e01 → chosen 近战+3 远程+3 + invulnerable untilPlayerTurnStart，同 TAU43 时点撤。GOF101 互斥：已有 stomp（真实 GOF79）→ 只本回合近战+2 无新记录；无 stomp → 只永久得 stomp 攻击不变；
//           同一目标打第二张：第二张走「已有 stomp」支（+2 攻）而永久 stomp 仍在。TAU74：任意友方 chosen 本回合近战+3；若为友方步兵部队再永久 Flank（回合末攻击回滚、Flank 仍在）；非步兵只 +3。
//           SAU44 → 友方督军+部队全体近战+1；其中当前带 Destroyer/frenzied(680) 者（真实 SAU18/SAU3）再 +2 累计 +3；EndTurn 全部回滚（两行各自一条 TempBuff）。
//   · EDGE：ta10 排除残骸/已死；ta30 对残骸/已死/null 由原语拒绝零生效 declined1；TAU43 同目标连打两张 armour/层数叠加且到期全回滚；e01 叠在既有 invulnerable 上 → 2 → 回 1；
//           GOF101 残骸/已死/敌方/null 两行均空 declined1、友方非步兵与督军均可获永久 stomp、运行时临时关键字 stomp 也算「已有」而转 +2 攻、督军已有 stomp 同理；
//           TAU74 督军只 +3 不 Flank、Beast 只 +3、残骸/已死/null 零生效、直接入口敌方步兵 row0 ta30 不筛仍 +3 而 row1 friendly 拒不给 Flank；真实 AM19 已有 flank1 → 永久叠到 2；
//           SAU44 运行时给督军加 destroyer 当前词 → 督军也吃 +2（累计+3）；残骸/已死 Destroyer 不入池。Synapse：六卡直接入口整表/点定让路零计数零状态；DA50 自然手牌让回旧复读路（旧路自行近似结算）。
//   · NEG ：错入口（v7 走关键词入口 / 部队与旧 lane 走战术入口）；41 个邻形/旧 lane 不归 v7；旧 v6 AM45 与 v4 TL44 行为不变；运行期投影漂移若干例 ⇒ Drift+1 整卡回落；
//           truth 漂移若干例 ⇒ false 零计数零 Drift；恢复后再认领。（会话508：TAU74 row0 bt1 fm=1 为正向例外——旧 v7 仍拒、回落 v23 正当接手整卡 fm1×1，见 TruthFallbackToV23Case。）
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不是验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B498_AtomBuffOnlyTimed_Assert
{
    const string Tag = "B498ATOMT";
    const int SeedBase = 498000;
    const int KwInfantry = 5, KwVehicle = 10, KwBeast = 35;
    const string LaneV7 = "tactic_body_buffonly_timed";
    const string LaneV6 = "tactic_body_buffonly";
    const string ShT30 = "ta30_chosen";
    const string ShHM10 = "ta10_friendly_hero_minions";
    const string ShHM680 = "ta10_friendly_hero_minions_trait680";
    const string ShHM1240 = "ta90_friendly_hero_minions_trait1240";
    const string ShHM1240X = "ta90_friendly_hero_minions_trait1240_exclude";
    const string ShIM5 = "ta90_friendly_minions_kw5";
    const string E01 = "e01e8e933ad574b44bce5473ae486667";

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

    // 期望表（ordinal 排序 = DA50, GOF101, SAU44, TAU43, TAU74, e01e8e93…）
    static readonly string[] ExpectedIds = { "DA50", "GOF101", "SAU44", "TAU43", "TAU74", E01 };
    static readonly string[] ExpectedAtoms = { "AddStats+AddTrait", "AddStats+AddTrait", "AddStats+AddStats", "AddTrait+AddStats", "AddStats+AddTrait", "AddStats+AddTrait" };
    static readonly string[][] ExpectedKinds =
    {
        new[] { "AddStats", "AddTrait" },   // DA50
        new[] { "AddStats", "AddTrait" },   // GOF101
        new[] { "AddStats", "AddStats" },   // SAU44
        new[] { "AddTrait", "AddStats" },   // TAU43
        new[] { "AddStats", "AddTrait" },   // TAU74
        new[] { "AddStats", "AddTrait" },   // e01
    };
    static readonly string[][] ExpectedShapes =
    {
        new[] { ShHM10, ShHM10 },           // DA50
        new[] { ShHM1240, ShHM1240X },      // GOF101
        new[] { ShHM10, ShHM680 },          // SAU44
        new[] { ShT30, ShT30 },             // TAU43
        new[] { ShT30, ShIM5 },             // TAU74
        new[] { ShT30, ShT30 },             // e01
    };
    static readonly int[] ExpectedTargeted = { 0, 1, 0, 1, 1, 1 };
    // 每卡两行到期编码（0 永久 / 1 untilEndOfTurn / 2 untilPlayerTurnStart）
    static readonly int[][] ExpectedExpiry =
    {
        new[] { 1, 1 },   // DA50
        new[] { 1, 0 },   // GOF101：row0 限时 Stats / row1 永久 Trait
        new[] { 1, 1 },   // SAU44
        new[] { 2, 2 },   // TAU43
        new[] { 1, 0 },   // TAU74：row0 限时 Stats / row1 永久 Trait
        new[] { 2, 2 },   // e01
    };
    // 每卡两行 × (melee, ranged, armour, health) —— 只含 AddStats 行，AddTrait 行恒 0
    static readonly int[][] ExpectedDeltas =
    {
        new[] { 1, 0, 0, 0,  0, 0, 0, 0 },   // DA50
        new[] { 2, 0, 0, 0,  0, 0, 0, 0 },   // GOF101
        new[] { 1, 0, 0, 0,  2, 0, 0, 0 },   // SAU44
        new[] { 0, 0, 0, 0,  0, 0, 3, 0 },   // TAU43
        new[] { 3, 0, 0, 0,  0, 0, 0, 0 },   // TAU74
        new[] { 3, 3, 0, 0,  0, 0, 0, 0 },   // e01
    };
    // 每卡两行 × (trait 号, 原 traitValue, 休眠 melee 增量, 休眠 range 增量) —— 非 AddTrait 行恒 0
    static readonly int[][] ExpectedTraits =
    {
        new[] { 0, 0, 0, 0,  350, 1, 0, 0 },     // DA50 blast=1
        new[] { 0, 0, 0, 0,  1240, 0, 0, 0 },    // GOF101 stomp
        new[] { 0, 0, 0, 0,  0, 0, 0, 0 },       // SAU44
        new[] { 980, 0, 0, 0,  0, 0, 0, 0 },     // TAU43 vanguard
        new[] { 0, 0, 0, 0,  460, 0, 0, 0 },     // TAU74 flank
        new[] { 0, 0, 0, 0,  310, 0, 0, 0 },     // e01 invulnerable
    };
    // 规则卡机读 canon（truth 未漂移的对照；与同序 ExpectedIds 对齐）
    static readonly string[,] ExpectedCanon =
    {
        { "buff=buffType=1;meleeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10", "buff=buffType=3;trait=350;traitValue=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10" },   // DA50
        { "buff=buffType=1;meleeAttackChange=2;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=90;traitsFilter=1240", "buff=buffType=3;trait=1240;chosenAbility=30;targetCriteria=excludeTrait=1;friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=90;traitsFilter=1240" },   // GOF101
        { "buff=buffType=1;meleeAttackChange=1;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10", "buff=buffType=1;meleeAttackChange=2;untilEndOfTurn=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeHero=1;includeMinions=1;targetsAffected=10;traitsFilter=680" },   // SAU44
        { "buff=buffType=3;trait=980;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=armourChange=3;buffType=1;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30" },   // TAU43
        { "buff=buffType=1;meleeAttackChange=3;untilEndOfTurn=1;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=3;trait=460;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=90" },   // TAU74
        { "buff=buffType=1;meleeAttackChange=3;rangeAttackChange=3;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=3;trait=310;untilPlayerTurnStart=1;chosenAbility=30;targetCriteria=targetsAffected=30" },   // e01
    };

    // ==================================================================================================
    //  夹具（同 B497 口径；全部 id 带 B498_ 前缀）
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }
    static CardDef Pad(int p, int i) { return new CardDef("B498_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }
    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        string sub = keywordId == KwInfantry ? "Infantry" : keywordId == KwVehicle ? "Vehicle" : keywordId == KwBeast ? "Beast" : "Other";
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: sub);
        c.AttachKeywordId(keywordId);
        return c;
    }
    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B498_HERO0") }, new List<CardDef> { Hero("B498_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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
    static int LogIdx(BattleContext ctx, int from, string needle)
    {
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) return i; }
        return -1;
    }
    static int CountLog(BattleContext ctx, int from, string needle)
    {
        int n = 0;
        for (int i = Math.Max(0, from); i < ctx.Events.Count; i++) { string s = ctx.Events[i]; if (s != null && s.IndexOf(needle, StringComparison.Ordinal) >= 0) n++; }
        return n;
    }
    static string LogAt(BattleContext ctx, int idx) { return idx >= 0 && idx < ctx.Events.Count && ctx.Events[idx] != null ? ctx.Events[idx] : ""; }
    static string Tail(BattleContext ctx, int from, int max = 14)
    {
        var sb = new StringBuilder();
        for (int i = Math.Max(0, from); i < ctx.Events.Count && i < from + max; i++)
        {
            string s = ctx.Events[i] ?? "";
            if (s.Length > 220) s = s.Substring(0, 220);
            sb.Append(" || E").Append(i).Append(' ').Append(s);
        }
        return sb.ToString();
    }
    static string Stat(UnitState u) { return u == null ? "null" : u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth; }
    static string TraitDump(UnitState u)
    {
        if (u == null) return "null";
        var sb = new StringBuilder();
        var list = u.TraitEffects;
        if (list != null) for (int i = 0; i < list.Count; i++) { var r = list[i]; if (r == null) continue; sb.Append(r.Trait).Append('=').Append(r.TraitValue).Append('@').Append(r.TimingBits).Append(r.Extrinsic ? "X" : "").Append(r.StructuredW2 ? "W" : "").Append(';'); }
        return "recs[" + sb + "] temp=" + (u.TempBuffs == null ? -1 : u.TempBuffs.Count);
    }
    static string Full(UnitState u) { return u == null ? "null" : Stat(u) + " | " + TraitDump(u); }
    /// <summary>全观察指纹：四属性/存活/残骸 + 关键当前词值(blast/vanguard/invulnerable/stomp/flank/destroyer/synapse) + 全部记录 + TempBuff 数。</summary>
    static string Rich(UnitState u)
    {
        if (u == null) return "null";
        return u.Name + " atk=" + u.Attack + " rng=" + u.RangedAttack + " arm=" + u.Armor + " hp=" + u.Health + "/" + u.MaxHealth + " alive=" + u.IsAlive + " rem=" + u.IsRemnant
            + " blast=" + u.KwValue("blast") + "/" + u.Has("blast") + " vanguard=" + u.KwValue("vanguard") + "/" + u.Has("vanguard") + " invuln=" + u.KwValue("invulnerable") + "/" + u.Has("invulnerable")
            + " stomp=" + u.KwValue("stomp") + "/" + u.Has("stomp") + " flank=" + u.KwValue("flank") + "/" + u.Has("flank") + " destroyer=" + u.KwValue("destroyer") + "/" + u.Has("destroyer") + " synapse=" + u.KwValue("synapse") + "/" + u.Has("synapse")
            + " | " + TraitDump(u);
    }
    /// <summary>该关键词的 addTrait 记录（指定 timingBits；非 extrinsic；倒序取最后一条）。</summary>
    static UnitState.TraitEffectRecord RecT(UnitState u, string key, int timingBits)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = u.TraitEffects.Count - 1; i >= 0; i--)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) return r;
        }
        return null;
    }
    static int RecCountT(UnitState u, string key, int timingBits)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++)
        {
            var r = u.TraitEffects[i];
            if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == timingBits && !r.Extrinsic) n++;
        }
        return n;
    }
    /// <summary>记录逐格：trait 键 / buffType3 / TraitValue / timingBits / StructuredW2 / 非 extrinsic / 非 Permanent / 无 markOfChaos·daemonHost。</summary>
    static bool RecOkT(UnitState u, string key, int value, int timingBits)
    {
        var r = RecT(u, key, timingBits);
        return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == timingBits && r.StructuredW2 && !r.Extrinsic && !r.Permanent && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
    }
    static int TempCount(UnitState u) { return u != null && u.TempBuffs != null ? u.TempBuffs.Count : -1; }
    /// <summary>TempBuff 逐格：是否关键词条目 / Name / Value / Owner=TargetOwner=owner / UntilMyNextTurn / UntilOpponentNextTurn=false / 非 Permanent / TraitRec 有无。</summary>
    static bool HasTemp(UnitState u, bool isKeyword, string name, int value, int owner, bool untilMyNextTurn, bool wantTraitRec)
    {
        if (u == null || u.TempBuffs == null) return false;
        for (int i = 0; i < u.TempBuffs.Count; i++)
        {
            var b = u.TempBuffs[i];
            if (b == null) continue;
            if (b.IsKeyword == isKeyword && b.Name == name && b.Value == value && b.Owner == owner && b.TargetOwner == owner && b.UntilMyNextTurn == untilMyNextTurn && !b.UntilOpponentNextTurn && !b.Permanent && (b.TraitRec != null) == wantTraitRec) return true;
        }
        return false;
    }
    static int PlayTacticFromHand(BattleContext ctx, CardDef card, int targetSlot)
    {
        if (ctx == null || card == null) return -999;
        ctx.Players[0].Hand.Add(ctx.NewInstance(card));
        int idx = ctx.Players[0].Hand.Count - 1;
        int code = RuleCore.PlayCard(ctx, 0, idx, targetSlot, out int placed);
        RuleCore.PumpActionQueues(ctx);
        return code;
    }
    static void EndAndPump(BattleContext ctx) { RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static void BeginAndPump(BattleContext ctx) { RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); }
    static string Arr(int[] a) { return a == null ? "null" : string.Join("/", Array.ConvertAll(a, x => x.ToString())); }

    // ==================================================================================================
    //  DATA
    // ==================================================================================================
    static void SectionData(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var v7 = new List<string>(); var v6 = new List<string>(); var gen = new List<string>();
        int v7Rows = 0, v6Rows = 0, genRows = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            var s7 = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
            if (s7 != null && s7.Length == 1 && s7[0] != null && s7[0].Lane == LaneV7) { v7.Add(c.Id); v7Rows += s7[0].StepKinds != null ? s7[0].StepKinds.Length : 0; }
            var s6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
            if (s6 != null && s6.Length == 1 && s6[0] != null && s6[0].Lane == LaneV6) { v6.Add(c.Id); v6Rows += s6[0].StepKinds != null ? s6[0].StepKinds.Length : 0; }
            var sg = RuleCore.StructuredAtomSnapshotForTest(c);
            if (sg != null && sg.Length == 1 && sg[0] != null) { gen.Add(c.Id); genRows += sg[0].StepKinds != null ? sg[0].StepKinds.Length : 0; }
        }
        v7.Sort(StringComparer.Ordinal); v6.Sort(StringComparer.Ordinal); gen.Sort(StringComparer.Ordinal);
        string got7 = string.Join(",", v7.ToArray()); string want7 = string.Join(",", ExpectedIds);
        R.Ok(v7.Count == 6 && got7 == want7, "data.v7Scan.exact6", "got=" + got7 + " want=" + want7);
        R.Ok(v7.Count == 6 && v7Rows == 12, "data.v7Scan.sixCardsTwelveRows", "cards=" + v7.Count + " rows=" + v7Rows);
        string got6 = string.Join(",", v6.ToArray());
        R.Ok(v6.Count == 6 && v6Rows == 12 && got6 == "AM45,AM50,GOF72,SOR40,TAU73,UM33", "data.v6Scan.stillOldSixCardsTwelveRows", "got=" + got6 + " rows=" + v6Rows);
        string gotGen = string.Join(",", gen.ToArray());
        R.Ok(gen.Count == 18 && genRows == 25 && gotGen == "AM25,AM29,AM32,AM42,AM6,AM74,ASH45,BL73,EC25,EC5,EC7,GOF98,GSC11,GSC28,GSC9,SOR21,SOR32,TL44", "data.genericSnapshot.stillV1ToV5_18cards25rows", "got=" + gotGen + " rows=" + genRows);
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Lane == LaneV7 && s.Atom == ExpectedAtoms[k] && s.Keyword == null && s.TriggerNumber == 0 && !string.IsNullOrEmpty(s.Name);
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig" + s.TriggerNumber);
            bool steps = s != null && s.StepKinds != null && s.StepKinds.Length == 2 && s.StepKinds[0] == ExpectedKinds[k][0] && s.StepKinds[1] == ExpectedKinds[k][1]
                && s.StepAmounts != null && s.StepAmounts.Length == 2 && s.StepAmounts[0] == 0 && s.StepAmounts[1] == 0;
            R.Ok(steps, "data." + id + ".snapshot.twoStepsKindsAmounts", s == null ? "null" : string.Join("+", s.StepKinds ?? new string[0]) + " amounts=" + Arr(s.StepAmounts));
            bool shapes = s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == 2 && s.StepTargetShapes[0] == ExpectedShapes[k][0] && s.StepTargetShapes[1] == ExpectedShapes[k][1];
            R.Ok(shapes, "data." + id + ".snapshot.targetShapes", s == null || s.StepTargetShapes == null ? "null" : string.Join("→", s.StepTargetShapes));
            int[] ex = ExpectedExpiry[k];
            bool expiry = s != null && s.StepExpiry != null && s.StepExpiry.Length == 2 && s.StepExpiry[0] == ex[0] && s.StepExpiry[1] == ex[1];
            R.Ok(expiry, "data." + id + ".snapshot.stepExpiryByRow", s == null || s.StepExpiry == null ? "null" : Arr(s.StepExpiry));
            int[] d = ExpectedDeltas[k];
            bool deltas = s != null && s.StepMelee != null && s.StepRanged != null && s.StepArmour != null && s.StepHealth != null
                && s.StepMelee.Length == 2 && s.StepRanged.Length == 2 && s.StepArmour.Length == 2 && s.StepHealth.Length == 2
                && s.StepMelee[0] == d[0] && s.StepRanged[0] == d[1] && s.StepArmour[0] == d[2] && s.StepHealth[0] == d[3]
                && s.StepMelee[1] == d[4] && s.StepRanged[1] == d[5] && s.StepArmour[1] == d[6] && s.StepHealth[1] == d[7];
            R.Ok(deltas, "data." + id + ".snapshot.addStatsDeltasByRow", s == null || s.StepMelee == null ? "null" : "r0=" + s.StepMelee[0] + "/" + s.StepRanged[0] + "/" + s.StepArmour[0] + "/" + s.StepHealth[0] + " r1=" + s.StepMelee[1] + "/" + s.StepRanged[1] + "/" + s.StepArmour[1] + "/" + s.StepHealth[1]);
            int[] tr = ExpectedTraits[k];
            bool traits = s != null && s.StepTraits != null && s.StepTraitValues != null && s.StepDormantMelee != null && s.StepDormantRanged != null
                && s.StepTraits.Length == 2 && s.StepTraitValues.Length == 2 && s.StepDormantMelee.Length == 2 && s.StepDormantRanged.Length == 2
                && s.StepTraits[0] == tr[0] && s.StepTraitValues[0] == tr[1] && s.StepDormantMelee[0] == tr[2] && s.StepDormantRanged[0] == tr[3]
                && s.StepTraits[1] == tr[4] && s.StepTraitValues[1] == tr[5] && s.StepDormantMelee[1] == tr[6] && s.StepDormantRanged[1] == tr[7];
            R.Ok(traits, "data." + id + ".snapshot.addTraitNumbersValuesDormant", s == null || s.StepTraits == null ? "null" : "traits=" + Arr(s.StepTraits) + " tv=" + Arr(s.StepTraitValues) + " dm=" + Arr(s.StepDormantMelee) + " dr=" + Arr(s.StepDormantRanged));
            R.Ok(RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c), "data." + id + ".ownsV7", "owns v7 lane");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c) && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c), "data." + id + ".notAnyOldForTestPredicate", "old predicates must stay on old sets");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".notKeywordLane", "tactic must not be keyword lane");
            R.Ok(RuleCore.StructuredAtomSnapshotForTest(c).Length == 0 && RuleCore.StructuredAtomBuffOnlySnapshotForTest(c).Length == 0, "data." + id + ".onlyV7SnapshotSurface", "generic/v6 surfaces must stay empty for v7");
            var tc = CardAbilitiesTruth.Find(id);
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lg0 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[0] : null;
            var lg1 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[1] : null;
            string c0 = lg0 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg0) : null;
            string c1 = lg1 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg1) : null;
            R.Ok(c0 == ExpectedCanon[k, 0] && c1 == ExpectedCanon[k, 1] && RuleCore.StructuredGatedTraitGateCanonForTest(ab) == null, "data." + id + ".truthCanonExact", "c0=[" + (c0 ?? "null") + "] c1=[" + (c1 ?? "null") + "]");
            R.Ok(tc != null && tc.targeted == ExpectedTargeted[k] && c != null && c.Targeted == ExpectedTargeted[k] && tc.cardType == 20 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0, "data." + id + ".truthAndRuntime.targetedCardType", tc == null ? "null" : "truth.targeted=" + tc.targeted + " runtime.Targeted=" + c.Targeted);
        }
        R.Ok(Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 邻形 / 限时邻形 / 其它 owner / 旧 v1–v6 lane：均不归 v7（⛔ 不翻旧账）
        string[] notOurs = { "GOF100", "UM42", "TL45", "SOR46", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "ASH39", "TAU45", "ASH63", "SAU43", "GOF36", "GOF43",
            "GOF52", "SW56", "GSC45", "ASH50", "TAU42", "GOF60", "DA24", "AM67", "UM72",
            "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33", "TL44", "GOF98", "AM74", "EC7", "BL73", "AM29", "AM42", "ASH45", "AM25" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            var s7 = c == null ? null : RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && (s7 == null || s7.Length == 0), "data.notV7." + notOurs[i], c == null ? "missing" : "must not own v7");
        }
        R.Ok(Drift == 0 && ZeroCounts(), "data.notOursScan.noDriftNoCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS（真手牌自然 PlayCard）
    // ==================================================================================================
    static void AssertDa50Target(OwnerAssertReporter R, string tag, UnitState u, int a0, int r0, int arm0, int hp0, int mhp0)
    {
        R.Ok(u.Attack == a0 + 1 && u.RangedAttack == r0 && u.Armor == arm0 && u.Health == hp0 && u.MaxHealth == mhp0, tag + ".stats.melee+1Only", Stat(u));
        R.Ok(u.Has("blast") && u.KwValue("blast") == 1 && RecOkT(u, "blast", 1, 1) && RecCountT(u, "blast", 1) == 1 && RecCountT(u, "blast", 0) == 0 && !u.Has("concussion"), tag + ".blastKw0to1.timedRecordT1.legacyKeyAbsent", Full(u));
        R.Ok(TempCount(u) == 2 && HasTemp(u, false, "attack", 1, 0, false, false) && HasTemp(u, true, "blast", 1, 0, false, true), tag + ".tempBuffs.attack1+keywordBlast1.owner0.untilEndOfTurn", TraitDump(u));
    }

    static void PosDa50(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var a = PlaceReady(ctx, 0, 0, FakeUnit("B498_DA50_INF", 2, 4, 1, KwInfantry));
        var b = PlaceReady(ctx, 0, 1, FakeUnit("B498_DA50_VEH", 3, 5, 3, KwVehicle));
        var c = PlaceReady(ctx, 0, 6, FakeUnit("B498_DA50_BEAST", 1, 3, 0, KwBeast));
        var hero0 = ctx.Players[0].Warlord;
        var e = PlaceReady(ctx, 1, 0, FakeUnit("B498_DA50_ENEMY", 2, 4, 1, KwInfantry));
        var e2 = PlaceReady(ctx, 1, 1, FakeUnit("B498_DA50_ENEMYVEH", 3, 6, 2, KwVehicle));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(a != null && b != null && c != null && hero0 != null && e != null && e2 != null && hero1 != null, "pos.DA50.setup", a == null ? "null" : Stat(a));
        if (a == null || b == null || c == null || hero0 == null || e == null || e2 == null || hero1 == null) return;
        int a0 = a.Attack, b0 = b.Attack, c0 = c.Attack, h0 = hero0.Attack;
        string fA = Rich(a), fB = Rich(b), fC = Rich(c), fH = Rich(hero0), fE = Rich(e), fE2 = Rich(e2), fH1 = Rich(hero1);
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "DA50"), -1);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == 17, "pos.DA50.naturalPlay.ok.cost3Paid.handLeft", "code=" + code + " hand=" + ctx.Players[0].Hand.Count + " energy=" + ctx.Players[0].Energy);
        AssertDa50Target(R, "pos.DA50.InfantryMinion", a, a0, 1, 0, 4, 4);
        AssertDa50Target(R, "pos.DA50.VehicleMinion", b, b0, 3, 0, 5, 5);
        AssertDa50Target(R, "pos.DA50.BeastMinion", c, c0, 0, 0, 3, 3);
        AssertDa50Target(R, "pos.DA50.FriendlyWarlordIncluded", hero0, h0, 0, 0, hero0.Health, hero0.MaxHealth);
        R.Ok(Rich(e) == fE && Rich(e2) == fE2 && Rich(hero1) == fH1, "pos.DA50.enemyMinionsAndEnemyWarlordUntouched", Rich(e) + " || " + Rich(e2) + " || " + Rich(hero1));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 8 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.DA50.counters.exec1Steps2Buffed8.noRng", Counters() + " rng=" + ctx.RandomNumbersIndex + "/" + ri0);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·DA50·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·DA50·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·DA50·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("untilEndOfTurn", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta10_friendly_hero_minions", StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+1 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0
            && L0.IndexOf("生效 4/4 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("TempBuffs 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_DA50_INF", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_DA50_VEH", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_DA50_BEAST", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_HERO0", StringComparison.Ordinal) >= 0 && L0.IndexOf("✓", StringComparison.Ordinal) >= 0, "pos.DA50.log.step0.addStatsUntilEndOfTurn.allFourTargets", L0);
        R.Ok(i1 > i0 && L1.IndexOf("untilEndOfTurn", StringComparison.Ordinal) >= 0 && L1.IndexOf("ta10_friendly_hero_minions", StringComparison.Ordinal) >= 0 && L1.IndexOf("addTrait(3) blast(350) traitValue=1", StringComparison.Ordinal) >= 0 && L1.IndexOf("写入层数 1", StringComparison.Ordinal) >= 0
            && L1.IndexOf("生效 4/4 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("blast(350) traitValue=1 写入层数 1：KwValue 0→1，记录 0→1 · 新挂 · 限时TempBuff 1→2 ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("B498_DA50_BEAST", StringComparison.Ordinal) >= 0, "pos.DA50.log.step1.addTraitBlastUntilEndOfTurn.fourTargets", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=8", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=8", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.DA50.log.summary.buffHits8", LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "原子引擎[AddStats]·DA50·step0") == 1 && CountLog(ctx, ev0, "原子引擎[AddTrait]·DA50·step1") == 1, "pos.DA50.logs.threeAtomLinesOnly.singlePass", "n=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        // ── EndTurn（施放者回合末）→ 全部到期回滚 ──
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && Rich(a) == fA && Rich(b) == fB && Rich(c) == fC && Rich(hero0) == fH, "pos.DA50.endTurn.allFriendlyRolledBackToExactBaseline", "active=" + ctx.Active + " a[" + Rich(a) + "] b[" + Rich(b) + "] c[" + Rich(c) + "] hero0[" + Rich(hero0) + "]");
        R.Ok(a.Attack == a0 && b.Attack == b0 && c.Attack == c0 && hero0.Attack == h0 && !a.Has("blast") && !b.Has("blast") && !c.Has("blast") && !hero0.Has("blast") && TempCount(a) == 0 && TempCount(b) == 0 && TempCount(c) == 0 && TempCount(hero0) == 0, "pos.DA50.endTurn.meleeAndBlastAndTempBuffsExpired", Stat(a) + " | " + Stat(hero0));
        R.Ok(Rich(e) == fE && Rich(e2) == fE2 && Rich(hero1) == fH1, "pos.DA50.endTurn.enemiesNeverTouched", Rich(e) + " || " + Rich(e2));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ctx.Turn >= 1 && Rich(a) == fA && Rich(b) == fB && Rich(c) == fC && Rich(hero0) == fH, "pos.DA50.opponentTurnStart.staysExpired", "active=" + ctx.Active + " turn=" + ctx.Turn);
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && Rich(a) == fA && Rich(b) == fB && Rich(c) == fC && Rich(hero0) == fH && Exec == 1 && Steps == 2 && Buffed == 8 && Declined == 0 && Drift == 0, "pos.DA50.fullRound.backAtCasterTurnStart.allBaseline.countersUnchanged", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Counters());
    }

    static void PosDa50RealBlastLayering(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var am12 = PlaceReady(ctx, 0, 0, Get(pool, "AM12")); var hero0 = ctx.Players[0].Warlord;
        R.Ok(am12 != null && hero0 != null && am12.KwValue("blast") == 1 && am12.TraitEffects != null && am12.TraitEffects.Count == 0, "pos.DA50.real.premiseAM12.staticBlast1NoRecords", am12 == null ? "null" : Full(am12));
        if (am12 == null || hero0 == null) return;
        int atk0 = am12.Attack, rng0 = am12.RangedAttack, arm0 = am12.Armor, hp0 = am12.Health, mhp0 = am12.MaxHealth; int h0 = hero0.Attack;
        int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "DA50"), -1);
        R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 4 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.DA50.real.naturalPlay.counters.buffed4(hero+AM12)x2", "code=" + code + " " + Counters());
        R.Ok(am12.Attack == atk0 + 1 && am12.RangedAttack == rng0 && am12.Armor == arm0 && am12.Health == hp0 && am12.MaxHealth == mhp0 && hero0.Attack == h0 + 1, "pos.DA50.real.AM12.melee+1.rangedArmourHealthUnchanged", Stat(am12) + " hero0=" + Stat(hero0));
        R.Ok(am12.Has("blast") && am12.KwValue("blast") == 2 && RecOkT(am12, "blast", 1, 1) && RecCountT(am12, "blast", 1) == 1 && RecCountT(am12, "blast", 0) == 0, "pos.DA50.real.AM12.blast1to2.layersOnStaticKeywordWithTimedRecord", Full(am12));
        R.Ok(TempCount(am12) == 2 && HasTemp(am12, false, "attack", 1, 0, false, false) && HasTemp(am12, true, "blast", 1, 0, false, true), "pos.DA50.real.AM12.tempBuffs.attack1+timedBlast1", TraitDump(am12));
        EndAndPump(ctx);
        R.Ok(am12.Attack == atk0 && am12.RangedAttack == rng0 && am12.Armor == arm0 && am12.Health == hp0 && am12.KwValue("blast") == 1 && am12.Has("blast") && am12.TraitEffects.Count == 0 && TempCount(am12) == 0 && hero0.Attack == h0, "pos.DA50.real.endTurn.AM12.backToAttack2.blast1.staticKeywordPreserved.noRecords.noTemp", Full(am12) + " hero0=" + Stat(hero0));
    }

    static void PosTau43(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11);
        var t = PlaceReady(ctx, 0, 2, FakeUnit("B498_T43_TGT", 3, 5, 1, KwInfantry));
        var bystander = PlaceReady(ctx, 0, 0, FakeUnit("B498_T43_BYSTANDER", 2, 4, 2, KwVehicle));
        var hero0 = ctx.Players[0].Warlord;
        var e = PlaceReady(ctx, 1, 1, FakeUnit("B498_T43_ENEMY", 2, 4, 1, KwInfantry));
        R.Ok(t != null && bystander != null && hero0 != null && e != null, "pos.TAU43.setup", t == null ? "null" : Stat(t));
        if (t == null || bystander == null || hero0 == null || e == null) return;
        int a0 = t.Attack, r0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, m0 = t.MaxHealth;
        string fBy = Rich(bystander), fHero = Rich(hero0), fE = Rich(e); string f0 = Rich(t);
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "TAU43"), 2);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == 18, "pos.TAU43.naturalPlay.ok.cost2Paid.handLeft", "code=" + code + " hand=" + ctx.Players[0].Hand.Count + " energy=" + ctx.Players[0].Energy);
        R.Ok(t.Attack == a0 && t.RangedAttack == r0 && t.Health == hp0 && t.MaxHealth == m0 && t.Armor == arm0 + 3, "pos.TAU43.target.armour0to3.attackRangedHealthUnchanged", Stat(t));
        R.Ok(t.Has("vanguard") && t.KwValue("vanguard") == 1 && RecOkT(t, "vanguard", 1, 2) && RecCountT(t, "vanguard", 2) == 1 && RecCountT(t, "vanguard", 0) == 0, "pos.TAU43.target.vanguardKw0to1.timedRecordT2", Full(t));
        R.Ok(TempCount(t) == 2 && HasTemp(t, true, "vanguard", 1, 0, true, true) && HasTemp(t, false, "armour", 3, 0, true, false), "pos.TAU43.target.tempBuffs.keywordVanguard1+armour3.owner0.untilMyNextTurn", TraitDump(t));
        R.Ok(Rich(bystander) == fBy && Rich(hero0) == fHero && Rich(e) == fE, "pos.TAU43.ta30OnlyChosen.bystanderHeroEnemyUntouched", Rich(bystander) + " || " + Rich(e));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.TAU43.counters.exec1Steps2Buffed2.noRng", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU43·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU43·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·TAU43·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("untilPlayerTurnStart", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && L0.IndexOf("addTrait(3) vanguard(980) traitValue=0", StringComparison.Ordinal) >= 0 && L0.IndexOf("写入层数 1", StringComparison.Ordinal) >= 0
            && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("KwValue 0→1，记录 0→1 · 新挂 · 限时TempBuff 0→1 ✓", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_T43_TGT", StringComparison.Ordinal) >= 0, "pos.TAU43.log.step0.addTraitVanguardUntilPlayerTurnStart", L0);
        R.Ok(i1 > i0 && L1.IndexOf("untilPlayerTurnStart", StringComparison.Ordinal) >= 0 && L1.IndexOf("armour+3", StringComparison.Ordinal) >= 0 && L1.IndexOf("Armour 0→3", StringComparison.Ordinal) >= 0 && L1.IndexOf("TempBuffs 1→2 ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0, "pos.TAU43.log.step1.addStatsArmour3UntilPlayerTurnStart", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=2", StringComparison.Ordinal) >= 0, "pos.TAU43.log.summary.buffHits2", LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "原子引擎[AddTrait]·TAU43·step0") == 1 && CountLog(ctx, ev0, "原子引擎[AddStats]·TAU43·step1") == 1, "pos.TAU43.logs.threeAtomLinesOnly.singlePass", "n=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        // ── untilPlayerTurnStart：己方回合末/敌方回合开始/敌方回合末都仍在，施放者下回合开始才撤 ──
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Armor == arm0 + 3 && t.Has("vanguard") && t.KwValue("vanguard") == 1 && RecOkT(t, "vanguard", 1, 2) && TempCount(t) == 2, "pos.TAU43.ownEndTurn.notYetExpired", "active=" + ctx.Active + " " + Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ctx.Turn >= 1 && t.Armor == arm0 + 3 && t.KwValue("vanguard") == 1 && RecCountT(t, "vanguard", 2) == 1 && TempCount(t) == 2 && HasTemp(t, false, "armour", 3, 0, true, false), "pos.TAU43.opponentTurnStart.stillActive", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Full(t));
        EndAndPump(ctx);
        R.Ok(t.Armor == arm0 + 3 && t.KwValue("vanguard") == 1 && RecCountT(t, "vanguard", 2) == 1 && TempCount(t) == 2, "pos.TAU43.opponentEndTurn.stillActive", Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && Rich(t) == f0 && t.Armor == arm0 && !t.Has("vanguard") && t.KwValue("vanguard") == 0 && RecCountT(t, "vanguard", 2) == 0 && t.TraitEffects.Count == 0 && TempCount(t) == 0 && t.Attack == a0 && t.RangedAttack == r0 && t.Health == hp0, "pos.TAU43.casterNextTurnStart.expired.armourBack0.vanguardRemoved.recordGone.temp0", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Full(t));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0, "pos.TAU43.expiryDoesNotChangeCounters", Counters());
    }

    static void PosTau43RealVanguardStack(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 12);
        var og = PlaceReady(ctx, 0, 0, Get(pool, "AM13")); var hero0 = ctx.Players[0].Warlord;
        R.Ok(og != null && og.Has("vanguard") && og.KwValue("vanguard") == 1 && og.Armor == 0 && og.TraitEffects.Count == 0, "pos.TAU43.real.premiseAM13.staticVanguard1", og == null ? "null" : Rich(og));
        if (og == null) return;
        int atk0 = og.Attack, rng0 = og.RangedAttack, hp0 = og.Health; string hf = Rich(hero0);
        int code = PlayTacticFromHand(ctx, Get(pool, "TAU43"), 0);
        R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0, "pos.TAU43.real.naturalPlay.counters.buffed2", "code=" + code + " " + Counters());
        R.Ok(og.Attack == atk0 && og.RangedAttack == rng0 && og.Health == hp0 && og.Armor == 3 && og.Has("vanguard") && og.KwValue("vanguard") == 2 && RecOkT(og, "vanguard", 1, 2) && RecCountT(og, "vanguard", 2) == 1 && TempCount(og) == 2, "pos.TAU43.real.AM13.staticVanguard1to2.armour0to3.temp2", Rich(og));
        R.Ok(Rich(hero0) == hf, "pos.TAU43.real.heroWarlordNotChosenUntouched", Rich(hero0));
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(og.Armor == 3 && og.KwValue("vanguard") == 2 && RecCountT(og, "vanguard", 2) == 1 && TempCount(og) == 2, "pos.TAU43.real.opponentTurnStart.still2Armour3", Rich(og));
        EndAndPump(ctx);
        R.Ok(og.Armor == 3 && og.KwValue("vanguard") == 2 && TempCount(og) == 2, "pos.TAU43.real.endOfOpponentTurn.stillActive", Rich(og));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && og.Attack == atk0 && og.RangedAttack == rng0 && og.Health == hp0 && og.Armor == 0 && og.Has("vanguard") && og.KwValue("vanguard") == 1 && og.TraitEffects.Count == 0 && TempCount(og) == 0, "pos.TAU43.real.casterNextTurnStart.backToStaticVanguard1.armour0.noTemp", Rich(og));
    }

    static void PosE01(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 21);
        var t = PlaceReady(ctx, 0, 1, FakeUnit("B498_E01_TGT", 2, 6, 1, KwVehicle));
        var bystander = PlaceReady(ctx, 0, 0, FakeUnit("B498_E01_BYSTANDER", 3, 5, 2, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var e = PlaceReady(ctx, 1, 2, FakeUnit("B498_E01_ENEMY", 4, 4, 1, KwInfantry));
        R.Ok(t != null && bystander != null && hero0 != null && e != null, "pos.e01.setup", t == null ? "null" : Stat(t));
        if (t == null || bystander == null || hero0 == null || e == null) return;
        int a0 = t.Attack, r0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, m0 = t.MaxHealth;
        string f0 = Rich(t), fBy = Rich(bystander), fHero = Rich(hero0), fE = Rich(e);
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, E01), 1);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == 18, "pos.e01.naturalPlay.ok.cost2Paid.handLeft", "code=" + code + " hand=" + ctx.Players[0].Hand.Count + " energy=" + ctx.Players[0].Energy);
        R.Ok(t.Attack == a0 + 3 && t.RangedAttack == r0 + 3 && t.Armor == arm0 && t.Health == hp0 && t.MaxHealth == m0, "pos.e01.target.melee+3Ranged+3.armourHealthUnchanged", Stat(t));
        R.Ok(t.Has("invulnerable") && t.KwValue("invulnerable") == 1 && RecOkT(t, "invulnerable", 1, 2) && RecCountT(t, "invulnerable", 2) == 1 && RecCountT(t, "invulnerable", 0) == 0, "pos.e01.target.invulnerableKw0to1.timedRecordT2", Full(t));
        R.Ok(TempCount(t) == 3 && HasTemp(t, false, "attack", 3, 0, true, false) && HasTemp(t, false, "ranged", 3, 0, true, false) && HasTemp(t, true, "invulnerable", 1, 0, true, true), "pos.e01.target.tempBuffs.attack3+ranged3+keywordInvulnerable1.owner0.untilMyNextTurn", TraitDump(t));
        R.Ok(Rich(bystander) == fBy && Rich(hero0) == fHero && Rich(e) == fE, "pos.e01.ta30OnlyChosen.bystanderHeroEnemyUntouched", Rich(bystander) + " || " + Rich(hero0) + " || " + Rich(e));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.e01.counters.exec1Steps2Buffed2.noRng", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·" + E01 + "·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + E01 + "·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·" + E01 + "·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("untilPlayerTurnStart", StringComparison.Ordinal) >= 0 && L0.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+3 ranged+3 armour+0 health+0", StringComparison.Ordinal) >= 0 && L0.IndexOf("Attack 2→5 RangedAttack 1→4", StringComparison.Ordinal) >= 0 && L0.IndexOf("TempBuffs 0→2 ✓", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0, "pos.e01.log.step0.addStatsMeleeRanged3UntilPlayerTurnStart", L0);
        R.Ok(i1 > i0 && L1.IndexOf("untilPlayerTurnStart", StringComparison.Ordinal) >= 0 && L1.IndexOf("addTrait(3) invulnerable(310) traitValue=0", StringComparison.Ordinal) >= 0 && L1.IndexOf("KwValue 0→1，记录 0→1 · 新挂 · 限时TempBuff 2→3 ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0, "pos.e01.log.step1.addTraitInvulnerableUntilPlayerTurnStart", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=2", StringComparison.Ordinal) >= 0, "pos.e01.log.summary.buffHits2", LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "原子引擎[AddStats]·" + E01 + "·step0") == 1 && CountLog(ctx, ev0, "原子引擎[AddTrait]·" + E01 + "·step1") == 1, "pos.e01.logs.threeAtomLinesOnly.singlePass", "n=" + CountLog(ctx, ev0, "原子引擎["));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Attack == a0 + 3 && t.RangedAttack == r0 + 3 && t.KwValue("invulnerable") == 1 && RecOkT(t, "invulnerable", 1, 2) && TempCount(t) == 3, "pos.e01.ownEndTurn.notYetExpired", "active=" + ctx.Active + " " + Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ctx.Turn >= 1 && t.Attack == a0 + 3 && t.RangedAttack == r0 + 3 && t.KwValue("invulnerable") == 1 && TempCount(t) == 3 && HasTemp(t, false, "attack", 3, 0, true, false) && HasTemp(t, false, "ranged", 3, 0, true, false), "pos.e01.opponentTurnStart.stillActive", "turn=" + ctx.Turn + " " + Full(t));
        EndAndPump(ctx);
        R.Ok(t.Attack == a0 + 3 && t.RangedAttack == r0 + 3 && t.KwValue("invulnerable") == 1 && RecCountT(t, "invulnerable", 2) == 1 && TempCount(t) == 3, "pos.e01.opponentEndTurn.stillActive", Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && Rich(t) == f0 && t.Attack == a0 && t.RangedAttack == r0 && t.Armor == arm0 && t.Health == hp0 && !t.Has("invulnerable") && t.KwValue("invulnerable") == 0 && t.TraitEffects.Count == 0 && TempCount(t) == 0, "pos.e01.casterNextTurnStart.expired.statsBack.invulnerableRemoved.recordGone.temp0", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Full(t));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0, "pos.e01.expiryDoesNotChangeCounters", Counters());
    }

    static void PosGof101HasStomp(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 31);
        var t = PlaceReady(ctx, 0, 0, Get(pool, "GOF79")); var hero0 = ctx.Players[0].Warlord;
        R.Ok(t != null && t.Has("stomp") && t.KwValue("stomp") == 1 && t.TraitEffects.Count == 0 && t.TempBuffs.Count == 0, "pos.GOF101.hasStomp.premiseGOF79.staticStomp1NoRecord", t == null ? "null" : Rich(t));
        if (t == null) return;
        int a0 = t.Attack, r0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, m0 = t.MaxHealth; string f0 = Rich(t); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 0);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == 18, "pos.GOF101.hasStomp.naturalPlay.ok.cost2Paid.handLeft", "code=" + code + " hand=" + ctx.Players[0].Hand.Count + " energy=" + ctx.Players[0].Energy);
        R.Ok(t.Attack == a0 + 2 && t.RangedAttack == r0 && t.Armor == arm0 && t.Health == hp0 && t.MaxHealth == m0, "pos.GOF101.hasStomp.row0.timedMelee+2.otherStatsUnchanged", Stat(t));
        R.Ok(t.Has("stomp") && t.KwValue("stomp") == 1 && t.TraitEffects.Count == 0 && RecCountT(t, "stomp", 0) == 0 && RecCountT(t, "stomp", 1) == 0, "pos.GOF101.hasStomp.row1Skipped.noNewStompRecord.noDuplicateTrait", Full(t));
        R.Ok(TempCount(t) == 1 && HasTemp(t, false, "attack", 2, 0, false, false) && !HasTemp(t, false, "attack", 2, 0, true, false), "pos.GOF101.hasStomp.tempBuff.attack2.owner0.untilEndOfTurn", TraitDump(t));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.GOF101.hasStomp.counters.exec1Steps2Buffed1(onlyRow0).noRng", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF101·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GOF101·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·GOF101·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("ta90_friendly_hero_minions_trait1240", StringComparison.Ordinal) >= 0 && L0.IndexOf("untilEndOfTurn", StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+2", StringComparison.Ordinal) >= 0 && L0.IndexOf("Attack 3→5", StringComparison.Ordinal) >= 0 && L0.IndexOf("TempBuffs 0→1 ✓", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("Beast Snagga Boy", StringComparison.Ordinal) >= 0, "pos.GOF101.hasStomp.log.step0.timedAttack2", L0);
        R.Ok(i1 > i0 && L1.IndexOf("ta90_friendly_hero_minions_trait1240_exclude", StringComparison.Ordinal) >= 0 && L1.IndexOf("permanent(", StringComparison.Ordinal) >= 0 && L1.IndexOf("addTrait(3) stomp(1240) traitValue=0", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1", StringComparison.Ordinal) < 0, "pos.GOF101.hasStomp.log.step1.permanentStompRowZeroTargets", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.GOF101.hasStomp.log.summary.buffHits1", LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3, "pos.GOF101.hasStomp.logs.threeAtomLinesOnly", "n=" + CountLog(ctx, ev0, "原子引擎["));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && Rich(t) == f0 && t.Attack == a0 && t.Has("stomp") && t.KwValue("stomp") == 1 && t.TraitEffects.Count == 0 && TempCount(t) == 0, "pos.GOF101.hasStomp.endTurn.attackBackTo3.staticStompKept.temp0.records0", "active=" + ctx.Active + " " + Rich(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && Rich(t) == f0, "pos.GOF101.hasStomp.opponentTurnStart.exactBaseline", Rich(t));
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && Rich(t) == f0 && Exec == 1 && Steps == 2 && Buffed == 1, "pos.GOF101.hasStomp.fullRound.baseline.counters", "turn=" + ctx.Turn + " " + Counters());
    }

    static void PosGof101NoStomp(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 32);
        var t = PlaceReady(ctx, 0, 0, FakeUnit("B498_G101_PLAIN_INF", 2, 4, 1, KwInfantry));
        var ally = PlaceReady(ctx, 0, 1, FakeUnit("B498_G101_BYSTANDER_VEH", 3, 6, 2, KwVehicle));
        R.Ok(t != null && ally != null && !t.Has("stomp") && t.KwValue("stomp") == 0 && t.TraitEffects.Count == 0, "pos.GOF101.noStomp.premise", t == null ? "null" : Rich(t));
        if (t == null || ally == null) return;
        int a0 = t.Attack, r0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, m0 = t.MaxHealth; string fBy = Rich(ally); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 0);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == 18, "pos.GOF101.noStomp.naturalPlay.ok.cost2Paid.handLeft", "code=" + code + " energy=" + ctx.Players[0].Energy);
        R.Ok(t.Attack == a0 && t.RangedAttack == r0 && t.Armor == arm0 && t.Health == hp0 && t.MaxHealth == m0 && TempCount(t) == 0, "pos.GOF101.noStomp.row0Skipped.attackUnchanged.noTempBuffs", Rich(t));
        R.Ok(t.Has("stomp") && t.KwValue("stomp") == 1 && RecOkT(t, "stomp", 1, 0) && RecCountT(t, "stomp", 0) == 1 && RecCountT(t, "stomp", 1) == 0 && RecCountT(t, "stomp", 2) == 0 && t.TraitEffects.Count == 1, "pos.GOF101.noStomp.row1.permanentStompRecordT0Value1", Full(t));
        R.Ok(Rich(ally) == fBy, "pos.GOF101.noStomp.ta90OnlyChosen.bystanderGetsNothing", Rich(ally));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.GOF101.noStomp.counters.exec1Steps2Buffed1(onlyRow1).noRng", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF101·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GOF101·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·GOF101·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("untilEndOfTurn", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && L0.IndexOf("Attack 2→2", StringComparison.Ordinal) < 0, "pos.GOF101.noStomp.log.step0.zeroTargets", L0);
        R.Ok(i1 > i0 && L1.IndexOf("permanent(", StringComparison.Ordinal) >= 0 && L1.IndexOf("addTrait(3) stomp(1240) traitValue=0", StringComparison.Ordinal) >= 0 && L1.IndexOf("写入层数 1：KwValue 0→1，记录 0→1 · 新挂 · 永久无TempBuff ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B498_G101_PLAIN_INF", StringComparison.Ordinal) >= 0, "pos.GOF101.noStomp.log.step1.permanentStompNewRecord", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.GOF101.noStomp.log.summary.buffHits1", LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3, "pos.GOF101.noStomp.logs.threeAtomLinesOnly", "n=" + CountLog(ctx, ev0, "原子引擎["));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Attack == a0 && t.RangedAttack == r0 && t.Has("stomp") && t.KwValue("stomp") == 1 && RecOkT(t, "stomp", 1, 0) && RecCountT(t, "stomp", 0) == 1 && TempCount(t) == 0, "pos.GOF101.noStomp.endTurn.permanentStompSurvives.attackStays2", "active=" + ctx.Active + " " + Full(t));
        BeginAndPump(ctx); R.Ok(t.KwValue("stomp") == 1 && RecCountT(t, "stomp", 0) == 1 && t.Attack == a0, "pos.GOF101.noStomp.opponentTurnStart.stompStill", Full(t));
        EndAndPump(ctx); R.Ok(t.KwValue("stomp") == 1 && RecCountT(t, "stomp", 0) == 1 && t.Attack == a0, "pos.GOF101.noStomp.opponentEndTurn.stompStill", Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && t.Attack == a0 && t.KwValue("stomp") == 1 && RecOkT(t, "stomp", 1, 0) && RecCountT(t, "stomp", 0) == 1 && t.TraitEffects.Count == 1 && TempCount(t) == 0, "pos.GOF101.noStomp.casterNextTurnStart.stompPermRecordStill", "turn=" + ctx.Turn + " " + Full(t));
        // ── 同一目标第二张：现在已有（运行时永久）stomp ⇒ 第二张改走 row0：本回合近战+2，不再挂第二条 stomp；回合末攻击回滚、stomp 永久记录仍在 ──
        int ev1 = ctx.Events.Count; ResetMine();
        int code2 = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 0);
        R.Ok(code2 == RuleCodes.OK && t.Attack == a0 + 2 && t.RangedAttack == r0 && TempCount(t) == 1 && HasTemp(t, false, "attack", 2, 0, false, false), "pos.GOF101.secondCast.nowHasRuntimeStomp.timedMelee+2Only.tempAttack2", Rich(t));
        R.Ok(t.KwValue("stomp") == 1 && RecOkT(t, "stomp", 1, 0) && RecCountT(t, "stomp", 0) == 1 && t.TraitEffects.Count == 1, "pos.GOF101.secondCast.stompRecordStillSingleUnchanged", Full(t));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0, "pos.GOF101.secondCast.countersReset.buffed1", Counters());
        int j0 = LogIdx(ctx, ev1, "原子引擎[AddStats]·GOF101·step0"); int j1 = LogIdx(ctx, ev1, "原子引擎[AddTrait]·GOF101·step1"); int jS = LogIdx(ctx, ev1, "原子引擎[AddStats+AddTrait]·GOF101·tactic"); string M0 = LogAt(ctx, j0), M1 = LogAt(ctx, j1), MS = LogAt(ctx, jS);
        R.Ok(j0 >= 0 && M0.IndexOf("Attack 2→4", StringComparison.Ordinal) >= 0 && M0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && j1 > j0 && M1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && jS > j1 && MS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0, "pos.GOF101.secondCast.logs.row0Hits.row1Empty", M0 + " || " + M1 + " || " + MS);
        EndAndPump(ctx);
        R.Ok(t.Attack == a0 && t.RangedAttack == r0 && t.KwValue("stomp") == 1 && RecOkT(t, "stomp", 1, 0) && RecCountT(t, "stomp", 0) == 1 && t.TraitEffects.Count == 1 && TempCount(t) == 0, "pos.GOF101.secondCast.endTurn.attackBack2.timedOnlyExpired.permanentStompStill", Full(t));
    }

    static void PosGof101Hero(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 33);
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        R.Ok(hero0 != null && hero1 != null && !hero0.Has("stomp") && !hero1.Has("stomp"), "pos.GOF101.hero.setup", hero0 == null ? "null" : Rich(hero0));
        if (hero0 == null || hero1 == null) return;
        int a0 = hero0.Attack, r0 = hero0.RangedAttack, hp0 = hero0.Health, m0 = hero0.MaxHealth; string f1 = Rich(hero1); int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 4);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == 18 && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0, "pos.GOF101.hero.naturalPlay.ok.exec1Steps2Buffed1", "code=" + code + " " + Counters());
        R.Ok(hero0.Attack == a0 && hero0.RangedAttack == r0 && hero0.Health == hp0 && hero0.MaxHealth == m0 && TempCount(hero0) == 0, "pos.GOF101.hero.attackUnchanged.noTempBuffs", Rich(hero0));
        R.Ok(hero0.Has("stomp") && hero0.KwValue("stomp") == 1 && RecOkT(hero0, "stomp", 1, 0) && RecCountT(hero0, "stomp", 0) == 1 && hero0.TraitEffects.Count == 1, "pos.GOF101.hero.includeHero1.gainsPermanentStompRecord", Full(hero0));
        R.Ok(Rich(hero1) == f1, "pos.GOF101.hero.enemyWarlordUntouched", Rich(hero1));
        int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GOF101·step1"); string L1 = LogAt(ctx, i1);
        R.Ok(i1 >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B498_HERO0", StringComparison.Ordinal) >= 0 && L1.IndexOf("slot=4", StringComparison.Ordinal) >= 0 && L1.IndexOf("KwValue 0→1，记录 0→1 · 新挂 · 永久无TempBuff ✓", StringComparison.Ordinal) >= 0, "pos.GOF101.hero.log.step1.includeHeroTarget", L1);
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && hero0.KwValue("stomp") == 1 && RecCountT(hero0, "stomp", 0) == 1 && hero0.Attack == a0 && TempCount(hero0) == 0, "pos.GOF101.hero.permanentStompSurvivesOpponentTurnStart", Rich(hero0));
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && hero0.KwValue("stomp") == 1 && RecOkT(hero0, "stomp", 1, 0) && RecCountT(hero0, "stomp", 0) == 1 && hero0.Attack == a0 && TempCount(hero0) == 0, "pos.GOF101.hero.permanentStompSurvivesOwnNextTurnStart", Rich(hero0));
    }

    static void PosTau74Infantry(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 41);
        var t = PlaceReady(ctx, 0, 2, FakeUnit("B498_T74_INF", 2, 4, 1, KwInfantry));
        var bystander = PlaceReady(ctx, 0, 0, FakeUnit("B498_T74_BYSTANDER_VEH", 3, 6, 2, KwVehicle));
        var hero0 = ctx.Players[0].Warlord;
        R.Ok(t != null && bystander != null && hero0 != null && !t.Has("flank") && !bystander.Has("flank"), "pos.TAU74.infantry.setup", t == null ? "null" : Rich(t));
        if (t == null || bystander == null || hero0 == null) return;
        int a0 = t.Attack, r0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, m0 = t.MaxHealth; string fBy = Rich(bystander), fHero = Rich(hero0); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "TAU74"), 2);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == 18, "pos.TAU74.infantry.naturalPlay.ok.cost2Paid.handLeft", "code=" + code + " energy=" + ctx.Players[0].Energy);
        R.Ok(t.Attack == a0 + 3 && t.RangedAttack == r0 && t.Armor == arm0 && t.Health == hp0 && t.MaxHealth == m0, "pos.TAU74.infantry.row0.melee+3Only", Stat(t));
        R.Ok(t.Has("flank") && t.KwValue("flank") == 1 && RecOkT(t, "flank", 1, 0) && RecCountT(t, "flank", 0) == 1 && RecCountT(t, "flank", 1) == 0 && RecCountT(t, "flank", 2) == 0 && t.TraitEffects.Count == 1, "pos.TAU74.infantry.row1.permanentFlankRecordT0Value1", Full(t));
        R.Ok(TempCount(t) == 1 && HasTemp(t, false, "attack", 3, 0, false, false) && !HasTemp(t, true, "flank", 1, 0, false, true), "pos.TAU74.infantry.tempBuff.attack3UntilEndOfTurnOnly.noKeywordTemp", TraitDump(t));
        R.Ok(Rich(bystander) == fBy && Rich(hero0) == fHero, "pos.TAU74.infantry.ta30OnlyChosen.bystanderAndWarlordUntouched", Rich(bystander) + " || " + Rich(hero0));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.TAU74.infantry.counters.exec1Steps2Buffed2.noRng", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU74·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU74·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·TAU74·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("ta30_chosen", StringComparison.Ordinal) >= 0 && L0.IndexOf("untilEndOfTurn", StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+3 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0 && L0.IndexOf("Attack 2→5", StringComparison.Ordinal) >= 0 && L0.IndexOf("TempBuffs 0→1 ✓", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0, "pos.TAU74.infantry.log.step0.timedAttack3", L0);
        R.Ok(i1 > i0 && L1.IndexOf("ta90_friendly_minions_kw5", StringComparison.Ordinal) >= 0 && L1.IndexOf("permanent(", StringComparison.Ordinal) >= 0 && L1.IndexOf("addTrait(3) flank(460) traitValue=0", StringComparison.Ordinal) >= 0 && L1.IndexOf("写入层数 1：KwValue 0→1，记录 0→1 · 新挂 · 永久无TempBuff ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B498_T74_INF", StringComparison.Ordinal) >= 0, "pos.TAU74.infantry.log.step1.permanentFlank", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=2", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.TAU74.infantry.log.summary.buffHits2", LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "原子引擎[AddStats]·TAU74·step0") == 1 && CountLog(ctx, ev0, "原子引擎[AddTrait]·TAU74·step1") == 1, "pos.TAU74.infantry.logs.threeAtomLinesOnly.singlePass", "n=" + CountLog(ctx, ev0, "原子引擎["));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Attack == a0 && t.RangedAttack == r0 && t.Has("flank") && t.KwValue("flank") == 1 && RecOkT(t, "flank", 1, 0) && RecCountT(t, "flank", 0) == 1 && TempCount(t) == 0, "pos.TAU74.infantry.endTurn.attackBack2.timedBuffGone.permanentFlankStillRecordAndKw1", "active=" + ctx.Active + " " + Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Attack == a0 && t.KwValue("flank") == 1 && RecCountT(t, "flank", 0) == 1 && TempCount(t) == 0, "pos.TAU74.infantry.opponentTurnStart.flankStill", Rich(t));
        EndAndPump(ctx);
        R.Ok(t.Attack == a0 && t.KwValue("flank") == 1 && RecCountT(t, "flank", 0) == 1 && TempCount(t) == 0, "pos.TAU74.infantry.opponentEndTurn.flankStill", Rich(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && t.Attack == a0 && t.RangedAttack == r0 && t.Armor == arm0 && t.Health == hp0 && t.KwValue("flank") == 1 && RecOkT(t, "flank", 1, 0) && t.TraitEffects.Count == 1 && TempCount(t) == 0 && Exec == 1 && Steps == 2 && Buffed == 2, "pos.TAU74.infantry.casterNextTurnStart.timedGone.permanentFlankIntact.counters", "turn=" + ctx.Turn + " " + Full(t) + " " + Counters());
    }

    static void PosTau74Vehicle(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 42);
        var t = PlaceReady(ctx, 0, 1, FakeUnit("B498_T74_VEH", 3, 6, 2, KwVehicle));
        R.Ok(t != null && !t.Has("flank") && t.TraitEffects.Count == 0, "pos.TAU74.vehicle.setup", t == null ? "null" : Rich(t));
        if (t == null) return;
        int a0 = t.Attack, r0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health, m0 = t.MaxHealth; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "TAU74"), 1);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Energy == 18 && t.Attack == a0 + 3 && t.RangedAttack == r0 && t.Armor == arm0 && t.Health == hp0 && t.MaxHealth == m0, "pos.TAU74.vehicle.naturalPlay.row0Attack3.otherStatsUnchanged", "code=" + code + " " + Stat(t));
        R.Ok(!t.Has("flank") && t.KwValue("flank") == 0 && t.TraitEffects.Count == 0 && TempCount(t) == 1 && HasTemp(t, false, "attack", 3, 0, false, false), "pos.TAU74.vehicle.row1NotInfantry.noFlank.noRecord.onlyTempAttack3", Rich(t));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.TAU74.vehicle.counters.exec1Steps2Buffed1.noRng", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU74·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU74·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·TAU74·tactic"); string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("Attack 3→6", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && i1 > i0 && L1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("permanent(", StringComparison.Ordinal) >= 0 && iS > i1 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.TAU74.vehicle.logs.row0Hit1.row1Empty.summaryBuffHits1", L0 + " || " + L1 + " || " + LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3, "pos.TAU74.vehicle.logs.threeAtomLinesOnly", "n=" + CountLog(ctx, ev0, "原子引擎["));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Attack == a0 && t.RangedAttack == r0 && !t.Has("flank") && t.TraitEffects.Count == 0 && TempCount(t) == 0, "pos.TAU74.vehicle.endTurn.attackBack3.noFlank.cleanBaseline", "active=" + ctx.Active + " " + Rich(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Attack == a0 && !t.Has("flank") && t.TraitEffects.Count == 0 && TempCount(t) == 0, "pos.TAU74.vehicle.opponentTurnStart.clean", Rich(t));
    }

    static void PosSau44(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 51);
        var plain = PlaceReady(ctx, 0, 0, FakeUnit("B498_S44_PLAIN_INF", 2, 4, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B498_S44_VEH", 3, 6, 2, KwVehicle));
        var d1 = PlaceReady(ctx, 0, 2, Get(pool, "SAU18"));
        var d2 = PlaceReady(ctx, 0, 3, Get(pool, "SAU3"));
        var blast = PlaceReady(ctx, 0, 5, Get(pool, "AM12"));
        var hero0 = ctx.Players[0].Warlord;
        var eD = PlaceReady(ctx, 1, 0, Get(pool, "SAU3"));
        var ePlain = PlaceReady(ctx, 1, 1, FakeUnit("B498_S44_ENEMY_PLAIN", 2, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(plain != null && veh != null && d1 != null && d2 != null && blast != null && hero0 != null && eD != null && ePlain != null && hero1 != null, "pos.SAU44.setup", plain == null ? "null" : Stat(plain));
        if (plain == null || veh == null || d1 == null || d2 == null || blast == null || hero0 == null || eD == null || ePlain == null || hero1 == null) return;
        R.Ok(!hero0.Has("destroyer") && !plain.Has("destroyer") && !veh.Has("destroyer") && !blast.Has("destroyer") && d1.Has("destroyer") && d1.KwValue("destroyer") == 1 && d2.Has("destroyer") && d2.KwValue("destroyer") == 1 && d1.IsAlive && d2.IsAlive && !d1.IsRemnant && !d2.IsRemnant, "pos.SAU44.premise.realDestroyersTrait680SAU18SAU3", (d1 == null ? "null" : Rich(d1)) + " || " + (d2 == null ? "null" : Rich(d2)));
        int pa = plain.Attack, va = veh.Attack, d1a = d1.Attack, d2a = d2.Attack, ba = blast.Attack, ha = hero0.Attack; int pr = plain.RangedAttack, vr = veh.RangedAttack, d1r = d1.RangedAttack, d2r = d2.RangedAttack, br = blast.RangedAttack, hr = hero0.RangedAttack;
        string fPlain = Rich(plain), fVeh = Rich(veh), fD1 = Rich(d1), fD2 = Rich(d2), fBlast = Rich(blast), fHero = Rich(hero0), fED = Rich(eD), fEP = Rich(ePlain), fH1 = Rich(hero1);
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "SAU44"), -1);
        R.Ok(code == RuleCodes.OK && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Energy == 17, "pos.SAU44.naturalPlay.ok.cost3Paid.handLeft", "code=" + code + " hand=" + ctx.Players[0].Hand.Count + " energy=" + ctx.Players[0].Energy);
        R.Ok(plain.Attack == pa + 1 && plain.RangedAttack == pr && veh.Attack == va + 1 && veh.RangedAttack == vr && blast.Attack == ba + 1 && blast.RangedAttack == br && hero0.Attack == ha + 1 && hero0.RangedAttack == hr, "pos.SAU44.nonDestroyers.plainVehicleFlamerHero.melee+1Each.otherStatsUnchanged", Stat(plain) + " | " + Stat(veh) + " | " + Stat(blast) + " | " + Stat(hero0));
        R.Ok(d1.Attack == d1a + 3 && d1.RangedAttack == d1r && d2.Attack == d2a + 3 && d2.RangedAttack == d2r, "pos.SAU44.destroyers.realSAU18SAU3.melee+3(total+1then+2)", Stat(d1) + " | " + Stat(d2));
        R.Ok(TempCount(plain) == 1 && HasTemp(plain, false, "attack", 1, 0, false, false) && TempCount(veh) == 1 && HasTemp(veh, false, "attack", 1, 0, false, false) && TempCount(blast) == 1 && HasTemp(blast, false, "attack", 1, 0, false, false) && TempCount(hero0) == 1 && HasTemp(hero0, false, "attack", 1, 0, false, false), "pos.SAU44.nonDestroyers.eachSingleTempAttack1.untilEndOfTurn", TraitDump(plain) + " | " + TraitDump(veh) + " | " + TraitDump(hero0));
        R.Ok(TempCount(d1) == 2 && HasTemp(d1, false, "attack", 1, 0, false, false) && HasTemp(d1, false, "attack", 2, 0, false, false) && TempCount(d2) == 2 && HasTemp(d2, false, "attack", 1, 0, false, false) && HasTemp(d2, false, "attack", 2, 0, false, false), "pos.SAU44.destroyers.eachTwoSeparateTempBuffs.attack1+attack2", TraitDump(d1) + " | " + TraitDump(d2));
        R.Ok(plain.TraitEffects.Count == 0 && veh.TraitEffects.Count == 0 && blast.TraitEffects.Count == 0 && hero0.TraitEffects.Count == 0 && d1.TraitEffects.Count == 0 && d2.TraitEffects.Count == 0, "pos.SAU44.noTraitRecordsCreated", TraitDump(d1));
        R.Ok(Rich(eD) == fED && Rich(ePlain) == fEP && Rich(hero1) == fH1, "pos.SAU44.enemyDestroyerAndEnemyPlainUntouched.friendlyGate", Rich(eD) + " || " + Rich(ePlain));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 8 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "pos.SAU44.counters.exec1Steps2Buffed8(row0Six+row1Two).noRng", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·SAU44·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·SAU44·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddStats]·SAU44·tactic");
        string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1), LS = LogAt(ctx, iS);
        R.Ok(i0 >= 0 && L0.IndexOf("ta10_friendly_hero_minions", StringComparison.Ordinal) >= 0 && L0.IndexOf("untilEndOfTurn", StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+1 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 6/6 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("TempBuffs 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_S44_PLAIN_INF", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_S44_VEH", StringComparison.Ordinal) >= 0 && L0.IndexOf("Flamer Trooper", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_HERO0", StringComparison.Ordinal) >= 0, "pos.SAU44.log.step0.attack1AllSixFriendly", L0);
        R.Ok(i1 > i0 && L1.IndexOf("ta10_friendly_hero_minions_trait680", StringComparison.Ordinal) >= 0 && L1.IndexOf("untilEndOfTurn", StringComparison.Ordinal) >= 0 && L1.IndexOf("melee+2 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("TempBuffs 1→2", StringComparison.Ordinal) >= 0 && L1.IndexOf("Skorpekh Destroyer", StringComparison.Ordinal) >= 0 && L1.IndexOf("Flayed One", StringComparison.Ordinal) >= 0 && L1.IndexOf("B498_S44_PLAIN_INF", StringComparison.Ordinal) < 0 && L1.IndexOf("Flamer Trooper", StringComparison.Ordinal) < 0 && L1.IndexOf("B498_HERO0", StringComparison.Ordinal) < 0, "pos.SAU44.log.step1.attack2OnlyTrait680Destroyers", L1);
        R.Ok(iS > i1 && LS.IndexOf("buffHits=8", StringComparison.Ordinal) >= 0 && LS.IndexOf("executions=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffed=8", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=0", StringComparison.Ordinal) >= 0, "pos.SAU44.log.summary.buffHits8", LS);
        R.Ok(CountLog(ctx, ev0, "原子引擎[") == 3 && CountLog(ctx, ev0, "原子引擎[AddStats]·SAU44·step0") == 1 && CountLog(ctx, ev0, "原子引擎[AddStats]·SAU44·step1") == 1, "pos.SAU44.logs.threeAtomLinesOnly.singlePass", "n=" + CountLog(ctx, ev0, "原子引擎["));
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && plain.Attack == pa && veh.Attack == va && d1.Attack == d1a && d2.Attack == d2a && blast.Attack == ba && hero0.Attack == ha, "pos.SAU44.endTurn.allSixMeleeRolledBack(+1and+3bothGone)", Stat(plain) + " | " + Stat(d1) + " | " + Stat(d2));
        R.Ok(Rich(plain) == fPlain && Rich(veh) == fVeh && Rich(d1) == fD1 && Rich(d2) == fD2 && Rich(blast) == fBlast && Rich(hero0) == fHero, "pos.SAU44.endTurn.allSixExactBaseline.tempBuffsGone.noRecords", "plain[" + Rich(plain) + "] d1[" + Rich(d1) + "]");
        R.Ok(Rich(eD) == fED && Rich(ePlain) == fEP && Rich(hero1) == fH1, "pos.SAU44.endTurn.enemiesStillUntouched", Rich(eD));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && Rich(plain) == fPlain && Rich(veh) == fVeh && Rich(d1) == fD1 && Rich(d2) == fD2 && Rich(blast) == fBlast && Rich(hero0) == fHero && Exec == 1 && Steps == 2 && Buffed == 8 && Drift == 0, "pos.SAU44.opponentTurnStart.staysExpired.countersUnchanged", "turn=" + ctx.Turn + " " + Counters());
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeDa50RemnantDeadExcluded(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 301);
        var a = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_DA50_A", 2, 4, 1, KwInfantry));
        var rem = PlaceReady(ctx, 0, 1, FakeUnit("B498_ED_DA50_REM", 3, 5, 1, KwInfantry)); rem.IsRemnant = true;
        var dead = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_DA50_DEAD", 4, 6, 1, KwVehicle)); dead.Health = 0;
        var hero0 = ctx.Players[0].Warlord;
        R.Ok(a != null && rem != null && dead != null && hero0 != null, "edge.DA50.pool.setup", a == null ? "null" : Stat(a));
        if (a == null || rem == null || dead == null || hero0 == null) return;
        int a0 = a.Attack, h0 = hero0.Attack; string fA = Rich(a), fH = Rich(hero0), fRem = Rich(rem), fDead = Rich(dead); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        int code = PlayTacticFromHand(ctx, Get(pool, "DA50"), -1);
        R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 4 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.DA50.remnantAndDeadExcluded.buffed4=(hero+normal)x2", "code=" + code + " " + Counters());
        R.Ok(a.Attack == a0 + 1 && a.KwValue("blast") == 1 && RecCountT(a, "blast", 1) == 1 && hero0.Attack == h0 + 1 && hero0.KwValue("blast") == 1 && RecCountT(hero0, "blast", 1) == 1, "edge.DA50.remnantAndDeadExcluded.heroAndAliveInfantryGotMelee1AndBlast1", Stat(a) + " | " + Stat(hero0));
        R.Ok(Rich(rem) == fRem && Rich(dead) == fDead && TempCount(rem) == 0 && TempCount(dead) == 0 && rem.Attack == 3 && dead.Attack == 4, "edge.DA50.remnantAndDeadUntouched.noTemp.noRecord", "rem[" + Rich(rem) + "] dead[" + Rich(dead) + "]");
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·DA50·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·DA50·step1"); string L0 = LogAt(ctx, i0), L1 = LogAt(ctx, i1);
        R.Ok(i0 >= 0 && L0.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_ED_DA50_A", StringComparison.Ordinal) >= 0 && L0.IndexOf("B498_ED_DA50_REM", StringComparison.Ordinal) < 0 && L0.IndexOf("B498_ED_DA50_DEAD", StringComparison.Ordinal) < 0, "edge.DA50.log.step0.onlyTwoQualifiedTargets", L0);
        R.Ok(i1 > i0 && L1.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B498_ED_DA50_REM", StringComparison.Ordinal) < 0 && L1.IndexOf("B498_ED_DA50_DEAD", StringComparison.Ordinal) < 0, "edge.DA50.log.step1.onlyTwoQualifiedTargets", L1);
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && Rich(a) == fA && Rich(hero0) == fH && Rich(dead) == fDead && Rich(rem) == fRem, "edge.DA50.endTurn.aliveTargetsReverted.remnantAndDeadUnchanged", "a[" + Rich(a) + "] hero0[" + Rich(hero0) + "] rem[" + Rich(rem) + "]");
    }

    static void EdgeTau43BadChosen(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 残骸 chosen：row0 TbApplyTrait 残骸闸拒 bt3 + row1 TsbApplyAddStats 残骸只收带 healthChange 的 addStats（armour-only h=0 整行拒）⇒ 0 生效 declined1 零状态。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 302);
            var rem = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_T43_REM", 3, 5, 1, KwInfantry)); if (rem == null) { R.Ok(false, "edge.TAU43.remnant.setup", "null"); return; }
            rem.IsRemnant = true; string f0 = Rich(rem); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU43"), rem, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(rem) == f0 && TempCount(rem) == 0 && rem.Armor == 0 && ctx.RandomNumbersIndex == ri0, "edge.TAU43.remnantChosen.claimedZeroAppliedDeclined1.stateUnchanged", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(rem));
            int iRefA = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU43·step0：'B498_ED_T43_REM' 是残骸"); int iRefB = LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU43·step1：'B498_ED_T43_REM' 是残骸"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·TAU43·tactic");
            R.Ok(iRefA >= 0 && iRefB >= 0 && iS >= 0 && LogAt(ctx, iS).IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LogAt(ctx, iS).IndexOf("declined=1", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "✓") < 0, "edge.TAU43.remnantChosen.bothPrimitivesRefuse.summaryBuffHits0", LogAt(ctx, iS));
        }
        // 已死 chosen：row0 TbApplyTrait 存活闸拒；row1 TsbApplyAddStats !IsAlive 拒 ⇒ 0 生效 declined1 零状态。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 303);
            var dead = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_T43_DEAD", 3, 5, 1, KwInfantry)); if (dead == null) { R.Ok(false, "edge.TAU43.dead.setup", "null"); return; }
            dead.Health = 0; string f0 = Rich(dead); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU43"), dead, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(dead) == f0 && TempCount(dead) == 0 && dead.Armor == 0 && dead.Attack == 3 && ctx.RandomNumbersIndex == ri0, "edge.TAU43.deadChosen.claimedZeroAppliedDeclined1.stateUnchanged", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(dead));
            int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU43·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU43·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·TAU43·tactic");
            R.Ok(i0 >= 0 && LogAt(ctx, i0).IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && LogAt(ctx, i0).IndexOf("已死", StringComparison.Ordinal) >= 0 && i1 > i0 && LogAt(ctx, i1).IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && LogAt(ctx, i1).IndexOf("已死", StringComparison.Ordinal) >= 0 && LogAt(ctx, i1).IndexOf("Armour 0→0", StringComparison.Ordinal) >= 0 && iS > i1 && LogAt(ctx, iS).IndexOf("buffHits=0", StringComparison.Ordinal) >= 0, "edge.TAU43.deadChosen.logs.bothRowsShowDeadNotApplied", LogAt(ctx, i1) + " || " + LogAt(ctx, iS));
        }
        // chosen=null：ta30 两行空表，仍认领 exec1 steps2 buffed0 declined1，施放者督军不被自动点选。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 304); var hero0 = ctx.Players[0].Warlord; if (hero0 == null) { R.Ok(false, "edge.TAU43.null.setup", "null"); return; }
            string f0 = Rich(hero0); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU43"), null, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(hero0) == f0 && ctx.RandomNumbersIndex == ri0, "edge.TAU43.nullChosen.claimedDeclined1.heroNotAutoPicked", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(hero0));
            int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU43·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU43·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·TAU43·tactic");
            R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && LogAt(ctx, i0).IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && LogAt(ctx, i1).IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && LogAt(ctx, i0).IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && LogAt(ctx, iS).IndexOf("buffHits=0", StringComparison.Ordinal) >= 0, "edge.TAU43.nullChosen.logs.bothEmpty", LogAt(ctx, i0) + " || " + LogAt(ctx, iS));
        }
    }

    static void EdgeTau43RepeatedCastRollback(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 同一目标同一回合连打两张：各自独立两条 TempBuff；vanguard timingBits2 同刻合并记录值1→2、KwValue1→2；armour 3→6 且两条 armour TempBuff 都到期时全撤。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 305);
        var t = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_T43_REP", 3, 5, 1, KwInfantry)); R.Ok(t != null, "edge.TAU43.repeat.setup", t == null ? "null" : Stat(t)); if (t == null) return;
        string f0 = Rich(t); int ev1;
        int c1 = PlayTacticFromHand(ctx, Get(pool, "TAU43"), 2);
        R.Ok(c1 == RuleCodes.OK && t.Armor == 3 && t.KwValue("vanguard") == 1 && RecOkT(t, "vanguard", 1, 2) && TempCount(t) == 2 && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0, "edge.TAU43.repeat.first.armour3.vanguard1.temp2", "code=" + c1 + " " + Full(t) + " " + Counters());
        ev1 = ctx.Events.Count;
        int c2 = PlayTacticFromHand(ctx, Get(pool, "TAU43"), 2);
        R.Ok(c2 == RuleCodes.OK && t.Attack == 3 && t.RangedAttack == 1 && t.Health == 5 && t.MaxHealth == 5 && t.Armor == 6, "edge.TAU43.repeat.second.armour3to6.otherStatsSame", "code=" + c2 + " " + Stat(t));
        R.Ok(t.Has("vanguard") && t.KwValue("vanguard") == 2 && RecOkT(t, "vanguard", 2, 2) && RecCountT(t, "vanguard", 2) == 1 && RecCountT(t, "vanguard", 0) == 0 && t.TraitEffects.Count == 1, "edge.TAU43.repeat.second.vanguardSameTimingMerged.recordValue2.singleRecord", Full(t));
        R.Ok(TempCount(t) == 4 && HasTemp(t, true, "vanguard", 1, 0, true, true) && HasTemp(t, false, "armour", 3, 0, true, false), "edge.TAU43.repeat.second.fourTempBuffs(twoVanguard1+twoArmour3).untilMyNextTurn", TraitDump(t));
        R.Ok(Exec == 2 && Steps == 4 && Buffed == 4 && Declined == 0 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.TAU43.repeat.second.counters.exec2Steps4Buffed4", Counters());
        int j0 = LogIdx(ctx, ev1, "原子引擎[AddTrait]·TAU43·step0"); int j1 = LogIdx(ctx, ev1, "原子引擎[AddStats]·TAU43·step1"); string M0 = LogAt(ctx, j0), M1 = LogAt(ctx, j1);
        R.Ok(j0 >= 0 && M0.IndexOf("KwValue 1→2，记录 1→1 · 已有→并入已有记录合并 · 限时TempBuff 2→3 ✓", StringComparison.Ordinal) >= 0, "edge.TAU43.repeat.second.log.step0.mergedIntoExistingTimedRecord", M0);
        R.Ok(j1 > j0 && M1.IndexOf("Armour 3→6", StringComparison.Ordinal) >= 0 && M1.IndexOf("TempBuffs 3→4 ✓", StringComparison.Ordinal) >= 0, "edge.TAU43.repeat.second.log.step1.armourStacksAgain.newTempBuff", M1);
        EndAndPump(ctx);
        R.Ok(ctx.Active == 1 && t.Armor == 6 && t.KwValue("vanguard") == 2 && RecOkT(t, "vanguard", 2, 2) && TempCount(t) == 4, "edge.TAU43.repeat.ownEndTurn.stillArmour6.vanguard2.records1.temp4", "active=" + ctx.Active + " " + Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 1 && ctx.Turn >= 1 && t.Armor == 6 && t.KwValue("vanguard") == 2 && RecCountT(t, "vanguard", 2) == 1 && TempCount(t) == 4, "edge.TAU43.repeat.opponentTurnStart.still", "turn=" + ctx.Turn + " " + Full(t));
        EndAndPump(ctx);
        R.Ok(t.Armor == 6 && t.KwValue("vanguard") == 2 && RecCountT(t, "vanguard", 2) == 1 && TempCount(t) == 4, "edge.TAU43.repeat.opponentEndTurn.still", Full(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && Rich(t) == f0 && t.Armor == 0 && !t.Has("vanguard") && t.KwValue("vanguard") == 0 && t.TraitEffects.Count == 0 && TempCount(t) == 0 && t.Attack == 3 && t.RangedAttack == 1 && t.Health == 5, "edge.TAU43.repeat.casterNextTurnStart.bothCastsFullyRolledBack.armour6to0.vanguardGone.records0.temp0", "active=" + ctx.Active + " turn=" + ctx.Turn + " " + Rich(t));
        R.Ok(Exec == 2 && Steps == 4 && Buffed == 4 && Declined == 0 && Drift == 0, "edge.TAU43.repeat.expiryKeepsCounters", Counters());
    }

    static void EdgeE01LayeredInvulnerable(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 306);
        var t = PlaceReady(ctx, 0, 1, FakeUnit("B498_ED_E01_PREINV", 2, 6, 1, KwVehicle)); R.Ok(t != null, "edge.e01.layered.setup", t == null ? "null" : Stat(t)); if (t == null) return;
        t.AddKeyword("invulnerable", 1);
        R.Ok(t.Has("invulnerable") && t.KwValue("invulnerable") == 1 && t.TraitEffects.Count == 0, "edge.e01.layered.premiseExistingInvulnerableKw1NoRecord", Rich(t));
        string f0 = Rich(t); int a0 = t.Attack, r0 = t.RangedAttack, arm0 = t.Armor, hp0 = t.Health;
        int code = PlayTacticFromHand(ctx, Get(pool, E01), 1);
        R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0, "edge.e01.layered.naturalPlay.counters", "code=" + code + " " + Counters());
        R.Ok(t.Attack == a0 + 3 && t.RangedAttack == r0 + 3 && t.Armor == arm0 && t.Health == hp0 && t.Has("invulnerable") && t.KwValue("invulnerable") == 2 && RecOkT(t, "invulnerable", 1, 2) && RecCountT(t, "invulnerable", 2) == 1 && TempCount(t) == 3 && HasTemp(t, true, "invulnerable", 1, 0, true, true), "edge.e01.layered.onTopOfExistingInvulnerable.Kw1to2.record1.temp3", Rich(t));
        EndAndPump(ctx); BeginAndPump(ctx);
        R.Ok(t.KwValue("invulnerable") == 2 && RecCountT(t, "invulnerable", 2) == 1 && TempCount(t) == 3 && t.Attack == a0 + 3 && t.RangedAttack == r0 + 3, "edge.e01.layered.opponentTurnStart.stillKw2.buffStatsActive", Rich(t));
        EndAndPump(ctx);
        R.Ok(t.KwValue("invulnerable") == 2 && RecCountT(t, "invulnerable", 2) == 1 && TempCount(t) == 3 && t.Attack == a0 + 3 && t.RangedAttack == r0 + 3, "edge.e01.layered.opponentEndTurn.still", Rich(t));
        BeginAndPump(ctx);
        R.Ok(ctx.Active == 0 && Rich(t) == f0 && t.Attack == a0 && t.RangedAttack == r0 && t.Has("invulnerable") && t.KwValue("invulnerable") == 1 && t.TraitEffects.Count == 0 && TempCount(t) == 0, "edge.e01.layered.casterNextTurnStart.backToExistingInvulnerable1.recordGone.statsBack", Rich(t));
    }

    static void Gof101ZeroCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, Func<BattleContext, UnitState> setup)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var u = setup(ctx);
        if (u == null) { R.Ok(false, "edge.GOF101." + name + ".setup", "null"); return; }
        string f0 = Rich(u); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), u, out fired);
        R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(u) == f0 && ctx.RandomNumbersIndex == ri0 && TempCount(u) == 0, "edge.GOF101." + name + ".claimedZeroAppliedDeclined1.stateUnchanged", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(u));
        int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·GOF101·tactic"); string LS = LogAt(ctx, iS);
        R.Ok(iS >= 0 && LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=1", StringComparison.Ordinal) >= 0, "edge.GOF101." + name + ".summary.buffHits0Declined1", LS);
    }

    static void EdgeGof101ZeroTargets(OwnerAssertReporter R, List<CardDef> pool)
    {
        Gof101ZeroCase(R, pool, SeedBase + 311, "remnantNoStomp", ctx => { var u = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_G101_REM", 2, 4, 1, KwInfantry)); u.IsRemnant = true; return u; });
        Gof101ZeroCase(R, pool, SeedBase + 312, "deadNoStomp", ctx => { var u = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_G101_DEAD", 2, 4, 1, KwInfantry)); u.Health = 0; return u; });
        Gof101ZeroCase(R, pool, SeedBase + 313, "deadWithStompKeyword", ctx => { var u = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_G101_DEADSTOMP", 2, 4, 1, KwInfantry)); u.AddKeyword("stomp", 1); u.Health = 0; return u; });
        Gof101ZeroCase(R, pool, SeedBase + 314, "enemyWithStompKeyword", ctx => { var u = PlaceReady(ctx, 1, 0, FakeUnit("B498_ED_G101_ENEMY_STOMP", 2, 4, 1, KwInfantry)); u.AddKeyword("stomp", 1); return u; });
        Gof101ZeroCase(R, pool, SeedBase + 315, "enemyNoStomp", ctx => PlaceReady(ctx, 1, 0, FakeUnit("B498_ED_G101_ENEMY", 2, 4, 1, KwInfantry)));
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 316); var ally = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_G101_BYSTANDER", 2, 4, 1, KwInfantry)); if (ally == null) { R.Ok(false, "edge.GOF101.null.setup", "null"); return; }
            string f0 = Rich(ally); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), null, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(ally) == f0 && ctx.RandomNumbersIndex == ri0 && TempCount(ally) == 0, "edge.GOF101.nullChosen.claimedDeclined1.friendlyBystanderNotAutoPicked", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(ally));
            int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF101·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GOF101·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·GOF101·tactic");
            R.Ok(i0 >= 0 && LogAt(ctx, i0).IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && i1 > i0 && LogAt(ctx, i1).IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && LogAt(ctx, i1).IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && iS > i1 && LogAt(ctx, iS).IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LogAt(ctx, iS).IndexOf("declined=1", StringComparison.Ordinal) >= 0, "edge.GOF101.nullChosen.logs.bothEmpty.summary0", LogAt(ctx, i0) + " || " + LogAt(ctx, i1) + " || " + LogAt(ctx, iS));
        }
    }

    static void EdgeGof101OtherShapes(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 友方非步兵（Vehicle）无 stomp → 仍属「friendly unit」：永久得 stomp，攻击不变，无 TempBuff。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 317); var veh = PlaceReady(ctx, 0, 1, FakeUnit("B498_ED_G101_VEH", 3, 6, 2, KwVehicle)); if (veh == null) { R.Ok(false, "edge.GOF101.vehicle.setup", "null"); return; }
            int a0 = veh.Attack, r0 = veh.RangedAttack, arm0 = veh.Armor, hp0 = veh.Health; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 1);
            R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GOF101.friendlyVehicle.naturalPlay.counters", "code=" + code + " " + Counters());
            R.Ok(veh.Attack == a0 && veh.RangedAttack == r0 && veh.Armor == arm0 && veh.Health == hp0 && TempCount(veh) == 0 && veh.Has("stomp") && veh.KwValue("stomp") == 1 && RecOkT(veh, "stomp", 1, 0) && RecCountT(veh, "stomp", 0) == 1 && veh.TraitEffects.Count == 1, "edge.GOF101.friendlyVehicle.noInfantryRestriction.gainsPermanentStomp.attackUnchanged", Rich(veh));
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && veh.Attack == a0 && veh.KwValue("stomp") == 1 && RecCountT(veh, "stomp", 0) == 1 && TempCount(veh) == 0, "edge.GOF101.friendlyVehicle.endTurn.permanentStompSurvives", Rich(veh));
        }
        // 运行时已带 stomp 关键字（非卡面静态、无记录）：原版读当前 activeEffects ⇒ 算「已有」→ 本回合+2 攻、不再挂第二条 stomp；回合末攻击回滚、stomp 仍在。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 318); var t = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_G101_TEMPSTOMP", 2, 4, 1, KwInfantry)); if (t == null) { R.Ok(false, "edge.GOF101.runtimeKeywordStomp.setup", "null"); return; }
            t.AddKeyword("stomp", 1); int a0 = t.Attack, r0 = t.RangedAttack;
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF101"), 0);
            R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && t.Attack == a0 + 2 && t.RangedAttack == r0 && t.KwValue("stomp") == 1 && t.TraitEffects.Count == 0 && TempCount(t) == 1 && HasTemp(t, false, "attack", 2, 0, false, false), "edge.GOF101.runtimeKeywordStomp.countsAsAlreadyHas.timedAttack2.noNewRecord", "code=" + code + " " + Counters() + " " + Rich(t));
            EndAndPump(ctx);
            R.Ok(t.Attack == a0 && t.Has("stomp") && t.KwValue("stomp") == 1 && t.TraitEffects.Count == 0 && TempCount(t) == 0, "edge.GOF101.runtimeKeywordStomp.endTurn.attackBack.stompKept", Rich(t));
        }
        // 己方督军已有 stomp：直接入口走 row0（+2 攻限时）不给新记录；回合末攻击回滚、stomp 仍在。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 319); var h = ctx.Players[0].Warlord; if (h == null) { R.Ok(false, "edge.GOF101.heroStomp.setup", "null"); return; }
            h.AddKeyword("stomp", 1); int a0 = h.Attack, r0 = h.RangedAttack, arm0 = h.Armor, hp0 = h.Health; int ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF101"), h, out fired);
            R.Ok(claimed && fired == 1 && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GOF101.heroWithStomp.direct.claimedFired1.counters", "claimed=" + claimed + " fired=" + fired + " " + Counters());
            R.Ok(h.Attack == a0 + 2 && h.RangedAttack == r0 && h.Armor == arm0 && h.Health == hp0 && h.KwValue("stomp") == 1 && h.TraitEffects.Count == 0 && TempCount(h) == 1 && HasTemp(h, false, "attack", 2, 0, false, false), "edge.GOF101.heroWithStomp.row0Timed+2.noNewRecord.tempAttack2", Rich(h));
            EndAndPump(ctx);
            R.Ok(h.Attack == a0 && h.KwValue("stomp") == 1 && h.TraitEffects.Count == 0 && TempCount(h) == 0, "edge.GOF101.heroWithStomp.endTurn.attackRolledBack.stompStill", Rich(h));
        }
    }

    static void Tau74ZeroCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, Func<BattleContext, UnitState> setup)
    {
        ResetMine();
        var ctx = Ctx(pool, seed); var u = setup(ctx);
        if (u == null) { R.Ok(false, "edge.TAU74." + name + ".setup", "null"); return; }
        string f0 = Rich(u); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), u, out fired);
        R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(u) == f0 && ctx.RandomNumbersIndex == ri0 && TempCount(u) == 0, "edge.TAU74." + name + ".claimedZeroAppliedDeclined1.stateUnchanged", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(u));
        int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·TAU74·tactic"); string LS = LogAt(ctx, iS);
        R.Ok(iS >= 0 && LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LS.IndexOf("declined=1", StringComparison.Ordinal) >= 0, "edge.TAU74." + name + ".summary.buffHits0Declined1", LS);
    }

    static void EdgeTau74OtherTargets(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 己方督军直接入口 chosen：row0 ta30 不筛 → 本回合近战+3；row1 ta90 friendly minions kw5 不含督军 → 无 Flank。回合末攻击回滚、无记录无残留。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 321); var h = ctx.Players[0].Warlord; if (h == null) { R.Ok(false, "edge.TAU74.hero.setup", "null"); return; }
            int a0 = h.Attack, r0 = h.RangedAttack, arm0 = h.Armor, hp0 = h.Health; int ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), h, out fired);
            R.Ok(claimed && fired == 1 && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.TAU74.heroChosen.direct.claimedFired1(row0Only).counters", "claimed=" + claimed + " fired=" + fired + " " + Counters());
            R.Ok(h.Attack == a0 + 3 && h.RangedAttack == r0 && h.Armor == arm0 && h.Health == hp0 && !h.Has("flank") && h.KwValue("flank") == 0 && h.TraitEffects.Count == 0 && TempCount(h) == 1 && HasTemp(h, false, "attack", 3, 0, false, false), "edge.TAU74.heroChosen.row0TimedAttack3.noFlank.minionsOnlyRow1", Rich(h));
            EndAndPump(ctx);
            R.Ok(h.Attack == a0 && h.RangedAttack == r0 && h.Armor == arm0 && h.Health == hp0 && !h.Has("flank") && h.TraitEffects.Count == 0 && TempCount(h) == 0, "edge.TAU74.heroChosen.endTurn.attackBack.clean", Rich(h));
        }
        // 友方 Beast（非步兵）：自然出牌 target1 → 只 row0 +3，无 Flank/记录；EndTurn 回滚。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 322); var beast = PlaceReady(ctx, 0, 1, FakeUnit("B498_ED_T74_BEAST", 3, 5, 2, KwBeast)); if (beast == null) { R.Ok(false, "edge.TAU74.beast.setup", "null"); return; }
            int a0 = beast.Attack, r0 = beast.RangedAttack, arm0 = beast.Armor, hp0 = beast.Health; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU74"), 1);
            R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0 && beast.Attack == a0 + 3 && beast.RangedAttack == r0 && beast.Armor == arm0 && beast.Health == hp0, "edge.TAU74.beast.naturalPlay.row0Attack3Only.counters", "code=" + code + " " + Counters() + " " + Stat(beast));
            R.Ok(!beast.Has("flank") && beast.KwValue("flank") == 0 && beast.TraitEffects.Count == 0 && TempCount(beast) == 1 && HasTemp(beast, false, "attack", 3, 0, false, false), "edge.TAU74.beast.row1RejectsNonInfantry.noFlank.onlyTempAttack3", Rich(beast));
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && beast.Attack == a0 && beast.RangedAttack == r0 && !beast.Has("flank") && beast.TraitEffects.Count == 0 && TempCount(beast) == 0, "edge.TAU74.beast.endTurn.cleanBaseline", Rich(beast));
        }
        Tau74ZeroCase(R, pool, SeedBase + 323, "remnantInfantry", ctx => { var u = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_T74_REM", 2, 4, 1, KwInfantry)); u.IsRemnant = true; return u; });
        Tau74ZeroCase(R, pool, SeedBase + 324, "deadInfantry", ctx => { var u = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_T74_DEAD", 2, 4, 1, KwInfantry)); u.Health = 0; return u; });
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 325); var ally = PlaceReady(ctx, 0, 2, FakeUnit("B498_ED_T74_ALLY", 2, 4, 1, KwInfantry)); if (ally == null) { R.Ok(false, "edge.TAU74.null.setup", "null"); return; }
            string f0 = Rich(ally); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), null, out fired);
            R.Ok(claimed && fired == 0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && Rich(ally) == f0 && ctx.RandomNumbersIndex == ri0, "edge.TAU74.nullChosen.claimedDeclined1.allyNotAutoPicked", "claimed=" + claimed + " fired=" + fired + " " + Counters());
            int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·TAU74·tactic");
            R.Ok(iS >= 0 && LogAt(ctx, iS).IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LogAt(ctx, iS).IndexOf("declined=1", StringComparison.Ordinal) >= 0 && LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU74·step0") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU74·step1") >= 0, "edge.TAU74.nullChosen.logs.bothRowsEmpty.summary0", LogAt(ctx, iS));
        }
        // 敌方步兵 chosen 直接入口：row0 ta30 不筛仍施加限时近战+3（与 v6 AM50/GOF72 同一边界；自然 UI 只让选友方）；row1 ta90 friendlyUnits=1 拒 ⇒ 不给 Flank。EndTurn 回滚。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 326); var e = PlaceReady(ctx, 1, 0, FakeUnit("B498_ED_T74_ENEMY_INF", 2, 4, 1, KwInfantry)); if (e == null) { R.Ok(false, "edge.TAU74.enemyDirect.setup", "null"); return; }
            int a0 = e.Attack, r0 = e.RangedAttack; int ri0 = ctx.RandomNumbersIndex; int fired;
            bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "TAU74"), e, out fired);
            R.Ok(claimed && fired == 1 && Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0 && e.Attack == a0 + 3 && e.RangedAttack == r0 && TempCount(e) == 1 && HasTemp(e, false, "attack", 3, 0, false, false), "edge.TAU74.enemyInfantry.directEntry.ta30Row0AppliesTimedAttack3.owner0", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(e));
            R.Ok(!e.Has("flank") && e.KwValue("flank") == 0 && e.TraitEffects.Count == 0, "edge.TAU74.enemyInfantry.row1FriendlyGateRejects.noFlank", Rich(e));
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && e.Attack == a0 && e.RangedAttack == r0 && !e.Has("flank") && e.TraitEffects.Count == 0 && TempCount(e) == 0, "edge.TAU74.enemyInfantry.endTurn.attackRolledBack.clean", Rich(e));
        }
        // 真实 AM19 Attilan Rough Rider（Infantry，静态 flank1、无记录）：自然出牌 → Attack+3 且 Flank 永久叠 1 层（KwValue1→2、记录1条 traitValue1@t0W）；EndTurn 攻击回滚 Flank2+记录仍在。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 327); var am19 = PlaceReady(ctx, 0, 0, Get(pool, "AM19"));
            R.Ok(am19 != null && am19.Has("flank") && am19.KwValue("flank") == 1 && am19.TraitEffects.Count == 0 && am19.Card.KeywordId == KwInfantry, "edge.TAU74.realAM19.premiseStaticFlank1InfantryNoRecord", am19 == null ? "null" : Rich(am19));
            if (am19 == null) return;
            int a0 = am19.Attack, r0 = am19.RangedAttack, arm0 = am19.Armor, hp0 = am19.Health; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU74"), 0);
            R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.TAU74.realAM19.naturalPlay.counters.buffed2", "code=" + code + " " + Counters());
            R.Ok(am19.Attack == a0 + 3 && am19.RangedAttack == r0 && am19.Armor == arm0 && am19.Health == hp0 && am19.Has("flank") && am19.KwValue("flank") == 2 && RecOkT(am19, "flank", 1, 0) && RecCountT(am19, "flank", 0) == 1 && TempCount(am19) == 1 && HasTemp(am19, false, "attack", 3, 0, false, false), "edge.TAU74.realAM19.timedAttack3.plusPermanentFlankStack1to2.record1.tempOnlyAttack", Rich(am19));
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && am19.Attack == a0 && am19.RangedAttack == r0 && am19.Armor == arm0 && am19.Health == hp0 && am19.KwValue("flank") == 2 && RecOkT(am19, "flank", 1, 0) && RecCountT(am19, "flank", 0) == 1 && am19.TraitEffects.Count == 1 && TempCount(am19) == 0, "edge.TAU74.realAM19.endTurn.attackBack4.flankStays2WithRecord", Rich(am19));
            BeginAndPump(ctx); EndAndPump(ctx); BeginAndPump(ctx);
            R.Ok(ctx.Active == 0 && am19.Attack == a0 && am19.KwValue("flank") == 2 && RecCountT(am19, "flank", 0) == 1 && TempCount(am19) == 0, "edge.TAU74.realAM19.nextOwnTurn.flankStill2RecordStill", Rich(am19));
        }
    }

    static void EdgeSau44Special(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 运行时给己方督军加 destroyer 当前词：row0 +1 全体；row1 traitsFilter680 命中督军 → 督军再 +2 累计 +3（两条独立 TempBuff），普通部队只 +1。EndTurn 全回滚，destroyer 当前词不回滚（非本卡效果）。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 331); var h = ctx.Players[0].Warlord; var plain = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_S44_PLAIN", 2, 4, 1, KwInfantry)); if (h == null || plain == null) { R.Ok(false, "edge.SAU44.heroDestroyer.setup", "null"); return; }
            h.AddKeyword("destroyer", 1); int ha = h.Attack, hr0 = h.RangedAttack, pa = plain.Attack, pr0 = plain.RangedAttack; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "SAU44"), -1);
            R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 3 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.SAU44.heroRuntimeDestroyer.naturalPlay.buffed3(row0=hero+plain,row1=hero)", "code=" + code + " " + Counters());
            R.Ok(h.Attack == ha + 3 && h.RangedAttack == hr0 && h.Has("destroyer") && h.KwValue("destroyer") == 1 && TempCount(h) == 2 && HasTemp(h, false, "attack", 1, 0, false, false) && HasTemp(h, false, "attack", 2, 0, false, false) && h.TraitEffects.Count == 0, "edge.SAU44.heroRuntimeDestroyer.heroGets+1And+2.twoTempBuff.noRecords", Rich(h));
            R.Ok(plain.Attack == pa + 1 && plain.RangedAttack == pr0 && TempCount(plain) == 1 && HasTemp(plain, false, "attack", 1, 0, false, false) && plain.TraitEffects.Count == 0, "edge.SAU44.heroRuntimeDestroyer.plainInfantryOnly+1", Rich(plain));
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && h.Attack == ha && h.Has("destroyer") && h.KwValue("destroyer") == 1 && TempCount(h) == 0 && h.TraitEffects.Count == 0 && plain.Attack == pa && plain.RangedAttack == pr0 && TempCount(plain) == 0 && plain.TraitEffects.Count == 0, "edge.SAU44.heroRuntimeDestroyer.endTurn.attackRolledBack.externalKeywordStays.temp0", Rich(h) + " | " + Rich(plain));
        }
        // 友方 Destroyer 残骸（真实 SAU18 置 IsRemnant）：ta10 波3/Matches 的 includeRemnants=0 不入池 ⇒ 不得 +1/+2；其余普通部队与督军照常。buffed=(hero+normal)=2。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 332); var normal = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_S44_NORMAL", 2, 4, 1, KwInfantry)); var rem = PlaceReady(ctx, 0, 2, Get(pool, "SAU18")); if (normal == null || rem == null) { R.Ok(false, "edge.SAU44.remnantDestroyer.setup", "null"); return; }
            rem.IsRemnant = true; int na = normal.Attack, nr0 = normal.RangedAttack, ra = rem.Attack, rr0 = rem.RangedAttack, rhp = rem.Health; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "SAU44"), -1);
            R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.SAU44.remnantDestroyer.naturalPlay.buffed2(hero+normalOnly)", "code=" + code + " " + Counters());
            R.Ok(normal.Attack == na + 1 && normal.RangedAttack == nr0 && TempCount(normal) == 1 && HasTemp(normal, false, "attack", 1, 0, false, false), "edge.SAU44.remnantDestroyer.normalInfantryGetsAttack1Only", Rich(normal));
            R.Ok(rem.Attack == ra && rem.RangedAttack == rr0 && rem.Health == rhp && TempCount(rem) == 0 && rem.TraitEffects.Count == 0, "edge.SAU44.remnantDestroyer.remnantGetsNothing.noTemp.noRecord", "rem[" + Rich(rem) + "]");
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && normal.Attack == na && normal.RangedAttack == nr0 && TempCount(normal) == 0 && normal.TraitEffects.Count == 0, "edge.SAU44.remnantDestroyer.endTurn.normalRolledBack", Rich(normal));
        }
        // 已死 Destroyer（真实 SAU18 Health=0）：波3 ta10 只取 IsAlive 在场者 ⇒ 不入池，不施加；普通部队与督军照常。buffed=2。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 333); var normal = PlaceReady(ctx, 0, 0, FakeUnit("B498_ED_S44_NORMAL2", 2, 4, 1, KwInfantry)); var dead = PlaceReady(ctx, 0, 2, Get(pool, "SAU18")); if (normal == null || dead == null) { R.Ok(false, "edge.SAU44.deadDestroyer.setup", "null"); return; }
            dead.Health = 0; string fDead = Rich(dead); int na = normal.Attack, nr0 = normal.RangedAttack; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "SAU44"), -1);
            R.Ok(code == RuleCodes.OK && Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.SAU44.deadDestroyer.naturalPlay.buffed2(hero+normalOnly)", "code=" + code + " " + Counters());
            R.Ok(normal.Attack == na + 1 && normal.RangedAttack == nr0 && TempCount(normal) == 1 && HasTemp(normal, false, "attack", 1, 0, false, false) && Rich(dead) == fDead && TempCount(dead) == 0 && dead.Attack == 5, "edge.SAU44.deadDestroyer.deadNotBuffed.normalGets+1", "normal[" + Rich(normal) + "] dead[" + Rich(dead) + "]");
            EndAndPump(ctx);
            R.Ok(ctx.Active == 1 && normal.Attack == na && normal.RangedAttack == nr0 && TempCount(normal) == 0 && Rich(dead) == fDead, "edge.SAU44.deadDestroyer.endTurn.normalRolledBack.deadStill", Rich(normal) + " | " + Rich(dead));
        }
    }

    static bool HasW2(UnitState u, string key)
    {
        if (u == null || u.TraitEffects == null) return false;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.StructuredW2) return true; }
        return false;
    }
    static void SynapseAutoCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, string atomTag)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var normal = PlaceReady(ctx, 0, 0, FakeUnit("B498_SYN_" + name + "_NORMAL", 2, 4, 1, KwInfantry));
        var syn = PlaceReady(ctx, 0, 6, FakeUnit("B498_SYN_" + name + "_SYN", 2, 4, 1, KwInfantry));
        if (normal == null || syn == null) { R.Ok(false, "edge.synapse.auto." + name + ".setup", "null"); return; }
        syn.AddKeyword(KeywordTable.Synapse, 1);
        string fN = Rich(normal), fS = Rich(syn); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, id), null, out fired);
        R.Ok(!claimed && fired == 0 && ZeroCounts() && Rich(normal) == fN && Rich(syn) == fS && ctx.RandomNumbersIndex == ri0, "edge.synapse.auto." + name + ".wholeTableYields.zeroCountsZeroState(noEarlyTargetApplied).noRng", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " normal[" + Rich(normal) + "] syn[" + Rich(syn) + "]");
        string diag = "原子引擎[" + atomTag + "]·" + id + "：step0 目标表含突触（Synapse）单位 B498_SYN_" + name + "_SYN ⇒ 整卡不认领、让回旧复读路（零计数、零状态）";
        R.Ok(LogIdx(ctx, ev0, diag) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 1 && LogIdx(ctx, ev0, "·" + id + "·step0") < 0 && LogIdx(ctx, ev0, "·" + id + "·step1") < 0 && LogIdx(ctx, ev0, "·" + id + "·tactic") < 0, "edge.synapse.auto." + name + ".onlyYieldDiagnostic.noAtomStepOrSummary", "n=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
    }
    static void SynapseChosenCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, string atomTag, int keywordId)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var t = PlaceReady(ctx, 0, 2, FakeUnit("B498_SYN_" + name + "_TGT", 2, 4, 1, keywordId));
        if (t == null) { R.Ok(false, "edge.synapse.chosen." + name + ".setup", "null"); return; }
        t.AddKeyword(KeywordTable.Synapse, 1);
        string f0 = Rich(t); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count; int fired;
        bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, id), t, out fired);
        R.Ok(!claimed && fired == 0 && ZeroCounts() && Rich(t) == f0 && ctx.RandomNumbersIndex == ri0, "edge.synapse.chosen." + name + ".returnsFalse.zeroCountsZeroState.noRng", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Rich(t));
        string diag = "原子引擎[" + atomTag + "]·" + id + "：chosen 带突触（Synapse）⇒ 整卡不认领、让回旧复读路（零计数、零状态）";
        R.Ok(LogIdx(ctx, ev0, diag) >= 0 && CountLog(ctx, ev0, "原子引擎[") == 1 && LogIdx(ctx, ev0, "原子引擎[" + atomTag + "]·" + id + "·tactic") < 0 && LogIdx(ctx, ev0, "·" + id + "·step0") < 0 && LogIdx(ctx, ev0, "·" + id + "·step1") < 0, "edge.synapse.chosen." + name + ".onlyChosenYieldDiagnostic.noAtomStepOrSummary", "n=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
    }
    static void EdgeSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        SynapseAutoCase(R, pool, SeedBase + 341, "DA50", "DA50", "AddStats+AddTrait");
        SynapseAutoCase(R, pool, SeedBase + 342, "SAU44", "SAU44", "AddStats+AddStats");
        SynapseChosenCase(R, pool, SeedBase + 343, "TAU43", "TAU43", "AddTrait+AddStats", KwInfantry);
        SynapseChosenCase(R, pool, SeedBase + 344, "e01", E01, "AddStats+AddTrait", KwVehicle);
        SynapseChosenCase(R, pool, SeedBase + 345, "GOF101", "GOF101", "AddStats+AddTrait", KwInfantry);
        SynapseChosenCase(R, pool, SeedBase + 346, "TAU74", "TAU74", "AddStats+AddTrait", KwInfantry);
        // 自然手牌 DA50：普通友方在前、带 Synapse 的友方在后 → 原子引擎零计数零状态、仅 1 条让路诊断；旧正文链接管并按旧路近似结算（legacy 记录无 StructuredW2 标记）。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 347);
            var normal = PlaceReady(ctx, 0, 0, FakeUnit("B498_SYN_NAT_DA50_NORMALFIRST", 2, 4, 1, KwInfantry));
            var syn = PlaceReady(ctx, 0, 6, FakeUnit("B498_SYN_NAT_DA50_SYNLATER", 2, 4, 1, KwInfantry));
            if (normal == null || syn == null) { R.Ok(false, "edge.synapse.natural.DA50.setup", "null"); return; }
            syn.AddKeyword(KeywordTable.Synapse, 1); int a0 = normal.Attack, b0 = syn.Attack; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "DA50"), -1);
            R.Ok(code == RuleCodes.OK && ZeroCounts() && ctx.RandomNumbersIndex == ri0, "edge.synapse.natural.DA50.atomYieldsZeroCounts.noRng", "code=" + code + " " + Counters());
            R.Ok(LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·DA50：step0 目标表含突触（Synapse）单位 B498_SYN_NAT_DA50_SYNLATER ⇒ 整卡不认领") >= 0 && LogIdx(ctx, ev0, "给了 3 个目标") >= 0 && LogIdx(ctx, ev0, "Sacred Standard") >= 0, "edge.synapse.natural.DA50.legacyPathTakesOverAfterYield", Tail(ctx, ev0));
            R.Ok(LogIdx(ctx, ev0, "原子引擎[AddStats]·DA50·step0") < 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·DA50·step1") < 0 && LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·DA50·tactic") < 0 && CountLog(ctx, ev0, "原子引擎[") == 1, "edge.synapse.natural.DA50.noAtomStepOrSummary.onlyOneYieldDiagnostic", "atomLines=" + CountLog(ctx, ev0, "原子引擎["));
            R.Ok(normal.Attack > a0 && syn.Attack > b0 && normal.Has("blast") && syn.Has("blast") && !HasW2(normal, "blast") && !HasW2(syn, "blast"), "edge.synapse.natural.DA50.legacyAppliedOwnApproxBuff.notAtomStructuredW2", "normal[" + Rich(normal) + "] syn[" + Rich(syn) + "]");
        }
        ResetMine();
    }

    // ==================================================================================================
    //  NEG
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 901);
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B498_NEG_TGT", 3, 5, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 6, FakeUnit("B498_NEG_VEH", 3, 6, 2, KwVehicle));
        var foe = PlaceReady(ctx, 1, 1, FakeUnit("B498_NEG_FOE", 2, 4, 1, KwInfantry));
        if (chosen == null || veh == null || foe == null) { R.Ok(false, "neg.direct.setup", "null"); return; }
        string sig = Rich(chosen) + " || " + Rich(veh) + " || " + Rich(foe); int ri0 = ctx.RandomNumbersIndex;
        // (a) v7 六张战术都是正文路（Keyword=null）：走关键词队列体入口一律 false 零计数零状态。
        for (int k = 0; k < ExpectedIds.Length; k++)
        {
            string id = ExpectedIds[k]; var card = Get(pool, id);
            var fakeCarrier = new UnitState(ctx.NewInstance(card), false) { Exhausted = false }; fakeCarrier.SetOwnerSeat(0);
            int firedK; bool claimedK = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, "regiment", chosen, out firedK);
            int firedK2; bool claimedK2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, "ecstasy", veh, out firedK2);
            R.Ok(card != null && !claimedK && !claimedK2 && firedK == 0 && firedK2 == 0 && ZeroCounts() && (Rich(chosen) + " || " + Rich(veh) + " || " + Rich(foe)) == sig && ctx.RandomNumbersIndex == ri0, "neg.keywordEntry.v7TacticNotClaimed." + id, "claimed=" + claimedK + "/" + claimedK2 + " fired=" + firedK + "/" + firedK2 + " " + Counters());
        }
        // (b) 反向：关键词/部队路计划及未收编部队走战术入口一律 false 零计数零状态。
        string[] units = { "AM25", "EC7", "SOR27", "GSC69", "EC19", "AM29" };
        for (int i = 0; i < units.Length; i++)
        {
            int firedT; bool claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, units[i]), chosen, out firedT);
            R.Ok(Get(pool, units[i]) != null && !claimedT && firedT == 0 && ZeroCounts() && (Rich(chosen) + " || " + Rich(veh) + " || " + Rich(foe)) == sig && ctx.RandomNumbersIndex == ri0, "neg.tacticEntry.rejectsNonTacticUnit." + units[i], "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (c) 邻形/限时邻形/其它 owner 的卡：v7 不认领（全部经 probe 预核 atom 未收编）。
        // 会话509：ASH39 现由 v23 正当认领，本 v7 直调负例换仍未收编邻卡 BL50（原名单无 BL50；其它项不变）。
        // 会话514 最小原位适配：GOF99 现由 damage2b 新帧 trigger0_tactic_atom_mix 正当认领并真结算（kinds=TacticDamageBulk.Damage/LineA.RemoveTrait），不再属"未收编邻卡"；原位换仍未收编的真卡 SOR31（会话513 起作 B503/B505 负向邻例实测零计数零状态），邻表条数/断言行数不变。
        // 会话515 最小原位适配：GOF36(Scrag ’Em) 现由 buffothers3 新帧 trigger0_tactic_buffothers3_bulk 正当整卡认领并真结算（kinds=BuffOthers3.AddTrait/BuffOthers3.AddTrait；正例见 B566），移出本 v 系列直调负向邻表（原在列会真结算并级联污染后续邻例）；原位换仍未收编真卡 SAU58（B513 负例实测未认领、零计数零状态），邻表条数/断言行数不变。
        string[] neighbors = { "GOF100", "BL39", "BL40", "SW43", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "BL50", "GOF85", "ASH63", "SOR31", "SAU58", "GOF43",
            "GOF52", "SW56", "GSC45", "GOF4", "TAU42", "GOF60", "DA24", "AM67", "UM72" };
        for (int i = 0; i < neighbors.Length; i++)
        {
            var c = Get(pool, neighbors[i]);
            int firedT = 0; bool claimedT = false;
            if (c != null) claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, c, chosen, out firedT);
            var s7 = c == null ? null : RuleCore.StructuredAtomBuffOnlyTimedSnapshotForTest(c);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && (Rich(chosen) + " || " + Rich(veh) + " || " + Rich(foe)) == sig && ctx.RandomNumbersIndex == ri0 && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(c) && (s7 == null || s7.Length == 0), "neg.tacticEntry.v7NotOursNeighbor." + neighbors[i], c == null ? "missing" : "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (d) 旧 v6 代表 AM45 仍归 v6（本 lane 不抢）：直接入口真施加 近战+2 远程+2 + concussive(930)；快照 lane 仍 tactic_body_buffonly、StepExpiry 恒 0。
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 902);
        var t2 = PlaceReady(ctx2, 0, 2, FakeUnit("B498_NEG_AM45", 3, 4, 1, KwInfantry)); var am45 = Get(pool, "AM45");
        if (t2 == null || am45 == null) { R.Ok(false, "neg.oldLane.AM45.setup", "null"); return; }
        int firedO; bool claimedO = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx2, 0, am45, t2, out firedO);
        var so = RuleCore.StructuredAtomBuffOnlySnapshotForTest(am45);
        R.Ok(claimedO && firedO == 2 && t2.Attack == 5 && t2.RangedAttack == 3 && t2.Has("concussive") && t2.KwValue("concussive") == 1 && TempCount(t2) == 0 && Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(am45) && RuleCore.StructuredAtomSnapshotForTest(am45).Length == 0 && so.Length == 1 && so[0].Lane == LaneV6 && so[0].StepExpiry != null && so[0].StepExpiry.Length == 2 && so[0].StepExpiry[0] == 0 && so[0].StepExpiry[1] == 0, "neg.oldLane.v6AM45Unchanged.behaviourCountersSnapshotLaneV6Expiry0", "claimed=" + claimedO + " fired=" + firedO + " " + Stat(t2) + " " + Counters() + " lane=" + (so.Length == 1 ? so[0].Lane : "none"));
        // (e) 旧 v4 代表 TL44 仍归 v4：直接入口 护甲+2 / 生命+1，计数口径同旧；通用快照 lane 仍 tactic_body_buffothers、StepExpiry 0。
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 903);
        var t3 = PlaceReady(ctx3, 0, 2, FakeUnit("B498_NEG_TL44", 3, 4, 1, KwInfantry)); var tl44 = Get(pool, "TL44");
        if (t3 == null || tl44 == null) { R.Ok(false, "neg.oldLane.TL44.setup", "null"); return; }
        int fired4; bool claimed4 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx3, 0, tl44, t3, out fired4);
        var so4 = RuleCore.StructuredAtomSnapshotForTest(tl44);
        R.Ok(claimed4 && fired4 == 2 && t3.Armor == 2 && t3.Health == 5 && t3.MaxHealth == 5 && Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && !RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(tl44) && so4.Length == 1 && so4[0].Lane == "tactic_body_buffothers" && so4[0].StepExpiry != null && so4[0].StepExpiry[0] == 0 && so4[0].StepExpiry[1] == 0, "neg.oldLane.v4TL44Unchanged.behaviourCountersSnapshotLaneV4Expiry0", "claimed=" + claimed4 + " fired=" + fired4 + " " + Stat(t3) + " " + Counters() + " lane=" + (so4.Length == 1 ? so4[0].Lane : "none"));
        ResetMine();
    }

    delegate void RuntimeMutation(CardDef card);
    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int lg) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Lg == lg) return bs[i]; return null; }
    static CardDef.CountSetSpec CritOf(CardDef c, int lg) { return c.AbilityTargetCriteriaAt(0, lg); }
    static UnitState DriftChosen(string id, UnitState inf, UnitState veh, UnitState stomp) { return id == "DA50" || id == "SAU44" ? null : id == "GOF101" ? stomp : id == E01 ? veh : inf; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMutation mutate, RuntimeMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var hero0 = ctx.Players[0].Warlord;
        var inf = PlaceReady(ctx, 0, 0, FakeUnit("B498_RD_INF", 2, 4, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B498_RD_VEH", 3, 6, 2, KwVehicle));
        var stomp = PlaceReady(ctx, 0, 2, Get(pool, "GOF79"));
        var des = PlaceReady(ctx, 0, 3, Get(pool, "SAU18"));
        var foe = PlaceReady(ctx, 1, 0, FakeUnit("B498_RD_FOE", 2, 4, 1, KwInfantry));
        var card = Get(pool, id);
        if (hero0 == null || inf == null || veh == null || stomp == null || des == null || foe == null || card == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "null"); return; }
        var chosen = DriftChosen(id, inf, veh, stomp);
        string before = Rich(hero0) + " || " + Rich(inf) + " || " + Rich(veh) + " || " + Rich(stomp) + " || " + Rich(des) + " || " + Rich(foe); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate(card);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired); why = Counters(); }
        finally { restore(card); }
        string after = Rich(hero0) + " || " + Rich(inf) + " || " + Rich(veh) + " || " + Rich(stomp) + " || " + Rich(des) + " || " + Rich(foe);
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.runtimeDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + after);
        R.Ok(RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(card) && Drift == 1 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 1000;
        // DA50
        RuntimeDriftCase(R, pool, s++, "DA50_triggerRow0Ca30to10", "DA50", c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].Ca = 10; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].Ca = 30; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow0Melee1to2", "DA50", c => { BuffOf(c, 0).MeleeAttackChange = 2; }, c => { BuffOf(c, 0).MeleeAttackChange = 1; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow0UntilEndOfTurn1to0", "DA50", c => { BuffOf(c, 0).UntilEndOfTurn = 0; }, c => { BuffOf(c, 0).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow0UntilPlayerTurnStart0to1", "DA50", c => { BuffOf(c, 0).UntilPlayerTurnStart = 1; }, c => { BuffOf(c, 0).UntilPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow0UntilNextAttack0to1", "DA50", c => { BuffOf(c, 0).UntilNextAttack = 1; }, c => { BuffOf(c, 0).UntilNextAttack = 0; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow1Trait350to460", "DA50", c => { BuffOf(c, 1).Trait = 460; }, c => { BuffOf(c, 1).Trait = 350; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow1TraitValue1to2", "DA50", c => { BuffOf(c, 1).TraitValue = 2; }, c => { BuffOf(c, 1).TraitValue = 1; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow1UntilEndOfTurn1to0", "DA50", c => { BuffOf(c, 1).UntilEndOfTurn = 0; }, c => { BuffOf(c, 1).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "DA50_buffRow1UntilEnemyTurnStart0to1", "DA50", c => { BuffOf(c, 1).UntilEnemyTurnStart = 1; }, c => { BuffOf(c, 1).UntilEnemyTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "DA50_criteriaRow0IncludeHero1to0", "DA50", c => { CritOf(c, 0).IncludeHero = 0; }, c => { CritOf(c, 0).IncludeHero = 1; });
        RuntimeDriftCase(R, pool, s++, "DA50_criteriaRow1IncludeMinions1to0", "DA50", c => { CritOf(c, 1).IncludeMinions = 0; }, c => { CritOf(c, 1).IncludeMinions = 1; });
        RuntimeDriftCase(R, pool, s++, "DA50_criteriaRow1TraitsFilter0to680", "DA50", c => { CritOf(c, 1).TraitsFilter = 680; }, c => { CritOf(c, 1).TraitsFilter = 0; });
        RuntimeDriftCase(R, pool, s++, "DA50_damageRow0Min0to1", "DA50", c => { var d = c.AbilityDamageAt(0, 0); d.Min = 1; }, c => { var d = c.AbilityDamageAt(0, 0); d.Min = 0; });
        RuntimeDriftCase(R, pool, s++, "DA50_healInjection", "DA50", c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); }, c => { c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); });
        // GOF101
        RuntimeDriftCase(R, pool, s++, "GOF101_triggerRow1Ca30to10", "GOF101", c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 10; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 30; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow0Melee2to3", "GOF101", c => { BuffOf(c, 0).MeleeAttackChange = 3; }, c => { BuffOf(c, 0).MeleeAttackChange = 2; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow0UntilEndOfTurn1to0", "GOF101", c => { BuffOf(c, 0).UntilEndOfTurn = 0; }, c => { BuffOf(c, 0).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow0UntilNextAttack0to1", "GOF101", c => { BuffOf(c, 0).UntilNextAttack = 1; }, c => { BuffOf(c, 0).UntilNextAttack = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow0UntilEnemyTurnStart0to1", "GOF101", c => { BuffOf(c, 0).UntilEnemyTurnStart = 1; }, c => { BuffOf(c, 0).UntilEnemyTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow1Trait1240to980", "GOF101", c => { BuffOf(c, 1).Trait = 980; }, c => { BuffOf(c, 1).Trait = 1240; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow1TraitValue0to1", "GOF101", c => { BuffOf(c, 1).TraitValue = 1; }, c => { BuffOf(c, 1).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow1UntilEndOfTurn0to1", "GOF101", c => { BuffOf(c, 1).UntilEndOfTurn = 1; }, c => { BuffOf(c, 1).UntilEndOfTurn = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF101_buffRow1UntilPlayerTurnStart0to1", "GOF101", c => { BuffOf(c, 1).UntilPlayerTurnStart = 1; }, c => { BuffOf(c, 1).UntilPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF101_criteriaRow0ExcludeTrait0to1", "GOF101", c => { CritOf(c, 0).ExcludeTrait = 1; }, c => { CritOf(c, 0).ExcludeTrait = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF101_criteriaRow1ExcludeTrait1to0", "GOF101", c => { CritOf(c, 1).ExcludeTrait = 0; }, c => { CritOf(c, 1).ExcludeTrait = 1; });
        RuntimeDriftCase(R, pool, s++, "GOF101_criteriaRow0IncludeHero1to0", "GOF101", c => { CritOf(c, 0).IncludeHero = 0; }, c => { CritOf(c, 0).IncludeHero = 1; });
        RuntimeDriftCase(R, pool, s++, "GOF101_criteriaRow1KeywordFilter0to5", "GOF101", c => { CritOf(c, 1).KeywordFilter = 5; }, c => { CritOf(c, 1).KeywordFilter = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF101_damageRow1Min0to1", "GOF101", c => { var d = c.AbilityDamageAt(0, 1); d.Min = 1; }, c => { var d = c.AbilityDamageAt(0, 1); d.Min = 0; });
        // SAU44
        RuntimeDriftCase(R, pool, s++, "SAU44_triggerRow1Lg1to0", "SAU44", c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Lg = 0; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Lg = 1; });
        RuntimeDriftCase(R, pool, s++, "SAU44_buffRow0Melee1to2", "SAU44", c => { BuffOf(c, 0).MeleeAttackChange = 2; }, c => { BuffOf(c, 0).MeleeAttackChange = 1; });
        RuntimeDriftCase(R, pool, s++, "SAU44_buffRow0UntilEndOfTurn1to0", "SAU44", c => { BuffOf(c, 0).UntilEndOfTurn = 0; }, c => { BuffOf(c, 0).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "SAU44_buffRow0ArmourChange0to1", "SAU44", c => { BuffOf(c, 0).ArmourChange = 1; }, c => { BuffOf(c, 0).ArmourChange = 0; });
        RuntimeDriftCase(R, pool, s++, "SAU44_buffRow1Melee2to3", "SAU44", c => { BuffOf(c, 1).MeleeAttackChange = 3; }, c => { BuffOf(c, 1).MeleeAttackChange = 2; });
        RuntimeDriftCase(R, pool, s++, "SAU44_buffRow1UntilEndOfTurn1to0", "SAU44", c => { BuffOf(c, 1).UntilEndOfTurn = 0; }, c => { BuffOf(c, 1).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "SAU44_buffRow1UntilPlayerTurnStart0to1", "SAU44", c => { BuffOf(c, 1).UntilPlayerTurnStart = 1; }, c => { BuffOf(c, 1).UntilPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "SAU44_criteriaRow0IncludeHero1to0", "SAU44", c => { CritOf(c, 0).IncludeHero = 0; }, c => { CritOf(c, 0).IncludeHero = 1; });
        RuntimeDriftCase(R, pool, s++, "SAU44_criteriaRow0IncludeMinions1to0", "SAU44", c => { CritOf(c, 0).IncludeMinions = 0; }, c => { CritOf(c, 0).IncludeMinions = 1; });
        RuntimeDriftCase(R, pool, s++, "SAU44_criteriaRow1TraitsFilter680to0", "SAU44", c => { CritOf(c, 1).TraitsFilter = 0; }, c => { CritOf(c, 1).TraitsFilter = 680; });
        RuntimeDriftCase(R, pool, s++, "SAU44_criteriaRow1ExcludeTrait0to1", "SAU44", c => { CritOf(c, 1).ExcludeTrait = 1; }, c => { CritOf(c, 1).ExcludeTrait = 0; });
        RuntimeDriftCase(R, pool, s++, "SAU44_criteriaRow1TargetsAffected10to90", "SAU44", c => { CritOf(c, 1).TargetsAffected = 90; }, c => { CritOf(c, 1).TargetsAffected = 10; });
        RuntimeDriftCase(R, pool, s++, "SAU44_damageRow0Type0to3", "SAU44", c => { var d = c.AbilityDamageAt(0, 0); d.Type = 3; }, c => { var d = c.AbilityDamageAt(0, 0); d.Type = 0; });
        // TAU43
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow0Trait980to981", "TAU43", c => { BuffOf(c, 0).Trait = 981; }, c => { BuffOf(c, 0).Trait = 980; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow0TraitValue0to1", "TAU43", c => { BuffOf(c, 0).TraitValue = 1; }, c => { BuffOf(c, 0).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow0UntilPlayerTurnStart1to0", "TAU43", c => { BuffOf(c, 0).UntilPlayerTurnStart = 0; }, c => { BuffOf(c, 0).UntilPlayerTurnStart = 1; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow0UntilEndOfTurn0to1", "TAU43", c => { BuffOf(c, 0).UntilEndOfTurn = 1; }, c => { BuffOf(c, 0).UntilEndOfTurn = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow0UntilEnemyTurnStart0to1", "TAU43", c => { BuffOf(c, 0).UntilEnemyTurnStart = 1; }, c => { BuffOf(c, 0).UntilEnemyTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow1ArmourChange3to2", "TAU43", c => { BuffOf(c, 1).ArmourChange = 2; }, c => { BuffOf(c, 1).ArmourChange = 3; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow1UntilPlayerTurnStart1to0", "TAU43", c => { BuffOf(c, 1).UntilPlayerTurnStart = 0; }, c => { BuffOf(c, 1).UntilPlayerTurnStart = 1; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow1UntilNextAttack0to1", "TAU43", c => { BuffOf(c, 1).UntilNextAttack = 1; }, c => { BuffOf(c, 1).UntilNextAttack = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_criteriaRow0FriendlyUnits0to1", "TAU43", c => { CritOf(c, 0).FriendlyUnits = 1; }, c => { CritOf(c, 0).FriendlyUnits = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_criteriaRow1IncludeMinions0to1", "TAU43", c => { CritOf(c, 1).IncludeMinions = 1; }, c => { CritOf(c, 1).IncludeMinions = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow1Extrinsic0to1", "TAU43", c => { BuffOf(c, 1).Extrinsic = 1; }, c => { BuffOf(c, 1).Extrinsic = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_buffRow1PermanentBuff0to1", "TAU43", c => { BuffOf(c, 1).PermanentBuff = 1; }, c => { BuffOf(c, 1).PermanentBuff = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU43_manaInjection", "TAU43", c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1 } }); }, c => { c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); });
        // TAU74
        RuntimeDriftCase(R, pool, s++, "TAU74_buffRow0Melee3to4", "TAU74", c => { BuffOf(c, 0).MeleeAttackChange = 4; }, c => { BuffOf(c, 0).MeleeAttackChange = 3; });
        RuntimeDriftCase(R, pool, s++, "TAU74_buffRow0UntilEndOfTurn1to0", "TAU74", c => { BuffOf(c, 0).UntilEndOfTurn = 0; }, c => { BuffOf(c, 0).UntilEndOfTurn = 1; });
        RuntimeDriftCase(R, pool, s++, "TAU74_buffRow0UntilFollowingPlayerTurnStart0to1", "TAU74", c => { BuffOf(c, 0).UntilFollowingPlayerTurnStart = 1; }, c => { BuffOf(c, 0).UntilFollowingPlayerTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU74_buffRow0RangeChange0to1", "TAU74", c => { BuffOf(c, 0).RangeAttackChange = 1; }, c => { BuffOf(c, 0).RangeAttackChange = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU74_buffRow1Trait460to980", "TAU74", c => { BuffOf(c, 1).Trait = 980; }, c => { BuffOf(c, 1).Trait = 460; });
        RuntimeDriftCase(R, pool, s++, "TAU74_buffRow1TraitValue0to1", "TAU74", c => { BuffOf(c, 1).TraitValue = 1; }, c => { BuffOf(c, 1).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU74_buffRow1UntilEndOfTurn0to1", "TAU74", c => { BuffOf(c, 1).UntilEndOfTurn = 1; }, c => { BuffOf(c, 1).UntilEndOfTurn = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU74_criteriaRow1KeywordFilter5to10", "TAU74", c => { CritOf(c, 1).KeywordFilter = 10; }, c => { CritOf(c, 1).KeywordFilter = 5; });
        RuntimeDriftCase(R, pool, s++, "TAU74_criteriaRow1IncludeHero0to1", "TAU74", c => { CritOf(c, 1).IncludeHero = 1; }, c => { CritOf(c, 1).IncludeHero = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU74_criteriaRow1IncludeRemnants0to1", "TAU74", c => { CritOf(c, 1).IncludeRemnants = 1; }, c => { CritOf(c, 1).IncludeRemnants = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU74_criteriaRow0TargetsAffected30to90", "TAU74", c => { CritOf(c, 0).TargetsAffected = 90; }, c => { CritOf(c, 0).TargetsAffected = 30; });
        RuntimeDriftCase(R, pool, s++, "TAU74_triggerRow0TriggerValue0to1", "TAU74", c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].TriggerValue = 1; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].TriggerValue = 0; });
        // e01
        RuntimeDriftCase(R, pool, s++, "e01_buffRow0Melee3to4", E01, c => { BuffOf(c, 0).MeleeAttackChange = 4; }, c => { BuffOf(c, 0).MeleeAttackChange = 3; });
        RuntimeDriftCase(R, pool, s++, "e01_buffRow0Range3to2", E01, c => { BuffOf(c, 0).RangeAttackChange = 2; }, c => { BuffOf(c, 0).RangeAttackChange = 3; });
        RuntimeDriftCase(R, pool, s++, "e01_buffRow0UntilPlayerTurnStart1to0", E01, c => { BuffOf(c, 0).UntilPlayerTurnStart = 0; }, c => { BuffOf(c, 0).UntilPlayerTurnStart = 1; });
        RuntimeDriftCase(R, pool, s++, "e01_buffRow0UntilEndOfTurn0to1", E01, c => { BuffOf(c, 0).UntilEndOfTurn = 1; }, c => { BuffOf(c, 0).UntilEndOfTurn = 0; });
        RuntimeDriftCase(R, pool, s++, "e01_buffRow1Trait310to980", E01, c => { BuffOf(c, 1).Trait = 980; }, c => { BuffOf(c, 1).Trait = 310; });
        RuntimeDriftCase(R, pool, s++, "e01_buffRow1TraitValue0to1", E01, c => { BuffOf(c, 1).TraitValue = 1; }, c => { BuffOf(c, 1).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "e01_buffRow1UntilPlayerTurnStart1to0", E01, c => { BuffOf(c, 1).UntilPlayerTurnStart = 0; }, c => { BuffOf(c, 1).UntilPlayerTurnStart = 1; });
        RuntimeDriftCase(R, pool, s++, "e01_buffRow1UntilEnemyTurnStart0to1", E01, c => { BuffOf(c, 1).UntilEnemyTurnStart = 1; }, c => { BuffOf(c, 1).UntilEnemyTurnStart = 0; });
        RuntimeDriftCase(R, pool, s++, "e01_criteriaRow0FriendlyUnits0to1", E01, c => { CritOf(c, 0).FriendlyUnits = 1; }, c => { CritOf(c, 0).FriendlyUnits = 0; });
        RuntimeDriftCase(R, pool, s++, "e01_criteriaRow0TraitsFilter0to680", E01, c => { CritOf(c, 0).TraitsFilter = 680; }, c => { CritOf(c, 0).TraitsFilter = 0; });
        RuntimeDriftCase(R, pool, s++, "e01_triggerRow1Ca30to10", E01, c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 10; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 30; });
        RuntimeDriftCase(R, pool, s++, "e01_damageRow1Min0to2", E01, c => { var d = c.AbilityDamageAt(0, 1); d.Min = 2; }, c => { var d = c.AbilityDamageAt(0, 1); d.Min = 0; });
        ResetMine();
    }

    delegate void TruthMutation(CardAbilitiesTruth.CardDto tc);
    static CardAbilitiesTruth.LogicDto TL(CardAbilitiesTruth.CardDto tc, int i) { return tc.abilities[0].logic[i]; }

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMutation mutate, TruthMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var hero0 = ctx.Players[0].Warlord;
        var inf = PlaceReady(ctx, 0, 0, FakeUnit("B498_TD_INF", 2, 4, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B498_TD_VEH", 3, 6, 2, KwVehicle));
        var stomp = PlaceReady(ctx, 0, 2, Get(pool, "GOF79"));
        var des = PlaceReady(ctx, 0, 3, Get(pool, "SAU18"));
        var foe = PlaceReady(ctx, 1, 0, FakeUnit("B498_TD_FOE", 2, 4, 1, KwInfantry));
        var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (hero0 == null || inf == null || veh == null || stomp == null || des == null || foe == null || card == null || tc == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null"); return; }
        var chosen = DriftChosen(id, inf, veh, stomp);
        string before = Rich(hero0) + " || " + Rich(inf) + " || " + Rich(veh) + " || " + Rich(stomp) + " || " + Rich(des) + " || " + Rich(foe); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired); why = Counters(); }
        finally { restore(tc); }
        string after = Rich(hero0) + " || " + Rich(inf) + " || " + Rich(veh) + " || " + Rich(stomp) + " || " + Rich(des) + " || " + Rich(foe);
        R.Ok(!claimed && fired == 0 && ZeroCounts() && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.truthDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + after);
        R.Ok(RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(card) && ZeroCounts() && after == before, "neg.truthDrift." + name + ".restoredOwnsAgain", Counters());
    }

    /// <summary>会话508 最小原位适配（ta90 适配器合入后）：TAU74 row0(ca30 bt1 EOT melee+3 ta30) fm 0→1 后旧 v7 TimedBuffOnly 仍拒（旧计数零增），
    /// 回落链由 v23 通用原子组合器正当接手整卡：fm=1 ⇒ 有效倍率×1，row0 仍只本回合近战+3（TempBuff attack3 EOT）；row1 ta90 friendly minions keyword5 AddTrait flank460 永久仅命中友方步兵部队（inf），其它单位不动。
    /// 随后 EndTurn：限时攻击回滚到 base2、Temp0，永久 flank 记录仍在；旧 v7 计数零增、v23 计数冻结；还原 truth 后旧 v7 重新拥有且 v23 不再认领。</summary>
    static void TruthFallbackToV23Case(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMutation mutate, TruthMutation restore)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest(); ResetMine();
        var ctx = Ctx(pool, seed);
        var hero0 = ctx.Players[0].Warlord;
        var inf = PlaceReady(ctx, 0, 0, FakeUnit("B498_TD_INF", 2, 4, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B498_TD_VEH", 3, 6, 2, KwVehicle));
        var stomp = PlaceReady(ctx, 0, 2, Get(pool, "GOF79"));
        var des = PlaceReady(ctx, 0, 3, Get(pool, "SAU18"));
        var foe = PlaceReady(ctx, 1, 0, FakeUnit("B498_TD_FOE", 2, 4, 1, KwInfantry));
        var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (hero0 == null || inf == null || veh == null || stomp == null || des == null || foe == null || card == null || tc == null)
        {
            R.Ok(false, "fallback.truthDrift." + name + ".setup", "null");
            R.Ok(false, "fallback.truthDrift." + name + ".restoredOldV7OwnsAgain", "setup-null");
            RuleCore.ResetStructuredAtomRowComposerForTest(); return;
        }
        var chosen = DriftChosen(id, inf, veh, stomp);
        string bHero = Rich(hero0), bInf = Rich(inf), bVeh = Rich(veh), bStomp = Rich(stomp), bDes = Rich(des), bFoe = Rich(foe);
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed = false; int fired = -1; string why = "";
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired); why = Counters(); }
        finally { restore(tc); }
        int v23Runs = RuleCore.StructuredAtomRowComposerRunsForTest, v23Steps = RuleCore.StructuredAtomRowComposerStepsForTest, v23Hits = RuleCore.StructuredAtomRowComposerHitsForTest, v23Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, v23Drift = RuleCore.StructuredAtomRowComposerDriftForTest;
        int v23Heals = RuleCore.StructuredAtomRowComposerHealsForTest, v23HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, v23Stat = RuleCore.StructuredAtomRowComposerStatHitsForTest, v23Trait = RuleCore.StructuredAtomRowComposerTraitHitsForTest;
        bool infOk = inf.Attack == 5 && inf.RangedAttack == 1 && inf.Armor == 0 && inf.Health == 4 && inf.MaxHealth == 4 && inf.IsAlive && inf.Has("flank") && inf.KwValue("flank") == 1 && RecOkT(inf, "flank", 1, 0) && RecCountT(inf, "flank", 0) == 1 && RecCountT(inf, "flank", 1) == 0 && RecCountT(inf, "flank", 2) == 0
            && inf.TraitEffects != null && inf.TraitEffects.Count == 1 && TempCount(inf) == 1 && HasTemp(inf, false, "attack", 3, 0, false, false);
        bool othersOk = Rich(hero0) == bHero && Rich(veh) == bVeh && Rich(stomp) == bStomp && Rich(des) == bDes && Rich(foe) == bFoe;
        bool v23Ok = v23Runs == 1 && v23Steps == 2 && v23Hits == 2 && v23Declined == 0 && v23Drift == 0 && v23Heals == 0 && v23HealActual == 0 && v23Stat == 1 && v23Trait == 1;
        int logs = CountLog(ctx, ev0, "原子引擎[RowComposer]");
        bool logOk = logs == 5 && CountLog(ctx, ev0, "原子引擎[RowComposer]·TAU74·tactic：") == 1 && CountLog(ctx, ev0, "v23 通用行序列组合结算完成 2 步") == 1 && CountLog(ctx, ev0, "fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=1 traitHits=1") == 1 && CountLog(ctx, ev0, "原子引擎[AddStats") == 0 && CountLog(ctx, ev0, "原子引擎[AddTrait") == 0;
        R.Ok(claimed && fired == 2 && ZeroCounts() && ctx.RandomNumbersIndex == ri0 && infOk && othersOk && v23Ok && logOk,
            "fallback.truthDrift." + name + ".oldV7Rejects.v23ComposerClaimsWholeCard.fm1Times1.row0TimedMelee3.tempAttack3.row1PermanentFlankInfantryOnly.runs1_steps2_hits2_stat1_trait1.oldCountersZero",
            "claimed=" + claimed + " fired=" + fired + " old[" + why + "] v23[runs=" + v23Runs + " steps=" + v23Steps + " hits=" + v23Hits + " declined=" + v23Declined + " drift=" + v23Drift + " heals=" + v23Heals + " healActual=" + v23HealActual + " statHits=" + v23Stat + " traitHits=" + v23Trait + "] logs=" + logs + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex + " inf=" + Rich(inf));
        EndAndPump(ctx);
        bool expiredOk = ctx.Active == 1 && inf.Attack == 2 && inf.RangedAttack == 1 && inf.Armor == 0 && inf.Health == 4 && inf.MaxHealth == 4 && inf.Has("flank") && inf.KwValue("flank") == 1 && RecOkT(inf, "flank", 1, 0) && RecCountT(inf, "flank", 0) == 1 && inf.TraitEffects != null && inf.TraitEffects.Count == 1 && TempCount(inf) == 0 && !HasTemp(inf, false, "attack", 3, 0, false, false);
        bool restoredV7 = RuleCore.StructuredAtomOwnsTimedBuffTacticForTest(card);
        bool v23Gate = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        bool v23Frozen = RuleCore.StructuredAtomRowComposerRunsForTest == v23Runs && RuleCore.StructuredAtomRowComposerStepsForTest == v23Steps && RuleCore.StructuredAtomRowComposerHitsForTest == v23Hits && RuleCore.StructuredAtomRowComposerDeclinedForTest == v23Declined && RuleCore.StructuredAtomRowComposerDriftForTest == v23Drift && RuleCore.StructuredAtomRowComposerStatHitsForTest == v23Stat && RuleCore.StructuredAtomRowComposerTraitHitsForTest == v23Trait;
        R.Ok(expiredOk && ZeroCounts() && v23Frozen && restoredV7 && !v23Gate, "fallback.truthDrift." + name + ".afterEndTurn.timedAttack3GoneBackTo2.permanentFlankRemains.temp0.oldCountersZero.v23Frozen.restoredOldV7OwnsAgain",
            "active=" + ctx.Active + " inf=" + Rich(inf) + " old[" + Counters() + "] v23Frozen=" + v23Frozen + " restoredV7=" + restoredV7 + " v23Gate=" + v23Gate + " beforeInf=" + bInf);
        RuleCore.ResetStructuredAtomRowComposerForTest(); ResetMine();
    }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 1200;
        // DA50
        TruthDriftCase(R, pool, s++, "DA50_row0Melee1to2", "DA50", tc => { TL(tc, 0).buff.meleeAttackChange = 2; }, tc => { TL(tc, 0).buff.meleeAttackChange = 1; });
        TruthDriftCase(R, pool, s++, "DA50_row0UntilEndOfTurn1to0", "DA50", tc => { TL(tc, 0).buff.untilEndOfTurn = 0; }, tc => { TL(tc, 0).buff.untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "DA50_row0UntilPlayerTurnStart0to1", "DA50", tc => { TL(tc, 0).buff.untilPlayerTurnStart = 1; }, tc => { TL(tc, 0).buff.untilPlayerTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "DA50_row0IncludeHero1to0", "DA50", tc => { TL(tc, 0).targetCriteria.includeHero = 0; }, tc => { TL(tc, 0).targetCriteria.includeHero = 1; });
        TruthDriftCase(R, pool, s++, "DA50_row0IncludeMinions1to0", "DA50", tc => { TL(tc, 0).targetCriteria.includeMinions = 0; }, tc => { TL(tc, 0).targetCriteria.includeMinions = 1; });
        TruthDriftCase(R, pool, s++, "DA50_row0FriendlyUnits1to0", "DA50", tc => { TL(tc, 0).targetCriteria.friendlyUnits = 0; }, tc => { TL(tc, 0).targetCriteria.friendlyUnits = 1; });
        TruthDriftCase(R, pool, s++, "DA50_row1Trait350to460", "DA50", tc => { TL(tc, 1).buff.trait = 460; }, tc => { TL(tc, 1).buff.trait = 350; });
        TruthDriftCase(R, pool, s++, "DA50_row1TraitValue1to2", "DA50", tc => { TL(tc, 1).buff.traitValue = 2; }, tc => { TL(tc, 1).buff.traitValue = 1; });
        TruthDriftCase(R, pool, s++, "DA50_row1UntilEndOfTurn1to0", "DA50", tc => { TL(tc, 1).buff.untilEndOfTurn = 0; }, tc => { TL(tc, 1).buff.untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "DA50_row1UntilNextAttack1", "DA50", tc => { TL(tc, 1).buff.untilNextAttack = 1; }, tc => { TL(tc, 1).buff.untilNextAttack = 0; });
        TruthDriftCase(R, pool, s++, "DA50_targeted0to1", "DA50", tc => { tc.targeted = 1; }, tc => { tc.targeted = 0; });
        TruthDriftCase(R, pool, s++, "DA50_abilityTrigger0to1", "DA50", tc => { tc.abilities[0].trigger = 1; }, tc => { tc.abilities[0].trigger = 0; });
        // GOF101
        TruthDriftCase(R, pool, s++, "GOF101_row0Melee2to3", "GOF101", tc => { TL(tc, 0).buff.meleeAttackChange = 3; }, tc => { TL(tc, 0).buff.meleeAttackChange = 2; });
        TruthDriftCase(R, pool, s++, "GOF101_row0UntilEndOfTurn1to0", "GOF101", tc => { TL(tc, 0).buff.untilEndOfTurn = 0; }, tc => { TL(tc, 0).buff.untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "GOF101_row0UntilEnemyTurnStart1", "GOF101", tc => { TL(tc, 0).buff.untilEnemyTurnStart = 1; }, tc => { TL(tc, 0).buff.untilEnemyTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "GOF101_row0TraitsFilter1240to680", "GOF101", tc => { TL(tc, 0).targetCriteria.traitsFilter = 680; }, tc => { TL(tc, 0).targetCriteria.traitsFilter = 1240; });
        TruthDriftCase(R, pool, s++, "GOF101_row0ExcludeTrait0to1", "GOF101", tc => { TL(tc, 0).targetCriteria.excludeTrait = 1; }, tc => { TL(tc, 0).targetCriteria.excludeTrait = 0; });
        TruthDriftCase(R, pool, s++, "GOF101_row0IncludeHero1to0", "GOF101", tc => { TL(tc, 0).targetCriteria.includeHero = 0; }, tc => { TL(tc, 0).targetCriteria.includeHero = 1; });
        TruthDriftCase(R, pool, s++, "GOF101_row0FriendlyUnits1to0", "GOF101", tc => { TL(tc, 0).targetCriteria.friendlyUnits = 0; }, tc => { TL(tc, 0).targetCriteria.friendlyUnits = 1; });
        TruthDriftCase(R, pool, s++, "GOF101_row1Trait1240to980", "GOF101", tc => { TL(tc, 1).buff.trait = 980; }, tc => { TL(tc, 1).buff.trait = 1240; });
        TruthDriftCase(R, pool, s++, "GOF101_row1ExcludeTrait1to0", "GOF101", tc => { TL(tc, 1).targetCriteria.excludeTrait = 0; }, tc => { TL(tc, 1).targetCriteria.excludeTrait = 1; });
        TruthDriftCase(R, pool, s++, "GOF101_row1TraitsFilter1240to0", "GOF101", tc => { TL(tc, 1).targetCriteria.traitsFilter = 0; }, tc => { TL(tc, 1).targetCriteria.traitsFilter = 1240; });
        TruthDriftCase(R, pool, s++, "GOF101_row1IncludeMinions1to0", "GOF101", tc => { TL(tc, 1).targetCriteria.includeMinions = 0; }, tc => { TL(tc, 1).targetCriteria.includeMinions = 1; });
        TruthDriftCase(R, pool, s++, "GOF101_row1UntilEndOfTurn1", "GOF101", tc => { TL(tc, 1).buff.untilEndOfTurn = 1; }, tc => { TL(tc, 1).buff.untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "GOF101_row1TraitValue0to1", "GOF101", tc => { TL(tc, 1).buff.traitValue = 1; }, tc => { TL(tc, 1).buff.traitValue = 0; });
        TruthDriftCase(R, pool, s++, "GOF101_targeted1to0", "GOF101", tc => { tc.targeted = 0; }, tc => { tc.targeted = 1; });
        // SAU44
        TruthDriftCase(R, pool, s++, "SAU44_row0Melee1to2", "SAU44", tc => { TL(tc, 0).buff.meleeAttackChange = 2; }, tc => { TL(tc, 0).buff.meleeAttackChange = 1; });
        TruthDriftCase(R, pool, s++, "SAU44_row0UntilEndOfTurn1to0", "SAU44", tc => { TL(tc, 0).buff.untilEndOfTurn = 0; }, tc => { TL(tc, 0).buff.untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "SAU44_row0IncludeHero1to0", "SAU44", tc => { TL(tc, 0).targetCriteria.includeHero = 0; }, tc => { TL(tc, 0).targetCriteria.includeHero = 1; });
        TruthDriftCase(R, pool, s++, "SAU44_row0IncludeMinions1to0", "SAU44", tc => { TL(tc, 0).targetCriteria.includeMinions = 0; }, tc => { TL(tc, 0).targetCriteria.includeMinions = 1; });
        TruthDriftCase(R, pool, s++, "SAU44_row0FriendlyUnits1to0", "SAU44", tc => { TL(tc, 0).targetCriteria.friendlyUnits = 0; }, tc => { TL(tc, 0).targetCriteria.friendlyUnits = 1; });
        TruthDriftCase(R, pool, s++, "SAU44_row1Melee2to3", "SAU44", tc => { TL(tc, 1).buff.meleeAttackChange = 3; }, tc => { TL(tc, 1).buff.meleeAttackChange = 2; });
        TruthDriftCase(R, pool, s++, "SAU44_row1UntilEndOfTurn1to0", "SAU44", tc => { TL(tc, 1).buff.untilEndOfTurn = 0; }, tc => { TL(tc, 1).buff.untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "SAU44_row1UntilPlayerTurnStart1", "SAU44", tc => { TL(tc, 1).buff.untilPlayerTurnStart = 1; }, tc => { TL(tc, 1).buff.untilPlayerTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "SAU44_row1TraitsFilter680to0", "SAU44", tc => { TL(tc, 1).targetCriteria.traitsFilter = 0; }, tc => { TL(tc, 1).targetCriteria.traitsFilter = 680; });
        TruthDriftCase(R, pool, s++, "SAU44_row1TraitsFilter680to1240", "SAU44", tc => { TL(tc, 1).targetCriteria.traitsFilter = 1240; }, tc => { TL(tc, 1).targetCriteria.traitsFilter = 680; });
        TruthDriftCase(R, pool, s++, "SAU44_row1ExcludeTrait0to1", "SAU44", tc => { TL(tc, 1).targetCriteria.excludeTrait = 1; }, tc => { TL(tc, 1).targetCriteria.excludeTrait = 0; });
        TruthDriftCase(R, pool, s++, "SAU44_row1IncludeHero1to0", "SAU44", tc => { TL(tc, 1).targetCriteria.includeHero = 0; }, tc => { TL(tc, 1).targetCriteria.includeHero = 1; });
        TruthDriftCase(R, pool, s++, "SAU44_targeted0to1", "SAU44", tc => { tc.targeted = 1; }, tc => { tc.targeted = 0; });
        // TAU43
        TruthDriftCase(R, pool, s++, "TAU43_row0Trait980to70", "TAU43", tc => { TL(tc, 0).buff.trait = 70; }, tc => { TL(tc, 0).buff.trait = 980; });
        TruthDriftCase(R, pool, s++, "TAU43_row0UntilPlayerTurnStart1to0", "TAU43", tc => { TL(tc, 0).buff.untilPlayerTurnStart = 0; }, tc => { TL(tc, 0).buff.untilPlayerTurnStart = 1; });
        TruthDriftCase(R, pool, s++, "TAU43_row0UntilEndOfTurn1", "TAU43", tc => { TL(tc, 0).buff.untilEndOfTurn = 1; }, tc => { TL(tc, 0).buff.untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "TAU43_row0UntilEnemyTurnStart1", "TAU43", tc => { TL(tc, 0).buff.untilEnemyTurnStart = 1; }, tc => { TL(tc, 0).buff.untilEnemyTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "TAU43_row0UntilNextAttack1", "TAU43", tc => { TL(tc, 0).buff.untilNextAttack = 1; }, tc => { TL(tc, 0).buff.untilNextAttack = 0; });
        TruthDriftCase(R, pool, s++, "TAU43_row0TraitValue0to1", "TAU43", tc => { TL(tc, 0).buff.traitValue = 1; }, tc => { TL(tc, 0).buff.traitValue = 0; });
        TruthDriftCase(R, pool, s++, "TAU43_row1Armour3to4", "TAU43", tc => { TL(tc, 1).buff.armourChange = 4; }, tc => { TL(tc, 1).buff.armourChange = 3; });
        TruthDriftCase(R, pool, s++, "TAU43_row1UntilPlayerTurnStart1to0", "TAU43", tc => { TL(tc, 1).buff.untilPlayerTurnStart = 0; }, tc => { TL(tc, 1).buff.untilPlayerTurnStart = 1; });
        TruthDriftCase(R, pool, s++, "TAU43_row1UntilFollowingPlayerTurnStart1", "TAU43", tc => { TL(tc, 1).buff.untilFollowingPlayerTurnStart = 1; }, tc => { TL(tc, 1).buff.untilFollowingPlayerTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "TAU43_row1FriendlyUnits0to1", "TAU43", tc => { TL(tc, 1).targetCriteria.friendlyUnits = 1; }, tc => { TL(tc, 1).targetCriteria.friendlyUnits = 0; });
        TruthDriftCase(R, pool, s++, "TAU43_row1TargetsAffected30to10", "TAU43", tc => { TL(tc, 1).targetCriteria.targetsAffected = 10; }, tc => { TL(tc, 1).targetCriteria.targetsAffected = 30; });
        TruthDriftCase(R, pool, s++, "TAU43_row0IncludeHero0to1", "TAU43", tc => { TL(tc, 0).targetCriteria.includeHero = 1; }, tc => { TL(tc, 0).targetCriteria.includeHero = 0; });
        TruthDriftCase(R, pool, s++, "TAU43_targeted1to0", "TAU43", tc => { tc.targeted = 0; }, tc => { tc.targeted = 1; });
        // TAU74
        TruthDriftCase(R, pool, s++, "TAU74_row0Melee3to4", "TAU74", tc => { TL(tc, 0).buff.meleeAttackChange = 4; }, tc => { TL(tc, 0).buff.meleeAttackChange = 3; });
        TruthDriftCase(R, pool, s++, "TAU74_row0UntilEndOfTurn1to0", "TAU74", tc => { TL(tc, 0).buff.untilEndOfTurn = 0; }, tc => { TL(tc, 0).buff.untilEndOfTurn = 1; });
        TruthDriftCase(R, pool, s++, "TAU74_row0UntilNextAttack1", "TAU74", tc => { TL(tc, 0).buff.untilNextAttack = 1; }, tc => { TL(tc, 0).buff.untilNextAttack = 0; });
        TruthDriftCase(R, pool, s++, "TAU74_row0FriendlyUnits0to1", "TAU74", tc => { TL(tc, 0).targetCriteria.friendlyUnits = 1; }, tc => { TL(tc, 0).targetCriteria.friendlyUnits = 0; });
        // 会话508 最小原位适配：原 `TAU74_row0FurtherMultiplier1` 期望「整条链不认领」已过时——ta90 适配器合入 + bt1 fm 放行后，旧 v7 仍拒但 v23 composer 正当接手整卡（fm=1×1，row0 EOT melee+3、row1 永久 flank）；改 fallback 正向验证。
        TruthFallbackToV23Case(R, pool, s++, "TAU74_row0FurtherMultiplier1", "TAU74", tc => { TL(tc, 0).furtherMultiplier = 1; }, tc => { TL(tc, 0).furtherMultiplier = 0; });
        TruthDriftCase(R, pool, s++, "TAU74_row1Trait460to980", "TAU74", tc => { TL(tc, 1).buff.trait = 980; }, tc => { TL(tc, 1).buff.trait = 460; });
        TruthDriftCase(R, pool, s++, "TAU74_row1UntilEndOfTurn1", "TAU74", tc => { TL(tc, 1).buff.untilEndOfTurn = 1; }, tc => { TL(tc, 1).buff.untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "TAU74_row1KeywordFilter5to10", "TAU74", tc => { TL(tc, 1).targetCriteria.keywordFilter = 10; }, tc => { TL(tc, 1).targetCriteria.keywordFilter = 5; });
        TruthDriftCase(R, pool, s++, "TAU74_row1IncludeHero0to1", "TAU74", tc => { TL(tc, 1).targetCriteria.includeHero = 1; }, tc => { TL(tc, 1).targetCriteria.includeHero = 0; });
        TruthDriftCase(R, pool, s++, "TAU74_row1IncludeMinions1to0", "TAU74", tc => { TL(tc, 1).targetCriteria.includeMinions = 0; }, tc => { TL(tc, 1).targetCriteria.includeMinions = 1; });
        TruthDriftCase(R, pool, s++, "TAU74_row1FriendlyUnits1to0", "TAU74", tc => { TL(tc, 1).targetCriteria.friendlyUnits = 0; }, tc => { TL(tc, 1).targetCriteria.friendlyUnits = 1; });
        TruthDriftCase(R, pool, s++, "TAU74_row1TraitValue0to1", "TAU74", tc => { TL(tc, 1).buff.traitValue = 1; }, tc => { TL(tc, 1).buff.traitValue = 0; });
        TruthDriftCase(R, pool, s++, "TAU74_targeted1to0", "TAU74", tc => { tc.targeted = 0; }, tc => { tc.targeted = 1; });
        // e01
        TruthDriftCase(R, pool, s++, "e01_row0Melee3to2", E01, tc => { TL(tc, 0).buff.meleeAttackChange = 2; }, tc => { TL(tc, 0).buff.meleeAttackChange = 3; });
        TruthDriftCase(R, pool, s++, "e01_row0Range3to2", E01, tc => { TL(tc, 0).buff.rangeAttackChange = 2; }, tc => { TL(tc, 0).buff.rangeAttackChange = 3; });
        TruthDriftCase(R, pool, s++, "e01_row0UntilPlayerTurnStart1to0", E01, tc => { TL(tc, 0).buff.untilPlayerTurnStart = 0; }, tc => { TL(tc, 0).buff.untilPlayerTurnStart = 1; });
        TruthDriftCase(R, pool, s++, "e01_row0UntilEndOfTurn1", E01, tc => { TL(tc, 0).buff.untilEndOfTurn = 1; }, tc => { TL(tc, 0).buff.untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "e01_row0FriendlyUnits0to1", E01, tc => { TL(tc, 0).targetCriteria.friendlyUnits = 1; }, tc => { TL(tc, 0).targetCriteria.friendlyUnits = 0; });
        TruthDriftCase(R, pool, s++, "e01_row0TargetsAffected30to10", E01, tc => { TL(tc, 0).targetCriteria.targetsAffected = 10; }, tc => { TL(tc, 0).targetCriteria.targetsAffected = 30; });
        TruthDriftCase(R, pool, s++, "e01_row0IncludeHero0to1", E01, tc => { TL(tc, 0).targetCriteria.includeHero = 1; }, tc => { TL(tc, 0).targetCriteria.includeHero = 0; });
        TruthDriftCase(R, pool, s++, "e01_row1Trait310to980", E01, tc => { TL(tc, 1).buff.trait = 980; }, tc => { TL(tc, 1).buff.trait = 310; });
        TruthDriftCase(R, pool, s++, "e01_row1UntilPlayerTurnStart1to0", E01, tc => { TL(tc, 1).buff.untilPlayerTurnStart = 0; }, tc => { TL(tc, 1).buff.untilPlayerTurnStart = 1; });
        TruthDriftCase(R, pool, s++, "e01_row1UntilEnemyTurnStart1", E01, tc => { TL(tc, 1).buff.untilEnemyTurnStart = 1; }, tc => { TL(tc, 1).buff.untilEnemyTurnStart = 0; });
        TruthDriftCase(R, pool, s++, "e01_row1TraitValue0to1", E01, tc => { TL(tc, 1).buff.traitValue = 1; }, tc => { TL(tc, 1).buff.traitValue = 0; });
        TruthDriftCase(R, pool, s++, "e01_targeted1to0", E01, tc => { tc.targeted = 0; }, tc => { tc.targeted = 1; });
        TruthDriftCase(R, pool, s++, "e01_abilityContext0to40", E01, tc => { tc.abilities[0].abilityContext = 40; }, tc => { tc.abilities[0].abilityContext = 0; });
        ResetMine();
    }

    public static void Run()
    {
        var R = new OwnerAssertReporter(Tag);
        try
        {
            var pool = CardDatabase.Load();
            CardAbilitiesTruth.WarmUp();
            R.Ok(pool != null && pool.Count >= 1142, "host.pool.loaded", "pool=" + (pool == null ? -1 : pool.Count));
            R.Ok(CardAbilitiesTruth.IsLoaded && CardAbilitiesTruth.Count >= 1351, "host.truth.loaded", "count=" + CardAbilitiesTruth.Count);
            if (pool == null || pool.Count == 0) { R.Finish(); return; }
            R.Section("DATA", delegate { SectionData(R, pool); });
            R.Section("POS", delegate {
                PosDa50(R, pool); PosDa50RealBlastLayering(R, pool); PosTau43(R, pool); PosTau43RealVanguardStack(R, pool); PosE01(R, pool);
                PosGof101HasStomp(R, pool); PosGof101NoStomp(R, pool); PosGof101Hero(R, pool); PosTau74Infantry(R, pool); PosTau74Vehicle(R, pool); PosSau44(R, pool);
            });
            R.Section("EDGE", delegate {
                EdgeDa50RemnantDeadExcluded(R, pool); EdgeTau43BadChosen(R, pool); EdgeTau43RepeatedCastRollback(R, pool); EdgeE01LayeredInvulnerable(R, pool);
                EdgeGof101ZeroTargets(R, pool); EdgeGof101OtherShapes(R, pool); EdgeTau74OtherTargets(R, pool); EdgeSau44Special(R, pool); EdgeSynapse(R, pool);
            });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
