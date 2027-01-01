// B497_AtomBuffOnly_Assert.cs — 会话495 · 原子引擎 v6：纯增益战术正文 lane `tactic_body_buffonly`（永久 AddStats / AddTrait 两行组合 · 6 卡 12 行）
//
// 口径：真卡池 CardDatabase.Load + live truth；主证据 = RuleCore.PlayCard(ctx,0,handIdx,targetSlot,out placed)（手牌→扣费→离手→PlayTacticCore→
//   PlayTacticBodyDeferred→…→RunTacticBodyOpsWithDamageHealOwner 顶部原子入口）；直接 ForTest 入口只作边界/负例辅助。
//   · DATA：全池扫描 v6 lane 恰 AM45/AM50/GOF72/SOR40/TAU73/UM33；快照 Lane/Atom/Steps/目标形状/四条属性增量/trait 号与原值/bt3 休眠增量/truth canon；
//           旧 v1(7)/v2(2)/v3(4)/v4(3)/v5(EC7·BL73) 认领集不变；邻形/旧未收编不归 v6。
//   · POS ：AM45 手牌打 chosen → 近战+2 远程+2（只 +2 非 +4）且挂 concussive(930)=1；旧正文键 concussion 不出现（无旧路双发）。
//            UM33 → 近战+2（非 +4）+ vanguard(980)。SOR40 → shield(80)+vanguard(980) 两 Trait 不改属性。
//            TAU73（targeted=0 自然自动选靶）→ 全部友方 Infantry 部队（raw keyword==5）各近战+1 + stealth(70)；非步兵/敌方/督军/残骸不碰。
//            AM50 → chosen 任意友方得 blast(350)=3；若 chosen 还是友方 Vehicle 部队（keyword==10）再 Armour+1（buffed2），否则只 row0（buffed1）。
//            GOF72 → chosen 友方 Vehicle 部队得 bloodthirst(220)=1 且不 +近战；chosen 友方非 Vehicle 部队近战+2 且不挂 bloodthirst。
//   · EDGE：TAU73 无友方步兵 → 认领 fired0 declined1 零状态；真实卡池卡作目标；AM50 chosen 为敌方 Vehicle/督军/残骸/已死/null 的 ta30 不筛 vs ta90 筛；
//            残骸拒 bt3 / 残骸只收带 healthChange 的 addStats（TbApplyTrait / ScbApplyAddStats 既有原语）；SOR40/AM50 重复施加照既有合并/叠加原语；所有永久（无 TempBuff，跨两回合仍在）；
//            Synapse：直接入口六卡全 false 零计数零状态；自然手牌 chosen 带突触（AM45/AM50）让回旧路（旧路径有作用、原子零计数零发射）；TAU73 目标表含突触（排在普通目标之后）整卡让路、普通目标也零改动。
//   · NEG ：错入口（v6 战术走关键词入口 / 关键词部队与邻形走战术入口）；邻形/旧未收编不认领；运行期投影漂移 32 例（trigger行/buff trait/traitValue/休眠属性/增量/criteria 各格/damage/heal/mana）⇒ Drift+1 整卡回落零变化、恢复后再认领；
//            truth 漂移 33 例（增量/trait/traitValue/休眠增量/时限/target/关键词/excludeRace/fm/trigger/targeted/ctx）⇒ false 零计数零 Drift 零状态、恢复后再认领；旧 v4 代表 TL44 仍归 v4 且行为不变。
// ⚠️ 离屏 ownerprobe 绿只是内环快测；Unity Editor L1 / 全量由主对话权威复跑。仅 Editor 实现级，不是验收。
using System;
using System.Collections.Generic;
using System.Text;
using RuleEngine;

public static class B497_AtomBuffOnly_Assert
{
    const string Tag = "B497ATOMBO";
    const int SeedBase = 497000;
    const int KwInfantry = 5;
    const int KwVehicle = 10;
    const int KwBeast = 35;
    const string LaneV6 = "tactic_body_buffonly";
    const string ShT30 = "ta30_chosen";
    const string ShT10 = "ta10_friendly_minions_kw5";
    const string ShT90 = "ta90_friendly_minions_kw10";
    const string ShT90X = "ta90_friendly_minions_kw10_exclude";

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

    // 期望表（ordinal 排序 = AM45, AM50, GOF72, SOR40, TAU73, UM33）
    static readonly string[] ExpectedTacticIds = { "AM45", "AM50", "GOF72", "SOR40", "TAU73", "UM33" };
    static readonly string[] ExpectedAtoms = { "AddStats+AddTrait", "AddTrait+AddStats", "AddTrait+AddStats", "AddTrait+AddTrait", "AddStats+AddTrait", "AddStats+AddTrait" };
    static readonly string[][] ExpectedKinds =
    {
        new[] { "AddStats", "AddTrait" },   // AM45
        new[] { "AddTrait", "AddStats" },   // AM50
        new[] { "AddTrait", "AddStats" },   // GOF72
        new[] { "AddTrait", "AddTrait" },   // SOR40
        new[] { "AddStats", "AddTrait" },   // TAU73
        new[] { "AddStats", "AddTrait" },   // UM33
    };
    static readonly string[][] ExpectedShapes =
    {
        new[] { ShT30, ShT30 },             // AM45
        new[] { ShT30, ShT90 },             // AM50
        new[] { ShT90, ShT90X },            // GOF72
        new[] { ShT30, ShT30 },             // SOR40
        new[] { ShT10, ShT10 },             // TAU73
        new[] { ShT30, ShT30 },             // UM33
    };
    // 每卡两行 × (melee, ranged, armour, health) —— 只含 AddStats 行，AddTrait 行恒 0（休眠属性不计入施加增量）
    static readonly int[][] ExpectedDeltas =
    {
        new[] { 2, 2, 0, 0,  0, 0, 0, 0 },   // AM45：Stats 近战+2 远程+2 → Trait 930（休眠 melee+2/ranged+2 不施加）
        new[] { 0, 0, 0, 0,  0, 0, 1, 0 },   // AM50：Trait 350 blast3 → Stats 护甲+1
        new[] { 0, 0, 0, 0,  2, 0, 0, 0 },   // GOF72：Trait 220 bloodthirst → Stats 近战+2
        new[] { 0, 0, 0, 0,  0, 0, 0, 0 },   // SOR40：Trait 80 shield → Trait 980 vanguard
        new[] { 1, 0, 0, 0,  0, 0, 0, 0 },   // TAU73：Stats 近战+1 → Trait 70 stealth
        new[] { 2, 0, 0, 0,  0, 0, 0, 0 },   // UM33：Stats 近战+2 → Trait 980（休眠 melee+2 不施加）
    };
    // 每卡两行 × (trait 号, 原 traitValue, 休眠 melee 增量, 休眠 range 增量) —— 非 AddTrait 行恒 0
    static readonly int[][] ExpectedTraits =
    {
        new[] { 0, 0, 0, 0,  930, 0, 2, 2 },   // AM45
        new[] { 350, 3, 0, 0,  0, 0, 0, 0 },   // AM50
        new[] { 220, 0, 0, 0,  0, 0, 0, 0 },   // GOF72
        new[] { 80, 0, 0, 0,  980, 0, 0, 0 },  // SOR40
        new[] { 0, 0, 0, 0,  70, 0, 0, 0 },    // TAU73
        new[] { 0, 0, 0, 0,  980, 0, 2, 0 },   // UM33
    };
    static readonly int[] ExpectedTargeted = { 1, 1, 1, 1, 0, 1 };
    // 规则卡机读 canon（truth 未漂移的对照；与同序 ExpectedTacticIds 对齐）
    static readonly string[,] ExpectedCanon =
    {
        { "buff=buffType=1;meleeAttackChange=2;rangeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=3;meleeAttackChange=2;rangeAttackChange=2;trait=930;chosenAbility=30;targetCriteria=targetsAffected=30" },   // AM45
        { "buff=buffType=3;trait=350;traitValue=3;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=armourChange=1;buffType=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=90" },   // AM50
        { "buff=buffType=3;trait=220;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=90", "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=excludeRace=1;friendlyUnits=1;includeMinions=1;keywordFilter=10;targetsAffected=90" },   // GOF72
        { "buff=buffType=3;trait=80;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=3;trait=980;chosenAbility=30;targetCriteria=targetsAffected=30" },   // SOR40
        { "buff=buffType=1;meleeAttackChange=1;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10", "buff=buffType=3;trait=70;chosenAbility=30;targetCriteria=friendlyUnits=1;includeMinions=1;keywordFilter=5;targetsAffected=10" },   // TAU73
        { "buff=buffType=1;meleeAttackChange=2;chosenAbility=30;targetCriteria=targetsAffected=30", "buff=buffType=3;meleeAttackChange=2;trait=980;chosenAbility=30;targetCriteria=targetsAffected=30" },   // UM33
    };

    // ==================================================================================================
    //  夹具
    // ==================================================================================================
    static CardDef Get(List<CardDef> pool, string id)
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].Id == id) return pool[i];
        return null;
    }

    static CardDef Pad(int p, int i) { return new CardDef("B497_PAD_" + p + "_" + i, "Pad", "unit", "", "common", "Test", 1, 0, 1, 0); }
    static CardDef Hero(string id) { return new CardDef(id, id, "hero", "", null, "Test", 0, 0, 30, 0, null, subtype: "Warlord"); }

    /// <summary>合成兵：关键字号显式 AttachKeywordId（infantry=5 / vehicle=10 / beast=35），不走 subtype 兜底（同 B495 口径）。</summary>
    static CardDef FakeUnit(string id, int attack, int health, int range, int keywordId)
    {
        string sub = keywordId == KwInfantry ? "Infantry" : keywordId == KwVehicle ? "Vehicle" : keywordId == KwBeast ? "Beast" : "Other";
        var c = new CardDef(id, id, "unit", "", "common", "Test", 1, attack, health, range, null, subtype: sub);
        c.AttachKeywordId(keywordId);
        return c;
    }

    static BattleContext Ctx(List<CardDef> pool, int seed)
    {
        var ctx = RuleCore.NewBattle(new List<CardDef> { Hero("B497_HERO0") }, new List<CardDef> { Hero("B497_HERO1") }, seed: seed, shuffle: false, cardPool: pool);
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

    /// <summary>完整观感指纹：四属性/生命 + 全部 TraitEffectRecord 摘要 + TempBuff 数（用于「不该被碰」的对照）。</summary>
    static string Full(UnitState u) { return u == null ? "null" : Stat(u) + " | " + TraitDump(u); }

    /// <summary>结构化 addTrait 永久记录（TraitEffects 倒序取最后一条同名）。</summary>
    static UnitState.TraitEffectRecord Rec(UnitState u, string key)
    {
        if (u == null || u.TraitEffects == null) return null;
        for (int i = u.TraitEffects.Count - 1; i >= 0; i--) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key) return r; }
        return null;
    }

    /// <summary>统计某词的结构化永久记录条数（buffType3 / timingBits0 / 非 extrinsic / StructuredW2）。</summary>
    static int RecCount(UnitState u, string key)
    {
        int n = 0;
        if (u == null || u.TraitEffects == null) return 0;
        for (int i = 0; i < u.TraitEffects.Count; i++) { var r = u.TraitEffects[i]; if (r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TimingBits == 0 && !r.Extrinsic && r.StructuredW2) n++; }
        return n;
    }

    /// <summary>记录逐格：trait 键、buffType3、累计 traitValue、timingBits=0（永久）、非 extrinsic、StructuredW2=true、无 markOfChaos/daemonHost。</summary>
    static bool RecOk(UnitState u, string key, int value)
    {
        var r = Rec(u, key);
        return r != null && r.Trait == key && r.BuffType == UnitState.BuffTypeAddTrait && r.TraitValue == value && r.TimingBits == 0 && !r.Extrinsic && r.StructuredW2 && r.MarkOfChaosType == 0 && r.DaemonHostType == 0;
    }

    static bool NoTemp(UnitState u) { return u != null && u.TempBuffs != null && u.TempBuffs.Count == 0; }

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
        var v6 = new List<string>(); var v4 = new List<string>(); var v2 = new List<string>(); var v3 = new List<string>(); var v1 = new List<string>();
        var ec7 = new List<string>(); var bl73 = new List<string>();
        for (int i = 0; i < pool.Count; i++)
        {
            var c = pool[i]; if (c == null) continue;
            // v6 走自己的只读审计快照面（通用 StructuredAtomSnapshotForTest 冻结为 v1–v5 面，旧 B496 总计数 18/25 不动）。
            var snaps6 = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
            var s6 = snaps6 != null && snaps6.Length == 1 ? snaps6[0] : null;
            if (s6 != null && s6.Lane == LaneV6) v6.Add(c.Id);
            var snaps = RuleCore.StructuredAtomSnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            if (s != null && s.Lane == "keyword_unit")
            {
                if (s.Atom == "FixedDamage") v1.Add(c.Id);
                else if (s.Atom != null && s.Atom.IndexOf("AddStats", StringComparison.Ordinal) >= 0) v3.Add(c.Id);
            }
            if (RuleCore.StructuredAtomOwnsTacticBodyForTest(c)) v2.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c)) v4.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c)) ec7.Add(c.Id);
            if (RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c)) bl73.Add(c.Id);
        }
        v6.Sort(StringComparer.Ordinal); v4.Sort(StringComparer.Ordinal); v2.Sort(StringComparer.Ordinal); v3.Sort(StringComparer.Ordinal); v1.Sort(StringComparer.Ordinal);
        string got6 = string.Join(",", v6.ToArray()); string want6 = string.Join(",", ExpectedTacticIds);
        R.Ok(v6.Count == 6 && got6 == want6, "data.v6Scan.exact6", "got=" + got6 + " want=" + want6);
        R.Ok(string.Join(",", v1.ToArray()) == "AM29,AM32,AM6,EC5,GSC11,SOR21,SOR32", "data.oldV1SetUnchanged", string.Join(",", v1.ToArray()));
        R.Ok(string.Join(",", v2.ToArray()) == "AM42,ASH45", "data.oldV2SetUnchanged", string.Join(",", v2.ToArray()));
        R.Ok(string.Join(",", v3.ToArray()) == "AM25,EC25,GSC28,GSC9", "data.oldV3SetUnchanged", string.Join(",", v3.ToArray()));
        R.Ok(string.Join(",", v4.ToArray()) == "AM74,GOF98,TL44", "data.oldV4SetUnchanged", string.Join(",", v4.ToArray()));
        R.Ok(string.Join(",", ec7.ToArray()) == "EC7", "data.oldV5Ec7Unchanged", string.Join(",", ec7.ToArray()));
        R.Ok(string.Join(",", bl73.ToArray()) == "BL73", "data.oldV5Bl73Unchanged", string.Join(",", bl73.ToArray()));
        R.Ok(v6.Count == 6 && v1.Count == 7 && v2.Count == 2 && v3.Count == 4 && v4.Count == 3 && ec7.Count == 1 && bl73.Count == 1, "data.allLaneCounts", "v6=" + v6.Count + " v1=" + v1.Count + " v2=" + v2.Count + " v3=" + v3.Count + " v4=" + v4.Count + " v5ec7=" + ec7.Count + " v5bl73=" + bl73.Count);
        R.Ok(Drift == 0 && ZeroCounts(), "data.scan.noDriftNoCounts", Counters());

        for (int k = 0; k < ExpectedTacticIds.Length; k++)
        {
            string id = ExpectedTacticIds[k]; var c = Get(pool, id);
            R.Ok(c != null, "data." + id + ".present", c == null ? "null" : c.Name);
            if (c == null) continue;
            var snaps = RuleCore.StructuredAtomBuffOnlySnapshotForTest(c);
            var s = snaps != null && snaps.Length == 1 ? snaps[0] : null;
            bool head = s != null && s.CardId == id && s.Lane == LaneV6 && s.Atom == ExpectedAtoms[k] && s.Keyword == null && s.TriggerNumber == 0 && !string.IsNullOrEmpty(s.Name);
            R.Ok(head, "data." + id + ".snapshot.head", s == null ? "null" : s.CardId + "/" + s.Lane + "/" + s.Atom + "/kw=" + (s.Keyword ?? "null") + "/trig" + s.TriggerNumber);
            bool steps = s != null && s.StepKinds != null && s.StepKinds.Length == 2 && s.StepKinds[0] == ExpectedKinds[k][0] && s.StepKinds[1] == ExpectedKinds[k][1]
                && s.StepAmounts != null && s.StepAmounts.Length == 2 && s.StepAmounts[0] == 0 && s.StepAmounts[1] == 0;
            R.Ok(steps, "data." + id + ".snapshot.twoStepsKindsAmounts", s == null ? "null" : string.Join("+", s.StepKinds ?? new string[0]) + " amounts=" + Arr(s.StepAmounts));
            bool shapes = s != null && s.StepTargetShapes != null && s.StepTargetShapes.Length == 2 && s.StepTargetShapes[0] == ExpectedShapes[k][0] && s.StepTargetShapes[1] == ExpectedShapes[k][1];
            R.Ok(shapes, "data." + id + ".snapshot.targetShapes", s == null || s.StepTargetShapes == null ? "null" : string.Join("→", s.StepTargetShapes));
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
            R.Ok(RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c), "data." + id + ".ownsV6", "owns v6 lane");
            R.Ok(!RuleCore.StructuredAtomOwnsTacticBodyForTest(c) && !RuleCore.StructuredAtomOwnsBuffOthersTacticForTest(c) && !RuleCore.StructuredAtomOwnsFriendlyAddStatsKeywordForTest(c) && !RuleCore.StructuredAtomOwnsDamageStunTa90TacticForTest(c), "data." + id + ".notAnyOldForTestPredicate", "old predicates must stay on old sets");
            R.Ok(!RuleCore.StructuredAtomOwnsKeywordForTest(c, "regiment") && !RuleCore.StructuredAtomOwnsKeywordForTest(c, "ambush") && RuleCore.StructuredAtomKeywordForCardForTest(c) == null, "data." + id + ".notKeywordLane", "tactic must not be keyword lane");
            var tc = CardAbilitiesTruth.Find(id);
            var ab = tc != null && tc.abilities != null && tc.abilities.Length == 1 ? tc.abilities[0] : null;
            var lg0 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[0] : null;
            var lg1 = ab != null && ab.logic != null && ab.logic.Length == 2 ? ab.logic[1] : null;
            string c0 = lg0 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg0) : null;
            string c1 = lg1 != null ? RuleCore.StructuredGatedTraitLogicCanonForTest(lg1) : null;
            R.Ok(c0 == ExpectedCanon[k, 0] && c1 == ExpectedCanon[k, 1] && RuleCore.StructuredGatedTraitGateCanonForTest(ab) == null, "data." + id + ".truthCanonExact", "c0=[" + (c0 ?? "null") + "] c1=[" + (c1 ?? "null") + "]");
            R.Ok(tc != null && tc.targeted == ExpectedTargeted[k] && c != null && c.Targeted == ExpectedTargeted[k] && tc.cardType == 20 && tc.hasActiveAbility == 0 && tc.hasAlternativeAbility == 0, "data." + id + ".truthAndRuntime.targetedCardType", tc == null ? "null" : "truth.targeted=" + tc.targeted + " runtime.Targeted=" + c.Targeted + " truth.ct=" + tc.cardType + " hasAct=" + tc.hasActiveAbility + " hasAlt=" + tc.hasAlternativeAbility);
        }
        R.Ok(Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && Drift == 0, "data.snapshotOnly.noExecutionNoDrift", Counters());

        // 邻形 / 限时邻形 / 旧 owner 的卡：均不归 v6（不翻旧账；旧 lane 的认领由上表锁住）
        string[] notOurs = { "GOF100", "UM42", "TL45", "SOR46", "GOF38", "DA50", "TAU43", "e01e8e933ad574b44bce5473ae486667", "GOF101", "TAU74", "SAU44", "ASH39", "TAU45", "ASH63", "SAU43", "GOF36", "GOF43", "SOR27", "GSC69", "EC7", "EC19", "EC28", "AM42", "ASH45", "TL44", "GOF98", "AM74", "BL73", "AM25", "EC25", "GSC28", "GSC9", "AM6", "AM29" };
        for (int i = 0; i < notOurs.Length; i++)
        {
            var c = Get(pool, notOurs[i]);
            R.Ok(c != null && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(c), "data.notV6." + notOurs[i], c == null ? "missing" : "must not own v6");
        }
        R.Ok(Drift == 0 && ZeroCounts(), "data.notOursScan.noDriftNoCounts", Counters());
        ResetMine();
    }

    // ==================================================================================================
    //  POS（真手牌自然 PlayCard）
    // ==================================================================================================
    static void PosAm45(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 1);
        var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B497_AM45_TGT", 3, 4, 1, KwInfantry));
        var otherAlly = PlaceReady(ctx, 0, 6, FakeUnit("B497_AM45_OTHER", 2, 5, 2, KwVehicle));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 0, FakeUnit("B497_AM45_ENEMY", 2, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && otherAlly != null && hero0 != null && enemy != null && hero1 != null, "pos.AM45.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherAlly == null || hero0 == null || enemy == null || hero1 == null) return;
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string fOther = Full(otherAlly), fHero0 = Full(hero0), fEnemy = Full(enemy), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM45"), 2);
        R.Ok(code == RuleCodes.OK, "pos.AM45.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Attack == atk0 + 2 && chosen.RangedAttack == rng0 + 2, "pos.AM45.row0.melee+2.ranged+2.onlyOnceNot+4", "atk " + atk0 + "→" + chosen.Attack + " rng " + rng0 + "→" + chosen.RangedAttack + "（truth row1 休眠 melee+2/ranged+2 未二次施加）");
        R.Ok(chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == mhp0 && chosen.IsAlive, "pos.AM45.armourHealthUntouched", Stat(chosen));
        R.Ok(chosen.Has("concussive") && chosen.KwValue("concussive") == 1 && RecOk(chosen, "concussive", 1) && RecCount(chosen, "concussive") == 1, "pos.AM45.row1.concussive930.newRecordValue1", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(NoTemp(chosen), "pos.AM45.permanent.noTempBuff", TraitDump(chosen));
        R.Ok(!chosen.Has("concussion") && RecCount(chosen, "concussion") == 0, "pos.AM45.legacyConcussionKeyAbsent.noOldPathDoubleFire", TraitDump(chosen));
        R.Ok(Full(otherAlly) == fOther && Full(hero0) == fHero0 && Full(enemy) == fEnemy && Full(hero1) == fHero1, "pos.AM45.onlyChosenAffected", "other=" + Full(otherAlly) + " hero0=" + Full(hero0) + " enemy=" + Full(enemy) + " hero1=" + Full(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.AM45.paid2.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.AM45.counters.exec1Steps2Buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.AM45.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string by0 = "原子引擎[AddStats]·AM45·step0"; string by1 = "原子引擎[AddTrait]·AM45·step1"; string byS = "原子引擎[AddStats+AddTrait]·AM45·tactic";
        int i0 = LogIdx(ctx, ev0, by0); int i1 = LogIdx(ctx, ev0, by1); int iS = LogIdx(ctx, ev0, byS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.AM45.logs.onlyThreeAtomicLinesInOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+2 ranged+2 armour+0 health+0", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L0.IndexOf("B497_AM45_TGT", StringComparison.Ordinal) >= 0 && L0.IndexOf("Attack " + atk0 + "→" + (atk0 + 2), StringComparison.Ordinal) >= 0 && L0.IndexOf("RangedAttack " + rng0 + "→" + (rng0 + 2), StringComparison.Ordinal) >= 0
            && L0.IndexOf("B497_AM45_OTHER", StringComparison.Ordinal) < 0, "pos.AM45.log.step0.AddStats.chosenOnly", L0);
        R.Ok(L1.IndexOf("AddTrait]·AM45·step1", StringComparison.Ordinal) >= 0 && L1.IndexOf("永久 addTrait(3) concussive(930) traitValue=0（写入层数 1）", StringComparison.Ordinal) >= 0 && L1.IndexOf("休眠属性 melee+2 ranged+2 仅入闸/投影、⛔不施加", StringComparison.Ordinal) >= 0
            && L1.IndexOf("case3 不施加属性增量（休眠）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_AM45_TGT", StringComparison.Ordinal) >= 0 && L1.IndexOf("KwValue 0→1", StringComparison.Ordinal) >= 0 && L1.IndexOf("记录 0→1", StringComparison.Ordinal) >= 0 && L1.IndexOf("新挂 ✓", StringComparison.Ordinal) >= 0
            && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_AM45_OTHER", StringComparison.Ordinal) < 0, "pos.AM45.log.step1.AddTrait.concussive.new", L1);
        R.Ok(LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0, "pos.AM45.log.summary", LS);
    }

    static void PosUm33(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 2);
        var chosen = PlaceReady(ctx, 0, 5, FakeUnit("B497_UM33_TGT", 3, 4, 2, KwInfantry));
        var otherAlly = PlaceReady(ctx, 0, 0, FakeUnit("B497_UM33_OTHER", 4, 6, 1, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 2, FakeUnit("B497_UM33_ENEMY", 5, 6, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && otherAlly != null && hero0 != null && enemy != null && hero1 != null, "pos.UM33.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherAlly == null || hero0 == null || enemy == null || hero1 == null) return;
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string fOther = Full(otherAlly), fHero0 = Full(hero0), fEnemy = Full(enemy), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "UM33"), 5);
        R.Ok(code == RuleCodes.OK, "pos.UM33.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Attack == atk0 + 2 && chosen.RangedAttack == rng0 && chosen.Armor == arm0 && chosen.Health == hp0 && chosen.MaxHealth == mhp0, "pos.UM33.row0.melee+2.onlyOnceNot+4.othersUntouched", "atk " + atk0 + "→" + chosen.Attack + " rng " + rng0 + "→" + chosen.RangedAttack + "（truth row1 休眠 melee+2 未二次施加）");
        R.Ok(chosen.Has("vanguard") && chosen.KwValue("vanguard") == 1 && chosen.KwValue(KeywordTable.Vanguard) == 1 && RecOk(chosen, "vanguard", 1) && RecCount(chosen, "vanguard") == 1, "pos.UM33.row1.vanguard980.newRecordValue1", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(NoTemp(chosen), "pos.UM33.permanent.noTempBuff", TraitDump(chosen));
        R.Ok(Full(otherAlly) == fOther && Full(hero0) == fHero0 && Full(enemy) == fEnemy && Full(hero1) == fHero1, "pos.UM33.onlyChosenAffected", "other=" + Full(otherAlly) + " hero0=" + Full(hero0) + " enemy=" + Full(enemy) + " hero1=" + Full(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 1 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.UM33.paid1.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.UM33.counters.exec1Steps2Buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.UM33.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string by0 = "原子引擎[AddStats]·UM33·step0"; string by1 = "原子引擎[AddTrait]·UM33·step1"; string byS = "原子引擎[AddStats+AddTrait]·UM33·tactic";
        int i0 = LogIdx(ctx, ev0, by0); int i1 = LogIdx(ctx, ev0, by1); int iS = LogIdx(ctx, ev0, byS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.UM33.logs.onlyThreeAtomicLinesInOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+2 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_UM33_TGT", StringComparison.Ordinal) >= 0 && L0.IndexOf("Attack " + atk0 + "→" + (atk0 + 2), StringComparison.Ordinal) >= 0
            && L0.IndexOf("RangedAttack " + rng0 + "→" + rng0, StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_UM33_OTHER", StringComparison.Ordinal) < 0, "pos.UM33.log.step0.AddStats.melee2Only", L0);
        R.Ok(L1.IndexOf("AddTrait]·UM33·step1", StringComparison.Ordinal) >= 0 && L1.IndexOf("永久 addTrait(3) vanguard(980) traitValue=0（写入层数 1）", StringComparison.Ordinal) >= 0 && L1.IndexOf("休眠属性 melee+2 ranged+0 仅入闸/投影、⛔不施加", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B497_UM33_TGT", StringComparison.Ordinal) >= 0 && L1.IndexOf("KwValue 0→1", StringComparison.Ordinal) >= 0 && L1.IndexOf("新挂 ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_UM33_OTHER", StringComparison.Ordinal) < 0, "pos.UM33.log.step1.AddTrait.vanguard.new", L1);
        R.Ok(LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0, "pos.UM33.log.summary", LS);
    }

    static void PosSor40(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 3);
        var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B497_SOR40_TGT", 2, 5, 1, KwInfantry));
        var otherAlly = PlaceReady(ctx, 0, 6, FakeUnit("B497_SOR40_OTHER", 3, 4, 1, KwVehicle));
        var hero0 = ctx.Players[0].Warlord;
        var enemy = PlaceReady(ctx, 1, 1, FakeUnit("B497_SOR40_ENEMY", 3, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && otherAlly != null && hero0 != null && enemy != null && hero1 != null, "pos.SOR40.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherAlly == null || hero0 == null || enemy == null || hero1 == null) return;
        string fChosen = Full(chosen), fOther = Full(otherAlly), fHero0 = Full(hero0), fEnemy = Full(enemy), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "SOR40"), 2);
        R.Ok(code == RuleCodes.OK, "pos.SOR40.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(Full(chosen) != fChosen && chosen.Attack == 2 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 5 && chosen.MaxHealth == 5, "pos.SOR40.statsAllUntouched.onlyTraitsAdded", Stat(chosen));
        R.Ok(chosen.Has("shield") && chosen.KwValue("shield") == 1 && RecOk(chosen, "shield", 1) && RecCount(chosen, "shield") == 1, "pos.SOR40.row0.shield80.newRecordValue1", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(chosen.Has("vanguard") && chosen.KwValue("vanguard") == 1 && RecOk(chosen, "vanguard", 1) && RecCount(chosen, "vanguard") == 1, "pos.SOR40.row1.vanguard980.newRecordValue1", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(chosen.TraitEffects != null && chosen.TraitEffects.Count == 2 && chosen.TraitEffects[0].Trait == "shield" && chosen.TraitEffects[1].Trait == "vanguard", "pos.SOR40.recordsInRowOrder.shieldThenVanguard", TraitDump(chosen));
        R.Ok(NoTemp(chosen), "pos.SOR40.permanent.noTempBuff", TraitDump(chosen));
        R.Ok(Full(otherAlly) == fOther && Full(hero0) == fHero0 && Full(enemy) == fEnemy && Full(hero1) == fHero1, "pos.SOR40.onlyChosenAffected", "other=" + Full(otherAlly) + " hero0=" + Full(hero0) + " enemy=" + Full(enemy) + " hero1=" + Full(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.SOR40.paid2.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.SOR40.counters.exec1Steps2Buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.SOR40.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string by0 = "原子引擎[AddTrait]·SOR40·step0"; string by1 = "原子引擎[AddTrait]·SOR40·step1"; string byS = "原子引擎[AddTrait+AddTrait]·SOR40·tactic";
        int i0 = LogIdx(ctx, ev0, by0); int i1 = LogIdx(ctx, ev0, by1); int iS = LogIdx(ctx, ev0, byS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.SOR40.logs.onlyThreeAtomicLinesInOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf("AddTrait]·SOR40·step0", StringComparison.Ordinal) >= 0 && L0.IndexOf("永久 addTrait(3) shield(80) traitValue=0（写入层数 1）", StringComparison.Ordinal) >= 0 && L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_SOR40_TGT", StringComparison.Ordinal) >= 0
            && L0.IndexOf("KwValue 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("记录 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("新挂 ✓", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_SOR40_OTHER", StringComparison.Ordinal) < 0, "pos.SOR40.log.step0.shield.new", L0);
        R.Ok(L1.IndexOf("AddTrait]·SOR40·step1", StringComparison.Ordinal) >= 0 && L1.IndexOf("永久 addTrait(3) vanguard(980) traitValue=0（写入层数 1）", StringComparison.Ordinal) >= 0 && L1.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_SOR40_TGT", StringComparison.Ordinal) >= 0
            && L1.IndexOf("KwValue 0→1", StringComparison.Ordinal) >= 0 && L1.IndexOf("新挂 ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_SOR40_OTHER", StringComparison.Ordinal) < 0, "pos.SOR40.log.step1.vanguard.new", L1);
        R.Ok(LS.IndexOf("AddTrait+AddTrait", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0, "pos.SOR40.log.summary", LS);
    }

    static void PosTau73(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 4);
        var infA = PlaceReady(ctx, 0, 0, FakeUnit("B497_TAU73_INFA", 2, 3, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B497_TAU73_VEH", 3, 5, 1, KwVehicle));
        var beast = PlaceReady(ctx, 0, 2, FakeUnit("B497_TAU73_BEAST", 3, 5, 0, KwBeast));
        var infB = PlaceReady(ctx, 0, 6, FakeUnit("B497_TAU73_INFB", 1, 4, 0, KwInfantry));
        var rem = PlaceReady(ctx, 0, 7, FakeUnit("B497_TAU73_REM_INF", 2, 2, 0, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var foeInf = PlaceReady(ctx, 1, 2, FakeUnit("B497_TAU73_FOE_INF", 2, 4, 1, KwInfantry));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(infA != null && veh != null && beast != null && infB != null && rem != null && hero0 != null && foeInf != null && hero1 != null, "pos.TAU73.setup", infA == null ? "null" : Full(infA));
        if (infA == null || veh == null || beast == null || infB == null || rem == null || hero0 == null || foeInf == null || hero1 == null) return;
        rem.IsRemnant = true;
        int aAtk0 = infA.Attack, aRng0 = infA.RangedAttack, aHp0 = infA.Health, bAtk0 = infB.Attack, bRng0 = infB.RangedAttack, bHp0 = infB.Health;
        string fVeh = Full(veh), fBeast = Full(beast), fRem = Full(rem), fHero0 = Full(hero0), fFoe = Full(foeInf), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
        R.Ok(code == RuleCodes.OK, "pos.TAU73.naturalPlay.targeted0AutoAll.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(infA.Attack == aAtk0 + 1 && infA.RangedAttack == aRng0 && infA.Armor == 0 && infA.Health == aHp0 && infA.MaxHealth == aHp0, "pos.TAU73.infa.melee+1.otherStatsUntouched", Stat(infA));
        R.Ok(infA.Has("stealth") && infA.KwValue("stealth") == 1 && RecOk(infA, "stealth", 1) && RecCount(infA, "stealth") == 1 && NoTemp(infA), "pos.TAU73.infa.stealth70.newRecordValue1.permanent", Stat(infA) + " | " + TraitDump(infA));
        R.Ok(infB.Attack == bAtk0 + 1 && infB.RangedAttack == bRng0 && infB.Armor == 0 && infB.Health == bHp0 && infB.MaxHealth == bHp0, "pos.TAU73.infb.melee+1.otherStatsUntouched", Stat(infB));
        R.Ok(infB.Has("stealth") && infB.KwValue("stealth") == 1 && RecOk(infB, "stealth", 1) && RecCount(infB, "stealth") == 1 && NoTemp(infB), "pos.TAU73.infb.stealth70.newRecordValue1.permanent", Stat(infB) + " | " + TraitDump(infB));
        R.Ok(Full(veh) == fVeh && Full(beast) == fBeast && Full(rem) == fRem && Full(hero0) == fHero0 && Full(foeInf) == fFoe && Full(hero1) == fHero1, "pos.TAU73.nonInfantryEnemyRemnantWarlordsUntouched", "veh=" + Full(veh) + " beast=" + Full(beast) + " rem=" + Full(rem) + " hero0=" + Full(hero0) + " foe=" + Full(foeInf) + " hero1=" + Full(hero1));
        R.Ok(!veh.Has("stealth") && !rem.Has("stealth") && !foeInf.Has("stealth") && !beast.Has("stealth") && !hero0.Has("stealth"), "pos.TAU73.noStealthOnExcluded", "veh=" + veh.Has("stealth") + " rem=" + rem.Has("stealth") + " foe=" + foeInf.Has("stealth") + " beast=" + beast.Has("stealth") + " hero0=" + hero0.Has("stealth"));
        R.Ok(ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.TAU73.paid2.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 4 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.TAU73.counters.exec1Steps2Buffed4.twoRowsAllTargets", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.TAU73.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string by0 = "原子引擎[AddStats]·TAU73·step0"; string by1 = "原子引擎[AddTrait]·TAU73·step1"; string byS = "原子引擎[AddStats+AddTrait]·TAU73·tactic";
        int i0 = LogIdx(ctx, ev0, by0); int i1 = LogIdx(ctx, ev0, by1); int iS = LogIdx(ctx, ev0, byS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.TAU73.logs.onlyThreeAtomicLinesInOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        int pa = L0.IndexOf("B497_TAU73_INFA", StringComparison.Ordinal); int pb = L0.IndexOf("B497_TAU73_INFB", StringComparison.Ordinal);
        R.Ok(L0.IndexOf(ShT10, StringComparison.Ordinal) >= 0 && L0.IndexOf("melee+1 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0
            && pa >= 0 && pb > pa && L0.IndexOf("Attack " + aAtk0 + "→" + (aAtk0 + 1), StringComparison.Ordinal) >= 0 && L0.IndexOf("Attack " + bAtk0 + "→" + (bAtk0 + 1), StringComparison.Ordinal) >= 0
            && L0.IndexOf("B497_TAU73_VEH", StringComparison.Ordinal) < 0 && L0.IndexOf("B497_TAU73_BEAST", StringComparison.Ordinal) < 0 && L0.IndexOf("B497_TAU73_REM_INF", StringComparison.Ordinal) < 0 && L0.IndexOf("B497_TAU73_FOE_INF", StringComparison.Ordinal) < 0 && L0.IndexOf("B497_HERO", StringComparison.Ordinal) < 0, "pos.TAU73.log.step0.melee1OnlyBothInfantry", L0);
        int qa = L1.IndexOf("B497_TAU73_INFA", StringComparison.Ordinal); int qb = L1.IndexOf("B497_TAU73_INFB", StringComparison.Ordinal);
        R.Ok(L1.IndexOf("AddTrait]·TAU73·step1", StringComparison.Ordinal) >= 0 && L1.IndexOf(ShT10, StringComparison.Ordinal) >= 0 && L1.IndexOf("永久 addTrait(3) stealth(70) traitValue=0（写入层数 1）", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 2/2 个目标", StringComparison.Ordinal) >= 0
            && qa >= 0 && qb > qa && L1.IndexOf("KwValue 0→1", StringComparison.Ordinal) >= 0 && L1.IndexOf("新挂 ✓", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B497_TAU73_VEH", StringComparison.Ordinal) < 0 && L1.IndexOf("B497_TAU73_BEAST", StringComparison.Ordinal) < 0 && L1.IndexOf("B497_TAU73_REM_INF", StringComparison.Ordinal) < 0 && L1.IndexOf("B497_TAU73_FOE_INF", StringComparison.Ordinal) < 0 && L1.IndexOf("B497_HERO", StringComparison.Ordinal) < 0, "pos.TAU73.log.step1.stealthOnlyBothInfantry", L1);
        R.Ok(LS.IndexOf("AddStats+AddTrait", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=4", StringComparison.Ordinal) >= 0, "pos.TAU73.log.summary", LS);
    }

    static void PosAm50Vehicle(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 5);
        var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B497_AM50_VEH", 3, 6, 1, KwVehicle));
        var otherAlly = PlaceReady(ctx, 0, 6, FakeUnit("B497_AM50_OTHER_INF", 2, 4, 1, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemyVeh = PlaceReady(ctx, 1, 1, FakeUnit("B497_AM50_ENEMY_VEH", 3, 6, 1, KwVehicle));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && otherAlly != null && hero0 != null && enemyVeh != null && hero1 != null, "pos.AM50veh.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherAlly == null || hero0 == null || enemyVeh == null || hero1 == null) return;
        int atk0 = chosen.Attack, rng0 = chosen.RangedAttack, arm0 = chosen.Armor, hp0 = chosen.Health, mhp0 = chosen.MaxHealth;
        string fOther = Full(otherAlly), fHero0 = Full(hero0), fEnemy = Full(enemyVeh), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
        R.Ok(code == RuleCodes.OK, "pos.AM50veh.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Has("blast") && chosen.KwValue("blast") == 3 && RecOk(chosen, "blast", 3) && RecCount(chosen, "blast") == 1, "pos.AM50veh.row0.blast350Value3.newRecordValue3", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(chosen.Armor == arm0 + 1 && chosen.Attack == atk0 && chosen.RangedAttack == rng0 && chosen.Health == hp0 && chosen.MaxHealth == mhp0 && chosen.IsAlive, "pos.AM50veh.row1.vehicleArmour+1.otherStatsUntouched", Stat(chosen));
        R.Ok(NoTemp(chosen), "pos.AM50veh.permanent.noTempBuff", TraitDump(chosen));
        R.Ok(Full(otherAlly) == fOther && Full(hero0) == fHero0 && Full(enemyVeh) == fEnemy && Full(hero1) == fHero1, "pos.AM50veh.onlyChosenAffected.notOtherVehicle", "other=" + Full(otherAlly) + " hero0=" + Full(hero0) + " enemyVeh=" + Full(enemyVeh) + " hero1=" + Full(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.AM50veh.paid3.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " discard=" + ctx.Players[0].Discard.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.AM50veh.counters.exec1Steps2Buffed2", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.AM50veh.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string by0 = "原子引擎[AddTrait]·AM50·step0"; string by1 = "原子引擎[AddStats]·AM50·step1"; string byS = "原子引擎[AddTrait+AddStats]·AM50·tactic";
        int i0 = LogIdx(ctx, ev0, by0); int i1 = LogIdx(ctx, ev0, by1); int iS = LogIdx(ctx, ev0, byS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.AM50veh.logs.onlyThreeAtomicLinesInOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT30, StringComparison.Ordinal) >= 0 && L0.IndexOf("永久 addTrait(3) blast(350) traitValue=3（写入层数 3）", StringComparison.Ordinal) >= 0 && L0.IndexOf("休眠属性 melee+0 ranged+0 仅入闸/投影、⛔不施加", StringComparison.Ordinal) >= 0
            && L0.IndexOf("B497_AM50_VEH", StringComparison.Ordinal) >= 0 && L0.IndexOf("KwValue 0→3", StringComparison.Ordinal) >= 0 && L0.IndexOf("记录 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("新挂 ✓", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L0.IndexOf("B497_AM50_OTHER_INF", StringComparison.Ordinal) < 0 && L0.IndexOf("B497_AM50_ENEMY_VEH", StringComparison.Ordinal) < 0, "pos.AM50veh.log.step0.blast3.new", L0);
        R.Ok(L1.IndexOf("AddStats]·AM50·step1", StringComparison.Ordinal) >= 0 && L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("melee+0 ranged+0 armour+1 health+0", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_AM50_VEH", StringComparison.Ordinal) >= 0
            && L1.IndexOf("Armour " + arm0 + "→" + (arm0 + 1), StringComparison.Ordinal) >= 0 && L1.IndexOf("Attack " + atk0 + "→" + atk0, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0
            && L1.IndexOf("B497_AM50_OTHER_INF", StringComparison.Ordinal) < 0 && L1.IndexOf("B497_AM50_ENEMY_VEH", StringComparison.Ordinal) < 0, "pos.AM50veh.log.step1.armour1.vehicleChosenOnly", L1);
        R.Ok(LS.IndexOf("AddTrait+AddStats", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=2", StringComparison.Ordinal) >= 0, "pos.AM50veh.log.summary", LS);
    }

    static void PosAm50NonVehicle(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 6);
        var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B497_AM50_INF", 3, 6, 1, KwInfantry));
        var vehicleAlly = PlaceReady(ctx, 0, 6, FakeUnit("B497_AM50_ALLY_VEH", 3, 5, 1, KwVehicle));
        var hero0 = ctx.Players[0].Warlord;
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && vehicleAlly != null && hero0 != null && hero1 != null, "pos.AM50inf.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || vehicleAlly == null || hero0 == null || hero1 == null) return;
        string fChosen = Full(chosen), fVeh = Full(vehicleAlly), fHero0 = Full(hero0), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
        R.Ok(code == RuleCodes.OK, "pos.AM50inf.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Attack == 3 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 6 && chosen.MaxHealth == 6 && chosen.Has("blast") && chosen.KwValue("blast") == 3 && RecOk(chosen, "blast", 3) && RecCount(chosen, "blast") == 1, "pos.AM50inf.nonVehicle.row0Only.blast3.noArmour", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(NoTemp(chosen), "pos.AM50inf.permanent.noTempBuff", TraitDump(chosen));
        R.Ok(Full(vehicleAlly) == fVeh && Full(hero0) == fHero0 && Full(hero1) == fHero1, "pos.AM50inf.otherVehicleAllyUntouched.ta90OnlyChosen", "vehAlly=" + Full(vehicleAlly) + " hero0=" + Full(hero0) + " hero1=" + Full(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.AM50inf.paid3.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.AM50inf.counters.exec1Steps2Buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.AM50inf.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM50·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·AM50·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_AM50_INF", StringComparison.Ordinal) >= 0 && L0.IndexOf("KwValue 0→3", StringComparison.Ordinal) >= 0, "pos.AM50inf.log.step0.blastApplied", L0);
        R.Ok(L1.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_AM50_INF", StringComparison.Ordinal) < 0 && L1.IndexOf("B497_AM50_ALLY_VEH", StringComparison.Ordinal) < 0, "pos.AM50inf.log.step1.zeroTargets.notLoggedChosenOrAllyVehicle", L1);
        R.Ok(LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0, "pos.AM50inf.log.summary", LS);
    }

    static void PosGof72Vehicle(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 7);
        var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B497_GOF72_VEH", 3, 6, 1, KwVehicle));
        var otherAlly = PlaceReady(ctx, 0, 6, FakeUnit("B497_GOF72_OTHER_INF", 2, 5, 1, KwInfantry));
        var hero0 = ctx.Players[0].Warlord;
        var enemyVeh = PlaceReady(ctx, 1, 1, FakeUnit("B497_GOF72_ENEMY_VEH", 3, 6, 1, KwVehicle));
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && otherAlly != null && hero0 != null && enemyVeh != null && hero1 != null, "pos.GOF72veh.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || otherAlly == null || hero0 == null || enemyVeh == null || hero1 == null) return;
        string fOther = Full(otherAlly), fHero0 = Full(hero0), fEnemy = Full(enemyVeh), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF72"), 1);
        R.Ok(code == RuleCodes.OK, "pos.GOF72veh.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Attack == 3 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 6 && chosen.MaxHealth == 6, "pos.GOF72veh.vehicle.chosenStatsUntouched.noMelee2", Stat(chosen));
        R.Ok(chosen.Has("bloodthirst") && chosen.KwValue("bloodthirst") == 1 && RecOk(chosen, "bloodthirst", 1) && RecCount(chosen, "bloodthirst") == 1 && NoTemp(chosen), "pos.GOF72veh.row0.bloodthirst220.newRecordValue1.permanent", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(!chosen.Has("bloodthirst") == false && RecCount(chosen, "blast") == 0, "pos.GOF72veh.onlyBloodThirstNoOtherTrait", TraitDump(chosen));
        R.Ok(Full(otherAlly) == fOther && Full(hero0) == fHero0 && Full(enemyVeh) == fEnemy && Full(hero1) == fHero1, "pos.GOF72veh.otherAlliesEnemiesWarlordsUntouched", "other=" + Full(otherAlly) + " hero0=" + Full(hero0) + " enemyVeh=" + Full(enemyVeh) + " hero1=" + Full(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.GOF72veh.paid3.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.GOF72veh.counters.exec1Steps2Buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.GOF72veh.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        string by0 = "原子引擎[AddTrait]·GOF72·step0"; string by1 = "原子引擎[AddStats]·GOF72·step1"; string byS = "原子引擎[AddTrait+AddStats]·GOF72·tactic";
        int i0 = LogIdx(ctx, ev0, by0); int i1 = LogIdx(ctx, ev0, by1); int iS = LogIdx(ctx, ev0, byS);
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.GOF72veh.logs.onlyThreeAtomicLinesInOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(L0.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L0.IndexOf("永久 addTrait(3) bloodthirst(220) traitValue=0（写入层数 1）", StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_GOF72_VEH", StringComparison.Ordinal) >= 0 && L0.IndexOf("KwValue 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("新挂 ✓", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_GOF72_OTHER_INF", StringComparison.Ordinal) < 0, "pos.GOF72veh.log.step0.bloodthirstVehicleOnly", L0);
        R.Ok(L1.IndexOf("AddStats]·GOF72·step1", StringComparison.Ordinal) >= 0 && L1.IndexOf(ShT90X, StringComparison.Ordinal) >= 0 && L1.IndexOf("melee+2 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_GOF72_VEH", StringComparison.Ordinal) < 0, "pos.GOF72veh.log.step1.excludeRaceRejectsVehicle.zeroTargets", L1);
        R.Ok(LS.IndexOf("AddTrait+AddStats", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0, "pos.GOF72veh.log.summary", LS);
    }

    static void PosGof72NonVehicle(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 8);
        var chosen = PlaceReady(ctx, 0, 1, FakeUnit("B497_GOF72_INF", 2, 5, 1, KwInfantry));
        var vehicleAlly = PlaceReady(ctx, 0, 6, FakeUnit("B497_GOF72_ALLY_VEH", 3, 5, 1, KwVehicle));
        var hero0 = ctx.Players[0].Warlord;
        var hero1 = ctx.Players[1].Warlord;
        R.Ok(chosen != null && vehicleAlly != null && hero0 != null && hero1 != null, "pos.GOF72inf.setup", chosen == null ? "null" : Stat(chosen));
        if (chosen == null || vehicleAlly == null || hero0 == null || hero1 == null) return;
        string fVeh = Full(vehicleAlly), fHero0 = Full(hero0), fHero1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "GOF72"), 1);
        R.Ok(code == RuleCodes.OK, "pos.GOF72inf.naturalPlay.OK", "code=" + code + " " + Tail(ctx, ev0));
        R.Ok(chosen.Attack == 4 && chosen.RangedAttack == 1 && chosen.Armor == 0 && chosen.Health == 5 && chosen.MaxHealth == 5, "pos.GOF72inf.nonVehicle.melee+2.otherStatsUntouched", Stat(chosen));
        R.Ok(!chosen.Has("bloodthirst") && RecCount(chosen, "bloodthirst") == 0 && chosen.KwValue("bloodthirst") == 0 && NoTemp(chosen), "pos.GOF72inf.nonVehicle.noBloodThirst", Stat(chosen) + " | " + TraitDump(chosen));
        R.Ok(Full(vehicleAlly) == fVeh && Full(hero0) == fHero0 && Full(hero1) == fHero1, "pos.GOF72inf.allyVehicleAndWarlordsUntouched.ta90OnlyChosen", "allyVeh=" + Full(vehicleAlly) + " hero0=" + Full(hero0) + " hero1=" + Full(hero1));
        R.Ok(ctx.Players[0].Energy == e0 - 3 && ctx.Players[0].Hand.Count == 0 && ctx.Players[0].Discard.Count == 1, "pos.GOF72inf.paid3.leftHandToDiscard", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count);
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0, "pos.GOF72inf.counters.exec1Steps2Buffed1", Counters());
        R.Ok(ctx.RandomNumbersIndex == ri0, "pos.GOF72inf.noRngConsumed", "rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GOF72·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF72·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·GOF72·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && CountLog(ctx, ev0, "原子引擎[") == 3, "pos.GOF72inf.logs.onlyThreeAtomicLinesInOrder", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
        R.Ok(L0.IndexOf(ShT90, StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && L0.IndexOf("B497_GOF72_INF", StringComparison.Ordinal) < 0 && L0.IndexOf("B497_GOF72_ALLY_VEH", StringComparison.Ordinal) < 0, "pos.GOF72inf.log.step0.includeVehicleRejectsNonVehicle.zeroTargets", L0);
        R.Ok(L1.IndexOf("AddStats]·GOF72·step1", StringComparison.Ordinal) >= 0 && L1.IndexOf(ShT90X, StringComparison.Ordinal) >= 0 && L1.IndexOf("melee+2 ranged+0 armour+0 health+0", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_GOF72_INF", StringComparison.Ordinal) >= 0
            && L1.IndexOf("Attack 2→4", StringComparison.Ordinal) >= 0 && L1.IndexOf("RangedAttack 1→1", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("B497_GOF72_ALLY_VEH", StringComparison.Ordinal) < 0, "pos.GOF72inf.log.step1.excludeRaceAcceptsNonVehicle.melee2", L1);
        R.Ok(LS.IndexOf("buffHits=1", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0, "pos.GOF72inf.log.summary", LS);
    }

    // ==================================================================================================
    //  EDGE
    // ==================================================================================================
    static void EdgeTau73NoFriendlyInfantry(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 11);
        var veh = PlaceReady(ctx, 0, 0, FakeUnit("B497_E_TAU_NONE_VEH", 3, 5, 1, KwVehicle));
        var beast = PlaceReady(ctx, 0, 1, FakeUnit("B497_E_TAU_NONE_BEAST", 3, 5, 0, KwBeast));
        var foeInf = PlaceReady(ctx, 1, 0, FakeUnit("B497_E_TAU_NONE_FOEINF", 2, 3, 1, KwInfantry));
        var hero0 = ctx.Players[0].Warlord; var hero1 = ctx.Players[1].Warlord;
        R.Ok(veh != null && beast != null && foeInf != null && hero0 != null && hero1 != null, "edge.TAU73.none.setup", veh == null ? "null" : Full(veh));
        if (veh == null || beast == null || foeInf == null || hero0 == null || hero1 == null) return;
        string fV = Full(veh), fB = Full(beast), fF = Full(foeInf), fH0 = Full(hero0), fH1 = Full(hero1);
        int e0 = ctx.Players[0].Energy; int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
        R.Ok(code == RuleCodes.OK && Full(veh) == fV && Full(beast) == fB && Full(foeInf) == fF && Full(hero0) == fH0 && Full(hero1) == fH1, "edge.TAU73.none.claimedNaturalNoStateChange", "code=" + code + " veh=" + Full(veh) + " beast=" + Full(beast) + " foe=" + Full(foeInf));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.TAU73.none.counters.exec1Steps2Buffed0Declined1", Counters());
        R.Ok(ctx.Players[0].Energy == e0 - 2 && ctx.Players[0].Hand.Count == 0 && ctx.RandomNumbersIndex == ri0, "edge.TAU73.none.paid2.leftHand.noRng", "energy " + e0 + "→" + ctx.Players[0].Energy + " hand=" + ctx.Players[0].Hand.Count + " rng " + ri0 + "→" + ctx.RandomNumbersIndex);
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU73·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU73·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·TAU73·tactic");
        string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
        R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && L0.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("（目标表为空）", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0 && LS.IndexOf("2 步", StringComparison.Ordinal) >= 0, "edge.TAU73.none.logsBothRowsZeroTargets.summaryBuffHits0", L0 + " || " + L1 + " || " + LS);
    }

    static void EdgeTau73RealCards(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var realInf = Get(pool, "ASH62"); var realVeh = Get(pool, "ASH81");
        R.Ok(realInf != null && realVeh != null && realInf.KeywordId == KwInfantry && realVeh.KeywordId == KwVehicle && realInf.IsUnit && realVeh.IsUnit && !realInf.IsUnit.Equals(false) && realInf.Type == "unit" && realVeh.Type == "unit", "edge.TAU73.real.premiseKeywordColumn", realInf == null ? "null" : realInf.Id + " kw=" + realInf.KeywordId + " / " + (realVeh == null ? "null" : realVeh.Id + " kw=" + realVeh.KeywordId));
        if (realInf == null || realVeh == null) return;
        var ctx = Ctx(pool, SeedBase + 12);
        var inf = PlaceReady(ctx, 0, 0, realInf); var veh = PlaceReady(ctx, 0, 1, realVeh);
        if (inf == null || veh == null) { R.Ok(false, "edge.TAU73.real.setup", "null"); return; }
        int iAtk0 = inf.Attack, iRng0 = inf.RangedAttack, iHp0 = inf.Health, vAtk0 = veh.Attack, vRng0 = veh.RangedAttack; string fVeh = Full(veh);
        int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
        R.Ok(code == RuleCodes.OK && inf.Attack == iAtk0 + 1 && inf.RangedAttack == iRng0 && inf.Health == iHp0 && inf.Has("stealth") && inf.KwValue("stealth") == 1 && RecOk(inf, "stealth", 1) && RecCount(inf, "stealth") == 1, "edge.TAU73.real.infantryCardASH62.buffed+1AndStealth", "code=" + code + " " + Full(inf));
        R.Ok(veh.Attack == vAtk0 && veh.RangedAttack == vRng0 && Full(veh) == fVeh && !veh.Has("stealth") && !veh.Has("concussive"), "edge.TAU73.real.vehicleCardASH81Excluded", Full(veh));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 2 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.TAU73.real.countersBuffed2.noRng", Counters() + " " + Tail(ctx, ev0));
    }

    static void EdgeAm50Ta30Unfiltered(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 敌方 Vehicle：ta30 row0 不筛仍施加 blast3；ta90 row1 要 friendly ⇒ 不 qualified，不加甲。
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 13);
        var enemyVeh = PlaceReady(ctx, 1, 2, FakeUnit("B497_E_AM50_ENEMYVEH", 3, 6, 1, KwVehicle));
        if (enemyVeh == null) { R.Ok(false, "edge.AM50.enemyVehicle.setup", "null"); return; }
        string f0 = Full(enemyVeh); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
        int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), enemyVeh, out fired);
        R.Ok(claimed && fired == 1 && enemyVeh.Has("blast") && enemyVeh.KwValue("blast") == 3 && RecOk(enemyVeh, "blast", 3) && enemyVeh.Armor == 0 && enemyVeh.Attack == 3 && enemyVeh.Health == 6, "edge.AM50.enemyVehicle.ta30Row0StillBlast3.ta90Row1NoArmour", "claimed=" + claimed + " fired=" + fired + " " + Full(enemyVeh));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0 && Full(enemyVeh) != f0, "edge.AM50.enemyVehicle.counters", Counters());
        int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM50·step1");
        R.Ok(i0 >= 0 && i1 > i0 && ctx.Events[i0].IndexOf("B497_E_AM50_ENEMYVEH", StringComparison.Ordinal) >= 0 && ctx.Events[i0].IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0 && ctx.Events[i1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && ctx.Events[i1].IndexOf("B497_E_AM50_ENEMYVEH", StringComparison.Ordinal) < 0, "edge.AM50.enemyVehicle.logs", (i0 >= 0 ? ctx.Events[i0] : "") + " || " + (i1 >= 0 ? ctx.Events[i1] : Tail(ctx, ev0)));

        // 己方督军 chosen：ta30 不筛，blast3 照挂到督军；ta90 includeHero=0/includeMinions=1 ⇒ row1 0 目标，不加甲。
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 14);
        var hero0 = ctx2.Players[0].Warlord; if (hero0 == null) { R.Ok(false, "edge.AM50.ownWarlord.setup", "null"); return; }
        int hArm0 = hero0.Armor; int hAtk0 = hero0.Attack; string hf0 = Full(hero0); int e2 = ctx2.Events.Count;
        int f2; bool c2 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx2, 0, Get(pool, "AM50"), hero0, out f2);
        R.Ok(c2 && f2 == 1 && hero0.Has("blast") && hero0.KwValue("blast") == 3 && RecOk(hero0, "blast", 3) && hero0.Armor == hArm0 && hero0.Attack == hAtk0, "edge.AM50.ownWarlord.ta30GivesBlast3.row1ExcludesHero", "claimed=" + c2 + " fired=" + f2 + " " + Full(hero0));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0 && Full(hero0) != hf0, "edge.AM50.ownWarlord.counters", Counters());
        int j1 = LogIdx(ctx2, e2, "原子引擎[AddStats]·AM50·step1");
        R.Ok(j1 >= 0 && ctx2.Events[j1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && ctx2.Events[j1].IndexOf("B497_HERO0", StringComparison.Ordinal) < 0, "edge.AM50.ownWarlord.step1ZeroTargetsHeroNotListed", j1 >= 0 ? ctx2.Events[j1] : Tail(ctx2, e2));

        // 敌方督军 chosen：同上 ta30 照挂；ta90 enemyUnits=0/friendlyUnits=1 拒。
        ResetMine();
        var ctx3 = Ctx(pool, SeedBase + 15);
        var hero1 = ctx3.Players[1].Warlord; if (hero1 == null) { R.Ok(false, "edge.AM50.enemyWarlord.setup", "null"); return; }
        int h1Arm0 = hero1.Armor; string hf1 = Full(hero1);
        int f3; bool c3 = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx3, 0, Get(pool, "AM50"), hero1, out f3);
        R.Ok(c3 && f3 == 1 && hero1.Has("blast") && hero1.KwValue("blast") == 3 && RecOk(hero1, "blast", 3) && hero1.Armor == h1Arm0 && Full(hero1) != hf1, "edge.AM50.enemyWarlord.ta30GivesBlast3.row1NoArmour", "claimed=" + c3 + " fired=" + f3 + " " + Full(hero1));
        R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0, "edge.AM50.enemyWarlord.counters", Counters());
    }

    static void EdgeAm50RemnantDeadNull(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 友方 Vehicle 残骸：row0 T30 入选但 TbApplyTrait 既有残骸闸拒 bt3；row1 ta90 includeRemnants=0 不入池 ⇒ 0 生效 declined1。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 16);
            var rem = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_AM50_REM_VEH", 3, 6, 1, KwVehicle)); if (rem == null) { R.Ok(false, "edge.AM50.remnant.setup", "null"); return; }
            rem.IsRemnant = true; string f0 = Full(rem); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), rem, out fired);
            R.Ok(claimed && fired == 0 && Full(rem) == f0 && !rem.Has("blast") && rem.Armor == 0, "edge.AM50.remnant.claimedZeroAppliedZeroState", "claimed=" + claimed + " fired=" + fired + " " + Full(rem));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.AM50.remnant.counters.exec1Steps2Buffed0Declined1", Counters());
            int iRef = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0：'B497_E_AM50_REM_VEH' 是残骸"); int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0：组合步骤 0/2"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM50·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·AM50·tactic");
            string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
            R.Ok(iRef >= 0 && i0 > iRef && L0.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("残骸", StringComparison.Ordinal) >= 0 && L0.IndexOf("✗未生效", StringComparison.Ordinal) >= 0 && i1 > i0 && L1.IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && iS > i1 && LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0, "edge.AM50.remnant.logs.traitRejectedByRemnantGate", "iRef=" + iRef + " i0=" + i0 + " L0=" + L0 + " || " + L1 + " || " + LS);
        }
        // 已死（Health=0 仍在盘）chosen：row0 T30 入选但 TbApplyTrait 存活闸拒；row1 Matches 仍把 chosen 入池（原版筛不看死活），施加时 ScbApplyAddStats 存活闸拒 ⇒ 0 生效 declined1。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 17);
            var dead = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_AM50_DEAD_VEH", 3, 6, 1, KwVehicle)); if (dead == null) { R.Ok(false, "edge.AM50.dead.setup", "null"); return; }
            dead.Health = 0; string f0 = Full(dead); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), dead, out fired);
            R.Ok(claimed && fired == 0 && Full(dead) == f0 && dead.Armor == 0 && dead.Health == 0 && !dead.Has("blast"), "edge.AM50.dead.claimedZeroAppliedZeroState", "claimed=" + claimed + " fired=" + fired + " " + Full(dead));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.AM50.dead.counters.exec1Steps2Buffed0Declined1", Counters());
            int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM50·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·AM50·tactic");
            string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
            R.Ok(i0 >= 0 && L0.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("已死", StringComparison.Ordinal) >= 0 && L0.IndexOf("✗未生效", StringComparison.Ordinal) >= 0 && i1 > i0 && L1.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("已死", StringComparison.Ordinal) >= 0 && L1.IndexOf("Armour 0→0", StringComparison.Ordinal) >= 0 && L1.IndexOf("✗未生效", StringComparison.Ordinal) >= 0
                && iS > i1 && LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0, "edge.AM50.dead.logs.bothPrimitivesRejectDead", L0 + " || " + L1 + " || " + LS);
        }
        // chosen=null：ta30/ta90 都建空表，仍认领 ⇒ exec1 steps2 buffed0 declined1；零状态零随机。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 18);
            var ally = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_AM50_BYSTANDER_VEH", 3, 6, 1, KwVehicle)); if (ally == null) { R.Ok(false, "edge.AM50.null.setup", "null"); return; }
            string f0 = Full(ally); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM50"), null, out fired);
            R.Ok(claimed && fired == 0 && Full(ally) == f0 && ctx.RandomNumbersIndex == ri0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Applied == 0 && Stunned == 0 && Drift == 0, "edge.AM50.null.claimedDeclinedNoStateNoRng.friendlyVehicleNotAutoPicked", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " " + Full(ally));
            int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM50·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·AM50·tactic");
            R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && ctx.Events[i0].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && ctx.Events[i1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && ctx.Events[iS].IndexOf("buffHits=0", StringComparison.Ordinal) >= 0, "edge.AM50.null.logsBothZero.summary", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
        }
    }

    static void EdgeAm45RemnantAndPickBoundary(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 友方残骸 chosen：row0 T30 入选，但 ScbApplyAddStats 残骸闸（只收带 healthChange）拒纯 stats；row1 TbApplyTrait 残骸闸拒 bt3 ⇒ 0 生效 declined1 零状态。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 19);
            var rem = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_AM45_REM", 2, 3, 1, KwInfantry)); if (rem == null) { R.Ok(false, "edge.AM45.remnant.setup", "null"); return; }
            rem.IsRemnant = true; string f0 = Full(rem); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "AM45"), rem, out fired);
            R.Ok(claimed && fired == 0 && Full(rem) == f0 && rem.Attack == 2 && rem.RangedAttack == 1 && rem.Has("concussive") == false, "edge.AM45.remnant.claimedZeroAppliedZeroState.statsRowRejectedNoHealthChange.traitRowRejectedBt3", "claimed=" + claimed + " fired=" + fired + " " + Full(rem));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.AM45.remnant.counters.exec1Steps2Buffed0Declined1", Counters());
            int iRefStats = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM45·step0：'B497_E_AM45_REM' 是残骸"); int i0 = LogIdx(ctx, ev0, "原子引擎[AddStats]·AM45·step0：组合步骤 0/2"); int iRefTrait = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM45·step1：'B497_E_AM45_REM' 是残骸"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM45·step1：组合步骤 1/2"); int iS = LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·AM45·tactic");
            string L0 = i0 >= 0 ? ctx.Events[i0] : ""; string L1 = i1 >= 0 ? ctx.Events[i1] : ""; string LS = iS >= 0 ? ctx.Events[iS] : "";
            R.Ok(iRefStats >= 0 && i0 > iRefStats && ctx.Events[iRefStats].IndexOf("只收带 healthChange 的 addStats", StringComparison.Ordinal) >= 0 && L0.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L0.IndexOf("✗未生效", StringComparison.Ordinal) >= 0 && iRefTrait > i0 && i1 > iRefTrait && L1.IndexOf("生效 0/1 个目标", StringComparison.Ordinal) >= 0 && L1.IndexOf("✗未生效", StringComparison.Ordinal) >= 0 && iS > i1 && LS.IndexOf("buffHits=0", StringComparison.Ordinal) >= 0,
                "edge.AM45.remnant.logs.bothPrimitivesRefuseWithReason", "iRefStats=" + iRefStats + " i0=" + i0 + " iRefTrait=" + iRefTrait + " i1=" + i1 + " " + L0 + " || " + L1 + " || " + LS);
        }
        // 自然手牌路径的选靶预检边界：AM45 旧文本 spec=troop/own，PlayCard 指到督军格(slot4) 被既有 CanPlayTactic 拒（code≠OK），不扣费不离手、原子零计数零状态。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 20);
            var hero0 = ctx.Players[0].Warlord; string f0 = Full(hero0); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM45"), BoardSpec.WarlordSlot);
            R.Ok(code != RuleCodes.OK && code == RuleCodes.ErrNoTargetAvailable && Full(hero0) == f0 && ctx.Players[0].Hand.Count == 1 && ctx.Players[0].Energy == 20 && ZeroCounts() && ctx.RandomNumbersIndex == ri0, "edge.AM45.naturalWarlordSlotRejectedByExistingCanPlayTactic.noCharge.noAtom", "code=" + code + " hand=" + ctx.Players[0].Hand.Count + " energy=" + ctx.Players[0].Energy + " " + Counters());
        }
    }

    static void EdgeTraitRepeatAndPermanent(OwnerAssertReporter R, List<CardDef> pool)
    {
        // SOR40 同目标第二次：TbApplyTrait → ApplyTraitEffect 既有合并（同 trait 同刻同记录累加）→ shield/vanguard 记录各仍 1 条、TraitValue/KwValue 1→2。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 21);
            var t = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_SOR_REPEAT", 2, 5, 1, KwInfantry)); if (t == null) { R.Ok(false, "edge.SOR40.repeat.setup", "null"); return; }
            int code1 = PlayTacticFromHand(ctx, Get(pool, "SOR40"), 2);
            R.Ok(code1 == RuleCodes.OK && t.Has("shield") && t.KwValue("shield") == 1 && t.Has("vanguard") && t.KwValue("vanguard") == 1 && RecOk(t, "shield", 1) && RecOk(t, "vanguard", 1) && NoTemp(t), "edge.SOR40.repeat.first.shield1.vanguard1", Full(t));
            int ev1 = ctx.Events.Count;
            int code2 = PlayTacticFromHand(ctx, Get(pool, "SOR40"), 2);
            R.Ok(code2 == RuleCodes.OK && t.Attack == 2 && t.RangedAttack == 1 && t.Armor == 0 && t.Health == 5 && t.MaxHealth == 5, "edge.SOR40.repeat.second.statsStillUntouched", "code=" + code2 + " " + Stat(t));
            R.Ok(t.Has("shield") && t.KwValue("shield") == 2 && RecOk(t, "shield", 2) && RecCount(t, "shield") == 1 && t.Has("vanguard") && t.KwValue("vanguard") == 2 && RecOk(t, "vanguard", 2) && RecCount(t, "vanguard") == 1 && t.TraitEffects.Count == 2 && NoTemp(t), "edge.SOR40.repeat.second.mergedSameRecords.value2Each", Full(t));
            R.Ok(Exec == 2 && Steps == 4 && Buffed == 4 && Declined == 0 && Drift == 0, "edge.SOR40.repeat.counters.exec2Steps4Buffed4", Counters());
            int s0 = LogIdx(ctx, ev1, "原子引擎[AddTrait]·SOR40·step0"); int s1 = LogIdx(ctx, ev1, "原子引擎[AddTrait]·SOR40·step1");
            string L0 = s0 >= 0 ? ctx.Events[s0] : ""; string L1 = s1 >= 0 ? ctx.Events[s1] : "";
            R.Ok(s0 >= 0 && s1 > s0 && L0.IndexOf("KwValue 1→2", StringComparison.Ordinal) >= 0 && L0.IndexOf("记录 1→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("已有→并入已有记录合并 ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("KwValue 1→2", StringComparison.Ordinal) >= 0 && L1.IndexOf("记录 1→1", StringComparison.Ordinal) >= 0 && L1.IndexOf("已有→并入已有记录合并 ✓", StringComparison.Ordinal) >= 0, "edge.SOR40.repeat.second.logs.mergedNotNew", L0 + " || " + L1);
            // 永久：走生产 EndTurn→BeginTurn 两拍（对方回合开始、己方下回合开始），属性与两条记录/层数保持。
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); bool a1 = ctx.Active == 1;
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); bool b1 = t.Has("shield") && t.KwValue("shield") == 2 && t.Has("vanguard") && t.KwValue("vanguard") == 2 && RecOk(t, "shield", 2) && RecOk(t, "vanguard", 2) && RecCount(t, "shield") == 1 && RecCount(t, "vanguard") == 1 && NoTemp(t) && t.TraitEffects.Count == 2 && t.Attack == 2;
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); bool a2 = ctx.Active == 0;
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); bool b2 = t.Has("shield") && t.KwValue("shield") == 2 && t.Has("vanguard") && t.KwValue("vanguard") == 2 && RecOk(t, "shield", 2) && RecOk(t, "vanguard", 2) && RecCount(t, "shield") == 1 && RecCount(t, "vanguard") == 1 && NoTemp(t) && t.TraitEffects.Count == 2 && t.Attack == 2 && t.Health == 5;
            R.Ok(a1 && b1 && a2 && b2, "edge.SOR40.permanent.survivesOpponentAndOwnNextTurnStart", "a1=" + a1 + " b1=" + b1 + " a2=" + a2 + " b2=" + b2 + " " + Full(t));
        }
        // AM50 同 Vehicle 第二次：blast 数值词既有 add 叠加 3→6（同记录 1 条）、护甲再 +1（1→2）；永久无 TempBuff。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 22);
            var t = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_AM50_REPEAT", 3, 6, 1, KwVehicle)); if (t == null) { R.Ok(false, "edge.AM50.repeat.setup", "null"); return; }
            int code1 = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
            R.Ok(code1 == RuleCodes.OK && t.KwValue("blast") == 3 && RecOk(t, "blast", 3) && t.Armor == 1 && NoTemp(t), "edge.AM50.repeat.first.blast3.armour1", Full(t));
            int ev1 = ctx.Events.Count;
            int code2 = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
            R.Ok(code2 == RuleCodes.OK && t.KwValue("blast") == 6 && RecOk(t, "blast", 6) && RecCount(t, "blast") == 1 && t.TraitEffects.Count == 1 && t.Armor == 2 && t.Attack == 3 && t.RangedAttack == 1 && t.Health == 6, "edge.AM50.repeat.second.blastStacks3to6.sameRecord.armour1to2", "code=" + code2 + " " + Full(t));
            R.Ok(NoTemp(t) && Exec == 2 && Steps == 4 && Buffed == 4 && Declined == 0 && Drift == 0, "edge.AM50.repeat.countersAndPermanent", Counters() + " " + Full(t));
            int s0 = LogIdx(ctx, ev1, "原子引擎[AddTrait]·AM50·step0"); int s1 = LogIdx(ctx, ev1, "原子引擎[AddStats]·AM50·step1");
            string L0 = s0 >= 0 ? ctx.Events[s0] : ""; string L1 = s1 >= 0 ? ctx.Events[s1] : "";
            R.Ok(s0 >= 0 && s1 > s0 && L0.IndexOf("KwValue 3→6", StringComparison.Ordinal) >= 0 && L0.IndexOf("记录 1→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("已有→并入已有记录合并 ✓", StringComparison.Ordinal) >= 0 && L1.IndexOf("Armour 1→2", StringComparison.Ordinal) >= 0 && L1.IndexOf("armour+1", StringComparison.Ordinal) >= 0 && L1.IndexOf("生效 1/1 个目标", StringComparison.Ordinal) >= 0, "edge.AM50.repeat.second.logs.blastMerged.armourAgain", L0 + " || " + L1);
        }
        // AM50 目标已有卡面/关键词账 blast 1（无 TraitEffectRecord）：新记录 traitValue=3、总 KwValue=1+3=4（GetCurrentTraitValueWithModifiers 口径：默认+记录）；护甲仍 0→1。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 23);
            var t = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_AM50_BASEBLAST", 3, 6, 1, KwVehicle)); if (t == null) { R.Ok(false, "edge.AM50.baseBlast.setup", "null"); return; }
            t.AddKeyword("blast", 1);
            R.Ok(t.KwValue("blast") == 1 && RecCount(t, "blast") == 0, "edge.AM50.baseBlast.premiseBaseKeyword1NoRecord", Full(t));
            int ev0 = ctx.Events.Count;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
            R.Ok(code == RuleCodes.OK && t.KwValue("blast") == 4 && RecOk(t, "blast", 3) && RecCount(t, "blast") == 1 && t.Armor == 1 && NoTemp(t), "edge.AM50.baseBlast.blast3RecordOnTopOfBase1.totalKwValue4.armour1", "code=" + code + " " + Full(t));
            int s0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0"); string L0 = s0 >= 0 ? ctx.Events[s0] : "";
            R.Ok(s0 >= 0 && L0.IndexOf("KwValue 1→4", StringComparison.Ordinal) >= 0 && L0.IndexOf("记录 0→1", StringComparison.Ordinal) >= 0 && L0.IndexOf("已有→新挂记录叠加 ✓", StringComparison.Ordinal) >= 0 && Exec == 1 && Steps == 2 && Buffed == 2, "edge.AM50.baseBlast.log.recordNewStackedOnBaseKeyword", L0 + " " + Counters());
        }
        // AM45 永久：两拍后近战/远程仍各 +2（非 +4）、concussive 仍在且仅 1 层 1 记录。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 24);
            var t = PlaceReady(ctx, 0, 2, FakeUnit("B497_E_AM45_PERM", 3, 4, 1, KwInfantry)); if (t == null) { R.Ok(false, "edge.AM45.perm.setup", "null"); return; }
            PlayTacticFromHand(ctx, Get(pool, "AM45"), 2);
            bool p0 = t.Attack == 5 && t.RangedAttack == 3 && t.Has("concussive") && t.KwValue("concussive") == 1 && RecOk(t, "concussive", 1) && RecCount(t, "concussive") == 1 && NoTemp(t);
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); bool a1 = ctx.Active == 1;
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); bool p1 = t.Attack == 5 && t.RangedAttack == 3 && t.Has("concussive") && t.KwValue("concussive") == 1 && RecOk(t, "concussive", 1) && RecCount(t, "concussive") == 1 && NoTemp(t);
            RuleCore.EndTurn(ctx); RuleCore.PumpActionQueues(ctx); bool a2 = ctx.Active == 0;
            RuleCore.BeginTurn(ctx); RuleCore.PumpActionQueues(ctx); bool p2 = t.Attack == 5 && t.RangedAttack == 3 && t.Has("concussive") && t.KwValue("concussive") == 1 && RecOk(t, "concussive", 1) && RecCount(t, "concussive") == 1 && NoTemp(t) && t.Armor == 0 && t.Health == 4 && t.MaxHealth == 4;
            R.Ok(p0 && a1 && p1 && a2 && p2, "edge.AM45.permanent.survivesOpponentAndOwnNextTurnStart.statsStay+2", "p0=" + p0 + " a1=" + a1 + " p1=" + p1 + " a2=" + a2 + " p2=" + p2 + " " + Full(t));
        }
    }

    static void EdgeGof72OtherTargets(OwnerAssertReporter R, List<CardDef> pool)
    {
        // 敌方 Vehicle：row0 friendly 闸拒；row1 excludeRace（排除 Vehicle）+ friendly 闸双拒 ⇒ 空表空表 declined1 零状态。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 25);
            var e = PlaceReady(ctx, 1, 1, FakeUnit("B497_E_GOF72_ENEMYVEH", 3, 6, 1, KwVehicle)); if (e == null) { R.Ok(false, "edge.GOF72.enemyVehicle.setup", "null"); return; }
            string f0 = Full(e); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), e, out fired);
            R.Ok(claimed && fired == 0 && Full(e) == f0 && !e.Has("bloodthirst") && e.Attack == 3, "edge.GOF72.enemyVehicle.claimedDeclinedZeroState", "claimed=" + claimed + " fired=" + fired + " " + Full(e));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.GOF72.enemyVehicle.counters", Counters());
            int i0 = LogIdx(ctx, ev0, "原子引擎[AddTrait]·GOF72·step0"); int i1 = LogIdx(ctx, ev0, "原子引擎[AddStats]·GOF72·step1"); int iS = LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·GOF72·tactic");
            R.Ok(i0 >= 0 && i1 > i0 && iS > i1 && ctx.Events[i0].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && ctx.Events[i1].IndexOf("生效 0/0 个目标", StringComparison.Ordinal) >= 0 && ctx.Events[iS].IndexOf("buffHits=0", StringComparison.Ordinal) >= 0, "edge.GOF72.enemyVehicle.logs", "i0=" + i0 + " i1=" + i1 + " iS=" + iS + " " + Tail(ctx, ev0));
        }
        // 己方督军（非 Vehicle 的 Hero）：两行 includeMinions=1/includeHero=0 ⇒ 均不入池 declined1 零状态。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 26);
            var h = ctx.Players[0].Warlord; if (h == null) { R.Ok(false, "edge.GOF72.warlord.setup", "null"); return; }
            string f0 = Full(h);
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), h, out fired);
            R.Ok(claimed && fired == 0 && Full(h) == f0 && !h.Has("bloodthirst") && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1, "edge.GOF72.ownWarlordHero.ta90IncludeMinionsOnlyBothRowsDecline", "claimed=" + claimed + " fired=" + fired + " " + Full(h) + " " + Counters());
        }
        // 友方非 Vehicle 残骸部队：row0 kw10 不含残骸；row1 includeRemnants=0 剔残骸 ⇒ 两行空 declined1 零状态。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 27);
            var rem = PlaceReady(ctx, 0, 3, FakeUnit("B497_E_GOF72_REM_INF", 2, 3, 1, KwInfantry)); if (rem == null) { R.Ok(false, "edge.GOF72.remnant.setup", "null"); return; }
            rem.IsRemnant = true; string f0 = Full(rem);
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), rem, out fired);
            R.Ok(claimed && fired == 0 && Full(rem) == f0 && rem.Attack == 2 && !rem.Has("bloodthirst") && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1, "edge.GOF72.friendlyRemnantInfantry.claimedDeclinedZeroState", "claimed=" + claimed + " fired=" + fired + " " + Full(rem) + " " + Counters());
        }
        // chosen=null：两行 ta90 都空表 declined1 零状态零随机。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 28);
            var allyVeh = PlaceReady(ctx, 0, 1, FakeUnit("B497_E_GOF72_BYSTANDER_VEH", 3, 6, 1, KwVehicle)); if (allyVeh == null) { R.Ok(false, "edge.GOF72.null.setup", "null"); return; }
            string f0 = Full(allyVeh); int ri0 = ctx.RandomNumbersIndex;
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, "GOF72"), null, out fired);
            R.Ok(claimed && fired == 0 && Full(allyVeh) == f0 && ctx.RandomNumbersIndex == ri0 && Exec == 1 && Steps == 2 && Buffed == 0 && Declined == 1, "edge.GOF72.null.claimedDeclined.noAutoPick", "claimed=" + claimed + " fired=" + fired + " " + Full(allyVeh) + " " + Counters());
        }
        // 真实卡池：ASH62 Dire Avenger（raw keyword=5 Infantry，非 Vehicle）→ 得 +2 近战、不挂 bloodthirst；ASH81 Bright Lance Vyper（raw keyword=10 Vehicle）→ 得 bloodthirst、不加近战。
        {
            ResetMine();
            var ctx = Ctx(pool, SeedBase + 29);
            var realInf = Get(pool, "ASH62"); var realVeh = Get(pool, "ASH81");
            var inf = PlaceReady(ctx, 0, 0, realInf); var veh = PlaceReady(ctx, 0, 1, realVeh);
            if (inf == null || veh == null) { R.Ok(false, "edge.GOF72.real.setup", "null"); return; }
            int iAtk0 = inf.Attack, iArm0 = inf.Armor; string fVeh0 = Full(veh);
            int ev0 = ctx.Events.Count;
            // 从真手牌自然出牌：目标格 slot0 = 真实非 Vehicle 步兵 ASH62
            int code = PlayTacticFromHand(ctx, Get(pool, "GOF72"), 0);
            R.Ok(code == RuleCodes.OK && inf.Attack == iAtk0 + 2 && inf.Armor == iArm0 && !inf.Has("bloodthirst") && RecCount(inf, "bloodthirst") == 0 && Full(veh) == fVeh0, "edge.GOF72.real.naturalChosenASH62Infantry.melee+2.noBloodThirst.vehicleAllyUntouched", "code=" + code + " inf=" + Full(inf) + " veh=" + Full(veh));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0, "edge.GOF72.real.infChosen.counters", Counters() + " " + Tail(ctx, ev0));
            ResetMine();
            var ctx2 = Ctx(pool, SeedBase + 30);
            var inf2 = PlaceReady(ctx2, 0, 0, Get(pool, "ASH62")); var veh2 = PlaceReady(ctx2, 0, 1, Get(pool, "ASH81"));
            if (inf2 == null || veh2 == null) { R.Ok(false, "edge.GOF72.real2.setup", "null"); return; }
            int vAtk0 = veh2.Attack, vRng0 = veh2.RangedAttack; string fInf0 = Full(inf2);
            int code2 = PlayTacticFromHand(ctx2, Get(pool, "GOF72"), 1);
            R.Ok(code2 == RuleCodes.OK && veh2.Attack == vAtk0 && veh2.RangedAttack == vRng0 && veh2.Has("bloodthirst") && veh2.KwValue("bloodthirst") == 1 && RecOk(veh2, "bloodthirst", 1) && RecCount(veh2, "bloodthirst") == 1 && Full(inf2) == fInf0 && NoTemp(veh2), "edge.GOF72.real.naturalChosenASH81Vehicle.bloodThirstOnly.noMelee.infAllyUntouched", "code=" + code2 + " veh=" + Full(veh2) + " inf=" + Full(inf2));
            R.Ok(Exec == 1 && Steps == 2 && Buffed == 1 && Declined == 0 && Drift == 0, "edge.GOF72.real.vehChosen.counters", Counters());
        }
    }

    // ---------- Synapse ----------
    static void SynapseDirectCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, int keywordId, bool viaTa10Table)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        UnitState chosen; string before; int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        if (viaTa10Table)
        {
            var normal = PlaceReady(ctx, 0, 0, FakeUnit("B497_SYN_" + name + "_NORMAL", 2, 3, 1, KwInfantry));
            var syn = PlaceReady(ctx, 0, 1, FakeUnit("B497_SYN_" + name + "_SYN", 2, 3, 1, KwInfantry));
            if (normal == null || syn == null) { R.Ok(false, "edge.synapse." + name + ".setup", "null"); return; }
            syn.AddKeyword(KeywordTable.Synapse, 1);
            chosen = null; before = Full(normal) + " || " + Full(syn);
            int fired; bool claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, id), chosen, out fired);
            R.Ok(!claimed && fired == 0 && ZeroCounts() && (Full(normal) + " || " + Full(syn)) == before && ctx.RandomNumbersIndex == ri0, "edge.synapse." + name + ".direct.ta10TableContainsSynapse.wholeCardFalseZeroCountsZeroState.evenNormalNotApplied", "claimed=" + claimed + " fired=" + fired + " " + Counters() + " normal=" + Full(normal) + " syn=" + Full(syn));
            R.Ok(LogIdx(ctx, ev0, "目标表含突触（Synapse）") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddStats]·" + id + "·step0") < 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step1") < 0, "edge.synapse." + name + ".direct.yieldLogOnlyBeforeApply", Tail(ctx, ev0));
            return;
        }
        var t = PlaceReady(ctx, 0, 2, FakeUnit("B497_SYN_" + name, 3, 5, 1, keywordId));
        if (t == null) { R.Ok(false, "edge.synapse." + name + ".setup", "null"); return; }
        t.AddKeyword(KeywordTable.Synapse, 1);
        chosen = t; before = Full(t);
        int f; bool c = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, id), chosen, out f);
        R.Ok(!c && f == 0 && ZeroCounts() && Full(t) == before && ctx.RandomNumbersIndex == ri0, "edge.synapse." + name + ".direct.chosenSynapse.wholeCardFalseZeroCountsZeroState", "claimed=" + c + " fired=" + f + " " + Counters() + " state=" + Full(t));
        R.Ok(LogIdx(ctx, ev0, "chosen 带突触（Synapse）") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddStats]·" + id + "·step0") < 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·" + id + "·step1") < 0, "edge.synapse." + name + ".direct.yieldLogOnly.noAtomicStepLogs", Tail(ctx, ev0));
    }

    static void EdgeSynapse(OwnerAssertReporter R, List<CardDef> pool)
    {
        SynapseDirectCase(R, pool, SeedBase + 31, "AM45", "AM45", KwInfantry, false);
        SynapseDirectCase(R, pool, SeedBase + 32, "UM33", "UM33", KwInfantry, false);
        SynapseDirectCase(R, pool, SeedBase + 33, "SOR40", "SOR40", KwInfantry, false);
        SynapseDirectCase(R, pool, SeedBase + 34, "TAU73", "TAU73", KwInfantry, true);
        SynapseDirectCase(R, pool, SeedBase + 35, "AM50", "AM50", KwVehicle, false);
        SynapseDirectCase(R, pool, SeedBase + 36, "GOF72", "GOF72", KwVehicle, false);

        // 自然手牌(1) AM45 chosen 带 Synapse：原子计数全 0、无原子 step0/step1 施加日志（仅让路诊断），旧正文链接管并落它的效果（旧路键 concussion）。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 37);
            var t = PlaceReady(ctx, 0, 2, FakeUnit("B497_SYN_NAT_AM45", 3, 5, 1, KwInfantry)); if (t == null) { R.Ok(false, "edge.synapse.natural.AM45.setup", "null"); return; }
            t.AddKeyword(KeywordTable.Synapse, 1); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM45"), 2);
            R.Ok(code == RuleCodes.OK && Exec == 0 && Steps == 0 && Buffed == 0 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && ctx.RandomNumbersIndex == ri0, "edge.synapse.natural.AM45.atomYieldsZeroCounts", "code=" + code + " " + Counters());
            R.Ok(LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·AM45：chosen 带突触（Synapse）⇒ 整卡不认领") >= 0 && LogIdx(ctx, ev0, "突触（Synapse）：B497_SYN_NAT_AM45") >= 0, "edge.synapse.natural.AM45.legacySynapsePathTakesOver", Tail(ctx, ev0));
            R.Ok(LogIdx(ctx, ev0, "原子引擎[AddStats]·AM45·step0") < 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM45·step1") < 0 && LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·AM45·tactic") < 0 && CountLog(ctx, ev0, "原子引擎[") == 1, "edge.synapse.natural.AM45.noAtomApplyOrSummaryLogs.legacyMutationOnly", "atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " state=" + Full(t));
        }
        // 自然手牌(2) AM50 chosen Vehicle 带 Synapse：同上；旧路落 blast(旧键记录 w2=False)+armour，原子零计数零施加。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 38);
            var t = PlaceReady(ctx, 0, 2, FakeUnit("B497_SYN_NAT_AM50", 3, 6, 1, KwVehicle)); if (t == null) { R.Ok(false, "edge.synapse.natural.AM50.setup", "null"); return; }
            t.AddKeyword(KeywordTable.Synapse, 1); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "AM50"), 2);
            R.Ok(code == RuleCodes.OK && ZeroCounts() && ctx.RandomNumbersIndex == ri0, "edge.synapse.natural.AM50.atomYieldsZeroCounts", "code=" + code + " " + Counters());
            R.Ok(LogIdx(ctx, ev0, "原子引擎[AddTrait+AddStats]·AM50：chosen 带突触（Synapse）⇒ 整卡不认领") >= 0 && LogIdx(ctx, ev0, "突触（Synapse）：B497_SYN_NAT_AM50") >= 0, "edge.synapse.natural.AM50.legacySynapsePathTakesOver", Tail(ctx, ev0));
            R.Ok(LogIdx(ctx, ev0, "原子引擎[AddStats]·AM50·step1") < 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·AM50·step0") < 0 && CountLog(ctx, ev0, "原子引擎[") == 1 && t.KwValue("blast") == 3 && t.Armor == 1 && RecCount(t, "blast") == 0, "edge.synapse.natural.AM50.noAtomApply.TraitRecordIsLegacyNotStructuredW2", "atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " state=" + Full(t));
        }
        // 自然手牌(3) TAU73 ta10 目标表：普通友方步兵排在先、带 Synapse 的友方步兵在后。引擎在计数/施加前先扫完整表 → 让路；普通目标原子零改动（随后由旧正文链近似处理，非本引擎）。
        ResetMine();
        {
            var ctx = Ctx(pool, SeedBase + 39);
            var normal = PlaceReady(ctx, 0, 0, FakeUnit("B497_SYN_NAT_TAU73_NORMALFIRST", 2, 3, 1, KwInfantry));
            var syn = PlaceReady(ctx, 0, 1, FakeUnit("B497_SYN_NAT_TAU73_SYNFIRST", 2, 3, 1, KwInfantry));
            if (normal == null || syn == null) { R.Ok(false, "edge.synapse.natural.TAU73.setup", "null"); return; }
            syn.AddKeyword(KeywordTable.Synapse, 1); int ev0 = ctx.Events.Count; int ri0 = ctx.RandomNumbersIndex;
            int code = PlayTacticFromHand(ctx, Get(pool, "TAU73"), -1);
            R.Ok(code == RuleCodes.OK && ZeroCounts() && ctx.RandomNumbersIndex == ri0, "edge.synapse.natural.TAU73.atomYieldsZeroCounts", "code=" + code + " " + Counters());
            R.Ok(LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·TAU73：step0 目标表含突触（Synapse）单位 B497_SYN_NAT_TAU73_SYNFIRST ⇒ 整卡不认领") >= 0 && LogIdx(ctx, ev0, "原子引擎[AddStats]·TAU73·step0") < 0 && LogIdx(ctx, ev0, "原子引擎[AddTrait]·TAU73·step1") < 0 && LogIdx(ctx, ev0, "原子引擎[AddStats+AddTrait]·TAU73·tactic") < 0 && CountLog(ctx, ev0, "原子引擎[") == 1, "edge.synapse.natural.TAU73.yieldBeforeAnyApply.noAtomStepLogs", "atomicLines=" + CountLog(ctx, ev0, "原子引擎[") + " " + Tail(ctx, ev0));
            R.Ok(normal.TraitEffects != null && normal.TraitEffects.Count >= 0 && RecCount(normal, "stealth") == 0, "edge.synapse.natural.TAU73.noStructuredW2StealthRecordOnAnyTarget", "normal=" + Full(normal) + " syn=" + Full(syn));
        }
    }

    // ==================================================================================================
    //  NEG
    // ==================================================================================================
    static void NegDirectEntrances(OwnerAssertReporter R, List<CardDef> pool)
    {
        ResetMine();
        var ctx = Ctx(pool, SeedBase + 101);
        var chosen = PlaceReady(ctx, 0, 2, FakeUnit("B497_NEG_TGT", 3, 5, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 6, FakeUnit("B497_NEG_VEH", 3, 6, 1, KwVehicle));
        var foe = PlaceReady(ctx, 1, 1, FakeUnit("B497_NEG_FOE", 2, 4, 1, KwInfantry));
        if (chosen == null || veh == null || foe == null) { R.Ok(false, "neg.direct.setup", "null"); return; }
        string sig = Full(chosen) + " || " + Full(veh) + " || " + Full(foe); int ri0 = ctx.RandomNumbersIndex;
        // (a) v6 六张战术都是正文路（Keyword=null）：走关键词队列体入口一律 false 零计数零状态。
        for (int k = 0; k < ExpectedTacticIds.Length; k++)
        {
            string id = ExpectedTacticIds[k];
            var card = Get(pool, id);
            var fakeCarrier = new UnitState(ctx.NewInstance(card), false) { Exhausted = false }; fakeCarrier.SetOwnerSeat(0);
            int firedK; bool claimedK = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, "regiment", chosen, out firedK);
            int firedK2; bool claimedK2 = RuleCore.StructuredAtomTryExecuteKeywordForTest(ctx, fakeCarrier, "ecstasy", veh, out firedK2);
            R.Ok(card != null && !claimedK && !claimedK2 && firedK == 0 && firedK2 == 0 && ZeroCounts() && (Full(chosen) + " || " + Full(veh) + " || " + Full(foe)) == sig && ctx.RandomNumbersIndex == ri0, "neg.keywordEntry.v6TacticNotClaimed." + id, "claimed=" + claimedK + "/" + claimedK2 + " fired=" + firedK + "/" + firedK2 + " " + Counters());
        }
        // (b) 反向：关键词/部队路计划及未收编部队走战术入口一律 false 零计数零状态。
        string[] units = { "AM25", "EC7", "SOR27", "GSC69", "EC19", "AM29" };
        for (int i = 0; i < units.Length; i++)
        {
            int firedT; bool claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, Get(pool, units[i]), chosen, out firedT);
            R.Ok(Get(pool, units[i]) != null && !claimedT && firedT == 0 && ZeroCounts() && (Full(chosen) + " || " + Full(veh) + " || " + Full(foe)) == sig && ctx.RandomNumbersIndex == ri0, "neg.tacticEntry.rejectsNonTacticUnit." + units[i], "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (c) 邻形/限时邻形/别的形状：不认领。
        // 会话509：ASH39 现由 v23 正当认领，本 v6 直调负例换仍未收编邻卡 BL50（原名单无 BL50；其它项不变）。
        // 会话514 最小原位适配：GOF99(Skrag Every Stash!) 现由 damage2b 新帧 trigger0_tactic_atom_mix 正当认领并真结算（kinds=TacticDamageBulk.Damage/LineA.RemoveTrait），不再属"未收编邻卡"；原位换仍未收编的真卡 SOR31（会话513 起作 B503/B505 负向邻例实测零计数零状态），邻表条数/断言行数不变。
        // 会话515 最小原位适配：GOF36(Scrag ’Em) 现由 buffothers3 新帧 trigger0_tactic_buffothers3_bulk 正当整卡认领并真结算（kinds=BuffOthers3.AddTrait/BuffOthers3.AddTrait；正例见 B566），移出本 v 系列直调负向邻表（原在列会真结算并级联污染后续邻例）；原位换仍未收编真卡 SAU58（B513 负例实测未认领、零计数零状态），邻表条数/断言行数不变。
        string[] neighbors = { "GOF100", "BL39", "BL40", "SW43", "GOF38", "BL42", "AM53", "TL31", "UM41", "GSC43", "TAU49", "BL50", "GOF85", "ASH63", "SOR31", "GOF74", "GOF43" };
        for (int i = 0; i < neighbors.Length; i++)
        {
            var c = Get(pool, neighbors[i]);
            int firedT = 0; bool claimedT = false;
            if (c != null) claimedT = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, c, chosen, out firedT);
            R.Ok(c != null && !claimedT && firedT == 0 && ZeroCounts() && (Full(chosen) + " || " + Full(veh) + " || " + Full(foe)) == sig && ctx.RandomNumbersIndex == ri0, "neg.tacticEntry.notOursNeighbor." + neighbors[i], c == null ? "missing" : "claimed=" + claimedT + " fired=" + firedT + " " + Counters());
        }
        // (d) 旧 v4 代表 TL44 仍归 v4（本 lane 不抢）：直接入口真施加 护甲+2 / 生命+1，计数口径同旧；快照 lane 仍 tactic_body_buffothers。
        ResetMine();
        var ctx2 = Ctx(pool, SeedBase + 102);
        var t2 = PlaceReady(ctx2, 0, 2, FakeUnit("B497_NEG_TL44", 3, 4, 1, KwInfantry)); var tl44 = Get(pool, "TL44");
        if (t2 == null || tl44 == null) { R.Ok(false, "neg.oldLane.TL44.setup", "null"); return; }
        int firedO; bool claimedO = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx2, 0, tl44, t2, out firedO);
        var so = RuleCore.StructuredAtomSnapshotForTest(tl44);
        R.Ok(claimedO && firedO == 2 && t2.Armor == 2 && t2.Health == 5 && t2.MaxHealth == 5 && Exec == 1 && Steps == 2 && Buffed == 2 && Applied == 0 && Stunned == 0 && Declined == 0 && Drift == 0 && !RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(tl44) && so.Length == 1 && so[0].Lane == "tactic_body_buffothers", "neg.oldLane.v4TL44Unchanged.behaviourAndCounters", "claimed=" + claimedO + " fired=" + firedO + " " + Stat(t2) + " " + Counters() + " lane=" + (so.Length == 1 ? so[0].Lane : "none"));
        ResetMine();
    }

    delegate void RuntimeMutation(CardDef card);
    static CardDatabase.AbilityBuffSpec BuffOf(CardDef c, int lg) { var bs = CardDatabase.AbilityBuffsOf(c); if (bs != null) for (int i = 0; i < bs.Count; i++) if (bs[i] != null && bs[i].Lg == lg) return bs[i]; return null; }
    static CardDef.CountSetSpec CritOf(CardDef c, int lg) { return c.AbilityTargetCriteriaAt(0, lg); }

    static UnitState DriftChosen(BattleContext ctx, string id, UnitState infA, UnitState veh) { return id == "TAU73" ? null : (id == "AM50" || id == "GOF72") ? veh : infA; }

    static void RuntimeDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, RuntimeMutation mutate, RuntimeMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var infA = PlaceReady(ctx, 0, 0, FakeUnit("B497_RD_INFA", 2, 4, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B497_RD_VEH", 3, 6, 1, KwVehicle));
        var infB = PlaceReady(ctx, 0, 6, FakeUnit("B497_RD_INFB", 2, 4, 1, KwInfantry));
        var card = Get(pool, id);
        if (infA == null || veh == null || infB == null || card == null) { R.Ok(false, "neg.runtimeDrift." + name + ".setup", "null"); return; }
        var chosen = DriftChosen(ctx, id, infA, veh);
        string before = Full(infA) + " || " + Full(veh) + " || " + Full(infB); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate(card);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired); why = Counters(); }
        finally { restore(card); }
        string after = Full(infA) + " || " + Full(veh) + " || " + Full(infB);
        R.Ok(!claimed && fired == 0 && Exec == 0 && Steps == 0 && Applied == 0 && Stunned == 0 && Buffed == 0 && Declined == 0 && Drift == 1 && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.runtimeDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + after);
        R.Ok(RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(card) && Drift == 1 && Exec == 0 && Steps == 0 && Buffed == 0 && Declined == 0 && after == before, "neg.runtimeDrift." + name + ".restoredCompilesAgain", Counters());
    }

    static void NegRuntimeDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 110;
        // AM45
        RuntimeDriftCase(R, pool, s++, "AM45_triggerRow1Ca30to10", "AM45", c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 10; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 30; });
        RuntimeDriftCase(R, pool, s++, "AM45_buffRow1TraitValue0to1", "AM45", c => { BuffOf(c, 1).TraitValue = 1; }, c => { BuffOf(c, 1).TraitValue = 0; });
        RuntimeDriftCase(R, pool, s++, "AM45_buffRow1DormantMelee2to3", "AM45", c => { BuffOf(c, 1).MeleeAttackChange = 3; }, c => { BuffOf(c, 1).MeleeAttackChange = 2; });
        RuntimeDriftCase(R, pool, s++, "AM45_criteriaRow0Ta30to90", "AM45", c => { CritOf(c, 0).TargetsAffected = 90; }, c => { CritOf(c, 0).TargetsAffected = 30; });
        RuntimeDriftCase(R, pool, s++, "AM45_damageRow0Min0to1", "AM45", c => { var d = c.AbilityDamageAt(0, 0); d.Min = 1; }, c => { var d = c.AbilityDamageAt(0, 0); d.Min = 0; });
        RuntimeDriftCase(R, pool, s++, "AM45_healInjection", "AM45", c => { c.AttachAbilityHeal(new[] { new CardDef.AbilityHealSpec { Ab = 0, Lg = 0, Min = 1, Max = 1, ValueOptions = 0 } }); }, c => { c.AttachAbilityHeal(new CardDef.AbilityHealSpec[0]); });
        // UM33
        RuntimeDriftCase(R, pool, s++, "UM33_buffRow1Trait980to981", "UM33", c => { BuffOf(c, 1).Trait = 981; }, c => { BuffOf(c, 1).Trait = 980; });
        RuntimeDriftCase(R, pool, s++, "UM33_buffRow1DormantRange0to1", "UM33", c => { BuffOf(c, 1).RangeAttackChange = 1; }, c => { BuffOf(c, 1).RangeAttackChange = 0; });
        RuntimeDriftCase(R, pool, s++, "UM33_triggerRow0Lg0to1", "UM33", c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].Lg = 1; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].Lg = 0; });
        RuntimeDriftCase(R, pool, s++, "UM33_manaInjection", "UM33", c => { c.AttachAbilityManaBuff(new[] { new CardDef.AbilityManaBuffSpec { Ab = 0, Lg = 0, ManaAmount = 1, FriendlyPlayer = 1 } }); }, c => { c.AttachAbilityManaBuff(new CardDef.AbilityManaBuffSpec[0]); });
        // SOR40
        RuntimeDriftCase(R, pool, s++, "SOR40_buffRow0Trait80to81", "SOR40", c => { BuffOf(c, 0).Trait = 81; }, c => { BuffOf(c, 0).Trait = 80; });
        RuntimeDriftCase(R, pool, s++, "SOR40_criteriaRow1FriendlyUnits0to1", "SOR40", c => { CritOf(c, 1).FriendlyUnits = 1; }, c => { CritOf(c, 1).FriendlyUnits = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR40_buffRow1UntilEndOfTurn0to1", "SOR40", c => { BuffOf(c, 1).UntilEndOfTurn = 1; }, c => { BuffOf(c, 1).UntilEndOfTurn = 0; });
        RuntimeDriftCase(R, pool, s++, "SOR40_buffRow0Extrinsic0to1", "SOR40", c => { BuffOf(c, 0).Extrinsic = 1; }, c => { BuffOf(c, 0).Extrinsic = 0; });
        // TAU73
        RuntimeDriftCase(R, pool, s++, "TAU73_criteriaRow0KeywordFilter5to10", "TAU73", c => { CritOf(c, 0).KeywordFilter = 10; }, c => { CritOf(c, 0).KeywordFilter = 5; });
        RuntimeDriftCase(R, pool, s++, "TAU73_criteriaRow1IncludeHero0to1", "TAU73", c => { CritOf(c, 1).IncludeHero = 1; }, c => { CritOf(c, 1).IncludeHero = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU73_criteriaRow1ExcludeRace0to1", "TAU73", c => { CritOf(c, 1).ExcludeRace = 1; }, c => { CritOf(c, 1).ExcludeRace = 0; });
        RuntimeDriftCase(R, pool, s++, "TAU73_buffRow0Melee1to2", "TAU73", c => { BuffOf(c, 0).MeleeAttackChange = 2; }, c => { BuffOf(c, 0).MeleeAttackChange = 1; });
        RuntimeDriftCase(R, pool, s++, "TAU73_buffRow1Trait70to930", "TAU73", c => { BuffOf(c, 1).Trait = 930; }, c => { BuffOf(c, 1).Trait = 70; });
        RuntimeDriftCase(R, pool, s++, "TAU73_triggerRow1Ca30to10", "TAU73", c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 10; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[1].Ca = 30; });
        RuntimeDriftCase(R, pool, s++, "TAU73_damageRow1Max0to1", "TAU73", c => { var d = c.AbilityDamageAt(0, 1); d.Max = 1; }, c => { var d = c.AbilityDamageAt(0, 1); d.Max = 0; });
        // AM50
        RuntimeDriftCase(R, pool, s++, "AM50_buffRow0TraitValue3to2", "AM50", c => { BuffOf(c, 0).TraitValue = 2; }, c => { BuffOf(c, 0).TraitValue = 3; });
        RuntimeDriftCase(R, pool, s++, "AM50_buffRow0Trait350to460", "AM50", c => { BuffOf(c, 0).Trait = 460; }, c => { BuffOf(c, 0).Trait = 350; });
        RuntimeDriftCase(R, pool, s++, "AM50_buffRow1ArmourChange1to2", "AM50", c => { BuffOf(c, 1).ArmourChange = 2; }, c => { BuffOf(c, 1).ArmourChange = 1; });
        RuntimeDriftCase(R, pool, s++, "AM50_criteriaRow1KeywordFilter10to5", "AM50", c => { CritOf(c, 1).KeywordFilter = 5; }, c => { CritOf(c, 1).KeywordFilter = 10; });
        RuntimeDriftCase(R, pool, s++, "AM50_criteriaRow1FriendlyUnits1to0", "AM50", c => { CritOf(c, 1).FriendlyUnits = 0; }, c => { CritOf(c, 1).FriendlyUnits = 1; });
        RuntimeDriftCase(R, pool, s++, "AM50_criteriaRow0IncludeSelf0to1", "AM50", c => { CritOf(c, 0).IncludeSelf = 1; }, c => { CritOf(c, 0).IncludeSelf = 0; });
        // GOF72
        RuntimeDriftCase(R, pool, s++, "GOF72_criteriaRow1ExcludeRace1to0", "GOF72", c => { CritOf(c, 1).ExcludeRace = 0; }, c => { CritOf(c, 1).ExcludeRace = 1; });
        RuntimeDriftCase(R, pool, s++, "GOF72_criteriaRow0ExcludeRace0to1", "GOF72", c => { CritOf(c, 0).ExcludeRace = 1; }, c => { CritOf(c, 0).ExcludeRace = 0; });
        RuntimeDriftCase(R, pool, s++, "GOF72_criteriaRow1KeywordFilter10to5", "GOF72", c => { CritOf(c, 1).KeywordFilter = 5; }, c => { CritOf(c, 1).KeywordFilter = 10; });
        RuntimeDriftCase(R, pool, s++, "GOF72_buffRow0Trait220to221", "GOF72", c => { BuffOf(c, 0).Trait = 221; }, c => { BuffOf(c, 0).Trait = 220; });
        RuntimeDriftCase(R, pool, s++, "GOF72_buffRow1Melee2to3", "GOF72", c => { BuffOf(c, 1).MeleeAttackChange = 3; }, c => { BuffOf(c, 1).MeleeAttackChange = 2; });
        RuntimeDriftCase(R, pool, s++, "GOF72_triggerRow0TriggerValue0to1", "GOF72", c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].TriggerValue = 1; }, c => { var rows = c.TriggerAbilityRowsOf(0); rows[0].TriggerValue = 0; });
        ResetMine();
    }

    delegate void TruthMutation(CardAbilitiesTruth.CardDto tc);

    static void TruthDriftCase(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMutation mutate, TruthMutation restore)
    {
        ResetMine();
        var ctx = Ctx(pool, seed);
        var infA = PlaceReady(ctx, 0, 0, FakeUnit("B497_TD_INFA", 2, 4, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B497_TD_VEH", 3, 6, 1, KwVehicle));
        var infB = PlaceReady(ctx, 0, 6, FakeUnit("B497_TD_INFB", 2, 4, 1, KwInfantry));
        var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (infA == null || veh == null || infB == null || card == null || tc == null) { R.Ok(false, "neg.truthDrift." + name + ".setup", "null"); return; }
        var chosen = DriftChosen(ctx, id, infA, veh);
        string before = Full(infA) + " || " + Full(veh) + " || " + Full(infB); int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed; int fired; string why;
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, chosen, out fired); why = Counters(); }
        finally { restore(tc); }
        string after = Full(infA) + " || " + Full(veh) + " || " + Full(infB);
        R.Ok(!claimed && fired == 0 && ZeroCounts() && after == before && ctx.RandomNumbersIndex == ri0 && CountLog(ctx, ev0, "原子引擎[") == 0, "neg.truthDrift." + name, "claimed=" + claimed + " fired=" + fired + " " + why + " state=" + after);
        R.Ok(RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(card) && ZeroCounts() && after == before, "neg.truthDrift." + name + ".restoredOwnsAgain", Counters());
    }

    /// <summary>会话508 最小原位适配：UM33 row0(ca30 bt1 AddStats 永久 melee+2) fm 0→1 后，旧 v6 BuffOnly 的严格闸仍拒（旧计数零增），
    /// 回落链由 v23 通用原子组合器正当接手整卡：fm=1 ⇒ 有效倍率×1（原版 PlayAbility 前导仅 fm>0 相乘；见 B529），实加仍 melee+2 一次（不是+4），
    /// row1 vanguard(980) 永久 trait 仍照常施加；旧 v6 / v23 计数分别核对，还原 truth 后旧 v6 重新拥有且 v23 不再认领。</summary>
    static void TruthFallbackToV23Case(OwnerAssertReporter R, List<CardDef> pool, int seed, string name, string id, TruthMutation mutate, TruthMutation restore)
    {
        RuleCore.ResetStructuredAtomRowComposerForTest(); ResetMine();
        var ctx = Ctx(pool, seed);
        var infA = PlaceReady(ctx, 0, 0, FakeUnit("B497_TD_INFA", 2, 4, 1, KwInfantry));
        var veh = PlaceReady(ctx, 0, 1, FakeUnit("B497_TD_VEH", 3, 6, 1, KwVehicle));
        var infB = PlaceReady(ctx, 0, 6, FakeUnit("B497_TD_INFB", 2, 4, 1, KwInfantry));
        var card = Get(pool, id); var tc = CardAbilitiesTruth.Find(id);
        if (infA == null || veh == null || infB == null || card == null || tc == null)
        {
            R.Ok(false, "fallback.truthDrift." + name + ".setup", "null");
            R.Ok(false, "fallback.truthDrift." + name + ".restoredOldV6OwnsAgain", "setup-null");
            RuleCore.ResetStructuredAtomRowComposerForTest(); return;
        }
        string beforeA = Full(infA), beforeV = Full(veh), beforeB = Full(infB);
        int ri0 = ctx.RandomNumbersIndex; int ev0 = ctx.Events.Count;
        bool claimed = false; int fired = -1; string why = "";
        mutate(tc);
        try { claimed = RuleCore.StructuredAtomTryExecuteTacticForTest(ctx, 0, card, infA, out fired); why = Counters(); }
        finally { restore(tc); }
        int v23Runs = RuleCore.StructuredAtomRowComposerRunsForTest, v23Steps = RuleCore.StructuredAtomRowComposerStepsForTest, v23Hits = RuleCore.StructuredAtomRowComposerHitsForTest, v23Declined = RuleCore.StructuredAtomRowComposerDeclinedForTest, v23Drift = RuleCore.StructuredAtomRowComposerDriftForTest;
        int v23Heals = RuleCore.StructuredAtomRowComposerHealsForTest, v23HealActual = RuleCore.StructuredAtomRowComposerHealActualForTest, v23Stat = RuleCore.StructuredAtomRowComposerStatHitsForTest, v23Trait = RuleCore.StructuredAtomRowComposerTraitHitsForTest;
        bool stateOk = infA.Attack == 4 && infA.RangedAttack == 1 && infA.Armor == 0 && infA.Health == 4 && infA.MaxHealth == 4 && infA.Has("vanguard") && infA.KwValue("vanguard") == 1 && RecOk(infA, "vanguard", 1) && RecCount(infA, "vanguard") == 1 && NoTemp(infA) && Full(veh) == beforeV && Full(infB) == beforeB;
        bool v23Ok = v23Runs == 1 && v23Steps == 2 && v23Hits == 2 && v23Declined == 0 && v23Drift == 0 && v23Heals == 0 && v23HealActual == 0 && v23Stat == 1 && v23Trait == 1;
        int logs = CountLog(ctx, ev0, "原子引擎[RowComposer]");
        bool logOk = logs == 5 && CountLog(ctx, ev0, "原子引擎[RowComposer]·UM33·tactic：") == 1 && CountLog(ctx, ev0, "v23 通用行序列组合结算完成 2 步") == 1 && CountLog(ctx, ev0, "fired=2 runs=1 steps=2 hits=2 declined=0 drift=0 heals=0 healActual=0 statHits=1 traitHits=1") == 1;
        R.Ok(claimed && fired == 2 && ZeroCounts() && stateOk && ctx.RandomNumbersIndex == ri0 && v23Ok && logOk,
            "fallback.truthDrift." + name + ".oldV6Rejects.v23ComposerClaimsWholeCard.fm1Times1.meleePlus2Once.notPlus4.vanguardPerm.runs1_steps2_hits2_stat1_trait1.oldCountersZero",
            "claimed=" + claimed + " fired=" + fired + " old[" + why + "] v23[runs=" + v23Runs + " steps=" + v23Steps + " hits=" + v23Hits + " declined=" + v23Declined + " drift=" + v23Drift + " heals=" + v23Heals + " healActual=" + v23HealActual + " statHits=" + v23Stat + " traitHits=" + v23Trait + "] logs=" + logs + " rng=" + ri0 + "→" + ctx.RandomNumbersIndex + " beforeA=" + beforeA + " afterA=" + Full(infA));
        bool restoredV6 = RuleCore.StructuredAtomOwnsBuffOnlyTacticForTest(card);
        bool v23Gate = RuleCore.StructuredAtomOwnsRowComposerTacticForTest(card);
        bool v23Frozen = RuleCore.StructuredAtomRowComposerRunsForTest == v23Runs && RuleCore.StructuredAtomRowComposerStepsForTest == v23Steps && RuleCore.StructuredAtomRowComposerHitsForTest == v23Hits && RuleCore.StructuredAtomRowComposerDriftForTest == v23Drift && RuleCore.StructuredAtomRowComposerStatHitsForTest == v23Stat && RuleCore.StructuredAtomRowComposerTraitHitsForTest == v23Trait;
        R.Ok(restoredV6 && !v23Gate && ZeroCounts() && v23Frozen, "fallback.truthDrift." + name + ".restoredOldV6OwnsAgain.v23NotOwner.countersFrozen", "restoredV6=" + restoredV6 + " v23Gate=" + v23Gate + " old[" + Counters() + "] v23Frozen=" + v23Frozen);
        RuleCore.ResetStructuredAtomRowComposerForTest(); ResetMine();
    }

    // 只取 truth DTO 的 logic 行（truth 未漂移时 abilities 恰 1 条 2 行）
    static CardAbilitiesTruth.LogicDto TL(CardAbilitiesTruth.CardDto tc, int i) { return tc.abilities[0].logic[i]; }

    static void NegTruthDrift(OwnerAssertReporter R, List<CardDef> pool)
    {
        int s = SeedBase + 210;
        // AM45
        TruthDriftCase(R, pool, s++, "AM45_row0Melee2to3", "AM45", tc => { TL(tc, 0).buff.meleeAttackChange = 3; }, tc => { TL(tc, 0).buff.meleeAttackChange = 2; });
        TruthDriftCase(R, pool, s++, "AM45_row1Trait930to931", "AM45", tc => { TL(tc, 1).buff.trait = 931; }, tc => { TL(tc, 1).buff.trait = 930; });
        TruthDriftCase(R, pool, s++, "AM45_row1DormantRange2to3", "AM45", tc => { TL(tc, 1).buff.rangeAttackChange = 3; }, tc => { TL(tc, 1).buff.rangeAttackChange = 2; });
        TruthDriftCase(R, pool, s++, "AM45_row1UntilEndOfTurn1", "AM45", tc => { TL(tc, 1).buff.untilEndOfTurn = 1; }, tc => { TL(tc, 1).buff.untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "AM45_row1TargetTa30to10", "AM45", tc => { TL(tc, 1).targetCriteria.targetsAffected = 10; }, tc => { TL(tc, 1).targetCriteria.targetsAffected = 30; });
        // UM33
        TruthDriftCase(R, pool, s++, "UM33_row0Melee2to1", "UM33", tc => { TL(tc, 0).buff.meleeAttackChange = 1; }, tc => { TL(tc, 0).buff.meleeAttackChange = 2; });
        TruthDriftCase(R, pool, s++, "UM33_row1Trait980to70", "UM33", tc => { TL(tc, 1).buff.trait = 70; }, tc => { TL(tc, 1).buff.trait = 980; });
        TruthDriftCase(R, pool, s++, "UM33_row0UntilPlayerTurnStart1", "UM33", tc => { TL(tc, 0).buff.untilPlayerTurnStart = 1; }, tc => { TL(tc, 0).buff.untilPlayerTurnStart = 0; });
        // 会话508 最小原位适配：原 `UM33_row0FurtherMultiplier1` 期望「整条链不认领」已过时——旧 v6 仍拒，但 v23 composer 现正当接手 ca30 bt1 fm>0（×1、实加不变）；改正向验证回落链。
        TruthFallbackToV23Case(R, pool, s++, "UM33_row0FurtherMultiplier1", "UM33", tc => { TL(tc, 0).furtherMultiplier = 1; }, tc => { TL(tc, 0).furtherMultiplier = 0; });
        TruthDriftCase(R, pool, s++, "UM33_abilityTrigger0to1", "UM33", tc => { tc.abilities[0].trigger = 1; }, tc => { tc.abilities[0].trigger = 0; });
        // SOR40
        TruthDriftCase(R, pool, s++, "SOR40_row0TraitValue0to1", "SOR40", tc => { TL(tc, 0).buff.traitValue = 1; }, tc => { TL(tc, 0).buff.traitValue = 0; });
        TruthDriftCase(R, pool, s++, "SOR40_row1Trait980to981", "SOR40", tc => { TL(tc, 1).buff.trait = 981; }, tc => { TL(tc, 1).buff.trait = 980; });
        TruthDriftCase(R, pool, s++, "SOR40_row0UntilNextAttack1", "SOR40", tc => { TL(tc, 0).buff.untilNextAttack = 1; }, tc => { TL(tc, 0).buff.untilNextAttack = 0; });
        TruthDriftCase(R, pool, s++, "SOR40_row1FriendlyUnits0to1", "SOR40", tc => { TL(tc, 1).targetCriteria.friendlyUnits = 1; }, tc => { TL(tc, 1).targetCriteria.friendlyUnits = 0; });
        TruthDriftCase(R, pool, s++, "SOR40_row0PermanentBuff0to1", "SOR40", tc => { TL(tc, 0).buff.permanentBuff = 1; }, tc => { TL(tc, 0).buff.permanentBuff = 0; });
        // TAU73
        TruthDriftCase(R, pool, s++, "TAU73_row0Melee1to2", "TAU73", tc => { TL(tc, 0).buff.meleeAttackChange = 2; }, tc => { TL(tc, 0).buff.meleeAttackChange = 1; });
        TruthDriftCase(R, pool, s++, "TAU73_row1CriteriaKw5to10", "TAU73", tc => { TL(tc, 1).targetCriteria.keywordFilter = 10; }, tc => { TL(tc, 1).targetCriteria.keywordFilter = 5; });
        TruthDriftCase(R, pool, s++, "TAU73_row0IncludeHero0to1", "TAU73", tc => { TL(tc, 0).targetCriteria.includeHero = 1; }, tc => { TL(tc, 0).targetCriteria.includeHero = 0; });
        TruthDriftCase(R, pool, s++, "TAU73_targeted0to1", "TAU73", tc => { tc.targeted = 1; }, tc => { tc.targeted = 0; });
        TruthDriftCase(R, pool, s++, "TAU73_row0ExcludeRace0to1", "TAU73", tc => { TL(tc, 0).targetCriteria.excludeRace = 1; }, tc => { TL(tc, 0).targetCriteria.excludeRace = 0; });
        TruthDriftCase(R, pool, s++, "TAU73_row1Trait70to930", "TAU73", tc => { TL(tc, 1).buff.trait = 930; }, tc => { TL(tc, 1).buff.trait = 70; });
        TruthDriftCase(R, pool, s++, "TAU73_row1IncludeMinions1to0", "TAU73", tc => { TL(tc, 1).targetCriteria.includeMinions = 0; }, tc => { TL(tc, 1).targetCriteria.includeMinions = 1; });
        // AM50
        TruthDriftCase(R, pool, s++, "AM50_row0TraitValue3to2", "AM50", tc => { TL(tc, 0).buff.traitValue = 2; }, tc => { TL(tc, 0).buff.traitValue = 3; });
        TruthDriftCase(R, pool, s++, "AM50_row0Trait350to460", "AM50", tc => { TL(tc, 0).buff.trait = 460; }, tc => { TL(tc, 0).buff.trait = 350; });
        TruthDriftCase(R, pool, s++, "AM50_row1Armour1to2", "AM50", tc => { TL(tc, 1).buff.armourChange = 2; }, tc => { TL(tc, 1).buff.armourChange = 1; });
        TruthDriftCase(R, pool, s++, "AM50_row1KeywordFilter10to5", "AM50", tc => { TL(tc, 1).targetCriteria.keywordFilter = 5; }, tc => { TL(tc, 1).targetCriteria.keywordFilter = 10; });
        TruthDriftCase(R, pool, s++, "AM50_row1FriendlyUnits1to0", "AM50", tc => { TL(tc, 1).targetCriteria.friendlyUnits = 0; }, tc => { TL(tc, 1).targetCriteria.friendlyUnits = 1; });
        TruthDriftCase(R, pool, s++, "AM50_row1IncludeMinions1to0", "AM50", tc => { TL(tc, 1).targetCriteria.includeMinions = 0; }, tc => { TL(tc, 1).targetCriteria.includeMinions = 1; });
        TruthDriftCase(R, pool, s++, "AM50_row0TraitValue3to4", "AM50", tc => { TL(tc, 0).buff.traitValue = 4; }, tc => { TL(tc, 0).buff.traitValue = 3; });
        // GOF72
        TruthDriftCase(R, pool, s++, "GOF72_row1ExcludeRace1to0", "GOF72", tc => { TL(tc, 1).targetCriteria.excludeRace = 0; }, tc => { TL(tc, 1).targetCriteria.excludeRace = 1; });
        TruthDriftCase(R, pool, s++, "GOF72_row0ExcludeRace0to1", "GOF72", tc => { TL(tc, 0).targetCriteria.excludeRace = 1; }, tc => { TL(tc, 0).targetCriteria.excludeRace = 0; });
        TruthDriftCase(R, pool, s++, "GOF72_row1KeywordFilter10to5", "GOF72", tc => { TL(tc, 1).targetCriteria.keywordFilter = 5; }, tc => { TL(tc, 1).targetCriteria.keywordFilter = 10; });
        TruthDriftCase(R, pool, s++, "GOF72_row0Trait220to221", "GOF72", tc => { TL(tc, 0).buff.trait = 221; }, tc => { TL(tc, 0).buff.trait = 220; });
        TruthDriftCase(R, pool, s++, "GOF72_row1UntilEndOfTurn1", "GOF72", tc => { TL(tc, 1).buff.untilEndOfTurn = 1; }, tc => { TL(tc, 1).buff.untilEndOfTurn = 0; });
        TruthDriftCase(R, pool, s++, "GOF72_row0TraitValue0to1", "GOF72", tc => { TL(tc, 0).buff.traitValue = 1; }, tc => { TL(tc, 0).buff.traitValue = 0; });
        TruthDriftCase(R, pool, s++, "GOF72_abilityContext0to40", "GOF72", tc => { tc.abilities[0].abilityContext = 40; }, tc => { tc.abilities[0].abilityContext = 0; });
        TruthDriftCase(R, pool, s++, "GOF72_row1Melee2to1", "GOF72", tc => { TL(tc, 1).buff.meleeAttackChange = 1; }, tc => { TL(tc, 1).buff.meleeAttackChange = 2; });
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
                PosAm45(R, pool); PosUm33(R, pool); PosSor40(R, pool); PosTau73(R, pool);
                PosAm50Vehicle(R, pool); PosAm50NonVehicle(R, pool); PosGof72Vehicle(R, pool); PosGof72NonVehicle(R, pool);
            });
            R.Section("EDGE", delegate {
                EdgeTau73NoFriendlyInfantry(R, pool); EdgeTau73RealCards(R, pool); EdgeAm50Ta30Unfiltered(R, pool);
                EdgeAm50RemnantDeadNull(R, pool); EdgeAm45RemnantAndPickBoundary(R, pool); EdgeTraitRepeatAndPermanent(R, pool);
                EdgeGof72OtherTargets(R, pool); EdgeSynapse(R, pool);
            });
            R.Section("NEG", delegate { NegDirectEntrances(R, pool); NegRuntimeDrift(R, pool); NegTruthDrift(R, pool); });
        }
        catch (Exception e) { R.Ok(false, "host.exception", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
        finally { ResetMine(); }
        R.Finish();
    }
}
